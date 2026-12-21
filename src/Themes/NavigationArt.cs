// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;

namespace WispDesktop
{
    internal sealed partial class Marks
    {
        // All themes share the head position, life and reach. Only the
        // material changes. Nothing here knows which key caused movement.
        internal void Follow(PointF from, PointF to, double t, double amount, float s, bool page, bool quiet)
        {
            double dx = to.X - from.X, dy = to.Y - from.Y;
            double distance = Math.Max(.001, Math.Sqrt(dx * dx + dy * dy));
            double headX = from.X + dx * t, headY = from.Y + dy * t;
            double tail = Math.Min(distance * t, s * (quiet ? 5 : page ? 104 : 32));
            double angle = Math.Atan2(dy, dx);
            double nx = dx / distance, ny = dy / distance;
            if (Style == ThemeId.Kaleidoscope)
            {
                Kaleidoscope.Follow(this, headX, headY, nx, ny, tail, s, t, amount, page, quiet);
                return;
            }
            int line = Style == ThemeId.Magic     ? 0xA588FF
                       : Style == ThemeId.Warlord ? 0xFF650E
                       : Style == ThemeId.Glitch  ? 0x00E6A0
                                                  : 0xEE93A9;
            int tip = Style == ThemeId.Magic     ? 0xFFE6AD
                      : Style == ThemeId.Warlord ? 0xFFF1A2
                      : Style == ThemeId.Glitch  ? 0xABFFEB
                                                 : 0xFFF2DC;
            double a = amount * (page ? .74 : 1);
            double x = headX, y = headY;
            int count = page ? 20 : 10;
            for (int k = 1; k <= count && tail > .3; k++)
            {
                double v = k / (double)count;
                double arc = Math.Sin(v * Math.PI) * s;
                double bend = Style == ThemeId.Magic     ? arc * (page ? 2 : 1.25)
                              : Style == ThemeId.Blossom ? arc * Math.Cos(v * 4) * 2.4
                              : Style == ThemeId.Glitch  ? 0
                                                         : arc * (Rand(k + 17) - .5) * 1.6;
                double xx = headX - nx * tail * v - ny * bend;
                double yy = headY - ny * tail * v + nx * bend;
                double fade = a * (1 - v);
                if (Style == ThemeId.Glitch)
                {
                    Glitch.Follow(this, x, y, xx, yy, nx, ny, s, fade, k, page);
                }
                else if (Style == ThemeId.Warlord)
                {
                    Warlord.Follow(this, x, y, xx, yy, nx, ny, s, fade, k, page);
                }
                else
                {
                    Line(x, y, xx, yy, 2.8 * s, line, fade * .30);
                    Line(x, y, xx, yy, .86 * s, k < 4 ? tip : line, fade);
                    if (Style == ThemeId.Blossom)
                        Line(x + .31 * s, y + .43 * s, xx + .31 * s, yy + .43 * s, 1.06 * s, 0xB94E73,
                             .57 * fade);
                    if (Style == ThemeId.Blossom && k % (page ? 5 : 4) == 1)
                    {
                        double h = (k % 2 == 0 ? -1 : 1) * s * 2.2;
                        Point(xx + ny * h, yy - nx * h, .83 * s, 0xBA4A61, fade * .91);
                        Point(xx + ny * h, yy - nx * h - .34 * s, .57 * s, 0xFFDF80, fade);
                    }
                    if (Style == ThemeId.Magic && k % 4 == 2)
                        Point(xx + ny * 3 * s, yy - nx * 3 * s, .77 * s, tip, fade);
                }
                x = xx;
                y = yy;
            }
            Light(headX, headY, 7.4 * s, line, a * .75);
            if (Style == ThemeId.Glitch)
            {
                Glitch.Probe(this, headX, headY, nx, ny, s, a);
            }
            else if (Style == ThemeId.Warlord)
            {
                Warlord.Probe(this, headX, headY, angle, t, s, a);
            }
            else if (Style == ThemeId.Blossom)
            {
                Blossom.Probe(this, headX, headY, angle, t, s, a);
            }
            else
            {
                Line(headX, headY - 3.9 * s, headX, headY + 3.9 * s, .88 * s, tip, a);
                Line(headX - 2.2 * s, headY, headX + 2.2 * s, headY, .88 * s, tip, a);
                Point(headX, headY, 1.13 * s, 0xFFFCF0, a);
            }
        }
    }
}
