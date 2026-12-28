using System;
using UnityEngine;

namespace Game.Runner
{
    /// <summary>
    /// How hard the back road is, by distance only (docs/429-Endless-Runner.md, 2026-12-24): one table of points, blended
    /// between them. A row reads it at its own road metres; the giant, the carry and the stumbles at the furthest the player
    /// got. Never by time, score or candies. Assets/Resources/Back Road Pacing.asset (Tools > 429 Game > Runner > Back Road
    /// Pacing); without the asset the numbers below count.
    /// New Pacing off: the pacing as before (Back Road Runner's and Runner Giant's own numbers, by the clock).
    /// </summary>
    [CreateAssetMenu(menuName = "429 Game/Back Road Pacing", fileName = "Back Road Pacing")]
    public class RunnerPacing : ScriptableObject
    {
        [Serializable]
        public struct Point
        {
            public float metres;
            [Header("Rows")]
            [Tooltip("Metres from one barrel row to the next (never under Dodge Seconds at top speed).")]
            public float rowGap;
            [Tooltip("Chance a row leaves one lane open (else two).")]
            [Range(0f, 1f)] public float oneLane;
            [Tooltip("Most one-lane rows in a row ...")]
            public float toughRun;
            [Tooltip("... then at least this many easy ones, a little further apart.")]
            public float easyRun;
            [Tooltip("Metres between the trail's candies.")]
            public float candyStep;
            [Header("Player")]
            [Tooltip("The road's carry: 0 = Carry Speed, 1 = Carry Max Speed.")]
            [Range(0f, 1f)] public float carry;
            [Tooltip("A bump leaves this share of the speed ...")]
            [Range(0f, 1f)] public float stumbleShare;
            [Tooltip("... for this many seconds.")]
            public float stumbleSeconds;
            [Header("Giant")]
            [Tooltip("Metres he lands behind a player who runs well. Under about 6 past 1,000 m he catches even a clean run.")]
            public float follow;
            [Tooltip("Once he can catch: the slowest he comes on, metres a second.")]
            public float chaseSpeed;
            [Tooltip("Too close after a bump, he drops back at most this fast, metres a second.")]
            public float fallBack;
            [Header("Bugs")]
            [Tooltip("Chance a row that can blow up does.")]
            [Range(0f, 1f)] public float blastChance;
            [Tooltip("Seconds between two blasts, at least.")]
            public float blastEvery;
            [Tooltip("Bugs out of one blast.")]
            public float bugs;
            [Tooltip("Seconds between coming through a row and meeting the bug.")]
            public float bugDodge;
        }

        [Tooltip("On: the table below. Off: the pacing as before, by the clock.")]
        [SerializeField] private bool newPacing = true;

        [Header("By distance (blended between the points)")]
        [SerializeField] private Point[] points = Table();

        [Header("Safe at first")]
        [Tooltip("No catch before this many metres ...")]
        [Min(0f)] public float safeMetres = 250f;
        [Tooltip("... then he closes in over this many more ...")]
        [Min(0f)] public float blendMetres = 50f;
        [Tooltip("... and roars at least this many seconds before he can catch.")]
        [Min(0f)] public float warnSeconds = 3f;
        [Tooltip("While it's safe he lands at least this much further off than a catch, in metres.")]
        [Min(0f)] public float safeMargin = 3f;
        [Tooltip("The road's red lights and the rumble at this share while it's safe.")]
        [Range(0f, 1f)] public float safeThreat = 0.35f;
        [Tooltip("He trips behind the player the first time here, in metres (the stumble gag).")]
        [Min(0f)] public float firstTrip = 45f;

        [Header("Rows")]
        [Tooltip("After every this many metres ...")]
        [Min(20f)] public float clearEvery = 100f;
        [Tooltip("... this much road has candies only.")]
        [Min(0f)] public float clearMetres = 15f;
        [Tooltip("Metres between the candies there.")]
        [Min(0.4f)] public float clearCandyStep = 1.2f;
        [Tooltip("The open lane may jump right across the road from here on (only with Far Jump Seconds to do it).")]
        [Min(0f)] public float farJumpsFrom = 500f;
        [Tooltip("An easy stretch's rows are this many times further apart (after a tough run of two or more).")]
        [Min(1f)] public float easyGap = 1.25f;
        [Tooltip("Row gaps vary by this much either way, in metres.")]
        [Min(0f)] public float jitter = 1f;

