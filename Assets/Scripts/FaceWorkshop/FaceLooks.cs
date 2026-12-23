using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Game.FaceWorkshop
{
    /// <summary>One drawing ready to be worn: its texture and the one material everybody wearing it shares.</summary>
    public sealed class FaceLook
    {
        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap"), MainTex = Shader.PropertyToID("_MainTex"), Glow = Shader.PropertyToID("_EmissionMap");

        public string Id { get; }
        public Texture2D Picture { get; private set; }
        public Material Material { get; private set; }

        public FaceLook(string id, Texture2D picture)
        {
            Id = id;
            Picture = picture;
            var stock = FaceWorkshopSettings.Instance.stockMaterial;
            if (stock == null || picture == null) return;
            // (The game's sheet is in all three: one left behind would shine through as a second face.)
            Material = new Material(stock) { name = "Drawn Face", hideFlags = HideFlags.HideAndDontSave };
            FaceLooks.Ours.Add(Material.GetInstanceID());
            foreach (int slot in new[] { BaseMap, MainTex, Glow })
                if (Material.HasProperty(slot)) Material.SetTexture(slot, picture);
        }

        public void Destroy()
        {
            if (Material != null) Object.Destroy(Material);
            if (Picture != null) Object.Destroy(Picture);
            Material = null;
            Picture = null;
        }
    }

    /// <summary>A snowball's face part that wears a drawing, and what it wore before.</summary>
    public sealed class WornFace
    {
        private readonly MeshFilter filter;
        private readonly MeshRenderer renderer;
        private Mesh mesh;
        private Material material;

        public FaceLook Look { get; private set; }

        public WornFace(MeshFilter part)
        {
            filter = part;
            renderer = part != null ? part.GetComponent<MeshRenderer>() : null;
        }

        public bool Wear(FaceLook look, Mesh full)
        {
            if (filter == null || renderer == null || look?.Material == null || full == null) return false;
            if (Look == null)
            {
                mesh = filter.sharedMesh;
                material = renderer.sharedMaterial;
            }
            Look = look;
            filter.sharedMesh = full;
            renderer.sharedMaterial = look.Material;
            FaceLooks.Worn.Add(this);
            return true;
        }

        /// <summary>The game's own face again, exactly as it was.</summary>
        public void TakeOff()
        {
            if (Look == null) return;
            Look = null;
            FaceLooks.Worn.Remove(this);
            if (filter != null) filter.sharedMesh = mesh;
            if (renderer != null) renderer.sharedMaterial = material;
        }

        public void Forget()
        {
            Look = null;
            FaceLooks.Worn.Remove(this);
        }
    }

    /// <summary>
    /// The drawings the game's own snowballs wear, and who decides it. Random Face asks here once each time a snowball shows
    /// up: with the mode on Original (the default) the answer is no at once and everything is as without the workshop. The
    /// pictures are read one by one after the profile is known or when the player changes the choice, never as a snowball
    /// spawns; until one is ready the game's own faces are worn.
    /// </summary>
    public static class FaceLooks
    {
        internal static readonly HashSet<WornFace> Worn = new();
        /// <summary>Every drawn material made so far (their numbers), gone ones too.</summary>
        internal static readonly HashSet<int> Ours = new();
        private static readonly Dictionary<string, FaceLook> Made = new();
        private static readonly List<FaceLook> Pool = new();
        private static readonly Queue<string> Waiting = new();
        private static FaceLook selected;
        private static string last;
        private static FaceMode mode;
        private static FaceGallery gallery;

        /// <summary>The gallery of the profile playing now (opened the first time it's asked for).</summary>
        public static FaceGallery Gallery
        {
            get
            {
                string profile = FaceGallery.SafeName(Saving.SaveManager.Profile);
                if (gallery != null && gallery.Profile == profile) return gallery;
                Close();
                gallery = new FaceGallery(Saving.SaveManager.Profile);
                if (gallery.Repaired.Length > 0) Debug.Log("[Face Workshop] The gallery was put right: " + gallery.Repaired + ".");
                return gallery;
            }
        }

        public static bool IsOpen => gallery != null;
        /// <summary>What the game's snowballs do now.</summary>
        public static FaceMode ModeNow => mode;
        public static int Ready => Made.Count;
        public static int Loading => Waiting.Count;
        public static int WearingNow => Worn.Count;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Worn.Clear();
            Ours.Clear();
            Made.Clear();
            Pool.Clear();
            Waiting.Clear();
            selected = null;
            last = null;
            mode = FaceMode.Original;
            gallery = null;
        }

        /// <summary>Everything put away: what's still being written is finished first, everyone wears the game's faces.</summary>
        public static void Close()
        {
            gallery?.Finish();
            StripAll();
            foreach (var look in Made.Values) look.Destroy();
            Made.Clear();
            Pool.Clear();
            Waiting.Clear();
            selected = null;
            last = null;
            mode = FaceMode.Original;
            gallery = null;
        }

        /// <summary>Everyone in the game wears the game's own faces again, now.</summary>
        public static void StripAll()
        {
            foreach (var w in new List<WornFace>(Worn)) w.TakeOff();
        }

        /// <summary>
        /// The gallery's choice takes effect: which drawings are needed is worked out again, those no longer needed go, the new
        /// ones are read (one a frame, by Tick). Snowballs already there keep what they wear unless their drawing is gone.
        /// </summary>
        public static void Apply()
        {
            var g = Gallery;
            mode = FaceWorkshopSettings.Instance.InThisBuild ? g.ModeNow : FaceMode.Original;
            var need = new List<string>();
            if (mode == FaceMode.Selected)
            {
                if (g.Selected.Length > 0) need.Add(g.Selected);
            }
            else if (mode != FaceMode.Original)
                foreach (var f in g.Enabled())
                    if (need.Count < FaceWorkshopSettings.Instance.mostFaces) need.Add(f.id);
            foreach (var w in new List<WornFace>(Worn))
                if (w.Look != null && !need.Contains(w.Look.Id)) w.TakeOff();
            foreach (string id in new List<string>(Made.Keys))
            {
                if (need.Contains(id)) continue;
                Made[id].Destroy();
                Made.Remove(id);
            }
            Waiting.Clear();
            Pool.Clear();
            selected = null;
            foreach (string id in need)
            {
                if (Made.TryGetValue(id, out var look)) Offer(look);
                else Waiting.Enqueue(id);
            }
        }

        private static void Offer(FaceLook look)
        {
            if (mode == FaceMode.Selected) selected = look;
            else Pool.Add(look);
        }

        /// <summary>A drawing was saved: whoever wears it shows the new one, and a new one joins in.</summary>
        public static void Reload(string id)
        {
            if (Made.TryGetValue(id, out var look) && Read(id, look.Picture)) return;
            Apply();
        }

        /// <summary>Once a frame (Face Keeper): files written are reported, one waiting drawing is read.</summary>
        public static void Tick()
        {
            if (gallery == null) return;
            gallery.Tick();
            if (Waiting.Count == 0) return;
            string id = Waiting.Dequeue();
            var picture = new Texture2D(2, 2, TextureFormat.RGBA32, true)
            {
                name = "Drawn Face", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4, hideFlags = HideFlags.HideAndDontSave,
            };
            if (Read(id, picture))
            {
                var look = new FaceLook(id, picture);
                Made[id] = look;
                Offer(look);
                return;
            }
            Object.Destroy(picture);
            Debug.LogWarning("[Face Workshop] A drawing can't be read (" + id + "): the game's own faces are worn instead.");
        }

        // (Straight into the texture, which keeps no copy of its own in memory.)
        private static bool Read(string id, Texture2D into)
        {
            string path = gallery.PathOf(id);
            if (into == null || path == null || !FaceFile.IsFace(path)) return false;
            try { return into.LoadImage(File.ReadAllBytes(path), true) && into.width == FaceCanvas.Size; }
            catch (System.Exception e)
            {
                Debug.LogWarning("[Face Workshop] " + e.Message);
                return false;
            }
        }

        // ------------------------------------------------------------------------------------------------ who wears what

        /// <summary>
        /// A snowball shows up (Random Face): true when it wears a drawing now. False: it picks one of the game's own as always
        /// (and has its own material back, if it wore a drawing last time).
        /// </summary>
        public static bool Dress(MeshFilter part, Mesh stock, ref WornFace worn)
        {
            worn?.TakeOff();
            // (A copy of a snowball that wore a drawing, e.g. a whacked head flying off, came with the drawing's material and shape.)
            if (Ours.Count > 0 && part.TryGetComponent<MeshRenderer>(out var r) && (r.sharedMaterial == null || Ours.Contains(r.sharedMaterial.GetInstanceID())))
            {
                r.sharedMaterial = FaceWorkshopSettings.Instance.stockMaterial;
                part.sharedMesh = stock;
            }
            if (mode == FaceMode.Original) return false;
            var look = Choose();
            if (look == null) return false;
            var shape = FaceWorkshopSettings.Instance.ShapeOf(stock);
            if (shape == null) return false;
            worn ??= new WornFace(part);
            return worn.Wear(look, shape.full);
        }

        /// <summary>The drawing the next one wears; null = one of the game's own.</summary>
        public static FaceLook Choose()
        {
            if (mode == FaceMode.Original) return null;
            if (mode == FaceMode.Selected) return selected;
            if (Pool.Count == 0 || (mode == FaceMode.Mixed && Random.value >= FaceWorkshopSettings.Instance.mixedShare)) return null;
            int i = Random.Range(0, Pool.Count);
            // (Never the same one twice running, when there's another.)
            if (Pool.Count > 1 && Pool[i].Id == last) i = (i + 1 + Random.Range(0, Pool.Count - 1)) % Pool.Count;
            last = Pool[i].Id;
            return Pool[i];
        }
    }

    /// <summary>
    /// Runs Face Looks while the game runs: opens the gallery once the profile is known, reads waiting drawings, and finishes
    /// writing before the game closes. Makes itself; lives through scene loads.
    /// </summary>
    [DisallowMultipleComponent]
    public class FaceKeeper : MonoBehaviour
    {
        private static FaceKeeper instance;
        private string profile;
        private float nextLook;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Begin()
        {
            if (instance != null || !FaceWorkshopSettings.Instance.InThisBuild) return;
            var go = new GameObject("Face Keeper");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<FaceKeeper>();
        }

        private void Update()
        {
            FaceLooks.Tick();
            if (Time.unscaledTime < nextLook) return;
            nextLook = Time.unscaledTime + 1f;
            // (The profile is only sure once a slot was picked: Steam names it as the game starts.)
            if (!Saving.SaveManager.IsLoaded || profile == Saving.SaveManager.Profile) return;
            profile = Saving.SaveManager.Profile;
            FaceLooks.Apply();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && FaceLooks.IsOpen) FaceLooks.Gallery.Finish(1000);
        }

        private void OnDestroy()
        {
            if (instance != this) return;
            instance = null;
            FaceLooks.Close();
        }
    }
}
