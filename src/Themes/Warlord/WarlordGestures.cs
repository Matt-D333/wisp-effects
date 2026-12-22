// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;

namespace WispDesktop
{
    internal static partial class Warlord
    {
        // A tapered streak. The dark lip is visible on paper, while the
        // narrow incandescent edge survives against a dark window.
        static void Spray(Marks m, double x, double y, double tx, double ty, double bow, double width,
                          double a)
        {
            if (a < .012)
                return;
            double dx = x - tx, dy = y - ty, len = Math.Sqrt(dx * dx + dy * dy);
            if (len < .48)
                return;
            double qx = -dy / len, qy = dx / len;
            double p = tx + dx * .59 + qx * bow, k = ty + dy * .59 + qy * bow;
            m.Facet(tx, ty, p, k, p + qx * width, k + qy * width, Rust, .6 * a);
            m.Bend(tx, ty, tx + dx * .29 + qx * bow, ty + dy * .29 + qy * bow, p, k, x, y, width * 1.53,
                   Copper, .32 * a);
            m.Bend(tx, ty, tx + dx * .29 + qx * bow, ty + dy * .29 + qy * bow, p, k, x, y, width * .72, Lava,
                   .92 * a);
            m.Bend(p, k, p + (x - p) * .27, k + (y - k) * .27, x - dx * .13, y - dy * .13, x, y, width * .57,
                   Core, .84 * a);
        }

        // Advect the perimeter's heat field along the same path as the sparks.
        // The hot end is tied to the moving head. Detached tips cool first.
        static void Tongue(EdgeCanvas plate, double x, double y, double width, double length, double lean,
                           double phase, double a)
        {
            if (a < .012 || length < 1)
                return;
            double scale = plate.Scale, stride = 1 / scale;
            int start = Math.Max(0, (int)(plate.Height * .5 + (y - length) * scale));
            int end = Math.Min(plate.Height, (int)(plate.Height * .5 + (y + width * .41) * scale) + 1);
            byte[] noise = Preheat().Result;
            int[] tones = Heat.Palette;
            int shift = (int)(phase * 8200);
            double px = x + plate.Width * .5 * stride;
            double py = y + plate.Height * .5 * stride;
            for (int row = start; row < end; row++)
            {
                double dy = py - (row + .5) * stride;
                double v = Math.Max(0, dy / length);
                double curl = Math.Sin(phase * 4.1 - v * 7) + .6 * Math.Cos(phase * 7 - v * 13);
                double center = px + v * (lean + curl * width * .39);
                double half = width * (.8 + .2 * Math.Sin(v * 9 - phase * 5)) * (1.05 - v * .45);
                int left = Math.Max(0, (int)((center - half) * scale));
                int right = Math.Min(plate.Width, (int)((center + half) * scale) + 1);
                double core = Math.Max(0, 1 - v * 1.16 + Math.Min(0, dy * 2.6 / width));
                int fy = (int)(dy * 640) - shift, fx = (int)(v * 4600);
                for (int j = left; j < right; j++)
                {
                    double d = ((j + .5) * stride - center) / half;
                    int sx = fx + (int)(d * 11900);
                    double filaments = Sample(noise, sx, fy) * .00265 +
                                       Sample(noise, sx * 2, fy + shift / 3) * .00173;
                    double strength = core - d * d * .93 + (filaments - .59) * (.83 + v * 1.02);
                    double opacity = EdgeCanvas.Unit((strength - .057) * 1.81) * (1 - Ease((v - .65) / .35));
                    if (opacity <= 0)
                        continue;
                    double edge = Math.Max(0, 1 - 7 * Math.Abs(strength - .42));
                    int temp = (int)(511 * EdgeCanvas.Unit(strength * .84 + edge * .24));
                    plate.Blend(row * plate.Width + j, tones[temp], (int)(a * 245 * opacity));
                }
            }
        }

        static void Flame(Marks m, double x, double y, double width, double length, double phase, double a)
        {
            if (a < .02)
                return;
            var fire = Marks.Plate(24, 32);
            Tongue(fire, x, y, width, length, -width * .16, phase, a);
            Tongue(fire, x + width * .31, y, width * .44, length * .75, width * .41, phase + 3, a * .77);
            m.Project(fire);
        }

