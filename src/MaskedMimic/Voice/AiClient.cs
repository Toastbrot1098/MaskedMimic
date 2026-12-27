using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace MaskedMimic.Voice
{
    // Spricht mit dem lokalen KI-Server (nur Host). Aufrufe laufen asynchron ausserhalb des Unity-Hauptthreads.
    internal static class AiClient
    {
        private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(90) };

        private static string Url => Plugin.VoiceServerUrl.Value.TrimEnd('/');

        public static async Task<string> HealthAsync()
        {
            try { return await Http.GetStringAsync(Url + "/health"); }
            catch (Exception e) { return "nicht erreichbar (" + e.GetType().Name + ")"; }
        }

        public static async Task<bool> IsReadyAsync()
        {
            try
            {
                var response = await Http.GetStringAsync(Url + "/health");
                return response.Contains("\"ready\":true");
            }
            catch { return false; }
        }

        public static async Task<(bool ready, double seconds)> VoiceStatusAsync(string playerId)
        {
            var text = await Http.GetStringAsync(Url + "/voice/" + Uri.EscapeDataString(playerId));
            bool ready = text.Contains("\"ready\":true");
            double seconds = 0;
            int i = text.IndexOf("\"seconds\":", StringComparison.Ordinal);
            if (i >= 0)
            {
                int start = i + 10, end = start;
                while (end < text.Length && (char.IsDigit(text[end]) || text[end] == '.')) end++;
                double.TryParse(text.Substring(start, end - start), System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out seconds);
            }
            return (ready, seconds);
        }

        public static async Task<double> UploadClipAsync(string playerId, byte[] wav)
        {
            var response = await Http.PostAsync(Url + "/voice/" + Uri.EscapeDataString(playerId) + "/clip", new ByteArrayContent(wav));
            response.EnsureSuccessStatusCode();
            return ParseSeconds(await response.Content.ReadAsStringAsync());
        }

        private static double ParseSeconds(string text)
        {
            int i = text.IndexOf("\"seconds\":", StringComparison.Ordinal);
            if (i < 0) return 0;
            int start = i + 10, end = start;
            while (end < text.Length && (char.IsDigit(text[end]) || text[end] == '.')) end++;
            double.TryParse(text.Substring(start, end - start), System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out double seconds);
            return seconds;
        }

        public static async Task<string> BuildVoiceAsync(string playerId)
        {
            var response = await Http.PostAsync(Url + "/voice/" + Uri.EscapeDataString(playerId) + "/build", new StringContent(""));
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadAsStringAsync();
        }

        public static async Task<byte[]> TtsAsync(string playerId, string text, string language, double imperfection = 0)
        {
            string json = "{\"player_id\":" + Quote(playerId) + ",\"text\":" + Quote(text) + ",\"language\":" + Quote(language) + ",\"imperfection\":" + imperfection.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + "}";
            var response = await Http.PostAsync(Url + "/tts", new StringContent(json, Encoding.UTF8, "application/json"));
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadAsByteArrayAsync();
        }

        private static string Quote(string s)
        {
            var sb = new StringBuilder("\"");
            foreach (char c in s)
            {
                if (c == '"' || c == '\\') sb.Append('\\').Append(c);
                else if (c < 32) sb.Append(' ');
                else sb.Append(c);
            }
            return sb.Append('"').ToString();
        }
    }
}