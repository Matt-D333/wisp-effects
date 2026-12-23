// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;

namespace WispDesktop
{
    // Blown glass and polished brass. One small room is reflected in all of it:
    // a paned window high on the left, a row of candles and snow light below.
    internal static partial class Yule
    {
        internal enum Bauble { Ruby, Gilt, Fir, Clear, Frosted }

        internal static class Glass
        {
            internal static readonly Sprite[] Baubles = {
                Bake(128, 1.34, (x, y) => Ball(Bauble.Ruby, x, y)), Bake(128, 1.34, (x, y) => Ball(Bauble.Gilt, x, y)),
                Bake(128, 1.34, (x, y) => Ball(Bauble.Fir, x, y)), Bake(128, 1.34, (x, y) => Ball(Bauble.Clear, x, y)),
                Bake(128, 1.34, (x, y) => Ball(Bauble.Frosted, x, y))
            };
            internal static readonly Sprite Bell = Bake(128, 1.12, BellShape);
            internal static readonly Sprite Star = Bake(160, 1.04, StarShape);
            internal static readonly Sprite Bulb = Bake(48, 1.7, BulbShape), Fairy = Bake(64, 1.4, FairyShape);
            internal static readonly Sprite Holly = Bake(96, 1.06, HollyShape);
        }

        static double Lobe(double d, double w) { d /= w; return Math.Exp(-d * d); }

        // The room, seen in a mirror. X right, Y down, Z towards the viewer.
        static Tone Room(double x, double y, double z)
        {
            double up = -y;
            var t = new Tone(.06, .045, .07).To(new Tone(.17, .10, .09), .5 + .5 * x);
            t = t.To(new Tone(.10, .13, .22), Unit(up * 1.1));
            // Snow light on the sill.
            t = t.Plus(new Tone(.42, .50, .62), Smooth((y - .18) / .55) * (.55 + .45 * z));
            // Candles near the horizon.
            double turn = Math.Atan2(x, z);
            for (int i = 0; i < 6; i++)
            {
                double a = -2.4 + i * .93 + .2 * Math.Sin(i * 5.1), h = -.05 + .07 * Math.Sin(i * 2.7);
                double d = (turn - a) * .9, e = y - h;
                double f = Lobe(d, .10) * Lobe(e, .10 + (e < 0 ? .06 : 0));
                t = t.Plus(new Tone(1.7, 1.12, .52), f);
                t = t.Plus(new Tone(.55, .30, .11), Lobe(d, .34) * Lobe(e, .28) * .5);
            }
            // The window, with its glazing bars and a slight arch.
            double wx = (x + .52) / .30, wy = (y + .60 + .05 * wx * wx) / .27;
            double pane = Smooth((1 - Math.Abs(wx)) * 7) * Smooth((1 - Math.Abs(wy)) * 7);
            pane *= Smooth((Math.Abs(wx) - .05) * 14) * Smooth((Math.Abs(wy + .1) - .05) * 14);
            if (z > -.4)
                t = t.Plus(new Tone(1.25, 1.42, 1.62), pane);
            return t;
        }

        static Tone Metal(double nx, double ny, double nz, Tone tint, double rough)
        {
            var r = Room(2 * nz * nx, 2 * nz * ny, 2 * nz * nz - 1);
            double key = Unit(-.48 * nx - .62 * ny + .62 * nz);
            var body = tint.Lit(.20 + .62 * key * key);
            body = body.Plus(new Tone(tint.R * r.R, tint.G * r.G, tint.B * r.B), 1.15 - .5 * rough);
            return body.Plus(new Tone(1, .95, .84), Math.Pow(key, 26) * (.9 - .5 * rough));
        }

