// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;

namespace WispDesktop
{
    internal static partial class Blossom
    {
        static void Grain(Marks m, double x, double y, double r, double a)
        {
            if (a < .014)
                return;
            m.Light(x, y, r * 3.6, Pollen, .46 * a);
            m.Point(x, y + r * .37, .96 * r, Copper, .85 * a);
            m.Point(x, y, .82 * r, Pollen, a);
            m.Point(x - r * .22, y - r * .25, .42 * r, 0xFFFEE5, .96 * a);
        }

        // The spring moves the branch first. The bloom has a short lag
        // and loose pollen continues along the original tangent.
        static void BudBreak(Marks m, int k, double u, double a)
        {
            double sign = k == 0 ? 1 : -1;
            double lift = 1 - (1 - u) * (1 - u);
            double lean = k * .42 + .68;
            double wind = Math.Sin(3.8 * u + lean) * sign;
            double strength = Ease((u + .01) / .51);
            double x = sign * (3.46 + 10.1 * Seed(k + 33)) * lift + wind * 2;
            double y = k == 0 ? -3 - (6 + 4.8 * Seed(k + 56)) * lift : -3 + 7.81 * lift;
            double angle = (k == 0 ? -1.6 : -2.1) + sign * (.23 + lift * .75) + wind * .43;
            double open = Ease((u - .038) / .55);
            double size = (3.56 + 3.9 * strength) * (1 - .29 * Ease((u - .60) / .37));
            m.Bend(0, 0, x * .29, -4.1, x + 3 * sign, y + 4.1, x, y, 1.33, Fern, a * .82);
            m.Bend(0, -.42, x * .29, -4.45, x + 3 * sign, y + 3.73, x, y, .58, Mint, a);
            m.Petal(x * .69, y * .47, 6.64 * strength, 1.62, sign > 0 ? .06 : -3.12, a, true, .47, .62);
            m.Petal(0, 0, 5.1 * strength, 1.67, sign > 0 ? -2.61 : -.52, a, true, .22, .94);
            if (k != 0)
            {
                double h = -10.22 * strength;
                m.Bend(0, 0, 4, -1, -6, h, -4, h, .91, Fern, a);
                m.Bloom(-4, h, 4.74 * strength, open, -1.82, a, 8);
            }
            m.Bloom(x, y, size, .073 + .927 * open, angle, a, 13 + k * 37);
            double trail = a * Ease((u - .129) / .23);
            for (int i = 0; i < 3; i++)
            {
                double drift = Ease((u - .04 * i) / .76);
                double px = x - sign * (4 + 7 * drift) + Math.Sin(k + i * 1.71) * drift * 7;
                double py = y + drift * (.51 - i * 4.08);
                if (i == 1)
                    m.Petal(px, py, 4.22, 1.55, angle - 4.1 * drift, trail * .97, false, .62, .6, 1);
                else
                    Grain(m, px, py, .73 + Seed(i + k) * .48, trail);
            }
        }

        static void Moth(Marks m, double u, double a)
        {
            double rise = Ease(u / .9);
            double x = Math.Sin(u * 5) * 4, y = 1 - 16 * rise;
            double lift = .5 + .5 * Math.Cos(18 * (u - .34));
            double wing = .41 + .59 * lift;
            double span = (8 + 5 * Ease(u / .36)) * wing;
            m.Light(x, y, 12, Rose, a * .33);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                double theta = -1.64 + sign * (1.12 + .17 * Math.Sin(9 * u));
                m.Petal(x, y + 1, .81 * span, 3.29 * wing, theta + sign * .94, a, false, .38 * sign, lift, 1);
                m.Petal(x, y, span, 4.54 * wing, theta, a, false, -.37 * sign, 1 - lift, 2);
                m.Bend(x, y - 1, x - sign, y - 2, x + 1.2 * sign, y - 3.7, x + 2.4 * sign,
                       y - 4.8, .48, Copper, .9 * a);
                double px = x + span * .63 * sign, py = y - span * .27;
                m.Bend(x, y, x + span * .24 * sign, y - 1, px, py - .67, px + .8 * sign, py,
                       .43, Berry, .69 * a);
                m.Point(px, py, 1.12 * wing, Berry, .82 * a);
                Grain(m, px, py, .73 * wing, a);
                for (int j = 0; j < 3; j++)
                {
                    double f = (rise + j + .25) / 3.25;
                    Grain(m, x + (9 - j * 2) * sign * f, y + 16 * f * rise, .42 + .32 * f,
                          a * (.92 - f * .71));
                }
            }
            m.Line(x, y - 1.9, x + .24, y + 3.1, 1.03, Bark, a);
            m.Line(x - .13, y - 2.1, x + .1, y + 2.2, .72, Pollen, a);
        }

