// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;

namespace WispDesktop
{
    internal static partial class Warlord
    {
        const int Iron = 0x322930, Black = 0x411B16, Rust = 0x9F3817, Brass = 0xB36735;
        const int Lava = 0xFF5B0E, Gold = 0xFFB235, Ivory = 0xFFF6D4;

        static double Ease(double t)
        {
            return Marks.Smooth(t);
        }

        // Torn scale from the forge. Half dark metal, half newly exposed
        // hot edge. A spark in flight has a long fine tail and a white nose.
        static void Flake(Marks m, double x, double y, double angle, double r, double a, double heat = 1)
        {
            if (a < .01 || r < .09)
                return;
            double dx = r * Math.Cos(angle), dy = r * Math.Sin(angle);
            if (heat > .31)
                m.Light(x, y, 2.86 * r, Lava, .54 * a * heat);
            m.Facet(x - 1.56 * dx, y - 1.56 * dy, x + .87 * dx, y + .87 * dy, x - dy * .61, y + dx * .61,
                    Iron, .81 * a);
            m.Facet(x - dx, y - dy, x + dx, y + dy, x + dx * .34 + dy * .51, y + dy * .34 - dx * .51,
                    heat > .61 ? Lava : Brass, a);
            m.Line(x - .9 * dx, y - .9 * dy, x + .79 * dx, y + .79 * dy, .21 + .49 * r, Rust, .86 * a);
            m.Line(x - .25 * dx, y - .25 * dy, x + .79 * dx, y + .79 * dy, .22 + .39 * r, Gold, a * heat);
            if (r > 1.14)
                m.Line(x + .28 * dx, y + .28 * dy, x + .72 * dx, y + .72 * dy, .16 + .21 * r, Ivory,
                       a * heat);
        }

