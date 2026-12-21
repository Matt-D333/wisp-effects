// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;

namespace WispDesktop
{
    internal sealed partial class Marks
    {
        internal void Badge(double length, double t, bool subtle)
        {
            double reach = length * .48;
            double a = subtle ? .47 : .86;
            if (Style == ThemeId.Kaleidoscope)
            {
                Kaleidoscope.Badge(this, reach, t, a);
                return;
            }
            if (Style == ThemeId.Warlord)
            {
                Warlord.Inlay(this, reach, t, a, subtle);
            }
            else if (Style == ThemeId.Glitch)
            {
                Glitch.Inlay(this, reach, t, a, subtle);
            }
            else
            {
                Blossom.Inlay(this, reach, t, a, subtle);
            }
        }

        internal void PanelMark()
        {
            if (Style == ThemeId.Kaleidoscope)
            {
                Kaleidoscope.Panel(this);
                return;
            }
            if (Style == ThemeId.Warlord)
            {
                Warlord.Screen(this);
            }
            else if (Style == ThemeId.Glitch)
            {
                Glitch.Screen(this);
            }
            else
            {
                Blossom.Screen(this);
            }
        }
    }
}