        static Tone Ball(Bauble kind, double x, double y)
        {
            double d = Math.Sqrt(x * x + y * y);
            var cap = Cap(x, y);
            if (d >= 1)
                return cap;
            double z = Math.Sqrt(1 - d * d), edge = 1 - z;
            double cover = Unit((1 - d) * 60);
            var see = Room(2 * z * x, 2 * z * y, 2 * z * z - 1);
            double fresnel = .10 + .90 * edge * edge * edge;
            // Light enters at the window and gathers on the far wall of the glass.
            double far = Unit((.58 * x + .74 * y - .10) / .90);
            double caustic = far * far * Smooth(edge * 5.2 + .1) * (1 - .55 * Smooth((d - .86) * 9));
            // Tip the painted pattern so the bands run round a real ball.
            double ty = y * .955 + z * .295, tz = z * .955 - y * .295;
            double lat = Math.Asin(Math.Max(-1, Math.Min(1, ty))), lon = Math.Atan2(x, tz) + .35;
            Tone t;
            if (kind == Bauble.Ruby || kind == Bauble.Fir)
            {
                bool red = kind == Bauble.Ruby;
                var deep = red ? Tone.Of(0x4A0312) : Tone.Of(0x03281D);
                var body = red ? Tone.Of(0xC4122C) : Tone.Of(0x0E6B45);
                var hot = red ? Tone.Of(0xFF6A4E) : Tone.Of(0x7FE09A);
                t = deep.To(body, .22 + .60 * z * z + .28 * Unit(-.4 * x - .6 * y));
                t = t.To(hot, caustic * .95);
                double foil = red ? Filigree(lat, lon) : Starred(lat, lon);
                t = t.To(Metal(x, y, z, Tone.Of(0xF2C062), .4), foil * .92);
                t = t.Plus(see, fresnel * .95 + .20);
            }
            else if (kind == Bauble.Gilt)
            {
                double cut = Flutes(lat, lon);
                double nx = x + cut * .20 * Math.Cos(lon * 9), nz = Math.Sqrt(Math.Max(.01, 1 - Math.Min(.99, nx * nx + y * y)));
                t = Metal(nx, y, nz, Tone.Of(0xEDB04C), .25);
                t = t.To(Tone.Of(0x6B3A0C), .55 * edge * edge + .38 * Math.Abs(cut) * (1 - z) + .12 * Math.Abs(cut));
                double band = Lobe(Math.Abs(lat) - .36, .035);
                t = t.To(Tone.Of(0xFFF1CB), band * .75);
            }
            else if (kind == Bauble.Clear)
            {
                // A tree in a drift, behind thin glass.
                double floor = .42 + .05 * Math.Sin(x * 5);
                t = Tone.Of(0x5E86B4, .20 + .26 * edge);
                t = t.Under(Tone.Of(0xF3F8FD, Smooth((y - floor) * 14) * .95));
                double row = Unit((y + .56) / 1.0), saw = Math.Abs(((row * 3.6) % 1) - .0);
                double tree = Math.Abs(x) - (.06 + .36 * row * (.62 + .38 * saw));
                if (y > -.56 && y < floor)
                    t = t.Under(Tone.Of(Mix(Fir, 0xDDEFF2, .75 * Smooth((saw < .3 ? .3 - saw : 0) * 5)), Unit(-tree * 34)));
                t = t.Under(Tone.Of(0xFFFFFF, caustic * .85));
                double a = Math.Max(t.A, Unit(fresnel * 1.1));
                t = t.Plus(see, fresnel * .9 + .16);
                t.A = Math.Max(a, Unit((see.R + see.G + see.B) * .22));
                t = t.To(Tone.Of(0x7F9EC6, 1), Smooth((d - .90) * 12) * .62);
            }
            else
            {
                // Frosted glass keeps a soft light and a clear, etched star.
                var body = Tone.Of(0xC5DAEC).To(Tone.Of(0x5B7FAA), edge * 1.1);
                t = body.Lit(.72 + .42 * Unit(-.45 * x - .6 * y + .4 * z));
                double six = Math.Abs((((Math.Atan2(y + .02, x) / (Tau / 6)) % 1) + 1) % 1 - .5) * 2, rr = d / .74;
                double flake = Unit((.075 - Math.Abs((1 - six) * rr * .52)) * 30) * Unit((1 - rr) * 14);
                for (int k = 1; k < 4; k++)
                    flake = Math.Max(flake, Unit((.05 - Math.Abs((1 - six) * rr * .52 - (rr - k * .23) * 1.1)) * 26) *
                                            Unit((rr - k * .23) * 40) * Unit((k * .23 + .17 - rr) * 40));
                t = t.To(Tone.Of(0xFFFFFF), flake * .85);
                t = t.To(Tone.Of(0xFFD9A0), caustic * .55);
                t = t.Plus(see, fresnel * .5);
            }
            if (kind != Bauble.Clear)
                t = t.Lit(1 - .42 * Smooth((d - .88) * 8.2));
            t.A *= cover;
            return cap.Under(t);
        }

