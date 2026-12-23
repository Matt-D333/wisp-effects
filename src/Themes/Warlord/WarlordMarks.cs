// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;

namespace WispDesktop
{
    internal static partial class Warlord
    {
        const int Iron = 0x322930, Black = 0x411B16, Rust = 0x9F3817, Brass = 0xB36735;
        const int Lava = 0xFF5B0E, Gold = 0xFFB235, Ivory = 0xFFF6D4;

        static double Ease(double t)
        {
            return Marks.Smooth(t);
        }

        // Torn scale from the forge. Half dark metal, half newly exposed
        // hot edge. A spark in flight has a long fine tail and a white nose.
        static void Flake(Marks m, double x, double y, double angle, double r, double a, double heat = 1)
        {
            if (a < .01 || r < .09)
                return;
            double dx = r * Math.Cos(angle), dy = r * Math.Sin(angle);
            if (heat > .31)
                m.Light(x, y, 2.86 * r, Lava, .54 * a * heat);
            m.Facet(x - 1.56 * dx, y - 1.56 * dy, x + .87 * dx, y + .87 * dy, x - dy * .61, y + dx * .61,
                    Iron, .81 * a);
            m.Facet(x - dx, y - dy, x + dx, y + dy, x + dx * .34 + dy * .51, y + dy * .34 - dx * .51,
                    heat > .61 ? Lava : Brass, a);
            m.Line(x - .9 * dx, y - .9 * dy, x + .79 * dx, y + .79 * dy, .21 + .49 * r, Rust, .86 * a);
            m.Line(x - .25 * dx, y - .25 * dy, x + .79 * dx, y + .79 * dy, .22 + .39 * r, Gold, a * heat);
            if (r > 1.14)
                m.Line(x + .28 * dx, y + .28 * dy, x + .72 * dx, y + .72 * dy, .16 + .21 * r, Ivory,
                       a * heat);
        }

        // A tongue of fire has a curling outer sheet and a thinner hot seam.
        // Move folds up the sheet with age. Never reseed a frame or sample the desktop.
        static void Lick(EdgeCanvas c, double x, double y, double width, double length,
                         double lean, double wave, double a, bool textured = true)
        {
            if (a < .01 || length < .8 || width < .15)
                return;
            double scale = c.Scale;
            double root = c.Height * .5 + y * scale;
            int first = Math.Max(0, (int)(root - length * scale));
            int last = Math.Min(c.Height, (int)(root + .52 * width * scale + 1));
            int[] tones = Heat.Palette;
            byte[] flow = textured ? Preheat().Result : null;
            int shift = (int)(wave * 3900);
            for (int j = first; j < last; j++)
            {
                double lift = (root - j - .5) / scale;
                double v = EdgeCanvas.Unit(lift / length);
                double curl = Math.Sin(7.2 * v - wave), roll = Math.Cos(13.6 * v - 1.37 * wave);
                double drift = lean * v + width * v * (.79 * curl + .36 * roll);
                double centre = c.Width * .5 + (x + drift) * scale;
                double radius = width * (1 - v) * (.86 + .27 * curl + .15 * roll) + .17;
                double foot = EdgeCanvas.Unit(1 + lift * 2 / width);
                double heat = (1 - .63 * v) * foot;
                double crease = .53 * Math.Sin(wave * .83 - 9.8 * v);
                int left = Math.Max(0, (int)(centre - radius * scale - 1));
                int right = Math.Min(c.Width, (int)(centre + radius * scale + 1));
                for (int i = left; i < right; i++)
                {
                    double d = (i + .5 - centre) / (radius * scale);
                    double ridge = Math.Max(0, 1 - 2.65 * Math.Abs(d - crease));
                    double fuel = heat - d * d * .75 + .25 * ridge;
                    if (flow != null)
                    {
                        // Both octaves travel with the flame. A hot ridge
                        // breaks into small detached threads as it cools.
                        int sx = (int)(d * 11200 + v * 3100), sy = (int)(v * 24800) - shift;
                        double swirl = Sample(flow, sx, sy) * .0031
                                     + Sample(flow, sx * 2, 2 * sy + shift / 3) * .0017 - .61;
                        fuel += swirl * (.76 + .69 * v) - .084;
                    }
                    double alpha = EdgeCanvas.Unit(fuel * 2.7) * (1 - Ease((v - .78) / .22));
                    if (alpha > 0)
                        c.Blend(j * c.Width + i, tones[(int)(511 * EdgeCanvas.Unit(fuel))], (int)(255 * a * alpha));
                }
            }
        }

