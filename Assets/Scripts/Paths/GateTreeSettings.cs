using System;
using UnityEngine;

namespace Game.Paths
{
    /// <summary>
    /// The three pine trees that stand in the gates' way on the rooftop, instead of the stone cubes (docs/429-Gate1-Winter-Range.md).
    /// Resources/Gate Trees.asset; Tools > 429 Game > Paths > Gate Trees makes it and switches it. Off, or without the asset:
    /// the stones are as they were. The price, the unlock and the circle are the Seed Lock's either way.
    /// </summary>
    public class GateTreeSettings : ScriptableObject
    {
        public const string ResourceName = "Gate Trees";

        /// <summary>One thing that hangs on a tree.</summary>
        [Serializable]
        public class Ornament
        {
            public GameObject look;
            [Tooltip("Its longest side (metres).")]
            [Min(0.02f)] public float size = 0.3f;
            [Tooltip("How high it hangs (metres).")]
            public float high = 1.4f;
            [Tooltip("Round the tree from its front (degrees; the front looks at the middle of the rooftop).")]
            public float round;
            [Tooltip("How far off the branches (metres; below 0: in among them).")]
            public float off = 0.03f;
            [Tooltip("Turned by X and Y first, then rolled by Z as seen from the front.")]
            public Vector3 turn;
            [Tooltip("Above 0: lit by this share of its own colours, so it shows in the dark (its material must glow already).")]
            [Min(0f)] public float glow;
            [Tooltip("Worn instead of its own material. Empty: its own.")]
            public Material wears;
        }

        [Serializable]
        public class Tree
        {
            [Range(1, 3)] public int gate = 1;
            [Tooltip("What hangs on it (Christmas only: any other time it's a plain evergreen).")]
            public Ornament[] ornaments = Array.Empty<Ornament>();
            [Tooltip("Its snow, ribbons, lights and star, made to the pine's shape (Christmas only).")]
            public Mesh trim;
            [Tooltip("What rings, giggles or knocks when it's hit.")]
            public AudioClip rattle;
            [Range(0f, 1f)] public float volume = 0.6f;
        }

        public bool on = true;
        [Header("The tree")]
        public GameObject pine;
        [Min(1f)] public float height = 5.6f;
        [Tooltip("How wide it is at the bottom (metres): the stone was 2.4, and it must fill the way like it.")]
        [Min(0.5f)] public float width = 3.8f;
        [Tooltip("How much of it stands in the floor (a share of its height): no trunk shows, its lowest leaves lie on the ground " +
                 "(user 2026-12-25). The model's lowest leaves start at 0.164.")]
        [Range(0f, 0.4f)] public float sunk = 0.172f;
        [Tooltip("How much bigger its ornaments are than their own sizes say (they hang a bit higher then, too).")]
        [Min(0.1f)] public float things = 1.35f;
        [Tooltip("How far it stands back from the stone's place (metres), so its leaves don't reach the candle in front.")]
        public float back = 0f;
        [Tooltip("The pine's own colours, faintly lit: nights are dark on the rooftop. Empty: the model's material.")]
        public Material pineMaterial;
        [Tooltip("The trims' two materials: the snow and ribbons, then the lights and the star.")]
        public Material[] trimMaterials = Array.Empty<Material>();
        public Tree[] trees = Array.Empty<Tree>();

        [Header("Hit")]
        [Tooltip("Snow (or dust) off its branches.")]
        public GameObject shakeEffect;
        [Min(0f)] public float shakeSize = 0.6f;
        public AudioClip[] shakeSounds = Array.Empty<AudioClip>();

        [Header("Paid: it folds away")]
        public GameObject[] foldEffects = Array.Empty<GameObject>();
        [Min(0f)] public float foldSize = 0.8f;
        public AudioClip foldSound;
        [Range(0f, 1f)] public float foldVolume = 0.8f;
        [Min(0.1f)] public float foldSeconds = 0.9f;

        [Header("The plaque")]
        [Tooltip("Where a missing seed comes from: item, words.")]
        public Hint[] hints = Array.Empty<Hint>();

        [Serializable]
        public class Hint
        {
            public Inventory.ItemDefinition item;
            public string words;
        }

        private static GateTreeSettings instance;
        private static bool looked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            looked = false;
        }

        public static GateTreeSettings I
        {
            get
            {
                if (instance != null || looked) return instance;
                looked = true;
                return instance = Resources.Load<GateTreeSettings>(ResourceName);
            }
        }

        public static bool On => I != null && I.on && I.pine != null;

        public Tree Of(int gate) => Array.Find(trees, t => t != null && t.gate == gate);
    }
}
