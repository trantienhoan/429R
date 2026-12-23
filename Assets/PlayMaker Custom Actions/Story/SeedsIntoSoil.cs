using Game;
using Game.Story;

namespace HutongGames.PlayMaker.Actions
{
    [ActionCategory("Story")]
    [Tooltip("The story's seed pieces go into the dirt: one green glowing piece for each seed taken this run (each true " +
             "GAMESTAGES bool in Pieces) pops out in front of the player, flies to above this spot, they join into one and " +
             "it dives in with a puff, over Seconds. Finishes at once: the state's own Wait still times what comes next " +
             "(on the rooftop's Pumpkin_Tree_Pos, the tree).")]
    public class SeedsIntoSoil : FsmStateAction
    {
        [RequiredField]
        [Tooltip("The spot the seed dives into (the dirt).")]
        public FsmOwnerDefault gameObject;

        [RequiredField]
        [Tooltip("What a piece looks like: a seed prefab. It only shows (its FSM never starts).")]
        public FsmGameObject piece;

        [Tooltip("The smoke puff where the joined seed goes in.")]
        public FsmGameObject puff;

        [Tooltip("GAMESTAGES bools: one piece for each that is true (the seeds taken this run).")]
        public FsmString[] pieces;

        [Tooltip("At least this many pieces, even if no seed was taken.")]
        public FsmInt atLeast;

        [Tooltip("Seconds for the whole flight, join and dive.")]
        public FsmFloat seconds;

        /// <summary>
        /// The seed pieces a gate gave this run, shown instead of the bools' count (user 2026-12-07: the Boxing Gate's
        /// Super Man drops 4 / 6 / 9 by the level picked, and "pieces of the seed will join and summon the tree, like in
        /// the main game"). 0 = none: the bools count, as before. Set by the gate, used up by the next flight, and
        /// cleared when a new run starts (the gate's Boxing Gate does that).
        /// </summary>
        public static int GatePieces;

        /// <summary>
        /// Extra seed pieces a gate's special stage won this run, added on top of the count (user 2026-12-10: gate 1's
        /// Shooting Slimes 3 or 6, gate 2's Daruma bridge 3, gate 3's bowling 1 a round won). Used up by the next flight
        /// and cleared when a new run starts.
        /// </summary>
        public static int BonusPieces { get; private set; }

        /// <summary>A special stage won this many more pieces (they join the others in the tree's flight).</summary>
        public static void AddBonusPieces(int count, string why)
        {
            if (Game.Bonus.Practice.Refuse("seed pieces")) return;
            if (count <= 0) return;
            BonusPieces += count;
            UnityEngine.Debug.Log($"[Seed Pieces] +{count} from {why}: {BonusPieces} extra this run.");
        }

        /// <summary>Both counts as they were at a checkpoint (Run Seed Pieces: a game over goes back to it).</summary>
        public static void SetPieces(int gate, int bonus)
        {
            GatePieces = UnityEngine.Mathf.Max(0, gate);
            BonusPieces = UnityEngine.Mathf.Max(0, bonus);
        }

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            GatePieces = 0;
            BonusPieces = 0;
            Game.Saving.Checkpoints.RunStarted -= ForgetBonus;
            Game.Saving.Checkpoints.RunStarted += ForgetBonus;
        }

        private static void ForgetBonus() => BonusPieces = 0;

        /// <summary>
        /// The pieces the tree will grow from when this many of the bools are true: a gate's own number instead of them, and a
        /// special stage's on top. Only looks: the flight uses them up.
        /// </summary>
        public static int Total(int flags) => (GatePieces > 0 ? GatePieces : flags) + BonusPieces;

        public override void Reset()
        {
            gameObject = null;
            piece = null;
            puff = null;
            pieces = new FsmString[] { "Bracer_Gear", "Shield_Gear", "Head_Gear", "Chest_Gear", "Boots_Gear" };
            atLeast = 1;
            seconds = 2.75f;
        }

        public override void OnEnter()
        {
            var spot = Fsm.GetOwnerDefaultTarget(gameObject);
            if (spot != null)
            {
                int count = 0;
                if (pieces != null)
                    foreach (var flag in pieces)
                        if (flag != null && GameStages.GetBool(flag.Value)) count++;
                // (A gate that gave its own number of pieces: that many, once.)
                if (GatePieces > 0)
                {
                    count = GatePieces;
                    GatePieces = 0;
                }
                // (Pieces a gate's special stage won: on top, once.)
                count += BonusPieces;
                BonusPieces = 0;
                if (count < atLeast.Value) count = atLeast.Value;
                StorySeedsFlight.Play(spot.transform.position, piece.Value, puff.Value, count, seconds.Value);
            }
            Finish();
        }
    }
}
