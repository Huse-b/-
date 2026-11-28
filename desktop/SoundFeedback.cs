using System;
using System.Collections.Generic;
using System.IO;
using System.Media;
using System.Text;

namespace WhaleGirl
{
    // Short, quiet tones synthesized in memory. There is no external audio asset.
    internal sealed class SoundFeedback : IDisposable
    {
        internal enum Cue
        {
            Key,        // soft tick for an ordinary key
            Space,      // airy bubble pop
            Enter,      // small rising chime
            Happy,      // two-note giggle, used to audition sound and volume settings
            Startle,    // picked up
            Land        // soft thump on release
        }

        private const int SampleRate = 22050;
        private readonly Dictionary<Cue, SoundPlayer> players = new Dictionary<Cue, SoundPlayer>();
        private readonly List<MemoryStream> streams = new List<MemoryStream>();

        internal SoundFeedback(int volumePercent)
        {
            VolumePercent = volumePercent;
        }

        internal int VolumePercent { get; private set; }

        // Built lazily so a machine without a working audio device only fails when a sound is actually needed.
        private SoundPlayer Get(Cue cue)
        {
            SoundPlayer player;
            if (players.TryGetValue(cue, out player)) return player;
            MemoryStream stream = new MemoryStream(BuildWave(cue, VolumePercent), false);
            try
            {
                player = new SoundPlayer(stream);
                player.Load();
            }
            catch
            {
                stream.Dispose();
                throw;
            }
            streams.Add(stream);
            players.Add(cue, player);
            return player;
        }

        internal void Play(Cue cue)
        {
            Get(cue).Play();
        }

        // Volume can change at runtime; cached sounds are rebuilt on demand.
        internal void SetVolume(int volumePercent)
        {
            if (volumePercent == VolumePercent) return;
            VolumePercent = volumePercent;
            foreach (SoundPlayer player in players.Values) { player.Stop(); player.Dispose(); }
            players.Clear();
            foreach (MemoryStream stream in streams) stream.Dispose();
            streams.Clear();
        }

        public void Dispose()
        {
            foreach (SoundPlayer player in players.Values) { player.Stop(); player.Dispose(); }
            players.Clear();
            foreach (MemoryStream stream in streams) stream.Dispose();
            streams.Clear();
        }

        private static byte[] BuildWave(Cue cue, int volumePercent)
        {
            int samples = SamplesFor(cue);
            double duration = samples / (double)SampleRate;
            byte[] data = new byte[44 + samples * 2];
            using (MemoryStream buffer = new MemoryStream(data, 0, data.Length, true, true))
            using (BinaryWriter writer = new BinaryWriter(buffer, Encoding.ASCII))
            {
                writer.Write(Encoding.ASCII.GetBytes("RIFF"));
                writer.Write(36 + samples * 2);
                writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
                writer.Write(16);
                writer.Write((short)1);               // PCM
                writer.Write((short)1);               // mono
                writer.Write(SampleRate);
                writer.Write(SampleRate * 2);
                writer.Write((short)2);
                writer.Write((short)16);
                writer.Write(Encoding.ASCII.GetBytes("data"));
                writer.Write(samples * 2);
                // Peak at the highest volume is 30% of full scale: these are background sounds.
                double gain = 32767.0 * 0.30 * volumePercent / 100.0;
                for (int index = 0; index < samples; index++)
                {
                    double value = Sample(cue, index, samples, duration);
                    value = Math.Max(-1.0, Math.Min(1.0, value));
                    writer.Write((short)Math.Round(value * gain));
                }
                writer.Flush();
            }
            return data;
        }

        private static int SamplesFor(Cue cue)
        {
            switch (cue)
            {
                case Cue.Key: return (int)(SampleRate * 0.045);
                case Cue.Space: return (int)(SampleRate * 0.090);
                case Cue.Enter: return (int)(SampleRate * 0.240);
                case Cue.Happy: return (int)(SampleRate * 0.380);
                case Cue.Startle: return (int)(SampleRate * 0.220);
                case Cue.Land: return (int)(SampleRate * 0.180);
                default: return (int)(SampleRate * 0.050);
            }
        }

        // A decaying sine plus a quieter inharmonic partial, for the bell-like cues.
        private static double Bell(double frequency, double time, double position)
        {
            double envelope = Math.Exp(-position * 4.5) * Math.Min(1.0, position * 200.0);
            double pi2 = 2 * Math.PI;
            return (Math.Sin(pi2 * frequency * time) * 0.7
                + Math.Sin(pi2 * frequency * 2.76 * time) * 0.3) * envelope;
        }

        // Each cue is a small recipe of sine partials and envelopes. Everything stays in the speech-friendly band.
        private static double Sample(Cue cue, int index, int samples, double duration)
        {
            double position = index / (double)(samples - 1);
            double time = index / (double)SampleRate;
            double pi2 = 2 * Math.PI;
            switch (cue)
            {
                case Cue.Key:
                {
                    // A round, soft tick with a fast decay.
                    double envelope = Math.Exp(-position * 9.0) * Math.Min(1.0, position * 40.0);
                    double body = Math.Sin(pi2 * 520 * time) * 0.75 + Math.Sin(pi2 * 1040 * time) * 0.25;
                    return body * envelope * 0.55;
                }
                case Cue.Space:
                {
                    // A bubble pop: the pitch rises quickly while the amplitude fades.
                    double envelope = Math.Exp(-position * 6.0) * Math.Min(1.0, position * 60.0);
                    double phase = pi2 * (420 * time + 310 * time * time / duration);
                    return Math.Sin(phase) * envelope * 0.62;
                }
                case Cue.Enter:
                {
                    // Two soft bell notes rising a fifth.
                    double split = 0.40;
                    if (position < split)
                        return Bell(1046.5, time, position / split) * 0.6;
                    double secondStart = split * duration;
                    return Bell(1568.0, time - secondStart, (position - split) / (1.0 - split)) * 0.6;
                }
                case Cue.Happy:
                {
                    // A little two-note giggle, a minor third apart.
                    double split = 0.45;
                    if (position < split)
                        return Bell(1318.5, time, position / split) * 0.62;
                    double secondStart = split * duration;
                    return Bell(1760.0, time - secondStart, (position - split) / (1.0 - split)) * 0.62;
                }
                case Cue.Startle:
                {
                    // A short surprised chirp: the pitch jumps up then drops away.
                    double envelope = Math.Exp(-position * 5.0) * Math.Min(1.0, position * 120.0);
                    double frequency = position < 0.35 ? 880 + 700 * (position / 0.35) : 1580 - 900 * ((position - 0.35) / 0.65);
                    double phase = pi2 * frequency * time;
                    return Math.Sin(phase) * envelope * 0.6;
                }
                case Cue.Land:
                {
                    // A soft low thump with a little bounce.
                    double envelope = Math.Exp(-position * 11.0) * Math.Min(1.0, position * 80.0);
                    double frequency = 150 - 60 * position;
                    double thump = Math.Sin(pi2 * frequency * time);
                    double bounce = position > 0.45 ? Math.Sin(pi2 * 240 * time) * Math.Exp(-(position - 0.45) * 18.0) * 0.3 : 0.0;
                    return (thump * 0.8 + bounce) * envelope * 0.8;
                }
                default:
                    return 0.0;
            }
        }
    }
}
