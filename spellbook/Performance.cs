// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
// One matched typing study per Windows theme, using the desktop renderer and the Mist mix.
// No real window, keyboard, mouse, microphone, speaker or capture API.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;

namespace WispDesktop
{
    internal static class Performance
    {
        const int Width = 1920, Height = 1080, Rate = 50, Frames = 6 * Rate, Send = 209;
        const int X = 194, Y = 531, Cell = 34, CX = 1415, CY = 493;
        static readonly Rectangle frame = new Rectangle(0, 0, Width, Height);
        static readonly Color midnight = Color.FromArgb(12, 12, 25);

        static float Ease(double x)
        {
            x = Math.Max(0, Math.Min(1, x));
            return (float)(x * x * (3 - 2 * x));
        }

        static void Label(Graphics g, string value, Font font, Color hue, int x, int y, bool centre = false)
        {
            using (var format = new StringFormat(StringFormat.GenericTypographic))
            using (var brush = new SolidBrush(hue))
            {
                if (centre)
                    format.Alignment = StringAlignment.Center;
                g.DrawString(value, font, brush, x, y, format);
            }
        }

        static void Paper(Bitmap image, Font small)
        {
            var theme = Themes.Current;
            var hue = theme.Accent;
            var ivory = Color.FromArgb(250, 245, 239);
            var tint = theme.Design.Vectors == null ? Color.FromArgb(135, 88, 255) : hue;
            using (var g = Graphics.FromImage(image))
            using (var book = new Font("Georgia", 105, GraphicsUnit.Pixel))
            using (var mark = new Font("Georgia", 52, GraphicsUnit.Pixel))
            using (var path = new GraphicsPath())
            {
                g.Clear(midnight);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                path.AddEllipse(CX - 1390, CY - 1180, 2780, 2360);
                using (var glow = new PathGradientBrush(path))
                {
                    glow.CenterColor = Color.FromArgb(45, tint);
                    glow.SurroundColors = new[] { Color.FromArgb(0, tint) };
                    g.FillRectangle(glow, frame);
                }
                var stars = new Random(543);
                using (var light = new SolidBrush(hue))
                    for (int i = 0; i < 1040; i++)
                    {
                        float x = stars.Next(Width), y = stars.Next(Height);
                        if (x < 1030 && x > 138 && y < 893 && y > 151)
                            continue;
                        light.Color = Color.FromArgb(stars.Next(18, 134), hue);
                        float d = 1 + (float)Math.Pow(stars.NextDouble(), 4) * 2;
                        g.FillEllipse(light, x, y, d, d);
                    }

                StudioArt.Compass(g, X + 30, 227, 63, hue, midnight);
                Label(g, "Wisp", mark, ivory, X + 81, 195);
                Label(g, "W I N D O W S    E F F E C T S", small, Color.FromArgb(176, ivory), X + 247, 218);
                Label(g, theme.Name, book, ivory, X - 5, 360);
                Label(g, "Simulated typing   /   Accelerated charge", small, Color.FromArgb(186, ivory), X, 846);
                Label(g, "C T R L   +   S     /     S L O W   M O T I O N", small, Color.FromArgb(206, hue),
                      CX, 844, true);
            }
        }

        static void Dial(Graphics g, Bitmap paper, int n)
        {
            var hue = Themes.Current.Accent;
            DrawSave(g, paper, n);
            var state = g.Save();
            g.TranslateTransform(CX, CY);
            using (var pen = new Pen(Color.FromArgb(51, hue), 1.3f))
            {
                g.DrawEllipse(pen, -283, -283, 566, 566);
                g.DrawEllipse(pen, -305, -305, 610, 610);
                pen.Color = Color.FromArgb(144, hue);
                g.DrawArc(pen, -305, -305, 610, 610, -90, n * 360f / Frames);
                for (int j = 0; j < 180; j++)
                {
                    int offset = j % 15 == 0 ? 16 : j % 5 == 0 ? 10 : 5;
                    pen.Color = Color.FromArgb(offset * 10, hue);
                    g.DrawLine(pen, 0, -301, 0, -301 + offset);
                    g.RotateTransform(2);
                }
            }
            g.Restore(state);
        }

        static void DrawSave(Graphics g, Bitmap paper, int n)
        {
            var view = SpellScenes.View(10);
            const float width = 489;
            float scale = width / Math.Max(view.Width, view.Height);
            float y = (float)Math.Round(CY - (view.Top + view.Height / 2 - SpellScenes.Side / 2) * scale);
            double u = .17 + n * .63 / Frames;
            if (Themes.Current.Design.Vectors != null)
            {
                GestureClips.Paint(g, GestureKind.Save, u, CX, y, 3.65f * scale);
                return;
            }

            // Frame-based gestures use a finite sequence. Blend adjacent samples over the same background
            // so the slow-motion close-up preserves brightness between frames.
            int last = GestureClips.Shared.library[(int)GestureKind.Save].sequence.Length - 1;
            double source = u * last;
            var box = new Rectangle(CX - 260, CY - 260, 520, 520);
            GestureClips.Paint(g, GestureKind.Save, Math.Floor(source) / last, CX, y, 3.65f * scale);
            using (var next = paper.Clone(box, paper.PixelFormat))
            using (var fade = new ImageAttributes())
            {
                using (var layer = Graphics.FromImage(next))
                    GestureClips.Paint(layer, GestureKind.Save, Math.Ceiling(source) / last,
                                CX - box.X, y - box.Y, 3.65f * scale);
                fade.SetColorMatrix(new ColorMatrix { Matrix33 = (float)(source - Math.Floor(source)) });
                g.DrawImage(next, box, 0, 0, box.Width, box.Height, GraphicsUnit.Pixel, fade);
            }
        }

