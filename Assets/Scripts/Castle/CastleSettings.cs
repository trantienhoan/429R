using System;
using UnityEngine;

namespace Game.Castle
{
    /// <summary>
    /// The Connected Castle (plan/game/429-Connected-Castle.md): the switch and the numbers of the first two rooms, in one
    /// place, Assets/Resources/Connected Castle.asset (Tools > 429 Game > Connected Castle). Off, or with the asset gone, the
    /// Adventure is the one from before: nothing of the castle is laid.
    /// </summary>
    [CreateAssetMenu(menuName = "429 Game/Connected Castle", fileName = "Connected Castle")]
    public class CastleSettings : ScriptableObject
    {
        public const string ResourceName = "Connected Castle";

        public enum Play
        {
            [Tooltip("The Adventure from before.")] Off,
            [Tooltip("New runs go through the castle, in the Editor and in development builds only.")] Trial,
        }

        [Tooltip("New runs go through the castle. A run keeps the road it began on.")]
        public Play play = Play.Off;

        [Header("The two rooms")]
        [Tooltip("Where the Bedroom would stand, seen from Storage, if their outer walls touched (metres). The hallway comes in between.")]
        public Vector3 bedroomAt = new(8.2f, 0f, 4.5f);
        [Tooltip("Storage's room. Empty: the one the run rolled.")]
        public string storageRoom = "storage.boxes";
        [Tooltip("The Bedroom's two hats. They share the big furniture. Empty: the two the run rolled.")]
        public string[] bedroomHats = { "bedroom.midnight", "bedroom.pillows" };

        [Header("The hallway between them (the owner, 31 December)")]
        [Tooltip("How many 3 m wall pieces long it is.")]
        [Range(1, 5)] public int hallPieces = 3;
        [Tooltip("What hangs on its walls, one to a wall piece, left and right in turn: the wall lantern. Only its look and its flame are used.")]
        public GameObject hallLantern;
        [Min(0f)] public float lanternHigh = 1.6f;
        public Color lanternLight = new(1f, 0.6f, 0.26f);
        [Min(0f)] public float lanternPower = 7f;
        [Tooltip("How far a lantern's light goes (metres). Short: dark in between.")]
        [Min(0.5f)] public float lanternReach = 3.4f;
        [Tooltip("The first two light as the door opens, this far apart (seconds); the next ones as the player comes this near (metres).")]
        [Min(0f)] public float lanternGap = 0.45f;
        [Min(1f)] public float lanternAhead = 4.2f;
        [Tooltip("A lantern this far behind the player goes out (metres): dark behind, light ahead. (A wall takes only 4 lights on a Quest.)")]
        [Min(1f)] public float lanternBehind = 2.2f;
        [Tooltip("How dark the hallway is where no lantern shines: a share of the rooms' own wall and floor colours.")]
        [Range(0.05f, 1f)] public float hallDark = 0.3f;
        [Tooltip("The hallway is the loading place. With the first door shut and the player this near the next one (metres), the room behind is cleared away and the next one is brought out and starts.")]
        [Min(2.5f)] public float loadsAt = 5.5f;

        [Header("Red light in a fight (the owner, 31 December)")]
        [Tooltip("While the room's bugs come and its fight song plays, its light is red.")]
        public bool battleLight = true;
        public Color battleColour = new(1f, 0.13f, 0.08f);
        [Tooltip("How long it takes to turn red, and back (seconds).")]
        [Min(0.05f)] public float battleFade = 1f;
        [Tooltip("The red light breathes this often (times a second). Keep it slow: fast flashing red can make people ill. 0: steady.")]
        [Range(0f, 1f)] public float battlePulse = 0.4f;
        [Tooltip("How much darker it gets with every breath (a share).")]
        [Range(0f, 0.6f)] public float battleDepth = 0.35f;

