// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static class InspectMoonsteel
{
    [StructLayout(LayoutKind.Sequential)]
    struct INFO
    {
        public int type, x, y;
        public IntPtr mask, bmp;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct BMP
    {
        public int type, width, height, bytes;
        public ushort planes, bits;
        public IntPtr data;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern IntPtr LoadImage(IntPtr inst, string name, uint type, int w, int h, uint flags);
    [DllImport("user32.dll")]
    static extern bool DestroyCursor(IntPtr cursor);
    [DllImport("user32.dll")]
    static extern bool GetIconInfo(IntPtr cursor, out INFO info);
    [DllImport("gdi32.dll")]
    static extern int GetObjectW(IntPtr bitmap, int size, out BMP data);
    [DllImport("gdi32.dll")]
    static extern bool DeleteObject(IntPtr obj);
    [DllImport("user32.dll")]
    static extern bool DrawIconEx(IntPtr dc, int x, int y, IntPtr cursor, int width, int height, int frame,
                                  IntPtr brush, int how);

    static string Info(IntPtr cur)
    {
        if (cur == IntPtr.Zero)
            throw new System.ComponentModel.Win32Exception();
        INFO i;
        if (!GetIconInfo(cur, out i))
            throw new Exception("Missing icon data");
        try
        {
            BMP b;
            if (i.type != 0 || GetObjectW(i.bmp, Marshal.SizeOf(typeof(BMP)), out b) == 0 || b.bits != 32 ||
                b.width != b.height)
                throw new Exception("Cursor has no 32-bit colour plane");
            return b.width + "x" + b.height + " @" + i.x + "," + i.y;
        }
        finally
        {
            if (i.mask != IntPtr.Zero)
                DeleteObject(i.mask);
            if (i.bmp != IntPtr.Zero)
                DeleteObject(i.bmp);
        }
    }

    static uint Draw(IntPtr cur, int frame, Bitmap sheet, int x, int y, int n)
    {
        using (var g = Graphics.FromImage(sheet))
        {
            var dc = g.GetHdc();
            try
            {
                if (!DrawIconEx(dc, x, y, cur, n, n, frame, IntPtr.Zero, 3))
                    throw new Exception("Windows could not draw frame " + frame);
            }
            finally
            {
                g.ReleaseHdc(dc);
            }
        }
        uint fingerprint = 2166136261;
        unchecked
        {
            for (int yy = y; yy < y + n; yy++)
                for (int xx = x; xx < x + n; xx++)
                    fingerprint = (fingerprint ^ (uint)sheet.GetPixel(xx, yy).ToArgb()) * 16777619;
        }
        return fingerprint;
    }

    static uint Swatch(IntPtr cursor, int frame)
    {
        using (var pic = new Bitmap(64, 64, PixelFormat.Format32bppPArgb))
        {
            using (var g = Graphics.FromImage(pic)) g.Clear(Color.FromArgb(32, 23, 47));
            return Draw(cursor, frame, pic, 0, 0, 64);
        }
    }

    static int Main(string[] args)
    {
        if (args.Length != 2)
            return 64;
        Console.WriteLine(Check(args[0], args[1]));
        Console.WriteLine(Check(args[0], Path.Combine(Path.GetDirectoryName(args[1]), "Wildfire.png"),
                                "Wildfire-"));
        return 0;
    }

    public static string Check(string folder, string swatch, string prefix = "")
    {
        string[] names = { "Arrow",   "Help",    "AppStarting", "Wait",   "Crosshair", "IBeam",
                           "NWPen",   "No",      "SizeNS",      "SizeWE", "SizeNWSE",  "SizeNESW",
                           "SizeAll", "UpArrow", "Hand",        "Pin",     "Person",
                           "Magic",   "Warlord", "Glitch",      "Blossom", "Kaleidoscope" };
        int count = 0, moved = 0;
        var text = new System.Text.StringBuilder();
        using (var sheet = new Bitmap(850, 860, PixelFormat.Format32bppPArgb))
        {
            using (var g = Graphics.FromImage(sheet))
            {
                g.Clear(Color.FromArgb(16, 13, 31));
                g.FillRectangle(Brushes.FloralWhite, 425, 0, 425, 860);
            }
            int roles = prefix.Length == 0 ? names.Length : 17;
            for (int role = 0; role < roles; role++)
            {
                string tag = names[role];
                int frames = tag == "Arrow"         ? 108
                             : tag == "Hand"        ? 84
                             : tag == "Wait"        ? 54
                             : tag == "AppStarting" ? 60
                                                    : 1;
                var path = Path.Combine(folder, prefix + tag + (frames > 1 ? ".ani" : ".cur"));
                string sizes = "";
                int row = role / 5, col = role % 5;
                foreach (int size in new int[] { 64, 56, 48, 40, 32 })
                {
                    var cursor = LoadImage(IntPtr.Zero, path, 2, size, size, 16);
                    try
                    {
                        var info = Info(cursor);
                        sizes += " " + info;
                        if (role >= 17)
                        {
                            int tip = tag == "Glitch" ? size / 2 : 0;
                            if (info != size + "x" + size + " @" + tip + "," + tip)
                                throw new Exception(tag + " misplaced pointer tip " + info);
                        }
                        if (!info.StartsWith(size + "x" + size))
                            throw new Exception(tag + " requested " + size + " got " + info);
                        int yy = row * 151 + (size == 64 ? 0 : 75), xx = col * 84 + 4 + (size == 32 ? 48 : 0);
                        if (size == 64 || size == 32 || size == 48)
                        {
                            Draw(cursor, 0, sheet, xx, yy, size);
                            Draw(cursor, 0, sheet, xx + 425, yy, size);
                        }
                        if (frames > 1)
                        {
                            uint first = Swatch(cursor, 0), second = Swatch(cursor, frames / 3);
                            Swatch(cursor, frames - 1);
                            if (first == second)
                                throw new Exception(tag + " animation did not advance at " + size);
                            moved++;
                            if (role == 0 && size == 48)
                                for (int j = 0; j < 8; j++)
                                {
                                    Draw(cursor, frames * j / 8, sheet, 8 + j * 52, 789, 48);
                                    Draw(cursor, frames * j / 8, sheet, 433 + j * 52, 789, 48);
                                }
                        }
                        count++;
                    }
                    finally
                    {
                        if (cursor != IntPtr.Zero)
                            DestroyCursor(cursor);
                    }
                }
                text.AppendLine(prefix + tag + sizes);
            }
            if (swatch.Length != 0)
                sheet.Save(swatch, ImageFormat.Png);
        }
        return text.ToString() + "Checked " + count + " sizes and " + moved + " animated combinations";
    }
}
