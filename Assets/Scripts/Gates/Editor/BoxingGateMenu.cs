using System.Collections.Generic;
using System.Linq;
using Game.Bonus;
using Game.Rooms;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Gates.EditorTools
{
    /// <summary>
    /// The Boxing Gate (gate 2 from 2026-12-07, in place of the bowling arena; see BoxingGate). Re-runnable:
    /// - Tools > 429 Game > Gates > Set Up Boxing Gate: makes (or refreshes) Prefabs/Gates/Boxing_Gate: the Boss Area
    ///   (a nested Boss_Area: its border no longer fits itself to the floor under it, its Fairy Jar Spot off), the
    ///   rooftop's plaza floor under it (the Plaza Cover mesh and its material: Boss_Area's own floor is invisible), the
    ///   Ring (4 rooftop light poles for corner posts, 3 tiers of ropes in the man's glove material, and Rope Walls:
    ///   4 invisible walls just outside the ropes that keep the player in the ring), the Crowd (92 Pumpkin_On_Tree
    ///   pumpkins with random funny faces, 3 rows a side facing the ring; BoxingCrowd bobs, hops, swaps their faces and
    ///   plays their laughs) and Boxing Gate,
    ///   its sounds, music, font, candies, chest and Pumpkin_Man copied from Sparring_Round when it's made (a re-run only
    ///   fills what's empty, so hand changes stay). Prefabs only.
    /// - "Remake Boxing Gate Crowd": the Crowd made again (after a change to its rows, faces or voices here). Its faces
    ///   are Crowd_Faces.png (draw over it to change them; Exports/Boxing_Crowd_Faces/make_faces.py drew it), the
    ///   material and face meshes are made once (delete them to make them again).
    /// - "Boxing Gate Crowd Sounds": the crowd's whole-crowd sound slots get the Audio clips named Crowd_Cheer* (every
    ///   KO), Crowd_Party* (the Super KO), Crowd_Gasp* (the player is hit), Crowd_Scared* (the Super Man comes). Set Up
    ///   and Remake fill them too; a slot with no such file keeps what it has.
    /// - "Boxing Gate For Gate 2": GAMESTAGES "Path 2 ON" spawns Boxing_Gate instead of Bowling_Arena, the player put in
    ///   the ring's middle facing north (the Path 2 states are made first by Use Bowling For Gate 2 if they're missing).
    ///   The open scene is marked changed, not saved: save it yourself.
    /// - "Gate 2 Back To Bowling": Path 2 ON spawns Bowling_Arena again (facing lane 0). The bowling files all stay.
    /// </summary>
    public static class BoxingGateMenu
    {
        private const string Log = "[Boxing]";
        private const string Root = "Tools/429 Game/Gates/";
        private const string SetUpItem = Root + "Set Up Boxing Gate";
        private const string UseItem = Root + "Boxing Gate For Gate 2";
        private const string BackItem = Root + "Gate 2 Back To Bowling";

        private const string GatePath = "Assets/Prefabs/Gates/Boxing_Gate.prefab";
        private const string BossAreaPath = "Assets/Prefabs/Bases/Boss_Area.prefab";
        private const string SparringPath = "Assets/Prefabs/Bonus/Sparring/Sparring_Round.prefab";
        private const string BowlingPath = "Assets/Prefabs/Bowling/Bowling_Arena.prefab";
        private const string PlazaMeshPath = "Assets/Models/Rooftop/Kit/Rooftop_Kit_Plaza_Cover.asset";
        private const string PlazaMatPath = "Assets/Materials/Rooftop_Kit_Plaza_Mat.mat";
        private const string PostPath = "Assets/Models/Rooftop/Kit/Rooftop_Kit_Light_Pole.fbx";
        private const string RopeMatPath = "Assets/Materials/Sparring/Pumpkin_Man_Glove_Mat.mat";
        private static readonly string[] PiecePaths =
        {
            "Assets/Prefabs/Items/Chest/Seed_Bracer.prefab",
            "Assets/Prefabs/Items/Chest/Seed_Chest.prefab",
            "Assets/Prefabs/Items/Chest/Seed_Head.prefab",
            "Assets/Prefabs/Items/Chest/Seed_Shield.prefab",
        };

        private const string BossAreaName = "Boss_Area";
        private const string FloorName = "Plaza Floor";
        private const string RingName = "Ring";

        // The ring: corner posts this far from the middle (each way), this tall; ropes at these heights, this thick.
        private const float PostAt = 3.1f;
        private const float PostHeight = 1.45f;
        private static readonly float[] RopeHeights = { 0.45f, 0.8f, 1.15f };
        private const float RopeThickness = 0.05f;
        // The rope walls (user 2026-12-07: "Yes, add rope walls", so the Super Man's push can't throw the player out of
        // the ring): invisible boxes on the Default layer, this far outside the ropes, this tall and thick. The player's
        // Character Controller collides with Default (walking, and a launch's flight: PlayerLaunch moves it), and the
        // teleport ray stops on Default (no teleporting out). Boxing Gate turns every collider off when the rooftop comes.
        private const string WallsName = "Rope Walls";
        private const float WallOut = 0.1f;
        private const float WallHeight = 2.5f;
        private const float WallThickness = 0.2f;
        // Boxing Gate's ring: half the mat inside the ropes.
        private const float RingHalf = 3f;
        // The crowd (user 2026-12-07: "fake audience outside the ring", picked bobbing pumpkins; then "make the crowd bigger
        // and cheer louder. make them the pumpkin_on_tree with random funny faces"): Pumpkin_On_Tree's pumpkin (its own
        // mesh and material) with a funny face from Crowd_Faces on its front. Rows on each side: how many, metres from
        // the middle, half their length along the side, each pumpkin's width, and whether they cast shadows (the front
        // row only: the rows behind are mostly hidden, and shadows double the draws).
        private const string CrowdName = "Crowd";
        private const string RemakeCrowdItem = Root + "Remake Boxing Gate Crowd";
        private static readonly (int count, float at, float span, float width, bool shadows)[] CrowdRows =
        {
            (8, 4.4f, 3.6f, 0.8f, true),
            (7, 5.4f, 3.2f, 0.92f, false),
            (8, 6.4f, 4.3f, 1.04f, false),
        };
        private const string FanPrefabPath = "Assets/Prefabs/Items/Breakable/Pumpkin_On_Tree.prefab";
        private const string FacesPath = "Assets/M_Textures/Boxing_Crowd/Crowd_Faces.png";
        private const string FacesGlowPath = "Assets/M_Textures/Boxing_Crowd/Crowd_Faces_Glow.png";
        private const string FaceMatPath = "Assets/Materials/Boxing/Crowd_Face_Mat.mat";
        private const string FaceMatFrom = "Assets/Materials/Bedroom_Set_1_Mat.mat";
        private const string FaceMeshesPath = "Assets/Models/Boxing/Crowd_Face_Meshes.asset";
        // Crowd_Faces is 4 x 4 faces: 0-11 everyday faces (one each, at random), 12 laugh, 13 party, 14 scared, 15 gasp.
        private const int FaceGrid = 4;
        private const int EverydayFaces = 12;
        private const int LaughFace = 12, PartyFace = 13, ScaredFace = 14, GaspFace = 15;
        // The face on the pumpkin's front (+Z of the pumpkin_1 model), in the model's own metres: width, height, the
        // middle's height; a grid of this many steps each way, laid on the pumpkin's skin (ribs too), this far off it.
        private const float FaceWidth = 0.4f;
        private const float FaceHeight = 0.32f;
        private const float FaceMiddle = 0.04f;
        private const int FaceSteps = 10;
        private const float FaceLift = 0.005f;
        // The pumpkins' own voices (Audio/SFX): laughs for the cheers, ouches for the Super Man and the player's hits.
        private static readonly string[] CheerVoiceNames =
        {
            "laughing_pumpkin_1", "laughing_pumpkin_2", "laughing_pumpkin_3", "laughing_pumpkin_4", "laughing_pumpkin_5",
            "pumpkin_laugh_1", "pumpkin_laugh_2", "pumpkin_laugh_3", "pumpkin_laugh_4", "cute_laugh", "cute_laugh_2",
        };
        private static readonly string[] OuchVoiceNames = { "ouch_pumpkin_1", "ouch_pumpkin_2", "ouch_pumpkin_3", "ouch_pumpkin_4" };
        // Whole-crowd sounds (user 2026-12-07: "Yes, add slots", for ElevenLabs crowd clips): every Audio clip in Assets whose
        // file name starts with one of the slot's names goes in that slot of Boxing Crowd (a .wav over an .mp3 of the same
        // name). The second name of each is how the user saved the ElevenLabs takes ("KO cheer_1.wav" ...). No such file:
        // the slot keeps what it has (clips put in by hand stay).
        private const string CrowdSoundsItem = Root + "Boxing Gate Crowd Sounds";
        private static readonly (string field, string[] prefixes)[] CrowdSoundSlots =
        {
            ("roarClips", new[] { "Crowd_Cheer", "KO cheer" }),
            ("partyRoarClips", new[] { "Crowd_Party", "Super KO party" }),
            ("gaspRoarClips", new[] { "Crowd_Gasp", "Gasp when" }),
            ("scaredRoarClips", new[] { "Crowd_Scared", "Scared, when" }),
        };

        private const string StagesFsm = "GAMESTAGES";
        private const string On2 = "Path 2 ON";
        private const float BoxingYaw = 0f;
        private const float BowlingYaw = 45f;

        // ---------------------------------------------------------------- the prefab

        [MenuItem(SetUpItem)]
        public static void SetUp()
        {
            if (EditorApplication.isPlaying) { Debug.LogError($"{Log} Stop play mode first; nothing changed."); return; }
            var bossArea = AssetDatabase.LoadAssetAtPath<GameObject>(BossAreaPath);
            var sparring = AssetDatabase.LoadAssetAtPath<GameObject>(SparringPath);
            var round = sparring != null ? sparring.GetComponent<SparringRound>() : null;
            var plazaMesh = AssetDatabase.LoadAssetAtPath<Mesh>(PlazaMeshPath);
            var plazaMat = AssetDatabase.LoadAssetAtPath<Material>(PlazaMatPath);
            var post = AssetDatabase.LoadAssetAtPath<GameObject>(PostPath);
            var ropeMat = AssetDatabase.LoadAssetAtPath<Material>(RopeMatPath);
            var pieces = PiecePaths.Select(AssetDatabase.LoadAssetAtPath<GameObject>).ToArray();
            if (bossArea == null || round == null || plazaMesh == null || plazaMat == null || post == null || ropeMat == null ||
                pieces.Any(p => p == null))
            {
                Debug.LogError($"{Log} Missing one of {BossAreaPath}, {SparringPath} (with Sparring Round), {PlazaMeshPath}, " +
                               $"{PlazaMatPath}, {PostPath}, {RopeMatPath}, {string.Join(", ", PiecePaths)}; nothing changed.");
                return;
            }

            bool made = AssetDatabase.LoadAssetAtPath<GameObject>(GatePath) == null;
            if (made && !AssetDatabase.IsValidFolder("Assets/Prefabs/Gates")) AssetDatabase.CreateFolder("Assets/Prefabs", "Gates");
            // A new gate is made in a preview scene (the open scene isn't touched).
            var preview = made ? EditorSceneManager.NewPreviewScene() : default;
            GameObject root;
            if (made)
            {
                root = new GameObject("Boxing_Gate");
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, preview);
            }
            else root = PrefabUtility.LoadPrefabContents(GatePath);
            var changes = new List<string>();
            try
            {
                // 1. The Boss Area (nested): no fitting to the floor under it (in the gate it's alone; it would take the
                //    ground's whole teleport area), no Fairy jar.
                var area = root.transform.Find(BossAreaName);
                if (area == null)
                {
                    var made1 = (GameObject)PrefabUtility.InstantiatePrefab(bossArea, root.transform);
                    made1.name = BossAreaName;
                    area = made1.transform;
                    changes.Add("Boss Area");
                }
                var border = area.GetComponentInChildren<BossArenaBorder>(true);
                if (border != null && border.fitToFloor)
                {
                    border.fitToFloor = false;
                    changes.Add("border fit off");
                }
                var jar = FindChild(area, "Fairy Jar Spot");
                if (jar != null && jar.gameObject.activeSelf)
                {
                    jar.gameObject.SetActive(false);
                    changes.Add("Fairy Jar Spot off");
                }

                // 2. The floor to see: the rooftop's plaza (Boss_Area's own floor is an invisible teleport area).
                var floor = root.transform.Find(FloorName);
                if (floor == null)
                {
                    floor = new GameObject(FloorName).transform;
                    floor.SetParent(root.transform, false);
                    floor.localPosition = new Vector3(0f, 0.004f, 0f);
                    changes.Add("plaza floor");
                }
                if (!floor.TryGetComponent(out MeshFilter filter)) filter = floor.gameObject.AddComponent<MeshFilter>();
                filter.sharedMesh = plazaMesh;
                if (!floor.TryGetComponent(out MeshRenderer look)) look = floor.gameObject.AddComponent<MeshRenderer>();
                if (look.sharedMaterial == null) look.sharedMaterial = plazaMat;

                // 3. The ring: posts and ropes (made once; delete the Ring object and run again to remake it).
                var ring = root.transform.Find(RingName);
                if (ring == null)
                {
                    ring = new GameObject(RingName).transform;
                    ring.SetParent(root.transform, false);
                    BuildRing(ring, post, ropeMat);
                    changes.Add("ring (4 posts, 12 ropes)");
                }
                if (ring.Find(WallsName) == null)
                {
                    BuildWalls(ring);
                    changes.Add("rope walls");
                }
                // The crowd (made once: delete Ring/Crowd and run again to remake it). Under the ring: it goes with it.
                if (ring.Find(CrowdName) == null)
                {
                    int fans = BuildCrowd(ring);
                    if (fans > 0) changes.Add($"crowd ({fans} pumpkins)");
                }
                else if (ring.Find(CrowdName).TryGetComponent(out BoxingCrowd crowdSounds))
                {
                    string sounds = FillSounds(crowdSounds, out bool soundsChanged);
                    if (soundsChanged) changes.Add("crowd sounds: " + sounds);
                }

                // 4. The gate: Sparring Round's sounds, music, font, candies, chest and man; the seed pieces; the ring.
                var gate = root.GetComponent<BoxingGate>();
                if (gate == null)
                {
                    gate = root.AddComponent<BoxingGate>();
                    changes.Add("Boxing Gate");
                }
                var so = new SerializedObject(gate);
                int copied = CopyFrom(new SerializedObject(round), so, made);
                if (copied > 0) changes.Add($"{copied} settings from Sparring_Round");
                var ringField = so.FindProperty("ring");
                if (ringField.objectReferenceValue == null)
                {
                    ringField.objectReferenceValue = ring.gameObject;
                    so.FindProperty("ringHalf").floatValue = RingHalf;
                }
                var pieceField = so.FindProperty("piecePrefabs");
                if (pieceField.arraySize == 0 || Enumerable.Range(0, pieceField.arraySize)
                        .Any(i => pieceField.GetArrayElementAtIndex(i).objectReferenceValue == null))
                {
                    pieceField.arraySize = pieces.Length;
                    for (int i = 0; i < pieces.Length; i++) pieceField.GetArrayElementAtIndex(i).objectReferenceValue = pieces[i];
                    changes.Add("seed pieces");
                }
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, GatePath, out bool saved);
                if (!saved)
                {
                    Debug.LogError($"{Log} Couldn't save {GatePath}.");
                    return;
                }
            }
            finally
            {
                if (made)
                {
                    Object.DestroyImmediate(root);
                    EditorSceneManager.ClosePreviewScene(preview);
                }
                else PrefabUtility.UnloadPrefabContents(root);
            }
            Debug.Log(changes.Count == 0
                ? $"{Log} {GatePath} is already set up."
                : $"{Log} {GatePath}: {string.Join(", ", changes)}. Then: Boxing Gate For Gate 2.",
                AssetDatabase.LoadAssetAtPath<GameObject>(GatePath));
        }

        [MenuItem(SetUpItem, true)]
        private static bool CanSetUp() => !EditorApplication.isPlaying;

        // 4 rooftop light poles on the corners (fitted to Post Height), and 3 tiers of ropes between them.
        private static void BuildRing(Transform ring, GameObject post, Material ropeMat)
        {
            var corners = new[]
            {
                new Vector3(-PostAt, 0f, -PostAt), new Vector3(PostAt, 0f, -PostAt),
                new Vector3(PostAt, 0f, PostAt), new Vector3(-PostAt, 0f, PostAt),
            };
            for (int i = 0; i < corners.Length; i++)
            {
                var p = (GameObject)PrefabUtility.InstantiatePrefab(post, ring);
                p.name = "Post " + (i + 1);
                p.transform.localPosition = corners[i];
                p.transform.localRotation = Quaternion.Euler(0f, 45f + 90f * i, 0f);
                var bounds = Bounds(p);
                if (bounds.size.y > 0.01f)
                {
                    p.transform.localScale *= PostHeight / bounds.size.y;
                    bounds = Bounds(p);
                    p.transform.position += new Vector3(ring.position.x + corners[i].x - bounds.center.x,
                        ring.position.y - bounds.min.y, ring.position.z + corners[i].z - bounds.center.z);
                }
                foreach (var c in p.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            }
            foreach (float h in RopeHeights)
            {
                for (int i = 0; i < corners.Length; i++)
                {
                    var a = corners[i] + Vector3.up * h;
                    var b = corners[(i + 1) % corners.Length] + Vector3.up * h;
                    var rope = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    Object.DestroyImmediate(rope.GetComponent<Collider>());
                    rope.name = $"Rope {h:0.00} {i + 1}";
                    rope.transform.SetParent(ring, false);
                    rope.transform.localPosition = (a + b) * 0.5f;
                    rope.transform.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
                    rope.transform.localScale = new Vector3(RopeThickness, (b - a).magnitude * 0.5f, RopeThickness);
                    rope.GetComponent<MeshRenderer>().sharedMaterial = ropeMat;
                }
            }
        }

        // 4 invisible walls round the ring, just outside the ropes, corner to corner (they overlap at the corners).
        private static void BuildWalls(Transform ring)
        {
            var walls = new GameObject(WallsName).transform;
            walls.SetParent(ring, false);
            walls.gameObject.layer = 0;
            float at = PostAt + WallOut;
            float length = 2f * (at + WallThickness * 0.5f);
            var sides = new[]
            {
                (name: "North", centre: new Vector3(0f, 0f, at), size: new Vector3(length, WallHeight, WallThickness)),
                (name: "South", centre: new Vector3(0f, 0f, -at), size: new Vector3(length, WallHeight, WallThickness)),
                (name: "East", centre: new Vector3(at, 0f, 0f), size: new Vector3(WallThickness, WallHeight, length)),
                (name: "West", centre: new Vector3(-at, 0f, 0f), size: new Vector3(WallThickness, WallHeight, length)),
            };
            foreach (var side in sides)
            {
                var wall = new GameObject("Wall " + side.name);
                wall.layer = 0;
                wall.transform.SetParent(walls, false);
                wall.transform.localPosition = side.centre + Vector3.up * (WallHeight * 0.5f);
                var box = wall.AddComponent<BoxCollider>();
                box.size = side.size;
            }
        }

        // The crowd: 4 sides of CrowdRows, each a "Fan" (what BoxingCrowd moves, facing the ring) holding its "Pumpkin"
        // (Pumpkin_On_Tree's mesh and material, its bottom on the floor) and that its "Face" (a random everyday face; the
        // face material casts no shadow). No colliders, no clips. Same each run (a fixed seed). Returns how many, 0 when
        // something's missing (nothing made).
        private static int BuildCrowd(Transform ring)
        {
            var fanModel = AssetDatabase.LoadAssetAtPath<GameObject>(FanPrefabPath);
            MeshFilter body = null;
            int bodyTris = 0;
            if (fanModel != null)
            {
                foreach (var filter in fanModel.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (filter.sharedMesh == null || !filter.TryGetComponent(out MeshRenderer _)) continue;
                    int tris = 0;
                    for (int s = 0; s < filter.sharedMesh.subMeshCount; s++) tris += (int)(filter.sharedMesh.GetIndexCount(s) / 3);
                    if (tris <= bodyTris) continue;
                    bodyTris = tris;
                    body = filter;
                }
            }
            if (body == null)
            {
                Debug.LogError($"{Log} No pumpkin mesh in {FanPrefabPath}; no crowd made.");
                return 0;
            }
            var bodyMesh = body.sharedMesh;
            var bodyMats = body.GetComponent<MeshRenderer>().sharedMaterials;
            if (!FaceAssets(bodyMesh, out var faceMat, out var faces)) return 0;

            var crowd = new GameObject(CrowdName).transform;
            crowd.SetParent(ring, false);
            var crowdScript = crowd.gameObject.AddComponent<BoxingCrowd>();
            var random = new System.Random(429);
            float Jitter(float most) => ((float)random.NextDouble() * 2f - 1f) * most;
            var b = bodyMesh.bounds;
            int made = 0;
            foreach (var side in new[] { Vector3.forward, Vector3.right, Vector3.back, Vector3.left })
            {
                var along = Vector3.Cross(Vector3.up, side);
                foreach (var row in CrowdRows)
                {
                    for (int i = 0; i < row.count; i++)
                    {
                        float t = row.count > 1 ? Mathf.Lerp(-row.span, row.span, i / (float)(row.count - 1)) : 0f;
                        var spot = side * row.at + along * t + new Vector3(Jitter(0.1f), 0f, Jitter(0.1f));
                        var fan = new GameObject("Fan " + (++made)).transform;
                        fan.SetParent(crowd, false);
                        fan.localPosition = spot;
                        fan.localRotation = Quaternion.LookRotation(new Vector3(-spot.x, 0f, -spot.z)) *
                                            Quaternion.Euler(0f, Jitter(12f), 0f);

                        float scale = row.width * (1f + Jitter(0.08f)) / Mathf.Max(0.05f, Mathf.Max(b.size.x, b.size.z));
                        var pumpkin = new GameObject("Pumpkin").transform;
                        pumpkin.SetParent(fan, false);
                        pumpkin.localScale = Vector3.one * scale;
                        pumpkin.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z) * scale;
                        pumpkin.gameObject.AddComponent<MeshFilter>().sharedMesh = bodyMesh;
                        var look = pumpkin.gameObject.AddComponent<MeshRenderer>();
                        look.sharedMaterials = bodyMats;
                        look.shadowCastingMode = row.shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;

                        var face = new GameObject("Face").transform;
                        face.SetParent(pumpkin, false);
                        face.gameObject.AddComponent<MeshFilter>().sharedMesh = faces[random.Next(EverydayFaces)];
                        var faceLook = face.gameObject.AddComponent<MeshRenderer>();
                        faceLook.sharedMaterial = faceMat;
                        faceLook.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    }
                }
            }

            // The crowd's reaction faces and voices.
            var so = new SerializedObject(crowdScript);
            SetList(so, "laughFaces", new Object[] { faces[LaughFace] });
            SetList(so, "partyFaces", new Object[] { faces[PartyFace] });
            SetList(so, "scaredFaces", new Object[] { faces[ScaredFace] });
            SetList(so, "gaspFaces", new Object[] { faces[GaspFace] });
            var cheers = CheerVoiceNames.Select(Clip).Where(c => c != null).Cast<Object>().ToArray();
            var ouches = OuchVoiceNames.Select(Clip).Where(c => c != null).Cast<Object>().ToArray();
            SetList(so, "cheerVoices", cheers);
            SetList(so, "scaredVoices", ouches);
            SetList(so, "gaspVoices", ouches);
            so.ApplyModifiedPropertiesWithoutUndo();
            FillSounds(crowdScript, out _);
            if (cheers.Length < CheerVoiceNames.Length || ouches.Length < OuchVoiceNames.Length)
                Debug.LogWarning($"{Log} Crowd voices: found {cheers.Length}/{CheerVoiceNames.Length} laughs, " +
                                 $"{ouches.Length}/{OuchVoiceNames.Length} ouches.");
            return made;
        }

        [MenuItem(RemakeCrowdItem)]
        public static void RemakeCrowd()
        {
            if (EditorApplication.isPlaying) { Debug.LogError($"{Log} Stop play mode first; nothing changed."); return; }
            if (AssetDatabase.LoadAssetAtPath<GameObject>(GatePath) == null)
            {
                Debug.LogError($"{Log} No {GatePath}: run Set Up Boxing Gate first; nothing changed.");
                return;
            }
            var root = PrefabUtility.LoadPrefabContents(GatePath);
            try
            {
                var ring = root.transform.Find(RingName);
                if (ring == null)
                {
                    Debug.LogError($"{Log} {GatePath} has no {RingName}: run Set Up Boxing Gate; nothing changed.");
                    return;
                }
                var old = ring.Find(CrowdName);
                if (old != null) Object.DestroyImmediate(old.gameObject);
                int fans = BuildCrowd(ring);
                if (fans == 0) return; // not saved: the old crowd stays
                PrefabUtility.SaveAsPrefabAsset(root, GatePath, out bool saved);
                if (saved) Debug.Log($"{Log} {GatePath}: crowd made again ({fans} pumpkins with faces).", AssetDatabase.LoadAssetAtPath<GameObject>(GatePath));
                else Debug.LogError($"{Log} Couldn't save {GatePath}.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [MenuItem(RemakeCrowdItem, true)]
        [MenuItem(CrowdSoundsItem, true)]
        private static bool CanRemakeCrowd() => !EditorApplication.isPlaying;

        // Puts the Crowd_Cheer* / Crowd_Party* / Crowd_Gasp* / Crowd_Scared* files (or KO cheer* / Super KO party* /
        // Gasp when* / Scared, when*) in the crowd's slots (nothing else changes).
        [MenuItem(CrowdSoundsItem)]
        public static void CrowdSounds()
        {
            if (EditorApplication.isPlaying) { Debug.LogError($"{Log} Stop play mode first; nothing changed."); return; }
            if (AssetDatabase.LoadAssetAtPath<GameObject>(GatePath) == null)
            {
                Debug.LogError($"{Log} No {GatePath}: run Set Up Boxing Gate first; nothing changed.");
                return;
            }
            var root = PrefabUtility.LoadPrefabContents(GatePath);
            try
            {
                var crowd = root.transform.Find(RingName + "/" + CrowdName);
                if (crowd == null || !crowd.TryGetComponent(out BoxingCrowd script))
                {
                    Debug.LogError($"{Log} {GatePath} has no {RingName}/{CrowdName}: run Remake Boxing Gate Crowd; nothing changed.");
                    return;
                }
                string report = FillSounds(script, out bool changed);
                if (!changed)
                {
                    Debug.Log($"{Log} Crowd sounds already in place: {report}.", AssetDatabase.LoadAssetAtPath<GameObject>(GatePath));
                    return;
                }
                PrefabUtility.SaveAsPrefabAsset(root, GatePath, out bool saved);
                if (saved) Debug.Log($"{Log} Crowd sounds: {report}.", AssetDatabase.LoadAssetAtPath<GameObject>(GatePath));
                else Debug.LogError($"{Log} Couldn't save {GatePath}.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // Each slot gets the Audio clips named after it (when there are any). Says what each slot has.
        private static string FillSounds(BoxingCrowd crowd, out bool changed)
        {
            changed = false;
            var so = new SerializedObject(crowd);
            var parts = new List<string>();
            foreach (var slot in CrowdSoundSlots)
            {
                var list = so.FindProperty(slot.field);
                if (list == null) continue;
                var clips = CrowdClips(slot.prefixes);
                int readied = clips.Count(c => ReadyClip((AudioClip)c));
                if (readied > 0)
                {
                    clips = CrowdClips(slot.prefixes);
                    parts.Add($"{readied} {slot.field} set to Compressed In Memory + Preload");
                }
                string label = string.Join("/", slot.prefixes) + "*";
                if (clips.Length == 0)
                {
                    parts.Add($"{label} none ({list.arraySize} kept)");
                    continue;
                }
                bool same = list.arraySize == clips.Length &&
                            Enumerable.Range(0, clips.Length).All(i => list.GetArrayElementAtIndex(i).objectReferenceValue == clips[i]);
                if (!same)
                {
                    SetList(so, slot.field, clips);
                    changed = true;
                }
                parts.Add($"{slot.field} {clips.Length} ({string.Join(" | ", clips.Select(c => c.name))})");
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            return string.Join(", ", parts);
        }

        // A crowd clip loads with the game, small, and is decoded while it plays (Unity 6 imports new clips as Decompress
        // On Load with no preload: their first play then loads on the main thread, 23 ms for the 6 s party clip on the
        // K: PC, a lot more on the Quest, right at the KO). True when it changed the clip's import.
        private static bool ReadyClip(AudioClip clip)
        {
            if (clip == null || !(AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(clip)) is AudioImporter importer)) return false;
            var settings = importer.defaultSampleSettings;
            if (settings.loadType == AudioClipLoadType.CompressedInMemory && settings.preloadAudioData) return false;
            settings.loadType = AudioClipLoadType.CompressedInMemory;
            settings.preloadAudioData = true;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
            return true;
        }

        // Every Audio clip in Assets whose file name starts with one of these (any case), by name; a .wav beats an .mp3
        // of the same name.
        private static Object[] CrowdClips(string[] prefixes)
        {
            var byName = new SortedDictionary<string, string>();
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var name = System.IO.Path.GetFileNameWithoutExtension(path);
                if (!prefixes.Any(p => name.StartsWith(p, System.StringComparison.OrdinalIgnoreCase))) continue;
                if (byName.TryGetValue(name, out var had) && had.EndsWith(".wav", System.StringComparison.OrdinalIgnoreCase)) continue;
                byName[name] = path;
            }
            return byName.Values.Select(AssetDatabase.LoadAssetAtPath<AudioClip>).Where(c => c != null).Cast<Object>().ToArray();
        }

        // The faces: Crowd_Faces (+ its glow) set to keep their cut-outs when shrunk; Crowd_Face_Mat (made once from
        // Bedroom_Set_1_Mat, the pumpkins' own: same lighting, cut out by the face's see-through parts, glowing holes);
        // Crowd_Face_Meshes (made once: 16 grids laid on the pumpkin's front, one per face). A hand-changed material stays.
        private static bool FaceAssets(Mesh bodyMesh, out Material faceMat, out Mesh[] faces)
        {
            faceMat = null;
            faces = null;
            var facesTex = AssetDatabase.LoadAssetAtPath<Texture2D>(FacesPath);
            var glowTex = AssetDatabase.LoadAssetAtPath<Texture2D>(FacesGlowPath);
            var from = AssetDatabase.LoadAssetAtPath<Material>(FaceMatFrom);
            if (facesTex == null || glowTex == null || from == null)
            {
                Debug.LogError($"{Log} Missing {FacesPath}, {FacesGlowPath} or {FaceMatFrom}; no crowd made.");
                return false;
            }
            if (AssetImporter.GetAtPath(FacesPath) is TextureImporter faceImport &&
                (!faceImport.alphaIsTransparency || !faceImport.mipMapsPreserveCoverage ||
                 !Mathf.Approximately(faceImport.alphaTestReferenceValue, 0.5f) || faceImport.maxTextureSize != 1024))
            {
                faceImport.alphaIsTransparency = true;
                faceImport.mipMapsPreserveCoverage = true;
                faceImport.alphaTestReferenceValue = 0.5f;
                faceImport.maxTextureSize = 1024;
                faceImport.SaveAndReimport();
            }
            if (AssetImporter.GetAtPath(FacesGlowPath) is TextureImporter glowImport &&
                (glowImport.alphaSource != TextureImporterAlphaSource.None || glowImport.maxTextureSize != 1024))
            {
                glowImport.alphaSource = TextureImporterAlphaSource.None;
                glowImport.maxTextureSize = 1024;
                glowImport.SaveAndReimport();
            }

            faceMat = AssetDatabase.LoadAssetAtPath<Material>(FaceMatPath);
            if (faceMat == null)
            {
                MakeFolders(FaceMatPath);
                faceMat = new Material(from) { name = "Crowd_Face_Mat" };
                faceMat.SetTexture("_BaseMap", facesTex);
                faceMat.SetTexture("_MainTex", facesTex);
                faceMat.SetTexture("_BumpMap", null);
                faceMat.DisableKeyword("_NORMALMAP");
                faceMat.SetTexture("_MetallicGlossMap", null);
                faceMat.DisableKeyword("_METALLICSPECGLOSSMAP");
                faceMat.SetFloat("_Smoothness", 0f);
                faceMat.SetFloat("_AlphaClip", 1f);
                faceMat.SetFloat("_Cutoff", 0.5f);
                faceMat.EnableKeyword("_ALPHATEST_ON");
                faceMat.SetOverrideTag("RenderType", "TransparentCutout");
                faceMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
                faceMat.SetTexture("_EmissionMap", glowTex);
                faceMat.SetColor("_EmissionColor", Color.white);
                faceMat.EnableKeyword("_EMISSION");
                AssetDatabase.CreateAsset(faceMat, FaceMatPath);
            }

            // Face 0 is the file's main mesh (Unity names it after the file); the others are inside it, by number.
            var first = AssetDatabase.LoadAssetAtPath<Mesh>(FaceMeshesPath);
            var loaded = first == null ? new Mesh[0] : new[] { first }.Concat(AssetDatabase.LoadAllAssetsAtPath(FaceMeshesPath)
                .OfType<Mesh>().Where(m => m != first && m.name.StartsWith("Crowd_Face_"))
                .OrderBy(m => int.TryParse(m.name.Substring(11), out int n) ? n : 99)).ToArray();
            if (loaded.Length == FaceGrid * FaceGrid)
            {
                faces = loaded;
                return true;
            }
            if (loaded.Length > 0) AssetDatabase.DeleteAsset(FaceMeshesPath);
            faces = MakeFaceMeshes(bodyMesh);
            if (faces == null) return false;
            MakeFolders(FaceMeshesPath);
            AssetDatabase.CreateAsset(faces[0], FaceMeshesPath);
            for (int i = 1; i < faces.Length; i++) AssetDatabase.AddObjectToAsset(faces[i], faces[0]);
            AssetDatabase.SaveAssets();
            return true;
        }

        // 16 grids (one per face cell) laid on the pumpkin's front: rays from in front find its skin (a mesh collider in a
        // preview scene), each point lifted a little off it, normals from the skin.
        private static Mesh[] MakeFaceMeshes(Mesh bodyMesh)
        {
            int n = FaceSteps + 1;
            var points = new Vector3[n * n];
            var normals = new Vector3[n * n];
            var grid = new Vector2[n * n];
            var preview = EditorSceneManager.NewPreviewScene();
            try
            {
                var probe = new GameObject("Face Probe");
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(probe, preview);
                probe.AddComponent<MeshCollider>().sharedMesh = bodyMesh;
                Physics.SyncTransforms();
                var physics = preview.GetPhysicsScene();
                var skinNormals = bodyMesh.normals;
                var skinTris = bodyMesh.triangles;
                var b = bodyMesh.bounds;
                int misses = 0;
                for (int iy = 0; iy < n; iy++)
                {
                    for (int ix = 0; ix < n; ix++)
                    {
                        int i = iy * n + ix;
                        float gx = ix / (float)FaceSteps, gy = iy / (float)FaceSteps;
                        grid[i] = new Vector2(gx, gy);
                        // Seen from the front (+Z) the picture's right is the model's -X.
                        var from = new Vector3((0.5f - gx) * FaceWidth, FaceMiddle + (gy - 0.5f) * FaceHeight, b.max.z + 1f);
                        if (physics.Raycast(from, Vector3.back, out RaycastHit hit, 3f))
                        {
                            int t = hit.triangleIndex * 3;
                            var bc = hit.barycentricCoordinate;
                            var normal = skinNormals.Length == bodyMesh.vertexCount && t >= 0 && t + 2 < skinTris.Length
                                ? (skinNormals[skinTris[t]] * bc.x + skinNormals[skinTris[t + 1]] * bc.y + skinNormals[skinTris[t + 2]] * bc.z).normalized
                                : hit.normal;
                            points[i] = hit.point + (normal + Vector3.forward) * FaceLift;
                            normals[i] = normal;
                        }
                        else
                        {
                            misses++;
                            points[i] = new Vector3(from.x, from.y, b.center.z);
                            normals[i] = Vector3.forward;
                        }
                    }
                }
                // The top corners reach past the pumpkin's round top: they go inside it (those corners are see-through).
                if (misses > 0) Debug.Log($"{Log} Crowd faces: {misses} of {n * n} grid points (corners) past the pumpkin's edge.");
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(preview);
            }

            var triangles = new List<int>();
            for (int iy = 0; iy < FaceSteps; iy++)
            {
                for (int ix = 0; ix < FaceSteps; ix++)
                {
                    int a = iy * n + ix, right = a + 1, up = a + n, upRight = up + 1;
                    triangles.AddRange(new[] { a, up, right, right, up, upRight });
                }
            }
            var meshes = new Mesh[FaceGrid * FaceGrid];
            for (int f = 0; f < meshes.Length; f++)
            {
                int col = f % FaceGrid, row = f / FaceGrid;
                var uv = grid.Select(g => new Vector2((col + g.x) / FaceGrid, (FaceGrid - 1 - row + g.y) / FaceGrid)).ToArray();
                var mesh = new Mesh { name = "Crowd_Face_" + f };
                mesh.vertices = points;
                mesh.normals = normals;
                mesh.uv = uv;
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateBounds();
                meshes[f] = mesh;
            }
            return meshes;
        }

        private static void SetList(SerializedObject so, string field, Object[] items)
        {
            var list = so.FindProperty(field);
            if (list == null) return;
            list.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }

        // An Audio/SFX clip by its file name (the .wav).
        private static AudioClip Clip(string name)
        {
            foreach (var guid in AssetDatabase.FindAssets(name + " t:AudioClip"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(path) == name && path.EndsWith(".wav"))
                    return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            }
            return null;
        }

        private static void MakeFolders(string assetPath)
        {
            var folder = System.IO.Path.GetDirectoryName(assetPath)?.Replace('\\', '/');
            if (string.IsNullOrEmpty(folder) || AssetDatabase.IsValidFolder(folder)) return;
            MakeFolders(folder);
            AssetDatabase.CreateFolder(System.IO.Path.GetDirectoryName(folder)?.Replace('\\', '/'), System.IO.Path.GetFileName(folder));
        }

        // Copies Sparring Round's settings into Boxing Gate's fields of the same name and type: all of them when the gate
        // is new, else only empty references (hand changes stay).
        private static int CopyFrom(SerializedObject from, SerializedObject to, bool all)
        {
            int copied = 0;
            var names = new List<string>();
            var walk = to.GetIterator();
            for (bool enter = true; walk.NextVisible(enter); enter = false)
                if (walk.name != "m_Script") names.Add(walk.propertyPath);
            foreach (var name in names)
            {
                var it = to.FindProperty(name);
                var source = from.FindProperty(name);
                if (source == null || source.propertyType != it.propertyType || source.type != it.type) continue;
                bool empty = it.propertyType == SerializedPropertyType.ObjectReference && it.objectReferenceValue == null ||
                             it.isArray && it.propertyType == SerializedPropertyType.Generic && it.arraySize == 0;
                if (!all && !empty) continue;
                if (!to.CopyFromSerializedPropertyIfDifferent(source)) continue;
                copied++;
            }
            return copied;
        }

        // ---------------------------------------------------------------- GAMESTAGES

        [MenuItem(UseItem)]
        public static void UseForGate2() => SwapGate2(GatePath, BoxingYaw, "Boxing Gate For Gate 2", true);

        [MenuItem(BackItem)]
        public static void BackToBowling() => SwapGate2(BowlingPath, BowlingYaw, "Gate 2 Back To Bowling", false);

        [MenuItem(UseItem, true)]
        [MenuItem(BackItem, true)]
        private static bool CanSwap() => !EditorApplication.isPlaying;

        // Path 2 ON spawns this stage and faces the player this way.
        private static void SwapGate2(string stagePath, float yaw, string undoName, bool makeStates)
        {
            if (EditorApplication.isPlaying) { Debug.LogError($"{Log} Stop play mode first; nothing changed."); return; }
            var stage = AssetDatabase.LoadAssetAtPath<GameObject>(stagePath);
            if (stage == null)
            {
                Debug.LogError($"{Log} No {stagePath}" + (makeStates ? " (run Set Up Boxing Gate first)" : "") + "; nothing changed.");
                return;
            }
            var gs = FindStages();
            if (gs == null) return;
            if (gs.Fsm.GetState(On2) == null)
            {
                if (!makeStates)
                {
                    Debug.LogError($"{Log} GAMESTAGES has no '{On2}'; nothing changed.", gs);
                    return;
                }
                // Gate 2's states (Clean for Path 2, Path 2 Holder, Path 2 ON, next2) come from the bowling menu.
                Game.Bowling.EditorTools.Gate2BowlingMenu.UseBowling();
                if (gs.Fsm.GetState(On2) == null) return;
            }
            var on2 = gs.Fsm.GetState(On2);
            on2.LoadActions();
            if (on2.ActionData.ActionCount != on2.Actions.Length)
            {
                Debug.LogError($"{Log} GAMESTAGES '{On2}' has {on2.ActionData.ActionCount} actions saved but only " +
                               $"{on2.Actions.Length} loaded; nothing changed.", gs);
                return;
            }
            var spawn = on2.Actions.OfType<CreateObject>().FirstOrDefault();
            var move = on2.Actions.OfType<TeleportPlayer>().FirstOrDefault();
            if (spawn == null)
            {
                Debug.LogError($"{Log} '{On2}' has no Create Object; nothing changed.", gs);
                return;
            }

            Undo.RecordObject(gs, undoName);
            var changes = new List<string>();
            if (spawn.gameObject == null || spawn.gameObject.UseVariable || spawn.gameObject.Value != stage)
            {
                spawn.gameObject = new FsmGameObject { Value = stage };
                changes.Add($"spawns {stage.name}");
            }
            if (move != null && (move.yAngle == null || move.yAngle.UseVariable || !Mathf.Approximately(move.yAngle.Value, yaw)))
            {
                move.yAngle = new FsmFloat { Value = yaw };
                move.turn = new FsmBool { Value = true };
                changes.Add($"player faces {yaw:0}");
            }
            if (changes.Count == 0)
            {
                Debug.Log($"{Log} '{On2}' already spawns {stage.name}.", gs);
                return;
            }
            on2.SaveActions();
            EditorUtility.SetDirty(gs);
            EditorSceneManager.MarkSceneDirty(gs.gameObject.scene);
            Debug.Log($"{Log} '{On2}': {string.Join(", ", changes)}. Save the scene.", gs);
        }

        // ---------------------------------------------------------------- helpers

        private static PlayMakerFSM FindStages()
        {
            var gs = Object.FindObjectsByType<PlayMakerFSM>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(f => f.FsmName == StagesFsm && f.gameObject.scene.IsValid());
            if (gs == null)
            {
                Debug.LogError($"{Log} No GAMESTAGES FSM in the open scene (open 2 Game Scene).");
                return null;
            }
            if (!gs.Fsm.Initialized) gs.Fsm.Init(gs);
            return gs;
        }

        private static Bounds Bounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            return b;
        }

        private static Transform FindChild(Transform root, string childName)
        {
            if (root.name == childName) return root;
            foreach (Transform child in root)
            {
                var found = FindChild(child, childName);
                if (found != null) return found;
            }
            return null;
        }
    }
}
