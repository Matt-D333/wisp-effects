// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace WispDesktop
{
    // Replay only selected artwork in one private bitmap. No listener, web
    // view, file access, metric sampling or desktop overlay is needed.
    internal sealed class SpellPreview : Control
    {
        internal static readonly string[] Names = { "Starfall",         "Letter magic", "Arcane transfer",
                                                    "Time reversal",    "Golden seal",  "Dimension rift",
                                                    "Click wisps",      "Drag threads", "Selection shimmer",
                                                    "Scroll lightning", "Portals",      "Celestial taskbar",
                                                    "Stardust and HUD" };
        internal static readonly string[] Triggers = { "Type, then press Enter",
                                                       "Type or press Backspace",
                                                       "Ctrl+C and Ctrl+V",
                                                       "Ctrl+Z",
                                                       "Ctrl+S",
                                                       "Alt+Tab",
                                                       "Left click",
                                                       "Hold and move",
                                                       "Drag across text",
                                                       "Wheel or two fingers",
                                                       "Cross displays",
                                                       "Look along the taskbar",
                                                       "Move the mouse" };
        internal static readonly string[] Notes = {
            "Light gathers at the edges as you type. Enter spends the charge in one cast.",
            "A glint marks each letter. Backspace dissolves it where the app exposes the caret.",
            "Copy gathers the light and paste lets it go. Wisp never reads the clipboard.",
            "A violet dial unwinds. The last few sparks retrace their path.",
            "A mark of gold and violet. Check the app itself to confirm the save.",
            "A brief seam opens on arrival. Your typing charge fades at its usual pace.",
            "Six fine brushstrokes in violet, gold and ice. Turn off variation for just the quill.",
            "A silk ribbon follows each bend. Hold the pointer still and it fades.",
            "A fine border lingers on the selection when the app shares its shape.",
            "Thin forks follow the direction of a scroll. Trackpad support varies by device.",
            "A pair of portals lights up the join between two extended displays.",
            "Gold and violet thread through the gaps between Windows icons.",
            "The tray can show a performance panel. All readings in this preview are fictional."
        };
        static readonly int[] Scenes = { 2, 4, 8, 9, 10, 6, 0, 5, 7, 11, 12, 3, 1 };
        readonly Timer timer = new Timer { Interval = 16 };
        readonly Stopwatch clock = new Stopwatch();
        readonly MagicOptions options;
        readonly SoundTrack audio = new SoundTrack();
        Field field;
        VitalHud hud;
        Bitmap surface;
        int scene, last;
        internal bool Running
        {
            get {
                return timer.Enabled;
            }
        }
        internal event Action Changed;

        internal SpellPreview(MagicOptions settings)
        {
            options = settings;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer,
                     true);
            BackColor = Color.FromArgb(10, 9, 21);
            AccessibleRole = AccessibleRole.Graphic;
            TabStop = false;
            timer.Tick += delegate
            {
                int frame = (int)(clock.Elapsed.TotalSeconds * 60);
                if (frame >= SpellScenes.Length[scene])
                {
                    Finish();
                    Still();
                    return;
                }
                Draw(frame, true);
            };
        }

        internal void Choose(int index)
        {
            Halt();
            AccessibleName = Names[index] + " preview";
            scene = Scenes[index];
            Still();
        }

        internal void Replay()
        {
            Halt();
            ResetScene();
            Draw(0, true);
            clock.Restart();
            timer.Start();
            Notify();
        }

        internal void Still()
        {
            ResetScene();
            int n = SpellScenes.Still[scene];
            if (scene == 0)
                n = -1;
            if (scene == 8)
                n = 11;
            if (scene == 11)
                n = 9;
            if (scene == 1 || scene == 5)
                for (int j = 0; j < n; j++)
                    Draw(j, false);
            Draw(n, false);
        }

        void ResetScene()
        {
            if (surface == null)
                surface = new Bitmap(SpellScenes.Side, SpellScenes.Side, PixelFormat.Format32bppPArgb);
            if (field == null)
                field = new Field();
            else
                field.Reset();
            if (hud != null)
                hud.Dispose();
            hud = new VitalHud();
            last = -1;
        }

        internal static Accent Note(int scene, int from, int n)
        {
            if (scene == 8 && from < 54 && n >= 54)
                return Accent.Paste;
            int onset = scene == 5 ? 12 : scene == 7 ? 21 : 0;
            if (from >= onset || n < onset)
                return Accent.None;
            switch (scene)
            {
            case 0:
                return Accent.Click;
            case 5:
                return Accent.Silk;
            case 6:
                return Accent.Switch;
            case 7:
                return Accent.Selection;
            case 8:
                return Accent.Copy;
            case 9:
                return Accent.Undo;
            case 10:
                return Accent.Save;
            case 11:
                return Accent.Scroll;
            case 12:
                return Accent.Portal;
            default:
                return Accent.None;
            }
        }

        internal void Draw(int n, bool play)
        {
            if (n == last && last >= 0)
                return;
            if (surface == null || n == 0 && last >= 0)
                ResetScene();
            using (var g = Graphics.FromImage(surface)) SpellScenes.Draw(scene, n, g, hud, field);
            if (play && options.Enabled)
            {
                double t = n / 60.0;
                bool tick = false, erase = false;
                double charge = 0, release = 0;
                if (scene == 2)
                {
                    charge = n < 151 ? Math.Min(1, t / 1.82) : 0;
                    tick = n < 130 && n / 12 != last / 12;
                    release = last < 151 && n >= 151 ? 1 : 0;
                }
                else if (scene == 4)
                    for (int j = 0; j < 6; j++)
                    {
                        int on = 8 + j * 10, off = 92 + j * 8;
                        tick |= last < on && n >= on;
                        erase |= last < off && n >= off;
                    }
                audio.Publish(t, tick, erase, charge, release,
                              Practice.Gain(options.Whisper ? 0 : options.Mode, options.Volume), options.Mask,
                              Note(scene, last, n));
            }
            last = n;
            Invalidate();
        }

        void Notify()
        {
            var listener = Changed;
            if (listener != null)
                listener();
        }

        void Finish()
        {
            timer.Stop();
            clock.Reset();
            Notify();
        }

        internal void Halt()
        {
            if (timer.Enabled)
                Finish();
            audio.Stop();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (surface == null || Width < 1 || Height < 1)
                return;
            var g = e.Graphics;
            g.InterpolationMode = InterpolationMode.HighQualityBilinear;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            // The square export surface has intentionally generous margins.
            // Fit to the artwork, retaining both ends of the widest effects.
            int span = scene == 6 ? 670 : scene == 2 ? 548 : scene == 7 ? 550 : scene == 4 ? 430 : 612;
            int height = scene == 2 ? 404 : scene == 11 ? 580 : scene == 7 ? 300 : scene == 1 ? 540 : 460;
            float ratio = Math.Min((float)Width / span, (float)Height / height);
            float size = surface.Width * ratio;
            g.DrawImage(surface, (Width - size) / 2f + (scene == 7 ? 36 * ratio : 0), (Height - size) / 2f,
                        size, size);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                timer.Dispose();
                audio.Dispose();
                if (field != null)
                    field.Dispose();
                if (hud != null)
                    hud.Dispose();
                if (surface != null)
                    surface.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
