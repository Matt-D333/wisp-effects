// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;

namespace WispDesktop
{
    internal static partial class Kaleidoscope
    {
        internal static readonly Theme Profile = new Theme(
            ThemeId.Kaleidoscope, "Kaleidoscope", "Fold the spectrum.", "Inside out", 0x65F9E7, 0xFFF7FD,
            0x110B29,
            new[] { "Inside out", "Prism ink", "Refraction", "Time fold", "Infinity knot", "Looking glass",
                    "Crystal seed", "Liquid silk", "Opal edge", "Helix", "Twin mirrors", "Iridescence",
                    "Ghost light" },
            new[] {
                "Type to draw liquid colour through a hall of mirrors. Enter turns the pattern inside out.",
                "A slip of glass splits into colour. Erasing draws the fragments back through the lens.",
                "Copy gathers a spectrum into a prism. Paste fans it out. Wisp never opens the clipboard.",
                "Reflections spiral back through a square tunnel.",
                "A strip of light ties itself into a knot. Check the app itself to confirm the save.",
                "One line of mirrored light folds shut as you switch windows.",
                "A tiny crystal unfolds around the click, then scatters into splinters.",
                "A film of iridescent light twists as you drag. Release to let it dissolve.",
                "Reflected colours catch the edges of an exposed selection.",
                "Twin waves of light twist in the direction of the scroll.",
                "A geometric echo slips between two matching lenses at the display boundary.",
                "A narrow band of shifting colour threads through the gaps in the taskbar.",
                "Reflections trail behind the pointer. The panel here uses example readings."
            },
            new VoiceBalance(.88, .87, .92, .92, .91, .84), 148);

        const double Tau = 2 * Math.PI;
        const int White = 0xFFFBEF, Blue = 0x4946FF;

        static readonly int[] spectrum = Spectrum();

        static int[] Spectrum()
        {
            int[] stops = { 0x4000DF, 0x7640FE, 0xD034FF, 0xFF218A, 0xFF6356, 0xFFCF47,
                            0xDCFF78, 0x20FFDB, 0x17D1FF, 0x1857FF };
            var colors = new int[1024];
            for (int i = 0; i < colors.Length; ++i)
            {
                double s = (double)stops.Length * i / colors.Length;
                int k = (int)s;
                colors[i] = Mix(stops[k], stops[(k + 1) % stops.Length], s - k);
            }
            return colors;
        }

        static int Mix(int a, int b, double t)
        {
            int f = (int)(256 * EdgeCanvas.Unit(t));
            int r = 256 - f;
            return ((((a & 0xFF00FF) * r + (b & 0xFF00FF) * f) >> 8) & 0xFF00FF) |
                   ((((a & 0xFF00) * r + (b & 0xFF00) * f) >> 8) & 0xFF00);
        }

        internal static int Hue(double turn)
        {
            return spectrum[(int)(turn * 1024 + 32768) & 1023];
        }

        static class Film
        {
            internal static readonly int[] Diffraction = MakeFilm();

            static int[] MakeFilm()
            {
                double[] line = { 0, .058, .11, .18, .23, .32, .42, .55, .62, .69, .79, .89, .93, 1 };
                double[] turn = { .04, .02, .02, .06, .08, .11, .20, .22, .21, .23, .42, .46, .47, .53 };
                double[] shine = { 0, .64, .02, -.18, -.02, -.27, -.55, -.62, -.21, -.31, -.26, .07, .76, .36 };
                double[] opacity = { .0, .94, .88, .72, .7, .63, .54, .41, .65, .56, .52, .81, .98, 0 };
                var data = new int[128 * 128];
                for (int i = 0, k = 0; i < 128; i++)
                {
                    double t = i / 127.0;
                    while (line[k + 1] < t)
                        k++;
                    double u = (t - line[k]) / (line[k + 1] - line[k]);
                    double shade = shine[k] + (shine[k + 1] - shine[k]) * u;
                    double h = turn[k] + (turn[k + 1] - turn[k]) * u;
                    int a = (int)(255 * (opacity[k] + (opacity[k + 1] - opacity[k]) * u));
                    for (int j = 0; j < 128; j++)
                    {
                        int col = Mix(Hue(j / 128.0 + h), shade > 0 ? White : 0x130343,
                                      Math.Abs(shade) * .88);
                        data[j * 128 + i] = col | (a << 24);
                    }
                }
                return data;
            }
        }

