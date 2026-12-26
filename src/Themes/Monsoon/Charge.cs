// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).

using System;

namespace WispDesktop
{
    internal sealed partial class MonsoonDesign
    {
        // Moving a whole strip a second time would pull the rain away from
        // its point of impact. The shore, foam and individual jets lift here.
        internal override bool LiftInWaves { get { return false; } }

        static double Swell(double x, double time)
        {
            return .51 * Math.Sin(.044 * x - time * 1.81) +
                   .33 * Math.Sin(.081 * x + time * 1.24) +
                   .16 * Math.Sin(.142 * x - time * 2.82);
        }

        internal override void DrawCharge(EdgeCanvas c)
        {
            if (c.Release < .99)
                new Shore(c).Draw();
        }

        // Only one new surface profile per column, however deep the wave.
        // Each raindrop can find the very same height without a frame cache.
        sealed class Shore
        {
            readonly EdgeCanvas c;
            readonly double q, u, time, power, reach, turn, curl, size, light, bendRadius;
            readonly double swell, surge, wash, burst, wind, weight, close, half;

            internal Shore(EdgeCanvas canvas)
            {
                c = canvas;
                q = c.Energy;
                u = c.Release;
                time = c.Phase + c.Side * 1.37 + u * 2.34;
                half = c.Length * .5;
                // A short vertical strip must still reach both joins at
                // high DPI. Include the full fade distance at the far end.
                reach = Math.Min(85, half) + Math.Max(85, half) * Ease(q / .80);
                size = Math.Min(1, c.Rim / 42);
                light = c.Show * (1 - Ease((u - .29) / .68));
                power = light * (.46 + .54 * q);
                burst = Ease(u / .09) * (1 - Ease((u - .13) / .34));
                surge = Ease(u / .39);
                // The bend follows the tide inland, then breaks up into
                // spray. The vertical strips share the same crest height.
                bendRadius = Math.Min(42 + 16 * surge, c.Rim * (.78 + .16 * surge));
                close = Ease((reach - half) / 62) * Ease((q - .57) / .22);
                turn = (c.Side & 1) == 0 ? bendRadius * close : 0;
                // With no extra depth (Whisper or a very small display),
                // let the corner disperse before the wave reaches the join.
                double room = Ease((c.Depth - c.Rim) / 15);
                curl = close * (1 - Ease((u - .05 - room * .17) / (.15 + room * .28)));
                wash = Ease((u - .18) / .65);
                wind = Math.Sin(time * .79 + c.Side * .8);
                weight = (c.Quiet ? .61 : 1) * size;
                swell = (1.54 + 9.8 * q + 1.45 * c.Beat) * weight;
            }

            double Strength(double x)
            {
                double d = Math.Min(x, c.Length - x);
                double visible = Ease((d + reach - half) / 61);
                double fade = Ease((d - turn) / (34 + 48 * surge));
                return visible * (fade + (1 - fade) * curl);
            }

            struct Section
            {
                internal double Crest, Floor, Shine, Flux, Veil, Salt;
            }

