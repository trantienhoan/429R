using System;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// Notices the player bumping their two fists together: both hands are squeezed into fists (Fist: Is Made Fist; with
    /// or without gloves, user 2026-11-12: a player without gloves can't punch, but must still reach the Level Up menu),
    /// the fists touch, and each hand was moving towards the other (so a punch flying past the other fist doesn't count).
    /// USER RULE 2026-11-29: only both hands moving opens the Level Up menu; a fist held still, bumped by the other, must
    /// not ("only both hand move can open the level up menu, if 1 fist still, the menu won't open").
    /// USER RULE 2026-11-30 (the menu still popped up in fights): "player have to rotate fist so the palms face the chest,
    /// fists go out side way and hit each other at the middle infront of the chest twice". So a bump counts only with both
    /// palms turned to the chest (Palm Angle), the fists meeting side by side (Side Angle), each coming straight at the
    /// other (Aim Share), in the middle in front of the chest (Middle Width, Front Reach, Below Eyes). Each bump clanks like two
    /// knight gauntlets over a heavy punch thump, and a hit goes off where the fists meet (Feedback: Fist_Bump_Impact, a
    /// flash, a spiky blast, rays and cartoon stars), so the player notices it counted.
    /// Two bumps in a row (Double Bump Seconds) is the double bump that opens the Level Up menu.
    /// Goes on the XR Origin; it finds the two Fists on the controllers by itself.
    /// </summary>
    [DisallowMultipleComponent]
    public class FistBump : MonoBehaviour
    {
        [Tooltip("The fists count as touching when they're this close, in metres (between the two fist balls; 0 = just " +
                 "touching). Bigger = easier.")]
        [SerializeField] private float touchGap = 0.03f;
        [Tooltip("How fast each hand must be moving towards the other at the bump, in metres per second. Keeps fists that " +
                 "drift close, a punch past the other fist, or a fist held still and bumped by the other, from counting.")]
        [Min(0f)]
        [SerializeField] private float minHandSpeed = 0.2f;
        [Tooltip("The second bump must come within this many seconds of the first for a double bump.")]
        [Min(0.1f)]
        [SerializeField] private float doubleBumpSeconds = 1.2f;
        [Tooltip("How strong both controllers buzz at a bump (0 to 1). 0 = none.")]
        [Range(0f, 1f)]
        [SerializeField] private float rumble = 0.6f;

        [Header("Chest bump (user 2026-11-30: palms to the chest, in from the sides, in the middle)")]
        [Tooltip("How far each palm may turn away from facing the chest, in degrees.")]
        [Range(10f, 90f)]
        [SerializeField] private float palmAngle = 60f;
        [Tooltip("How far off the player's left-right the fists may meet, in degrees (0 = exactly side by side).")]
        [Range(10f, 90f)]
        [SerializeField] private float sideAngle = 40f;
        [Tooltip("How straight each hand must come at the other: the share of its speed that goes towards the other fist " +
                 "(1 = straight at it). Keeps punches that brush the other fist from counting.")]
        [Range(0f, 1f)]
        [SerializeField] private float aimShare = 0.5f;
        [Tooltip("The chest sits this far below the eyes, in metres (where the palms must face).")]
        [Min(0f)]
        [SerializeField] private float chestDrop = 0.3f;
        [Tooltip("The fists must meet within this far left or right of the middle of the body, in metres.")]
        [Min(0.05f)]
        [SerializeField] private float middleWidth = 0.2f;
        [Tooltip("How far in front of the eyes the fists must meet, in metres: x nearest, y farthest.")]
        [SerializeField] private Vector2 frontReach = new(0.1f, 0.65f);
        [Tooltip("How far below the eyes the fists must meet, in metres: x highest (chin), y lowest (belly).")]
        [SerializeField] private Vector2 belowEyes = new(0.05f, 0.75f);

        [Header("Feedback")]
        [Tooltip("The hit where the fists meet at each bump (Fist_Bump_Impact; Tools > 429 Game > Player > Punchier Fist " +
                 "Bump makes it). The second bump of a double bump makes it twice as big. Empty = none.")]
        [SerializeField] private GameObject bumpEffect;
        [Tooltip("Size of the flash: this many times its prefab's own size. 0 = no flash.")]
        [Min(0f)]
        [SerializeField] private float bumpEffectSize = 0.15f;
        [Tooltip("The clank of two knight gauntlets at each bump (e.g. metal_object_hit_1). Empty = silent.")]
        [SerializeField] private AudioClip bumpSound;
        [Range(0f, 1f)]
        [SerializeField] private float bumpVolume = 0.6f;
        [Tooltip("A heavy punch thump played under the clank (e.g. fist_bump_punch), so the bump feels like a hit. Empty = none.")]
        [SerializeField] private AudioClip punchSound;
        [Range(0f, 1f)]
        [SerializeField] private float punchVolume = 0.8f;

        // The fists must come this much farther apart again, in metres, before the next bump counts.
        private const float PartGap = 0.05f;

        private Fist[] fists;
        private bool touching;
        private float lastBump = -100f;
        // Why the last touch didn't count (for tests): "" when it did.
        private string miss = "";

        /// <summary>Raised at every fist bump.</summary>
        public static event Action Bumped;

        /// <summary>Raised at the second of two fist bumps in a row.</summary>
        public static event Action DoubleBumped;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Bumped = null;
            DoubleBumped = null;
        }

        private void Start()
        {
            fists = GetComponentsInChildren<Fist>(true);
            if (fists.Length < 2)
            {
                Debug.LogWarning($"[Fist Bump] '{name}' needs two Fists under it (Left Controller and Right Controller), found {fists.Length}.", this);
                enabled = false;
                return;
            }
            // Ready at load, so the first bump doesn't stutter (two: a double bump plays it twice).
            if (bumpEffectSize > 0f) EffectPool.Warm(bumpEffect, 2);
        }

        private void Update()
        {
            var a = fists[0];
            var b = fists[1];
            if (a == null || b == null || !a.isActiveAndEnabled || !b.isActiveAndEnabled || !a.IsMadeFist || !b.IsMadeFist)
            {
                touching = false;
                return;
            }

            var between = b.Knuckles - a.Knuckles;
            float gap = between.magnitude - a.BallSize - b.BallSize;
            if (touching)
            {
                if (gap > touchGap + PartGap) touching = false;
                return;
            }
            if (gap > touchGap) return;

            touching = true;
            // Each hand coming at the other. The hands' speeds are in the play area's space, like the controllers.
            var towards = between.sqrMagnitude > 0.000001f ? between.normalized : Vector3.zero;
            var space = a.transform.parent;
            if (space != null) towards = space.InverseTransformDirection(towards);
            float aIn = Vector3.Dot(a.HandVelocity, towards), bIn = Vector3.Dot(b.HandVelocity, -towards);
            if (aIn < minHandSpeed || bIn < minHandSpeed)
            {
                miss = "both hands must move in";
                return;
            }
            if (aIn < aimShare * a.HandVelocity.magnitude || bIn < aimShare * b.HandVelocity.magnitude)
            {
                miss = "a hand came in at a slant";
                return;
            }
            miss = ChestBump(a, b);
            if (miss.Length > 0) return;

            if (rumble > 0f)
            {
                a.Buzz(rumble, 0.08f);
                b.Buzz(rumble, 0.08f);
            }
            Bumped?.Invoke();
            bool second = Time.unscaledTime - lastBump <= doubleBumpSeconds;
            // A clank and a flash where the fists meet (no words): the player sees and hears that the bump counted.
            Clank((a.Knuckles + b.Knuckles) * 0.5f, second ? 2f : 1f);
            if (second)
            {
                lastBump = -100f;
                DoubleBumped?.Invoke();
            }
            else
            {
                lastBump = Time.unscaledTime;
            }
        }

        // The Level Up bump's pose (user 2026-11-30): both palms turned to the chest, the fists side by side along the
        // player's left-right, meeting in the middle in front of the chest. "" when it holds, else what's off.
        private string ChestBump(Fist a, Fist b)
        {
            var eyes = Camera.main;
            if (eyes == null) return "";
            var head = eyes.transform;
            var forward = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.0001f) forward = Vector3.ProjectOnPlane(head.up, Vector3.up);
            if (forward.sqrMagnitude < 0.0001f) return "";
            forward.Normalize();
            var right = Vector3.Cross(Vector3.up, forward);
            var chest = head.position - Vector3.up * chestDrop;
            if (Vector3.Angle(a.PalmFacing, chest - a.Knuckles) > palmAngle || Vector3.Angle(b.PalmFacing, chest - b.Knuckles) > palmAngle)
                return "palms not to the chest";
            var between = b.Knuckles - a.Knuckles;
            if (Mathf.Min(Vector3.Angle(between, right), Vector3.Angle(between, -right)) > sideAngle) return "not side by side";
            var meet = (a.Knuckles + b.Knuckles) * 0.5f - head.position;
            float side = Vector3.Dot(meet, right), ahead = Vector3.Dot(meet, forward), down = -meet.y;
            if (Mathf.Abs(side) > middleWidth) return "not in the middle";
            if (ahead < frontReach.x || ahead > frontReach.y || down < belowEyes.x || down > belowEyes.y) return "not in front of the chest";
            return "";
        }

        private void Clank(Vector3 at, float size)
        {
            if (bumpEffect != null && bumpEffectSize > 0f) EffectPool.Play(bumpEffect, at, bumpEffectSize * size);
            if (bumpSound != null && bumpVolume > 0f) AudioSource.PlayClipAtPoint(bumpSound, at, bumpVolume);
            if (punchSound != null && punchVolume > 0f) AudioSource.PlayClipAtPoint(punchSound, at, punchVolume * Mathf.Min(size, 1.25f));
        }
    }
}
