using UnityEngine;
using FsmFloat = HutongGames.PlayMaker.FsmFloat;

namespace Game.Leveling
{
    /// <summary>
    /// Changes how fast a weapon wears out. Weapons made in PlayMaker lose 1 "health" (their Health FSM) on every hard
    /// hit and break at 0. Since 2026-11-28 (user: "1 swing only reduce 1 health. If that swing miss anything, don't drop
    /// health") a swing costs at most one point, and only when it lands on something that takes hits; knocks on the
    /// floor, walls and other knocks in the same swing are given back. With the player's Weapon Efficiency (a level-up stat) part of each point is given back, so with
    /// 20% less wear a hit costs 0.8. While Boost is above 1 (2 while it's held in two hands, Two Handed Grip) each hit
    /// costs that many times as much, so it can take more than the FSM did. Big losses (a pop by the Fairy's shield) are
    /// left alone. A worn weapon warns the player before it breaks: it cracks when its health first drops to Player
    /// Level's Crack Share of what it had at the first grab, then creaks at every hard hit, higher and higher (sounds on
    /// Player Level, Worn weapons); tree pumpkins (Exp When Broken) and things named in Player Level's No Crack Names
    /// (pumpkins, boxes) don't crack. Player Level puts it on each weapon the player picks up; nothing to set up.
    /// </summary>
    // Before the PlayMaker FSMs, so the weapon's Health FSM never sees the full loss.
    [DefaultExecutionOrder(-1000)]
    [DisallowMultipleComponent]
    public class WeaponWear : MonoBehaviour
    {
        private const string HealthFsm = "Health";
        private const string HealthVariable = "health";
        // A hard hit costs 1; anything bigger isn't wear.
        private const float MostWear = 1.5f;
        // Weapons with less health than this at the first grab, or this much or more (the Knight's legendary gear), never
        // crack or creak.
        private const float FewestForCracks = 3f;
        private const float MostForCracks = 9000f;
        // The creaks go from this pitch at the crack up to the highest just before it breaks.
        private const float CreakPitch = 1f;
        private const float HighestCreakPitch = 1.4f;

        /// <summary>
        /// Extra wear set while the game runs (not saved): each hard hit costs this many times as much, e.g. 2 while the
        /// weapon is held in two hands (Two Handed Grip). 1 = none.
        /// </summary>
        [System.NonSerialized] public float boost = 1f;

        // One swing, one point at most (user 2026-11-28: "make that with 1 swing only reduce 1 health. If that swing miss
        // anything, don't drop health"): a swing lasts until the weapon slows down below this (m/s) for a moment, or this
        // many seconds; a knock counts only if it landed on something that takes hits this many seconds before.
        private const float SwingSlowSpeed = 1.2f;
        private const float SwingSlowSeconds = 0.2f;
        private const float LongestSwing = 1.5f;
        private const float TargetHitWindow = 0.3f;

        private FsmFloat health;
        private float last;
        private Vector3 lastPosition;
        private bool hasLastPosition;
        private float slowSince = -1f;
        private bool swingPaid;
        private float paidAt = -10f;
        private float lastTargetHitAt = -10f;
        // Its health at the first grab, and whether it has cracked yet.
        private float full;
        private bool cracked;
        // Not a real weapon (a tree pumpkin, a stage pumpkin, a box): it wears, but never cracks or creaks.
        private bool noCracks;
        private AudioSource voice;

        /// <summary>Starts looking after the thing if it's a weapon that wears out (and isn't looked after yet).</summary>
        public static void Watch(GameObject thing)
        {
            if (thing == null || thing.TryGetComponent<WeaponWear>(out _)) return;
            if (!thing.CompareTag("Weapon") && !thing.TryGetComponent<Game.Combat.WeaponPower>(out _)) return;

            foreach (var fsm in thing.GetComponents<PlayMakerFSM>())
            {
                if (fsm.FsmName != HealthFsm) continue;
                var value = fsm.FsmVariables.FindFsmFloat(HealthVariable);
                if (value == null) continue;
                var wear = thing.AddComponent<WeaponWear>();
                wear.health = value;
                wear.last = value.Value;
                wear.full = value.Value;
                wear.noCracks = thing.TryGetComponent<ExpWhenBroken>(out _) || PlayerLevel.NoCracksFor(thing.name);
                return;
            }
        }

