// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;

namespace WispDesktop
{
    // A flame, the wax it stands on and the smoke that is left. A flame leans
    // slowly and breathes. It never blinks.
    internal static partial class Yule
    {
        internal static class Wax
        {
            internal static readonly Sprite Candle = Bake(128, 1.06, CandleShape);
            // Half width of a flame from foot to tip: round below, drawn to a point.
            internal static readonly float[] Tear = Teardrop();

            static float[] Teardrop()
            {
                var data = new float[130];
                for (int i = 0; i < data.Length; i++)
                {
                    double b = i / 118.0 - .06;
                    data[i] = (float)(b < .28 ? Math.Sqrt(Math.Max(0, 1 - Math.Pow((.28 - b) / .32, 2)))
                                              : Math.Pow(Math.Max(0, 1 - (b - .28) / .74), .78));
                }
                return data;
            }
        }

        static Tone CandleShape(double x, double y)
        {
            double w = .30, top = -.62 + .045 * Math.Cos(x * 9);
            var t = new Tone();
            double drip = 0;
            for (int i = 0; i < 4; i++)
            {
                double at = -.21 + i * .145, len = .16 + .32 * Seed(i * 7 + 3), dx = Math.Abs(x - at), wide = .052;
                double end = top + len, e = y < end ? dx : Math.Sqrt(dx * dx + (y - end) * (y - end));
                drip = Math.Max(drip, Unit((wide - e) * 40) * (y > top ? 1 : 0));
            }
            double body = Unit((w - Math.Abs(x)) * 60) * Unit((y - top) * 60) * Unit((1.02 - y) * 40);
            if (body > 0 || drip > 0)
            {
                double s = x / w, round = Math.Sqrt(Math.Max(0, 1 - s * s * .96));
                // Wax lets the flame through, so the top of a candle glows.
                double through = Math.Exp(-(y - top) * 2.7);
                t = Tone.Of(0x7C5A48).To(Tone.Of(0xF3E4CD), .25 + .75 * round);
                t = t.To(Tone.Of(0xFFC26E), through * .85).Plus(new Tone(.35, .22, .08), through * .8);
                t = t.To(Tone.Of(0xFFF8E8), Lobe(s + .42, .16) * .55);
                if (drip > 0)
                    t = t.To(Tone.Of(0xFFF1DA), .42 * drip + .25);
                t.A = Math.Max(body, drip * Unit((.36 - Math.Abs(x)) * 60));
            }
            double rim = x * x / (w * w) + (y - top) * (y - top) / .0036;
            if (rim < 1)
                t = t.Under(Tone.Of(Dyed(0xFFE2A8), Unit((1 - rim) * 8)));
            double wick = Math.Max(Math.Abs(x - .02 * Math.Sin(y * 20)) - .016, Math.Abs(y + .70) - .09);
            return t.Under(Tone.Of(Dyed(0x2A1710), Unit(-wick * 70)));
        }

        // Up is given in strip coordinates, so a flame on any edge still rises.
        internal static void Flame(EdgeCanvas c, double x, double y, double size, double ux, double uy, double time,
                                   double alpha)
        {
            if (alpha < .01 || size < .4)
                return;
            double breathe = 1 + .07 * Math.Sin(time * 2.9) + .04 * Math.Sin(time * 5.1 + 1.2);
            double lean = .14 * Math.Sin(time * 1.7) + .06 * Math.Sin(time * 4.3 + .7);
            Halo(c, x + ux * size * .8, y + uy * size * .8, size * 3.1, Fire(Candle), .36 * alpha);
            double h = size * 2.05 * breathe, w = size * .50 / Math.Sqrt(breathe);
            double rx = -uy, ry = ux, r = (h + size) * .62, mx = x + ux * h * .5, my = y + uy * h * .5;
            int left = Math.Max(c.First, (int)Math.Ceiling((mx - r) * c.Scale - .5)), right = Math.Min(c.Last, (int)((mx + r) * c.Scale - .5));
            int top = Math.Max(0, (int)Math.Ceiling((my - r) * c.Scale - .5)), bottom = Math.Min(c.Height - 1, (int)((my + r) * c.Scale - .5));
            double soft = c.Scale * size * .5;
            int edge = Fire(0xF07A1E), body = Fire(0xFFC04A), middle = Fire(0xFFFBE6);
            for (int j = top; j <= bottom; j++)
            {
                int p = c.Origin + left * c.Along + j * c.Inward;
                for (int i = left; i <= right; i++, p += c.Along)
                {
                    double dx = (i + .5) / c.Scale - x, dy = (j + .5) / c.Scale - y;
                    double b = (dx * ux + dy * uy) / h, a = (dx * rx + dy * ry) / w;
                    if (b < -.06 || b > 1.02 || a > 2 || a < -2)
                        continue;
                    a -= lean * b * b * 3.2 + .16 * Math.Sin(b * 5 - time * 4.4) * b * b;
                    double d = Wax.Tear[(int)((b + .06) * 118)] - Math.Abs(a);
                    if (d <= -.4)
                        continue;
                    double cover = Unit(d * soft + .5);
                    if (cover <= 0)
                        continue;
                    double heart = Unit(d * 1.7) * Smooth((b - .02) / .22) * (1 - .55 * Smooth((b - .5) / .5));
                    int rgb = Mix(edge, body, .3 + d * 1.6);
                    rgb = Mix(rgb, middle, heart * 1.35);
                    rgb = Mix(rgb, 0x4C78E0, Smooth((.15 - b) / .16) * .75);
                    c.Blend(p, rgb, (int)(255 * alpha * cover * (.70 + .30 * heart)));
                }
            }
        }

        // Smoke is a thread that widens and unwinds.
        internal static void Smoke(EdgeCanvas c, double x, double y, double size, double ux, double uy, double u, int salt,
                                   double alpha)
        {
            double px = x, py = y;
            int steps = 18;
            for (int k = 1; k <= steps; k++)
            {
                double f = k / (double)steps, rise = f * size * (.35 + .65 * Smooth(u * 1.4));
                double curl = size * (.10 + .16 * f) * Math.Sin(f * 7.2 - u * 5 + salt) * Smooth(f * 2);
                double nx = x + ux * rise - uy * curl, ny = y + uy * rise + ux * curl;
                double a = alpha * (1 - Smooth((f - .35) / .65)) * Smooth((u * 1.8 + .25 - f) * 4);
                c.Line(px, py, nx, ny, size * (.045 + .10 * f), 0x8A93A6, a * .36);
                c.Line(px, py, nx, ny, size * .028, 0xE6ECF5, a * .8);
                px = nx;
                py = ny;
            }
        }
    }
}
