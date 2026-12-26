// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Drawing;

namespace WispDesktop
{
    internal enum SettingsTab
    {
        Effects,
        Practice,
        Spellbook,
        Sound,
        Workspace
    }

    // The live controls operate on the tray's settings directly. Local checks
    // are refreshed on activation so changes from the tray stay in sync.
    internal class SettingsWindow : Folio
    {
        readonly EffectSettings options;
        readonly ToolStripMenuItem pause;
        internal readonly WorkspacePage workspace;
        readonly List<Action> refresh = new List<Action>();
        static readonly SettingsTab[] TabOrder = (SettingsTab[])Enum.GetValues(typeof(SettingsTab));
        readonly ToolTip details = new ToolTip();
        internal readonly Panel[] families = new Panel[4];
        readonly Label desktopHint;
        readonly Button[] preset;
        readonly Dictionary<SettingsTab, Button> tabs = new Dictionary<SettingsTab, Button>();
        readonly Dictionary<SettingsTab, Panel> sections = new Dictionary<SettingsTab, Panel>();
        internal readonly ListBox spellsList;
        readonly Button tryIt, browse, stop, clear;
        internal readonly Button[] mixes = new Button[3];
        readonly Label trigger, note;
        readonly Label heading, status, volume, intensityHint;
        readonly Button surface;
        string shownIntensity;
        readonly TrackBar dial;
        readonly Button pauseNow;
        internal readonly Button Colours;
        internal bool EditingColours { get; private set; }
        readonly Timer poll = new Timer();
        readonly ComboBox themes;
        bool syncing, wideLayout;
        SettingsTab selected;

        internal SettingsWindow(EffectSettings config, EffectGroup[] groups, ToolStripMenuItem paused,
                                FocusRules policy, Action open, Action reset)
            : base("Wisp Settings    —    " + Installation.Current.Label, 556, 580)
        {
            SuspendLayout();
            options = config;
            pause = paused;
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
            Colours = ActionButton(this, "Colours…", 306, 17, 101, delegate {
                if (pause.Checked || EditingColours)
                    return;
                Hush();
                EditingColours = true;
                try
                {
                    ColourEditor.Edit(this, options);
                }
                finally
                {
                    EditingColours = false;
                }
            });
            ((StudioButton)Colours).ShowSwatch = true;
            details.SetToolTip(Colours, "Mix colours and save palettes for this theme.");
            options.Selected += ApplyTheme;
            pauseNow = ActionButton(this, "Pause", 416, 17, 116, delegate {
                pause.Checked = !pause.Checked;
                UpdateView();
            });
            status = Copy(this, "", 25, 53, 508, 26);
            int x = 25;
            foreach (var tab in TabOrder)
            {
                var id = tab;
                int width = id == SettingsTab.Workspace ? 122 : 90;
                tabs[id] = ActionButton(this, id.ToString(), x, 86, width, delegate { ShowPage(id); });
                details.SetToolTip(tabs[id], "Ctrl+Tab moves forward. Ctrl+Shift+Tab goes back.");
                x += width + 6;
            }
            // All tab headers precede every page in the keyboard order.
            foreach (var tab in TabOrder)
            {
                bool full = tab != SettingsTab.Practice && tab != SettingsTab.Sound;
                sections[tab] = Put(new Panel { AccessibleName = tab.ToString() }, this,
                                    25, full ? 137 : 255, 506, full ? 370 : 253);
            }
            PlacePractice(this, 25, 137, 506, 103);
            var practice = sections[SettingsTab.Practice];
            Box(practice, 25, 332, 506, 175);
            Copy(practice, "Effect intensity", 0, 0, 506, 23);
            preset = Presets(practice, 0, 28, 506, delegate(int id) {
                Hush();
                options.Select(id);
                UpdateView();
                Stage.FocusEditor();
            });
            intensityHint = Copy(practice, "", 0, 69, 506, 26);
            Bind(practice, options.motion, 0, 100, 247);
            Bind(practice, options.battery, 255, 100, 249);
            Copy(practice, "Shift+Enter adds a line. Esc clears the text.", 0, 135, 365, 36);
            surface = PageSurface(practice, 376, 135, 130);

            var sound = sections[SettingsTab.Sound];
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
                }, sections[SettingsTab.Effects], 0, 0, 244, 196);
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

