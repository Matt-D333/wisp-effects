// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace WispDesktop
{
    // Small marks share a pen and brush for the whole gesture. The only
    // input here is geometry, a seed and age. Never query the desktop.
    internal sealed partial class Marks : IDisposable
    {
        readonly Graphics g;
        readonly Pen pen = new Pen(Color.White, 1);
        readonly SolidBrush ink = new SolidBrush(Color.White);
        readonly GraphicsState saved;
        internal readonly ThemeId Style;

        internal Marks(Graphics target)
        {
            g = target;
            Style = Themes.Current.Id;
            saved = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            pen.StartCap = pen.EndCap = LineCap.Round;
            pen.LineJoin = LineJoin.Round;
        }

        internal static double Smooth(double u)
        {
            return EdgeCanvas.Smooth(u);
        }

        internal static double Rand(int salt)
        {
            return EdgeCanvas.Seed(salt);
        }

        internal static Color Dye(int rgb, double opacity)
        {
            return Color.FromArgb(((int)(EdgeCanvas.Unit(opacity) * 255) << 24) | rgb);
        }

        internal void Light(double x, double y, double radius, int rgb, double opacity)
        {
            if (opacity < .007 || radius < .4)
                return;
            Magic.Glow(g, (float)x, (float)y, (float)radius, Dye(rgb, 1), opacity);
        }

        internal void Point(double x, double y, double r, int rgb, double a)
        {
            if (a < .005 || r < .01)
                return;
            ink.Color = Dye(rgb, a);
            g.FillEllipse(ink, (float)(x - r), (float)(y - r), (float)(r * 2), (float)(r * 2));
        }

        internal void Line(double x, double y, double xx, double yy, double w, int rgb, double a)
        {
            if (a < .005 || w < .01)
                return;
            pen.Width = (float)w;
            pen.Color = Dye(rgb, a);
            g.DrawLine(pen, (float)x, (float)y, (float)xx, (float)yy);
        }

        [ThreadStatic]
        static PointF[] triangle;

        internal void Facet(double x, double y, double p, double q, double h, double k, int rgb, double a)
        {
            if (a < .008)
                return;
            Facet(new PointF((float)x, (float)y), new PointF((float)p, (float)q),
                  new PointF((float)h, (float)k), rgb, a);
        }

        internal void Facet(PointF a, PointF b, PointF c, int rgb, double opacity)
        {
            if (opacity < .005)
                return;
            var points = triangle ?? (triangle = new PointF[3]);
            points[0] = a;
            points[1] = b;
            points[2] = c;
            ink.Color = Dye(rgb, opacity);
            g.FillPolygon(ink, points);
        }

        internal void Block(double x, double y, double w, double h, int rgb, double a)
        {
            if (a < .005 || w < .01 || h < .01)
                return;
            ink.Color = Dye(rgb, a);
            g.FillRectangle(ink, (int)Math.Round(x), (int)Math.Round(y), Math.Max(1, (int)Math.Round(w)),
                            Math.Max(1, (int)Math.Round(h)));
        }

        // Unfurled, folded or almost edge-on. The two lobes are deliberately
        // unequal. The crease follows their shared midrib as the surface turns.
        internal void Petal(double x, double y, double length, double width, double angle, double a,
                            bool leaf = false, double curl = .15, double gleam = .45, int tone = 0)
        {
            if (a < .008 || length < .24 || width < .08)
                return;
            float l = (float)length, w = (float)width;
            var state = g.Save();
            g.TranslateTransform((float)x, (float)y);
            g.RotateTransform((float)(angle * 180 / Math.PI));
            float bend = (float)(w * curl), lip = bend * .72f;
            float high = w * (float)(1.15 + .21 * gleam), low = w * (float)(.91 + .18 * curl);
            using (var shape = new GraphicsPath())
            {
                if (leaf)
                {
                    shape.AddBezier(0, 0, .19f * l, bend - high, .57f * l, bend - 1.11f * high, l, lip);
                    shape.AddBezier(l, lip, .66f * l, bend + .72f * low, .32f * l, bend + low, 0, 0);
                }
                else
                {
                    // Two rolled shoulders with a shallow, rounded cleft.
                    shape.AddBezier(0, 0, .25f * l, -w * .31f, .59f * l, bend - 1.19f * high, .89f * l,
                                    lip - .78f * high);
                    shape.AddBezier(.89f * l, lip - .78f * high, 1.12f * l, lip - .51f * high, .98f * l,
                                    lip - .20f * w, .874f * l, lip - .07f * w);
                    shape.AddBezier(.874f * l, lip - .07f * w, .97f * l, lip + .025f * w, 1.09f * l,
                                    lip + .39f * w, .92f * l, lip + .76f * low);
                    shape.AddBezier(.92f * l, lip + .76f * low, .68f * l, bend + 1.52f * low, .24f * l,
                                    bend + .12f * low, 0, 0);
                }
                shape.CloseFigure();
                int baseColor = leaf ? 0x284B44 : tone == 1 ? 0xB83A46 : tone == 2 ? 0x9C305B : 0x8E2145;
                int midColor = leaf ? 0x76A16C : tone == 1 ? 0xFF8778 : tone == 2 ? 0xFA9DC4 : 0xF56890;
                int rimColor = leaf ? 0xDFF1AC : tone == 1 ? 0xFFEBCF : tone == 2 ? 0xFFEEF5 : 0xFFCDDB;
                if (length > 5.4)
                {
                    float offset = Math.Min(.7f, w * .29f);
                    g.TranslateTransform(.08f, offset);
                    ink.Color = Dye(leaf ? 0x1A3931 : 0x721637, .41 * a);
                    g.FillPath(ink, shape);
                    g.TranslateTransform(-.08f, -offset);
                }
                using (var wash = new LinearGradientBrush(new PointF(-.05f, -.1f * w),
                                                          new PointF(l * 1.12f, w * .13f + lip),
                                                          Dye(baseColor, a), Dye(rimColor, a)))
                {
                    if (l > 4)
                        wash.InterpolationColors =
                            new ColorBlend(3) { Positions = new float[] { 0, (float)(.395 - .12 * gleam), 1 },
                                                Colors = new[] { Dye(baseColor, a), Dye(midColor, .98 * a),
                                                                 Dye(rimColor, a) } };
                    g.FillPath(wash, shape);
                }
                if (l > 2.7 && w > .62)
                {
                    int edge = leaf ? 0xD5F0B1 : 0xFFF8E7;
                    double trace = Math.Max(.30, .084 * w);
                    Bend(0, 0, .27 * l, .12 * bend, .51 * l, bend, .84 * l, lip - .052 * w, trace, edge,
                         .62 * a);
                    if (l > 5.4)
                    {
                        Bend(.11 * l, 0, .37 * l, bend - .28 * w, .78 * l, lip - .91 * w, .91 * l,
                             lip - .43 * w, .27 * w, edge, (.13 + .22 * gleam) * a);
                        Bend(.08 * l, 0, .4 * l, bend + .32 * w, .65 * l, lip + .52 * w, .86 * l,
                             lip + .48 * w, trace, baseColor, .41 * a);
                        if (!leaf)
                        {
                            Bend(.39 * l, bend - .46 * w, .66 * l, lip - high, .86 * l, lip - high, .98 * l,
                                 lip - .45 * w, trace, edge, (.39 + .46 * gleam) * a);
                            Bend(.12 * l, 0, .46 * l, bend + .19 * w, .58 * l, lip + .69 * w, .80 * l,
                                 lip + .71 * w, trace, edge, .55 * a);
                        }
                    }
                }
            }
            g.Restore(state);
        }

        internal void Letter(PointF at, float w, float h, int salt, bool writing, double u, double intensity,
                             bool quiet)
        {
            double a = intensity * Smooth((u + .075) / .18) * (1 - Smooth((u - .17) / .83));
            if (Style == ThemeId.Kaleidoscope)
            {
                Kaleidoscope.Ink(this, at, w, h, salt, writing, u, a, quiet);
                return;
            }
            double x = at.X, y = at.Y, reach = quiet ? .55 : 1;
            if (Style == ThemeId.Warlord)
            {
                Warlord.Letter(this, x, y, w, h, salt, writing, u, a, reach);
            }
            else if (Style == ThemeId.Glitch)
            {
                Glitch.Letter(this, x, y, w, h, salt, writing, u, a, reach);
            }
            else
            {
                Blossom.Letter(this, x, y, w, h, salt, writing, u, a, reach);
            }
        }

        // The row represents taps. Its marks depend on the slot, never on the key.
        internal void PracticeMark(int i, float width, bool light)
        {
            double x = (i + .5) * width, y = width, s = width / 20d;
            double t = Rand(i * 41 + 19);
            if (Style == ThemeId.Glitch)
            {
                int phosphor = light ? 0x006549 : i % 4 == 0 ? 0x6AF9FF : 0x69FFB0;
                if (!light)
                    Light(x, y, 11 * s, phosphor, .3);
                Symbol(x, y, 2.84 * s, 371 + i * 11, phosphor, .94);
                return;
            }
            if (Style == ThemeId.Blossom)
            {
                double stem = y + 2 * s * Math.Sin(.97 * i);
                if (i % 5 == 2)
                    Bloom(x, stem, 8 * s, .94, .4 + t, 1, 7 + i);
                else
                {
                    double turn = i % 2 == 0 ? -1.16 : .85;
                    Petal(x - 2 * s, stem - 4 * s * Math.Sin(turn), 12 * s, 3.9 * s, turn, 1);
                    Petal(x - 1 * s, stem, 6 * s, 1.9 * s, turn + .83, .97, true);
                }
                return;
            }
            if (Style == ThemeId.Warlord)
            {
                var state = g.Save();
                g.TranslateTransform((float)x, (float)y);
                g.ScaleTransform((float)s, (float)s);
                Warlord.Ember(this, t);
                g.Restore(state);
                return;
            }
            if (Style == ThemeId.Kaleidoscope)
            {
                Kaleidoscope.Jewel(this, x, y, s, i);
                return;
            }
            float radius = (float)((i % 4 == 0 ? 6.1 : 3.6 + t) * s);
            if (!light)
            {
                Magic.Twinkle(g, (float)x, (float)y, radius, 1, i % 4 != 2, true, (int)(28 * t - 15));
                return;
            }
            int hue = i % 4 == 2 ? 0x63449C : 0xA05713;
            Light(x, y, 1.92 * radius, hue, .46);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                double edge = sign * radius;
                Facet(x, y - .51 * edge, x, y + .51 * edge, x + 1.27 * edge, y, hue, 1);
                Facet(x - .4 * edge, y, x + .4 * edge, y, x, y + 1.63 * edge, hue, 1);
            }
            Point(x, y, .24 * radius, 0xFFF4CF, 1);
        }

        public void Dispose()
        {
            pen.Dispose();
            ink.Dispose();
            g.Restore(saved);
        }
    }
}