        static double Filigree(double lat, double lon)
        {
            double a = Math.Abs(lat), f = Unit((.026 - Math.Abs(a - .44)) * 60) + Unit((.014 - Math.Abs(a - .53)) * 70);
            double p = ((lon / (Tau / 14) % 1) + 1) % 1 - .5;
            // Lozenges between the bands, each with a bead at its waist.
            double loz = Math.Abs(p) * 2 + a / .36;
            f += Unit((.09 - Math.Abs(loz - .92)) * 22) * (a < .40 ? 1 : 0);
            f += Unit((.17 - Math.Sqrt(p * p * 5 + lat * lat * 13)) * 16);
            f += Unit((.10 - Math.Sqrt((Math.Abs(p) - .5) * (Math.Abs(p) - .5) * 5 + (a - .66) * (a - .66) * 13)) * 18);
            return Unit(f);
        }

        static double Starred(double lat, double lon)
        {
            double row = Math.Floor((lat + 1.6) / .46), v = (lat + 1.6) / .46 - row - .5;
            double n = 11, p = lon / (Tau / n) + .5 * (row % 2);
            p = (p - Math.Floor(p) - .5) * Tau / n * Math.Cos(lat) / .46;
            double arm = Math.Abs(p) * Math.Abs(v) * 90 + (p * p + v * v) * 22;
            return Unit((1.05 - arm) * 1.6) * (row == 3 ? 1 : .8) + Unit((.018 - Math.Abs(Math.Abs(lat) - .92)) * 60) * .8;
        }

        static double Flutes(double lat, double lon)
        {
            double a = Math.Abs(lat);
            if (a > .36)
                return .55 * Math.Sin(lon * 18 + lat * 9);
            double p = ((lon / (Tau / 16) % 1) + 1) % 1 - .5;
            return 1.2 * Math.Sin(12 * (Math.Abs(p) + a * 1.1));
        }

        // The crown the ball hangs from, and its ring.
        static Tone Cap(double x, double y)
        {
            double ring = Math.Abs(Math.Sqrt(x * x + (y + 1.21) * (y + 1.21)) - .085) - .024;
            double body = Math.Max(Math.Abs(x) - .20 - .03 * Math.Cos((y + 1.1) * 40), Math.Abs(y + 1.045) - .10);
            double a = Unit(-ring * 50);
            var t = Tone.Of(0xFFE1A0, a).Lit(.7 + .5 * Unit(-x * 6));
            double b = Unit(-body * 50), nx = Math.Max(-.98, Math.Min(.98, x / .23));
            var metal = Metal(nx, -.1, Math.Sqrt(1 - nx * nx), Tone.Of(0xE9B254), .2);
            metal = metal.Lit(.82 + .30 * Math.Sin(x * 75));
            metal.A = b;
            return t.Under(metal);
        }

        static Tone BellShape(double x, double y)
        {
            double top = -.72, lip = .62, t = (y - top) / (lip - top);
            var bell = new Tone();
            // Clapper and dark mouth, seen a little from below.
            double mouth = x * x / (.80 * .80) + (y - lip) * (y - lip) / (.15 * .15);
            if (mouth < 1)
            {
                bell = Tone.Of(0x3A1C08, Unit((1 - mouth) * 12)).To(Tone.Of(0xB8792A), Unit((mouth - .72) * 3));
                bell.A = Unit((1 - mouth) * 12);
            }
            double q = (x * x + (y - lip - .16) * (y - lip - .16)) / (.13 * .13);
            if (q < 1)
            {
                double n = Math.Sqrt(1 - q);
                var ball = Metal(x / .13, (y - lip - .16) / .13, n, Tone.Of(0xD99B3D), .2);
                ball.A = Unit((1 - q) * 6);
                bell = bell.Under(ball);
            }
            if (t > 0 && t < 1.12)
            {
                double sag = .15 * Math.Sqrt(Math.Max(0, 1 - x * x / (.82 * .82)));
                double u = Math.Min(1, (y - sag * t * .9 - top) / (lip - top - 0.0));
                if (u > 0 && y < lip - sag * .55)
                {
                    double r = .60 * Math.Pow(Math.Max(.0001, t), .46) + .235 * Math.Pow(t, 7);
                    double s = x / r;
                    if (Math.Abs(s) < 1)
                    {
                        double slope = .28 / Math.Sqrt(Math.Max(.05, t)) + 1.5 * Math.Pow(t, 6);
                        double nz = Math.Sqrt(1 - s * s), ny = -.55 * slope / Math.Sqrt(1 + slope * slope);
                        double groove = Lobe(u - .56, .018) + Lobe(u - .64, .018) + Lobe(u - .90, .022);
                        ny += .5 * (Lobe(u - .575, .018) - Lobe(u - .545, .018));
                        double k = 1 / Math.Sqrt(s * s + nz * nz + ny * ny);
                        var brass = Metal(s * k, ny * k, nz * k, Tone.Of(0xE6A943), .12);
                        brass = brass.Lit(1 - .45 * groove - .30 * Math.Pow(Math.Abs(s), 6));
                        brass.A = Unit((1 - Math.Abs(s)) * r * 60) * Unit(t * 60);
                        bell = bell.Under(brass);
                    }
                }
            }
            double loop = Math.Abs(Math.Sqrt(x * x + (y + .84) * (y + .84)) - .12) - .042;
            var hoop = Tone.Of(0xEFC069, Unit(-loop * 40)).Lit(.75 + .4 * Unit(-x * 5 - (y + .84) * 3));
            return bell.Under(hoop);
        }

