using System.Collections.Generic;
using UnityEngine;

namespace Game.Bonus
{
    /// <summary>
    /// The pieces a whacked head breaks into, in the whack-a-pumpkin round (user 2026-12-01: "add broken pieces of pumpkin
    /// after that pumpkin get hit by hammer, the skull also"). It uses only the meshes of a broken model's pieces
    /// (pumpkin_0_drop: what a pumpkin_0 breaks into; Skull_drop for the skull), not the model itself: its FSMs drop
    /// candies, and the round pays its candies out at the end. The pieces come out the size of the head and in its
    /// colours (a gold head breaks into gold pieces, a rainbow one into pieces of every colour), fly apart, bounce on the
    /// table and shrink away. They never touch the mallets, so a piece under a mallet can't spoil the next whack. Kept
    /// ready for re-use while the round lasts (WhackRound adds this and Warms it as the machine rises).
    /// </summary>
    [DisallowMultipleComponent]
    public class WhackPieces : MonoBehaviour
    {
        // The most pieces about at once (a gold frenzy breaks a few heads a second); more re-use the oldest.
        private const int MaxPieces = 48;
        // A piece shrinks away over its last this many seconds.
        private const float ShrinkSeconds = 0.15f;
        // A piece this far under where it was made is gone (it fell through a hole or off the machine).
        private const float LostDrop = 2f;

        private class Cell
        {
            public Mesh mesh;
            public Material[] materials;
            // The piece's place in the broken model, from its root (the root's own size included).
            public Matrix4x4 pose;
            public int layer;
        }

        private class Model
        {
            public readonly List<Cell> cells = new();
            // The whole broken model, in its root's space.
            public Bounds bounds;
        }

        private class Piece
        {
            public GameObject go;
            public MeshFilter filter;
            public MeshRenderer renderer;
            public BoxCollider box;
            public Rigidbody body;
            public Vector3 scale;
            public float born;
            public float life;
            public float lowest;
        }

        private readonly Dictionary<GameObject, Model> models = new();
        private readonly List<Piece> pieces = new();
        private readonly List<Collider> ignored = new();
        private readonly List<Renderer> lookRenderers = new();
        private Transform holder;
        private PhysicsMaterial bounce;
        private MaterialPropertyBlock block;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        /// <summary>
        /// The world box round a head's look (its renderers), or false if nothing of it shows.
        /// </summary>
        public bool LookBounds(GameObject look, out Bounds bounds)
        {
            bounds = default;
            if (look == null) return false;
            look.GetComponentsInChildren(false, lookRenderers);
            bool any = false;
            foreach (var r in lookRenderers)
            {
                if (r == null || !r.enabled || r is ParticleSystemRenderer || r.GetComponent<TMPro.TMP_Text>() != null) continue;
                if (!any) { bounds = r.bounds; any = true; }
                else bounds.Encapsulate(r.bounds);
            }
            return any;
        }

        /// <summary>
        /// Makes the pieces ready before the first whack (Count of them), so the first break doesn't stutter, and keeps
        /// them clear of these colliders (the mallets').
        /// </summary>
        public void Warm(int count, IEnumerable<Collider> keepClearOf)
        {
            if (keepClearOf != null)
            {
                foreach (var c in keepClearOf)
                {
                    if (c == null || ignored.Contains(c)) continue;
                    ignored.Add(c);
                    foreach (var p in pieces) if (p.box != null) Physics.IgnoreCollision(p.box, c, true);
                }
            }
            while (pieces.Count < Mathf.Min(count, MaxPieces)) pieces.Add(Make());
        }

        /// <summary>
        /// Breaks a head: Model's pieces (a broken model prefab) where Look shows, sized to it and turned like Facing,
        /// flying out at Speed (m/s, from .. to) and gone after Seconds (from .. to). Material: what the pieces are made of
        /// (the look's own), or null for the model's own. Rainbow: each piece gets a colour of its own. Push: which way the
        /// blow went (they lean that way). Flat: how much
        /// of its height the look still has. They fly out and sideways, low: never up into the player's eyes.
        /// </summary>
        public bool Break(GameObject model, GameObject look, Quaternion facing, Material material, bool rainbow,
                          Vector2 speed, Vector2 seconds, Vector3 push = default, float flat = 1f)
        {
            var m = ModelOf(model);
            if (m == null || m.cells.Count == 0 || !LookBounds(look, out var where)) return false;
            // Matched by height: a head turned round (they face the stand spot; the gold one spins) has a wider world box
            // than it is, up to 1.4 times, but the same height. (The broken models stand upright, like the heads.)
            float tall = m.bounds.size.y;
            float wanted = where.size.y / Mathf.Max(0.1f, flat);
            if (tall < 0.0001f || wanted < 0.0001f) return false;
            float k = wanted / tall;
            var middle = where.center;
            // The model's middle on the look's middle, its size the look's, turned like the head.
            var place = Matrix4x4.TRS(middle, facing, Vector3.one * k) * Matrix4x4.Translate(-m.bounds.center);
            float now = Time.time;
            foreach (var cell in m.cells)
            {
                var piece = Take();
                var pose = place * cell.pose;
                var go = piece.go;
                go.layer = cell.layer;
                piece.filter.sharedMesh = cell.mesh;
                piece.renderer.sharedMaterials = material != null ? Fill(material, cell.materials.Length) : cell.materials;
                if (rainbow)
                {
                    block ??= new MaterialPropertyBlock();
                    var colour = Color.HSVToRGB(Random.value, 0.75f, 1f);
                    block.Clear();
                    block.SetColor(BaseColor, colour);
                    block.SetColor(ColorId, colour);
                    piece.renderer.SetPropertyBlock(block);
                }
                else piece.renderer.SetPropertyBlock(null);
                var b = cell.mesh.bounds;
                piece.box.center = b.center;
                piece.box.size = Vector3.Max(b.size, Vector3.one * 0.001f);
                piece.scale = pose.lossyScale;
                go.transform.SetPositionAndRotation(pose.GetColumn(3), pose.rotation);
                go.transform.localScale = piece.scale;
                go.SetActive(true);
                // (Again each time: switching a collider off and on may forget it.)
                foreach (var c in ignored) if (c != null) Physics.IgnoreCollision(piece.box, c, true);

                // Out from the head's middle, along the table (the mallet came from above), spinning.
                var centre = go.transform.TransformPoint(b.center);
                var away = centre - middle;
                away.y = 0f;
                if (away.sqrMagnitude < 0.0001f) away = Quaternion.Euler(0f, Random.value * 360f, 0f) * Vector3.forward;
                away = away.normalized + push * 0.6f;
                var body = piece.body;
                body.position = go.transform.position;
                body.rotation = go.transform.rotation;
                body.linearVelocity = away.normalized * Random.Range(speed.x, speed.y) + Vector3.up * Random.Range(0.5f, 1.4f);
                body.angularVelocity = Random.insideUnitSphere * 14f;
                piece.born = now;
                piece.life = Mathf.Max(ShrinkSeconds, Random.Range(seconds.x, seconds.y));
                piece.lowest = middle.y - LostDrop;
            }
            return true;
        }

