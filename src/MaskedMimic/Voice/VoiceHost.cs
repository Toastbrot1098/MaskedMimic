using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace MaskedMimic.Voice
{
    // Nur Host: nimmt Mikro-Clips entgegen und schickt sie an den KI-Server.
    // Die Stimmprofile werden erst NACH der Runde im Orbit neu gebaut (alle Clips bereinigen, klarste auswaehlen),
    // damit mitten im Spiel keine Last entsteht.
    internal static class VoiceHost
    {
        private const double MinSeconds = 10;
        private static readonly HashSet<string> Dirty = new HashSet<string>();
        private static readonly object Lock = new object();
        private static bool building;
        private static bool initialDone;
        private static float nextCheck;

        public static void Reset()
        {
            lock (Lock) { Dirty.Clear(); }
            initialDone = false;
            building = false;
        }

        public static void HandleClipFromClient(ulong senderClientId, byte[] pcm16, int rate)
        {
            var round = StartOfRound.Instance;
            if (round == null || !round.ClientPlayerList.TryGetValue(senderClientId, out int index)) return;
            var player = round.allPlayerScripts[index];
            if (player == null) return;
            HandleClip(player.playerUsername, pcm16, rate);
        }

        public static void HandleClip(string playerId, byte[] pcm16, int rate)
        {
            if (!Plugin.VoiceEnabled.Value || string.IsNullOrEmpty(playerId) || pcm16 == null || pcm16.Length < 4000) return;
            byte[] wav = ToWav(pcm16, rate);
            Task.Run(() => UploadAsync(playerId, wav, pcm16.Length / 2.0 / rate));
        }

        private static async Task UploadAsync(string playerId, byte[] wav, double clipSeconds)
        {
            try
            {
                if (!await AiClient.IsReadyAsync()) return;
                double total = await AiClient.UploadClipAsync(playerId, wav);
                lock (Lock) { Dirty.Add(playerId); }
                Plugin.Log.LogInfo($"Stimm-Clip von {playerId}: {clipSeconds:0.0}s, insgesamt {total:0}s (Profil wird nach der Runde verbessert).");
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Stimm-Clip konnte nicht hochgeladen werden: " + e.Message);
            }
        }

        // Wird vom Host regelmaessig aufgerufen. Baut im Orbit die Profile neu, die neues Material haben.
        public static void OnOrbitTick()
        {
            var round = StartOfRound.Instance;
            if (!Plugin.VoiceEnabled.Value || round == null || !round.inShipPhase || building) return;
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + 15f;

            bool hasDirty;
            lock (Lock) { hasDirty = Dirty.Count > 0; }
            if (initialDone && !hasDirty) return;

            var names = round.allPlayerScripts
                .Where(p => p != null && (p.isPlayerControlled || p.isPlayerDead) && !string.IsNullOrEmpty(p.playerUsername))
                .Select(p => p.playerUsername).Distinct().ToList();
            if (names.Count == 0) return;

            building = true;
            Task.Run(async () =>
            {
                try { await BuildAllAsync(names); }
                finally { building = false; }
            });
        }

        private static async Task BuildAllAsync(List<string> names)
        {
            if (!await AiClient.IsReadyAsync()) return;
            foreach (string pid in names)
            {
                try
                {
                    var status = await AiClient.VoiceStatusAsync(pid);
                    bool dirty;
                    lock (Lock) { dirty = Dirty.Contains(pid); }
                    if (!dirty && status.ready) continue;
                    if (status.seconds < MinSeconds) continue;

                    string info = await AiClient.BuildVoiceAsync(pid);
                    lock (Lock) { Dirty.Remove(pid); }
                    Plugin.Log.LogInfo($"Stimmprofil von {pid} verbessert: {info}");
                }
                catch (Exception e)
                {
                    Plugin.Log.LogWarning($"Stimmprofil von {pid} konnte nicht gebaut werden: {e.Message}");
                }
            }
            initialDone = true;
        }

        private static byte[] ToWav(byte[] pcm, int rate)
        {
            var wav = new byte[44 + pcm.Length];
            void Write(int pos, string s) { for (int i = 0; i < s.Length; i++) wav[pos + i] = (byte)s[i]; }
            void Int(int pos, int v) => BitConverter.GetBytes(v).CopyTo(wav, pos);
            void Short(int pos, short v) => BitConverter.GetBytes(v).CopyTo(wav, pos);
            Write(0, "RIFF"); Int(4, 36 + pcm.Length); Write(8, "WAVE"); Write(12, "fmt ");
            Int(16, 16); Short(20, 1); Short(22, 1); Int(24, rate); Int(28, rate * 2); Short(32, 2); Short(34, 16);
            Write(36, "data"); Int(40, pcm.Length);
            Buffer.BlockCopy(pcm, 0, wav, 44, pcm.Length);
            return wav;
        }
    }
}