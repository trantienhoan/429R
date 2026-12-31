using System;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// The palm power's colours (Resources/Palm Colours; made and filled by Tools > 429 Game > Player > Set Up Palm Colours).
    /// Untick On and the beam, the palm light and the seed flash have their old green, white and gold again.
    /// </summary>
    [CreateAssetMenu(menuName = "429 Game/Player/Palm Colours", fileName = "Palm Colours")]
    public class PalmColourSettings : ScriptableObject
    {
        [Serializable]
        public struct Row
        {
            [Tooltip("The candy's number (Candy_N).")]
            public int candy;
            public string colourName;
            [Tooltip("Copied from Data/Inventory/Candy_Colours by the menu.")]
            public Color colour;
            [Tooltip("The palms' own shade of it, as it glows (user, 2026-12-31: red, coral and orange looked alike). Its alpha 0: " +
                     "made from the candy's colour (Deeper). The candy itself never changes.")]
            public Color palm;
        }

        [Tooltip("The palm power wears the colour of the sweet eaten most this run. Off: the old green.")]
        public bool on = true;
        [Tooltip("The rows' own Palm shades. Off: every shade made from the candy's colour, as on 30 December.")]
        public bool ownShades = true;
        [Tooltip("One row per candy in the game.")]
        public Row[] rows = Array.Empty<Row>();
        [Tooltip("No sweet eaten yet.")]
        public Color plain = new Color(0.86f, 0.88f, 0.92f);
        [Tooltip("A light washes a colour out: above 1 it's made this much deeper first, so orange, coral and red stay apart.")]
        [Range(1f, 3f)] public float deeper = 1.6f;
        [Tooltip("How much of the colour is in the white-hot middle.")]
        [Range(0f, 0.5f)] public float inTheMiddle = 0.08f;
        [Tooltip("How much lighter the second colour is (the thin spirals, the seed pieces' rings).")]
        [Range(0f, 1f)] public float lighter = 0.2f;
        [Tooltip("Seconds from one colour to the next.")]
        [Range(0.05f, 1f)] public float fade = 0.22f;
        [Tooltip("The sparks where the beam hits (Palm_Beam_Hit); empty: the Fairy's green ones.")]
        public GameObject splash;

        [Header("White against snow: a faint grey edge")]
        public Material edgeLine;
        public Material edgeSoft;
        public Color edge = new Color(0.3f, 0.33f, 0.4f);
        [Range(0f, 1f)] public float edgeStrength = 0.5f;

        private static PalmColourSettings instance;

        /// <summary>The asset, or null before the menu has made it.</summary>
        public static PalmColourSettings Instance => instance != null ? instance : instance = Resources.Load<PalmColourSettings>("Palm Colours");

        /// <summary>The colour of this candy; Own: it's the palms' own shade already, not to be made deeper.</summary>
        public bool TryGet(int candy, out Color colour, out bool own)
        {
            own = false;
            foreach (var row in rows)
            {
                if (row.candy != candy) continue;
                own = ownShades && row.palm.a > 0f;
                colour = own ? row.palm : row.colour;
                return true;
            }
            colour = plain;
            return false;
        }
    }
}
