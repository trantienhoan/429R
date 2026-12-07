using UnityEngine;

namespace Game.Story
{
    /// <summary>
    /// The Pumpkin Tree grows stronger from more seed pieces (user 2026-12-03: "in the Tree summoning phase, the more seeds
    /// Player have, the more health that Tree has. Normally Player can only find 5 pieces of a seed, that make 100% health,
    /// so for each extra seed +20% more health for the Tree"; 2026-12-07, with the Boxing Gate's 4-piece pick: "-20% a
    /// missing piece"). On Pumpkin_Tree: when it grows right after the seed pieces went into the soil (StorySeedsFlight,
    /// within Fresh Seconds), its Health FSM's health becomes
    ///   health x (1 + Per Piece x (pieces - Normal Pieces)), never under Fewest Health of it;
    /// with 345: 4 pieces 276, 5 = 345 (its own), 6 = 414, 9 = 621. Whole numbers. No top limit.
    /// A tree grown anywhere else (no flight just before) keeps its health. Its leaves follow the pieces too (SeedTreeLeaves).
    /// Tools > 429 Game > Story > Pumpkin Tree: Health From Seed Pieces adds it.
    /// </summary>
    [DisallowMultipleComponent]
    public class SeedTreeHealth : MonoBehaviour
    {
        [Tooltip("Pieces that make the tree's own health (100%).")]
        [Min(1)]
        [SerializeField] private int normalPieces = 5;
        [Tooltip("Health added for each piece over Normal Pieces, and taken away for each piece under (0.2 = 20% of its own health).")]
        [Min(0f)]
        [SerializeField] private float perExtraPiece = 0.2f;
        [Tooltip("Never less health than this part of its own (0.2 = 20%), however few the pieces.")]
        [Range(0.05f, 1f)]
        [SerializeField] private float fewestHealth = 0.2f;
        [Tooltip("The flight counts only if it played this many seconds before the tree grew (the tree comes ~6 s after).")]
        [Min(1f)]
        [SerializeField] private float freshSeconds = 30f;

        /// <summary>For tests: the pieces counted and the health it got (-1: not changed).</summary>
        public int Pieces { get; private set; } = -1;
        public float GotHealth { get; private set; } = -1f;

        private int waitFrames = 1;

        /// <summary>The health for this many pieces when the tree's own health is Own.</summary>
        public float HealthFor(int pieces, float own) =>
            Mathf.Round(own * Mathf.Max(fewestHealth, 1f + perExtraPiece * (pieces - normalPieces)));

        // One frame after it is made, so the Health FSM has started (it may set its health as it starts).
        private void Update()
        {
            if (waitFrames-- > 0) return;
            enabled = false;
            int pieces = StorySeedsFlight.LastPieces;
            if (pieces < 0 || Time.time - StorySeedsFlight.LastPiecesAt > freshSeconds) return;
            Pieces = pieces;
            if (pieces == normalPieces) return;
            foreach (var fsm in GetComponents<PlayMakerFSM>())
            {
                if (fsm.FsmName != "Health") continue;
                var health = fsm.FsmVariables.FindFsmFloat("health");
                if (health == null || health.Value <= 0f) return;
                float was = health.Value;
                health.Value = HealthFor(pieces, was);
                GotHealth = health.Value;
                Debug.Log($"[Seed Tree Health] {pieces} seed pieces ({pieces - normalPieces:+0;-0} from {normalPieces}): the tree's health {was} -> {health.Value}.");
                return;
            }
        }
    }
}
