// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;

namespace WispDesktop
{
    internal static partial class Kaleidoscope
    {
        internal static void Gesture(Marks m, Graphics g, GestureKind kind, double u, double a, float scale)
        {
            // Extinguish the glass faces and their glints together before
            // the next pass takes this slot during continuous scrolling.
            if (kind == GestureKind.Scroll)
                a *= 1 - EdgeCanvas.Smooth((u - .675) / .266);
            if (kind == GestureKind.Copy)
                g.ScaleTransform(-1, 1);
            if (kind != GestureKind.Copy && kind != GestureKind.Paste && kind != GestureKind.CopyHold)
                Project(m, kind, u, a, scale);
            if (kind >= GestureKind.Click1 && kind <= GestureKind.Click6)
                Seed(m, (int)kind - (int)GestureKind.Click1, u, a);
            else if (kind == GestureKind.Copy || kind == GestureKind.Paste)
                Refract(m, kind == GestureKind.Copy ? 1 - u : u, a);
            else if (kind == GestureKind.Save)
                Knot(m, u, a);
            else if (kind == GestureKind.Undo)
                UndoTrail(m, u, a);
            else if (kind == GestureKind.Scroll)
                Helix(m, u, a);
            else if (kind == GestureKind.CrossDisplays)
                Mirrors(m, u, a);
            else if (kind == GestureKind.CopyHold)
            {
                double t = 2.5 * u + .8;
                Prism(m, 0, -1.5 * Math.Sin(4 * t), 6.4 + .51 * Math.Cos(7 * t), t, .89 + .37 * u, .87 * a);
                Glitter(m, -3, .9, 1.98, t, .58 + u, a);
            }
        }

        static void Prism(Marks m, double x, double y, double r, double turn, double h, double a)
        {
            PointF center = At(x + r * .22 * Math.Cos(3 * turn), y + r * .13 * Math.Sin(2 * turn));
            m.Light(x, y, 2.12 * r, Hue(h), a * .56);
            PointF start = Polar(x, y, r, turn);
            for (int i = 0; i < 3; i++)
            {
                PointF end = Polar(x, y, r, turn + (i + 1) * Tau / 3);
                double hue = h + i * .31;
                int tint = Hue(hue);
                PointF l = Between(start, center, .17), v = Between(end, center, .17);
                PointF shard = Between(Between(l, v, .55), center, .43);
                m.Facet(start, center, end, Mix(tint, Blue, .33), a * .61);
                m.Facet(l, v, shard, tint, a * .68);
                m.Facet(start, v, end, Mix(tint, White, .53), a);
                m.Facet(l, center, v, 0x1C0A4F, a * .37);
                if (r > 7)
                {
                    double flare = a * EdgeCanvas.Smooth((r - 7) / 6);
                    double f = .44 + .32 * Math.Sin(7 * turn + i);
                    PointF top = Between(start, end, f);
                    PointF point = Between(start, center, .64);
                    PointF low = Between(l, v, f * .76);
                    m.Facet(top, low, center, Mix(tint, White, .27), flare * .68);
                    m.Facet(point, low, center, Hue(hue - .2), flare * .77);
                    Ray(m, point, low, .49, tint, flare);
                    Ray(m, top, center, .45, Mix(tint, White, .61), flare);
                    Ray(m, l, top, .66, White, flare);
                    m.Light(top.X, top.Y, r * .35, tint, .72 * flare);
                }
                Ray(m, start, center, .53, Mix(Hue(hue - .16), White, .44), a * .92);
                Ray(m, start, end, .87, tint, a);
                Ray(m, start, Between(start, end, .55), .61, White, a);
                m.Point(start.X, start.Y, r * .063, White, a);
                start = end;
            }
            m.Light(center.X, center.Y, r * .6, Hue(h + .43), a * .81);
        }

