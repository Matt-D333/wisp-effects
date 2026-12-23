// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;

namespace WispDesktop
{
    internal static partial class EdgeRenderer
    {
        internal sealed partial class ChargeBand
        {
            const int V = 0, B = 1, G = 2, I = 3, M = 4, W = 5, D = 6;
            static readonly int[][] dyes = Palette();

            sealed class KnotsBuffer
            {
                internal readonly int[] wash = new int[256];
                internal readonly double[] left = new double[15], right = new double[15],
                                           speeds = new double[15];
            }

            struct Braid
            {
                internal int side, edge, length, parts;
                internal float dpi;
                internal bool subtle;
                internal double time, power, lift, peak, bright, level, summit, release, extent, half;
                internal double room, rise, lastLight;
            }

            readonly double[] right = new double[15];
            readonly KnotsBuffer[] buffers = new KnotsBuffer[EdgeCanvas.MaxParts];
            readonly Action<int> weave;
            Braid braid;

            internal ChargeBand()
            {
                weave = Weave;
            }

            static int[][] Palette()
            {
                Color[] colors = { Color.FromArgb(122, 46, 246),  Color.FromArgb(102, 125, 255), Honey,
                                   Color.FromArgb(101, 213, 255), Color.FromArgb(192, 137, 255), Pearl,
                                   Color.FromArgb(45, 19, 106) };
                var palette = new int[colors.Length][];
                for (int d = 0; d < colors.Length; d++)
                {
                    Color c = colors[d];
                    var ramp = palette[d] = new int[256];
                    for (int n = 0; n <= 255; n++)
                    {
                        ramp[n] =
                            (n << 24) | ((c.R * n / 255) << 16) | ((c.G * n / 255) << 8) | c.B * n / 255;
                    }
                }
                return palette;
            }

            static double Wave(double u, double t, int n)
            {
                return Math.Sin(u * .018 - 2.2 * t + 2 * n) * .52 + Math.Sin(u * .036 + 1.85 * t + n) * .27 +
                       Math.Sin(u * .007 + 1.7 * t + n) * .21;
            }

            // Thread locations, the light moving over them and the loose sparks
            // all share this clock. The two waves meet at the centre of the seam.
            static double Front(double x, double half, double power, int edge)
            {
                double f = Clamp(x / half);
                double ripple = .5 - .5 * Math.Cos(13 * f + edge * 1.81);
                return (.027 + .037 * power) * f + .015 * f * (1 - f) * ripple;
            }

            // Bring the charged threads together for a beat, then carry the same
            // knots inwards. Displace both endpoints, including the leading knot
            // of each half. This also keeps the little travelling lights attached.
            void Unwind(double[] y, double x, double half, double phase, double power, double lift,
                        double elapsed, int edge, double room)
            {
                double age = elapsed - Front(x, half, power, edge);
                if (age <= 0)
                    return;
                double seam = Ease((half - x) / 65);
                double wave = x * .024 + edge * 1.67 - age * 9;
                double wind = Math.Sin(wave) * .57 + Math.Cos(wave * .49 - age * 5.5) * .43;
                double fold = Math.Sin(phase + x * .043 + age * 8) * seam;
                double speed = 1 + .19 * wind + .10 * fold;
                double go = Clamp((age - .047) * speed / .515);
                // A brief acceleration makes the transition from converging to
                // separating continuous. The tail slows as the sparks burn away.
                double sail = go * (2 - go) * Ease(go / .15);
                double pull = .55 * Ease(age / .061) * (1 - Ease((age - .052) / .109));
                double spine = lift > .001 ? y[4] : y[1];
                double target = 2 + spine * .6;
                double kindling = .53 + .23 * wind + .09 * fold;
                double angle = x * .021 - age * 7.5 + edge * .8;
                double co = Math.Cos(angle), si = Math.Sin(angle);
                double flutter = Math.Sin(x * .064 + age * 13 + phase) * seam;
                double takeoff = Math.Min(1, .36 + .64 * Ease(x / 78));
                double away = sail * takeoff * (.35 + .65 * power);
                double braid = .24 * Math.Sin(phase + x * .038 + age * 10) * seam;
                int n = lift > .001 ? 15 : 4;
                for (int j = 1; j < n; j++)
                {
                    double height = y[j] + (target - y[j]) * pull;
                    double eddy = co * bendCos[j] - si * bendSin[j];
                    double distance;
                    if (j == 1)
                        distance = kindling;
                    else if (j == 2)
                        distance = .28 + .13 * eddy + .045 * flutter;
                    else if (j == 3)
                        distance = .19 + .11 * wind + .04 * flutter;
                    else if (j < 7)
                        distance = kindling * .88 + (j == 4 ? .035 : (j == 5 ? braid : -braid));
                    else
                        distance = .38 + .23 * eddy + .14 * wind + .03 * flutter;
                    y[j] = height + Math.Max(0, room - height) * away * Math.Max(.02, distance);
                }
            }

