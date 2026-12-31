using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Game.Combat.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Items > Knight's Clover Armor (owner, 2026-12-31: "I've done edit the knight armour, check and get
    /// them in"): the clean emerald and gold armor from the owner's Knight-Armor.blend.
    ///
    /// Put On (re-runnable): the four armor pickups, the guide Knight on the path (Prefabs/Player/Knight) and the four Knights
    /// of the opening (Resources/Opening_Battle; red, blue and purple keep their colours) show it. The new look is an extra
    /// child beside the old one, which is only switched off: skeletons, clips, sizes, grabs, pipes and numbers stay. The
    /// Knight of the My Knight page puts it on too (Knight Armor Settings > Worn), and the HUD shows its helmet.
    /// Go Back: the new children go, the old looks are on again, the old helmet is in the HUD again.
    /// Check Only: changes nothing, says what every one of them wears.
    ///
    /// The models are made by Tools/Art/Knight_Clover/to_unity.py. Prefabs and assets only: nothing in the scene.
    /// </summary>
    public static class KnightCloverMenu
    {
        private const string Root = "Tools/429 Game/Items/Knight's Clover Armor/", Tag = "[Clover Armor]", New = "Clover Look";
        private const string Models = "Assets/Models/Knight_Clover/", Whole = Models + "Knight_Clover.fbx", Loose = Models + "Knight_Clover_Pieces.fbx", Worn = Models + "Knight_Clover_Worn.fbx";
        private const string Centimetres = Models + "Knight_Clover_Centimetres.asset";
        private const string Strips = "Assets/M_Textures/Knight/Knight_Clover/Knight_Clover_", Paints = "Assets/Materials/Knight_Clover/";
        private const string BodyPaint = "Assets/Materials/Knight_Armour_Sword_Shield_Mat.mat", Settings = "Assets/Resources/Knight Armor Settings.asset";
        private const string OldIcon = "Assets/Images/Knight_Helmet_Bar.png", NewIcon = "Assets/Images/Knight_Clover_Helmet_Bar.png";
        private static readonly string[] Colours = { "Green", "Red", "Blue", "Purple" };

        // The pickup, its old look, the new piece.
        private static readonly (string prefab, string old, string piece)[] Pickups =
        {
            ("Helmet", "Pie_Knight_Helmet", "Knight_Clover_Helmet"), ("Chest", "Pie_Knight_Chest_Piece", "Knight_Clover_Chest_Piece"),
            ("Bracers", "Pie_Knight_Bracer", "Knight_Clover_Bracer"), ("Boots", "Pie_Knight_Boots", "Knight_Clover_Boots"),
        };
        private static readonly (string prefab, string knight, string colour)[] Knights =
        {
            ("Assets/Prefabs/Player/Knight.prefab", "", "Green"),
            ("Assets/Resources/Opening_Battle.prefab", "Lead Knight", "Red"), ("Assets/Resources/Opening_Battle.prefab", "Stuck Knight", "Green"),
            ("Assets/Resources/Opening_Battle.prefab", "Thrower Knight", "Blue"), ("Assets/Resources/Opening_Battle.prefab", "Fighting Knight", "Purple"),
        };

        [MenuItem(Root + "Put On", false, 300)] public static void PutOn() => Run(true);
        [MenuItem(Root + "Go Back To The Old Armor", false, 301)] public static void GoBack() => Run(false);
        [MenuItem(Root + "Put On", true)]
        [MenuItem(Root + "Go Back To The Old Armor", true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem(Root + "Check Only", false, 320)]
        public static void Check()
        {
            var lines = new List<string>();
            foreach (var p in Pickups) lines.Add(p.prefab + ": " + Wears(AssetDatabase.LoadAssetAtPath<GameObject>(PickupPath(p.prefab)).transform.Find("Model"), p.old));
            foreach (var k in Knights) lines.Add((k.knight == "" ? "Guide Knight" : k.knight) + ": " + Wears(Of(AssetDatabase.LoadAssetAtPath<GameObject>(k.prefab).transform, k.knight), "Pie_Knight"));
            var icon = Icon(AssetDatabase.LoadMainAssetAtPath(Settings)).objectReferenceValue;
            Debug.Log($"{Tag} " + string.Join(", ", lines) + ". HUD: " + (icon != null ? icon.name : "no picture") + ". My Knight page: " + OnPage() + ".");
        }

        private static string OnPage()
        {
            var pieces = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(Settings)).FindProperty("pieces");
            int own = Enumerable.Range(0, pieces.arraySize).Count(i => pieces.GetArrayElementAtIndex(i).FindPropertyRelative("worn").objectReferenceValue != null);
            return own == 0 ? "old armor" : own == pieces.arraySize ? "clover armor" : own + " of " + pieces.arraySize + " pieces";
        }

        private static string PickupPath(string id) => $"Assets/Prefabs/Items/Knight_Armor/Knight_Armor_{id}.prefab";
        private static Transform Of(Transform root, string knight) => knight == "" ? root : root.Find(knight);
        private static SerializedProperty Icon(Object settings) => new SerializedObject(settings).FindProperty("icon");

        private static string Wears(Transform at, string oldName)
        {
            if (at == null) return "not found";
            var old = at.Find(oldName);
            var now = at.Find(New);
            if (now == null) return old != null && old.gameObject.activeSelf ? "old armor" : "NOTHING";
            return old != null && old.gameObject.activeSelf ? "BOTH" : "clover armor";
        }

        private static void Run(bool on)
        {
            if (on && !Ready()) return;
            foreach (var p in Pickups) Edit(PickupPath(p.prefab), root => Pickup(root.Find("Model"), p.old, p.piece, on));
            foreach (var group in Knights.GroupBy(k => k.prefab))
                Edit(group.Key, root => { foreach (var k in group) Knight(Of(root, k.knight), k.colour, on); });
            var settings = AssetDatabase.LoadMainAssetAtPath(Settings);
            var picture = AssetDatabase.LoadAllAssetsAtPath(on ? NewIcon : OldIcon).OfType<Sprite>().FirstOrDefault();
            var icon = Icon(settings);
            if (picture != null && icon != null && icon.objectReferenceValue != picture)
            {
                icon.objectReferenceValue = picture;
                icon.serializedObject.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(settings);
            }
            OnThePage(settings, on);
            AssetDatabase.SaveAssets();
            Check();
        }

        /// <summary>The My Knight page: his bare body has the same bones, in the same order.</summary>
        private static void OnThePage(Object settings, bool on)
        {
            var so = new SerializedObject(settings);
            var pieces = so.FindProperty("pieces");
            var meshes = AssetDatabase.LoadAllAssetsAtPath(Worn).OfType<Mesh>().ToArray();
            for (int i = 0; i < pieces.arraySize; i++)
            {
                var piece = pieces.GetArrayElementAtIndex(i);
                string id = piece.FindPropertyRelative("id").stringValue;
                string name = Pickups.Where(p => p.prefab == id).Select(p => p.piece.Replace("Knight_Clover_", "Knight_Clover_Worn_")).FirstOrDefault();
                var mesh = on ? meshes.FirstOrDefault(m => m.name == name) : null;
                if (on && mesh == null) Debug.LogError($"{Tag} {Worn} has no {id}: the My Knight page keeps its old one.");
                piece.FindPropertyRelative("worn").objectReferenceValue = mesh;
                piece.FindPropertyRelative("wornPaint").objectReferenceValue = mesh != null ? Paint("Green") : null;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
        }

        private static void Edit(string path, System.Action<Transform> change)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                change(root.transform);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        /// <summary>The new look's own object, empty. None when going back.</summary>
        private static Transform Swap(Transform at, Transform old, bool on)
        {
            var had = at.Find(New);
            if (had != null) Object.DestroyImmediate(had.gameObject);
            old.gameObject.SetActive(!on);
            if (!on) return null;
            var made = new GameObject(New) { layer = old.gameObject.layer, tag = old.gameObject.tag }.transform;
            made.SetParent(at, false);
            made.SetSiblingIndex(old.GetSiblingIndex() + 1);
            return made;
        }

        private static void Pickup(Transform model, string oldName, string piece, bool on)
        {
            var old = model.Find(oldName);
            old.gameObject.SetActive(true);
            var was = InModel(model, old, old.GetComponent<MeshFilter>().sharedMesh.bounds);
            var made = Swap(model, old, on);
            if (made == null) return;
            var mesh = AssetDatabase.LoadAllAssetsAtPath(Loose).OfType<Mesh>().First(m => m.name == piece);
            made.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var look = made.gameObject.AddComponent<MeshRenderer>();
            Like(look, old.GetComponent<MeshRenderer>());
            look.sharedMaterial = Paint("Green");
            // In the old one's place, its longest side as long: the grab box, the glow and the aura fit as before.
            var b = mesh.bounds;
            float scale = Longest(was.size) / Longest(b.size);
            made.localScale = Vector3.one * scale;
            made.localPosition = was.center - b.center * scale;
        }

        private static float Longest(Vector3 v) => Mathf.Max(v.x, v.y, v.z);

        private static Bounds InModel(Transform model, Transform part, Bounds b)
        {
            var m = model.worldToLocalMatrix * part.localToWorldMatrix;
            var box = new Bounds(m.MultiplyPoint3x4(b.center), Vector3.zero);
            for (int i = 0; i < 8; i++)
                box.Encapsulate(m.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))));
            return box;
        }

        private static void Knight(Transform knight, string colour, bool on)
        {
            var old = knight.Find("Pie_Knight");
            var worn = old.GetComponent<SkinnedMeshRenderer>();
            var made = Swap(knight, old, on);
            if (made == null) return;
            made.localPosition = old.localPosition;
            made.localRotation = old.localRotation;
            made.localScale = old.localScale;
            var his = AssetDatabase.LoadAssetAtPath<GameObject>(Whole).GetComponentInChildren<SkinnedMeshRenderer>(true);
            var bones = knight.GetComponentsInChildren<Transform>(true).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
            var missing = his.bones.Where(b => !bones.ContainsKey(b.name)).Select(b => b.name).ToArray();
            if (missing.Length > 0) Debug.LogError($"{Tag} {knight.name} has no bone {string.Join(", ", missing)}.");
            var look = made.gameObject.AddComponent<SkinnedMeshRenderer>();
            Like(look, worn);
            look.sharedMesh = Fitting(his, knight, bones);
            look.bones = his.bones.Select(b => bones.TryGetValue(b.name, out var mine) ? mine : worn.rootBone).ToArray();
            look.rootBone = worn.rootBone;
            look.quality = worn.quality;
            look.updateWhenOffscreen = worn.updateWhenOffscreen;
            var box = worn.localBounds;
            look.localBounds = box;
            look.sharedMaterials = new[] { AssetDatabase.LoadAssetAtPath<Material>(BodyPaint), Paint(colour) };
        }

        /// <summary>
        /// The opening's skeleton is in centimetres (its bones are 0.01 big), the guide's in metres: the same shape, with
        /// the bones' rest places in the skeleton's own units. The copy is made again on every run.
        /// </summary>
        private static Mesh Fitting(SkinnedMeshRenderer his, Transform knight, Dictionary<string, Transform> bones)
        {
            float units = knight.lossyScale.x / bones[his.rootBone.name].lossyScale.x;
            if (Mathf.Abs(units - 1f) < 0.01f) return his.sharedMesh;
            var made = Object.Instantiate(his.sharedMesh);
            made.name = Path.GetFileNameWithoutExtension(Centimetres);
            made.bindposes = his.sharedMesh.bindposes.Select(b => Matrix4x4.Scale(Vector3.one * units) * b).ToArray();
            var had = AssetDatabase.LoadAssetAtPath<Mesh>(Centimetres);
            if (had == null)
            {
                AssetDatabase.CreateAsset(made, Centimetres);
                return made;
            }
            EditorUtility.CopySerialized(made, had);
            Object.DestroyImmediate(made);
            return had;
        }

        private static void Like(Renderer to, Renderer from)
        {
            to.shadowCastingMode = from.shadowCastingMode;
            to.receiveShadows = from.receiveShadows;
            to.lightProbeUsage = from.lightProbeUsage;
            to.reflectionProbeUsage = from.reflectionProbeUsage;
            to.motionVectorGenerationMode = from.motionVectorGenerationMode;
            to.renderingLayerMask = from.renderingLayerMask;
        }

        private static Material Paint(string colour) => AssetDatabase.LoadAssetAtPath<Material>($"{Paints}Knight_Clover_{colour}_Mat.mat");

        /// <summary>The import settings and the four materials; made once, then left alone.</summary>
        private static bool Ready()
        {
            foreach (string path in new[] { Whole, Loose, Worn })
            {
                if (AssetImporter.GetAtPath(path) is not ModelImporter model)
                {
                    Debug.LogError($"{Tag} Missing {path}: run Tools/Art/Knight_Clover/to_unity.py in Blender. Nothing changed.");
                    return false;
                }
                if (model.materialImportMode == ModelImporterMaterialImportMode.None && !model.importAnimation) continue;
                model.materialImportMode = ModelImporterMaterialImportMode.None;
                model.importAnimation = model.importCameras = model.importLights = model.importBlendShapes = false;
                model.animationType = ModelImporterAnimationType.Generic;
                model.importNormals = ModelImporterNormals.Import;
                model.importTangents = ModelImporterTangents.CalculateMikk;
                model.SaveAndReimport();
            }
            if (!AssetDatabase.IsValidFolder(Paints.TrimEnd('/'))) AssetDatabase.CreateFolder("Assets/Materials", "Knight_Clover");
            foreach (string colour in Colours)
            {
                string strip = Strips + colour + ".png", path = $"{Paints}Knight_Clover_{colour}_Mat.mat";
                if (AssetImporter.GetAtPath(strip) is not TextureImporter image)
                {
                    Debug.LogError($"{Tag} Missing {strip}. Nothing changed.");
                    return false;
                }
                // Flat colours side by side: smaller mips would mix them.
                if (image.mipmapEnabled || image.wrapMode != TextureWrapMode.Clamp)
                {
                    image.mipmapEnabled = false;
                    image.wrapMode = TextureWrapMode.Clamp;
                    image.textureCompression = TextureImporterCompression.CompressedHQ;
                    image.SaveAndReimport();
                }
                if (File.Exists(path)) continue;
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(strip);
                var paint = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = Path.GetFileNameWithoutExtension(path) };
                paint.SetTexture("_BaseMap", texture);
                paint.SetColor("_BaseColor", Color.white);
                paint.SetFloat("_Metallic", 0f);
                paint.SetFloat("_Smoothness", 0.15f);
                // As the old Knights': a little of their own colour in the dark.
                paint.EnableKeyword("_EMISSION");
                paint.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                paint.SetTexture("_EmissionMap", texture);
                paint.SetColor("_EmissionColor", Color.white * 0.132f);
                AssetDatabase.CreateAsset(paint, path);
            }
            return true;
        }
    }
}
