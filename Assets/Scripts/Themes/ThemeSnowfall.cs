using UnityEngine;

namespace Game.Themes
{
    /// <summary>
    /// Falling snow while the game wears the Christmas theme: Resources/Themes/Xmas_Snowfall, a world-space particle
    /// system that follows the camera (FollowCameraPosition), made once when the first scene has loaded and kept across
    /// scenes. On Halloween nothing is made. The snow's look (how much, how fast, flake size) is on that prefab.
    ///
    /// It snows EVERYWHERE (user, 2026-12-08 evening: "Do snow particle everywhere. It's a magic snow."): the house
    /// rooms, the rooftops, the boss and the gates. The flakes fall through ceilings and furniture (magic; collisions
    /// would cost the Quest frame time). A few of them are glints (the prefab's Magic Glints child, made by Christmas
    /// Setup > 11 Magic Snow Glints) that twinkle frost blue and gold.
    /// Everywhere off (the earlier rule, 2026-12-08 noon): only on a rooftop. "On the rooftop" = GAMESTAGES' global
    /// Rooftop_Base holds a rooftop that is out and the player is within Range of its middle. Rooms and gates never share
    /// the time with a rooftop: GAMESTAGES takes one away as the other comes.
    /// Where it snows, the snow fades in (a full sky of flakes at once, see-through at first); where it doesn't, it stops
    /// making flakes and the ones left fade out, then it's cleared.
    /// The tutorial's dark walk (StoryDarkWalk) still hides it by switching its renderer off until the Fairy is reached;
    /// when the renderer comes back on, the snow fades in again instead of popping.
    /// </summary>
    [DisallowMultipleComponent]
    public class ThemeSnowfall : MonoBehaviour
    {
        public const string PrefabPath = "Themes/Xmas_Snowfall";
        private const string RoofGlobal = "Rooftop_Base";

        [Tooltip("On: it snows everywhere on Christmas, a magic snow (rooms, rooftops, the boss, the gates). Off: only " +
                 "on a rooftop (within Range of GAMESTAGES' Rooftop_Base).")]
        public bool everywhere = true;
        [Tooltip("Seconds the snow takes to fade in.")]
        [Min(0.05f)]
        public float fadeInSeconds = 2f;
        [Tooltip("Seconds the flakes left take to fade out where it doesn't snow (no new ones are made from then on).")]
        [Min(0.05f)]
        public float fadeOutSeconds = 1.5f;
        [Tooltip("Everywhere off: it snows only this close to the rooftop's middle, in metres along the floor. The back " +
                 "road runner goes to the world's edge (75 m), so it keeps snowing there.")]
        [Min(1f)]
        public float range = 80f;

        private static ThemeSnowfall made;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private ParticleSystem[] systems;
        private ParticleSystemRenderer[] renderers;
        private Color[] baseColours;
        private int[] colourIds;
        private bool[] drawn;
        private MaterialPropertyBlock block;
        private HutongGames.PlayMaker.FsmGameObject roofVar;
        private float nextRoofLookup;
        private float alpha;
        private float alphaShown = -1f;
        private bool making;   // making new flakes
        private bool cleared;  // stopped and empty

        /// <summary>The snow now (null on Halloween or before the first scene).</summary>
        public static ThemeSnowfall Current => made;
        /// <summary>Whether it snows now: always with Everywhere, else the player is on a rooftop (the flakes may still be
        /// fading).</summary>
        public bool Snowing => making;
        /// <summary>How see-through the flakes are now: 0 = gone, 1 = full.</summary>
        public float Alpha => alpha;

        /// <summary>Flakes alive now (all its particle systems).</summary>
        public int Flakes
        {
            get
            {
                int n = 0;
                if (systems != null)
                    foreach (var ps in systems)
                        if (ps != null) n += ps.particleCount;
                return n;
            }
        }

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
            var cam = Camera.main;
            var go = Instantiate(prefab, cam != null ? cam.transform.position : Vector3.zero, Quaternion.identity);
            go.name = prefab.name;
            DontDestroyOnLoad(go);
            made = go.GetComponent<ThemeSnowfall>();
            if (made == null) made = go.AddComponent<ThemeSnowfall>();
        }

