using System;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// A cockroach's back breaks open and it lives on its wings from then on (user, 2026-12-30,
    /// plan/game/429-Roach-Wings-and-Candy-Power.md): the player's hit on its back, two hits anywhere, or one heavy one
    /// cracks both lids off. It springs aside, and after that it only hops and flutters: never another step. Its health,
    /// bite and loot stay what they were. Only for roaches with a role in the later rooms (Adventure Roaches), one switch a
    /// role; the giant and the special ones (mini bosses, rare, chaos) are off. On off: every roach as it was.
    /// Lives in Resources as "Roach Wings"; Tools > 429 Game > Enemies > Set Up Roach Wings makes it and its meshes.
    /// </summary>
    [CreateAssetMenu(menuName = "429 Game/Enemies/Roach Wings", fileName = "Roach Wings")]
    public class RoachWingSettings : ScriptableObject
    {
        public const string ResourceName = "Roach Wings";

        /// <summary>One roach model: with its lids, without them, and the pieces the lids break into.</summary>
        [Serializable]
        public class Look
        {
            public Mesh whole, bare;
            [Tooltip("Which of the renderer's materials the lids wear.")]
            public int material;
            public Piece[] pieces = Array.Empty<Piece>();
        }

        [Serializable]
        public class Piece
        {
            public Mesh mesh;
            [Tooltip("The bone it sits on, and where (in that bone's space).")]
            public string bone;
            public Vector3 at;
            [Tooltip("-1 the left lid, 1 the right one: which way it flies.")]
            public float side;
        }

        [Header("Switches (On off = the roaches as they were)")]
        public bool on = true;
        public bool small = true, normal = true, fat = true;
        [Tooltip("The giant one out of the Living Room's secret pumpkin. Not tried yet.")]
        public bool giant;
        [Tooltip("Mini bosses, rare and chaos ones with a role. Not tried yet.")]
        public bool special;

        [Header("What breaks it (the player's own hits that hurt; no ice, burns or knocks)")]
        [Tooltip("This many of the player's hits anywhere (a hand, a weapon, a thrown thing, a shot, the beam: 1 each)...")]
        [Min(1)] public int hits = 2;
        [Tooltip("...or one that takes this share of the health it started with...")]
        [Range(0.05f, 1f)] public float heavyShare = 0.25f;
        [Tooltip("...or one on its back: a box in the model's own space, at size 1 (drawn on a selected roach). Hits land on " +
                 "its round body, a little outside the shell, so it's bigger than the lids.")]
        public Vector3 backCentre = new(0f, 0.38f, -0.21f);
        public Vector3 backSize = new(0.6f, 0.38f, 0.46f);
        [Tooltip("What an explosion of the player's counts against one of those hits, in the number of hits and in the heavy " +
                 "one alike: 0.5 = four explosions, or one that takes half its health. 0 = explosions leave the shell alone, 1 = as before.")]
        [Range(0f, 1f)] public float blastShare = 0.5f;
        [Tooltip("...and a Chain Zap: 0.25 = eight zaps. 0 = zaps leave the shell alone, as before.")]
        [Range(0f, 1f)] public float zapShare = 0.25f;
        [Tooltip("The same fist, weapon or thing within this many seconds is still the same hit.")]
        [Min(0f)] public float sameStroke = 0.35f;

        [Header("The break")]
        public Vector2 recoil = new(0.25f, 0.35f);
        [Tooltip("Picked at random, and its loudness and pitch.")]
        public AudioClip[] crack = Array.Empty<AudioClip>();
        [Range(0f, 1f)] public float crackVolume = 0.6f;
        public Vector2 crackPitch = new(1.25f, 1.45f);
        [Tooltip("The pieces: seconds in the air, how fast outwards and up (m/s), and how many shells may be flying at once.")]
        public Vector2 pieceSeconds = new(0.45f, 0.7f);
        public Vector2 pieceOut = new(0.9f, 1.7f);
        public Vector2 pieceUp = new(1.5f, 2.4f);
        [Range(1, 16)] public int mostShells = 4;

        [Header("The wings")]
        [Min(0.05f)] public float openSeconds = 0.25f;
        [Tooltip("How much longer and wider than at rest.")]
        [Min(1f)] public float span = 1.4f;
        [Min(1f)] public float chord = 1.1f;
        [Tooltip("The bones, and how each is turned when it's open (from the alert animation).")]
        public string wingLeft = "wing.L", wingRight = "wing.R", lidLeft = "wing_lid.L", lidRight = "wing_lid.R";
        public Quaternion openLeft = Quaternion.identity, openRight = Quaternion.identity;
        [Tooltip("Beats a second and degrees to each side, in the air and on the floor.")]
        public Vector2 airBeat = new(13f, 36f);
        public Vector2 floorBeat = new(3f, 6f);
        public Vector2 tellBeat = new(17f, 13f);
        [Tooltip("The flying loop's pitch while it's in the air, lower than a bee's.")]
        [Range(0.3f, 1.5f)] public float flutterPitch = 0.7f;

        [Header("Getting away (no damage)")]
        public Vector2 flutter = new(0.8f, 1.4f);
        public Vector2 flutterSeconds = new(0.42f, 0.6f);
        public Vector2 settle = new(0.45f, 0.7f);

        [Header("Its dive")]
        [Tooltip("At least this long a warning, and never shorter than its bite's own.")]
        [Min(0.1f)] public float tell = 0.45f;
        public Vector2 dive = new(1.2f, 2.4f);
        public Vector2 diveSeconds = new(0.5f, 0.8f);
        [Tooltip("How high it goes, in metres; a fat one this share of it.")]
        public Vector2 apex = new(0.45f, 0.85f);
        [Range(0.2f, 1f)] public float fatApex = 0.6f;
        [Tooltip("The part of the dive its bite counts in.")]
        public Vector2 biteWindow = new(0.5f, 1f);
        public Vector2 recovery = new(0.65f, 0.95f);
        [Tooltip("At most this many winding up or diving at once.")]
        [Min(1)] public int divers = 2;

        [Header("Hops in between")]
        public Vector2 hop = new(0.9f, 1.5f);
        [Min(0.1f)] public float hopSpeed = 2.4f;
        public Vector2 hopApex = new(0.3f, 0.5f);
        [Tooltip("Its hops never land closer to the player than this (its dive does).")]
        [Min(0f)] public float clearOfPlayer = 0.9f;
        [Tooltip("Nor further round them than this from where they look, or than it is already.")]
        [Range(10f, 180f)] public float mostAngle = 80f;
        [Tooltip("Crouched, waiting for its turn.")]
        public Vector2 wait = new(0.4f, 0.9f);

        [Header("Its models (Set Up Roach Wings fills these)")]
        public Look[] looks = Array.Empty<Look>();

        private static RoachWingSettings instance;
        private static bool looked;

        /// <summary>The game's settings; null: no such asset, the roaches stay as they were.</summary>
        public static RoachWingSettings Instance
        {
            get
            {
                if (instance == null && !looked)
                {
                    looked = true;
                    instance = Resources.Load<RoachWingSettings>(ResourceName);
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

        public bool For(AdventureRoaches.Role role) => role switch
        {
            AdventureRoaches.Role.Small => small,
            AdventureRoaches.Role.Normal => normal,
            AdventureRoaches.Role.Fat => fat,
            _ => giant,
        };

        public Look LookOf(Mesh worn)
        {
            foreach (var look in looks)
            {
                if (look != null && look.whole != null && look.bare != null && look.whole == worn) return look;
            }
            return null;
        }
    }
}
