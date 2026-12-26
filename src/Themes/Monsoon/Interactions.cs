// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;

namespace WispDesktop
{
    internal sealed partial class MonsoonDesign
    {
        internal override void DrawPointerTrail(Marks m, double x, double y, double ox, double oy, double s,
                                                int kind, double u, double a)
        {
            double drift = u * u * 9 * s, f = R(kind * 47 + 2);
            double px = x + s * (f - .5) * 4 * u, py = y + drift;
            m.Line(ox, oy, px, py, 1.42 * s, Lake, a * .56);
            m.Line(ox, oy, px, py, .61 * s, f > .61 ? Foam : Tide, a * .71);
            if ((kind & 1) == 0)
            {
                m.Light(px, py, s * 4.52, Tide, a * .37);
                m.Point(x + 4.13 * s * (f - .5), py + 4.67 * u * s, .63 * s, Foam, a * .71);
            }
            Drop(m, px, py, (.78 + (kind & 3) * .31) * s, a * .84, .31);
        }

        internal override void DrawDragTrail(Marks m, DragSegment p)
        {
            double s = p.Scale, a = p.Heat;
            double turn = Math.Sin(p.Distance * .11 + 4.7 * p.Age);
            double wide = 2.12 + 1.17 * turn;
            m.Line(p.From.X, p.From.Y, p.To.X, p.To.Y, s * (2 + wide), Lake, .43 * a);
            m.Line(p.From.X, p.From.Y, p.To.X, p.To.Y, s * wide, Blue, a * .83);
            m.Line(p.From.X, p.From.Y, p.To.X, p.To.Y, s * .78, Foam, .89 * a);
            m.Line(p.PreviousA.X, p.PreviousA.Y, p.A.X, p.A.Y, 1.69 * s, Lagoon, a * .67);
            m.Line(p.PreviousA.X, p.PreviousA.Y, p.A.X, p.A.Y, .82 * s, Foam, .91 * a);
            m.Line(p.PreviousB.X, p.PreviousB.Y, p.B.X, p.B.Y, s * 1.04, Tide, a);
            if (p.Accent)
            {
                double fall = p.Age * p.Age * s * (p.Released ? 12 : 6.2);
                Drop(m, p.A.X, p.A.Y + fall, s * (1.47 + .36 * turn), a);
                m.Point(p.B.X + s * turn, p.B.Y - s * 1.3 + fall, s * .86, Spray, a);
            }
            if (p.Glint)
            {
                m.Light(p.A.X, p.A.Y, s * 5.1, Foam, a * .37);
                m.Point(p.A.X, p.A.Y, s * .76, turn > .71 ? Lamp : Pearl, a);
            }
        }

        internal override void DrawAppSwitch(Marks m, double half, double reach, double u, double a, bool quiet)
        {
            for (int dir = -1; dir <= 1; dir += 2)
            {
                double py = 0, low = 0;
                int n = Math.Min(168, Math.Max(12, (int)(reach / 5)));
                for (int i = 1; i <= n; i++)
                {
                    double x = reach * i / n, px = dir * (x - reach / n);
                    double pulse = .5 + .5 * Math.Sin(.12 * x + dir - u * 13.4);
                    double y = (3.62 + 1.5 * pulse) * Swell(x, u * 4) * Ease(x / 25);
                    double bottom = y * .49 + 2.54 * Math.Sin(.064 * x - u * 7.1) * Ease(x / 48);
                    double w = a * (.57 + .43 * pulse);
                    m.Line(px, py, dir * x, y, 2.14 + 1.42 * pulse, Lake, .68 * w);
                    m.Line(px, py, dir * x, y, .96, Foam, w);
                    m.Line(px, low, dir * x, bottom, .81, Tide, .81 * w);
                    if (!quiet && i % 4 == 1)
                    {
                        double lift = 1 + 3 * R(i + 7) * pulse;
                        Drop(m, x * dir, y - lift, .6 + .55 * pulse, w);
                        m.Point(x * dir + 2, bottom + lift, .62, i % 13 == 1 ? Lamp : Foam, w);
                    }
                    py = y;
                    low = bottom;
                }
                m.Light(reach * dir, py, 6, Foam, a);
            }
        }

        // At full taskbar width the light on the water reveals a small
        // lateen sail. The figure is only twelve logical pixels tall.
        static void Boat(Marks m, double x, double y, int dir, double time, double a)
        {
            double bow = x + dir * 9.6, stern = x - dir * 7.99;
            double lean = x - dir * (.49 + .4 * Math.Cos(time));
            m.Light(x, y - 3, 9, Blue, .27 * a);
            m.Facet(stern, y - 1, bow, y - 1.61, x + dir * .71, y + 2.33, Deep, a);
            m.Line(stern, y - 1, bow, y - 1.61, .92, Ink, a);
            m.Line(x, y - 1.37, lean, y - 13, .89, Ink, a);
            m.Facet(x - dir, y - 2, lean, y - 12.62, stern, y - 2.96, Sky, .96 * a);
            m.Facet(x - dir, y - 3.42, lean, y - 11.9, x - dir * 5.2, y - 3.51, Foam, a);
            m.Facet(x + dir, y - 2.71, lean, y - 10.4, x + dir * 6.3, y - 3.84, Blue, a);
            m.Line(stern, y - 2.96, lean, y - 12.62, .77, Ink, .88 * a);
            m.Line(x + dir * 6.3, y - 3.84, lean, y - 10.4, .75, Foam, a);
            m.Line(x, y - 2.05, lean, y - 12.42, .54, Pearl, a);
            m.Line(stern + dir, y - 1.1, x, y - 1.39, .58, Lamp, a);
            m.Point(x + dir * 3.94, y - 2.33, .88, Lamp, a);
            for (int i = 0; i < 6; i++)
            {
                double p = y + 1.37 + 1.23 * i, d = 5.7 - i;
                double mid = x + 1.31 * Math.Sin(1.25 * i - time);
                m.Line(mid - d, p, mid + d, p, .79, i % 2 == 0 ? Lake : Tide, (.79 - i * .1) * a);
            }
        }

