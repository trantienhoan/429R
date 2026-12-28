using System;
using UnityEngine;

namespace Game.Coins
{
    /// <summary>
    /// Clover Coins (user's plan, docs/429-All-Gates-and-Runner.md §7, 2026-12-24): what each gate game and the Back Road pay,
    /// all in one Inspector: Assets/Resources/Clover Coins.asset (Tools > 429 Game > Clover Coins). They are kept for good in
    /// each save slot (Clover Wallet) for the Knight's future gear. Not the revive coins, not Wraps, not seeds.
    /// The numbers are first guesses, about 5 coins a played minute: nobody has measured them in a headset yet.
    /// </summary>
    [CreateAssetMenu(menuName = "429 Game/Clover Coins", fileName = "Clover Coins")]
    public class CoinSettings : ScriptableObject
    {
        public const string ResourceName = "Clover Coins";

        [Header("Switches")]
        [Tooltip("Off: nothing is paid and no receipt shows. The coins already earned stay in their files.")]
        public bool pay = true;
        public bool payArchery = true, payHammer = true, payArena = true, payClub = true, payValley = true, payBowling = true, payRoad = true, payArsenal = true, payTower = true;
        [Tooltip("The first paid finish of each game, once in each save slot (nine games: 27 at most).")]
        [Min(0)] public int firstWin = 3;

        [Header("Gate 1: valid targets for bronze, silver, gold, and what they pay")]
        public Vector3Int bowMarks = new(3, 7, 11);
        public Vector3Int bowPays = new(4, 5, 6);
        public Vector3Int hammerMarks = new(3, 7, 11);
        public Vector3Int hammerPays = new(4, 5, 6);
        public Vector3Int arsenalMarks = new(10, 20, 32);
        public Vector3Int arsenalPays = new(4, 5, 6);
        [Tooltip("The Last Tower: cleared waves, and what the highest of these marks pays (cashed out, or beaten).")]
        public Vector4 towerWaves = new(3f, 5f, 10f, 15f);
        public Vector4 towerPays = new(2f, 5f, 9f, 14f);

        /// <summary>The Last Tower: the coins for this many cleared waves.</summary>
        public int TowerCoins(int cleared)
        {
            for (int i = 3; i >= 0; i--) if (cleared >= towerWaves[i]) return Mathf.Max(0, Mathf.RoundToInt(towerPays[i]));
            return 0;
        }

        [Header("Gate 2: Easy, Hard, Expert")]
        [Tooltip("Boxing Arena won.")]
        public Vector3Int arenaPays = new(10, 15, 20);
        [Tooltip("Fight Club: a full bout with at least Club Least Kos and Club Least Minutes of real boxing.")]
        [Min(0)] public int clubPays = 10;
        [Tooltip("Plus knockdowns times this (rounded down), and never more than Club Most Extra.")]
        public Vector3 clubWeights = new(1f, 1.5f, 2f);
        [Min(0)] public int clubMostExtra = 8;
        [Min(1)] public int clubLeastKos = 1;
        [Range(0, 3)] public int clubLeastMinutes = 2;

        [Header("Gate 3")]
        [Tooltip("Peaceful: each rack with every ball in.")]
        [Min(0)] public int rackPays = 5;
        [Tooltip("Battle: the black ball broken or pocketed.")]
        [Min(0)] public int bossPays = 20;
        [Tooltip("Snow Bowling, all three rounds played: for 0, 1, 2 or 3 rounds won.")]
        public int[] bowlingPays = { 0, 6, 11, 15 };
        [Tooltip("More on a paid set with at least one strike, and with at least one spare.")]
        [Min(0)] public int strikePays = 1;
        [Min(0)] public int sparePays = 1;

        [Serializable]
        public class Mark
        {
            [Min(1)] public int metres;
            [Min(0)] public int coins;
        }

        [Header("The Back Road: only the furthest mark reached counts")]
        public Mark[] road =
        {
            new() { metres = 100, coins = 2 }, new() { metres = 250, coins = 5 }, new() { metres = 500, coins = 10 },
            new() { metres = 1000, coins = 18 }, new() { metres = 1600, coins = 25 },
        };
        [Tooltip("After the last mark: this many more for every full Further Metres.")]
        [Min(0)] public int furtherPays = 5;
        [Min(1)] public int furtherMetres = 500;

        [Serializable]
        public class EnduranceRules
        {
            [Tooltip("Off: no metres are counted, nobody walks faster and the results say nothing about it. What was earned stays " +
                     "in the files and comes back with the switch. It doesn't depend on Pay Road.")]
            public bool on = true;
            [Tooltip("Active metres for one level (all finished runs together, the same metres the coins go by).")]
            [Min(1)] public int metresEach = 1000;
            [Tooltip("The most levels. Metres after them are still counted.")]
            [Min(0)] public int levels = 25;
            [Tooltip("What a level adds to the walking speed, as a share of the normal one (0.01 = 1%).")]
            [Range(0f, 0.02f)] public float speedEach = 0.01f;
            [Tooltip("More Clover Coins for every full Metres Each after the last level. Off for the first balance test.")]
            public bool coinsPastTheTop;
            [Min(0)] public int coinsEach = 1;
            [Tooltip("The winged boot on the run's results.")]
            public Sprite icon;
            [Tooltip("A new level, quietly.")]
            public AudioClip sound;
            [Range(0f, 1f)] public float volume = 0.3f;
        }

        [Header("Knight's Endurance: a little faster for good, by metres on the Back Road")]
        public EnduranceRules endurance = new();

        [Header("The receipt")]
        [Tooltip("The coin on the receipt, the cards and the wrist.")]
        public Sprite icon;
        [Tooltip("The coin itself (only its look).")]
        public GameObject model;
        public AudioClip paidSound;
        [Range(0f, 1f)] public float volume = 0.7f;
        [Tooltip("Seconds it stays when no board is up beside it.")]
        [Range(2f, 12f)] public float receiptSeconds = 6f;
        [Tooltip("Small coins that hop out of it (pictures only).")]
        [Range(0, 12)] public int hops = 6;
        [Tooltip("What they are for, under the balance on a slot's first coins.")]
        public string forWhat = "For the Knight's future gear.";

        [Header("Playtests")]
        [Tooltip("In the Editor and development builds: one line for each finished game in Playtest/Clover_Coins.csv next to the " +
                 "Saves folder (times, tier, coins a minute).")]
        public bool log = true;

        public bool Pays(CoinGame game) => pay && game switch
        {
            CoinGame.Archery => payArchery,
            CoinGame.Hammer => payHammer,
            CoinGame.Arena => payArena,
            CoinGame.Club => payClub,
            CoinGame.Valley => payValley,
            CoinGame.Bowling => payBowling,
            CoinGame.Road => payRoad,
            CoinGame.Arsenal => payArsenal,
            CoinGame.Tower => payTower,
            _ => false,
        };

        private static CoinSettings instance;
        private static bool looked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            looked = false;
        }

        /// <summary>The asset, or null: there is none (nothing is paid then).</summary>
        public static CoinSettings I
        {
            get
            {
                if (instance == null && !looked)
                {
                    looked = true;
                    instance = Resources.Load<CoinSettings>(ResourceName);
                }
                return instance;
            }
        }

        /// <summary>For tests: these settings instead of the asset (null: the asset again).</summary>
        public static void Use(CoinSettings other)
        {
            instance = other;
            looked = other != null;
        }
    }
}
