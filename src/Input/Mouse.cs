// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace WispDesktop
{
    // A precision touchpad may pan a browser without generating a raw mouse
    // wheel packet. Only two contacts travelling together count. Coordinates
    // are normalised and discarded on lift. The result is one direction bit.
    internal sealed class TwoFingerPan
    {
        double x, y, gap, time;
        bool tracking;

        internal void Reset()
        {
            tracking = false;
            x = y = gap = time = 0;
        }

        internal int Sample(double t, double ax, double ay, double bx, double by, bool reverse)
        {
            double cx = .5 * (ax + bx), cy = .5 * (ay + by);
            double width = Math.Sqrt((ax - bx) * (ax - bx) + (ay - by) * (ay - by));
            double dx = cx - x, dy = cy - y, zoom = Math.Abs(width - gap);
            bool start = !tracking || t < time || t - time > .11;
            time = t;
            // Accumulate slow motion. Never count a resting pair or a two-finger tap.
            if (!start && Math.Max(Math.Abs(dx), Math.Abs(dy)) < .008 && zoom < .009)
                return 0;
            tracking = true;
            x = cx;
            y = cy;
            gap = width;
            if (start || Math.Abs(dy) < .008 || Math.Abs(dy) > .25 || Math.Abs(dy) < 1.25 * Math.Abs(dx) ||
                zoom > .87 * Math.Abs(dy))
                return 0;
            return (dy > 0) != reverse ? 1 : -1;
        }
    }

    // Read only the Windows Precision Touchpad collection (digitizers 0x0D,
    // usage 0x05). Ask HID for its layout once on a device change. No device
    // handles are opened. Nothing is sent to the touchpad or another app.
    internal sealed class PadReports
    {
        const int Success = 0x00110000; // HIDP_STATUS_SUCCESS
        const int ValueSize = 72;       // HIDP_VALUE_CAPS, Windows SDK hidpi.h
        const ushort Digitizer = 13, Tip = 0x42, Confidence = 0x47, Count = 0x54;
        [DllImport("user32.dll")]
        static extern uint GetRawInputDeviceInfoW(IntPtr device, uint code, [Out] byte[] data, ref uint n);
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport("hid.dll")]
        static extern int HidP_GetCaps(byte[] desc, [Out] ushort[] caps);
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport("hid.dll")]
        static extern int HidP_GetValueCaps(int type, [Out] byte[] fields, ref ushort count, byte[] desc);
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport("hid.dll")]
        static extern int HidP_GetUsages(int type, ushort page, ushort link, [Out] ushort[] usages,
                                         ref uint n, byte[] desc, IntPtr report, uint size);
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport("hid.dll")]
        static extern int HidP_GetUsageValue(int type, ushort page, ushort link, ushort usage,
                                             out uint result, byte[] desc, IntPtr report, uint size);

        readonly TwoFingerPan pan = new TwoFingerPan();
        readonly ushort[] tips = new ushort[8];
        readonly ushort[] links = new ushort[8];
        int slots;
        IntPtr current;
        byte[] descriptor;
        uint length, xLimit, yLimit;
        byte reportId;

        internal void Reset()
        {
            pan.Reset();
            current = IntPtr.Zero;
            descriptor = null;
            length = xLimit = yLimit = 0;
            slots = 0;
        }

        internal void Cancel()
        {
            pan.Reset();
        }

        internal bool Configure(IntPtr device)
        {
            Reset();
            current = device;
            uint n = 0;
            const uint preparsed = 0x20000005;
            if (device == IntPtr.Zero || GetRawInputDeviceInfoW(device, preparsed, null, ref n) != 0 ||
                n == 0 || n > 65536)
                return false;
            byte[] info = new byte[n];
            if (GetRawInputDeviceInfoW(device, preparsed, info, ref n) != info.Length)
                return false;
            // HIDP_CAPS starts with usage, usage page and input report length.
            // Element 24 is the count of input value capabilities.
            ushort[] caps = new ushort[32];
            if (HidP_GetCaps(info, caps) != Success || caps[0] != 5 || caps[1] != Digitizer || caps[2] == 0 ||
                caps[2] > 1024 || caps[24] == 0 || caps[24] > 512)
                return false;
            ushort fields = caps[24];
            var items = new byte[ValueSize * fields];
            if (HidP_GetValueCaps(0, items, ref fields, info) != Success)
                return false;
            // LinkCollection identifies a finger. A composite device can have
            // unrelated axes or vendor reports, so keep only the finger axes.
            bool count = false;
            for (int i = 0; i < fields; i++)
            {
                int j = i * ValueSize;
                ushort page = BitConverter.ToUInt16(items, j);
                ushort usage = BitConverter.ToUInt16(items, j + 56);
                if (page == Digitizer && usage == Count)
                {
                    count = true;
                    reportId = items[j + 2];
                }
            }
            if (!count)
                return false;
            for (int i = 0; i < fields; i++)
            {
                int j = i * ValueSize;
                if (items[j + 2] != reportId || BitConverter.ToUInt16(items, j) != 1 ||
                    BitConverter.ToUInt16(items, j + 8) != 0x22 ||
                    BitConverter.ToUInt16(items, j + 10) != Digitizer)
                    continue;
                ushort usage = BitConverter.ToUInt16(items, j + 56);
                int maximum = BitConverter.ToInt32(items, j + 44);
                if (maximum <= 0)
                    continue;
                if (usage == 0x30)
                    xLimit = (uint)maximum;
                if (usage == 0x31 && slots < links.Length)
                {
                    yLimit = (uint)maximum;
                    links[slots++] = BitConverter.ToUInt16(items, j + 6);
                }
            }
            if (slots < 2 || xLimit == 0 || yLimit == 0)
                return false;
            descriptor = info;
            length = caps[2];
            return true;
        }

        int Sample(IntPtr raw, double now, bool reverse)
        {
            uint count;
            if (Marshal.ReadByte(raw) != reportId)
                return 0;
            if (HidP_GetUsageValue(0, Digitizer, 0, Count, out count, descriptor, raw, length) != Success ||
                count != 2)
            {
                pan.Reset();
                return 0;
            }
            int valid = 0;
            uint ax = 0, ay = 0, bx = 0, by = 0;
            for (int i = 0; i < slots; i++)
            {
                uint m = (uint)tips.Length;
                ushort link = links[i];
                if (HidP_GetUsages(0, Digitizer, link, tips, ref m, descriptor, raw, length) != Success)
                    continue;
                bool touching = false, finger = false;
                for (int k = 0; k < m; k++)
                {
                    touching |= tips[k] == Tip;
                    finger |= tips[k] == Confidence;
                }
                if (!touching || !finger)
                    continue;
                uint x, y;
                if (HidP_GetUsageValue(0, 1, link, 0x30, out x, descriptor, raw, length) != Success ||
                    HidP_GetUsageValue(0, 1, link, 0x31, out y, descriptor, raw, length) != Success ||
                    x > xLimit || y > yLimit)
                    continue;
                if (valid++ == 0)
                {
                    ax = x;
                    ay = y;
                }
                else
                {
                    bx = x;
                    by = y;
                }
            }
            if (valid == 2)
                return pan.Sample(now, ax / (double)xLimit, ay / (double)yLimit, bx / (double)xLimit,
                                  by / (double)yLimit, reverse);
            pan.Reset();
            return 0;
        }

        // RAWINPUTHEADER is 24 bytes in the x64 build. RAWHID follows with
        // byte count, report count, then the reports. Reject partial packets.
        internal int Decode(IntPtr data, uint size, double now, bool reverse)
        {
            if (size < 33 || Marshal.ReadInt32(data) != 2 || Marshal.ReadInt32(data, 4) != size)
                return 0;
            IntPtr device = Marshal.ReadIntPtr(data, 8);
            if (device != current && !Configure(device))
                return 0;
            int n = Marshal.ReadInt32(data, 28);
            if (descriptor == null || length != Marshal.ReadInt32(data, 24) || n <= 0 ||
                n > (size - 32) / length)
                return 0;
            int direction = 0;
            for (int i = 0; i < n; i++)
            {
                int next = Sample(IntPtr.Add(data, 32 + i * (int)length), now, reverse);
                if (next != 0)
                    direction = next;
            }
            return direction;
        }
    }

    // Detect button presses and signed wheel movement between UI frames. No hooks, keyboard or event log.
    internal sealed class Buttons : NativeWindow, IDisposable
    {
        [StructLayout(LayoutKind.Sequential)]
        struct Device
        {
            public ushort page, usage;
            public uint flags;
            public IntPtr target;
        }

        [DllImport("user32.dll")]
        static extern bool RegisterRawInputDevices(ref Device device, uint n, uint cb);
        [DllImport("user32.dll")]
        static extern uint GetRawInputData(IntPtr src, uint op, IntPtr buffer, ref uint bytes, uint header);
        [DllImport("user32.dll")]
        static extern bool SystemParametersInfoW(uint action, uint bytes, [In, Out] uint[] data, uint flags);
        const uint Capacity = 4096;
        static readonly uint headerBytes = (uint)(8 + IntPtr.Size * 2);
        static readonly uint deviceBytes = (uint)Marshal.SizeOf(typeof(Device));
        readonly PadReports pan = new PadReports();
        readonly uint[] settings = new uint[11];
        readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
        IntPtr data;
        bool panEnabled, reverse, allowPad;
        double updateAt, lastWheel = -1;
        int gesture;
        readonly InputRegistration pointer, pad;
        readonly bool synthetic;
        internal bool PadRegistered
        {
            get {
                return pad.Active;
            }
        }
        internal bool RemovalPending
        {
            get {
                return pointer.RemovalPending || pad.RemovalPending;
            }
        }

        internal void RetryRemoval()
        {
            pad.Retry();
            pointer.Retry();
        }

        internal bool PadActive
        {
            get {
                return PadRegistered && panEnabled;
            }
        }
        internal bool Reverse
        {
            get {
                return reverse;
            }
        }
        int pending;
        bool held, ahead, recent;
        internal bool Registered
        {
            get {
                return pointer.Active;
            }
        }

        internal Buttons(bool startListening = true, Func<bool, bool> register = null,
                         Func<bool, bool> digitizer = null)
        {
            synthetic = register != null;
            pointer = new InputRegistration(register ?? RegisterMouse);
            pad = new InputRegistration(digitizer ?? RegisterPad);
            CreateHandle(new CreateParams { Caption = "Wisp mouse buttons", Parent = new IntPtr(-3) });
            data = Marshal.AllocHGlobal((int)Capacity);
            if (startListening)
                Listen(true);
        }

        bool RegisterMouse(bool on)
        {
            Device d = new Device { page = 1, usage = 2, flags = on ? 0x100u : 1u,
                                    target = on ? Handle : IntPtr.Zero };
            return RegisterRawInputDevices(ref d, 1, deviceBytes);
        }

        internal void Listen(bool on)
        {
            bool before = Registered;
            pointer.Set(on);
            ListenPad(Registered && allowPad);
            if (!Registered || before != Registered)
                Discard();
        }

        internal void SetPad(bool enabled)
        {
            allowPad = enabled;
            ListenPad(enabled && Registered);
        }

        bool RegisterPad(bool on)
        {
            var d = new Device { page = 0x0d, usage = 5, flags = on ? 0x2100u : 1u,
                                 target = on ? Handle : IntPtr.Zero };
            return RegisterRawInputDevices(ref d, 1, deviceBytes);
        }

        void ListenPad(bool on)
        {
            bool before = PadRegistered;
            pad.Set(on);
            if (before == PadRegistered)
                return;
            pan.Reset();
            gesture = 0;
            if (PadRegistered && !synthetic)
                Settings();
        }

        void Settings()
        {
            // SPI_GETTOUCHPADPARAMETERS V1. Read only. Legacy systems that lack
            // this call use the Windows default direction.
            settings[0] = 1;
            bool ok = SystemParametersInfoW(0xae, 44, settings, 0);
            panEnabled = !ok || ((settings[3] & 16) != 0 && (settings[4] & 128) != 0);
            reverse = ok && (settings[4] & 512) != 0;
            updateAt = clock.Elapsed.TotalSeconds + 2;
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0xfe && Registered && PadRegistered)
            {
                pan.Reset();
                updateAt = 0;
            }
            if (Registered && m.Msg == 0xff && data != IntPtr.Zero)
            {
                uint cb = Capacity;
                uint bytes = GetRawInputData(m.LParam, 0x10000003, data, ref cb, headerBytes);
                if (bytes >= headerBytes && bytes <= Capacity)
                    Accept(data, bytes, clock.Elapsed.TotalSeconds);
            }
            base.WndProc(ref m);
        }

        internal void Accept(IntPtr packet, uint bytes, double now)
        {
            // This message-only window registers a mouse and an optional
            // precision touchpad. The keyboard has a different target window.
            if (!Registered || bytes < headerBytes || bytes > Capacity)
                return;
            int type = Marshal.ReadInt32(packet);
            if (type == 0 && bytes >= headerBytes + 24)
            {
                int flags = Marshal.ReadInt16(packet, (int)headerBytes + 4);
                Accumulate(flags);
                if ((flags & 0x400) != 0)
                {
                    int delta = Marshal.ReadInt16(packet, (int)headerBytes + 6);
                    if (delta != 0)
                    {
                        if (Math.Sign(scroll) != Math.Sign(delta))
                            scroll = 0;
                        scroll = Math.Max(-1440, Math.Min(1440, scroll + delta));
                        lastWheel = now;
                        gesture = 0;
                    }
                }
            }
            else if (type == 2 && PadRegistered && allowPad && now - lastWheel > .085)
            {
                if (now >= updateAt)
                    Settings();
                if (!panEnabled)
                    return;
                int next = pan.Decode(packet, bytes, now, reverse);
                if (next != 0)
                    gesture = next;
            }
        }

        int scroll;

        internal int TakeScroll()
        {
            int n = scroll != 0 ? scroll : gesture;
            scroll = gesture = 0;
            return n;
        }

        internal void Accumulate(int flags)
        {
            if (Registered && (flags & 1) != 0 && pending < 256)
                pending++;
        }

        // Fast taps arrive by WM_INPUT. Also support a touchpad that only changes button state.
        internal int Sample(bool pressed)
        {
            if (!Registered)
                return 0;
            int n = pending;
            pending = 0;
            bool edge = pressed && !held;
            held = pressed;
            bool already = ahead && n > 0;
            if (already)
                n--;
            ahead = edge && !recent && n == 0;
            recent = n > 0 && !edge && !pressed;
            return n + (ahead ? 1 : 0);
        }

        internal bool LeftHeld
        {
            get {
                return held;
            }
        }

        internal bool ReadPrimary()
        {
            return Registered && Sample(!synthetic && Native.GetAsyncKeyState(1) < 0) > 0;
        }

        internal void Discard()
        {
            scroll = gesture = 0;
            pan.Cancel();
            lastWheel = -1;
            pending = 0;
            held = Registered && !synthetic && Native.GetAsyncKeyState(1) < 0;
            recent = ahead = false;
        }

        public void Dispose()
        {
            Listen(false);
            DestroyHandle();
            if (data != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(data);
                data = IntPtr.Zero;
            }
        }
    }

}
