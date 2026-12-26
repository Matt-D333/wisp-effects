// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Runtime.CompilerServices;

namespace WispDesktop
{
    // The same narrow premultiplied surface backs practice, snapshots and the
    // parallel desktop path. X runs clockwise, Y points towards the workspace.
    internal sealed class EdgeCanvas
    {
        internal const int MaxParts = 5;
        internal int[] Pixels;
        internal int Along, Inward, Origin, Width, Height, Side;
        int last = int.MaxValue;
        internal int First { get; private set; }
        internal int Last
        {
            get { return Math.Min(last, Width - 1); }
        }
        internal double Scale, Length, Depth, Rim, Phase, Energy, Beat, Release, Show;
        internal bool Quiet, OnDesktop;

        internal void Bind(int[] pixels, int dx, int dy, int origin, int w, int h, int side, double scale,
                           double phase, double q, double beat, bool quiet, double u)
        {
            Pixels = pixels;
            Along = dx;
            Inward = dy;
            Origin = origin;
            Width = w;
            // A release buffer is wider than the standing rim. Open its
            // usable depth continuously, starting at exactly the visible rim.
            int rim = Math.Min(h, (int)Math.Ceiling(62 * (float)scale));
            Height = rim + (int)Math.Round((h - rim) * Smooth(u / .19));
            Side = side;
            Scale = scale;
            Length = w / scale;
            Depth = Height / scale;
            // The side strips begin this far from the corner even as a
            // release grows deeper. Use it to meet the adjoining strip.
            Rim = rim / scale;
            Phase = phase;
            Energy = q;
            Beat = beat;
            Quiet = quiet;
            Release = u;
            Show = Smooth(q / .085) * (quiet ? .54 : 1);
            if ((Side & 1) != 0)
                Show *= Smooth((q - .17) / .32);
        }

        // Limit the petal, dot and line brushes to an inclusive span. Coordinates
        // stay in the full canvas so that strokes crossing a seam keep their shape.
        internal EdgeCanvas Clip(int from, int to)
        {
            if (from == 0 && to == Width)
                return this;
            var span = (EdgeCanvas)MemberwiseClone();
            span.First = Math.Max(First, from);
            span.last = Math.Min(Last, to - 1);
            return span;
        }

        // Workers only paint disjoint columns. Passes that span columns run after the join.
        internal void Columns(int from, int to, Action<int, int> run)
        {
            int parts = PartCount(Width, OnDesktop && !Quiet, Energy, Release);
            if (parts == 1)
                run(from, to);
            else
                Divide(from, to - from, parts, run);
        }

        internal static void Divide(int start, int count, int parts, Action<int, int> run)
        {
            System.Threading.Tasks.Parallel.For(0, parts, i =>
                run(start + i * count / parts, start + (i + 1) * count / parts));
        }

        internal static int PartCount(int width, bool active, double strength, double release)
        {
            // A long strip starts paying for parallel work when a cast
            // grows beyond the resting band, even before two-thirds charge.
            if (!active || width < 1600 || release <= 0 || Environment.ProcessorCount < 8)
                return 1;
            bool wide = width >= 2880;
            if (strength <= (wide ? .35 : .65) || release >= (wide ? .82 : .66))
                return 1;
            if (width > 3200 && Environment.ProcessorCount >= 16)
                return MaxParts;
            return width > 2880 && Environment.ProcessorCount >= 12 ? 3 : 2;
        }

