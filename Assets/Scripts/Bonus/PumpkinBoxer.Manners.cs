using System;
using System.Linq;
using UnityEngine;

namespace Game.Bonus
{
    /// <summary>
    /// The boxing club's fighters (user's plan, docs/429-Gate2-and-Clover-Coins.md §4, 2026-12-25): the same man with the same
    /// three levels, and on top of the level one way of fighting each, that he shows before he does it. How hard it is stays
    /// the level's (how quick, how often, how much he takes); a way only changes what he likes to do.
    /// - The Clown laughs, tongue out, at every miss: hit him then. The Wall hides behind his gloves: the body first, then the
    ///   head. The Rabbit bounces, slips and pokes, and is soon out of breath. The Brawler swings wide and stumbles on. The
    ///   Trickster's first glove is a lie. The Champion fights like the Wall, then the Rabbit, then the Brawler, one for each
    ///   knockdown.
    /// - None (every other game): nothing here does anything.
    /// </summary>
    public partial class PumpkinBoxer
    {
        public enum Manner { None, Clown, Wall, Rabbit, Brawler, Trickster, Champion }

        private Manner manner;
        private bool steady, readsAreas, laughsAtMisses;
        private int phase;
        private GuardKind leanGuard;
        private float leanUntil;
        private readonly Part[] areas = new Part[3];
        private int areasSeen;

        /// <summary>His way of fighting. Set it before Begin, after Difficulty.</summary>
        public Manner Way
        {
            get => manner;
            set
            {
                manner = value;
                phase = 0;
                readsAreas = manner != Manner.None;
                laughsAtMisses = manner == Manner.Clown;
                PunchEnded -= OnOwnPunch;
                KnockedDown -= OnOwnDown;
                if (manner != Manner.None)
                {
                    PunchEnded += OnOwnPunch;
                    KnockedDown += OnOwnDown;
                }
                UseStyle();
            }
        }

        /// <summary>The Champion's part now: 0 guard and jabs, 1 slips and counters, 2 heavy ones.</summary>
        public int Phase => phase;

        /// <summary>He takes as much in the third minute as in the first (Fight Club): only his tricks grow with the round.</summary>
        public bool Steady
        {
            get => steady;
            set
            {
                steady = value;
                UseStyle();
            }
        }

        /// <summary>How tricky and quick he is now (1 to 3, as Round), without a new start for his daze, breath and guard.</summary>
        public int Pace
        {
            get => round;
            set => round = Mathf.Clamp(value, 1, 3);
        }

        /// <summary>Seconds from a knockdown till he's whole again (0 = his own, about 3).</summary>
        public float RebuildSeconds { get; set; }
        /// <summary>He builds himself up this many times as fast when he comes.</summary>
        public float BuildSpeed { get; set; } = 1f;

        /// <summary>His gloves' own colour (white = as they are).</summary>
        public Color GloveColour
        {
            set
            {
                foreach (var g in gloves)
                {
                    if (g?.mat == null) continue;
                    g.skin = value;
                    Tint(g);
                }
            }
        }

        /// <summary>How often he has covered a spot he kept being hit on (for tests).</summary>
        public int AreaReads { get; private set; }

        // 0.7 of it is the hop back up (Down).
        private float DownFor => RebuildSeconds > 0f ? Mathf.Max(0.3f, RebuildSeconds - 0.7f) : downSeconds;
        private bool IsWall => manner == Manner.Wall || (manner == Manner.Champion && phase == 0);
        private int BodyToDrop => IsWall ? 2 : bodyShotsToDrop;
        private float LowFor => IsWall ? lowGuardSeconds * 1.3f : lowGuardSeconds;
        private GuardKind GuardNow => Time.time < leanUntil && mode != Mode.LowGuard ? leanGuard : style.guard;

        private Face RestFace => manner switch
        {
            Manner.Clown => Face.Taunt,
            Manner.Brawler => Face.Crazy,
            _ => Face.Fight,
        };

        // One taunt that's his; null: any.
        private TauntKind? OwnTaunt => manner switch
        {
            Manner.Clown => TauntKind.Wiggle,
            Manner.Wall => TauntKind.Chin,
            Manner.Rabbit => TauntKind.Shimmy,
            Manner.Brawler => TauntKind.Flex,
            Manner.Champion => TauntKind.Flex,
            _ => null,
        };

        /// <summary>He shows who he is before the bell (his own taunt), for this long.</summary>
        public void Greet(float seconds)
        {
            if (!Ready || fighting || mode != Mode.Waiting) return;
            StartTaunt(seconds, false);
            nextActionAt = 0f;
        }