            // A long swell pushes smaller waves ahead. Refraction briefly
            // pools in the troughs as the crests catch the low light.
            Section Sample(double x)
            {
                double d = Math.Min(x, c.Length - x);
                double coast = close * (1 - Ease((d - turn) / (38 + 48 * surge)));
                double t = time, drift = x - 23 * t;
                double longWave = Math.Sin(.032 * drift - .77 * t + .54 * Math.Sin(.017 * x + .81 * t));
                double shortWave = Math.Sin(.076 * x + t * 2.17 + longWave * .91);
                double fold = Math.Sin(.119 * drift - shortWave * 1.24);
                double swellHeight = .58 * longWave + .29 * shortWave + .13 * fold;
                double fringe = Math.Sin(.28 * drift + 1.24 * shortWave + .61 * fold + 2.1 * t);
                double surface = (4 + 11.5 * q) * size +
                                 swell * (swellHeight + .31 * swellHeight * swellHeight + .036 * fringe);
                double glint = .5 + .5 * Math.Sin(.037 * x + 2.83 * t + shortWave - .53 * longWave);
                double strength = .53 + .32 * fold + .15 * shortWave;
                surface += (15.4 * size - surface) * coast;
                double water = (.64 + .39 * glint + .09 * fold) * (1 - coast) + coast;
                double crest = surface + 3 * weight * burst;
                double peel = Ease(u / .115) * (3 + 3 * q) * size;
                // Leave space above the lip for the smallest beads and
                // specular rays even when the band cannot grow on Enter.
                double clearance = Math.Min(9.6, c.Depth * .35);
                double space = Math.Max(0, c.Depth - crest - peel - clearance);
                double ride = surge == 0 ? 0 : .53 + .165 * swellHeight + .051 * shortWave +
                              .125 * Math.Sin(.0122 * drift - .88 * t + .31 * longWave);
                double lift = space * surge * (.44 + .56 * q) * ride * (1 + .09 * wash);
                if (coast > 0 && surge > 0)
                {
                    // The adjacent edge has its own phase and depth. At the
                    // seam both sample the same lip, inside the bend radius.
                    double rise = Math.Max(0, bendRadius * .68 - crest - peel) * surge;
                    lift += (rise - lift) * coast;
                }
                // A tight roll shoots out ahead of the sheet, which then
                // thins to a broken silver line. No time step depends on q.
                double width = surface * (.8 + .14 * water) * (1 - .58 * wash);
                width += 3.3 * burst * water + .15 * lift * (1 - wash);
                crest = Math.Min(c.Depth - clearance, crest + peel + lift);
                double floor = Math.Max(.28 * peel, crest - width);
                double salt = .5 + .5 * Math.Sin(.218 * drift + .79 * fold + 1.37 * t + .27 * fringe);
                return new Section {
                    Crest = crest, Floor = floor,
                    Shine = glint * (1 - coast) + .59 * coast,
                    Flux = strength * (1 - coast) + .38 * coast,
                    Salt = salt * (1 - coast) + .57 * coast,
                    Veil = wash > 0 ? .55 + .45 * (1 - coast) * Math.Sin(x * .019 - time * 2.4 + 1.8 * fold) : 1
                };
            }

            // A shaded head and a translucent foot separated by a second
            // moving line of light under the surface. No trig per pixel.
            void Water(int dest, double start, double step, int count, int jump, Section s, double alpha)
            {
                double width = Math.Max(1, s.Crest - s.Floor);
                double inv = 1 / width, edge = .75 + .19 * s.Flux;
                double focus = .14 + .54 * s.Flux + .07 * s.Salt;
                double glint = .91 * s.Shine * s.Shine + .35 * burst;
                double intensity = .76 + .18 * s.Shine + .18 * q;
                double visible = alpha * 255 * (1 - wash * (.65 + .45 * s.Veil));
                double line = 1.04 / (1 + .55 * burst);
                double band = .43 + .21 * s.Salt - .27 * s.Shine;
                double first = s.Crest - start;
                for (int i = 0; i < count; i++, dest += jump)
                {
                    double h = first - i * step;
                    double v = h * inv;
                    if (v > 1.06 || h < -3.5)
                        continue;
                    double rim = Clamp(1 - Math.Abs(h - .31) * line);
                    double veil = Clamp(1 - Math.Abs(h - 1.4) * .38);
                    double ripple = Clamp(1 - Math.Abs(v - focus) * width * .79);
                    double lace = Clamp(1 - Math.Abs(v - band) * 6.74);
                    double baseLight = Clamp(1 - Math.Abs(v - .77) * 4);
                    double air = Clamp(1 - Math.Abs(h + .8) * .36);
                    double a = (.095 + .21 * s.Shine + .08 * burst) * Clamp(1 - v * .72);
                    a += .175 * baseLight + .36 * lace + .3 * ripple * (.4 + s.Flux);
                    a += .31 * rim + .35 * veil * edge;
                    if (h < 0)
                        a = .32 * air * air + .4 * rim;
                    double ink = visible * Clamp(a) * Clamp(6 - 5.75 * v);
                    if (ink < 1)
                        continue;
                    double k = .095 + .14 * s.Flux + (.29 + glint * .22) * veil;
                    k += .21 * lace * (.81 + s.Salt) + .41 * ripple * (1.22 - s.Flux) + .17 * baseLight;
                    k += rim * (.31 + .2 * glint) + .082 * burst;
                    if (h < -.32)
                        k = .13 + .34 * air;
                    c.Pixels[dest] = EdgeCanvas.Tint(Refract(k * intensity), (int)ink);
                }
            }

