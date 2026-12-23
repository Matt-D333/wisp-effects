// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.Windows.Forms;

namespace WispDesktop
{
    // A form-local input, independent of the practice editor and desktop effects.
    internal sealed class PaletteName : Folio
    {
        readonly TextBox name;
        internal string Value { get { return name.Text.Trim(); } }

        internal PaletteName(Theme theme, SavedPalettes list, string original)
            : base("Wisp   ·   " + theme.Name, 394, 206)
        {
            StartPosition = FormStartPosition.CenterParent;
            bool rename = original != null;
            bool full = !rename && list.Names(theme).Length >= SavedPalettes.PerTheme;
            Title(this, rename ? "Rename palette" : "Save palette as", 20, 12, 352);
            name = Put(new TextBox {
                AccessibleName = "Palette name", MaxLength = SavedPalettes.NameLength,
                ShortcutsEnabled = false, BorderStyle = BorderStyle.FixedSingle,
                Text = original ?? ""
            }, this, 22, 65, 350, 28);
            name.Enabled = !full;
            if (!SystemInformation.HighContrast)
            {
                name.BackColor = StudioArt.Panel;
                name.ForeColor = StudioArt.Text;
            }
            var hint = Copy(this, "", 22, 91, 350, 47);
            CancelButton = ActionButton(this, "Cancel", 145, 151, 100, null);
            var accept = ActionButton(this, rename ? "Rename" : "Add", 255, 151, 117, null);
            ((StudioButton)accept).Primary = true;
            accept.DialogResult = DialogResult.OK;
            AcceptButton = accept;
            Action update = delegate {
                bool valid = SavedPalettes.Valid(Value);
                bool taken = list.Find(theme, Value) != null &&
                    !string.Equals(Value, original, StringComparison.OrdinalIgnoreCase);
                accept.Enabled = !full && valid && !taken && Value != original;
                hint.Text = full ? "This theme is full. Remove a palette before adding another."
                    : taken ? "That name is in use. Choose another."
                    : !valid && name.Text.Length > 0 ? "Enter a name without line breaks or an equals sign."
                    : "Up to 32 characters. Saved with this theme.";
            };
            name.TextChanged += delegate { update(); };
            update();
            Shown += delegate { name.Focus(); name.SelectAll(); };
        }

        protected override void StepPage(int direction) {}
    }
}
