// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.IO;
using System.Threading;

namespace WispDesktop
{
    internal static class ThemeSoundChecks
    {
        static void Check(bool pass, Theme style, string context)
        {
            if (!pass)
                throw new InvalidOperationException(style.Name + " / sound / " + context);
        }

        static long Energy(short[] block)
        {
            long value = 0;
            foreach (short sample in block)
                value += sample * (long)sample;
            return value;
        }

        // Delay the first device open across a theme change. Deliberately
        // allow a single block per device so the test can inspect the first
        // block after each replacement. No hardware or system mixer is touched.
        sealed class SilentPort : ISoundSink
        {
            internal readonly ManualResetEvent Opened = new ManualResetEvent(false);
            internal readonly ManualResetEvent Proceed = new ManualResetEvent(false);
            internal readonly ManualResetEvent Written = new ManualResetEvent(false);
            internal readonly ManualResetEvent Closed = new ManualResetEvent(false);
            internal short[] Data;

            public bool Open(AutoResetEvent ready)
            {
                Opened.Set();
                return Proceed.WaitOne(5000);
            }

            public bool Available
            {
                get {
                    return Data == null;
                }
            }
            public bool Drained
            {
                get {
                    return false;
                }
            }

            public bool Write(short[] pcm)
            {
                Data = (short[])pcm.Clone();
                Written.Set();
                return true;
            }

            public void Dispose()
            {
                Closed.Set();
            }

            internal void Release()
            {
                Opened.Dispose();
                Proceed.Dispose();
                Written.Dispose();
                Closed.Dispose();
            }
        }

        static void VerifyMailbox()
        {
            var ports = new SilentPort[1 + Themes.All.Length];
            for (int i = 0; i < ports.Length; i++)
            {
                ports[i] = new SilentPort();
                if (i != 0)
                    ports[i].Proceed.Set();
            }
            int current = 0;
            try
            {
                using (var sound = new SoundTrack(() => ports[current++]))
                {
                    Themes.Use(ThemeId.Magic);
                    sound.Publish(0, true, false, 1, 0, .7, SoundMixer.Default);
                    Check(ports[0].Opened.WaitOne(3000), Themes.Current, "cold open");
                    sound.Stop();
                    // Keep a different score pending when the old one finally opens.
                    for (int i = 1; i <= Themes.All.Length; i++)
                    {
                        var style = Themes.All[i % Themes.All.Length];
                        Themes.Use(style.Id);
                        sound.Publish(i, false, false, .93, 1, .8, SoundMixer.Default);
                        if (i == 1)
                            ports[0].Proceed.Set();
                        Check(ports[i].Written.WaitOne(3000), style, "no new sound");
                        sound.Stop();
                        Check(ports[i].Closed.WaitOne(3000) && !sound.Failed && !sound.Busy, style,
                              "worker did not stop");
                        var reference = new SoundMixer(style.Id);
                        reference.Strike(i, false, false, .93, 1, SoundMixer.Default);
                        var want = new short[SoundMixer.Block * 2];
                        reference.Render(want, .93, .8, SoundMixer.Default);
                        Check(Energy(want) > 0, style, "empty reference");
                        for (int k = 0; k < want.Length; k++)
                            Check(ports[i].Data[k] == want[k], style, "first block came from a prior mix");
                    }
                    Check(ports[0].Data == null, Themes.Current, "old mix crossed device opening");
                }
            }
            finally
            {
                Themes.Use(ThemeId.Magic);
                foreach (var sink in ports)
                    sink.Release();
            }
            Console.WriteLine("Audio worker cold open, switch and stop passed with memory sinks");
        }