        static void ScatterPetals(Marks m, double u, double a)
        {
            double lift = .48 * u + .52 * Ease(u / .47);
            for (int i = 0; i < 6; i++)
            {
                double theta = i * 2.42 + 1.34 * lift;
                double shimmer = Math.Cos(theta * 3 - u * 4 + i * .4);
                double distance = (9 + 8 * Seed(i + 74)) * lift;
                double x = Math.Cos(theta) * distance, y = Math.Sin(theta) * distance - lift * 6;
                double r = 5.6 + 2.9 * Seed(i + 188);
                m.Petal(x, y, r, r * (.12 + .29 * Math.Abs(shimmer)), theta + 1.2 + shimmer * .41,
                        a, i == 2, .57 * shimmer, Math.Abs(shimmer), i % 3);
                Grain(m, x * .74 + 1, y * .86, .8, a * .92);
            }
            m.Light(0, 0, 10, Pollen, a * (1 - lift));
        }

        static void BranchTip(Marks m, int k, double u, double a)
        {
            double v = Ease(u / .51), sweep = Ease((u - .04) / .65);
            double sign = k == 5 ? 1 : -1;
            double x = (9 + 7 * sweep) * sign, y = k == 2 ? 3 - 8 * sweep : -13 * sweep;
            double px = -x * .87, py = k == 2 ? 4 : 1.21;
            for (int j = 0; j < 2; j++)
            {
                double dy = j * .43;
                m.Bend(px, py - dy, 2 * sign, 4 - dy, 8 * sign, -11 * v - dy, x, y - dy,
                       1.29 - j * .72, j == 0 ? Fern : Mint, a);
            }
            for (int j = 0; j < 5; j++)
            {
                double t = (j + 1) / 6.0, h = 1 - t;
                double f = Ease((u - .039 * j) / .42);
                double p = px * h * h * h + h * t * sign * (6 * h + 24 * t) + x * t * t * t;
                double q = py * h * h * h + h * t * (12 * h - 33 * t * v) + y * t * t * t;
                double angle = (j % 2 == 0 ? -1.51 : 1.16) + .87 * sign * f;
                m.Petal(p, q, (6.22 + 3 * Seed(j)) * f, 1.74 * f, angle, a, true, .47, f);
                if (j == 2 || (k == 5 && j == 0))
                    m.Bloom(p, q, (j == 2 ? 5.46 : 3.57) * f, f, angle - .68, a, k + j * 5);
            }
            m.Bloom(x, y, 2 + (k == 2 ? 3 : 4.8) * v, sweep, -1.6 + sign * .65, a, k * 31);
            Grain(m, px, py, 1.13, a);
        }

        static void Click(Marks m, int k, double u, double a)
        {
            if (k == 1)
                Moth(m, u, a);
            else if (k == 3)
                ScatterPetals(m, u, a);
            else if (k == 2 || k == 5)
                BranchTip(m, k, u, a);
            else
                BudBreak(m, k, u, a);
        }

