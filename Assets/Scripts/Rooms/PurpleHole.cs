using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Game.Rooms
{
    /// <summary>
    /// The purple hole that eats the room (user, 2026-11-19: "the purple hole that sucks in everything to swap for the
    /// current fairy shield ... Keep candies out, suck in everything else"). Wherever the Fairy Shield used to sweep (the
    /// stage clean-ups, the door shortcut, the player's death), a purple hole opens in the sky above the room: everything
    /// the stage left lying about shakes, then spirals up into it, shrinking, and is gone; the hole closes with a gulp.
    /// Eaten: what the stage made that is loose or breakable (furniture, props, pieces, weapons lying about, bugs,
    /// pumpkins: things in CurrentlySpawnedStuffs, or made loose at the scene's top) within Reach. Kept: candy (it stays
    /// for the player), the player and what they hold, the Fairy, the Knight and bosses, the rooms and stages themselves
    /// (by name, and anything bigger than Biggest), and what's built into the scene. The old clean-up's smoke blasts are
    /// switched off while it eats (Hide While Eating), so the show can be seen.
    /// What flies is a copy of the thing's looks (the thing itself goes at once), so nothing breaks, drops or explodes on
    /// the way. The shield still sweeps, unseen, once the hole is done, so what the hole kept gets its usual treatment.
    /// The room's open wall portals close as it opens (Close Wall Portals, 2026-12-04).
    /// Put on the Fairy Shield (Shield_Sphere) by Tools > 429 Game > Effects > Purple Hole, which also makes Hole Prefab.
    /// </summary>
    [DisallowMultipleComponent]
    public class PurpleHole : MonoBehaviour
    {
        // Holes eating right now (each runs on its own object until it has closed).
        private static int eating;

        /// <summary>Whether a purple hole is open and eating right now (the green path waits for it: Green Path Settings, Clean First).</summary>
        public static bool Busy => eating > 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetEating() => eating = 0;

        private const string Holder = "CurrentlySpawnedStuffs";

        [Header("The hole")]
        [Tooltip("The hole's looks (Purple_Hole.prefab): made where the hole opens, removed when it has closed.")]
        [SerializeField] private GameObject holePrefab;
        [Tooltip("Where it opens: this far straight above the shield's centre (m).")]
        [SerializeField] private float height = 5.5f;
        [Tooltip("Seconds to open and to close.")]
        [Min(0.05f)]
        [SerializeField] private float openSeconds = 0.5f;
        [Min(0.05f)]
        [SerializeField] private float closeSeconds = 0.45f;
        [Tooltip("Things this far (flat, m) from the shield's centre are eaten.")]
        [Min(1f)]
        [SerializeField] private float reach = 14f;

        [Header("Eating")]
        [Tooltip("Seconds over which things start to go, nearest first.")]
        [Min(0f)]
        [SerializeField] private float startSpread = 1.1f;
        [Tooltip("Seconds each thing shakes before it lifts off.")]
        [SerializeField] private Vector2 shakeSeconds = new Vector2(0.35f, 0.6f);
        [Tooltip("Seconds each thing takes to spiral up into the hole.")]
        [SerializeField] private Vector2 flySeconds = new Vector2(0.9f, 1.3f);
        [Tooltip("Turns around the hole on the way up.")]
        [SerializeField] private float spiralTurns = 1.25f;
        [Tooltip("How hard things shake (m).")]
        [SerializeField] private float shake = 0.05f;
        [Tooltip("Most things copied and set off in one frame.")]
        [Min(1)]
        [SerializeField] private int perFrame = 6;
        [Tooltip("Names (their start) never eaten, besides candy, the player and what they hold. Bosses: when the " +
                 "player dies in a boss fight, the boss gets the old shield treatment, not the hole.")]
        [SerializeField] private string[] keepNames = { "Fairy", "Knight" };
        [Tooltip("Names (anywhere in them, any upper/lower case) never eaten: bosses, and the rooms and stages themselves.")]
        [SerializeField] private string[] keepNamesContaining = { "Boss", "_Base", "Skydome", "Valley", "Island" };
        [Tooltip("Bigger than this (m, any side) is never eaten: rooms, valleys, islands, the stage's own parts.")]
        [Min(1f)]
        [SerializeField] private float biggest = 6f;
        [Tooltip("Switched off while the hole eats (the old clean-up's smoke blasts, which hide the show).")]
        [SerializeField] private GameObject[] hideWhileEating = System.Array.Empty<GameObject>();
        [Tooltip("The room's open wall portals (Wall Portal) close when the hole opens, wherever they are, so they let no " +
                 "more enemies in on the way out.")]
        [SerializeField] private bool closeWallPortals = true;

        [Header("Sounds (the user's own clips)")]
        [SerializeField] private AudioClip openSound;
        [Range(0f, 1f)]
        [SerializeField] private float openVolume = 0.8f;
        [SerializeField] private AudioClip closeSound;
        [Range(0f, 1f)]
        [SerializeField] private float closeVolume = 0.9f;

        [Header("The shield")]
        [Tooltip("Seconds after the hole opens that the (unseen) shield starts touching things again.")]
        [Min(0f)]
        [SerializeField] private float shieldAfter = 2.6f;

        private Renderer shieldLook;
        private Collider shieldTouch;

        private void Awake()
        {
            shieldLook = GetComponent<Renderer>();
            shieldTouch = GetComponent<Collider>();
        }

        private void OnEnable()
        {
            if (shieldLook != null) shieldLook.enabled = false;
            if (shieldTouch != null) shieldTouch.enabled = false;
            // The hole runs on its own object: the shield switches itself off after its 3 s sweep.
            var centre = transform.position;
            var runner = new GameObject("Purple_Hole (eating)");
            runner.transform.position = centre + Vector3.up * height;
            runner.AddComponent<Eater>().Run(this, centre);
            if (closeWallPortals) Game.Enemies.WallPortal.CloseAll();
            StartCoroutine(ShieldBack());
            StartCoroutine(HideSmokes());
        }

        // The clean-up switches its smoke blasts on in the same breath as the shield: off again a frame later.
        private IEnumerator HideSmokes()
        {
            yield return null;
            foreach (var smoke in hideWhileEating)
            {
                if (smoke != null && smoke.activeSelf) smoke.SetActive(false);
            }
        }

        private void OnDisable()
        {
            if (shieldTouch != null) shieldTouch.enabled = true;
        }

        private IEnumerator ShieldBack()
        {
            yield return new WaitForSeconds(shieldAfter);
            if (shieldTouch != null) shieldTouch.enabled = true;
        }

        /// <summary>
        /// A purple hole over At (Height metres up; the shield's own Height when below 0) that eats only these things
        /// (2026-12-05: the bugs left when a Fairy ring fades), with the scene's hole looks and sounds (the Purple Hole on
        /// the Fairy Shield). False, and nothing eaten, when the scene has none or there is nothing to eat.
        /// </summary>
        public static bool EatOnly(IEnumerable<GameObject> things, Vector3 at, float height = -1f)
        {
            var config = FindAnyObjectByType<PurpleHole>(FindObjectsInactive.Include);
            if (config == null || things == null) return false;
            var list = new List<GameObject>();
            foreach (var thing in things)
                if (thing != null && thing.activeInHierarchy && !list.Contains(thing)) list.Add(thing);
            if (list.Count == 0) return false;
            var runner = new GameObject("Purple_Hole (eating)");
            runner.transform.position = at + Vector3.up * (height >= 0f ? height : config.height);
            runner.AddComponent<Eater>().Run(config, at, list);
            return true;
        }

        /// <summary>Whether the hole eats this stage-made thing: something loose or breakable, not candy, not the
        /// player's or in their hand, not a keeper, not a big structure.</summary>
        public bool Eats(GameObject thing)
        {
            // Marked to keep (2026-11-23): e.g. a gate's chests still waiting to be opened.
            if (thing.GetComponentInParent<KeepFromPurpleHole>(true) != null) return false;
            // A found Knight armor piece left uneaten goes too, unless in a hand (2026-12-09): it hides again in the next
            // room (Knight Armor Hider). Keep Names would keep it ("Knight_...") and it floats still.
            var armor = thing.GetComponentInChildren<Game.Combat.KnightArmorPickup>();
            if (armor != null) return !armor.IsHeld;
            bool gate = Game.Gates.GateRun.Current != null;
            // The guide Knight from the start (the Tip Knight, with the tip board) goes into the hole like the rest
            // (user 2026-11-27: "the tip knight does not get suck to the purple hole"; it stayed standing into the next
            // room). Keep Names still keeps every other knight and the Fairy.
            bool tipKnight = thing.GetComponentInChildren<Game.Menus.TipBoard>(true) != null;
            for (var t = thing.transform; t != null; t = t.parent)
            {
                string n = t.name;
                if (IsCandy(n) || n.StartsWith("XR Origin")) return false;
                // While a gate runs, its seeds are its progress: a death there must not eat them.
                if (gate && (n.StartsWith("Seed_") || n.StartsWith("The_Seed"))) return false;
                if (tipKnight) continue;
                foreach (var keep in keepNames)
                {
                    if (!string.IsNullOrEmpty(keep) && n.StartsWith(keep)) return false;
                }
                foreach (var keep in keepNamesContaining)
                {
                    // Any case (2026-11-22): "pumpkin_boss_Z_Doom" is a boss too.
                    if (!string.IsNullOrEmpty(keep) && n.IndexOf(keep, System.StringComparison.OrdinalIgnoreCase) >= 0) return false;
                }
            }
            var grab = thing.GetComponentInChildren<XRGrabInteractable>();
            if (grab != null && grab.isSelected) return false;

            // Loose (a moving body), breakable (takes hits) or a bug: furniture, props, pieces, weapons, enemies. Or a
            // looks-only prop marked as food (the lair nests, 2026-11-26).
            bool loose = thing.CompareTag("Enemy") || thing.GetComponentInChildren<Game.Combat.EnemyHitDamage>() != null ||
                         thing.GetComponentInChildren<PurpleHoleFood>() != null;
            if (!loose)
            {
                foreach (var body in thing.GetComponentsInChildren<Rigidbody>())
                {
                    if (!body.isKinematic) { loose = true; break; }
                }
            }
            if (!loose) return false;

            // Never a room, a valley or an island.
            bool any = false;
            var box = new Bounds();
            foreach (var r in thing.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || r is ParticleSystemRenderer) continue;
                if (!any) { box = r.bounds; any = true; }
                else box.Encapsulate(r.bounds);
            }
            if (!any) return false;
            return box.size.x <= biggest && box.size.y <= biggest && box.size.z <= biggest;
        }

        // A candy or a piece of one: "Candy_<number>..." or its model "Candy_Drop...", never the Candy Box or a basket.
        private static bool IsCandy(string name) =>
            name.StartsWith("Candy_") && name.Length > 6 && (char.IsDigit(name[6]) || name.StartsWith("Candy_Drop"));

        // What the stage made that this body belongs to: the child of the stage's holder, or a loose copy at the scene's
        // top. Null for what's built into the scene (rooms, set pieces, the player).
        private static GameObject StageThing(Transform t)
        {
            while (t.parent != null)
            {
                if (t.parent.name.StartsWith(Holder)) return t.gameObject;
                t = t.parent;
            }
            return t.name.EndsWith("(Clone)") ? t.gameObject : null;
        }

        /// <summary>Runs one hole: open, eat, close, then removes itself.</summary>
        private class Eater : MonoBehaviour
        {
            private PurpleHole cfg;
            private Vector3 centre;
            private Transform look;
            private Vector3 lookScale = Vector3.one;
            private float pulse;
            private readonly List<Flight> flights = new();

            private class Flight
            {
                public Transform ghost;
                public Vector3 from, fromScale, spin;
                public Quaternion fromRot;
                public float startAt, liftAt, endAt, angle0, radius0;
                public bool done;
            }

            private bool counted;

            // Closed and gone (or the scene goes): one hole fewer eating.
            private void OnDestroy()
            {
                if (counted) eating = Mathf.Max(0, eating - 1);
                counted = false;
            }

            // Only these (Eat Only); null = everything the stage left within reach.
            private List<GameObject> only;

            public void Run(PurpleHole config, Vector3 roomCentre, List<GameObject> onlyThese = null)
            {
                eating++;
                counted = true;
                cfg = config;
                centre = roomCentre;
                only = onlyThese;
                if (cfg.holePrefab != null)
                {
                    look = Instantiate(cfg.holePrefab, transform.position, Quaternion.identity, transform).transform;
                    lookScale = look.localScale;
                    look.localScale = lookScale * 0.001f;
                }
                if (cfg.openSound != null) Play(cfg.openSound, cfg.openVolume);
                StartCoroutine(Go());
            }

            private float nextNom;

            // At the hole, but heard across the room: half 3D and fading only past 8 m (Play Clip At Point fades
            // from 1 m, so at the room's middle it was barely there).
            private void Play(AudioClip clip, float volume)
            {
                var go = new GameObject("Purple_Hole_Sound");
                go.transform.position = transform.position;
                var source = go.AddComponent<AudioSource>();
                source.clip = clip;
                source.volume = volume;
                source.spatialBlend = 0.5f;
                source.minDistance = 8f;
                source.maxDistance = 40f;
                source.Play();
                Destroy(go, clip.length + 0.2f);
            }

            private IEnumerator Go()
            {
                // What goes: what the stage left within reach (or only the things given), nearest first.
                var things = new List<GameObject>();
                var seen = new HashSet<GameObject>();
                if (only != null)
                {
                    foreach (var thing in only)
                        if (thing != null && seen.Add(thing)) things.Add(thing);
                }
                else foreach (var body in FindObjectsByType<Rigidbody>(FindObjectsSortMode.None))
                {
                    if (body == null || !body.gameObject.activeInHierarchy) continue;
                    var thing = StageThing(body.transform);
                    if (thing == null || !seen.Add(thing)) continue;
                    var flat = thing.transform.position - centre;
                    flat.y = 0f;
                    if (flat.magnitude > cfg.reach || !cfg.Eats(thing)) continue;
                    things.Add(thing);
                }
                // Looks-only props marked as food (no body to find them by): the lair nests.
                if (only == null) foreach (var food in FindObjectsByType<PurpleHoleFood>(FindObjectsSortMode.None))
                {
                    if (food == null || !food.gameObject.activeInHierarchy) continue;
                    var thing = StageThing(food.transform);
                    if (thing == null || !seen.Add(thing)) continue;
                    var flat = thing.transform.position - centre;
                    flat.y = 0f;
                    if (flat.magnitude > cfg.reach || !cfg.Eats(thing)) continue;
                    things.Add(thing);
                }
                things.Sort((a, b) => Flat(a).CompareTo(Flat(b)));

                // Open, while their looks are copied a few a frame (each thing itself goes as it's copied).
                float openStart = Time.time;
                float eatFrom = openStart + cfg.openSeconds;
                for (int i = 0; i < things.Count; i++)
                {
                    var thing = things[i];
                    if (thing == null) continue;
                    float startAt = eatFrom + (things.Count > 1 ? cfg.startSpread * i / (things.Count - 1) : 0f);
                    var ghost = Ghost(thing);
                    if (ghost != null)
                    {
                        float lift = startAt + Random.Range(cfg.shakeSeconds.x, cfg.shakeSeconds.y);
                        var rel = ghost.position - transform.position;
                        flights.Add(new Flight
                        {
                            ghost = ghost,
                            from = ghost.position,
                            fromScale = ghost.localScale,
                            fromRot = ghost.rotation,
                            spin = Random.onUnitSphere * Random.Range(180f, 540f),
                            startAt = startAt,
                            liftAt = lift,
                            endAt = lift + Random.Range(cfg.flySeconds.x, cfg.flySeconds.y),
                            angle0 = Mathf.Atan2(rel.z, rel.x),
                            radius0 = new Vector2(rel.x, rel.z).magnitude,
                        });
                    }
                    Destroy(thing);
                    if ((i + 1) % cfg.perFrame == 0)
                    {
                        Tick(openStart);
                        yield return null;
                    }
                }

                // Eat.
                while (Time.time < eatFrom || flights.Exists(f => !f.done))
                {
                    Tick(openStart);
                    yield return null;
                }

                // Close with a gulp (unless one is still playing).
                if (cfg.closeSound != null && Time.time >= nextNom - 0.1f) Play(cfg.closeSound, cfg.closeVolume);
                for (float t = 0f; t < cfg.closeSeconds; t += Time.deltaTime)
                {
                    if (look != null) look.localScale = lookScale * Mathf.Max(0.001f, 1f - Ease(t / cfg.closeSeconds));
                    yield return null;
                }
                Destroy(gameObject);
            }

            private void Tick(float openStart)
            {
                float now = Time.time;
                var hole = transform.position;
                foreach (var f in flights)
                {
                    if (f.done) continue;
                    if (f.ghost == null) { f.done = true; continue; }
                    if (now < f.startAt) continue;
                    if (now < f.liftAt)
                    {
                        // Shake where it stands, harder towards lift-off.
                        float k = Mathf.InverseLerp(f.startAt, f.liftAt, now);
                        f.ghost.position = f.from + Random.insideUnitSphere * (cfg.shake * (0.4f + k));
                        f.ghost.rotation = f.fromRot * Quaternion.Euler(Random.Range(-4f, 4f) * k, 0f, Random.Range(-4f, 4f) * k);
                        continue;
                    }
                    // Spiral in: round the hole, closer and higher, smaller and tumbling.
                    float p = Mathf.Clamp01(Mathf.InverseLerp(f.liftAt, f.endAt, now));
                    float e = p * p * (3f - 2f * p);
                    float angle = f.angle0 + p * cfg.spiralTurns * Mathf.PI * 2f;
                    float radius = f.radius0 * Mathf.Pow(1f - e, 1.5f);
                    float y = Mathf.Lerp(f.from.y, hole.y, e * e);
                    f.ghost.position = new Vector3(hole.x + Mathf.Cos(angle) * radius, y, hole.z + Mathf.Sin(angle) * radius);
                    f.ghost.rotation = f.fromRot * Quaternion.Euler(f.spin * p);
                    f.ghost.localScale = f.fromScale * Mathf.Max(0.001f, 1f - p * p);
                    if (p >= 1f)
                    {
                        f.done = true;
                        Destroy(f.ghost.gameObject);
                        pulse = 1f;
                        // Om nom nom as it swallows (user, 2026-11-20: "give it om nom nom sound"), one at a time.
                        if (cfg.closeSound != null && now >= nextNom)
                        {
                            Play(cfg.closeSound, cfg.closeVolume);
                            nextNom = now + cfg.closeSound.length + 0.1f;
                        }
                    }
                }
                // Open, then bulge a little with each gulp.
                pulse = Mathf.MoveTowards(pulse, 0f, Time.deltaTime * 4f);
                float open = Ease((now - openStart) / cfg.openSeconds);
                if (look != null) look.localScale = lookScale * Mathf.Max(0.001f, open * (1f + 0.12f * pulse));
            }

            private float Flat(GameObject go)
            {
                if (go == null) return float.MaxValue;
                var d = go.transform.position - centre;
                d.y = 0f;
                return d.sqrMagnitude;
            }

            private static float Ease(float t)
            {
                t = Mathf.Clamp01(t);
                return 1f - (1f - t) * (1f - t);
            }

            // A copy of a thing's looks: its mesh renderers (skinned ones baked as they stand), no colliders, no scripts.
            private static Transform Ghost(GameObject thing)
            {
                var ghost = new GameObject(thing.name + " (into the hole)").transform;
                ghost.SetPositionAndRotation(thing.transform.position, thing.transform.rotation);
                int parts = 0;
                foreach (var r in thing.GetComponentsInChildren<Renderer>())
                {
                    if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                    Mesh mesh = null;
                    bool baked = false;
                    if (r is SkinnedMeshRenderer skin)
                    {
                        mesh = new Mesh();
                        skin.BakeMesh(mesh, true);
                        baked = true;
                    }
                    else if (r is MeshRenderer && r.TryGetComponent(out MeshFilter filter))
                    {
                        mesh = filter.sharedMesh;
                    }
                    if (mesh == null) continue;
                    var part = new GameObject(r.name);
                    part.transform.SetParent(ghost, false);
                    part.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation);
                    part.transform.localScale = baked ? Vector3.one : r.transform.lossyScale;
                    part.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var copy = part.AddComponent<MeshRenderer>();
                    copy.sharedMaterials = r.sharedMaterials;
                    copy.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    if (baked) part.AddComponent<DropBakedMesh>().mesh = mesh;
                    parts++;
                }
                if (parts > 0) return ghost;
                Destroy(ghost.gameObject);
                return null;
            }
        }

        // A baked copy's mesh goes with it (it was made for the flight).
        private class DropBakedMesh : MonoBehaviour
        {
            public Mesh mesh;
            private void OnDestroy()
            {
                if (mesh != null) Destroy(mesh);
            }
        }
    }
}
