// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace WispDesktop
{
    internal static partial class Checks
    {
        static int CheckMeter(string folder)
        {
            var log = new List<string>();
            var times = new List<double>();
            using (var h = new VitalHud())
            {
                if (h.Shown || h.Requested(false, 0))
                    return 307;
                if (!h.Requested(true, 90) || h.Requested(false, 91))
                    return 308;
                h.Peek(92);
                if (!h.Requested(false, 93))
                    return 309;
                h.CancelPeek();
                if (h.Requested(false, 94))
                    return 310;
                h.Peek(95);
                if (!h.Requested(false, 109.9) || h.Requested(false, 110))
                    return 311;
                h.CancelPeek();
                log.Add("HUD hidden by default. Tray pin overrides peek. Cancel dismisses peek. " +
                        "Peek expires in 15 seconds.");
                var m = h.meter;
                m.Update(10000, 8000, 70);
                if (m.cpu >= 0 || m.app >= 0)
                    return 281;
                m.Update(20000, 15000, 120);
                if (Math.Abs(m.cpu - 30) > .01 || Math.Abs(m.app - .5) > .01)
                    return 282;
                m.Update(20000, 15000, 120);
                if (m.cpu >= 0 || m.app >= 0)
                    return 283;
                m.Reset();
                m.Sample(true);
                Thread.Sleep(140);
                m.Sample(false);
                if (m.ram < 0 || m.ram > m.totalRam || m.mb < 1 || m.app < 0 || m.cpu < 0 || m.cpu > 100)
                    return 284;
                log.Add("Windows process and system counters OK. Graphics temperature " +
                        (m.temp < 0 ? "unavailable, placeholder shown" : "available") + ".");
                var pm = new PanelMetric { work = new Rectangle(-1920, 40, 1920, 1040), scale = 1.75f };
                if (!pm.work.Contains(VitalHud.Area(pm, true)) ||
                    !pm.work.Contains(VitalHud.Area(pm, false)) ||
                    VitalHud.Area(pm, false).IntersectsWith(VitalHud.Area(pm, true)))
                    return 285;
                m.cpu = 23;
                m.ram = 10.6;
                m.totalRam = 15.3;
                m.app = .7;
                m.mb = 154;
                m.temp = 485;
                for (int k = 0; k < 19; k++)
                    h.Add((k * 31 % 9) * 6 + (k == 5 ? 42 : 0));
                using (var pic = new Bitmap(720, 502, PixelFormat.Format32bppPArgb))
                using (var g = Graphics.FromImage(pic))
                {
                    g.Clear(Color.FromArgb(25, 14, 41));
                    g.FillRectangle(Brushes.AliceBlue, 0, 252, 720, 250);
                    for (int i = 0; i < 3; i++)
                    {
                        var save = g.Save();
                        if (i == 0)
                            g.TranslateTransform(12, 24);
                        if (i == 1)
                        {
                            g.TranslateTransform(290, 24);
                            g.ScaleTransform(1.5f, 1.5f);
                        }
                        if (i == 2)
                        {
                            g.TranslateTransform(128, 294);
                            g.ScaleTransform(2, 2);
                            m.cpu = 100;
                            m.app = 10.7;
                            m.mb = 1008;
                            m.temp = 1010;
                        }
                        h.Draw(g);
                        g.Restore(save);
                    }
                    m.Reset();
                    g.ResetTransform();
                    g.TranslateTransform(12, 141);
                    h.Draw(g);
                    pic.Save(Path.Combine(folder, "Vitals-proof.png"), ImageFormat.Png);
                }
                var watch = new Stopwatch();
                using (var layer = new Layer("Wisp meter test"))
                {
                    for (int k = 0; k < 100; k++)
                    {
                        var box = new Rectangle(-6000, -8000, 348, 114);
                        watch.Restart();
                        m.Sample(k % 3 == 0);
                        h.Add(m.cpu);
                        var g = layer.Begin(box);
                        g.TranslateTransform(box.X, box.Y);
                        g.ScaleTransform(1.5f, 1.5f);
                        h.Draw(g);
                        layer.Present(box);
                        times.Add(watch.Elapsed.TotalMilliseconds);
                        if (!layer.Displayed)
                            return 286;
                    }
                    layer.Hide();
                }
                times.Sort();
                log.Add(string.Format("HUD 100 refreshes with one graphics probe per three. Median {0:F3} " +
                                          "ms, p95 {1:F3} ms per refresh. Live cadence 1 Hz.",
                                      times[50], times[94]));
                h.CancelPeek();
                h.Step(1, false, false, false);
                if (h.Shown || h.meter.mb != -1)
                    return 287;
                h.Peek(22);
                h.Step(22, false, false, true);
                if (h.Shown)
                    return 288;
                h.Step(38, false, false, false);
                if (h.Shown)
                    return 289;
            }
            File.WriteAllLines(Path.Combine(folder, "Vitals-simulation.txt"), log);
            return 0;
        }
    }
}
