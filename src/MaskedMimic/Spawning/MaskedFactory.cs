using System.Linq;
using Unity.Netcode;
using UnityEngine;

namespace MaskedMimic.Spawning
{
    // Gemeinsame Spawn-Hilfe (nur Host). Erzeugt einen Masked und gibt seine Komponente zurueck.
    internal static class MaskedFactory
    {
        private static EnemyType maskedType;

        public static MaskedPlayerEnemy Spawn(Vector3 position, float yRot)
        {
            if (maskedType == null)
                maskedType = Resources.FindObjectsOfTypeAll<EnemyType>()
                    .FirstOrDefault(t => t.enemyPrefab != null && t.enemyPrefab.GetComponent<MaskedPlayerEnemy>() != null);

            if (maskedType == null)
            {
                Plugin.Log.LogError("EnemyType des Masked nicht gefunden.");
                return null;
            }

            NetworkObjectReference reference = RoundManager.Instance.SpawnEnemyGameObject(position, yRot, -1, maskedType);
            if (!reference.TryGet(out NetworkObject networkObject))
                return null;

            Plugin.Log.LogInfo($"Masked gespawnt bei {position}");
            return networkObject.GetComponent<MaskedPlayerEnemy>() ?? networkObject.GetComponentInChildren<MaskedPlayerEnemy>();
        }
    }
}