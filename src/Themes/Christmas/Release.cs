// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;

namespace WispDesktop
{
    // Enter. The branches go dark and every lamp leaves them as light. The star
    // throws its rays along the top, the light runs down both sides and the
    // candles answer. Then ribbon and paper, then a few crystals and quiet.
    // Everything starts from the place it already had, so the first frame is
    // the last charged frame.
    internal static partial class Yule
    {
        internal partial struct Scene
        {
            // Once this is painted, the renderer lifts every column away from the
            // bezel by its own amount, parts the edge into billows and fades its
            // ends. The same sums here keep a ray straight and a light on its path.
            void Rise()
            {
                double rise = Smooth((U - .012) / .161), power = Smooth((Q - .12) / .69);
                double strength = (.29 + .71 * power) * (Quiet ? .54 : 1), rim = Math.Min(62, C.Depth), grown = Smooth(U / .19);
                double full = grown < .02 ? 188 : rim + (C.Depth - rim) / grown;
                deep = full;
                drift = Smooth((U - .115) / .47);
                lift = Math.Min(full * .265, 45) * strength * (rise * .64 + drift * .36);
                sweep = C.Phase * .54 + Side * 2.28;
                ends = Math.Min(Length * .135, (Flat ? 155 : 95) * (.43 + .57 * power) * (.57 + .60 * rise + .41 * drift));
                open = Smooth(U / .070);
                parting = strength * Smooth((U - .054) / .199);
                Line = lift * 1.25;
                // The renderer also clears the rows beside the bezel. Snow has to hop over them.
                Hop = Quiet ? 0 : Smooth(U / .059) * Math.Min(C.Depth * .14, 2 + strength * (7 + 17 * drift));
                // How far in from an end most of a thing can still be seen.
                double most = 1 - .15 / Math.Max(.15, open);
                need = Quiet ? 0 : ends * (.5 - Math.Sin(Math.Asin(1 - 2 * most) / 3));
                Rope = !Flat && !Quiet;
                Small = Flat && !Quiet && Q < .46;
                gather = Quiet || Flat && Q < .46 ? 0 : Math.Max(0, Math.Min(Side == 0 ? 84 : Side == 2 ? 40 : 60, C.Depth - 30)) * Smooth((U - .009) / .036) * Smooth((Q - .40) / .16);
                Peak = Smooth((U - .010) / .058) * (1 - Smooth((U - .130) / .105));
            }

            // The renderer clears the corners, so the four garlands bend in towards each other
            // there and hang as one loose loop until they come apart.
            double Gathered(double x)
            {
                double p = 1 - Unit((Math.Min(x, Length - x) - (Flat ? 72 : 40)) / (Flat ? 200 : 180));
                // The low ends of the sides run down out of sight, so they lean in less.
                bool low = Side == 1 ? x > Half : Side == 3 && x < Half;
                return gather * p * p * (low ? .62 : 1);
            }

            double Billow(double x)
            {
                return .5 + .28 * Math.Sin(x * .015 + sweep - U * 5.1) + .16 * Math.Sin(x * .024 - sweep * 1.6 + U * 3.6)
                          + .06 * Math.Sin(x * .053 + sweep * 2.5 - U * 5);
            }

            // What the renderer will leave of a column at some later moment. The gaps
            // are settled when Enter is pressed, so artwork can choose where to be.
            internal double Seen(double x, double u, int side)
            {
                double rise = Smooth((u - .012) / .161), power = Smooth((Q - .12) / .69), late = Smooth((u - .115) / .47);
                double wide = Math.Min(Length * .135, (Flat ? 155 : 95) * (.43 + .57 * power) * (.57 + .60 * rise + .41 * late));
                double way = C.Phase * .54 + side * 2.28, apart = (.29 + .71 * power) * (Quiet ? .54 : 1) * Smooth((u - .054) / .199);
                double b = .5 + .28 * Math.Sin(x * .015 + way - u * 5.1) + .16 * Math.Sin(x * .024 - way * 1.6 + u * 3.6)
                              + .06 * Math.Sin(x * .053 + way * 2.5 - u * 5);
                return Smooth(Math.Min(x, Length - x) / wide) * (1 - .88 * apart * Smooth((.54 + late * .065 - b) / .37));
            }

            // The renderer fades both ends of every strip, from the first frame on. So the
            // garland is jerked out of its corners, always a little ahead of that.
            double Tug(double x, double start, double finish)
            {
                bool far = x > Half;
                double n = far ? finish : start, d = far ? Length - x : x, room = 2.4 * n;
                if (d >= room)
                    return x;
                d = n + d * (1 - n / room);
                return far ? Length - d : d;
            }

            // Down each side the garland is one rope. When the light has started down it, it
            // lets go at the top and drops past the bottom of the screen in one piece.
            double Slide(double u) { return u <= .135 ? 0 : Length * 7.6 * (u - .135) * (u - .135); }
            double Foot { get { return need * (1 - Smooth((U - .13) / .05)); } }

            // Where a thing on the garland is now. It rides on the rope until the time given.
            internal double Ride(double x, double until)
            {
                double moved = x + (Side == 1 ? 1 : -1) * Slide(Math.Min(U, until));
                return U <= 0 || moved < 0 || moved > Length ? moved : Side == 1 ? Tug(moved, need, Foot) : Tug(moved, Foot, need);
            }

            // The same place while the garland still hangs: drawn in from the ends and no more.
            internal double Hung(double x) { return Tug(x, need, need); }
            internal double Bare { get { return need; } }

            // The light takes the lamps off the garland as it passes.
            internal double Pull(double x) { return U <= 0 ? x : Rope ? Ride(x, Late(x)) : Tug(x, need, need); }

            // The place on the rope that has come to this column. Off the garland if there is none.
            internal double From(double x)
            {
                bool far = x > Half;
                double n = far == (Side == 1) ? Foot : need, d = far ? Length - x : x, room = 2.4 * n;
                if (d < n)
                    return -1;
                if (d < room)
                    d = (d - n) / (1 - n / room);
                return (far ? Length - d : d) - (Side == 1 ? 1 : -1) * Slide(U);
            }

            // A small garland lets go in the middle. Along the top each length turns about its outer
            // end like a dropped rope, and is then drawn off over the edge at that end. Along the
            // bottom each length tips and sinks behind the edge, its inner end first. The lamps
            // stay on it to the last, so none is ever left hanging in the air.
            internal double Reach { get { return Math.Min(Half - Corner, Math.Max(40, Front)); } }
            internal int Lengths(bool far) { return Reach > (Side == 0 ? 430 : far ? 480 : 200) ? 2 : 1; }

            // Where one length ends and the next begins, from the middle outwards. No two are equal.
            internal double Cut(int k, bool far)
            {
                return Reach * (k <= 0 ? 0 : k >= Lengths(far) ? 1 : far ? .57 : .44);
            }

            internal int Which(double along, bool far)
            {
                int k = Lengths(far) - 1;
                while (k > 0 && along < Cut(k, far))
                    k--;
                return k;
            }

            // When a length starts to go.
            double Loosed(int k, bool far) { return U - .004 - .030 * k - (far ? .016 : 0); }

            // Where the wire is now, this far in from the outer end of its length.
            void Strung(double arm, double pivot, double span, double v, bool far, out double x, out double y)
            {
                int inward = far ? -1 : 1;
                if (Side == 2)
                {
                    double t = Math.Max(0, v - .23 * (1 - arm / span)) / .25;
                    x = pivot + inward * arm;
                    y = Cable0(x) - 34 * t * t;
                    return;
                }
                double slip = Math.Max(0, v - .18) / .35, at = arm - (span + 44) * slip * slip, over = Math.Max(0, -at), f = Math.Max(0, at) / span;
                // The strip is only as deep as this. Nothing may reach its inner side.
                double room = Math.Max(0, Math.Min(60, deep - 10) - lift - Cable0(Half));
                // Then up over the edge, on a curve.
                double out0 = 24 * (1 - Math.Exp(-over / 24));
                x = pivot + inward * (Math.Max(0, at) - out0);
                y = Cable0(x) + room * Smooth(v / .19) * (.30 * f + .70 * f * f) - (over - out0);
            }

            // Move a point of the garland to where it is now.
            internal double Swing(ref double x, ref double y, out double turn)
            {
                bool far = x > Half;
                double along = Math.Abs(x - Half), below = y - Cable0(x), x0, y0, x1, y1;
                int k = Which(along, far);
                double end = Cut(k + 1, far), v = Loosed(k, far), span = end - Cut(k, far), arm = Math.Max(0, end - along), pivot = far ? Half + end : Half - end;
                turn = 0;
                if (v <= 0)
                    return 1;
                Strung(arm + 5, pivot, span, v, far, out x1, out y1);
                Strung(arm - 5, pivot, span, v, far, out x0, out y0);
                turn = (far ? -1 : 1) * Math.Atan2(y1 - y0, (far ? -1 : 1) * (x1 - x0)) - Math.Atan((Cable0(x + 5) - Cable0(x - 5)) / 10);
                Strung(arm, pivot, span, v, far, out x, out y);
                x -= Math.Sin(turn) * below;
                y += Math.Cos(turn) * below;
                return y < -26 ? 0 : 1;
            }

            // How far the garland is torn here: not at all until its length goes, then only at the ends.
            internal double Torn(double along, bool far)
            {
                int k = Which(along, far);
                // The inner end follows last. As it gathers speed it runs out to a longer point. A thick
                // blunt one would be there in one frame and gone in the next.
                double v = Loosed(k, far), tail = 26 + (Side == 0 ? 104 * Smooth((v - .13) / .13) : 0);
                double end = Unit(Math.Min((along - Cut(k, far)) / tail, k == Lengths(far) - 1 ? 1 : (Cut(k + 1, far) - along) / 26));
                return 1 - Smooth(v / .05) * (1 - end * end);
            }

            internal double Lifted(double x)
            {
                double b = Billow(x), curl = 1 - Smooth(Math.Min(x, Length - x) / (1.7 * ends));
                return lift * (.07 + 1.33 * b * b + .86 * curl);
            }

            // Turn a height on the screen into one in the strip. Close to the bezel
            // there is no room to make up the difference, so it eases in.
            internal double Hold(double x, double y)
            {
                double free = y - 15;
                return free <= 0 ? y : y - Math.Min(Lifted(x), free);
            }

            // Two strips meet where a corner ends, and each is lifted its own way. The
            // garland parts there first, so that neither is seen to slide over the other.
            internal double Part(double away)
            {
                return U <= 0 ? 1 : 1 - Smooth((U - .002) / .017) * (1 - Smooth((away - 1.5) / 15));
            }

            internal double Lean(double x) { return (Lifted(x + 3) - Lifted(x - 3)) / 6; }

            // Nothing can be painted above the lifted edge. Small things fade there,
            // or they would crowd along it in a line.
            internal double Clear(double x, double y) { return Smooth((y - Lifted(x) - 9) / 13); }

            // Light that falls in a gap or near an end is painted brighter.
            internal double Boost(double x) { return 1 / Math.Max(.36, Gain(x)); }

            // What the renderer leaves of this column.
            internal double Gain(double x)
            {
                double end = 1 - open * (1 - Smooth(Math.Min(x, Length - x) / ends));
                double gap = parting * Smooth((.54 + drift * .065 - Billow(x)) / .37);
                return end * (1 - gap * .88);
            }

