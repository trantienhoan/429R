using System.Collections.Generic;
using UnityEngine;

namespace Game.Runner
{
    /// <summary>
    /// Plans the back road's barrel rows and its candy trail by road metres (Runner Pacing's table), ahead of the pieces
    /// Runner Road lays down. No scene in it, so the road test runs hundreds of roads with the very same rules.
    /// - Every open lane of a row has an open lane of the next one within reach: one lane over at most, unless there's time
    ///   for the whole road (Far Jump Seconds at top speed).
    /// - Rows are never closer than Dodge Seconds at top speed, whatever the table and the jitter say.
    /// - After every 100 m the road is clear for a while: candies only.
    /// - The candy trail runs through an open lane of every row: straight, a gentle slalom, or a crescent out and back.
    /// - A riddle wall's stretch (Runner Gate Plan) has no row and, from its question on, no candy: the trail ends in the middle
    ///   and goes on in the middle after it, so it never points to a door.
    /// </summary>
    public class RunnerRows
    {
        public struct Row
        {
            /// <summary>Road metres, and metres from the row before (float.MaxValue: the first).</summary>
            public float s, gap;
            /// <summary>The lanes shut (bits 0-2) and the open lane the candies go through.</summary>
            public int shut, free;
        }

        public struct Candy
        {
            public float s, x;
        }

        public static readonly float[] Lanes = { -1.6f, 0f, 1.6f };
        // The trail keeps to the open lane this far either side of a row, and never closer than this to the road's edge.
        private const float Straight = 1.8f;
        private const float WidestX = 1.85f;

        private readonly RunnerPacing pacing;
        private readonly System.Random random;
        private readonly float quietMetres, dodgeSeconds, farJumpSeconds;
        private readonly Queue<Row> rows = new();
        private readonly Queue<Candy> candies = new();
        private readonly int[] choice = new int[3];
        private Row last;
        private bool any;
        private int tough, easy, pattern;
        private bool stretch;
        private float nextCandy = 2f;
        // The riddle walls (null: none, and the road is as it was without them).
        private readonly RunnerGatePlan gates;
        private RunnerGatePlan.Gate gate;
        private bool gated;

        public RunnerRows(RunnerPacing pacing, int seed, float quietMetres, float dodgeSeconds, float farJumpSeconds, RunnerGatePlan gates = null)
        {
            this.pacing = pacing;
            random = new System.Random(seed);
            this.quietMetres = quietMetres;
            this.dodgeSeconds = Mathf.Max(0.5f, dodgeSeconds);
            this.farJumpSeconds = farJumpSeconds;
            last = new Row { s = 0f, free = 1, gap = float.MaxValue };
            this.gates = gates;
            gates?.Begin(seed, farJumpSeconds);
        }

        private float Rand => (float)random.NextDouble();

        /// <summary>The next planned row before these metres.</summary>
        public bool TakeRow(float before, out Row row)
        {
            row = default;
            if (rows.Count == 0 || rows.Peek().s >= before) return false;
            row = rows.Dequeue();
            return true;
        }

        /// <summary>The next planned candy before these metres.</summary>
        public bool TakeCandy(float before, out Candy candy)
        {
            candy = default;
            if (candies.Count == 0 || candies.Peek().s >= before) return false;
            candy = candies.Dequeue();
            return true;
        }

        /// <summary>Plans rows and candies up to these metres and just past them, for a player this fast at most.</summary>
        public void PlanTo(float to, float topSpeed)
        {
            for (int guard = 0; guard < 1000 && last.s < to; guard++)
            {
                var from = last;
                var next = Next(Mathf.Max(1f, topSpeed));
                if (gated)
                {
                    // Up to the question, and on after the wall: from the middle to the middle.
                    Trail(any ? from.s : 0f, Lanes[from.free], gate.readFrom, 0f);
                    nextCandy = Mathf.Max(nextCandy, gate.resume);
                    Trail(gate.resume - Straight, 0f, next.s, Lanes[next.free]);
                }
                else Trail(any ? from.s : 0f, Lanes[from.free], next.s, Lanes[next.free]);
                rows.Enqueue(next);
                last = next;
                any = true;
            }
        }

