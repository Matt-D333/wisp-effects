// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Runtime.CompilerServices;

namespace WispDesktop
{
    // The workshop. Every piece of Christmas is cut from the materials in
    // here, so a click, a letter and the whole garland share one hand.
    // Artwork is baked once from first principles and never changes afterwards,
    // which keeps it safe to read from the edge workers.
    internal static partial class Yule
    {
        internal const double Tau = 2 * Math.PI;

        // Evergreen, berry, candle, snow and night. Everything else is a mix.
        internal const int Snow = 0xFBFDFF, SnowShade = 0xA9C2DA, IceEdge = 0x3A74B4, Night = 0x14233F;
        internal const int Candle = 0xFFC978, Amber = 0xF59A36, Dawn = 0xFFECC8, Glow = 0xFFE9BE, Brass = 0xC98F35;
        internal const int Berry = 0xC81D34, BerryDeep = 0x5E0A1B, BerryLight = 0xFF7A78;
        internal const int Fir = 0x1C6A45, FirDeep = 0x0A2F24, FirLight = 0x7CC48A;

        internal static double Smooth(double x) { return EdgeCanvas.Smooth(x); }
        internal static double Unit(double x) { return EdgeCanvas.Unit(x); }
        internal static double Seed(int n) { return EdgeCanvas.Seed(n); }

        internal static int Mix(int a, int b, double t)
        {
            int f = (int)(256 * EdgeCanvas.Unit(t)), r = 256 - f;
            return ((((a & 0xFF00FF) * r + (b & 0xFF00FF) * f) >> 8) & 0xFF00FF) |
                   ((((a & 0xFF00) * r + (b & 0xFF00) * f) >> 8) & 0xFF00);
        }

        // Straight colour with coverage, used only while baking.
        internal struct Tone
        {
            internal double R, G, B, A;

            internal Tone(double r, double g, double b, double a = 1)
            {
                R = r;
                G = g;
                B = b;
                A = a;
            }

            internal static Tone Of(int rgb, double a = 1)
            {
                return new Tone((rgb >> 16 & 255) / 255.0, (rgb >> 8 & 255) / 255.0, (rgb & 255) / 255.0, a);
            }

            internal Tone Lit(double k) { return new Tone(R * k, G * k, B * k, A); }
            internal Tone Plus(Tone t, double k) { return new Tone(R + t.R * k, G + t.G * k, B + t.B * k, A); }

            internal Tone To(Tone t, double k)
            {
                k = EdgeCanvas.Unit(k);
                return new Tone(R + (t.R - R) * k, G + (t.G - G) * k, B + (t.B - B) * k, A + (t.A - A) * k);
            }

            internal Tone Fade(double a) { return new Tone(R, G, B, A * a); }

            // Lay another tone on top of this one.
            internal Tone Under(Tone t)
            {
                double a = t.A + A * (1 - t.A);
                if (a <= 0)
                    return new Tone();
                double k = t.A / a;
                return new Tone(R + (t.R - R) * k, G + (t.G - G) * k, B + (t.B - B) * k, a);
            }
        }

        // A square of premultiplied light with its own half-size steps. Extent
        // is the half width of the square, measured in radii of the object.
        internal sealed class Sprite
        {
            readonly Piece<int[][]> art;
            internal readonly int Size;
            internal readonly double Extent;

            // Null when it could not be painted. Leave it out of the picture.
            internal int[][] Level { get { return art.Ask(); } }

            // Left, right, top and bottom of the paint at the largest size. Ready before Level is.
            internal int[] Bounds { get; private set; }

            internal Sprite(int size, double extent, Func<int[]> paint)
            {
                Size = size;
                Extent = extent;
                art = new Piece<int[][]>(() => {
                    var pixels = paint();
                    Bounds = Fit(pixels, size);
                    return Steps(pixels, size);
                });
            }

            static int[] Fit(int[] pixels, int size)
            {
                int left = size, right = -1, top = size, bottom = -1;
                for (int p = 0; p < pixels.Length; p++)
                    if (pixels[p] != 0)
                    {
                        int x = p % size, y = p / size;
                        left = Math.Min(left, x);
                        right = Math.Max(right, x);
                        top = Math.Min(top, y);
                        bottom = y;
                    }
                return new[] { left, right, top, bottom };
            }

