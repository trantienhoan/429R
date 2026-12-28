using System.Linq;
using Game.Runner;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Runner > Riddle Gates > (plan/game/429-Runner-Riddle-Gates.md, 2026-12-26)
    /// - Set Up: the model's and the picture sheet's import, the two materials and Riddle Gate Look, and the look into Back Road
    ///   Pacing. Again and again is fine: numbers, sounds and colours changed by hand stay. No scene, no prefab.
    /// - Riddle Gates On: the one switch (Back Road Pacing > Riddles). Off, the back road is what it was before them.
    /// - Test The Riddles And Roads: thousands of riddles worked out a second time, and hundreds of roads with walls.
    /// </summary>
    public static class RiddleGatesMenu
    {
        private const string Menu = "Tools/429 Game/Runner/Riddle Gates/", OnMenu = Menu + "Riddle Gates On";
        private const string Pacing = "Assets/Resources/" + RunnerPacing.ResourcePath + ".asset";
        private const string Model = "Assets/Models/Riddle_Gate/Riddle_Gate.fbx", Sheet = "Assets/M_Textures/Riddle_Gate/Riddle_Signs.png";
        private const string Doors = "Assets/M_Textures/Castle_Doors/Castle_Door.png", Folder = "Assets/Materials/Riddle_Gate";
        private const string LookPath = "Assets/Data/BackRoad/Riddle Gate Look.asset", Sounds = "Assets/Audio/SFX/";

        [MenuItem(Menu + "Set Up")]
        public static string SetUp()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            var pacing = AssetDatabase.LoadAssetAtPath<RunnerPacing>(Pacing);
            var doors = AssetDatabase.LoadAssetAtPath<Texture2D>(Doors);
            if (pacing == null || doors == null) return Log($"missing {(pacing == null ? Pacing : Doors)}: nothing done.");
            if (AssetImporter.GetAtPath(Model) is not ModelImporter model || AssetImporter.GetAtPath(Sheet) is not TextureImporter sheet)
                return Log($"missing {Model} or {Sheet}: run Tools/Art/Riddle_Gate/model.py and sheet.py. Nothing done.");
            Import(model);
            Import(sheet);
            Directories("Assets/Materials", "Riddle_Gate");
            Directories("Assets/Data", "BackRoad");
            var look = AssetDatabase.LoadAssetAtPath<RiddleGateLook>(LookPath);
            if (look == null)
            {
                look = ScriptableObject.CreateInstance<RiddleGateLook>();
                AssetDatabase.CreateAsset(look, LookPath);
            }
            look.wood = Mat("Riddle_Gate_Mat", "429/Riddle Gate", doors);
            look.signs = Mat("Riddle_Signs_Mat", "429/Riddle Signs", AssetDatabase.LoadAssetAtPath<Texture2D>(Sheet));
            // The parts, by their names; every one of them must sit straight, or the wall would be put together askew.
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(Model).transform;
            var parts = root.GetComponentsInChildren<MeshFilter>(true).ToDictionary(f => f.name);
            string askew = string.Join(", ", parts.Values.Where(f => Quaternion.Angle(f.transform.rotation, Quaternion.identity) > 0.1f || (f.transform.lossyScale - Vector3.one).magnitude > 0.001f).Select(f => f.name));
            if (askew != "") return Log("these parts of the model aren't straight: " + askew + ". Nothing more done.");
            Mesh Of(string name) => parts.TryGetValue(name, out var f) ? f.sharedMesh : null;
            look.wall = Of("Wall");
            look.posts = Of("Posts");
            look.snow = Of("Snow");
            look.leaf = Of("Leaf");
            look.low = Of("Low");
            look.top = Of("Top");
            look.frame = Of("Frame");
            look.pointer = Of("Pointer");
            var boards = parts.Values.Where(f => f.name.StartsWith("Plank_")).OrderBy(f => f.name).ToArray();
            look.planks = boards.Select(f => f.sharedMesh).ToArray();
            // (The model looks along +z, the wall at the player: half a turn.)
            look.plankAt = boards.Select(f => Vector3.Scale(f.transform.position, new Vector3(-1f, 1f, -1f))).ToArray();
            if (look.right == null) look.right = Clip("Clear,_resonant_bell_1.wav");
            if (look.wrong == null) look.wrong = Clip("bone_bonk_1.wav");
            if (look.prize == null) look.prize = Clip("ka_ching.wav");
            EditorUtility.SetDirty(look);
            AssetDatabase.SaveAssetIfDirty(look);
            pacing.riddle ??= new RiddleRules();
            pacing.riddle.look = look;
            EditorUtility.SetDirty(pacing);
            AssetDatabase.SaveAssetIfDirty(pacing);
            int triangles = parts.Values.Sum(f => (int)(f.sharedMesh.GetIndexCount(0) / 3));
            return Log($"{(look.Whole ? "whole" : "NOT WHOLE")}: {parts.Count} parts, {triangles} triangles, {boards.Length} boards; sounds {Name(look.right)}, {Name(look.wrong)}, {Name(look.prize)}. Riddles are {(On(pacing) ? "ON" : "OFF")}.");
        }

        [MenuItem(OnMenu)]
        public static string Switch()
        {
            var pacing = AssetDatabase.LoadAssetAtPath<RunnerPacing>(Pacing);
            if (pacing == null) return Log("missing " + Pacing);
            return Turn(!On(pacing));
        }

        [MenuItem(OnMenu, true)]
        private static bool Ticked()
        {
            var pacing = AssetDatabase.LoadAssetAtPath<RunnerPacing>(Pacing);
            UnityEditor.Menu.SetChecked(OnMenu, pacing != null && On(pacing));
            return pacing != null;
        }

        /// <summary>The switch in the asset, saved.</summary>
        public static string Turn(bool on)
        {
            var pacing = AssetDatabase.LoadAssetAtPath<RunnerPacing>(Pacing);
            var so = new SerializedObject(pacing);
            so.FindProperty("riddles").boolValue = on;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pacing);
            AssetDatabase.SaveAssetIfDirty(pacing);
            return Log($"Riddles are {(on ? "ON" : "OFF")} from the next run on{(on && (pacing.riddle == null || pacing.riddle.look == null) ? ", but the look is missing: Set Up first" : "")}.");
        }

        private static bool On(RunnerPacing pacing) => new SerializedObject(pacing).FindProperty("riddles").boolValue;

        [MenuItem(Menu + "Test The Riddles And Roads")]
        public static string Test() => Test(24000, 400, 3180f);

        public static string Test(int riddles, int roads, float metres)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            string report = RiddleGateTests.Run(RunnerPacing.I, riddles, roads, metres, out int bad);
            report += $" ({clock.Elapsed.TotalSeconds:0.0} s)";
            if (bad > 0) Debug.LogError("[Riddle Gates] " + report);
            else Log(report);
            return report;
        }

        private static AudioClip Clip(string file) => AssetDatabase.LoadAssetAtPath<AudioClip>(Sounds + file);
        private static string Name(Object o) => o != null ? o.name : "NONE";

        private static void Import(ModelImporter m)
        {
            if (m.materialImportMode == ModelImporterMaterialImportMode.None && !m.importAnimation && m.importNormals == ModelImporterNormals.Import && !m.importCameras && m.meshCompression == ModelImporterMeshCompression.Off) return;
            m.materialImportMode = ModelImporterMaterialImportMode.None;
            m.importAnimation = m.importCameras = m.importLights = m.importBlendShapes = m.importVisibility = false;
            m.animationType = ModelImporterAnimationType.None;
            m.importNormals = ModelImporterNormals.Import;
            m.importTangents = ModelImporterTangents.None;
            m.isReadable = false;
            m.SaveAndReimport();
        }

        private static void Import(TextureImporter t)
        {
            var android = t.GetPlatformTextureSettings("Android");
            if (t.alphaIsTransparency && t.mipmapEnabled && android.overridden && t.wrapMode == TextureWrapMode.Clamp) return;
            t.textureType = TextureImporterType.Default;
            t.alphaSource = TextureImporterAlphaSource.FromInput;
            t.alphaIsTransparency = t.sRGBTexture = t.mipmapEnabled = true;
            // (The far steps stay crisp, and the signs keep their thickness there.)
            t.mipmapFilter = TextureImporterMipFilter.KaiserFilter;
            t.mipMapBias = -0.5f;
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Trilinear;
            t.anisoLevel = 4;
            t.maxTextureSize = 1024;
            t.textureCompression = TextureImporterCompression.CompressedHQ;
            android.overridden = true;
            android.maxTextureSize = 1024;
            android.format = TextureImporterFormat.ASTC_4x4;
            t.SetPlatformTextureSettings(android);
            t.SaveAndReimport();
        }

        private static void Directories(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
        }

        private static Material Mat(string name, string shader, Texture2D picture)
        {
            string path = $"{Folder}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find(shader));
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = Shader.Find(shader);
            m.SetTexture("_BaseMap", picture);
            EditorUtility.SetDirty(m);
            AssetDatabase.SaveAssetIfDirty(m);
            return m;
        }

        private static string Log(string what)
        {
            Debug.Log("[Riddle Gates] " + what);
            return what;
        }
    }
}
