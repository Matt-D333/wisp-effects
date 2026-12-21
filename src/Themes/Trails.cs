// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;

namespace WispDesktop
{
    internal sealed partial class Marks
    {
        internal void Switch(double half, double reach, double u, double fade)
        {
            if (fade < .002 || reach <= 1)
                return;
            if (Style == ThemeId.Kaleidoscope)
            {
                Kaleidoscope.Switch(this, reach, u, fade);
                return;
            }
            if (Style == ThemeId.Glitch)
            {
                Glitch.Seam(this, half, reach, u, fade);
                return;
            }
            if (Style == ThemeId.Blossom)
            {
                Blossom.Breeze(this, half, reach, u, fade);
                return;
            }
            Warlord.Front(this, half, reach, u, fade);
        }

        internal void Select(Rectangle[] boxes, double age, double amount, float scale, bool reverse)
        {
            for (int i = 0; i < boxes.Length; i++)
            {
                Rectangle b = boxes[i];
                if (b.Width <= 1 || b.Height <= 1)
                    continue;
                double alpha = amount * (i == 0 ? 1 : .77);
                double s = SelectionLight.AccentScale(b.Height, scale);
                if (Style == ThemeId.Kaleidoscope)
                {
                    Kaleidoscope.Select(this, b, i, age, s, reverse, alpha);
                    continue;
                }
                int sign = reverse ? -1 : 1;
                double blend = .5 - .5 * Math.Cos(2.35 * age + i * .34);
                double k = b.Left + blend * b.Width;
                if (Style == ThemeId.Glitch)
                {
                    Glitch.Select(this, b, k, alpha, s, sign, i == 0);
                }
                else if (Style == ThemeId.Blossom)
                {
                    Blossom.Select(this, b, k, age, alpha, s, sign, i == 0);
                }
                else
                {
                    Warlord.Select(this, b, k, alpha, s, sign, i == 0);
                }
            }
        }

        internal void Wake(double x, double y, double ox, double oy, double s, int kind, double u, bool quiet)
        {
            double a = (quiet ? .42 : .81) * Smooth((u + .02) / .17) * (1 - Smooth((u - .23) / .77));
            if (a < .007)
                return;
            if (Style == ThemeId.Kaleidoscope)
            {
                Kaleidoscope.Wake(this, x, y, s, kind, u, a);
                return;
            }
            if (Style == ThemeId.Glitch)
            {
                Glitch.Wake(this, x, y, ox, oy, s, kind, u, a);
            }
            else if (Style == ThemeId.Blossom)
            {
                Blossom.Wake(this, x, y, ox, oy, s, kind, u, a);
            }
            else
            {
                Warlord.Wake(this, x, y, ox, oy, s, kind, u, a);
            }
        }

        internal void Ribbon(PointF p, PointF q, double s, double d, double age, double a, bool accent,
                             bool up)
        {
            if (Style == ThemeId.Kaleidoscope)
            {
                Kaleidoscope.Ribbon(this, p, q, s, d, age, a, accent, up);
                return;
            }
            if (Style == ThemeId.Glitch)
            {
                Glitch.Ribbon(this, p, q, s, d, age, a, accent, up);
            }
            else if (Style == ThemeId.Blossom)
            {
                Blossom.Sprig(this, p, q, s, d, age, a, accent, up);
            }
            else
            {
                Warlord.Trail(this, p, q, s, d, age, a, accent, up);
            }
        }
    }
}
