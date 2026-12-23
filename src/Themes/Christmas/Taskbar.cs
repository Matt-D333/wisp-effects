// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace WispDesktop
{
    // The mantelpiece in the gaps of the taskbar, and the icon on the panel.
    internal sealed partial class ChristmasDesign
    {
        internal override void DrawTaskbar(Marks m, float length, bool left, double time, bool quiet)
        {
            Wear();
            Yule.Mantel(m, length * .42, left, quiet ? .70 : .96);
        }

        internal override void DrawPerformanceIcon(Marks m)
        {
            Wear();
            Yule.Trinket(m, 20, 19);
        }
    }

    // This is on screen all day. It is a thin garland laid along a shelf, a few
    // warm lamps and one centrepiece. It is drawn once and stays still. The same
    // gap always gives the same pixels, however often Windows asks again.
    internal static partial class Yule
    {
        // A plate whose pixels are the display's own, so that needles stay fine.
        internal struct Crisp
        {
            internal readonly EdgeCanvas C;
            internal readonly double X, Y;
            readonly Marks marks;
            readonly GraphicsState state;
            [ThreadStatic] static PointF[] probe;

            // Snap keeps still artwork off the half pixels.
            internal Crisp(Marks m, double x, double y, double wide, double tall, bool snap)
            {
                var g = m.Target;
                // Where the point lands, and how far one unit goes. No matrix object needed.
                var at = probe ?? (probe = new PointF[2]);
                at[0] = new PointF((float)x, (float)y);
                at[1] = new PointF((float)x + 64, (float)y);
                g.TransformPoints(CoordinateSpace.Device, CoordinateSpace.World, at);
                double kx = (at[1].X - at[0].X) / 64.0, ky = (at[1].Y - at[0].Y) / 64.0;
                double k = Math.Sqrt(kx * kx + ky * ky), px = at[0].X, py = at[0].Y;
                marks = m;
                state = g.Save();
                g.ResetTransform();
                double ox = Math.Floor(px + (snap ? .5 : 0)), oy = Math.Floor(py + (snap ? .5 : 0));
                g.TranslateTransform((float)ox, (float)oy);
                int w = (int)Math.Ceiling(wide * k) + 1, h = (int)Math.Ceiling(tall * k) + 1;
                C = Marks.Plate(w, h, 1);
                C.Scale = k;
                X = (w + (snap ? 0 : px - ox)) / k;
                Y = (h + (snap ? 0 : py - oy)) / k;
            }

            internal void Done()
            {
                C.Scale = 1;
                marks.Project(C);
                marks.Target.Restore(state);
            }
        }

        const int MantelLamps = 8;
        [ThreadStatic] static double[] shelf;

        internal static void Mantel(Marks m, double reach, bool left, double a)
        {
            var plate = new Crisp(m, 0, 0, reach, 22, true);
            var c = plate.C;
            int salt = left ? 0 : 4000;
            bool small = reach < 27;
            // Lamps first, because the needles are lit by them.
            var lamps = shelf ?? (shelf = new double[3 * MantelLamps]);
            int count = 0;
            for (int side = -1; side <= 1 && !small; side += 2)
                for (int k = 0; k < MantelLamps / 2; k++)
                {
                    int id = salt + k * 11 + (side > 0 ? 300 : 0);
                    double d = 16.5 + k * 35 + 10 * (Seed(id) - .5);
                    if (d > reach - 9)
                        break;
                    lamps[count++] = side * d;
                    lamps[count++] = Rail(side * d, reach, salt) + ((k & 1) == 0 ? -1 : 1) * (.8 + 1.8 * Seed(id + 1));
                    lamps[count++] = Power(id);
                }
            if (small)
            {
                lamps[count++] = 0;
                lamps[count++] = Rail(0, reach, salt) - 3.5;
                lamps[count++] = Power(salt);
            }
            double x = plate.X, y = plate.Y, middle = y + Rail(0, reach, salt);
            if (small)
                Buttonhole(c, x, y, reach, salt, lamps, a);
            else
            {
                Boughs(c, x, y, reach, salt, 0, lamps, count, a);
                for (double d = -reach + 9; d < reach - 9; d += 2)
                    c.Line(x + d, y + Rail(d, reach, salt), x + d + 2, y + Rail(d + 2, reach, salt), 1.1, Dyed(0x4B3422), a);
                Boughs(c, x, y, reach, salt, 1, lamps, count, a);
                if (left)
                {
                    double foot = middle + 3, tall = 9, top = foot - 1.62 * tall;
                    Pools.Light(c, x, top - 2, 13, .54 * Power(salt + 7) * a);
                    c.Line(x, foot, x, top + 1.2, 4.6, Dyed(0xA8743F), .42 * a);
                    Stamp(c, Wax.Candle, x, foot - tall, 7.4, tall, 0, a);
                    Flame(c, x, top - .4, 2.7, 0, -1, 1.1, a);
                }
                Boughs(c, x, y, reach, salt, 2, lamps, count, a);
                Tuft(c, x, y, Rail(0, reach, salt), salt, lamps, count, a);
            }
            if (left || small)
            {
                Berryling(c, x + 3.1, middle + .6, 1.5, a);
                Berryling(c, x - 3.3, middle + 1.2, 1.5, a);
                Berryling(c, x - .9, middle + 2.9, 1.5, a);
            }
            else
                Stamp(c, Bows.Red, x, middle + .5, 8.5, 0, a);
            for (int i = 0; i < count; i += 3)
            {
                double px = x + lamps[i], py = y + lamps[i + 1], power = lamps[i + 2];
                Pools.Light(c, px, py, 7.6, power * a);
                Stamp(c, Glass.Bulb, px, py, 2.0, Math.PI + (Seed(i + salt) - .5) * 1.6, a);
                c.Dot(px, py, 1.1, Dyed(0xFFFDF2), power * a);
            }
            plate.Done();
        }

        // Shade, skin and one point of light: a berry two pixels across.
        static void Berryling(EdgeCanvas c, double x, double y, double r, double a)
        {
            c.Dot(x, y, r * 1.35, Dyed(BerryDeep), a);
            c.Dot(x, y, r * 1.1, Dyed(0xD8203A), a);
            c.Dot(x - r * .3, y - r * .4, r * .45, Dyed(0xFFC9BC), .9 * a);
        }

        // No two lamps are equally bright.
        static double Power(int id) { return .74 + .24 * Seed(id + 6); }

        // Tied in the middle, each half hangs in one shallow curve and lifts again at the tip.
        static double Rail(double d, double reach, int salt)
        {
            double f = Unit(Math.Abs(d) / reach), hang = Math.Min(6, reach * .07);
            // Room is left above for the candle. Without one, the whole piece sits higher.
            double rest = reach < 27 ? 1.6 : salt == 0 ? 3.4 : -.6;
            return rest + hang * Math.Sin(Math.PI * Math.Pow(f, .8)) + 1.8 * (Noise(d * .05 + 40, salt + 77) - .5);
        }

        // Sprigs are laid like tiles, outwards from the middle, so that every tip
        // points away from it. The outermost goes down first.
        static void Boughs(EdgeCanvas c, double x, double y, double reach, int salt, int depth, double[] lamps, int count, double a)
        {
            double step = depth == 0 ? 7.4 : depth == 1 ? 6.6 : 9.2;
            for (int i = (int)(reach / step); i >= 0; i--)
                for (int side = -1; side <= 1; side += 2)
                {
                    int id = salt + depth * 971 + i * 13 + (side > 0 ? 7000 : 0);
                    double d = (i + .1 + .7 * Seed(id)) * step, f = d / reach, thin = Math.Min(.92, .72 + reach * .003) * (1 - .52 * f * Math.Sqrt(f));
                    double size = (depth == 0 ? 11.6 : depth == 1 ? 10.4 : 9.6) * (.72 + .5 * Seed(id + 1)) * thin;
                    if (d + size + 1.5 > reach)
                        continue;
                    double lean = ((i & 1) == 0 ? -1 : 1) * ((depth == 0 ? .3 : .1) + .55 * Seed(id + 2));
                    // Follow the hang of the rope as well.
                    lean += Math.Atan(Rail(side * (d + 3), reach, salt) - Rail(side * (d - 3), reach, salt)) / 6;
                    Bough(c, x, y, side * d, Rail(side * d, reach, salt), side > 0 ? lean : Math.PI - lean, size, thin, id, depth, lamps, count, a);
                }
        }

        // Where there is only room for a buttonhole: two sprigs crossed under one lamp.
        static void Buttonhole(EdgeCanvas c, double x, double y, double reach, int salt, double[] lamps, double a)
        {
            double foot = Rail(0, reach, salt), size = Math.Min(16, reach - 3);
            for (int k = 0; k < 4; k++)
            {
                double side = (k & 1) == 0 ? -1 : 1, lean = k < 2 ? .42 + .1 * k : -.30 - .08 * k;
                Bough(c, x, y, -side * 1.5, foot, side > 0 ? lean : Math.PI - lean, k < 2 ? size * .72 : size, .92, salt + 9100 + k * 31, k < 2 ? 1 : 2, lamps, 3, a);
            }
        }

        // A few short sprigs hide the foot of whatever stands in the middle.
        static void Tuft(EdgeCanvas c, double x, double y, double foot, int salt, double[] lamps, int count, double a)
        {
            for (int k = 0; k < 4; k++)
            {
                int id = salt + 8800 + k * 31;
                double side = (k & 1) == 0 ? -1 : 1, lean = (k < 2 ? .75 : .15) + .2 * Seed(id);
                Bough(c, x, y, side * .6, foot, side > 0 ? lean : Math.PI - lean, k < 2 ? 7 : 9, .8, id, 2, lamps, count, a);
            }
        }

        static void Bough(EdgeCanvas c, double x, double y, double px, double py, double turn, double size, double thin,
                          int id, int depth, double[] lamps, int count, double a)
        {
            int pairs = Math.Max(4, (int)(size * .60));
            double step = size / pairs, curl = (Seed(id + 21) - .5) * .8 / pairs, warm = Seed(id + 45);
            int root = depth == 0 ? Dyed(0x061A17) : depth == 1 ? Dyed(0x0A2D22) : Dyed(0x124631);
            for (int k = 0; k <= pairs; k++)
            {
                double f = k / (double)pairs, nx = px + Math.Cos(turn) * step, ny = py + Math.Sin(turn) * step;
                c.Line(x + px, y + py, x + nx, y + ny, .9 - .4 * f, depth == 0 ? Dyed(0x1D2118) : Dyed(0x4A3B22), a);
                for (int side = -1; side <= 1; side += 2)
                {
                    double jitter = Seed(id * 17 + k * 5 + side), b = turn + side * (1.02 - .55 * f * f) * (.8 + .4 * jitter);
                    double length = (6.2 - 2.9 * f * f) * (.78 + .36 * Seed(id * 29 + k * 3 + side)) * thin;
                    double dx = Math.Cos(b) * length, dy = Math.Sin(b) * length;
                    double lit = (.20 + .80 * Math.Abs(Math.Cos(b) * .88 + Math.Sin(b) * .36)) * (.70 + .52 * jitter);
                    int tip = depth == 0 ? Mix(Dyed(0x0B2B25), Dyed(0x1B5442), lit) : depth == 1 ? Mix(Dyed(0x155038), Mix(Dyed(0x3B8E5C), Dyed(0x4C9A73), warm), lit)
                                         : Mix(Dyed(0x2C7850), Mix(Dyed(0x9AD48E), Dyed(0x8ED2AE), warm), lit);
                    double glow = 0;
                    for (int n = 0; n < count; n += 3)
                    {
                        double u = px + dx - lamps[n], v = py + dy - lamps[n + 1], w = 1 - (u * u + v * v) / 150;
                        if (w > 0)
                            glow += w * w * lamps[n + 2];
                    }
                    tip = Mix(tip, Dyed(0xFFC56A), Math.Min(1, glow) * (depth == 0 ? .16 : depth == 1 ? .34 : .52));
                    c.Line(x + px, y + py, x + px + dx, y + py + dy, .74, root, a);
                    c.Line(x + px + dx * .42, y + py + dy * .42, x + px + dx, y + py + dy, .62, tip, a);
                }
                px = nx;
                py = ny;
                turn += curl;
            }
        }

        // One glass ball for the corner of the panel, and for the practice page. The
        // painted baubles are too fine for a dozen pixels, so this one keeps only
        // its shape, its cap and a lit window.
        static class Small
        {
            internal static readonly Sprite Ball = Bake(80, 1.56, BallShape);

            static Tone BallShape(double x, double y)
            {
                double ring = Math.Abs(Math.Sqrt(x * x + (y + 1.33) * (y + 1.33)) - .13) - .055;
                var hoop = Tone.Of(Dyed(0xFFDF9A), Unit(-ring * 26));
                double cap = Math.Max(Math.Abs(x) - .32, Math.Abs(y + 1.03) - .16);
                var brass = Tone.Of(0x7A4E16).To(Tone.Of(0xF6CB77), Lobe(x + .08, .22));
                brass.A = Unit(-cap * 26);
                hoop = hoop.Under(brass);
                double d = Math.Sqrt(x * x + y * y);
                if (d >= 1)
                    return hoop;
                double z = Math.Sqrt(1 - d * d), key = Unit(.10 + .72 * z - .38 * x - .46 * y), far = Unit(.62 * x + .70 * y - .15);
                var t = Tone.Of(0x640A1C).To(Tone.Of(0xD81F38), key).To(Tone.Of(0xFF8A66), far * far * Smooth((1 - z) * 2.2) * .9);
                t = t.To(Tone.Of(0x3E0410), .55 * Smooth((d - .84) / .16));
                // Warm panes with a cross of glazing bars, bent a little by the glass.
                double u = (x + .33 + .10 * y * y) / .30, v = (y + .33 - .16 * x * x) / .34;
                double pane = Unit((1 - Math.Abs(u)) * 5) * Unit((1 - Math.Abs(v)) * 5);
                pane *= 1 - .75 * Math.Max(Unit((.16 - Math.Abs(u)) * 12), Unit((.14 - Math.Abs(v)) * 12));
                t = t.To(Tone.Of(0xFFF0C4), pane);
                t.A = Unit((1 - d) * 30);
                return hoop.Under(t);
            }
        }

        internal static void Trinket(Marks m, double x, double y)
        {
            var plate = new Crisp(m, x, y, 9, 9, false);
            Stamp(plate.C, Small.Ball, plate.X, plate.Y + 1.3, 6.0, 0, 1);
            plate.Done();
        }
    }
}
