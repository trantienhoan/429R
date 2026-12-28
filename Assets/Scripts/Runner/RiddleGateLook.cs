using UnityEngine;

namespace Game.Runner
{
    /// <summary>
    /// What the back road's riddle gates are made of (plan/game/429-Runner-Riddle-Gates.md, 2026-12-26). Filled by Tools > 429
    /// Game > Runner > Riddle Gates > Set Up from Models/Riddle_Gate (made by Tools/Art/Riddle_Gate); the numbers are in Back
    /// Road Pacing > Riddle Gates.
    /// </summary>
    [CreateAssetMenu(menuName = "429 Game/Riddle Gate Look", fileName = "Riddle Gate Look")]
    public class RiddleGateLook : ScriptableObject
    {
        [Header("Parts")]
        public Mesh wall;
        public Mesh posts, snow, leaf, low, top, frame, pointer;
        [Tooltip("The boards a right door bursts into, and where each has its middle (the last one is its shield).")]
        public Mesh[] planks;
        public Vector3[] plankAt;
        [Tooltip("The wall, on the Castle Doors' picture.")]
        public Material wood;
        [Tooltip("The numbers, signs and stars.")]
        public Material signs;
        [Header("Sounds")]
        public AudioClip right;
        [Range(0f, 1f)] public float rightVolume = 0.8f;
        public AudioClip wrong;
        [Range(0f, 1f)] public float wrongVolume = 0.8f;
        [Tooltip("A Fairy Shield or Candy Magnet won (five and ten right in a row).")]
        public AudioClip prize;
        [Range(0f, 1f)] public float prizeVolume = 0.8f;

        /// <summary>Everything there to build a wall from.</summary>
        public bool Whole => wall != null && posts != null && leaf != null && low != null && top != null && frame != null && pointer != null &&
                             planks != null && plankAt != null && planks.Length == plankAt.Length && wood != null && signs != null;
    }
}
