using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using MaskedMimic.Behavior;
using MaskedMimic.Mimicry;
using MaskedMimic.Spawning;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MaskedMimic
{
    public static class PluginInfo
    {
        public const string Guid = "com.lopix.maskedmimic";
        public const string Name = "MaskedMimic";
        #if NOVOICE
        public const string Version = "0.9.2";
#else
        public const string Version = "0.10.0";
#endif
    }

    [BepInPlugin(PluginInfo.Guid, PluginInfo.Name, PluginInfo.Version)]
    public partial class Plugin : BaseUnityPlugin
    {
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
        internal static ConfigEntry<bool> DebugSpawnEnabled;
        internal static ConfigEntry<Key> DebugSpawnKey;

        partial void InitVoice();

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
            InitVoice();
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

            Log.LogInfo($"{PluginInfo.Name} {PluginInfo.Version} geladen.");
        }
    }
}