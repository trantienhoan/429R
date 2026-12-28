using System;
using UnityEngine;

namespace Game.Rooms
{
    /// <summary>
    /// The castle doors' numbers and sounds (plan/art/Doors/README.md, 2026-12-26), shared by the six room doors. Three
    /// switches, each on its own: the damage looks (cracks, a tilted lock, a sagging chain), the answers to a gentle knock,
    /// and the two broken pieces the player can pick up. All three off = only the new look, everything else as before.
    /// Nothing here changes a door's health, its coin, its secret room or its pumpkins.
    /// Lives in Resources as "Castle Doors"; Tools > 429 Game > Art > Castle Doors > Put Them In makes it.
    /// </summary>
    [CreateAssetMenu(menuName = "429 Game/Rooms/Castle Doors", fileName = "Castle Doors")]
    public class CastleDoorSettings : ScriptableObject
    {
        public const string ResourceName = "Castle Doors";

        /// <summary>One sound of an answer: which, how long after the answer starts, how loud.</summary>
        [Serializable]
        public class Note
        {
            public AudioClip clip;
            [Min(0f)] public float after;
            [Range(0f, 1f)] public float volume = 0.4f;
        }

        /// <summary>What one kind of door answers to a knock, and its extra sound when it breaks.</summary>
        [Serializable]
        public class Answer
        {
            public CastleDoor.Kind kind;
            [Tooltip("The sounds of its answer, all over within about 0.7 s.")]
            public Note[] notes = Array.Empty<Note>();
            [Tooltip("Played once as it breaks, on top of the door's own break sounds (the W/C's flush). Empty = none.")]
            public AudioClip breakClip;
            [Range(0f, 1f)] public float breakVolume = 0.6f;
        }

        [Header("Switches (all off = only the new look)")]
        [Tooltip("Cracks at 75, 50 and 25% of the door's health, the lock or ring tilts, the chain sags.")]
        [SerializeField] private bool damageLooks = true;
        [Tooltip("A gentle knock with a fist (too soft to hurt the door) gets an answer that hints what's behind.")]
        [SerializeField] private bool knocks = true;
        [Tooltip("One plank and one metal piece of a broken door can be picked up and thrown.")]
        [SerializeField] private bool piecesCanBeGrabbed = true;

        [Header("Knocking")]
        [Tooltip("The hand must move at the door at least this fast, in metres per second (a resting hand doesn't knock). " +
                 "The most is the door's own damage limit: anything that hurts it is a punch.")]
        [Min(0.01f)]
        [SerializeField] private float knockSpeed = 0.15f;
        [Tooltip("Seconds before the same door answers again.")]
        [Min(0f)]
        [SerializeField] private float knockEvery = 0.8f;
        [Tooltip("The knuckles must come this far off the door (metres) before they knock again.")]
        [Min(0f)]
        [SerializeField] private float knockApart = 0.04f;
        [Tooltip("Seconds from the knock to the answer.")]
        [Min(0f)]
        [SerializeField] private float answerAfter = 0.2f;
        [Tooltip("The knock itself: one quiet tick on the wood.")]
        [SerializeField] private AudioClip tick;
        [Range(0f, 1f)]
        [SerializeField] private float tickVolume = 0.3f;
        [Tooltip("How much brighter its glow gets for a moment (1 = twice as bright).")]
        [Min(0f)]
        [SerializeField] private float glow = 1.6f;
        [SerializeField] private Answer[] answers = Array.Empty<Answer>();

        public bool DamageLooks => damageLooks;
        public bool Knocks => knocks;
        public bool PiecesCanBeGrabbed => piecesCanBeGrabbed;
        public float KnockSpeed => knockSpeed;
        public float KnockEvery => knockEvery;
        public float KnockApart => knockApart;
        public float AnswerAfter => answerAfter;
        public AudioClip Tick => tick;
        public float TickVolume => tickVolume;
        public float Glow => glow;

        public Answer AnswerOf(CastleDoor.Kind kind)
        {
            foreach (var answer in answers)
                if (answer != null && answer.kind == kind) return answer;
            return null;
        }

        private static CastleDoorSettings shared;

        /// <summary>The settings in Resources (plain defaults, silent, if they're missing).</summary>
        public static CastleDoorSettings Shared
        {
            get
            {
                if (shared == null) shared = Resources.Load<CastleDoorSettings>(ResourceName);
                if (shared == null) shared = CreateInstance<CastleDoorSettings>();
                return shared;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => shared = null;
    }
}
