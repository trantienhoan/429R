using UnityEngine;

namespace Game.Rooms
{
    /// <summary>
    /// The final boss's arena border (user 2026-11-26: "some light or can just be some particle to light up the border
    /// of that area, when Player move out of that area, they will just fall by dropping at the Fall Edge"). When the
    /// boss comes the rooftop shrinks away and the fight is on Boss_Area's floor, which is invisible: only the 4 corner
    /// bonfires showed where it ends. This keeps its particle layers (embers, a faint glowing curtain) going, spread
    /// evenly along the floor's 4 edges (a box-edge shape would pile a third of them on the corners); a line renderer
    /// draws the glowing line on the ground and Fall Edge boxes start right at it.
    /// Built and sized by Tools > 429 Game > Enemies > Set Up Boss Arena Border, on the Boss_Area prefab.
    /// </summary>
    public class BossArenaBorder : MonoBehaviour
    {
        [System.Serializable]
        public class Layer
        {
            [Tooltip("A particle system with its own emission off (world space); this emits it along the border.")]
            public ParticleSystem system;
            [Tooltip("New particles a second, over the whole border.")]
            public float perSecond = 40f;
            [Tooltip("How high above the floor they start (metres).")]
            public float height = 0.05f;
        }

        [Tooltip("Half the floor's size along x and z (metres), measured from this object.")]
        public Vector2 halfSize = new Vector2(7.5f, 7.6f);
        [Tooltip("The floor's top, from this object (metres).")]
        public float floorY;
        public Layer[] layers = new Layer[0];

        [Header("The final boss's arena (user 2026-11-30: \"In the last special boss fight, make the area 2x time bigger\")")]
        [Tooltip("An arena made in one of Grow States (the final boss) is this many times as big round its middle: the " +
                 "floor, the border line and its particles, the fall edges, the corner fires, the Fairy's jar and the sky " +
                 "light's reach. The bonus stages' (the same Boss_Area) stays as built. 1 = never.")]
        [Min(1f)] public float bossGrowth = 2f;
        [Tooltip("GAMESTAGES states in which a new arena grows (Boss_Area made by -BOSS-).")]
        public string[] growStates = { "BOSS" };

        [Header("The bonus stages (user 2026-12-01: \"the light border of boss arena is bigger then the floor itself, I want that border to fit with the floor of each stage\")")]
        [Tooltip("Outside Grow States the arena fits itself to the floor it was made on (the room's: its teleport floor " +
                 "under the arena, at the arena's floor height): the border line and its particles, the fall edges, the " +
                 "corner fires and the arena's own invisible floor. Off: the arena stays as built (15 x 15 m).")]
        public bool fitToFloor = true;

        private float[] owed;
        private bool grown, fitted;

        /// <summary>It has grown for the final boss.</summary>
        public bool Grown => grown;

        /// <summary>It fitted itself to the floor of the stage (for tests).</summary>
        public bool Fitted => fitted;

        private void OnEnable()
        {
            owed = new float[layers.Length];
        }

        private void Start()
        {
            if (grown) return;
            if (bossGrowth > 1.001f && InGrowState()) Grow(bossGrowth);
            else if (fitToFloor) StartCoroutine(FitWhenPlaced());
        }

        // A frame later (the stage's other parts are placed by then): fitted to the floor under it, if there is one.
        private System.Collections.IEnumerator FitWhenPlaced()
        {
            yield return null;
            Physics.SyncTransforms();
            if (FloorUnder(out var min, out var max)) FitTo(min, max);
        }

