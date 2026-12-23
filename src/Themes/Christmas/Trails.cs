// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;

namespace WispDesktop
{
    // What follows the pointer, a drag and a selection.
    internal sealed partial class ChristmasDesign
    {
        internal override void DrawPointerTrail(Marks m, double x, double y, double ox, double oy, double s,
                                                int kind, double u, double a)
        {
            Wear();
            Yule.Dust(m, ox, oy, s, kind, u, a);
        }

        internal override void DrawDragTrail(Marks m, DragSegment p)
        {
            Wear();
            Yule.Drape(m, p);
        }

        internal override void DrawSelectionLine(Marks m, Rectangle b, int index, double age, double s,
                                                 bool reverse, double a)
        {
            Wear();
            Yule.Piping(m, b, index, age, s, reverse, a);
        }
    }

    internal static partial class Yule
    {
        // One cut across the ribbon: its middle, the way it runs, its half width, how far
        // the front has opened towards you (the reverse shows below zero) and its lean.
        struct Cut
        {
            internal double X, Y, Tx, Ty, Half, Open, Lean, Heat;
        }

        // The colours of the ribbon, dyed once for each piece and not at every pixel.
        struct Weft
        {
            internal int Deep, Front, Sheen, Shadow, Back, Gleam, Thread, Dim;
            // Distance along the ribbon at both ends of a piece. Candy stripes are cut by it.
            internal double Near, Far;
            internal bool Striped;

            internal static Weft Ready()
            {
                return new Weft {
                    Deep = Dyed(0x7C0D20), Front = Dyed(0xC81A30), Sheen = Dyed(0xFFA398), Shadow = Dyed(0x520716), Back = Dyed(0x920F28),
                    Gleam = Dyed(0xC8485A), Thread = Dyed(0xF8C25C), Dim = Dyed(0xB87A2A), Striped = Worn.Striped
                };
            }
        }

        const double Broad = 3.3, Sheer = .9;

        // Both neighbours work a cut out from the same two side points, to the last bit.
        static Cut Across(PointF at, PointF a, PointF b, double nx, double ny, double like, double s)
        {
            double ax = a.X - at.X, ay = a.Y - at.Y, bx = b.X - at.X, by = b.Y - at.Y;
            double la = Math.Sqrt(ax * ax + ay * ay), lb = Math.Sqrt(bx * bx + by * by), mx = nx, my = ny;
            if (Math.Max(la, lb) > .05)
            {
                mx = la > lb ? ax / la : bx / lb;
                my = la > lb ? ay / la : by / lb;
                // A side point does not say which side it is on. The ribbon turns slower than
                // this, so a sudden change of face is really the path doubling back.
                double was = (ax * mx + ay * my) / s;
                bool other = mx * nx + my * ny < 0, doubled = Math.Abs(was) > 3 && Math.Abs(like) > 3 && (was * like < 0) != other;
                if (other != doubled)
                {
                    mx = -mx;
                    my = -my;
                }
            }
            double spread = (ax * mx + ay * my) / s, curl = -(bx * mx + by * my) / s, lean = (curl - .52 * spread) / 1.2;
            double off = (spread * .17 - lean * .4) * s;
            return new Cut { X = at.X + mx * off, Y = at.Y + my * off, Tx = my, Ty = -mx, Open = spread * .58, Lean = lean };
        }

        static double Left(double age) { return 1 - Smooth((age - .07) / .93); }

        static double Width(double open)
        {
            open += .2;
            return Broad * Math.Sqrt(.15 + .85 * open * open / (1 + open * open));
        }

