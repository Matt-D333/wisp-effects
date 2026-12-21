// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.Runtime.InteropServices;

namespace WispDesktop
{
    // The adapter driving the primary desktop. Windows WDDM 2.4+ reports tenths
    // of a degree Celsius. Unsupported adapters return no reading. No drivers,
    // services, admin rights or vendor utilities are required.
    internal static class DeviceWarmth
    {
        [StructLayout(LayoutKind.Sequential)]
        struct Open
        {
            internal IntPtr dc;
            internal uint handle, lo, hi, source;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Query
        {
            internal uint handle, kind;
            internal IntPtr data;
            internal uint size;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 8)]
        struct Perf
        {
            internal uint physicalIndex;
            internal ulong memoryHz, maxHz, overclockHz, bandwidth, pcie;
            internal uint fan, power, temperature;
            internal byte state;
        }

        [DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr CreateDC(string driver, string device, string port, IntPtr init);
        [DllImport("gdi32.dll")]
        static extern int D3DKMTOpenAdapterFromHdc(ref Open adapter);
        [DllImport("gdi32.dll")]
        static extern int D3DKMTCloseAdapter(ref uint handle);
        [DllImport("gdi32.dll")]
        static extern int D3DKMTQueryAdapterInfo(ref Query info);

        internal static int Read()
        {
            try
            {
                uint size = (uint)Marshal.SizeOf(typeof(Perf));
                if (size != 64 || IntPtr.Size != 8)
                    return -1;
                IntPtr dc = CreateDC("DISPLAY", null, null, IntPtr.Zero);
                if (dc == IntPtr.Zero)
                    return -1;
                Open o = new Open { dc = dc };
                try
                {
                    if (D3DKMTOpenAdapterFromHdc(ref o) != 0 || o.handle == 0)
                        return -1;
                }
                finally
                {
                    Native.DeleteDC(dc);
                }
                try
                {
                    var data = Marshal.AllocHGlobal((int)size);
                    try
                    {
                        Marshal.StructureToPtr(new Perf(), data, false);
                        var q = new Query { handle = o.handle, kind = 62, data = data, size = size };
                        if (D3DKMTQueryAdapterInfo(ref q) != 0)
                            return -1;
                        var p = (Perf)Marshal.PtrToStructure(data, typeof(Perf));
                        return p.temperature >= 50 && p.temperature <= 1300 ? (int)p.temperature : -1;
                    }
                    finally
                    {
                        Marshal.FreeHGlobal(data);
                    }
                }
                finally
                {
                    D3DKMTCloseAdapter(ref o.handle);
                }
            }
            catch (EntryPointNotFoundException)
            {
                return -1;
            }
            catch (DllNotFoundException)
            {
                return -1;
            }
        }
    }

    // One snapshot per second while visible. No WMI polling or child processes.
    // Kernel time includes idle. Both CPU readings use the same whole-machine total.
    internal sealed class VitalMeter
    {
        [StructLayout(LayoutKind.Sequential)]
        struct Memory
        {
            internal uint size, load;
            internal ulong total, available, totalPage, availPage, totalVirtual, availVirtual, extended;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct ProcessMemory
        {
            internal uint size, pageFaults;
            internal UIntPtr peak, working, peakPaged, paged, peakNonPaged, nonPaged, pageFile, peakPageFile;
        }

        [DllImport("kernel32.dll")]
        static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
        [DllImport("kernel32.dll")]
        static extern bool GetProcessTimes(IntPtr process, out long start, out long end, out long kernel,
                                           out long user);
        [DllImport("kernel32.dll")]
        static extern IntPtr GetCurrentProcess();
        [DllImport("kernel32.dll")]
        static extern bool GlobalMemoryStatusEx(ref Memory stats);
        [DllImport("psapi.dll")]
        static extern bool GetProcessMemoryInfo(IntPtr process, out ProcessMemory stats, uint size);
        long previousAll, previousIdle, previousApp;
        internal double cpu = -1, app = -1, ram = -1, totalRam = -1, mb = -1;
        internal int temp = -1;

        internal void Reset()
        {
            previousAll = previousIdle = previousApp = 0;
            cpu = app = ram = totalRam = mb = temp = -1;
        }

        internal void Update(long all, long idle, long own)
        {
            long span = all - previousAll;
            bool good = previousAll > 0 && span > 0 && idle >= previousIdle && own >= previousApp;
            cpu = good ? Math.Max(0, Math.Min(100, 100.0 * (1 - (double)(idle - previousIdle) / span))) : -1;
            app = good ? Math.Max(0, Math.Min(100, 100.0 * (own - previousApp) / span)) : -1;
            previousAll = all;
            previousIdle = idle;
            previousApp = own;
        }

        internal void Sample(bool thermal)
        {
            long idle, kernel, user, start, end, k, u;
            IntPtr me = GetCurrentProcess();
            if (GetSystemTimes(out idle, out kernel, out user) &&
                GetProcessTimes(me, out start, out end, out k, out u))
                Update(kernel + user, idle, k + u);
            else
                Update(0, 0, 0);
            var sys = new Memory { size = (uint)Marshal.SizeOf(typeof(Memory)) };
            if (GlobalMemoryStatusEx(ref sys) && sys.total >= sys.available && sys.total > 0)
            {
                totalRam = sys.total / 1073741824.0;
                ram = (sys.total - sys.available) / 1073741824.0;
            }
            else
                totalRam = ram = -1;
            ProcessMemory usage;
            mb = GetProcessMemoryInfo(me, out usage, (uint)Marshal.SizeOf(typeof(ProcessMemory)))
                     ? usage.working.ToUInt64() / 1048576.0
                     : -1;
            if (thermal)
                temp = DeviceWarmth.Read();
        }
    }
}
