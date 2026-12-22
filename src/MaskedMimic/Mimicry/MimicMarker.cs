using GameNetcodeStuff;
using UnityEngine;

namespace MaskedMimic.Mimicry
{
    // Markiert einen Masked, der einen bestimmten Spieler kopiert (auch tote Spieler).
    internal class MimicMarker : MonoBehaviour
    {
        public PlayerControllerB Target;
        public Transform RadarTransform;

        private void OnDestroy()
        {
            if (RadarTransform != null)
                StartOfRound.Instance?.mapScreen?.RemoveTargetFromRadar(RadarTransform);
        }
    }
}