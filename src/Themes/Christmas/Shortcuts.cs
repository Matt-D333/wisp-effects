// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Collections.Generic;

namespace WispDesktop
{
    // Small stories. A present is folded round a light and later opened again,
    // snow goes home, a star finds its tree, and a lantern's light slips from one
    // wreath into another. Each is built in depth and seen from one gentle height.
    internal static partial class Yule
    {
        internal static void Shortcut(Marks m, GestureKind kind, double u, double a, float scale)
        {
            switch (kind)
            {
            case GestureKind.Copy: Stories.Copy(m, u, a, scale); break;
            case GestureKind.CopyHold: Stories.Hold(m, u, a, scale); break;
            case GestureKind.Paste: Stories.Paste(m, u, a, scale); break;
            case GestureKind.Undo: Stories.Undo(m, u, a, scale); break;
            case GestureKind.Save: Stories.Save(m, u, a, scale); break;
            case GestureKind.Scroll: Stories.Scroll(m, u, a, scale); break;
            case GestureKind.CrossDisplays: Stories.Cross(m, u, a, scale); break;
            }
        }

        // Switching windows. A fine garland is pulled out of the middle by both
        // ends, so its lamps run past on the way to the sides.
        internal static void Drawn(Marks m, double half, double reach, double u, double a, bool quiet)
        {
            float real, scale, ox, oy;
            using (var place = m.Target.Transform)
            {
                var e = place.Elements;
                real = e[0];
                scale = Math.Max(.5f, Math.Min(4, real));
                ox = e[4];
                oy = e[5];
            }
            var c = Marks.Plate((int)Math.Ceiling(half * scale), (int)Math.Ceiling(13 * scale), 1);
            c.Scale = scale;
            double middle = c.Width * .5 / scale, axis = c.Height * .5 / scale, front = reach + 26 * u;
            // Everything is measured back from the moving ends, so it all travels together.
            for (int side = -1; side <= 1; side += 2)
            {
                int last = -1, salt = side < 0 ? 5000 : 9000;
                double back = 6;
                for (int k = 0; back < front + 8; k++)
                {
                    int kind = (int)(Strand.Kinds * Seed(salt + k * 5));
                    kind = kind == last ? (kind + 1) % Strand.Kinds : kind;
                    last = kind;
                    double size = .84 + .30 * Seed(salt + k * 5 + 1), tall = size * (.86 + .28 * Seed(salt + k * 5 + 2));
                    Lay(c, kind, middle, axis, side, front - back, size, tall, front, a);
                    back += (19 + 4 * Seed(salt + k * 5 + 3)) * size;
                }
                // Lamps sit at uneven places on the wire.
                for (int k = 0; k * 22.5 < front; k++)
                {
                    int id = salt + 2000 + k * 7;
                    double s = (k * .5 + Seed(id)) * 45, d = front - s;
                    if (d < 0 || d > half + 10 || Seed(id + 1) > .56)
                        continue;
                    double y = axis + Swing(d) + (Seed(id + 3) - .5) * 4, b = a * Shown(s);
                    Stamp(c, Strand.Lamp, middle + side * d, y, 8 + 2.6 * Seed(id + 4), 0, b);
                }
            }
            if (scale != real)
            {
                m.Project(c);
                return;
            }
            // A strip can be an odd number of pixels high. Half a pixel out, GDI+ would
            // resample the whole width, which is slow and blurs every needle.
            var saved = m.Target.Save();
            m.Target.ResetTransform();
            m.Target.TranslateTransform((float)Math.Round(ox - c.Width * .5) + c.Width / 2, (float)Math.Round(oy - c.Height * .5) + c.Height / 2);
            c.Scale = 1;
            m.Project(c);
            m.Target.Restore(saved);
        }

        static double Swing(double d) { return 3.0 * Math.Sin(d * .019 + .8) + 1.3 * Math.Sin(d * .053 + 2); }

        // Thin at the moving end and faint for a while behind it.
        static double Shown(double s) { return Smooth((s + 5) / 26) * (.45 + .55 * Smooth((s + 4) / 190)); }

        // Lay one length along the curve, a column of pixels at a time. Bending the
        // columns keeps every needle upright and joins the lengths without a kink.
        static void Lay(EdgeCanvas c, int kind, double middle, double axis, int side, double at, double size, double tall, double front, double a)
        {
            var s = Strand.Length[kind];
            if (!Worn.Plain)
                s = Worn.Of(s);
            double k = c.Scale, half = s.Extent * size, from = Math.Max(-7, at - half), to = Math.Min(c.Width * .5 / k + 1, at + half);
            var steps = s.Level;
            var filled = Strand.Rows(kind);
            if (from >= to || steps == null || filled == null)
                return;
            int level = 0, n = s.Size;
            double fine = n / (2 * s.Extent * size * k);
            while (fine > 2.4 && level + 1 < steps.Length)
            {
                fine *= .5;
                level++;
            }
            n >>= level;
            var data = steps[level];
            var rows = filled[level];
            // A parabola through three points is as good as the curve over so short a run.
            double y0 = Swing(at), ya = Swing(at - half), yb = Swing(at + half), slope = (yb - ya) * .5, bow = (ya + yb) * .5 - y0;
            double x0 = side > 0 ? from : -to, x1 = side > 0 ? to : -from, fall = n / (2 * s.Extent * tall * k), mid = n * .5 - .5;
            int left = Math.Max(0, (int)Math.Ceiling((middle + x0) * k - .5)), right = Math.Min(c.Width - 1, (int)((middle + x1) * k - .5));
            int dv = (int)(fall * 65536), limit = (n - 1) << 16;
            const uint rb = 0x00ff00ff;
            for (int i = left; i <= right; i++)
            {
                double d = side * ((i + .5) / k - middle), f = (d - at) / half, tu = (f + 1) * n * .5 - .5;
                // The two halves pass each other in the middle.
                int strength = (int)(256 * a * Shown(front - d) * Smooth((d + 7) / 9)), q0 = (int)tu;
                if (strength < 3 || tu < 0 || q0 >= n - 1)
                    continue;
                uint fu = (uint)((tu - q0) * 256), hu = 256 - fu;
                double cy = (axis + y0 + (slope + bow * f) * f) * k - .5;
                int top = Math.Max(0, (int)Math.Ceiling(cy + (rows[2 * q0] - mid) / fall)), bottom = Math.Min(c.Height - 1, (int)(cy + (rows[2 * q0 + 1] - mid) / fall));
                int v = (int)(mid * 65536 + (top - cy) * dv), p = top * c.Width + i;
                for (int j = top; j <= bottom; j++, p += c.Width, v += dv)
                {
                    if ((uint)v >= (uint)limit)
                        continue;
                    int q = (v >> 16) * n + q0;
                    uint a0 = (uint)data[q], a1 = (uint)data[q + 1], b0 = (uint)data[q + n], b1 = (uint)data[q + n + 1];
                    if ((a0 | a1 | b0 | b1) == 0)
                        continue;
                    uint fv = (uint)(v >> 8 & 255), hv = 256 - fv;
                    uint m0 = ((a0 & rb) * hu + (a1 & rb) * fu) >> 8 & rb, m1 = ((b0 & rb) * hu + (b1 & rb) * fu) >> 8 & rb;
                    uint n0 = ((a0 >> 8 & rb) * hu + (a1 >> 8 & rb) * fu) >> 8 & rb, n1 = ((b0 >> 8 & rb) * hu + (b1 >> 8 & rb) * fu) >> 8 & rb;
                    Over(c.Pixels, p, ((m0 * hv + m1 * fv) >> 8 & rb) | ((n0 * hv + n1 * fv) & 0xff00ff00), strength);
                }
            }
        }

        // Lengths of a garland too fine to weave, bound once and laid end to end.
        // There are ten, none follows itself, and each is laid at its own size.
        static class Strand
        {
            internal const int Kinds = 10;
            internal static readonly Sprite[] Length = Bind();
            // The first and last row with anything in it, for each pair of columns.
            static readonly Piece<byte[][]>[] rows = Measure();
            internal static byte[][] Rows(int kind) { return rows[kind].Ask(); }
            internal static readonly Sprite Lamp = Cast(48, 1, (c, o) => {
                Halo(c, o, o, 1, Amber, .85);
                c.Dot(o, o, .25, 0xE08A24, 1);
                c.Dot(o, o, .185, 0xFFF9E4, 1);
            });

            static Piece<byte[][]>[] Measure()
            {
                var all = new Piece<byte[][]>[Kinds];
                for (int i = 0; i < Kinds; i++)
                {
                    var length = Length[i];
                    all[i] = new Piece<byte[][]>(() => Filled(length));
                }
                return all;
            }

            static byte[][] Filled(Sprite length)
            {
                var steps = length.Level;
                var all = new byte[steps.Length][];
                for (int k = 0; k < all.Length; k++)
                {
                    int n = length.Size >> k;
                    var data = steps[k];
                    var rows = all[k] = new byte[2 * n];
                    for (int x = 0; x < n - 1; x++)
                    {
                        int first = n, last = 0;
                        for (int y = 0; y < n; y++)
                            if ((data[y * n + x] | data[y * n + x + 1]) != 0)
                            {
                                first = Math.Min(first, y);
                                last = y + 1;
                            }
                        rows[2 * x] = (byte)Math.Max(0, first - 1);
                        rows[2 * x + 1] = (byte)last;
                    }
                }
                return all;
            }

