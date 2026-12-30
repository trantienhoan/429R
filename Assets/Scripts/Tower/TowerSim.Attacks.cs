using UnityEngine;

namespace Game.Tower
{
    // What they do there: a tell, a leap, and only then a hit. Anything that stops one before its contact stops the hit too.
    public partial class TowerSim
    {
        /// <summary>Big tells going on now.</summary>
        public int Heavies
        {
            get
            {
                int n = 0;
                foreach (var s in Slimes) if (s.live && s.doing is Doing.Tell or Doing.Leap && Rules.Of(s.kind).heavy) n++;
                return n;
            }
        }

        private int FootAttackers
        {
            get
            {
                int n = 0;
                foreach (var s in Slimes) if (s.live && s.doing is Doing.Tell or Doing.Leap && s.kind != TowerKind.Flyer && !Rules.Of(s.kind).heavy) n++;
                return n;
            }
        }

        private bool HeavyMay() => Heavies < Rules.heavies && Time >= heavyAt + Rules.heavyGap;

        /// <summary>The Knight sees this spot (a little more than the headset shows doesn't count).</summary>
        public bool InView(Vector3 at)
        {
            var to = Flat(at - KnightAt);
            var looks = Flat(KnightLooks);
            return to.sqrMagnitude < 0.01f || looks.sqrMagnitude < 0.01f || Vector3.Angle(to, looks) <= Rules.view;
        }

        private void TryAttack(Slime s, bool there)
        {
            if (!Due(s.next)) return;
            var of = Rules.Of(s.kind);
            if (s.post != Knight)
            {
                if (s.place < 0 || s.place >= Front(s.post) || !Posts[s.post].Stands) return;
                if (!there && Flat(s.pos - s.goal).sqrMagnitude > 0.16f) return;
                if (of.heavy && !HeavyMay()) return;
                Start(s, of, of.tell);
                return;
            }
            if (!Due(orientUntil)) return;
            float far = Flat(s.pos - KnightAt).magnitude;
            float reach = s.kind == TowerKind.Ram ? 5.5f : s.kind == TowerKind.King ? 4f : Rules.ring + 0.9f;
            if (far > reach || far < 1f) return;
            if (of.heavy ? !HeavyMay() : FootAttackers >= Rules.footAttackers) return;
            bool seen = InView(s.pos);
            if (seen) s.seen = Time;
            // Out of view it waits, then says so for longer; a big one never comes from there.
            else if (of.heavy || Time < s.seen + Rules.unseenWaits) return;
            Start(s, of, seen ? of.tell : of.tell * Rules.unseenTell);
        }

        private void Start(Slime s, TowerRules.Slime of, float tell)
        {
            s.doing = Doing.Tell;
            s.since = Time;
            s.next = Time + Mathf.Max(of.every, tell + of.leap + 0.2f);
            s.sure = Time + tell;
            // (The way to the wall is longer than a leap on the spot: it's off sooner, and there at the same moment.)
            tell = Mathf.Max(0.1f, tell + of.leap - LeapOf(s));
            s.until = Time + tell;
            s.from = Flat(s.pos);
            if (of.heavy) heavyAt = Time;
            if (s.post == Knight)
            {
                // Where the Knight stands now: a step aside, and it misses. The ram goes on past it.
                var to = Flat(KnightAt - s.pos);
                float far = to.magnitude;
                to /= Mathf.Max(0.01f, far);
                s.to = Flat(KnightAt) + to * (s.kind == TowerKind.Ram ? 1.2f : -0.15f);
                s.facing = to;
            }
            else
            {
                var p = Posts[s.post];
                // At the support itself, a little to its own side. All around: the tower's wall under that side (the king comes
                // down before it, and his wave does the rest).
                var side = Vector3.Cross(Vector3.up, p.outward);
                float off = Vector3.Dot(s.pos - p.pad, side);
                if (!Rules.Around) s.to = p.pad - p.outward * 0.4f + side * (off * 0.6f);
                else if (s.kind == TowerKind.King) s.to = Flat(s.pos) - p.outward * 0.7f;
                else s.to = p.outward * (Rules.wallOut + Radius(s.kind) * 0.85f + (s.kind == TowerKind.Ram ? 0.12f : 0f)) + side * Mathf.Clamp(off * 0.45f, -0.3f, 0.3f);
                s.facing = Flat(s.to - s.pos).normalized;
            }
            Tell(What.Tell, s, tell);
        }

