// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Runtime.CompilerServices;

namespace WispDesktop
{
    // One garland goes right round the screen. It starts as a few lamps under the
    // star. Two tips run out along the top, turn the corners, go down the sides and
    // meet at the middle candles. Energy decides how much of it there is.
    // Phase alone moves it, so a change of pace can never rewind the lights.
    internal static partial class Yule
    {
        // Everything an edge needs to know about its own shape. A small value
        // type: workers copy it and nothing is allocated for a frame.
        internal partial struct Scene
        {
            internal EdgeCanvas C;
            internal Kit Kit;
            internal Garland Cloth;
            internal int Side, Swags;
            internal bool Flat, Quiet;
            internal double Scale, Length, Half, Corner, Q, T, Show, Front, Full, Pitch, Bend, Bank;
            // Where this edge takes the garland up, and how much of it there is up to the next.
            double First, Leg;
            internal double U, Power;
            // Set only during a release. Line is how far the star has come down the
            // screen, and Peak is the brightest instant.
            internal double Line, Peak, Hop;
            internal Dye Dye;
            double lift, sweep, ends, open, parting, drift, need, deep;
            // The bough that was asked about last: its ends, its middle, and when and how it falls.
            bool known, farHeld;
            internal double gather;
            internal bool falls, early, chased, Rope, Small;
            double torn0, torn1;
            internal int own;
            internal double from, to, middle, when, life;
            internal double UpX, UpY;

            internal const double Rest = 11, Cable = 110, Taper = .45;
            // How much of a charge keeps the tips by the star, brings them round the top corners, to
            // the foot of the sides and to each other, and how fast they go round a corner.
            const double Leaves = .16, Turned = .28, Fell = .44, Met = .57, Pace = 5500;

            internal Scene(EdgeCanvas c) : this()
            {
                C = c;
                Side = c.Side;
                Flat = (Side & 1) == 0;
                Quiet = c.Quiet;
                Scale = c.Scale;
                Length = c.Length;
                Half = Length * .5;
                Dye = Worn;
                Kit = Kit.For(Scale);
                if (Kit == null)
                    return;
                Cloth = Dye.Of(Kit.Swag[Side == 0 ? 0 : Side == 2 ? 2 : 1]);
                Corner = Math.Min(c.Height, Kit.Turn(Scale)) / Scale;
                Q = c.Energy;
                T = c.Phase * (Quiet ? .35 : 1);
                U = Math.Max(0, c.Release);
                Power = Smooth((Q - .30) / .62) * (Quiet ? .18 : 1);
                // The shared ramp would fade the sides in as a whole. Here the garland comes down
                // them from the top, as bright as the edge that it comes from.
                Show = Smooth(Q / .085) * (Quiet ? .54 : 1);
                // In quiet mode nothing falls and nothing flies. The lamps go out from the middle,
                // and the garland fades once, where it hangs.
                if (Quiet && U > 0)
                    Show *= 1 - Smooth((U - .03) / .36);
                else if (Flat && U > 0)
                {
                    // As the snow lifts, several layers can pass over the same
                    // piece of paper. Let the light settle before they cross.
                    Show *= 1 - .33 * Smooth((U - .018) / .17);
                }
                Bend = (Corner - Rest) * Math.PI / 2;
                First = Side == 2 ? Corner - Bend : 0;
                Leg = Side == 0 ? Half - Corner + Bend : Flat ? Half - First : Length;
                Front = Tip();
                // The slim runner comes first. Behind the tips it fills out in the same order,
                // from the star to the middle candles.
                Full = (3 + Taper) * Unit((Q - .28) / .52);
                Bank = Smooth((Q - .28) / .54);
                double span = Math.Max(60, Length - 2 * Corner);
                Swags = 2 * Math.Max(1, (int)Math.Round(span / 486));
                Pitch = span / Swags;
                double a = Side * Math.PI / 2;
                UpX = -Math.Sin(a);
                UpY = -Math.Cos(a);
                if (U > 0)
                    Rise();
            }

            // Four corners, counted clockwise. A garland and its lamps keep the
            // same numbers when they pass from one strip to the next.
            internal int CornerId(bool far) { return (Side + (far ? 1 : 0)) & 3; }

            // How far the tip has come along this edge. An edge does not know how long the others
            // are, so each has its own part of the charge. Near a corner the pace is the same on both
            // sides of it, and the two strips agree about a tip that is on its way round.
            double Tip()
            {
                double start = Side == 0 ? Leaves : Flat ? Fell : Turned, end = Side == 0 ? Turned : Flat ? Met : Fell;
                if (Q >= end)
                    return First + Leg + Pace * (Q - end);
                if (Side == 0)
                {
                    // A few words stay in a short piece by the star. It comes and goes with every quick
                    // Enter, and further out each of those would be one more flicker.
                    double near = Math.Min(260, Leg * .5), mean = near / Leaves;
                    return Q < Leaves ? Glide(Q / Leaves, near, mean, 4 * mean, .4 * mean)
                        : near + Glide((Q - start) / (end - start), Leg - near, (Leg - near) / (end - start), .4 * mean, Pace);
                }
                double begun = Math.Min(200, Leg * .5), ready = begun / Pace;
                return Q < start + ready ? First + Pace * (Q - start)
                    : First + begun + Glide((Q - start - ready) / (end - start - ready), Leg - begun, (Leg - begun) / (end - start - ready), Pace, Pace);
            }

            // Part of the way, from one pace to another. It never turns back, whatever the two are.
            static double Glide(double t, double way, double mean, double first, double last)
            {
                double e = t * (1 - t);
                return way * (mean * t * t + first * e) / (mean + (first + last - 2 * mean) * e);
            }

            // Nothing has reached this edge yet.
            internal bool Empty { get { return Front <= First; } }

            // How far the garland has run along this edge when it gets here: from the star along the
            // top, from the upper end of a side, and from the corners along the bottom.
            internal double Along(double x)
            {
                return Side == 0 ? Half - Math.Min(x, Length - x) : Flat ? Math.Min(x, Length - x) : Side == 1 ? x : Length - x;
            }

            // The same for a place on the cloth, counted from where the arc at this corner ends.
            internal double Laid(double t, bool far)
            {
                double d = Flat ? t + Corner : -Bend - t;
                return Along(far ? Length - d : d);
            }

            internal double Growth(double along)
            {
                // Two halves meet in the middle. Keep the join slim, beneath its ornament.
                double join = Side == 0 ? along : Math.Abs(Half - along);
                return Smooth((Front - along) / Cable) * (.26 + .86 * Fullness(along) * (join > 15 ? 1 : .09 + .91 * Smooth(join / 15)));
            }

            // From the slim runner to the full pine. It runs on across the corners unbroken.
            internal double Fullness(double along)
            {
                return Smooth((Full - (Side == 0 ? 0 : Flat ? 2 : 1) - (along - First) / Leg) / Taper);
            }

            internal double Hook(int k)
            {
                double x = Corner + k * Pitch;
                if (k > 0 && k < Swags && k != Swags / 2)
                    x += (Seed(k * 37 + Side * 5 + 3) - .5) * Pitch * .17;
                return x;
            }

            // Depth of the cable at a distance along the edge.
            internal double Cable0(double x) { return gather <= 0 ? Slung(x) : Slung(x) + Gathered(x); }

