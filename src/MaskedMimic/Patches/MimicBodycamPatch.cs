using HarmonyLib;
using MaskedMimic.Mimicry;
using UnityEngine;

namespace MaskedMimic.Patches
{
    // Der Monitor zeigt bei Eintraegen ohne Spieler eine Kamera von vorne auf den Koerper.
    // Fuer Mimics bauen wir eine ruhige Kamera wie bei echten Spielern:
    // Position und Drehung kommen vom Koerper (nicht vom wackelnden Kopfknochen), Blickwinkel wird geglaettet.
    [HarmonyPatch(typeof(ManualCameraRenderer), "LateUpdate")]
    internal static class MimicBodycamPatch
    {
        private const float EyeHeight = 1.6f;
        private const float MaxPitch = 25f;
        private const float Smoothing = 10f;

        private static MaskedPlayerEnemy lastMasked;
        private static float smoothYaw;
        private static float smoothPitch;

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
            var cam = __instance.headMountedCam;
            if (masked == null || cam == null)
                return;

            float yaw = masked.transform.eulerAngles.y;
            float pitch = 0f;
            if (masked.headTiltTarget != null)
                pitch = Mathf.Clamp(NormalizeAngle(masked.headTiltTarget.localEulerAngles.x), -MaxPitch, MaxPitch);

            if (lastMasked != masked)
            {
                lastMasked = masked;
                smoothYaw = yaw;
                smoothPitch = pitch;
            }
            else
            {
                float k = 1f - Mathf.Exp(-Smoothing * Time.deltaTime);
                smoothYaw = Mathf.LerpAngle(smoothYaw, yaw, k);
                smoothPitch = Mathf.Lerp(smoothPitch, pitch, k);
            }

            var rotation = Quaternion.Euler(smoothPitch, smoothYaw, 0f);
            cam.transform.position = masked.transform.position + Vector3.up * EyeHeight + rotation * Vector3.forward * 0.1f;
            cam.transform.rotation = rotation;
            // Gleiche Kamera-Neigung wie beim Kopf eines echten Spielers.
            cam.transform.Rotate(14.656f, -4.93f, 0f, Space.Self);
        }

        private static float NormalizeAngle(float angle)
        {
            angle %= 360f;
            return angle > 180f ? angle - 360f : angle;
        }
    }
}