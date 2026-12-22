// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.Runtime.InteropServices;

namespace WispDesktop
{
    internal sealed partial class ChargeDisplay : IDisposable
    {
        readonly Layer[] edges = new Layer[4];
        readonly EdgeRenderer.Perimeter ribbons = new EdgeRenderer.Perimeter();
        readonly Charge charge = new Charge();
        IntPtr focus, display;
        double checkAt, nextFrame, demo = -1;
        Rectangle screen;
        float scale;
        bool showing;
        double shownPhase, shownLevel, shownBeat;
        double began = -1, force, carry, accentAtRelease;

        internal double Level { get; private set; }
        internal double Strike { get; private set; }
        internal bool Strong;

        internal void CancelRelease()
        {
            began = -1;
        }

        internal void PreviewRelease(double t)
        {
            Stop();
            began = t;
            force = 1;
            carry = 2.4;
            accentAtRelease = .8;
        }

        // Only the next paragraph may build new charge while an old one fades.
        // A tap of Enter can never replay energy that was already spent.
        void Advance(double t, int pulses, bool enter, int afterEnter = 0)
        {
            if (enter && demo < 0)
            {
                // Include the tail of this paragraph before spending its light.
                if (pulses > 0)
                    charge.Advance(t, pulses);
                double phase = charge.phase, beat = charge.beat;
                double spent = charge.Spend(t);
                if (spent > 0)
                {
                    bool visible = Themes.Current.Design.HoldLastFrame && showing && shownLevel >= .012;
                    carry = visible ? shownPhase : phase;
                    accentAtRelease = visible ? shownBeat : beat;
                    force = visible ? shownLevel : spent;
                    shownLevel = 0;
                    began = t;
                    nextFrame = 0;
                }
                pulses = afterEnter;
            }
            charge.Advance(t, pulses);
        }

        float Projection(bool subtle)
        {
            return !subtle && Strong ? scale * 1.25f : scale;
        }

        void ShowRelease(double t, bool subtle)
        {
            double u = (t - began) / EdgeRenderer.Span(force);
            if (u >= 1)
            {
                CancelRelease();
                Hide();
                return;
            }
            if (t < nextFrame)
                return;
            nextFrame = t + (subtle ? .027 : .014);
            showing = true;
            double r = charge.power >= .012 && u > .15 ? Math.Min(1, (u - .15) / .22) : 0;
            ribbons.Frame(edges, screen, Projection(subtle), carry, force, accentAtRelease, subtle, u,
                          charge.power * r * r * (3 - 2 * r), charge.phase, charge.beat);
        }

        internal bool Busy
        {
            get {
                return began >= 0 || showing || demo >= 0 || charge.power >= .012;
            }
        }

        internal static Rectangle Band(Rectangle r, int i, float s)
        {
            int d = Math.Min((int)Math.Ceiling(62 * s), Math.Min(r.Width, r.Height) / 4);
            if (i == 0)
                return new Rectangle(r.Left, r.Top, r.Width, d);
            if (i == 2)
                return new Rectangle(r.Left, r.Bottom - d, r.Width, d);
            return new Rectangle(i == 1 ? r.Right - d : r.Left, r.Top + d, d, r.Height - 2 * d);
        }

        internal static Rectangle ReleaseBand(Rectangle screen, int edge, float dpi, double power,
                                              bool subtle)
        {
            // The strip grows inwards only during a strong release. Never cover
            // the middle of the work area, including short and portrait displays.
            Rectangle area = Band(screen, edge, dpi);
            if (subtle || power <= .35)
                return area;
            double f = Math.Min(1, (power - .35) / .65);
            // Only upload the region this material can occupy. Magic keeps its
            // original 194-unit burst. The new effects stay closer to the edge.
            int extension = Themes.Current.ReleaseReach - 62;
            int extent = Math.Min((int)Math.Ceiling((62 + extension * f * f * (3 - 2 * f)) * dpi),
                                  Math.Min(screen.Width, screen.Height) / 4);
            if (edge == 0)
                return new Rectangle(area.Left, area.Top, area.Width, extent);
            if (edge == 2)
                return new Rectangle(area.Left, area.Bottom - extent, area.Width, extent);
            return new Rectangle(edge == 1 ? area.Right - extent : area.Left, area.Top, extent, area.Height);
        }

        void Hide()
        {
            if (showing)
                foreach (Layer edge in edges)
                    if (edge != null)
                        edge.Hide();
            showing = false;
            shownLevel = 0;
        }