            double Slung(double x)
            {
                double d = Math.Min(x, Length - x);
                if (Side == 0)
                {
                    if (d <= Corner)
                        return Rest;
                    int k = Math.Min(Swags - 1, Math.Max(0, (int)((x - Corner) / Pitch)));
                    double a = Hook(k), b = Hook(k + 1);
                    if (x < a && k > 0)
                    {
                        b = a;
                        a = Hook(--k);
                    }
                    else if (x > b && k + 1 < Swags)
                    {
                        a = b;
                        b = Hook(++k + 1);
                    }
                    double f = Unit((x - a) / (b - a)), slack = (10.5 + 4 * Seed(k * 11 + 7)) * Math.Min(1, Pitch / 190);
                    double sway = (.9 * Math.Sin(T * .55 + k * 2.1) + .5 * Math.Sin(T * .87 + x * .021)) * (Quiet ? .4 : 1);
                    return Rest + (slack + sway) * 4 * f * (1 - f);
                }
                double ends = Smooth((d - (Flat ? Corner : 0)) / 60);
                if (Side == 2)
                    return Rest + ends * (3.4 + 2.2 * Math.Sin(x * .0173 + 1) + 1.4 * Math.Sin(x * .041) + 3 * Bank);
                return Rest + ends * (2.2 + 2.6 * Math.Sin(x * .0195 + Side) + (Quiet ? .3 : .8) * Math.Sin(T * .6 + x * .017));
            }

            // Surface of the snow along the bottom of the screen.
            internal double Drift(double x)
            {
                return Banks.Height(x) * Bank * Smooth((Front - Along(x)) / 210);
            }

            // Lamps warm up slowly behind the growing tip. Then a slow warmth travels along
            // them, one wave outwards and a longer one back, so that no two passes are alike.
            // Each lamp breathes a little on its own as well.
            internal double Lamp(int i, double t, double along)
            {
                double on = Smooth((Front - along - 40) / 50);
                if (on <= 0)
                    return 0;
                int id = i * 23 + 5;
                double own = Math.Sin(T * (.55 + .65 * Seed(id)) + Tau * Seed(id + 1));
                double wave = .5 + .5 * Math.Cos(T * 1.50 + t * .0127 + 1.1 * Math.Sin(t * .0043 + T * .21)), back = .5 + .5 * Math.Cos(T * .93 - t * .0071 + 2);
                double glow = .47 + .13 * own + (Quiet ? .10 : .56) * wave * wave * (.45 + .55 * back);
                return on * glow * (.62 + .38 * Q);
            }
        }

        // Wind-blown snow, long hollows with short ripples, tabled every half unit.
        static class Banks
        {
            const int Count = 16384;
            static readonly float[] shape = Make();
            // Snow from the crest down, in 28ths of a unit, for each slope of the surface.
            internal const int Steps = 28, Deep = 256, Lights = 33;
            internal static readonly int[] Shade = Shadow();

            static int[] Shadow()
            {
                var data = new int[Lights * Deep];
                for (int k = 0; k < data.Length; k++)
                {
                    double lit = k / Deep / (Lights - 1.0), under = (k % Deep + .5) / Steps, depth = Unit(under / 9);
                    int rgb = Mix(0xF9FCFF, 0x9DBBDA, depth * (.86 - .3 * lit) + .30 * (1 - lit));
                    data[k] = EdgeCanvas.Tint(Mix(rgb, 0xFFFFFF, Unit(1 - under / 1.5) * .85), (int)(255 * (.97 - .16 * depth)));
                }
                return data;
            }

            static float[] Make()
            {
                var data = new float[Count + 1];
                for (int i = 0; i < data.Length; i++)
                {
                    double x = i * .5, swell = Noise(x * .0092 + 3, 71), ripple = Noise(x * .037, 72);
                    data[i] = (float)(1.6 + 12.5 * Math.Pow(swell, 1.7) + 3.6 * ripple * ripple + .7 * Noise(x * .17, 73));
                }
                return data;
            }

            internal static double Height(double x)
            {
                x = Math.Max(0, x * 2);
                int i = (int)x;
                double f = x - i;
                i &= Count - 1;
                return shape[i] * (1 - f) + shape[i + 1] * f;
            }
        }

        [ThreadStatic] static int[] powers;

        internal static void Garlands(EdgeCanvas c)
        {
            if (c.Release <= 0)
                Decorate(c);
            else
            {
                // The other workers dress for the same room.
                var dye = worn;
                c.Columns(0, c.Width, (a, b) => {
                    Wear(dye);
                    Decorate(c.Clip(a, b));
                });
            }
        }

        // Every brush below keeps to the columns between First and Last. The
        // picture is the same however many workers share it.
        static void Decorate(EdgeCanvas c)
        {
            var s = new Scene(c);
            double live = s.Show;
            if (live < .004 || s.Kit == null || s.Empty)
                return;
            if (s.U > 0)
                Backlight(ref s, live);
            Frost(ref s, live);
            Flurry(ref s, live * (1 - Smooth((s.U - .55) / .35)));
            if (s.Flat)
                Turn(ref s, live);
            Runs(ref s, live);
            if (s.Side == 2)
                Snowbank(ref s, live);
            // Two garlands meet in the middle of the top and bottom edge. A sprig is wired over
            // the place, as a florist would do it. While the garland is slim the bare wire passes.
            double bound = s.Flat && s.U < .06 ? s.Growth(s.Along(s.Half - 17)) : 0;
            if (bound > .55)
                Bough(ref s, 2176 + 137, 1, bound, s.Half, s.Cable0(s.Half), 26, 0, live * Smooth((bound - .55) / .25) * (1 - Smooth(s.U / .06)));
            Lamps(ref s, live);
            if (s.U > 0 && s.U < .86 && !s.Quiet && !s.Small)
                Beads(ref s, live);
            Trim(ref s, live);
            if (s.U > 0 && !s.Quiet)
                Cascade(ref s);
        }

