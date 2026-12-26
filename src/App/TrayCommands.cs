// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Windows.Forms;

namespace WispDesktop
{
    internal sealed partial class TrayApp
    {
        readonly EffectSettings options;
        SettingsWindow controls;
        bool inspecting, comparing;
        DateTime pauseUntil;
        ToolStripMenuItem timed, exclude;
        string lastApp = "";

        ToolStripMenuItem Palette()
        {
            var themes = new ToolStripMenuItem("Theme");
            foreach (var style in Themes.All)
            {
                var id = style.Id;
                themes.DropDownItems.Add(
                    new ToolStripMenuItem(style.Name, null, delegate { options.SetTheme(id); }));
            }
            Action refresh = delegate
            {
                themes.Text = "Theme    " + Themes.Current.Name;
                ThemeLabels();
                for (int i = 0; i < themes.DropDownItems.Count; i++)
                    ((ToolStripMenuItem)themes.DropDownItems[i]).Checked = i == (int)Themes.Current.Id;
            };
            options.Switching += delegate
            {
                LeaveWindow(clock.Elapsed.TotalSeconds, true);
                rhythm.Discard();
                if (controls != null)
                    controls.Hush();
            };
            options.Selected += refresh;
            refresh();
            return themes;
        }

        void ArrangeMenu(ToolStripMenuItem replay, ToolStripMenuItem monitor)
        {
            var shelf = interactions.Previews;
            shelf.DropDownItems.Add(new ToolStripSeparator());
            shelf.DropDownItems.Add(EffectNames.Release, null, delegate { launchRelease = true; });
            shelf.DropDownItems.Add(EffectNames.Charge, null, delegate { launchTyping = true; });
            shelf.DropDownItems.Add("Pointer burst", null, delegate { sample = true; });
            var studio = new ToolStripMenuItem("Theme studio…", null, delegate { ShowStudio(); });
            var controlsLink =
                new ToolStripMenuItem("Settings…", null, delegate { ShowControls(); });
            var colours = new ToolStripMenuItem("Colours…", null, delegate { ShowColours(); }) {
                ToolTipText = "Try presets, mix two colours or save a palette for this theme."
            };
            timed = new ToolStripMenuItem("Pause for");
            timed.DropDownItems.Add("15 minutes", null, delegate { PauseFor(15, DateTime.UtcNow); });
            timed.DropDownItems.Add("1 hour", null, delegate { PauseFor(60, DateTime.UtcNow); });
            timed.DropDownItems.Add("Until I resume", null, delegate { PauseFor(0, DateTime.UtcNow); });
            exclude = new ToolStripMenuItem();
            menu.Items.Clear();
            menu.Items.AddRange(new ToolStripItem[] {
                controlsLink, studio, colours, replay, new ToolStripSeparator(),
                pause, timed, exclude, new ToolStripSeparator(),
                Palette(), options.intensity, options.sounds
            });
            GroupEffects(monitor);
            menu.Items.AddRange(new ToolStripItem[] {
                shelf, focusRules.Menu, new ToolStripSeparator()
            });
            menu.Items.Add(new ToolStripMenuItem("About Wisp", null, delegate { Welcome.ShowAbout(); }) {
                ShortcutKeyDisplayString = Installation.Current.Label,
                AccessibleDescription = Installation.Current.Label
            });
            menu.Items.Add("Quit Wisp", null, delegate { ExitThread(); });
            exclude.Click += delegate
            {
                if (lastApp.Length > 0)
                {
                    focusRules.Change(lastApp, focusRules.Rule(lastApp) == 1 ? 0 : 1);
                    Clear();
                }
            };
            menu.Opening += delegate(object sender, System.ComponentModel.CancelEventArgs e)
            {
                if (comparing || (controls != null && controls.EditingColours))
                {
                    e.Cancel = true;
                    return;
                }
                bool live = !pause.Checked && !quiet && !inspecting && !protectedField;
                colours.Visible = Themes.Current.Design.Colours != null;
                colours.Enabled = !pause.Checked;
                shelf.Enabled = live;
                options.audition.Enabled = live && options.Mask != 0 && options.Volume > 0;
                lastApp = focusRules.Target;
                exclude.Enabled = lastApp.Length > 0;
                string label = lastApp.Length > 26 ? lastApp.Substring(0, 25) + "…" : lastApp;
                exclude.Text = !exclude.Enabled
                                   ? "Switch to an app first"
                                   : (focusRules.Rule(lastApp) == 1 ? "Clear pause for " : "Pause in ") +
                                         label.Replace("&", "&&");
                pause.Text = pause.Checked ? "Resume effects" : "Pause effects";
                timed.Text = pauseUntil == DateTime.MinValue
                                 ? "Pause for"
                                 : "Paused until " + pauseUntil.ToLocalTime().ToShortTimeString();
            };
        }