            // Small pieces lift off the actual strand positions at their own
            // launch times. Their wakes lean along the field, never radially.
            void Shed(int edge, int side, double u, double dpi, double phase, double half, double extent,
                      double power, double lift, double peak, double brightness, bool horizontal, bool subtle)
            {
                if (u < .052 || u >= 1 || brightness < .008)
                    return;
                double sign = side == 0 ? 1 : -1, origin = side == 0 ? 0 : limit - 1;
                int count = (int)Math.Min(260, extent * (.068 + .194 * power) * (subtle ? .42 : 1)) + 3;
                double room = depth / dpi - 3;
                for (int i = 0; i < count; i++)
                {
                    double s = i + .439 * edge + .339 * side;
                    double p = Frac(s * .61803399 + .284), v = Frac(s * .754877667 + .6),
                           w = Frac(s * .56984029 + .37);
                    double d = (i + p) * extent / count;
                    double begin = Front(d, half, power, edge) + .055 + .125 * v * v;
                    double life = .34 + .42 * p;
                    double t = (u - begin) / life;
                    if (t <= 0 || t >= 1)
                        continue;
                    double alpha = brightness * Ease(t / .065) * (1 - Ease((t - .08) / .9)) * (.4 + .6 * w) *
                                   (1 - Ease((u - .64) / .30));
                    alpha *= Ease((extent - d) / 24) * (horizontal ? 1 : Ease(d / 42));
                    if (alpha < .01)
                        continue;
                    double tm = phase + begin * (.98 + power * .68) * (1 - .54 * begin);
                    Knots(right, d, half, tm, power, lift, peak, horizontal);
                    Unwind(right, d, half, tm, power, lift, begin, edge, room);
                    int strand = lift > .55 && i % 4 == 1 ? 5 : power > .32 && i % 3 == 0 ? 2 : 1;
                    double y = right[strand];
                    double draft = Math.Sin(d * .023 + 1.5 * edge);
                    double travel =
                        (.16 + .69 * v + .12 * draft) * (.38 + .62 * power) * Math.Max(0, room - y);
                    double slide = (p - .44 + .27 * draft) * (13 + 53 * power);
                    double curve = (w - .5 + .5 * draft) * (6 + 21 * power);
                    double progress = t * (2 - t), wind = progress * (1 - progress) * 4;
                    double head = origin + sign * dpi * (d + slide * progress + curve * wind);
                    double height = dpi * (y + travel * progress);
                    double size = (i % 11 == 0 ? 2.5 + 1.5 * w : .81 + 1.04 * p) * dpi * (1 - .39 * t);
                    int tint = i % 7 == 0 ? W : i % 4 == 0 ? G : strand == 2 ? I : i % 3 == 1 ? M : B;
                    if (i % 3 == 0 && t < .65)
                    {
                        for (int j = 1; j <= 8; j++)
                        {
                            double z = Math.Max(0, t - j * .009 * (.59 + p)), q = z * (2 - z);
                            double x = origin + sign * dpi * (d + slide * q + curve * q * (1 - q) * 4);
                            Stamp(x, dpi * (y + travel * q), 1.24 * dpi, tint, (9 - j) * 11 * alpha);
                        }
                    }
                    Glint(head, height, size, tint, alpha);
                }
            }

            // Phase offsets recur across every column of every edge. Split them
            // from the travelling waves so each knot uses six trig calls for the fan.
            static readonly double[] strandSin = new double[10], strandCos = new double[10],
                                     offsetSin = new double[10], offsetCos = new double[10];
            static readonly double[] bendCos = new double[15], bendSin = new double[15];

            static ChargeBand()
            {
                for (int i = 0; i < bendCos.Length; i++)
                {
                    bendCos[i] = Math.Cos(2.39996 * i);
                    bendSin[i] = Math.Sin(2.39996 * i);
                }
                for (int i = 0; i < 10; i++)
                {
                    double a = i * 2.39996;
                    strandSin[i] = Math.Sin(a);
                    strandCos[i] = Math.Cos(a);
                    offsetSin[i] = Math.Sin(a * .341);
                    offsetCos[i] = Math.Cos(a * .341);
                }
            }

