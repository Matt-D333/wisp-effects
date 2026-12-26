// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).

using System;

namespace WispDesktop
{
    internal static partial class Blossom
    {
        // A close-up of a blossom. The outside whorl opens first. The
        // stamens and the smaller inner petals clear the lip a little later.
        static void Rosette(EdgeCanvas c, double x, double y, int seed, double turn, double radius,
                            double open, double glint, double a)
        {
            if (a < .009 || radius < .31)
                return;
            double face = .57 + .38 * Seed(seed + 17);
            double lean = .24 * (Seed(seed + 11) - .5);
            double angle = turn + lean;
            double cs = Math.Cos(angle), sn = Math.Sin(angle);
            double r = radius * (.78 + .22 * open);
            double bloom = Ease((open - .18) / .71);
            double light = .65 + .29 * glint;
            int[] wash = Pigment(seed + 38);
            c.Dot(x + .09 * r * cs, y + .09 * r * sn, r * 1.61,
                  wash == Orchid ? 0xD54DA1 : Rose, (.19 + .18 * glint) * a);
            for (int i = 0; i < 5; i++)
            {
                int j = (i % 2 == 0 ? -1 : 1) * (2 - i / 2);
                int k = seed + 311 * j;
                double z = Seed(k + 8), f = Seed(k + 42);
                double theta = (j * Tau * .20 + (f - .5) * .18) * (.113 + .887 * open);
                double dx = Math.Cos(theta), dy = Math.Sin(theta) * face;
                double petal = angle + Math.Atan2(dy, dx);
                double l = r * (.9 + .22 * z) * Math.Sqrt(dx * dx + dy * dy);
                double w = r * (.37 + .14 * f) * (.64 + .36 * open);
                double twist = (z - .45) * .93;
                double gleam = light + .24 * Math.Cos(petal - .78);
                int[] tint = i == 3 ? Magnolia : i == 1 && seed % 3 == 1 ? Apricot : wash;
                // A fine dark lip under the light side reads against a white page.
                Blade(c, x, y + .045 * r, petal, 1.01 * l, w * 1.04, twist, .4, Blush, .44 * a);
                Blade(c, x, y, petal, l, w, twist, gleam, tint, a);
                if (l < 6.2)
                    continue;
                // Branching silk threads start in the same place as the
                // petal midrib. Their ends stop short of its split tip.
                double ex = Math.Cos(petal), ey = Math.Sin(petal);
                for (int side = -1; side <= 1; side += 2)
                {
                    double v = w * (twist * .55 + side * (.32 + .15 * z));
                    double tx = x + .64 * l * ex - v * ey, ty = y + .64 * l * ey + v * ex;
                    double mx = x + .4 * l * ex - .26 * v * ey, my = y + .4 * l * ey + .26 * v * ex;
                    c.Line(x, y, mx, my, .4, Berry, .36 * a);
                    c.Line(mx, my, tx, ty, .31, Pearl, .63 * a);
                    if (z > .69 && side < 0)
                        c.Dot(tx, ty, .61, Pearl, glint * a);
                }
            }

            double cx = x + .14 * r * cs * (1 - open), cy = y + .14 * r * sn * (1 - open);
            double inside = a * bloom;
            if (inside < .012)
                return;
            if (radius > 6.6)
                for (int i = 0; i < 4; i++)
                {
                    double d = Seed(seed + i * 77);
                    double theta = (.48 + Tau * i * .25) * (.44 + .56 * open);
                    double w = (.17 + .11 * d) * r;
                    Blade(c, cx, cy, angle + theta, r * (.42 + .22 * d), w, .42 - d, light,
                          i % 2 == 0 ? Blush : Apricot, inside * .93);
                }
            c.Dot(cx, cy, r * .41, Berry, 1.4 * inside);
            c.Dot(cx, cy, r * .27, Copper, inside);
            int count = radius > 7.4 ? 13 : 6;
            for (int i = 0; i < count; i++)
            {
                double d = Seed(seed + 175 * i), w = Seed(seed + 65 * i + 4);
                double theta = angle + 2.4 * i;
                double len = r * (.19 + .33 * d) * (.65 + .35 * bloom);
                double dx = Math.Cos(theta) * len, dy = Math.Sin(theta) * len * face;
                double mx = cx + .62 * dx - .17 * dy, my = cy + .62 * dy + .17 * dx;
                double xx = cx + dx, yy = cy + dy;
                c.Line(cx, cy, mx, my, .41, Petal, .86 * inside);
                c.Line(mx, my, xx, yy, .38, Pearl, .96 * inside);
                double tip = .42 + .042 * r + .24 * w;
                c.Dot(xx, yy + .27, tip * 1.27, Copper, 1.61 * inside);
                c.Dot(xx, yy, tip, i % 3 == 0 ? Pearl : Pollen, 1.53 * inside);
            }
            Dew(c, cx, cy, (.28 + .42 * glint) * r, inside);
        }

