using System;
using UnityEngine;

namespace Game.Runner
{
    /// <summary>
    /// The back road's Christmas roadside (user 2026-12-09: "add the bulbs, candy canes and trees too", road mock-up
    /// ideas 6 and 7): a snow field each side, coloured bulbs along both edges, candy canes, pines, a small Christmas
    /// tree and gifts. Each Piece is one 12 m road piece's roadside (both sides) baked into ONE mesh, a submesh per
    /// material (about 5 draw calls a piece, no new objects while running); the road picks one at random for every
    /// piece it makes.
    /// Baked by Tools > 429 Game > Theme > Christmas Setup > 21 Back Road Roadside from the numbers below (change them,
    /// then run it again). Back Road Look's Roadside points here at Christmas only (a theme row; empty on Halloween).
    /// </summary>
    [CreateAssetMenu(menuName = "429 Game/Back Road Side", fileName = "Back Road Side")]
    public class BackRoadSide : ScriptableObject
    {
        [Serializable]
        public class Piece
        {
            public Mesh mesh;
            public Material[] materials;
            [Tooltip("For the report: triangles in this piece.")]
            public int triangles;
        }

        [Tooltip("Baked pieces (the menu writes these).")]
        public Piece[] pieces = Array.Empty<Piece>();

        [Header("Bake numbers (run the menu again after a change)")]
        [Tooltip("How many different roadside pieces to bake.")]
        [Range(1, 6)] public int variants = 3;
        [Tooltip("Random seed for the layouts.")]
        public int seed = 7;
        [Tooltip("The snow field reaches this far out from the road's edge, each side (m). 0 = none.")]
        public float fieldWidth = 16f;
        [Tooltip("Coloured bulbs along both edges, this far apart (m). 0 = none.")]
        public float bulbSpacing = 0.75f;
        public Color[] bulbColours =
        {
            new(1f, 0.15f, 0.12f, 1f), new(0.2f, 1f, 0.3f, 1f), new(1f, 0.8f, 0.2f, 1f), new(0.3f, 0.6f, 1f, 1f),
        };
        public float bulbSize = 0.14f;
        public float bulbHaloSize = 0.45f;
        [Range(0f, 1f)] public float bulbHaloAlpha = 0.5f;
        [Tooltip("Candy canes a piece (they take turns, left and right, every 12 / this m).")]
        [Range(0, 4)] public int canes = 2;
        public float caneHeight = 1.3f;
        [Tooltip("Pines each side a piece: near the road, and further out.")]
        [Range(0, 4)] public int nearPines = 2;
        [Range(0, 4)] public int farPines = 1;
        public Vector2 nearPineHeight = new(3.5f, 6f);
        public Vector2 farPineHeight = new(5f, 8f);
        [Tooltip("Small Christmas trees and gift piles a piece (one side or the other).")]
        [Range(0, 2)] public int smallTrees = 1;
        public float smallTreeHeight = 1.4f;
        [Range(0, 2)] public int giftPiles = 1;
        public float giftHeight = 0.6f;

        [Header("What it's made of")]
        public GameObject caneModel;
        public GameObject[] pineModels;
        public GameObject smallTreeModel;
        public GameObject giftModel;
        public Material fieldMaterial;
        public Material bulbMaterial;

        public int Count => pieces != null ? pieces.Length : 0;
    }
}
