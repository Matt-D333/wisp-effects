// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).

using System;
using System.Drawing;

namespace WispDesktop
{
    internal sealed partial class MonsoonDesign
    {
        internal override void DrawPointerTrail(Marks m, double x, double y, double ox, double oy, double s,
                                                int kind, double u, double a)
        {
            double drift = u * u * 9 * s;
            m.Line(ox, oy, x, y + drift, s, Blue, a * .57);
            if ((kind & 1) == 0)
                m.Light(x, y + drift, s * 4.6, Tide, a * .41);
            Drop(m, x, y + drift, (.94 + (kind & 3) * .24) * s, a * .82, .32);
        }

        internal override void DrawDragTrail(Marks m, DragSegment p)
        {
            double s = p.Scale, a = p.Heat;
            m.Line(p.From.X, p.From.Y, p.To.X, p.To.Y, s * 4.5, Lake, .41 * a);
            m.Line(p.From.X, p.From.Y, p.To.X, p.To.Y, s * 1.24, Pearl, .88 * a);
            m.Line(p.PreviousA.X, p.PreviousA.Y, p.A.X, p.A.Y, s * .96, Tide, .92 * a);
            m.Line(p.PreviousB.X, p.PreviousB.Y, p.B.X, p.B.Y, s * .81, Blue, a);
            if (p.Accent)
                Drop(m, p.A.X, p.A.Y + p.Age * p.Age * s * 7, s * 1.68, a);
        }

        static void Splash(Marks m, int seed, double u, double a)
        {
            // Short jets follow a parabolic arc and rejoin the flattened rings.
            double lift = 4 * u * (1 - u);
            double radius = 2 + (18 + seed * 1.4) * Math.Sqrt(u);
            Ripple(m, 0, 0, radius, .34, .91, a);
            Ripple(m, 0, 0, radius * .73, .24, .65, a * .63);
            m.Light(0, -2, 12, Tide, a * (1 - u) * .71);
            for (int i = 0; i < 8 + seed; i++)
            {
                double v = Marks.Rand(47 + i * 31 + seed);
                double x = (i % 2 == 0 ? 1 : -1) * radius * (.16 + v * .91);
                double y = -lift * (4 + 17 * Marks.Rand(seed + i * 7 + 2));
                double kick = a * (1 - Marks.Smooth((u - .43) / .51));
                m.Bend(.49 * x, 0, .81 * x, .04 * y, .72 * x, .42 * y, .94 * x, .82 * y,
                       .53, i % 3 == 0 ? Tide : Blue, .84 * kick);
                Drop(m, x, y, .51 + 1.14 * v, a, x * -.022);
            }
        }

        static void Shower(Marks m, double u, double a)
        {
            for (int i = 0; i < 20; i++)
            {
                double r = Marks.Rand(i * 7 + 3);
                double x = (i % 3 - 1) * 12.2 + r * 5 - 2.5;
                double t = (u * 1.34 - r * .35);
                if (t < 0 || t >= 1)
                    continue;
                double y = 151 * t - 70, flash = Math.Sin(Math.PI * t) * a;
                m.Line(x, y - 25, x, y, .74, Blue, flash * .7);
                m.Line(x, y - 8, x, y, .89, Foam, flash * .91);
                if (i % 4 == 1)
                    m.Light(x, y, 6, Tide, .65 * flash);
                Drop(m, x, y, 1.39, flash);
            }
        }

        internal override void DrawGesture(Marks m, GestureKind kind, double u, double a, float scale)
        {
            if (kind >= GestureKind.Click1 && kind <= GestureKind.Click6)
                Splash(m, (int)kind - (int)GestureKind.Click1, u, a);
            else if (kind == GestureKind.Scroll)
                Shower(m, u, a);
            else if (kind == GestureKind.CrossDisplays)
            {
                double t = Marks.Smooth(u);
                double x = -49 + 98 * t, y = -14 * Math.Sin(t * Math.PI);
                for (int i = 0; i < 4; i++)
                {
                    double v = Math.Max(0, t - i * .05);
                    double px = -49 + 98 * v, py = -14 * Math.Sin(v * Math.PI);
                    m.Bend(-52, 8, -31, 23 - i * 5, px - 24, py - 18, px, py,
                           1.37 - .23 * i, i == 0 ? Foam : Blue, a * (1 - i * .16));
                }
                m.Light(x, y, 11, Tide, a * .56);
                Drop(m, x, y, 3.9, a, -.5);
            }
            else if (kind == GestureKind.CopyHold)
            {
                m.Light(0, 0, 13, Blue, a);
                Drop(m, 0, 0, 4.9, a, -.28);
            }
            else if (kind == GestureKind.Save)
            {
                double v = Marks.Smooth(u * 2.23);
                Ripple(m, 0, 7, 4 + 25 * v, .35, 1.1, a);
                Drop(m, 0, 4 - 8 * v, 5.2 + 5 * v, a);
                m.Light(0, -9, 10, Lamp, a * .68);
                m.Line(-3, -9, 3, -9, 1, Lamp, a);
                m.Line(0, -12, 0, -6, .66, Pearl, a);
            }
            else if (kind == GestureKind.Undo)
                Splash(m, 2, 1 - u, a);
            else
            {
                double v = kind == GestureKind.Copy ? 1 - u : u;
                for (int j = 0; j < 13; j++)
                {
                    double theta = j * 2.4 - v * 1.5;
                    double radius = v * (16 + 21 * Marks.Rand(j + 410));
                    Drop(m, radius * Math.Cos(theta), .75 * radius * Math.Sin(theta),
                         1 + Marks.Rand(j + 4), a, .24);
                }
                m.Light(0, 0, 13, Blue, a * (1 - v));
                Drop(m, 0, 0, 5 * (1 - v), a);
            }
        }

        internal override void DrawAppSwitch(Marks m, double half, double reach, double u, double a, bool quiet)
        {
            for (int dir = -1; dir <= 1; dir += 2)
            {
                double prev = 0;
                int n = Math.Min(172, Math.Max(12, (int)(reach / 6)));
                for (int i = 1; i <= n; i++)
                {
                    double x = reach * i / n, y = 3 * Swell(x, u * 4);
                    m.Line(dir * (x - reach / n), prev, dir * x, y, 2.4, Lake, .75 * a);
                    m.Line(dir * (x - reach / n), prev, dir * x, y, .86, Foam, a);
                    if (!quiet && i % 5 == 2)
                        m.Point(x * dir, y + 2, .8, Tide, a);
                    prev = y;
                }
                m.Light(reach * dir, prev, 6, Foam, a);
            }
        }

        internal override void DrawTaskbar(Marks m, float length, bool left, double time, bool quiet)
        {
            double a = quiet ? .51 : .92;
            Ripple(m, 0, 3, length * .44, .08, .92, a);
            Ripple(m, 0, 3, length * .24, .11, .54, a);
            Drop(m, 0, 0, 3.7, a, .38);
            for (int side = -1; side <= 1; side += 2)
            {
                double x = side * length * .18;
                m.Light(x, .8, 4.2, Lamp, .5 * a);
                m.Point(x, .8, .96, Lamp, a);
            }
        }

        internal override void DrawPerformanceIcon(Marks m)
        {
            m.Light(20, 19, 12, Blue, .67);
            Drop(m, 20, 20, 4.8, 1, .27);
        }
    }
}
