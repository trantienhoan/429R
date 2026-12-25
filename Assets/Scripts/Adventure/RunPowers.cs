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
    ///   chain   the player's hit jumps on to one bug near it (once: a jump never jumps on; a short rest between two)
    ///   freeze  the third quick hit on the same bug freezes it a moment (not bosses; each bug rests before the next)
    ///   push    ordinary bugs fly further (along the floor, never past Push Most; not while frozen)
    ///   bubble  one hit on the player (what a guard let through) does nothing, then it grows back
    ///   magnet  loose candies near the player fly to the mouth
    ///   heal    candies heal more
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
        private class Struck { public int hits, stroke; public float last = -9f, frozenUntil, nextFreezeAt; }

        // Two hits on a bug this close together are one swing's (its second flying fist, its blast, its knock-out).
        private const float SameSwing = 0.1f;

        private readonly Dictionary<EnemyHitDamage, Struck> struck = new();
        private readonly List<EnemyHitDamage> goneBugs = new();
        // The candies on their way to the mouth, and until when each may take; the ones that didn't make it rest a moment.
        private readonly Dictionary<Rigidbody, float> pulled = new();
        private readonly Dictionary<Rigidbody, float> missed = new();
        private readonly List<Rigidbody> done = new();
        private static readonly Collider[] near = new Collider[48];

        private AdventureSettings.Powers set;
        private LineRenderer bolt;
        private float boltUntil, nextChain, bubbleAt, nextLook, nextHandLook;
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
        }

        private void OnDisable()
        {
            EnemyHitDamage.AnyHit -= OnAnyHit;
            AdventureRun.Reloaded -= Again;
            AdventureRun.PowerAdded -= Added;
            LetGoAll();
            if (instance == this) instance = null;
        }

        // Another run, or the save was read: nothing half done stays, and the Bubble starts full (a resume too: how long it
        // still had to grow isn't in the save).
        private void Again()
        {
            struck.Clear();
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

        // ------------------------------------------------------------------------------------------------ hits

        private void OnAnyHit(EnemyHitDamage enemy, HitResult hit)
        {
            if (busy || enemy == null || !enemy.LastHitByPlayer || enemy.IsFurniture || AdventureRun.Powers.Count == 0 || Asleep) return;
            enemy.TryGetComponent(out SpiderBrain bug);
            if (bug == null || bug.IsBoss) { if (AdventureRun.HasPower(Chain)) Jump(enemy); return; }
            if (AdventureRun.HasPower(Freeze)) Chill(enemy, bug);
            if (AdventureRun.HasPower(Push) && !enemy.IsDead) Shove(enemy, bug, hit);
            if (AdventureRun.HasPower(Chain)) Jump(enemy);
        }

        // On to the nearest other bug it can reach.
        private void Jump(EnemyHitDamage from)
        {
            if (Time.time < nextChain) return;
            var at = from.BodyCenter;
            EnemyHitDamage best = null;
            float least = set.chainReach * set.chainReach;
            foreach (var other in SpiderBrain.All)
            {
                if (other == null || other.gameObject == from.gameObject || !other.TryGetComponent(out EnemyHitDamage e) || e.IsDead || e.IsFurniture) continue;
                float far = (e.BodyCenter - at).sqrMagnitude;
                if (far < least) { least = far; best = e; }
            }
            if (best == null) return;
            nextChain = Time.time + set.chainRest;
            Note(Chain);
            var to = best.BodyCenter;
            Bolt(at, to);
            // (It hurts, but throws nobody.)
            busy = true;
            float far_ = best.KnockBackDistance;
            best.KnockBackDistance = 0f;
            try { best.TakeBlast(set.chainDamage * Mathf.Max(1f, best.Toughness), to, 0f, true); }
            finally
            {
                busy = false;
                if (best != null) best.KnockBackDistance = far_;
            }
            if (set.chainSpark != null) EffectPool.Play(set.chainSpark, to, 0.5f);
            TrialSound.Play(set.chainSound, to, 0.5f, Random.Range(0.95f, 1.15f));
        }

        private void Bolt(Vector3 a, Vector3 b)
        {
            if (set.chainLine == null) return;
            if (bolt == null)
            {
                bolt = new GameObject("Chain Bolt").AddComponent<LineRenderer>();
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
            if (s.hits < set.freezeHits)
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
            if (!enemy.TryGetComponent(out Knockback hold)) hold = enemy.gameObject.AddComponent<Knockback>();
            // Held for the whole freeze: a knock-back from a hit meanwhile waits for its end too (Knockback).
            hold.Push(enemy.transform.position + Vector3.forward, 0f, 0.05f, 0f, 0f);
            hold.Hold(s.frozenUntil);
            hold.FitWithin(bug.StunEndBy);
            if (set.freezePuff != null) EffectPool.Play(set.freezePuff, enemy.BodyCenter, 0.7f);
            TrialSound.Play(set.freezeSound, enemy.BodyCenter, 0.6f, 1.3f);
        }

        // Further along the floor (the Nav Mesh stops it at walls and edges). Not while it's frozen; and a hit that throws it
        // further by itself (a hard flying jab, a smash) stays as it is, as does a longer stand after it.
        private void Shove(EnemyHitDamage enemy, SpiderBrain bug, HitResult hit)
        {
            if (hit.Damage <= 0f || Camera.main == null) return;
            if (struck.TryGetValue(enemy, out var s) && Time.time < s.frozenUntil) return;
            float far = Mathf.Min(set.pushMost, enemy.KnockBackDistance * set.pushTimes);
            if (!enemy.TryGetComponent(out Knockback back)) back = enemy.gameObject.AddComponent<Knockback>();
            if (back.DistanceLeft >= far || !bug.TryStun(0.35f)) return;
            Note(Push);
            back.Push(Camera.main.transform.position, far, 0.35f, 0.12f, Mathf.Max(0.25f, back.StandLeft));
            back.FitWithin(bug.StunEndBy);
        }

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
            if (amount <= 0f || !Has(Bubble) || !instance.bubbleUp) return amount;
            instance.bubbleUp = false;
            instance.bubbleAt = Time.time + instance.set.bubbleRest;
            Note(Bubble);
            var at = Camera.main != null ? Camera.main.transform.position : instance.transform.position;
            if (instance.set.bubblePop != null) EffectPool.Play(instance.set.bubblePop, at + Vector3.down * 0.4f, 0.8f);
            TrialSound.Play(instance.set.bubbleSound, at, 0.9f);
            return 0f;
        }

        /// <summary>What a candy heals, times this (Candy Heal).</summary>
        public static float HealTimes
        {
            get
            {
                if (!Has(Heal)) return 1f;
                Note(Heal);
                return instance.set.healTimes;
            }
        }

        private void Update()
        {
            if (bolt != null && bolt.enabled && Time.time > boltUntil) bolt.enabled = false;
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
            int n = Physics.OverlapSphereNonAlloc(at, set.magnetReach, near, Physics.AllLayers, QueryTriggerInteraction.Ignore);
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

        private void FixedUpdate()
        {
            if (pulled.Count == 0) return;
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
                if (to.magnitude > set.magnetReach + 1f) { done.Add(body); continue; }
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
    /// </summary>
    public class CandyChoice
    {
        private ChoiceBoard board;
        private readonly string key;

        public bool Over { get; private set; }

        /// <summary>After this room (1 to 3) the player still has a candy to pick.</summary>
        public static bool Waits(int after)
        {
            if (!AdventureSettings.On || !AdventureSettings.I.powers.on || AdventureRun.IsSettled("candy." + after)) return false;
            return Three(after).Count > 0;
        }

        /// <summary>The three on offer (fewer when the run has most of them).</summary>
        public static List<AdventureSettings.Power> Three(int after)
        {
            var set = AdventureSettings.I.powers;
            var three = new List<AdventureSettings.Power>();
            string kept = AdventureRun.ChoiceOf("candy." + after);
            if (!string.IsNullOrEmpty(kept))
            {
                foreach (string id in kept.Split(','))
                    if (set.Find(id) is { on: true } p && !AdventureRun.HasPower(id)) three.Add(p);
                if (three.Count > 0) return three;
            }
            var left = new List<AdventureSettings.Power>();
            foreach (var p in set.list) if (p.on && !AdventureRun.HasPower(p.id)) left.Add(p);
            for (int i = 0; i < 3 && left.Count > 0; i++)
            {
                // The first is for hitting, the second helps, the third is any (any too when that kind is used up).
                var from = set.mixOffers && i < 2 ? left.FindAll(p => RunPowers.IsAttack(p.id) == (i == 0)) : left;
                if (from.Count == 0) from = left;
                int k = Mathf.Min(from.Count - 1, (int)(RoomPlan.Roll(AdventureRun.Seed, $"candy.{after}.{i}") * from.Count));
                three.Add(from[k]);
                left.Remove(three[i]);
            }
            return three;
        }

        public CandyChoice(int after)
        {
            key = "candy." + after;
            var three = Three(after);
            if (three.Count == 0) { Over = true; return; }
            AdventureRun.SetChoice(key, string.Join(",", three.ConvertAll(p => p.id)));
            AdventureRun.SaveNow();
            // (In the Clover look all of them share one line; the old look says it on each card.)
            bool shared = Clover429.CloverLook.On;
            var choices = new List<ChoiceBoard.Choice>();
            foreach (var p in three)
                choices.Add(new ChoiceBoard.Choice { id = p.id, title = p.title, line = p.line, tag = shared ? "" : "UNTIL THIS RUN ENDS", model = p.model, colour = p.colour, sign = PowerSigns.Of(p.id) });
            board = ChoiceBoard.Open("PICK A MAGIC CANDY", shared ? "Both hands \u2022 Until this run ends" : "Both hands get it.", choices, Picked);
        }

        private bool Picked(string id)
        {
            if (AdventureRun.Settle(key))
            {
                AdventureRun.AddPower(id);
                AdventureRun.SaveNow();
                var p = AdventureSettings.I.powers.Find(id);
                var at = Camera.main != null ? Camera.main.transform.position : Vector3.up;
                TrialSound.Play(AdventureSettings.I.powers.takenSound, at, 0.8f);
                RunPowers.ShowOnHands(id);
                if (p != null) Encounter.Say(p.title, p.line);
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
