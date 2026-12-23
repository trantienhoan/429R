using System.Collections.Generic;
using System.Linq;
using Game.Rooms;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Rooms > Floor Edge Fade (user 2026-12-09: "the floor is too sharp, ... for all rooms except
    /// rooftop"; picked "B: edge fade"). Puts a Floor Edge Fade on both kit rooms (Bedroom_Kit_Base: both bedrooms;
    /// Livingroom_Kit_Base: the living room and the playroom): while the walls are down, the floor's outer 0.5 m darkens
    /// into the void and a short black skirt covers the slab's side. Both themes (it darkens whatever floor is there).
    /// Re-runnable: it reads the floor tiles again each time; the Build ... Kit Room menus run it too.
    /// "Floor Edge Fade: Off" takes it away again.
    /// </summary>
    public static class FloorEdgeFadeMenu
    {
        private const string MenuRoot = "Tools/429 Game/Rooms/";
        public const string ChildName = "Floor Edge Fade";
        private const string ShaderName = "429/Effects/Floor Edge Fade";
        private const string MaterialPath = "Assets/Data/Effects/Floor Edge Fade.mat";
        private const string Tag = "[Floor Edge Fade]";

        private static readonly string[] Kits =
        {
            "Assets/Prefabs/Bases/Bedroom_Kit_Base.prefab",
            "Assets/Prefabs/Bases/Livingroom_Kit_Base.prefab",
        };

        [MenuItem(MenuRoot + "Floor Edge Fade")]
        public static void Run()
        {
            var notes = new List<string>();
            foreach (var path in Kits)
            {
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    notes.Add(System.IO.Path.GetFileNameWithoutExtension(path) + ":");
                    Fit(root, notes);
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            Debug.Log(Tag + " " + string.Join(" | ", notes));
        }

        [MenuItem(MenuRoot + "Floor Edge Fade: Off")]
        public static void Off()
        {
            var notes = new List<string>();
            foreach (var path in Kits)
            {
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var t = root.transform.Find(ChildName);
                    if (t == null) continue;
                    // The sea of clouds hangs under it: keep both, only the black goes (2026-12-23, it took the clouds along).
                    if (t.GetComponentInChildren<CloudSea429>(true) != null)
                    {
                        var so = new SerializedObject(t.GetComponent<FloorEdgeFade>());
                        so.FindProperty("darkEdge").boolValue = false;
                        so.ApplyModifiedPropertiesWithoutUndo();
                        PrefabUtility.SaveAsPrefabAsset(root, path);
                        notes.Add(System.IO.Path.GetFileNameWithoutExtension(path) + ": black edge off, sea of clouds kept");
                        continue;
                    }
                    Object.DestroyImmediate(t.gameObject);
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    notes.Add(System.IO.Path.GetFileNameWithoutExtension(path) + ": taken away");
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            Debug.Log(Tag + " Off: " + (notes.Count > 0 ? string.Join(" | ", notes) : "none were on"));
        }

        [MenuItem(MenuRoot + "Floor Edge Fade", true)]
        [MenuItem(MenuRoot + "Floor Edge Fade: Off", true)]
        private static bool Validate() => !EditorApplication.isPlayingOrWillChangePlaymode;

        /// <summary>Adds (or refreshes) the Floor Edge Fade on a kit room's root: every "*Kit_Floor*" tile under it.</summary>
        public static void Fit(GameObject root, List<string> notes)
        {
            var t = root.transform.Find(ChildName);
            if (t == null)
            {
                t = new GameObject(ChildName).transform;
                t.SetParent(root.transform, false);
            }
            t.localPosition = Vector3.zero;
            t.localRotation = Quaternion.identity;
            t.localScale = Vector3.one;
            t.SetAsLastSibling();

            var tiles = root.GetComponentsInChildren<MeshRenderer>(true)
                .Where(r => !r.transform.IsChildOf(t) && r.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh != null &&
                            f.sharedMesh.name.Contains("Kit_Floor"))
                .Take(64)
                .ToList();
            t.gameObject.layer = tiles.Count > 0 ? tiles[0].gameObject.layer : root.layer;

            var filter = t.GetComponent<MeshFilter>();
            if (filter == null) filter = t.gameObject.AddComponent<MeshFilter>();
            filter.sharedMesh = null;
            var view = t.GetComponent<MeshRenderer>();
            if (view == null) view = t.gameObject.AddComponent<MeshRenderer>();
            view.sharedMaterial = Material();
            view.shadowCastingMode = ShadowCastingMode.Off;
            view.receiveShadows = false;
            view.lightProbeUsage = LightProbeUsage.Off;
            view.reflectionProbeUsage = ReflectionProbeUsage.Off;
            view.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            view.allowOcclusionWhenDynamic = false;
            view.enabled = false;
            var fade = t.GetComponent<FloorEdgeFade>();
            if (fade == null) fade = t.gameObject.AddComponent<FloorEdgeFade>();

            // Each tile's top in this object's space, its size at rest, the floor's top and the slab's underside.
            var tops = new List<Vector4>();
            var sizes = new List<float>();
            float topY = float.MinValue, bottomY = float.MaxValue;
            foreach (var r in tiles)
            {
                var b = r.GetComponent<MeshFilter>().sharedMesh.bounds;
                Vector3 lo = Vector3.positiveInfinity, hi = Vector3.negativeInfinity;
                for (int c = 0; c < 8; c++)
                {
                    var p = new Vector3((c & 1) == 0 ? b.min.x : b.max.x, (c & 2) == 0 ? b.min.y : b.max.y, (c & 4) == 0 ? b.min.z : b.max.z);
                    var q = t.InverseTransformPoint(r.transform.TransformPoint(p));
                    lo = Vector3.Min(lo, q);
                    hi = Vector3.Max(hi, q);
                }
                tops.Add(new Vector4(lo.x, lo.z, hi.x, hi.z));
                sizes.Add(Size(r.transform) / Mathf.Max(1e-6f, Size(t)));
                topY = Mathf.Max(topY, hi.y);
                bottomY = Mathf.Min(bottomY, lo.y);
            }

            var so = new SerializedObject(fade);
            so.FindProperty("kit").objectReferenceValue = root.GetComponent<RoomKit>();
            var floorsProp = so.FindProperty("floors");
            var topsProp = so.FindProperty("tops");
            var sizesProp = so.FindProperty("sizes");
            floorsProp.arraySize = tiles.Count;
            topsProp.arraySize = tiles.Count;
            sizesProp.arraySize = tiles.Count;
            for (int i = 0; i < tiles.Count; i++)
            {
                floorsProp.GetArrayElementAtIndex(i).objectReferenceValue = tiles[i];
                topsProp.GetArrayElementAtIndex(i).vector4Value = tops[i];
                sizesProp.GetArrayElementAtIndex(i).floatValue = sizes[i];
            }
            if (tiles.Count > 0)
            {
                so.FindProperty("top").floatValue = topY;
                so.FindProperty("bottom").floatValue = bottomY;
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            var groups = tiles.GroupBy(r => r.transform.parent != null ? r.transform.parent.name : "-")
                .Select(g => g.Key + " " + g.Count());
            notes.Add($"{tiles.Count} floor tiles ({string.Join(", ", groups)}), top {topY:F3}, slab underside {bottomY:F3}");
        }

        private static float Size(Transform t)
        {
            var s = t.lossyScale;
            return Mathf.Min(Mathf.Abs(s.x), Mathf.Abs(s.z));
        }

        private static Material Material()
        {
            var shader = Shader.Find(ShaderName);
            if (shader == null) throw new System.Exception(Tag + " shader '" + ShaderName + "' not found (Assets/Shader/FloorEdgeFade.shader).");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (mat == null)
            {
                mat = new Material(shader) { name = "Floor Edge Fade" };
                mat.SetColor("_Color", Color.black);
                AssetDatabase.CreateAsset(mat, MaterialPath);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
                EditorUtility.SetDirty(mat);
            }
            return mat;
        }
    }
}