        // Sample the same curved stem for the bark, highlights and buds.
        // A growing stem can expose nodes progressively without a sliding leaf.
        struct TwigPath
        {
            readonly double x, y, ax, ay, bx, by;
            internal TwigPath(double x, double y, double mx, double my, double xx, double yy)
            {
                this.x = x;
                this.y = y;
                ax = 2 * (mx - x);
                ay = 2 * (my - y);
                bx = xx - x - ax;
                by = yy - y - ay;
            }

            internal double X(double u) { return x + u * (ax + bx * u); }
            internal double Y(double u) { return y + u * (ay + by * u); }
            internal double Angle(double u) { return Math.Atan2(ay + 2 * by * u, ax + 2 * bx * u); }

            internal void Grow(EdgeCanvas c, double at, double weight, double a)
            {
                if (at < .008 || a < .005)
                    return;
                double px = x, py = y;
                for (int i = 1; i <= 17; i++)
                {
                    double v = i * at / 17;
                    double xx = X(v), yy = Y(v);
                    double w = weight * (1 - .51 * v);
                    c.Line(px, py, xx, yy, w * 1.44, Bark, a * .91);
                    c.Line(px, py - .17, xx, yy - .17, w, Fern, a);
                    c.Line(px, py - .36, xx, yy - .36, .46 * w, Mint, .89 * a);
                    px = xx;
                    py = yy;
                }
            }

            internal void Leaves(EdgeCanvas c, int seed, double at, double wave, int count, double length, double a)
            {
                for (int j = 0; j < count; j++)
                {
                    double d = Seed(seed + j * 37);
                    double t = (j + .28 + d * .4) / (count + .36);
                    double open = Ease((at - t) * 5.5);
                    if (open < .012)
                        break;
                    double sign = j % 2 == 0 ? 1 : -1;
                    double l = length * (.52 + .51 * d) * open;
                    double direction = Angle(t) + sign * (.38 + wave * .25 + (.59 + .84 * d) * open);
                    double px = X(t), py = Y(t);
                    Blade(c, px, py, direction, l, .24 * l, sign * .54, .64 + .32 * d, Leaf, a);
                    if (j % 3 == 2)
                        Blade(c, px, py, direction - sign * .92, .71 * l, .16 * l,
                              -sign * .31, .87, Leaf, a * .91);
                    if (j % 2 == 0)
                        Mote(c, px, py, .81, a * open);
                }
            }
        }

        // Catch the pollen in the wake of a newly opened flower.
        static void Dust(EdgeCanvas c, double x, double y, int seed, double radius, double u, double a)
        {
            double launch = Ease((u - .06) / .43);
            double show = a * Ease((u - .07) / .19) * (1 - Ease((u - .59) / .4));
            if (show < .006)
                return;
            for (int i = 0; i < 19; i++)
            {
                int key = seed + i * 123;
                double n = Seed(key), f = Seed(key + 7);
                double wind = .46 * Math.Sin(u * 4 + key);
                double theta = Tau * (i * .382 + .003 * seed) + wind;
                double r = radius * (.32 + .74 * n) * (.12 + .38 * launch + .57 * u);
                double dx = r * Math.Cos(theta);
                double dy = r * Math.Sin(theta) * .79 - u * 5.71;
                double bright = show * (.7 + .29 * Math.Sin(5 * u + seed + i) + .16 * n);
                if (i % 5 == 2)
                    Dew(c, x + dx, y + dy, .93 + 2.73 * f, bright);
                else
                {
                    c.Line(x + dx * .89, y + dy * .89, x + dx, y + dy, .44, Pollen, .64 * bright);
                    Mote(c, x + dx, y + dy, .64 + .73 * f, bright);
                }
            }
        }
    }
}