            // The horizontal strips own the two corners. Sample the same
            // material round a quarter circle, then down to the next strip.
            void Bend(int column, double d, double radius, Section s, double alpha)
            {
                double dx = radius - d, step = 1 / c.Scale;
                int dest = c.Origin + column * c.Along;
                int rows = Math.Min(c.Height, (int)(radius * c.Scale + .5));
                for (int j = 0; j < rows; j++, dest += c.Inward)
                {
                    double dy = radius - (j + .5) * step;
                    double h = radius - Math.Sqrt(dx * dx + dy * dy);
                    if (h > s.Floor - .65 && h < s.Crest + 3.5)
                        Water(dest, h, 0, 1, 0, s, alpha);
                }
                // The straight join has the same colour all the way down.
                int end = Math.Min(c.Height, (int)Math.Round(c.Rim * c.Scale));
                if (rows >= end)
                    return;
                Water(dest, d, 0, 1, 0, s, alpha);
                int tint = c.Pixels[dest];
                for (int j = rows + 1; j < end; j++)
                {
                    dest += c.Inward;
                    c.Pixels[dest] = tint;
                }
            }

            void DrawColumns(int start, int end)
            {
                double inv = 1 / c.Scale;
                for (int i = start; i < end; i++)
                {
                    double x = (i + .5) * inv, d = Math.Min(x, c.Length - x);
                    double a = Strength(x) * power;
                    if (a < .006)
                        continue;
                    Section s = Sample(x);
                    if (d < turn)
                    {
                        Bend(i, d, turn, s, a);
                        continue;
                    }
                    int first = Math.Max(0, (int)((s.Floor - 1.7) * c.Scale));
                    int last = Math.Min(c.Height, 1 + (int)((s.Crest + 3.5) * c.Scale));
                    int offset = c.Origin + i * c.Along + first * c.Inward;
                    Water(offset, (first + .5) * inv, inv, last - first, c.Inward, s, a);
                }
            }

            double Room(double x)
            {
                // A jet or a roller can extend well beyond its origin.
                // Thin its tip as it reaches the strip owned by the bend.
                return Ease((Math.Min(x, c.Length - x) - turn - 1.2) / 13);
            }

            // Two currents of foam slide around the bend. Their arcs
            // begin on the same water surface and spread apart on Enter.
            void Eddy(bool last)
            {
                double a = light * curl * Ease((turn - 23) / 17);
                if (a < .004)
                    return;
                double centre = last ? c.Length - turn : turn;
                double lip = turn - Sample(centre).Crest;
                double sign = last ? 1 : -1;
                double t = time * (last ? .79 : .92) + sign * .81;
                for (int j = 0; j < 2; j++)
                {
                    double px = 0, py = 0;
                    for (int i = 0; i <= 23; i++)
                    {
                        double f = i / 23.0, angle = 1.571 * f;
                        double eddy = Math.Sin(f * 11 - 4 * t + j * 2.1);
                        double swell = Math.Sin(3.142 * f);
                        double r = lip + .65 + 4.1 * j - swell * (1.45 + 1.71 * eddy + burst * 2.7);
                        double x = centre + sign * r * Math.Sin(angle);
                        double y = turn - r * Math.Cos(angle);
                        double flare = a * swell * (.61 + .39 * eddy);
                        if (i > 0)
                        {
                            c.Line(px, py, x, y, 2.81, Blue, flare * .26);
                            c.Line(px, py, x, y, .84, j == 0 ? Pearl : Foam, flare);
                        }
                        px = x;
                        py = y;
                        if (j == 0 && (i & 1) != 0)
                        {
                            double h = swell * (1.74 + 4.11 * R(i + c.Side) + 3.2 * burst + 1.37 * eddy);
                            double xx = x - sign * h * Math.Sin(angle);
                            double yy = y + h * Math.Cos(angle);
                            Bead(c, xx, yy, .79 + .37 * eddy, flare);
                            if (i == 9 || i == 15)
                                Gleam(c, xx, yy, 5.4, flare * flare, i == 9 ? Lamp : Foam);
                        }
                    }
                }
            }

