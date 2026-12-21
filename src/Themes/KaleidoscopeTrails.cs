// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;

namespace WispDesktop
{
    internal static partial class Kaleidoscope
    {
        internal static void Switch(Marks m, double reach, double u, double a)
        {
            int count = Math.Max(14, Math.Min(76, (int)(reach / 13)));
            double pulse = Math.Sin(Math.PI * EdgeCanvas.Smooth(u));
            for (int side = -1; side <= 1; side += 2)
            {
                double height = 0, depth = 0, x = 0;
                for (int i = 1; i <= count; i++)
                {
                    double t = i / (double)count;
                    double xx = t * reach;
                    double yaw = xx * .027 - u * 8;
                    double y = pulse * (3.2 * Math.Sin(yaw) + 1.37 * Math.Sin(yaw * 2.3));
                    double w = (1.11 + pulse * 2.71) * Math.Cos(1.46 * yaw);
                    double hue = .67 + .36 * u + xx * .0036 + .14 * Math.Sin(yaw);
                    double opacity = a * (1 - .38 * t);
                    m.Line(x * side, height, xx * side, y, 4.1, Hue(hue), .33 * opacity);
                    m.Line(x * side, height + depth, xx * side, y + w, .73, Hue(hue + .48), .88 * opacity);
                    m.Line(x * side, height, xx * side, y, .79, Mix(Hue(hue), White, .51), opacity);
                    if (i % 4 == 3)
                        Splinter(m, At(xx * side, y + w), yaw * .73, 1.33 + 1.24 * pulse, .67, hue, opacity);
                    x = xx;
                    height = y;
                    depth = w;
                }
            }
            Glitter(m, 0, 0, 4.11, u * .42, u, a * (1 - u));
        }

        internal static void Select(Marks m, Rectangle box, int row, double age, double s, bool reverse,
                                    double a)
        {
            double y = box.Top, z = box.Bottom;
            double start = reverse ? box.Right : box.Left, end = reverse ? box.Left : box.Right;
            double hue = row * .19 + age * .062 + .74;
            int n = Math.Max(1, Math.Min(20, (int)(box.Width / (9 * s))));
            for (int j = 0; j < n; j++)
            {
                double t = j / (double)n;
                double x = start + (end - start) * t, xx = x + (end - start) / n;
                int tint = Hue(hue + t * .64);
                m.Line(x, y, xx, y, s * .79, tint, .81 * a);
                m.Line(x, z, xx, z, s * 2.13, Blue, .27 * a);
                m.Line(x, z, xx, z, s * .82, Hue(hue - t * .63), a);
            }
            double scan = .5 - .5 * Math.Cos(age * 1.72 + .24 * row);
            double dot = start + (end - start) * scan;
            Glitter(m, dot, z, s * 1.74, age * .77, hue, a);
            double sign = reverse ? -1 : 1;
            for (int side = -1; side <= 1; side += 2)
            {
                double x = side > 0 ? end : start;
                m.Line(x, y, x, z, s * 1.72, Blue, .37 * a);
                m.Line(x, y, x, z, s * .69, Mix(Hue(hue + .14 * side), White, .43), a);
                double length = Math.Min(box.Width * .39, 8.23 * s);
                double corner = side > 0 ? z : y;
                var edge = At(x - sign * side * length, corner);
                var fold = At(x + sign * side * 1.48 * s, corner + side * 1.53 * s);
                var tip = At(x, corner - side * 1.24 * s);
                m.Facet(edge, fold, tip, Hue(hue + side * .12), .68 * a);
                Ray(m, edge, fold, s * .53, White, .86 * a);
                if (side > 0 && row == 0)
                {
                    double theta = .59 + .22 * Math.Sin(age * 1.63);
                    Splinter(m, fold, reverse ? Tau * .5 - theta : theta, 3.37 * s, 1.42 * s, hue, a);
                    Glitter(m, fold.X, fold.Y, 1.46 * s, -.71, hue + .34, a);
                }
            }
        }

        internal static void Wake(Marks m, double x, double y, double s, int kind, double u, double a)
        {
            double hue = .57 + .18 * kind + .47 * u;
            double angle = 1.9 * kind + 1.3 * u;
            double r = (1.22 + .46 * kind) * s * (1 - .41 * u);
            if (kind > 1)
            {
                m.Light(x, y, r * 2.45, Hue(hue + .23), a * .43);
                Glitter(m, x, y, r, angle, hue, a);
                PointF echo = Polar(x, y, r * 2.4, angle + .27);
                Splinter(m, echo, angle, r * .66, .51 * s, hue + .51, a * .61);
            }
            else
            {
                if (kind == 1)
                    m.Light(x, y, s * 3.42, Hue(hue), .51 * a);
                m.Line(x - r, y - r * .27, x + r, y + r * .27, 1.13 * s, Hue(hue), a);
                m.Point(x, y, .48 * s, White, a);
            }
        }