        static string Phrase(int n)
        {
            string text = Themes.Current.Motto;
            int first = text.IndexOf(' ');
            if (n < 51)
                return text.Substring(0, Math.Max(0, (n - 9) * first / 41));
            if (n < 85)
            {
                int dots = Math.Min(3, Math.Min(1 + (n - 51) / 5, (85 - n) / 5));
                return text.Substring(0, first) + new string('.', dots);
            }
            int length = first + (n - 85) * (text.Length - first) / 84;
            return text.Substring(0, Math.Min(length, text.Length));
        }

        static void Step(Rehearsal run, int n)
        {
            // The caption is a short illustration. Run a longer typing passage through the real meter
            // while the motion of the light and the Enter release stay on the film clock.
            int count = (n >= 14 && n < 63) || (n >= 88 && n <= 172) ? 14 : 1;
            double phase = run.Meter.phase;
            for (int k = 0; k < count; k++)
            {
                var pulse = n == Send ? Rehearsal.Pulse.Enter
                            : count > 1 && (n * count + k) % 3 == 0 ? Rehearsal.Pulse.Type
                                                                     : Rehearsal.Pulse.Rest;
                run.Advance(1.0 / Rate, pulse);
            }
            run.Meter.phase = phase + (run.Meter.phase - phase) / count;
            run.Capture();
            if (n == Send)
            {
                Console.Error.WriteLine("{0} / {1:F3}", Themes.Current.Name, run.Strength);
                if (run.Strength < .97)
                    throw new InvalidDataException("Undercharged");
            }
        }

        static void Write(Graphics g, Font body, Font small, LetterEffects dust, string text, int n, Rehearsal run)
        {
            var hue = Themes.Current.Accent;
            double t = n / (double)Rate;
            var white = Color.FromArgb(241, 239, 251);
            Label(g, text, body, white, X, Y);
            int caret = X + Cell * text.Length;
            if (n < Send && (n < 179 || n >= 196))
                using (var cursor = new SolidBrush(hue))
                    g.FillRectangle(cursor, caret + 1, Y + 4, 3, 63);
            dust.Paint(g, t, false);
            string cue = n >= Send ? Themes.Current.Release.ToUpperInvariant()
                         : n >= 169 ? "ENTER"
                         : n >= 67 && n < 93 ? "BACKSPACE"
                                             : "TYPING";
            Label(g, cue, small, hue, X, 666);
            using (var line = new Pen(Color.FromArgb(56, hue), 2))
            {
                g.DrawLine(line, X + 211, 680, X + 683, 680);
                line.Color = hue;
                float x = X + 211 + 472 * (float)run.Level;
                g.DrawLine(line, X + 211, 680, x, 680);
                StudioArt.Compass(g, x, 680, 24, hue, midnight);
            }
        }

        static void Main()
        {
            using (var picture = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb))
            using (var bg = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb))
            using (var body = new Font("Consolas", 61.8f, GraphicsUnit.Pixel))
            using (var small = new Font("Consolas", 24, GraphicsUnit.Pixel))
            using (var raw = Console.OpenStandardOutput())
            using (var sound = new BinaryWriter(File.Create("performance.pcm")))
            {
                var block = new short[SoundMixer.Block * 2];
                var data = new byte[Width * Height * 4];
                foreach (var theme in Themes.All)
                {
                    Themes.Use(theme.Id);
                    Paper(bg, small);
                    var mix = new SoundMixer();
                    var dust = new LetterEffects();
                    var run = new Rehearsal();
                    int length = 0;
                    for (int n = 0; n < Frames; n++)
                    {
                        Step(run, n);
                        string text = Phrase(n);
                        int diff = text.Length - length;
                        length = text.Length;
                        double t = n / (double)Rate;
                        if (diff != 0)
                        {
                            int index = diff > 0 ? text.Length - 1 : text.Length;
                            dust.Break(new Rectangle(X + Cell * index, Y + 4, Cell, 66), t, diff > 0);
                        }
                        double light = Ease((Frames - n) / 13.0);
                        if (theme.Id != Themes.Default)
                            light *= Ease(n / 11.0);
                        using (var g = Graphics.FromImage(picture))
                        {
                            g.SmoothingMode = SmoothingMode.AntiAlias;
                            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                            g.DrawImageUnscaled(bg, 0, 0);
                            Dial(g, bg, n);
                            Write(g, body, small, dust, text, n, run);
                            Practice.Frame(g, frame, 1.78f, run, false);
                            if (light < 1)
                                using (var fade = new SolidBrush(Color.FromArgb((int)(255 * (1 - light)), midnight)))
                                    g.FillRectangle(fade, frame);
                        }
                        mix.Strike(t, diff > 0, diff < 0, run.Level, run.Strike, SoundMixer.Default);
                        for (int j = 0; j < SoundMixer.Rate / (Rate * SoundMixer.Block); j++)
                        {
                            mix.Render(block, run.Level, .72, SoundMixer.Default);
                            foreach (short value in block)
                                sound.Write((short)(value * light));
                        }
                        var view = picture.LockBits(frame, ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
                        Marshal.Copy(view.Scan0, data, 0, data.Length);
                        picture.UnlockBits(view);
                        raw.Write(data, 0, data.Length);
                    }
                }
            }
            EdgeRenderer.Release();
            GestureClips.Release();
        }
    }
}
