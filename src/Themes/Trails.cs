// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;

namespace WispDesktop
{
    internal sealed partial class Marks
    {
        internal void Wake(double x, double y, double ox, double oy, double s, int kind, double u, bool quiet)
        {
            double a = (quiet ? .42 : .81) * Smooth((u + .02) / .17) * (1 - Smooth((u - .23) / .77));
            if (a >= .007)
                Design.Vectors.DrawPointerTrail(this, x, y, ox, oy, s, kind, u, a);
        }
    }
}
