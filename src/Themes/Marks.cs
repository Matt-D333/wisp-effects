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
        internal readonly ThemeDesign Design;
        internal Graphics Target { get { return g; } }
        internal Pen Pen { get { return pen; } }
        internal SolidBrush Brush { get { return ink; } }

        internal Marks(Graphics target, ThemeDesign design = null)
        {
            g = target;
            Design = design ?? Themes.Current.Design;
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

        internal Color Dye(int rgb, double opacity)
        {
            return Color.FromArgb(((int)(EdgeCanvas.Unit(opacity) * 255) << 24) | Design.Hue(rgb));
        }

        internal void Light(double x, double y, double radius, int rgb, double opacity)
        {
            if (opacity < .007 || radius < .4)
                return;
            EffectBrush.Glow(g, (float)x, (float)y, (float)radius, Dye(rgb, 1), opacity);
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

        internal void Letter(PointF at, float w, float h, int seed, bool writing, double u, double amount,
                             bool quiet)
        {
            Design.DrawLetters(this, at, w, h, seed, writing, u, amount, quiet);
        }

        // Tap slots are independent of key identity.
        internal void PracticeMark(int i, float width, bool light)
        {
            Design.DrawPracticeMark(this, i, (i + .5) * width, width, width / 20d, Rand(i * 41 + 19), light);
        }

        public void Dispose()
        {
            pen.Dispose();
            ink.Dispose();
            g.Restore(saved);
        }
    }
}
