// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace WispDesktop
{
    internal sealed partial class TrayApp
    {
        sealed class SilentPanel : SettingsWindow
        {
            internal SilentPanel(TrayApp app)
                : base(app.options, app.groups, app.pause, app.focusRules, delegate {},
                       app.RestoreDefaults)
            {
            }

            internal void ActivatePanel() { OnActivated(EventArgs.Empty); }
            internal void DeactivatePanel() { OnDeactivate(EventArgs.Empty); }
            internal void ClosePanel() { OnFormClosed(new FormClosedEventArgs(CloseReason.UserClosing)); }

            internal void PageKey(Keys keys)
            {
                var msg = Message.Create(Handle, 0x100, (IntPtr)(keys & Keys.KeyCode), (IntPtr)1);
                if (!ProcessCmdKey(ref msg, keys))
                    throw new InvalidOperationException("Unhandled local command " + keys);
            }

            protected override bool ShowWithoutActivation
            {
                get {
                    return true;
                }
            }
        }

        internal static void VerifyUpgrade(string folder)
        {
            string path = Path.Combine(folder, "upgrade-" + Guid.NewGuid().ToString("N") + ".txt");
            try
            {
                using (var studio = new Studio())
                {
                    studio.Pick(ThemeId.Blossom);
                    studio.Options.Select(2);
                    studio.Options.SetVolume(15);
                    studio.Options.ChooseMix(2);
                    studio.Options.sound.Checked = true;
                    if (studio.Accept(path, DialogResult.Cancel) || File.Exists(path))
                        throw new InvalidOperationException("Cancel created preferences");
                    if (!studio.Accept(path, DialogResult.OK) || !Welcome.Recognised(path))
                        throw new InvalidOperationException("Missing first-launch preferences");
                    var original = File.ReadAllText(path);
                    studio.Pick(ThemeId.Glitch);
                    try
                    {
                        studio.Accept(path, DialogResult.OK);
                        throw new InvalidOperationException("Second studio replaced preferences");
                    }
                    catch (IOException)
                    {
                        if (original != File.ReadAllText(path))
                            throw new InvalidOperationException("Preferences changed after a failed start");
                    }
                }

                Themes.Use(ThemeId.Magic);
                using (var app = OfflineTray(path))
                {
                    foreach (var response in new[] { DialogResult.Cancel, DialogResult.OK })
                    {
                        var before = File.ReadAllText(path);
                        var choice = Studio.ChooseTheme(studio => {
                            studio.Pick(ThemeId.Warlord);
                            studio.Options.sound.Checked = true;
                            studio.Options.Select(0);
                            if (studio.Accept(path, DialogResult.OK) || studio.TakeLease() != null)
                                throw new InvalidOperationException("Preview attempted startup");
                            return response;
                        });
                        if (Themes.Current.Id != ThemeId.Blossom || File.ReadAllText(path) != before ||
                            choice != (response == DialogResult.OK ? ThemeId.Warlord : ThemeId.Blossom))
                            throw new InvalidOperationException("Studio leaked a preview choice");
                        app.options.SetTheme(choice);
                    }
                    if (!app.prefs.Loaded || Themes.Current.Id != ThemeId.Warlord || app.options.Enabled ||
                        app.options.Mode != 2 || app.options.Mix != 2 || app.options.Volume != 15 ||
                        app.options.sound.Checked || !app.caretMovement.Checked || app.rhythm.Listening ||
                        app.buttons.Registered || app.options.Started)
                        throw new InvalidOperationException("Studio choices or safe defaults lost");
                }

                var until = DateTime.UtcNow.AddHours(1);
                using (var app = OfflineTray(path))
                    if (Themes.Current.Id != ThemeId.Warlord || app.options.Mode != 2 || app.options.Enabled)
                        throw new InvalidOperationException("Theme-only change lost on restart");

                Welcome.Write(path, new[] { "Typing glints=0", "Enable sound=1", "Sound volume=30",
                                            "Intensity=0", "Sound mix=1", "Shortcut spells=1",
                                            "Fullscreen policy=2", "app.sample-terminal=pause",
                                            "Pause until UTC=" + until.Ticks });
                // Missing keys inherit the current default. Both saved choices must survive
                // restarts and theme changes, including a choice made in an older version.
                bool follow = true;
                foreach (var style in Themes.All)
                {
                    Themes.Use(ThemeId.Blossom);
                    using (var app = OfflineTray(path))
                    {
                        if (!app.prefs.Loaded || Themes.Current != style || app.newLetters.Checked ||
                            !app.options.sound.Checked || !app.options.shortcuts.Checked ||
                            app.options.Mode != 0 || app.options.Mix != 1 || app.options.Volume != 30 ||
                            app.prefs.FullMode() != 2 || app.focusRules.Rule("Sample-Terminal") != 1 ||
                            !app.pause.Checked || app.pauseUntil != until || app.options.Started ||
                            app.rhythm.Listening || app.buttons.Registered ||
                            app.caretMovement.Checked != follow)
                            throw new InvalidOperationException(style.Name + " lost saved settings");
                        follow = !follow;
                        app.caretMovement.Checked = follow;
                        app.options.SetTheme((ThemeId)(((int)style.Id + 1) % Themes.All.Length));
                    }
                }
                Welcome.Write(path, new[] { "Theme=Magic", "Silent text navigation=0", "app.sample-terminal=pause" });
                using (var app = OfflineTray(path))
                {
                    if (app.caretMovement.Checked || app.focusRules.Rule("sample-terminal") != 1)
                        throw new InvalidOperationException("The previous navigation opt-out was lost");
                    app.options.SetTheme(ThemeId.Glitch);
                    app.PauseFor(0, DateTime.UtcNow);
                    app.RestoreDefaults();
                }
                using (var app = OfflineTray(path))
                {
                    if (Themes.Current.Id != ThemeId.Magic || !app.pause.Checked || !app.caretMovement.Checked ||
                        app.options.Enabled || app.options.Started || app.rhythm.Listening || app.rhythm.follow ||
                        app.focusRules.Rule("sample-terminal") != 0)
                        throw new InvalidOperationException("Reset lost pause or kept a custom setting");
                }
                Welcome.Write(path, new[] { "Theme=Unrecognised", "app.synthetic=pause" });
                using (var app = OfflineTray(path))
                    if (Themes.Current.Id != ThemeId.Magic || app.focusRules.Rule("synthetic") != 1)
                        throw new InvalidOperationException("Unknown theme affected other settings");
                Console.WriteLine("Studio, cancellation, sound defaults, 1.20.2 upgrade, all " +
                                  "theme restarts, caret defaults, saved choices, exclusions and saved pauses passed");
            }
            finally
            {
                if (File.Exists(path))
                    File.Delete(path);
                Themes.Use(ThemeId.Magic);
            }
        }

        static void SettingsLifetime(TrayApp app)
        {
            // Drive the real tray subscriptions without consulting the foreground desktop.
            var changes = new System.Collections.Generic.List<bool>();
            using (var first = new SilentPanel(app))
            using (var next = new SilentPanel(app))
            {
                var about = app.menu.Items.OfType<ToolStripMenuItem>().Single(item => item.Text == "About Wisp");
                string label = Installation.Current.Label;
                if (!first.Text.Contains(label) || !about.ShowShortcutKeys ||
                    about.ShortcutKeyDisplayString != label || about.AccessibleDescription != label)
                    throw new InvalidOperationException("Edition missing from Settings or the tray menu");
                app.BindControls(first, changes.Add);
                first.ActivatePanel();
                first.DeactivatePanel();
                first.ActivatePanel();
                first.ClosePanel();
                if (app.controls != null || !changes.SequenceEqual(new[] { true, false, true, false }))
                    throw new InvalidOperationException("Settings did not release inspection on close");

                first.DeactivatePanel();
                app.BindControls(next, changes.Add);
                next.ActivatePanel();
                first.DeactivatePanel();
                first.ActivatePanel();
                first.ClosePanel();
                if (app.controls != next || changes.Count != 5 || !changes[4])
                    throw new InvalidOperationException("A closed Settings window changed the reopened one");

                next.ClosePanel();
                next.DeactivatePanel();
                if (app.controls != null || changes.Count != 6 || changes[5])
                    throw new InvalidOperationException("Late deactivation resumed desktop input twice");
            }
        }

        static TrayApp OfflineTray(string file)
        {
            return new TrayApp(file, new Rhythm(on => true, k => 0),
                               new Buttons(false, on => true, on => true));
        }

        static void WorkspaceChecks(TrayApp app, SilentPanel panel, string folder)
        {
            panel.ShowPage(SettingsTab.Workspace);
            var page = panel.workspace;
            if (page.entries.Items.Count != 0 || page.remove.Enabled || panel.Stage.Visible)
                throw new InvalidOperationException("Workspace showed unconfigured apps or a hidden action");
            app.focusRules.Change("Sample-Editor", 1);
            app.focusRules.Change("Another-Example", 2);
            panel.UpdateView();
            if (page.entries.Items.Count != 2 || page.remove.Enabled ||
                page.entries.Items[0].ToString() != "Allow    ·    another-example" ||
                page.entries.Items[1].ToString() != "Pause    ·    sample-editor")
                throw new InvalidOperationException("Saved app rules are missing, unsorted or actionable too soon");
            page.entries.SelectedIndex = 1;
            panel.UpdateView();
            if (!page.remove.Enabled || page.entries.SelectedIndex != 1)
                throw new InvalidOperationException("Workspace lost the selected rule");
            using (var picture = new Bitmap(panel.Width, panel.Height))
            {
                panel.DrawToBitmap(picture, new Rectangle(Point.Empty, picture.Size));
                picture.Save(Path.Combine(folder, "App-rules.png"), ImageFormat.Png);
            }
            page.RemoveSelected(name => false);
            if (app.focusRules.Rule("Sample-Editor") != 1)
                throw new InvalidOperationException("Cancelling removed an app rule");
            page.RemoveSelected(name => {
                app.focusRules.Change(name, 2);
                return true;
            });
            if (app.focusRules.Rule("Sample-Editor") != 2 || page.remove.Enabled)
                throw new InvalidOperationException("Confirmation removed a newer rule");
            page.entries.SelectedIndex = 1;
            page.RemoveSelected(name => name == "sample-editor");
            if (app.focusRules.Rule("Sample-Editor") != 0 || app.focusRules.Rule("Another-Example") != 2)
                throw new InvalidOperationException("Wrong app rule removed");
            page.entries.SelectedIndex = 0;
            page.RemoveSelected(name => true);
            if (page.entries.Visible || page.remove.Visible || app.focusRules.SavedApps().Length != 0)
                throw new InvalidOperationException("Empty rules list stayed active");
            Console.WriteLine("Workspace sorting, selection, cancellation, changed policy and removal passed");
        }

        static void EffectSwitches(TrayApp app, SilentPanel panel)
        {
            var order = new[] { "Typing magic", "Cursor magic", "Spell magic", "Desktop" };
            var expected = new[] {
                new[] { app.newLetters, app.interactions.deletions, app.caretMovement, app.textSelection,
                        app.chargeWhileTyping, app.releaseOnEnter },
                new[] { app.pointerTrail, app.clicks, app.varyClicks, app.dragTrail,
                        app.interactions.scroll, app.interactions.crossDisplays },
                new[] { app.interactions.copyPaste, app.interactions.undo, app.interactions.save, app.interactions.switchApps },
                new[] { app.taskbarArtwork }
            };
            panel.ShowPage(SettingsTab.Effects);
            var first = Themes.Current.Id;
            if (app.options.keys.Text != app.newLetters.Text ||
                app.options.deletions.Text != app.interactions.deletions.Text ||
                app.options.hum.Text != app.chargeWhileTyping.Text ||
                app.options.cast.Text != app.releaseOnEnter.Text ||
                app.options.pointer.Text != order[1] || app.options.shortcuts.Text != order[2])
                throw new InvalidOperationException("The Sound and Effects labels disagree");
            var labels = new string[17];
            int total = 0;
            foreach (var style in Themes.All)
            {
                app.options.SetTheme(style.Id);
                panel.UpdateView();
                StudioChecks.CheckBounds(panel);
                int seen = 0;
                for (int k = 0; k < order.Length; k++)
                {
                    var box = panel.families[k];
                    var menu = app.groups[k].Menu;
                    var items = box.Controls.OfType<CheckBox>().OrderBy(c => c.TabIndex).ToArray();
                    if (box.AccessibleName != order[k] || menu.Text != order[k] ||
                        items.Length != expected[k].Length)
                        throw new InvalidOperationException("Effect group mismatch in " + order[k]);
                    for (int i = 0; i < items.Length; i++)
                    {
                        var item = items[i];
                        var option = expected[k][i];
                        if (menu.DropDownItems[i] != option || item.Checked != option.Checked ||
                            item.Enabled != option.Enabled || !item.Visible || !item.TabStop ||
                            string.IsNullOrEmpty(item.AccessibleName))
                            throw new InvalidOperationException("Missing control for " + option.Text);
                        if (labels[seen] == null)
                            labels[seen] = item.Text;
                        if (item.Text != labels[seen++])
                            throw new InvalidOperationException("Switch renamed by " + style.Name);
                        bool old = option.Checked;
                        item.Checked = !old;
                        if (option.Checked == old)
                            throw new InvalidOperationException("Switch disconnected from " + option.Text);
                        option.PerformClick();
                        panel.UpdateView();
                        if (item.Checked != old)
                            throw new InvalidOperationException("Tray control disconnected from " + item.Text);
                    }
                }
                if (seen != 17 || labels.Distinct().Count() != seen || app.rhythm.Listening ||
                    app.buttons.Registered || app.options.Started)
                    throw new InvalidOperationException("Unexpected switches or active session");
                total += seen;
                panel.ShowPage(SettingsTab.Spellbook);
                for (int i = 0; i < EffectPreview.InOrder.Length; i++)
                {
                    var entry = EffectPreview.InOrder[i];
                    panel.spellsList.SelectedIndex = i;
                    if (panel.Preview.Running || panel.Preview.AccessibleName != entry.Name + " preview" ||
                        panel.spellsList.Items[i] != entry)
                        throw new InvalidOperationException("Wrong Spellbook page for " + entry.Name);
                }
                panel.ShowPage(SettingsTab.Effects);
            }
            panel.spellsList.SelectedIndex = 0;
            app.options.SetTheme(first);
            panel.UpdateView();
            Console.WriteLine("Settings and tray matched for {0} switches and all previews", total);
        }

        static int Controls(string folder, string file)
        {
            Welcome.Write(file, new[] { "Intensity=1", "Enable sound=0" });
            using (var app = new TrayApp(file))
            {
                var o = app.options;
                if (o.Mode != 1 || o.Volume != 35 || o.Enabled || o.Mask != SoundMixer.Default || o.Started ||
                    !o.motion.Checked || o.battery.Checked)
                    return 576;
                o.Listen((IntPtr)8, 1, true, true, false, .8, .75);
                if (o.Started)
                    return 577;
                o.choices[2].PerformClick();
                o.sound.PerformClick();
                o.deletions.PerformClick();
                o.hum.PerformClick();
                o.battery.PerformClick();
                o.motion.PerformClick();
                o.SetVolume(73);
                if (!o.Enabled || !o.Strong || o.Mask != (SoundMixer.Keys | SoundMixer.Cast | SoundMixer.Mist))
                    return 578;
                o.keys.PerformClick();
                o.cast.PerformClick();
                if (o.Enabled || o.sounds.Text != "Sound muted" || o.Volume != 73)
                    throw new InvalidOperationException("Empty sound categories showed an active volume");
                o.keys.PerformClick();
                o.cast.PerformClick();
                if (o.sounds.Text != "Sound 73%" || o.SoundLabel(true) != "Sound unavailable")
                    throw new InvalidOperationException("Active sound label lost its volume or failure state");
                o.SetVolume(0);
                if (o.sounds.Text != "Sound muted")
                    throw new InvalidOperationException("Zero volume showed active audio");
                o.SetVolume(73);
                o.Listen((IntPtr)8, 1.5, true, true, true, 1, 1);
                o.Listen((IntPtr)8, 1.6, true, true, false, 1, 1);
                if (o.Started)
                    return 579;
                o.pointer.PerformClick();
                o.shortcuts.PerformClick();
                o.mixes[2].PerformClick();
                if (o.Mask !=
                    (SoundMixer.Keys | SoundMixer.Cast | SoundMixer.Halo | SoundMixer.Pointer | SoundMixer.Shortcuts))
                    return 595;
                app.focusRules.Change("practice-editor", 1);
                app.dragTrail.PerformClick();
            }
            using (var app = new TrayApp(file))
            {
                var o = app.options;
                if (o.Mode != 2 || o.Volume != 73 || !o.Enabled || !o.battery.Checked || o.motion.Checked ||
                    o.Mask != (SoundMixer.Keys | SoundMixer.Cast | SoundMixer.Halo | SoundMixer.Pointer |
                               SoundMixer.Shortcuts) ||
                    app.focusRules.Rule("practice-editor") != 1)
                    return 580;
                var now = DateTime.UtcNow;
                foreach (int minutes in new[] { 15, 60 })
                {
                    app.PauseFor(minutes, now);
                    app.Expire(now.AddSeconds(minutes * 60 - 1));
                    if (!app.pause.Checked || app.rhythm.Listening || o.Started)
                        return 581;
                    app.Expire(now.AddMinutes(minutes));
                    if (app.pause.Checked || app.pauseUntil != DateTime.MinValue)
                        return 582;
                }
                app.PauseFor(0, now);
                app.Expire(now.AddDays(4));
                if (!app.pause.Checked)
                    return 583;
                app.RestoreDefaults();
                if (o.Mode != 1 || o.Enabled || o.Mask != SoundMixer.Default || !app.pause.Checked ||
                    o.Volume != 35 || !app.dragTrail.Checked || app.focusRules.Rule("practice-editor") != 0)
                    return 584;
                app.pause.PerformClick();
                using (var panel = new SilentPanel(app))
                {
                    panel.StartPosition = FormStartPosition.Manual;
                    panel.ShowInTaskbar = false;
                    panel.Location = new Point(-16000, -16000);
                    panel.Show();
                    panel.PerformLayout();
                    if (panel.Stage.Play || panel.Stage.Paused || o.Started)
                        return 585;
                    EffectSwitches(app, panel);
                    WorkspaceChecks(app, panel, folder);
                    foreach (SettingsTab tab in Enum.GetValues(typeof(SettingsTab)))
                    {
                        panel.ShowPage(tab);
                        panel.UpdateView();
                        StudioChecks.CheckBounds(panel);
                        if (tab == SettingsTab.Practice)
                            panel.Stage.Editor.TypeSample("A little light follows every key.");
                        else if (panel.Stage.Editor.TextLength != 0)
                            throw new InvalidOperationException("Practice text survived in another tab");
                        using (var picture = new Bitmap(panel.Width, panel.Height))
                        {
                            panel.DrawToBitmap(picture, new Rectangle(Point.Empty, picture.Size));
                            picture.Save(Path.Combine(folder, "Settings-" + tab + ".png"), ImageFormat.Png);
                        }
                    }
                    panel.ShowPage(SettingsTab.Effects);
                    var effects = panel.Controls.OfType<Button>().Single(b => b.Text == "Effects");
                    if (panel.GetNextControl(effects, true).Text != "Practice")
                        throw new InvalidOperationException("Tab should reach Practice before effect toggles");
                    panel.PageKey(Keys.Control | Keys.Tab);
                    const string sample = "Temporary practice line";
                    panel.Stage.Editor.TypeSample(sample);
                    var surface = panel.Controls.OfType<Panel>().SelectMany(p => p.Controls.OfType<Button>())
                                       .Single(b => b.Text == "Light page");
                    surface.PerformClick();
                    if (!panel.Stage.Light || panel.Stage.Editor.TextLength != sample.Length ||
                        surface.Text != "Dark page" || panel.Stage.AudioStarted)
                        throw new InvalidOperationException("Light page lost the practice sample");
                    var savedTheme = Themes.Current.Id;
                    foreach (var style in Themes.All)
                    {
                        o.SetTheme(style.Id);
                        if (panel.Stage.Editor.TextLength != sample.Length || !panel.Stage.Light ||
                            panel.Stage.AudioStarted || panel.Preview.Running)
                            throw new InvalidOperationException("Changing theme lost the sample or started a replay");
                    }
                    o.SetTheme(savedTheme);
                    surface.PerformClick();
                    if (panel.Stage.Light || panel.Stage.Editor.TextLength != sample.Length)
                        throw new InvalidOperationException("Dark page lost the practice sample");
                    foreach (var reduced in new[] { false, true, false })
                    {
                        o.ApplyLimits(reduced, true);
                        panel.UpdateView();
                        var label = reduced ? "Whisper (reduced motion)" : "Whisper (battery)";
                        if (o.ActiveIntensity != label || !o.intensity.Text.Contains(label) ||
                            !panel.Controls.OfType<Label>().Any(text => text.Text.StartsWith(label)) ||
                            panel.Stage.Intensity != 0 || o.Mode != 1 || !o.choices[1].Checked)
                            throw new InvalidOperationException("Stale reason or changed intensity " + label);
                    }
                    o.ApplyLimits(false, false);
                    panel.UpdateView();
                    if (o.ActiveIntensity != "Arcane" || panel.Stage.Intensity != 1)
                        throw new InvalidOperationException("Settings did not restore Arcane");
                    var buttons = panel.Controls.OfType<Button>().Where(b => b.Visible)
                                       .OrderBy(b => b.TabIndex).Select(b => b.Text).ToList();
                    if (!panel.Stage.Visible || buttons.IndexOf("Fast replay") < 0 ||
                        buttons.IndexOf("Full charge") != buttons.IndexOf("Fast replay") + 1 ||
                        buttons.IndexOf("Clear") != buttons.IndexOf("Full charge") + 1)
                        throw new InvalidOperationException("Practice footer and Tab order must agree");
                    panel.Stage.Editor.Press(Keys.Control | Keys.Tab);
                    if (!panel.Preview.Visible || panel.Stage.Editor.TextLength != 0 || panel.Preview.Running)
                        throw new InvalidOperationException("Page change should clear the editor and show a still");
                    panel.Preview.Replay();
                    panel.PageKey(Keys.Escape);
                    if (!panel.Visible || panel.Preview.Running)
                        throw new InvalidOperationException("Escape should stop the Settings replay");
                    panel.PageKey(Keys.Control | Keys.Tab);
                    if (!panel.mixes[0].Visible)
                        throw new InvalidOperationException("Sound tab missing");
                    panel.PageKey(Keys.Control | Keys.Tab);
                    panel.PageKey(Keys.Control | Keys.Tab);
                    if (!panel.families[0].Visible)
                        throw new InvalidOperationException("Ctrl+Tab should wrap to Effects");
                    panel.PageKey(Keys.Control | Keys.Shift | Keys.Tab);
                    panel.PageKey(Keys.Control | Keys.Shift | Keys.Tab);
                    if (!panel.mixes[0].Visible)
                        throw new InvalidOperationException("Reverse tab order");
                    panel.mixes[2].PerformClick();
                    if (o.Mix != 2 || o.Enabled || o.Started ||
                        panel.Stage.Mask != (SoundMixer.All | SoundMixer.Halo))
                        return 596;
                    panel.mixes[1].PerformClick();
                    if (o.Mix != 1 || o.Started || panel.Stage.Mask != SoundMixer.All)
                        return 597;
                    panel.mixes[0].PerformClick();
                    if (o.Mix != 0 || panel.Stage.Mask != SoundMixer.Default || o.Started)
                        return 598;
                    o.sound.Checked = true;
                    panel.UpdateView();
                    foreach (var item in panel.mixes)
                    {
                        item.PerformClick();
                        if (panel.Stage.AudioStarted || panel.Stage.Level != 0 || o.Started)
                            return 599;
                    }
                    o.sound.Checked = false;
                    panel.UpdateView();
                    panel.Stage.MoveLight(false, false, true);
                    panel.Hush();
                    panel.ShowPage(SettingsTab.Spellbook);
                    if (panel.spellsList.Items.Count != 13 || panel.Stage.Visible || panel.Preview.Running)
                        return 629;
                    for (int n = 0; n < 13; n++)
                    {
                        panel.spellsList.SelectedIndex = n;
                        if (panel.Preview.Running)
                            return 657;
                        panel.PerformLayout();
                        using (var shot = new Bitmap(panel.Width, panel.Height))
                        {
                            panel.DrawToBitmap(shot, new Rectangle(Point.Empty, shot.Size));
                            shot.Save(Path.Combine(folder, "Spells-" + n + ".png"), ImageFormat.Png);
                        }
                    }
                    panel.Preview.Replay();
                    if (!panel.Preview.Running || app.rhythm.Listening || app.buttons.Registered)
                        return 655;
                    panel.ShowPage(SettingsTab.Practice);
                    if (panel.Preview.Running || !panel.Stage.Visible)
                        return 656;
                    if (panel.Px(800) <= panel.Available.Width && panel.Px(400) <= panel.Available.Height)
                    {
                        panel.ArrangeWide();
                        foreach (SettingsTab page in Enum.GetValues(typeof(SettingsTab)))
                        {
                            panel.ShowPage(page);
                            StudioChecks.CheckBounds(panel);
                            if (page == SettingsTab.Effects || page == SettingsTab.Workspace || page == SettingsTab.Practice)
                            {
                                using (var wide = new Bitmap(panel.Width, panel.Height))
                                {
                                    panel.DrawToBitmap(wide, new Rectangle(Point.Empty, wide.Size));
                                    wide.Save(Path.Combine(folder, page + "-wide.png"), ImageFormat.Png);
                                }
                            }
                        }
                    }
                    panel.Close();
                }
            }
            using (var app = new TrayApp(file))
            {
                if (app.options.sound.Checked || app.options.Mode != 1 || app.options.Volume != 35 ||
                    app.focusRules.Rule("practice-editor") != 0 || app.options.Started)
                    return 586;
            }
            Console.WriteLine(
                "Onboarding, presets, protected input, sound defaults, timed pause and reset passed");
            return 0;
        }

        // Exercise the same menu commands and settings as the app, without displaying a
        // duplicate tray icon, launching a browser or writing to a user's preferences.
        internal static int VerifySession(string folder, bool desktop)
        {
            string file = Path.Combine(folder, "session-" + Guid.NewGuid().ToString("N") + ".txt");
            try
            {
                int verified = Controls(folder, file);
                if (verified != 0)
                    return verified;
                Welcome.Write(file, new[] { "Subtle mode=1", "Unused option=1" });
                using (var first = new TrayApp(file))
                {
                    if (first.tray.Visible || first.timer.Enabled || first.buttons.Registered ||
                        first.rhythm.Listening || !first.light.Checked || first.pinned.Checked)
                        return 521;
                    first.pinned.PerformClick();
                    first.atTop.PerformClick();
                    first.dragTrail.PerformClick();
                    if (first.textSelection.Enabled)
                        return 560;
                    first.dragTrail.PerformClick();
                    if (!first.textSelection.Enabled)
                        return 561;
                    first.textSelection.PerformClick();
                    first.clicks.PerformClick();
                    first.newLetters.PerformClick();
                    first.chargeWhileTyping.PerformClick();
                    first.prefs.SetFullMode(1);
                    first.prefs.SetAppRule("Sample-Editor", 1);
                    if (!first.pinned.Checked || first.releaseOnEnter.Enabled || first.varyClicks.Enabled ||
                        first.rhythm.Listening || first.buttons.Registered)
                        return 522;
                }
                string contents = File.ReadAllText(file);
                if (contents.Contains("Unused option") || contents.Contains("Show HUD") ||
                    contents.Contains(folder))
                    return 523;
                using (var next = new TrayApp(file))
                {
                    if (next.textSelection.Checked || !next.light.Checked || !next.atTop.Checked ||
                        next.clicks.Checked || next.chargeWhileTyping.Checked || next.newLetters.Checked ||
                        next.pinned.Checked || next.prefs.AppRule("SAMPLE-editor") != 1 ||
                        next.prefs.FullMode() != 1)
                        return 524;
                    next.prefs.SetAppRule("sample-editor", 0);
                    if (File.ReadAllText(file).Contains("sample-editor"))
                        return 525;
                    next.chargeWhileTyping.PerformClick();
                    next.newLetters.PerformClick();
                    if (!next.releaseOnEnter.Enabled || next.rhythm.Listening || next.buttons.Registered)
                        return 526;
                    if (!desktop)
                        return 0;
                    next.quiet = false;
                    next.Listen();
                    for (int j = 0; j < 3; j++)
                    {
                        if (!next.buttons.Registered || !next.rhythm.Listening || !next.rhythm.armed ||
                            !next.rhythm.glints)
                            return 527;
                        next.buttons.Accumulate(1);
                        next.rhythm.Pulse();
                        next.pause.PerformClick();
                        if (next.buttons.Registered || next.buttons.PadRegistered || next.rhythm.Listening ||
                            next.rhythm.Take() != 0 || next.buttons.Sample(false) != 0 || next.vitals.Shown ||
                            next.rhythm.armed || next.rhythm.glints)
                            return 528;
                        next.pause.PerformClick();
                    }
                    next.quiet = true;
                    next.Listen();
                    if (next.buttons.Registered || next.rhythm.Listening)
                        return 529;
                }
                Console.WriteLine("Tray settings, hidden HUD, app exceptions and pause/resume passed");
                return 0;
            }
            finally
            {
                if (File.Exists(file))
                    File.Delete(file);
            }
        }
    }
}
