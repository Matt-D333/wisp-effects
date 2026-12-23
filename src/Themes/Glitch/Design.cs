// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;

namespace WispDesktop
{
    internal sealed partial class GlitchDesign : VectorDesign
    {
        static readonly ColourPalette swatches = new ColourPalette(
            "Code", 134, "Signal", 190,
            new ColourPalette.Preset("Amber", 28, 57),
            new ColourPalette.Preset("Ice", 212, 182),
            new ColourPalette.Preset("Synth", 307, 194),
            new ColourPalette.Preset("Laser", 1, 325, 98),
            new ColourPalette.Preset("CRT", 134, 190, 0));
        internal override ColourPalette Palette { get { return swatches; } }

        internal override bool LiftInWaves { get { return false; } }

        internal override Theme Describe()
        {
            return new Theme(this, ThemeId.Glitch, "Signal", "Matrix Glitch", "Bend the signal.",
                0x76EBCD, 0xF0F9F6, 0x0D2221,
                new[] {
                    new Caption(Effect.Letters, "Bit split",
                                "A pixel falls into place. Erase it to scatter its neighbours."),
                    new Caption(Effect.Selection, "Outlines",
                                "Fine conductors trace the exposed lines."),
                    new Caption(Effect.Charge, "Resync",
                                "Invented marks slip out of step. Enter locks the rows together and drops the signal."),
                    new Caption(Effect.PointerTrail, "Afterimage",
                                "A few pixels linger in your wake. The grid panel shows example readings."),
                    new Caption(Effect.Click, "Split point",
                                "A click breaks into glyphs, traces or a wireframe crystal."),
                    new Caption(Effect.Drag, "Live trace",
                                "Your route leaves a stepped echo that blinks away."),
                    new Caption(Effect.Scroll, "Counterflow",
                                "Fine columns follow the direction of the scroll. Trackpad support varies."),
                    new Caption(Effect.CrossDisplays, "Handoff",
                                "A trail of symbols crosses a gate of light."),
                    new Caption(Effect.CopyPaste, "Packet",
                                "Copy packs the marks. Paste fans them out. No clipboard access."),
                    new Caption(Effect.Undo, "Rollback",
                                "Slices of a signal rewind and snap back into phase."),
                    new Caption(Effect.Save, "Interlock",
                                "Ctrl+S seals an etched circuit. Check the app to confirm the save."),
                    new Caption(Effect.SwitchApps, "Scan seam",
                                "Split traces synchronise as the window comes forward."),
                    new Caption(Effect.Taskbar, "Clock tree",
                                "A low pulse moves along branching traces.")
                },
                new VoiceBalance(.82, .87, .82, .91, .95, .84), 112);
        }

        internal override double InlayInterval { get { return .46; } }

        internal override void DrawCharge(EdgeCanvas canvas)
        {
            Glitch.Paint(canvas);
        }

        internal override void DrawLetters(Marks m, PointF at, float w, float h, int seed, bool writing,
                                      double u, double amount, bool quiet)
        {
            double a = amount * Marks.Smooth((u + .075) / .18) * (1 - Marks.Smooth((u - .17) / .83));
            Glitch.Letter(m, at.X, at.Y, w, h, seed, writing, u, a, quiet ? .55 : 1);
        }

        internal override void DrawPracticeMark(Marks m, int i, double x, double y, double s, double t, bool light)
        {
            int phosphor = light ? 0x006549 : i % 4 == 0 ? 0x6AF9FF : 0x69FFB0;
            if (!light)
                m.Light(x, y, 11 * s, phosphor, .3);
            m.Symbol(x, y, 2.84 * s, 371 + i * 11, phosphor, .94);
        }

        internal override void DrawGesture(Marks m, GestureKind kind, double u, double a, float scale)
        {
            Glitch.Gesture(m, kind, u, a);
        }

        internal override void DrawAppSwitch(Marks m, double half, double reach, double u, double a, bool quiet)
        {
            Glitch.Seam(m, half, reach, u, a);
        }

        internal override void DrawSelectionLine(Marks m, Rectangle b, int i, double age, double s,
                                         bool reverse, double a)
        {
            double spot = b.Left + (.5 - .5 * Math.Cos(2.35 * age + i * .34)) * b.Width;
            Glitch.Select(m, b, spot, a, s, reverse ? -1 : 1, i == 0);
        }

        internal override void DrawPointerTrail(Marks m, double x, double y, double ox, double oy, double s,
                                    int kind, double u, double a)
        {
            Glitch.Wake(m, x, y, ox, oy, s, kind, u, a);
        }

        internal override void DrawDragTrail(Marks m, DragSegment p)
        {
            Glitch.Ribbon(m, p.From, p.To, p.Scale, p.Distance, p.Age, p.Heat, p.Accent, p.Released);
        }

        internal override void DrawTaskbar(Marks m, float length, bool left, double time, bool quiet)
        {
            Glitch.Inlay(m, length * .48, time, quiet ? .47 : .86, quiet);
        }

        internal override void DrawPerformanceIcon(Marks m)
        {
            Glitch.Screen(m);
        }

        internal override Rectangle PreviewBounds(int scene)
        {
            if (scene == 9)
                return SpellScenes.Frame(340, 248, -10);
            if (scene == 10)
                return SpellScenes.Frame(288, 256);
            return Rectangle.Empty;
        }

        internal override bool StraightCaret { get { return true; } }
        internal override int CaretShadow { get { return 0x064F4B; } }

        internal override void DrawCaretLanding(Marks m, CaretLanding p)
        {
            const int signal = 0x00E99F, flash = 0xC1FFFF;
            p.Glow(m, CaretShadow, signal, flash);
            while (p.Next())
            {
                double w = (p.Index % 3 == 0 ? 3 : 1.4) * p.Scale;
                m.Block(p.Px - w * .5, p.Py + .6 * p.Scale, w, 1.3 * p.Scale, CaretShadow, p.Fade);
                m.Block(p.Px - w * .5, p.Py, w, p.Scale, p.Index % 2 == 0 ? signal : flash, p.Fade);
            }
        }

        internal override void DrawCaretMovement(Marks m, double x, double y, double nx, double ny, double tail,
                                      double s, double t, double amount, bool page, bool quiet)
        {
            const int line = 0x00E6A0;
            double a = amount * (page ? .74 : 1);
            var p = new StrokePath(x, y, nx, ny, tail, page);
            while (p.Next())
            {
                p.Bend(0);
                double fade = a * (1 - p.U);
                Glitch.Follow(m, p.FromX, p.FromY, p.X, p.Y, nx, ny, s, fade, p.Index, page);
            }
            m.Light(x, y, 7.4 * s, line, a * .75);
            Glitch.Probe(m, x, y, nx, ny, s, a);
        }
    }
}
