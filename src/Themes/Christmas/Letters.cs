// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;

namespace WispDesktop
{
    // Letters light a miniature garland. Whisper keeps just the keepsake.
    internal static partial class Yule
    {
        internal static void Letter(Marks m, PointF at, float w, float h, int seed, bool writing, double u, double amount, bool quiet)
        {
            // One plate pixel is one screen pixel, so fine lines stay fine.
            int left = (int)Math.Ceiling(h * (writing ? 1.42 : 2.1)), up = (int)Math.Ceiling(h * (writing ? 1.25 : 1.6));
            var c = Marks.Plate(left, up, 1);
            var g = m.Target;
            var state = g.Save();
            g.TranslateTransform((float)Math.Floor(at.X), (float)Math.Floor(at.Y));
            double x = left + at.X - Math.Floor(at.X), y = up + at.Y - Math.Floor(at.Y);
            if (writing)
                Appear(c, x, y, w, h, seed, KeptAt(at, w, h, true), u, amount, quiet);
            else
                Vanish(c, x, y, w, h, seed, KeptAt(at, w, h, false), u, amount, quiet);
            m.Project(c);
            g.Restore(state);
        }

        static class Kept
        {
            // Most letters move on by two or three places. In this order that seldom
            // puts one lamp after another.
            internal const int Red = 0, Yellow = 1, Green = 2, Crystal = 3, Candle = 4, Gold = 5, Holly = 6, Kinds = 7;
        }

        // The place on the line chooses, so Backspace often undoes what stood there, and
        // a pause between keys does not start the same row again. A step is narrower than
        // "l" and seven of them are wider than "W", so neighbours differ. A typed cell
        // ends at the caret and an erased one starts there: letters of middle width agree.
        static int KeptAt(PointF at, float w, float h, bool writing)
        {
            double left = at.X - .48 * w - (writing ? 0 : .02 * h);
            int step = (int)Math.Floor(left / (h * .155)) + 4 * (int)Math.Floor(at.Y / h);
            return (step % Kept.Kinds + Kept.Kinds) % Kept.Kinds;
        }

        static void Appear(EdgeCanvas c, double x, double y, double w, double h, int seed, int kind, double u, double amount, bool quiet)
        {
            // Fading by the next key at an ordinary pace, so a word never wears a row. A
            // mark that is no longer the newest arrives dimmed, and gives way at once.
            double a = amount * Smooth((u + .06) / .14) * (1 - Smooth((u - .48) / .42));
            if (amount < (quiet ? .5 : .9))
                a *= .5;
            if (a < .01)
                return;
            int id = seed * 7 + (int)(x * 3);
            double one = Seed(id), two = Seed(id + 1), size = h * (1.38 + .24 * Seed(id + 2)) * (quiet ? .84 : 1);
            // The cell ends at the caret. The mark hangs below the line on the far side of it.
            double cx = x + .52 * w + h * (.335 + .05 * one), cy = y - .54 * h + h * (1.01 + .09 * two);
            if (!quiet)
            {
                cx = Math.Min(x + .68 * h, cx);
                size *= 1.28;
                Sprig(c, cx, cy + h * .11, h, id, u, a);
                SnowKiss(c, cx, cy - h * .20, h, id, u, a);
            }
            if (kind == Kept.Red || kind == Kept.Green || kind == Kept.Yellow)
                Fairylight(c, cx, cy, size, kind, Smooth((u + .04) / .26), (one > .5 ? 1 : -1) * (.24 + .60 * Math.Sin(Tau * Unit((u + .02) / .40)) * (1 - Unit(u / .44))), a);
            else if (kind == Kept.Gold)
                Pinch(c, cx, cy, size, id, u, a);
            else if (kind == Kept.Candle)
                Flamelet(c, cx, cy, size, u, a);
            else if (kind == Kept.Holly)
            {
                Berries(c, cx, cy, size * (.66 + .34 * Smooth((u + .04) / .22)), 0, a);
                Gleam(c, cx + size * .040, cy + size * .002, size * .062, a * Lobe(u - .25, .13));
            }
            else
            {
                // The arms grow out of a spark, which stays in its heart.
                double grown = 1 - Math.Pow(1 - Unit((u + .03) / .36), 2.2);
                Halo(c, cx, cy, size * .175, 0x5AA8F0, .42 * a * grown);
                Flakelet(c, cx, cy, size * .130, seed, grown, a);
                c.Dot(cx, cy, Math.Max(.8, size * .038), Dyed(Glow), a * (1 - .5 * Smooth((u - .3) / .2)));
            }
        }

