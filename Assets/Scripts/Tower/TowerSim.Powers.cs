using UnityEngine;

namespace Game.Tower
{
    // Burns, burning ground, and the Dragon's Breath: what goes on after a hit. Nothing here sets off anything of its own but the
    // Breath's one second blast.
    public partial class TowerSim
    {
        /// <summary>A burning patch on the ground.</summary>
        public struct Ground
        {
            public bool live;
            public Vector3 at;
            public float reach, until, owed, seconds;
            public int id;
        }

        /// <summary>A burning wave back down the lane.</summary>
        public struct Breath
        {
            public bool live;
            public Vector3 from, way;
            public float at, length, wide, seconds, damage, owed, burnSeconds;
            public int opening, id;
            public bool second;
            public float secondAt, secondReach, secondDamage;
            public Vector3 secondPlace;
            public float Along(float time) => Mathf.Clamp01((time - at) / Mathf.Max(0.01f, seconds)) * length;
        }

        public readonly Ground[] Grounds = new Ground[6];
        public readonly Breath[] Breaths = new Breath[3];

        /// <summary>It owes the fire this much over these seconds. More fire doesn't add up: the longer time, the bigger rest.</summary>
        private void Ignite(Slime s, float owed, float seconds)
        {
            float rest = 0f;
            for (int i = 0; i < IdsMost; i++)
            {
                rest += s.burn[i];
                s.burn[i] = 0f;
            }
            s.burn[0] = Mathf.Max(rest, owed);
            s.burnEnd[0] = Time + seconds;
        }

        private void Burns()
        {
            foreach (var s in Slimes)
            {
                if (!s.live) continue;
                float now = 0f;
                for (int i = 0; i < IdsMost; i++)
                {
                    if (s.burn[i] <= 0f) continue;
                    float rest = s.burnEnd[i] - (Time - Step);
                    float take = rest <= Step * 1.01f ? s.burn[i] : s.burn[i] * Step / rest;
                    s.burn[i] -= take;
                    now += take;
                }
                if (now > 0f) Hurt(s, now, 0, true);
            }
        }

        /// <summary>What this one still owes the fire.</summary>
        public static float Owes(Slime s)
        {
            float rest = 0f;
            foreach (float b in s.burn) rest += b;
            return rest;
        }

        /// <summary>The ground burns here: everyone on it, and who comes onto it, burns.</summary>
        public void Burn(Vector3 at, float reach, float owed, float seconds)
        {
            at.y = 0f;
            int best = 0;
            for (int i = 0; i < Grounds.Length; i++)
            {
                // (Fire on fire: that one again, not one more.)
                if (Grounds[i].live && (Grounds[i].at - at).magnitude < reach * 0.6f)
                {
                    best = i;
                    break;
                }
                if (!Grounds[i].live && Grounds[best].live || Grounds[i].live && Grounds[best].live && Grounds[i].until < Grounds[best].until) best = i;
            }
            Grounds[best] = new Ground { live = true, at = at, reach = reach, until = Time + seconds, owed = owed, seconds = seconds, id = NewAttack() };
            Light(Grounds[best]);
            Tell(What.Patch, best, at, reach);
        }

        private void Light(in Ground g)
        {
            foreach (var s in Slimes)
                if (s.live && s.pos.y < 0.8f && Flat(s.pos - g.at).magnitude <= g.reach + Radius(s.kind) * 0.5f && Learn(s, g.id)) Ignite(s, g.owed, g.seconds);
        }

        /// <summary>A blast's looks and its hits.</summary>
        public int Blast(Vector3 at, float reach, float damage, float edge, int attack, float push)
        {
            int n = Area(at, reach, damage, edge, attack, push);
            Tell(What.Blast, attack, at, reach);
            return n;
        }

        /// <summary>Back along the lane this one came by (on foot: on from the Knight).</summary>
        public Vector3 LaneBack(Vector3 at, int lane)
        {
            var way = OnFoot ? Flat(at - KnightAt) : MouthAt(lane) - Flat(at);
            return way.sqrMagnitude > 0.04f ? Flat(way).normalized : OnFoot ? ringWay : Vector3.forward;
        }

        /// <summary>The Dragon's Breath: a big blast, a burning wave from it down the lane, and one more blast where the first of them falls.</summary>
        public void Breathe(Vector3 at, Vector3 way, float reach, float damage, float edge, float push, float length, float wide, float seconds,
            float waveDamage, float owed, float burnSeconds, float secondReach, float secondDamage)
        {
            int k = 0;
            for (int i = 0; i < Breaths.Length; i++) if (!Breaths[i].live) k = i;
            int opening = NewAttack(), wave = NewAttack();
            Breaths[k] = new Breath
            {
                live = true, from = Flat(at), way = Flat(way).normalized, at = Time, length = length, wide = wide, seconds = seconds, damage = waveDamage, owed = owed,
                burnSeconds = burnSeconds, opening = opening, id = wave, second = true, secondAt = -1f, secondReach = secondReach, secondDamage = secondDamage,
            };
            Tell(What.Breath, k, at, reach);
            Area(at, reach, damage, edge, opening, push);
        }

        private void KillBy(int attack, Vector3 at)
        {
            if (attack == 0) return;
            for (int i = 0; i < Breaths.Length; i++)
            {
                ref var b = ref Breaths[i];
                if (!b.live || !b.second || attack != b.opening && attack != b.id) continue;
                b.second = false;
                b.secondAt = Time + 0.2f;
                b.secondPlace = at;
            }
        }

        private void Powers()
        {
            for (int i = 0; i < Grounds.Length; i++)
            {
                if (!Grounds[i].live) continue;
                if (Due(Grounds[i].until)) Grounds[i].live = false;
                else Light(Grounds[i]);
            }
            for (int i = 0; i < Breaths.Length; i++)
            {
                ref var b = ref Breaths[i];
                if (!b.live) continue;
                float front = b.Along(Time);
                foreach (var s in Slimes)
                {
                    if (!s.live || s.pos.y > 1.6f) continue;
                    var to = Flat(s.pos) - b.from;
                    float along = Vector3.Dot(to, b.way), r = Radius(s.kind);
                    if (along < -r || along > front + r || (to - b.way * along).magnitude > b.wide * 0.5f + r * 0.5f || !Learn(s, b.id)) continue;
                    Ignite(s, b.owed, b.burnSeconds);
                    Hurt(s, b.damage, b.id);
                }
                if (b.secondAt > 0f && Due(b.secondAt))
                {
                    b.secondAt = -1f;
                    Blast(b.secondPlace, b.secondReach, b.secondDamage, 0.6f, NewAttack(), 0.6f);
                }
                if (front >= b.length && b.secondAt < 0f) b.live = false;
            }
        }
    }
}
