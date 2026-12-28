using BepInEx.Configuration;
using MaskedMimic.Voice;
using UnityEngine.InputSystem;

namespace MaskedMimic
{
    // Alles rund um die optionale lokale KI-Stimme. Diese Datei und der Ordner Voice\ fehlen in der Store-Version (NOVOICE).
    public partial class Plugin
    {
#if THUNDERSTORE
        // Thunderstore-Version: Englisch, und keine Stimmaufnahme, solange der Spieler sie nicht selbst einschaltet.
        private const string DefaultLanguage = "en";
        private const string DefaultRecordMyVoice = "No";
#else
        private const string DefaultLanguage = "de";
        private const string DefaultRecordMyVoice = "Ask";
#endif

        internal static ConfigEntry<string> RecordMyVoice;
        internal static ConfigEntry<float> VoiceImperfection;
        internal static ConfigEntry<float> VoiceRecordThreshold;
        internal static ConfigEntry<float> VoiceMaxSecondsPerSession;
        internal static ConfigEntry<bool> VoiceEnabled;
        internal static ConfigEntry<bool> VoiceAutoStart;
        internal static ConfigEntry<string> VoiceServerPath;
        internal static ConfigEntry<string> VoiceServerUrl;
        internal static ConfigEntry<string> VoiceBackend;
        internal static ConfigEntry<string> VoiceLanguage;
        internal static ConfigEntry<string> VoiceDevSample;
        internal static ConfigEntry<Key> VoiceTestKey;

        partial void InitVoice()
        {
            RecordMyVoice = Config.Bind("Voice", "RecordMyVoice", DefaultRecordMyVoice,
                new ConfigDescription("Allow the mod to record short clips of YOUR voice (sent to the host only). Ask shows a popup once.",
                    new AcceptableValueList<string>("Ask", "Yes", "No")));
            VoiceImperfection = Config.Bind("Voice", "MimicImperfection", 0f,
                new ConfigDescription("0 = clean mimic voice. Higher values mix a little of the player's real microphone background noise under the mimic's speech (host setting).",
                    new AcceptableValueRange<float>(0f, 1f)));
            VoiceRecordThreshold = Config.Bind("Voice", "RecordThreshold", 0.01f,
                "Microphone level (0-1) above which speech counts as speaking when recording voice clips.");
            VoiceMaxSecondsPerSession = Config.Bind("Voice", "MaxSecondsPerSession", 240f,
                "Stops recording your voice after this many seconds per game session.");
            VoiceEnabled = Config.Bind("Voice", "Enabled", false,
                "Turns on the local AI voice features (host only). Needs the separate AI server package.");
            VoiceAutoStart = Config.Bind("Voice", "AutoStartServer", true,
                "Start and stop the local AI server together with the game (host only).");
            VoiceServerPath = Config.Bind("Voice", "ServerPath", "",
                "Folder of the AI server (the ai-server folder).");
            VoiceServerUrl = Config.Bind("Voice", "ServerUrl", "http://127.0.0.1:8765",
                "Address of the local AI server.");
            VoiceBackend = Config.Bind("Voice", "Backend", "xtts",
                new ConfigDescription("Voice model: xtts (fast, less VRAM) or chatterbox (sounds better, slower).",
                    new AcceptableValueList<string>("xtts", "chatterbox")));
            VoiceLanguage = Config.Bind("Voice", "Language", DefaultLanguage,
                "Language the mimics speak (de, en, ...).");
            VoiceDevSample = Config.Bind("Voice", "DevSampleFile", "",
                "Developer option: a WAV file used as voice sample for every copied player when testing.");
            VoiceTestKey = Config.Bind("Voice", "TestKey", Key.F10,
                "Host test key: the nearest mimic says a sentence with the copied player's voice.");

            gameObject.AddComponent<VoiceTest>();
            gameObject.AddComponent<ConsentPopup>();
            gameObject.AddComponent<VoiceRecorder>();
        }
    }
}