using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Effects > Smoke > 12. Smaller + Clearer Smoke (user, 2026-12-07: "those smoke sometime block the
    /// view of Player which can cause annoying feeling. I want to make them smoke smaller and maybe clearer"). Every 3D
    /// smoke puff in the game draws the same shared puff meshes (Smoke Puff Chunky 1-3 today; 6. picks the shape), so
    /// those meshes are made smaller (Puff Size of their first size): each puff, its scatter round its particle and so the
    /// whole cloud are drawn that much smaller, in every prefab and the scene at once, with no prefab changed. The two
    /// puff materials are made more see-through (Opacity). The first sizes and opacities are kept in Smoke Size
    /// Before.json, so running it again sets the same sizes (never smaller twice) and 12. Smoke As Before puts all of it
    /// back. The boss escape's smoke bomb keeps its own solid material (its puffs get smaller too).
    /// </summary>
    public static class SmokeSmallerMenu
    {
        // How big the puffs are drawn, as a share of their first size (play-tested sheets 2026-12-07: 0.6 hid little more).
        public const float PuffSize = 0.7f;
        // How see-through the light puffs and the black smokes are (were 0.55 and 0.85).
        public const float Opacity = 0.4f;
        public const float DarkOpacity = 0.65f;

        private const string BeforePath = "Assets/Data/Effects/Smoke Size Before.json";
        private const string ShapeFolder = "Assets/Data/Effects/Smoke Shapes";
        private const string BallPath = "Assets/Data/Effects/Smoke Puff Ball.asset";
        private const string MaterialPath = "Assets/Data/Effects/Smoke Puff 3D.mat";
        private const string DarkMaterialPath = "Assets/Data/Effects/Smoke Puff 3D Dark.mat";

        [System.Serializable]
        private class Before
        {
            // The share of their first size the puff meshes have now (1 = as before).
            public float applied = 1f;
            public float opacity = -1f;
            public float darkOpacity = -1f;
            public List<MeshSize> meshes = new();
        }

        [System.Serializable]
        private class MeshSize
        {
            public string path;
            // Its vertices' mean distance from its middle, at its first size.
            public float meanRadius;
        }

        [MenuItem("Tools/429 Game/Effects/Smoke/12. Smaller + Clearer Smoke")]
        public static void SmallerMenu() => Debug.Log(Apply(PuffSize, Opacity, DarkOpacity));

        [MenuItem("Tools/429 Game/Effects/Smoke/12. Smoke As Before")]
        public static void AsBeforeMenu() => Debug.Log(Apply(1f, -1f, -1f));

        [MenuItem("Tools/429 Game/Effects/Smoke/12. Smaller + Clearer Smoke", true)]
        [MenuItem("Tools/429 Game/Effects/Smoke/12. Smoke As Before", true)]
        private static bool CanRun() => !EditorApplication.isPlaying && !EditorApplication.isCompiling;

        /// <summary>
        /// The share of their first size the puff meshes are now (1 before 12. Smaller + Clearer Smoke): 5. Make Smoke
        /// Shapes makes new ones this size, so remaking them keeps the smaller smoke.
        /// </summary>
        public static float SizeNow()
        {
            var before = Load();
            return before != null && before.applied > 0f ? before.applied : 1f;
        }

        /// <summary>
        /// The puff meshes at this share of their first size, and the light / black puff materials at these opacities
        /// (below 0 = their first ones). What was done, as a sentence.
        /// </summary>
        public static string Apply(float size, float opacity, float darkOpacity)
        {
            if (EditorApplication.isPlaying) return "[Smoke Size] Stop play mode first.";
            var before = Load() ?? new Before();

            // The puff meshes: every shape (in use or not, so changing shape keeps the size) and the round ball.
            var paths = AssetDatabase.FindAssets("t:Mesh", new[] { ShapeFolder }).Select(AssetDatabase.GUIDToAssetPath).ToList();
            if (AssetDatabase.LoadAssetAtPath<Mesh>(BallPath) != null) paths.Add(BallPath);
            int resized = 0;
            var used = new List<string>();
            foreach (var path in paths.Distinct())
            {
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (mesh == null) continue;
                var vertices = mesh.vertices;
                if (vertices.Length == 0) continue;
                float mean = MeanRadius(vertices);
                if (mean <= 0f) continue;
                var record = before.meshes.FirstOrDefault(m => m.path == path);
                if (record == null)
                {
                    // First seen now: its size now is its first size, unless the meshes were already made smaller (then
                    // its first size is back by that share).
                    record = new MeshSize { path = path, meanRadius = mean / Mathf.Max(0.01f, before.applied) };
                    before.meshes.Add(record);
                }
                float scale = record.meanRadius * size / mean;
                if (Mathf.Abs(scale - 1f) < 0.0005f) continue;
                // Scaled round its own origin: the puff's scatter (the renderer's pivot, in shares of the mesh's size) shrinks
                // with it, so the whole cloud gets smaller, not just each lump.
                for (int i = 0; i < vertices.Length; i++) vertices[i] *= scale;
                mesh.vertices = vertices;
                mesh.RecalculateBounds();
                EditorUtility.SetDirty(mesh);
                resized++;
                used.Add(mesh.name);
            }
            before.applied = size;

            // The materials' opacity.
            var notes = new List<string>();
            SetOpacity(MaterialPath, ref before.opacity, opacity, notes);
            SetOpacity(DarkMaterialPath, ref before.darkOpacity, darkOpacity, notes);

            Save(before);
            AssetDatabase.SaveAssets();
            return $"[Smoke Size] Puffs drawn at {size * 100f:F0}% of their first size ({resized} of {paths.Count} puff meshes resized" +
                   (used.Count > 0 ? $": {string.Join(", ", used)}" : ", already that size") + "); " + string.Join("; ", notes) +
                   ". Every 3D smoke in the game follows (no prefab or scene changed). First sizes kept in " + BeforePath + ".";
        }

        private static void SetOpacity(string path, ref float first, float wanted, List<string> notes)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null || !material.HasProperty("_Opacity")) return;
            float now = material.GetFloat("_Opacity");
            if (first < 0f) first = now;
            float target = wanted >= 0f ? wanted : first;
            if (!Mathf.Approximately(now, target))
            {
                Undo.RecordObject(material, "Smoke Size");
                material.SetFloat("_Opacity", target);
                EditorUtility.SetDirty(material);
            }
            notes.Add($"{material.name} opacity {target:0.##} (first {first:0.##})");
        }

        // Mean distance of the vertices from the mesh's origin (its middle: the puff meshes are made round it).
        private static float MeanRadius(Vector3[] vertices) => vertices.Average(v => v.magnitude);

        private static Before Load()
        {
            string file = Path.Combine(Directory.GetCurrentDirectory(), BeforePath);
            if (!File.Exists(file)) return null;
            try { return JsonUtility.FromJson<Before>(File.ReadAllText(file)); }
            catch { return null; }
        }

        private static void Save(Before before)
        {
            string file = Path.Combine(Directory.GetCurrentDirectory(), BeforePath);
            File.WriteAllText(file, JsonUtility.ToJson(before, true));
            AssetDatabase.ImportAsset(BeforePath);
        }
    }
}
