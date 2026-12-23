// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).

using System;
using System.Drawing;

namespace WispDesktop
{
    // A garland by candlelight. This file only introduces the theme. Materials
    // live in Glass, Pine, Ice, Satin and CandleLight, and each action has its
    // own file: Charge, Release, Letters, Caret, Clicks, Shortcuts, Trails and Taskbar.
    internal sealed partial class ChristmasDesign : VectorDesign
    {
        static readonly ColourPalette swatches = new ColourPalette(
            "Berry", 354, "Evergreen", 152,
            new ColourPalette.Preset("Nordic", 214, 200, 92),
            new ColourPalette.Preset("Gold and white", 42, 46, 88),
            new ColourPalette.Preset("Candy cane", 354, 354, 100),
            new ColourPalette.Preset("Sugarplum", 322, 188, 84),
            new ColourPalette.Preset("Farmhouse", 18, 100, 86));
        internal override ColourPalette Palette { get { return swatches; } }

        // Choosing the theme returns at once. The baking goes on behind it.
        internal override void Prepare() { Yule.Warm(); }

        internal override Theme Describe()
        {
            return new Theme(this, ThemeId.Christmas, "Candle", "Yuletide", "Light the garland.",
                0xFFC978, 0xFFF8EC, 0x0E1F1B,
                new[] {
                    new Caption(Effect.Letters, "Keepsakes", "A lamp, a pinch of gold, holly, a candle or a crystal settles below the line. Erasing takes it back."),
                    new Caption(Effect.Selection, "Gold thread", "A gold thread runs under a selection and ends in a small bow."),
                    new Caption(Effect.Charge, "Light the garland", "Type to hang an evergreen garland and warm its lamps. Enter shakes the snow from every branch."),
                    new Caption(Effect.PointerTrail, "Gold dust", "A pinch of gold dust follows the pointer. The panel here uses example readings."),
                    new Caption(Effect.Click, "From the box", "Six ornaments take turns: glass, brass, holly, a star, a snowball and a cracker."),
                    new Caption(Effect.Drag, "Satin", "A length of ribbon turns as you drag."),
                    new Caption(Effect.Scroll, "Snowfall", "Flakes drift the way you scroll."),
                    new Caption(Effect.CrossDisplays, "Through the wreath", "A light slips through one wreath and out of its twin."),
                    new Caption(Effect.CopyPaste, "Wrap and unwrap", "Copy folds paper round a present. Paste pulls the bow. Wisp never opens the clipboard."),
                    new Caption(Effect.Undo, "Snow falling up", "Snow lifts off the ground and goes home."),
                    new Caption(Effect.Save, "Star on the tree", "The star settles on top. Check the app itself to confirm the save."),
                    new Caption(Effect.SwitchApps, "Garland pull", "A fine garland is drawn across as you switch windows."),
                    new Caption(Effect.Taskbar, "Mantelpiece", "A small lit garland rests in the gaps of the taskbar.")
                },
                new VoiceBalance(.9, .9, .9, .9, .9, .85), 188);
        }

        internal override string FirstLine { get { return "Snow at the window,"; } }
        internal override string SecondLine { get { return "a light in the hall."; } }

        internal override void DrawCharge(EdgeCanvas c)
        {
            Wear();
            Yule.Garlands(c);
        }

        internal override void DrawLetters(Marks m, PointF at, float w, float h, int seed, bool writing,
                                           double u, double amount, bool quiet)
        {
            Wear();
            Yule.Letter(m, at, w, h, seed, writing, u, amount, quiet);
        }

        // Clicks.cs draws the six ornaments and Shortcuts.cs everything else.
        internal override void DrawGesture(Marks m, GestureKind kind, double u, double a, float scale)
        {
            Wear();
            int click = kind - GestureKind.Click1;
            if (click >= 0 && click < 6)
                Yule.Click(m, click, u, a, scale);
            else
                Yule.Shortcut(m, kind, u, a, scale);
        }
    }
}