        // A length of satin. Each piece shares its two cuts with its neighbours and
        // every pixel belongs to one piece only, so the joins cannot show as beads.
        internal static void Drape(Marks m, DragSegment p)
        {
            double s = p.Scale, vx = p.To.X - p.From.X, vy = p.To.Y - p.From.Y, length = Math.Sqrt(vx * vx + vy * vy);
            if (length < .01 || p.Heat < .01)
                return;
            double nx = -vy / length, ny = vx / length, turning = p.Distance * .055 + p.Age * 2.4;
            var to = Across(p.To, p.A, p.B, nx, ny, 0, s);
            var from = Across(p.From, p.PreviousA, p.PreviousB, nx, ny, to.Open / .58, s);
            to.Half = Width(to.Open) * s;
            from.Half = Width(from.Open) * s;
            // DragTrail turns the side points by distance and age with these same numbers. Past
            // the tapered start that gives the slope of the turn, which rounds off long pieces.
            double rise0 = to.Open - from.Open, rise1 = rise0, ahead = turning + .055 * length / s, tilt = p.Distance * .032 + p.Age * 5 + .032 * length / s;
            double gain = 5 * Math.Sin(tilt), known = gain * (from.Lean - Math.Cos(tilt)), sure = gain * gain;
            if (Math.Abs(1.65 + 5.45 * Math.Sin(turning) - to.Open / .58) < .02)
            {
                rise1 = -.174 * Math.Cos(turning) * length / s;
                rise0 = -.174 * Math.Cos(ahead) * length / s;
                gain = -2.4 * Math.Cos(ahead);
                known += gain * ((from.Open / .58 - 1.65) / 5.45 - Math.Sin(ahead));
                sure += gain * gain;
            }
            // Its shape at the near end tells how much younger that end is, and so how much
            // less it has faded. Without this a fading ribbon breaks into flat steps.
            double younger = Math.Max(0, Math.Min(.2, (known + .01) / (sure + .3)));
            to.Heat = Sheer * p.Heat;
            from.Heat = Math.Min(Sheer, to.Heat * Math.Min(1.6, Left(p.Age - younger) / Math.Max(.02, Left(p.Age))));
            double mx = -from.Ty, my = from.Tx;
            double bend = Math.Atan2(mx * ny - my * nx, mx * nx + my * ny);
            int steps = Math.Max(1, Math.Min(14, (int)Math.Ceiling(Math.Max(length / (3.2 * s), Math.Abs(bend) / .3))));
            double room = Broad * s + 2 + length * .15 * Math.Min(1, Math.Abs(bend)), dx = to.X - from.X, dy = to.Y - from.Y;
            int half = (int)Math.Ceiling(Math.Abs(dx) * .5 + room), tall = (int)Math.Ceiling(Math.Abs(dy) * .5 + room);
            int left = (int)Math.Floor((from.X + to.X) * .5) - half, top = (int)Math.Floor((from.Y + to.Y) * .5) - tall;
            var c = Marks.Plate(half, tall, 1);
            Cut last = from;
            var weft = Weft.Ready();
            weft.Far = p.Distance + length / s;
            for (int k = 1; k <= steps; k++)
            {
                double f = (double)k / steps, g = f * f * (3 - 2 * f), h0 = f * (1 - f) * (1 - f) * length, h1 = -f * f * (1 - f) * length;
                double turn = bend * g, co = Math.Cos(turn), si = Math.Sin(turn);
                var next = k == steps ? to : new Cut {
                    X = from.X + dx * g + from.Tx * h0 + to.Tx * h1, Y = from.Y + dy * g + from.Ty * h0 + to.Ty * h1,
                    Tx = from.Tx * co - from.Ty * si, Ty = from.Tx * si + from.Ty * co,
                    Open = from.Open + (to.Open - from.Open) * g + rise0 * f * (1 - f) * (1 - f) - rise1 * f * f * (1 - f), Lean = from.Lean + (to.Lean - from.Lean) * f,
                    Heat = from.Heat + (to.Heat - from.Heat) * f
                };
                next.Half = Width(next.Open) * s;
                weft.Near = p.Distance + length / s * (1 - f);
                Weave(c, last, next, left, top, to.Open > from.Open ? 1 : -1, s, ref weft);
                weft.Far = weft.Near;
                last = next;
            }
            Place(m, c, left + half, top + tall);
        }

