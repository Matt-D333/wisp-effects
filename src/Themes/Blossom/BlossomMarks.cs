// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;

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

        // Wind pulls two fine threads outwards. The leaves trail the
        // advancing ends and separate from the thread as the breeze passes.
        internal static void Breeze(Marks m, double half, double reach, double u, double fade, bool quiet)
        {
            double strength = 1 - Ease((u - .18) / .73);
            double life = Ease(u / .22);
            int steps = Math.Max(9, Math.Min(70, (int)(half / 18)));
            for (int dir = -1; dir <= 1; dir += 2)
            {
                double x = 0, y = 0, trail = 0;
                for (int i = 1; i <= steps; i++)
                {
                    double v = i / (double)steps;
                    double px = dir * v * reach;
                    double bend = v * 25.21 - u * 11 + dir;
                    double width = strength * Ease(v / .19);
                    double py = width * (2.42 * Math.Sin(bend) + 1.12 * Math.Sin(.53 * bend));
                    double other = py - width * 4.11 * Math.Cos(.75 * bend);
                    double dx = (px - x) * .36;
                    double flow = .5 + .5 * Math.Cos(v * 6.61 - u * 9.46);
                    double a = fade * (.71 + .27 * flow);
                    m.Bend(x, y, x + dx, y, px - dx, py, px, py, 1.55, Fern, .78 * a);
                    m.Bend(x, y - .36, x + dx, y - .36, px - dx, py - .36, px, py - .36, .72, Mint, a);
                    if (!quiet)
                    {
                        m.Bend(x, trail, x + dx, trail, px - dx, other, px, other, 1.12, Berry, a * .47);
                        m.Bend(x, trail, x + dx, trail, px - dx, other, px, other, .57, Pollen, a);
                    }
                    if (i < steps && ((i & 1) == 1 || half < 360))
                    {
                        int id = dir * 411 + i * 29;
                        double d = Seed(id), k = Seed(id + 1);
                        double sign = d > .53 ? 1 : -1;
                        double angle = dir > 0 ? .17 : 2.97;
                        double roll = Math.Sin(6.78 * u + i);
                        double theta = angle + sign * (.29 + .54 * roll + .34 * k) * strength;
                        double f = a * life * (.72 + .26 * k);
                        double lift = (quiet ? 1 : 3.21) * Ease((u - .15) / .66);
                        double len = 4.3 + k * 3.67;
                        m.Petal(px - lift * dir * 4, py + lift * sign, len, (.18 + .19 * k) * len, theta,
                                f, i % 3 == 0, .63 * roll, .5 + .46 * roll, i % 3);
                        if (i % 4 == 1 && !quiet)
                        {
                            m.Petal(px, py, len * .84, 1.82, theta - sign * 1.15, f, true, -.42, .63);
                            Grain(m, px - 3.84 * dir, other, .76 + .67 * d, f);
                        }
                    }
                    if (!quiet && i % 5 == 0)
                    {
                        double glint = a * flow;
                        m.Light(px, py, 6.1, Rose, .53 * glint);
                        m.Line(px - 4.56, py + .48, px + 4.56, py - .48, .51, Pollen, glint);
                        m.Line(px + .36, py - 2.43, px - .36, py + 2.4, .51, Pearl, glint);
                        Grain(m, px, py, .95, glint);
                    }
                    x = px;
                    y = py;
                    trail = other;
                }
            }
        }

        // The line box contains only the selection. Keep the lettering clear,
        // including between closely spaced rows, and bloom at the outer tip.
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
            double span = Math.Min(14 * s, box.Width * .18);
            double start = Math.Max(left, k - span), end = Math.Min(right, k + span);
            m.Bend(start, bottom, k, bottom + 1.57 * s, k, bottom + 1.57 * s, end, bottom,
                   .72 * s, Pollen, a);
            m.Point(k, bottom + 1.16 * s, .84 * s, Copper, a);
            m.Point(k, bottom + .89 * s, .63 * s, Pearl, a);
            if (!front)
                return;
            double baseY = bottom + 1.14 * s;
            m.Bend(b, bottom, x + 1.7 * s * sign, bottom, x, baseY + 1.28 * s, x, baseY, .92 * s, Fern, a);
            double direction = sign > 0 ? .17 : 2.97;
            m.Petal(x, baseY, 7.38 * s, 1.61 * s, direction, a, true, .37, .86);
            m.Petal(x, baseY, 4.86 * s, 1.46 * s, direction + sign * .48, a, true, -.41, .52);
            m.Bloom(x, baseY, 4.06 * s, .082 + .84 * high, -1.57 + sign * .29, a, 37);
            double inward = sign * Math.Min(box.Width * .27, 13.47 * s);
            m.Bend(b, baseY, b - inward * .28, bottom + 3.91 * s, b - inward * .74, bottom,
                   b - inward, bottom, .76 * s, Sage, a);
            m.Petal(b - inward * .61, bottom + .91 * s, 4.52 * s, 1.31 * s,
                    direction + sign * 2.61, a, false, .42, .74);
            Grain(m, k, bottom, 1.04 * s, a);
            m.Petal(tail, top, 6.1 * s, 1.49 * s, sign > 0 ? -2.53 : -.61, a * .86, false, -.47, .6);
            m.Petal(tail, top, 4.7 * s, 1.25 * s, sign > 0 ? -1.88 : -1.26, a * .93, false, .31, .84);
        }

        internal static void Wake(Marks m, double x, double y, double ox, double oy, double s, int kind,
                                  double u, double a)
        {
            double drift = Math.Sin(u * 4.52 + kind);
            double xx = ox * .18 + x * .82 + u * 2.31 * drift * s;
            double yy = oy * .21 + y * .79 + u * u * 12.14 * s;
            double head = a * (1 - Ease((u - .24) / .54));
            m.Line(ox, oy, xx, yy, .91 * s, kind % 2 == 0 ? Petal : Pollen, .61 * head);
            if (kind < 2)
            {
                Grain(m, xx, yy, (kind == 0 ? .84 : 1.19) * s, a);
                if (kind == 1)
                {
                    m.Line(xx - 2.44 * s, yy + .55 * s, xx + 2.44 * s, yy - .55 * s, .51 * s, Pollen, a);
                    m.Line(xx - .37 * s, yy - 1.68 * s, xx + .37 * s, yy + 1.68 * s, .56 * s, Pearl, a);
                }
                return;
            }
            double spin = kind + u * (kind == 3 ? -4.41 : 5.12);
            double face = Math.Abs(Math.Cos(spin * 1.24));
            double l = (5.86 + 1.73 * drift) * s;
            m.Petal(xx, yy, l, (.09 + .31 * face) * l, spin, a, kind == 3, drift, face, kind % 3);
            if (kind == 4)
            {
                m.Light(xx, yy, s * 5.21, Rose, .51 * a);
                m.Petal(xx, yy, l * .69, .19 * l, spin + .92, a, false, -.47, 1);
                Grain(m, xx, yy, s * .96, a);
            }
        }

        // Secondary tendrils use the path's two displaced samples. Their
        // phase follows distance, keeping the nodes fixed through each bend.
        internal static void Sprig(Marks m, DragSegment p)
        {
            double s = p.Scale, a = p.Heat, d = p.Distance;
            double x = p.To.X, y = p.To.Y;
            double stem = 1 - Ease((p.Age - .47) / .49);
            double glint = .51 + .47 * Math.Sin(d * .132);
            m.Line(p.From.X, p.From.Y, x, y, 3.47 * s, Bark, .24 * a);
            m.Line(p.From.X, p.From.Y, x, y, 1.83 * s, Fern, .97 * a);
            m.Line(p.From.X, p.From.Y - s * .38, x, y - s * .38, .77 * s, Mint, .91 * a);
            m.Line(p.PreviousA.X, p.PreviousA.Y, p.A.X, p.A.Y, .91 * s, Berry, .61 * a);
            m.Line(p.PreviousA.X, p.PreviousA.Y - .31 * s, p.A.X, p.A.Y - .31 * s,
                   .53 * s, Petal, .87 * a);
            m.Line(p.PreviousB.X, p.PreviousB.Y, p.B.X, p.B.Y, .64 * s, Pollen, (.41 + .46 * glint) * a);
            if (p.Glint)
                Grain(m, p.B.X, p.B.Y, s * (.77 + .57 * glint), a);
            if (!p.Accent)
                return;
            int id = (int)Math.Floor(d / 27);
            double v = Seed(id + 159), k = Math.Sin(.059 * d);
            double angle = Math.Atan2(p.From.Y - y, p.From.X - x);
            double direction = k < 0 ? -1 : 1;
            double turn = angle + direction * (.78 + v * .57) * (p.Released ? .7 : 1);
            double drift = p.Released ? 4.67 * p.Age : 0;
            double px = x + Math.Cos(turn) * 6.31 * s;
            double py = y + Math.Sin(turn) * 6.31 * s;
            double f = .53 + .47 * stem;
            m.Bend(x, y, p.A.X, p.A.Y, px + s * k * 2, py + 1.22 * s, px, py, 1.18 * s, Fern, a);
            m.Line(x + .4 * s, y, px + .4 * s, py, .54 * s, Mint, .71 * a);
            m.Petal(x, y, 6.46 * s, 1.76 * s, turn - 1.81 * direction, .9 * a, true, -.48, v);
            m.Petal(px, py, (5.41 + 3.21 * v) * s * f, 2.13 * s * f, turn + .68 * k, a, true, .63 * k, .74);
            double sprout = turn - direction * 1.34;
            if (v > .52)
            {
                double size = (4.76 + v) * s * f;
                m.Bloom(px, py - drift * s, size, .24 + .73 * stem, sprout, a, id);
                m.Light(px, py, size, Pollen, .36 * a);
            }
            else
            {
                double l = 6 * s * f;
                m.Petal(px, py - drift * s, l, .43 * l, sprout + p.Age, a, false, -.36, v);
                m.Petal(px, py, l * .86, .37 * l, sprout + .66 + .22 * p.Age, a, false, .58, .88, 1);
                Grain(m, px + Math.Cos(sprout) * s * 2, py + Math.Sin(sprout) * s * 2, .91 * s, a);
            }
        }

        internal static void Landing(Marks m, CaretLanding p)
        {
            p.Glow(m, 0x8B2256, 0xF26593, 0xFFF0B9);
            while (p.Next())
            {
                if ((p.Index & 1) == 1)
                {
                    p.Spark(m);
                    continue;
                }
                double turn = Math.Atan2(p.Dy, p.Dx) + p.Phase * 2.3;
                double r = p.Scale * (3.69 - 1.48 * p.Phase);
                double midX = p.X + p.Dx * 4.17 * p.Scale;
                double midY = p.Y + p.Dy * 3.9 * p.Scale;
                m.Line(midX, midY, p.Px, p.Py, .61 * p.Scale, Pollen, .66 * p.Fade);
                m.Petal(p.Px, p.Py, r, .39 * r, turn, p.Fade, false, -.32, .87, p.Index % 3);
            }
            m.Bloom(p.X, p.Y, (1.6 + 2.24 * p.Open) * p.Scale, p.Open, -1.46, .88 * p.Amount, 49);
        }

        internal static void Flight(Marks m, double x, double y, double nx, double ny, double tail,
                                    double s, double t, double amount, bool page, bool quiet)
        {
            double angle = Math.Atan2(ny, nx);
            double a = amount * (page ? .74 : 1);
            double wind = Math.Sin(t * 4.3), lift = quiet ? .51 : 1;
            var p = new StrokePath(x, y, nx, ny, tail, page);
            double px = x, py = y;
            while (p.Next())
            {
                double arc = Math.Sin(p.U * Math.PI) * s * lift;
                p.Bend(arc * Math.Cos(p.U * 4.93 + wind) * 2.61);
                double fade = a * (1 - p.U);
                double q = arc * Math.Sin(9.83 * p.U + 2 * wind) * 4.4;
                double xx = p.X + ny * q, yy = p.Y - nx * q;
                m.Line(p.FromX, p.FromY, p.X, p.Y, 2.9 * s, Berry, fade * .51);
                m.Line(p.FromX, p.FromY, p.X, p.Y, 1.13 * s, p.Index < 4 ? Pearl : Petal, fade);
                m.Line(px, py, xx, yy, 1.26 * s, Fern, fade * .77);
                m.Line(px, py, xx, yy, .67 * s, Mint, fade);
                if (p.Index % (page ? 5 : 4) == 2)
                {
                    Grain(m, p.X, p.Y, .93 * s, fade);
                    if (!quiet && tail > 12 * s)
                        m.Petal(xx, yy, (4.4 - 1.19 * p.U) * s, 1.3 * s, angle + 2.37 + .83 * wind, fade);
                }
                px = xx;
                py = yy;
            }
            double turn = angle + Math.PI + .49 * wind;
            m.Light(x, y, 7.7 * s, Rose, a * .69);
            m.Petal(x, y, 7.16 * s, 2.41 * s, turn, a, false, -.52, .81);
            m.Petal(x, y, 4.7 * s, 1.43 * s, turn - 1.11, a, true, .32, .88);
            if (!quiet)
                m.Petal(x, y, 5.12 * s, 1.73 * s, turn + .71, a, false, .38, .92, 1);
            Grain(m, x, y, 1.21 * s, a);
        }
    }
}
