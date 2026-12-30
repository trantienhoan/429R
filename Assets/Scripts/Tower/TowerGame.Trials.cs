using UnityEngine;
using Phase = Game.Tower.TowerSim.Phase;

namespace Game.Tower
{
    // The test commands (Tools > 429 Game > Last Tower, in Play mode). Every one of them makes the try one that isn't scored and
    // pays nothing.
    public partial class TowerGame
    {
        private void Test()
        {
            Tainted = true;
            if (Begun) return;
            Begin();
        }

        /// <summary>This wave, now.</summary>
        public void TryWave(int wave)
        {
            if (Closed || Place.Falling) return;
            Test();
            Sim.Clean();
            Sim.StartWave(wave);
        }

        /// <summary>Support 0, 1, 2 (left, middle, right; all around: ahead, right, left) breaks.</summary>
        public void TryBreak(int post)
        {
            if (Closed || Sim.OnFoot) return;
            Test();
            Sim.Break(post);
        }

        /// <summary>All of them: the fall.</summary>
        public void TryFall()
        {
            for (int i = 0; i < TowerSim.Supports; i++) TryBreak(i);
        }

        /// <summary>A hundred of one kind wait: as many as may be out are out, and they merge.</summary>
        public void TryCrowd(int count = 100, int lane = -1)
        {
            if (Closed || Place.Falling) return;
            Test();
            Sim.Clean();
            Sim.StartTest(TowerKind.Hopper, count, Around ? 50 : 6, lane);
        }

        /// <summary>Five side by side with 20, 14, 9, 6 and 1 health: one with 50 comes of them.</summary>
        public void TryMerge()
        {
            if (Closed || Place.Falling) return;
            Test();
            Sim.Clean();
            float z = Sim.OnFoot ? 7f : 8f;
            float[] hp = { 20f, 14f, 9f, 6f, 1f };
            var five = new TowerSim.Slime[hp.Length];
            for (int i = 0; i < hp.Length; i++)
                five[i] = Sim.Put(TowerKind.Hopper, 1, new Vector3(Mathf.Sin(i * 1.2566f) * 0.8f, 0f, z + Mathf.Cos(i * 1.2566f) * 0.8f), hp[i]);
            Debug.Log($"[Last Tower] Five with 20, 14, 9, 6 and 1 health gather: {(Sim.Gather(five) ? "yes" : "no")}. Beat one in time and it's fewer, or none.");
        }

        /// <summary>Ranks of Fire and Blast (0 to 5).</summary>
        public void TryRanks(int fire, int blast)
        {
            if (Closed || Skills == null)
            {
                Debug.Log("[Last Tower] No skills now: they are off, or the round is over.");
                return;
            }
            Tainted = true;
            Skills.SetRanks(fire, blast);
            Leaves();
            Debug.Log($"[Last Tower] Fire {fire}, Blast {blast}: {(Skills.MayEvolve ? "the Dragon's Breath can be had" : Skills.Blooms > 0 ? "no Ultimate from these" : "no Bloom yet")}.");
        }

        public void TryBloom()
        {
            if (Closed || Skills == null) return;
            Tainted = true;
            Skills.GiveBloom();
            Bloomed();
            if (Sim.Now == Phase.Break) Sim.Hold = true;
        }

        /// <summary>The Dragon's Breath at once, whatever wave it is.</summary>
        public void TryBreath()
        {
            if (Closed || Skills == null) return;
            Tainted = true;
            Skills.SetRanks(5, 3);
            Skills.GiveBloom();
            Skills.Evolve();
            Leaves();
        }

        /// <summary>What's going on, in a few lines.</summary>
        public string Tells()
        {
            if (Sim == null) return "no tower";
            string posts = string.Join(", ", System.Array.ConvertAll(Sim.Posts, p => p.hp.ToString("0")));
            string s = $"{Loadout}, wave {Sim.Wave} ({Sim.Now}), out {Sim.Out} of {Sim.Most}, waiting {Sim.Waiting}, side {Sim.Side}, supports {posts}, points {Sim.Points}, merges {Sim.Merges}, rescues {Sim.Rescues}, wrong: {Sim.Wrong() ?? "nothing"}";
            foreach (var x in Sim.Slimes)
            {
                if (!x.live || x.count < 2) continue;
                s += $"\n  a stack in lane {x.lane}: {x.hp:0.#} of {x.full:0.#} health, {x.count} slimes in it ({string.Join(", ", System.Array.ConvertAll(x.ids, i => i.ToString()), 0, x.count)})";
            }
            if (Skills != null) s += $"\n  level {Skills.Level}, {Skills.Xp} XP, Fire {Skills.FireNow}, Blast {Skills.BlastNow}, Blooms {Skills.Blooms}, breath {Skills.HasBreath}, set off {Sparks}";
            if (Weapon is TowerArsenal a) s += $"\n  the shield stopped {a.Stopped}, bashes {a.Bashes}, {a.Released} of them into a lane";
            return s;
        }
    }
}
