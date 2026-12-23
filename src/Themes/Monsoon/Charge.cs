// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).

using System;
using System.Drawing;

namespace WispDesktop
{
    internal sealed partial class MonsoonDesign
    {
        static double Swell(double x, double time)
        {
            return .51 * Math.Sin(.044 * x - time * 1.81) +
                   .33 * Math.Sin(.081 * x + time * 1.24) +
                   .16 * Math.Sin(.142 * x - time * 2.82);
        }

        // The moving surface, rain and reflected light share a height function.
        // Its first release frame is identical to the last charged frame.
        static double Waterline(double x, double phase, double q, double lift, double beat)
        {
            double wave = Swell(x, phase);
            double swell = 2.2 + q * 6.6 + beat * 2.6;
            return 4 + q * 11 + swell * wave + lift * (.68 + .24 * wave + .08 * Math.Sin(x * .02 + phase));
        }

        static double Support(double x, double span, double reach, double q)
        {
            double edge = Math.Abs(x - span * .5);
            return EdgeCanvas.Smooth((reach - edge) / 60) * (.55 + .45 * q);
        }

        // Bring the wave and its reflection to a common depth on either
        // side of the bend. Rain follows the same surface as the highlights.
        const double Lip = 14;
        static double Shore(EdgeCanvas c, double x, double time, double lift, double press,
                            double join, double turn, out double under)
        {
            double y = Waterline(x, time, c.Energy, lift, press);
            double f = join * (1 - EdgeCanvas.Smooth((Math.Min(x, c.Length - x) - turn) / 39));
            double depth = .47 + .16 * Swell(x, -time);
            y += (Lip - y) * f;
            under = y * (depth + (.5 - depth) * f);
            return y;
        }

        static void Bend(EdgeCanvas c, double turn, double time, double light)
        {
            for (int end = 0; end < 2; end++)
            {
                double sign = end == 0 ? 1 : -1, start = end == 0 ? 0 : c.Length;
                for (int layer = 0; layer < 3; layer++)
                {
                    double depth = Lip * (1 - layer * .25);
                    double radius = turn - depth;
                    double x = start + sign * turn, y = depth;
                    for (int j = 1; j <= 24; j++)
                    {
                        double f = Math.Min(1, j / 15.0) * Math.PI * .5;
                        double tail = Math.Max(0, (j - 15) / 9.0);
                        double shimmer = .5 + .5 * Math.Sin(time * 2.4 + end * 4 - j * .32);
                        double drift = tail * (1 - tail) * (shimmer - .5) * 9;
                        double px = start + sign * (turn - radius * Math.Sin(f) + drift);
                        double py = turn - radius * Math.Cos(f) + tail * (c.Rim - turn);
                        if (layer == 0)
                        {
                            c.Line(x, y, px, py, 8.2, Blue, .13 * light);
                            c.Line(x, y, px, py, 1.68, Lake, .68 * light);
                            c.Line(x, y, px, py, 1.17, Foam, (.46 + .39 * shimmer) * light);
                            if (j == 7 || j == 19)
                                c.Dot(px, py, 2.2, Pearl, shimmer * light);
                        }
                        else
                        {
                            if (layer == 2)
                                c.Line(x, y, px, py, 4.1, Lake, .3 * light);
                            c.Line(x, y, px, py, .73, Tide, (.26 + .37 * shimmer) * light);
                        }
                        x = px;
                        y = py;
                    }
                }
            }
        }

