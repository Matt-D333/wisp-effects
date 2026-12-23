// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Collections.Generic;
using System.Globalization;

namespace WispDesktop
{
    // Names come only from Wisp's own Save as box. A draft copies the small
    // index. Recipes are immutable, so cancelling cannot change the live copy.
    internal sealed class SavedPalettes
    {
        // Leave space for ordinary settings and app rules in the portable
        // 128 KiB profile, including names that take three bytes per character.
        internal const int NameLength = 32, PerTheme = 128;
        const string Prefix = "Palette.";
        readonly SortedDictionary<string, ColourRecipe> entries =
            new SortedDictionary<string, ColourRecipe>(StringComparer.OrdinalIgnoreCase);

        internal SavedPalettes(SavedPalettes source = null)
        {
            if (source != null)
                foreach (var item in source.entries)
                    entries.Add(item.Key, item.Value);
        }

        static string Group(Theme theme) { return Prefix + theme.Id + "."; }

        internal static bool Valid(string name)
        {
            if (string.IsNullOrWhiteSpace(name) || name.Length > NameLength || name.Trim() != name)
                return false;
            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                if (char.IsHighSurrogate(c) && i + 1 < name.Length && char.IsLowSurrogate(name[i + 1]))
                {
                    i++;
                    continue;
                }
                if (c == '=' || char.IsControl(c) || char.IsSurrogate(c) || c == '\u2028' ||
                    c == '\u2029' || char.GetUnicodeCategory(c) == UnicodeCategory.Format)
                    return false;
            }
            return true;
        }

        internal string[] Names(Theme theme)
        {
            string group = Group(theme);
            var names = new List<string>();
            foreach (string key in entries.Keys)
                if (key.StartsWith(group, StringComparison.Ordinal))
                    names.Add(key.Substring(group.Length));
            return names.ToArray();
        }

        internal bool SameAs(SavedPalettes other)
        {
            if (entries.Count != other.entries.Count)
                return false;
            // Include the case of a renamed display label.
            using (var theirs = other.entries.GetEnumerator())
                foreach (var item in entries)
                    if (!theirs.MoveNext() || theirs.Current.Key != item.Key ||
                        !item.Value.Matches(theirs.Current.Value))
                        return false;
            return true;
        }

        internal ColourRecipe Find(Theme theme, string name)
        {
            ColourRecipe recipe;
            return entries.TryGetValue(Group(theme) + name, out recipe) ? recipe : null;
        }

        internal bool Add(Theme theme, string name, ColourRecipe recipe)
        {
            if (theme.Design.Palette == null || !Valid(name) || recipe == null ||
                Find(theme, name) != null || Names(theme).Length >= PerTheme)
                return false;
            entries.Add(Group(theme) + name, recipe);
            return true;
        }

        internal bool Rename(Theme theme, string original, string next)
        {
            var recipe = Find(theme, original);
            if (recipe == null || !Valid(next) ||
                (!string.Equals(original, next, StringComparison.OrdinalIgnoreCase) && Find(theme, next) != null))
                return false;
            Remove(theme, original);
            return Add(theme, next, recipe);
        }

        internal void Remove(Theme theme, string name) { entries.Remove(Group(theme) + name); }

        internal void Read(string key, string value)
        {
            foreach (var style in Themes.All)
            {
                string group = Group(style);
                if (key.StartsWith(group, StringComparison.Ordinal))
                {
                    Add(style, key.Substring(group.Length), ColourRecipe.Parse(value));
                    return;
                }
            }
        }

        internal IEnumerable<string> Lines()
        {
            foreach (var entry in entries)
                yield return entry.Key + "=" + entry.Value;
        }
    }
}