            static void Knots(double[] result, double x, double half, double phase, double power, double lift,
                              double peak, bool horizontal)
            {
                double f = x / half, meet = Ease((half - x) / 67);
                double corner = horizontal ? Math.Max(0, 1 - x / 53) * (3 + 5 * power) : 0;
                double lastWave = Wave(x, phase, 2) * meet;
                result[0] = .74 + .26 * lastWave;
                for (int i = 0; i < 3; i++)
                {
                    double span = 2 + power * (4 + i * 2.25) + lift * 1.8 + peak * 2.65;
                    result[i + 1] =
                        2.35 + (1 + (i == 2 ? lastWave : Wave(x, phase, i) * meet)) * span + corner;
                }
                if (lift < .001)
                    return;
                double envelope = Ease(f * 5) * Ease((1 - f) * 5);
                // Paired filaments share a spine. Their depth winds slowly through the
                // brighter thread, with a finer fast ripple travelling in the other direction.
                double tide = f * 8.5 - phase * 1.65 + .36 * Math.Cos(f * 17 + phase);
                double y =
                    7.5 + envelope *
                              (7.3 + peak * (9 + 7 * Math.Sin(tide) + 3.5 * Math.Sin(f * 17 + phase * 1.88)));
                result[4] = y;
                double twist = (1.55 + peak * 2.4) * envelope * Math.Sin(5.2 * tide + phase * 5.8);
                result[5] = y + twist;
                result[6] = y - twist;
                double a = f * 11 - phase * 1.54, b = f * 17 + phase, c = 27 * f - 1.9 * phase;
                double flowSin = (4 + peak * 6.5) * Math.Sin(a), flowCos = (4 + peak * 6.5) * Math.Cos(a);
                double fanCos = (y - 7) * .36 * Math.Sin(b) + 2.6 * Math.Cos(c);
                double fanSin = (y - 7) * .36 * Math.Cos(b) - 2.6 * Math.Sin(c);
                for (int i = 2; i < 10; i++)
                {
                    double side = flowSin * offsetCos[i] + flowCos * offsetSin[i] + fanCos * strandCos[i] +
                                  fanSin * strandSin[i];
                    result[5 + i] = Math.Max(.85, 7 + envelope * ((y - 7) * .64 + side));
                }
            }

