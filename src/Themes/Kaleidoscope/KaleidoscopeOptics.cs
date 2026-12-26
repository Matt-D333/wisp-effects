// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;

namespace WispDesktop
{
    internal static partial class Kaleidoscope
    {
        // Sample the same thin film as the perimeter along a curved strip.
        // Both the width and the colour phase are continuous across joins.
        struct Cut
        {
            internal readonly double X, Y, Width, Tone, Light;
            internal Cut(double x, double y, double width, double tone, double light = 1)
            {
                X = x;
                Y = y;
                Width = width;
                Tone = tone;
                Light = light;
            }
        }

        struct Vertex
        {
            internal readonly double X, Y, Tone, V, Light;
            internal Vertex(double x, double y, double h, double v, double a)
            {
                X = x;
                Y = y;
                Tone = h;
                V = v;
                Light = a;
            }
        }

        // The shared edge belongs to exactly one triangle. This avoids a dark
        // notch or a double dose of light where two translucent faces meet.
        static bool Beyond(double k, double dx, double dy)
        {
            return k < 0 || (k == 0 && (dy < 0 || (dy == 0 && dx > 0)));
        }

        static void Facet(EdgeCanvas c, Vertex p, Vertex q, Vertex r)
        {
            double x1 = q.X - p.X, x2 = r.X - p.X, y1 = q.Y - p.Y, y2 = r.Y - p.Y;
            double area = x1 * y2 - x2 * y1;
            if (Math.Abs(area) < .0001)
                return;
            int left = Math.Max(0, (int)Math.Min(p.X, Math.Min(q.X, r.X)));
            int right = Math.Min(c.Width - 1, (int)Math.Max(p.X, Math.Max(q.X, r.X)));
            int top = Math.Max(0, (int)Math.Min(p.Y, Math.Min(q.Y, r.Y)));
            int bottom = Math.Min(c.Height - 1, (int)Math.Max(p.Y, Math.Max(q.Y, r.Y)));
            double inv = 1 / area;
            double du = y2 * inv, dv = -y1 * inv;
            int[] film = Film.Diffraction;
            for (int j = top; j <= bottom; j++)
            {
                int ij = j * c.Width + left;
                double u = ((left - p.X) * y2 - (j - p.Y) * x2) * inv;
                double v = ((j - p.Y) * x1 - (left - p.X) * y1) * inv;
                for (int i = left; i <= right; i++, ij++, u += du, v += dv)
                {
                    double w = 1 - u - v;
                    if (Beyond(u, x2, y2) || Beyond(v, -x1, -y1) || Beyond(w, x1 - x2, y1 - y2))
                        continue;
                    double hue = p.Tone * w + q.Tone * u + r.Tone * v;
                    double across = p.V * w + q.V * u + r.V * v;
                    double light = p.Light * w + q.Light * u + r.Light * v;
                    int band = Math.Min(127, (int)(63.5 + 63.5 * across));
                    int tint = film[((int)(128 * hue + 32768) & 127) * 128 + band];
                    double edge = EdgeCanvas.Unit(1.11 - Math.Abs(Math.Abs(across) - .87) * 6);
                    double v0 = hue * 3 + across * .55;
                    double glare = 1 - Math.Abs(v0 - Math.Floor(v0) - .5) * 2;
                    double filament = EdgeCanvas.Unit(1.09 - Math.Abs(across - .41 + glare * .43) * 8);
                    double shine = glare * glare * (1 - across * across);
                    int color = Mix(tint & 0xFFFFFF, Hue(hue + .85 + across * .21), shine * .76);
                    color = Mix(color, White, edge * edge * .69 + filament * filament * .73);
                    c.Blend(ij, color, (int)(light * (((uint)tint >> 24) + 67 * edge + 74 * filament)));
                }
            }
        }

        [ThreadStatic] static Cut[] path;

        static void Strip(EdgeCanvas c, int start, int end, int period = 0)
        {
            Vertex l = new Vertex(), r = l;
            double s = c.Scale;
            for (int j = start; j <= end; j++)
            {
                Cut p = path[j];
                Cut prev = path[j == 0 ? Math.Max(period - 1, 0) : j - 1];
                Cut next = path[j == period ? 1 : j == end && period == 0 ? j : j + 1];
                double dx = next.X - prev.X, dy = next.Y - prev.Y;
                double norm = Math.Sqrt(dx * dx + dy * dy);
                double scale = (s * Math.Abs(p.Width) + s * .71) / Math.Max(.0001, norm);
                double cx = c.Width * .5 + p.X * s - .5, cy = c.Height * .5 + p.Y * s - .5;
                double k = p.Width < 0 ? -1 : 1;
                var a = new Vertex(cx - dy * scale, cy + dx * scale, p.Tone, k, p.Light);
                var b = new Vertex(cx + dy * scale, cy - dx * scale, p.Tone, -k, p.Light);
                if (j > start)
                {
                    Facet(c, l, r, a);
                    Facet(c, r, b, a);
                }
                l = a;
                r = b;
            }
        }

