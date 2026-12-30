using UnityEngine;

namespace Game.Tower
{
    // Where they go: which support, whose turn it is there, who waits where, and nobody inside another.
    public partial class TowerSim
    {
        // Who has which place: at each support, and round the Knight. The first ones (perSupport) are at the support itself.
        private readonly int[][] places = new int[Supports + 1][];
        private float placesAt;

        /// <summary>How many are after this support (or, 3, the Knight).</summary>
        public int After(int post)
        {
            int n = 0;
            foreach (var s in Slimes) if (s.live && !s.pretend && s.post == post) n += s.count;
            return n;
        }

        // The least crowded support that stands, a little rather the near one.
        private int Choose(Slime s)
        {
            if (Rules.Around) return ItsSide(s);
            int best = 0;
            float least = float.MaxValue;
            for (int i = 0; i < Supports; i++)
            {
                if (!Posts[i].Stands) continue;
                float cost = After(i) + Flat(Posts[i].pad - s.pos).magnitude * 0.45f + crowdDice.Roll() * 0.8f;
                if (cost >= least) continue;
                least = cost;
                best = i;
            }
            return best;
        }

        private void LeavePlace(Slime s)
        {
            if (s.place >= 0 && places[s.post][s.place] == s.index) places[s.post][s.place] = -1;
            s.place = -1;
        }

        private int Front(int post) => post == Knight ? 0 : Rules.perSupport;

        // The row and the spot of a place: rows of a fan, open towards the field.
        private void Seat(int post, int place, out int row, out Vector3 at)
        {
            var middle = post == Knight ? Flat(KnightAt) : Posts[post].pad;
            var outward = post == Knight ? ringWay : Posts[post].outward;
            int front = Front(post);
            if (place < front)
            {
                row = -1;
                float side = front < 2 ? 0f : (place / (front - 1f) - 0.5f) * Rules.apart * (front - 1);
                at = middle + Vector3.Cross(Vector3.up, outward) * side;
                return;
            }
            int n = place - front;
            float reach = post == Knight ? Rules.ring : 1.5f, half = post == Knight ? 58f : Rules.Around ? 52f : 32f;
            for (row = 0; ; row++, reach += 0.8f)
            {
                int seats = Mathf.FloorToInt(2f * half * Mathf.Deg2Rad * reach / 0.78f) + 1;
                if (n >= seats)
                {
                    n -= seats;
                    continue;
                }
                // From the middle out to both sides.
                float step = seats > 1 ? 2f * half / (seats - 1) : 0f;
                float angle = (n + 1) / 2 * step * (n % 2 == 0 ? 1f : -1f);
                if (seats % 2 == 0) angle += step * 0.5f;
                at = middle + Spin(outward, angle) * reach;
                return;
            }
        }

        private Vector3 ringWay = Vector3.forward;
        // A little more than the Flyers' places are off the middle.
        private const float LooksAside = 32f;

        // Four times a second: free places go to the nearest of those further back.
        private void Places()
        {
            if (OnFoot)
            {
                // They gather where the Knight looks, but not at the speed of a turning head. And a look at one that's off to the side
                // moves nobody: or that one would always slide on, out of the look, and a Flyer would never stop to attack.
                var looks = Flat(KnightLooks);
                float aside = looks.sqrMagnitude > 0.01f ? Vector3.Angle(ringWay, looks) - LooksAside : 0f;
                if (aside > 0f) ringWay = Turn(ringWay, looks.normalized, Mathf.Min(aside, 40f * Step));
            }
            if (!Due(placesAt)) return;
            placesAt = Time + 0.25f;
            for (int post = OnFoot ? Knight : 0; post <= (OnFoot ? Knight : Supports - 1); post++)
            {
                if (post < Supports && !Posts[post].Stands) continue;
                int walkers = 0;
                foreach (var s in Slimes) if (Walks(s, post)) walkers++;
                int front = Front(post);
                for (int k = 0; k < walkers + front && k < places[post].Length; k++)
                {
                    if (places[post][k] >= 0) continue;
                    Seat(post, k, out int row, out var at);
                    Slime near = null;
                    float least = 49f;
                    foreach (var s in Slimes)
                    {
                        if (!Walks(s, post) || s.doing != Doing.Free) continue;
                        if (s.place >= 0)
                        {
                            if (s.place <= k) continue;
                            Seat(post, s.place, out int its, out _);
                            if (its <= row) continue;
                        }
                        float far = Flat(s.pos - at).sqrMagnitude;
                        if (far >= least) continue;
                        least = far;
                        near = s;
                    }
                    if (near == null) continue;
                    LeavePlace(near);
                    near.place = k;
                    places[post][k] = near.index;
                }
            }
        }

