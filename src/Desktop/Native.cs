// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;

namespace WispDesktop
{
    internal static class Native
    {
        [StructLayout(LayoutKind.Sequential)]
        internal struct Cursor
        {
            public int size, flags;
            public IntPtr handle;
            public Point point;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct Rect
        {
            public int left, top, right, bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct Monitor
        {
            public int size;
            public Rect bounds, work;
            public int flags;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct Header
        {
            public uint size;
            public int width, height;
            public ushort planes, bits;
            public uint compression, length;
            public int x, y;
            public uint colors, important;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        internal struct Blend
        {
            public byte op, flags, alpha, format;
        }

        [DllImport("user32.dll")]
        internal static extern bool SetProcessDpiAwarenessContext(IntPtr context);
        [DllImport("user32.dll")]
        private static extern bool GetCursorInfo(ref Cursor c);
        static readonly int CursorBytes = Marshal.SizeOf(typeof(Cursor));

        internal static bool TryPointer(ref Cursor c)
        {
            // GetCursorInfo can zero cbSize even on success. Supply it on every call.
            c.size = CursorBytes;
            return GetCursorInfo(ref c);
        }

        [DllImport("user32.dll")]
        internal static extern short GetAsyncKeyState(int code);
        [DllImport("user32.dll")]
        internal static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")]
        static extern IntPtr GetShellWindow();
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string title);
        [DllImport("user32.dll")]
        internal static extern IntPtr MonitorFromPoint(Point p, int flags);
        [DllImport("user32.dll")]
        internal static extern IntPtr MonitorFromWindow(IntPtr w, int flags);
        [DllImport("user32.dll")]
        internal static extern bool GetMonitorInfo(IntPtr monitor, ref Monitor info);
        [DllImport("shcore.dll")]
        internal static extern int GetDpiForMonitor(IntPtr monitor, int mode, out uint x, out uint y);
        [DllImport("user32.dll")]
        internal static extern bool GetWindowRect(IntPtr w, out Rect bounds);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        internal static extern int GetClassName(IntPtr w, StringBuilder text, int max);
        [DllImport("user32.dll")]
        internal static extern bool IsZoomed(IntPtr w);
        [DllImport("user32.dll")]
        internal static extern bool ShowWindow(IntPtr w, int how);
        [DllImport("user32.dll")]
        internal static extern bool SetWindowPos(IntPtr w, IntPtr after, int x, int y, int width, int height,
                                                 uint flags);
        [DllImport("user32.dll")]
        internal static extern bool UpdateLayeredWindow(IntPtr w, IntPtr dest, ref Point pt, ref Size size,
                                                        IntPtr source, ref Point zero, uint key,
                                                        ref Blend blend, uint flags);
        [DllImport("user32.dll")]
        internal static extern int GetWindowLong(IntPtr w, int id);
        [DllImport("user32.dll")]
        internal static extern IntPtr WindowFromPoint(Point pt);
        [DllImport("gdi32.dll")]
        internal static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")]
        internal static extern IntPtr CreateDIBSection(IntPtr dc, ref Header info, uint usage,
                                                       out IntPtr bits, IntPtr section, uint offset);
        [DllImport("gdi32.dll")]
        internal static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
        [DllImport("gdi32.dll")]
        internal static extern bool DeleteObject(IntPtr obj);
        [DllImport("gdi32.dll")]
        internal static extern bool DeleteDC(IntPtr dc);

        internal static float Scale(IntPtr monitor)
        {
            uint x, y;
            return GetDpiForMonitor(monitor, 0, out x, out y) == 0 ? Math.Max(1f, Math.Min(2.25f, x / 96f))
                                                                   : 1f;
        }

        internal static bool DesktopIcons(IntPtr owner, IntPtr control)
        {
            if (owner == IntPtr.Zero || control == IntPtr.Zero || owner != GetShellWindow())
                return false;
            var view = FindWindowEx(owner, IntPtr.Zero, "SHELLDLL_DefView", null);
            return view != IntPtr.Zero && FindWindowEx(view, IntPtr.Zero, "SysListView32", null) == control;
        }

        internal static bool Fullscreen(IntPtr focus, IntPtr monitor)
        {
            if (focus == IntPtr.Zero || MonitorFromWindow(focus, 0) != monitor)
                return false;
            Rect r;
            Monitor m = new Monitor();
            m.size = Marshal.SizeOf(m);
            if (!GetWindowRect(focus, out r) || !GetMonitorInfo(monitor, ref m))
                return false;
            Rect b = m.bounds;
            if (r.left > b.left + 1 || r.top > b.top + 1 || r.right < b.right - 1 || r.bottom < b.bottom - 1)
                return false;
            // A maximised window with a standard caption is not an exclusive/fullscreen surface.
            if (IsZoomed(focus) && (GetWindowLong(focus, -16) & 0xc00000) == 0xc00000)
                return false;
            var cl = new StringBuilder(100);
            GetClassName(focus, cl, cl.Capacity);
            string n = cl.ToString();
            return n != "Progman" && n != "WorkerW" && n != "Shell_TrayWnd" && n != "Shell_SecondaryTrayWnd";
        }
    }

    internal struct PanelMetric
    {
        internal IntPtr display;
        internal Rectangle bounds, work;
        internal float scale;

        internal static PanelMetric Measure(IntPtr mon)
        {
            var m = new Native.Monitor();
            m.size = Marshal.SizeOf(m);
            if (!Native.GetMonitorInfo(mon, ref m))
                return new PanelMetric();
            return new PanelMetric {
                display = mon,
                bounds = Rectangle.FromLTRB(m.bounds.left, m.bounds.top, m.bounds.right, m.bounds.bottom),
                work = Rectangle.FromLTRB(m.work.left, m.work.top, m.work.right, m.work.bottom),
                scale = Native.Scale(mon)
            };
        }
    }
}
