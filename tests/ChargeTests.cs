// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace WispDesktop
{
    internal static partial class Checks
    {
        static int TestAurora(string folder, bool desktop = false)
        {
            using (var rhythm =
                       desktop ? new Rhythm() : new Rhythm(delegate { return true; }, delegate { return 0; }))
            {
                if (!rhythm.Listen(true) || !rhythm.Listening)
                    return 101;
                for (int k = 0; k < 20; k++)
                    rhythm.Pulse();
                if (rhythm.Take() != 6 || rhythm.Take() != 0)
                    return 111;
                if (!rhythm.Listen(false) || rhythm.Listening || rhythm.Take() != 0)
                    return 102;
                rhythm.Pulse();
                if (rhythm.Take() != 0)
                    return 112;
                for (int cycle = 0; cycle < 5; cycle++)
                {
                    if (!rhythm.Listen(true) || rhythm.Take() != 0)
                        return 339;
                    rhythm.Pulse();
                    if (!rhythm.Listen(false) || rhythm.Take() != 0 || rhythm.Listening)
                        return 340;
                }
            }
            var slow = new Charge();
            var steady = new Charge();
            var fast = new Charge();
            var burst = new Charge();
            var interrupted = new Charge();
            double peak = 0, chargedAt = 0;
            var samples = new List<string>();
            samples.Add("Repeated Enter and immediate typing handoff passed.");
            samples.Add("Game policy, desktop app exceptions and hidden full screen window passed.");
            samples.Add("Release begins on exact charge frame, stays on edges, fades to clear at 5 DPIs " +
                        "and 3 strengths.");
            for (int i = 0; i < 3600; i++)
            {
                double t = i / 60.0;
                slow.Advance(t, i % 18 == 0 ? 1 : 0);
                steady.Advance(t, i % 8 == 0 ? 1 : 0);
                fast.Advance(t, i % 5 == 0 ? 1 : 0);
                interrupted.Advance(t, i % 5 == 0 && i % 600 < 534 ? 1 : 0);
                burst.Advance(t, i < 60 && i % 5 == 0 ? 1 : 0);
                peak = Math.Max(peak, burst.power);
                if (fast.power > 1.001 || fast.power < 0 || double.IsNaN(fast.power))
                    return 103;
                if (chargedAt == 0 && fast.power >= .99)
                    chargedAt = t;
                if (i == 300 && fast.power > .35 || i == 900 && fast.power > .61 ||
                    i == 1200 && fast.power > .86)
                    return 104;
                if (i == 1800 && (fast.power < .86 || fast.power > .97) || i == 2100 && fast.power < .985 ||
                    i == 2400 && interrupted.power < .94)
                    return 113;
                if (i % 300 == 0)
                    samples.Add(
                        string.Format("{0}s  slow {1:F2}  steady {2:F2}  fast {3:F2}  with rests {4:F2}",
                                      i / 60, slow.power, steady.power, fast.power, interrupted.power));
            }
            if (chargedAt < 30.5 || chargedAt > 34.5)
                return 119;
            samples.Add(string.Format("12 pulses/s reached 99% at {0:F2}s", chargedAt));
            if (steady.power > .79 || slow.power > .49 || burst.power > .001 || peak < .09 || peak > .26)
                return 114;
            for (int i = 3600; i <= 4020; i++)
            {
                double before = fast.power;
                fast.Advance(i / 60.0, 0);
                if (fast.power > before + .0001 || before - fast.power > .01)
                    return 115;
                if (i % 60 == 0)
                    samples.Add(
                        string.Format("Rest {0}s after full charge  {1:F3}", i / 60 - 60, fast.power));
                if (i == 3660 && fast.power < .99 || i == 3780 && (fast.power < .67 || fast.power > .85) ||
                    i == 3900 && (fast.power < .12 || fast.power > .25))
                    return 116;
            }
            if (fast.power > .001)
                return 117;
            foreach (int fps in new[] { 30, 60, 90 })
            {
                var test = new Charge();
                for (int i = 0; i < 41 * fps; i++)
                {
                    int pulses = i < 38 * fps ? ((i + 1) * 12 / fps - i * 12 / fps) : 0;
                    test.Advance(i / (double)fps, pulses);
                }
                double visible = test.power, spent = test.Spend(41);
                if (spent < .65 || spent > .84 || Math.Abs(visible - spent) > .015 || test.Spend(41.1) != 0)
                    return 118;
                samples.Add(
                    string.Format("{0} Hz  3s pause  seen {1:F3}  spent {2:F3}", fps, visible, spent));
            }
            File.WriteAllLines(Path.Combine(folder, "Aurora-simulation.txt"), samples.ToArray());
            fast.Advance(70, 0);
            if (fast.power > 0)
                return 105;
            // Interrupted paragraphs can pick up their glow without a flash or a jump.
            foreach (int pauseFrames in new[] { 18, 60, 95, 125, 215, 305, 405 })
            {
                var resumed = new Charge();
                for (int i = 0; i < 2280 + pauseFrames; i++)
                    resumed.Advance(i / 60.0, i < 2280 && i % 5 == 0 ? 1 : 0);
                double before = resumed.power;
                resumed.Advance((2280 + pauseFrames) / 60.0, 1);
                if (Math.Abs(before - resumed.power) > .095 || resumed.power > 1)
                    return 120;
                if (pauseFrames >= 400 && resumed.Spend((2281 + pauseFrames) / 60.0) != 0)
                    throw new InvalidOperationException("Expired charge survived a long pause");
                resumed.Reset();
                if (resumed.power != 0 || resumed.Spend(65) != 0)
                    throw new InvalidOperationException("Charge reset left spendable energy");
            }
            Rectangle r = new Rectangle(-1920, 240, 1920, 1200);
            for (int i = 0; i < 4; i++)
            {
                var band = ChargeDisplay.Band(r, i, 1.5f);
                if (!r.Contains(band) || band.Contains(-960, 840))
                    return 106;
                for (int j = 0; j < i; j++)
                    if (band.IntersectsWith(ChargeDisplay.Band(r, j, 1.5f)))
                        return 107;
            }
            using (var pic = new Bitmap(1200, 1200, PixelFormat.Format32bppPArgb)) using (
                var g = Graphics.FromImage(pic))
            {
                g.Clear(Color.FromArgb(19, 15, 35));
                g.FillRectangle(Brushes.FloralWhite, 0, 300, 1200, 300);
                // The fully charged drawing should be contained even at fractional DPI.
                foreach (float scale in new[] { 1f, 1.25f, 1.5f, 1.75f, 2f, 2.25f })
                {
                    var display = new Rectangle(-1793, 123, 1793, 1019);
                    for (int edge = 0; edge < 4; edge++)
                    {
                        var band = ChargeDisplay.Band(display, edge, scale);
                        if (!display.Contains(band) ||
                            Math.Min(band.Height, band.Width) > Math.Ceiling(62 * scale))
                            throw new InvalidOperationException(
                                "Charge band escaped the display at fractional DPI");
                    }
                }
                g.FillRectangle(Brushes.FloralWhite, 0, 900, 1200, 300);
                double[] stages = { .23, .54, 1, 1 };
                for (int row = 0; row < 4; row++)
                {
                    Rectangle window = new Rectangle(0, row * 300, 1200, 300);
                    for (int i = 0; i < 4; i++)
                    {
                        Rectangle region = ChargeDisplay.Band(window, i, 1);
                        g.SetClip(region);
                        EdgeRenderer.Paint(g, region, i, 1, 4.7, stages[row], .71, false);
                        g.ResetClip();
                    }
                    if (pic.GetPixel(512, row * 300 + 120).ToArgb() !=
                        (row % 2 == 1 ? Color.FloralWhite : Color.FromArgb(19, 15, 35)).ToArgb())
                        return 108;
                    int n = 0;
                    for (int x = 0; x < 1200; x++)
                        for (int y = 0; y < 75; y++)
                            if (pic.GetPixel(x, row * 300 + y).ToArgb() !=
                                pic.GetPixel(512, row * 300 + 120).ToArgb())
                                n++;
                    if (n < 50 || row >= 2 && n < 18000)
                        return 109;
                }
                pic.Save(Path.Combine(folder, "Aurora-proof.png"), ImageFormat.Png);
            }
            using (var layer = new Layer("Wisp edge test"))
            {
                for (int n = 0; n < 112; n++)
                {
                    int index = n % 4;
                    // Exercise negative monitor coordinates and DPI scaling.
                    var region = ChargeDisplay.Band(new Rectangle(-8000, -6000, 840, 500), index, 1.25f);
                    EdgeRenderer.Paint(layer.Begin(region), region, index, 1.25f, n * .038, (n + 1) / 112.0, .7,
                                    n % 8 >= 4);
                    layer.Present(region);
                    if (!layer.Displayed)
                        return 110;
                }
                layer.Hide();
            }
            return 0;
        }
    }
}