            // Thin glances of broken foam. Follow each sloping crest with
            // short strokes rather than stamping a row of dots on the water.
            void FoamLine(double x, Section s, int seed, double a)
            {
                double value = s.Shine * s.Shine * (.3 + 1.13 * s.Flux);
                double bright = a * Clamp(.32 * s.Flux + value + .45 * burst);
                double sign = R(seed) < .43 ? -1 : 1;
                double dx = (2.6 + R(seed + 2) * 6.6) * sign;
                double y = s.Crest, right = Sample(x + dx).Crest;
                int tint = R(seed + 4) > .91 ? Lamp : Foam;
                c.Line(x, y - .15, x + dx, right, .66, tint, bright * .84);
                if (value > .27)
                    c.Line(x + .17 * dx, y - .7, x + .71 * dx, y * .42 + right * .58 - .9, .61,
                           Pearl, a * Clamp(2.4 * (value - .27)));
                double spray = a * Ease((s.Flux + .43 * s.Shine - .83) / .55);
                if (spray > .014)
                {
                    double z = .5 + .5 * Math.Sin(time * 5.4 + seed);
                    c.Dot(x, y, 4.31, Sky, .41 * spray);
                    Bead(c, x + sign * 1.4, y + .77 + 2.4 * z, .87, spray);
                    c.Dot(x + sign * 2.6, y + z * 5.21, .82, Pearl, spray * .79);
                    c.Dot(x - sign * 1.4, y - 1.8 * z, .72, Pearl, spray);
                }
                if (seed % 7 == 0)
                    Gleam(c, x, y, 3.7 + R(seed + 7) * 3.8, bright * s.Flux, tint);
            }

            // A raindrop falls through the air at an angle. After impact
            // there is a narrow vertical jet and two small spreading wakes.
            void Rain(double x, Section s, int seed, double a)
            {
                if (a < .008)
                    return;
                double depth = R(seed + 2);
                double t = time * (.81 + .59 * depth) + 19 * R(seed);
                t -= Math.Floor(t);
                double y = s.Crest;
                double radius = .48 + 1.09 * depth;
                double rain = a * (.33 + .67 * depth);
                if (t < .61)
                {
                    double p = t / .61, dist = Math.Max(0, c.Depth - y - 1.1) *
                                             (.68 + .32 * R(seed + 6)) * (1 - p * p);
                    double path = .146 + wind * .094 + .074 * depth;
                    double px = x + path * dist, py = y + dist;
                    double length = (2 + 8.1 * depth) * p;
                    double k = rain * Ease(p * 4.1) * Ease((c.Depth - py - 1.3) / 9) * Room(px);
                    c.Line(px, py, px + path * length, py + length, .85, Blue, .71 * k);
                    c.Line(px, py, px + path * length * .55, py + length * .55, .57, Spray, k);
                    if (depth > .68)
                        Bead(c, px, py, radius, k);
                    else
                        c.Dot(px, py, radius, Pearl, k);
                    return;
                }
                double age = (t - .61) / .39;
                double life = 1 - Ease(age);
                double arc = 4 * age * (1 - age);
                double height = (4.1 + 4.69 * depth) * weight * arc;
                double alpha = life * rain;
                c.Dot(x, y, 4.6 + 3.1 * depth, Breaker, alpha * .59);
                c.Line(x, y, x - 1.4 * age, y + height * .67, .81, Sky, alpha);
                Bead(c, x - 1.4 * age, y + height, radius * .83, alpha);
                for (int i = -1; i <= 1; i += 2)
                {
                    double px = x + i * age * 16, py = Sample(px).Crest;
                    c.Line(px, py, x + i * age * 8, (py + y) * .5 - .81, .69, Pearl, alpha);
                    c.Dot(x + i * (age * 6 + .31), y + height * .58, radius * .72, Foam, alpha);
                }
            }

