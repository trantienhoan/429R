using System.Collections.Generic;
using System.Linq;
using HutongGames.PlayMaker.Actions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ComponentUtility = UnityEditorInternal.ComponentUtility;

namespace Game.EditorTools
{
    /// <summary>
    /// The rooftop rebuilt from the user's kit (user 2026-12-01: "Yes, build it"; their layout in
    /// Exports/Remodel/Rooftop_Cubes_Blockout.blend, pieces from Tools > 429 Game > Rooftop > Build Rooftop Kit Prefabs).
    /// Tools > 429 Game > Rooftop > Build Kit Rooftop makes Assets/Prefabs/Bases/Rooftop_Base_Kit.prefab, every time
    /// fresh from today's Rooftop_Base_Z (so its FSMs, spots and the other sessions' changes come along):
    /// - the kit, as the user laid it out: the 2 x 2 plaza of 8 m cubes, the west arm (1 cube, battlements on both sides,
    ///   the gate at its end); the user's answers for the rest: the north and east arms are copies of the west arm, the
    ///   start arm is 3 cubes (to z -32) with battlements on both sides and the user's end battlement, and the 4th (south)
    ///   gate stands at the plaza's south edge;
    /// - today's looks off (the cross model, its battlements, pebbles and wall colliders; the old teleport boxes), the
    ///   kit's floor cubes are the rooftop's teleport area now;
    /// - the 4 monster gates (trigger, round door with its bars and stone pumpkin, spawner with torches, spawn circle and
    ///   idle spots) moved whole into the kit gates: north, west and east at the arm ends, south at the plaza's edge;
    /// - new fall edges round the kit's cross (today's are turned off);
    /// - finished (user 2026-12-01, see Finish): the plaza's corners walled with cut copies of the battlement, the start
    ///   arm's wall holes filled, the user's ring stage round the seal, cube piles by the N/E/W gates, glowing stepping
    ///   stones up every arm, the floor joints filled (Kit Joints); Use Kit Rooftop also moves the seed-lock stones and
    ///   EnemyManager 4's ghost spots in the scene (SceneSpots).
    /// Kept as it is: the lid (the seal, the tree's spot), the Info FSM, the light, the Animator, the back road runner and
    /// the road end note (their spots are today's: see Exports/Remodel/ROOFTOP_KIT_PLAN.md step 5).
    /// Use Kit Rooftop / Use Old Rooftop: which one the scene's Room_Bases/Rooftop_Base_Pos makes (the scene is marked
    /// changed, not saved).
    /// </summary>
    public static class RooftopKitBaseMenu
    {
        private const string OldRooftop = "Assets/Prefabs/Bases/Rooftop_Base_Z.prefab";
        private const string KitRooftop = "Assets/Prefabs/Bases/Rooftop_Base_Kit.prefab";
        private const string KitPieces = "Assets/Prefabs/Rooftop/Kit/Rooftop_Kit_";
        private const string SpawnName = "Rooftop_Base_Pos";

        private const float Cube = 8f;            // a kit floor cube's top
        private const float ArmEnd = 2f * Cube;   // the N/E/W arms end 16 m out
        private const int StartCubes = 3;         // the start arm: 3 cubes (user), to z -32
        private const float DoorAtArmEnd = 15.4f; // today's round door, inside the kit gate at the arm's end
        private const float Margin = 0.25f;       // fall edges start this far past the floor's edge
        private const float FarOut = 40f;

        private struct Piece
        {
            public string kit, name;
            public Vector3 pos;
            public Quaternion rot;
            public Piece(string kit, string name, Vector3 pos, Quaternion rot) { this.kit = kit; this.name = name; this.pos = pos; this.rot = rot; }
            public Piece Turned(Quaternion q, string newName) => new Piece(kit, newName, q * pos, q * rot);
            public Piece Moved(Vector3 by, string newName) => new Piece(kit, newName, pos + by, rot);
        }

        // Today's gates: name suffix, the arm it faces out to, its spawner.
        private static readonly (string id, Vector3 dir, string spawner, string arm)[] Gates =
        {
            ("000", Vector3.forward, "Spider_Gate_Spawn", "North"),
            ("001", Vector3.left, "Flea_Gate_Spawn", "West"),
            ("002", Vector3.back, "Roach_Gate_Spawn", "South"),
            ("003", Vector3.right, "Tick_Gate_Spawn", "East"),
        };

