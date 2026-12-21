// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace WispDesktop
{
    // Celestial inlay. Pixels outside the hairline and empty intervals remain transparent.
    internal static class Inlay
    {
        static readonly Color ink = Color.FromArgb(33, 14, 63), brass = Color.FromArgb(230, 168, 89),
                              ivory = Color.FromArgb(255, 237, 178), iris = Color.FromArgb(175, 129, 255),
                              mint = Color.FromArgb(115, 237, 249);

        static Color A(Color c, int alpha)
        {
            return Color.FromArgb(alpha, c);
        }

        // The inlay is a cached engraving. All geometry is in logical pixels,
        // and the ornament is clipped to an empty slot reported by the taskbar.
        static void Wash(Graphics g, float x, float y, float w, float h, Color colour, int alpha)
        {
            using (var shape = new GraphicsPath())
            {
                shape.AddEllipse(x - w, y - h, w * 2, h * 2);
                using (var brush = new PathGradientBrush(shape))
                {
                    brush.CenterColor = A(colour, alpha);
                    brush.SurroundColors = new[] { A(colour, 0) };
                    g.FillPath(brush, shape);
                }
            }
        }

        static void Pin(Graphics g, float x, float y, float size, Color hue, bool rays)
        {
            Wash(g, x, y, size * 3.2f, size * 2.65f, hue, rays ? 105 : 69);
            if (rays)
            {
                using (var star = new GraphicsPath())
                {
                    star.AddBezier(x, y - size * 1.28f, x + .10f * size, y - .4f * size, x + .19f * size,
                                   y - .12f * size, x + size, y);
                    star.AddBezier(x + size, y, x + .23f * size, y + .11f * size, x + .11f * size,
                                   y + .33f * size, x, y + size * 1.28f);
                    star.AddBezier(x, y + size * 1.28f, x - .11f * size, y + .33f * size, x - .23f * size,
                                   y + .11f * size, x - size, y);
                    star.AddBezier(x - size, y, x - .19f * size, y - .12f * size, x - .10f * size,
                                   y - .4f * size, x, y - size * 1.28f);
                    using (var outline = new Pen(A(ink, 104), 1.1f)) g.DrawPath(outline, star);
                    using (var light = new SolidBrush(A(hue, 235))) g.FillPath(light, star);
                }
            }
            float r = rays ? Math.Max(.73f, size * .23f) : size;
            using (var gem = new SolidBrush(rays ? Color.White : A(hue, 220)))
                g.FillEllipse(gem, x - r, y - r, 2 * r, 2 * r);
        }

        static void Wing(Graphics g, float radius, bool compact)
        {
            float root = compact ? 6 : 9, x = radius - root - 2;
            if (x < 6)
                return;
            var save = g.Save();
            g.TranslateTransform(root, 0);
            float a = Math.Min(1, x / 86), h = 9.2f * a;
            using (var veil = new GraphicsPath()) using (var thread = new GraphicsPath())
            {
                veil.AddBezier(0, -1, .23f * x, -h * 1.51f, .41f * x, h * 1.26f, .60f * x, h * .07f);
                veil.AddBezier(.60f * x, h * .07f, .76f * x, -h * .85f, .85f * x, -h * .1f, x, 0);
                thread.AddBezier(0, 3.6f * a, .27f * x, -h * 1.19f, .36f * x, .99f * h, .64f * x, 0);
                thread.AddBezier(.64f * x, 0, .77f * x, -h * .42f, .78f * x, h * .26f, .96f * x, 0);
                using (var glow = new Pen(A(iris, 35), 3.5f)) g.DrawPath(glow, veil);
                using (var shade = new Pen(A(ink, 114), 1.75f))
                {
                    g.DrawPath(shade, veil);
                    g.DrawPath(shade, thread);
                }
                using (var b = new LinearGradientBrush(new PointF(0, 0), new PointF(x, 0), iris, ivory))
                {
                    b.InterpolationColors =
                        new ColorBlend { Positions = new[] { 0f, .12f, .30f, .48f, .70f, 1f },
                                         Colors = new[] { A(mint, 80), A(mint, 203), A(iris, 194),
                                                          A(ivory, 232), A(iris, 195), A(iris, 8) } };
                    using (var line = new Pen(b, .88f)) g.DrawPath(line, veil);
                }
                using (var gold = new Pen(A(ivory, 151), .62f)) g.DrawPath(gold, thread);
            }
            if (x > 33)
            {
                // Narrow split tips, like the last fibres of a feather.
                using (var pen = new Pen(A(iris, 140), .68f))
                {
                    g.DrawBezier(pen, 2, h * .61f, x * .26f, -h * .22f, x * .35f, h * 1.5f, x * .61f,
                                 h * .20f);
                    g.DrawBezier(pen, x * .18f, -h * .58f, x * .32f, -h * 1.25f, x * .40f, h * .25f, x * .50f,
                                 -h * .3f);
                    pen.Color = A(mint, 95);
                    g.DrawBezier(pen, x * .36f, h * .86f, x * .55f, h * 1.07f, x * .62f, -h * .94f, x * .82f,
                                 -h * .56f);
                }
                int n = 1 + (int)(x / 3.4f);
                for (int i = 0; i < n; i++)
                {
                    double u = (i + .51) / n;
                    float y =
                        (float)((Math.Sin(i * 11.1247) * .88 + .38 * Math.Sin(i * 4.67)) * h * (1 - .4 * u));
                    float r = i % 7 == 0 ? .68f : i % 3 == 1 ? .51f : .32f;
                    using (var light = new SolidBrush(A(i % 3 == 1   ? ivory
                                                        : i % 3 == 2 ? mint
                                                                     : iris,
                                                        148 + i * 37 % 94)))
                        g.FillEllipse(light, (float)(x * u) - r, y - r, r * 2, r * 2);
                }
                Pin(g, x * .57f, h * .16f, 1.2f + 1.55f * a, ivory, true);
                if (x > 64)
                {
                    Pin(g, x * .18f, -h * .55f, 2.1f, mint, true);
                    Pin(g, x * .36f, h * .79f, .84f, ivory, false);
                    Pin(g, x * .79f, -h * .28f, 1.6f, iris, true);
                }
            }
            Pin(g, x - .8f, 0, .8f, mint, false);
            g.Restore(save);
        }

        static void Badge(Graphics g, float width, bool moon)
        {
            float radius = width * .5f;
            bool compact = width < 85;
            Wash(g, 0, 0, radius, 15, ink, 96);
            Wash(g, 0, 0, Math.Min(48, radius), 18, Color.FromArgb(100, 55, 216), 107);
            for (int i = 0; i < 2; i++)
            {
                var saved = g.Save();
                if (i == 1)
                    g.ScaleTransform(-1, 1);
                Wing(g, radius, compact);
                g.Restore(saved);
            }
            if (!moon || compact)
            {
                Pin(g, 0, 0, compact ? 4 : 6, ivory, true);
                Pin(g, 0, compact ? -8 : -12, 1, mint, false);
                Pin(g, 0, compact ? 8 : 12, .84f, iris, false);
                if (!compact)
                    using (var p = new Pen(A(mint, 132), .6f))
                    {
                        g.DrawArc(p, -9, -10, 18, 20, 204, 51);
                        g.DrawArc(p, -9, -10, 18, 20, 24, 51);
                    }
            }
            else
            {
                var tilt = g.Save();
                g.RotateTransform(-27);
                Wash(g, -3, 1, 12, 12, brass, 112);
                using (var crescent = new GraphicsPath())
                {
                    crescent.AddBezier(0, -10, -13, -7, -12, 11, 2, 9.4f);
                    crescent.AddBezier(2, 9.4f, -6.7f, 7.5f, -9, -5, 0, -10);
                    using (var shade = new Pen(A(ink, 150), 1.3f)) g.DrawPath(shade, crescent);
                    using (var b = new LinearGradientBrush(new PointF(0, -10), new PointF(0, 10), ivory,
                                                           brass)) g.FillPath(b, crescent);
                }
                g.Restore(tilt);
                Pin(g, 2, -1.5f, 4.45f, ivory, true);
                Pin(g, 6.5f, -8.5f, .90f, mint, false);
                Pin(g, -2, -13, .67f, iris, false);
                Pin(g, 2.5f, 12.2f, .8f, ivory, false);
            }
        }

        internal static void Draw(Graphics g, Rectangle r, float scale, Rectangle[] gaps, bool subtle,
                                  double phase = 0)
        {
            var save = g.Save();
            g.TranslateTransform(r.X, r.Y);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBilinear;
            float w = r.Width / scale;
            g.ScaleTransform(scale, scale);
            if (Themes.Original)
            {
                using (var mist = new LinearGradientBrush(new PointF(0, 0), new PointF(0, 4),
                                                          A(iris, subtle ? 32 : 77), A(ink, 0)))
                    g.FillRectangle(mist, 0, 0, w, 4);
                using (var rail = new LinearGradientBrush(new PointF(0, 0), new PointF(w, 0), iris, ivory))
                {
                    rail.InterpolationColors =
                        new ColorBlend { Positions = new[] { 0f, .20f, .37f, .5f, .63f, .80f, 1f },
                                         Colors =
                                             new[] { A(brass, 153), A(iris, 192), A(mint, 148), A(iris, 191),
                                                     A(mint, 148), A(iris, 192), A(brass, 153) } };
                    g.FillRectangle(rail, 0, 0, w, subtle ? .58f : .89f);
                }
            }
            foreach (Rectangle gap in gaps)
            {
                float len = Math.Min(subtle ? 113f : 304f, gap.Width / scale - 12);
                if (len < 26)
                    continue;
                var saved = g.Save();
                g.SetClip(new RectangleF(gap.Left / scale, 0, gap.Width / scale, r.Height / scale),
                          CombineMode.Intersect);
                g.TranslateTransform((gap.Left + gap.Width * .5f) / scale, r.Height * .51f / scale);
                float fit = Math.Min(subtle ? .76f : 1f, r.Height / scale / 36f);
                if (fit < 1)
                    g.ScaleTransform(fit, fit);
                if (Themes.Original)
                    Badge(g, len, gap.Left + gap.Width * .5f < r.Width * .5f);
                else
                    using (var m = new Marks(g)) m.Badge(len, phase, subtle);
                g.Restore(saved);
            }
            g.Restore(save);
        }
    }

}