        static void Silk(EdgeCanvas c, int x, double y, double width, int color, double opacity)
        {
            double b = y * c.Scale - .5;
            double r = width * c.Scale + .72;
            int j = Math.Max(0, (int)Math.Ceiling(b - r));
            int last = Math.Min(c.Height - 1, (int)(b + r));
            int p = c.Origin + c.Along * x + c.Inward * j;
            double f = 1 / (r * r);
            for (; j <= last; j++, p += c.Inward)
            {
                double q = Math.Max(0, 1 - (j - b) * (j - b) * f);
                c.Blend(p, color, (int)(255 * opacity * q * q));
            }
        }

        // Signed width lets a ribbon turn edge-on before showing its reverse.
        static void Sheet(EdgeCanvas c, int x, double mid, double w, double hue, double alpha)
        {
            if (alpha <= .005)
                return;
            double span = Math.Abs(w) * c.Scale + .92;
            double y = mid * c.Scale - .5;
            int first = Math.Max(0, (int)Math.Ceiling(y - span));
            int last = Math.Min(c.Height - 1, (int)Math.Floor(y + span));
            int p = c.Origin + c.Along * x + c.Inward * first;
            int row = ((int)(hue * 128 + 4096) & 127) * 128;
            double inc = (w < 0 ? -63 : 63) / span;
            double v = 63.5 + (first - y) * inc;
            int[] data = Film.Diffraction;
            double fill = EdgeCanvas.Unit((span - 1.0) / 5.0);
            for (int j = first; j <= last; j++, p += c.Inward, v += inc)
            {
                int color = data[row + (int)v];
                c.Blend(p, color & 0xffffff, (int)(((uint)color >> 24) * alpha * fill));
            }
            Silk(c, x, mid + .9 * w, .98 - .51 * fill, Hue(hue + .47), alpha * .88);
            Silk(c, x, mid - .87 * w, .87 - .51 * fill, Mix(Hue(hue), White, .24), alpha * .81);
        }

        // Reflect the sample through three mirrors. A spiral deformation
        // before the fold opens the centre, like turning the end of the tube.
        static void Lens(EdgeCanvas c, double x, double y, double radius, double phase, double hue,
                         double opening, double a)
        {
            if (a < .012 || radius < .38)
                return;
            c.Dot(x, y, radius * 1.38, Hue(hue + .09), .48 * a);
            double sx = x * c.Scale - .5, sy = y * c.Scale - .5, r = radius * c.Scale;
            double turn = .42 * Math.Sin(phase) + .31 * phase;
            double co = Math.Cos(turn) / r, si = Math.Sin(turn) / r;
            int x0 = Math.Max(0, (int)Math.Floor(sx - r)), x1 = Math.Min(c.Width - 1, (int)Math.Ceiling(sx + r));
            int y0 = Math.Max(0, (int)Math.Floor(sy - r)), y1 = Math.Min(c.Height - 1, (int)Math.Ceiling(sy + r));
            double bevel = .51 + .09 * Math.Cos(phase * .81);
            double fire = .11 * Math.Sin(phase * 1.1);
            double twist = .59 * Math.Sin(phase * .75) + .62 * opening;
            for (int j = y0; j <= y1; j++)
            {
                int p = c.Origin + x0 * c.Along + j * c.Inward;
                double u = (x0 - sx) * co + (j - sy) * si;
                double v = (j - sy) * co - (x0 - sx) * si;
                for (int i = x0; i <= x1; i++, p += c.Along, u += co, v -= si)
                {
                    double d = u * u + v * v;
                    if (d > 1)
                        continue;
                    double spin = (d - .4) * twist, taper = 1 - spin * spin * .48;
                    double f = Math.Abs(u * taper - v * spin);
                    double g = Math.Abs(v * taper + u * spin);
                    if (g > f * .577350269)
                    {
                        double h = f * .5 + .866025404 * g;
                        g = Math.Abs(g * .5 - .866025404 * f);
                        f = h;
                    }
                    double left = f * .5 - .866025404 * g;
                    double inside = f * .866025404 + g * .5;
                    double a1 = Math.Abs(f - bevel + g * .42) + g * 1.93;
                    double a2 = Math.Abs(inside - .42 - fire + left * .78) + left * 2.11;
                    double crystal = Math.Min(a1, a2);
                    double edge = EdgeCanvas.Unit((.54 - crystal) * r * .47);
                    double hole = EdgeCanvas.Unit((d - opening * .25) * 12);
                    if (edge * hole <= 0)
                        continue;
                    double glint = EdgeCanvas.Unit(1.05 - r * Math.Abs(crystal - .25) * .45);
                    double seam = EdgeCanvas.Unit(1.16 - r * Math.Abs(a1 - a2) * .49);
                    double field = a1 > a2 ? inside * .57 + .21 : .01 - f * .39;
                    double h1 = hue + field + .21 * (g + left) + .6 * crystal;
                    int color = Mix(Hue(h1), 0x10083E, .64 - crystal * .85);
                    color = Mix(color, Hue(hue + field + .41), EdgeCanvas.Unit(1.33 - r * Math.Abs(a1 - .39) * .69));
                    c.Blend(p, Mix(color, White, .86 * glint * glint + .42 * seam),
                            (int)(a * edge * hole * (188 + 66 * glint)));
                }
            }
            c.Dot(x, y, radius * .25, Hue(hue + .45), .94 * a * (1 - opening));
            c.Dot(x, y, radius * .098, White, a * (1 - opening));
        }