            // Pine under a gap would pale to a grey ghost on white paper. It loses its needles
            // as the gap opens, tips first, so what is left stays dark until it is gone.
            // Until the loop has opened it holds on a little longer.
            internal double Whole(double x)
            {
                if (U <= 0 || Quiet || Small)
                    return 1;
                double thinning = Smooth((U - .062) / .135);
                return Smooth((Gain(x) - .27 - .15 * thinning) / .56);
            }

            // Fold particles away before they can touch the inside of the strip.
            internal double Inside(double y) { return Smooth((C.Depth - 4 - y) / 20); }

            // How far something large still is from the end of the strip, by its lowest point after the
            // renderer has lifted it: 1 is clear of it, 0 is there. The strip opens to its full depth first.
            internal double Above(double x, double low) { return Unit((deep - 6 - low - Lifted(x)) / Math.Min(45, deep * .24)); }

            // The light starts at the star and reaches the middle candles last. No
            // edge needs to know how long the others are.
            internal double Late(double x)
            {
                double e = Math.Abs(x - Half) / Half;
                if (Side == 0)
                    return .010 + .100 * e;
                if (Side == 2)
                    return .210 + .080 * (1 - e);
                return .110 + .100 * (Side == 1 ? x / Length : 1 - x / Length);
            }

            // Counted from when the light passes, or from when the bough here breaks away if it
            // goes first. Its lamps and ornaments go with it.
            internal double Age(double x)
            {
                double age = U - Late(x);
                if (U <= .04 || age > .04 || Rope || Small || Quiet)
                    return age;
                Find(x);
                return chased ? Math.Max(age, U - when) : age;
            }

            // The jolt runs round the garland well ahead of the light.
            internal double Jolt(double x) { return U - .26 * Late(x); }

            // Everything is carried the way the light goes: out, down and in.
            internal double Wind(double x)
            {
                if (Side == 0)
                    return Math.Max(-1, Math.Min(1, (x - Half) / 90));
                if (Side == 2)
                    return Math.Max(-1, Math.Min(1, (Half - x) / 90));
                return Side == 1 ? 1 : -1;
            }

            // The garland breaks at joints of uneven spacing, counted from each end of the edge.
            const double Span = 98;
            double Joint(int b, bool far)
            {
                return b <= 0 ? 0 : (b + .66 * (Seed(b * 31 + Side * 503 + (far ? 211 : 0) + 9) - .5)) * Span;
            }

            // When a bough breaks away: after the light has passed, or before the renderer opens
            // a gap over it, whichever is first.
            double Goes(int b, bool far, out bool sooner)
            {
                int id = b * 31 + Side * 503 + (far ? 211 : 0) + 9;
                double start = Flat ? Corner : 0, centre = start + (Joint(b, far) + Math.Min(Half - start, Joint(b + 1, far))) * .5, at = far ? Length - centre : centre;
                // Along the bottom it hangs on until the gust takes it.
                double go = Side == 2 && !Quiet ? Gale(ref this, at) : Late(at) + .036 + (Side == 2 ? .09 : .14) * Seed(id + 1);
                double gap = Opens(at, go);
                sooner = gap < go;
                return sooner ? Math.Min(go, gap + .030 * Seed(id + 15)) : go;
            }

            // Just before the renderer opens a gap over this place, if that is sooner than the time given.
            internal double Opens(double x, double until)
            {
                for (double u = Quiet ? until : .055; u < until; u += .030)
                    if (Seen(x, u + .050, Side) < (Side == 2 && !Quiet ? .56 : .80))
                        return u;
                return until;
            }

            // Find the bough that this place belongs to: where it ends, and when and how it goes.
            internal void Find(double x)
            {
                bool far = x > Half;
                double d = far ? Length - x : x, start = Flat ? Corner : 0;
                if (known && far == farHeld && d >= from && d < to)
                    return;
                known = true;
                farHeld = far;
                falls = early = chased = false;
                torn0 = torn1 = 9;
                if (d < start)
                {
                    from = double.MinValue;
                    to = start;
                    return;
                }
                int b = (int)((d - start) / Span);
                if (d - start < Joint(b, far))
                    b--;
                else if (d - start >= Joint(b + 1, far))
                    b++;
                own = b * 31 + Side * 503 + (far ? 211 : 0) + 9;
                from = start + Joint(b, far);
                to = Math.Min(Half + .01, start + Joint(b + 1, far));
                double centre = (from + to) * .5;
                middle = far ? Length - centre : centre;
                double along = Along(middle);
                when = Goes(b, far, out chased);
                life = (Side == 0 ? .36 : .34) + .10 * Seed(own + 2);
                if (chased && Side == 2)
                    life *= .42;
                // Where it breaks, the ends on both sides are torn.
                bool other;
                torn0 = b == 0 ? when : Math.Min(when, Goes(b - 1, far, out other));
                torn1 = to > Half ? when : Math.Min(when, Goes(b + 1, far, out other));
                // The one beside a corner is loose at once.
                early = b == 0 && Q >= .46 && !Quiet;
                // After a small charge only a few pieces fall. The rest fades where it hangs.
                if (Growth(along) < .2 || Seed(own + 3) > (.10 + .90 * Fullness(along)) * (.62 + .38 * Power))
                {
                    early = chased = false;
                    return;
                }
                // Every one falls in its own column, so that no two cross the same words. Along the
                // top, one under a gap would only be a ghost: it sheds its needles instead.
                bool shown = Seen(middle, when + life * .45, Side) >= .40;
                falls = early || (Side == 2 ? chased || shown : shown && !chased);
            }

            // How much of the garland still hangs here. A bough is there until it breaks away.
            internal double Pine(double x)
            {
                if (U <= 0)
                    return 1;
                if (Rope)
                    return 1;
                if (Quiet)
                    return 1;
                if (Small)
                    return 1 - Smooth((U - .007) / .009);
                Find(x);
                if (from == double.MinValue)
                    return 1 - Smooth((U - .007) / .014);
                if (chased && !falls)
                    return 1 - Smooth((U - when) / .090);
                // The loose bough is there, in the same place, before the garland under it goes.
                // The other way round would be a blink.
                return early ? 1 - Smooth((U - .007) / .009) : falls ? 1 - Smooth((U - when) / .054) : 1 - Smooth((Age(x) - .045) / .155);
            }

            static double Square(double d) { return d * d; }

            // As the light passes, the garland thins at its joints, so no end is cut straight.
            // A side rope slides down into the powder at its foot. Once the loop has opened it
            // dissolves there, so that nothing crosses the low corners twice.
            internal double Sunk(double x)
            {
                double low = Side == 1 ? Length - x : x;
                // Lose the low needles gradually, while the rope is still in
                // motion. The final sweep travels several letters per frame.
                double foot = 1 - Smooth((U - .044) / .148) * (1 - Smooth((low - 120) / 130));
                return foot * (1 - Smooth((U - .091) / .185));
            }

            internal double Loosen(double x)
            {
                if (Rope)
                    return 1 - Smooth((U - .010) / .020) * (1 - Square(Unit(Math.Min(x, Length - x) / (34 + 80 * Smooth((U - .12) / .10)))));
                if (Small || Quiet)
                    return 1;
                double d = x > Half ? Length - x : x, off = Math.Min(d - from, to - d), begin = d - from < to - d ? torn0 : torn1, slow = Math.Min(.075, begin * .85);
                if (U <= 0 || from == double.MinValue)
                    return 1;
                double thin = Math.Max(Smooth((Age(x) - .004) / .080), Smooth((U - begin + slow) / slow));
                return 1 - thin * (1 - Square(Unit(off / Math.Min(20, (to - from) * .36))));
            }

            // How much of an ornament is left, counted from when the light passes.
            internal double Left(double x, double from, double over)
            {
                return U <= 0 || Quiet ? 1 : 1 - Smooth((Age(x) - from) / over);
            }

            // Enter puts the whole charge into the garland. Every lamp rises once and holds, and
            // the wave only lets it go. One rise and one fall, so that no lamp ever flashes.
            // It is nothing on the first frame.
            internal double Surge(double age)
            {
                return Smooth(U / .070) * (1 - Smooth((age - .020) / .110));
            }
        }

        static void Cascade(ref Scene s)
        {
            double live = s.Show * (1 - Smooth((s.U - .88) / .11));
            if (live < .01)
                return;
            if (s.Small)
            {
                Swags(ref s, live);
                if (s.Q > .3 && s.Side == 0)
                    Rays(ref s, live);
                return;
            }
            Shed(ref s, live);
            Wiring(ref s, live);
            Powder(ref s, live);
            Gust(ref s, live);
            Unfurl(ref s, live);
            Settle(ref s, live);
            if (s.Side == 0)
                Rays(ref s, live);
        }

        // ---- Light -------------------------------------------------------------

        // The only wide light is a small glow behind the star. The rest is in the lamps, as
        // points. Wide light is a haze on a dark page and a stain on a white one.
        static void Backlight(ref Scene s, double live)
        {
            double bright = s.Side == 0 ? s.Peak * live * Smooth((s.Q - .16) / .30) : 0;
            if (bright > .01)
                Pools.Wash(s.C, s.Half, 8, 30 + 60 * s.Power, 20 + 34 * s.Power, .55 * bright);
        }

        // ---- What falls ----------------------------------------------------------

        internal static class Loosened
        {
            internal static readonly Sprite Twig = Bake(64, 1.1, Needles);
            internal static readonly Sprite[] Cap = { Bake(48, 1.12, (x, y) => Snow(x, y, 5)), Bake(48, 1.12, (x, y) => Snow(x, y, 23)) };

            // Snow in a strong wind, torn into streaks: the shadow of it, the lit body, and the
            // same by candlelight. White snow does not show on a white page. What draws the wave
            // there is the firm cold blue on its underside, in about a third of the body.
            internal const int Kinds = 4;
            internal static readonly Sprite[] Shade = Blown(0x6391C4, 0x8FB6E0, .50), Drift = Blown(0x6391C4, 0xFFFFFF, .40), Glow = Blown(0xDE9A48, 0xFFF4D8, .52), Grain = Grains();

            static Sprite[] Blown(int under, int lit, double sun)
            {
                var set = new Sprite[Kinds];
                for (int i = 0; i < Kinds; i++)
                {
                    int salt = i * 311 + 40;
                    set[i] = Bake(96, 1, (x, y) => {
                        double r = Math.Sqrt(x * x + y * y);
                        if (r >= 1)
                            return new Tone();
                        // Powder, not hair: soft billows broken by grain, with the page showing through.
                        double bend = y + .16 * Math.Sin(x * 2.2 + i), n = .50 * Noise(x * 2.2 + 9, bend * 4.2 + 9, salt) + .22 * Noise(x * 6 + 20, bend * 10 + 20, salt + 1) + .28 * Noise(x * 26 + 40, bend * 24 + 40, salt + 2);
                        var t = Tone.Of(Mix(under, lit, Smooth(sun + .95 * y + 1.9 * (n - .5))));
                        return t.Fade(Smooth((n - .33 - .22 * r * r) * 3.4) * Smooth((1 - r) * 2.6));
                    });
                }
                return set;
            }