        /// <summary>Every piece goes (the round is over).</summary>
        public void Clear()
        {
            foreach (var p in pieces) if (p.go != null) p.go.SetActive(false);
        }

        private void Update()
        {
            float now = Time.time;
            foreach (var p in pieces)
            {
                if (p.go == null || !p.go.activeSelf) continue;
                float left = p.born + p.life - now;
                if (left <= 0f || p.go.transform.position.y < p.lowest)
                {
                    p.go.SetActive(false);
                    continue;
                }
                if (left < ShrinkSeconds) p.go.transform.localScale = p.scale * (left / ShrinkSeconds);
            }
        }

        private void OnDestroy()
        {
            if (holder != null) Destroy(holder.gameObject);
            if (bounce != null) Destroy(bounce);
        }

        // A free piece, or the oldest one when they're all out.
        private Piece Take()
        {
            Piece oldest = null;
            foreach (var p in pieces)
            {
                if (p.go == null) continue;
                if (!p.go.activeSelf) return p;
                if (oldest == null || p.born < oldest.born) oldest = p;
            }
            pieces.RemoveAll(p => p.go == null);
            if (pieces.Count < MaxPieces || oldest == null)
            {
                var made = Make();
                pieces.Add(made);
                return made;
            }
            oldest.go.SetActive(false);
            return oldest;
        }

        private Piece Make()
        {
            if (holder == null)
            {
                // At the top of the scene (not under the round, which may be scaled), gone with the round.
                holder = new GameObject("Whack Pieces").transform;
            }
            if (bounce == null)
                bounce = new PhysicsMaterial("Whack Piece") { bounciness = 0.3f, dynamicFriction = 0.5f, staticFriction = 0.6f,
                    bounceCombine = PhysicsMaterialCombine.Maximum };
            var go = new GameObject("Piece");
            go.SetActive(false);
            go.transform.SetParent(holder, false);
            var piece = new Piece
            {
                go = go,
                filter = go.AddComponent<MeshFilter>(),
                renderer = go.AddComponent<MeshRenderer>(),
                box = go.AddComponent<BoxCollider>(),
                body = go.AddComponent<Rigidbody>(),
            };
            piece.renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            piece.renderer.receiveShadows = false;
            piece.box.sharedMaterial = bounce;
            piece.body.mass = 0.05f;
            piece.body.linearDamping = 0.1f;
            piece.body.angularDamping = 0.3f;
            piece.body.interpolation = RigidbodyInterpolation.Interpolate;
            // Made inside each other and the hole's rim: they part gently, not with a jump.
            piece.body.maxDepenetrationVelocity = 1.5f;
            foreach (var c in ignored) if (c != null) Physics.IgnoreCollision(piece.box, c, true);
            return piece;
        }

        // The broken model's pieces, read once from the prefab (never placed in the scene).
        private Model ModelOf(GameObject prefab)
        {
            if (prefab == null) return null;
            if (models.TryGetValue(prefab, out var m)) return m;
            m = new Model();
            var root = prefab.transform;
            var fromRoot = Matrix4x4.Scale(root.localScale) * root.worldToLocalMatrix;
            bool any = false;
            foreach (var filter in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = filter.sharedMesh;
                var r = filter.GetComponent<MeshRenderer>();
                if (mesh == null || r == null) continue;
                var cell = new Cell
                {
                    mesh = mesh,
                    materials = r.sharedMaterials,
                    pose = fromRoot * filter.transform.localToWorldMatrix,
                    layer = filter.gameObject.layer,
                };
                m.cells.Add(cell);
                var b = mesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = cell.pose.MultiplyPoint3x4(corner);
                    if (!any) { m.bounds = new Bounds(p, Vector3.zero); any = true; }
                    else m.bounds.Encapsulate(p);
                }
            }
            models[prefab] = m;
            return m;
        }

        private static readonly Dictionary<(Material, int), Material[]> filled = new();

        private static Material[] Fill(Material material, int count)
        {
            count = Mathf.Max(1, count);
            if (filled.TryGetValue((material, count), out var list)) return list;
            list = new Material[count];
            for (int i = 0; i < count; i++) list[i] = material;
            filled[(material, count)] = list;
            return list;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => filled.Clear();
    }
}
