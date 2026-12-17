using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace Game.Enemies
{
    /// <summary>
    /// The bug merge (user, 2026-12-04: "When there are too many of something, like spiders or cockroach or bees, make
    /// them merge into 1 ... a giant green one"; 2026-12-05, after the first try made mini bosses: "5~10 spiders can merge
    /// into 1 big fat spider with extra health"): with Min Alive or more bugs of one kind about, the biggest bunch of
    /// small and normal ones (Min Group to Max Group of them) scurries together and merges into one big fat green bug of
    /// their kind: a normal bug's bite, slow, its health and EXP the merged bugs' added up. Bug Merge runs it. Lives in
    /// Resources as "Bug Merge"; Tools > 429 Game > Enemies > Set Up Bug Merge makes it, the three fat bugs and the puff.
    /// </summary>
    [CreateAssetMenu(menuName = "429 Game/Enemies/Bug Merge", fileName = "Bug Merge")]
    public class BugMergeSettings : ScriptableObject
    {
        public const string ResourceName = "Bug Merge";

        /// <summary>One kind of bug and the fat bug it merges into.</summary>
        [Serializable]
        public class Kind
        {
            [Tooltip("The bugs' kind: their prefab's name up to the first '_' (Spider_Small and Spider_Normal: Spider).")]
            public string kind = "Spider";
            [Tooltip("The big fat green bug they merge into (Spider_Fat, Cockroach_Fat, Bee_Fat).")]
            [FormerlySerializedAs("giant")]
            public GameObject fat;
        }

        [Tooltip("Off: bugs never merge.")]
        [SerializeField] private bool on = true;
        [Tooltip("User 2026-12-17: \"the condition for bugs to merge is that the number of enemy that time reaches the " +
                 "limit\". On: bugs merge only while as many enemies are alive as the scene's Enemy Limit allows (every " +
                 "enemy counts, not only bugs), one merge at a time; Min Alive is not used then. Off: the old rule below.")]
        [SerializeField] private bool onlyAtEnemyLimit = true;
        [Tooltip("(Only Enemy Limit off) Bugs of one kind merge only while this many of that kind are about (bosses and " +
                 "fat ones count too).")]
        [Min(2)]
        [SerializeField] private int minAlive = 8;
        [Tooltip("The fewest that merge into one fat bug...")]
        [Min(2)]
        [FormerlySerializedAs("groupSize")]
        [SerializeField] private int minGroup = 5;
        [Tooltip("...and the most (the biggest bunch merges, up to this many). The fat bug is bigger the more went in.")]
        [Min(2)]
        [SerializeField] private int maxGroup = 10;
        [Tooltip("At most this many fat bugs of one kind about at once: none merge while there are (1 = one big fat spider " +
                 "at a time). 0 = no limit.")]
        [Min(0)]
        [SerializeField] private int maxFatAlive = 1;
        [Tooltip("Times the merged bugs' health added up = the fat bug's health (1 = just theirs).")]
        [Min(0.1f)]
        [SerializeField] private float healthTimes = 1f;
        [Tooltip("The fat bug's Toughness (Enemy Hit Damage) is its prefab's times this (user 2026-12-15: \"x2 the " +
                 "toughness\"): harder hits are needed to hurt it. 1 = the prefab's.")]
        [Min(0.1f)]
        [SerializeField] private float toughnessTimes = 2f;
        [Tooltip("They merge only when they're all within this many metres of their middle (they run there).")]
        [Min(0.5f)]
        [SerializeField] private float maxSpread = 3f;
        [Tooltip("...and within this many metres up or down of it (not one on the floor and one on a table).")]
        [Min(0.1f)]
        [SerializeField] private float maxRise = 1f;
        [Tooltip("They meet at least this many metres from the player, so a crowd round the player doesn't make the fat " +
                 "bug at their feet.")]
        [Min(0f)]
        [SerializeField] private float keepAway = 2f;
        [Tooltip("Seconds between looks for bugs to merge.")]
        [Min(0.1f)]
        [SerializeField] private float checkEvery = 1f;
        [Tooltip("How long they take to scurry to their middle, in seconds...")]
        [Min(0.1f)]
        [SerializeField] private float gatherSeconds = 1f;
        [Tooltip("...the last this many of which they shrink into the puff.")]
        [Min(0f)]
        [SerializeField] private float shrinkSeconds = 0.3f;
        [Tooltip("Their run animation plays this many times as fast while they scurry.")]
        [Min(0.1f)]
        [SerializeField] private float runAnimationSpeed = 1.6f;
        [Tooltip("The puff where they merge (Smoke_Flash_Small_Puff_Green, the small puff in green). Empty: none.")]
        [SerializeField] private GameObject puff;
        [Tooltip("How big the puff is, times its prefab's size.")]
        [Min(0.1f)]
        [SerializeField] private float puffSize = 3f;
        [Tooltip("Played where they merge (the user's bubble_pop_1). Empty: none.")]
        [SerializeField] private AudioClip sound;
        [Range(0f, 1f)]
        [SerializeField] private float volume = 0.9f;
        [Tooltip("Its pitch, random between (lower sounds bigger).")]
        [SerializeField] private Vector2 pitch = new(0.7f, 0.8f);
        [Tooltip("The fat bug gives the merged bugs' EXP added up. Off: its prefab's own EXP.")]
        [SerializeField] private bool addUpExp = true;
        [Tooltip("Which bugs merge, and into what.")]
        [SerializeField] private Kind[] kinds = Array.Empty<Kind>();

        private static BugMergeSettings loaded;
        private static bool looked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            loaded = null;
            looked = false;
        }

        /// <summary>The settings (Resources/Bug Merge), or null: then bugs never merge.</summary>
        public static BugMergeSettings Settings
        {
            get
            {
                if (!looked)
                {
                    looked = true;
                    loaded = Resources.Load<BugMergeSettings>(ResourceName);
                }
                return loaded;
            }
        }

        public bool On => on;
        public bool OnlyAtEnemyLimit => onlyAtEnemyLimit;
        public int MinAlive => minAlive;
        public int MinGroup => Mathf.Max(2, minGroup);
        public int MaxGroup => Mathf.Max(MinGroup, maxGroup);
        public int MaxFatAlive => maxFatAlive;
        public float HealthTimes => healthTimes;
        public float ToughnessTimes => toughnessTimes;
        public float MaxSpread => maxSpread;
        public float MaxRise => maxRise;
        public float KeepAway => keepAway;
        public float CheckEvery => checkEvery;
        public float GatherSeconds => gatherSeconds;
        public float ShrinkSeconds => shrinkSeconds;
        public float RunAnimationSpeed => runAnimationSpeed;
        public GameObject Puff => puff;
        public float PuffSize => puffSize;
        public AudioClip Sound => sound;
        public float Volume => volume;
        public Vector2 Pitch => pitch;
        public bool AddUpExp => addUpExp;
        public Kind[] Kinds => kinds;
    }
}
