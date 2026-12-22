using UnityEngine;

namespace MaskedMimic.Mimicry
{
    // Traegt den Mimic mit dem Namen des Originals in die Liste des Schiffscomputers ein.
    internal static class MimicRadar
    {
        public static Transform Register(MaskedPlayerEnemy masked, string playerName)
        {
            var screen = StartOfRound.Instance?.mapScreen;
            var networkObject = masked.thisNetworkObject;
            if (screen == null || networkObject == null)
                return null;

            Transform target = networkObject.transform;
            // Das Spiel haengt bei doppelten Namen eine Ziffer an ("Name2"), das wuerde den Mimic verraten.
            screen.AddTransformAsTargetToRadar(target, playerName, true);
            screen.ChangeNameOfTargetTransform(target, playerName);
            screen.SyncOrderOfRadarBoostersInList();
            return target;
        }
    }
}