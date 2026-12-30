using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Tower
{
    // The waves: who comes, from where and when, never more than Most at once, and a wave is over only when nobody and nothing
    // of it is left.
    public partial class TowerSim
    {
        private enum Fate : byte { Waiting, Out, Paid, Gone }

        private struct Order
        {
            public TowerKind kind;
            public int lane, group, id;
            public float at;
        }

        // Every slime of every wave has a number, and is paid once.
        private Fate[] fates = new Fate[1024];
        private int identities;
        private readonly List<Order> orders = new(160);
        private int nextOrder, planGroup;
        private float waveAt, shift, cameAt, planAt;
        private bool betweenWaves = true;
        private float breakUntil;

        /// <summary>The wave that's on, or the last one that was.</summary>
        public int Wave { get; private set; }
        /// <summary>The highest wave cleared whole.</summary>
        public int Cleared { get; private set; }
        /// <summary>Of this wave, not out yet.</summary>
        public int Waiting => orders.Count - nextOrder;
        /// <summary>All of this wave.</summary>
        public int Coming => orders.Count;
        /// <summary>The next wave waits (cards to pick, a board that's open).</summary>
        public bool Hold { get; set; }
        /// <summary>Seconds to the next wave (in a break).</summary>
        public float NextIn => Now == Phase.Break ? Mathf.Max(0f, breakUntil - Time) : 0f;

        private int NewIdentity()
        {
            if (identities == fates.Length) Array.Resize(ref fates, fates.Length * 2);
            fates[identities] = Fate.Waiting;
            return identities++;
        }

        /// <summary>Out and worth something (not the practice ones).</summary>
        public int Foes
        {
            get
            {
                int n = 0;
                foreach (var s in Slimes) if (s.live && !s.pretend) n++;
                return n;
            }
        }

        /// <summary>Everyone still to beat in this wave, each slime of a stack counted.</summary>
        public int Left
        {
            get
            {
                int n = Waiting;
                foreach (var s in Slimes) if (s.live && !s.pretend) n += s.count;
                return n;
            }
        }

        public void StartWave(int wave)
        {
            PretendsLeave();
            Wave = Mathf.Max(1, wave);
            orders.Clear();
            nextOrder = 0;
            if (Rules.Around) SideFor(Wave);
            Plan(Wave);
            Begin();
        }

        /// <summary>A wave of one kind for tests: so many, in groups of this many.</summary>
        public void StartTest(TowerKind kind, int count, int ofGroup, int lane = -1)
        {
            PretendsLeave();
            Wave = Mathf.Max(1, Wave);
            orders.Clear();
            nextOrder = 0;
            planGroup = 0;
            planAt = 0f;
            for (int i = 0; i < count; i += ofGroup)
                Group(lane >= 0 ? lane : Rules.Around ? Side * 2 + planGroup % 2 : planGroup % 3, -1, (kind, Mathf.Min(ofGroup, count - i)));
            Begin();
        }

        private void Begin()
        {
            waveAt = Time;
            shift = 0f;
            cameAt = -99f;
            betweenWaves = false;
            cuedGroup = -1;
            Now = Phase.Wave;
            Tell(What.WaveOn, Wave, Vector3.zero, orders.Count);
        }

        /// <summary>Nobody's left and nobody waits (tests): none of them is paid, or counted as anything.</summary>
        public void Clean()
        {
            for (int g = 0; g < groups.Length; g++) groups[g].live = false;
            foreach (var s in Slimes)
            {
                if (!s.live) continue;
                if (!s.pretend) for (int i = 0; i < s.count; i++) fates[s.ids[i]] = Fate.Gone;
                Tell(What.Left, s);
                Shelve(s);
            }
            for (int i = 0; i < Bombs.Length; i++) Bombs[i].live = false;
            orders.Clear();
            nextOrder = 0;
            Quiet();
        }

        private void PretendsLeave()
        {
            foreach (var s in Slimes)
            {
                if (!s.live || !s.pretend) continue;
                Tell(What.Left, s);
                Shelve(s);
            }
        }

        // ------------------------------------------------------------------------------------------------ who comes

        private void Plan(int wave)
        {
            planGroup = 0;
            planAt = 0f;
            int block = (wave - 1) / 5, i = (wave - 1) % 5;
            // (All around: the two dunes of this wave's side, in turn.)
            int lane = Rules.Around ? Side * 2 + waveDice.Of(2) : waveDice.Of(3);
            int Other() => Rules.Around ? lane ^ 1 : (lane + 1 + waveDice.Of(2)) % 3;
            int Next() => lane = Other();
            // A group comes down one lane; later ones may split over two.
            int Split() => wave >= 4 && waveDice.Roll() < 0.5f ? Other() : -1;
            const TowerKind H = TowerKind.Hopper, R = TowerKind.Ram, F = TowerKind.Flyer, K = TowerKind.King;
            switch (i)
            {
                case 0:
                    Group(lane, -1, (H, 4));
                    Group(Next(), -1, (H, 4));
                    break;
                case 1:
                    Group(lane, -1, (H, 4));
                    // (The very first Ram is the only one of the second wave, with its last group: it's there to be learnt.)
                    if (wave == 2) Group(Next(), Split(), (H, 4));
                    else Group(Next(), Split(), (H, 4), (R, 1));
                    Group(Next(), Split(), (H, 4), (R, 1));
                    break;
                case 2:
                    Group(lane, Split(), (H, 5));
                    Group(Next(), Split(), (H, 4), (F, 2));
                    Group(Next(), Split(), (H, 5), (F, 2));
                    break;
                case 3:
                    Group(lane, Split(), (H, 5));
                    Group(Next(), Split(), (H, 5), (R, 1));
                    Group(Next(), Split(), (H, 5));
                    Group(Next(), Split(), (H, 5), (R, 1));
                    break;
                default:
                    Group(lane, Split(), (H, 5));
                    Group(Next(), -1, (K, 1), (H, 5));
                    if (block >= 2) Group(Next(), -1, (K, 1));
                    Group(Next(), Split(), (H, 5));
                    break;
            }
            // Each block of five: one small group more, a pair of flyers with one of them, and presents on some heads.
            for (int b = 0; b < block; b++) Group(Next(), Split(), (H, 4), (F, b < 2 ? 2 : 0));
            for (int pair = 0; pair < Mathf.Min(block, 3); pair++) Wrap();
        }

        // Two hoppers after each other in one group get presents.
        private void Wrap()
        {
            int from = waveDice.Of(orders.Count);
            for (int k = 0; k < orders.Count - 1; k++)
            {
                int j = (from + k) % (orders.Count - 1);
                if (orders[j].kind != TowerKind.Hopper || orders[j + 1].kind != TowerKind.Hopper || orders[j].group != orders[j + 1].group) continue;
                for (int two = 0; two < 2; two++)
                {
                    var o = orders[j + two];
                    o.kind = TowerKind.Gift;
                    orders[j + two] = o;
                }
                return;
            }
        }

        private void Group(int lane, int other, params (TowerKind kind, int count)[] who)
        {
            int block = Mathf.Max(0, (Wave - 1) / 5), n = 0;
            float times = Mathf.Pow(Rules.blockTimes, block);
            float gap = Mathf.Max(Rules.groupLeast, Rules.groupGap * times);
            if (planGroup > 0) planAt += gap;
            foreach (var (kind, count) in who)
                for (int k = 0; k < count; k++, n++)
                    orders.Add(new Order { kind = kind, lane = other >= 0 && n % 2 == 1 ? other : lane, group = planGroup, id = NewIdentity(), at = planAt + n * Rules.inGroup * times });
            planGroup++;
        }

        // ------------------------------------------------------------------------------------------------ out they come

        /// <summary>Why nobody comes just now though some wait: the field is full, or a stack was just made.</summary>
        public bool Full => Waiting > 0 && (Out >= Most || Held);

        // After a merge: two come, and then one for each that's beaten, for a few seconds.
        private bool Held => Time < holdUntil && cameSinceMerge >= Rules.afterMerge + killsSinceMerge;

        private void Admit()
        {
            if (Now == Phase.Break)
            {
                if (!Hold && Due(breakUntil)) StartWave(Wave + 1);
                return;
            }
            if (Now != Phase.Wave || nextOrder >= orders.Count) return;
            var o = orders[nextOrder];
            float at = waveAt + o.at - shift;
            // (All around their dune says so first.)
            if (Rules.Around)
            {
                if (!Cued(o, at)) return;
                at = waveAt + o.at - shift;
            }
            // A quick player doesn't wait for the clock.
            else if (Time < at && (nextOrder == 0 || orders[nextOrder - 1].group != o.group) && Foes <= Rules.early)
            {
                shift += at - Time;
                at = Time;
            }
            if (Time < at || Time < cameAt + 0.3f || Out >= Most || Held) return;
            var s = Bring(o.kind, o.id, o.lane, Mouth(o.lane));
            if (s == null) return;
            fates[o.id] = Fate.Out;
            nextOrder++;
            if (Rules.Around) CameOut(o);
            cameAt = Time;
            cameSinceMerge++;
        }

        // Where it comes in: its lane's gate; on foot never one right by the Knight.
        private Vector3 Mouth(int lane)
        {
            if (Rules.Around)
            {
                // Out of its dune, on the tower's side of it.
                var way = -MouthAt(lane).normalized;
                return MouthAt(lane) + way * 0.55f + Vector3.Cross(Vector3.up, way) * crowdDice.Between(-0.5f, 0.5f);
            }
            if (OnFoot && Flat(MouthAt(lane) - KnightAt).magnitude < 5.5f)
                for (int i = 0; i < 3; i++) if (Flat(MouthAt(i) - KnightAt).sqrMagnitude > Flat(MouthAt(lane) - KnightAt).sqrMagnitude) lane = i;
            return MouthAt(lane) + new Vector3(crowdDice.Between(-0.7f, 0.7f), 0f, crowdDice.Between(-0.3f, 0.3f));
        }

        public Vector3 MouthAt(int lane) => Rules.MouthAt(lane);

        private void WaveEnd()
        {
            if (Now != Phase.Wave || Waiting > 0 || Foes > 0 || Huddles > 0) return;
            foreach (var b in Bombs) if (b.live) return;
            Cleared = Mathf.Max(Cleared, Wave);
            int more = Rules.waveClear + (OnFoot ? 0 : Rules.standing * Standing);
            Points += more;
            betweenWaves = true;
            breakUntil = Time + Rules.between;
            Now = Phase.Break;
            Tell(What.WaveOff, Wave, Vector3.zero, more);
        }

        private void Finish()
        {
            if (Now == Phase.Over) return;
            Now = Phase.Over;
            Tell(What.Over, -1, KnightAt);
        }

        /// <summary>In a break: at least this long still to the next wave.</summary>
        public void Rest(float seconds)
        {
            if (Now == Phase.Break) breakUntil = Mathf.Max(breakUntil, Time + seconds);
        }

        /// <summary>Enough for this time: over, with what's been won. Only between two waves.</summary>
        public bool CashOut()
        {
            if (Now != Phase.Break) return false;
            Finish();
            return true;
        }

        /// <summary>Counts again whom there should be: null when all is well (tests, the Editor's inspector).</summary>
        public string Wrong()
        {
            if (Out > Most) return $"{Out} out, {Most} at most";
            if (PaidTwice > 0) return PaidTwice + " paid twice";
            int live = 0;
            foreach (var s in Slimes)
            {
                if (!s.live) continue;
                live++;
                if (s.pretend) continue;
                if (s.hp <= 0f) return $"slime {s.index} is out with no health";
                if (s.count < 1 || s.count > IdsMost || s.kind != TowerKind.Stack && s.count != 1) return $"slime {s.index}, a {s.kind}, is made of {s.count}";
                for (int i = 0; i < s.count; i++)
                {
                    if (fates[s.ids[i]] != Fate.Out) return $"slime {s.index} holds number {s.ids[i]}, which is {fates[s.ids[i]]}";
                    foreach (var o in Slimes)
                        if (o.live && !o.pretend)
                            for (int j = 0; j < o.count; j++)
                                if ((o != s || i != j) && o.ids[j] == s.ids[i]) return $"number {s.ids[i]} is out twice";
                }
                if (s.place >= 0 && places[s.post][s.place] != s.index) return $"slime {s.index} isn't in its place";
            }
            if (live != Out) return $"{live} live, {Out} counted";
            int held = 0;
            foreach (var s in Slimes) if (s.live && !s.pretend) held += s.count;
            int gone = 0, paid = 0;
            for (int i = 0; i < identities; i++)
            {
                if (fates[i] == Fate.Out) gone++;
                if (fates[i] == Fate.Paid) paid++;
            }
            if (gone != held) return $"{gone} numbers are out, {held} held";
            if (paid != Kills) return $"{paid} paid, {Kills} kills";
            for (int p = 0; p < Supports; p++)
            {
                int at = 0;
                for (int k = 0; k < Rules.perSupport; k++) if (places[p][k] >= 0) at++;
                int attack = 0;
                foreach (var s in Slimes) if (s.live && s.post == p && s.kind != TowerKind.Flyer && s.doing is Doing.Tell or Doing.Leap) attack++;
                if (attack > Rules.perSupport) return $"{attack} attack support {p}";
            }
            return null;
        }
    }
}
