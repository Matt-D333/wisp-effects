// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;

namespace WispDesktop
{
    internal sealed partial class GlitchDesign : VectorDesign
    {
        internal override Theme Describe()
        {
            return new Theme(this,
                ThemeId.Glitch, "Signal", "Matrix Glitch", "Bend the signal.", "Resync", 0x76EBCD, 0xF0F9F6,
                0x0D2221,
                new[] { "Resync", "Bit split", "Packet", "Rollback", "Interlock", "Scan seam", "Split point",
                        "Live trace", "Outlines", "Counterflow", "Handoff", "Clock tree", "Afterimage" },
                new[] { "Invented marks slip out of step. Enter locks the rows together and drops the signal.",
                        "A pixel falls into place. Erase it to scatter its neighbours.",
                        "Copy packs the marks. Paste fans them out. No clipboard access.",
                        "Slices of a signal rewind and snap back into phase.",
                        "Ctrl+S seals an etched circuit. Check the app to confirm the save.",
                        "Split traces synchronise as the window comes forward.",
                        "A click breaks into glyphs, traces or a wireframe crystal.",
                        "Your route leaves a stepped echo that blinks away.",
                        "Fine conductors trace the exposed lines.",
                        "Fine columns follow the direction of the scroll. Trackpad support varies.",
                        "A trail of symbols crosses a gate of light.",
                        "A low pulse moves along branching traces.",
                        "A few pixels linger in your wake. The grid panel shows example readings." },
                new VoiceBalance(.82, .87, .82, .91, .95, .84), 112);
        }

        internal override double InlayInterval { get { return .46; } }

        internal override void Edges(EdgeCanvas canvas)
        {
            Glitch.Paint(canvas);
        }

        internal override void Letter(Marks m, PointF at, float w, float h, int seed, bool writing,
                                      double u, double amount, bool quiet)
        {
            double a = amount * Marks.Smooth((u + .075) / .18) * (1 - Marks.Smooth((u - .17) / .83));
            Glitch.Letter(m, at.X, at.Y, w, h, seed, writing, u, a, quiet ? .55 : 1);
        }

        internal override void Practice(Marks m, int i, double x, double y, double s, double t, bool light)
        {
            int phosphor = light ? 0x006549 : i % 4 == 0 ? 0x6AF9FF : 0x69FFB0;
            if (!light)
                m.Light(x, y, 11 * s, phosphor, .3);
            m.Symbol(x, y, 2.84 * s, 371 + i * 11, phosphor, .94);
        }

        internal override void Gesture(Marks m, Rite kind, double u, double a, float scale)
        {
            Glitch.Gesture(m, kind, u, a);
        }

        internal override void Switch(Marks m, double half, double reach, double u, double a, bool quiet)
        {
            Glitch.Seam(m, half, reach, u, a);
        }

        internal override void Highlight(Marks m, Rectangle b, int i, double age, double s,
                                         bool reverse, double a)
        {
            double spot = b.Left + (.5 - .5 * Math.Cos(2.35 * age + i * .34)) * b.Width;
            Glitch.Select(m, b, spot, a, s, reverse ? -1 : 1, i == 0);
        }

        internal override void Wake(Marks m, double x, double y, double ox, double oy, double s,
                                    int kind, double u, double a)
        {
            Glitch.Wake(m, x, y, ox, oy, s, kind, u, a);
        }

        internal override void Drag(Marks m, DragSegment p)
        {
            Glitch.Ribbon(m, p.From, p.To, p.Scale, p.Distance, p.Age, p.Heat, p.Accent, p.Released);
        }

        internal override void Inlay(Marks m, float length, bool left, double time, bool quiet)
        {
            Glitch.Inlay(m, length * .48, time, quiet ? .47 : .86, quiet);
        }

        internal override void Panel(Marks m)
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

        internal override void Follow(Marks m, double x, double y, double nx, double ny, double tail,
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