        internal static void Paint(EdgeCanvas c)
        {
            double q = c.Energy, u = Math.Max(0, c.Release);
            double live = c.Show * (1 - EdgeCanvas.Smooth((u - .18) / .47));
            double t = (c.Phase + .95 * u) * (c.Quiet ? .24 : 1);
            double power = EdgeCanvas.Smooth((q - .35) / .65);
            double kick = EdgeCanvas.Smooth(u / .15) * (1 - EdgeCanvas.Smooth((u - .16) / .36));
            if (c.Quiet)
                kick *= .15;
            double rise = c.Quiet ? 0 : power * EdgeCanvas.Smooth(u / .37);
            double beat = c.Quiet ? 0 : c.Beat;
            double half = c.Length * .5;
            double range = Math.Min(half + 42, 14 + half * EdgeCanvas.Smooth(q / .86) + 46 * q);
            double pitch = 247 + 21 * Math.Cos(.23 * t);
            double hue = .694 + .078 * t + .22 * u;
            double lift = 6 + 10 * q + 7 * power + .67 * beat;
            double f0 = .57 * Math.Cos(t * .59);
            double pulse = (1 + .036 * beat + .23 * kick) * (.31 + .69 * q);
            double freq = Tau / pitch;
            double fold = c.Quiet ? 0 : power * EdgeCanvas.Smooth((u - .035) / .36);
            double centerLight = lift + 2 + 2.6 * Math.Sin(-t * .78 + f0) + 52 * rise + 4 * kick;
            bool vertical = (c.Side & 1) != 0;

            int from = c.Width / 2;
            int to = Math.Min(c.Width, (int)Math.Ceiling((half + range) * c.Scale));
            if (live > .003)
            {
                c.Columns(from, to, (first, lastColumn) => {
                    for (int i = first; i < lastColumn; i++)
                    {
                        double d = (i + .5) / c.Scale - half;
                        double gain = live * EdgeCanvas.Smooth((range - d) / 38);
                        double clearance = half - d;
                        double taper = EdgeCanvas.Smooth((clearance - (vertical ? 0 : 44)) / 62);
                        if (!vertical)
                            gain *= EdgeCanvas.Smooth((clearance - 28) / 35);
                        if (gain < .005)
                            continue;
                        double p = d * freq;
                        p += fold * (.45 * Math.Sin(p * .81 + .96 * t) - .16 * Math.Sin(2.1 * p - .6 * t));
                        p += (1 - .71 * fold) * (.16 * Math.Sin(2 * p + t * .73) +
                                                    .094 * Math.Cos(3.47 * p - t * .41));
                        double wave = Math.Cos(p);
                        double e = Math.Sin(1.71 * p - t * .78 + f0);
                        double a = Math.Cos(p * .54 + t * .65 + .48 * e);
                        double b = Math.Sin(p * 1.265 - t * .45 + .65 * wave);
                        double winding = Math.Cos(2 * p - .29 * t + .46 * b);
                        double center = lift + pulse * (4.29 * e + 2.81 * wave + 1.65 * winding);
                        center += rise * (33 + 8 * a + 11 * e + 11 * wave) + kick * q * (2 + b);
                        center += (centerLight - center) * (1 - EdgeCanvas.Smooth(d / (21 + 67 * rise))) * power;
                        center = 15 + (center - 15) * taper;
                        double layer = (7.25 + 1.78 * b + 3.85 * rise) * pulse * taper;
                        double h = hue + (.046 * p + .13 * e + .07 * wave + .08 * a) * taper;
                        double top = center + layer * (.94 * a - .53 * b);
                        double low = center - layer * (1.21 * a + .68 * winding);
                        double turn = fold * (1.45 + .55 * winding);
                        double w = layer * (b + .57 * wave) * (1 - turn);
                        double v = layer * (a - .69 * b) * (1 - 1.73 * fold);
                        w += layer * .18 * Math.Cos(7.2 * p + 2 * a);
                        v += layer * .16 * Math.Sin(5.6 * p + 3 * b);
                        double flareAngle = layer * fold * (1.26 + .53 * b + .29 * e);
                        low += flareAngle;
                        top -= flareAngle;
                        top += layer * .19 * Math.Sin(11 * p + a + t * .62);
                        low -= layer * .12 * Math.Cos(14 * p + b - t);
                        double strength = gain * (.68 + .28 * power + .33 * kick);
                        if (vertical && clearance < 15)
                        {
                            double bridge = EdgeCanvas.Smooth(clearance / 15);
                            Silk(c, i, center, 3.6, Hue(hue), gain * .4 * (1 - bridge));
                            Silk(c, i, center, .86, Mix(Hue(hue), White, .43), gain * .99 * (1 - bridge));
                            strength *= bridge;
                            gain *= bridge;
                        }
                        if (fold > .004)
                            Fold(c, i, center, layer, h, p, t, fold, gain);
                        if (power > 0 && taper > 0)
                            Etch(c, i, center, layer, h, p, t, power * gain * taper, rise);
                        Silk(c, i, center, 6.5 + 1.62 * layer, Hue(h + .15), gain * (.12 + .26 * q));
                        Sheet(c, i, low, v, h + .46, strength * .93);
                        Sheet(c, i, top, w, h, strength);
                        double voice = Math.Cos(3.41 * p + b * 1.8 - t);
                        double skirt = layer * (.39 * voice + .22 * e + .8 * winding);
                        double height = center + skirt;
                        Silk(c, i, height, 1.5, Hue(h + .86), .46 * gain);
                        Silk(c, i, height, .45, Mix(Hue(h + .77), White, .47), .87 * gain);
                        double flare = EdgeCanvas.Unit(1 - Math.Abs(w - v) * .39) * gain * power;
                        if (flare > .03)
                        {
                            Silk(c, i, top + w * .66, 5.6, Hue(h + .31), flare * .54);
                            Silk(c, i, top + w * .66, .68, White, flare * .67);
                        }
                    }
                });
                Mirror(c, to);
                if (!vertical && half > 71)
                    Corners(c, live * EdgeCanvas.Smooth((range - half + 29) / 68), t, hue, rise);
                double r = 2 + 23.4 * power + .45 * beat + 19.6 * kick;
                if (power > .02)
                    Lens(c, half, centerLight, r,
                         .83 * t + 2.1 * rise, hue, .56 * rise, live * EdgeCanvas.Smooth(power / .21));
            }
            Shards(c, range, t, u, power, hue, kick);
        }

