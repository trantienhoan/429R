using System.Collections.Generic;
using System.Linq;
using System.Text;
using Game.Bonus;
using Game.Bonus.Editor;
using Game.Themes;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Theme > Christmas Setup > 27 Whack Christmas (user picks W1 + W2, 2026-12-15). Re-runnable.
    /// On Whack_Machine (13 heads), each a new part switched on by a theme row at Christmas (the old part off), note
    /// "Whack Christmas"; Halloween is as it was:
    /// - W1 heads: the gold head = a wrapped present (the user's Present_Box model, its gold look, Xmas_Present_Mat; it
    ///   still spins), the skull = a lump of coal (a PlayGround rock in the clock hands' near-black; it breaks into coal
    ///   pieces), the time head = a bauble (the green time ball without its snow face, a gold cap on top; "+2s" stays).
    /// - W2 machine: snow along the table's outer edge and its two sides (a lumpy band on the cabinet, the Snowman
    ///   Bridge's snow), coloured fairy lights round the scoreboard (the back road's bulb colours), and the title
    ///   "WHACK-A-SNOWMAN" (a red copy of the title; the old one off).
    /// The songs stay the jigsaw ones at Christmas too (user 2026-12-15, W3: "Keep the old songs").
    /// Works with the theme on Christmas (the new parts are off as built: their Halloween value is off either way).
    /// Never runs Set Up Whack-a-Pumpkin.
    /// </summary>
    public static class ThemeWhackChristmasMenu
    {
        private const string MenuPath = "Tools/429 Game/Theme/Christmas Setup/27 Whack Christmas";
        public const string Note = "Whack Christmas";
        private const string MachinePath = "Assets/Prefabs/Bonus/Whack/Whack_Machine.prefab";
        private const string PresentFbx = ChristmasThemeSetup.ModelsFolder + "/Present_Box.fbx";
        private const string PresentMesh = "Present_Box";
        private const string CoalFbx = "Assets/Models/PlayGround/rock_1_small.fbx";
        private const string CoalMatPath = "Assets/Materials/Whack/Whack_Clock_Hand_Mat.mat";
        // The coal's own look (user 2026-12-15: "make the coal lump easier to see"): a copy of the clock hands' material,
        // charcoal grey and glossy so it catches the light in a dark hole. Remade every run.
        private const string CoalLookPath = ChristmasThemeSetup.MaterialsFolder + "/Whack_Xmas_Coal_Mat.mat";
        private static readonly Color CoalColour = new(0.2f, 0.19f, 0.2f, 1f);
        private const float CoalGloss = 0.8f;
        // The coal's size: the head's (the skull was 0.9), and at least this share of its width tall (the rock is flat).
        private const float CoalSize = 1.05f;
        private const float CoalTallShare = 0.65f;
        private const string GoldMatPath = "Assets/Prefabs/Items/Revive_Coin/Revive_Coin_Gold.mat";
        private const string RimMeshPath = ChristmasThemeSetup.Folder + "/Whack_Xmas_Snow_Rim.asset";
        private const string BoardBulbsPath = ChristmasThemeSetup.Folder + "/Whack_Xmas_Board_Bulbs.asset";
        private const string Title = "WHACK-A-SNOWMAN";
        private static readonly Color TitleColour = new(1f, 0.3f, 0.25f, 1f);

        // The new parts' names (also how the round knows the coal: its pieces take its colour).
        private const string PresentPart = "Xmas_Present";
        private const string CoalPart = "Xmas_Coal";
        private const string CapPart = "Xmas_Bauble_Cap";
        private const string RimPart = "Xmas_Snow_Rim";
        private const string BulbsPart = "Xmas_Board_Bulbs";
        private const string TitlePart = "Title_Xmas";

        // Sizes, in metres: the snow band's width and height, the board's bulbs.
        private const float RimWidth = 0.07f;
        private const float RimHeight = 0.035f;
        private const float BulbSpacing = 0.1f;
        private const float BulbSize = 0.05f;
        private const float HaloSize = 0.13f;

        [MenuItem(MenuPath, false, 66)]
        private static void Menu() => Build();

        [MenuItem(MenuPath, true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        public static string Build()
        {
            var report = new StringBuilder("[Whack Christmas]");
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log(report + " not in Play mode.");
            var meshes = AssetDatabase.LoadAllAssetsAtPath(PresentFbx).OfType<Mesh>().ToList();
            var present = meshes.FirstOrDefault(m => m.name == PresentMesh + "_Gold") ?? meshes.FirstOrDefault(m => m.name == PresentMesh);
            var presentMat = AssetDatabase.LoadAssetAtPath<Material>(ThemePresentBoxMenu.PresentMatPath);
            var coal = AssetDatabase.LoadAllAssetsAtPath(CoalFbx).OfType<Mesh>().FirstOrDefault();
            var coalMat = CoalLook(AssetDatabase.LoadAssetAtPath<Material>(CoalMatPath));
            var goldMat = AssetDatabase.LoadAssetAtPath<Material>(GoldMatPath);
            var snowMat = AssetDatabase.LoadAssetAtPath<Material>(SnowmanBridgeSetupMenu.BridgeSnowPath);
            var glow = AssetDatabase.LoadAssetAtPath<Material>(SnowmanBridgeSetupMenu.BulbGlowPath);
            var side = AssetDatabase.LoadAssetAtPath<Game.Runner.BackRoadSide>(ThemeBackRoadSideMenu.SidePath);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(MachinePath) == null || present == null || presentMat == null ||
                coal == null || coalMat == null || goldMat == null)
                return Log(report + $" missing one of {MachinePath}, {PresentFbx}, {ThemePresentBoxMenu.PresentMatPath}, {CoalFbx}, " +
                           $"{CoalMatPath}, {GoldMatPath}: nothing changed.");

            // 1. The new parts on the machine (off), and the rows' list.
            var on = new List<string>();
            var off = new List<string>();
            int heads = 0;
            var root = PrefabUtility.LoadPrefabContents(MachinePath);
            try
            {
                foreach (var head in root.GetComponentsInChildren<WhackHead>(true))
                {
                    var looks = new SerializedObject(head).FindProperty("looks");
                    if (looks == null || looks.arraySize < 5) continue;
                    GameObject Look(WhackHead.Kind k) => looks.GetArrayElementAtIndex((int)k).objectReferenceValue as GameObject;
                    var normal = Look(WhackHead.Kind.Normal);
                    var gold = Look(WhackHead.Kind.Gold);
                    var clock = Look(WhackHead.Kind.Clock);
                    var skull = Look(WhackHead.Kind.Skull);
                    if (normal == null || gold == null || clock == null || skull == null) continue;
                    var normalModel = Model(normal.transform);
                    if (normalModel == null || !LocalBounds(normal.transform, normalModel, out var headBox)) continue;
                    heads++;

                    // The present, the size of a head (it spins with the gold look).
                    var goldModel = Model(gold.transform);
                    Swap(gold.transform, PresentPart, present, Enumerable.Repeat(presentMat, Mathf.Max(1, present.subMeshCount)).ToArray(),
                         headBox, Mathf.Max(headBox.size.x, headBox.size.y, headBox.size.z) * 0.95f);
                    on.Add(ThemeMenu.PathOf(gold.transform.Find(PresentPart), root.transform));
                    if (goldModel != null) off.Add(ThemeMenu.PathOf(goldModel, root.transform));

                    // The lump of coal, the size of the skull.
                    var skullModel = Model(skull.transform);
                    var skullBox = headBox;
                    if (skullModel != null) LocalBounds(skull.transform, skullModel, out skullBox);
                    Swap(skull.transform, CoalPart, coal, new[] { coalMat }, skullBox, Mathf.Max(skullBox.size.x, skullBox.size.y, skullBox.size.z) * CoalSize);
                    Chunky(skull.transform.Find(CoalPart), coal.bounds, skullBox);
                    on.Add(ThemeMenu.PathOf(skull.transform.Find(CoalPart), root.transform));
                    if (skullModel != null) off.Add(ThemeMenu.PathOf(skullModel, root.transform));

                    // The bauble: the time ball without its snow face, and a gold cap on its top.
                    var clockModel = Model(clock.transform);
                    if (clockModel != null && LocalBounds(clock.transform, clockModel, out var ballBox))
                    {
                        Cap(clock.transform, ballBox, goldMat);
                        on.Add(ThemeMenu.PathOf(clock.transform.Find(CapPart), root.transform));
                        var face = clockModel.Find("Snow_Face");
                        if (face != null) off.Add(ThemeMenu.PathOf(face, root.transform));
                    }
                }

                // The snow on the table's edge.
                var cabinet = Find(root.transform, "Whack_Cabinet");
                if (cabinet != null && snowMat != null && cabinet.TryGetComponent(out MeshFilter cabinetFilter) && cabinetFilter.sharedMesh != null)
                {
                    var rim = SnowmanBridgeSetupMenu.MeshAsset(RimMeshPath, "Whack_Xmas_Snow_Rim");
                    if (RimMesh(rim, cabinetFilter.sharedMesh, cabinet.lossyScale, report))
                    {
                        EditorUtility.SetDirty(rim);
                        var part = Part(cabinet, RimPart, rim, snowMat);
                        on.Add(ThemeMenu.PathOf(part, root.transform));
                    }
                }
                else report.Append(" no Whack_Cabinet mesh or snow material: no snow rim;");

                // The fairy lights round the board.
                var board = Find(root.transform, "Whack_Scoreboard");
                var stand = Find(root.transform, "Stand_Spot");
                if (board != null && glow != null && side != null && side.bulbColours != null && side.bulbColours.Length > 0 &&
                    board.TryGetComponent(out MeshFilter boardFilter) && boardFilter.sharedMesh != null)
                {
                    var bulbs = SnowmanBridgeSetupMenu.MeshAsset(BoardBulbsPath, "Whack_Xmas_Board_Bulbs");
                    var part = Part(board, BulbsPart, bulbs, glow);
                    var s = board.lossyScale;
                    part.localScale = new Vector3(1f / Mathf.Max(0.0001f, Mathf.Abs(s.x)), 1f / Mathf.Max(0.0001f, Mathf.Abs(s.y)), 1f / Mathf.Max(0.0001f, Mathf.Abs(s.z)));
                    int n = BoardBulbs(bulbs, boardFilter.sharedMesh, board, part, stand != null ? stand.position : root.transform.position, side);
                    EditorUtility.SetDirty(bulbs);
                    report.Append($" {n} bulbs round the board;");
                    on.Add(ThemeMenu.PathOf(part, root.transform));
                }
                else report.Append(" no Whack_Scoreboard mesh or bulb colours: no board lights;");

                // The title.
                var title = root.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t => t.name == "Title" && t.transform.parent != null && t.transform.parent.name == "Scoreboard");
                if (title != null)
                {
                    var old = title.transform.parent.Find(TitlePart);
                    if (old != null) Object.DestroyImmediate(old.gameObject);
                    var copy = Object.Instantiate(title.gameObject, title.transform.parent);
                    copy.name = TitlePart;
                    copy.transform.SetSiblingIndex(title.transform.GetSiblingIndex() + 1);
                    var text = copy.GetComponent<TMP_Text>();
                    text.text = Title;
                    text.color = TitleColour;
                    copy.SetActive(false);
                    on.Add(ThemeMenu.PathOf(copy.transform, root.transform));
                    off.Add(ThemeMenu.PathOf(title.transform, root.transform));
                }
                else report.Append(" no Scoreboard/Title: the title stays;");

                PrefabUtility.SaveAsPrefabAsset(root, MachinePath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            report.Append($" {heads} heads: present, coal, bauble;");

            // 2. The rows.
            var pack = ThemeMenu.Pack(ThemeState.Christmas);
            var machine = AssetDatabase.LoadAssetAtPath<GameObject>(MachinePath);
            int updated = off.Count(p => pack.swaps.Any(r => r.asset == machine && r.path == p && r.component == "GameObject" && r.property == "m_IsActive"));
            var specs = on.Where(p => p != null).Select(p => Spec(p, true))
                .Concat(off.Where(p => p != null).Select(p => Spec(p, false))).ToList();
            ThemeMenu.SetRows(pack, MachinePath, specs);
            report.Append($" {specs.Count} rows on Whack_Machine ({updated} of them were there: the time heads' snow faces);");
            AssetDatabase.SaveAssets();
            report.Append($" theme now {ThemeMenu.Current}, the pack has {pack.swaps.Count} rows.");
            return Log(report.ToString());
        }

        private static ThemeSwap Spec(string path, bool on) => new()
        {
            path = path, component = "GameObject", property = "m_IsActive", kind = ThemeValueKind.Active,
            themeFloat = on ? 1f : 0f, note = Note,
        };

        // The look's own model: its first child with a mesh that isn't a label or a part of ours.
        private static Transform Model(Transform look)
        {
            foreach (Transform c in look)
            {
                if (c.name.StartsWith("Xmas_") || c.GetComponent<TMP_Text>() != null) continue;
                if (c.GetComponentInChildren<MeshFilter>(true) != null) return c;
            }
            return null;
        }

        // The box round a part's meshes (not labels, not our parts), in Space's own space.
        private static bool LocalBounds(Transform space, Transform part, out Bounds box)
        {
            box = default;
            bool any = false;
            foreach (var mf in part.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null || mf.GetComponent<TMP_Text>() != null || mf.name.StartsWith("Xmas_") || mf.name == "Snow_Face") continue;
                var m = space.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                var b = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                    var p = m.MultiplyPoint3x4(corner);
                    if (!any) { box = new Bounds(p, Vector3.zero); any = true; }
                    else box.Encapsulate(p);
                }
            }
            return any;
        }

        // A new part in the look (made again on a re-run): the mesh fitted to Size across its biggest side, standing on
        // the old model's bottom, in its middle. Off as built.
        private static void Swap(Transform look, string name, Mesh mesh, Material[] mats, Bounds where, float size)
        {
            var old = look.Find(name);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var go = new GameObject(name);
            go.transform.SetParent(look, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = mats;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var mb = mesh.bounds;
            float scale = size / Mathf.Max(0.0001f, Mathf.Max(mb.size.x, mb.size.y, mb.size.z));
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one * scale;
            go.transform.localPosition = new Vector3(where.center.x - mb.center.x * scale, where.min.y - mb.min.y * scale, where.center.z - mb.center.z * scale);
            go.SetActive(false);
        }

        // The coal's material (see CoalLookPath): made from the clock hands' once, its colour and gloss set every run.
        private static Material CoalLook(Material from)
        {
            if (from == null) return null;
            var mat = AssetDatabase.LoadAssetAtPath<Material>(CoalLookPath);
            if (mat == null)
            {
                mat = new Material(from) { name = "Whack_Xmas_Coal_Mat" };
                AssetDatabase.CreateAsset(mat, CoalLookPath);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", CoalColour);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", CoalColour);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", CoalGloss);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // The rock is flat: stretched up to Coal Tall Share of its width, still sitting on the skull's bottom.
        private static void Chunky(Transform coal, Bounds mesh, Bounds where)
        {
            if (coal == null) return;
            var s = coal.localScale;
            float wide = Mathf.Max(mesh.size.x, mesh.size.z) * s.x;
            float tall = mesh.size.y * s.y;
            if (tall <= 0.0001f || tall >= wide * CoalTallShare) return;
            s.y *= wide * CoalTallShare / tall;
            coal.localScale = s;
            var p = coal.localPosition;
            coal.localPosition = new Vector3(p.x, where.min.y - mesh.min.y * s.y, p.z);
        }

        // The bauble's gold cap: a short cylinder sunk a little into the top of the ball.
        private static void Cap(Transform look, Bounds ball, Material gold)
        {
            var old = look.Find(CapPart);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var cap = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(cap.GetComponent<Collider>());
            cap.name = CapPart;
            cap.transform.SetParent(look, false);
            float width = Mathf.Min(ball.size.x, ball.size.z) * 0.3f;
            float tall = ball.size.y * 0.12f;
            // (A cylinder primitive is 2 tall: its scale's y is half the height.)
            cap.transform.localScale = new Vector3(width, tall * 0.5f, width);
            cap.transform.localPosition = new Vector3(ball.center.x, ball.max.y + tall * 0.5f - ball.size.y * 0.03f, ball.center.z);
            cap.transform.localRotation = Quaternion.identity;
            var r = cap.GetComponent<MeshRenderer>();
            r.sharedMaterial = gold;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            cap.SetActive(false);
        }

        private static Transform Part(Transform parent, string name, Mesh mesh, Material mat)
        {
            var old = parent.Find(name);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = mat != null && mat.name.Contains("Snow");
            go.SetActive(false);
            return go.transform;
        }

        private static Transform Find(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        // A lumpy snow band along the table's outer edge and down its two straight sides, read off the cabinet's mesh:
        // its top (the highest vertices), the fan's outer radius and its angles. In the mesh's own space (the band is the
        // cabinet's child, so it grows with the table's Spread); sizes in metres through the cabinet's scale.
        private static bool RimMesh(Mesh rim, Mesh table, Vector3 scale, StringBuilder report)
        {
            var verts = table.vertices;
            if (verts.Length == 0) return false;
            float sx = Mathf.Max(0.0001f, Mathf.Abs(scale.x)), sy = Mathf.Max(0.0001f, Mathf.Abs(scale.y));
            float top = verts.Max(v => v.y);
            float near = 0.03f / sy;
            var topVerts = verts.Where(v => v.y > top - near && new Vector2(v.x, v.z).magnitude > 0.05f / sx).ToList();
            if (topVerts.Count < 3) return false;
            float outer = topVerts.Max(v => new Vector2(v.x, v.z).magnitude);
            float inner = topVerts.Min(v => new Vector2(v.x, v.z).magnitude);
            var rimVerts = topVerts.Where(v => new Vector2(v.x, v.z).magnitude > outer * 0.9f).ToList();
            var mean = Vector2.zero;
            foreach (var v in rimVerts) mean += new Vector2(v.x, v.z).normalized;
            float mid = Mathf.Atan2(mean.x, mean.y);
            float aMin = float.MaxValue, aMax = float.MinValue;
            foreach (var v in rimVerts)
            {
                float a = Mathf.DeltaAngle(mid * Mathf.Rad2Deg, Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                aMin = Mathf.Min(aMin, a);
                aMax = Mathf.Max(aMax, a);
            }
            if (aMax - aMin < 0.2f) return false;
            float w = RimWidth / sx, h = RimHeight / sy;
            float r = outer - w * 0.4f;

            var pv = new List<Vector3>();
            var uv = new List<Vector2>();
            var tris = new List<int>();
            // A band along a line of points (centre line, sideways direction), lumpy: 5 points across, high in the middle.
            void Band(List<Vector3> line, List<Vector3> across)
            {
                int start = pv.Count;
                float run = 0f;
                for (int i = 0; i < line.Count; i++)
                {
                    if (i > 0) run += (line[i] - line[i - 1]).magnitude * sx;
                    float lump = 0.7f + 0.3f * Mathf.Sin(run * 23f) * Mathf.Sin(run * 9f + 1.3f);
                    float[] at = { -0.5f, -0.25f, 0f, 0.25f, 0.5f };
                    float[] up = { 0f, 0.65f, 1f, 0.65f, 0f };
                    for (int k = 0; k < 5; k++)
                    {
                        pv.Add(line[i] + across[i] * (at[k] * w) + Vector3.up * (0.002f / sy + up[k] * h * lump));
                        uv.Add(new Vector2(run * 4f, at[k] + 0.5f));
                    }
                }
                for (int i = 0; i + 1 < line.Count; i++)
                    for (int k = 0; k < 4; k++)
                    {
                        int a = start + i * 5 + k, b = a + 1, c = a + 5, d = c + 1;
                        tris.Add(a); tris.Add(c); tris.Add(b);
                        tris.Add(b); tris.Add(c); tris.Add(d);
                    }
            }
            Vector3 Dir(float a) => new(Mathf.Sin(mid + a), 0f, Mathf.Cos(mid + a));
            // The outer arc.
            var arc = new List<Vector3>();
            var arcAcross = new List<Vector3>();
            int steps = Mathf.Max(8, Mathf.CeilToInt((aMax - aMin) * r * sx / 0.04f));
            for (int i = 0; i <= steps; i++)
            {
                float a = Mathf.Lerp(aMin, aMax, i / (float)steps);
                arc.Add(Dir(a) * r + Vector3.up * top);
                arcAcross.Add(Dir(a));
            }
            Band(arc, arcAcross);
            // The two straight sides, from the inner edge out to the arc.
            foreach (float a in new[] { aMin, aMax })
            {
                var line = new List<Vector3>();
                var across = new List<Vector3>();
                var sideways = Vector3.Cross(Vector3.up, Dir(a)).normalized;
                float from = inner + w * 0.5f, to = r;
                int n = Mathf.Max(4, Mathf.CeilToInt((to - from) * sx / 0.04f));
                for (int i = 0; i <= n; i++)
                {
                    line.Add(Dir(a) * Mathf.Lerp(from, to, i / (float)n) + Vector3.up * top);
                    across.Add(sideways);
                }
                Band(line, across);
            }
            rim.Clear();
            rim.SetVertices(pv);
            rim.SetUVs(0, uv);
            rim.SetTriangles(tris, 0);
            rim.RecalculateNormals();
            rim.RecalculateTangents();
            rim.RecalculateBounds();
            report.Append($" snow rim: {(aMax - aMin) * Mathf.Rad2Deg:0} deg at {outer * sx:0.00} m, sides from {inner * sx:0.00} m;");
            return true;
        }

        // Coloured bulbs round the scoreboard's face (the side towards the stand spot), a little in front of it. Built in
        // the bulbs part's space (the board's turn, metres).
        private static int BoardBulbs(Mesh mesh, Mesh boardMesh, Transform board, Transform part, Vector3 stand, Game.Runner.BackRoadSide side)
        {
            var b = boardMesh.bounds;
            var p = board.InverseTransformPoint(stand);
            // The board is a thin panel: its thin side across the floor is the way it faces.
            bool facesX = b.size.x < b.size.z;
            float front = facesX ? (p.x > b.center.x ? b.max.x : b.min.x) : (p.z > b.center.z ? b.max.z : b.min.z);
            float outward = facesX ? Mathf.Sign(p.x - b.center.x) : Mathf.Sign(p.z - b.center.z);
            // The face's corners (board space), along its width (u) and up (y).
            float u0 = facesX ? b.min.z : b.min.x, u1 = facesX ? b.max.z : b.max.x;
            Vector3 At(float u, float y) => facesX ? new Vector3(front, y, u) : new Vector3(u, y, front);
            var corners = new[] { At(u0, b.min.y), At(u1, b.min.y), At(u1, b.max.y), At(u0, b.max.y) };
            // Into the part's space (metres), a bit inside the edge and in front of the face.
            var pts = corners.Select(c => part.InverseTransformPoint(board.TransformPoint(c))).ToArray();
            var centre = (pts[0] + pts[1] + pts[2] + pts[3]) * 0.25f;
            var normal = part.InverseTransformDirection(board.TransformDirection(facesX ? new Vector3(outward, 0f, 0f) : new Vector3(0f, 0f, outward))).normalized;
            for (int i = 0; i < 4; i++) pts[i] = Vector3.MoveTowards(pts[i], centre, 0.05f) + normal * 0.02f;

            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var col = new List<Color>();
            var n = new List<Vector3>();
            var tris = new List<int>();
            void Quad(Vector3 c, Vector3 right, Vector3 up, float size, Color colour)
            {
                int i = v.Count;
                float h = size * 0.5f;
                v.Add(c - right * h - up * h); v.Add(c - right * h + up * h); v.Add(c + right * h + up * h); v.Add(c + right * h - up * h);
                uv.Add(new Vector2(0f, 0f)); uv.Add(new Vector2(0f, 1f)); uv.Add(new Vector2(1f, 1f)); uv.Add(new Vector2(1f, 0f));
                for (int k = 0; k < 4; k++) { col.Add(colour); n.Add(normal); }
                // Both windings: seen from the front whichever way the face turned out.
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2); tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
                tris.Add(i); tris.Add(i + 2); tris.Add(i + 1); tris.Add(i); tris.Add(i + 3); tris.Add(i + 2);
            }
            var upDir = Vector3.up;
            var rightDir = Vector3.Cross(upDir, normal).normalized;
            int count = 0;
            for (int s = 0; s < 4; s++)
            {
                var a = pts[s];
                var e = pts[(s + 1) % 4];
                int steps = Mathf.Max(1, Mathf.RoundToInt((e - a).magnitude / BulbSpacing));
                for (int k = 0; k < steps; k++, count++)
                {
                    var c = Vector3.Lerp(a, e, k / (float)steps);
                    var colour = side.bulbColours[count % side.bulbColours.Length];
                    var halo = colour;
                    halo.a = side.bulbHaloAlpha;
                    Quad(c, rightDir, upDir, HaloSize, halo);
                    Quad(c + normal * 0.002f, rightDir, upDir, BulbSize, colour);
                }
            }
            mesh.Clear();
            mesh.SetVertices(v);
            mesh.SetUVs(0, uv);
            mesh.SetColors(col);
            mesh.SetNormals(n);
            var tangents = new List<Vector4>();
            for (int i = 0; i < v.Count; i++) tangents.Add(new Vector4(1f, 0f, 0f, -1f));
            mesh.SetTangents(tangents);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return count;
        }

        private static string Log(string text)
        {
            Debug.Log(text);
            return text;
        }
    }
}
