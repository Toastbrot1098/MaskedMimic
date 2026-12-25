using System.Diagnostics;
using System.IO;

namespace MaskedMimic.Voice
{
    // Startet und stoppt den lokalen KI-Server (nur beim Host, nur wenn in der Config eingeschaltet).
    internal static class AiServer
    {
        private static Process process;

        public static bool Running => process != null && !process.HasExited;

        public static void Start()
        {
            if (Running) return;

            string folder = Plugin.VoiceServerPath.Value;
            if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
            {
                Plugin.Log.LogWarning("KI-Server: Voice > ServerPath ist leer oder existiert nicht.");
                return;
            }

            bool chatterbox = Plugin.VoiceBackend.Value == "chatterbox";
            string python = Path.Combine(folder, chatterbox ? "venv-cb" : "venv", "Scripts", "python.exe");
            if (!File.Exists(python))
            {
                Plugin.Log.LogWarning("KI-Server: Python-Umgebung nicht gefunden: " + python);
                return;
            }

            var info = new ProcessStartInfo(python, "-m server.main")
            {
                WorkingDirectory = folder,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            info.EnvironmentVariables["HF_HUB_DISABLE_XET"] = "1";
            info.EnvironmentVariables["HF_HOME"] = Path.Combine(folder, "models", "hf");
            info.EnvironmentVariables["HF_HUB_DISABLE_SYMLINKS_WARNING"] = "1";
            info.EnvironmentVariables["MASKEDMIMIC_BACKEND"] = chatterbox ? "chatterbox" : "xtts";

            try
            {
                process = Process.Start(info);
                Plugin.Log.LogInfo("KI-Server gestartet (Backend: " + (chatterbox ? "chatterbox" : "xtts") + ").");
            }
            catch (System.Exception e)
            {
                Plugin.Log.LogError("KI-Server konnte nicht gestartet werden: " + e.Message);
            }
        }

        public static void Stop()
        {
            try
            {
                if (Running)
                {
                    process.Kill();
                    Plugin.Log.LogInfo("KI-Server gestoppt.");
                }
            }
            catch { }
            process = null;
        }
    }
}