// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;

namespace WispDesktop
{
    internal static partial class Glitch
    {
        // The caret supplies a cell, never the character. A short sampling
        // pulse runs down its outside edge. Deletion tears the pulse into
        // drifting pieces. Each piece retains its glyph until it fades.
        internal static void Letter(Marks m, double x, double y, double w, double h, int salt, bool writing,
                                    double u, double a, double reach)
        {
            double step = h / 22;
            double close = Ease(u / .64), delta = writing ? 1 - close : Ease(u / .86);
            double lip = writing ? x + .47 * w : x;
            double scan = y + h * (writing ? -.406 + close * .8 : .31 - .81 * Ease(u / .79));
            double width = writing ? Math.Min(w * .32, h * .18) : Math.Min(w * .8, h * .38);
            double hit = a * (1 - Ease((u - .20) / .55));
            double burst = Ease(1 - Math.Abs(u - .29) / .36);
            m.Light(lip, scan, h * .48, Green, hit * .67);
            m.Line(lip - width, scan + .48 * step, lip + 2 * step, scan + .48 * step, step * 1.48, Grid,
                   hit * .7);
            m.Line(lip - width, scan, lip + 2 * step, scan, .76 * step, Plasma, hit);
            m.Line(lip - step, scan, lip + 2 * step, scan, 1.12 * step, Flash, hit);
            if (writing)
            {
                double bright = a * Ease((u - .073) / .25) * (1 - Ease((u - .45) / .37));
                m.Line(x - w * .47, y + h * .42, lip, y + h * .42, step * 1.42, Pool, bright);
                m.Line(x - w * .29, y + h * .406, lip, y + h * .406, step * .89, Mint, bright);
                m.Light(lip, y + h * .42, h * .21, Mint, .65 * bright);
                m.Line(lip, scan, lip, y - h * .40, .63 * step, Green, bright * .66);
            }
            for (int i = 0; i < (writing ? 7 : 11); i++)
            {
                int k = salt + i * 47;
                double b = Marks.Rand(k), r = Marks.Rand(k + 1);
                double dir = writing ? (i % 4 == 0 ? -1 : 1) : (b < .45 ? -1 : 1);
                double pos = (i % 7 - 3) * .108;
                double slip = delta * h * (writing ? .19 + .46 * b : .17 + 1.12 * r) * reach;
                double xx = x + dir * (slip + w * (writing ? .6 : .19));
                double yy = y + h * (pos + (writing ? .16 : .29 - 1.61 * b) * delta * reach);
                double size = step * (.64 + .58 * r);
                double f = a * (.53 + .47 * r) * (writing ? .42 + .58 * delta : 1 - .13 * delta);
                int hue = i % 4 == 2 ? Plasma : Mint;
                if (i % 4 == 1 && h >= 11)
                {
                    m.Symbol(xx, yy, .86 * size, k, hue, f);
                    m.Light(xx, yy, 5.37 * size, hue, f * .47);
                }
                else
                {
                    double px = xx + dir * size * (.5 + 3.4 * b * delta);
                    m.Line(xx, yy, px, yy, 3.41 * size, hue, f * .15);
                    m.Line(xx, yy + .52 * size, px, yy + .52 * size, 1.54 * size, Grid, f * .91);
                    m.Line(xx, yy, px, yy, .89 * size, hue, f);
                    if ((!writing || i == 2) && i % 3 == 2)
                    {
                        double tx = px + dir * size * (.74 + burst * 1.58);
                        m.Line(px, yy, tx, yy + (tx - px) * .64, .6 * size, Plasma, f);
                        m.Point(tx, yy + (tx - px) * .64, .61 * size, Flash, f * burst);
                    }
                    if (i % 3 == 0)
                        m.Line(px + .43 * size, yy - size, px + size, yy - size, .7 * size,
                               i == 0 ? Shift : Flash, f);
                }
            }
        }