        [MenuItem("Tools/429 Game/Rooftop/Build Kit Rooftop")]
        public static void Build()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(KitPieces + "Block_0.prefab") == null)
            {
                Debug.LogError("[Kit Rooftop] No kit prefabs: run Tools > 429 Game > Rooftop > Build Rooftop Kit Prefabs first.");
                return;
            }
            // The user arranges the kit rooftop by hand now (2026-12-01: "Can I do it by hand?"): a rebuild throws that away.
            if (AssetDatabase.LoadAssetAtPath<GameObject>(KitRooftop) != null &&
                !EditorUtility.DisplayDialog("Build Kit Rooftop",
                    "This rebuilds Rooftop_Base_Kit from scratch, from today's rooftop and the layout in the code.\n\n" +
                    "Everything you moved, added or deleted by hand in Rooftop_Base_Kit is LOST.\n\n" +
                    "After hand edits, use Refresh Kit Rooftop After Hand Edits instead.", "Rebuild anyway", "Cancel"))
                return;
            BuildNow();
        }

        // Build without asking (tests, or after the user said yes).
        public static void BuildNow()
        {
            var notes = new List<string>();
            var root = PrefabUtility.LoadPrefabContents(OldRooftop);
            try
            {
                TodaysLooksOff(root, notes);
                var pieces = Layout();
                var kit = new GameObject("Rooftop Kit").transform;
                kit.SetParent(root.transform, false);
                var teleport = root.transform.Find("Teleport Area");
                // Not under Teleport Area: it's scaled (0.6, 1.74, 0.6). Its Teleportation Area lists these instead.
                var floor = new GameObject("Kit Floor").transform;
                floor.SetParent(kit, false);
                floor.gameObject.layer = teleport.gameObject.layer;
                var made = new Dictionary<string, GameObject>();
                foreach (var p in pieces)
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(KitPieces + p.kit + ".prefab");
                    if (prefab == null) { notes.Add("missing kit piece " + p.kit); continue; }
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.scene);
                    go.transform.SetParent(p.kit == "Block_0" ? floor : kit, false);
                    go.transform.SetLocalPositionAndRotation(p.pos, p.rot);
                    go.name = p.name;
                    made[p.name] = go;
                }
                // The south gate stands at the plaza's south edge, clear of the start arm's first battlements.
                if (made.TryGetValue("Gate South", out var southGate))
                {
                    var b = BoundsIn(root.transform, southGate);
                    float firstBattlement = -Cube - (Cube / 2f - 3.32f);       // their plaza ends, ~ -8.68
                    southGate.transform.localPosition += Vector3.forward * (firstBattlement + 0.05f - b.min.z);
                }
                made.TryGetValue("Ring Stage", out var ring);
                if (ring != null) ring.transform.localScale = Vector3.one * RingScale;
                GlowRocks(made.Values, notes);
                Joints(kit, floor, notes);
                SeamlessFloor(floor, notes);
                TeleportArea(teleport, floor, ring, notes);
                MoveGates(root, made, notes);
                FallEdges(root, notes);
                made.TryGetValue("Start Arm End Battlement", out var endWall);
                StartArmFits(root, endWall, notes);
                GreenPathExits(root, notes);
                PrefabUtility.SaveAsPrefabAsset(root, KitRooftop);
                notes.Insert(0, $"{KitRooftop}: {pieces.Count} kit pieces");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            Debug.Log("[Kit Rooftop] " + string.Join("\n", notes) +
                      "\nNothing in the scene changed: Tools > 429 Game > Rooftop > Use Kit Rooftop makes the game use it.");
        }

        [MenuItem("Tools/429 Game/Rooftop/Build Kit Rooftop", true)]
        [MenuItem("Tools/429 Game/Rooftop/Refresh Kit Rooftop After Hand Edits", true)]
        private static bool CanBuild() => !EditorApplication.isPlayingOrWillChangePlaymode;

        // ---- After the user's own arranging (2026-12-01: "I want to re-arrange thing in the rooftop ... Can I do it by
        // hand?") ----

        /// <summary>
        /// Tools > 429 Game > Rooftop > Refresh Kit Rooftop After Hand Edits: keeps every piece where the user put it in
        /// Rooftop_Base_Kit and redoes what follows from them: floor cubes dragged in anywhere under Rooftop Kit go under
        /// Kit Floor; the teleport area = the floor cubes + the ring stage; full 8 m floor boxes; the joint strips for the
        /// floor cubes as they stand; glowing rocks (built or dragged in) glow and have no colliders. It warns about a floor
        /// cube standing in a fall edge (standing there would be a fall).
        /// </summary>
        [MenuItem("Tools/429 Game/Rooftop/Refresh Kit Rooftop After Hand Edits")]
        public static void Refresh()
        {
            var notes = new List<string>();
            var root = PrefabUtility.LoadPrefabContents(KitRooftop);
            try
            {
                var kit = root.transform.Find("Rooftop Kit");
                var floor = kit != null ? kit.Find("Kit Floor") : null;
                var teleport = root.transform.Find("Teleport Area");
                if (kit == null || floor == null || teleport == null)
                {
                    Debug.LogError("[Kit Rooftop] Rooftop_Base_Kit has no Rooftop Kit / Kit Floor / Teleport Area: nothing changed.");
                    return;
                }
                int adopted = 0;
                foreach (var t in kit.GetComponentsInChildren<Transform>(true).ToList())
                {
                    if (t == floor || t.parent == floor || !IsPieceOf(t, "Block_0")) continue;
                    t.SetParent(floor, true);
                    adopted++;
                }
                if (adopted > 0) notes.Add($"{adopted} floor cube(s) put under Kit Floor");
                var oldJoints = kit.Find("Kit Joints");
                if (oldJoints != null) Object.DestroyImmediate(oldJoints.gameObject);
                var pieces = new List<GameObject>();
                foreach (Transform t in kit) pieces.Add(t.gameObject);
                GlowRocks(pieces, notes);
                Joints(kit, floor, notes);
                SeamlessFloor(floor, notes);
                var ring = kit.Find("Ring Stage");
                TeleportArea(teleport, floor, ring != null ? ring.gameObject : null, notes);
                FallEdgeCheck(root, floor, notes);
                PrefabUtility.SaveAsPrefabAsset(root, KitRooftop);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            Debug.Log("[Kit Rooftop] Refreshed after hand edits (pieces left where they are):\n" + string.Join("\n", notes));
        }

        private static bool IsPieceOf(Transform t, string piece)
        {
            // Only a whole piece (not the model nested inside one).
            if (!PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject)) return false;
            var source = PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject);
            return source != null && AssetDatabase.GetAssetPath(source) == KitPieces + piece + ".prefab";
        }

        // A floor cube's top inside a fall edge: standing there would count as falling off.
        private static void FallEdgeCheck(GameObject root, Transform floor, List<string> notes)
        {
            int bad = 0;
            foreach (var edge in root.GetComponentsInChildren<Locomotion.FallEdge>())
            {
                if (!edge.TryGetComponent(out BoxCollider fall) || !fall.enabled) continue;
                var f = WorldBox(fall);
                foreach (var block in floor.GetComponentsInChildren<BoxCollider>())
                {
                    var b = WorldBox(block);
                    b.Expand(new Vector3(-0.6f, 0f, -0.6f));
                    if (b.max.y < f.min.y - 0.5f || !(b.min.x < f.max.x && b.max.x > f.min.x && b.min.z < f.max.z && b.max.z > f.min.z)) continue;
                    notes.Add($"WARNING: floor cube {block.transform.name} stands in {edge.name}: standing there is a fall. " +
                              "Move the cube back, or ask Claude to fit the fall edges to the new floor.");
                    bad++;
                }
            }
            if (bad == 0) notes.Add("fall edges: no floor cube stands in one");
        }

        private static Bounds WorldBox(BoxCollider box)
        {
            var t = box.transform;
            var b = new Bounds(t.TransformPoint(box.center), Vector3.zero);
            for (int i = 0; i < 8; i++)
            {
                var corner = box.center + Vector3.Scale(box.size * 0.5f,
                    new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                b.Encapsulate(t.TransformPoint(corner));
            }
            return b;
        }

        // ---- The layout ----

        // The user's Blender layout (Rooftop_Cubes_Blockout.blend, objects at x >= 15; Exports/Remodel/Rooftop_Kit_Layout.json)
        // in Unity: plaza middle (41, 0) to the origin and the start path (Blender -Y) to Unity -Z, so a Blender spot
        // (x, y, z) is (x - 41, z, y); a piece's turn is its Blender turn seen through the same axes (M = swap y/z), with
        // the FBX export's own axes (C: Unity = (-x, z, -y)) undone for the mesh: R = M Rb C^T.
        private static Piece FromBlender(string kit, string name, Vector3 loc, Vector3 rotDeg)
        {
            var rb = Axis(2, rotDeg.z) * Axis(1, rotDeg.y) * Axis(0, rotDeg.x);   // Blender XYZ euler
            var m = Matrix4x4.zero; m.m00 = 1; m.m12 = 1; m.m21 = 1; m.m33 = 1;
            var c = Matrix4x4.zero; c.m00 = -1; c.m12 = 1; c.m21 = -1; c.m33 = 1;
            var r = m * rb * c.transpose;
            var rot = Quaternion.LookRotation(r.GetColumn(2), r.GetColumn(1));
            return new Piece(kit, name, new Vector3(loc.x - 41f, loc.z, loc.y), rot);
        }

        private static Matrix4x4 Axis(int axis, float degrees)
        {
            float a = degrees * Mathf.Deg2Rad, cos = Mathf.Cos(a), sin = Mathf.Sin(a);
            var r = Matrix4x4.identity;
            if (axis == 0) { r.m11 = cos; r.m12 = -sin; r.m21 = sin; r.m22 = cos; }
            else if (axis == 1) { r.m00 = cos; r.m02 = sin; r.m20 = -sin; r.m22 = cos; }
            else { r.m00 = cos; r.m01 = -sin; r.m10 = sin; r.m11 = cos; }
            return r;
        }

        private static List<Piece> Layout()
        {
            var list = new List<Piece>
            {
                // The user's own pieces.
                FromBlender("Block_0", "Plaza Block NW", new Vector3(45, 4, -2), new Vector3(180, 0, -90)),
                FromBlender("Block_0", "Plaza Block SW", new Vector3(45, -4, -2), Vector3.zero),
                FromBlender("Block_0", "Plaza Block SE", new Vector3(37, -4, -2), new Vector3(0, 0, 90)),
                FromBlender("Block_0", "Plaza Block NE", new Vector3(37, 4, -2), new Vector3(180, 0, 90)),
            };
            var west = new[]
            {
                FromBlender("Block_0", "Arm Block", new Vector3(29, 0, -2), new Vector3(180, 0, 90)),
                FromBlender("Battlement_block_1", "Arm Battlement A", new Vector3(29.0093f, -3.2971f, 0), new Vector3(0, 0, 90)),
                FromBlender("Battlement_block_1", "Arm Battlement B", new Vector3(28.9907f, 3.2971f, 0), new Vector3(0, 0, 90)),
                FromBlender("Gate", "Gate", new Vector3(25.4f, 0, 0), new Vector3(0, 0, -270)),
            };
            // West as the user built it; north and east turned copies (user: "copy the west arm").
            foreach (var (arm, turn) in new[] { ("West", 0f), ("North", 90f), ("East", 180f) })
            {
                var q = Quaternion.Euler(0, turn, 0);
                foreach (var p in west) list.Add(p.Turned(q, p.name.Replace("Arm", arm + " Arm").Replace("Gate", "Gate " + arm)));
            }
            // The start arm: 3 cubes with battlements both sides, the user's end battlement, its gate at the plaza's edge.
            var south = Quaternion.Euler(0, -90, 0);
            for (int i = 0; i < StartCubes; i++)
            {
                var by = Vector3.back * (Cube * i);
                foreach (var p in west.Take(3)) list.Add(p.Turned(south, p.name).Moved(by, p.name.Replace("Arm", "Start Arm " + (i + 1))));
            }
            list.Add(FromBlender("Battlement_block_0", "Start Arm End Battlement",
                new Vector3(41, -23.2558f - Cube * (StartCubes - 2), -0.0533f), Vector3.zero));
            list.Add(west[3].Turned(south, "Gate South"));
            Finish(list, south);
            return list;
        }

        // ---- Finishing the setup (user 2026-12-01, after seeing it in game: "the rooftop is not completed with its
        // setup"; answers: close the corners with short battlements, glowing stepping stones, cube piles, the ring stage
        // round the seal, shallow stone joints; no light poles) ----

        private const float EdgeLine = Cube - 0.03f - 0.5f;   // 7.47: a plaza battlement's middle, outside face on the edge
        private const float RingScale = 0.8f;                 // the whack barrels stand 2.8 m out: the ring ends 2.26 m out
        private const float RingSink = 0.2f - 0.63f * RingScale;   // its rims 0.2 m above the floor (bugs climb 0.4 m)
        private const float RockSink = -0.09f;                // 6 cm proud; no colliders (they'd block the teleport ray)

        private static void Finish(List<Piece> list, Quaternion south)
        {
            // The plaza's 8 open stretches between an arm and a corner: a cut copy of the side battlement on each, its
            // outside face on the plaza's edge. The long one (5.17 m) runs from the arm's battlement line to the corner,
            // the short one (4.17 m) meets it there; each turns the piece's own end to the arm and its cut end to the corner.
            float longMid = (KitArmHalfWidth + Cube - 0.03f) / 2f, shortMid = (KitArmHalfWidth + EdgeLine - 0.5f) / 2f;
            foreach (var (sx, sz, corner) in new[] { (1f, 1f, "NE"), (-1f, 1f, "NW"), (1f, -1f, "SE"), (-1f, -1f, "SW") })
            {
                list.Add(new Piece("Battlement_Corner_Long", $"Plaza {corner} Battlement {(sz > 0 ? "North" : "South")}",
                    new Vector3(sx * longMid, 0f, sz * EdgeLine), Quaternion.Euler(0f, -90f * sx, 0f)));
                list.Add(new Piece("Battlement_Corner_Short", $"Plaza {corner} Battlement {(sx > 0 ? "East" : "West")}",
                    new Vector3(sx * EdgeLine, 0f, sz * shortMid), Quaternion.Euler(0f, sz > 0 ? 180f : 0f, 0f)));
            }
            // The start arm's side battlements are 6.64 m on 8 m blocks: a 1.36 m hole where its blocks meet (you could
            // walk off there). A 1.4 m cut fills each.
            for (int i = 1; i < StartCubes; i++)
                foreach (var side in new[] { 1f, -1f })
                    list.Add(new Piece("Battlement_Gap", $"Start Arm Gap {i} Battlement {(side > 0 ? "A" : "B")}",
                        new Vector3(side * 3.3f, 0f, -Cube * (i + 1) + 0.46f), Quaternion.identity));

            // The user's ring stage round the seal (scaled and sunk in Build: RingScale, RingSink).
            list.Add(new Piece("Center", "Ring Stage", new Vector3(0f, RingSink, 0f), Quaternion.identity));

            // The user's cube pile by their west gate (Rooftop_Colour_Test.blend, "Colour test extras"), and turned
            // copies by the north and east gates (the south gate has the start arm behind it).
            var pile = new[]
            {
                FromBlender("Cube_1", "Pile Cube 1", new Vector3(27.0f, -2.4f, 0f), new Vector3(0, 0, 11.46f)),
                FromBlender("Cube_2", "Pile Cube 2 On Top", new Vector3(27.3f, -2.2f, 2.5f), new Vector3(0, 0, 34.38f)),
                FromBlender("Cube_2", "Pile Cube 2", new Vector3(27.4f, 2.5f, 0.5f), new Vector3(0, 0, -17.19f)),
                FromBlender("Cube_3", "Pile Cube 3", new Vector3(28.4f, -1.7f, 0.25f), new Vector3(0, 0, 22.92f)),
            };
            // The user's glowing stepping stones up their west arm (same file). The one 8.6 m out would sit under the
            // seed-lock stone (now at the arm's mouth, 9 m out), so each arm gets the other three.
            var trail = new[]
            {
                Rock(1, 13.4f, 0.3f, 0f, "Glowing Rock 1"),
                Rock(2, 11.0f, -0.4f, 74.48f, "Glowing Rock 2"),
                Rock(1, 6.4f, -0.3f, -136.55f, "Glowing Rock 3"),
            };
            foreach (var (arm, turn) in new[] { ("West", 0f), ("North", 90f), ("East", 180f) })
            {
                var q = Quaternion.Euler(0, turn, 0);
                foreach (var p in pile) list.Add(p.Turned(q, arm + " Gate " + p.name));
                foreach (var p in trail) list.Add(p.Turned(q, arm + " Arm " + p.name));
            }
            // The long, dark start arm: the user's 4 stones in their order, again and again, 2.4 m apart.
            var pattern = new[] { (1, 0.3f, 0f), (2, -0.4f, 74.48f), (3, 0.2f, 148.97f), (1, -0.3f, -136.55f) };
            int n = 0;
            for (float d = 10f; d < Cube * (StartCubes + 1) - 1.5f; d += 2.4f, n++)
            {
                var (kind, side, turn) = pattern[n % pattern.Length];
                list.Add(Rock(kind, d, side, turn, "").Turned(south, $"Start Arm Glowing Rock {n + 1}"));
            }
        }

        // A glowing rock d metres out along the west arm (Blender: plaza middle (41, 0)), `side` across it, turned.
        private static Piece Rock(int kind, float d, float side, float turnDeg, string name) =>
            FromBlender("Glowing_Rock_" + kind, name, new Vector3(41f - d, side, RockSink), new Vector3(0, 0, turnDeg));

        // ---- Today's rooftop, adapted ----

        private static void TodaysLooksOff(GameObject root, List<string> notes)
        {
            int off = 0;
            var model = root.transform.Find("Rooftop_Base_Z");
            if (model != null) foreach (var r in model.GetComponents<Renderer>()) { r.enabled = false; off++; }
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                bool looks = t.name == "Rooftop_Base_Z_Battlements" || t.name.StartsWith("Rooftop_Base_Z_Pebble");
                bool walls = t.parent != null && t.parent.name == "Bone.000" && t.name.StartsWith("Bone.");
                if (!looks && !walls) continue;
                // Children too: today's battlements keep their invisible wall boxes under Wall Colliders.
                foreach (var c in t.GetComponentsInChildren<Collider>(true)) { if (!c.enabled) continue; c.enabled = false; off++; }
                if (looks) foreach (var r in t.GetComponents<Renderer>()) { r.enabled = false; off++; }
            }
            var teleport = root.transform.Find("Teleport Area");
            var cube = teleport != null ? teleport.Find("Cube") : null;
            if (cube != null)
            {
                foreach (var c in cube.GetComponents<Collider>()) c.enabled = false;
                foreach (var r in cube.GetComponents<Renderer>()) r.enabled = false;
            }
            var arms = teleport != null ? teleport.Find("Arm Floor") : null;
            if (arms != null) arms.gameObject.SetActive(false);
            var edges = root.transform.Find("Fall Edges");
            if (edges != null) foreach (Transform e in edges) e.gameObject.SetActive(false);
            notes.Add($"today's looks off ({off} renderers/colliders), old teleport boxes and fall edges off");
        }

        private const string FloorMat = "Assets/Materials/Rooftop_Cursed_Mat.mat";
        private const string GlowRockMat = "Assets/Materials/Rooftop_Glow_Rock_Mat.mat";
        private const string JointsMesh = "Assets/Models/Rooftop/Kit/Rooftop_Kit_Joints.asset";
        private const float FloorRepeat = 12.7f;   // today's rooftop floor texture: once every 12.7 m (as the export)
        // 3 cm down: the cubes' 0.2 m bevels render black at night (they face away from the rooftop's light), so the strip
        // covers them all but their top 3 cm, a thin outline (tested 2026-12-01: 10 cm down left the black bars as they were).
        private const float JointTop = -0.03f, JointHalfWidth = 0.25f;

        // The glowing stepping stones: lying flat (no colliders: they'd block the teleport ray), in a cream-glowing copy
        // of the floor's stone (made once; tune it freely, a rebuild keeps it).
        private static void GlowRocks(IEnumerable<GameObject> pieces, List<string> notes)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(GlowRockMat);
            var floorMat = AssetDatabase.LoadAssetAtPath<Material>(FloorMat);
            if (mat == null && floorMat != null)
            {
                mat = new Material(floorMat) { name = "Rooftop_Glow_Rock_Mat" };
                mat.SetColor("_BaseColor", new Color(1f, 0.94f, 0.82f));
                mat.SetTexture("_EmissionMap", floorMat.GetTexture("_BaseMap"));
                mat.SetColor("_EmissionColor", new Color(1f, 0.84f, 0.6f) * 1.3f);
                AssetDatabase.CreateAsset(mat, GlowRockMat);
            }
            // URP drops _EMISSION when the lightmap flags say "no emission": keep the floor's (realtime emissive).
            if (mat != null && !mat.IsKeywordEnabled("_EMISSION"))
            {
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                mat.EnableKeyword("_EMISSION");
                EditorUtility.SetDirty(mat);
                AssetDatabase.SaveAssetIfDirty(mat);
            }
            int n = 0;
            foreach (var go in pieces)
            {
                // Built ones ("... Glowing Rock 2") and copies dragged in by hand ("Rooftop_Kit_Glowing_Rock_2").
                if (!go.name.Contains("Glowing Rock") && !go.name.Contains("Glowing_Rock")) continue;
                foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                if (mat != null)
                    foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
                        r.sharedMaterials = Enumerable.Repeat(mat, r.sharedMaterials.Length).ToArray();
                n++;
            }
            notes.Add($"{n} glowing stepping stones ({GlowRockMat})");
        }

        // The floor cubes' joints (a 6 cm gap between 0.2 m bevels; black at night): one mesh of flat stone strips, 10 cm
        // down in every joint, so each block's outline still shows. Strips are where two cubes touch, along their shared
        // edge (an arm meets two plaza cubes: half each).
        private static void Joints(Transform kit, Transform floor, List<string> notes)
        {
            var blocks = new List<Vector3>();
            foreach (Transform b in floor) blocks.Add(b.localPosition);
            float half = Cube / 2f - 0.03f;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            int seams = 0;
            for (int i = 0; i < blocks.Count; i++)
                for (int j = i + 1; j < blocks.Count; j++)
                    for (int axis = 0; axis < 2; axis++)
                    {
                        var d = blocks[j] - blocks[i];
                        float gapAxis = axis == 0 ? d.x : d.z, other = axis == 0 ? d.z : d.x;
                        if (Mathf.Abs(Mathf.Abs(gapAxis) - Cube) > 0.1f || Mathf.Abs(other) > 2f * half - 0.1f) continue;
                        var mid = (blocks[i] + blocks[j]) / 2f;
                        mid.y = JointTop;
                        var acrossDir = axis == 0 ? Vector3.right : Vector3.forward;
                        var alongDir = axis == 0 ? Vector3.forward : Vector3.right;
                        // 4 cm longer each end: covers the crossings; sticks out 1 cm at the rooftop's outer edge.
                        var along = alongDir * (half - Mathf.Abs(other) / 2f + 0.04f);
                        var across = acrossDir * JointHalfWidth;
                        int k = verts.Count;
                        foreach (var c in new[] { mid - along - across, mid - along + across, mid + along + across, mid + along - across })
                        {
                            verts.Add(c);
                            uvs.Add(new Vector2(c.x, c.z) / FloorRepeat);
                        }
                        if (Vector3.Cross(verts[k + 1] - verts[k], verts[k + 2] - verts[k]).y > 0f)
                            tris.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
                        else tris.AddRange(new[] { k, k + 2, k + 1, k, k + 3, k + 2 });
                        seams++;
                    }
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(JointsMesh);
            bool fresh = mesh == null;
            if (fresh) mesh = new Mesh { name = "Rooftop_Kit_Joints" };
            mesh.Clear();
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            if (fresh) AssetDatabase.CreateAsset(mesh, JointsMesh);
            else EditorUtility.SetDirty(mesh);
            var go = new GameObject("Kit Joints");
            go.transform.SetParent(kit, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(FloorMat);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            notes.Add($"{seams} floor joints filled {-JointTop * 100f:0} cm down ({JointsMesh})");
        }

        // The floor cubes are 7.94 m with a 6 cm seam: their boxes are the full 8 m so nothing slips between them.
        private static void SeamlessFloor(Transform floor, List<string> notes)
        {
            int n = 0;
            foreach (var box in floor.GetComponentsInChildren<BoxCollider>(true))
            {
                var s = box.size;
                box.size = new Vector3(Mathf.Max(s.x, Cube), s.y, Mathf.Max(s.z, Cube));
                n++;
            }
            notes.Add($"{n} floor boxes 8 x 8 m (no seams)");
        }

        // The start arm is 5.6 m wide inside its battlements (today's: 10.3 m): the back road runner and the road end note
        // fit it, and the kit's end battlement sinks whole for the road.
        private const float KitArmHalfWidth = 2.8f;   // the battlements' inside faces
        private static void StartArmFits(GameObject root, GameObject endWall, List<string> notes)
        {
            float wallInside = -(Cube * (StartCubes + 1)) + 1.24f;   // the end battlement's inside face, z -30.76
            var end = new Bounds(new Vector3(0f, 2f, wallInside + 1.8f), new Vector3(KitArmHalfWidth * 2f, 6f, 3.6f));
            var runner = root.GetComponent("BackRoadRunner");
            if (runner != null)
            {
                var so = new SerializedObject(runner);
                Set(so, "armHalfWidth", p => p.floatValue = KitArmHalfWidth);
                Set(so, "end", p => p.boundsValue = end);
                Set(so, "roadStart", p => p.vector3Value = new Vector3(0f, 0.02f, wallInside));
                Set(so, "boardSpot", p => p.vector3Value = new Vector3(-(KitArmHalfWidth - 0.55f), 1.55f, -18f));
                Set(so, "endWallPiece", p => p.objectReferenceValue = endWall != null ? endWall.transform : null);
                so.ApplyModifiedPropertiesWithoutUndo();
                notes.Add($"back road runner: arm half width {KitArmHalfWidth}, end wall {(endWall != null ? endWall.name : "MISSING")}, road from z {wallInside:0.##}");
            }
            var note = root.GetComponent("RoadEndNotice");
            if (note != null)
            {
                var so = new SerializedObject(note);
                Set(so, "end", p => p.boundsValue = end);
                so.ApplyModifiedPropertiesWithoutUndo();
                notes.Add($"road end note: z {end.min.z:0.##} to {end.max.z:0.##}");
            }
        }

        private static void Set(SerializedObject so, string name, System.Action<SerializedProperty> set)
        {
            var p = so.FindProperty(name);
            if (p != null) set(p);
            else Debug.LogWarning("[Kit Rooftop] No field " + name + " on " + so.targetObject.GetType().Name);
        }

        // The green path's ways out on the kit rooftop: through the plaza's four corners, out sideways past the arms (its
        // 36 m hallway runs clear of the arms' battlements and gates). The corner battlement in the way sinks while the
        // hallway is there (GreenPathRun treats the kit's battlements like a room's walls).
        private static void GreenPathExits(GameObject root, List<string> notes)
        {
            var exits = root.GetComponent<Story.RooftopStartExits>() ?? root.AddComponent<Story.RooftopStartExits>();
            var spots = new[]
            {
                ("Kit South East", new Vector3(Cube - 0.25f, 0f, -6f), Vector3.right),
                ("Kit South West", new Vector3(-(Cube - 0.25f), 0f, -6f), Vector3.left),
                ("Kit North East", new Vector3(Cube - 0.25f, 0f, 6f), Vector3.right),
                ("Kit North West", new Vector3(-(Cube - 0.25f), 0f, 6f), Vector3.left),
            };
            var so = new SerializedObject(exits);
            var list = so.FindProperty("exits");
            list.arraySize = spots.Length;
            for (int i = 0; i < spots.Length; i++)
            {
                var item = list.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("name").stringValue = spots[i].Item1;
                item.FindPropertyRelative("spot").vector3Value = spots[i].Item2;
                item.FindPropertyRelative("outward").vector3Value = spots[i].Item3;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            notes.Add($"green path: {spots.Length} rooftop exits through the plaza's corners");
        }

        // The kit's floor cubes (and the ring stage's rims) are the rooftop's teleport area (they'd block the teleport ray
        // otherwise).
        private static void TeleportArea(Transform teleport, Transform floor, GameObject ring, List<string> notes)
        {
            var area = teleport.GetComponent("TeleportationArea");
            if (area == null) { notes.Add("WARNING: no TeleportationArea on Teleport Area"); return; }
            var cols = floor.GetComponentsInChildren<BoxCollider>(true).Cast<Collider>()
                .Concat(ring != null ? ring.GetComponentsInChildren<Collider>(true) : new Collider[0]).ToArray();
            var so = new SerializedObject(area);
            var list = so.FindProperty("m_Colliders");
            list.arraySize = cols.Length;
            for (int i = 0; i < cols.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = cols[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            notes.Add($"teleport area = the {cols.Length} kit floor cubes");
        }

        // Each of today's gate groups moves whole along its arm into the kit gate.
        private static void MoveGates(GameObject root, Dictionary<string, GameObject> made, List<string> notes)
        {
            foreach (var g in Gates)
            {
                var door = Find(root, "Round_Gate." + g.id);
                if (door == null) { notes.Add("WARNING: no Round_Gate." + g.id); continue; }
                float now = Vector3.Dot(door.position, g.dir);
                float want = DoorAtArmEnd;
                if (g.arm == "South" && made.TryGetValue("Gate South", out var kitGate))
                    want = Vector3.Dot(BoundsIn(root.transform, kitGate).center, g.dir);
                var by = g.dir * (want - now);
                int moved = 0;
                foreach (var name in new[] { "Gate." + g.id + "_Trigger", "Stone_Pumpkin_Gate." + g.id, g.spawner })
                {
                    var t = Find(root, name);
                    if (t == null) { notes.Add("WARNING: no " + name); continue; }
                    t.position += by;
                    moved++;
                }
                notes.Add($"gate {g.id} ({g.arm}, {g.spawner}): {moved} parts moved {by.magnitude:0.##} m out, door {want:0.##} m from the middle");
            }
        }

        // Fall edges round the kit's cross: past the arm ends, and the 4 corners between the arms (each an L of 2 boxes).
        private static void FallEdges(GameObject root, List<string> notes)
        {
            var edges = root.transform.Find("Fall Edges");
            var template = edges != null ? edges.GetComponentInChildren<Locomotion.FallEdge>(true) : null;
            if (template == null) { notes.Add("WARNING: no old fall edge to copy"); return; }
            float half = Cube / 2f + Margin, plaza = Cube + Margin, end = ArmEnd + Margin;
            float south = -(Cube + Cube * StartCubes) - Margin, far = FarOut, farSouth = -(Cube * (StartCubes + 1) + FarOut);
            var boxes = new List<(string name, float x0, float x1, float z0, float z1)>
            {
                ("East End", end, far, -half, half), ("West End", -far, -end, -half, half),
                ("North End", -half, half, end, far), ("South End", -half, half, farSouth, south),
                ("Corner NE A", plaza, far, half, far), ("Corner NE B", half, plaza, plaza, far),
                ("Corner NW A", -far, -plaza, half, far), ("Corner NW B", -plaza, -half, plaza, far),
                ("Corner SE A", plaza, far, farSouth, -half), ("Corner SE B", half, plaza, farSouth, -plaza),
                ("Corner SW A", -far, -plaza, farSouth, -half), ("Corner SW B", -plaza, -half, farSouth, -plaza),
            };
            ComponentUtility.CopyComponent(template);
            foreach (var (name, x0, x1, z0, z1) in boxes)
            {
                var go = new GameObject("Kit Fall Edge " + name) { layer = template.gameObject.layer };
                go.transform.SetParent(edges, false);
                go.transform.localPosition = new Vector3((x0 + x1) / 2f, 1.5f, (z0 + z1) / 2f);
                var box = go.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.size = new Vector3(x1 - x0, 5f, z1 - z0);
                ComponentUtility.PasteComponentAsNew(go);
            }
            notes.Add($"{boxes.Count} fall edges round the kit's cross");
        }

        private static Transform Find(GameObject root, string name) =>
            root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);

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

        // ---- Which rooftop the game makes ----

        [MenuItem("Tools/429 Game/Rooftop/Use Kit Rooftop")]
        public static void UseKit() => Swap(KitRooftop);

        [MenuItem("Tools/429 Game/Rooftop/Use Old Rooftop")]
        public static void UseOld() => Swap(OldRooftop);

        [MenuItem("Tools/429 Game/Rooftop/Use Kit Rooftop", true)]
        [MenuItem("Tools/429 Game/Rooftop/Use Old Rooftop", true)]
        private static bool CanSwap() => !EditorApplication.isPlayingOrWillChangePlaymode;

        private static void Swap(string prefabPath)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var spawn = Resources.FindObjectsOfTypeAll<GameObject>()
                .FirstOrDefault(g => g.name == SpawnName && g.scene == scene && g.hideFlags == HideFlags.None);
            if (prefab == null || spawn == null)
            {
                Debug.LogError("[Kit Rooftop] " + (prefab == null ? "No " + prefabPath + " (Build Kit Rooftop first)" : "No " + SpawnName + " in " + scene.name) + ". Nothing changed.");
                return;
            }
            int changed = 0;
            foreach (var fsm in spawn.GetComponents<PlayMakerFSM>())
            {
                if (!fsm.Fsm.Initialized) fsm.Fsm.Init(fsm);
                foreach (var state in fsm.FsmStates)
                {
                    state.LoadActions();
                    bool edit = false;
                    foreach (var create in state.Actions.OfType<CreateObject>())
                    {
                        var now = create.gameObject.Value;
                        if (now == prefab || now == null || !now.name.StartsWith("Rooftop_Base")) continue;
                        create.gameObject.Value = prefab;
                        edit = true;
                    }
                    if (!edit) continue;
                    Undo.RecordObject(fsm, "Rooftop");
                    state.SaveActions();
                    EditorUtility.SetDirty(fsm);
                    changed++;
                }
            }
            // The spots GAMESTAGES makes things at that belong to one rooftop or the other.
            bool kit = prefabPath == KitRooftop;
            int moved = 0;
            foreach (var (name, old, onKit) in SceneSpots)
            {
                string last = name.Substring(name.LastIndexOf('/') + 1);
                var spot = Resources.FindObjectsOfTypeAll<Transform>()
                    .FirstOrDefault(t => t.name == last && t.gameObject.scene == scene && t.hideFlags == HideFlags.None &&
                                         PathOf(t).EndsWith("/" + name));
                if (spot == null) { Debug.LogWarning("[Kit Rooftop] No " + name + " in " + scene.name); continue; }
                var want = kit ? onKit : old;
                var other = kit ? old : onKit;
                if ((spot.localPosition - want).sqrMagnitude < 1e-8f) continue;
                // Moved by hand (neither rooftop's spot): left where the user put it.
                if ((spot.localPosition - other).sqrMagnitude > 1e-4f)
                {
                    Debug.Log($"[Kit Rooftop] {name} was moved by hand ({spot.localPosition:F2}): left there.");
                    continue;
                }
                Undo.RecordObject(spot, "Rooftop");
                spot.localPosition = want;
                moved++;
            }
            if (changed > 0 || moved > 0) EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"[Kit Rooftop] {SpawnName} makes {prefab.name} ({changed} action(s) changed, {moved} spot(s) moved)." +
                      (changed > 0 || moved > 0 ? " Save the scene to keep it." : ""));
        }

        private static string PathOf(Transform t)
        {
            string s = t.name;
            for (var p = t.parent; p != null; p = p.parent) s = p.name + "/" + s;
            return "/" + s;
        }

        // Spots in 2 Game Scene (local, under their parent; named by the end of their path) on today's rooftop and on the
        // kit rooftop.
        // - The 3 seed-lock stones (Stone_Cube_Dice 1/2/3) stand in the arms' mouths on the kit (user 2026-12-01: "Arm
        //   mouths"), 9 m out, 1.7 m open each side so bugs still reach the tree; today: 6.5 m out.
        // - EnemyManager 4's ghost spots: 5 of today's 7 are in a kit wall or over the drop (today's arms are 10.3 m wide,
        //   the kit's 5.6 m): those move onto the kit's floor nearby.
        private static readonly (string name, Vector3 old, Vector3 kit)[] SceneSpots =
        {
            ("Fairy_Pos/Stone_Cube_Dice_Pos_1", new Vector3(-6.51f, 1.17f, -0.02f), new Vector3(-9f, 1.17f, 0f)),
            ("Fairy_Pos/Stone_Cube_Dice_Pos_2", new Vector3(6.5f, 1.17f, 0.05f), new Vector3(9f, 1.17f, 0f)),
            ("Fairy_Pos/Stone_Cube_Dice_Pos_3", new Vector3(-0.049f, 1.16476071f, 6.57f), new Vector3(0f, 1.16476071f, 9f)),
            ("-EnemyManager 4/GhostSpawns/IdleSpawn", new Vector3(8.69f, 1.21f, 4.18f), new Vector3(11.5f, 1.21f, 1.5f)),
            ("-EnemyManager 4/GhostSpawns/IdleSpawn (4)", new Vector3(-1.33f, 0.42f, 7.74f), new Vector3(-2f, 0.42f, 7f)),
            ("-EnemyManager 4/GhostSpawns/IdleSpawn (5)", new Vector3(-9.11f, 0.29f, 4.16f), new Vector3(-11.5f, 0.29f, 1.5f)),
            ("-EnemyManager 4/GhostSpawns/IdleSpawn (1)", new Vector3(9.7f, 0.29f, -3.63f), new Vector3(9.7f, 0.29f, -1.9f)),
            ("-EnemyManager 4/GhostSpawns/IdleSpawn (8)", new Vector3(6.37f, 0.29f, 7f), new Vector3(5.5f, 0.29f, 5.5f)),
            ("-EnemyManager 4/GhostSpawns/IdleSpawn (9)", new Vector3(-4.97f, 0.29f, -8.38f), new Vector3(-5f, 0.29f, -5.5f)),
        };
    }
}