        private void Leap(Slime s)
        {
            s.doing = Doing.Leap;
            s.since = Time;
            s.until = Time + LeapOf(s);
            s.from = s.kind == TowerKind.Flyer ? s.pos : Flat(s.pos);
        }

        /// <summary>It goes for the tower's wall, from where it winds up.</summary>
        public bool AtWall(Slime s) => Rules.Around && s.post != Knight && s.kind != TowerKind.Flyer;

        /// <summary>Seconds from the end of its tell to its hit.</summary>
        public float LeapOf(Slime s) => AtWall(s) ? Rules.Of(s.kind).wall : Rules.Of(s.kind).leap;

        /// <summary>The king's wave on its way from where he came down (0) to the wall (1). Under 0: there's none.</summary>
        public float WaveOf(Slime s)
        {
            if (s.kind != TowerKind.King || s.doing != Doing.Leap || !AtWall(s)) return -1f;
            float t = (Time - s.since) / LeapOf(s);
            return t < KingJump ? -1f : Mathf.Clamp01((t - KingJump) / (1f - KingJump));
        }

        // The first part of his attack is his jump.
        private const float KingJump = 0.45f;

        // How high on the wall it hits it.
        private static float WallHigh(TowerKind kind) => kind == TowerKind.Ram ? 0f : kind == TowerKind.Stack ? 0.7f : 1f;

        // At the wall. True: this moment it hits.
        private bool LeapAtWall(Slime s, float t)
        {
            if (s.kind == TowerKind.King)
            {
                float u = Mathf.Clamp01(t / KingJump);
                s.pos = Vector3.Lerp(s.from, s.to, u);
                s.lift = 4f * u * (1f - u) * 1.2f;
                return t >= 1f;
            }
            float high = WallHigh(s.kind);
            // (The ram gathers speed; the others fly.)
            float go = s.kind == TowerKind.Ram ? t * (0.55f + 0.45f * t) : t;
            s.pos = Vector3.Lerp(s.from, s.to, go);
            s.lift = s.kind == TowerKind.Ram ? 0.1f * Mathf.Abs(Mathf.Sin(t * 9f)) * (1f - t) : 4f * t * (1f - t) * 0.95f + high * t;
            return t >= 1f;
        }

        // Off the wall again, in one bounce, to where it leapt from.
        private void Bounced(Slime s)
        {
            float t = Due(s.until) ? 1f : Mathf.Clamp01((Time - s.since) / Mathf.Max(0.05f, s.until - s.since)), go = 1f - (1f - t) * (1f - t), high = WallHigh(s.kind);
            s.pos = Vector3.Lerp(s.to, s.from, go);
            s.lift = high * (1f - t) + 4f * t * (1f - t) * (s.kind == TowerKind.Ram ? 0.12f : 0.7f);
            if (t < 1f) return;
            s.lift = 0f;
            Free(s);
        }

