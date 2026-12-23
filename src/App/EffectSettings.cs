// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.Windows.Forms;

namespace WispDesktop
{
    // The tray and the native Spellbook share these same switches. There is
    // no browser-to-desktop bridge, config server or additional process.
    internal sealed class EffectSettings : IDisposable
    {
        internal static readonly string[] Names = { "Whisper", "Arcane", "Unleashed" };
        internal readonly ToolStripMenuItem sound, keys, hum, cast, deletions, battery, motion;
        internal readonly ToolStripMenuItem pointer, shortcuts;
        internal readonly ToolStripMenuItem[] mixes = new ToolStripMenuItem[3];
        internal static readonly string[] MixNames = { "Mist", "Veil", "Halo" };
        internal int Mix { get; private set; }
        readonly ToolStripMenuItem timbre;
        internal readonly ToolStripMenuItem[] choices = new ToolStripMenuItem[3];
        internal readonly ToolStripMenuItem intensity, volumeMenu, sounds, audition;
        readonly ToolStripMenuItem[] levels = new ToolStripMenuItem[5];
        readonly Preferences prefs;
        readonly ToolStripMenuItem legacy;
        readonly Action changed;
        SoundTrack engine = new SoundTrack();
        internal int Mode { get; private set; }
        internal int Volume { get; private set; }
        internal bool AutoQuiet { get; private set; }
        internal bool Whisper
        {
            get {
                return AutoQuiet || Mode == 0;
            }
        }
        internal bool Strong
        {
            get {
                return !AutoQuiet && Mode == 2;
            }
        }
        internal bool Failed
        {
            get {
                return engine.Failed;
            }
        }
        bool reduced;
        internal string ActiveIntensity
        {
            get {
                if (!AutoQuiet)
                    return Names[Mode];
                return reduced ? "Whisper (reduced motion)" : "Whisper (battery)";
            }
        }
        internal bool SoundPreview;
        internal bool Started
        {
            get {
                return engine.Started;
            }
        }
        double previewAt = -1;

        internal void Mute()
        {
            engine.Stop();
            previewAt = -1;
            inactive = true;
        }

        internal static void Preview(SoundTrack track, double now, double time, int frame, double volume,
                                     int mask)
        {
            double charge = Math.Min(1, time / 2.34);
            track.Publish(now, frame >= 1 && frame <= 10 && frame != 3, frame == 3, time < 2.72 ? charge : 0,
                          frame == 11 ? 1 : 0, volume, mask);
        }

        int previewBeat;
        internal bool Enabled
        {
            get {
                return sound.Checked && Volume > 0 && Mask != 0;
            }
        }
        internal int Mask
        {
            get {
                int parts = (keys.Checked ? SoundMixer.Keys : 0) | (hum.Checked ? SoundMixer.Air : 0) |
                            (cast.Checked ? SoundMixer.Cast : 0) | (deletions.Checked ? SoundMixer.Erase : 0) |
                            (pointer.Checked ? SoundMixer.Pointer : 0) |
                            (shortcuts.Checked ? SoundMixer.Shortcuts : 0);
                return parts == 0 ? 0 : parts | (Mix == 0 ? SoundMixer.Mist : Mix == 2 ? SoundMixer.Halo : 0);
            }
        }
        double nextCheck, blockedUntil;
        bool inactive;

        internal bool Suppressed(IntPtr owner, double now)
        {
            return audioOwner == owner && now < blockedUntil;
        }

        IntPtr audioOwner;