        [Header("The door")]
        [Tooltip("The opening (metres). 1.4 is the kit's own doorway, and one door fills it in its own shape. (Change it, then run Set Up: the frame is made to fit.)")]
        [Range(1.2f, 1.6f)] public float wide = 1.4f;
        [Range(2f, 2.7f)] public float high = 2.4f;
        [Tooltip("How far the door stands open once the Piece is taken (metres).")]
        [Min(0f)] public float crack = 0.16f;
        [Tooltip("The unlocked door opens for a player this near (metres).")]
        [Min(0.5f)] public float opensAt = 2f;
        [Min(0.1f)] public float openSeconds = 0.8f;
        [Min(0.1f)] public float closeSeconds = 1f;
        [Tooltip("Through: the head and the body this far past the middle of the door (metres), for this long (seconds).")]
        [Min(0.3f)] public float through = 0.65f;
        [Min(0f)] public float throughSeconds = 0.25f;
        [Tooltip("Back at less than this before the door is shut: it opens again.")]
        [Min(0f)] public float back = 0.45f;
        [Tooltip("A loose thing in the door's way is pushed aside after this long (seconds).")]
        [Min(0f)] public float debrisSeconds = 0.4f;

        [Header("After the door")]
        [Tooltip("Things of the room behind that are taken away each frame.")]
        [Min(1)] public int cleanPerFrame = 3;
        [Min(0.1f)] public float lightSeconds = 0.45f;
        [Tooltip("The next room's light begins at this share of its own, and comes up from there.")]
        [Range(0f, 1f)] public float sleepLight = 0.15f;
        [Tooltip("The hat table is up after this long, its hats are on it after that (seconds). The old road: 6 and 7.5.")]
        [Min(0.2f)] public float tableSeconds = 1.2f;
        [Min(0.2f)] public float hatsSeconds = 1.5f;

        [Header("Hats with full hands")]
        [Tooltip("A held thing has to touch the hat at least this fast (metres a second), and not have been at it already.")]
        [Min(0.1f)] public float tapSpeed = 0.45f;
        [Min(0.05f)] public float tapReach = 0.2f;

        [Header("Looks and sounds")]
        [Tooltip("The clover over the door (the Clover Coin): dark while it is locked, bright once the Piece is taken.")]
        public GameObject clover;
        [Tooltip("The frame round every castle door: the kit's own door frame, made to fit the opening (Set Up makes it).")]
        public Mesh doorFrame;
        public Color doorLight = new(1f, 0.82f, 0.55f);
        [Min(0f)] public float doorLightPower = 1.6f;
        [Tooltip("The green puff over the door when it's unlocked.")]
        [Min(0f)] public float puff = 0.08f;
        public AudioClip boltSound, openSound, closeSound, sealSound, knockSound;
        [Range(0f, 1f)] public float volume = 0.8f;

        [Header("Furniture")]
        public Rect[] storageKeepOut = { new(2.3f, 0.55f, 1.6f, 3f) };
        [Tooltip("The big furniture both hats bring: where it stands in the castle, clear of its doors. It comes with the hat; till then the room is empty.")]
        public Furniture[] bedroomShared = Array.Empty<Furniture>();
        [Tooltip("Floor (x, z, wide, deep) where the room puts nothing: before the doors.")]
        public Rect[] bedroomKeepOut = { new(-3.9f, -3.9f, 2.65f, 3f), new(0.6f, -3.9f, 3.3f, 2f), new(-1f, -3.9f, 1.6f, 1.1f) };

        [Serializable]
        public class Furniture
        {
            [Tooltip("The spawn point's name, and which of those with this name (0: the first).")]
            public string point;
            public int which;
            public Vector3 at;
            public float turn;
        }

        /// <summary>From the middle of the one door to the middle of the other (metres).</summary>
        public float HallLong => 0.7f + 3f * hallPieces;
        /// <summary>Where the Bedroom stands, seen from Storage.</summary>
        public Vector3 BedroomStands => bedroomAt + Vector3.right * HallLong;

        // ------------------------------------------------------------------------------------------------ reading it

        private static CastleSettings instance;
        private static bool looked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            looked = false;
            ThisPlay = null;
        }

        public static CastleSettings I
        {
            get
            {
                if (instance == null && !looked)
                {
                    looked = true;
                    instance = Resources.Load<CastleSettings>(ResourceName);
                }
                return instance;
            }
        }

        /// <summary>For developers only: never in a build a player gets.</summary>
        public static bool Allowed => I != null && (Application.isEditor || Debug.isDebugBuild) && Game.Adventure.AdventureSettings.On;

        /// <summary>For this Play only, whatever the switch says: Try It Now and the tests. Null: the switch.</summary>
        public static bool? ThisPlay { get; set; }

        /// <summary>New runs go through the castle.</summary>
        public static bool On => Allowed && (ThisPlay ?? I.play == Play.Trial);
    }
}