        private void Awake()
        {
            systems = GetComponentsInChildren<ParticleSystem>(true);
            renderers = new ParticleSystemRenderer[systems.Length];
            baseColours = new Color[systems.Length];
            colourIds = new int[systems.Length];
            drawn = new bool[systems.Length];
            block = new MaterialPropertyBlock();
            for (int i = 0; i < systems.Length; i++)
            {
                var r = systems[i].GetComponent<ParticleSystemRenderer>();
                renderers[i] = r;
                var m = r != null ? r.sharedMaterial : null;
                colourIds[i] = m != null && m.HasProperty(BaseColorId) ? BaseColorId : m != null && m.HasProperty(ColorId) ? ColorId : 0;
                baseColours[i] = colourIds[i] != 0 ? m.GetColor(colourIds[i]) : Color.white;
                drawn[i] = r != null && r.enabled;
            }
            alpha = 0f;
            Clear();
            Apply();
        }

        private void Update()
        {
            bool want = everywhere || OnRooftop();
            float dt = Time.unscaledDeltaTime; // fades go on while a notice holds the game
            if (want)
            {
                if (!making) Begin();
                // A renderer switched back on (the dark walk's end): fade in from clear, no pop.
                for (int i = 0; i < renderers.Length; i++)
                {
                    bool on = renderers[i] != null && renderers[i].enabled;
                    if (on && !drawn[i]) alpha = 0f;
                    drawn[i] = on;
                }
                alpha = Mathf.MoveTowards(alpha, 1f, dt / fadeInSeconds);
            }
            else
            {
                for (int i = 0; i < renderers.Length; i++) drawn[i] = renderers[i] != null && renderers[i].enabled;
                if (making) StopMaking();
                alpha = Mathf.MoveTowards(alpha, 0f, dt / fadeOutSeconds);
                if (alpha <= 0f && !cleared) Clear();
            }
            Apply();
        }

        // On a rooftop: GAMESTAGES' Rooftop_Base is out and the player is near its middle.
        private bool OnRooftop()
        {
            if (roofVar == null)
            {
                if (Time.unscaledTime < nextRoofLookup) return false;
                nextRoofLookup = Time.unscaledTime + 1f;
                roofVar = HutongGames.PlayMaker.FsmVariables.GlobalVariables.FindFsmGameObject(RoofGlobal);
                if (roofVar == null) return false;
            }
            var roof = roofVar.Value;
            if (roof == null || !roof.activeInHierarchy) return false;
            var cam = Camera.main;
            if (cam == null) return false;
            var d = cam.transform.position - roof.transform.position;
            d.y = 0f;
            return d.sqrMagnitude <= range * range;
        }

        private void Begin()
        {
            making = true;
            foreach (var ps in systems)
            {
                if (ps == null) continue;
                var emission = ps.emission;
                emission.enabled = true;
                // From empty: Play prewarms (the prefab's Prewarm), so the air round the player is full at once and
                // only the fade shows it.
                if (!ps.isPlaying) ps.Play(false);
            }
            cleared = false;
        }

        private void StopMaking()
        {
            making = false;
            foreach (var ps in systems)
            {
                if (ps == null) continue;
                var emission = ps.emission;
                emission.enabled = false;
            }
        }

        private void Clear()
        {
            making = false;
            cleared = true;
            foreach (var ps in systems)
            {
                if (ps == null) continue;
                ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                var emission = ps.emission;
                emission.enabled = true; // ready for the next Play
            }
        }

        private void Apply()
        {
            if (Mathf.Approximately(alpha, alphaShown)) return;
            alphaShown = alpha;
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r == null || colourIds[i] == 0) continue;
                var c = baseColours[i];
                c.a *= alpha;
                r.GetPropertyBlock(block);
                block.SetColor(colourIds[i], c);
                r.SetPropertyBlock(block);
            }
        }

        private void OnDestroy()
        {
            if (made == this) made = null;
        }
    }
}
