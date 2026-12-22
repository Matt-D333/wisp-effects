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
        static int CheckLetters(string folder)
        {
            var log = new List<string>();
            var info = TrayApp.BookLink(folder);
            if (info.FileName != Path.Combine(folder, "Spellbook.html") || !info.UseShellExecute)
                return 261;
            var dust = new LetterEffects();
            if (!dust.Area(0).IsEmpty || dust.Active)
                return 262;
            var cell = LetterEffects.Cell(new Point(-201, 8), 22, 1, 1.5f);
            if (cell.Location != new Point(-201, -3) || cell.Width != 11)
                return 263;
            dust.Break(cell, 0, true);
            if (!dust.Area(.03).Contains(cell) || !dust.Area(.23).IsEmpty || dust.Active)
                return 264;
            dust.Break(cell, .25);
            cell.Offset(14, 0);
            dust.Break(cell, .31);
            if (!dust.Area(.34).Contains(cell) || !dust.Area(.68).IsEmpty || dust.Active)
                return 265;
            dust.Break(cell, .70);
            cell.Offset(2400, -1600);
            dust.Break(cell, .78, true);
            var area = dust.Area(.79);
            if (area.Width > 155 || area.Height > 155 || !area.Contains(cell))
                return 266;
            dust.Clear();
            using (var plate = new Bitmap(900, 340, PixelFormat.Format32bppPArgb)) using (
                var g = Graphics.FromImage(
                    plate)) using (var face = new Font("Consolas", 39, FontStyle.Regular,
                                                       GraphicsUnit.Pixel)) using (var sf = new StringFormat {
                Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center
            })
            {
                g.Clear(Color.FromArgb(19, 13, 35));
                g.FillRectangle(Brushes.WhiteSmoke, 0, 170, 900, 170);
                for (int row = 0; row < 2; row++)
                    for (int col = 0; col < 3; col++)
                    {
                        int left = col * 300 + 44, y = 98 + 170 * row;
                        string text = col == 0 ? "Aurora" : col == 1 ? "Starlig" : "Sta";
                        var ink = row == 0 ? Brushes.AntiqueWhite : Brushes.MidnightBlue;
                        for (int i = 0; i < text.Length; i++)
                            g.DrawString(text[i].ToString(), face, ink, new PointF(left + i * 22 + 11, y),
                                         sf);
                        int x = left + 22 * text.Length;
                        g.FillRectangle(ink, x, y - 20, 2, 40);
                        dust.Clear();
                        if (col == 0)
                        {
                            for (int a = 2; a >= 0; a--)
                                dust.Break(new Rectangle(x - (1 + a) * 22, y - 23, 22, 46), -.052 * a, true);
                        }
                        else
                        {
                            for (int a = (col == 1 ? 0 : 3); a >= 0; a--)
                                dust.Break(new Rectangle(x + a * 22, y - 23, 22, 46), -.053 * a, false);
                        }
                        dust.Paint(g, col == 0 ? .042 : col == 1 ? .072 : .096, false);
                    }
                plate.Save(Path.Combine(folder, "Letter-proof.png"), ImageFormat.Png);
            }
            var timings = new List<double>();
            var watch = new Stopwatch();
            using (var layer = new Layer("Wisp synthetic edit test"))
            {
                for (int i = 0; i < 5; i++)
                {
                    float scale = 1 + i * .25f;
                    dust.Clear();
                    for (int j = 0; j < 160; j++)
                    {
                        bool ink = j < 80;
                        double now = j / 60.0;
                        watch.Restart();
                        if (j % 3 == 0)
                        {
                            int px = -5900 + (int)((ink ? j : 160 - j) / 3 * (11 * scale));
                            dust.Break(LetterEffects.Cell(new Point(px, -5800), (int)(22 * scale), 1, scale),
                                       now, ink);
                        }
                        var box = dust.Area(now);
                        if (box.IsEmpty || box.Width > 480 || box.Height > 300)
                            return 267;
                        dust.Paint(layer.Begin(box), now, i % 2 == 1);
                        layer.Present(box);
                        if (!layer.Displayed)
                            return 268;
                        timings.Add(watch.Elapsed.TotalMilliseconds);
                        if (j % 22 == 0)
                        {
                            int[] pixels = layer.TestPixels(box.Size);
                            bool visible = false;
                            foreach (int p in pixels)
                                if ((p & unchecked((int)0xff000000)) != 0)
                                {
                                    visible = true;
                                    break;
                                }
                            if (!visible)
                                return 269;
                        }
                    }
                    layer.Hide();
                    if (!dust.Area(3.2).IsEmpty || dust.Active)
                        return 270;
                }
            }
            timings.Sort();
            log.Add(string.Format("800 frames, 20 edits per second, scales 100 to 200 percent. Drawing and " +
                                      "layer update median {0:F3} ms, p95 {1:F3} ms.",
                                  timings[400], timings[759]));
            log.Add("Synthetic positions only. No user input. Includes deletion and insertion, negative " +
                    "coordinates, jumps, fades, separate modes, bounds and link target.");
            var trail = new DragTrail();
            for (int j = 0; j < 25; j++)
                trail.Step(new Point(10 + j * 13, 220 - j * 3), 1, j / 60.0, true, j == 0, false);
            var bb = trail.Bounds(.401);
            if (!bb.Contains(23, 217) || !bb.Contains(313, 150))
                return 271;
            for (int j = 25; j < 60; j++)
                trail.Step(new Point(322, 148), 1, j / 60.0, true, false, false);
            if (!trail.Bounds(1).IsEmpty || !trail.Pulling)
                return 272;
            trail.Step(new Point(346, 165), 1, 1.01, true, false, false);
            if (trail.Bounds(1.01).IsEmpty || trail.Bounds(1.01).Width > 100)
                return 273;
            trail.Step(new Point(346, 165), 1, 1.02, false, false, false);
            if (trail.Bounds(1.12).IsEmpty || !trail.Bounds(1.4).IsEmpty)
                return 274;
            log.Add("Drag ribbon follows sampled path, clears on a stationary hold, resumes locally and " +
                    "fades after release.");
            File.WriteAllLines(Path.Combine(folder, "Letter-simulation.txt"), log);
            return 0;
        }
    }
}
