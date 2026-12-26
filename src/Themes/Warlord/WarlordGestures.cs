// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;

namespace WispDesktop
{
    internal sealed partial class WarlordDesign
    {
        // A tapered streak. The dark lip is visible on paper, while the
        // narrow incandescent edge survives against a dark window.
        void Spray(Marks m, double x, double y, double tx, double ty, double bow, double width,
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
        void Tongue(EdgeCanvas plate, double x, double y, double width, double length, double lean,
                           double phase, double a)
        {
            if (a < .012 || length < 1)
                return;
            double scale = plate.Scale, stride = 1 / scale;
            int start = Math.Max(0, (int)(plate.Height * .5 + (y - length) * scale));
            int end = Math.Min(plate.Height, (int)(plate.Height * .5 + (y + width * .41) * scale) + 1);
            byte[] noise = Preheat().Result;
            int[] tones = ramp;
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

        void Flame(Marks m, double x, double y, double width, double length, double phase, double a)
        {
            if (a < .02)
                return;
            var fire = Marks.Plate(24, 32);
            Tongue(fire, x, y, width, length, -width * .16, phase, a);
            Tongue(fire, x + width * .31, y, width * .44, length * .75, width * .41, phase + 3, a * .77);
            m.Project(fire);
        }

        void Ember(Marks m, double t)
        {
            m.Light(0, 0, 10, Lava, .57);
            Flame(m, 0, 4, 4.3, 10 + 11 * t, 1 + 7 * t, 1);
            Flake(m, 1 - t * 5, 5.5, .14 - t * .42, 2.4 + t, .91);
            m.Point(4 - 11 * t, -5 - 3 * t, .97, Lava, .93);
        }

        void Fissure(Marks m, double u, double a)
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

        // A burning front travels into fresh fuel, then the tips break away.
        // All six clicks start at the same contact point. Their silhouettes
        // separate as the fuel spreads sideways or lifts in a column.
        void Strike(Marks m, int kind, double u, double a)
        {
            double grow = Ease((u + .02) / .26);
            double lift = Ease((u - .16) / .8);
            double height = grow * (1 - .66 * lift);
            double heat = a * (1 - Ease((u - .34) / .62));
            double wave = 1.72 * kind + 9 * u;
            double y = 1 - 12 * lift;
            m.Light(0, y - 3, 17, Lava, heat * .68);
            var fire = Marks.Plate(40, 45);
            switch (kind)
            {
            case 0: // Flame splitting in a gust
                Lick(fire, 0, y, 6, 34 * height, -9, wave, heat);
                Lick(fire, 1, y, 5, 27 * height, 6, wave + 2, heat);
                Lick(fire, -3, y, 3.3, 19 * height, -8, wave + 4, heat);
                break;
            case 1: // A pair of rolling flame tips opening outwards
                for (int side = -1; side <= 1; side += 2)
                {
                    double drift = side * (4 * grow + 14 * lift);
                    Lick(fire, drift, y + 1, 5.1, height * 23, -side * 10, wave + side, heat);
                    Lick(fire, drift, y, 3.4, height * 18, side * 14, wave - side, heat);
                    Spray(m, drift * 1.6, y - 5 * grow, 0, 1, -3 * side, 2, heat);
                }
                break;
            case 2: // Flame twisting into a short vortex
                for (int i = 0; i < 6; i++)
                {
                    double angle = wave * .72 + i * Marks.Tau / 6;
                    double r = 11 * height;
                    Lick(fire, r * Math.Sin(angle), y + r * .73 * Math.Cos(angle), 3.68,
                         17 * height, 12 * Math.Cos(angle), wave + i * 2, heat * .88);
                }
                break;
            case 3: // A small firebrand bursting into a fan
                for (int i = -2; i <= 2; i++)
                    Lick(fire, i * 1.6, y, 3.48, (27 - 4.9 * Math.Abs(i)) * height,
                         9.5 * i * grow, wave + 2.6 * i, heat);
                break;
            case 4: // A burning fissure following a crack
                Fissure(m, u, a);
                for (int i = -3; i <= 3; i++)
                {
                    double x = i * (4.1 * grow + 2 * lift);
                    Lick(fire, x, y - x * .34, 3.6, (17 + 5 * Math.Sin(i * 5)) * height,
                         3.6, wave + i * 2, heat * .92);
                }
                break;
            case 5: // A spark skimming up into a gust
                double head = (grow - lift) * 8;
                Lick(fire, head, y - 3, 5.8, 32 * height, 12, wave, heat);
                Lick(fire, -head, y + 4, 5.3, 23 * height, -9, wave + 2.4, heat);
                Spray(m, head + 7, y - 14 * height, -head - 5, y + 6, 6, 2.5, heat);
                break;
            }
            Lick(fire, 0, y, 3.3, 13 * height, 1, wave + 4, heat);
            m.Project(fire);
            Sparks(m, kind, u, kind == 3 ? a : a * .86);
        }

        void Sparks(Marks m, int kind, double u, double a)
        {
            // Impact fans out just above the click. Individual fragments
            // peel away at staggered velocities, then fall back under gravity.
            double fan = -1.53 + Math.Sin(4.15 * kind) * .82;
            int n = 7 + kind % 2;
            for (int i = 0; i < n; i++)
            {
                int id = kind * 79 + i * 59;
                double f = Marks.Rand(id + 71), r = Marks.Rand(id + 81), h = Marks.Rand(id + 10);
                double t = Math.Max(0, u - .056 * h), v = 1 - Math.Pow(1 - t, 2.44);
                double turn = fan + (i - .5 * (n - 1)) * .53 + .42 * (r - .5);
                double dx = Math.Cos(turn) * (12 + 19 * f), dy = Math.Sin(turn) * (13 + 20 * f);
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

        // The hot head on each side pulls a tongue of the *edge* fire behind
        // it. Its outer lip separates, thins and sheds embers. Reserve the
        // space between the two fronts for whatever the pointer is over.
        static double DraftX(int side, double t)
        {
            return side * (13.7 + 2.28 * Math.Sin(t * 8.4 + side) + 1.08 * Math.Cos(t * 15.7));
        }

        static double DraftY(double t)
        {
            return -62 + 145 * (.52 * t + .48 * Ease(t));
        }

        // A free flame has no flat base. Roll the combustion front into a
        // bright, pointed coal and let the folds of the wake curl away.
        void Firebrand(EdgeCanvas c, double x, double y, double reach, double lean, int side, double t, double a)
        {
            if (a < .01)
                return;
            byte[] flow = Preheat().Result;
            double phase = 5.4 * t + side * 3.74;
            int drift = (int)(phase * 3940);
            int first = Math.Max(0, (int)((99 + y - reach) * c.Scale));
            int last = Math.Min(c.Height, (int)((99 + y + 10) * c.Scale));
            for (int row = first; row < last; row++)
            {
                double behind = y + 99 - (row + .5) / c.Scale;
                double v = EdgeCanvas.Unit(behind / reach);
                double wind = Math.Sin(phase - v * 9.4) + .46 * Math.Cos(2.16 * phase - v * 22);
                double nose = Ease((behind + 9) / 18);
                double taper = (.19 + .81 * Math.Sqrt(nose)) * (1 - .31 * v);
                double radius = (side < 0 ? 5.48 : 4.29) * taper;
                double axis = 32 + x + v * lean + side * (2.93 * v * wind + (1 - nose) * 1.37);
                double turn = .54 * Math.Sin(phase - v * 13.87);
                double power = a * Ease((behind + 9) / 6) * (1 - Ease((v - .61) / .39));
                int left = Math.Max(0, (int)((axis - radius * 1.4) * c.Scale));
                int right = Math.Min(c.Width, (int)((axis + radius * 1.4) * c.Scale) + 1);
                for (int j = left; j < right; j++)
                {
                    double d = ((j + .5) / c.Scale - axis) / radius;
                    int fx = (int)(d * 12700 + behind * 120), fy = (int)(behind * 525) - drift;
                    double curl = Sample(flow, fx, fy) * .00319 +
                                  Sample(flow, fx * 2, fy * 2 + drift / 3) * .00172 - .64;
                    double fold = EdgeCanvas.Unit(1 - 4 * Math.Abs(d - turn));
                    double heat = .98 - 1.11 * v - d * d * .88 + curl * (.57 + 1.3 * v)
                                  + .28 * fold - .54 * (1 - nose);
                    double opacity = EdgeCanvas.Unit(heat * 2.11);
                    if (opacity < .014)
                        continue;
                    double rim = EdgeCanvas.Unit(1 - 8 * Math.Abs(heat - .39));
                    int index = (int)(511 * EdgeCanvas.Unit(heat + .27 * rim));
                    c.Blend(row * c.Width + j, ramp[index], (int)(255 * power * opacity));
                }
            }
        }

        void Draft(Marks m, double u, double a)
        {
            var plume = Marks.Plate(32, 99);
            for (int side = -1; side <= 1; side += 2)
            {
                double t = EdgeCanvas.Unit((u - (side > 0 ? .105 : 0)) / .82);
                double x = DraftX(side, t), y = DraftY(t);
                double heat = a * Ease(t / .18) * (1 - Ease((t - .69) / .31));
                double reach = Math.Min(y + 91, 58 + 12 * Math.Sin(4.71 * t));
                double drift = DraftX(side, t - .3) - x;
                double phase = side * 2.6 + 3.8 * t;
                Firebrand(plume, x, y, reach, drift, side, t, heat);
                Lick(plume, x + side * 1.6, y - 1, 2.64, .86 * reach, drift + 1.9 * side, phase * 2.4, heat * .77);
                Lick(plume, x - side * 1.34, y - 2, 2.16, reach * .68, -1.8 * side, phase * 2 + 2, .78 * heat);
                for (int j = 0; j < 4; j++)
                {
                    // Thin, curling pieces of fire separate from the longer fold.
                    double v = (j + .37) * .206, lash = Math.Sin(8.71 * t - 5 * v + side);
                    double px = x + drift * v + side * (3.2 + 2.55 * lash);
                    Lick(plume, px, y - v * reach, 1.6 - .72 * v, reach * (.31 - .21 * v),
                         side * (1.8 + 2.57 * lash), phase * 2.1 + j, heat * (1 - v));
                }
            }
            m.Project(plume);
            for (int side = -1; side <= 1; side += 2)
            {
                double t = EdgeCanvas.Unit((u - (side > 0 ? .105 : 0)) / .82);
                double x = DraftX(side, t), y = DraftY(t);
                double light = a * Math.Sin(Math.PI * t);
                m.Light(x, y, 10, Amber, light * .81);
                m.Line(x, y - 4, x + 1.32 * side, y + 6, 1.08, Gold, light);
                m.Line(x + side, y, x + 1.34 * side, y + 5, .69, Core, light);
                Flake(m, x, y, 1.5 + .41 * Math.Cos(12 * t), 2.24, light);
                for (int i = 0; i < 23; i++)
                {
                    int key = i * 17 + 539 + side;
                    double d = Marks.Rand(key), depth = Marks.Rand(key + 1);
                    double life = (t - .52 * d) / (.37 + .21 * depth);
                    if (life <= 0 || life >= 1)
                        continue;
                    double heat = a * Math.Sin(Math.PI * life);
                    double px = x + side * (1.3 + life * (5 + 9 * depth) + 1.48 * Math.Sin(6 * life + i));
                    double py = y + life * (26 - 66 * d);
                    heat *= Ease((93 - Math.Abs(py)) / 14);
                    if (i % 5 == 2)
                    {
                        double length = Math.Min(py + 91, 10 + 26 * (1 - life));
                        Spray(m, px, py, px - 3 * side, py - length, -4 * side,
                              .67 + .44 * depth, heat);
                    }
                    else
                        m.Line(px, py, px - side * .82, py - 1.1 - 6.2 * depth, .46, Lava, heat * .73);
                    Flake(m, px, py, 1.25 + .5 * Math.Cos(i + life * 7), .5 + 1.03 * depth,
                          heat, 1 - .46 * life);
                }
            }
        }

        void Breach(Marks m, double u, double a)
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
                        fire.Blend(k, ramp[(int)(511 * glow)], (int)(237 * edge * EdgeCanvas.Unit(1.7 * burn)));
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

        void Cross(Marks m, double u, double a)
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
            Hearth(m, x, y, .63 + .29 * apex, 7 * u, a);
        }

        void Carry(Marks m, double u, double a)
        {
            double x = 7 + .82 * Math.Sin(4 * u), y = -7 - 1.27 * Math.Sin(3 * u);
            Flame(m, x, y, 3.4, 12.5, u * 3.18, a);
            Flake(m, x, y, -.6, 2.1, a);
            for (int i = 0; i < 4; i++)
            {
                double v = (u + i * .25) % 1;
                double dx = x + Math.Sin(i + v * 5) * (1.6 + v * 2.75), dy = y - 12 * v;
                Flake(m, dx, dy, -1.45 + .46 * Math.Sin(v * 5), .5 + .45 * (1 - v),
                      a * Math.Sin(v * Math.PI));
            }
        }

        // On Save, two low waves race out under a standing flame. Hot
        // flecks follow ballistic arcs above the tips as they fall back.
        void Crown(Marks m, double u, double a)
        {
            var fire = Marks.Plate(50, 45, 3);
            double light = a * Ease((u + .015) / .27);
            double phase = u * 9;
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 7; i++)
                {
                    double delay = i * .053;
                    double v = EdgeCanvas.Unit((u - delay - .15) / .52);
                    double heat = Math.Sin(Math.PI * v);
                    if (heat < .01)
                        continue;
                    double x = side * (4 + 4.5 * i + 8 * v);
                    double reach = 10 + 18 * Marks.Rand(53 * i + 1);
                    Lick(fire, x, 9 - i * .7 - 6 * v, 3.9, heat * reach, side * 6.4, phase + i, light * heat);
                }
            m.Project(fire);
            Hearth(m, 0, 1 - 3 * u, 1.06 + .46 * Math.Sin(4 * u), phase, light);
        }

        void Stamp(Marks m, double u, double a)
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
            Crown(m, u, a);
        }

        void Transfer(Marks m, double u, double a, bool scatter)
        {
            double t = EdgeCanvas.Unit(u / .91);
            double flow = scatter ? 1 - Math.Pow(1 - t, 2.1) : 1 - Ease(t / .78);
            double pulse = scatter ? 1 - Ease(u / .5) : Ease((u - .32) / .32);
            double turn = (scatter ? 1 : -1) * flow * 1.37;
            var stream = Marks.Plate(49, 55);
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
                    Lick(stream, x, y, (2.83 + f) * flow, 4 + 11 * r,
                         -Math.Sin(arc) * 7, 8 * u + j, shine);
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
            m.Project(stream);
            m.Light(0, -4, 19, Lava, pulse * a * .62);
            Flame(m, 0, 0, 9 - flow * 4, 15 + 10 * pulse, u * 1.17, a * (.35 + .65 * pulse));
            Hearth(m, 0, -3, .41 + .56 * (1 - flow), 8 * u, a);
        }

        // Undo draws the embers back into their source. The upward trails
        // play in reverse and a single live flame survives the collapse.
        void Rekindle(Marks m, double u, double a)
        {
            double flight = 1 - Ease(u / .74);
            double hot = a * Ease(u / .31);
            var fire = Marks.Plate(47, 48);
            for (int j = 0; j < 13; j++)
            {
                double f = Marks.Rand(j * 139 + 53), r = Marks.Rand(j * 419 + 17);
                double side = (j & 1) == 0 ? -1 : 1;
                double x = flight * side * (5 + 29 * f), y = 4 - flight * (3 + 24 * r);
                double burn = a * (.58 + .42 * f) * Ease(flight / .34);
                if (j % 2 == 0)
                    Lick(fire, x, y, 3.1, 13 * flight, -side * 4, j - u * 8, burn);
                Spray(m, x, y, x + 8 * side * flight, y - 12 * r * flight, .81, 1.62, burn);
                Flake(m, x, y, -1.44 + 3.36 * flight, 1.7 - .59 * r, burn, 1 - .56 * flight);
            }
            m.Project(fire);
            Hearth(m, 0, 0, 1.18 * (1 - flight), 9 - u * 7, hot);
            m.Light(0, 0, 17, Gold, .79 * a * Ease(1 - Math.Abs(u - .706) / .145));
        }

        void Gesture(Marks m, GestureKind kind, double u, double a)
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
                Rekindle(m, u, a);
                break;
            case GestureKind.Copy:
            case GestureKind.Paste:
                Transfer(m, u, a, kind == GestureKind.Paste);
                break;
            }
        }
    }
}