            workspace = new WorkspacePage(this, sections[SettingsTab.Workspace], policy, delegate {
                Hush();
                reset();
                UpdateView();
            });

            var gallery = sections[SettingsTab.Spellbook];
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
            PlacePreview(options, gallery, 193, 38, 313, 234);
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
                Preview.Choose(entry);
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
            Stage.ReplayChanged += delegate(bool on)
            {
                if (selected == SettingsTab.Practice || selected == SettingsTab.Sound)
                    tryIt.Text = on ? "Stop replay" : "Fast replay";
            };
            browse = ActionButton(this, "See previews", 190, 521, 165, delegate {
                if (selected == SettingsTab.Practice)
                    Stage.Jump();
                else if (selected == SettingsTab.Workspace)
                    open();
                else if (selected == SettingsTab.Spellbook)
                    ShowPage(SettingsTab.Practice);
                else
                    ShowPage(SettingsTab.Spellbook);
            });
            clear = ActionButton(this, "Clear", 301, 521, 82, delegate {
                Stage.ResetPage();
                Stage.FocusEditor();
            });
            stop = ActionButton(this, "Stop preview", 190, 521, 165, delegate {
                Preview.Halt();
                Preview.Still();
            });
            Preview.Changed += delegate
            {
                stop.Visible = selected == SettingsTab.Spellbook && Preview.Running;
                browse.Visible = !stop.Visible;
                if (selected == SettingsTab.Spellbook)
                    browse.Text = "Practice";
            };
            var close = ActionButton(this, "Done", 401, 521, 130, Close);
            ((StudioButton)close).Primary = true;
            CancelButton = close;
            PlaceColourButton();
            if (Available.Height < Px(580) && Available.Width >= Px(800))
                ArrangeWide();
            ResumeLayout(false);
            ShowPage(SettingsTab.Effects);
            UpdateView();
            Activated += delegate
            {
                UpdateView();
                if (Stage.Visible && Stage.Level > 0)
                    Stage.MoveLight(false, false, false);
                poll.Start();
            };
            Deactivate += delegate
            {
                poll.Stop();
                Stage.ResetPage();
                Preview.Halt();
            };
            poll.Interval = 400;
            poll.Tick += delegate
            {
                if (Stage.Paused != pause.Checked || Stage.Failed || options.Failed ||
                    shownIntensity != options.ActiveIntensity)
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
            PlaceColourButton();
            Box(pauseNow, 668, 7, 116, 36);
            Box(status, 16, 49, 248, 42);
            int x = Px(278);
            foreach (var i in TabOrder)
            {
                tabs[i].Location = new Point(x, Px(53));
                x += tabs[i].Width + Px(6);
                Box(sections[i], 278, 97, 506, 253);
            }
            Box(Stage, 16, 97, 245, 253);
            Box(sections[SettingsTab.Effects], 16, 97, 768, 253);
            LayoutEffects(true);
            Box(sections[SettingsTab.Workspace], 16, 97, 768, 253);
            workspace.ArrangeWide(this);
            Box(sections[SettingsTab.Spellbook], 16, 97, 768, 253);
            Box(spellsList, 0, 0, 212, 253);
            Box(Preview, 226, 0, 312, 253);
            Box(trigger, 552, 45, 216, 42);
            Box(note, 552, 89, 216, 157);
            Box(tryIt, 16, 355, 155, 36);
            Box(browse, 180, 355, 168, 36);
            Box(clear, 358, 355, 95, 36);
            stop.Bounds = browse.Bounds;
            Box((Button)CancelButton, 654, 355, 130, 36);
            ResumeLayout(true);
        }

        void PlaceColourButton()
        {
            bool show = Themes.Current.Design.Colours != null;
            Colours.Visible = show;
            if (wideLayout)
            {
                Box(themes, 278, 9, 212, 32);
                Box(Colours, 502, 7, 132, 36);
            }
            else
            {
                Box(heading, 22, 13, show ? 118 : 158, 40);
                Box(themes, show ? 143 : 187, 19, show ? 153 : 212, 32);
                Box(Colours, 306, 17, 101, 36);
            }
        }

