using UnityEngine;

namespace Game.Tower
{
    // What the player's things do to them. One attack (an arrow, a throw, a slash, a blast) hurts one slime once, whatever it
    // does on the way: also when that slime merges in the same moment.
    public partial class TowerSim
    {
        /// <summary>What a line through the field meets first.</summary>
        public struct Touch
        {
            public Slime slime;
            /// <summary>A bomb's number, or -1.</summary>
            public int bomb;
            public Vector3 at;
            /// <summary>0 at the line's start, 1 at its end.</summary>
            public float along;
            /// <summary>The spot that stops its big attack: the ram's face, the king's crown, the stack's front.</summary>
            public bool weak;
            public bool Any => slime != null || bomb >= 0;
        }

        private int lastAttack;

        /// <summary>A number for one attack of the player's.</summary>
        public int NewAttack() => ++lastAttack;

        /// <summary>
        /// A number for what an attack sets off (the skills): the ones it has hit by now aren't hurt by that as well. Everyone else is,
        /// and the attack itself goes on through them.
        /// </summary>
        public int Following(int attack)
        {
            int own = NewAttack();
            if (attack != 0) foreach (var s in Slimes) if (s.live && Knows(s, attack)) Learn(s, own);
            return own;
        }

        /// <summary>The first thing this thick line meets now (the slimes where they're drawn). Not the ones this attack hit already.</summary>
        public Touch Line(Vector3 a, Vector3 b, float thick, int attack = 0)
        {
            var best = new Touch { bomb = -1, along = 2f };
            foreach (var s in Slimes)
            {
                if (!s.live || attack != 0 && Knows(s, attack)) continue;
                var middle = Middle(s);
                float r = Radius(s.kind);
                // (The crown sits on top: a line that grazes both is the crown's.)
                if (s.kind == TowerKind.King && Meets(a, b, CrownOf(s), r * 0.55f + thick, out float c))
                {
                    if (c < best.along) best = new Touch { slime = s, bomb = -1, along = c, at = Vector3.Lerp(a, b, c), weak = true };
                    continue;
                }
                if (!Meets(a, b, middle, r + thick, out float t) || t >= best.along) continue;
                var at = Vector3.Lerp(a, b, t);
                best = new Touch { slime = s, bomb = -1, along = t, at = at, weak = IsFront(s, middle, at, r) };
            }
            for (int i = 0; i < Bombs.Length; i++)
            {
                if (!Bombs[i].live || !Meets(a, b, BombAt(Bombs[i]), Rules.bombBall + thick, out float t) || t >= best.along) continue;
                best = new Touch { bomb = i, along = t, at = Vector3.Lerp(a, b, t) };
            }
            return best;
        }

        /// <summary>The king's crown: the spot that stops its slam.</summary>
        public Vector3 CrownOf(Slime s) => Middle(s) + Vector3.up * (Radius(s.kind) * 1.05f);

        public static bool IsFront(Slime s, Vector3 middle, Vector3 at, float r) =>
            s.kind is TowerKind.Ram or TowerKind.Stack && Vector3.Dot(at - middle, s.facing) > r * (s.kind == TowerKind.Stack ? 0f : 0.3f);

        /// <summary>Where a line first comes this near a point.</summary>
        public static bool Meets(Vector3 a, Vector3 b, Vector3 p, float r, out float t)
        {
            t = 0f;
            var d = b - a;
            var m = a - p;
            float c = m.sqrMagnitude - r * r;
            if (c <= 0f) return true;
            float dd = d.sqrMagnitude;
            if (dd < 1e-8f) return false;
            float h = Vector3.Dot(m, d);
            if (h >= 0f) return false;
            float disc = h * h - dd * c;
            if (disc < 0f) return false;
            t = (-h - Mathf.Sqrt(disc)) / dd;
            return t <= 1f;
        }

        /// <summary>An arrow, a hammer, a blade on this one. Heavy: it stops a ram from any side. False: this attack hit it already.</summary>
        public bool Strike(in Touch touch, int attack, float damage, bool heavy = false)
        {
            if (touch.bomb >= 0)
            {
                if (!Bombs[touch.bomb].live) return false;
                Bombs[touch.bomb].live = false;
                Tell(What.BombShot, touch.bomb, touch.at);
                return true;
            }
            var s = touch.slime;
            if (s == null || !s.live || !Learn(s, attack)) return false;
            // The present takes it, unless it came in low: under the box, on the slime itself.
            if (s.shell && touch.at.y > Middle(s).y - Radius(s.kind) * 0.1f)
            {
                Unwrap(s);
                return true;
            }
            Hurt(s, damage, attack);
            if (!s.live) return true;
            if (s.doing is Doing.Tell or Doing.Leap)
            {
                bool stops = s.kind switch
                {
                    TowerKind.Ram => touch.weak || heavy,
                    TowerKind.King or TowerKind.Stack => touch.weak,
                    _ => true,
                };
                // (A big one that's as good as there is on its way.)
                if (stops && !(s.doing == Doing.Leap && Rules.Of(s.kind).heavy && Due(s.sure))) Stun(s, Rules.Of(s.kind).dizzy);
            }
            else if (!Rules.Of(s.kind).heavy && s.doing != Doing.Huddle) Stun(s, 0.25f);
            return true;
        }