        internal override void DrawCharge(EdgeCanvas c)
        {
            double q = c.Energy, u = c.Release, time = c.Phase + c.Side * 1.37 + u * 2.6;
            double reach = Math.Min(88, c.Length * .5) + c.Length * .5 * EdgeCanvas.Smooth(q / .78);
            double surge = EdgeCanvas.Smooth(u / .42);
            double pulse = EdgeCanvas.Smooth(u / .092) * (1 - EdgeCanvas.Smooth((u - .08) / .49));
            double strength = c.Show * (1 - EdgeCanvas.Smooth((u - .27) / .69));
            double lift = Math.Max(0, c.Depth - 31) * surge * (.64 + .24 * q);
            double press = .61 * c.Beat + .16 + .6 * pulse;
            if (strength < .002)
                return;

            // Crossing currents create short, asymmetric glints on the lip.
            double step = 2.6;
            double left = -step;
            // On a wide display wait until the current reaches the corner.
            double join = EdgeCanvas.Smooth((reach - c.Length * .5) / 60) *
                          EdgeCanvas.Smooth((q - .57) / .2) * (1 - EdgeCanvas.Smooth(u / .19));
            double turn = (c.Side & 1) == 0 ? Math.Min(37, c.Rim * .75) : 0;
            if (turn > 0 && join > .002)
                Bend(c, turn, time, strength * join);
            double under;
            double y0 = Shore(c, left, time, lift, press, join, turn, out under);
            for (double x = 0; x < c.Length + step; x += step)
            {
                double y2;
                double y = Shore(c, x, time, lift, press, join, turn, out y2);
                double opacity = strength * Support(x, c.Length, reach, q);
                if (turn > 0)
                    opacity *= 1 - join * EdgeCanvas.Smooth((turn + 1 - Math.Min(x, c.Length - x)) / 5);
                if (opacity > .006)
                {
                    double v = Math.Sin(x * .031 + time * 2.53 + Math.Sin(.11 * x - time * 1.68));
                    double flash = Math.Pow(.5 + .5 * v, 5);
                    double reflection = .5 + .5 * Math.Sin(x * .014 + 1.21 * time);
                    double sheen = opacity * (.51 + .32 * flash + .46 * pulse);
                    c.Line(left, under, x, y2, 2.3 + 2 * q, Lake, .36 * opacity);
                    c.Line(left, under, x, y2, .75, Tide, (.24 + .46 * reflection) * opacity);
                    c.Line(left, y0, x, y, 4.8 + q * 4.5, Blue, .14 * sheen);
                    c.Line(left, y0, x, y, 1.68, Lake, sheen);
                    c.Line(left, y0, x, y, 1.17, reflection > .5 ? Tide : Foam, sheen);
                    if (flash > .25)
                        c.Line(left, y0 - .78, x, y - .78, .78, Pearl, flash * opacity);
                    if (q > .39)
                    {
                        double t = (.14 + .11 * v) * (1 - u);
                        c.Line(left, .75 * y0, x, .75 * y, .65, Foam, opacity * (t + .15));
                    }
                }
                left = x;
                y0 = y;
                under = y2;
            }

            // Follow a rain streak into the water, then flatten it into a wavelet.
            int count = (int)(c.Length / (c.Quiet ? 34 : 17)) + 1;
            for (int i = 0; i < count; i++)
            {
                int seed = 31 * i + 371 * c.Side;
                double r = EdgeCanvas.Seed(seed + 1), size = EdgeCanvas.Seed(seed + 2);
                double x = (i + .18 + r * .64) * c.Length / count;
                double opacity = strength * Support(x, c.Length, reach, q) *
                                 EdgeCanvas.Smooth((q + .24 - size * .99) / .28);
                if (opacity < .01)
                    continue;
                if (turn > 0)
                    opacity *= 1 - join * EdgeCanvas.Smooth((turn + 9 - Math.Min(x, c.Length - x)) / 16);
                double y = Shore(c, x, time, lift, press, join, turn, out under);
                double t = time * (.61 + .62 * size) + 13 * r;
                t -= Math.Floor(t);
                double rain = opacity * (1 - EdgeCanvas.Smooth(u / .18));
                if (t < .60)
                {
                    double f = t / .60, distance = Math.Min(30, c.Depth - y - 8) * (1 - f * f);
                    double px = x + distance * .17, py = y + distance;
                    double alpha = rain * EdgeCanvas.Smooth(f * 4);
                    c.Line(px, py, px + 1.03, py + 5.6, .65, Foam, .64 * alpha);
                    c.Dot(px, py, 1.22, Pearl, alpha);
                }
                else
                {
                    double f = (t - .60) / .40;
                    c.Dot(x, y, 5.3, Tide, .69 * (1 - f) * rain);
                    c.Line(x - f * 14, y, x + f * 14, y, .83, Pearl, (1 - f) * rain);
                }
                double alpha2 = opacity * (.46 + .38 * size + pulse);
                double dy = Math.Min(c.Depth - y - 6, (4 + 10 * r + 19 * q * size) *
                                     Math.Sin(Math.PI * Math.Min(1, u * 1.33)) * 1.42);
                double dx = (r - .5) * 43 * u;
                int light = i % 13 == 0 ? Lamp : Foam;
                c.Dot(x + dx, y + dy, 4.7 + 1.6 * r, light, alpha2 * .3);
                c.Dot(x + dx, y + dy, 1.45 + .42 * size, light, alpha2);
                if (u > 0)
                {
                    c.Line(x + dx, y + dy, x + dx * .9, y + dy * .78, .78, light, .76 * opacity * pulse);
                    c.Dot(x - .76 * dx, y + dy * .67, 1.2, Pearl, alpha2 * pulse);
                }
            }
        }
    }
}
