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
            if (Design.Tint != null)
                Design.Tint.Paint(c.Pixels, w * h);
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

        internal static Rectangle Bounds(GestureKind kind, Point center, float scale, int direction)
        {
            int w = kind == GestureKind.Scroll ? 34 : kind == GestureKind.CrossDisplays ? 86 : kind == GestureKind.CopyHold ? 32 : 72;
            int h = kind == GestureKind.Scroll ? 101 : kind == GestureKind.CrossDisplays ? 55 : kind == GestureKind.CopyHold ? 32 : 72;
            bool turn = (GestureClips.Angle(kind, direction) & 1) != 0;
            int x = (int)Math.Ceiling((turn ? h : w) * scale) + 2,
                y = (int)Math.Ceiling((turn ? w : h) * scale) + 2;
            return new Rectangle(center.X - x, center.Y - y, 2 * x + 1, 2 * y + 1);
        }

        // Same orientation for the static gallery, live cursor and the two
        // halves of a display crossing. No input or clipboard dependency.
        internal static void Gesture(Graphics target, GestureKind kind, double u, float x, float y, float scale,
                                     double amount, int direction = 0, bool reflect = false,
                                     float stretch = 1, ThemeDesign design = null)
        {
            if (u < 0 || u >= 1 || amount <= .001 || scale <= 0)
                return;
            using (var art = new Marks(target, design))
            {
                target.TranslateTransform(x, y);
                target.RotateTransform(90 * GestureClips.Angle(kind, direction));
                target.ScaleTransform(scale * (reflect ? -1 : 1) * stretch, scale);
                double fade = amount * Smooth((u + .02) / .11) * (1 - Smooth((u - .58) / .42));
                art.Design.Vectors.DrawGesture(art, kind, u, fade, scale);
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
    }
}
