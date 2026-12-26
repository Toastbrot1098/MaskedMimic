using UnityEngine;

namespace MaskedMimic.Voice
{
    // Spielt gesprochene Mimic-Audiodaten (WAV) als 3D-Ton am Kopf des Masked ab.
    internal static class MimicVoicePlayer
    {
        public static void Play(Transform parent, byte[] wav, string label)
        {
            if (parent == null || !WavUtil.TryDecode(wav, out var samples, out int rate))
            {
                Plugin.Log.LogWarning("Mimic-Stimme: Audio konnte nicht abgespielt werden.");
                return;
            }

            var clip = AudioClip.Create("MimicVoice", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);

            var go = new GameObject("MimicVoice");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.up * 1.6f;
            var source = go.AddComponent<AudioSource>();
            source.clip = clip;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 4f;
            source.maxDistance = 40f;
            source.volume = 1f;
            source.Play();
            Object.Destroy(go, clip.length + 1f);

            Plugin.Log.LogInfo($"Mimic spricht ({label}, {clip.length:0.0}s Audio).");
        }
    }
}