        // A small garland unfurls just below the baseline. The brass thread leads
        // the eye to the ornament, then the snow rises past the empty side of the
        // caret. Work in units of cell height so the text itself stays legible.
        static void Sprig(EdgeCanvas c, double x, double y, double h, int seed, double u, double a)
        {
            double open = 1 - Math.Pow(1 - Unit((u + .018) / .37), 3);
            double dx = h * (.48 + .48 * open), lift = h * (.08 + .06 * open);
            double step = h * .025, thin = Math.Max(.8, step), lastX = x, lastY = y;
            int pine = Dyed(Fir), tip = Dyed(FirLight), wire = Dyed(Brass);
            for (int i = 1; i <= 11; i++)
            {
                double t = i / 11.0, bow = t * (1 - t);
                double px = x - dx * t, py = y + h * .65 * bow - lift * t;
                double light = a * (.86 - .5 * t * t);
                c.Line(lastX, lastY, px, py, thin * 1.6, pine, light);
                c.Line(lastX, lastY - step, px, py - step, thin, wire, light);
                // Paired sprays of pine with a frosted tip.
                if (i >= 3)
                {
                    double reach = h * open * (.09 + .09 * Seed(seed + 4 * i));
                    for (int side = -1; side <= 1; side += 2)
                    {
                        double tx = px - reach, ty = py + (side * .84 - .26) * reach;
                        c.Line(px, py, tx, ty, thin * 1.45, pine, light);
                        c.Line((px + tx) * .5, (py + ty) * .5, tx, ty, thin, tip, light);
                        if ((i + side) % 4 == 0)
                            c.Dot(tx, ty, thin * .67, Snow, light);
                    }
                }
                if (i == 5 || i == 9)
                {
                    double r = Math.Max(.95, .058 * h) * open;
                    c.Dot(px, py, r, Dyed(Berry), a);
                    c.Dot(px - .22 * r, py - .34 * r, r * .48, Dyed(Dawn), a);
                }
                lastX = px;
                lastY = py;
            }
            double sweep = Unit(u / .64);
            Gleam(c, x - dx * (1 - sweep), y + h * .65 * sweep * (1 - sweep) - lift * (1 - sweep),
                  h * .14, a * Lobe(u - .32, .31));
        }

        static void SnowKiss(EdgeCanvas c, double x, double y, double h, int seed, double u, double a)
        {
            // The two arcs break into small, falling crystals. Each catches the
            // light once. Their positions depend on the event seed, never on text.
            double fly = 1 - (1 - u) * (1 - u), settle = u * u;
            for (int i = 0; i < 7; i++)
            {
                double n = Seed(seed + i * 7), f = Seed(seed + i * 5 + 1);
                double px = x + h * (.06 + (.17 + .40 * n) * fly);
                double py = y + h * ((.52 + .78 * f) * settle - (.62 + .94 * f) * fly);
                double fade = a * (1 - Smooth((u - .36 - .15 * n) / .41));
                if (i == 0)
                {
                    Flakelet(c, px, py, h * .17, seed, Smooth((u + .03) / .27), fade);
                    continue;
                }
                double r = Math.Max(.64, h * (.024 + .018 * n));
                c.Dot(px, py, r + .44, (i & 1) == 0 ? IceEdge : Dyed(Brass), fade * .76);
                c.Dot(px, py, r, (i & 1) == 0 ? Snow : Dyed(Glow), fade);
                if (i == 3 || i == 5)
                    Gleam(c, px, py, h * .115, fade * Lobe(u - .20 - .22 * f, .18));
            }
        }

        // Light caught for a moment, as a cross no wider than a pixel.
        static void Gleam(EdgeCanvas c, double x, double y, double arm, double a)
        {
            if (a < .02)
                return;
            int rgb = Dyed(Glow);
            c.Line(x - arm, y, x + arm, y, .75, rgb, .9 * a);
            c.Line(x, y - arm, x, y + arm, .75, rgb, .9 * a);
            c.Dot(x, y, arm * .32, 0xFFFFFF, a);
        }

