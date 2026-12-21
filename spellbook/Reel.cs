// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
// Optional build tool. Draw actual Wisp effects into a private bitmap.
// No screen capture, real key events or user app launches.
using System;
using System.IO;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace WispDesktop
{
    internal static class Reel
    {
        const int Side = SpellScenes.Side;

        static int Film(int which)
        {
            int k = Array.IndexOf(new[] { 6, 7, 10, 11, 12, 13, 3, 14 }, which);
            if (k < 0)
                return 1;
            using (var clip = new Bitmap(Side, Side, PixelFormat.Format32bppPArgb)) using (
                var g = Graphics.FromImage(
                    clip)) using (var field =
                                      new Field()) using (var hud =
                                                              new VitalHud()) using (var output =
                                                                                         Console
                                                                                             .OpenStandardOutput())
            {
                var data = new byte[Side * Side * 4];
                for (int n = 0; n < SpellScenes.Length[k]; n++)
                {
                    SpellScenes.Draw(k, k == 0 && n == SpellScenes.Still[0] ? -1 : n, g, hud, field);
                    g.Flush(FlushIntention.Sync);
                    var q = clip.LockBits(new Rectangle(0, 0, Side, Side), ImageLockMode.ReadOnly,
                                          PixelFormat.Format32bppPArgb);
                    Marshal.Copy(q.Scan0, data, 0, data.Length);
                    clip.UnlockBits(q);
                    if (n == SpellScenes.Still[k])
                    {
                        File.WriteAllBytes("still" + which + ".bgra", data);
                        if (k == 0)
                        {
                            SpellScenes.Draw(k, n, g, hud, field);
                            g.Flush(FlushIntention.Sync);
                            q = clip.LockBits(new Rectangle(0, 0, Side, Side), ImageLockMode.ReadOnly,
                                              PixelFormat.Format32bppPArgb);
                            Marshal.Copy(q.Scan0, data, 0, data.Length);
                            clip.UnlockBits(q);
                        }
                    }
                    output.Write(data, 0, data.Length);
                }
            }
            return 0;
        }

        [STAThread]
        static int Main(string[] args)
        {
            Native.SetProcessDpiAwarenessContext(new IntPtr(-4));
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try
            {
                if (args.Length == 1 && args[0] == "cost")
                    return Cost();
                if (args.Length == 1 && args[0] == "test")
                    return Stress();
                int clip;
                return args.Length == 1 && int.TryParse(args[0], out clip) ? Film(clip) : 1;
            }
            finally
            {
                Starlight.Release();
                Lumen.Release();
            }
        }

        static int Cost()
        {
            var watch = new Stopwatch();
            var screen = new Rectangle(-9200, -6410, 3840, 2160);
            var bands = new Layer[4];
            for (int i = 0; i < 4; i++)
                bands[i] = new Layer();
            try
            {
                for (int part = 0; part < 4; part++)
                {
                    double a = 0, b = 0, c = 0;
                    for (int j = 0; j < 33; j++)
                    {
                        double u = j / 33.0;
                        for (int i = 0; i < 4; i++)
                        {
                            var win = bands[i];
                            var rect = part == 3 ? Aurora.ReleaseBand(screen, i, 1.5f, 1, false)
                                                 : Aurora.Band(screen, i, 1.5f);
                            watch.Restart();
                            var g = win.Begin(rect);
                            g.Flush(FlushIntention.Sync);
                            a += watch.Elapsed.TotalMilliseconds;
                            watch.Restart();
                            if (part > 0 && part <= 2)
                                Starlight.Paint(g, rect, i, 1.5f, u, part == 1 ? .49 : 1, .84, false);
                            if (part == 3)
                                Starlight.ReleaseEdge(g, rect, i, 1.5f, u, 1, false, 2.46, .85);
                            g.Flush(FlushIntention.Sync);
                            b += watch.Elapsed.TotalMilliseconds;
                            watch.Restart();
                            win.Present(rect);
                            c += watch.Elapsed.TotalMilliseconds;
                        }
                    }
                    Console.WriteLine("Part {0} prepare {1:F2} draw {2:F2} present {3:F2}", part, a / 33,
                                      b / 33, c / 33);
                }
            }
            finally
            {
                foreach (var e in bands)
                    e.Dispose();
            }
            return 0;
        }

        static int Stress()
        {
            var watch = new Stopwatch();
            using (var rim = new Starlight.Perimeter()) using (var field = new Field()) using (
                var hud = new VitalHud()) using (var title = new Layer("Wisp effects frame test"))
            {
                var edges = new Layer[4];
                for (int j = 0; j < 4; j++)
                    edges[j] = new Layer("Wisp edge timing");
                var screen = new Rectangle(-10000, -9120, 3840, 2160);
                var center = new Point(-9000, -8000);
                try
                {
                    int a, b;
                    var active = System.Diagnostics.Process.GetCurrentProcess();
                    a = active.HandleCount;
                    for (int run = 0; run < 3; run++)
                    {
                        if (run == 2)
                            screen = new Rectangle(-10000, -9120, 1920, 1200);
                        for (int part = 0; part < 5; part++)
                        {
                            var times = new List<double>();
                            string name = new[] { "Clicks and trail", "Inlay redraw", "Performance HUD",
                                                  "Aurora 4K", "Starfall 4K" }[part];
                            if (run == 2)
                                name = name.Replace("4K", "1920 x 1200");
                            int count = part == 3 || part == 4 ? 65 : 89;
                            int gen = GC.CollectionCount(0);
                            for (int n = 0; n < count; n++)
                            {
                                float u = n / (float)(count - 1);
                                double time = n / 60.0;
                                watch.Restart();
                                if (part == 0)
                                {
                                    Point p =
                                        new Point(center.X + 8 * n, center.Y + (int)(38 * Math.Sin(n * .12)));
                                    if (n % 7 == 0)
                                        field.Click(p, 1.5f, time, false);
                                    field.Stroke(new Point(p.X - 15, p.Y - 1), p, 1.5f, time, .016, false);
                                    var rect = field.Area(time, p, 1.5f);
                                    if (rect.IsEmpty)
                                        return 12;
                                    field.Paint(title.Begin(rect), time);
                                    title.Present(rect);
                                }
                                else if (part == 1)
                                {
                                    var box = new Rectangle(center.X - 600, center.Y - 36, 1200, 72);
                                    Inlay.Draw(title.Begin(box), box, 1.5f,
                                               new[] { new Rectangle(40, 0, 380, 72),
                                                       new Rectangle(860, 0, 260, 72) },
                                               false);
                                    title.Present(box);
                                }
                                else if (part == 2)
                                {
                                    var box = new Rectangle(center.X, center.Y, 348, 114);
                                    var gg = title.Begin(box);
                                    gg.TranslateTransform(center.X, center.Y);
                                    gg.ScaleTransform(1.5f, 1.5f);
                                    hud.meter.cpu = n;
                                    hud.Add(n);
                                    hud.Draw(gg);
                                    title.Present(box);
                                }
                                else if (part == 3 || part == 4)
                                {
                                    rim.Frame(edges, screen, 1.5f, part == 3 ? time : 2.46, 1, .8, false,
                                              part == 3 ? -1 : u, 0, 0, 0);
                                }
                                watch.Stop();
                                times.Add(watch.Elapsed.TotalMilliseconds);
                            }
                            times.Sort();
                            Console.WriteLine("{0} {1}, median {2:F2} p95 {3:F2} max {4:F2} ms, Gen0 {5}",
                                              run + 1, name, times[count / 2], times[count * 95 / 100],
                                              times[count - 1], GC.CollectionCount(0) - gen);
                            field.Reset();
                        }
                        active.Refresh();
                        b = active.HandleCount;
                        Console.WriteLine("Handles start {0}, now {1}", a, b);
                    }
                }
                finally
                {
                    foreach (var edge in edges)
                        edge.Dispose();
                }
            }
            return 0;
        }
    }
}
