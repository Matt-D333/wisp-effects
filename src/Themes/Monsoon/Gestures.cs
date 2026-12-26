// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;

namespace WispDesktop
{
    internal sealed partial class MonsoonDesign
    {
        // Two streams draw water down the glass. Each head leaves a thin
        // wake which splits, winds around the slower beads and rejoins.
        static double Runoff(int side, double y, double t)
        {
            return side * (14.3 + 1.8 * Math.Cos(.091 * y - 2.61 * t + side)
                               + .86 * Math.Sin(.17 * y - 4.1 * t + 2 * side));
        }

        static void Cloudburst(EdgeCanvas c, double u, double a)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                double start = side > 0 ? .098 : 0;
                double t = Clamp((u - start) / .85);
                double y = -64 + 151 * (.46 * t + .54 * Ease(t));
                double x = 34 + Runoff(side, y, t);
                double show = a * Ease((u - start + .034) / .106) * (1 - Ease((t - .72) / .28));
                // Fine rain behind the fast surface flow. The small streaks
                // vary in speed with depth and always move with the gesture.
                for (int j = 0; j < 26; j++)
                {
                    int id = 300 + side * 27 + j;
                    double depth = R(id + 93);
                    double py = (R(id) - .56) * 137 + (t - .38) * (58 + 96 * depth);
                    double px = 34 + side * (8.3 + 18.4 * R(id + 32));
                    double onset = Ease((u + .021 - .043 * R(id + 94)) / .143);
                    double opacity = a * onset * (.24 + .51 * depth) * Ease((94 - Math.Abs(py)) / 23);
                    double trail = Math.Min(py + 93, 2 + 22 * depth * depth);
                    if (opacity < .01)
                        continue;
                    c.Line(px, 101 + py, px + .31 * side, 101 + py - trail, .76, Blue, .67 * opacity);
                    c.Line(px, 101 + py, px, 101 + py - trail * .62, .42, Foam, opacity);
                    if (j % 5 == 3)
                        Lens(c, px, 101 + py, 1.32 + 1.05 * depth, .84, side * .16, t + j, opacity);
                    else
                        Bead(c, px, 101 + py, .63 + .58 * depth, opacity);
                }
                // The second leader leaves later. Its background drops have
                // their own onset, so keep them independent of that delay.
                if (show < .004)
                    continue;