        internal static void Ember(Marks m, double t)
        {
            m.Light(0, 0, 10, Lava, .57);
            Flame(m, 0, 4, 4.3, 10 + 11 * t, 1 + 7 * t, 1);
            Flake(m, 1 - t * 5, 5.5, .14 - t * .42, 2.4 + t, .91);
            m.Point(4 - 11 * t, -5 - 3 * t, .97, Lava, .93);
        }

        static void Fissure(Marks m, double u, double a)
        {
            double opening = Ease(u / .46);
            for (int i = 0; i < 5; i++)
            {
                double angle = (i % 2) * Math.PI + (i - 2) * .46 - .36;
                double dx = Math.Cos(angle), dy = Math.Sin(angle);
                double x = 0, y = -2;
                for (int j = 0; j < 4; j++)
                {
                    int key = 40 * i + j;
                    double t = Ease((opening - j * .18) * 2.36);
                    double reach = t * (2.29 + Marks.Rand(key) * 4.58);
                    double offset = 7.34 * (Marks.Rand(key + 9) - .5) * t;
                    double xx = x + dx * reach - dy * offset, yy = y + dy * reach + dx * offset;
                    double light = a * t * (1 - Ease((u - .26 - .08 * j) / .41));
                    m.Line(x, y, xx, yy, 2.91 - .39 * j, Black, .54 * light);
                    m.Facet(x, y, xx, yy, xx + dy * 2.54, yy - dx * 2.54, Brass, light * .7);
                    m.Line(x, y, xx, yy, 1.4 - .16 * j, Lava, light);
                    m.Line(x, y, xx, yy, .68 - .091 * j, Core, light);
                    if (j == 2)
                        Flake(m, xx - dy * 2, yy + dx * 2, angle + .81, 1.32, light);
                    x = xx;
                    y = yy;
                }
            }
            m.Light(0, -2, 13, Amber, a * (1 - Ease((u - .1) / .53)));
        }

        static void Tempered(Marks m, double u, double a)
        {
            double cross = Ease(u / .34), fly = Ease((u - .19) / .62);
            for (int side = -1; side <= 1; side += 2)
            {
                double turn = side * (.28 + .56 * cross + .16 * fly);
                double dx = Math.Sin(turn), dy = -Math.Cos(turn);
                double x = -side * (6 + 3 * cross + 6 * fly), y = -4 + 7 * cross + 6 * fly;
                double tip = 17 + 12 * cross + 6 * fly;
                double tx = x + tip * dx, ty = y + tip * dy;
                double edge = a * (1 - .65 * fly), width = 2.4 - 1.28 * fly;
                for (int j = -1; j <= 1; j += 2)
                {
                    double nx = -j * dy, ny = j * dx;
                    double px = x + dx * tip * .57 + nx * width, py = y + dy * tip * .57 + ny * width;
                    double hx = x + nx * width * .75, hy = y + ny * width * .75;
                    m.Facet(x, y, hx, hy, px, py, Black, edge);
                    m.Facet(x, y, px, py, tx, ty, j == side ? Brass : Iron, edge);
                    m.Line(hx, hy, px, py, .73, j == side ? Lava : Brass, edge);
                    m.Line(tx, ty, px, py, .62, j == side ? Ivory : Copper, edge);
                    double gx = x + 5.6 * nx + dx * 1.58, gy = y + 5.6 * ny + dy * 1.58;
                    m.Facet(x - dx, y - dy, x + 2 * dx, y + 2 * dy, gx, gy, Copper, edge);
                    m.Line(x, y, gx, gy, .78, Gold, edge);
                }
                m.Line(x, y, tx, ty, .71, Core, edge);
                m.Line(x, y, x - 6 * dx, y - 6 * dy, 1.64, Iron, edge);
                m.Line(x, y, x - 5 * dx, y - 5 * dy, .71, Brass, edge);
                Flake(m, x - 6 * dx, y - 6 * dy, turn, 1.33, edge);
                for (int i = 0; i < 5; i++)
                {
                    double reach = (5 + 4 * i) * fly;
                    double rise = (2 * Marks.Rand(i + side * 34) - 1) * 14;
                    double px = side * reach, py = -5 + rise * fly + 4 * fly * fly;
                    Spray(m, px, py, px * .48, py * .48 - 3, .37 * side, .81, edge * fly);
                    Flake(m, px, py, side * Math.Atan2(rise, 13), 1.11, edge * cross);
                }
            }
            m.Light(0, -4, 12, Amber, a * cross * (1 - fly));
        }