        // Work in units of a 22 px cell. The baseline lights first, then the
        // flame rolls along its right edge, leaving the middle of the letter clear.
        internal static void Letter(Marks m, double x, double y, double w, double h, int salt, bool writing,
                                    double u, double a, double reach)
        {
            if (a < .01 || h <= 0)
                return;
            var state = m.Target.Save();
            float s = (float)(h / 22);
            m.Target.TranslateTransform((float)x, (float)(y + h * .405));
            m.Target.ScaleTransform(s, s);
            double wind = 2 * Marks.Rand(salt + 13) - 1;
            double lip = w * .44 / s;
            double slide = Ease((u + .025) / .24);
            double root = writing ? lip * (2 * slide - 1) : 1.4 * wind;
            double hot = a * (1 - Ease((u - (writing ? .36 : .08)) / (writing ? .55 : .39)));
            double rise = 1 - (1 - u) * (1 - u);
            double flare = Ease((u + .03) / .32);
            double length = reach * (writing ? (20 + 3 * wind) * flare : 14 * (1 - Ease(u / .56)));
            double lift = writing ? 3 * u : 9 * u;
            double wave = wind * 3 + u * 9;
            double left = writing ? -lip : -lip * (1 - slide);
            double right = writing ? root : lip * (1 - slide);
            m.Light(root, -3 - lift, 12, Lava, .78 * hot);
            m.Line(left, 0, right, 0, 2.08, Rust, .79 * hot);
            m.Line(left, -.38, right, -.38, .94, Gold, hot);
            if (length > 1 && hot > .02)
            {
                var fire = Marks.Plate(16, 29);
                double breadth = (writing ? 3.25 : 5.1 * (1 - u)) * reach;
                Lick(fire, 0, -lift, breadth, length, wind * 3.1, wave, .97 * hot, false);
                Lick(fire, -breadth * .53, -lift, breadth * .55, length * .71, -3.6, wave + 3.2, .86 * hot, false);
                Lick(fire, breadth * .66, -lift, breadth * .45, length * .82, 3, wave + 1.86, .81 * hot, false);
                m.Target.TranslateTransform((float)root, 0);
                m.Project(fire);
                m.Target.TranslateTransform((float)-root, 0);
            }
            m.Light(root, -1.4 - lift, 5.5, Gold, hot);
            m.Line(root - .94, -.6 - lift, root + .64, -1.6 - lift, 1.16, Ivory, hot);
            if (!writing)
                AshCurl(m, wind, u, a, reach);
            // Eject sparks faster than the gas. The cooling fragments rise
            // through the smoke left by Backspace and Delete.
            int count = reach < 1 ? 3 : writing ? 7 : 11;
            for (int i = 0; i < count; i++)
            {
                int id = salt + i * 31;
                double f = Marks.Rand(id + 7), b = Marks.Rand(id + 17), side = f * 2 - 1;
                double travel = Ease((u + .04 - b * .065) / .78);
                double drift = (writing ? 9 : 17) * travel + 2;
                double px = (writing ? root : 0) + reach * (side * drift + 2 * travel * Math.Sin(wave + i));
                double py = -reach * (2 * b + (writing ? 11 + 20 * b : 17 + 30 * b) * (.63 * travel + .37 * rise));
                double heat = 1 - Ease((u - .14 - f * .29) / .46);
                double bright = a * (.69 + .31 * b);
                double size = (.75 + 1.02 * b) * (1 - .4 * u);
                if (i % 2 == 0)
                    m.Line(px - 1.86 * side, py + 3.8 * b, px, py, .72, Lava, bright * heat);
                Flake(m, px, py, -1.57 + side * (.59 + u * (writing ? 1 : 4)), size, bright, heat);
            }
            m.Target.Restore(state);
        }

