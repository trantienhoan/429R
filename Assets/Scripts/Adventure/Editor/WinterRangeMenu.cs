using System.Collections.Generic;
using System.Linq;
using System.Text;
using Game.Adventure;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Stuff = Game.Adventure.WinterRangeSettings.Stuff;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Adventure > Slime Field (docs/429-Gate1-Winter-Range.md): Set Up makes what gate 1's field needs, On and
    /// Off switch it. Re-runnable: it makes what's missing and fills empty slots; words, numbers and picks already there stay.
    /// - Resources/Winter Range Settings.asset.
    /// - Prefabs/Bonus/Slime_Field: the light hammer (Hammer_Tool's own mesh and materials, its middle at the grip, nothing else
    ///   of it), its see-through material, the plain blocks and the small chunks things break into.
    /// - Two new games in Adventure Settings' list ("range.bow", "range.hammer"), and the third, the Knight's Arsenal
    ///   ("range.arsenal", 2026-12-27), with the legendary sword and shield it lends out. The old ones stay in it.
    /// </summary>
    public static class WinterRangeMenu
    {
        private const string Tag = "[Slime Field]";
        private const string Root = "Tools/429 Game/Adventure/Slime Field/";
        public const string AssetPath = "Assets/Resources/" + WinterRangeSettings.ResourceName + ".asset";
        public const string Folder = "Assets/Prefabs/Bonus/Slime_Field";
        private const string Sfx = "Assets/Audio/SFX/", Xmas = "Assets/Themes/Christmas/", House = "Assets/Prefabs/PlayGround/House_Pieces/";
        private const string Map = "Assets/BallValley/Resources/BALLS/Map/", Bed = "Assets/Prefabs/BedRoom/";

        [MenuItem(Root + "Set Up", false, 40)]
        private static void Menu() => Debug.Log(Build());

        [MenuItem(Root + "On (Gate 1 = Archery And Infinity Hammer)", false, 41)]
        private static void TurnOn() => Debug.Log(Switch(true));

        [MenuItem(Root + "Off (Gate 1 Closed For Now)", false, 42)]
        private static void TurnOff() => Debug.Log(Switch(false));

        public static string Switch(bool on)
        {
            var set = AssetDatabase.LoadAssetAtPath<WinterRangeSettings>(AssetPath);
            if (set == null) return Tag + " no settings yet: Set Up first.";
            set.on = on;
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssetIfDirty(set);
            return $"{Tag} {(on ? "on: gate 1 asks for Archery or the Infinity Hammer" : "off: gate 1 is closed for now")}.";
        }

        public static string Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Tag + " not in Play mode.";
            var report = new StringBuilder(Tag + "\n");
            Directory(Folder);
            var set = AssetDatabase.LoadAssetAtPath<WinterRangeSettings>(AssetPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<WinterRangeSettings>();
                AssetDatabase.CreateAsset(set, AssetPath);
                report.AppendLine("  made " + AssetPath);
            }

            // The hammer.
            if (set.hammer == null) set.hammer = Hammer(report);
            if (set.outline == null && set.hammer != null) set.outline = Outline(set.hammer.GetComponent<MeshFilter>().sharedMesh, report);
            Sound(ref set.throwSound, "whoosh", report);

            // What the Knight's Arsenal lends out.
            Look(ref set.arsenalSword, "Assets/Prefabs/Items/Pie_Knight_Sword_Legendary.prefab", report);
            Look(ref set.arsenalShield, "Assets/Prefabs/Items/Pie_Knight_Shield_Legendary.prefab", report);
            Look(ref set.signController, "Assets/Models/Tutorial/UniversalController.fbx", report);
            if (set.signGold == null) set.signGold = AssetDatabase.LoadAssetAtPath<Material>("Assets/Prefabs/Items/Revive_Coin/Revive_Coin_Gold.mat");
            if (AssetDatabase.LoadAssetAtPath<GameObject>(ArsenalCard) == null) Card(set, report);

            // The slimes.
            if (set.slime == null) set.slime = Prefab("Assets/Prefabs/Bonus/Paint_Giant_Slime.prefab", report)?.GetComponent<Game.Bonus.GiantSlime>();
            if (set.flyer == null) set.flyer = Prefab("Assets/Prefabs/Enemies/Flying_Slime.prefab", report)?.GetComponent<Game.Enemies.FlyingSlime>();
            if (set.hopperPaint == null) set.hopperPaint = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Flying_Slime/Flying_Slime_Mat.mat");
            Look(ref set.popEffect, "Assets/Prefabs/Effects/Smoke/Smoke_Flash_Small_Puff_Green.prefab", report);
            Sounds(ref set.popSounds, report, "Slime_Splat_Cartoon");
            Sounds(ref set.laughs, report, "cute_laugh_2", "cute_laugh");
            Sound(ref set.bellSound, "Clear,_resonant_bell_2", report);
            if (set.hopSounds.Length == 0 && set.slime != null)
            {
                var hops = new SerializedObject(set.slime).FindProperty("hopSounds");
                set.hopSounds = Enumerable.Range(0, hops.arraySize).Select(i => hops.GetArrayElementAtIndex(i).objectReferenceValue as AudioClip).Where(c => c != null).ToArray();
            }

            // The field.
            Look(ref set.puff, "Assets/Prefabs/Effects/Smoke/Smoke_Flash_Small_Puff.prefab", report);
            Sounds(ref set.knockSounds, report, "wood_get_hit_1", "wood_get_hit_2");
            Look(ref set.sky, "Assets/Prefabs/Bases/Bonus_Stage_Sky.prefab", report);
            var snow = AssetDatabase.LoadAssetAtPath<Material>(Xmas + "Materials/Room_Snow_Floor_Mat_Xmas.mat");
            var block = Block("Range_Snow_Block", Packed(snow, report), report);
            var paint = AssetDatabase.LoadAssetAtPath<Material>(Xmas + "Materials/Xmas_Palette_Mat.mat");
            var wrap = AssetDatabase.LoadAssetAtPath<Material>(Xmas + "Materials/Xmas_Present_Mat.mat");
            var wood = AssetDatabase.LoadAssetAtPath<GameObject>(House + "House_Wood_Box.prefab")?.GetComponentInChildren<MeshRenderer>()?.sharedMaterial;
            var c = set.christmas;
            c.boxes = Presents(c.boxes, wrap, report);
            if (c.block == null) c.block = block;
            Look(ref c.post, Xmas + "Decor/Xmas_Candy_Cane.prefab", report);
            if (c.beam == null) c.beam = block;
            c.archOfPosts = true;
            var grounds = AssetDatabase.LoadAssetAtPath<AdventureSettings>("Assets/Resources/" + AdventureSettings.ResourceName + ".asset")?.gates;
            if (c.hills == null) c.hills = Hills("Range_Snow_Hills", snow, grounds != null ? grounds.snowTile : 4f, report);
            if (c.bell == null) c.bell = Bell(report);
            Looks(ref c.trees, report, Xmas + "Decor/Xmas_Small_Tree.prefab");
            Look(ref c.sled, House + "House_Sleigh.prefab", report);
            Look(ref c.crate, House + "House_Wood_Box.prefab", report);
            Look(ref c.farTree, Map + "Pine_Tall.fbx", report);
            if (c.hat == null) c.hat = Worn("Range_Santa_Hat", "Santa_Hat", paint, report);
            if (c.ball == null) c.ball = Worn("Range_Snowball", "Snowball_Plain", paint, report);
            Worn("Range_Pine_Cone", "Pine_Cone", paint, report);
            var h = set.halloween;
            Looks(ref h.boxes, report, "Assets/Prefabs/Items/Breakable/Paper_Box_1.prefab", "Assets/Prefabs/Items/Breakable/Paper_Box_3.prefab");
            Look(ref h.block, House + "House_Wood_Box.prefab", report);
            Look(ref h.post, House + "House_Candle_Land.prefab", report);
            if (h.beam == null) h.beam = h.block;
            // (Free Play's plain ground is nearly black: no lamp here, so this one is a little lit by itself.)
            if (h.ground == null) h.ground = Plain("Range_Night_Ground", new Color(0.15f, 0.19f, 0.12f), 0.3f);
            if (h.hills == null) h.hills = Hills("Range_Dark_Hills", h.ground, 40f, report);
            if (h.hills != null) Wear(h.hills, h.ground);
            if (h.boxStuff == Stuff.Parcel) h.boxStuff = Stuff.Paper;
            if (h.treeStuff == Stuff.Pine) h.treeStuff = Stuff.Needles;
            if (h.bell == null) h.bell = c.bell;
            Looks(ref h.trees, report, Map + "Pine_Short.fbx");
            Look(ref h.sled, House + "House_Wood_Barrel.prefab", report);
            Look(ref h.crate, House + "House_Wood_Box.prefab", report);
            Look(ref h.farTree, Map + "Pine_Tall.fbx", report);
            Look(ref h.hat, House + "House_Witch_Hat_2.prefab", report);
            Look(ref h.ball, House + "House_pumpkin_0.prefab", report);

            // What things break into.
            Pieces(set, Stuff.Snow, Xmas + "Models/Snow_Chunks_Plain.fbx", snow, 0.16f, report, "Snowman_Punch_Cartoon_Small");
            Pieces(set, Stuff.Parcel, Xmas + "Models/Present_Box_Pieces.fbx", wrap, 0.2f, report, "book_break_1", "book_break_2");
            Pieces(set, Stuff.Cane, Xmas + "Models/Present_Box_Pieces.fbx", wrap, 0.12f, report, "wood_furniture_break_1");
            Pieces(set, Stuff.Wood, Xmas + "Models/Present_Box_Pieces.fbx", wood, 0.2f, report, "wood_furniture_break_1", "wood_furniture_break_2");
            Pieces(set, Stuff.Gold, Folder + "/Range_Bell.prefab", null, 0.13f, report);
            Pieces(set, Stuff.Pine, Xmas + "Models/Snow_Chunks_Plain.fbx", snow, 0.16f, report, "wood_furniture_break_3");

            Pieces(set, Stuff.Paper, Xmas + "Models/Present_Box_Pieces.fbx", Plain("Range_Paper", new Color(0.55f, 0.4f, 0.26f), 0.12f), 0.2f, report, "book_break_1", "book_break_2");
            Pieces(set, Stuff.Needles, Xmas + "Models/Snow_Chunks_Plain.fbx", Plain("Range_Needles", new Color(0.13f, 0.3f, 0.14f), 0.2f), 0.16f, report, "wood_furniture_break_3");

            Games(report);
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            return report.ToString();
        }

        // The two new games, after the old ones.
        private static void Games(StringBuilder report)
        {
            var all = AssetDatabase.LoadAssetAtPath<AdventureSettings>("Assets/Resources/" + AdventureSettings.ResourceName + ".asset");
            if (all == null)
            {
                report.AppendLine("  no Adventure Settings");
                return;
            }
            void Game(string id, AdventureSettings.Kind kind, string title, string line, (int, int, int) medals, string model)
            {
                var a = System.Array.Find(all.gates.list, x => x.id == id);
                if (a == null)
                {
                    a = new AdventureSettings.Activity
                    {
                        id = id, gate = 1, kind = kind, title = title, line = line, time = "1 MINUTE", unit = "POINTS",
                        medals = new Vector3Int(medals.Item1, medals.Item2, medals.Item3),
                    };
                    all.gates.list = all.gates.list.Append(a).ToArray();
                    report.AppendLine($"  a new game: {title} ({id})");
                }
                Look(ref a.model, model, report);
                // (They went by points at first: 120, 250, 400.)
                if (a.medals.x >= 100)
                {
                    a.medals = new Vector3Int(medals.Item1, medals.Item2, medals.Item3);
                    report.AppendLine($"  {title}: medals at {a.medals.x}, {a.medals.y} and {a.medals.z} slimes");
                }
            }
            // (Slimes popped in a whole minute. First guesses: nobody has played for them yet.)
            Game("range.bow", AdventureSettings.Kind.RangeBow, "ARCHERY", "Shoot the slimes.", (3, 7, 11), "Assets/Prefabs/Weapon/Magic_Bow.prefab");
            Game("range.hammer", AdventureSettings.Kind.RangeHammer, "INFINITY HAMMER", "Grab, throw, grab again.", (3, 7, 11), "Assets/Prefabs/Weapon/Hammer_Tool.prefab");
            Game("range.arsenal", AdventureSettings.Kind.Arsenal, Arsenal.Title, "Cut, block, send it back.", (10, 20, 32), ArsenalCard);
            EditorUtility.SetDirty(all);
        }

        // ------------------------------------------------------------------------------------------------ what it makes

        // The range's hammer against the game's own: a light one, which doesn't hide the field.
        private const float HammerSize = 0.62f;

        // Hammer_Tool's look as one still mesh, in the space of its grip.
        private static GameObject Hammer(StringBuilder report)
        {
            const string from = "Assets/Prefabs/Weapon/Hammer_Tool.prefab";
            var root = PrefabUtility.LoadPrefabContents(from);
            try
            {
                var grab = root.GetComponentInChildren<XRGrabInteractable>(true);
                var grip = grab != null && grab.attachTransform != null ? grab.attachTransform : root.transform;
                var toGrip = Matrix4x4.Scale(Vector3.one * HammerSize) * Matrix4x4.TRS(grip.position, grip.rotation, Vector3.one).inverse;
                var parts = new List<CombineInstance>();
                var mats = new List<Material>();
                foreach (var r in root.GetComponentsInChildren<Renderer>())
                {
                    Mesh mesh = null;
                    var at = r.transform.localToWorldMatrix;
                    if (r is SkinnedMeshRenderer skin)
                    {
                        mesh = new Mesh();
                        skin.BakeMesh(mesh, true);
                    }
                    else if (r is MeshRenderer && r.TryGetComponent(out MeshFilter filter)) mesh = Copy(filter.sharedMesh);
                    if (mesh == null) continue;
                    for (int i = 0; i < mesh.subMeshCount; i++)
                    {
                        parts.Add(new CombineInstance { mesh = mesh, subMeshIndex = i, transform = toGrip * at });
                        mats.Add(r.sharedMaterials[Mathf.Min(i, r.sharedMaterials.Length - 1)]);
                    }
                }
                var made = new Mesh { name = "Range_Hammer" };
                made.CombineMeshes(parts.ToArray(), false, true);
                made.RecalculateBounds();
                made.UploadMeshData(false);
                Keep(made, Folder + "/Range_Hammer.asset");
                report.AppendLine($"  Range_Hammer: {made.vertexCount} vertices, {mats.Count} material(s), {made.bounds.size.magnitude:0.00} m");
                return Thing("Range_Hammer", made, mats.ToArray());
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static GameObject Thing(string name, Mesh mesh, params Material[] mats)
        {
            var go = new GameObject(name);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var look = go.AddComponent<MeshRenderer>();
            look.sharedMaterials = mats;
            look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            look.receiveShadows = false;
            var made = PrefabUtility.SaveAsPrefabAsset(go, $"{Folder}/{name}.prefab");
            Object.DestroyImmediate(go);
            return made;
        }

        private const string ArsenalCard = Folder + "/Range_Arsenal_Card.prefab";

        // The Knight's Arsenal on its card: the shield from the front, the sword across it (their own meshes and materials).
        private static void Card(WinterRangeSettings set, StringBuilder report)
        {
            if (set.arsenalSword == null || set.arsenalShield == null) return;
            var root = new GameObject("Range_Arsenal_Card");
            void Part(GameObject from, string name, Vector3 at, Quaternion turn)
            {
                var part = from.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(m => m.name == name && m.sharedMesh != null);
                if (part == null)
                {
                    report.AppendLine($"  MISSING {name} in {from.name}");
                    return;
                }
                var holder = new GameObject(name + " Holder").transform;
                holder.SetParent(root.transform, false);
                holder.localPosition = at;
                holder.localRotation = turn;
                var go = new GameObject(name);
                go.transform.SetParent(holder, false);
                go.transform.localRotation = Quaternion.Inverse(from.transform.rotation) * part.transform.rotation;
                go.transform.localScale = part.transform.lossyScale;
                go.transform.localPosition = go.transform.localRotation * Vector3.Scale(-part.sharedMesh.bounds.center, go.transform.localScale);
                go.AddComponent<MeshFilter>().sharedMesh = part.sharedMesh;
                var look = go.AddComponent<MeshRenderer>();
                look.sharedMaterials = part.GetComponent<MeshRenderer>().sharedMaterials;
                look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                look.receiveShadows = false;
            }
            // (A card's front is -z. The shield's own is -x, the sword's flat side x and its tip down.)
            Part(set.arsenalShield, "Pie_Knight_Shield", Vector3.zero, Quaternion.Euler(0f, -90f, 0f));
            Part(set.arsenalSword, "Sword", new Vector3(0f, 0f, -0.12f), Quaternion.Euler(0f, 0f, 145f) * Quaternion.Euler(0f, -90f, 0f));
            PrefabUtility.SaveAsPrefabAsset(root, ArsenalCard);
            Object.DestroyImmediate(root);
            report.AppendLine("  made " + ArsenalCard);
        }

        // The hammer's outline: its shape hardly tinted, and a line round it (the same shape a little bigger, inside out; the tint
        // in front hides all of it but the rim).
        private static GameObject Outline(Mesh from, StringBuilder report)
        {
            const float line = 0.005f;
            var spot = new Dictionary<Vector3Int, int>();
            var at = new List<Vector3>();
            var tris = new List<int>();
            var all = from.vertices;
            foreach (int i in from.triangles)
            {
                var key = Vector3Int.RoundToInt(all[i] * 5000f);
                if (!spot.TryGetValue(key, out int n))
                {
                    spot[key] = n = at.Count;
                    at.Add(all[i]);
                }
                tris.Add(n);
            }
            var normals = new Vector3[at.Count];
            for (int i = 0; i < tris.Count; i += 3)
            {
                var n = Vector3.Cross(at[tris[i + 1]] - at[tris[i]], at[tris[i + 2]] - at[tris[i]]).normalized;
                for (int k = 0; k < 3; k++) normals[tris[i + k]] += n;
            }
            int count = at.Count;
            for (int i = 0; i < count; i++) at.Add(at[i] + normals[i].normalized * line);
            var hull = new List<int>();
            for (int i = 0; i < tris.Count; i += 3) hull.AddRange(new[] { tris[i] + count, tris[i + 2] + count, tris[i + 1] + count });
            var mesh = new Mesh { name = "Range_Hammer_Outline", subMeshCount = 2 };
            mesh.SetVertices(at);
            mesh.SetTriangles(tris, 0);
            mesh.SetTriangles(hull, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            Keep(mesh, Folder + "/Range_Hammer_Outline.asset");
            report.AppendLine($"  Range_Hammer_Outline: {mesh.vertexCount} vertices");
            return Thing("Range_Hammer_Outline", mesh, Clear("Range_Outline_Tint", new Color(0.6f, 0.95f, 1f, 0.07f), true, 3000), Clear("Range_Outline_Line", new Color(0.7f, 1f, 1f, 0.85f), false, 3001));
        }

        // Flat and see-through. Deep: it still hides what's behind it (the line, drawn after it).
        private static Material Clear(string name, Color colour, bool deep, int queue)
        {
            string path = $"{Folder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            mat = new Material(Shader.Find("429/Effects/Range Outline")) { name = name, renderQueue = queue };
            mat.SetFloat("_Hides", deep ? 1f : 0f);
            mat.SetColor("_Color", colour);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        // One plain colour, a little lit by itself.
        private static Material Plain(string name, Color colour, float lit)
        {
            string path = $"{Folder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            mat.SetColor("_BaseColor", colour);
            mat.SetFloat("_Smoothness", 0.05f);
            mat.SetFloat("_SpecularHighlights", 0f);
            mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            mat.SetColor("_EmissionColor", colour * lit);
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static void Wear(GameObject prefab, Material mat)
        {
            var look = prefab.GetComponentInChildren<MeshRenderer>();
            if (look == null || look.sharedMaterial == mat) return;
            look.sharedMaterial = mat;
            EditorUtility.SetDirty(prefab);
        }

        // The snow of the wall: the ground's own, a little lit by itself, so it stands out against it.
        private static Material Packed(Material snow, StringBuilder report)
        {
            const string path = Folder + "/Range_Packed_Snow.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null || snow == null) return mat;
            mat = new Material(snow) { name = "Range_Packed_Snow" };
            mat.SetColor("_BaseColor", new Color(0.95f, 0.98f, 1f));
            mat.SetColor("_EmissionColor", new Color(0.2f, 0.25f, 0.32f));
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            AssetDatabase.CreateAsset(mat, path);
            report.AppendLine("  made " + path);
            return mat;
        }

        // Low rolling hills in a ring, over the dark strip between the ground's end and the sky.
        private static GameObject Hills(string name, Material mat, float tile, StringBuilder report)
        {
            const int round = 36;
            string path = $"{Folder}/{name}.prefab";
            var have = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (have != null || mat == null) return have;
            var at = new List<Vector3>();
            var uv = new List<Vector2>();
            var tris = new List<int>();
            for (int i = 0; i <= round; i++)
            {
                float a = i / (float)round * Mathf.PI * 2f;
                float high = 3.3f + 0.75f * Mathf.Sin(a * 3f + 0.7f) + 0.45f * Mathf.Sin(a * 7f);
                foreach (var (far, up) in new[] { (14.5f, -0.05f), (17f, high * 0.55f), (19.4f, high) })
                {
                    var p = new Vector3(Mathf.Sin(a) * far, up, Mathf.Cos(a) * far);
                    at.Add(p);
                    uv.Add(new Vector2(p.x, p.z) / tile);
                }
                if (i == round) break;
                for (int k = 0; k < 2; k++)
                {
                    int n = i * 3 + k;
                    tris.AddRange(new[] { n, n + 1, n + 3, n + 1, n + 4, n + 3 });
                }
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(at);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            Keep(mesh, $"{Folder}/{name}.asset");
            report.AppendLine($"  {name}: {mesh.vertexCount} vertices");
            return Thing(name, mesh, mat);
        }

        // A Christmas model in its own material (the files come without one).
        private static GameObject Worn(string name, string model, Material mat, StringBuilder report)
        {
            var have = AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/{name}.prefab");
            if (have != null) return have;
            var from = Prefab(Xmas + "Models/" + model + ".fbx", report);
            if (from == null || mat == null) return null;
            var go = Object.Instantiate(from);
            go.name = name;
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(_ => mat).ToArray();
            var made = PrefabUtility.SaveAsPrefabAsset(go, $"{Folder}/{name}.prefab");
            Object.DestroyImmediate(go);
            return made;
        }

        // Dreamland's little gold bell, by itself.
        private static GameObject Bell(StringBuilder report)
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Dreamland/Meshes/Dream_Bell_26.asset");
            var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Bowling/SlimeBowl_Palette.mat");
            if (mesh != null && mat != null) return Thing("Range_Bell", mesh, mat);
            report.AppendLine("  MISSING the bell's mesh or material");
            return null;
        }

        // A plain block of packed snow: one closed box a little narrower at the top, its foot in the middle.
        private static GameObject Block(string name, Material mat, StringBuilder report)
        {
            string path = $"{Folder}/{name}.prefab";
            var have = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (have != null || mat == null) return have;
            const float t = 0.46f;
            var low = new[] { new Vector3(-0.5f, 0f, -0.5f), new Vector3(0.5f, 0f, -0.5f), new Vector3(0.5f, 0f, 0.5f), new Vector3(-0.5f, 0f, 0.5f) };
            var top = new[] { new Vector3(-t, 1f, -t), new Vector3(t, 1f, -t), new Vector3(t, 1f, t), new Vector3(-t, 1f, t) };
            var at = new List<Vector3>();
            var uv = new List<Vector2>();
            var tris = new List<int>();
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int n = at.Count;
                at.AddRange(new[] { a, b, c, d });
                uv.AddRange(new[] { new Vector2(0f, 0f), new Vector2(0.3f, 0f), new Vector2(0.3f, 0.3f), new Vector2(0f, 0.3f) });
                tris.AddRange(new[] { n, n + 2, n + 1, n, n + 3, n + 2 });
            }
            for (int i = 0; i < 4; i++) Quad(low[i], low[(i + 1) % 4], top[(i + 1) % 4], top[i]);
            Quad(top[0], top[1], top[2], top[3]);
            Quad(low[3], low[2], low[1], low[0]);
            var mesh = new Mesh { name = name };
            mesh.SetVertices(at);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            Keep(mesh, $"{Folder}/{name}.asset");
            report.AppendLine($"  {name}: {mesh.vertexCount} vertices");
            return Thing(name, mesh, mat);
        }

        // Up to four of a model's pieces as small meshes of their own: a metre across, their middle in the middle.
        private static void Pieces(WinterRangeSettings set, Stuff stuff, string model, Material mat, float size, StringBuilder report, params string[] sounds)
        {
            var c = set.Of(stuff);
            if (c == null)
            {
                c = new WinterRangeSettings.Chunks { stuff = stuff, size = new Vector2(size * 0.7f, size * 1.2f) };
                set.chunks = set.chunks.Append(c).ToArray();
            }
            Sounds(ref c.sounds, report, sounds);
            if (c.meshes.Length > 0 && c.material != null) return;
            var from = Prefab(model, report);
            if (from == null) return;
            var parts = from.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh != null).OrderBy(f => f.sharedMesh.vertexCount).Take(4).ToList();
            var made = new List<Mesh>();
            foreach (var f in parts)
            {
                var mesh = Copy(f.sharedMesh);
                var at = mesh.vertices;
                var middle = mesh.bounds.center;
                float most = Mathf.Max(0.0001f, Mathf.Max(mesh.bounds.size.x, mesh.bounds.size.y, mesh.bounds.size.z));
                for (int i = 0; i < at.Length; i++) at[i] = (at[i] - middle) / most;
                mesh.vertices = at;
                mesh.RecalculateBounds();
                mesh.name = $"Range_{stuff}_{made.Count + 1}";
                Keep(mesh, $"{Folder}/{mesh.name}.asset");
                made.Add(mesh);
            }
            c.meshes = made.ToArray();
            c.material = mat != null ? mat : parts.Count > 0 ? parts[0].GetComponent<MeshRenderer>().sharedMaterial : null;
            report.AppendLine($"  {stuff} chunks: {string.Join(", ", made.Select(m => m.vertexCount))} vertices, {(c.material != null ? c.material.name : "no material")}");
        }

        // A mesh's own copy that can be read (the models' own can't, in a build).
        private static Mesh Copy(Mesh from)
        {
            using var data = MeshUtility.AcquireReadOnlyMeshData(from);
            var d = data[0];
            var at = new Unity.Collections.NativeArray<Vector3>(d.vertexCount, Unity.Collections.Allocator.Temp);
            var normals = new Unity.Collections.NativeArray<Vector3>(d.vertexCount, Unity.Collections.Allocator.Temp);
            var uv = new Unity.Collections.NativeArray<Vector2>(d.vertexCount, Unity.Collections.Allocator.Temp);
            d.GetVertices(at);
            if (d.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Normal)) d.GetNormals(normals);
            if (d.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0)) d.GetUVs(0, uv);
            var made = new Mesh { name = from.name, indexFormat = from.indexFormat };
            made.SetVertices(at);
            made.SetNormals(normals);
            made.SetUVs(0, uv);
            made.subMeshCount = d.subMeshCount;
            for (int i = 0; i < d.subMeshCount; i++)
            {
                var part = new Unity.Collections.NativeArray<int>(d.GetSubMesh(i).indexCount, Unity.Collections.Allocator.Temp);
                d.GetIndices(part, i);
                made.SetIndices(part, MeshTopology.Triangles, i);
                part.Dispose();
            }
            at.Dispose();
            normals.Dispose();
            uv.Dispose();
            made.RecalculateBounds();
            return made;
        }

        // Over the one there (its references stay good).
        private static void Keep(Mesh mesh, string path)
        {
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
        }

        // ------------------------------------------------------------------------------------------------ helpers

        private static void Directory(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int cut = path.LastIndexOf('/');
            Directory(path.Substring(0, cut));
            AssetDatabase.CreateFolder(path.Substring(0, cut), path.Substring(cut + 1));
        }

        // The present's model holds the same box in five colours, all in one place: a prefab for each colour, and the piles take them
        // in turn (the second place in the list never comes in the two piles: white, it's hard to see on snow). What was picked by
        // hand stays.
        private static GameObject[] Presents(GameObject[] have, Material mat, StringBuilder report)
        {
            const string first = "Range_Present", box = "Present_Box";
            if (have.Length > 1 || (have.Length == 1 && (have[0] == null || have[0].name != first))) return have;
            var from = Prefab(Xmas + "Models/" + box + ".fbx", report);
            if (from == null || mat == null) return have;
            var made = new List<GameObject>();
            foreach (string colour in new[] { "", "_White", "_Blue", "_Gold", "_Green" })
            {
                string path = $"{Folder}/{first}{colour}.prefab";
                var old = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (old == null || old.GetComponentsInChildren<MeshFilter>(true).Length != 1)
                {
                    var go = Object.Instantiate(from);
                    go.name = first + colour;
                    foreach (var f in go.GetComponentsInChildren<MeshFilter>()) if (f.name != box + colour) Object.DestroyImmediate(f.gameObject);
                    var r = go.GetComponentInChildren<MeshRenderer>();
                    if (r != null)
                    {
                        r.sharedMaterials = r.sharedMaterials.Select(_ => mat).ToArray();
                        old = PrefabUtility.SaveAsPrefabAsset(go, path);
                    }
                    else report.AppendLine($"  MISSING {box}{colour} in {box}.fbx");
                    Object.DestroyImmediate(go);
                }
                if (old != null) made.Add(old);
            }
            report.AppendLine($"  the piles' presents: {made.Count} colours, each by itself");
            return made.ToArray();
        }

        private static GameObject Prefab(string path, StringBuilder report)
        {
            var found = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (found == null) report.AppendLine("  MISSING " + path);
            return found;
        }

        private static void Look(ref GameObject slot, string path, StringBuilder report)
        {
            if (slot == null) slot = Prefab(path, report);
        }

        private static void Looks(ref GameObject[] slot, StringBuilder report, params string[] paths)
        {
            if (slot != null && slot.Length > 0) return;
            slot = paths.Select(p => Prefab(p, report)).Where(p => p != null).ToArray();
        }

        private static AudioClip Clip(string name, StringBuilder report)
        {
            var found = AssetDatabase.LoadAssetAtPath<AudioClip>(Sfx + name + ".wav");
            if (found == null) report.AppendLine("  MISSING sound " + name);
            return found;
        }

        private static void Sound(ref AudioClip slot, string name, StringBuilder report)
        {
            if (slot == null) slot = Clip(name, report);
        }

        private static void Sounds(ref AudioClip[] slot, StringBuilder report, params string[] names)
        {
            if (slot != null && slot.Length > 0) return;
            slot = names.Select(n => Clip(n, report)).Where(c => c != null).ToArray();
        }
    }
}