        static void Fold(EdgeCanvas c, int i, double y, double s, double h, double p, double t,
                         double fold, double gain)
        {
            double a = gain * fold;
            double f = Math.Sin(t * .31 + p * 2.14);
            double bend = Math.Cos(p * 1.43 - t + f);
            double dx = s * (1.49 + 1.48 * bend) * fold;
            double mid = y + dx;
            double w = s * (.96 * f + .38) * fold;
            Sheet(c, i, mid, w, h + .71 + bend * .21, a * (.73 + .16 * f));
            Silk(c, i, y - dx * .83, .67, Hue(h + .34), a * (.46 + .23 * f));
            Silk(c, i, mid + w * 1.47, .57, Mix(Hue(h + .38), White, .31),
                 a * (.74 - .21 * f));
        }

        static void Mirror(EdgeCanvas c, int to)
        {
            int begin = (c.Width + 1) / 2;
            int end = c.Width - begin - 1;
            for (int j = 0, row = c.Origin; j < c.Height; j++, row += c.Inward)
            {
                int dest = row + end * c.Along, src = row + begin * c.Along;
                for (int i = begin; i < to; i++, src += c.Along, dest -= c.Along)
                    c.Pixels[dest] = c.Pixels[src];
            }
        }

        static void Etch(EdgeCanvas c, int i, double center, double layer, double h, double p, double t,
                         double a, double rise)
        {
            double fan = Math.Cos(1.52 * p + .49 * t);
            double s = Math.Sin(2.88 * p + fan + t * .24);
            double inner = (1.06 + .62 * fan + .62 * s) * layer;
            double y = center + inner;
            double light = a * (.56 + .34 * s - .1 * fan);
            Silk(c, i, y, 1.77 + .65 * s, Hue(h + .24), light * .5);
            Silk(c, i, y, .41, Mix(Hue(h + .27), White, .26), light);
            double crease = .5 + .5 * Math.Sin(12.2 * p + 2 * s - t);
            Silk(c, i, y + layer * (.26 + .64 * crease), .51, Hue(h + .3), light * (.19 + .29 * crease));
            double contour = Math.Sin(8.8 * p + 4.2 * s + .8 * t);
            double v = center - layer * (1.02 + .38 * s + .53 * contour);
            Silk(c, i, v, .48 + .5 * rise, Hue(h), a * (.48 + .2 * fan));
        }

