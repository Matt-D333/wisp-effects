// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace WispDesktop
{
    internal sealed partial class MagicDesign
    {
        internal override bool HoldLastFrame { get { return false; } }
        internal override VectorDesign Vectors { get { return null; } }

        internal override void DrawChargeBand(EdgeRenderer.ChargeBand flow, Graphics g, Rectangle band, int edge,
                                    float scale, double t, double level, double beat, bool subtle, double release)
        {
            bool horizontal = (edge & 1) == 0;
            double start = EdgeCanvas.Smooth(level / .082);
            double show = (subtle ? .58 : 1) * start;
            if (!horizontal)
                show *= EdgeCanvas.Smooth((level - .16) / .36);
            if (show < .01)
            {
                if (g == null)
                    flow.Prepare(band.Width, band.Height, edge, false);
                return;
            }
            float width = (horizontal ? band.Width : band.Height) / scale;
            double half = width * .5, power = EdgeCanvas.Smooth((level - .04) / .94);
            double reach = EdgeCanvas.Smooth((level - .045) / .63);
            double extent = Math.Min(half, 96) + (half - Math.Min(half, 96)) * reach;
            double bright = show * (.49 + .51 * level) * (.95 + .05 * beat);
            double summit = EdgeCanvas.Smooth((level - .51) / .31);
            double lift = subtle ? 0 : EdgeCanvas.Smooth((level - .62) / .29);
            double peak = subtle ? 0 : EdgeCanvas.Smooth((level - .825) / .175);
            double clock = t + edge * 1.62;
            flow.Flow(Tint, g, band, edge, scale, level, clock, show, bright, half, extent, power, summit, lift,
                      peak, beat, subtle, release);
        }

    }
}
