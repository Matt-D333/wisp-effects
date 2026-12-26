// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).

using System;

namespace WispDesktop
{
    internal static partial class Blossom
    {
        // Press two gilt sprigs around a double bloom. The glint runs from
        // the base of each stem to the very last grain at its tip.
        static void Press(EdgeCanvas c, double x, double y, double u, double a)
        {
            double open = Ease(u / .39), stamp = Ease((u - .31) / .18);
            double weight = (.42 + .67 * open - .12 * stamp) * (1 - .1 * Ease((u - .63) / .29));
            double glint = Ease(1 - Math.Abs(u - .47) / .22);
            double seal = Ease((u - .085) / .28) * (1 - Ease((u - .61) / .32));
            Dust(c, x, y, 341, 36, u, a * .82);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                double s = sign * weight;
                var stem = new TwigPath(x, y, x + 12 * s, y - 3 * s, x + 21 * s, y - 14 * s);
                stem.Grow(c, open, 1.43, a);
                stem.Leaves(c, 71, open, -.68 + stamp, 5, 11.2, a);
                Bud(c, stem.X(open), stem.Y(open), stem.Angle(open) + .41, 6.78 * open, a);
                Rosette(c, x + 13.54 * s, y + 5.46 * s, sign > 0 ? 113 : 35,
                        sign > 0 ? .21 : -2.51, 6.86 * weight, open, stamp, a);

                var foil = new TwigPath(x - 23 * s, y - 3 * s, x - 14 * s, y - 36 * s, x + 9 * s, y - 18 * s);
                double px = foil.X(0), py = foil.Y(0);
                double pass = Ease((u - .13) / .51);
                for (int j = 1; j <= 29; j++)
                {
                    double t = j / 29.0, xx = foil.X(t), yy = foil.Y(t);
                    double gleam = Ease(1 - Math.Abs(t - pass) * 4.13);
                    double f = a * seal * Ease((pass + .51 - t) / .38);
                    c.Line(px, py, xx, yy, 1.12, Copper, .81 * f);
                    c.Line(px, py - .39, xx, yy - .39, .63, Pollen, f);
                    c.Line(px, py - .46, xx, yy - .46, .47, Pearl, f * gleam);
                    if (j % 4 == 0)
                    {
                        double theta = foil.Angle(t) - .61 - .49 * t;
                        double l = 2.83 + 3.4 * Math.Sin(t * 3.14);
                        Blade(c, xx, yy, theta, l, l * .21, .54, gleam, Leaf, f);
                        double dx = xx + l * Math.Cos(theta), dy = yy + l * Math.Sin(theta);
                        Mote(c, dx, dy, .71 + .62 * gleam, f);
                    }
                    px = xx;
                    py = yy;
                }
                Dew(c, foil.X(pass), foil.Y(pass), 2.9 + 3.11 * glint, seal * a);
            }
            Rosette(c, x, y, 56, -1.6 + .27 * stamp, 15.23 * weight, open, glint, a);
            Dew(c, x, y, 9.23 * glint, .84 * glint * a);
        }