        static EdgeCanvas Prepare(int x, int y, int steps = 128, int resolution = 2)
        {
            if (path == null || path.Length <= steps)
                path = new Cut[Math.Max(129, steps + 1)];
            return Marks.Plate(x, y, resolution);
        }

        static void Project(Marks m, GestureKind kind, double u, double a, float scale)
        {
            int x = 63, y = 63;
            if (kind >= GestureKind.Click1)
                x = y = 31;
            else if (kind == GestureKind.CrossDisplays)
                y = 52;
            else if (kind == GestureKind.Scroll)
            {
                x = 31;
                y = 100;
            }
            if (kind == GestureKind.Click2 || kind == GestureKind.Click5)
                return;
            int resolution = Math.Max(2, Math.Min(4, (int)Math.Ceiling(scale)));
            EdgeCanvas c = Prepare(x, y, resolution: resolution);
            if (kind == GestureKind.Undo)
                Tunnel(c, u, a);
            else if (kind == GestureKind.Save)
                Trefoil(c, u, a);
            else if (kind == GestureKind.CrossDisplays)
                Through(c, u, a);
            else if (kind == GestureKind.Scroll)
                Coil(c, u, a);
            else
            {
                int variant = (int)kind - (int)GestureKind.Click1;
                Fold(c, variant, u, a);
            }
            m.Project(c, scale);
        }

        static void Fold(EdgeCanvas c, int variant, double u, double a)
        {
            double t = EdgeCanvas.Smooth(u / .52);
            double radius = 3 + 17 * (1 - Math.Pow(1 - u, 3));
            double turn = variant * .73 + (variant == 2 ? 1 : -1) * 2.38 * u;
            double h = variant * .15 + .28 * u;
            double light = a * (1 - EdgeCanvas.Smooth((u - .28) / .43));
            if (variant == 0 || variant == 3)
            {
                Lens(c, 31, 31, radius * .9, turn, h, .86 * t, light);
                return;
            }

            // The loop and the five-fold caustic use the same film. Rolling
            // its luminous edge through zero turns the coloured film over.
            const int steps = 96;
            bool loop = variant == 5;
            double co = Math.Cos(turn) * radius, si = Math.Sin(turn) * radius;
            for (int j = 0; j <= steps; j++)
            {
                double v = j / (double)steps, angle = Tau * v;
                double fold = loop ? 2 * angle : 5 * angle;
                double wave = Math.Cos(fold + u * 3.1);
                double w = (.67 + 1.92 * t) * Math.Sin(fold + turn);
                double x, y;
                if (loop)
                {
                    x = Math.Cos(angle) * (.78 + .26 * wave);
                    y = .63 * Math.Sin(2 * angle + .32 * Math.Cos(5 * u));
                }
                else
                {
                    x = .74 * Math.Cos(angle) + .235 * Math.Cos(4 * angle + turn);
                    y = .74 * Math.Sin(angle) - .235 * Math.Sin(4 * angle + turn);
                }
                double hue = h + 2 * v + .13 * wave;
                path[j] = new Cut(x * co - y * si, x * si + y * co, w, hue, light);
            }
            Strip(c, 0, steps, steps);
        }

        static void Trefoil(EdgeCanvas c, double u, double a)
        {
            double lockIn = EdgeCanvas.Smooth(u / .52);
            double r = 23 + 14 * lockIn + 2.5 * Math.Sin(Tau * lockIn);
            double turn = .6 + .88 * (1 - lockIn) + .28 * u;
            double co = Math.Cos(turn), si = Math.Sin(turn);
            const int steps = 108;
            for (int j = 0; j <= steps; j++)
            {
                double v = j / (double)steps;
                double p = v * Tau;
                double z = Math.Sin(3 * p);
                double spread = 1 + .69 * (1 - lockIn);
                double xx = r / 3 * (Math.Sin(p) * spread + 2 * Math.Sin(2 * p));
                double yy = r / 3 * (Math.Cos(p) * spread - 2 * Math.Cos(2 * p));
                double h = v * 2 + .52 * u + .12 * Math.Sin(7 * p + 5 * u);
                double w = 3.97 + 1.53 * Math.Sin(p * 6 - 8 * u) - 1.14 * z;
                path[j] = new Cut(xx * co - yy * si, xx * si + yy * co, w, h, a * (.89 - .21 * z));
            }
            // Split at the six depth reversals to keep the over-under weave.
            for (int pass = 0; pass < 2; pass++)
                for (int k = 0; k < 3; k++)
                {
                    int j = k * steps / 3 + pass * steps / 6;
                    Strip(c, j, j + steps / 6, steps);
                }
        }

