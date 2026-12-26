// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;

namespace WispDesktop
{
    internal sealed partial class MonsoonDesign
    {
        const double Tau = 2 * Math.PI;
        const int Ink = 0x102853, Iris = 0x546ADB, Lagoon = 0x047A91, Spray = 0xC5FBFF;
        const int Breaker = 0x55E9EF, Sky = 0x6FBEFF, Dawn = 0xFFBC76;

        // The reflected sky, dark water and low sun are entirely procedural.
        // The artist has only a place, a size and the age of the drop.
        static double Ease(double t) { return EdgeCanvas.Smooth(t); }
        static double Clamp(double t) { return EdgeCanvas.Unit(t); }
        static double R(int id) { return EdgeCanvas.Seed(id); }

        static int Mix(int back, int front, double value)
        {
            uint t = (uint)(Clamp(value) * 256), s = 256 - t;
            uint a = (uint)back, b = (uint)front;
            return (int)((((a & 0xff00ff) * s + (b & 0xff00ff) * t) >> 8 & 0xff00ff) |
                         (((a & 0x00ff00) * s + (b & 0x00ff00) * t) >> 8 & 0x00ff00));
        }

        static readonly int[] glass = Glass();

        static int[] Glass()
        {
            int[] keys = { Deep, Ink, Lake, 0x276ACA, Blue, 0x16BACA, 0x55E9EF, Foam, Pearl };
            var water = new int[512];
            for (int i = 0; i < water.Length; i++)
                water[i] = Mix(keys[i / 64], keys[i / 64 + 1], (i % 64) / 64.0);
            return water;
        }

        static int Refract(double shine)
        {
            return glass[(int)(511 * Clamp(shine))];
        }

        // The upper hemisphere stretches into a fine neck, while the lower
        // hemisphere stays round. The horizon reflected in the large drops
        // bends with the surface. A light rim inside a cool shadow survives
        // on white paper, with a second, sharper reflection at the foot.
        static void Lens(EdgeCanvas c, double x, double y, double r, double neck, double lean,
                         double phase, double a)
        {
            if (r < .12 || a < .005)
                return;
            if (r * c.Scale < 2.7)
            {
                Bead(c, x, y, r, a);
                return;
            }
            double size = r * c.Scale, back = 1 / size;
            double cx = x * c.Scale - .5, cy = y * c.Scale - .5;
            double drift = .13 * Math.Sin(phase);
            int top = Math.Max(0, (int)(cy - size * (1 + neck) - 1));
            int end = Math.Min(c.Height - 1, (int)(cy + size + 1));
            for (int j = top; j <= end; j++)
            {
                double v = (j - cy) * back;
                if (v < 0)
                    v /= 1 + neck;
                double rise = Math.Max(0, -v);
                double bend = cx + size * (lean * rise * rise + .035 * v * (1 - v * v));
                double narrowing = 1 - .91 * Clamp(neck) * rise * rise;
                double inv = back / narrowing;
                int left = Math.Max(c.First, (int)(bend - size * narrowing - 1));
                int right = Math.Min(c.Last, (int)(bend + size * narrowing + 1));
                int dest = c.Origin + j * c.Inward + left * c.Along;
                for (int i = left; i <= right; i++, dest += c.Along)
                {
                    double u = (i - bend) * inv;
                    double d = 1 - v * v - u * u;
                    double cover = Clamp(.52 + d * size * .5 * narrowing);
                    if (cover < .004)
                        continue;
                    double z = Math.Sqrt(Math.Max(0, d));
                    double bank = v + .22 * u * u + .16 * u + drift;
                    double flash = Clamp(1 - 12 * Math.Abs(bank - .45 + .2 * z));
                    double horizon = Ease((bank + .21) * 3.6);
                    double rim = Clamp(1 - 4.7 * Math.Abs(z - .45));
                    double glow = .21 + .34 * horizon - .13 * u + .17 * v + .14 * flash;
                    double line = Clamp(1 - 6.4 * Math.Abs(z - .72 - u * .12));
                    double k = .42 * rim + .5 * line * Math.Max(0, v - u * .41);
                    int tone = Refract(glow + k);
                    if (z < .29)
                        tone = Mix(Lake, tone, z * 3.44);
                    double reflected = Clamp(1 - 12 * Math.Abs(z + .22 * u - .49)) * Clamp(-1.6 * v - .08);
                    if (reflected > 0)
                        tone = Mix(tone, Pearl, reflected);
                    double fog = .95 - .53 * z * z + .3 * flash + .43 * k;
                    c.Blend(dest, tone, (int)(255 * cover * a * Clamp(fog)));
                }
            }
            c.Dot(x - r * .39, y - r * .48, .36 * r, Foam, .6 * a);
            c.Dot(x - r * .37, y - r * .52, .19 * r + .35, Pearl, a);
            c.Dot(x + .42 * r, y + .57 * r, r * .23, Pearl, .91 * a);
            if (r >= 3)
            {
                c.Dot(x - r * .17, y - r * .62, .074 * r, Pearl, .93 * a);
                c.Dot(x + r * .6, y - r * .31, .107 * r, Lamp, .89 * a);
                c.Dot(x - r * .01, y + r * .72, .089 * r, Pearl, .88 * a);
            }
        }