        // Compare a seam to typical first differences in its own channel.
        static void VerifyBeds(Theme theme)
        {
            using (var file = typeof(SoundMixer).Assembly.GetManifestResourceStream("Wisp." + theme.Id)) using (
                var reader = new BinaryReader(file))
            {
                double largest = 0;
                int beds = theme.Id == ThemeId.Magic ? 9 : 3;
                const int frames = 4 * SoundMixer.Rate;
                for (int bank = 0; bank < beds; bank++)
                {
                    int seconds = bank / 3 * 18 + 2 + (bank % 3) * 4;
                    file.Position = 44 + SoundMixer.Rate * 4 * seconds;
                    var first = new int[2];
                    var previous = new int[2];
                    var energy = new double[2];
                    for (int i = 0; i < frames; i++)
                        for (int j = 0; j < 2; j++)
                        {
                            int sample = reader.ReadInt16();
                            double delta = sample - previous[j];
                            if (i == 0)
                                first[j] = sample;
                            else
                                energy[j] += delta * delta;
                            previous[j] = sample;
                        }
                    for (int j = 0; j < 2; j++)
                    {
                        double variation = Math.Sqrt(energy[j] / (frames - 1));
                        double ratio = Math.Abs(previous[j] - first[j]) / variation;
                        Check(variation > 0 && ratio < 5, theme, "bed seam " + bank + " / " + j);
                        largest = Math.Max(largest, ratio);
                    }
                }
                Console.WriteLine("{0} / {1} loop channels, largest join {2:F2}x typical sample step",
                                  theme.Name, beds * 2, largest);
            }
        }

        internal static void Run(string folder)
        {
            VerifyMailbox();
            foreach (var style in Themes.All)
            {
                VerifyBeds(style);
                var mix = new SoundMixer(style.Id);
                var block = new short[SoundMixer.Block * 2];
                var run = new Rehearsal();
                run.BeginReplay();
                int max = 0;
                long before = 0, after = 0, all = 0;
                int last = (Rehearsal.Duration - 162) * 100 / 60;
                using (var file =
                           new BinaryWriter(File.Create(Path.Combine(folder, style.Id + "-replay.pcm"))))
                {
                    for (int i = 0; i < Rehearsal.Duration * 100 / 60 + 240; i++)
                    {
                        double t = i * .01;
                        if (run.ReplayActive)
                            run.ReplayTo(1 + (int)(t * 60));
                        else
                            run.Advance(.01, Rehearsal.Pulse.Rest);
                        mix.Strike(t, run.Typing, run.Back, run.Level, run.Strike, SoundMixer.Default);
                        mix.Render(block, run.Level, 1, SoundMixer.Default);
                        long power = Energy(block);
                        all += power;
                        if (i >= last - 100 && i < last)
                            before += power;
                        if (i >= last && i < last + 100)
                            after += power;
                        foreach (var v in block)
                        {
                            max = Math.Max(max, Math.Abs((int)v));
                            file.Write(v);
                        }
                    }
                }
                Check(all > 0 && before > 0 && after > 0 && max < 31200, style, "silent or clipped score");
                Console.WriteLine("{0} / Mist peak {1:F1} dBFS, 1s pre/post Enter RMS change {2:F2} dB",
                                  style.Name, 20 * Math.Log10(max / 32768.0),
                                  10 * Math.Log10(after / (double)before));
                foreach (int variation in new[] { 0, SoundMixer.Mist, SoundMixer.Halo })
                {
                    int mask = variation | SoundMixer.All | SoundMixer.Pointer | SoundMixer.Shortcuts;
                    foreach (var a in new[] { SoundMixer.Keys, SoundMixer.Erase, SoundMixer.Cast, SoundMixer.Air })
                    {
                        mix.Stop();
                        mix.Strike(0, a == SoundMixer.Keys, a == SoundMixer.Erase, 1, a == SoundMixer.Cast ? 1 : 0,
                                   mask);
                        long power = 0;
                        for (int i = 0; i < 450; i++)
                        {
                            mix.Render(block, a == SoundMixer.Air && i < 410 ? 1 : 0, 1, mask);
                            power += Energy(block);
                        }
                        Check(power > 0, style, "missing pass " + a);
                        mix.Stop();
                        mix.Render(block, 0, 1, mask);
                        Check(Energy(block) == 0 && !mix.Playing, style, "stop leaked");
                    }
                    foreach (Accent cue in Enum.GetValues(typeof(Accent)))
                    {
                        if (cue == Accent.None)
                            continue;
                        mix.Stop();
                        mix.Strike(0, false, false, 0, 0, SoundMixer.Default, cue);
                        Check(!mix.Playing, style, cue + " enabled by default");
                        mix.Strike(0, false, false, 0, 0, mask, cue);
                        long power = 0;
                        for (int k = 0; k < 85; k++)
                        {
                            mix.Render(block, 0, 1, mask);
                            power += Energy(block);
                        }
                        Check(power > 0 && !mix.Playing, style, "missing or stuck " + cue);
                    }
                }
            }
        }
    }
}