        private static bool Walks(Slime s, int post) => s.live && !s.pretend && s.post == post && s.kind != TowerKind.Flyer && s.doing != Doing.Huddle;

        private void Mind(Slime s)
        {
            if (s.pretend)
            {
                Wander(s);
                return;
            }
            switch (s.doing)
            {
                case Doing.Dizzy:
                    Fall(s);
                    if (s.thrown)
                    {
                        s.pos = Vector3.MoveTowards(s.pos, s.from, 11f * Step);
                        s.thrown = Flat(s.pos - s.from).sqrMagnitude > 0.01f;
                    }
                    if (Due(s.until) && !s.thrown) Free(s);
                    return;
                case Doing.Back:
                    Bounced(s);
                    return;
                case Doing.Tell:
                    Fall(s);
                    if (Due(s.until)) Leap(s);
                    return;
                case Doing.Leap:
                    Leaping(s);
                    return;
                case Doing.Huddle:
                    Huddling(s);
                    return;
            }
            if (s.kind == TowerKind.Flyer)
            {
                Fly(s);
                return;
            }
            s.goal = Goal(s);
            bool there = Go(s, Past(s, s.goal), Rules.Of(s.kind).speed * (OnFoot ? 1.15f : 1f));
            if (there) s.facing = Turn(s.facing, Ahead(s));
            TryAttack(s, there);
            Look(s, there);
        }

        private void Free(Slime s)
        {
            s.doing = Doing.Free;
            s.since = Time;
        }

        private Vector3 Goal(Slime s)
        {
            if (s.place >= 0)
            {
                Seat(s.post, s.place, out int row, out var at);
                if (row < 0) at += Posts[s.post].outward * Rules.BackOf(s.kind);
                return at;
            }
            if (s.post == Knight) return Flat(KnightAt) + Flat(s.pos - KnightAt).normalized * (Rules.ring + 1.5f);
            // On the way: straight down its lane, a little to its own side.
            var p = Posts[s.post];
            return p.pad + p.outward * 3f + Vector3.Cross(Vector3.up, p.outward) * (s.side * 1.1f);
        }

        // What it looks at: the support (and so the Knight over it), or the Knight.
        private Vector3 Ahead(Slime s)
        {
            var to = s.post == Knight ? Flat(KnightAt - s.pos) : Flat(Posts[s.post].pad - Posts[s.post].outward - s.pos);
            return to.sqrMagnitude > 0.001f ? to.normalized : s.facing;
        }

        private static Vector3 Turn(Vector3 from, Vector3 to) => Turn(from, to, 420f * Step);

        // A hop at a time: on the ground for a moment, then off. True: it's there.
        private const float HopSeconds = 0.55f, OnGround = 0.35f;

        private bool Go(Slime s, Vector3 goal, float speed)
        {
            var to = Flat(goal - s.pos);
            float far = to.magnitude;
            bool there = far < 0.12f;
            float t = Mathf.Repeat(Time - s.hopAt, HopSeconds) / HopSeconds;
            float hop = Rules.Of(s.kind).hop;
            if (t < OnGround)
            {
                s.lift = 0f;
                if (!there) s.facing = Turn(s.facing, to / far);
                return there;
            }
            float u = (t - OnGround) / (1f - OnGround);
            s.lift = 4f * u * (1f - u) * hop * (there ? 0.45f : 1f);
            if (there) return true;
            s.facing = Turn(s.facing, to / far);
            float go = Mathf.Min(far, speed * Step / (1f - OnGround));
            s.pos += to / far * go;
            Keep(s);
            return false;
        }

        // Down to the ground, for one that was stopped in the air.
        private void Fall(Slime s) => s.lift = s.kind == TowerKind.Flyer ? s.lift * 0.8f : Mathf.Max(0f, s.lift - 2.2f * Step);

        private void Bounce(Slime s)
        {
            s.doing = s.doing == Doing.Dizzy ? Doing.Dizzy : Doing.Free;
            float t = Mathf.Repeat(Time - s.hopAt, HopSeconds) / HopSeconds;
            float u = Mathf.Max(0f, (t - OnGround) / (1f - OnGround));
            s.lift = 4f * u * (1f - u) * Rules.Of(s.kind).hop * 0.4f;
        }

