using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Game.Rooms
{
    /// <summary>
    /// How a kit room comes and goes (user, 2026-11-19: "the walls come, form a room ... then to go the next room, the
    /// rooftop and all the walls go, the floor still stays, and new walls and rooftop come"). It replaces the old rigged
    /// Bedroom_Base_Z's clips with the same look and timing:
    /// - Come: every wall piece (with its posts, windows, door frames and door leaves) RISES STRAIGHT UP out of the floor,
    ///   upright and at its full size, all together (user, 2026-11-26: "just make the walls raise up instead of folding
    ///   up ... so the walls won't overlap each others"); the roof comes last, flying in from the side and landing on
    ///   the walls. Come Style Unfold brings back the old pop-up-book look (lying flat, unfolding and growing).
    /// - Go: the roof lifts off and flies away first; the walls sink straight down into the floor (Go Style Unfold: they
    ///   hop, fold back down flat and shrink to nothing, as before).
    /// - Wallpaper: each piece's paper is shifted by where it stands along its side, so the picture runs on across the
    ///   joints instead of starting again at every piece (Wallpaper Metres; 0 = off).
    /// - The floor is never touched. Walls don't block (colliders, NavMesh carving) while they move or are gone.
    /// - A set that isn't there is hidden, not switched off (the old room shrank it to nothing), waiting folded and tiny:
    ///   its doors' FSMs run from the start, so the secret door shuts as the player stands on the floor, as it always did.
    /// - A set's floor parts ("Floor...": the playroom arms' floors) grow in with it and stay after it goes, as the old
    ///   living room's floor did; parts broken away in the game (the playroom's ceiling, a brick wall) are skipped.
    /// Sets (bedroom: Mini, Big; living room: Living, Play) are the rooms that share the floor. The room's Animator states
    /// (the old names: Bedroom_Mini_COME, Bedroom_GO, COME, COME2, GO4 ...) call Play through a Room Kit State behaviour,
    /// so GAMESTAGES' Animator Play actions, its light switch and Drop Wall Hung Props keep working unchanged.
    /// Built by Tools > 429 Game > Rooms > Build Bedroom Kit Room / Build Living Room Kit Room.
    /// </summary>
    [DisallowMultipleComponent]
    public class RoomKit : MonoBehaviour
    {
        [System.Serializable]
        public class Set
        {
            public string name = "Mini";
            [Tooltip("The set's parts are this object's children (walls, posts, door frames, windows) and Roof.")]
            public Transform root;
            [Tooltip("The roof (slab, trim ring, lamp): flies in last, flies off first.")]
            public Transform roof;
        }

        [SerializeField] private Set[] sets = System.Array.Empty<Set>();

        public enum WallMove
        {
            [Tooltip("Straight up out of the floor (come) / straight down into it (go), upright and full size.")]
            Rise,
            [Tooltip("The old pop-up book: lying flat, unfolding and growing (come) / folding down and shrinking (go).")]
            Unfold,
        }

        [Header("Come")]
        [Tooltip("How the walls come: Rise = straight up out of the floor (user, 2026-11-26); Unfold = the old pop-up book.")]
        [SerializeField] private WallMove comeStyle = WallMove.Rise;
        [Tooltip("Rise: how far below the floor a wall's top starts, past its own height (m).")]
        [Min(0f)]
        [SerializeField] private float riseMargin = 0.05f;
        [Tooltip("Degrees a wall lies folded outward before it stands up (Unfold).")]
        [SerializeField] private float foldAngle = 90f;
        [Tooltip("How hard the walls overshoot as they stand (0 = none; the old clips had a little).")]
        [Min(0f)]
        [SerializeField] private float overshoot = 1.4f;
        [Tooltip("Share of the come time after which the walls are solid (user, 2026-11-20: a stage pumpkin hopped out of " +
                 "the living room while its walls were still coming). The roof is solid once it lands.")]
        [Range(0f, 1f)]
        [SerializeField] private float solidFrom = 0.4f;
        [Tooltip("Share of the come time before the roof starts flying in.")]
        [Range(0f, 0.95f)]
        [SerializeField] private float roofStarts = 0.5f;
        [Tooltip("Where the roof flies in from and off to (from the room's middle, m).")]
        [SerializeField] private Vector3 roofAway = new Vector3(7f, 4f, 2f);
        [Tooltip("Turns the roof makes on the way in or out (degrees round the up axis).")]
        [SerializeField] private float roofSpin = 180f;

        [Header("Go")]
        [Tooltip("How the walls go: Rise = straight down into the floor (user, 2026-11-26); Unfold = hop, fold and shrink.")]
        [SerializeField] private WallMove goStyle = WallMove.Rise;
        [Tooltip("Share of the go time the roof takes to fly off (the walls start folding a little after it lifts).")]
        [Range(0.05f, 1f)]
        [SerializeField] private float roofLeaves = 0.45f;
        [Tooltip("Share of the go time before the walls start folding.")]
        [Range(0f, 0.9f)]
        [SerializeField] private float wallsWait = 0.15f;
        [Tooltip("How high the walls hop before they fold (m).")]
        [Min(0f)]
        [SerializeField] private float hop = 0.25f;

        [Header("Puffs (the shared 3D smoke)")]
        [Tooltip("Played at the foot of each wall as it lands (Come) and as it folds away (Go). Empty: none.")]
        [SerializeField] private GameObject puff;
        [Min(0.01f)]
        [SerializeField] private float puffScale = 1f;
        [Tooltip("Most puffs at once (a room has a dozen walls).")]
        [Min(0)]
        [SerializeField] private int maxPuffs = 6;

        [Header("Wallpaper")]
        [Tooltip("Metres of wall the wallpaper picture spans across in the kit's UVs (bedroom kit 6, living room kit 3). " +
                 "Each wall piece's paper is shifted by where it stands along its side, so the picture runs on across " +
                 "the joints instead of starting again at every piece. 0 = off.")]
        [Min(0f)]
        [SerializeField] private float wallpaperMetres;
        [Tooltip("The wallpaper materials that run on across the joints; other slots (wood, trim) are left alone.")]
        [SerializeField] private Material[] wallpapers = System.Array.Empty<Material>();

        private const float Tiny = 0.001f;
        private static readonly int BaseMapSt = Shader.PropertyToID("_BaseMap_ST");

        private class Part
        {
            public Transform t;
            public Vector3 pos;
            public Quaternion rot;
            public Vector3 scale;
            // A floor part ("Floor...", the playroom arms' floors): grows in with its set and stays after it goes, as
            // the old room's floor did.
            public bool flat;
            // Rise: how far down (in the set's space) its top is just under the floor.
            public float drop;
        }

        private class SetState
        {
            public Set set;
            public readonly List<Part> walls = new();
            public Part roof;
            // What shows and what blocks, and whether it was on in the prefab (put back as it was).
            public readonly List<(Renderer r, bool on, bool floor)> renderers = new();
            public readonly List<(Collider c, bool on)> colliders = new();
            public readonly List<(NavMeshObstacle o, bool on)> obstacles = new();
            public bool shown;
            public Coroutine running;
            // How far up its walls stand now (0 = sunk or not there, 1 = fully up): Walls Up.
            public float up;
            // Its walls seen from above (each piece's flat box: x min/max, z min/max) and their middle, worked out once
            // it stands (Behind Wall); cleared when it starts to come or go.
            public List<Vector4> plan;
            public Vector2 middle;
        }

        private readonly Dictionary<string, SetState> states = new();

        // Every kit in the scene (Behind Wall looks through the sets standing now).
        private static readonly List<RoomKit> Kits = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Kits.Clear();

        private void OnEnable()
        {
            if (!Kits.Contains(this)) Kits.Add(this);
        }

        private void OnDisable() => Kits.Remove(this);

        /// <summary>Whether this set is standing (came, not gone).</summary>
        public bool IsUp(string set) => states.TryGetValue(set, out var s) && s.shown && s.running == null;

        /// <summary>
        /// How far up the walls standing now are: 0 = none (gone, or not come yet: the floor alone in the dark), 1 = a set
        /// fully up; in between while they rise or sink. Floor Edge Fade shows the floor's soft edge only while it's low.
        /// </summary>
        public float WallsUp
        {
            get
            {
                float up = 0f;
                foreach (var s in states.Values)
                    if (s.shown && s.up > up) up = s.up;
                return up;
            }
        }

        /// <summary>
        /// Whether a spot is behind the walls of the room standing now (user 2026-11-28: a laughing pumpkin hid behind
        /// the storage room's wall, where the shared floor goes on past it): the straight line from it to the room's
        /// middle crosses one of the room's walls, for every room standing (the secret room counts as a room of its
        /// own). False when no kit room stands (walls gone in a fight, between rooms, the gates and the rooftop).
        /// </summary>
        public static bool BehindWall(Vector3 spot)
        {
            bool anyUp = false;
            foreach (var kit in Kits)
            {
                if (kit == null || kit.Waits) continue;
                foreach (var s in kit.states.Values)
                {
                    if (!s.shown || s.running != null) continue;
                    anyUp = true;
                    if (s.plan == null) kit.MakePlan(s);
                    var at = new Vector2(spot.x, spot.z);
                    // In this room: nothing of its walls between the spot and its middle (or the kit's own middle).
                    if (!Crosses(s.plan, at, s.middle)) return false;
                    var kitMiddle = new Vector2(kit.transform.position.x, kit.transform.position.z);
                    if ((kitMiddle - s.middle).sqrMagnitude > 0.01f && Inside(s, kitMiddle) && !Crosses(s.plan, at, kitMiddle)) return false;
                }
            }
            return anyUp;
        }

        /// <summary>
        /// The middle (from above, at the spot's height) of the house room standing now: the biggest one, so the secret
        /// room next to it never counts as "the room" (user 2026-12-02: runner pumpkins outside the walls blink back to the
        /// middle of the room). False when no kit room stands.
        /// </summary>
        public static bool RoomMiddle(Vector3 spot, out Vector3 middle)
        {
            middle = spot;
            if (!House(out _, out var room)) return false;
            middle = new Vector3(room.middle.x, spot.y, room.middle.y);   // (the plan's middle: x and z, from above)
            return true;
        }

        /// <summary>The height of the floor of the house room standing now (kits stand on their own floor).</summary>
        public static bool RoomFloor(out float y)
        {
            y = House(out var kit, out _) ? kit.transform.position.y : 0f;
            return kit != null;
        }

        /// <summary>
        /// Whether a spot is inside the house room standing now, not behind its walls nor in the secret room next to it
        /// (where a lost laughing pumpkin may come back). True when no kit room stands.
        /// </summary>
        public static bool InRoom(Vector3 spot)
        {
            if (!House(out var kit, out var room)) return true;
            var at = new Vector2(spot.x, spot.z);
            if (!Crosses(room.plan, at, room.middle)) return true;
            var kitMiddle = new Vector2(kit.transform.position.x, kit.transform.position.z);
            return Inside(room, kitMiddle) && !Crosses(room.plan, at, kitMiddle);
        }

        // The house room standing now: the biggest set.
        private static bool House(out RoomKit its, out SetState room)
        {
            its = null;
            room = null;
            float biggest = -1f;
            foreach (var kit in Kits)
            {
                if (kit == null || kit.Waits) continue;
                foreach (var s in kit.states.Values)
                {
                    if (!s.shown || s.running != null) continue;
                    if (s.plan == null) kit.MakePlan(s);
                    float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
                    foreach (var b in s.plan)
                    {
                        minX = Mathf.Min(minX, b.x); maxX = Mathf.Max(maxX, b.y);
                        minZ = Mathf.Min(minZ, b.z); maxZ = Mathf.Max(maxZ, b.w);
                    }
                    float area = s.plan.Count > 0 ? (maxX - minX) * (maxZ - minZ) : 0f;
                    if (area <= biggest) continue;
                    biggest = area;
                    its = kit;
                    room = s;
                }
            }
            return room != null;
        }

        // The set's walls from above: each piece's box (its meshes, standing), and the middle of them all. A theme's
        // decoration on a wall (Christmas lights, a wreath) isn't wall, nor are the lair's cobwebs, egg sacs and holes.
        private void MakePlan(SetState s)
        {
            s.plan = new List<Vector4>();
            bool any = false;
            var all = new Bounds();
            foreach (var w in s.walls)
            {
                if (w.flat || w.t == null) continue;
                bool got = false;
                var box = new Bounds();
                foreach (var r in w.t.GetComponentsInChildren<Renderer>())
                {
                    if (!(r is MeshRenderer || r is SkinnedMeshRenderer) || !r.enabled) continue;
                    if (r.GetComponentInParent<Game.Themes.ThemeDecor>(true) != null || IsLairDecor(r.transform, w.t)) continue;
                    if (!got) { box = r.bounds; got = true; }
                    else box.Encapsulate(r.bounds);
                }
                if (!got || box.size.y < 0.5f) continue;
                s.plan.Add(new Vector4(box.min.x, box.max.x, box.min.z, box.max.z));
                if (!any) { all = box; any = true; }
                else all.Encapsulate(box);
            }
            s.middle = any ? new Vector2(all.center.x, all.center.z) : new Vector2(transform.position.x, transform.position.z);
        }

        // The lair's decoration on a wall piece (Lair_Web_Corner ...). With its cobweb a corner post counted as 0.7 to 1.3 m
        // of wall, so a laughing pumpkin on a wardrobe or behind the boxes there was "behind the wall" and taken out of its
        // hiding place (found 2026-12-24).
        private static bool IsLairDecor(Transform t, Transform piece)
        {
            for (; t != null && t != piece; t = t.parent)
                if (t.name.StartsWith("Lair_")) return true;
            return false;
        }

        private static bool Inside(SetState s, Vector2 p)
        {
            float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
            foreach (var b in s.plan)
            {
                minX = Mathf.Min(minX, b.x); maxX = Mathf.Max(maxX, b.y);
                minZ = Mathf.Min(minZ, b.z); maxZ = Mathf.Max(maxZ, b.w);
            }
            return p.x > minX && p.x < maxX && p.y > minZ && p.y < maxZ;
        }

        // Whether the line a-b crosses any of the boxes (x min, x max, z min, z max), from above.
        private static bool Crosses(List<Vector4> boxes, Vector2 a, Vector2 b)
        {
            foreach (var box in boxes)
                if (SegmentHitsBox(a, b, box)) return true;
            return false;
        }

        private static bool SegmentHitsBox(Vector2 a, Vector2 b, Vector4 box)
        {
            // Liang-Barsky clipping of the segment against the box.
            float t0 = 0f, t1 = 1f;
            var d = b - a;
            return Clip(-d.x, a.x - box.x, ref t0, ref t1) && Clip(d.x, box.y - a.x, ref t0, ref t1)
                && Clip(-d.y, a.y - box.z, ref t0, ref t1) && Clip(d.y, box.w - a.y, ref t0, ref t1);
        }

        private static bool Clip(float p, float q, ref float t0, ref float t1)
        {
            if (Mathf.Approximately(p, 0f)) return q >= 0f;
            float r = q / p;
            if (p < 0f)
            {
                if (r > t1) return false;
                if (r > t0) t0 = r;
            }
            else
            {
                if (r < t0) return false;
                if (r < t1) t1 = r;
            }
            return true;
        }

        private void Awake()
        {
            foreach (var set in sets)
            {
                if (set == null || set.root == null || string.IsNullOrEmpty(set.name)) continue;
                var s = new SetState { set = set };
                foreach (Transform child in set.root)
                {
                    var part = new Part { t = child, pos = child.localPosition, rot = child.localRotation, scale = child.localScale, flat = child.name.StartsWith("Floor") };
                    part.drop = TopAboveFoot(child, set.root) + riseMargin;
                    if (child == set.roof) s.roof = part;
                    else s.walls.Add(part);
                }
                foreach (var r in set.root.GetComponentsInChildren<Renderer>(true))
                    s.renderers.Add((r, r.enabled, s.walls.Any(w => w.flat && r.transform.IsChildOf(w.t))));
                foreach (var c in set.root.GetComponentsInChildren<Collider>(true)) s.colliders.Add((c, c.enabled));
                foreach (var o in set.root.GetComponentsInChildren<NavMeshObstacle>(true)) s.obstacles.Add((o, o.enabled));
                states[set.name] = s;
                RunWallpaperOn(s);
                // START: the floor only; the sets wait folded and tiny, as a come starts.
                Pose(s, 0f, true);
                Show(s, false, false);
                Block(s, false);
            }
        }

        /// <summary>Plays a set's come (true) or go (false) over Seconds.</summary>
        public void Play(string set, bool come, float seconds)
        {
            if (!states.TryGetValue(set, out var s)) return;
            if (s.running != null) StopCoroutine(s.running);
            s.plan = null;
            s.running = StartCoroutine(come ? Come(s, Mathf.Max(0.05f, seconds)) : Go(s, Mathf.Max(0.05f, seconds)));
        }

        /// <summary>Takes a set away at once, without its go (a checkpoint that starts with the next room).</summary>
        public void Hide(string set)
        {
            if (!states.TryGetValue(set, out var s)) return;
            if (s.running != null) StopCoroutine(s.running);
            s.running = null;
            s.plan = null;
            Pose(s, 0f, true);
            Show(s, false, false);
            Block(s, false);
        }

        private IEnumerator Come(SetState s, float seconds)
        {
            Block(s, false);
            Pose(s, 0f, true);
            Show(s, true, true);
            int puffs = 0;
            bool solid = false;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                Pose(s, t / seconds, true);
                if (!solid && t / seconds >= solidFrom)
                {
                    solid = true;
                    WallsSolid(s);
                }
                yield return null;
            }
            Pose(s, 1f, true);
            foreach (var w in s.walls)
            {
                if (puffs++ >= maxPuffs) break;
                Puff(w.t);
            }
            Block(s, true);
            s.running = null;
        }

        private IEnumerator Go(SetState s, float seconds)
        {
            Block(s, false);
            int puffs = 0;
            bool puffed = false;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float p = t / seconds;
                Pose(s, p, false);
                if (!puffed && p >= wallsWait + 0.1f)
                {
                    puffed = true;
                    foreach (var w in s.walls)
                    {
                        if (puffs++ >= maxPuffs) break;
                        Puff(w.t);
                    }
                }
                yield return null;
            }
            // Gone: folded and tiny, unseen; its floor parts stay.
            Pose(s, 1f, false);
            Show(s, false, true);
            // A wall portal (a broken playroom brick wall) no longer closes with its walls: it hangs on the kit room
            // itself and stays through the fight (user 2026-12-04), until the Fairy Shield clears it or the room goes.
            s.running = null;
        }

        // Every part's pose at progress p (0..1) of a come or a go.
        private void Pose(SetState s, float p, bool come)
        {
            p = Mathf.Clamp01(p);
            // How far up the walls are (come: rising; go: sinking once the roof is off), for Walls Up.
            s.up = come ? EaseOutCubic(p) : 1f - EaseInCubic(Mathf.InverseLerp(wallsWait, 1f, p));
            if (come)
            {
                if (comeStyle == WallMove.Rise)
                {
                    // Walls: straight up out of the floor (ease out, no overshoot: nothing pokes past its place). A
                    // floor part grows in as before.
                    float up = EaseOutCubic(p);
                    float grow = Mathf.Max(Tiny, EaseOutBack(p, overshoot));
                    foreach (var w in s.walls)
                    {
                        if (w.flat) Wall(w, 0f, grow, 0f);
                        else Rise(w, 1f - up);
                    }
                }
                else
                {
                    // Walls: unfold (ease out) and grow (back-out overshoot) over the whole come.
                    float up = EaseOutCubic(p);
                    float grow = Mathf.Max(Tiny, EaseOutBack(p, overshoot));
                    foreach (var w in s.walls) Wall(w, foldAngle * (1f - up), grow, 0f);
                }
                if (s.roof != null) Roof(s.roof, Mathf.InverseLerp(roofStarts, 1f, p), true);
            }
            else if (goStyle == WallMove.Rise)
            {
                // Walls: wait for the roof to lift, then sink straight down into the floor (ease in).
                float q = Mathf.InverseLerp(wallsWait, 1f, p);
                foreach (var w in s.walls) if (!w.flat) Rise(w, EaseInCubic(q));
                if (s.roof != null) Roof(s.roof, Mathf.InverseLerp(0f, roofLeaves, p), false);
            }
            else
            {
                // Walls: wait, hop up, then fold flat and shrink (back-in).
                float q = Mathf.InverseLerp(wallsWait, 1f, p);
                float down = EaseInCubic(q);
                float shrink = Mathf.Max(Tiny, 1f - EaseInBack(q, overshoot));
                float lift = hop * Mathf.Sin(Mathf.Clamp01(q * 2f) * Mathf.PI);
                foreach (var w in s.walls) if (!w.flat) Wall(w, foldAngle * down, shrink, lift);
                if (s.roof != null) Roof(s.roof, Mathf.InverseLerp(0f, roofLeaves, p), false);
            }
        }

        // A wall piece standing upright at full size, Down (0 = in place, 1 = its top just under the floor) lower.
        private static void Rise(Part w, float down)
        {
            if (w.t == null) return;
            w.t.localPosition = w.pos + Vector3.down * (w.drop * Mathf.Clamp01(down));
            w.t.localRotation = w.rot;
            w.t.localScale = w.scale;
        }

        // How high a part reaches above its own pivot (its foot), in the set's space: its meshes' tops (not a theme's
        // decoration on it).
        private static float TopAboveFoot(Transform part, Transform space)
        {
            float top = float.MinValue;
            foreach (var mf in part.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null || mf.GetComponentInParent<Game.Themes.ThemeDecor>(true) != null) continue;
                var b = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = new Vector3(i % 2 == 0 ? b.min.x : b.max.x, (i / 2) % 2 == 0 ? b.min.y : b.max.y, i / 4 == 0 ? b.min.z : b.max.z);
                    float y = space.InverseTransformPoint(mf.transform.TransformPoint(corner)).y;
                    if (y > top) top = y;
                }
            }
            if (top == float.MinValue) return 3f;
            return Mathf.Max(0.1f, top - part.localPosition.y);
        }

        // A wall piece folded outward about its foot (its pivot is the inner face's bottom edge; its local +Z faces the
        // room, so outward is a turn of the top towards -Z about the local X axis). It grows in height and thickness
        // only: the pieces of a side share that foot line, so they fold and grow as one wall (grown along their length,
        // each grew from its own end and they parted, then overlapped at the overshoot). A floor part ("Floor...": an
        // arm's floor that comes with its walls) only grows and shrinks. A part broken away in the game is skipped.
        private static void Wall(Part w, float angle, float size, float lift)
        {
            if (w.t == null) return;
            w.t.localPosition = w.pos + (w.flat ? Vector3.zero : Vector3.up * lift);
            w.t.localRotation = w.flat ? w.rot : w.rot * Quaternion.AngleAxis(-angle, Vector3.right);
            w.t.localScale = w.flat ? w.scale * size : new Vector3(w.scale.x, w.scale.y * size, w.scale.z * size);
        }

        // A kit piece's wallpaper UVs start the picture at its own pivot (u = -local x / Wallpaper Metres), so each piece
        // started it again. Shifting each piece by where its pivot stands along its side (in the set's space) makes the
        // picture run on across the joints of a side; the corners are covered by the posts.
        private void RunWallpaperOn(SetState s)
        {
            if (wallpaperMetres <= 0f || wallpapers == null || wallpapers.Length == 0) return;
            MaterialPropertyBlock block = null;
            foreach (var w in s.walls)
            {
                if (w.flat || w.t == null) continue;
                var r = w.t.GetComponent<Renderer>();
                if (r == null) continue;
                float along = Vector3.Dot(w.pos, w.rot * Vector3.right);
                var materials = r.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    var m = materials[i];
                    if (m == null || System.Array.IndexOf(wallpapers, m) < 0 || !m.HasProperty(BaseMapSt)) continue;
                    var st = m.GetVector(BaseMapSt);
                    block ??= new MaterialPropertyBlock();
                    r.GetPropertyBlock(block, i);
                    block.SetVector(BaseMapSt, new Vector4(st.x, st.y, st.z - along / wallpaperMetres * st.x, st.w));
                    r.SetPropertyBlock(block, i);
                }
            }
        }

        // The roof flying in (q 0 -> 1 = away -> landed) or off (q 0 -> 1 = on -> away), on an arc, turning.
        private void Roof(Part r, float q, bool coming)
        {
            if (r.t == null) return; // broken in the game (the playroom's ceiling falls in pieces at its fight)
            float k = coming ? EaseOutCubic(q) : EaseInCubic(q);
            float away = coming ? 1f - k : k;
            var arc = Vector3.up * (Mathf.Sin(away * Mathf.PI) * 1.5f);
            r.t.localPosition = r.pos + roofAway * away + arc;
            r.t.localRotation = r.rot * Quaternion.AngleAxis(roofSpin * away, Vector3.up);
            float size = coming ? Mathf.Max(Tiny, Mathf.Clamp01(q * 4f)) : Mathf.Max(Tiny, 1f - Mathf.Clamp01((q - 0.75f) * 4f));
            r.t.localScale = r.scale * size;
        }

        // Shows or hides a set's looks; keepFloors leaves its floor parts showing when it hides (they stay after a go).
        // Showing always shows them (user, 2026-11-24: the playroom arms' floors never showed, so the arms were a void).
        private static void Show(SetState s, bool on, bool keepFloors)
        {
            s.shown = on;
            foreach (var (r, was, floor) in s.renderers)
                if (r != null && !(keepFloors && floor && !on)) r.enabled = on && was;
        }

        // The walls' colliders on early (mostly up by then); the roof's and the NavMesh blocks wait for Block.
        private static void WallsSolid(SetState s)
        {
            var roof = s.set.roof;
            foreach (var (c, was) in s.colliders)
                if (c != null && was && (roof == null || !c.transform.IsChildOf(roof))) c.enabled = true;
        }

        private static void Block(SetState s, bool on)
        {
            foreach (var (c, was) in s.colliders) if (c != null) c.enabled = on && was;
            foreach (var (o, was) in s.obstacles) if (o != null) o.enabled = on && was;
        }

        private void Puff(Transform wall)
        {
            if (puff == null || wall == null) return;
            // The middle of the wall's foot.
            var r = wall.GetComponent<Renderer>();
            var at = r != null ? new Vector3(r.bounds.center.x, transform.position.y + 0.1f, r.bounds.center.z) : wall.position;
            var made = Instantiate(puff, at, Quaternion.identity);
            made.transform.localScale *= puffScale;
        }

        // ------------------------------------------------------------------------------------------------ the Connected Castle
        // (plan/game/429-Connected-Castle.md, 2026-12-31: its rooms stand from the start, side by side. Nothing else calls these.)

        /// <summary>
        /// It stands, but the player isn't to be in it yet: it doesn't count when the game asks where the room is (Behind Wall, Room
        /// Middle, In Room). Otherwise a pumpkin lost in the first room would come back in this one.
        /// </summary>
        public bool Waits { get; set; }

        /// <summary>The whole kit stands somewhere else now: where its walls are, seen from above, is looked up again.</summary>
        public void Moved()
        {
            foreach (var s in states.Values) s.plan = null;
        }

        /// <summary>The set stands at once, whole and solid: no wall comes.</summary>
        public void StandNow(string set)
        {
            if (!states.TryGetValue(set, out var s)) return;
            if (s.running != null) StopCoroutine(s.running);
            s.running = null;
            s.plan = null;
            Show(s, true, true);
            Pose(s, 1f, true);
            Block(s, true);
        }

        /// <summary>This piece stands in the other one's place in the set from now on, and comes and goes with it. The other goes out.</summary>
        public void SwapWall(string set, Transform old, Transform now)
        {
            if (!states.TryGetValue(set, out var s) || now == null) return;
            var part = new Part { t = now, pos = now.localPosition, rot = now.localRotation, scale = now.localScale };
            part.drop = TopAboveFoot(now, s.set.root) + riseMargin;
            int at = s.walls.FindIndex(w => w.t == old);
            if (at >= 0) s.walls[at] = part;
            else s.walls.Add(part);
            foreach (var r in now.GetComponentsInChildren<Renderer>(true)) s.renderers.Add((r, r.enabled, false));
            foreach (var c in now.GetComponentsInChildren<Collider>(true)) s.colliders.Add((c, c.enabled));
            foreach (var o in now.GetComponentsInChildren<NavMeshObstacle>(true)) s.obstacles.Add((o, o.enabled));
            if (old != null && old != now) old.gameObject.SetActive(false);
            s.plan = null;
            RunWallpaperOn(s);
        }

        /// <summary>A wall piece's place in its set is here from now on.</summary>
        public void MoveWall(string set, Transform wall, Vector3 to)
        {
            if (!states.TryGetValue(set, out var s)) return;
            foreach (var w in s.walls) if (w.t == wall) w.pos = to;
            wall.localPosition = to;
            s.plan = null;
            RunWallpaperOn(s);
        }

        private static float EaseOutCubic(float t) { t = Mathf.Clamp01(t); float u = 1f - t; return 1f - u * u * u; }
        private static float EaseInCubic(float t) { t = Mathf.Clamp01(t); return t * t * t; }

        private static float EaseOutBack(float t, float s)
        {
            t = Mathf.Clamp01(t) - 1f;
            return t * t * ((s + 1f) * t + s) + 1f;
        }

        private static float EaseInBack(float t, float s)
        {
            t = Mathf.Clamp01(t);
            return t * t * ((s + 1f) * t - s);
        }
    }
}
