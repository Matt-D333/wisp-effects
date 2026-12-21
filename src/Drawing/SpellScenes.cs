// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace WispDesktop
{
    // One renderer for the in-app gallery and the offline Spellbook clips.
    internal static class SpellScenes
    {
        internal const int Side = 672;
        internal static readonly int[] Length = { 181, 176, 225, 138, 172, 164, 96,
                                                  331, 112, 57,  61,  91,  56 };
        // A negative click frame is the six-variant contact sheet.
        internal static readonly int[] Still = { -1, 61, 149, 66, 61, 64, 30, 115, 11, 18, 22, 17, 23 };

        static Rectangle Frame(int width, int height, int x = 0, int y = 0)
        {
            return new Rectangle((Side - width) / 2 + x, (Side - height) / 2 + y, width, height);
        }

        // One camera for the Windows preview, browser movie and poster.
        // Keep its centre fixed throughout the clip, including during fades.
        internal static Rectangle View(int scene)
        {
            ThemeId id = Themes.Current.Id;
            switch (scene)
            {
            case 0: return Frame(512, 376, 0, -8);
            case 1: return Frame(476, 384, 0, -14);
            case 2: return Frame(508, 376);
            case 3: return Frame(528, 308, 0, 10);
            case 4: return Frame(552, 372, 0, -66);
            case 5: return Frame(568, 308, -10);
            case 6: return Frame(Side, 160);
            case 7: return Frame(436, 204, -42);
            case 8: return Frame(600, 420, 8, -20);
            case 9:
                if (id == ThemeId.Warlord || id == ThemeId.Glitch)
                    return Frame(340, 248, -10);
                if (id == ThemeId.Blossom)
                    return Frame(252, 256, 12, 8);
                return Frame(468, 456, 6, -12);
            case 10:
                if (id == ThemeId.Warlord)
                    return Frame(356, 276, 0, -22);
                if (id == ThemeId.Glitch)
                    return Frame(288, 256);
                if (id == ThemeId.Blossom)
                    return Frame(224, 240);
                return Frame(456, 456, 0, -10);
            case 11: return Themes.Original ? Frame(380, 464) : Frame(348, 636);
            case 12: return Themes.Original ? Frame(580, 628, -24) : Frame(508, 380, -8);
            default: throw new ArgumentOutOfRangeException("scene");
            }
        }

        internal static RectangleF Fit(int scene, int width, int height)
        {
            Rectangle view = View(scene);
            float scale = Math.Min(width / (float)view.Width, height / (float)view.Height);
            return new RectangleF((width - view.Width * scale) * .5f - view.X * scale,
                                  (height - view.Height * scale) * .5f - view.Y * scale,
                                  Side * scale, Side * scale);
        }

        static double Ease(double x)
        {
            double v = Math.Min(1, Math.Max(0, x));
            return v * v * (3 - 2 * v);
        }

        static Point At(double t)
        {
            double x = -196 + 392 * t, y = 88 - 54 * Math.Sin(t * Math.PI * 2.4);
            return new Point((int)x, (int)y);
        }

        internal static void Draw(int i, int n, Graphics g, VitalHud hud, Field field, bool quiet = false)
        {
            double t = n / 60.0;
            g.ResetTransform();
            g.ResetClip();
            g.Clear(Color.FromArgb(10, 9, 21));
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TranslateTransform(Side / 2, Side / 2);
            if (i >= 8)
            {
                Inspect(i, t, g, quiet);
            }
            else if (i == 6)
            {
                // Normal speed twice, then a slower close-up.
                double u = t < .43   ? t / Starlight.RiftTime
                           : t < .83 ? (t - .43) / Starlight.RiftTime
                                     : (t - .83) / .72;
                Starlight.Rift(g, new Rectangle(-317, -46, 634, 92), 2.8f, u, quiet);
            }
            else if (i == 4)
            {
                string word = Themes.Current.Id == ThemeId.Kaleidoscope ? "Prisms"
                              : Themes.Current.Id == ThemeId.Warlord   ? "Cinder"
                              : Themes.Current.Id == ThemeId.Glitch  ? "Signal"
                              : Themes.Current.Id == ThemeId.Blossom ? "Petals"
                                                                     : "Aurora";
                var dust = new LetterDust();
                int visible = 0;
                const int W = 48, H = 98, X = -144, Y = 12;
                for (int j = 0; j < word.Length; j++)
                {
                    int born = 8 + j * 10;
                    if (n >= born)
                    {
                        visible++;
                        dust.Break(new Rectangle(X + j * W, Y - H / 2, W, H), born / 60.0, true);
                    }
                }
                for (int j = 0; j < word.Length; j++)
                {
                    int gone = 92 + j * 8;
                    if (n >= gone)
                    {
                        visible--;
                        dust.Break(new Rectangle(X + (word.Length - 1 - j) * W, Y - H / 2, W, H),
                                   gone / 60.0);
                    }
                }
                using (var face = new Font("Consolas", 86, FontStyle.Regular, GraphicsUnit.Pixel)) using (
                    var sf =
                        new StringFormat {
                            Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center
                        }) using (var cursor =
                                      new SolidBrush(Themes.Original
                                                         ? Color.FromArgb(145, 192, 150, 255)
                                                         : Color.FromArgb(157, Themes.Current.Accent)))
                {
                    for (int j = 0; j < visible; j++)
                        g.DrawString(word[j].ToString(), face, Brushes.AntiqueWhite,
                                     new PointF(X + W * j + W / 2, Y), sf);
                    if (n < 148)
                        g.FillRectangle(cursor, X + W * visible, Y - 40, 3, 80);
                }
                dust.Paint(g, t, quiet);
            }
            else if (i == 7)
            {
                // A synthetic two-line editor. Production receives just the rectangles.
                const int x = -210, height = 54;
                double progress = Ease((t - .26) / 1.43);
                float fade = (float)(1 - Ease((t - 5.11) / .38));
                using (var type = new Font("Georgia", 39, FontStyle.Regular, GraphicsUnit.Pixel)) using (
                    var ink = new SolidBrush(Color.FromArgb(
                        (int)(fade * 239), 243, 228,
                        206))) using (var tint =
                                          new SolidBrush(
                                              Themes.Original
                                                  ? Color.FromArgb((int)(fade * 148), 78, 62, 153)
                                                  : Color.FromArgb((int)(fade * 53), Themes.Current.Accent)))
                {
                    string line1 = Themes.Original ? "Between two stars" : "A moment in time";
                    string line2 = Themes.Original ? "a little light is left." : "held on the page.";
                    int w1 = (int)Math.Ceiling(g.MeasureString(line1, type).Width);
                    int w2 = (int)Math.Ceiling(g.MeasureString(line2, type).Width);
                    int w = (int)((w1 + w2) * progress);
                    var first = new Rectangle(x, -height, Math.Min(w, w1), height);
                    var next = new Rectangle(x, 0, Math.Max(0, w - w1), height);
                    g.FillRectangle(tint, first);
                    g.FillRectangle(tint, next);
                    g.DrawString(line1, type, ink, x, 4 - height);
                    g.DrawString(line2, type, ink, x, 4);
                    if (w > 0 && t < 5.21)
                    {
                        var lines = w > w1 ? new[] { next, first } : new[] { first };
                        double a = .97 * Ease(progress * 10) * SelectionGlow.Afterglow(t - 1.69);
                        SelectionLight.Draw(g, lines, t, a, 3.2f, quiet);
                    }
                }
            }
            else if (i == 5)
            {
                double f = Ease((t - .15) / 1.73);
                var p = new Point((int)(-221 + 442 * f), (int)(94 * Math.Sin(2.5 * Math.PI * f + .5)));
                if (n == 9)
                    field.Click(p, 2.1f, t, quiet, false);
                if (n >= 9)
                    field.silk.Step(p, 3.2f, t, t < 1.96, n == 9, quiet);
                field.Paint(g, t);
            }
            else if (i == 0)
            {
                // Actual timing for each stroke with a short breath in between.
                if (n < 0)
                {
                    for (int k = 0; k < 6; k++)
                    {
                        float x = -164 + 164 * (k % 3), y = k < 3 ? -87 : 87;
                        Magic.Cast(g, x, y, 2.63f, .34f, quiet, k);
                    }
                }
                else
                {
                    int pick = Math.Min(5, n / 30);
                    double life = (n % 30) / (60 * Magic.ClickLife);
                    if (life <= 1)
                        Magic.Cast(g, 0, 0, 4.15f, (float)life, quiet, pick);
                }
            }
            else if (i == 1)
            {
                if (n >= 12 && n < 82 || n >= 91 && n < 161)
                {
                    double since = (n - (n >= 91 ? 91 : 12)) / 60.0;
                    var a = At(Ease((since - 1 / 60.0) / 1.16));
                    var b = At(Ease(since / 1.16));
                    field.Stroke(a, b, 2.2f, t, 1 / 60.0, quiet);
                }
                field.Paint(g, t);
                var tmp = g.Save();
                float size = (float)(1.85 * Ease((n - 21) / 12.0) * (1 - Ease((n - 147) / 12.0)));
                if (size > .01f)
                {
                    g.TranslateTransform(-116 * size, -112 - 38 * size);
                    g.ScaleTransform(size, size);
                }
                // A fictional, slowly changing example. No machine data in the guide.
                var m = hud.meter;
                if (n == 0)
                {
                    m.ram = 10.6;
                    m.totalRam = 15.3;
                    m.app = .7;
                    m.mb = 154;
                    m.temp = 485;
                    for (int k = 0; k < 19; k++)
                        hud.Add(10 + Math.Abs(Math.Sin(k * .8)) * 27 + (k == 7 ? 37 : 0));
                }
                if (n % 60 == 0)
                {
                    m.cpu = n == 0 ? 23 : n == 60 ? 27 : 19;
                    m.app = n == 0 ? .7 : n == 60 ? .5 : .2;
                    hud.Add(m.cpu);
                }
                if (size > .01f)
                    hud.Draw(g);
                g.Restore(tmp);
            }
            else if (i == 2)
            {
                Rectangle frame = new Rectangle(-237, -170, 474, 340);
                // In the new materials, frame 150 is the last fully-lit
                // frame. Hold that exact drawing at release frame 151.
                double onset = Themes.Original ? 2.51 : 151.0 / 60;
                double u = (t - onset) / Starlight.Span(1);
                if (u >= 1)
                    return;
                for (int edge = 0; edge < 4; edge++)
                {
                    Rectangle band = u < 0 ? Aurora.Band(frame, edge, .81f)
                                           : Aurora.ReleaseBand(frame, edge, .81f, 1, quiet);
                    var old = g.Save();
                    g.SetClip(band);
                    if (u < 0)
                        Starlight.Paint(g, band, edge, .81f, 1.32 * t, Ease(t / 1.82), .78, quiet);
                    if (u >= 0)
                        Starlight.ReleaseEdge(g, band, edge, .81f, u, 1, quiet,
                                              (Themes.Original ? 2.51 : 2.50) * 1.32, .78);
                    g.Restore(old);
                }
            }
            else
            {
                // Two simulated inlays on light and dark bars. The desktop is never read.
                for (int j = 0; j < 2; j++)
                {
                    float f = (float)Ease((t - .17 * j) * 1.8);
                    if (f <= 0)
                        continue;
                    int y = (j == 0 ? -118 : 18) + (int)((1 - f) * 26);
                    var bar = new Rectangle(-245, y, 490, 98);
                    var state = g.Save();
                    g.SetClip(new Rectangle(bar.Left, bar.Top, (int)(490 * f), 98));
                    using (var b = new SolidBrush(j == 0 ? Color.FromArgb(24, 19, 40)
                                                         : Color.FromArgb(228, 226, 249)))
                        g.FillRectangle(b, bar);
                    var gap = new Rectangle(j == 0 ? 6 : 14, 0, 464, 98);
                    Inlay.Draw(g, bar, 2.05f, new[] { gap }, quiet, t);
                    g.Restore(state);
                }
            }
        }

        static void Inspect(int id, double t, Graphics g, bool quiet)
        {
            if (quiet)
                g.ScaleTransform(.78f, .78f);
            // Shared clip frames, rendered directly into the local preview.
            // These demonstrations never call the clipboard or synthesize input.
            if (id == 8)
            {
                Lumen.Paint(g, Rite.Gather, t / Lumen.Duration(Rite.Gather), -96, 0, 3.2f);
                double h = Ease((t - .39) / .52);
                float fade = (float)(Ease((t - .34) / .11) * (1 - Ease((t - .84) / .13)));
                Lumen.Paint(g, Rite.Ember, h, (float)(-96 + 192 * h), (float)(-46 * Math.Sin(h * Math.PI)),
                            3.8f, fade);
                Lumen.Paint(g, Rite.Scatter, (t - .89) / Lumen.Duration(Rite.Scatter), 96, 0, 3.4f);
            }
            else if (id == 11)
            {
                Lumen.Paint(g, Rite.Lightning, t / Lumen.Duration(Rite.Lightning), -67, 0, 2.9f);
                g.ScaleTransform(1, -1);
                Lumen.Paint(g, Rite.Lightning, (t - .84) / Lumen.Duration(Rite.Lightning), 67, 0, 2.9f);
            }
            else if (id == 12)
            {
                Lumen.Paint(g, Rite.Gate, t / Lumen.Duration(Rite.Gate), 0, 0, 3.65f);
            }
            else
            {
                var kind = id == 9 ? Rite.Rewind : Rite.Seal;
                Lumen.Paint(g, kind, t / Lumen.Duration(kind), 0, 0, 3.65f);
            }
        }
    }
}
