// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WispDesktop
{
    // Each change builds a private artist. Only the final choice reaches the
    // live theme, and only Settings (or a confirmed Studio) writes preferences.
    internal class ColourEditor : Folio
    {
        readonly string[] Names;
        readonly ColourRecipe[] Samples;
        readonly SavedPalettes library;
        readonly ComboBox saved;
        readonly Button rename, remove;
        string currentName;
        bool edited;

        readonly Theme style;
        internal readonly TrackBar[] Sliders = new TrackBar[3];
        readonly Label[] numbers = new Label[3];
        readonly Button[] cards = new Button[6];
        readonly Panel[] scales = new Panel[3];
        readonly ColourSample sample;
        readonly Button animate;
        readonly Timer timer = new Timer { Interval = 33 };
        bool changing, motion, active;
        internal ColourRecipe Choice { get; private set; }

        internal static void Edit(Form owner, EffectSettings options, string note = "Original restores this theme.")
        {
            var theme = Themes.Current;
            if (theme.Design.Colours == null)
                return;
            using (var editor = new ColourEditor(theme, !options.Whisper, note, options.Palettes))
                editor.Apply(options, editor.ShowDialog(owner));
        }

        internal void Apply(EffectSettings options, DialogResult result)
        {
            if (result == DialogResult.OK && style == Themes.Current)
                options.SetColours(style, Choice, edited ? library : null);
        }

        internal ColourEditor(Theme theme, bool moving, string note, SavedPalettes source = null)
            : base("Wisp    ·    " + theme.Name + " colours", 556, 548)
        {
            style = theme;
            library = new SavedPalettes(source);
            var palette = theme.Design.Palette;
            Names = palette.Names;
            Samples = palette.Samples;
            motion = moving;
            StartPosition = FormStartPosition.CenterParent;
            SuspendLayout();
            // Short work areas need room for the actions as well as the
            // preview. Folio still allows scrolling on very small displays.
            bool compact = Available.Height < Px(548);
            int trim = compact ? 40 : 0;
            int spacing = compact ? 47 : 55;
            int shift = trim + 3 * (55 - spacing);
            if (compact)
                Fit(556, 548 - shift);
            Title(this, theme.Name + " colours", 22, 12, 334);
            animate = ActionButton(this, "", 384, 15, 148, delegate {
                motion = !motion;
                Playback();
            });
            sample = Put(new ColourSample(), this, 24, 64, 508, 117 - trim);
            for (int i = 0; i < cards.Length; i++)
            {
                int k = i;
                cards[i] = ActionButton(this, Names[i], 24 + i * 86, 193 - trim, 78, delegate { Set(Samples[k]); });
                cards[i].AccessibleName = Names[i] + " colours";
                var paint = Put(new Panel { TabStop = false }, this, 32 + i * 86, 231 - trim, 62, 4);
                paint.Paint += (sender, e) => Ramp(paint, e.Graphics, Samples[k]);
            }

            string[] labels = { palette.First, palette.Second, "Colour strength" };
            for (int i = 0; i < Sliders.Length; i++)
            {
                int y = 251 - trim + i * spacing, k = i;
                Copy(this, labels[i], 24, y, 125, 30);
                var slider = Sliders[i] = Put(new TrackBar {
                    Minimum = 0, Maximum = i == 2 ? 100 : 359, TickStyle = TickStyle.None,
                    SmallChange = 1, LargeChange = i == 2 ? 5 : 15, AutoSize = false,
                    AccessibleName = labels[i], AccessibleDescription = i == 2 ? "Percent" : "Hue in degrees"
                }, this, 147, y, 332, 30);
                numbers[i] = Copy(this, "", 480, y, 52, 30);
                numbers[i].TextAlign = ContentAlignment.MiddleRight;
                var scale = scales[i] = Put(new Panel { TabStop = false }, this, 160, y + 29, 306, 6);
                scale.Paint += (sender, e) => Spectrum(scale, e.Graphics, k);
                slider.ValueChanged += delegate {
                    if (!changing)
                        ShowChoice(new ColourRecipe(Sliders[0].Value, Sliders[1].Value, Sliders[2].Value));
                };
            }
            saved = Put(new ComboBox {
                DropDownStyle = ComboBoxStyle.DropDownList, AccessibleName = "My palettes",
                MaxDropDownItems = 12, DropDownWidth = Px(325)
            }, this, 24, 414 - shift, 202, 34);
            if (!SystemInformation.HighContrast)
            {
                saved.FlatStyle = FlatStyle.Flat;
                saved.BackColor = StudioArt.Panel;
                saved.ForeColor = StudioArt.Text;
                saved.DrawMode = DrawMode.OwnerDrawFixed;
                saved.ItemHeight = Px(29);
                saved.DrawItem += PaletteRow;
            }
            saved.SelectionChangeCommitted += delegate
            {
                if (saved.SelectedIndex > 0)
                    SelectSaved((string)saved.SelectedItem);
                else
                    saved.SelectedIndex = currentName == null ? 0 : saved.Items.IndexOf(currentName);
            };
            ActionButton(this, "Save as…", 234, 413 - shift, 98, delegate { NamePalette(false); });
            rename = ActionButton(this, "Rename…", 339, 413 - shift, 96, delegate { NamePalette(true); });
            remove = ActionButton(this, "Remove", 442, 413 - shift, 90, delegate
            {
                if (currentName != null && MessageBox.Show(this, "Remove “" + currentName +
                        "” from this theme? You can still use the current colours.", "Remove palette",
                        MessageBoxButtons.OKCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2)
                        == DialogResult.OK)
                    RemoveSaved();
            });
            RefreshNames();
            Copy(this, "“Use colours” keeps your mix and any changes to My palettes.", 24, 451 - shift, 508, 30);
            Copy(this, note, 24, 490 - shift, 250, 41);
            CancelButton = ActionButton(this, "Cancel", 280, 494 - shift, 105, null);
            var apply = ActionButton(this, "Use colours", 394, 494 - shift, 138, null);
            ((StudioButton)apply).Primary = true;
            apply.DialogResult = DialogResult.OK;
            AcceptButton = apply;
            timer.Tick += delegate { sample.Step(); };
            Activated += delegate { active = true; Playback(); };
            Deactivate += delegate { active = false; Playback(); };
            Set(theme.Design.Colours);
            Playback();
            ResumeLayout(true);
        }

        void PaletteRow(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= saved.Items.Count)
                return;
            var name = (string)saved.Items[e.Index];
            bool selected = (e.State & DrawItemState.Selected) != 0 &&
                            (e.State & DrawItemState.ComboBoxEdit) == 0;
            using (var fill = new SolidBrush(selected ? Color.FromArgb(57, 64, 83) : StudioArt.Panel))
                e.Graphics.FillRectangle(fill, e.Bounds);
            Rectangle label = e.Bounds;
            label.Inflate(-Px(7), 0);
            var mix = e.Index == 0 ? null : library.Find(style, name);
            if (mix != null)
            {
                var chip = new Rectangle(label.X, label.Y + (label.Height - Px(9)) / 2, Px(21), Px(9));
                using (var brush = new LinearGradientBrush(chip, Swatch(mix.BaseHue, mix.Strength),
                                                          Swatch(mix.TipHue, mix.Strength), 0f))
                    e.Graphics.FillRectangle(brush, chip);
                label.X += Px(28);
                label.Width -= Px(28);
            }
            TextRenderer.DrawText(e.Graphics, name, e.Font, label, StudioArt.Text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis);
            e.DrawFocusRectangle();
        }

        void RefreshNames()
        {
            var names = library.Names(style);
            saved.BeginUpdate();
            saved.Items.Clear();
            saved.Items.Add(names.Length == 0 ? "My palettes" : "My palettes  ·  " + names.Length);
            saved.Items.AddRange(names);
            saved.TabStop = names.Length > 0;
            saved.EndUpdate();
        }

        void NamePalette(bool change)
        {
            using (var prompt = new PaletteName(style, library, change ? currentName : null))
                if (prompt.ShowDialog(this) == DialogResult.OK)
                    Store(prompt.Value, change);
        }

        internal bool Store(string name, bool change)
        {
            bool ok = change ? library.Rename(style, currentName, name) : library.Add(style, name, Choice);
            if (ok)
            {
                edited = true;
                RefreshNames();
                SelectSaved(name);
            }
            return ok;
        }

        internal void RemoveSaved()
        {
            if (currentName == null)
                return;
            library.Remove(style, currentName);
            edited = true;
            currentName = null;
            RefreshNames();
            ShowChoice(Choice);
        }

        internal void SelectSaved(string name)
        {
            var colours = library.Find(style, name);
            if (colours == null)
                return;
            currentName = name;
            Set(colours);
        }

        void Playback()
        {
            timer.Enabled = active && motion;
            animate.Text = motion ? "Still preview" : "Animate preview";
        }

        internal void Set(ColourRecipe value)
        {
            changing = true;
            Sliders[0].Value = value.BaseHue;
            Sliders[1].Value = value.TipHue;
            Sliders[2].Value = value.Strength;
            changing = false;
            ShowChoice(value);
        }

        void ShowChoice(ColourRecipe next)
        {
            Choice = next;
            string name = "Custom";
            for (int i = 0; i < cards.Length; i++)
            {
                bool on = next.Matches(Samples[i]);
                SelectButton(cards[i], on);
                if (on)
                    name = Names[i];
            }
            for (int i = 0; i < Sliders.Length; i++)
                numbers[i].Text = Sliders[i].Value + (i == 2 ? "%" : "°");
            if (currentName == null || !next.Matches(library.Find(style, currentName)))
            {
                currentName = null;
                for (int i = 1; i < saved.Items.Count; i++)
                {
                    var candidate = (string)saved.Items[i];
                    if (next.Matches(library.Find(style, candidate)))
                    {
                        currentName = candidate;
                        break;
                    }
                }
            }
            saved.SelectedIndex = currentName == null ? 0 : saved.Items.IndexOf(currentName);
            rename.Enabled = remove.Enabled = currentName != null;
            sample.ShowArtist(style.Design.WithColours(next), currentName ?? name);
            scales[2].Invalidate();
        }

        static Color Swatch(int angle, int strength)
        {
            int rgb = ColourRecipe.Hue(angle);
            return Color.FromArgb(150 + ((rgb >> 16) - 150) * strength / 100,
                                  150 + (((rgb >> 8) & 255) - 150) * strength / 100,
                                  150 + ((rgb & 255) - 150) * strength / 100);
        }

        static void Ramp(Control box, Graphics g, ColourRecipe choice)
        {
            using (var brush = new LinearGradientBrush(box.ClientRectangle,
                Swatch(choice.BaseHue, choice.Strength), Swatch(choice.TipHue, choice.Strength), 0f))
                g.FillRectangle(brush, box.ClientRectangle);
        }

        void Spectrum(Control box, Graphics g, int channel)
        {
            if (Choice == null)
                return;
            if (channel == 2)
            {
                using (var brush = new LinearGradientBrush(box.ClientRectangle, Color.FromArgb(140, 140, 140),
                    Swatch(Choice.BaseHue, 100), 0f))
                    g.FillRectangle(brush, box.ClientRectangle);
                return;
            }
            for (int i = 0; i < 6; i++)
            {
                int x = box.Width * i / 6, w = box.Width * (i + 1) / 6 - x;
                using (var brush = new LinearGradientBrush(new Rectangle(x, 0, w, box.Height),
                    Swatch(60 * i, 100), Swatch(60 * ((i + 1) % 6), 100), 0f))
                    g.FillRectangle(brush, x, 0, w, box.Height);
            }
        }

        protected override void StepPage(int direction)
        {
            int i = Array.FindIndex(Samples, Choice.Matches);
            Set(Samples[(Math.Max(0, i) + direction + Samples.Length) % Samples.Length]);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                timer.Dispose();
            base.Dispose(disposing);
        }

        sealed class ColourSample : Control
        {
            readonly EdgeRenderer.ChargeBand band = new EdgeRenderer.ChargeBand();
            readonly Font display = new Font("Georgia", 21);
            ThemeDesign artist;
            double time = 3.30;

            internal ColourSample()
            {
                DoubleBuffered = true;
                TabStop = false;
                AccessibleRole = AccessibleRole.Graphic;
                BackColor = Color.FromArgb(12, 12, 20);
            }

            internal void ShowArtist(ThemeDesign next, string caption)
            {
                artist = next;
                artist.Prepare();
                Text = caption;
                AccessibleName = caption + " colour preview";
                Invalidate();
            }

            internal void Step()
            {
                time += .033;
                Invalidate();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                if (artist == null || Width < 4 || Height < 4)
                    return;
                var g = e.Graphics;
                float unit = g.DpiX / 96;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var frame = StudioArt.Frame(ClientSize, 11 * unit, .65f * unit))
                {
                    var state = g.Save();
                    g.SetClip(frame);
                    // Keep the crest below the palette name on short work areas.
                    float scale = Math.Min(unit * 1.12f, Height / 103f);
                    artist.DrawChargeBand(band, g, ClientRectangle, 2, scale, time, 1, .7, false, 0);
                    var box = new Rectangle(0, 0, Width, (int)(Height * .59));
                    TextRenderer.DrawText(g, Text, display, box, StudioArt.Text,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                        TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
                    g.Restore(state);
                    using (var pen = new Pen(Color.FromArgb(85, 99, 121), unit))
                        g.DrawPath(pen, frame);
                }
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    band.Dispose();
                    display.Dispose();
                }
                base.Dispose(disposing);
            }
        }
    }
}
