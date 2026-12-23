// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).

using System;

namespace WispDesktop
{
    internal static partial class EdgeRenderer
    {
        internal sealed partial class ChargeBand
        {
            int[] foot, tip;

            // Lift the light already on screen away in arcs. Their ends taper
            // before meeting an adjacent strip. Standing charge and the first
            // frame after Enter bypass this pass entirely.
            void Peel(int edge, double scale, double level, double phase, bool quiet, double u,
                      bool desktop, ColourMap tint)
            {
                double open = Ease(u / .070), lift = Ease((u - .012) / .161);
                double power = Ease((level - .12) / .69), drift = Ease((u - .115) / .47);
                double strength = (.29 + .71 * power) * (quiet ? .54 : 1);
                double reach = Math.Min(depth * .265, scale * 45) * strength * (lift * .64 + drift * .36);
                double width = Math.Min(limit * .135, scale * ((edge & 1) == 0 ? 155 : 95) *
                    (.43 + .57 * power) * (.57 + .60 * lift + .41 * drift));
                double sweep = phase * .54 + edge * 2.28;
                double parting = strength * Ease((u - .054) / .199);
                double veil = Math.Min(depth * .14, scale * (2 + strength * (7 + 17 * drift)));
                double soft = Math.Min(depth * .12, scale * (7 + 8 * strength));

                // Removing the bright root early avoids outlining the cut
                // surface of a flame as it leaves the monitor bezel.
                if (foot == null || foot.Length < depth)
                {
                    foot = new int[depth];
                    tip = new int[depth];
                }
                double free = Ease(u / .059);
                for (int j = 0; j < depth; j++)
                {
                    foot[j] = (int)(256.5 - 256 * free * (1 - Ease((j - veil * .15) / veil)));
                    tip[j] = (int)(256.5 - 256 * open * (1 - Ease((depth - j - 1) / soft)));
                }
                int parts = EdgeCanvas.PartCount(limit, desktop && !quiet, level, u);
                Action<int, int> liftColumns = (from, to) => {
                    for (int x = from, first = basePixel + from * step; x < to; x++, first += step)
                    {
                        double s = (x + .5) / scale, distance = Math.Min(x, limit - 1 - x);
                        double curl = 1 - Ease(distance / (1.7 * width));
                        double billow = .5 + .28 * Math.Sin(s * .015 + sweep - u * 5.1)
                                           + .16 * Math.Sin(s * .024 - sweep * 1.6 + u * 3.6)
                                           + .06 * Math.Sin(s * .053 + sweep * 2.5 - u * 5);
                        double offset = reach * (.07 + 1.33 * billow * billow + .86 * curl);
                        double end = 1 - open * (1 - Ease(distance / width));
                        double gap = parting * Ease((.54 + drift * .065 - billow) / .37);
                        int gain = (int)(256 * end * (1 - gap * .88) + .5);
                        Lift(first, offset, gain, tint);
                    }
                };
                if (parts == 1)
                    liftColumns(0, limit);
                else
                    EdgeCanvas.Divide(0, limit, parts, liftColumns);
            }

            // Work from the inside out so a subpixel shift can reuse this
            // band. Interpolate premultiplied colours in two packed lanes.
            void Lift(int first, double offset, int gain, ColourMap tint)
            {
                int whole = (int)offset, part = (int)((offset - whole) * 256 + .5);
                int dest = first + (depth - 1) * jump;
                int source = dest - whole * jump;
                uint a = (uint)px[source];
                if (a != 0 && tint != null)
                    a = tint.Pixel(a);
                for (int d = depth - 1, j = d - whole; j >= 0; d--, j--, dest -= jump)
                {
                    source -= jump;
                    uint b = j == 0 ? 0 : (uint)px[source];
                    if ((a | b) != 0)
                    {
                        if (b != 0 && tint != null)
                            b = tint.Pixel(b);
                        // Opposite rounding on ties keeps x + y at most 256.
                        int weight = (gain * tip[d] + 128) >> 8;
                        uint x = (uint)((weight * (256 - part) * foot[j] + 32768) >> 16);
                        uint y = j == 0 ? 0 : (uint)((weight * part * foot[j - 1] + 32767) >> 16);
                        uint rb = ((a & 0xff00ff) * x + (b & 0xff00ff) * y + 0x800080) >> 8;
                        uint ag = (a >> 8 & 0xff00ff) * x + (b >> 8 & 0xff00ff) * y + 0x800080;
                        px[dest] = (int)((ag & 0xff00ff00) | (rb & 0xff00ff));
                    }
                    else
                        px[dest] = 0;
                    a = b;
                }
                for (int d = 0; d < whole; d++, first += jump)
                    px[first] = 0;
            }
        }
    }
}
