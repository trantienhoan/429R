using UnityEngine;

namespace Game.Tower
{
    // A full field and more waiting: four to six ordinary hoppers near each other, well back, squash together into one Jelly
    // Stack with exactly the health they have left. (BugMerge is the campaign's; nothing of it is used here.)
    public partial class TowerSim
    {
        private struct Huddle
        {
            public bool live;
            public float until;
            public int lane;
            public Vector3 at;
        }

        private readonly Huddle[] groups = new Huddle[4];
        private readonly Slime[] near = new Slime[80], picked = new Slime[IdsMost];
        private float mergeLookAt, holdUntil = -1f;
        private int cameSinceMerge, killsSinceMerge;

        /// <summary>Groups on their way to a stack.</summary>
        public int Huddles
        {
            get
            {
                int n = 0;
                foreach (var g in groups) if (g.live) n++;
                return n;
            }
        }

        private int Members(int g)
        {
            int n = 0;
            foreach (var s in Slimes) if (s.live && s.group == g) n++;
            return n;
        }

        // Which lane one is in: whom it's after (all around the dune it came from), or on foot the third of the field it's in.
        private int LaneOf(Slime s)
        {
            if (s.post != Knight) return Rules.Around ? s.lane : s.post;
            float x = Vector3.Dot(Flat(s.pos - KnightAt), Vector3.Cross(Vector3.up, ringWay));
            return x < -1.2f ? 0 : x > 1.2f ? 2 : 1;
        }

        private int StacksIn(int lane)
        {
            int n = 0;
            foreach (var s in Slimes) if (s.live && s.kind == TowerKind.Stack && LaneOf(s) == lane) n++;
            foreach (var g in groups) if (g.live && g.lane == lane) n++;
            return n;
        }

        // An ordinary hopper with nothing else to do, well back.
        private bool May(Slime s)
        {
            if (!s.live || s.pretend || s.kind != TowerKind.Hopper || s.doing != Doing.Free || s.group >= 0) return false;
            if (s.place >= 0 && s.place < Front(s.post)) return false;
            return s.post == Knight ? Flat(s.pos - KnightAt).magnitude > Rules.mergeKnight : Flat(s.pos - Posts[s.post].pad).magnitude > Rules.mergeAway;
        }

        private void Merging()
        {
            for (int g = 0; g < groups.Length; g++)
                if (groups[g].live && Due(groups[g].until)) Commit(g);
            if (!Due(mergeLookAt)) return;
            mergeLookAt = Time + Rules.mergeLook;
            if (Now == Phase.Wave && Out >= Most && Waiting > 0) FindHuddle();
        }

        /// <summary>Looks for a group now, full field or not (the Editor's command, tests). True: one is on its way.</summary>
        public bool FindHuddle(bool anyLane = false)
        {
            int free = -1;
            for (int g = 0; g < groups.Length; g++) if (!groups[g].live) free = g;
            if (free < 0) return false;
            int most = 0;
            Slime best = null;
            foreach (var s in Slimes)
            {
                if (!May(s) || !anyLane && StacksIn(LaneOf(s)) >= Rules.stacksPerLane) continue;
                int n = Round(s);
                if (n < Rules.mergeLeast || n <= most) continue;
                most = n;
                best = s;
            }
            if (best == null) return false;
            int found = Round(best), take = Mathf.Min(found, Mathf.Min(Rules.mergeMost, IdsMost));
            // The nearest of them.
            for (int i = 0; i < take; i++)
            {
                int least = i;
                for (int j = i + 1; j < found; j++)
                    if (Flat(near[j].pos - best.pos).sqrMagnitude < Flat(near[least].pos - best.pos).sqrMagnitude) least = j;
                (near[i], near[least]) = (near[least], near[i]);
                picked[i] = near[i];
            }
            Gather(free, take);
            return true;
        }

        /// <summary>Just these merge now (tests).</summary>
        public bool Gather(params Slime[] who)
        {
            for (int g = 0; g < groups.Length; g++)
            {
                if (groups[g].live) continue;
                for (int i = 0; i < who.Length; i++) picked[i] = who[i];
                Gather(g, who.Length);
                return true;
            }
            return false;
        }

