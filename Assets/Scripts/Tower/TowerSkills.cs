using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Tower
{
    /// <summary>What a weapon can carry. Lightning and Frost wait until the first evolution has been felt in a headset.</summary>
    public enum TowerElement { None, Fire, Lightning, Frost, Blast }

    public enum TowerUltimate { None, DragonsBreath }

    /// <summary>The skills' numbers (plan/game/429-Tower-Skills-and-Hordes.md; prototype values). D is one full shot's damage.</summary>
    [Serializable]
    public class TowerSkillRules
    {
        [Tooltip("One regular full shot: the skills' shares are of this.")]
        [Min(1f)] public float full = 20f;
        [Tooltip("Metres a burning patch reaches, at ranks 1-5, and all it burns (x a full shot).")]
        public float[] fireReach = { 0.6f, 0.85f, 1.1f, 1.4f, 1.8f }, fireBurn = { 0.4f, 0.6f, 0.9f, 1.2f, 1.6f };
        [Min(0.1f)] public float fireSeconds = 2f;
        [Tooltip("Metres a blast reaches, at ranks 1-5, and its splash (x a full shot).")]
        public float[] blastReach = { 0.7f, 1f, 1.3f, 1.65f, 2f }, blastHurts = { 0.35f, 0.5f, 0.7f, 0.95f, 1.25f };
        [Range(0f, 1f)] public float blastEdge = 0.6f;
        [Min(0f)] public float blastPush = 0.9f;

        [Header("Dragon's Breath (Fire + Blast)")]
        [Min(0.1f)] public float breathReach = 3.2f, breathHurts = 3f, breathLength = 6f, breathWide = 2.6f, breathSeconds = 0.6f, breathWave = 1.9f, breathBurn = 1.6f;
        [Range(0f, 1f)] public float breathEdge = 0.7f;
        [Min(0f)] public float breathPush = 1.2f, secondReach = 1.65f, secondHurts = 1.25f;
        [Tooltip("Every which hit is the big one (the first after the evolution is one), and never sooner than this after the last.")]
        [Min(1)] public int breathEvery = 3;
        [Min(0f)] public float breathRest = 0.8f;

        [Header("Levels")]
        [Tooltip("XP to levels 2-8, and what each one after costs more.")]
        public int[] levels = { 6, 8, 10, 12, 14, 16, 18 };
        [Min(0)] public int levelMore = 2;
        [Range(1, 4)] public int picksPerBreak = 2;
        [Min(1)] public int bloomEvery = 5;
        [Tooltip("Sharp arrows: x the direct damage, each a little less than the one before. Wide arrows: metres more to hit with. The hammer's splash and the sword's air blades: x wider.")]
        [Min(0f)] public float sharp = 0.15f, sharpLess = 0.8f, wide = 0.05f, wideTimes = 0.05f;
        [Min(0)] public int perksMost = 5;
    }

    /// <summary>
    /// What the Knight learnt in this try: XP, levels, up to two elements of five ranks, the blooms, and the evolution. No scene in
    /// it, nothing saved: a new try starts with a new one.
    /// </summary>
    public class TowerSkills
    {
        public const int Ranks = 5, Slots = 2;

        public enum CardKind { Rank, Sharp, Wide }

        public struct Card
        {
            public CardKind kind;
            public TowerElement element;
            /// <summary>The rank it leads to.</summary>
            public int rank;
        }

        /// <summary>The elements that can be had now.</summary>
        public static readonly TowerElement[] Real = { TowerElement.Fire, TowerElement.Blast };

        public readonly TowerSkillRules Rules;
        public readonly TowerElement[] Slot = new TowerElement[Slots];
        public readonly int[] Rank = new int[Slots];
        public readonly List<TowerUltimate> Ultimates = new(2);
        private readonly HashSet<TowerElement> spent = new();

        public int Level { get; private set; } = 1;
        /// <summary>XP towards the next level.</summary>
        public int Xp { get; private set; }
        public int XpInAll { get; private set; }
        /// <summary>Levels not spent yet.</summary>
        public int Picks { get; private set; }
        public int Blooms { get; private set; }
        public int Sharp { get; private set; }
        public int Wide { get; private set; }
        public int PicksMade { get; private set; }
        /// <summary>The three on the board now (empty: no pick is open).</summary>
        public readonly List<Card> Cards = new(3);
        public bool CanReroll { get; private set; } = true;

        private TowerDice dice;
        private int picksThisBreak, bloomedAt;
        private bool later;
        // The big hit: how many hits since the last, and when that was.
        private int hits;
        private float breathAt = -99f;

        public TowerSkills(TowerSkillRules rules, int seed)
        {
            Rules = rules;
            dice = new TowerDice(seed ^ 0x2545f491);
        }

        public int Of(TowerElement e)
        {
            for (int i = 0; i < Slots; i++) if (Slot[i] == e && e != TowerElement.None) return Rank[i];
            return 0;
        }

        // ------------------------------------------------------------------------------------------------ levels

        /// <summary>What the level after this one costs.</summary>
        public int Cost(int level) => level - 1 < Rules.levels.Length ? Rules.levels[level - 1] : Rules.levels[^1] + (level - Rules.levels.Length) * Rules.levelMore;

        public void Earn(int xp)
        {
            if (xp <= 0) return;
            Xp += xp;
            XpInAll += xp;
            while (Xp >= Cost(Level))
            {
                Xp -= Cost(Level);
                Level++;
                Picks++;
            }
        }

        /// <summary>A wave is cleared: a new break, and each fifth one a bloom (once for each wave).</summary>
        public bool WaveCleared(int wave)
        {
            picksThisBreak = 0;
            later = false;
            Cards.Clear();
            if (wave % Rules.bloomEvery != 0 || wave <= bloomedAt) return false;
            bloomedAt = wave;
            Blooms++;
            CanReroll = true;
            return true;
        }

        /// <summary>Something to choose in this break still.</summary>
        public bool Waiting => MayEvolve && !later || PickOpen;
        public bool PickOpen => Picks > 0 && picksThisBreak < Rules.picksPerBreak;

        // ------------------------------------------------------------------------------------------------ cards

        /// <summary>The first element, before the first wave (and after an evolution, when there's one left).</summary>
        public bool Start(TowerElement e)
        {
            if (Array.IndexOf(Real, e) < 0 || Slot[0] != TowerElement.None || spent.Contains(e)) return false;
            Slot[0] = e;
            Rank[0] = 1;
            return true;
        }

        /// <summary>Lays out the cards for one pick. Always the way to an evolution: each element's next rank, or a partner.</summary>
        public void Deal()
        {
            Cards.Clear();
            if (!PickOpen) return;
            int free = -1;
            for (int i = 0; i < Slots; i++)
            {
                if (Slot[i] == TowerElement.None)
                {
                    if (free < 0) free = i;
                }
                else if (Rank[i] < Ranks) Cards.Add(new Card { kind = CardKind.Rank, element = Slot[i], rank = Rank[i] + 1 });
            }
            if (free >= 0)
                foreach (var e in Real)
                    if (Of(e) == 0 && !spent.Contains(e) && Cards.Count < 3) Cards.Add(new Card { kind = CardKind.Rank, element = e, rank = 1 });
            // The rest: the weapon's own, in the order the dice say.
            bool first = dice.Roll() < 0.5f;
            for (int k = 0; k < 2 && Cards.Count < 3; k++)
            {
                var kind = first == (k == 0) ? CardKind.Sharp : CardKind.Wide;
                int have = kind == CardKind.Sharp ? Sharp : Wide;
                if (have < Rules.perksMost) Cards.Add(new Card { kind = kind, rank = have + 1 });
            }
            if (Cards.Count == 0) Picks = 0;
        }

        /// <summary>One card taken: once, however often it's pressed.</summary>
        public bool Take(int index)
        {
            if (index < 0 || index >= Cards.Count || !PickOpen) return false;
            var c = Cards[index];
            Cards.Clear();
            Picks--;
            picksThisBreak++;
            PicksMade++;
            if (c.kind == CardKind.Sharp) Sharp++;
            else if (c.kind == CardKind.Wide) Wide++;
            else RankUp(c.element);
            return true;
        }

        private void RankUp(TowerElement e)
        {
            for (int i = 0; i < Slots; i++)
                if (Slot[i] == e)
                {
                    Rank[i] = Mathf.Min(Ranks, Rank[i] + 1);
                    return;
                }
            for (int i = 0; i < Slots; i++)
                if (Slot[i] == TowerElement.None)
                {
                    Slot[i] = e;
                    Rank[i] = 1;
                    return;
                }
        }

        /// <summary>Other cards, once in five waves.</summary>
        public bool Reroll()
        {
            if (!CanReroll || Cards.Count == 0) return false;
            CanReroll = false;
            Deal();
            return true;
        }

        // ------------------------------------------------------------------------------------------------ the evolution

        /// <summary>What these two can become: one at rank 5, the other at 3 or more, whichever.</summary>
        public TowerUltimate Recipe
        {
            get
            {
                if (Mathf.Max(Rank[0], Rank[1]) < Ranks || Mathf.Min(Rank[0], Rank[1]) < 3) return TowerUltimate.None;
                bool fire = Of(TowerElement.Fire) > 0, blast = Of(TowerElement.Blast) > 0;
                return fire && blast ? TowerUltimate.DragonsBreath : TowerUltimate.None;
            }
        }

        public bool MayEvolve => Blooms > 0 && Ultimates.Count < 2 && Recipe != TowerUltimate.None;
        /// <summary>To be asked now (not put off in this break).</summary>
        public bool AskEvolve => MayEvolve && !later;
        public void Later() => later = true;

        /// <summary>One bloom, two elements, one new thing with both in it. Once.</summary>
        public bool Evolve()
        {
            if (!MayEvolve) return false;
            var made = Recipe;
            fireWas = Of(TowerElement.Fire);
            blastWas = Of(TowerElement.Blast);
            foreach (var e in Slot) spent.Add(e);
            Array.Clear(Slot, 0, Slots);
            Array.Clear(Rank, 0, Slots);
            Blooms--;
            Ultimates.Add(made);
            Cards.Clear();
            // The first hit after it is a big one.
            hits = Rules.breathEvery - 1;
            breathAt = -99f;
            return true;
        }

        private int fireWas, blastWas;
        public bool HasBreath => Ultimates.Contains(TowerUltimate.DragonsBreath);
        /// <summary>The ranks that count when something is hit: an evolution keeps what it's made of.</summary>
        public int FireNow => HasBreath ? fireWas : Of(TowerElement.Fire);
        public int BlastNow => HasBreath ? blastWas : Of(TowerElement.Blast);

        /// <summary>Leaves lit on the weapon (0-3): three, and the next hit is the big one.</summary>
        public int Leaves => !HasBreath ? 0 : Mathf.Clamp(hits + 1 + 3 - Rules.breathEvery, 0, 3);

        /// <summary>A direct hit's damage times, and metres more to hit with.</summary>
        public float SharpTimes
        {
            get
            {
                float times = 1f, more = Rules.sharp;
                for (int i = 0; i < Sharp; i++, more *= Rules.sharpLess) times += more;
                return times;
            }
        }

        public float WideMore => Wide * Rules.wide;
        /// <summary>The same card for a hammer's splash and an air blade: x their size.</summary>
        public float WideTimes => 1f + Wide * Rules.wideTimes;

        // ------------------------------------------------------------------------------------------------ a hit

        /// <summary>
        /// One attack (an arrow, a throw, a slash) hit its first slime: what the skills add. Attack: the number for that (Tower Sim's
        /// Following), so the one that was hit isn't hurt twice.
        /// </summary>
        public bool Hit(TowerSim sim, Vector3 at, int lane, int attack)
        {
            int fire = FireNow, blast = BlastNow;
            float d = Rules.full;
            bool big = false;
            if (HasBreath)
            {
                hits++;
                if (hits >= Rules.breathEvery && sim.Time >= breathAt + Rules.breathRest)
                {
                    hits = 0;
                    breathAt = sim.Time;
                    big = true;
                }
            }
            if (blast > 0) sim.Blast(at, Rules.blastReach[blast - 1], Rules.blastHurts[blast - 1] * d, Rules.blastEdge, attack, Rules.blastPush);
            if (fire > 0) sim.Burn(at, Rules.fireReach[fire - 1], Rules.fireBurn[fire - 1] * d, Rules.fireSeconds);
            if (big)
                sim.Breathe(at, sim.LaneBack(at, lane), Rules.breathReach, Rules.breathHurts * d, Rules.breathEdge, Rules.breathPush, Rules.breathLength, Rules.breathWide, Rules.breathSeconds,
                    Rules.breathWave * d, Rules.breathBurn * d, Rules.fireSeconds, Rules.secondReach, Rules.secondHurts * d);
            return big;
        }

        // ------------------------------------------------------------------------------------------------ the Editor's own

        /// <summary>Tests and the Editor's commands only: such a try isn't scored.</summary>
        public void SetRanks(int fire, int blast)
        {
            Array.Clear(Slot, 0, Slots);
            Array.Clear(Rank, 0, Slots);
            spent.Clear();
            Ultimates.Clear();
            Cards.Clear();
            int k = 0;
            if (fire > 0) (Slot[k], Rank[k++]) = (TowerElement.Fire, Mathf.Min(fire, Ranks));
            if (blast > 0) (Slot[k], Rank[k]) = (TowerElement.Blast, Mathf.Min(blast, Ranks));
        }

        public void GiveBloom() => Blooms++;
    }
}
