using System.Collections.Generic;
using GameNetcodeStuff;
using UnityEngine;

namespace MaskedMimic.Behavior
{
    // Bewegungsmuster-Aufzeichnung (Roadmap Schritt 6, Version 1):
    // Zeichnet auf, wie der kopierte Spieler sich bewegt (Durchschnittsgeschwindigkeit,
    // Anteil Standzeit) und laesst den Mimic daran anpassen ("fauler" Spieler => fauler Mimic).
    // Nur Host-seitig, keine Netzwerk-Sync noetig (Verhalten ist host-authoritativ).
    internal class MovementStyle
    {
        private const float SampleInterval = 0.5f; // Sekunden zwischen Samples
        private const int MaxSamples = 60;        // Ringpuffer (~30 Sekunden Daten)
        private const float IdleThreshold = 0.5f; // m/s unter welchem der Spieler als "stehend" gilt

        private readonly Queue<float> speeds = new Queue<float>(MaxSamples);
        private float lastSample;
        private PlayerControllerB tracked;
        private Vector3 lastPos;
        private float idleSeconds;
        private float totalSeconds;

        // Anteil der Zeit, in der der Spieler fast stand (0..1)
        public float IdleRatio => totalSeconds <= 0f ? 0f : idleSeconds / totalSeconds;

        // Durchschnittsgeschwindigkeit in m/s (horizontal)
        public float AvgSpeed => speeds.Count == 0 ? 0f : AvgOf(speeds);

        public bool HasData => speeds.Count >= 5;

        public void Sample(PlayerControllerB player, float now)
        {
            if (player == null || !player.isPlayerControlled || player.isPlayerDead) return;

            if (tracked != player)
            {
                // Anderer Spieler: Puffer zuruecksetzen (anderer Bewegungstil)
                speeds.Clear();
                idleSeconds = 0f;
                totalSeconds = 0f;
                tracked = player;
                lastPos = player.transform.position;
                lastSample = now - SampleInterval; // naechster Tick samplet sofort
            }

            if (now - lastSample < SampleInterval) return;

            float dt = now - lastSample;
            lastSample = now;

            Vector3 pos = player.transform.position;
            Vector3 delta = pos - lastPos;
            lastPos = pos;
            float speed = new Vector3(delta.x, 0f, delta.z).magnitude / dt;

            speeds.Enqueue(speed);
            if (speeds.Count > MaxSamples) speeds.Dequeue();

            totalSeconds += dt;
            if (speed < IdleThreshold) idleSeconds += dt;
        }

        private static float AvgOf(Queue<float> q)
        {
            float sum = 0f;
            foreach (var v in q) sum += v;
            return sum / q.Count;
        }
    }
}