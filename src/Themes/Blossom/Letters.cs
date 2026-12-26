// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).

using System;
using System.Drawing;

namespace WispDesktop
{
    internal static partial class Blossom
    {
        // Local coordinates are relative to a 22-pixel text cell. The
        // artist receives a position, a size and a sequence number only.
        internal static void Letter(Marks m, PointF at, float w, float h, int key, bool writing,
                                    double u, double amount, bool quiet)
        {
            if (h <= 0 || u < 0 || u >= 1 || amount <= .004)
                return;
            float s = h / 22;
            int left = writing ? 29 : 35, top = writing ? 22 : 43, offset = writing ? 0 : 16;
            int detail = Math.Min(4, Math.Max(2, (int)Math.Ceiling(s)));
            var c = Marks.Plate(left, top, detail);
            double a = amount * Ease((u + .06) / .158);
            double width = Math.Min(22, w / s);
            if (writing)
                Unfurl(c, left + .47 * width, top + 7.49, key, u, a, quiet);
            else
                Scatter(c, left, top + offset, width, key, u, a, quiet);

            var g = m.Target;
            var previous = g.Save();
            g.TranslateTransform(at.X, at.Y - offset * s);
            g.ScaleTransform(s, s);
            m.Project(c, s);
            g.Restore(previous);
        }

        // A curving shoot runs along the baseline, opening a small spray
        // just beside the new letter. The stamens trail the outer petals.
        static void Unfurl(EdgeCanvas c, double x, double y, int key, double u, double a, bool quiet)
        {
            double growth = Ease((u + .027) / .32), open = Ease((u - .042) / .418);
            double wind = Math.Sin(key * 2.41 + 4.1 * u);
            double tip = -.92 + .29 * wind;
            double height = quiet ? .74 : 1;
            double head = x + 3.82 * growth * height, top = y - (.27 + 1.81 * open) * height;
            double ink = a * (1 - Ease((u - .32) / .68));
            double back = 11.3 * growth * height;
            double px = head - back, py = y - .14 * wind;
            for (int i = 1; i <= 11; i++)
            {
                double t = i / 11.0;
                double xx = head - back * (1 - t);
                double yy = y + Math.Sin(t * Math.PI) * (.67 + wind * .69) + (top - y) * t * t * t;
                c.Line(px, py, xx, yy, 1.38 - .53 * t, Fern, ink * .88);
                c.Line(px, py - .13, xx, yy - .13, .52, Mint, ink * .87);
                px = xx;
                py = yy;
            }
            double len = height * (3.14 + 4.83 * growth);
            Blade(c, head - 1, top + .36, 2.8 - .2 * wind, len * .87, .21 * len,
                  .46, .69, Leaf, ink);
            Blade(c, head, top, .48 + .31 * wind, len * .83, .22 * len,
                  -.49, .86, Leaf, ink);
            c.Dot(head, top, 9.31 * height, Rose, .43 * ink);
            int[] wash = Pigment(key + 72);
            for (int j = 0; j < 5; j++)
            {
                int id = key + j * 97;
                double d = Seed(id + 5);
                double angle = tip + (j - 2) * (.34 + open * .79) + (d - .5) * .29;
                double l = height * (2.27 + 4.2 * growth) * (.77 + .34 * d);
                double face = (.72 + .28 * open) * (.91 + .09 * Math.Sin(j * 6 + wind));
                double roll = (Seed(id + 3) - .53) * 1.1;
                Blade(c, head, top, angle, l, .45 * l * face, roll, .67 + .26 * wind,
                      j == 2 ? Magnolia : j == 4 ? Blush : wash, ink);
                double r = (1.71 + 1.47 * d) * height * Ease((u - .097) / .31);
                double mx = head + Math.Cos(angle + .37) * r, my = top + Math.Sin(angle + .37) * r;
                c.Line(head, top, mx, my, .39, Pearl, ink);
                Mote(c, mx, my, .68 + .17 * d, ink);
            }
            Dew(c, head, top, (2.3 + 2.67 * Math.Sin(growth * Math.PI * .63)) * height, ink);
            if (quiet)
                return;
            double gust = Ease((u - .092) / .84);
            double drift = a * Ease((u - .084) / .21) * (1 - Ease((u - .53) / .47));
            for (int i = 0; i < 9; i++)
            {
                double v = Seed(key + i * 31);
                double theta = -2.94 + 2.83 * v;
                double dx = Math.Cos(theta) * (4.13 + 7.9 * gust);
                double flight = (4.3 + 6.43 * Seed(key - i)) * gust;
                double dy = Math.Sin(theta) * (2 + flight) - (4 + 6.2 * Seed(key + i * 3)) * gust;
                double xx = head + dx + 3 * wind * gust, yy = top + dy;
                if (i == 1)
                    Flutter(c, xx, yy, 4.32, theta + 4 * gust, theta - gust * 5.1, Apricot, drift);
                else if (i == 5)
                    Dew(c, xx, yy, 2.81, drift);
                else
                    Mote(c, xx, yy, .52 + .47 * v, drift);
            }
        }