            // Hard grains flying with it: many fine ones, a few large, each a short dash with a cold edge.
            static Sprite[] Grains()
            {
                var set = new Sprite[Kinds];
                for (int i = 0; i < Kinds; i++)
                {
                    int salt = i * 4099 + 300;
                    set[i] = Cast(168, 1, (c, mid) => {
                        for (int k = 0; k < 210; k++)
                        {
                            int id = salt + k * 7;
                            double f = Seed(id) * 2 - 1, y = (Seed(id + 1) + Seed(id + 2) - 1) * .8, g = Seed(id + 3);
                            if (f * f + y * y > .80)
                                continue;
                            double r = .008 + .020 * g * g * g, tail = r * 1.1 * Seed(id + 4), a = .65 + .35 * Seed(id + 5);
                            c.Line(mid + f - tail, mid + y - .4 * r, mid + f + tail, mid + y - .4 * r, r + .007, 0x5C93D4, .62 * a);
                            c.Line(mid + f - tail, mid + y, mid + f + tail, mid + y, r * .92, 0xFFFFFF, a);
                        }
                    });
                }
                return set;
            }

            // The tip of a branch: needles in pairs along a brown stem, all leaning forward.
            static Tone Needles(double x, double y)
            {
                double dark = Reaches(x, y, -.95, 0, .60, 0) * 1.3, light = 9, along = 0;
                for (int k = 0; k < 18; k++)
                {
                    double at = -.80 + k * .078, side = (k & 1) * 2 - 1, turn = side * (.74 - .36 * k / 17), reach = (.50 - .16 * k / 17) * (.85 + .30 * Seed(k + 640));
                    double d = Reaches(x, y, at, 0, at + Math.Cos(turn) * reach, Math.Sin(turn) * reach);
                    if (d < light)
                    {
                        light = d;
                        along = Unit(Math.Abs(y) / .34);
                    }
                }
                var t = Tone.Of(Mix(0x124A33, 0x4C9C6C, along)).Fade(Unit((.058 - light) * 30));
                return t.Under(Tone.Of(0x6B4A2C).Fade(Unit((.050 - dark) * 30)));
            }

            // How far a point is from a straight stroke.
            static double Reaches(double x, double y, double x0, double y0, double x1, double y1)
            {
                double dx = x1 - x0, dy = y1 - y0, t = Unit(((x - x0) * dx + (y - y0) * dy) / (dx * dx + dy * dy));
                return Math.Sqrt(Square(x - x0 - dx * t) + Square(y - y0 - dy * t));
            }

            static double Square(double d) { return d * d; }

            // A cap of snow as it came off the branch: domed above, ragged and blue below.
            static Tone Snow(double x, double y, int salt)
            {
                double a = Math.Max(0, 1 - x * x), crest = -(.62 + .30 * Noise(x * 2 + 4, salt)) * Math.Pow(a, .55), under = (.22 + .42 * Noise(x * 3.4 + 8, salt + 1)) * Math.Pow(a, .5);
                double cover = Unit((y - crest) * 11) * Unit((under - y) * 9), f = Unit((under - y) / Math.Max(.2, under - crest));
                return Tone.Of(Mix(0x86A9CB, 0xFDFEFF, Smooth(f * 1.5 - .1))).Fade(cover);
            }
        }

        // An ornament lets go as the light passes: a swing away from the branch, then
        // gravity. It stays solid until it is nearly down.
        static double Drop(ref Scene s, ref double x, ref double y, int id, out double turn)
        {
            turn = 0;
            if (s.U <= 0 || s.Quiet)
                return 1;
            if (s.Rope)
            {
                // Where the end is torn there is no branch to hang on.
                double held = s.Loosen(x);
                x = s.Ride(x, 1);
                turn = .22 * Math.Sin(s.U * 21 + id) * Smooth(s.U / .10);
                // It pales with the rope where the renderer opens a gap. Solid, it would seem to blink.
                return x < 0 || x > s.Length ? 0 : held * held * s.Sunk(x);
            }
            if (s.Small)
            {
                // A lamp near the end goes with the needles round it.
                double stays = Smooth(s.Torn(Math.Abs(x - s.Half), x > s.Half) * 2.4);
                return stays * s.Swing(ref x, ref y, out turn);
            }
            if (s.gather > 0 && Math.Min(x, s.Length - x) < s.Corner)
            {
                // It stays on the length that went round the corner.
                bool far = x > s.Half;
                double lx, ly, bent, at = s.Corner - (s.Corner - Scene.Rest) * .7071, seen = Link(ref s, far, out lx, out ly, out bent);
                double off = x - (far ? s.Length - at : at), under = y - at;
                turn = bent - (far ? 1 : -1) * Math.PI / 4;
                x = lx + off * Math.Cos(turn) - under * Math.Sin(turn);
                y = ly + off * Math.Sin(turn) + under * Math.Cos(turn);
                return seen * s.Whole(lx);
            }
            if (s.Side == 0 && !s.Quiet)
            {
                // It goes down with the bough it hangs on.
                s.Find(x);
                if (s.falls)
                {
                    double bx, by, rest, lean, gone, off = x - s.middle, below = y - s.Cable0(s.middle);
                    double shown = Pose(ref s, out bx, out by, out rest, out lean, out gone);
                    turn = lean - rest;
                    x = bx + off * Math.Cos(turn) - below * Math.Sin(turn);
                    y = by + off * Math.Sin(turn) + below * Math.Cos(turn);
                    return gone >= 1 ? 0 : shown * Smooth(s.Above(x, y + 12));
                }
            }
            double wind = s.Wind(x), late = s.Late(x), begin = s.Opens(x, late), t = (Math.Max(s.Age(x), s.U - begin) - (begin < late ? 0 : .030 + .060 * Seed(id * 7 + 5))) / (s.Side == 2 && begin < late ? .20 : .30 + .10 * Seed(id * 7 + 6)), hung = x;
            // Near a corner it swings in with the garland it hangs on.
            x = s.Pull(x);
            turn = (x - hung) * .006 * Math.Cos(s.U * 26);
            if (t <= 0)
                return Math.Min(1, s.Boost(x));
            if (t >= 1)
                return 0;
            double away = 1 - (1 - t) * (1 - t);
            x += wind * (12 + 26 * Seed(id * 7 + 7)) * away * (s.Flat ? 1 : .2) - s.UpX * 210 * t * t;
            y += s.Side == 0 ? 8 * away + 180 * t * t : s.Side == 2 ? 24 * t * (1 - t) - 74 * t * t : 34 * away;
            turn += (Seed(id * 7 + 8) - .5) * 4.4 * away;
            return Math.Min(1, s.Boost(x)) * (1 - Smooth((t - .82) / .18)) * s.Inside(y + 6);
        }

        // Where the bough that was found last has come to, and how much of it is seen. It gathers
        // speed and leaves the strip still solid, never by the ends that the renderer clears.
        static double Pose(ref Scene s, out double x, out double y, out double rest, out double angle, out double t)
        {
            t = Math.Max(0, (s.U - s.when) / s.life);
            int own = s.own;
            double away = 1 - (1 - t) * (1 - t), kick = Seed(own + 4);
            x = s.Pull(s.middle + s.Wind(s.middle) * (4 + 8 * Seed(own + 5)) * away);
            y = s.Cable0(s.middle) + (s.Side == 0 ? 8 * away + (105 + 25 * kick) * t * t : (s.chased ? -14 : 40 + 40 * kick) * t - (s.chased ? 95 : 150 + 70 * kick) * t * t);
            rest = Math.Atan((s.Cable0(s.middle + 8) - s.Cable0(s.middle - 8)) / 16);
            angle = rest + (Seed(own + 6) - .5) * 1.2 * t * (.4 + .6 * t);
            double seen = Math.Min(1, s.Boost(x)) * (1 - Smooth((t - .65) / .35));
            // Along the top it ends in the air. What counts is its lowest needle on the screen, or the
            // end of the strip would cut it off along a straight line.
            return seen * s.Inside(y + 4) * (s.Side == 0 ? Smooth(Clearance(ref s, x, y, angle) * 2) : 1);
        }

        static double Clearance(ref Scene s, double x, double y, double angle)
        {
            return s.Above(x, y + Math.Abs(Math.Sin(angle)) * (s.to - s.from) * .5 + 20);
        }

        static void LetGo(ref Scene s, Sprite sprite, double x, double y, double radius, double angle, double live, int id)
        {
            double turn;
            live *= Drop(ref s, ref x, ref y, id, out turn);
            if (live > .01)
                Stamp(s.C, sprite, x, y, radius, angle + turn, live);
        }

        // The garland leaps and comes apart. It breaks at its joints, and every length of it
        // falls in one piece, with its own needles and its snow still on them. Caps of snow
        // drop off as it goes, and loose needles spray out.
        static void Shed(ref Scene s, double live)
        {
            var c = s.C;
            double first = c.First / c.Scale, last = c.Last / c.Scale, dx = -s.UpX;
            for (int end = 0; end < 2 && !s.Rope; end++)
            {
                // After a small charge the corner is still slim, and there is no bough to cut from it.
                if (s.Flat && s.Q >= .46 && !s.Quiet)
                    Corner(ref s, end == 1, live);
                double near = end == 0 ? first - 300 : s.Length - last - 300, beyond = end == 0 ? last + 300 : s.Length - first + 300;
                for (double d = Math.Max(near, s.Flat ? s.Corner : 0) + .01; d < s.Half && d < beyond; d = s.to + .01)
                {
                    s.Find(end == 0 ? d : s.Length - d);
                    if (!s.falls || s.U <= s.when && !s.early)
                        continue;
                    double x, y, rest, angle, t, a = live * Pose(ref s, out x, out y, out rest, out angle, out t);
                    // Along the bottom the gust takes it from here.
                    if (s.Side == 2 && s.U > Gale(ref s, s.middle))
                        continue;
                    int own = s.own;
                    bool far = s.middle > s.Half;
                    double half = (s.to - s.from) * .5, hang = s.Cable0(s.middle);
                    if (t >= 1 || x + half < first - 90 || x - half > last + 90)
                        continue;
                    double centre = (s.from + s.to) * .5, place = (s.Flat ? centre - s.Corner : -s.Bend - centre) + 2176 + s.CornerId(far) * 271;
                    // It loses its needles first, tips ahead, so it stays dark until it is gone.
                    // Soften just the tumbling tips, where they cross the
                    // falling crystals. The attached garland stays sharp.
                    double needles = s.Side == 0 ? .16 + .84 * Smooth(Clearance(ref s, x, y, angle)) : 1;
                    if (s.Side == 0)
                        a *= 1 - .62 * Smooth((t - .22) / .52);
                    Bough(ref s, place, s.Flat == far ? -1 : 1, s.Growth(s.Along(s.middle)) * s.Whole(x) * needles, x, y, half, angle, Smooth((s.early ? s.U : s.U - s.when) / .009) * a);
                    if (s.Bank < .35 || t <= 0)
                        continue;
                    // Loose snow slides off it.
                    for (int k = 0; k < 2; k++)
                    {
                        double at = (Seed(own + 7 + k) - .5) * 1.5 * half, size = 5 + 5 * Seed(own + 9 + k), fall = t * (1.2 + .3 * Seed(own + 11 + k));
                        if (fall < 1)
                            Stamp(c, Loosened.Cap[k], x + at, hang + (y - hang) * .6 + s.UpY * 8 + (s.Side == 0 ? 96 : -20) * fall * fall, size, size * .74,
                                  Upright(s.Side) + (Seed(own + 13 + k) - .5) * 1.6 * fall, a * Smooth(fall * 9) * (1 - Smooth((fall - .8) / .2)));
                    }
                }
            }
            // Tips of the branches come loose as well.
            int sprigs = (int)(s.Length / 64);
            for (int n = 0; n < sprigs; n++)
            {
                int id = n * 23 + s.Side * 7001 + 90000;
                double x = (n + Seed(id)) * s.Length / sprigs, own = .13 + .12 * Seed(id + 2), p = (s.Jolt(x) - .004 - .24 * Seed(id + 1)) / own;
                if (p <= 0 || p >= 1 || x < first - 200 || x > last + 200)
                    continue;
                double along = s.Along(x);
                if (Seed(id + 3) > (.10 + .90 * s.Fullness(along)) * (.35 + .65 * s.Power) || s.Growth(along) < .2)
                    continue;
                double away = 1 - (1 - p) * (1 - p), push = Seed(id + 4);
                double px = x + s.Wind(x) * (8 + 40 * Seed(id + 5)) * away + dx * 90 * p * p;
                double py = 5 + 15 * Seed(id + 6) + (s.Side == 0 ? (6 + 40 * push) * away + 96 * p * p : s.Side == 2 ? (120 + 190 * push) * p * (1 - p) : (14 + 62 * push) * away);
                double a = Math.Min(1, live * s.Boost(px)) * Smooth(p * 12) * (1 - Smooth((p - .62) / .38)) * s.Inside(py + 8);
                if (s.Side == 2)
                    a *= 1 - Smooth((s.U - Gale(ref s, px)) / .030);
                if (a < .03)
                    continue;
                Stamp(c, Loosened.Twig, px, py, 6.5 + 4 * push, Seed(id + 7) * Tau + (Seed(id + 8) - .5) * 7 * p, a);
            }
        }

