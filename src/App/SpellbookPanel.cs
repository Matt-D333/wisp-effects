// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Drawing;

namespace WispDesktop
{
    // The live controls operate on the tray's settings directly. Local checks
    // are refreshed on activation so changes from the tray stay in sync.
    internal class SpellbookPanel : Folio
    {
        readonly EffectSettings options;
        readonly ToolStripMenuItem pause;
        readonly FocusRules rules;
        readonly List<Action> refresh = new List<Action>();
        static readonly int[] TabOrder = { 2, 0, 4, 1, 3 };
        readonly ToolTip details = new ToolTip();
        internal readonly Panel[] families = new Panel[4];
        readonly Label desktopHint;
        readonly Button[] preset, tabs = new Button[5];
        readonly Panel[] sections = new Panel[5];
        internal readonly SpellPreview preview;
        internal readonly ListBox spellsList;
        readonly Button tryIt, browse, stop, clear;
        internal readonly Button[] mixes = new Button[3];
        readonly Label trigger, note;
        readonly Label heading, status, volume, current;
        readonly TrackBar dial;
        readonly Button pauseNow;
        readonly CheckBox exception;
        readonly Timer poll = new Timer();
        internal readonly Practice stage;
        readonly ComboBox themes;
        bool syncing, wideLayout;
        string target = "";
        int selected;

        internal SpellbookPanel(EffectSettings config, EffectGroup[] groups, ToolStripMenuItem paused,
                                FocusRules policy, Action open, Action reset)
            : base("Wisp  ·  Settings", 556, 580)
        {
            SuspendLayout();
            options = config;
            pause = paused;
            rules = policy;
            heading = Title(this, "Settings", 22, 13, 158);
            themes =
                Put(new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, AccessibleName = "Theme" },
                    this, 187, 19, 212, 32);
            if (!SystemInformation.HighContrast)
            {
                themes.FlatStyle = FlatStyle.Flat;
                themes.BackColor = StudioArt.Panel;
                themes.ForeColor = StudioArt.Text;
                themes.DrawMode = DrawMode.OwnerDrawFixed;
                themes.ItemHeight = Px(29);
                themes.DrawItem += ThemeRow;
            }
            foreach (var style in Themes.All)
                themes.Items.Add(style.Name);
            themes.SelectedIndex = (int)Themes.Current.Id;
            themes.SelectionChangeCommitted += delegate
            {
                options.SetTheme((ThemeId)themes.SelectedIndex);
            };
            options.Selected += ApplyTheme;
            pauseNow = ActionButton(this, "Pause", 416, 17, 116, delegate {
                pause.Checked = !pause.Checked;
                UpdateView();
            });
            status = Copy(this, "", 25, 53, 508, 26);
            var labels = new[] { "Practice", "Sound", "Effects", "Workspace", "Spellbook" };
            int x = 25;
            foreach (int j in TabOrder)
            {
                int id = j, width = j == 3 ? 122 : 90;
                tabs[j] = ActionButton(this, labels[j], x, 86, width, delegate { Page(id); });
                x += width + 6;
            }
            foreach (int j in TabOrder)
                sections[j] = Put(new Panel(), this, 25, j == 4 || j == 2 ? 137 : 255, 506,
                                  j == 4 || j == 2 ? 370 : 253);
            stage = Stage(this, 25, 137, 506, 103);
            var magic = sections[0];
            Box(magic, 25, 332, 506, 175);
            Copy(magic, "Effect intensity", 0, 0, 506, 23);
            preset = Presets(magic, 0, 28, 506, delegate(int id) {
                Hush();
                options.Select(id);
                UpdateView();
                stage.FocusEditor();
            });
            Copy(magic, "Whisper softens effects. Unleashed makes them brighter.", 0, 69, 506, 26);
            Bind(magic, options.motion, 0, 100, 247);
            Bind(magic, options.battery, 255, 100, 249);
            Copy(magic, "Either option temporarily switches Wisp to Whisper.", 0, 133, 506, 33);

