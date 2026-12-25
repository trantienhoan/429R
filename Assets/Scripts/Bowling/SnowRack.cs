using System.Collections.Generic;
using UnityEngine;

namespace Game.Bowling
{
    /// <summary>
    /// The six snowman pins of one lane of Snow Bowling, and what counts there: two throws a rack. A throw is a ball the player
    /// let go of, as it comes near the pins (one that never gets there costs nothing). All down after the first is a strike,
    /// after the second a spare; what a throw leaves standing waits for the next one. Each pin counts once.
    /// </summary>
    public sealed class SnowRack
    {
        private enum Now { Rising, Ready, Rolling, Clearing }

        public readonly BowlingLane lane;
        private readonly SnowPin[] pins;
        private readonly SnowBowling game;
        private readonly List<SnowBowling.Roll> rolls = new();
        private readonly bool[] counted;
        private Now now;
        private int throws, downThis;
        private float since;

        public SnowRack(SnowBowling game, BowlingLane lane, SnowPin prefab, Transform parent)
        {
            this.game = game;
            this.lane = lane;
            pins = new SnowPin[Mathf.Max(1, lane.SlotCount)];
            counted = new bool[pins.Length];
            var turn = Quaternion.LookRotation(-lane.Direction);   // their faces to the player
            for (int i = 0; i < pins.Length; i++)
            {
                pins[i] = Object.Instantiate(prefab, lane.SlotPosition(i), turn, parent);
                pins[i].name = "Snow Pin " + (i + 1);
                pins[i].Init(lane.SlotPosition(i), turn, lane.Direction);
                pins[i].Hit = PinHit;
            }
            Fresh();
        }

        /// <summary>Second throw: where the snowman stands who is nearest to that line (null: all six are up).</summary>
        public Vector3? Left(Vector3 from, Vector3 way)
        {
            Vector3? to = null;
            float best = float.MaxValue;
            bool gone = false;
            way.y = 0f;
            foreach (var pin in pins)
            {
                if (!pin.Here || pin.Fell) { gone = true; continue; }
                var at = pin.Body.position;
                float off = Vector3.Angle(way, new Vector3(at.x - from.x, 0f, at.z - from.z));
                if (off >= best) continue;
                best = off;
                to = at;
            }
            return gone ? to : null;
        }

        // A hit snowman tumbles on, into the next one still standing that way: a little of the speed is left each time.
        private void PinHit(SnowPin pin, float hard, Rigidbody by)
        {
            game.PinHit(pin, hard);
            if (now != Now.Rolling || game.set.domino <= 0f || by == null) return;
            var way = pin.Body.worldCenterOfMass - by.worldCenterOfMass;
            way.y = 0f;
            if (way.sqrMagnitude < 0.0001f || Vector3.Dot(way, lane.Direction) < 0f) return;
            way.Normalize();
            float best = 0.5f;
            var to = Vector3.zero;
            foreach (var other in pins)
            {
                if (other == pin || !other.Here || other.Fell) continue;
                var gap = other.Body.position - pin.Body.position;
                gap.y = 0f;
                float far = gap.magnitude;
                if (far < 0.05f || far > 1.3f) continue;
                float fits = Vector3.Dot(gap / far, way);
                if (fits <= best) continue;
                best = fits;
                to = gap / far;
            }
            if (to != Vector3.zero) way = Vector3.Slerp(way, to, 0.7f);
            pin.Tumble(way, Mathf.Min(hard, 9f) * game.set.domino);
        }

        /// <summary>A throw is being settled here.</summary>
        public bool Busy => now == Now.Rolling;
        public SnowPin[] Pins => pins;
        public int Throws => throws;
        /// <summary>A ball this far along the lane is a throw.</summary>
        public float Line => lane.HeadPinAlong - game.set.throwLine;

        /// <summary>A new rack comes up.</summary>
        public void Fresh()
        {
            now = Now.Rising;
            since = 0f;
            throws = downThis = 0;
            rolls.Clear();
            for (int i = 0; i < pins.Length; i++)
            {
                counted[i] = false;
                pins[i].Rise(0.06f * i);
            }
        }

        public void Gone()
        {
            rolls.Clear();
            foreach (var pin in pins) if (pin != null) Object.Destroy(pin.gameObject);
        }

