// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace WispDesktop
{
    // Celestial inlay. Pixels outside the hairline and empty intervals remain transparent.
    internal static class Inlay
    {
        internal static void Draw(Graphics g, Rectangle r, float scale, Rectangle[] gaps, bool subtle,
                                  double phase = 0)
        {
            var save = g.Save();
            g.TranslateTransform(r.X, r.Y);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBilinear;
            float w = r.Width / scale;
            g.ScaleTransform(scale, scale);
            Themes.Current.Design.DrawTaskbarLine(g, w, subtle);
            foreach (Rectangle gap in gaps)
            {
                float len = Math.Min(subtle ? 113f : 304f, gap.Width / scale - 12);
                if (len < 26)
                    continue;
                var saved = g.Save();
                g.SetClip(new RectangleF(gap.Left / scale, 0, gap.Width / scale, r.Height / scale),
                          CombineMode.Intersect);
                g.TranslateTransform((gap.Left + gap.Width * .5f) / scale, r.Height * .51f / scale);
                float fit = Math.Min(subtle ? .76f : 1f, r.Height / scale / 36f);
                if (fit < 1)
                    g.ScaleTransform(fit, fit);
                using (var m = new Marks(g))
                    m.Design.DrawTaskbar(m, len, gap.Left + gap.Width * .5f < r.Width * .5f, phase, subtle);
                g.Restore(saved);
            }
            g.Restore(save);
        }
    }

}
