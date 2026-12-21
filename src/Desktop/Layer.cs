// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace WispDesktop
{
    // A small, reusable per-pixel-alpha window that does not take focus or hit tests.
    internal sealed partial class Layer : NativeWindow, IDisposable
    {
        const int Layered = 0x80000, Transparent = 0x20, ToolWindow = 0x80, NoActivate = 0x8000000, Topmost = 8;
        internal const int flags = Layered | Transparent | ToolWindow | NoActivate | Topmost;
        IntPtr dc, dib, old, bits;
        Bitmap bmp;
        Graphics canvas;
        int width, height;
        bool visible;

        internal Layer(string caption = "Wisp Effects")
        {
            CreateHandle(new CreateParams { Caption = caption, Style = unchecked((int)0x80000000),
                                            ExStyle = flags, Width = 1, Height = 1 });
            dc = Native.CreateCompatibleDC(IntPtr.Zero);
            if (dc == IntPtr.Zero)
                throw new InvalidOperationException("Unable to create the drawing surface.");
        }

        // Pass hit testing through, refuse activation and avoid repainting the background.
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x84)
            {
                m.Result = new IntPtr(-1);
                return;
            }
            if (m.Msg == 0x21)
            {
                m.Result = new IntPtr(3);
                return;
            }
            if (m.Msg == 0x14)
            {
                m.Result = new IntPtr(1);
                return;
            }
            base.WndProc(ref m);
        }

        void ReleaseSurface()
        {
            if (canvas != null)
            {
                canvas.Dispose();
                canvas = null;
            }
            if (bmp != null)
            {
                bmp.Dispose();
                bmp = null;
            }
            if (dib != IntPtr.Zero)
            {
                Native.SelectObject(dc, old);
                Native.DeleteObject(dib);
                dib = IntPtr.Zero;
            }
        }

        void EnsureSurface(Rectangle area, bool matchStride = false)
        {
            if (area.Width > width || area.Height > height)
            {
                ReleaseSurface();
                width = Math.Max(width, matchStride ? area.Width : (area.Width + 127) & ~127);
                height = Math.Max(height, (area.Height + 127) & ~127);
                Native.Header info =
                    new Native.Header { size = 40, width = width, height = -height, planes = 1, bits = 32 };
                dib = Native.CreateDIBSection(dc, ref info, 0, out bits, IntPtr.Zero, 0);
                if (dib == IntPtr.Zero || bits == IntPtr.Zero)
                    throw new Exception("Could not create the transparent bitmap.");
                old = Native.SelectObject(dc, dib);
                bmp = new Bitmap(width, height, width * 4, PixelFormat.Format32bppPArgb, bits);
                canvas = Graphics.FromImage(bmp);
            }
        }

        internal Graphics Begin(Rectangle area)
        {
            EnsureSurface(area);
            canvas.ResetTransform();
            canvas.CompositingMode = CompositingMode.SourceCopy;
            canvas.FillRectangle(Brushes.Transparent, 0, 0, area.Width, area.Height);
            canvas.CompositingMode = CompositingMode.SourceOver;
            canvas.TranslateTransform(-area.X, -area.Y);
            return canvas;
        }

        internal Graphics Composite(Rectangle area)
        {
            canvas.ResetTransform();
            canvas.TranslateTransform(-area.X, -area.Y);
            canvas.CompositingMode = CompositingMode.SourceOver;
            return canvas;
        }

        internal void Upload(Rectangle area, int[] pixels, int stride)
        {
            // A tall, narrow edge can otherwise require thousands of separate row copies.
            EnsureSurface(area, area.Height > 800 && area.Width == stride);
            canvas.Flush(FlushIntention.Sync);
            if (area.Width > stride || area.Height > pixels.Length / stride)
                throw new ArgumentException("Frame too small.");
            if (area.Width == width && stride == width)
            {
                Marshal.Copy(pixels, 0, bits, area.Width * area.Height);
                return;
            }
            for (int y = 0; y < area.Height; y++)
                Marshal.Copy(pixels, y * stride, IntPtr.Add(bits, 4 * y * width), area.Width);
        }

        internal void Present(Rectangle r, byte opacity = 255)
        {
            canvas.Flush(FlushIntention.Sync);
            var src = Point.Empty;
            var pt = r.Location;
            var size = r.Size;
            var blend = new Native.Blend { alpha = opacity, format = 1 };
            if (!Native.UpdateLayeredWindow(Handle, IntPtr.Zero, ref pt, ref size, dc, ref src, 0, ref blend,
                                            2))
            {
                Hide();
                return;
            }
            if (!visible)
            {
                visible = Native.SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x53);
            }
        }

        internal bool Displayed
        {
            get
            {
                return visible;
            }
        }

        internal void Hide()
        {
            if (visible)
            {
                Native.ShowWindow(Handle, 0);
                visible = false;
            }
        }

        public void Dispose()
        {
            Hide();
            ReleaseSurface();
            if (dc != IntPtr.Zero)
            {
                Native.DeleteDC(dc);
                dc = IntPtr.Zero;
            }
            DestroyHandle();
        }
    }
}
