// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;

namespace WispDesktop
{
    // The caret as it moves, and the small marks of the practice page.
    internal sealed partial class ChristmasDesign
    {
        internal override int CaretShadow { get { return 0x5C82AE; } }
        // The strand behind the caret is a thread pulled tight.
        internal override bool StraightCaret { get { return true; } }

        internal override void DrawPracticeMark(Marks m, int slot, double x, double y, double s, double turn, bool light)
        {
            Wear();
            Yule.Keepsake(m, slot, x, y, s, turn, light);
        }

        internal override void DrawCaretMovement(Marks m, double x, double y, double nx, double ny,
                                                 double tail, double s, double t, double a, bool page, bool quiet)
        {
            Wear();
            if (page)
                Yule.HungLamp(m, x, y, ny, tail, s, t, a, quiet);
            else
                Yule.Spark(m, x, y, nx, ny, tail, s, a);
        }

        internal override void DrawCaretLanding(Marks m, CaretLanding pulse)
        {
            Wear();
            Yule.Settle(m, pulse);
        }
    }

    internal static partial class Yule
    {
        // A spark on a silver thread. It burns down as the thread is taken in, and
        // what is left at the end is ice.
        internal static void Spark(Marks m, double x, double y, double nx, double ny, double tail, double s, double a)
        {
            double live = a * Smooth(tail / (4.5 * s)), run = Math.Min(tail, 11 * s);
            // The shared strand is cream. This cools it to silver, and closes it on paper.
            m.Line(x, y, x - nx * tail, y - ny * tail, .6 * s, 0xB4C8DC, .72 * a);
            m.Light(x, y, 6.5 * s, Dyed(Amber), .75 * live);
            double wx = -ny * 1.15 * s, wy = nx * 1.15 * s;
            m.Facet(x + wx, y + wy, x - wx, y - wy, x - nx * run, y - ny * run, Dyed(0xE07F1E), .80 * live);
            m.Facet(x + wx * .6, y + wy * .6, x - wx * .6, y - wy * .6, x - nx * run * .7, y - ny * run * .7, Dyed(Candle), .9 * live);
            m.Point(x, y, 1.7 * s, Dyed(0xE8862A), live);
            m.Point(x, y, 1.05 * s, Dyed(0xFFF6DC), live);
        }

        // It lands as one small crystal that holds the light for a moment.
        internal static void Settle(Marks m, CaretLanding p)
        {
            double size = 5.2 * p.Scale, grown = Smooth(p.Phase / .34);
            m.Light(p.X, p.Y, 6 * p.Scale, Dyed(Candle), .55 * p.Amount * (1 - Smooth(p.Phase / .5)));
            var plate = new Crisp(m, p.X, p.Y, size + 2, size + 2, false);
            Flakelet(plate.C, plate.X, plate.Y, size, 5, grown, Math.Min(1, 1.25 * p.Amount));
            plate.Done();
        }

        // A lamp let down on a thread at the edge of the page. Turning back draws it up.
        internal static void HungLamp(Marks m, double x, double y, double way, double tail, double s, double t, double a, bool quiet)
        {
            // Going up, the thread is ahead of the lamp and must stop where the page does.
            double reach = quiet ? 10 * s : way > 0 ? Math.Min(tail + 6 * s, 92 * s) : Math.Min(92 * s, tail * (1 - t) / Math.Max(.02, t) + 11 * s);
            double sway = quiet ? 0 : 1.1 * s * Math.Sin(t * 8) * (1 - t), size = 3.4 * s;
            var plate = new Crisp(m, x, y, 9 * s, Math.Max(9 * s, reach), false);
            var c = plate.C;
            // One row at a time, so that a fading thread shows no joints.
            int foot = (int)((plate.Y - size * 1.2) * c.Scale), top = Math.Max(0, (int)((plate.Y - reach) * c.Scale));
            for (int j = top; j <= foot; j++)
            {
                double f = (foot - j) / (double)Math.Max(1, foot - top), fade = a * (1 - f) * (1 - .35 * f);
                double at = (plate.X + sway * (1 - f)) * c.Scale - .5, wide = .75 * s * c.Scale, fine = Math.Max(.4, .32 * s * c.Scale);
                for (int i = Math.Max(0, (int)(at - wide - 1)); i <= Math.Min(c.Width - 1, (int)(at + wide + 1)); i++)
                {
                    double d = Math.Abs(i - at);
                    c.Blend(j * c.Inward + i, 0x4F7299, (int)(255 * .42 * fade * Unit(wide + .5 - d)));
                    c.Blend(j * c.Inward + i, 0xE6EDF6, (int)(255 * .85 * fade * Unit(fine + .5 - d)));
                }
            }
            Pools.Light(c, plate.X + sway, plate.Y, 8 * s, .9 * a);
            Stamp(c, Glass.Bulb, plate.X + sway, plate.Y, size, 0, a);
            c.Dot(plate.X + sway, plate.Y + size * .15, size * .42, Dyed(0xFFF3CF), a);
            plate.Done();
        }

        // Six things small enough to keep in a matchbox, never two alike together.
        static readonly byte[] row = { 0, 1, 2, 3, 5, 4, 0, 1, 3, 2, 5, 0, 4, 3, 1, 2, 0, 5, 4, 1,
                                       3, 0, 2, 5, 1, 4, 3, 0, 5, 2, 1, 3, 4, 0, 2, 5, 3, 1, 0, 4 };

        internal static void Keepsake(Marks m, int slot, double x, double y, double s, double turn, bool light)
        {
            var plate = new Crisp(m, x, y, 10 * s, 13 * s, false);
            var c = plate.C;
            double cx = plate.X, cy = plate.Y, tilt = (turn - .5) * .5;
            switch (row[slot % row.Length])
            {
                case 0:
                    Pools.Light(c, cx, cy + .6 * s, 9 * s, light ? .5 : .85);
                    Stamp(c, Glass.Bulb, cx, cy, 5.2 * s, tilt, 1);
                    c.Dot(cx - 1.1 * s, cy + .2 * s, 1.5 * s, Dyed(0xFFF6DC), .95);
                    break;
                case 1: Flakelet(c, cx, cy, 6.7 * s, slot, 1, 1); break;
                case 2: Stamp(c, Small.Ball, cx, cy + 1.2 * s, 5.8 * s, tilt * .5, 1); break;
                case 3: Stamp(c, Glass.Bell, cx, cy, 7.4 * s, tilt, 1); break;
                case 4:
                    Stamp(c, Glass.Holly, cx, cy - .8 * s, 8.8 * s, 0, 1);
                    for (int k = 0; k < 3; k++)
                        Berryling(c, cx + (k == 0 ? -1.9 : k == 1 ? 2 : .1) * s, cy + (k == 2 ? 4.2 : 1.2) * s, 1.75 * s, 1);
                    break;
                default:
                    double foot = cy + 7.4 * s, tall = 6.6 * s;
                    Pools.Light(c, cx, cy - 5.6 * s, 7 * s, light ? .5 : .75);
                    c.Line(cx, foot - s, cx, foot - 1.5 * tall, 4.6 * s, Dyed(0xA8743F), .8);
                    Stamp(c, Wax.Candle, cx, foot - tall, 6.8 * s, tall, 0, 1);
                    Flame(c, cx, foot - 1.66 * tall, 2.1 * s, 0, -1, 1.1, 1);
                    break;
            }
            plate.Done();
        }
    }
}