        // The teleport floor (not the arena's own) under the arena: box-like colliders on the Teleport layer at least 2 m
        // across, whose top is within 0.3 m of the arena's floor and which reach under its middle; their outline in this
        // object's metres (x, z).
        private bool FloorUnder(out Vector2 min, out Vector2 max)
        {
            min = max = Vector2.zero;
            var root = transform.parent;
            var middle = transform.TransformPoint(new Vector3(0f, floorY, 0f));
            int mask = LayerMask.GetMask("Teleport");
            bool any = false;
            var reach = new Vector3(halfSize.x * 1.5f, 0.35f, halfSize.y * 1.5f);
            foreach (var c in Physics.OverlapBox(middle, reach, Quaternion.identity, mask, QueryTriggerInteraction.Ignore))
            {
                if (c == null || !c.enabled || (root != null && c.transform.IsChildOf(root))) continue;
                var b = c.bounds;
                if (Mathf.Abs(b.max.y - middle.y) > 0.3f || b.size.x < 2f || b.size.z < 2f) continue;
                var lo = transform.InverseTransformPoint(b.min);
                var hi = transform.InverseTransformPoint(b.max);
                var a = new Vector2(Mathf.Min(lo.x, hi.x), Mathf.Min(lo.z, hi.z));
                var z = new Vector2(Mathf.Max(lo.x, hi.x), Mathf.Max(lo.z, hi.z));
                if (!any) { min = a; max = z; any = true; }
                else { min = Vector2.Min(min, a); max = Vector2.Max(max, z); }
            }
            // Only a floor that is under the middle and not the same size as now.
            return any && min.x < 0f && min.y < 0f && max.x > 0f && max.y > 0f &&
                   (Mathf.Abs((max.x - min.x) * 0.5f - halfSize.x) > 0.1f || Mathf.Abs((max.y - min.y) * 0.5f - halfSize.y) > 0.1f ||
                    (min + max).sqrMagnitude > 0.04f);
        }

        /// <summary>
        /// Fits the arena to a floor whose outline is Min..Max (this object's metres, x and z): the whole arena moves so
        /// its middle is the floor's, then every part is resized to it (as Grow, but for each side on its own).
        /// </summary>
        public void FitTo(Vector2 min, Vector2 max)
        {
            var centre = (min + max) * 0.5f;
            var half = (max - min) * 0.5f;
            if (half.x < 0.5f || half.y < 0.5f) return;
            if (centre.sqrMagnitude > 0.0025f)
            {
                var shift = transform.TransformVector(new Vector3(centre.x, 0f, centre.y));
                var mover = transform.parent != null ? transform.parent : transform;
                mover.position += shift;
                Physics.SyncTransforms();
            }
            Resize(new Vector2(half.x / halfSize.x, half.y / halfSize.y));
            fitted = true;
        }

        private bool InGrowState()
        {
            string state = Game.GameStages.ActiveState();
            if (string.IsNullOrEmpty(state) || growStates == null) return false;
            foreach (var name in growStates)
                if (name == state) return true;
            return false;
        }

        /// <summary>
        /// Makes the arena this many times as big round its middle (this object's parent, Boss_Area): the floor (its
        /// Cube: walkable, teleportable, the enemies' NavMesh rebuilds itself), the border (line, particles, as many
        /// per metre as before), the fall edges (they start at the new line and their NavMesh holes follow), the corner
        /// fires, the Fairy's jar (as far past the line as before) and the sky light's reach.
        /// </summary>
        public void Grow(float times)
        {
            if (times <= 0f) return;
            grown = true;
            Resize(new Vector2(times, times));
        }

        // Every part this many times as big round the middle, x and z each on its own (see Grow).
        private void Resize(Vector2 times)
        {
            if (times.x <= 0f || times.y <= 0f) return;
            var old = halfSize;
            halfSize = new Vector2(old.x * times.x, old.y * times.y);
            foreach (var line in GetComponentsInChildren<LineRenderer>(true))
            {
                if (line.useWorldSpace) continue;
                for (int i = 0; i < line.positionCount; i++)
                {
                    var p = line.GetPosition(i);
                    line.SetPosition(i, new Vector3(p.x * times.x, p.y, p.z * times.y));
                }
            }
            // As many particles per metre of border as before.
            float perimeter = (halfSize.x + halfSize.y) / Mathf.Max(0.01f, old.x + old.y);
            foreach (var layer in layers)
                if (layer != null) layer.perSecond *= perimeter;
            foreach (var edge in GetComponentsInChildren<Game.Locomotion.FallEdge>(true))
                GrowEdge(edge.transform, old, times);

            var root = transform.parent;
            if (root == null) return;
            foreach (Transform part in root)
            {
                if (part == transform) continue;
                if (part.name == "Cube")
                {
                    var s = part.localScale;
                    part.localScale = new Vector3(s.x * times.x, s.y, s.z * times.y);
                }
                else if (part.name.StartsWith("Danger_Flame"))
                {
                    var p = part.localPosition;
                    part.localPosition = new Vector3(p.x * times.x, p.y, p.z * times.y);
                }
                else if (part.name == "Sky Light" && part.TryGetComponent(out Light sky))
                {
                    sky.range *= Mathf.Max(times.x, times.y);
                }
                else if (part.name == "Fairy Jar Spot")
                {
                    foreach (Transform jar in part) jar.localPosition = PastTheLine(jar.localPosition, old, times);
                }
            }
            Physics.SyncTransforms();
        }