        // Thin sheets separate as they cool. A dark inner fold stays visible on
        // paper while the warm, narrow rim catches the light on dark backgrounds.
        static void AshCurl(Marks m, double wind, double u, double a, double reach)
        {
            double show = Ease(u / .23) * a;
            if (show < .015)
                return;
            var smoke = Marks.Plate(21, 23);
            double drift = u * reach;
            for (int i = 0; i < 3; i++)
            {
                double phase = 2.1 * i + wind, lift = drift * (10 + 5 * i);
                double length = (11 + 3.2 * i + 17 * u) * reach;
                double spread = (3.2 + 6.7 * u) * reach;
                for (int j = 0; j < smoke.Height; j++)
                {
                    double v = (40 - (j + .5) / smoke.Scale - lift) / length;
                    if (v <= 0 || v >= 1)
                        continue;
                    double angle = v * 6.1 - u * 6.7 + phase;
                    double fold = Math.Sin(angle) + .26 * Math.Sin(angle * 2.8);
                    double centre = spread * ((i - 1) * .48 + v * (.78 * fold + .69 * wind));
                    double width = (.83 + v * 1.92 + u * 2.6) * (.78 + .37 * Math.Cos(angle * 2.1));
                    double density = 4 * v * (1 - v) * show;
                    double rim = .39 * Math.Cos(angle * 1.4);
                    int x0 = Math.Max(0, (int)((21 + centre - width) * smoke.Scale));
                    int x1 = Math.Min(smoke.Width, (int)((21 + centre + width) * smoke.Scale + 1));
                    for (int k = x0; k < x1; k++)
                    {
                        double d = ((k + .5) / smoke.Scale - 21 - centre) / width;
                        double gas = Math.Max(0, 1 - d * d);
                        double light = Math.Max(0, 1 - 2.7 * Math.Abs(d - rim));
                        int p = j * smoke.Width + k;
                        smoke.Blend(p, 0x594042, (int)(113 * density * gas));
                        smoke.Blend(p, 0xFFEBD5, (int)(128 * density * gas * (.31 + light * light)));
                    }
                }
            }
            m.Target.TranslateTransform(0, -17);
            m.Project(smoke);
            m.Target.TranslateTransform(0, 17);
        }

        // A knot of flame with folding, separated tips. The smaller mark is
        // drawn in the taskbar and HUD. Save opens the same shape into a blaze.
        static void Hearth(Marks m, double x, double y, double s, double phase, double a)
        {
            if (a < .01 || s < .04)
                return;
            var state = m.Target.Save();
            m.Target.TranslateTransform((float)x, (float)y);
            m.Target.ScaleTransform((float)s, (float)s);
            var coal = Marks.Plate(14, 19, 3);
            Tongue(coal, .5, 7, 9.3, 24, 2.4, phase * .45, .94 * a);
            Lick(coal, 1, 8, 7.1, 25, -1.7, phase, a);
            Lick(coal, -2, 8, 6.4, 19, -5, phase + 2.1, a);
            Lick(coal, 4, 8, 5.7, 17, 3.2, phase + 4.3, a);
            Lick(coal, .1, 8, 3.5, 12, -1, phase * 1.21, .87 * a);
            m.Light(0, 3, 18, Lava, a * .7);
            m.Project(coal);
            for (int i = 0; i < 9; i++)
            {
                double f = Marks.Rand(139 * i + 7);
                double side = i % 2 == 0 ? -1 : 1;
                double rise = .5 - .5 * Math.Cos(phase + f * 5);
                double dx = side * (3 + 4 * f + rise * 6), dy = 6 - (13 + 9 * f) * rise;
                double glint = Math.Sin(rise * Math.PI) * a;
                m.Line(dx, dy, dx - side * .4, dy + 1 + f, .54, Gold, glint);
                m.Light(dx, dy, 1.83, Lava, .8 * glint);
            }
            m.Bend(-2, 9, -13, 4, -7, -1, -11, -7, 1.06, Rust, a * .69);
            m.Bend(-2, 9, -12, 4, -6, -1, -11, -7, .61, Gold, a);
            m.Bend(2, 9, 7, 7, 11, 3, 10, -5, .89, Lava, a);
            m.Bend(-1, 8, 5, 3, -3, 3, 1, -5, 1, Ivory, a);
            Flake(m, 6, -10 - Math.Sin(phase) * 1.1, -1.11, 1.32, a);
            Flake(m, -8, -11 + Math.Cos(phase), -2.04, .87, a);
            m.Target.Restore(state);
        }