        void ApplyTheme()
        {
            Hush();
            PlaceColourButton();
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
            Stage.FocusEditor();
        }

        void Play()
        {
            if (selected == SettingsTab.Workspace)
            {
                StartupHelp();
                return;
            }
            if (pause.Checked)
                return;
            if (selected == SettingsTab.Effects)
                ShowPage(SettingsTab.Practice);
            else if (selected == SettingsTab.Spellbook)
                Preview.Replay();
            else
            {
                Stage.ToggleReplay();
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
                    if (selected == SettingsTab.Sound)
                        Hush();
                    UpdateView();
                }
            };
        }

        protected override void StepPage(int direction)
        {
            int index = (Array.IndexOf(TabOrder, selected) + direction + TabOrder.Length) % TabOrder.Length;
            var id = TabOrder[index];
            tabs[id].Focus();
            ShowPage(id);
        }

        internal void ShowPage(SettingsTab id)
        {
            if (selected != id)
            {
                Stage.ResetPage();
                Preview.Halt();
            }
            selected = id;
            if (!wideLayout)
            {
                Box(Stage, 25, 137, 506, id == SettingsTab.Practice ? 182 : 103);
                Box(browse, 164, 521, id == SettingsTab.Practice ? 128 : 175, 36);
                stop.Bounds = browse.Bounds;
            }
            clear.Visible = id == SettingsTab.Practice;
            Stage.Visible = id == SettingsTab.Practice || id == SettingsTab.Sound;
            if (id == SettingsTab.Workspace)
                workspace.Update(pause.Checked);
            stop.Visible = id == SettingsTab.Spellbook && Preview.Running;
            browse.Visible = !stop.Visible;
            browse.Enabled = id != SettingsTab.Practice || !pause.Checked;
            browse.Text = id == SettingsTab.Practice ? "Full charge"
                          : id == SettingsTab.Workspace ? "Open playground"
                          : id == SettingsTab.Spellbook ? "Practice" : "See previews";
            tryIt.Enabled = id == SettingsTab.Workspace || !pause.Checked;
            tryIt.Text = id == SettingsTab.Workspace ? "Startup help…"
                         : id == SettingsTab.Spellbook ? "Replay"
                         : id == SettingsTab.Effects ? "Try typing"
                         : Stage.Run.ReplayActive ? "Stop replay" : "Fast replay";
            foreach (var j in TabOrder)
            {
                SelectButton(tabs[j], id == j);
                sections[j].Visible = j == id;
            }
            if (id == SettingsTab.Spellbook)
            {
                if (spellsList.SelectedIndex < 0)
                    spellsList.SelectedIndex = 0;
                spellsList.Focus();
            }
            else if (id == SettingsTab.Practice)
                Stage.FocusEditor();
        }

        internal void Hush()
        {
            Stage.Silence();
            Preview.Halt();
        }

        internal void UpdateView()
        {
            syncing = true;
            try
            {
                if (selected == SettingsTab.Workspace)
                    workspace.Update(pause.Checked);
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
            Colours.Enabled = !paused;
            pauseNow.Text = paused ? "Resume" : "Pause";
            Stage.Paused = paused;
            clear.Enabled = surface.Enabled = !paused;
            tryIt.Enabled = selected == SettingsTab.Workspace || !paused;
            browse.Enabled = selected != SettingsTab.Practice || !paused;
            Stage.Intensity = options.Whisper ? 0 : options.Mode;
            Stage.Volume = options.Volume;
            Stage.Mask = options.Mask;
            Stage.Play = !paused && options.Enabled;
            if (paused)
                Hush();
            if (!Stage.Play)
                Stage.Mute();
            Stage.Invalidate();
            volume.Text = "Volume   " + options.Volume + "%";
            string audio = options.SoundLabel(Stage.Failed);
            shownIntensity = options.ActiveIntensity;
            status.Text = paused ? "Paused    ·    Effects and sound are off" : shownIntensity + "    ·    " + audio;
            intensityHint.Text = options.AutoQuiet && options.Mode != 0
                ? "Whisper is temporary. Your choice is still " + EffectSettings.Names[options.Mode] + "."
                : "Whisper softens effects. Unleashed makes them brighter.";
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
