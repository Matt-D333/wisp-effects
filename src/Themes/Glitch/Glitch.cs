// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;

namespace WispDesktop
{
    internal static partial class Glitch
    {
        const int Mint = 0x55FF98, Plasma = 0x58EFFF, Flash = 0xCFFFF6, Grid = 0x00332E;
        const int Green = 0x11CB70, Pool = 0x007F71, Shift = 0xB998FF;
        const double Pitch = 9.45, Row = 9.3;

        // Twenty-four invented, hand-drawn 3 by 5 glyphs. A tiny alphabet lets
        // the edge, cursor and shortcut effects share a language.
        static readonly int[] Glyphs = { 0x29CE, 0x25D5, 0x2ABA, 0x62A3, 0x1574, 0x29AB, 0x1ACA, 0x2A71,
                                         0x198D, 0x23E2, 0x1AA5, 0x468E, 0x555A, 0x4CA7, 0x15D6, 0x251D,
                                         0x2B13, 0x559C, 0x4F52, 0x6A99, 0x2C6C, 0x53A3, 0x1C57, 0x5CB1 };

        internal static int Rune(int seed)
        {
            return Glyphs[(int)(EdgeCanvas.Seed(seed) * Glyphs.Length)];
        }

        static double Ease(double x)
        {
            return EdgeCanvas.Smooth(x);
        }

        // Pre-scan each glyph into continuous runs. Subpixel coverage on
        // the moving axis keeps thin phosphors from jumping between rows.
        struct Stroke
        {
            internal byte X, Y, Length;
        }

        static Stroke[][] Etch()
        {
            var result = new Stroke[Glyphs.Length][];
            for (int i = 0; i < Glyphs.Length; i++)
            {
                var strokes = new System.Collections.Generic.List<Stroke>(9);
                for (byte row = 0; row < 5; row++)
                {
                    int bits = Glyphs[i] >> (row * 3);
                    for (byte j = 0; j < 3; j++)
                    {
                        if ((bits & (1 << j)) == 0)
                            continue;
                        byte n = 1;
                        while (j + n < 3 && (bits & (1 << (j + n))) != 0)
                            n++;
                        strokes.Add(new Stroke { X = j, Y = row, Length = n });
                        j += (byte)(n - 1);
                    }
                }
                result[i] = strokes.ToArray();
            }
            return result;
        }

        static readonly Stroke[][] Strokes = Etch();

        static void Trace(EdgeCanvas c, double x, double y, double width, double height, int rgb, int power)
        {
            if (y + height <= 0 || y >= c.Height)
                return;
            int start = Math.Max(0, (int)(x + .5)), stop = Math.Min(c.Width, (int)(x + width + .5));
            if (stop <= start)
                return;
            double end = y + height;
            int endY = Math.Min(c.Height, 1 + (int)end);
            for (int j = Math.Max(0, (int)y); j < endY; j++)
            {
                int alpha = (int)(power * Math.Min(1, Math.Min(end - j, j + 1 - y)));
                int p = c.Origin + j * c.Inward + start * c.Along;
                for (int i = start; i < stop; i++, p += c.Along)
                    c.Blend(p, rgb, alpha);
            }
        }

        static void Code(EdgeCanvas c, double x, double y, int seed, int rgb, double a, double unit,
                         double fault)
        {
            if (a < .012)
                return;
            var lines = Strokes[(int)(EdgeCanvas.Seed(seed) * Strokes.Length)];
            double step = unit * c.Scale;
            double x0 = x * c.Scale - step * 1.50, y0 = y * c.Scale - step * 2.5;
            int intensity = (int)(Math.Min(a, 1.15) * 255);
            double slip = fault * step * 1.9;
            if (fault > .06)
            {
                c.Block(x - 4 - fault * 4, y + .2, 6 + fault * 7, .75, Plasma, a * fault * .66);
                c.Block(x + 2, y - .8, 4 + fault * 3, 1, Shift, a * fault * .68);
            }
            // The key is offset to the underside of the actual strokes.
            // Flat, translucent black rectangles show up as boxes on paper.
            for (int i = 0; i < lines.Length; i++)
            {
                var s = lines[i];
                double px = x0 + step * s.X + (s.Y == 2 ? slip : 0), py = y0 + step * s.Y;
                Trace(c, px + .38 * step, py + .61 * step, s.Length * step + .22, step * 1.12, Grid,
                      (int)(intensity * .84));
            }
            for (int i = 0; i < lines.Length; i++)
            {
                var s = lines[i];
                double px = x0 + step * s.X + (s.Y == 2 ? slip : 0), py = y0 + step * s.Y;
                Trace(c, px, py, Math.Max(1, s.Length * step - .08), Math.Max(.91, step * .88), rgb,
                      intensity);
            }
        }