        static void Weave(EdgeCanvas c, Cut a, Cut b, int left, int top, double roll, double s, ref Weft weft)
        {
            double reach = Math.Max(a.Half, b.Half) + 1.5;
            int x0 = Math.Max(0, (int)(Math.Min(a.X, b.X) - reach) - left), x1 = Math.Min(c.Width - 1, (int)(Math.Max(a.X, b.X) + reach) - left + 1);
            int y0 = Math.Max(0, (int)(Math.Min(a.Y, b.Y) - reach) - top), y1 = Math.Min(c.Height - 1, (int)(Math.Max(a.Y, b.Y) + reach) - top + 1);
            for (int j = y0; j <= y1; j++)
                for (int i = x0; i <= x1; i++)
                {
                    double x = left + i + .5, y = top + j + .5;
                    double d0 = (x - a.X) * a.Tx + (y - a.Y) * a.Ty, d1 = (x - b.X) * b.Tx + (y - b.Y) * b.Ty;
                    if (d0 < 0 || d1 >= 0)
                        continue;
                    double f = d0 / (d0 - d1), tx = a.Tx + (b.Tx - a.Tx) * f, ty = a.Ty + (b.Ty - a.Ty) * f, unit = Math.Sqrt(tx * tx + ty * ty);
                    double v = ((x - a.X - (b.X - a.X) * f) * -ty + (y - a.Y - (b.Y - a.Y) * f) * tx) / Math.Max(.2, unit);
                    double h = a.Half + (b.Half - a.Half) * f, cover = h + .5 - Math.Abs(v);
                    if (cover <= 0)
                        continue;
                    int alpha = (int)(255 * (a.Heat + (b.Heat - a.Heat) * f) * Math.Min(1, cover));
                    int at = j * c.Inward + i;
                    if (alpha <= (int)((uint)c.Pixels[at] >> 24))
                        continue;
                    double z = Math.Max(-1, Math.Min(1, v / h)), open = a.Open + (b.Open - a.Open) * f;
                    int rgb = Cloth(z, open, 2.1 * open + .8 - roll * z, a.Lean + (b.Lean - a.Lean) * f, h, s, ref weft);
                    if (weft.Striped)
                    {
                        // White satin keeps the folds of the red.
                        int white = (int)(70 + .72 * (rgb >> 16 & 255));
                        rgb = Mix(rgb, white << 16 | white * 249 / 255 << 8 | white * 246 / 255, Dye.Band((weft.Far + (weft.Near - weft.Far) * f + v / s * .9) / 8.5));
                    }
                    c.Pixels[at] = EdgeCanvas.Tint(rgb, alpha);
                }
        }

        // Close to exp(-x*x) and several times quicker. The cloth asks for it at every pixel.
        static double Soft(double d, double w)
        {
            d = 1 - d * d / (w * w * 4);
            return d <= 0 ? 0 : d * d * d * d;
        }

        // Z runs across the ribbon. Fold is the distance past the crease, where the
        // cloth rolls over on a slant and the reverse comes up from underneath.
        static int Cloth(double z, double open, double fold, double lean, double pixels, double s, ref Weft weft)
        {
            bool front = fold >= 0;
            double flat = Unit(Math.Abs(open) / 1.9), w = front ? z : -z, slide = w * .85 + lean * .55;
            int rgb;
            if (front)
            {
                // The light crosses the cloth on a slant as it opens and closes.
                double sheen = Soft(slide + (open - 2.4) * .8, .46), crest = Soft(fold - .75, .5);
                rgb = Mix(weft.Deep, weft.Front, .15 + .9 * Smooth(fold * .8) - .10 * w);
                rgb = Mix(rgb, weft.Sheen, .80 * sheen * Smooth(flat * 1.5) + .42 * crest);
            }
            else
            {
                double sheen = Soft(slide - (open + 1.3) * .8, .5);
                rgb = Mix(weft.Shadow, weft.Back, Smooth(-fold * .7));
                rgb = Mix(rgb, weft.Gleam, .45 * sheen * Smooth(-fold * .5));
            }
            // One gold thread is woven beside an edge, so it changes sides at each fold.
            double thread = Unit(1.1 - Math.Abs(w - .74) * pixels / Math.Max(.62, pixels * .13));
            return Mix(rgb, front ? weft.Thread : weft.Dim, thread * Smooth(Math.Abs(fold) * 2) * Smooth((pixels / s - 1.2) / 1.1));
        }

