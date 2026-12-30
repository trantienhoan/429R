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
    ///   still spins), the skull = a black iron bomb with a brass band, a rope and a spark over a red rim (owner
    ///   2026-12-29: "bomb does not look like a bomb at all, I don't like coal"; GPT's sheet 429-Whack-and-Rooftop.png; made by
    ///   Tools/Art/Rooftop_Lights/model.py; it breaks into iron pieces), the time head = a green gift box (user 2026-12-17: "use gift box as + times"; the time ball off, "+2s"
    ///   stays; was a bauble with a gold cap, which a re-run removes with its rows).
    /// - Hits (user 2026-12-17: "add particle for when it is hit"): on Whack_Round, a confetti burst out of a whacked gift
    ///   (Time Hit Effect) and snow-white pulp for the snowman heads (Hit Pulp Tint), both by theme rows.
    /// - W2 machine: coloured fairy lights round the scoreboard (the back road's bulb colours), and the title
    ///   "WHACK-A-SNOWMAN" (a red copy of the title; the old one off). The snow band on the table's edge is gone (user
    ///   2026-12-17: "Remove that fake white snow on the whack machine"): a re-run removes it, its row and its mesh.
    /// The songs stay the jigsaw ones at Christmas too (user 2026-12-15, W3: "Keep the old songs").
    /// Works with the theme on Christmas (the new parts are off as built: their Halloween value is off either way).
    /// Never runs Set Up Whack-a-Pumpkin.
    /// </summary>
    public static class ThemeWhackChristmasMenu
    {
        private const string MenuPath = "Tools/429 Game/Theme/Christmas Setup/27 Whack Christmas";
        public const string Note = "Whack Christmas";
        private const string MachinePath = "Assets/Prefabs/Bonus/Whack/Whack_Machine.prefab";
        private const string RoundPath = "Assets/Prefabs/Bonus/Whack/Whack_Round.prefab";
        private const string ConfettiPath = "Assets/Lana Studio/Hyper Casual FX/Prefabs/Confetti/Confetti_blast_multicolor.prefab";
        private static readonly Color PulpSnow = new(0.93f, 0.97f, 1f, 1f);
        private const string PresentFbx = ChristmasThemeSetup.ModelsFolder + "/Present_Box.fbx";
        private const string PresentMesh = "Present_Box";
        private const string BombMesh = "Xmas_Bomb";
        private const string IronFromPath = "Assets/Materials/Whack/Whack_Clock_Hand_Mat.mat";
        // The bomb's iron: a copy of the clock hands' material, black with some blue in it and glossy, so it catches the light in
        // a dark hole. Remade every run. Its pieces are made of it (so it's the bomb's first material); the brass, the rope, the
        // spark and the red rim are vertex colours.
        private const string IronPath = ChristmasThemeSetup.MaterialsFolder + "/Whack_Xmas_Bomb_Mat.mat";
        private static readonly Color IronColour = new(0.15f, 0.14f, 0.21f, 1f);
        private const float IronGloss = 0.7f;
        private const string RimMeshPath = ChristmasThemeSetup.Folder + "/Whack_Xmas_Snow_Rim.asset";
        private const string BoardBulbsPath = ChristmasThemeSetup.Folder + "/Whack_Xmas_Board_Bulbs.asset";
        private const string Title = "WHACK-A-SNOWMAN";
        private static readonly Color TitleColour = new(1f, 0.3f, 0.25f, 1f);

        // The new parts' names (also how the round knows the coal: its pieces take its colour).
        private const string PresentPart = "Xmas_Present";
        private const string BombPart = "Xmas_Bomb";
        private const string CoalPart = "Xmas_Coal";
        private const string CapPart = "Xmas_Bauble_Cap";
        private const string GiftPart = "Xmas_Gift";
        private const string RimPart = "Xmas_Snow_Rim";
        private const string BulbsPart = "Xmas_Board_Bulbs";
        private const string TitlePart = "Title_Xmas";

        // Sizes, in metres: the board's bulbs, how far inside the panel's front edge they hang and how far off it. Calmer since
        // 2026-12-28, and round the panel alone ("the light not only cover the board, it spill to both sides also").
        private const float BulbSpacing = 0.13f;
        private const float BulbSize = 0.04f;
        private const float HaloSize = 0.08f;
        private const float BulbInset = 0.055f;
        private const float BulbLift = 0.012f;

        [MenuItem(MenuPath, false, 66)]
        private static void Menu() => Build();

        [MenuItem(MenuPath + ": Board Lights Only", false, 66)]
        private static void LightsMenu() => Log("[Whack Christmas] " + BoardLights());

        [MenuItem(MenuPath + ": Bombs Only", false, 66)]
        private static void BombsMenu() => Log("[Whack Christmas] " + Bombs());

        [MenuItem(MenuPath, true)]
        [MenuItem(MenuPath + ": Board Lights Only", true)]
        [MenuItem(MenuPath + ": Bombs Only", true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        public static string Build()
        {
            var report = new StringBuilder("[Whack Christmas]");
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log(report + " not in Play mode.");
            var meshes = AssetDatabase.LoadAllAssetsAtPath(PresentFbx).OfType<Mesh>().ToList();
            var present = meshes.FirstOrDefault(m => m.name == PresentMesh + "_Gold") ?? meshes.FirstOrDefault(m => m.name == PresentMesh);
            var gift = meshes.FirstOrDefault(m => m.name == PresentMesh + "_Green") ?? meshes.FirstOrDefault(m => m.name == PresentMesh);
            var presentMat = AssetDatabase.LoadAssetAtPath<Material>(ThemePresentBoxMenu.PresentMatPath);
            var bomb = RooftopLightsMenu.MeshOf(BombMesh);
            var bombMats = BombMaterials();
            var glow = AssetDatabase.LoadAssetAtPath<Material>(SnowmanBridgeSetupMenu.BulbGlowPath);
            var side = AssetDatabase.LoadAssetAtPath<Game.Runner.BackRoadSide>(ThemeBackRoadSideMenu.SidePath);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(MachinePath) == null || present == null || presentMat == null ||
                bomb == null || bombMats == null)
                return Log(report + $" missing one of {MachinePath}, {PresentFbx}, {ThemePresentBoxMenu.PresentMatPath}, {RooftopLightsMenu.ModelPath}, " +
                           $"{IronFromPath}: nothing changed.");

            // 1. The new parts on the machine (off), and the rows' list.
            var on = new List<string>();
            var off = new List<string>();
            // Parts taken away (the bauble caps, the snow band): their rows go too.
            var gone = new List<string>();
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

                    // The bomb (the lump of coal goes).
                    var skullModel = Model(skull.transform);
                    PutBomb(skull.transform, root.transform, bomb, bombMats, gone);
                    on.Add(ThemeMenu.PathOf(skull.transform.Find(BombPart), root.transform));
                    if (skullModel != null) off.Add(ThemeMenu.PathOf(skullModel, root.transform));

                    // The gift box (2026-12-17): a green present the size of the time ball, the ball off ("+2s" stays). The
                    // old bauble's gold cap goes.
                    var oldCap = clock.transform.Find(CapPart);
                    if (oldCap != null)
                    {
                        gone.Add(ThemeMenu.PathOf(oldCap, root.transform));
                        Object.DestroyImmediate(oldCap.gameObject);
                    }
                    var clockModel = Model(clock.transform);
                    if (clockModel != null && LocalBounds(clock.transform, clockModel, out var ballBox))
                    {
                        Swap(clock.transform, GiftPart, gift, Enumerable.Repeat(presentMat, Mathf.Max(1, gift.subMeshCount)).ToArray(),
                             ballBox, Mathf.Max(ballBox.size.x, ballBox.size.y, ballBox.size.z) * 0.95f);
                        on.Add(ThemeMenu.PathOf(clock.transform.Find(GiftPart), root.transform));
                        off.Add(ThemeMenu.PathOf(clockModel, root.transform));
                    }
                }

                // No snow on the table's edge any more (2026-12-17).
                var cabinet = Find(root.transform, "Whack_Cabinet");
                var oldRim = cabinet != null ? cabinet.Find(RimPart) : null;
                if (oldRim != null)
                {
                    gone.Add(ThemeMenu.PathOf(oldRim, root.transform));
                    Object.DestroyImmediate(oldRim.gameObject);
                    report.Append(" snow rim removed;");
                }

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
            report.Append($" {heads} heads: present, bomb, gift box;");
            // The snow band's mesh isn't used any more.
            if (AssetDatabase.LoadAssetAtPath<Mesh>(RimMeshPath) != null && AssetDatabase.DeleteAsset(RimMeshPath))
                report.Append($" {RimMeshPath} deleted;");

            // 2. The rows.
            var pack = ThemeMenu.Pack(ThemeState.Christmas);
            var machine = AssetDatabase.LoadAssetAtPath<GameObject>(MachinePath);
            int dropped = pack.swaps.RemoveAll(r => r.asset == machine && gone.Contains(r.path));
            if (dropped > 0)
            {
                EditorUtility.SetDirty(pack);
                report.Append($" {dropped} rows of removed parts dropped;");
            }
            // The hit bursts on Whack_Round: confetti out of a gift, snow-white pulp.
            var confetti = AssetDatabase.LoadAssetAtPath<GameObject>(ConfettiPath);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(RoundPath) != null && confetti != null)
            {
                ThemeMenu.SetRows(pack, RoundPath, new List<ThemeSwap>
                {
                    new() { path = "", component = nameof(WhackRound), property = "timeHitEffect", kind = ThemeValueKind.Object,
                            themeObject = confetti, note = Note + ": gift confetti" },
                    new() { path = "", component = nameof(WhackRound), property = "hitPulpTint", kind = ThemeValueKind.Color,
                            themeColor = PulpSnow, note = Note + ": snow pulp" },
                });
                report.Append(" Whack_Round: gift confetti + snow pulp rows;");
            }
            else report.Append($" no {RoundPath} or {ConfettiPath}: no hit rows;");
            int updated = off.Count(p => pack.swaps.Any(r => r.asset == machine && r.path == p && r.component == "GameObject" && r.property == "m_IsActive"));
            var specs = on.Where(p => p != null).Select(p => Spec(p, true))
                .Concat(off.Where(p => p != null).Select(p => Spec(p, false))).ToList();
            ThemeMenu.SetRows(pack, MachinePath, specs);
            report.Append($" {specs.Count} rows on Whack_Machine ({updated} of them were there: the time heads' snow faces);");
            AssetDatabase.SaveAssets();
            report.Append($" theme now {ThemeMenu.Current}, the pack has {pack.swaps.Count} rows.");
            return Log(report.ToString());
        }

        /// <summary>Every head's bomb laid in again (a lump of coal out). Nothing else changes on the machine.</summary>
        public static string Bombs()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return "Stop Play first.";
            var bomb = RooftopLightsMenu.MeshOf(BombMesh);
            var mats = BombMaterials();
            if (bomb == null || mats == null) return $"no {BombMesh} in {RooftopLightsMenu.ModelPath} or no {IronFromPath}: nothing changed.";
            var gone = new List<string>();
            var specs = new List<ThemeSwap>();
            var pack = ThemeMenu.Pack(ThemeState.Christmas);
            var root = PrefabUtility.LoadPrefabContents(MachinePath);
            try
            {
                foreach (var head in root.GetComponentsInChildren<WhackHead>(true))
                {
                    var looks = new SerializedObject(head).FindProperty("looks");
                    if (looks == null || looks.arraySize <= (int)WhackHead.Kind.Skull) continue;
                    if (looks.GetArrayElementAtIndex((int)WhackHead.Kind.Skull).objectReferenceValue is not GameObject skull) continue;
                    PutBomb(skull.transform, root.transform, bomb, mats, gone);
                    specs.Add(Spec(ThemeMenu.PathOf(skull.transform.Find(BombPart), root.transform), true));
                }
                PrefabUtility.SaveAsPrefabAsset(root, MachinePath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            var machine = AssetDatabase.LoadAssetAtPath<GameObject>(MachinePath);
            int dropped = pack.swaps.RemoveAll(r => r.asset == machine && gone.Contains(r.path));
            ThemeMenu.SetRows(pack, MachinePath, specs);
            AssetDatabase.SaveAssets();
            return $"{specs.Count} bombs, {dropped} rows of the coal dropped, theme now {ThemeMenu.Current}, the pack has {pack.swaps.Count} rows.";
        }

        private static void PutBomb(Transform look, Transform root, Mesh bomb, Material[] mats, List<string> gone)
        {
            var coal = look.Find(CoalPart);
            if (coal != null)
            {
                gone.Add(ThemeMenu.PathOf(coal, root));
                Object.DestroyImmediate(coal.gameObject);
            }
            // (Modelled in the head's own space, on the middle of its hit ball.)
            var part = Part(look, BombPart, bomb, mats[0]);
            part.GetComponent<MeshRenderer>().sharedMaterials = mats;
        }

        /// <summary>The fairy lights' mesh laid again round the board as it is now. Nothing else changes, not even the prefab.</summary>
        public static string BoardLights()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return "Stop Play first.";
            var machine = AssetDatabase.LoadAssetAtPath<GameObject>(MachinePath);
            var board = machine != null ? Find(machine.transform, "Whack_Scoreboard") : null;
            var part = board != null ? board.Find(BulbsPart) : null;
            var stand = machine != null ? Find(machine.transform, "Stand_Spot") : null;
            var bulbs = AssetDatabase.LoadAssetAtPath<Mesh>(BoardBulbsPath);
            var side = AssetDatabase.LoadAssetAtPath<Game.Runner.BackRoadSide>(ThemeBackRoadSideMenu.SidePath);
            if (part == null || bulbs == null || side == null || side.bulbColours == null || side.bulbColours.Length == 0 ||
                part.GetComponent<MeshFilter>().sharedMesh != bulbs)
                return "no board lights on " + MachinePath + ": run 27 Whack Christmas.";
            int n = BoardBulbs(bulbs, board.GetComponent<MeshFilter>().sharedMesh, board, part, stand != null ? stand.position : machine.transform.position, side);
            EditorUtility.SetDirty(bulbs);
            AssetDatabase.SaveAssetIfDirty(bulbs);
            return $"{n} bulbs round the board.";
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

        // The iron (see IronPath), made from the clock hands' material once, its colour and gloss set every run; then the vertex colours'.
        private static Material[] BombMaterials()
        {
            var from = AssetDatabase.LoadAssetAtPath<Material>(IronFromPath);
            var paint = AssetDatabase.LoadAssetAtPath<Material>(RooftopLightsMenu.FinishPath);
            if (from == null || paint == null) return null;
            var mat = AssetDatabase.LoadAssetAtPath<Material>(IronPath);
            if (mat == null)
            {
                mat = new Material(from) { name = "Whack_Xmas_Bomb_Mat" };
                AssetDatabase.CreateAsset(mat, IronPath);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", IronColour);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", IronColour);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", IronGloss);
            EditorUtility.SetDirty(mat);
            return new[] { mat, paint };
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

        private static Bounds Box(IEnumerable<Vector3> points)
        {
            var box = new Bounds();
            bool any = false;
            foreach (var q in points)
            {
                if (any) box.Encapsulate(q);
                else box = new Bounds(q, Vector3.zero);
                any = true;
            }
            return box;
        }

        // Coloured bulbs round the scoreboard's face (the side towards the stand spot), a little in front of it. Built in
        // the bulbs part's space (the board's turn, metres).
        private static int BoardBulbs(Mesh mesh, Mesh boardMesh, Transform board, Transform part, Vector3 stand, Game.Runner.BackRoadSide side)
        {
            // The panel's face alone. The posts are in the same mesh, but they stand behind it and below: at the mesh's top there
            // is only the panel, and its face is what lies as far forward as that.
            var all = boardMesh.vertices;
            float top = boardMesh.bounds.max.y, tall = boardMesh.bounds.size.y;
            var b = Box(all.Where(q => q.y > top - tall * 0.05f));
            var p = board.InverseTransformPoint(stand);
            // The board is a thin panel: its thin side across the floor is the way it faces.
            bool facesX = b.size.x < b.size.z;
            float front = facesX ? (p.x > b.center.x ? b.max.x : b.min.x) : (p.z > b.center.z ? b.max.z : b.min.z);
            float outward = facesX ? Mathf.Sign(p.x - b.center.x) : Mathf.Sign(p.z - b.center.z);
            b = Box(all.Where(q => Mathf.Abs((facesX ? q.x : q.z) - front) < 0.004f));
            // The face's corners (board space), along its width (u) and up (y).
            float u0 = facesX ? b.min.z : b.min.x, u1 = facesX ? b.max.z : b.max.x;
            Vector3 At(float u, float y) => facesX ? new Vector3(front, y, u) : new Vector3(u, y, front);
            var corners = new[] { At(u0, b.min.y), At(u1, b.min.y), At(u1, b.max.y), At(u0, b.max.y) };
            // Into the part's space (metres), inside the edge (the glow never past it) and a little in front of the face.
            var pts = corners.Select(c => part.InverseTransformPoint(board.TransformPoint(c))).ToArray();
            var normal = part.InverseTransformDirection(board.TransformDirection(facesX ? new Vector3(outward, 0f, 0f) : new Vector3(0f, 0f, outward))).normalized;
            float inset = Mathf.Max(BulbInset, HaloSize * 0.5f);
            Vector3 along = (pts[1] - pts[0]).normalized * inset, upward = (pts[3] - pts[0]).normalized * inset;
            pts[0] += along + upward; pts[1] += upward - along; pts[2] -= along + upward; pts[3] += along - upward;
            for (int i = 0; i < 4; i++) pts[i] += normal * BulbLift;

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