        // A fairy light: a slim glass flame, point down, in a brass cap on a bend of wire.
        // The wire is grey and runs on past it, or a red one is a fruit on its stalk. On
        // runs from dark glass to lit, and swing turns it about the wire.
        static void Fairylight(EdgeCanvas c, double x, double y, double h, int kind, double on, double swing, double a)
        {
            double px = 1 / c.Scale, ax = x, ay = y - h * .115, si = Math.Sin(swing), co = Math.Cos(swing), wire = Math.Max(.85 * px, h * .024);
            int glass = Dyed(kind == Kept.Red ? 0xB0142A : kind == Kept.Green ? 0x0E7440 : 0xB06A0C), heart = Dyed(kind == Kept.Red ? 0xFF4A2C : kind == Kept.Green ? 0x34D676 : 0xFFB626);
            int flex = 0x85828A, brass = Dyed(0xE8B84E), dark = Dyed(0x50330E);
            Halo(c, x + h * .095 * si, ay + h * .095 * co, h * .190, Dyed(kind == Kept.Red ? 0xFF7434 : kind == Kept.Green ? 0x86F07E : 0xFFB43C), on * a);
            c.Line(ax - h * .125, ay - h * .030, ax, ay, wire, flex, a);
            c.Line(ax, ay, ax + h * .125, ay - h * .030, wire, flex, a);
            // Widest just under the cap, then drawn out to a point: rim first, light after.
            for (int pass = 0; pass < 2; pass++)
            {
                int rgb = pass == 0 ? glass : Mix(glass, heart, on);
                double more = pass == 0 ? .9 * px : 0;
                Along(c, ax, ay, si, co, h * .068, h * .106, Math.Max(2.1 * px, h * .082) + more, rgb, a);
                Along(c, ax, ay, si, co, h * .105, h * .150, Math.Max(1.3 * px, h * .050) + more, rgb, a);
                Along(c, ax, ay, si, co, h * .150, h * .188, Math.Max(.7 * px, h * .020) + more, rgb, a);
            }
            Along(c, ax, ay, si, co, h * .020, h * .040, Math.Max(2.1 * px, h * .076) + .5 * px, dark, a);
            Along(c, ax, ay, si, co, h * .014, h * .028, Math.Max(1.8 * px, h * .064), brass, a);
            // The filament.
            Along(c, ax, ay, si, co, h * .084, h * .116, Math.Max(.8 * px, h * .020), Dyed(0xFFE28C), on * a);
            c.Dot(ax + h * .098 * si, ay + h * .098 * co, Math.Max(.55 * px, h * .015), Dyed(0xFFFBE8), on * a);
        }

        // A stroke from one distance to another down a hanging line.
        static void Along(EdgeCanvas c, double x, double y, double si, double co, double from, double to, double width, int rgb, double a)
        {
            c.Line(x + from * si, y + from * co, x + to * si, y + to * co, width, rgb, a);
        }

        // A little heap of gold. Three grains jump clear of it and settle, and one of
        // them catches the light on the way.
        static void Pinch(EdgeCanvas c, double x, double y, double h, int id, double u, double a)
        {
            double t = Unit((u + .03) / .36), away = 1 - (1 - t) * (1 - t);
            int rim = Mix(Dyed(0x8A4E08), Dyed(BerryDeep), .5 * Worn.Frost), gold = Mix(Dyed(0xFFBE3E), Dyed(Berry), .22 * Worn.Frost), pale = Dyed(0xFFE9A8);
            Halo(c, x, y - h * .01, h * .150, Dyed(0xFFB43C), .52 * a);
            for (int k = 0; k < 8; k++)
            {
                double n = Seed(id + k * 5), px, py, r = Math.Max(.72, h * (.024 + .014 * n));
                if (k < 5)
                {
                    // The heap: three below and two on top.
                    px = x + h * ((k < 3 ? (k - 1) * .052 : (k - 3.5) * .054) + .018 * (n - .5));
                    py = y + h * ((k < 3 ? .050 : .008) + .014 * (Seed(id + k * 3) - .5));
                }
                else
                {
                    int side = k == 5 ? -1 : k == 6 ? 1 : n > .5 ? 1 : -1;
                    px = x + side * h * (k == 7 ? .045 : .125 + .03 * n) * away;
                    py = y + h * (.050 * away - (k == 7 ? .150 : .125) * 4 * t * (1 - t) - (k == 7 ? .11 * away : 0));
                }
                c.Dot(px, py, r + .4, rim, .85 * a);
                c.Dot(px, py, r, gold, a);
                c.Dot(px - r * .25, py - r * .3, r * .5, pale, a);
                if (k == 7)
                    Gleam(c, px, py, h * .085, a * Lobe(u - .27, .14));
            }
        }

