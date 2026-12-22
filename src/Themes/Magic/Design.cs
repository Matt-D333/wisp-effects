// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;

namespace WispDesktop
{
    internal sealed partial class MagicDesign : ThemeDesign
    {
        static readonly string[] Names = { "Starfall",         "Letter magic", "Arcane transfer",
                                                    "Time reversal",    "Golden seal",  "Dimension rift",
                                                    "Click wisps",      "Drag threads", "Selection shimmer",
                                                    "Scroll lightning", "Portals",      "Celestial taskbar",
                                                    "Stardust and HUD" };
        static readonly string[] Notes = {
            "Light gathers at the edges as you type. Enter spends the charge in one cast.",
            "Letters glint as you type and dissolve as you erase, where the app shares the caret.",
            "Copy gathers the light and paste lets it go. Wisp never reads the clipboard.",
            "A violet dial unwinds. The last few sparks retrace their path.",
            "A mark of gold and violet. Check the app itself to confirm the save.",
            "A brief seam opens on arrival. Your typing charge fades at its usual pace.",
            "Six fine brushstrokes in violet, gold and ice. Turn off variation for just the quill.",
            "A silk ribbon follows each bend. Hold the pointer still and it fades.",
            "A fine border lingers on the selection when the app shares its shape.",
            "Thin forks follow the direction of a scroll. Trackpad support varies by device.",
            "A pair of portals lights up the join between two extended displays.",
            "Gold and violet thread through the gaps between Windows icons.",
            "The tray can show a performance panel. All readings in this preview are fictional."
        };

        internal override Theme Describe()
        {
            return new Theme(this, ThemeId.Magic, "Aurora", "Magic", "Gather starlight.", "Starfall", 0xF1CF91, 0xF9F6FF,
                             0x1D1734, Names, Notes);
        }

        internal override void Practice(Marks m, int i, double x, double y, double s, double t, bool light)
        {
            float radius = (float)((i % 4 == 0 ? 6.1 : 3.6 + t) * s);
            if (!light)
            {
                Magic.Twinkle(m.Target, (float)x, (float)y, radius, 1, i % 4 != 2, true, (int)(28 * t - 15));
                return;
            }
            int hue = i % 4 == 2 ? 0x63449C : 0xA05713;
            m.Light(x, y, 1.92 * radius, hue, .46);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                double edge = sign * radius;
                m.Facet(x, y - .51 * edge, x, y + .51 * edge, x + 1.27 * edge, y, hue, 1);
                m.Facet(x - .4 * edge, y, x + .4 * edge, y, x, y + 1.63 * edge, hue, 1);
            }
            m.Point(x, y, .24 * radius, 0xFFF4CF, 1);
        }

        internal override void Switch(Marks m, double half, double reach, double u, double a, bool quiet)
        {
            Starlight.MagicSeam(m.Target, half, reach, u, a, quiet);
        }

        internal override bool OrnatePanel { get { return true; } }
        internal override Color PreviewCaret { get { return Color.FromArgb(145, 192, 150, 255); } }
        internal override string FirstLine { get { return "Between two stars"; } }
        internal override string SecondLine { get { return "a little light is left."; } }

        internal override Color PreviewSelection(double fade)
        {
            return Color.FromArgb((int)(fade * 148), 78, 62, 153);
        }

        internal override void Panel(Marks m)
        {
            Magic.Glow(m.Target, 20, 19, 13, Color.FromArgb(119, 67, 242), .66);
            Magic.Twinkle(m.Target, 20, 19, 5, 1, true, true, 3);
        }

        internal override Rectangle PreviewBounds(int scene)
        {
            if (scene == 11)
                return SpellScenes.Frame(380, 464);
            if (scene == 12)
                return SpellScenes.Frame(580, 628, -24);
            return Rectangle.Empty;
        }

        internal override void Follow(Marks m, double x, double y, double nx, double ny, double tail,
                                      double s, double t, double amount, bool page, bool quiet)
        {
            const int line = 0xA588FF, tip = 0xFFE6AD;
            double a = amount * (page ? .74 : 1);
            var p = new StrokePath(x, y, nx, ny, tail, page);
            while (p.Next())
            {
                double arc = Math.Sin(p.U * Math.PI) * s;
                p.Bend(arc * (page ? 2 : 1.25));
                double fade = a * (1 - p.U);
                m.Line(p.FromX, p.FromY, p.X, p.Y, 2.8 * s, line, fade * .30);
                m.Line(p.FromX, p.FromY, p.X, p.Y, .86 * s, p.Index < 4 ? tip : line, fade);
                if (p.Index % 4 == 2)
                    m.Point(p.X + ny * 3 * s, p.Y - nx * 3 * s, .77 * s, tip, fade);
            }
            m.Light(x, y, 7.4 * s, line, a * .75);
            m.Line(x, y - 3.9 * s, x, y + 3.9 * s, .88 * s, tip, a);
            m.Line(x - 2.2 * s, y, x + 2.2 * s, y, .88 * s, tip, a);
            m.Point(x, y, 1.13 * s, 0xFFFCF0, a);
        }
    }
}
