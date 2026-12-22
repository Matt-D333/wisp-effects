// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Threading.Tasks;

namespace WispDesktop
{
    internal static partial class Warlord
    {
        internal static readonly Theme Profile = new Theme(
            ThemeId.Warlord, "Fiery Warlord", "Stoke the forge.", "Forge burst", 0xFFB668, 0xFFFAF3,
            0x251918,
            new[] { "Forge burst", "Ignition", "Live coal", "Rekindle", "Die stamp", "Heat front",
                    "Struck flint", "Ember trail", "Hot wire", "Updraft", "Fire bridge", "Bronze wings",
                    "Banked coals" },
            new[] {
                "Sustain a flame. Press Enter to fold the fire inward and send the embers rising.",
                "A pinpoint of heat catches beside the caret. Deleting leaves a breath of smoke.",
                "Copy forms a coal. Paste feeds it air. Wisp never reads the clipboard.",
                "The sparks retrace their arc back into the coal.",
                "Ctrl+S strikes warm bronze. Check the app itself to confirm the save.",
                "A short front of heat sweeps across the destination. Your charge cools at its usual pace.",
                "A spark catches. Steel, embers and molten cracks flash at the pointer.",
                "The ember fades to charcoal along the oldest part of your path.",
                "A smouldering hairline follows the exposed borders of a selection.",
                "A narrow draft carries hot flecks with the scroll. Trackpad support varies.",
                "A hot coal passes through a seam in the fire.",
                "A bronze visor spreads its wings between the icons.",
                "Sparks cool behind the pointer. The bronze panel shows example readings."
            },
            new VoiceBalance(1.08, 1, .96, 1.07, 1.18, 1.07), 141);

        // Heat is the projection of two advected sheets through the same
        // table of eddies. Fixed spatial anchors split tall flames, while the
        // smaller layer climbs faster and tears the tips away.
        const int Ash = 0xAC7762, Copper = 0xD14713, Amber = 0xFF8A23, Core = 0xFFF4B6;
        const double FlameHeight = 42, Updraft = 25;
        const int Size = 512, Mask = Size - 1;

        internal static Task<byte[]> Preheat()
        {
            return Heat.Flow;
        }

        static class Heat
        {
            internal static readonly Task<byte[]> Flow = Task.Run(() => MakeFlow());
            internal static readonly int[] Palette = Temper();
            internal static readonly float[] Refraction = Lens();
            internal static readonly float[] Filaments = Contour();

            static float[] Lens()
            {
                var table = new float[512];
                for (int i = 0; i < table.Length; i++)
                {
                    double density = i / 139.0;
                    double lip = Math.Max(0, 1 - Math.Abs(density - .94) * 4.8);
                    double cavity = Math.Max(0, 1 - Math.Abs(density - 1.17) * 3.6);
                    table[i] = (float)(lip * .43 - cavity * .29);
                }
                return table;
            }

            static float[] Contour()
            {
                var table = new float[256];
                for (int k = 0; k < 256; k++)
                {
                    double light = k / 155.0;
                    table[k] = (float)(.24 * Math.Max(0, 1 - Math.Abs(light - .47) * 5));
                }
                return table;
            }
        }

        static double Noise(double x, double y, int span)
        {
            x /= span;
            y /= span;
            int u = (int)Math.Floor(x), v = (int)Math.Floor(y), mask = Size / span - 1;
            double s = EdgeCanvas.Smooth(x - u), t = EdgeCanvas.Smooth(y - v);
            int a = u & mask, b = (u + 1) & mask, c = (v & mask) * Size, d = ((v + 1) & mask) * Size;
            return ((1 - s) * EdgeCanvas.Seed(a + c) + s * EdgeCanvas.Seed(b + c)) * (1 - t) +
                   ((1 - s) * EdgeCanvas.Seed(a + d) + s * EdgeCanvas.Seed(b + d)) * t;
        }

        static byte[] MakeFlow()
        {
            var f = new byte[Size * Size];
            var options = new ParallelOptions { MaxDegreeOfParallelism = 4 };
            Parallel.For(0, Size, options, y =>
            {
                for (int x = 0; x < Size; x++)
                {
                    double s = x + 34 * (Noise(x + 151, y, 32) - .5) + 11 * (Noise(x, y + 33, 16) - .5);
                    double t = y + 22 * (Noise(x + 31, y - 9, 32) - .5);
                    double n = .48 * Noise(s, t, 32) + .29 * Noise(s - 5, t + 9, 16) +
                               .15 * Noise(s + 13, t - 47, 8) + .06 * Noise(s, t, 4) +
                               .02 * Noise(s + 5, t, 2);
                    f[y * Size + x] = (byte)(255 * EdgeCanvas.Unit(.5 + (n - .5) * 1.8));
                }
            });
            return f;
        }

