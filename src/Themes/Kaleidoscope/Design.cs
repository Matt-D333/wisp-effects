// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;

namespace WispDesktop
{
    internal sealed partial class KaleidoscopeDesign : VectorDesign
    {
        static readonly ColourPalette swatches = new ColourPalette(
            "Prism", 172, "Reflections", 298,
            new ColourPalette.Preset("Tropic", 30, 157),
            new ColourPalette.Preset("Lagoon", 219, 167, 95),
            new ColourPalette.Preset("Flare", 327, 51),
            new ColourPalette.Preset("Plasma", 275, 154),
            new ColourPalette.Preset("Chrome", 172, 298, 0));
        internal override ColourPalette Palette { get { return swatches; } }

        internal override bool LiftInWaves { get { return false; } }

        internal override Theme Describe()
        {
            return new Theme(this, ThemeId.Kaleidoscope, "Prisms", "Kaleidoscope", "Fold the spectrum.",
                0x65F9E7, 0xFFF7FD, 0x110B29,
                new[] {
                    new Caption(Effect.Letters, "Prism ink",
                                "A slip of glass splits into colour. Erasing draws the fragments back through the lens."),
                    new Caption(Effect.Selection, "Opal edge",
                                "Reflected colours catch the edges of an exposed selection."),
                    new Caption(Effect.Charge, "Inside out",
                                "Type to draw liquid colour through a hall of mirrors. Enter turns the pattern inside out."),
                    new Caption(Effect.PointerTrail, "Ghost light",
                                "Reflections trail behind the pointer. The panel here uses example readings."),
                    new Caption(Effect.Click, "Crystal seed",
                                "A tiny crystal unfolds around the click, then scatters into splinters."),
                    new Caption(Effect.Drag, "Liquid silk",
                                "A film of iridescent light twists as you drag. Release to let it dissolve."),
                    new Caption(Effect.Scroll, "Helix",
                                "Twin waves of light twist in the direction of the scroll."),
                    new Caption(Effect.CrossDisplays, "Twin mirrors",
                                "A geometric echo slips between two matching lenses at the display boundary."),
                    new Caption(Effect.CopyPaste, "Refraction",
                                "Copy gathers a spectrum into a prism. Paste fans it out. Wisp never opens the clipboard."),
                    new Caption(Effect.Undo, "Time fold",
                                "Reflections spiral back through a square tunnel."),
                    new Caption(Effect.Save, "Infinity knot",
                                "A strip of light ties itself into a knot. Check the app itself to confirm the save."),
                    new Caption(Effect.SwitchApps, "Looking glass",
                                "One line of mirrored light folds shut as you switch windows."),
                    new Caption(Effect.Taskbar, "Iridescence",
                                "A narrow band of shifting colour threads through the gaps in the taskbar.")
                },
                new VoiceBalance(.88, .87, .92, .92, .91, .84), 148);
        }

        internal override void DrawCharge(EdgeCanvas canvas)
        {
            Kaleidoscope.Paint(canvas);
        }

        internal override void DrawLetters(Marks m, PointF at, float w, float h, int seed, bool writing,
                                      double u, double amount, bool quiet)
        {
            double a = amount * Marks.Smooth((u + .075) / .18) * (1 - Marks.Smooth((u - .17) / .83));
            Kaleidoscope.Ink(m, at, w, h, seed, writing, u, a, quiet);
        }

        internal override void DrawPracticeMark(Marks m, int i, double x, double y, double s, double t, bool light)
        {
            Kaleidoscope.Jewel(m, x, y, s, i);
        }

        internal override void DrawGesture(Marks m, GestureKind kind, double u, double a, float scale)
        {
            Kaleidoscope.Gesture(m, m.Target, kind, u, a, scale);
        }

        internal override void DrawAppSwitch(Marks m, double half, double reach, double u, double a, bool quiet)
        {
            Kaleidoscope.Switch(m, reach, u, a);
        }

        internal override void DrawSelectionLine(Marks m, Rectangle b, int i, double age, double s,
                                         bool reverse, double a)
        {
            Kaleidoscope.Select(m, b, i, age, s, reverse, a);
        }

        internal override void DrawPointerTrail(Marks m, double x, double y, double ox, double oy, double s,
                                    int kind, double u, double a)
        {
            Kaleidoscope.Wake(m, x, y, s, kind, u, a);
        }

        internal override void DrawDragTrail(Marks m, DragSegment p)
        {
            Kaleidoscope.Ribbon(m, p.From, p.To, p.Scale, p.Distance, p.Age, p.Heat, p.Accent, p.Released);
        }

        internal override void DrawTaskbar(Marks m, float length, bool left, double time, bool quiet)
        {
            Kaleidoscope.Badge(m, length * .48, time, quiet ? .47 : .86);
        }

        internal override void DrawPerformanceIcon(Marks m)
        {
            Kaleidoscope.Panel(m);
        }

        internal override int CaretShadow { get { return 0x5422B1; } }

        internal override void DrawCaretLanding(Marks m, CaretLanding p)
        {
            const int flash = 0xFFF2FF;
            p.Glow(m, CaretShadow, Kaleidoscope.Hue(p.Phase + .7), flash);
            while (p.Next())
            {
                int hue = Kaleidoscope.Hue(p.Phase + p.Index * .23);
                double x = p.Px, y = p.Py, dx = p.Dx, dy = p.Dy, s = p.Scale;
                m.Facet(x, y, x - (3.9 * dx + dy) * s, y - (3.9 * dy - dx) * s,
                        x - (2 * dx - dy) * s, y - (2 * dy + dx) * s, hue, p.Fade);
                m.Line(x, y, x - dx * s * 2, y - dy * s * 2, .59 * s, flash, p.Fade);
            }
        }

        internal override void DrawCaretMovement(Marks m, double x, double y, double nx, double ny, double tail,
                                      double s, double t, double amount, bool page, bool quiet)
        {
            Kaleidoscope.Follow(m, x, y, nx, ny, tail, s, t, amount, page, quiet);
        }
    }
}
