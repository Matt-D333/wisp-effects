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

    internal sealed class Caption
    {
        internal readonly Effect Id;
        internal readonly string Name, Note;

        internal Caption(Effect id, string name, string note)
        {
            Id = id;
            Name = name;
            Note = note;
        }
    }

    internal sealed class Theme
    {
        internal readonly ThemeId Id;
        volatile ThemeDesign artist;
        internal ThemeDesign Design { get { return artist; } }

        internal void SetColours(ColourRecipe choice)
        {
            var before = artist;
            if (before.Colours == null || choice == null || before.Colours.Matches(choice))
                return;
            artist = before.WithColours(choice);
        }
        internal readonly string Sample;
        internal readonly VoiceBalance Mix;
        internal readonly int ReleaseReach;
        internal readonly string Name, Motto, Release;
        internal readonly Color Paper, Ink;
        readonly Color accent;
        internal int BaseAccent { get { return accent.ToArgb() & 0xffffff; } }
        internal Color Accent
        {
            get {
                var design = artist;
                var recipe = design.Colours;
                if (recipe == null || recipe.Matches(design.Original))
                    return accent;
                // Keep controls legible even when both chosen hues are deep blue.
                int rgb = design.Tint == null ? recipe.Map(accent.ToArgb()) : design.Hue(accent.ToArgb());
                var c = Rgb(rgb);
                int floor = Math.Max(0, 156 - (c.R * 30 + c.G * 59 + c.B * 11) / 100);
                return Color.FromArgb(Math.Min(255, c.R + floor), Math.Min(255, c.G + floor),
                                      Math.Min(255, c.B + floor));
            }
        }
        internal readonly string[] Titles, Notes;

        internal Theme(ThemeDesign design, ThemeId id, string sample, string name, string motto,
                       int accent, int paper, int ink, Caption[] captions, VoiceBalance mix = null,
                       int releaseReach = 194)
        {
            artist = design;
            Id = id;
            Sample = sample;
            if (sample.Length != 6)
                throw new ArgumentException("The sample word must have six letters.");
            Mix = mix;
            ReleaseReach = Math.Max(62, Math.Min(194, releaseReach));
            Name = name;
            Motto = motto;
            this.accent = Rgb(accent);
            Paper = Rgb(paper);
            Ink = Rgb(ink);
            int count = EffectPreview.ById.Length;
            Titles = new string[count];
            Notes = new string[count];
            foreach (var entry in captions)
            {
                int slot = (int)entry.Id;
                if (Titles[slot] != null || string.IsNullOrWhiteSpace(entry.Name) ||
                    string.IsNullOrWhiteSpace(entry.Note))
                    throw new ArgumentException("Check " + name + " caption for " + entry.Id);
                Titles[slot] = entry.Name;
                Notes[slot] = entry.Note;
            }
            foreach (var entry in EffectPreview.InOrder)
                if (Titles[(int)entry.Id] == null)
                    throw new ArgumentException("Missing " + name + " caption for " + entry.Id);
            Release = Titles[(int)Effect.Charge];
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
