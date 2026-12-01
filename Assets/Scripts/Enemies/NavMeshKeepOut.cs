using UnityEngine;
using UnityEngine.AI;

namespace Game.Enemies
{
    /// <summary>
    /// Bugs can't walk into this (user 2026-12-01: "I want that Spiders can't walk inside the tree, can only attack it and
    /// not going inside it"). It cuts a round hole out of the enemies' NavMesh round its middle, so every walker (spiders,
    /// cockroaches, the pumpkin-butted bosses) paths round it, and a push or a fling (they move on the NavMesh) stops at
    /// the hole's edge. A bug that goes for it (Spider_Tree) stops at the edge and bites it from there.
    /// The hole sits on its own little object at its feet, not under it: the tree's Damage Jiggle squashes it on every
    /// bite, and Unity drops a carve while its obstacle changes size, so a hole on the tree itself was gone 6 times out of
    /// 10 in the test. Off or gone with it.
    /// Goes on the Pumpkin_Tree: Tools > 429 Game > Items > Pumpkin Tree: Keep Bugs Out.
    /// </summary>
    [DisallowMultipleComponent]
    public class NavMeshKeepOut : MonoBehaviour
    {
        [Tooltip("Radius of the round footprint cut out of the NavMesh, in metres round its middle. A walker's middle " +
                 "stays this far plus the NavMesh's agent radius (0.5 m) away: 1.2 = 1.7 m, just inside where Spider_Tree " +
                 "stops and bites (1.9 m). The Pumpkin_Tree's trunk is 0.7 m round, its roots 1.4 m (0.25 m up).")]
        [Min(0.1f)]
        [SerializeField] private float radius = 1.2f;
        [Tooltip("How high the cut-out reaches up from its feet, in metres (it only has to cover the floor).")]
        [Min(0.1f)]
        [SerializeField] private float height = 2.5f;

        private GameObject hole;

        /// <summary>
        /// How close to its middle (flat, metres) a walker of this NavMesh agent type can get: the radius plus the
        /// NavMesh's agent radius.
        /// </summary>
        public float Reach(int agentTypeID) => radius + NavMesh.GetSettingsByID(agentTypeID).agentRadius;

        private void OnEnable()
        {
            if (hole == null)
            {
                hole = new GameObject(name + " - Keep Out");
                var obstacle = hole.AddComponent<NavMeshObstacle>();
                obstacle.shape = NavMeshObstacleShape.Capsule;
                obstacle.radius = radius;
                obstacle.height = height;
                obstacle.center = new Vector3(0f, height * 0.5f, 0f);
                obstacle.carving = true;
                obstacle.carveOnlyStationary = true;
            }
            Place();
            hole.SetActive(true);
        }

        // It follows if it's moved (not for a jiggle: only where it stands counts).
        private void LateUpdate()
        {
            if (hole == null) return;
            var at = hole.transform.position;
            var here = transform.position;
            if ((at - here).sqrMagnitude > 0.0025f) Place();
        }

        private void Place()
        {
            hole.transform.SetPositionAndRotation(transform.position, Quaternion.identity);
        }

        private void OnDisable()
        {
            if (hole != null) hole.SetActive(false);
        }

        private void OnDestroy()
        {
            if (hole != null) Destroy(hole);
        }
    }
}