        static void Scroll(Marks m, double u, double a)
        {
            for (int i = 0; i < 3; i++)
            {
                double t = EdgeCanvas.Unit((u - .071 * i) / .818);
                double v = .31 * t + .69 * Ease(t);
                double angle = 6.6 * v + 1.8 * i;
                double wind = Math.Sin(angle);
                double x = (i - 1) * 8.3 + wind * 6.5;
                double y = -55 + 121 * v - 5 * i;
                double curl = i % 2 == 0 ? 1 : -1;
                double tilt = Math.Abs(Math.Cos(angle * 1.09));
                double opacity = a * Ease(t / .13) * (1 - Ease((t - .83) / .17));
                double radius = i == 0 ? 12.4 : i == 1 ? 8.31 : 6.24;
                double tail = 24 + 12 * tilt;
                double length = Math.Min(y + 85, tail + 16);
                double tx = x + 5.5 * curl;
                m.Bend(x, y, x - 9 * wind, y - 18, tx + 9 * curl, y - length * .6, tx, y - length,
                       4.42, Rose, .10 * opacity);
                m.Bend(x, y, x - 9 * wind, y - 18, tx + 9 * curl, y - length * .6, tx, y - length,
                       .71, Twig, .76 * opacity);
                m.Petal(tx, y - length, 6.9, 1.84 + tilt, -1.5 + .44 * tilt, opacity * .83, i == 2,
                        curl * .37, tilt, 2);
                m.Bend(x, y, x - 8 * wind, y - 7, x + 9 * curl, y - 16, x + 5 * curl, y - tail, .67, Berry,
                       .53 * opacity);
                m.Bend(x, y, x - 7 * wind, y - 6, x + 8 * curl, y - 14, x + 4 * curl, y - tail, .55, Petal,
                       .83 * opacity);
                for (int j = 0; j < 3; j++)
                {
                    double life = (3 - j) / 3.0;
                    Grain(m, x + wind * (j + 1) + 2 * curl, y - j * 6 - 4, .82 * life + .31, life * opacity);
                }
                m.Light(x, y, 8.21, Rose, .27 * opacity);
                m.Petal(x, y, radius, radius * (.118 + .33 * tilt), 1.23 + curl * angle, opacity, false,
                        .48 * wind, tilt, i);
            }
        }

        static void Arbor(Marks m, double u, double a)
        {
            double height = 9 + 30 * Ease(u / .4);
            double breath = Math.Sin(u * Math.PI);
            double light = a * breath;
            for (int side = -1; side <= 1; side += 2)
            {
                double dy = height * side, bow = 19 * breath * breath * side;
                double root = -dy, tip = dy;
                m.Bend(0, root, bow, -.48 * dy, bow, .66 * dy, 0, tip, 1.52, Bark, .84 * light);
                m.Bend(.3, root, bow + .3, -.48 * dy, bow + .3, .66 * dy, .3, tip, .84,
                       side > 0 ? Twig : Sage, light);
                for (int j = 0; j < 7; j++)
                {
                    double t = (j + .42) / 7, r = 1 - t;
                    double px = 3 * bow * t * r;
                    double py = root * r * r * r + dy * (3 * t * r * (.66 * t - .48 * r) + t * t * t);
                    double leaf = Ease((u - .027 * j) / .28);
                    double tilt = (j % 2 == 0 ? -.52 : 1.32) + .16 * Math.Cos(u * 4 + j) + t;
                    double theta = side < 0 ? -2.57 + tilt : tilt;
                    m.Petal(px, py, (5.6 + 4.4 * Seed(j + 30)) * leaf, 2.31 * leaf, theta, light,
                            true, .34 * side, t);
                    if (j == 0 || j == 5 || j == 6)
                        m.Bloom(px, py, j == 5 ? 6.7 : 4.25, leaf, theta - .74, a * leaf, 9 + j * 17);
                    else
                        Grain(m, px, py, 1.1, light);
                }
            }
        }

        static void Cross(Marks m, double u, double a)
        {
            Arbor(m, u, a);
            // The fibres are the trajectories of earlier points in the gust.
            // Each petal bends over as the wind catches its inner surface.
            for (int i = 0; i < 4; i++)
            {
                double t = EdgeCanvas.Unit((u - .053 * i) / .79);
                double v = .39 * t + .61 * Ease(t);
                double angle = (i % 2 == 0 ? 1 : -1) * (1.3 + v * 5.9);
                double wave = Math.Sin(v * Math.PI);
                double arch = 14 - 7.4 * i;
                double x = -50 + 100 * v;
                double y = -arch * wave + 3.76 * Math.Sin(v * 6.61 + i);
                double light = a * Ease(t / .16) * (1 - Ease((t - .78) / .22));
                double length = 11.91 - 1.42 * i;
                m.Bend(x, y, x - 9, y - 5 * wave, x - 18, y + 5 * wave, x - 31 * wave, y + arch * .47, .71,
                       Petal, .58 * light);
                m.Petal(x, y, length, length * (.127 + .31 * Math.Abs(Math.Cos(angle))), angle, light, i == 3,
                        wave * .51, .47 + .46 * Math.Sin(angle), i % 3);
                if (i == 0)
                    m.Light(x, y, 9, Rose, .34 * light);
                for (int j = 1; j <= 3; j++)
                    Grain(m, x - 5 * j, y + 4 * Math.Cos(j * 1.3 + angle), .76, .91 * light * (1 - .22 * j));
            }
        }

