// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Diagnostics;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WispDesktop
{
    // The practice window has no TrayApp, global input windows, file-backed
    // preferences or automatic path into desktop mode. Everything is local.
    internal class Studio : Folio
    {
        readonly ContextMenuStrip menu = new ContextMenuStrip();
        readonly ToolStripMenuItem legacy = new ToolStripMenuItem();
        internal readonly EffectSettings Options;
        readonly Stopwatch clock = Stopwatch.StartNew();
        readonly Timer poll = new Timer { Interval = 900 };
        readonly ThemeTile[] cards = new ThemeTile[Themes.All.Length];
        readonly Button previousThemes, nextThemes;
        int firstCard, visibleCards;
        internal readonly NavigationPractice Navigation;
        readonly Button practice, navigation, gallery, surface, volume, play, taste;
        internal readonly Button Colours;
        readonly Button[] modes;
        readonly Panel stagePage, galleryPage;
        readonly Label description, trigger, spellTitle, hint, message;
        readonly ListBox list;
        readonly Font brand = new Font("Georgia", 20);
        readonly Font headline = new Font("Segoe UI Semibold", 11);
        readonly Font caption = new Font("Segoe UI", 9);
        readonly Font eyebrow = new Font("Segoe UI Semibold", 9);
        readonly Color paper = StudioArt.Paper, pale = StudioArt.Text;
        readonly Color ink = StudioArt.Panel, muted = Color.FromArgb(174, 181, 204);
        readonly bool contrast = SystemInformation.HighContrast;
        bool viewing, navigating, initialized;
        const int MinWidth = 800, MinHeight = 390;
        readonly bool choosing, previewOnly;
        readonly Preferences draft = new Preferences(null, null);
        System.Threading.Mutex lease;
        internal System.Threading.Mutex TakeLease()
        {
            var result = lease;
            lease = null;
            return result;
        }

        internal Studio(bool chooseTheme = false, bool practiceOnly = false)
            : base(practiceOnly ? "Wisp    ·    Theme practice"
                                : (chooseTheme ? "Wisp Theme Studio" : "Welcome to Wisp") +
                                      "    —    " + Installation.Current.Label,
                   Math.Max(940, Math.Min(1100, 44 + 174 * Themes.All.Length)), 656)
        {
            previewOnly = practiceOnly;
            choosing = chooseTheme || previewOnly;
            SuspendLayout();
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = MinimizeBox = true;
            AutoScrollMinSize = new Size(Px(MinWidth), Px(MinHeight));
            if (!contrast)
            {
                BackColor = paper;
                ForeColor = pale;
            }
            Options = new EffectSettings(menu, draft, legacy, delegate {});
            Options.Refresh(0);
            Options.Switching += Stop;
            var logo = Copy(this, "Wisp", 56, 10, 96, 47);
            logo.Font = brand;
            if (!contrast)
                logo.ForeColor = pale;
            var context = Copy(this, "STUDIO", 140, 16, 76, 36);
            context.Font = eyebrow;
            practice = Key(this, "Practice", delegate { Page(false); });
            navigation = Key(this, "Arrow keys", delegate { Page(false, true); });
            gallery = Key(this, "Spellbook", delegate { Page(true); });
            var desktop = Key(this, previewOnly ? "Done" : choosing ? "Use this theme" : "Start Wisp…", Ask);
            ((StudioButton)desktop).Primary = true;
            desktop.Name = "Desktop";
            previousThemes = Key(this, "‹", delegate { Browse(-1); });
            previousThemes.AccessibleName = "Previous themes";
            for (int i = 0; i < cards.Length; i++)
            {
                var id = Themes.All[i].Id;
                var tile = cards[i] = Put(new ThemeTile(Themes.All[i]), this, 0, 0, 160, 85);
                tile.Click += delegate
                {
                    Pick(id);
                };
            }

            nextThemes = Key(this, "›", delegate { Browse(1); });
            nextThemes.AccessibleName = "More themes";

            stagePage = Put(new Panel(), this, 0, 0, 880, 338);
            PlacePractice(stagePage, 0, 0, 840, 290, headline);
            Navigation =
                Put(new NavigationPractice { Visible = false, Font = caption }, this, 0, 0, 880, 338);
            var replay = Key(stagePage, "Fast replay", Stage.ToggleReplay);
            Stage.ReplayChanged += on => replay.Text = on ? "Stop replay" : "Fast replay";
            replay.Name = "Replay";
            var full = Key(stagePage, "Full charge", Stage.Jump);
            full.Name = "Full";
            var clear = Key(stagePage, "Clear", delegate {
                Stage.ResetPage();
                Stage.FocusEditor();
            });
            clear.Name = "Reset";
            surface = PageSurface(stagePage, 0, 0, 135);
            if (!contrast)
                surface.Font = caption;
            hint = Copy(stagePage, "", 0, 0, 255, 32);
            hint.Font = caption;
            if (!contrast)
                hint.ForeColor = muted;

            galleryPage = Put(new Panel { Visible = false }, this, 0, 0, 880, 338);
            list = Put(new ListBox { AccessibleName = "Interactions", IntegralHeight = false,
                                     DrawMode = DrawMode.OwnerDrawFixed, BorderStyle = BorderStyle.None,
                                     BackColor = contrast ? SystemColors.Window : paper,
                                     ForeColor = contrast ? SystemColors.WindowText : pale },
                       galleryPage, 0, 0, 224, 305);
            list.DrawItem += Row;
            PlacePreview(Options, galleryPage, 0, 0, 305, 290);
            trigger = Copy(galleryPage, "", 0, 0, 224, 28);
            trigger.Font = eyebrow;
            description = Copy(galleryPage, "", 0, 0, 224, 100);
            description.TextAlign = ContentAlignment.TopLeft;
            spellTitle = Copy(galleryPage, "", 0, 0, 224, 32);
            spellTitle.Font = headline;
            play = Key(galleryPage, "Replay", delegate {
                if (Preview.Running)
                {
                    Preview.Halt();
                    Preview.Still();
                }
                else
                    Preview.Replay();
            });
            Preview.Changed += delegate
            {
                play.Text = Preview.Running ? "Stop" : "Replay";
            };
            list.SelectedIndexChanged += delegate
            {
                ShowSpell();
            };
            list.DoubleClick += delegate
            {
                Preview.Replay();
            };
            list.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode != Keys.Enter && e.KeyCode != Keys.Space)
                    return;
                e.SuppressKeyPress = true;
                Preview.Replay();
            };

            modes = new Button[3];
            for (int i = 0; i < modes.Length; i++)
            {
                int v = i;
                modes[i] = Key(this, EffectSettings.Names[i], delegate {
                    Stop();
                    Options.Select(v);
                    RefreshChoices();
                    FocusPage();
                });
            }
            Colours = Key(this, "Colours…", delegate {
                Stop();
                ColourEditor.Edit(this, Options,
                    previewOnly ? "Applies to this preview only."
                    : choosing ? "Save with “Use this theme”." : "Start Wisp to save your colours.");
                RefreshChoices();
                FocusPage();
            });
            ((StudioButton)Colours).ShowSwatch = true;
            volume = Key(this, "Sound off", delegate {
                Stop();
                Options.sound.Checked = !Options.sound.Checked;
                if (Options.sound.Checked && Options.Volume == 0)
                    Options.SetVolume(35);
                RefreshChoices();
                FocusPage();
            });
            taste = Key(this, "Sound settings", delegate {
                Stop();
                Options.sounds.DropDown.Show(taste, new Point(0, 0), ToolStripDropDownDirection.AboveRight);
            });
            Options.audition.Visible = false;
            Options.sounds.DropDown.Closed += delegate
            {
                RefreshChoices();
                if (ContainsFocus)
                    FocusPage();
            };
            message = Copy(this, "", 0, 0, 840, 32);
            message.Font = caption;
            if (!contrast)
                message.ForeColor = muted;
            Options.Selected += RefreshChoices;
            Shown += delegate
            {
                FocusPage();
            };
            Deactivate += delegate
            {
                Stage.ResetPage();
                Stop();
                poll.Stop();
            };
            Activated += delegate
            {
                RefreshChoices();
                poll.Start();
            };
            poll.Tick += delegate
            {
                string intensity = Options.ActiveIntensity;
                Options.Refresh(clock.Elapsed.TotalSeconds);
                if (Options.ActiveIntensity != intensity || Stage.Failed)
                    RefreshChoices();
            };
            FormClosing += delegate
            {
                Stop();
                poll.Stop();
            };
            initialized = true;
            ResumeLayout(false);
            Arrange();
            RevealTheme();
            RefreshChoices();
        }

        protected override void StepPage(int direction)
        {
            int current = viewing ? 2 : navigating ? 1 : 0;
            int next = (current + direction + 3) % 3;
            Page(next == 2, next == 1);
        }

        void Arrange()
        {
            int w = Math.Max(MinWidth, (int)Math.Floor(ClientSize.Width * 96.0 / Px(96)));
            int h = Math.Max(MinHeight, (int)Math.Floor(ClientSize.Height * 96.0 / Px(96)));
            bool shortWindow = h < 515;
            int side = w < 840 ? 16 : 24;
            int span = w - 2 * side;
            Box(practice, w / 2 - 158, 15, 96, 35);
            Box(navigation, w / 2 - 56, 15, 112, 35);
            Box(gallery, w / 2 + 62, 15, 106, 35);
            Box(Controls["Desktop"], w - side - 160, 15, 160, 35);
            int gap = w < 840 ? 8 : 12;
            int top = shortWindow ? 58 : 69, tileHeight = shortWindow ? 56 : 94;
            ArrangeThemes(side, top, span, tileHeight, gap);

            int page = top + tileHeight + (shortWindow ? 9 : 15);
            int controls = h - (shortWindow ? 69 : 86);
            int frame = controls - (shortWindow ? 19 : 26) - page;
            Box(stagePage, side, page, span, frame);
            Box(Navigation, side, page, span, frame);
            Box(galleryPage, side, page, span, frame);
            Box(Stage, 0, 0, span, frame - (shortWindow ? 44 : 52));
            Box(stagePage.Controls["Replay"], 0, frame - 36, 116, 36);
            Box(stagePage.Controls["Full"], 124, frame - 36, 120, 36);
            Box(stagePage.Controls["Reset"], 252, frame - 36, 80, 36);
            Box(hint, 348, frame - 36, span - 495, 36);
            Box(surface, span - 135, frame - 36, 135, 36);
            int sideText = Math.Max(220, Math.Min(308, span / 4));
            Box(list, 0, 0, 197, frame);
            list.ItemHeight = Math.Max(Px(22), Math.Min(Px(38), list.Height / 13));
            Box(Preview, 213, 0, span - 237 - sideText, frame);
            int copyY = Math.Max(2, frame / 2 - 100);
            int replayY = Math.Min(frame - 36, copyY + 202);
            Box(spellTitle, span - sideText, copyY, sideText, 30);
            Box(trigger, span - sideText, copyY + 31, sideText, 34);
            Box(description, span - sideText, copyY + 67, sideText, replayY - copyY - 69);
            Box(play, span - sideText, replayY, sideText, 36);

            for (int i = 0; i < 3; i++)
                Box(modes[i], side + i * 113, controls, 108, 35);
            Box(Colours, side + 339, controls, 108, 35);
            Box(volume, w - side - 307, controls, 149, 35);
            Box(taste, w - side - 150, controls, 150, 35);
            Box(message, side, h - (shortWindow ? 33 : 44), span, 30);
        }

        // One keyboard-accessible row. Measure the names at this DPI before
        // deciding how many fit. Browsing never changes the selected theme.
        void ArrangeThemes(int x, int top, int width, int height, int gap)
        {
            int minimum = 134;
            foreach (var tile in cards)
                minimum = Math.Max(minimum, tile.MinimumSpan(height < 84) + 2);
            bool paging = (width + gap) / (minimum + gap) < cards.Length;
            previousThemes.Visible = nextThemes.Visible = paging;
            if (paging)
            {
                const int edge = 34;
                Box(previousThemes, x, top, edge, height);
                Box(nextThemes, x + width - edge, top, edge, height);
                x += edge + gap;
                width -= 2 * (edge + gap);
            }
            visibleCards = Math.Max(1, Math.Min(cards.Length, (width + gap) / (minimum + gap)));
            firstCard = Math.Max(0, Math.Min(firstCard, cards.Length - visibleCards));
            previousThemes.Enabled = firstCard > 0;
            nextThemes.Enabled = firstCard + visibleCards < cards.Length;
            for (int i = 0; i < cards.Length; i++)
            {
                int offset = i - firstCard;
                bool show = offset >= 0 && offset < visibleCards;
                if (show)
                {
                    int left = (width + gap) * offset / visibleCards;
                    int right = (width + gap) * (offset + 1) / visibleCards;
                    Box(cards[i], x + left, top, right - left - gap, height);
                }
                cards[i].Visible = show;
            }
        }

        void Browse(int direction)
        {
            firstCard += direction * visibleCards;
            Arrange();
            cards[direction > 0 ? firstCard : firstCard + visibleCards - 1].Focus();
        }

        void RevealTheme()
        {
            int i = (int)Themes.Current.Id;
            if (i < firstCard || i >= firstCard + visibleCards)
            {
                firstCard = i;
                Arrange();
            }
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (initialized && WindowState != FormWindowState.Minimized)
            {
                AutoScrollPosition = Point.Empty;
                Arrange();
                RevealTheme();
            }
        }

        Button Key(Control parent, string label, Action run)
        {
            var key = ActionButton(parent, label, 0, 0, 120, run);
            PaintKey(key, false);
            return key;
        }

        void PaintKey(Button key, bool on)
        {
            SelectButton(key, on);
            if (!contrast)
                key.Font = on ? eyebrow : caption;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (!initialized)
                return;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color accent = contrast ? ForeColor : Themes.Current.Accent;
            int y = modes[0].Top - Px(10);
            using (var line = new Pen(contrast ? ForeColor : Color.FromArgb(53, 60, 79)))
                g.DrawLine(line, modes[0].Left, y, taste.Right, y);
            StudioArt.Compass(g, Px(35) + AutoScrollPosition.X, Px(33) + AutoScrollPosition.Y,
                              Px(31), accent, BackColor);
        }

        void Row(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0)
                return;
            bool on = (e.State & DrawItemState.Selected) != 0;
            var b = e.Bounds;
            using (var fill = new SolidBrush(contrast ? e.BackColor
                                             : on     ? ink
                                                      : paper)) e.Graphics.FillRectangle(fill, b);
            Color color = contrast ? e.ForeColor : on ? Themes.Current.Accent : muted;
            var fmt = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;
            TextRenderer.DrawText(e.Graphics, (e.Index + 1).ToString("00"), caption,
                                  new Rectangle(Px(6), b.Y, Px(30), b.Height), color, fmt);
            TextRenderer.DrawText(e.Graphics, EffectPreview.InOrder[e.Index].Name, eyebrow,
                                  new Rectangle(Px(38), b.Y, b.Width - Px(38), b.Height), color, fmt);
            e.DrawFocusRectangle();
        }

        internal void Pick(ThemeId id)
        {
            Options.SetTheme(id);
            RevealTheme();
            FocusPage();
        }

        void ShowSpell()
        {
            int n = list.SelectedIndex;
            if (n < 0)
                return;
            var entry = EffectPreview.InOrder[n];
            spellTitle.Text = Themes.Current.Titles[(int)entry.Id];
            trigger.Text = entry.Trigger;
            if (!contrast)
                trigger.ForeColor = Themes.Current.Accent;
            description.Text = Themes.Current.Notes[(int)entry.Id];
            Preview.Choose(entry);
        }

        void FocusPage()
        {
            if (viewing)
                list.Focus();
            else if (navigating)
                Navigation.Focus();
            else
                Stage.FocusEditor();
        }

        void Stop()
        {
            Stage.Silence();
            Navigation.Stop();
            Preview.Halt();
            Options.Stop();
        }

        internal void Page(bool book, bool nav = false)
        {
            Stop();
            if (book || nav)
                Stage.ResetPage();
            viewing = book;
            navigating = nav && !viewing;
            Navigation.Visible = navigating;
            if (navigating)
                Navigation.ResetView();
            stagePage.Visible = !viewing && !navigating;
            galleryPage.Visible = viewing;
            RefreshChoices();
            FocusPage();
        }

        void RefreshChoices()
        {
            if (!initialized || IsDisposed || Disposing)
                return;
            Stage.Play = Options.Enabled;
            Stage.Volume = Options.Volume;
            Stage.Mask = Options.Mask;
            Stage.Intensity = Options.Whisper ? 0 : Options.Mode;
            Navigation.Intensity = Stage.Intensity;
            Navigation.Invalidate();
            PaintKey(navigation, navigating);
            PaintKey(practice, !viewing && !navigating);
            PaintKey(gallery, viewing);
            Colours.Visible = Themes.Current.Design.Colours != null;
            Colours.Invalidate();
            PaintKey(volume, Options.sound.Checked);
            PaintKey(play, true);
            volume.Text = Options.SoundLabel(Stage.Failed);
            for (int i = 0; i < modes.Length; i++)
                PaintKey(modes[i], i == Options.Mode);
            foreach (var card in cards)
                card.RefreshTheme();
            if (viewing)
            {
                int n = Math.Max(0, list.SelectedIndex);
                list.BeginUpdate();
                list.Items.Clear();
                list.Items.AddRange(EffectPreview.InOrder);
                list.SelectedIndex = n;
                list.EndUpdate();
            }
            hint.Text = "Shift + Enter adds a line.";
            message.Text = (Options.AutoQuiet ? Options.ActiveIntensity + "    ·    " : "") +
                           (previewOnly ? "Practice only.   " : choosing ? "Your theme and colours carry over.   "
                                     : "Desktop effects are off.   ") +
                           (navigating ? "Settings → Effects → Typing magic → Caret movement."
                            : viewing  ? "Choose an action, then press Replay."
                                       : "Text stays here.   Esc clears it.");
            Stage.Invalidate();
            Invalidate();
        }

        // Choosing a colour in Studio is a draft. Closing the window without
        // "Use this theme" must restore both the artist and the active theme.
        internal static ThemeId ChooseTheme(Func<Studio, DialogResult> show,
                                             EffectSettings live = null)
        {
            var original = Themes.Current.Id;
            var before = Array.ConvertAll(Themes.All, t => t.Design.Colours);
            ThemeId selected = original;
            ColourRecipe[] chosen = null;
            try
            {
                using (var studio = new Studio(true))
                {
                    if (live != null)
                        studio.draft.Palettes = new SavedPalettes(live.Palettes);
                    if (show(studio) == DialogResult.OK)
                    {
                        chosen = Array.ConvertAll(Themes.All, t => t.Design.Colours);
                        selected = Themes.Current.Id;
                        if (live != null)
                            live.KeepPalettes(studio.draft.Palettes);
                    }
                }
            }
            finally
            {
                foreach (var theme in Themes.All)
                    theme.SetColours(before[(int)theme.Id]);
                Themes.Use(original);
            }
            if (chosen != null && live != null)
                foreach (var theme in Themes.All)
                    if (chosen[(int)theme.Id] != null && !chosen[(int)theme.Id].Matches(before[(int)theme.Id]))
                        live.SetColours(theme, chosen[(int)theme.Id]);
            return selected;
        }

        internal bool Accept(string path, DialogResult consent)
        {
            if (choosing || consent != DialogResult.OK)
                return false;
            Options.sound.Checked = false;
            draft.Create(path);
            return true;
        }

        void Ask()
        {
            Stop();
            if (choosing)
            {
                DialogResult = DialogResult.OK;
                Close();
                return;
            }
            var gate = Program.TryLease(Program.DesktopName);
            if (gate == null)
            {
                message.Text =
                    "Another Wisp may be running. Quit it from its tray first, or stay here in practice.";
                FocusPage();
                return;
            }
            try
            {
                var consent = MessageBox.Show(
                    this,
                    "Wisp reacts to your keyboard and mouse across apps. It runs locally and never saves " +
                        "or sends what you type.\n\n" +
                        "Next time, Wisp opens in the tray by the clock. Click the star to pause or resume, " +
                        "or right-click for Settings or Quit.",
                    "Start Wisp with " + Themes.Current.Name + "?", MessageBoxButtons.OKCancel,
                    MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
                if (!Accept(Installation.Current.SettingsPath, consent))
                    return;
                lease = gate;
                gate = null;
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception problem)
            {
                if (!(problem is IOException) && !(problem is UnauthorizedAccessException))
                    throw;
                string help = Installation.Current.Packaged
                    ? "Windows could not save your settings. Check your available disk space and try again."
                    : "Unable to create Wisp.preferences.txt. Extract the ZIP into a new writable folder.";
                MessageBox.Show(this, help + " Existing preferences have been left alone.",
                                "Wisp couldn’t start", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                FocusPage();
            }
            finally
            {
                if (gate != null)
                    gate.Dispose();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                initialized = false;
                poll.Dispose();
                if (lease != null)
                    lease.Dispose();
                Options.Dispose();
                legacy.Dispose();
                menu.Dispose();
                headline.Dispose();
                caption.Dispose();
                brand.Dispose();
                eyebrow.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
