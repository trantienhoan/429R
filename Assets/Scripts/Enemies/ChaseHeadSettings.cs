using System;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// The good chase heads (Pumpkin_3, 5, 7; snowballs at Christmas): what hurts them, how they answer and what they pay
    /// (user, 2026-12-30, plan/game/429-Candy-Chase-Snow-Heads.md). Three switches, each on its own: Damage (every hit of
    /// the player's counts; off = only coming close does, everything else is blocked, as before), Reactions (surprise,
    /// hops to cover, cheeky looks) and Rewards (the sweets at the end). All three off = the heads as they were.
    /// Their bad twins, the other pumpkins and the bosses have nothing to do with it.
    /// Lives in Resources as "Chase Heads"; Tools > 429 Game > Enemies > Set Up Chase Heads makes it.
    /// </summary>
    [CreateAssetMenu(menuName = "429 Game/Enemies/Chase Heads", fileName = "Chase Heads")]
    public class ChaseHeadSettings : ScriptableObject
    {
        public const string ResourceName = "Chase Heads";

        [Header("Switches (all off = the heads as they were)")]
        [Tooltip("Punches, swings, throws, shots, blasts and the beam hurt them by the same rule as a bug. Off: only coming " +
                 "close does, and everything else bounces off with the metal block.")]
        public bool damage = true;
        [Tooltip("Surprised and dizzy faces, squeaks, a hop to cover after a hit, every other hop a short one, cheeky looks.")]
        public bool reactions = true;
        [Tooltip("At least Least Sweets in all, one at the end at least, and one more for a midair or a far hit (two for both).")]
        public bool rewards = true;

        [Header("Coming close (one health and a hop, as ever)")]
        [Tooltip("It counts again once the player has gone out of its reach and come back, or gets this close (metres, " +
                 "along the floor). Shorter than an arm, so a punch gets there first.")]
        [Min(0.3f)] public float touchRange = 0.6f;
        [Tooltip("...or stays in its reach this many seconds, so a head nobody can get at still goes on.")]
        [Min(1f)] public float patience = 4f;

        [Header("Hits")]
        [Tooltip("Divides a hit's power, as an enemy's Toughness does.")]
        [Min(0.1f)] public float toughness = 1f;
        [Tooltip("The same fist or thing hurts it again after this many seconds.")]
        [Min(0f)] public float hitCooldown = 0.3f;
        [Tooltip("What hits it must move at least this fast by itself (m/s): a head that jumps into a thing lying or held " +
                 "still isn't hit.")]
        [Min(0f)] public float hitterSpeed = 1f;

        [Header("Hops")]
        [Tooltip("After a hit it reels back this long, then hops to cover.")]
        [Min(0.05f)] public float recoilSeconds = 0.15f;
        [Min(0f)] public float recoilSpeed = 1.6f;
        [Tooltip("How fast its own hops leave the floor (m/s): 4.2 is 0.9 m high.")]
        [Min(1f)] public float hopRise = 4.2f;
        [Tooltip("How far a hop to cover goes, in metres.")]
        public Vector2 coverHop = new Vector2(1.4f, 4.6f);
        [Tooltip("How far every other hop from a player who comes close goes, in metres (the ones between are as ever).")]
        public Vector2 sideHop = new Vector2(1.2f, 2f);
        [Tooltip("It never lands closer to the player than this, in metres.")]
        [Min(0f)] public float clearOfPlayer = 1.3f;

        [Header("Looks")]
        [Tooltip("With the player this close (metres) it looks at them sideways now and then. Only once it has hopped or " +
                 "been hit: before that nothing may tell it from its bad twin.")]
        [Min(0f)] public float cheekyFrom = 4.5f;
        [Tooltip("The little sparkle of the sweets in it, and its size.")]
        public GameObject glint;
        [Min(0.01f)] public float glintSize = 0.25f;
        [Min(0.2f)] public float glintEvery = 2.6f;
        [Tooltip("One of these when it's hit.")]
        public AudioClip[] squeaks = Array.Empty<AudioClip>();
        [Range(0f, 1f)] public float squeakVolume = 0.8f;
        [Tooltip("The snowball's faces: just hit, and knocked out.")]
        public Mesh surprised, dizzy;
        [Tooltip("Halloween's carved pumpkin has no drawn face: the shell it wears, and the same one shocked (just hit) and " +
                 "dizzy (knocked out). A head with another shell than Carved keeps its face.")]
        public Mesh carved, carvedSurprised, carvedDizzy;
        [Tooltip("With one health left its shell shows cracks, and it can't stand still.")]
        public bool cracksAtLast = true;
        [Tooltip("Finished by a hit it breaks after this many seconds, not after its last laugh (2 to 3 seconds).")]
        [Min(0.1f)] public float breaksAfter = 0.8f;

        [Header("Sweets")]
        [Tooltip("At least this many in all: its trail, the ones in its shell and these.")]
        [Min(0)] public int leastSweets = 3;
        [Tooltip("At least this many at the end, however long the chase was.")]
        [Min(0)] public int leastAtTheEnd = 1;
        [Tooltip("The most of them all together, a safety ceiling.")]
        [Min(0)] public int most = 35;
        [Tooltip("Places kept free for the end: its trail stops this many short of Most.")]
        [Min(0)] public int keptForTheEnd = 3;
        [Tooltip("A throw or a shot from at least this far (metres) is worth one more.")]
        [Min(0f)] public float farHit = 4f;
        [Tooltip("How far from it the sweets of the end land, in metres.")]
        public Vector2 fan = new Vector2(0.55f, 1f);
        [Tooltip("Ordinary things of the rooms (books, cups, bottles...): one of these thrown at a hopping head is a perfect catch.")]
        public string[] roomThings = Array.Empty<string>();

        private static ChaseHeadSettings instance;
        private static bool looked;

        /// <summary>The game's settings; null: no such asset, the heads stay as they were.</summary>
        public static ChaseHeadSettings Instance
        {
            get
            {
                if (instance == null && !looked)
                {
                    looked = true;
                    instance = Resources.Load<ChaseHeadSettings>(ResourceName);
                }
                return instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            looked = false;
        }

        /// <summary>One of the rooms' ordinary things (by its prefab's name).</summary>
        public bool IsRoomThing(string baseName) => Array.IndexOf(roomThings, baseName) >= 0;
    }
}
