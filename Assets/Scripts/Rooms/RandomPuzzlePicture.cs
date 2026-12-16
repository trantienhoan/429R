using System.Collections.Generic;
using UnityEngine;

namespace Game.Rooms
{
    /// <summary>
    /// A broken jigsaw picture (Picture_Hang_N_Broken) shows a picture picked at random each time it appears (user,
    /// 2026-12-03: "make them be random when in the game"): one of the Pictures list for its Size, or its own painting
    /// (Keep Own Painting). It doesn't pick one another puzzle picture is showing right now, unless there's no other.
    /// The whole painting (..._Complete) and every piece (..._Puzzle_N) wear it; the frame keeps its wood. A picture of
    /// another shape shows its middle part that has the frame's shape. Tools > 429 Game > Rooms > Set Up Random Puzzle
    /// Pictures puts it on the broken pictures and fills in where the painting lies on their texture.
    /// </summary>
    [DisallowMultipleComponent]
    public class RandomPuzzlePicture : MonoBehaviour
    {
        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionMap = Shader.PropertyToID("_EmissionMap");
        private static readonly int BumpMap = Shader.PropertyToID("_BumpMap");
        private static readonly int MetallicGlossMap = Shader.PropertyToID("_MetallicGlossMap");
        private static readonly int OcclusionMap = Shader.PropertyToID("_OcclusionMap");
        private static readonly int Metallic = Shader.PropertyToID("_Metallic");
        private static readonly int Smoothness = Shader.PropertyToID("_Smoothness");

        // The ones in play now, so two don't show the same picture at once.
        private static readonly List<RandomPuzzlePicture> Live = new();

        [Tooltip("The pictures to pick from (Assets/Data/Rooms/Puzzle Pictures).")]
        [SerializeField] private PuzzlePicturePool pool;
        [SerializeField] private PuzzlePicturePool.Size size;

        /// <summary>The frame's size: Big is the big frame (Picture_Hang_8).</summary>
        public PuzzlePicturePool.Size PictureSize => size;
        [Tooltip("Its own painting is one of the choices too. It always shows it when the list has none.")]
        [SerializeField] private bool keepOwnPainting = true;

        [Header("Filled in by the menu")]
        [Tooltip("The whole painting and the pieces.")]
        [SerializeField] private Renderer[] canvasRenderers = System.Array.Empty<Renderer>();
        [Tooltip("Which material slot of each is the painting.")]
        [SerializeField] private int[] canvasSlots = System.Array.Empty<int>();
        [Tooltip("Across the picture (0 left .. 1 right, seen from the front) from the painting's texture spot: x u + y v + z.")]
        [SerializeField] private Vector3 acrossFromUv = new(1f, 0f, 0f);
        [Tooltip("Up the picture (0 bottom .. 1 top) from the painting's texture spot: x u + y v + z.")]
        [SerializeField] private Vector3 upFromUv = new(0f, 1f, 0f);
        [Tooltip("The painting's width / height on the wall.")]
        [SerializeField] private float frameAspect = 1f;
        [Tooltip("The painting lies sideways on its texture: it shows the pictures' Turned copies.")]
        [SerializeField] private bool turned;

        private readonly List<Material> made = new();
        private Material[][] originals;

        /// <summary>The picture it shows (its Turned copy on a sideways frame); null = its own painting.</summary>
        public Texture2D Shown { get; private set; }

        private void Awake()
        {
            Live.Add(this);
            Pick();
        }

        private void OnDestroy()
        {
            Live.Remove(this);
            foreach (var m in made) if (m != null) Destroy(m);
            made.Clear();
        }

        private void Pick()
        {
            var choices = new List<PuzzlePicturePool.Picture>();
            if (pool != null)
            {
                foreach (var p in pool.For(size))
                    if (p != null && p.picture != null && (!turned || p.turned != null)) choices.Add(p);
            }
            // -1 = its own painting.
            var all = new List<int>();
            if (keepOwnPainting || choices.Count == 0) all.Add(-1);
            for (int i = 0; i < choices.Count; i++) all.Add(i);
            var free = all.FindAll(i => i < 0 || !InUse(turned ? choices[i].turned : choices[i].picture));
            var from = free.Count > 0 ? free : all;
            int pick = from[Random.Range(0, from.Count)];
            if (pick >= 0) Show(choices[pick].picture, choices[pick].turned);
        }

