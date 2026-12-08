using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// The seamless snow on every snowy Christmas thing (user 2026-12-08: "add texture snow seamless for all the current
    /// snowy things we are using"). The palette material (Xmas_Palette_Mat) draws with 429/Xmas Snow Lit: Unity's Lit plus
    /// a snow tile on the palette's snow swatches only (Textures/Snow/Xmas_Palette_SnowMask.png says which), mapped three
    /// ways from each corner's REST position (mesh uv4) and rest normal (uv5), so the snow stays put on skinned parts
    /// (the snowman boss, the giants, the mob) while they move. Coal, carrots, hats and scarves stay flat colours.
    ///
    /// The Christmas models (Themes/Christmas/Models/*.fbx) get uv4/uv5 on import (below); the meshes the setup menus
    /// build in code (boss, giant, mob) get them from <see cref="AddRestData"/>. A mesh without them still works: the
    /// shader then maps from the corners as drawn (fine for anything that doesn't bend).
    /// </summary>
    public class XmasSnowSetup : AssetPostprocessor
    {
        public const string ShaderName = "429/Xmas Snow Lit";
        public const string SnowFolder = ChristmasThemeSetup.TexturesFolder + "/Snow";
        public const string MaskPng = SnowFolder + "/Xmas_Palette_SnowMask.png";
        public const string TilePng = SnowFolder + "/Xmas_Snow_Tile.png";
        public const string TileNormalPng = SnowFolder + "/Xmas_Snow_Tile_Normal.png";

        // Tunable from the material too (Xmas_Palette_Mat: Snow Tiles per Metre, Strength, Bumps, Sparkle).
        public const float Tiling = 0.8f;     // one tile = 1.25 m of snow
        public const float Strength = 1f;
        public const float Bumps = 1f;
        public const float Sparkle = 1f;

        private const string ModelsFolder = ChristmasThemeSetup.ModelsFolder + "/";

        private void OnPostprocessModel(GameObject root)
        {
            if (!assetPath.StartsWith(ModelsFolder)) return;
            var done = new HashSet<Mesh>();
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
                if (done.Add(mf.sharedMesh)) AddRestData(mf.sharedMesh);
            foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (done.Add(smr.sharedMesh)) AddRestData(smr.sharedMesh);
        }

        /// <summary>uv4 = each corner's rest position, uv5 = its rest normal (the snow tile's mapping), uv5.w = 1.
        /// skinnedSnowSubmeshes (the skinned meshes built in code): those submeshes' corners (used by no other one) get
        /// <see cref="RestTangent"/> as their tangent and uv5.w = 0, so the shader can turn the snow's bumps with the bones
        /// exactly (a skinned mesh draws in its root bone's space, which can be turned from the rest space: the rooftop
        /// giant's is turned half round, which put its bumps inside out). The palette has no normal map, so nothing else
        /// reads those tangents.</summary>
        public static void AddRestData(Mesh mesh, params int[] skinnedSnowSubmeshes)
        {
            if (mesh == null) return;
            var v = new List<Vector3>(); var n = new List<Vector3>();
            mesh.GetVertices(v); mesh.GetNormals(n);
            if (v.Count == 0 || n.Count != v.Count) return;
            var rest = new List<Vector4>(n.Count);
            foreach (var x in n) rest.Add(new Vector4(x.x, x.y, x.z, 1f));
            if (skinnedSnowSubmeshes != null && skinnedSnowSubmeshes.Length > 0)
            {
                var t = new List<Vector4>(); mesh.GetTangents(t);
                if (t.Count != v.Count) { t.Clear(); for (int i = 0; i < v.Count; i++) t.Add(new Vector4(1f, 0f, 0f, 1f)); }
                var snowSubs = new HashSet<int>(skinnedSnowSubmeshes);
                var mine = new HashSet<int>();
                foreach (int s in snowSubs) if (s >= 0 && s < mesh.subMeshCount) mine.UnionWith(mesh.GetTriangles(s));
                for (int s = 0; s < mesh.subMeshCount; s++)
                    if (!snowSubs.Contains(s)) foreach (int i in mesh.GetTriangles(s)) mine.Remove(i);
                foreach (int i in mine)
                {
                    var r = RestTangent(n[i]);
                    t[i] = new Vector4(r.x, r.y, r.z, 1f);
                    rest[i] = new Vector4(n[i].x, n[i].y, n[i].z, 0f);
                }
                mesh.SetTangents(t);
            }
            mesh.SetUVs(4, v);
            mesh.SetUVs(5, rest);
        }

        /// <summary>The snow's rest tangent for a rest normal: the same sums as SnowRestTangent in the shader
        /// (Assets/Shader/XmasSnow/XmasSnowForwardPass.hlsl).</summary>
        public static Vector3 RestTangent(Vector3 normal)
        {
            var n = normal.normalized;
            var r = Mathf.Abs(n.y) < 0.95f ? Vector3.up : Vector3.right;
            return Vector3.Cross(r, n).normalized;
        }

        /// <summary>The snow textures' import settings: the mask exact (no filtering, linear), the tile linear (its grey
        /// is "no change"), the normal map a normal map. True if any changed.</summary>
        public static bool FixImports()
        {
            bool changed = false;
            changed |= Set(MaskPng, ti =>
            {
                ti.textureType = TextureImporterType.Default; ti.sRGBTexture = false; ti.mipmapEnabled = false;
                ti.filterMode = FilterMode.Point; ti.wrapMode = TextureWrapMode.Clamp; ti.alphaSource = TextureImporterAlphaSource.None;
                ti.textureCompression = TextureImporterCompression.Uncompressed; ti.npotScale = TextureImporterNPOTScale.None;
            });
            changed |= Set(TilePng, ti =>
            {
                ti.textureType = TextureImporterType.Default; ti.sRGBTexture = false; ti.mipmapEnabled = true;
                ti.filterMode = FilterMode.Trilinear; ti.anisoLevel = 4; ti.wrapMode = TextureWrapMode.Repeat;
                ti.alphaSource = TextureImporterAlphaSource.FromInput; ti.maxTextureSize = 512;
            });
            changed |= Set(TileNormalPng, ti =>
            {
                ti.textureType = TextureImporterType.NormalMap; ti.mipmapEnabled = true;
                ti.filterMode = FilterMode.Trilinear; ti.anisoLevel = 4; ti.wrapMode = TextureWrapMode.Repeat; ti.maxTextureSize = 512;
            });
            return changed;
        }

        private static bool Set(string path, System.Action<TextureImporter> apply)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter ti)) return false;
            string before = EditorJsonUtility.ToJson(ti);
            apply(ti);
            if (EditorJsonUtility.ToJson(ti) == before) return false;
            ti.SaveAndReimport();
            return true;
        }

        /// <summary>Puts the palette material on the snow shader (keeping its Lit values) and sets the snow inputs.</summary>
        public static void ApplyTo(Material mat)
        {
            var shader = Shader.Find(ShaderName);
            if (mat == null || shader == null) return;
            FixImports();
            if (mat.shader != shader)
            {
                int queue = mat.renderQueue;
                mat.shader = shader;
                mat.renderQueue = queue;
            }
            mat.SetTexture("_SnowMask", AssetDatabase.LoadAssetAtPath<Texture2D>(MaskPng));
            mat.SetTexture("_SnowDetail", AssetDatabase.LoadAssetAtPath<Texture2D>(TilePng));
            mat.SetTexture("_SnowNormal", AssetDatabase.LoadAssetAtPath<Texture2D>(TileNormalPng));
            if (!mat.HasProperty("_SnowTiling")) return;
            // Keep values the user tuned on the material; only fill in fresh ones.
            if (mat.GetFloat("_SnowTiling") <= 0f) mat.SetFloat("_SnowTiling", Tiling);
            EditorUtility.SetDirty(mat);
        }

        /// <summary>Re-imports the Christmas models so they get the rest data (uv4/uv5). Returns how many.</summary>
        public static int ReimportModels()
        {
            int n = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { ChristmasThemeSetup.ModelsFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase)) continue;
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                n++;
            }
            return n;
        }
    }
}
