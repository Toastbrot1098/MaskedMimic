using MaskedMimic.Mimicry;
using HarmonyLib;
using UnityEngine;

namespace MaskedMimic.Patches
{
    // Der Monitor zeigt bei Eintraegen ohne Spieler eine Kamera von vorne auf den Koerper.
    // Fuer Mimics setzen wir sie wie bei echten Spielern an den Kopf.
    [HarmonyPatch(typeof(ManualCameraRenderer), "LateUpdate")]
    internal static class MimicBodycamPatch
    {
        [HarmonyPostfix]
        private static void Postfix(ManualCameraRenderer __instance)
        {
            if (!Plugin.FixMimicBodycam.Value || __instance.targetedPlayer != null)
                return;

            var targets = __instance.radarTargets;
            int index = __instance.targetTransformIndex;
            if (targets == null || index < 0 || index >= targets.Count || targets[index] == null)
                return;

            var targetTransform = targets[index].transform;
            if (targetTransform == null)
                return;

            var marker = targetTransform.GetComponent<MimicMarker>() ?? targetTransform.GetComponentInChildren<MimicMarker>();
            var masked = marker != null ? marker.GetComponent<MaskedPlayerEnemy>() : null;
            var head = masked != null ? masked.GetRadarHeadTransform() : null;
            if (head == null)
                return;

            var cam = __instance.headMountedCam;
            if (cam == null)
                return;

            // Gleiche Abstaende wie beim Kopf eines echten Spielers.
            cam.transform.position = head.position + head.up * 0.237f + head.forward * 0.1f;
            cam.transform.rotation = head.rotation;
            cam.transform.Rotate(14.656f, -4.93f, 0f, Space.Self);
        }
    }
}