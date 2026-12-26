// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).

using System;

namespace WispDesktop
{
    internal static partial class Blossom
    {
        static readonly int[] Orchid = Wash(0x672550, 0xC55A9F, 0xF6A6DC, 0xFFF2F7);

        static int[] Pigment(int key)
        {
            double f = Seed(key);
            return f < .17 ? Orchid : f < .41 ? Apricot : f < .66 ? Blush : Magnolia;
        }

        static void Mote(EdgeCanvas c, double x, double y, double r, double a)
        {
            if (a <= .01)
                return;
            if (r > 1.02)
                c.Dot(x, y, 3.81 * r, Pollen, .32 * a);
            c.Dot(x, y + .28, r * 1.4, Copper, .86 * a);
            c.Dot(x, y, r * 1.14, Pollen, a);
            c.Dot(x - r * .15, y - r * .14, r * .75, 0xFFFEEC, a);
        }

        static void Dew(EdgeCanvas c, double x, double y, double r, double a)
        {
            if (a < .01 || r <= .1)
                return;
            c.Dot(x, y, r * 1.26, Rose, .21 * a);
            c.Line(x - r, y + .23 * r, x + r, y - .23 * r, .48, Pollen, .83 * a);
            c.Line(x - .16 * r, y - .61 * r, x + .16 * r, y + .61 * r, .57, Pearl, .77 * a);
            Mote(c, x, y, r * .23 + .37, a);
        }

        // Rotate around the middle of the midrib. The tip lags the stem,
        // showing the underside in the trough of each turn. One shoulder
        // picks up a warm reflection as the petal tilts back into the light.
        static void Flutter(EdgeCanvas c, double x, double y, double length, double angle,
                            double tilt, int[] dye, double a)
        {
            if (a < .007 || length < .26)
                return;
            double roll = Math.Sin(tilt);
            double face = Math.Abs(.93 * Math.Cos(tilt) + .07 * Math.Sin(2.3 * tilt));
            double l = length * (.84 + .16 * Math.Cos(tilt * .71));
            double width = length * (.08 + (dye == Leaf ? .16 : .33) * face);
            double cs = Math.Cos(angle), sn = Math.Sin(angle);
            double px = x - cs * .49 * l, py = y - sn * .49 * l;
            double shine = .49 + .48 * Math.Sin(tilt + .71);
            double bend = .56 * roll;
            Blade(c, px, py, angle, l, width, bend, shine, dye, a);
            if (length > 6)
            {
                double dot = width * (.57 * roll - .33);
                double nearX = px + l * .75 * cs - sn * dot;
                double nearY = py + l * .75 * sn + cs * dot;
                double catchLight = a * Ease((face - .24) / .67) * shine;
                c.Dot(nearX, nearY, .064 * l + .36, Pearl, .95 * catchLight);
                c.Dot(nearX - .81 * cs, nearY - .81 * sn, .037 * l, Pearl, catchLight);
            }
        }

        static double Gust(int side, double y, double t)
        {
            double arc = Math.Sin(.056 * y + t * 5.72 + side * .88);
            double curl = Math.Cos(.096 * y - t * 3.4);
            return side * (16.8 + 3.81 * arc + 1.38 * curl);
        }

        // Two banks of petals leave a clear channel along the pointer.
        // Each leading edge unrolls a wake of fine threads, with separate
        // flight times for the petals in front and the pollen further back.
        internal static void PetalWind(Marks m, double u, double a, float scale)
        {
            var c = Marks.Plate(34, 101, Math.Min(4, Math.Max(2, (int)Math.Ceiling(scale))));
            for (int side = -1; side <= 1; side += 2)
            {
                double t = EdgeCanvas.Unit((u - (side > 0 ? .082 : 0)) / .849);
                double y = -71 + 154 * (.53 * t + .47 * Ease(t));
                double alpha = a * Ease((t + .03) * 9) * (1 - Ease((t - .79) / .21));
                if (alpha < .004)
                    continue;

                // The wind lines are interrupted by bright grains at the
                // tightest bends. Ends pale out before the bounds of the art.
                double extent = Math.Min(y + 94, 96 + side * 6);
                for (int lane = 0; lane < 3; lane++)
                {
                    double px = 34 + Gust(side, y, t), py = 101 + y;
                    for (int i = 1; i <= 40; i++)
                    {
                        double v = i / 40.0, f = Math.Sin(v * Math.PI);
                        double yy = y - v * extent;
                        double w = Math.Cos(13 * v - 4.11 * t + .6 * side);
                        double extra = (lane - 1) * (3.91 + w * 3.81) + 1.12 * w;
                        double xx = 34 + Gust(side, yy, t) + side * f * (1.61 + extra);
                        double amount = alpha * (.73 - .21 * w) * (1 - Ease(v));
                        if (lane == 1)
                        {
                            c.Line(px, py, xx, yy + 101, 3.62, Rose, amount * .17);
                            c.Line(px, py, xx, yy + 101, 1.21, Berry, amount * .54);
                        }
                        int tint = lane == 0 ? Petal : lane == 1 ? Pearl : Pollen;
                        c.Line(px, py, xx, yy + 101, lane == 1 ? .83 : .55, tint, amount);
                        px = xx;
                        py = yy + 101;
                    }
                }
                for (int i = 0; i < 34; i++)
                {
                    int id = 191 * i + 44 * side + 91;
                    double depth = Seed(id + 3);
                    double age = t * (.91 + .52 * depth);
                    double yy = y + (Seed(id + 5) - .83) * 113 + 8.1 * Math.Sin(age * 6 + i);
                    double h = Math.Sin(i * 13.7 + age * 9);
                    double xx = 34 + Gust(side, yy, t) + side * (6.31 * h + .82);
                    double ink = alpha * Ease((93 - Math.Abs(yy)) / 26) * (.43 + .57 * depth);
                    if (i % 7 == 4)
                        Dew(c, xx, yy + 101, 2.2 + 1.8 * depth, ink * (.73 + .27 * h));
                    else
                        Mote(c, xx, yy + 101, .41 + .64 * depth, ink);
                }
                for (int i = 8; i >= 0; i--)
                {
                    int id = side * 311 + 51 * i;
                    double depth = Seed(id + 5);
                    double v = i / 9.0;
                    double lean = side * t * (5.16 + depth * 4.51) + i * 2.68;
                    double turn = lean * .71 + .43 * Math.Sin(lean * .57);
                    double yy = y - v * (84 + 24 * depth) + Math.Sin(lean) * 4.73;
                    double x = Gust(side, yy, t);
                    double dx = i == 0 ? 0 : side * ((i % 2 == 0 ? -2 : 4) + 2.4 * Math.Sin(turn * .67));
                    double radius = i == 0 ? 11.6 : (3.6 + 6.47 * depth) * (1 - .44 * v);
                    double fade = alpha * Ease((89 - Math.Abs(yy)) / 17) * (1 - .52 * v);
                    double xx = Math.Max(9.1 + .45 * radius, Math.Min(26.1, Math.Abs(x + dx)));
                    xx = 34 + side * xx;
                    if (i <= 1)
                        c.Dot(xx, 101 + yy, 8.75, Rose, .25 * fade);
                    Flutter(c, xx, 101 + yy, radius, turn, 1.16 * lean + side * .88,
                            i == 4 && side < 0 ? Leaf : Pigment(id), fade);
                    if (i == 0)
                        Mote(c, xx + 1.21 * side, yy + 95, 1.11, .91 * fade);
                }
            }
            m.Project(c, scale);
        }
    }
}
