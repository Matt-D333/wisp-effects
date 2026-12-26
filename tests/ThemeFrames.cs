// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Diagnostics;

namespace WispDesktop
{
    internal sealed partial class ChargeDisplay
    {
        internal static void VerifySourceFrame()
        {
            using (var model = new ChargeDisplay())
            {
                for (int i = 0; i < 153; i++)
                    model.Advance(i * .07, 1, false);
                model.shownLevel = model.charge.power;
                model.shownPhase = model.charge.phase;
                model.shownBeat = model.charge.beat;
                model.showing = true;
                double visible = model.shownLevel;
                model.Advance(10.708, 1, true, 1);
                if (model.force != visible || model.carry != model.shownPhase ||
                    model.accentAtRelease != model.shownBeat || model.charge.power <= 0)
                    throw new InvalidOperationException(
                        "Release lost the presented pattern or the next paragraph");
                model.Stop();
                if (model.Busy || model.shownLevel != 0)
                    throw new InvalidOperationException("Stale frame after stop");
            }
        }
    }

    internal static class ThemeFrames
    {
        internal static int[] Read(Bitmap bmp, int[] buffer = null)
        {
            var region = new Rectangle(0, 0, bmp.Width, bmp.Height);
            var data = bmp.LockBits(region, ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
            try
            {
                var result = buffer ?? new int[bmp.Width * bmp.Height];
                Marshal.Copy(data.Scan0, result, 0, result.Length);
                return result;
            }
            finally
            {
                bmp.UnlockBits(data);
            }
        }

        static void Check(bool yes, string what)
        {
            if (!yes)
                throw new InvalidOperationException(Themes.Current.Name + " / " + what);
        }

        // A long run can lose a fraction of a percent of energy on a
        // slower stroke. That must not retime the previous two minutes.
        static void FireTravel()
        {
            const int width = 448, depth = 62;
            var band = new EdgeCanvas();
            Func<double, double, int[]> draw = (phase, level) => {
                var pixels = new int[width * depth];
                band.Bind(pixels, 1, width, 0, width, depth, 2, 1, phase, level, .9, false, 0);
                band.Paint(Themes.Current.Design.Vectors);
                return pixels;
            };
            foreach (double phase in new[] { 38.7, 185.3, 401.2 })
            {
                var start = draw(phase, 1);
                var step = draw(phase + 1.64 / 60, 1);
                var dip = draw(phase + 1.64 / 60, .998);
                int moved = 0, drift = 0;
                for (int i = 8 * width; i < step.Length; i++)
                {
                    int a = (int)((uint)step[i] >> 24);
                    moved += Math.Abs(a - (int)((uint)start[i] >> 24));
                    drift += Math.Abs(a - (int)((uint)dip[i] >> 24));
                }
                Check(moved > 0 && drift * 4 < moved, "fire jumped when typing speed changed");
            }
        }

        // Measure the trail by its centre of opacity. A reflected still
        // can look plausible while travelling against the wheel direction.
        static void ScrollTravel(Theme style)
        {
            const int w = 128, h = 336;
            const GestureKind kind = GestureKind.Scroll;
            var centre = new Point(w / 2, h / 2);
            var pixels = new int[w * h];
            using (var frame = new Bitmap(w, h, PixelFormat.Format32bppPArgb))
            using (var g = Graphics.FromImage(frame))
            foreach (float scale in new[] { 1, 1.5f })
            foreach (int sign in new[] { 1, -1 })
            {
                double start = 0, middle = 0;
                foreach (double u in new[] { .20, .47, .74, .87 })
                {
                    g.Clear(Color.Transparent);
                    if (style.Design.Vectors == null)
                        GestureClips.Shared.Proof(g, centre, kind, u, sign, scale);
                    else
                        Marks.Gesture(g, kind, u, centre.X, centre.Y, scale, 1, sign, sign < 0);
                    Read(frame, pixels);
                    double mass = 0, moment = 0;
                    for (int i = 0; i < pixels.Length; i++)
                    {
                        int alpha = (int)((uint)pixels[i] >> 24);
                        if (alpha == 0)
                            continue;
                        int y = i / w - centre.Y;
                        if (Math.Abs(y) <= 6 * scale && Math.Abs(i % w - centre.X) <= 2 * scale)
                            Check(alpha < 64, "scroll obscured the pointer");
                        moment += alpha * y;
                        mass += alpha;
                    }
                    // At 60 Hz the old pass is near .87 when a continuous
                    // scroll replaces it. A bright tail here looks like a cut.
                    if (u == .87)
                    {
                        Check(mass < middle * .15, "scroll tail cut off during continuous motion");
                        continue;
                    }
                    if (u == .47)
                        middle = mass;
                    Check(mass > 0, "missing scroll frame");
                    double position = sign * moment / (mass * scale);
                    if (u == .20)
                        start = position;
                    else
                        Check(position > start + (u < .5 ? 10 : 35), "scroll travelled the wrong way");
                }
            }
        }

        static void EdgeSeams()
        {
            const int width = 759, depth = 183;
            var band = new EdgeCanvas();
            var pixels = new int[width * depth];
            foreach (double cast in new[] { 0, .12, .22, .46, .72 })
            {
                band.Bind(pixels, 1, width, 0, width, depth, 2, 1.375, 1.83, 1, .81, false, cast);
                Array.Clear(pixels, 0, pixels.Length);
                band.Paint(Themes.Current.Design.Vectors);
                var expected = (int[])pixels.Clone();
                Check(Array.Exists(expected, p => p != 0), "empty edge reference");
                Array.Clear(pixels, 0, pixels.Length);
                // Split through flowers and breaking waves even on a single worker.
                for (int x = 0; x < width; x += 37)
                    band.Clip(x, Math.Min(width, x + 37)).Paint(Themes.Current.Design.Vectors);
                Check(pixels.SequenceEqual(expected), "split edge changed a pixel at release " + cast);
            }
        }

        static void ReleaseMargins(double power, bool whisper, bool compact = false)
        {
            var desktop = compact ? new Rectangle(0, 0, 343, 225) : new Rectangle(0, 0, 1440, 960);
            float dpi = compact ? 1.75f : 1;
            var band = ChargeDisplay.ReleaseBand(desktop, 2, dpi, power, whisper);
            band.Location = Point.Empty;
            using (var image = new Bitmap(band.Width, band.Height, PixelFormat.Format32bppPArgb))
            using (var draw = Graphics.FromImage(image))
                foreach (double u in new[] { .26, .34, .42, .60, .64, .78 })
                {
                    draw.Clear(Color.Transparent);
                    EdgeRenderer.ReleaseEdge(draw, band, 2, dpi, u, power, whisper, whisper ? 5.17 : .32, .72);
                    var pixels = Read(image);
                    for (int x = 0; x < band.Width; x++)
                        Check(((uint)pixels[x] >> 24) < 32, "release clipped at " + u + ", scale " + dpi);
                }
        }

        // Compare with the raw artist, independently of the shared release pass.
        // This also catches an accidental second lift on top of the prism folds.
        static void ArtistRelease(Theme style)
        {
            const int width = 597, height = 126;
            var canvas = new EdgeCanvas();
            using (var bmp = new Bitmap(width, height, PixelFormat.Format32bppPArgb))
            using (var g = Graphics.FromImage(bmp))
            {
                foreach (double u in new[] { .08, .16, .37 })
                {
                    int[] expected = new int[width * height];
                    canvas.Bind(expected, 1, width, 0, width, height, 0, 1, 3.3, 1, .78, false, u);
                    canvas.Paint(style.Design.Vectors);
                    if (style.Design.Tint != null)
                        style.Design.Tint.Paint(expected, expected.Length);
                    g.Clear(Color.Transparent);
                    EdgeRenderer.ReleaseEdge(g, new Rectangle(0, 0, width, height), 0, 1, u, 1, false, 3.3, .78);
                    Check(expected.Any(x => x != 0) && expected.SequenceEqual(Read(bmp)),
                          style.Name + " release differs from the artist at " + u);
                }
            }
        }

        // A missing connection can look like four disconnected bars even
        // when Practice and the desktop agree on every pixel. Look for a
        // clear run across the join, allowing small breaks between strokes.
        static void CheckCorners(Theme style, int[] frame, Rectangle box, float scale, bool lifting = false)
        {
            int seam = ChargeDisplay.Band(box, 0, scale).Height;
            int span = lifting ? seam : Math.Min((int)(38 * scale), seam);
            int start = lifting ? seam - (int)(12 * scale) : Math.Min((int)(18 * scale), seam / 2);
            for (int i = 0; i < 4; i++)
            {
                int empty = 0;
                int end = Math.Min(box.Height / 2, seam + (int)(20 * scale));
                for (int y = start; y < end; y++)
                {
                    int row = (i < 2 ? y : box.Height - 1 - y) * box.Width;
                    bool visible = false;
                    for (int x = 0; x < span; x++)
                    {
                        int col = (i == 0 || i == 3) ? x : box.Width - 1 - x;
                        if (((uint)frame[row + col] >> 24) >= 10)
                        {
                            visible = true;
                            break;
                        }
                    }
                    empty = visible ? 0 : empty + 1;
                    if (empty > 4 * scale)
                        throw new InvalidOperationException(style.Name + " full charge gap at corner " +
                                                            i + " (" + box.Size + ", " + scale + "x)");
                }
            }
        }

        static void Join(Theme style, Rectangle box, float scale, double q, bool subtle)
        {
            using (var rim = new EdgeRenderer.Perimeter())
            using (var image = new Bitmap(box.Width, box.Height, PixelFormat.Format32bppPArgb))
            using (var g = Graphics.FromImage(image))
            {
                int[] before = null;
                foreach (double u in new[] { -1.0, 0, .13, .32, .58, .92 })
                {
                    g.Clear(Color.Transparent);
                    rim.Frame(null, box, scale, 5.31, q, .68, subtle, u, 0, 0, 0);
                    rim.CopyTo(g);
                    int[] data = Read(image);
                    double sum = 0;
                    for (int j = 0; j < data.Length; j++)
                    {
                        if (data[j] == 0)
                            continue;
                        int x = j % box.Width, y = j / box.Width;
                        Check(x <= box.Width / 4 || x >= 3 * box.Width / 4 || y <= box.Height / 4 ||
                                  y >= 3 * box.Height / 4,
                              "energy entered the protected centre");
                        if (u >= .13)
                        {
                            if (style.Design.LiftInWaves)
                                Check(x > 0 && y > 0 && x + 1 < box.Width && y + 1 < box.Height,
                                      "wave still traces the outside of the screen");
                            uint pixel = (uint)data[j], alpha = pixel >> 24;
                            Check((pixel & 255) <= alpha && ((pixel >> 8) & 255) <= alpha &&
                                  ((pixel >> 16) & 255) <= alpha, "invalid release opacity");
                        }
                        sum += (uint)data[j] >> 24;
                    }
                    if (u < 0)
                    {
                        before = data;
                        if (q == 1)
                            CheckCorners(style, data, box, scale);
                    }
                    // A full wave stays connected as the water rises. In
                    // a shallow band the bend disperses after the first lift.
                    if (style.Id == ThemeId.Monsoon && q == 1)
                    {
                        var band = ChargeDisplay.Band(box, 0, scale);
                        var wave = ChargeDisplay.ReleaseBand(box, 0, scale, q, subtle);
                        if (u == .13 || (u == .32 && wave.Height - band.Height >= 15 * scale))
                            CheckCorners(style, data, box, scale, true);
                    }
                    if (u <= .13 && q > .20)
                        Check(sum > 60, "empty edge");
                    if (u == 0 && style.Id != ThemeId.Magic)
                    {
                        int changes = 0;
                        for (int i = 0; i < data.Length; i++)
                            if (before[i] != data[i])
                                changes++;
                        Check(changes == 0, "first release frame changed " + changes + " pixels at " + box +
                                                " " + scale + "x " + q);
                    }

                    g.Clear(Color.Transparent);
                    for (int i = 0; i < 4; i++)
                    {
                        if ((i & 1) != 0 && q < .17)
                            continue;
                        if (u < 0)
                            EdgeRenderer.Paint(g, ChargeDisplay.Band(box, i, scale), i, scale, 5.31, q, .68, subtle);
                        else
                            EdgeRenderer.ReleaseEdge(g, ChargeDisplay.ReleaseBand(box, i, scale, q, subtle), i, scale,
                                                  u, q, subtle, 5.31, .68);
                    }
                    var desktop = Read(image);
                    for (int j = 0; j < data.Length; j++)
                        if (desktop[j] != data[j])
                            throw new InvalidOperationException("Practice differed at " + style.Name + " " +
                                                                box + " " + u);
                }
            }
        }

        // A plate can share its backing array with a much larger previous
        // gesture. Only the current rectangle can contribute to the clip.
        static void PlateBounds()
        {
            const int w = 136, h = 404;
            var pixels = new int[w * h + 1];
            pixels[w * h] = -1;
            Check(Marks.InkBounds(pixels, w, h).IsEmpty, "empty gesture picked up old pixels");
            pixels[w * 120 + 90] = 1 << 24;
            Check(Marks.InkBounds(pixels, w, h) == new Rectangle(86, 116, 9, 9), "faint pixel lost");
            pixels[w * 135 + 1] = -1;
            pixels[w * 150 + 115] = -1;
            pixels[w * 221 + 70] = -1;
            Check(Marks.InkBounds(pixels, w, h) == Rectangle.FromLTRB(0, 116, 120, 226),
                  "side strokes between first and last rows were clipped");
            pixels[0] = pixels[w * h - 1] = -1;
            Check(Marks.InkBounds(pixels, w, h) == new Rectangle(0, 0, w, h), "outer corners lost");
        }

        static void LetterMargins()
        {
            using (var tile = new Bitmap(260, 260, PixelFormat.Format32bppPArgb))
            using (var g = Graphics.FromImage(tile))
            foreach (int h in new[] { 14, 22, 38 })
            foreach (bool writing in new[] { false, true })
            {
                var dust = new LetterEffects();
                dust.Break(new Rectangle(126, 120, h / 2, h), 0, writing);
                double duration = writing ? LetterEffects.Glint : LetterEffects.Life;
                foreach (double fraction in new[] { .17, .45, .72 })
                {
                    g.Clear(Color.Transparent);
                    double t = fraction * duration;
                    var bounds = dust.Area(t);
                    dust.Paint(g, t, false);
                    int[] pixels = Read(tile);
                    bool onLight = false, onDark = false;
                    for (int i = 0; i < pixels.Length; i++)
                    {
                        int p = pixels[i];
                        if (p == 0)
                            continue;
                        Check(bounds.Contains(i % tile.Width, i / tile.Width), "cropped letter effect");
                        int alpha = (int)((uint)p >> 24);
                        int r = (p >> 16) & 255, green = (p >> 8) & 255, b = p & 255;
                        onLight |= alpha - Math.Min(r, Math.Min(green, b)) > 10;
                        onDark |= Math.Max(r, Math.Max(green, b)) > 10;
                    }
                    Check(onLight && onDark, "invisible letter effect");
                }
                Check(dust.Area(duration).IsEmpty, "letter effect lingered past its last frame");
            }
        }

        static void TaskbarGaps()
        {
            foreach (float scale in new[] { 1, 1.25f, 1.5f, 2 })
            using (var image = new Bitmap((int)(460 * scale), (int)(48 * scale), PixelFormat.Format32bppPArgb))
            using (var g = Graphics.FromImage(image))
            {
                var bar = new Rectangle(Point.Empty, image.Size);
                var small = new Rectangle(20, 0, (int)(44 * scale), bar.Height);
                var wide = new Rectangle((int)(90 * scale), 0, (int)(320 * scale), bar.Height);
                foreach (bool whisper in new[] { false, true })
                {
                    g.Clear(Color.Transparent);
                    Inlay.Draw(g, bar, scale, new[] { small, wide }, whisper, 1.9);
                    int[] data = Read(image);
                    bool left = false, right = false;
                    for (int i = (int)Math.Ceiling(5 * scale) * bar.Width; i < data.Length; i++)
                    {
                        if (data[i] == 0)
                            continue;
                        int x = i % bar.Width;
                        if (small.Contains(x, 0))
                            left = true;
                        else if (wide.Contains(x, 0))
                            right = true;
                        else
                            Check(false, "taskbar inlay reached an icon");
                    }
                    Check(left && right, "missing inlay in a narrow or wide gap");
                }
            }
        }

        static void ClickVariations()
        {
            using (var image = new Bitmap(160, 160, PixelFormat.Format32bppPArgb))
            using (var g = Graphics.FromImage(image))
            {
                var strokes = new int[6][];
                for (int i = 0; i < strokes.Length; i++)
                {
                    g.Clear(Color.Transparent);
                    EffectBrush.DrawClick(g, 80, 80, 1.5f, .34f, false, i);
                    strokes[i] = Read(image);
                    Check(Array.Exists(strokes[i], p => (uint)p >> 24 > 30), "empty click " + i);
                    for (int earlier = 0; earlier < i; earlier++)
                        Check(!strokes[i].SequenceEqual(strokes[earlier]), "duplicate click " + i);
                }
                for (int i = strokes.Length - 1; i >= 0; i--)
                {
                    GestureClips.Paint(g, GestureKind.CrossDisplays, .4, 80, 80, 1.5f);
                    g.Clear(Color.Transparent);
                    EffectBrush.DrawClick(g, 80, 80, 1.5f, .34f, false, i);
                    Check(strokes[i].SequenceEqual(Read(image)), "previous effect bled into a click");
                }
            }
        }

        // Reproduce a switch between selecting the renderer and drawing. No race or sleep.
        static int[] PendingFrame(ThemeDesign design)
        {
            using (var image = new Bitmap(300, 180, PixelFormat.Format32bppPArgb))
            using (var g = Graphics.FromImage(image))
            using (var field = new Field())
            {
                GestureClips.Paint(g, GestureKind.Save, .34, 82, 90, 1, design: design);
                field.Stroke(new Point(156, 80), new Point(204, 81), 1, 1, .016, false);
                field.Click(new Point(224, 85), 1, 1, false, false);
                field.Paint(g, 1.062, design);
                return Read(image);
            }
        }

        static void ThemeSwitchDuringFrame()
        {
            var saved = Themes.Current.Id;
            try
            {
                foreach (var first in new[] { ThemeId.Magic, ThemeId.Kaleidoscope })
                {
                    Themes.Use(first);
                    var captured = Themes.Current.Design;
                    var before = PendingFrame(captured);
                    Themes.Use(first == ThemeId.Magic ? ThemeId.Kaleidoscope : ThemeId.Magic);
                    Check(before.Any(p => p != 0) && !before.SequenceEqual(PendingFrame(Themes.Current.Design)),
                          "theme switch needs two distinct visible frames");
                    Check(before.SequenceEqual(PendingFrame(captured)), "theme switch changed an in-flight gesture");
                }
            }
            finally
            {
                Themes.Use(saved);
            }
        }

        static void InspectCues(Theme style)
        {
            if (style.Id == ThemeId.Magic)
                return;
            foreach (GestureKind rite in Enum.GetValues(typeof(GestureKind)))
            {
                if (rite == GestureKind.SwitchApps)
                    continue;
                foreach (int dir in new[] { 0, 1, 2, 3, -1 })
                {
                    var center = new Point(196, 196);
                    Rectangle visible = Marks.Bounds(rite, center, 1.54f, dir);
                    using (var image = new Bitmap(392, 392, PixelFormat.Format32bppPArgb))
                    using (var g = Graphics.FromImage(image))
                    {
                        for (int j = 1; j < 21; j++)
                            Marks.Gesture(g, rite, j / 21.0, center.X, center.Y, 1.54f, 1, dir, dir < 0);
                        var pixels = Read(image);
                        int count = 0;
                        for (int p = 0; p < pixels.Length; p++)
                            if (pixels[p] != 0)
                            {
                                count++;
                                if (!visible.Contains(p % 392, p / 392))
                                    throw new InvalidOperationException(style.Name + " " + rite + " crop " +
                                                                        dir);
                            }
                        Check(count > 12, "empty " + rite);
                    }
                }
            }
        }

        static void CheckView(Bitmap page, int scene, bool poster, int[] data)
        {
            Rectangle view = SpellScenes.View(scene);
            Check(new Rectangle(Point.Empty, page.Size).Contains(view), "preview outside the image");
            Check(((view.X | view.Y | view.Width | view.Height) & 1) == 0, "uneven video crop");
            int visible = 0;
            Read(page, data);
            for (int p = 0; p < data.Length; p++)
            {
                int color = data[p] & 0xffffff;
                if (color == 0x0a0915)
                    continue;
                int light = Math.Abs((color >> 16) - 10) + Math.Abs((color >> 8 & 255) - 9) +
                            Math.Abs((color & 255) - 21);
                if (light < 10)
                    continue;
                Check(view.Contains(p % page.Width, p / page.Width), "cropped gallery frame");
                visible++;
            }
            if (poster)
                Check(visible >= 10, "empty gallery frame " + scene);
        }

        static void Gallery(string folder, Theme style)
        {
            const int size = SpellScenes.Side;
            int frames = 0;
            var data = new int[size * size];
            using (var page = new Bitmap(size, size, PixelFormat.Format32bppPArgb))
            using (var g = Graphics.FromImage(page))
            using (var sheet = new Bitmap(4 * 320, 4 * 266))
            using (var tiles = Graphics.FromImage(sheet))
            using (var font = new Font("Segoe UI Semibold", 13, FontStyle.Regular, GraphicsUnit.Pixel))
            {
                tiles.Clear(Color.FromArgb(19, 20, 32));
                tiles.InterpolationMode = InterpolationMode.HighQualityBilinear;
                for (int j = 0; j < EffectPreview.ById.Length; j++)
                {
                    int scene = EffectPreview.ById[j].Scene;
                    int n = SpellScenes.Length[scene];
                    using (var field = new Field())
                    using (var hud = new VitalHud())
                    {
                        int capture = SpellScenes.Still[scene];
                        for (int f = Math.Min(0, capture); f < n; f++)
                        {
                            SpellScenes.Draw(scene, f, g, hud, field);
                            if (f >= 0)
                                frames++;
                            // A still can fit while either end of the trail
                            // travels outside the frame during a scroll.
                            if (f == capture || scene == 11)
                            {
                                g.Flush(FlushIntention.Sync);
                                CheckView(page, scene, f == capture, data);
                            }
                            if (f == capture)
                            {
                                int x = j % 4 * 320, y = j / 4 * 266;
                                tiles.DrawString((j + 1).ToString("00") + "    " + style.Titles[j], font,
                                                 Brushes.Gainsboro, x + 8, y + 8);
                                var box = new Rectangle(x + 6, y + 30, 307, 229);
                                var state = tiles.Save();
                                tiles.SetClip(box);
                                var fit = SpellScenes.Fit(scene, box.Width, box.Height);
                                fit.Offset(box.Location);
                                tiles.DrawImage(page, fit);
                                tiles.Restore(state);
                            }
                        }
                    }
                }
                sheet.Save(Path.Combine(folder, style.Id + "-gallery.png"), ImageFormat.Png);
            }
            Console.WriteLine("{0} / {1} native gallery frames and edge checks passed", style.Name,
                              frames);
        }

        static void SelectionMargins()
        {
            using (var image = new Bitmap(196, 132, PixelFormat.Format32bppPArgb))
            using (var g = Graphics.FromImage(image))
            foreach (float scale in new[] { 1f, 1.25f, 1.5f, 2f })
            foreach (bool reverse in new[] { true, false })
            foreach (int h in new[] { 8, (int)Math.Round(17 * scale) })
            {
                var rows = new[] {
                    new Rectangle(41, 19, 96, h), new Rectangle(41, 19 + h, 6, h),
                    new Rectangle(59, 19 + 2 * h, 76, h)
                };
                g.Clear(Color.Transparent);
                SelectionLight.Draw(g, rows, .52, 1, scale, reverse);
                int[] pixels = Read(image);
                int ink = 0;
                foreach (int pixel in pixels)
                    if ((uint)pixel >> 24 > 32)
                        ink++;
                Check(ink > 20, "empty selection outline");
                foreach (var r in rows)
                {
                    int gap = (int)Math.Ceiling(1.8 * scale);
                    for (int y = r.Top + h / 3; y < r.Bottom - h / 3; y++)
                    for (int x = 0; x < image.Width; x++)
                    {
                        uint alpha = (uint)pixels[y * image.Width + x] >> 24;
                        if (x > r.Left && x < r.Right - 1)
                            Check(alpha == 0, "selection covered the text");
                        else if (x < r.Left - gap || x > r.Right + gap)
                            Check(alpha < 16, "selection overlapped a neighbouring letter");
                    }
                }
            }
        }

        internal static void Run(string folder)
        {
            try
            {
                PlateBounds();
                ThemeSwitchDuringFrame();
                foreach (var style in Themes.All)
                {
                    Themes.Use(style.Id);
                    if (style.Id == ThemeId.Christmas)
                        ReleaseLightChecks.Run(style);
                    if (style.Id == ThemeId.Blossom || style.Id == ThemeId.Monsoon)
                    {
                        EdgeSeams();
                        ReleaseMargins(.81, false, true);
                        ReleaseMargins(1, true, true);
                    }
                    if (style.Id == ThemeId.Monsoon)
                        Join(style, new Rectangle(0, 0, 343, 225), 3, 1, true);
                    if (style.Id == ThemeId.Warlord)
                        FireTravel();
                    if (!style.Design.LiftInWaves)
                        ArtistRelease(style);
                    if (style.Design.HoldLastFrame)
                        ChargeDisplay.VerifySourceFrame();
                    Join(style, new Rectangle(0, 0, 944, 531), 1, .085, false);
                    Join(style, new Rectangle(0, 0, 990, 510), 1.25f, .62, true);
                    Join(style, new Rectangle(0, 0, 640, 966), 1.5f, .61, false);
                    Join(style, new Rectangle(0, 0, 1280, 645), 1.25f, 1, false);
                    if (style.Design.Palette != null)
                    {
                        var normal = style.Design.Colours;
                        try
                        {
                            style.SetColours(style.Design.Palette.Samples[1]);
                            Join(style, new Rectangle(0, 0, 343, 225), 1.375f, 1, false);
                        }
                        finally
                        {
                            style.SetColours(normal);
                        }
                    }
                    if (style.Id == ThemeId.Glitch || style.Id == ThemeId.Blossom || style.Id == ThemeId.Monsoon)
                    {
                        ReleaseMargins(.61, false);
                        ReleaseMargins(1, true);
                    }
                    ScrollTravel(style);
                    ClickVariations();
                    TaskbarGaps();
                    LetterMargins();
                    InspectCues(style);
                    SelectionMargins();
                    Gallery(folder, style);
                }
            }
            finally
            {
                Themes.Use(ThemeId.Magic);
            }
        }
    }
}