        // An inch of candle. The wick glows, the flame leaps up and then stands.
        static void Flamelet(EdgeCanvas c, double x, double y, double h, double u, double a)
        {
            double wide = Math.Max(2, h * .088), wick = y + h * .005, caught = Smooth((u - .01) / .16) * (1 + .45 * Lobe(u - .19, .09)), sway = h * .012 * Math.Sin(u * 13);
            // In a cold room the wax is blue too. White wax would be lost on paper.
            int edge = Mix(Dyed(0x9A6530), Dyed(BerryDeep), .55 * Worn.Frost), wax = Mix(Dyed(0xFFE9C4), Dyed(Berry), .42 * Worn.Frost);
            Halo(c, x, y - h * .04, h * .175, Fire(0xFFA63A), .90 * a * Math.Min(1.1, caught));
            c.Line(x, wick + wide * .5, x, y + h * .115, wide + .8, edge, .80 * a);
            c.Line(x, wick + wide * .5, x, y + h * .110, wide, wax, a);
            c.Dot(x, wick - h * .008, Math.Max(.7, h * .024), Fire(0xFF6A20), a);
            c.Line(x, wick - h * .012, x + sway * .5, wick - h * .055 * caught, Math.Max(1.5, h * .064) * Math.Min(1, caught), Fire(0xF08A2A), a);
            c.Line(x, wick - h * .040 * caught, x + sway, wick - h * .105 * caught, Math.Max(.9, h * .032) * Math.Min(1, caught), Fire(0xF7A03A), a);
            c.Dot(x, wick - h * .036 * caught, Math.Max(.7, h * .028) * Math.Min(1, caught), Fire(0xFFEDB0), a);
        }

        // Two spiny leaves of holly and three small berries. Loose parts them.
        static void Berries(EdgeCanvas c, double x, double y, double h, double loose, double a)
        {
            double px = 1 / c.Scale, r = Math.Max(.95 * px, h * .036);
            int edge = Dyed(0x1A6A47), leaf = Dyed(0x2A9A5C), vein = Dyed(0xB4EFB8);
            Halo(c, x, y, h * .160, Dyed(0xFF5A54), .40 * a * (1 - loose));
            for (int side = -1; side <= 1; side += 2)
            {
                // Each leaf reaches out and a little up, and droops as it lets go.
                double lean = -.42 + 1.1 * loose * loose, dx = side * Math.Cos(lean), dy = Math.Sin(lean), nx = -dy, ny = dx, size = h * .172, ox = x + side * h * (.004 + .10 * loose), oy = y - h * .012;
                for (int pass = 0; pass < 2; pass++)
                {
                    int rgb = pass == 0 ? edge : leaf;
                    double more = pass == 0 ? .35 * px : 0;
                    c.Line(ox + dx * size * .16, oy + dy * size * .16, ox + dx * size * .70, oy + dy * size * .70, Math.Max(1.4 * px, size * .30) + more, rgb, a);
                    c.Line(ox, oy, ox + dx * size, oy + dy * size, Math.Max(.7 * px, size * .10) + more, rgb, a);
                    // Spines, in pairs that point to the tip.
                    for (int k = 0; k < 2; k++)
                        for (int s = -1; s <= 1; s += 2)
                        {
                            double f = size * (.26 + .34 * k), far = size * (.34 - .07 * k);
                            c.Line(ox + dx * f, oy + dy * f, ox + dx * (f + size * .16) + s * nx * far, oy + dy * (f + size * .16) + s * ny * far, Math.Max(.6 * px, size * .085) + more, rgb, a);
                        }
                }
                c.Line(ox + dx * size * .1, oy + dy * size * .1, ox + dx * size * .8, oy + dy * size * .8, Math.Max(.5 * px, size * .055), vein, .8 * a);
            }
            for (int k = 0; k < 3; k++)
            {
                double bx = x + (k - 1) * h * (.040 + .20 * loose), by = y + h * ((k == 1 ? .058 : .010) + .30 * loose * loose);
                c.Dot(bx, by, r + .4 * px, Dyed(BerryDeep), .95 * a);
                c.Dot(bx, by, r, Dyed(0xF8364A), a);
                if (Worn.Striped)
                    c.Line(bx - r * .7, by + r * .7, bx + r * .7, by - r * .7, r * .62, 0xF7FAFD, .9 * a);
                c.Dot(bx - r * .32, by - r * .36, r * .36, Dyed(0xFFD9CC), a);
            }
        }

