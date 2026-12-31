using System.Collections.Generic;
using Game.Bonus;
using Game.Combat;
using Game.Enemies;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Game.Adventure
{
    /// <summary>
    /// The run's magic candies at work (docs/429-Adventure-and-Gates.md P2): six small powers, kept in Adventure Run (gone with
    /// the run or a game over), apart from the level's stats and the timed Player Buffs. Either hand sets them off.
    ///   chain   the player's hit jumps on to one bug near it, with a share of what it took off (once: a jump never jumps on;
    ///           a short rest between two)
    ///   freeze  the third quick hit on the same bug freezes it a moment (not bosses; each bug rests before the next)
    ///   push    ordinary bugs fly further (along the floor, never past Push Most; not while frozen)
    ///   bubble  one hit on the player (what a guard let through) does nothing, then it grows back
    ///   magnet  loose candies near the player fly to the mouth
    ///   heal    candies heal more, up to max health
    /// Taken again (Ranks: a trial, off), a candy is a rank higher, up to 3 (GPT's brief of 2026-12-30):
    ///   chain   more of the hit, on two, then three different bugs      freeze  two hits are enough; then the ice breaks once for more
    ///   push    a shoved bug hurts the first it runs into; then all by it   bubble  back sooner; then small bugs fly back as it pops
    ///   magnet  pulls from further; now and then from the whole room     heal    twice as much; then what's too much is a small shield
    /// All of them sleep in the special stages, the bonus rounds and Free Play: there every player has the same hands.
    /// </summary>
    public class RunPowers : MonoBehaviour
    {
        public const string Chain = "chain", Freeze = "freeze", Push = "push", Bubble = "bubble", Magnet = "magnet", Heal = "heal";
        public static readonly string[] All = { Chain, Freeze, Push, Bubble, Magnet, Heal };

        /// <summary>It's for hitting (the others help the player).</summary>
        public static bool IsAttack(string id) => id is Chain or Freeze or Push;

        private static RunPowers instance;

        /// <summary>How often each went off this run (tests, and tuning).</summary>
        public static readonly Dictionary<string, int> Used = new();

        // A bug's quick hits. Frozen Until: it can't be shoved. Next Freeze At: from then its hits count towards a freeze again.
        // Cracks: the next hit breaks its ice (rank 3), once a freeze.
        private class Struck { public int hits, stroke; public float last = -9f, frozenUntil, nextFreezeAt; public bool cracks; }

        // A shoved bug on its way: the first one it runs into takes this much (Big Shove, rank 2 and 3).
        private class Shoved { public EnemyHitDamage bug; public Vector3 was, way; public float damage, until; public bool burst; }

        // Two hits on a bug this close together are one swing's (its second flying fist, its blast, its knock-out).
        private const float SameSwing = 0.1f;

        private readonly Dictionary<EnemyHitDamage, Struck> struck = new();
        private readonly List<EnemyHitDamage> goneBugs = new();
        // The candies on their way to the mouth, and until when each may take; the ones that didn't make it rest a moment.
        private readonly Dictionary<Rigidbody, float> pulled = new();
        private readonly Dictionary<Rigidbody, float> missed = new();
        private readonly List<Rigidbody> done = new();
        private static readonly Collider[] near = new Collider[48];

        private readonly List<Shoved> shoves = new();
        // The bugs near something, the nearest first (Near).
        private readonly List<(float far, EnemyHitDamage bug)> close = new();
        private static readonly System.Comparison<(float far, EnemyHitDamage bug)> Nearer = (a, b) => a.far.CompareTo(b.far);

        private AdventureSettings.Powers set;
        private readonly List<LineRenderer> bolts = new();
        private float boltUntil, nextChain, bubbleAt, nextLook, nextPulse, pulseUntil;
        // Sweet Heart's small shield, and how long it lasts.
        private float sweet, sweetUntil;
        private bool busy, bubbleUp;
        private Transform bubbleLook;
        private float handsUntil;
        private readonly List<ModelLook> handLooks = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            Used.Clear();
        }

        /// <summary>Makes the one that works them (Adventure Flow).</summary>
        public static void Begin(GameObject on)
        {
            if (instance == null && AdventureSettings.I.powers.on) instance = on.AddComponent<RunPowers>();
        }

        /// <summary>Not in the special stages, the bonus rounds and Free Play.</summary>
        public static bool Asleep => Practice.On || Game.Leveling.PlayerLevel.InSpecialStage;

        /// <summary>This run has it and it's awake.</summary>
        public static bool Has(string id) => instance != null && AdventureRun.HasPower(id) && !Asleep;

        /// <summary>The rank that counts now: 0 (the run hasn't got it), 1, and 2 or 3 only while Ranks is on.</summary>
        public static int RankOf(string id)
        {
            var set = AdventureSettings.I != null ? AdventureSettings.I.powers : null;
            return set == null ? 0 : Mathf.Min(AdventureRun.RankOf(id), Most(set, id));
        }

        private static int Most(AdventureSettings.Powers set, string id) => set.ranks && set.Find(id) is { } p ? Mathf.Clamp(p.mostRank, 1, AdventureRun.MostRank) : 1;

        /// <summary>The run can take this one: it hasn't got it, or it can go a rank higher.</summary>
        public static bool CanTake(string id)
        {
            var set = AdventureSettings.I != null ? AdventureSettings.I.powers : null;
            return set != null && set.on && set.Find(id) is { on: true } && AdventureRun.RankOf(id) < Most(set, id);
        }

        /// <summary>The one way a magic candy comes into the run: a new one, or a rank more. False: it can't, and nothing changed.</summary>
        public static bool Give(string id)
        {
            if (!CanTake(id)) return false;
            return AdventureRun.HasPower(id) ? AdventureRun.RaisePower(id, Most(AdventureSettings.I.powers, id)) : AdventureRun.AddPower(id);
        }

        /// <summary>For tests: what's left of Sweet Heart's shield.</summary>
        public static float Sweet => instance != null && Time.time < instance.sweetUntil ? instance.sweet : 0f;

        private static void Note(string id)
        {
            Used.TryGetValue(id, out int n);
            Used[id] = n + 1;
        }

        private void Awake() => set = AdventureSettings.I.powers;

        private void OnEnable()
        {
            EnemyHitDamage.AnyHit += OnAnyHit;
            AdventureRun.Reloaded += Again;
            AdventureRun.PowerAdded += Added;
            AdventureRun.PowerRaised += Raised;
        }

        private void OnDisable()
        {
            EnemyHitDamage.AnyHit -= OnAnyHit;
            AdventureRun.Reloaded -= Again;
            AdventureRun.PowerAdded -= Added;
            AdventureRun.PowerRaised -= Raised;
            LetGoAll();
            if (instance == this) instance = null;
        }

        // Another run, or the save was read: nothing half done stays, and the Bubble starts full (a resume too: how long it
        // still had to grow isn't in the save).
        private void Again()
        {
            struck.Clear();
            shoves.Clear();
            sweet = 0f;
            LetGoAll();
            bubbleAt = Time.time;
            bubbleUp = AdventureRun.HasPower(Bubble);
        }

        // A magic candy was taken: a new Bubble is there at once. Any other candy leaves the Bubble's rest and the bugs'
        // hits as they are.
        private void Added(string id)
        {
            if (id != Bubble) return;
            bubbleAt = Time.time;
            bubbleUp = true;
        }

        // A rank more never fills a Bubble that's resting; it's only back as soon as the new rank says.
        private void Raised(string id)
        {
            if (id == Bubble && !bubbleUp) bubbleAt = Mathf.Min(bubbleAt, Time.time + BubbleRest);
        }

        private float BubbleRest => RankOf(Bubble) >= 2 ? set.bubbleRest2 : set.bubbleRest;

        // ------------------------------------------------------------------------------------------------ hits

        private void OnAnyHit(EnemyHitDamage enemy, HitResult hit)
        {
            if (busy || enemy == null || !enemy.LastHitByPlayer || enemy.IsFurniture || AdventureRun.Powers.Count == 0 || Asleep) return;
            enemy.TryGetComponent(out SpiderBrain bug);
            if (bug == null || bug.IsBoss) { if (AdventureRun.HasPower(Chain)) Jump(enemy, hit.Damage); return; }
            if (AdventureRun.HasPower(Freeze))
            {
                Crack(enemy, hit);
                Chill(enemy, bug);
            }
            if (AdventureRun.HasPower(Push) && !enemy.IsDead) Shove(enemy, bug, hit);
            if (AdventureRun.HasPower(Chain)) Jump(enemy, hit.Damage);
        }

        /// <summary>What a zap takes off after a hit this hard (whole points, rounded up, at least 1; nothing after no damage).</summary>
        public static float ZapDamage(float damage, int percent)
        {
            if (damage <= 0f) return 0f;
            if (percent <= 0) return 1f;
            float whole = Mathf.Round(damage);
            float zap = Mathf.Abs(damage - whole) < 0.001f && whole < 1e9f ? ((long)whole * percent + 99L) / 100L : Mathf.Ceil(damage * percent / 100f);
            return Mathf.Max(1f, zap);
        }

        // The bugs within reach of a point, but not this one: the nearest first (in Close).
        private void Near(Vector3 at, float reach, EnemyHitDamage not)
        {
            close.Clear();
            foreach (var other in SpiderBrain.All)
            {
                if (other == null || (not != null && other.gameObject == not.gameObject) || !other.TryGetComponent(out EnemyHitDamage e) || e.IsDead || e.IsFurniture) continue;
                float far = (e.BodyCenter - at).sqrMagnitude;
                if (far < reach * reach) close.Add((far, e));
            }
            close.Sort(Nearer);
        }

        // What a magic candy does to a bug by itself: it hurts, but throws nobody and sets off nothing more. (A blast is divided by
        // the Toughness, so it's in here once; the hit's bonuses are in its damage already.) False: nothing can hurt it just now.
        private bool Hurt(EnemyHitDamage bug, float damage, bool zap = false)
        {
            busy = true;
            EnemyHitDamage.SecondaryHit = true;
            EnemyHitDamage.ZapHit = zap;
            float far = bug.KnockBackDistance;
            bug.KnockBackDistance = 0f;
            try { return bug.TakeBlast(damage * Mathf.Max(0.1f, bug.Toughness), bug.BodyCenter, 0f, true, true); }
            finally
            {
                busy = false;
                EnemyHitDamage.SecondaryHit = EnemyHitDamage.ZapHit = false;
                if (bug != null) bug.KnockBackDistance = far;
            }
        }

        // On to the nearest other bug it can reach (rank 2: two of them, rank 3: three, each once and all with the same).
        private void Jump(EnemyHitDamage from, float damage)
        {
            if (damage <= 0f || Time.time < nextChain) return;
            int rank = RankOf(Chain), most = rank >= 3 ? set.chainBugs3 : rank == 2 ? set.chainBugs2 : 1, n = 0;
            float zap = ZapDamage(damage, rank >= 3 ? set.chainPercent3 : rank == 2 ? set.chainPercent2 : set.chainPercent);
            var at = from.BodyCenter;
            Near(at, set.chainReach, from);
            for (int i = 0; i < close.Count && i < most; i++)
            {
                var bug = close[i].bug;
                if (bug == null || bug.IsDead) continue;
                var to = bug.BodyCenter;
                // (Nothing can hurt it just now: the zap isn't used up.)
                if (!Hurt(bug, zap, true)) continue;
                Bolt(n++, at, to);
                if (set.chainSpark != null) EffectPool.Play(set.chainSpark, to, 0.5f);
                if (n == 1) TrialSound.Play(set.chainSound, to, 0.5f, Random.Range(0.95f, 1.15f));
            }
            // No more bugs in reach: a chase head standing there takes what's left of it (never instead of a bug, and it sets
            // nothing more off).
            for (int i = 0; i < ChaseHead.All.Count && n < most; i++)
            {
                var head = ChaseHead.All[i];
                if (head == null || head.IsDefeated || head.DistanceTo(at, out var to) > set.chainReach || !head.TakeSkill(zap)) continue;
                Bolt(n++, at, to);
                if (set.chainSpark != null) EffectPool.Play(set.chainSpark, to, 0.5f);
                if (n == 1) TrialSound.Play(set.chainSound, to, 0.5f, Random.Range(0.95f, 1.15f));
            }
            if (n == 0) return;
            nextChain = Time.time + set.chainRest;
            Note(Chain);
        }

        private void Bolt(int which, Vector3 a, Vector3 b)
        {
            if (set.chainLine == null) return;
            while (bolts.Count <= which) bolts.Add(null);
            var bolt = bolts[which];
            if (bolt == null)
            {
                bolts[which] = bolt = new GameObject("Chain Bolt").AddComponent<LineRenderer>();
                bolt.transform.SetParent(transform, false);
                bolt.sharedMaterial = set.chainLine;
                bolt.widthMultiplier = 0.045f;
                bolt.positionCount = 7;
                bolt.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                bolt.startColor = bolt.endColor = new Color(0.65f, 0.95f, 1f);
            }
            for (int i = 0; i < 7; i++)
                bolt.SetPosition(i, Vector3.Lerp(a, b, i / 6f) + (i > 0 && i < 6 ? Random.insideUnitSphere * 0.1f : Vector3.zero));
            bolt.enabled = true;
            boltUntil = Time.time + 0.14f;
        }

        private void Chill(EnemyHitDamage enemy, SpiderBrain bug)
        {
            if (enemy.IsDead) { struck.Remove(enemy); return; }
            if (!struck.TryGetValue(enemy, out var s)) struck[enemy] = s = new Struck();
            if (Time.time < s.nextFreezeAt) return;
            // One swing is one hit.
            int stroke = enemy.LastHitSource == EnemyHitDamage.HitSource.Fist ? Fist.StrokeOf(enemy.LastHitBody) : 0;
            if (Time.time - s.last < SameSwing || (stroke != 0 && stroke == s.stroke)) return;
            s.stroke = stroke;
            s.hits = Time.time - s.last <= set.freezeWithin ? s.hits + 1 : 1;
            s.last = Time.time;
            if (s.hits < (RankOf(Freeze) >= 2 ? Mathf.Min(set.freezeHits2, set.freezeHits) : set.freezeHits))
            {
                // Frost on it, more with each hit.
                if (set.freezePuff != null) EffectPool.Play(set.freezePuff, enemy.BodyCenter, 0.2f + 0.15f * s.hits);
                return;
            }
            s.hits = 0;
            if (!bug.TryStun(set.freezeSeconds)) return;
            // A mini boss's Stun Cap holds the freeze to it.
            float seconds = Mathf.Min(set.freezeSeconds, Mathf.Max(0.05f, bug.StunEndBy - Time.time));
            Note(Freeze);
            if (!enemy.TryGetComponent(out HitFreeze ice)) ice = enemy.gameObject.AddComponent<HitFreeze>();
            ice.Freeze(seconds, 0f, true);
            // The freeze as it really runs, and the rest from when it's over.
            s.frozenUntil = ice.FrozenUntil > Time.time ? ice.FrozenUntil : Time.time + seconds;
            s.nextFreezeAt = s.frozenUntil + set.freezeRest;
            s.cracks = RankOf(Freeze) >= 3;
            if (!enemy.TryGetComponent(out Knockback hold)) hold = enemy.gameObject.AddComponent<Knockback>();
            // Held for the whole freeze: a knock-back from a hit meanwhile waits for its end too (Knockback).
            hold.Push(enemy.transform.position + Vector3.forward, 0f, 0.05f, 0f, 0f);
            hold.Hold(s.frozenUntil);
            hold.FitWithin(bug.StunEndBy);
            if (set.freezePuff != null) EffectPool.Play(set.freezePuff, enemy.BodyCenter, 0.7f);
            TrialSound.Play(set.freezeSound, enemy.BodyCenter, 0.6f, 1.3f);
        }

        // Rank 3: the next hit of a hand or a weapon on a frozen bug breaks its ice, once, for a share more. It stays stunned as
        // long as it would have, and no longer. (Not the swing that froze it.)
        private void Crack(EnemyHitDamage enemy, HitResult hit)
        {
            if (hit.Damage <= 0f || enemy.IsDead || !struck.TryGetValue(enemy, out var s) || !s.cracks || Time.time >= s.frozenUntil) return;
            if (enemy.LastHitSource is EnemyHitDamage.HitSource.Blast or EnemyHitDamage.HitSource.FairyBeam) return;
            int stroke = enemy.LastHitSource == EnemyHitDamage.HitSource.Fist ? Fist.StrokeOf(enemy.LastHitBody) : 0;
            if (Time.time - s.last < SameSwing || (stroke != 0 && stroke == s.stroke)) return;
            s.cracks = false;
            var at = enemy.BodyCenter;
            if (!Hurt(enemy, ZapDamage(hit.Damage, set.icePercent))) return;
            Note("ice");
            if (set.freezePuff != null) EffectPool.Play(set.freezePuff, at, 0.9f);
            TrialSound.Play(set.freezeSound, at, 0.7f, 0.8f);
        }

        // Further along the floor (the Nav Mesh stops it at walls and edges). Not while it's frozen; and a hit that throws it
        // further by itself (a hard flying jab, a smash) stays as it is, as does a longer stand after it.
        private void Shove(EnemyHitDamage enemy, SpiderBrain bug, HitResult hit)
        {
            if (hit.Damage <= 0f || Camera.main == null) return;
            if (struck.TryGetValue(enemy, out var s) && Time.time < s.frozenUntil) return;
            float far = Mathf.Min(set.pushMost, enemy.KnockBackDistance * set.pushTimes);
            if (!enemy.TryGetComponent(out Knockback back)) back = enemy.gameObject.AddComponent<Knockback>();
            if (back.DistanceLeft < far && bug.TryStun(0.35f))
            {
                Note(Push);
                back.Push(Camera.main.transform.position, far, 0.35f, 0.12f, Mathf.Max(0.25f, back.StandLeft));
                back.FitWithin(bug.StunEndBy);
            }
            int rank = RankOf(Push);
            if (rank < 2 || back.DistanceLeft < 0.3f) return;
            // On its way now, also when the hit threw it that far by itself: the first one it meets.
            var way = Vector3.ProjectOnPlane(enemy.BodyCenter - Camera.main.transform.position, Vector3.up).normalized;
            shoves.RemoveAll(x => x.bug == enemy);
            shoves.Add(new Shoved { bug = enemy, was = enemy.BodyCenter, way = way, damage = ZapDamage(hit.Damage, set.bumpPercent), until = back.EndsAt, burst = rank >= 3 });
        }

        // A shoved bug against another: once a shove, and each of the others takes one hit of it at most.
        private void Bumps()
        {
            for (int i = shoves.Count - 1; i >= 0; i--)
            {
                var s = shoves[i];
                if (s.bug == null || !s.bug.isActiveAndEnabled || Time.time > s.until || !s.bug.TryGetComponent(out Knockback back) || !back.IsKnockedBack) { shoves.RemoveAt(i); continue; }
                // (It starts at some 20 m a second: the whole way it went since the last frame counts.)
                var at = s.bug.BodyCenter;
                var went = Vector3.ProjectOnPlane(at - s.was, Vector3.up);
                Near(at, 2.5f + went.magnitude, s.bug);
                EnemyHitDamage met = null;
                float first = 2f;
                foreach (var (_, other) in close)
                {
                    var to = Vector3.ProjectOnPlane(other.BodyCenter - s.was, Vector3.up);
                    if (Vector3.Dot(to, s.way) <= 0f) continue;
                    float along = went.sqrMagnitude > 1e-6f ? Mathf.Clamp01(Vector3.Dot(to, went) / went.sqrMagnitude) : 0f;
                    if (along >= first || (to - went * along).magnitude > Wide(s.bug) + Wide(other)) continue;
                    first = along;
                    met = other;
                }
                s.was = at;
                if (met == null) continue;
                shoves.RemoveAt(i);
                var spot = met.BodyCenter;
                Note("bump");
                if (Hurt(met, s.damage) && set.freezePuff != null) EffectPool.Play(set.freezePuff, spot, s.burst ? 1f : 0.4f);
                if (!s.burst) continue;
                Near(spot, set.bumpReach, met);
                for (int k = 0; k < close.Count; k++)
                    if (close[k].bug != null && close[k].bug != s.bug && !close[k].bug.IsDead) Hurt(close[k].bug, s.damage);
            }
        }

        // Half a bug's width, a hand's breadth more for the look of it.
        private static float Wide(EnemyHitDamage bug) => (bug.TryGetComponent(out UnityEngine.AI.NavMeshAgent a) ? a.radius * Mathf.Max(bug.transform.lossyScale.x, bug.transform.lossyScale.z) : 0.2f) + 0.08f;

        // The bugs that are gone, and those whose freeze, rest and quick hits are all over. (Never one still resting, however
        // big the swarm.)
        private void ForgetBugs()
        {
            goneBugs.Clear();
            foreach (var (bug, s) in struck)
                if (bug == null || bug.IsDead || !bug.isActiveAndEnabled || (Time.time >= s.nextFreezeAt && Time.time - s.last > set.freezeWithin)) goneBugs.Add(bug);
            foreach (var bug in goneBugs) struck.Remove(bug);
        }

        // ------------------------------------------------------------------------------------------------ the player

        /// <summary>
        /// A hit on the player (Float Subtract Random with Player Toughness), what the guard shield let through: 0 when the
        /// bubble takes it. Falls, the giant's smash and poison never ask.
        /// </summary>
        public static float Take(float amount)
        {
            if (amount <= 0f || instance == null) return amount;
            if (!Has(Bubble) || !instance.bubbleUp) return instance.Sweeten(amount);
            instance.bubbleUp = false;
            instance.bubbleAt = Time.time + instance.BubbleRest;
            Note(Bubble);
            var at = Camera.main != null ? Camera.main.transform.position : instance.transform.position;
            if (instance.set.bubblePop != null) EffectPool.Play(instance.set.bubblePop, at + Vector3.down * 0.4f, 0.8f);
            TrialSound.Play(instance.set.bubbleSound, at, 0.9f);
            if (RankOf(Bubble) >= 3) instance.PopBack(at);
            return 0f;
        }

        // Rank 3: as it pops, the small bugs round the player fly back (never a boss, never one in the ice).
        private void PopBack(Vector3 at)
        {
            Near(at, 6f, null);
            foreach (var (_, enemy) in close)
            {
                if (Vector3.ProjectOnPlane(enemy.BodyCenter - at, Vector3.up).magnitude > set.popReach || !enemy.TryGetComponent(out SpiderBrain bug) || bug.IsBoss) continue;
                if (struck.TryGetValue(enemy, out var s) && Time.time < s.frozenUntil) continue;
                if (!bug.TryStun(0.35f)) continue;
                if (!enemy.TryGetComponent(out Knockback back)) back = enemy.gameObject.AddComponent<Knockback>();
                back.Push(at, set.popFar, 0.35f, 0.12f, 0.25f);
                back.FitWithin(bug.StunEndBy);
            }
        }

        /// <summary>What a candy heals up to max health, times this (Candy Heal).</summary>
        public static float HealTimes
        {
            get
            {
                if (!Has(Heal)) return 1f;
                Note(Heal);
                return RankOf(Heal) >= 2 ? instance.set.healTimes2 : instance.set.healTimes;
            }
        }

        /// <summary>Healing that found no room (Candy Heal): with rank 3 it's a small shield, apart from the Knight's armor.</summary>
        public static void Spare(float amount, float maxHealth)
        {
            if (amount <= 0f || maxHealth <= 0f || maxHealth > 1e6f || !Has(Heal) || RankOf(Heal) < 3) return;
            instance.sweet = Mathf.Min(Mathf.Floor(maxHealth * instance.set.sweetShare), Sweet + amount);
            instance.sweetUntil = Time.time + instance.set.sweetSeconds;
        }

        // The hit after what Sweet Heart's shield takes of it.
        private float Sweeten(float amount)
        {
            if (Sweet <= 0f || Asleep) return amount;
            float takes = Mathf.Min(sweet, amount);
            sweet -= takes;
            Note("sweet");
            return amount - takes;
        }

        private void Update()
        {
            if (Time.time > boltUntil)
                foreach (var bolt in bolts) if (bolt != null && bolt.enabled) bolt.enabled = false;
            if (shoves.Count > 0) Bumps();
            HandLooks();
            if (!bubbleUp && Time.time >= bubbleAt && AdventureRun.HasPower(Bubble))
            {
                bubbleUp = true;
                if (!Asleep && Camera.main != null)
                {
                    TrialSound.Play(set.bubbleSound, Camera.main.transform.position, 0.35f, 1.5f);
                    // A small one at both wrists: it's back.
                    if (set.bubblePop != null)
                        foreach (var fist in Fist.All)
                            if (fist != null && fist.isActiveAndEnabled) EffectPool.Play(set.bubblePop, fist.transform.position, 0.15f);
                }
            }
            if (Time.time >= nextLook)
            {
                nextLook = Time.time + 0.25f;
                if (Has(Magnet)) FindCandy(); else if (pulled.Count > 0) LetGoAll();
                if (struck.Count > 24) ForgetBugs();
            }
        }

        // ------------------------------------------------------------------------------------------------ candies to the mouth

        // The way in takes about a second: longer than this and something is in the way, or the mouth missed it.
        private const float PullMost = 3f, MissedRest = 3f;

        // A candy to eat ("Candy_<number>"), never a broken one's shards ("Candy_Drop.003"), a box or a basket (user
        // 2026-12-23: the magnet sucked the debris in, and it hung at the face).
        private static bool Loose(Rigidbody body)
        {
            if (body == null || body.isKinematic) return false;
            string name = body.name;
            if (!name.StartsWith("Candy_", System.StringComparison.Ordinal) || name.Length < 7 || !char.IsDigit(name[6])) return false;
            return !body.TryGetComponent(out XRGrabInteractable grab) || !grab.isSelected;
        }

        private void FindCandy()
        {
            if (Camera.main == null) return;
            var at = Camera.main.transform.position + Vector3.down * 0.7f;
            if (RankOf(Magnet) >= 3 && Time.time >= nextPulse) Pulse(at);
            int n = Physics.OverlapSphereNonAlloc(at, Reach, near, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n && pulled.Count < set.magnetMost; i++)
            {
                var body = near[i].attachedRigidbody;
                if (!Loose(body) || pulled.ContainsKey(body)) continue;
                if (missed.TryGetValue(body, out float rest) && Time.time < rest) continue;
                pulled.Add(body, Time.time + PullMost);
                Note(Magnet);
                body.useGravity = false;
                body.WakeUp();
            }
        }

        private float Reach => RankOf(Magnet) >= 2 ? set.magnetReach2 : set.magnetReach;

        // Rank 3: now and then from the whole room, what no wall stands before; the count is the magnet's own. (Looked for by
        // name, not with the small list above: a full room has more bodies than it holds.)
        private void Pulse(Vector3 at)
        {
            nextPulse = Time.time + 1f;
            var eyes = Camera.main.transform.position;
            bool any = false;
            foreach (var body in FindObjectsByType<Rigidbody>(FindObjectsSortMode.None))
            {
                if (pulled.Count >= set.magnetMost) break;
                if (!Loose(body) || pulled.ContainsKey(body) || (body.position - at).sqrMagnitude > set.pulseReach * set.pulseReach) continue;
                if (missed.TryGetValue(body, out float rest) && Time.time < rest) continue;
                var over = new Vector3(body.position.x, eyes.y, body.position.z);
                if (Physics.Linecast(over, eyes, out var wall, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && wall.rigidbody == null && !wall.transform.IsChildOf(Camera.main.transform.root)) continue;
                pulled.Add(body, Time.time + PullMost + 1f);
                any = true;
                body.useGravity = false;
                body.WakeUp();
            }
            if (!any) return;
            Note("pulse");
            nextPulse = Time.time + set.pulseEvery;
            pulseUntil = Time.time + PullMost + 1f;
        }

        private void FixedUpdate()
        {
            if (pulled.Count == 0) return;
            float furthest = (Time.time < pulseUntil ? Mathf.Max(Reach, set.pulseReach) : Reach) + 1f;
            var head = Camera.main != null ? Camera.main.transform : null;
            done.Clear();
            foreach (var (body, until) in pulled)
            {
                if (head == null || !Loose(body)) { done.Add(body); continue; }
                // It falls, and may come again after a rest.
                if (Time.time > until)
                {
                    if (missed.Count > 24) missed.Clear();
                    missed[body] = Time.time + MissedRest;
                    done.Add(body);
                    continue;
                }
                var to = head.position + head.forward * 0.06f + Vector3.down * 0.07f - body.position;
                if (to.magnitude > furthest) { done.Add(body); continue; }
                body.linearVelocity = Vector3.MoveTowards(body.linearVelocity, to.normalized * set.magnetSpeed, set.magnetSpeed * 5f * Time.fixedDeltaTime);
            }
            foreach (var body in done) LetGo(body);
        }

        private void LetGo(Rigidbody body)
        {
            pulled.Remove(body);
            if (body != null) body.useGravity = true;
        }

        private void LetGoAll()
        {
            foreach (var body in pulled.Keys) if (body != null) body.useGravity = true;
            pulled.Clear();
            missed.Clear();
        }

        // ------------------------------------------------------------------------------------------------ the preview over the hands

        /// <summary>A power's candy turns over both hands for a few seconds: these hands have it now.</summary>
        public static void ShowOnHands(string id)
        {
            if (instance == null) return;
            var p = instance.set.Find(id);
            if (p == null) return;
            foreach (var old in instance.handLooks) if (old != null) Destroy(old.gameObject);
            instance.handLooks.Clear();
            foreach (var fist in FindObjectsByType<Fist>(FindObjectsSortMode.None))
            {
                var look = ModelLook.Make(p.model, null, 0.09f);
                if (look == null) continue;
                look.Turn = 140f;
                look.transform.position = fist.Knuckles + Vector3.up * 0.14f;
                look.gameObject.AddComponent<OverFist>().fist = fist;
                instance.handLooks.Add(look);
                if (instance.set.taken != null) EffectPool.Play(instance.set.taken, look.transform.position, 0.35f);
            }
            instance.handsUntil = Time.time + 4f;
        }

        private class OverFist : MonoBehaviour
        {
            public Fist fist;
            private void LateUpdate()
            {
                if (fist != null) transform.position = fist.Knuckles + Vector3.up * 0.14f;
            }
        }

        private void HandLooks()
        {
            if (handLooks.Count == 0 || Time.time < handsUntil) return;
            foreach (var look in handLooks) if (look != null) Destroy(look.gameObject);
            handLooks.Clear();
        }
    }

    /// <summary>
    /// One of three magic candies after rooms 1 to 3: which three is the run's seed's say (never one it has already; one for
    /// hitting, one that helps and any third: Mix Offers), the offer and the answer are in the save, and each is asked once.
    /// With Ranks on, one it has already can be among them, a rank higher: the second one is, when there's one to have.
    /// </summary>
    public class CandyChoice
    {
        private ChoiceBoard board;
        private readonly string key;

        public bool Over { get; private set; }

        /// <summary>Its board is up (another one may have taken its place).</summary>
        public bool IsOpen => board != null && ChoiceBoard.Current == board;

        /// <summary>After this room (1 to 3) the player still has a candy to pick.</summary>
        public static bool Waits(int after) => Waits("candy." + after);

        public static bool Waits(string key)
        {
            if (!AdventureSettings.On || !AdventureSettings.I.powers.on || AdventureRun.IsSettled(key)) return false;
            return Three(key).Count > 0;
        }

        /// <summary>The three on offer (fewer when the run has most of them).</summary>
        public static List<AdventureSettings.Power> Three(int after) => Three("candy." + after);

        public static List<AdventureSettings.Power> Three(string key)
        {
            var set = AdventureSettings.I.powers;
            var three = new List<AdventureSettings.Power>();
            string kept = AdventureRun.ChoiceOf(key);
            if (!string.IsNullOrEmpty(kept))
            {
                foreach (string id in kept.Split(','))
                    if (RunPowers.CanTake(id)) three.Add(set.Find(id));
                if (three.Count > 0) return three;
            }
            return Pick(set.list, RunPowers.CanTake, AdventureRun.HasPower, i => RoomPlan.Roll(AdventureRun.Seed, $"{key}.{i}"), set.mixOffers);
        }

        /// <summary>
        /// Three of the candies that can be taken. Has: the run has it (it would go a rank higher). Roll: 0 to 1 for each place.
        /// The first is new and for hitting, the second one it has already, or else one that helps, the third any.
        /// </summary>
        public static List<AdventureSettings.Power> Pick(AdventureSettings.Power[] list, System.Predicate<string> can, System.Predicate<string> has, System.Func<int, float> roll, bool mix)
        {
            var three = new List<AdventureSettings.Power>();
            var left = new List<AdventureSettings.Power>();
            foreach (var p in list) if (p.on && can(p.id)) left.Add(p);
            bool both = left.Exists(p => has(p.id)) && left.Exists(p => !has(p.id));
            for (int i = 0; i < 3 && left.Count > 0; i++)
            {
                // (Any too when that kind is used up.)
                var from = both && i < 2 ? left.FindAll(p => has(p.id) == (i == 1)) : left;
                if (from.Count == 0) from = left;
                if (mix && i < 2 && !(both && i == 1))
                {
                    var kind = from.FindAll(p => RunPowers.IsAttack(p.id) == (i == 0));
                    if (kind.Count > 0) from = kind;
                }
                int k = Mathf.Min(from.Count - 1, (int)(roll(i) * from.Count));
                three.Add(from[k]);
                left.Remove(three[i]);
            }
            return three;
        }

        private static readonly string[] RankSigns = { "", "", " II", " III" };

        /// <summary>A candy's name and line as taking it now would make it.</summary>
        public static (string title, string line) Words(AdventureSettings.Power p)
        {
            int next = Mathf.Clamp(RunPowers.RankOf(p.id) + 1, 1, AdventureRun.MostRank);
            string line = next == 3 ? p.line3 : next == 2 ? p.line2 : p.line;
            return (p.title + RankSigns[next], string.IsNullOrEmpty(line) ? p.line : line);
        }

        public CandyChoice(int after) : this("candy." + after) { }

        public CandyChoice(string key)
        {
            this.key = key;
            var three = Three(key);
            if (three.Count == 0) { Over = true; return; }
            AdventureRun.SetChoice(key, string.Join(",", three.ConvertAll(p => p.id)));
            AdventureRun.SaveNow();
            // (In the Clover look all of them share one line; the old look says it on each card.)
            bool shared = Clover429.CloverLook.On;
            var choices = new List<ChoiceBoard.Choice>();
            foreach (var p in three)
                choices.Add(new ChoiceBoard.Choice { id = p.id, title = Words(p).title, line = Words(p).line, tag = shared ? "" : "UNTIL THIS RUN ENDS", model = p.model, colour = p.colour, sign = PowerSigns.Of(p.id) });
            board = ChoiceBoard.Open("Pick a candy", shared ? "Both hands \u2022 Until this run ends" : "Both hands get it.", choices, Picked);
        }

        private bool Picked(string id)
        {
            // (Not takeable any more: nothing is used up, and the board stays.)
            if (!RunPowers.CanTake(id)) return false;
            if (AdventureRun.Settle(key))
            {
                RunPowers.Give(id);
                AdventureRun.SaveNow();
                var at = Camera.main != null ? Camera.main.transform.position : Vector3.up;
                TrialSound.Play(AdventureSettings.I.powers.takenSound, at, 0.8f);
                RunPowers.ShowOnHands(id);
            }
            board = null;
            Over = true;
            return true;
        }

        public void Close()
        {
            if (board != null) board.Close();
            board = null;
        }
    }
}