        private void Leaping(Slime s)
        {
            var of = Rules.Of(s.kind);
            if (s.kind == TowerKind.Flyer)
            {
                Drop(s);
                return;
            }
            float t = Due(s.until) ? 1f : Mathf.Clamp01((Time - s.since) / LeapOf(s));
            if (AtWall(s))
            {
                if (!LeapAtWall(s, t)) return;
                if (Posts[s.post].Stands)
                {
                    Tell(What.Contact, s);
                    HurtSupport(s.post, HurtOf(s.kind));
                }
                // (The last one may just have gone: it's in the fall's hands now. Or this one broke: it's off to another.)
                if (!s.live || s.doing != Doing.Leap || !AtWall(s)) return;
                if (s.kind == TowerKind.King)
                {
                    Free(s);
                    return;
                }
                s.doing = Doing.Back;
                s.since = Time;
                s.until = Time + (s.kind == TowerKind.Ram ? 0.65f : s.kind == TowerKind.Stack ? 0.55f : 0.36f);
                return;
            }
            var before = s.pos;
            s.pos = Vector3.Lerp(s.from, s.to, t);
            float high = s.kind == TowerKind.King ? 1.3f : s.kind == TowerKind.Stack ? 0.7f : s.kind == TowerKind.Ram ? 0.12f : 0.4f;
            s.lift = 4f * t * (1f - t) * high;
            // The ram hits what it goes through; the others where they land.
            bool lands = t >= 1f;
            if (s.post == Knight)
            {
                if (s.kind == TowerKind.Ram ? NearSegment(before, s.pos, KnightAt) <= Radius(s.kind) + Rules.body : lands && Flat(s.pos - KnightAt).magnitude <= Reach(s.kind))
                {
                    Meet(s, of);
                    return;
                }
                if (lands) Tell(What.KnightMissed, s);
            }
            else if (lands && Posts[s.post].Stands)
            {
                Tell(What.Contact, s);
                HurtSupport(s.post, HurtOf(s.kind));
            }
            // (The last support may just have gone: it's in the fall's hands now.)
            if (lands && s.live && s.doing == Doing.Leap) Free(s);
        }

        private float HurtOf(TowerKind kind) => kind == TowerKind.Stack ? Rules.hopper.hurts * Mathf.Clamp(Rules.stackTimes, 1f, 3f) : Rules.Of(kind).hurts;

        // How far from where it lands it still hits.
        private float Reach(TowerKind kind) => kind == TowerKind.King ? 1.6f : kind == TowerKind.Stack ? 0.9f : Radius(kind) + Rules.body + 0.15f;

        private static float NearSegment(Vector3 a, Vector3 b, Vector3 p)
        {
            a = Flat(a);
            b = Flat(b);
            p = Flat(p);
            var d = b - a;
            float t = d.sqrMagnitude > 1e-6f ? Mathf.Clamp01(Vector3.Dot(p - a, d) / d.sqrMagnitude) : 0f;
            return (a + d * t - p).magnitude;
        }

        // A leap reached the Knight.
        private void Meet(Slime s, TowerRules.Slime of)
        {
            // (Where it comes from, not where it lands: that's at the Knight's feet, behind any shield.)
            var from = Flat(s.from) + Vector3.up * MiddleOf(s.kind);
            bool blocked = Blocks != null && Blocks(from, KnightAt, of.heavy);
            // Back off it, dizzy when it met a shield.
            var away = Flat(s.pos - KnightAt);
            s.pos = Flat(KnightAt) + (away.sqrMagnitude > 0.01f ? away.normalized : ringWay) * Mathf.Max(away.magnitude, 0.9f);
            if (blocked)
            {
                Tell(What.KnightBlocked, s);
                Stun(s, Rules.blocked);
                return;
            }
            Free(s);
            HurtKnight(of.hurtsKnight, from, s);
        }

        private void HurtKnight(float damage, Vector3 from, Slime by)
        {
            if (!OnFoot || Now == Phase.Over || !Due(guardUntil)) return;
            guardUntil = Time + Rules.guard;
            KnightHealth = Mathf.Max(0f, KnightHealth - damage);
            Events.Add(new Event { what = What.KnightHurt, kind = by != null ? by.kind : TowerKind.Flyer, index = by != null ? by.index : -1, id = by != null ? by.id : 0, at = from, value = damage });
            if (KnightHealth <= 0f) Finish();
        }

        private void HurtSupport(int post, float damage)
        {
            var p = Posts[post];
            if (!p.Stands || OnFoot || Now == Phase.Falling) return;
            float took = Mathf.Min(p.hp, damage);
            p.hp -= took;
            SupportTook[post] += took;
            Tell(What.SupportHurt, post, p.pad, took);
            if (!p.cracked && p.hp <= p.full * 0.5f)
            {
                p.cracked = true;
                if (p.Stands) Tell(What.SupportCracked, post, p.pad);
            }
            if (p.Stands) return;
            Tell(What.SupportBroke, post, p.pad);
            if (Standing > 0) Reroute(post);
            else Collapse();
        }

