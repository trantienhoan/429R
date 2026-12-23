using System.Collections.Generic;
using System.Linq;
using System.Text;
using Game.Bonus;
using Game.Runner;
using Game.Themes;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Bonus > Stage Trials (docs/429-Special-Stages.md, 2026-12-22): the special stages' improvements in
    /// one asset, Assets/Resources/Special Stage Trials.asset. No prefab, scene or FSM is touched.
    /// - Set Up Assets (re-runnable): the pictures' import settings, their materials (Assets/Materials/Special_Stages,
    ///   copies of the paint splat's), the empty sound, effect and picture slots, and the runner's scenery (baked from the
    ///   models the game has). Slots already filled stay; the switches stay; a new asset starts on Recommended.
    /// - All Off (Original Rules), Recommended, Everything On: the switches only.
    /// </summary>
    public static class StageTrialsMenu
    {
        private const string Tag = "[Stage Trials]";
        private const string Root = "Tools/429 Game/Bonus/Stage Trials/";
        public const string AssetPath = "Assets/Resources/Special Stage Trials.asset";
        private const string SceneryPath = "Assets/Data/Effects/Back Road Scenery.asset";
        private const string MaterialFolder = "Assets/Materials/Special_Stages";
        private const string TextureFolder = "Assets/M_Textures/Special_Stages/";
        private const string SplatPath = "Assets/Materials/Paint_Bees/Paint_Floor_Splat_Mat.mat";
        private const string Sfx = "Assets/Audio/SFX/";
        private const string Fx = "Assets/Lana Studio/Hyper Casual FX/Prefabs/";
        private const string Smoke = "Assets/Prefabs/Effects/Smoke/";
        private const string Decor = ChristmasThemeSetup.Folder + "/Decor/";
        private const string RunnerPrefab = "Assets/Prefabs/Bases/Rooftop_Base_Z.prefab";

        [MenuItem(Root + "Open Settings", false, 0)]
        private static void Open()
        {
            var trials = Load(true);
            Selection.activeObject = trials;
            EditorGUIUtility.PingObject(trials);
        }

        [MenuItem(Root + "Set Up Assets", false, 1)]
        private static void SetUpMenu() => SetUp();

        [MenuItem(Root + "All Off (Original Rules)", false, 20)]
        public static void Original() => Preset("All Off: every stage as it was", t => t.Original());

        [MenuItem(Root + "Recommended", false, 21)]
        public static void Recommended() => Preset("Recommended", t => t.Recommended());

        [MenuItem(Root + "Everything On (Experiments Too)", false, 22)]
        public static void Everything() => Preset("Everything On", t => t.Everything());

        private static void Preset(string name, System.Action<StageTrials> set)
        {
            var trials = Load(true);
            Undo.RecordObject(trials, "Stage Trials " + name);
            set(trials);
            EditorUtility.SetDirty(trials);
            AssetDatabase.SaveAssetIfDirty(trials);
            Debug.Log($"{Tag} {name}.");
        }

        private static StageTrials Load(bool make)
        {
            var trials = AssetDatabase.LoadAssetAtPath<StageTrials>(AssetPath);
            if (trials != null || !make) return trials;
            trials = ScriptableObject.CreateInstance<StageTrials>();
            trials.Recommended();
            AssetDatabase.CreateAsset(trials, AssetPath);
            return trials;
        }

        public static string SetUp()
        {
            var report = new StringBuilder(Tag + " set up:\n");
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log(report.Append("  not in Play mode.").ToString());
            var trials = Load(true);

            // Pictures and their materials.
            var weak = Look("Weak_Spot", report);
            var rim = Look("Skull_Rim", report);
            var glow = Look("Soft_Glow", report);
            var ring = Look("Soft_Ring", report);
            var hand = Look("Caught_Hand", report);
            var magnet = Look("Pickup_Magnet", report);
            var shadow = Look("Pumpkin_Shadow", report);
            foreach (var extra in new[] { "Caught_Head", "Caught_Foot", "Pickup_Shield" }) Import(extra);

            var t = trials.tower;
            Fill(ref t.material, weak);
            Sound(ref t.crackSound, "rock_hit_1", report);
            Effect(ref t.crackEffect, Fx + "Flash/Flash_round_yellow.prefab", report);

            var s = trials.slimes;
            Fill(ref s.glowMaterial, glow);
            Sound(ref s.inhaleSound, "magic_bow_draw", report);
            Sound(ref s.gulpSound, "glove_fwump", report);
            Sound(ref s.burpSound, "bubble_pop_1", report);
            Effect(ref s.burpEffect, Fx + "Confetti/Confetti_blast_multicolor.prefab", report);

            var b = trials.sparring;
            Sound(ref b.parrySound, "fist_bump_punch", report);
            Effect(ref b.sparkEffect, Fx + "Flash/Flash_round_yellow.prefab", report);

            var w = trials.whack;
            Sound(ref w.pairSound, "ka_ching", report);
            Effect(ref w.pairEffect, Fx + "Flash/Flash_star_ellow_purple.prefab", report);
            Fill(ref w.rimMaterial, rim);
            Fill(ref w.postMaterial, ring);

            var d = trials.bridge;
            Fill(ref d.iconMaterial, hand);
            Fill(ref d.handIcon, Picture("Caught_Hand"));
            Fill(ref d.headIcon, Picture("Caught_Head"));
            Fill(ref d.footIcon, Picture("Caught_Foot"));

            var r = trials.runner;
            Fill(ref r.iconMaterial, magnet);
            Fill(ref r.magnetIcon, Picture("Pickup_Magnet"));
            Fill(ref r.shieldIcon, Picture("Pickup_Shield"));
            Fill(ref r.ringMaterial, ring);
            Fill(ref r.shadowMaterial, shadow);
            Sound(ref r.takeSound, "ka_ching", report);
            Sound(ref r.warnSound, "bomb_beep", report);
            Sound(ref r.shieldBreakSound, "fairy_beam_pop", report);
            Sound(ref r.stumbleSound, "Cartoon_fall_1", report);
            Effect(ref r.takeEffect, Fx + "Flash/Flash_round_yellow.prefab", report);
            Effect(ref r.shieldBreakEffect, Smoke + "Smoke_Flash_Five_Puffs.prefab", report);

            BakeScenery(r, report);
            EditorUtility.SetDirty(trials);
            AssetDatabase.SaveAssets();
            return Log(report.ToString());
        }

        // ---------- slots ----------

        private static void Fill<T>(ref T slot, T with) where T : Object
        {
            if (slot == null) slot = with;
        }

        private static void Sound(ref AudioClip slot, string name, StringBuilder report)
        {
            if (slot != null) return;
            slot = AssetDatabase.LoadAssetAtPath<AudioClip>(Sfx + name + ".wav");
            if (slot == null) report.AppendLine("  no sound " + name);
        }

        private static void Effect(ref GameObject slot, string path, StringBuilder report)
        {
            if (slot != null) return;
            slot = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (slot == null) report.AppendLine("  no effect " + path);
        }

        private static Texture2D Picture(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + name + ".png");

        private static void Import(string name)
        {
            if (AssetImporter.GetAtPath(TextureFolder + name + ".png") is not TextureImporter importer) return;
            if (importer.alphaIsTransparency && importer.wrapMode == TextureWrapMode.Clamp && importer.maxTextureSize == 256) return;
            importer.textureType = TextureImporterType.Default;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = 256;
            importer.SaveAndReimport();
        }

        // A see-through unlit material with this picture, seen from both sides (a copy of the paint splat's, which the
        // game already draws in both eyes).
        private static Material Look(string name, StringBuilder report)
        {
            Import(name);
            string path = $"{MaterialFolder}/{name}_Mat.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            var source = AssetDatabase.LoadAssetAtPath<Material>(SplatPath);
            var picture = Picture(name);
            if (source == null || picture == null)
            {
                report.AppendLine($"  no {(picture == null ? "picture " + name : "material " + SplatPath)}");
                return null;
            }
            if (!AssetDatabase.IsValidFolder(MaterialFolder)) AssetDatabase.CreateFolder("Assets/Materials", "Special_Stages");
            mat = new Material(source) { name = name + "_Mat" };
            mat.SetTexture("_BaseMap", picture);
            mat.SetFloat("_Cull", 0f);
            AssetDatabase.CreateAsset(mat, path);
            report.AppendLine("  made " + path);
            return mat;
        }

        // ---------- the runner's scenery ----------

        // Joins what's placed into one mesh with a submesh a material (as the Christmas roadside's bake).
        private class Joiner
        {
            private readonly Dictionary<Material, List<CombineInstance>> groups = new();
            private readonly List<Material> order = new();
            public readonly List<Mesh> temps = new();

            public void Add(Material m, CombineInstance c)
            {
                if (m == null) return;
                var same = order.FirstOrDefault(o => o.name == m.name && o.shader == m.shader && o.mainTexture == m.mainTexture && o.color == m.color);
                if (same != null) m = same;
                if (!groups.TryGetValue(m, out var list))
                {
                    groups[m] = list = new List<CombineInstance>();
                    order.Add(m);
                }
                list.Add(c);
            }

            public BackRoadSide.Piece Join(string name)
            {
                var parts = new List<Mesh>();
                int verts = 0;
                foreach (var m in order)
                {
                    var part = new Mesh { indexFormat = IndexFormat.UInt32 };
                    part.CombineMeshes(groups[m].ToArray(), true, true);
                    parts.Add(part);
                    verts += part.vertexCount;
                }
                var mesh = new Mesh { name = name, indexFormat = verts > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.CombineMeshes(parts.Select(p => new CombineInstance { mesh = p, transform = Matrix4x4.identity }).ToArray(), false, false);
                mesh.RecalculateBounds();
                foreach (var p in parts) Object.DestroyImmediate(p);
                foreach (var p in temps) Object.DestroyImmediate(p);
                int tris = 0;
                for (int i = 0; i < mesh.subMeshCount; i++) tris += (int)mesh.GetIndexCount(i) / 3;
                return new BackRoadSide.Piece { mesh = mesh, materials = order.ToArray(), triangles = tris };
            }
        }

        private const int Variants = 2;

        private static void BakeScenery(StageTrials.RunnerTrial trial, StringBuilder report)
        {
            var store = AssetDatabase.LoadAssetAtPath<BackRoadSide>(SceneryPath);
            if (store == null)
            {
                store = ScriptableObject.CreateInstance<BackRoadSide>();
                AssetDatabase.CreateAsset(store, SceneryPath);
            }
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(SceneryPath))
            {
                if (o is not Mesh) continue;
                AssetDatabase.RemoveObjectFromAsset(o);
                Object.DestroyImmediate(o, true);
            }
            var all = new List<BackRoadSide.Piece>();
            BackRoadSide.Piece Keep(BackRoadSide.Piece piece)
            {
                AssetDatabase.AddObjectToAsset(piece.mesh, store);
                all.Add(piece);
                report.AppendLine($"  {piece.mesh.name}: {piece.triangles} triangles, {piece.materials.Length} materials (" + string.Join(", ", piece.materials.Select(m => m.name)) + ")");
                return piece;
            }

            float width = 4.8f, length = 12f;
            Material green = null;
            var candies = new List<(Mesh mesh, Material[] materials)>();
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(RunnerPrefab);
            var runner = root != null ? root.GetComponentInChildren<BackRoadRunner>(true) : null;
            if (runner != null)
            {
                var so = new SerializedObject(runner);
                width = so.FindProperty("roadWidth").floatValue;
                length = so.FindProperty("tileLength").floatValue;
                green = so.FindProperty("roadFloor").objectReferenceValue as Material;
                var list = so.FindProperty("candies");
                for (int i = 0; i < list.arraySize; i++)
                {
                    var one = list.GetArrayElementAtIndex(i);
                    var mats = one.FindPropertyRelative("materials");
                    candies.Add((one.FindPropertyRelative("mesh").objectReferenceValue as Mesh,
                                 Enumerable.Range(0, mats.arraySize).Select(k => mats.GetArrayElementAtIndex(k).objectReferenceValue as Material).ToArray()));
                }
            }
            float half = width * 0.5f;

            // The ground: snow with its bulbs (the Christmas roadside without its props), or the road's own green.
            var xmas = AssetDatabase.LoadAssetAtPath<BackRoadSide>(ThemeBackRoadSideMenu.SidePath);
            if (xmas != null)
            {
                var bare = Object.Instantiate(xmas);
                bare.canes = bare.nearPines = bare.farPines = bare.smallTrees = bare.giftPiles = 0;
                bare.name = "Bare";
                var piece = ThemeBackRoadSideMenu.Bake(bare, width, length, BackRoadLook.Instance, 1, 1, new StringBuilder());
                piece.mesh.name = "Ground Snow";
                trial.snowGround = new[] { Keep(piece) };
                Object.DestroyImmediate(bare);
            }
            if (green != null)
            {
                var j = new Joiner();
                var field = ThemeBackRoadSideMenu.FieldMesh(half, 16f, length);
                j.temps.Add(field);
                j.Add(green, new CombineInstance { mesh = field, transform = Matrix4x4.identity });
                trial.greenGround = new[] { Keep(j.Join("Ground Green")) };
            }

            var pines = Models("Assets/BallValley/Resources/BALLS/Map/Pine_Tall.fbx", "Assets/BallValley/Resources/BALLS/Map/Pine_Short.fbx");
            var trees = Models("Assets/Models/PlayGround/Big_Tree_01_01.fbx", "Assets/Models/PlayGround/small_tree_01.fbx");
            var cane = Models(Decor + "Xmas_Candy_Cane.prefab");
            var pumpkins = Models("Assets/Models/Bedroom_Stuffs/pumpkin_fat.fbx", "Assets/Models/Bedroom_Stuffs/pumpkin_bleh.fbx",
                                  "Assets/Models/Bedroom_Stuffs/pumpkin_evil.fbx", "Assets/Models/Bedroom_Stuffs/pumpkin_1.fbx");
            var cloud = CloudMaterial(report);
            var names = new[] { "Forest", "Candy Village", "Clouds", "Giant Pumpkins" };
            var scenes = new StageTrials.RunnerScene[names.Length];
            for (int n = 0; n < names.Length; n++)
            {
                scenes[n] = new StageTrials.RunnerScene { name = names[n], pieces = new BackRoadSide.Piece[Variants] };
                for (int v = 0; v < Variants; v++)
                {
                    var rnd = new System.Random(100 * n + v * 17 + 5);
                    float R(float a, float b) => Mathf.Lerp(a, b, (float)rnd.NextDouble());
                    var j = new Joiner();
                    // Beside the road, from its lamp posts out, both sides; never over the road.
                    void Put(GameObject model, float side, float nearest, float farthest, float z, float height, float lift = 0f, float yaw = float.NaN)
                    {
                        if (model == null) return;
                        float x = side * (half + 1.2f + ThemeBackRoadSideMenu.Footprint(model, height) + R(nearest, farthest));
                        ThemeBackRoadSideMenu.Place(model, new Vector3(x, lift, z), float.IsNaN(yaw) ? R(0f, 360f) : yaw, height, j.Add, out _);
                    }
                    foreach (float side in new[] { -1f, 1f })
                    {
                        switch (n)
                        {
                            case 0:
                                for (int k = 0; k < 4; k++) Put(Any(pines, rnd), side, 0f, 1.5f, (k + R(0.2f, 0.8f)) * length / 4f, R(4f, 7f));
                                for (int k = 0; k < 3; k++) Put(Any(pines, rnd), side, 4f, 9f, (k + R(0.2f, 0.8f)) * length / 3f, R(7f, 10f));
                                break;
                            case 1:
                                for (int k = 0; k < 2; k++) Put(Any(cane, rnd), side, 0f, 0.3f, (k + (side > 0f ? 0.75f : 0.25f)) * length / 2f, R(3f, 4.2f), 0f, side > 0f ? 180f : 0f);
                                for (int k = 0; k < 3 && candies.Count > 0; k++)
                                    Candy(j, candies[rnd.Next(candies.Count)], new Vector3(side * (half + R(3f, 9f)), 0f, (k + R(0.2f, 0.8f)) * length / 3f), R(1.6f, 3.4f), R(0f, 360f));
                                break;
                            case 2:
                                for (int k = 0; k < 3; k++)
                                {
                                    float size = R(1.4f, 3f);
                                    Cloud(j, cloud, new Vector3(side * (half + 1.4f + size + R(0f, 8f)), R(0.4f, 5.5f), (k + R(0.2f, 0.8f)) * length / 3f), size, rnd);
                                }
                                break;
                            default:
                                Put(Any(pumpkins, rnd), side, 0f, 1.5f, (side > 0f ? 0.7f : 0.25f) * length, R(3f, 5f), 0f, 180f - side * 35f);
                                Put(Any(pumpkins, rnd), side, 6f, 8f, (side > 0f ? 0.2f : 0.75f) * length, R(5f, 8f), 0f, 180f - side * 35f);
                                break;
                        }
                    }
                    scenes[n].pieces[v] = Keep(j.Join($"{names[n]} {v + 1}"));
                }
            }
            trial.scenes = scenes;
            store.pieces = all.ToArray();
            EditorUtility.SetDirty(store);
        }

        private static GameObject[] Models(params string[] paths) =>
            paths.Select(AssetDatabase.LoadAssetAtPath<GameObject>).Where(m => m != null).ToArray();

        private static GameObject Any(GameObject[] from, System.Random rnd) => from.Length > 0 ? from[rnd.Next(from.Length)] : null;

        private static void Candy(Joiner j, (Mesh mesh, Material[] materials) candy, Vector3 at, float height, float yaw)
        {
            if (candy.mesh == null) return;
            var b = candy.mesh.bounds;
            float most = Mathf.Max(b.size.x, b.size.y, b.size.z);
            if (most <= 0.0001f) return;
            float scale = height / most;
            var turn = Quaternion.Euler(0f, yaw, 0f);
            var place = Matrix4x4.TRS(at + Vector3.up * (b.extents.y * scale), turn, Vector3.one * scale) * Matrix4x4.Translate(-b.center);
            for (int sub = 0; sub < candy.mesh.subMeshCount; sub++)
                j.Add(candy.materials.Length > 0 ? candy.materials[Mathf.Min(sub, candy.materials.Length - 1)] : null,
                      new CombineInstance { mesh = candy.mesh, subMeshIndex = sub, transform = place });
        }

        // A little pile of round puffs, flat underneath.
        private static void Cloud(Joiner j, Material material, Vector3 at, float size, System.Random rnd)
        {
            float R(float a, float b) => Mathf.Lerp(a, b, (float)rnd.NextDouble());
            var ball = Ball();
            j.temps.Add(ball);
            int puffs = 5;
            for (int i = 0; i < puffs; i++)
            {
                float across = (i - (puffs - 1) * 0.5f) / puffs * 2f;
                float r = size * R(0.34f, 0.5f) * (1f - 0.45f * Mathf.Abs(across));
                var spot = at + new Vector3(R(-0.25f, 0.25f) * size, r * 0.55f, across * size);
                j.Add(material, new CombineInstance { mesh = ball, transform = Matrix4x4.TRS(spot, Quaternion.Euler(0f, R(0f, 360f), 0f), new Vector3(r, r * 0.8f, r)) });
            }
        }

        // A round ball of 80 faces, radius 1, smooth.
        private static Mesh Ball()
        {
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var v = new List<Vector3>
            {
                new(-1, t, 0), new(1, t, 0), new(-1, -t, 0), new(1, -t, 0), new(0, -1, t), new(0, 1, t),
                new(0, -1, -t), new(0, 1, -t), new(t, 0, -1), new(t, 0, 1), new(-t, 0, -1), new(-t, 0, 1),
            };
            for (int i = 0; i < v.Count; i++) v[i] = v[i].normalized;
            int[] f = { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8, 3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
            var mid = new Dictionary<(int, int), int>();
            int Mid(int a, int b)
            {
                var key = a < b ? (a, b) : (b, a);
                if (mid.TryGetValue(key, out int at)) return at;
                v.Add(((v[a] + v[b]) * 0.5f).normalized);
                return mid[key] = v.Count - 1;
            }
            var tris = new List<int>();
            for (int i = 0; i < f.Length; i += 3)
            {
                int a = Mid(f[i], f[i + 1]), b = Mid(f[i + 1], f[i + 2]), c = Mid(f[i + 2], f[i]);
                tris.AddRange(new[] { f[i], a, c, f[i + 1], b, a, f[i + 2], c, b, a, b, c });
            }
            var mesh = new Mesh();
            mesh.SetVertices(v);
            mesh.SetNormals(v);
            mesh.SetUVs(0, v.Select(p => new Vector2(p.x, p.y)).ToList());
            mesh.SetTriangles(tris, 0);
            return mesh;
        }

        private static Material CloudMaterial(StringBuilder report)
        {
            string path = MaterialFolder + "/Road_Cloud_Mat.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Road_Cloud_Mat" };
            mat.SetColor("_BaseColor", new Color(0.86f, 0.9f, 1f));
            mat.SetFloat("_Smoothness", 0f);
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            mat.SetColor("_EmissionColor", new Color(0.12f, 0.15f, 0.24f));
            AssetDatabase.CreateAsset(mat, path);
            report.AppendLine("  made " + path);
            return mat;
        }

        private static string Log(string message)
        {
            Debug.Log(message);
            return message;
        }
    }
}
