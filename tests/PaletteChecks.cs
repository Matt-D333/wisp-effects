// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace WispDesktop
{
    internal sealed partial class TrayApp
    {
        static void CheckMappedColour(Theme theme)
        {
            var source = theme.Design.Palette.Original;
            foreach (var choice in theme.Design.Palette.Samples)
            {
                var tint = new ColourMap(source, choice);
                ColourCheck(choice.Matches(ColourRecipe.Parse(choice.ToString())), "preset round trip");
                if (choice.Strength == 100)
                {
                    ColourCheck(tint.Rgb(ColourRecipe.Hue(source.BaseHue)) == ColourRecipe.Hue(choice.BaseHue),
                                theme.Name + " lost its main hue");
                    ColourCheck(tint.Rgb(ColourRecipe.Hue(source.TipHue)) == ColourRecipe.Hue(choice.TipHue),
                                theme.Name + " lost its accent hue");
                }
                for (int a = 0; a < 256; a++)
                {
                    ColourCheck(tint.Rgb(a * 0x10101) == a * 0x10101, "neutral highlight");
                    int[] px = { a << 24 | ((a * 0x10101) & 0x80ff4f) };
                    tint.Paint(px, px.Length);
                    int p = px[0];
                    ColourCheck((uint)p >> 24 == a && ((p >> 16) & 255) <= a &&
                                ((p >> 8) & 255) <= a && (p & 255) <= a, "premultiplied pixel");
                    if (choice.Strength == 0)
                        ColourCheck((p & 255) * 0x10101 == (p & 0xffffff), "monochrome");
                }
            }
        }

        static void NamedColours(string folder)
        {
            var file = Path.Combine(folder, Guid.NewGuid().ToString("N") + ".txt");
            var styles = Themes.All.Where(t => t.Design.Palette != null).ToArray();
            var active = Themes.Current;
            var initial = Array.ConvertAll(styles, s => s.Design.Colours);
            const string name = "Night & Day 🌙";
            try
            {
                foreach (var invalid in new[] { "", " ", "x=1", "A\nB", "x\r", "y\t", "A\u2028B",
                                                "a\u202Eb", "\ud800", new string('x', 33) })
                    ColourCheck(!SavedPalettes.Valid(invalid), "invalid name");
                var bank = new SavedPalettes();
                var sample = styles[0].Design.Original;
                for (int n = 0; n < SavedPalettes.PerTheme; n++)
                    ColourCheck(bank.Add(styles[0], "Sample " + n, sample), "adding to library");
                var unchanged = new SavedPalettes(bank);
                ColourCheck(!bank.Add(styles[0], "One more", sample) && bank.SameAs(unchanged) &&
                            bank.Rename(styles[0], "Sample 0", "SAMPLE 0") && !bank.SameAs(unchanged),
                            "full library or case-sensitive rename");
                Welcome.Write(file, new[] { "Theme=Warlord", "Sound volume=17", "app.synthetic=pause",
                    "Palette.Unknown.Night=150-220-90", "Palette.Magic.Bad=300-600-90",
                    "Palette.Magic.Line=break=150-220-90", "Palette.Magic.=100-50-30" });
                using (var app = OfflineTray(file))
                {
                    ColourCheck(!app.options.Palettes.Lines().Any(), "malformed saved palette accepted");
                    foreach (var theme in styles)
                    {
                        CheckMappedColour(theme);
                        app.options.SetTheme(theme.Id);
                        var choices = theme.Design.Palette.Samples;
                        var original = File.ReadAllText(file);
                        foreach (var result in new[] { DialogResult.Cancel, DialogResult.OK })
                        using (var editor = new HiddenEditor(theme, app.options.Palettes))
                        {
                            editor.Set(choices[1]);
                            ColourCheck(editor.Store("Night", false) && !editor.Store("night", false),
                                        "duplicate name within a theme");
                            editor.Set(choices[2]);
                            ColourCheck(editor.Store("Aurora", false) && !editor.Store("night", true),
                                        "rename overwrote a palette");
                            editor.SelectSaved("Night");
                            ColourCheck(editor.Choice.Matches(choices[1]) && editor.Store(name, true), "rename");
                            editor.Apply(app.options, result);
                            if (result == DialogResult.Cancel)
                                ColourCheck(File.ReadAllText(file) == original &&
                                    app.options.Palettes.Names(theme).Length == 0, "cancelled edit was saved");
                        }
                        ColourCheck(app.options.Palettes.Names(theme).SequenceEqual(new[] { "Aurora", name }),
                                    "palette ordering");
                        // Remove a different mix without changing the current colours.
                        using (var editor = new HiddenEditor(theme, app.options.Palettes))
                        {
                            editor.SelectSaved("Aurora");
                            editor.RemoveSaved();
                            editor.SelectSaved(name);
                            editor.Apply(app.options, DialogResult.OK);
                        }
                        ColourCheck(app.options.Palettes.Names(theme).SequenceEqual(new[] { name }), "remove");
                    }
                    app.PauseFor(0, DateTime.UtcNow);
                }
                foreach (var theme in styles)
                    theme.SetColours(theme.Design.Original);
                using (var app = OfflineTray(file))
                {
                    foreach (var theme in styles)
                    {
                        var choice = theme.Design.Palette.Samples[1];
                        ColourCheck(theme.Design.Colours.Matches(choice) &&
                                    choice.Matches(app.options.Palettes.Find(theme, name)),
                                    theme.Name + " did not reload");
                    }
                    ColourCheck(app.pause.Checked && app.options.Volume == 17 &&
                                app.focusRules.Rule("synthetic") == 1, "unrelated preferences changed");
                    foreach (var result in new[] { DialogResult.Cancel, DialogResult.OK })
                    {
                        var before = File.ReadAllText(file);
                        var style = styles[0];
                        Studio.ChooseTheme(studio => {
                            var saved = studio.Options.Palettes;
                            ColourCheck(saved.Find(style, name) != null, "Studio did not load the library");
                            saved.Remove(style, name);
                            return result;
                        }, app.options);
                        bool cancel = result == DialogResult.Cancel;
                        ColourCheck((app.options.Palettes.Find(style, name) != null) == cancel &&
                                    (File.ReadAllText(file) == before) == cancel, "Studio confirmation");
                    }
                    app.RestoreDefaults();
                }
                using (var app = OfflineTray(file))
                {
                    ColourCheck(app.pause.Checked && !File.ReadAllText(file).Contains("Colour.") &&
                                app.options.Palettes.Lines().Count() == styles.Length - 1, "preferences reset");
                    foreach (var theme in styles)
                        ColourCheck(theme.Design.Original.Matches(theme.Design.Colours), theme.Name + " reset");
                }
                Console.WriteLine("Named palettes passed per-theme save, rename, remove, pause, reload and reset");
            }
            finally
            {
                if (File.Exists(file))
                    File.Delete(file);
                for (int i = 0; i < styles.Length; i++)
                    styles[i].SetColours(initial[i]);
                Themes.Use(active.Id);
            }
        }
    }
}
