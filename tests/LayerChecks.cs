// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace WispDesktop
{
    internal sealed partial class Layer
    {
        // Test only. Inspect the private Wisp bitmap, never a screen or other app.
        internal int[] TestPixels(Size size)
        {
            canvas.Flush(FlushIntention.Sync);
            int[] sample = new int[size.Width * size.Height];
            for (int j = 0; j < size.Height; j++)
                Marshal.Copy(IntPtr.Add(bits, j * 4 * width), sample, size.Width * j, size.Width);
            return sample;
        }
    }
}
