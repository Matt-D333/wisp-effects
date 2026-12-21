// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace WispDesktop
{
    internal sealed partial class TaskInlay
    {
        internal static int Test(string folder)
        {
            var list = new List<Rectangle> { new Rectangle(15, 0, 66, 72), new Rectangle(432, 0, 992, 72),
                                             new Rectangle(1511, 0, 409, 72) };
            if (Spaces(1920, 72, 1.5f, list).Length != 2)
                throw new InvalidOperationException("Taskbar should have two clear spaces");
            list.Add(new Rectangle(79, 0, 444, 72));
            if (Spaces(1920, 72, 1.5f, list).Length != 1)
                throw new InvalidOperationException("Taskbar should have one clear space");
            list.Add(new Rectangle(1370, 0, 228, 72));
            if (Spaces(1920, 72, 1.5f, list).Length != 0)
                throw new InvalidOperationException("Occluded taskbar still has a clear space");
            var lookup = new TaskInlay();
            Thread task = new Thread(lookup.Scan);
            task.IsBackground = true;
            task.SetApartmentState(ApartmentState.MTA);
            task.Start(null);
            if (!task.Join(4800))
                return 124;
            List<string> lines = new List<string>();
            using (var image = new Bitmap(1920, 400, PixelFormat.Format32bppPArgb)) using (
                var g = Graphics.FromImage(image))
            {
                g.Clear(Color.FromArgb(30, 27, 39));
                int y = 0;
                foreach (var t in lookup.ready)
                {
                    string info = t.area + " " + t.scale + " ";
                    foreach (var z in t.gaps)
                        info += z.ToString();
                    lines.Add(info);
                    if (y + 2 * t.area.Height + 30 > image.Height)
                        break;
                    using (var mask = new Bitmap(
                               t.area.Width, t.area.Height,
                               PixelFormat.Format32bppPArgb)) using (var canvas = Graphics.FromImage(mask))
                    {
                        Inlay.Draw(canvas, new Rectangle(0, 0, mask.Width, mask.Height), t.scale, t.gaps,
                                   false);
                        for (int x = 0; x < mask.Width; x++)
                        {
                            bool inside = false;
                            foreach (var gap in t.gaps)
                                if (gap.Contains(x, 0))
                                    inside = true;
                            if (!inside)
                                for (int k = (int)Math.Ceiling(5 * t.scale); k < mask.Height; k++)
                                    if (mask.GetPixel(x, k).A != 0)
                                        return 125;
                        }
                        g.DrawImageUnscaled(mask, 0, y);
                        y += t.area.Height + 5;
                        g.FillRectangle(Brushes.Lavender, 0, y, mask.Width, mask.Height);
                        Inlay.Draw(g, new Rectangle(0, y, mask.Width, mask.Height), t.scale, t.gaps, true);
                        y += t.area.Height + 20;
                    }
                }
                image.Save(Path.Combine(folder, "Inlay-proof.png"), ImageFormat.Png);
            }
            File.WriteAllLines(Path.Combine(folder, "Inlay-layout.txt"), lines.ToArray());
            lookup.Dispose();
            return 0;
        }
    }
}
