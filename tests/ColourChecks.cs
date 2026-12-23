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
        sealed class HiddenEditor : ColourEditor
        {
            internal HiddenEditor(Theme profile) : base(profile, false, "Colours save with your theme.") {}
            protected override bool ShowWithoutActivation { get { return true; } }
        }

        static void ColourCheck(bool ok, string part)
        {
            if (!ok)
                throw new InvalidOperationException("Wildfire colours / " + part);
        }

        static void CaptureColours(Form page, string folder, string name)
        {
            using (var picture = new Bitmap(page.Width, page.Height))
            {
                page.DrawToBitmap(picture, new Rectangle(Point.Empty, picture.Size));
                picture.Save(Path.Combine(folder, name + ".png"), ImageFormat.Png);
            }
        }

        // Use the same synthetic scenes as the actual in-app Spellbook.
        static byte[] ColourFrame(Theme theme, ColourRecipe recipe, int scene)
        {
            theme.SetColours(recipe);
            using (var field = new Field())
            using (var hud = new VitalHud())
            using (var bmp = new Bitmap(SpellScenes.Side, SpellScenes.Side, PixelFormat.Format32bppPArgb))
            using (var graphics = Graphics.FromImage(bmp))
            using (var bytes = new MemoryStream())
            {
                int still = SpellScenes.Still[scene];
                for (int i = Math.Min(0, still); i <= still; i++)
                    SpellScenes.Draw(scene, i, graphics, hud, field);
                using (var crop = bmp.Clone(SpellScenes.View(scene), bmp.PixelFormat))
                    crop.Save(bytes, ImageFormat.Png);
                return bytes.ToArray();
            }
        }

        static void ColourFrames(Theme fire, string folder)
        {
            var blue = ColourEditor.Samples[1];
            foreach (var entry in EffectPreview.InOrder)
            {
                int scene = entry.Scene;
                var natural = ColourFrame(fire, ColourRecipe.Original, scene);
                var other = ColourFrame(fire, blue, scene);
                ColourCheck(!natural.SequenceEqual(other), entry.Name + " missed the new palette");
                var reset = ColourFrame(fire, ColourRecipe.Original, scene);
                ColourCheck(natural.SequenceEqual(reset), entry.Name + " changed after reset");
                File.WriteAllBytes(Path.Combine(folder, "Glacier-" + scene + ".png"), other);
            }
        }

        static void ColourPanel(TrayApp app, string folder)
        {
            using (var panel = new SilentPanel(app))
            {
                panel.StartPosition = FormStartPosition.Manual;
                panel.ShowInTaskbar = false;
                panel.Location = new Point(-16000, -16000);
                panel.Show();
                panel.ShowPage(SettingsTab.Practice);
                ColourCheck(panel.Colours.Visible && !panel.Colours.Enabled, "paused editor");
                app.pause.Checked = false;
                panel.UpdateView();
                ColourCheck(panel.Colours.Enabled, "editor stayed disabled");
                StudioChecks.CheckBounds(panel);
                CaptureColours(panel, folder, "ColourSettings");
                panel.ArrangeWide();
                StudioChecks.CheckBounds(panel);
                CaptureColours(panel, folder, "ColourSettings-wide");
                app.options.SetTheme(ThemeId.Magic);
                ColourCheck(!panel.Colours.Visible, "fixed palette has an editor");
                app.options.SetTheme(ThemeId.Warlord);
                ColourCheck(panel.Colours.Visible, "editor lost on theme change");
                panel.Close();
            }
        }

        internal static void VerifyColours(string folder)
        {
            var before = Themes.Current;
            var fire = Themes.All[(int)ThemeId.Warlord];
            var initial = fire.Design.Colours;
            var trial = new ColourRecipe(227, 153, 89);
            var source = Path.Combine(folder, "colours-" + Guid.NewGuid().ToString("N") + ".txt");
            var copy = source + ".copy";
            try
            {
                foreach (var bad in new[] {"", "23", "0-60", "360-120-100", "0-360-1", "0-0-101",
                                           "a-3-2", "-1-14-56", "5-5-1-7", "999999999-2-3"})
                    ColourCheck(ColourRecipe.Parse(bad) == null, "bad recipe accepted");
                for (int rgb = 0; rgb < 0x1000000; rgb += 1097)
                    ColourCheck(ColourRecipe.Original.Map(rgb) == rgb, "identity colour");
                foreach (var option in ColourEditor.Samples)
                    ColourCheck(option.Matches(ColourRecipe.Parse(option.ToString())), "preset round trip");
                Themes.Use(fire.Id);
                fire.SetColours(ColourRecipe.Original);
                using (var page = new HiddenEditor(fire))
                {
                    page.StartPosition = FormStartPosition.Manual;
                    page.Location = new Point(-16000, -16000);
                    page.ShowInTaskbar = false;
                    page.Show();
                    page.Set(ColourEditor.Samples[1]);
                    CaptureColours(page, folder, "ColourPanel");
                    page.Sliders[0].Value = trial.BaseHue;
                    page.Sliders[1].Value = trial.TipHue;
                    page.Sliders[2].Value = trial.Strength;
                    ColourCheck(page.Choice.Matches(trial), "slider order");
                    ColourCheck(fire.Design.Colours.Matches(ColourRecipe.Original), "editing affected the desktop");
                    ((Button)page.CancelButton).PerformClick();
                }

                // Start with the previous public format and deliberately disabled navigation.
                Welcome.Write(source, new[] { "Theme=Warlord", "Silent text navigation=0", "Intensity=2",
                    "Sound volume=17", "app.synthetic=pause", "Pause until UTC=" + DateTime.MaxValue.Ticks });
                using (var app = OfflineTray(source))
                {
                    ColourCheck(Themes.Current == fire && fire.Design.Colours.Matches(ColourRecipe.Original),
                                "existing theme changed");
                    var old = File.ReadAllText(source);
                    foreach (var result in new[] { DialogResult.Cancel, DialogResult.OK })
                    {
                        var id = Studio.ChooseTheme(studio => {
                            studio.Options.SetColours(fire, trial);
                            ColourCheck(fire.Design.Colours.Matches(trial), "no studio preview");
                            return result;
                        }, app.options.SetColours);
                        ColourCheck(id == fire.Id, "wrong artist after Studio");
                        if (result == DialogResult.Cancel)
                            ColourCheck(old == File.ReadAllText(source) && initial.Matches(fire.Design.Colours),
                                        "Studio cancellation modified choices");
                    }
                    ColourCheck(fire.Design.Colours.Matches(trial), "studio confirmation");
                    app.options.SetTheme(ThemeId.Kaleidoscope);
                }
                File.Copy(source, copy);
                var originalFile = File.ReadAllText(source);
                fire.SetColours(ColourRecipe.Original);
                using (var app = OfflineTray(copy))
                {
                    ColourCheck(Themes.Current.Id == ThemeId.Kaleidoscope && fire.Design.Colours.Matches(trial),
                                "copied profile dropped the inactive palette");
                    ColourCheck(app.pause.Checked && app.focusRules.Rule("synthetic") == 1 &&
                                !app.caretMovement.Checked && app.options.Mode == 2 && app.options.Volume == 17,
                                "upgrade changed unrelated settings");
                    app.options.SetTheme(fire.Id);
                    ColourPanel(app, folder);
                    app.PauseFor(0, DateTime.UtcNow);
                    app.RestoreDefaults();
                    ColourCheck(app.pause.Checked && initial.Matches(fire.Design.Colours) &&
                                !File.ReadAllText(copy).Contains("Colour."), "reset or pause");
                }
                ColourCheck(originalFile == File.ReadAllText(source), "rollback copy changed");
                Welcome.Write(copy, new[] { "Theme=Warlord", "Colour.Warlord=900-20-120", "app.other=pause" });
                using (var app = OfflineTray(copy))
                    ColourCheck(initial.Matches(fire.Design.Colours) && app.focusRules.Rule("other") == 1,
                                "invalid palette disturbed other settings");
                ColourFrames(fire, folder);
                Console.WriteLine("Wildfire: 13 scenes recoloured and reset, slider preview, cancellation, old and copied profiles passed");
            }
            finally
            {
                fire.SetColours(initial);
                Themes.Use(before.Id);
                if (File.Exists(source)) File.Delete(source);
                if (File.Exists(copy)) File.Delete(copy);
            }
        }
    }
}