        static void Strike(Marks m, int kind, double u, double a)
        {
            double hit = Ease(u / .28), lift = Ease(u / .72);
            double tail = a * (1 - Ease((u - .37) / .49));
            switch (kind)
            {
            case 1:
                Tempered(m, u, a);
                return;
            case 2:
                Flame(m, 0, 2 - 5 * lift, 9, 26 * hit, u * 1.77, a);
                Clinker(m, 0, 1 - 5 * lift, 3.82, 1 - .42 * lift, tail, 0, u);
                break;
            case 3:
                Visor(m, 0, -5, .39 + .22 * hit, tail, 1 - hit, 1, u);
                break;
            case 4:
                Fissure(m, u, a);
                return;
            case 5:
                Clinker(m, 0, -3, 4.9, 1 - .52 * lift, a, lift * .54, u * .63);
                break;
            default:
                Flame(m, -1, 0, 6.51, 21 * hit, u * 1.71 + 2.75, tail);
                break;
            }
            Sparks(m, kind, u, kind == 0 ? a : a * .68);
        }

        static void Sparks(Marks m, int kind, double u, double a)
        {
            // Impact fans out just above the click. Individual fragments
            // peel away at staggered velocities, then fall back under gravity.
            double fan = -1.53 + Math.Sin(4.15 * kind) * .82;
            int n = 4 + kind % 2;
            for (int i = 0; i < n; i++)
            {
                int id = kind * 79 + i * 59;
                double f = Marks.Rand(id + 71), r = Marks.Rand(id + 81), h = Marks.Rand(id + 10);
                double t = Math.Max(0, u - .056 * h), v = 1 - Math.Pow(1 - t, 2.44);
                double turn = fan + (i - .5 * (n - 1)) * .67 + .42 * (r - .5);
                double dx = Math.Cos(turn) * (10 + 16 * f), dy = Math.Sin(turn) * (12 + 16 * f);
                double x = dx * v + 1.8 * Math.Sin(fan), y = dy * v - 2 + 13 * t * t;
                double shine = a * (.72 + .28 * h) * (1 - Ease((t - .35 - .24 * h) / .32));
                double tail = v * (.32 + .6 * t);
                Spray(m, x, y, dx * tail, dy * tail - 2 + 5 * t * t, 1.4 * (h - .5) - .82, .81 + .81 * h,
                      shine);
                Flake(m, x, y, turn + .32 * t + t * t * (2 * r - 1) * 1.7, .77 + .96 * r, shine, 1 - .58 * t);
                if (i % 2 == 0)
                {
                    double q = Ease((u - .06) / .43);
                    Flake(m, x * .74 + q * 3, y * .84 - q * 2, turn - 1.33, .72, shine * q);
                }
            }
            double hit = a * (1 - Ease((u - .12) / .36));
            m.Light(0, -3, 10, Amber, hit * .82);
            m.Facet(-3, -1, 2, -3, 1, -6, Gold, hit * .84);
            m.Line(-3.1, -1, 1.2, -4.5, .94, Ivory, hit);
        }

