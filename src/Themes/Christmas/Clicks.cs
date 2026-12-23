// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;

namespace WispDesktop
{
    // Six ornaments from the box. Each one arrives, does the one thing it is
    // for, and is gone in a third of a second. All of them stay under the line
    // that was clicked, so the word can be read from the first frame.
    internal static partial class Yule
    {
        internal static void Click(Marks m, int which, double u, double a, float scale)
        {
            var c = Marks.Plate(72, 72);
            // The foot of the word, a little to the left, clear of the arrow's tail.
            const double x = 72 - 4, y = 72 + Foot;
            switch (which)
            {
                case 0: GlassBall(c, x, y, u); break;
                case 1: Chime(c, x, y + 2, u); break;
                case 2: Sprig(c, x, y + 14.5, u); break;
                case 3: TurningStar(c, x, y + 18, u); break;
                case 4: Snowball(c, x, y + 15, u); break;
                default: Cracker(c, x, y + 13, u); break;
            }
            // Solid things fade as one. Otherwise the back shows through the front.
            Dim(c, a * Leaving(u), which == 4 ? Smooth((u - .38) / .34) : 0);
            m.Project(c);
        }

        // From the point of the click to just below the letters.
        const double Foot = 9;

        // Every piece is on its way out before the hand has moved on.
        static double Leaving(double u) { return 1 - Smooth((u - .36) / .38); }

        // Snow goes cold as it thins. White that only fades turns grey on the dark.
        static void Dim(EdgeCanvas c, double a, double cold)
        {
            uint k = (uint)(256 * Unit(a) + .5), red = (uint)(k * (1 - .40 * cold)), green = (uint)(k * (1 - .20 * cold));
            if (k > 255 && cold <= 0)
                return;
            int[] data = c.Pixels;
            for (int i = c.Width * c.Height - 1; i >= 0; i--)
            {
                uint p = (uint)data[i];
                if (p != 0)
                    data[i] = (int)((p >> 24) * k >> 8 << 24 | (p >> 16 & 255) * red >> 8 << 16 | (p >> 8 & 255) * green >> 8 << 8 | (p & 255) * k >> 8);
            }
        }

        // The pattern for the rest. A glass ball drops the last inch of its thread,
        // checks, swings once and catches the lamp. The light it bends lands on the
        // page below, and that is what makes it glass and not a red disc.
        static void GlassBall(EdgeCanvas c, double x, double y, double u)
        {
            double drop = 1 - Math.Pow(1 - Unit(u / .20), 3), check = Math.Exp(-u * 9) * Math.Sin(u * 30);
            double swing = .34 * Math.Exp(-u * 3.2) * Math.Sin(u * 13 + .4), r = 11, hang = 21;
            double px = x + Math.Sin(swing) * hang, py = y + Math.Cos(swing) * hang - 6 * (1 - drop) + 2.2 * check;
            // A thread too fine to have an edge.
            c.Line(x, y, px - Math.Sin(swing) * r * 1.25, py - Math.Cos(swing) * r * 1.25, .55, Dyed(Brass), .85);
            // Its caustic: a bright crescent of ruby light with a warm heart.
            double cast = Smooth(u / .16), cy = py + r * 1.62;
            int ruby = Dyed(Berry), warm = Mix(Dyed(BerryLight), Dyed(Candle), .5);
            for (int k = -7; k <= 7; k++)
            {
                double f = k / 7.0, w = 1 - f * f;
                c.Dot(px + swing * 26 + f * r * .92, cy + 2.6 * f * f, 1.4 + 2.1 * w, ruby, .20 * w * cast);
                c.Dot(px + swing * 26 + f * r * .60, cy + .4 + 1.5 * f * f, .7 + .8 * w, warm, .42 * w * cast);
            }
            Halo(c, px, py, r * 1.8, Dyed(Berry), .22);
            Stamp(c, Glass.Baubles[0], px, py, r, -swing, 1);
            // The lamp slides across the shoulder of the glass as it turns.
            double pass = Unit((u - .10) / .42), glance = Lobe(pass - .5, .26), at = -2.5 + 1.5 * pass;
            Glint(c, px + Math.Cos(at) * r * .62, py + Math.Sin(at) * r * .62, 7.5, .35, Dyed(Candle), glance);
            // Three grains of gold shaken from the thread.
            for (int k = 0; k < 3; k++)
            {
                double f = Unit((u - .06 - .05 * k) / .62), side = k - 1 + .3 * Seed(k + 3);
                c.Dot(px + side * (7 + 13 * f), py - r * 1.1 + 34 * f * f - 8 * f, 1.5, Dyed(Brass), .7 * Lobe(f - .4, .3));
                c.Dot(px + side * (7 + 13 * f), py - r * 1.1 + 34 * f * f - 8 * f, .8, Dyed(Glow), Lobe(f - .4, .3));
            }
        }

        // Pieces that only the box needs. Light stays where it is while an
        // ornament swings, so metal and leaves are baked at several leans and
        // the nearest two are mixed. The outline is the same in all of them.
        internal static class Box
        {
            internal const int Leans = 5, Bell = 0, Leaf = Leans, Crumb = 2 * Leans, End = Crumb + 3, Mouth = End + 2, Ball = Mouth + 1,
                               Berry = Ball + 1, Packed = Berry + 1, Slumped = Packed + 1;
            internal const double Lean = .30;
            internal static readonly Sprite[] Piece = Make();