                // A single stream, with a shallow side channel pinching off
                // into droplets. The speed of the current depends on depth.
                double length = Math.Min(y + 94, 85);
                int top = Math.Max(0, (int)((101 + y - length) * c.Scale));
                for (int row = top; row < (101 + y) * c.Scale; row++)
                {
                    double yy = (row + .5) / c.Scale - 101;
                    double s = (y - yy) / length;
                    double turn = s * 15 - t * 7 + side;
                    double roll = Math.Sin(turn) + .52 * Math.Cos(1.61 * turn - t);
                    double px = 34 + Runoff(side, yy, t) + s * 1.86 * roll;
                    double width = (1 - s) * (2.1 + .84 * roll + .36 * Math.Cos(4.3 * turn));
                    double weight = show * (1 - Ease((s - .44) / .56));
                    StreamRow(c, row, px, width, roll, turn, weight);
                    double arm = Math.Sin(Math.PI * s);
                    double split = side * (2.51 + 2.67 * Math.Sin(8 * s - 6.1 * t)) * arm;
                    StreamRow(c, row, px + split, 1.13 * arm, arm, turn + 2.2, .82 * weight);
                }
                for (int j = 0; j < 16; j++)
                {
                    double v = (j + .7) / 17, py = y - v * length;
                    double px = 34 + Runoff(side, py, t);
                    double dx = side * (1.36 + 5.9 * R(j + 51)) * Math.Sin(v * Math.PI);
                    double k = show * (1 - Ease(v));
                    Bead(c, px + dx, 101 + py, .57 + 1.04 * R(j), k);
                    c.Line(px + dx, 101 + py, px + dx - .46, 101 + py - 2.6, .59, Foam, k * .7);
                }
                c.Dot(x, y + 99, 9.35, Tide, .31 * show);
                Lens(c, x, y + 101, 3.89 - .44 * side, 1.32, .29 * side, u * 6, show);
                Gleam(c, x + 1.17, y + 103, 4.16, show * .83);
                for (int k = 0; k < 7; k++)
                {
                    double age = Clamp((t - .074 * k) * 1.86);
                    double px = x + side * (4.3 + .81 * k + 1.44 * Math.Sin(k + 6 * age));
                    double py = 101 + y + (k - 2.5) * 4.1 * age;
                    Bead(c, px, py, .89 + .57 * R(k), show * Math.Sin(age * Math.PI));
                }
            }
        }

        // A small seascape caught inside the drop. The tilted horizon and
        // the column of warm light move with the lens as it settles.
        static void SeaGlass(EdgeCanvas c, double x, double y, double r, double u, double a)
        {
            double sway = .11 * Math.Sin(6 * u);
            Lens(c, x, y, r, .91, sway, u * 5, a);
            if (r < 4)
                return;
            double sun = x + r * (.16 + .13 * Math.Sin(6 * u));
            double h = y - .13 * r;
            c.Dot(sun, h, r * .56, Dawn, .65 * a);
            c.Dot(sun, h - .14 * r, r * .19, Lamp, a);
            c.Dot(sun, h - .14 * r, r * .13, Pearl, a);
            for (int i = 0; i < 21; i++)
            {
                double t = i / 21.0, yy = h + t * r * .62;
                double width = (.16 + .52 * R(39 + i)) * (1 - .51 * t);
                double left = x + r * (R(61 + i) - .5);
                double right = left + r * width;
                c.Line(left, yy, Math.Min(x + r * .64, right), yy, .62, Ink, .77 * a);
                double x0 = sun + r * .088 * Math.Sin(1.88 * i + 6 * u);
                double span = r * (.026 + .14 * R(i)) * (1 - t * .58);
                c.Line(x0 - span, yy - .24, x0 + span, yy - .24, .52, i % 3 == 0 ? Pearl : Lamp, a);
            }
            Gleam(c, x - .36 * r, y - .53 * r, .46 * r, .81 * a);
        }

        static void Save(EdgeCanvas c, double u, double a)
        {
            double lift = Ease((u + .045) / .381);
            double swell = 1 - .074 * Math.Cos(13.5 * u) * (1 - u);
            double y = 52 - 7 * lift + 2.62 * Math.Sin(9.4 * u);
            Pool(c, 48, 65, 8 + 25 * Math.Sqrt(u), .27, u * 4, a);
            Pool(c, 48, 65, 4 + 14 * u, .27, u, .84 * a);
            SprayFan(c, 48, 65, 25, 31, Clamp(u * 1.19), 31, 19, .87 * a);
            SeaGlass(c, 48, y, 16.2 * (.49 + .51 * lift) * swell, u, a);
            Gleam(c, 48, 65, 10, .66 * a, Lamp);
        }

        static void Transfer(EdgeCanvas c, double u, double a, bool paste)
        {
            double gather = paste ? Clamp(u * 2.97) : Ease((u - .02) / .93);
            double lift = paste ? (1 - gather * gather) : 1 - Math.Pow(1 - gather, 2);
            double y = 54 - 17 * lift;
            double closed = paste ? 1 - Ease((u - .26) / .18) : gather;
            if (paste)
            {
                double hit = Clamp((u - .31) / .68);
                double light = Ease(hit * 12) * a;
                Pool(c, 48, 54, 2 + 32 * Math.Sqrt(hit), .31, 5 * hit, light);
                Crown(c, 48, 54, 21, hit, 16, light);
                SprayFan(c, 48, 54, 32, 34, hit, 41, 25, light);
                Rebound(c, 48, 54, 17, hit, light, .14);
            }
            else
            {
                Whirlpool(c, 48, y, 3 + 36 * (1 - gather), u, a * (1 - Ease((u - .48) / .46)));
                for (int i = 0; i < 17; i++)
                {
                    double angle = 2.4 * i + 2.8 * u;
                    double d = 1 - Ease(u * (1.19 + .62 * R(71 + i)));
                    double px = 48 + (19 + 23 * R(358 + i)) * d * Math.Cos(angle);
                    double py = y + 26 * d * Math.Sin(angle);
                    Lens(c, px, py, .71 + 1.48 * R(i), .29, .16, u, a * Ease(d * 4));
                }
            }
            c.Dot(48, y, 11, Blue, .49 * a * closed);
            Lens(c, 48, y, 7.33 * closed, .81 - .74 * closed, -.27, 5 * u, a);
            Gleam(c, 45.4, y - 3, 3.6, a * closed);
        }

        static void Crossing(EdgeCanvas c, double u, double a)
        {
            double t = .43 * u + .57 * Ease(u), x = 38 + t * 96;
            double y = 54 - 19 * Math.Sin(Math.PI * t);
            double swell = .52 + .48 * Math.Sin(Math.PI * u);
            Surf(c, x, y, 29, 23 * swell, t, 1, a);
            SprayFan(c, x, y, 21, 23 * swell, u, 53, 22, a, .47);
            for (int i = 0; i < 4; i++)
            {
                double px = x, py = y + i;
                for (int j = 1; j <= 23; j++)
                {
                    double s = j / 23.0, v = t * (1 - s);
                    double yy = 54 - 19 * Math.Sin(Math.PI * v) +
                                (5 + i * 2.6) * Math.Sin(9 * v + i * .73) * s;
                    double xx = 38 + 96 * v;
                    c.Line(px, py, xx, yy, 1.4, Lake, (1 - s) * a);
                    c.Line(px, py, xx, yy, .64, i % 2 == 0 ? Tide : Foam, (1 - s) * a);
                    px = xx;
                    py = yy;
                }
            }
        }

        internal override void DrawGesture(Marks m, GestureKind kind, double u, double a, float scale)
        {
            int detail = Math.Max(2, Math.Min(4, (int)Math.Ceiling(scale)));
            EdgeCanvas c;
            if (kind >= GestureKind.Click1 && kind <= GestureKind.Click6)
            {
                c = Marks.Plate(36, 36, detail);
                Splash(c, (int)kind - (int)GestureKind.Click1, u, a);
            }
            else if (kind == GestureKind.Scroll)
            {
                c = Marks.Plate(34, 101, detail);
                Cloudburst(c, u, a);
            }
            else if (kind == GestureKind.CrossDisplays)
            {
                c = Marks.Plate(86, 55, detail);
                Crossing(c, u, a);
            }
            else if (kind == GestureKind.CopyHold)
            {
                c = Marks.Plate(17, 17, detail);
                double y = 17 - 1.6 * Math.Sin(Tau * u);
                Lens(c, 17, y, 5.27, .15, .2, u * 7, a);
                Gleam(c, 15, y - 2, 2.4, a);
            }
            else
            {
                c = Marks.Plate(48, 48, detail);
                if (kind == GestureKind.Save)
                    Save(c, u, a);
                else if (kind == GestureKind.Undo)
                {
                    double t = 1 - u;
                    Whirlpool(c, 48, 48, 32 * t, -u, .71 * a);
                    Pool(c, 48, 48, 36 * t, .36, t * 5, a);
                    Rebound(c, 48, 48, 20, t, a, -.29);
                    SprayFan(c, 48, 48, 32, 26, t, 62, 26, a);
                }
                else
                    Transfer(c, u, a, kind == GestureKind.Paste);
            }
            m.Project(c, scale);
        }
    }
}