        // Ignition runs along the baseline and curls just beyond the
        // letter. On removal, cooler flakes rise through a ribbon of ash.
        internal static void Letter(Marks m, double x, double y, double w, double h, int salt, bool writing,
                                    double u, double a, double reach)
        {
            double s = h / 22;
            double rise = Ease(u / .94), lip = x + .43 * w, baseY = y + h * .407;
            double hot = 1 - Ease((u - .23) / .6), blaze = a * hot;
            double lean = Marks.Rand(salt + 13) - .5;
            if (writing)
            {
                double end = lip - (1 - Ease(u / .3)) * w * .84;
                m.Light(end, baseY - h * .1, h * .44, Lava, .64 * blaze);
                m.Line(x - .39 * w, baseY + .39 * s, end, baseY + .39 * s, 1.67 * s, Rust, .82 * blaze);
                m.Line(x - .31 * w, baseY, end, baseY, .83 * s, Gold, blaze);
                double length = h * Ease((u + .04) / .45) * (.69 + .22 * lean) * reach;
                double top = baseY - length;
                double wind = (Math.Sin(6 * u + lean) + lean) * h * .19;
                m.Bend(end - 2 * s, baseY, end + 6 * s, baseY - length * .43, end - 2.5 * s,
                       top + .2 * length, end + wind, top, s * 1.57, Copper, blaze * .78);
                m.Bend(end - s, baseY, end + 5 * s, baseY - length * .34, end - 1.64 * s, top + .14 * length,
                       end + wind, top, .72 * s, Gold, blaze * .95);
                double curl = end + wind + h * (.11 + .06 * lean) * reach;
                m.Bend(end - 1.83 * s, baseY, curl + s, baseY - .4 * length, end + .22 * wind,
                       top + .54 * length, curl, top + .19 * length, s * .81, Lava, .71 * blaze);
                m.Bend(end, baseY, end + 3.2 * s, baseY - .17 * length, end + s, baseY - .41 * length,
                       end - .18 * wind, top + .39 * length, s * .59, Ivory, .94 * blaze);
                m.Light(end, baseY - length * .26, .24 * h, Gold, .54 * blaze);
                Flake(m, end + .47 * s, baseY - .11 * length, -.91, s * 2.35, blaze);
            }
            else
            {
                double lift = h * rise * reach, xx = x + 3 * lean * s;
                m.Light(xx, baseY - lift * .84, h * .54, 0x99584B, .33 * a);
                m.Light(xx, baseY - .25 * h, h * .39, Lava, .56 * blaze);
                // The plume loses definition with height. Staggered wisps
                // leave negative space where the letter just disappeared.
                for (int i = 0; i < (reach < 1 ? 3 : 7); i++)
                {
                    double f = Marks.Rand(salt + i * 17 + 9), r = Marks.Rand(salt + 31 * i + 4);
                    double v = (i + 1) / 7.0;
                    double ax = xx + (r - .5) * (.52 * w + .77 * lift) + lift * .13 * Math.Sin(v * 5 + u * 4);
                    double ay = baseY - .11 * h - (.23 + v * 1.39) * lift;
                    double size = h * (.074 + .15 * u + .09 * f);
                    double strength = a * (1 - .66 * v);
                    m.Light(ax, ay, size * 1.38, 0x655B64, .36 * strength);
                    m.Light(ax + size * .31, ay - size * .34, size, 0xD9D9D8, .45 * strength);
                    if (i % 2 == 0)
                    {
                        double drift = size * (.59 + r);
                        m.Bend(ax - size * .5, ay, ax + size * .45, ay - size * .31, ax + drift,
                               ay - size * .9, ax + drift * .63, ay - size * 1.14, s * .81, 0xF5D5B4,
                               .46 * strength);
                    }
                }
            }
            for (int i = 0; i < (reach < 1 ? 3 : writing ? 6 : 10); i++)
            {
                int id = salt + i * 31;
                double f = Marks.Rand(id + 7), b = Marks.Rand(id + 17), d = Marks.Rand(id + 3) - .5;
                double xx =
                    (writing ? lip : x) + (f - .5) * (w * .96 + h * rise * (writing ? .95 : 2.19)) * reach;
                double yy = baseY - h * (.12 * b + (.31 + (writing ? .91 : 1.89) * b) * rise * reach);
                double turn = writing ? -1.45 + d * .94 + u * .6 : -1.6 + d * 2.4 + u * (2 + 6 * d);
                double size = s * (.69 + 1.46 * b) * (1 - .37 * u);
                double energy = writing ? (.53 + f * .43) * hot : .11 + hot * (.23 + .91 * f);
                if (!writing)
                {
                    m.Light(xx, yy, h * (.076 + .18 * u), 0xB19C92, .3 * a);
                    if (b > .48)
                        m.Line(xx, yy + size * .32, xx - d * size * 2, yy + size * 2.74,
                               s * .62, Amber, a * hot * .49);
                }
                Flake(m, xx, yy, turn, size, a * (.44 + .55 * b), energy);
            }
        }

        // The same seven irregular plates form a piece of clinker in Copy,
        // move through the air in Undo and split off on cooling. Edges stay
        // anchored to each plate as it turns.
        static double Ring(int i)
        {
            return .38 + i * (Marks.Tau / 7) + .119 * Math.Sin(i * Marks.Tau * 3 / 7);
        }