        internal static void Seam(Marks m, double half, double reach, double u, double fade)
        {
            double drift = 1 - Ease((u - .065) / .65);
            int count = Math.Min(64, Math.Max(9, (int)(half / 27)));
            double gap = 2 * reach / count;
            for (int i = 0; i < count; i++)
            {
                double start = i * gap - reach, r = Marks.Rand(79 * i);
                double offset = drift * (r - .5) * 10;
                double corner = Math.Min(5, gap * .22);
                double x = start + corner, right = start + gap - corner;
                double f = fade * (.58 + .40 * Marks.Rand(37 + i));
                int hue = i % 3 == 0 ? Plasma : Mint;
                Wire(m, start, 0, x, offset, hue, f);
                m.Line(x, offset, right, offset, 3.3, hue, f * .13);
                Wire(m, x, offset, right, offset, hue, f);
                Wire(m, right, offset, start + gap, 0, hue, f);
                if (drift > .01 && gap > 9)
                {
                    double echo = offset + (r > .52 ? -2.7 : 2.7) * drift;
                    m.Line(x, echo, right - gap * .18, echo, .8, Pool, f * drift * .85);
                    m.Line(right - gap * .17, echo, right, echo, .6, Shift, f * drift);
                    if (r > .56)
                        m.Symbol(right - 1, offset, .96, i * 71, Plasma, f * drift);
                }
            }
            double spot = reach * (1 - Ease(u / .92));
            for (int side = -1; side <= 1; side += 2)
                Pin(m, spot * side, 0, 1.55, Plasma, .84 * fade);
        }

        internal static void Select(Marks m, Rectangle box, double k, double a, double s, int sign, bool lead)
        {
            double left = box.Left, right = box.Right, bottom = box.Bottom, top = box.Top;
            double span = Math.Min(8 * s, box.Width * .24), height = Math.Min(5 * s, box.Height * .27);
            foreach (int side in Ends)
            {
                double x = side < 0 ? left - s : right + s;
                double end = x - side * span;
                int hue = side < 0 ? Plasma : Mint;
                m.Line(x, top + s, x, bottom - s, 1.37 * s, Grid, a * .78);
                m.Line(x, top + s, x, bottom - s, .68 * s, hue, a * .93);
                for (int v = -1; v <= 1; v += 2)
                {
                    double y = v < 0 ? top : bottom;
                    double elbow = x + 2 * side * s;
                    m.Line(x, y - v * height, elbow, y - v * 2 * s, .84 * s, Pool, .91 * a);
                    m.Line(elbow, y - v * 2 * s, x, y, .68 * s, hue, a);
                    m.Line(x, y, end, y, 1.04 * s, hue, .92 * a);
                    m.Point(end, y, .9 * s, Flash, a);
                }
                if (lead && sign == side && s >= .77)
                    // Stay below the baseline, clear of the next unselected letter.
                    m.Symbol(x + side * 1.23 * s, bottom + 1.48 * s, .79 * s, 317, hue, a);
            }
            m.Line(left, top, right, top, .62 * s, Pool, .7 * a);
            m.Line(left, bottom + .69 * s, right, bottom + .69 * s, 1.07 * s, Grid, .63 * a);
            m.Line(left, bottom, right, bottom, .8 * s, Mint, .73 * a);
            if (lead)
                Pin(m, k, bottom, .8 * s, Plasma, a * .87);
        }

        static readonly int[] Ends = { -1, 1 };

        internal static void Follow(Marks m, double x, double y, double xx, double yy, double nx, double ny,
                                    double s, double fade, int k, bool page)
        {
            int tint = (k / 3) % 2 == 0 ? Plasma : Green;
            m.Line(x + .43 * s, y + .43 * s, xx + .43 * s, yy + .43 * s, s * 1.88, Grid, fade * .71);
            m.Line(x, y, xx, yy, .94 * s, tint, fade);
            if (k % 3 == 1)
            {
                double d = s * (page ? 2.33 : 1.67) * (k % 2 == 0 ? -1 : 1);
                m.Line(x - ny * d, y + nx * d, xx - ny * d, yy + nx * d, s * .65, Mint, .82 * fade);
                if (page && k % 2 == 0)
                    m.Symbol(xx + ny * 3.3 * s, yy - nx * 3.3 * s, .93 * s, k, Plasma, fade);
            }
        }

