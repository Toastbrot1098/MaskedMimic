using BepInEx;
using BepInEx.Logging;

namespace MaskedMimic
{
    public static class PluginInfo
    {
        public const string Guid = "com.lopix.maskedmimic";
        public const string Name = "MaskedMimic";
        public const string Version = "0.1.0";
    }

    [BepInPlugin(PluginInfo.Guid, PluginInfo.Name, PluginInfo.Version)]
    public class Plugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;

        private void Awake()
        {
            Log = Logger;
            Log.LogInfo($"{PluginInfo.Name} {PluginInfo.Version} geladen.");
        }
    }
}