        static void Clinker(Marks m, double x, double y, double size, double heat, double a, double gap = 0,
                            double yaw = 0)
        {
            if (a < .01 || size < .3)
                return;
            heat = EdgeCanvas.Unit(heat);
            double lit = a * heat;
            m.Light(x, y, 3.15 * size, Copper, .49 * lit * (1 - Ease(gap / .31)));
            m.Light(x, y, size * 1.33, Gold, .74 * lit * (1 - Ease(gap / .31)));
            for (int i = 0; i < 7; i++)
            {
                double r = Marks.Rand(409 + 21 * i), f = Marks.Rand(974 + 43 * i);
                double age = gap * (1.52 - .74 * r);
                double spin = yaw + age * (f - .5) * 3.8;
                double p = Ring(i) + spin, q = Ring(i + 1) + spin;
                double h = size * (.84 + .22 * r);
                double k = size * (.84 + .22 * Marks.Rand(409 + 21 * ((i + 1) % 7)));
                double rootX = x + gap * (6 + 33 * f) * (i % 2 == 0 ? -1 : 1);
                double rootY = y - 4 * gap * (1 - gap) * (11 + 11 * r) + gap * gap * (4 + 13 * f);
                double ax = rootX + h * Math.Cos(p), ay = rootY + h * Math.Sin(p);
                double bx = rootX + k * Math.Cos(q), by = rootY + k * Math.Sin(q);
                double cx = rootX + size * .14 * Math.Cos(p + .6), cy = rootY + size * .14 * Math.Sin(p + .6);
                double mx = ax * .72 + cx * .28, my = ay * .72 + cy * .28;
                double dx = bx * .58 + cx * .42, dy = by * .58 + cy * .42;
                if (gap > .01)
                {
                    double trail = gap * Ease((1 - gap) / .21);
                    m.Bend(rootX, rootY, rootX + 8 * trail * (f - .5), rootY + (19 * gap - 9) * trail,
                           rootX + (f - .5) * 18 * trail, rootY + 26 * gap * trail,
                           rootX + (f - .5) * 30 * trail, rootY + 27 * gap * trail, .75, Rust,
                           .86 * trail * a);
                    m.Light(cx, cy, size * .91, Amber, .71 * lit * Ease(gap * 5));
                }
                m.Facet(ax, ay, bx, by, cx, cy, f > .56 ? Iron : Black, a);
                m.Facet(ax, ay, mx, my, bx, by, i % 3 == 1 ? 0x85402D : 0x5F5151, .81 * a);
                m.Facet(cx, cy, mx, my, dx, dy, i % 2 == 0 ? Rust : Copper, lit);
                m.Line(cx, cy, ax, ay, .12 * size + .16, Lava, lit * (.59 + .41 * f));
                m.Line(cx, cy, mx, my, .064 * size + .23, i % 3 == 0 ? Core : Gold, lit);
                m.Line(ax, ay, ax * .56 + bx * .44, ay * .56 + by * .44, .48 + .036 * size,
                       i % 4 == 0 ? Core : 0xC37853, .84 * a);
                if (size > 4 && gap < .31)
                    m.Line(dx, dy, cx * .71 + bx * .29, cy * .71 + by * .29, .48, Core, .86 * lit);
            }
            m.Light(x, y, size * .74, Amber, lit * (1 - Ease(gap / .17)));
        }

