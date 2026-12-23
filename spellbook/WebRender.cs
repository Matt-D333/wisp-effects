// Wisp by @Matt-D333. SPDX-License-Identifier: GPL-3.0-only
// Offscreen entry point for gallery and charge comparisons. Only synthetic scene inputs.
// No application startup, hooks, audio output, probes or desktop capture.
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace WispDesktop
{
    internal static class WebRender
    {
        const int Side = SpellScenes.Side;
        const PixelFormat Format = PixelFormat.Format32bppPArgb;

        static void Catalog()
        {
            foreach (var theme in Themes.All)
            {
                Themes.Use(theme.Id);
                var m = theme.Mix ?? new VoiceBalance(1, 1, 1, 1, 1, 1);
                Console.WriteLine("{0}\t{1}\t{2}\t{3}\t{4},{5},{6},{7},{8},{9}",
                                  theme.Id, theme.Name, theme.Motto, theme.Release,
                                  m.Tap, m.Erase, m.Bed, m.Rush, m.Body, m.Accents);
                var palette = theme.Design.Palette;
                if (palette == null)
                    Console.WriteLine("-");
                else
                {
                    Console.WriteLine("{0}\t{1}\t{2}", palette.First, palette.Second, palette.Samples.Length);
                    for (int i = 0; i < palette.Samples.Length; i++)
                        Console.WriteLine("{0}\t{1}", palette.Names[i], palette.Samples[i]);
                }
                foreach (var action in EffectPreview.InOrder)
                {
                    int j = (int)action.Id, scene = action.Scene;
                    var view = SpellScenes.View(scene);
                    Console.WriteLine("{0}\t{1}\t{2}\t{3}\t{4}\t{5}\t{6}\t{7}\t{8}",
                                      action.Id, scene, SpellScenes.Length[scene], action.Name,
                                      theme.Titles[j], action.Trigger, theme.Notes[j], view.Width, view.Height);
                }
            }
        }

        static void Save(string path, int w, int h, Action<Graphics> paint)
        {
            using (var bmp = new Bitmap(w, h, Format))
            {
                using (var g = Graphics.FromImage(bmp)) paint(g);
                bmp.Save(path, ImageFormat.Png);
            }
        }

        // A true, transparent sample of the bottom edge as in ThemeTile, plus
        // matching reference swatches of each letter and release behaviour.
        static void Samples(string dir)
        {
            Directory.CreateDirectory(dir);
            foreach (var theme in Themes.All)
            {
                Themes.Use(theme.Id);
                string key = Path.Combine(dir, theme.Id.ToString().ToLowerInvariant());
                Save(key + "-strip.png", 1024, 192, g => {
                    EdgeRenderer.Paint(g, new Rectangle(0, 0, 1024, 192), 2, 1.75f, 5.4, .99, .72, false);
                });
                Save(key + "-ink.png", 768, 344, g => {
                    for (int i = 0; i < 8; i++)
                    {
                        int x = 96 + i % 4 * 192;
                        int y = i < 4 ? 106 : 286;
                        var dust = new LetterEffects();
                        dust.Break(new Rectangle(x - 14, y - 28, 28, 56), 0, i < 4);
                        dust.Paint(g, (i < 4 ? .216 : .365) * (.16 + .195 * (i % 4)), false);
                    }
                });
                Save(key + "-release.png", 1024, 768, g => {
                    for (int i = 0; i < 4; i++)
                    {
                        var rect = new Rectangle(0, 192 * i, 1024, 192);
                        var old = g.Save();
                        g.SetClip(rect);
                        EdgeRenderer.ReleaseEdge(g, rect, 2, 1.2f, .205 * i, 1, false, 3.30, .78);
                        g.Restore(old);
                    }
                });
            }
        }

        static void Replay(int scene, string poster, bool frames)
        {
            int still = SpellScenes.Still[scene];
            using (var field = new Field())
            using (var hud = new VitalHud())
            using (var bmp = new Bitmap(Side, Side, Format))
            using (var g = Graphics.FromImage(bmp))
            {
                var view = SpellScenes.View(scene);
                int row = view.Width * 4;
                var data = new byte[row * view.Height];
                Stream stdout = frames ? Console.OpenStandardOutput() : Stream.Null;
                for (int i = Math.Min(0, still); i < (frames ? SpellScenes.Length[scene] : still + 1); i++)
                {
                    SpellScenes.Draw(scene, i, g, hud, field);
                    if (i == still)
                        using (var crop = bmp.Clone(view, Format)) crop.Save(poster, ImageFormat.Png);
                    if (!frames || i < 0)
                        continue;
                    var raw = bmp.LockBits(view, ImageLockMode.ReadOnly, Format);
                    try
                    {
                        for (int y = 0; y < view.Height; y++)
                            Marshal.Copy(raw.Scan0 + y * raw.Stride, data, y * row, row);
                    }
                    finally
                    {
                        bmp.UnlockBits(raw);
                    }
                    stdout.Write(data, 0, data.Length);
                }
            }
        }

        // Read only synthetic (seconds, pulse count or -1 for release) pairs
        // from the test process. The desktop class owns all expected values.
        static void ChargeTrace()
        {
            var charge = new Charge();
            string row;
            while ((row = Console.ReadLine()) != null)
            {
                var parts = row.Split(' ');
                double seconds = double.Parse(parts[0]);
                int n = int.Parse(parts[1]);
                double spent = 0;
                if (n == -1) spent = charge.Spend(seconds);
                else charge.Advance(seconds, n);
                Console.WriteLine("{0:R} {1:R} {2:R} {3} {4:R}",
                    charge.power, charge.beat, charge.phase, charge.Armed ? 1 : 0, spent);
            }
        }

        public static void Main(string[] args)
        {
            System.Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            Console.OutputEncoding = new UTF8Encoding(false);
            if (args[0] == "list") Catalog();
            else if (args[0] == "samples") Samples(args[1]);
            else if (args[0] == "charge") ChargeTrace();
            else if (args[0] == "poster" || args[0] == "clip")
            {
                Themes.Use((ThemeId)Enum.Parse(typeof(ThemeId), args[1], true));
                Replay(int.Parse(args[2]), args[3], args[0] == "clip");
            }
            else throw new ArgumentException("Expected list, samples, charge, poster or clip");
            EdgeRenderer.Release();
        }
    }
}