        void PauseFor(int minutes, DateTime now)
        {
            pauseUntil = minutes > 0 ? now.AddMinutes(minutes) : DateTime.MinValue;
            if (pause.Checked)
                prefs.SavePause(true, pauseUntil);
            else
                pause.Checked = true;
        }

        void Expire(DateTime now)
        {
            if (pauseUntil != DateTime.MinValue && now >= pauseUntil)
                pause.Checked = false;
        }

        void RestoreDefaults()
        {
            prefs.Defaults();
            try
            {
                options.Stop();
                options.Defaults();
                pinned.Checked = atTop.Checked = false;
                foreach (var group in groups)
                    foreach (var item in group.Items)
                        item.Checked = true;
                focusRules.Restore();
                prefs.SavePause(pause.Checked, pauseUntil);
            }
            finally
            {
                prefs.ApplyDefaults();
            }
            Clear();
        }

        void Inspect(bool active)
        {
            if (inspecting == active)
                return;
            inspecting = active;
            options.Stop();
            if (active)
            {
                sample = launchRelease = launchTyping = false;
                inlay.Step(clock.Elapsed.TotalSeconds, false, false);
                vitals.Hide();
                interactions.Stop();
                interactions.DiscardPending();
                chargeDisplay.Stop();
                Clear();
            }
            else
                quiet = focusRules.Check(Native.GetForegroundWindow(), clock.Elapsed.TotalSeconds);
            Listen();
        }

        void ShowStudio()
        {
            if (controls != null)
                controls.Close();
            comparing = true;
            Inspect(true);
            try
            {
                options.SetTheme(Studio.ChooseTheme(studio => studio.ShowDialog(), options));
            }
            finally
            {
                comparing = false;
                if (!cleaned)
                    Inspect(false);
            }
        }

        SettingsWindow MakeControls()
        {
            return new SettingsWindow(options, groups, pause, focusRules, OpenBook,
                                      RestoreDefaults);
        }

        void BindControls(SettingsWindow window, Action<bool> inspect)
        {
            controls = window;
            // WinForms can send Deactivate after FormClosed, even after Settings reopens.
            // Only the window that still owns Settings may change desktop input.
            window.Activated += delegate
            {
                if (!cleaned && controls == window)
                    inspect(true);
            };
            window.Deactivate += delegate
            {
                // Keep input suspended while the modal colour editor owns focus.
                if (!cleaned && controls == window && !window.EditingColours)
                    inspect(false);
            };
            window.FormClosed += delegate
            {
                if (controls != window)
                    return;
                controls = null;
                if (!cleaned)
                    inspect(false);
            };
        }

        void ShowColours()
        {
            if (cleaned || comparing || pause.Checked || Themes.Current.Design.Colours == null ||
                (controls != null && controls.EditingColours))
                return;
            // Use the same modal owner and input suspension as the Settings button.
            ShowControls();
            var window = controls;
            if (window != null && !window.IsDisposed)
            {
                window.UpdateView();
                window.Colours.PerformClick();
            }
        }

        void ShowControls(bool spells = false)
        {
            if (controls == null)
            {
                var window = MakeControls();
                BindControls(window, Inspect);
                window.Show();
            }
            else
            {
                controls.WindowState = FormWindowState.Normal;
                controls.Activate();
            }
            if (spells && controls != null)
                controls.ShowPage(SettingsTab.Spellbook);
        }
    }
}