        // Eight cut points. Each is a pair of flat planes that meet on a ridge.
        static Tone StarShape(double x, double y)
        {
            var back = Points(x, y, .66, .20, Tau / 8, .88);
            var front = Points(x, y, 1, .235, 0, 1);
            double d = Math.Sqrt(x * x + y * y);
            var t = back.Under(front);
            if (d < .16)
            {
                double z = Math.Sqrt(1 - d * d / .0256);
                var boss = Metal(x / .16, y / .16, z, Tone.Of(0xFFD98C), .2).Plus(new Tone(1, .9, .7), .25);
                boss.A = Unit((.16 - d) * 60);
                t = t.Under(boss);
            }
            return t;
        }

        static Tone Points(double x, double y, double reach, double waist, double turn, double lit)
        {
            double a = Math.Atan2(y, x) - turn, r = Math.Sqrt(x * x + y * y);
            double s = a / (Tau / 4);
            s = (s - Math.Floor(s + .5)) * Tau / 4;
            double u = r * Math.Cos(s), v = r * Math.Sin(s);
            // Vertical points are longer, so the star stands up.
            double arm = Math.Floor(a / (Tau / 4) + .5) * Tau / 4 + turn;
            double longest = reach * (.80 + .20 * Math.Abs(Math.Sin(arm)));
            double wx = waist * .7071, line = (Math.Abs(v) - wx * (1 - (u - wx) / (longest - wx)));
            double cover = Unit(-line * 70) * (u > 0 ? 1 : 0);
            if (cover <= 0)
                return new Tone();
            double side = v < 0 ? -1 : 1, nx = .30, ny = side * .74, nz = .60;
            double ca = Math.Cos(arm), sa = Math.Sin(arm);
            double gx = nx * ca - ny * sa, gy = nx * sa + ny * ca;
            double key = Unit(-.5 * gx - .68 * gy + .5 * nz);
            var t = Tone.Of(0x8A4C10).To(Tone.Of(0xF2B94E), .10 + 1.05 * key).To(Tone.Of(0xFFF6DB), Math.Pow(key, 3) * 1.1);
            // Reflections slide across each plane from the waist to the tip.
            t = t.Plus(new Tone(.9, .75, .45), Lobe(u / longest - .38 - .22 * key, .10) * .5 * key);
            t = t.To(Tone.Of(0xFFF9E8), Unit((.013 - Math.Abs(v)) * 70) * .85);
            t = t.To(Tone.Of(0x9C5A16), Unit((.022 + line) * 45) * .55);
            t = t.Lit(lit);
            t.A = cover;
            return t;
        }

        static Tone BulbShape(double x, double y)
        {
            // Pear glass below a brass cap, with the filament doing the work.
            double wide = .78 * Math.Sqrt(Unit(1 - (y - .22) * (y - .22) / 1.10)) * (.72 + .28 * Smooth((y + .9) * 1.2));
            double body = Unit((wide - Math.Abs(x)) * 14) * (y > -.80 ? 1 : 0);
            double hot = Lobe(Math.Sqrt(x * x * 1.7 + (y - .15) * (y - .15)), .40);
            var t = Tone.Of(0xC65E12).To(Tone.Of(0xFFB04A), .35 + hot).To(Tone.Of(0xFFFBEA), hot * 1.25);
            t = t.To(Tone.Of(0xFFF3D6), Lobe(x + .34, .10) * Lobe(y + .05, .26) * .9);
            t.A = body;
            double cap = Math.Max(Math.Abs(x) - .34, Math.Abs(y + .98) - .27);
            var metal = Tone.Of(0x6B4A1C).To(Tone.Of(0xE7BE6C), Lobe(x + .10, .13));
            metal.A = Unit(-cap * 14);
            return t.Under(metal);
        }

