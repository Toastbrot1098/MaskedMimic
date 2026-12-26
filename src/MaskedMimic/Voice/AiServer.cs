using System;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace MaskedMimic.Voice
{
    // Startet und stoppt den lokalen KI-Server (nur beim Host, nur wenn in der Config eingeschaltet).
    internal static class AiServer
    {
        private static Process process;
        private static StreamWriter logWriter;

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
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };
            info.EnvironmentVariables["HF_HUB_DISABLE_XET"] = "1";
            info.EnvironmentVariables["HF_HOME"] = Path.Combine(folder, "models", "hf");
            info.EnvironmentVariables["HF_HUB_DISABLE_SYMLINKS_WARNING"] = "1";
            info.EnvironmentVariables["MASKEDMIMIC_BACKEND"] = chatterbox ? "chatterbox" : "xtts";
            info.EnvironmentVariables["PYTHONUNBUFFERED"] = "1";
            info.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8";

            try
            {
                string logPath = Path.Combine(folder, "server_plugin.log");
                logWriter = new StreamWriter(logPath, false, new UTF8Encoding(false)) { AutoFlush = true };
                process = Process.Start(info);
                process.OutputDataReceived += (s, e) => WriteLog(e.Data);
                process.ErrorDataReceived += (s, e) => WriteLog(e.Data);
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();
                Plugin.Log.LogInfo("KI-Server gestartet (Backend: " + (chatterbox ? "chatterbox" : "xtts") + "). Ausgabe: " + logPath);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("KI-Server konnte nicht gestartet werden: " + e.Message);
            }
        }

        private static void WriteLog(string line)
        {
            if (line == null || logWriter == null) return;
            lock (logWriter)
            {
                try { logWriter.WriteLine(line); } catch { }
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
            try { logWriter?.Dispose(); } catch { }
            logWriter = null;
        }

        public static string ExitInfo()
        {
            return process == null ? "kein Prozess" : (process.HasExited ? "beendet, Exit-Code " + process.ExitCode : "laeuft");
        }
    }
}