        // His own punch is over: the Clown thinks a miss is the funniest thing, and drops his gloves to laugh.
        private void OnOwnPunch(Move move, Outcome outcome)
        {
            if (laughsAtMisses && fighting && outcome != Outcome.Hit) missedMeNext = true;
        }

        private void OnOwnDown(int knockdowns)
        {
            areasSeen = 0;
            leanUntil = 0f;
            if (manner != Manner.Champion) return;
            phase = Mathf.Min(2, knockdowns);
            UseStyle();
        }

        // One knockdown in three, his gloves catch his own head and put it back on (a look: it takes no longer).
        private bool CatchesHead() => RebuildSeconds > 0f && head != null && gloves[0]?.t != null && gloves[1]?.t != null && UnityEngine.Random.value < 0.34f;

        // They fly to its cheeks, then go up with it; from there they spring back to his guard by themselves.
        private void CarryHead(float share, Vector3 leftFrom, Vector3 rightFrom)
        {
            float k = Smooth(Mathf.Clamp01(share / 0.4f));
            for (int i = 0; i < 2; i++)
            {
                var g = gloves[i];
                var cheek = Middle(head) + transform.right * (g.side * 0.19f * scale) + Vector3.down * (0.04f * scale);
                g.t.position = Vector3.Lerp(i == 0 ? leftFrom : rightFrom, cheek, k);
            }
        }

        // Three punches running on the same place: the next exchange he covers that one, and the other is open. A guess from
        // what has landed, never from where a hand is now.
        private void ReadArea(Part part)
        {
            if (!readsAreas || !fighting || part == Part.Glove || mode == Mode.Down) return;
            // (The club's Expert trial: he learns it from the second minute on.)
            if (pressure != null && pressure.minutes && round < 2) return;
            areas[areasSeen++ % 3] = part;
            if (areasSeen < 3 || areas[0] != areas[1] || areas[1] != areas[2]) return;
            areasSeen = 0;
            leanGuard = part == Part.Body ? GuardKind.Low : GuardKind.Closed;
            leanUntil = Time.time + 2.2f;
            AreaReads++;
        }