        // A miniature coast in the actual empty interval. Small gaps only
        // get a low sun and its reflection. The hills fade into the horizon.
        internal override void DrawTaskbar(Marks m, float length, bool left, double time, bool quiet)
        {
            double a = quiet ? .53 : .94;
            double room = length * .47, wide = Ease((room - 16) / 61);
            int dir = left ? -1 : 1;
            double x = -dir * wide * room * .17;
            double r = 3.34 + 3.17 * wide, horizon = 1.41;
            m.Light(x, -1.9, 2.41 * r, Dawn, .68 * a);
            m.Point(x, -.64, r, Lake, .88 * a);
            m.Point(x, -.91, r - .34, Dawn, a);
            m.Point(x, -1.32, r - .68, Lamp, a);
            m.Point(x - r * .25, -.54, r * .51, Pearl, .72 * a);
            for (int side = -1; side <= 1; side += 2)
            {
                double extent = room - side * x, px = x, py = horizon;
                int count = (int)(extent / 3) + 6;
                double previous = horizon;
                for (int i = 1; i <= count; i++)
                {
                    double f = i / (double)count, dx = side * extent * f;
                    double wind = Math.Sin(dx * .26 + side + time * .45);
                    double height = wide * Math.Sin(f * Math.PI);
                    double y = horizon + height * (1 + .35 * wind) * Math.Sin(dx * .16);
                    double tide = a * (1 - Ease((f - .65) / .35));
                    double hill = height * Ease((f - .37) * 3.1);
                    double ridge = hill * (7.5 + 3.12 * Math.Sin(.56 * i + side) + 4.16 * R(52 + side * i));
                    double peak = y - ridge;
                    if (hill > .01)
                    {
                        m.Facet(px, previous, px, py, x + dx, y, Ink, tide * .79);
                        m.Facet(px, previous, x + dx, y, x + dx, peak, Ink, tide * .79);
                        m.Line(px, previous, x + dx, peak, .83, Blue, tide);
                        m.Facet(px, previous, x + dx, y - 2.47 * hill, x + dx, peak, Sky, tide * .46);
                        if (i % 4 == 1)
                        {
                            m.Point(x + dx, y - .93, .62, Lamp, tide);
                            m.Line(x + dx, y + 2.3, x + dx + .7, y + 2.3, .6, Lamp, .61 * tide);
                        }
                    }
                    m.Line(px, py, x + dx, y, 2.59, Lake, .91 * tide);
                    m.Line(px, py, x + dx, y, .72, Foam, tide);
                    if (i % 2 == 1)
                    {
                        double low = y + .77 + 2.81 * R(i + 42);
                        m.Line(px, low, x + dx, low, .71, Tide, .72 * tide);
                    }
                    previous = peak;
                    px = x + dx;
                    py = y;
                }
                if (wide > .12)
                {
                    for (int j = 0; j < 4; j++)
                    {
                        double y = -7.3 - 6.1 * R(93 + j * side);
                        double mid = x + side * (.51 * extent + 2 * j);
                        double span = wide * (1.92 + 6.64 * R(j * 121 + side));
                        m.Line(mid - span, y, mid + span, y, .87, Sky, a * .56 * wide);
                    }
                }
            }
            for (int i = 0; i < 8; i++)
            {
                double pos = x + Math.Sin(2.4 * i + time * .51) * .17 * i, y = horizon + i * 1.08;
                double width = (r + .84) * (1 - i * .115) * (.71 + .28 * R(i));
                m.Line(pos - width, y + .48, pos + width, y + .48, 1.04, Lake, .73 * a);
                m.Line(pos - width, y, pos + width, y, .66, i % 2 == 1 ? Lamp : Pearl, a);
            }
            if (wide > .4 && !quiet)
                Boat(m, x + dir * (.37 * room + 2.1 * Math.Sin(time * .39)),
                     3 + .74 * Math.Sin(time * 1.22), dir, time, a * Ease((wide - .4) / .6));
        }

        internal override void DrawPerformanceIcon(Marks m)
        {
            var g = m.Target;
            var save = g.Save();
            g.TranslateTransform(20, 20);
            var c = Marks.Plate(11, 13, 3);
            SeaGlass(c, 11, 15, 6.38, .27, 1);
            m.Project(c);
            g.Restore(save);
        }
    }
}
