// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;

namespace WispDesktop
{
    internal sealed partial class WarlordDesign : VectorDesign
    {
        static readonly ColourPalette swatches = new ColourPalette(
            "Embers", 0, "Flame tips", 60,
            new ColourPalette.Preset("Glacier", 226, 178),
            new ColourPalette.Preset("Orchid", 257, 316),
            new ColourPalette.Preset("Aurora", 158, 78, 96),
            new ColourPalette.Preset("Rose", 334, 15, 90),
            new ColourPalette.Preset("Ash", 0, 60, 0));
        internal override ColourPalette Palette { get { return swatches; } }

        internal override bool LiftInWaves { get { return false; } }

        internal override Theme Describe()
        {
            return new Theme(this, ThemeId.Warlord, "Cinder", "Wildfire", "Feed the flame.",
                0xFFB668, 0xFFFAF3, 0x251918,
                new[] {
                    new Caption(Effect.Letters, "Ignition",
                                "A flame catches on each new letter. Erasing scatters embers and leaves a curl of smoke."),
                    new Caption(Effect.Selection, "Fireline",
                                "A spark races along the selection. Small flames trace its upper edge."),
                    new Caption(Effect.Charge, "Firestorm",
                                "Sustain a flame. Press Enter to fold the fire inward and send the embers rising."),
                    new Caption(Effect.PointerTrail, "Fireflies",
                                "Sparks cool in the wake of the pointer. The panel shows sample readings."),
                    new Caption(Effect.Click, "Flash fire",
                                "A click throws sparks and fans a flame. Try all six variations."),
                    new Caption(Effect.Drag, "Ember trail",
                                "A strand of fire follows your drag. Embers lift as the trail cools."),
                    new Caption(Effect.Scroll, "Updraft",
                                "A narrow draft carries hot flecks with the scroll. Trackpad support varies."),
                    new Caption(Effect.CrossDisplays, "Fire bridge",
                                "A flame leaps through a burning seam between screens."),
                    new Caption(Effect.CopyPaste, "Catch fire",
                                "Copy draws sparks into a flame. Paste scatters them. Wisp never reads the clipboard."),
                    new Caption(Effect.Undo, "Rekindle",
                                "Scattered embers fly back together and reignite."),
                    new Caption(Effect.Save, "Fire crown",
                                "Two waves of fire race out on Ctrl+S. Check the app itself to confirm the save."),
                    new Caption(Effect.SwitchApps, "Heat front",
                                "A short front of heat sweeps across the destination. Your charge cools at its usual pace."),
                    new Caption(Effect.Taskbar, "Hearth",
                                "A small flame flickers between the taskbar icons.")
                },
                new VoiceBalance(1.08, 1, .96, 1.07, 1.18, 1.07), 141);
        }

        internal override void Prepare() { Preheat(); }

        internal override void DrawCharge(EdgeCanvas canvas)
        {
            Paint(canvas);
        }

        internal override void DrawLetters(Marks m, PointF at, float w, float h, int seed, bool writing,
                                      double u, double amount, bool quiet)
        {
            double a = amount * Marks.Smooth((u + .075) / .18) * (1 - Marks.Smooth((u - .17) / .83));
            Letter(m, at.X, at.Y, w, h, seed, writing, u, a, quiet ? .55 : 1);
        }

        internal override void DrawPracticeMark(Marks m, int i, double x, double y, double s, double t, bool light)
        {
            var state = m.Target.Save();
            m.Target.TranslateTransform((float)x, (float)y);
            m.Target.ScaleTransform((float)s, (float)s);
            Ember(m, t);
            m.Target.Restore(state);
        }

        internal override void DrawGesture(Marks m, GestureKind kind, double u, double a, float scale)
        {
            Gesture(m, kind, u, a);
        }

        internal override void DrawAppSwitch(Marks m, double half, double reach, double u, double a, bool quiet)
        {
            Front(m, half, reach, u, a);
        }

        internal override void DrawSelectionLine(Marks m, Rectangle b, int i, double age, double s,
                                         bool reverse, double a)
        {
            double spot = b.Left + (.5 - .5 * Math.Cos(2.35 * age + i * .34)) * b.Width;
            Select(m, b, spot, a, s, reverse ? -1 : 1, i == 0);
        }

        internal override void DrawPointerTrail(Marks m, double x, double y, double ox, double oy, double s,
                                    int kind, double u, double a)
        {
            Wake(m, x, y, ox, oy, s, kind, u, a);
        }

        internal override void DrawDragTrail(Marks m, DragSegment p)
        {
            Trail(m, p.From, p.To, p.Scale, p.Distance, p.Age, p.Heat, p.Accent, p.Released);
        }

        internal override void DrawTaskbar(Marks m, float length, bool left, double time, bool quiet)
        {
            Inlay(m, length * .48, time, quiet ? .47 : .86, quiet);
        }

        internal override void DrawPerformanceIcon(Marks m)
        {
            Screen(m);
        }

        internal override Rectangle PreviewBounds(int scene)
        {
            if (scene == 9)
                return SpellScenes.Frame(340, 248, -10);
            if (scene == 10)
                return SpellScenes.Frame(356, 276, 0, -22);
            return Rectangle.Empty;
        }

        internal override int CaretShadow { get { return Shadow; } }

        internal override void DrawCaretLanding(Marks m, CaretLanding p)
        {
            p.Glow(m, CaretShadow, Flare, Flash);
            while (p.Next())
                p.Spark(m, 4.3);
        }

        internal override void DrawCaretMovement(Marks m, double x, double y, double nx, double ny, double tail,
                                      double s, double t, double amount, bool page, bool quiet)
        {
            double a = amount * (page ? .74 : 1);
            var p = new StrokePath(x, y, nx, ny, tail, page);
            while (p.Next())
            {
                double arc = Math.Sin(p.U * Math.PI) * s;
                p.Bend(arc * (Marks.Rand(p.Index + 17) - .5) * 1.6);
                double fade = a * (1 - p.U);
                Follow(m, p.FromX, p.FromY, p.X, p.Y, nx, ny, s, fade, p.Index, page);
            }
            m.Light(x, y, 7.4 * s, Trace, a * .75);
            Probe(m, x, y, Math.Atan2(ny, nx), t, s, a);
        }
    }
}
