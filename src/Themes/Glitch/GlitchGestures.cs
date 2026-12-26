// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;

namespace WispDesktop
{
    internal static partial class Glitch
    {
        // Electrons are small, bright and asymmetric. An offset key keeps
        // their shape visible on paper without sampling the surface behind it.
        static void Pin(Marks m, double x, double y, double size, int hue, double a)
        {
            if (a < .01)
                return;
            m.Light(x, y, 5.7 * size, hue, a * .77);
            m.Line(x - size * .97, y + size * .45, x + size * 1.12, y + size * .45, size * 1.51, Grid,
                   a * .72);
            m.Line(x - 3.34 * size, y, x + 2.51 * size, y, .37 * size, hue, .86 * a);
            m.Line(x - .81 * size, y, x + .65 * size, y, .83 * size, hue, a);
            m.Line(x - .61 * size, y + .68 * size, x + .32 * size, y - .58 * size, .31 * size, Flash, a);
            m.Point(x, y, size * .52, 0xF2FFF5, a);
        }

        static void Wire(Marks m, double x, double y, double xx, double yy, int hue, double a)
        {
            m.Line(x, y + .61, xx, yy + .61, 1.24, Grid, a * .78);
            m.Line(x, y, xx, yy, .72, hue, a);
        }

        static void Tap(Marks m, double u, double a)
        {
            double pulse = 1 - Ease((u - .13) / .58);
            double split = Ease(u / .47) * (1 - Ease((u - .32) / .51));
            m.Light(0, 0, 13, Green, a * pulse * .75);
            m.Line(-9 * split, 0, 8 * split, 0, .43, Plasma, split * a * .47);
            for (int i = 0; i < 5; i++)
            {
                int k = i * 37;
                double r = Marks.Rand(k), turn = i % 2 == 0 ? -1 : 1, sign = i % 4 < 2 ? 1 : -1;
                double v = Ease((u - .091 * r) / .61);
                double size = i == 4 ? .46 : .74 + .29 * r;
                double y = turn * (2 + 3.8 * r + v * (4 + 8 * Marks.Rand(k + 1))) - 2 * (1 - v);
                double x = sign * (3 + v * (3 + 8 * r)) - 3.475 * split,
                       f = a * size * (1 - Ease((u - .41 - .22 * r) / .33));
                int tint = i % 3 == 0 ? Plasma : Mint;
                double sx = x - sign * (1.3 + 3.5 * (1 - v)), sy = y - turn * 3.1;
                m.Line(sx - sign * 1.8, sy, sx, sy, .62, tint, .64 * f);
                m.Line(sx, sy, x, y, 3.61, tint, .099 * f);
                Wire(m, sx, sy, x, y, tint, .81 * f);
                if (i == 1 || i == 2)
                {
                    double shift = turn * v * 4.7;
                    m.Line(x, y + shift, x - sign * 3.52, y + shift, .83, tint, f * .7);
                    Pin(m, x + sign * 3.47, y + shift, .66, Plasma, f);
                }
                Wire(m, x, y, x + sign * (1 + r * 3), y, tint, f);
                if (i == 0 || i == 4)
                {
                    m.Symbol(x + sign * 1.44, y - turn * 3.96, .91, k + 4, tint, .83 * f * Ease(u / .30));
                }
                else if (i % 2 == 0)
                    Pin(m, x, y, size, tint, f);
                else
                    m.Line(x + 1, y - 2, x + 3.7, y - 2, .64, Shift, f * .64);
            }
            Pin(m, 0, 0, .82 + 1.10 * pulse, Plasma, pulse * a);
        }

        static void Leak(Marks m, double u, double a)
        {
            double flow = Ease(u / .71);
            for (int j = -1; j <= 1; j++)
            {
                double x = (4.65 + 2.7 * flow) * j;
                double y = 23 * u - 6.7 * Math.Abs(j);
                int hue = j == 0 ? Mint : Plasma;
                Wire(m, x - 2, y, x - 2, y - 15, Pool, a * .68);
                for (int i = 0; i < 5; i++)
                {
                    double life = a * Ease((u + .1 - .068 * i) / .13) * (1 - i * .18);
                    double xx = x + (i == 2 ? j * 2.1 : 0);
                    m.Symbol(xx, y - i * 6, 1.11 - i * .074, 27 * j + i, i == 0 ? Flash : hue, life);
                }
                Pin(m, x, y + 3.4, 1.21, hue, a * (1 - .46 * flow));
            }
        }