        // The small Enter. One pinch of snow comes off where the garland parts.
        static void Swags(ref Scene s, double live)
        {
            var c = s.C;
            double shown = live * Smooth(s.U / .009), turn;
            for (int side = -1; side <= 1; side += 2)
            {
                if (s.Q >= .46)
                    Corner(ref s, side > 0, live);
                for (int k = 0; k < s.Lengths(side > 0); k++)
                for (int n = 0, cells = (int)Math.Ceiling((s.Cut(k + 1, side > 0) - s.Cut(k, side > 0)) / 20); n < cells; n++)
                {
                    double from = s.Cut(k, side > 0), cell = (s.Cut(k + 1, side > 0) - from) / cells, along = from + (n + .5) * cell, x = s.Half + side * along, y = s.Cable0(x), rest = Math.Atan((s.Cable0(x + 8) - s.Cable0(x - 8)) / 16);
                    if (s.Growth(along) < .04)
                        continue;
                    if (s.Swing(ref x, ref y, out turn) > 0)
                        Wire(ref s, along, side > 0, cell * .5 + .4, x, y, rest + turn, shown);
                }
            }
            for (int n = 0; n < 26 && s.Side == 0; n++)
            {
                double q = Seed(n * 5 + 811), t = (s.U - .010 - .035 * q) / (.24 + .20 * Seed(n * 5 + 812));
                if (t <= 0 || t >= 1)
                    continue;
                double away = 1 - (1 - t) * (1 - t), wide = Seed(n * 5 + 813) + Seed(n * 5 + 814) - 1, x = s.Half + wide * (8 + 24 * away), y = s.Cable0(s.Half) + 2 + (10 + 74 * Seed(n * 5 + 815)) * t * (.5 + .5 * t);
                double a = live * Smooth(t * 8) * (1 - Smooth((t - .55) / .45)), r = .7 + 1.1 * q * q;
                if (n < 4)
                    Stamp(c, Loosened.Cap[n & 1], x, y, 3.4 + 2.4 * q, 2.6 + 1.8 * q, wide + t * (q - .5) * 3, a);
                else
                {
                    c.Dot(x, y, r + .7, 0x3A82D2, .7 * a);
                    c.Dot(x, y, r, 0xFFFFFF, a);
                }
            }
        }

        [ThreadStatic] static ulong[] swatch;

        // A short piece of the garland just as it hung, needles half grown and lamps lit, turned
        // about its middle. Pieces laid end to end follow a curve.
        static void Wire(ref Scene s, double along, bool far, double half, double x, double y, double angle, double alpha)
        {
            var c = s.C;
            var cloth = s.Cloth;
            int strength = (int)(256 * Math.Min(1, alpha) + .5), width = cloth.Width, rows = cloth.Rows, corner = s.CornerId(far), way = far ? -1 : 1;
            double fit = cloth.Scale / c.Scale, co = Math.Cos(angle), si = Math.Sin(angle), hx = half * c.Scale, hy = (cloth.Middle - 1) / fit;
            double cx = x * c.Scale - .5, cy = y * c.Scale, ex = Math.Abs(co) * hx + Math.Abs(si) * hy, ey = Math.Abs(si) * hx + Math.Abs(co) * hy;
            int left = Math.Max(c.First, (int)Math.Ceiling(cx - ex)), right = Math.Min(c.Last, (int)(cx + ex)), top = Math.Max(0, (int)Math.Ceiling(cy - ey)), bottom = Math.Min(c.Height - 1, (int)(cy + ey));
            if (strength < 4 || left > right || top > bottom)
                return;
            // Put it together once as it hangs, then turn the finished piece.
            double place = s.Half - along - s.Corner + 2176 + corner * 271;
            int middle = (int)Math.Floor(place * cloth.Scale), tw = (int)(half * cloth.Scale) + 2, wide = 2 * tw + 2;
            if (swatch == null || swatch.Length < wide * rows)
                swatch = new ulong[wide * rows];
            ulong[] art = swatch, runner = cloth.Runner, leaf = cloth.Leaf;
            int[] sprout = Pools.Sprout, soft = Pools.Soft, settle = Pools.Settle, frosting = cloth.Frosting, pixels = c.Pixels;
            Array.Clear(art, 0, wide * rows);
            for (int i = 0; i < wide; i++)
            {
                double at = (middle + i - tw + .5) / cloth.Scale, here = along - (at - place);
                double grown = s.Growth(Math.Abs(here)) * s.Torn(here, far);
                if (grown < .04)
                    continue;
                int texel = (middle + i - tw) % width, k = (int)(at / Garland.Period) * Garland.LampCount + cloth.LampOf[texel], limit = Math.Min(Pools.Grown, (int)(grown * 262));
                int p0 = Math.Min(Pools.Most, (int)(256 * s.LampPower(k, corner))), p1 = Math.Min(Pools.Most, (int)(256 * s.LampPower(k + 1, corner)));
                int age = limit + 256, fresh = Math.Min(limit, (int)(s.Bank * 300)) + 256;
                bool slim = limit <= cloth.Thickens[texel];
                for (int j = (slim ? cloth.Low : cloth.First)[texel], end = (slim ? cloth.High : cloth.Final)[texel], q = texel * rows + j, r = i * rows + j; j <= end; j++, q++, r++)
                    art[r] = slim ? Thin(Lamplit(runner[q], p0, p1, soft), sprout[age - cloth.Shoot[q]])
                                  : Dusted(Grown(Lamplit(runner[q], p0, p1, soft), Lamplit(leaf[q], p0, p1, soft), sprout[age - cloth.Born[q]]), (uint)frosting[q], settle[fresh - cloth.Rise[q]]);
            }
            int ax = (int)(co * fit * way * 65536), ay = (int)(-si * fit * 65536), bx = (int)(si * fit * way * 65536), by = (int)(co * fit * 65536), reach = (int)(hx * fit * 65536), tall = (rows - 2) << 16;
            // Counted from the middle in whole steps, so it does not matter where a clip begins.
            int ox = (int)Math.Floor(cx), oy = (int)Math.Floor(cy), slip = (int)((place * cloth.Scale - middle - .5) * 65536) + (tw << 16);
            int u0 = (int)((ox - cx) * ax + (oy - cy) * bx), v0 = (int)((ox - cx) * ay + (oy - cy) * by) + (cloth.Middle << 16);
            for (int j = top; j <= bottom; j++)
            {
                int u = u0 + (left - ox) * ax + (j - oy) * bx, v = v0 + (left - ox) * ay + (j - oy) * by, p = c.Origin + left * c.Along + j * c.Inward;
                for (int i = left; i <= right; i++, p += c.Along, u += ax, v += ay)
                {
                    if ((uint)v >= (uint)tall || u < -reach || u > reach)
                        continue;
                    int w = u + slip, q = (w >> 16) * rows + (v >> 16);
                    ulong f = (ulong)(w >> 8 & 255), k = (ulong)(v >> 8 & 255), a = art[q], b = art[q + rows], e = art[q + 1], g = art[q + rows + 1];
                    if ((a | b | e | g) != 0)
                        Lay(pixels, p, (((a * (256 - f) + b * f) >> 8 & Lanes) * (256 - k) + ((e * (256 - f) + g * f) >> 8 & Lanes) * k) >> 8 & Lanes, (ulong)strength);
                }
            }
        }

        // The length that went round a corner. It springs straight as it comes out, and falls
        // when the light has reached it.
        static void Corner(ref Scene s, bool far, double live)
        {
            double x, y, angle, bend = s.Bend * .5, a = live * Link(ref s, far, out x, out y, out angle) * Smooth(s.U / .009);
            if (a > .01)
                Bough(ref s, 2176 + s.CornerId(far) * 271 - bend, far ? -1 : 1, s.Growth(s.Laid(-bend, far)) * s.Whole(x), x, y, bend, angle, a);
        }

        // Where the middle of that length is, and how much of it is seen. At a full charge it is
        // drawn in with the ends on either side of it, and links them until it falls.
        static double Link(ref Scene s, bool far, out double x, out double y, out double angle)
        {
            int own = 977 + s.Side * 31 + (far ? 7 : 0);
            double end = far ? s.Length : 0, at = s.Corner - (s.Corner - Scene.Rest) * .7071, t = Math.Max(0, (s.U - s.Late(end) - .040 - .04 * Seed(own)) / .38);
            double drawn = Unit(s.gather / 40), reach = at + (88 - at) * drawn, deep = at + (Math.Max(at, Math.Min(98, s.C.Depth - 26)) - at) * drawn;
            double away = 1 - (1 - t) * (1 - t), sprung = Smooth(s.U / .13) * (1 - drawn), kept = s.Pull(far ? s.Length - at : at);
            x = kept + ((far ? s.Length - reach : reach) - kept) * drawn - s.Wind(end) * 14 * away;
            y = deep - 6 * sprung + (s.Side == 0 ? 8 * away + 175 * t * t : 60 * (1 - drawn) * t - 170 * t * t);
            angle = (far ? 1 : -1) * (Math.PI / 4 * (1 - .8 * sprung) + (Seed(own + 1) - .3) * .8 * t);
            return t >= 1 ? 0 : Math.Min(1, s.Boost(x)) * (1 - Smooth((t - .84) / .16)) * s.Inside(y + 4);
        }

