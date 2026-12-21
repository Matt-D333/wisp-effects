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
        bool inspecting;
        DateTime pauseUntil;
        ToolStripMenuItem timed, exclude;
        string lastApp = "";

        ToolStripMenuItem[] Effects
        {
            get {
                return new[] { typing, starfall, letters, thread, shimmer, trail, rings, shuffle, gild };
            }
        }

        void ArrangeMenu(ToolStripMenuItem replay, ToolStripMenuItem monitor)
        {
            var effects = new ToolStripMenuItem("Typing and pointer");
            effects.DropDown = new ToolStripDropDownMenu { ShowImageMargin = false, ShowCheckMargin = true };
            foreach (var effect in Effects)
                effects.DropDownItems.Add(effect);
            var shelf = new ToolStripMenuItem("Try a spell");
            shelf.DropDownItems.Add("Preview Starfall", null, delegate { launchRelease = true; });
            shelf.DropDownItems.Add("Preview typing aurora", null, delegate { launchTyping = true; });
            shelf.DropDownItems.Add("Show sample", null, delegate { sample = true; });
            var controlsLink =
                new ToolStripMenuItem("Spellbook controls", null, delegate { ShowControls(); });
            timed = new ToolStripMenuItem("Pause for");
            timed.DropDownItems.Add("15 minutes", null, delegate { PauseFor(15, DateTime.UtcNow); });
            timed.DropDownItems.Add("1 hour", null, delegate { PauseFor(60, DateTime.UtcNow); });
            timed.DropDownItems.Add("Until I resume", null, delegate { PauseFor(0, DateTime.UtcNow); });
            exclude = new ToolStripMenuItem();
            menu.Items.Clear();
            menu.Items.AddRange(new ToolStripItem[] { controlsLink, replay, new ToolStripSeparator(), pause,
                                                      timed, options.intensity, options.sounds,
                                                      new ToolStripSeparator(), effects, book.Menu, monitor,
                                                      shelf, new ToolStripSeparator(), focusRules.Menu,
                                                      exclude, new ToolStripSeparator() });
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
            menu.Opening += delegate
            {
                bool live = !pause.Checked && !quiet && !inspecting && !protectedField;
                shelf.Enabled = book.one.Enabled = book.tourItem.Enabled = live;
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
                book.DropPreviews();
                aurora.Stop();
                Clear();
            }
            else
                quiet = focusRules.Check(Native.GetForegroundWindow(), clock.Elapsed.TotalSeconds);
            Listen();
        }

        SpellbookPanel MakeControls()
        {
            return new SpellbookPanel(options, Effects, book.Effects, pause, focusRules, OpenBook,
                                      RestoreDefaults);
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
