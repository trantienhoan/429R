using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Rooms
{
    /// <summary>
    /// Spreads a room set's spawning over a few frames (smoothness pass, 2026-11-19). GAMESTAGES switches a set on
    /// (--Bedroom--, --MiniBedroom_Chaos-- and the like) and each spawn point in it makes its furniture the moment it is
    /// switched on, all in one frame: a 60-160 ms freeze in the editor test, at every room. So the set's simple spawn
    /// points (Points) are kept switched off in the scene, and this switches them on Per Frame at a time when the set
    /// comes on: the room fills in about a third of a second, under the smoke. Each point goes off again the frame after
    /// it has made its thing (only the thing stays), ready to make it again the next time the set comes on, as before.
    /// Don't remove this without switching its points back on (Tools > 429 Game > Performance > Restore Room Set Spawns),
    /// or the set makes nothing. Added by Tools > 429 Game > Performance > Spread Room Set Spawns.
    /// </summary>
    [DisallowMultipleComponent]
    public class StaggeredSpawn : MonoBehaviour
    {
        [Tooltip("Spawn points switched on Per Frame at a time when this set comes on. Kept switched off in the scene.")]
        [SerializeField] private GameObject[] points = System.Array.Empty<GameObject>();
        [Tooltip("Spawn points switched on each frame. Each makes one thing (about 1.5 ms in the editor).")]
        [Min(1)]
        [SerializeField] private int perFrame = 2;

        public IReadOnlyList<GameObject> Points => points;

        /// <summary>Set for one room: the points it says yes to stay empty this time (an Adventure room variant's).</summary>
        public static System.Func<GameObject, bool> Skip;

        /// <summary>The Connected Castle's own: points it leaves out as well (what stands there already, or in a doorway).</summary>
        public static System.Func<GameObject, bool> AlsoSkip;
        /// <summary>The Connected Castle's own: a place where a room puts nothing (its doorways).</summary>
        public static System.Func<Vector3, bool> KeepOut;

        /// <summary>
        /// Set for one room (an Adventure layout of its own): the lowest points first, so nothing falls to the floor before
        /// the table it stands on is there (a slow first frame: the chest came up inside its own fallen jar, 2026-12-28).
        /// </summary>
        public static bool LowFirst;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Skip = null;
            AlsoSkip = null;
            KeepOut = null;
            LowFirst = false;
        }

        /// <summary>It's still making its things.</summary>
        public bool Filling { get; private set; }

        private void OnEnable()
        {
            Filling = true;
            StartCoroutine(LetGo());
        }

        private IEnumerator LetGo()
        {
            var justOn = new List<(GameObject point, int children)>();
            int next = 0;
            var points = this.points;
            if (LowFirst)
            {
                points = (GameObject[])points.Clone();
                System.Array.Sort(points, (a, b) => Height(a).CompareTo(Height(b)));
            }
            while (next < points.Length || justOn.Count > 0)
            {
                // Last frame's points have made their things: off again, so they wait for the set next time too.
                foreach (var (point, children) in justOn)
                {
                    if (point != null && point.activeSelf && Done(point, children)) point.SetActive(false);
                }
                justOn.Clear();
                for (int n = 0; n < perFrame && next < points.Length; next++)
                {
                    var point = points[next];
                    if (point == null || point.activeSelf || (Skip != null && Skip(point)) || (AlsoSkip != null && AlsoSkip(point))) continue;
                    int children = point.transform.childCount;
                    point.SetActive(true);
                    justOn.Add((point, children));
                    n++;
                }
                yield return null;
            }
            Filling = false;
        }

        private static float Height(GameObject point) => point != null ? Mathf.Round(point.transform.position.y * 10f) : 0f;

        // Its FSMs have all finished (a last state, its actions done), and it made nothing under itself.
        private static bool Done(GameObject point, int childrenBefore)
        {
            if (point.transform.childCount != childrenBefore) return false;
            foreach (var fsm in point.GetComponents<PlayMakerFSM>())
            {
                if (fsm.Fsm == null || !fsm.Fsm.Finished) return false;
            }
            return true;
        }
    }
}