        // One length of the garland, turned about its middle. It is cut from the same cloth at
        // the same place as the one that hung there, so nothing changes when it breaks away.
        static void Bough(ref Scene s, double place, int way, double growth, double x, double y, double half, double angle, double alpha)
        {
            int strength = (int)(256 * Math.Min(1, alpha) + .5);
            if (strength < 4)
                return;
            var c = s.C;
            var cloth = s.Cloth;
            int width = cloth.Width, rows = cloth.Rows;
            double fit = cloth.Scale / c.Scale, co = Math.Cos(angle), si = Math.Sin(angle), hx = half * c.Scale, hy = (cloth.Middle - 1) / fit;
            double cx = x * c.Scale - .5, cy = y * c.Scale, ex = Math.Abs(co) * hx + Math.Abs(si) * hy, ey = Math.Abs(si) * hx + Math.Abs(co) * hy;
            int left = Math.Max(c.First, (int)Math.Ceiling(cx - ex)), right = Math.Min(c.Last, (int)(cx + ex)), top = Math.Max(0, (int)Math.Ceiling(cy - ey)), bottom = Math.Min(c.Height - 1, (int)(cy + ey));
            if (left > right || top > bottom)
                return;
            var art = s.Bank > .5 ? cloth.Lit : cloth.Bare;
            int full = Math.Min(Pools.Grown, (int)(growth * 262)), ax = (int)(co * fit * way * 65536), ay = (int)(-si * fit * 65536), bx = (int)(si * fit * way * 65536), by = (int)(co * fit * 65536);
            // Columns are counted from the middle of the bough, and rows from the top of the cloth.
            int origin = (int)(place * cloth.Scale) % width, reach = (int)(hx * fit * 65536), tall = (rows - 2) << 16, rag = (int)(Math.Min(20, half * .72) * cloth.Scale * 65536);
            double overU = ax == 0 ? 0 : 1.0 / ax, overV = ay == 0 ? 0 : 1.0 / ay;
            int ox = (int)Math.Floor(cx), oy = (int)Math.Floor(cy);
            int u0 = (int)((ox - cx) * ax + (oy - cy) * bx), v0 = (int)((ox - cx) * ay + (oy - cy) * by) + (cloth.Middle << 16);
            int[] sprout = Pools.Sprout, pixels = c.Pixels;
            byte[] born = cloth.Born, shoot = cloth.Shoot;
            for (int j = top; j <= bottom; j++)
            {
                // Counted from the middle in whole steps, so it does not matter where a clip begins.
                int u = u0 + (left - ox) * ax + (j - oy) * bx, v = v0 + (left - ox) * ay + (j - oy) * by;
                double begin = 0, stop = right - left;
                Narrow(u, overU, -reach, reach, ref begin, ref stop);
                Narrow(v, overV, 0, tall, ref begin, ref stop);
                if (begin > stop)
                    continue;
                int skip = Math.Max(0, (int)begin - 1), finish = Math.Min(right, left + (int)stop + 1);
                u += skip * ax;
                v += skip * ay;
                int p = c.Origin + (left + skip) * c.Along + j * c.Inward;
                for (int i = left + skip; i <= finish; i++, p += c.Along, u += ax, v += ay)
                {
                    if ((uint)v >= (uint)tall || u < -reach || u > reach)
                        continue;
                    int texel = origin + (u >> 16);
                    texel += texel < 0 ? width : texel >= width ? -width : 0;
                    int q = texel * rows + (v >> 16), r = texel + 1 == width ? v >> 16 : q + rows;
                    uint a = (uint)art[q], b = (uint)art[r], e = (uint)art[q + 1], g = (uint)art[r + 1];
                    if ((a | b | e | g) == 0)
                        continue;
                    int share = strength, near = reach - Math.Abs(u);
                    if (near < rag || full < 290)
                    {
                        // Ragged ends: the last needles to grow are the first to go.
                        int limit = full, grown = born[q];
                        if (near < rag)
                        {
                            double rest = (double)near / rag;
                            limit = (int)(full * rest * rest);
                            share = (int)(share * Math.Min(1, rest * 3.4));
                        }
                        if ((uint)cloth.Runner[q] != 0)
                            grown = Math.Min(grown, shoot[q]);
                        share = share * sprout[limit + 256 - grown] >> 8;
                        if (share < 4)
                            continue;
                    }
                    uint f = (uint)(u >> 8 & 255), k = (uint)(v >> 8 & 255), h = 256 - f, m = 256 - k;
                    ulong w = (Spread(a) * h + Spread(b) * f) >> 8 & Lanes, z = (Spread(e) * h + Spread(g) * f) >> 8 & Lanes;
                    Over(pixels, p, Gather((w * m + z * k) >> 8 & Lanes), share);
                }
            }
        }

        // ---- Lamps and rays --------------------------------------------------------

        // The wire outlasts the pine. All its lamps burn at their brightest, in the loop the four
        // garlands make, and go out in order: one front leaves the star, runs along the top both
        // ways and down both sides, and along the bottom the gust takes the rest.
        static double Quench(ref Scene s, double x)
        {
            if (s.Side == 0)
                return .190 + .070 * Math.Abs(x - s.Half) / s.Half;
            if (s.Side == 2)
                return Gale(ref s, x) - .040;
            return .260 + .055 * (s.Side == 1 ? x : s.Length - x) / s.Length;
        }

        // The renderer cuts gaps into the edge. A lamp slides along its wire to a place near by
        // that will stay in sight.
        static double Haven(ref Scene s, double x)
        {
            double best = -1, shift = 0, soon = s.Side == 2 ? .22 : .15, later = s.Side == 2 ? .33 : .23;
            for (int k = 0; k < 5; k++)
            {
                double off = (k + 1) / 2 * 15 * ((k & 1) == 0 ? 1 : -1), seen = Math.Min(s.Seen(x + off, soon, s.Side), s.Seen(x + off, later, s.Side)) - .002 * Math.Abs(off);
                if (seen > best)
                {
                    best = seen;
                    shift = off;
                }
            }
            return shift;
        }

        static void Burn(ref Scene s, double x, double y, double size, double tilt, double power, int lamp, int id, double live)
        {
            var c = s.C;
            double off = y - s.Cable0(x), rest = x, turn = 0, shown = s.Show, age = s.U - Quench(ref s, x) - .012 * Seed(id), up = Smooth(s.U / .070);
            if (s.gather > 0 && Math.Min(x, s.Length - x) < s.Corner)
                shown *= Drop(ref s, ref x, ref y, id, out turn);
            else
            {
                x = s.Hung(x);
                if (s.U > .02)
                    x += Haven(ref s, x) * Smooth((s.U - .02) / .11);
                y = s.Cable0(x) + off;
            }
            // Let the glass dim behind the departing spark. Replacing a lit
            // bulb with the tiny spark in one frame used to make a hard cut.
            if (age > 0 && Seed(id + 2) < .34)
                Loose(ref s, x, y, lamp, age, live);
            shown *= 1 - Smooth((age + .052) / .130);
            if (shown < .01)
                return;
            // It rises once, holds, and goes out once.
            double stand = Upright(s.Side) + Math.PI + tilt + turn, warm = Math.Min(1, power * (1 + .6 * up));
            size *= 1 + .16 * up;
            if (up < 1)
            {
                double before = shown * (1 - up);
                Pools.Light(c, x, y, (8 + 4.5 * power) * size, warm * before);
                Stamp(c, Glass.Bulb, x, y, 2.35 * size, stand, Math.Min(1, before * (.35 + power)));
                c.Dot(x, y, 1.25 * size, Dyed(0xFFFDF2), Math.Min(1, warm * 1.25) * before);
            }
            double lit = up * shown * (.35 + .65 * s.Power);
            // As the fir goes the glass is seen whole. The bloom stays small: spread out, it would stain a white page.
            double whole = Smooth((s.U - .04) / .10);
            Pools.Light(c, x, y, (11 + 4 * whole) * size, lit);
            Stamp(c, Glass.Fairy, x, y, (4.6 + 4.2 * Seed(id + 1) + 2.6 * whole) * size, stand, up * shown);
        }

        // The wire itself, seen where the pine has gone.
        static void Wiring(ref Scene s, double live)
        {
            if (s.Quiet || s.U < .05)
                return;
            var c = s.C;
            const double Step = 12;
            double start = Math.Max(s.Bare, s.Flat ? s.Corner : 0), first = Math.Max(start, c.First / c.Scale - Step), last = Math.Min(s.Length - start, c.Last / c.Scale + Step);
            int from = (int)Math.Floor(first / Step), to = (int)Math.Ceiling(last / Step);
            for (int k = from; k < to; k++)
            {
                double x = k * Step, a = live * Smooth((s.U - .05) / .06) * (1 - Smooth((s.U - Quench(ref s, x)) / .05)) * Unit(s.Growth(s.Along(x)) * 2 - .6);
                if (a > .02)
                    c.Line(x, s.Cable0(x), x + Step, s.Cable0(x + Step), .5, Dyed(0x4A3B22), .7 * a);
            }
        }

        // A lamp that has come off its wire, still lit. It turns over as it falls: down from the
        // top, down along the sides, and up and over from the bottom. There are three sizes.
        static void Loose(ref Scene s, double x, double y, int id, double age, double live)
        {
            int k = id * 37 + s.Side * 53, grade = Seed(k) < .46 ? 0 : Seed(k) < .82 ? 1 : 2;
            double life = .30 + .05 * grade + .10 * Seed(k + 1), p = age / life, px, py, ox, oy;
            if (p >= 1)
                return;
            Flight(ref s, x, y, k, p, out px, out py);
            double a = Math.Min(1, live * s.Boost(px)) * (1 - Smooth((p - .70) / .30)) * s.Inside(py) * (1 - Smooth(p * 4) * (1 - s.Clear(px, py)));
            if (a < .02)
                return;
            var c = s.C;
            double radius = (grade == 0 ? 2.7 : grade == 1 ? 3.9 : 5.6) * (.75 + .25 * s.Power), hx = px, hy = s.Hold(px, py);
            // A short tail along its own path, thinner where it has been.
            for (int n = 1; n <= 3; n++)
            {
                Flight(ref s, x, y, k, Math.Max(0, p - .045 * n), out ox, out oy);
                oy = s.Hold(ox, oy);
                c.Line(ox, oy, hx, hy, 1.3 - .3 * n, Dyed(0xD87A14), a * (.52 - .14 * n));
                hx = ox;
                hy = oy;
            }
            py = s.Hold(px, py);
            Pools.Light(c, px, py, radius * 1.5, .45 * a);
            Stamp(c, Glass.Fairy, px, py, radius, radius, Upright(s.Side) + (Seed(k + 4) - .5) * (1.6 + 8 * p), a, s.Lean(px));
        }

        // Where a loose lamp is after this part of its life.
        static void Flight(ref Scene s, double x, double y, int k, double p, out double px, out double py)
        {
            double away = 1 - (1 - p) * (1 - p), hurry = Seed(k + 2), kick = Seed(k + 3), strong = .35 + .65 * s.Power;
            px = x + s.Wind(x) * (6 + 44 * hurry) * strong * away - s.UpX * (12 * p + 150 * p * p);
            py = y + strong * (s.Side == 0 ? 10 * away + (70 + 80 * kick) * p * p : s.Side == 2 ? (130 + 110 * kick) * p - (150 + 110 * kick) * p * p : (10 + 48 * kick) * away);
        }