        [Header("Bugs")]
        [Tooltip("No barrel blows up before this many metres.")]
        [Min(0f)] public float blastFrom = 500f;
        [Tooltip("The barrels shake this long before they blow up, in seconds.")]
        [Min(0f)] public float blastWarn = 0.6f;

        [Header("Bumps")]
        [Tooltip("The puff off a barrel bumped (pooled). Empty: none.")]
        public GameObject bumpPuff;
        [Min(0f)] public float bumpPuffSize = 0.8f;
        [Tooltip("How far a bumped barrel tips, in degrees ...")]
        [Range(0f, 30f)] public float wobbleDegrees = 12f;
        [Tooltip("... and for how long it wobbles, in seconds.")]
        [Min(0.05f)] public float wobbleSeconds = 0.7f;

        [Header("Riddle gates (plan/game/429-Runner-Riddle-Gates.md)")]
        [Tooltip("On: now and then a castle wall with a picture riddle and three doors (only the run by itself). Off: none, " +
                 "and everything is as it was without them.")]
        [SerializeField] private bool riddles;
        public RiddleRules riddle = new();

        /// <summary>Whether a run starting now has riddle walls (the road by itself; the switch on; their look there).</summary>
        public bool Riddles
        {
            get
            {
#if UNITY_EDITOR
                if (RiddlesHere >= 0) return RiddlesHere == 1 && riddle != null && riddle.look != null;
#endif
                return riddles && riddle != null && riddle.look != null;
            }
        }

        /// <summary>The plan's table (docs/429-Endless-Runner.md, part 3).</summary>
        public static Point[] Table() => new[]
        {
            new Point { metres = 0f, rowGap = 18f, oneLane = 0f, toughRun = 1f, easyRun = 1f, candyStep = 1.8f, carry = 0f, stumbleShare = 0.8f, stumbleSeconds = 0.3f, follow = 14f, chaseSpeed = 0f, fallBack = 2f, blastChance = 0f, blastEvery = 12f, bugs = 1f, bugDodge = 1.2f },
            new Point { metres = 100f, rowGap = 17f, oneLane = 0f, toughRun = 1f, easyRun = 1f, candyStep = 1.8f, carry = 0.5f, stumbleShare = 0.8f, stumbleSeconds = 0.3f, follow = 12f, chaseSpeed = 0f, fallBack = 2f, blastChance = 0f, blastEvery = 12f, bugs = 1f, bugDodge = 1.2f },
            new Point { metres = 250f, rowGap = 15f, oneLane = 0f, toughRun = 1f, easyRun = 1f, candyStep = 1.8f, carry = 1f, stumbleShare = 0.8f, stumbleSeconds = 0.3f, follow = 9f, chaseSpeed = 1.6f, fallBack = 1.8f, blastChance = 0f, blastEvery = 12f, bugs = 1f, bugDodge = 1.2f },
            new Point { metres = 500f, rowGap = 13f, oneLane = 0.45f, toughRun = 1f, easyRun = 1f, candyStep = 1.8f, carry = 1f, stumbleShare = 0.6f, stumbleSeconds = 0.5f, follow = 7.5f, chaseSpeed = 2.6f, fallBack = 1.4f, blastChance = 0.15f, blastEvery = 12f, bugs = 1f, bugDodge = 1.2f },
            new Point { metres = 1000f, rowGap = 10f, oneLane = 0.65f, toughRun = 2f, easyRun = 2f, candyStep = 1.8f, carry = 1f, stumbleShare = 0.35f, stumbleSeconds = 0.7f, follow = 7f, chaseSpeed = 3.5f, fallBack = 1f, blastChance = 0.2f, blastEvery = 12f, bugs = 1f, bugDodge = 1f },
            new Point { metres = 1600f, rowGap = 8f, oneLane = 0.75f, toughRun = 4f, easyRun = 2f, candyStep = 1.8f, carry = 1f, stumbleShare = 0.35f, stumbleSeconds = 0.7f, follow = 6.5f, chaseSpeed = 4.2f, fallBack = 0.6f, blastChance = 0.35f, blastEvery = 7f, bugs = 2f, bugDodge = 0.8f },
        };

