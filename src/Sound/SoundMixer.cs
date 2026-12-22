// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.IO;

namespace WispDesktop
{
    // The last ten cues share two rate-limited voices across all profiles.
    internal enum Accent
    {
        None,
        Click,
        Scroll,
        Drag,
        Selection,
        Copy,
        Paste,
        Undo,
        Save,
        SwitchApps,
        CrossDisplays
    }

    // Time in frames for a stereo, 24 kHz, signed 16-bit sample bank.
    // The renderer never asks which character was typed.
    internal sealed class SoundMixer
    {
        internal const int Rate = 24000, Block = 240;
        internal const int Keys = 1, Air = 2, Cast = 4, Erase = 8, All = 15;
        internal const int Pointer = 16, Shortcuts = 32, Halo = 64, Mist = 128;
        internal const int Default = All | Mist;
        const int BankSeconds = 60;
        static readonly int[] starts = Layout();

        static int[] Layout()
        {
            int[] offsets = { 0,     6000,  12000,  18000,  24000,  30000,
                              39000, 48000, 144000, 240000, 336000, 384000 };
            var locations = new int[47];
            for (int i = 0; i < offsets.Length; i++)
            {
                locations[i] = offsets[i];
                locations[i + 12] = 18 * Rate + offsets[i];
                locations[i + 24] = 36 * Rate + offsets[i];
            }
            for (int i = 0; i <= 10; i++)
                locations[i + 36] = 54 * Rate + i * 14400;
            return locations;
        }

        internal static int Category(Accent cue)
        {
            if (cue == Accent.None)
                return 0;
            return cue >= Accent.Copy && cue <= Accent.SwitchApps ? Shortcuts : Pointer;
        }

        static int Offset(int mask)
        {
            return (mask & Mist) != 0 ? 24 : (mask & Halo) == 0 ? 0 : 12;
        }

        // Desktop, practice and replay mixers never modify the PCM. Share
        // the same lazy allocation across them and release all play state
        // independently on a mute or switch.
        static readonly Lazy<short[]>[] banks = Array.ConvertAll(
            Themes.All, theme => new Lazy<short[]>(() => ReadBank(theme.Id)));

        readonly short[] pcm;
        readonly VoiceBalance balance;
        internal readonly ThemeId Style;

        internal SoundMixer() : this(Themes.Current.Id) {}

        internal SoundMixer(ThemeId id)
        {
            Style = id;
            pcm = banks[(int)id].Value;
            balance = Themes.All[(int)id].Mix;
        }

        readonly double[] bed = new double[3];
        readonly double[] goal = new double[3];
        readonly Voice[] voice = new Voice[11];
        readonly Random dice = new Random(6061);
        int recent = 0, motif, phase;
        double master, lastKey = -1, nextKey, lastErase = -1, nextPointer, nextShortcut, castUntil;

        struct Voice
        {
            internal int part, until;
            internal double at, speed, gain, pan;
        }

        static short[] ReadBank(ThemeId id)
        {
            int seconds = Themes.All[(int)id].Mix == null ? BankSeconds : 24;
            using (var s = typeof(SoundMixer).Assembly.GetManifestResourceStream("Wisp." + id))
            {
                if (s == null || s.Length != 44 + Rate * seconds * 4)
                    throw new InvalidDataException("Missing " + id + " samples");
                using (var r = new BinaryReader(s))
                {
                    if (r.ReadUInt32() != 0x46464952 || r.ReadUInt32() != s.Length - 8 ||
                        r.ReadUInt32() != 0x45564157 || r.ReadUInt32() != 0x20746d66 ||
                        r.ReadUInt32() != 16 || r.ReadUInt16() != 1 || r.ReadUInt16() != 2 ||
                        r.ReadUInt32() != Rate || r.ReadUInt32() != Rate * 4 || r.ReadUInt16() != 4 ||
                        r.ReadUInt16() != 16 || r.ReadUInt32() != 0x61746164 ||
                        r.ReadUInt32() != s.Length - 44)
                        throw new InvalidDataException("Bad " + id + " sample layout");
                    var bank = new short[Rate * seconds * 2];
                    var data = new byte[16384];
                    int copied = 0;
                    while (copied < bank.Length * 2)
                    {
                        int n = r.Read(data, 0, Math.Min(data.Length, bank.Length * 2 - copied));
                        if (n == 0)
                            throw new EndOfStreamException();
                        Buffer.BlockCopy(data, 0, bank, copied, n);
                        copied += n;
                    }
                    return bank;
                }
            }
        }

        static double Smooth(double x)
        {
            x = Math.Max(0, Math.Min(1, x));
            return x * x * (3 - 2 * x);
        }

        internal void Stop()
        {
            Array.Clear(voice, 0, voice.Length);
            Array.Clear(bed, 0, bed.Length);
            phase = 0;
            lastKey = lastErase = -1;
            nextKey = nextPointer = nextShortcut = castUntil = 0;
            master = 0;
        }

        internal int ActiveVoices
        {
            get {
                int n = 0;
                foreach (var v in voice)
                    if (v.gain > 0)
                        n++;
                return n;
            }
        }

        internal bool Playing
        {
            get {
                return ActiveVoices > 0 || bed[0] + bed[1] + bed[2] > .00006;
            }
        }

