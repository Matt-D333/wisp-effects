// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace WispDesktop
{
    internal sealed partial class InteractionEffects
    {
        // Exercise the same layers and message clock as live use, with no actual
        // shortcut, movement, network, keyboard polling or application launch.
        [DllImport("user32.dll")]
        static extern uint GetGuiResources(IntPtr proc, uint type);

        internal static void VerifyErasing()
        {
            foreach (int key in new[] { 8, 46 })
            {
                bool down = false;
                Func<int, short> keys = code => (short)(down && key == code ? -32768 : 0);
                using (var menu = new ContextMenuStrip())
                using (var interactions = new InteractionEffects(menu, new Preferences(null, null), null, keys))
                using (var rhythm = new Rhythm(on => true, keys))
                {
                    var input = new InputFrame();
                    rhythm.Listen(true);
                    interactions.Collect(ref input);
                    down = true;
                    rhythm.Activity();
                    interactions.Collect(ref input);
                    if (input.commands != Chords.Erase || !input.deleting || rhythm.Take() != 0 ||
                        rhythm.TakeInk() || input.PointerOnly().ErasePulse)
                        throw new InvalidOperationException("Erase key leaked into typing or desktop effects");

                    var cell = new Rectangle(42, 52, 11, 20);
                    var focus = (IntPtr)7;
                    interactions.TrackEdits(focus, 0, input.ErasePulse, input.deleting, true, false);
                    interactions.backoff = 1; // Use only the supplied cell, never a real editor.
                    interactions.Emit(cell, .020);
                    interactions.Collect(ref input);
                    interactions.Emit(cell, .042);
                    if (interactions.LatestLetter != cell || interactions.lastEmission != .020 || input.ErasePulse)
                        throw new InvalidOperationException("A stationary caret replayed one deletion");

                    rhythm.TakeActivity();
                    rhythm.Activity();
                    input.activity = rhythm.TakeActivity();
                    interactions.Collect(ref input);
                    interactions.TrackEdits(focus, .070, input.ErasePulse, input.deleting, true, false);
                    interactions.Emit(cell, .080);
                    if (interactions.lastEmission != .080 || interactions.LatestLetter != cell || rhythm.Take() != 0)
                        throw new InvalidOperationException("A repeated deletion at the same cell was lost");
                    interactions.deletions.Checked = false;
                    interactions.ApplySwitches(ref input);
                    if (input.ErasePulse || input.deleting)
                        throw new InvalidOperationException("A disabled erasure survived the settings change");
                    down = false;
                    rhythm.Activity();
                    if (rhythm.Take() != 0 || rhythm.TakeInk())
                        throw new InvalidOperationException("Releasing an eraser added typing energy");
                }
            }
        }

        internal static int TestPacing(string path)
        {
            using (var menu = new ContextMenuStrip()) using (
                var interactions = new InteractionEffects(
                    menu, new Preferences(null, null),
                    null)) using (var timer = new System.Windows.Forms
                                                  .Timer()) using (var proc = Process.GetCurrentProcess())
            {
                var watch = Stopwatch.StartNew();
                var hub = new Point(-8800, -8100);
                var times = new List<double>();
                var load = new List<double>();
                int failure = 0, gen0 = GC.CollectionCount(0), bolts = 0;
                bool saved = false;
                uint objects = GetGuiResources(proc.Handle, 0);
                double begin = -1, previous = 0;
                timer.Interval = 15;
                timer.Tick += delegate
                {
                    try
                    {
                        double now = watch.Elapsed.TotalSeconds;
                        if (begin < 0)
                            begin = now;
                        double t = now - begin;
                        if (previous > 0)
                            times.Add((t - previous) * 1000);
                        previous = t;
                        if (t < 3.6)
                        {
                            int dir = interactions.scrollMotion.Add(t < 1.8 ? 120 : -120, t);
                            if (dir != 0)
                            {
                                interactions.Cast(GestureKind.Scroll, hub, 1.5f, t, dir);
                                bolts++;
                            }
                            if (!saved && t >= .92)
                            {
                                interactions.Cast(GestureKind.Save, hub, 1.5f, t, 0);
                                saved = true;
                            }
                            if (t == 0)
                                interactions.crystal.Start(GestureKind.CopyHold, hub, 1.5f, t + .2, 0);
                        }
                        bool exists = false;
                        interactions.active = false;
                        foreach (var x in interactions.live)
                        {
                            x.Render(t, false);
                            interactions.active |= x.span != 0;
                            if (x.kind == GestureKind.Save && x.span > 0)
                                exists = true;
                        }
                        if (saved && t > 1.37 && t < .92 + GestureClips.Duration(GestureKind.Save) - .01 && !exists)
                            failure = 211;
                        interactions.crystal.Render(t, false);
                        load.Add((watch.Elapsed.TotalSeconds - now) * 1000);
                        if (t < 4.6)
                            return;
                        if (interactions.Busy || interactions.crystal.panel.Displayed || interactions.live[0].panel.Displayed ||
                            interactions.live[1].panel.Displayed || interactions.live[2].panel.Displayed)
                            failure = 212;
                        timer.Stop();
                        Application.ExitThread();
                    }
                    catch
                    {
                        failure = 213;
                        timer.Stop();
                        Application.ExitThread();
                    }
                };
                timer.Start();
                Application.Run();
                if (times.Count < 3 || load.Count < 3)
                    return 214;
                times.Sort();
                load.Sort();
                int gaps = 0;
                foreach (double gap in times)
                    if (gap > 25)
                        gaps++;
                uint final = GetGuiResources(proc.Handle, 0);
                string report = String.Format(
                    "Sustained wheel test  {0} casts, {1} intervals, {2} over 25 ms\nTimer median {3:F2}, " +
                        "p95 {4:F2}, max {5:F2} ms\nDrawing median {6:F2}, p95 {7:F2}, max {8:F2} ms\nGDI " +
                        "{9} " + "to {10} including pooled layers, Gen0 collections {11}, result {12}",
                    bolts, times.Count, gaps, times[times.Count / 2], times[times.Count * 95 / 100],
                    times[times.Count - 1], load[load.Count / 2], load[load.Count * 95 / 100],
                    load[load.Count - 1], objects, final, GC.CollectionCount(0) - gen0, failure);
                File.WriteAllText(Path.Combine(path, "Everyday-pacing.txt"), report);
                return failure;
            }
        }

        internal static int TestEveryday(string dir)
        {
            using (var menu = new ContextMenuStrip()) using (
                var testInteractions = new InteractionEffects(menu, new Preferences(null, null), null))
            {
                if (testInteractions.Enabled != 63 || !testInteractions.scroll.Checked || !testInteractions.crossDisplays.Checked)
                    return 192;
                testInteractions.copyPaste.PerformClick();
                testInteractions.save.PerformClick();
                if (testInteractions.Enabled != 52)
                    return 193;
                testInteractions.switchApps.PerformClick();
                testInteractions.undo.PerformClick();
                testInteractions.deletions.PerformClick();
                if (testInteractions.Enabled != 0)
                    return 194;
                for (int step = 0; step < 6; step++)
                {
                    int direction = step % 3 == 2 ? 1 : -1;
                    testInteractions.Cast(GestureKind.Scroll, Point.Empty, 1.5f, step, direction);
                    var active = testInteractions.live[0];
                    if (active.kind != GestureKind.Scroll || active.dir != direction ||
                        active.mirror != (direction < 0))
                        return 224;
                    testInteractions.Cast(GestureKind.Scroll, new Point(100, 100), 1.5f, step + .18, -direction);
                    int activeShowers = 0;
                    foreach (var f in testInteractions.live)
                        if (f.kind == GestureKind.Scroll && f.span > 0)
                            activeShowers++;
                    if (activeShowers != 1 || active.dir != -direction ||
                        Math.Abs(active.birth - step - .18) > .0001)
                        return 225;
                    if (active.center != new Point(100, 100) || active.mirror != (direction > 0))
                        return 356;
                }
                testInteractions.Stop();
                testInteractions.chords.Sample(0, false, false);
                testInteractions.chords.Sample(Chords.Switch, true, false);
                if (!testInteractions.chords.Switching)
                    return 251;
                testInteractions.overlays.ShowAppSwitch(
                    new PanelMetric { bounds = new Rectangle(-9900, -9400, 1280, 900), scale = 1 }, 0);
                if (!testInteractions.Busy)
                    return 252;
                testInteractions.active = true;
                testInteractions.Stop();
                if (testInteractions.Busy || testInteractions.chords.Switching || testInteractions.live[0].span != 0)
                    return 195;
            }
            using (var menu = new ContextMenuStrip()) using (
                var interactions = new InteractionEffects(menu, new Preferences(null, null), null))
            {
                var virtualPanel =
                    new PanelMetric { bounds = new Rectangle(-9000, -8900, 1280, 900),
                                      work = new Rectangle(-9000, -8900, 1280, 900), scale = 1.5f };
                var host = interactions.Previews;
                // Verify the exact update path from the typing and Backspace signals.
                // Never poll a physical keyboard or point the test at a real app.
                IntPtr testFocus = new IntPtr(7);
                var glyph = new Rectangle(-5100, -4300, 12, 25);
                interactions.TrackEdits(testFocus, 0, false, false, true, true);
                if (!interactions.writing || interactions.erasingIn != testFocus || !interactions.Busy || !interactions.LatestLetter.IsEmpty)
                    return 292;
                interactions.Emit(glyph, .033);
                if (interactions.LatestLetter.Left != glyph.Left - 12 || interactions.LatestLetter.Bottom != glyph.Bottom)
                    return 293;
                double when = interactions.lastEmission;
                interactions.Emit(glyph, .045);
                if (interactions.lastEmission != when)
                    return 294;
                interactions.TrackEdits(testFocus, .060, true, true, true, false);
                if (interactions.writing || !interactions.LatestLetter.IsEmpty)
                    return 295;
                interactions.Emit(glyph, .093);
                if (interactions.LatestLetter != glyph)
                    return 296;
                interactions.TrackEdits(new IntPtr(8), .10, false, false, true, false);
                if (interactions.Busy || !interactions.LatestLetter.IsEmpty || interactions.overlays.ShowingEdits)
                    return 297;
                interactions.TrackEdits(testFocus, .2, false, false, false, true);
                if (interactions.Busy)
                    return 298;
                interactions.TrackEdits(testFocus, .21, false, false, true, true);
                interactions.TrackEdits(testFocus, .42, false, false, true, false);
                if (interactions.Busy)
                    return 299;
                interactions.Stop();
                var single = (ToolStripMenuItem)host.DropDownItems[host.DropDownItems.Count - 1];
                if (single.DropDownItems.Count != 7)
                    return 203;
                if (!interactions.copyPaste.ShowShortcutKeys ||
                    interactions.copyPaste.ShortcutKeyDisplayString != "Ctrl+C / Ctrl+V" ||
                    interactions.copyPaste.ShortcutKeys != Keys.None || interactions.copyPaste.ToolTipText.Length < 40)
                    return 208;
                var flags = interactions.Enabled;
                for (int i = 0; i < 7; i++)
                {
                    interactions.screen = virtualPanel;
                    single.DropDownItems[i].PerformClick();
                    if (interactions.selected != (i == 0 ? 1 : i + 2) || interactions.Enabled != flags)
                        return 204;
                    interactions.Preview(0);
                    if (interactions.selected != 0)
                        return 205;
                    if (i == 3   ? !interactions.overlays.AppSwitchActive
                        : i == 6 ? !interactions.overlays.ShowingEdits
                                 : interactions.live[0].kind != tour[i == 0 ? 0 : i + 1])
                        throw new InvalidOperationException(
                            "Spell preview did not start the requested effect" + " at index " + i);
                    if (i == 0)
                    {
                        interactions.Preview(1.23);
                        if (interactions.live[0].kind != GestureKind.Paste || interactions.live[0].span == 0 ||
                            interactions.crystal.span != 0)
                            throw new InvalidOperationException("Copy preview did not transition to scatter");
                    }
                    if (interactions.demo != 0)
                        return 207;
                    interactions.Stop();
                }
            }
            Chords c = new Chords();
            for (int key = 1; key < 16; key *= 2)
            {
                c.Sample(key, false, false);
                if (c.Take() != key)
                    return 171;
                c.Sample(key, false, false);
                if (c.Take() != 0)
                    return 172;
                c.Sample(0, false, false);
                c.Sample(key, false, false);
                if (c.Take() != key)
                    return 173;
                c.Clear();
                c.Sample(0, false, false);
            }
            c.Sample(16, true, false);
            c.Sample(0, true, false);
            c.Sample(16, true, false);
            if (c.Take() != 0)
                return 174;
            c.Sample(0, false, false);
            if (c.Take() != 16)
                return 175;
            c.Sample(16, true, false);
            c.Sample(0, true, true);
            c.Sample(0, false, false);
            if (c.Take() != 0)
                return 176;
            c.Sample(3, false, false);
            c.Poll(0);
            if (c.Take() != 0)
                return 177;
            var w = new ScrollMotion();
            if (w.Add(120, 0) != -1 || w.Add(120, .04) != 0 || w.Add(-1, .05) != 1 || w.Add(0, .1) != 0)
                return 178;
            if (w.Add(-120, .41) != 1 || w.Add(-120, .427) != 0 || w.Add(1, .53) != -1)
                return 179;
            w.Reset();
            for (int i = 0; i < 12; i++)
                if (w.Add(i % 2 == 0 ? 1 : -1, i * .61) != (i % 2 == 0 ? -1 : 1))
                    return 180;
            w.Reset();
            int showers = 0;
            for (int i = 0; i < 600; i++)
                if (w.Add(120, i / 60.0) != 0)
                    showers++;
            if (showers != 20)
                return 226;
            w.Reset();
            for (int i = 0; i < 12; i++)
                if (w.Add(-30, 4 + .015 * i) != (i == 0 ? 1 : 0))
                    return 181;
            Point hit;
            int rot;
            var a = new Rectangle(0, 0, 1920, 1200);
            var b = new Rectangle(1920, -90, 2560, 1440);
            var p = new Point(1900, 500);
            var q = new Point(1940, 530);
            if (!Crossing(a, b, p, q, out hit, out rot) || hit != new Point(1920, 515) || rot != 0)
                return 182;
            if (!Crossing(b, a, q, p, out hit, out rot) || hit != new Point(1920, 515) || rot != 2)
                return 183;
            b = new Rectangle(-100, -1080, 1920, 1080);
            p = new Point(500, 10);
            q = new Point(490, -10);
            if (!Crossing(a, b, p, q, out hit, out rot) || hit != new Point(495, 0) || rot != 3)
                return 184;
            if (!Crossing(b, a, q, p, out hit, out rot) || hit != new Point(495, 0) || rot != 1)
                return 185;
            b.Y -= 15;
            if (Crossing(a, b, p, q, out hit, out rot))
                return 186;
            using (var f = new Field())
            {
                f.Stroke(new Point(0, 1), new Point(80, 1), 1, 1, .01, false);
                if (f.UndoTrail(new Point(86, 1), 1, 1.09) < 3 || f.UndoTrail(new Point(86, 1), 1, 1.1) != 0)
                    return 187;
                p = new Point(86, 1);
                if (f.Area(1.12, p, 1).IsEmpty || !f.Area(1.75, p, 1).IsEmpty)
                    return 188;
            }
            using (var art = new GestureClips()) using (
                var shot = new Bitmap(
                    1536, 768, PixelFormat.Format32bppPArgb)) using (var grid = Graphics.FromImage(shot))
            {
                // Proofs use the shipped frames. No desktop capture or synthetic input.
                grid.Clear(Color.FromArgb(11, 10, 24));
                grid.FillRectangle(Brushes.GhostWhite, 0, 384, 1536, 384);
                int count = 0;
                for (int i = 0; i < (int)GestureKind.Click1; i++)
                {
                    var kind = (GestureKind)i;
                    var clip = art.library[i];
                    if (clip.sequence[0].size != 0 || clip.sequence[clip.sequence.Length - 1].size != 0)
                        return 196;
                    using (var cell = new Bitmap(384, 384, PixelFormat.Format32bppPArgb)) using (
                        var cg = Graphics.FromImage(cell))
                    {
                        cg.Clear(Color.Transparent);
                        double u = i == 0 ? .245 : i == 3 ? .43 : i == (int)GestureKind.Scroll ? .48 : .36;
                        art.Proof(cg, new Point(192, 192), kind, u, i == (int)GestureKind.Scroll ? 1 : 0, 1);
                        int active = 0;
                        for (int x = 0; x < 384; x += 2)
                            for (int y = 0; y < 384; y += 2)
                                if (cell.GetPixel(x, y).A > 20)
                                    active++;
                        if (active < 18)
                            return 189;
                        grid.DrawImageUnscaled(cell, 384 * (i % 4), 384 * (i / 4));
                    }
                    for (int k = 0; k < clip.sequence.Length; k++)
                    {
                        var frame = clip.sequence[k];
                        count++;
                        if (frame.size != 0)
                            art.Unpack(clip, frame);
                    }
                }
                // Verify the six click clips as well as the shortcut art.
                for (int i = (int)GestureKind.Click1; i < art.library.Length; i++)
                {
                    var clip = art.library[i];
                    int nonblank = 0;
                    foreach (var frame in clip.sequence)
                    {
                        count++;
                        if (frame.size != 0)
                        {
                            art.Unpack(clip, frame);
                            nonblank++;
                        }
                    }
                    if (nonblank < clip.sequence.Length * .8)
                        return 221;
                    if (clip.sequence[0].size != 0 || clip.sequence[clip.sequence.Length - 1].size != 0)
                        return 222;
                }
                shot.Save(Path.Combine(dir, "Everyday-proof.png"), ImageFormat.Png);
                var stats = new List<string>();
                stats.Add(count + " embedded frames validated");
                using (var slot = new Flash(art, 9))
                {
                    if ((Native.GetWindowLong(slot.panel.Handle, -20) & Layer.flags) != Layer.flags)
                        return 197;
                    double[] samples = new double[(int)GestureKind.Click1 * 24];
                    int n = 0;
                    var watch = Stopwatch.StartNew();
                    for (int i = 0; i < (int)GestureKind.Click1; i++)
                    {
                        slot.Start((GestureKind)i, new Point(-8100, -7900), 1.5f, 10,
                                   i == (int)GestureKind.Scroll ? 1 : 0);
                        for (int k = 0; k < 24; k++)
                        {
                            double begin = watch.Elapsed.TotalMilliseconds;
                            slot.Render(10 + (.07 + .73 * k / 23) * slot.span, false);
                            samples[n++] = watch.Elapsed.TotalMilliseconds - begin;
                            if (!slot.panel.Displayed)
                                return 190;
                        }
                        slot.Render(14, false);
                        if (slot.panel.Displayed)
                            return 191;
                    }
                    watch.Stop();
                    Array.Sort(samples);
                    stats.Add(samples.Length + " composited frames at 150% scale in " +
                              watch.ElapsedMilliseconds + " ms");
                    stats.Add(String.Format("Median {0:F3}, p95 {1:F3}, max {2:F3} ms", samples[n / 2],
                                            samples[n * 95 / 100], samples[n - 1]));
                    foreach (float dpi in new[] { 1f, 1.25f, 1.5f, 2f, 2.25f })
                    {
                        for (int i = 0; i < art.library.Length; i++)
                            for (int j = 0; j < 4; j++)
                            {
                                int d = i == (int)GestureKind.Scroll ? (j % 2 == 0 ? -1 : 1) : j;
                                slot.Start((GestureKind)i, new Point(-8100, -7900), dpi, 10, d,
                                           i == (int)GestureKind.Scroll && j > 1);
                                slot.Render(10 + .34 * slot.span, j % 2 == 0);
                                if (!slot.panel.Displayed)
                                    return 198;
                                slot.Stop();
                                if (slot.panel.Displayed)
                                    return 199;
                            }
                    }
                    stats.Add("All " + (art.library.Length * 20) +
                              " scale, orientation and intensity checks passed");
                    int mismatch = art.CompareOrientations(slot.panel, stats);
                    if (mismatch != 0)
                    {
                        File.WriteAllLines(Path.Combine(dir, "Everyday-simulation.txt"), stats.ToArray());
                        return mismatch;
                    }
                }
                File.WriteAllLines(Path.Combine(dir, "Everyday-simulation.txt"), stats.ToArray());
            }
            return 0;
        }
    }
}
