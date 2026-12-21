using System.Collections;
using System.Linq;
using GameNetcodeStuff;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

namespace MaskedMimic.Spawning
{
    // Laeuft nur beim Host: wuerfelt pro Runde die Spawn-Chancen aus und bietet den Debug-Spawn per Taste.
    internal class SpawnController : MonoBehaviour
    {
        private bool wasLanded;
        private EnemyType maskedType;

        private void Update()
        {
            var round = StartOfRound.Instance;
            var network = NetworkManager.Singleton;
            if (round == null || network == null || !network.IsServer)
            {
                wasLanded = false;
                return;
            }

            bool landed = round.shipHasLanded && !round.shipIsLeaving && !round.inShipPhase;
            if (landed && !wasLanded)
                OnRoundStarted();
            else if (!landed && wasLanded)
                StopAllCoroutines();
            wasLanded = landed;

            HandleDebugKey(round);
        }

        private void OnRoundStarted()
        {
            bool indoor = Random.Range(0f, 100f) < Plugin.SpawnChanceIndoor.Value;
            bool outdoor = Random.Range(0f, 100f) < Plugin.SpawnChanceOutdoor.Value;
            Plugin.Log.LogInfo($"Runde gestartet: Masked drinnen={indoor}, draussen={outdoor}");

            if (indoor) StartCoroutine(SpawnAfterDelay(outdoor: false));
            if (outdoor) StartCoroutine(SpawnAfterDelay(outdoor: true));
        }

        private IEnumerator SpawnAfterDelay(bool outdoor)
        {
            float min = Mathf.Min(Plugin.SpawnDelayMin.Value, Plugin.SpawnDelayMax.Value);
            float max = Mathf.Max(Plugin.SpawnDelayMin.Value, Plugin.SpawnDelayMax.Value);
            yield return new WaitForSeconds(Random.Range(min, max));

            var round = StartOfRound.Instance;
            if (round == null || !round.shipHasLanded || round.shipIsLeaving)
                yield break;

            if (outdoor) SpawnOutdoor(); else SpawnIndoor();
        }

        private void SpawnIndoor()
        {
            var vents = RoundManager.Instance.allEnemyVents;
            var free = vents?.Where(v => v != null && v.floorNode != null && !v.occupied).ToArray();
            if (free == null || free.Length == 0)
            {
                Plugin.Log.LogWarning("Kein freier Vent gefunden - Masked drinnen nicht gespawnt.");
                return;
            }

            var vent = free[Random.Range(0, free.Length)];
            if (SpawnMasked(vent.floorNode.position, vent.floorNode.eulerAngles.y))
                vent.OpenVentClientRpc();
        }

        private void SpawnOutdoor()
        {
            var nodes = RoundManager.Instance.outsideAINodes;
            if (nodes == null || nodes.Length == 0)
            {
                Plugin.Log.LogWarning("Keine Outdoor-AI-Nodes gefunden - Masked draussen nicht gespawnt.");
                return;
            }

            var players = StartOfRound.Instance.allPlayerScripts
                .Where(p => p != null && p.isPlayerControlled && !p.isPlayerDead).ToArray();

            Vector3 chosen = nodes[Random.Range(0, nodes.Length)].transform.position;
            for (int i = 0; i < 30; i++)
            {
                var candidate = nodes[Random.Range(0, nodes.Length)].transform.position;
                if (players.All(p => Vector3.Distance(p.transform.position, candidate) > 25f))
                {
                    chosen = candidate;
                    break;
                }
            }

            if (NavMesh.SamplePosition(chosen, out var hit, 6f, NavMesh.AllAreas))
                chosen = hit.position;
            SpawnMasked(chosen, Random.Range(0f, 360f));
        }

        private void HandleDebugKey(StartOfRound round)
        {
            if (!Plugin.DebugSpawnEnabled.Value) return;
            var keyboard = Keyboard.current;
            if (keyboard == null || !keyboard[Plugin.DebugSpawnKey.Value].wasPressedThisFrame) return;

            var player = GameNetworkManager.Instance?.localPlayerController;
            if (player == null || player.isTypingChat || player.inTerminalMenu || player.isPlayerDead) return;
            if (!round.shipHasLanded)
            {
                HUDManager.Instance?.DisplayTip("MaskedMimic", "Spawn nur waehrend einer aktiven Runde moeglich.");
                return;
            }

            Vector3 pos = player.transform.position + player.transform.forward * 3f;
            if (NavMesh.SamplePosition(pos, out var hit, 4f, NavMesh.AllAreas))
                pos = hit.position;
            else
                pos = player.transform.position;

            if (SpawnMasked(pos, player.transform.eulerAngles.y + 180f))
                HUDManager.Instance?.DisplayTip("MaskedMimic", "Masked gespawnt.");
        }

        private bool SpawnMasked(Vector3 position, float yRot)
        {
            if (maskedType == null)
                maskedType = Resources.FindObjectsOfTypeAll<EnemyType>()
                    .FirstOrDefault(t => t.enemyPrefab != null && t.enemyPrefab.GetComponent<MaskedPlayerEnemy>() != null);

            if (maskedType == null)
            {
                Plugin.Log.LogError("EnemyType des Masked nicht gefunden.");
                return false;
            }

            RoundManager.Instance.SpawnEnemyGameObject(position, yRot, -1, maskedType);
            Plugin.Log.LogInfo($"Masked gespawnt bei {position}");
            return true;
        }
    }
}