        /// <summary>A let-go ball crosses the line. False: it doesn't count here (the pins aren't ready, or two throws are used).</summary>
        public bool Cross(SnowBowling.Roll roll)
        {
            if (now != Now.Ready && !(now == Now.Rolling && throws < 2)) return false;
            throws++;
            now = Now.Rolling;
            since = 0f;
            rolls.Add(roll);
            foreach (var pin in pins) pin.Free();
            return true;
        }

        public void Tick(float dt)
        {
            since += dt;
            switch (now)
            {
                case Now.Rising:
                    if (since > 0.75f) now = Now.Ready;
                    break;
                case Now.Rolling:
                    Count();
                    if (Down == pins.Length) Cleared();
                    else if (Settled()) Settle();
                    break;
                case Now.Clearing:
                    if (since < game.set.clearSeconds) break;
                    foreach (var pin in pins)
                    {
                        if (!pin.Here) continue;
                        game.Puff(pin.Middle, 0.35f);
                        pin.Away();
                    }
                    Fresh();
                    break;
            }
        }

        private int Down
        {
            get
            {
                int n = 0;
                foreach (bool c in counted) if (c) n++;
                return n;
            }
        }

        private void Count()
        {
            for (int i = 0; i < pins.Length; i++)
            {
                if (counted[i] || !pins[i].Fell) continue;
                counted[i] = true;
                downThis++;
                pins[i].Loose(1.5f);
                game.PinDown();
            }
        }

        // Its balls are past the pins (or stopped, or gone) and nobody's falling any more; never longer than Settle Most.
        private bool Settled()
        {
            if (since >= game.set.settleMost) return true;
            foreach (var roll in rolls)
                if (roll.Moving && lane.Along(roll.body.position) < lane.HeadPinAlong + 1.6f) return false;
            if (since < 1f) return false;
            foreach (var pin in pins)
                if (pin.Here && !pin.Body.isKinematic && !pin.Body.IsSleeping() &&
                    (pin.Body.linearVelocity.sqrMagnitude > 0.04f || pin.Body.angularVelocity.sqrMagnitude > 0.25f) && !pin.Fell) return false;
            return true;
        }

        private void Cleared()
        {
            bool strike = throws <= 1;
            now = Now.Clearing;
            since = 0f;
            rolls.Clear();
            game.RackCleared(this, strike);
        }

        private void Settle()
        {
            rolls.Clear();
            since = 0f;
            game.Missed(this, downThis);
            downThis = 0;
            if (throws >= 2)
            {
                now = Now.Clearing;
                return;
            }
            // The second throw: what's down is swept away, the others stand straight again.
            int left = pins.Length - Down;
            for (int i = 0; i < pins.Length; i++)
            {
                if (counted[i])
                {
                    game.Puff(pins[i].Middle, 0.3f);
                    pins[i].Away();
                }
                else pins[i].Stay(left == 1);
            }
            now = Now.Ready;
        }

        /// <summary>A snowburst here: this rack's pins within its reach tumble away from the player.</summary>
        public void Burst(Vector3 at)
        {
            foreach (var pin in pins)
            {
                if (!pin.Here || pin.Body.isKinematic) continue;
                var to = pin.Body.position - at;
                to.y = 0f;
                float near = 1f - to.magnitude / Mathf.Max(0.1f, game.set.burstReach);
                if (near <= 0f) continue;
                float side = Mathf.Clamp(Vector3.Dot(to, lane.Right), -1f, 1f);
                var push = (lane.Direction * 1.6f + lane.Right * side + Vector3.up * 0.5f) * (1.2f + 1.6f * near);
                pin.Body.AddForceAtPosition(push * pin.Body.mass, pin.Body.position + Vector3.up * 0.5f, ForceMode.Impulse);
                pin.Loose(3f);
            }
        }

        /// <summary>The closest standing pin to a point is this near.</summary>
        public bool Near(Vector3 at, float reach)
        {
            foreach (var pin in pins)
                if (pin.Here && (pin.Middle - at).sqrMagnitude < reach * reach) return true;
            return false;
        }

        // Tests: these many go down as if this throw had hit them.
        public void TestThrow(int down)
        {
            if (now != Now.Ready) return;
            Cross(new SnowBowling.Roll());
            for (int i = 0, n = 0; i < pins.Length && n < down; i++)
            {
                if (counted[i]) continue;
                pins[i].Body.AddForceAtPosition((lane.Direction + Vector3.up * 0.1f) * (pins[i].Body.mass * 4f), pins[i].transform.position + Vector3.up * 0.55f, ForceMode.Impulse);
                n++;
            }
        }
    }
}
