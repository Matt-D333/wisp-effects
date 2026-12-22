// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;

namespace WispDesktop
{
    internal static partial class Kaleidoscope
    {
        static PointF At(double x, double y)
        {
            return new PointF((float)x, (float)y);
        }

        static PointF Polar(double x, double y, double r, double angle)
        {
            return At(x + r * Math.Cos(angle), y + r * Math.Sin(angle));
        }

        static PointF Between(PointF p, PointF q, double t)
        {
            return At(p.X + (q.X - p.X) * t, p.Y + (q.Y - p.Y) * t);
        }

        static void Ray(Marks m, PointF p, PointF q, double width, int rgb, double a)
        {
            m.Line(p.X, p.Y, q.X, q.Y, width, rgb, a);
        }

        static void Glitter(Marks m, double x, double y, double radius, double theta, double hue, double a)
        {
            if (a < .015 || radius < .18)
                return;
            int color = Hue(hue);
            double dx = radius * Math.Cos(theta), dy = radius * Math.Sin(theta);
            m.Light(x, y, 2.2 * radius, color, a * .81);
            m.Line(x - dx, y - dy, x + dx, y + dy, .32 + radius * .17, color, a);
            m.Line(x + .71 * dy, y - .71 * dx, x - .71 * dy, y + .71 * dx, .28 + radius * .11, White, a);
            m.Point(x, y, .14 + .19 * radius, White, a);
        }

        static void Splinter(Marks m, PointF center, double angle, double length, double width,
                             double hue, double a)
        {
            if (a < .014 || length < .19)
                return;
            double x = center.X, y = center.Y;
            PointF tip = Polar(x, y, length, angle), tail = Between(tip, center, 1.71);
            PointF left = Polar(x, y, width, angle + Tau / 4), right = Between(left, center, 1.64);
            m.Facet(tail, left, tip, Mix(Hue(hue), 0x1C066D, .28), a * .94);
            m.Facet(tail, right, tip, Hue(hue + .32), a * .82);
            Ray(m, tail, left, .27 + width * .2, Mix(Hue(hue), 0x1D0C75, .4), a * .82);
            Ray(m, tip, left, .31 + width * .18, Mix(Hue(hue + .17), White, .64), a);
            Ray(m, tip, tail, .27 + width * .08, White, a * .64);
        }

        internal static void Jewel(Marks m, double x, double y, double s, int i)
        {
            double h = .137 * i;
            var center = At(x, y);
            m.Light(x, y, 10 * s, Hue(h), .46);
            Splinter(m, center, -1.58 + .41 * Math.Sin(.85 * i), 9 * s, 6 * s, h, 1);
            Splinter(m, center, 1.56 + .41 * Math.Sin(.85 * i), 8 * s, 3 * s, h + .4, .84);
        }

        internal static void Ink(Marks m, PointF at, double w, double h, int salt, bool writing, double u,
                                 double a, bool quiet)
        {
            if (a < .01)
                return;
            double phase = EdgeCanvas.Seed(salt), hue = .38 + phase * .98 + .26 * u;
            double x = at.X + (writing ? .13 * w : 0), y = at.Y, s = h / 22;
            double reach = quiet ? .51 : 1;
            double turn = EdgeCanvas.Smooth(u);
            double contact = 1 - EdgeCanvas.Smooth((u - .08) / .51);
            m.Light(x, y + .17 * h, .62 * h, Hue(hue), a * contact * (writing ? .36 : .49));
            if (writing)
            {
                double cx = x + w * (.28 - .49 * turn), cy = y + h * (.38 - .09 * turn);
                for (int j = -1; j <= 1; j++)
                {
                    double f = .27 + .075 * j;
                    double end = cy - h * (.09 + .194 * j) * (.55 + 1.04 * turn) * reach;
                    double brightness = a * (1 - EdgeCanvas.Smooth((u - .17) / .52));
                    m.Bend(cx - .38 * h * reach, cy - h * f * turn, cx - .23 * h, cy,
                           cx - .1 * h, cy - h * .04, cx, cy, s * (.53 + .38 * contact),
                           Hue(hue + j * .17), brightness * .58);
                    m.Line(cx, cy, cx + h * reach * f, end, s * .71, Hue(hue + j * .24), .93 * brightness);
                }
                Glitter(m, cx, cy, s * (1.74 + 2.85 * contact), -.2 - u, hue + .15, a);
            }

            int count = quiet ? 5 : writing ? 9 : 17;
            for (int i = 0; i < count; ++i)
            {
                double z = EdgeCanvas.Seed(salt + 23 * i), p = EdgeCanvas.Seed(salt + 17 * i + 5);
                double f = EdgeCanvas.Smooth((u - .095 * p) / (.7 + .23 * z));
                double theta = 2.37 * i + phase * Tau + (writing ? -.65 : 2.2) * f;
                double span = reach * (writing ? .24 + .54 * f : .31 + 1.12 * Math.Sin(f * 2.43));
                double dx = Math.Cos(theta) * h * span * (.48 + .45 * z);
                double dy = Math.Sin(theta) * h * span * .47;
                double yy = y + dy + h * (writing ? .22 - .79 * f : .14 - 1.39 * f) * reach;
                double size = s * (.72 + 1.93 * p) * (1 - .51 * f);
                double tint = hue + .79 * z - .29 * f;
                double opacity = a * (.75 + .25 * p) * (writing ? .91 : 1);
                if (p > .78)
                    Glitter(m, x + dx, yy, 1.21 * size, theta, tint, opacity);
                else
                    Splinter(m, At(x + dx, yy), theta + 1.9 * f, size * (writing ? 1.35 : 2.28),
                             .69 * size, tint, opacity);
            }
        }
    }
}
