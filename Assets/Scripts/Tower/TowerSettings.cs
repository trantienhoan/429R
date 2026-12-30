using System;
using Game.Coins;
using UnityEngine;

namespace Game.Tower
{
    /// <summary>
    /// The Last Tower, gate 1's game without an end (plan/game/429-Gate1-Last-Tower.md, 2026-12-28): defend a tower with the bow,
    /// the Infinity Hammer or the Knight's Arsenal; when it falls, the slimes come for the Knight. Free Play only: nothing of it
    /// touches the campaign, the other gate games, their bests or their medals.
    /// - On: it's on gate 1's board for everybody. Off, but Trial on: only in the Editor and in test builds (Coin Log, Playtest).
    ///   Both off: gone, as if it had never been there.
    /// Tools > 429 Game > Last Tower switches it, makes its asset and holds the test commands. docs/429-last-tower-progress.md.
    /// </summary>
    public class TowerSettings : ScriptableObject
    {
        public const string ResourceName = "Last Tower", Id = "range.tower";

        [Serializable]
        public class Paint
        {
            [Tooltip("Lime, purple, blue: the slimes' own colours (each also has a shape of its own).")]
            public Color hopper = new(0.42f, 0.95f, 0.25f), ram = new(0.62f, 0.25f, 0.95f), flyer = new(0.3f, 0.72f, 1f), gift = new(0.42f, 0.95f, 0.25f),
                king = new(0.03f, 0.64f, 1f), stack = new(0.72f, 0.95f, 0.2f);

            public Color Of(TowerKind kind) => kind switch
            {
                TowerKind.Ram => ram,
                TowerKind.Flyer => flyer,
                TowerKind.Gift => gift,
                TowerKind.King => king,
                TowerKind.Stack => stack,
                _ => hopper,
            };
        }

        [Header("On or off")]
        [Tooltip("On gate 1's board for everybody.")]
        public bool on;
        [Tooltip("On it in the Editor and in test builds only.")]
        public bool trial = true;
        [Tooltip("The skills, for every weapon: a starting element, cards between waves, the Dragon's Breath. Off: the plain tower.")]
        public bool skills = true;

        [Header("The rules")]
        public TowerRules rules = new();
        public TowerSkillRules skillRules = new();

        [Header("The bow")]
        [Tooltip("What a full arrow takes. A weak one takes this share of it, and it's full from this share of the bow's speed on.")]
        [Min(1f)] public float arrow = 20f;
        [Range(0f, 1f)] public float arrowWeak = 0.35f, arrowFullFrom = 0.8f;
        [Min(0f)] public float arrowThick = 0.06f;
        [Tooltip("A Fairy-charged arrow: x its damage when full, and how many slimes it goes through.")]
        [Min(1f)] public float arrowCharged = 3f;
        [Range(1, 8)] public int arrowThrough = 3;

        [Header("The hammer")]
        [Min(1f)] public float hammer = 20f;
        [Tooltip("Its small splash: metres, damage by it, and the share left at its edge. Never the one that was hit as well.")]
        [Min(0f)] public float hammerReach = 0.8f, hammerSplash = 10f;
        [Range(0f, 1f)] public float hammerEdge = 0.3f;
        [Tooltip("Thrown at least this fast (metres a second) it stops a Ram from any side.")]
        [Min(1f)] public float hammerHeavy = 10f;

        [Header("The Knight's Arsenal")]
        [Tooltip("What an air blade takes from each it goes through, a big one (trigger held) too; the sword itself; a bash.")]
        [Min(1f)] public float blade = 10f;
        [Min(1f)] public float bladeBig = 20f, bash = 20f;
        [Tooltip("How far an air blade goes (metres): to those before a support, 7-8 m from the player's eyes, and not to the dunes.")]
        [Min(1f)] public float bladeFar = 9f;
        [Min(0.1f)] public float bashReach = 1.5f;
        [Tooltip("The shield stops what comes this near it (metres), from this many degrees off its face.")]
        [Min(0.05f)] public float shieldNear = 0.5f;
        [Range(20f, 90f)] public float shieldTurn = 65f;

        [Header("The look")]
        [Tooltip("Made by the menu out of the user's own slimes: one mesh each, one material for all of them.")]
        public Mesh hopper;
        public Mesh ram, flyer, wingLeft, wingRight;
        [Tooltip("Where the flyer's wings are fixed to it.")]
        public Vector3 hingeLeft, hingeRight;
        public Material slimes;
        public Paint paint = new();
        [Tooltip("Shadows of the slimes: PC, Quest.")]
        public bool shadowsPc = true, shadowsQuest;
        public Material stone, top, wood, clover, flat, fire;
        [Tooltip("The round tower's, the dunes' and the king's wave's: their colours are painted on the meshes (429/Tower Paint).")]
        public Material finish;
        [Tooltip("The bud of the Bloom, and the leaves on the weapon that say the next hit is a big one.")]
        public Color cloverGood = new(0.25f, 0.95f, 0.35f), cloverHurt = new(1f, 0.72f, 0.15f), cloverGone = new(0.16f, 0.14f, 0.16f);

        [Header("The place")]
        [Tooltip("Metres ahead of the deck's middle where the player starts, and how far from it the head may go: on the deck, on foot.")]
        [Min(0f)] public float start = 0.6f;
        [Min(0.3f)] public float keepDeck = 1.45f, keepFoot = 5f;
        [Min(0f)] public float fadeOut = 0.35f, fadeIn = 0.45f;

        private static TowerSettings instance;
        private static bool looked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            looked = false;
        }

        /// <summary>The asset, or null: there is none.</summary>
        public static TowerSettings I
        {
            get
            {
                if (instance == null && !looked)
                {
                    looked = true;
                    instance = Resources.Load<TowerSettings>(ResourceName);
                }
                return instance;
            }
        }

        /// <summary>It's on gate 1's board now.</summary>
        public static bool Offered => I != null && (I.on || I.trial && CoinLog.Playtest) && I.hopper != null && I.slimes != null;
    }
}