            void Weave(int part)
            {
                var buffer = buffers[part] ?? (buffers[part] = new KnotsBuffer());
                var left = buffer.left;
                var right = buffer.right;
                var speeds = buffer.speeds;
                var wash = buffer.wash;
                int edge = braid.edge, side = braid.side, ncol = braid.length;
                bool horizontal = edge % 2 == 0, subtle = braid.subtle;
                float dpi = braid.dpi;
                double tm = braid.time, power = braid.power, lift = braid.lift, peak = braid.peak,
                       bright = braid.bright, level = braid.level, summit = braid.summit,
                       release = braid.release, extent = braid.extent, half = braid.half;
                double room = braid.room, lastLight = braid.lastLight;
                // Spread the light freed from the bezel into the first crest.
                // The strands and the width of the charged frame stay intact.
                double crestWidth = lift * Ease(release / .105) * (1 - Ease((release - .13) / .21));
                // The two strands run on offset clocks. Share the same
                // light at their join as they leave the edge.
                double join = (.465 - .93 * side) * Ease(release / .068);
                int glow = Math.Max(4, (int)((4.5 + 9.75 * power + 4.6 * crestWidth) * dpi));
                int spread = (int)Math.Ceiling((2.72 + lift * 1.36) * dpi), n = lift > .001 ? 15 : 4;
                int quant = Math.Max(3, (int)(dpi * (peak > .001 ? 4.4 : 6.5)));
                int washDepth = (int)Math.Min(depth, dpi * (7 + power * 16 + lift * 12 + peak * 14));
                var haze = dyes[D];
                double rise = braid.rise, meeting = Ease((level - .675) / .07);
                int knots = (ncol + quant - 1) / quant;
                int first = knots * part / braid.parts * quant;
                int end = knots * (part + 1) / braid.parts * quant;
                Knots(right, first / dpi, half, tm, power, lift, peak, horizontal);
                if (release > 0)
                    Unwind(right, first / dpi, half, tm, power, lift, release, edge, room);
                for (int p = first; p < end; p += quant)
                {
                    Array.Copy(right, left, n);
                    double d = (p + .5 * quant) / dpi;
                    Knots(right, (p + quant) / dpi, half, tm, power, lift, peak, horizontal);
                    if (release > 0)
                        Unwind(right, (p + quant) / dpi, half, tm, power, lift, release, edge, room);
                    for (int j = 0; j < n; j++)
                    {
                        speeds[j] = (right[j] - left[j]) / quant;
                    }
                    double taper = Math.Max(meeting, Ease((extent - d) / 55));
                    double entrance = horizontal ? .57 + .43 * Ease(d / 68) : Ease(d / 46);
                    double lightTime = join == 0 ? tm : tm + join * (1 - Ease((half - d) / 65));
                    double moving = Math.Cos(lightTime * 2 + d * .027);
                    double strength = bright * taper * entrance * (.91 + .09 * moving);
                    double shine = 0, echo = 0, age = 0, crest = 0;
                    if (release > 0)
                    {
                        age = release - Front(d, half, power, edge);
                        double flare = Ease(age / .058) * (1 - Ease((age - .115) / .128));
                        double silk = .5 + .5 * Math.Cos(lightTime * 1.8 - d * .032 + age * 7.7);
                        double punch = (.19 + .81 * power) * (subtle ? .47 : 1);
                        shine = strength * flare * punch;
                        crest = shine * (.25 + .75 * silk * silk) * power * Ease(age / .10);
                        echo = strength * punch * (.64 + .36 * silk) * Ease((age - .069) / .1) *
                               (1 - Ease((age - .19) / .39));
                        strength *= (1 - Ease((age - .139 - .066 * silk) / .486)) * lastLight;
                    }
                    double water = rise * Math.Max(Ease((extent * (.64 + .36 * power) - d) / 61),
                                                   Ease((level - .96) / .04));
                    double heather = summit * Ease((extent * .94 - d) / 62);
                    double deep = lift * Ease(d / 53) * Ease((extent - d) / 53) * strength;
                    double ridge = peak > .001 ? .5 + .5 * Math.Sin(.039 * d - 2.9 * tm) : 0;
                    double gleam = peak * deep * ridge * ridge * ridge * ridge * ridge;
                    double edgeHeat = bright * taper * entrance *
                                      (.93 + .07 * moving) * (145 + 28 * lift);
                    if (release > 0)
                        edgeHeat *= 1 - Ease((age - .044) / .29);
                    int sky = (int)Math.Max(1, Math.Min(depth, washDepth * (.77 + .14 * left[0])));
                    double delta = 1.0 / sky;
                    // The short gradient normally repeats for all samples in a knot.
                    bool same = taper >= .99 && (horizontal || p >= dpi * 44) && sky <= wash.Length;
                    if (same)
                    {
                        double f = 1;
                        for (int y = 0; y < sky; y++, f -= delta)
                            wash[y] = haze[(int)(edgeHeat * f * f)];
                    }
                    for (int x = p; x < Math.Min(ncol, p + quant); x++)
                    {
                        int start = basePixel + (side == 0 ? x : limit - 1 - x) * step;
                        double fade = 1;
                        double lip = horizontal ? 1 : Ease(x / (dpi * 44));
                        // The falloff and gap are constant for almost the entire edge.
                        if (same)
                        {
                            if (jump == 1)
                                Array.Copy(wash, 0, px, start, sky);
                            else
                                for (int y = 0, at = start; y < sky; y++, at += jump)
                                    px[at] = wash[y];
                        }
                        else
                        {
                            double powerAtX =
                                edgeHeat * lip * (taper < .99 ? Ease((extent - x / dpi) / 45) : 1);
                            for (int y = 0, at = start; y < sky; y++, at += jump, fade -= delta)
                                px[at] = haze[(int)(powerAtX * fade * fade)];
                        }
                        double rib = left[1] * dpi;
                        Soft(start, rib, spread + 2, V, 76 * strength);
                        Hair(start, rib, V, 208 * strength);
                        Hair(start, rib + .81, B, 130 * strength);
                        if (shine + echo > .001)
                        {
                            // Pulse inside the moving strands. A cooler wake and
                            // fine gilt seam split off as the strands unfold.
                            Soft(start, rib, glow * 2, V, 121 * shine + 26 * echo);
                            Soft(start, rib, glow, M, 161 * shine + 35 * echo);
                            Soft(start, rib, spread + 1, I, 166 * shine + 46 * echo);
                            double leading = left[3] * dpi;
                            Soft(start, leading, glow, V, 81 * shine);
                            // A white-hot crest follows the accelerating edge of
                            // the braid. Warm flashes only catch its high folds.
                            Soft(start, rib + glow * .58, glow * 2, B, 123 * shine);
                            Soft(start, rib + glow * .74, glow, G, 89 * crest);
                            Hair(start, rib, G, 225 * shine + 26 * echo);
                            Hair(start, rib + .61 * dpi, W, 206 * shine + 48 * echo);
                            double inner = left[2] * dpi;
                            Soft(start, inner, glow, B, 127 * shine + 34 * echo);
                            Hair(start, inner, W, 165 * shine + 51 * echo);
                            if (deep > .001)
                            {
                                double gold = left[6] * dpi;
                                Soft(start, gold, glow, G, (69 * shine + 11 * echo) * ridge);
                                Hair(start, gold, W, (187 * shine + 65 * echo) * ridge);
                                Soft(start, left[4] * dpi, spread + 2, V, 118 * shine + 25 * echo);
                            }
                        }
                        if (water > .001)
                        {
                            double temp = water * strength;
                            Soft(start, left[2] * dpi, spread, I, 50 * temp);
                            Hair(start, left[2] * dpi, I, 229 * temp);
                        }
                        if (heather > .001)
                        {
                            double temp = heather * strength;
                            Soft(start, left[3] * dpi, spread, M, 46 * temp);
                            Hair(start, left[3] * dpi, M, 182 * temp);
                        }
                        if (deep > .001)
                        {
                            double centre = left[4] * dpi;
                            Soft(start, centre, spread + 3, V, 54 * deep);
                            Hair(start, centre, B, 181 * deep);
                            Hair(start, centre + .73, W, 77 * deep + 67 * gleam);
                            Hair(start, left[5] * dpi, M, 106 * deep + 33 * gleam);
                            Hair(start, left[6] * dpi, G, 54 * deep + 113 * gleam);
                            for (int j = 7; j < n; j++)
                                Hair(start, left[j] * dpi,
                                     j % 3 == 0   ? M
                                     : j % 3 == 1 ? B
                                                  : I,
                                     (j % 2 == 0 ? 55 : 37) * deep);
                        }
                        if (shine > .001)
                        {
                            Soft(start, rib, spread + 1, W, 127 * shine);
                            Hair(start, rib, W, 239 * shine);
                            Hair(start, rib + 1.21 * dpi, G, 208 * crest);
                            Hair(start, left[2] * dpi, I, 216 * shine);
                            if (deep > .001)
                            {
                                Soft(start, left[5] * dpi, glow, M, 118 * shine);
                                Hair(start, left[6] * dpi, W, 153 * crest);
                            }
                        }
                        for (int j = 0; j < n; j++)
                            left[j] += speeds[j];
                    }
                }
            }