        static void Tunnel(EdgeCanvas c, double u, double a)
        {
            double twist = 2.8 * u + .41 * EdgeCanvas.Smooth((u - .4) / .51);
            double radius = 42 * (1 - .72 * EdgeCanvas.Smooth((u - .44) / .58));
            const int steps = 128;
            for (int j = 0; j <= steps; j++)
            {
                double v = j / (double)steps;
                double angle = 3.25 * Tau * v;
                double dx = Math.Cos(angle), dy = Math.Sin(angle);
                double dist = 1 / (.17 + .83 * Math.Max(Math.Abs(dx), Math.Abs(dy)));
                double r = radius * (.085 + v * .915) * dist;
                double theta = angle - twist - 1.72 * v + .31 * Math.Cos(v * 7.1 - twist);
                double w = (1 + v * 3.43) * (.89 + .38 * Math.Cos(3 * theta + twist));
                double h = v * 2.77 + .35 * u + .072 * Math.Cos(theta * 3 + u * 5);
                double light = .31 + .76 * EdgeCanvas.Smooth(1 - Math.Abs(v - (1 - u)) * 1.24);
                path[j] = new Cut(r * Math.Cos(theta), r * Math.Sin(theta), w, h,
                                  light * a * EdgeCanvas.Smooth((1 - v) * 8));
            }
            Strip(c, 0, steps);
        }

        static void Through(EdgeCanvas c, double u, double a)
        {
            double open = Math.Sin(u * Math.PI);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i <= 80; ++i)
                {
                    double p = i * Tau / 80;
                    double turn = 3 * p - 5 * u + side * .81;
                    double w = Math.Sin(p * 2 + u * 4.31);
                    double bow = Math.Sin(p) * (6.3 + 11 * open + 4.42 * Math.Sin(turn));
                    double h = u * .81 + .23 * side + i / 40.0 + .16 * w;
                    double x = 18 + 10 * open + bow + w * 2.23;
                    double y = (23 + 12 * open + 4.4 * Math.Cos(turn)) * Math.Cos(p);
                    path[i] = new Cut(x * side, y, 1.83 + 3.27 * w, h, (.82 + .28 * Math.Cos(p)) * a);
                }
                Strip(c, 0, 80, 80);
            }
        }

        // A thin film turns inside out as it travels. The two faces orbit
        // their own axis on each side of the pointer. A ray near the back
        // of the fold is thin and dark, lit again as the fold comes round.
        static Cut Strand(double u, double v, int side, int face = 1)
        {
            double t = EdgeCanvas.Unit((u - (side > 0 ? .056 : 0)) / .922);
            double along = .56 * t + .44 * EdgeCanvas.Smooth(t);
            double w = 12.1 * v - 5.6 * t + side * .49;
            double depth = face * Math.Cos(w), fold = face * Math.Sin(w);
            double open = .56 + .44 * EdgeCanvas.Smooth(v * 6);
            double x = side * (15 + 1.88 * Math.Sin(w * .53) + open * fold * 6.88);
            double y = -69 + 150 * along - v * (93 + 16 * t) + (face - 1) * 2.5;
            double hue = .19 * side + .54 * u + .56 * v + .16 * depth;
            double width = (2.63 + 1.67 * depth) * Math.Sin(w * 1.21 + face * .9) * (1 - v);
            double light = (.79 + .21 * depth) * EdgeCanvas.Smooth((y + 94) / 17)
                         * (1 - EdgeCanvas.Smooth((v - .07) / .93)) * EdgeCanvas.Smooth((t + .03) * 8);
            return new Cut(x, y, width, hue, light);
        }

        static void Coil(EdgeCanvas c, double u, double a)
        {
            for (int side = -1; side <= 1; side += 2)
                for (int face = -1; face <= 1; face += 2)
                {
                    for (int i = 0; i <= 62; ++i)
                    {
                        Cut cut = Strand(u, i / 62.0, side, face);
                        path[i] = new Cut(cut.X, cut.Y, cut.Width, cut.Tone, a * cut.Light);
                    }
                    Strip(c, 0, 62);
                }
        }
    }
}
