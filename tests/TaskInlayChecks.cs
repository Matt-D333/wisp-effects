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
        // Stand in for an existing layout without creating a window or contacting Explorer.
        internal Func<bool> SeedLayout(double validUntil = double.PositiveInfinity)
        {
            active = true;
            expires = validUntil;
            holdUntil = 0;
            var layout = bars = new List<Target>();
            return () => active && ReferenceEquals(bars, layout);
        }

        internal static void VerifySurveyLifetime()
        {
            using (var inlay = new TaskInlay())
            {
                var kept = inlay.SeedLayout(1.2);
                inlay.Hold(.1);
                inlay.Hold(.4);
                if (!kept() || inlay.pending != null)
                    throw new InvalidOperationException("Brief gap cleared or remeasured the taskbar");
                inlay.Hold(.46);
                if (kept())
                    throw new InvalidOperationException("Repeated gaps extended the hold");
                kept = inlay.SeedLayout(.7);
                inlay.Hold(.6);
                inlay.Hold(.71);
                if (kept())
                    throw new InvalidOperationException("Held an expired taskbar layout");

                inlay.SeedLayout();
                var old = inlay.pending = new Survey { expires = 6 };
                inlay.Step(1.05, false, false);
                inlay.TakeSurvey(1.1);
                if (inlay.pending != old || inlay.bars != null)
                    throw new InvalidOperationException("Overlapping shell queries after pause");
                old.result = new List<Target> { new Target() };
                inlay.TakeSurvey(1.11);
                if (inlay.pending != null || inlay.bars != null)
                    throw new InvalidOperationException("Reused taskbar gaps after pause");

                var gaps = new List<Target> { new Target() };
                inlay.pending = new Survey { result = gaps, expires = 6.2 };
                inlay.TakeSurvey(1.3);
                if (inlay.bars != gaps || inlay.expires != 6.2)
                    throw new InvalidOperationException("Fresh taskbar layout lost");
                inlay.pending = new Survey { result = old.result, expires = 8 };
                inlay.TakeSurvey(8.1);
                if (inlay.bars != gaps || inlay.expires != 6.2)
                    throw new InvalidOperationException("Accepted expired taskbar layout");
            }
        }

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
            var survey = new Survey();
            Thread task = new Thread(Scan);
            task.IsBackground = true;
            task.SetApartmentState(ApartmentState.MTA);
            task.Start(survey);
            if (!task.Join(4800))
                return 124;
            List<string> lines = new List<string>();
            using (var image = new Bitmap(1920, 400, PixelFormat.Format32bppPArgb)) using (
                var g = Graphics.FromImage(image))
            {
                g.Clear(Color.FromArgb(30, 27, 39));
                int y = 0;
                foreach (var t in survey.result)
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
            return 0;
        }
    }
}
