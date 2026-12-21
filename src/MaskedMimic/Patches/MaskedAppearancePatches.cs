using GameNetcodeStuff;
using HarmonyLib;
using UnityEngine;

namespace MaskedMimic.Patches
{
    // Optisches Aufraeumen der Masked-Gegner: ohne Maske, ohne Zombie-Arme.
    [HarmonyPatch(typeof(MaskedPlayerEnemy))]
    internal static class MaskedAppearancePatches
    {
        [HarmonyPostfix]
        [HarmonyPatch(nameof(MaskedPlayerEnemy.Start))]
        private static void StartPostfix(MaskedPlayerEnemy __instance)
        {
            ApplyMaskHiding(__instance);
            if (Plugin.StabilizeRadarDot.Value)
                MaskedMimic.Visuals.RadarDotStabilizer.Attach(__instance);
        }

        [HarmonyPostfix]
        [HarmonyPatch(nameof(MaskedPlayerEnemy.SetMaskType))]
        private static void SetMaskTypePostfix(MaskedPlayerEnemy __instance) => ApplyMaskHiding(__instance);

        [HarmonyPostfix]
        [HarmonyPatch(nameof(MaskedPlayerEnemy.SetMaskGlow))]
        private static void SetMaskGlowPostfix(MaskedPlayerEnemy __instance) => ApplyMaskHiding(__instance);

        [HarmonyPostfix]
        [HarmonyPatch(nameof(MaskedPlayerEnemy.Update))]
        private static void UpdatePostfix(MaskedPlayerEnemy __instance)
        {
            if (!Plugin.HideZombieArms.Value || __instance.creatureAnimator == null)
                return;
            __instance.creatureAnimator.SetBool("HandsOut", false);
        }

        private static void ApplyMaskHiding(MaskedPlayerEnemy masked)
        {
            if (!Plugin.HideMask.Value || masked == null)
                return;

            if (masked.maskTypes != null)
                foreach (var mask in masked.maskTypes)
                    if (mask != null) mask.SetActive(false);

            if (masked.maskEyesGlow != null)
                foreach (var glow in masked.maskEyesGlow)
                    if (glow != null) glow.enabled = false;

            if (masked.maskEyesGlowLight != null)
                masked.maskEyesGlowLight.enabled = false;
        }
    }
}