// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace WispDesktop
{
    internal static partial class Checks
    {
        static int Test()
        {
            Native.Cursor cursor = new Native.Cursor();
            int fullscreen = FocusRules.Verify();
            if (fullscreen != 0)
                return fullscreen;
            bool upper = false;
            if (Rhythm.ModifierEdge(false, ref upper) || !Rhythm.ModifierEdge(true, ref upper) ||
                Rhythm.ModifierEdge(true, ref upper) || !Rhythm.ModifierEdge(false, ref upper))
                return 346;
            int handoff = ChargeDisplay.VerifyHandoff();
            if (handoff != 0)
                return handoff;
            for (int i = 0; i < 120; i++)
            {
                if (!Native.TryPointer(ref cursor))
                    return 10;
            }
            string folder = AppDomain.CurrentDomain.BaseDirectory;
            int edges = CheckEdgeFrames(folder);
            if (edges != 0)
                return edges;
            int motion = CheckMotion(folder);
            if (motion != 0)
                return motion;
            int letters = CheckLetters(folder);
            if (letters != 0)
                return letters;
            int perf = CheckMeter(folder);
            if (perf != 0)
                return perf;

            int decor = TaskInlay.Test(folder);
            if (decor != 0)
                return decor;
            int daily = InteractionEffects.TestEveryday(folder);
            if (daily != 0)
                return daily;
            int release = TestStarfall(folder);
            if (release != 0)
                return release;
            int flow = TestAurora(folder, true);
            if (flow != 0)
                return flow;
            int arc = TestArcana(folder);
            if (arc != 0)
                return arc;
            int rc = CheckButtons();
            if (rc != 0)
                return rc;
            using (var f = new Field()) using (
                var pic = new Bitmap(800, 390,
                                     PixelFormat.Format32bppPArgb)) using (var g = Graphics.FromImage(pic))
            {
                g.Clear(Color.FromArgb(28, 19, 51));
                g.FillRectangle(Brushes.FloralWhite, 0, 195, 800, 195);
                for (int j = 0; j < 2; j++)
                {
                    f.Reset();
                    var pt = new Point(68, 115 + 195 * j);
                    for (int a = 1; a <= 30; a++)
                    {
                        var newPt = new Point(68 + 11 * a, (int)(100 + Math.Sin(.23 * a) * 35) + 195 * j);
                        f.Stroke(pt, newPt, 1.5f, a * .012, .012, false);
                        pt = newPt;
                    }
                    f.Click(new Point(532, 100 + 195 * j), 1.5f, .265, false);
                    f.Click(new Point(695, 100 + 195 * j), 1.5f, .175, false);
                    f.Paint(g, .36);
                    if (f.Area(.36, pt, 1.5f).IsEmpty || !f.Area(1.0, pt, 1.5f).IsEmpty || f.Active)
                        return 2;
                }
                pic.Save(Path.Combine(folder, "Proof.png"), ImageFormat.Png);
                using (var layer = new Layer())
                {
                    if ((Native.GetWindowLong(layer.Handle, -20) & Layer.flags) != Layer.flags)
                        return 3;
                    var q = new Rectangle(-4200, -4200, 256, 190);
                    var gfx = layer.Begin(q);
                    EffectBrush.DrawClick(gfx, -4096, -4100, 1.5f, .15f, false, 0);
                    layer.Present(q);
                    if (!layer.Displayed)
                        return 4;
                    layer.Hide();
                    // Verify an opaque test pixel over a normal window cannot receive a click or focus.
                    // No pointer movement, input injection, screen capture or window content is involved.
                    Rectangle work = Screen.PrimaryScreen.WorkingArea;
                    Point sample = new Point(work.Left + work.Width / 2, work.Top + work.Height / 2);
                    IntPtr behind = Native.WindowFromPoint(sample);
                    IntPtr focused = Native.GetForegroundWindow();
                    var patch = new Rectangle(sample.X - 4, sample.Y - 4, 9, 9);
                    layer.Begin(patch).FillRectangle(Brushes.MediumPurple, patch);
                    layer.Present(patch);
                    if (!layer.Displayed)
                        return 5;
                    IntPtr now = Native.WindowFromPoint(sample);
                    bool activated = (layer.Handle == Native.GetForegroundWindow());
                    layer.Hide();
                    if (now == layer.Handle || activated)
                        return 6;
                    if (behind != now && Native.GetForegroundWindow() == focused)
                        return 7;
                    // Mixed movement and overlapping clicks, using the real composition path off screen.
                    Point lastPt = new Point(-4300, -4300);
                    for (int frame = 0; frame < 190; frame++)
                    {
                        Point current = new Point(-4300 + (int)(150 * Math.Sin(frame * .12)),
                                                  -4300 + (int)(95 * Math.Cos(frame * .18)));
                        if (frame % 20 == 0)
                            f.Click(current, 1.5f, frame / 60.0, false);
                        f.Stroke(lastPt, current, 1.5f, frame / 60.0, 1.0 / 60, false);
                        var rect = f.Area(frame / 60.0, current, 1.5f);
                        if (rect.IsEmpty)
                            return 8;
                        f.Paint(layer.Begin(rect), frame / 60.0);
                        layer.Present(rect);
                        if (!layer.Displayed)
                            return 9;
                        lastPt = current;
                    }
                    layer.Hide();
                }
            }
            return 0;
        }
    }
}
