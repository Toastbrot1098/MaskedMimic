using System.Collections;
using GameNetcodeStuff;
using MaskedMimic.Behavior;
using MaskedMimic.Spawning;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace MaskedMimic.Mimicry
{
    // Host entscheidet, wen ein Masked kopiert, und sagt es allen Clients per eigener Netzwerk-Nachricht.
    internal static class MimicNetwork
    {
        private static readonly string MessageName = PluginInfo.Guid + ".AssignMimic";
        private static NetworkManager registeredFor;

        public static void EnsureRegistered()
        {
            var network = NetworkManager.Singleton;
            if (network == null || !network.IsListening || network.CustomMessagingManager == null)
            {
                registeredFor = null;
                return;
            }

            if (registeredFor == network) return;
            network.CustomMessagingManager.RegisterNamedMessageHandler(MessageName, OnMessage);
            registeredFor = network;
        }

        // Nur Host. Wird direkt nach dem Spawn aufgerufen, noch vor Start() des Masked.
        public static void AssignOnHost(MaskedPlayerEnemy masked, PlayerControllerB target)
        {
            // Vor Start() setzen, damit die Vanilla-Logik den Masked nicht als "ohne Spieler" markiert.
            masked.mimickingPlayer = target;
            masked.SetSuit(target.currentSuitID);
            SpawnController.Instance?.StartCoroutine(HostFinish(masked, target));
        }

        private static IEnumerator HostFinish(MaskedPlayerEnemy masked, PlayerControllerB target)
        {
            float waited = 0f;
            while (masked != null && masked.thisNetworkObject == null && waited < 20f)
            {
                waited += Time.deltaTime;
                yield return null;
            }

            if (masked == null || target == null) yield break;

            Apply(masked, target);
            Send(masked, target);

            if (BrainConfig.Enabled.Value && masked.GetComponent<MimicBrain>() == null)
                masked.gameObject.AddComponent<MimicBrain>().Init(masked);
        }

        // Host: weist einem bestehenden Mimic einen neuen Spieler zu (z. B. nach erneutem Tarnen).
        public static void Reassign(MaskedPlayerEnemy masked, PlayerControllerB target)
        {
            if (masked == null || target == null) return;
            masked.mimickingPlayer = target;
            Apply(masked, target);
            Send(masked, target);
        }

        internal static void Send(MaskedPlayerEnemy masked, PlayerControllerB target)
        {
            var network = NetworkManager.Singleton;
            if (network == null || !network.IsServer) return;

            using (var writer = new FastBufferWriter(16, Allocator.Temp))
            {
                writer.WriteValueSafe(masked.NetworkObjectId);
                writer.WriteValueSafe((int)target.playerClientId);
                network.CustomMessagingManager.SendNamedMessageToAll(MessageName, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        private static void OnMessage(ulong senderId, FastBufferReader reader)
        {
            reader.ReadValueSafe(out ulong networkObjectId);
            reader.ReadValueSafe(out int playerIndex);
            SpawnController.Instance?.StartCoroutine(ClientApply(networkObjectId, playerIndex));
        }

        private static IEnumerator ClientApply(ulong networkObjectId, int playerIndex)
        {
            MaskedPlayerEnemy masked = null;
            float waited = 0f;
            while (waited < 20f)
            {
                var network = NetworkManager.Singleton;
                if (network != null && network.SpawnManager.SpawnedObjects.TryGetValue(networkObjectId, out var networkObject))
                {
                    masked = networkObject.GetComponent<MaskedPlayerEnemy>() ?? networkObject.GetComponentInChildren<MaskedPlayerEnemy>();
                    if (masked != null && masked.thisNetworkObject != null)
                        break;
                }

                waited += Time.deltaTime;
                yield return null;
            }

            var players = StartOfRound.Instance?.allPlayerScripts;
            if (masked == null || players == null || playerIndex < 0 || playerIndex >= players.Length) yield break;

            Apply(masked, players[playerIndex]);
        }

        // Laeuft auf Host und Clients: gleicher Anzug, gleiche Cosmetics (ueber MoreCompany), Eintrag im Schiffscomputer.
        internal static void Apply(MaskedPlayerEnemy masked, PlayerControllerB target)
        {
            var marker = masked.GetComponent<MimicMarker>();
            if (marker != null && marker.Target == target) return;

            masked.mimickingPlayer = target;
            masked.SetSuit(target.currentSuitID);
            // MoreCompany haengt die Cosmetics an, sobald SetEnemyOutside mit gesetztem Vorbild laeuft.
            masked.SetEnemyOutside(masked.isOutside);

            if (marker == null)
            {
                marker = masked.gameObject.AddComponent<MimicMarker>();
            }
            else if (marker.RadarTransform != null)
            {
                StartOfRound.Instance?.mapScreen?.RemoveTargetFromRadar(marker.RadarTransform);
                marker.RadarTransform = null;
            }

            marker.Target = target;
            marker.RadarTransform = MimicRadar.Register(masked, target.playerUsername);

            Plugin.Log.LogInfo($"Masked kopiert jetzt {target.playerUsername}.");
        }
    }
}