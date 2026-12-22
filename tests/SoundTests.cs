// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.IO;

namespace WispDesktop
{
    internal static partial class Checks
    {
        // Exercise the real mixer against synthetic timing without opening an audio device.
        static int CheckAudio(string folder)
        {
            var m = new SoundMixer();
            var pcm = new short[SoundMixer.Block * 2];
            int max = 0, voices = 0;
            using (var silent = new SoundTrack())
            {
                for (int i = 0; i < 240; i++)
                {
                    silent.Publish(i / 60.0, true, true, 1, 1, 0, SoundMixer.All);
                    silent.Publish(i / 60.0, true, true, 1, 1, .5, 0);
                    silent.Publish(i / 60.0, false, false, 0, 0, .5, SoundMixer.All, Accent.Click);
                    silent.Publish(i / 60.0, false, false, 0, 0, .5, SoundMixer.Pointer, Accent.Undo);
                    silent.Publish(i / 60.0, false, false, 0, 0, .5, SoundMixer.Shortcuts, Accent.Silk);
                }
                if (silent.Busy || silent.Started || silent.Failed)
                    return 570;
            }
            // Five seconds of very fast typing, a release and a full decay.
            double[] power = new double[8];
            using (var file = new BinaryWriter(File.Create(Path.Combine(folder, "Mix.pcm"))))
            {
                for (int i = 0; i < 800; i++)
                {
                    double time = i * .01, charge = i < 500 ? Math.Min(1, time / 4.0) : 0;
                    m.Strike(time, i < 500, i == 136 || i == 147, charge, i == 500 ? 1 : 0, SoundMixer.All);
                    voices = Math.Max(voices, m.ActiveVoices);
                    m.Render(pcm, charge, 1, SoundMixer.All);
                    foreach (var sample in pcm)
                    {
                        file.Write(sample);
                        max = Math.Max(max, Math.Abs((int)sample));
                        power[i / 100] += sample * (double)sample;
                    }
                }
            }
            if (m.Playing || voices > 9 || max > 31458 || max < 13000 || power[0] < 1 ||
                power[4] < power[0] * 2 || power[5] <= power[4] || power[7] != 0)
                return 571;
            foreach (int mask in new[] { 0, SoundMixer.Keys, SoundMixer.Air, SoundMixer.Cast, SoundMixer.Erase })
            {
                m.Stop();
                m.Strike(1, true, false, 0, 0, mask);
                m.Strike(2, false, true, 0, 0, mask);
                m.Strike(3, false, false, 1, 1, mask);
                double sum = 0;
                for (int i = 0; i < 12; i++)
                {
                    m.Render(pcm, 1, .35, mask);
                    foreach (var s in pcm)
                        sum += Math.Abs((double)s);
                }
                if (mask == 0 ? sum != 0 : sum <= 0)
                    return 572;
                m.Stop();
                m.Render(pcm, 0, .35, mask);
                if (m.Playing || Array.Exists(pcm, s => s != 0))
                    return 573;
            }
            int veil = CheckTexture(folder, SoundMixer.All, "Veil");
            int halo = CheckTexture(folder, SoundMixer.All | SoundMixer.Halo, "Halo");
            int mist = CheckTexture(folder, SoundMixer.Default, "Mist");
            if (halo <= 0 || veil <= 0 || halo * 2 >= veil || mist <= halo || mist >= veil)
                return 590;
            foreach (Accent cue in Enum.GetValues(typeof(Accent)))
            {
                if (cue == Accent.None)
                    continue;
                m.Stop();
                int group = SoundMixer.Category(cue);
                int other = group == SoundMixer.Shortcuts ? SoundMixer.Pointer : SoundMixer.Shortcuts;
                m.Strike(0, false, false, 0, 0, other, cue);
                if (m.Playing)
                    return 591;
                int peak = 0;
                for (int i = 0; i < 120; i++)
                {
                    if (i < 32)
                        m.Strike(i * .01, false, false, 0, 0, group, cue);
                    m.Render(pcm, 0, 1, group);
                    if (m.ActiveVoices > 1)
                        return 592;
                    foreach (short v in pcm)
                        peak = Math.Max(peak, Math.Abs((int)v));
                }
                if (peak < 40 || peak > 4000 || m.Playing)
                    return 593;
                m.Strike(2, false, false, 0, 0, group, cue);
                m.Render(pcm, 0, 1, other);
                if (m.Playing || Array.Exists(pcm, s => s != 0))
                    return 594;
            }
            Console.WriteLine("10 optional cues passed opt-in, isolation, rapid burst and silence checks.");
            Console.WriteLine("Magic mix peak {0:0.0} dBFS, {1} voices, silent tail. No device opened.",
                              20 * Math.Log10(max / 32768.0), voices);
            return 0;
        }

        static int CheckTexture(string folder, int mask, string name)
        {
            var m = new SoundMixer();
            var block = new short[SoundMixer.Block * 2];
            int accents = 0, erase = 0, max = 0;
            double[] power = new double[10];
            using (var file = new BinaryWriter(
                       File.Create(Path.Combine(folder, name + ".pcm")))) for (int i = 0; i < 1000; i++)
            {
                double t = i * .01;
                double q = i < 700 ? Math.Min(1, t / 4.7) : 0;
                int old = m.ActiveVoices;
                m.Strike(t, i < 500, i >= 500 && i < 700, q, i == 700 ? 1 : 0, mask);
                if (m.ActiveVoices > old && i < 500)
                    accents++;
                if (m.ActiveVoices > old && i >= 500 && i < 700)
                    erase++;
                m.Render(block, q, 1, mask);
                foreach (var v in block)
                {
                    file.Write(v);
                    max = Math.Max(max, Math.Abs((int)v));
                    power[i / 100] += v * (double)v;
                }
            }
            Console.WriteLine("{0}: {1} accents in 5s, {2} during 2s deletion, peak {3:0.0} dBFS", name,
                              accents, erase, 20 * Math.Log10(max / 32768.0));
            bool soft = (mask & SoundMixer.Mist) != 0;
            if (soft && (max > 4000 || power[4] > 3e9 || power[7] > power[4] * 10))
                return -1;
            if (erase > 6 || erase < 2 || max > 31458 || max < (soft ? 680 : 11000) || m.Playing ||
                power[0] == 0 || power[4] < power[0] * 2 || power[7] <= power[4] || power[9] != 0)
                return -1;
            return accents;
        }
    }
}