        // A single pulse through a three-sided prism, reversed for copy.
        static void Refract(Marks m, double u, double a)
        {
            double bloom = 1 - Math.Pow(1 - u, 3);
            double extent = 10 + 47 * bloom;
            double yaw = -.28 + 1.63 * u;
            double size = 6.5 + 11.1 * Math.Sin(Math.PI * Math.Pow(u, .77));
            double spread = .28 + 1.28 * u, light = a * (1 - EdgeCanvas.Smooth((u - .61) / .4));
            double hue = .71 + .42 * u;
            for (int j = -1; j <= 1; j++)
            {
                double y = j * spread * 3.6;
                double twist = 6 * Math.Sin(9 * u + j);
                int tint = j == 0 ? White : Hue(hue + j * .27);
                m.Bend(-extent, 1.67 * y, -33, -y - 11 * u + twist, -16, 1.91 * y - twist, 1, 0, 3.7, tint, light * .17);
                m.Bend(-extent, 1.67 * y, -33, -y - 11 * u + twist, -16, 1.91 * y - twist, 1, 0, .89, tint, light * .91);
            }
            for (int i = -4; i <= 4; ++i)
            {
                double shift = Math.Sin(i * .26);
                double h = hue + i * .097;
                double theta = shift * spread - .14;
                double w = 1.12 - .19 * shift;
                double b = 8.6 * Math.Sin(6.7 * u + i * .43);
                double v = 15.4 * Math.Cos(4.8 * u - i * .39);
                PointF far = Polar(0, 0, extent * (.82 + EdgeCanvas.Seed(i) * .17), theta);
                int color = Hue(h);
                m.Bend(1, 0, 11, i * 1.09 + b, 27, -7.2 * shift + 12 * u + v, far.X, far.Y, w * 2.7,
                       color, .28 * light);
                m.Bend(1, 0, 11, i * 1.09 + b, 27, -7.2 * shift + 12 * u + v, far.X, far.Y, w * .72,
                       Mix(color, White, .16), .89 * light);
                double near = .21 + .65 * bloom;
                PointF mote = Polar(0, 0, (extent - 2) * near, theta + .24 * Math.Sin(i + 8 * u));
                m.Light(mote.X, mote.Y, 3.4, color, .64 * light);
                m.Point(mote.X, mote.Y, .62, White, .86 * light);
                Splinter(m, far, theta - .62 + u, 3.8 - .84 * u, 1.35, h, a * (.58 + .36 * bloom));
                if ((i & 1) == 0)
                    Glitter(m, far.X, far.Y, 1.4 + EdgeCanvas.Seed(23 + i), yaw, h, a * .92);
            }
            Prism(m, 0, 0, size, -Tau * .25 + yaw, hue, a);
            for (int i = 0; i < 15; i++)
            {
                double v = EdgeCanvas.Seed(13 * i);
                double z = (1 - v) * 1.34;
                PointF p = Polar(0, 0, (size + 4 + v * 11) * (.81 + u * .31), yaw + i * 2.41 + z);
                Splinter(m, p, yaw + i * 1.75, 1.46 - .68 * v, .52, hue + v, a * .73);
            }
            double f = (1 - u) * 44;
            Glitter(m, -f, Math.Sin(u * 4) * -2.3, 5.21, -.07, hue, a);
        }

        static void Seed(Marks m, int variant, double u, double a)
        {
            double arc = variant * .57, hue = variant * .164 + u * .53;
            double t = 1 - Math.Pow(1 - u, 3);
            double core = a * (1 - EdgeCanvas.Smooth((u - .14) / .52));
            double turn = arc + (variant % 2 == 0 ? 1 : -1) * (t - .25);
            double span = 3 + (13 + 2 * (variant % 3)) * t;
            m.Light(0, 0, span * 1.17, Hue(hue), .58 * core);
            if (variant == 1)
                Cube(m, span, turn, hue, core);
            else if (variant == 4)
                Stair(m, span, turn, hue, core);

            int petals = 3 + variant % 4;
            for (int j = 0; j < petals; j++)
            {
                double b = turn + Tau * j / petals;
                double h = hue + j / (double)petals;
                PointF ridge = Polar(0, 0, span * (.74 + .14 * Math.Cos(variant)), b);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    double theta = b + sign * (.25 + .39 * t) * 5 / petals;
                    if (variant == 0 || variant == 3)
                    {
                        PointF tip = Polar(0, 0, span * .34, theta);
                        PointF end = Polar(0, 0, span * (1 + .32 * u), theta - sign * .14);
                        m.Facet(tip, ridge, end, Hue(h + .13 * sign), core * .24);
                        Ray(m, tip, end, .62, Hue(h - .08 * sign), .66 * core);
                        Ray(m, ridge, end, .48, White, core * .88);
                    }
                    double distance = (18 + 9 * EdgeCanvas.Seed(21 * j + 3 * variant + sign)) * t;
                    PointF dust = Polar(0, 0, distance, theta + Math.Sin(b + u) * .22);
                    Splinter(m, dust, theta + sign * .97 * u, 1.11 + 1.27 * t, .85, h, a * .86);
                }
                if (j % 2 == 0)
                    Glitter(m, ridge.X, ridge.Y, 1.83, arc, h + .22, a);
            }
            Glitter(m, 0, 0, 4.52 * (1 - t), arc, hue + .62, core);
        }