        internal static void Ribbon(Marks m, PointF p, PointF q, double s, double d, double age,
                                    double a, bool accent, bool up)
        {
            double dx = q.X - p.X, dy = q.Y - p.Y;
            double length = Math.Sqrt(dx * dx + dy * dy);
            if (length < .01)
                return;
            double nx = -dy * s / length, ny = dx * s / length;
            double theta = d * .053 + 2.55 * age;
            double h = .66 + .0045 * d + .12 * Math.Sin(.43 * theta) + .44 * age;
            double w = (up ? 5.7 : 4.47) * Math.Sin(theta);
            double v = (up ? 5.7 : 4.47) * Math.Sin(theta + length * .053 / s);
            PointF tip = At(q.X + nx * w, q.Y + ny * w);
            PointF root = At(p.X + nx * v, p.Y + ny * v);
            m.Facet(p, tip, q, Hue(h), .53 * a);
            m.Facet(p, tip, root, Hue(h + .11), .49 * a);
            Ray(m, root, tip, s * .81, Hue(h + .36), a);
            Ray(m, p, q, s * 5.6, Hue(h + .12), .29 * a);
            Ray(m, p, q, s * 1.58, Mix(Hue(h), White, .39), a);
            m.Line(p.X - nx * v, p.Y - ny * v, q.X - nx * w, q.Y - ny * w, s * .72, Hue(h + .51),
                   .87 * a);
            if (accent)
            {
                double lift = (up ? 4.5 : 1.87) * age;
                Glitter(m, tip.X + nx * lift, tip.Y + ny * lift, s * 2.07, theta, h + .49, a);
                Splinter(m, At(q.X - nx * w, q.Y - ny * w), Math.Atan2(dy, dx), s * 2.13, s, h, a);
            }
        }

        internal static void Follow(Marks m, double x, double y, double nx, double ny, double tail,
                                    double s, double t, double a, bool page, bool quiet)
        {
            double theta = Math.Atan2(ny, nx);
            double hue = .64 + t * .37;
            int count = page ? 17 : 7;
            for (int side = -1; side <= 1; side += 2)
            {
                double ox = x, oy = y;
                for (int i = 1; i <= count && tail >= .28; i++)
                {
                    double u = i / (double)count;
                    double swing = u * (page ? 8.47 : 4.29) + t * 3;
                    double off = Math.Sin(u * .5 * Tau) * s * side * (1 + (page ? 2.48 : .91) * Math.Sin(swing));
                    double xx = x - nx * u * tail - ny * off, yy = y - ny * u * tail + nx * off;
                    int tint = Hue(hue + u * .48 + side * .14);
                    m.Line(ox, oy, xx, yy, s * 1.62, tint, a * (1 - u) * .67);
                    m.Line(ox, oy, xx, yy, s * .57, Mix(tint, White, .56), a * (1 - u));
                    ox = xx;
                    oy = yy;
                }
            }
            double width = (quiet ? 1.6 : 3.2) * s;
            m.Light(x, y, width * 2.32, Hue(hue), a * .75);
            Splinter(m, At(x, y), theta, width, width * .49, hue, a);
        }

        internal static void Badge(Marks m, double reach, double t, double a)
        {
            int x = (int)Math.Ceiling(reach + 2);
            int steps = Math.Max(10, (int)Math.Ceiling(reach / 1.67));
            EdgeCanvas c = Prepare(x, 16, steps, 3);
            double phase = t * .31, hue = .73 + phase * .097;
            for (int side = -1; side <= 1; side += 2)
                for (int pass = 0; pass < 2; pass++)
                {
                    for (int j = 0; j <= steps; j++)
                    {
                        double u = j / (double)steps;
                        double twist = Math.Cos(u * 9.81 + phase + pass * 3.12);
                        double y = (4.91 * twist - 1.48 * Math.Sin(18 * u - phase)) * Math.Sin(u * Math.PI);
                        double width = (2.93 + 1.76 * Math.Cos(u * 23 - phase)) * (1 - u);
                        double h = hue + u * .56 + pass * .47 + .17 * twist;
                        path[j] = new Cut(side * u * reach, y, width, h, a * (.7 + .28 * pass));
                    }
                    Strip(c, 0, steps);
                }
            double r = Math.Min(11.6, reach * .49);
            Lens(c, x, 16, r, phase - .17, hue, .1, a * 1.14);
            m.Project(c);
            for (int side = -1; side <= 1; side += 2)
                for (int i = 1; i < 2 + reach / 25; i++)
                {
                    double f = EdgeCanvas.Seed(17 * i);
                    double xx = side * reach * (.16 + f * .81);
                    double y = Math.Cos(i * 5.2 + phase) * (4.2 + 3.63 * f);
                    Glitter(m, xx, y, .77 + 1.28 * f, phase + .51, hue + f, a * (.68 + f * .31));
                }
        }

        internal static void Panel(Marks m)
        {
            Prism(m, 20, 19, 7.6, -.65, .71, .98);
            Glitter(m, 116, 46, 3.3, .54, .12, .93);
            for (int i = 0; i < 17; i++)
            {
                double x = 34 + i * 9.36;
                Splinter(m, At(x, 4.8), -.28, 3.71, .76, .073 * i, .56);
            }
        }
    }
}