        internal EffectSettings(ContextMenuStrip menu, Preferences saved, ToolStripMenuItem old, Action notify)
        {
            prefs = saved;
            changed = notify;
            legacy = old;
            legacy.Visible = false;
            intensity = new ToolStripMenuItem();
            menu.Items.Add(intensity);
            for (int i = 0; i < choices.Length; i++)
            {
                int v = i;
                choices[i] = new ToolStripMenuItem(Names[i]);
                choices[i].Click += delegate
                {
                    Select(v);
                };
                intensity.DropDownItems.Add(choices[i]);
            }
            intensity.DropDownItems.Add(new ToolStripSeparator());
            battery = prefs.Option(intensity.DropDown, "Use Whisper on battery", false);
            motion = prefs.Option(intensity.DropDown, "Respect reduced motion", true);
            battery.CheckedChanged += delegate
            {
                nextCheck = 0;
            };
            motion.CheckedChanged += delegate
            {
                nextCheck = 0;
            };

            sounds = new ToolStripMenuItem("Sound");
            menu.Items.Add(sounds);
            sound = prefs.Option(sounds.DropDown, "Enable sound", false);
            volumeMenu = new ToolStripMenuItem();
            sounds.DropDownItems.Add(volumeMenu);
            for (int i = 0; i < levels.Length; i++)
            {
                int percent = new[] { 10, 20, 35, 55, 80 }[i];
                levels[i] = new ToolStripMenuItem(percent + "%");
                levels[i].Click += delegate
                {
                    SetVolume(percent);
                };
                volumeMenu.DropDownItems.Add(levels[i]);
            }
            sounds.DropDownItems.Add(new ToolStripSeparator());
            keys = prefs.Option(sounds.DropDown, "Key glints", true);
            hum = prefs.Option(sounds.DropDown, "Charge harmony", true);
            cast = prefs.Option(sounds.DropDown, "Enter release", true);
            deletions = prefs.Option(sounds.DropDown, "Backspace", true);
            deletions.Text = EffectNames.Deletions;
            keys.Text = EffectNames.NewLetters;
            hum.Text = EffectNames.Charge;
            cast.Text = EffectNames.Release;
            pointer = prefs.Option(sounds.DropDown, "Mouse and scroll", false);
            shortcuts = prefs.Option(sounds.DropDown, "Shortcut spells", false);
            pointer.Text = EffectNames.Cursor;
            shortcuts.Text = EffectNames.Shortcuts;
            sounds.DropDownItems.Add(new ToolStripSeparator());
            timbre = new ToolStripMenuItem();
            sounds.DropDownItems.Add(timbre);
            for (int i = 0; i < mixes.Length; i++)
            {
                int id = i;
                mixes[i] = new ToolStripMenuItem(MixNames[i], null, delegate { ChooseMix(id); });
                timbre.DropDownItems.Add(mixes[i]);
            }
            Mix = prefs.Number("Sound mix", 0, 2);
            sounds.DropDownItems.Add(new ToolStripSeparator());
            audition = new ToolStripMenuItem("Hear a sample once", null, delegate { SoundPreview = true; });
            sounds.DropDownItems.Add(audition);
            sound.CheckedChanged += delegate
            {
                Stop();
                ResetIfFailed();
                Labels();
            };
            foreach (ToolStripMenuItem part in new[] { keys, hum, cast, deletions, pointer, shortcuts })
                part.CheckedChanged += delegate
                {
                    Stop();
                    Labels();
                };
            Volume = prefs.Number("Sound volume", 35, 100);
            Mode = prefs.Number("Intensity", legacy.Checked ? 0 : 1, 2);
            Labels();
        }

        internal string SoundLabel(bool previewFailed = false)
        {
            if (!sound.Checked)
                return "Sound off";
            if (!Enabled)
                return "Sound muted";
            return Failed || previewFailed ? "Sound unavailable" : "Sound " + Volume + "%";
        }

        void Labels()
        {
            intensity.Text = "Intensity    " + ActiveIntensity;
            sounds.Text = SoundLabel();
            timbre.Text = "Mix    " + MixNames[Mix];
            for (int i = 0; i < mixes.Length; i++)
                mixes[i].Checked = i == Mix;
            volumeMenu.Text = "Volume    " + Volume + "%";
            for (int i = 0; i < choices.Length; i++)
                choices[i].Checked = i == Mode;
            foreach (var item in levels)
                item.Checked = item.Text == Volume + "%";
        }

        internal event Action Switching;
        internal event Action Selected;

        internal void SetTheme(ThemeId id)
        {
            if (Themes.Current.Id == id || (uint)id >= Themes.All.Length)
                return;
            Stop();
            if (Switching != null)
                Switching();
            Themes.Use(id);
            prefs.Theme = id;
            if (Selected != null)
                Selected();
        }

        internal SavedPalettes Palettes { get { return prefs.Palettes; } }

        internal void KeepPalettes(SavedPalettes library)
        {
            prefs.KeepPalettes(library);
        }