        internal static void Probe(Marks m, double x, double y, double nx, double ny, double s, double a)
        {
            m.Line(x - s * 3 * nx, y - s * 3 * ny, x + s * 2 * nx, y + s * 2 * ny, 2.21 * s, Grid, .70 * a);
            m.Line(x - s * 3 * nx, y - s * 3 * ny, x + s * 2 * nx, y + s * 2 * ny, 1.18 * s, Mint, a);
            m.Line(x - s * 2 * ny, y + s * 2 * nx, x + s * 2 * ny, y - s * 2 * nx, .74 * s, Flash, a);
            m.Point(x, y, .92 * s, 0xF1FFFB, a);
        }

        internal static void Wake(Marks m, double x, double y, double ox, double oy, double s, int kind,
                                  double u, double a)
        {
            double xx = ox + (x - ox) * u * .48;
            double yy = oy + (y - oy) * u * .48;
            double dist = (1 + kind * .6) * s;
            int hue = kind <= 1 ? Mint : Plasma;
            m.Line(xx - dist, yy + .47 * s, xx + .46 * s, yy + .47 * s, s * 1.46, Grid, a * .86);
            m.Line(xx - dist, yy, xx + .46 * s, yy, s * .9, hue, a);
            if (kind > 1)
            {
                m.Line(xx + s, yy, xx + 2.6 * s, yy - 1.7 * s, .71 * s, hue, a * .7);
                if (kind == 4)
                    m.Symbol(xx + 3 * s, yy - 1.7 * s, s * .84, 317, hue, a);
                else
                    Pin(m, xx, yy, .91 * s, hue, .95 * a);
            }
        }

        internal static void Ribbon(Marks m, PointF p, PointF q, double s, double d, double age, double a,
                                    bool accent, bool up)
        {
            double x = p.X, y = p.Y, dx = q.X - x, dy = q.Y - y;
            double unit = Math.Max(.01, Math.Sqrt(dx * dx + dy * dy));
            double nx = -dy / unit, ny = dx / unit;
            double k = s * (2.30 + Math.Sin(d * .083 + age * 4));
            double drift = Math.Sin(.12 * d - 4 * age) * s;
            m.Line(x, y, q.X, q.Y, 6.28 * s, Green, a * .115);
            m.Line(x, y, q.X, q.Y, 3.62 * s, Pool, a * .39);
            m.Line(x + s * .33, y + s * .66, q.X + s * .33, q.Y + s * .66, 1.68 * s, Grid, a * .86);
            m.Line(x, y, q.X, q.Y, .83 * s, Mint, a);
            m.Line(x + nx * k, y + ny * k, q.X + nx * k, q.Y + ny * k, .78 * s, Plasma, a * .74);
            double jolt = Ease((Math.Sin(.156 * d - .8 * age) - .16) / .84);
            if (jolt > .01)
                m.Line(x - 3 * nx * s, y - 3 * ny * s, q.X - 3 * nx * s, q.Y - 3 * ny * s, .76 * s, Plasma,
                       a * .72 * jolt);
            if (accent)
            {
                double sx = x - 3.4 * nx * s, sy = y - 3.4 * ny * s;
                double offset = s * (up ? 10.72 : 8.02) + drift;
                double ax = sx + offset * nx, ay = sy + offset * ny;
                m.Line(x, y, sx, sy, .69 * s, Green, a);
                m.Line(sx, sy, sx + ny * 4 * s, sy - nx * 4 * s, .74 * s, Green, a * .9);
                if (Marks.Rand((int)(d * .06)) > .48)
                    m.Symbol(ax, ay, s * .93, (int)d, Mint, .82 * a);
                else
                    Pin(m, sx, sy, 1.07 * s, Plasma, .94 * a);
            }
        }

