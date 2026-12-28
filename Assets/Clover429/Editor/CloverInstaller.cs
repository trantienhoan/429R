using System;
using System.Collections.Generic;
using System.Linq;
using Game.Menus;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Clover429.EditorTools
{
    /// <summary>
    /// Tools &gt; 429 Game &gt; Clover Knight. Check looks over the scene's pause menu (the selected object with PauseMenu, or
    /// the only one in the open scenes) and says whether the Clover screen can go on it. Install adds CloverPause to its
    /// panel and binds it to the menu's own controls; run again, it binds the same component again (never a second
    /// one), so it is also the step to run after the original Set Up Pause Menu rebuilds the panel. Remove takes it off.
    /// None of them builds anything in the scene or saves it: save the scene yourself once it's been tried. Install also
    /// gives the two Knight pictures their import settings.
    /// Install Notice Skins puts CloverNoticeSkin on the health warning, the tutorial notice, the save notice (the
    /// loading screen and Saved sign) and the save-slot menu, once each; Remove Notice Skins takes them off. They only dress the notices while the
    /// game runs.
    /// </summary>
    public static class CloverInstaller
    {
        private const string Menu = "Tools/429 Game/Clover Knight/";
        private const string Folder = "Assets/Clover429/";
        private const string KnightModel = "Assets/Models/Knight.fbx";
        // His bare body (no armor, the armor pieces' own space): he stands on the plinth naked until he finds his gear.
        private const string BareModel = "Assets/Models/Knight_Armors/Pie_Knight.fbx";
        private const string BodyFont = "Assets/Fonts/roboto/Roboto-Medium SDF.asset";
        private const string MiniatureName = "Clover Knight";
        // The bracer's two cuffs, each centred on itself (made from Pie_Knight_Bracer's mesh; the model itself is untouched).
        private const string Cuffs = "Assets/Clover429/Generated/Clover Bracer Cuffs.asset";
        // Knight Armor id, model, bone it follows (empty: none, it stands with the model).
        private static readonly (string id, string model, string bone)[] Armor =
        {
            ("Helmet", "Assets/Models/Knight_Armors/Pie_Knight_Helmet.fbx", "mixamorig:Head"),
            ("Chest", "Assets/Models/Knight_Armors/Pie_Knight_Chest_Piece.fbx", "mixamorig:Spine2"),
            // The bracer file isn't made in the Knight's space (both cuffs at his feet): its two cuffs are split into
            // Cuffs (below) and put round his forearms.
            ("Bracers", "Assets/Models/Knight_Armors/Pie_Knight_Bracer.fbx", ""),
            ("Boots", "Assets/Models/Knight_Armors/Pie_Knight_Boots.fbx", ""),
        };

        private static readonly string[] Buttons =
        {
            "armSwing", "heightDown", "heightUp", "vignette", "damageNumbers", "health", "highEye", "fps", "volumeDown", "volumeUp",
        };

        private static readonly string[] Labels =
        {
            "armSwing", "height", "vignette", "damageNumbers", "health", "highEye", "fps", "volume",
        };

        private static readonly string[] Parts = { "Background", "Title", "Tip", "Buttons", "Options" };

        [MenuItem(Menu + "Check selected Pause Menu", false, 0)]
        private static void CheckMenu() => Run(false);

        [MenuItem(Menu + "Install on selected Pause Menu", false, 1)]
        private static void InstallMenu() => Run(true);

        [MenuItem(Menu + "Remove from selected Pause Menu", false, 20)]
        private static void RemoveMenu()
        {
            var menu = FindMenu();
            var panel = Read<GameObject>(new SerializedObject(menu), "panel");
            var clover = panel.GetComponent<CloverPause>();
            if (clover == null)
            {
                Debug.Log("[Clover] Not on this pause menu: nothing to remove.", panel);
                return;
            }
            Undo.DestroyObjectImmediate(clover);
            var knight = panel.transform.Find(MiniatureName);
            if (knight != null && knight.GetComponent<CloverKnight>() != null) Undo.DestroyObjectImmediate(knight.gameObject);
            Debug.Log("[Clover] Removed from the pause menu (Undo brings it back). Scene not saved.", panel);
        }

        [MenuItem(Menu + "Install Notice Skins", false, 40)]
        private static void InstallSkinsMenu() => Debug.Log("[Clover] Notice skins: " + InstallSkins() + ". Scene not saved: " +
                                                            "try it in Play mode, then save the scene.");

        [MenuItem(Menu + "Remove Notice Skins", false, 41)]
        private static void RemoveSkinsMenu()
        {
            int removed = 0;
            foreach (var skin in UnityEngine.Object.FindObjectsByType<CloverNoticeSkin>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Undo.DestroyObjectImmediate(skin);
                removed++;
            }
            Debug.Log("[Clover] Removed " + removed + " notice skins (Undo brings them back). Scene not saved.");
        }

        [MenuItem(Menu + "Check selected Pause Menu", true)]
        [MenuItem(Menu + "Install on selected Pause Menu", true)]
        [MenuItem(Menu + "Remove from selected Pause Menu", true)]
        [MenuItem(Menu + "Install Notice Skins", true)]
        [MenuItem(Menu + "Remove Notice Skins", true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        // The notices the skins dress, the child each needs, and which kind it is.
        private static readonly (Type owner, string child, CloverNoticeSkin.Kind kind)[] Notices =
        {
            (typeof(HealthWarning), "Health Warning Panel", CloverNoticeSkin.Kind.HealthWarning),
            (typeof(TutorialNotice), "Tutorial Notice Panel", CloverNoticeSkin.Kind.TutorialNotice),
            (typeof(SaveNotice), "Loading Screen", CloverNoticeSkin.Kind.SaveNotice),
            (typeof(SaveSlotMenu), "Save Slot Panel", CloverNoticeSkin.Kind.SaveSlotMenu),
        };

        /// <summary>For tests and batch runs: one skin on each notice in the open scenes (bound again if it's there).</summary>
        public static string InstallSkins()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("[Clover] In Edit Mode only: Play Mode changes are thrown away.");
            var body = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BodyFont);
            var notes = new List<string>();
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Install Clover notice skins");
            foreach (var (owner, child, kind) in Notices)
            {
                var found = UnityEngine.Object.FindObjectsByType(owner, FindObjectsInactive.Include, FindObjectsSortMode.None);
                if (found.Length != 1)
                {
                    notes.Add(owner.Name + ": " + found.Length + " in the scene, skipped");
                    continue;
                }
                var go = ((Component)found[0]).gameObject;
                if (go.transform.Find(child) == null)
                {
                    notes.Add(owner.Name + ": no child " + child + ", skipped");
                    continue;
                }
                var existing = go.GetComponent<CloverNoticeSkin>();
                var skin = existing != null ? existing : Undo.AddComponent<CloverNoticeSkin>(go);
                var bind = new SerializedObject(skin);
                bind.FindProperty("kind").enumValueIndex = (int)kind;
                Set(bind, "bodyFont", kind == CloverNoticeSkin.Kind.SaveNotice ? null : body);
                bind.ApplyModifiedProperties();
                if (PrefabUtility.IsPartOfPrefabInstance(skin)) PrefabUtility.RecordPrefabInstancePropertyModifications(skin);
                notes.Add(owner.Name + (existing != null ? " bound again" : " added"));
            }
            Undo.CollapseUndoOperations(group);
            return string.Join("; ", notes);
        }

        /// <summary>For tests and batch runs: checks (install false) or installs on the open scene's pause menu.</summary>
        public static string Run(bool install)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("[Clover] In Edit Mode only: Play Mode changes are thrown away.");

            var menu = FindMenu();
            var so = new SerializedObject(menu);
            var panel = Read<GameObject>(so, "panel");
            var root = panel.transform;
            var quitPanel = Read<GameObject>(so, "quitPanel");
            var resetPanel = Read<GameObject>(so, "resetConfirmPanel");
            var quitBack = Read<Button>(so, "quitBackButton");
            var resume = Read<Button>(so, "resumeButton");
            var quit = Read<Button>(so, "quitButton");
            var tip = Read<TMP_Text>(so, "tipText");
            var options = Buttons.Select(k => Read<Button>(so, k + "Button")).ToArray();
            var labels = Labels.Select(k => Read<TMP_Text>(so, k + "Text")).ToArray();
            var head = so.FindProperty("head")?.objectReferenceValue as Transform;
            var parts = Parts.Select(n => root.Find(n)).ToArray();

            var problems = new List<string>();
            var title = parts[1];
            if (title == null || !title.TryGetComponent<TMP_Text>(out var heading) || heading.font == null) problems.Add("the panel's Title has no TMP font");
            if (!panel.TryGetComponent<Canvas>(out var canvas) || canvas.renderMode != RenderMode.WorldSpace) problems.Add("the panel isn't a world-space canvas");
            if (root.GetComponent<LayoutGroup>() || root.GetComponent<Mask>() || root.GetComponent<RectMask2D>()) problems.Add("the panel has a layout group or a mask");
            if (quitPanel.transform.parent != root || resetPanel.transform.parent != root) problems.Add("the Quit or Reset Progress box isn't a child of the panel");
            if (!quitBack.transform.IsChildOf(quitPanel.transform)) problems.Add("the Quit box's Back isn't in the Quit box");
            for (int i = 0; i < Parts.Length; i++)
                if (parts[i] == null) problems.Add("the panel has no " + Parts[i]);
            if (parts[3] != null && (!resume.transform.IsChildOf(parts[3]) || !quit.transform.IsChildOf(parts[3]))) problems.Add("Resume or Quit moved out of Buttons");
            if (parts[4] != null && options.Any(b => !b.transform.IsChildOf(parts[4]))) problems.Add("an option moved out of Options");
            foreach (Transform child in root)
            {
                if (parts.Contains(child) || child == quitPanel.transform || child == resetPanel.transform || child.name == MiniatureName) continue;
                if (child.gameObject.activeSelf) problems.Add("an unknown visible child of the panel: " + child.name + " (map what it does first)");
            }
            var frontArt = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "KnightFront.png");
            var backArt = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "KnightBack.png");
            if (frontArt == null || backArt == null) problems.Add("KnightFront.png or KnightBack.png is missing from " + Folder);
            var press = FindClip("click_003");
            var body = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BodyFont);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(KnightModel);
            var clips = AssetDatabase.LoadAllAssetsAtPath(KnightModel).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")).ToArray();
            var idle = clips.FirstOrDefault(c => c.name.EndsWith("Pie_Idle"));
            var flourish = clips.FirstOrDefault(c => c.name.EndsWith("Pie_Victory"));
            if (model == null || idle == null) problems.Add(KnightModel + " or its Pie_Idle clip is missing");

            if (problems.Count > 0)
                throw new InvalidOperationException("[Clover] Can't install: " + string.Join("; ", problems) + ".");

            var existing = panel.GetComponent<CloverPause>();
            if (!install)
            {
                string note = existing != null ? "Clover is already on it: Install binds it again." : "Install can go on it.";
                Debug.Log("[Clover] Pause menu checked: " + note + " (press sound: " + (press != null ? press.name : "none") + ")", panel);
                return "checked: " + note;
            }

            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Install Clover pause");
            try
            {
                SetImport(Folder + "KnightFront.png");
                SetImport(Folder + "KnightBack.png");
                var clover = existing != null ? existing : Undo.AddComponent<CloverPause>(panel);
                var bind = new SerializedObject(clover);
                Set(bind, "head", head);
                Set(bind, "front", frontArt);
                Set(bind, "back", backArt);
                Set(bind, "font", title.GetComponent<TMP_Text>().font);
                Set(bind, "resume", resume);
                Set(bind, "quit", quit);
                Set(bind, "quitPanel", quitPanel);
                Set(bind, "resetPanel", resetPanel);
                Set(bind, "redream", so.FindProperty("toStartButton")?.objectReferenceValue as Button);
                Set(bind, "rest", so.FindProperty("restButton")?.objectReferenceValue as Button);
                Set(bind, "menu", menu);
                Set(bind, "tip", tip);
                Set(bind, "pressSound", press);
                Set(bind, "bodyFont", body);
                Set(bind, "miniature", Miniature(root, model, idle, flourish));
                SetArray(bind, "original", parts);
                SetArray(bind, "actions", options);
                SetArray(bind, "labels", labels);
                bind.ApplyModifiedProperties();
                if (PrefabUtility.IsPartOfPrefabInstance(clover)) PrefabUtility.RecordPrefabInstancePropertyModifications(clover);
                Undo.CollapseUndoOperations(group);
                string done = existing != null ? "bound again" : "added";
                Debug.Log("[Clover] " + done + " on " + panel.name + ". Scene not saved: try it in Play mode, then save the scene. " +
                          "Show Clover off, or Remove, brings the original menu back.", clover);
                return done;
            }
            catch
            {
                Undo.RevertAllDownToGroup(group);
                throw;
            }
        }

        // The Knight for the plinth: a child of the panel, off (the Clover screen moves it onto the plinth when it builds).
        private static CloverKnight Miniature(Transform panel, GameObject model, AnimationClip idle, AnimationClip flourish)
        {
            var at = panel.Find(MiniatureName);
            GameObject go;
            if (at == null)
            {
                go = new GameObject(MiniatureName, typeof(RectTransform));
                Undo.RegisterCreatedObjectUndo(go, "Clover Knight");
                go.transform.SetParent(panel, false);
                go.layer = panel.gameObject.layer;
            }
            else
            {
                go = at.gameObject;
                Undo.RegisterCompleteObjectUndo(go, "Clover Knight");
            }
            go.SetActive(false);
            var knight = go.GetComponent<CloverKnight>() ?? Undo.AddComponent<CloverKnight>(go);
            var so = new SerializedObject(knight);
            so.FindProperty("model").objectReferenceValue = model;
            so.FindProperty("bareModel").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(BareModel);
            so.FindProperty("idle").objectReferenceValue = idle;
            so.FindProperty("flourish").objectReferenceValue = flourish;
            so.FindProperty("bodyInBoots").objectReferenceValue = CloverArmorWeights.Of("Body In Boots");
            var armor = so.FindProperty("armor");
            var pieces = Armor.Select(a => (a.id, go: AssetDatabase.LoadAssetAtPath<GameObject>(a.model), a.bone)).Where(a => a.go != null).ToArray();
            armor.arraySize = pieces.Length;
            for (int i = 0; i < pieces.Length; i++)
            {
                var e = armor.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("id").stringValue = pieces[i].id;
                e.FindPropertyRelative("model").objectReferenceValue = pieces[i].go;
                e.FindPropertyRelative("bone").stringValue = pieces[i].bone;
                e.FindPropertyRelative("grow").floatValue = 1.02f;
                e.FindPropertyRelative("skinned").objectReferenceValue = EditorTools.CloverArmorWeights.Of(pieces[i].id);
                var cuffs = e.FindPropertyRelative("cuffs");
                var made = pieces[i].id == "Bracers" ? MakeCuffs(pieces[i].go) : null;
                cuffs.arraySize = made != null ? 2 : 0;
                for (int c = 0; c < cuffs.arraySize; c++) cuffs.GetArrayElementAtIndex(c).objectReferenceValue = made[c];
            }
            so.ApplyModifiedProperties();
            return knight;
        }

        // Splits the bracer mesh into its left and right cuff (by which side of the middle each vertex is), each moved to
        // centre on itself, into one asset of two meshes (made again in place: the same asset each time).
        private static Mesh[] MakeCuffs(GameObject bracer)
        {
            var filter = bracer.GetComponentInChildren<MeshFilter>(true);
            var source = filter != null ? filter.sharedMesh : null;
            var at = source != null ? source.vertices : null;
            if (at == null || at.Length == 0)
            {
                Debug.LogWarning("[Clover] The bracer mesh can't be read: bracers stay off the model.");
                return null;
            }
            // Into the model's space (the mesh sits under the file's root as the armor files do).
            var toModel = bracer.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
            var normals = source.normals;
            var tangents = source.tangents;
            var uv = source.uv;
            var meshes = AssetDatabase.LoadAllAssetsAtPath(Cuffs).OfType<Mesh>().ToList();
            if (meshes.Count < 2)
            {
                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Cuffs));
                AssetDatabase.DeleteAsset(Cuffs);
                var left = new Mesh { name = "Clover Bracer Left" };
                var right = new Mesh { name = "Clover Bracer Right" };
                AssetDatabase.CreateAsset(left, Cuffs);
                AssetDatabase.AddObjectToAsset(right, Cuffs);
                meshes = new List<Mesh> { left, right };
            }
            meshes = meshes.OrderBy(m => m.name.EndsWith("Right") ? 1 : 0).ToList();
            for (int side = 0; side < 2; side++)
            {
                bool rightSide = side == 1;
                var map = new Dictionary<int, int>();
                var pos = new List<Vector3>();
                for (int v = 0; v < at.Length; v++)
                {
                    var p = toModel.MultiplyPoint3x4(at[v]);
                    // The Knight's right side is +x.
                    if ((p.x > 0f) != rightSide) continue;
                    map[v] = pos.Count;
                    pos.Add(p);
                }
                var middle = pos.Count > 0 ? new Bounds(pos[0], Vector3.zero) : new Bounds();
                foreach (var p in pos) middle.Encapsulate(p);
                var mesh = meshes[side];
                mesh.Clear();
                mesh.SetVertices(pos.Select(p => p - middle.center).ToList());
                var keep = map.Keys.ToList();
                if (normals.Length == at.Length) mesh.SetNormals(keep.Select(v => toModel.MultiplyVector(normals[v]).normalized).ToList());
                if (tangents.Length == at.Length)
                    mesh.SetTangents(keep.Select(v =>
                    {
                        var d = toModel.MultiplyVector(tangents[v]).normalized;
                        return new Vector4(d.x, d.y, d.z, tangents[v].w);
                    }).ToList());
                if (uv.Length == at.Length) mesh.SetUVs(0, keep.Select(v => uv[v]).ToList());
                mesh.subMeshCount = source.subMeshCount;
                for (int s = 0; s < source.subMeshCount; s++)
                {
                    var tris = source.GetTriangles(s);
                    var kept = new List<int>();
                    for (int k = 0; k + 2 < tris.Length; k += 3)
                    {
                        if (!map.TryGetValue(tris[k], out int a) || !map.TryGetValue(tris[k + 1], out int b) || !map.TryGetValue(tris[k + 2], out int c)) continue;
                        kept.Add(a);
                        kept.Add(b);
                        kept.Add(c);
                    }
                    mesh.SetTriangles(kept, s);
                }
                mesh.RecalculateBounds();
                EditorUtility.SetDirty(mesh);
            }
            AssetDatabase.SaveAssets();
            return meshes.ToArray();
        }

        private static PauseMenu FindMenu()
        {
            var go = Selection.activeGameObject;
            if (go != null && !EditorUtility.IsPersistent(go) && go.TryGetComponent<PauseMenu>(out var picked)) return picked;

            var found = UnityEngine.Object.FindObjectsByType<PauseMenu>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(m => !EditorUtility.IsPersistent(m)).ToArray();
            if (found.Length != 1)
                throw new InvalidOperationException("[Clover] Select the scene object with Game.Menus.PauseMenu (usually Pause Menu): " +
                                                    found.Length + " found in the open scenes.");
            Selection.activeGameObject = found[0].gameObject;
            return found[0];
        }

        private static T Read<T>(SerializedObject so, string field) where T : UnityEngine.Object
        {
            if (so.FindProperty(field)?.objectReferenceValue is T value && value != null) return value;
            throw new InvalidOperationException("[Clover] PauseMenu." + field + " is empty or not a " + typeof(T).Name + ": set it up first.");
        }

        private static void Set(SerializedObject so, string field, UnityEngine.Object value)
        {
            var property = so.FindProperty(field) ?? throw new InvalidOperationException("[Clover] CloverPause has no field " + field);
            property.objectReferenceValue = value;
        }

        private static void SetArray(SerializedObject so, string field, UnityEngine.Object[] values)
        {
            var property = so.FindProperty(field) ?? throw new InvalidOperationException("[Clover] CloverPause has no field " + field);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        private static AudioClip FindClip(string name)
        {
            foreach (var guid in AssetDatabase.FindAssets(name + " t:AudioClip"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(path) == name) return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            }
            return null;
        }

        // A plain picture with see-through edges: sRGB, mipmaps, clamped, 512 at most (the panel shows it about 280 mm wide).
        private static void SetImport(string path)
        {
            if (AssetImporter.GetAtPath(path) is not TextureImporter importer) return;
            bool same = importer.textureType == TextureImporterType.Default && importer.alphaIsTransparency && importer.sRGBTexture
                        && importer.mipmapEnabled && importer.wrapMode == TextureWrapMode.Clamp && importer.maxTextureSize == 512
                        && importer.alphaSource == TextureImporterAlphaSource.FromInput;
            if (same) return;
            importer.textureType = TextureImporterType.Default;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.sRGBTexture = true;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = 512;
            importer.SaveAndReimport();
        }
    }
}
