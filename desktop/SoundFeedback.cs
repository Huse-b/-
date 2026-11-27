using System;
using System.IO;
using System.Media;
using System.Text;

namespace WhaleGirl
{
    internal sealed class SoundFeedback : IDisposable
    {
        private MemoryStream wave;
        private SoundPlayer player;

        internal SoundFeedback()
        {
            // A short, quiet, locally synthesized tone; there is no external audio asset.
            const int sampleRate = 22050;
            const int samples = 485;
            byte[] data;
            using (MemoryStream buffer = new MemoryStream())
            {
                using (BinaryWriter writer = new BinaryWriter(buffer, Encoding.ASCII))
                {
                    writer.Write(Encoding.ASCII.GetBytes("RIFF"));
                    writer.Write(36 + samples * 2);
                    writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
                    writer.Write(16);
                    writer.Write((short)1);
                    writer.Write((short)1);
                    writer.Write(sampleRate);
                    writer.Write(sampleRate * 2);
                    writer.Write((short)2);
                    writer.Write((short)16);
                    writer.Write(Encoding.ASCII.GetBytes("data"));
                    writer.Write(samples * 2);
                    for (int index = 0; index < samples; index++)
                    {
                        double envelope = Math.Sin(Math.PI * index / (samples - 1.0));
                        double signal = Math.Sin(2 * Math.PI * 760 * index / sampleRate);
                        writer.Write((short)(signal * envelope * envelope * 1400));
                    }
                    writer.Flush();
                    data = buffer.ToArray();
                }
            }
            try
            {
                wave = new MemoryStream(data, false);
                player = new SoundPlayer(wave);
                player.Load();
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        internal void Play() { if (player != null) player.Play(); }
        internal void Stop() { if (player != null) player.Stop(); }

        public void Dispose()
        {
            if (player != null) { player.Stop(); player.Dispose(); player = null; }
            if (wave != null) { wave.Dispose(); wave = null; }
        }
    }
}
