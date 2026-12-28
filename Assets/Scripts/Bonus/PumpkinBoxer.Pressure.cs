using System;
using System.Collections.Generic;
using Game.Combat;
using UnityEngine;

namespace Game.Bonus
{
    /// <summary>
    /// The boxing club's Expert, a trial (plan/game/429-Gate2-Pressure-and-Gate3-Smash.md, 2026-12-28): he keeps punching while he
    /// is being punched. Only a fight of the club sets Pressure (Gate Games, Expert Trial); every other game has none, and then
    /// nothing here does anything.
    /// - A head hit counts double once for each punch of his: while he winds up or throws, or in the opening a parry made.
    /// - Punched as he winds up he loses that punch, but not the next one too: that one he throws whatever comes, and it glows more. It
    ///   can be dodged, blocked and parried as ever, and every hit on him still counts.
    /// - Two punches quickly after each other at the same place on his head: both gloves close before his face for a moment, his
    ///   body is open. A punch on them, and he may answer with a jab, or a step in and a hook.
    /// - Hit with his back near the ropes, he steps round the player instead of standing there.
    /// - Minute one: straight at the player. Two: he remembers where he was hit. Three: mixed up, with feints.
    /// Everything he knows is what has already happened to him: never where a hand is now, never what the player is about to do.
    /// </summary>
    public partial class PumpkinBoxer
    {
        [Serializable]
        public class PressureRules
        {
            [Tooltip("He is in the trial's rules for this many times his Expert's knockdown (Pumpkin Man's 7 x 1.8). It takes the place " +
                     "of the arena's Arena Tougher, it's never put on top of it.")]
            [Range(1f, 3f)] public float tougher = 1.5f;
            [Tooltip("Head hits count double only as he winds up or throws, or after a parry, once for each of his punches. Off: as before.")]
            public bool oncePerPunch = true;
            [Tooltip("How many of his wind-ups in a row the player can punch away before one goes through. 0: all of them, as before.")]
            [Range(0, 5)] public int cutsInARow = 1;
            [Tooltip("How long he stands open after a wind-up of his was punched away (0.7 before).")]
            [Range(0.2f, 1f)] public float cutOpen = 0.3f;
            [Tooltip("A punch of a combination was blocked, caught or dodged: how often he throws the next one all the same. (Before: the combination ended there, " +
                     "and he stood open.) A parry, a stumble or a missed haymaker always ends it.")]
            [Range(0f, 1f)] public float keepGoing = 0.75f;
            [Tooltip("His openings after a punch that was blocked, caught or dodged, times this.")]
            [Range(0.3f, 1f)] public float openTimes = 0.6f;
            [Tooltip("His opening after a parry (1 second before), times this.")]
            [Range(0.3f, 1f)] public float parryTimes = 0.75f;
            [Tooltip("Seconds from the end of an opening to his next attack's start (0.35 before).")]
            [Range(0f, 1f)] public float afterOpen = 0.12f;
            [Tooltip("Three hits on his body: his gloves drop this long (1.5 before), and not again for so many seconds.")]
            [Range(0.3f, 2f)] public float bodyOpen = 0.8f;
            [Range(0f, 10f)] public float bodyRest = 5f;

            [Header("His gloves close")]
            [Tooltip("So many punches at the same place on his head (Same Line, metres apart at most), each within so many seconds of the last. 0: never.")]
            [Range(0, 6)] public int closeAfter = 2;
            [Range(0.2f, 2f)] public float closeWithin = 0.8f;
            [Range(0.05f, 0.5f)] public float sameLine = 0.14f;
            [Tooltip("How long they stay closed, and how long till they may close again.")]
            [Range(0.3f, 2.5f)] public float closeSeconds = 1.1f;
            [Range(0.5f, 8f)] public float closeRest = 2.2f;
            [Tooltip("A punch on the closed gloves: how often he answers it.")]
            [Range(0f, 1f)] public float answers = 0.8f;
            [Tooltip("As they close he waits this long himself: the player's next punch meets the gloves, and he answers that.")]
            [Range(0f, 1f)] public float closedWait = 0.35f;

            [Header("His punches")]
            [Tooltip("Minute one: straight at the player. Two: other combinations, he learns where he's hit. Three: mixed up, with feints. Off: his own from the first minute on.")]
            public bool minutes = true;
            [Tooltip("The wait between his attacks, times this, in minutes one, two and three.")]
            public Vector3 waits = new(0.2f, 0.25f, 0.25f);
            [Tooltip("The longest he takes to step in before the first punch (0.3 before).")]
            [Range(0.1f, 0.3f)] public float stepSeconds = 0.18f;
            [Tooltip("The longest he waits for the player's next punch to go into the gap after it (1.2 seconds before).")]
            [Range(0f, 1.2f)] public float gapWait = 0.25f;
            [Tooltip("The first wait after he gets up (0.8 before).")]
            [Range(0.1f, 1.5f)] public float upAgain = 0.35f;
            [Tooltip("Seconds between two of his taunts (each a free shot).")]
            public Vector2 taunts = new(16f, 24f);
            [Tooltip("The shortest wind-up of a punch that follows another (seconds): its glow must be seen.")]
            [Range(0.2f, 0.6f)] public float shortestTell = 0.28f;
            [Tooltip("After so many of his punches landed in a row he lets the player get their breath: this long. 0: never.")]
            [Range(0, 6)] public int mercyAfter = 3;
            [Range(0f, 2f)] public float mercySeconds = 0.8f;