        static void Bead(EdgeCanvas c, double x, double y, double r, double a)
        {
            if (r <= .08 || a <= .006)
                return;
            c.Dot(x, y + r * .23, 1.26 * r, Lake, .91 * a);
            c.Dot(x, y, 1.06 * r, Breaker, a);
            c.Dot(x - .19 * r, y - .22 * r, .69 * r, Pearl, a);
        }

        static void Gleam(EdgeCanvas c, double x, double y, double span, double a, int tint = Foam)
        {
            if (a < .008 || span <= .1)
                return;
            c.Dot(x, y, 1.2 * span, tint, .28 * a);
            c.Dot(x, y, .34 * span, tint, .85 * a);
            c.Line(x - span, y, x + span, y, .44, Pearl, .56 * a);
            c.Line(x, y - span * .47, x, y + span * .47, .56, Pearl, .61 * a);
            c.Dot(x, y, .16 * span + .48, Pearl, a);
        }

        // Water rings in perspective. The brightest slivers sit on the
        // crest facing the light, with a fine shadow just beyond the lip.
        static void Pool(EdgeCanvas c, double x, double y, double radius, double tilt,
                         double phase, double a, double weight = 1)
        {
            if (radius <= .35 || a < .006)
                return;
            double b = tilt * radius;
            int n = radius > 14 ? 34 : 19;
            for (int side = -1; side <= 1; side += 2)
            {
                double px = x - radius, py = y;
                for (int j = 1; j <= n; j++)
                {
                    double t = j * Math.PI / n, arc = Math.Sin(t);
                    double angle = t * 6 + phase + side * .8;
                    double shine = .5 + .5 * Math.Cos(angle + 1.46 * Math.Sin(2.52 * t + phase));
                    double xx = x - radius * Math.Cos(t);
                    double yy = y + side * b * arc * (1 + .043 * Math.Sin(2.4 * angle) + .054 * Math.Cos(t));
                    double k = a * (.29 + .71 * shine);
                    c.Line(px, py + .28, xx, yy + .28, 1.47 * weight, Lake, .81 * k);
                    c.Line(px, py, xx, yy, .76 * weight, side < 0 ? Breaker : Spray, k);
                    if (shine > .56)
                    {
                        double lift = side * arc * (1.06 + .4 * Math.Sin(phase + t));
                        c.Line(px, py - lift, xx, yy - lift, .49 * weight, Foam, (shine - .56) * a);
                    }
                    px = xx;
                    py = yy;
                }
            }
        }

        // Cross-section of a narrow stream, sampled once per row. The
        // curved lip has a dark back and a band of reflected sky. Keeping
        // a continuous surface avoids joints in the highlight at large DPI.
        static void StreamRow(EdgeCanvas c, int row, double center, double radius, double slope, double phase, double a)
        {
            if (row < 0 || row >= c.Height || a < .004 || radius < .01)
                return;
            double x = c.Scale * center - .5, r = Math.Max(.46, radius * c.Scale);
            int lo = Math.Max(c.First, (int)(x - r - .55)), hi = Math.Min(c.Last, (int)(x + r + .55));
            int p = c.Origin + row * c.Inward + lo * c.Along;
            double rim = .51 * Math.Sin(phase + .71 * slope);
            for (int i = lo; i <= hi; i++, p += c.Along)
            {
                double dx = i - x, u = dx / r;
                double k = .52 + r - Math.Abs(dx);
                double f = Clamp(1 - 4 * Math.Abs(u - rim));
                double light = Clamp(1 - 8 * Math.Abs(Math.Abs(u) - .61));
                double bright = .39 + .19 * u + .39 * f + .5 * light + .13 * slope;
                double alpha = a * Clamp(k) * (.41 + .51 * Clamp(f + u * u + light));
                c.Blend(p, Refract(bright * Clamp(k + .02)), (int)(alpha * 255));
            }
        }

        // Break the surface into fine jets at different depths.
        static void SprayFan(EdgeCanvas c, double x, double y, double span, double height, double u,
                             int seed, int count, double a, double wind = 0)
        {
            if (a < .01 || u <= 0 || u >= 1)
                return;
            for (int i = 0; i < count; i++)
            {
                int id = seed + i * 31;
                double f = R(id + 1), depth = R(id + 2);
                double t = Clamp((u - .12 * R(id + 7)) * (1.01 + R(id + 3) * .3));
                if (t <= 0 || t >= 1)
                    continue;
                double side = (i & 1) == 0 ? -1 : 1;
                double vx = span * (side * (.2 + .94 * f) + wind);
                double vy = height * (.28 + .78 * depth);
                double px = x + t * vx, py = y - 4 * vy * t * (1 - t) + span * .22 * (f - .5) * t;
                double fade = a * Ease(t * 13) * (1 - Ease((t - .53) * 2.17));
                double r = (.46 + 1.13 * R(id + 4)) * (.65 + .35 * depth);
                double trail = .019 + .073 * depth;
                c.Line(px, py + .23, px - vx * trail, py + vy * (1 - 2 * t) * 4 * trail,
                       .85 * r, Blue, .45 * fade);
                c.Line(px, py, px - vx * trail * .61, py + vy * (1 - 2 * t) * 2.44 * trail,
                       .48 * r, Foam, .94 * fade);
                if (i % 9 == 1)
                    c.Dot(px, py, 2.27 * r, Tide, .39 * fade);
                Bead(c, px, py, r, fade);
            }
        }
    }
}
