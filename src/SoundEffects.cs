using System;
using System.IO;
using System.Media;

namespace HoverDronePet
{
    public static class SoundEffects
    {
        public static bool Muted = false;

        private static void PlayToneSequence(params Tuple<double, int, double>[] notes)
        {
            if (Muted) return;
            try
            {
                const int sampleRate = 22050;
                using (MemoryStream ms = new MemoryStream())
                using (BinaryWriter bw = new BinaryWriter(ms))
                {
                    int totalSamples = 0;
                    foreach (var n in notes) totalSamples += (int)(sampleRate * n.Item2 / 1000.0);

                    int dataBytes = totalSamples * 2;
                    bw.Write(new char[] { 'R', 'I', 'F', 'F' });
                    bw.Write(36 + dataBytes);
                    bw.Write(new char[] { 'W', 'A', 'V', 'E' });
                    bw.Write(new char[] { 'f', 'm', 't', ' ' });
                    bw.Write(16);
                    bw.Write((short)1); // PCM
                    bw.Write((short)1); // Mono
                    bw.Write(sampleRate);
                    bw.Write(sampleRate * 2);
                    bw.Write((short)2);
                    bw.Write((short)16);
                    bw.Write(new char[] { 'd', 'a', 't', 'a' });
                    bw.Write(dataBytes);

                    foreach (var n in notes)
                    {
                        double freq = n.Item1;
                        int durMs = n.Item2;
                        double vol = n.Item3;
                        int count = (int)(sampleRate * durMs / 1000.0);
                        for (int i = 0; i < count; i++)
                        {
                            double t = (double)i / sampleRate;
                            // Smooth attack & decay envelope
                            double env = 1.0;
                            if (i < 120) env = i / 120.0;
                            else if (i > count - 200) env = Math.Max(0.0, (count - i) / 200.0);

                            double sample = 0.0;
                            if (freq > 0)
                            {
                                // Warm retro synth wave (sine + subtle triangle harmonic)
                                double phase = 2.0 * Math.PI * freq * t;
                                sample = (0.75 * Math.Sin(phase) + 0.25 * Math.Sin(phase * 2.0)) * env * vol;
                            }
                            short pcm = (short)(Math.Max(-1.0, Math.Min(1.0, sample)) * 32767);
                            bw.Write(pcm);
                        }
                    }

                    ms.Position = 0;
                    using (SoundPlayer sp = new SoundPlayer(ms))
                    {
                        sp.Play();
                    }
                }
            }
            catch
            {
                // Ignore audio device errors gracefully
            }
        }

        public static void PlayHappy()
        {
            PlayToneSequence(
                Tuple.Create(660.0, 70, 0.22),
                Tuple.Create(880.0, 75, 0.24),
                Tuple.Create(1174.0, 110, 0.22)
            );
        }

        public static void PlayWave()
        {
            PlayToneSequence(
                Tuple.Create(587.0, 65, 0.20),
                Tuple.Create(784.0, 65, 0.22),
                Tuple.Create(987.0, 95, 0.22)
            );
        }

        public static void PlayAlert()
        {
            PlayToneSequence(
                Tuple.Create(920.0, 80, 0.25),
                Tuple.Create(0.0, 40, 0.0),
                Tuple.Create(920.0, 100, 0.25)
            );
        }

        public static void PlayScan()
        {
            PlayToneSequence(
                Tuple.Create(420.0, 60, 0.16),
                Tuple.Create(540.0, 60, 0.18),
                Tuple.Create(680.0, 60, 0.18),
                Tuple.Create(540.0, 80, 0.15)
            );
        }

        public static void PlayCrash()
        {
            PlayToneSequence(
                Tuple.Create(220.0, 70, 0.28),
                Tuple.Create(140.0, 90, 0.26),
                Tuple.Create(95.0, 120, 0.22)
            );
        }

        public static void PlayDizzy()
        {
            PlayToneSequence(
                Tuple.Create(520.0, 60, 0.18),
                Tuple.Create(440.0, 60, 0.18),
                Tuple.Create(500.0, 60, 0.18),
                Tuple.Create(400.0, 80, 0.16)
            );
        }

        public static void PlayDock()
        {
            PlayToneSequence(
                Tuple.Create(440.0, 80, 0.18),
                Tuple.Create(554.0, 80, 0.20),
                Tuple.Create(659.0, 130, 0.22)
            );
        }
    }
}
