// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;

namespace WispDesktop
{
    internal sealed partial class KaleidoscopeDesign : VectorDesign
    {
        internal override Theme Describe()
        {
            return new Theme(this,
                ThemeId.Kaleidoscope, "Prisms", "Kaleidoscope", "Fold the spectrum.", "Inside out", 0x65F9E7, 0xFFF7FD,
                0x110B29,
                new[] { "Inside out", "Prism ink", "Refraction", "Time fold", "Infinity knot", "Looking glass",
                        "Crystal seed", "Liquid silk", "Opal edge", "Helix", "Twin mirrors", "Iridescence",
                        "Ghost light" },
                new[] {
                    "Type to draw liquid colour through a hall of mirrors. Enter turns the pattern inside out.",
                    "A slip of glass splits into colour. Erasing draws the fragments back through the lens.",
                    "Copy gathers a spectrum into a prism. Paste fans it out. Wisp never opens the clipboard.",
                    "Reflections spiral back through a square tunnel.",
                    "A strip of light ties itself into a knot. Check the app itself to confirm the save.",
                    "One line of mirrored light folds shut as you switch windows.",
                    "A tiny crystal unfolds around the click, then scatters into splinters.",
                    "A film of iridescent light twists as you drag. Release to let it dissolve.",
                    "Reflected colours catch the edges of an exposed selection.",
                    "Twin waves of light twist in the direction of the scroll.",
                    "A geometric echo slips between two matching lenses at the display boundary.",
                    "A narrow band of shifting colour threads through the gaps in the taskbar.",
                    "Reflections trail behind the pointer. The panel here uses example readings."
                },
                new VoiceBalance(.88, .87, .92, .92, .91, .84), 148);
        }

        internal override void Edges(EdgeCanvas canvas)
        {
            Kaleidoscope.Paint(canvas);
        }

        internal override void Letter(Marks m, PointF at, float w, float h, int seed, bool writing,
                                      double u, double amount, bool quiet)
        {
            double a = amount * Marks.Smooth((u + .075) / .18) * (1 - Marks.Smooth((u - .17) / .83));
            Kaleidoscope.Ink(m, at, w, h, seed, writing, u, a, quiet);
        }

        internal override void Practice(Marks m, int i, double x, double y, double s, double t, bool light)
        {
            Kaleidoscope.Jewel(m, x, y, s, i);
        }

        internal override void Gesture(Marks m, Rite kind, double u, double a, float scale)
        {
            Kaleidoscope.Gesture(m, m.Target, kind, u, a, scale);
        }

        internal override void Switch(Marks m, double half, double reach, double u, double a, bool quiet)
        {
            Kaleidoscope.Switch(m, reach, u, a);
        }

        internal override void Highlight(Marks m, Rectangle b, int i, double age, double s,
                                         bool reverse, double a)
        {
            Kaleidoscope.Select(m, b, i, age, s, reverse, a);
        }

        internal override void Wake(Marks m, double x, double y, double ox, double oy, double s,
                                    int kind, double u, double a)
        {
            Kaleidoscope.Wake(m, x, y, s, kind, u, a);
        }

        internal override void Drag(Marks m, DragSegment p)
        {
            Kaleidoscope.Ribbon(m, p.From, p.To, p.Scale, p.Distance, p.Age, p.Heat, p.Accent, p.Released);
        }

        internal override void Inlay(Marks m, float length, bool left, double time, bool quiet)
        {
            Kaleidoscope.Badge(m, length * .48, time, quiet ? .47 : .86);
        }

        internal override void Panel(Marks m)
        {
            Kaleidoscope.Panel(m);
        }

        internal override void Follow(Marks m, double x, double y, double nx, double ny, double tail,
                                      double s, double t, double amount, bool page, bool quiet)
        {
            Kaleidoscope.Follow(m, x, y, nx, ny, tail, s, t, amount, page, quiet);
        }
    }
}
