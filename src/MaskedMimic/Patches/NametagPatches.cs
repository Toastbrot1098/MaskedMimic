using GameNetcodeStuff;
using HarmonyLib;

namespace MaskedMimic.Patches
{
    // Namensschilder verraten sonst, wer ein echter Spieler ist. Wir blocken sie fuer alle.
    [HarmonyPatch(typeof(PlayerControllerB), nameof(PlayerControllerB.ShowNameBillboard))]
    internal static class NametagPatches
    {
        [HarmonyPrefix]
        private static bool Prefix()
        {
            if (!Plugin.HideNametags.Value)
                return true;

            // Im Orbit (keine aktive Runde) duerfen Namen optional wieder angezeigt werden.
            var round = StartOfRound.Instance;
            if (Plugin.ShowNametagsInOrbit.Value && round != null && round.inShipPhase)
                return true;

            return false;
        }
    }
}