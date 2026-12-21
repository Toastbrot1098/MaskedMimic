using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;

namespace MaskedMimic
{
    public static class PluginInfo
    {
        public const string Guid = "com.lopix.maskedmimic";
        public const string Name = "MaskedMimic";
        public const string Version = "0.2.0";
    }

    [BepInPlugin(PluginInfo.Guid, PluginInfo.Name, PluginInfo.Version)]
    public class Plugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;
        internal static Harmony Harmony;

        internal static ConfigEntry<bool> HideMask;
        internal static ConfigEntry<bool> HideZombieArms;
        internal static ConfigEntry<bool> HideNametags;
        internal static ConfigEntry<bool> ShowNametagsInOrbit;

        private void Awake()
        {
            Log = Logger;

            HideMask = Config.Bind("Appearance", "HideMask", true,
                "Hides the mask (and its glowing eyes) of masked enemies so they look like normal players.");
            HideZombieArms = Config.Bind("Appearance", "HideZombieArms", true,
                "Prevents masked enemies from raising their arms (zombie pose).");
            HideNametags = Config.Bind("Nametags", "HideNametags", true,
                "Hides the nametags of ALL players, so nobody can tell players and mimics apart by name.");
            ShowNametagsInOrbit = Config.Bind("Nametags", "ShowNametagsInOrbit", true,
                "Shows nametags again while everyone is on the ship in orbit (no active round).");

            Harmony = new Harmony(PluginInfo.Guid);
            Harmony.PatchAll();

            Log.LogInfo($"{PluginInfo.Name} {PluginInfo.Version} geladen.");
        }
    }
}