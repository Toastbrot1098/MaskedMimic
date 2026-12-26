using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Netcode;

namespace MaskedMimic.Voice
{
    // Nur Host: nimmt Mikro-Clips entgegen, schickt sie an den KI-Server und baut daraus die Stimmprofile.
    internal static class VoiceHost
    {
        // Ab diesen Gesamt-Sekunden wird das Stimmprofil (neu) gebaut.
        private static readonly double[] BuildStages = { 10, 30, 60 };
        private static readonly Dictionary<string, int> Stage = new Dictionary<string, int>();
        private static readonly object Lock = new object();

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

                int reached;
                lock (Lock)
                {
                    Stage.TryGetValue(playerId, out reached);
                    int newStage = reached;
                    while (newStage < BuildStages.Length && total >= BuildStages[newStage]) newStage++;
                    if (newStage == reached) { Plugin.Log.LogInfo($"Stimm-Clip von {playerId}: {clipSeconds:0.0}s, insgesamt {total:0}s."); return; }
                    Stage[playerId] = newStage;
                }

                await AiClient.BuildVoiceAsync(playerId);
                Plugin.Log.LogInfo($"Stimmprofil von {playerId} gebaut ({total:0}s Sprachmaterial).");
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Stimm-Clip konnte nicht verarbeitet werden: " + e.Message);
            }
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