        // Forged visor. Fit the same metal inlay into the taskbar and HUD.
        // The brow falls first, then the cheeks close and the eyes catch.
        static void Visor(Marks m, double x, double y, double s, double a, double open, double lit,
                          double sweep)
        {
            double top = y - s * open * 14;
            double jaw = y + open * 4 * s;
            double heat = lit * (1 - open);
            m.Light(x, y, 20 * s, Lava, a * .56 * heat);
            for (int i = -1; i <= 1; i += 2)
            {
                double d = i * s, edge = x + 12 * d, mid = x + 7 * d;
                double gleam = Ease(1 - Math.Abs(sweep - .5 - .26 * i) / .42);
                int cast = i == -1 ? 0x994519 : 0x4A2920;
                // Tall fluted beak and two backward-swept horns.
                m.Facet(x, top - 15 * s, edge, top - 5 * s, x, top + 5 * s, Iron, a);
                m.Facet(x, top - 15 * s, mid, top - 12 * s, edge, top - 4 * s, cast, a);
                m.Facet(x, top - 14 * s, mid, top - 7 * s, x + 2 * d, top - 2 * s, Brass, .91 * a);
                m.Facet(x + 1.1 * d, top - 13.1 * s, x + 3.5 * d, top - 10.2 * s, x + 2 * d, top - 3 * s,
                        Gold, .49 * a);
                m.Line(x + 3 * d, top - 8.2 * s, x + 4.3 * d, top - 5.2 * s, s * .58, Black, .83 * a);
                m.Facet(x + 3 * d, top - 4 * s, x + 13 * d, top - 6 * s, x + 16 * d, top - 15 * s, Black, a);
                m.Facet(mid, top - 6 * s, x + 12 * d, top - 8 * s, x + 16 * d, top - 15 * s, Brass, a);
                m.Line(x + 16 * d, top - 15 * s, x + 11.6 * d, top - 6 * s, .89 * s, Gold, .84 * a);
                m.Line(x, top - 15 * s, mid, top - 12 * s, .76 * s, Core, a * (.46 + .54 * gleam));
                // Offset the cheek plates while the die is open.
                double cx = x + open * 10 * d, e = cx + 12 * d;
                m.Facet(cx, jaw - 1 * s, e, jaw - 4 * s, cx + 8 * d, jaw + 12 * s, Iron, a);
                m.Facet(cx, jaw - 2 * s, cx + 3 * d, jaw + 15 * s, cx + 9 * d, jaw + 9 * s, Black, a);
                m.Facet(e, jaw - 5 * s, cx + 8 * d, jaw + 12 * s, cx + 5 * d, jaw + 5 * s, cast, a);
                m.Facet(cx + 8 * d, jaw + 12 * s, cx + 12 * d, jaw - 4 * s, cx + 10 * d, jaw + 7 * s, Brass,
                        a);
                m.Facet(cx + 6 * d, jaw + 4 * s, cx + 3 * d, jaw + 4 * s, cx + 3 * d, jaw + 14 * s, Brass, a);
                m.Facet(e, jaw - 4 * s, cx + 9 * d, jaw + 6 * s, cx + 6 * d, jaw + 6 * s, Gold,
                        .51 * a * gleam);
                m.Line(e, jaw - 4 * s, cx + 8 * d, jaw + 12 * s, .75 * s, Gold, .76 * a);
                m.Line(cx + 8 * d, jaw + 12 * s, cx + 4.5 * d, jaw + 8 * s, .65 * s, Amber, a);
                m.Light(cx + 6 * d, jaw + .2 * s, s * 6, Lava, a * heat);
                m.Facet(cx + 2 * d, jaw + 2 * s, cx + 10 * d, jaw - 2 * s, cx + 6 * d, jaw + 3 * s, Lava,
                        a * (.57 + .43 * heat));
                m.Line(cx + 3 * d, jaw + 2 * s, cx + 8 * d, jaw + .41 * s, 1.2 * s, Core, a * heat);
                // Top bevel hangs over the glowing slit and throws a shadow.
                m.Facet(x, top, x + 14 * d, top - 8 * s, edge, top - 3 * s, Brass, a);
                m.Line(x, top + .5 * s, x + 13 * d, top - 5.8 * s, s * 2.5, Black, .84 * a);
                m.Line(x, top, x + 13 * d, top - 6.8 * s, s * 1.65, Brass, a);
                m.Line(x, top - .58 * s, x + 13 * d, top - 7.38 * s, s * .68, Gold, a);
                m.Line(mid, top - 4 * s, x + 11 * d, top - 6 * s, s * 1.21, Ivory, a * gleam);
                m.Facet(x, top - 16 * s, x + 2.56 * d, top - 1.5 * s, x, top + 11 * s,
                        i < 0 ? 0xED892E : 0x8D3619, a);
                if (s > .62)
                {
                    m.Line(cx + 8.9 * d, jaw + 3.2 * s, cx + 6 * d, jaw + 5.04 * s, .57 * s, Black, .92 * a);
                    m.Line(cx + 7.9 * d, jaw + 5.6 * s, cx + 5.5 * d, jaw + 6.9 * s, .57 * s, Black, .91 * a);
                    m.Line(x + 10 * d, top - 10 * s, x + 12 * d, top - 5.39 * s, .52 * s, Rust, .76 * a);
                    for (int j = 0; j < 3; j++)
                    {
                        double b = 4 + j * 2.3;
                        m.Line(x + b * d, top - (b * .52 + .02) * s, x + (b + .36) * d,
                               top - (b * .52 + .15) * s, .69 * s, Core, .97 * a);
                    }
                    m.Line(cx + 5 * d, jaw + 6 * s, cx + 4.6 * d, jaw + 9.3 * s, .66 * s, Iron, a);
                }
            }
            m.Line(x, top - 16 * s, x, top + 9 * s, .72 * s, Core, .77 * a);
            m.Line(x, top - 8 * s, x, top - 1 * s, 1.22 * s, Ivory, a * Ease(1 - 4 * Math.Abs(sweep - .46)));
        }

