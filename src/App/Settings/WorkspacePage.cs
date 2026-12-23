// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.Windows.Forms;

namespace WispDesktop
{
    // Show only names already saved by the user. No running-app scan.
    internal sealed class WorkspacePage
    {
        readonly FocusRules rules;
        readonly Panel active, saved, defaults;
        readonly Label current, help, empty, title;
        readonly int helpTop;
        readonly CheckBox pause;
        internal readonly ListBox entries;
        internal readonly Button remove;
        string target = "";
        bool refreshing;

        sealed class Rule
        {
            internal readonly string Name;
            internal readonly int Policy;

            internal Rule(string name, int policy)
            {
                Name = name;
                Policy = policy;
            }

            public override string ToString()
            {
                return (Policy == 1 ? "Pause" : "Allow") + "    ·    " + Name;
            }
        }

        internal WorkspacePage(Folio form, Panel page, FocusRules rules, Action reset)
        {
            this.rules = rules;
            helpTop = form.Px(58);
            active = form.Put(new Panel(), page, 0, 0, 506, 111);
            current = form.Copy(active, "", 0, 0, 506, 26);
            current.AutoEllipsis = true;
            form.Emphasize(current);
            pause = form.Check(active, "Pause while this app is in front", 0, 29, 506);
            pause.CheckedChanged += delegate
            {
                if (refreshing || target.Length == 0)
                    return;
                rules.Change(target, pause.Checked ? 1 : 0);
                RefreshRules();
            };
            help = form.Copy(active, "", 0, 58, 506, 49);

            saved = form.Put(new Panel(), page, 0, 116, 506, 159);
            title = form.Copy(saved, "Saved app rules", 0, 0, 230, 25);
            form.Emphasize(title);
            entries = form.Put(new ListBox {
                AccessibleName = "Saved app rules", BorderStyle = BorderStyle.None,
                IntegralHeight = false, HorizontalScrollbar = true,
                BackColor = SystemInformation.HighContrast ? SystemColors.Window : StudioArt.Panel,
                ForeColor = SystemInformation.HighContrast ? SystemColors.WindowText : StudioArt.Text
            }, saved, 0, 30, 506, 77);
            empty = form.Copy(saved, "No app rules yet. Wisp uses its usual settings in every app.",
                              0, 30, 506, 68);
            empty.TextAlign = ContentAlignment.TopLeft;
            help.TextAlign = ContentAlignment.TopLeft;
            remove = form.ActionButton(saved, "Remove rule…", 0, 117, 158, delegate {
                RemoveSelected(name => MessageBox.Show(form,
                    "Return " + name + " to the usual Wisp settings? Effects may resume in this app.",
                    "Remove app rule", MessageBoxButtons.OKCancel, MessageBoxIcon.Question,
                    MessageBoxDefaultButton.Button2) == DialogResult.OK);
            });
            entries.SelectedIndexChanged += delegate { remove.Enabled = entries.SelectedItem != null; };

            defaults = form.Put(new Panel(), page, 0, 287, 506, 83);
            form.ActionButton(defaults, "Reset preferences…", 0, 0, 199, delegate {
                if (MessageBox.Show(form,
                    "Restore " + Themes.All[0].Name + " and Arcane, reset colours, mute sound and clear app rules? " +
                    "Your saved palettes and current pause will stay in place.", "Reset Wisp", MessageBoxButtons.OKCancel,
                    MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.OK)
                    reset();
            });
            form.ActionButton(defaults, "Keep settings…", 207, 0, 153, delegate {
                MessageBox.Show(form,
                    Installation.Current.Packaged
                        ? "Windows keeps your settings, palettes, pauses and app rules in your own app data. " +
                          "Microsoft Store updates keep them. Resetting or uninstalling Wisp in Windows " +
                          "removes them.\n\nThe portable ZIP uses separate settings."
                        : "Wisp saves your settings, palettes and app rules beside Wisp.exe.\n\n" +
                    "To update, quit Wisp and extract the new ZIP to a new folder. " +
                    "Before starting it, copy your own Wisp.preferences.txt beside the new Wisp.exe. " +
                    "This keeps your pauses and opens Wisp in the tray.\n\n" +
                    "Keep the old folder for rollback. Share the original ZIP only.",
                    "Keep settings when updating", MessageBoxButtons.OK, MessageBoxIcon.Information);
            });
            form.Copy(defaults, Installation.Current.Packaged ? "Your settings stay through Store updates."
                                                             : "Changes save in Wisp.preferences.txt.",
                      0, 40, 352, 42);
        }

        internal void ArrangeWide(Folio form)
        {
            form.Box(active, 0, 0, 362, 140);
            form.Box(current, 0, 0, 362, 28);
            form.Box(pause, 0, 32, 362, 28);
            form.Box(help, 0, 62, 362, 72);
            form.Box(defaults, 0, 157, 362, 91);
            form.Box(saved, 388, 0, 380, 253);
            form.Box(entries, 0, 34, 380, 150);
            form.Box(empty, 0, 34, 380, 92);
            form.Box(remove, 0, 200, 158, 36);
        }

        internal void Update(bool paused)
        {
            target = rules.Target;
            if (!SystemInformation.HighContrast)
                current.ForeColor = title.ForeColor = Themes.Current.Accent;
            help.Top = target.Length == 0 ? pause.Top : helpTop;
            current.Text = target.Length == 0 ? "Pause in an app"
                           : (paused ? "Before pause    " : "Last app    ") + target;
            pause.Visible = target.Length > 0;
            help.Text = target.Length == 0
                ? "Switch to an app, then come back here to pause effects in it."
                : "Rules cover all windows of an app. For full screen, use Games and full screen in the tray.";
            RefreshRules();
        }

        void RefreshRules()
        {
            refreshing = true;
            var selected = entries.SelectedItem as Rule;
            entries.BeginUpdate();
            try
            {
                pause.Checked = rules.Rule(target) == 1;
                entries.Items.Clear();
                foreach (var name in rules.SavedApps())
                {
                    var row = new Rule(name, rules.Rule(name));
                    entries.Items.Add(row);
                    if (selected != null && selected.Name == name && selected.Policy == row.Policy)
                        entries.SelectedItem = row;
                }
                entries.Visible = remove.Visible = entries.Items.Count != 0;
                remove.Enabled = entries.SelectedItem != null;
                empty.Visible = entries.Items.Count == 0;
            }
            finally
            {
                entries.EndUpdate();
                refreshing = false;
            }
        }

        internal void RemoveSelected(Func<string, bool> confirm)
        {
            var item = entries.SelectedItem as Rule;
            if (item == null)
                return;
            if (confirm(item.Name) && rules.Rule(item.Name) == item.Policy)
                rules.Change(item.Name, 0);
            RefreshRules();
        }
    }
}
