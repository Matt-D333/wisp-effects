// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace WispDesktop
{
    internal static partial class Checks
    {
        static int CheckButtons()
        {
            using (var input = new Buttons())
            {
                for (int cycle = 0; cycle < 5; cycle++)
                {
                    input.Accumulate(1);
                    input.Listen(false);
                    if (input.Registered || input.Sample(false) != 0)
                        return 337;
                    input.Listen(true);
                    if (!input.Registered || input.Sample(false) != 0)
                        return 338;
                }
                if (!input.Registered)
                    return 14;
                input.Accumulate(1);
                input.Accumulate(2);
                input.Accumulate(1);
                input.Accumulate(2);
                if (input.Sample(false) != 2 || input.Sample(false) != 0)
                    return 15;
                input.Accumulate(4 | 16);
                if (input.Sample(false) != 0)
                    return 16;
                if (input.Sample(true) != 1 || input.Sample(true) != 0 || input.Sample(false) != 0)
                    return 17;
                if (input.Sample(true) != 1)
                    return 18;
                input.Accumulate(1);
                if (input.Sample(true) != 0)
                    return 19;
            }
            return 0;
        }

        static int TestArcana(string folder)
        {
            using (var f = new Field())
            {
                int prev = -1;
                for (int batch = 0; batch < 500; batch++)
                {
                    int seen = 0;
                    for (int k = 0; k < EffectBrush.SpellCount; k++)
                    {
                        int id = f.NextClickVariant();
                        if (id == prev || id < 0 || id >= EffectBrush.SpellCount || (seen & (1 << id)) != 0)
                            return 51;
                        seen |= 1 << id;
                        prev = id;
                    }
                }
            }
            using (var pic = new Bitmap(900, 300, PixelFormat.Format32bppPArgb))
            using (var g = Graphics.FromImage(pic))
            {
                g.Clear(Color.FromArgb(28, 19, 51));
                g.FillRectangle(Brushes.FloralWhite, 0, 150, 900, 150);
                for (int i = 0; i < EffectBrush.SpellCount; i++)
                {
                    EffectBrush.DrawClick(g, 75 + i * 150, 75, 1.75f, .25f, false, i);
                    EffectBrush.DrawClick(g, 75 + i * 150, 225, 1.75f, .25f, false, i);
                }
                pic.Save(Path.Combine(folder, "Arcana-proof.png"), ImageFormat.Png);
            }
            // Small sprite sheet of the real click effects for the offline preview.
            using (var grid = new Bitmap(128 * 6, 128 * 25, PixelFormat.Format32bppPArgb))
            using (var ctx = Graphics.FromImage(grid))
            {
                for (int row = 0; row < 25; row++)
                    for (int n = 0; n < EffectBrush.SpellCount; n++)
                    {
                        EffectBrush.DrawClick(ctx, 64 + 128 * n, 64 + 128 * row, 1.18f, row / 25f, false, n);
                    }
                grid.Save(Path.Combine(folder, "Arcana-spells.png"), ImageFormat.Png);
            }
            using (var im = new Bitmap(160, 160, PixelFormat.Format32bppPArgb))
            using (var g = Graphics.FromImage(im))
            {
                for (int i = 0; i < EffectBrush.SpellCount; i++)
                    for (int sub = 0; sub < 2; sub++)
                        for (int frame = 0; frame <= 28; frame++)
                        {
                            g.Clear(Color.Transparent);
                            EffectBrush.DrawClick(g, 80, 80, 1, frame / 28f, sub == 1, i);
                            for (int j = 0; j < 160; j++)
                            {
                                if (im.GetPixel(15, j).A > 3 || im.GetPixel(145, j).A > 3 ||
                                    im.GetPixel(j, 15).A > 3 || im.GetPixel(j, 145).A > 3)
                                    return 52;
                            }
                            if (frame == 28)
                                for (int j = 0; j < 160; j++)
                                    for (int y = 0; y < 160; y++)
                                        if (im.GetPixel(j, y).A != 0)
                                            return 53;
                        }
                using (var f = new Field())
                {
                    g.Clear(Color.Transparent);
                    f.Click(new Point(80, 80), 1, 0, false, false);
                    f.Paint(g, EffectBrush.ClickLife * .25);
                    using (var old = new Bitmap(160, 160, PixelFormat.Format32bppPArgb))
                    using (var gg = Graphics.FromImage(old))
                    {
                        EffectBrush.DrawClick(gg, 80, 80, 1, .25f, false, 0);
                        for (int j = 0; j < 160; j++)
                            for (int y = 0; y < 160; y++)
                                if (im.GetPixel(j, y) != old.GetPixel(j, y))
                                    return 54;
                    }
                    // Repeated clicks crossfade in place. Nothing can survive the final stroke.
                    var point = new Point(80, 80);
                    for (int i = 1; i <= 15; i++)
                    {
                        double time = i * .066;
                        f.Click(point, 1, time, false, true);
                        Rectangle area = f.Area(time + .035, point, 1);
                        if (area.IsEmpty || !area.Contains(point) || area.Width > 84 || area.Height > 84)
                            return 55;
                        g.Clear(Color.Transparent);
                        f.Paint(g, time + .035);
                    }
                    if (!f.Area(1 + EffectBrush.ClickLife, point, 1).IsEmpty || f.Active)
                        return 56;
                }
            }
            return 0;
        }
    }
}