        // Rotate a tesseract in two perpendicular planes before projecting.
        static void Cube(Marks m, double span, double turn, double hue, double a)
        {
            if (a < .01)
                return;
            double co = Math.Cos(turn), si = Math.Sin(turn);
            double cy = Math.Cos(turn * 1.68), sy = Math.Sin(turn * 1.68);
            var vertices = new PointF[16];
            for (int i = 0; i < 16; i++)
            {
                int x = (i & 1) == 0 ? -1 : 1, y = (i & 2) == 0 ? -1 : 1;
                int z = (i & 4) == 0 ? -1 : 1, w = (i & 8) == 0 ? -1 : 1;
                double depth = z * cy + y * sy;
                double size = span * 1.31 / (3.41 - (w * co + x * si) * .87 - .37 * depth);
                double dx = x * co - w * si + depth * .33;
                double dy = y * cy - z * sy + depth * .41;
                PointF p = vertices[i] = At((dx - dy * .24) * size, (dy + dx * .24) * size);
                int tint = Hue(hue + i * .118);
                for (int bit = 1; bit < 16; bit *= 2)
                {
                    if ((i & bit) == 0)
                        continue;
                    var q = vertices[i ^ bit];
                    Ray(m, q, p, 1.7, Blue, a * .26);
                    Ray(m, q, p, .73, tint, a);
                    Ray(m, q, Between(q, p, .49), .45, White, a * .78);
                }
                if (i % 5 == 0)
                    Glitter(m, p.X, p.Y, 2.42, turn, hue + i * .11, a);
                else
                    m.Point(p.X, p.Y, .67, White, a);
            }
        }

        static void Stair(Marks m, double span, double turn, double hue, double a)
        {
            if (a < .01)
                return;
            for (int i = 0; i < 3; i++)
            {
                double theta = turn + i * Tau / 3;
                double next = theta + Tau / 3;
                PointF l = Polar(0, 0, span * 1.12, theta);
                PointF r = Polar(0, 0, span * 1.12, next);
                PointF p = Polar(0, 0, span * .43, theta);
                PointF q = Polar(0, 0, span * .43, next);
                PointF corner = Between(l, r, .205);
                PointF tip = Between(l, r, .80);
                int tint = Hue(hue + i * .33);
                m.Facet(l, p, corner, Mix(Blue, tint, .34), a * .91);
                m.Facet(corner, p, q, tint, a * .91);
                m.Facet(corner, r, q, Mix(tint, Blue, .58), a * .74);
                Ray(m, l, r, 1.26, Blue, a);
                Ray(m, l, tip, .73, White, a);
                Ray(m, corner, q, .81, White, a * .94);
                Ray(m, p, q, .64, White, a * .74);
                Glitter(m, l.X, l.Y, 2.89, theta, hue + i * .33, a);
            }
        }

        static void Knot(Marks m, double u, double a)
        {
            double burst = EdgeCanvas.Smooth((u - .25) / .44);
            m.Light(0, 0, 49, Hue(.22 + .47 * u), .31 * a);
            for (int j = 0; j < 3; j++)
            {
                double theta = Tau / 3 * j - .91;
                double r = 24 + 9 * Math.Cos(4.28 * u + .96);
                PointF tip = Polar(0, 0, r, theta + u - .91);
                Glitter(m, tip.X, tip.Y, 3.57, theta, u + j * .34, a);
                double phi = theta - .42 + .68 * u;
                PointF p = Polar(0, 0, 40, phi);
                PointF q = Polar(0, 0, 40, phi + Tau / 3);
                PointF b = Polar(0, 0, 51, phi + Tau / 6);
                m.Bend(p.X, p.Y, b.X, b.Y, b.X, b.Y, q.X, q.Y, .47, Hue(.42 * u + j * .31), .7 * burst * a);
            }
            Prism(m, 0, 0, 3 + 3 * burst, -1.51 + u, .72 + u, a);
            for (int j = 0; j < 21; j++)
            {
                double z = EdgeCanvas.Seed(j * 37);
                double v = j * 2.4 + u * (1 + .53 * z);
                PointF p = Polar(0, 0, 36 + 19 * burst * z, v);
                Splinter(m, p, v * .51 + u * 3, .43 + z * 2, .34 + z, z + u, .91 * a * burst);
            }
        }