        // One tapering ray of light, straight on the screen however the strip is
        // lifted. Every column works out its own piece, so no joint can show.
        static void Ray(ref Scene s, double x, double y, double angle, double length, double width, double halo, double alpha)
        {
            var c = s.C;
            if (alpha < .01 || length < 2)
                return;
            double co = Math.Cos(angle), si = Math.Sin(angle), edge = width + halo;
            double x0 = Math.Min(x, x + co * length) - edge, x1 = Math.Max(x, x + co * length) + edge;
            int left = Math.Max(c.First, (int)(x0 * c.Scale)), right = Math.Min(c.Last, (int)(x1 * c.Scale));
            double inv = 1 / c.Scale, over = 1 / length;
            bool steep = Math.Abs(co) < .30;
            // Gold with a darker edge, and white only where it is hottest. White light on a
            // white page would not be there at all.
            int low = Dyed(Dawn), gold = Dyed(0xFFC04A), rim = Dyed(0xC07A16);
            for (int i = left; i <= right; i++)
            {
                double px = (i + .5) * inv, dx = px - x, shift = s.Lifted(px), top, foot;
                if (steep)
                {
                    top = Math.Min(y, y + si * length) - edge;
                    foot = Math.Max(y, y + si * length) + edge;
                }
                else
                {
                    double f0 = Unit(1 - dx / co * over), mid = y + dx * si / co, span = (width * f0 + halo * f0 + 1) / Math.Abs(co);
                    top = mid - span;
                    foot = mid + span;
                }
                int from = Math.Max(0, (int)((top - shift) * c.Scale)), to = Math.Min(c.Height - 1, (int)((foot - shift) * c.Scale) + 1);
                if (from > to)
                    continue;
                double gain = s.Gain(px), boost = alpha / Math.Max(.36, gain), hot = Smooth((Math.Min(1, boost) * gain - .16) / .62);
                int p = c.Origin + i * c.Along + from * c.Inward;
                for (int j = from; j <= to; j++, p += c.Inward)
                {
                    double dy = (j + .5) * inv + shift - y, t = (dx * co + dy * si) * over;
                    if (t <= 0 || t >= 1)
                        continue;
                    double f = 1 - t, across = Math.Abs(dy * co - dx * si), half = width * f * f + .30, body = Unit((half + .55 - across) * c.Scale + .5);
                    double soft = Math.Max(0, 1 - across / (halo * f + .6)), glow = soft * soft * f * f, a = boost * (body * Math.Min(1, 2.2 * f) + .26 * glow);
                    if (a > .004)
                    {
                        double heart = Unit((half * .52 - across) * c.Scale + .5), inner = Unit((half - across) * c.Scale + .5);
                        c.Blend(p, Mix(low, Mix(Mix(rim, gold, inner), 0xFFFFFF, heart * Math.Min(1, 1.5 * f) * hot), body), (int)(255 * Math.Min(1, a)));
                    }
                }
            }
        }

        // The brightest instant the theme has. Two rays run far along the top edge.
        // The rest open like a fan. A small charge has a small star.
        static void Rays(ref Scene s, double live)
        {
            var c = s.C;
            double here = Smooth((s.Q - .16) / .30), bright = s.Peak * live * here;
            if (bright < .01)
                return;
            // No ray may outshine its own star when a gap opens over it.
            bright *= Math.Min(1, s.Gain(s.Half) * 1.3);
            double y = 20 + s.Line, open = Smooth((s.U - .008) / .070), power = s.Power, room = c.Depth - y - 8;
            // No ray is longer than a hand. A long straight one looks ruled.
            double far = (56 + 94 * power) * (.20 + .80 * open), src = s.Hold(s.Half, y);
            Pools.Pool(c, s.Half, src, 18 + 44 * power * open, 18 + 30 * power * open, .85 * bright);
            for (int k = 0; k < 2; k++)
            {
                double turn = k == 0 ? 0 : Math.PI, side = k == 0 ? 1 : -1;
                Ray(ref s, s.Half, y, turn, far * .62, 1.5 + 2.2 * power, 4 + 10 * power, bright);
                if (power < .2)
                    continue;
                Ray(ref s, s.Half, y, Math.PI / 2 - side * 1.20, far, 1.1 + 1.9 * power, 3 + 8 * power, .95 * bright);
                Ray(ref s, s.Half, y, Math.PI / 2 - side * .84, far * .80, .8 + 1.4 * power, 2 + 6 * power, .85 * bright);
                Ray(ref s, s.Half, y, Math.PI / 2 - side * .43, far * .92, .8 + 1.4 * power, 2 + 5 * power, .85 * bright);
            }
            Ray(ref s, s.Half, y, Math.PI / 2, Math.Min(26 + 120 * power * open, room), 1.0 + 2.4 * power, 4 + 12 * power, bright);
            Ray(ref s, s.Half, y, -Math.PI / 2, Math.Min(24, y - 8), 1.4, 5, bright);
            // Motes caught in the long rays.
            int motes = (int)(26 * power);
            for (int k = 0; k < motes; k++)
            {
                double at = (Seed(k * 7 + 31) * 2 - 1), x = s.Half + at * s.Half * .86 * power, my = s.Cable0(x) + (Seed(k * 7 + 32) - .5) * 9 * (1 - Math.Abs(at));
                double wink = Lobe(s.U - .085 - .075 * Math.Abs(at) - .02 * Seed(k + 33), .030);
                Glint(c, x, s.Hold(x, my), 3.5 + 5.5 * Seed(k * 7 + 34), .3 * at, Dyed(Candle), live * wink * Math.Min(1, s.Boost(x)));
            }
        }

        // ---- Snow --------------------------------------------------------------

        // Snow slides from the branches as separate grains. Close together they are
        // powder. Apart they are glitter, each turning its own bright face.
        static void Powder(ref Scene s, double live)
        {
            var c = s.C;
            if (s.Side == 2 || s.U > .36)
                return;
            int heaps = (int)(s.Length / (s.Quiet ? 70 : 24));
            double some = .22 + .78 * s.Power, first = c.First / c.Scale - 130, last = c.Last / c.Scale + 130;
            for (int h = 0; h < heaps; h++)
            {
                int id = h * 61 + s.Side * 4001 + 20000;
                double x = (h + Seed(id)) * s.Length / heaps, start = s.Age(x) + .024 - .050 * Seed(id + 1);
                if (Seed(id + 2) > some || start <= 0 || x < first || x > last || s.Growth(s.Along(x)) < .3)
                    continue;
                double heavy = Seed(id + 3), y = 7 + 9 * Seed(id + 4), wind = s.Wind(x);
                int grains = (int)((9 + 62 * heavy * heavy) * (.35 + .65 * s.Power));
                double drop = 16 + (c.Depth - 62) * (.34 + .66 * heavy), lean = (Seed(id + 5) - .5) * 26;
                for (int k = 0; k < grains; k++)
                {
                    int n = id * 13 + k * 5;
                    double q = Seed(n), life = .12 + .15 * q, t = (start - .060 * Seed(n + 1) * heavy) / life;
                    if (t <= 0 || t >= 1)
                        continue;
                    double loose = 1 - (1 - t) * (1 - t), wide = Seed(n + 2) + Seed(n + 3) - 1, deep = .25 + .75 * Seed(n + 4), px = x, py = y;
                    double fall = drop * deep * t * (.60 + .40 * t) + 9 * t, off = wide * (6 + 26 * loose) + (lean + wind * 18 * q) * loose;
                    px += s.Flat ? off : -s.UpX * fall * 1.25;
                    py += s.Flat ? fall : (8 + 74 * Seed(n + 6) * s.Power) * loose + Math.Abs(off) * .5;
                    // Glitter: dull most of the time, then a face turns to the light.
                    double face = .5 + .5 * Math.Sin(s.U * (24 + 26 * q) + q * 40), lit = .55 + .45 * face * face;
                    double a = live * (1 - Smooth((t - .60) / .40)) * Smooth(t * 14) * s.Inside(py) * s.Clear(px, py);
                    if (a < .03)
                        continue;
                    py = s.Hold(px, py);
                    double size = Seed(n + 5), r = .62 + .85 * size * size + .45 * face * face * q;
                    c.Dot(px, py, r + .68, 0x3A82D2, .74 * a);
                    c.Dot(px, py, r, 0xFFFFFF, a * lit);
                }
            }
        }

        // When the gust gets to a place. The light that ran down the right side goes on as wind:
        // along the bottom from right to left, and then up the left side.
        internal static double Gale(ref Scene s, double x)
        {
            double far = x / s.Length;
            return s.Side == 1 ? .175 + .115 * far : s.Side == 2 ? .285 + .205 * far : .485 + .175 * far;
        }

        // Where a group of candles stands.
        static double Stand(ref Scene s, int g, int groups)
        {
            return s.Length * (g + .5) / groups + (g == groups / 2 ? 0 : (Seed(g * 5 + 1) - .5) * 90);
        }