        // A fall edge's box (in this object's metres) starts at the new line: a face on the old line moves out with it.
        private void GrowEdge(Transform edge, Vector2 old, Vector2 times)
        {
            if (!edge.TryGetComponent(out BoxCollider box)) return;
            var scale = edge.localScale;
            var centre = edge.localPosition + Vector3.Scale(scale, box.center);
            var size = Vector3.Scale(scale, box.size);
            var min = centre - size * 0.5f;
            var max = centre + size * 0.5f;
            Move(ref min.x, ref max.x, old.x, times.x);
            Move(ref min.z, ref max.z, old.y, times.y);
            var newCentre = (min + max) * 0.5f;
            var newSize = max - min;
            box.center = Divide(newCentre - edge.localPosition, scale);
            box.size = Divide(newSize, scale);
            if (edge.TryGetComponent(out UnityEngine.AI.NavMeshObstacle hole))
            {
                hole.center = box.center;
                hole.size = box.size;
            }
        }

        private static void Move(ref float min, ref float max, float half, float times)
        {
            const float Near = 0.3f;
            if (Mathf.Abs(min - half) < Near) min = half * times;
            else if (Mathf.Abs(min + half) < Near) min = -half * times;
            if (Mathf.Abs(max + half) < Near) max = -half * times;
            else if (Mathf.Abs(max - half) < Near) max = half * times;
        }

        private static Vector3 Divide(Vector3 a, Vector3 b) =>
            new Vector3(a.x / (Mathf.Abs(b.x) > 1e-5f ? b.x : 1f), a.y / (Mathf.Abs(b.y) > 1e-5f ? b.y : 1f), a.z / (Mathf.Abs(b.z) > 1e-5f ? b.z : 1f));

        // Inside the old line: grown with the arena; outside it: as far past the new line as it was past the old one.
        private static Vector3 PastTheLine(Vector3 p, Vector2 old, Vector2 times)
        {
            p.x = Mathf.Abs(p.x) > old.x ? p.x + Mathf.Sign(p.x) * (times.x - 1f) * old.x : p.x * times.x;
            p.z = Mathf.Abs(p.z) > old.y ? p.z + Mathf.Sign(p.z) * (times.y - 1f) * old.y : p.z * times.y;
            return p;
        }

        private void Update()
        {
            if (owed == null || owed.Length != layers.Length) owed = new float[layers.Length];
            float dt = Time.deltaTime;
            for (int i = 0; i < layers.Length; i++)
            {
                var layer = layers[i];
                if (layer == null || layer.system == null) continue;
                owed[i] += layer.perSecond * dt;
                int count = Mathf.Min(64, Mathf.FloorToInt(owed[i]));
                owed[i] -= count;
                var emit = new ParticleSystem.EmitParams { applyShapeToPosition = false };
                for (int k = 0; k < count; k++)
                {
                    emit.position = transform.TransformPoint(PointOnBorder(layer.height));
                    layer.system.Emit(emit, 1);
                }
            }
        }

        // A random point on the rectangle's outline, evenly spread by length.
        private Vector3 PointOnBorder(float height)
        {
            float x = halfSize.x, z = halfSize.y;
            float t = Random.value * 4f * (x + z);
            float y = floorY + height;
            if (t < 2f * x) return new Vector3(-x + t, y, -z);
            t -= 2f * x;
            if (t < 2f * z) return new Vector3(x, y, -z + t);
            t -= 2f * z;
            if (t < 2f * x) return new Vector3(x - t, y, z);
            t -= 2f * x;
            return new Vector3(-x, y, z - t);
        }
    }
}