        /// <summary>A support goes at once (the Editor's command, tests).</summary>
        public void Break(int post)
        {
            if (Posts[post].Stands) HurtSupport(post, Posts[post].hp);
        }

        // Its support is gone: its attack is off, and it looks for another.
        private void Reroute(int post)
        {
            for (int i = 0; i < Bombs.Length; i++) if (Bombs[i].live && !Bombs[i].atKnight && Bombs[i].post == post) Bombs[i].live = false;
            if (Rules.Around) SideGone(post);
            foreach (var s in Slimes)
            {
                if (!s.live || s.pretend || s.post != post) continue;
                LeavePlace(s);
                s.post = Choose(s);
                if (s.doing is Doing.Tell or Doing.Leap or Doing.Back) Stun(s, 0.3f + crowdDice.Roll() * 0.4f);
            }
        }

        // The last support: once, whatever hits in the same moment. Nobody is lost, nobody comes, nothing hits until Land.
        private void Collapse()
        {
            if (Now == Phase.Falling || OnFoot) return;
            Now = Phase.Falling;
            FellInWave = Wave;
            Quiet();
            for (int i = 0; i < Bombs.Length; i++) Bombs[i].live = false;
            for (int g = 0; g < groups.Length; g++) if (groups[g].live) Scatter(g);
            foreach (var s in Slimes)
            {
                if (!s.live) continue;
                LeavePlace(s);
                if (s.doing is Doing.Tell or Doing.Leap or Doing.Back) Free(s);
                s.thrown = false;
                s.post = Knight;
                s.lift = s.kind == TowerKind.Flyer ? s.lift : 0f;
            }
            Tell(What.Fell, -1, Vector3.zero);
        }

        /// <summary>The Knight stands on the ground now (the fade is over): they come for them after a moment.</summary>
        public void Land(Vector3 at, Vector3 looks)
        {
            if (Now != Phase.Falling) return;
            KnightAt = Flat(at);
            KnightLooks = looks;
            ringWay = Flat(looks).sqrMagnitude > 0.01f ? Flat(looks).normalized : Vector3.forward;
            OnFoot = true;
            orientUntil = Time + Rules.orient;
            foreach (var s in Slimes)
            {
                if (!s.live) continue;
                s.post = Knight;
                s.next = Mathf.Max(s.next, orientUntil + crowdDice.Roll() * 0.8f);
                s.seen = s.stillAt = Time;
                // A clear ring round the Knight (they stand at the supports, over 3 m away: this is for whoever leapt).
                var d = Flat(s.pos - KnightAt);
                if (d.magnitude < Rules.clear) s.pos = KnightAt + (d.sqrMagnitude > 0.01f ? d.normalized : ringWay) * Rules.clear + Vector3.up * s.pos.y;
            }
            // (Now the wave goes on, or is over if the last one fell with it.)
            Now = betweenWaves ? Phase.Break : Phase.Wave;
            Tell(What.Landed, -1, KnightAt);
        }

        private void Stun(Slime s, float seconds)
        {
            bool was = s.doing is Doing.Tell or Doing.Leap;
            // (Nobody lies about under the deck, where they can't be seen: back out it goes.)
            s.thrown |= s.doing is Doing.Leap or Doing.Back && Rules.Around && !OnFoot && s.kind is not (TowerKind.Flyer or TowerKind.King);
            s.doing = Doing.Dizzy;
            s.since = Time;
            s.until = Mathf.Max(s.until, Time + seconds);
            s.until = Mathf.Min(s.until, Time + Mathf.Max(seconds, 0.05f));
            s.next = Mathf.Max(s.next, s.until + 0.2f);
            if (was) Tell(What.Stopped, s);
        }

        // ------------------------------------------------------------------------------------------------ the flyers