        // Wind the scattered petals back down towards the exact point
        // where the stem curls shut. Each one folds into the same bud.
        static void Return(EdgeCanvas c, double x, double y, double u, double a)
        {
            double close = Ease((u - .12) / .57);
            double lean = Math.Sin(u * 6.97);
            double hx = x + 4.1 + lean * 2.13, hy = y - 3.1 - 7.32 * close;
            var lower = new TwigPath(x + 7, y + 19, x - 10, y + 17, x - 8, y + 4);
            var tip = new TwigPath(x - 8, y + 4, x - 6, y - 6 - 5 * close, hx, hy);
            lower.Grow(c, 1, 1.7, a);
            lower.Leaves(c, 87, 1, lean, 4, 12.4, a);
            tip.Grow(c, 1, 1.48, a);
            tip.Leaves(c, 158, 1, lean, 3, 9.73, a);
            for (int i = 0; i < 16; i++)
            {
                double k = Seed(i * 277), b = Seed(81 * i + 3);
                double progress = Ease((u - .13 * k) / (.52 + .098 * b));
                double v = 1 - progress;
                double turn = Tau * ((.382 * i) % 1) - 3.96 * v;
                double r = v * (19 + 14.8 * k);
                double petalX = hx + r * Math.Cos(turn), petalY = hy + r * Math.Sin(turn) * .77 - 6 * v;
                double xx = petalX, yy = petalY;
                double bright = a * Ease(v * 6);
                for (int j = 0; j < 7; j++)
                {
                    double t = (j + 1) / 7.0;
                    double old = v * (1 + .27 * t);
                    double angle = turn - .96 * t * v;
                    double px = hx + r * (1 + .27 * t) * Math.Cos(angle);
                    double py = hy + r * .77 * (1 + .27 * t) * Math.Sin(angle) - 6 * old;
                    c.Line(xx, yy, px, py, .57, i % 2 == 0 ? Pollen : Petal, bright * .64 * (1 - t * t));
                    xx = px;
                    yy = py;
                }
                if (i % 2 == 0)
                    Mote(c, petalX, petalY, .87 + .77 * k, bright);
                else
                {
                    double theta = -1.39 + (b - .5) * .93 + v * (turn + 1.39);
                    double len = (6.17 + 6.15 * k) * (1 + .19 * v);
                    Blade(c, petalX, petalY, theta,
                          len, len * (.14 + .26 * Math.Abs(Math.Cos(v * 6 + b))), k - .47, progress,
                          Pigment(i + 2), a);
                }
            }
            Blade(c, hx, hy, -1.15 + .78 * close, 8, 1.92, .57, .83, Leaf, a * close);
            Blade(c, hx, hy, -1.94 - .54 * close, 9, 2.13, -.64, .48, Leaf, a * close);
            Dew(c, hx, hy, 5.32, a * close);
        }

        // Copy gathers filaments into a closed bud. Paste reverses the
        // current and gives each petal its own downwind travel.
        static void Transfer(EdgeCanvas c, double x, double y, bool scatter, double u, double a)
        {
            double t = Ease((u - .036) / .66);
            double wind = scatter ? t : 1 - t;
            double turn = -1.66 + .71 * Math.Sin(3 * u);
            var stem = new TwigPath(x - 12, y + 16, x - 2 + 3 * wind, y + 13, x, y);
            stem.Grow(c, 1, 1.31, a);
            stem.Leaves(c, 343, 1, wind, 4, 12, a);
            for (int i = 0; i < 29; i++)
            {
                double d = Seed(811 * i), f = Seed(i * 31 + 7);
                double v = Ease((u - d * .14) / .71);
                double move = scatter ? v : 1 - v;
                double tilt = 2.43 + 2.39 * d;
                double angle = move * tilt + Tau * f;
                double r = 13.7 + 23 * d;
                double dx = scatter ? 11 : -6, dy = scatter ? -14.4 : -5;
                double px = x + move * (r * Math.Cos(angle) + dx);
                double py = y - 4.1 + move * (r * .72 * Math.Sin(angle) + dy);
                double visible = a * Ease(move / .27) * (.56 + .44 * f);
                if (i % 3 == 0)
                {
                    double mx = px, my = py;
                    for (int j = 1; j <= 9; j++)
                    {
                        double d0 = j / 9.0;
                        double p = EdgeCanvas.Unit(move + (scatter ? -1 : 1) * d0 * (.15 + .09 * f));
                        double th = p * tilt + Tau * f;
                        double xx = x + p * (r * Math.Cos(th) + dx);
                        double yy = y - 4.1 + p * (r * .72 * Math.Sin(th) + dy);
                        c.Line(mx, my, xx, yy, .61, i % 2 == 0 ? Pollen : Petal, visible * (.86 - .67 * d0));
                        mx = xx;
                        my = yy;
                    }
                }
                if (i % 4 == 1)
                    Flutter(c, px, py, 6.34 + 3.47 * f, angle - 1.3 + move * 5.83,
                            d * 4.1 + move * 6.1, Pigment(i), visible);
                else if (i % 5 == 0)
                    Dew(c, px, py, 1.31 + 2.81 * d, visible);
                else
                    Mote(c, px, py, .72 + .87 * f, visible);
            }
            Rosette(c, x, y, 317, turn, 10.74 + 1.91 * wind, .09 + .86 * wind, 1 - wind, a);
            Dew(c, x, y - 7, 5.23, a * (1 - wind));
        }