        internal static void Front(Marks m, double half, double reach, double u, double a)
        {
            int n = Math.Max(7, Math.Min(70, (int)(half / 15)));
            for (int sign = -1; sign <= 1; sign += 2)
            {
                double x = 0, y = 0;
                for (int i = 1; i <= n; i++)
                {
                    double v = i / (double)n;
                    double f = Marks.Rand(i * 41 + 93 * sign);
                    double p = sign * reach * v;
                    double q = v * (1.5 * Math.Sin(p * .026 - u * 6.7) + 3.4 * (f - .5) +
                                    Math.Sin(i * .72 - u * 7.2));
                    double show = a * (.29 + .56 * v + .15 * f);
                    double d = v * (2.2 + 4.3 * f);
                    m.Line(x, y, p, q, 3.54, Rust, .32 * show);
                    m.Line(x, y, p, q, .9, Copper, show);
                    m.Line(x, y - .37, p, q - .37, .58, Core, show * (.39 + .59 * f));
                    if (i % 3 == 0 || f > .72)
                    {
                        double k = (p + x) * .5;
                        m.Facet(x, y, p, q, k, q - (1.34 + .68 * f), Amber, .58 * show);
                        m.Bend(x, y, k, q - .91 * d, p - 3 * sign, q + d * .13, p + 3 * sign, q - .44 * d,
                               .68, Amber, show * .71);
                        Flake(m, k, q - d * Ease(u + .35), -.64 + f * 1.04, .84 + .55 * f, show);
                    }
                    x = p;
                    y = q;
                }
            }
        }

        internal static void Select(Marks m, Rectangle b, double k, double a, double s, int sign, bool front)
        {
            double x = b.Left, r = b.Right, y = b.Bottom, h = b.Top;
            double end = sign < 0 ? x : r;
            m.Line(x, h, r, h, .81 * s, Brass, .78 * a);
            m.Line(x, y + .31 * s, r, y + .31 * s, 1.94 * s, Black, .72 * a);
            m.Line(x, y - .16 * s, r, y - .16 * s, .83 * s, Lava, a);
            m.Line(end + .28 * s * sign, h, end + .28 * s * sign, y, .85 * s, Brass, .86 * a);
            int n = Math.Min(19, (int)(b.Width / (11 * s)));
            for (int i = 0; i < n; i++)
            {
                double f = Marks.Rand(i * 19 + 43);
                double l = x + b.Width * (i + .19 + .27 * f) / n;
                double w = Math.Min(4.6 * s, b.Width * .33 / n);
                double heat = .38 + .62 * Ease(1 - Math.Abs(l - k) / (25 * s));
                m.Facet(l, y, l + w, y, l + w * .16, y + s * (.52 + f), Gold, a * heat);
                m.Line(l, h, l + w * .6, h, .48 * s, Gold, .72 * a);
            }
            double span = Math.Min(b.Width * .33, s * 7.4);
            m.Line(Math.Max(x, k - span), y, Math.Min(r, k + span), y, .84 * s, Core, a);
            Flake(m, k, y, 0, 1.24 * s, a);
            if (!front)
                return;
            // Put the hot metal just under the baseline, away from the
            // unselected character immediately beyond the final column.
            Flake(m, end + 1.12 * sign * s, y + 1.13 * s, sign < 0 ? 2.7 : .43, 1.78 * s, a);
            Flake(m, end - 3 * sign * s, y + 1.78 * s, 1.08 * sign, .86 * s, a * .95);
        }

        internal static void Wake(Marks m, double x, double y, double ox, double oy, double s, int kind,
                                  double u, double a)
        {
            double t = Math.Atan2(y - oy, x - ox) - u * .71;
            double r = s * (kind == 0 ? .93 : 1.8) * (1 - .31 * u);
            double heat = 1 - Ease((u - .24) / .62);
            Flake(m, x, y, t, r, a, heat);
            if (kind > 0)
            {
                double dx = Math.Cos(t), dy = Math.Sin(t);
                m.Line(x, y, x - 2.71 * r * dx, y - 2.71 * r * dy, .68 * s, Copper, .57 * a * heat);
                m.Line(x + 1.7 * r * dy, y - 1.7 * r * dx, x + 1.7 * r * dy - .74 * r * dx,
                       y - 1.7 * r * dx - .74 * r * dy, .78 * s, Gold, a * heat);
            }
        }

