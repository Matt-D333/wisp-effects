// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace WispDesktop
{
    // Alt+Tab paints only a narrow strip on the destination display.
    // Backspace shares these palette helpers, never the geometry or layer.
    internal static partial class Starlight
    {
        internal const double RiftTime = .215;

        internal static Rectangle RiftBox(Rectangle screen, float dpi)
        {
            int h = Math.Min(screen.Height, (int)Math.Ceiling(26 * dpi));
            return new Rectangle(screen.Left, screen.Top + (screen.Height - h) / 2, screen.Width, h);
        }

        internal static void Rift(Graphics g, Rectangle strip, float dpi, double u, bool quiet)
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
            if (fade > .005 && reach > 1)
            {
                int n = Math.Min(160, Math.Max(16, (int)(reach / 12)));
                var line = new PointF[n + 1];
                double split = 3.05 * Ease(u / .22) * (1 - Ease((u - .21) / .57));
                using (var p = new Pen(Iris))
                {
                    p.LineJoin = LineJoin.Round;
                    p.StartCap = p.EndCap = LineCap.Round;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        for (int k = -1; k <= 1; k++)
                        {
                            for (int j = 0; j <= n; j++)
                            {
                                double x = reach * j / n, v = x / w;
                                double fall = 1 - v * v;
                                double wave =
                                    1.04 * Math.Sin(x * .016 - 6 * u) + .56 * Math.Sin(x * .057 + 13 * u);
                                double seam = wave * fall + .45 * Math.Sin(4 * v + 6 * u);
                                line[j] = Pt(side * x, seam + k * split * (.26 + .74 * fall) *
                                                                  (.8 + .2 * Math.Sin(20 * v - 6 * u)));
                            }
                            Color tint = k < 0 ? Iris : k > 0 ? Ice : Deep;
                            p.Color = A(tint, fade * (k == 0 ? .16 : .12));
                            p.Width = k == 0 ? 9 : 4;
                            g.DrawLines(p, line);
                            p.Color = A(tint, fade * (k == 0 ? .65 : .73));
                            p.Width = k == 0 ? 1.5f : .8f;
                            g.DrawLines(p, line);
                            if (k != 0)
                            {
                                p.Color = A(k > 0 ? Pearl : Pink, .44 * fade);
                                p.Width = .52f;
                                g.DrawLines(p, line);
                            }
                        }
                        if (!quiet)
                        {
                            for (int j = 0; j < 21; j++)
                            {
                                double x = Frac(j * .618 + side * .11) * w, rate = Frac(j * .717 + .13);
                                if (x > reach)
                                    continue;
                                double strength = fade * Math.Pow(.5 + .5 * Math.Cos(14 * u + 6 * rate), 2);
                                Star(g, side * x, Math.Sin(17 * rate + u * 8) * (split + 1),
                                     1.1 + 1.45 * rate, strength, j % 3 == 0 ? Pink : Ice, .27);
                            }
                            double head = reach * (1 - Ease((u - .39) / .42));
                            Star(g, side * head, .6, 4.4, fade, Ice, .07);
                        }
                    }
                }
                Magic.Glow(g, 0, 0, 9, Iris, .48 * fade);
                Star(g, 0, 0, 5.6, fade, Ice, .12);
            }
            g.Restore(saved);
        }
    }

}
