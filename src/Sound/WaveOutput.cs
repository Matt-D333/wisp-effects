// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace WispDesktop
{
    // The test sink accepts mixed buffers in memory without opening a device.
    internal interface ISoundSink : IDisposable
    {
        bool Open(AutoResetEvent ready);
        bool Available { get; }
        bool Drained { get; }
        bool Write(short[] pcm);
    }

    // Three ten-millisecond buffers. All preparation, mixing and device I/O
    // run on one worker. The UI thread only publishes levels and accents.
    internal sealed class WaveOutput : ISoundSink
    {
        [StructLayout(LayoutKind.Sequential, Pack = 2)]
        struct Format
        {
            public ushort type, channels;
            public uint rate, average;
            public ushort alignment, bits, extra;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Header
        {
            public IntPtr data;
            public uint length, recorded;
            public IntPtr user;
            public uint flags, loops;
            public IntPtr next, reserved;
        }

        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport("winmm.dll")]
        static extern uint waveOutOpen(out IntPtr device, uint id, ref Format format, IntPtr signal,
                                       IntPtr instance, uint flags);
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport("winmm.dll")]
        static extern uint waveOutPrepareHeader(IntPtr device, IntPtr header, uint size);
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport("winmm.dll")]
        static extern uint waveOutUnprepareHeader(IntPtr device, IntPtr header, uint size);
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport("winmm.dll")]
        static extern uint waveOutWrite(IntPtr device, IntPtr header, uint size);
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport("winmm.dll")]
        static extern uint waveOutReset(IntPtr device);
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport("winmm.dll")]
        static extern uint waveOutClose(IntPtr device);

        const int Slots = 3;
        static readonly uint headerSize = (uint)Marshal.SizeOf(typeof(Header));
        static readonly int flagOffset = (int)Marshal.OffsetOf(typeof(Header), "flags");
        readonly IntPtr[] headers = new IntPtr[Slots];
        readonly bool[] sent = new bool[Slots], prepared = new bool[Slots];
        IntPtr device;
        int at;

        public bool Open(AutoResetEvent ready)
        {
            var format =
                new Format { type = 1,      channels = 2, rate = SoundMixer.Rate, average = 4 * SoundMixer.Rate,
                             alignment = 4, bits = 16 };
            const uint callbackEvent = 0x50000;
            if (waveOutOpen(out device, uint.MaxValue, ref format, ready.SafeWaitHandle.DangerousGetHandle(),
                            IntPtr.Zero, callbackEvent) != 0)
            {
                device = IntPtr.Zero;
                return false;
            }
            for (int i = 0; i < Slots; i++)
            {
                int bytes = SoundMixer.Block * 4;
                IntPtr memory = headers[i] = Marshal.AllocHGlobal((int)headerSize + bytes);
                var head = new Header { data = IntPtr.Add(memory, (int)headerSize), length = (uint)bytes };
                Marshal.StructureToPtr(head, memory, false);
                if (waveOutPrepareHeader(device, memory, headerSize) != 0)
                    return false;
                prepared[i] = true;
            }
            return true;
        }

        bool Done(int i)
        {
            return !sent[i] || (Marshal.ReadInt32(headers[i], flagOffset) & 1) != 0;
        }

        public bool Available
        {
            get {
                return Done(at);
            }
        }

        public bool Drained
        {
            get {
                for (int i = 0; i < Slots; i++)
                    if (!Done(i))
                        return false;
                return true;
            }
        }

        public bool Write(short[] pcm)
        {
            if (pcm.Length != SoundMixer.Block * 2 || !Available)
                return false;
            IntPtr p = headers[at];
            Marshal.Copy(pcm, 0, IntPtr.Add(p, (int)headerSize), pcm.Length);
            if (waveOutWrite(device, p, headerSize) != 0)
                return false;
            sent[at] = true;
            at = (at + 1) % Slots;
            return true;
        }

        public void Dispose()
        {
            if (device == IntPtr.Zero)
                return;
            waveOutReset(device);
            for (int i = 0; i < Slots; i++)
            {
                if (headers[i] == IntPtr.Zero)
                    continue;
                // Never free a block that a driver still owns.
                if (!prepared[i] || waveOutUnprepareHeader(device, headers[i], headerSize) == 0)
                    Marshal.FreeHGlobal(headers[i]);
                headers[i] = IntPtr.Zero;
            }
            waveOutClose(device);
            device = IntPtr.Zero;
        }
    }
}