        private void Unwrap(Slime s)
        {
            s.shell = false;
            Tell(What.ShellOff, s);
            if (s.doing != Doing.Huddle) Stun(s, Rules.gift.dizzy);
        }

        /// <summary>
        /// A blast: everyone within reach once, less towards its edge (edge: the share left there). Push: the light ones are
        /// thrown away from the support, metres. How many it hurt.
        /// </summary>
        public int Area(Vector3 at, float reach, float damage, float edge, int attack, float push = 0f)
        {
            int n = 0;
            for (int i = 0; i < Most; i++)
            {
                var s = Slimes[i];
                if (!s.live) continue;
                float far = (Middle(s) - at).magnitude - Radius(s.kind);
                if (far > reach || !Learn(s, attack)) continue;
                n++;
                float share = Mathf.Lerp(1f, edge, Mathf.Clamp01(far / Mathf.Max(0.01f, reach)));
                if (s.shell && push > 0f) Unwrap(s);
                Hurt(s, damage * share, attack);
                if (s.live && push > 0f) Push(s, at, push);
            }
            for (int i = 0; i < Bombs.Length; i++)
            {
                if (!Bombs[i].live || (BombAt(Bombs[i]) - at).magnitude >= reach) continue;
                Bombs[i].live = false;
                Tell(What.BombShot, i, BombAt(Bombs[i]));
            }
            return n;
        }

        // Off the support, out into the field: it has to come back and find a place again.
        private void Push(Slime s, Vector3 from, float metres)
        {
            if (Rules.Of(s.kind).heavy || s.kind == TowerKind.Flyer || s.doing == Doing.Huddle) return;
            var outward = s.post == Knight ? Flat(s.pos - KnightAt) : Posts[s.post].outward;
            if (outward.sqrMagnitude < 0.01f) outward = Vector3.forward;
            var way = Flat(s.pos - from);
            way = (way.sqrMagnitude > 0.0025f ? way.normalized * 0.6f : Vector3.zero) + outward.normalized;
            s.pos += way.normalized * metres;
            Keep(s);
            LeavePlace(s);
            Stun(s, 0.5f);
        }

        // ------------------------------------------------------------------------------------------------ who was hit by what

        private static bool Knows(Slime s, int attack)
        {
            for (int i = 0; i < SeenMost; i++) if (s.seenIds[i] == attack) return true;
            return false;
        }

        // True: new to it, and now it knows.
        private bool Learn(Slime s, int attack) => Learn(s, attack, Time);

        private static bool Learn(Slime s, int attack, float at)
        {
            if (attack == 0) return true;
            if (Knows(s, attack)) return false;
            s.seenIds[s.seenNext] = attack;
            s.seenAt[s.seenNext] = at;
            s.seenNext = (s.seenNext + 1) % SeenMost;
            return true;
        }

        private void Hurt(Slime s, float damage, int attack, bool burnt = false)
        {
            if (!s.live || damage <= 0f) return;
            float took = Mathf.Min(s.hp, damage);
            s.hp -= took;
            Damage += took;
            if (s.hp > 0.001f)
            {
                if (!burnt) Tell(What.Hurt, s, took);
                return;
            }
            s.hp = 0f;
            Die(s, attack);
        }

        /// <summary>All the health taken so far, by anything.</summary>
        public float Damage { get; private set; }

        // Out for good: whom it was made of is paid now, each once.
        private void Die(Slime s, int attack)
        {
            int points = 0;
            if (!s.pretend)
                for (int i = 0; i < s.count; i++)
                {
                    int id = s.ids[i];
                    if (fates[id] == Fate.Paid)
                    {
                        PaidTwice++;
                        continue;
                    }
                    fates[id] = Fate.Paid;
                    var of = Rules.Of(s.kinds[i]);
                    points += of.points;
                    Xp += of.xp;
                    Kills++;
                    if (OnFoot) KillsOnFoot++;
                    killsSinceMerge++;
                }
            Points += points;
            Tell(What.Died, s, points);
            int g = s.group;
            var at = Middle(s);
            Shelve(s);
            if (g >= 0 && Members(g) < 2) Scatter(g);
            KillBy(attack, at);
        }

        /// <summary>For the tests: identities paid more than once (never).</summary>
        public int PaidTwice { get; private set; }
    }
}