        private void Fly(Slime s)
        {
            Vector3 at;
            if (s.post == Knight)
            {
                float turn = s.index % 2 == 0 ? 28f : -28f;
                at = Flat(KnightAt) + Spin(ringWay, turn) * 4.2f + Vector3.up * (s.high - 0.6f);
            }
            else
            {
                var p = Posts[s.post];
                at = p.pad + p.outward * Rules.AnchorOut + Vector3.Cross(Vector3.up, p.outward) * (s.index % 2 == 0 ? 0.6f : -0.6f) + Vector3.up * s.high;
            }
            s.goal = at;
            // (Never over the player's head: round the tower, or round the Knight.)
            var by = Past(s, at);
            bool detour = by != at;
            if (detour) by.y = at.y;
            var to = by - s.pos;
            float far = to.magnitude, go = Rules.flyer.speed * Step;
            if (far > 0.02f) s.pos += to * Mathf.Min(1f, go / far);
            s.lift = Mathf.Sin((Time - s.hopAt) * 3.4f) * Rules.flyer.hop;
            s.facing = Turn(s.facing, far > 0.8f ? Flat(to).normalized : Ahead(s));
            if (detour || far > 0.35f || !Due(s.next)) return;
            if (s.post == Knight)
            {
                if (!Due(orientUntil)) return;
                bool seen = InView(s.pos);
                if (seen) s.seen = Time;
                else if (Time < s.seen + Rules.unseenWaits) return;
            }
            else if (!Posts[s.post].Stands) return;
            Start(s, Rules.flyer, Rules.flyer.tell);
            s.to = s.post == Knight ? Flat(KnightAt) + Vector3.up * 1f : Rail != null ? Rail[s.post] : Rules.Around ? Posts[s.post].outward * (Rules.wallOut + 0.1f) + Vector3.up * (Rules.High * 0.6f) : Posts[s.post].pad - Posts[s.post].outward * 0.6f + Vector3.up * 0.9f;
        }

        // Its tell is over: the bomb is on its way, a thing of its own that can be shot or blocked.
        private void Drop(Slime s)
        {
            for (int i = 0; i < Bombs.Length; i++)
            {
                if (Bombs[i].live) continue;
                var from = s.pos + s.facing * 0.2f + Vector3.down * 0.2f;
                Bombs[i] = new Bomb { live = true, owner = s.index, post = s.post, atKnight = s.post == Knight, from = from, to = s.to, pos = from, was = from, at = Time, seconds = Rules.flyer.leap };
                Tell(What.BombOut, i, from, Rules.flyer.leap, s.id);
                break;
            }
            Free(s);
        }

        public Vector3 BombAt(in Bomb b) => Vector3.LerpUnclamped(b.was, b.pos, Between);

        private void ThrowOn()
        {
            for (int i = 0; i < Bombs.Length; i++)
            {
                if (!Bombs[i].live) continue;
                ref var b = ref Bombs[i];
                b.was = b.pos;
                float t = Due(b.at + b.seconds) ? 1f : Mathf.Clamp01((Time - b.at) / b.seconds);
                b.pos = Vector3.Lerp(b.from, b.to, t) + Vector3.up * (4f * t * (1f - t) * 0.5f);
                if (t < 1f) continue;
                b.live = false;
                var at = b.to;
                if (b.atKnight)
                {
                    bool near = Flat(at - KnightAt).magnitude <= 0.3f + Rules.body;
                    if (near && Blocks != null && Blocks(b.from, at, false)) Tell(What.BombBlocked, i, at);
                    else
                    {
                        Tell(What.BombLanded, i, at);
                        if (near) HurtKnight(Rules.flyer.hurtsKnight, b.from, null);
                    }
                }
                else if (Rail != null && Blocks != null && Blocks(b.from, at, false)) Tell(What.BombBlocked, i, at);
                else
                {
                    Tell(What.BombLanded, i, at);
                    HurtSupport(b.post, Rules.flyer.hurts);
                }
            }
        }
    }
}