        private Row Next(float topSpeed)
        {
            var row = new Row();
            if (!any) row.s = quietMetres + 2f;
            else
            {
                float gap = pacing.At(last.s + pacing.At(last.s).rowGap).rowGap;
                if (easy > 0 && stretch) gap *= pacing.easyGap;
                gap += (Rand * 2f - 1f) * pacing.jitter;
                row.s = last.s + Mathf.Max(gap, dodgeSeconds * topSpeed);
            }
            row.s = PastTheClear(row.s);
            gated = false;
            if (gates != null)
            {
                float s = gates.Past(any ? last.s : 0f, row.s, topSpeed, out gate, out gated);
                if (gated)
                {
                    // The wall is open in all three lanes: the next row's open lane is one step from each of them.
                    row.s = PastTheClear(s);
                    last = new Row { s = gate.s, shut = 0, free = 1 };
                    any = true;
                }
            }
            row.gap = any ? row.s - last.s : float.MaxValue;

            var here = pacing.At(row.s);
            bool one = false;
            if (easy > 0) easy--;
            else if (Rand < here.oneLane)
            {
                one = true;
                int most = Mathf.Max(1, Mathf.FloorToInt(here.toughRun + 0.001f));
                if (++tough >= most)
                {
                    tough = 0;
                    stretch = most > 1;
                    easy = Mathf.Max(1, Mathf.FloorToInt(here.easyRun + 0.001f));
                }
            }
            else tough = 0;

            bool far = any && !gated && row.s >= pacing.farJumpsFrom && row.gap >= farJumpSeconds * topSpeed;
            row.free = one ? OneLane(far) : NearLane();
            if (one) row.shut = 7 & ~(1 << row.free);
            else
            {
                // One of the other two lanes.
                int shut = (row.free + 1 + random.Next(0, 2)) % 3;
                row.shut = 1 << shut;
            }
            return row;
        }

        // Rows keep off the clear road after a 100 m mark.
        private float PastTheClear(float s)
        {
            if (pacing.clearMetres <= 0f) return s;
            const float room = 0.6f;   // (a barrel's radius and a bit)
            float mark = Mathf.Floor((s + room) / pacing.clearEvery) * pacing.clearEvery;
            return mark > 0f && s < mark + pacing.clearMetres + room ? mark + pacing.clearMetres + room : s;
        }

        // The only open lane: within one lane of every lane open in the row before, or anywhere with time for it.
        private int OneLane(bool far)
        {
            int n = 0;
            for (int lane = 0; lane < 3; lane++)
                if (far || !any || InReach(last.shut, lane)) choice[n++] = lane;
            int free = choice[random.Next(0, n)];
            // Not the same lane all the time.
            if (n > 1 && free == last.free && Rand < 0.6f) free = choice[random.Next(0, n)];
            return free;
        }

        // The candies' lane of an easy row: at most one over from the last.
        private int NearLane()
        {
            int n = 0;
            for (int lane = 0; lane < 3; lane++) if (Mathf.Abs(lane - last.free) <= 1) choice[n++] = lane;
            return choice[random.Next(0, n)];
        }

        /// <summary>Whether a lane is one step at most from every lane open in a row.</summary>
        public static bool InReach(int shutBefore, int lane)
        {
            for (int was = 0; was < 3; was++)
                if ((shutBefore & (1 << was)) == 0 && Mathf.Abs(lane - was) > 1) return false;
            return true;
        }

        /// <summary>Whether a row has an open lane at most one step from this one.</summary>
        public static bool OpenNear(int shut, int lane)
        {
            for (int to = Mathf.Max(0, lane - 1); to <= Mathf.Min(2, lane + 1); to++)
                if ((shut & (1 << to)) == 0) return true;
            return false;
        }

        /// <summary>
        /// Where the player goes when a bug comes down this lane at a row that blows up there: a lane next to it that was open
        /// already (-1: there's none, so nothing may blow up).
        /// </summary>
        public static int Escape(int shut, int lane)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                int to = lane + side;
                if (to >= 0 && to < 3 && (shut & (1 << to)) == 0) return to;
            }
            return -1;
        }

        // ---------- the candy trail ----------

        private void Trail(float fromS, float fromX, float toS, float toX)
        {
            int kind = pattern++ % 3;
            float side = Rand < 0.5f ? -1f : 1f;
            float a = fromS + (fromS > 0f ? Straight : 0f), b = Mathf.Max(a + 0.1f, toS - Straight);
            // The first metres curl, whatever comes next.
            if (!any) kind = 1;
            float waves = Mathf.Max(1f, Mathf.Round((b - a) / 11f));
            while (nextCandy < toS)
            {
                float u = Mathf.Clamp01((nextCandy - a) / (b - a));
                float x = Mathf.Lerp(fromX, toX, u * u * (3f - 2f * u));
                if (kind == 1) x += side * 0.75f * Mathf.Sin(u * waves * 2f * Mathf.PI);
                else if (kind == 2) x += side * 1.3f * Mathf.Sin(u * Mathf.PI);
                candies.Enqueue(new Candy { s = nextCandy, x = Mathf.Clamp(x, -WidestX, WidestX) });
                float into = Mathf.Repeat(nextCandy, pacing.clearEvery);
                bool clear = nextCandy > pacing.clearEvery && into < pacing.clearMetres;
                nextCandy += Mathf.Max(0.4f, clear ? pacing.clearCandyStep : pacing.At(nextCandy).candyStep);
            }
        }
    }
}