        static void Oscillation(Marks m, double u, double a)
        {
            double range = Ease(u / .52), wave = Math.Cos(u * 5.4);
            for (int side = -1; side <= 1; side += 2)
            {
                int tint = side < 0 ? Mint : Plasma;
                double px = 0, py = 0;
                for (int i = 0; i < 8; i++)
                {
                    double phase = (i + .61) / 8;
                    double x = side * phase * (9 + 21 * range);
                    double y = side * Math.Sin(phase * 14 - u * 6.6) * 14 * (1 - phase) * range;
                    double light = a * (.44 + .55 * Math.Cos(1.42 * phase));
                    m.Line(px, py, x, y, 3, tint, light * .21);
                    Wire(m, px, py, x, y, tint, light);
                    m.Line(x, y * -.24, x, y * -.24 + 1.1 * side, .72, Shift, .74 * light);
                    if (i == 1 || i == 5)
                        Pin(m, x, y, .93, i == 1 ? tint : Flash, light);
                    px = x;
                    py = y;
                }
                m.Symbol(12 * side * range, (7 + 3 * wave) * side, .91, 101 + side, tint, a * range);
            }
            Pin(m, 0, 0, 1.71, Plasma, a);
        }

        static void Split(Marks m, double u, double a)
        {
            double open = Ease(u / .39), drift = Ease((u - .17) / .81);
            for (int j = 0; j < 7; j++)
            {
                double y = (j - 3) * 3.46 * open;
                double side = j % 2 == 0 ? 1 : -1;
                double r = Marks.Rand(j + 121);
                double x = side * (3.71 * Math.Sin(13 * u + j) + (9 + r * 9) * drift);
                double size = (10 + r * 8) * (1 - .83 * drift);
                int tint = j % 3 == 0 ? Plasma : Green;
                m.Line(x - size, y + .8, x + size, y + .8, 1.66, Grid, a * .71);
                m.Line(x - size * r, y, x + size, y, 1.7, tint, a * .47);
                m.Line(x, y, x + size * (r + .1), y, .74, Mint, a);
                m.Line(x - size * .65, y - .9, x, y - .9, .51, Shift, a);
                if (j % 3 == 1)
                    Pin(m, x + side * size, y, 1.08, tint, a);
            }
            m.Light(0, 0, 14, Pool, a);
            m.Symbol(0, 0, 2.35 - .88 * drift, 81, Flash, a * open);
        }

        static void Lattice(Marks m, double u, double a)
        {
            double r = 4 + 11 * Ease(u / .55);
            double y = -5 * u;
            double x = 0, h = 0;
            for (int i = 0; i <= 4; i++)
            {
                double phase = u * 3.47 + i * .5 * Math.PI;
                double depth = Math.Sin(phase);
                double xx = Math.Cos(phase) * r, yy = y + r * depth * .36;
                double light = a * (.65 + .35 * depth);
                int tint = depth > .1 ? Mint : Plasma;
                if (i > 0)
                {
                    Wire(m, xx, yy, x, h, tint, .81 * a);
                    Wire(m, xx, yy, 0, y - r * 1.13, tint, light);
                    Wire(m, xx, yy, 0, y + r, tint, light);
                    Pin(m, xx, yy, .74, tint, light);
                }
                x = xx;
                h = yy;
            }
            m.Symbol(0, y, 1.37, 173, Flash, a);
            Pin(m, 0, y - r * 1.13, 1.08, Plasma, a);
            Pin(m, 0, y + r, 1.09, Mint, a);
        }

