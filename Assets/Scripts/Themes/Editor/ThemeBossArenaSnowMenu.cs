using System.IO;
using System.Text;
using Game.Themes;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Theme > Christmas Setup > 25 Boss Arena Snow (user 2026-12-09: "Boss's area should fill with snow
    /// also, leave a circle around them flames").
    /// The arena's floor (Boss_Area > Cube, the teleport floor) is never drawn, so the fight's floor is black (the user's
    /// picture). At Christmas the arena's BossFightSky draws it while the boss fight is on (Show Floor), wearing
    /// Boss_Arena_Snow_Mat_Xmas: the Christmas snow all over (the snow tile of 429/Xmas Snow Lit, as on the hat tables and
    /// the rooftop gates) except a bare circle round each Danger_Flame, where the fire melted it: dark wet ground, scorched
    /// at the fire, with a grey slush rim. The bonus rounds (Bedroom/Playroom_Minigame_Pos) and Boxing_Gate make the same
    /// prefab but keep the floor hidden: the playroom's black corners there are fall edges, and the boxing ring has a hole.
    /// The circles are baked into two small textures in the floor's own UVs from where the flames stand now: re-run after
    /// moving a flame. Halloween keeps the old floor (Telport Area). Theme row (note "Boss Arena Snow"), re-runnable.
    /// </summary>
    public static class ThemeBossArenaSnowMenu
    {
        private const string MenuPath = "Tools/429 Game/Theme/Christmas Setup/25 Boss Arena Snow";
        public const string Note = "Boss Arena Snow";

        private const string AreaPath = "Assets/Prefabs/Bases/Boss_Area.prefab";
        private const string FloorPart = "Cube";
        private const string FlameName = "Danger_Flame";
        private const string SkyPart = "Boss Sky";   // its BossFightSky draws the floor in the fight
        private const string BasePng = XmasSnowSetup.SnowFolder + "/Boss_Arena_Snow_Xmas.png";
        private const string MaskPng = XmasSnowSetup.SnowFolder + "/Boss_Arena_Snow_Mask_Xmas.png";
        private const string MaterialPath = ChristmasThemeSetup.MaterialsFolder + "/Boss_Arena_Snow_Mat_Xmas.mat";
        private const int BaseSize = 1024, MaskSize = 512;   // ~1.5 cm and ~3 cm a pixel on the 15 m floor

        // The bare circle round a flame (metres): its radius, its edge's big and small wobbles, the scorch at the fire.
        private const float Radius = 1.55f, WobbleBig = 0.14f, WobbleSmall = 0.04f, ScorchRadius = 0.7f;

        private static readonly Color Snow = new(0.88f, 0.91f, 0.96f);   // the other snow's "Snow On Top: Colour"
        private static readonly Color Slush = new(0.66f, 0.69f, 0.74f);
        private static readonly Color Ground = new(0.30f, 0.26f, 0.24f);
        private static readonly Color Wet = new(0.16f, 0.14f, 0.135f);
        private static readonly Color Scorch = new(0.08f, 0.07f, 0.07f);
        // Smoothness (kept in the base map's alpha).
        private const float SnowGloss = 0.18f, SlushGloss = 0.35f, GroundGloss = 0.3f, WetGloss = 0.6f, ScorchGloss = 0.15f;

        [MenuItem(MenuPath, false, 64)]
        private static void Menu() => Build();

        [MenuItem(MenuPath, true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        public static string Build()
        {
            var report = new StringBuilder("[Boss Arena Snow]:");
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log(report + " not in Play mode.");
            var area = AssetDatabase.LoadAssetAtPath<GameObject>(AreaPath);
            var floor = area != null ? area.transform.Find(FloorPart) : null;
            var mesh = floor != null && floor.TryGetComponent(out MeshFilter mf) ? mf.sharedMesh : null;
            if (mesh == null) return Log(report + $" no {AreaPath} > {FloorPart} with a mesh.");

            // The floor's top: from a triangle facing up, its UVs -> the prefab's space (metres round its pivot).
            var v = mesh.vertices; var n = mesh.normals; var uv = mesh.uv; var tri = mesh.triangles;
            int a = -1, b = -1, c = -1;
            for (int i = 0; i < tri.Length && a < 0; i += 3)
                if (n[tri[i]].y > 0.9f && n[tri[i + 1]].y > 0.9f && n[tri[i + 2]].y > 0.9f) { a = tri[i]; b = tri[i + 1]; c = tri[i + 2]; }
            if (a < 0) return Log(report + " the floor has no face looking up.");
            Vector3 pa = floor.TransformPoint(v[a]), dp1 = floor.TransformPoint(v[b]) - pa, dp2 = floor.TransformPoint(v[c]) - pa;
            Vector2 ua = uv[a], e1 = uv[b] - ua, e2 = uv[c] - ua;
            float det = e1.x * e2.y - e1.y * e2.x;
            if (Mathf.Abs(det) < 1e-8f) return Log(report + " the floor's top has no UVs.");
            var dpdu = (dp1 * e2.y - dp2 * e1.y) / det;
            var dpdv = (dp2 * e1.x - dp1 * e2.x) / det;
            var top = new Map { origin = pa, uv0 = ua, dpdu = dpdu, dpdv = dpdv };

            var flames = new System.Collections.Generic.List<Vector2>();
            foreach (Transform child in area.transform)
                if (child.name == FlameName) flames.Add(new Vector2(child.position.x, child.position.z));
            if (flames.Count == 0) return Log(report + $" no {FlameName} on {AreaPath}.");
            top.flames = flames.ToArray();
            report.Append($" floor {dpdu.magnitude:F2} x {dpdv.magnitude:F2} m, {flames.Count} flames, bare circles {Radius:F2} m;");

            var baseTex = Bake(top, BaseSize, false);
            var maskTex = Bake(top, MaskSize, true);
            var baseMap = Save(baseTex, BasePng, true, BaseSize);
            var mask = Save(maskTex, MaskPng, false, MaskSize);
            Object.DestroyImmediate(baseTex);
            Object.DestroyImmediate(maskTex);
            if (baseMap == null || mask == null) return Log(report + " the textures didn't import.");

            var mat = MakeMaterial(baseMap, mask);
            if (mat == null) return Log(report + $" no shader {XmasSnowSetup.ShaderName}.");
            var pack = ThemeMenu.Pack(ThemeState.Christmas);
            if (!PointSkyAtFloor(out string why)) return Log(report + " " + why);
            ThemeMenu.SetMaterials(pack, AreaPath, FloorPart, new[] { mat }, Note);
            ThemeMenu.SetOnPrefab(pack, AreaPath, SkyPart, "BossFightSky", "showFloor", ThemeValueKind.Active, null, themeFloat: 1f, note: Note);
            AssetDatabase.SaveAssets();
            report.Append($" {mat.name} on {Path.GetFileNameWithoutExtension(AreaPath)}/{FloorPart}; theme now {ThemeMenu.Current}; the pack has {pack.swaps.Count} rows.");
            return Log(report.ToString());
        }

        private struct Map
        {
            public Vector3 origin, dpdu, dpdv;
            public Vector2 uv0;
            public Vector2[] flames;

            public Vector2 At(float u, float v)
            {
                var p = origin + dpdu * (u - uv0.x) + dpdv * (v - uv0.y);
                return new Vector2(p.x, p.z);
            }
        }

        /// <summary>The base map (colour, smoothness in alpha) or the snow mask (red), over the floor's UVs.</summary>
        private static Texture2D Bake(Map map, int size, bool maskOnly)
        {
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var w = map.At((x + 0.5f) / size, (y + 0.5f) / size);
                float edge = float.MaxValue, near = float.MaxValue;
                float wobble = WobbleBig * (Noise(w.x / 0.7f, w.y / 0.7f, 11) * 2f - 1f)
                             + WobbleSmall * (Noise(w.x / 0.12f, w.y / 0.12f, 23) * 2f - 1f);
                foreach (var f in map.flames)
                {
                    float d = Vector2.Distance(w, f);
                    near = Mathf.Min(near, d);
                    edge = Mathf.Min(edge, d - (Radius + wobble));
                }
                float snow = Smooth(-0.05f, 0.07f, edge);   // < 0: inside a bare circle
                if (maskOnly)
                {
                    byte m = (byte)Mathf.RoundToInt(snow * 255f);
                    px[y * size + x] = new Color32(m, m, m, 255);
                    continue;
                }
                float slush = (1f - Smooth(0.02f, 0.3f, edge)) * snow;
                float wet = Smooth(-0.7f, -0.04f, edge) * (1f - snow);
                float scorch = 1f - Smooth(0.25f, ScorchRadius, near);
                float blot = Noise(w.x / 0.35f, w.y / 0.35f, 37) * 0.6f + Noise(w.x / 0.09f, w.y / 0.09f, 41) * 0.4f;
                var ground = Ground * (0.85f + 0.3f * blot);
                ground = Color.Lerp(ground, Wet, wet);
                ground = Color.Lerp(ground, Scorch, scorch);
                float groundGloss = Mathf.Lerp(Mathf.Lerp(GroundGloss, WetGloss, wet), ScorchGloss, scorch);
                var col = Color.Lerp(ground, Color.Lerp(Snow, Slush, slush), snow);
                col.a = Mathf.Lerp(groundGloss, Mathf.Lerp(SnowGloss, SlushGloss, slush), snow);
                px[y * size + x] = col;
            }
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D Save(Texture2D tex, string path, bool colour, int size)
        {
            File.WriteAllBytes(Path.GetFullPath(path), tex.EncodeToPNG());
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            if (AssetImporter.GetAtPath(path) is TextureImporter imp)
            {
                bool change = false;
                if (imp.sRGBTexture != colour) { imp.sRGBTexture = colour; change = true; }
                if (imp.wrapMode != TextureWrapMode.Clamp) { imp.wrapMode = TextureWrapMode.Clamp; change = true; }
                if (imp.maxTextureSize != size) { imp.maxTextureSize = size; change = true; }
                var alpha = colour ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
                if (imp.alphaSource != alpha) { imp.alphaSource = alpha; change = true; }
                if (imp.alphaIsTransparency) { imp.alphaIsTransparency = false; change = true; }
                if (change) imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>The fight's sky gets the floor to draw (both themes; only Show Floor is themed).</summary>
        private static bool PointSkyAtFloor(out string why)
        {
            why = "";
            var root = PrefabUtility.LoadPrefabContents(AreaPath);
            try
            {
                var sky = root.transform.Find(SkyPart);
                var floor = root.transform.Find(FloorPart);
                var fight = sky != null ? sky.GetComponent("BossFightSky") : null;
                var look = floor != null ? floor.GetComponent<Renderer>() : null;
                if (fight == null || look == null) { why = $"no {SkyPart} with a BossFightSky or no {FloorPart} renderer."; return false; }
                var so = new SerializedObject(fight);
                var p = so.FindProperty("arenaFloor");
                if (p == null) { why = "BossFightSky has no Arena Floor yet (compile first)."; return false; }
                if (p.objectReferenceValue == look) return true;
                p.objectReferenceValue = look;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, AreaPath);
                return true;
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static Material MakeMaterial(Texture2D baseMap, Texture2D mask)
        {
            var shader = Shader.Find(XmasSnowSetup.ShaderName);
            if (shader == null) return null;
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, MaterialPath);
            }
            mat.shader = shader;
            // The snow itself as everywhere else (Xmas_Palette_Mat's tile, tiles per metre, bumps and sparkle).
            var look = AssetDatabase.LoadAssetAtPath<Material>(ChristmasThemeSetup.PaletteMatPath);
            mat.SetTexture("_SnowDetail", look != null ? look.GetTexture("_SnowDetail") : AssetDatabase.LoadAssetAtPath<Texture2D>(XmasSnowSetup.TilePng));
            mat.SetTexture("_SnowNormal", look != null ? look.GetTexture("_SnowNormal") : AssetDatabase.LoadAssetAtPath<Texture2D>(XmasSnowSetup.TileNormalPng));
            mat.SetFloat("_SnowTiling", look != null ? look.GetFloat("_SnowTiling") : XmasSnowSetup.Tiling);
            mat.SetFloat("_SnowStrength", look != null ? look.GetFloat("_SnowStrength") : XmasSnowSetup.Strength);
            mat.SetFloat("_SnowNormalStrength", look != null ? look.GetFloat("_SnowNormalStrength") : XmasSnowSetup.Bumps);
            mat.SetFloat("_SnowSparkle", look != null ? look.GetFloat("_SnowSparkle") : XmasSnowSetup.Sparkle);
            // Where: the baked mask (the snow; the circles bare). The base map is the snow's white and the bare ground.
            mat.SetTexture("_SnowMask", mask);
            mat.SetFloat("_SnowTop", 0f);
            mat.SetFloat("_SnowUseRest", 0f);   // a plain cube: no rest data
            mat.SetTexture("_BaseMap", baseMap);
            mat.SetTexture("_MainTex", baseMap);
            mat.SetTextureScale("_BaseMap", Vector2.one);
            mat.SetTextureOffset("_BaseMap", Vector2.zero);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetColor("_Color", Color.white);
            mat.SetFloat("_WorkflowMode", 1f);
            mat.SetFloat("_Metallic", 0f);
            // Smoothness from the base map's alpha: matt snow, wet ground by the fire.
            mat.SetFloat("_Smoothness", 1f);
            mat.SetFloat("_SmoothnessTextureChannel", 1f);
            mat.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static float Smooth(float from, float to, float x)
        {
            float t = Mathf.Clamp01((x - from) / (to - from));
            return t * t * (3f - 2f * t);
        }

        private static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 982451653);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777216f;
            }
        }

        private static float Noise(float x, float y, int seed)
        {
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            float n00 = Hash(ix, iy, seed), n10 = Hash(ix + 1, iy, seed), n01 = Hash(ix, iy + 1, seed), n11 = Hash(ix + 1, iy + 1, seed);
            return Mathf.Lerp(Mathf.Lerp(n00, n10, fx), Mathf.Lerp(n01, n11, fx), fy);
        }

        private static string Log(string text)
        {
            Debug.Log(text);
            return text;
        }
    }
}
