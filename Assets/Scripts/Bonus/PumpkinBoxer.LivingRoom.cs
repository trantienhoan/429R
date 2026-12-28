using System.Collections.Generic;
using Game.Combat;
using UnityEngine;

namespace Game.Bonus
{
    /// <summary>
    /// The Living Room bonus's bout (plan/game/429-Hunt-Plan-Final.md, Step 3B, 2026-12-28): Hunt And War's Boxing. Only that
    /// bout sets Terms; Gate 2, Free Play and the player's own drawn boxer fight as ever, and so does Easy.
    /// - Expert: a head hit counts double only while he winds up or throws, or right after a parry. (Not any more just because
    ///   he stands open after his own punch, taunts or steps in.)
    /// - Hard (2026-12-28, plan/game/429-After-Overnight-Review.md): the same, and also the first head hit within Hard
    ///   Recover Seconds after a punch of his ends, landed, blocked or dodged: once for each of his punches. Every other
    ///   head hit still counts, as a plain one.
    /// - Hard: hit on the head again and again, he closes both gloves before his face for a moment: his body is open.
    /// - Expert: after the first knockdown he feints more; after the second the same hand twice running is read, and he slips
    ///   the third and comes back.
    /// </summary>
    public partial class PumpkinBoxer
    {
        private Adventure.HuntSettings.Boxing terms;
        private readonly Queue<float> headHitsAt = new();
        private float nextCloseAt, nextRepeatAt;
        // Hard: till then the first head hit still counts double for his last punch.
        private float recoverBonusUntil;

        /// <summary>This bout's own terms, or null: as ever. Set it before Begin, after Difficulty.</summary>
        public Adventure.HuntSettings.Boxing Terms
        {
            get => terms;
            set => terms = value;
        }

        private bool ExpertTerms => terms != null && level == Level.Devil;
        private bool HardCounters => terms != null && level == Level.Hard && terms.hardCounters;

        /// <summary>For tests: times he closed his gloves, and times he read the same hand.</summary>
        public int CloseUps { get; private set; }
        public int RepeatsRead { get; private set; }
        /// <summary>For tests: head hits that counted double only because his punch had just ended (Hard).</summary>
        public int RecoverCounters { get; private set; }

        // A head hit now counts double.
        private bool CounterNow()
        {
            // (The boxing club's Expert trial: once for each punch of his. See .Pressure.)
            if (pressure != null && pressure.oncePerPunch) return PressedCounter();
            if (ExpertTerms && terms.expertCounters) return PunchingOrParried;
            if (HardCounters) return PunchingOrParried || Time.time < recoverBonusUntil;
            return mode == Mode.Open || mode == Mode.Taunt || mode == Mode.WindUp || mode == Mode.Throw ||
                   mode == Mode.Recover || stepping ||
                   (mode == Mode.LowGuard && (!winded || Time.time < counterUntil));
        }

        private bool PunchingOrParried => mode == Mode.WindUp || mode == Mode.Throw || Time.time < parryOpenUntil;

        // Hard: his punch is over. (Parried, he's open for counters anyway, and longer.)
        private void RecoveryBegins(Outcome outcome)
        {
            if (HardCounters) recoverBonusUntil = outcome == Outcome.Parried ? 0f : Time.time + terms.hardRecoverSeconds;
        }

        // A head hit that counts double uses up his last punch's bonus (Hard; the club's trial). Call it before the hit changes what he's doing.
        private void SpendRecovery()
        {
            doubledFor = Punches;
            if (Time.time < recoverBonusUntil && !PunchingOrParried) RecoverCounters++;
            recoverBonusUntil = 0f;
        }

        // Hard: head hits on end close his gloves (both, seen coming together before his face).
        private void MaybeCloseUp()
        {
            if (terms == null || level != Level.Hard || terms.hardCloseAfter <= 0) return;
            headHitsAt.Enqueue(Time.time);
            while (headHitsAt.Count > 0 && Time.time - headHitsAt.Peek() > terms.hardCloseWithin) headHitsAt.Dequeue();
            if (headHitsAt.Count < terms.hardCloseAfter || Time.time < nextCloseAt || (mode != Mode.Guard && mode != Mode.Recover)) return;
            var face = Middle(head);
            foreach (var g in gloves)
            {
                if (g == null || g.free || g.broken) continue;
                var at = face + transform.forward * ((headRadius + gloveRadius * 0.85f) * scale) + transform.right * (g.side * gloveRadius * 0.8f * scale);
                g.blockLocal = transform.InverseTransformPoint(at);
                g.blockUntil = Time.time + terms.hardCloseSeconds;
            }
            headHitsAt.Clear();
            nextCloseAt = Time.time + terms.hardCloseSeconds + terms.hardCloseRest;
            nextActionAt = Mathf.Max(nextActionAt, Time.time + terms.hardCloseSeconds * 0.6f);
            CloseUps++;
        }

        private float FeintTimes => ExpertTerms && Knockdowns >= 1 ? terms.expertFeints : 1f;

        // Expert, knocked down twice: the third punch running from one hand is slipped, and he comes back.
        private bool ReadsRepeat(Fist fist)
        {
            if (!ExpertTerms || !terms.expertReads || Knockdowns < 2 || Time.time < nextRepeatAt || habit.Count < 3) return false;
            for (int i = habit.Count - 3; i < habit.Count; i++) if (habit[i] != fist) return false;
            nextRepeatAt = Time.time + terms.expertReadRest;
            RepeatsRead++;
            return true;
        }
    }
}