        static void Click(Marks m, int kind, double u, double a)
        {
            switch (kind)
            {
            case 1:
                Leak(m, u, a);
                break;
            case 2:
                double t = Ease(u / .56);
                Packet(m, 0, 3 - 7 * t, .54 + .89 * t, 1 - t, a);
                for (int side = -1; side <= 1; side += 2)
                {
                    double x = (6 + 11 * t) * side;
                    Wire(m, 0, 0, x, 7 * side, Plasma, .65 * a);
                    Pin(m, x, 7 * side, .85, Mint, a);
                }
                break;
            case 3:
                Oscillation(m, u, a);
                break;
            case 4:
                Split(m, u, a);
                break;
            case 5:
                Lattice(m, u, a);
                break;
            default:
                Tap(m, u, a);
                break;
            }
        }

        // A travelling column carries its neighbours with two different lags.
        // The advancing scan exposes strokes of synthetic glyphs. Each
        // column has a fixed pitch. Only the bright head travels at full
        // speed, leaving a trail of little tears in the phosphor behind it.
        static void Cascade(Marks m, double u, double a)
        {
            var c = Marks.Plate(33, 100, 3);
            for (int lane = 3; lane >= 0; lane--)
            {
                int side = (lane & 1) == 0 ? -1 : 1;
                bool far = lane >= 2;
                double t = EdgeCanvas.Unit((u - .051 * lane) / .83);
                double time = .57 * t + .43 * Ease(t);
                double x = 33 + side * (far ? 22 : 11), y = 37 + (far ? 132 : 149) * time;
                double amount = a * (far ? .59 : 1) * Ease(t * 9) * (1 - Ease((t - .73) / .27));
                if (amount < .005)
                    continue;
                double pitch = far ? 6.6 : 9.3, spacing = pitch * .157;
                int tint = side > 0 && !far ? Plasma : Mint;
                double tail = Math.Min(81, y - 11);
                for (int n = 0; n < 8; n++)
                {
                    double l = n / 8.0, yy = y - tail * l;
                    double pulse = amount * (1 - l) * (1 - l);
                    c.Dot(x, yy, pitch * .77, tint, .13 * pulse);
                    if (n % 3 != 2)
                        c.Block(x - 3.4 * side, yy - tail * .088, .6, tail * .096, Pool, pulse * .71);
                }
                int first = Math.Max(0, (int)((y - 18) / pitch) - 10);
                for (int k = first; k <= first + 11; k++)
                {
                    double row = 18 + k * pitch + .31 * pitch * lane;
                    double q = (y - row) / pitch;
                    if (q < -.2 || q > 9 || row > 186)
                        continue;
                    int id = lane * 47 + k * 31;
                    double scan = Ease((q + .2) * 1.54);
                    double ink = amount * scan * (1 - Ease((q - 1) / 8.0));
                    double offset = side * Ease(1 - Math.Abs(q - 3) / 1.48) * Marks.Rand(id + 5);
                    double px = x + offset * 3.7, py = row + q * pitch * .19;
                    double split = Ease(1 - Math.Abs(q - 1.2) * .82);
                    if (k % 3 == 1)
                    {
                        c.Line(px, py + 1, px + side * 4.8, py - 1, .58, tint, ink * split);
                        c.Block(px + side * 5.54, py - 1.57, 1.2, 1.2, Flash, ink * split);
                    }
                    Code(c, px, py, id, (k + lane) % 3 == 0 ? Green : tint, ink, spacing, 0);
                    if (!far && k % 2 == 0)
                    {
                        Code(c, x + 6.1 * side, py - 1.87, id + 7, Mint, ink * .64, spacing * .56, 0);
                        c.Line(px - side, py - pitch * .44, px + side * 5, py - pitch * .44,
                               .56, Flash, .63 * ink * split);
                    }
                    if (split > .01)
                        Code(c, px, py, id, Flash, ink * split, spacing, 0);
                    double phase = .1 + .79 * Marks.Rand(id + 9);
                    c.Block(px + side * 4, py - pitch * phase, .68, pitch * phase * .8,
                            tint, ink * (.44 + .56 * split));
                }
                // The leading scan line breaks into packets at different depths.
                double read = Math.Min(tail, pitch * 2.2);
                c.Block(x + side * 3.4, y - read, .71, read, Flash, amount * .89);
                c.Block(x - 3, y + .8, 6, 1.82, Grid, amount);
                c.Block(x - 3.2, y + .08, 6.4, 1.23, tint, amount);
                c.Dot(x, y, far ? 5.3 : 7.6, Green, amount * .61);
                c.Dot(x, y, 1.6, Flash, amount);
                for (int i = 0; i < 7; i++)
                {
                    double f = Marks.Rand(412 * lane + i);
                    double xx = x + side * (1.1 + 5.6 * f);
                    double yy = y + (4 + 8.4 * f) * (.15 + .78 * Marks.Rand(177 * i));
                    c.Block(xx, yy, f < .4 ? 1.58 : .89, 1.11 + f * 1.76,
                            i == 0 ? Flash : tint, (.38 + .44 * f) * amount);
                }
            }
            m.Project(c);
        }