        // Six arms, each a blue stroke for paper with a white heart for the dark.
        // At the size of a full stop there is only room for what matters, so
        // small crystals keep their arms clean and larger ones earn a second pair of twigs.
        internal static void Flakelet(EdgeCanvas c, double x, double y, double size, int seed, double grown, double alpha)
        {
            bool tiny = size * c.Scale < 3.6, fine = size * c.Scale > 12.5;
            if (size * c.Scale < 16)
            {
                // Centre on a pixel and stand upright, where a display is sharpest.
                x = (Math.Floor(x * c.Scale) + .5) / c.Scale;
                y = (Math.Floor(y * c.Scale) + .5) / c.Scale;
            }
            double unit = 1 / c.Scale, stem = Math.Max(1.05 * unit, size * .115), heart = Math.Max(.62 * unit, size * .050);
            double at = (fine ? .50 : .56) + .12 * Seed(seed + 3), reach = (fine ? .34 : .27) + .12 * Seed(seed + 5);
            for (int pass = 0; pass < 2; pass++)
            {
                double w = pass == 0 ? stem : heart, a = alpha * (pass == 0 ? 1 : .95);
                int rgb = pass == 0 ? 0x3585DA : 0xFFFFFF;
                for (int k = 0; k < 6; k++)
                {
                    double turn = k * Tau / 6 + Tau / 4, dx = Math.Cos(turn), dy = Math.Sin(turn), arm = size * grown * (pass == 0 ? 1 : fine ? .66 : .40);
                    c.Line(x, y, x + dx * arm, y + dy * arm, w, rgb, a);
                    if (tiny)
                        continue;
                    for (int n = 0; n < (fine ? 2 : 1); n++)
                    {
                        double p = n == 0 ? at : at - .24, twig = size * reach * (n == 0 ? 1 : .60) * Smooth((grown - p) / .35);
                        if (twig < .4 * unit || pass == 1 && !fine)
                            continue;
                        for (int s = -1; s <= 1; s += 2)
                        {
                            double b = turn + s * Tau / 6;
                            c.Line(x + dx * size * p, y + dy * size * p, x + dx * size * p + Math.Cos(b) * twig, y + dy * size * p + Math.Sin(b) * twig,
                                   w * (fine ? .84 : .66), rgb, a * (fine ? 1 : .86));
                        }
                    }
                }
            }
        }