        static int[] Temper()
        {
            int[] keys = { 0x471F22, 0x791A0B, 0xC82A08, 0xED410B, 0xFF7213,
                           0xFFA125, 0xFFD853, 0xFFE896, 0xFFF8CE };
            var table = new int[512];
            for (int k = 0; k < 512; k++)
            {
                int m = k / 64, a = keys[m], b = keys[m + 1], v = k % 64;
                for (int shift = 0; shift <= 16; shift += 8)
                    table[k] |= ((((a >> shift) & 255) * (64 - v) + ((b >> shift) & 255) * v) / 64) << shift;
            }
            return table;
        }

        [System.Runtime.CompilerServices.MethodImpl(
            System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        static int Sample(byte[] f, int fx, int fy)
        {
            int x = (fx >> 8) & Mask, x1 = (x + 1) & Mask, y = ((fy >> 8) & Mask) * Size,
                y1 = (y + Size) & (Size * Size - 1);
            int a = fx & 255, b = fy & 255;
            int u = f[y + x] * (256 - a) + f[y + x1] * a, v = f[y1 + x] * (256 - a) + f[y1 + x1] * a;
            return (u * (256 - b) + v * b) >> 16;
        }

        internal static void Paint(EdgeCanvas c)
        {
            double u = c.Release, q = c.Energy, charge = EdgeCanvas.Smooth((q - .09) / .9);
            double up = EdgeCanvas.Smooth(u / .145), blow = up * (1 - EdgeCanvas.Smooth((u - .15) / .46));
            double spent = EdgeCanvas.Smooth((u - .19) / .59);
            double phase = c.Phase + (c.Quiet ? .33 : 1.45) * u;
            double t = phase * (c.Quiet ? .46 : 1);
            double surge = c.Quiet ? .28 : 1;
            double grow = EdgeCanvas.Smooth((q - .09) / .61);
            bool bottom = c.Side == 2, side = (c.Side & 1) != 0;
            double show = c.Show * (1 - EdgeCanvas.Smooth((u - .36) / .64));
            double forcing = .90 + .10 * c.Beat;
            double lift = 1 + blow * surge * (.22 + .70 * charge);
            double height = (4 + FlameHeight * charge * forcing) * lift * (bottom ? 1 : side ? .78 : .53);
            if (c.Quiet)
                height *= .68;
            double fire = EdgeCanvas.Smooth((q - .18) / .43);
            double half = c.Length * .5;
            double coverage = 14 + (half + 32) * grow;
            double speed = Updraft * (.64 + .36 * q);
            double stride = 1 / c.Scale;
            int limit = Math.Min(c.Height, (int)Math.Ceiling((height * 1.47 + 7) * c.Scale));
            double skew = side ? c.Side == 1 ? 1 : -1 : .15;
            int off = (int)(256 * (c.Side * 53 + skew * (side ? 1.97 : 1) * speed * t));
            int yA = (int)(256 * (79 * c.Side - speed * t)), yB = (int)(256 * (130 + speed * 1.59 * t));
            int dx = (int)(256 * stride * 1.18), dy = (int)(256 * stride * (side ? .85 : .70) / lift);
            int lean = (int)(256 * stride * skew * (.16 + .23 * blow));
            double flare = blow * (.28 + .61 * q);
            double coil = .46 + .54 * EdgeCanvas.Smooth((q - .01) / .28);
            double edgeFade = 1 / Math.Max(.5, 8 * c.Scale);
            int[] palette = Heat.Palette;
            float[] lens = Heat.Refraction, fringe = Heat.Filaments;
            int strideX = c.Scale >= 1.30 && c.Width > 650 ? 2 : 1;
            int strideY = (strideX == 2 || blow > .23) ? 2 : 1;
            int boundary = (int)(7 * c.Scale) + 1;
            // The hot sheet has dispersed before the last sparks land. Keep
            // the charcoal bed but skip empty samples in that final phase.
            double burn = fire * (1 - spent);
            bool lit = burn > .004;
            if (!lit)
                limit = Math.Min(limit, boundary);
            double cooling = Math.Max(0, spent * 1.24 - .24);
            byte[] f = Preheat().Result;

            c.Columns(0, c.Width, (first, lastColumn) => {
                for (int i = first; i < lastColumn; i++)
                {
                    double x = (i + .5) * stride;
                    double distance = bottom ? Math.Abs(x - half) : Math.Min(x, c.Length - x);
                    double a = EdgeCanvas.Smooth((coverage - distance) / Math.Min(40, coverage));
                    if (!bottom)
                        a *= EdgeCanvas.Smooth((q - .15) / .27);
                    // Feather the advancing front into the narrow turning seam.
                    double bend = side ? EdgeCanvas.Smooth(distance / 47) : 1;
                    a *= .94 + .06 * bend;
                    if (a < .001)
                        continue;
                    int p = c.Origin + i * c.Along;
                    int seed = (int)(x * 128) + c.Side * 1271;
                    double grit = Sample(f, seed * 4, 51126);
                    double bed = 1.38 + .008 * grit + 1.2 * q;
                    int baseA = Sample(f, seed, 10381 + c.Side * 512);
                    double foot = .52 + .00364 * baseA;
                    double hot = (.66 + .44 * charge) * (.52 + .003 * grit) + .12 * c.Beat + .4 * flare;
                    int nx = i * dx + off, ny = yA;
                    int mx = i * dx * 2 - off / 2, my = yB;
                    double fade = show * a;
                    double fuel = height * foot * (.11 + .89 * bend);
                    double coal = Sample(f, seed * 9 + 2987, 4481 + seed / 3) / 255.0;
                    double shine = EdgeCanvas.Smooth((q - .67) / .29) * (.36 + .64 * coal);
                    double tongue = EdgeCanvas.Smooth((baseA - 75) / 142.0);
                    double arc = blow * charge * surge * tongue;
                    double tear = (.45 + .55 * coal) * blow;
                    double strata = q * .64 + .36;
                    double opacity = burn * fade * (.26 + .74 * bend);
                    double tail = 2.07 / fuel;
                    int last = Math.Min(limit, (int)((fuel * 1.18 + 7) * c.Scale));
                    int advance = 1;
                    if (strideX == 2 && (i & 1) != 0 && i + 1 < c.Width)
                        last = Math.Min(last, boundary);
                    for (int j = 0; j < last; j += advance, p += c.Inward * advance, nx += lean * advance,
                             ny += dy * advance, mx -= lean * advance, my -= dy * 2 * advance)
                    {
                        double y = (j + .5) * stride;
                        double mask = Math.Min(1, (c.Height - 1 - j) * edgeFade);
                        double z = y - bed;
                        if (j == boundary)
                            advance = strideY;
                        if (z < 1.15)
                        {
                            double crack = 1 - Math.Min(1, Math.Abs(z) * .85);
                            double ember =
                                (.19 * hot + .38 * crack * coil + .24 * coal + .37 * flare) * (1 - spent);
                            if (z < -.25)
                                ember *= .24 + .67 * coal;
                            int heat = (int)(ember * 415);
                            int alpha = (int)(fade * (112 + 84 * hot + 63 * crack) * mask * (1 - .19 * cooling));
                            c.Blend(p, heat < 40 ? 0x231821 : palette[Math.Min(511, heat)], alpha);
                        }
                        if (opacity < .004)
                            continue;
                        int n = Sample(f, nx, ny);
                        int m = Sample(f, mx + n * 11, my);
                        double fold = lens[n + (m >> 3)] * strata;
                        double thickness = .34 + n * .0066 + m * .0031 - y * tail + arc * .13;
                        if (thickness < -.57)
                            continue;
                        double root = EdgeCanvas.Unit(z * .83 + .45);
                        thickness += fold * root;
                        if (thickness <= 0)
                        {
                            if (thickness > -.36 && y > 6)
                            {
                                int haze = (int)(opacity * mask * (1 + thickness * 2.77) * 13);
                                if (haze > 0)
                                    c.Blend(p, 0x805453, haze);
                            }
                            continue;
                        }
                        double lip = thickness < 1.6 ? fringe[(int)(thickness * 155)] : 0;
                        double light =
                            thickness + .13 * hot + .08 * c.Beat + flare * .54 - spent * .98 + fold * .41 + lip;
                        if (z < 7)
                            light += Math.Max(0, 1 - Math.Abs(z - 2) * .2) * shine * 1.09;
                        int k = (int)(light * 151);
                        double amount = thickness * .66 + .077 + lip;
                        if (amount > 1)
                            amount = 1;
                        int strength = (int)(opacity * (.23 + .77 * root) * mask * (42 + 210 * amount) * amount);
                        c.Blend(p, palette[k < 0 ? 0 : k > 511 ? 511 : k], strength);
                        if (z > -.3 && z < 1.3)
                            c.Blend(p, Core, (int)(shine * opacity * (118 + tear * 92) * (1 - Math.Abs(z - .5))));
                    }
                }
            });
            if (strideY > 1 && lit)
                FillSheet(c, limit, boundary, strideX);
            Cinders(c, t, coverage, show, charge, blow, side, bottom);
            if (!side && q > .25)
                Corners(c, t, show, charge, blow);
            if (u > .001 && !c.Quiet)
                Breakup(c, show, coverage, charge, side, bottom);
        }

        // The tall region of a flame is optically soft. Interpolate only
        // that sheet on dense displays. Keep the seam and sparks at native
        // resolution. Adjacent packed lanes are averaged without carry.
        static int Mean(int a, int b)
        {
            return (a & b) + (int)(((uint)(a ^ b) & 0xFEFEFEFEu) >> 1);
        }

        static void FillSheet(EdgeCanvas c, int limit, int row, int step)
        {
            int[] pixels = c.Pixels;
            for (int j = row; j < limit; j++)
            {
                int start = c.Origin + j * c.Inward;
                if ((j - row) % 2 == 1)
                {
                    if (j + 1 >= limit)
                        continue;
                    int p = start;
                    for (int i = 0; i < c.Width; i += step, p += c.Along * step)
                        pixels[p] = Mean(pixels[p - c.Inward], pixels[p + c.Inward]);
                }
                if (step == 1)
                    continue;
                int q = start + c.Along;
                for (int i = 1; i + 1 < c.Width; i += 2, q += c.Along * 2)
                    pixels[q] = Mean(pixels[q - c.Along], pixels[q + c.Along]);
            }
        }

        static void Corners(EdgeCanvas c, double t, double show, double q, double blow)
        {
            // A spray bends around each corner into the neighbouring strip.
            // Keep its anchor inside the fixed 62-unit rim even in a large cast.
            double len = Math.Min(62, c.Depth);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                double start = sign > 0 ? 0 : c.Length;
                for (int i = 0; i < 6; i++)
                {
                    double phi = t * 1.21 + i * 1.17 + sign;
                    double strength = show * EdgeCanvas.Smooth(q / .66) * (.79 + .21 * Math.Cos(phi)) *
                                      (1 - EdgeCanvas.Smooth((c.Release - .13) / .47));
                    double x = start + sign * 3, y = 3;
                    for (int j = 1; j <= 20; j++)
                    {
                        double f = j * .05, wave = Math.Sin(f * Math.PI);
                        double curve =
                            (.8 + .92 * Math.Sin(phi + 5.5 * f)) * wave * (1.6 + .7 * i + 3 * blow);
                        double xx = start + sign * (1.3 + i * .66 + curve), yy = 3 + (len - 3) * f;
                        double alpha = strength * (.29 + .31 * wave) * (.34 + .66 * (1 - f));
                        c.Line(x, y, xx, yy, 4.1, Copper, alpha * .64);
                        c.Line(x, y, xx, yy, 1.19, i == 1 ? Core : Amber, alpha * .63);
                        x = xx;
                        y = yy;
                    }
                }
            }
        }

        static void Breakup(EdgeCanvas c, double show, double reach, double q, bool side, bool bottom)
        {
            // Emit lifted droplets from coherent hot patches rather than
            // unrelated radial explosions. Each particle keeps its own origin.
            double u = c.Release;
            int count = (int)(c.Length / 5) + 2;
            for (int i = 0; i < count; i++)
            {
                int k = i * 779 + c.Side * 8701;
                double h = EdgeCanvas.Seed(k), a = EdgeCanvas.Seed(k + 1), b = EdgeCanvas.Seed(k + 2);
                double flight = EdgeCanvas.Unit((u - .095 - .2 * b) / (.55 + .28 * h));
                if (flight <= 0 || flight >= 1)
                    continue;
                double x = (i + a) * c.Length / count;
                double dist = bottom ? Math.Abs(x - c.Length * .5) : Math.Min(x, c.Length - x);
                double seed = EdgeCanvas.Smooth((reach - dist) / 12);
                if (!bottom)
                    seed *= EdgeCanvas.Smooth((c.Energy - .16) / .30);
                if (side)
                    seed *= EdgeCanvas.Smooth(dist / 20);
                if (seed < .01)
                    continue;
                double age = 1 - (1 - flight) * (1 - flight);
                double push = 1 - (1 - flight) * (1 - flight) * (1 - flight);
                double rise = (.34 + .66 * q) * ((8 + 9 * h) + push * (18 + 108 * h)) - 37 * flight * flight;
                double distance = (a - .49) * age * (22 + 52 * b) + Math.Sin(7 * flight + i) * 11 * flight;
                if (side)
                    distance += (c.Side == 1 ? -1 : 1) * age * 39;
                double y = rise * (bottom ? 1 : .84);
                double alpha = seed * show * EdgeCanvas.Smooth((c.Depth - y) / 8) *
                               EdgeCanvas.Smooth(flight / .19) *
                               (1 - EdgeCanvas.Smooth((flight - .24) / .76));
                x += distance;
                if (alpha < .01)
                    continue;
                double size = .42 + .65 * b;
                if (a > .76)
                    c.Dot(x, y, size * 5, Copper, .38 * alpha);
                c.Line(x, y, x - .04 * distance, y - (1 + 4.8 * h) * (1 - flight), size,
                       b > .42 ? Core : Amber, alpha);
            }
        }

        static void Cinders(EdgeCanvas c, double t, double reach, double show, double q, double blow,
                            bool side, bool bottom)
        {
            double u = c.Release;
            int count = (int)(c.Length / (c.Quiet ? 23 : 8)) + 1;
            for (int i = 0; i < count; i++)
            {
                int k = i * 17 + c.Side * 39851;
                double a = EdgeCanvas.Seed(k), b = EdgeCanvas.Seed(k + 2), h = EdgeCanvas.Seed(k + 4);
                double x = (i + a) * c.Length / count;
                if (i == 0 && bottom)
                    x = c.Length * .5;
                double d = bottom ? Math.Abs(x - c.Length * .5) : Math.Min(x, c.Length - x);
                double vis = EdgeCanvas.Smooth((reach - d) / 17) * show;
                if (!bottom)
                    vis *= EdgeCanvas.Smooth((c.Energy - .15) / .33);
                if (side)
                    vis *= EdgeCanvas.Smooth(d / 22);
                if (vis <= .005)
                    continue;
                double age = (t * (.39 + .39 * h) + b) % 1;
                double rise = EdgeCanvas.Smooth(age);
                double op = Math.Sin(age * Math.PI);
                double gust = (c.Quiet ? 9 : 19 + 64 * q) * Math.Sqrt(u) * EdgeCanvas.Smooth(u / .26);
                double y = 3 + (.14 + .86 * q) * (12 + 38 * h) * rise + gust * (.3 + .7 * h);
                double drift = rise * (.25 + q) * (Math.Sin(t * 2 + i) * 6 + 12 * (a - .5));
                if (side)
                    drift += (c.Side == 1 ? -1 : 1) * (18 + u * 13) * rise;
                x += drift;
                double alpha = vis * op * (.37 + .62 * b) * EdgeCanvas.Smooth((c.Depth - y) / 6);
                double size = .52 + .53 * h + .23 * blow;
                if (alpha < .002)
                    continue;
                if (b > .72)
                {
                    c.Dot(x, y, 4.5 * size, Copper, .27 * alpha);
                    c.Dot(x, y, 1.7 * size, Amber, alpha);
                }
                c.Line(x, y, x - .07 * drift, y - size * (.6 + 2.5 * h + 2 * blow), size,
                       b > .72  ? Core
                       : b > .2 ? Amber
                                : Ash,
                       alpha);
            }
            if (bottom)
            {
                double f = (1 - EdgeCanvas.Smooth((c.Energy - .12) / .42)) * show;
                double x = c.Length * .5;
                c.Dot(x, 3, 14, Copper, .64 * f);
                c.Dot(x, 3, 6, Amber, .92 * f);
                c.Dot(x, 3, 2, Core, 1.6 * f);
            }
        }
    }
}