        /// <summary>The numbers at these metres (the last point's from there on).</summary>
        public Point At(float metres)
        {
            if (points == null || points.Length == 0) points = Table();
            if (metres <= points[0].metres) return points[0];
            for (int i = 1; i < points.Length; i++)
            {
                if (metres >= points[i].metres) continue;
                var a = points[i - 1];
                var b = points[i];
                return Blend(a, b, Mathf.InverseLerp(a.metres, b.metres, metres), metres);
            }
            return points[points.Length - 1];
        }

        private static Point Blend(in Point a, in Point b, float t, float metres) => new()
        {
            metres = metres,
            rowGap = Mathf.Lerp(a.rowGap, b.rowGap, t),
            oneLane = Mathf.Lerp(a.oneLane, b.oneLane, t),
            toughRun = Mathf.Lerp(a.toughRun, b.toughRun, t),
            easyRun = Mathf.Lerp(a.easyRun, b.easyRun, t),
            candyStep = Mathf.Lerp(a.candyStep, b.candyStep, t),
            carry = Mathf.Lerp(a.carry, b.carry, t),
            stumbleShare = Mathf.Lerp(a.stumbleShare, b.stumbleShare, t),
            stumbleSeconds = Mathf.Lerp(a.stumbleSeconds, b.stumbleSeconds, t),
            follow = Mathf.Lerp(a.follow, b.follow, t),
            chaseSpeed = Mathf.Lerp(a.chaseSpeed, b.chaseSpeed, t),
            fallBack = Mathf.Lerp(a.fallBack, b.fallBack, t),
            blastChance = Mathf.Lerp(a.blastChance, b.blastChance, t),
            blastEvery = Mathf.Lerp(a.blastEvery, b.blastEvery, t),
            bugs = Mathf.Lerp(a.bugs, b.bugs, t),
            bugDodge = Mathf.Lerp(a.bugDodge, b.bugDodge, t),
        };

        /// <summary>How real the chase is at these metres: 0 (safe) to 1 (he can catch, once he has roared).</summary>
        public float Danger(float metres) =>
            blendMetres > 0f ? Mathf.Clamp01((metres - safeMetres) / blendMetres) : metres >= safeMetres ? 1f : 0f;

        /// <summary>Whether a landing may catch: past the safe metres and the blend, and long enough after the roar.</summary>
        public bool CanCatch(float metres, float sinceRoar) => Danger(metres) >= 1f && sinceRoar >= warnSeconds;

        /// <summary>The closest he may land to the player while he can't catch, metres (reach: how close a catch is).</summary>
        public float KeepOff(float metres, float reach) => reach + Mathf.Max(0.5f, safeMargin * (1f - Danger(metres)));

        // ---------- the asset, and old against new ----------

        public const string ResourcePath = "Back Road Pacing";
        private static RunnerPacing shared;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            shared = null;
#if UNITY_EDITOR
            RiddlesHere = -1;
#endif
        }

        /// <summary>The table (its defaults when there's no asset).</summary>
        public static RunnerPacing I
        {
            get
            {
                if (shared != null) return shared;
                shared = Resources.Load<RunnerPacing>(ResourcePath);
                if (shared == null)
                {
                    shared = CreateInstance<RunnerPacing>();
                    shared.hideFlags = HideFlags.HideAndDontSave;
                }
                return shared;
            }
        }

        /// <summary>The table for a run starting now, or null for the pacing as before.</summary>
        public static RunnerPacing ForThisRun()
        {
#if UNITY_EDITOR
            if (UnityEditor.EditorPrefs.GetBool(OldKey, false)) return null;
#endif
            return I.newPacing ? I : null;
        }

#if UNITY_EDITOR
        /// <summary>This Editor plays the old pacing, to compare (never in a build).</summary>
        public const string OldKey = "429.BackRoad.OldPacing";
        /// <summary>Tests: the riddle walls off (0) or on (1) here whatever the asset says; -1: as it says.</summary>
        public static int RiddlesHere = -1;
#endif
    }
}
