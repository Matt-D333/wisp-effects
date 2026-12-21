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
        readonly MagicOptions options;
        readonly ToolStripMenuItem pause;
        readonly FocusRules rules;
        readonly List<Action> refresh = new List<Action>();
        readonly Button[] preset, tabs = new Button[5];
        readonly Panel[] sections = new Panel[5];
        internal readonly SpellPreview preview;
        internal readonly ListBox spellsList;
        readonly Button tryIt, browse, stop;
        internal readonly Button[] mixes = new Button[3];
        readonly Label trigger, note;
        readonly Label status, volume, current;
        readonly TrackBar dial;
        readonly Button pauseNow;
        readonly CheckBox exception;
        readonly Timer poll = new Timer();
        internal readonly Practice stage;
        bool syncing;
        string target = "";
        int selected;

        internal SpellbookPanel(MagicOptions config, ToolStripMenuItem[] switches, ToolStripMenuItem[] spells,
                                ToolStripMenuItem paused, FocusRules policy, Action open, Action reset)
            : base("Wisp  ·  Spellbook", 556, 580)
        {
            options = config;
            pause = paused;
            rules = policy;
            Title(this, "The Spellbook", 22, 13, 300);
            pauseNow = ActionButton(this, "Pause", 416, 17, 116, delegate {
                pause.Checked = !pause.Checked;
                UpdateView();
            });
            status = Copy(this, "", 25, 53, 508, 26);
            var labels = new[] { "Magic", "Sound", "Effects", "Workspace", "Spells" };
            int x = 25;
            foreach (int j in new[] { 0, 4, 1, 2, 3 })
            {
                int id = j, width = j == 3 ? 122 : 90;
                tabs[j] = ActionButton(this, labels[j], x, 86, width, delegate { Page(id); });
                x += width + 6;
                sections[j] = Put(new Panel(), this, 25, j == 4 ? 137 : 255, 506, j == 4 ? 370 : 253);
            }
            stage = Stage(this, 25, 137, 506, 103);
            var magic = sections[0];
            Copy(magic, "Choose how strongly your desktop responds.", 0, 1, 506, 25);
            preset = Presets(magic, 0, 35, 506, delegate(int id) {
                Hush();
                options.Select(id);
                UpdateView();
                stage.Focus();
            });
            Copy(magic,
                 "Whisper keeps things quiet. Arcane gives you the original look. " +
                     "Unleashed adds brighter, broader edges and bolder gestures.",
                 0, 78, 506, 52);
            Bind(magic, options.motion, 0, 139, 350);
            Bind(magic, options.battery, 0, 172, 350);
            Copy(magic, "Both use Whisper when active. Your selection returns automatically.", 0, 202, 506,
                 45);

            var sound = sections[1];
            Bind(sound, options.sound, 0, 0, 186);
            for (int i = 0; i < mixes.Length; i++)
            {
                int id = i;
                mixes[i] = ActionButton(sound, MagicOptions.MixNames[i], 195 + i * 105, 0, 99,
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
            Bind(sound, options.hum, 251, 83, 245);
            Bind(sound, options.cast, 0, 116, 240);
            Bind(sound, options.dust, 251, 116, 245);
            Bind(sound, options.pointer, 0, 149, 240);
            Bind(sound, options.shortcuts, 251, 149, 245);
            Copy(sound,
                 "Mist is soft under music. Veil and Halo have a louder release. " +
                     "Start at low volume, then use Try a cast.",
                 0, 186, 506, 65);

            var effects = sections[2];
            for (int i = 0; i < switches.Length; i++)
                Bind(effects, switches[i], 0, i * 28 - 1, 241);
            for (int i = 0; i < spells.Length; i++)
                Bind(effects, spells[i], 256, i * 28 - 1, 250);
            Copy(effects, "See Spells for previews and shortcuts.", 256, 197, 245, 54);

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
                 "Use Games and full screen in the tray for exceptions. Rules match the " +
                     "app name. If you move the folder, the settings travel with it.",
                 0, 67, 506, 59);
            ActionButton(space, "Start with Windows…", 0, 140, 213, StartupHelp);
            ActionButton(space, "Reset preferences…", 237, 140, 215, delegate {
                if (MessageBox.Show(this,
                                    "Restore Arcane, mute sound and clear app exceptions? " +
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
                new ListBox { AccessibleName = "Choose a spell", BorderStyle = BorderStyle.None,
                              IntegralHeight = false, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = Px(28),
                              BackColor = SystemInformation.HighContrast ? SystemColors.Window
                                                                         : Color.FromArgb(35, 29, 56),
                              ForeColor = ForeColor },
                gallery, 0, 0, 178, 369);
            spellsList.DrawItem += DrawEntry;
            spellsList.Items.AddRange(SpellPreview.Names);
            trigger = Copy(gallery, "", 193, 0, 311, 28);
            if (!SystemInformation.HighContrast)
                trigger.ForeColor = Color.FromArgb(249, 214, 151);
            preview = Put(new SpellPreview(options), gallery, 193, 38, 313, 234);
            note = Copy(gallery, "", 193, 278, 313, 85);
            note.TextAlign = ContentAlignment.TopLeft;
            spellsList.SelectedIndexChanged += delegate
            {
                int n = spellsList.SelectedIndex;
                if (n < 0)
                    return;
                trigger.Text = SpellPreview.Triggers[n];
                note.Text = SpellPreview.Notes[n];
                preview.Choose(n);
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
            tryIt = ActionButton(this, "Try a cast", 25, 521, 155, Play);
            browse = ActionButton(this, "Browse spells", 190, 521, 165, delegate {
                if (selected == 3)
                    open();
                else if (selected == 4)
                {
                    Page(0);
                    stage.Focus();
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
            SelectButton(close, true);
            CancelButton = close;
            Page(0);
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
                stage.LeavePractice();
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

        void DrawEntry(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0)
                return;
            bool on = (e.State & DrawItemState.Selected) != 0;
            bool high = SystemInformation.HighContrast;
            var ink = high ? e.ForeColor : on ? Color.FromArgb(255, 224, 164) : Color.FromArgb(219, 212, 240);
            using (var b = new SolidBrush(high ? e.BackColor
                                          : on ? Color.FromArgb(74, 55, 109)
                                               : spellsList.BackColor)) e.Graphics.FillRectangle(b, e.Bounds);
            if (on && !high)
                e.Graphics.FillRectangle(Brushes.Wheat, e.Bounds.Left, e.Bounds.Top, Px(3), e.Bounds.Height);
            var box = e.Bounds;
            box.X += Px(9);
            box.Width -= Px(11);
            TextRenderer.DrawText(e.Graphics, SpellPreview.Names[e.Index], e.Font, box, ink,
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
            stage.Focus();
        }

        void Play()
        {
            if (pause.Checked)
                return;
            if (selected == 4)
                preview.Replay();
            else
            {
                stage.Focus();
                stage.Replay();
            }
        }

        void Bind(Control area, ToolStripMenuItem item, int x, int y, int width)
        {
            var toggle = Check(area, item.Text, x, y, width);
            refresh.Add(delegate {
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
                Hush();
            selected = id;
            stage.Visible = id != 4;
            stop.Visible = id == 4 && preview.Running;
            browse.Visible = !stop.Visible;
            browse.Text = id == 3 ? "Browser demo" : id == 4 ? "Practice" : "Browse spells";
            tryIt.Text = id == 4 ? "Replay spell" : "Try a cast";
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
                                                  : "Last app    " + target;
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
            tryIt.Enabled = !paused;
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
            string audio = !options.sound.Checked           ? "Sound off"
                           : stage.Failed || options.Failed ? "Output unavailable"
                           : !options.Enabled               ? "Muted"
                                                            : "Sound " + options.Volume + "%";
            status.Text = (paused ? "Paused" : "Magic") + "    ·    " +
                          (options.AutoQuiet ? "Whisper (auto)" : MagicOptions.Names[options.Mode]) +
                          "    ·    " + audio + "    ·    Local controls";
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                poll.Dispose();
            base.Dispose(disposing);
        }
    }
}
