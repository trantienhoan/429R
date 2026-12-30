using System;
using System.Collections;
using System.Collections.Generic;
using Game.Bonus;
using Game.Saving;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace Game.Adventure
{
    /// <summary>
    /// One room's encounter of a run (docs/429-Adventure-and-Gates.md P2): another way to get at the room's laughing pumpkin. It
    /// stands in the room's own furniture, asks one thing of the player (its goal), then lets the pumpkin out, already dizzy.
    /// The room goes on when that pumpkin breaks, exactly as it always did (its Health FSM tells GAMESTAGES), so the story, the
    /// boss that runs off and the seed pieces don't know the difference. The wave after it is shorter by the variant's own number.
    /// - Its goal met (or, with none, the pumpkin broken): Won, and the hat's reward is paid, once a run.
    /// - Stuck or not understood: after Most Seconds the pumpkin comes out by itself, without a reward. Nobody is locked in.
    /// - Everything it makes hangs under it and is gone with a puff as the room is cleared.
    /// </summary>
    public abstract class Encounter : MonoBehaviour
    {
        /// <summary>The one standing in the room now, or null.</summary>
        public static Encounter Current { get; private set; }

        public AdventureSettings.Variant Variant { get; private set; }
        public int Done { get; protected set; }
        public int Goal { get; protected set; }
        /// <summary>Its goal was met by the player.</summary>
        public bool Won { get; private set; }
        /// <summary>It took too long: the pumpkin came out by itself.</summary>
        public bool GaveUp { get; private set; }
        /// <summary>The room's laughing pumpkin, once it's out.</summary>
        public GameObject Pumpkin { get; protected set; }
        public bool Over { get; private set; }

        protected AdventureSettings.Rooms Set { get; private set; }
        protected Transform Things { get; private set; }
        protected float Half { get; private set; }

        private System.Random dice;
        private Coroutine playing;
        private bool pumpkinMade;
        private float startedAt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        /// <summary>Whether it makes the room's pumpkin itself (then the room's own spawn point stays off).</summary>
        public static bool MakesPumpkin(AdventureSettings.EncounterKind kind) =>
            kind != AdventureSettings.EncounterKind.None && kind != AdventureSettings.EncounterKind.Giant;

        /// <summary>Starts a variant's encounter; null: it has none (the room as it always was).</summary>
        public static Encounter Begin(AdventureSettings.Variant variant)
        {
            if (Current != null) Current.Clear(false);
            Type type = variant.kind switch
            {
                AdventureSettings.EncounterKind.BoxMountain => WideRooms.PilesOn ? typeof(BoxHunt) : typeof(BoxMountain),
                AdventureSettings.EncounterKind.Barrels => typeof(PopUpBarrels),
                AdventureSettings.EncounterKind.Pillows => typeof(PillowFight),
                AdventureSettings.EncounterKind.Imposter => typeof(TheImposter),
                AdventureSettings.EncounterKind.Fortress => typeof(ToyFortress),
                AdventureSettings.EncounterKind.Paint => typeof(PaintPanic),
                AdventureSettings.EncounterKind.Uncover => typeof(UnderTheCrates),
                AdventureSettings.EncounterKind.Cover => typeof(TakeCover),
                AdventureSettings.EncounterKind.Return => HuntSettings.WarOn ? typeof(SnowballWar) : typeof(ReturnToSender),
                AdventureSettings.EncounterKind.Bridge => WideRooms.BridgeOn ? typeof(LongBridge) : typeof(BuildItBack),
                AdventureSettings.EncounterKind.Hunt => typeof(HideAndSeek),
                _ => null,
            };
            if (type == null) return null;
            var go = new GameObject("Encounter " + variant.id);
            var holder = Game.Gates.GateExit.Global("CurrentlySpawnedStuffs");
            if (holder != null) go.transform.SetParent(holder.transform, true);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var made = (Encounter)go.AddComponent(type);
            made.Variant = variant;
            made.Set = AdventureSettings.I.rooms;
            made.Things = go.transform;
            made.Half = made.Set.HalfOf(variant.room);
            made.dice = new System.Random((int)(RoomPlan.Roll(AdventureRun.Seed, variant.id) * int.MaxValue));
            Current = made;
            return made;
        }

        private void Start()
        {
            startedAt = Time.time;
            playing = StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            // (The furniture comes in over a third of a second, then lands.)
            yield return new WaitForSeconds(Set.settleSeconds);
            // (No card with its name: the hat that was just taken said it. Owner, 2026-12-29: respect the player.)
            StartCoroutine(TellIfStuck());
            yield return Play();
            if (GaveUp) yield break;
            Won = true;
            // (One he was in from the start may be broken by now: never a second pumpkin.)
            if (!pumpkinMade) MakePumpkin(OutAt());
        }

        // A room that asks for something its look doesn't show (colours, a bridge, a shield) tells it once on a save, and
        // only to a player who got nowhere with it. The hunts and the heads never do.
        private IEnumerator TellIfStuck()
        {
            string told = "Told_Room_" + Variant.id;
            if (string.IsNullOrEmpty(Variant.goal) || !Asks(Variant.kind) || Unlocks.Has(told)) yield break;
            yield return new WaitForSeconds(Set.tellAfter);
            if (Done > 0 || Won || GaveUp || Over) yield break;
            Unlocks.Add(told);
            Game.Leveling.UnlockCard.ShowSign(Variant.goal, 5f);
        }

        private static bool Asks(AdventureSettings.EncounterKind kind) => kind is AdventureSettings.EncounterKind.Pillows
            or AdventureSettings.EncounterKind.Fortress or AdventureSettings.EncounterKind.Paint or AdventureSettings.EncounterKind.Uncover
            or AdventureSettings.EncounterKind.Cover or AdventureSettings.EncounterKind.Bridge or AdventureSettings.EncounterKind.Return;

        /// <summary>The encounter itself; done when its goal is met.</summary>
        protected abstract IEnumerator Play();

        /// <summary>Where the pumpkin shows up once the goal is met.</summary>
        protected virtual Vector3 OutAt() => Clear(new Vector3(0f, 0f, 0.6f), 0.4f);

        protected virtual void Update()
        {
            if (Over || Won || GaveUp || Time.time < startedAt + Set.mostSeconds) return;
            StopAllCoroutines();
            GiveUp($"{Done} of {Goal} after {Set.mostSeconds:0} s");
        }

        /// <summary>
        /// Safe recovery: whatever is left of it steps aside, and the room can go on, without the reward. Also for one that
        /// can't be set up (a model missing): nothing to beat is never a win.
        /// </summary>
        protected void GiveUp(string why)
        {
            GaveUp = true;
            Debug.LogWarning($"[Adventure] {Variant.id}: {why}. The pumpkin comes out by itself.");
            StepAside();
            if (!pumpkinMade) MakePumpkin(OutAt());
        }

        /// <summary>The rest of its goal is met, and only the pumpkin itself is left: broken, it's won.</summary>
        protected bool HeIsLast { get; set; }

        /// <summary>What's left of it goes (the pumpkin broke, or it gave up).</summary>
        protected virtual void StepAside() { }

        /// <summary>The room's pumpkin broke: the reward, and what's left of it steps aside.</summary>
        public void StageOver(bool broken)
        {
            if (Over) return;
            Over = true;
            StopAllCoroutines();
            // (One whose goal is the pumpkin itself: only when it is what broke, not a game over or a quit.)
            // (One that counts up to him, the Imposter after a win: he is the last one to count.)
            if (broken && HeIsLast && !GaveUp) Done = Goal;
            if (broken && (Goal == 0 || HeIsLast) && !GaveUp) Won = true;
            StepAside();
            if (Won && broken) RoomReward.Pay(Variant, "encounter won");
        }

        /// <summary>The room is being cleared (or another starts): all of it goes. Puff: with one at each thing.</summary>
        public void Clear(bool puff)
        {
            if (Current == this) Current = null;
            if (this == null) return;
            if (puff)
                foreach (Transform t in Things)
                    if (t.gameObject.activeInHierarchy) Puff(t.position, 0.6f);
            Destroy(gameObject);
        }

        protected virtual void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        // ------------------------------------------------------------------------------------------------ what they share

        protected static Vector3 Eyes => Camera.main != null ? Camera.main.transform.position : Vector3.up * 1.6f;

        /// <summary>The floor under the player.</summary>
        protected static Vector3 Feet => new(Eyes.x, 0f, Eyes.z);

        protected static Vector3 Ahead
        {
            get
            {
                var f = Camera.main != null ? Vector3.ProjectOnPlane(Camera.main.transform.forward, Vector3.up) : Vector3.forward;
                return f.sqrMagnitude > 0.01f ? f.normalized : Vector3.forward;
            }
        }

        protected float Dice(float from, float to) => from + (float)dice.NextDouble() * (to - from);
        protected int Dice(int count) => dice.Next(count);

        protected void Puff(Vector3 at, float size)
        {
            if (Set.puff != null) Game.EffectPool.Play(Set.puff, at, size);
        }

        protected static void Sound(AudioClip clip, Vector3 at, float volume = 0.8f, float pitch = 1f, float near = 2f) =>
            TrialSound.Play(clip, at, volume, pitch, 0f, near);

        protected AudioClip Laugh() => Set.laughs.Length > 0 ? Set.laughs[UnityEngine.Random.Range(0, Set.laughs.Length)] : null;

        /// <summary>A thing's looks, standing on this spot, as big as in the game (times Scale).</summary>
        protected ModelLook Look(GameObject prefab, Vector3 at, float scale)
        {
            if (prefab == null) return null;
            var look = ModelLook.Make(prefab, Things, -scale, true);
            if (look == null) return null;
            look.Turn = 0f;
            look.transform.position = at;
            return look;
        }

        /// <summary>How big a look is, in the world.</summary>
        protected static Bounds BoundsOf(Component look)
        {
            var b = new Bounds(look.transform.position, Vector3.zero);
            bool any = false;
            foreach (var r in look.GetComponentsInChildren<Renderer>())
            {
                if (!any) { b = r.bounds; any = true; }
                else b.Encapsulate(r.bounds);
            }
            return b;
        }

        /// <summary>The room's laughing pumpkin, here, with the variant's health. Caught: dizzy, he doesn't run any more.</summary>
        protected GameObject MakePumpkin(Vector3 at, bool caught = true)
        {
            var prefab = Set.PumpkinOf(Variant.room);
            if (prefab == null)
            {
                Debug.LogError($"[Adventure] No pumpkin for {Variant.room} in the settings (Tools > 429 Game > Adventure > Set Up Assets).");
                return null;
            }
            var to = Vector3.ProjectOnPlane(Eyes - at, Vector3.up);
            var made = Instantiate(prefab, at + Vector3.up * 0.1f, to.sqrMagnitude > 0.01f ? Quaternion.LookRotation(to) : Quaternion.identity, transform.parent);
            if (caught)
            {
                Puff(at + Vector3.up * 0.3f, 1f);
                Sound(Laugh(), at, 0.9f);
            }
            // Caught: it doesn't run off to hide again.
            if (caught && made.TryGetComponent(out Game.PlayGround.RunAwayPumpkin run)) run.enabled = false;
            if (Variant.pumpkinHealth > 0)
                foreach (var fsm in made.GetComponents<PlayMakerFSM>())
                    if (fsm.FsmName == "Health" && fsm.FsmVariables.FindFsmFloat("health") is { } health) health.Value = Mathf.Min(health.Value, Variant.pumpkinHealth);
            Pumpkin = made;
            pumpkinMade = true;
            return made;
        }

        /// <summary>An enemy of the encounter, on the floor near here.</summary>
        protected GameObject Enemy(GameObject prefab, Vector3 at, bool comes = true)
        {
            if (prefab == null) return null;
            if (NavMesh.SamplePosition(at, out var spot, 2f, NavMesh.AllAreas)) at = spot.position;
            var made = Instantiate(prefab, at, Quaternion.LookRotation(Vector3.ProjectOnPlane(Eyes - at, Vector3.up) + Vector3.forward * 0.001f), transform.parent);
            if (comes && made.TryGetComponent(out Game.Enemies.SpiderBrain brain)) brain.ComeAtOnce();
            return made;
        }

        private static readonly Collider[] near = new Collider[16];

        /// <summary>Nothing solid stands in this space (the floor aside), and the player isn't in it.</summary>
        protected static bool Free(Vector3 at, float radius, float high = 0.9f, float fromPlayer = 0.6f)
        {
            var flat = Vector3.ProjectOnPlane(at - Eyes, Vector3.up);
            if (flat.magnitude < radius + fromPlayer) return false;
            return Physics.OverlapCapsuleNonAlloc(at + Vector3.up * (radius + 0.12f), at + Vector3.up * Mathf.Max(radius + 0.13f, high), radius, near,
                Physics.AllLayers, QueryTriggerInteraction.Ignore) == 0;
        }

        /// <summary>The free spot nearest to this one, inside the room (this one, if none is).</summary>
        protected Vector3 Clear(Vector3 want, float radius, float high = 0.9f)
        {
            float most = Half - radius - 0.25f;
            for (int ring = 0; ring < 8; ring++)
            {
                int around = ring == 0 ? 1 : 8;
                for (int i = 0; i < around; i++)
                {
                    var at = want + Quaternion.Euler(0f, i * 45f + ring * 17f, 0f) * Vector3.forward * (ring * 0.45f);
                    at = new Vector3(Mathf.Clamp(at.x, -most, most), want.y, Mathf.Clamp(at.z, -most, most));
                    if (Free(at, radius, high)) return at;
                }
            }
            return new Vector3(Mathf.Clamp(want.x, -most, most), want.y, Mathf.Clamp(want.z, -most, most));
        }

        /// <summary>Up out of the floor (or its place) with a little bounce.</summary>
        protected static IEnumerator Grow(Transform t, float seconds)
        {
            var full = t.localScale;
            for (float s = 0f; s < seconds; s += Time.deltaTime)
            {
                if (t == null) yield break;
                float k = s / seconds - 1f;
                t.localScale = full * Mathf.Max(0.01f, 1f + 2.2f * k * k * k + 1.2f * k * k);
                yield return null;
            }
            if (t != null) t.localScale = full;
        }
    }

    /// <summary>
    /// A hat's reward: Wraps straight into the pocket and real candies to eat, once a run for each room (Wrap Pay). What the sign
    /// promises and what is paid are the same numbers (Adventure Settings, Rewards). The receipt, the chest and the candies come
    /// when the Wraps really went in (Reward Show).
    /// </summary>
    public static class RoomReward
    {
        private const string Keys = "room.";

        public static string KeyOf(string room) => Keys + room;
        public static bool IsRoom(string key) => key != null && key.StartsWith(Keys, StringComparison.Ordinal);

        /// <summary>What this room still pays this run. Nothing once it's paid (or owed): not promised again.</summary>
        public static (int wraps, int candies) Left(AdventureSettings.Variant variant) =>
            variant == null || AdventureSettings.I == null || WrapPay.Taken(KeyOf(variant.room)) ? (0, 0) : Of(variant);

        /// <summary>What this room pays at this run's level: more Wraps after a win, the same candies to eat. The hat and the payment both ask here.</summary>
        public static (int wraps, int candies) Of(AdventureSettings.Variant variant)
        {
            var (wraps, candies) = AdventureSettings.I.rewards.Of(variant);
            return (DefenceNow.Wraps(wraps), candies);
        }

        /// <summary>The candies of a paid room: its own, whatever its Wraps came to.</summary>
        public static int CandiesOf(WrapPay.Receipt receipt)
        {
            var set = AdventureSettings.I;
            var variant = set.rooms.Find(AdventureRun.VariantOf(receipt.Key.Substring(Keys.Length)));
            return set.rewards.CandiesWith(variant != null ? HuntSettings.Pays(variant) : receipt.All);
        }

        public static void Pay(AdventureSettings.Variant variant, string source)
        {
            if (variant == null) return;
            WrapPay.Pay(KeyOf(variant.room), Of(variant).wraps, variant.id, source);
        }

        /// <summary>The sign's words: "+15 WRAPS", and the candies to eat on their own line.</summary>
        public static string WrapsLine(int wraps) => wraps > 0 ? $"+{wraps} WRAPS" : "";
        public static string CandiesLine(int candies) => candies > 0 ? $"+{candies} {(candies == 1 ? "CANDY" : "CANDIES")} TO EAT" : "";
    }
}
