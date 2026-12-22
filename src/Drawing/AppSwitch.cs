// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace WispDesktop
{
    // Alt+Tab paints only a narrow strip on the destination display.
    internal static partial class EdgeRenderer
    {
        internal const double AppSwitchDuration = .215;

        internal static Rectangle AppSwitchBounds(Rectangle screen, float dpi)
        {
            int h = Math.Min(screen.Height, (int)Math.Ceiling(26 * dpi));
            return new Rectangle(screen.Left, screen.Top + (screen.Height - h) / 2, screen.Width, h);
        }

        internal static void DrawAppSwitch(Graphics g, Rectangle strip, float dpi, double u, bool quiet)
        {
            if (u < 0 || u >= 1)
                return;
            var saved = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TranslateTransform(strip.X + strip.Width * .5f, strip.Y + strip.Height * .5f);
            g.ScaleTransform(dpi, dpi);
            double w = strip.Width * .5 / dpi;
            double reach = (1 - Math.Pow(1 - Clamp(u / .34), 3.3)) * (w + .5);
            double fade = Ease(u / .126) * (1 - Ease((u - .28) / .72)) * (quiet ? .38 : .76);
            if (fade >= .002 && reach > 1)
                using (var m = new Marks(g)) m.Design.DrawAppSwitch(m, w, reach, u, fade, quiet);
            g.Restore(saved);
        }
    }
}
