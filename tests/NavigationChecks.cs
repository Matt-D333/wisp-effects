// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.IO;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace WispDesktop
{
    internal static class NavigationChecks
    {
        internal static void Require(bool pass, string detail)
        {
            if (!pass)
                throw new InvalidOperationException("Navigation / " + detail);
        }

        static void TestPage(Theme theme, string folder)
        {
            Themes.Use(theme.Id);
            using (var n = new NavigationPractice { Size = new Size(870, 330) })
            {
                int start = n.Position;
                var word = new NavigationStep(39, true, true);
                n.Navigate(word, 0);
                Require(n.Position > start + 1 && n.Selected == n.Position - start, "select word");
                n.Navigate(new NavigationStep(37, false, true), .02);
                Require(n.Selected > 0 && n.Rows().Length == 1, "retreat a cell");
                n.Navigate(new NavigationStep(40, true, true), .05);
                Require(n.Rows().Length > 0 && n.Selected > 1 && n.Animating(.10), "extend down");
                n.Navigate(new NavigationStep(38, true, true), .14);
                Require(n.Position < start && n.Rows().Length == 1, "retreat through anchor");
                n.Navigate(new NavigationStep(35, true, true), .25);
                Require(n.Rows().Length == 3, "to bottom");
                using (var one = new Bitmap(n.Width, n.Height))
                using (var two = new Bitmap(n.Width, n.Height))
                {
                    using (var g = Graphics.FromImage(one)) n.PaintAt(g, 1.25);
                    using (var g = Graphics.FromImage(two)) n.PaintAt(g, 59);
                    Require(!n.Animating(1.25), "outline must settle");
                    for (int y = 0; y < n.Height; y += 2)
                        for (int x = 0; x < n.Width; x += 2)
                            if (one.GetPixel(x, y) != two.GetPixel(x, y))
                                throw new Exception("shimmer still moving");
                    one.Save(Path.Combine(folder, "Outline-" + theme.Id + ".png"), ImageFormat.Png);
                }
                n.Navigate(new NavigationStep(36, true, false), 60);
                Require(n.Position == 0 && n.Selected == 0, "Ctrl+Home");
                n.SelectPoint(n.Cell(start).Location, false, 61);
                n.SelectPoint(n.Cell(start + 6).Location, true, 61.1);
                Require(n.Selected == 6, "drag selection");
                n.Navigate(new NavigationStep(33, false, false), 62);
                Require(n.Sheet == 0 && n.Selected == 0, "turn up clears");
                n.Navigate(new NavigationStep(34, false, false), 62.2);
                Require(n.Sheet == 1, "turn down");
                n.Stop();
                Require(!n.Animating(62.3) && n.Rows().Length == 0, "stop");
            }
        }

        static int Coverage(NavigationMotion motion, double at, int mode)
        {
            using (var b = new Bitmap(124, 44))
            {
                using (var g = Graphics.FromImage(b)) motion.Paint(g, at, 1, mode);
                int area = 0;
                var bounds = motion.Clip(1, new Rectangle(0, 0, b.Width, b.Height));
                for (int y = 0; y < b.Height; y++)
                    for (int x = 0; x < b.Width; x++)
                    {
                        int alpha = b.GetPixel(x, y).A;
                        if (alpha > 0)
                            Require(bounds.Contains(x, y), "landing outside stroke clip");
                        area += alpha;
                    }
                return area;
            }
        }

        static void CheckLanding()
        {
            var m = new NavigationMotion();
            var start = new Point(22, 22);
            m.Travel(start, new Point(32, 22), new NavigationStep(39, false, false), 0, 1);
            int peak = Coverage(m, .115, 1);
            Require(peak > Coverage(m, .115, 0) * 2, "tap should read more clearly than Whisper");
            Require(peak < Coverage(m, .115, 2), "Unleashed should carry more light");
            Require(Coverage(m, .21, 1) < peak / 3 && Coverage(m, .24, 1) == 0, "tap fade");
            m.Travel(new Point(82, 22), start, new NavigationStep(37, true, false), 1, 1);
            Require(Coverage(m, 1.16, 1) > peak && Coverage(m, 1.25, 1) > 0 &&
                    Coverage(m, 1.33, 1) == 0, "word movement needs a stronger, longer landing");
            m.Clear();
            Require(Coverage(m, 1.16, 2) == 0, "cancelled motion");
        }

        static int Trace(Theme theme, bool page)
        {
            Themes.Use(theme.Id);
            var m = new NavigationMotion();
            var rect = new Rectangle(0, 0, 1000, 450);
            if (page)
                m.Flip(rect, false, 1, 1);
            else
            {
                m.Travel(new Point(161, 120), new Point(212, 120), new NavigationStep(39, true, false), 1, 1);
                m.Travel(new Point(212, 120), new Point(220, 120), new NavigationStep(39, false, false),
                         1.023, 1);
            }
            Require(m.Active(1.05) && m.Active(1.22) && !m.Active(1.26), "stroke lifetime");
            var clip = m.Clip(1, rect);
            Require(page ? clip.Left > 970 : clip.Width <= 58, "oversized footprint");
            int count = 0, hash = 13;
            using (var b = new Bitmap(rect.Width, rect.Height))
            {
                using (var g = Graphics.FromImage(b)) m.Paint(g, 1.083, 1, 1);
                for (int y = 0; y < b.Height; y++)
                    for (int x = 0; x < b.Width; x++)
                    {
                        var c = b.GetPixel(x, y);
                        if (c.A == 0)
                            continue;
                        Require(clip.Contains(x, y), "ink outside measured bounds");
                        count++;
                        hash = unchecked(hash * 31 + c.ToArgb());
                    }
            }
            Require(count > 8, "empty motion");
            return hash;
        }

        internal static void Run(string folder)
        {
            TerminalNavigationChecks.Run();
            var arrows = new System.Collections.Generic.HashSet<int>();
            var turns = new System.Collections.Generic.HashSet<int>();
            try
            {
                foreach (var theme in Themes.All)
                {
                    TestPage(theme, folder);
                    CheckLanding();
                    arrows.Add(Trace(theme, false));
                    turns.Add(Trace(theme, true));
                }
                Require(arrows.Count == Themes.All.Length && turns.Count == Themes.All.Length, "theme-specific strokes");
                Console.WriteLine("Navigation: {0} views, {1} distinct motions, keyboard and mouse " +
                                  "selection, rest and dismissal OK", arrows.Count, arrows.Count + turns.Count);
            }
            finally
            {
                Themes.Use(ThemeId.Magic);
            }
        }
    }
}