        internal static void Front(Marks m, double half, double reach, double u, double a)
        {
            int n = Math.Max(7, Math.Min(70, (int)(half / 15)));
            for (int sign = -1; sign <= 1; sign += 2)
            {
                double x = 0, y = 0;
                for (int i = 1; i <= n; i++)
                {
                    double v = i / (double)n;
                    double f = Marks.Rand(i * 41 + 93 * sign);
                    double p = sign * reach * v;
                    double q = v * (1.5 * Math.Sin(p * .026 - u * 6.7) + 3.4 * (f - .5) +
                                    Math.Sin(i * .72 - u * 7.2));
                    double show = a * (.29 + .56 * v + .15 * f);
                    double d = v * (2.2 + 4.3 * f);
                    m.Line(x, y, p, q, 3.54, Rust, .32 * show);
                    m.Line(x, y, p, q, .9, Copper, show);
                    m.Line(x, y - .37, p, q - .37, .58, Core, show * (.39 + .59 * f));
                    if (i % 4 == 1)
                    {
                        double flame = d * (1.62 + .47 * Math.Cos(u * 7 + i));
                        m.Light(p, q, flame * .81, Lava, .55 * show);
                        m.Bend(p, q, p - 4 * sign, q - flame * .51, p + 4 * sign, q - flame * .66,
                               p + sign * d, q - flame, .98, Lava, .9 * show);
                        m.Line(p, q, p - 1.7 * sign, q - flame * .37, .62, Gold, .89 * show);
                    }
                    if (i % 3 == 0 || f > .72)
                    {
                        double k = (p + x) * .5;
                        m.Facet(x, y, p, q, k, q - (1.34 + .68 * f), Amber, .58 * show);
                        m.Bend(x, y, k, q - .91 * d, p - 3 * sign, q + d * .13, p + 3 * sign, q - .44 * d,
                               .68, Amber, show * .71);
                        Flake(m, k, q - d * Ease(u + .35), -.64 + f * 1.04, .84 + .55 * f, show);
                    }
                    x = p;
                    y = q;
                }
            }
        }

