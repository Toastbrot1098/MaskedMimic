using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using Dissonance.Audio.Capture;
using NAudio.Wave;
using UnityEngine;

namespace MaskedMimic.Voice
{
    // Jeder Client: schneidet mit Erlaubnis (RecordMyVoice = Yes) Sprachausschnitte vom eigenen Mikro mit
    // und schickt sie an den Host. Es wird nur aufgenommen, wenn der Spieler wirklich spricht (Push-to-Talk beachtet).
    internal class VoiceRecorder : MonoBehaviour
    {
        private const int TargetRate = 24000;
        private const double MinSeconds = 2.0;
        private const double MaxSegmentSeconds = 12.0;
        private const double EndSilenceSeconds = 0.6;

        private readonly Listener listener = new Listener();
        private IMicrophoneCapture subscribedTo;
        private double sentSeconds;

        private void Update()
        {
            bool want = Plugin.RecordMyVoice.Value == "Yes" && sentSeconds < Plugin.VoiceMaxSecondsPerSession.Value;
            var comms = StartOfRound.Instance != null ? StartOfRound.Instance.voiceChatModule : null;
            var capture = comms != null ? comms.MicrophoneCapture : null;

            if (want && capture != null && subscribedTo != capture)
            {
                if (subscribedTo != null) subscribedTo.Unsubscribe(listener);
                capture.Subscribe(listener);
                subscribedTo = capture;
                Plugin.Log.LogInfo("Stimmaufnahme aktiv (nur gesprochene Ausschnitte, mit deiner Erlaubnis).");
            }
            else if ((!want || capture == null) && subscribedTo != null)
            {
                subscribedTo.Unsubscribe(listener);
                subscribedTo = null;
                listener.Reset();
            }

            var local = GameNetworkManager.Instance != null ? GameNetworkManager.Instance.localPlayerController : null;
            listener.Muted = comms == null || comms.IsMuted || local == null || local.isPlayerDead;
            listener.Threshold = Plugin.VoiceRecordThreshold.Value;

            while (listener.Completed.TryDequeue(out var segment))
            {
                byte[] pcm = ToPcm16(segment.Samples, segment.Rate, TargetRate);
                sentSeconds += pcm.Length / 2.0 / TargetRate;
                VoiceNetwork.SendClip(pcm, TargetRate);
            }
        }

        private void OnDestroy()
        {
            if (subscribedTo != null) subscribedTo.Unsubscribe(listener);
        }

        // Mittelwert-Filter beim Runterrechnen, dann 16-bit.
        private static byte[] ToPcm16(float[] mono, int srcRate, int dstRate)
        {
            double ratio = srcRate / (double)dstRate;
            int outCount = (int)(mono.Length / ratio);
            var bytes = new byte[outCount * 2];
            for (int i = 0; i < outCount; i++)
            {
                int start = (int)(i * ratio);
                int end = Math.Max(start + 1, Math.Min(mono.Length, (int)((i + 1) * ratio)));
                float sum = 0f;
                for (int j = start; j < end; j++) sum += mono[j];
                float value = Mathf.Clamp(sum / (end - start), -1f, 1f);
                BitConverter.GetBytes((short)(value * 32767f)).CopyTo(bytes, i * 2);
            }
            return bytes;
        }

        internal struct Segment
        {
            public float[] Samples;
            public int Rate;
        }

        private sealed class Listener : IMicrophoneSubscriber
        {
            public volatile bool Muted;
            public volatile float Threshold = 0.01f;
            public readonly ConcurrentQueue<Segment> Completed = new ConcurrentQueue<Segment>();

            private readonly object gate = new object();
            private readonly List<float> buffer = new List<float>();
            private bool active;
            private double silence;

            public void ReceiveMicrophoneData(ArraySegment<float> data, WaveFormat format)
            {
                int channels = Math.Max(1, format.Channels);
                int rate = format.SampleRate;
                int frames = data.Count / channels;
                if (frames <= 0) return;

                var mono = new float[frames];
                double energy = 0;
                for (int i = 0; i < frames; i++)
                {
                    float sum = 0f;
                    for (int c = 0; c < channels; c++) sum += data.Array[data.Offset + i * channels + c];
                    mono[i] = sum / channels;
                    energy += mono[i] * mono[i];
                }
                double rms = Math.Sqrt(energy / frames);
                double dt = frames / (double)rate;
                bool voiced = !Muted && rms > Threshold;

                lock (gate)
                {
                    if (voiced)
                    {
                        active = true;
                        silence = 0;
                        buffer.AddRange(mono);
                    }
                    else if (active)
                    {
                        buffer.AddRange(mono);
                        silence += dt;
                        if (silence >= EndSilenceSeconds || Muted) Finish(rate);
                    }

                    if (active && buffer.Count / (double)rate >= MaxSegmentSeconds) Finish(rate);
                }
            }

            private void Finish(int rate)
            {
                int trailing = (int)(silence * rate);
                int length = Math.Max(0, buffer.Count - trailing);
                double seconds = length / (double)rate;
                if (seconds >= MinSeconds)
                {
                    var samples = new float[length];
                    buffer.CopyTo(0, samples, 0, length);
                    float peak = 0f;
                    for (int i = 0; i < samples.Length; i++) peak = Math.Max(peak, Math.Abs(samples[i]));
                    if (peak < 0.99f) Completed.Enqueue(new Segment { Samples = samples, Rate = rate });
                }
                buffer.Clear();
                active = false;
                silence = 0;
            }

            public void Reset()
            {
                lock (gate)
                {
                    buffer.Clear();
                    active = false;
                    silence = 0;
                }
            }
        }
    }
}