        static void Draft(Marks m, double u, double a)
        {
            var plume = Marks.Plate(31, 98);
            for (int i = 0; i < 3; i++)
            {
                double t = EdgeCanvas.Unit((u - .063 * i) / .83);
                double travel = .32 * t + .68 * Ease(t);
                double x = (i - 1) * 9.4 + Math.Sin(6.31 * travel + i * 1.88) * 4.21;
                double y = -56 + 132 * travel - 7 * i;
                double heat = a * Math.Sin(t * Math.PI);
                double reach = Math.Min(y + 96, i == 1 ? 60 : 45);
                Tongue(plume, x, y, i == 1 ? 6.91 : 4.72, reach, (1 - i) * 8.71, t * 2 + i, heat);
            }
            m.Project(plume);
            for (int i = 0; i < 4; i++)
            {
                double side = i % 2 == 0 ? -1 : 1;
                double t = EdgeCanvas.Unit((u - .058 * i) / .8);
                double v = Ease(t);
                double x = side * (5.1 + 4.5 * Math.Sin(v * 5 + i * 2) + 2.4 * i);
                double y = (v - .5) * (i < 2 ? 139 : 94) + side * 6;
                double shine = a * Math.Sin(t * Math.PI) * (1 - .16 * i);
                double w = 2.1 - .41 * i;
                Spray(m, x, y, x + side * 4, y - (30 - 3 * i) * Math.Sin(Math.PI * t), side * 7.4, w, shine);
                m.Bend(x, y, x + side * 9, y - 12, x - side * 12, y - 17, x - side * 2, y - 28, .62, Brass,
                       .62 * shine);
                m.Light(x, y - 3, 6, Lava, .67 * shine);
                Flake(m, x, y, 1.42 + .73 * Math.Cos(i * 2 + t * 7), w + .61, shine);
            }
            for (int j = 0; j < 16; j++)
            {
                double f = Marks.Rand(79 * j + 13), r = Marks.Rand(617 * j + 431);
                double t = Ease((u - .21 * f) * 1.29), hot = Math.Sin(t * Math.PI);
                double x = (j % 2 == 0 ? 1 : -1) * (2 + r * 14) + 2 * Math.Sin(t * 7 + j);
                double y = (2 * t - 1) * (29 + 43 * f);
                Flake(m, x, y, 1.4 + t * r + (j % 3) * .24, .74 + 1.16 * r, a * hot, .3 + .68 * f);
            }
        }

        static void Breach(Marks m, double u, double a)
        {
            double heat = Math.Sin(u * Math.PI);
            double open = Ease((u - .036) / .36) * (1 - Ease((u - .54) / .44));
            double tall = 14 + 27 * Ease(u / .34);
            var fire = Marks.Plate(36, 49);
            byte[] noise = Preheat().Result;
            for (int row = 0; row < fire.Height; row++)
            {
                double y = (row + .5) / fire.Scale - 49;
                double v = y / tall;
                if (Math.Abs(v) >= 1)
                    continue;
                double taper = Math.Sqrt(1 - v * v);
                int scroll = (int)(394 * y + u * 27000);
                for (int side = -1; side <= 1; side += 2)
                {
                    int seed = side * 8061;
                    double fissure = Sample(noise, seed, scroll) / 255.0;
                    double inner = open * taper * (12.4 + 5.8 * fissure) + .76;
                    double width = (5 + 4 * heat) * (.76 + .52 * fissure) * taper;
                    double edge = EdgeCanvas.Unit(taper * 4) * a * (.43 + .57 * heat);
                    for (int j = 0; j < fire.Width / 2; j++)
                    {
                        double s = (j + .5) / fire.Scale;
                        double d = (s - inner) / width;
                        if (d <= -.71 || d >= 1.26)
                            continue;
                        int x = (int)(j * 910) + seed;
                        double rough = Sample(noise, x, scroll) * .0032 +
                                       Sample(noise, -x, 2 * scroll) * .00175 - .58;
                        double ridge = 1 - Math.Abs(d + .055 + rough * .37) * 14;
                        double burn = 1 - Math.Abs(d) * (d < 0 ? 2.51 : 1.33) + rough * .76;
                        double glow = EdgeCanvas.Unit(.86 * burn - .21 + .56 * Math.Max(0, ridge));
                        int k = row * fire.Width + fire.Width / 2 + (side < 0 ? -1 - j : j);
                        fire.Blend(k, Heat.Palette[(int)(511 * glow)], (int)(237 * edge * EdgeCanvas.Unit(1.7 * burn)));
                    }
                }
            }
            for (int i = 0; i < 5; i++)
            {
                int side = (i & 1) == 0 ? -1 : 1;
                double height = 9 + 6.8 * i;
                double reach = 3 + 15 * open * Math.Sqrt(Math.Max(0, 1 - height * height / (tall * tall)));
                Tongue(fire, side * reach, -height + 5, 4.1 - i * .25, 16.5 - i * .91,
                       3.4 * side, u * 2 + i, a * open * .61);
            }
            m.Project(fire);
        }