        // Backspace takes back what the letter left: the lamp goes dark and drops, the
        // gold scatters, the candle is put out, the sprig lets go of its berries and the
        // crystal comes apart into its six arms.
        static void Vanish(EdgeCanvas c, double x, double y, double w, double h, int seed, int kind, double u, double amount, bool quiet)
        {
            double a = amount * Smooth((u + .04) / .10) * (1 - Smooth((u - .30) / .56)), open = 1 - Math.Pow(1 - u, 2.6);
            if (a < .01)
                return;
            // The letter itself goes as a few loose grains.
            for (int k = 0; k < (quiet ? 2 : 5); k++)
            {
                double n = Seed(seed + k * 3), q = Seed(seed + k * 7 + 1), r = Math.Max(.6, h * (.020 + .022 * n));
                double px = x + w * (q - .5) * .8 + h * (.10 + .30 * n) * open, py = y + h * (.30 * (n - .5) - (.10 + .30 * q) * open + .40 * u * u);
                c.Dot(px + r * .2, py + r * .45, r + .3, 0x4A86CC, .62 * a);
                c.Dot(px, py, r, 0xFFFFFF, a);
            }
            // Where the keepsake lay: past the end of the letter, below the line.
            double cx = x - .48 * w + h * .68, cy = y - .54 * h + h * .98;
            if (kind == Kept.Candle)
            {
                if (!quiet)
                    Snuff(c, cx, cy + h * .16, h * .66, seed, u, a);
                return;
            }
            if (kind == Kept.Red || kind == Kept.Green || kind == Kept.Yellow)
            {
                Fairylight(c, cx + h * .08 * u, cy + h * .34 * u * u, h * 1.4, kind, 1 - Smooth(u / .26), .9 * Math.Sin(u * 9) * u, a);
                return;
            }
            if (kind == Kept.Holly)
            {
                Berries(c, cx, cy, h * 1.4, open * .7, a);
                return;
            }
            if (kind == Kept.Gold)
            {
                for (int k = 0; k < (quiet ? 3 : 7); k++)
                {
                    double n = Seed(seed + k * 5 + 40), turn = (k + 1.3 * n) * Tau / 7, push = h * (.02 + (.05 + .34 * Seed(seed + k * 11 + 3)) * open), r = Math.Max(.75, h * (.030 + .024 * n));
                    double px = cx + Math.Cos(turn) * push, py = cy + Math.Sin(turn) * push * .8 + h * .26 * u * u;
                    c.Dot(px, py, r + .4, Dyed(0x8A4E08), .72 * a);
                    c.Dot(px, py, r, Dyed(0xFFBE3E), a);
                }
                return;
            }
            double unit = 1 / c.Scale, stem = Math.Max(1.05 * unit, h * .036), heart = Math.Max(.6 * unit, h * .016);
            for (int k = 0; k < 6; k++)
            {
                double n = Seed(seed * 5 + k * 7), q = Seed(seed * 3 + k * 11);
                double turn = k * Tau / 6 + Tau / 4, spin = turn + (n - .5) * 3.2 * open, push = h * (.04 + (.13 + .17 * q) * open);
                double px = cx + Math.Cos(turn) * push, py = cy + Math.Sin(turn) * push * .82 + h * .26 * u * u;
                double arm = h * (.160 - .04 * open), dx = Math.Cos(spin) * arm, dy = Math.Sin(spin) * arm;
                c.Line(px - dx * .4, py - dy * .4, px + dx, py + dy, stem, 0x3585DA, a);
                for (int s = -1; s <= 1; s += 2)
                {
                    double t = spin + s * Tau / 6, twig = arm * .52;
                    c.Line(px + dx * .3, py + dy * .3, px + dx * .3 + Math.Cos(t) * twig, py + dy * .3 + Math.Sin(t) * twig, stem * .7, 0x3585DA, a * .86);
                }
                c.Line(px - dx * .4, py - dy * .4, px + dx * .3, py + dy * .3, heart, 0xFFFFFF, a);
            }
        }

        // A stub of candle, its last gleam and one curl of smoke.
        static void Snuff(EdgeCanvas c, double x, double foot, double h, int seed, double u, double a)
        {
            double size = h * .33, top = foot - size * 1.72, lit = 1 - Smooth(u / .24), ember = 1 - Smooth((u - .20) / .40);
            c.Dot(x, top - h * .08, h * .34, Fire(Amber), .50 * a * lit);
            // A brown edge, so that pale wax still has a shape on paper.
            c.Line(x, foot - size * .30, x, top + size * .22, size * .60 + 1.1 / c.Scale, Mix(Dyed(0xA8743F), Dyed(Berry), .7 * Worn.Frost), (.42 + .40 * Worn.Frost) * a);
            Stamp(c, Wax.Candle, x, foot - size, size, 0, a);
            Smoke(c, x, top - h * .05, h * .74, .16, -.985, u, seed, a * .85);
            c.Line(x, top - h * .05, x, top - h * .16 * lit, h * .075 * lit, Fire(0xF08A2A), a * lit);
            c.Dot(x, top - h * .07, h * .055 * lit, Fire(0xFFF3C4), a * lit);
            c.Dot(x, top - h * .03, Math.Max(.6, h * .028), Fire(0xFF7A2C), a * ember);
        }
    }
}
