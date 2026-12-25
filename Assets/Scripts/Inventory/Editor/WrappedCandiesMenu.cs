using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Game.Adventure;
using Game.Runner;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Candies > Wrapped Candies (docs/candy-art/429-Candy-Models.md): the wrapped sweets' look. The models
    /// come from Tools/CandyArt/build_candies.py (Blender).
    /// - Check: says what Apply would change, and changes nothing.
    /// - Apply: the six candies (Candy_1, 2, 4, 5, 7, 8) get their wrapped model in place, only the mesh and the material on
    ///   the root; the six magic candies on the choice boards get models of their own; the copies on show follow (the road
    ///   candies on both rooftops, the baskets, the PlayGround's basket, Dreamland's sweets), and the shop icons and recipe
    ///   pictures of a candy that changed are drawn again. What is right already is left alone, what isn't known is reported
    ///   and kept. Run again: nothing changes.
    /// - Back To The Old Candies: the same places get their old look again (their icons too).
    /// The old models (Models/Bedroom_Stuffs/Candy_N.fbx) stay: Dreamland's marshmallows are Candy_5's.
    /// </summary>
    public static class WrappedCandiesMenu
    {
        private const string Tag = "[Wrapped Candies]";
        private const string Root = "Tools/429 Game/Candies/Wrapped Candies/";
        public const string Folder = "Assets/Models/Candies/Wrapped/";
        public const string PreviewFolder = "Assets/Prefabs/Items/Magic_Candies/";
        private const string OldFolder = "Assets/Models/Bedroom_Stuffs/";
        private const string OldMaterialPath = "Assets/Materials/Bedroom_Set_1_Mat.mat";
        private const string MaterialPath = Folder + "Wrapped_Candy_Mat.mat";
        private const string PalettePath = Folder + "Wrapped_Candy_Palette.png";

        /// <summary>A Dreamland sweet's longest side, in metres (its collider keeps the size it always had).</summary>
        public const float DreamSize = 0.15f, DreamRadius = 0.0555f;
        /// <summary>How far a candy is turned for its icon: the emblem nearly faces the icon camera (front-right).</summary>
        public const float IconYaw = -16f;
        /// <summary>How much bigger than usual it is drawn there: it is long, so the box round it leaves it small.</summary>
        public const float IconZoom = 1.24f;

        // The magic candies: power id -> its model, and the physical candy its card showed before.
        private static readonly (string id, string model, int old)[] Magic =
        {
            (RunPowers.Chain, "Magic_Chain", 1), (RunPowers.Freeze, "Magic_Freeze", 2), (RunPowers.Push, "Magic_Push", 4),
            (RunPowers.Bubble, "Magic_Bubble", 5), (RunPowers.Magnet, "Magic_Magnet", 7), (RunPowers.Heal, "Magic_Heal", 8),
        };

        // The prefabs that show a loose candy of their own (not a Candy_N).
        private static readonly string[] Copies =
        {
            "Assets/Prefabs/Bases/Rooftop_Base_Z.prefab", "Assets/Prefabs/Bases/Rooftop_Base_Kit.prefab",
            "Assets/Prefabs/Bases/Play_Ground_Z.prefab", "Assets/Prefabs/BedRoom/Bedroom_Candy_Basket.prefab",
            "Assets/Prefabs/BedRoom/Bedroom_Candy_Basket_Metal.prefab",
        };

        private static readonly int[] DreamCandies = { 1, 2, 4, 7, 8 };

        public static string ModelPath(int number) => $"{Folder}Wrapped_{number:00}.fbx";
        /// <summary>The card model of a power (null: it has none of its own).</summary>
        public static string PreviewPath(string power)
        {
            foreach (var m in Magic) if (m.id == power) return PreviewFolder + m.model + ".prefab";
            return null;
        }
        /// <summary>The physical candy this power's card showed before 2026-12-24.</summary>
        public static string OldPreviewPath(string power)
        {
            foreach (var m in Magic) if (m.id == power) return Game.Inventory.CandyKinds.PathOf(m.old);
            return null;
        }

        [MenuItem(Root + "Check (Changes Nothing)", false, 0)]
        private static void CheckMenu() => Run(false);

        [MenuItem(Root + "Apply", false, 1)]
        private static void ApplyMenu() => Run(true);

        [MenuItem(Root + "Draw The Icons Again", false, 20)]
        private static void IconsMenu()
        {
            if (Busy()) return;
            var said = new StringBuilder();
            foreach (int n in Game.Inventory.CandyKinds.Numbers) Icons(n, IconYaw, IconZoom, said);
            Debug.Log($"{Tag} Icons:\n{said}");
        }

        [MenuItem(Root + "Back To The Old Candies", false, 40)]
        private static void BackMenu() => Run(true, true);

        /// <summary>Check or apply (or go back). Returns what it said.</summary>
        public static string Run(bool apply, bool back = false)
        {
            if (Busy()) return "busy";
            var job = new Job { apply = apply, back = back };
            try
            {
                if (!job.Prepare()) return job.End();
                job.Pickups();
                job.Previews();
                job.Powers();
                foreach (string path in Copies) job.Copy(path);
                foreach (int n in DreamCandies) job.Dream(n);
                job.IconsOfChanged();
            }
            catch (Exception e)
            {
                job.Odd("Stopped: " + e);
            }
            return job.End();
        }

        private static bool Busy()
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling) return false;
            Debug.LogWarning($"{Tag} Not in Play mode or while scripts compile. Nothing changed.");
            return true;
        }

        private class Job
        {
            public bool apply, back;
            private readonly StringBuilder said = new();
            private int changes, right, odd;
            private Material mine, old;
            private readonly Dictionary<Mesh, int> numberOf = new();        // old and new candy meshes -> N
            private readonly Dictionary<int, Mesh> wanted = new();
            private readonly HashSet<int> changed = new();
            private Material Look => back ? old : mine;

            private void Change(string what) { changes++; said.AppendLine((apply ? "  changed: " : "  would change: ") + what); }
            public void Odd(string what) { odd++; said.AppendLine("  LOOK AT: " + what); }

            public string End()
            {
                string s = $"{Tag} {(apply ? back ? "Back to the old candies" : "Apply" : "Check")}: {changes} {(apply ? "changed" : "to change")}, {right} right already, {odd} to look at.\n{said}";
                if (odd > 0) Debug.LogWarning(s); else Debug.Log(s);
                return s;
            }

            // ------------------------------------------------------------------------------------ the models

            public bool Prepare()
            {
                old = AssetDatabase.LoadAssetAtPath<Material>(OldMaterialPath);
                Palette();
                mine = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
                if (mine == null)
                {
                    Change($"{MaterialPath}: made");
                    if (apply) mine = MakeMaterial();
                }
                foreach (int n in Game.Inventory.CandyKinds.Numbers) Import(ModelPath(n));
                foreach (var m in Magic) Import(Folder + m.model + ".fbx");
                foreach (int n in Game.Inventory.CandyKinds.Numbers)
                {
                    var was = MeshOf($"{OldFolder}Candy_{n}.fbx");
                    var now = MeshOf(ModelPath(n));
                    if (was == null || now == null) { Odd($"Candy_{n}: no {(was == null ? "old" : "wrapped")} model. Nothing else was done."); return false; }
                    numberOf[was] = n;
                    numberOf[now] = n;
                    wanted[n] = back ? was : now;
                }
                if (old == null || apply && mine == null) { Odd("No candy material. Nothing else was done."); return false; }
                return true;
            }

            private static Mesh MeshOf(string path) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().FirstOrDefault();

            private void Palette()
            {
                if (AssetImporter.GetAtPath(PalettePath) is not TextureImporter t) { Odd($"no {PalettePath}"); return; }
                if (t.sRGBTexture && !t.mipmapEnabled && t.wrapMode == TextureWrapMode.Clamp && t.filterMode == FilterMode.Bilinear &&
                    t.textureCompression == TextureImporterCompression.Uncompressed && t.alphaSource == TextureImporterAlphaSource.None) { right++; return; }
                Change($"{PalettePath}: import settings");
                if (!apply) return;
                t.sRGBTexture = true;
                t.mipmapEnabled = false;                    // (flat patches of colour: a small one would mix the columns)
                t.wrapMode = TextureWrapMode.Clamp;
                t.filterMode = FilterMode.Bilinear;
                t.textureCompression = TextureImporterCompression.Uncompressed;
                t.alphaSource = TextureImporterAlphaSource.None;
                t.SaveAndReimport();
            }

            // The room set's shine and glow (Bedroom_Set_1_Mat lights itself by 0.129 of its own colour, so a candy shows in the
            // dark), without its warm tint: the palette has the colours as they are.
            private static Material MakeMaterial()
            {
                var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Wrapped_Candy_Mat", enableInstancing = true };
                var palette = AssetDatabase.LoadAssetAtPath<Texture2D>(PalettePath);
                m.SetTexture("_BaseMap", palette);
                m.SetColor("_BaseColor", Color.white);
                m.SetFloat("_Metallic", 0f);
                m.SetFloat("_Smoothness", 0.35f);
                m.SetTexture("_EmissionMap", palette);
                m.SetColor("_EmissionColor", new Color(0.12941177f, 0.12941177f, 0.12941177f));
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                AssetDatabase.CreateAsset(m, MaterialPath);
                AssetDatabase.SaveAssetIfDirty(m);
                return AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            }

            private void Import(string path)
            {
                if (AssetImporter.GetAtPath(path) is not ModelImporter m) { Odd($"no {path}"); return; }
                var slot = new AssetImporter.SourceAssetIdentifier(typeof(Material), "Wrapped_Candy_Mat");
                bool mapped = m.GetExternalObjectMap().TryGetValue(slot, out var to) && to != null && to == mine;
                if (mapped && !m.importAnimation && m.animationType == ModelImporterAnimationType.None && !m.importCameras && !m.importLights && !m.importBlendShapes &&
                    m.importTangents == ModelImporterTangents.None && m.importNormals == ModelImporterNormals.Import && !m.isReadable) { right++; return; }
                Change($"{path}: import settings");
                if (!apply) return;
                m.animationType = ModelImporterAnimationType.None;
                m.importAnimation = m.importCameras = m.importLights = m.importBlendShapes = m.importVisibility = false;
                m.importNormals = ModelImporterNormals.Import;
                m.importTangents = ModelImporterTangents.None;
                m.isReadable = false;
                m.AddRemap(slot, mine);
                m.SaveAndReimport();
            }

            // ------------------------------------------------------------------------------------ the pickups

            /// <summary>Gives this look the wrapped mesh and material (its own fields only, through the asset).</summary>
            private bool Swap(MeshFilter f, string where, int only = 0)
            {
                if (f == null || f.sharedMesh == null || !numberOf.TryGetValue(f.sharedMesh, out int n) || only != 0 && n != only || !f.TryGetComponent(out MeshRenderer r))
                {
                    Odd($"{where}: not a candy's look ({(f == null ? "no Mesh Filter" : f.sharedMesh == null ? "no mesh" : f.sharedMesh.name)}). Left as it is.");
                    return false;
                }
                bool known = r.sharedMaterials.Length == 1 && (r.sharedMaterial == old || r.sharedMaterial == mine);
                if (!known) { Odd($"{where}: wears {string.Join(", ", r.sharedMaterials.Select(m => m != null ? m.name : "nothing"))}, not the candies' material. Left as it is."); return false; }
                if (f.sharedMesh == wanted[n] && r.sharedMaterial == Look) { right++; return false; }
                Change($"{where}: {f.sharedMesh.name} -> {wanted[n].name}");
                if (!apply) return true;
                Set(f, "m_Mesh", wanted[n]);
                Set(r, "m_Materials.Array.data[0]", Look);
                return true;
            }

            private static void Set(Object on, string property, Object value)
            {
                var so = new SerializedObject(on);
                so.FindProperty(property).objectReferenceValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(on);
            }

            public void Pickups()
            {
                foreach (int n in Game.Inventory.CandyKinds.Numbers)
                {
                    var candy = AssetDatabase.LoadAssetAtPath<GameObject>(Game.Inventory.CandyKinds.PathOf(n));
                    if (candy == null) { Odd($"no Candy_{n} prefab"); continue; }
                    if (candy.GetComponentsInChildren<MeshFilter>(true).Length != 1) Odd($"Candy_{n}: more than one Mesh Filter; only the root's is changed.");
                    if (!Swap(candy.GetComponent<MeshFilter>(), $"Candy_{n}", n)) continue;
                    changed.Add(n);
                    if (apply) AssetDatabase.SaveAssetIfDirty(candy);
                }
            }

            // ------------------------------------------------------------------------------------ the magic candies

            public void Previews()
            {
                if (back) return;                               // (they stay; the cards go back to the old candies)
                foreach (var m in Magic)
                {
                    string path = PreviewFolder + m.model + ".prefab";
                    var mesh = MeshOf(Folder + m.model + ".fbx");
                    var has = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (has != null)
                    {
                        if (has.TryGetComponent(out MeshFilter f) && f.sharedMesh == mesh && has.TryGetComponent(out MeshRenderer r) && r.sharedMaterial == mine) right++;
                        else Odd($"{path}: not as it was made. Left as it is (delete it and run again for a new one).");
                        continue;
                    }
                    Change($"{path}: made (a look only)");
                    if (!apply) continue;
                    SetupUtility.EnsureFolder(PreviewFolder.TrimEnd('/'));
                    var go = new GameObject(m.model);
                    try
                    {
                        go.AddComponent<MeshFilter>().sharedMesh = mesh;
                        var look = go.AddComponent<MeshRenderer>();
                        look.sharedMaterial = mine;
                        look.shadowCastingMode = ShadowCastingMode.Off;
                        look.receiveShadows = false;
                        PrefabUtility.SaveAsPrefabAsset(go, path);
                    }
                    finally { Object.DestroyImmediate(go); }
                }
            }

            public void Powers()
            {
                var settings = AssetDatabase.LoadAssetAtPath<AdventureSettings>(AdventureMenu.AssetPath);
                if (settings == null) { Odd("no Adventure Settings"); return; }
                var so = new SerializedObject(settings);
                var list = so.FindProperty("powers.list");
                bool any = false;
                var seen = new HashSet<string>();
                for (int i = 0; i < list.arraySize; i++)
                {
                    var one = list.GetArrayElementAtIndex(i);
                    string id = one.FindPropertyRelative("id").stringValue;
                    var slot = one.FindPropertyRelative("model");
                    string now = AssetDatabase.GetAssetPath(slot.objectReferenceValue);
                    string preview = PreviewPath(id), pickup = OldPreviewPath(id);
                    if (preview == null) { Odd($"power {id}: has no magic candy model. Left as it is."); continue; }
                    seen.Add(id);
                    string to = back ? pickup : preview, from = back ? preview : pickup;
                    if (now == to) { right++; continue; }
                    if (now != from && now.Length > 0) { Odd($"power {id}: shows {now}, picked by hand. Left as it is."); continue; }
                    Change($"power {id}: {(now.Length > 0 ? System.IO.Path.GetFileNameWithoutExtension(now) : "no model")} -> {System.IO.Path.GetFileNameWithoutExtension(to)}");
                    if (!apply) continue;
                    slot.objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(to);
                    any = true;
                }
                foreach (var m in Magic) if (!seen.Contains(m.id)) Odd($"no power {m.id} in Adventure Settings");
                if (!any) return;
                so.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssetIfDirty(settings);
            }

            // ------------------------------------------------------------------------------------ the copies on show

            public void Copy(string path)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                string name = System.IO.Path.GetFileNameWithoutExtension(path);
                if (prefab == null) { Odd($"no {path}"); return; }
                int before = changes, found = 0;
                foreach (var f in prefab.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (f.sharedMesh == null || !numberOf.ContainsKey(f.sharedMesh)) continue;
                    found++;
                    if (PrefabUtility.IsPartOfPrefabInstance(f)) { Odd($"{name}/{f.name}: comes from another prefab. Left as it is."); continue; }
                    Swap(f, $"{name}/{f.name}");
                }
                foreach (var runner in prefab.GetComponentsInChildren<BackRoadRunner>(true))
                {
                    var so = new SerializedObject(runner);
                    var looks = so.FindProperty("candies");
                    bool any = false;
                    for (int i = 0; i < looks.arraySize; i++)
                    {
                        var one = looks.GetArrayElementAtIndex(i);
                        var mesh = one.FindPropertyRelative("mesh");
                        var mats = one.FindPropertyRelative("materials");
                        found++;
                        if (mesh.objectReferenceValue is not Mesh m || !numberOf.TryGetValue(m, out int n) || mats.arraySize != 1) { Odd($"{name}: road candy {i} isn't one of the six. Left as it is."); continue; }
                        var mat = mats.GetArrayElementAtIndex(0);
                        if (m == wanted[n] && mat.objectReferenceValue == Look) { right++; continue; }
                        Change($"{name}: road candy {i}: {m.name} -> {wanted[n].name}");
                        mesh.objectReferenceValue = wanted[n];
                        mat.objectReferenceValue = Look;
                        any = true;
                    }
                    if (!any || !apply) continue;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(runner);
                }
                if (found == 0) Odd($"{name}: no candy found in it.");
                if (apply && changes > before) AssetDatabase.SaveAssetIfDirty(prefab);
            }

            // Dreamland's own sweets hold the model itself: it is changed for the other one, the same size and middle for all.
            public void Dream(int n)
            {
                string path = $"Assets/Dreamland/Prefabs/Dream_Candy_{n}.prefab";
                string was = $"{OldFolder}Candy_{n}.fbx", now = ModelPath(n);
                string from = back ? now : was, to = back ? was : now;
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var holder = root.transform.Find("Look");
                    var model = holder != null && holder.childCount == 1 ? holder.GetChild(0).gameObject : null;
                    string source = model != null ? AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromOriginalSource(model)) : "";
                    if (source == to) { right++; return; }
                    if (source != from) { Odd($"Dream_Candy_{n}: its look is {(source.Length > 0 ? source : "not as it was made")}. Left as it is."); return; }
                    Change($"Dream_Candy_{n}: {System.IO.Path.GetFileNameWithoutExtension(from)} -> {System.IO.Path.GetFileNameWithoutExtension(to)}");
                    if (!apply) return;
                    Object.DestroyImmediate(model);
                    var made = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(to), holder);
                    made.transform.localPosition = Vector3.zero;
                    foreach (var r in made.GetComponentsInChildren<Renderer>(true))
                    {
                        r.shadowCastingMode = ShadowCastingMode.Off;
                        r.receiveShadows = false;
                    }
                    var b = Game.Dreamland.EditorTools.DreamKit.Bounds(holder.gameObject);
                    made.transform.localScale *= (back ? 0.115f : DreamSize) / Mathf.Max(b.size.x, b.size.y, b.size.z);
                    Game.Dreamland.EditorTools.DreamKit.Centre(holder.gameObject, false);
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }

            // ------------------------------------------------------------------------------------ the icons

            public void IconsOfChanged()
            {
                foreach (int n in changed)
                {
                    if (apply) Icons(n, back ? n >= 7 ? 180f : 0f : IconYaw, back ? 1f : IconZoom, said);
                    Change($"Candy_{n}: shop icon and recipe picture drawn again");
                }
            }
        }

        // The same files as before, so every link stays.
        private static void Icons(int number, float yaw, float zoom, StringBuilder said)
        {
            var candy = AssetDatabase.LoadAssetAtPath<GameObject>(Game.Inventory.CandyKinds.PathOf(number));
            foreach (string path in new[] { $"Assets/Data/Inventory/Icons/Candy_{number}.png", $"Assets/Data/Cooking/Icons/Candy_{number}.png" })
                if (PrefabIconMaker.MakeSprite(candy, path, yaw, zoom) == null) said.AppendLine($"  LOOK AT: {path}: not drawn.");
        }
    }
}
