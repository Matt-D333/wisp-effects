// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;

namespace WispDesktop
{
    // Ribbon has a front, a back and a sheen that depends on how it faces the
    // light. Callers walk a path and say how far the cloth has turned.
    internal static partial class Yule
    {
        internal struct Satin
        {
            readonly EdgeCanvas canvas;
            readonly int front, back, light, sheen, shade;
            readonly double alpha;
            double x, y, half, turn, wasX, wasY, gone;
            readonly bool striped;
            double repeat;

            internal void Anchor(double start, double period)
            {
                gone = start * canvas.Scale;
                repeat = period;
            }
            bool begun;

            internal Satin(EdgeCanvas c, int front, int back, int light, double alpha) : this()
            {
                canvas = c;
                this.front = Dyed(front);
                this.back = Worn.Lining(back);
                this.light = Dyed(light);
                sheen = Worn.Sheen(this.light);
                shade = Dyed(0x1B0408);
                striped = Worn.Striped && (front >> 8 & 255) < 80;
                this.alpha = alpha;
            }

            internal static Satin Red(EdgeCanvas c, double alpha)
            {
                return new Satin(c, 0xC31A30, 0x7A0F20, 0xFF9E92, alpha);
            }

            internal static Satin Gold(EdgeCanvas c, double alpha)
            {
                return new Satin(c, 0xE2A740, 0x8A5A18, 0xFFF3C4, alpha);
            }

            // Turn is the angle of the cloth about its own path. At a quarter turn
            // only the edge shows, and past it the darker reverse.
            internal void To(double nx, double ny, double width, double nextTurn, double fade = 1)
            {
                double nextHalf = width * .5;
                if (begun)
                    Panel(nx, ny, nextHalf, nextTurn, fade);
                x = nx;
                y = ny;
                half = nextHalf;
                turn = nextTurn;
                begun = true;
            }

            void Panel(double nx, double ny, double nextHalf, double nextTurn, double fade)
            {
                var c = canvas;
                double s = c.Scale, ax = x * s - .5, ay = y * s - .5, vx = (nx - x) * s, vy = (ny - y) * s;
                double length = Math.Sqrt(vx * vx + vy * vy);
                if (length < .01 || alpha * fade < .01)
                    return;
                double ux = vx / length, uy = vy / length, face = Math.Cos((turn + nextTurn) * .5), lean = Math.Sin((turn + nextTurn) * .5);
                double h0 = Math.Max(.34, half * s * Math.Abs(Math.Cos(turn))), h1 = Math.Max(.34, nextHalf * s * Math.Abs(Math.Cos(nextTurn)));
                // Round a bend, reach back on the outside so that no wedge is left open.
                double bend = wasX * uy - wasY * ux, along = wasX * ux + wasY * uy;
                bend = along > .2 ? bend / along : 0;
                wasX = ux;
                wasY = uy;
                double r = Math.Max(h0, h1) * (1 + Math.Min(.6, Math.Abs(bend))) + 1;
                int left = Math.Max(c.First, (int)Math.Ceiling(Math.Min(ax, ax + vx) - r)), right = Math.Min(c.Last, (int)(Math.Max(ax, ax + vx) + r));
                int top = Math.Max(0, (int)Math.Ceiling(Math.Min(ay, ay + vy) - r)), bottom = Math.Min(c.Height - 1, (int)(Math.Max(ay, ay + vy) + r));
                int cloth = face >= 0 ? front : back, light = face >= 0 ? this.light : sheen;
                // Light from the upper left, softened by the weave.
                double facing = Math.Abs(-.55 * uy - .83 * -ux) * .35 + .5 * Math.Abs(face) + .28 * lean;
                cloth = Mix(Mix(cloth, shade, .38), cloth, .25 + facing);
                double shine = .5 * lean, power = (face >= 0 ? .95 : .46) * (.35 + .65 * Math.Abs(face));
                double full = 255 * Math.Min(1, alpha * fade), pitch = 1 / Math.Max(3, (repeat > 0 ? repeat : 2.6 * Math.Max(half, nextHalf)) * s), from = gone * pitch;
                // White stripes take the same light as the cloth between them.
                bool stripes = striped && face >= 0;
                int white = Mix(0x8E9AAC, 0xF7FAFD, .25 + facing);
                gone += length;
                for (int j = top; j <= bottom; j++)
                {
                    int p = c.Origin + left * c.Along + j * c.Inward;
                    for (int i = left; i <= right; i++, p += c.Along)
                    {
                        double dx = i - ax, dy = j - ay, t = dx * ux + dy * uy;
                        double v = dx * -uy + dy * ux, open = Math.Min(.6 * h0, Math.Max(0, -v * bend));
                        if (t < -.55 - open || t > length + .55)
                            continue;
                        double f = t / length, h = h0 + (h1 - h0) * (f < 0 ? 0 : f > 1 ? 1 : f);
                        double cover = h + .5 - Math.Abs(v);
                        if (cover <= 0)
                            continue;
                        double w = v / (h + .2), m = (w - shine) * 1.9, gloss = 1 - m * m;
                        int rgb = stripes ? Mix(cloth, white, Dye.Band(from + (t + v * .9) * pitch)) : cloth;
                        if (gloss > 0)
                            rgb = Mix(rgb, light, gloss * gloss * power);
                        // A narrow woven border.
                        if (h > 1.5 && Math.Abs(w) > .70)
                            rgb = Mix(rgb, light, .34);
                        c.Blend(p, rgb, (int)(full * Math.Min(1, cover) * Math.Min(1, t + 1 + open) * Math.Min(1, length + 1 - t)));
                    }
                }
            }
        }

