// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Collections.Generic;
using System.Drawing;

namespace WispDesktop
{
    internal sealed partial class GestureClips
    {
        // Use the same decoding and orientation for the local proof sheet.
        internal void Proof(Graphics g, Point center, GestureKind kind, double u, int dir, float dpi)
        {
            Clip c = library[(int)kind];
            Frame f = c.sequence[Nearest(kind, u)];
            if (f.size == 0)
                return;
            Unpack(c, f);
            int angle = Angle(kind, dir);
            bool reflect = kind == GestureKind.Scroll && dir < 0;
            var box = Place(Rotate(c, f, angle, reflect), center, dpi / 1.5f);
            DrawTile(g, box, f, angle, reflect);
        }

        internal int CompareOrientations(Layer panel, List<string> stats)
        {
            int tests = 0, max = 0;
            for (int i = 0; i < library.Length; i++)
            {
                var kind = (GestureKind)i;
                var clip = library[i];
                int frame = Nearest(kind, i == (int)GestureKind.Scroll ? .415 : .32);
                var f = clip.sequence[frame];
                int[] dirs = kind == GestureKind.CrossDisplays        ? new[] { 0, 1, 2, 3 }
                             : kind == GestureKind.Scroll ? new[] { -1, 1 }
                                                      : new[] { 0 };
                foreach (int d in dirs)
                    foreach (bool reflect in (kind == GestureKind.Scroll ? new[] { true, false }
                                                                     : new[] { false }))
                    {
                        if (!Display(panel, kind, frame, d, reflect, new Point(-8100, -7900), 1.5f, false))
                            return 201;
                        int angle = Angle(kind, d);
                        var r = Rotate(clip, f, angle, reflect);
                        var sample = panel.TestPixels(r.Size);
                        Unpack(clip, f);
                        for (int y = 0; y < f.h; y++)
                            for (int x = 0; x < f.w; x++)
                            {
                                int u = reflect ? f.w - 1 - x : x;
                                int a = angle == 0   ? u
                                        : angle == 1 ? f.h - 1 - y
                                        : angle == 2 ? f.w - 1 - u
                                                     : y;
                                int b = angle == 0   ? y
                                        : angle == 1 ? u
                                        : angle == 2 ? f.h - 1 - y
                                                     : f.w - 1 - u;
                                int expected = pixels[Side * y + x], pixel = sample[b * r.Width + a];
                                if (expected != pixel)
                                    for (int c = 0; c < 32; c += 8)
                                        max = Math.Max(
                                            max, Math.Abs(((pixel >> c) & 255) - ((expected >> c) & 255)));
                            }
                        tests++;
                    }
            }
            panel.Hide();
            stats.Add(tests + " orientation proofs, maximum channel error " + max);
            return max <= 1 ? 0 : 202;
        }
    }
}