            static Sprite[] Make()
            {
                var set = new Sprite[Slumped + 1];
                for (int i = 0; i < set.Length; i++)
                    set[i] = Carve(i);
                return set;
            }
        }

        static Sprite Carve(int i)
        {
            double lean = (i % Box.Leans - Box.Leans / 2) * Box.Lean;
            if (i < Box.Leaf)
                return Bake(96, 1, (x, y) => Turned(x, y, lean, false));
            if (i < Box.Crumb)
                return Bake(80, 1.02, (x, y) => Waxed(x, y, lean * 1.6));
            if (i < Box.End)
                return Bake(32, 1.1, (x, y) => Packing(x, y, 71 + i * 13, .30, .34));
            if (i < Box.Mouth)
                return Bake(96, 1.02, (x, y) => Crepe(x, y, i == Box.End ? -1 : 1));
            if (i == Box.Mouth)
                return Bake(96, 1, (x, y) => Turned(x, y, 0, true));
            if (i == Box.Ball)
                return Bake(32, 1.1, Pea);
            if (i == Box.Berry)
                return Bake(40, 1.06, (x, y) => Fruit(x, y, 0, 0, 1));
            return i == Box.Packed ? Bake(72, 1.12, (x, y) => Packing(x, y, 5, .13, .11)) : Bake(112, 1.12, Slump);
        }

        // Mix the two leans on either side of this one.
        static void Relit(EdgeCanvas c, int first, double lean, double x, double y, double rx, double ry, double turn, double a)
        {
            double at = Math.Max(0, Math.Min(Box.Leans - 1.001, lean / Box.Lean + Box.Leans / 2));
            int k = (int)at;
            Stamp(c, Box.Piece[first + k], x, y, rx, ry, turn, a);
            Stamp(c, Box.Piece[first + k + 1], x, y, rx, ry, turn, a * (at - k));
        }

        // Brass has weight. The bell tips once from its ring, the clapper follows
        // late, and when the two meet a thin ring of light leaves the lip.
        static void Chime(EdgeCanvas c, double x, double y, double u)
        {
            double r = 12.5, tip = -.66 * Math.Exp(-u * 2.6) * Math.Sin(u * 14.5), late = -.95 * Math.Exp(-u * 2.2) * Math.Sin(u * 14.5 - 1.15) * Smooth(u / .08);
            double drop = 1 - Math.Pow(1 - Unit(u / .14), 3), py = y + 3 * (1 - drop), co = Math.Cos(tip), si = Math.Sin(tip);
            double mx = x - si * r * .86, my = py + co * r * .86;
            Halo(c, mx, my + 2, r * 1.5, Dyed(Amber), .20);
            Stamp(c, Box.Piece[Box.Mouth], mx, my, r, tip, 1);
            double cx = x - si * r * .55, cy = py + co * r * .55, ex = cx - Math.Sin(late) * r * 1.08, ey = cy + Math.Cos(late) * r * 1.08;
            c.Line(cx, cy, ex, ey, 1.2, Dyed(0x5A300C), 1);
            Stamp(c, Box.Piece[Box.Ball], ex, ey, r * .20, 0, 1);
            Relit(c, Box.Bell, tip, mx, my, r, r, tip, 1);
            double ring = Unit((u - .13) / .40), wide = 1 - (1 - ring) * (1 - ring);
            if (ring > 0)
                Peal(c, x - si * r * (1.50 + .46 * wide), py + co * r * (1.50 + .46 * wide), r * (.80 + .62 * wide), .34, tip * .6, 1, (1 - Smooth((ring - .25) / .75)) * Smooth(ring * 7));
        }

        // The near half of a ring, seen from the side. It is brightest where the
        // clapper struck and thins to nothing at both ends.
        static void Peal(EdgeCanvas c, double x, double y, double wide, double flat, double turn, double struck, double a)
        {
            if (a < .01)
                return;
            double co = Math.Cos(turn), si = Math.Sin(turn), inv = 1 / c.Scale, reach = wide + 3;
            int left = Math.Max(c.First, (int)((x - reach) * c.Scale)), right = Math.Min(c.Last, (int)((x + reach) * c.Scale));
            int top = Math.Max(0, (int)((y - reach * .8) * c.Scale)), bottom = Math.Min(c.Height - 1, (int)((y + reach * .8) * c.Scale));
            int edge = Dyed(0xB0701A), heart = Dyed(Glow);
            for (int j = top; j <= bottom; j++)
            {
                int p = c.Origin + left * c.Along + j * c.Inward;
                for (int i = left; i <= right; i++, p += c.Along)
                {
                    double dx = (i + .5) * inv - x, dy = (j + .5) * inv - y, ex = dx * co + dy * si, ey = (dy * co - dx * si) / flat;
                    double near = .5 + .5 * ey / wide;
                    if (near < .3)
                        continue;
                    double rr = Math.Sqrt(ex * ex + ey * ey), slope = Math.Sqrt(ex * ex + ey * ey / (flat * flat)) / Math.Max(.01, rr), d = Math.Abs(rr - wide) / slope;
                    if (d > 3)
                        continue;
                    double power = Unit((near - .3) * 1.5) * Unit(.66 + .46 * struck * ex / wide);
                    c.Blend(p, edge, (int)(255 * a * power * Lobe(d, .60 + .60 * near)));
                    c.Blend(p, heart, (int)(255 * a * power * Lobe(d, .20 + .24 * near)));
                }
            }
        }

