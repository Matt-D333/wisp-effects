// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;

namespace WispDesktop
{
    internal static partial class Blossom
    {
        // The writing gesture starts on the baseline, outside the letter.
        // Erasing folds the same little fan and catches it in a rising draught.
        internal static void Letter(Marks m, double x, double y, double w, double h, int salt, bool writing,
                                    double u, double a, double reach)
        {
            double rise = Ease(u / .87), open = writing ? Ease((u + .064) / .53) : 1 - Ease((u - .064) / .74);
            double scale = h / 23;
            double px = x + w * (writing ? .51 : .26);
            double py = y + .37 * h;
            double wind = Math.Sin(salt * 3.6 + u * 4.1);
            double throwY = h * reach * rise;
            if (writing)
            {
                double stroke = Ease(u / .39);
                double left = px - w * (.12 + .87 * stroke);
                double spring = scale * (1.13 + 1.18 * wind);
                m.Bend(left, py + scale, px - w * .56, py + spring, px + w * .05, py + spring, px,
                       py - 2 * scale, 1.43 * scale, Fern, .86 * a);
                m.Bend(left, py + .79 * scale, px - w * .56, py + spring, px + w * .05, py + spring, px,
                       py - 2 * scale, .56 * scale, Mint, .92 * a);
                m.Light(px, py, h * .39, Rose, .42 * a);
                double leaf = h * .31 * open * reach;
                m.Petal(px - .16 * w, py, leaf, .26 * leaf, -2.79 - .23 * wind, .88 * a, true, -.4, .77);
            }
            else
            {
                double trace = a * (1 - Ease((u - .14) / .48));
                double dx = h * (.28 + rise * .18) * reach;
                m.Light(px, py - .12 * h, h * .49, Rose, .39 * trace);
                m.Bend(px - dx, py, px, py + 2.6 * scale, px + 4 * scale, py - 1.41 * scale, px + dx,
                       py - throwY * .42, 1.23 * scale, Berry, .79 * trace);
                m.Bend(px - dx, py, px, py + 2.2 * scale, px + 4 * scale, py - 1.78 * scale, px + dx,
                       py - throwY * .42, .52 * scale, Pollen, .83 * trace);
                Grain(m, px + dx * (1 - 2.96 * rise), py, scale * 1.13, trace);
            }
            for (int j = 0; j < (writing ? 3 : 5); j++)
            {
                int k = salt + 113 * j;
                double r = Seed(k), v = Seed(k + 4);
                double t = writing ? open : 1 - Ease((u - .12 * r) / .8);
                double flight = writing ? rise * .26 : rise;
                double turn = writing ? -.98 + .26 * wind + (j - 1) * .86 * open
                                      : -1.62 + (j - 2) * .73 * t + (r - .48) * 9.8 * flight;
                double dx = writing ? .122 * throwY : .61 * throwY * Math.Sin(4.73 * rise + j * 2.33);
                double xx = px + dx + (writing ? 0 : throwY * (v - .53) * 1.14);
                double yy = py - (writing ? .28 * throwY : throwY * (.72 + 1.15 * r));
                double size = h * (.18 + .22 * r) * reach * (.78 + .22 * open);
                double face =
                    writing ? .41 + .59 * t : .18 + .82 * Math.Abs(Math.Cos(6.6 * flight + r * 2.2));
                double width = size * (.27 + .14 * v) * face;
                double tipX = xx + .81 * size * Math.Cos(turn), tipY = yy + .81 * size * Math.Sin(turn);
                m.Line(xx, yy, tipX, tipY, 1.51 * width, Berry, .57 * a);
                m.Petal(xx, yy, size, width, turn, a, false, .58 * wind + .09, r, j % 3);
                if (j == 0 || j == 2)
                {
                    double dotX = xx + h * (.059 + .15 * v) * Math.Cos(turn);
                    double dotY = yy - h * (.13 + .16 * r) * rise;
                    Grain(m, dotX, dotY, (writing ? .91 : 1.06) * scale, a * t);
                }
            }
            if (writing)
                Grain(m, px, py - scale, .92 * scale, a);
        }

        // A loose spray with a stretched, bowed spine. Count is based on
        // the full width, so no new leaf jumps in as the gust crosses it.
        internal static void Breeze(Marks m, double half, double reach, double u, double fade)
        {
            int count = Math.Max(8, Math.Min(36, (int)(half / 37)));
            double strength = 1 - Ease((u - .15) / .67);
            double last = -reach, baseY = 0;
            for (int j = 0; j < count; j++)
            {
                double v = (j + 1) / (double)count;
                double x = (2 * v - 1) * reach;
                double amp = 2.48 * strength;
                double y = amp * Math.Sin(18 * v - 7.6 * u);
                double dx = (x - last) * .37;
                m.Bend(last, baseY, last + dx, baseY, x - dx, y, x, y, 1.29, Fern, .72 * fade);
                m.Bend(last, baseY - .38, last + dx, baseY - .38, x - dx, y - .38, x, y - .38, .63, Mint,
                       .87 * fade);
                double t = Seed(317 + j * 7);
                double side = t > .53 ? 1 : -1;
                double angle = side * (.24 + .64 * t + .28 * Math.Sin(.84 * j - 6 * u)) * strength;
                double f = fade * (.73 + .27 * t) * (1 - Ease((v - .92) / .08));
                m.Petal(x, y, 6 + 4 * t, 1.41 + 1.23 * t, angle, f, j % 4 == 0, .44 * side, t, j % 3);
                if (j % 3 == 1)
                    Grain(m, x - 4, y - side * 3.54 * strength, .86, f);
                if (j % 4 == 0)
                    m.Petal(x - 5, y, 5.23, 1.93, -angle, f * .96, false, -.36, .7);
                last = x;
                baseY = y;
            }
        }

