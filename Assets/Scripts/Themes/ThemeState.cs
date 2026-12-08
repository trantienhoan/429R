using UnityEngine;

namespace Game.Themes
{
    /// <summary>
    /// Which theme the game is dressed in (Resources/Theme State; written by Tools > 429 Game > Theme). Code that has to
    /// act differently per theme asks <see cref="Is"/> (for example ThemeState.Is("Christmas")). Halloween is the
    /// default when the asset is missing.
    /// </summary>
    public class ThemeState : ScriptableObject
    {
        public const string Halloween = "Halloween";
        public const string Christmas = "Christmas";
        public const string ResourcePath = "Theme State";

        [Tooltip("The theme the prefabs are dressed in now. Set by the Theme menu; don't change it by hand.")]
        public string current = Halloween;

        private static ThemeState shared;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => shared = null;

        /// <summary>The theme the game is in now ("Halloween" when the asset is missing).</summary>
        public static string Current
        {
            get
            {
                if (shared == null) shared = Resources.Load<ThemeState>(ResourcePath);
                return shared != null && !string.IsNullOrEmpty(shared.current) ? shared.current : Halloween;
            }
        }

        public static bool Is(string theme) => string.Equals(Current, theme, System.StringComparison.OrdinalIgnoreCase);
    }
}
