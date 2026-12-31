using System;
using System.Collections;
using System.Collections.Generic;
using Game.Combat;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace Game.Enemies
{
    /// <summary>
    /// The bug merge (user, 2026-12-04: "When there are too many of something, like spiders or cockroach or bees, make
    /// them merge into 1 ... a giant green one"; 2026-12-05, after the first try made mini bosses, four of them out of 20
    /// spiders: "5~10 spiders can merge into 1 big fat spider with extra health"; numbers in Resources/Bug Merge). Once a
    /// second, for each kind (spiders, cockroaches, bees) with Min Alive or more about and no fat one of its kind about
    /// yet (Max Fat Alive), the biggest bunch of small and normal ones (Min Group to Max Group, all within Max Spread of
    /// their middle) stop what they're doing, scurry together (at least Keep Away from the player) and shrink into a green
    /// puff with a pop, and one big fat green bug of their kind comes out: a normal bug's bite and moves, slow, bigger the
    /// more went in, their health added up (what the player already took off them stays off) and their EXP added up. It
    /// joins every wave they were in and takes their place on any Flag When All Gone, so a stage waits for it as it did
    /// for them; it counts as one enemy. Bosses, giants, fat ones, a mini boss's minions (even after it dies), the white
    /// bug, tree spiders and a bug that's appearing, attacking, hit or clinging never merge, and nothing merges in a bonus
    /// round, a special stage, while a purple hole eats or while a mini boss is about (user, 2026-12-06: the minions it
    /// calls stay small; "Let they only merge when there is no miniboss there"). A bug killed on its way in drops out and
    /// dies as usual. Made by itself when the game starts, if Resources holds the settings.
    /// User 2026-12-17 ("the condition for bugs to merge is that the number of enemy that time reaches the limit"): with
    /// Only At Enemy Limit on (the default), a merge starts only while the enemies alive (EnemyLimit.AliveCount, every
    /// enemy) have reached the scene's Enemy Limit, one merge at a time; Min Alive is the old rule, used when it's off.
    /// </summary>
    public class BugMerge : MonoBehaviour
    {
        // The merging bugs bunch up this far from their middle (metres, at size 1), not all on one spot...
        private const float Bunch = 0.12f;
        // ...and shrink to this share of their size before the fat bug pops out.
        private const float ShrinkTo = 0.1f;
        // Fewer than this left at the end (the rest killed on the way): no fat bug, they carry on as they were.
        private const int FewestToMerge = 2;

        private sealed class Member
        {
            public SpiderBrain brain;
            public GameObject go;
            public Transform t;
            public NavMeshAgent agent;
            public bool agentWasOn;
            public EnemyHitDamage hits;
            public Animator animator;
            public float animatorSpeed;
            public Vector3 from;
            public Vector3 to;
            public Vector3 scale;
            public Quaternion facing;
            // A roach on its wings hops in: it never walks again.
            public bool hops;
            public bool gone;
        }

        private static BugMerge runner;

        /// <summary>How many fat bugs have come out of merges since the game started (for tests).</summary>
        public static int Count { get; private set; }

        /// <summary>A fat bug came out of a merge: the fat bug, and how many bugs went into it.</summary>
        public static event Action<GameObject, int> Merged;

        private readonly List<SpiderBrain> free = new();
        private readonly List<SpiderBrain> group = new();
        private readonly List<SpiderBrain> best = new();
        private readonly List<object> spawners = new();
        // Merges on their way (bugs scurrying in), by kind: their fat bug counts before it's out.
        private readonly Dictionary<string, int> merging = new();
        private float nextLook;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            runner = null;
            Count = 0;
            Merged = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void MakeRunner()
        {
            if (runner != null || BugMergeSettings.Settings == null) return;
            var go = new GameObject("Bug Merge");
            DontDestroyOnLoad(go);
            runner = go.AddComponent<BugMerge>();
        }

        private void Update()
        {
            var settings = BugMergeSettings.Settings;
            if (settings == null || !settings.On || settings.Kinds == null || Time.timeScale <= 0f || Time.time < nextLook) return;
            nextLook = Time.time + settings.CheckEvery;
            if (Game.Bonus.BonusRound.Running != null || Game.Leveling.PlayerLevel.InSpecialStage || Game.Rooms.PurpleHole.Busy ||
                MiniBossAbout()) return;
            // User 2026-12-17: only when the enemies alive have reached the Enemy Limit, and one merge at a time (the
            // count only drops once a merge is done, so a second one now would merge more than needed).
            if (settings.OnlyAtEnemyLimit && (EnemyLimit.AliveCount < EnemyLimit.Max || AnyMerging())) return;
            foreach (var kind in settings.Kinds)
            {
                if (kind != null && kind.fat != null && !string.IsNullOrEmpty(kind.kind)) Look(kind, settings);
            }
        }

        /// <summary>
        /// A mini boss is about: any Boss-size bug (the rooms' spider, cockroach and bee bosses and their chaos ones, the
        /// secret rooms' giants, the big slimes), or a pumpkin boss fighting (the rooftop's, gate 1's chaos one; 2026-12-07:
        /// its roar calls up to 8 bugs at once). Nothing merges then, so the minions it calls stay small.
        /// </summary>
        public static bool MiniBossAbout()
        {
            if (PumpkinBossBrain.AnyFighting) return true;
            foreach (var bug in SpiderBrain.All)
            {
                if (bug != null && bug.IsBoss) return true;
            }
            return false;
        }

        // Merges the biggest bunch of this kind, while there are still too many of it about and room for another fat one.
        private void Look(BugMergeSettings.Kind kind, BugMergeSettings settings)
        {
            free.Clear();
            int about = 0;
            merging.TryGetValue(kind.kind, out int fat);
            foreach (var bug in SpiderBrain.All)
            {
                if (bug == null || bug.KindTag != kind.kind) continue;
                about++;
                if (bug.IsMerged) fat++;
                else if (bug.CanMerge) free.Add(bug);
            }
            int most = settings.MaxFatAlive;
            bool atLimit = settings.OnlyAtEnemyLimit;
            while ((atLimit || about >= settings.MinAlive) && (most <= 0 || fat < most) && !(atLimit && AnyMerging()) &&
                   Biggest(settings))
            {
                var members = best.ToArray();
                foreach (var bug in members) free.Remove(bug);
                about -= members.Length - 1;
                fat++;
                StartCoroutine(Merge(members, kind, settings));
            }
        }

        // A merge is on its way (its bugs still gathering).
        private bool AnyMerging()
        {
            foreach (var n in merging.Values)
                if (n > 0) return true;
            return false;
        }

        // The biggest bunch among the free ones into Best: for each one, it and its nearest others, as many as Max Group
        // that all stand within Max Spread of their middle (and Max Rise up or down of it); the most of them, then the
        // tightest. False when no bunch has Min Group.
        private bool Biggest(BugMergeSettings settings)
        {
            int fewest = settings.MinGroup;
            int most = settings.MaxGroup;
            int bestCount = 0;
            float bestSpread = float.MaxValue;
            best.Clear();
            if (free.Count < fewest) return false;
            foreach (var seed in free)
            {
                var at = seed.transform.position;
                group.Clear();
                group.AddRange(free);
                group.Sort((a, b) => FlatDistance(a.transform.position, at).CompareTo(FlatDistance(b.transform.position, at)));
                for (int n = Mathf.Min(most, group.Count); n >= fewest && n >= bestCount; n--)
                {
                    float spread = Spread(n, settings.MaxRise);
                    if (spread > settings.MaxSpread) continue;
                    if (n > bestCount || spread < bestSpread)
                    {
                        bestCount = n;
                        bestSpread = spread;
                        best.Clear();
                        for (int i = 0; i < n; i++) best.Add(group[i]);
                    }
                    break;
                }
            }
            return bestCount >= fewest;
        }

        // How far the first N of Group stand from their middle, along the floor; MaxValue when one of them is more than
        // Max Rise above or below it.
        private float Spread(int n, float maxRise)
        {
            var middle = Vector3.zero;
            for (int i = 0; i < n; i++) middle += group[i].transform.position;
            middle /= n;
            float spread = 0f;
            for (int i = 0; i < n; i++)
            {
                var p = group[i].transform.position;
                if (Mathf.Abs(p.y - middle.y) > maxRise) return float.MaxValue;
                spread = Mathf.Max(spread, FlatDistance(p, middle));
            }
            return spread;
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x, dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        // Where they meet: their middle, but at least Keep Away from the player (a crowd round the player has its middle
        // at the player's feet), moved along the floor from their middle so it stays on their side of any wall or edge.
        private static Vector3 MeetingPoint(SpiderBrain[] bugs, BugMergeSettings settings)
        {
            var middle = Vector3.zero;
            foreach (var bug in bugs) middle += bug.transform.position;
            middle /= bugs.Length;
            var cam = Camera.main;
            if (cam == null || settings.KeepAway <= 0f) return middle;
            var head = cam.transform.position;
            var flat = middle - head;
            flat.y = 0f;
            if (flat.magnitude >= settings.KeepAway) return middle;
            if (flat.sqrMagnitude < 0.0001f)
            {
                flat = cam.transform.forward;
                flat.y = 0f;
                if (flat.sqrMagnitude < 0.0001f) flat = Vector3.forward;
            }
            var want = new Vector3(head.x, middle.y, head.z) + flat.normalized * settings.KeepAway;
            int agentType = bugs[0].TryGetComponent(out NavMeshAgent agent) ? agent.agentTypeID : 0;
            var filter = new NavMeshQueryFilter { agentTypeID = agentType, areaMask = NavMesh.AllAreas };
            if (!NavMesh.SamplePosition(middle, out var from, 1.5f, filter)) return want;
            // Stopped by an edge or a wall on the way: as far as the floor goes.
            return NavMesh.Raycast(from.position, want, out var hit, filter) ? hit.position : want;
        }

        private IEnumerator Merge(SpiderBrain[] bugs, BugMergeSettings.Kind kind, BugMergeSettings settings)
        {
            merging.TryGetValue(kind.kind, out int already);
            merging[kind.kind] = already + 1;
            try
            {
                var middle = MeetingPoint(bugs, settings);

                // They stop what they're doing (switched off: off the bug list too) and turn to run in.
                var members = new List<Member>(bugs.Length);
                foreach (var bug in bugs)
                {
                    var m = new Member { brain = bug, go = bug.gameObject, t = bug.transform };
                    m.from = m.t.position;
                    m.scale = m.t.localScale;
                    var away = m.from - middle;
                    away.y = 0f;
                    m.to = middle + (away.sqrMagnitude > 0.0001f ? away.normalized * (Bunch * Mathf.Max(0.3f, m.scale.y)) : Vector3.zero);
                    m.facing = away.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(-away) : m.t.rotation;
                    bug.TryGetComponent(out m.agent);
                    bug.TryGetComponent(out m.hits);
                    m.animator = bug.LookAnimator;
                    m.hops = bug.OnWings;
                    bug.enabled = false;
                    m.agentWasOn = m.agent != null && m.agent.enabled;
                    if (m.agentWasOn) m.agent.enabled = false;
                    if (m.animator != null)
                    {
                        m.animatorSpeed = m.animator.speed;
                        m.animator.speed = settings.RunAnimationSpeed;
                        string run = bug.LookRun;
                        if (!string.IsNullOrEmpty(run) && m.animator.runtimeAnimatorController != null &&
                            m.animator.HasState(0, Animator.StringToHash(run)))
                            m.animator.CrossFadeInFixedTime(run, 0.1f);
                    }
                    members.Add(m);
                }

                // They scurry in, shrinking at the end.
                float start = Time.time;
                float gather = settings.GatherSeconds;
                float shrinkFrom = gather - Mathf.Min(settings.ShrinkSeconds, gather);
                while (true)
                {
                    float since = Time.time - start;
                    float t = Mathf.Clamp01(since / gather);
                    float ease = t * t * (3f - 2f * t);
                    float shrink = since <= shrinkFrom
                        ? 1f
                        : Mathf.Lerp(1f, ShrinkTo, Mathf.Clamp01((since - shrinkFrom) / Mathf.Max(0.01f, gather - shrinkFrom)));
                    foreach (var m in members)
                    {
                        if (m.gone) continue;
                        if (m.go == null || !m.go.activeInHierarchy)
                        {
                            m.gone = true;
                            continue;
                        }
                        // Killed on the way: it drops out and dies as usual.
                        if (m.hits != null && m.hits.IsDead)
                        {
                            Release(m);
                            continue;
                        }
                        m.t.position = Vector3.Lerp(m.from, m.to, ease) + (m.hops ? Vector3.up * (0.3f * m.scale.y * Mathf.Abs(Mathf.Sin(t * Mathf.PI * 3f))) : Vector3.zero);
                        m.t.rotation = Quaternion.RotateTowards(m.t.rotation, m.facing, 720f * Time.deltaTime);
                        m.t.localScale = m.scale * shrink;
                    }
                    if (t >= 1f) break;
                    yield return null;
                }

                var left = new List<Member>(members.Count);
                foreach (var m in members)
                {
                    if (m.gone || m.go == null || !m.go.activeInHierarchy) continue;
                    if (m.hits != null && m.hits.IsDead) Release(m);
                    else left.Add(m);
                }
                if (left.Count == 0) yield break;
                // Too few left, a purple hole opened meanwhile (the stage is being cleaned) or a mini boss came: they carry
                // on as they were.
                if (left.Count < FewestToMerge || Game.Rooms.PurpleHole.Busy || MiniBossAbout())
                {
                    foreach (var m in left) Release(m);
                    yield break;
                }
                MakeFat(left, kind, settings);
            }
            finally
            {
                merging[kind.kind] = Mathf.Max(0, merging[kind.kind] - 1);
            }
        }

        // Back to what it was doing (killed on the way, or no fat bug after all): its size, legs and brain back.
        private static void Release(Member m)
        {
            m.gone = true;
            if (m.go == null) return;
            m.t.localScale = m.scale;
            if (m.animator != null) m.animator.speed = m.animatorSpeed;
            if (m.agentWasOn && m.agent != null) m.agent.enabled = true;
            if (m.brain != null) m.brain.enabled = true;
        }

        private void MakeFat(List<Member> left, BugMergeSettings.Kind kind, BugMergeSettings settings)
        {
            var at = Vector3.zero;
            var puffAt = Vector3.zero;
            float health = 0f;
            int exp = 0;
            foreach (var m in left)
            {
                at += m.t.position;
                var looks = m.brain.LookModels;
                puffAt += looks != null ? looks.position : m.t.position;
                health += m.brain.HealthNow;
                if (m.hits != null) exp += m.hits.Exp;
            }
            at /= left.Count;
            puffAt /= left.Count;
            float startHealth = health > 0f ? Mathf.Max(1f, Mathf.Round(health * settings.HealthTimes)) : 0f;
            // Bigger the more went in: the smallest of its size from Min Group, the biggest from Max Group.
            float sizeAt = settings.MaxGroup > settings.MinGroup
                ? Mathf.InverseLerp(settings.MinGroup, settings.MaxGroup, left.Count)
                : 1f;

            // On floor it can walk, facing the player.
            var prefab = kind.fat;
            int agentType = prefab.TryGetComponent(out NavMeshAgent prefabAgent) ? prefabAgent.agentTypeID : 0;
            var filter = new NavMeshQueryFilter { agentTypeID = agentType, areaMask = NavMesh.AllAreas };
            if (NavMesh.SamplePosition(at, out var floor, 2f, filter)) at = floor.position;
            var toPlayer = (Camera.main != null ? Camera.main.transform.position : at + Vector3.forward) - at;
            toPlayer.y = 0f;
            var turn = toPlayer.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(toPlayer) : Quaternion.identity;

            var fat = Instantiate(prefab, at, turn, left[0].t.parent);
            if (fat.TryGetComponent(out SpiderBrain brain))
            {
                brain.MadeByMerge(startHealth, sizeAt);
                // All of them the later rooms' roaches: so is the fat one (Adventure Roaches, user 2026-12-24).
                bool roaches = true, trickDone = false;
                foreach (var m in left)
                {
                    roaches &= m.brain.IsAdventureRoach;
                    trickDone |= m.brain.TrickDone;
                }
                if (roaches) AdventureRoaches.GiveFatRole(brain, prefab, trickDone);
            }
            if (fat.TryGetComponent(out EnemyHitDamage fatHits))
            {
                if (settings.AddUpExp && exp > 0) fatHits.Exp = exp;
                // Tougher than the bugs it's made of (user 2026-12-15: "x2 the toughness").
                fatHits.Toughness *= settings.ToughnessTimes;
            }
            // It takes their place in what waits for them: their waves, a Flag When All Gone.
            foreach (var m in left)
            {
                EnemyWave.SpawnersOf(m.go, spawners);
                foreach (var spawner in spawners) EnemyWave.Add(spawner, fat);
                FlagWhenAllGone.Replace(m.go, fat);
            }
            spawners.Clear();
            foreach (var m in left)
            {
                m.gone = true;
                Destroy(m.go);
            }

            if (settings.Puff != null) EffectPool.Play(settings.Puff, puffAt, settings.PuffSize, 2f);
            PlayAt(settings, puffAt);
            Count++;
            Debug.Log($"[Bug Merge] {left.Count} {kind.kind} bugs merged into {fat.name}: health {startHealth}, toughness {(fatHits != null ? fatHits.Toughness : 0f):0.##}, EXP {exp}, size {sizeAt:0.##} of its range");
            Merged?.Invoke(fat, left.Count);
        }

        private static void PlayAt(BugMergeSettings settings, Vector3 at)
        {
            var clip = settings.Sound;
            if (clip == null || settings.Volume <= 0f) return;
            var go = new GameObject("Bug Merge Sound");
            go.transform.position = at;
            var source = go.AddComponent<AudioSource>();
            source.clip = clip;
            source.volume = settings.Volume;
            source.pitch = Random.Range(settings.Pitch.x, Mathf.Max(settings.Pitch.x, settings.Pitch.y));
            source.spatialBlend = 1f;
            source.minDistance = 1.5f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.maxDistance = 25f;
            source.dopplerLevel = 0f;
            source.Play();
            Destroy(go, clip.length / Mathf.Max(0.1f, source.pitch) + 0.1f);
        }
    }
}