        static Tone Pea(double x, double y)
        {
            double d = x * x + y * y;
            if (d >= 1)
                return new Tone();
            var t = Metal(x, y, Math.Sqrt(1 - d), Tone.Of(0xE2A03C), .15).Lit(1 - .5 * d * d);
            t.A = Unit((1 - Math.Sqrt(d)) * 14);
            return t;
        }

        const double BellTall = 1.42, BellTop = -.80;

        static class Lathe
        {
            internal static readonly double[] Curve = Turn();

            // Half the width of a bell from crown to lip, as a founder would sweep it.
            static double[] Turn()
            {
                double[] at = { 0, .04, .12, .28, .52, .72, .86, .95, 1 }, wide = { .02, .20, .335, .405, .455, .52, .61, .72, .79 };
                var curve = new double[130];
                for (int i = 0, k = 0; i < curve.Length; i++)
                {
                    double t = Math.Min(1, i / 128.0);
                    while (k < at.Length - 2 && t > at[k + 1])
                        k++;
                    double f = (t - at[k]) / (at[k + 1] - at[k]), g = f * f, h = g * f;
                    double span = at[k + 1] - at[k], m0 = k == 0 ? 5 : (wide[k + 1] - wide[k - 1]) / (at[k + 1] - at[k - 1]);
                    double m1 = k == at.Length - 2 ? 1.2 : (wide[k + 2] - wide[k]) / (at[k + 2] - at[k]);
                    curve[i] = (2 * h - 3 * g + 1) * wide[k] + (h - 2 * g + f) * span * m0 + (3 * g - 2 * h) * wide[k + 1] + (h - g) * span * m1;
                }
                return curve;
            }
        }

        static double Swept(double h)
        {
            double t = Unit(h / BellTall) * 128;
            int k = (int)t;
            return Lathe.Curve[k] + (Lathe.Curve[k + 1] - Lathe.Curve[k]) * (t - k);
        }

        // A bell turned on a lathe and seen a little from below, so the mouth is
        // open. Each sample walks into the picture until it meets brass.
        static Tone Turned(double x, double y, double lean, bool inside)
        {
            const double co = .927, si = .375;
            double hoop = Math.Abs(Math.Sqrt(x * x + (y + .86) * (y + .86)) - .085) - .034;
            var ring = new Tone();
            if (!inside && hoop < 0)
            {
                ring = Tone.Of(0x7A4A12).To(Tone.Of(0xFFE3A0), Unit(.5 - x * 4 - (y + .86) * 4));
                ring.A = Unit(-hoop * 60);
            }
            if (Math.Abs(x) > .80 || y > .90)
                return ring;
            double yy = y - BellTop, was = 9, z = 1.2;
            bool mouth = false, met = false;
            double h = 0, r = 0;
            for (int k = 0; k < 60 && !met; k++, z -= .04)
            {
                h = yy * co + z * si;
                r = Math.Sqrt(Math.Max(0, x * x + yy * yy + z * z - h * h));
                if (h < 0 || h > BellTall)
                {
                    was = h;
                    continue;
                }
                double wide = Swept(h);
                if (!mouth && r < wide)
                {
                    if (was > BellTall && was < 9)
                        mouth = true;
                    else
                        met = true;
                }
                else if (mouth && r > wide - .02)
                    met = true;
                was = h;
            }
            if (!met || mouth != inside)
                return ring;
            z += .04;
            for (int k = 0; k < 6; k++)
            {
                // Close in on the surface from the last step.
                z += (mouth ? r > Swept(h) : r < Swept(h)) ? .02 / (1 << k) : -.02 / (1 << k);
                h = yy * co + z * si;
                r = Math.Sqrt(Math.Max(0, x * x + yy * yy + z * z - h * h));
            }
            double slope = (Swept(h + .012) - Swept(h - .012)) / .024, inv = 1 / Math.Max(.05, r), t = h / BellTall;
            double nx = x * inv, ny = (yy - h * co) * inv - slope * co, nz = (z - h * si) * inv - slope * si;
            if (inside)
            {
                // The far wall takes its light from the page.
                double deep = Unit((BellTall - h) / .8);
                var hollow = Tone.Of(0xD08A34).To(Tone.Of(0x2C1306), .30 + .75 * deep + .25 * nx);
                hollow = hollow.To(Tone.Of(0xFFE0A0), Lobe(t - .985, .022) * .8);
                return hollow;
            }
            // Two pairs of turned rings and a bright bead on the lip.
            double cut = Lobe(t - .60, .013) + Lobe(t - .67, .013) + Lobe(t - .90, .013);
            ny += .55 * (Lobe(t - .615, .012) - Lobe(t - .585, .012) + Lobe(t - .685, .012) - Lobe(t - .655, .012));
            double k1 = 1 / Math.Sqrt(nx * nx + ny * ny + nz * nz);
            nx *= k1;
            ny *= k1;
            nz *= k1;
            double cl = Math.Cos(lean), sl = Math.Sin(lean);
            var brass = Metal(nx * cl - ny * sl, nx * sl + ny * cl, Math.Max(.02, nz), Tone.Of(0xEBAE46), .08);
            brass = brass.Lit((1 - .42 * cut) * (1 - .50 * Smooth((.42 - nz) / .42)));
            brass = brass.To(Tone.Of(0xFFEDB8), Lobe(t - .975, .016) * .55 * Unit(.6 + nz));
            return ring.Under(brass);
        }