        // Gold shaken from the sleeve in uneven pinches, and now and then one flake.
        internal static void Dust(Marks m, double x, double y, double s, int kind, double u, double a)
        {
            // Where the pointer passed decides each grain, so nothing flickers.
            int id = (int)(x * 7) * 31 + (int)(y * 7) * 17;
            double pinch = Noise((x + y * .7) / (30 * s), (y - x * .3) / (30 * s), 5);
            if (kind == 4 && Seed(id) < .3)
            {
                double r = 2.9 * s * Smooth(u * 7), px = x + s * 5 * (Seed(id + 1) - .5), py = y + s * (4 * Seed(id + 2) - 2 + 7 * u);
                for (int pass = 0; pass < 2; pass++)
                    for (int k = 0; k < 3; k++)
                    {
                        double t = k * Tau / 6 + Tau / 4, reach = r * (pass == 0 ? 1 : .5), dx = Math.Cos(t) * reach, dy = Math.Sin(t) * reach;
                        m.Line(px - dx, py - dy, px + dx, py + dy, (pass == 0 ? .95 : .5) * s, pass == 0 ? Dyed(0x3585DA) : 0xFFFFFF, a);
                    }
                return;
            }
            int grains = pinch < .5 ? 0 : 1 + (int)((pinch - .5) * 7);
            for (int k = 0; k < grains && k < 3; k++)
            {
                double n = Seed(id + k * 5), q = Seed(id + k * 5 + 1), f = Unit(u * (1.1 + .5 * n)), size = s * (.5 + .45 * q * q);
                double px = x + s * ((n - .5) * 11 + (Seed(id + k * 5 + 2) - .5) * 9 * f), py = y + s * ((q - .5) * 9 - 3 * f + 15 * f * f);
                double b = a * (1 - f * f);
                m.Point(px, py, size * 1.5, Dyed(0xA4620E), .8 * b);
                m.Point(px, py, size, Dyed(0xFFCB6B), b);
                // One grain in a pinch turns its face to the lamp for a moment.
                double wink = k == 0 && kind >= 2 ? Lobe(u - .26, .11) : 0;
                if (wink < .05)
                    continue;
                m.Line(px - 2.8 * s * wink, py, px + 2.8 * s * wink, py, .5 * s, Dyed(0xE09A2E), b * wink);
                m.Line(px, py - 2.8 * s * wink, px, py + 2.8 * s * wink, .5 * s, Dyed(0xE09A2E), b * wink);
            }
        }

