using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Tower
{
    /// <summary>
    /// The Last Tower's rules, with nothing of Unity's scene in them: the slimes (plain data, used again and again: no Update,
    /// physics, NavMesh, Animator or PlayMaker of their own), the three supports, the waves, the merges, the fall and the Knight
    /// on foot. It thinks 20 times a second; what is drawn and hit goes smoothly between two of those (Middle). The same seed and
    /// the same hits give the same round, so the rules can be tried out without the game (TowerTests).
    /// The other parts: TowerSim.Crowd (where they go), .Sides (which side they come from), .Attacks, .Hits, .Merge, .Waves,
    /// .Powers (burns, blasts).
    /// </summary>
    public partial class TowerSim
    {
        public const float Step = 0.05f;
        public const int Supports = 3, Knight = 3;
        public const int IdsMost = 6, SeenMost = 32;

        /// <summary>Free: going to its place, or bouncing on it. Tell, Leap: an attack. Huddle: about to merge. Back: off the tower's wall, on its way to where it leapt from.</summary>
        public enum Doing : byte { Free, Tell, Leap, Dizzy, Huddle, Back }

        public enum Phase : byte { Practice, Wave, Break, Falling, Over }

        public enum What : byte
        {
            Came, Hurt, Stopped, ShellOff, Died, Left, Tell, Contact, SupportHurt, SupportCracked, SupportBroke, Fell, Landed,
            Huddle, HuddleOff, Merged, BombOut, BombShot, BombBlocked, BombLanded, KnightHurt, KnightBlocked, KnightMissed,
            WaveOn, WaveOff, Over, Patch, Blast, Breath, Rescued,
            /// <summary>All around: look to this side (its support's number, seconds). A dune (0-5) shakes (seconds), opens, shuts.</summary>
            Turn, Shake, Open, Shut,
        }

        /// <summary>Something that happened, for the looks and the sounds.</summary>
        public struct Event
        {
            public What what;
            public TowerKind kind;
            /// <summary>The slime's (or the bomb's, the support's) number, and its life's own id.</summary>
            public int index, id;
            public Vector3 at;
            public float value;
        }

        /// <summary>One slime out there. The same few are used again and again.</summary>
        public sealed class Slime
        {
            public int index, id;
            public bool live, shell, pretend, led;
            /// <summary>Stopped in the air at the tower: it flies back to where it leapt from (From).</summary>
            public bool thrown;
            public TowerKind kind;
            public Doing doing;
            /// <summary>Where it came from (0-2; all around the dune, 0-5) and what it's after: a support (0-2) or the Knight (3).</summary>
            public int lane, post;
            /// <summary>Its place there: 0 and 1 are at the support itself, the others wait behind. -1: none yet.</summary>
            public int place;
            public Vector3 pos, was, from, to, goal, facing, wasFacing;
            public float lift, wasLift, hp, full, since, until, next, hopAt, seen, side, stillAt, high;
            /// <summary>From here on nothing but its end stops a big attack.</summary>
            public float sure;
            public Vector3 stillPos;
            public int stuck, group, bombsLeft;
            // Whom it is made of: one, or a stack's four to six.
            public readonly int[] ids = new int[IdsMost];
            public readonly TowerKind[] kinds = new TowerKind[IdsMost];
            public int count;
            // Burns still owed, each to its own end.
            public readonly float[] burn = new float[IdsMost], burnEnd = new float[IdsMost];
            // The last attacks that hit it: one hit each.
            internal readonly int[] seenIds = new int[SeenMost];
            internal readonly float[] seenAt = new float[SeenMost];
            internal int seenNext;

            public bool Burning
            {
                get
                {
                    foreach (float b in burn) if (b > 0f) return true;
                    return false;
                }
            }
        }

        public sealed class Support
        {
            public float hp, full;
            public bool Stands => hp > 0f;
            public bool cracked;
            public Vector3 pad, outward;
        }

        public struct Bomb
        {
            public bool live, atKnight;
            public int owner, post;
            public Vector3 from, to, pos, was;
            public float at, seconds;
        }

        public readonly TowerRules Rules;
        public readonly Slime[] Slimes;
        public readonly Support[] Posts = new Support[Supports];
        public readonly Bomb[] Bombs = new Bomb[12];
        public readonly List<Event> Events = new(256);
        /// <summary>At most this many out at once.</summary>
        public readonly int Most;

        public Phase Now { get; private set; } = Phase.Practice;
        public float Time { get; private set; }
        /// <summary>How far the looks are from the last thought to the next (0-1).</summary>
        public float Between { get; private set; }
        public int Out { get; private set; }
        public bool OnFoot { get; private set; }
        /// <summary>The Knight on foot: where they stand, where they look, their health.</summary>
        public Vector3 KnightAt;
        public Vector3 KnightLooks = Vector3.forward;
        public float KnightHealth { get; private set; }
        /// <summary>Asked when something would hit: from where, where it lands, a big one. True: a shield is in the way.</summary>
        public Func<Vector3, Vector3, bool, bool> Blocks;
        /// <summary>Set: flyers aim at each support's clover on the rail, where a shield can catch it (the Knight's Arsenal).</summary>
        public Vector3[] Rail;

        // What happened over the whole try.
        public int Points { get; private set; }
        public int Xp { get; private set; }
        public int Kills { get; private set; }
        public int KillsOnFoot { get; private set; }
        public int Merges { get; private set; }
        public int Rescues { get; private set; }
        public int FellInWave { get; private set; }
        /// <summary>The most out at once, ever (never over Most).</summary>
        public int Peak { get; private set; }
        public float[] SupportTook { get; } = new float[Supports];

        private TowerDice waveDice, crowdDice;
        private float left, orientUntil, guardUntil, heavyAt = -99f;
        private int lastId, thoughts;

        public TowerSim(TowerRules rules, int most, int seed)
        {
            Rules = rules;
            Most = Mathf.Clamp(most, 1, 80);
            waveDice = new TowerDice(seed);
            crowdDice = new TowerDice(seed ^ 0x5bd1e995);
            mirrored = (seed & 1) == 1;
            Slimes = new Slime[Most];
            for (int i = 0; i < Most; i++) Slimes[i] = new Slime { index = i, group = -1, place = -1 };
            for (int i = 0; i < Supports; i++)
            {
                var pad = rules.PadAt(i);
                Posts[i] = new Support { hp = rules.support, full = rules.support, pad = pad, outward = pad.normalized };
            }
            for (int p = 0; p < places.Length; p++)
            {
                places[p] = new int[Most + 8];
                Array.Fill(places[p], -1);
            }
            KnightHealth = rules.knight;
        }

        public int Standing
        {
            get
            {
                int n = 0;
                foreach (var p in Posts) if (p.Stands) n++;
                return n;
            }
        }

        // ------------------------------------------------------------------------------------------------ time

        /// <summary>Time goes on. The events of this call are in Events until the next.</summary>
        public void Advance(float seconds)
        {
            Events.Clear();
            Carry(seconds);
        }

        /// <summary>As Advance, but the events of before stay.</summary>
        public void Carry(float seconds)
        {
            left += Mathf.Clamp(seconds, 0f, 0.25f);
            while (left >= Step)
            {
                left -= Step;
                Think();
            }
            Between = left / Step;
        }

        // It's time (a hair before counts: two sums of the same seconds needn't be the same number).
        private bool Due(float at) => Time >= at - 0.001f;

        private void Think()
        {
            // (Counted, not added up: 1.2 s is always the same number of thoughts.)
            Time = ++thoughts * Step + 0.0005f;
            foreach (var s in Slimes)
            {
                if (!s.live) continue;
                s.was = s.pos;
                s.wasLift = s.lift;
                s.wasFacing = s.facing;
            }
            if (Now == Phase.Over) return;
            if (Now != Phase.Falling)
            {
                Admit();
                Burns();
                Powers();
                Merging();
                Places();
                foreach (var s in Slimes) if (s.live) Mind(s);
                Apart();
                ThrowOn();
            }
            else
            {
                foreach (var s in Slimes) if (s.live) Bounce(s);
            }
            WaveEnd();
        }

        /// <summary>Its middle, where it's drawn and hit now.</summary>
        public Vector3 Middle(Slime s)
        {
            var at = Vector3.LerpUnclamped(s.was, s.pos, Between);
            at.y += Mathf.LerpUnclamped(s.wasLift, s.lift, Between) + MiddleOf(s.kind);
            return at;
        }

        /// <summary>Its feet, where it's drawn now.</summary>
        public Vector3 Feet(Slime s)
        {
            var at = Vector3.LerpUnclamped(s.was, s.pos, Between);
            at.y += Mathf.LerpUnclamped(s.wasLift, s.lift, Between);
            return at;
        }

        public Vector3 Facing(Slime s) => Vector3.LerpUnclamped(s.wasFacing, s.facing, Between).normalized;

        public float MiddleOf(TowerKind kind) => kind == TowerKind.Flyer ? 0f : Rules.middle * Rules.Of(kind).size;

        public float Radius(TowerKind kind) => (kind == TowerKind.Flyer ? Rules.flyerBall : Rules.ball) * Rules.Of(kind).size;

        private void Tell(What what, Slime s, float value = 0f) =>
            Events.Add(new Event { what = what, kind = s.kind, index = s.index, id = s.id, at = Middle(s), value = value });

        private void Tell(What what, int index, Vector3 at, float value = 0f, int id = 0) =>
            Events.Add(new Event { what = what, index = index, id = id, at = at, value = value });

        // ------------------------------------------------------------------------------------------------ slimes out and in

        private Slime Spare()
        {
            foreach (var s in Slimes) if (!s.live) return s;
            return null;
        }

        private Slime Bring(TowerKind kind, int identity, int lane, Vector3 at)
        {
            var s = Spare();
            if (s == null) return null;
            var of = Rules.Of(kind);
            Fresh(s, kind);
            s.lane = lane;
            s.hp = s.full = of.health;
            s.shell = kind == TowerKind.Gift;
            s.count = 1;
            s.ids[0] = identity;
            s.kinds[0] = kind;
            s.pos = s.was = s.goal = s.stillPos = at;
            s.side = crowdDice.Between(-1f, 1f);
            s.hopAt = Time + crowdDice.Roll() * 0.4f;
            s.next = Time + 0.3f;
            // (From a new side: the player has turned round before anything hits.)
            if (Rules.Around && !OnFoot) s.next = Mathf.Max(s.next, safeUntil - of.tell - of.leap);
            s.facing = s.wasFacing = -Flat(at).normalized;
            if (kind == TowerKind.Flyer)
            {
                s.pos.y = s.was.y = Rules.Around ? 0.9f : 2.2f;
                s.high = Rules.AnchorHigh + crowdDice.Between(-0.2f, 0.25f);
            }
            s.post = OnFoot ? Knight : Choose(s);
            Tell(What.Came, s);
            return s;
        }

        // A slot taken for a new life: nothing of the one before in it.
        private void Fresh(Slime s, TowerKind kind)
        {
            s.live = true;
            s.id = ++lastId;
            s.kind = kind;
            s.doing = Doing.Free;
            s.shell = s.pretend = s.led = s.thrown = false;
            s.place = -1;
            s.group = -1;
            s.count = 0;
            s.lift = s.wasLift = 0f;
            s.since = s.until = s.next = s.sure = 0f;
            s.seen = Time;
            s.stillAt = Time;
            s.stuck = 0;
            s.high = 0f;
            Array.Clear(s.burn, 0, IdsMost);
            Array.Clear(s.burnEnd, 0, IdsMost);
            Array.Clear(s.seenIds, 0, SeenMost);
            Array.Clear(s.seenAt, 0, SeenMost);
            s.seenNext = 0;
            Out++;
            Peak = Mathf.Max(Peak, Out);
        }

        // Back in the pool: no points, no sound. Whoever takes it out says why.
        private void Shelve(Slime s)
        {
            LeavePlace(s);
            s.live = false;
            s.group = -1;
            Out--;
        }

        /// <summary>A slime put out by a test or an Editor command. Pretend: for practice, worth nothing, attacks nothing.</summary>
        public Slime Put(TowerKind kind, int lane, Vector3 at, float hp = -1f, bool pretend = false)
        {
            if (Out >= Most) return null;
            int identity = pretend ? -1 : NewIdentity();
            var s = Bring(kind, identity, lane, at);
            if (s == null) return null;
            s.pretend = pretend;
            if (identity >= 0) fates[identity] = Fate.Out;
            if (hp > 0f) s.hp = hp;
            return s;
        }

        public static Vector3 Flat(Vector3 v) => new(v.x, 0f, v.z);

        /// <summary>A flat direction turned by so many degrees, to the right. (Unity's own turning needs Unity: the tests don't.)</summary>
        public static Vector3 Spin(Vector3 v, float degrees)
        {
            float a = degrees * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            return new Vector3(v.x * c + v.z * s, 0f, v.z * c - v.x * s);
        }

        /// <summary>From one flat direction towards another, so many degrees at most.</summary>
        public static Vector3 Turn(Vector3 from, Vector3 to, float degrees)
        {
            float angle = Mathf.Atan2(from.z * to.x - from.x * to.z, from.x * to.x + from.z * to.z) * Mathf.Rad2Deg;
            return Mathf.Abs(angle) <= degrees ? to : Spin(from, Mathf.Sign(angle) * degrees).normalized;
        }
    }
}
