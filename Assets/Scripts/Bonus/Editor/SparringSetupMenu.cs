using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Bonus;
using Game.VFX;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Bonus > Set Up Pumpkin Sparring (user, 2026-12-05: a sparring pumpkin man to hit, block, dodge
    /// and counter, the bonus round after the Living room). Re-runnable. It makes:
    /// - Prefabs/Bonus/Sparring/Pumpkin_Man: three Pumpkin_On_Tree pumpkins stacked like a snowman (no arms, no hat), two
    ///   smaller ones as its shoulders (user, 2026-12-05 evening), two boxing gloves floating as its hands (user,
    ///   2026-12-07: "real boxing gloves like the one of Player has, but orange and does not have anti pumpkin symbol"):
    ///   the player's glove meshes (his left hand Glove_L), on Pumpkin_Man_Boxing_Glove_Mat (Glove_Boxing.mat with
    ///   M_Textures/Gloves/Glove_Pumpkin_Man.png, made by Exports/Sparring/make_glove_texture.py, hue 27; emission on: they
    ///   glow as a punch winds up), hit as a ball as big as the pumpkin gloves were; and its faces on the head, one showing at a time (user:
    ///   "a few more expressions"): the drawings in Models/Bonus/Sparring/Pumpkin_Man_Faces.json (made by
    ///   Exports/Sparring/make_faces.py: Fight and Taunt from the user's pumpkin_bleh, Hurt from pumpkin_get_hit, Tired,
    ///   Crazy, Scared and Dizzy drawn in their style) wrapped onto its skin: Faces/Pumpkin_Man_Face_*. Ink on the
    ///   pumpkin's own material, the tongue on Pumpkin_Man_Tongue_Mat, lit eyes on Pumpkin_Man_Face_Glow_Mat. Its parts,
    ///   sizes and guard spots (clear of the shoulders) are made again on every run; its other Pumpkin Boxer numbers stay
    ///   as tuned, and only empty links (effects, sounds) are filled.
    /// - Prefabs/Bonus/Sparring/Sparring_Round: the round (its numbers kept; empty links filled, the man linked again).
    /// - The scene (the user saves it): GAMESTAGES "Bonus Round LR", between "Green Path Arrive - Living Room" and
    ///   "Pumpkin_7", plays Sparring_Round at --LivingRoom--Sparring-- (made here, where the other bonus stages are) when
    ///   it was earned in "Enemy2 - Wait" (Watch Bonus Round added there: every enemy killed before the seed is taken).
    /// "Pumpkin Sparring Off" takes the scene part out again (the prefabs stay).
    /// "Pumpkin Man Boxing Gloves" only puts the boxing gloves on the man (nothing else changes); "Pumpkin Man Level Styles"
    /// writes the EASY, HARD and EXPERT numbers from the code (Pumpkin Boxer's Easy/Hard/Devil Style) into the prefab:
    /// run it after the code's numbers change (the prefab keeps what it was saved with).
    /// Pumpkin_Man_Glove_Mat stays: the ring ropes use it.
    /// </summary>
    public static class SparringSetupMenu
    {
        private const string Log = "[Pumpkin Sparring]";
        private const string PrefabFolder = "Assets/Prefabs/Bonus/Sparring";
        private const string ManPath = PrefabFolder + "/Pumpkin_Man.prefab";
        private const string RoundPath = PrefabFolder + "/Sparring_Round.prefab";
        private const string FaceFolder = "Assets/Models/Bonus/Sparring";
        private const string FacesPath = FaceFolder + "/Pumpkin_Man_Faces.json";
        private const string FaceMeshFolder = FaceFolder + "/Faces";
        private const string OldFacePath = FaceFolder + "/Pumpkin_Man_Face.asset";
        private const string MaterialFolder = "Assets/Materials/Sparring";
        private const string GloveMatPath = MaterialFolder + "/Pumpkin_Man_Glove_Mat.mat";
        private const string BoxingGloveMatPath = MaterialFolder + "/Pumpkin_Man_Boxing_Glove_Mat.mat";
        private const string BoxingGloveTexPath = "Assets/M_Textures/Gloves/Glove_Pumpkin_Man.png";
        private const string PlayerGloveMatPath = "Assets/Data/Gloves/Glove_Boxing.mat";
        private const string PlayerGloveLPath = "Assets/Prefabs/Player/Gloves/Glove_Boxing_L.prefab";
        private const string PlayerGloveRPath = "Assets/Prefabs/Player/Gloves/Glove_Boxing_R.prefab";
        private const string TongueMatPath = MaterialFolder + "/Pumpkin_Man_Tongue_Mat.mat";
        private const string FaceGlowMatPath = MaterialFolder + "/Pumpkin_Man_Face_Glow_Mat.mat";
        private const string PumpkinPath = "Assets/Prefabs/Items/Breakable/Pumpkin_On_Tree.prefab";
        private const string DrawingPath = "Assets/Models/Bedroom_Stuffs/pumpkin_bleh.fbx";
        private const string BonusRoundPath = "Assets/Prefabs/Bases/Bonus_Round.prefab";
        private const string Sfx = "Assets/Audio/SFX/";

        private const string StagesFsm = "GAMESTAGES";
        private const string StageName = "--LivingRoom--Sparring--";
        private const string BedroomStageName = "--Bedroom--MiniGame--";
        private const string BonusStateName = "Bonus Round LR";
        private const string AfterState = "Green Path Arrive - Living Room";
        private const string NextState = "Pumpkin_7";
        private const string WaveState = "Enemy2 - Wait";

        // The snowman: bottom, middle, head (times the pumpkin), each sunk into the one below by this share of that one's
        // height, turned so their ribs don't line up; the gloves.
        private static readonly float[] Sizes = { 1.12f, 0.92f, 0.75f };
        private static readonly float[] Turns = { 0f, 37f, 0f };
        private static readonly string[] StackNames = { "Bottom", "Middle", "Head" };
        private const float Sink = 0.16f;
        private const float GloveSize = 0.4f;

        // The shoulders: their size (times the pumpkin), out from its middle by the head's radius and this share of their
        // own, their middles this far under the head's pivot and back (metres at size 1), tipped out and turned (degrees).
        private const float ShoulderSize = 0.5f;
        private const float ShoulderOut = 0.6f;
        private const float ShoulderBelowHead = 0.07f;
        private const float ShoulderBack = 0.03f;
        private const float ShoulderTip = 22f;
        private const float ShoulderTurn = 30f;

        // Jiggle (squash, tilt degrees): the head, the body pumpkins, the shoulders, the gloves.
        private static readonly Vector2 HeadJiggle = new(0.22f, 6f);
        private static readonly Vector2 BodyJiggle = new(0.16f, 4f);
        private static readonly Vector2 ShoulderJiggle = new(0.2f, 7f);
        private static readonly Vector2 GloveJiggle = new(0.28f, 10f);

        // The faces: the drawings' frame (pumpkin_bleh's outline box) fitted to this share of the head's front; the ink
        // this far out of the skin, the tongue and the lit parts a little less (under the ink's edges): metres at the
        // pumpkin's size.
        private const float FaceFit = 0.85f;
        private const float FaceOut = 0.006f;
        private const float FillOut = 0.0035f;
        // Edges longer than this (drawing units) are split first, so the flat triangles follow the skin's round.
        private const float FaceEdge = 0.04f;
        // The ink's spot on the pumpkin's texture (where the user's drawings have it), if pumpkin_bleh can't be read.
        private static readonly Vector2 InkSpot = new(0.3945f, 0.2435f);
        // The tongue's and the lit eyes' colours, and how much each lights itself (the skin: 0.13).
        private static readonly Color TongueColour = new(0.86f, 0.3f, 0.36f, 1f);
        private static readonly Color FaceGlowColour = new(1f, 0.72f, 0.2f, 1f);
        private const float TongueGlow = 0.13f;
        private const float TongueSmoothness = 0.35f;

        [MenuItem("Tools/429 Game/Bonus/Set Up Pumpkin Sparring")]
        public static void SetUp()
        {
            if (EditorApplication.isPlaying) { Debug.LogError($"{Log} Stop play mode first; nothing changed."); return; }
            var pumpkin = AssetDatabase.LoadAssetAtPath<GameObject>(PumpkinPath);
            var filter = pumpkin != null ? pumpkin.GetComponentInChildren<MeshFilter>(true) : null;
            var look = filter != null ? filter.GetComponent<MeshRenderer>() : null;
            var shape = filter != null ? filter.GetComponent<MeshCollider>() : null;
            if (filter == null || filter.sharedMesh == null || look == null || look.sharedMaterial == null)
            {
                Debug.LogError($"{Log} No pumpkin mesh and material on {PumpkinPath}; nothing changed.");
                return;
            }
            var log = new List<string>();
            MakeFolder(PrefabFolder);
            MakeFolder(FaceFolder);
            MakeFolder(MaterialFolder);
            // (Kept for the ring ropes; the man's hands are boxing gloves.)
            var glove = GloveMaterial(look.sharedMaterial, log);
            var boxing = BoxingGloves(log);
            var tongue = PlainMaterial(look.sharedMaterial, TongueMatPath, TongueColour, TongueGlow, TongueSmoothness, log);
            var faceGlow = PlainMaterial(look.sharedMaterial, FaceGlowMatPath, FaceGlowColour, 1f, 0f, log);
            var faces = Faces(filter.sharedMesh, look.sharedMaterial, tongue, faceGlow, log);
            var man = MakeMan(filter.sharedMesh, look.sharedMaterial, shape != null ? shape.sharedMesh : null, glove, boxing, faces, log);
            // The first, single face (before 2026-12-05 evening): only the man used it.
            if (man != null && faces.Count > 0 && AssetDatabase.LoadAssetAtPath<Mesh>(OldFacePath) != null)
            {
                AssetDatabase.DeleteAsset(OldFacePath);
                log.Add("the old single face (Pumpkin_Man_Face) deleted");
            }
            var round = MakeRound(man, log);
            AssetDatabase.SaveAssets();
            if (round != null) log.AddRange(Hook(round));
            Debug.Log($"{Log} Set up:\n- " + string.Join("\n- ", log));
        }

        [MenuItem("Tools/429 Game/Bonus/Set Up Pumpkin Sparring", true)]
        private static bool CanSetUp() => !EditorApplication.isPlaying;

        [MenuItem("Tools/429 Game/Bonus/Pumpkin Sparring Off")]
        public static void Off()
        {
            if (EditorApplication.isPlaying) { Debug.LogError($"{Log} Stop play mode first; nothing changed."); return; }
            var gs = FindStages();
            if (gs == null) return;
            var f = gs.Fsm;
            Undo.RecordObject(gs, "Pumpkin Sparring Off");
            var changes = new List<string>();
            var state = f.GetState(BonusStateName);
            if (state != null)
            {
                var next = state.Transitions.FirstOrDefault()?.ToState ?? NextState;
                foreach (var other in f.States)
                {
                    foreach (var t in other.Transitions)
                    {
                        if (t.ToState != BonusStateName) continue;
                        t.ToState = next;
                        changes.Add($"'{other.Name}' -> '{next}'");
                    }
                }
                f.States = f.States.Where(s => s != state).ToArray();
                changes.Add($"'{BonusStateName}' deleted");
            }
            var wave = Loaded(f, WaveState);
            if (wave != null && wave.Actions.Any(a => a is WatchBonusRound))
            {
                wave.Actions = wave.Actions.Where(a => !(a is WatchBonusRound)).ToArray();
                wave.SaveActions();
                changes.Add($"'{WaveState}': Watch Bonus Round taken out");
            }
            var stage = gs.transform.Find(StageName);
            if (stage != null)
            {
                Undo.DestroyObjectImmediate(stage.gameObject);
                changes.Add($"{StageName} deleted");
            }
            if (changes.Count == 0)
            {
                Debug.Log($"{Log} Already off (the prefabs stay).", gs);
                return;
            }
            EditorUtility.SetDirty(gs);
            EditorSceneManager.MarkSceneDirty(gs.gameObject.scene);
            Debug.Log($"{Log} Off: {string.Join("; ", changes)} (the prefabs stay). SAVE THE SCENE.", gs);
        }

        [MenuItem("Tools/429 Game/Bonus/Pumpkin Sparring Off", true)]
        private static bool CanTurnOff() => !EditorApplication.isPlaying;

        [MenuItem("Tools/429 Game/Bonus/Pumpkin Man Boxing Gloves")]
        public static void PutOnBoxingGloves()
        {
            if (EditorApplication.isPlaying) { Debug.LogError($"{Log} Stop play mode first; nothing changed."); return; }
            var log = new List<string>();
            var pumpkin = AssetDatabase.LoadAssetAtPath<GameObject>(PumpkinPath);
            var filter = pumpkin != null ? pumpkin.GetComponentInChildren<MeshFilter>(true) : null;
            var boxing = BoxingGloves(log);
            if (filter == null || filter.sharedMesh == null || boxing == null || AssetDatabase.LoadAssetAtPath<GameObject>(ManPath) == null)
            {
                Debug.LogError($"{Log} Boxing gloves: no pumpkin mesh, glove parts or {ManPath}; nothing changed.\n- " + string.Join("\n- ", log));
                return;
            }
            var pb = filter.sharedMesh.bounds;
            float gloveR = Mathf.Max(pb.extents.x, pb.extents.z) * GloveSize;
            var root = PrefabUtility.LoadPrefabContents(ManPath);
            try
            {
                foreach (var name in new[] { "Glove_L", "Glove_R" })
                {
                    var jiggle = root.transform.Find(name + "/Jiggle");
                    if (jiggle == null)
                    {
                        Debug.LogError($"{Log} Boxing gloves: no {name}/Jiggle on the man (run Set Up Pumpkin Sparring); nothing changed.");
                        return;
                    }
                    var old = jiggle.Find("Model");
                    if (old != null) Object.DestroyImmediate(old.gameObject);
                    BoxingGlove(jiggle, name == "Glove_L" ? boxing.left : boxing.right, boxing.material, gloveR);
                }
                PrefabUtility.SaveAsPrefabAsset(root, ManPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            AssetDatabase.SaveAssets();
            log.Add($"Pumpkin_Man: boxing gloves on (his left hand Glove_L), each {gloveR * 2f:0.###} m long, hit as a ball of {gloveR:0.####} m");
            Debug.Log($"{Log} Boxing gloves:\n- " + string.Join("\n- ", log));
        }

        [MenuItem("Tools/429 Game/Bonus/Pumpkin Man Boxing Gloves", true)]
        private static bool CanPutOnBoxingGloves() => !EditorApplication.isPlaying && !EditorApplication.isCompiling;

        [MenuItem("Tools/429 Game/Bonus/Pumpkin Man Level Styles")]
        public static void WriteLevelStyles()
        {
            if (EditorApplication.isPlaying) { Debug.LogError($"{Log} Stop play mode first; nothing changed."); return; }
            if (AssetDatabase.LoadAssetAtPath<GameObject>(ManPath) == null) { Debug.LogError($"{Log} No {ManPath}; nothing changed."); return; }
            var root = PrefabUtility.LoadPrefabContents(ManPath);
            try
            {
                var boxer = root.GetComponent<PumpkinBoxer>();
                if (boxer == null) { Debug.LogError($"{Log} No Pumpkin Boxer on {ManPath}; nothing changed."); return; }
                boxer.WriteLevelStylesFromCode();
                PrefabUtility.SaveAsPrefabAsset(root, ManPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            Debug.Log($"{Log} Level styles EASY, HARD, EXPERT written from the code into Pumpkin_Man (gate 2 and the Living room bonus use it).");
        }

        [MenuItem("Tools/429 Game/Bonus/Pumpkin Man Level Styles", true)]
        private static bool CanWriteLevelStyles() => !EditorApplication.isPlaying && !EditorApplication.isCompiling;

        // ---------- The boxing gloves ----------

        private class BoxingGloveParts
        {
            public Mesh left, right;
            public Material material;
        }

        // The player's boxing glove meshes (from their glove prefabs: only the meshes) and the man's own orange material,
        // or null (logged) when a part is missing.
        private static BoxingGloveParts BoxingGloves(List<string> log)
        {
            Mesh MeshOf(string path)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var f = prefab != null ? prefab.GetComponentInChildren<MeshFilter>(true) : null;
                return f != null ? f.sharedMesh : null;
            }
            var parts = new BoxingGloveParts { left = MeshOf(PlayerGloveLPath), right = MeshOf(PlayerGloveRPath), material = BoxingGloveMaterial(log) };
            if (parts.left == null || parts.right == null || parts.material == null)
            {
                log.Add($"NO boxing gloves: a mesh ({PlayerGloveLPath}, {PlayerGloveRPath}) or the material is missing");
                return null;
            }
            return parts;
        }

        // The player's glove material (glossy leather) with the orange, symbol-free texture, its emission on (near black,
        // not 0, so builds keep it): the man lights each glove up as its punch winds up. Made once; after that it's kept as
        // tuned (only its emission is switched on again).
        private static Material BoxingGloveMaterial(List<string> log)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(BoxingGloveMatPath);
            bool fresh = mat == null;
            if (fresh)
            {
                var from = AssetDatabase.LoadAssetAtPath<Material>(PlayerGloveMatPath);
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(BoxingGloveTexPath);
                if (from == null || tex == null)
                {
                    log.Add($"NO {Path.GetFileName(BoxingGloveMatPath)}: {PlayerGloveMatPath} or {BoxingGloveTexPath} is missing");
                    return null;
                }
                mat = new Material(from) { name = Path.GetFileNameWithoutExtension(BoxingGloveMatPath) };
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
                if (mat.HasProperty("_EmissionMap")) mat.SetTexture("_EmissionMap", null);
                mat.SetColor("_EmissionColor", new Color(0.004f, 0.002f, 0f, 1f));
                AssetDatabase.CreateAsset(mat, BoxingGloveMatPath);
            }
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(mat);
            log.Add(fresh ? "Pumpkin_Man_Boxing_Glove_Mat made (the player's glove material, orange texture, emission on)" : "Pumpkin_Man_Boxing_Glove_Mat kept");
            return mat;
        }

        // A boxing glove as a glove's look under its Jiggle: unturned (Pumpkin Boxer turns the glove), its middle on the
        // glove point, as long (knuckles to cuff) as the pumpkin glove was wide (2 x Glove R), so Pumpkin Boxer's glove ball
        // (the first renderer's width at Awake) stays the same; hit as that ball (a sphere: Pumpkin Boxer treats its
        // gloves as balls, and a sphere needs no mesh cooking).
        private static Transform BoxingGlove(Transform jiggle, Mesh mesh, Material mat, float gloveR)
        {
            var b = mesh.bounds;
            float s = 2f * gloveR / Mathf.Max(0.001f, b.size.z);
            var t = Child(jiggle, "Model", -b.center * s);
            t.localScale = Vector3.one * s;
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = mat;
            var ball = t.gameObject.AddComponent<SphereCollider>();
            ball.center = b.center;
            ball.radius = b.extents.z;
            return t;
        }

        // ---------- The glove material ----------

        // The pumpkin's material without its glow map, its emission on (near black, not 0, so builds keep it): the man
        // lights each glove up as its punch winds up.
        private static Material GloveMaterial(Material pumpkin, List<string> log)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(GloveMatPath);
            bool fresh = mat == null;
            if (fresh)
            {
                mat = new Material(pumpkin) { name = "Pumpkin_Man_Glove_Mat" };
                if (mat.HasProperty("_EmissionMap")) mat.SetTexture("_EmissionMap", null);
                mat.SetColor("_EmissionColor", new Color(0.004f, 0.002f, 0f, 1f));
                AssetDatabase.CreateAsset(mat, GloveMatPath);
            }
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(mat);
            log.Add(fresh ? "Pumpkin_Man_Glove_Mat made (the pumpkin's, glow map off, emission on)" : "Pumpkin_Man_Glove_Mat kept");
            return mat;
        }

        // The pumpkin's material in one colour (its maps off), lighting itself this much: the tongue (as the skin does)
        // and the lit eyes (fully: they shine in the dark). Made once; after that its colours stay as tuned.
        private static Material PlainMaterial(Material pumpkin, string path, Color colour, float glow, float smoothness, List<string> log)
        {
            string name = Path.GetFileNameWithoutExtension(path);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null)
            {
                log.Add(name + " kept");
                return mat;
            }
            mat = new Material(pumpkin) { name = name };
            foreach (var map in new[] { "_BaseMap", "_MainTex", "_EmissionMap", "_BumpMap", "_MetallicGlossMap" })
                if (mat.HasProperty(map)) mat.SetTexture(map, null);
            mat.DisableKeyword("_NORMALMAP");
            mat.DisableKeyword("_METALLICSPECGLOSSMAP");
            mat.SetColor("_BaseColor", colour);
            mat.SetColor("_Color", colour);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetColor("_EmissionColor", new Color(colour.r * glow, colour.g * glow, colour.b * glow, 1f));
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            AssetDatabase.CreateAsset(mat, path);
            log.Add($"{name} made (the pumpkin's in one colour, lighting itself x{glow})");
            return mat;
        }

        // ---------- The faces ----------

        [System.Serializable]
        private class FaceLayer
        {
            public float[] points;
            public int[] triangles;
        }

        [System.Serializable]
        private class FaceDrawing
        {
            public string name;
            public FaceLayer ink;
            public FaceLayer fill;
            public FaceLayer glow;
        }

        [System.Serializable]
        private class FaceSheet
        {
            public float[] frame;
            public FaceDrawing[] faces;
        }

        // A face made: its mesh (a part for each of its layers) and those parts' materials.
        private class MadeFace
        {
            public Mesh mesh;
            public Material[] materials;
        }

        // The drawings (Pumpkin_Man_Faces.json, x to the right and y up as seen from the front) laid onto the pumpkin's
        // skin, a mesh each: the frame fitted to the head's front, every point straight back onto the mesh (or its round,
        // past the edge) and a little out along the skin; the ink on the pumpkin's own material at its ink spot, the
        // tongue and the lit eyes on their own.
        private static Dictionary<string, MadeFace> Faces(Mesh pumpkin, Material ink, Material tongue, Material glow, List<string> log)
        {
            var made = new Dictionary<string, MadeFace>();
            var text = AssetDatabase.LoadAssetAtPath<TextAsset>(FacesPath);
            var sheet = text != null ? JsonUtility.FromJson<FaceSheet>(text.text) : null;
            if (sheet == null || sheet.faces == null || sheet.frame == null || sheet.frame.Length < 4)
            {
                log.Add($"NO faces made: {FacesPath} is missing or can't be read (run Exports/Sparring/make_faces.py)");
                return made;
            }
            MakeFolder(FaceMeshFolder);
            var drawing = AssetDatabase.LoadAllAssetsAtPath(DrawingPath).OfType<Mesh>().FirstOrDefault();
            var inkUv = InkSpot;
            if (drawing != null && drawing.uv.Length > 0)
            {
                var sum = Vector2.zero;
                foreach (var p in drawing.uv) sum += p;
                inkUv = sum / drawing.uv.Length;
            }

            var pb = pumpkin.bounds;
            var pv = pumpkin.vertices;
            var pn = pumpkin.normals;
            var pt = pumpkin.triangles;
            bool canHit = pv.Length > 0 && pt.Length > 0;
            var frame = sheet.frame;
            var counts = new List<string>();
            int onSkin = 0, onRound = 0;
            foreach (var d in sheet.faces)
            {
                if (d == null || string.IsNullOrEmpty(d.name)) continue;
                var points = new List<Vector3>();
                var normals = new List<Vector3>();
                var parts = new List<List<int>>();
                var materials = new List<Material>();
                foreach (var (layer, mat, outward) in new[] { (d.ink, ink, FaceOut), (d.fill, tongue, FillOut), (d.glow, glow, FillOut) })
                {
                    if (layer == null || layer.points == null || layer.triangles == null || layer.triangles.Length < 3) continue;
                    var flat = new List<Vector2>(layer.points.Length / 2);
                    for (int i = 0; i + 1 < layer.points.Length; i += 2) flat.Add(new Vector2(layer.points[i], layer.points[i + 1]));
                    var tris = new List<int>(layer.triangles);
                    Split(flat, tris, FaceEdge);
                    int first = points.Count;
                    foreach (var p in flat)
                    {
                        float u = (p.x - frame[0]) / Mathf.Max(0.0001f, frame[2]);
                        float w = (p.y - frame[1]) / Mathf.Max(0.0001f, frame[3]);
                        // Seen from the man's front (+Z) its right is -x: so the drawing reads the right way round.
                        var at = new Vector2(pb.center.x - u * FaceFit * pb.extents.x, pb.center.y + w * FaceFit * pb.extents.y);
                        Vector3 point, normal;
                        if (canHit && Hit(pv, pn, pt, at, pb, out point, out normal)) onSkin++;
                        else
                        {
                            Round(at, pb, out point, out normal);
                            onRound++;
                        }
                        points.Add(point + normal * outward);
                        normals.Add(normal);
                    }
                    var part = new List<int>(tris.Count);
                    for (int k = 0; k + 2 < tris.Count; k += 3)
                    {
                        int a = first + tris[k], b = first + tris[k + 1], c = first + tris[k + 2];
                        // Each triangle turned to face out of the skin.
                        var skin = normals[a] + normals[b] + normals[c];
                        if (Vector3.Dot(Vector3.Cross(points[b] - points[a], points[c] - points[a]), skin) < 0f) (b, c) = (c, b);
                        part.Add(a);
                        part.Add(b);
                        part.Add(c);
                    }
                    parts.Add(part);
                    materials.Add(mat);
                }
                if (parts.Count == 0) continue;

                string path = $"{FaceMeshFolder}/Pumpkin_Man_Face_{d.name}.asset";
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                bool fresh = mesh == null;
                if (fresh) mesh = new Mesh();
                mesh.Clear();
                mesh.name = "Pumpkin_Man_Face_" + d.name;
                mesh.indexFormat = points.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                mesh.SetVertices(points);
                mesh.SetNormals(normals);
                mesh.SetUVs(0, Enumerable.Repeat(inkUv, points.Count).ToList());
                mesh.subMeshCount = parts.Count;
                for (int i = 0; i < parts.Count; i++) mesh.SetTriangles(parts[i], i);
                mesh.RecalculateBounds();
                if (fresh) AssetDatabase.CreateAsset(mesh, path);
                else EditorUtility.SetDirty(mesh);
                made[d.name] = new MadeFace { mesh = mesh, materials = materials.ToArray() };
                counts.Add($"{d.name} {parts.Sum(x => x.Count) / 3}");
            }
            log.Add($"Faces: {made.Count} (triangles: {string.Join(", ", counts)}), {onSkin + onRound} points ({onRound} past the " +
                    $"skin's edge), ink at uv {inkUv.x:0.####}/{inkUv.y:0.####}" + (canHit ? "" : " (the pumpkin mesh can't be read: laid on its round)"));
            return made;
        }

        // Splits every edge longer than `longest` at its middle (both triangles on it at the one new point: no cracks),
        // until none is: laid onto the round skin, a long flat triangle would sink into it in the middle.
        private static void Split(List<Vector2> p, List<int> t, float longest)
        {
            float most = longest * longest;
            for (int pass = 0; pass < 10; pass++)
            {
                var middles = new Dictionary<long, int>();
                int Middle(int a, int b)
                {
                    if ((p[a] - p[b]).sqrMagnitude <= most) return -1;
                    long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                    if (middles.TryGetValue(key, out int m)) return m;
                    m = p.Count;
                    p.Add((p[a] + p[b]) * 0.5f);
                    middles[key] = m;
                    return m;
                }
                var next = new List<int>(t.Count * 2);
                void Add(int a, int b, int c)
                {
                    next.Add(a);
                    next.Add(b);
                    next.Add(c);
                }
                for (int k = 0; k + 2 < t.Count; k += 3)
                {
                    int a = t[k], b = t[k + 1], c = t[k + 2];
                    int ab = Middle(a, b), bc = Middle(b, c), ca = Middle(c, a);
                    // Each new triangle turned the same way as the one it came from.
                    if (ab < 0 && bc < 0 && ca < 0) Add(a, b, c);
                    else if (ab >= 0 && bc >= 0 && ca >= 0)
                    {
                        Add(a, ab, ca);
                        Add(ab, b, bc);
                        Add(ca, bc, c);
                        Add(ab, bc, ca);
                    }
                    else if (ab >= 0 && bc >= 0)
                    {
                        Add(ab, b, bc);
                        Add(a, ab, bc);
                        Add(a, bc, c);
                    }
                    else if (bc >= 0 && ca >= 0)
                    {
                        Add(ca, bc, c);
                        Add(a, b, bc);
                        Add(a, bc, ca);
                    }
                    else if (ca >= 0 && ab >= 0)
                    {
                        Add(a, ab, ca);
                        Add(ab, b, c);
                        Add(ab, c, ca);
                    }
                    else if (ab >= 0)
                    {
                        Add(a, ab, c);
                        Add(ab, b, c);
                    }
                    else if (bc >= 0)
                    {
                        Add(a, b, bc);
                        Add(a, bc, c);
                    }
                    else
                    {
                        Add(a, b, ca);
                        Add(ca, b, c);
                    }
                }
                bool done = next.Count == t.Count;
                t.Clear();
                t.AddRange(next);
                if (done) return;
            }
        }

        // Straight back (-Z) from in front of the pumpkin onto its mesh: the first point hit and the skin's normal there
        // (out of the front).
        private static bool Hit(Vector3[] v, Vector3[] n, int[] t, Vector2 at, Bounds b, out Vector3 point, out Vector3 normal)
        {
            var o = new Vector3(at.x, at.y, b.max.z + 1f);
            var d = Vector3.back;
            float best = float.MaxValue;
            point = normal = Vector3.zero;
            bool smooth = n.Length == v.Length;
            for (int k = 0; k < t.Length; k += 3)
            {
                var a = v[t[k]];
                var e1 = v[t[k + 1]] - a;
                var e2 = v[t[k + 2]] - a;
                var side = Vector3.Cross(d, e2);
                float det = Vector3.Dot(e1, side);
                if (Mathf.Abs(det) < 1e-10f) continue;
                float inv = 1f / det;
                var from = o - a;
                float bu = Vector3.Dot(from, side) * inv;
                if (bu < 0f || bu > 1f) continue;
                var q = Vector3.Cross(from, e1);
                float bv = Vector3.Dot(d, q) * inv;
                if (bv < 0f || bu + bv > 1f) continue;
                float far = Vector3.Dot(e2, q) * inv;
                if (far <= 0f || far >= best) continue;
                best = far;
                point = o + d * far;
                normal = smooth ? n[t[k]] * (1f - bu - bv) + n[t[k + 1]] * bu + n[t[k + 2]] * bv : Vector3.Cross(e1, e2);
            }
            if (best == float.MaxValue) return false;
            normal = normal.sqrMagnitude > 1e-12f ? normal.normalized : Vector3.forward;
            if (normal.z < 0f) normal = -normal;
            return true;
        }

        // The pumpkin's round (an ellipsoid in its bounds), for points past its mesh's edge.
        private static void Round(Vector2 at, Bounds b, out Vector3 point, out Vector3 normal)
        {
            var c = b.center;
            var r = b.extents;
            float x = (at.x - c.x) / r.x, y = (at.y - c.y) / r.y;
            float z = Mathf.Sqrt(Mathf.Max(0f, 1f - x * x - y * y));
            point = new Vector3(at.x, at.y, c.z + z * r.z);
            normal = new Vector3(x / r.x, y / r.y, z / r.z).normalized;
        }

        // ---------- The pumpkin man ----------

        private static PumpkinBoxer MakeMan(Mesh pumpkin, Material look, Mesh shape, Material glove, BoxingGloveParts boxing,
            Dictionary<string, MadeFace> faces, List<string> log)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(ManPath) == null)
            {
                var empty = new GameObject("Pumpkin_Man");
                PrefabUtility.SaveAsPrefabAsset(empty, ManPath);
                Object.DestroyImmediate(empty);
                log.Add("Pumpkin_Man made");
            }
            var root = PrefabUtility.LoadPrefabContents(ManPath);
            try
            {
                root.name = "Pumpkin_Man";
                // The parts are made again on every run; the root and its Pumpkin Boxer stay (its tuned numbers with it).
                for (int i = root.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
                // One moving body for all its pumpkins (pushed by nothing; a knock-down gives each its own for a while).
                var body = root.GetComponent<Rigidbody>();
                if (body == null) body = root.AddComponent<Rigidbody>();
                body.isKinematic = true;
                body.useGravity = false;
                var boxer = root.GetComponent<PumpkinBoxer>();
                if (boxer == null) boxer = root.AddComponent<PumpkinBoxer>();
                var so = new SerializedObject(boxer);
                float lean = so.FindProperty("lean").floatValue;

                var pb = pumpkin.bounds;
                float up = -pb.min.y;
                float height = pb.size.y;
                float roundness = Mathf.Max(pb.extents.x, pb.extents.z);
                var stackBody = Child(root.transform, "Body", Vector3.zero);
                var stack = new Transform[3];
                var middles = new float[3];
                Transform headJiggle = null, headModel = null;
                float y = 0f;
                for (int i = 0; i < 3; i++)
                {
                    float s = Sizes[i];
                    var pivot = Child(stackBody, StackNames[i], new Vector3(0f, y, 0f));
                    var jiggle = Child(pivot, "Jiggle", Vector3.zero);
                    SetJiggle(jiggle.gameObject.AddComponent<Jiggle>(), i == 2 ? HeadJiggle : BodyJiggle);
                    var model = Model(jiggle, pumpkin, look, shape, s, Turns[i], up);
                    stack[i] = pivot;
                    middles[i] = y + (pb.center.y - pb.min.y) * s;
                    if (i == 2)
                    {
                        headJiggle = jiggle;
                        headModel = model;
                    }
                    y += height * s * (1f - Sink);
                }
                float headMiddle = middles[2];

                // Its faces on the head's skin (they squash and wobble with it), one showing at a time: the man picks.
                var kinds = (PumpkinBoxer.Face[])System.Enum.GetValues(typeof(PumpkinBoxer.Face));
                var faceObjects = new GameObject[kinds.Length];
                if (faces.Count > 0)
                {
                    var holder = Child(headJiggle, "Faces", headModel.localPosition);
                    holder.localRotation = headModel.localRotation;
                    holder.localScale = headModel.localScale;
                    foreach (var kind in kinds)
                    {
                        if (!faces.TryGetValue(kind.ToString(), out var made)) continue;
                        var o = Child(holder, "Face_" + kind, Vector3.zero);
                        o.gameObject.AddComponent<MeshFilter>().sharedMesh = made.mesh;
                        var faceLook = o.gameObject.AddComponent<MeshRenderer>();
                        faceLook.sharedMaterials = made.materials;
                        faceLook.shadowCastingMode = ShadowCastingMode.Off;
                        faceLook.receiveShadows = false;
                        o.gameObject.SetActive(kind == PumpkinBoxer.Face.Fight);
                        faceObjects[(int)kind] = o.gameObject;
                    }
                }
                var facePoint = Child(stack[2], "FacePoint", new Vector3(0f, headMiddle - stack[2].localPosition.y, 0f));

                // Its shoulders: on the middle pumpkin's top by the head, a little back, tipped out, each turned so the
                // ribs don't line up; centred on their points (they roll with the gloves and shrug).
                float headR = roundness * Sizes[2];
                float gloveR = roundness * GloveSize;
                float shoulderR = roundness * ShoulderSize;
                float shoulderH = pb.extents.y * ShoulderSize;
                var shoulders = new Transform[2];
                for (int k = 0; k < 2; k++)
                {
                    float side = k == 0 ? -1f : 1f;
                    var s = Child(stackBody, k == 0 ? "Shoulder_L" : "Shoulder_R",
                        new Vector3(side * (headR + ShoulderOut * shoulderR), stack[2].localPosition.y - ShoulderBelowHead, -ShoulderBack));
                    s.localRotation = Quaternion.Euler(0f, 0f, -side * ShoulderTip) * Quaternion.Euler(0f, side * ShoulderTurn, 0f);
                    var jiggle = Child(s, "Jiggle", Vector3.zero);
                    SetJiggle(jiggle.gameObject.AddComponent<Jiggle>(), ShoulderJiggle);
                    var model = Model(jiggle, pumpkin, look, shape, ShoulderSize, 0f, up);
                    model.localPosition = -pb.center * ShoulderSize;
                    shoulders[k] = s;
                }

                // Its guard spots (from its head's middle), from the sizes: up at its cheeks (in front of its shoulders),
                // hanging past its shoulders, out wide, and in front of its belly (the middle pumpkin; it leans in, so its
                // belly is a little behind its head).
                var high = new Vector3(headR + 0.8f * gloveR, -0.04f, 0.13f);
                var rest = new Vector3(headR + 1.9f * gloveR, -0.47f, 0.05f);
                var open = new Vector3(headR + 2.6f * gloveR, -0.47f, 0f);
                float below = headMiddle - middles[1];
                const float bellyX = 0.17f;
                float across = Mathf.Clamp01(bellyX / (pb.extents.x * Sizes[1]));
                float bellyFront = pb.extents.z * Sizes[1] * Mathf.Sqrt(1f - across * across);
                var low = new Vector3(bellyX, -below, bellyFront + 0.9f * gloveR - below * Mathf.Sin(lean * Mathf.Deg2Rad));
                // How far each spot's glove is from its shoulder as the man leans in (cm; the shoulder as a round pumpkin,
                // its tip left out): for the log.
                var leaned = Quaternion.Euler(lean, 0f, 0f);
                var headAt = leaned * new Vector3(0f, headMiddle, 0f);
                var shoulderAt = leaned * shoulders[1].localPosition;
                float Gap(Vector3 spot)
                {
                    var d = headAt + spot - shoulderAt;
                    d.y *= shoulderR / Mathf.Max(0.001f, shoulderH);
                    return (d.magnitude - shoulderR - gloveR) * 100f;
                }

                var gloves = new Transform[2];
                for (int k = 0; k < 2; k++)
                {
                    float side = k == 0 ? -1f : 1f;
                    var g = Child(root.transform, k == 0 ? "Glove_L" : "Glove_R", new Vector3(rest.x * side, headMiddle + rest.y, rest.z));
                    var jiggle = Child(g, "Jiggle", Vector3.zero);
                    SetJiggle(jiggle.gameObject.AddComponent<Jiggle>(), GloveJiggle);
                    // Centred on its glove point (it turns round its middle): a boxing glove (a pumpkin without the parts).
                    if (boxing != null) BoxingGlove(jiggle, k == 0 ? boxing.left : boxing.right, boxing.material, gloveR);
                    else
                    {
                        var model = Model(jiggle, pumpkin, glove, shape, GloveSize, 0f, up);
                        model.localPosition = -pb.center * GloveSize;
                    }
                    gloves[k] = g;
                }

                so.FindProperty("body").objectReferenceValue = stackBody;
                so.FindProperty("bottom").objectReferenceValue = stack[0];
                so.FindProperty("middle").objectReferenceValue = stack[1];
                so.FindProperty("head").objectReferenceValue = stack[2];
                so.FindProperty("facePoint").objectReferenceValue = facePoint;
                so.FindProperty("leftGlove").objectReferenceValue = gloves[0];
                so.FindProperty("rightGlove").objectReferenceValue = gloves[1];
                so.FindProperty("leftShoulder").objectReferenceValue = shoulders[0];
                so.FindProperty("rightShoulder").objectReferenceValue = shoulders[1];
                var faceList = so.FindProperty("faces");
                faceList.arraySize = faceObjects.Length;
                for (int i = 0; i < faceObjects.Length; i++) faceList.GetArrayElementAtIndex(i).objectReferenceValue = faceObjects[i];
                so.FindProperty("headHeight").floatValue = headMiddle;
                so.FindProperty("highGuard").vector3Value = high;
                so.FindProperty("restGuard").vector3Value = rest;
                so.FindProperty("openGuard").vector3Value = open;
                so.FindProperty("lowGuard").vector3Value = low;

                Link(so, "hitEffect", "Assets/Prefabs/Bonus/Whack/Whack_Hit_Pumpkin.prefab");
                Link(so, "puffEffect", "Assets/Prefabs/Effects/Smoke/Smoke_Flash_Small_Puff.prefab");
                Link(so, "starsEffect", "Assets/Prefabs/Enemies/Hit_FX/Stun_Stars.prefab");
                Link(so, "splatMaterial", "Assets/Materials/Paint_Bees/Paint_Splat_Mat.mat");
                Clips(so, "hitSounds", "pumpkin_get_hit_1.wav", "pumpkin_get_hit_2.wav", "pumpkin_get_hit_3.wav");
                Clips(so, "hurtSounds", "ouch_pumpkin_1.wav", "ouch_pumpkin_2.wav", "ouch_pumpkin_3.wav", "ouch_pumpkin_4.wav");
                Clips(so, "whooshSounds", "weapon_swing_1.wav", "weapon_swing_2.wav", "weapon_swing_3.wav", "whoosh.wav");
                Clips(so, "gloveSounds", "glove_fwump.wav", "fist_bump_punch.wav");
                Clips(so, "landSounds", "pumpkin_face_splat.wav");
                Clips(so, "laughSounds", "laughing_pumpkin_1.wav", "laughing_pumpkin_2.wav", "laughing_pumpkin_3.wav",
                    "laughing_pumpkin_4.wav", "laughing_pumpkin_5.wav", "pumpkin_laugh_1.wav", "pumpkin_laugh_2.wav",
                    "pumpkin_laugh_3.wav", "pumpkin_laugh_4.wav");
                Link(so, "tauntSound", Sfx + "Pumpkin_leuleu1.wav");
                Clips(so, "fallSounds", "Cartoon_fall_1.wav", "Cartoon_fall_2.wav");
                Clips(so, "thumpSounds", "chest_drop.wav");
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, ManPath);
                int faceCount = faceObjects.Count(x => x != null);
                log.Add($"Pumpkin_Man: pumpkins x{Sizes[0]}/{Sizes[1]}/{Sizes[2]} stacked (head middle {headMiddle:0.###} m at " +
                        $"size 1, {roundness * Sizes[2] * 2f:0.##} m wide), shoulders x{ShoulderSize} ({shoulderR * 2f:0.##} m) at " +
                        $"{shoulders[1].localPosition.x:0.###}/{shoulders[1].localPosition.y:0.###}, " +
                        (boxing != null ? "boxing gloves " : "PUMPKIN gloves (no boxing glove parts) ") + $"x{GloveSize} " +
                        $"({gloveR * 2f:0.##} m); guard at its cheeks {high.x:0.###}/{high.y:0.##}/{high.z:0.##}, belly " +
                        $"{low.x:0.##}/{low.y:0.###}/{low.z:0.###}; gloves clear of the shoulders by (cm) high {Gap(high):0.#}, " +
                        $"rest {Gap(rest):0.#}, open {Gap(open):0.#}, low {Gap(low):0.#}; " +
                        (faceCount == kinds.Length ? $"{faceCount} faces" : $"ONLY {faceCount} of {kinds.Length} faces"));
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            var saved = AssetDatabase.LoadAssetAtPath<GameObject>(ManPath);
            return saved != null ? saved.GetComponent<PumpkinBoxer>() : null;
        }

        // A pumpkin: its bottom on the pivot (its middle over it), turned round its upright, with its convex collider.
        private static Transform Model(Transform parent, Mesh mesh, Material mat, Mesh shape, float size, float turn, float up)
        {
            var t = Child(parent, "Model", Vector3.zero);
            t.localRotation = Quaternion.Euler(0f, turn, 0f);
            t.localScale = Vector3.one * size;
            var c = mesh.bounds.center;
            t.localPosition = new Vector3(0f, up * size, 0f) - t.localRotation * new Vector3(c.x, 0f, c.z) * size;
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = mat;
            var collider = t.gameObject.AddComponent<MeshCollider>();
            collider.sharedMesh = shape != null ? shape : mesh;
            collider.convex = true;
            return t;
        }

        private static void SetJiggle(Jiggle jiggle, Vector2 amount)
        {
            var so = new SerializedObject(jiggle);
            // It has no health: it jiggles when the man says so.
            so.FindProperty("jiggleWhenHurt").boolValue = false;
            so.FindProperty("squash").floatValue = amount.x;
            so.FindProperty("tilt").floatValue = amount.y;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------- The round ----------

        private static GameObject MakeRound(PumpkinBoxer man, List<string> log)
        {
            if (man == null)
            {
                log.Add("NO Sparring_Round: Pumpkin_Man wasn't saved");
                return null;
            }
            if (AssetDatabase.LoadAssetAtPath<GameObject>(RoundPath) == null)
            {
                var empty = new GameObject("Sparring_Round");
                PrefabUtility.SaveAsPrefabAsset(empty, RoundPath);
                Object.DestroyImmediate(empty);
                log.Add("Sparring_Round made");
            }
            var root = PrefabUtility.LoadPrefabContents(RoundPath);
            try
            {
                root.name = "Sparring_Round";
                var round = root.GetComponent<SparringRound>();
                if (round == null) round = root.AddComponent<SparringRound>();
                var so = new SerializedObject(round);
                so.FindProperty("boxer").objectReferenceValue = man;
                Link(so, "chest", "Assets/Prefabs/Items/Chest/Treasure_Chest_PUMPKIN_EXTRA.prefab");
                Link(so, "puffEffect", "Assets/Prefabs/Effects/Smoke/Smoke_Flash_Small_Puff.prefab");
                Link(so, "riseSound", Sfx + "magic_hat_spit_card.wav");
                Link(so, "bellSound", Sfx + "Clear,_resonant_bell_1.wav");
                Link(so, "endBellSound", Sfx + "Clear,_resonant_bell_2.wav");
                Link(so, "tickSound", "Assets/Audio/Kenney Audio/kenney_interface-sounds/Audio/tick_002.ogg");
                Clips(so, "music", "Puzzle_Countdown_90_1.wav", "Last_Piece_Standing_90_2.wav");
                Link(so, "font", "Assets/Fonts/socake/Socake SDF.asset");
                Link(so, "winFireworks", "Assets/Prefabs/Light/Firework_Win.prefab");
                var candies = so.FindProperty("candies");
                if (candies.arraySize == 0)
                {
                    // The nesting pumpkins' candies.
                    var bonus = AssetDatabase.LoadAssetAtPath<GameObject>(BonusRoundPath);
                    var from = bonus != null ? bonus.GetComponentInChildren<BonusRound>(true) : null;
                    if (from != null)
                    {
                        var list = new SerializedObject(from).FindProperty("candies");
                        candies.arraySize = list.arraySize;
                        for (int i = 0; i < list.arraySize; i++)
                            candies.GetArrayElementAtIndex(i).objectReferenceValue = list.GetArrayElementAtIndex(i).objectReferenceValue;
                    }
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, RoundPath);
                log.Add($"Sparring_Round: the man linked, {candies.arraySize} candy kinds" +
                        (so.FindProperty("chest").objectReferenceValue == null ? ", NO chest" : ""));
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(RoundPath);
        }

        // ---------- The scene ----------

        private static IEnumerable<string> Hook(GameObject round)
        {
            var gs = FindStages();
            if (gs == null)
            {
                yield return "the scene NOT hooked: no GAMESTAGES (open 2 Game Scene and run it again)";
                yield break;
            }
            var f = gs.Fsm;
            var after = f.GetState(AfterState);
            var wave = Loaded(f, WaveState);
            if (after == null || f.GetState(NextState) == null || wave == null)
            {
                yield return $"the scene NOT hooked: GAMESTAGES has no '{AfterState}', '{NextState}' or '{WaveState}' (or it didn't load)";
                yield break;
            }
            Undo.RecordObject(gs, "Pumpkin Sparring");
            var changes = new List<string>();

            // The stage: an empty spot where the other bonus stages are (Play Bonus Round puts the round there).
            var stage = gs.transform.Find(StageName);
            if (stage == null)
            {
                var bedroom = gs.transform.Find(BedroomStageName);
                var made = new GameObject(StageName);
                Undo.RegisterCreatedObjectUndo(made, "Pumpkin Sparring");
                made.transform.SetParent(gs.transform, false);
                made.transform.localPosition = bedroom != null ? bedroom.localPosition : Vector3.zero;
                made.transform.localRotation = Quaternion.identity;
                made.SetActive(false);
                stage = made.transform;
                changes.Add($"{StageName} made at {stage.position}");
            }

            // The bonus state.
            var state = f.GetState(BonusStateName);
            if (state == null)
            {
                var near = after.Position;
                state = new FsmState(f)
                {
                    Name = BonusStateName,
                    Position = new Rect(near.x + 170f, near.y + 40f, near.width + 20f, near.height),
                    Actions = new FsmStateAction[0],
                    Transitions = new[] { new FsmTransition { FsmEvent = FsmEvent.Finished, ToState = NextState } },
                };
                f.States = f.States.Append(state).ToArray();
                changes.Add($"'{BonusStateName}' made (-> '{NextState}')");
            }
            else
            {
                state.LoadActions();
                if (state.ActionData.ActionCount != state.Actions.Length)
                {
                    yield return $"the scene NOT hooked: '{BonusStateName}' didn't load all its actions; left alone";
                    yield break;
                }
            }
            var play = state.Actions.OfType<PlayBonusRound>().FirstOrDefault();
            if (play == null)
            {
                play = new PlayBonusRound();
                play.Reset();
                state.Actions = new FsmStateAction[] { play }.Concat(state.Actions).ToArray();
                changes.Add("Play Bonus Round in it");
            }
            if (play.round == null || play.round.Value != round)
            {
                play.round = new FsmGameObject { Value = round };
                changes.Add("it plays Sparring_Round");
            }
            if (play.stage == null || play.stage.Value != stage.gameObject)
            {
                play.stage = new FsmGameObject { Value = stage.gameObject };
                changes.Add($"on {StageName}");
            }
            state.SaveActions();

            // After the Living room's green path: the bonus, then the Playroom as before.
            foreach (var t in after.Transitions)
            {
                if (t.ToState != NextState) continue;
                t.ToState = BonusStateName;
                changes.Add($"'{AfterState}' -> '{BonusStateName}'");
            }

            // Earned in the Living room's fight (every enemy killed before the seed is taken).
            if (!wave.Actions.Any(a => a is WatchBonusRound))
            {
                var actions = wave.Actions.ToList();
                int at = actions.FindIndex(a => a.GetType().Name == "StoryFightVoice");
                var watch = new WatchBonusRound();
                watch.Reset();
                actions.Insert(at < 0 ? actions.Count : at, watch);
                wave.Actions = actions.ToArray();
                wave.SaveActions();
                changes.Add($"'{WaveState}': Watch Bonus Round added");
            }

            if (changes.Count == 0)
            {
                yield return "the scene was already hooked";
                yield break;
            }
            EditorUtility.SetDirty(gs);
            EditorSceneManager.MarkSceneDirty(gs.gameObject.scene);
            yield return "the scene: " + string.Join("; ", changes) + ". SAVE THE SCENE";
        }

        // ---------- Helpers ----------

        private static PlayMakerFSM FindStages()
        {
            var gs = Object.FindObjectsByType<PlayMakerFSM>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(x => x.FsmName == StagesFsm && x.gameObject.scene.IsValid());
            if (gs == null)
            {
                Debug.LogError($"{Log} No GAMESTAGES FSM in the open scene (open 2 Game Scene).");
                return null;
            }
            if (!gs.Fsm.Initialized) gs.Fsm.Init(gs);
            return gs;
        }

        // The state with its actions loaded, or null if it's missing or an action couldn't be read (saving would drop it).
        private static FsmState Loaded(Fsm f, string name)
        {
            var state = f.GetState(name);
            if (state == null) return null;
            state.LoadActions();
            return state.ActionData.ActionCount == state.Actions.Length ? state : null;
        }

        private static Transform Child(Transform parent, string name, Vector3 at)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = at;
            t.localRotation = Quaternion.identity;
            t.localScale = Vector3.one;
            return t;
        }

        // Fills an empty link (a hand-set one stays).
        private static void Link(SerializedObject so, string field, string path)
        {
            var p = so.FindProperty(field);
            if (p == null || p.objectReferenceValue != null) return;
            var asset = AssetDatabase.LoadMainAssetAtPath(path);
            if (asset == null)
            {
                Debug.LogWarning($"{Log} {field}: nothing at {path}");
                return;
            }
            p.objectReferenceValue = asset;
        }

        // Fills an empty clip list from the user's sound effects (Assets/Audio/SFX).
        private static void Clips(SerializedObject so, string field, params string[] names)
        {
            var p = so.FindProperty(field);
            if (p == null || p.arraySize > 0) return;
            var clips = names.Select(n => AssetDatabase.LoadAssetAtPath<AudioClip>(Sfx + n)).Where(c => c != null).ToArray();
            if (clips.Length < names.Length) Debug.LogWarning($"{Log} {field}: {names.Length - clips.Length} of its sounds are missing");
            p.arraySize = clips.Length;
            for (int i = 0; i < clips.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = clips[i];
        }

        private static void MakeFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            if (string.IsNullOrEmpty(parent)) return;
            MakeFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
