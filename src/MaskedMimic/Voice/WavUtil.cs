using System;

namespace MaskedMimic.Voice
{
    internal static class WavUtil
    {
        // Liest 16-bit-PCM-WAV (Mono oder Stereo) in Float-Samples (Mono).
        public static bool TryDecode(byte[] wav, out float[] samples, out int sampleRate)
        {
            samples = null;
            sampleRate = 0;
            if (wav == null || wav.Length < 44) return false;

            int pos = 12;
            int channels = 1, bits = 16, format = 1;
            while (pos + 8 <= wav.Length)
            {
                string id = System.Text.Encoding.ASCII.GetString(wav, pos, 4);
                int size = BitConverter.ToInt32(wav, pos + 4);
                int body = pos + 8;
                if (id == "fmt ")
                {
                    format = BitConverter.ToInt16(wav, body);
                    channels = BitConverter.ToInt16(wav, body + 2);
                    sampleRate = BitConverter.ToInt32(wav, body + 4);
                    bits = BitConverter.ToInt16(wav, body + 14);
                }
                else if (id == "data")
                {
                    if (format != 1 || bits != 16 || channels < 1) return false;
                    int available = Math.Min(size < 0 ? int.MaxValue : size, wav.Length - body);
                    int frames = available / (2 * channels);
                    samples = new float[frames];
                    for (int i = 0; i < frames; i++)
                    {
                        float sum = 0f;
                        for (int c = 0; c < channels; c++)
                            sum += BitConverter.ToInt16(wav, body + (i * channels + c) * 2) / 32768f;
                        samples[i] = sum / channels;
                    }
                    return true;
                }
                pos = body + size + (size & 1);
            }
            return false;
        }
    }
}