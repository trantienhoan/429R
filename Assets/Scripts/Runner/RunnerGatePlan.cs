using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Runner
{
    /// <summary>
    /// The riddle gates' numbers (plan/game/429-Runner-Riddle-Gates.md, 2026-12-26), in the Back Road Pacing asset under
    /// Riddles. Riddles off there: no gate, and the road is what it was.
    /// </summary>
    [Serializable]
    public class RiddleRules
    {
        [Header("Where")]
        [Tooltip("The first wall stands about here, in metres.")]
        [Min(120f)] public float firstWall = 150f;
        [Tooltip("Metres from one wall to the next, least and most (more when the 100 m candies or the giant's roar are in the way).")]
        public Vector2 every = new(120f, 180f);
        [Header("Time to read, at top speed (seconds)")]
        [Min(4f)] public float readFrom100 = 6f;
        [Min(4f)] public float readFrom300 = 5.5f;
        [Min(4f)] public float readFrom600 = 5f;
        [Min(4f)] public float readFrom1000 = 4.5f;
        [Tooltip("Seconds without a barrel before the question is up.")]
        [Min(0f)] public float settle = 0.5f;
        [Tooltip("Seconds after the wall before the next row (never less than Far Jump Seconds).")]
        [Min(0.5f)] public float after = 2.4f;
        [Tooltip("The answer counts this far before the wall, in metres, so the door is gone before the eyes are there.")]
        [Range(0.6f, 2f)] public float early = 1.1f;
        [Tooltip("The lane shown changes only this far past the line between two, in metres.")]
        [Range(0f, 0.2f)] public float hold = 0.05f;
        [Header("Fair, or the wall just goes")]
        [Tooltip("The question was up at least this long ...")]
        [Min(0f)] public float leastUp = 4f;
        [Tooltip("... and in view, with no bug on the face, this long.")]
        [Min(0f)] public float leastSeen = 2f;
        [Tooltip("Decided this many seconds before the wall.")]
        [Min(0.2f)] public float lastCall = 1.2f;
        [Header("After it")]
        [Tooltip("The candies of a right answer lie from ... to ... metres past the wall.")]
        public Vector2 treats = new(2.5f, 9f);
        [Tooltip("The road's own candies go on this far past it.")]
        [Min(9f)] public float resume = 10.5f;
        [Tooltip("Candies behind every right door (user 2026-12-26: \"put more candies behind the right doors\"; a wall takes " +
                 "about this many off the road).")]
        [Range(1, 24)] public int candies = 18;
        [Tooltip("... and behind the third right one in a row.")]
        [Range(1, 24)] public int moreCandies = 22;
        [Header("Look (Tools > 429 Game > Runner > Riddle Gates > Set Up)")]
        public RiddleGateLook look;

        public float Read(float metres) =>
            Mathf.Max(4f, metres < 300f ? readFrom100 : metres < 600f ? readFrom300 : metres < 1000f ? readFrom600 : readFrom1000);
    }

    /// <summary>
    /// Where the riddle walls stand, by road metres, ahead of everything else: Runner Rows keeps its barrels and candies out of
    /// a wall's stretch. No scene in it, so the road test runs hundreds of roads with the very same rules.
    /// - The question isn't up before the 100 m candies are past, nor while the giant's roar comes; the next 100 m candies
    ///   start after the wall's own stretch.
    /// - A place that doesn't fit is given up for the next that does: walls are never closer than Every's least.
    /// </summary>
    public class RunnerGatePlan
    {
        public struct Gate
        {
            public int id;
            /// <summary>Road metres: the wall, where the answer counts, where the question is up, and the stretch without barrels.</summary>
            public float s, plane, readFrom, clearFrom, clearTo;
            /// <summary>The road's own candies go on here.</summary>
            public float resume;
            public float seconds, speed;
        }

        // A barrel's radius and a bit.
        private const float Room = 0.6f;
        // After the roar the board says RUN! for this long.
        private const float RoarSeconds = 2.5f;

        public readonly RiddleRules rules;
        private readonly RunnerPacing pacing;
        private readonly List<Gate> gates = new();
        private float farJumpSeconds;
        private int seed;
        private Gate next;
        private bool have;
        private float speed;

        public RunnerGatePlan(RunnerPacing pacing)
        {
            this.pacing = pacing;
            rules = pacing.riddle;
        }

        public int Seed => seed;

        /// <summary>The walls that are fixed, near ones first (a few behind the player too).</summary>
        public IReadOnlyList<Gate> Fixed => gates;

        /// <summary>Runner Rows starts its road.</summary>
        public void Begin(int roadSeed, float farJump)
        {
            seed = unchecked((int)((uint)roadSeed * 2654435761u ^ 0x5bd1e995u));
            farJumpSeconds = farJump;
            gates.Clear();
            have = false;
            speed = 0f;
        }

        /// <summary>
        /// Where a row that would stand at s goes, with the last one at lastS: past the wall's stretch if it's in it. Between:
        /// the wall now stands between the two for good.
        /// </summary>
        public float Past(float lastS, float s, float topSpeed, out Gate between, out bool passed)
        {
            // (A faster player before a barrel is planned in its stretch: it is made longer.)
            if (!have || topSpeed > speed)
            {
                speed = Mathf.Max(speed, topSpeed);
                next = Place(gates.Count > 0 ? gates[^1] : (Gate?)null, lastS);
                have = true;
            }
            between = next;
            passed = false;
            if (s <= next.clearFrom - Room) return s;
            passed = true;
            gates.Add(next);
            if (gates.Count > 4) gates.RemoveAt(0);
            have = false;
            return Mathf.Max(s, between.clearTo + Room);
        }

        private Gate Place(Gate? before, float lastS)
        {
            int id = before.HasValue ? before.Value.id + 1 : 0;
            float u = Share(id);
            float least = before.HasValue ? before.Value.s + rules.every.x : rules.firstWall;
            float most = before.HasValue ? before.Value.s + Mathf.Max(rules.every.x, rules.every.y) : rules.firstWall + 6f;
            // Between them, anywhere that fits; else the first place after that does.
            float all = 0f;
            for (int pass = 0; pass < 2; pass++)
            {
                float want = u * all;
                for (float block = Block(least); block <= most; block += pacing.clearEvery)
                    for (int side = 0; side < 2; side++)
                    {
                        if (!Fits(block, side, least, lastS, out float from, out float to)) continue;
                        to = Mathf.Min(to, most);
                        if (to <= from) continue;
                        if (pass == 0) all += to - from;
                        else if (want <= to - from) return Make(id, from + want);
                        else want -= to - from;
                    }
                if (all < 0.5f) break;
            }
            for (float block = Block(least), guard = 0f; guard < 100f; block += pacing.clearEvery, guard++)
                for (int side = 0; side < 2; side++)
                    if (Fits(block, side, least, lastS, out float from, out float to) && to - from > 1f)
                        return Make(id, from + u * Mathf.Min(to - from, 25f));
            return Make(id, least + 100000f);   // (the numbers in the asset leave no room at all: no wall)
        }

        private float Block(float s) => Mathf.Floor(s / pacing.clearEvery) * pacing.clearEvery;

        // The places a wall fits in one stretch of 100 m: after its candies, and before the next ones. The roar cuts it in two:
        // the answer is over before it (side 0), or the question comes after it (side 1).
        private bool Fits(float block, int side, float least, float lastS, out float from, out float to)
        {
            float read = Mathf.Max(rules.Read(block), rules.Read(block + pacing.clearEvery - 1f)) * speed + rules.early;
            from = Mathf.Max(least, block + (block > 0f ? pacing.clearMetres : 0f) + read);
            from = Mathf.Max(from, lastS + Room + rules.settle * speed + read);
            to = block + pacing.clearEvery - rules.resume;
            if (side == 0) to = Mathf.Min(to, pacing.safeMetres - 8f);
            else from = Mathf.Max(from, pacing.safeMetres + RoarSeconds * speed + read);
            return to > from;
        }

        private Gate Make(int id, float s)
        {
            float seconds = rules.Read(s), readFrom = s - rules.early - seconds * speed;
            return new Gate
            {
                id = id, s = s, plane = s - rules.early, readFrom = readFrom, clearFrom = readFrom - rules.settle * speed,
                clearTo = s + Mathf.Max(rules.after, farJumpSeconds) * speed, resume = s + rules.resume, seconds = seconds, speed = speed,
            };
        }

        // 0 to 1, the same for the same road and wall.
        private float Share(int id)
        {
            unchecked
            {
                uint z = (uint)seed + (uint)(id + 1) * 0x9E3779B9u;
                z = (z ^ (z >> 16)) * 0x85EBCA6Bu;
                z = (z ^ (z >> 13)) * 0xC2B2AE35u;
                return ((z ^ (z >> 16)) >> 8) / 16777216f;
            }
        }

        /// <summary>The first wall the player isn't past yet.</summary>
        public bool Ahead(float playerS, out Gate gate)
        {
            foreach (var g in gates)
                if (g.s > playerS)
                {
                    gate = g;
                    return true;
                }
            gate = default;
            return false;
        }

        /// <summary>Whether this spot is in a wall's own stretch (nothing else lies there).</summary>
        public bool Holds(float s)
        {
            foreach (var g in gates) if (s > g.clearFrom && s < g.clearTo) return true;
            return false;
        }

        /// <summary>Whether a barrel row at rowS may blow up, with its first bug meeting the player at meetS: never one behind a
        /// wall, nor one whose bug could still be about when the question comes.</summary>
        public bool BlastFits(float playerS, float rowS, float meetS, float playerSpeed, out bool never)
        {
            never = false;
            if (!Ahead(playerS, out var gate)) return true;
            if (rowS > gate.s) return false;
            never = meetS + 3f * playerSpeed > gate.readFrom;
            return !never;
        }

        // ---------- the lane the player is in ----------

        private const float Border = 0.8f;

        /// <summary>
        /// The lane at x (road space, metres from the middle), for the door that is lit and for the answer: the nearest one,
        /// but the one shown keeps till the head is Hold past the line between two (-1: none shown yet).
        /// </summary>
        public static int LaneAt(float x, int shown, float hold)
        {
            float left = -Border, right = Border;
            if (shown == 0) left += hold;
            else if (shown == 1) { left -= hold; right += hold; }
            else if (shown == 2) right -= hold;
            if (shown == 0) return x > right ? 2 : x > left ? 1 : 0;
            if (shown == 2) return x < left ? 0 : x < right ? 1 : 2;
            return x < left ? 0 : x > right ? 2 : 1;
        }
    }
}