        // Gold thread laid under each line and up the end of the last, where a red bow
        // ties it off. All of it lies outside the letters.
        internal static void Piping(Marks m, Rectangle b, int row, double age, double s, bool reverse, double a)
        {
            double sign = reverse ? -1 : 1, lead = reverse ? b.Left : b.Right, small = Math.Min(s, b.Height * .047);
            bool last = row == 0, room = last && m.Target.IsVisible((float)(lead - sign * s), (float)(b.Bottom + 3.4 * s));
            int side = last ? (int)Math.Ceiling(10 * s) : 2, half = (b.Width + 1) / 2 + side, left = b.Left + b.Width / 2 - half;
            int below = (int)Math.Ceiling(5 * s) + 1, top = b.Bottom - below, seed = row * 7 + 3;
            var c = Marks.Plate(half, below, 1);
            double x = lead - left, y = below + .57 * s, far = (reverse ? b.Right : b.Left) - left, post = x + sign * .75 * s;
            GoldThread(c, far, y, last ? post : lead - left, y, s, seed, 1, last ? 0 : 1, a);
            if (room)
            {
                // The loose end slips out from under the bow and curls.
                double cx = x + sign * 2 * small, cy = below + 2 * small;
                for (int k = 0; k < 5; k++)
                {
                    double f = k / 5.0, g = (k + 1) / 5.0;
                    GoldThread(c, cx + sign * 7.6 * small * f, cy + small * Math.Sin(f * 4.6), cx + sign * 7.6 * small * g, cy + small * Math.Sin(g * 4.6),
                           s * (.9 - .4 * f), seed + k, 0, k == 4 ? 1 : 0, a);
                }
                if (small > .74)
                    Tie(c, x + sign * .3 * s, below, age, small, a);
                else
                    Knot(c, cx - sign * 1.5 * small, cy, small * 1.4, Dyed(0xFFD68A), Dyed(0x7A430A), a);
            }
            Place(m, c, left + half, top + below);
            if (!last)
                return;
            int rise = b.Height / 2 + 3, wide = (int)Math.Ceiling(3 * s) + 1, foot = b.Bottom + 1 - 2 * rise;
            c = Marks.Plate(wide, rise, 1);
            double px = wide + sign * .75 * s, head = b.Top - foot;
            GoldThread(c, px, 2 * rise - 1 + .57 * s, px, head, s, seed + 5, 0, room ? 1 : 0, a);
            if (!room)
                Knot(c, px, head + .4 * s, 1.35 * s, Dyed(0xF04A5E), Dyed(0x86091F), a);
            Place(m, c, (int)lead, foot + rise);
        }

        static void Knot(EdgeCanvas c, double x, double y, double r, int light, int dark, double a)
        {
            c.Dot(x, y, r * 1.5, dark, a);
            c.Dot(x - r * .2, y - r * .25, r, light, a);
        }

        // Two plies of gold with a dark underside, which is what shows on paper. The light
        // along it is uneven and it draws out to nothing at a loose end.
        static void GoldThread(EdgeCanvas c, double x0, double y0, double x1, double y1, double s, int seed, double open, double close, double a)
        {
            double dx = x1 - x0, dy = y1 - y0, length = Math.Sqrt(dx * dx + dy * dy);
            if (length < .5)
                return;
            dx /= length;
            dy /= length;
            int shaded = Dyed(0x8A530F), gold = Dyed(0xC98A2C), glint = Dyed(0xFFE2A2);
            double reach = 1.2 * s + 1, taper = Math.Min(20 * s, length * .45);
            int l = Math.Max(0, (int)(Math.Min(x0, x1) - reach)), r = Math.Min(c.Width - 1, (int)(Math.Max(x0, x1) + reach));
            int t = Math.Max(0, (int)(Math.Min(y0, y1) - reach)), b = Math.Min(c.Height - 1, (int)(Math.Max(y0, y1) + reach));
            // Walked lengthwise, so that whatever only changes along it is worked out once
            // for each step.
            bool flat = Math.Abs(dx) > Math.Abs(dy);
            int from = flat ? l : t, until = flat ? r : b, first = flat ? t : l, final = flat ? b : r;
            double was = double.NaN, thin = 0, ply = 0, swell = 0, body = 0, end = 0, bend = Smooth((s - 1.1) / .7);
            for (int p = from; p <= until; p++)
                for (int q = first; q <= final; q++)
                {
                    int i = flat ? p : q, j = flat ? q : p;
                    double px = i + .5 - x0, py = j + .5 - y0, along = px * dx + py * dy, v = -px * dy + py * dx;
                    if (along < -.5 || along > length + .5)
                        continue;
                    if (along != was)
                    {
                        was = along;
                        thin = 1 - open * (1 - Smooth(along / taper)) - close * (1 - Smooth((length - along) / taper));
                        ply = Noise(along / (5.5 * s), seed);
                        swell = Noise(along / (21 * s), seed + 40);
                        body = Math.Max(.5, .75 * s * (.55 + .45 * thin));
                        end = Unit(along + .5) * Unit(length + .5 - along) * (.25 + .75 * thin) * a;
                    }
                    if (thin <= .02)
                        continue;
                    // The shade falls below or to the right whichever way the thread runs.
                    double under = flat ? v * Math.Sign(dx) : -v * Math.Sign(dy);
                    double shade = Unit(body + .5 - Math.Abs(under - .22 * s)), lit = Unit(Math.Max(.42, .5 * s) + .5 - Math.Abs(under + .16 * s));
                    int at = j * c.Inward + i;
                    if (shade > 0)
                        c.Blend(at, shaded, (int)(255 * end * shade * .86));
                    if (lit <= 0)
                        continue;
                    // The twist of the plies shows once there are pixels enough to hold it.
                    double twist = bend > 0 ? bend * Math.Sin(along * 2.3 / s + under * 1.9 / s + 3 * swell) : 0;
                    c.Blend(at, Mix(gold, glint, .05 + .25 * twist + .55 * ply * swell + .75 * swell * swell), (int)(255 * end * lit * (.5 + .5 * ply)));
                }
        }

