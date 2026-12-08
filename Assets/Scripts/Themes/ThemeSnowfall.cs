using UnityEngine;

namespace Game.Themes
{
    /// <summary>
    /// Falling snow round the player while the game wears the Christmas theme: Resources/Themes/Xmas_Snowfall, a
    /// world-space particle system that follows the camera (FollowCameraPosition), made once when the first scene has
    /// loaded and kept across scenes. On Halloween nothing is made. The snow's look (how much, how fast, flake size)
    /// is all on that prefab.
    /// </summary>
    public static class ThemeSnowfall
    {
        public const string PrefabPath = "Themes/Xmas_Snowfall";

        private static GameObject made;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => made = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Make()
        {
            if (made != null || !ThemeState.Is(ThemeState.Christmas)) return;
            var prefab = Resources.Load<GameObject>(PrefabPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[Theme] Christmas, but there is no Resources/{PrefabPath}: no falling snow.");
                return;
            }
            // start round the player, so the snow that is already in the air (prewarm) is where they stand
            var cam = Camera.main;
            made = Object.Instantiate(prefab, cam != null ? cam.transform.position : Vector3.zero, Quaternion.identity);
            made.name = prefab.name;
            Object.DontDestroyOnLoad(made);
            foreach (var ps in made.GetComponentsInChildren<ParticleSystem>()) ps.Play();
        }
    }
}
