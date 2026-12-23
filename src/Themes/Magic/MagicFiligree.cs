// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;

namespace WispDesktop
{
    internal static partial class EdgeRenderer
    {
        internal sealed partial class ChargeBand
        {
            // Blend two premultiplied pairs in parallel. An exact byte alpha is
            // preserved at both endpoints, without relying on unsafe pointer code.
            [System.Runtime.CompilerServices.MethodImpl(
                System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
            static int ScreenInk(int dest, int src)
            {
                if (dest == 0 || src == 0)
                    return dest | src;
                unchecked
                {
                    uint x = (uint)dest, y = (uint)src, inv = 256 - (y >> 24);
                    const uint mask = 0x00ff00ff;
                    return src +
                           (int)((((x & mask) * inv) >> 8 & mask) | ((((x >> 8) & mask) * inv) & 0xff00ff00));
                }
            }

            [System.Runtime.CompilerServices.MethodImpl(
                System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
            void Hair(int start, double y, int dye, double heat)
            {
                if (heat < .9 || y < 0 || y >= depth - 1)
                    return;
                int i = (int)y, c = start + i * jump;
                var a = dyes[dye];
                px[c] = ScreenInk(px[c], a[(int)(heat * (1 + i - y))]);
                c += jump;
                px[c] = ScreenInk(px[c], a[(int)(heat * (y - i))]);
            }

            [System.Runtime.CompilerServices.MethodImpl(
                System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
            void Soft(int start, double y, int r, int dye, double heat)
            {
                if (heat <= .8)
                    return;
                var a = dyes[dye];
                int lo = Math.Max(0, (int)y - r), hi = Math.Min(depth - 1, (int)y + r + 1);
                double s = 1.0 / (r + .65), v = (lo - y) * s;
                for (int i = lo, c = start + lo * jump; i <= hi; i++, v += s, c += jump)
                {
                    double f = 1 - v * v;
                    if (f > 0)
                        px[c] = ScreenInk(px[c], a[(int)(heat * f * f)]);
                }
            }

            void Glint(double u, double v, double size, int tint, double opacity)
            {
                if (opacity < .01 || size <= 0)
                    return;
                int r = (int)Math.Ceiling(size * 1.45), mid = (int)Math.Round(u);
                for (int x = Math.Max(0, mid - r); x <= Math.Min(limit - 1, mid + r); x++)
                {
                    double f = Math.Max(0, 1 - Math.Abs(x - u) / (r + .1));
                    int start = basePixel + x * step;
                    Soft(start, v, r, tint, 57 * opacity * f * f);
                    Hair(start, v, tint, 221 * opacity * f);
                    if (f > .72)
                        Soft(start, v, Math.Max(1, (int)(r * (f - .7) * 2)), tint, 179 * opacity * f);
                    if (f > .87)
                        Hair(start, v, W, 236 * opacity);
                }
            }

            // Fine lines for the last few percent of a charge. Lay short sections
            // of gold leaf on the same pixel surface as the light. A passing sheen
            // follows each curve. The brass itself stays still, even at the corners.
            struct Quill
            {
                internal readonly double[] x, y, taper;
                internal readonly double tint;
                internal readonly int colour;
                internal readonly int count;

                internal Quill(int dye, double gain, double x0, double y0, double x1, double y1, double x2,
                               double y2, double x3, double y3)
                {
                    colour = dye;
                    tint = gain;
                    // Precompute the centreline once. Distance sampling keeps density even
                    // where a vein curls back at its tip.
                    double arc = 0, ox = x0, oy = y0;
                    const int segments = 96;
                    var length = new double[segments + 1];
                    for (int i = 1; i <= segments; i++)
                    {
                        double s = i / (double)segments;
                        double tx = At(x0, x1, x2, x3, s), ty = At(y0, y1, y2, y3, s);
                        arc += Math.Sqrt((ox - tx) * (ox - tx) + (oy - ty) * (oy - ty));
                        length[i] = arc;
                        ox = tx;
                        oy = ty;
                    }
                    count = Math.Max(2, (int)Math.Ceiling(2.65 * arc));
                    x = new double[count];
                    y = new double[count];
                    taper = new double[count];
                    int seg = 1;
                    for (int i = 0; i < count; i++)
                    {
                        double f = (i + .5) / count, d = f * arc;
                        while (seg < segments && length[seg] < d)
                            seg++;
                        double s = (seg - 1 +
                                    (d - length[seg - 1]) / Math.Max(1e-6, length[seg] - length[seg - 1])) /
                                   segments;
                        x[i] = At(x0, x1, x2, x3, s);
                        y[i] = At(y0, y1, y2, y3, s);
                        taper[i] = Math.Sqrt(Math.Sin(Math.PI * f)) * (1 - .34 * f);
                    }
                }

                static double At(double p, double q, double r, double s, double a)
                {
                    double b = 1 - a;
                    return b * b * b * p + 3 * b * a * (b * q + a * r) + a * a * a * s;
                }
            }

            // One side of each motif. In the inverted edge frame the pendant points
            // towards the page. A deliberately open outline keeps moving text legible.
            static readonly Quill[] plume = { new Quill(G, .90, 4, 51, 12, 37, 6, 16, 60, 8),
                                              new Quill(W, .68, 9, 36, 26, 8, 34, 31, 92, 6),
                                              new Quill(M, .85, 8, 48, 18, 15, 43, 41, 77, 11),
                                              new Quill(I, .55, 4, 25, 4, 9, 23, 5, 51, 4),
                                              new Quill(G, .75, 14, 30, 26, 45, 42, 15, 32, 17),
                                              new Quill(W, .53, 24, 36, 37, 32, 27, 22, 31, 17),
                                              new Quill(G, .71, 32, 28, 55, 7, 64, 29, 112, 4),
                                              new Quill(M, .68, 13, 50, 10, 27, 51, 41, 66, 17),
                                              new Quill(G, .67, 2, 19, 11, 2, 26, 12, 34, 3) };
            // Extend the goldwork over the joint. The two strips sample the
            // same curves and travelling highlights in perpendicular coordinates.
            static readonly Quill[] tendrils = {
                new Quill(G, .96, 15, 17, 49, -1, 68, 27, 117, 6),
                new Quill(I, .92, 21, 11, 50, 32, 77, -4, 105, 17),
                new Quill(M, 1, 26, 26, 38, 9, 89, 3, 132, 18),
                new Quill(W, .78, 18, 23, 47, 15, 66, 19, 100, 5),
                new Quill(G, .66, 39, 9, 78, -9, 57, 34, 92, 16),
            };

            static readonly Quill[] crescent = { new Quill(G, .91, .1, 24, 13, 24, 26, 8, 54, 9),
                                                 new Quill(M, .86, 2, 25, 31, 31, 38, 3, 92, 6),
                                                 new Quill(W, .73, 8, 21, 27, 28, 55, 7, 78, 10),
                                                 new Quill(G, .76, 22, 24, 36, 19, 20, 11, 41, 8),
                                                 new Quill(I, .54, 12, 23, 32, 37, 49, 6, 106, 7),
                                                 new Quill(G, .59, 26, 25, 60, 8, 62, 22, 120, 3),
                                                 new Quill(W, .59, 36, 16, 51, 25, 61, 16, 68, 14) };

            // Subpixel stamps composed directly into premultiplied BGRA. No paths,
            // brushes, extra windows or scratch framebuffers on the hot path.
            void Stamp(double x, double y, double radius, int dye, double heat)
            {
                if (heat < 1)
                    return;
                int x0 = Math.Max(0, (int)(x - radius + 1)), x1 = Math.Min(limit - 1, (int)(x + radius));
                int y0 = Math.Max(0, (int)(y - radius + 1)), y1 = Math.Min(depth - 1, (int)(y + radius));
                double k = 1 / (radius * radius);
                int[] ink = dyes[dye];
                for (int i = x0; i <= x1; i++)
                {
                    double a = 1 - (x - i) * (x - i) * k;
                    for (int j = y0, c = basePixel + i * step + y0 * jump; j <= y1; j++, c += jump)
                    {
                        double w = a - (y - j) * (y - j) * k;
                        if (w > 0)
                            px[c] = ScreenInk(px[c], ink[(int)(heat * w * w)]);
                    }
                }
            }

            void Scrollwork(Quill[] pattern, double origin, double dir, double dpi, double tm, double amount,
                            double peak, bool turn = false)
            {
                if (amount < .006)
                    return;
                double r = .64 + .61 * dpi;
                for (int j = 0; j < pattern.Length; j++)
                {
                    var q = pattern[j];
                    double bright = j < 3 ? amount : peak * amount;
                    if (bright < .008)
                        continue;
                    double sweep =
                        Frac(tm * (j % 2 == 0 ? .13 : .19) + j * .382) * (q.count * 1.5) - .25 * q.count;
                    double gain = bright * q.tint * (.81 + .13 * Math.Sin(1.8 * tm + j * 2.31));
                    double width = 1 / (13 * dpi);
                    for (int i = 0; i < q.count; i++)
                    {
                        double f = gain * q.taper[i];
                        double d = (i - sweep) * width, w = Math.Max(0, 1 - d * d);
                        double k = w * w;
                        double x = origin + dir * (turn ? q.y[i] : q.x[i]);
                        double y = (turn ? q.x[i] : q.y[i]) * dpi;
                        if (x < -4 * dpi || x > limit + 4 * dpi || y > depth + 4 * dpi)
                            continue;
                        if (j < 2 && (i & 1) == 0)
                            Stamp(x, y, 3.7 * dpi, D, 26 * f);
                        Stamp(x, y, r, q.colour, Math.Min(231, f * (92 + 89 * k) * dpi));
                        if (k > 0)
                            Stamp(x, y, r, W, Math.Min(230, f * k * 189 * dpi));
                    }
                    if (j == 0 || j == 2)
                    {
                        int i = (int)Math.Floor(sweep);
                        if (i >= 0 && i + 1 < q.count)
                        {
                            double b = sweep - i, x = q.x[i] + b * (q.x[i + 1] - q.x[i]),
                                   y = q.y[i] + b * (q.y[i + 1] - q.y[i]);
                            Glint(origin + dir * (turn ? y : x), dpi * (turn ? x : y), 3.2 * dpi,
                                  j == 0 ? G : I, gain * q.taper[i]);
                        }
                    }
                }
            }

            // A thin moon cut from two offset discs. Both horns fade into the sky.
            void Horn(double origin, double dpi, double tm, double brightness, double peak)
            {
                double cy = (12.3 + 1.2 * peak + .38 * Math.Sin(tm * 1.5)) * dpi;
                double radius = (6.15 + 2.5 * peak) * dpi;
                Stamp(origin, cy, 16 * dpi, D, 130 * brightness);
                Stamp(origin, cy, 12 * dpi, V, 75 * brightness);
                int a = (int)Math.Ceiling(radius + 2);
                int x0 = (int)Math.Round(origin), y0 = (int)Math.Round(cy);
                for (int i = -a; i <= a; i++)
                    for (int j = -a; j <= a; j++)
                    {
                        double x2 = x0 + i - origin, y2 = y0 + j - cy;
                        double dx = x2 - .23 * radius, dy = y2 + .34 * radius;
                        double outer = radius + .49 - Math.Sqrt(x2 * x2 + y2 * y2);
                        double inner = Math.Sqrt(dx * dx + dy * dy) - radius * .935 + .52;
                        double edge = Clamp(outer) * Clamp(inner);
                        if (edge < .001)
                            continue;
                        int x = x0 + i, y = y0 + j;
                        if (x < 0 || x >= limit || y < 0 || y >= depth)
                            continue;
                        int c = basePixel + x * step + y * jump;
                        double gild = Clamp((outer - .38) / dpi);
                        px[c] = ScreenInk(px[c], dyes[G][(int)(edge * brightness * 219)]);
                        px[c] = ScreenInk(px[c], dyes[W][(int)(edge * brightness * 232 * (1 - gild))]);
                    }
                double star = .66 + .24 * Math.Sin(2.7 * tm);
                Glint(origin + .42 * radius, cy - .4 * radius, 3.35 * dpi, I, brightness * star);
                Glint(origin - .58 * radius, cy + .78 * radius, 4.1 * dpi, G, brightness * (1 - star * .56));
                if (peak <= .003)
                    return;
                for (int i = 0; i < 5; i++)
                {
                    double f = peak * brightness * (.64 + .26 * Math.Cos(2 * tm - i * .9));
                    Glint(origin, (25.5 + 2.55 * i) * dpi, (i == 3 ? 3.6 : 1.18) * dpi, i == 3 ? G : W, f);
                }
            }

            void CornerThreads(int edge, double dpi, double clock, double amount, double peak)
            {
                bool across = (edge & 1) == 0;
                for (int end = 0; end < 2; end++)
                {
                    // Horizontal strips own the corner. The side picks up the
                    // clock of the adjacent corner, even after a slow frame.
                    int source = across ? edge : (edge + (end == 0 ? 3 : 1)) % 4;
                    double tm = clock + (source - edge) * 1.62 + (across ? end : 1 - end) * .93;
                    double dir = end == 0 ? dpi : -dpi;
                    double start = end == 0 ? 0 : limit - 1;
                    if (!across)
                        start -= Math.Sign(dir) * Math.Min(depth, Math.Ceiling(62 * (float)dpi));
                    Scrollwork(tendrils, start, dir, dpi, tm, amount, peak, across);
                }
            }

            void Lace(double dpi, double clock, double show, double level, double power, double summit,
                      double lift, double peak, double beat)
            {
                double center = .5 * (limit - 1), fit = Ease((center / dpi - 106) / 120);
                double open = Ease((level - .37) / .5) * show;
                for (int side = 0; side < 2; side++)
                {
                    double origin = side == 0 ? 0 : limit - 1, dir = side == 0 ? dpi : -dpi,
                           tm = clock + side * .93;
                    double r = 9 + 5 * power + 3.5 * lift;
                    double lumen = show * (.85 + .10 * Math.Sin(tm * 1.6) + .05 * beat);
                    Stamp(origin + dir * r, dpi * r, (8 + 6 * lift) * dpi, D, 100 * lumen);
                    Scrollwork(plume, origin, dir, dpi, tm, open, peak);
                    Glint(origin + dir * r, dpi * r, dpi * (4.5 + .63 * beat + 1.3 * power), G, lumen);
                    if (open > .01)
                    {
                        Glint(origin + dir * (r + 5), dpi * (r - 5), dpi * 2.2, I, .75 * open);
                        Glint(origin + dir * 27.8, dpi * 33.7, dpi * 2.6, G, .7 * open * peak);
                        for (int j = 0; j < 9; j++)
                        {
                            double f = j / 9.0, tint = (.6 + .36 * Math.Cos(tm * 2 - j * .87)) * peak * open;
                            Glint(origin + dir * (28 + 45 * f),
                                  dpi * (33 - 16 * f + 2.5 * Math.Sin(Math.PI * f)),
                                  (j == 4 ? 2.55 : 1.12) * dpi, j % 2 == 0 ? G : W, tint);
                        }
                    }
                    Scrollwork(crescent, center, dir, dpi, tm, fit * show * summit, peak);
                }
                double moon = fit * show * summit;
                if (moon > .01)
                    Horn(center, dpi, clock, moon, peak);
            }
        }
    }
}
