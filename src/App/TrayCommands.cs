// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Windows.Forms;

namespace WispDesktop
{
    internal sealed partial class TrayApp
    {
        readonly MagicOptions options;
        SpellbookPanel controls;
        bool inspecting, comparing;
        DateTime pauseUntil;
        ToolStripMenuItem timed, exclude;
        string lastApp = "";

        ToolStripMenuItem[] Effects
        {
            get {
                return new[] { typing, starfall, letters, thread, shimmer, trail, rings, shuffle, gild };
            }
        }

        void ThemeLabels()
        {
            var style = Themes.Current;
            typing.Text = "Typing edges";
            starfall.Text = "Enter  ·  " + style.Release;
            letters.Text = "Letter glints";
            thread.Text = Folio.EffectLabel("Drag", style.Titles[7]);
            shimmer.Text = Folio.EffectLabel("Select", style.Titles[8]);
            trail.Text = "Pointer trail";
            rings.Text = Folio.EffectLabel("Click", style.Titles[6]);
            shuffle.Text = "Vary clicks";
            shuffle.ToolTipText = "Vary the shape of successive clicks.";
            gild.Text = Folio.EffectLabel("Taskbar", style.Titles[11]);
            typing.ToolTipText = starfall.ToolTipText = style.Notes[0];
            letters.ToolTipText = style.Notes[1];
            thread.ToolTipText = style.Notes[7];
            shimmer.ToolTipText = style.Notes[8];
            rings.ToolTipText = style.Notes[6];
            gild.ToolTipText = style.Notes[11];
            book.Describe(style);
        }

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
            var effects = new ToolStripMenuItem("Typing and pointer");
            effects.DropDown = new ToolStripDropDownMenu { ShowImageMargin = false, ShowCheckMargin = true };
            foreach (var effect in Effects)
                effects.DropDownItems.Add(effect);
            effects.DropDownItems.Add(reading);
            var shelf = book.Previews;
            shelf.DropDownItems.Add(new ToolStripSeparator());
            shelf.DropDownItems.Add("Enter release", null, delegate { launchRelease = true; });
            shelf.DropDownItems.Add("Typing edges", null, delegate { launchTyping = true; });
            shelf.DropDownItems.Add("Pointer burst", null, delegate { sample = true; });
            var studio = new ToolStripMenuItem("Theme studio…", null, delegate { ShowStudio(); });
            var controlsLink =
                new ToolStripMenuItem("Settings…", null, delegate { ShowControls(); });
            timed = new ToolStripMenuItem("Pause for");
            timed.DropDownItems.Add("15 minutes", null, delegate { PauseFor(15, DateTime.UtcNow); });
            timed.DropDownItems.Add("1 hour", null, delegate { PauseFor(60, DateTime.UtcNow); });
            timed.DropDownItems.Add("Until I resume", null, delegate { PauseFor(0, DateTime.UtcNow); });
            exclude = new ToolStripMenuItem();
            menu.Items.Clear();
            menu.Items.AddRange(new ToolStripItem[] {
                controlsLink, studio, replay, new ToolStripSeparator(),
                pause, timed, exclude, new ToolStripSeparator(),
                Palette(), options.intensity, options.sounds, effects, book.Menu,
                monitor, shelf, focusRules.Menu, new ToolStripSeparator()
            });
            menu.Items.Add("About Wisp", null, delegate { Welcome.ShowAbout(); });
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
                if (comparing)
                {
                    e.Cancel = true;
                    return;
                }
                bool live = !pause.Checked && !quiet && !inspecting && !protectedField;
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
                reading.Checked = false;
                pinned.Checked = atTop.Checked = false;
                foreach (var item in Effects)
                    item.Checked = true;
                foreach (var item in book.Effects)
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
                book.Stop();
                book.DiscardPending();
                aurora.Stop();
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
                options.SetTheme(Studio.ChooseTheme(studio => studio.ShowDialog()));
            }
            finally
            {
                comparing = false;
                if (!cleaned)
                    Inspect(false);
            }
        }

        SpellbookPanel MakeControls()
        {
            return new SpellbookPanel(options, Effects, book.Effects, pause, focusRules, OpenBook,
                                      RestoreDefaults, reading);
        }

        void ShowControls(bool spells = false)
        {
            if (controls == null)
            {
                controls = MakeControls();
                controls.Activated += delegate
                {
                    Inspect(true);
                };
                controls.Deactivate += delegate
                {
                    if (!cleaned)
                        Inspect(false);
                };
                controls.FormClosed += delegate
                {
                    if (!cleaned)
                        Inspect(false);
                    controls = null;
                };
                controls.Show();
            }
            else
            {
                controls.WindowState = FormWindowState.Normal;
                controls.Activate();
            }
            if (spells && controls != null)
                controls.Page(4);
        }
    }
}
