// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).

namespace WispDesktop
{
    // IDs are stable in the artwork and web exports. The two Windows lists can
    // change presentation order without retiming clips or changing stored data.
    internal enum Effect
    {
        Charge, Letters, CopyPaste, Undo, Save, SwitchApps, Click, Drag, Selection, Scroll,
        CrossDisplays, Taskbar, PointerTrail
    }

    // These individual switches also appear on the Sound page. The preview
    // pairs writing with deletion and charging with release.
    internal static class EffectNames
    {
        internal const string NewLetters = "New letters";
        internal const string Deletions = "Backspace / Delete";
        internal const string Charge = "Charge while typing";
        internal const string Release = "Release on Enter";
        internal const string Cursor = "Cursor magic";
        internal const string Shortcuts = "Spell magic";
    }

    internal sealed class EffectPreview
    {
        internal readonly Effect Id;
        internal readonly string Name, Trigger;
        internal readonly int Scene;

        internal EffectPreview(Effect id, string name, string trigger, int scene)
        {
            Id = id;
            Name = name;
            Trigger = trigger;
            Scene = scene;
        }

        internal static readonly EffectPreview[] InOrder = {
            new EffectPreview(Effect.Letters, "Type and erase", "Type, Backspace or Delete", 4),
            new EffectPreview(Effect.Selection, "Text selection", "Drag across text", 7),
            new EffectPreview(Effect.Charge, "Charge and release", "Type, then press Enter", 2),
            new EffectPreview(Effect.PointerTrail, "Pointer trail", "Move the mouse", 1),
            new EffectPreview(Effect.Click, "Clicks", "Left click", 0),
            new EffectPreview(Effect.Drag, "Drag trail", "Hold and move", 5),
            new EffectPreview(Effect.Scroll, "Scroll", "Wheel or two fingers", 11),
            new EffectPreview(Effect.CrossDisplays, "Cross displays", "Cross displays", 12),
            new EffectPreview(Effect.CopyPaste, "Copy and paste", "Ctrl+C and Ctrl+V", 8),
            new EffectPreview(Effect.Undo, "Undo", "Ctrl+Z", 9),
            new EffectPreview(Effect.Save, "Save", "Ctrl+S", 10),
            new EffectPreview(Effect.SwitchApps, "Switch apps", "Alt+Tab", 6),
            new EffectPreview(Effect.Taskbar, "Taskbar artwork", "Look along the taskbar", 3)
        };

        internal static readonly EffectPreview[] ById = Index();

        static EffectPreview[] Index()
        {
            var index = new EffectPreview[InOrder.Length];
            foreach (var item in InOrder)
            {
                if (index[(int)item.Id] != null)
                    throw new System.InvalidOperationException("Duplicate effect " + item.Id);
                index[(int)item.Id] = item;
            }
            return index;
        }

        public override string ToString() { return Name; }
    }
}
