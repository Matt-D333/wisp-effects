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
        // Compare the actual fast path to the private reference surface. There is
        // no screen or input capture. Test both DPI scaling and the paragraph
        // handoff, including a negative desktop origin and a resized buffer.
        static int CheckEdgeFrames(string folder)
        {
            int frames = 0, worst = 0;
            var panels = new Layer[4];
            try
            {
                using (var rim = new EdgeRenderer.Perimeter()) using (var reference =
                                                                       new Layer("Wisp reference"))
                {
                    var sizes = new[] {
                        new { w = 960, h = 540, scale = 1f }, new { w = 1920, h = 1200, scale = 1.5f },
                        new { w = 3840, h = 2160, scale = 1.5f }, new { w = 3073, h = 1791, scale = 1.875f },
                        new { w = 688, h = 972, scale = 1.25f }
                    };
                    foreach (var size in sizes)
                    {
                        var test = new Rectangle(-11000 - size.w, -10240 - size.h, size.w, size.h);
                        float dpi = size.scale;
                        // Cross the old scheduling cut-offs. Resume typing
                        // first on two edges, then on all four.
                        foreach (double power in size.w >= 3000 ? new[] { .52, .64, 1 } : new[] { 1.0 })
                        foreach (double u in new[] { -1.0, 0, .117, .309, .586, .74, .823 })
                        {
                            bool cast = u >= 0;
                            double fresh = u > .7 ? .34 : u > .5 ? .16 : 0;
                            rim.Frame(panels, test, dpi, 2.46, power, .8, false, u, fresh, 5.16, .8);
                            for (int i = 0; i < 4; i++)
                            {
                                if (panels[i] == null || !panels[i].Displayed)
                                    return 371;
                                var baseBand = ChargeDisplay.Band(test, i, dpi);
                                var box = cast ? ChargeDisplay.ReleaseBand(test, i, dpi, power, false) : baseBand;
                                // Keep the real layer at a negative screen origin.
                                // Large GDI+ translations can drop a boundary
                                // column, so draw the reference in local pixels.
                                baseBand.Offset(-box.X, -box.Y);
                                box.Location = Point.Empty;
                                var g = reference.Begin(box);
                                if (cast)
                                    EdgeRenderer.ReleaseEdge(g, box, i, dpi, u, power, false, 2.46, .8);
                                else
                                    EdgeRenderer.Paint(g, box, i, dpi, 2.46, power, .8, false);
                                if (fresh > 0 && ((i & 1) == 0 || fresh >= .17))
                                    EdgeRenderer.Paint(g, baseBand, i, dpi, 5.16, fresh, .8, false);
                                int[] a = panels[i].TestPixels(box.Size), b = reference.TestPixels(box.Size);
                                for (int j = 0; j < a.Length; j++)
                                    if (a[j] != b[j])
                                    {
                                        for (int c = 0; c < 32; c += 8)
                                            worst = Math.Max(
                                                worst, Math.Abs(((a[j] >> c) & 255) - ((b[j] >> c) & 255)));
                                    }
                                frames++;
                            }
                        }
                    }
                }
            }
            finally
            {
                foreach (var e in panels)
                    if (e != null)
                        e.Dispose();
            }
            string report =
                Themes.Current.Id == ThemeId.Magic ? "Perimeter-check.txt" : "Perimeter-" + Themes.Current.Id + ".txt";
            Console.WriteLine("{0} / {1} native edge uploads, max channel difference {2}",
                              Themes.Current.Name, frames, worst);
            File.WriteAllText(Path.Combine(folder, report),
                              frames + " edge comparisons, maximum channel difference " + worst);
            return worst > 1 ? 372 : 0;
        }

        static int TestStarfall(string folder)
        {
            File.WriteAllText(Path.Combine(folder, "Starfall-metrics.txt"), "");
            var k = new CastKey();
            k.Sample(true, false, true);
            if (!k.Take())
                return 141;
            for (int i = 0; i < 25; i++)
            {
                k.Sample(true, false, true);
                if (k.Take())
                    return 142;
            }
            k.Sample(false, false, true);
            k.Sample(true, true, true);
            k.Sample(true, false, true);
            if (k.Take())
                return 143;
            k.Sample(false, false, true);
            k.Sample(true, false, false);
            if (k.Take())
                return 144;
            k.Sample(false, false, true);
            k.Sample(true, false, true);
            k.Sample(false, false, true);
            if (!k.Take() || k.Take())
                return 145;
            var c = new Charge();
            for (int i = 0; i < 50; i++)
                c.Advance(i / 60.0, i % 7 == 0 ? 1 : 0);
            if (c.Spend(.85) > 0)
                return 146;
            for (int i = 50; i < 420; i++)
                c.Advance(i / 60.0, i % 5 == 0 ? 1 : 0);
            double low = c.Spend(7);
            if (low < .16 || low > .43 || c.Spend(7) != 0)
                return 147;
            for (int i = 0; i < 2280; i++)
                c.Advance(8 + i / 60.0, i % 5 == 0 ? 1 : 0);
            if (c.Spend(46.02) < .97 || c.power != 0)
                return 148;
            using (var sheet = new Bitmap(1560, 1320, PixelFormat.Format32bppPArgb)) using (
                var g = Graphics.FromImage(sheet))
            {
                g.Clear(Color.FromArgb(20, 15, 38));
                double[] phases = { 0, .09, .155, .248, .373, .58 };
                for (int i = 0; i < phases.Length; i++)
                {
                    var rect = new Rectangle((i % 2) * 780, (i / 2) * 440, 780, 440);
                    if (i == 3)
                        g.FillRectangle(Brushes.FloralWhite, rect);
                    for (int e = 0; e < 4; e++)
                    {
                        var box = ChargeDisplay.ReleaseBand(rect, e, 1, 1, false);
                        g.SetClip(box);
                        EdgeRenderer.ReleaseEdge(g, box, e, 1, phases[i], 1, false, 3, .8);
                    }
                    g.ResetClip();
                }
                sheet.Save(Path.Combine(folder, "Starfall-proof.png"), ImageFormat.Png);
            }
            // An actual release starts pixel-for-pixel on the live path. Any
            // centre pixels mean a wide layer or a leaking transform has returned.
            using (var b = new Bitmap(640, 400, PixelFormat.Format32bppPArgb)) using (
                var g = Graphics.FromImage(b))
            {
                var area = new Rectangle(0, 0, 640, 400);
                foreach (float s in new[] { 1, 1.25f, 1.5f, 2, 2.25f })
                {
                    foreach (double level in new[] { .18, .55, 1.0 })
                    {
                        foreach (bool subtle in new[] { false, true })
                        {
                            int first = 0, last = 0, peak = 0;
                            foreach (double u in new[] { 0, .05, .105, .17, .38, .62, .89, 1 })
                            {
                                g.Clear(Color.Transparent);
                                for (int e = 0; e < 4; e++)
                                {
                                    var box = ChargeDisplay.ReleaseBand(area, e, s, level, subtle);
                                    EdgeRenderer.ReleaseEdge(g, box, e, s, u, level, subtle, 3.591, .71);
                                }
                                int n = 0;
                                for (int x = 0; x < 640; x += 4)
                                    for (int y = 0; y < 400; y += 4)
                                    {
                                        int opacity = b.GetPixel(x, y).A;
                                        if (opacity != 0 && x > 156 && x < 484 && y > 125 && y < 275)
                                            return 149;
                                        n += opacity;
                                    }
                                if (u == 0)
                                    first = n;
                                peak = Math.Max(peak, n);
                                if ((u <= .38 && n == 0) || (u == 1 && n != 0))
                                    return 150;
                                if (u == .89 && n > first / 10)
                                    return 151;
                                if (u == .62 && level > .9 && n == 0)
                                    return 152;
                                last = n;
                            }
                            if (first == 0 || last != 0)
                                return 153;
                            if (level > .99 && !subtle)
                            {
                                File.AppendAllText(Path.Combine(folder, "Starfall-metrics.txt"),
                                                   String.Format("Scale {0} full cast peak {1:F3}x\n", s,
                                                                 peak / (double)first));
                                if (peak < first * 1.55)
                                    return 355;
                            }
                        }
                    }
                }
                g.Clear(Color.Transparent);
                Rectangle edge = ChargeDisplay.Band(area, 0, 1.5f);
                EdgeRenderer.Paint(g, edge, 0, 1.5f, 3.2, 1, .64, false);
                using (var expected = b.Clone(edge, b.PixelFormat))
                {
                    g.Clear(Color.Transparent);
                    EdgeRenderer.ReleaseEdge(g, edge, 0, 1.5f, 0, 1, false, 3.2, .64);
                    for (int x = 0; x < edge.Width; x++)
                        for (int y = 0; y < edge.Height; y++)
                            if (b.GetPixel(x, y) != expected.GetPixel(x, y))
                                return 154;
                }
            }
            return 0;
        }
    }
}