            // A breaking front splits into fine jets with different flight
            // times. Each starts at the height of its own moving wave.
            void Break(double x, Section s, int seed, double a)
            {
                double r = R(seed + 8), delay = R(seed + 1) * .117;
                double t = Clamp((u - delay) / (.48 + r * .49));
                if (t <= 0 || t >= 1)
                    return;
                double arc = t * (1 - t) * 4;
                double h = Math.Max(0, c.Depth - s.Crest - 6);
                double dy = arc * h * (.07 + .69 * r * r);
                double dx = (R(seed + 3) - .41) * (23 + 104 * q) * t;
                double y = s.Crest, px = x + dx, py = y + dy;
                double alpha = a * Room(px) * Ease(t / .13) * (1 - Ease((t - .46) / .54));
                double tail = (.36 + .38 * s.Flux) * (1 - Ease((t - .13) / .38));
                double radius = (1.1 + 1.79 * R(seed + 9)) * (1 - t * .62);
                if (tail > .01)
                {
                    double under = py - dy * tail;
                    c.Line(px - dx * tail, under, px, py, 1.27, Lake, .77 * alpha * tail);
                    c.Line(px - dx * tail * .72, py - dy * tail * .8, px, py, .66, Foam, alpha * tail);
                    c.Dot(px - dx * tail * .32, py - dy * tail * .31, radius * .72, Pearl, alpha);
                }
                if (seed % 9 == 0)
                {
                    c.Dot(px, py, 6.1, Lamp, alpha * .32);
                    c.Dot(px, py, radius, Lamp, alpha);
                    c.Dot(px, py, radius * .52, Pearl, alpha);
                }
                else if (r > .79)
                {
                    Lens(c, px, py, radius, .18, dx * .005, time, alpha);
                    for (int j = 1; j <= 4; j++)
                    {
                        double xx = px + arc * (R(seed + 33 * j) - .5) * 16.4;
                        double yy = py - dy * (.041 + R(seed + 51 * j) * .47);
                        c.Dot(xx, yy, 1.4 - .16 * j, j == 3 ? Breaker : Spray, alpha);
                    }
                }
                else
                    Bead(c, px, py, radius, alpha);
            }

