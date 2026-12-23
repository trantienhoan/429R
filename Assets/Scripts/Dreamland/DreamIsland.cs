using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;

namespace Game.Dreamland
{
    /// <summary>A station that can put itself back as it was, without taking anything out of a hand.</summary>
    public interface IDreamRestore
    {
        void Restore();
    }

    /// <summary>
    /// The island while the player is there: its shape (a round top and the pier), where they arrive, putting them back gently
    /// when they get off its floor (no damage), the cap on awake toys, and the restore of everything. On the island prefab's
    /// root; Dream Session makes it for a visit and takes it away after.
    /// </summary>
    [DisallowMultipleComponent]
    public class DreamIsland : MonoBehaviour
    {
        [Header("Shape")]
        [Tooltip("The walkable top's radius, in metres (the plan: a 28 m island).")]
        [Min(2f)] public float radius = 13.2f;
        [Tooltip("The pier's middle line, from the island to its end over the clouds.")]
        public Transform pierFrom, pierTo;
        [Min(0.2f)] public float pierHalfWidth = 1.1f;
        [SerializeField] private Transform arrival;

        [Header("Put back")]
        [Tooltip("The head may be this far out over the edge (leaning, a real step), in metres.")]
        [Min(0f)] public float leanOut = 1.2f;
        [Min(0.05f)] public float backFade = 0.3f;

        [Header("The player eats too (it's only fun: no health)")]
        [Min(0f)] public float mouthReach = 0.17f;
        public AudioClip[] eatSounds = System.Array.Empty<AudioClip>();

        public static DreamIsland Current { get; private set; }

        private readonly List<DreamBlock> blocks = new();
        private DreamSession session;
        private XROrigin origin;
        private DreamSettings settings;
        private Vector3 safeSpot;
        private float nextSafe, nextCap, backAt = -1f;
        private int toyLook;