        // As the old cell vanishes, a warm filament slips out from under
        // the petals. The nearest ones flutter slowly, the finest dust
        // travels through the whole eddy before it fades.
        static void Scatter(EdgeCanvas c, double x, double y, double width, int key,
                            double u, double a, bool quiet)
        {
            double lift = quiet ? .57 : 1;
            double turn = Seed(key + 51) < .5 ? -1 : 1;
            double rise = 1 - (1 - u) * (1 - u);
            double ink = a * (1 - Ease((u - .42) / .58));
            double line = a * (1 - Ease((u - .11) / .41));
            double length = lift * (width * .44 + 4.32);
            double px = x - length * turn, py = y + 7.51;
            for (int j = 1; j <= 13; j++)
            {
                double z = j / 13.0;
                double xx = x + (z * 2 - 1) * turn * length;
                double yy = y + 7.51 + Math.Sin(z * Math.PI) * 1.3 - z * z * 8.7 * rise;
                c.Line(px, py, xx, yy, 1.54, Berry, .81 * line);
                c.Line(px, py - .28, xx, yy - .28, .68, Pollen, line);
                px = xx;
                py = yy;
            }
            c.Dot(x, y + 1.18, 10.3, Rose, .47 * line);
            Dew(c, x + (.73 - rise) * turn * width, y + 5.4 - 3 * rise, 5.7, line);
            int count = quiet ? 10 : 27;
            for (int i = count - 1; i >= 0; i--)
            {
                int id = key + 73 * i;
                double speed = Seed(id), v = Seed(id + 3);
                double t = EdgeCanvas.Unit((u - .118 * v) / (.95 - .11 * v));
                double swing = t * (.53 + .47 * (2 - t));
                double angle = 6.7 * t + i * 2.39 + key;
                double wave = Math.Sin(angle);
                double r = lift * (6.43 + 14.3 * v);
                double fan = (i % 2 == 0 ? -1 : 1) * Math.Sin(t * 3.58);
                double wx = r * (.44 * wave + .67 * Math.Sin(angle * .43 + v));
                double outflow = (5.39 + 4.22 * v) * fan * lift;
                double start = (speed - .5) * .78 * width;
                double xx = x + start * (1 - t) + turn * ((wx + 2.3) * swing + outflow);
                double h = (21 + 23 * speed + (i > 7 ? 7 : 0)) * lift;
                double yy = y + (v - .44) * 14 + 2 * Math.Cos(angle) - h * t;
                double visible = ink * (1 - Ease((t - .65) / .35));
                if (i < (quiet ? 4 : 8))
                {
                    double size = (5.21 + v * 4.47) * lift * (1 - .27 * t);
                    double spin = (5.2 + v * 3.76) * t * (i % 2 == 0 ? -1 : 1);
                    if (i % 2 == 0)
                    {
                        double dx = r * .39 * t * Math.Cos(angle);
                        c.Line(xx, yy, xx - dx, yy + t * h * .22, .68, Rose, .73 * visible);
                    }
                    Flutter(c, xx, yy, size, spin + i * 1.19, angle - .57 * t,
                            i == 6 ? Leaf : Pigment(id + 57), visible);
                }
                else if (i % 8 == 1)
                    Dew(c, xx, yy, 2.4 + .83 * wave, visible);
                else
                {
                    if (i % 3 == 2 && !quiet)
                    {
                        double tail = length * t * (.28 + .51 * v);
                        c.Line(xx, yy, xx - .46 * tail * wave, yy + tail, .57, Berry, .47 * visible);
                        c.Line(xx, yy, xx - .31 * tail * wave, yy + .69 * tail, .47, Pollen, .74 * visible);
                    }
                    Mote(c, xx, yy, .43 + .73 * speed, visible);
                }
            }
        }
    }
}
