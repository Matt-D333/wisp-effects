// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace WispDesktop
{
    internal sealed partial class Marks
    {
        // Keep the pitch fractional so the same glyph is legible in both a
        // three-pixel desktop glint and the enlarged Spellbook drawing.
        internal void Symbol(double x, double y, double size, int salt, int rgb, double a)
        {
            if (a < .008 || size <= 0)
                return;
            int code = Glitch.Rune(salt);
            double width = Math.Max(.52, size * .78);
            for (int row = 0; row < 5; row++)
            {
                int mask = (code >> (row * 3)) & 7;
                for (int col = 0; col < 3; col++)
                {
                    if ((mask & (1 << col)) == 0)
                        continue;
                    int last = col;
                    while (last < 2 && (mask & (1 << (last + 1))) != 0)
                        last++;
                    double xx = x + (col - 1) * size, yy = y + (row - 2) * size,
                           end = x + (last - .86) * size;
                    Line(xx + width * .29, yy + width * .53, end + width * .29, yy + width * .53,
                         width * 1.45, 0x003932, .74 * a);
                    Line(xx, yy, end, yy, width, rgb, a);
                    col = last;
                }
            }
        }
    }
}