            internal void Flow(ColourMap tint, Graphics g, Rectangle rect, int edge, float dpi, double level, double clock,
                               double show, double bright, double half, double extent, double power,
                               double summit, double lift, double peak, double beat, bool subtle,
                               double release)
            {
                Prepare(rect.Width, rect.Height, edge, g != null);
                bool horizontal = edge % 2 == 0;
                double born = clock;
                if (release > 0)
                {
                    // The old motion coasts for part of a beat. Keep the original density
                    // and reach instead of replaying the charge animation in reverse.
                    clock += release * (.98 + power * .68) * (1 - .54 * release);
                }
                double room = depth / dpi - 3;
                double ash = release > 0 ? 1 - Ease((release - .063) / .23) : 1;
                double lastLight = release > 0 ? 1 - Ease((release - .141) / .621) : 1;
                // Floor samples at the seam belong to exactly one half.
                int halfCount = (limit + 1) / 2;
                int m = Math.Min(halfCount, (int)Math.Ceiling(extent * dpi));
                double rise = Ease((level - .12) / .39);
                braid = new Braid { edge = edge, dpi = dpi, subtle = subtle, power = power, lift = lift,
                                    peak = peak, bright = bright, level = level, summit = summit,
                                    release = release, extent = extent, half = half, room = room,
                                    rise = rise, lastLight = lastLight };
                for (int side = 0; side < 2; side++)
                {
                    int ncol = side == 0 ? m : Math.Min(m, limit - halfCount);
                    double tm = clock + .93 * side;
                    if (lastLight < .001)
                    {
                        Shed(edge, side, release, dpi, born + .93 * side, half, extent, power, lift, peak,
                             bright, horizontal, subtle);
                        continue;
                    }
                    braid.side = side;
                    braid.length = ncol;
                    braid.time = tm;
                    // Split only the brightest part of a large desktop release. Neighbouring
                    // columns share a knot but no pixels. Sparks cross columns after the join.
                    braid.parts = EdgeCanvas.PartCount(2 * ncol, g == null && !subtle, level, release);
                    if (braid.parts > 1)
                        System.Threading.Tasks.Parallel.For(0, braid.parts, weave);
                    else
                        Weave(0);
                    for (int k = 0; k < 3 && ash > .001; k++)
                    {
                        double f = Frac(tm * .31 + k * .34), x = f * extent;
                        double gain = ash * bright *
                                      (k == 0   ? 1
                                       : k == 1 ? rise
                                                : summit) *
                                      Math.Sin(f * Math.PI);
                        Knots(right, x, half, tm, power, lift, peak, horizontal);
                        if (release > 0)
                            Unwind(right, x, half, tm, power, lift, release, edge, room);
                        Glint(side == 0 ? dpi * x : limit - 1 - dpi * x, right[k + 1] * dpi,
                              (4.1 + 2.2 * power) * dpi,
                              k == 0   ? G
                              : k == 1 ? I
                                       : M,
                              gain);
                    }
                    // Tiny beads of light travel with the braid. Edge fading makes the
                    // handoff at the middle of the screen continuous in either direction.
                    if (peak > .001 && ash > .001)
                    {
                        for (int bead = 0; bead < 6; bead++)
                        {
                            double f = Frac(tm * .093 + bead / 6.0), x = f * extent;
                            Knots(right, x, half, tm, power, lift, peak, horizontal);
                            if (release > 0)
                                Unwind(right, x, half, tm, power, lift, release, edge, room);
                            double a = ash * peak * bright * Ease(x / 62) * Ease((extent - x) / 62) *
                                       (.58 + .31 * Math.Sin(tm * 2.3 + bead));
                            Glint(side == 0 ? dpi * x : limit - 1 - dpi * x, right[5 + bead % 2] * dpi,
                                  (1.9 + 1.35 * Math.Sin(f * Math.PI)) * dpi, bead % 2 == 0 ? W : G, a);
                        }
                    }
                    int count = subtle ? 11 : 47;
                    for (int j = 0; j < count; j++)
                    {
                        double amount = Clamp(2 + power * (Math.Min(27, count) - 1) + 19 * lift - j);
                        if (amount <= 0)
                            break;
                        double seed = j * .61803399 + .131 * side + .185 * edge;
                        double at = Frac(seed + .041 * Math.Sin(j * 2.7 + tm * .61));
                        double age = Frac(tm * (.33 + .29 * Frac(j * .44)) + .24 + seed * 3.6);
                        double x = extent * at,
                               y = 3 + (3 + level * (11 + 12 * Frac(seed * 4.73) +
                                                     24 * lift * (.48 + .52 * Math.Sin(3 * seed)))) *
                                           age;
                        double alpha = lastLight * amount * show * (.72 + .24 * Math.Sin(tm + seed)) *
                                       Math.Sin(Math.PI * age) * Ease((extent - x) / 17);
                        double size = j % 5 == 0 ? 2.1 + (1.6 + peak * 1.85) * Math.Sin(age * 3)
                                                 : .64 + 1.34 * Frac(seed * 1.41);
                        Glint(side == 0 ? dpi * x : limit - 1 - dpi * x, y * dpi, dpi * size,
                              j % 4 == 0   ? G
                              : j % 3 == 0 ? I
                              : j % 2 == 1 ? B
                                           : M,
                              alpha);
                    }
                    if (release > 0)
                        Shed(edge, side, release, dpi, born + .93 * side, half, extent, power, lift, peak,
                             bright, horizontal, subtle);
                }
                if (horizontal && ash > .001)
                    Lace(dpi, clock, show * ash, level, power, summit, lift, peak, beat);
                double joined = show * ash * Ease((level - .56) / .31);
                if (joined > .006)
                    CornerThreads(edge, dpi, clock, joined, peak);
                Finish(g, rect, tint, edge, dpi, level, born, subtle, release);
            }
        }
    }
}
