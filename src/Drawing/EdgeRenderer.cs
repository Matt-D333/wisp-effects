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
    internal static partial class EdgeRenderer
    {
        static readonly Color Honey = Color.FromArgb(255, 204, 102), Pearl = Color.FromArgb(255, 249, 222);

        static double Clamp(double u)
        {
            return Math.Max(0, Math.Min(1, u));
        }

        static double Ease(double u)
        {
            u = Clamp(u);
            return u * u * (3 - 2 * u);
        }

        static double Frac(double x)
        {
            return x - Math.Floor(x);
        }

        // Perimeter light is drawn into one reusable narrow strip. Directly
        // sample the curve along its long axis. This keeps fine subpixel threads
        // even on UHD and avoids hundreds of intersecting GDI+ paths per frame.
        [ThreadStatic]
        static ChargeBand wide, tall;

        internal static void Release()
        {
            if (wide != null)
            {
                wide.Dispose();
                wide = null;
            }
            if (tall != null)
            {
                tall.Dispose();
                tall = null;
            }
        }

        internal sealed partial class ChargeBand : IDisposable
        {
            int[] px;
            int stride, rows, limit, depth, step, basePixel, jump;
            GCHandle pinned;
            Bitmap clothImage;
            readonly EdgeCanvas themed = new EdgeCanvas();

            internal void Material(Graphics g, VectorDesign style, Rectangle rect, int edge, float scale,
                                   double phase, double q, double beat, bool quiet, double u)
            {
                Prepare(rect.Width, rect.Height, edge, g != null);
                themed.Bind(px, step, jump, basePixel, limit, depth, edge, scale, phase, q, beat, quiet, u);
                themed.OnDesktop = g == null;
                themed.Paint(style);
                Finish(g, rect, style.Tint, edge, scale, q, phase, quiet, u, style.LiftInWaves);
            }

            void Finish(Graphics g, Rectangle rect, ColourMap tint, int edge, double scale, double level,
                        double phase, bool quiet, double release, bool liftInWaves = true)
            {
                if (release > 0 && liftInWaves)
                    Peel(edge, scale, level, phase, quiet, release, g == null, tint);
                else if (tint != null)
                    tint.Paint(px, stride * rows);
                if (g != null)
                {
                    g.DrawImageUnscaled(clothImage, rect.Left, rect.Top);
                    g.Flush(FlushIntention.Sync);
                }
            }

            internal void CopyTo(Graphics g, Rectangle area)
            {
                var handle = GCHandle.Alloc(px, GCHandleType.Pinned);
                try
                {
                    using (var bitmap = new Bitmap(stride, rows, stride * 4, PixelFormat.Format32bppPArgb,
                                                   handle.AddrOfPinnedObject()))
                    {
                        g.DrawImageUnscaled(bitmap, area.X, area.Y);
                        g.Flush(FlushIntention.Sync);
                    }
                }
                finally
                {
                    handle.Free();
                }
            }

            internal void Show(Layer dest, Rectangle area)
            {
                dest.Upload(area, px, stride);
            }

            internal void Prepare(int w, int h, int edge, bool needsBitmap)
            {
                if (w != stride || h != rows)
                {
                    Dispose();
                    stride = w;
                    rows = h;
                }
                int length = checked(w * h);
                if (px == null || px.Length < length || px.Length > Math.Max(length * 5, 1048576))
                    px = new int[length];
                else
                    Array.Clear(px, 0, length);
                if (needsBitmap && clothImage == null)
                {
                    pinned = GCHandle.Alloc(px, GCHandleType.Pinned);
                    clothImage =
                        new Bitmap(w, h, 4 * w, PixelFormat.Format32bppPArgb, pinned.AddrOfPinnedObject());
                }
                depth = edge % 2 == 0 ? h : w;
                limit = edge % 2 == 0 ? w : h;
                switch (edge)
                {
                case 0:
                    basePixel = 0;
                    step = 1;
                    jump = stride;
                    break;
                case 1:
                    basePixel = w - 1;
                    step = stride;
                    jump = -1;
                    break;
                case 2:
                    basePixel = (h - 1) * stride + w - 1;
                    step = -1;
                    jump = -stride;
                    break;
                default:
                    basePixel = (h - 1) * stride;
                    step = -stride;
                    jump = 1;
                    break;
                }
            }

            public void Dispose()
            {
                if (clothImage != null)
                {
                    clothImage.Dispose();
                    clothImage = null;
                }
                if (pinned.IsAllocated)
                    pinned.Free();
            }
        }

        // Four bounded edge buffers. Their workers only paint managed pixels.
        // Window handles, GDI and present calls stay on the tray's UI thread.
        internal sealed class Perimeter : IDisposable
        {
            readonly ChargeBand[] canvas = { new ChargeBand(), new ChargeBand(), new ChargeBand(), new ChargeBand() };
            readonly Rectangle[] strips = new Rectangle[4];
            readonly Action<int> worker;
            double clock, charge, beat, release;
            float scale;
            bool subtle;

            internal Perimeter()
            {
                worker = Draw;
            }

            void Draw(int i)
            {
                var target = canvas[i];
                var box = strips[i];
                if (box.IsEmpty)
                    return;
                DrawBand(null, target, box, i, scale, clock, charge, beat, subtle, Math.Max(0, release));
            }

            internal void Frame(Layer[] edges, Rectangle screen, float dpi, double phase, double level,
                                double accent, bool quiet, double u, double newLevel, double newPhase,
                                double newBeat)
            {
                clock = phase;
                charge = level;
                beat = accent;
                subtle = quiet;
                scale = dpi;
                release = u;
                Raster(edges, screen, dpi, level, u);
                if (edges == null)
                    return;
                Present(edges, screen, dpi, newLevel, newPhase, newBeat, quiet);
            }

            static bool Active(int edge, double level)
            {
                return (edge & 1) == 0 || level >= .17;
            }

            void Raster(Layer[] edges, Rectangle screen, float dpi, double level, double u)
            {
                bool casting = u >= 0;
                for (int i = 0; i < 4; i++)
                {
                    if (!Active(i, level))
                    {
                        strips[i] = Rectangle.Empty;
                        if (edges != null && edges[i] != null)
                            edges[i].Hide();
                        continue;
                    }
                    if (edges != null && edges[i] == null)
                        edges[i] = new Layer("Wisp Aurora " + i);
                    strips[i] = casting ? ChargeDisplay.ReleaseBand(screen, i, dpi, level, subtle)
                                        : ChargeDisplay.Band(screen, i, dpi);
                }
                if (level > .52 && Environment.ProcessorCount >= 4 && screen.Width + screen.Height >= 2550)
                    System.Threading.Tasks.Parallel.For(0, 4, worker);
                else
                    for (int i = 0; i < 4; i++)
                        Draw(i);
            }

            // Tests exercise the exact managed raster path with no native
            // overlay. Copy only completed strips after the worker join.
            internal void CopyTo(Graphics g)
            {
                for (int i = 0; i < 4; i++)
                    if (!strips[i].IsEmpty)
                        canvas[i].CopyTo(g, strips[i]);
            }

            void Present(Layer[] edges, Rectangle screen, float dpi, double newLevel, double newPhase,
                         double newBeat, bool quiet)
            {
                for (int i = 0; i < 4; i++)
                {
                    Rectangle area = strips[i];
                    if (area.IsEmpty)
                        continue;
                    Layer dest = edges[i];
                    canvas[i].Show(dest, area);
                    if (newLevel >= .012 && Active(i, newLevel))
                    {
                        // A new paragraph can begin before the last embers go out.
                        Graphics g = dest.Composite(area);
                        Rectangle next = ChargeDisplay.Band(screen, i, dpi);
                        Paint(g, next, i, scale, newPhase, newLevel, newBeat, quiet);
                    }
                    dest.Present(area);
                }
            }

            public void Dispose()
            {
                foreach (var band in canvas)
                    band.Dispose();
            }
        }

        // Local coordinates run clockwise along the edge. Only narrow strips are composited.
        internal static void Paint(Graphics g, Rectangle band, int edge, float scale, double t, double level,
                                   double beat, bool subtle, double release = 0, ThemeId? sample = null)
        {
            bool horizontal = (edge & 1) == 0;
            var flow = horizontal ? (wide ?? (wide = new ChargeBand())) : (tall ?? (tall = new ChargeBand()));
            DrawBand(g, flow, band, edge, scale, t, level, beat, subtle, release, sample);
        }

        static void DrawBand(Graphics g, ChargeBand flow, Rectangle band, int edge, float scale, double t,
                             double level, double beat, bool subtle, double release, ThemeId? sample = null)
        {
            if (level < .012 || band.Width <= 0 || band.Height <= 0)
                return;
            var theme = sample.HasValue ? Themes.All[(int)sample.Value] : Themes.Current;
            theme.Design.DrawChargeBand(flow, g, band, edge, scale, t, level, beat, subtle, release);
        }

        internal static double Span(double power)
        {
            return .57 + .45 * Ease((power - .12) / .88);
        }

        internal static void ReleaseEdge(Graphics g, Rectangle band, int edge, float scale, double u,
                                         double force, bool subtle, double phase, double beat)
        {
            if (u < 0 || u >= 1 || force < .012)
                return;
            Paint(g, band, edge, scale, phase, force, beat, subtle, u);
        }
    }
}
