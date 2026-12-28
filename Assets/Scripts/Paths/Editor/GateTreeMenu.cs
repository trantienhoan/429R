using System.Collections.Generic;
using System.Linq;
using System.Text;
using Game.Paths;
using UnityEditor;
using UnityEngine;
using Ornament = Game.Paths.GateTreeSettings.Ornament;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Paths > Gate Trees: Set Up makes Resources/Gate Trees.asset (the pines in the three stones' place) and
    /// fills its empty slots; On and Off switch them. No prefab and no scene is changed: the Seed Lock dresses its stone as it
    /// wakes. Re-runnable: picks already there stay.
    /// </summary>
    public static class GateTreeMenu
    {
        private const string Tag = "[Gate Trees]", Root = "Tools/429 Game/Paths/Gate Trees/";
        public const string AssetPath = "Assets/Resources/" + GateTreeSettings.ResourceName + ".asset";
        private const string Sfx = "Assets/Audio/SFX/", Xmas = "Assets/Themes/Christmas/", Smoke = "Assets/Prefabs/Effects/Smoke/";

        [MenuItem(Root + "Set Up", false, 60)]
        private static void Menu() => Debug.Log(Build());

        [MenuItem(Root + "On (Pine Trees)", false, 61)]
        private static void TurnOn() => Debug.Log(Switch(true));

        [MenuItem(Root + "Off (Stone Cubes As Before)", false, 62)]
        private static void TurnOff() => Debug.Log(Switch(false));

        public static string Switch(bool on)
        {
            var set = AssetDatabase.LoadAssetAtPath<GateTreeSettings>(AssetPath);
            if (set == null) return Tag + " no settings yet: Set Up first.";
            set.on = on;
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssetIfDirty(set);
            return $"{Tag} {(on ? "on: pine trees" : "off: the stone cubes")}.";
        }

        public static string Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Tag + " not in Play mode.";
            var report = new StringBuilder(Tag + "\n");
            var set = AssetDatabase.LoadAssetAtPath<GateTreeSettings>(AssetPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<GateTreeSettings>();
                AssetDatabase.CreateAsset(set, AssetPath);
                report.AppendLine("  made " + AssetPath);
            }
            T Get<T>(string path) where T : Object
            {
                var found = AssetDatabase.LoadAssetAtPath<T>(path);
                if (found == null) report.AppendLine("  MISSING " + path);
                return found;
            }
            GameObject Look(string path) => Get<GameObject>(path);
            AudioClip Clip(string name) => Get<AudioClip>(Sfx + name + ".wav");

            if (set.pine == null) set.pine = Look("Assets/BallValley/Resources/BALLS/Map/Pine_Tall.fbx");
            if (set.shakeEffect == null) set.shakeEffect = Look(Smoke + "Smoke_Flash_Small_Puff.prefab");
            if (set.shakeSounds.Length == 0) set.shakeSounds = new[] { Clip("Snowman_Punch_Cartoon_Small") }.Where(c => c != null).ToArray();
            if (set.foldEffects.Length == 0) set.foldEffects = new[] { Look(Smoke + "Smoke_Flash_Small_Puff_Green.prefab"), Look(Smoke + "Smoke_Flash_Small_Puff.prefab") }.Where(e => e != null).ToArray();
            if (set.foldSound == null) set.foldSound = Clip("fairy_reward");
            if (set.hints.Length == 0)
            {
                var seed = Get<Game.Inventory.ItemDefinition>("Assets/Data/Inventory/Items/Boss_Seed.asset");
                if (seed != null) set.hints = new[] { new GateTreeSettings.Hint { item = seed, words = "Beat the big boss to get one." } };
            }
            if (set.pineMaterial == null) set.pineMaterial = Lit("Gate_Tree_Pine", set.pine != null ? set.pine.GetComponentInChildren<Renderer>().sharedMaterial : null, 0.4f);
            var paint = Get<Material>(Xmas + "Materials/Xmas_Palette_Mat.mat");
            if (set.trimMaterials.Length == 0) set.trimMaterials = new[] { Lit("Gate_Tree_Trim", paint, 0.3f), paint };
            if (set.trees.Length == 0)
            {
                const string bonus = "Assets/Prefabs/Bonus/", slimes = "Assets/Prefabs/";
                Ornament Hang(string look, float size, float high, float round, float x = 0f, float y = 0f, float z = 0f, float off = 0.1f, float glow = 0f, Material wears = null) =>
                    new() { look = Look(look), size = size, high = high, round = round, turn = new Vector3(x, y, z), off = off, glow = glow, wears = wears };
                // The gate's own things on the side that looks at the rooftop. (The belt is the Champion's, from Gate Games > Set Up.)
                const string champion = "Assets/Prefabs/WinterSports/Champion_Belt.prefab";
                var trims = set.trimMaterials[0];
                Ornament Model(GameObject look, float size, float high, float round, float x, float y, float z, float off) =>
                    new() { look = look, size = size, high = high, round = round, turn = new Vector3(x, y, z), off = off };
                Ornament[] Round(params Ornament[] own) => own.Where(o => o.look != null).ToArray();
                var pine = set.pine != null ? set.pine.GetComponentInChildren<MeshFilter>().sharedMesh : null;
                var glove = Lit("Gate_Tree_Glove", Look("Assets/Prefabs/Player/Gloves/Glove_Boxing_L.prefab").GetComponentInChildren<Renderer>().sharedMaterial, 0.45f);
                set.trees = new[]
                {
                    // The bow and the hammer crossed, a giggling slime.
                    new GateTreeSettings.Tree
                    {
                        gate = 1, rattle = Clip("cute_laugh_2"), volume = 0.5f, trim = Trim(1, pine, Red, Gold, true),
                        ornaments = Round(Hang("Assets/Prefabs/Weapon/Magic_Bow.prefab", 1.25f, 1.42f, 0f, 0f, 90f, -45f, 0.1f, 2.2f), Hang("Assets/Prefabs/Weapon/Hammer_Tool.prefab", 0.95f, 1.42f, 0f, 0f, 90f, -45f, 0.2f, 1.6f),
                            Hang(slimes + "Enemies/Flying_Slime.prefab", 0.42f, 1.0f, -42f, y: 35f)),
                    },
                    // Boxing gloves over the Champion's belt (until there is one: a little bell).
                    new GateTreeSettings.Tree
                    {
                        gate = 2, rattle = Clip("Clear,_resonant_bell_1"), volume = 0.5f, trim = Trim(2, pine, Blue, Gold, false),
                        ornaments = Round(AssetDatabase.LoadAssetAtPath<GameObject>(champion) != null ? Hang(champion, 1.0f, 1.86f, 0f, -14f, 0f, 0f, -0.05f, wears: trims) : Hang("Assets/Prefabs/Bonus/Slime_Field/Range_Bell.prefab", 0.32f, 1.82f, 0f),
                            Hang("Assets/Prefabs/Player/Gloves/Glove_Boxing_L.prefab", 0.5f, 1.3f, -19f, wears: glove), Hang("Assets/Prefabs/Player/Gloves/Glove_Boxing_R.prefab", 0.5f, 1.3f, 19f, wears: glove)),
                    },
                    // A black 8 on a crossed cue, a bowling pin each side.
                    new GateTreeSettings.Tree
                    {
                        gate = 3, rattle = Clip("wood_get_hit_1"), volume = 0.45f, trim = Trim(3, pine, Green, Warm, false),
                        ornaments = Round(Model(Cue(trims), 1.75f, 1.42f, 0f, 0f, 0f, -52f, 0.1f), Model(EightBall(trims), 0.56f, 1.3f, 0f, 0f, 0f, 0f, 0.3f),
                            Model(Pin(trims), 0.72f, 1.2f, -40f, 0f, 0f, 12f, 0.12f), Model(Pin(trims), 0.72f, 1.2f, 40f, 0f, 0f, -12f, 0.12f)),
                    },
                };
            }
            // (User 2026-12-25: "make all the tree blocker bigger, don't show its trunk, let the leave cover the ground".)
            if (set.height < 4f && set.width < 3f) (set.height, set.width) = (5.6f, 3.8f);
            var model = set.pine != null ? set.pine.GetComponentInChildren<MeshFilter>().sharedMesh : null;
            foreach (var t in set.trees) t.trim = Trim(t.gate, model, t.gate == 1 ? Red : t.gate == 2 ? Blue : Green, t.gate == 3 ? Warm : Gold, t.gate == 1);
            AssetDatabase.SaveAssets();
            report.AppendLine($"  {set.trees.Length} trees: {set.height} m high, {set.width} m wide, {set.height * (1f - set.sunk):0.0} m of it over the floor");
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssetIfDirty(set);
            return report.ToString();
        }

        // ------------------------------------------------------------------------------------------------ its materials and trims

        private const string Folder = "Assets/Prefabs/Paths";
        // Columns of the Christmas palette; the last five shine by themselves.
        private const int Snow = 0, Ribbon = 25, Red = 16, Green = 17, Blue = 18, Gold = 19, Warm = 13;

        // The same material, lit by a share of its own colours: a rooftop night is nearly black.
        private static Material Lit(string name, Material from, float share)
        {
            if (from == null) return null;
            string path = $"{Folder}/{name}.mat";
            var map = from.GetTexture("_BaseMap");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Prefabs", "Paths");
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetTexture("_BaseMap", map);
            mat.SetColor("_BaseColor", from.GetColor("_BaseColor"));
            mat.SetTexture("_EmissionMap", map);
            mat.SetColor("_EmissionColor", from.GetColor("_BaseColor") * share);
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;   // (None: URP switches the glow off again)
            mat.SetFloat("_Smoothness", 0.1f);
            mat.SetFloat("_SpecularHighlights", 0f);
            mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ------------------------------------------------------------------------------------------------ gate 3's things

        // Turned on a lathe round Y: (radius, height) from the bottom up, each step in its own colour of the palette. Closed.
        private class Turned
        {
            public readonly List<Vector3> at = new();
            public readonly List<Vector2> uv = new();

            public void Face(int colour, Vector3 a, Vector3 b, Vector3 c, Vector3 out_)
            {
                var n = Vector3.Cross(b - a, c - a);
                if (n.sqrMagnitude < 1e-12f) return;
                if (Vector3.Dot(n, out_) < 0f) (b, c) = (c, b);
                foreach (var p in new[] { a, b, c })
                {
                    at.Add(p);
                    uv.Add(new Vector2((colour + 0.5f) / 32f, 0.5f));
                }
            }

            public void Lathe(int sides, Quaternion turn, Vector2[] profile, params int[] colours)
            {
                for (int i = 0; i + 1 < profile.Length; i++)
                    for (int k = 0; k < sides; k++)
                    {
                        Vector3 Way(float s) => Quaternion.Euler(0f, s * 360f / sides, 0f) * Vector3.forward;
                        Vector3 At(int p, int s) => turn * (Way(s) * profile[p].x + Vector3.up * profile[p].y);
                        var step = profile[i + 1] - profile[i];
                        var out_ = turn * (Way(k + 0.5f) * step.y - Vector3.up * step.x);
                        int colour = colours[Mathf.Min(i, colours.Length - 1)];
                        Face(colour, At(i, k), At(i, k + 1), At(i + 1, k), out_);
                        Face(colour, At(i, k + 1), At(i + 1, k + 1), At(i + 1, k), out_);
                    }
            }

            public GameObject Save(string name, Material mat)
            {
                if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Prefabs", "Paths");
                string path = $"{Folder}/{name}.asset", thing = $"{Folder}/{name}.prefab";
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                bool made = mesh == null;
                if (made) mesh = new Mesh();
                mesh.Clear();
                mesh.name = name;
                mesh.SetVertices(at);
                mesh.SetUVs(0, uv);
                mesh.SetTriangles(Enumerable.Range(0, at.Count).ToArray(), 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                if (made) AssetDatabase.CreateAsset(mesh, path);
                else EditorUtility.SetDirty(mesh);
                var have = AssetDatabase.LoadAssetAtPath<GameObject>(thing);
                if (have != null) return have;
                var go = new GameObject(name);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = mat;
                have = PrefabUtility.SaveAsPrefabAsset(go, thing);
                Object.DestroyImmediate(go);
                return have;
            }
        }

        private const int Black = 30, White = 11, Wine = 14, OldGold = 9, Cream = 31, Chalk = 21, Stripe = 25;

        private static GameObject Cue(Material mat)
        {
            var t = new Turned();
            t.Lathe(8, Quaternion.identity, new Vector2[] { new(0f, 0f), new(0.05f, 0f), new(0.047f, 0.5f), new(0.05f, 0.5f), new(0.05f, 0.56f), new(0.044f, 0.56f), new(0.026f, 1.5f), new(0.026f, 1.56f), new(0.026f, 1.6f), new(0f, 1.6f) },
                Wine, Wine, OldGold, OldGold, OldGold, Cream, White, Chalk, Chalk);
            return t.Save("Gate_Tree_Cue", mat);
        }

        private static GameObject Pin(Material mat)
        {
            var t = new Turned();
            t.Lathe(10, Quaternion.identity, new Vector2[] { new(0f, 0f), new(0.13f, 0f), new(0.17f, 0.12f), new(0.2f, 0.3f), new(0.165f, 0.47f), new(0.105f, 0.6f), new(0.088f, 0.66f), new(0.082f, 0.71f), new(0.088f, 0.76f), new(0.115f, 0.86f), new(0.09f, 0.95f), new(0f, 1f) },
                White, White, White, White, White, Stripe, White, Stripe, White, White, White);
            return t.Save("Gate_Tree_Pin", mat);
        }

        // A black ball, its white round and the 8 on it, looking ahead.
        private static GameObject EightBall(Material mat)
        {
            var t = new Turned();
            const int rings = 8;
            t.Lathe(12, Quaternion.identity, Enumerable.Range(0, rings + 1).Select(i => i * Mathf.PI / rings).Select(a => new Vector2(Mathf.Sin(a) < 0.001f ? 0f : Mathf.Sin(a), -Mathf.Cos(a))).ToArray(), Black);
            var ahead = Quaternion.Euler(90f, 0f, 0f);
            t.Lathe(12, ahead, new Vector2[] { new(0f, 0.8f), new(0.52f, 0.8f), new(0.52f, 0.9f), new(0.3f, 1.0f), new(0f, 1.04f) }, White);
            foreach (var (y, big) in new[] { (0.13f, 0.14f), (-0.13f, 0.165f) })
                foreach (int side in Enumerable.Range(0, 8))
                {
                    Vector3 At(float r, int s, float z) => Quaternion.Euler(0f, 0f, 22.5f + s * 45f) * Vector3.up * r + new Vector3(0f, y, z);
                    Vector3 way = At(1f, side, 0f) + At(1f, side + 1, 0f) - Vector3.up * (2f * y);
                    void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 out_)
                    {
                        t.Face(Black, a, b, c, out_);
                        t.Face(Black, b, d, c, out_);
                    }
                    float hole = big * 0.42f;
                    Quad(At(big, side, 1.09f), At(big, side + 1, 1.09f), At(hole, side, 1.09f), At(hole, side + 1, 1.09f), Vector3.forward);
                    Quad(At(big, side, 0.95f), At(big, side + 1, 0.95f), At(hole, side, 0.95f), At(hole, side + 1, 0.95f), Vector3.back);
                    Quad(At(big, side, 0.95f), At(big, side + 1, 0.95f), At(big, side, 1.09f), At(big, side + 1, 1.09f), way);
                    Quad(At(hole, side, 0.95f), At(hole, side + 1, 0.95f), At(hole, side, 1.09f), At(hole, side + 1, 1.09f), -way);
                }
            return t.Save("Gate_Tree_Ball", mat);
        }

        // One gate's snow and ribbons (first part) and its lights and star (second), to the pine's four skirts.
        private static Mesh Trim(int gate, Mesh pine, int one, int two, bool ribbons)
        {
            if (pine == null) return null;
            var at = new List<Vector3>();
            var uv = new List<Vector2>();
            var parts = new[] { new List<int>(), new List<int>() };
            void Tri(int part, int colour, Vector3 a, Vector3 b, Vector3 c, Vector3 inside)
            {
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c - inside * 3f) < 0f) (b, c) = (c, b);
                foreach (var p in new[] { a, b, c })
                {
                    parts[part].Add(at.Count);
                    at.Add(p);
                    uv.Add(new Vector2((colour + 0.5f) / 32f, 0.5f));
                }
            }
            // The rims' corners, straight from the model, and each skirt's top.
            var rims = pine.vertices.Where(p => p.y > 1f && new Vector2(p.x, p.z).magnitude > 0.5f).GroupBy(p => Mathf.RoundToInt(p.y * 20f)).OrderBy(g => g.Key)
                .Select(g => g.GroupBy(p => Mathf.RoundToInt(Mathf.Atan2(p.x, p.z) * 20f)).Select(c => c.First()).OrderBy(p => Mathf.Atan2(p.x, p.z)).ToArray()).ToArray();
            var tops = pine.vertices.Where(p => new Vector2(p.x, p.z).magnitude < 0.02f && p.y > 3f).Select(p => p.y).Distinct().OrderBy(y => y).ToArray();
            int lit = 0;
            for (int s = 0; s < rims.Length && s < tops.Length; s++)
            {
                var top = Vector3.up * tops[s];
                bool last = s == rims.Length - 1;
                var ring = new List<Vector3>();
                for (int i = 0; i < rims[s].Length; i++)
                {
                    ring.Add(rims[s][i]);
                    ring.Add((rims[s][i] + rims[s][(i + 1) % rims[s].Length]) * 0.5f);
                }
                // Snow lies on it, further down at the corners.
                Vector3 Lies(int i, float thick)
                {
                    var rim = ring[i % ring.Count];
                    float down = (i % 2 == 0 ? last ? 0.62f : 0.88f : last ? 0.4f : 0.68f) + 0.05f * Mathf.Sin(i * 2.4f + s + gate);
                    var out_ = new Vector3(rim.x, 0f, rim.z).normalized;
                    return Vector3.Lerp(top, rim, down) + (out_ + Vector3.up * 0.7f) * thick;
                }
                for (int i = 0; i < ring.Count; i++)
                {
                    Vector3 a = Lies(i, 0.1f), b = Lies(i + 1, 0.1f), a0 = Lies(i, -0.05f), b0 = Lies(i + 1, -0.05f);
                    Tri(0, Snow, top + Vector3.up * 0.12f, a, b, top + Vector3.down * 2f);
                    Tri(0, Snow, a, a0, b0, (a + b) * 0.5f + Vector3.up);
                    Tri(0, Snow, a, b0, b, (a + b) * 0.5f + Vector3.up);
                }
                // A light at every corner and halfway.
                for (int i = 0; i < ring.Count; i += last ? 2 : 1)
                {
                    var way = new Vector3(ring[i].x, 0f, ring[i].z).normalized;
                    // (The lowest leaves lie on the floor: their lights sit on them, a bit further up.)
                    var p = s == 0 ? Vector3.Lerp(top, ring[i], 0.9f) + way * 0.07f : ring[i] + way * 0.05f + Vector3.down * 0.06f;
                    const float r = 0.085f;
                    var ends = new[] { Vector3.right * r, Vector3.forward * r, Vector3.left * r, Vector3.back * r };
                    int colour = lit++ % 2 == 0 ? one : two;
                    for (int k = 0; k < 4; k++)
                        foreach (int up in new[] { 1, -1 }) Tri(1, colour, p + ends[k], p + ends[(k + 1) % 4], p + Vector3.up * (up * r * 1.3f), p);
                }
            }
            // The star.
            var star = new Vector3(0f, tops[^1] + 0.5f, 0f);
            for (int i = 0; i < 10; i++)
            {
                Vector3 Tip(int n) => star + Quaternion.Euler(0f, 0f, n * 36f) * Vector3.up * (n % 2 == 0 ? 0.62f : 0.27f);
                foreach (float z in new[] { 0.14f, -0.14f }) Tri(1, Gold, star + Vector3.forward * z, Tip(i), Tip(i + 1), star);
            }
            if (ribbons)
                foreach (var (skirt, round) in new[] { (0, 0f), (0, 100f), (0, -100f), (1, 55f), (1, -55f), (2, 0f), (2, 150f), (1, 180f) })
                {
                    var turn = Quaternion.Euler(0f, round, 0f);
                    float far = rims[skirt].Max(p => new Vector2(p.x, p.z).magnitude);
                    var mid = turn * Vector3.forward * (far + 0.06f) + Vector3.up * (rims[skirt][0].y + 0.05f);
                    // (On the lowest leaves, not in the floor.)
                    if (skirt == 0) mid = Vector3.Lerp(Vector3.up * tops[0], turn * Vector3.forward * far + Vector3.up * rims[0][0].y, 0.68f) + turn * Vector3.forward * 0.12f;
                    void Slab(float thick, params Vector2[] edge)
                    {
                        Vector3 At(int i, float z) => mid + turn * new Vector3(edge[i % edge.Length].x, edge[i % edge.Length].y * 1.3f, z);
                        var inside = Vector3.zero;
                        for (int i = 0; i < edge.Length; i++) inside += At(i, 0f) / edge.Length;
                        for (int i = 0; i < edge.Length; i++)
                        {
                            Tri(0, Ribbon, At(i, thick), At(i + 1, thick), At(i, -thick), inside);
                            Tri(0, Ribbon, At(i + 1, thick), At(i + 1, -thick), At(i, -thick), inside);
                            if (i == 0 || i == edge.Length - 1) continue;
                            Tri(0, Ribbon, At(0, thick), At(i, thick), At(i + 1, thick), inside);
                            Tri(0, Ribbon, At(0, -thick), At(i, -thick), At(i + 1, -thick), inside);
                        }
                    }
                    foreach (int side in new[] { -1, 1 })
                    {
                        Slab(0.07f, new Vector2(0f, 0f), new Vector2(side * 0.42f, 0.2f), new Vector2(side * 0.42f, -0.14f));
                        Slab(0.04f, new Vector2(0f, 0f), new Vector2(side * 0.3f, -0.46f), new Vector2(side * 0.1f, -0.5f));
                    }
                    Slab(0.11f, new Vector2(-0.09f, -0.08f), new Vector2(-0.09f, 0.08f), new Vector2(0.09f, 0.08f), new Vector2(0.09f, -0.08f));
                }
            string path = $"{Folder}/Gate_Tree_{gate}_Trim.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool made = mesh == null;
            if (made) mesh = new Mesh();
            mesh.Clear();
            mesh.name = $"Gate_Tree_{gate}_Trim";
            mesh.SetVertices(at);
            mesh.SetUVs(0, uv);
            mesh.subMeshCount = 2;
            for (int i = 0; i < 2; i++) mesh.SetTriangles(parts[i], i);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            if (made)
            {
                if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Prefabs", "Paths");
                AssetDatabase.CreateAsset(mesh, path);
            }
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }
    }
}
