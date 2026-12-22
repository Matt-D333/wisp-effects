// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).

using System;
using System.Drawing;

namespace WispDesktop
{
    internal sealed partial class MonsoonDesign
    {
        // A falling drop has one landing point. The ripple and ballistic spray
        // start at exactly that point, rather than following the next character.
        internal override void DrawLetters(Marks m, PointF at, float w, float h, int seed, bool writing,
                                          double u, double amount, bool quiet)
        {
            double s = h / 22, x = at.X + w * .20 * (Marks.Rand(seed) - .5), y = at.Y + h * .34;
            double a = amount * (1 - Marks.Smooth((u - .48) / .52));
            if (writing)
            {
                double flight = Math.Min(1, (u + .04) / .40);
                double rise = 1 - flight * flight;
                double px = x + rise * 3.2 * s, py = y - rise * h;
                double bead = 1 - Marks.Smooth((u - .30) / .23);
                double burst = Math.Max(0, (u - .34) / .66);
                m.Light(px, py, 5.6 * s, Tide, .62 * a * bead);
                m.Line(px, py, px + 1.04 * s, py - 6 * s, .78 * s, Foam, .67 * a * bead);
                Drop(m, px, py, s * 1.72, bead * a, .38);
                m.Light(x, y, 8.3 * s, Foam, .57 * a * Math.Sin(burst * Math.PI));
                Ripple(m, x, y, s * (2 + 11.4 * Math.Sqrt(burst)), .23, .84 * s,
                       a * Marks.Smooth(burst * 4));
                if (u < .34)
                    return;
                for (int i = 0; i < (quiet ? 3 : 7); i++)
                {
                    double d = Marks.Rand(seed + i * 7 + 1), kick = (i % 2 == 0 ? 1 : -1) * (5 + 10 * d);
                    double height = 4 * burst * (1 - burst) * (3 + 7 * Marks.Rand(seed + i * 7 + 2));
                    m.Point(x + s * kick * burst, y - height * s, s * (.44 + .65 * d),
                            i == 3 ? Lamp : Pearl, .96 * a);
                }
            }
            else
            {
                double wake = 1 - Marks.Smooth(u / .69);
                Ripple(m, x, y, s * (1 + wake * 9), .24, s, a * wake);
                m.Light(x, at.Y, h * .6, Blue, .55 * wake * a);
                for (int i = 0; i < (quiet ? 7 : 17); i++)
                {
                    double d = Marks.Rand(seed + 37 * i + 2), v = Marks.Rand(seed + 31 * i + 3);
                    double t = Math.Max(0, (u - .13 * d) / (1 - .13 * d));
                    double spread = (1 - Math.Exp(-3 * t)) * h * (.52 + .64 * v);
                    double dx = (d - .5) * (w + spread * 2) + s * Math.Sin(7 * t + i * 5) * t * 5;
                    double py = at.Y + h * ((v - .5) * .62 - (1.29 + d) * t * (.53 + .47 * t));
                    double px = x + dx, r = s * (.56 + 1.34 * v) * (1 - .61 * t);
                    m.Line(px, py, px - (d - .5) * r, py + t * 7 * s, r * .63, Blue, .9 * a);
                    Drop(m, px, py, r, a);
                }
            }
        }

        internal override void DrawPracticeMark(Marks m, int slot, double x, double y, double s,
                                                double turn, bool light)
        {
            double radius = (slot % 5 == 0 ? 3.44 : 1.95 + turn) * s;
            if (!light)
                m.Light(x, y, radius * 3, Blue, .45);
            Drop(m, x, y, radius, 1, .38);
            if (slot % 5 == 0)
                Ripple(m, x, y + s * 3.9, 8.2 * s, .19, s, .88);
        }

        internal override int CaretShadow { get { return Lake; } }

        internal override void DrawCaretLanding(Marks m, CaretLanding p)
        {
            p.Glow(m, CaretShadow, Tide, Pearl);
            while (p.Next())
                Drop(m, p.Px, p.Py, (1.4 - .7 * p.Phase) * p.Scale, p.Fade, p.Dx * .25);
        }

        internal override void DrawCaretMovement(Marks m, double x, double y, double nx, double ny,
                                                 double tail, double s, double t, double a,
                                                 bool page, bool quiet)
        {
            var path = new StrokePath(x, y, nx, ny, tail, page);
            while (path.Next())
            {
                double v = path.U, fade = a * (1 - v);
                path.Bend(s * Math.Sin(v * 7 - t * 4) * Math.Sin(v * Math.PI) * (page ? 3 : 1.4));
                m.Line(path.FromX, path.FromY, path.X, path.Y, 3.2 * s, Lake, fade * .76);
                m.Line(path.FromX, path.FromY, path.X, path.Y, 1.24 * s, Foam, fade);
            }
            m.Light(x, y, 6 * s, Tide, .74 * a);
            Drop(m, x, y, 1.9 * s, a, -.29);
        }

        internal override void DrawSelectionLine(Marks m, Rectangle b, int index, double age,
                                                 double s, bool reverse, double a)
        {
            double v = .5 - .5 * Math.Cos(2.52 * age + .41 * index);
            double x = b.Left + (reverse ? 1 - v : v) * b.Width;
            m.Line(b.Left, b.Top, b.Right, b.Top, .85 * s, Blue, .84 * a);
            m.Line(b.Left, b.Bottom, b.Right, b.Bottom, 2.22 * s, Lake, .82 * a);
            m.Line(b.Left, b.Bottom, b.Right, b.Bottom, .87 * s, Foam, a);
            if (b.Height > 10 * s)
            {
                double span = Math.Min(b.Width * .5, 13 * s);
                m.Line(Math.Max(b.Left, x - span), b.Bottom, Math.Min(b.Right, x + span), b.Bottom,
                       1.5 * s, Pearl, a);
                Drop(m, x, b.Bottom + .47 * s, 1.23 * s, a);
            }
        }
    }
}
