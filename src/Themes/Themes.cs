// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;

namespace WispDesktop
{
    internal enum ThemeId
    {
        Magic,
        Warlord,
        Glitch,
        Blossom,
        Kaleidoscope
    }

    internal sealed class VoiceBalance
    {
        internal readonly double Tap, Erase, Bed, Rush, Body, Accents;

        internal VoiceBalance(double tap, double erase, double bed, double rush, double body, double accents)
        {
            Tap = tap;
            Erase = erase;
            Bed = bed;
            Rush = rush;
            Body = body;
            Accents = accents;
        }
    }

    internal sealed class Theme
    {
        internal readonly ThemeId Id;
        internal readonly VoiceBalance Mix;
        internal readonly int ReleaseReach;
        internal readonly string Name, Motto, Release;
        internal readonly Color Accent, Paper, Ink;
        internal readonly string[] Titles, Notes;

        internal Theme(ThemeId id, string name, string motto, string release, int accent, int paper, int ink,
                       string[] titles, string[] notes, VoiceBalance mix = null, int releaseReach = 194)
        {
            Id = id;
            Mix = mix;
            ReleaseReach = Math.Max(62, Math.Min(194, releaseReach));
            Name = name;
            Motto = motto;
            Release = release;
            Accent = Rgb(accent);
            Paper = Rgb(paper);
            Ink = Rgb(ink);
            if (titles.Length != 13 || notes.Length != titles.Length)
                throw new ArgumentException("Expected 13 Spellbook entries for " + name);
            Titles = titles;
            Notes = notes;
        }

        static Color Rgb(int value)
        {
            return Color.FromArgb(255, Color.FromArgb(value));
        }
    }

    internal static class Themes
    {
        internal static readonly Theme[] All = {
            new Theme(ThemeId.Magic, "Magic", "Gather starlight.", "Starfall", 0xF1CF91, 0xF9F6FF,
                      0x1D1734, SpellPreview.Names, SpellPreview.Notes),
            Warlord.Profile, Glitch.Profile, Blossom.Profile, Kaleidoscope.Profile
        };
        static volatile Theme current = All[0];
        internal static Theme Current
        {
            get {
                return current;
            }
        }
        internal static bool Original
        {
            get {
                return current.Id == ThemeId.Magic;
            }
        }

        internal static void Use(ThemeId id)
        {
            if (id == ThemeId.Warlord)
                Warlord.Preheat();
            current = All[(int)id];
        }
    }
}