        internal static void Select(Marks m, Rectangle box, double k, double age, double a, double s,
                                    int sign, bool front)
        {
            double left = box.Left, right = box.Right, top = box.Top, bottom = box.Bottom;
            double high = Ease((age + .04) / .36);
            double b = sign < 0 ? left : right;
            double tail = sign < 0 ? right : left;
            double x = b + sign * 2.36 * s;
            m.Line(left, bottom + .29 * s, right, bottom + .29 * s, 1.42 * s, Fern, .84 * a);
            m.Line(left, bottom, right, bottom, .68 * s, Mint, .93 * a);
            m.Line(left, top, right, top, .97 * s, Berry, .77 * a);
            m.Line(left, top - .31 * s, right, top - .31 * s, .66 * s, Petal, .77 * a);
            m.Bend(tail, bottom, tail - 3.2 * s * sign, bottom - .2 * s, tail - 1.5 * s * sign, top, tail,
                   top, .79 * s, Fern, .78 * a);
            m.Bend(b, top, x, top, b - sign * s, bottom - 1.5 * s, b, bottom, .84 * s, Sage, .96 * a);
            if (!front)
                return;
            double baseY = bottom + .89 * s;
            m.Bend(b, bottom, x + 1.7 * s * sign, bottom, x, baseY + 1.28 * s, x, baseY, .92 * s, Fern, a);
            m.Petal(x, baseY, 5.75 * s, 1.56 * s, sign > 0 ? .16 : 2.98, a, true, .37, .86);
            m.Petal(x, baseY, 4.35 * s, 1.36 * s, sign > 0 ? .55 : 2.59, a, true, -.41, .52);
            m.Bloom(x, baseY, 3.43 * s, .082 + .78 * high, -1.57 + sign * .29, a, 37);
            Grain(m, k, bottom, 1.03 * s, a);
            m.Petal(tail, top, 5.4 * s, 1.32 * s, sign > 0 ? -2.53 : -.61, a * .86, false, -.47, .6);
        }

        internal static void Wake(Marks m, double x, double y, double ox, double oy, double s, int kind,
                                  double u, double a)
        {
            double xx = ox * .3 + x * .7;
            double yy = oy * .32 + y * .68 + u * 7 * s;
            if (kind >= 2)
            {
                double angle = kind + 4.3 * u;
                m.Petal(xx, yy, 5.43 * s, (.49 + 1.52 * Math.Abs(Math.Sin(angle))) * s, angle, a, kind == 3,
                        Math.Sin(angle), .93, kind % 3);
                if (kind == 4)
                    Grain(m, xx + 1.3 * s, yy + 1.83 * s, s * .78, a);
            }
            else
            {
                m.Point(xx, yy + .26 * s, .96 * s, Berry, .76 * a);
                m.Point(xx, yy, .67 * s, kind == 1 ? Pollen : Petal, a);
                if (kind == 1)
                    m.Light(xx, yy, 3.17 * s, Pollen, .63 * a);
            }
        }

        internal static void Sprig(Marks m, PointF p, PointF q, double s, double d, double age, double a,
                                   bool accent, bool up)
        {
            double x = p.X, y = p.Y, angle = Math.Atan2(p.Y - q.Y, p.X - q.X);
            double stem = 1 - Ease((age - .47) / .49);
            m.Line(x, y, q.X, q.Y, 3.5 * s, Bark, .17 * a);
            m.Line(x, y, q.X, q.Y, 1.81 * s, Fern, .97 * a);
            m.Line(x, y - s * .38, q.X, q.Y - s * .38, .72 * s, Mint, .85 * a);
            if (!accent)
                return;
            double id = Math.Floor(d / 27);
            double v = Seed((int)id + 159);
            double k = Math.Sin(.059 * d);
            double turn = angle + (k < 0 ? -1 : 1) * (.74 + v * .58) * (up ? .6 : 1);
            double lift = up ? 3.9 * age : 0;
            double px = q.X + Math.Cos(turn) * 4.35 * s;
            double py = q.Y + Math.Sin(turn) * 4.35 * s;
            m.Line(q.X, q.Y, px, py, 1.02 * s, Fern, .86 * a);
            m.Line(q.X + .4 * s, q.Y, px + .4 * s, py, .68 * s, Mint, .93 * a);
            double f = .52 + .48 * stem;
            m.Petal(q.X, q.Y, 4.77 * s, 1.46 * s, turn - 1.91 * k, .9 * a, true, -.48, v);
            m.Petal(px, py, (5.32 + 3.13 * v) * s * f, 2.13 * s * f, turn + .4 * k, a, true, .63 * k, .74);
            double sprout = turn - (k < 0 ? 1 : -1) * 1.42;
            if (v > .71)
            {
                double size = (3.82 + v) * s * f;
                m.Bloom(px + Math.Cos(sprout) * 1.3 * s, py + Math.Sin(sprout) * 1.3 * s, size,
                        .28 + .56 * stem, sprout, a, (int)id);
            }
            else
            {
                m.Petal(px, py - lift * s, 5.6 * s, 2.15 * s, sprout + age * 1.2, a, false, -.36, v);
                Grain(m, px + Math.Cos(sprout) * s * 2, py + Math.Sin(sprout) * s * 2, .81 * s, a);
            }
        }

