// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;

namespace WispDesktop
{
    internal sealed partial class BlossomDesign : VectorDesign
    {
        static readonly ColourPalette swatches = new ColourPalette(
            "Petals", 338, "Pollen", 44,
            new ColourPalette.Preset("Peach", 4, 48, 94),
            new ColourPalette.Preset("Lilac", 267, 337, 99),
            new ColourPalette.Preset("Spring", 151, 73, 94),
            new ColourPalette.Preset("Iris", 212, 274, 94),
            new ColourPalette.Preset("Pearl", 338, 44, 0));
        internal override ColourPalette Palette { get { return swatches; } }

        internal override Theme Describe()
        {
            return new Theme(this, ThemeId.Blossom, "Petals", "Blossom", "Wake the garden.",
                0xFFB9D4, 0xFFF7FA, 0x281F2C,
                new[] {
                    new Caption(Effect.Letters, "Unfurl",
                                "A bud opens by the caret. Erase a letter to send its petals aloft."),
                    new Caption(Effect.Selection, "Flower border",
                                "A slender stem with a bud follows the exposed edges of the selection."),
                    new Caption(Effect.Charge, "First bloom",
                                "Branches spread as you type. Enter opens the remaining buds and sets the petals free."),
                    new Caption(Effect.PointerTrail, "Pollen trail",
                                "Leaves settle behind you. The flower panel shows example readings."),
                    new Caption(Effect.Click, "Little bud",
                                "Tiny buds open, petals scatter and a moth takes wing."),
                    new Caption(Effect.Drag, "Leaf trail",
                                "Tender leaves open on the winding tip of your trail."),
                    new Caption(Effect.Scroll, "Petal drift",
                                "A breeze carries petals in the direction you scroll. Trackpad support varies."),
                    new Caption(Effect.CrossDisplays, "Crossing",
                                "A flowering arch opens as petals cross the seam."),
                    new Caption(Effect.CopyPaste, "Pollen",
                                "Copy gathers pollen in a bud. Paste scatters it. No clipboard access."),
                    new Caption(Effect.Undo, "Return",
                                "Petals return to the stem and close."),
                    new Caption(Effect.Save, "Pressed flower",
                                "Ctrl+S presses a tiny flower. Check the app itself to confirm the save."),
                    new Caption(Effect.SwitchApps, "Crosswind",
                                "A brief breeze catches a spray of leaves."),
                    new Caption(Effect.Taskbar, "Orchard",
                                "A fine branch follows the gaps, carrying scattered buds.")
                },
                new VoiceBalance(.93, .96, .94, 1.02, .92, .95), 142);
        }

        // Stems stay rooted while their own petals detach in the breeze.
        internal override bool LiftInWaves { get { return false; } }

        internal override void DrawCharge(EdgeCanvas canvas)
        {
            Blossom.Paint(canvas);
        }

        internal override void DrawLetters(Marks m, PointF at, float w, float h, int seed, bool writing,
                                      double u, double amount, bool quiet)
        {
            Blossom.Letter(m, at, w, h, seed, writing, u, amount, quiet);
        }

        internal override void DrawPracticeMark(Marks m, int i, double x, double y, double s, double t, bool light)
        {
            double stem = y + 2 * s * Math.Sin(.97 * i);
            if (i % 5 == 2)
                m.Bloom(x, stem, 8 * s, .94, .4 + t, 1, 7 + i);
            else
            {
                double turn = i % 2 == 0 ? -1.16 : .85;
                m.Petal(x - 2 * s, stem - 4 * s * Math.Sin(turn), 12 * s, 3.9 * s, turn, 1);
                m.Petal(x - 1 * s, stem, 6 * s, 1.9 * s, turn + .83, .97, true);
            }
        }

        internal override void DrawGesture(Marks m, GestureKind kind, double u, double a, float scale)
        {
            if (kind == GestureKind.Scroll)
                Blossom.PetalWind(m, u, a, scale);
            else if (kind >= GestureKind.Click1 && kind <= GestureKind.Click6)
                Blossom.Click(m, kind, u, a, scale);
            else
                Blossom.Gesture(m, kind, u, a, scale);
        }

