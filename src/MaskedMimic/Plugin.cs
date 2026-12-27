using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using MaskedMimic.Behavior;
using MaskedMimic.Mimicry;
using MaskedMimic.Spawning;
using MaskedMimic.Voice;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MaskedMimic
{
    public static class PluginInfo
    {
        public const string Guid = "com.lopix.maskedmimic";
        public const string Name = "MaskedMimic";
        public const string Version = "0.10.0";
    }

    [BepInPlugin(PluginInfo.Guid, PluginInfo.Name, PluginInfo.Version)]
    public class Plugin : BaseUnityPlugin
    {
#if THUNDERSTORE
        // Thunderstore-Version: Englisch, und keine Stimmaufnahme, solange der Spieler sie nicht selbst einschaltet.
        private const string DefaultLanguage = "en";
        private const string DefaultRecordMyVoice = "No";
#else
        private const string DefaultLanguage = "de";
        private const string DefaultRecordMyVoice = "Ask";
#endif

        internal static ManualLogSource Log;
        internal static Harmony Harmony;

        // Appearance
        internal static ConfigEntry<bool> HideMask;
        internal static ConfigEntry<bool> HideZombieArms;
        internal static ConfigEntry<bool> StabilizeRadarDot;
        // Nametags
        internal static ConfigEntry<bool> HideNametags;
        internal static ConfigEntry<bool> ShowNametagsInOrbit;
        // Spawning (nur der Host wertet diese Werte aus)
        internal static ConfigEntry<float> SpawnChanceIndoor;
        internal static ConfigEntry<float> SpawnChanceOutdoor;
        internal static ConfigEntry<float> SpawnDelayMin;
        internal static ConfigEntry<float> SpawnDelayMax;
        internal static ConfigEntry<bool> MimicCopyPlayers;
        internal static ConfigEntry<MimicSelection> MimicSelectionMode;
        internal static ConfigEntry<float> MimicNotNearbyDistance;
        internal static ConfigEntry<bool> MimicIncludeDead;
        internal static ConfigEntry<bool> FixMimicBodycam;
        internal static ConfigEntry<bool> CorpseEnabled;
        internal static ConfigEntry<float> CorpseChance;
        internal static ConfigEntry<float> CorpseNearbyRadius;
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
        internal static ConfigEntry<bool> DebugSpawnEnabled;
        internal static ConfigEntry<Key> DebugSpawnKey;

        private void Awake()
        {
            Log = Logger;

            HideMask = Config.Bind("Appearance", "HideMask", true,
                "Hides the mask (and its glowing eyes) of masked enemies so they look like normal players.");
            HideZombieArms = Config.Bind("Appearance", "HideZombieArms", true,
                "Prevents masked enemies from raising their arms (zombie pose).");
            StabilizeRadarDot = Config.Bind("Appearance", "StabilizeRadarDot", true,
                "Stops the wildly spinning direction indicator of masked enemies on the ship radar.");
            HideNametags = Config.Bind("Nametags", "HideNametags", true,
                "Hides the nametags of ALL players, so nobody can tell players and mimics apart by name.");
            ShowNametagsInOrbit = Config.Bind("Nametags", "ShowNametagsInOrbit", true,
                "Shows nametags again while everyone is on the ship in orbit (no active round).");

            var percent = new AcceptableValueRange<float>(0f, 100f);
            SpawnChanceIndoor = Config.Bind("Spawning", "ChanceIndoor", 5f,
                new ConfigDescription("Chance in percent per round that a masked spawns inside the facility (any moon, any interior). 25 = almost guaranteed.", percent));
            SpawnChanceOutdoor = Config.Bind("Spawning", "ChanceOutdoor", 0f,
                new ConfigDescription("Chance in percent per round that a masked spawns outside (any moon).", percent));
            SpawnDelayMin = Config.Bind("Spawning", "DelayMinSeconds", 20f,
                "Earliest time (seconds after landing) a masked can spawn.");
            SpawnDelayMax = Config.Bind("Spawning", "DelayMaxSeconds", 180f,
                "Latest time (seconds after landing) a masked can spawn.");
            MimicCopyPlayers = Config.Bind("Mimic", "CopyPlayers", true,
                "Spawned masked copy a real player (suit, cosmetics, name on the ship monitor). Host decides.");
            MimicSelectionMode = Config.Bind("Mimic", "Selection", MimicSelection.NotNearby,
                "NotNearby = prefer a player who is not close to the masked. Random = any player.");
            MimicNotNearbyDistance = Config.Bind("Mimic", "NotNearbyDistance", 25f,
                "Distance in meters for the NotNearby selection.");
            MimicIncludeDead = Config.Bind("Mimic", "IncludeDeadPlayers", true,
                "Dead players (with a body this round) can be copied too.");
            FixMimicBodycam = Config.Bind("Mimic", "FixMonitorBodycam", true,
                "Ship monitor: the body cam of a mimic entry looks from the mimic's head like it does for real players.");
            CorpseEnabled = Config.Bind("Corpse", "CorpseBecomesMasked", true,
                "A dead player's body can rise as a masked (copy of that player) once no other living player is nearby.");
            CorpseChance = Config.Bind("Corpse", "Chance", 25f,
                new ConfigDescription("Chance in percent per death that the body is allowed to rise as a masked.", percent));
            CorpseNearbyRadius = Config.Bind("Corpse", "NearbyRadius", 20f,
                "Distance in meters. The body only rises when no other living player is closer than this.");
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
            DebugSpawnEnabled = Config.Bind("Debug", "SpawnKeyEnabled", true,
                "Lets the host spawn a masked next to themselves with a key press (for testing).");
            DebugSpawnKey = Config.Bind("Debug", "SpawnKey", Key.F9,
                "Key that spawns a masked near the host during a round.");

            BrainConfig.Init(Config);

            Harmony = new Harmony(PluginInfo.Guid);
            Harmony.PatchAll();

            gameObject.hideFlags = HideFlags.HideAndDontSave;
            gameObject.AddComponent<SpawnController>();
            gameObject.AddComponent<CorpseTracker>();
            gameObject.AddComponent<VoiceTest>();
            gameObject.AddComponent<ConsentPopup>();
            gameObject.AddComponent<VoiceRecorder>();

            Log.LogInfo($"{PluginInfo.Name} {PluginInfo.Version} geladen.");
        }
    }
}