        internal static void Select(Marks m, Rectangle b, double k, double a, double s, int sign, bool front)
        {
            double x = b.Left, r = b.Right, y = b.Bottom, h = b.Top;
            double end = sign < 0 ? x : r;
            m.Line(x, h, r, h, .81 * s, Brass, .78 * a);
            m.Line(x, y + .31 * s, r, y + .31 * s, 1.94 * s, Black, .72 * a);
            m.Line(x, y - .16 * s, r, y - .16 * s, .83 * s, Lava, a);
            m.Line(end + .28 * s * sign, h, end + .28 * s * sign, y, .85 * s, Brass, .86 * a);
            int n = Math.Min(19, (int)(b.Width / (11 * s)));
            for (int i = 0; i < n; i++)
            {
                double f = Marks.Rand(i * 19 + 43);
                double l = x + b.Width * (i + .19 + .27 * f) / n;
                double w = Math.Min(4.6 * s, b.Width * .33 / n);
                double heat = .38 + .62 * Ease(1 - Math.Abs(l - k) / (25 * s));
                m.Facet(l, y, l + w, y, l + w * .16, y + s * (.52 + f), Gold, a * heat);
                m.Line(l, h, l + w * .6, h, .48 * s, Gold, .72 * a);
            }
            double span = Math.Min(b.Width * .33, s * 7.4);
            m.Line(Math.Max(x, k - span), y, Math.Min(r, k + span), y, .84 * s, Core, a);
            m.Light(k, y, 6.4 * s, Lava, .67 * a);
            Flake(m, k, y, 0, 1.45 * s, a);
            if (!front)
                return;
            // Keep the travelling flare on the outside of the top edge.
            double crest = x + r - k;
            double step = Math.Min(span, s * 4.2);
            for (int i = -2; i <= 2; i++)
            {
                double t = 1 - Math.Abs(i) * .29;
                double px = Math.Min(r, Math.Max(x, crest + step * i));
                double lift = s * t * (3.6 + 1.8 * Math.Sin(.17 * (k - x) / s + 2 * i));
                m.Bend(px, h, px + 3 * s, h - lift * .4, px - 1.6 * s, h - lift * .8,
                       px + s * sign, h - lift, 1.4 * s, Copper, t * a * .83);
                m.Line(px, h, px + s, h - lift * .45, .84 * s, Gold, t * a);
            }
            // Put the hot ember just under the baseline, away from the
            // unselected character immediately beyond the final column.
            Flake(m, end + 1.12 * sign * s, y + 1.13 * s, sign < 0 ? 2.7 : .43, 1.78 * s, a);
            Flake(m, end - 3 * sign * s, y + 1.78 * s, 1.08 * sign, .86 * s, a * .95);
        }

        internal static void Wake(Marks m, double x, double y, double ox, double oy, double s, int kind,
                                  double u, double a)
        {
            double t = Math.Atan2(y - oy, x - ox) - u * .71;
            double r = s * (kind == 0 ? 1.07 : 1.94) * (1 - .37 * u);
            double heat = 1 - Ease((u - .24) / .62);
            Flake(m, x, y, t, r, a, heat);
            if (kind > 0)
            {
                double dx = Math.Cos(t), dy = Math.Sin(t);
                double tail = r * (4.2 + 1.4 * heat);
                double wind = r * Math.Sin(6 * u + 2 * t);
                m.Bend(x, y, x - r * dx - wind * dy, y - r * dy + wind * dx,
                       x - tail * dx * .84, y - tail * dy * .84, x - tail * dx, y - tail * dy - wind,
                       .98 * s, Lava, .75 * a * heat);
                m.Line(x, y, x - 2.71 * r * dx, y - 2.71 * r * dy, .53 * s, Ivory, .81 * a * heat);
                m.Line(x + 1.7 * r * dy, y - 1.7 * r * dx, x + 1.7 * r * dy - .74 * r * dx,
                       y - 1.7 * r * dx - .74 * r * dy, .78 * s, Gold, a * heat);
            }
        }

