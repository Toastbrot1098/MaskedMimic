using System;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using MaskedMimic.Mimicry;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MaskedMimic.Voice
{
    // Nur Host. Startet den KI-Server mit dem Spiel und bietet eine Testtaste:
    // Der naechste Mimic spricht einen Satz mit der Stimme des kopierten Spielers.
    internal class VoiceTest : MonoBehaviour
    {
        private static readonly string[] Phrases =
        {
            "Hey, ich habe da hinten etwas gefunden, kommt mal her.",
            "Wartet mal, habt ihr das auch gehört? Da war eben ein Geräusch.",
            "Ich glaube, hier drin ist es nicht sicher. Lasst uns lieber zurück zum Schiff gehen.",
            "Folgt mir einfach, ich kenne den Weg."
        };

        private readonly ConcurrentQueue<Action> mainThread = new ConcurrentQueue<Action>();
        private bool serverChecked;
        private bool busy;
        private float notServerSince = -1f;

        private void Update()
        {
            while (mainThread.TryDequeue(out var action)) action();

            if (!Plugin.VoiceEnabled.Value) return;

            var network = NetworkManager.Singleton;
            bool isHost = network != null && network.IsListening && network.IsServer;

            if (isHost)
            {
                notServerSince = -1f;
                if (!serverChecked && Plugin.VoiceAutoStart.Value)
                {
                    serverChecked = true;
                    Task.Run(async () =>
                    {
                        bool alreadyRunning = await AiClient.IsReadyAsync();
                        if (!alreadyRunning)
                            mainThread.Enqueue(() => { AiServer.Start(); Task.Run(WatchHealthAsync); });
                    });
                }
            }
            else
            {
                if (notServerSince < 0f) notServerSince = Time.time;
                if (serverChecked && Time.time - notServerSince > 10f)
                {
                    serverChecked = false;
                    AiServer.Stop();
                }
                return;
            }

            var keyboard = Keyboard.current;
            if (keyboard == null || !keyboard[Plugin.VoiceTestKey.Value].wasPressedThisFrame) return;

            var local = GameNetworkManager.Instance?.localPlayerController;
            if (local == null || local.isTypingChat || local.inTerminalMenu || busy) return;

            var marker = FindObjectsOfType<MimicMarker>()
                .Where(m => m != null && m.Target != null)
                .OrderBy(m => Vector3.Distance(m.transform.position, local.transform.position))
                .FirstOrDefault();
            if (marker == null || Vector3.Distance(marker.transform.position, local.transform.position) > 60f)
            {
                Tip("Kein Mimic in der Nähe.");
                return;
            }

            string playerId = marker.Target.playerUsername;
            string text = Phrases[UnityEngine.Random.Range(0, Phrases.Length)];
            busy = true;
            Task.Run(() => SpeakAsync(marker, playerId, text));
        }

        // Schreibt nach dem Start regelmaessig den Server-Status ins Log, bis er bereit ist (oder 10 Minuten um sind).
        private async Task WatchHealthAsync()
        {
            for (int i = 0; i < 30; i++)
            {
                await Task.Delay(20000);
                string health = await AiClient.HealthAsync();
                string exit = AiServer.ExitInfo();
                Plugin.Log.LogInfo("KI-Server Status: " + health + " | Prozess: " + exit);
                if (health.Contains("\"ready\":true") || exit.StartsWith("beendet")) return;
            }
        }

        private async Task SpeakAsync(MimicMarker marker, string playerId, string text)
        {
            try
            {
                if (!await AiClient.IsReadyAsync())
                {
                    mainThread.Enqueue(() => Tip("KI-Server noch nicht bereit."));
                    return;
                }

                string sample = Plugin.VoiceDevSample.Value;
                if (!string.IsNullOrWhiteSpace(sample) && File.Exists(sample))
                {
                    var status = await AiClient.VoiceStatusAsync(playerId);
                    if (!status.ready)
                    {
                        if (status.seconds < 10)
                            await AiClient.UploadClipAsync(playerId, File.ReadAllBytes(sample));
                        await AiClient.BuildVoiceAsync(playerId);
                    }
                }

                var started = DateTime.Now;
                byte[] wav = await AiClient.TtsAsync(playerId, text, Plugin.VoiceLanguage.Value);
                double took = (DateTime.Now - started).TotalSeconds;
                mainThread.Enqueue(() => Play(marker, wav, playerId, took));
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("Sprachtest fehlgeschlagen: " + e.Message);
                mainThread.Enqueue(() => Tip("Sprachtest fehlgeschlagen (siehe Log)."));
            }
            finally
            {
                mainThread.Enqueue(() => busy = false);
            }
        }

        private void Play(MimicMarker marker, byte[] wav, string playerId, double took)
        {
            if (marker == null || !WavUtil.TryDecode(wav, out var samples, out int rate))
            {
                Plugin.Log.LogWarning("Sprachtest: Audio konnte nicht abgespielt werden.");
                return;
            }

            var clip = AudioClip.Create("MimicVoice", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);

            var go = new GameObject("MimicVoice");
            go.transform.SetParent(marker.transform, false);
            go.transform.localPosition = Vector3.up * 1.6f;
            var source = go.AddComponent<AudioSource>();
            source.clip = clip;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 4f;
            source.maxDistance = 40f;
            source.volume = 1f;
            source.Play();
            Destroy(go, clip.length + 1f);

            Plugin.Log.LogInfo($"Mimic spricht als {playerId} ({clip.length:0.0}s Audio, Server brauchte {took:0.0}s).");
        }

        private static void Tip(string message) => HUDManager.Instance?.DisplayTip("MaskedMimic", message);

        private void OnApplicationQuit() => AiServer.Stop();
        private void OnDestroy() => AiServer.Stop();
    }
}