        // Straight lengths of garland. Texture columns and screen columns match
        // one to one, so the needles stay as sharp as they were drawn.
        static void Runs(ref Scene s, double live)
        {
            var c = s.C;
            var cloth = s.Cloth;
            double start = s.Flat ? s.Corner : 0;
            int from = (int)Math.Ceiling(start * c.Scale - .5), to = c.Width - from;
            int a = Math.Max(from, c.First), b = Math.Min(to, c.Last + 1);
            int rows = cloth.Rows, mid = cloth.Middle;
            int lampA = int.MinValue, lampB = int.MinValue;
            double powerA = 0, powerB = 0;
            // The cable is smooth, so measure it at fixed posts and join them.
            const int Post = 8;
            bool still = s.Side == 2 && c.Scale >= 1.75;
            int post = a / Post;
            double y0 = s.Cable0(post * Post / c.Scale), y1 = s.Cable0((post + 1) * Post / c.Scale);
            for (int i = a; i < b; i++)
            {
                if (i / Post != post)
                {
                    post++;
                    y0 = y1;
                    y1 = s.Cable0((post + 1) * Post / c.Scale);
                }
                double x = (i + .5) / c.Scale, sunk = s.Whole(x);
                if (s.Rope)
                {
                    sunk *= s.Sunk(x);
                    x = s.From(x);
                    if (x < 0 || x > s.Length)
                        continue;
                }
                bool far = x > s.Half;
                double d = far ? s.Length - x : x, along = s.Along(x);
                // The snow goes first, then the needles, tips before twigs.
                double left = s.Pine(x), shaken = left * left;
                double grown = s.Growth(along) * left * s.Loosen(x) * sunk;
                if (grown < .04)
                    continue;
                double t = s.Flat ? d - s.Corner : -s.Bend - d;
                int corner = s.CornerId(far);
                double shifted = t + 2176 + corner * 271;
                int texel = (int)Math.Floor(shifted * cloth.Scale) % cloth.Width;
                // The two lamps this column stands between.
                int k = (int)(shifted / Garland.Period) * Garland.LampCount + cloth.LampOf[texel];
                if (k != lampA)
                {
                    lampA = k;
                    powerA = s.LampPower(k, corner);
                }
                if (k + 1 != lampB)
                {
                    lampB = k + 1;
                    powerB = s.LampPower(k + 1, corner);
                }
                double y = y0 + (y1 - y0) * (i + .5 - post * Post) / Post;
                // The bottom length never sways. On a dense screen whole pixels will do.
                if (still)
                    y = Math.Floor(y * c.Scale + .5) / c.Scale;
                Column(c, cloth, texel, i, y, grown, live * Math.Min(1, left * 1.6) * (s.Flat ? 1 : s.Part(d)), s.Bank * shaken,
                       Math.Min(Pools.Most, (int)(256 * powerA * left)), Math.Min(Pools.Most, (int)(256 * powerB * left)));
            }
        }

        internal static double LampPlace(Garland cloth, int i)
        {
            return cloth.LampAt[i % Garland.LampCount] + i / Garland.LampCount * Garland.Period;
        }

        internal static double Near(double d)
        {
            d = 1 - d * d * (1 / 420.0);
            return d <= 0 ? 0 : d * d;
        }

        internal partial struct Scene
        {
            // Convert a lamp's place on the cloth back to a place on the edge.
            internal double LampPower(int i, int corner)
            {
                double t = LampPlace(Cloth, i) - 2176 - corner * 271, along = Laid(t, corner != Side);
                double glow = Lamp(i, t, along);
                if (U > 0 && Quiet)
                    glow *= 1 - Smooth((U - .01 - .10 * Unit(Math.Abs(Flat ? Half - Corner - t : -Bend - t) / Half)) / .16);
                return glow <= 0 || Cloth.Early[i % Garland.LampCount] ? glow : glow * Smooth((Fullness(along) - .30) / .55);
            }
        }