            // The higher tide throws a lip over the passing wave. Tracks
            // stretch, roll in under one another, then separate into spray.
            // Offset each packet in both age and position, so the breakers
            // travel down the shore instead of all collapsing at once.
            void Rollers()
            {
                double active = light * Ease((q - .36) / .55) * (1 - Ease((u - .26) / .46));
                if (active < .01 || c.Quiet)
                    return;
                int count = (int)(c.Length / 204) + 1;
                for (int i = 0; i < count; i++)
                {
                    int key = 101 * i + c.Side * 8023 + 41;
                    double v = time * (.39 + .19 * R(key)) + 13 * R(key + 1);
                    double t = v - Math.Floor(v), dir = R(key + 2) < .28 ? -1 : 1;
                    double x = c.Length * (i + .18 + .56 * R(key + 3)) / count + (t - .5) * dir * 93;
                    double d = Math.Min(x, c.Length - x);
                    double crest = Ease(t / .41) * (1 - Ease((t - .45) / .55));
                    double a = Ease((d - turn) / 49) * Strength(x) * active * crest;
                    if (a < .01)
                        continue;
                    Section head = Sample(x);
                    double r = .53 + .47 * R(key + 4), slope = R(key + 8);
                    double width = dir * (16 + 23 * crest + burst * 15) * (1.17 - .41 * slope);
                    double rise = Math.Min((c.Depth - head.Crest - 8) * .61, (4 + 6 * q + slope * 9 + 12 * burst) * r);
                    rise *= .31 + .69 * crest;
                    double y = head.Crest, depth = y;
                    double tip = .03 + t * .45 + .16 * slope;
                    double curlBack = .17 + .48 * slope * Ease(t * 2.04);
                    for (int k = 0; k <= 5; k++)
                    {
                        double f = k / 5.0, trail = t * 9 + 4.31 * f;
                        double h = rise * (1 - .67 * f + .069 * Math.Cos(trail));
                        double nose = tip + .061 * Math.Sin(trail) - .18 * f;
                        double under = .31 + .21 * f + .11 * Math.Sin(trail);
                        double px = x - width * (1.04 - .79 * f);
                        double py = Sample(px).Crest - 1.3;
                        double foot = py - y;
                        double near = Sample(x + .47 * (px - x)).Crest - y - 1.3;
                        int tone = Refract(.36 + .62 * Math.Pow(1 - f, 3) + f * f * .36);
                        for (int j = 1; j <= 19; j++)
                        {
                            double p = j / 19.0, z = Math.Min(1, j / 12.0);
                            double z2 = (j - 12) / 7.0;
                            double ax = j <= 12 ? Curve(-1.04 + .79 * f, -.13 + .26 * f, -.32, nose, z) :
                                                   Curve(nose, nose + .35, nose + .45, nose + .37 - curlBack, z2);
                            double ay = j <= 12 ? Ease(z) : Curve(1, 1, 0, under, z2);
                            double pos = x + width * ax;
                            double anchor = foot + (near - foot) * Ease(z * 2.51);
                            depth = y + h * ay - .61 * f + anchor * (1 - Ease(z * 1.21));
                            double opacity = a * Math.Min(Room(pos), Room(px)) * Ease(p * 6) * (1 - Ease((p - .69) / .31));
                            double shade = .75 + .25 * Math.Cos(p * 21 + trail * 1.4);
                            double wide = .72 + .15 * h * (1 - p);
                            c.Line(px, py, pos, depth, wide * 1.9, Lake, opacity * .32);
                            c.Line(px, py, pos, depth, wide, tone, opacity * shade);
                            if (k == 1 || k == 5)
                                c.Line(px, py - .39, pos, depth - .39, .55, Foam, opacity * shade);
                            px = pos;
                            py = depth;
                        }
                    }
                    for (int k = 0; k < 17; k++)
                    {
                        double distance = R(key + k + 16);
                        double z = R(key + k + 41) * .65 + .33 * t;
                        double xx = x + width * (tip + .77 * z - .31 * distance);
                        double yy = y + rise * (1.03 + distance * (.64 + burst * .71) * Math.Sin(z * Math.PI)
                                                - 1.11 * z * z);
                        double vis = a * Room(xx) * (1 - z * z) * Ease((c.Depth - yy - 2) / 3);
                        Bead(c, xx, yy, .57 + 1.06 * R(key + k), vis);
                        if (k % 4 == 0)
                            c.Line(xx, yy, xx - width * .083, yy - .6, .61, Foam, vis);
                    }
                }
            }

            internal void Draw()
            {
                if (light < .003)
                    return;
                int from = Math.Max(c.First, (int)((half - reach) * c.Scale));
                int to = Math.Min(c.Last + 1, 1 + (int)((half + reach) * c.Scale));
                // On large displays split just the independent water columns.
                // Spray and overlapping crests are drawn once after the join.
                if (c.OnDesktop && !c.Quiet && q > .6 && u == 0 && to - from >= 1800 &&
                    Environment.ProcessorCount >= 8)
                    EdgeCanvas.Divide(from, to - from, 2, DrawColumns);
                else if (from < to)
                    c.Columns(from, to, DrawColumns);

                Eddy(false);
                Eddy(true);
                Rollers();
                double rain = 1 - Ease(u / .153), white = 1 - Ease((u - .32) / .49);
                int count = (int)(c.Length / (c.Quiet ? 14 : 6.1)) + 1;
                for (int i = 0; i < count; i++)
                {
                    int seed = 37 * i + 331 * c.Side;
                    double x = (i + .09 + .82 * R(seed)) * c.Length / count;
                    double d = Math.Min(x, c.Length - x);
                    double a = light * Strength(x) * Ease((d - turn) / 11);
                    if (a < .007)
                        continue;
                    Section s = Sample(x);
                    double density = Ease((q + .2 - .85 * R(seed + 7)) / .36);
                    FoamLine(x, s, seed, a * (.27 + .73 * q) * white);
                    if ((i & 1) == 0)
                        Rain(x, s, seed, a * rain * density);
                    if (u > 0)
                        Break(x, s, seed, a * density);
                }
            }
        }
    }
}
