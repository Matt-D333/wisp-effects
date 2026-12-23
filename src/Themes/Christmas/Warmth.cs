// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;

namespace WispDesktop
{
    // Glass, ice and needles are baked once, in the background, when the theme is
    // chosen. A keypress that comes sooner waits only for the pieces it needs.
    internal static partial class Yule
    {
        // One piece of artwork, made once by whoever asks for it first. The others
        // wait for it. No error leaves here: a piece that cannot be made is null, is
        // left out of the picture and is tried again a little later.
        internal sealed class Piece<T> where T : class
        {
            const int Rest = 3000;
            readonly Func<T> make;
            readonly object gate = new object();
            volatile T made;
            bool failed;
            int when;

            internal Piece(Func<T> recipe) { make = recipe; }

            internal T Ask() { return made ?? Make(); }

            T Make()
            {
                lock (gate)
                {
                    if (made != null || failed && unchecked(Environment.TickCount - when) < Rest)
                        return made;
                    try
                    {
                        made = make();
                    }
                    catch (Exception)
                    {
                        failed = true;
                        when = Environment.TickCount;
                    }
                    return made;
                }
            }
        }

        // In the background each piece keeps to one thread. A piece that the screen
        // is waiting for may use them all.
        [ThreadStatic] static bool patient;

        static void Shared(int count, Action<int> work)
        {
            if (patient)
                for (int i = 0; i < count; i++)
                    work(i);
            else
                Parallel.For(0, count, work);
        }

        static int lit, next, busy, cores = Environment.ProcessorCount;
        static Action[] jobs;
        static readonly TaskCompletionSource<int> warmed = new TaskCompletionSource<int>();
        // Finished when nothing is left running. It never fails.
        internal static Task Warming { get { return warmed.Task; } }

        internal static void Warm()
        {
            if (Interlocked.Exchange(ref lit, 1) != 0)
                return;
            // Somebody may be typing already, so half the machine at most.
            int hands = Math.Max(1, Math.Min(3, cores / 2));
            busy = hands;
            for (int i = 0; i < hands; i++)
                try
                {
                    // Windows ends these threads when the app closes.
                    new Thread(Work) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "Wisp Christmas artwork" }.Start();
                }
                catch (Exception)
                {
                    Leave();
                }
        }

        static void Work()
        {
            try
            {
                patient = true;
                var list = LazyInitializer.EnsureInitialized(ref jobs, List);
                for (int i; (i = Interlocked.Increment(ref next) - 1) < list.Length; )
                    Try(list[i]);
            }
            catch (Exception)
            {
                // Whatever is missing is made when it is first drawn.
            }
            finally
            {
                Leave();
            }
        }

        static void Try(Action job)
        {
            try
            {
                job();
            }
            catch (Exception)
            {
                // One job must not take the others with it.
            }
        }

        // The last one out runs through the release.
        static void Leave()
        {
            if (Interlocked.Decrement(ref busy) != 0)
                return;
            if (patient)
                Try(Rehearse);
            warmed.TrySetResult(0);
        }

        // What typing needs comes first.
        static Action[] List()
        {
            var all = new List<Action> { () => Kit.For(Usual()), () => Pools.Ready(), () => Banks.Height(0) };
            Add(all, Ice.Crystal);
            Add(all, Glass.Bulb, Glass.Bell, Glass.Star, Glass.Holly, Bows.Red, Bows.Gold, Wax.Candle, Small.Ball);
            Add(all, Glass.Baubles);
            Add(all, Ice.Puff);
            Add(all, Loosened.Cap);
            Add(all, Loosened.Shade);
            Add(all, Loosened.Drift);
            Add(all, Loosened.Glow);
            Add(all, Loosened.Grain);
            Add(all, Ice.Shadow);
            Add(all, Ice.Powder);
            Add(all, Box.Piece);
            Add(all, Strand.Lamp);
            for (int i = 0; i < Strand.Kinds; i++)
            {
                int kind = i;
                all.Add(() => Strand.Rows(kind));
            }
            all.Add(Stories.Tree);
            all.Add(Stories.Wreath);
            return all.ToArray();
        }

        static void Add(List<Action> all, params Sprite[] set)
        {
            foreach (var one in set)
            {
                var sprite = one;
                all.Add(() => GC.KeepAlive(sprite.Level));
            }
        }

        // The first Enter would otherwise wait for its code to be compiled. A
        // small strip that nobody sees runs through the whole of it.
        static void Rehearse()
        {
            Wear(Dye.Natural);
            double scale = Usual();
            int wide = (int)(700 * scale), deep = (int)(188 * scale);
            var page = new int[wide * deep];
            for (int side = 0; side < 4; side++)
                for (int k = 0; k < 4; k++)
                {
                    Array.Clear(page, 0, page.Length);
                    var c = new EdgeCanvas();
                    c.Bind(page, 1, wide, 0, wide, deep, side, scale, 3, 1, .7, false, k == 0 ? -1 : k * .14);
                    Garlands(c);
                }
        }

        // A new bitmap takes the scale of the main screen. A wrong guess costs one
        // spare garland, and the right one is woven when it is first drawn.
        static double Usual()
        {
            using (var probe = new Bitmap(1, 1))
                return Math.Max(1, Math.Min(2.25, probe.HorizontalResolution / 96));
        }
    }
}