            [Header("Near the ropes")]
            [Tooltip("Hit there, he goes round the player this many degrees. 0: never.")]
            [Range(0f, 60f)] public float ropeStep = 40f;
        }

        private static readonly string[][] MinuteCombos =
        {
            new[] { "RS LH", "LS RS LH", "LH RS LH", "RS LH RS", "LH RS LH RS" },
            new[] { "RS LH RS", "LJ RS LH", "LH RS LH", "LJ LJ RS", "LS RH LS RH", "RY" },
            new[] { "LJ RS LH", "LH RU LH", "LS RS", "LJ RH LS RH", "RJ LS RH", "LJ LJ RS LH", "RY" },
        };
        private static readonly Step[] AnswerJabL = Read(new[] { "LJ" })[0], AnswerJabR = Read(new[] { "RJ" })[0];
        private static readonly Step[] AnswerHookL = Read(new[] { "LH" })[0], AnswerHookR = Read(new[] { "RH" })[0];

        private PressureRules pressure;
        // The punch of his (Punches) and the laugh whose double was taken; wind-ups cut in a row.
        private int doubledFor = -1, cuts, pressedMinute, landedRun;
        private float landedRunAt = -99f;
        // The punches at his head: where the last one came (his own left and right, up), when, how many there in a row.
        private Vector2 lineAt;
        private float lineWhen = -99f, closedUntil, nextClosedAt, ropeUntil;
        private int lineRun;
        private bool moreToCome;
        private float nextLowAt;
        private float ownCircle;

        /// <summary>The club's Expert trial, or null: as ever. Set it before Begin, after Difficulty, Way and Steady.</summary>
        public PressureRules Pressure
        {
            get => pressure;
            set
            {
                PunchEnded -= OnPressedPunch;
                KnockedDown -= OnPressedDown;
                pressure = value;
                UseStyle();
                if (pressure == null) return;
                PunchEnded += OnPressedPunch;
                KnockedDown += OnPressedDown;
                pressedMinute = 0;
                PressMinute();
            }
        }

        /// <summary>For tests: his wind-ups that were punched away, those that went on through a punch, the times his gloves closed,
        /// his answers from behind them, and his steps round from the ropes.</summary>
        public int Cuts { get; private set; }
        public int WentThrough { get; private set; }
        public int GlovesClosed { get; private set; }
        public int Answers { get; private set; }
        public int RopeSteps { get; private set; }

        private bool GlovesAreClosed => pressure != null && Time.time < closedUntil;

        // His fight for this minute (Pace): only his combinations and his waits, never his breath, his daze or his guard.
        private void PressMinute()
        {
            if (pressure == null || pressedMinute == round) return;
            pressedMinute = round;
            int m = Mathf.Clamp(round, 1, 3) - 1;
            style.tauntEvery = pressure.taunts;
            ownCircle = style.circle;
            if (!pressure.minutes) return;
            if (manner == Manner.Brawler) combos = Read(MinuteCombos[m]);
            // (Minute one has no tricks; three has them all.)
            if (m == 0)
            {
                style.feintEvery = Vector2.zero;
                style.fakeChance = new[] { 0f };
            }
            else
            {
                var own = Shaped(devil);
                style.feintEvery = m == 1 ? own.feintEvery * 2.5f : own.feintEvery;
                style.fakeChance = m == 1 ? Times(own.fakeChance, 0.5f) : own.fakeChance;
            }
            nextFeintAt = Time.time + Every(style.feintEvery);
        }

        private float WaitTimes => pressure == null ? 1f : Mathf.Clamp(round, 1, 3) switch { 1 => pressure.waits.x, 2 => pressure.waits.y, _ => pressure.waits.z };

        private float AfterOpen => pressure == null ? 0.35f : pressure.afterOpen;
        private float AfterLow => pressure == null ? 0.3f : pressure.afterOpen;

        // His gloves drop from hits on his body: how long, and whether they may.
        private float LowNow => pressure == null ? LowFor : pressure.bodyOpen;
        private bool MayDrop()
        {
            if (pressure == null) return true;
            if (Time.time < nextLowAt) return false;
            nextLowAt = Time.time + pressure.bodyOpen + pressure.bodyRest;
            return true;
        }

        private float StepMost => pressure == null ? 0.3f : pressure.stepSeconds;
        private float GapWait => pressure == null ? 1.2f : pressure.gapWait;
        // A punch was stopped, not parried: on with the combination, or open for a moment (less long than before)?
        private float OpenAfter(float seconds, bool ends)
        {
            if (pressure == null) return seconds;
            return !ends && moreToCome && UnityEngine.Random.value < pressure.keepGoing ? 0f : seconds * pressure.openTimes;
        }

        private float ParryTimes => pressure == null ? 1f : pressure.parryTimes;