        private void Update()
        {
            if (health == null)
            {
                enabled = false;
                return;
            }

            TrackSwing();
            float lost = last - health.Value;
            // A hard knock: it costs at most one point a swing (less with Weapon Efficiency, never more, even in two
            // hands), and nothing when the swing missed: only a knock on something that takes hits (a bug, a pumpkin,
            // furniture, a box) counts, not the floor or a wall. Big losses (the Fairy's shield) are left alone.
            bool worn = lost > 0.001f && lost <= MostWear;
            if (worn)
            {
                bool onTarget = Time.time - lastTargetHitAt <= TargetHitWindow;
                if (swingPaid || !onTarget)
                {
                    health.Value += lost;
                    worn = false;
                }
                else
                {
                    float cost = Mathf.Min(1f, lost * PlayerLevel.WeaponWearShare * Mathf.Max(0f, boost));
                    health.Value += lost - cost;
                    swingPaid = true;
                    paidAt = Time.time;
                }
            }
            last = health.Value;
            if (worn) Warn(health.Value);
        }

        /// <summary>
        /// Wear that isn't a knock, e.g. a wooden shield's block (2026-12-07, user: "Each block costs 1 health"): this many
        /// points off its health at once (less with Weapon Efficiency), never given back, with the crack and creaks as
        /// for a hit. A loss taken straight off the health would be given back in Update (no swing hit anything).
        /// </summary>
        public void Spend(float points)
        {
            if (health == null || points <= 0f) return;
            health.Value -= points * PlayerLevel.WeaponWearShare;
            last = health.Value;
            Warn(health.Value);
        }

        /// <summary>
        /// The player's hit landed ON this thing (a punch on a snowball head they had picked up before), so what it lost is
        /// damage, not wear, and stays off. Until 2026-12-29 every one-point hit on such a head was given back: punches
        /// stopped hurting it once it had been picked up. Enemy Hit Damage calls this right after it takes the health.
        /// </summary>
        public static void RealHit(Component thing)
        {
            if (thing != null && thing.TryGetComponent(out WeaponWear wear) && wear.health != null) wear.last = wear.health.Value;
        }

        // A swing is over once the weapon has been slow for a moment (or after Longest Swing): the next one may wear it.
        private void TrackSwing()
        {
            var position = transform.position;
            float speed = hasLastPosition && Time.deltaTime > 0f ? (position - lastPosition).magnitude / Time.deltaTime : 0f;
            lastPosition = position;
            hasLastPosition = true;
            if (speed < SwingSlowSpeed)
            {
                if (slowSince < 0f) slowSince = Time.time;
                if (swingPaid && Time.time - slowSince >= SwingSlowSeconds) swingPaid = false;
            }
            else slowSince = -1f;
            if (swingPaid && Time.time - paidAt >= LongestSwing) swingPaid = false;
        }

        // What the weapon knocks into: something that takes hits (it has a Health FSM, an Enemy Hit Damage, or it's an
        // enemy) counts as a hit for wear; the floor, the walls and loose things without health don't.
        private void OnCollisionEnter(Collision collision)
        {
            var other = collision.rigidbody != null ? collision.rigidbody.gameObject : collision.collider.gameObject;
            if (TakesHits(other)) lastTargetHitAt = Time.time;
        }

        private static bool TakesHits(GameObject thing)
        {
            if (thing == null) return false;
            if (thing.CompareTag("Enemy")) return true;
            if (thing.GetComponentInParent<Game.Combat.EnemyHitDamage>() != null) return true;
            for (var t = thing.transform; t != null; t = t.parent)
            {
                foreach (var fsm in t.GetComponents<PlayMakerFSM>())
                    if (fsm.FsmName == HealthFsm) return true;
            }
            return false;
        }

        // After a hard hit (with what it costs now): the crack once it's down to Crack Share, a creak at every hit after.
        private void Warn(float left)
        {
            float share = PlayerLevel.CrackShare;
            // Broken now: its own break sound plays.
            if (share <= 0f || left <= 0f || noCracks || full < FewestForCracks || full >= MostForCracks) return;
            float crackAt = full * share;
            if (left > crackAt)
            {
                // Mended above the crack again: it can crack again.
                cracked = false;
                return;
            }
            if (!cracked)
            {
                cracked = true;
                Play(PlayerLevel.CrackSound, PlayerLevel.CrackVolume, 1f);
                return;
            }
            float nearlyGone = 1f - Mathf.Clamp01(left / Mathf.Max(crackAt, 0.001f));
            Play(PlayerLevel.RandomCreak(), PlayerLevel.CreakVolume, Mathf.Lerp(CreakPitch, HighestCreakPitch, nearlyGone));
        }

        // From the weapon, where it is (a child of its own, so its FSMs' sounds are left alone).
        private void Play(AudioClip clip, float volume, float pitch)
        {
            if (clip == null || volume <= 0f) return;
            if (voice == null)
            {
                var go = new GameObject("Wear Sound");
                go.transform.SetParent(transform, false);
                voice = go.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                voice.spatialBlend = 1f;
                voice.minDistance = 1f;
                voice.maxDistance = 15f;
            }
            voice.pitch = pitch;
            voice.PlayOneShot(clip, volume);
        }
    }
}
