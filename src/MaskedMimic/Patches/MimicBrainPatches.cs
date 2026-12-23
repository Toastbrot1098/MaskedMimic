using GameNetcodeStuff;
using HarmonyLib;
using MaskedMimic.Behavior;
using MaskedMimic.Mimicry;
using UnityEngine;

namespace MaskedMimic.Patches
{
    [HarmonyPatch(typeof(MaskedPlayerEnemy))]
    internal static class MimicBrainPatches
    {
        // Solange die Brain steuert (Tarnung, Rueckzug), laeuft die Vanilla-KI nicht.
        [HarmonyPrefix]
        [HarmonyPatch(nameof(MaskedPlayerEnemy.DoAIInterval))]
        private static bool DoAIIntervalPrefix(MaskedPlayerEnemy __instance)
        {
            var brain = __instance.GetComponent<MimicBrain>();
            if (brain == null || brain.Mode == BrainMode.Exposed)
                return true;

            brain.Tick();
            return false;
        }

        // Ein getarnter Mimic darf niemanden durch Beruehrung toeten.
        [HarmonyPrefix]
        [HarmonyPatch(nameof(MaskedPlayerEnemy.OnCollideWithPlayer))]
        private static bool CollidePrefix(MaskedPlayerEnemy __instance)
        {
            if (!BrainConfig.Enabled.Value) return true;
            return !(__instance.GetComponent<MimicMarker>() != null && __instance.currentBehaviourStateIndex == 0);
        }

        [HarmonyPostfix]
        [HarmonyPatch(nameof(MaskedPlayerEnemy.HitEnemy))]
        private static void HitPostfix(MaskedPlayerEnemy __instance, PlayerControllerB playerWhoHit)
        {
            __instance.GetComponent<MimicBrain>()?.Expose(playerWhoHit, "geschlagen");
        }
    }
}