        static void Corners(EdgeCanvas c, double a, double t, double hue, double rise)
        {
            if (a < .005)
                return;
            for (int end = 0; end < 2; end++)
            {
                for (int j = -2; j <= 2; j++)
                {
                    double x = end == 0 ? 68 : c.Length - 68, y = 15;
                    for (int i = 1; i <= 28; i++)
                    {
                        double f = i / 28.0;
                        double h = Math.Sin(f * Math.PI);
                        double yaw = Math.Cos(f * Tau + t + j);
                        double r = 49 + h * (7 * yaw + j * 4.9 - 13 * rise);
                        double nx = 64 - Math.Sin(f * Tau / 4) * r;
                        if (end == 1)
                            nx = c.Length - nx;
                        double ny = 64 - Math.Cos(f * Tau / 4) * r;
                        double light = a * EdgeCanvas.Smooth(f * 6);
                        if (j != 0)
                            light *= EdgeCanvas.Smooth((1 - f) * 6);
                        int tint = Hue(hue + j * .16 + .31 * (1 - f));
                        if (j == 0)
                            c.Line(x, y, nx, ny, 4, tint, .22 * light);
                        c.Line(x, y, nx, ny, j == 0 ? 1.55 : .73, j == 0 ? Mix(tint, White, .31) : tint,
                               .83 * light);
                        x = nx;
                        y = ny;
                    }
                }
                double pos = 22 + 11 * rise;
                Lens(c, end == 0 ? pos : c.Length - pos, pos, 16 + 5 * rise, t + end, hue + .6,
                     rise * .57, a);
            }
        }

        static void Shards(EdgeCanvas c, double range, double t, double u, double power,
                           double hue, double kick)
        {
            double half = c.Length * .5, q = c.Energy;
            double bloom = EdgeCanvas.Smooth((q - .39) * 1.9);
            int count = 1 + (int)(range / 6.4);
            for (int j = -count; j <= count; j++)
            {
                double n = EdgeCanvas.Seed(j + 743), w = EdgeCanvas.Seed(j * 91 + 71);
                double x = j * 6.4 + (n - .5) * 13;
                double a = c.Show * EdgeCanvas.Smooth((range - Math.Abs(x)) / 29);
                double travel = EdgeCanvas.Smooth((u - n * .13) / (.48 + w * .34));
                double yaw = t * .73 + j * .94;
                double dx = Math.Cos(yaw), dy = Math.Sin(yaw);
                double glitter = .5 + .5 * Math.Sin(j * 17.1 + t * 1.47 + travel * 6.1);
                double scatter = c.Quiet ? 0 : EdgeCanvas.Smooth(u / .17) *
                                                     (1 - EdgeCanvas.Smooth((u - .32) / .61));
                a *= (1 - EdgeCanvas.Smooth((u - .41 - w * .17) / .42)) *
                     (.11 + .79 * bloom + .44 * kick) * (.29 + .71 * glitter);
                if (a < .011)
                    continue;
                double y = 6 + q * (5 + 19 * w) + (.5 + .5 * dy) * (16 + 8 * bloom) * n;
                y += travel * ((c.Quiet ? 6 : 15 + 83 * power) * (.22 + .74 * w));
                x += half + dx * ((c.Quiet ? 4 : 24) * travel + n * 9);
                double s = (.38 + 1.83 * n * n + scatter * (2.7 + 1.24 * w)) * (.61 + .38 * glitter);
                int color = Hue(hue + n + .21 * travel);
                if (n > .62 || scatter > .15)
                {
                    c.Dot(x, y, 1.9 * s + 1, color, .43 * a);
                    c.Line(x - s * dx, y - s * dy, x + s * dx, y + s * dy, .93, color, a);
                    if (n > .8)
                    {
                        c.Line(x + s * dy * .66, y - s * dx * .66, x - s * dy * .66, y + s * dx * .66,
                               .68, White, a);
                        c.Dot(x, y, .92, White, a);
                    }
                    else
                        c.Line(x + s * dx, y + s * dy, x + s * (.3 * dx - .43 * dy),
                               y + s * (.3 * dy + .43 * dx), .75, White, a);
                }
                else
                    c.Dot(x, y, .7 + n, color, a);
            }
        }
    }
}
