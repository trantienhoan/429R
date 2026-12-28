using System;
using System.Linq;
using System.Text;
using Balls;
using Game.Adventure;
using Game.Bowling;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Gate Games > the two trials of 28 December 2026 (plan/game/429-Gate2-Pressure-and-Gate3-Smash.md): the parts
    /// of the Expert boxer's steel bucket and of Ball Valley's crash lane, and their switches. Re-runnable: it makes what's missing
    /// and fills empty slots, numbers already there stay. It never touches the scene.
    /// </summary>
    public static class SmashTrialsMenu
    {
        private const string Tag = "[Trials]", Root = "Tools/429 Game/Gate Games/";
        private const string AssetPath = "Assets/Resources/" + GateGameSettings.ResourceName + ".asset";
        private const string Kit = "Assets/Models/Winter_Sports/Smash_Kit.fbx", Folder = "Assets/Prefabs/WinterSports/";
        private const string PalettePath = "Assets/Themes/Christmas/Materials/Xmas_Palette_Mat.mat", Sounds = "Assets/Audio/SFX/";

        [MenuItem(Root + "Trials - Set Up The Bucket And The Crash Lane", false, 70)]
        private static void Menu() => Debug.Log(Build());

        // ------------------------------------------------------------------------------------------------ switches

        private const string Boxer = Root + "Trials - Expert Brawler For Everybody", Lane = Root + "Trials - Crash Lane For Everybody", Buttons = Root + "Trials - Buttons In Test Builds";

        [MenuItem(Boxer, false, 71)]
        private static void SwitchBoxer() => Switch(s => s.expertTrial.on = !s.expertTrial.on);
        [MenuItem(Boxer, true)]
        private static bool ShowBoxer() => Show(Boxer, s => s.expertTrial.on);
        [MenuItem(Lane, false, 72)]
        private static void SwitchLane() => Switch(s => s.smash.on = !s.smash.on);
        [MenuItem(Lane, true)]
        private static bool ShowLane() => Show(Lane, s => s.smash.on);
        [MenuItem(Buttons, false, 73)]
        private static void SwitchButtons() => Switch(s => s.expertTrial.offer = s.smash.offer = !(s.expertTrial.offer && s.smash.offer));
        [MenuItem(Buttons, true)]
        private static bool ShowButtons() => Show(Buttons, s => s.expertTrial.offer && s.smash.offer);

        private static GateGameSettings Asset => AssetDatabase.LoadAssetAtPath<GateGameSettings>(AssetPath);

        private static void Switch(Action<GateGameSettings> how)
        {
            var set = Asset;
            if (set == null) return;
            Undo.RecordObject(set, "Trials");
            how(set);
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssetIfDirty(set);
            Debug.Log($"{Tag} Expert Brawler for everybody: {set.expertTrial.on}. Crash lane for everybody: {set.smash.on}. Buttons in test builds: boxing {set.expertTrial.offer}, valley {set.smash.offer}.");
        }

        private static bool Show(string item, Func<GateGameSettings, bool> on)
        {
            var set = Asset;
            UnityEditor.Menu.SetChecked(item, set != null && on(set));
            return set != null;
        }

        // ------------------------------------------------------------------------------------------------ parts

        public static string Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Tag + " not in Play mode.";
            var report = new StringBuilder(Tag + "\n");
            var set = Asset;
            var palette = AssetDatabase.LoadAssetAtPath<Material>(PalettePath);
            if (set == null || palette == null || AssetImporter.GetAtPath(Kit) is not ModelImporter m) return report + $"  MISSING: settings {set != null}, palette {palette != null}, {Kit}";
            // (Readable: the bits that fly about are drawn as particles, which need the shapes in memory.)
            if (m.materialImportMode != ModelImporterMaterialImportMode.None || m.importAnimation || !m.isReadable)
            {
                m.materialImportMode = ModelImporterMaterialImportMode.None;
                m.importAnimation = m.importCameras = m.importLights = m.importBlendShapes = false;
                m.animationType = ModelImporterAnimationType.None;
                m.isReadable = true;
                m.SaveAndReimport();
            }

            // The bucket.
            var b = set.expertTrial.bucketLook;
            if (b.shapes.Length == 0 || b.shapes[0] == null) b.shapes = new[] { Part("Steel_Bucket_0"), Part("Steel_Bucket_1"), Part("Steel_Bucket_2") };
            if (b.material == null) b.material = palette;
            if (b.sounds.Length == 0) b.sounds = Clips("metal_hit_1", "metal_hit_2", "metal_hit_3");

            // The crash lane.
            var s = set.smash;
            if (s.wood.Length == 0 || s.wood[0] == null) s.wood = new[] { Part("Smash_Plank") };
            if (s.paper.Length == 0 || s.paper[0] == null) s.paper = new[] { Part("Smash_Bit_0"), Part("Smash_Bit_1"), Part("Smash_Bit_2") };
            if (s.snow.Length == 0 || s.snow[0] == null) s.snow = new[] { Part("Smash_Snow") };
            if (s.bitsMaterial == null) s.bitsMaterial = palette;
            if (s.firework == null) s.firework = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Light/Firework_Win.prefab");
            if (s.cheers.Length == 0) s.cheers = Clips("KO cheer_1", "KO cheer_2", "KO cheer_3");
            var wood = Clips("wood_furniture_break_1", "wood_furniture_break_2", "wood_furniture_break_3", "wood_furniture_break_4");
            var thump = Clips("Snowman_Punch_Cartoon", "Snowman_Punch_Cartoon_Small");

            if (s.gifts == null)
            {
                var gift = AssetDatabase.LoadAllAssetsAtPath("Assets/Themes/Christmas/Models/Present_Box.fbx").OfType<GameObject>().ToArray();
                var paint = AssetDatabase.LoadAssetAtPath<Material>("Assets/Themes/Christmas/Materials/Xmas_Present_Mat.mat");
                GameObject Box(string name) => gift.FirstOrDefault(g => g.name == name && g.TryGetComponent(out MeshFilter _));
                s.gifts = Stack("Smash_Gifts", new[] { (Box("Present_Box"), 0.56f, 8f), (Box("Present_Box_Green"), 0.44f, -17f) }, paint, SmashProp.Kind.Gifts, SmashProp.Bits.Paper, 8, wood, 0.4f, report);
            }
            if (s.boxes == null)
                s.boxes = Stack("Smash_Boxes", new[] { (Load("Assets/Prefabs/PlayGround/House_Pieces/House_Wood_Box.prefab"), 0.56f, 6f), (Load("Assets/Prefabs/PlayGround/House_Pieces/House_pumpkin_0.prefab"), 0.44f, 170f) },
                    null, SmashProp.Kind.Gifts, SmashProp.Bits.Wood, 7, wood, 0.5f, report);
            if (s.barrel == null)
                s.barrel = Stack("Smash_Barrel", new[] { (Load("Assets/Prefabs/PlayGround/House_Pieces/House_Wood_Barrel.prefab"), 0.95f, 0f) }, null, SmashProp.Kind.Barrel, SmashProp.Bits.Wood, 8, wood, 0.55f, report);
            if (s.fence == null) s.fence = Fence(palette, wood, report);
            if (s.snowman == null) s.snowman = Snowman(palette, thump, report);

            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            report.AppendLine($"  bucket ready {b.Ready}, crash lane ready {s.Ready}. For everybody: Expert Brawler {set.expertTrial.on}, crash lane {s.on}. Buttons in test builds: {set.expertTrial.offer}, {s.offer}.");
            return report.ToString();
        }

        private static GameObject Load(string path) => AssetDatabase.LoadAssetAtPath<GameObject>(path);
        private static Mesh Part(string name) => AssetDatabase.LoadAllAssetsAtPath(Kit).OfType<Mesh>().FirstOrDefault(x => x.name == name);
        private static AudioClip[] Clips(params string[] names) => names.Select(n => AssetDatabase.LoadAssetAtPath<AudioClip>(Sounds + n + ".wav")).Where(c => c != null).ToArray();

        private static MeshRenderer Shape(string name, Mesh mesh, Material[] mats, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = mats;
            r.shadowCastingMode = ShadowCastingMode.On;
            return r;
        }

        private static (GameObject go, SmashProp prop, Transform look) New(string name, SmashProp.Kind kind, SmashProp.Bits bits, int pieces, AudioClip[] sounds, float volume)
        {
            var go = new GameObject(name);
            var prop = go.AddComponent<SmashProp>();
            var look = new GameObject("Look").transform;
            look.SetParent(go.transform, false);
            prop.kind = kind;
            prop.bits = bits;
            prop.pieces = pieces;
            prop.sounds = sounds;
            prop.volume = volume;
            prop.look = look;
            return (go, prop, look);
        }

        private static SmashProp Save(GameObject go, StringBuilder report)
        {
            var made = PrefabUtility.SaveAsPrefabAsset(go, Folder + go.name + ".prefab");
            var parts = go.GetComponentsInChildren<MeshFilter>(true);
            report.AppendLine($"  made {go.name}: {parts.Sum(f => (int)f.sharedMesh.GetIndexCount(0) / 3)}+ triangles, {parts.Sum(f => f.sharedMesh.subMeshCount)} draws, radius {go.GetComponent<SmashProp>().radius:0.00}, high {go.GetComponent<SmashProp>().high:0.00}");
            Object.DestroyImmediate(go);
            return made.GetComponent<SmashProp>();
        }

        // Things on top of each other, each so high and turned so far.
        private static SmashProp Stack(string name, (GameObject from, float high, float turn)[] things, Material paint, SmashProp.Kind kind, SmashProp.Bits bits, int pieces, AudioClip[] sounds, float volume, StringBuilder report)
        {
            var (go, prop, look) = New(name, kind, bits, pieces, sounds, volume);
            float top = 0f, wide = 0f;
            foreach (var (from, high, turn) in things)
            {
                if (from == null)
                {
                    report.AppendLine($"  MISSING a part of {name}");
                    Object.DestroyImmediate(go);
                    return null;
                }
                var on = new GameObject(from.name).transform;
                on.SetParent(look, false);
                var shape = new Bounds();
                bool any = false;
                foreach (var f in from.GetComponentsInChildren<MeshFilter>())
                {
                    if (f.sharedMesh == null || !f.TryGetComponent(out MeshRenderer r) || !r.enabled) continue;
                    // (Only itself: the kit's file has its other colours as children beside it.)
                    if (paint != null && f.gameObject != from) continue;
                    var part = Shape(f.name, f.sharedMesh, paint != null ? r.sharedMaterials.Select(_ => paint).ToArray() : r.sharedMaterials, on);
                    part.transform.SetPositionAndRotation(f.transform.position, f.transform.rotation);
                    part.transform.localScale = f.transform.lossyScale;
                    if (any) shape.Encapsulate(part.bounds);
                    else shape = part.bounds;
                    any = true;
                }
                if (!any) continue;
                float size = high / shape.size.y;
                on.localScale = Vector3.one * size;
                on.localRotation = Quaternion.Euler(0f, turn, 0f);
                on.localPosition = Vector3.up * top - on.localRotation * (size * new Vector3(shape.center.x, shape.min.y, shape.center.z));
                top += high;
                wide = Mathf.Max(wide, Mathf.Max(shape.extents.x, shape.extents.z) * size);
            }
            prop.radius = wide;
            prop.high = top;
            var hit = go.AddComponent<CapsuleCollider>();
            hit.radius = wide;
            hit.height = Mathf.Max(top + wide, wide * 2f);
            hit.center = Vector3.up * (hit.height * 0.5f - wide * 0.5f);
            return Save(go, report);
        }

        private static SmashProp Fence(Material palette, AudioClip[] sounds, StringBuilder report)
        {
            var (go, prop, look) = New("Smash_Fence", SmashProp.Kind.Fence, SmashProp.Bits.Wood, 10, sounds, 0.6f);
            Shape("Fence", Part("Smash_Fence"), new[] { palette }, look);
            prop.radius = 0.08f;
            prop.half = 0.9f;
            prop.high = 0.94f;
            var hit = go.AddComponent<BoxCollider>();
            hit.size = new Vector3(1.8f, 0.94f, 0.12f);
            hit.center = Vector3.up * 0.47f;
            return Save(go, report);
        }

        // The bowling pin's snowman (a pumpkin man when it isn't Christmas), as tall as a man. His hat and nose fly off whole.
        private static SmashProp Snowman(Material palette, AudioClip[] sounds, StringBuilder report)
        {
            var pin = Load(Folder + "Snow_Pin.prefab");
            if (pin == null)
            {
                report.AppendLine("  MISSING Snow_Pin");
                return null;
            }
            const float size = 3.1f;
            var (go, prop, look) = New("Smash_Snowman", SmashProp.Kind.Snowman, SmashProp.Bits.Snow, 16, sounds, 0.8f);
            var loose = new System.Collections.Generic.List<MeshRenderer>();
            foreach (var f in pin.GetComponentsInChildren<MeshFilter>())
            {
                var part = Shape(f.name, f.sharedMesh, f.GetComponent<MeshRenderer>().sharedMaterials, look);
                part.transform.SetLocalPositionAndRotation(f.transform.position, f.transform.rotation);
                part.transform.localScale = f.transform.lossyScale;
                if (f.name is "Hat" or "Nose") loose.Add(part);
            }
            look.localScale = Vector3.one * size;
            prop.loose = loose.ToArray();
            prop.radius = 0.18f * size;
            prop.high = 0.66f * size;
            prop.keeps = 0.85f;
            var hit = go.AddComponent<CapsuleCollider>();
            hit.radius = prop.radius;
            hit.height = prop.high;
            hit.center = Vector3.up * (prop.high * 0.5f);
            var colours = new SerializedObject(go.AddComponent<SeasonPaint>());
            var from = new SerializedObject(pin.GetComponent<SeasonPaint>());
            foreach (string slot in new[] { "snow", "pumpkin" }) colours.FindProperty(slot).objectReferenceValue = from.FindProperty(slot).objectReferenceValue;
            colours.ApplyModifiedPropertiesWithoutUndo();
            return Save(go, report);
        }
    }
}