            static int[][] Steps(int[] pixels, int size)
            {
                int count = 1;
                while (size >> count >= 6)
                    count++;
                var level = new int[count][];
                level[0] = pixels;
                for (int k = 1; k < count; k++)
                    level[k] = Halve(level[k - 1], size >> (k - 1));
                return level;
            }

            internal static int[] Halve(int[] a, int n)
            {
                int h = n / 2;
                var b = new int[h * h];
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < h; x++)
                    {
                        int p = 2 * y * n + 2 * x;
                        uint c0 = (uint)a[p], c1 = (uint)a[p + 1], c2 = (uint)a[p + n], c3 = (uint)a[p + n + 1];
                        uint rb = (c0 & 0xff00ff) + (c1 & 0xff00ff) + (c2 & 0xff00ff) + (c3 & 0xff00ff);
                        uint ag = (c0 >> 8 & 0xff00ff) + (c1 >> 8 & 0xff00ff) + (c2 >> 8 & 0xff00ff) +
                                  (c3 >> 8 & 0xff00ff);
                        b[y * h + x] = (int)((rb >> 2 & 0xff00ff) | ((ag << 6) & 0xff00ff00));
                    }
                return b;
            }
        }

        // Four samples per pixel at the largest size. Smaller sizes average it down.
        // Rows are shared out, so a shade must not ask for its own sprite. It would
        // wait for ever.
        internal static Sprite Bake(int size, double extent, Func<double, double, Tone> shade)
        {
            return new Sprite(size, extent, () => Shaded(size, extent, shade));
        }

        static int[] Shaded(int size, double extent, Func<double, double, Tone> shade)
        {
            var data = new int[size * size];
            double unit = 2 * extent / size;
            Shared(size, j => {
                for (int i = 0; i < size; i++)
                {
                    double r = 0, g = 0, b = 0, a = 0;
                    for (int k = 0; k < 4; k++)
                    {
                        var t = shade((i + .25 + .5 * (k & 1)) * unit - extent,
                                      (j + .25 + .5 * (k >> 1)) * unit - extent);
                        double w = EdgeCanvas.Unit(t.A);
                        r += EdgeCanvas.Unit(t.R) * w;
                        g += EdgeCanvas.Unit(t.G) * w;
                        b += EdgeCanvas.Unit(t.B) * w;
                        a += w;
                    }
                    if (a <= 0)
                        continue;
                    int alpha = (int)(a * 63.75 + .5);
                    data[j * size + i] = alpha << 24 | Math.Min(alpha, (int)(r * 63.75 + .5)) << 16 |
                        Math.Min(alpha, (int)(g * 63.75 + .5)) << 8 | Math.Min(alpha, (int)(b * 63.75 + .5));
                }
            });
            return data;
        }

        // Paint with the shared line brushes first, then keep the result. The
        // second argument is the middle of the canvas on both axes.
        internal static Sprite Cast(int size, double extent, Action<EdgeCanvas, double> draw)
        {
            return new Sprite(size, extent, () => Drawn(size * 2, extent, draw));
        }

        static int[] Drawn(int n, double extent, Action<EdgeCanvas, double> draw)
        {
            var canvas = new EdgeCanvas {
                Along = 1, Inward = n, Width = n, Height = n, Scale = n / (2 * extent), Pixels = new int[n * n]
            };
            Bare(() => { draw(canvas, extent); return 0; });
            return Sprite.Halve(canvas.Pixels, n);
        }

