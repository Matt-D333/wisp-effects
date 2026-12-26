// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).

using System;

namespace WispDesktop
{
    internal static partial class Blossom
    {
        // A shorter flowering spur grows back across each principal bough.
        // Its angle and number of buds vary with the node, not the clock.
        static int Spur(EdgeCanvas c, int key, double x, double y, double aim, double wind,
                        double show, double age, int at)
        {
            double growth = Ease((c.Energy - .25 - .24 * Seed(key)) / .38);
            if (growth <= .005 || c.Quiet || c.Rim < 26)
                return at;
            double u = c.Release;
            double wood = show * growth * (1 - Ease((u - .16) / .31));
            double sun = Seed(key + 3), tilt = Seed(key + 21);
            double reach = aim * (18 + 18 * sun) * growth;
            double room = Math.Min(1, c.Rim / 62);
            double height = 5.1 + 16 * tilt;
            double lastX = x, lastY = y;
            for (int i = 1; i <= 8; i++)
            {
                double f = i / 8.0;
                double dx = reach * f + wind * f * f;
                double dy = growth * room * (height * f + (3.1 + sun * 6.31) * Math.Sin(f * 3.67));
                double px = x + dx, py = y + dy;
                if (wood > .008)
                {
                    c.Line(lastX, lastY, px, py, 1.4 - .62 * f, Bark, .96 * wood);
                    c.Line(lastX, lastY + .51, px, py + .51, .54, Twig, .88 * wood);
                }
                lastX = px;
                lastY = py;
                if (i % 2 != 0)
                    continue;
                int id = key + i * 43;
                double bend = (i % 4 == 0 ? 1 : -1) * (.58 + .87 * Seed(id));
                double angle = (aim > 0 ? bend : Math.PI - bend) + .074 * wind;
                double length = (3.1 + 4 * Seed(id + 2)) * growth * room;
                double xx = px + Math.Cos(angle) * length;
                double yy = py + Math.Sin(angle) * length;
                if (wood > .008)
                {
                    c.Line(px, py, xx, yy, .81, Fern, .84 * wood);
                    Blade(c, px, py, angle + .76 * aim, 1.26 * length, length * .31,
                          .41 * aim, sun, Leaf, wood);
                }
                if (i == 8 || (i == 2 && sun < .69))
                {
                    double radius = (3.51 + 2.66 * Seed(id + 5)) * growth;
                    double opening = Ease((growth - .26) / .74) * (.51 + .49 * Seed(id + 8));
                    heads[at++] = new Stem {
                        X = xx, Y = yy, Turn = angle, Radius = radius, Key = id,
                        Ripe = opening, Phase = age, Visible = .92 * show * growth
                    };
                }
                else if (wood > .008)
                    Bud(c, xx, yy, angle, 3.71 + 1.41 * sun, wood);
            }
            return at;
        }

        // A second, cooler layer of hanging flowers grows in the gaps
        // between the stronger branches. The lower bells wait for the tip
        // to reach them and catch more wind than the buds by the stem.
        static void Cascade(EdgeCanvas c, double root, double clock, double a, int key, int dir)
        {
            double dawn = Seed(key), size = Seed(key + 13);
            double grow = Ease((c.Energy - .26 - .38 * dawn) / .36);
            if (a < .01 || grow < .01 || c.Quiet)
                return;
            double u = c.Release;
            double wave = Ease((u - .103 * dawn) / .24);
            double wood = a * (1 - Ease((u - .12) / .38));
            double blossom = a * (1 - Ease((u - .24) / .56));
            double h = Math.Min(c.Rim - 23, 19 + 20 * size) * grow;
            double spread = dir * (8 + 24 * dawn) * grow;
            double y = Height(root, clock);
            double wind = 3.43 * Math.Sin(clock + key) + 2.47 * Math.Cos(root * .07 - .5 * clock);
            double lean = wind - dir * 7.66 * wave;
            double px = root, py = y;
            int count = 4 + (int)(size * 4);
            for (int i = 1; i <= count; i++)
            {
                double t = i / (double)count;
                double xx = root + spread * Math.Sin(t * 1.87) + lean * t * t;
                double yy = y + h * t * (.61 + .39 * t);
                int id = key + i * 37;
                double light = Seed(id + 17);
                double theta = 1.56 + .057 * wind + .084 * t * lean;
                double weight = wood * grow * (.79 - .27 * t);
                c.Line(px, py, xx, yy, 1.07 - .31 * t, Fern, weight);
                c.Line(px, py + .31, xx, yy + .31, .39, Pollen, .86 * weight);
                if (i == 1)
                {
                    Blade(c, xx, yy, theta - dir * 1.6, 7.8, 2.1, .46, dawn, Leaf, weight);
                    Blade(c, xx, yy, theta + dir * 1.81, 7.33, 2.6, -.61, light, Leaf, weight);
                }
                double sign = i % 2 == 1 ? 1 : -1;
                double length = (6.8 - 3.61 * t + light * 2.76) * (.56 + .44 * grow);
                double spin = Ease((u - .097 - .21 * light) / .52);
                double arc = Math.Sin(spin * Math.PI);
                double face = (.82 + .18 * Math.Sin(id + clock * 1.1)) * (1 - .73 * arc);
                double xpos = xx - spin * (32 + 27 * dawn) + 17 * arc * sign;
                double ypos = yy + spin * (22 + 45 * light) + 9 * arc;
                double angle = theta + sign * (1.18 - .91 * t + .184 * wind) + spin * (3.1 + light * 4);
                double show = blossom * Ease((grow - .37 * t) / .39) * Ease((c.Depth - ypos - length - .5) / 6.5);
                int[] dye = i % 2 == 0 ? Magnolia : Orchid;
                Blade(c, xpos, ypos, angle, length, .42 * length * face, sign * .34, .79, dye, .95 * show);
                Blade(c, xpos, ypos, angle + sign * .57, length * .79, .38 * length * face,
                      -.27, .71, Blush, show * .79);
                Mote(c, xpos, ypos, .71 + .46 * light, show);
                px = xx;
                py = yy;
            }
            if (wood > .01)
                Dew(c, px, py + 4, 2.1 + size, wood * grow);
        }