        public Transform Arrival { get => arrival != null ? arrival : transform; set => arrival = value; }
        public float FloorY => transform.position.y;
        public DreamSession Session => session;
        public XROrigin Origin => origin;
        public int PutBacks { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        private void Awake()
        {
            Current = this;
            settings = DreamSettings.Instance;
            GetComponentsInChildren(true, blocks);
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        internal void Open(DreamSession by, XROrigin rig)
        {
            session = by;
            origin = rig;
            safeSpot = Arrival.position;
        }

        /// <summary>The visit is over: nothing of the island runs on.</summary>
        internal void Close() => session = null;

        private void Update()
        {
            if (session == null || Time.timeScale <= 0f) return;
            WatchPlayer();
            WatchMouth();
            // A few toys a frame: is any lost? (One may leave the list while it's looked at.)
            var toys = DreamToy.All;
            for (int n = Mathf.Min(6, toys.Count); n > 0 && toys.Count > 0; n--)
            {
                toyLook = (toyLook + 1) % toys.Count;
                toys[toyLook].Look(FloorY, transform.position, radius + 45f);
            }
            if (Time.time < nextCap) return;
            nextCap = Time.time + 0.5f;
            CapAwake();
            RankFriends();
        }

        // ------------------------------------------------------------------------------------------------ the player

        private void WatchPlayer()
        {
            var head = DreamHands.Head;
            if (head == null || origin == null || session.Now != DreamSession.Phase.Visiting) return;
            if (backAt >= 0f)
            {
                if (Time.unscaledTime < backAt) return;
                backAt = -1f;
                DreamTravel.Place(origin, safeSpot, null);
                PutBacks++;
                var there = Game.Locomotion.HeadsetFade.Find();
                if (there != null) there.FadeIn(backFade * 2f);
                return;
            }
            float feet = origin.transform.position.y;
            var under = new Vector3(head.position.x, FloorY, head.position.z);
            if (feet < FloorY - settings.recoverBelow || !On(under, -leanOut))
            {
                // Off its edge: back where they last stood, softly. No damage, no throw.
                backAt = Time.unscaledTime + backFade + 0.05f;
                var fade = Game.Locomotion.HeadsetFade.Find();
                if (fade != null) fade.FadeOut(backFade);
                return;
            }
            if (Time.time < nextSafe) return;
            nextSafe = Time.time + 0.25f;
            if (Mathf.Abs(feet - FloorY) < 0.15f && On(under, 0.35f)) safeSpot = under;
        }

        /// <summary>Whether a point is over the island's floor or pier, at least Inside metres from the edge.</summary>
        public bool On(Vector3 at, float inside = 0f)
        {
            if (DreamHands.Flat(at, transform.position) <= radius - inside) return true;
            if (pierFrom == null || pierTo == null) return false;
            var way = pierTo.position - pierFrom.position;
            way.y = 0f;
            float length = way.magnitude;
            if (length < 0.01f) return false;
            way /= length;
            var from = at - pierFrom.position;
            float along = from.x * way.x + from.z * way.z, across = from.x * way.z - from.z * way.x;
            return along >= -1f && along <= length - inside && Mathf.Abs(across) <= pierHalfWidth - inside;
        }

        // ------------------------------------------------------------------------------------------------ the friends' floor

        /// <summary>The way on from At towards Dir that passes the blocks.</summary>
        public Vector3 Around(Vector3 at, Vector3 dir, float size)
        {
            for (int i = 0; i < blocks.Count; i++)
            {
                var b = blocks[i];
                if (!b.isActiveAndEnabled) continue;
                var to = b.transform.position - at;
                to.y = 0f;
                float d = to.magnitude, clear = b.radius + size + 0.1f;
                if (d > clear + 0.6f || d < 0.001f) continue;
                to /= d;
                float into = Vector3.Dot(dir, to);
                if (into <= 0f) continue;
                // Near it and heading in: the part that goes in turns along its side.
                float turn = Mathf.Clamp01((clear + 0.6f - d) / 0.6f);
                var side = new Vector3(to.z, 0f, -to.x);
                if (Vector3.Dot(side, dir) < 0f) side = -side;
                dir = (dir - to * (into * turn) + side * (into * turn)).normalized;
            }
            return dir;
        }

        /// <summary>The nearest point where a friend may stand: on the round top, out of the blocks.</summary>
        public Vector3 KeepOn(Vector3 at, float size)
        {
            for (int i = 0; i < blocks.Count; i++)
            {
                var b = blocks[i];
                if (!b.isActiveAndEnabled) continue;
                var p = b.transform.position;
                float x = at.x - p.x, z = at.z - p.z;
                float d = Mathf.Sqrt(x * x + z * z), clear = b.radius + size;
                if (d >= clear || d < 0.001f) continue;
                at.x = p.x + x / d * clear;
                at.z = p.z + z / d * clear;
            }
            var mid = transform.position;
            float cx = at.x - mid.x, cz = at.z - mid.z;
            float far = Mathf.Sqrt(cx * cx + cz * cz), most = radius - size - 0.3f;
            if (far > most)
            {
                // On the pier: kept on its planks.
                if (pierFrom != null && pierTo != null && cz > pierFrom.position.z - mid.z - 1f && NearPier(at, 0.4f))
                {
                    float half = Mathf.Max(0.1f, PierHalf - size - 0.1f);
                    at.x = Mathf.Clamp(at.x, pierFrom.position.x - half, pierFrom.position.x + half);
                    at.z = Mathf.Min(at.z, pierTo.position.z - size - 0.15f);
                    return at;
                }
                at.x = mid.x + cx / far * most;
                at.z = mid.z + cz / far * most;
            }
            return at;
        }

        private const float PierHalf = 1.35f;

        /// <summary>Over the pier, or no further than More beside it?</summary>
        public bool NearPier(Vector3 at, float more) =>
            pierFrom != null && pierTo != null && Mathf.Abs(at.x - pierFrom.position.x) < PierHalf + more && at.z > pierFrom.position.z - 1f && at.z < pierTo.position.z + more;

        // ------------------------------------------------------------------------------------------------ the toys

        private static bool Awake(DreamToy t) => !t.IsHeld && !t.Body.isKinematic && !t.IsStill && !t.Body.IsSleeping();

        // Over the cap: the ones let go the longest ago lie down to sleep (they wake when touched).
        private void CapAwake()
        {
            var toys = DreamToy.All;
            for (int over = AwakeToys - settings.awakeProps; over > 0; over--)
            {
                DreamToy old = null;
                for (int i = 0; i < toys.Count; i++)
                {
                    var t = toys[i];
                    // One in the air isn't stopped there.
                    if (!Awake(t) || t.Body.linearVelocity.sqrMagnitude > 0.25f) continue;
                    if (old == null || t.FreeSince < old.FreeSince) old = t;
                }
                if (old == null) return;
                old.Body.Sleep();
            }
        }

        public int AwakeToys
        {
            get
            {
                int n = 0;
                var toys = DreamToy.All;
                for (int i = 0; i < toys.Count; i++) if (Awake(toys[i])) n++;
                return n;
            }
        }

        public int Eaten { get; private set; }

        // Something eatable held to the player's own mouth.
        private void WatchMouth()
        {
            var head = DreamHands.Head;
            if (head == null || mouthReach <= 0f) return;
            var mouth = head.position + head.up * -0.08f + head.forward * 0.06f;
            var foods = DreamFood.All;
            for (int i = 0; i < foods.Count; i++)
            {
                if (foods[i].Toy == null || !foods[i].Toy.IsHeld || (foods[i].Middle - mouth).sqrMagnitude > mouthReach * mouthReach) continue;
                Eaten++;
                DreamSound.Play(eatSounds, mouth, 0.5f, new Vector2(0.9f, 1.05f));
                foods[i].Use();
                return;
            }
        }

        // The nearest few friends are active (those in a race or a game first); the rest doze where they are.
        private void RankFriends()
        {
            var head = DreamHands.Head;
            var all = DreamFriend.All;
            if (head == null) return;
            for (int i = 0; i < all.Count; i++)
            {
                int before = 0;
                float mine = Rank(all[i], head.position);
                for (int k = 0; k < all.Count; k++)
                    if (k != i && (Rank(all[k], head.position) < mine || (k < i && Mathf.Approximately(Rank(all[k], head.position), mine)))) before++;
                all[i].Active = before < settings.activeFriends;
            }
        }

        private static float Rank(DreamFriend f, Vector3 head) => f.Busy || f.Called ? -1f : DreamHands.Flat(f.transform.position, head);

        /// <summary>Every supply and station tidy again; nothing that's held.</summary>
        public void RestoreAll()
        {
            foreach (var s in GetComponentsInChildren<IDreamRestore>()) s.Restore();
        }
    }
}