        private bool InUse(Texture2D picture)
        {
            foreach (var other in Live)
                if (other != this && other != null && other.Shown == picture) return true;
            return false;
        }

        /// <summary>
        /// Shows this picture (its Turned copy on a sideways frame) on the whole painting and the pieces.
        /// </summary>
        public void Show(Texture2D picture, Texture2D turnedPicture)
        {
            var texture = turned ? turnedPicture : picture;
            if (texture == null || canvasRenderers.Length == 0) return;
            originals ??= System.Array.ConvertAll(canvasRenderers, r => r != null ? r.sharedMaterials : null);

            // Its middle part with the frame's shape: across (or up) is squeezed round the middle.
            float imageAspect = turned ? (float)texture.height / texture.width : (float)texture.width / texture.height;
            float across = 1f, up = 1f;
            if (imageAspect > frameAspect) across = frameAspect / imageAspect;
            else up = imageAspect / frameAspect;
            var a = acrossFromUv * across;
            a.z += 0.5f * (1f - across);
            var b = upFromUv * up;
            b.z += 0.5f * (1f - up);
            // Upright: u gives across and v up. Sideways: the Turned copy (x and y swapped) is read with up from u and
            // across from v.
            var tiling = turned ? new Vector2(b.x, a.y) : new Vector2(a.x, b.y);
            var offset = turned ? new Vector2(b.z, a.z) : new Vector2(a.z, b.z);

            var copies = new Dictionary<Material, Material>();
            for (int i = 0; i < canvasRenderers.Length; i++)
            {
                var r = canvasRenderers[i];
                if (r == null || originals[i] == null || i >= canvasSlots.Length) continue;
                var slots = (Material[])originals[i].Clone();
                int k = canvasSlots[i];
                if (k < 0 || k >= slots.Length || slots[k] == null) continue;
                if (!copies.TryGetValue(slots[k], out var painting))
                {
                    painting = Painting(slots[k], texture, tiling, offset);
                    copies[slots[k]] = painting;
                }
                slots[k] = painting;
                r.sharedMaterials = slots;
            }
            foreach (var m in made) if (m != null) Destroy(m);
            made.Clear();
            made.AddRange(copies.Values);
            Shown = texture;
        }

        // The frame's own painting material showing the picture: a plain matte painting (the atlas's other maps would
        // land on the wrong spots), lit as before, its faint glow from the picture itself.
        private static Material Painting(Material source, Texture2D picture, Vector2 tiling, Vector2 offset)
        {
            var m = new Material(source) { name = source.name + " (Puzzle Picture)" };
            m.SetTexture(BaseMap, picture);
            m.SetTextureScale(BaseMap, tiling);
            m.SetTextureOffset(BaseMap, offset);
            if (m.HasProperty(BaseColor)) m.SetColor(BaseColor, Color.white);
            if (m.HasProperty(BumpMap)) m.SetTexture(BumpMap, null);
            m.DisableKeyword("_NORMALMAP");
            if (m.HasProperty(MetallicGlossMap)) m.SetTexture(MetallicGlossMap, null);
            m.DisableKeyword("_METALLICSPECGLOSSMAP");
            if (m.HasProperty(OcclusionMap)) m.SetTexture(OcclusionMap, null);
            m.DisableKeyword("_OCCLUSIONMAP");
            if (m.HasProperty(Metallic)) m.SetFloat(Metallic, 0f);
            if (m.HasProperty(Smoothness)) m.SetFloat(Smoothness, 0.15f);
            if (m.HasProperty(EmissionMap)) m.SetTexture(EmissionMap, picture);
            return m;
        }

#if UNITY_EDITOR
        public bool KeepOwnPainting => keepOwnPainting;

        public void Fill(PuzzlePicturePool pictures, PuzzlePicturePool.Size frameSize, bool keepOwn, Renderer[] renderers,
            int[] slots, Vector3 across, Vector3 up, float aspect, bool sideways)
        {
            pool = pictures;
            size = frameSize;
            keepOwnPainting = keepOwn;
            canvasRenderers = renderers;
            canvasSlots = slots;
            acrossFromUv = across;
            upFromUv = up;
            frameAspect = aspect;
            turned = sideways;
        }
#endif
    }
}