        // A layered die and branching traces. Only the band of light travels.
        internal static void Inlay(Marks m, double reach, double time, double a, bool quiet)
        {
            double t = quiet ? .21 : time * .078;
            double phase = .5 - .5 * Math.Cos(2 * Math.PI * t);
            double cursor = 10 + (reach - 10) * phase;
            double span = Math.Min(1, reach / 38);
            int n = Math.Max(1, (int)((reach - 8) / 26));
            double step = (reach - 9) / n;
            foreach (int sign in Ends)
            {
                double root = sign * 9;
                m.Light(root, 0, 8 * span, Green, .56 * a);
                Wire(m, root, 0, sign * reach, 0, Mint, a * .66);
                Wire(m, root, 2, sign * (9 + 2.7 * span), 2, Plasma, a);
                if (reach < 23)
                    continue;
                for (int i = 0; i < n; i++)
                {
                    int seed = 41 * i + 13;
                    double x = 9 + i * step;
                    double r = Marks.Rand(seed);
                    double end = x + step * (.74 + .18 * r);
                    double f = a * (1 - .55 * i / n);
                    double power = Ease(1 - Math.Abs(x + .47 * step - cursor) / 36);
                    int hue = i % 3 == 0 ? Mint : Plasma;
                    double dir = i % 2 == 0 ? 1 : -1;
                    double rise = (4.7 + 3.4 * r) * span;
                    double lift = (2.1 + 2.3 * Marks.Rand(seed + 17)) * span;
                    double elbow = x + rise;
                    Wire(m, sign * x, 2 * dir, sign * elbow, (2 + rise) * dir, hue, f * .84);
                    Wire(m, sign * elbow, (2 + rise) * dir, sign * end, (2 + rise) * dir, hue, f * .82);
                    m.Line(sign * x, 0, sign * elbow, rise * dir, .64, Green, .77 * f);
                    m.Line(sign * elbow, rise * dir, sign * (end - 3.6), rise * dir, .52, Flash, .74 * f);
                    m.Block(sign * end - 1, (2 + rise) * dir - 1, 2, 2, Pool, f);
                    m.Block(sign * end - 1, (2 + rise) * dir - 1, 1, 1, Flash, f);
                    double mid = x + .44 * step;
                    Wire(m, sign * (x + 2), -lift * dir, sign * mid, -lift * dir, Plasma, .83 * f);
                    Wire(m, sign * mid, -lift * dir, sign * (mid + lift), 0, Plasma, .83 * f);
                    m.Line(sign * (x + 2), -lift * dir, sign * mid, -lift * dir, 3.4, Mint, .18 * power * f);
                    if (step > 18)
                        m.Symbol(sign * (end - 2.8), -6.8 * dir, 1.19, seed + 37 * sign, Shift, .94 * f);
                    for (int k = 0; k < 3; k++)
                    {
                        double bit = mid + .03 * step + 2 * k;
                        m.Line(sign * bit, dir * 1.7, sign * (bit + 1), dir * 3.3, .74,
                               k == 2 ? Plasma : Mint, f * (.67 + .32 * power));
                    }
                    Pin(m, sign * end, dir * (2 + rise), .76 + .24 * power, hue, f * (.45 + .55 * power));
                }
                Pin(m, sign * cursor, 0, 1.14, Plasma, a);
            }
            Packet(m, 0, 0, .92 + .39 * span, .46, a);
        }

        internal static void Screen(Marks m)
        {
            m.Light(19, 19, 9, Green, .41);
            m.Symbol(19, 19, 1.88, 317, Flash, 1);
            for (int i = 0; i < 6; i++)
            {
                double x = 32 + i * 27.3;
                int hue = i % 3 == 1 ? Plasma : Mint;
                double step = 4 + 6 * Marks.Rand(11 * i);
                m.Line(x, 4, x + step, 4, .68, hue, .62);
                m.Line(x + step, 4, x + step + 3, 7, .68, hue, .58);
                m.Line(x + step + 3, 7, x + 20, 7, .61, hue, .46);
                m.Line(x + 3, 70, x + 21, 70, .71, hue, .37);
                m.Point(x + 21, 70, .75, Plasma, .87);
            }
            Pin(m, 116, 46, .99, Mint, .92);
        }
    }
}
