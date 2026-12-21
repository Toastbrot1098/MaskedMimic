using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MaskedMimic.Visuals
{
    // Der Richtungsanzeiger des Radar-Punkts haengt beim Masked an einem animierten Knochen und zappelt wild.
    // Wir merken uns seine Pose relativ zum Masked-Root (bevor die Animation laeuft) und setzen sie jeden Frame zurueck.
    internal class RadarDotStabilizer : MonoBehaviour
    {
        private struct Entry
        {
            public Transform Target;
            public Vector3 LocalPosition;
            public Quaternion LocalRotation;
        }

        private readonly List<Entry> entries = new List<Entry>();

        public static void Attach(MaskedPlayerEnemy masked)
        {
            if (masked == null || masked.GetComponent<RadarDotStabilizer>() != null)
                return;

            // Die Ebene des Radar-Punkts kennen wir vom echten Spieler (dessen Richtungsanzeiger).
            int layer = -1;
            var indicator = GameNetworkManager.Instance?.localPlayerController?.mapRadarDirectionIndicator;
            if (indicator != null)
                layer = indicator.gameObject.layer;
            if (layer < 0)
                layer = LayerMask.NameToLayer("MapRadar");
            if (layer < 0)
            {
                Plugin.Log.LogWarning("Radar-Ebene nicht gefunden - Radar-Fix uebersprungen.");
                return;
            }

            masked.gameObject.AddComponent<RadarDotStabilizer>().Init(layer);
        }

        private void Init(int layer)
        {
            var root = transform;
            foreach (var renderer in GetComponentsInChildren<Renderer>(true).Where(r => r.gameObject.layer == layer))
            {
                var t = renderer.transform;
                entries.Add(new Entry
                {
                    Target = t,
                    LocalPosition = root.InverseTransformPoint(t.position),
                    LocalRotation = Quaternion.Inverse(root.rotation) * t.rotation
                });
            }

            if (entries.Count > 0)
            {
                Plugin.Log.LogInfo("Radar-Fix: " + entries.Count + " Objekt(e) stabilisiert: " +
                                   string.Join(", ", entries.Select(e => e.Target.name)));
            }
            else
            {
                var layers = GetComponentsInChildren<Renderer>(true)
                    .Select(r => r.gameObject.name + ":" + LayerMask.LayerToName(r.gameObject.layer))
                    .Distinct();
                Plugin.Log.LogWarning("Radar-Fix: keine Radar-Objekte am Masked gefunden. Renderer: " + string.Join(", ", layers));
            }
        }

        private void LateUpdate()
        {
            var root = transform;
            foreach (var entry in entries)
            {
                if (entry.Target == null) continue;
                entry.Target.SetPositionAndRotation(
                    root.TransformPoint(entry.LocalPosition),
                    root.rotation * entry.LocalRotation);
            }
        }
    }
}