        // Two leaves spring open from the stem and three berries take the light
        // in turn.
        static void Sprig(EdgeCanvas c, double x, double y, double u)
        {
            double open = 1 - Math.Exp(-u * 12) * Math.Cos(u * 15), foot = y, size = 12.5 * (.55 + .45 * Smooth(u / .16));
            for (int k = 0; k < 2; k++)
            {
                double side = k == 0 ? -1 : 1, turn = -Tau / 4 + side * (.45 + (k == 0 ? 1.02 : .80) * open), reach = size * (k == 0 ? 1 : .95);
                double lx = x + side * 1.0 + Math.Cos(turn) * reach, ly = foot + Math.Sin(turn) * reach;
                Relit(c, Box.Leaf, (turn + (k == 0 ? Tau / 2 : 0)) / 1.6, lx, ly, reach, reach * (.40 + .60 * Unit(open)) * (k == 0 ? -1 : 1), turn, 1);
            }
            for (int k = 0; k < 3; k++)
            {
                double full = Smooth((u + .05 - .02 * k) / .10), bx = x + (k == 0 ? -3.9 : k == 1 ? 3.7 : .3), by = foot + (k == 2 ? 4.4 : -.4 + k * .6), r = 3.9 * full;
                Stamp(c, Box.Piece[Box.Berry], bx, by, r, 0, 1);
                double lit = Lobe(u - .17 - .10 * k, .05);
                Halo(c, bx, by, 9, Dyed(BerryLight), .5 * lit);
                Glint(c, bx - 1.4, by - 1.7, 5.5, .3, Dyed(Candle), lit);
            }
        }

        // One waxed leaf, stem at the left. The margin rises to each spine and
        // sinks between them, which breaks the light along it.
        static Tone Waxed(double x, double y, double lean)
        {
            double wide, u = (x + .98) / 1.96;
            double v = Rise(x, y, out wide);
            if (v < -9)
                return new Tone();
            double across = Math.Abs(Spine(y, u)), cover = Unit((wide - across) * 40);
            if (cover <= 0)
                return new Tone();
            const double e = .03;
            double w0, dx = (Rise(x + e, y, out w0) - Rise(x - e, y, out w0)) / (2 * e), dy = (Rise(x, y + e, out w0) - Rise(x, y - e, out w0)) / (2 * e);
            if (Math.Abs(dx) > 5 || Math.Abs(dy) > 5)
                dx = dy = 0;
            double k = 1 / Math.Sqrt(1 + dx * dx + dy * dy), nx = -dx * k, ny = -dy * k, nz = k;
            double cl = Math.Cos(lean), sl = Math.Sin(lean), ax = nx * cl - ny * sl, ay = nx * sl + ny * cl;
            double key = Unit(-.50 * ax - .66 * ay + .56 * nz);
            var t = Tone.Of(0x052A17).To(Tone.Of(0x2A8A45), key * key * 1.25);
            var see = Room(2 * nz * ax, 2 * nz * ay, 2 * nz * nz - 1);
            t = t.Plus(new Tone(see.R, see.G, see.B * .62), .26);
            t = t.To(Tone.Of(0xF1FFF4), Math.Pow(key, 18) * .85);
            t = t.To(Tone.Of(0xA9DB9E), Lobe(across, .020) * .8 * (1 - .5 * u));
            t = t.To(Tone.Of(0xD8E8A8), Unit((across - wide + .035) * 30) * .45);
            t.A = cover;
            return t;
        }

        static double Rise(double x, double y, out double wide)
        {
            double u = (x + .98) / 1.96;
            wide = 0;
            if (u <= 0 || u >= 1)
                return -99;
            double v = Spine(y, u), body = Math.Pow(Math.Sin(Math.PI * Math.Pow(u, .88)), .62) * .56 * Math.Pow(Unit((1 - u) * 3.4), .7);
            // Between two spines the margin hangs like a chain.
            double tooth = (u + .16 * Math.Abs(v) * (u - .15)) * 3.7 + .32, saw = tooth - Math.Floor(tooth), chain = Math.Pow(Math.Abs(2 * saw - 1), 1.7);
            wide = body * (.50 + .50 * chain) + .016 * Unit((1 - u) * 12);
            double f = v / Math.Max(.05, body);
            return -.50 * Math.Abs(v) + .30 * (chain - .4) * f * f;
        }

        // Distance from the midrib, which bends a little.
        static double Spine(double y, double u) { return y - .12 * Math.Sin(u * 3.1) + .06; }

