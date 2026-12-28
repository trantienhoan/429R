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
    /// USER RULE 2026-11-30, later (replaces that morning's palms-to-the-chest rule): "the only way that can be opened is
    /// that Player open up both arms to the side of body and hit the center infront of the body, open the arms up again
    /// and hit the center point". So a bump counts only right after both arms were open wide (Arms Open: each hand at least
    /// Each Out metres to its own side of the body's middle, Hands Apart between them, within Bump Within seconds before
    /// the hit), with the
    /// fists meeting side by side (Side Angle), each coming straight at the other (Aim Share), in the middle in front of
    /// the chest (Middle Width, Front Reach, Below Eyes). A bump uses up the open arms: the next one needs them opened
    /// again. Each bump clanks like two knight gauntlets over a heavy punch thump, and a hit goes off where the fists meet
    /// (Feedback: Fist_Bump_Impact, a flash, a spiky blast, rays and cartoon stars), so the player notices it counted.
    /// Two such bumps (the second within Second Hit Seconds of the first) is the double bump that opens the Level Up menu
    /// (its only way in).
    /// USER 2026-12-16: "the 1st punch, open hand like right now is good enough, but the 2nd punch shouldn't be that hard,
    /// make it easier": the second bump only needs the fists pulled apart a little again (Second Apart, not the arms
    /// open wide), and meets looser checks (The Second Bump); both hands still move in and both are still fists.
    /// USER 2026-12-25: "check open level up gesture, make it easier a little bit, right now we have to open the hand to
    /// wide, which is kind of fake and not ideal": open means the hands 62 cm apart, each 24 cm to its own side (elbows
    /// bent is enough; it was 40 cm each, 80 apart), and the bump may come 2 s after (1.5).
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
        [Tooltip("How strong both controllers buzz at a bump (0 to 1). 0 = none.")]
        [Range(0f, 1f)]
        [SerializeField] private float rumble = 0.6f;

        [Header("Arms open, then a hit in the middle, twice (user 2026-11-30)")]
        // (New names on 2026-12-25, so the scene's older, wider numbers don't hold.)
        [Tooltip("Arms open: the hands at least this far apart, in metres, along the player's left-right (arms down at the " +
                 "sides are about 0.5, wide open 1.2 to 1.6).")]
        [Min(0.2f)]
        [SerializeField] private float handsApart = 0.62f;
        [Tooltip("... and each hand at least this far to its own side of the body's middle line, in metres.")]
        [Min(0.05f)]
        [SerializeField] private float eachOut = 0.24f;
        [Tooltip("The hit must come within this many seconds after the arms were last open.")]
        [Min(0.2f)]
        [SerializeField] private float bumpWithin = 2f;
        [Tooltip("The second hit (arms opened again in between) must come within this many seconds of the first.")]
        [Min(0.5f)]
        [SerializeField] private float secondHitSeconds = 3f;
        [Tooltip("How far off the player's left-right the fists may meet, in degrees (0 = exactly side by side).")]
        [Range(10f, 90f)]
        [SerializeField] private float sideAngle = 40f;
        [Tooltip("How straight each hand must come at the other: the share of its speed that goes towards the other fist " +
                 "(1 = straight at it). Keeps punches that brush the other fist from counting.")]
        [Range(0f, 1f)]
        [SerializeField] private float aimShare = 0.5f;
        [Tooltip("The fists must meet within this far left or right of the middle of the body, in metres.")]
        [Min(0.05f)]
        [SerializeField] private float middleWidth = 0.2f;
        [Tooltip("How far in front of the eyes the fists must meet, in metres: x nearest, y farthest.")]
        [SerializeField] private Vector2 frontReach = new(0.1f, 0.65f);
        [Tooltip("How far below the eyes the fists must meet, in metres: x highest (chin), y lowest (belly).")]
        [SerializeField] private Vector2 belowEyes = new(0.05f, 0.75f);

        [Header("The second bump: easier (user 2026-12-16)")]
        [Tooltip("After the first bump, the fists only need to come this far apart again (metres between them; the arms " +
                 "open wide counts too) before the second.")]
        [Min(0.05f)]
        [SerializeField] private float secondApart = 0.2f;
        [Tooltip("The second bump's Touch Gap, Aim Share, Side Angle and Middle Width (looser than the first's).")]
        [SerializeField] private float secondTouchGap = 0.06f;
        [Range(0f, 1f)]
        [SerializeField] private float secondAimShare = 0.25f;
        [Range(10f, 90f)]
        [SerializeField] private float secondSideAngle = 60f;
        [Min(0.05f)]
        [SerializeField] private float secondMiddleWidth = 0.3f;
        [Tooltip("The second bump's Front Reach and Below Eyes (looser than the first's).")]
        [SerializeField] private Vector2 secondFrontReach = new(0.05f, 0.8f);
        [SerializeField] private Vector2 secondBelowEyes = new(0f, 0.9f);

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
        // The arms were open wide (and not used up by a bump since), last seen open at Opened At.
        private bool armsOpened;
        private float openedAt = -100f;
        // After a first bump: the fists came Second Apart apart again since (the second bump's way in).
        private bool apartAgain;
        private bool wasPaused;
        // Why the last touch didn't count (for tests): "" when it did.
        private string miss = "";

        /// <summary>Why the last touch of the fists didn't count ("" when it did), for tests.</summary>
        public string LastMiss => miss;

        /// <summary>Both arms are open wide right now (for tests).</summary>
        public bool ArmsOpenNow { get; private set; }

        /// <summary>The first bump counted and the second one still has time (the notice's first clover mark).</summary>
        public static bool FirstDone { get; private set; }

        /// <summary>Raised at every fist bump.</summary>
        public static event Action Bumped;

        /// <summary>Raised at the second of two fist bumps in a row.</summary>
        public static event Action DoubleBumped;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            FirstDone = false;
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

        // The open arms and a first bump are forgotten: the double bump starts over.
        private void Forget()
        {
            touching = false;
            armsOpened = false;
            apartAgain = false;
            lastBump = -100f;
        }

        private void OnDisable() => FirstDone = false;

        private void Update()
        {
            Watch();
            FirstDone = Time.unscaledTime - lastBump <= secondHitSeconds;
        }

        private void Watch()
        {
            var a = fists[0];
            var b = fists[1];
            // A menu opened or closed, or a controller lost its place: a half-made double bump doesn't carry over.
            var feedback = HandsFeedbackSettings.I;
            if (feedback != null && feedback.freshGesture)
            {
                bool paused = Game.Menus.PauseMenu.IsPaused;
                bool lost = HandTracking.Lost(true) || HandTracking.Lost(false);
                if (paused != wasPaused || lost) Forget();
                wasPaused = paused;
                if (lost) return;
            }
            if (a == null || b == null || !a.isActiveAndEnabled || !b.isActiveAndEnabled)
            {
                touching = false;
                return;
            }
            // Arms open (fists made or not): remembered until a bump uses it up.
            ArmsOpenNow = ArmsOpen(a, b);
            if (ArmsOpenNow)
            {
                armsOpened = true;
                openedAt = Time.unscaledTime;
            }
            if (!a.IsMadeFist || !b.IsMadeFist)
            {
                touching = false;
                return;
            }

            var between = b.Knuckles - a.Knuckles;
            float gap = between.magnitude - a.BallSize - b.BallSize;
            // A first bump just counted: the second one is easier (see The Second Bump).
            bool second = Time.unscaledTime - lastBump <= secondHitSeconds;
            if (second && gap >= secondApart) apartAgain = true;
            float touchAt = second ? secondTouchGap : touchGap;
            if (touching)
            {
                if (gap > touchAt + PartGap) touching = false;
                return;
            }
            if (gap > touchAt) return;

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
            float aim = second ? secondAimShare : aimShare;
            if (aIn < aim * a.HandVelocity.magnitude || bIn < aim * b.HandVelocity.magnitude)
            {
                miss = "a hand came in at a slant";
                return;
            }
            miss = InFrontOfChest(a, b, second);
            if (miss.Length > 0) return;
            bool opened = armsOpened && Time.unscaledTime - openedAt <= bumpWithin;
            if (second ? !opened && !apartAgain : !opened)
            {
                miss = second ? "fists not pulled apart first" : "arms not opened first";
                return;
            }
            // This bump uses the open arms up: the next one needs them opened again.
            armsOpened = false;
            apartAgain = false;

            if (rumble > 0f)
            {
                a.Buzz(rumble, 0.08f);
                b.Buzz(rumble, 0.08f);
            }
            Bumped?.Invoke();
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

        // The player's flat forward and right (from the head), false when there's no camera.
        private static bool Body(out Transform head, out Vector3 forward, out Vector3 right)
        {
            head = Camera.main != null ? Camera.main.transform : null;
            forward = right = Vector3.zero;
            if (head == null) return false;
            forward = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.0001f) forward = Vector3.ProjectOnPlane(head.up, Vector3.up);
            if (forward.sqrMagnitude < 0.0001f) return false;
            forward.Normalize();
            right = Vector3.Cross(Vector3.up, forward);
            return true;
        }

        // Both arms open: one hand out to the player's left, the other to the right (Each Out), Hands Apart between them.
        private bool ArmsOpen(Fist a, Fist b)
        {
            if (!Body(out var head, out _, out var right)) return false;
            float sideA = Vector3.Dot(a.Knuckles - head.position, right), sideB = Vector3.Dot(b.Knuckles - head.position, right);
            return sideA * sideB < 0f && Mathf.Abs(sideA) >= eachOut && Mathf.Abs(sideB) >= eachOut &&
                   Mathf.Abs(sideA - sideB) >= handsApart;
        }

        // Where the hit must be (user 2026-11-30): the fists side by side along the player's left-right, meeting in the
        // middle in front of the chest. "" when it holds, else what's off.
        // (The second bump: its own, looser numbers.)
        private string InFrontOfChest(Fist a, Fist b, bool second)
        {
            if (!Body(out var head, out var forward, out var right)) return "";
            var between = b.Knuckles - a.Knuckles;
            float angle = second ? secondSideAngle : sideAngle, width = second ? secondMiddleWidth : middleWidth;
            var reach = second ? secondFrontReach : frontReach;
            var below = second ? secondBelowEyes : belowEyes;
            if (Mathf.Min(Vector3.Angle(between, right), Vector3.Angle(between, -right)) > angle) return "not side by side";
            var meet = (a.Knuckles + b.Knuckles) * 0.5f - head.position;
            float side = Vector3.Dot(meet, right), ahead = Vector3.Dot(meet, forward), down = -meet.y;
            if (Mathf.Abs(side) > width) return "not in the middle";
            if (ahead < reach.x || ahead > reach.y || down < below.x || down > below.y) return "not in front of the chest";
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