        static void Press(Marks m, double u, double a)
        {
            double unfurl = Ease(u / .36);
            double press = Ease((u - .30) / .26), settle = 1 - Ease((u - .64) / .28);
            double shape = .49 + .51 * unfurl - .074 * press;
            double bottom = 15.1 - 3.04 * press;
            double gleam = Ease(1 - Math.Abs(u - .48) / .253);
            m.Light(0, 0, 23.6, Rose, .42 * a);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                double s = sign * shape;
                double x = s * 20.8;
                double y = sign * bottom;
                m.Bend(-x, y * .87, -s * 10, y * 1.42, s * 8, -y * 1.41, x, -y * .74, 1.41, Bark, a * .87);
                m.Bend(-x, y * .87 + .38, -s * 10, y * 1.42, s * 8, -y * 1.41, x, -y * .74, .68, Pollen,
                       a * .88);
                double turn = sign == 1 ? -.58 : 2.57;
                for (int j = 0; j < 3; j++)
                {
                    double px = s * (4.17 + j * 4.3), py = -sign * (1.37 + j * 4.71);
                    m.Petal(px, py, 12.6 - 1.4 * j, 3.15 - .44 * j,
                            turn + (j - 1) * 1.13 + sign * .24 * press, a, true, sign * .52, gleam);
                }
                double ring = sign * (26.7 - 8.32 * press);
                double gold = a * unfurl * settle;
                m.Bend(-15, ring * .65, -7, ring * 1.1, 9, ring * .69, 17, ring * .46, .65, Copper,
                       .91 * gold);
                m.Bend(-15, ring * .65 - .51, -7, ring * 1.1 - .51, 9, ring * .69 - .51, 17, ring * .46 - .51,
                       .53, Pollen, gold);
                for (int j = 0; j < 4; j++)
                {
                    double drift = Seed(j * 317 + sign);
                    double px = sign * (15.42 + 7 * drift) * shape,
                           py = -y + 5 * drift + 4.23 * Math.Sin(j * 2.24 + u * 3);
                    Grain(m, px, py, .55 + .46 * drift, a * unfurl);
                }
            }
            m.Bloom(12 * shape, 6 * shape, 6.76, unfurl, -.4, a * .93, 32);
            m.Bloom(-11 * shape, -6 * shape, 5.95, unfurl, -2.1, a, 49);
            m.Bloom(0, 0, 15.1 * shape, unfurl, 1.2 - .38 * press, a, 457);
            m.Bend(-14, -13 + 26 * press, -5, -15 + 26 * press, 10, -12 + 27 * press, 15, -19 + 26 * press,
                   .73, Pearl, .66 * a * gleam);
            m.Light(0, -8 + 16 * press, 8.3, Pollen, .52 * a * gleam);
        }

        // Pull wind-torn petals back along their arcs into a single calyx.
        static void Return(Marks m, double u, double a)
        {
            double close = Ease((u - .12) / .59);
            double tip = -3.1 - 7.32 * close;
            m.Bend(7, 19, -17, 17, -13, -4, 4, tip, 1.32, Fern, a);
            m.Bend(7, 19.25, -16.5, 17.25, -12.21, -3.3, 4, tip + .41, .68, Mint, a * .86);
            m.Petal(-6.66, 10.23, 10.92, 3.08, 1.99 + close * .49, a, true, -.41, .9);
            m.Petal(-7.29, 5.42, 12.8, 3.1, .54 - close * .34, a, true, .62, .24);
            m.Petal(2.6, 18.29, 6.76, 2.23, .74 - close * .27, a, true, .63, .81);
            m.Bend(4, tip, 7, tip + 6, 1, 7, -6.17, 6, .61, Pollen, a * (1 - close));
            for (int i = 0; i < 6; i++)
            {
                double k = Seed(i * 277);
                double t = Ease((u - .16 * k) / .58);
                double v = 1 - t;
                double turn = .72 * (i - 2.5);
                double radius = 16.1 + 14.7 * k;
                double xx = 4 + Math.Cos(turn + .93 * v) * v * radius;
                double yy = tip + v * (Math.Sin(turn + .93 * v) * 14.9 + 8.4);
                double tilt = .13 + .87 * Math.Abs(Math.Cos(v * 5 + i * .52));
                double angle = -1.27 + .37 * turn + v * (3.42 * k - 2.57);
                double size = 9.45 + 2.17 * k;
                m.Petal(xx, yy, size, size * .36 * tilt, angle, a, false, turn * .28, t, i % 3);
                if (v > .02)
                    Grain(m, xx - 3.4 * v, yy + v * 7.2, .94, a * v);
            }
            m.Petal(4, tip, 6.92, 1.92, -1.14 + close * .79, a * close, true, .57, .83);
            m.Petal(4, tip, 7.83, 1.84, -1.9 - close * .32, a * close, true, -.63, .48);
            m.Light(4, tip - 4, 14, Rose, .44 * close * a);
        }

        static void Transfer(Marks m, bool scatter, double u, double a)
        {
            double t = Ease((u - .04) / .71);
            double wind = scatter ? t : 1 - t;
            double turn = -1.66 + .71 * Math.Sin(3 * u);
            m.Bend(-11, 14, -5, 15, -9, 5, 0, 0, 1.38, Fern, a);
            m.Bend(-11, 14.31, -5, 15.3, -9, 5.36, 0, 0, .55, Mint, a);
            m.Petal(-6.19, 8.3, 11.51, 2.69, .42 - wind * .56, a, true, -.51, .71);
            m.Petal(-9.6, 13.9, 5.71, 1.54, 2.24 - .27 * wind, a, true, .21, .86);
            m.Petal(-7.88, 10.1, 8.52, 2.13, -2.29 - .62 * wind, a, true, .63, .55);
            for (int j = 0; j < 15; j++)
            {
                double r = Seed(811 * j), f = Seed(j * 31 + 7);
                double v = Ease((u - r * .14) / .67);
                double move = scatter ? v : 1 - v;
                double arc = move * (2.43 + 2.31 * r) + Tau * f;
                double d = move * (13.7 + 21 * r);
                double px = d * Math.Cos(arc) + move * (scatter ? 10 : -6);
                double py = d * .71 * Math.Sin(arc) - 4.1 - (scatter ? 14.7 : 4.6) * move;
                double visible = a * Ease(move / .25) * (.53 + .47 * f);
                if (j % 4 == 1)
                {
                    double spin = 2.8 * r + v * 6.8;
                    m.Petal(px, py, 6.36 + 2.62 * f, 1 + 2.25 * Math.Abs(Math.Cos(spin)), spin, visible,
                            false, .46 * Math.Sin(arc), r, j % 3);
                }
                else
                    Grain(m, px, py, .68 + .69 * r, visible);
                if (j % 4 == 0)
                    m.Bend(px, py, px + 3.18, py - 2.2, px + 6.5, py - 1.62, px + 7, py - 3, .52, Pollen,
                           visible * .63);
            }
            m.Bloom(0, 0, 10.2 + 2.36 * wind, .11 + .79 * wind, turn, a, 317);
            m.Light(0, -6, 10.7, Pollen, a * (1 - wind) * .37);
        }

        internal static void Gesture(Marks m, GestureKind kind, double u, double a)
        {
            if (kind >= GestureKind.Click1 && kind <= GestureKind.Click6)
                Click(m, (int)kind - (int)GestureKind.Click1, u, a);
            else if (kind == GestureKind.Scroll)
                Scroll(m, u, a);
            else if (kind == GestureKind.CrossDisplays)
                Cross(m, u, a);
            else if (kind == GestureKind.CopyHold)
            {
                double angle = -1.37 + .24 * Math.Sin(8 * u);
                m.Petal(8, -7, 7.4, 1.68, angle + .94, a, true);
                m.Petal(8, -7, 7.3, 1.88, angle - .81, a, true);
                m.Bloom(8, -9, 6.38, .37 + .22 * Math.Sin(9 * u), angle, a, 128);
                Grain(m, 10, -18 + 2 * Math.Sin(3 * u), .77, a);
            }
            else if (kind == GestureKind.Save)
                Press(m, u, a);
            else if (kind == GestureKind.Undo)
                Return(m, u, a);
            else
                Transfer(m, kind == GestureKind.Paste, u, a);
        }
    }
}