        internal static void Trail(Marks m, PointF p, PointF q, double s, double d, double age, double a,
                                   bool accent, bool up)
        {
            double heat = 1 - Ease(age * .92);
            double kx = q.X - p.X, ky = q.Y - p.Y;
            double len = Math.Max(.01, Math.Sqrt(kx * kx + ky * ky));
            double nx = -ky / len, ny = kx / len;
            double ridge = Math.Sin(.161 * d + .38);
            double bend = s * (.68 + ridge * .83 + age * .61);
            double width = (1.26 + .49 * ridge + .68 * heat) * s;
            double xx = p.X + .49 * kx + nx * bend, yy = p.Y + .49 * ky + ny * bend;
            double hot = a * heat;
            m.Line(p.X, p.Y, q.X, q.Y, width * 1.87, Rust, a * .42);
            m.Line(p.X, p.Y, q.X, q.Y, width * .89, Copper, a * .91);
            m.Facet(p.X, p.Y, q.X, q.Y, xx + nx * s, yy + ny * s, Black, .68 * a);
            m.Line(p.X, p.Y, xx, yy, .73 * s, Gold, hot);
            m.Line(xx, yy, q.X, q.Y, .74 * s, ridge > 0 ? Core : Amber, hot);
            m.Facet(xx, yy, xx - s * nx, yy - s * ny, q.X, q.Y, Gold, hot * .72);
            if (accent)
            {
                double arc = s * (2.3 + age * 7) * (up ? 1.18 : 1);
                double ax = xx + arc * Math.Sin(d * .069), ay = yy - arc;
                m.Bend(xx, yy, xx + s, yy - 2 * s, ax - s, ay + 1.9 * s, ax, ay, .55 * s, Lava, a * .65);
                Flake(m, ax, ay, ridge - .89, s * (1.31 + .31 * ridge), a, heat);
                m.Light(xx, yy, 4 * s, Lava, .58 * hot);
            }
        }

        internal static void Follow(Marks m, double x, double y, double xx, double yy, double nx, double ny,
                                    double s, double a, int k, bool page)
        {
            double f = Marks.Rand(k * 17 + 59);
            m.Line(x, y, xx, yy, 2.7 * s, Rust, .58 * a);
            m.Line(x, y, xx, yy, .93 * s, k < 4 ? Core : Lava, a);
            if (k % (page ? 4 : 3) == 0)
            {
                double bend = (k % 3 == 1 ? -1 : 1) * s * (1.31 + f);
                double px = xx - ny * bend, py = yy + nx * bend;
                m.Facet(x, y, px, py, xx, yy, Gold, .72 * a);
                Flake(m, px, py, Math.Atan2(ny, nx) - .32, s * (.65 + .43 * f), a);
            }
        }

        internal static void Probe(Marks m, double x, double y, double t, double v, double s, double a)
        {
            double turn = t + .49 * Math.Sin(4.2 * v);
            Flake(m, x, y, turn, 2.31 * s, a);
            Flake(m, x - Math.Sin(t) * 2.14 * s, y + Math.Cos(t) * 2.14 * s, t - .39, s, a);
        }

