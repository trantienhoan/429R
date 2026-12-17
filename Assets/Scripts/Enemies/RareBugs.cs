using System;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Rare bugs (user, 2026-12-17: "a rare version of them, scarier, faster, more unpredictable, sometime spawns from
    /// normal bugs (a rarer version, dangerous), jump further, stick longer, spit more web"). Now and then (Chance) a
    /// small or normal spider, cockroach or bee is born to turn rare: it looks and acts like the others until it has seen
    /// the player for a few seconds (Molt Delay), then it stops, shakes and puffs dark smoke (Molt Seconds) and bursts out
    /// of its shell as the rare one: bigger, dark red-black, glowing red, in a red aura, with a deeper voice. It is faster,
    /// rests less, winds up for a random time (sometimes hardly at all), jinks from side to side as it comes, dodges
    /// more, jumps further (spiders also get the spider mini boss's pounce), clings to the face longer and harder to slap
    /// off (cockroaches), spits more web in fans (spiders, bees), never runs away or hides, and never waits for its turn.
    /// It is worth EXP Times the EXP and drops Candy Count candies. Each kind has its own numbers (Kinds, by the prefab's
    /// name up to '_': Spider, Cockroach, Bee). Not for mini bosses, tree spiders, the white bug, fat (merged) bugs, the
    /// bosses' minions, slimes, nor in special stages. Lives in Resources as "Rare Bugs"; Tools > 429 Game > Enemies >
    /// Set Up Rare Bugs makes it.
    /// </summary>
    [CreateAssetMenu(menuName = "429 Game/Enemies/Rare Bugs", fileName = "Rare Bugs")]
    public class RareBugs : ScriptableObject
    {
        public const string ResourceName = "Rare Bugs";

        /// <summary>What a rare one of one kind of bug is like (multipliers on the bug's own numbers).</summary>
        [Serializable]
        public class Kind
        {
            [Tooltip("The bugs this is for: their prefab's name up to the first '_' (Spider_Normal: Spider).")]
            public string kindTag = "Spider";
            [Tooltip("Off: this kind never turns rare.")]
            public bool on = true;
            [Tooltip("Times its health (what it has left when it molts).")]
            [Min(1f)] public float healthTimes = 1.6f;
            [Tooltip("Times its walking, running and flying speed.")]
            [Min(0.5f)] public float speedTimes = 1.35f;
            [Tooltip("Times its rest between attacks (below 1: attacks more often).")]
            [Range(0.1f, 1f)] public float restTimes = 0.55f;
            [Tooltip("Its wind-up (the warning before a bite) lasts a random share between these each time: unpredictable.")]
            public Vector2 windUpTimes = new(0.5f, 1.2f);
            [Tooltip("Times the damage of its bites, stings and web balls (before the player's Toughness).")]
            [Min(1f)] public float damageTimes = 1.3f;
            [Tooltip("Its chance to dodge a swing or a throw (at least this).")]
            [Range(0f, 1f)] public float dodgeChance = 0.7f;
            [Tooltip("Times the wait between its dodges.")]
            [Range(0.1f, 1f)] public float dodgeCooldownTimes = 0.5f;
            [Tooltip("Seconds between its jinks (a quick hop to one side as it comes, never in flight), random between. " +
                     "0 = no jinks.")]
            public Vector2 jinkEvery = new(1.2f, 2.8f);
            [Tooltip("How far a jink takes it, in shares of its dodge distance.")]
            [Min(0.2f)] public float jinkDistance = 1.2f;
            [Tooltip("Times how far its bites hop at the player (and the distance they're used from).")]
            [Min(1f)] public float lungeTimes = 1.3f;
            [Tooltip("Times how far its leaps go (face leaps, pounces), and the distance they're used from.")]
            [Min(1f)] public float leapTimes = 1.5f;
            [Tooltip("Times how often it picks a leap over its other attacks.")]
            [Min(0f)] public float leapWeightTimes = 2f;
            [Tooltip("Times the distance it starts its wind-up from (so the longer hops are used).")]
            [Min(1f)] public float attackRangeTimes = 1.6f;
            [Tooltip("An extra attack it gets, e.g. the spider mini boss's Pounce for the spiders (Set Up Rare Bugs copies " +
                     "it). Weight 0: none.")]
            public SpiderBrain.AttackMove extraAttack = new() { name = "", weight = 0f };
            [Tooltip("Face cling: times how fast a slap must be to knock it off (a light tap no longer does).")]
            [Min(1f)] public float clingSlapTimes = 1.8f;
            [Tooltip("Face cling: times the seconds between its bites.")]
            [Range(0.2f, 1f)] public float clingBiteTimes = 0.6f;
            [Tooltip("Face cling: times the goo it leaves (more blobs, more often).")]
            [Min(1f)] public float clingGooTimes = 1.6f;
            [Tooltip("Shoots web balls even if its size doesn't (a small spider), when it has a web ball.")]
            public bool webs = true;
            [Tooltip("Times the wait between its web shots.")]
            [Range(0.1f, 1f)] public float webCooldownTimes = 0.45f;
            [Tooltip("Times how fast its web balls fly.")]
            [Min(0.5f)] public float webSpeedTimes = 1.2f;
            [Tooltip("Times how far away it shoots from.")]
            [Min(1f)] public float webRangeTimes = 1.3f;
            [Tooltip("Web balls per shot, fanned out (1 = one, as usual).")]
            [Range(1, 5)] public int webFan = 3;
            [Tooltip("Degrees between the balls of a fan.")]
            [Range(2f, 30f)] public float webFanAngle = 12f;
            [Tooltip("It may shoot even when this many more bugs are shooting already.")]
            [Min(0)] public int extraWebShooters = 2;
            [Tooltip("Fliers: times their dive and climb speed.")]
            [Min(1f)] public float diveSpeedTimes = 1.4f;
            [Tooltip("Fliers: times the wait up high between dives.")]
            [Range(0.1f, 1f)] public float highWaitTimes = 0.5f;
            [Tooltip("Fliers: the chance of a feint (pulls up when swung at, then strikes back).")]
            [Range(0f, 1f)] public float feintChance = 0.6f;
            [Tooltip("Fliers: times how far a homing sting follows the player.")]
            [Min(1f)] public float homingTimes = 1.5f;
            [Tooltip("Fliers: off = no kamikaze dives (it dives and stings, and keeps shooting, instead of blowing itself up).")]
            public bool kamikaze;
        }

        [Header("When")]
        [Tooltip("The chance a small or normal bug is born to turn rare. 0 = never.")]
        [Range(0f, 1f)] public float chance = 0.035f;
        [Tooltip("At most this many rare ones (and ones about to molt) at a time.")]
        [Min(0)] public int maxAtOnce = 2;
        [Tooltip("At least this many seconds between two bugs picked to turn rare.")]
        [Min(0f)] public float minGap = 20f;
        [Tooltip("Only from this player level on (a new player meets normal bugs first). 0 = always.")]
        [Min(0)] public int fromLevel = 3;
        [Tooltip("Seconds after it first notices the player until it molts, random between.")]
        public Vector2 moltDelay = new(2.5f, 6f);

        [Header("The molt")]
        [Tooltip("How long it stands shaking before it bursts out (nothing stops it; it can be killed).")]
        [Min(0.2f)] public float moltSeconds = 1.2f;
        [Tooltip("How hard it shakes, in metres at size 1.")]
        [Min(0f)] public float moltShake = 0.03f;
        [Tooltip("Small puffs while it shakes. Empty: none.")]
        public GameObject moltPuff;
        [Min(0.05f)] public float moltPuffSize = 0.5f;
        [Tooltip("The burst as it comes out (Prefabs/Story/Smoke_Bomb_Black). Empty: none.")]
        public GameObject moltBurst;
        [Min(0.05f)] public float moltBurstSize = 0.45f;

        [Header("Looks")]
        [Tooltip("Times its size.")]
        [Min(1f)] public float sizeTimes = 1.15f;
        [Tooltip("Times its sounds' pitch (below 1: deeper).")]
        [Range(0.3f, 1.5f)] public float pitchTimes = 0.78f;
        [Tooltip("Its body colour is multiplied by this (darker, redder).")]
        public Color bodyTint = new(0.3f, 0.08f, 0.12f, 1f);
        [Tooltip("The glow it pulses with (added light).")]
        [ColorUsage(false, true)] public Color glow = new(1f, 0.06f, 0.05f, 1f);
        [Tooltip("The glow's strength, from... to...")]
        public Vector2 glowStrength = new(0.05f, 0.45f);
        [Tooltip("Pulses a second.")]
        [Min(0f)] public float glowPulses = 1.3f;
        [Tooltip("The aura it wears (Prefabs/Effects/Chaos_Aura, its colours times Aura Tint). Empty: none.")]
        public GameObject aura;
        public Color auraTint = new(1f, 0.55f, 0.55f, 1f);
        [Min(0.1f)] public float auraWidth = 1.3f;

        [Header("Reward")]
        [Tooltip("Times the EXP it gives.")]
        [Min(1f)] public float expTimes = 3f;
        [Tooltip("Candies it drops when the player kills it (picked at random from Candies).")]
        [Min(0)] public int candyCount = 2;
        public GameObject[] candies = Array.Empty<GameObject>();

        [Header("Kinds")]
        public Kind[] kinds = Array.Empty<Kind>();

        private static RareBugs loaded;
        private static bool looked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            loaded = null;
            looked = false;
        }

        /// <summary>The settings (Resources/Rare Bugs), or null: then no bug turns rare.</summary>
        public static RareBugs Settings
        {
            get
            {
                if (!looked)
                {
                    looked = true;
                    loaded = Resources.Load<RareBugs>(ResourceName);
                }
                return loaded;
            }
        }

        /// <summary>The numbers for a kind of bug (Spider, Cockroach, Bee), or null if it has none or is off.</summary>
        public Kind For(string kindTag)
        {
            if (kinds == null || string.IsNullOrEmpty(kindTag)) return null;
            foreach (var kind in kinds)
            {
                if (kind != null && kind.on && kind.kindTag == kindTag) return kind;
            }
            return null;
        }
    }
}
