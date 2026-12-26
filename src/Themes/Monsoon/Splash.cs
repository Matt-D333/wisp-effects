// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;

namespace WispDesktop
{
    internal sealed partial class MonsoonDesign
    {
        // A thin sheet of water climbs the face of a crown. The wall is
        // lowest between the fingers, where gravity draws it back first.
        static void Crown(EdgeCanvas c, double x, double y, double size, double t, int seed, double a)
        {
            double begin = Ease(t / .26), close = Ease((t - .29) / .48);
            double lift = size * begin * (1 - close);
            double width = size * (.19 + 1.09 * Math.Sqrt(t));
            double show = a * (1 - Ease((t - .4) / .42));
            if (lift < .1 || show < .01)
                return;
            int fingers = 7 + seed % 3, steps = fingers * 7;
            double lastX = x, lastY = y, footX = x;
            for (int i = 0; i <= steps; i++)
            {
                double turn = Tau * i / steps;
                double z = -Math.Sin(turn), side = Math.Cos(turn);
                double face = .56 + .31 * z;
                double roll = turn * fingers + .32 * Math.Sin(turn * 3 + seed);
                double peak = .5 + .5 * Math.Cos(roll);
                double fin = peak * peak * peak;
                double ridge = (.58 + .42 * fin) * (.79 + .19 * Math.Cos(3 * turn + seed));
                double lip = width * (1.12 + .13 * ridge);
                double sx = x + lip * side, sy = y + z * .26 * lip;
                double px = sx + side * .13 * lift, py = sy - lift * ridge;
                double baseX = x + .64 * width * side, baseY = y + z * width * .14;
                double alpha = show * (1 - .34 * z);
                double seam = (2.5 + .76 * (1 - peak)) * size / 16;
                if (i > 0)
                {
                    c.Line(baseX, baseY, px, py, seam, Lake, .24 * alpha);
                    c.Line(baseX, baseY, px, py, seam * .59, Tide, (.1 + .21 * peak) * alpha);
                    c.Line(lastX, lastY + .22, px, py + .22, 1.49, Lake, alpha);
                    c.Line(lastX, lastY, px, py, .76, Refract(.67 + .32 * peak), alpha);
                    c.Line(footX, baseY, baseX, baseY, .76, Breaker, .74 * face * show);
                }
                if (i % 7 == 0 && i < steps)
                {
                    double tx = px + side * lift * .16, ty = py - lift * .15;
                    c.Line(baseX, baseY, tx, ty, .71, Pearl, .81 * show);
                    Lens(c, tx, ty, .51 + size * .038, .17, .1, turn, show);
                }
                lastX = px;
                lastY = py;
                footX = baseX;
            }
        }

        // A rebound jet pinches off into a free droplet. The drop keeps
        // its upward velocity while the narrower column falls away.
        static void Rebound(EdgeCanvas c, double x, double y, double height, double t, double a, double lean)
        {
            if (t < 0 || t > 1 || a < .008)
                return;
            double lift = 4 * t * (1 - t);
            double sink = 1 - Ease((t - .27) / .44);
            double reach = height * lift;
            double bend = lean * reach;
            double r = .143 * height * (.55 + .45 * lift);
            double show = a * Ease(t * 12);
            int first = Math.Max(0, (int)((y - reach * sink) * c.Scale));
            for (int row = first; row < y * c.Scale && sink > .005 && reach > .01; row++)
            {
                double v = Clamp((y - (row + .5) / c.Scale) / (reach * sink));
                double dx = x + bend * sink * (.4 + .6 * v) * v;
                double w = r * (.12 + 1.69 * (1 - v) * (1 - v) + .34 * v * v * v) * sink;
                StreamRow(c, row, dx, w, 1 - 1.7 * v, 1.2 * v + 6 * t, show);
            }
            Lens(c, x + bend, y - reach, r, .62 * (1 - sink), -.29, 1 + t * 4, show);
            Bead(c, x + bend * .8, y - reach * .78, r * .35, show * (1 - sink));
        }

        static double Curve(double a, double b, double c, double d, double t)
        {
            double v = 1 - t;
            return v * v * (v * a + 3 * t * b) + t * t * (3 * v * c + t * d);
        }