        private float ShortestFollow => pressure == null ? ShortestWindUp : Mathf.Max(ShortestWindUp, pressure.shortestTell);

        // Double, once for each punch of his (the Clown's laugh at a miss is his own opening: that stays one).
        private bool PressedCounter() =>
            (PunchingOrParried || (manner == Manner.Clown && mode == Mode.Taunt)) && doubledFor != Punches;

        // A real punch caught him winding up: true when he throws it all the same.
        private bool GoesThrough()
        {
            if (pressure == null || pressure.cutsInARow <= 0) return false;
            if (cuts < pressure.cutsInARow)
            {
                cuts++;
                Cuts++;
                return false;
            }
            WentThrough++;
            return true;
        }

        // The punch he winds up now can't be punched away any more.
        private bool ComesThrough => pressure != null && pressure.cutsInARow > 0 && cuts >= pressure.cutsInARow;

        private void OnPressedPunch(Move move, Outcome outcome)
        {
            // (It got out: the next one can be punched away again.)
            cuts = 0;
            if (outcome != Outcome.Hit)
            {
                landedRun = 0;
                return;
            }
            landedRun = Time.time - landedRunAt < 1.2f ? landedRun + 1 : 1;
            landedRunAt = Time.time;
        }

        private void OnPressedDown(int knockdowns)
        {
            cuts = lineRun = landedRun = 0;
            closedUntil = ropeUntil = 0f;
        }

        // Enough landed in a row: the rest of this combination is dropped, and he waits a moment.
        private bool Mercy()
        {
            if (pressure == null || pressure.mercyAfter <= 0 || landedRun < pressure.mercyAfter) return false;
            landedRun = 0;
            nextActionAt = Mathf.Max(nextActionAt, Time.time + pressure.mercySeconds);
            return true;
        }

        // A punch at his head, on it or on the gloves before it, has landed (this place, this side of him).
        private void Aimed(Vector3 at)
        {
            if (pressure == null || !fighting || mode == Mode.Down || slipping) return;
            var off = at - Middle(head);
            var here = new Vector2(Vector3.Dot(off, transform.right), Vector3.Dot(off, transform.up)) / Mathf.Max(0.1f, scale);
            bool same = Time.time - lineWhen <= pressure.closeWithin && (here - lineAt).magnitude <= pressure.sameLine;
            lineRun = same ? lineRun + 1 : 1;
            lineAt = here;
            lineWhen = Time.time;
            FromTheRopes();
            if (pressure.closeAfter <= 0 || lineRun < pressure.closeAfter || Time.time < nextClosedAt || (mode != Mode.Guard && mode != Mode.Recover)) return;
            CloseGloves();
        }

        // Both gloves together before his face (seen coming together); his body is open under them.
        private void CloseGloves()
        {
            var face = Middle(head);
            bool any = false;
            foreach (var g in gloves)
            {
                if (g == null || g.free || g.broken) continue;
                var at = face + transform.forward * ((headRadius + gloveRadius * 0.85f) * scale) + transform.right * (g.side * gloveRadius * 0.8f * scale);
                g.blockLocal = transform.InverseTransformPoint(at);
                g.blockUntil = Time.time + pressure.closeSeconds;
                any = true;
            }
            if (!any) return;
            lineRun = 0;
            closedUntil = Time.time + pressure.closeSeconds;
            nextClosedAt = closedUntil + pressure.closeRest;
            nextActionAt = Mathf.Max(nextActionAt, Time.time + pressure.closedWait);
            GlovesClosed++;
        }

        // A block of his is over: closed gloves answer their own way.
        private void AfterBlock(Vector3 at)
        {
            if (GlovesAreClosed) AnswerFromGloves(at);
            else MaybeCounter();
        }

        // Punched on the closed gloves: a short jab from behind them, or a step in and a hook (told by its glow as ever).
        private void AnswerFromGloves(Vector3 at)
        {
            if (!fighting || mode != Mode.Guard || routine != null || forcedNext != null || UnityEngine.Random.value >= pressure.answers) return;
            // (With the other glove than the one that was hit.)
            bool right = Vector3.Dot(at - Middle(head), transform.right) < 0f;
            bool hook = UnityEngine.Random.value < 0.45f;
            forcedNext = hook ? right ? AnswerHookR : AnswerHookL : right ? AnswerJabR : AnswerJabL;
            nextActionAt = Mathf.Min(nextActionAt, Time.time + 0.12f);
            Answers++;
        }

        // Near the end of his room he goes round the player, not back.
        private void FromTheRopes()
        {
            if (pressure.ropeStep <= 0f || Time.time < ropeUntil || mode != Mode.Guard || Flat(transform.position - home).magnitude < stayWithin * 0.7f) return;
            ropeUntil = Time.time + 5f;
            style.circle = Mathf.Max(ownCircle, pressure.ropeStep);
            Turn(true);
            RopeSteps++;
        }

        private void PressureTick()
        {
            if (pressure == null) return;
            PressMinute();
            if (ropeUntil > 0f && Time.time >= ropeUntil)
            {
                ropeUntil = 0f;
                style.circle = ownCircle;
            }
        }
    }
}
