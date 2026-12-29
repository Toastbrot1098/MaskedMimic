using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GameNetcodeStuff;
using MaskedMimic.Behavior;
using MaskedMimic.Mimicry;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace MaskedMimic.Spawning
{
    // Nur Host: Stirbt ein Spieler, kann seine Leiche (per Chance) zum Masked werden,
    // sobald kein anderer lebender Spieler in der Naehe ist. Die Leiche verschwindet.
    internal class CorpseTracker : MonoBehaviour
    {
        private readonly HashSet<ulong> handled = new HashSet<ulong>();

        private void Update()
        {
            var round = StartOfRound.Instance;
            var network = NetworkManager.Singleton;
            if (round == null || network == null || !network.IsServer || !Plugin.CorpseEnabled.Value)
            {
                handled.Clear();
                return;
            }

            bool active = round.shipHasLanded && !round.shipIsLeaving && !round.inShipPhase;
            if (!active)
            {
                if (handled.Count > 0)
                {
                    handled.Clear();
                    StopAllCoroutines();
                }
                return;
            }

            foreach (var player in round.allPlayerScripts)
            {
                if (player == null) continue;
                ulong id = player.playerClientId;

                if (!player.isPlayerDead)
                {
                    handled.Remove(id);
                    continue;
                }

                if (player.deadBody == null || handled.Contains(id)) continue;
                handled.Add(id);

                if (player.redirectToEnemy != null) continue; // schon zum Mimic geworden (z. B. durch Vanilla-Maske)
                if (Random.Range(0f, 100f) >= Plugin.CorpseChance.Value) continue;

                Plugin.Log.LogInfo($"Leiche von {player.playerUsername} kann zum Masked werden (wartet auf freie Umgebung).");
                StartCoroutine(WaitAndConvert(player));
            }
        }

        private IEnumerator WaitAndConvert(PlayerControllerB dead)
        {
            while (true)
            {
                yield return new WaitForSeconds(1f);

                var round = StartOfRound.Instance;
                if (round == null || !round.shipHasLanded || round.shipIsLeaving)
                    yield break;

                var body = dead.deadBody;
                if (!dead.isPlayerDead || body == null || body.deactivated || body.isInShip || dead.redirectToEnemy != null)
                    yield break;

                Vector3 position = BodyPosition(body);
                if (AnyPlayerNear(round, dead, position))
                    continue;

                Convert(dead, body, position);
                yield break;
            }
        }

        private static Vector3 BodyPosition(DeadBodyInfo body)
        {
            if (body.bodyParts != null && body.bodyParts.Length > 0 && body.bodyParts[0] != null)
                return body.bodyParts[0].position;
            return body.transform.position;
        }

        private static bool AnyPlayerNear(StartOfRound round, PlayerControllerB dead, Vector3 position)
        {
            float radius = Plugin.CorpseNearbyRadius.Value;
            return round.allPlayerScripts.Any(p =>
                p != null && p != dead && p.isPlayerControlled && !p.isPlayerDead &&
                Vector3.Distance(p.transform.position, position) < radius);
        }

        private static void Convert(PlayerControllerB dead, DeadBodyInfo body, Vector3 position)
        {
            bool inFactory = position.y < -80f;
            Vector3 spawnPosition = NavMesh.SamplePosition(position, out var hit, 5f, NavMesh.AllAreas) ? hit.position : position;

            var masked = MaskedFactory.Spawn(spawnPosition, body.transform.eulerAngles.y, assignTarget: false);
            if (masked == null) return;

            // Gleiche Schritte wie die Vanilla-Maskenverwandlung (siehe MaskedPlayerEnemy), nur ohne Kill-Animation.
            masked.SetSuit(dead.currentSuitID);
            masked.mimickingPlayer = dead;
            masked.SetEnemyOutside(!inFactory);
            dead.redirectToEnemy = masked;
            body.DeactivateBody(setActive: false);
            masked.CreateMimicClientRpc(masked.NetworkObject, inFactory, (int)dead.playerClientId);

            // Initialisiere MimicBrain und sende Network-Message für Konsistenz mit normalem Mimic-Verhalten
            if (BrainConfig.Enabled.Value && masked.GetComponent<MimicBrain>() == null)
            {
                SpawnController.Instance?.StartCoroutine(InitializeBrain(masked, dead));
            }

            Plugin.Log.LogInfo($"Leiche von {dead.playerUsername} ist zum Masked geworden.");
        }

        private static IEnumerator InitializeBrain(MaskedPlayerEnemy masked, PlayerControllerB target)
        {
            // Warte bis Masked vollständig initialisiert ist
            float waited = 0f;
            while (masked != null && masked.thisNetworkObject == null && waited < 20f)
            {
                waited += Time.deltaTime;
                yield return null;
            }

            if (masked == null || target == null) yield break;

            // Apply cosmetics und Radar (wie bei normalem Mimic)
            MimicNetwork.Apply(masked, target);
            MimicNetwork.Send(masked, target);

            // Initialisiere Brain
            if (masked.GetComponent<MimicBrain>() == null)
                masked.gameObject.AddComponent<MimicBrain>().Init(masked);
        }
    }
}