        // The four channels of a pixel, sixteen bits apart. One multiplication then
        // weighs all of them.
        const ulong Lanes = 0x00ff00ff00ff00ff;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static ulong Spread(uint pixel) { return (pixel | (ulong)pixel << 24) & Lanes; }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static uint Gather(ulong lanes) { return (uint)(lanes | lanes >> 24); }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void Over(int[] pixels, int index, uint src, int strength)
        {
            const uint rb = 0x00ff00ff;
            if (strength < 256)
                src = ((src & rb) * (uint)strength >> 8 & rb) | ((src >> 8 & rb) * (uint)strength & 0xff00ff00);
            uint a = src >> 24;
            if (a == 0)
                return;
            if (a == 255)
            {
                pixels[index] = (int)src;
                return;
            }
            uint under = (uint)pixels[index];
            if (under == 0)
            {
                pixels[index] = (int)src;
                return;
            }
            uint inv = 256 - a - (a >> 7);
            pixels[index] = (int)(src + (((under & rb) * inv >> 8 & rb) | ((under >> 8 & rb) * inv & 0xff00ff00)));
        }

        // Turn, scale and place a baked piece at any subpixel position. Integer
        // steps from the centre give the same pixels however an edge is split.
        internal static void Stamp(EdgeCanvas c, Sprite s, double x, double y, double radius, double angle,
                                   double alpha)
        {
            Stamp(c, s, x, y, radius, radius, angle, alpha);
        }

        // The part of a row, in steps from its start, where a sprite coordinate is in range.
        static void Narrow(int at, double over, int low, int high, ref double from, ref double to)
        {
            if (over == 0)
            {
                if (at < low || at > high)
                    to = -1;
                return;
            }
            double a = (low - at) * over, b = (high - at) * over;
            from = Math.Max(from, Math.Min(a, b));
            to = Math.Min(to, Math.Max(a, b));
        }

        // Lean undoes the slope of the release, which would shear a round thing.
        internal static void Stamp(EdgeCanvas c, Sprite s, double x, double y, double rx, double ry, double angle,
                                   double alpha, double lean = 0)
        {
            int strength = (int)(256 * Math.Min(1, alpha) + .5);
            if (strength < 2 || Math.Abs(rx) < .05 || Math.Abs(ry) < .05)
                return;
            double co = Math.Cos(angle), si = Math.Sin(angle);
            double hx = Math.Abs(rx) * s.Extent * c.Scale, hy = Math.Abs(ry) * s.Extent * c.Scale;
            if (!Worn.Plain)
                s = Worn.Of(s);
            var steps = s.Level;
            if (steps == null)
                return;
            int level = 0;
            double ratio = s.Size / (2 * Math.Max(hx, hy));
            while (ratio > 1.42 && level + 1 < steps.Length)
            {
                ratio *= .5;
                level++;
            }
            int n = s.Size >> level;
            int[] data = steps[level];
            double cx = x * c.Scale - .5, cy = y * c.Scale - .5;
            double ex = Math.Abs(co) * hx + Math.Abs(si) * hy;
            double ey = Math.Abs(si) * hx + Math.Abs(co) * hy + Math.Abs(lean) * ex;
            int left = Math.Max(c.First, (int)Math.Ceiling(cx - ex)), right = Math.Min(c.Last, (int)(cx + ex));
            int top = Math.Max(0, (int)Math.Ceiling(cy - ey)), bottom = Math.Min(c.Height - 1, (int)(cy + ey));
            if (left > right || top > bottom)
                return;
            double ux = n * .5 / (hx * Math.Sign(rx)), uy = n * .5 / (hy * Math.Sign(ry));
            int bx = (int)(si * ux * 65536), by = (int)(co * uy * 65536);
            int ax = (int)((co + lean * si) * ux * 65536), ay = (int)((lean * co - si) * uy * 65536);
            int ox = (int)Math.Floor(cx), oy = (int)Math.Floor(cy);
            double fx = ox - cx, fy = oy - cy;
            int u0 = (int)((n * .5 - .5) * 65536 + fx * ax + fy * bx);
            int v0 = (int)((n * .5 - .5) * 65536 + fx * ay + fy * by);
            int limit = (n - 1) << 16;
            // Most of a turned sprite is empty, so each row goes straight to where paint can be.
            var paint = s.Bounds;
            double overU = ax == 0 ? 0 : 1.0 / ax, overV = ay == 0 ? 0 : 1.0 / ay;
            int u1 = ((paint[0] >> level) - 1) << 16, u2 = ((paint[1] >> level) + 1) << 16, v1 = ((paint[2] >> level) - 1) << 16, v2 = ((paint[3] >> level) + 1) << 16;
            for (int j = top; j <= bottom; j++)
            {
                int u = u0 + (left - ox) * ax + (j - oy) * bx, v = v0 + (left - ox) * ay + (j - oy) * by;
                double from = 0, to = right - left;
                Narrow(u, overU, u1, u2, ref from, ref to);
                Narrow(v, overV, v1, v2, ref from, ref to);
                if (from > to)
                    continue;
                int skip = Math.Max(0, (int)from - 1), stop = Math.Min(right, left + (int)to + 1);
                u += skip * ax;
                v += skip * ay;
                int p = c.Origin + (left + skip) * c.Along + j * c.Inward;
                for (int i = left + skip; i <= stop; i++, p += c.Along, u += ax, v += ay)
                {
                    if ((uint)u >= (uint)limit || (uint)v >= (uint)limit)
                        continue;
                    int q = (v >> 16) * n + (u >> 16);
                    uint a = (uint)data[q], b = (uint)data[q + 1], d = (uint)data[q + n], e = (uint)data[q + n + 1];
                    if ((a | b | d | e) == 0)
                        continue;
                    uint f = (uint)(u >> 8 & 255), g = (uint)(v >> 8 & 255), h = 256 - f, k = 256 - g;
                    ulong m = (Spread(a) * h + Spread(b) * f) >> 8 & Lanes, w = (Spread(d) * h + Spread(e) * f) >> 8 & Lanes;
                    Over(c.Pixels, p, Gather((m * k + w * g) >> 8 & Lanes), strength);
                }
            }
        }

