// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;

namespace WispDesktop
{
    // Keep known switches and foreground policies only. Unknown entries are
    // not carried forward when preferences are next saved.
    internal sealed class Preferences
    {
        readonly NotifyIcon tray;
        readonly string config;
        readonly Dictionary<string, string> settings = new Dictionary<string, string>();
        readonly Dictionary<string, string> options = new Dictionary<string, string>();

        internal SavedPalettes Palettes = new SavedPalettes();
        internal bool Loaded { get; private set; }

        internal Preferences(NotifyIcon trayIcon, string path)
        {
            tray = trayIcon;
            config = path;
            if (config == null)
                return;
            if (!Welcome.Recognised(config))
                return;
            try
            {
                if (new FileInfo(config).Length > 131072)
                    return;
                var lines = File.ReadAllLines(config);
                if (lines.Length == 0 || lines[0] != Welcome.Marker)
                    return;
                foreach (string line in lines)
                {
                    int eq = line.LastIndexOf('=');
                    if (eq <= 0)
                        continue;
                    string key = line.Substring(0, eq), value = line.Substring(eq + 1);
                    if (key.StartsWith("app.", StringComparison.Ordinal) && key.Length > 4 &&
                        (value == "allow" || value == "pause"))
                        settings[key] = value;
                    else if (key.StartsWith("Palette.", StringComparison.Ordinal))
                        Palettes.Read(key, value);
                    else if (key.StartsWith("Colour.", StringComparison.Ordinal))
                    {
                        foreach (var style in Themes.All)
                            if (style.Design.Colours != null && key == ColourKey(style) &&
                                ColourRecipe.Parse(value) != null)
                                settings[key] = value;
                    }
                    else if (key == "Theme")
                        settings[key] = value;
                    else if (key == "Fullscreen policy" && (value == "0" || value == "1" || value == "2"))
                        settings[key] = value;
                    else if (key == "Pause until UTC")
                    {
                        long stamp;
                        if (long.TryParse(value, out stamp) && stamp > 0 && stamp <= DateTime.MaxValue.Ticks)
                            settings[key] = value;
                    }
                    else if (key == "Sound volume" || key == "Intensity" || key == "Sound mix")
                    {
                        int number;
                        if (int.TryParse(value, out number) && number >= 0 &&
                            number <= (key == "Sound volume" ? 100 : 2))
                            settings[key] = value;
                    }
                    else if (value == "0" || value == "1")
                        options[key] = value;
                }
                Loaded = true;
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        // The stable folder ID survives a display-name change. A copied profile
        // from before the editor has no colour entry and gets the original art.
        static string ColourKey(Theme style)
        {
            return "Colour." + style.Id;
        }

        internal void LoadColours()
        {
            foreach (var style in Themes.All)
            {
                if (style.Design.Colours == null)
                    continue;
                string value;
                settings.TryGetValue(ColourKey(style), out value);
                style.SetColours(ColourRecipe.Parse(value) ?? style.Design.Original);
            }
        }

        internal void KeepPalettes(SavedPalettes library)
        {
            if (Palettes.SameAs(library))
                return;
            Palettes = new SavedPalettes(library);
            Save();
        }

        internal void SaveColours(Theme style)
        {
            var recipe = style.Design.Colours;
            if (recipe == null)
                return;
            if (recipe.Matches(style.Design.Original))
                settings.Remove(ColourKey(style));
            else
                settings[ColourKey(style)] = recipe.ToString();
            Save();
        }

        internal ThemeId Theme
        {
            get {
                string name;
                if (settings.TryGetValue("Theme", out name))
                    foreach (var theme in Themes.All)
                        if (name == theme.Id.ToString())
                            return theme.Id;
                return Themes.Default;
            }
            set {
                settings["Theme"] = value.ToString();
                Save();
            }
        }

        internal DateTime PauseUntil
        {
            get {
                string raw;
                long ticks;
                if (settings.TryGetValue("Pause until UTC", out raw) && long.TryParse(raw, out ticks))
                    return new DateTime(ticks, DateTimeKind.Utc);
                return DateTime.MinValue;
            }
        }

        internal void SavePause(bool paused, DateTime until)
        {
            if (paused)
                settings["Pause until UTC"] =
                    (until == DateTime.MinValue ? DateTime.MaxValue : until)
                        .Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture);
            else if (!settings.Remove("Pause until UTC"))
                return;
            Save();
        }

        internal int Number(string key, int fallback, int limit)
        {
            string s;
            int v;
            return settings.TryGetValue(key, out s) && int.TryParse(s, out v) && v >= 0 && v <= limit
                       ? v
                       : fallback;
        }

        internal void Number(string key, int value)
        {
            settings[key] = value.ToString(System.Globalization.CultureInfo.InvariantCulture);
            Save();
        }

        bool batch;

        internal void Defaults()
        {
            batch = true;
            settings.Clear();
            options.Clear();
        }

        internal void ApplyDefaults()
        {
            batch = false;
            Save();
        }

        internal int FullMode()
        {
            int mode;
            string saved;
            if (settings.TryGetValue("Fullscreen policy", out saved) && int.TryParse(saved, out mode) &&
                mode >= 0 && mode <= 2)
                return mode;
            return 0;
        }

        internal void SetFullMode(int mode)
        {
            settings["Fullscreen policy"] = mode.ToString();
            Save();
        }

        internal string[] SavedApps()
        {
            var names = new List<string>();
            foreach (var entry in settings)
                if (entry.Key.StartsWith("app.", StringComparison.Ordinal) &&
                    (entry.Value == "pause" || entry.Value == "allow"))
                    names.Add(entry.Key.Substring(4));
            names.Sort(StringComparer.OrdinalIgnoreCase);
            return names.ToArray();
        }

        internal int AppRule(string name)
        {
            string value;
            if (!settings.TryGetValue("app." + name.ToLowerInvariant(), out value))
                return 0;
            return value == "pause" ? 1 : value == "allow" ? 2 : 0;
        }

        internal void SetAppRule(string name, int mode)
        {
            string key = "app." + name.ToLowerInvariant();
            if (mode == 0)
                settings.Remove(key);
            else
                settings[key] = mode == 1 ? "pause" : "allow";
            Save();
        }

        internal ToolStripMenuItem Option(ToolStripDropDown menu, string title, bool initial)
        {
            var item = new ToolStripMenuItem(title);
            string value;
            if (options.TryGetValue(title, out value))
                settings[title] = value;
            item.Checked = value == null ? initial : value == "1";
            item.CheckOnClick = true;
            item.CheckedChanged += delegate
            {
                settings[title] = item.Checked ? "1" : "0";
                Save();
            };
            menu.Items.Add(item);
            return item;
        }

        IEnumerable<string> Lines()
        {
            foreach (var pair in settings)
                yield return pair.Key + "=" + pair.Value;
            foreach (var line in Palettes.Lines())
                yield return line;
        }

        internal void Create(string path)
        {
            Welcome.Write(path, Lines(), true);
        }

        void Save()
        {
            if (config == null || batch)
                return;
            try
            {
                Welcome.Write(config, Lines());
            }
            catch (Exception)
            {
                Note("Could not save Wisp preferences.");
            }
        }

        void Note(string message)
        {
            if (tray != null)
                tray.ShowBalloonTip(2400, "Wisp", message, ToolTipIcon.Info);
        }
    }

}