        static void Column(EdgeCanvas c, int i, double x, double show, double heat, double t)
        {
            int k = c.Side * 10901 + (i + 10000) * 83;
            double a = EdgeCanvas.Seed(k), b = EdgeCanvas.Seed(k + 1), r = EdgeCanvas.Seed(k + 2);
            double crest = .5 + .25 * Math.Sin(.279 * i - .83 * t) + .25 * Math.Sin(i * .082 + t * 1.14);
            double far = EdgeCanvas.Seed(k + 9);
            double q = c.Energy, quiet = c.Quiet ? .28 : 1;
            double clock = t * (.58 + 1.28 * a) + b * 4;
            int frame = (int)Math.Floor(clock + .5);
            double advance = clock - frame;
            double flow = (.5 + .5 * Math.Sin(2.23 * t + i * 1.04)) * q;
            // Faults affect a few neighbours, never the whole frame. Lock
            // each rain thread onto the nearest row before releasing it.
            double jitter = Ease((Math.Sin(3.1 * t + i * .36) - .63) / .37) * q * q * quiet;
            double u = c.Release;
            double sync = Ease((u - .011 - .038 * r) / .156);
            double pop = Ease((u - .012) / .12) * (1 - Ease((u - .13) / .127));
            double shiver = (1 - sync) * (quiet * jitter + pop * quiet);
            double fault = shiver * (.25 + .75 * far);
            double drift = Ease((u - .27 - .102 * b) / .504);
            double end = 1 - Ease((u - .37 - .24 * a) / .36);
            double step = (.97 + .40 * r) * (1 - sync) + 1.20 * sync;
            double leader = 5.8 + (1 + heat * (8 + 22 * crest + 16 * b)) * (.82 + .18 * flow) + .94 * c.Beat;
            double reach = leader + (Math.Floor(leader / Row + .5) * Row + 1.4 - leader) * sync;
            double lift = drift * drift * (14 + quiet * (20 + 38 * a)) * q;
            double left = x + (1 - sync) * quiet * ((r - .5) * 3.1 + Math.Sin(t * 1.33 + a * 16) * .8);
            left += fault * (r > .55 ? 1 : -1) * 6;
            double center = left + (r - .5) * drift * 10 * quiet;
            double bright = show * end * (.45 + .55 * far) * (.71 + .39 * crest + .22 * flow);
            double vivid = Ease((q - .078) / .22);
            double halo = bright * (.53 + .47 * heat);
            if (bright < .004)
                return;
            if (!c.Quiet && (far > .46 || r > .86))
            {
                double back = left + 3.95;
                double ht = (reach + 13) * (.51 + .39 * a);
                double haze = halo * (.22 + .17 * flow) * (1 - sync);
                c.Block(back, 1 + lift * .36, .81, ht, Pool, haze);
                c.Block(back, ht * .44 + lift * .36, .83, 2 + b * 4, Plasma, haze);
                c.Block(back + 2, ht + lift * .36, 1, 1.27, Mint, haze * 1.5);
            }
            double ground = bright * (1 - Ease((u - .225) / .285));
            // Long conductors fade before the leading glyphs detach.
            double line = ground * (.21 + .39 * flow);
            c.Block(center - .69, 1, 1.27, reach * .69, Pool, line * .6);
            if (far > .6)
                c.Block(center + .92, 2 + reach * .37, .74, reach * .35, Green, line * .52);
            c.Block(center - 1.17, lift, 2.4, 1.6 + 2.4 * crest, Green, ground * .42);
            if (far > .57)
                c.Dot(center, 2 + lift * .34, 7.5, Mint, ground * .13);
            if (vivid < 1)
            {
                c.Dot(center, 4 + lift, 6.8, Mint, bright * .54 * (1 - vivid));
                c.Block(center - 1.2, 3.8 + lift, 2.6, 1.44, Flash, bright * (1 - vivid));
            }
            if (vivid <= .004)
                return;
            double scan = Ease((u - .173) / .45);
            double latency = Ease((u - .268) / .21) * q;
            double sweep = Math.Min(13 + 42 * q, c.Depth - 14);
            double cursor = 1 + scan * sweep + latency * (3.1 * crest + 2.3 * flow - 2);
            double fracture = Ease((u - .255 - .08 * r) / .36) * quiet;
            double lane = Ease((u - .103) / .10) * (1 - Ease((u - .37) / .37));
            if (lane > 0)
            {
                c.Dot(center, cursor, 6.3, Plasma, lane * show * (.31 + .12 * far));
                double flare = lane * bright;
                double snap = Ease((u - .096 - .059 * crest) / .115) * (1 - Ease((u - .301) / .227));
                double discharge = flare * snap * quiet * (.26 + .59 * heat);
                c.Dot(center, cursor + 2, 9.1, Green, discharge * .46);
                if (far > .27 && discharge > .008)
                {
                    double front = cursor + (4.1 + 33 * a) * (1 - drift) * q;
                    double tail = front - cursor;
                    double split = (r - .5) * (3 + 36 * fracture);
                    double cut = center + split;
                    double signal = discharge * Ease((c.Depth - front - 4) / 7);
                    c.Block(cut - .62, cursor, 1.06, tail, Green, .67 * signal);
                    c.Block(cut + 1.91, front - .73 * tail, .92, .41 * tail, Plasma, .72 * signal);
                    c.Dot(cut, front, 6.2, Plasma, .54 * signal);
                    int salt = k + ((int)Math.Floor(reach / Row) - frame) * 137;
                    Code(c, cut, front, salt, Flash, 1.37 * signal, 1.26 + .2 * b, fracture);
                }
                c.Block(x - 4.55, cursor, 9, .86, Flash, flare * .93);
                if (far > .36)
                {
                    double breakY = cursor + fracture * (b - .36) * (15 + 17 * q);
                    double cx = center + fracture * (a - .5) * 17;
                    flare *= Ease((c.Depth - breakY - 3.8) / 6);
                    c.Block(cx - .57, breakY - 2, 1.22, 2.4 + 3.2 * r, Pool, flare * .92);
                    c.Block(cx - 1.46, breakY, 2.7, .77, Mint, flare);
                    c.Dot(cx, breakY, 2.9, Flash, flare * .98);
                    if (far > .73)
                        c.Block(cx + 3, breakY - 4, 1.1, 2 + b * 3, Plasma, flare * .69);
                }
            }
            if (u > .285 && b > .73 && !c.Quiet)
            {
                double skip = Ease((u - .285 - .08 * a) / .577);
                double trail = skip * (1 - skip) * 4;
                double yy = cursor + skip * (9 + (23 + 32 * r) * q);
                double xx = center + skip * (r - .5) * 33;
                double power = show * vivid * q * trail * Ease((c.Depth - yy - 4) / 6);
                c.Block(xx - .58, yy - trail * 10, 1.09, trail * 10, Plasma, power * .54);
                c.Dot(xx, yy, 5.36, Mint, power * .57);
                Code(c, xx, yy, k + 137, Mint, power, 1.01, .5 * fracture);
            }
            // Row identity travels with the cell through a complete cycle.
            // Only its distance from the crest sets its decay.
            int rows = 1 + (int)((reach + 7) / Row);
            for (int j = -1; j <= rows; j++)
            {
                int index = j - frame;
                int salt = k + index * 137;
                double home = 3.4 + Row * (j + advance * (1 - sync));
                double rel = reach - home;
                double visible = Ease((rel + 8.2) / 8.4) * (1 - .75 * Ease((rel - 1) / 25));
                double lead = Ease(1 - Math.Abs(rel - 2) / 9.7);
                double front = Ease(1 - Math.Abs(home - cursor) / 11) * lane;
                double burn =
                    1 - Ease((cursor - home + 8 * drift) / (13 + 9 * far)) * Math.Min(1, scan * 1.69);
                double intensity = vivid * bright * visible * burn;
                if (intensity < .006)
                    continue;
                double local = EdgeCanvas.Seed(salt + 12);
                double y = home + lift * (.71 + .29 * local) + fracture * front * (b - .5) * 19;
                if (y < -7 || y > c.Depth)
                    continue;
                double tear = fault * Ease((local - .32) / .6);
                double px = center + tear * .9 + drift * (local - .5) * 13 * quiet;
                double al = intensity * Ease((c.Depth - y - 1.2) / 9) * (.79 + .21 * local);
                if (al < .02)
                    continue;
                double tip = Math.Max(lead, front);
                int dye = tip > .73 ? Flash : r > .73 || front > .48 ? Plasma : rel > 14 ? Green : Mint;
                if (tip > .17 || front > .11)
                {
                    c.Dot(px, y, 5.9 + tip * 2.12, r > .7 ? Plasma : Green, al * (.18 + .46 * tip));
                    if (tip > .49)
                        c.Block(px - .5, y - 5.3, 1, 4, Plasma, tip * al * .52);
                }
                Code(c, px, y, salt, dye, al * (1 + .35 * tip + .43 * pop), Math.Max(.94 / c.Scale, step),
                     tear);
            }
        }

