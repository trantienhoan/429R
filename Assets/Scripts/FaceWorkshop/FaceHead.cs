using System.Collections.Generic;
using UnityEngine;

namespace Game.FaceWorkshop
{
    /// <summary>
    /// The one owner of a drawn face on a snowman's head (the fighter, or the bust at the booth): all of its face parts, the
    /// switched off ones too, wear the same drawing, so whichever the fight shows, the drawing stays. The parts share one mesh
    /// of their own, whose picture can be pushed, squashed and turned (Face Reactions); the head's shape never moves. Take Off
    /// puts back exactly what was there.
    /// </summary>
    [DisallowMultipleComponent]
    public class FaceHead : MonoBehaviour
    {
        private struct Part
        {
            public MeshFilter filter;
            public MeshRenderer renderer;
            public Mesh mesh;
            public Material material;
        }

        /// <summary>How the picture sits on the head: moved, squashed about its middle, turned (degrees, to the left), its sides hanging.</summary>
        public struct FacePose
        {
            public Vector2 offset, scale;
            public float turn, droop;
            public static readonly FacePose Still = new() { scale = Vector2.one };

            public bool Near(in FacePose b) => (offset - b.offset).sqrMagnitude < 1e-7f && (scale - b.scale).sqrMagnitude < 1e-6f &&
                                               Mathf.Abs(turn - b.turn) < 0.05f && Mathf.Abs(droop - b.droop) < 0.0005f;
        }

        private readonly List<Part> parts = new();
        private FaceWorkshopSettings.Shape shape;
        private Mesh own;
        private Vector2[] rest, moved;

        public FaceLook Look { get; private set; }
        public FacePose Now { get; private set; } = FacePose.Still;
        public int Parts => parts.Count;
        /// <summary>The picture's right and up on the head, in the world.</summary>
        public Vector3 Right => Direction(shape != null ? shape.right : Vector3.right);
        public Vector3 Up => Direction(shape != null ? shape.up : Vector3.up);
        private Vector3 Direction(Vector3 local) => parts.Count > 0 && parts[0].filter != null ? parts[0].filter.transform.TransformDirection(local).normalized : local;

        /// <summary>Puts the drawing on every face part under this head. Null when there's none it fits on.</summary>
        public static FaceHead Wear(GameObject head, FaceLook look)
        {
            if (head == null || look?.Material == null) return null;
            if (!head.TryGetComponent<FaceHead>(out var it)) it = head.AddComponent<FaceHead>();
            if (it.Put(look)) return it;
            Destroy(it);
            return null;
        }

        private bool Put(FaceLook look)
        {
            if (parts.Count == 0)
            {
                var settings = FaceWorkshopSettings.Instance;
                foreach (var f in GetComponentsInChildren<MeshFilter>(true))
                {
                    var s = settings.ShapeOf(f.sharedMesh);
                    if (s == null || (shape != null && s != shape) || !f.TryGetComponent<MeshRenderer>(out var r)) continue;
                    shape = s;
                    parts.Add(new Part { filter = f, renderer = r, mesh = f.sharedMesh, material = r.sharedMaterial });
                }
                if (parts.Count == 0) return false;
                own = Instantiate(shape.full);
                own.name = "Drawn Face (moving)";
                own.hideFlags = HideFlags.HideAndDontSave;
                own.MarkDynamic();
                rest = own.uv;
                moved = new Vector2[rest.Length];
            }
            Look = look;
            foreach (var p in parts)
            {
                if (p.filter == null) continue;
                p.filter.sharedMesh = own;
                p.renderer.sharedMaterial = look.Material;
            }
            Pose(FacePose.Still, true);
            return true;
        }

        /// <summary>
        /// Moves the drawing about on the head. Only the 289 picture points of this one mesh change, and only when the pose
        /// does. What's pushed over the picture's edge is empty (its outermost pixels always are), never smeared.
        /// </summary>
        public void Pose(in FacePose to, bool force = false)
        {
            if (own == null || (!force && Now.Near(to))) return;
            Now = to;
            float turn = -to.turn * Mathf.Deg2Rad, cos = Mathf.Cos(turn), sin = Mathf.Sin(turn);
            float sx = 1f / Mathf.Clamp(to.scale.x, 0.6f, 1.5f), sy = 1f / Mathf.Clamp(to.scale.y, 0.6f, 1.5f);
            var off = Vector2.ClampMagnitude(to.offset, 0.3f);
            for (int i = 0; i < rest.Length; i++)
            {
                // Where this spot of the head finds its colour: the drawing's own move, backwards.
                float x = rest[i].x - 0.5f - off.x, y = rest[i].y - 0.5f - off.y;
                y += to.droop * x * x * 4f;
                moved[i].x = (x * cos - y * sin) * sx + 0.5f;
                moved[i].y = (x * sin + y * cos) * sy + 0.5f;
            }
            own.SetUVs(0, moved);
        }

        /// <summary>The game's own faces again, exactly as they were.</summary>
        public void TakeOff()
        {
            foreach (var p in parts)
            {
                if (p.filter != null) p.filter.sharedMesh = p.mesh;
                if (p.renderer != null) p.renderer.sharedMaterial = p.material;
            }
            parts.Clear();
            shape = null;
            Look = null;
            if (own != null) Destroy(own);
            own = null;
        }

        private void OnDestroy()
        {
            if (own != null) Destroy(own);
        }
    }
}
