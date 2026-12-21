// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace WispDesktop
{
    internal sealed partial class Marks
    {
        internal const double Tau = 2 * Math.PI;

        [ThreadStatic] static EdgeCanvas plate;

        internal static EdgeCanvas Plate(int x, int y, int resolution = 2)
        {
            int w = 2 * x * resolution, h = 2 * y * resolution;
            EdgeCanvas c = plate ?? (plate = new EdgeCanvas { Along = 1 });
            if (c.Pixels == null || c.Pixels.Length < w * h)
                c.Pixels = new int[Math.Max(252 * 252, w * h)];
            else
                Array.Clear(c.Pixels, 0, w * h);
            c.Width = c.Inward = w;
            c.Height = h;
            c.Scale = resolution;
            return c;
        }

        internal void Project(EdgeCanvas c, float magnification = 1)
        {
            int w = c.Width, h = c.Height;
            float x = (float)(w * .5 / c.Scale), y = (float)(h * .5 / c.Scale);
            // Keep the centre fixed. Whole-pixel bounds avoid a slow fractional stretch in GDI+.
            if (magnification > 2)
            {
                x = (float)Math.Round(x * magnification) / magnification;
                y = (float)Math.Round(y * magnification) / magnification;
            }
            var pin = GCHandle.Alloc(c.Pixels, GCHandleType.Pinned);
            try
            {
                using (var image = new Bitmap(w, h, 4 * w, PixelFormat.Format32bppPArgb, pin.AddrOfPinnedObject()))
                    g.DrawImage(image, -x, -y, 2 * x, 2 * y);
            }
            finally
            {
                pin.Free();
            }
        }

        internal static Rectangle Bounds(Rite kind, Point center, float scale, int direction)
        {
            int w = kind == Rite.Lightning ? 34 : kind == Rite.Gate ? 86 : kind == Rite.Ember ? 32 : 72;
            int h = kind == Rite.Lightning ? 101 : kind == Rite.Gate ? 55 : kind == Rite.Ember ? 32 : 72;
            bool turn = (Lumen.Angle(kind, direction) & 1) != 0;
            int x = (int)Math.Ceiling((turn ? h : w) * scale) + 2,
                y = (int)Math.Ceiling((turn ? w : h) * scale) + 2;
            return new Rectangle(center.X - x, center.Y - y, 2 * x + 1, 2 * y + 1);
        }

        // Same orientation for the static gallery, live cursor and the two
        // halves of a display crossing. No input or clipboard dependency.
        internal static void Gesture(Graphics target, Rite kind, double u, float x, float y, float scale,
                                     double amount, int direction = 0, bool reflect = false,
                                     float stretch = 1)
        {
            if (u < 0 || u >= 1 || amount <= .001 || scale <= 0)
                return;
            using (var art = new Marks(target))
            {
                target.TranslateTransform(x, y);
                target.RotateTransform(90 * Lumen.Angle(kind, direction));
                target.ScaleTransform(scale * (reflect ? -1 : 1) * stretch, scale);
                double fade = amount * Smooth((u + .02) / .11) * (1 - Smooth((u - .58) / .42));
                switch (art.Style)
                {
                case ThemeId.Kaleidoscope:
                    Kaleidoscope.Gesture(art, target, kind, u, fade, scale);
                    break;
                case ThemeId.Warlord:
                    Warlord.Gesture(art, kind, u, fade);
                    break;
                case ThemeId.Glitch:
                    Glitch.Gesture(art, kind, u, fade);
                    break;
                case ThemeId.Blossom:
                    Blossom.Gesture(art, kind, u, fade);
                    break;
                }
            }
        }

        internal void Bend(double x, double y, double a, double b, double c, double d, double xx, double yy,
                           double w, int color, double alpha)
        {
            if (alpha <= .005 || w <= .005)
                return;
            pen.Color = Dye(color, alpha);
            pen.Width = (float)w;
            g.DrawBezier(pen, (float)x, (float)y, (float)a, (float)b, (float)c, (float)d, (float)xx,
                         (float)yy);
        }

        // Keep the pitch fractional so the same glyph is legible in both a
        // three-pixel desktop glint and the enlarged Spellbook drawing.
        internal void Symbol(double x, double y, double size, int salt, int rgb, double a)
        {
            if (a < .008 || size <= 0)
                return;
            int code = Glitch.Rune(salt);
            double width = Math.Max(.52, size * .78);
            for (int row = 0; row < 5; row++)
            {
                int mask = (code >> (row * 3)) & 7;
                for (int col = 0; col < 3; col++)
                {
                    if ((mask & (1 << col)) == 0)
                        continue;
                    int last = col;
                    while (last < 2 && (mask & (1 << (last + 1))) != 0)
                        last++;
                    double xx = x + (col - 1) * size, yy = y + (row - 2) * size,
                           end = x + (last - .86) * size;
                    Line(xx + width * .29, yy + width * .53, end + width * .29, yy + width * .53,
                         width * 1.45, 0x003932, .74 * a);
                    Line(xx, yy, end, yy, width, rgb, a);
                    col = last;
                }
            }
        }

        // The foreshortened fan goes from a tight side-facing bud to a
        // shallow cup. The near petals overlap the back ones in draw order.
        internal void Bloom(double x, double y, double radius, double open, double turn, double a,
                            int salt = 11)
        {
            if (a < .01 || radius < .24)
                return;
            double tilt = Rand(salt + 51);
            double face = .48 + .45 * tilt;
            double view = turn + tilt * .28;
            double ax = Math.Cos(view), ay = Math.Sin(view);
            double shine = Smooth(open / .7);
            double r = radius * (.84 + .16 * shine);
            Light(x + ax * .23 * r, y + ay * .23 * r, r * 1.53, 0xF2648D, .29 * a);
            for (int j = 0; j < 5; j++)
            {
                int k = j == 0 ? 0 : j == 1 ? 4 : j == 2 ? 1 : j == 3 ? 3 : 2;
                int id = salt + k * 27;
                double d = Rand(id + 3), v = Rand(id + 4);
                double radial = (k - 2) * Tau * .2 + .26 * (d - .5);
                double t = radial * open;
                double across = Math.Cos(t) * (.82 + .18 * open), along = Math.Sin(t) * face;
                double angle = view + Math.Atan2(along, across);
                double length =
                    r * (.79 + .28 * d) * (.34 + .66 * Math.Sqrt(across * across + along * along));
                double width = r * (.32 + .136 * v) * (.64 + .36 * open);
                double curl = (v - .36) * .95;
                double dx = ax * radius * .14 * (1 - open), dy = ay * radius * .14 * (1 - open);
                Petal(x + dx, y + dy, length, width, angle, a, false, curl, .18 + .81 * d,
                      j == 1       ? 1
                      : tilt > .43 ? 2
                                   : 0);
                if (radius > 7.8 && j >= 2 && open > .42)
                    Petal(x, y, .63 * length, width * .56, angle - .49, .85 * a * Smooth((open - .42) / .46),
                          false, -curl, v, tilt > .38 ? 0 : 1);
            }
            double cx = x + ax * r * (1 - open) * .21, cy = y + ay * r * (1 - open) * .21;
            if (open < .16)
                return;
            double bright = a * Smooth((open - .16) / .41);
            Point(cx, cy, .217 * r, 0xAE284E, .86 * bright);
            Point(cx - .044 * r, cy - .04 * r, .124 * r, 0xF98745, bright);
            for (int i = 0; i < (r > 6 ? 8 : 4); i++)
            {
                double d = Rand(salt + i * 38);
                double theta = turn + 2.4 * i + .04 * d;
                double dx = Math.Cos(theta) * r * (.17 + .21 * d) * open;
                double dy = Math.Sin(theta) * r * (.16 + .19 * d) * open;
                Bend(cx, cy, cx + dx * .32 - .1 * r, cy + dy * .38, cx + dx * .81, cy + dy * .66, cx + dx,
                     cy + dy, .26 + .016 * r, 0xFFF7E6, .91 * bright);
                double size = .23 + .032 * r + .17 * d;
                Point(cx + dx, cy + dy + .16, size * 1.21, 0xA34934, .88 * bright);
                Point(cx + dx, cy + dy, size, i % 3 == 0 ? 0xFFF3C2 : 0xFFCA52, bright);
            }
        }
    }
}
