using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Rooms
{
    /// <summary>
    /// The pictures the broken jigsaw pictures (Picture_Hang_N_Broken, Random Puzzle Picture) pick from at random, one
    /// list for the big frame (Picture_Hang_8, 2.75 x 1.55 m) and one for the small ones. Filled by Tools > 429 Game >
    /// Rooms > Set Up Random Puzzle Pictures from the pictures in Exports/Puzzle_Pictures/Big and /Small (user,
    /// 2026-12-03: "make them be random when in the game").
    /// </summary>
    [CreateAssetMenu(menuName = "429 Game/Rooms/Puzzle Pictures", fileName = "Puzzle Pictures")]
    public class PuzzlePicturePool : ScriptableObject
    {
        public enum Size
        {
            Small,
            Big,
        }

        [Serializable]
        public class Picture
        {
            [Tooltip("The picture as it's shown (the menu's copy, with a thin wood-brown edge for the pieces' sides).")]
            public Texture2D picture;
            [Tooltip("The same picture turned a quarter, for a frame whose painting lies sideways on its texture " +
                     "(Picture_Hang_8). Empty: that frame can't show this one.")]
            public Texture2D turned;
        }

        [SerializeField] private List<Picture> small = new();
        [SerializeField] private List<Picture> big = new();

        public IReadOnlyList<Picture> For(Size size) => size == Size.Big ? big : small;

#if UNITY_EDITOR
        public void Set(List<Picture> smallOnes, List<Picture> bigOnes)
        {
            small = smallOnes;
            big = bigOnes;
        }
#endif
    }
}
