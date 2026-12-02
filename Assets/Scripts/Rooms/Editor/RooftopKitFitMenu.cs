using System.Collections.Generic;
using System.IO;
using System.Linq;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using HutongGames.PlayMaker.TweenEnums;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// The old rooftop's gate pieces fitted to the kit rooftop (user 2026-12-01: "rooftop appears in 2 stages, 1 is
    /// tutorial stage and 2 is defend pumpkin tree stage. in tutorial stage, 3 paths are blocked with gate stones, in
    /// defend pumpkin tree stage, 4 paths blocked by a stone pumpkin gates, those gates would break down when time comes,
    /// so, maybe let just re-use the stones and gates for now, re-scale them, make them fit with the new rooftop kit").
    /// Tools > 429 Game > Rooftop > Fit Old Gates To Kit Rooftop. Re-runnable: every number comes from the old rooftop
    /// (Rooftop_Base_Z) or the constants below, so a second run changes nothing.
    /// - The 4 stone pumpkin gates (round gate, its bars, the stone pumpkin, with their trigger and bug spawner) stand in
    ///   the plaza's 4 arm mouths, as on the old rooftop (it had them at the plaza's edge), 1.35x so they fill the 5.6 m
    ///   gaps in the plaza's battlements. They still rise at Whack 6 (now from right under the floor) and break 31 s after
    ///   the seal; their broken pieces are 1.35x too (Prefabs/Items/Broken_Stuffs/Kit). Each spawner's torches stand on the
    ///   battlement ends beside its gate.
    /// - The 3 gate stones of the tutorial (Stone_Cube_Dice 1-3, the seed locks) fill the same mouths: 5.5 m copies
    ///   (Prefabs/Items/Kit) with their price board at eye height. Their spots are in 2 Game Scene: this moves them (and
    ///   Use Kit / Use Old Rooftop swap them), so the scene must be saved.
    /// - The seal (Rooftop_Base_Z_Lid) shrinks into the ring stage: 1.52 m round, 2 cm proud, on the tree's spot.
    /// - The user's bars in the kit gates (2026-12-01, by hand): one group per gate (Gate North Bars ...), iron, with their
    ///   own UVs (they were the stone cube stretched 19 times). The south gate's bars are the back road's end wall: they
    ///   sink for the road and come back after.
    /// - The roof breaking (Info, End): the kit's looks go at once (Show Renderers), as the old model did; its floor still
    ///   holds the player until the rooftop is gone.
    /// - The floor cubes wear 4 copies of their mesh with the floor texture shifted, so the same crack stars don't sit at
    ///   the same spot on every 8 m cube (run it again after a Block_0 re-export).
    /// </summary>
    public static class RooftopKitFitMenu
    {
        private const string OldRooftop = "Assets/Prefabs/Bases/Rooftop_Base_Z.prefab";
        private const string KitRooftop = "Assets/Prefabs/Bases/Rooftop_Base_Kit.prefab";
        private const string KitPieces = "Assets/Prefabs/Rooftop/Kit/Rooftop_Kit_";
        private const string KitModels = "Assets/Models/Rooftop/Kit/";
        private const string DropFolder = "Assets/Prefabs/Items/Broken_Stuffs/Kit";
        private const string StoneFolder = "Assets/Prefabs/Items/Kit";
        private const string IronMat = "Assets/Materials/Bedroom_Metal_Mat.mat";
        private const string FloorMat = "Assets/Materials/Rooftop_Kit_Floor_Mat.mat";   // the kit's own floor (2026-12-02)

        public const float GateScale = 1.35f;   // the round gate (4.16 m) fills the plaza's 5.6 m arm mouths
        public const float Mouth = 7.47f;       // the plaza battlements' middle line (1 m thick, outer face on the 7.97 m edge)
        private const float MouthHalf = 2.8f;    // the battlement ends either side of a mouth
        private const float LidRadius = 1.52f;   // inside the ring stage's inner rim (1.6 m at its 0.8 scale)
        private const float LidProud = 0.02f;
        public const float StoneSize = 5.5f;    // a gate stone fills its 5.6 m mouth (the player is 0.24 m wide)
        private const float StoneEye = 1.6f;     // the stone's price board, at eye height in front of its face
        private const float StoneFace = 8.0f;    // the stone's face toward the plaza: on the plaza's edge
        private const float BarSinkDepth = 5.9f; // the south bars (5.7 m) go right under the floor for the back road
        private const float WallRepeat = 6.4f;   // the wall texture repeats every 6.4 m (as the kit's export)

        // The 4 gates: id, the arm they close, their bug spawner.
        private static readonly (string id, Vector3 dir, string spawner)[] Gates =
        {
            ("000", Vector3.forward, "Spider_Gate_Spawn"),
            ("001", Vector3.left, "Flea_Gate_Spawn"),
            ("002", Vector3.back, "Roach_Gate_Spawn"),
            ("003", Vector3.right, "Tick_Gate_Spawn"),
        };

        [MenuItem("Tools/429 Game/Rooftop/Fit Old Gates To Kit Rooftop")]
        public static void Fit()
        {
            var notes = new List<string>();
            var root = PrefabUtility.LoadPrefabContents(KitRooftop);
            try
            {
                if (!FitPrefab(root, notes)) return;
                PrefabUtility.SaveAsPrefabAsset(root, KitRooftop);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            // The gate stones are made by spots in 2 Game Scene: only when the scene makes the kit rooftop.
            if (SceneUsesKit()) StonesInScene(true, notes);
            else notes.Add("the scene makes the old rooftop: gate stones left as they are (Use Kit Rooftop moves them)");
            Debug.Log("[Kit Rooftop] Old gates fitted to the kit:\n" + string.Join("\n", notes));
        }

        [MenuItem("Tools/429 Game/Rooftop/Fit Old Gates To Kit Rooftop", true)]
        private static bool CanFit() => !EditorApplication.isPlayingOrWillChangePlaymode;

        /// <summary>Everything in the kit rooftop prefab (open with LoadPrefabContents; the caller saves it).</summary>
        public static bool FitPrefab(GameObject root, List<string> notes)
        {
            var kit = root.transform.Find("Rooftop Kit");
            if (kit == null)
            {
                Debug.LogError("[Kit Rooftop] No Rooftop Kit in " + root.name + ": nothing changed.");
                return false;
            }
            var old = OldRooftopNumbers();
            FitGates(root, kit, old, notes);
            FitLid(root, old, notes);
            FitBars(root, kit, notes);
            RoofBreakHidesKit(root, kit, notes);
            FloorVariety(kit, notes);
            return true;
        }

        // ---- What the old rooftop has (each run starts from it) ----

        private class OldNumbers
        {
            public readonly Dictionary<string, (Vector3 pos, Quaternion rot, Vector3 scale)> top = new();
            public Vector3 lidPos, lidScale;
        }

        private static OldNumbers OldRooftopNumbers()
        {
            var numbers = new OldNumbers();
            var old = PrefabUtility.LoadPrefabContents(OldRooftop);
            try
            {
                foreach (Transform t in old.transform) numbers.top[t.name] = (t.localPosition, t.localRotation, t.localScale);
                var lid = Find(old, "Rooftop_Base_Z_Lid");
                numbers.lidPos = lid.localPosition;
                numbers.lidScale = lid.localScale;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(old);
            }
            return numbers;
        }

        // ---- The 4 stone pumpkin gates into the plaza's arm mouths ----

        private static void FitGates(GameObject root, Transform kit, OldNumbers old, List<string> notes)
        {
            var space = root.transform;
            var roundDrop = ScaledCopy("Assets/Prefabs/Items/Broken_Stuffs/Round_Gate.000_Drop.prefab", DropFolder + "/Round_Gate.000_Drop Kit.prefab", GateScale);
            var stoneDrop = ScaledCopy("Assets/Prefabs/Items/Broken_Stuffs/Stone_Pumpkin_Gate.000_Drop.prefab", DropFolder + "/Stone_Pumpkin_Gate.000_Drop Kit.prefab", GateScale);
            foreach (var g in Gates)
            {
                var stone = space.Find("Stone_Pumpkin_Gate." + g.id);
                var trigger = space.Find("Gate." + g.id + "_Trigger");
                var spawner = space.Find(g.spawner);
                var round = stone != null ? stone.Find("Round_Gate." + g.id) : null;
                if (stone == null || trigger == null || spawner == null || round == null)
                {
                    notes.Add("WARNING: gate " + g.id + " is missing a part: left as it is");
                    continue;
                }
                var group = new[] { stone, trigger, spawner };
                foreach (var t in group)
                {
                    var o = old.top[t.name];
                    t.localPosition = o.pos;
                    t.localRotation = o.rot;
                    t.localScale = o.scale;
                }
                // Bigger round the stone pumpkin's own pivot, then up so the round gate still stands on the floor.
                float floorY = space.InverseTransformPoint(round.position).y;
                stone.localScale = old.top[stone.name].scale * GateScale;
                stone.localPosition += Vector3.up * (floorY - space.InverseTransformPoint(round.position).y);
                // Along its arm into the mouth (the round gate's middle on the battlements' middle line).
                float along = Vector3.Dot(space.InverseTransformPoint(round.position), g.dir);
                var by = g.dir * (Mouth - along);
                foreach (var t in group) t.localPosition += by;
                float top = BoundsIn(space, stone.gameObject).max.y;
                GateFsm(stone, top, notes);
                Created(stone.Find("Round_Gate." + g.id + "_Drop_Pos"), roundDrop);
                Created(stone.Find("Stone_Pumpkin_Gate." + g.id + "_Drop_Pos"), stoneDrop);
                Torches(space, kit, spawner, g.dir);
                IdleSpots(space, kit, spawner);
                notes.Add($"gate {g.id} ({g.spawner}): {GateScale}x in the mouth {Mouth} m out, {top:0.0} m tall");
            }
        }

        // The stone pumpkin's own FSM: its slow breathing scale and its rise at Open Up, for the bigger gate.
        private static void GateFsm(Transform stone, float top, List<string> notes)
        {
            var fsm = stone.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Health");
            var state = fsm != null ? Init(fsm).States.FirstOrDefault(s => s.Name == "Scale") : null;
            if (state == null)
            {
                notes.Add("WARNING: " + stone.name + " has no Health FSM state Scale");
                return;
            }
            state.LoadActions();
            // It comes up out of the floor at Open Up: from right under it (the old one rose 3.41 m, its top still
            // showing). The offset is in its own space, which is GateScale times bigger now.
            float rise = Mathf.Ceil(top * 10f) / 10f + 0.1f;
            foreach (var a in state.Actions)
            {
                // It breathes between its own size and 1 % more (the old one: 1 -> 1.01).
                if (a is TweenScale ts && ts.toOptions == ScaleOptions.LocalScale)
                    ts.toScale.Value = stone.localScale * 1.01f;
                if (a is TweenPosition tp && tp.fromOption == PositionOptions.LocalOffset)
                    tp.fromPosition.Value = Vector3.down * (rise / stone.localScale.y);
            }
            state.SaveActions();
            EditorUtility.SetDirty(fsm);
        }

        // A drop spot makes the bigger gate's broken pieces.
        private static void Created(Transform dropPos, GameObject prefab)
        {
            if (dropPos == null || prefab == null) return;
            foreach (var fsm in dropPos.GetComponents<PlayMakerFSM>())
            {
                foreach (var state in Init(fsm).States)
                {
                    state.LoadActions();
                    bool edit = false;
                    foreach (var create in state.Actions.OfType<CreateObject>())
                    {
                        if (create.gameObject.Value == prefab) continue;
                        create.gameObject.Value = prefab;
                        edit = true;
                    }
                    if (!edit) continue;
                    state.SaveActions();
                    EditorUtility.SetDirty(fsm);
                }
            }
        }

        // The spawner's torches (and its candles) on the battlement ends either side of its gate.
        private static void Torches(Transform space, Transform kit, Transform spawner, Vector3 dir)
        {
            var across = Vector3.Cross(Vector3.up, dir);
            foreach (Transform t in spawner)
            {
                bool torch = t.name.StartsWith("Torch "), candle = t.name.StartsWith("CandleFlame ");
                if (!torch && !candle) continue;
                var p = space.InverseTransformPoint(t.position);
                float side = Mathf.Sign(Vector3.Dot(p, across));
                var spot = dir * Mouth + across * side * (MouthHalf + 0.5f);
                spot.y = TopAt(space, kit, spot) + (candle ? 0.4f : 0.05f);
                t.position = space.TransformPoint(spot);
            }
        }

        // Where bugs wait: the ones that sat on the old gate's low walls go to the floor (the kit has no walls there).
        private static void IdleSpots(Transform space, Transform kit, Transform spawner)
        {
            foreach (var t in spawner.GetComponentsInChildren<Transform>(true))
            {
                if (!t.name.StartsWith("IdleSpawn")) continue;
                var p = space.InverseTransformPoint(t.position);
                if (p.y < 1f) continue;
                p.y = 0.29f;
                t.position = space.TransformPoint(p);
            }
        }

        // The top of the kit's walls (battlements, gates) straight under a spot, or the floor (0).
        private static float TopAt(Transform space, Transform kit, Vector3 spot)
        {
            float top = 0f;
            int wall = LayerMask.NameToLayer("Wall");
            foreach (var f in kit.GetComponentsInChildren<MeshFilter>(true))
            {
                if (f.sharedMesh == null || f.gameObject.layer != wall) continue;
                var m = space.worldToLocalMatrix * f.transform.localToWorldMatrix;
                var vs = f.sharedMesh.vertices;
                var tris = f.sharedMesh.triangles;
                for (int i = 0; i < tris.Length; i += 3)
                {
                    Vector3 a = m.MultiplyPoint3x4(vs[tris[i]]), b = m.MultiplyPoint3x4(vs[tris[i + 1]]), c = m.MultiplyPoint3x4(vs[tris[i + 2]]);
                    // The triangle's height over the spot, if the spot is over it (seen from above).
                    float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
                    if (Mathf.Abs(d) < 1e-6f) continue;
                    float w1 = ((b.z - c.z) * (spot.x - c.x) + (c.x - b.x) * (spot.z - c.z)) / d;
                    float w2 = ((c.z - a.z) * (spot.x - c.x) + (a.x - c.x) * (spot.z - c.z)) / d;
                    if (w1 < 0f || w2 < 0f || w1 + w2 > 1f) continue;
                    top = Mathf.Max(top, w1 * a.y + w2 * b.y + (1f - w1 - w2) * c.y);
                }
            }
            return top;
        }

        // ---- The seal into the ring stage ----

        private static void FitLid(GameObject root, OldNumbers old, List<string> notes)
        {
            var lid = Find(root, "Rooftop_Base_Z_Lid");
            if (lid == null)
            {
                notes.Add("WARNING: no Rooftop_Base_Z_Lid");
                return;
            }
            // Measured in the pose the rooftop has in the game (the end of its COME), on a copy of the old rooftop.
            Vector3 pos, scale;
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var copy = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(OldRooftop), scene);
                var animator = copy.GetComponent<Animator>();
                var clip = animator.runtimeAnimatorController.animationClips[0];
                clip.SampleAnimation(copy, clip.length);
                var l = Find(copy, "Rooftop_Base_Z_Lid");
                l.localPosition = old.lidPos;
                l.localScale = old.lidScale;
                var (centre, radius, top) = LidShape(copy.transform, l);
                l.localScale = old.lidScale * (LidRadius / radius);
                (centre, radius, top) = LidShape(copy.transform, l);
                var move = new Vector3(-centre.x, LidProud - top, -centre.z);
                l.localPosition += l.parent.InverseTransformVector(copy.transform.TransformVector(move));
                (centre, radius, top) = LidShape(copy.transform, l);
                pos = l.localPosition;
                scale = l.localScale;
                notes.Add($"seal: {radius:0.00} m round, top {top:0.000} m, middle ({centre.x:0.00}, {centre.z:0.00})");
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
            lid.localPosition = pos;
            lid.localScale = scale;
            var drop = ScaledCopy("Assets/Prefabs/Items/Broken_Stuffs/Rooftop_Base_Z_Lid_Drop.prefab",
                DropFolder + "/Rooftop_Base_Z_Lid_Drop Kit.prefab", scale.x / old.lidScale.x);
            Created(lid.Find("Lid_Drop_Pos"), drop);
        }

        // The seal's middle and radius along the floor and its top, in the rooftop's space.
        private static (Vector3 centre, float radius, float top) LidShape(Transform space, Transform lid)
        {
            var m = space.worldToLocalMatrix * lid.localToWorldMatrix;
            var vs = lid.GetComponent<MeshFilter>().sharedMesh.vertices.Select(v => m.MultiplyPoint3x4(v)).ToList();
            float minX = vs.Min(v => v.x), maxX = vs.Max(v => v.x), minZ = vs.Min(v => v.z), maxZ = vs.Max(v => v.z);
            var centre = new Vector3((minX + maxX) / 2f, 0f, (minZ + maxZ) / 2f);
            float radius = vs.Max(v => new Vector2(v.x - centre.x, v.z - centre.z).magnitude);
            return (centre, radius, vs.Max(v => v.y));
        }

        // ---- The user's bars in the kit gates ----

        private static void FitBars(GameObject root, Transform kit, List<string> notes)
        {
            var bar = BarMesh();
            var iron = AssetDatabase.LoadAssetAtPath<Material>(IronMat);
            Transform southBars = null;
            foreach (var gate in kit.Cast<Transform>().Where(t => IsPieceOf(t, "Gate")).ToList())
            {
                string arm = gate.name.StartsWith("Gate ") ? gate.name.Substring(5) : gate.name;
                var box = BoundsIn(kit, gate.gameObject);
                box.Expand(new Vector3(0.2f, 4f, 0.2f));
                var bars = kit.GetComponentsInChildren<Transform>(true)
                    .Where(t => IsPieceOf(t, "Cube_1") && t.localScale.x < 0.3f && t.localScale.y > 1f &&
                                box.Contains(kit.InverseTransformPoint(t.position)))
                    .ToList();
                if (bars.Count == 0) continue;
                var group = kit.Find("Gate " + arm + " Bars");
                if (group == null)
                {
                    group = new GameObject("Gate " + arm + " Bars").transform;
                    group.SetParent(kit, false);
                    group.localPosition = gate.localPosition;
                    group.localRotation = gate.localRotation;
                    group.gameObject.layer = gate.gameObject.layer;
                }
                var across = gate.localRotation * Vector3.right;
                int n = 0;
                foreach (var b in bars.OrderBy(t => Vector3.Dot(kit.InverseTransformPoint(t.position), across)))
                {
                    if (b.parent != group) b.SetParent(group, true);
                    b.name = "Bar " + ++n;
                    var look = b.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault();
                    if (look == null) continue;
                    look.sharedMesh = bar;
                    var r = look.GetComponent<MeshRenderer>();
                    if (r != null && iron != null) r.sharedMaterials = new[] { iron };
                }
                if (arm == "South") southBars = group;
                notes.Add($"{group.name}: {n} iron bars, own UVs");
            }
            // The back road opens the start arm's far end: the south gate's bars sink for the road, back after.
            var runner = root.GetComponent("BackRoadRunner");
            if (runner != null && southBars != null)
            {
                var so = new SerializedObject(runner);
                so.FindProperty("endWallPiece").objectReferenceValue = southBars;
                so.FindProperty("sinkDepth").floatValue = BarSinkDepth;
                so.ApplyModifiedPropertiesWithoutUndo();
                notes.Add($"back road: its end wall is {southBars.name} (sinks {BarSinkDepth} m)");
            }
        }

        // The kit's stone cube with UVs for a bar (0.135 x 2.6 x 0.135 of it): the wall texture's size on every face.
        private static Mesh BarMesh()
        {
            var cube = AssetDatabase.LoadAssetAtPath<GameObject>(KitPieces + "Cube_1.prefab").GetComponentInChildren<MeshFilter>().sharedMesh;
            var m = Object.Instantiate(cube);
            m.name = "Rooftop_Kit_Bar";
            var size = new Vector3(0.135f, 2.6f, 0.135f);
            var vs = m.vertices;
            var ns = m.normals;
            var uv = new Vector2[vs.Length];
            for (int i = 0; i < vs.Length; i++)
            {
                var p = Vector3.Scale(vs[i], size);
                var n = ns[i];
                float ax = Mathf.Abs(n.x), ay = Mathf.Abs(n.y), az = Mathf.Abs(n.z);
                if (ax >= ay && ax >= az) uv[i] = new Vector2(n.x > 0 ? p.z : -p.z, p.y);
                else if (az >= ay) uv[i] = new Vector2(n.z > 0 ? -p.x : p.x, p.y);
                else uv[i] = new Vector2(p.x, p.z);
                uv[i] /= WallRepeat;
            }
            m.uv = uv;
            m.RecalculateTangents();
            return SaveMesh(m, KitModels + "Rooftop_Kit_Bar.asset");
        }

        // ---- The roof breaking ----

        private static void RoofBreakHidesKit(GameObject root, Transform kit, List<string> notes)
        {
            var info = root.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Info");
            var end = info != null ? Init(info).States.FirstOrDefault(s => s.Name == "End") : null;
            if (end == null)
            {
                notes.Add("WARNING: no Info FSM state End");
                return;
            }
            end.LoadActions();
            if (end.Actions.OfType<ShowRenderers>().Any())
            {
                notes.Add("roof break: already hides the kit");
                return;
            }
            var hide = new ShowRenderers();
            hide.Reset();
            hide.gameObject = new FsmOwnerDefault
            {
                OwnerOption = OwnerDefaultOption.SpecifyGameObject,
                GameObject = new FsmGameObject { Value = kit.gameObject },
            };
            hide.show = false;
            // Right after the old model goes (ActivateGameObject Rooftop_Base_Z off).
            var actions = end.Actions.ToList();
            int at = actions.FindIndex(a => a is ActivateGameObject ago && ago.gameObject.GameObject.Value != null &&
                                            ago.gameObject.GameObject.Value.name == "Rooftop_Base_Z" && !ago.activate.Value);
            actions.Insert(at + 1, hide);
            end.Actions = actions.ToArray();
            end.SaveActions();
            EditorUtility.SetDirty(info);
            notes.Add("roof break (Info, End): the kit's looks go with the old model");
        }

        // ---- The floor cubes' texture ----

        // Floor UVs laid in the kit's own space (2026-12-02 evening; user, showing the old rooftop floor: "Try like this,
        // but repaint so everything feel make sense more with the ring at the center", then "The center and arm path does
        // not fit cleanly together", "not good enough"). The plaza (the 4 cubes round the ring stage) wears
        // Rooftop_Kit_Plaza_Mat: ONE texture of the whole 16 m plaza with the ring in its middle (round paving, a threshold
        // stone in each mouth), laid on a seamless Plaza Cover (PlazaCover) so the cubes' seams, bevels and joint strips
        // no longer cut the rings; the cubes' own tops get the same UVs underneath. Every other floor cube wears the kit
        // floor tile (8 m; 5 rows of 1.6 m plates along u) with the rows ACROSS its arm, so the arms read as paths to the
        // ring and butt onto the thresholds; each cube is turned 180 degrees and/or slid along its rows for variety. One
        // mesh per cube (Models/Rooftop/Kit/Rooftop_Kit_Block_0_At_<x>_<z>.asset, x/z = metres from the ring, m = minus).
        // Re-run after moving floor cubes by hand (Build Kit Rooftop does; or Fit Old Gates To Kit Rooftop).
        private const string PlazaMat = "Assets/Materials/Rooftop_Kit_Plaza_Mat.mat";
        private const float FloorTile = 8f;      // the kit floor texture: one tile = one 8 m cube
        private const float PlazaSize = 16f;     // the plaza texture: the whole plaza, the ring in its middle
        private const float CoverHole = 2.2f;    // the cover's hole under the ring stage (its outer step reaches 2.25 m)
        private const float CoverLift = 0.004f;  // over the plaza cubes' tops (the ring stage's middle disc is at +1 cm)

        private static void FloorVariety(Transform kit, List<string> notes)
        {
            var floor = kit.Find("Kit Floor");
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(KitPieces + "Block_0.prefab").GetComponentInChildren<MeshFilter>();
            var floorMat = AssetDatabase.LoadAssetAtPath<Material>(FloorMat);
            var plazaMat = AssetDatabase.LoadAssetAtPath<Material>(PlazaMat);
            if (floor == null || source == null || floorMat == null) return;
            var srcMesh = source.sharedMesh;
            int sub = System.Array.IndexOf(source.GetComponent<MeshRenderer>().sharedMaterials, floorMat);
            if (sub < 0) return;
            var ring = kit.Find("Ring Stage");
            var centre = ring != null ? kit.InverseTransformPoint(ring.position) : Vector3.zero;
            var floorVerts = srcMesh.GetTriangles(sub).Distinct().ToArray();
            var verts = srcMesh.vertices;
            int n = 0, plaza = 0;
            foreach (var f in floor.GetComponentsInChildren<MeshFilter>(true))
            {
                // Every floor cube: the kit piece's model, an earlier look of it (Rooftop_Kit_Block_0_*), or the Block_0
                // model dragged in on its own (the user's arm ends past the N/E/W gates, 2026-12-01).
                var had = f.sharedMesh;
                if (had == null || had.vertexCount != srcMesh.vertexCount ||
                    (had != srcMesh && !had.name.StartsWith("Rooftop_Kit_Block_0_"))) continue;
                var r = f.GetComponent<MeshRenderer>();
                if (r == null) continue;
                var cube = kit.InverseTransformPoint(f.transform.position) - centre;
                bool isPlaza = plazaMat != null && Mathf.Abs(cube.x) < FloorTile && Mathf.Abs(cube.z) < FloorTile;
                int gx = Mathf.RoundToInt(cube.x), gz = Mathf.RoundToInt(cube.z);
                int hash = ((gx * 73856093) ^ (gz * 19349663)) & 0x7fffffff;
                var m = Object.Instantiate(srcMesh);
                m.name = $"Rooftop_Kit_Block_0_At_{(gx < 0 ? "m" + -gx : gx.ToString())}_{(gz < 0 ? "m" + -gz : gz.ToString())}";
                var uv = m.uv;
                foreach (var i in floorVerts)
                {
                    var p = kit.InverseTransformPoint(f.transform.TransformPoint(verts[i])) - centre;
                    uv[i] = isPlaza ? PlazaUV(p) : ArmUV(p, cube, hash);
                }
                m.uv = uv;
                m.RecalculateTangents();
                f.sharedMesh = SaveMesh(m, KitModels + m.name + ".asset");
                var mats = r.sharedMaterials;
                if (sub < mats.Length)
                {
                    mats[sub] = isPlaza ? plazaMat : floorMat;
                    r.sharedMaterials = mats;
                }
                n++;
                if (isPlaza) plaza++;
            }
            notes.Add($"floor: {n} cubes laid from kit space ({plaza} plaza cubes, the rest rows across their arm)");
            if (plaza > 0) PlazaCover(kit, centre, plazaMat, floor, notes);
        }

        // One seamless surface over the plaza: 16 x 16 m with a hole under the ring stage, 4 mm over the cubes' tops,
        // the plaza texture laid as on the cubes. No collider: the cubes' boxes stay the floor (teleport, NavMesh bake
        // from colliders); the roof break hides it with the rest of the kit.
        private static void PlazaCover(Transform kit, Vector3 centre, Material mat, Transform floor, List<string> notes)
        {
            const int segments = 64;                 // 5.6 degrees each: the square's corners (45 deg) are on a ray
            float half = PlazaSize / 2f;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (int i = 0; i < segments; i++)
            {
                float a0 = i * Mathf.PI * 2f / segments, a1 = (i + 1) * Mathf.PI * 2f / segments;
                var d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
                var d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                var quad = new[]
                {
                    d0 * CoverHole, d0 * (half / Mathf.Max(Mathf.Abs(d0.x), Mathf.Abs(d0.z))),
                    d1 * (half / Mathf.Max(Mathf.Abs(d1.x), Mathf.Abs(d1.z))), d1 * CoverHole,
                };
                int k = verts.Count;
                foreach (var v in quad)
                {
                    verts.Add(v);
                    uvs.Add(PlazaUV(v));
                }
                // Facing up (as Joints does it).
                if (Vector3.Cross(quad[1] - quad[0], quad[2] - quad[0]).y > 0f)
                    tris.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
                else tris.AddRange(new[] { k, k + 2, k + 1, k, k + 3, k + 2 });
            }
            var mesh = new Mesh { name = "Rooftop_Kit_Plaza_Cover" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            mesh = SaveMesh(mesh, KitModels + "Rooftop_Kit_Plaza_Cover.asset");
            var cover = kit.Find("Plaza Cover");
            if (cover == null)
            {
                cover = new GameObject("Plaza Cover").transform;
                cover.SetParent(kit, false);
            }
            cover.localPosition = centre + Vector3.up * CoverLift;
            cover.localRotation = Quaternion.identity;
            cover.localScale = Vector3.one;
            cover.gameObject.layer = floor.childCount > 0 ? floor.GetChild(0).gameObject.layer : floor.gameObject.layer;
            var mf = cover.GetComponent<MeshFilter>();          // (no ??: Unity's fake-null components)
            if (mf == null) mf = cover.gameObject.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var r = cover.GetComponent<MeshRenderer>();
            if (r == null) r = cover.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = true;
            notes.Add($"plaza cover: one {PlazaSize:0} m surface over the plaza cubes ({tris.Count / 3} triangles, hole {CoverHole} m under the ring stage)");
        }

        // The plaza texture covers the whole plaza with the ring in its middle (p = metres from the ring).
        private static Vector2 PlazaUV(Vector3 p) => new Vector2(p.x + PlazaSize / 2f, p.z + PlazaSize / 2f) / PlazaSize;

        // The floor tile's plate rows run along u: an arm along x gets u along z (rows across it), and the other way round.
        private static Vector2 ArmUV(Vector3 p, Vector3 cube, int hash)
        {
            var ab = Mathf.Abs(cube.x) > Mathf.Abs(cube.z) ? new Vector2(p.z, -p.x) : new Vector2(p.x, p.z);
            if ((hash & 1) != 0) ab = -ab;                                          // turned 180 degrees
            ab += new Vector2(((hash >> 1) & 3) * 2f, ((hash >> 3) & 1) * 3.2f);    // slid along its rows / by 2 rows (1.6 m)
            return ab / FloorTile;
        }

        // ---- The gate stones in 2 Game Scene ----

        // Spot (under -GAMESTAGES/Fairy_Pos), its stone, and where it stood: the old rooftop, the kit before today, the kit now.
        private static readonly (string spot, int stone, Vector3 old, Vector3 kitBefore, Vector3 kit)[] Stones =
        {
            ("Fairy_Pos/Stone_Cube_Dice_Pos_1", 1, new Vector3(-6.51f, 1.17f, -0.02f), new Vector3(-9f, 1.17f, 0f), new Vector3(-(StoneFace + StoneSize / 2f), StoneSize / 2f - 0.08f, 0f)),
            ("Fairy_Pos/Stone_Cube_Dice_Pos_2", 2, new Vector3(6.5f, 1.17f, 0.05f), new Vector3(9f, 1.17f, 0f), new Vector3(StoneFace + StoneSize / 2f, StoneSize / 2f - 0.08f, 0f)),
            ("Fairy_Pos/Stone_Cube_Dice_Pos_3", 3, new Vector3(-0.049f, 1.16476071f, 6.57f), new Vector3(0f, 1.16476071f, 9f), new Vector3(0f, StoneSize / 2f - 0.08f, StoneFace + StoneSize / 2f)),
        };

        private static string StonePath(int n) => $"Assets/Prefabs/Items/Stone_Cube_Dice {n}.prefab";
        private static string KitStonePath(int n) => $"{StoneFolder}/Stone_Cube_Dice {n} Kit.prefab";

        /// <summary>
        /// The 3 gate stones' spots and prefabs in the open scene for the kit rooftop (5.5 m stones in the arm mouths) or
        /// the old one. Spots moved by hand (none of the known places) are left alone. Marks the scene changed.
        /// </summary>
        public static int StonesInScene(bool kit, List<string> notes)
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            int changed = 0;
            foreach (var s in Stones)
            {
                var spot = Resources.FindObjectsOfTypeAll<Transform>().FirstOrDefault(t =>
                    t.gameObject.scene == scene && t.hideFlags == HideFlags.None && PathOf(t).EndsWith("/" + s.spot));
                if (spot == null)
                {
                    notes.Add("WARNING: no " + s.spot + " in " + scene.name);
                    continue;
                }
                var want = kit ? s.kit : s.old;
                bool known = new[] { s.old, s.kitBefore, s.kit }.Any(p => (spot.localPosition - p).sqrMagnitude < 1e-4f);
                if (!known) notes.Add($"{s.spot} was moved by hand ({spot.localPosition:F2}): left there");
                else if ((spot.localPosition - want).sqrMagnitude > 1e-8f)
                {
                    Undo.RecordObject(spot, "Gate stones");
                    spot.localPosition = want;
                    changed++;
                }
                var stone = kit ? KitStone(s.stone) : AssetDatabase.LoadAssetAtPath<GameObject>(StonePath(s.stone));
                var other = AssetDatabase.LoadAssetAtPath<GameObject>(kit ? StonePath(s.stone) : KitStonePath(s.stone));
                foreach (var fsm in spot.GetComponents<PlayMakerFSM>())
                {
                    foreach (var state in Init(fsm).States)
                    {
                        state.LoadActions();
                        bool edit = false;
                        foreach (var create in state.Actions.OfType<CreateObject>())
                        {
                            if (stone == null || create.gameObject.Value == stone || create.gameObject.Value != other) continue;
                            create.gameObject.Value = stone;
                            edit = true;
                        }
                        if (!edit) continue;
                        Undo.RecordObject(fsm, "Gate stones");
                        state.SaveActions();
                        EditorUtility.SetDirty(fsm);
                        changed++;
                    }
                }
            }
            if (changed > 0) EditorSceneManager.MarkSceneDirty(scene);
            notes.Add($"gate stones: {(kit ? StoneSize + " m kit copies in the arm mouths" : "the old ones at the old spots")} ({changed} change(s){(changed > 0 ? "; save the scene" : "")})");
            return changed;
        }

        // A 5.5 m copy of a gate stone, its price board brought down to eye height in front of its face.
        private static GameObject KitStone(int n)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(StonePath(n));
            if (source == null) return null;
            // Its mesh's size in its own space, times its own scale (1.09), is its size now: k on top of that.
            var size = BoundsIn(source.transform, source).size;
            float k = StoneSize / (Mathf.Max(size.x, size.y, size.z) * source.transform.localScale.x);
            var stone = ScaledCopy(StonePath(n), KitStonePath(n), k);
            var lockPart = stone != null ? stone.GetComponent<Paths.SeedLock>() : null;
            if (lockPart != null)
            {
                var so = new SerializedObject(lockPart);
                var board = so.FindProperty("boardHeight");
                if (board != null && !Mathf.Approximately(board.floatValue, StoneEye - StoneSize))
                {
                    board.floatValue = StoneEye - StoneSize;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    PrefabUtility.SavePrefabAsset(stone);
                }
            }
            return stone;
        }

        private static bool SceneUsesKit()
        {
            var kit = AssetDatabase.LoadAssetAtPath<GameObject>(KitRooftop);
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var spawn = Resources.FindObjectsOfTypeAll<GameObject>()
                .FirstOrDefault(g => g.name == "Rooftop_Base_Pos" && g.scene == scene && g.hideFlags == HideFlags.None);
            if (spawn == null) return false;
            foreach (var fsm in spawn.GetComponents<PlayMakerFSM>())
                foreach (var state in Init(fsm).States)
                {
                    state.LoadActions();
                    if (state.Actions.OfType<CreateObject>().Any(c => c.gameObject.Value == kit)) return true;
                }
            return false;
        }

        // ---- Helpers ----

        // A prefab variant of a prefab, its root scaled k times the original's (made once, rescaled when k changes).
        private static GameObject ScaledCopy(string sourcePath, string copyPath, float k)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);
            if (source == null) return null;
            var want = source.transform.localScale * k;
            var copy = AssetDatabase.LoadAssetAtPath<GameObject>(copyPath);
            if (copy != null)
            {
                if ((copy.transform.localScale - want).sqrMagnitude < 1e-8f) return copy;
                var contents = PrefabUtility.LoadPrefabContents(copyPath);
                try
                {
                    contents.transform.localScale = want;
                    PrefabUtility.SaveAsPrefabAsset(contents, copyPath);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(contents);
                }
                return AssetDatabase.LoadAssetAtPath<GameObject>(copyPath);
            }
            Folder(Path.GetDirectoryName(copyPath).Replace('\\', '/'));
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(source, scene);
                instance.transform.localScale = want;
                return PrefabUtility.SaveAsPrefabAsset(instance, copyPath);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        // Saves a mesh as an asset, or copies it into the one already there (its GUID, and what uses it, kept).
        private static Mesh SaveMesh(Mesh mesh, string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }
            EditorUtility.CopySerialized(mesh, existing);
            existing.name = Path.GetFileNameWithoutExtension(path);
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(mesh);
            return existing;
        }

        private static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            Folder(Path.GetDirectoryName(path).Replace('\\', '/'));
            AssetDatabase.CreateFolder(Path.GetDirectoryName(path).Replace('\\', '/'), Path.GetFileName(path));
        }

        private static Fsm Init(PlayMakerFSM fsm)
        {
            if (!fsm.Fsm.Initialized) fsm.Fsm.Init(fsm);
            return fsm.Fsm;
        }

        private static bool IsPieceOf(Transform t, string piece)
        {
            if (!PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject)) return false;
            var source = PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject);
            return source != null && AssetDatabase.GetAssetPath(source) == KitPieces + piece + ".prefab";
        }

        private static Transform Find(GameObject root, string name) =>
            root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);

        private static string PathOf(Transform t)
        {
            string s = t.name;
            for (var p = t.parent; p != null; p = p.parent) s = p.name + "/" + s;
            return "/" + s;
        }

        // The meshes' box round a GameObject (inactive ones too), in a transform's space.
        private static Bounds BoundsIn(Transform space, GameObject go)
        {
            var bounds = new Bounds();
            bool any = false;
            foreach (var f in go.GetComponentsInChildren<MeshFilter>(true))
            {
                if (f.sharedMesh == null) continue;
                var b = f.sharedMesh.bounds;
                var m = space.worldToLocalMatrix * f.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var p = m.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents,
                        new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
                    if (!any) { bounds = new Bounds(p, Vector3.zero); any = true; }
                    else bounds.Encapsulate(p);
                }
            }
            return bounds;
        }
    }
}