        static void Cross(Marks m, double u, double a)
        {
            Breach(m, u, a);
            double t = Ease(u), x = 95 * t - 47.5, apex = Math.Sin(t * Math.PI), y = -8 * apex;
            double d = Math.Sin(u * Math.PI);
            for (int j = 0; j < 3; j++)
            {
                double dy = ((j - 1) * 8 + 3.2 * Math.Sin(j * 7.2 + u * 4.8)) * d;
                double reach = (31 + 13 * Math.Sin(2.73 * j)) * d;
                m.Bend(x, y, x - .36 * reach, y - dy * 1.4, x - .7 * reach, y + dy * .7, x - reach, y + dy,
                       3.1 - j * .52, Rust, a * d * .58);
                m.Light(x - reach * .37, y - .13 * dy, 7 - j, Lava, a * d * .58);
                m.Facet(x, y, x - .28 * reach, y - .48 * dy, x - .58 * reach, y + .22 * dy, Copper,
                        a * .82 * d);
                m.Bend(x, y, x - .36 * reach, y - dy * 1.4, x - .7 * reach, y + dy * .7, x - reach, y + dy,
                       1.1 - j * .26, Amber, a * d);
                m.Bend(x, y, x - .21 * reach, y - dy * .79, x - .29 * reach, y - dy * .26, x - .41 * reach,
                       y - dy * .29, .58, Core, a * d);
            }
            for (int i = 0; i < 13; i++)
            {
                double f = Marks.Rand(121 * i + 601), r = Marks.Rand(33 * i + 71);
                double sign = i % 2 == 0 ? 1 : -1;
                double xx = x - (9 + 28 * f) * d;
                double yy = y + (3 + 5.6 * r) * sign * (.33 + .72 * apex);
                Flake(m, xx, yy, sign * (.17 + .61 * r), .52 + 1.21 * r, a * .76 * d, .36 + .62 * r);
                double q = (1 - .83 * apex) * (7 + 30 * r);
                Flake(m, 3 * (f - .47) + x * .29, y * .58 + q * sign, -sign * 1.38, .71 + 1.05 * f, a * .83);
            }
            Clinker(m, x, y, 3.68 + 1.65 * apex, .76 + .23 * apex, a, 0, 2.7 * t);
        }

        static void Carry(Marks m, double u, double a)
        {
            double x = 7 + .82 * Math.Sin(4 * u), y = -7 - 1.27 * Math.Sin(3 * u);
            Flame(m, x, y, 3.4, 12.5, u * 3.18, a);
            Clinker(m, x, y, 2.65, .85, a, 0, 2 * u);
            for (int i = 0; i < 4; i++)
            {
                double v = (u + i * .25) % 1;
                double dx = x + Math.Sin(i + v * 5) * (1.6 + v * 2.75), dy = y - 12 * v;
                Flake(m, dx, dy, -1.45 + .46 * Math.Sin(v * 5), .5 + .45 * (1 - v),
                      a * Math.Sin(v * Math.PI));
            }
        }

        static void Stamp(Marks m, double u, double a)
        {
            double down = Ease((u + .015) / .295);
            double fall = u - .28;
            double hit = Ease(1 - Math.Abs(fall) / .23);
            double spread = 1 - Math.Pow(1 - EdgeCanvas.Unit(fall / .76), 2.35);
            double bounce = fall < 0 ? 0 : Math.Sin(fall * 31) * Math.Exp(-fall * 13);
            double y = (down - 1) * 8 + 2.44 * bounce;
            m.Light(0, y + 2, 26, Copper, a * .64 * hit);
            for (int s = -1; s <= 1; s += 2)
            {
                double q = spread * 38;
                Spray(m, s * (q + 6), y + 3 + 3.8 * spread, 7 * s + q * .31 * s, y + 2, .63 * s, 1.4,
                      hit * a);
            }
            for (int j = 0; j < 16; j++)
            {
                double f = Marks.Rand(j * 71 + 682), r = Marks.Rand(j * 103 + 42);
                int sign = j % 2 == 0 ? 1 : -1;
                double x = sign * (5 + spread * (13 + 28 * f));
                double yy = y + 3 - (7 + 34 * r) * spread + spread * spread * 18;
                double strength = a * Ease(14 * spread) * (1 - Ease((spread - .37 - .18 * r) / .44));
                double vx = sign * (5 + 11 * f), vy = -2 - 8 * r + 10 * spread;
                if (j % 2 == 0 || j % 5 == 1)
                    Spray(m, x, yy, x - vx * (1 - spread), yy - vy * (1 - spread), -.59, .94, strength * .84);
                Flake(m, x, yy, Math.Atan2(vy, vx), .67 + 1.12 * r, strength, 1 - .72 * spread);
            }
            Visor(m, 0, y, .89 + .078 * bounce, a, 1 - down, .63 + .37 * hit, Ease((u - .22) / .53));
        }