        private void Keep(Slime s)
        {
            if (Rules.Around)
            {
                KeepRound(s);
                return;
            }
            float back = OnFoot ? -7f : Rules.field.y;
            s.pos.x = Mathf.Clamp(s.pos.x, -Rules.field.x, Rules.field.x);
            s.pos.z = Mathf.Clamp(s.pos.z, back, Rules.field.z);
        }

        // Practice: up and down the field, minding its own business.
        private void Wander(Slime s)
        {
            if (s.doing == Doing.Dizzy)
            {
                Fall(s);
                if (Due(s.until)) Free(s);
                return;
            }
            if (Flat(s.goal - s.pos).sqrMagnitude < 0.3f || Time > s.stillAt + 9f)
            {
                s.goal = new Vector3(crowdDice.Between(-4.5f, 4.5f), 0f, crowdDice.Between(6f, 10.5f));
                if (Rules.Around) s.goal.z = 6f + (s.goal.z - 6f) * 0.6f;
                s.stillAt = Time;
            }
            Go(s, s.goal, Rules.Of(s.kind).speed);
        }

        private static bool Stays(Slime s) => s.doing is Doing.Tell or Doing.Leap or Doing.Back || s.thrown;

        // Nobody stands inside another: both give way, the smaller more; one that leaps or tells doesn't.
        private void Apart()
        {
            for (int i = 0; i < Most; i++)
            {
                var a = Slimes[i];
                if (!a.live || a.kind == TowerKind.Flyer) continue;
                float ra = Radius(a.kind);
                for (int j = i + 1; j < Most; j++)
                {
                    var b = Slimes[j];
                    if (!b.live || b.kind == TowerKind.Flyer) continue;
                    float least = (ra + Radius(b.kind)) * (a.group >= 0 && a.group == b.group ? 0.55f : 1.02f);
                    var d = Flat(b.pos - a.pos);
                    float far = d.sqrMagnitude;
                    if (far >= least * least) continue;
                    far = Mathf.Sqrt(far);
                    d = far > 0.001f ? d / far : new Vector3(Mathf.Cos(i * 2.4f + j), 0f, Mathf.Sin(i * 2.4f + j));
                    bool aStays = Stays(a), bStays = Stays(b);
                    if (aStays && bStays) continue;
                    float ma = Radius(a.kind), mb = Radius(b.kind);
                    float share = aStays ? 0f : bStays ? 1f : mb * mb / (ma * ma + mb * mb);
                    float push = Mathf.Min((least - far) * 0.6f, 0.09f);
                    a.pos -= d * (push * share);
                    b.pos += d * (push * (1f - share));
                    Keep(a);
                    Keep(b);
                }
            }
            if (!OnFoot) return;
            // The Knight's own room: only a leap goes in.
            foreach (var s in Slimes)
            {
                if (!s.live || s.kind == TowerKind.Flyer || s.doing == Doing.Leap || Time < s.next - 1f && s.doing == Doing.Free) continue;
                var d = Flat(s.pos - KnightAt);
                float least = Radius(s.kind) + 1.1f, far = d.magnitude;
                if (far >= least) continue;
                s.pos += (far > 0.01f ? d / far : ringWay) * Mathf.Min(least - far, 0.12f);
                Keep(s);
            }
        }

        // One that doesn't get on: first another place, then another support, then it may step through the others. The wave
        // never waits for one that can't come.
        private void Look(Slime s, bool there)
        {
            if (there || s.place >= Front(s.post) && Flat(s.pos - s.goal).sqrMagnitude < 1f || Flat(s.pos - s.stillPos).sqrMagnitude > 0.36f)
            {
                s.stillPos = s.pos;
                s.stillAt = Time;
                s.stuck = 0;
                return;
            }
            if (Time < s.stillAt + 4f) return;
            s.stillAt = Time;
            s.stuck++;
            Rescues++;
            LeavePlace(s);
            if (s.stuck == 1) return;
            if (!OnFoot) s.post = Choose(s);
            // (Out of the crowd's way: a step along its own lane.)
            if (s.stuck >= 3 && Rules.Around) s.pos += Flat(s.pos).normalized;
            else if (s.stuck >= 3) s.pos = Vector3.MoveTowards(s.pos, MouthAt(s.lane), 1f);
            Keep(s);
            Tell(What.Rescued, s, s.stuck);
        }
    }
}
