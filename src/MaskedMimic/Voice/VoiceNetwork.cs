using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace MaskedMimic.Voice
{
    // Eigene Netzwerk-Nachrichten fuer Audio: grosse Daten werden in kleine Stuecke zerlegt und wieder zusammengesetzt.
    //  - Clip (Client -> Host): Mikro-Ausschnitte eines Spielers
    //  - Speech (Host -> alle): gesprochener Satz eines Mimics
    internal static class VoiceNetwork
    {
        private const int ChunkSize = 4000;
        private static readonly string ClipMessage = PluginInfo.Guid + ".VoiceClip";
        private static readonly string SpeechMessage = PluginInfo.Guid + ".VoiceSpeech";

        private sealed class Assembly
        {
            public byte[] Data;
            public int Received;
            public int Rate;
            public ulong NetId;
        }

        private static readonly Dictionary<string, Assembly> Pending = new Dictionary<string, Assembly>();
        private static NetworkManager registeredFor;
        private static int nextId = 1;

        public static void EnsureRegistered()
        {
            var network = NetworkManager.Singleton;
            if (network == null || !network.IsListening || network.CustomMessagingManager == null)
            {
                registeredFor = null;
                return;
            }

            if (registeredFor == network) return;
            network.CustomMessagingManager.RegisterNamedMessageHandler(ClipMessage, OnClip);
            network.CustomMessagingManager.RegisterNamedMessageHandler(SpeechMessage, OnSpeech);
            registeredFor = network;
            Pending.Clear();
        }

        // ---------- Senden ----------

        // Client -> Host (oder direkt, wenn wir selbst der Host sind).
        public static void SendClip(byte[] pcm16, int rate)
        {
            var network = NetworkManager.Singleton;
            if (network == null || !network.IsListening) return;

            if (network.IsServer)
            {
                var local = GameNetworkManager.Instance != null ? GameNetworkManager.Instance.localPlayerController : null;
                if (local != null) VoiceHost.HandleClip(local.playerUsername, pcm16, rate);
                return;
            }

            SendChunks(network, ClipMessage, NetworkManager.ServerClientId, 0UL, pcm16, rate);
        }

        // Host -> alle Clients.
        public static void BroadcastSpeech(ulong maskedNetworkId, byte[] wav)
        {
            var network = NetworkManager.Singleton;
            if (network == null || !network.IsServer) return;
            SendChunks(network, SpeechMessage, null, maskedNetworkId, wav, 0);
        }

        private static void SendChunks(NetworkManager network, string message, ulong? target, ulong netId, byte[] data, int rate)
        {
            int id = nextId++;
            for (int offset = 0; offset < data.Length; offset += ChunkSize)
            {
                int length = Math.Min(ChunkSize, data.Length - offset);
                var chunk = new byte[length];
                Buffer.BlockCopy(data, offset, chunk, 0, length);

                using (var writer = new FastBufferWriter(ChunkSize + 128, Allocator.Temp))
                {
                    writer.WriteValueSafe(id);
                    writer.WriteValueSafe(netId);
                    writer.WriteValueSafe(rate);
                    writer.WriteValueSafe(data.Length);
                    writer.WriteValueSafe(offset);
                    writer.WriteValueSafe(chunk);
                    if (target.HasValue)
                        network.CustomMessagingManager.SendNamedMessage(message, target.Value, writer, NetworkDelivery.ReliableSequenced);
                    else
                        network.CustomMessagingManager.SendNamedMessageToAll(message, writer, NetworkDelivery.ReliableSequenced);
                }
            }
        }

        // ---------- Empfangen ----------

        private static bool Receive(ulong sender, FastBufferReader reader, out Assembly done)
        {
            reader.ReadValueSafe(out int id);
            reader.ReadValueSafe(out ulong netId);
            reader.ReadValueSafe(out int rate);
            reader.ReadValueSafe(out int total);
            reader.ReadValueSafe(out int offset);
            reader.ReadValueSafe(out byte[] chunk);

            done = null;
            if (total <= 0 || total > 8 * 1024 * 1024 || offset < 0 || offset + chunk.Length > total) return false;

            string key = sender + ":" + id;
            if (!Pending.TryGetValue(key, out var assembly))
            {
                assembly = new Assembly { Data = new byte[total], Rate = rate, NetId = netId };
                Pending[key] = assembly;
            }

            Buffer.BlockCopy(chunk, 0, assembly.Data, offset, chunk.Length);
            assembly.Received += chunk.Length;
            if (assembly.Received < total) return false;

            Pending.Remove(key);
            done = assembly;
            return true;
        }

        private static void OnClip(ulong sender, FastBufferReader reader)
        {
            var network = NetworkManager.Singleton;
            if (network == null || !network.IsServer) return;
            if (!Receive(sender, reader, out var clip)) return;
            VoiceHost.HandleClipFromClient(sender, clip.Data, clip.Rate);
        }

        private static void OnSpeech(ulong sender, FastBufferReader reader)
        {
            if (!Receive(sender, reader, out var speech)) return;
            VoiceTest.Instance?.StartCoroutine(PlaySpeechWhenReady(speech.NetId, speech.Data));
        }

        private static IEnumerator PlaySpeechWhenReady(ulong netId, byte[] wav)
        {
            float waited = 0f;
            while (waited < 10f)
            {
                var network = NetworkManager.Singleton;
                if (network != null && network.SpawnManager.SpawnedObjects.TryGetValue(netId, out var networkObject))
                {
                    MimicVoicePlayer.Play(networkObject.transform, wav, "von Host empfangen");
                    yield break;
                }
                waited += Time.deltaTime;
                yield return null;
            }
        }
    }
}