        // A bow tied from one length: two full loops, a knot and two cut tails.
        internal static class Bows
        {
            internal static readonly Sprite Red = Bake(144, 1.06, (x, y) => BowShape(x, y, 0xC4182E, 0x5C0817, 0xFFB0A2)),
                                            Gold = Bake(144, 1.06, (x, y) => BowShape(x, y, 0xDDA03A, 0x74470F, 0xFFF4CC));
        }

        static Tone BowShape(double x, double y, int cloth, int fold, int shine)
        {
            var t = new Tone();
            double side = x < 0 ? -1 : 1, px = Math.Abs(x);
            // Tails first. They fall, cross a little light and end in a notch.
            for (int k = 0; k < 2; k++)
            {
                double f = (y - .02) / (k == 0 ? .98 : .86), lean = k == 0 ? -1 : 1;
                if (f < 0 || f > 1)
                    continue;
                double mid = lean * (.03 + .40 * f - .10 * Math.Sin(f * 5.4)), wide = .095 + .085 * f;
                double v = (x - mid) / wide, notch = 1 - .16 * (1 - Math.Abs(v));
                double cover = Unit((1 - Math.Abs(v)) * wide * 56) * Unit((notch - f) * 50);
                if (cover <= 0)
                    continue;
                double roll = Math.Sin(f * 5.4 + .9 + k), gloss = Lobe(v + .5 * roll, .42) * (.35 + .65 * Unit(roll));
                var tail = Tone.Of(fold).To(Tone.Of(cloth), .45 + .5 * Unit(.6 + .5 * roll - .3 * v * lean));
                tail = tail.To(Tone.Of(shine), gloss * .72 + (Math.Abs(v) > .78 ? .16 : 0));
                tail = tail.To(Tone.Of(fold), .8 * Smooth((.20 - f) / .2));
                tail.A = cover;
                t = t.Under(tail);
            }
            double u = px / .985;
            if (u < 1)
            {
                double wide = .40 * Math.Pow(Math.Sin(Math.PI * Math.Pow(u, .74)), .62) * (.55 + .45 * Smooth(u * 2.4)) + .045 * (1 - u);
                double v = (y + .17 * Math.Sin(u * 2.1)) / wide;
                double cover = Unit((1 - Math.Abs(v)) * wide * 52);
                if (cover > 0)
                {
                    // Gathers fan out from the knot and soften towards the edge.
                    double gather = Math.Sin(v * 8.5 + .5) * Math.Exp(-u * 2.6), belly = Math.Sqrt(Math.Max(0, 1 - v * v * .92));
                    double key = .30 + .50 * belly - .22 * v + .34 * gather + (side < 0 ? .06 : -.02);
                    var loop = Tone.Of(fold).To(Tone.Of(cloth), key * 1.25);
                    double gloss = Lobe(v + .38 - .10 * gather, .17) * Smooth((u - .12) * 4) * Smooth((1 - u) * 5);
                    loop = loop.To(Tone.Of(shine), gloss * .92 + .26 * Lobe(v - .62, .13) * Smooth(u * 3));
                    // The mouth of the loop shows the reverse of the ribbon.
                    double mx = (u - .70) / .235, my = (v - .20) / .46, mouth = mx * mx + my * my;
                    var inner = Tone.Of(fold).Lit(.55).To(Tone.Of(cloth), .50 * Unit(my * .8 + .2 - .3 * mx));
                    loop = loop.To(inner, Unit((1 - mouth) * 7));
                    loop = loop.To(Tone.Of(shine), Lobe(mouth - 1.10, .13) * (.60 - .25 * my));
                    loop.A = cover;
                    t = t.Under(loop);
                }
            }
            double kx = x / .150, ky = (y + .015) / .205, knot = Math.Pow(Math.Abs(kx), 3) + Math.Pow(Math.Abs(ky), 3);
            if (knot < 1)
            {
                double ridge = .5 + .5 * Math.Sin(kx * 6.5 + .6 + .8 * ky);
                var tie = Tone.Of(fold).To(Tone.Of(cloth), .25 + .75 * ridge * (1 - .5 * Math.Abs(ky)));
                tie = tie.To(Tone.Of(shine), Lobe(kx + .30, .24) * Lobe(ky + .22, .5) * .85);
                tie.A = Unit((1 - knot) * 6);
                t = t.Under(tie);
            }
            return t;
        }
    }
}