        static void Bridge(Marks m, double u, double a)
        {
            double open = Ease((u - .04) / .35) * (1 - Ease((u - .55) / .42));
            double span = 9 + 29 * Ease((u + .02) / .32);
            for (int side = -1; side <= 1; side += 2)
            {
                int color = side < 0 ? Mint : Plasma;
                double head = side * (2 + 14 * open);
                double inner = side * (2 + 7 * open);
                double sweep = side * (Ease(u / .87) * 2 - 1) * span;
                m.Line(head, -span + 9, head, span - 9, 6.71, color, .1 * a);
                Wire(m, head, -span + 9, head, span - 9, color, .84 * a);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    double tip = sign * span, y = tip - sign * 9;
                    Wire(m, head, y, inner, tip, color, a);
                    Wire(m, inner, tip, 0, tip, color, .87 * a);
                    Wire(m, head + side * 5, y * .55, head + side * 5, y, Green, a * open);
                    Wire(m, head + side * 5, y, inner + side * 5, tip, Plasma, a * open);
                    Pin(m, inner, tip, .89, Flash, a);
                    m.Line(inner, y, inner, y - 5 * sign, .7, Shift, a);
                }
                for (int i = -4; i <= 4; i++)
                {
                    double y = span * i * .18;
                    double point = Ease(1 - Math.Abs(y - sweep) / 14);
                    double gleam = a * (.45 + .55 * point);
                    double x = head + side * (4 + 5 * point);
                    m.Symbol(x, y, 1.21, 34 * i + side + 7, color, gleam * open);
                    m.Line(head, y, x, y, .86, Plasma, .65 * gleam);
                    if (i % 2 == 0)
                        m.Line(head, y + 1.3, head + 14 * side * point, y + 1.3, .86, Shift, gleam * point);
                }
                double spot = head * (.84 + .16 * open);
                Pin(m, spot, sweep, 1.28, color, a);
                Wire(m, spot, sweep, 0, sweep * .78, color, a * open * .79);
            }
        }

        // Traces bifurcate near the real display seam. The opposite panel
        // reflects these coordinates at draw time.
        static void Handoff(Marks m, double u, double a)
        {
            Bridge(m, u, a);
            double v = Ease(u / .82), door = a * (1 - Ease((u - .43) / .34));
            m.Light(0, 0, 22, Green, door * .5);
            for (int i = -2; i <= 2; i++)
            {
                double y = i * 5.2;
                double t = Ease((u - .048 * (i + 2)) / .69);
                double x = -40 + 80 * t;
                double rise = y * (.6 + .5 * Math.Sin(Math.PI * t));
                double dt = 1 - Ease(Math.Abs(t - .51) / .45);
                int hue = i % 2 == 0 ? Mint : Plasma;
                double shine = a * (.61 + .39 * dt) * Ease(t * 6) * (1 - Ease((t - .82) / .18));
                m.Line(-18, y, -7, y, 3.1, hue, door * .1);
                m.Line(-30 + i * 2, y - .48, -24, y - .48, .48, hue, door * .49);
                Wire(m, -23, y, -8, y, Pool, door * .77);
                Wire(m, -8, y, 0, y * .54, hue, door * .71);
                Wire(m, 0, y * .54, 12, y, hue, door * .58);
                m.Light(x, rise, 6, hue, shine * .44);
                Wire(m, x - 11, rise, x - 3, rise, hue, shine * .86);
                m.Symbol(x, rise, 1.22, i + 105, hue, shine);
                if (i == 0)
                    Pin(m, x - 3, rise, 1.31, Plasma, shine);
            }
            Pin(m, 0, -13 + 26 * v, 1.42, Mint, door);
        }