        // Cut from sheet brass. It hangs edge on, a single upright spark, then
        // turns to face the page, and every plane takes the window in its turn.
        static void TurningStar(EdgeCanvas c, double x, double y, double u)
        {
            double face = 1.50 * (1 - Smooth(u / .36)) - .75 * Smooth((u - .28) / .38), co = Math.Cos(face), si = Math.Sin(face);
            double grown = .50 + .50 * (1 - Math.Pow(1 - Unit((u + .04) / .18), 3));
            Halo(c, x, y, 19 * grown, Dyed(Amber), .22);
            for (int layer = 0; layer < 2; layer++)
            {
                double reach = layer == 0 ? 10.5 * Smooth((u - .05) / .18) : 18 * grown, waist = layer == 0 ? 3.0 : 4.2, lift = layer == 0 ? 2.2 : 5.4, turn = layer == 0 ? Tau / 8 : 0;
                if (reach < waist)
                    continue;
                for (int pass = 0; pass < 2; pass++)
                    for (int k = 0; k < 4; k++)
                    {
                        double t = turn + k * Tau / 4, cx = Math.Cos(t), cy = Math.Sin(t), far = reach * (layer == 1 && (k & 1) == 0 ? .78 : 1);
                        double tx = x + cx * far * co, ty = y + cy * far, hx = x + lift * si, hy = y;
                        for (int s = -1; s <= 1; s += 2)
                        {
                            double b = t + s * Tau / 8, vx = Math.Cos(b) * waist, vy = Math.Sin(b) * waist;
                            if (pass == 0)
                            {
                                // A dark edge gives pale metal an outline on paper.
                                c.Line(x + vx * co, y + vy, tx, ty, .9, Dyed(0x6B3A0C), .8);
                                continue;
                            }
                            // The normal of heart, waist and tip, turned with the star.
                            double ax = vx, ay = vy, az = -lift, bx = cx * far, by = cy * far, bz = -lift;
                            double nx = ay * bz - az * by, ny = az * bx - ax * bz, nz = ax * by - ay * bx, n = (nz < 0 ? -1 : 1) / Math.Sqrt(nx * nx + ny * ny + nz * nz);
                            nx *= n;
                            ny *= n;
                            nz *= n;
                            double qx = nx * co + nz * si, qz = nz * co - nx * si;
                            Facet(c, hx, hy, x + vx * co, y + vy, tx, ty, Sheet(qx - .10 * cx, ny - .10 * cy, qz), Sheet(qx + .16 * cx, ny + .16 * cy, qz), 1);
                        }
                        c.Line(hx, hy, tx, ty, .40, Dyed(0xFFF3CF), .55 * (layer == 0 ? .5 : 1));
                    }
            }
            Glint(c, x + 5 * si, y - 1, 10 * co * co, 0, Dyed(Candle), Lobe(u - .24, .07));
        }

        // Polished sheet: brown where it looks into the room and nearly white
        // where it finds the window.
        static int Sheet(double nx, double ny, double nz)
        {
            double k = 1 / Math.Sqrt(nx * nx + ny * ny + nz * nz);
            nx *= k;
            ny *= k;
            nz *= k;
            double key = Unit(-.62 * nx - .70 * ny + .36 * nz);
            var see = Room(2 * nz * nx, 2 * nz * ny, 2 * nz * nz - 1);
            double light = .04 + .98 * key + .07 * (see.R + see.G + see.B);
            return Dyed(Rgb(Tone.Of(0x5A2A06).To(Tone.Of(0xECAC3C), light * 1.45).To(Tone.Of(0xFFFBEA), (light - .60) * 2.2)));
        }

        static int Rgb(Tone t)
        {
            return (int)(255 * Unit(t.R)) << 16 | (int)(255 * Unit(t.G)) << 8 | (int)(255 * Unit(t.B));
        }