        // Damascened guard. The edges of each plate sweep into the one above.
        internal static void Inlay(Marks m, double reach, double time, double a, bool quiet)
        {
            double sweep = quiet ? .37 : .46 + .38 * Math.Cos(.84 * time);
            double span = Math.Min(1, (reach - 7) / 36);
            m.Light(0, 1, 15, Lava, .65 * a);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                double tip = sign * reach;
                if (reach > 34)
                {
                    double s = sign * Math.Min(1, reach / 71);
                    m.Bend(4 * sign, 2, 25 * s, -13, tip * .68, 7, tip, -.7, 1.3, Black, .59 * a);
                    m.Bend(4 * sign, 1, 25 * s, -14, tip * .68, 6, tip, -1.7, .84, Gold, .92 * a);
                    m.Bend(10 * s, 2, .53 * tip, 7, .7 * tip, -9, .94 * tip, -1, .88, Brass, .84 * a);
                    m.Bend(17 * s, 3, .5 * tip, 6, .68 * tip, -8, .9 * tip, -.5, .47, Lava, .9 * a);
                    m.Bend(.44 * tip, -6, .66 * tip, -6, .55 * tip, 8, .84 * tip, 4, .61, Rust, .83 * a);
                    m.Light(.64 * tip, -1, 7, Lava, .42 * a);
                    Flake(m, .648 * tip, -1, -.58 * sign, 2.75, .91 * a);
                    Flake(m, .959 * tip, -1.2, -.14 * sign, 1.62, a);
                    m.Bend(.41 * tip, -3.1, .5 * tip, -3.72, .61 * tip, -.46, .65 * tip, -1, .57, Core, a);
                    m.Bend(.63 * tip, -1, .72 * tip, -1, .73 * tip, -5, .81 * tip, -4.8, .6, Gold, .84 * a);
                    for (int i = 0; i < (int)(reach / 11); i++)
                    {
                        int seed = i * 77 + sign * 13;
                        double x = tip * (.22 + .75 * Marks.Rand(seed));
                        double y = (Marks.Rand(seed + 27) - .56) * 21;
                        double glint = Ease(1 - Math.Abs(sweep - x / tip) * 3);
                        Flake(m, x, y, -.61 * sign, .58 + 1.17 * Marks.Rand(seed + 81), a * (.48 + .5 * glint));
                    }
                }
                for (int k = 2; span > .36 && k >= 0; k--)
                {
                    double root = sign * (5 + 2.48 * k * span);
                    double end = sign * (6 + (34 - k * 8.6) * span);
                    double y = 3.7 - k * 4.1, h = (2 - k * 6.23) * span;
                    double knee = root + .51 * (end - root), crease = h * .37 + y * .59 - 3 * span;
                    double shine = a * (.56 + .4 * Ease(1 - 3 * Math.Abs(sweep - k * .31)));
                    m.Facet(root, y, end, h, knee, crease, Black, a);
                    m.Facet(root, y, end, h, knee, crease + 2.3, Brass, .59 * a);
                    m.Bend(root, y, knee, crease - 2, knee, crease, end, h, .87, Rust, a);
                    m.Bend(root, y - .66, knee, crease - 2.66, knee, crease - .66, end, h - .66, .64, Gold, shine);
                    m.Bend(root, y + .61, knee, crease + 3, knee, crease + 3, end, h, .71, Lava, a);
                    m.Line(knee, crease, end, h, .5, Core, .8 * shine);
                    m.Facet(root, y, knee, crease, root, y - 1.45, Amber, .67 * shine);
                }
                m.Bend(4 * sign, 4, 11 * sign, 7, 6 * sign, -4, 12 * sign, -8, .91, Gold, .91 * a);
                m.Bend(5 * sign, 5, 9 * sign, 11, 11 * sign, 0, 15 * sign, .86, .7, Copper, .91 * a);
                Flake(m, sign * 8, 1, -1.25 * sign, 1.4, a);
            }
            Visor(m, 0, 0, .57, a, 0, .91, sweep);
        }

        internal static void Screen(Marks m)
        {
            Visor(m, 20, 19, .45, .99, 0, .83, .32);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                for (int i = 0; i < 8; i++)
                {
                    double x = 105 + sign * (6 + 9.49 * i), xx = x + sign * 8;
                    double a = (1 - .09 * i) * .79;
                    m.Facet(x, 4.18, x + sign * 2.11, 5.85, xx, 4.18, Brass, .75 * a);
                    m.Line(x, 4, xx, 4, .61, Gold, a);
                    m.Line(x, 70, xx, 70, .62, Brass, .61 * a);
                }
            }
            Flake(m, 116, 46, -.51, 2.04, .97);
        }
    }
}