        // The climax. One body of snow travels the whole way, dense and nearly white at the front,
        // blue only on the side away from the light, with loose glitter behind it. Near each
        // group of candles the flames stream into it and turn it gold.
        static void Gust(ref Scene s, double live)
        {
            if (s.Side == 0 || s.Quiet || s.Q < .46)
                return;
            var c = s.C;
            double begin = Gale(ref s, 0), pace = s.Length / (Gale(ref s, s.Length) - begin), nose = (s.U - begin) * pace;
            if (s.Side == 1)
            {
                Eddy(ref s, live, s.Length * .66, s.Length, .30);
                return;
            }
            if (s.U < begin - .02 || s.U > begin + s.Length / pace + .28)
                return;
            Eddy(ref s, live, 0, s.Side == 3 ? s.Length * .62 : s.Length, 1);
            double Long = s.Side == 2 ? 1000 : 700;
            double build = .50 + .50 * s.Power, climb = s.Side == 3 ? Smooth((s.U - begin - .02) / .12) : 0;
            if (nose < -20 || climb >= 1)
                return;
            if (nose - Long > s.Length + 60)
            {
                // The snow has gone by. What it carried still has to settle.
                if (s.Side == 2)
                    Cargo(ref s, live);
                return;
            }
            int groups = Math.Max(1, (int)(s.Length / 560)) | 1, count = (int)(190 * Long / 700 * (.4 + .6 * build));
            double first = c.First / c.Scale - 110, last = c.Last / c.Scale + 110;
            int start = (int)Math.Floor((first - 204) / Pace), cells = (int)Math.Ceiling((last + 204) / Pace) - start + 1;
            double[] rooms = Rooms(ref s, start, cells);
            bool loaded = s.Side != 2;
            for (int i = 0; i < count; i++)
            {
                // What the gust carries lies in the snow: over the body of it and under the loose grain.
                if (!loaded && i >= count * .62)
                {
                    loaded = true;
                    Cargo(ref s, live);
                }
                // Shadow low down, then lit streaks, then the hard grains.
                int id = i * 17 + 61000, layer = i < count * .22 ? 0 : i < count * .62 ? 1 : 2;
                // Spread evenly, not by chance: the front crosses a hundred units in a frame, and a thin
                // place in it would be seen as a flicker.
                double q = (i * .754878 + .31) % 1, lag = layer == 0 ? 70 + (Long - 70) * q : Long * Math.Pow(q, 1.15), x = nose - lag * (1 + .5 * climb);
                if (x < first || x > last)
                    continue;
                // One billow for each group of candles. It comes down to the floor before a gap and ends
                // there in torn, grainy snow.
                double cell = Math.Max(0, Math.Min(cells - 1.001, x / Pace - start)), part = cell - (int)cell;
                double room = rooms[(int)cell] * (1 - part) + rooms[(int)cell + 1] * part, full = Smooth(room / 80);
                double free = Smooth((room - (layer == 2 ? 0 : 8) - 20 * Seed(id + 6)) / 22);
                if (free < .02)
                    continue;
                // The front rears up steeply and sinks away behind.
                double rear = Smooth((lag + 30) / 80), crest = (26 + 92 * rear * Math.Exp(-lag / (Long * .4))) * build * (1 - .45 * climb), high = (i * .569840 + .17) % 1;
                high = layer == 0 ? .30 * high : layer == 1 ? .95 * high : .10 + 1.12 * high;
                crest *= .15 + .85 * full;
                // The dense part stays low, under the lines that are being written. Only loose grain flies
                // over the candles. The renderer lifts the edge as well, so what counts is the height on
                // the screen. No two billows are alike: the middle one is long and low.
                double up = s.Side == 2 ? s.Lifted(x) : 0, calm = s.Side == 2 ? 1 - .34 * Lobe(x - s.Half, s.Length * .20) : 1;
                double body = s.Side == 2 ? Math.Min(crest, Math.Max(10, 58 - up)) : Math.Min(crest, 40), thin = s.Side == 2 ? .52 + .48 * Unit(body / 40) : 1;
                double y = 15 - 4 * (1 - thin) + (layer == 2 ? crest * calm : body) * high + Math.Sin(s.U * 26 + i * 1.7) * 2;
                double a = live * free * (1 - climb) * s.Inside(y + 14) * Math.Min(1, s.Boost(x));
                // The torn ends thin out as soon as the front has gone, and draw the billow together.
                a *= 1 - (1 - Smooth(room / 110)) * Smooth((lag - 60) / 230);
                // It thins out behind over five or six frames. About six stamps lie on each other, so to
                // see half of the snow go, each of them has to lose far more than half. The white goes
                // first. What is left behind it is in its own shadow.
                double left = 1 - Smooth((lag / Long - (layer == 0 ? .46 : .38)) / .54);
                a *= layer == 2 ? left : 1.5 * (1 - Math.Pow(1 - .98 * left, .28));
                // A fast crest crosses the same patch as the rising bough and
                // its snow. Keep the dense cloud low and thin it continuously
                // toward the spray so they read as one sweep of light.
                a *= .42 + .58 * Smooth(lag / 140);
                double spray = Smooth((y + up - 29) / 48);
                a *= layer == 2 ? .80 - .68 * spray : .82 - .69 * spray;
                if (a < .03)
                    continue;
                double wide = (30 + 34 * Seed(id + 2)) * (.7 + .3 * build) * (.55 + .45 * full), lean = (.50 * (1 - lag / 120) * high - .10) * (lag < 120 ? 1 : .4);
                int kind = i % Loosened.Kinds;
                if (layer == 0)
                    Stamp(c, Loosened.Shade[kind], x, y - 9 * thin, wide * 1.30, wide * .62 * thin, lean, .32 * a);
                else if (layer == 2)
                    Stamp(c, Loosened.Grain[kind], x - 26 * Seed(id + 5), y, wide * 1.2, wide * .84, lean, a);
                else
                {
                    // Snow near a group of candles takes their colour as it passes.
                    double gold = 0;
                    for (int g = 0; g < groups && s.Side == 2; g++)
                    {
                        double at = Stand(ref s, g, groups), past = s.U - Gale(ref s, at);
                        gold = Math.Max(gold, (1 - Smooth((Math.Abs(x - at) - 50) / 100)) * Smooth((past + .055) / .030) * (1 - Smooth((past - .035) / .050)));
                    }
                    gold *= .35 + .65 * (1 - Unit(high));
                    if (gold < .97)
                        Stamp(c, Loosened.Drift[kind], x, y, wide * 1.12, wide * .62 * thin, lean, .92 * a);
                    if (gold > .03)
                        Stamp(c, Loosened.Glow[kind], x, y, wide * 1.12, wide * .62 * thin, lean, .92 * a * gold);
                }
            }
        }

        // The garland along the bottom goes with the gust. As the front reaches a bough it is lifted
        // out of the pose it hung in, and rolls along low in the snow with its ornament until the
        // billow comes down. So nothing appears that was not there, and every place clears once.
        static void Cargo(ref Scene s, double live)
        {
            var c = s.C;
            double first = c.First / c.Scale, last = c.Last / c.Scale;
            var held = s;
            for (int end = 0; end < 2; end++)
            {
                double near = end == 0 ? first - 380 : s.Length - last - 380, beyond = end == 0 ? last + 380 : s.Length - first + 380;
                for (double d = Math.Max(near, s.Flat ? s.Corner : 0) + .01; d < s.Half && d < beyond; d = held.to + .01)
                {
                    held.Find(end == 0 ? d : s.Length - d);
                    double met = Gale(ref s, held.middle), past = s.U - met;
                    if (past <= 0 || !held.falls)
                        continue;
                    int own = held.own;
                    double k = past / (.230 + .045 * Seed(own + 21));
                    if (k >= 1)
                        continue;
                    double x, y, rest, angle, t;
                    held.U = met;
                    double a = live * Pose(ref held, out x, out y, out rest, out angle, out t) * (1 - Smooth((k - .66) / .34));
                    held.U = s.U;
                    if (t >= 1 || a < .02)
                        continue;
                    bool far = held.middle > s.Half;
                    double half = (held.to - held.from) * .5, centre = (held.from + held.to) * .5, place = (s.Flat ? centre - s.Corner : -s.Bend - centre) + 2176 + s.CornerId(far) * 271;
                    double away = 1 - (1 - k) * (1 - k), lift = Math.Sin(Math.PI * Math.Pow(k, .6)), late = Seed(own + 22);
                    x += (16 + 40 * late) * away * Smooth((s.Length - held.middle - 130) / 220);
                    y += (3 + 7 * Seed(own + 23)) * lift;
                    angle += (Seed(own + 24) - .35) * .8 * away;
                    if (x + half < first - 40 || x - half > last + 40)
                        continue;
                    // It loses its needles as it settles, tips first. Fading alone would leave a grey ghost on white.
                    double grown = s.Growth(s.Along(held.middle)) * s.Whole(x);
                    Bough(ref s, place, s.Flat == far ? -1 : 1, grown * (1 - .86 * Smooth((k - .26) / .66)), x, y, half, angle, a);
                    double pin = (Seed(own + 25) - .5) * half, bx = x + pin * Math.Cos(angle), by = y + 5 + pin * Math.Sin(angle), turn = Upright(2) + 2.4 * away * (late - .3);
                    a *= Math.Min(1, s.Boost(bx)) * Smooth((grown - .3) / .4);
                    if (own % 3 == 0)
                    {
                        c.Dot(bx - s.UpX * 1.4, by - s.UpY * 1.4, 9.5, Dyed(0x04140F), .34 * a * Smooth(k * 9));
                        Stamp(c, Glass.Baubles[(int)(late < .7 ? Bauble.Ruby : Bauble.Gilt)], bx, by, 7.6, turn, a * Smooth(k * 9));
                    }
                    else if (own % 3 == 1)
                        Stamp(c, Glass.Holly, bx, by, 10.5, turn, a * Smooth(k * 9));
                }
            }
        }

        [ThreadStatic] static double[] spare;
        const double Pace = 12;

        // The renderer cuts gaps into the edge, and snow in a gap would be a flat grey slab. This
        // is how far each place is from the nearest gap, up to 200, so a billow can end before it.
        // A place that is only beginning to pale counts as near one. So the snow draws back while
        // a gap opens, and does not go out all at once when it is there.
        static double[] Rooms(ref Scene s, int from, int count)
        {
            if (spare == null || spare.Length < count)
                spare = new double[count + 32];
            double far = 200;
            for (int k = 0; k < count; k++)
                spare[k] = far = Math.Min(200 * Unit((s.Gain((from + k) * Pace) - .52) / .24), far + Pace);
            far = 200;
            for (int k = count - 1; k >= 0; k--)
                spare[k] = far = Math.Min(spare[k], far + Pace);
            return spare;
        }

        // Glitter and a few whole crystals that the gust leaves turning in the air.
        static void Eddy(ref Scene s, double live, double from, double to, double some)
        {
            var c = s.C;
            double first = c.First / c.Scale - 230, last = c.Last / c.Scale + 40, span = to - from, build = .45 + .55 * s.Power;
            int flakes = (int)(span / 170 * s.Power * some), loose = (int)(span * .42 * s.Power * some);
            for (int i = 0; i < flakes + loose; i++)
            {
                bool whole = i < flakes;
                int n = whole ? i : i - flakes, id = i * 11 + s.Side * 9001 + 60000;
                double home = from + (n + Seed(id)) * span / (whole ? flakes : loose);
                if (home < first || home > last)
                    continue;
                double q = Seed(id + 1), late = Seed(id + 2), life = whole ? .26 + .12 * q : .12 + .22 * q, t = (s.U - Gale(ref s, home) - .030 * late) / life;
                if (t <= 0 || t >= 1)
                    continue;
                double away = 1 - (1 - t) * (1 - t), x = home + (50 + 130 * late) * away, high = Seed(id + 3);
                double arch = Math.Sin(Math.PI * Math.Pow(t, .5)), y = s.Side == 2 ? 17 + (10 + 92 * high * high) * build * arch : 17 + (10 + 60 * high) * build * (.25 + .75 * away);
                y += 7 * Math.Sin(x * .024 + s.Side) * arch;
                double a = Math.Min(1, live * Smooth(t * 9) * (1 - Smooth((t - .35) / .65)) * s.Inside(y) * s.Boost(x));
                if (a < .03 || y < 4)
                    continue;
                if (whole)
                {
                    double size = (4.5 + 8 * Seed(id + 6)) * (.5 + .5 * Smooth(t * 6));
                    double tall = size * (.70 + .30 * Math.Cos(t * 9 + i)), turn = i * 2.1 + 3 * t;
                    Stamp(c, Ice.Shadow[i % Ice.Kinds], x - s.UpX, y - s.UpY, size * 1.06, tall * 1.06, turn, a, s.Lean(x));
                    Stamp(c, Ice.Crystal[i % Ice.Kinds], x, y, size, tall, turn, a, s.Lean(x));
                }
                else
                {
                    // Glitter: dull most of the time, then a face turns to the light.
                    double face = .5 + .5 * Math.Sin(s.U * (24 + 26 * q) + q * 40), g = Seed(id + 7), r = .6 + 1.1 * g * g * g + .4 * face * face * q;
                    c.Dot(x, y, r + .68, 0x3A82D2, .74 * a);
                    c.Dot(x, y, r, 0xFFFFFF, a * (.55 + .45 * face * face));
                }
            }
        }