        internal static void Probe(Marks m, double x, double y, double angle, double t, double s, double a)
        {
            double turn = angle + Math.PI + .52 * Math.Sin(t * 4);
            m.Petal(x, y, 6.31 * s, 2.35 * s, turn, a, false, -.52, .81);
            m.Petal(x, y, 4.5 * s, 1.38 * s, turn - 1.1, a, true, .32, .88);
            Grain(m, x, y, 1.13 * s, a);
        }

        static double HeightAt(double f)
        {
            return 3 * f * (1 - f) * (12 - 28 * f) + 2 * f * f * f;
        }

        internal static void Inlay(Marks m, double reach, double time, double a, bool quiet)
        {
            int count = Math.Max(1, (int)(reach / 25));
            double t = quiet ? 0 : .77 * time;
            for (int sign = -1; sign <= 1; sign += 2)
            {
                double x = sign * reach;
                m.Bend(0, 0, x * .34, 12, x * .64, -16, x, 2, 1.58, Bark, .86 * a);
                m.Bend(0, .36, x * .34, 12.36, x * .64, -15.64, x, 2.36, .64, Pollen, .85 * a);
                for (int j = 0; j < count; j++)
                {
                    int seed = (sign + 7) * 11 + j * 31;
                    double r = Seed(seed);
                    double v = (j + .39 + .19 * r) / count;
                    double px = x * v, py = HeightAt(v);
                    double k = j % 2 == 0 ? -1 : 1;
                    double wind = .068 * Math.Sin(t + px * .036);
                    double angle = (sign > 0 ? 0 : Math.PI) + k * sign * (.73 + .27 * r) + wind;
                    double dx = Math.Min(6 + 4 * r, Math.Max(0, reach * (1 - v) - 5));
                    double xx = px + sign * dx, yy = py + k * (4.6 + 2.74 * r);
                    double fade = a * (1 - .26 * v);
                    m.Bend(px, py, px + sign * dx * .6, py, xx - sign * dx * .6, yy, xx, yy, .88, Fern, fade);
                    m.Bend(px, py - .34, px + sign * dx * .61, py - .4, xx - sign * dx * .5, yy, xx, yy,
                           .51, Pollen, .77 * fade);
                    m.Petal(px, py, 6.14 + 4.6 * r, 2.29, angle + sign * k * .42, fade, true, k * .46, .64);
                    m.Petal(px, py, 6.51, 1.9, angle - sign * k * 1.61, fade, true, -k * .53, .93);
                    if (j % 3 == 1 || (count == 1 && reach >= 28))
                    {
                        m.Light(xx, yy, 8, Rose, .29 * fade);
                        m.Bloom(xx, yy, 4.41 + r, .86, angle, fade, seed);
                        m.Petal(xx + sign * 1.6, yy, 4, 1.6, angle * .58, fade, true, .45, .5);
                    }
                    else
                    {
                        m.Petal(xx, yy, 5.7, 2.66, angle * .91 + wind, fade, false, -.36, .84, j % 3);
                        m.Petal(xx, yy, 4.31, 1.82, angle - sign * k * .85, fade, false, .73, .75);
                    }
                    if (reach > 24)
                        Grain(m, px - sign * 5.6, py - 4.12 * k, .87 + .24 * r, fade);
                }
            }
            m.Light(0, 0, 14, Rose, a * .69);
            m.Bloom(0, 0, Math.Min(9.77, reach * .61), .93, -1.27, a, 26);
        }

        internal static void Screen(Marks m)
        {
            m.Petal(18, 22, 8.83, 2.44, -.22, .98, true, .32, .96);
            m.Petal(18, 22, 7.24, 2.12, -2.46, .92, true, -.32, .52);
            m.Bloom(19, 19, 6.61, .74, -1.21, .97, 79);
            m.Bloom(116, 46, 4.82, .96, 1.34, .95, 53);
        }
    }
}