        internal void SetColours(Theme style, ColourRecipe choice, SavedPalettes library = null)
        {
            if (choice == null || style.Design.Colours == null)
                return;
            if (choice.Matches(style.Design.Colours))
            {
                if (library != null)
                    KeepPalettes(library);
                return;
            }
            if (style == Themes.Current)
            {
                Stop();
                if (Switching != null)
                    Switching();
            }
            style.SetColours(choice);
            if (library != null)
                prefs.Palettes = new SavedPalettes(library);
            prefs.SaveColours(style);
            if (style == Themes.Current && Selected != null)
                Selected();
        }

        internal void ChooseMix(int id)
        {
            if (id < 0 || id >= mixes.Length || id == Mix)
                return;
            Stop();
            Mix = id;
            prefs.Number("Sound mix", Mix);
            Labels();
        }

        internal void Select(int mode)
        {
            if (mode < 0 || mode > 2)
                return;
            Mode = mode;
            legacy.Checked = mode == 0;
            prefs.Number("Intensity", mode);
            Labels();
            changed();
        }

        internal void SetVolume(int volume)
        {
            Volume = Math.Max(0, Math.Min(100, volume));
            if (Volume == 0)
                Stop();
            prefs.Number("Sound volume", Volume);
            Labels();
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern bool SystemParametersInfoW(uint action, uint size, out int value, uint flags);

        internal static bool MotionLimited()
        {
            try
            {
                int on;
                return SystemParametersInfoW(0x1042, 0, out on, 0) && on == 0;
            }
            catch (Exception)
            {
                return false;
            }
        }

        internal void Refresh(double now)
        {
            if (now < nextCheck)
                return;
            nextCheck = now + 3;
            ApplyLimits(motion.Checked && MotionLimited(),
                        battery.Checked && SystemInformation.PowerStatus.PowerLineStatus == PowerLineStatus.Offline);
        }

        internal void ApplyLimits(bool reducedMotion, bool conserveBattery)
        {
            bool old = AutoQuiet, reasonChanged = reduced != reducedMotion;
            reduced = reducedMotion;
            AutoQuiet = reducedMotion || conserveBattery;
            if (old != AutoQuiet || reasonChanged || Failed)
            {
                Labels();
                if (old != AutoQuiet)
                    changed();
            }
        }

        void ResetIfFailed()
        {
            if (Failed)
            {
                engine.Dispose();
                engine = new SoundTrack();
            }
        }

        internal void Listen(IntPtr owner, double now, bool tick, bool back, bool blocked, double energy,
                             double release, Accent accent = Accent.None)
        {
            if (owner != audioOwner)
            {
                engine.Stop();
                audioOwner = owner;
                blockedUntil = 0;
                previewAt = -1;
            }
            if (blocked)
            {
                blockedUntil = now + .9;
                Stop();
                return;
            }
            if (SoundPreview && (owner == IntPtr.Zero || blockedUntil > now))
                SoundPreview = false;
            if (SoundPreview)
            {
                ResetIfFailed();
                SoundPreview = false;
                previewAt = now;
                previewBeat = 0;
            }
            if (previewAt >= 0 && owner != IntPtr.Zero && blockedUntil <= now && !Failed)
            {
                double t = now - previewAt;
                int beat = Math.Min(11, 1 + (int)(t / .272));
                if (t < 4.76 && !back && !tick && release == 0)
                {
                    Preview(engine, now, t, beat != previewBeat ? beat : 0,
                            Practice.Gain(Whisper ? 0 : Mode, Volume), Mask);
                    previewBeat = beat;
                    return;
                }
                Mute();
            }
            if (blockedUntil > now || owner == IntPtr.Zero || !Enabled || Failed)
            {
                if (!inactive || engine.Busy)
                    engine.Stop();
                inactive = true;
                return;
            }
            inactive = false;
            double gain = Practice.Gain(Whisper ? 0 : Mode, Volume);
            engine.Publish(now, tick, back, energy, release, gain, Mask, accent);
        }

        internal void Stop()
        {
            Mute();
            SoundPreview = false;
            inactive = true;
        }

        internal void Defaults()
        {
            SetTheme(Themes.Default);
            foreach (var theme in Themes.All)
                SetColours(theme, theme.Design.Original);
            sound.Checked = battery.Checked = pointer.Checked = shortcuts.Checked = false;
            ChooseMix(0);
            keys.Checked = hum.Checked = cast.Checked = deletions.Checked = motion.Checked = true;
            Select(1);
            SetVolume(35);
        }

        public void Dispose()
        {
            engine.Dispose();
        }
    }
}
