// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).

using System;

namespace WispDesktop
{
    internal static partial class Blossom
    {
        static double Trellis(double x, double t)
        {
            return 1.9 + 2.8 * Math.Sin(x * .073 + .33) + 1.81 * Math.Sin(x * .142 + .28 * Math.Cos(t + x * .06));
        }

        // Plant only in known gaps. A narrow gap gets one spray. On a long
        // branch there is room for trailing bells and a resting silkmoth.
        internal static void Inlay(Marks m, double reach, bool left, double time, bool quiet)
        {
            int w = (int)Math.Ceiling(reach + 3);
            var c = Marks.Plate(w, 18, 2);
            double t = quiet ? 0 : time * .79;
            double a = quiet ? .61 : .91;
            double span = Math.Max(0, reach - 2);
            int key = left ? 78 : 70;
            double scale = Math.Min(1, reach / 26);
            double lastX = w - span, lastY = 18 + Trellis(-span, t);
            int strips = (int)(span * .86);
            double baseY = lastY;
            for (int i = 1; i <= strips; i++)
            {
                double v = i / (double)strips;
                double s = span * (2 * v - 1), dx = w + s, dy = 18 + Trellis(s, t);
                double z = .5 + .5 * Math.Sin(s * .24 + .63 * t);
                double f = a * Ease(Math.Min(v, 1 - v) * 9);
                double y = dy + 3.67 * Math.Sin(s * .13 + .64);
                c.Line(lastX, baseY, dx, y, .77, Sage, f * (.72 + .28 * z));
                c.Line(lastX, lastY, dx, dy, 1.67, Bark, f);
                c.Line(lastX, lastY - .4, dx, dy - .4, .74, Twig, f);
                c.Line(lastX, lastY - .34, dx, dy - .34, .48, Pollen, f * z);
                lastX = dx;
                lastY = dy;
                baseY = y;
            }
            int count = (int)(span / 17);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                for (int i = 0; i < count; i++)
                {
                    int seed = key + 307 * i + 13 * sign;
                    double d = Seed(seed), k = i % 2 == 1 ? 1 : -1;
                    double dist = (i + .77 + .13 * d) / (count + .19);
                    double s = sign * span * dist;
                    double x = w + s, y = 18 + Trellis(s, t);
                    double f = a * (.91 - .19 * dist);
                    double phase = x * .082 + t;
                    double sway = .64 * Math.Sin(phase * .92);
                    double theta = (sign > 0 ? 0 : Math.PI) + sign * k * (.93 + .65 * d + sway * .19);
                    double len = (7.2 + 4 * d) * scale;
                    Blade(c, x, y, theta, len, 2.44 * scale, .39 * k, d, Leaf, f);
                    Blade(c, x, y, theta - sign * k * 1.84, 7.28 * scale, 1.81 * scale, -.43 * k,
                          1 - d, Leaf, f);
                    double dx = sign * Math.Min((4 + 2.68 * d) * scale, span - Math.Abs(s) - 2);
                    double px = x + dx;
                    double py = y + (k < 0 ? -6.23 : 3.61) * scale + sway;
                    c.Line(x, y, px, py, .92, Fern, f);
                    if (i % 3 == 1 || count == 1)
                        Rosette(c, px, py, seed, theta, (4.61 + 1.76 * d) * scale,
                                .87, .5 + .5 * Math.Sin(phase), f);
                    else
                    {
                        Bud(c, px, py, theta + .49 * sway, 5.74 * scale, f);
                        if (i % 3 == 0 && count >= 3)
                        {
                            c.Line(px, py, px - sign * 6.26, py - 1.84, .76, Fern, f);
                            Rosette(c, px - sign * 6.26, py - 1.84, seed + 1, -1.31, 4.39,
                                    .93, d, f);
                        }
                    }
                    if (!quiet)
                    {
                        double glint = .49 + .51 * Math.Sin(phase + d * 6.4);
                        Dew(c, x - sign * 5.12, 16 - 7 * k + 2.3 * sway, 1.38 + 2.31 * glint, .83 * glint);
                        Mote(c, x - sign * 3.16, y + 4.61 * k, .93, .71 * a);
                    }
                }
            }
            Blade(c, w, 20, 2.47, 12.4 * scale, 3.3 * scale, .46, .67, Leaf, a);
            Blade(c, w, 20, .67, 11.6 * scale, 3.1 * scale, -.52, .37, Leaf, a);
            Rosette(c, w, 18, key, -1.35, Math.Min(10.61, .59 * reach), .98, .5 + .5 * Math.Sin(t), a);
            if (!quiet && reach > 78)
            {
                double px = w + (left ? -1 : 1) * (.56 * span + 1.36 * Math.Sin(t * .63));
                double py = 9.3 + .84 * Math.Sin(1.72 * t);
                double beat = .5 + .5 * Math.Cos(t * 2.47);
                Silkmoth(c, px, py, left ? -2.08 : -1.02, 7.09, .48 + .52 * beat, .11, .94);
            }
            m.Project(c);
        }

        internal static void Screen(Marks m)
        {
            var c = Marks.Plate(15, 15, 2);
            Blade(c, 15, 18, .53, 9.83, 2.91, -.52, .77, Leaf, 1);
            Blade(c, 15, 18, 2.84, 10.37, 3.12, -.39, .36, Leaf, 1);
            Rosette(c, 15, 14.3, 46, -1.12, 8.86, .94, .65, 1);
            var state = m.Target.Save();
            m.Target.TranslateTransform(19, 19);
            m.Project(c);
            m.Target.Restore(state);
        }
    }
}