        internal static void Trail(Marks m, PointF p, PointF q, double s, double d, double age, double a,
                                   bool accent, bool up)
        {
            double heat = 1 - Ease(age * .92);
            double kx = q.X - p.X, ky = q.Y - p.Y;
            double len = Math.Max(.01, Math.Sqrt(kx * kx + ky * ky));
            double nx = -ky / len, ny = kx / len;
            double ridge = Math.Sin(.161 * d + .38);
            double bend = s * (.68 + ridge * .83 + age * .61);
            double width = (1.26 + .49 * ridge + .68 * heat) * s;
            double xx = p.X + .49 * kx + nx * bend, yy = p.Y + .49 * ky + ny * bend;
            double hot = a * heat;
            m.Line(p.X, p.Y, q.X, q.Y, width * 2.73, Lava, .17 * hot);
            m.Line(p.X, p.Y, q.X, q.Y, width * 1.78, Rust, a * .44);
            m.Line(p.X, p.Y, q.X, q.Y, width * .89, Copper, a * .91);
            m.Facet(p.X, p.Y, q.X, q.Y, xx + nx * s, yy + ny * s, Black, .68 * a);
            m.Line(p.X, p.Y, xx, yy, .73 * s, Gold, hot);
            m.Line(xx, yy, q.X, q.Y, .74 * s, ridge > 0 ? Core : Amber, hot);
            m.Facet(xx, yy, xx - s * nx, yy - s * ny, q.X, q.Y, Gold, hot * .72);
            if (accent)
            {
                double arc = s * (4.2 + age * 10) * (up ? 1.18 : 1);
                double lean = 4.2 * Math.Sin(d * .054);
                var state = m.Target.Save();
                m.Target.TranslateTransform((float)xx, (float)yy);
                m.Target.ScaleTransform((float)s, (float)s);
                var wick = Marks.Plate(10, 16);
                Lick(wick, 0, 0, 2.84, 8.3 + 4.7 * ridge, lean, age * 6 + d * .03, .92 * hot);
                Lick(wick, 1, 0, 1.78, 6.4, -lean, age * 7, .74 * hot);
                m.Project(wick);
                m.Target.Restore(state);
                double ax = xx + arc * Math.Sin(d * .069), ay = yy - arc;
                m.Bend(xx, yy, xx + s, yy - 2 * s, ax - s, ay + 1.9 * s, ax, ay, .55 * s, Lava, a * .65);
                Flake(m, ax, ay, ridge - .89, s * (1.31 + .31 * ridge), a, heat);
                m.Light(xx, yy, 7.9 * s, Lava, .73 * hot);
            }
        }

        internal static void Follow(Marks m, double x, double y, double xx, double yy, double nx, double ny,
                                    double s, double a, int k, bool page)
        {
            double f = Marks.Rand(k * 17 + 59);
            m.Line(x, y, xx, yy, 2.7 * s, Rust, .58 * a);
            m.Line(x, y, xx, yy, .93 * s, k < 4 ? Core : Lava, a);
            if (k % (page ? 4 : 3) == 0)
            {
                double bend = (k % 3 == 1 ? -1 : 1) * s * (1.31 + f);
                double px = xx - ny * bend, py = yy + nx * bend;
                m.Facet(x, y, px, py, xx, yy, Gold, .72 * a);
                Flake(m, px, py, Math.Atan2(ny, nx) - .32, s * (.65 + .43 * f), a);
            }
        }

        internal static void Probe(Marks m, double x, double y, double t, double v, double s, double a)
        {
            double turn = t + .49 * Math.Sin(4.2 * v);
            double dx = Math.Cos(t) * s, dy = Math.Sin(t) * s;
            m.Bend(x + dx, y + dy, x - 3 * dx + 4 * dy, y - 3 * dy - 4 * dx,
                   x - 5 * dx - 2 * dy, y - 5 * dy + 2 * dx, x - 9 * dx, y - 9 * dy,
                   1.15 * s, Lava, .9 * a);
            Flake(m, x, y, turn, 2.46 * s, a);
            Flake(m, x - Math.Sin(t) * 2.14 * s, y + Math.Cos(t) * 2.14 * s, t - .39, s, a);
        }