        // Carry two narrow streams around each turn. The horizontal strip
        // owns the corner. A short scan line inside each side picks it up.
        static void Turn(EdgeCanvas c, double t, double light)
        {
            bool side = (c.Side & 1) != 0;
            for (int end = 0; end < 2; end++)
            {
                double sign = end == 0 ? 1 : -1, origin = end == 0 ? 0 : c.Length;
                for (int lane = 0; lane < 2; lane++)
                {
                    double x = 6 + lane * Pitch, a = light * (lane == 0 ? .82 : .57);
                    int hue = lane == 0 ? Mint : Plasma;
                    if (side)
                    {
                        c.Line(origin, x, origin + sign * 13, x, .83, hue, .46 * a);
                        c.Dot(origin + sign * 3, x, 2.4, hue, .63 * a);
                        continue;
                    }
                    double px = origin + sign * x;
                    double start = Math.Min(18 + lane * 6, c.Rim * .45);
                    c.Line(px, start, px, c.Rim, .76, hue, .38 * a);
                    int n = Math.Max(1, (int)Math.Round((c.Rim - start) / Row));
                    for (int j = 0; j < n; j++)
                    {
                        double y = start + (j + .5) * (c.Rim - start) / n;
                        int seed = c.Side * 367 + end * 113 + lane * 71 + j;
                        double wave = .5 + .5 * Math.Cos(t * 4.2 - j * .96 + lane * 3.4 + end);
                        double lead = wave * wave * wave;
                        c.Dot(px, y, 4.5, hue, a * (.13 + .56 * lead));
                        Code(c, px, y, seed, lead > .78 ? Flash : hue, a * (.46 + .52 * wave),
                             Math.Max(.94 / c.Scale, 1.04), 0);
                    }
                }
            }
        }

        internal static void Paint(EdgeCanvas c)
        {
            double q = c.Energy, t = c.Phase * (c.Quiet ? .28 : 1);
            double heat = Ease((q - .082) / .87);
            double span = 17 + Ease((q - .07) / .605) * (c.Length * .5 + 12);
            double glow = c.Show * (1 - Ease((c.Release - .68) / .29));
            if (c.Side != 2)
                glow *= Ease((q - .11) / .27);
            double link = glow * Ease((span - c.Length * .5 + 12) / 34) * (1 - Ease(c.Release / .23));
            if (link > .004)
                Turn(c, t, link);
            int half = (int)Math.Ceiling(Math.Min(c.Length * .5, span) / Pitch);
            for (int i = -half; i <= half; i++)
            {
                double x = c.Length * .5 + i * Pitch;
                double a = glow * Ease((span - Math.Abs(i * Pitch)) / 14);
                a *= Ease(Math.Min(x, c.Length - x) / 11);
                if (a > .002)
                    Column(c, i, x, a, heat, t);
            }
        }
    }
}
