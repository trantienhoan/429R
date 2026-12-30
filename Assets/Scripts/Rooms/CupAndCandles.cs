using UnityEngine;

namespace Game.Rooms
{
    /// <summary>
    /// How the Knight's cup and candles behave (GPT's brief of 2026-12-30, plan/game/Cup-and-Candles): every switch is off until the
    /// owner has tried it, and each works by itself. The new looks are another matter: Tools > 429 Game > Items > Cup And Candles.
    /// </summary>
    public class CupAndCandles : ScriptableObject
    {
        public const string ResourceName = "Cup And Candles";

        [Header("The switches")]
        [Tooltip("A cup that hits something hard breaks at once (off: only after enough blows, as before).")]
        public bool cupBreaks;
        [Tooltip("A standing candle that fell over goes out: a puff and a few sparks. Shaking lights it again.")]
        public bool candlesGoOut;
        [Tooltip("A lantern on the wall swings when it's hit.")]
        public bool lanternsSwing;
        [Tooltip("A really hard blow knocks a lantern off its hook, once. Its hook stays on the wall. (It needs the swinging.)")]
        public bool lanternsFall;
        [Tooltip("While the tree is fought for: a thrown snowball that flies through a lit candle's flame melts into a drop of water, " +
                 "as in the warm bowls (The Last Garden).")]
        public bool candlesMelt;

        [Header("The cup")]
        [Tooltip("Metres per second straight into what it hits. Put down: under 1. Dropped from the table: about 3.5. Thrown: 5 and more.")]
        [Min(1f)] public float cupBreakSpeed = 4.2f;

        [Header("Standing candles")]
        [Tooltip("Leaning this far (degrees) it has fallen over. On its side one leans only 37 to 39: it lies on its foot and its saucer.")]
        [Range(15f, 90f)] public float lean = 30f;
        [Min(0f)] public float leanSeconds = 0.25f;
        [Range(0, 4)] public int leanSparks = 3;
        public GameObject puff;

        [Header("The lantern")]
        [Range(2f, 25f)] public float swingMost = 15f;
        [Tooltip("Swings a second, and how soon it's still again (seconds).")]
        [Min(0.2f)] public float swingEvery = 0.95f;
        [Min(0.2f)] public float swingSeconds = 1.6f;
        [Tooltip("A blow this fast (metres per second) knocks it down.")]
        [Min(2f)] public float fallSpeed = 7f;

        [Header("Melting")]
        [Tooltip("How near the flame a snowball must pass (metres).")]
        [Min(0.05f)] public float meltNear = 0.2f;

        private static CupAndCandles shared;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => shared = null;

        public static CupAndCandles I
        {
            get
            {
                if (shared == null) shared = Resources.Load<CupAndCandles>(ResourceName);
                return shared;
            }
        }

        public static bool CupsBreak => I != null && I.cupBreaks;
        public static bool CandlesGoOut => I != null && I.candlesGoOut;
        public static bool LanternsSwing => I != null && I.lanternsSwing;
        public static bool LanternsFall => I != null && I.lanternsSwing && I.lanternsFall;
        public static bool CandlesMelt => I != null && I.candlesMelt;
    }
}