        static void Carry(EdgeCanvas c, double x, double y, double u, double a)
        {
            double angle = -1.37 + .24 * Math.Sin(8 * u);
            Blade(c, x, y, angle + 1.24, 7.2, 1.91, -.48, .64, Leaf, a);
            Blade(c, x, y, angle - 1.31, 6.4, 1.83, .45, .92, Leaf, a);
            Rosette(c, x, y, 128, angle, 7.6, .32 + .21 * Math.Sin(9 * u), .7, a);
            for (int i = 0; i < 6; i++)
            {
                double theta = Tau * (i / 6.0 + u * .71);
                Mote(c, x + 9 * Math.Cos(theta), y - 3.67 + 6.1 * Math.Sin(theta), 1.07, a);
            }
        }

        // Two saplings bend out of the way of the traveller, then close
        // up behind it. Both halves of a display crossing share the path.
        static void Cross(EdgeCanvas c, double x, double y, double u, double a)
        {
            double breath = Math.Sin(Math.PI * u);
            double rise = Ease((u + .02) / .35);
            double height = 14 + 23 * rise;
            for (int sign = -1; sign <= 1; sign += 2)
            {
                double bow = sign * (8 + 31 * breath * breath);
                var twig = new TwigPath(x, y + sign * height, x + bow, y, x, y - sign * height);
                double strength = a * (.43 + .57 * breath);
                twig.Grow(c, rise, 2, strength);
                twig.Leaves(c, 18 + 173 * sign, rise, breath, 13, 11, strength);
                for (int i = 0; i < 5; i++)
                {
                    int key = 36 + sign + i * 42;
                    double angle = sign > 0 ? -.91 : 2.64;
                    double t = .046 + .192 * i + .092 * Seed(key);
                    double f = Ease((rise - t) / .19);
                    double r = (4.16 + 3.84 * Seed(key + 1)) * f;
                    Rosette(c, twig.X(t), twig.Y(t), key, angle + .67 * t, r,
                            Ease((u - .14 * t) / .28), Seed(key + 4), a);
                }
            }
            double travel = Ease((u - .07) / .82);
            double xx = x + (travel - .5) * 111, yy = y - 8 * Math.Sin(travel * 6.283);
            double wing = .54 + .46 * Math.Sin(20 * u + 1.1);
            for (int i = 0; i < 24; i++)
            {
                double k = Seed(i + 51);
                double t = Ease((u - .277 * k) / .79);
                double px = x + (t - .5) * 116;
                double py = y + 14 * Math.Sin(6.28 * t + 4.1 * k) - 7 * k;
                double ink = a * Ease(t / .16) * (1 - Ease((t - .68) / .32));
                if (i % 4 == 1)
                    Flutter(c, px, py, 7 + 3.51 * k, i + 8 * t, i + 6.1 * t, Pigment(i), ink);
                else
                {
                    c.Line(px, py, px - 8.4 * k, py - 5 * k * Math.Cos(6.28 * t + 4.1 * k),
                           .61, Pollen, .49 * ink);
                    Mote(c, px, py, .84 + .83 * k, ink);
                }
            }
            Silkmoth(c, xx, yy, -.41 * Math.Cos(Tau * travel), 12.49, wing, .18 * Math.Sin(u * 7), a);
        }

        internal static void Gesture(Marks m, GestureKind kind, double u, double a, float scale)
        {
            int w = kind == GestureKind.CrossDisplays ? 78 : kind == GestureKind.CopyHold ? 26 : 56;
            int h = kind == GestureKind.CopyHold ? 26 : 52;
            var c = Marks.Plate(w, h, Math.Min(4, Math.Max(2, (int)Math.Ceiling(scale))));
            if (kind == GestureKind.CrossDisplays)
                Cross(c, w, h, u, a);
            else if (kind == GestureKind.CopyHold)
                Carry(c, w + 6, h - 6, u, a);
            else if (kind == GestureKind.Save)
                Press(c, w, h, u, a);
            else if (kind == GestureKind.Undo)
                Return(c, w, h, u, a);
            else
                Transfer(c, w, h, kind == GestureKind.Paste, u, a);
            m.Project(c, scale);
        }
    }
}