        // The level's numbers with his way on top (a copy: the level's own are never changed).
        private Style Shaped(Style of)
        {
            if (manner == Manner.None && !steady) return of;
            var s = JsonUtility.FromJson<Style>(JsonUtility.ToJson(of));
            var way = manner == Manner.Champion ? phase switch { 0 => Manner.Wall, 1 => Manner.Rabbit, _ => Manner.Brawler } : manner;
            // 0 Easy, 1 Hard, 2 Expert.
            int l = (int)level;
            switch (way)
            {
                case Manner.Clown:
                    s.combos = l == 0 ? new[] { "J", "J", "LJ RJ", "LH" } : new[] { "LJ", "LJ RJ", "LJ LJ", "LJ RJ LH", "LH RJ" };
                    s.guard = GuardKind.High;
                    s.blockChance = Times(s.blockChance, 0.6f);
                    s.tauntEvery = new Vector2(5f, 8f);
                    s.tauntOutside = s.shuffle = false;
                    s.tauntOnHit = 0.4f;
                    s.missedMe = new[] { 0.8f };
                    s.tauntTrap = Times(s.tauntTrap, 0.5f);
                    s.haymakerFrom = 9;
                    break;
                case Manner.Wall:
                    s.combos = l == 0 ? new[] { "LJ", "RJ", "LJ RJ" } : new[] { "LJ RJ", "LJ RJ LH", "RJ LH", "LJ LJ RS" };
                    s.guard = GuardKind.Closed;
                    s.blockChance = l == 0 ? new[] { 0.4f, 0.45f, 0.5f } : Most(Plus(s.blockChance, 0.25f), 0.72f);
                    s.slipChance = s.pullChance = new[] { 0f };
                    s.guardHp = l == 0 ? new[] { 60f } : Times(Least(s.guardHp, 80f), 1.25f);
                    s.guardBrokenSeconds = l == 0 ? new[] { 3.4f } : s.guardBrokenSeconds;
                    s.bodyGuardDrain = 16f;
                    s.weave = s.duck = 0f;
                    s.circle = 0f;
                    s.sideEvery = Vector2.zero;
                    s.pivot = false;
                    s.stepIn += 0.1f;
                    s.stayOut = 0f;
                    s.moveSpeed *= 0.7f;
                    s.bounce *= 0.4f;
                    s.gap = Slow(s.gap, 1.2f);
                    s.haymakerFrom = 9;
                    break;
                case Manner.Rabbit:
                    s.combos = l == 0 ? new[] { "LJ", "LJ RJ" } : new[] { "LJ RJ", "LJ RJ", "LJ LJ", "LJ RJ LJ" };
                    s.guard = l == 0 ? GuardKind.High : GuardKind.Low;
                    s.blockChance = Times(s.blockChance, 0.25f);
                    s.slipChance = l == 0 ? new[] { 0.22f, 0.26f, 0.3f } : Most(Plus(s.slipChance, 0.22f), 0.55f);
                    s.weave = Mathf.Max(s.weave, 8f) * 1.15f;
                    s.weaveSpeed = Vector2.Max(s.weaveSpeed, new Vector2(0.8f, 1.3f));
                    s.duck = Mathf.Max(s.duck, 0.05f);
                    s.circle = Mathf.Max(s.circle, 28f);
                    s.circleSpeed = Mathf.Max(s.circleSpeed, 60f) * 1.15f;
                    s.circleEvery = new Vector2(1f, 2f);
                    s.moveSpeed = Mathf.Max(s.moveSpeed, 2.2f);
                    s.stayOut = Mathf.Max(s.stayOut, 0.2f);
                    s.stepIn = Mathf.Max(s.stepIn, 0.15f);
                    s.bounce = 0.05f;
                    s.bouncesPerSecond = 2.8f;
                    // (Soon out of breath: that's when he's yours.)
                    s.stamina = 4 + l * 2;
                    s.staminaRegen = 0.15f;
                    s.breathSeconds = 3.4f - l * 0.5f;
                    s.haymakerFrom = 9;
                    break;
                case Manner.Brawler:
                    s.combos = l == 0 ? new[] { "RS", "LH", "RS LH", "LS", "RY" } : new[] { "RS LH", "LH RS", "LS RS", "LH RS LH", "LJ RS", "RY" };
                    s.guard = GuardKind.High;
                    s.blockChance = Times(s.blockChance, 0.5f);
                    s.slipChance = s.pullChance = new[] { 0f };
                    s.windUp = Times(s.windUp, 1.15f);
                    s.powerChance = new[] { 0.8f };
                    s.snapChance = new[] { 0f };
                    s.overCommit = new[] { l == 0 ? 0.7f : 0.5f };
                    s.overWindUp = Mathf.Max(s.overWindUp, 0.25f);
                    s.stumbleSeconds = 1.7f - l * 0.2f;
                    s.missOpenTimes = Mathf.Max(s.missOpenTimes, 1.3f);
                    s.missSpin = true;
                    s.spinDegrees = 90f - l * 15f;
                    s.blockedOpen = 0.6f;
                    s.circle *= 0.3f;
                    s.weave *= 0.4f;
                    s.stayOut = 0f;
                    s.haymakerFrom = l == 0 ? 2 : 1;
                    s.gap = Slow(s.gap, manner == Manner.Champion ? 1.35f : 1.1f);
                    break;
                case Manner.Trickster:
                    s.combos = l == 0 ? new[] { "LJ", "RJ", "LH", "LJ RJ" } : new[] { "LJ RJ", "LJ RH", "RJ LH", "LH RJ", "LJ RU" };
                    s.guard = GuardKind.High;
                    s.feintEvery = l == 0 ? new Vector2(1.6f, 2.8f) : new Vector2(0.8f, 1.7f);
                    s.fakeFeints = 0.8f;
                    s.fakeChance = new[] { 0.35f + l * 0.12f };
                    s.fakeSeconds = 0.32f - l * 0.05f;
                    s.feintAndGo = new[] { 0.35f + l * 0.12f };
                    s.baitSeconds = l == 0 ? 0f : s.baitSeconds;
                    s.rhythmJitter = 0.25f + l * 0.08f;
                    s.blockChance = Times(s.blockChance, 0.8f);
                    s.haymakerFrom = 9;
                    break;
            }
            // The Champion's second part: he comes back at a miss.
            if (manner == Manner.Champion && phase == 1)
            {
                s.counterChance = Most(Plus(s.counterChance, 0.2f), 0.85f);
                s.stamina += 3;
            }
            if (steady)
            {
                s.knockdownAt = new[] { Pick(s.knockdownAt, 0, 6f) };
                s.guardHp = new[] { Pick(s.guardHp, 0, 0f) };
            }
            return s;
        }

        private static float[] Times(float[] of, float by) => of.Select(x => x * by).ToArray();
        private static float[] Plus(float[] of, float by) => of.Select(x => x + by).ToArray();
        private static float[] Most(float[] of, float most) => of.Select(x => Mathf.Min(x, most)).ToArray();
        private static float[] Least(float[] of, float least) => of.Select(x => Mathf.Max(x, least)).ToArray();
        private static Vector2[] Slow(Vector2[] of, float by) => of.Select(x => x * by).ToArray();
    }
}