            var sound = sections[1];
            Bind(sound, options.sound, 0, 0, 186);
            for (int i = 0; i < mixes.Length; i++)
            {
                int id = i;
                mixes[i] = ActionButton(sound, EffectSettings.MixNames[i], 195 + i * 105, 0, 99,
                                        delegate { ChooseVoice(id); });
            }
            volume = Copy(sound, "", 0, 47, 125, 30);
            dial = Put(new TrackBar { Minimum = 0, Maximum = 100, TickStyle = TickStyle.None, SmallChange = 1,
                                      LargeChange = 5, AutoSize = false, AccessibleName = "Wisp volume" },
                       sound, 128, 47, 378, 32);
            dial.ValueChanged += delegate
            {
                if (!syncing)
                {
                    options.SetVolume(dial.Value);
                    Adjust();
                }
            };
            Bind(sound, options.keys, 0, 83, 240);
            Bind(sound, options.deletions, 251, 83, 245);
            Bind(sound, options.hum, 0, 116, 240);
            Bind(sound, options.cast, 251, 116, 245);
            Bind(sound, options.pointer, 0, 149, 240);
            Bind(sound, options.shortcuts, 251, 149, 245);
            Copy(sound,
                 "Mist is soft under music. Veil and Halo have a louder release. " +
                     "Start at low volume, then use Fast replay.",
                 0, 186, 506, 65);

            // Keep related actions together even when a small screen needs three columns.
            for (int i = 0; i < groups.Length; i++)
            {
                var category = groups[i];
                var label = category.Menu.Text;
                var panel = families[i] = Put(new Panel {
                    AccessibleRole = AccessibleRole.Grouping, AccessibleName = label
                }, sections[2], 0, 0, 244, 196);
                var title = Copy(panel, label, 0, 0, 244, 26);
                Emphasize(title);
                if (!SystemInformation.HighContrast)
                {
                    title.ForeColor = Themes.Current.Accent;
                    refresh.Add(delegate { title.ForeColor = Themes.Current.Accent; });
                }
                int top = 28;
                foreach (var choice in category.Items)
                {
                    Bind(panel, choice, 0, top, 242);
                    top += 28;
                }
            }
            var extras = families[3];
            desktopHint = Copy(extras, "The performance panel is in the tray under Desktop.", 0, 61, 230, 54);
            LayoutEffects(false);

            var space = sections[3];
            current = Copy(space, "", 0, 0, 503, 28);
            current.AutoEllipsis = true;
            exception = Check(space, "Pause whenever this app is in front", 1, 32, 502);
            exception.CheckedChanged += delegate
            {
                if (!syncing)
                {
                    rules.Change(target, exception.Checked ? 1 : 0);
                    UpdateView();
                }
            };
            Copy(space,
                 "For game exceptions, use Games and full screen in the tray. " +
                     "Rules apply to apps with the same executable name.",
                 0, 67, 506, 59);
            ActionButton(space, "Startup instructions…", 0, 140, 213, StartupHelp);
            ActionButton(space, "Reset preferences…", 237, 140, 215, delegate {
                if (MessageBox.Show(this,
                                    "Restore " + Themes.All[0].Name + " and Arcane, mute sound and clear app exceptions? " +
                                        "Any manual pause will stay in place.",
                                    "Reset Wisp", MessageBoxButtons.OKCancel, MessageBoxIcon.Question,
                                    MessageBoxDefaultButton.Button2) == DialogResult.OK)
                {
                    Hush();
                    reset();
                    UpdateView();
                }
            });
            Copy(space,
                 "To remove Wisp, quit from the tray, remove any startup shortcut you made " +
                     "and delete the extracted folder.",
                 0, 187, 506, 60);

