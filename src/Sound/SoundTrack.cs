// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Threading;
using System.Diagnostics;

namespace WispDesktop
{
    // Coalescing mailbox, no unbounded queue of sounds. An inactive app has
    // neither an open audio device nor a mix loop. Never wait on driver I/O
    // while handling user input or painting an effect.
    internal sealed class SoundTrack : IDisposable
    {
        struct Cue
        {
            internal int mask;
            internal ThemeId style;
            internal Accent accent;
            internal bool tick, back;
            internal double now, power, release, gain;
        }

        readonly object gate = new object();
        readonly Func<ISoundSink> create;
        volatile int generation;

        internal SoundTrack() : this(() => new WaveOutput()) {}

        internal SoundTrack(Func<ISoundSink> factory)
        {
            create = factory;
        }

        Thread worker;
        AutoResetEvent notice;
        Cue pending;
        bool closing, cancel;
        long published;
        volatile bool busy, failed;
        internal bool Failed
        {
            get {
                return failed;
            }
        }
        internal bool Busy
        {
            get {
                return busy;
            }
        }
        internal bool Started
        {
            get {
                return worker != null;
            }
        }

        internal void Publish(double now, bool tick, bool back, double power, double release, double gain,
                              int mask, Accent accent = Accent.None)
        {
            if ((mask & SoundMixer.Category(accent)) == 0)
                accent = Accent.None;
            tick &= (mask & SoundMixer.Keys) != 0;
            back &= (mask & SoundMixer.Erase) != 0;
            if ((mask & SoundMixer.Air) == 0 || power <= .11)
                power = 0;
            if ((mask & SoundMixer.Cast) == 0)
                release = 0;
            if (gain <= 0 || mask == 0)
            {
                Stop();
                return;
            }
            if (!tick && !back && power == 0 && release == 0 && accent == Accent.None && !busy)
                return;
            lock (gate)
            {
                if (closing || failed)
                    return;
                if (worker == null)
                {
                    notice = new AutoResetEvent(false);
                    worker = new Thread(Run) { IsBackground = true, Name = "Wisp sound" };
                    worker.Start();
                }
                bool notify = !busy || tick || back || release > 0 || accent != Accent.None;
                busy = true;
                published = Stopwatch.GetTimestamp();
                if (accent != Accent.None)
                    pending.accent = accent;
                pending.tick |= tick;
                pending.back |= back;
                pending.style = Themes.Current.Id;
                pending.now = now;
                pending.release = Math.Max(pending.release, release);
                pending.power = power;
                pending.gain = gain;
                pending.mask = mask;
                if (notify)
                    notice.Set();
            }
        }

        internal void Stop()
        {
            if (!busy)
                return;
            lock (gate)
            {
                if (worker == null || closing)
                    return;
                pending = new Cue();
                generation++;
                cancel = true;
                busy = false;
                notice.Set();
            }
        }

        void Run()
        {
            try
            {
                SoundMixer mix = null;
                var pcm = new short[SoundMixer.Block * 2];
                using (var done = new AutoResetEvent(false))
                {
                    WaitHandle[] signals = { notice, done };
                    while (true)
                    {
                        ThemeId style;
                        int batch;
                        // Stop and a fresh note may share a single wake-up.
                        // Always recheck the mailbox before waiting again.
                        while (true)
                        {
                            lock (gate)
                            {
                                if (closing)
                                    return;
                                if (busy)
                                {
                                    style = pending.style;
                                    batch = generation;
                                    cancel = false;
                                    break;
                                }
                            }
                            notice.WaitOne();
                        }
                        if (mix == null || mix.Style != style)
                            mix = new SoundMixer(style);
                        using (var output = create())
                        {
                            if (!output.Open(done))
                                throw new InvalidOperationException();
                            mix.Stop();
                            while (true)
                            {
                                Cue cue;
                                lock (gate)
                                {
                                    if (closing)
                                        return;
                                    if (cancel || (busy && pending.style != style))
                                        break;
                                    // No stuck pad if the UI thread is interrupted.
                                    if (Stopwatch.GetTimestamp() - published > Stopwatch.Frequency / 2)
                                        pending.power = 0;
                                    cue = pending;
                                    pending.tick = pending.back = false;
                                    pending.release = 0;
                                    pending.accent = Accent.None;
                                    if (cue.power == 0 && !cue.tick && !cue.back && cue.release == 0 &&
                                        cue.accent == Accent.None && !mix.Playing && output.Drained)
                                    {
                                        busy = false;
                                        break;
                                    }
                                }
                                mix.Strike(cue.now, cue.tick, cue.back, cue.power, cue.release, cue.mask,
                                           cue.accent);
                                for (int j = 0;
                                     j < 3 && output.Available && (cue.power > .095 || mix.Playing); j++)
                                {
                                    // A pause or a theme change can race a slow
                                    // driver. No additional blocks from the old
                                    // batch should be sent when that call returns.
                                    if (batch != generation)
                                        break;
                                    mix.Render(pcm, cue.power, cue.gain, cue.mask);
                                    if (batch != generation)
                                        break;
                                    if (!output.Write(pcm))
                                        throw new InvalidOperationException();
                                }
                                if (WaitHandle.WaitAny(signals, 500) == WaitHandle.WaitTimeout)
                                {
                                    if (output.Drained && !mix.Playing)
                                        continue;
                                    throw new TimeoutException();
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception)
            {
                // Missing or disconnected device. The UI can offer a manual retry.
                lock (gate)
                {
                    busy = false;
                    failed = true;
                }
            }
        }

        public void Dispose()
        {
            lock (gate)
            {
                if (closing)
                    return;
                generation++;
                closing = true;
                busy = false;
                if (worker == null)
                    return;
                notice.Set();
            }
            if (worker.Join(600))
                notice.Dispose();
        }
    }
}
