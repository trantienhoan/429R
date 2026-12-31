using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Game.Castle.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Connected Castle (plan/game/Connected-Castle/README.md). On and Off change one asset,
    /// Assets/Resources/Connected Castle.asset: no scene, no prefab, no FSM on disk.
    /// </summary>
    public static class CastleMenu
    {
        private const string Root = "Tools/429 Game/Connected Castle/";
        private const string AssetPath = "Assets/Resources/" + CastleSettings.ResourceName + ".asset";
        private const string FramesPath = "plan/game/Connected-Castle/Frame-Times.md";

        private static CastleSettings Load() => AssetDatabase.LoadAssetAtPath<CastleSettings>(AssetPath);

        [MenuItem(Root + "On (New Runs Take The Castle)", priority = 1)]
        public static void On() => Set(CastleSettings.Play.Trial);

        [MenuItem(Root + "Off (The Adventure From Before)", priority = 2)]
        public static void Off() => Set(CastleSettings.Play.Off);

        [MenuItem(Root + "On (New Runs Take The Castle)", true)]
        private static bool OnMark()
        {
            var set = Load();
            Menu.SetChecked(Root + "On (New Runs Take The Castle)", set != null && set.play == CastleSettings.Play.Trial);
            Menu.SetChecked(Root + "Off (The Adventure From Before)", set == null || set.play == CastleSettings.Play.Off);
            return true;
        }

        private static void Set(CastleSettings.Play play)
        {
            var set = Load();
            if (set == null) { SetUp(); set = Load(); }
            set.play = play;
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssetIfDirty(set);
            Debug.Log(play == CastleSettings.Play.Trial
                ? "[Castle] On: a NEW run walks from Storage into the Bedroom. A run that has begun keeps its road. Press Play again if the game is running."
                : "[Castle] Off: new runs take the Adventure from before.");
        }

        /// <summary>Makes the settings if there are none, and fills what is empty. Numbers that are set stay.</summary>
        [MenuItem(Root + "Set Up (Fill What Is Empty)", priority = 20)]
        public static void SetUp()
        {
            var set = Load();
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<CastleSettings>();
                AssetDatabase.CreateAsset(set, AssetPath);
            }
            if (set.clover == null) set.clover = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Coins/Clover_Coin.prefab");
            if (set.hallLantern == null) set.hallLantern = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Light/Candle_Hang.prefab");
            set.doorFrame = WideFrame(set);
            const string sfx = "Assets/Audio/SFX/", scifi = "Assets/Audio/Kenney Audio/kenney_sci-fi-sounds/Audio/";
            AudioClip Clip(AudioClip now, string path) => now != null ? now : AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            set.boltSound = Clip(set.boltSound, sfx + "chest_open.wav");
            set.openSound = Clip(set.openSound, scifi + "doorOpen_001.ogg");
            set.closeSound = Clip(set.closeSound, scifi + "doorClose_001.ogg");
            set.sealSound = Clip(set.sealSound, sfx + "metal_object_hit_2.wav");
            set.knockSound = Clip(set.knockSound, sfx + "metal_hit_1.wav");
            if (set.bedroomShared.Length == 0)
                set.bedroomShared = new[]
                {
                    Piece("Bedroom_Bed_Pos", 0, 2.37f, -0.02f, 2.77f, 0f),
                    Piece("Bedroom_Shelf_Pos", 0, -3.35f, 0f, 0.9f, 0f),
                    Piece("Bedroom_Coffer_Pos", 0, -0.05f, 0f, 1.75f, 90f),
                    Piece("Bedroom_Bed_Stool_Pos", 0, 1.55f, 0f, 0.25f, 0f),
                    Piece("Bedroom_Work_Table_Pos", 0, -0.3f, 0f, -3.29f, 0f),
                    Piece("Bedroom_Work_Table_Chair_Pos", 0, 0f, 0f, -2.81f, 0f),
                };
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssetIfDirty(set);
            Debug.Log("[Castle] The settings are filled: " + AssetPath);
        }

        // The kit's door frame is 1.07 m wide inside; a castle door's opening is 1.4 m wide and higher. Its posts move out and its top moves up,
        // as thick as they were, into a mesh of its own: the model stays as it is.
        private static Mesh WideFrame(CastleSettings set)
        {
            const string from = "Assets/Models/Castle_Doors/Castle_Doors.fbx", to = "Assets/Models/Castle_Doors/Castle_Frame_Wide.asset";
            var frame = AssetDatabase.LoadAllAssetsAtPath(from).OfType<Mesh>().FirstOrDefault(m => m.name == "Frame");
            if (frame == null) { Debug.LogError("[Castle] No mesh Frame in " + from); return set.doorFrame; }
            var wide = AssetDatabase.LoadAssetAtPath<Mesh>(to);
            bool made = wide == null;
            if (made) wide = new Mesh();
            wide.Clear();
            wide.name = "Castle_Frame_Wide";
            // (The model can't be read in the game: here in the Editor it can.)
            using (var data = MeshUtility.AcquireReadOnlyMeshData(frame))
            {
                var one = data[0];
                int n = one.vertexCount;
                using var points = new Unity.Collections.NativeArray<Vector3>(n, Unity.Collections.Allocator.Temp);
                using var normals = new Unity.Collections.NativeArray<Vector3>(n, Unity.Collections.Allocator.Temp);
                using var uvs = new Unity.Collections.NativeArray<Vector2>(n, Unity.Collections.Allocator.Temp);
                one.GetVertices(points);
                one.GetNormals(normals);
                one.GetUVs(0, uvs);
                // Its inner edge comes just inside the opening's.
                float inner = points.Where(p => p.y < 1f).Min(p => Mathf.Abs(p.x)), under = points.Where(p => p.y > 1f && Mathf.Abs(p.x) > 0.1f).Min(p => p.y);
                float out_ = set.wide * 0.5f - 0.03f - inner, up = set.high - 0.03f - under;
                wide.vertices = points.Select(p => new Vector3(Mathf.Abs(p.x) < 0.1f ? p.x : p.x + Mathf.Sign(p.x) * out_, p.y < 1f ? p.y : p.y + up, p.z)).ToArray();
                wide.normals = normals.ToArray();
                wide.uv = uvs.ToArray();
                wide.subMeshCount = one.subMeshCount;
                for (int s = 0; s < one.subMeshCount; s++)
                {
                    using var ids = new Unity.Collections.NativeArray<int>(one.GetSubMesh(s).indexCount, Unity.Collections.Allocator.Temp);
                    one.GetIndices(ids, s);
                    wide.SetIndices(ids.ToArray(), one.GetSubMesh(s).topology, s);
                }
            }
            wide.RecalculateTangents();
            wide.RecalculateBounds();
            if (made) AssetDatabase.CreateAsset(wide, to);
            EditorUtility.SetDirty(wide);
            AssetDatabase.SaveAssetIfDirty(wide);
            return wide;
        }

        private static CastleSettings.Furniture Piece(string point, int which, float x, float y, float z, float turn) =>
            new() { point = point, which = which, at = new Vector3(x, y, z), turn = turn };

        [MenuItem(Root + "Show The Settings", priority = 21)]
        private static void Show()
        {
            if (Load() == null) SetUp();
            Selection.activeObject = Load();
            EditorGUIUtility.PingObject(Load());
        }

        /// <summary>In Play, on the start rooftop: the start is skipped and the run leaves for the castle now.</summary>
        [MenuItem(Root + "Play Mode/Go To The Castle Now", priority = 40)]
        public static void GoNow()
        {
            var stages = Game.GameStages.Fsm();
            if (stages == null || !CastleSettings.On)
            {
                Debug.LogWarning(stages == null ? "[Castle] Press Play first." : "[Castle] The switch is off: choose On first, then press Play.");
                return;
            }
            stages.Fsm.SetState("Clean Stage 1");
        }

        [MenuItem(Root + "Play Mode/Go To The Castle Now", true)]
        private static bool Playing() => EditorApplication.isPlaying;

        [MenuItem(Root + "Play Mode/Frame Times: Start Recording", priority = 41)]
        private static void Record() => CastleFrames.Begin(CastleRun.OnCastle ? "the Connected Castle" : "the old road");

        [MenuItem(Root + "Play Mode/Frame Times: Start Recording", true)]
        private static bool CanRecord() => EditorApplication.isPlaying && !CastleFrames.On;

        [MenuItem(Root + "Play Mode/Frame Times: Stop And Save", priority = 42)]
        private static void StopRecording()
        {
            CastleFrames.End(Path.GetFullPath(FramesPath));
            Debug.Log("[Castle] Frame times saved: " + FramesPath);
        }

        [MenuItem(Root + "Play Mode/Frame Times: Stop And Save", true)]
        private static bool CanStop() => CastleFrames.On;
    }
}