            static Sprite[] Bind()
            {
                var set = new Sprite[Kinds];
                for (int i = 0; i < Kinds; i++)
                    set[i] = Tied(i * 397 + 12000);
                return set;
            }

            static Sprite Tied(int salt)
            {
                return Cast(144, 18, (c, o) => {
                    for (int layer = 0; layer < 2; layer++)
                        for (int k = 0; k < 4; k++)
                            Sprig(c, o - 8.6 + 5.8 * k + 1.6 * (Seed(salt + k) - .5), o + 1.1 * (Seed(salt + k + 10) - .5), .54 + .26 * Seed(salt + k + 20),
                                  (Seed(salt + k + 30) - .5) * .8, layer, salt + 40 + k * 60);
                });
            }

            static void Sprig(EdgeCanvas c, double x, double y, double size, double turn, int layer, int salt)
            {
                double co = Math.Cos(turn) * size, si = Math.Sin(turn) * size;
                for (int k = 0; k < 7; k++)
                    for (int side = -1; side <= 1; side += 2)
                    {
                        double n = Seed(salt + k * 5 + side + layer * 25), f = k / 6.0, px = -5.5 + 8.6 * f, py = .9 * Math.Sin(f * 2.4 + salt) - .4;
                        double lean = side * (.90 - .45 * f + .3 * (n - .5)), reach = (3.9 - 1.5 * f) * (n > .72 ? 1.45 : .62 + .5 * n), qx = px + Math.Cos(lean) * reach, qy = py + Math.Sin(lean) * reach;
                        c.Line(x + px * co - py * si, y + px * si + py * co, x + qx * co - qy * si, y + qx * si + qy * co, (layer == 0 ? .90 : .50) * size,
                               layer == 0 ? 0x0B3A2A : Mix(0x1A6440, 0xA8E0AC, n * n * .85 + (side < 0 ? .22 : 0)), layer == 0 ? .42 : 1);
                    }
                if (layer == 1)
                    c.Line(x - 5.5 * co, y - 5.5 * si, x + 2.4 * co, y + 2.4 * si, .5 * size, 0x5A4322, .9);
            }
        }

        static class Stories
        {
            // Grow the tree and the wreath before anybody needs them.
            internal static void Tree() { GC.KeepAlive(Wood.Fir); }
            internal static void Wreath() { GC.KeepAlive(Hoop.Needles); }

            // One plate pixel is one screen pixel, so needles and folds stay sharp.
            static EdgeCanvas Sheet(double x, double y, float scale)
            {
                double s = Math.Min(4, scale);
                var c = Marks.Plate((int)Math.Ceiling(x * s), (int)Math.Ceiling(y * s), 1);
                c.Scale = s;
                return c;
            }

            // Solid things fade as one picture. Fading each stroke would let the
            // back of a box show through its front.
            static void Finish(Marks m, EdgeCanvas c, double a)
            {
                uint k = (uint)(256 * Unit(a) + .5);
                if (k < 256)
                {
                    const uint rb = 0x00ff00ff;
                    var data = c.Pixels;
                    for (int i = c.Width * c.Height - 1; i >= 0; i--)
                    {
                        uint v = (uint)data[i];
                        if (v != 0)
                            data[i] = (int)(((v & rb) * k >> 8 & rb) | ((v >> 8 & rb) * k & 0xff00ff00));
                    }
                }
                m.Project(c);
            }

            static double Ease(double x) { return 1 - Math.Pow(1 - Unit(x), 3); }
            static double Span(double u, double from, double to) { return Unit((u - from) / (to - from)); }