        // Damascened guard. The edges of each plate sweep into the one above.
        internal static void Inlay(Marks m, double reach, double time, double a, bool quiet)
        {
            double sweep = quiet ? .37 : .46 + .38 * Math.Cos(.84 * time);
            double span = Math.Min(1, (reach - 7) / 36);
            m.Light(0, 1, 15, Lava, .65 * a);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                double tip = sign * reach;
                if (reach > 34)
                {
                    double s = sign * Math.Min(1, reach / 71);
                    m.Bend(4 * sign, 2, 25 * s, -13, tip * .68, 7, tip, -.7, 1.3, Black, .59 * a);
                    m.Bend(4 * sign, 1, 25 * s, -14, tip * .68, 6, tip, -1.7, .84, Gold, .92 * a);
                    m.Bend(10 * s, 2, .53 * tip, 7, .7 * tip, -9, .94 * tip, -1, .88, Brass, .84 * a);
                    m.Bend(17 * s, 3, .5 * tip, 6, .68 * tip, -8, .9 * tip, -.5, .47, Lava, .9 * a);
                    m.Bend(.44 * tip, -6, .66 * tip, -6, .55 * tip, 8, .84 * tip, 4, .61, Rust, .83 * a);
                    m.Light(.64 * tip, -1, 7, Lava, .42 * a);
                    Flake(m, .648 * tip, -1, -.58 * sign, 2.75, .91 * a);
                    Flake(m, .959 * tip, -1.2, -.14 * sign, 1.62, a);
                    m.Bend(.41 * tip, -3.1, .5 * tip, -3.72, .61 * tip, -.46, .65 * tip, -1, .57, Core, a);
                    m.Bend(.63 * tip, -1, .72 * tip, -1, .73 * tip, -5, .81 * tip, -4.8, .6, Gold, .84 * a);
                    for (int i = 0; i < (int)(reach / 11); i++)
                    {
                        int seed = i * 77 + sign * 13;
                        double x = tip * (.22 + .75 * Marks.Rand(seed));
                        double y = (Marks.Rand(seed + 27) - .56) * 21;
                        double glint = Ease(1 - Math.Abs(sweep - x / tip) * 3);
                        Flake(m, x, y, -.61 * sign, .58 + 1.17 * Marks.Rand(seed + 81), a * (.48 + .5 * glint));
                    }
                }
                for (int k = 2; span > .36 && k >= 0; k--)
                {
                    double root = sign * (5 + 2.48 * k * span);
                    double end = sign * (6 + (34 - k * 8.6) * span);
                    double y = 3.7 - k * 4.1, h = (2 - k * 6.23) * span;
                    double knee = root + .51 * (end - root), crease = h * .37 + y * .59 - 3 * span;
                    double shine = a * (.56 + .4 * Ease(1 - 3 * Math.Abs(sweep - k * .31)));
                    m.Facet(root, y, end, h, knee, crease, Black, a);
                    m.Facet(root, y, end, h, knee, crease + 2.3, Brass, .59 * a);
                    m.Bend(root, y, knee, crease - 2, knee, crease, end, h, .87, Rust, a);
                    m.Bend(root, y - .66, knee, crease - 2.66, knee, crease - .66, end, h - .66, .64, Gold, shine);
                    m.Bend(root, y + .61, knee, crease + 3, knee, crease + 3, end, h, .71, Lava, a);
                    m.Line(knee, crease, end, h, .5, Core, .8 * shine);
                    m.Facet(root, y, knee, crease, root, y - 1.45, Amber, .67 * shine);
                }
                m.Bend(4 * sign, 4, 11 * sign, 7, 6 * sign, -4, 12 * sign, -8, .91, Gold, .91 * a);
                m.Bend(5 * sign, 5, 9 * sign, 11, 11 * sign, 0, 15 * sign, .86, .7, Copper, .91 * a);
                Flake(m, sign * 8, 1, -1.25 * sign, 1.4, a);
            }
            Hearth(m, 0, 2, .78, 1 + 4 * sweep, a);
        }

        internal static void Screen(Marks m)
        {
            Hearth(m, 20, 20, .65, 4.5, 1);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                for (int i = 0; i < 8; i++)
                {
                    double x = 105 + sign * (6 + 9.49 * i), xx = x + sign * 8;
                    double a = (1 - .09 * i) * .79;
                    m.Facet(x, 4.18, x + sign * 2.11, 5.85, xx, 4.18, Brass, .75 * a);
                    m.Line(x, 4, xx, 4, .61, Gold, a);
                    m.Line(x, 70, xx, 70, .62, Brass, .61 * a);
                }
            }
            Flake(m, 116, 46, -.51, 2.04, .97);
        }
    }
}