        // A wide, faint pool of light. The falloff is long so that it never
        // reads as a disc on paper.
        internal static void Halo(EdgeCanvas c, double x, double y, double radius, int rgb, double alpha)
        {
            if (alpha < .01)
                return;
            // Below this size two dots are quicker than a table.
            if (radius * c.Scale > 9)
            {
                Pools.Halo(c, x, y, radius, rgb, alpha * .42, alpha * .58);
                return;
            }
            c.Dot(x, y, radius, rgb, alpha * .42);
            c.Dot(x, y, radius * .52, rgb, alpha * .58);
        }

        // A sparkle with tapering arms. Glints sit on something. They are never
        // the subject.
        internal static void Glint(EdgeCanvas c, double x, double y, double size, double turn, int tint, double alpha)
        {
            if (alpha < .01 || size < .2)
                return;
            double dx = Math.Cos(turn), dy = Math.Sin(turn);
            c.Dot(x, y, size * .62, tint, alpha * .62);
            for (int k = 0; k < 2; k++)
            {
                double reach = size * (k == 0 ? 1 : .62), px = k == 0 ? dx : -dy, py = k == 0 ? dy : dx;
                c.Line(x - px * reach, y - py * reach, x + px * reach, y + py * reach, .34, tint, alpha * .7);
                c.Line(x - px * reach * .55, y - py * reach * .55, x + px * reach * .55, y + py * reach * .55, .62,
                       Dyed(Glow), alpha * .9);
            }
            c.Dot(x, y, Math.Max(.45, size * .17), 0xFFFFFF, alpha);
        }

        // Screen up for a strip whose X runs clockwise along the display.
        internal static double Upright(int side) { return -side * Math.PI / 2; }

        internal static double Noise(double x, int salt)
        {
            int k = (int)Math.Floor(x);
            double f = x - k;
            f = f * f * (3 - 2 * f);
            return Seed(k * 31 + salt) * (1 - f) + Seed((k + 1) * 31 + salt) * f;
        }

        internal static double Noise(double x, double y, int salt)
        {
            int j = (int)Math.Floor(y);
            double f = y - j;
            f = f * f * (3 - 2 * f);
            return Noise(x, salt + j * 7919) * (1 - f) + Noise(x, salt + (j + 1) * 7919) * f;
        }
    }
}
