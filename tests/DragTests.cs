// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace WispDesktop
{
    internal static partial class Checks
    {
        static int CheckMotion(string folder)
        {
            var report = new List<string>();
            // Effects follow only movement while held. Clicks and tiny jitter stay quiet.
            var ribbon = new DragTrail();
            Point start = new Point(240, 140);
            for (int n = 0; n < 120; n++)
            {
                ribbon.Step(new Point(240 + n % 3, 140), 1.5f, n / 60.0, true, n == 0, false);
                if (ribbon.Active)
                    return 231;
            }
            ribbon.Step(start, 1.5f, 2, false, false, false);
            if (ribbon.Active)
                return 232;
            var speed = new List<double>();
            var watch = new Stopwatch();
            using (var sheet = new Bitmap(1120, 700, PixelFormat.Format32bppPArgb))
            using (var g = Graphics.FromImage(sheet))
            {
                g.Clear(Color.FromArgb(19, 13, 35));
                g.FillRectangle(Brushes.WhiteSmoke, 0, 350, 1120, 350);
                for (int row = 0; row < 2; row++)
                {
                    var sv = g.Save();
                    g.TranslateTransform(0, row * 350);
                    ribbon.Reset();
                    for (int n = 0; n < 58; n++)
                    {
                        Point q = new Point(32 + n * 6, 90 + (int)(45 * Math.Sin(n * .16)));
                        ribbon.Step(q, 1.74f, n / 60.0, true, n == 0, false);
                    }
                    if (!ribbon.Pulling)
                        return 233;
                    ribbon.Paint(g, 57 / 60.0);
                    Point last = new Point(374, 90 + (int)(45 * Math.Sin(57 * .16)));
                    ribbon.Step(last, 1.74f, 58 / 60.0, false, false, false);
                    if (!ribbon.Active || ribbon.Pulling)
                        return 234;
                    g.TranslateTransform(184, 0);
                    ribbon.Paint(g, 1.06);
                    g.TranslateTransform(-184, 0);
                    ribbon.Step(last, 1.74f, 1.31, false, false, false);
                    if (ribbon.Active || !ribbon.Bounds(1.31).IsEmpty)
                        return 235;
                    var dust = new LetterEffects();
                    dust.Break(new Rectangle(745, 71, 26, 52), 0);
                    dust.Paint(g, .089, false);
                    dust.Clear();
                    for (int k = 0; k < 4; k++)
                        dust.Break(new Rectangle(1012 - k * 27, 71, 26, 52), .015 + .048 * k);
                    dust.Paint(g, .218, false);
                    EdgeRenderer.DrawAppSwitch(g, new Rectangle(0, 173, 1120, 48), 1.8f, .32, false);
                    EdgeRenderer.DrawAppSwitch(g, new Rectangle(0, 243, 1120, 48), 1.8f, .54, false);
                    g.Restore(sv);
                }
                sheet.Save(Path.Combine(folder, "Motion-proof.png"), ImageFormat.Png);
            }
            using (var sheet = new Bitmap(1440, 440, PixelFormat.Format32bppPArgb))
            using (var g = Graphics.FromImage(sheet))
            {
                g.Clear(Color.FromArgb(19, 13, 35));
                int index = 0;
                foreach (double power in new[] { .18, .55, 1.0 })
                {
                    var section = new Rectangle(480 * index, 0, 480, 440);
                    for (int e = 0; e < 4; e++)
                    {
                        var box = ChargeDisplay.ReleaseBand(section, e, .88f, power, false);
                        EdgeRenderer.ReleaseEdge(g, box, e, .88f, .203, power, false, 2.4, .85);
                    }
                    index++;
                }
                sheet.Save(Path.Combine(folder, "Power-proof.png"), ImageFormat.Png);
            }
            var chord = new Chords();
            chord.Sample(32, false, false);
            if (!chord.Deleting || chord.Take() != 32)
                return 236;
            chord.Sample(32, false, false);
            if (!chord.Deleting || chord.Take() != 0)
                return 237;
            chord.Sample(0, false, false);
            if (chord.Deleting || chord.Take() != 0)
                return 238;
            chord.Sample(16, true, false);
            chord.Sample(0, true, true);
            chord.Sample(0, false, false);
            if (chord.Take() != 0)
                return 239;
            var panel = new PanelMetric { bounds = new Rectangle(-9000, -7000, 3840, 2160),
                                          work = new Rectangle(-9000, -7000, 3840, 2088), scale = 1.5f };
            var band = EdgeRenderer.AppSwitchBounds(panel.bounds, panel.scale);
            if (band.Width != 3840 || band.Height > 40 || !panel.bounds.Contains(band))
                return 240;
            using (var flash = new EditAndSwitchOverlays())
            {
                flash.ShowAppSwitch(panel, 0);
                flash.Example(new Point(-7000, -5100), panel.scale, 0);
                for (int i = 0; i < 25; i++)
                {
                    double t = i / 60.0;
                    flash.Render(t, false);
                    if (flash.AppSwitchActive != (t < EdgeRenderer.AppSwitchDuration))
                        return 242;
                }
                if (flash.Busy)
                    return 243;
                flash.ShowAppSwitch(panel, 2);
                flash.Example(start, 1.2f, 2);
                flash.Stop();
                if (flash.Busy)
                    return 244;
            }
            using (var layer = new Layer("Wisp motion test"))
            {
                for (int j = 0; j < 5; j++)
                {
                    float dpi = 1 + j * .25f;
                    ribbon.Reset();
                    for (int k = 0; k < 108; k++)
                    {
                        var p = new Point(-8000 + (int)(115 * dpi * Math.Cos(k * .11)),
                                          -6800 + (int)(62 * dpi * Math.Sin(k * .18)));
                        double t = k / 60.0;
                        watch.Restart();
                        ribbon.Step(p, dpi, t, true, k == 0, j % 2 == 1);
                        var box = ribbon.Bounds(t);
                        if (k < 6)
                            continue;
                        if (box.IsEmpty || !box.Contains(p) || box.Width > 448 * dpi ||
                            box.Height > 448 * dpi)
                            return 245;
                        ribbon.Paint(layer.Begin(box), t);
                        layer.Present(box);
                        if (!layer.Displayed)
                            return 246;
                        speed.Add(watch.Elapsed.TotalMilliseconds);
                    }
                    ribbon.Step(new Point(1000, 1000), dpi, 1.81, true, false, false);
                    if (ribbon.Active)
                        return 247;
                }
                layer.Hide();
            }
            using (var f = new Field())
            using (var window = new Layer("Wisp isolated drag test"))
            {
                Point at = new Point(-6150, -6050);
                f.dragTrail.Step(at, 1.5f, 0, true, true, false);
                at.Offset(48, 3);
                f.dragTrail.Step(at, 1.5f, .082, true, false, false);
                if (!TrayApp.ShowField(f, window, .082, at, 1.5f) || !window.Displayed)
                    return 253;
                f.dragTrail.Step(at, 1.5f, .16, false, false, false);
                if (!TrayApp.ShowField(f, window, .16, at, 1.5f) || !window.Displayed)
                    return 254;
                f.dragTrail.Step(at, 1.5f, .495, false, false, false);
                if (!TrayApp.ShowField(f, window, .495, at, 1.5f) || window.Displayed || f.Active)
                    return 255;
                report.Add("Isolated drag with regular trail and click wisps off clears its layer.");
            }
            speed.Sort();
            report.Add(
                string.Format("Drag 510 frames across 5 scale factors. Median {0:0.00} ms, p95 {1:0.00} ms",
                              speed[255], speed[484]));
            report.Add("Passed click jitter, hold, movement, cut on jump, release, alternating subtle " +
                       "modes and cleanup.");
            report.Add("Passed Alt cancel, 3840px rift, Backspace tap/hold/release and layer end times.");
            double prev = 0;
            foreach (int length in new int[] { 3, 10, 37 })
            {
                var c = new Charge();
                for (int step = 0; step < length * 60 + 60; step++)
                    c.Advance(step / 60.0, step < length * 60 && step % 5 == 0 ? 1 : 0);
                double value = c.Spend(length + 1);
                if (value <= prev || c.Spend(length + 1.01) != 0)
                    return 248;
                report.Add(string.Format("{0}s typing + 1s pause gives {1:F2} charge and {2:F2}s release",
                                         length, value, EdgeRenderer.Span(value)));
                prev = value;
            }
            if (prev < .95)
                return 249;
            var stale = new Charge();
            for (int step = 0; step < 780; step++)
                stale.Advance(step / 60.0, step < 350 && step % 5 == 0 ? 1 : 0);
            if (stale.Spend(13) > 0)
                return 250;
            File.WriteAllLines(Path.Combine(folder, "Motion-simulation.txt"), report);
            return 0;
        }
    }
}
