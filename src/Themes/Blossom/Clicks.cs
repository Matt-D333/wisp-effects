// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).

using System;

namespace WispDesktop
{
    internal static partial class Blossom
    {
        // One shoot on a light breeze, or two bowed under opening flowers.
        // The branch leads the head, with a small overshoot at full bloom.
        static void BudBreak(EdgeCanvas c, double x, double y, bool twin, double u, double a)
        {
            double rise = Ease((u + .05) / .42);
            double wind = Math.Sin(5.81 * u);
            double head = Ease((u - .06) / .37);
            double size = .5 + .61 * head - .11 * Ease((u - .48) / .31);
            double rim = .5 + .5 * Math.Sin(7.3 * u - .45);
            int seed = twin ? 378 : 137;
            Dust(c, x, y - 4, seed, 22, u, a);
            for (int i = 0; i < (twin ? 2 : 1); i++)
            {
                bool left = twin && i == 0;
                double dir = left ? -1 : 1;
                double tipX = x + dir * ((twin ? 10 : 7) * rise + 2.43 * wind);
                double tipY = y - (left ? 10 : twin ? 4 : 13) * rise + 1.76 * Math.Sin(u * 6 - 1.4);
                double at = Ease((u + .069 - .04 * i) / .3);
                var twig = new TwigPath(x - 2, y + rise * 6.1, x - dir * 6 * wind, y - 6, tipX, tipY);
                twig.Grow(c, at, 1.42, a);
                twig.Leaves(c, seed, at, wind, 4, 9.1, a);
                double angle = -1.25 + .29 * wind - (left ? .84 : 0);
                double px = twig.X(at), py = twig.Y(at);
                double r = (twin ? left ? 9.89 : 7.36 : 11.36) * size;
                Rosette(c, px, py, seed + i, angle, r, .13 + .87 * head, rim, a);
                if (!twin)
                {
                    double bend = -3.1 + .43 * wind;
                    double v = Ease((u - .083) * 3.6);
                    double xx = twig.X(.47), yy = twig.Y(.47);
                    double ox = xx + 9 * Math.Cos(bend) * v, oy = yy + 9 * Math.Sin(bend) * v;
                    c.Line(xx, yy, ox, oy, .91, Fern, v * a);
                    Bud(c, ox, oy, -2.27, 6.18 * v, a);
                    Blade(c, ox, oy, 2.33, 6 * v, 1.46 * v, -.42, .85, Leaf, a);
                    Dew(c, ox - 3.8, oy - 4.2, 2.1 * v, a * v);
                }
            }
        }

        // Petals leave the calyx in a spiral. Edge-on petals turn into
        // slivers before showing the warm side to the viewer.
        static void ScatterPetals(EdgeCanvas c, double x, double y, double u, double a)
        {
            double opening = Ease((u + .03) / .31);
            double wind = Ease(u / .72);
            Dust(c, x, y, 198, 29, u, a);
            for (int i = 0; i < 11; i++)
            {
                double k = Seed(i * 11), d = Seed(i + 81);
                double travel = EdgeCanvas.Unit((u - .056 * d) / .91);
                double lift = .39 * travel + .61 * Ease(travel / .55);
                double theta = 2.4 * i + (1 + 1.8 * d) * lift;
                double dx = Math.Cos(theta), dy = Math.Sin(theta);
                double reach = (3.31 + (8.21 + 11 * d) * lift) * opening;
                double px = x + dx * reach + 2.61 * wind;
                double py = y + dy * reach - 7.39 * lift;
                double len = (4.21 + 6.33 * k) * (.27 + .73 * opening);
                c.Line(px * .83 + .17 * x + dy * reach * .23, py * .83 + .17 * y - dx * reach * .23,
                       px, py, .59, Petal, a * .71 * (1 - travel));
                Flutter(c, px, py, len, theta + .39 + lift * 2.2, lift * (4.9 + k * 3) + i * .42,
                        i % 5 == 1 ? Leaf : Pigment(i + 78), a);
            }
            Dew(c, x, y, 6.23 - 4 * wind, a * (1 - wind));
        }

        // A curved sprig glides across the point of contact. Its partner
        // trails a pendant cluster of little bells instead of a second rose.
        static void BranchTip(EdgeCanvas c, double x, double y, bool bells, double u, double a)
        {
            double wind = Math.Cos(u * 7.38), at = Ease((u + .048) / .42);
            double sign = bells ? 1 : -1;
            var twig = new TwigPath(x - sign * (15 + 3 * at), y + (bells ? -2 : 8),
                                    x + sign * 3, y - (bells ? 22 : -8) + 2.38 * wind,
                                    x + sign * (14 + 2.54 * wind), y - (bells ? 6 : 11));
            twig.Grow(c, at, 1.54, a);
            twig.Leaves(c, 139, at, wind, 7, 9.5, a);
            Dust(c, x + sign * 2, y - 3, bells ? 505 : 239, 23, u, a);
            for (int j = 0; j < (bells ? 6 : 3); j++)
            {
                double t = bells ? .16 + .151 * j : .32 + .304 * j;
                double grow = Ease((u - t * .22) / .26) * Ease((at - t) / .071);
                if (grow < .01)
                    continue;
                double px = twig.X(t), py = twig.Y(t);
                double k = Seed(j + 65);
                if (bells)
                {
                    double drop = (9 + 9 * k) * grow;
                    double ox = px + (wind + Math.Sin(4 * u + .71 * j)) * 1.5;
                    double oy = py + drop;
                    c.Line(px, py, ox, oy, .76, Sage, a * grow);
                    for (int n = 1; n <= 3; n++)
                    {
                        double f = n / 3.0;
                        double xx = px + (ox - px) * f, yy = py + f * drop;
                        double angle = 1.58 + .14 * wind + (n % 2 == 0 ? .95 : -.77);
                        Bud(c, xx, yy, angle, (6.1 - n * .68) * grow, a);
                    }
                    Mote(c, ox + .63, oy + 3.54 * grow, .93, a * grow);
                }
                else
                {
                    double size = (5.41 + j * 1.62) * grow;
                    Rosette(c, px, py, j * 41 + 6, -.64 - 1.6 * k, size, grow, k, a);
                }
            }
            Dew(c, twig.X(at), twig.Y(at), 2.3 + 2.81 * (1 - at), a);
        }

        internal static void Click(Marks m, GestureKind kind, double u, double a, float scale)
        {
            if (kind == GestureKind.Click2)
            {
                MothClick(m, u, a, scale);
                return;
            }
            const int extent = 39;
            var c = Marks.Plate(extent, extent, Math.Min(4, Math.Max(2, (int)Math.Ceiling(scale))));
            if (kind == GestureKind.Click4)
                ScatterPetals(c, extent, extent, u, a);
            else if (kind == GestureKind.Click3 || kind == GestureKind.Click6)
                BranchTip(c, extent, extent, kind == GestureKind.Click6, u, a);
            else
                BudBreak(c, extent, extent, kind == GestureKind.Click5, u, a);
            m.Project(c, scale);
        }
    }
}
