using System;
using Game.Bonus;
using UnityEngine;

namespace Game.Adventure
{
    /// <summary>
    /// The redesigned games of gates 2 and 3 and the Back Road's own rules (docs/429-All-Gates-and-Runner.md, 2026-12-25), all in
    /// one Inspector: Assets/Resources/Gate Games.asset (Tools > 429 Game > Gate Games). Gate 1's are in Winter Range Settings,
    /// what they pay is in Clover Coins.
    /// A switch turned off closes that gate's games: their cards say so. It never brings an old challenge back, and coins,
    /// records and unlocks stay as they are. The numbers are first guesses: nobody has played them in a headset yet.
    /// </summary>
    [CreateAssetMenu(menuName = "429 Game/Gate Games", fileName = "Gate Games")]
    public class GateGameSettings : ScriptableObject
    {
        public const string ResourceName = "Gate Games";

        [Header("Switches")]
        [Tooltip("Gate 2: Boxing Arena and Fight Club.")]
        public bool gate2 = true;
        [Tooltip("Gate 3: Ball Valley and Snow Bowling.")]
        public bool gate3 = true;
        [Tooltip("The Back Road from the south arm ends with a playful catch, distance, coins, RETRY and HOME. Off: the catch kills, as before 2026-12-25.")]
        public bool road = true;

        [Header("Gate 2: the fighters")]
        [Tooltip("Boxing Arena, in this order. Fight Club has them all to pick from, one knockdown after another.")]
        public SparringRound.Rival[] rivals =
        {
            new() { name = "THE CLOWN", hint = "He laughs when he misses. Hit him then.", way = PumpkinBoxer.Manner.Clown, gloves = new Color(1f, 0.55f, 0.8f) },
            new() { name = "THE WALL", hint = "Hit his body. Then his head.", way = PumpkinBoxer.Manner.Wall, size = 1.1f, gloves = new Color(0.45f, 0.6f, 0.85f) },
            new() { name = "THE RABBIT", hint = "Let him tire. Then hit.", way = PumpkinBoxer.Manner.Rabbit, size = 0.92f, gloves = new Color(0.95f, 0.95f, 1f) },
            new() { name = "THE BRAWLER", hint = "Lean away. Then he stumbles.", way = PumpkinBoxer.Manner.Brawler, size = 1.06f, gloves = new Color(0.85f, 0.2f, 0.15f) },
            new() { name = "THE TRICKSTER", hint = "The first glove lies. Wait.", way = PumpkinBoxer.Manner.Trickster, gloves = new Color(0.65f, 0.4f, 0.95f) },
            new() { name = "THE CHAMPION", hint = "Three knockdowns. Use it all.", way = PumpkinBoxer.Manner.Champion, knockdowns = 3, size = 1.12f, gloves = new Color(1f, 0.8f, 0.25f) },
        };
        [Tooltip("He builds himself this many times as fast as he comes in, and shows off this long before the bell (seconds).")]
        [Range(1f, 4f)] public float comes = 1.9f;
        [Range(0f, 2f)] public float greets = 0.9f;

        [Header("Boxing Arena")]
        [Tooltip("The Knight's health for one match (never his real health), and what he gets back between two fighters.")]
        [Min(1f)] public float knightHealth = 120f;
        [Min(0f)] public float healthBack = 30f;
        [Tooltip("What a jab, another punch and a haymaker take of it, times the level's (Easy, Hard, Expert) and a power punch's.")]
        public Vector3 hurts = new(8f, 12f, 22f);
        public Vector3 levelHurts = new(1f, 1.25f, 1.5f);
        [Min(1f)] public float powerHurts = 1.5f;
        [Tooltip("The fighters before the Champion take this many times the hits to go down (user 2026-12-27: they fell too fast; " +
                 "1 = as in the Fight Club).")]
        [Range(1f, 3f)] public float arenaTougher = 1.5f;

        [Header("Fight Club")]
        [Min(30f)] public float clubSeconds = 180f;
        [Tooltip("Seconds from a knockdown till he's up again (they count on the clock).")]
        [Range(1f, 4f)] public float rebuild = 2f;
        [Tooltip("So many hits, blocks, parries and dodges make a minute one of real boxing (Clover Coins ask for two).")]
        [Range(1, 20)] public int engaged = 4;

        [Header("Boxing on Expert: a trial")]
        [Tooltip("plan/game/429-Gate2-Pressure-and-Gate3-Smash.md, 2026-12-28. The other levels and every other boxing game stay as they are.")]
        public SparringRound.ExpertTrial expertTrial = new();

        [Header("Gate 3: Ball Valley")]
        public Balls.BallValleyGate.ClubRules valley = new();
        [Tooltip("Peaceful as a crash lane: a trial (plan/game/429-Gate2-Pressure-and-Gate3-Smash.md, 2026-12-28). Its bests are its own.")]
        public Balls.SmashLane.Rules smash = new();
        [Header("Gate 3: Snow Bowling")]
        public Game.Bowling.SnowBowling.Rules bowling = new();
        [Header("The Back Road")]
        public Game.Runner.BackRoadRunner.SoloRules backRoad = new();

        // ------------------------------------------------------------------------------------------------ reading it

        private static GateGameSettings instance;
        private static bool looked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            looked = false;
        }

        /// <summary>The asset, or null: there is none (the new games are closed then).</summary>
        public static GateGameSettings I
        {
            get
            {
                if (instance == null && !looked)
                {
                    looked = true;
                    instance = Resources.Load<GateGameSettings>(ResourceName);
                }
                return instance;
            }
        }

        public static bool Gate2 => I != null && I.gate2;
        public static bool Gate3 => I != null && I.gate3;
        public static bool Road => I != null && I.road;
    }
}