        // One group of candles while Enter is on its way. They burn a little taller when the light
        // comes round, lean flat as the gust arrives and stream into it, and are gone behind it.
        static void Blaze(ref Scene s, double middle, int g, int groups, double arrive, double live)
        {
            var c = s.C;
            bool chief = g == groups / 2;
            double past = s.U - Gale(ref s, middle), swept = Smooth((past + .040) / .045), gone = Unit(past / .085), up = Upright(2);
            if (gone >= 1)
                return;
            // A bough swings up past the outer candles. They rise once it has gone by.
            double hop = chief ? s.Hop : s.Hop * Smooth((s.U - .050) / .070), tall = Smooth(s.U / .12), angle = 1.32 * swept, dark = Smooth((gone - .35) / .45);
            Pools.Halo(c, middle, 20, 41, Fire(Amber), .24 * live * arrive * (1 - dark), 0);
            for (int k = 0; k < (chief ? 3 : 2); k++)
            {
                double x = middle + (k == 0 ? 0 : k == 1 ? -13 : 12.5), size = k == 0 ? 15 : k == 1 ? 11 : 9, tip = gone * gone;
                double foot = s.Drift(x) - 4 + hop - 46 * tip, wick = foot + size * (.9 * arrive + .70), burn = live * Smooth((arrive - .4) / .6) * (1 - dark);
                Stamp(c, Wax.Candle, x + 26 * tip, foot + size * .9 * arrive, size, up + (1.1 + .3 * k) * tip, live * arrive * (1 - Smooth((gone - .6) / .3)));
                double flame = size * (.42 + .16 * tall + .24 * swept);
                Flame(c, x, wick, flame, Math.Sin(angle), Math.Cos(angle), s.T * 1.1 + k * 2.3 + g, burn);
                // Tongues torn off the flame, on their way into the snow.
                for (int n = 1; n <= 3 && swept > .1; n++)
                    Flame(c, x + n * flame * 1.7 * swept, wick + n * 2.2 * swept + 2 * Math.Sin(s.U * 40 + n * 2 + k), flame * (.72 - .16 * n) * swept, Math.Sin(angle), Math.Cos(angle), s.T + n * 1.3 + k, burn * swept);
            }
            LetGo(ref s, Glass.Holly, middle - 24, s.Drift(middle - 24) + 3 + s.Hop, 9.5, up + .2, live * arrive, 63 + g);
            Ball(ref s, middle + 25, s.Drift(middle + 25) + 4, 7.4, chief ? Bauble.Ruby : Bauble.Gilt, 60 + g, .3, live * arrive);
        }

        // ---- From the bows -----------------------------------------------------

        // Two or three long lengths of satin and no more. Each starts at a bow that
        // was there all along, takes the way that will stay in sight, turns over
        // to show its darker back and slides away, tail first.
        static void Unfurl(ref Scene s, double live)
        {
            if (s.Power < .24 || s.Quiet || s.Side == 2 || s.U < .12)
                return;
            double run = (s.Flat ? 430 : 330) * (.60 + .40 * s.Power);
            if (s.Flat)
            {
                int mid = s.Swags / 2;
                double a = s.Hook(Math.Max(1, mid - 1)), b = s.Hook(Math.Min(s.Swags - 1, mid + 1));
                double out0 = Math.Min(run, a - 120), out1 = Math.Min(run, s.Length - 120 - b), across = Math.Min(run, .47 * (b - a));
                double first = Better(ref s, a, -out0, across), second = Better(ref s, b, out1, -across);
                bool left = Math.Abs(first) >= Math.Abs(second);
                Pull(ref s, a, first, left ? .115 : .160, 1, live);
                if (b > a + 1 && s.Power > .5)
                    Pull(ref s, b, second, left ? .160 : .115, 2, live);
                return;
            }
            run = Math.Min(run, s.Half - 110);
            if (run < 60)
                return;
            // One side only, whichever will show it better. Both sides can work that out.
            double down = s.Side == 1 ? 1 : -1, here = Outlook(ref s, s.Half, down * run, s.Side), there = Outlook(ref s, s.Half, -down * run, 4 - s.Side);
            if (s.Q > .62 && (here > there || here == there && s.Side == 1))
                Pull(ref s, s.Half, down * run, .175, 3, live);
        }

        // Out towards the corner or in under the star: the way that shows more of it.
        static double Better(ref Scene s, double x, double one, double two)
        {
            double a = Math.Abs(one) < 70 ? 0 : Outlook(ref s, x, one, 0) * Math.Abs(one), b = Math.Abs(two) < 70 ? 0 : Outlook(ref s, x, two, 0) * Math.Abs(two);
            return a == 0 && b == 0 ? 0 : a > b ? one : two;
        }

        // How much of a ribbon would be seen, following it along its way.
        static double Outlook(ref Scene s, double x, double run, int side)
        {
            double sum = 0;
            for (int k = 0; k < 3; k++)
                for (int n = 0; n < 4; n++)
                    sum += s.Seen(x + run * (.12 + .20 * k + .18 * n), .26 + .11 * k, side);
            return sum;
        }

        static void Pull(ref Scene s, double from, double run, double begin, int id, double live)
        {
            double age = s.U - begin;
            if (age <= 0 || age > .58 || run == 0)
                return;
            double head = 1 - Math.Pow(1 - Unit(age / .27), 2.2), tail = Math.Pow(Unit((age - .17) / .40), 1.5), way = run > 0 ? 1 : -1, reach = Math.Abs(run);
            if (tail >= head)
                return;
            var c = s.C;
            var satin = new Satin(c, 0xDA2038, 0x7E0E20, 0xFFC0B0, .91 * live);
            double deep = (62 + 10 * Seed(id * 7)) * (.55 + .45 * s.Power), swing = (21 + 7 * Seed(id * 7 + 1)) * (.5 + .5 * s.Power), wide = 11 + 7 * s.Power;
            double sag = 30 * Smooth(age / .55), turns = Math.Max(.8, reach / 260) + .25 * Seed(id * 7 + 2), sideways = 15, ease = 3.2, start = 1.1;
            if (!s.Flat)
            {
                // Down a side it hangs, so it leaves the bow slowly and in one long S.
                turns = .80 + .15 * Seed(id * 7 + 2);
                sideways = 3;
                ease = 1.25;
                start = 1.9;
            }
            int steps = Math.Max(24, (int)(reach / 3.2));
            double hx = 0, hy = 0;
            for (int k = 0; k <= steps; k++)
            {
                double f = k / (double)steps;
                if (f < tail - .02 || f > head)
                    continue;
                // It leaves the bow, swings out in two widening curves and hangs.
                double free = Smooth(f * ease), bend = f * Tau * turns - start + 1.6 * age;
                double x = from + way * (reach * f - sideways * free * Math.Sin(bend * 2)), y = 20 + (deep - 20) * free + swing * free * Math.Sin(bend) + (s.Side == 0 ? sag * f : 14 * f);
                double ends = Smooth((f - tail) * reach / 34 + .06) * Smooth((head - f) * reach / 26 + .10);
                hx = x;
                // Where the page has lifted too far it rides over the edge, without a corner.
                double lifted = s.Lifted(x), over = y - lifted - 15, round = 44 * free;
                hy = .5 * (y - lifted + 15 + Math.Sqrt(over * over + round * round));
                // The stripes stay attached to the cloth as its ends taper.
                // Sliding them back to the remaining end made the red alternate
                // with white several times in the same spot.
                satin.Anchor((k - 1) * reach / steps, wide * 1.55);
                satin.To(x, hy, wide * (.18 + .82 * ends), bend + .35 * Math.Sin(age * 9 + f * 5),
                         s.Inside(y) * Smooth(ends * 1.3) * (1 - Smooth((age - .43) / .15)));
            }
            // The light that freed it still leads it.
            double lit = live * Smooth(age / .03) * (1 - Smooth((age - .10) / .16));
            if (lit > .01)
            {
                Pools.Light(c, hx, hy, 26, .75 * lit);
                Glint(c, hx, hy, 13, .2, Dyed(0xFFF4D8), lit);
            }
        }

        // ---- Then quiet --------------------------------------------------------

        // Four crystals for the whole screen, none like another. The last is alone.
        static void Settle(ref Scene s, double live)
        {
            if (s.Side == 0)
            {
                Lone(ref s, .16, .44, .30, .74, 15, 3, live);
                if (s.Power > .3 && !s.Quiet)
                    Lone(ref s, .44, .60, .40, .82, 8.5, 7, live);
                if (s.Power > .5)
                    Lone(ref s, .60, .86, .47, .985, 17.5, 0, live);
            }
            else if (s.Side == 1 && s.Power > .6 && !s.Quiet)
                Lone(ref s, .30, .60, .38, .79, 11, 5, live);
            else if (s.Side == 3 && s.Power > .4 && !s.Quiet)
                Lone(ref s, .52, .80, .34, .70, 7, 9, live);
        }

        static void Lone(ref Scene s, double from, double to, double begin, double end, double size, int kind, double live)
        {
            double t = (s.U - begin) / (end - begin);
            if (t <= 0 || t >= 1)
                return;
            // Of a few places, take the one that no gap will open over.
            double x = 0, best = -1, room = s.C.Depth - 62;
            for (int n = 0; n < 9; n++)
            {
                double at = s.Length * (from + (to - from) * n / 8), see = s.Seen(at, begin + (end - begin) * .3, s.Side) + s.Seen(at, begin + (end - begin) * .75, s.Side);
                if (see > best)
                {
                    best = see;
                    x = at;
                }
            }
            double fall = t * (.75 + .25 * t), sway = 9 * Math.Sin(t * 5 + kind), y;
            size *= .6 + .4 * s.Power;
            if (s.Side == 0)
            {
                x += sway;
                y = 44 + (room - 36) * fall * (.45 + .55 * s.Power);
            }
            else
            {
                x -= s.UpX * 120 * fall;
                // Keep the six fine arms out of the red silk. Crossing the
                // ribbon would alternate saturated red and ice at each tip.
                y = 112 + sway;
            }
            y = Math.Max(y, s.Lifted(x) + size + 17);
            double a = Math.Min(1, live * Smooth(t / .16) * (1 - Smooth((t - .74) / .26)) * s.Inside(y) * s.Boost(x)), turn = kind + (kind % 2 == 0 ? 1.5 : -1.2) * t;
            if (a < .02)
                return;
            y = s.Hold(x, y);
            // A shallower tilt keeps the crystal from pulsing as it crosses
            // the last falling branch on a light page.
            double tall = size * (.88 + .12 * Math.Cos(t * 4 + kind)), below = .7 + size * .055;
            Stamp(s.C, Ice.Shadow[kind % Ice.Kinds], x - s.UpX * below, y - s.UpY * below, size * 1.05, tall * 1.05, turn, .48 * a, s.Lean(x));
            Stamp(s.C, Ice.Crystal[kind % Ice.Kinds], x, y, size, tall, turn, .85 * a, s.Lean(x));
            Glint(s.C, x, y, size * .8, turn, 0xDDF0FF, a * Lobe(t - .45, .10));
        }
    }
}
