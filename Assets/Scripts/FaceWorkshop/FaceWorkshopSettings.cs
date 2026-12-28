using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.FaceWorkshop
{
    /// <summary>
    /// Every number and asset of the Face Workshop (docs/429-Face-Workshop.md): Assets/Resources/Face Workshop/Face Workshop
    /// Settings.asset, made and refreshed by Tools > 429 Game > Face Workshop > Set Up Or Refresh (what you change here stays).
    /// </summary>
    [CreateAssetMenu(menuName = "429 Game/Face Workshop Settings", fileName = "Face Workshop Settings")]
    public class FaceWorkshopSettings : ScriptableObject
    {
        public const string ResourceName = "Face Workshop/Face Workshop Settings";

        public enum Availability { Off, EditorOnly, Everyone }

        /// <summary>One head shape: its whole-face mesh, and the game's own face meshes on the same shape.</summary>
        [Serializable]
        public class Shape
        {
            public string name = "";
            [Tooltip("The same curved patch with the whole picture on it (Face Workshop > Set Up bakes it).")]
            public Mesh full;
            [Tooltip("The game's own faces on this shape (Snow_Face_Patches): the ones it can stand in for.")]
            public Mesh[] stock = Array.Empty<Mesh>();
            [Tooltip("Which way the picture's right and up go on the mesh (its own space).")]
            public Vector3 right = Vector3.right, up = Vector3.up;
        }

        [Serializable]
        public class Sticker
        {
            public string name = "";
            public Texture2D picture;
            [Tooltip("Where its middle starts (0 to 1 of the face) and how wide it is (of the face).")]
            public Vector2 at = new(0.5f, 0.5f);
            [Range(0.02f, 1f)] public float width = 0.3f;
            [Tooltip("Two of them, the second a mirror image, this far apart (of the face; 0 = only one).")]
            [Range(0f, 0.9f)] public float apart;
        }

        [Header("Where and when")]
        [Tooltip("Who gets the painting booth on the start rooftop. Off = it isn't in the game at all, and every snowball keeps the game's own faces.")]
        public Availability availability = Availability.EditorOnly;
        [Tooltip("GAMESTAGES states in which the start rooftop is quiet: only then the booth stands there.")]
        public string[] idleStates = { "Stage 1 - The Start" };
        [Tooltip("Where the booth's board stands on the start rooftop (the player stands in front of it), and which way the player looks at it (degrees). The fight is on the same spot.")]
        public Vector3 boothAt = new(2.6f, 0f, -11.5f);
        public float boothYaw = 90f;
        [Min(0f)] public float idleSeconds = 1.5f;
        [Tooltip("Nearer than this to the board, in metres, the player is at the booth: the lights and the pens wake up.")]
        [Min(0.5f)] public float nearBooth = 2.2f;
        public GameObject booth;

        [Header("Drawing")]
        public Color[] inks =
        {
            new(0.07f, 0.06f, 0.09f), new(1f, 1f, 1f), new(0.93f, 0.13f, 0.15f), new(1f, 0.47f, 0.1f), new(1f, 0.83f, 0.12f), new(0.36f, 0.78f, 0.25f),
            new(0.05f, 0.5f, 0.36f), new(0.16f, 0.66f, 0.96f), new(0.13f, 0.27f, 0.83f), new(0.56f, 0.24f, 0.84f), new(1f, 0.45f, 0.68f), new(0.5f, 0.29f, 0.15f),
        };
        [Tooltip("The three pens' widths, in pixels of the 512 pixel face.")]
        public float[] brushes = { 6f, 16f, 32f };
        [Tooltip("The eraser rubs this many times as wide as the pen.")]
        [Range(1f, 4f)] public float eraserTimes = 1.6f;
        [Range(1, 30)] public int undoSteps = 12;
        [Tooltip("A pen's tip this near the board draws, in metres (in front of it, and pushed through it).")]
        public Vector2 contact = new(0.012f, 0.07f);
        [Tooltip("The ray draws with the trigger pulled this far, and stops when it's let go to this.")]
        public Vector2 trigger = new(0.6f, 0.35f);
        [Tooltip("How much a shaky ray is smoothed (0 = not at all).")]
        [Range(0f, 0.95f)] public float raySmoothing = 0.6f;
        [Tooltip("The board's middle is this far under the player's eyes, between these heights, in metres.")]
        public float boardUnderEyes = 0.22f;
        public Vector2 boardHeights = new(0.82f, 1.55f);

        [Header("The heads")]
        [Tooltip("The snowballs' own face material: drawn faces wear a copy of it.")]
        public Material stockMaterial;
        public Shape[] shapes = Array.Empty<Shape>();

        [Header("Faces in the game (off until the player switches them on in the gallery)")]
        [Tooltip("Mixed: this share of the snowballs wears a drawn face.")]
        [Range(0f, 1f)] public float mixedShare = 0.5f;
        [Tooltip("At most this many different drawings at once in the game (about 1.4 MB of texture memory each).")]
        [Range(1, 16)] public int mostFaces = 16;

        [Header("The fight")]
        [Tooltip("The campaign's snowman (used while the Christmas theme is on: its tuning is always the newest).")]
        public Bonus.PumpkinBoxer boxer;
        [Tooltip("The same one, but a snowman also while the game is on Halloween (made by Set Up; a variant, so it follows the campaign's tuning).")]
        public Bonus.PumpkinBoxer boxerAnyTheme;
        [Tooltip("The round's clock, in seconds (user 2026-12-27: 28 was over before it was felt).")]
        [Min(5f)] public float roundSeconds = 90f;
        [Tooltip("This many knockdowns = K.O. (0 = only the clock). After each he comes back quicker and trickier.")]
        [Min(0)] public int koKnockdowns = 3;
        [Tooltip("Times the punches it takes to knock him down, on top of what Easy, Hard and Expert already add (1 = as in the sparring rounds).")]
        [Range(0.5f, 4f)] public float tougher = 1.7f;
        [Tooltip("His punches that land take health, this many times the living room sparring's (0 = none). Never below 1, and " +
                 "it all comes back after the fight.")]
        [Range(0f, 2f)] public float punchesHurt = 1f;
        [Tooltip("The bell rings by itself after this long.")]
        [Min(1f)] public float startAfter = 8f;
        [Tooltip("Small, Normal, Big: times the size he'd have for this player.")]
        public Vector3 sizes = new(0.9f, 1f, 1.1f);
        [Tooltip("He stacks up this far from the player, in metres.")]
        [Min(1f)] public float comeAt = 1.6f;
        [Tooltip("Walked this far from the ring's middle, the fight is over.")]
        [Min(2f)] public float leaveAt = 4.5f;
        [Tooltip("The results wait this long for a choice, then the booth comes back.")]
        [Min(5f)] public float resultSeconds = 60f;
        [Tooltip("A warm lamp over the ring, without shadows (0 = none).")]
        [Range(0f, 6f)] public float fightLight = 2f;
        [Tooltip("His name and the clock float this far above his head, in metres.")]
        [Range(0f, 1f)] public float boardAbove = 0.34f;
        public GameObject ring;
        public GameObject puff;
        [Min(0f)] public float puffSize = 1f;
        public AudioClip[] music = Array.Empty<AudioClip>();
        [Range(0f, 1f)] public float musicVolume = 0.5f;
        public AudioClip bell, endBell, tick, rise;
        [Range(0f, 1f)] public float bellVolume = 1f;
        public TMPro.TMP_FontAsset font;

        [Header("The face reacts to punches")]
        public bool reactions = true;
        [Tooltip("How long an ordinary punch squashes the drawing, in seconds (light, heavy).")]
        public Vector2 hitSeconds = new(0.1f, 0.18f);
        [Tooltip("How far it's pushed and squashed at most (of the face).")]
        [Range(0f, 0.2f)] public float push = 0.075f;
        [Range(0f, 0.5f)] public float squash = 0.24f;
        [Tooltip("Knocked out, the face slips down by this (of the face) and turns by this (degrees).")]
        [Range(0f, 0.3f)] public float slip = 0.15f;
        [Range(0f, 40f)] public float slipTurn = 13f;
        [Tooltip("How much it wobbles, trembles and droops between punches (0 = still).")]
        [Range(0f, 2f)] public float acting = 1f;

        [Header("Photos (from the gallery's Import folder)")]
        [Min(0.1f)] public float mostMegabytes = 5f;
        [Min(256)] public int mostSide = 4096;
        [Min(65536)] public int mostPixels = 4194304;

        [Header("Stickers")]
        public Sticker[] stickers = Array.Empty<Sticker>();

        [Header("Sounds")]
        public AudioClip press;
        public AudioClip saved, wrong, pick, stamp;
        [Range(0f, 1f)] public float volume = 0.6f;

        private Dictionary<Mesh, Shape> byStock;
        private static FaceWorkshopSettings instance;

        public static FaceWorkshopSettings Instance
        {
            get
            {
                if (instance != null) return instance;
                instance = Resources.Load<FaceWorkshopSettings>(ResourceName);
                if (instance == null)
                {
                    instance = CreateInstance<FaceWorkshopSettings>();
                    instance.availability = Availability.Off;
                    instance.hideFlags = HideFlags.HideAndDontSave;
                }
                return instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;

        public bool InThisBuild => availability == Availability.Everyone || (availability == Availability.EditorOnly && Application.isEditor);

        /// <summary>The shape one of the game's own face meshes is on (null: not a face that can be drawn on).</summary>
        public Shape ShapeOf(Mesh stock)
        {
            if (stock == null) return null;
            if (byStock == null)
            {
                byStock = new Dictionary<Mesh, Shape>();
                foreach (var s in shapes)
                {
                    if (s?.full == null) continue;
                    byStock[s.full] = s;
                    foreach (var m in s.stock) if (m != null) byStock[m] = s;
                }
            }
            return byStock.TryGetValue(stock, out var found) ? found : null;
        }

        private void OnEnable() => byStock = null;
        private void OnValidate() => byStock = null;

        /// <summary>The snowman to fight: always one with a snow head, whatever the theme.</summary>
        public Bonus.PumpkinBoxer Boxer => boxerAnyTheme == null || (boxer != null && Themes.ThemeState.Is(Themes.ThemeState.Christmas)) ? boxer : boxerAnyTheme;
    }
}