        // A very fine companion stem, loosely twined with the dark bough.
        // Small leaves face away from their nearest crossing.
        static void Runner(EdgeCanvas c, double start, double end, double t, int sign, double a)
        {
            if (c.Quiet || a < .01)
                return;
            double px = start, py = Height(px, t);
            for (int i = 1; i * 4 < end; i++)
            {
                double x = start + sign * i * 4;
                double turn = x * .083 + .68 * Math.Sin(x * .047) - .27 * t;
                double rise = Math.Sin(turn);
                double y = Height(x, t) + .74 + rise * (3.08 + 1.72 * Math.Cos(x * .16));
                double weight = a * Ease((end - i * 4) / 22);
                c.Line(px, py, x, y, .77, Fern, .91 * weight);
                c.Line(px, py + .24, x, y + .24, .47, Mint, .71 * weight);
                if (i % 6 == 4)
                {
                    int key = i * 41 + c.Side + sign;
                    double angle = sign > 0 ? 1.07 : 2.09;
                    angle += .47 * Math.Cos(turn);
                    Blade(c, x, y, angle, 4.21 + Seed(key) * 3.87, 1.46, .32 * sign,
                          .5 + .47 * rise, Leaf, weight);
                    if (i % 18 == 10)
                        Bud(c, x, y, angle + sign, 4.6, weight);
                    else
                        c.Dot(x - 1, y, 1.18, Pollen, weight);
                }
                px = x;
                py = y;
            }
        }

        // Pollen drifts in the sheltered space between the branches. A
        // moving patch of sunlight travels down the bough as charge rises.
        static void Fireflies(EdgeCanvas c, double clock, double fill, double a)
        {
            double q = c.Energy, u = c.Release;
            double glow = a * Ease((q - .28) / .69) * (1 - Ease((u - .17) / .62));
            if (glow < .005 || c.Quiet)
                return;
            int count = (int)(c.Length / 16) + 1;
            for (int i = 0; i < count; i++)
            {
                int key = 107 * i + c.Side * 313;
                double loc = (i + Seed(key)) * c.Length / count;
                double gap = Math.Min(loc, c.Length - loc);
                double visible = glow * Ease((fill - gap + 13) / 37);
                if (visible < .008)
                    continue;
                double depth = Seed(key + 1);
                double phase = key + clock * (.63 + .94 * depth);
                double light = .5 + .5 * Math.Sin(phase);
                double lift = Ease((u - .12 * depth) / .58);
                double x = loc + Math.Sin(phase * .61) * 4.1 + (c.Side < 2 ? 1 : -1) * lift * (21 + 27 * depth);
                double y = (6 + 36 * depth + Math.Cos(phase * .77) * 6) * Math.Min(1, Math.Max(0, c.Rim - 7) / 48);
                y += Math.Max(0, c.Depth - y - 6) * lift * (.16 + .58 * Seed(key + 5));
                double ink = visible * (.1 + .87 * light * light);
                if (i % 5 == 0)
                    Dew(c, x, y, 2.3 + 1.69 * light, ink);
                else
                    Mote(c, x, y, .64 + .77 * depth, ink);
            }
        }

        // A single moth appears in the lower canopy at high charge. Select
        // a stem deterministically and take off from its actual position.
        static void Visitor(EdgeCanvas c, Stem[] stems, int perch, double clock, double a)
        {
            if (c.Quiet || c.Side != 2 || c.Rim < 38 || c.Length < 285 || perch < 0 || c.Energy < .79)
                return;
            double u = c.Release, alpha = a * Ease((c.Energy - .79) / .2) * (1 - Ease((u - .57) / .39));
            if (alpha < .01)
                return;
            Stem home = stems[perch];
            double sail = Ease((u - .063) / .84);
            double arc = Math.Sin(Math.PI * sail);
            double sweep = sail * 9.8;
            double r = 8.57 + 2.42 * arc;
            double x = home.X + home.Radius + 7.48 + Math.Cos(clock * 1.69) * 1.98 -
                       sail * Math.Min(126, home.X * .66) + arc * Math.Sin(sweep) * 11;
            double y = Math.Min(c.Rim - 14, home.Y + home.Radius + 5.36) + 1.39 * Math.Sin(clock * 2.03);
            double height = Math.Max(0, c.Depth - y - 19);
            y += height * (.87 * sail + .14 * arc + .074 * arc * Math.Sin(sweep + 1.4));
            double beat = clock * 1.91 + u * 26.4;
            double opening = .5 + .5 * Math.Sin(beat);
            double flap = opening * (.49 + .42 * arc) + .51 - .42 * arc;
            double yaw = 1.91 + .21 * Math.Sin(clock) + .42 * arc * Math.Cos(sweep);
            Silkmoth(c, x, y, yaw, r, flap, Math.Cos(beat * .5) * .18, alpha);
        }
    }
}