            var gallery = sections[4];
            spellsList = Put(
                new ListBox { AccessibleName = "Preview an effect", BorderStyle = BorderStyle.None,
                              IntegralHeight = false, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = Px(28),
                              BackColor = SystemInformation.HighContrast ? SystemColors.Window
                                                                         : StudioArt.Paper,
                              ForeColor = ForeColor },
                gallery, 0, 0, 178, 369);
            spellsList.DrawItem += DrawEntry;
            spellsList.Items.AddRange(EffectPreview.InOrder);
            trigger = Copy(gallery, "", 193, 0, 311, 28);
            if (!SystemInformation.HighContrast)
                trigger.ForeColor = Themes.Current.Accent;
            preview = Put(new SpellPreview(options), gallery, 193, 38, 313, 234);
            note = Copy(gallery, "", 193, 278, 313, 85);
            note.TextAlign = ContentAlignment.TopLeft;
            spellsList.SelectedIndexChanged += delegate
            {
                int n = spellsList.SelectedIndex;
                if (n < 0)
                    return;
                var entry = EffectPreview.InOrder[n];
                trigger.Text = entry.Trigger;
                note.Text = Themes.Current.Titles[(int)entry.Id] + "  ·  " + Themes.Current.Notes[(int)entry.Id];
                preview.Choose(entry);
                // Selecting a row shows a still. Playback requires an
                // explicit replay, double-click, Enter or Space.
            };
            spellsList.DoubleClick += delegate
            {
                Play();
            };
            spellsList.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
                {
                    e.SuppressKeyPress = true;
                    Play();
                }
            };
            tryIt = ActionButton(this, "Fast replay", 25, 521, 130, Play);
            stage.ReplayChanged += delegate(bool on)
            {
                if (selected == 0 || selected == 1)
                    tryIt.Text = on ? "Stop replay" : "Fast replay";
            };
            clear = ActionButton(this, "Clear", 301, 521, 82, delegate {
                stage.ResetPage();
                stage.FocusEditor();
            });
            browse = ActionButton(this, "See previews", 190, 521, 165, delegate {
                if (selected == 0)
                    stage.Jump();
                else if (selected == 3)
                    open();
                else if (selected == 4)
                {
                    Page(0);
                    stage.FocusEditor();
                }
                else
                    Page(4);
            });
            stop = ActionButton(this, "Stop preview", 190, 521, 165, delegate {
                preview.Halt();
                preview.Still();
            });
            preview.Changed += delegate
            {
                stop.Visible = selected == 4 && preview.Running;
                browse.Visible = !stop.Visible;
                if (selected == 4)
                    browse.Text = "Practice";
            };
            var close = ActionButton(this, "Done", 401, 521, 130, Close);
            ((StudioButton)close).Primary = true;
            CancelButton = close;
            if (Available.Height < Px(580) && Available.Width >= Px(800))
                ArrangeWide();
            ResumeLayout(false);
            Page(2);
            UpdateView();
            Activated += delegate
            {
                UpdateView();
                if (stage.Visible && stage.Level > 0)
                    stage.MoveLight(false, false, false);
                poll.Start();
            };
            Deactivate += delegate
            {
                poll.Stop();
                stage.ResetPage();
                preview.Halt();
            };
            poll.Interval = 400;
            poll.Tick += delegate
            {
                if (stage.Paused != pause.Checked || stage.Failed || options.Failed ||
                    stage.Intensity != (options.Whisper ? 0 : options.Mode))
                    Adjust();
            };
        }

        void LayoutEffects(bool wide)
        {
            Box(families[0], 0, 0, 244, 196);
            Box(families[1], 262, 0, 244, 196);
            Box(families[2], wide ? 524 : 0, wide ? 0 : 217, 244, 144);
            Box(families[3], wide ? 524 : 262, wide ? 152 : 217, 244, wide ? 101 : 144);
            desktopHint.Visible = !wide;
        }

        internal void ArrangeWide()
        {
            SuspendLayout();
            AutoScrollPosition = Point.Empty;
            wideLayout = true;
            Fit(800, 400);
            Box(heading, 14, 5, 156, 40);
            themes.Location = new Point(Px(278), Px(9));
            Box(pauseNow, 668, 7, 116, 36);
            Box(status, 16, 49, 248, 42);
            int x = Px(278);
            foreach (int i in TabOrder)
            {
                tabs[i].Location = new Point(x, Px(53));
                x += tabs[i].Width + Px(6);
                Box(sections[i], 278, 97, 506, 253);
            }
            Box(stage, 16, 97, 245, 253);
            Box(sections[2], 16, 97, 768, 253);
            LayoutEffects(true);
            Box(sections[4], 16, 97, 768, 253);
            Box(spellsList, 0, 0, 212, 253);
            Box(preview, 226, 0, 312, 253);
            Box(trigger, 552, 45, 216, 42);
            Box(note, 552, 89, 216, 157);
            Box(tryIt, 16, 355, 155, 36);
            Box(browse, 180, 355, 168, 36);
            Box(clear, 358, 355, 95, 36);
            stop.Bounds = browse.Bounds;
            Box((Button)CancelButton, 654, 355, 130, 36);
            ResumeLayout(true);
        }

        void ApplyTheme()
        {
            Hush();
            themes.SelectedIndex = (int)Themes.Current.Id;
            if (!SystemInformation.HighContrast)
                trigger.ForeColor = Themes.Current.Accent;
            int n = spellsList.SelectedIndex;
            spellsList.BeginUpdate();
            spellsList.Items.Clear();
            spellsList.Items.AddRange(EffectPreview.InOrder);
            spellsList.SelectedIndex = n;
            spellsList.EndUpdate();
            UpdateView();
            Invalidate(true);
        }

        void ThemeRow(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0)
                return;
            var theme = Themes.All[e.Index];
            bool highlight = (e.State & DrawItemState.Selected) != 0 &&
                             (e.State & DrawItemState.ComboBoxEdit) == 0;
            using (var bg = new SolidBrush(highlight ? Color.FromArgb(57, 64, 83) : StudioArt.Panel))
                e.Graphics.FillRectangle(bg, e.Bounds);
            var label = e.Bounds;
            int r = Px(4);
            using (var dot = new SolidBrush(theme.Accent))
                e.Graphics.FillEllipse(dot, label.Left + Px(9), label.Top + label.Height / 2 - r, 2 * r, 2 * r);
            label.X += Px(24);
            label.Width -= Px(25);
            TextRenderer.DrawText(e.Graphics, theme.Name, e.Font, label, StudioArt.Text,
                                  TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            e.DrawFocusRectangle();
        }

        void DrawEntry(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0)
                return;
            bool on = (e.State & DrawItemState.Selected) != 0;
            bool high = SystemInformation.HighContrast;
            var ink = high ? e.ForeColor : on ? Themes.Current.Accent : StudioArt.Text;
            using (var b = new SolidBrush(high ? e.BackColor
                                          : on ? StudioArt.Panel
                                               : spellsList.BackColor)) e.Graphics.FillRectangle(b, e.Bounds);
            if (on && !high)
                using (var bar = new SolidBrush(ink))
                    e.Graphics.FillRectangle(bar, e.Bounds.Left, e.Bounds.Top, Px(2), e.Bounds.Height);
            var box = e.Bounds;
            box.X += Px(9);
            box.Width -= Px(11);
            TextRenderer.DrawText(e.Graphics, EffectPreview.InOrder[e.Index].Name, e.Font, box, ink,
                                  TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                                      TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            e.DrawFocusRectangle();
        }

        void ChooseVoice(int id)
        {
            // Choosing a louder mix never fires a preview.
            Hush();
            options.ChooseMix(id);
            UpdateView();
            stage.FocusEditor();
        }

        void Play()
        {
            if (pause.Checked)
                return;
            if (selected == 2)
            {
                Page(0);
                stage.FocusEditor();
            }
            else if (selected == 4)
                preview.Replay();
            else
            {
                stage.ToggleReplay();
            }
        }

        void Bind(Control area, ToolStripMenuItem item, int x, int y, int width)
        {
            var toggle = Check(area, item.Text, x, y, width);
            refresh.Add(delegate {
                string label = EffectLabel(item.ShortcutKeyDisplayString, item.Text);
                toggle.AccessibleName = label;
                toggle.Text = !item.Enabled && item.Tag is string ? (string)item.Tag : label;
                toggle.AccessibleDescription = item.ToolTipText;
                details.SetToolTip(toggle, item.ToolTipText);
                toggle.Checked = item.Checked;
                toggle.Enabled = item.Enabled;
            });
            toggle.CheckedChanged += delegate
            {
                if (!syncing)
                {
                    item.Checked = toggle.Checked;
                    if (selected == 1)
                        Hush();
                    UpdateView();
                }
            };
        }

        internal void Page(int id)
        {
            if (selected != id)
            {
                stage.ResetPage();
                preview.Halt();
            }
            selected = id;
            if (!wideLayout)
            {
                Box(stage, 25, 137, 506, id == 0 ? 182 : 103);
                Box(browse, 164, 521, id == 0 ? 128 : 175, 36);
                stop.Bounds = browse.Bounds;
            }
            clear.Visible = id == 0;
            stage.Visible = id != 4 && id != 2;
            stop.Visible = id == 4 && preview.Running;
            browse.Visible = !stop.Visible;
            browse.Enabled = id != 0 || !pause.Checked;
            browse.Text = id == 0 ? "Full charge" : id == 3 ? "Open playground" : id == 4 ? "Practice" : "See previews";
            tryIt.Text = id == 4 ? "Replay" : id == 2 ? "Try typing" : "Fast replay";
            for (int j = 0; j < tabs.Length; j++)
            {
                SelectButton(tabs[j], id == j);
                sections[j].Visible = j == id;
            }
            if (id == 4)
            {
                if (spellsList.SelectedIndex < 0)
                    spellsList.SelectedIndex = 0;
                spellsList.Focus();
            }
            else if (id == 0)
                stage.FocusEditor();
        }

        internal void Hush()
        {
            stage.Silence();
            preview.Halt();
        }

        internal void UpdateView()
        {
            syncing = true;
            try
            {
                target = rules.Target;
                current.Text = target.Length == 0 ? "Switch to an app and return to add a rule."
                                                  : (pause.Checked ? "Before pause    " : "Last app    ") + target;
                exception.Checked = rules.Rule(target) == 1;
                exception.Visible = target.Length > 0;
                for (int i = 0; i < 3; i++)
                    SelectButton(preset[i], i == options.Mode);
                foreach (var update in refresh)
                    update();
                for (int i = 0; i < mixes.Length; i++)
                    SelectButton(mixes[i], options.Mix == i);
                dial.Value = options.Volume;
                Adjust();
            }
            finally
            {
                syncing = false;
            }
        }

        void Adjust()
        {
            bool paused = pause.Checked;
            pauseNow.Text = paused ? "Resume" : "Pause";
            stage.Paused = paused;
            clear.Enabled = !paused;
            tryIt.Enabled = !paused;
            browse.Enabled = selected != 0 || !paused;
            stage.Intensity = options.Whisper ? 0 : options.Mode;
            stage.Volume = options.Volume;
            stage.Mask = options.Mask;
            stage.Play = !paused && options.Enabled;
            if (paused)
                Hush();
            if (!stage.Play)
                stage.Mute();
            stage.Invalidate();
            volume.Text = "Volume   " + options.Volume + "%";
            string audio = options.SoundLabel(stage.Failed);
            status.Text = (paused ? "Paused" : Themes.Current.Name) + "    ·    " +
                          (options.AutoQuiet ? "Whisper (auto)" : EffectSettings.Names[options.Mode]) +
                          "    ·    " + audio;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                options.Selected -= ApplyTheme;
                details.Dispose();
                poll.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