        void Start(int slot, int sample, double gain, double speed, double pan, int part = 0)
        {
            int start = starts[sample], end = starts[sample + 1];
            if (balance != null)
            {
                // One 18-second instrument per new theme, with three dynamic
                // articulations. Optional cues occupy the final six seconds.
                bool accent = sample >= 36;
                int skip = accent ? 36 : sample / 12 * 18;
                start -= Rate * skip;
                end -= Rate * skip;
                gain *= slot < 5    ? balance.Tap
                        : slot < 7  ? balance.Erase
                        : slot == 7 ? balance.Rush
                        : slot == 8 ? balance.Body
                                    : balance.Accents;
                if (!accent && sample < 24)
                {
                    gain *= slot >= 7 ? .47 : .99;
                    speed *= sample < 12 ? 1.04 : .89;
                }
            }
            voice[slot] =
                new Voice { part = part, at = start, until = end - 1, gain = gain, speed = speed, pan = pan };
        }

        // At most five short key tails, two deletion tails and one layered
        // discharge. Pointer and shortcut cues each use just one extra slot.
        // Leave the attack of a charged cast clear of new gestures.
        internal void Strike(double now, bool tick, bool back, double level, double release, int mask,
                             Accent accent = Accent.None)
        {
            int off = Offset(mask);
            bool soft = (mask & Mist) != 0;
            if (release > 0 && (mask & Cast) != 0)
            {
                castUntil = now + .42;
                Start(7, off + 10, soft ? .073 + .147 * release : .32 + .36 * release, 1.08 - release * .08,
                      0);
                Start(8, off + 11, (soft ? .178 : .64) * Smooth((release - .15) / .82),
                      1.035 - .035 * release, 0);
            }
            else if (back && (mask & Erase) != 0 && now - lastErase >= (soft ? .395 : .36))
            {
                lastErase = now;
                int slot = 5 + (++motif & 1);
                Start(slot, off + slot, soft ? .099 : .125, .958 + .084 * dice.NextDouble(), -.08);
            }
            else if (tick && !back && (mask & Keys) != 0 && now >= nextKey)
            {
                double rest = Math.Min(1, (now - lastKey) / .31);
                lastKey = now;
                nextKey = now + (soft       ? .096 + .036 * dice.NextDouble()
                                 : off == 0 ? .081
                                            : .36 + .22 * dice.NextDouble());
                int note = (recent + 1 + dice.Next(4)) % 5;
                recent = note;
                double gain = (.054 + rest * .023 + level * .014) * (.91 + dice.NextDouble() * .18);
                // A long run should blend into a ribbon, while the first
                // letter after a break still makes a distinct little wisp.
                if (soft)
                    gain *= .66 + .27 * rest;
                Start((++motif & 0x7fffffff) % 5, off + note, gain, .97 + .06 * dice.NextDouble(),
                      dice.NextDouble() * .21 - .105);
            }
            int kind = Category(accent);
            if ((mask & kind) == 0 || now < castUntil)
                return;
            bool pointer = kind == Pointer;
            int slotId = pointer ? 9 : 10;
            if (now < (pointer ? nextPointer : nextShortcut) || voice[slotId].gain > 0)
                return;
            if (pointer)
                nextPointer = now + (accent == Accent.Scroll ? .76 : .42);
            else
                nextShortcut = now + .42;
            Start(slotId, 35 + (int)accent, (soft ? .53 : 1) * (.29 + .06 * dice.NextDouble()),
                  .971 + .058 * dice.NextDouble(), 0, kind);
        }

        static short Output(double x)
        {
            // Continuous soft knee above 72% leaves the quiet material untouched.
            double peak = Math.Abs(x);
            if (peak > .72)
                x = Math.Sign(x) * (.72 + .24 * Math.Tanh((peak - .72) / .24));
            return (short)Math.Round(x * 32767);
        }

        internal void Render(short[] block, double level, double volume, int mask)
        {
            if ((mask & Air) == 0)
                level = 0;
            double ambient = (mask & Mist) != 0 ? .68 : 1;
            if (balance != null)
                ambient *= balance.Bed * ((mask & Halo) != 0 ? 1.07 : 1);
            goal[0] = ambient * .103 * Smooth((level - .095) / .56);
            goal[1] = ambient * .085 * Smooth((level - .34) / .59);
            goal[2] = ambient * .067 * Smooth((level - .68) / .32);
            for (int i = 0; i < voice.Length; i++)
                if ((mask & (i < 5 ? Keys : i < 7 ? Erase : i < 9 ? Cast : voice[i].part)) == 0)
                    voice[i].gain = 0;
            int offset = balance == null ? Offset(mask) : 0;
            double amount = Math.Min(1, Math.Max(0, volume));
            for (int frame = 0; frame < block.Length; frame += 2)
            {
                double l = 0, r = 0;
                for (int i = 0; i < 3; i++)
                {
                    bed[i] += (goal[i] - bed[i]) * (goal[i] > bed[i] ? .00055 : .0011);
                    int pos = (starts[offset + 7 + i] + phase) * 2;
                    l += pcm[pos] * bed[i];
                    r += pcm[pos + 1] * bed[i];
                }
                if (++phase >= Rate * 4)
                    phase = 0;
                for (int i = 0; i < voice.Length; i++)
                {
                    var v = voice[i];
                    if (v.gain == 0)
                        continue;
                    int at = (int)v.at, j = at * 2;
                    double f = v.at - at;
                    l += (pcm[j] + f * (pcm[j + 2] - pcm[j])) * v.gain * (1 - v.pan);
                    r += (pcm[j + 1] + f * (pcm[j + 3] - pcm[j + 1])) * v.gain * (1 + v.pan);
                    v.at += v.speed;
                    if (v.at >= v.until)
                        v.gain = 0;
                    voice[i] = v;
                }
                master += (amount - master) * .004;
                block[frame] = Output(l * master / 32768);
                block[frame + 1] = Output(r * master / 32768);
            }
        }
    }
}
