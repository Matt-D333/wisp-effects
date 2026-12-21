// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
// A synthetic writing session using the desktop renderer and sound mixer.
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
        const int Width = 1280, Height = 720, Rate = 50, End = 20 * Rate, Send = 866;
        const int X = 195, Y = 263, Cell = 15, HeightOfLine = 43;
        static readonly string[] lines = { "At the edge of the page, the first thread of light stirs.",
                                           "It follows the ink across the paper and waits.",
                                           "With every word the spell grows a little brighter.",
                                           "A breath. A flicker. A single spark.",
                                           "Then I let the stars go." };
        // Scheduled strokes in the mock document. The last paragraph
        // condenses sustained typing into a short demonstration.
        static readonly int[] start = { 164, 319, 441, 584, 717 };
        static readonly int[] stop = { 300, 428, 569, 693, 801 };
        static readonly Rectangle frame = new Rectangle(0, 0, Width, Height);

        static float Ease(double v)
        {
            v = Math.Max(0, Math.Min(1, v));
            return (float)(v * v * (3 - 2 * v));
        }

        static Point Interpolate(Point a, Point b, float v)
        {
            return new Point(a.X + (int)((b.X - a.X) * v), a.Y + (int)((b.Y - a.Y) * v));
        }

        static Point Mouse(int n)
        {
            Point from = new Point(1117, 537), to = new Point(1015, 283);
            if (n < 60)
                return Interpolate(from, to, Ease(n / 55.0));
            if (n < 112)
                return Interpolate(to, new Point(206, 276), Ease((n - 63) / 48.0));
            if (n < 145)
                return Interpolate(new Point(206, 276), new Point(560, 276), Ease((n - 112) / 30.0));
            return Interpolate(new Point(560, 276), new Point(1093, 510), Ease((n - 153) / 42.0));
        }

        static int Count(int i, int n)
        {
            double u = (n - start[i]) / (double)(stop[i] - start[i]);
            u = Math.Max(0, Math.Min(1, u));
            double progress = u + .014 * Math.Sin(u * Math.PI * 6);
            return Math.Min(lines[i].Length, (int)(progress * lines[i].Length + .01));
        }

        static void Label(Graphics g, string value, Font font, Brush ink, float x, float y)
        {
            g.DrawString(value, font, ink, x, y, StringFormat.GenericTypographic);
        }

        static void EnvironmentArt(Bitmap picture)
        {
            using (var g = Graphics.FromImage(picture))
            using (var clear = new LinearGradientBrush(frame, Color.FromArgb(17, 16, 33),
                                                      Color.FromArgb(28, 24, 45), 36f))
            using (var mono = new Font("Consolas", 16, GraphicsUnit.Pixel))
            using (var book = new Font("Georgia", 51, GraphicsUnit.Pixel))
            using (var gold = new SolidBrush(Color.FromArgb(242, 206, 144)))
            using (var muted = new SolidBrush(Color.FromArgb(177, 171, 202)))
            using (var paper = new SolidBrush(Color.FromArgb(250, 240, 220)))
            using (var line = new Pen(Color.FromArgb(70, 199, 171, 136)))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.FillRectangle(clear, frame);
                Label(g, "W I S P     /     M A G I C", mono, gold, X, 114);
                Label(g, "P R A C T I C E   •   0 1", mono, muted, 860, 114);
                g.DrawLine(line, X, 153, Width - X, 153);
                Label(g, "A note from the observatory", book, paper, X - 2, 176);
                Label(g, "Illustrated session   /   Charge accelerated", mono, muted, X, 586);
                Inlay.Draw(g, new Rectangle(0, 663, Width, 57), 1.25f,
                           new[] { new Rectangle(196, 0, 365, 57), new Rectangle(719, 0, 365, 57) }, false);
                Label(g, "W I S P", mono, gold, 610, 681);
            }
        }

        static void Main()
        {
            using (var picture = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb))
            using (var bg = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb))
            using (var body = new Font("Consolas", 27, GraphicsUnit.Pixel))
            using (var mono = new Font("Consolas", 17, GraphicsUnit.Pixel))
            using (var warm = new SolidBrush(Color.FromArgb(246, 215, 160)))
            using (var paper = new SolidBrush(Color.FromArgb(223, 220, 239)))
            using (var field = new Field())
            using (var raw = Console.OpenStandardOutput())
            using (var sound = new BinaryWriter(File.Create("performance.pcm")))
            {
                EnvironmentArt(bg);
                var block = new short[MagicMix.Block * 2];
                var mix = new MagicMix();
                var dust = new LetterDust();
                var data = new byte[Width * Height * 4];
                var charge = new Charge();
                double phase = 0, strength = 0, held = 0;
                Point pos = Mouse(0);
                for (int n = 0; n < End; n++)
                {
                    bool tick = false, back = n >= 699 && n <= 710 && (n - 699) % 5 == 0;
                    var pt = Mouse(n);
                    double t = n / (double)Rate;
                    using (var g = Graphics.FromImage(picture))
                    {
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                        g.DrawImageUnscaled(bg, 0, 0);
                        if (n < 164)
                        {
                            int w = pt.X - 205;
                            if (n >= 112)
                            {
                                var selection = new Rectangle(201, Y + 1, w, 32);
                                using (var b = new SolidBrush(Color.FromArgb(128, 78, 63, 158)))
                                    g.FillRectangle(b, selection);
                                SelectionLight.Draw(g, new[] { selection }, t - 2.24, 1, 1.2f, false);
                            }
                            Label(g, "An unfinished thought...", body, paper, X, Y);
                        }
                        Point caret = new Point(X, Y);
                        for (int i = 0; i < lines.Length; i++)
                        {
                            if (n < start[i])
                                break;
                            int count = Count(i, n), y = Y + i * HeightOfLine;
                            string text = lines[i].Substring(0, count);
                            if (i == 3 && n >= 694 && n < 709)
                                text += new string('.', n < 699 ? 3 : n < 704 ? 2 : 1);
                            Label(g, text, body, paper, X, y);
                            caret = new Point(X + Cell * text.Length, y);
                            if (count > Count(i, n - 1))
                            {
                                tick = true;
                                dust.Break(new Rectangle(caret.X - Cell, caret.Y, Cell, 31), t, true);
                            }
                            if (i == 3 && back)
                                dust.Break(new Rectangle(caret.X, caret.Y, Cell, 31), t, false);
                        }
                        if (n >= 164 && n < Send && (tick || n % 44 < 30))
                            g.FillRectangle(warm, caret.X, caret.Y + 2, 2, 28);
                        dust.Paint(g, t, false);
                        var stage = n < 63     ? "SCROLL LIGHTNING"
                                    : n < 164  ? "SELECT & DRAG"
                                    : n < 694  ? "TYPING"
                                    : n < 717  ? "BACKSPACE"
                                    : n < 810  ? "FULL CHARGE"
                                    : n < Send ? "ENTER"
                                               : "STARFALL";
                        Label(g, stage, mono, warm, 1080 - stage.Length * 9.4f, 586);
                        if (n == 112)
                            field.Click(pt, 1.38f, t, false);
                        field.silk.Step(pt, 1.25f, t, n >= 112 && n < 146, n == 112, false);
                        if (pt != pos && !(n >= 112 && n < 146))
                            field.Stroke(pos, pt, 1.2f, t, .02, false);
                        pos = pt;
                        field.Area(t, pt, 1.2f);
                        field.Paint(g, t);
                        for (int k = 0; k < 2; k++)
                            Lumen.Paint(g, Rite.Lightning, (n - 20 - 17 * k) / (.55 * Rate), pt.X, pt.Y,
                                        1.35f);
                        if (n < 197)
                        {
                            using (var brush = new SolidBrush(
                                       Color.FromArgb((int)(245 * Ease((197 - n) / 12.0)), 239, 226, 255)))
                                g.FillPolygon(brush, new[] { pt, new Point(pt.X + 7, pt.Y + 21),
                                                             new Point(pt.X + 11, pt.Y + 11),
                                                             new Point(pt.X + 22, pt.Y + 8) });
                        }
                        double trigger = 0;
                        double simulated = t + Math.Min(t, 16.0) * 1.85;
                        if (n < Send)
                        {
                            charge.Advance(simulated, tick ? 3 : 0);
                            phase = charge.phase;
                            held = charge.beat;
                        }
                        if (n == Send)
                        {
                            trigger = strength = charge.Spend(simulated);
                            Console.Error.WriteLine("Released {0:F3} at {1:F2}s", strength, t);
                            if (strength < .90)
                                throw new InvalidDataException("Undercharged");
                        }
                        for (int k = 0; k < 4; k++)
                        {
                            float zoom = 1.24f;
                            if (n < Send)
                                Starlight.Paint(g, Aurora.Band(frame, k, zoom), k, zoom, phase, charge.power,
                                                held, false);
                            else
                                Starlight.ReleaseEdge(g, Aurora.ReleaseBand(frame, k, zoom, strength, false),
                                                      k, zoom, (n - Send) / (Rate * Starlight.Span(strength)),
                                                      strength, false, phase, held);
                        }
                        mix.Strike(t, tick, back, charge.power, trigger, MagicMix.All);
                        for (int j = 0; j < 2; j++)
                        {
                            mix.Render(block, charge.power, .65, MagicMix.All);
                            foreach (var value in block)
                                sound.Write(value);
                        }
                    }
                    var view = picture.LockBits(frame, ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
                    Marshal.Copy(view.Scan0, data, 0, data.Length);
                    picture.UnlockBits(view);
                    raw.Write(data, 0, data.Length);
                }
            }
            Starlight.Release();
            Lumen.Release();
        }
    }
}