            // X right, Y up, Z towards the reader.
            struct V
            {
                internal readonly double X, Y, Z;
                internal V(double x, double y, double z) { X = x; Y = y; Z = z; }
                public static V operator +(V a, V b) { return new V(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
                public static V operator *(V a, double k) { return new V(a.X * k, a.Y * k, a.Z * k); }
                internal double Dot(V b) { return X * b.X + Y * b.Y + Z * b.Z; }
            }

            // A place on the page and the height it is seen from.
            struct Eye
            {
                internal readonly double X, Y, Size, Rise, Tilt;

                internal Eye(double x, double y, double size, double pitch)
                {
                    X = x;
                    Y = y;
                    Size = size;
                    Rise = Math.Cos(pitch);
                    Tilt = Math.Sin(pitch);
                }

                internal double Sx(V p) { return X + Size * p.X; }
                internal double Sy(V p) { return Y + Size * (p.Z * Tilt - p.Y * Rise); }
                internal double Facing(V n) { return n.Y * Tilt + n.Z * Rise; }
            }

            // ------------------------------------------------------- the present

            const double Wide = 11.5, Tall = 12.5;
            static readonly V lamp = new V(-.45, .78, .43);

            static int Ramp(int dark, int mid, int light, double t)
            {
                return t < .5 ? Mix(dark, mid, t * 2) : Mix(mid, light, t * 2 - 1);
            }

            static double Alike(int a, int b)
            {
                int r = (a >> 16) - (b >> 16), g = (a >> 8 & 255) - (b >> 8 & 255), l = (a & 255) - (b & 255);
                return 1 - Smooth((Math.Sqrt(r * r + g * g + l * l) - 70) / 45);
            }

            // One panel of wrapping paper, foil outside and cream inside. It knows
            // its slope to the lamp, the light it holds and the ribbon round it.
            static void Panel(EdgeCanvas c, ref Eye eye, V o, V across, V along, double k0, double k1, V normal, double from,
                              bool free, double light, double tie, double slip)
            {
                double s = c.Scale * eye.Size, ox = eye.Sx(o) * c.Scale - .5, oy = eye.Sy(o) * c.Scale - .5;
                double ax = across.X * s, ay = (across.Z * eye.Tilt - across.Y * eye.Rise) * s;
                double bx = along.X * s, by = (along.Z * eye.Tilt - along.Y * eye.Rise) * s;
                double det = ax * by - ay * bx;
                bool outer = eye.Facing(normal) > 0;
                double long0 = Math.Sqrt(along.Dot(along)), half = Math.Sqrt(across.Dot(across));
                if (Math.Abs(det) < .35 * s)
                {
                    // Edge on. Only the thickness of the sheet is left.
                    c.Line((ox - ax * k1 + bx + .5) / c.Scale, (oy - ay * k1 + by + .5) / c.Scale, (ox + ax * k1 + bx + .5) / c.Scale,
                           (oy + ay * k1 + by + .5) / c.Scale, .5, Dyed(Brass), .8);
                    return;
                }
                double ux = by / det, uy = -bx / det, vx = -ay / det, vy = ax / det, gv = Math.Sqrt(vx * vx + vy * vy), slope = k1 - k0;
                double g0 = Math.Sqrt((slope * vx - ux) * (slope * vx - ux) + (slope * vy - uy) * (slope * vy - uy));
                double g1 = Math.Sqrt((slope * vx + ux) * (slope * vx + ux) + (slope * vy + uy) * (slope * vy + uy));
                double x0 = Math.Min(Math.Min(ox - ax * k0, ox + ax * k0), Math.Min(ox + bx - ax * k1, ox + bx + ax * k1));
                double x1 = Math.Max(Math.Max(ox - ax * k0, ox + ax * k0), Math.Max(ox + bx - ax * k1, ox + bx + ax * k1));
                double y0 = Math.Min(Math.Min(oy - ay * k0, oy + ay * k0), Math.Min(oy + by - ay * k1, oy + by + ay * k1));
                double y1 = Math.Max(Math.Max(oy - ay * k0, oy + ay * k0), Math.Max(oy + by - ay * k1, oy + by + ay * k1));
                int left = Math.Max(0, (int)(x0 - 1)), right = Math.Min(c.Width - 1, (int)(x1 + 2));
                int top = Math.Max(0, (int)(y0 - 1)), bottom = Math.Min(c.Height - 1, (int)(y1 + 2));
                // Paper never lies quite flat. A slight bow slides light across it.
                var face = outer ? normal : normal * -1;
                double key = .26 + .66 * Math.Max(0, face.Dot(lamp)), bend = across.Dot(lamp) / half * (outer ? .20 : -.16);
                double fall = outer ? along.Dot(lamp) / long0 * .10 + (free ? 0 : .10) : .06;
                double length = tie * (Tall + Wide), start = slip * (Tall + Wide), band = 1.9, gleam = .30 + .9 * face.X;
                int foil0 = Dyed(0x43040F), foil1 = Dyed(0xB9142C), foil2 = Dyed(0xF25052), gild0 = Dyed(0x8A5A18), gild1 = Dyed(0xE6AE48), gild2 = Dyed(0xFFF3C4);
                int satin0 = Dyed(0x7A4A12), satin1 = Dyed(0xDFA33C), satin2 = Dyed(0xFFF1C0), selvage = Dyed(0xFFF6D8), under = Dyed(0x3A0410);
                // A gold choice would put gold ribbon on gold paper. Then the paper is a deep one.
                double alike = Alike(foil1, satin1);
                if (alike > 0)
                {
                    foil0 = Mix(foil0, 0x1E1208, alike);
                    foil1 = Mix(foil1, 0x5E3A1A, alike);
                    foil2 = Mix(foil2, 0xA8743C, alike);
                }
                // Candy cane ties it with red and white. The border keeps red off red paper.
                bool cane = Worn.Striped;
                if (cane)
                {
                    satin0 = Dyed(0x7A0F20);
                    satin1 = Dyed(0xC31A30);
                    satin2 = Dyed(0xFF9E92);
                    selvage = 0xFFFFFF;
                }
                int ember = Dyed(0xFF8A3A), warm = Dyed(0xFFB64E), pale = Dyed(0xFFF6DC), crease = Dyed(0xFF9C8C), white = Dyed(0xFFFEFA);
                for (int j = top; j <= bottom; j++)
                {
                    int p = j * c.Width + left;
                    for (int i = left; i <= right; i++, p++)
                    {
                        double dx = i - ox, dy = j - oy, a = dx * ux + dy * uy, b = dx * vx + dy * vy;
                        if (b < -.6 * gv || b > 1 + .6 * gv)
                            continue;
                        double reach = k0 + slope * b, cover = Math.Min((reach - a) / g0, (reach + a) / g1) + (outer ? .95 : .5);
                        if (free)
                            cover = Math.Min(cover, (1 - b) / gv + .5);
                        else if (from == 0)
                            cover = Math.Min(cover, b / gv + .8);
                        if (cover <= 0)
                            continue;
                        double lie = key + bend * a + fall * (b - .5), q = from + b * long0, w = a * half;
                        double rx = o.X + across.X * a + along.X * b, ry = o.Y + across.Y * a + along.Y * b - 4, rz = o.Z + across.Z * a + along.Z * b;
                        double near = light / (1 + (rx * rx + ry * ry + rz * rz) * .0042);
                        double border = Math.Min(reach - Math.Abs(a), free ? (1 - b) * 1.2 : 1) * half;
                        int rgb;
                        if (outer)
                        {
                            // Foil paper: a sheen crosses it as the box turns, and its foot is in shade.
                            double sweep = Lobe(a * .55 + b * .7 - gleam, .20);
                            rgb = Ramp(foil0, foil1, foil2, lie - (from == 0 ? .20 * (1 - b) * (1 - b) : 0) + .20 * sweep);
                            // Gold stars, printed on the turn.
                            double row = Math.Floor(q / 4.2 + .5), v = q - row * 4.2, h = w + ((int)row & 1) * 2.4 + 24;
                            h -= Math.Floor(h / 4.8 + .5) * 4.8;
                            double star = ((int)row & 1) == 0 ? Unit((1.15 - Math.Abs(h * v) * 5.5 - (h * h + v * v) * .62) * 1.7) : Unit((.62 - Math.Sqrt(h * h + v * v)) * 2.6);
                            rgb = Mix(rgb, Ramp(gild0, gild1, gild2, lie + .12), star * .85);
                            // The light inside shows through the sheet.
                            rgb = Mix(rgb, ember, .70 * Math.Min(1, near));
                        }
                        else
                        {
                            rgb = Ramp(0x7E93B4, 0xD5DCE8, white, lie * 1.12);
                            rgb = Mix(rgb, warm, Unit(near * 1.25));
                            rgb = Mix(rgb, pale, Unit(near * 1.9 - .55));
                        }
                        // Only the cut edge is gilded. A crease just catches the light.
                        if (border < .55 && free)
                            rgb = Mix(rgb, Ramp(gild0, gild1, gild2, lie + .1), .85);
                        else if (outer && border < .5)
                            rgb = Mix(rgb, crease, .10 + .45 * lie * lie);
                        double side = Math.Abs(w);
                        if (outer && side < band + 1.2 && q < length && q >= start)
                        {
                            if (side > band)
                                rgb = Mix(rgb, under, .5 * (1 - (side - band) / 1.2));
                            else
                            {
                                double sheen = Lobe(w / band + .35 - .5 * bend * 4, .42);
                                rgb = Ramp(satin0, satin1, satin2, Unit(lie * .72 + .42 * sheen));
                                if (cane)
                                    rgb = Mix(rgb, Ramp(0x8E9AAC, 0xE4EAF2, 0xFFFFFF, Unit(lie * .72 + .42 * sheen)), Dye.Band((q + w * .9) / 5.4));
                                rgb = Mix(rgb, selvage, side > band * .74 ? cane ? .55 : .28 : 0);
                            }
                        }
                        c.Blend(p, rgb, (int)(255 * Math.Min(1, cover)));
                    }
                }
            }

            static double Side(double fold, int i) { return Math.PI / 2 * (.07 + .93 * Smooth((fold - .09 * i) / .50)); }
            static double Tip(double fold, int i) { return Math.PI / 2 * Smooth((fold - .40 - .075 * i) / .36); }

            // Four flaps hinged on a square. Fold runs from an open sheet to a
            // closed box, tie draws the ribbon up its sides, bow ties the knot.
            static void Present(EdgeCanvas c, double x, double y, double size, double yaw, double fold, double tie, double slip, double bow, double light, double reach = 1)
            {
                var eye = new Eye(x, y, size, .56);
                double open = 1 - Smooth((fold - .3) / .6);
                // It stands on the page.
                for (int k = 0; k < 3; k++)
                    Shade(c, x + size * 1.5, y + size * 1.6, size * (Wide * 1.45 + 3 * k + 6 * open), size * (Wide * .80 + 2 * k + 2 * open), .10);
                for (int step = 0; step < 6; step++)
                {
                    // The floor, the far sides, the light, the far tips, then the near.
                    if (step == 0)
                    {
                        double co = Math.Cos(yaw), si = Math.Sin(yaw);
                        if (fold < .98)
                            Panel(c, ref eye, new V(-co * Wide, 0, -si * Wide), new V(-si * Wide, 0, co * Wide), new V(co * Wide * 2, 0, si * Wide * 2),
                                  1, 1, new V(0, -1, 0), 0, false, light, 0, 0);
                        continue;
                    }
                    if (step == 2)
                    {
                        if (light > .01)
                            Lantern(c, x, y - size * 5, size, light, open, reach);
                        continue;
                    }
                    bool far = step < 4, tips = step == 3 || step == 5;
                    for (int i = 0; i < 4; i++)
                    {
                        // Opposite flaps follow each other, as hands do it.
                        double turn = yaw + (i * 2 % 4 + i / 2) * Math.PI / 2, dx = Math.Cos(turn), dz = Math.Sin(turn);
                        if (dz < 0 != far)
                            continue;
                        double lift = Side(fold, i), over = lift + Tip(fold, i);
                        var hinge = new V(dx * Wide, 0, dz * Wide);
                        var across = new V(-dz * Wide, 0, dx * Wide);
                        var rise = new V(dx * Math.Cos(lift) * Tall, Math.Sin(lift) * Tall, dz * Math.Cos(lift) * Tall);
                        if (!tips)
                            Panel(c, ref eye, hinge, across, rise, 1, 1, new V(dx * Math.Sin(lift), -Math.Cos(lift), dz * Math.Sin(lift)), 0, false, light, tie, slip);
                        else
                            Panel(c, ref eye, hinge + rise, across, new V(dx * Math.Cos(over) * Wide, Math.Sin(over) * Wide, dz * Math.Cos(over) * Wide), 1, 0,
                                  new V(dx * Math.Sin(over), -Math.Cos(over), dz * Math.Sin(over)), Tall, true, light, tie, slip);
                    }
                }
                if (bow > .01)
                {
                    var top = new V(0, Tall, 0);
                    double px = eye.Sx(top), py = eye.Sy(top) - size * 2.2, r = size * 12.5;
                    Shade(c, px + size, py + size * 3, r * .7 * bow, r * .3 * bow, .30);
                    Stamp(c, Worn.Striped ? Bows.Red : Bows.Gold, px, py, r * (.30 + .70 * bow), r * (.12 + .84 * bow), .05 * Math.Sin(yaw * 5), Smooth(bow * 4));
                }
            }

            // What is being wrapped: a light, with shafts that climb out of the box
            // for as long as there is a gap to climb through.
            static void Lantern(EdgeCanvas c, double x, double y, double size, double light, double open, double reach)
            {
                Halo(c, x, y, size * (13 + 12 * open) * reach, Dyed(Amber), light * .55);
                Shafts(c, x, y, size * (18 + 24 * open) * reach, .50 + .55 * open, light * open);
                Halo(c, x, y, size * 10, Dyed(Candle), light);
                Glint(c, x, y, size * 9, .35, Dyed(Candle), light);
                c.Dot(x, y, size * 3.4, 0xFFFFFF, light);
            }

            // Uneven beams that fan upwards and thin out. One pass over the pixels,
            // because beams built from strokes show their joints.
            static void Shafts(EdgeCanvas c, double x, double y, double reach, double spread, double alpha)
            {
                if (alpha < .01)
                    return;
                double s = c.Scale, cx = x * s - .5, cy = y * s - .5, r = reach * s, inv = 1 / r;
                int top = Math.Max(0, (int)(cy - r)), bottom = Math.Min(c.Height - 1, (int)cy);
                int left = Math.Max(0, (int)(cx - r)), right = Math.Min(c.Width - 1, (int)(cx + r));
                int root = Dyed(Amber), heart = Dyed(Candle);
                for (int j = top; j <= bottom; j++)
                    for (int i = left; i <= right; i++)
                    {
                        double dx = i - cx, dy = cy - j, d = (dx * dx + dy * dy) * inv * inv;
                        if (d >= 1)
                            continue;
                        double turn = Math.Atan2(dx, dy), edge = spread - Math.Abs(turn);
                        if (edge <= 0)
                            continue;
                        double beam = Noise(turn * 5.2 + 40, 77) * .7 + Noise(turn * 13 + 90, 78) * .5, fade = (1 - Math.Sqrt(d));
                        beam = Smooth((beam - .34) * 1.9) * Smooth(edge * 3) * fade * Math.Min(1, d * 30);
                        c.Blend(j * c.Width + i, Mix(root, heart, fade * 1.4), (int)(255 * .62 * alpha * beam));
                    }
            }

            // Two loose ends of ribbon. They are drawn into the knot as it is tied
            // and thrown clear when it is pulled.
            static void Ends(EdgeCanvas c, double x, double y, double size, double from, double to, double spin)
            {
                if (to - from < .03)
                    return;
                for (int side = -1; side <= 1; side += 2)
                {
                    var satin = Worn.Striped ? Satin.Red(c, 1) : Satin.Gold(c, 1);
                    for (int k = 0; k <= 30; k++)
                    {
                        double f = k / 30.0;
                        if (f < from - .04 || f > to + .04)
                            continue;
                        double w = f * 5.6 + spin + side * .7, coil = (1.2 + 3.4 * f) * size, reach = f * 33 * size;
                        double px = x + side * (reach + coil * Math.Sin(w)), py = y - size * (17 * Math.Sin(f * 2.5) - 8 * f * f) + coil * .8 * Math.Cos(w);
                        double thin = Smooth((f - from) * 9 + .12) * Smooth((to - f) * 9 + .12);
                        satin.To(px, py, size * 3.6 * (.35 + .65 * thin), w * side - .9, Unit(thin * 5));
                    }
                }
            }

            // Shadows are blue, as they are on snow.
            static void Shade(EdgeCanvas c, double x, double y, double rx, double ry, double alpha)
            {
                Pool(c, x, y, rx, ry, 0x2C4468, alpha);
            }

            // A soft ellipse, for shade or for light that lies on something flat.
            static void Pool(EdgeCanvas c, double x, double y, double rx, double ry, int rgb, double alpha)
            {
                if (alpha < .008)
                    return;
                double s = c.Scale, cx = x * s - .5, cy = y * s - .5, kx = 1 / Math.Max(1, rx * s), ky = 1 / Math.Max(1, ry * s);
                int top = Math.Max(0, (int)(cy - 1 / ky)), bottom = Math.Min(c.Height - 1, (int)(cy + 1 / ky));
                int left = Math.Max(0, (int)(cx - 1 / kx)), right = Math.Min(c.Width - 1, (int)(cx + 1 / kx));
                for (int j = top; j <= bottom; j++)
                    for (int i = left; i <= right; i++)
                    {
                        double u = (i - cx) * kx, v = (j - cy) * ky, d = 1 - u * u - v * v;
                        if (d > 0)
                            c.Blend(j * c.Width + i, rgb, (int)(255 * alpha * d * d));
                    }
            }

            // Where the present waits: at the tail of the pointer, like luggage.
            const double RestX = 15, RestY = 20, RestSize = .52, RestYaw = .62;

            // A grain of gold, solid to its edge. A pale heart would turn it into a
            // little ring on white paper.
            static void Spark(EdgeCanvas c, double x, double y, double r, double alpha)
            {
                c.Dot(x, y, r * 2.6, Dyed(Amber), .30 * alpha);
                c.Dot(x, y, r * 1.45, Dyed(0xE09A2C), alpha);
                c.Dot(x - r * .25, y - r * .3, r * .62, Dyed(0xFFE9A8), alpha);
            }

            // Gold grains leave the page and are wrapped with the light. Played the
            // other way they are what comes out.
            static void Grains(EdgeCanvas c, double x, double y, double size, double u, double alpha, bool home)
            {
                for (int k = 0; k < 16; k++)
                {
                    double late = .32 * Seed(k * 9 + 2), p = Unit((u - late) / .62);
                    if (p <= 0 || p >= 1)
                        continue;
                    double f = home ? 1 - p : p, open = home ? f * f : 1 - Math.Pow(1 - f, 2.4), turn = (k + .8 * Seed(k * 5 + 1)) * Tau / 16;
                    double reach = (26 + 24 * Seed(k * 3 + 7)) * size, bend = turn + (home ? .9 : .5) * f;
                    double px = x + Math.Cos(bend) * reach * open, py = y + Math.Sin(bend) * reach * .62 * open - size * 20 * f * (home ? 1 - f : 1.25 - f);
                    double b = alpha * Smooth(p * 6) * Smooth((1 - p) * 4), r = .62 + .5 * Seed(k + 40);
                    Spark(c, px, py, r, b);
                    if (k % 5 == 1)
                        Glint(c, px, py, 3.6, .3 + k, Dyed(Candle), b * Lobe(p - .5, .22));
                }
            }

            internal static void Copy(Marks m, double u, double a, float scale)
            {
                var c = Sheet(72, 72, scale);
                double fold = Span(u, -.06, .42), tie = Smooth(Span(u, .34, .47)), bow = Ease(Span(u, .45, .58)), away = Smooth(Span(u, .57, .76));
                double x = 72 + RestX * away, y = 79 + (RestY - 7) * away, size = 1.2 + (RestSize - 1.2) * away;
                double light = Smooth(Span(u, -.06, .08)) * (1 - Smooth(Span(u, .30, .54)));
                Present(c, x, y, size, RestYaw - 1.25 * (1 - Ease(Span(u, 0, .62))), fold, tie, 0, bow, light);
                if (u < .4)
                    Grains(c, 72, 73, 1.2, u / .34, 1, true);
                Ends(c, x, y - size * 16, size, 0, Ease(Span(u, .33, .43)) * (1 - Smooth(Span(u, .43, .58))), u * 9);
                // The held present takes over from here, in the same place.
                Finish(m, c, a * (1 - Smooth(Span(u, .70, .92))));
            }

            internal static void Hold(Marks m, double u, double a, float scale)
            {
                var c = Sheet(32, 32, scale);
                double t = u * 2.02;
                Present(c, 32 + RestX, 32 + RestY + .5 * Math.Sin(t * 2.6), RestSize, RestYaw + .10 * Math.Sin(t * 1.9), 1, 1, 0, 1, 0);
                Finish(m, c, a);
            }

            internal static void Paste(Marks m, double u, double a, float scale)
            {
                var c = Sheet(72, 72, scale);
                // The bow pulls, the lid springs, and the box stands open with its light in
                // it until the last quarter. The glow never leaves the mouth of the box.
                double fold = 1 - .56 * Ease(Span(u, .10, .34)) - .10 * Smooth(Span(u, .34, .9)), slip = Smooth(Span(u, .05, .17)) * 1.02, bow = 1 - Smooth(Span(u, .02, .11));
                // Then it grows small and slips to the pointer's tail, and gives the text back.
                double home = Smooth(Span(u, .42, .84)), size = (.95 + .25 * Ease(Span(u, 0, .30))) * (1 - .46 * home), light = Smooth(Span(u, .08, .24)) * (1 - .5 * home);
                double x = 72 + 9 * home, y = 79 + 9 * home;
                Present(c, x, y, size, RestYaw + .55 * Ease(Span(u, .05, .6)), fold, 1, slip, bow, light * (1 + .5 * Lobe(u - .28, .08)), .62);
                Grains(c, 72, 72, 1.05, Span(u, .13, .80), 1, false);
                // The ribbon is thrown clear and comes down on both sides.
                Ends(c, x, y - 1.15 * 16 + 15 * Math.Pow(Span(u, .14, .9), 1.6), 1.15 - .35 * home, .62 * Smooth(Span(u, .24, .84)), Ease(Span(u, .02, .20)), u * 7);
                // Solid until the last quarter. The shared fade would start sooner.
                a *= (1 - Smooth(Span(u, .72, .97))) / Math.Max(.02, 1 - Smooth(Span(u, .58, 1)));
                Finish(m, c, a);
            }

            // -------------------------------------------------- snow going home

            // A heap of loose snow comes apart grain by grain, winds back up the way it
            // came and is one crystal again. No clouds: every grain has its own edge.
            internal static void Undo(Marks m, double u, double a, float scale)
            {
                var c = Sheet(72, 72, scale);
                const double x = 72, ground = 113, home = 52;
                double made = Span(u, .31, .60);
                Shade(c, x + 1, ground + 1, 31, 5, .16 * (1 - Smooth(Span(u, .02, .34))));
                // A crystal unwinds into place from the light behind it.
                if (made > 0)
                {
                    double e = Ease(made), size = 19 * (.25 + .75 * e), turn = 1.9 * (1 - e);
                    Halo(c, x, home, 14 + 14 * e, 0x6FB0F0, .26 * e);
                    for (int k = 0; k < 6; k++)
                        c.Line(x, home, x + Math.Cos(turn + k * Tau / 6) * size, home + Math.Sin(turn + k * Tau / 6) * size, 3.2, 0x4A90D6, .42 * Smooth(made * 1.6));
                    Stamp(c, Ice.Crystal[11], x, home, size, turn, Smooth(made * 1.6));
                    Glint(c, x, home, 15, .4, 0xDDF0FF, Lobe(u - .56, .07));
                    // Home again, it holds a spark of lamplight as every letter does.
                    double spark = Smooth((made - .55) / .4);
                    c.Dot(x, home, 3.4, Dyed(Amber), .70 * spark);
                    c.Dot(x, home, 1.7, Dyed(Glow), spark);
                }
                for (int pass = 0; pass < 2; pass++)
                    for (int k = 0; k < 145; k++)
                    {
                        int id = k * 11 + 300;
                        // Its place in the heap. The top of the heap goes first.
                        double g = (Seed(id + 9) + Seed(id + 10) + Seed(id + 3) - 1.5) / 1.5, high = Math.Sqrt(Seed(id)), dome = 1 - g * g;
                        double rx = x + 37 * g, ry = ground - .5 - 13 * dome * dome * (1 - high) + 1.6 * (Seed(id + 6) - .5);
                        double late = .02 + .25 * high * (.7 + .3 * Seed(id + 1)), p = Span(u, late, late + .31 + .12 * Seed(id + 1));
                        if (p >= 1)
                            continue;
                        double px, py, z, away = Smooth(p * 3.4);
                        Climb(k, id, p, x, ground, home, out px, out py, out z);
                        z *= away;
                        if (z < 0 != (pass == 0))
                            continue;
                        px = rx + (px - rx) * away;
                        py = ry + (py - ry) * away;
                        double near = .5 + .5 * z, b = Smooth((1 - p) * 6) * (1 - .45 * away * (1 - near));
                        // Deep in the heap a grain is in shade. In the air it is lit all round.
                        double r = (.86 + 1.32 * Seed(id + 2) * Seed(id + 7)) * (.82 + .36 * near), lit = high * (1 - away) + .75 * away;
                        if (k % 13 == 4)
                            Splinter(c, px, py, 2.6 + 1.5 * Seed(id + 7), id, Seed(id + 4) * 6 + 5 * p, b);
                        else
                        {
                            // A big one is a lump of two.
                            if (r > 1.2)
                                Grain(c, px + r * (Seed(id + 17) - .5) * 1.3, py - r * .5, r * .62, id + 40, lit, b);
                            Grain(c, px, py, r > 1.2 ? r * .78 : r, id, lit, b);
                        }
                        // A pinch of gold goes up with the snow.
                        if (k % 13 == 5)
                        {
                            c.Dot(px, py, 1.7, Dyed(Amber), .75 * b);
                            c.Dot(px, py, .8, Dyed(Glow), b);
                        }
                    }
                Finish(m, c, a);
            }

            // One grain of snow: two crumbs frozen together, never round and never twice
            // the same way up. The blue on the shaded side draws it on a white page.
            static void Grain(EdgeCanvas c, double x, double y, double r, int seed, double lit, double alpha)
            {
                double q = Seed(seed + 13) * Tau, dx = Math.Cos(q) * r, dy = Math.Sin(q) * r, wide = r * (.80 + .5 * Seed(seed + 14));
                c.Line(x - dx * .5 + r * .16, y - dy * .5 + r * .42, x + dx * .6 + r * .16, y + dy * .6 + r * .42, wide * 1.2 + .5, Mix(0x3474BE, 0x5E9EDC, lit), .92 * alpha);
                c.Line(x - dx * .5, y - dy * .5, x + dx * .6, y + dy * .6, wide, Mix(0xB4D2F1, 0xFFFFFF, lit * 1.4), alpha);
            }

            // A piece of a broken crystal: two or three arms that still hold together.
            static void Splinter(EdgeCanvas c, double x, double y, double size, int seed, double turn, double alpha)
            {
                int arms = 2 + (int)(2 * Seed(seed + 15));
                for (int pass = 0; pass < 2; pass++)
                    for (int k = 0; k < arms; k++)
                    {
                        double a = turn + k * Tau / 6, long1 = size * (.7 + .5 * Seed(seed + 16 + k)), dx = Math.Cos(a) * long1, dy = Math.Sin(a) * long1, w = pass == 0 ? 1.15 : .55;
                        int rgb = pass == 0 ? 0x3F86D0 : 0xFFFFFF;
                        c.Line(x, y, x + dx, y + dy, w, rgb, alpha);
                        for (int s = -1; s <= 1; s += 2)
                            c.Line(x + dx * .55, y + dy * .55, x + dx * .55 + Math.Cos(a + s * Tau / 6) * size * .34, y + dy * .55 + Math.Sin(a + s * Tau / 6) * size * .34, w * .8, rgb, .9 * alpha);
                    }
            }

            // A flake too small for baked artwork, which would melt into a blot. Blue
            // strokes for paper, white hearts for the dark. Tip leans it back.
            static void Flake(EdgeCanvas c, double x, double y, double size, int seed, double turn, double tip, double alpha)
            {
                double px = 1 / c.Scale, real = size * c.Scale, at = .54 + .12 * Seed(seed + 3), twig = .26 + .12 * Seed(seed + 5);
                for (int pass = 0; pass < 2; pass++)
                {
                    // Small flakes keep their hearts near the middle, or the arms fill in.
                    double w = pass == 0 ? Math.Max(1.12 * px, size * .125) : Math.Max(.56 * px, size * .050);
                    double far = pass == 0 ? 1 : real < 6 ? .46 : .74, b = pass == 0 ? .92 * alpha : real < 6 ? .74 * alpha : alpha;
                    int rgb = pass == 0 ? 0x3F86D0 : real < 6 ? 0xE6F3FF : 0xFFFFFF;
                    // The light falls from the upper left, so the blue stays on the other side.
                    if (pass == 1 && real >= 6)
                    {
                        x -= .28 * px;
                        y -= .34 * px;
                    }
                    for (int k = 0; k < 6; k++)
                    {
                        double a = turn + k * Tau / 6, dx = Math.Cos(a) * size, dy = Math.Sin(a) * size;
                        c.Line(x, y, x + dx * far, y + dy * tip * far, w, rgb, b);
                        if (real < 4.6 || pass == 1 && real < 11)
                            continue;
                        for (int n = 0; n < (real > 11 ? 2 : 1); n++)
                            for (int s = -1; s <= 1; s += 2)
                            {
                                double t = a + s * Tau / 6, p = n == 0 ? at : at - .27, l = size * twig * (n == 0 ? 1 : .55) * (pass == 0 ? 1 : .7);
                                c.Line(x + dx * p, y + dy * tip * p, x + dx * p + Math.Cos(t) * l, y + (dy * p + Math.Sin(t) * l) * tip, w * .78, rgb, b * .88);
                            }
                    }
                }
            }

            static void Climb(int k, int id, double p, double x, double ground, double home, out double px, out double py, out double z)
            {
                // Two strands, half a turn apart, that narrow as they rise.
                double up = p * p * (1.6 - .6 * p), turn = (Seed(id + 8) > .5 ? Math.PI : 0) + 9.5 * p + .9 * Seed(id + 4), wide = (29 + 17 * (Seed(id + 5) - .5)) * Math.Pow(1 - up, .8) * (.35 + .65 * Smooth(p * 4));
                z = Math.Sin(turn);
                px = x + Math.Cos(turn) * wide;
                py = ground - 3 + (home - ground + 3) * up + z * wide * .26 + (Seed(id + 6) - .5) * 11 * Smooth(p * 4) * (1 - up);
            }

            // -------------------------------------------------------- the tree

            // A fir grown once, needle by needle, and posed afresh every frame. Each
            // bough keeps its own bearing on the trunk, so it can swing round it.
            static class Wood
            {
                internal struct Needle
                {
                    // Out from the trunk, up, and to one side of its bough.
                    internal float R0, Y0, T0, R1, Y1, T1, Width, Tone;
                }

                internal sealed class Bough
                {
                    internal double Turn, Height, Reach, Depth;
                    internal Needle[] Needles;
                    // Snow and lamps ride on the bough: out, up, side and size.
                    internal float[] Ledge, Lamp;
                }

                internal const double Crown = 55, Skirt = 21;
                static readonly Piece<Bough[]> fir = new Piece<Bough[]>(Grow);
                internal static Bough[] Fir { get { return fir.Ask() ?? new Bough[0]; } }

                static Bough[] Grow()
                {
                    var list = new List<Bough>();
                    const int count = 64;
                    for (int i = 0; i < count; i++)
                    {
                        // The golden angle never lines two boughs up.
                        double f = (i + .5) / count, h = 5 + (Crown - 7) * Math.Pow(f, .92), turn = i * 2.39996 + .4 * Seed(i * 7 + 1);
                        double reach = Skirt * Math.Pow(1 - f, .86) * (.80 + .34 * Seed(i * 5 + 2)) + 1.1, droop = reach * (.34 - .20 * f);
                        var needles = new List<Needle>();
                        int steps = Math.Max(3, (int)(reach * 1.15));
                        for (int k = 0; k <= steps; k++)
                        {
                            double p = k / (double)steps, r = reach * p, y = h - droop * (1.75 * p - .85 * p * p), body = Math.Sin(Math.PI * Math.Min(1, .16 + .80 * p));
                            for (int side = -1; side <= 1; side++)
                            {
                                int id = i * 131 + k * 7 + side;
                                double n = Seed(id), size = (side == 0 ? 2.4 : 2.0 + 2.7 * body) * (.70 + .6 * n) * (.45 + .55 * Math.Min(1, 2.2 * (1 - f)));
                                double spread = side * (1.10 - .55 * p) + (n - .5) * .5, hang = side == 0 ? .25 : -.26 - .34 * Seed(id + 900);
                                // The top of a spray is pale, its root is nearly black.
                                needles.Add(new Needle {
                                    R0 = (float)r, Y0 = (float)y, T0 = 0, R1 = (float)(r + Math.Cos(spread) * size), Y1 = (float)(y + hang * size), T1 = (float)(Math.Sin(spread) * size),
                                    Width = (float)(.98 - .30 * p), Tone = (float)Unit(.06 + .52 * p + .50 * (n - .3) + .10 * f)
                                });
                            }
                        }
                        // Snow lies where a bough is broad. It never lies on every one.
                        var ledge = new List<float>();
                        for (int k = 0; k < 2; k++)
                            if (Seed(i * 17 + k * 5) > .34)
                            {
                                double p = .46 + .40 * k + .14 * (Seed(i * 9 + k) - .5), size = (.30 + .085 * reach) * (.6 + .8 * Seed(i * 23 + k));
                                ledge.Add((float)(reach * p));
                                ledge.Add((float)(h - droop * (1.75 * p - .85 * p * p) + .5));
                                ledge.Add((float)((Seed(i * 11 + k) - .5) * 2.2));
                                ledge.Add((float)size);
                            }
                        var lamps = i % 3 == 1 ? new[] { (float)(reach * .93), (float)(h - droop * .9 - .9), 0f, .8f + .3f * (float)Seed(i + 70) } : new float[0];
                        list.Add(new Bough { Turn = turn, Height = f, Reach = reach, Depth = Math.Sin(turn) * reach, Needles = needles.ToArray(), Ledge = ledge.ToArray(), Lamp = lamps });
                    }
                    // Far boughs first, and among the near ones the low before the high.
                    list.Sort((a, b) => (a.Depth + a.Height * 14).CompareTo(b.Depth + b.Height * 14));
                    return list.ToArray();
                }
            }

            // Fir in shade and by lamplight, worked out once a frame for thousands of needles.
            struct Leaf
            {
                readonly int d0, d1, d2, l0, l1, l2;

                internal Leaf(int fir)
                {
                    d0 = Dyed(0x07251D);
                    d1 = Dyed(fir);
                    d2 = Dyed(0x93D09A);
                    l0 = Dyed(0x6A4A14);
                    l1 = Dyed(0xE0A23C);
                    l2 = Dyed(0xFFF0BC);
                }

                internal int Of(double tone, double lit)
                {
                    int rgb = Ramp(d0, d1, d2, tone);
                    return lit <= 0 ? rgb : Mix(rgb, Ramp(l0, l1, l2, tone + .22), lit);
                }
            }

            internal static void Save(Marks m, double u, double a, float scale)
            {
                var c = Sheet(72, 72, scale);
                const double x = 72, foot = 104;
                double land = .43, wave = Span(u, land, land + .15), glow = Smooth(Span(u, land, land + .05));
                double settle = u < land ? 0 : 1.3 * Math.Exp(-(u - land) * 26) * Math.Sin((u - land) * 40);
                var eye = new Eye(x, foot, 1, .24);
                Shade(c, x + 2, foot + 1.5, 25, 7, .22 * Smooth(Span(u, 0, .2)));
                Drift(c, x, foot, Ease(Span(u, .02, .26)), Smooth(wave * 2 - 1));
                c.Line(x, foot, x, foot - 9, 3.4, Dyed(0x3B2516), Smooth(Span(u, 0, .1)));
                c.Line(x - .7, foot, x - .7, foot - 9, 1, Dyed(0x7A5230), Smooth(Span(u, 0, .1)));
                var leaf = new Leaf(0x1F7049);
                foreach (var b in Wood.Fir)
                {
                    // From the ground up, each bough swings in round the trunk and stops.
                    double t = Span(u, .015 + .17 * b.Height, .20 + .17 * b.Height);
                    if (t <= 0)
                        continue;
                    double e = Ease(t), rest = 1 - e, turn = b.Turn - 2.6 * rest, co = Math.Cos(turn), si = Math.Sin(turn), wide = 1 + .75 * rest, low = -11 * rest - settle * b.Height * b.Height;
                    double from = 1 - Smooth((wave * 1.35 - (1 - b.Height)) / .34), lit = (1 - from) * glow;
                    double near = .5 + .5 * si;
                    foreach (var n in b.Needles)
                    {
                        double r0 = n.R0 * wide, r1 = n.R1 * wide;
                        double x0 = x + co * r0 - si * n.T0, z0 = si * r0 + co * n.T0, x1 = x + co * r1 - si * n.T1, z1 = si * r1 + co * n.T1;
                        double tone = n.Tone * (.42 + .62 * near) + .10 * -co * (.4 + near);
                        c.Line(x0, foot + z0 * eye.Tilt - (n.Y0 + low) * eye.Rise, x1, foot + z1 * eye.Tilt - (n.Y1 + low) * eye.Rise, n.Width,
                               leaf.Of(tone, lit * (.10 + .55 * b.Height * b.Height) * near), e * e);
                    }
                    double white = Smooth((t - .75) * 4) * (.35 + .65 * near);
                    for (int k = 0; k < b.Ledge.Length && white > .02; k += 4)
                    {
                        double r = b.Ledge[k], px = x + co * r - si * b.Ledge[k + 2], pz = si * r + co * b.Ledge[k + 2], py = foot + pz * eye.Tilt - (b.Ledge[k + 1] + low) * eye.Rise, w = b.Ledge[k + 3];
                        Mound(c, px, py, w, co * .30, lit, white);
                    }
                    for (int k = 0; k < b.Lamp.Length && near > .3; k += 4)
                    {
                        double r = b.Lamp[k], px = x + co * r, py = foot + si * r * eye.Tilt - (b.Lamp[k + 1] + low) * eye.Rise, w = b.Lamp[k + 3];
                        c.Dot(px, py, w, Dyed(0xB0651A), .8 * e);
                        Halo(c, px, py, 5.2, Dyed(Amber), .8 * lit);
                        c.Dot(px, py, w * 1.15, Dyed(0xFFF6DA), lit);
                    }
                }
                if (Worn.Striped)
                {
                    // Candy cord, wound from the skirt to the crown. Only the near half shows.
                    double px = 0, py = 0, was = -1;
                    for (int k = 0; k <= 150; k++)
                    {
                        double f = k / 150.0, turn = f * 3.6 * Tau + .5, up = 8 + (Wood.Crown - 13) * f, r = Wood.Skirt * Math.Pow(1 - f, .86) * .90 + .8, z = Math.Sin(turn);
                        double e = Ease(Span(u, .10 + .17 * f, .26 + .17 * f)), qx = x + Math.Cos(turn) * r * e, qy = foot + z * r * eye.Tilt - (up - 2.6 * z - settle * f * f) * eye.Rise;
                        if (was > 0 && z > -.05)
                            Cane(c, px, py, qx, qy, 2.1 - .7 * f, k * .30, Smooth((z + .05) * 4) * e);
                        px = qx;
                        py = qy;
                        was = z + .1;
                    }
                }
                Star(c, x, foot - Wood.Crown * eye.Rise - 4.5 + settle, u, land, glow);
                Finish(m, c, a);
            }

            // A short piece of red and white cord, lit from above. At counts its stripes.
            static void Cane(EdgeCanvas c, double x0, double y0, double x1, double y1, double width, double at, double alpha)
            {
                double stripe = Dye.Band(at);
                c.Line(x0, y0 + .5, x1, y1 + .5, width + .7, Mix(0x7C8496, Dyed(0x5A0A18), stripe), .85 * alpha);
                c.Line(x0, y0, x1, y1, width, Mix(0xFFFAF4, Dyed(0xD21F38), stripe), alpha);
            }

            // A pillow of snow: round above, blue beneath, longer than it is high.
            static void Mound(EdgeCanvas c, double x, double y, double w, double lean, double lit, double alpha)
            {
                int warm = Dyed(0xFFE0A4);
                for (int pass = 0; pass < 2; pass++)
                    for (int k = -2; k <= 2; k++)
                    {
                        double r = w * (1.02 - .20 * k * k * .8) * (pass == 0 ? 1.05 : .82), px = x + k * w * .58, py = y + k * w * lean + .10 * k * k * w;
                        if (pass == 0)
                            c.Dot(px, py + w * .42, r, 0x6E9AC6, (.95 - .45 * lit) * alpha);
                        else
                            c.Dot(px - .1, py - w * .08, r, Mix(0xFFFFFF, warm, lit * .8), alpha);
                    }
            }

            // A ray that comes to a point.
            static void Spike(EdgeCanvas c, double x, double y, double dx, double dy, double length, double width, int rgb, double alpha)
            {
                if (alpha < .01 || length < .5)
                    return;
                double s = c.Scale, ox = x * s - .5, oy = y * s - .5, n = length * s, w = width * s, ex = ox + dx * n, ey = oy + dy * n;
                int left = Math.Max(0, (int)(Math.Min(ox, ex) - w - 1)), right = Math.Min(c.Width - 1, (int)(Math.Max(ox, ex) + w + 1));
                int top = Math.Max(0, (int)(Math.Min(oy, ey) - w - 1)), bottom = Math.Min(c.Height - 1, (int)(Math.Max(oy, ey) + w + 1));
                for (int j = top; j <= bottom; j++)
                    for (int i = left; i <= right; i++)
                    {
                        double t = ((i - ox) * dx + (j - oy) * dy) / n;
                        if (t < 0 || t >= 1)
                            continue;
                        double v = (j - oy) * dx - (i - ox) * dy, thin = (1 - t) * (1 - t), half = Math.Max(.62, w * thin), d = v / half;
                        if (d < 1 && d > -1)
                            c.Blend(j * c.Width + i, rgb, (int)(255 * alpha * (1 - d * d) * Math.Min(1, 3 * (1 - t)) * (.35 + .65 * thin) * Math.Min(1, .25 + w * thin / .62)));
                    }
            }

            // The bank the tree stands in.
            static void Drift(EdgeCanvas c, double x, double y, double grown, double lit)
            {
                Stamp(c, Ice.Puff[1], x - 9, y + 2.5, 17 * grown, 4.6 * grown, 0, .95 * grown);
                Stamp(c, Ice.Puff[3], x + 10, y + 3, 15 * grown, 4.2 * grown, 0, .95 * grown);
                Stamp(c, Ice.Puff[0], x, y + 1.6, 12 * grown, 4.4 * grown, 0, grown);
                Pool(c, x, y + 2, 24, 7, Dyed(Candle), .62 * lit);
            }

            // It falls along a curve, turning, checks above the tip and is set down.
            static void Star(EdgeCanvas c, double x, double y, double u, double land, double glow)
            {
                double t = Span(u, .20, land);
                if (t <= 0)
                    return;
                for (int k = 1; k < 22; k++)
                {
                    // Gold dust hangs where the star has been, then starts to fall.
                    double back = t - k * .030, late = k * .030;
                    if (back <= 0)
                        continue;
                    double p = Smooth(back), bx = x + 34 * (1 - p) * (1 - p * .4), by = y - 15 * Math.Sin(p * 2.6) * (1 - p * .2) - 6 * (1 - p);
                    double b = (1 - k / 22.0) * (1 - Smooth((u - land) / .16)) * (.5 + .5 * Seed(k + 31)), r = .45 + .5 * Seed(k + 60);
                    bx += (Seed(k) - .5) * (1.5 + 16 * late);
                    by += (Seed(k + 9) - .5) * (1.5 + 10 * late) + 12 * late * late;
                    Spark(c, bx, by, r, b);
                }
                double q = Smooth(t), px = x + 34 * (1 - q) * (1 - q * .4), py = y - 15 * Math.Sin(q * 2.6) * (1 - q * .2) * (1 - Smooth((t - .8) / .2)) - 6 * (1 - q);
                double flare = glow * (1 - .55 * Smooth((u - land - .05) / .2));
                Halo(c, px, py, 11 + 20 * glow, Dyed(Amber), .30 * Smooth(t * 4) + .45 * glow);
                Halo(c, px, py, 8 + 9 * glow, Dyed(Candle), .30 * Smooth(t * 4) + .6 * glow);
                for (int k = 0; k < 8; k++)
                {
                    double turn = k * Tau / 8 + Tau / 4, reach = (k % 4 == 0 ? 30 : k % 2 == 0 ? 24 : 13) * flare, dx = Math.Cos(turn), dy = Math.Sin(turn);
                    Spike(c, px, py, dx, dy, reach, k % 2 == 0 ? 3.0 : 1.8, Dyed(Amber), flare * .75);
                    Spike(c, px, py, dx, dy, reach * .8, k % 2 == 0 ? 1.5 : .9, Dyed(Glow), flare);
                }
                Stamp(c, Glass.Star, px, py, 9.2 * (.7 + .3 * q), (1 - q) * 3.4, Smooth(t * 5));
                c.Dot(px, py, 3.2, 0xFFFFFF, .85 * flare);
            }

            // --------------------------------------------------------- snowfall

            // Two rising or falling eddies carry the fine powder and the
            // turning crystals together. The nearest crystal refracts the
            // coloured lights through the ice as its facet faces the viewer.
            static double SnowDrift(int side, double y, double u)
            {
                return side * (17.6 + 2.3 * Math.Sin(y * .061 - u * 4.9 + side * 1.2)
                               + 1.63 * Math.Cos(y * .127 - u * 6.7));
            }

            static void Frost(EdgeCanvas c, int side, double u, double a)
            {
                double t = Span(u, side > 0 ? .093 : 0, side > 0 ? .96 : .87);
                double y = -63 + 144 * (.54 * t + .46 * Smooth(t));
                double x = SnowDrift(side, y, u);
                double age = a * Smooth((t + .031) * 7) * (1 - Smooth((t - .8) * 5));
                if (age < .008)
                    return;
                double px = x, py = y;
                int reflected = Dyed(Worn.Striped ? Berry : Amber);
                for (int j = 1; j <= 29; j++)
                {
                    double v = j / 29.0, ny = y - 81 * v;
                    if (ny < -93)
                        break;
                    double nx = SnowDrift(side, ny, u) + side * (Math.Sin(12.7 * v + 4 * t) * 5.2 * v);
                    double fade = age * (1 - v) * Smooth((ny + 93) / 17);
                    c.Line(34 + px, 101 + py, 34 + nx, 101 + ny, 3.16, 0x4E84D2, fade * .28);
                    c.Line(34 + px, 101 + py, 34 + nx, 101 + ny, .77, 0xDAF5FF, fade * .78);
                    if (j % 4 == 1)
                    {
                        double shine = fade * (.5 + .5 * Math.Cos(t * 9 + j));
                        c.Dot(34 + nx, 101 + ny, 3.2, reflected, .62 * shine);
                        c.Dot(34 + nx, 101 + ny, 1.4, Dyed(Glow), shine);
                    }
                    px = nx;
                    py = ny;
                }
                double turn = side * (2.91 * t + 1.04);
                double lean = .79 + .21 * Math.Cos(turn * 2);
                double size = side < 0 ? 8.15 : 7.65;
                c.Dot(34 + x, 101 + y, 12, 0x4E9DEF, .39 * age);
                Flake(c, 34 + x, 101 + y, size, 103 + side, turn, lean, age);
                for (int k = 0; k < 6; k++)
                {
                    double angle = turn + k * Tau / 6, light = .5 + .5 * Math.Cos(angle * 2.0);
                    double tx = 34 + x + Math.Cos(angle) * size, ty = 101 + y + Math.Sin(angle) * size * lean;
                    c.Dot(tx, ty, 2.32, reflected, .8 * light * age);
                    c.Dot(tx, ty, 1.15, Dyed(Glow), light * age);
                }
                c.Dot(34 + x, 101 + y, 2.43, reflected, .81 * age);
                c.Dot(34 + x, 101 + y, 1.15, Dyed(Glow), age);
            }

            internal static void Scroll(Marks m, double u, double a, float scale)
            {
                var c = Sheet(34, 101, scale);
                a *= 1 - Smooth((u - .769) / .19);
                for (int k = 0; k < 42; k++)
                {
                    int side = (k & 1) == 0 ? -1 : 1, id = k * 13 + 4100;
                    bool ice = k < 10;
                    double depth = Seed(id + 2), travel = ice ? 125 : 71 + depth * 34;
                    double y = (Seed(id) - .5) * 150 + travel * (u - .43);
                    double x = SnowDrift(side, y, u) + side * (Seed(id + 3) * 12 - 4);
                    double edge = Smooth((96 - Math.Abs(y)) / 26) * Smooth((31 - Math.Abs(x)) / 5);
                    double b = a * edge * Smooth((u - .12 * Seed(id + 4)) / .13);
                    if (b < .02)
                        continue;
                    double px = 34 + x, py = 101 + y;
                    if (ice)
                        Flake(c, px, py, 2.42 + 1.78 * depth, k, k + side * u * 2.1, 1, .91 * b);
                    else
                    {
                        double r = .83 + depth;
                        c.Dot(px, py, r + .88, 0x5E9AD8, .37 * b);
                        c.Dot(px, py, r, k % 5 == 0 ? Dyed(Candle) : 0xD8E9FA, .84 * b);
                    }
                }
                Frost(c, -1, u, a);
                Frost(c, 1, u, a);
                m.Project(c);
            }

            // ------------------------------------------------------ two wreaths

            static class Hoop
            {
                // Round the ring, out from its middle, and through it.
                internal struct Needle { internal float A0, R0, N0, A1, R1, N1, Tone, Width; }
                internal const double Radius = 20;
                static readonly Piece<Needle[]> needles = new Piece<Needle[]>(Weave);
                internal static Needle[] Needles { get { return needles.Ask() ?? new Needle[0]; } }

                static Needle[] Weave()
                {
                    var list = new List<Needle>();
                    for (int layer = 0; layer < 3; layer++)
                        for (int k = 0; k < 240; k++)
                        {
                            int id = layer * 1000 + k * 3 + 7000;
                            // Sprays all sweep one way, as they do when a wreath is bound by hand.
                            double at = (k + Seed(id)) * Tau / 240, round = Seed(id + 1) * Tau, tube = .7 + layer * .80 * Seed(id + 2);
                            double r = Radius + Math.Cos(round) * tube, n = Math.Sin(round) * tube, size = (3.2 + 2.6 * Seed(id + 3)) * (1 - .10 * layer);
                            double lean = .50 + .55 * Seed(id + 4);
                            list.Add(new Needle {
                                A0 = (float)at, R0 = (float)r, N0 = (float)n, A1 = (float)(at + Math.Cos(lean) * size / Radius),
                                R1 = (float)(r + Math.Cos(round) * Math.Sin(lean) * size), N1 = (float)(n + Math.Sin(round) * Math.Sin(lean) * size),
                                Tone = (float)Unit(.10 + .20 * layer + .42 * Seed(id + 5)), Width = (float)(.92 - .1 * layer)
                            });
                        }
                    return list.ToArray();
                }
            }

            // A light goes in at one wreath and comes out of its twin.
            internal static void Cross(Marks m, double u, double a, float scale)
            {
                var c = Sheet(86, 40, scale);
                double run = Span(u, .06, .66), at = 20 + 132 * (run * .45 + .55 * Smooth(run)), y = 40 + 3.5 * Math.Sin(run * Math.PI * 2);
                const double left = 45, right = 127;
                bool inFirst = at > left, inSecond = at > right;
                double shown = Smooth(Span(u, .02, .12)) * (1 - Smooth(Span(u, .64, .84)));
                // The first wreath closes behind the light. The second opens to meet it.
                double shut = 1 - Smooth(Span(u, .46, .72)), open = Ease(Span(u, .12, .36));
                if (inFirst && !inSecond)
                    Beacon(c, at, y, shown);
                Wreath(c, left, 40, 1, Ease(Span(u, -.05, .14)) * shut, at, y, shown, 0);
                if (inSecond)
                    Wreath(c, right, 40, -1, open, at, y, shown, 40);
                if (!inFirst || inSecond)
                    Beacon(c, at, y, shown);
                if (!inSecond)
                    Wreath(c, right, 40, -1, open, at, y, shown, 40);
                // Gold shaken loose at each crossing hangs in the air a moment.
                for (int k = 0; k < 34; k++)
                {
                    bool second = k >= 17;
                    double age = Span(u, second ? .47 : .20, second ? .92 : .66) - .16 * Seed(k * 3 + 50);
                    if (age <= 0)
                        continue;
                    double turn = Seed(k * 5 + 11) * Tau, open2 = 1 - Math.Pow(1 - Unit(age), 2.4), r = 4 + 16 * Seed(k * 7 + 3) * (.25 + .75 * open2);
                    double px = (second ? right : left) + 20 * open2 * (.35 + .65 * Seed(k * 9 + 4)) + Math.Cos(turn) * r * .5, py = 40 + Math.Sin(turn) * r;
                    double b = shown * Smooth(age * 12) * (1 - Smooth((age - .25) / .6)), size = .45 + .5 * Seed(k + 90);
                    Spark(c, px, py, size, b);
                }
                Finish(m, c, a);
            }

            static void Beacon(EdgeCanvas c, double x, double y, double alpha)
            {
                double tail = Math.Min(28, x - 6);
                Spike(c, x, y, -1, 0, tail, 4.0, Dyed(Amber), .55 * alpha);
                Spike(c, x, y, -1, 0, tail * .7, 1.9, Dyed(Glow), .8 * alpha);
                Halo(c, x, y, 14, Dyed(Amber), .85 * alpha);
                Halo(c, x, y, 7.5, Dyed(Candle), alpha);
                Glint(c, x, y, 9, .3, Dyed(Candle), alpha);
                c.Dot(x, y, 2.5, 0xFFFFFF, alpha);
            }

            static void Wreath(EdgeCanvas c, double x, double y, int hand, double made, double lx, double ly, double light, int salt)
            {
                if (made <= 0)
                    return;
                // Turned away from the reader, so the light really does pass through.
                double wide = .47, deep = .88 * hand, size = .72 + .28 * made, roll = (1 - made) * 1.5 * hand;
                double near = light * Math.Exp(-(lx - x) * (lx - x) / 130);
                Pool(c, x, y, 8.5 * size, 18 * size, Dyed(Candle), .72 * near * made);
                var leaf = new Leaf(0x1F7049);
                for (int pass = 0; pass < 2; pass++)
                    foreach (var n in Hoop.Needles)
                    {
                        double a0 = (n.A0 + roll) * hand, a1 = (n.A1 + roll) * hand, co = Math.Cos(a0);
                        if (co * hand > 0 != (pass == 0))
                            continue;
                        double x0 = x + size * (co * n.R0 * wide + n.N0 * deep), y0 = y + size * Math.Sin(a0) * n.R0;
                        double x1 = x + size * (Math.Cos(a1) * n.R1 * wide + n.N1 * deep), y1 = y + size * Math.Sin(a1) * n.R1;
                        double dx = x1 - lx, dy = y1 - ly, lit = light / (1 + (dx * dx + dy * dy) * .010);
                        c.Line(x0, y0, x1, y1, n.Width, leaf.Of(n.Tone + (pass == 0 ? -.12 : .06) + .18 * lit, Unit(lit * 1.15 - .12)), made);
                    }
                if (Worn.Striped)
                {
                    // Candy cord bound round the ring. It goes out of sight behind each time.
                    double qx = 0, qy = 0;
                    for (int k = 0; k <= 360; k++)
                    {
                        double ring = (k * Tau / 360 + roll) * hand, wind = k * Tau / 40, co = Math.Cos(ring), dr = Math.Cos(wind) * 3.3, dn = Math.Sin(wind) * 3.3;
                        double px = x + size * (co * (Hoop.Radius + dr) * wide + dn * deep), py = y + size * Math.Sin(ring) * (Hoop.Radius + dr), front = dn * wide - dr * co * deep;
                        if (k > 0 && front > 0)
                            Cane(c, qx, qy, px, py, 1.7 * size, k * .115, Smooth(front * 1.2) * made);
                        qx = px;
                        qy = py;
                    }
                }
                for (int k = 0; k < 9; k++)
                {
                    double turn = ((k + .7 * Seed(k + salt)) * Tau / 9 + roll) * hand, r = Hoop.Radius + 1.7 * (Seed(k * 3 + salt) - .5) * 2, px = x + size * Math.Cos(turn) * r * wide, py = y + size * Math.Sin(turn) * r;
                    double dx = px - lx, dy = py - ly, lit = light / (1 + (dx * dx + dy * dy) * .0045);
                    if (k % 3 == 0)
                    {
                        // Berries in threes.
                        for (int n = 0; n < 3; n++)
                        {
                            double bx = px + 1.35 * Math.Cos(n * 2.1 + k), by = py + 1.35 * Math.Sin(n * 2.1 + k);
                            c.Dot(bx, by, 1.6, Dyed(BerryDeep), made);
                            c.Dot(bx - .15, by - .15, 1.3, Mix(Dyed(0xE2344A), Dyed(0xFF8A6A), lit), made);
                            c.Dot(bx - .45, by - .5, .55, Dyed(0xFFE3DA), made);
                        }
                    }
                    else
                    {
                        c.Dot(px, py, 1.15, Dyed(0xB0651A), made);
                        Halo(c, px, py, 5, Dyed(Amber), .9 * lit * lit);
                        c.Dot(px, py, 1.05, Dyed(0xFFF6DA), Unit(lit * 1.6));
                    }
                }
            }
        }
    }

    internal sealed partial class ChristmasDesign
    {
        internal override void DrawAppSwitch(Marks m, double half, double reach, double u, double a, bool quiet)
        {
            Wear();
            Yule.Drawn(m, half, reach, u, a, quiet);
        }
    }
}