        static void Transfer(Marks m, double u, double a, bool scatter)
        {
            double t = EdgeCanvas.Unit(u / .91);
            double flow = scatter ? 1 - Math.Pow(1 - t, 2.1) : 1 - Ease(t / .78);
            double pulse = scatter ? 1 - Ease(u / .5) : Ease((u - .32) / .32);
            double turn = (scatter ? 1 : -1) * flow * 1.37;
            for (int j = 0; j < 15; j++)
            {
                double f = Marks.Rand(j * 319 + 12), r = Marks.Rand(j * 44 + 7);
                double arc = j * 2.4 + turn + f * .43;
                double shift = flow * (15 + 20 * r);
                double x = shift * Math.Cos(arc), y = shift * Math.Sin(arc) - flow * (scatter ? 5 : 2);
                double shine = a * Ease(flow / .27) * (.55 + .44 * f);
                double twist = scatter ? -.68 : .66;
                if (j < 8)
                {
                    double reach = shift * (scatter ? .43 : 1.13);
                    double tx = reach * Math.Cos(arc + twist),
                           ty = reach * Math.Sin(arc + twist) - flow * 1.93;
                    double curl = flow * (scatter ? -4 : 5);
                    Spray(m, x, y, tx, ty, curl, .58 + f * .82, shine);
                    if (j % 2 == 0)
                    {
                        double nearby = arc + (scatter ? -.21 : .21);
                        double px = shift * Math.Cos(nearby), py = shift * Math.Sin(nearby) - flow * 2.55;
                        m.Line(x, y, px, py, .52, Amber, shine * .71);
                        Flake(m, px, py, arc + .87, 1.14, shine * .78);
                    }
                }
                Flake(m, x, y, arc + (scatter ? .7 : 2.42), .72 + 1.33 * f, shine, .42 + .57 * r);
            }
            Flame(m, 0, 0, 9 - flow * 4, 15 + 10 * pulse, u * 1.17, a * (.35 + .65 * pulse));
            Clinker(m, 0, 0, 2.84 + 4.27 * (1 - flow), .58 + .4 * pulse, a, 0, turn * .81);
        }

        static void Reforge(Marks m, double u, double a)
        {
            double close = Ease(u / .756);
            double fuse = Ease((u - .47) / .26);
            Flame(m, 0, 1, 10, 24 * close, 1.55 * u, a * close);
            Clinker(m, 0, 1.33, 6.88, .41 + .57 * close, a, 1 - close, .17 * close);
            for (int j = 0; j < 9; j++)
            {
                double f = Marks.Rand(139 * j + 53), r = Marks.Rand(419 * j + 17);
                double x = (f - .5) * (18 + 57 * r) * (1 - close);
                double y = -Math.Sin(close * Math.PI) * (10 + 14 * f) + (1 - close) * r * 17;
                double bright = a * Ease(1 - fuse);
                Flake(m, x, y, -1.44 + 3.36 * close, 1.43 - .59 * r, bright, .38 + .61 * close);
            }
            m.Light(0, 0, 13, Amber, .62 * a * Ease(1 - Math.Abs(u - .706) / .145));
        }

        internal static void Gesture(Marks m, GestureKind kind, double u, double a)
        {
            if (kind >= GestureKind.Click1 && kind <= GestureKind.Click6)
            {
                Strike(m, (int)kind - (int)GestureKind.Click1, u, a);
                return;
            }
            switch (kind)
            {
            case GestureKind.Scroll:
                Draft(m, u, a);
                break;
            case GestureKind.CrossDisplays:
                Cross(m, u, a);
                break;
            case GestureKind.CopyHold:
                Carry(m, u, a);
                break;
            case GestureKind.Save:
                Stamp(m, u, a);
                break;
            case GestureKind.Undo:
                Reforge(m, u, a);
                break;
            case GestureKind.Copy:
            case GestureKind.Paste:
                Transfer(m, u, a, kind == GestureKind.Paste);
                break;
            }
        }
    }
}