        internal override void DrawAppSwitch(Marks m, double half, double reach, double u, double a, bool quiet)
        {
            Blossom.Breeze(m, half, reach, u, a);
        }

        internal override void DrawSelectionLine(Marks m, Rectangle b, int i, double age, double s,
                                         bool reverse, double a)
        {
            double spot = b.Left + (.5 - .5 * Math.Cos(2.35 * age + i * .34)) * b.Width;
            Blossom.Select(m, b, spot, age, a, s, reverse ? -1 : 1, i == 0);
        }

        internal override void DrawPointerTrail(Marks m, double x, double y, double ox, double oy, double s,
                                    int kind, double u, double a)
        {
            Blossom.Wake(m, x, y, ox, oy, s, kind, u, a);
        }

        internal override void DrawDragTrail(Marks m, DragSegment p)
        {
            Blossom.Sprig(m, p.From, p.To, p.Scale, p.Distance, p.Age, p.Heat, p.Accent, p.Released);
        }

        internal override void DrawTaskbar(Marks m, float length, bool left, double time, bool quiet)
        {
            Blossom.Inlay(m, length * .48, time, quiet ? .47 : .86, quiet);
        }

        internal override void DrawPerformanceIcon(Marks m)
        {
            Blossom.Screen(m);
        }

        internal override Rectangle PreviewBounds(int scene)
        {
            switch (scene)
            {
            case 8: return SpellScenes.Frame(512, 272, 18, -20);
            case 9: return SpellScenes.Frame(364, 304, 0, -24);
            case 10: return SpellScenes.Frame(308, 292, -8);
            case 11: return SpellScenes.Frame(356, 580);
            case 12: return SpellScenes.Frame(560, 360);
            }
            return Rectangle.Empty;
        }

        internal override int CaretShadow { get { return 0x8B2256; } }

        internal override void DrawCaretLanding(Marks m, CaretLanding p)
        {
            p.Glow(m, CaretShadow, 0xF26593, 0xFFF0B9);
            while (p.Next())
            {
                if ((p.Index & 1) == 0)
                    m.Petal(p.Px, p.Py, p.Scale * (3 - p.Phase), 1.12 * p.Scale,
                            p.Angle + p.Phase * 2.1, p.Fade, false, -.32);
                else
                    p.Spark(m);
            }
        }

        internal override void DrawCaretMovement(Marks m, double x, double y, double nx, double ny, double tail,
                                      double s, double t, double amount, bool page, bool quiet)
        {
            const int line = 0xEE93A9, tip = 0xFFF2DC;
            double a = amount * (page ? .74 : 1);
            var p = new StrokePath(x, y, nx, ny, tail, page);
            while (p.Next())
            {
                double arc = Math.Sin(p.U * Math.PI) * s;
                p.Bend(arc * Math.Cos(p.U * 4) * 2.4);
                double fade = a * (1 - p.U);
                m.Line(p.FromX, p.FromY, p.X, p.Y, 2.8 * s, line, fade * .30);
                m.Line(p.FromX, p.FromY, p.X, p.Y, .86 * s, p.Index < 4 ? tip : line, fade);
                m.Line(p.FromX + .31 * s, p.FromY + .43 * s, p.X + .31 * s, p.Y + .43 * s,
                       1.06 * s, 0xB94E73, .57 * fade);
                if (p.Index % (page ? 5 : 4) == 1)
                {
                    double h = (p.Index % 2 == 0 ? -1 : 1) * s * 2.2;
                    m.Point(p.X + ny * h, p.Y - nx * h, .83 * s, 0xBA4A61, fade * .91);
                    m.Point(p.X + ny * h, p.Y - nx * h - .34 * s, .57 * s, 0xFFDF80, fade);
                }
            }
            m.Light(x, y, 7.4 * s, line, a * .75);
            Blossom.Probe(m, x, y, Math.Atan2(ny, nx), t, s, a);
        }
    }
}
