using System.Collections.Generic;
using UnityEngine;

namespace Game.PlayGround
{
    /// <summary>
    /// Trees and boulders far out in gate 1's junkyard (user, 2026-11-27: "use the tree and boulder from snake ball field to
    /// add randomly a far in the field, make the field less empty"): Ball Valley's kit trees (the twisted tree, the
    /// orange tree) and its mossy boulder. Goes on the PlayGround's root (Play_Ground_Z), next to Junkyard Yard. Each time
    /// the PlayGround comes out it puts Tree Count trees and Boulder Count boulders at random spots in a ring round the
    /// yard's middle (Ring metres out), Spacing apart, each turned and sized at random. They're solid on the Wall layer:
    /// the player bumps into them and slimes walk round them (the enemies' NavMesh is cut round them). Junk mountains
    /// keep clear of them (Spots). They go with the PlayGround.
    /// </summary>
    [DisallowMultipleComponent]
    public class JunkyardScenery : MonoBehaviour
    {
        [Tooltip("Trees, one picked at random each time (Ball Valley's BallValley_Kit_Tree_Twisted, _Tree_Jelly).")]
        public GameObject[] trees = System.Array.Empty<GameObject>();
        [Tooltip("Boulders (Ball Valley's BallValley_Kit_Boulder_Mossy).")]
        public GameObject[] boulders = System.Array.Empty<GameObject>();
        [Tooltip("How many of each (random between).")]
        public Vector2Int treeCount = new(9, 12);
        public Vector2Int boulderCount = new(7, 10);
        [Tooltip("Where they go: this far from the yard's middle (metres, between)...")]
        public Vector2 ring = new(9f, 29f);
        [Tooltip("...the closer to the cauldron, the fewer (user, 2026-11-27): 1 = as many near as far, 3 = most of them far " +
                 "out, only now and then one nearer.")]
        [Range(1f, 5f)] public float outward = 3f;
        [Tooltip("At least this far apart (metres).")]
        [Min(0f)] public float spacing = 4.5f;
        [Tooltip("Their size, times the kit's (random between).")]
        public Vector2 treeScale = new(0.9f, 1.4f);
        public Vector2 boulderScale = new(0.7f, 1.4f);
        [Tooltip("A tree's trunk (solid): radius and height in metres at size 1.")]
        [Min(0.05f)] public float trunkRadius = 0.35f;
        [Min(0.5f)] public float trunkHeight = 3f;

        /// <summary>Where the trees and boulders stand now (world), for the junk mountains to keep clear of.</summary>
        public static readonly List<Vector3> Spots = new();

        private readonly List<GameObject> made = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Spots.Clear();

        private void OnEnable()
        {
            Scatter();
        }

        private void OnDisable()
        {
            foreach (var thing in made) if (thing != null) Destroy(thing);
            made.Clear();
            Spots.Clear();
        }

        private void Scatter()
        {
            Spots.Clear();
            var yard = GetComponent<JunkyardYard>();
            var middle = yard != null && yard.enabled ? transform.TransformPoint(yard.middleSpot) : transform.position;
            float half = yard != null ? yard.halfSize - 1.5f : ring.y;
            int wall = LayerMask.NameToLayer("Wall");
            int t = Random.Range(Mathf.Max(0, treeCount.x), Mathf.Max(treeCount.x, treeCount.y) + 1);
            int b = Random.Range(Mathf.Max(0, boulderCount.x), Mathf.Max(boulderCount.x, boulderCount.y) + 1);
            for (int i = 0; i < t + b; i++)
            {
                bool tree = i < t;
                var pool = tree ? trees : boulders;
                if (pool == null || pool.Length == 0) continue;
                var prefab = pool[Random.Range(0, pool.Length)];
                if (prefab == null || !Spot(middle, half, out var at)) continue;
                var scale = tree ? Random.Range(treeScale.x, Mathf.Max(treeScale.x, treeScale.y))
                                 : Random.Range(boulderScale.x, Mathf.Max(boulderScale.x, boulderScale.y));
                var thing = Instantiate(prefab, at, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), transform);
                // Its size in the world (the PlayGround's root is scaled).
                var parent = transform.lossyScale;
                thing.transform.localScale = new Vector3(scale / Mathf.Max(0.0001f, parent.x), scale / Mathf.Max(0.0001f, parent.y),
                    scale / Mathf.Max(0.0001f, parent.z));
                MakeSolid(thing, tree, wall);
                made.Add(thing);
                Spots.Add(at);
            }
        }

        // A spot in the ring, inside the yard, Spacing from the others.
        private bool Spot(Vector3 middle, float half, out Vector3 at)
        {
            for (int k = 0; k < 30; k++)
            {
                var way = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
                // Most of them far out (Outward), fewer and fewer towards the cauldron.
                float share = Mathf.Pow(Random.value, 1f / Mathf.Max(1f, outward));
                var p = middle + way * Mathf.Lerp(ring.x, Mathf.Max(ring.x, ring.y), share);
                if (Mathf.Abs(p.x - middle.x) > half || Mathf.Abs(p.z - middle.z) > half) continue;
                bool clear = true;
                foreach (var other in Spots)
                {
                    float dx = p.x - other.x, dz = p.z - other.z;
                    if (dx * dx + dz * dz < spacing * spacing)
                    {
                        clear = false;
                        break;
                    }
                }
                if (!clear) continue;
                at = new Vector3(p.x, middle.y, p.z);
                return true;
            }
            at = default;
            return false;
        }

        // A tree's trunk, or a boulder's whole shape, solid on the Wall layer (the kit pieces are looks only).
        private void MakeSolid(GameObject thing, bool tree, int wall)
        {
            if (wall >= 0) thing.layer = wall;
            if (tree)
            {
                // In its own space: the trunk grows with the tree.
                var trunk = thing.AddComponent<CapsuleCollider>();
                trunk.direction = 1;
                trunk.radius = trunkRadius;
                trunk.height = trunkHeight;
                trunk.center = new Vector3(0f, trunkHeight * 0.5f, 0f);
                return;
            }
            var box = thing.AddComponent<BoxCollider>();
            var shape = thing.GetComponentInChildren<MeshFilter>();
            if (shape != null && shape.sharedMesh != null && shape.transform == thing.transform)
            {
                var bounds = shape.sharedMesh.bounds;
                box.center = bounds.center;
                box.size = bounds.size * 0.9f;
            }
            else
            {
                // A child holds the mesh: the box from the looks' world bounds, in its own space.
                var renderers = thing.GetComponentsInChildren<Renderer>();
                if (renderers.Length == 0) return;
                var world = renderers[0].bounds;
                foreach (var look in renderers) world.Encapsulate(look.bounds);
                box.center = thing.transform.InverseTransformPoint(world.center);
                var size = thing.transform.InverseTransformVector(world.size);
                box.size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z)) * 0.9f;
            }
        }
    }
}