        internal void Stop()
        {
            CancelRelease();
            Level = Strike = 0;
            Hide();
            charge.Reset();
            nextFrame = checkAt = 0;
            demo = -1;
            focus = display = IntPtr.Zero;
        }

        // Keep only naturally decaying energy, never a cast, a demo or a target.
        internal void Transit(double t)
        {
            Hide();
            CancelRelease();
            Level = Strike = 0;
            nextFrame = checkAt = 0;
            demo = -1;
            focus = display = IntPtr.Zero;
            charge.Advance(t, 0);
        }

        internal void Preview(double t)
        {
            Stop();
            demo = t;
        }

        internal void Step(double t, int pulses, bool subtle, bool enter = false,
                           IntPtr approved = default(IntPtr), int afterEnter = 0)
        {
            Level = Strike = 0;
            if (!Busy && pulses == 0 && afterEnter == 0)
                return;
            IntPtr now = Native.GetForegroundWindow();
            if (now == IntPtr.Zero || (approved != IntPtr.Zero && approved != now))
            {
                Transit(t);
                return;
            }
            if (now != focus || t >= checkAt)
            {
                IntPtr mon = Native.MonitorFromWindow(now, 0);
                if (mon == IntPtr.Zero)
                {
                    Transit(t);
                    return;
                }
                Native.Monitor info = new Native.Monitor();
                info.size = Marshal.SizeOf(info);
                if (!Native.GetMonitorInfo(mon, ref info))
                {
                    Stop();
                    return;
                }
                var b = info.bounds;
                if (b.right - b.left < 240 || b.bottom - b.top < 200)
                {
                    Stop();
                    return;
                }
                if (focus != IntPtr.Zero && now != focus)
                {
                    Transit(t);
                    // The tray normally resolves the handoff first. If focus
                    // races this draw, defer all output until it is checked.
                    return;
                }
                screen = Rectangle.FromLTRB(b.left, b.top, b.right, b.bottom);
                scale = Native.Scale(mon);
                if (mon != display)
                {
                    Hide();
                    nextFrame = 0;
                }
                display = mon;
                focus = now;
                checkAt = t + .22;
            }
            Advance(t, pulses, enter, afterEnter);
            Level = charge.power;
            Strike = began == t ? force : 0;
            // A preset affects the size of the projection, never the charge
            // available to the release or the timing of the sound.
            if (began >= 0)
            {
                if (t - began < EdgeRenderer.Span(force))
                {
                    ShowRelease(t, subtle);
                    return;
                }
                CancelRelease();
                nextFrame = 0;
            }
            // The tray preview accelerates only the climb. Rest and afterglow
            // follow the same curve as a real paragraph, with no input simulation.
            double intensity = charge.power, clock = charge.phase, accent = charge.beat;
            if (demo >= 0)
            {
                double u = t - demo;
                if (u >= 5.25 + Charge.FullHold + Charge.FullFade || pulses > 0)
                    demo = -1;
                else
                {
                    double v = Math.Max(0, Math.Min(1, u / 5.25)), rest = Math.Max(0, u - 5.25);
                    intensity = Charge.Remaining(.085 + .915 * v, rest);
                    double drop = Math.Max(0, Math.Min(1, (rest - Charge.FullHold) / Charge.FullFade));
                    // Integrate the smooth fall so the threads decelerate without jerking.
                    clock = .67 * u + .092 * Math.Min(u, 5.25) * Math.Min(u, 5.25) + .966 * rest -
                            1.06 * Charge.FullFade * drop * drop * drop * (1 - .5 * drop);
                    accent = (.71 + .18 * Math.Sin(10 * u)) * Math.Exp(-rest / .23);
                }
            }
            Level = intensity;
            if (intensity < .012)
            {
                Hide();
                return;
            }
            if (t < nextFrame)
                return;
            nextFrame = t + (subtle ? .038 : intensity > .73 ? .014 : .027);
            showing = true;
            ribbons.Frame(edges, screen, Projection(subtle), clock, intensity, accent, subtle, -1, 0, 0, 0);
            shownPhase = clock;
            shownLevel = intensity;
            shownBeat = accent;
        }

        public void Dispose()
        {
            Stop();
            ribbons.Dispose();
            foreach (Layer edge in edges)
                if (edge != null)
                    edge.Dispose();
        }
    }

}