        // One flat plane of metal, shaded from its first corner to its last.
        static void Facet(EdgeCanvas c, double ax, double ay, double bx, double by, double tx, double ty, int heart, int tip, double alpha)
        {
            double s = c.Scale;
            ax = ax * s - .5;
            ay = ay * s - .5;
            bx = bx * s - .5;
            by = by * s - .5;
            tx = tx * s - .5;
            ty = ty * s - .5;
            double area = (bx - ax) * (ty - ay) - (by - ay) * (tx - ax);
            if (Math.Abs(area) < .02)
                return;
            double sign = area < 0 ? -1 : 1;
            double l0 = sign / Math.Max(.01, Math.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay)));
            double l1 = sign / Math.Max(.01, Math.Sqrt((tx - bx) * (tx - bx) + (ty - by) * (ty - by)));
            double l2 = sign / Math.Max(.01, Math.Sqrt((ax - tx) * (ax - tx) + (ay - ty) * (ay - ty)));
            double inv = 1 / area, full = 255 * Math.Min(1, alpha);
            int left = Math.Max(c.First, (int)Math.Floor(Math.Min(ax, Math.Min(bx, tx)))), right = Math.Min(c.Last, (int)Math.Ceiling(Math.Max(ax, Math.Max(bx, tx))));
            int top = Math.Max(0, (int)Math.Floor(Math.Min(ay, Math.Min(by, ty)))), bottom = Math.Min(c.Height - 1, (int)Math.Ceiling(Math.Max(ay, Math.Max(by, ty))));
            for (int j = top; j <= bottom; j++)
            {
                int p = c.Origin + left * c.Along + j * c.Inward;
                for (int i = left; i <= right; i++, p += c.Along)
                {
                    double e0 = (bx - ax) * (j - ay) - (by - ay) * (i - ax), e1 = (tx - bx) * (j - by) - (ty - by) * (i - bx), e2 = (ax - tx) * (j - ty) - (ay - ty) * (i - tx);
                    double cover = Math.Min(e0 * l0, Math.Min(e1 * l1, e2 * l2)) + .5;
                    if (cover > 0)
                        c.Blend(p, Mix(heart, tip, e0 * inv), (int)(full * Math.Min(1, cover)));
                }
            }
        }

        // The way the snowball is thrown: along under the line, and down.
        const double Throw = .46;

        // Thrown from the left. It meets the page, bursts on the far side and
        // slides a little before it goes.
        static void Snowball(EdgeCanvas c, double x, double y, double u)
        {
            const double land = .14;
            double after = Unit((u - land) / (1 - land)), hit = Smooth((u - land + .015) / .03), open = 1 - Math.Pow(1 - after, 5), gone = Smooth((u - .30) / .34);
            double slide = 5 * after * after;
            if (hit < 1)
            {
                double come = 1 - Unit((u + .03) / (land + .03));
                Stamp(c, Box.Piece[Box.Packed], x - 2 - 17 * come, y - 1 - 5 * come, 8.5 * (1 + .20 * come), come * 1.2, (1 - hit));
            }
            if (hit <= 0)
                return;
            // Dry powder goes on in the direction of the throw.
            for (int k = 0; k < 3; k++)
            {
                double q = Throw + (k - 1) * .52, n = Seed(k * 7 + 3), away = 7 + (8 + 4 * n) * open, size = 6 + 5.5 * open;
                Stamp(c, Ice.Powder[(k * 2 + 1) % Ice.HandKinds], x + Math.Cos(q) * away, y + Math.Sin(q) * away + slide * .5, size * 1.15, size * .75, q, hit * (1 - .6 * gone));
            }
            Stamp(c, Box.Piece[Box.Slumped], x, y + slide, 20 * (.74 + .26 * open), 0, hit);
            for (int k = 0; k < 8; k++)
            {
                double n = Seed(k * 5 + 60), q = Throw + (k - 3.5) * .27 + .3 * (n - .5), away = 11 + (10 + 6 * Seed(k + 70)) * open;
                double px = x + Math.Cos(q) * away, py = y + Math.Sin(q) * away + 11 * after * after, b = hit;
                if (k == 2 || k == 6)
                    Stamp(c, Ice.Crystal[k * 3 % Ice.Kinds], px, py, 3.4, n * 6 + after * 3, b);
                else
                    Stamp(c, Box.Piece[Box.Crumb + k % 3], px, py, (.9 + 1.5 * n * n) * (1 - .4 * gone), k + after * 5, b);
            }
        }

        // Packed snow: a lump, not a ball. Blue in the hollows, warm on top.
        static Tone Packing(double x, double y, int salt, double rough, double rim)
        {
            double d = Math.Sqrt(x * x + y * y), q = Math.Atan2(y, x);
            double edge = 1 - rough * (Noise(Math.Cos(q) * 1.7 + 9, Math.Sin(q) * 1.7 + 9, salt) + .5 * Noise(Math.Cos(q) * 5 + 30, Math.Sin(q) * 5 + 30, salt + 1));
            double f = d / edge;
            if (f >= 1)
                return new Tone();
            return Rimmed(Drift(x / edge, y / edge, Math.Sqrt(1 - f * f), x, y, salt, Unit((1 - f) * 16)), (1 - f) / rim, x, y);
        }

        // Where the clods lie after the blow. Each is half an egg that points away
        // from it: x, y, its direction, half its length and half its width.
        static class Clods
        {
            internal const int Fingers = 17, Count = Fingers * 4 + 1;
            internal static readonly double[] Table = Scatter();

            static double[] Scatter()
            {
                var t = new double[Count * 6];
                for (int k = 0; k < Count; k++)
                {
                    int finger = k % Fingers, step = k / Fingers;
                    double q = Throw + ((finger * 7 % Fingers) + .5 + .55 * (Seed(finger + 300) - .5)) * Tau / Fingers, fling = .5 + .5 * Math.Cos(q - Throw);
                    double far = (.24 + .76 * Math.Pow(fling, 1.5)) * (.58 + .52 * Seed(finger * 3 + 311)), f = (step + .5) / 4, away = 0, wide = .42, tall = .44;
                    if (step < 4)
                    {
                        // The last drop of a long finger has let go.
                        away = .20 + (far - .20) * (f + .10 * (Seed(k * 3 + 320) - .5)) + (step == 3 ? .05 * fling : 0);
                        wide = (.125 - .070 * f) * (.62 + .76 * Seed(k * 5 + 330));
                        tall = wide * (2.3 - .9 * f);
                    }
                    int p = k * 6;
                    t[p] = Math.Cos(q) * away - .21 * Math.Cos(Throw);
                    t[p + 1] = Math.Sin(q) * away - .21 * Math.Sin(Throw);
                    t[p + 2] = Math.Cos(q);
                    t[p + 3] = Math.Sin(q);
                    t[p + 4] = tall;
                    t[p + 5] = wide;
                }
                return t;
            }
        }

        // A snowball after it has met the page: a thick heart, still round on the
        // side it came from, and fingers of snow driven out on the other.
        static Tone Slump(double x, double y)
        {
            double nx = 0, ny = 0, nz = 0, edge = -1;
            double[] t = Clods.Table;
            for (int i = 0; i < t.Length; i += 6)
            {
                double ox = x - t[i], oy = y - t[i + 1], co = t[i + 2], si = t[i + 3], wide = t[i + 5];
                double p = (ox * co + oy * si) / t[i + 4], v = (oy * co - ox * si) / wide, d = p * p + v * v;
                if (d >= 1)
                    continue;
                // Neighbours press into each other: the higher one shows.
                double h = Math.Sqrt(1 - d), w = Math.Exp(24 * h * wide) - .98;
                nx += w * (p * co - v * si);
                ny += w * (p * si + v * co);
                nz += w * (h + .06);
                edge = Math.Max(edge, (1 - Math.Sqrt(d)) * wide);
            }
            if (edge < 0)
                return new Tone();
            double inv = 1 / Math.Max(.0001, Math.Sqrt(nx * nx + ny * ny + nz * nz));
            return Rimmed(Drift(nx * inv, ny * inv, nz * inv, x, y, 23, Unit(edge * 44)), edge / .042, x, y);
        }

        // White snow on white paper is only as good as its edge.
        // It is firm in some places and thin in others, as a real one is.
        static Tone Rimmed(Tone t, double inwards, double x, double y)
        {
            double a = t.A;
            t = t.To(Tone.Of(IceEdge), (.34 + .50 * Noise(x * 3 + 9, y * 3 + 9, 77)) * Smooth(1.15 - inwards));
            t.A = a;
            return t;
        }

        static Tone Drift(double nx, double ny, double nz, double x, double y, int salt, double cover)
        {
            const double e = .08;
            double n0 = Pack(x, y, salt), gx = (Pack(x + e, y, salt) - n0) / e, gy = (Pack(x, y + e, salt) - n0) / e;
            nx -= .13 * gx;
            ny -= .13 * gy;
            double k = 1 / Math.Sqrt(nx * nx + ny * ny + nz * nz), key = Unit((-.42 * nx - .62 * ny + .58 * nz) * k * .80 + .24);
            var t = Tone.Of(0x2F68B4).To(Tone.Of(0x9FC4EC), key * 1.7).To(Tone.Of(0xFFFFFF), Smooth((key - .43) / .30));
            // Grains that happen to face the lamp.
            double grain = Seed((int)Math.Floor(x * 21 + 400) * 811 + (int)Math.Floor(y * 21 + 400));
            t = t.Lit(.965 + .05 * grain).To(Tone.Of(0xFFF1D2), grain > .93 ? .8 * key : .22 * key * key * key);
            t = t.To(Tone.Of(0x3E78C2), Smooth((.70 - nz) / .54) * .86);
            t.A = cover;
            return t;
        }

        static double Pack(double x, double y, int salt)
        {
            return .75 * Noise(x * 2.4 + 20, y * 2.4 + 20, salt + 3) + .25 * Noise(x * 6.5 + 40, y * 6.5 + 40, salt + 4);
        }

        // Pulled from both ends. A snap of light in the middle, and three curls
        // of paper that were wound up inside drop out of it.
        static void Cracker(EdgeCanvas c, double x, double y, double u)
        {
            const double snap = .12;
            double after = Unit((u - snap) / (1 - snap)), part = 1 - Math.Pow(1 - after, 5), pull = Smooth((u + .02) / (snap + .02));
            double flash = Smooth((u - snap + .02) / .03) * (1 - Smooth((u - snap - .02) / .14));
            double tilt = -.11, co = Math.Cos(tilt), si = Math.Sin(tilt);
            Halo(c, x, y, 16, Dyed(Amber), .50 * flash);
            for (int k = 0; k < 2; k++)
            {
                double side = k == 0 ? -1 : 1, away = 8.6 + .6 * pull + 9.5 * part, turn = tilt + side * .42 * part, drop = 7 * after * after;
                Stamp(c, Box.Piece[Box.End + k], x + side * away * co, y + side * away * si + 2.5 * part + drop, 11, turn, 1);
            }
            if (after <= 0)
            {
                // The band that holds it together until it goes.
                c.Line(x + si * 4.0, y - co * 4.0, x - si * 4.0, y + co * 4.0, 2.3, Dyed(0x9A6218), 1);
                c.Line(x + si * 3.4, y - co * 3.4, x - si * 1.6, y + co * 1.6, 1.3, Dyed(0xF6CB6A), 1);
                c.Line(x + si * 2.8, y - co * 2.8, x + si * .8, y - co * .8, .7, Dyed(0xFFF6DA), 1);
            }
            for (int k = 0; k < 3 && after > 0; k++)
                Curl(c, x, y, k, after);
            if (flash < .01)
                return;
            for (int k = 0; k < 9; k++)
            {
                // Splinters of light, long ones and short, none of them opposite another.
                double t = k * Tau / 9 + .55 * Seed(k + 5), r0 = 3 + 18 * after, r1 = r0 + (3 + 7 * Seed(k + 30)) * (1 - 2.4 * after), fx = Math.Cos(t), fy = Math.Sin(t), m = (r0 + r1) * .5;
                c.Line(x + fx * r0, y + fy * r0, x + fx * r1, y + fy * r1, .55, Dyed(Amber), flash);
                c.Line(x + fx * r0, y + fy * r0, x + fx * m, y + fy * m, .9, Dyed(Glow), flash);
            }
            c.Dot(x, y, 8.5 * flash, Dyed(Candle), Math.Sqrt(flash));
            c.Dot(x, y, 5.4 * flash, 0xFFFFFF, flash);
        }

        // Paper wound round a pencil and let go. The strip runs across its own coil,
        // so it keeps its width all the way round: bright where it passes in front,
        // dark where you see the inside.
        static void Curl(EdgeCanvas c, double x, double y, int k, double after)
        {
            double open = 1 - Math.Pow(1 - after, 6), dir = Tau / 4 - (k == 0 ? -.86 : k == 1 ? .06 : .80), reach = (k == 1 ? 21 : 18) * open;
            double coil = (k == 1 ? 3.0 : 2.7) * (.30 + .70 * open), turns = k == 1 ? 2.1 : 1.75, wide = k == 1 ? 2.7 : 2.5, bend = (k - 1) * .62;
            int front = k == 0 ? Dyed(0x1F8A5B) : Dyed(0xE8AE45), deep = k == 0 ? Dyed(0x0B4A33) : Dyed(0x8A5712), light = k == 0 ? Dyed(0xBDF0CB) : Dyed(0xFFF4CF);
            int steps = (int)(turns * 26);
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i <= steps; i++)
                {
                    double f = i / (double)steps, t = f * turns * Tau + 1.9 + k * 1.1 + after * 3, near = Math.Sin(t), side = Math.Cos(t);
                    if (near >= 0 != (pass == 1))
                        continue;
                    // The axis leans over as the free end gets heavier.
                    double lean = dir + bend * f, ax = Math.Cos(lean), ay = Math.Sin(lean), along = 5 * open + reach * f, across = coil * (.80 + .35 * f) * side;
                    double px = x + Math.Cos(dir + bend * f * .5) * along - ay * across, py = y + Math.Sin(dir + bend * f * .5) * along + ax * across + 8 * after * after * (.4 + f);
                    double half = wide * .5 * Smooth(f * 14 + .3) * Smooth((1 - f) * 14 + .3), key = Unit(.40 + .42 * near + .52 * (.48 * ay - .62 * ax) * side);
                    int rgb = pass == 0 ? Mix(deep, front, .55 * (1 - key)) : key > .62 ? Mix(front, light, (key - .62) * 2.2) : Mix(deep, front, .25 + key * 1.2);
                    c.Line(px - ax * half, py - ay * half, px + ax * half, py + ay * half, 1.25, rgb, 1);
                }
        }

        // One half of a cracker, torn end towards the middle. Crepe gathers into
        // the neck, and the pleats fan out again in the frill.
        static Tone Crepe(double x, double y, int side)
        {
            double s = (x * side + .97) / 1.94;
            if (s < 0 || s > 1)
                return new Tone();
            double neck = Smooth(1 - Math.Abs(s - .55) / .135), flare = Smooth((s - .56) / .30), wide = .40 - .29 * neck + (s > .55 ? .12 * flare : 0);
            double v = y / wide;
            if (Math.Abs(v) >= 1)
                return new Tone();
            double round = Math.Asin(v), fold = Math.Sin(round * 8 + .8) * (.75 * Smooth(1 - Math.Abs(s - .55) / .22) + .45 * flare);
            // Torn at one end, pinked at the other.
            double tear = .025 + .05 * Noise(y * 13 + 30, 4 + side), saw = Math.Abs((round * 3.2 % 1 + 1) % 1 - .5) * .09;
            double cover = Unit((1 - Math.Abs(v)) * wide * 40) * Unit((s - tear) * 80) * Unit((1 - .01 - saw - s) * 80);
            if (cover <= 0)
                return new Tone();
            double slope = s < .55 ? .5 * neck : -.45 * flare * (1 - flare) - .4 * neck, ny = Math.Max(-.97, Math.Min(.97, v * .95 + .42 * fold)), nx = slope * side;
            double nz = Math.Sqrt(Math.Max(.03, 1 - ny * ny)), k = 1 / Math.Sqrt(nx * nx + ny * ny + nz * nz);
            nx *= k;
            ny *= k;
            nz *= k;
            bool gold = s > .325 && s < .385 || s > .86 && s < .905 || Math.Abs(s - .55) < .018;
            var t = Metal(nx, ny, nz, Tone.Of(gold ? 0xF2BC55 : 0xD81F38), gold ? .1 : .55);
            if (!gold)
                t = t.Plus(Tone.Of(0xD81F38), .22 + .16 * fold);
            t = t.To(Tone.Of(gold ? 0x6B3A0C : 0x3E0410), Smooth((Math.Abs(v) - .72) / .28) * .55);
            t = t.To(Tone.Of(0xFFF3DC), Unit((tear + .035 - s) * 60) * .85);
            t.A = cover;
            return t;
        }
    }

    internal sealed partial class ChristmasDesign
    {
        // The ornaments hang below the point of the click, so the practice page looks lower.
        internal override Rectangle PreviewBounds(int scene)
        {
            return scene == 0 ? SpellScenes.Frame(512, 376, 0, 66) : Rectangle.Empty;
        }
    }
}
