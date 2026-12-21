// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

namespace WispDesktop
{
    internal static partial class Checks
    {
        static int TestPointerChanges(string folder)
        {
            var pan = new TwoFingerPan();
            if (pan.Sample(.2, .23, .40, .36, .40, false) != 0 ||
                pan.Sample(.21, .23, .401, .36, .401, false) != 0 ||
                pan.Sample(.22, .23, .409, .36, .409, false) != 1 ||
                pan.Sample(.23, .23, .383, .36, .383, false) != -1 ||
                pan.Sample(.24, .23, .35, .36, .35, true) != 1 ||
                pan.Sample(.25, .4, .36, .53, .36, false) != 0 ||
                pan.Sample(.26, .34, .36, .61, .36, false) != 0 ||
                pan.Sample(.75, .34, .26, .61, .26, false) != 0)
                return 550;
            pan.Reset();
            if (pan.Sample(.76, .34, .23, .61, .23, false) != 0)
                return 551;
            using (var mouse = new Buttons(true, delegate { return true; }, delegate { return true; }))
            {
                var data = Marshal.AllocHGlobal(48);
                try
                {
                    Marshal.WriteInt32(data, 0, 0);
                    Marshal.WriteInt16(data, 28, 0x401);
                    Marshal.WriteInt16(data, 30, -1);
                    mouse.Accept(data, 30, 0);
                    if (mouse.TakeScroll() != 0 || mouse.Sample(false) != 0)
                        return 552;
                    mouse.Accept(data, 48, .01);
                    if (mouse.TakeScroll() != -1 || mouse.Sample(false) != 1 || mouse.TakeScroll() != 0)
                        return 553;
                    Marshal.WriteInt16(data, 28, 0x400);
                    mouse.Accept(data, 48, .02);
                    Marshal.WriteInt16(data, 30, 120);
                    mouse.Accept(data, 48, .03);
                    if (mouse.TakeScroll() != 120)
                        return 554;
                    Marshal.WriteInt16(data, 28, 0x800);
                    mouse.Accept(data, 48, .04);
                    if (mouse.TakeScroll() != 0)
                        return 555;
                    mouse.Accept(data, 4100, .05);
                    Marshal.WriteInt32(data, 0, 2);
                    if (new PadReports().Decode(data, 24, 1, false) != 0)
                        return 556;
                }
                finally
                {
                    Marshal.FreeHGlobal(data);
                }
            }
            var screen = new Rectangle(-1920, 0, 1920, 1080);
            var point = new Point(-1300, 125);
            var input = new[] {
                new System.Windows.Rect(-1650, 115, 355, 21),  System.Windows.Rect.Empty,
                new System.Windows.Rect(-1400, 110, 120, 300), new System.Windows.Rect(-1950, 94, 898, 20),
                new System.Windows.Rect(-1770, 73, 677, 20),   new System.Windows.Rect(-1770, 52, 677, 20),
                new System.Windows.Rect(-1770, 31, 677, 20),
            };
            var near = SelectionGlow.Near(input, point, screen);
            if (near == null || near.Length != 5 || near[0].Right != -1295 || near[1].Left != -1920 ||
                SelectionGlow.Near(input, new Point(-43, 1031), screen) != null ||
                SelectionGlow.Near(input, point, Rectangle.Empty) != null ||
                SelectionGlow.Near(null, point, screen) != null)
                return 557;
            if (SelectionGlow.Afterglow(.3) < .99 || SelectionGlow.Afterglow(2.5) != 1 ||
                SelectionGlow.Afterglow(3.2) <= 0 || SelectionGlow.Afterglow(3.6) > 0 ||
                !SelectionGlow.Same(near, (Rectangle[])near.Clone()) || SelectionGlow.Same(near, null) ||
                SelectionGlow.Same(near, new[] { near[0] }))
                return 627;
            var shifted = (Rectangle[])near.Clone();
            shifted[0].Offset(1, 0);
            if (SelectionGlow.Same(near, shifted))
                return 628;
            using (var image = new Bitmap(560, 160, PixelFormat.Format32bppPArgb)) using (
                Graphics g = Graphics.FromImage(image))
            {
                var rows = new[] { new Rectangle(67, 78, 294, 32), new Rectangle(100, 45, 361, 32) };
                SelectionLight.Draw(g, rows, .31, .95, 1.5f, false);
                if (image.GetPixel(100, 109).A == 0 || image.GetPixel(110, 89).A != 0 ||
                    image.GetPixel(300, 64).A != 0 || image.GetPixel(367, 25).A != 0)
                    return 558;
                image.Save(Path.Combine(folder, "Selection-proof.png"), ImageFormat.Png);
            }
            return 0;
        }
    }
}
