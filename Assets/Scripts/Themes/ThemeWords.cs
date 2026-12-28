using System.Collections.Generic;
using UnityEngine;

namespace Game.Themes
{
    /// <summary>
    /// Tutorial words and pictures for the theme the game is in (user 2026-12-23: "check for all the old UI tutorial that
    /// show pumpkin head. We do snow ball all now"). On Christmas a tutorial page or tip says "snowball" where it says
    /// "pumpkin", and a page's picture is swapped for the one of the same name in Resources/Theme Pictures/Christmas
    /// (none there: the picture stays). Halloween shows them as written. Tutorial Notice, Tip Board, Choice Board
    /// and every text in the Clover look (Clover Look, Safe) use it.
    /// </summary>
    public static class ThemeWords
    {
        private const string PictureFolder = "Theme Pictures/";

        // Whole phrases first, then the word in its three spellings.
        private static readonly (string from, string to)[] Christmas =
        {
            // (Snowball War's throwers: a pumpkin is a snowball elsewhere, but these are snowmen.)
            ("Knock out the pumpkins", "Knock out the snowmen"),
            ("Pumpkin Boss", "Snowman Boss"), ("PUMPKIN BOSS", "SNOWMAN BOSS"),
            ("Pumpkin Super Man", "Super Snowman"), ("Pumpkin Men", "Snowmen"), ("Pumpkin Man", "Snowman"), ("pumpkin men", "snowmen"),
            ("pumpkin man", "snowman"), ("PUMPKIN MAN", "SNOWMAN"), ("PUMPKIN BOXING", "SNOWMAN BOXING"),
            ("WHACK-A-PUMPKIN", "WHACK-A-SNOWMAN"), ("Whack-a-Pumpkin", "Whack-a-Snowman"),
            ("PUMPKINS", "SNOWBALLS"), ("Pumpkins", "Snowballs"), ("pumpkins", "snowballs"),
            ("PUMPKIN", "SNOWBALL"), ("Pumpkin", "Snowball"), ("pumpkin", "snowball"),
        };

        private static readonly Dictionary<string, Texture> pictures = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => pictures.Clear();

        private static bool OnChristmas => ThemeState.Is("Christmas");

        /// <summary>The text as the theme says it.</summary>
        public static string Text(string text)
        {
            if (string.IsNullOrEmpty(text) || !OnChristmas || text.IndexOf("umpkin", System.StringComparison.OrdinalIgnoreCase) < 0) return text;
            foreach (var (from, to) in Christmas) text = text.Replace(from, to);
            return text;
        }

        /// <summary>The theme's picture in place of this one (the same picture when the theme has none).</summary>
        public static Texture Picture(Texture picture)
        {
            if (picture == null || !OnChristmas) return picture;
            if (!pictures.TryGetValue(picture.name, out var swap))
            {
                swap = Resources.Load<Texture>(PictureFolder + "Christmas/" + picture.name);
                pictures[picture.name] = swap;
            }
            return swap != null ? swap : picture;
        }
    }
}
