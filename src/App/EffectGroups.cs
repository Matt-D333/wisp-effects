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
            shimmer.Tag = "Selection needs Drag trail";
            starfall.Tag = "Enter needs typing charge";
            shuffle.Tag = "Variations need Clicks";
            groups = new[] {
                new EffectGroup("Typing magic", letters, book.erase, reading, shimmer, typing, starfall),
                new EffectGroup("Cursor magic", trail, rings, shuffle, thread, book.rain, book.gate),
                new EffectGroup("Spell magic", book.transfer, book.rewind, book.seal, book.rift),
                new EffectGroup("Desktop", gild)
            };
            foreach (var group in groups)
                menu.Items.Add(group.Menu);
            groups[3].Menu.DropDownItems.Add(monitor);
        }

        void ThemeLabels()
        {
            var style = Themes.Current;
            book.Describe(style);
            letters.Text = "New letters";
            shimmer.Text = EffectPreview.ById[(int)Effect.Selection].Name;
            typing.Text = "Charge while typing";
            starfall.Text = "Release on Enter";
            trail.Text = EffectPreview.ById[(int)Effect.PointerTrail].Name;
            rings.Text = EffectPreview.ById[(int)Effect.Click].Name;
            shuffle.Text = "Vary each click";
            thread.Text = EffectPreview.ById[(int)Effect.Drag].Name;
            gild.Text = EffectPreview.ById[(int)Effect.Taskbar].Name;
            letters.ToolTipText = style.Notes[(int)Effect.Letters];
            shimmer.ToolTipText = style.Notes[(int)Effect.Selection] + " Requires Drag trail in Cursor magic.";
            typing.ToolTipText = style.Notes[(int)Effect.Charge];
            starfall.ToolTipText = style.Release + ". Requires Charge while typing.";
            trail.ToolTipText = style.Notes[(int)Effect.PointerTrail];
            rings.ToolTipText = style.Notes[(int)Effect.Click];
            shuffle.ToolTipText = "Vary the shape of successive clicks. Requires Clicks.";
            thread.ToolTipText = style.Notes[(int)Effect.Drag];
            gild.ToolTipText = style.Notes[(int)Effect.Taskbar];
        }
    }
}
