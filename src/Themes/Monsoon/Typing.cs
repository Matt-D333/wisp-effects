// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).

using System;
using System.Drawing;

namespace WispDesktop
{
    internal sealed partial class MonsoonDesign
    {
        // Work in a 22-pixel cell, with extra space above a deletion.
        // Any number of adjacent cells can be live. Only the newest drop
        // catches the full light and each splash keeps its own origin.
        internal override void DrawLetters(Marks m, PointF at, float w, float h, int seed, bool writing,
                                          double u, double amount, bool quiet)
        {
            float s = h / 22f;
            if (s <= 0 || u < 0 || u >= 1 || amount < .004)
                return;
            int detail = Math.Min(4, Math.Max(2, (int)Math.Ceiling(s)));
            int half = writing ? 22 : 36, high = writing ? 28 : 43;
            int above = writing ? 0 : 16;
            var c = Marks.Plate(half, high, detail);
            double cx = half + (R(seed) - .5) * .28 * w / s;
            if (writing)
                Land(c, cx, high + 7.71, seed, u, amount, quiet);
            else
                Rise(c, cx, high + above, w / s, seed, u, amount, quiet);
            var g = m.Target;
            var save = g.Save();
            g.TranslateTransform(at.X, at.Y - s * above);
            g.ScaleTransform(s, s);
            m.Project(c, s);
            g.Restore(save);
        }

        static void Land(EdgeCanvas c, double x, double y, int seed, double u, double a, bool quiet)
        {
            // A sliding highlight uncurls from the same side as the drop.
            // The first flash stays on the baseline, clear of the letter.
            double side = R(seed + 2) > .5 ? 1 : -1;
            double flight = Clamp((u + .047) / .371);
            double rise = 1 - flight * flight;
            double start = a * (1 - Ease((u - .26) / .18));
            double swing = 4.31 + R(seed + 9) * 2.87;
            double px = x + side * rise * swing, py = y - rise * (16 + R(seed + 8) * 5);
            c.Dot(x, y, 5, Tide, .31 * start);
            c.Line(x - 2.1 * flight, y, x + 2.1 * flight, y, .68, Pearl, .75 * start * flight);
            if (start > .01)
            {
                double length = 3 + 6 * flight;
                double dx = side * (1.1 + 1.7 * flight);
                c.Line(px, py, px + dx, py - length, .91, Lake, .68 * start);
                c.Line(px, py, px + dx * .58, py - length * .58, .59, Foam, start);
                c.Dot(px, py, 5.12, Blue, .34 * start);
                Lens(c, px, py, 1.95 + .22 * flight, .59 + .57 * flight, side * .58, u * 4, start);
                Bead(c, px + dx, py - length + 1, .84, .81 * start);
            }
            double t = Clamp((u - .291) / .709);
            double hit = a * Ease(t * 7.2) * (1 - Ease((t - .22) / .78));
            if (hit <= .003)
                return;
            double ring = 2 + 10.41 * Math.Sqrt(t);
            Pool(c, x, y, ring, .27, 5 * t + seed, hit, 1.15);
            if (!quiet)
            {
                Pool(c, x, y, ring * .62, .25, 6 * t, .72 * hit);
                Crown(c, x, y, 4.94, t, seed % 7, .72 * hit);
                double streak = side * 9 * Math.Sqrt(t);
                Gleam(c, x - streak, y - 31 * t * (1 - t), 2.65, .89 * hit, Lamp);
                Gleam(c, x + side * 1.24, y - .62, 6.28, (1 - t) * hit, R(seed + 8) < .23 ? Lamp : Foam);
            }
            SprayFan(c, x, y, 13.72, 10.9, t, seed, quiet ? 5 : 14, hit, -.17 * side);
        }

        static void Rise(EdgeCanvas c, double x, double y, double w, int seed, double u, double a, bool quiet)
        {
            double show = a * (1 - Ease((u - .38) / .62));
            double kick = 1 - Ease(u / .55);
            Pool(c, x, y + 7.72, 2 + kick * 10, .25, seed - u * 6, show * kick);
            Gleam(c, x, y + 1 - 12 * u, 7, .67 * show * kick);
            // Fine spray first fills the old cell. Then two curls lift it
            // into the air, with the smallest flecks carried furthest.
            int count = quiet ? 11 : 26;
            for (int i = 0; i < count; i++)
            {
                int id = seed + 71 * i;
                double depth = R(id + 1), speed = R(id + 2);
                double t = Clamp((u - .13 * R(id + 3)) / .87);
                double swirl = 1 - Math.Pow(1 - t, 2);
                double side = (i & 1) == 0 ? 1 : -1;
                double size = (.74 + 1.46 * depth) * (1 - .68 * t);
                double curl = Math.Sin(6 * t + depth * 5 + seed) * 4.4 * swirl;
                double dx = side * (.46 * w * depth + (3 + speed * 14) * swirl) + curl;
                double start = (R(id + 4) - .5) * 14;
                double lift = (27 + 15 * speed - 6 * depth) * t * (.52 + .48 * t);
                double px = x + dx, py = y + start - lift;
                double weight = show * (.62 + .38 * R(id + 6));
                if (i % 4 != 0)
                {
                    double tail = t * (4 + 9 * speed);
                    double offset = (side * 6 + curl * 1.71) * t * (1 - t);
                    c.Line(px, py, px - offset, py + tail, .89 * size, Lake, .62 * weight);
                    c.Line(px, py, px - offset * .63, py + tail * .63, .57 * size, Tide, .89 * weight);
                }
                if (i % 3 == 0)
                {
                    c.Dot(px, py, 2.9 * size, Blue, .31 * weight);
                    Lens(c, px, py, size, .15, -.14 * side, u + i, weight);
                }
                else
                    Bead(c, px, py, size * .73, weight);
                if (!quiet && i % 7 == 3)
                {
                    double flash = Ease(1 - Math.Abs(t - .52 * speed) / .26);
                    Gleam(c, px, py, 2.61, .82 * flash * weight, i == 10 ? Lamp : Spray);
                }
            }
        }