        // The fairy light that the letters leave: a slim glass flame drawn out to a point, with
        // an amber rim that holds on white, in a brass cap.
        static Tone FairyShape(double x, double y)
        {
            double v = Unit((y + .60) / 1.78), wide = .50 * Math.Sqrt(Unit(v * 7)) * Math.Pow(1 - v, .70);
            double inside = wide - Math.Abs(x), hot = Lobe(Math.Sqrt(x * x * 2.6 + (y + .02) * (y + .02) * .8), .42);
            var t = Tone.Of(0xB4660C).To(Tone.Of(0xFFB626), Smooth(inside * 7)).To(Tone.Of(0xFFFBE8), hot * 1.2 * Smooth(inside * 9));
            t.A = y > -.62 ? Unit(inside * 16 + .5) : 0;
            double cap = Math.Max(Math.Abs(x) - .30, Math.Abs(y + .80) - .24);
            var brass = Tone.Of(0x50330E).To(Tone.Of(0xE8B84E), Lobe(x + .06, .17));
            brass.A = Unit(-cap * 16);
            return t.Under(brass);
        }

        // Three berries on two leaves. The leaf shines because it is waxed.
        static Tone HollyShape(double x, double y)
        {
            var t = Leaf(x, y, -.06, .22, -2.62, .98).Under(Leaf(x, y, .06, .22, -.50, .98));
            t = t.Under(Fruit(x, y, -.16, .26, .205)).Under(Fruit(x, y, .20, .31, .195)).Under(Fruit(x, y, .03, .55, .20));
            return t;
        }

        static Tone Fruit(double x, double y, double cx, double cy, double r)
        {
            double u = (x - cx) / r, v = (y - cy) / r, d = u * u + v * v;
            if (d >= 1)
                return new Tone();
            double z = Math.Sqrt(1 - d);
            var t = Tone.Of(0x4C0410).To(Tone.Of(0xD41C32), .15 + .95 * Unit(-.35 * u - .5 * v + .62 * z));
            t = t.To(Tone.Of(0xFF9A7E), Unit(.6 * u + .7 * v - .25) * (1 - z) * .9);
            t = t.To(Tone.Of(0xFFFFFF), Lobe(u + .36, .15) * Lobe(v + .42, .13));
            double dot = Lobe(u - .30, .11) * Lobe(v - .42, .09);
            t = t.To(Tone.Of(0x2A0208), dot * .8);
            t.A = Unit((1 - Math.Sqrt(d)) * 18);
            return t;
        }

        static Tone Leaf(double x, double y, double bx, double by, double turn, double length)
        {
            double co = Math.Cos(turn), si = Math.Sin(turn);
            double u = ((x - bx) * co + (y - by) * si) / length, v = ((y - by) * co - (x - bx) * si) / length;
            v += .10 * Math.Sin(u * 3);
            if (u <= 0 || u >= 1)
                return new Tone();
            // Scalloped between spines, as holly is.
            double tooth = u * 4.2 % 1, bay = Math.Abs(Math.Sin(tooth * Math.PI));
            double wide = .30 * Math.Pow(Math.Sin(Math.PI * Math.Pow(u, .85)), .8) * (1.12 - .42 * bay);
            double cover = Unit((wide - Math.Abs(v)) * 40);
            if (cover <= 0)
                return new Tone();
            double vein = Lobe(v, .013) + .55 * Lobe(Math.Abs(((u * 7 - Math.Abs(v) * 9) % 1 + 1) % 1 - .5), .07);
            double gloss = Lobe(v / Math.Max(.05, wide) + .42, .22) * Smooth(u * 5) * Smooth((1 - u) * 4);
            var t = Tone.Of(0x062A1D).To(Tone.Of(0x1D7347), .35 + .55 * (v < 0 ? 1 : .35));
            t = t.To(Tone.Of(0xBFE8CB), gloss * .72).To(Tone.Of(0x79BE84), vein * .5);
            t = t.To(Tone.Of(0xD6E7B0), Unit((Math.Abs(v) - wide + .022) * 40) * .45);
            t.A = cover;
            return t;
        }
    }
}
