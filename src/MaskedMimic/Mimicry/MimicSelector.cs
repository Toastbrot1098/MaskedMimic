using System.Linq;
using GameNetcodeStuff;
using UnityEngine;

namespace MaskedMimic.Mimicry
{
    public enum MimicSelection
    {
        NotNearby,
        Random
    }

    // Host: waehlt aus, welchen Spieler ein neuer Masked kopiert.
    internal static class MimicSelector
    {
        public static PlayerControllerB Pick(Vector3 maskedPosition)
        {
            var round = StartOfRound.Instance;
            if (round == null) return null;

            var candidates = round.allPlayerScripts
                .Where(p => p != null && (p.isPlayerControlled || (Plugin.MimicIncludeDead.Value && p.isPlayerDead && p.deadBody != null)))
                .ToList();
            if (candidates.Count == 0) return null;

            if (Plugin.MimicSelectionMode.Value == MimicSelection.NotNearby)
            {
                float distance = Plugin.MimicNotNearbyDistance.Value;
                var far = candidates.Where(p => Vector3.Distance(PositionOf(p), maskedPosition) > distance).ToList();
                if (far.Count > 0)
                    candidates = far;
            }

            return candidates[Random.Range(0, candidates.Count)];
        }

        private static Vector3 PositionOf(PlayerControllerB player)
        {
            if (player.isPlayerDead && player.deadBody != null)
                return player.deadBody.transform.position;
            return player.transform.position;
        }
    }
}