        internal override void DrawPracticeMark(Marks m, int slot, double x, double y, double s,
                                                double turn, bool light)
        {
            double r = (slot % 5 == 0 ? 3.67 : 1.81 + turn) * s;
            if (!light)
                m.Light(x, y, r * 2.84, Blue, .45);
            Drop(m, x, y, r, 1, .23);
            if (slot % 5 == 0)
                Ripple(m, x, y + s * 3.9, 8.2 * s, .19, s, .88);
        }

        internal override int CaretShadow { get { return Lake; } }

        internal override void DrawCaretLanding(Marks m, CaretLanding p)
        {
            p.Glow(m, CaretShadow, Tide, Pearl);
            Ripple(m, p.X, p.Y, (2.84 + 6.65 * p.Open) * p.Scale, .23,
                   .67 * p.Scale, .81 * p.Amount);
            while (p.Next())
            {
                double span = (2.83 - 2.2 * p.Phase) * p.Scale;
                m.Line(p.Px, p.Py, p.Px - span * p.Dx, p.Py - span * p.Dy,
                       .67 * p.Scale, Blue, p.Fade);
                Drop(m, p.Px, p.Py, (1.26 - .63 * p.Phase) * p.Scale, p.Fade, p.Dx * .3);
            }
        }

        internal override void DrawCaretMovement(Marks m, double x, double y, double nx, double ny,
                                                double tail, double s, double t, double a,
                                                bool page, bool quiet)
        {
            var path = new StrokePath(x, y, nx, ny, tail, page);
            double px = x, py = y;
            while (path.Next())
            {
                double v = path.U, fade = a * (1 - v);
                double ripple = Math.Sin(v * Math.PI) * (page ? 3.11 : 1.93) * s;
                double wave = Math.Sin(v * 8 - t * 4);
                path.Bend(ripple * wave);
                m.Line(path.FromX, path.FromY, path.X, path.Y, (3.24 - v) * s, Lake, fade * .76);
                m.Line(path.FromX, path.FromY, path.X, path.Y, (1.39 - .73 * v) * s, Foam, fade);
                double xx = path.X + ny * ripple * 1.86, yy = path.Y - nx * ripple * 1.86;
                m.Line(px, py, xx, yy, .84 * s, Tide, .91 * fade);
                if (!quiet && path.Index % 4 == 1)
                    Drop(m, xx, yy, 1.07 * s, fade);
                px = xx;
                py = yy;
            }
            m.Light(x, y, 6.1 * s, Tide, .74 * a);
            Drop(m, x, y, 2.02 * s, a, -.29);
        }

        // Both ends of a wrapped selection can touch another line. Work
        // inside a narrow moving interval on the exposed bottom edge.
        internal override void DrawSelectionLine(Marks m, Rectangle b, int index, double age,
                                                 double s, bool reverse, double a)
        {
            double v = .5 - .5 * Math.Cos(2.52 * age + .41 * index);
            double x = b.Left + (reverse ? 1 - v : v) * b.Width;
            double y = b.Bottom;
            m.Line(b.Left, b.Top, b.Right, b.Top, .91 * s, Blue, .74 * a);
            m.Line(b.Left, y, b.Right, y, 2.17 * s, Lake, .81 * a);
            m.Line(b.Left, y, b.Right, y, .83 * s, Tide, .88 * a);
            if (b.Width < 4 * s || b.Height <= 9 * s || s < .27)
                return;
            double span = Math.Min(b.Width * .5, 22 * s);
            for (int side = -1; side <= 1; side += 2)
            {
                double width = Math.Min(span, side < 0 ? x - b.Left : b.Right - x);
                if (width <= s)
                    continue;
                double lift = Math.Min(1, width / (9 * s)) * s * (1.4 + .63 * Math.Cos(4 * age));
                double p = x + .28 * side * width, q = x + .48 * side * width;
                m.Bend(x, y, p, y + 3.31 * lift, q, y - 1.22 * lift, x + side * width, y,
                       1.16 * s, Lagoon, .91 * a);
                m.Bend(x, y, p, y + 2.61 * lift, q, y - .93 * lift, x + side * width, y,
                       .67 * s, Pearl, a);
                m.Point(p, y + 2.1 * lift, .48 * s, side < 0 ? Foam : Lamp, a);
            }
            Drop(m, x, y + .56 * s, 1.33 * s, a);
        }
    }
}
