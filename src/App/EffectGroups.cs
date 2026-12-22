// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).

using System.Windows.Forms;

namespace WispDesktop
{
    // One set of switches drives Settings and the tray. Labels can change
    // without changing the original keys used in Wisp.preferences.txt.
    internal sealed class EffectGroup
    {
        internal readonly ToolStripMenuItem Menu;
        internal readonly ToolStripMenuItem[] Items;

        internal EffectGroup(string name, params ToolStripMenuItem[] items)
        {
            Items = items;
            Menu = new ToolStripMenuItem(name);
            Menu.DropDown = new ToolStripDropDownMenu {
                ShowImageMargin = false, ShowCheckMargin = true, ShowItemToolTips = true
            };
            Menu.DropDownItems.AddRange(items);
        }
    }

    internal sealed partial class TrayApp
    {
        EffectGroup[] groups;

        void GroupEffects(ToolStripMenuItem monitor)
        {
            textSelection.Tag = "Selection needs Drag trail";
            releaseOnEnter.Tag = "Enter needs typing charge";
            varyClicks.Tag = "Variations need Clicks";
            var desktop = new EffectGroup("Desktop", taskbarArtwork);
            desktop.Menu.DropDownItems.Add(monitor);
            groups = new[] {
                new EffectGroup("Typing magic", newLetters, interactions.deletions, caretMovement,
                                textSelection, chargeWhileTyping, releaseOnEnter),
                new EffectGroup(EffectNames.Cursor, pointerTrail, clicks, varyClicks, dragTrail,
                                interactions.scroll, interactions.crossDisplays),
                new EffectGroup(EffectNames.Shortcuts, interactions.copyPaste, interactions.undo,
                                interactions.save, interactions.switchApps),
                desktop
            };
            foreach (var group in groups)
                menu.Items.Add(group.Menu);
        }

        void ThemeLabels()
        {
            var style = Themes.Current;
            interactions.Describe(style);
            newLetters.Text = EffectNames.NewLetters;
            textSelection.Text = EffectPreview.ById[(int)Effect.Selection].Name;
            chargeWhileTyping.Text = EffectNames.Charge;
            releaseOnEnter.Text = EffectNames.Release;
            pointerTrail.Text = EffectPreview.ById[(int)Effect.PointerTrail].Name;
            clicks.Text = EffectPreview.ById[(int)Effect.Click].Name;
            varyClicks.Text = "Vary each click";
            dragTrail.Text = EffectPreview.ById[(int)Effect.Drag].Name;
            taskbarArtwork.Text = EffectPreview.ById[(int)Effect.Taskbar].Name;
            newLetters.ToolTipText = style.Notes[(int)Effect.Letters];
            textSelection.ToolTipText = style.Notes[(int)Effect.Selection] + " Requires Drag trail in Cursor magic.";
            chargeWhileTyping.ToolTipText = style.Notes[(int)Effect.Charge];
            releaseOnEnter.ToolTipText = style.Release + ". Requires Charge while typing.";
            pointerTrail.ToolTipText = style.Notes[(int)Effect.PointerTrail];
            clicks.ToolTipText = style.Notes[(int)Effect.Click];
            varyClicks.ToolTipText = "Vary the shape of successive clicks. Requires Clicks.";
            dragTrail.ToolTipText = style.Notes[(int)Effect.Drag];
            taskbarArtwork.ToolTipText = style.Notes[(int)Effect.Taskbar];
        }
    }
}