        static void UndoTrail(Marks m, double u, double a)
        {
            double collapse = EdgeCanvas.Smooth((u - .43) / .53);
            double turn = .91 - 3.21 * u - .69 * collapse;
            double r = 41 * (1 - .65 * collapse);
            m.Light(0, 0, r * 1.42, Hue(.4 + u), a * .37);
            Glitter(m, 0, 0, 4 + 2 * collapse, turn, .52 + u, a);
            for (int i = 0; i < 24; ++i)
            {
                double v = i / 24.0;
                double angle = turn - Tau * v;
                double brightness = .61 + .34 * Math.Cos(5.4 * v - turn);
                double radius = r + 7 + 3 * Math.Cos(2 * angle + turn);
                PointF p = Polar(0, 0, radius, angle);
                double h = .36 * u + v;
                Splinter(m, p, angle + .96, i % 3 == 0 ? 3.31 : 1.42, 1.1, h, a * brightness);
                if (i % 6 == 0)
                    Glitter(m, p.X * .73, p.Y * .73, 3.04, angle, h, a);
            }
        }

        static void Helix(Marks m, double u, double a)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                Cut head = Strand(u, 0, side);
                double tilt = side * .34 * Math.Sin(9.5 * u);
                Glitter(m, head.X, head.Y, 4.24, -.71 + tilt, head.Tone, a * head.Light);
                Splinter(m, At(head.X, head.Y - 1), 1.57 + tilt, 7.4, 2.38, head.Tone, a * head.Light);
                for (int j = 0; j < 19; j++)
                {
                    double v = (j + .39) / 20;
                    Cut hit = Strand(u, v, side, (j & 1) == 0 ? -1 : 1);
                    double fade = a * hit.Light;
                    double spin = j * 2.27 + u * 6.36;
                    double x = hit.X + side * (1.9 + 3.32 * Math.Sin(spin));
                    double radius = .35 + .85 * Math.Abs(Math.Sin(spin));
                    Splinter(m, At(x, hit.Y), spin, 2.5 * radius, .93 * radius, hit.Tone + .3, fade);
                    if (j % 4 == 1)
                        Glitter(m, hit.X, hit.Y, 2.04, spin, hit.Tone + .17, fade);
                    m.Light(hit.X, hit.Y, 6.5, Hue(hit.Tone), fade * .39);
                }
            }
        }

        // A wave traverses both apertures. The two halves always occupy
        // the same phase when the desktop splits them across displays.
        static void Mirrors(Marks m, double u, double a)
        {
            double open = Math.Sin(u * Math.PI), half = 18 + 10 * open;
            for (int side = -1; side <= 1; side += 2)
            {
                double bloom = .46 + .53 * Math.Cos((2 * u - 1 - .49 * side) * Math.PI);
                double hue = .27 * side + u * .81;
                double size = 23 + 12 * open;
                m.Light(half * side, 0, size, Hue(hue), a * (.41 + .31 * bloom));
                for (int j = 0; j < 18; j++)
                {
                    double theta = .13 + j * 2.4 + 3.2 * u;
                    double d = Math.Sin(theta), r = Math.Cos(theta);
                    double x = half + d * (6.3 + 11 * open + 4.42 * Math.Sin(3 * theta + 5 * u));
                    double y = (size + 6.21 * EdgeCanvas.Seed(j)) * r;
                    if (j % 4 == 0)
                        Glitter(m, side * x, y, 2.38, theta, hue + .16 * j, a);
                    else
                        Splinter(m, At(side * x, y), theta * .7, 2.14, .82, hue + .23 * j, .81 * a);
                }
            }

            for (int i = -3; i <= 3; i++)
            {
                double h = i * .092 + u * .86;
                double shift = 6 * Math.Sin(i * .66 + u * 5.71);
                double y = i * 4 * open, bow = (2.7 + 7.2 * open) * i;
                double phase = EdgeCanvas.Smooth((u - .042 * (i + 3)) / .67);
                double z = 2 * phase - 1, x = z * (half + 22);
                int tint = Hue(h);
                double op = a * (.64 + .33 * Math.Cos(i * .57));
                m.Bend(-half, -y, -half * .67, bow + shift, half * .67, -bow + shift, half, y,
                       .72, tint, op);
                double rise = Math.Sin(phase * Math.PI) * (shift - y * z);
                double angle = .37 * Math.Cos(i + 5 * u) + y * .026;
                Splinter(m, At(x, rise), angle, i == 0 ? 7.25 : 4.12, 1.57, h, op);
                double tail = 19 * (1 - z * z);
                m.Line(x - tail, rise - angle * tail, x, rise, 1.03, tint, op * .76);
                if (i == 0)
                    Glitter(m, x, rise, 5.43, angle, h, a);
            }
        }
    }
}