        // Needles are too thin to guess at. Asking whether a pixel is empty takes longer than
        // blending it, so none of these loops asks. Growth and settling come from tables.
        static void Column(EdgeCanvas c, Garland cloth, int texel, int i, double y, double grown, double live, double bank, int p0, int p1)
        {
            double top = y * c.Scale - cloth.Middle;
            int whole = (int)Math.Floor(top), part = (int)((top - whole) * 256);
            int limit = Math.Min(Pools.Grown, (int)(grown * 262)), snow = Math.Min(limit, (int)(bank * 300));
            bool slim = limit <= cloth.Thickens[texel];
            int first = Math.Max((slim ? cloth.Low : cloth.First)[texel], -whole), last = Math.Min((slim ? cloth.High : cloth.Final)[texel], c.Height - 1 - whole);
            int p = c.Origin + i * c.Along + (whole + first) * c.Inward, q = texel * cloth.Rows + first, end = q + last - first, inward = c.Inward;
            int[] pixels = c.Pixels, soft = Pools.Soft;
            // Slide between two texels as the cable sways.
            ulong f = (ulong)part, h = 256 - f, share = (ulong)(int)(256 * live), above = 0;
            var state = cloth.State(texel, limit, snow);
            if (state != null)
            {
                if (part == 0)
                {
                    for (; q <= end; q++, p += inward)
                        Lay(pixels, p, Lamplit(state[q], p0, p1, soft), share);
                    return;
                }
                if (first > 0)
                    above = Lamplit(state[q - 1], p0, p1, soft);
                for (; q <= end; q++, p += inward)
                {
                    ulong here = Lamplit(state[q], p0, p1, soft);
                    Lay(pixels, p, (here * h + above * f) >> 8 & Lanes, share);
                    above = here;
                }
                return;
            }
            ulong[] runner = cloth.Runner;
            int[] sprout = Pools.Sprout;
            int age = limit + 256;
            if (slim)
            {
                byte[] shoot = cloth.Shoot;
                if (first > 0)
                    above = Thin(Lamplit(runner[q - 1], p0, p1, soft), sprout[age - shoot[q - 1]]);
                for (; q <= end; q++, p += inward)
                {
                    ulong here = Thin(Lamplit(runner[q], p0, p1, soft), sprout[age - shoot[q]]);
                    Lay(pixels, p, (here * h + above * f) >> 8 & Lanes, share);
                    above = here;
                }
                return;
            }
            // The pine grows over the runner, and then the snow settles.
            ulong[] leaf = cloth.Leaf;
            int[] frosting = cloth.Frosting, settle = Pools.Settle;
            byte[] born = cloth.Born, rise = cloth.Rise;
            int fresh = snow + 256;
            if (limit >= cloth.Ripe[texel])
            {
                // Every needle is out, so only the snow still changes.
                ulong[] bare = cloth.Bare;
                if (first > 0)
                    above = Dusted(Lamplit(bare[q - 1], p0, p1, soft), (uint)frosting[q - 1], settle[fresh - rise[q - 1]]);
                for (; q <= end; q++, p += inward)
                {
                    ulong here = Dusted(Lamplit(bare[q], p0, p1, soft), (uint)frosting[q], settle[fresh - rise[q]]);
                    Lay(pixels, p, (here * h + above * f) >> 8 & Lanes, share);
                    above = here;
                }
                return;
            }
            if (snow <= cloth.Falls[texel])
            {
                // No snow has reached it yet.
                if (first > 0)
                    above = Grown(Lamplit(runner[q - 1], p0, p1, soft), Lamplit(leaf[q - 1], p0, p1, soft), sprout[age - born[q - 1]]);
                for (; q <= end; q++, p += inward)
                {
                    ulong here = Grown(Lamplit(runner[q], p0, p1, soft), Lamplit(leaf[q], p0, p1, soft), sprout[age - born[q]]);
                    Lay(pixels, p, (here * h + above * f) >> 8 & Lanes, share);
                    above = here;
                }
                return;
            }
            if (first > 0)
                above = Dusted(Grown(Lamplit(runner[q - 1], p0, p1, soft), Lamplit(leaf[q - 1], p0, p1, soft), sprout[age - born[q - 1]]), (uint)frosting[q - 1], settle[fresh - rise[q - 1]]);
            for (; q <= end; q++, p += inward)
            {
                ulong here = Dusted(Grown(Lamplit(runner[q], p0, p1, soft), Lamplit(leaf[q], p0, p1, soft), sprout[age - born[q]]), (uint)frosting[q], settle[fresh - rise[q]]);
                Lay(pixels, p, (here * h + above * f) >> 8 & Lanes, share);
                above = here;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static ulong Thin(ulong lanes, int share) { return lanes * (ulong)share >> 8 & Lanes; }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static ulong Grown(ulong under, ulong leaf, int share)
        {
            leaf = leaf * (ulong)share >> 8 & Lanes;
            ulong a = leaf >> 48;
            return leaf + (under * (256 - a - (a >> 7)) >> 8 & Lanes);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static ulong Dusted(ulong needle, uint flake, int share) { return Grown(needle, Spread(flake), share); }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static void Lay(int[] pixels, int p, ulong lanes, ulong share)
        {
            lanes = lanes * share >> 8 & Lanes;
            ulong a = lanes >> 48;
            pixels[p] = (int)Gather(lanes + (Spread((uint)pixels[p]) * (256 - a - (a >> 7)) >> 8 & Lanes));
        }

        // The garland bends round the corner of the screen on an arc. The strip
        // down the side takes it up at the same stitch, with the same light.
        static void Turn(ref Scene s, double live)
        {
            var c = s.C;
            var cloth = s.Cloth;
            var kit = s.Kit;
            int size = Math.Min(c.Height, (int)Math.Round(s.Corner * c.Scale)), rows = cloth.Rows;
            double near = s.Growth(s.Laid(0, false)), tip = s.Growth(s.Laid(-s.Bend, false));
            if (Math.Max(near, tip) < .04)
                return;
            if (powers == null)
                powers = new int[16];
            int[] power = powers, soft = Pools.Soft, sprout = Pools.Sprout, settle = Pools.Settle, pixels = c.Pixels;
            bool usual = size == kit.Bend;
            for (int end = 0; end < 2; end++)
            {
                bool far = end == 1;
                int corner = s.CornerId(far), left = far ? c.Width - size : 0;
                double origin = 2176 + corner * 271, pine = s.Pine(far ? s.Length : 0), show = 256 * live * Math.Min(1, pine * 1.6);
                int from = (int)((origin - s.Bend) / Garland.Period * Garland.LampCount) - 2;
                for (int k = 0; k < power.Length; k++)
                    power[k] = Math.Min(Pools.Most, (int)(256 * pine * s.LampPower(from + k, corner)));
                int limit = Math.Min(Pools.Grown, (int)(Math.Min(near, tip) * pine * 262)), bank = (int)(s.Bank * pine * pine * 300), snow = Math.Min(limit, bank);
                int most = Math.Min(Pools.Grown, (int)(Math.Max(near, tip) * pine * 262));
                bool even = near == tip;
                for (int i = Math.Max(left, c.First); i <= Math.Min(left + size - 1, c.Last); i++)
                {
                    int p = c.Origin + i * c.Along, n = far ? c.Width - 1 - i : i;
                    for (int j = 0; j < size; j++, p += c.Inward)
                    {
                        float t;
                        int row;
                        if (usual)
                        {
                            row = kit.Across[n * size + j];
                            t = kit.Round[n * size + j];
                        }
                        else
                            row = Kit.Curve(s.Corner, c.Scale, n, j, out t);
                        if (row == 0 || row >= rows)
                            continue;
                        int along = (int)((t + origin) * cloth.Scale), texel = along % cloth.Width, q = texel * rows + row;
                        // A slim runner keeps to a few rows, and most of this square is empty.
                        bool slim = most <= cloth.Thickens[texel];
                        if (slim && (row < cloth.Low[texel] || row > cloth.High[texel]))
                            continue;
                        int k = along / cloth.Width * Garland.LampCount + cloth.LampOf[texel] - from;
                        ulong share = (ulong)(int)(s.U > 0 ? show * s.Part(t + s.Bend) : show);
                        if (!even)
                        {
                            // The tip is on its way round.
                            limit = Math.Min(Pools.Grown, (int)(s.Growth(s.Laid(t, far)) * pine * 262));
                            snow = Math.Min(limit, bank);
                        }
                        var state = cloth.State(texel, limit, snow);
                        if (state != null)
                        {
                            Lay(pixels, p, Lamplit(state[q], power[k & 15], power[k + 1 & 15], soft), share);
                            continue;
                        }
                        ulong runner = Thin(Lamplit(cloth.Runner[q], power[k & 15], power[k + 1 & 15], soft), sprout[limit + 256 - cloth.Shoot[q]]);
                        if (slim)
                        {
                            Lay(pixels, p, runner, share);
                            continue;
                        }
                        ulong leaf = Lamplit(cloth.Leaf[q], power[k & 15], power[k + 1 & 15], soft);
                        Lay(pixels, p, Dusted(Grown(runner, leaf, sprout[limit + 256 - cloth.Born[q]]), (uint)cloth.Frosting[q], settle[snow + 256 - cloth.Rise[q]]), share);
                    }
                }
            }
        }

        // A bright lamp rounds off gently instead of painting its neighbours flat.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static int Soften(int g) { return Math.Min(256, g * 330 / (g + 230)); }

        // One word of the finished cloth, lit by the lamps on either side of it.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static ulong Lamplit(ulong word, int near, int far, int[] soft)
        {
            int g = near * (int)(word >> 32 & 255) + far * (int)(word >> 40 & 255) >> 8;
            ulong glow = (word >> 48 & 31) << 3 | (word >> 59) << 19 | (word >> 53 & 63) << 34;
            return Spread((uint)word) + (glow * (ulong)soft[g] >> 8 & Lanes);
        }

        // A garland has hundreds of lamps, so what their light does is worked out once.
        static class Pools
        {
            // Growth never counts past this.
            internal const int Grown = 512;
            // How far out a needle is and how settled a flake, by its age plus 256.
            internal static readonly int[] Sprout = new int[Grown + 257], Settle = new int[Grown + 257];
            // Two lamps at the most power, both in full view, stay inside the table.
            internal const int Most = 1024;
            internal static readonly int[] Soft = new int[2 * Most];
            // An amber pool with a candle-white middle, by squared distance.
            const int Rings = 256;
            static readonly int[] glow = new int[Rings], dawn = new int[Rings];
            [ThreadStatic] static int[] weighed;

            static Pools()
            {
                for (int age = 1; age <= Grown; age++)
                {
                    Sprout[age + 256] = Math.Min(256, 256 * age / Garland.Sprouting);
                    Settle[age + 256] = Math.Min(256, 256 * age / Garland.Settling);
                }
                for (int i = 4; i < Soft.Length; i++)
                    Soft[i] = Soften(i);
                var spot = new EdgeCanvas { Along = 1, Inward = 1, Width = 1, Height = 1, Scale = 1, Pixels = new int[1] };
                for (int i = 0; i < Rings; i++)
                {
                    double rr = (i + .5) / Rings, pool = 1 - rr, core = Math.Max(0, 1 - rr * 4.41);
                    spot.Pixels[0] = 0;
                    spot.Blend(0, Amber, (int)(102 * pool * pool + .5));
                    spot.Blend(0, Candle, (int)(143 * core * core + .5));
                    glow[i] = spot.Pixels[0];
                    dawn[i] = EdgeCanvas.Tint(Dawn, (int)(255 * pool * pool + .5));
                }
            }

            // Calling anything here fills the tables.
            internal static void Ready() {}

            internal static void Light(EdgeCanvas c, double x, double y, double radius, double alpha)
            {
                Pool(c, x, y, radius, radius, alpha);
            }

            internal static void Pool(EdgeCanvas c, double x, double y, double rx, double ry, double alpha)
            {
                Weigh(Worn.Glow(glow, 0), (int)(256 * Math.Min(1, alpha)));
                Spread(c, x, y, rx, ry);
            }

            // Wide light is nearly white. Amber as wide as this would be a brown stain on
            // a white page, so gold is left to things with an edge.
            internal static void Wash(EdgeCanvas c, double x, double y, double rx, double ry, double alpha)
            {
                Weigh(Worn.Glow(dawn, 1), (int)(256 * Math.Min(1, alpha)));
                Spread(c, x, y, rx, ry);
            }

            // A soft round light, the same as two dots laid on each other.
            internal static void Halo(EdgeCanvas c, double x, double y, double radius, int rgb, double outer, double inner)
            {
                if (weighed == null)
                    weighed = new int[Rings];
                for (int i = 0; i < Rings; i++)
                {
                    double rr = (i + .5) / Rings, d = 1 - rr, e = 1 - rr * 3.698;
                    double a = outer * d * d, b = e > 0 ? inner * e * e : 0;
                    weighed[i] = EdgeCanvas.Tint(rgb, (int)(255 * (a + b - a * b)));
                }
                Spread(c, x, y, radius, radius);
            }

            // One lamp has many pixels and one power, so weigh the light first.
            static void Weigh(int[] full, int strength)
            {
                if (weighed == null)
                    weighed = new int[Rings];
                for (int i = 0; i < Rings; i++)
                {
                    uint v = (uint)full[i];
                    weighed[i] = (int)(((v & 0xff00ff) * (uint)strength >> 8 & 0xff00ff) | ((v >> 8 & 0xff00ff) * (uint)strength & 0xff00ff00));
                }
            }

            static void Spread(EdgeCanvas c, double x, double y, double rx, double ry)
            {
                var light = weighed;
                double cx = x * c.Scale - .5, cy = y * c.Scale - .5, w = rx * c.Scale + .45, h = ry * c.Scale + .45;
                int left = Math.Max(c.First, (int)Math.Ceiling(cx - w)), right = Math.Min(c.Last, (int)(cx + w));
                int top = Math.Max(0, (int)Math.Ceiling(cy - h)), bottom = Math.Min(c.Height - 1, (int)(cy + h));
                if ((uint)light[0] >> 24 < 1 || left > right)
                    return;
                var data = c.Pixels;
                float k = (float)(Rings / (w * w)), m = (float)(Rings / (h * h));
                for (int j = top; j <= bottom; j++)
                {
                    float dy = (float)(j - cy), row = dy * dy * m;
                    if (row >= Rings)
                        continue;
                    double reach = Math.Sqrt((Rings - row) / k);
                    int from = Math.Max(left, (int)Math.Ceiling(cx - reach)), to = Math.Min(right, (int)(cx + reach));
                    int p = c.Origin + from * c.Along + j * c.Inward;
                    for (int i = from; i <= to; i++, p += c.Along)
                    {
                        float dx = (float)(i - cx);
                        int ring = (int)(row + dx * dx * k);
                        if (ring < light.Length)
                            Over(data, p, (uint)light[ring], 256);
                    }
                }
            }
        }

        // Fairy lights, each with a filament, a glass and a pool of light.
        static void Lamps(ref Scene s, double live)
        {
            var c = s.C;
            var cloth = s.Cloth;
            for (int end = 0; end < 2; end++)
            {
                bool far = end == 1;
                int corner = s.CornerId(far);
                double origin = 2176 + corner * 271;
                double low = s.Flat ? -s.Bend : -s.Bend - s.Half, high = s.Flat ? s.Half - s.Corner : -s.Bend;
                int k = (int)Math.Floor((low + origin) / Garland.Period * Garland.LampCount) - 1;
                for (;; k++)
                {
                    double t = LampPlace(cloth, k) - origin;
                    if (t < low)
                        continue;
                    if (t >= high)
                        break;
                    double power = s.LampPower(k, corner);
                    if (power < .01)
                        continue;
                    int n = k % Garland.LampCount;
                    double x, y, off = cloth.LampOff[n], tilt = (Seed(n * 5 + 9) - .5) * 1.9;
                    if (s.Flat && t < 0)
                    {
                        double turn = t / (s.Corner - Scene.Rest), r = s.Corner - Scene.Rest - off;
                        x = s.Corner + Math.Sin(turn) * r;
                        y = s.Corner - Math.Cos(turn) * r;
                    }
                    else
                    {
                        x = s.Flat ? t + s.Corner : -s.Bend - t;
                        y = s.Cable0(far ? s.Length - x : x) + off;
                    }
                    if (far)
                        x = s.Length - x;
                    double size = cloth.LampSpan[n], warm = Math.Min(1, power * live);
                    if (s.Small)
                    {
                        // It stays on its wire, brightens once, and goes with it.
                        double turn, lit = Smooth(s.U / .05);
                        live = s.Show * s.Swing(ref x, ref y, out turn);
                        power = Math.Min(1, power * (1 + .9 * lit));
                        warm = Math.Min(1, power * live);
                        size *= 1 + .35 * lit;
                        if (warm < .01)
                            continue;
                    }
                    else if (s.U > 0 && !s.Quiet)
                    {
                        Burn(ref s, x, y, size, tilt, power, k + corner * 7, n * 3 + corner * 41, live);
                        continue;
                    }
                    else if (s.U > 0)
                    {
                        // Each lamp swells once in its own glass. Then one in three comes off its
                        // wire. The others stay on their bough and dim as it goes.
                        int id = n * 3 + corner * 41;
                        double turn, age = s.Age(x) - .012 * Seed(id), surge = s.Quiet ? 0 : s.Surge(age) * (.35 + .65 * s.Power);
                        if (age > 0 && !s.Quiet && Seed(id + 2) < .34)
                        {
                            Loose(ref s, s.Pull(x), y, k + corner * 7, age, live);
                            continue;
                        }
                        double shown = s.Show * Drop(ref s, ref x, ref y, id, out turn);
                        warm = Math.Min(1, power * (1 + .6 * surge)) * shown * (s.Quiet ? 1 : 1 - .7 * Smooth((age - .06) / .30));
                        if (warm < .01)
                            continue;
                        tilt += turn;
                        size *= 1 + .10 * surge;
                        if (surge > .01)
                        {
                            Pools.Light(c, x, y, 11 * size, Math.Min(1, 1 * surge) * shown);
                            Stamp(c, Glass.Fairy, x, y, (4.6 + 4.2 * Seed(id + 1)) * size, Upright(s.Side) + Math.PI + tilt, surge * shown);
                            continue;
                        }
                    }
                    Pools.Light(c, x, y, (8 + 4.5 * power) * size, warm);
                    Stamp(c, Glass.Bulb, x, y, 2.35 * size, Upright(s.Side) + Math.PI + tilt, Math.Min(1, live * (.35 + power)));
                    c.Dot(x, y, 1.25 * size, Dyed(0xFFFDF2), Math.Min(1, warm * 1.25));
                }
            }
        }

        // Between the lamps the light runs along the garland as beads of gold. When it has
        // passed they let go: a shower from the top, a drift down the sides, and a toss of
        // sparks from the bottom that falls back.
        static void Beads(ref Scene s, double live)
        {
            var c = s.C;
            // Few and tiny: glints between the lamps, and never enough to hide the fir.
            int count = (int)(s.Length / (s.Side == 0 ? 15 : s.Side == 2 ? 20 : 30) * (.08 + .92 * s.Power)), low = Dyed(0xDF8414), gold = Dyed(0xFFC95E);
            double first = c.First / c.Scale - 340, last = c.Last / c.Scale + 340, dx = -s.UpX;
            for (int n = 0; n < count; n++)
            {
                int id = n * 7 + s.Side * 1301 + 7700;
                double x = (n + Seed(id)) * s.Length / count;
                if (x < first || x > last)
                    continue;
                double q = Seed(id + 1), age = s.Age(x) - .045 * Seed(id + 2), t = (age - .030) / (.28 + .24 * Seed(id + 6));
                double grown = Unit(s.Growth(s.Along(x)) * 1.5), lit = (t <= 0 ? Smooth(s.U / .070) : 1 - Smooth((t - .62) / .38)) * grown;
                if (lit < .04 || t >= 1)
                    continue;
                double px = s.Pull(x), y = Math.Max(7 + s.Hop, s.Cable0(x) + (Seed(id + 3) - .5) * 27 + .5 * s.Hop), r = .7 + .9 * q * q;
                if (t > 0)
                {
                    double away = 1 - (1 - t) * (1 - t), far = Seed(id + 7), deep = (.25 + .75 * s.Power) * (.30 + .70 * far);
                    px += (Seed(id + 8) - .5) * 34 * away + s.Wind(x) * 20 * away + dx * (20 * t + 90 * t * t);
                    y += (s.Side == 0 ? 26 * away + 150 * t * t : s.Side == 2 ? 430 * t - 440 * t * t : 120 * away) * deep;
                    lit *= s.Inside(y);
                }
                double py = s.Hold(px, y), a = Math.Min(1, 1.7 * lit * s.Boost(px)) * live;
                if (a < .03)
                    continue;
                c.Dot(px, py, r + .7, low, a);
                c.Dot(px, py, r, gold, a);
                if (q > .8)
                    Glint(c, px, py, 5, .2, gold, a);
            }
        }

        // Fern frost on the glass, thickest where the cold gets in.
        static void Frost(ref Scene s, double live)
        {
            if (s.U > 0)
                live *= 1 - Smooth((s.U - (s.Side == 0 ? .01 : s.Side == 2 ? .05 : .03)) / .10);
            if (s.Q < .35)
                return;
            var c = s.C;
            var fern = s.Kit.Frost;
            int alpha = (int)(168 * live), turn = (int)Math.Round(s.Corner * c.Scale), skip = s.Flat ? 0 : turn;
            int count = Math.Min(fern.Width - skip, c.Width / 2), deep = Math.Min(c.Height, fern.Rows);
            int strength = (int)(256 * live);
            for (int end = 0; end < 2; end++)
            {
                // The lower corners stay clear until the garland is there.
                bool foot = s.Side == 2 || s.Side == (end == 0 ? 3 : 1);
                int limit = (int)(Smooth((s.Q - (foot ? .45 : .34)) / (foot ? .49 : .60)) * 285);
                bool whole = limit >= 285;
                if (limit <= 2)
                    continue;
                for (int n = 0; n < count; n++)
                {
                    int i = end == 0 ? n : c.Width - 1 - n;
                    if (i < c.First || i > c.Last)
                        continue;
                    int p = c.Origin + i * c.Along, a = n + skip;
                    if (whole)
                    {
                        int last = Math.Min(deep, fern.Final[a]), at = a * fern.Rows;
                        p += fern.First[a] * c.Inward;
                        for (int j = fern.First[a]; j < last; j++, p += c.Inward)
                        {
                            uint rime = (uint)fern.Rimed[at + j];
                            if (rime != 0)
                                Over(c.Pixels, p, rime, s.U > 0 ? (int)(strength * s.Part((s.Flat ? turn - j : n) / c.Scale)) : strength);
                        }
                        continue;
                    }
                    for (int j = 0; j < deep; j++, p += c.Inward)
                    {
                        int q = a >= j ? a * fern.Rows + j : j * fern.Rows + a;
                        int cover = fern.Cover[q];
                        if (cover == 0)
                            continue;
                        int age = limit - fern.Born[q];
                        if (age <= 0)
                            continue;
                        c.Blend(p, Fern.Tinge(fern.Light[q]), (int)(cover * alpha * Math.Min(age, 30) * s.Part((s.Flat ? turn - j : n) / c.Scale)) / 7650);
                    }
                }
            }
        }

        // A few flakes, always falling towards the bottom of the screen.
        static void Flurry(ref Scene s, double live)
        {
            var c = s.C;
            double amount = Smooth((s.Q - .30) / .4);
            int count = (int)(c.Length / (s.Quiet ? 120 : 46));
            for (int i = 0; i < count; i++)
            {
                int id = i * 7 + s.Side * 1013;
                double pick = Seed(id), fall = (.055 + .06 * Seed(id + 1)) * s.T + Seed(id + 2), f = fall - Math.Floor(fall);
                double along = (i + .5 + .7 * (Seed(id + 3) - .5)) * c.Length / count;
                double drift = 5 * Math.Sin(s.T * (.5 + .4 * pick) + 9 * pick), x, y;
                double room = s.Corner;
                if (s.Side == 0)
                {
                    x = along + drift;
                    y = f * room;
                }
                else if (s.Side == 2)
                {
                    x = along + drift;
                    y = room - f * room;
                }
                else
                {
                    x = along + (s.Side == 1 ? 1 : -1) * (f - .5) * 70;
                    y = room * (.14 + .78 * Seed(id + 4)) + drift;
                }
                double a = live * amount * Math.Sin(f * Math.PI) * Smooth((s.Front - s.Along(x)) / 80);
                if (a < .02)
                    continue;
                if (pick > .74)
                    Stamp(c, Ice.Crystal[i % Ice.Kinds], x, y, 3.1 + 2.2 * Seed(id + 5), s.T * .35 + i, .85 * a);
                else
                {
                    double r = .75 + 1.0 * pick;
                    c.Dot(x, y, r + .7, IceEdge, .34 * a);
                    c.Dot(x, y, r, 0xFFFFFF, .92 * a);
                }
            }
        }

        // Snow gathers against the bottom of the screen and keeps a little of
        // the lamplight.
        static void Snowbank(ref Scene s, double live)
        {
            var c = s.C;
            bool loose = s.U > 0 && !s.Quiet;
            if (loose)
                Ledge(ref s, live);
            if (live > .01)
            {
                double step = Banks.Steps / c.Scale;
                for (int i = c.First; i <= c.Last; i++)
                {
                    // It rides up with the garland and lies on it until the gust comes by.
                    double x = (i + .5) / c.Scale, h = s.Drift(x), left = loose ? live * (1 - Smooth((Blown(ref s, x) + .015) / .045)) : live;
                    if (h < .3 || left < .01)
                        continue;
                    double slope = s.Drift(x + 1.5) - s.Drift(x - 1.5), crest = (h + s.Hop) * c.Scale;
                    int first = (int)(s.Hop * c.Scale), rows = Math.Min(c.Height, (int)Math.Ceiling(crest + .5));
                    int p = c.Origin + i * c.Along + first * c.Inward, shade = (int)(Unit(.62 + slope * .55) * (Banks.Lights - 1) + .5) * Banks.Deep;
                    for (int j = first; j < rows; j++, p += c.Inward)
                    {
                        double under = crest - j - .5;
                        Over(c.Pixels, p, (uint)Banks.Shade[shade + Math.Min(Banks.Deep - 1, Math.Max(0, (int)(under * step)))],
                             (int)(256 * left * Unit(under + .5)));
                    }
                }
                // Crystals catch the light one at a time, on top of the finished snow.
                for (int i = Math.Max(0, c.First - 4); i <= Math.Min(c.Width - 1, c.Last + 4); i++)
                {
                    double grain = Seed(i * 3 + 1);
                    if (grain <= .955)
                        continue;
                    double x = (i + .5) / c.Scale, h = s.Drift(x), w = .5 + .5 * Math.Sin(s.T * (.7 + grain * 9 % .8) + i);
                    if (h >= .3)
                        c.Dot(x, s.Hop + h * (.25 + .7 * Seed(i + 77)), .85, 0xFFFFFF, (loose ? live * (1 - Smooth((Blown(ref s, x) + .015) / .045)) : live) * w * w * .95);
                }
            }
        }

        // When the gust gets here. It crosses the bottom from right to left.
        static double Blown(ref Scene s, double x) { return s.U - Gale(ref s, x); }

        // The gust breaks the snow along the bottom into clods, one after another, and takes them.
        static void Ledge(ref Scene s, double live)
        {
            var c = s.C;
            int count = (int)(s.Length / 17);
            double first = c.First / c.Scale - 250, last = c.Last / c.Scale + 140;
            for (int n = 0; n < count; n++)
            {
                int id = n * 13 + 5200;
                double home = (n + Seed(id)) * s.Length / count, h = s.Drift(home), t = Math.Max(0, (Blown(ref s, home) - .02 * Seed(id + 1)) / (.12 + .08 * Seed(id + 2)));
                if (h < 1 || t <= 0 || t >= 1 || home < first || home > last)
                    continue;
                double size = (4 + 7 * Seed(id + 3)) * Math.Min(1, .4 + h * .09), away = t * t, x = s.Pull(home) + (40 + 70 * Seed(id + 4)) * away;
                double y = s.Hop + size * .45 + (16 + 44 * Seed(id + 6)) * t * (1.4 - t);
                double a = live * Smooth(t * 12) * (1 - Smooth((t - .45) / .55)) * Math.Min(1, s.Boost(x));
                Stamp(c, Loosened.Cap[n & 1], x, y, size * (1 - .4 * t), size * .74 * (1 - .4 * t), Upright(2) + (Seed(id + 7) - .5) * (.5 + 4 * t), a);
            }
        }

        static void Hang(ref Scene s, double x, double y, double drop, double radius, Bauble kind, int id, double live)
        {
            // Threads always hang towards the bottom of the screen.
            double swing = (s.Quiet ? .02 : .06) * Math.Sin(s.T * (.8 + .3 * Seed(id)) + id);
            double dx = -s.UpX, dy = -s.UpY, sx = dy * swing, sy = -dx * swing;
            double nx = dx + sx, ny = dy + sy, reach = drop + radius * 1.25;
            double cx = x + nx * reach, cy = y + ny * reach;
            s.C.Line(x, y, x + nx * (drop + .1), y + ny * (drop + .1), .55, Dyed(0xD9A95A), .8 * live * s.Left(x, .020, .030));
            Ball(ref s, cx, cy, radius, kind, id, swing, live);
        }

        static void Ball(ref Scene s, double x, double y, double radius, Bauble kind, int id, double swing, double live)
        {
            var c = s.C;
            double turn;
            live *= Drop(ref s, ref x, ref y, id, out turn);
            if (live < .01)
                return;
            swing += turn;
            // Contact shade on the needles behind, and the glow it throws back.
            c.Dot(x - s.UpX * 1.6, y - s.UpY * 1.6, radius * 1.32, Dyed(0x04140F), .34 * live);
            Stamp(c, Glass.Baubles[(int)kind], x, y, radius, Upright(s.Side) - swing, live);
            double w = .5 + .5 * Math.Sin(s.T * (.6 + .4 * Seed(id + 4)) + id);
            // A lamp moves across the glass as the ball turns.
            double gx = radius * (.42 - .14 * w), gy = radius * .30;
            double rx = -s.UpY, ry = s.UpX;
            c.Dot(x + rx * gx - s.UpX * gy, y + ry * gx - s.UpY * gy, Math.Max(.9, radius * .17), Dyed(Glow), live * (.25 + .55 * w));
        }

        static double Arrive(ref Scene s, double x, double when)
        {
            // The tips are quickest along the bottom.
            return Smooth((s.Front - s.Along(x) - 70) / (s.Side == 2 ? 210 : 70)) * Smooth((s.Q - when) / .10);
        }

        // Ornaments, in the uneven rhythm of a garland dressed by hand.
        static void Trim(ref Scene s, double live)
        {
            var c = s.C;
            double up = Upright(s.Side);
            if (s.Side == 0)
            {
                for (int k = 0; k < s.Swags; k++)
                {
                    double a = s.Hook(k), b = s.Hook(k + 1), w = b - a;
                    int id = k * 41 + 9;
                    for (int j = 0; j < 3; j++)
                    {
                        double f = j == 0 ? .50 + .07 * (Seed(id) - .5) : j == 1 ? .25 + .06 * Seed(id + 1) : .72 + .06 * Seed(id + 2);
                        double x = a + w * f, arrive = Arrive(ref s, x, .44 + .10 * j + .06 * Seed(id + j));
                        if (arrive < .01)
                            continue;
                        var kind = (Bauble)(int)((k * 2 + j * 3 + (k > 1 ? 1 : 0)) % 5);
                        double r = (j == 0 ? 7.9 : 5.6) + 1.1 * Seed(id + j * 5);
                        Hang(ref s, x, s.Cable0(x) + 2, (j == 0 ? 5 : 8) * arrive, r * (.6 + .4 * arrive), kind, id + j, live * arrive);
                    }
                    if (k > 0 && k != s.Swags / 2)
                    {
                        double arrive = Arrive(ref s, a, .58);
                        Stamp(c, Bows.Red, a, Scene.Rest + 3.5, 13.5, up, live * arrive * s.Left(a, .060, .080));
                    }
                }
                Crown(ref s, live);
            }
            else if (s.Side == 2)
                Hearth(ref s, live);
            else
            {
                // An odd number, so that one bow always ties the two halves together.
                int count = (int)(s.Length / 158) | 1;
                for (int k = 0; k < count; k++)
                {
                    bool knot = k == count / 2;
                    int id = k * 29 + s.Side * 7;
                    double x = (k + .5 + (knot ? 0 : .34 * (Seed(id) - .5))) * s.Length / count;
                    double arrive = Arrive(ref s, x, knot ? .46 : .56 + .12 * Seed(id + 1));
                    if (arrive < .01)
                        continue;
                    double y = s.Cable0(x) + (knot ? 0 : k % 2 == 0 ? 7 : 4.5);
                    if (knot)
                    {
                        LetGo(ref s, Glass.Bell, x - s.UpX * 14, y + 1, 8.6, up + .10 * Math.Sin(s.T * .9 + id), live * arrive, id);
                        LetGo(ref s, Bows.Red, x, y, 14, up, live * arrive, id);
                    }
                    else
                        Hang(ref s, x, y, 3 * arrive, (5.6 + 2.1 * Seed(id + 3)) * (.6 + .4 * arrive), (Bauble)((k * 2 + s.Side) % 5), id, live * arrive);
                }
            }
            if (!s.Flat)
                return;
            for (int end = 0; end < 2; end++)
            {
                double at = s.Corner - (s.Corner - Scene.Rest) * .7071, x = end == 0 ? at : s.Length - at;
                double arrive = Arrive(ref s, x, .50);
                if (arrive < .01)
                    continue;
                if (s.Side == 0)
                {
                    LetGo(ref s, Glass.Bell, x + (end == 0 ? 4 : -4), at + 13, 8.2, .18 * (end == 0 ? -1 : 1) + .06 * Math.Sin(s.T * .9), live * arrive, 11 + end);
                    LetGo(ref s, Bows.Red, x, at + 1, 14.5, end == 0 ? -.38 : .38, live * arrive, 21 + end);
                }
                else
                {
                    double lean = end == 0 ? 1 : -1;
                    Ball(ref s, x + 9 * lean, at - 4, 8.2, end == 0 ? Bauble.Ruby : Bauble.Gilt, 3 + end, 0, live * arrive);
                    Ball(ref s, x - 3 * lean, at + 9, 6.4, end == 0 ? Bauble.Gilt : Bauble.Frosted, 5 + end, 0, live * arrive);
                    LetGo(ref s, Glass.Holly, x, at, 9.5, up + .5 * lean, live * arrive, 31 + end);
                }
            }
        }

        // The star at the middle of the top edge, where the garland begins.
        static void Crown(ref Scene s, double live)
        {
            var c = s.C;
            // It is there from the first keys, small, and grows with the pine around it.
            double arrive = Smooth(s.Q / .10), shine = Smooth((s.Q - .30) / .24), breathe = .5 + .5 * Math.Sin(s.T * .8);
            double r = 9 + 11 * shine, y = 20;
            if (s.U > 0)
            {
                // It lets go of the branch, burns through the peak and is gone.
                // It burns down to a point. Faded in place, its white turns grey.
                double burn = 1 - Smooth((s.U - .15) / .15);
                r = (r + 7 * s.Peak * shine * (.3 + .7 * s.Power)) * burn;
                arrive *= Smooth(burn * 3);
                y = s.Hold(s.Half, y + s.Line);
            }
            if (arrive < .01)
                return;
            Halo(c, s.Half, y, r * 2, Dyed(Candle), live * arrive * (.30 + .14 * breathe));
            Stamp(c, Glass.Star, s.Half, y, r, 0, live * arrive);
            Glint(c, s.Half - r * .10, y - r * .12, r * (.42 + .20 * breathe), .12, Dyed(Candle), live * arrive * (.35 + .4 * breathe));
        }

        // Candlelight thrown up the page as the light arrives.
        static void Answer(ref Scene s, double x, bool chief, double answer, double live, int g)
        {
            var c = s.C;
            double y = s.Hold(x, 34 + s.Line * .6), size = chief ? 1 : .68, room = c.Depth - y - 6;
            Pools.Pool(c, x, y, 34 * size, 24 * size, .60 * answer * live);
            Ray(ref s, x, 34 + s.Line * .6, Math.PI / 2, Math.Min(room, (24 + 70 * s.Power) * size), .8 + .6 * s.Power, 4, .85 * answer * live);
        }

        // Candles standing in the snow, with their light on everything near them.
        static void Hearth(ref Scene s, double live)
        {
            var c = s.C;
            double up = Upright(2);
            int groups = Math.Max(1, (int)(s.Length / 560)) | 1;
            for (int g = 0; g < groups; g++)
            {
                double middle = s.Length * (g + .5) / groups + (g == groups / 2 ? 0 : (Seed(g * 5 + 1) - .5) * 90);
                // The outer ones light as the tips go by, and the middle ones where they meet.
                double arrive = Smooth((s.Front - s.Along(middle) - 30) / (g == groups / 2 ? 130 : 260));
                if (s.U > 0 && !s.Quiet)
                {
                    if (arrive >= .01)
                        Blaze(ref s, middle, g, groups, arrive, live);
                    continue;
                }
                double answer = 0, blown = 0;
                if (s.U > 0 && !s.Quiet)
                {
                    // The light has come all the way round. The flames stand up to meet it.
                    double age = s.Age(middle);
                    answer = Smooth((age + .006) / .028) * Math.Max(1 - Smooth((age - .040) / .105), .42 * (1 - Smooth((age - .06) / .24))) * (.4 + .6 * s.Power);
                    blown = Math.Max(0, Math.Max(Blown(ref s, middle), s.U - s.Opens(middle, .5)) / .17);
                }
                if (arrive < .01 || blown >= 1)
                    continue;
                // A bough swings up past the outer candles. They rise once it has gone by.
                double hop = g == groups / 2 ? s.Hop : s.Hop * Smooth((s.U - .050) / .070);
                bool chief = g == groups / 2;
                Pools.Halo(c, middle, 20, 41, Fire(Amber), .24 * live * arrive * (1 - Smooth(blown * 2)), 0);
                if (answer > .01)
                    Answer(ref s, middle, chief, answer, live, g);
                for (int k = 0; k < (chief ? 3 : 2); k++)
                {
                    double x = middle + (k == 0 ? 0 : k == 1 ? -13 : 12.5), size = k == 0 ? 15 : k == 1 ? 11 : 9;
                    // The gust puts them out, and they tip over with it and go down behind the edge.
                    double foot = s.Drift(x) - 4 + hop - 46 * blown * blown, tilt = (1.1 + .3 * k) * blown * blown;
                    Stamp(c, Wax.Candle, x + 26 * blown * blown, foot + size * .9 * arrive, size * 1.0, up + tilt, live * arrive * (1 - Smooth((blown - .7) / .3)));
                    Flame(c, x, foot + size * (.9 * arrive + .70), size * (.42 + .40 * answer), 0, 1, s.T * 1.1 + k * 2.3 + g, live * Smooth((arrive - .4) / .6) * (1 - Smooth(blown * 5)));
                }
                LetGo(ref s, Glass.Holly, middle - 24, s.Drift(middle - 24) + 3 + s.Hop, 9.5, up + .2, live * arrive, 63 + g);
                Ball(ref s, middle + 25, s.Drift(middle + 25) + 4, 7.4, chief ? Bauble.Ruby : Bauble.Gilt, 60 + g, .3, live * arrive);
            }
            // Between the candles, glass half buried where it fell.
            int count = Math.Max(2, (int)(s.Length / 210));
            for (int k = 0; k < count; k++)
            {
                double x = (k + .5 + .4 * (Seed(k * 17 + 4) - .5)) * s.Length / count, arrive = Arrive(ref s, x, .52 + .2 * Seed(k * 3 + 8));
                bool taken = false;
                for (int g = 0; g < groups; g++)
                    taken |= Math.Abs(x - s.Length * (g + .5) / groups) < 95;
                if (taken || arrive < .01 || x < 70 || x > s.Length - 70)
                    continue;
                double r = 5.4 + 3 * Seed(k * 9 + 2);
                Ball(ref s, x, s.Drift(x) + r * .45, r * (.6 + .4 * arrive), (Bauble)((k * 3 + 1) % 5), 80 + k, (Seed(k) - .5) * 1.4, live * arrive);
            }
        }
    }
}