        internal void Paint(VectorDesign design)
        {
            if (Show < .001 || Release >= 1)
                return;
            design.DrawCharge(this);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static double Unit(double x)
        {
            return x < 0 ? 0 : x > 1 ? 1 : x;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static double Smooth(double value)
        {
            double v = Unit(value);
            return v * v * (3 - 2 * v);
        }

        internal static double Seed(int id)
        {
            unchecked
            {
                uint h = (uint)id * 0x9E3779B1u + 0x62827B41u;
                h ^= h >> 16;
                h *= 0x7FEB352Du;
                h ^= h >> 15;
                h *= 0x846CA68Bu;
                h ^= h >> 16;
                return (h & 65535) / 65536.0;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static int Tint(int rgb, int alpha)
        {
            int a = alpha > 255 ? 255 : alpha;
            uint v = (uint)rgb;
            return (a << 24) | (int)((((v & 0x00ff00ff) * (uint)(a + 1)) >> 8) & 0x00ff00ff) |
                   (int)((((v & 0xff00) * (uint)(a + 1)) >> 8) & 0xff00);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void Blend(int index, int rgb, int alpha)
        {
            if (alpha <= 0)
                return;
            int a = alpha >= 255 ? 255 : alpha;
            uint under = (uint)Pixels[index], inv = (uint)(256 - a);
            const uint rb = 0x00ff00ff;
            Pixels[index] = Tint(rgb, a) + (int)((((under & rb) * inv) >> 8 & rb) |
                                                 ((((under >> 8) & rb) * inv) & 0xff00ff00));
        }

        // Draw a soft core or a diffuse optical halo with subpixel placement.
        internal void Dot(double x, double y, double radius, int rgb, double alpha)
        {
            if (alpha < .004 || radius <= 0)
                return;
            double cx = x * Scale - .5, cy = y * Scale - .5, r = Math.Max(.88, radius * Scale + .45);
            double k = 1 / (r * r);
            int l = Math.Max(First, (int)(cx - r)), right = Math.Min(Last, (int)(cx + r));
            if (right < l)
                return;
            int top = Math.Max(0, (int)(cy - r)), bottom = Math.Min(Height - 1, (int)(cy + r));
            for (int j = top; j <= bottom; j++)
            {
                double v = 1 - (j - cy) * (j - cy) * k;
                int p = Origin + l * Along + j * Inward;
                for (int i = l; i <= right; i++, p += Along)
                {
                    double d = v - (i - cx) * (i - cx) * k;
                    if (d > 0)
                        Blend(p, rgb, (int)(255 * alpha * d * d));
                }
            }
        }

        // Distance to a finite line segment. One-pixel antialiasing, including
        // the end caps, avoids stair steps when a breeze passes a branch.
        internal void Line(double x, double y, double x1, double y1, double width, int rgb, double alpha)
        {
            if (alpha < .004 || width <= 0)
                return;
            x = x * Scale - .5;
            y = y * Scale - .5;
            x1 = x1 * Scale - .5;
            y1 = y1 * Scale - .5;
            double vx = x1 - x, vy = y1 - y, inv = 1 / Math.Max(.0001, vx * vx + vy * vy);
            double r = width * Scale * .5 + .56, rr = r * r;
            int l = Math.Max(First, (int)(Math.Min(x, x1) - r)),
                right = Math.Min(Last, (int)(Math.Max(x, x1) + r));
            if (right < l)
                return;
            int top = Math.Max(0, (int)(Math.Min(y, y1) - r)),
                bot = Math.Min(Height - 1, (int)(Math.Max(y, y1) + r));
            int a = (int)(255 * alpha * Math.Min(1, width * Scale * 1.2));
            for (int j = top; j <= bot; j++)
            {
                int p = Origin + l * Along + j * Inward;
                for (int i = l; i <= right; i++, p += Along)
                {
                    double u = Unit(((i - x) * vx + (j - y) * vy) * inv);
                    double dx = i - x - u * vx, dy = j - y - u * vy, dd = dx * dx + dy * dy;
                    if (dd < rr)
                        Blend(p, rgb, (int)(a * Unit(r - Math.Sqrt(dd))));
                }
            }
        }

        internal void Block(double x, double y, double width, double height, int rgb, double alpha)
        {
            if (alpha < .004)
                return;
            int x0 = (int)Math.Floor(x * Scale + .5), y0 = (int)Math.Floor(y * Scale + .5);
            int x1 = Math.Min(Last + 1, x0 + Math.Max(1, (int)Math.Round(width * Scale)));
            int y1 = Math.Min(Height, y0 + Math.Max(1, (int)Math.Round(height * Scale)));
            int a = (int)(alpha * 255);
            for (int j = Math.Max(y0, 0); j < y1; j++)
            {
                int p = Origin + Math.Max(x0, First) * Along + j * Inward;
                for (int i = Math.Max(x0, First); i < x1; i++, p += Along)
                    Blend(p, rgb, a);
            }
        }
    }
}