        // Each transfer uses exactly the same three glass wafers. A capture
        // closes from the sides. A paste opens upward and splits into lines.
        static void Packet(Marks m, double x, double y, double s, double t, double a)
        {
            if (a < .01)
                return;
            double f = (1 - Ease((t - .18) / .66)) * 2.4;
            m.Light(x, y, 14 * s, Green, a * .68);
            for (int row = 1; row >= -1; row--)
            {
                double offset = (2.44 + f) * row * s;
                double yy = y + offset;
                double w = s * (7.6 - .4 * row), h = w * .444;
                int color = row == 0 ? Mint : row == 1 ? Pool : Plasma;
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    m.Line(x, yy + h + .81 * s, x + sign * w, yy + .81 * s, 1.91 * s, Grid, .91 * a);
                    m.Line(x, yy + h, x + sign * w, yy, 1.02 * s, sign == -1 ? color : Mint, .97 * a);
                    m.Line(x, yy - h, x + sign * w, yy, .8 * s, color, .68 * a);
                    m.Line(x + sign * w * .73, yy + .25 * h, x + sign * w, yy, .51 * s, Flash, .94 * a);
                    if (row == -1)
                    {
                        m.Line(x, yy + h * .53, x + sign * w * .63, yy - .10 * h, .61 * s, Flash, .81 * a);
                        m.Line(x, yy - h * .62, x + sign * w * .63, yy - .10 * h, .61 * s,
                               sign < 0 ? Green : Plasma, .81 * a);
                    }
                }
                if (row < 1)
                    m.Line(x, yy + h, x, yy + h + 2 * s, .73 * s, Flash, .74 * a);
            }
            Pin(m, x, y - 2.5 * s, s * 1.21, Mint, a * .91);
        }

        static void Transfer(Marks m, bool paste, double u, double a)
        {
            double open = paste ? Ease((u - .04) / .72) : 1 - Ease(u / .76);
            double dock = 1 - Ease((open - .16) / .81);
            for (int i = 0; i < 12; i++)
            {
                int side = (i & 1) == 0 ? 1 : -1, lane = i / 2;
                int k = i * 157 + 19;
                double r = Marks.Rand(k);
                double p = Ease((u - .18 * r) / .64);
                double spread = paste ? p : 1 - p;
                double distance = 10 + 20 * r, angle = (lane - 2.5);
                double rx = side * (5 + spread * distance);
                double ry = angle * (1.6 + spread * 5.9);
                if (paste)
                {
                    rx = side * (2 + spread * (7 + lane * 4.6));
                    ry = (lane % 3 - 1) * (3 + spread * 12) + spread * (lane - 2.5) * 1.5;
                }
                double change = Math.Sin(Math.PI * spread);
                ry -= change * (paste ? 8 : 2.1) * r;
                double f = Ease(spread / .32) * a * (.72 + .28 * change);
                if (f < .008)
                    continue;
                int hue = i % 3 == 1 ? Plasma : Mint;
                double dir = side * (paste ? -1 : 1), tail = 2 + change * (3 + 7 * r);
                double y0 = ry + .53 * dir * tail * Math.Sign(angle) * side;
                Wire(m, rx + dir * 2, ry, rx + dir * tail, ry, hue, f * .57);
                if (i % 3 != 0)
                {
                    Wire(m, rx + dir * tail, ry, rx + dir * tail * 1.53, y0, hue, f * .40);
                    m.Line(rx + dir * tail * 1.53, y0, rx + dir * (tail * 1.53 + 4), y0, .72, Shift, f * .48);
                }
                m.Symbol(rx, ry, .82 + .49 * spread, k, hue, f);
                if (i % 4 == 0)
                    m.Light(rx, ry, 6, Green, f * .63);
            }
            Packet(m, 0, 0, .88 + .38 * dock, dock, a * (.26 + .74 * dock));
            double touch = Ease(1 - Math.Abs(u - (paste ? .19 : .59)) / .22);
            Pin(m, 0, -4.5, 1.1 + 2 * touch, Plasma, touch * a);
        }

        // A broken strip of time. A bright reverse read-head catches
        // successive cuts from right to left and sews both helices together.
        static void Rollback(Marks m, double u, double a)
        {
            double head = 26 - 52 * Ease((u - .025) / .72);
            m.Line(-19, 0, 19, 0, .72, Grid, .86 * a);
            double turn = (1 - Ease(u / .75)) * 5.4;
            double settled = Ease((u - .34) / .36);
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < 19; i++)
                {
                    double px = -22.5 + i * 2.5, phase = px * .184 + turn;
                    double ht = 4.6 + 3.3 * Math.Cos(.109 * px);
                    double f = Ease((head - px + 2) / 10);
                    double dx = f * (Marks.Rand(53 + i / 3) - .6) * 12;
                    double dy = f * (Marks.Rand(289 + i / 3) - .48) * 18;
                    double x = px + dx;
                    double y = dy + ht * Math.Sin(phase);
                    int sign = pass == 0 ? -1 : 1;
                    double yy = dy + sign * (y - dy);
                    double h = sign * (ht * Math.Sin(phase + .38));
                    double z = .5 + .5 * sign * Math.Cos(phase);
                    double glow = a * (.45 + .55 * z);
                    int hue = pass == 0 ? Plasma : Mint;
                    if (pass == 0)
                    {
                        m.Line(x, yy, x, y, 1.04, Grid, .6 * a);
                        m.Line(x, yy, x, y, 2.22, Plasma, .079 * a);
                        m.Line(x, yy, x, y, .59, i % 3 == 0 ? Plasma : Pool, .57 * a);
                        if (i % 3 == 1)
                        {
                            m.Line(x, yy - 2, x, yy + 1, .64, Shift, .74 * a);
                            m.Line(x - 5 * f, yy, x + 2 * f, yy, .91, Shift, .59 * a * f);
                        }
                    }
                    m.Line(x - .26, yy, x + 2, dy + h, 3.85, hue, .1 * glow);
                    Wire(m, x - .26, yy, x + 2, dy + h, hue, glow);
                    if (z > .78)
                        m.Point(x, yy, .63, Flash, glow);
                    if (i % 4 == 0)
                        m.Light(x, yy, 6.32, hue, glow * .56);
                }
            }
            double h0 = 8 + 3.7 * (1 - settled);
            double scan = a * (1 - Ease((u - .59) / .25));
            for (int j = -1; j <= 1; j += 2)
            {
                double y = j * h0;
                Wire(m, head + 1, 0, head + 6, y, Mint, scan);
                m.Line(head + 2, 0, head + 8, y, .79, Plasma, scan * .72);
                m.Line(head + 6, y, head + 12, y, .69, Plasma, scan * .60);
            }
            Pin(m, head + 1, 0, 1.95, Plasma, scan);
            m.Light(head, 0, 15, Mint, scan * .49);
            m.Line(-23, 0, 19, 0, .63, Flash, settled * a * .66);
        }

        // Four pin banks move current into the same etched, bevelled die.
        // The separate arrival times keep the lock legible at cursor scale.
        static void Interlock(Marks m, double u, double a)
        {
            double connect = Ease((u - .03) / .44);
            double pulse = Ease((u - .25) / .18) * (1 - Ease((u - .43) / .28));
            double depth = 1 - Ease((u - .20) / .43);
            double core = a * (.55 + .45 * connect);
            for (int bank = 0; bank < 4; bank++)
            {
                int sx = (bank % 2 == 0 ? 1 : -1), sy = bank < 2 ? -1 : 1;
                for (int lane = 0; lane < 4; lane++)
                {
                    int k = bank * 91 + lane * 7;
                    double v = Ease((u - .029 * lane - .022 * (bank % 2)) / .41);
                    double current = 1 - v;
                    double delta = (lane - 1.5) * 3.3;
                    double x = sx * (6.1 + delta + depth * 3.7), y = sy * (6.1 - delta + depth * 3.7);
                    double run = 4 + 6 * Marks.Rand(k);
                    double x2 = x + sx * run, y2 = y + sy * run * .65;
                    double dx = lane < 2 ? 0 : 1, dy = 1 - dx;
                    double end = x2 + sx * dx * 7, baseY = y2 + sy * dy * 6;
                    int trace = (bank + lane) % 3 == 0 ? Plasma : Mint;
                    double f = a * (.64 + .36 * Marks.Rand(k + 7)) * (.37 + .63 * (1 - Ease((u - .3) / .5)));
                    m.Line(x, y, x2, y2, 2.73, trace, f * .13);
                    Wire(m, x, y, x2, y2, trace, f);
                    Wire(m, x2, y2, end, baseY, trace, f * .72);
                    m.Line(x2, y2, x2 + sx * dx * 2, y2 + sy * dy * 2, 1, Flash, .83 * f);
                    m.Line(end, baseY, end + sx * 1.6, baseY + sy * 1.4, .85, trace, .87 * f);
                    m.Point(end + sx * 1.6, baseY + sy * 1.4, .99, Grid, f);
                    m.Point(end + sx * 1.6, baseY + sy * 1.4, .58, Flash, f);
                    if (lane == 2)
                    {
                        double tap = x2 + sx * 3;
                        m.Line(x2, y2, tap, y2 + sy * 2, .57, Plasma, f * .73);
                        m.Symbol(tap + sx * 2, y2 + sy * 3.5, .76, bank + 340, Plasma, f * .86);
                    }
                    double xx = x + sx * run * current, yy = y + sy * run * .65 * current;
                    m.Line(xx, yy, xx + 1.9 * sx, yy + 1.24 * sy, 1.11, Flash, a * (1 - connect));
                    if (lane == 1)
                        Pin(m, xx, yy, 1.14, trace, f * (1 - pulse));
                }
            }
            m.Light(0, 0, 25, Mint, core * (.31 + pulse * .62));
            for (int side = -1; side <= 1; side += 2)
            {
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    double y = side * depth * 4;
                    double reach = 11;
                    m.Line(0, y + side * reach, sign * reach, y, 5.84, Mint, core * .11);
                    m.Line(0, y + side * 5.99, sign * 5.99, y, 2.42, Grid, core * .76);
                    m.Line(0, y + side * reach, sign * reach, y, 3.11, Grid, core);
                    m.Line(0, y + side * reach, sign * reach, y, 1.25, side < 0 ? Plasma : Mint, core);
                    m.Line(0, y + side * 8.65, sign * 8.65, y, .70, Green, core * .82);
                    m.Line(sign * 3.84, y + side * 4.9, sign * 6.7, y + side * 2, .8, Flash, core * .91);
                }
            }
            m.Symbol(0, 0, 1.62, 61, Flash, core);
            for (int n = 0; n < 2; n++)
            {
                int side = n == 0 ? -1 : 1;
                m.Line(0, side * 13, 0, side * 18, .75, Mint, core * .65);
                m.Line(-1.3, side * 15, 1.3, side * 15, .68, Plasma, core);
            }
            Pin(m, 0, 0, 1 + 1.51 * pulse, Mint, pulse * a);
            m.Line(-21, 0, 21, 0, .71, Flash, a * pulse * .61);
        }

        internal static void Gesture(Marks m, GestureKind kind, double u, double a)
        {
            if (kind >= GestureKind.Click1 && kind <= GestureKind.Click6)
                Click(m, (int)kind - (int)GestureKind.Click1, u, a);
            else if (kind == GestureKind.Scroll)
                Cascade(m, u, a);
            else if (kind == GestureKind.CrossDisplays)
                Handoff(m, u, a);
            else if (kind == GestureKind.CopyHold)
                Packet(m, 9, -9, .67, u, a);
            else if (kind == GestureKind.Save)
                Interlock(m, u, a);
            else if (kind == GestureKind.Undo)
                Rollback(m, u, a);
            else
                Transfer(m, kind == GestureKind.Paste, u, a);
        }
    }
}
