// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

namespace WispDesktop
{
    // Optional, repeatable diagnostic. No input, focus queries, speaker,
    // monitor reads or live desktop session. Uses the real tray edge upload.
    internal static class FrameTimes
    {
        const int Warm = 32, Count = 240;

        static double Ms(long ticks)
        {
            return ticks * 1000.0 / Stopwatch.Frequency;
        }

        static double Rank(long[] samples, int percent)
        {
            Array.Sort(samples);
            return Ms(samples[(samples.Length * percent + 99) / 100 - 1]);
        }

        static void Measure(Theme theme, int width, float scale, StreamWriter csv,
                            double level = 1, bool scroll = false)
        {
            Themes.Use(theme.Id);
            Rectangle area = new Rectangle(-22500, -15400, width, width * 9 / 16);
            var panels = new Layer[4];
            var edges = new long[Count];
            var busy = new long[Count];
            var dust = new LetterEffects();
            Point previous = new Point(-22000, -15000);
            try
            {
                using (var rim = new EdgeRenderer.Perimeter()) using (var field = new Field()) using (
                    var detail = new Layer("Wisp synthetic detail"))
                using (var trail = scroll ? new Layer("Wisp synthetic scroll") : null)
                {
                    var paint = new Rectangle(-22000, -15000, (int)(560 * scale), (int)(260 * scale));
                    // Reverse after each full scroll, using the real frame selector and upload.
                    int period = (int)Math.Round(60 * GestureClips.Duration(GestureKind.Scroll));
                    for (int f = -Warm; f < Count; f++)
                    {
                        int step = f < 0 ? (f + Warm) * 3 : f % 120;
                        double u = step < 58 ? -1 : (step - 58) / 62.0;
                        double next = u < .19 ? 0 : .16 * Math.Min(1, (u - .19) * 6);
                        double t = (f + Warm) / 60.0;
                        long start = Stopwatch.GetTimestamp();
                        rim.Frame(panels, area, scale, 2.31 + (u < 0 ? t : t - (step - 58) / 60.0), level, .71,
                                  false, u, next, t, .54);
                        long drawn = Stopwatch.GetTimestamp();
                        Point p = new Point(paint.X + (int)((268 + 172 * Math.Sin(t * 4.9)) * scale),
                                            paint.Y + (int)((87 + 35 * Math.Sin(t * 6.5)) * scale));
                        field.Stroke(previous, p, scale, t, 1.0 / 60, false);
                        field.dragTrail.Step(p, scale, t, step % 60 < 45, step % 60 == 0, false);
                        if (step % 30 == 0)
                            field.Click(p, scale, t, false, false);
                        if (f % 4 == 0)
                        {
                            int x = 100 + ((f + Warm) / 4 % 29) * 12;
                            dust.Break(new Rectangle(paint.X + (int)(x * scale), paint.Y + (int)(178 * scale),
                                                     (int)(11 * scale), (int)(22 * scale)),
                                       t, f % 28 != 0);
                        }
                        var g = detail.Begin(paint);
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        field.Paint(g, t);
                        dust.Paint(g, t, false);
                        detail.Present(paint);
                        if (scroll)
                        {
                            int tick = f + Warm;
                            bool up = tick / period % 2 == 1;
                            var art = GestureClips.Shared;
                            int index = art.Nearest(GestureKind.Scroll, (tick % period) / (double)period);
                            art.Display(trail, GestureKind.Scroll, index, up ? -1 : 1, up, p, scale, false);
                        }
                        long end = Stopwatch.GetTimestamp();
                        if (!detail.Displayed || Array.Exists(panels, x => x == null || !x.Displayed))
                            throw new InvalidOperationException("Windows did not accept an offscreen layer");
                        previous = p;
                        if (f < 0)
                            continue;
                        edges[f] = drawn - start;
                        busy[f] = end - start;
                        csv.WriteLine("{0},{1},{2},{3},{4},{5:F4},{6:F4},{7},{8}", theme.Id, width, scale, f,
                                      step < 58 ? "hold" : "release", Ms(edges[f]), Ms(busy[f]), level, scroll);
                    }
                }
            }
            finally
            {
                foreach (var surface in panels)
                    if (surface != null)
                        surface.Dispose();
            }
            Console.WriteLine("{0,-15} {1}px {2:P0} q={7:F2} scroll={8,-5} | rim {3:F2} / {4:F2} ms | busy {5:F2} / {6:F2} ms",
                              theme.Name, width, scale, Rank(edges, 50), Rank(edges, 95), Rank(busy, 50),
                              Rank(busy, 95), level, scroll);
        }

        [STAThread]
        static void Main()
        {
            System.Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Console.WriteLine("Synthetic, {0} warm + {1} timed hold/cast frames per case, p50 / p95", Warm,
                              Count);
            try
            {
                string dest = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "frame-times.csv");
                using (var output = new StreamWriter(dest, false))
                {
                    output.WriteLine("material,width,scale,frame,stage,edge_ms,busy_ms,charge,scroll");
                    foreach (int size in new[] { 1920, 3840 })
                        foreach (var theme in Themes.All)
                        {
                            Measure(theme, size, size == 1920 ? 1 : 1.5f, output);
                            if (size == 3840)
                            {
                                Measure(theme, size, 1.5f, output, .52, true);
                                Measure(theme, size, 1.5f, output, 1, true);
                            }
                        }
                }
            }
            finally
            {
                EdgeRenderer.Release();
                GestureClips.Release();
            }
        }
    }
}
