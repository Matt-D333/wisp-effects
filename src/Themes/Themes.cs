// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;

namespace WispDesktop
{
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
        internal readonly ThemeDesign Design;
        internal readonly string Sample;
        internal readonly VoiceBalance Mix;
        internal readonly int ReleaseReach;
        internal readonly string Name, Motto, Release;
        internal readonly Color Accent, Paper, Ink;
        internal readonly string[] Titles, Notes;

        internal Theme(ThemeDesign design, ThemeId id, string sample, string name, string motto, string release, int accent, int paper, int ink,
                       string[] titles, string[] notes, VoiceBalance mix = null, int releaseReach = 194)
        {
            Design = design;
            Id = id;
            Sample = sample;
            if (sample.Length != 6)
                throw new ArgumentException("The sample word must have six letters.");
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
        internal static readonly Theme[] All = RegisteredThemes.All;
        static volatile Theme current = All[0];

        static Themes()
        {
            for (int i = 0; i < All.Length; i++)
                if ((int)All[i].Id != i)
                    throw new InvalidOperationException("Check the theme ID in " + (ThemeId)i + "/Design.cs");
        }

        internal static Theme Current { get { return current; } }
        internal static ThemeId Default { get { return All[0].Id; } }

        internal static void Use(ThemeId id)
        {
            var profile = All[(int)id];
            profile.Design.Prepare();
            current = profile;
        }
    }
}