        // A bow for ten pixels. What makes it one is two open loops with air above and
        // below the knot, so there is nothing else in it.
        static void Tie(EdgeCanvas c, double x, double bottom, double age, double s, double a)
        {
            double tied = Smooth(age / .26), pull = s * (.45 + .55 * tied);
            int top = Dyed(0xEA3148), under = Dyed(0xA01028), shine = Dyed(0xFFB4A8), mouth = Dyed(0x5A0716), light = Dyed(0xFFDC96), dark = Dyed(0xB57420);
            // Loops this small only match if the knot sits squarely on the pixels.
            x = Math.Round(x);
            double y = bottom + Math.Round(4 * s) * .5;
            int l = Math.Max(0, (int)(x - 6.5 * s)), r = Math.Min(c.Width - 1, (int)(x + 6.5 * s) + 1);
            for (int j = (int)bottom; j < c.Height; j++)
                for (int i = l; i <= r; i++)
                {
                    double px = (i + .5 - x) / pull, py = (j + .5 - y) / pull, q = Math.Abs(px), f = Unit((q - .8) / 4.4), round = Math.Max(0, f - .72) / .28;
                    double tall = 1.95 * (.30 + .70 * Math.Sqrt(f) * f) / .73 * (1 - .52 * round * round), loop = Unit((tall - Math.Abs(py)) * pull + .5) * Unit((q - .8) * pull + .5) * Unit((5.4 - q) * pull + .5);
                    if (loop > 0)
                    {
                        double hx = (q - 3.9) / .95, hy = py / .7, eye = Smooth((s - .95) / .5) * Unit((1 - Math.Sqrt(hx * hx + hy * hy)) * .8 * pull + .5);
                        int silk = Mix(top, under, Smooth((py + .9) * .55));
                        silk = Mix(silk, shine, .7 * Lobe(py + 1.1, .5) * Lobe(q - 3.4, 1.1));
                        c.Blend(j * c.Inward + i, Mix(silk, mouth, eye), (int)(255 * a * tied * loop));
                    }
                    double knot = Unit((1.05 - Math.Max(q, Math.Abs(py))) * pull + .5);
                    if (knot > 0)
                        c.Blend(j * c.Inward + i, Mix(light, dark, Smooth((px + py * 1.4 + .8) * .5)), (int)(255 * a * tied * knot));
                }
        }

        // One plate pixel is one screen pixel, so satin keeps its fine lines.
        static void Place(Marks m, EdgeCanvas c, int x, int y)
        {
            var state = m.Target.Save();
            m.Target.TranslateTransform(x, y);
            m.Project(c);
            m.Target.Restore(state);
        }
    }
}
