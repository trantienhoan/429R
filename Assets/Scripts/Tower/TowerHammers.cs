using Game.Adventure;
using UnityEngine;

namespace Game.Tower
{
    /// <summary>
    /// The Infinity Hammer on the tower: the gate's own endless hammers (Range Hammers), its hands and its throw. Each slime out
    /// there has a mark they can hit; one throw hits one of them, and a small splash the ones right beside it, each once.
    /// </summary>
    public class TowerHammers : TowerWeapon
    {
        private RangeHammers hammers;
        private RangeMark[] marks, bombs;
        private Transform holder;

        public override string Id => Hammer;
        public override Transform Grip => hammers != null ? hammers.HandWith(false) : null;
        public override Transform OtherGrip => hammers != null ? hammers.HandWith(true) : null;
        /// <summary>For the checks.</summary>
        public RangeHammers Hands => hammers;

        public override void Open()
        {
            var field = game.Field;
            holder = new GameObject("Tower Marks").transform;
            holder.SetParent(field.transform, false);
            marks = new RangeMark[Sim.Most];
            for (int i = 0; i < marks.Length; i++) marks[i] = Mark("Slime Mark");
            bombs = new RangeMark[Sim.Bombs.Length];
            for (int i = 0; i < bombs.Length; i++) bombs[i] = Mark("Bomb Mark");
            hammers = RangeHammers.Make(field, game.Origin);
            hammers.Struck = Struck;
            hammers.Threw = _ => game.Shots++;
            hammers.Open();
        }

        private RangeMark Mark(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(holder, false);
            var m = go.AddComponent<RangeMark>();
            m.what = RangeMark.What.Slime;
            m.open = false;
            game.Field.marks.Add(m);
            return m;
        }

        // The marks where the slimes are now, and how they go (the throw's own small help leads by it).
        public override void Tick(float dt)
        {
            if (hammers == null) return;
            for (int i = 0; i < marks.Length; i++)
            {
                var s = Sim.Slimes[i];
                var m = marks[i];
                m.open = s.live;
                if (!s.live) continue;
                var at = game.Out(Sim.Middle(s));
                // (One in the air at the wall is somewhere else before a hammer is there: no lead.)
                bool steady = s.doing is not (TowerSim.Doing.Leap or TowerSim.Doing.Back) && !s.thrown;
                m.going = steady && m.radius > 0f && dt > 0f && m.seen == s.id ? Vector3.Lerp(m.going, (at - m.transform.position) / dt, 0.25f) : Vector3.zero;
                m.seen = s.id;
                m.radius = Sim.Radius(s.kind);
                m.transform.position = at;
            }
            for (int i = 0; i < bombs.Length; i++)
            {
                bombs[i].open = Sim.Bombs[i].live;
                if (!Sim.Bombs[i].live) continue;
                bombs[i].radius = Sim.Rules.bombBall;
                bombs[i].transform.position = game.Out(Sim.BombAt(Sim.Bombs[i]));
            }
        }

        private void Struck(RangeMark m, Vector3 at, RangeHammers.Thrown f)
        {
            if (m == null || game.Closed) return;
            if (m.what == RangeMark.What.Start)
            {
                game.HitRing();
                return;
            }
            int attack = Sim.NewAttack();
            Vector3 way = f.speed.normalized, here = game.In(at);
            bool heavy = f.speed.magnitude >= Set.hammerHeavy;
            // (Just as an arrow asks: which spot of it, the crown, the ram's face.)
            var t = Sim.Line(here - way * 0.4f, here + way * 0.3f, game.Field.Set.hammerRadius, attack);
            if (!t.Any)
            {
                int i = System.Array.IndexOf(marks, m), b = System.Array.IndexOf(bombs, m);
                if (i >= 0 && Sim.Slimes[i].live) t = new TowerSim.Touch { slime = Sim.Slimes[i], bomb = -1, at = here };
                else if (b >= 0) t = new TowerSim.Touch { bomb = b, at = here };
                else return;
            }
            bool slime = t.slime != null;
            int lane = t.slime?.lane ?? 0;
            float times = game.SharpTimes;
            if (!Sim.Strike(t, attack, Set.hammer * times, heavy)) return;
            game.Hits++;
            // (Its own splash first, where they stand; then what the skills add, once a throw. Neither hurts the one it hit again.)
            int after = Sim.Following(attack);
            if (Set.hammerReach > 0f && Set.hammerSplash > 0f) Sim.Area(t.at, Set.hammerReach * game.WideTimes, Set.hammerSplash * times, Set.hammerEdge, attack);
            if (slime) game.Spark(t.at, lane, after);
        }

        /// <summary>For tests: as if one had been thrown and hit there.</summary>
        public void Land(Vector3 at, Vector3 speed)
        {
            RangeMark best = null;
            float least = float.MaxValue;
            foreach (var m in marks)
            {
                if (!m.open) continue;
                float d = (m.Middle - at).magnitude - m.radius;
                if (d >= least) continue;
                least = d;
                best = m;
            }
            if (best != null) Struck(best, at, new RangeHammers.Thrown { speed = speed, at = at });
        }

        public override void Close()
        {
            if (hammers == null) return;
            foreach (var m in marks) game.Field.marks.Remove(m);
            foreach (var m in bombs) game.Field.marks.Remove(m);
            hammers.Shut();
            Object.Destroy(hammers.gameObject);
            Object.Destroy(holder.gameObject);
            hammers = null;
        }
    }
}