        // The ones round this one, in its lane (in "near"), with itself.
        private int Round(Slime middle)
        {
            int n = 0;
            foreach (var s in Slimes)
                if (May(s) && s.post == middle.post && LaneOf(s) == LaneOf(middle) && Flat(s.pos - middle.pos).sqrMagnitude <= Rules.mergeWithin * Rules.mergeWithin) near[n++] = s;
            return n;
        }

        private void Gather(int g, int count)
        {
            var at = Vector3.zero;
            for (int i = 0; i < count; i++) at += Flat(picked[i].pos);
            at /= count;
            groups[g] = new Huddle { live = true, until = Time + Rules.mergeSeconds, lane = LaneOf(picked[0]), at = at };
            for (int i = 0; i < count; i++)
            {
                var s = picked[i];
                LeavePlace(s);
                s.group = g;
                s.doing = Doing.Huddle;
                s.since = Time;
            }
            Tell(What.Huddle, g, at, count);
        }

        // Together, bouncing, each in its own time; still themselves, and still to be hit.
        private void Huddling(Slime s)
        {
            var to = groups[s.group].at - Flat(s.pos);
            if (to.magnitude > 0.3f) s.pos += to.normalized * Mathf.Min(to.magnitude, 1.6f * Step);
            float t = Mathf.Repeat((Time - s.since) * 3.4f + s.index * 0.23f, 1f);
            s.lift = 4f * t * (1f - t) * 0.22f;
        }

        // Off again: nothing of it stays.
        private void Scatter(int g)
        {
            if (!groups[g].live) return;
            groups[g].live = false;
            foreach (var s in Slimes)
            {
                if (!s.live || s.group != g) continue;
                s.group = -1;
                if (s.doing == Doing.Huddle) Free(s);
            }
            Tell(What.HuddleOff, g, groups[g].at);
        }

        private bool Room(Vector3 at)
        {
            if (Rules.Around ? Flat(at).magnitude > Rules.fieldRound || !OnFoot && Flat(at).magnitude < Drum
                : Mathf.Abs(at.x) > Rules.field.x || at.z > Rules.field.z || at.z < (OnFoot ? -7f : Rules.field.y)) return false;
            if (OnFoot && Flat(at - KnightAt).magnitude < Rules.clear) return false;
            foreach (var s in Slimes)
                if (s.live && s.kind is TowerKind.King or TowerKind.Stack or TowerKind.Ram &&
                    Flat(s.pos - at).magnitude < (Radius(s.kind) + Radius(TowerKind.Stack)) * 0.6f) return false;
            return true;
        }

        private void Commit(int g)
        {
            int n = 0;
            foreach (var s in Slimes) if (s.live && s.group == g && n < IdsMost) picked[n++] = s;
            if (n < 2 || !Room(groups[g].at))
            {
                Scatter(g);
                return;
            }
            // What they have left now, to the last point; who they are, what they still owe the fire, what hit them just now.
            float hp = 0f;
            for (int i = 0; i < n; i++) hp += picked[i].hp;
            var one = picked[0];
            int lane = one.lane, post = one.post;
            for (int i = 1; i < n; i++)
            {
                var s = picked[i];
                one.ids[i] = s.ids[0];
                one.kinds[i] = s.kinds[0];
                one.burn[i] = s.burn[0];
                one.burnEnd[i] = s.burnEnd[0];
                for (int k = 0; k < SeenMost; k++)
                    if (s.seenIds[k] != 0 && Time - s.seenAt[k] < 2f) Learn(one, s.seenIds[k], s.seenAt[k]);
                Shelve(s);
            }
            // The first one's slot is the stack's: never one more out than before.
            one.id = ++lastId;
            one.kind = TowerKind.Stack;
            one.count = n;
            one.hp = one.full = hp;
            one.group = -1;
            one.lane = lane;
            one.post = post;
            one.pos = one.was = one.stillPos = groups[g].at;
            one.stillAt = Time;
            one.stuck = 0;
            Free(one);
            one.next = Time + 0.8f;
            groups[g].live = false;
            Merges++;
            cameSinceMerge = killsSinceMerge = 0;
            holdUntil = Time + Rules.afterMergeSeconds;
            Tell(What.Merged, one, hp);
        }
    }
}