        // Cross-section of a breaker. Each streak begins lower down the
        // back of the wave, rolls over the crest and then curls underneath.
        static void Surf(EdgeCanvas c, double x, double y, double width, double h, double time,
                         int side, double a)
        {
            if (a < .008 || width < .1 || h < .01)
                return;
            for (int k = 0; k < 15; k++)
            {
                double v = k / 14.0, whirl = time * 5.5 + 6.3 * v;
                double spread = .12 * Math.Sin(whirl) + .09 * R(k + 76);
                double lip = .96 - .39 * v + .041 * Math.Sin(2 * whirl);
                double ridge = .33 - .24 * v + .092 * Math.Sin(whirl);
                double dx = .73 - .23 * v + spread;
                double dy = .43 + .12 * Math.Cos(whirl);
                double px = x, py = y;
                for (int j = 0; j <= 43; j++)
                {
                    double s = j / 43.0, t = j / 24.0;
                    double xx, yy;
                    if (j <= 24)
                    {
                        xx = Curve(-1 + .81 * v, -.41 + .55 * v, -.44 + .32 * v, ridge, t);
                        yy = Curve(.14 * v, .04, -lip, -lip, t);
                    }
                    else
                    {
                        t = (j - 24) / 19.0;
                        xx = Curve(ridge, .84 - .28 * v, dx + .41 - .33 * v, dx - .29, t);
                        yy = Curve(-lip, -lip, -.11 + .05 * v, -dy, t);
                    }
                    double ripple = Math.Cos(18 * s + whirl * 2);
                    double ax = x + width * side * xx;
                    double ay = y + h * (yy + .023 * ripple * Math.Sin(s * Math.PI));
                    double ink = a * Ease(s * 5) * (1 - Ease((s - .72) / .28)) * (.76 + .24 * ripple);
                    double brightness = .32 + .54 * Math.Pow(1 - v, 3) + .28 * v * v + .14 * ripple;
                    if (j > 0)
                    {
                        c.Line(px, py + .41, ax, ay + .41, 1.82, Lake, ink * .51);
                        c.Line(px, py, ax, ay, .97, Refract(brightness), ink);
                        if (k == 1 || k == 12 || j > 24)
                            c.Line(px, py - .25, ax, ay - .25, .55, Foam, .71 * ink);
                    }
                    if (s > .36 && k % 5 == 1 && j % 2 == 1)
                    {
                        double f = R(j + k * 33), reach = .17 + .83 * (1 - v);
                        Bead(c, ax + width * side * reach * .18 * f, ay - h * f * .24 * reach,
                             .5 + .98 * R(j * 19 + k), ink);
                    }
                    px = ax;
                    py = ay;
                }
            }
        }

        static void Whirlpool(EdgeCanvas c, double x, double y, double radius, double u, double a)
        {
            for (int arm = 0; arm < 9; arm++)
            {
                double length = .47 + .53 * R(arm + 1);
                double px = x, py = y;
                for (int i = 1; i <= 32; i++)
                {
                    double s = i / 32.0;
                    double turn = arm * 2.4 + (5.6 + R(23 + arm)) * s - u * 6.9;
                    double r = s * length * radius;
                    double xx = x + r * Math.Cos(turn), yy = y + .51 * r * Math.Sin(turn)
                                - 5.6 * s * s * (1 + .44 * Math.Cos(3 * turn + 7 * u));
                    double ink = a * (.31 + .69 * s);
                    double glint = .5 + .5 * Math.Cos(turn - u * 2);
                    c.Line(px, py + .31, xx, yy + .31, 2.81 - 2 * s, Lake, .72 * ink);
                    c.Line(px, py, xx, yy, 1.27 - .66 * s, Refract(.51 + .48 * glint), ink);
                    if (i % 6 == 1)
                        Bead(c, xx * .99 + .01 * x, yy - s * 2.1, .81 * glint + .54, ink);
                    if (i == 32)
                        Lens(c, xx, yy, .98 + .87 * R(arm + 1), 0, 0, u, ink);
                    px = xx;
                    py = yy;
                }
            }
        }

        static void Splash(EdgeCanvas c, int shape, double u, double a)
        {
            const int x = 36, y = 39;
            double swell = Math.Sqrt(u), shock = 1 - Ease((u - .11) / .65);
            double r = 2 + 26 * swell;
            Pool(c, x, y, r, .27, u * 4 + shape, a * .83);
            Pool(c, x, y, r * .61, .31, u * 5, .59 * a);
            Gleam(c, x, y, 10, .94 * a * shock);
            switch (shape)
            {
            case 0:
                Crown(c, x, y, 17, u, 1, a);
                SprayFan(c, x, y, 24, 25, u, 21, 22, a);
                break;
            case 1:
                Rebound(c, x, y, 27, u, a, -.18);
                SprayFan(c, x, y, 18, 17, u, 12, 14, a);
                break;
            case 2:
                Surf(c, x, y, 25, 23 * Math.Sin(u * Math.PI), u, 1, a);
                SprayFan(c, x - 4, y, 16, 24, u, 651, 18, a, .71);
                break;
            case 3:
                for (int i = 0; i < 3; i++)
                {
                    double age = Clamp((u - i * .11) * 1.23);
                    double xx = x + (i - 1) * 12.7, yy = y - i * 4.5;
                    Pool(c, xx, yy, 16 * Math.Sqrt(age), .38, u + i, a * Ease(age * 15));
                    Rebound(c, xx, yy, 9 + i * 4.21, age, a, .26);
                }
                break;
            case 4:
                Whirlpool(c, x, y - 3, 2 + 28 * swell, u, a);
                Lens(c, x, y - 4, 4.44 * shock, .66, -.3, u * 6, a);
                break;
            default:
                Crown(c, x, y, 11, u, 4, a);
                SprayFan(c, x, y, 27, 19, u, 182, 28, a);
                Rebound(c, x, y, 19, u, a, .27);
                break;
            }
        }
    }
}
