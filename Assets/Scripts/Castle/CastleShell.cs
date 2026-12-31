using System.Collections.Generic;
using System.Linq;
using Game.Rooms;
using HutongGames.PlayMaker.Actions;
using UnityEngine;
using UnityEngine.AI;

namespace Game.Castle
{
    /// <summary>
    /// One castle room, made of the room kit that is there already (Bedroom_Kit_Base has both rooms: its set Mini is Storage,
    /// its set Big the Bedroom). It stands at once, whole, and gets its castle doorways: a wall piece gives way to a door piece
    /// of the same kit with a higher opening. Only this copy in the scene is changed: no prefab, model or material.
    /// </summary>
    public class CastleShell : MonoBehaviour
    {
        // The kit's door piece: 3 m long from its pivot (0 to -3 along its own x), the opening round -1.5.
        private const float Middle = -1.5f, OldHalf = 0.705f, OldHigh = 2.08f, Long = 3f, Tall = 3f;

        public RoomKit Kit { get; private set; }
        public string Set { get; private set; }
        /// <summary>The doorways: where the opening's middle is on the floor (this kit's space), and the way out of the room.</summary>
        public Pose Forward { get; private set; }
        public Pose Rear { get; private set; }
        public GameObject SecretDoor { get; private set; }
        /// <summary>The middle of the secret's opening, from the Bedroom's own middle.</summary>
        public static readonly Vector3 SecretDoorway = new(-1.5f, 0f, 4.1f);
        public Light RoomLight { get; private set; }

        private Transform walls;
        private readonly List<string> problems = new();
        private readonly List<GameObject> floors = new();
        private static readonly Dictionary<Mesh, Mesh> widened = new();

        public IReadOnlyList<string> Problems => problems;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => widened.Clear();

        /// <summary>A second kit, asleep: no floor to walk on, no fall edges, its light out. Null: none could be made.</summary>
        public static GameObject MakeKit(Vector3 at)
        {
            var point = Game.GameStages.Fsm() != null ? FindPoint("Bedroom_Base_Pos") : null;
            var prefab = point != null ? Made(point) : null;
            if (prefab == null) return null;
            // (Made switched off: its Info FSM would tell the game that this one is the room now.)
            var hold = new GameObject("Castle Kit Holder");
            hold.SetActive(false);
            var made = Instantiate(prefab, at, Quaternion.identity, hold.transform);
            made.name = prefab.name + " (castle)";
            foreach (var fsm in made.GetComponents<PlayMakerFSM>()) if (fsm.FsmName == "Info") DestroyImmediate(fsm);
            made.transform.SetParent(null, true);
            Destroy(hold);
            return made;
        }

        /// <summary>The scene's object with this name under the game's stages, on or off.</summary>
        public static Transform FindPoint(string name)
        {
            foreach (var root in Game.GameStages.Fsm().gameObject.scene.GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    if (t.name == name) return t;
            return null;
        }

        /// <summary>What a spawn point makes, or null.</summary>
        public static GameObject Made(Transform point)
        {
            foreach (var make in Makes(point)) return make;
            return null;
        }

        /// <summary>All that an object's PlayMaker states make. (It may never have been awake: its states are read in first.)</summary>
        public static IEnumerable<GameObject> Makes(Transform thing)
        {
            foreach (var fsm in thing.GetComponents<PlayMakerFSM>())
            {
                if (!fsm.Fsm.Initialized) fsm.Fsm.Init(fsm);
                foreach (var state in fsm.FsmStates)
                    foreach (var action in state.Actions)
                        if (action is CreateObject make && make.gameObject != null && make.gameObject.Value != null) yield return make.gameObject.Value;
            }
        }

        /// <summary>Storage: its way out in the east wall, no way through its old north door.</summary>
        public static CastleShell Storage(GameObject kit)
        {
            var shell = kit.AddComponent<CastleShell>();
            if (!shell.Stand("Mini")) return shell;
            var door = shell.Piece("BR_Kit_Door_Wide", new Vector3(-3.75f, 0f, 3.75f));
            var plain = shell.Piece("BR_Kit_Wall_3m", new Vector3(3.75f, 0f, 3.75f), 270f);
            if (door == null || plain == null) return shell;
            shell.Forward = shell.Doorway(shell.Swap(plain, door));
            shell.Swap(door, plain);
            return shell;
        }

        /// <summary>The Bedroom: in by its west door, out by a new one in the south wall. Its north door stays the secret's.</summary>
        public static CastleShell Bedroom(GameObject kit)
        {
            var shell = kit.AddComponent<CastleShell>();
            if (!shell.Stand("Big")) return shell;
            var rear = shell.Piece("BR_Kit_Door_Wide", new Vector3(-3.75f, 0f, -3.75f), 90f);
            if (rear != null) shell.Rear = shell.Doorway(shell.Swap(rear, rear));
            var secret = shell.Piece("BR_Kit_Door_Wide", new Vector3(-3f, 0f, 3.75f), 180f);
            var inDoor = secret != null ? secret.Find("Chained_Door") : null;
            if (inDoor != null) shell.SecretDoor = inDoor.gameObject;
            shell.South(rear);
            return shell;
        }

        // The south wall: its window and its short wall give up their places to the door (x 0.75 to 3.75).
        private void South(Transform door)
        {
            var south = new List<Transform>();
            foreach (Transform t in walls)
                if (t.gameObject.activeSelf && Mathf.Abs(t.localPosition.z + 3.75f) < 0.1f && Mathf.Abs(Mathf.DeltaAngle(t.localEulerAngles.y, 0f)) < 1f && t.name.StartsWith("BR_Kit_") && !t.name.Contains("Corner"))
                    south.Add(t);
            var window = south.FirstOrDefault(t => t.name.StartsWith("BR_Kit_Window"));
            var little = south.FirstOrDefault(t => t.name.StartsWith("BR_Kit_Wall_1p5m"));
            var plain = south.FirstOrDefault(t => t.name.StartsWith("BR_Kit_Wall_3m"));
            if (window == null || little == null || plain == null || door == null)
            {
                problems.Add("the south wall isn't a window, a short wall and a long wall: " + string.Join(", ", south.Select(t => t.name + t.localPosition)));
                return;
            }
            Kit.MoveWall(Set, window, new Vector3(-0.75f, 0f, -3.75f));
            Kit.MoveWall(Set, little, new Vector3(0.75f, 0f, -3.75f));
            Forward = Doorway(Swap(plain, door, new Vector3(3.75f, 0f, -3.75f)));
        }

        private bool Stand(string set)
        {
            Kit = GetComponent<RoomKit>();
            Set = set;
            walls = transform.Find(set);
            if (Kit == null || walls == null)
            {
                problems.Add($"no room kit with a set {set} on {name}");
                return false;
            }
            Kit.StandNow(set);
            foreach (var light in GetComponentsInChildren<Light>(true)) if (light.name == "Point Light") RoomLight = light;
            return true;
        }

        private Transform Piece(string piece, Vector3 at, float turn = float.NaN)
        {
            foreach (Transform t in walls)
                if (t.name.StartsWith(piece) && (t.localPosition - at).sqrMagnitude < 0.02f &&
                    (float.IsNaN(turn) || Mathf.Abs(Mathf.DeltaAngle(t.localEulerAngles.y, turn)) < 1f)) return t;
            problems.Add($"no {piece} at {at} in {Set}");
            return null;
        }

        // A copy of Like where Old stands (or At); Old goes out. A copy of a door: without its door, its opening as the castle's.
        private Transform Swap(Transform old, Transform like, Vector3? at = null)
        {
            bool door = like.name.StartsWith("BR_Kit_Door_Wide");
            var now = Instantiate(like.gameObject, walls).transform;
            now.name = like.name;
            now.localPosition = at ?? old.localPosition;
            now.localRotation = old.localRotation;
            now.localScale = like.localScale;
            now.gameObject.SetActive(true);
            // (What hangs on the piece it was made from: a door, its frame, webs. The theme's lights stay.)
            for (int i = now.childCount - 1; i >= 0; i--)
            {
                var hangs = now.GetChild(i);
                if (hangs.GetComponentInChildren<Game.Themes.ThemeDecor>(true) != null && !hangs.name.Contains("Wreath")) continue;
                DestroyImmediate(hangs.gameObject);
            }
            Kit.SwapWall(Set, old, now);
            if (door)
            {
                Widen(now);
                Frame(now, like);
                DoorPiece = now;
            }
            return now;
        }

        // The opening's middle on the floor, looking out of the room. (A piece looks into its room along its own z.)
        private Pose Doorway(Transform piece) =>
            new(transform.InverseTransformPoint(piece.TransformPoint(new Vector3(Middle, 0f, -0.35f))),
                Quaternion.Inverse(transform.rotation) * piece.rotation * Quaternion.Euler(0f, 180f, 0f));

        /// <summary>A wall piece of this room with a castle doorway in it, and its frame.</summary>
        public Transform DoorPiece { get; private set; }

        // The kit's own frame, made to fit the opening.
        private void Frame(Transform piece, Transform like)
        {
            var old = like.Find("Castle_Frame");
            var mesh = CastleSettings.I.doorFrame;
            if (old == null || mesh == null) { problems.Add(old == null ? $"{like.name} has no door frame" : "no wide door frame: run Connected Castle > Set Up"); return; }
            var frame = new GameObject("Castle_Frame").transform;
            frame.SetParent(piece, false);
            frame.localPosition = old.localPosition;
            frame.localRotation = old.localRotation;
            frame.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            frame.gameObject.AddComponent<MeshRenderer>().sharedMaterial = old.GetComponent<MeshRenderer>().sharedMaterial;
        }

        private void Widen(Transform piece)
        {
            var set = CastleSettings.I;
            float half = set.wide * 0.5f, high = set.high;
            if (piece.TryGetComponent(out MeshFilter look) && look.sharedMesh != null && look.sharedMesh.isReadable) look.sharedMesh = Wide(look.sharedMesh, half, high);
            else problems.Add($"{piece.name}'s model can't be read: its opening stays 1.4 m");
            // Its three blocks: left and right of the opening, and over it.
            var boxes = piece.GetComponents<BoxCollider>();
            float side = Long * 0.5f - half;
            var size = boxes.Length > 0 ? boxes[0].size : new Vector3(1f, Tall, 0.44f);
            var mid = boxes.Length > 0 ? boxes[0].center : new Vector3(0f, 1.5f, -0.12f);
            for (int i = 0; i < boxes.Length; i++)
            {
                if (i < 2)
                {
                    boxes[i].size = new Vector3(side, Tall, size.z);
                    boxes[i].center = new Vector3(Middle + (i == 0 ? -1f : 1f) * (half + side * 0.5f), Tall * 0.5f, mid.z);
                }
                else
                {
                    boxes[i].size = new Vector3(half * 2f, Tall - high, size.z);
                    boxes[i].center = new Vector3(Middle, (Tall + high) * 0.5f, mid.z);
                }
            }
            // (The door's own block for bugs is the castle door's.)
            foreach (var block in piece.GetComponents<NavMeshObstacle>()) block.enabled = false;
        }

        // The same model with its opening pulled wider and higher: every point goes along with the edge it is nearest to, and
        // the wall's picture stays where it was (its UVs lie flat on the wall, so they move by as much).
        private static Mesh Wide(Mesh mesh, float half, float high)
        {
            if (widened.TryGetValue(mesh, out var done) && done != null) return done;
            var points = mesh.vertices;
            var normals = mesh.normals;
            var uvs = mesh.uv;
            var (ux, _) = Slope(points, normals, uvs, true);
            var (_, vy) = Slope(points, normals, uvs, false);
            for (int i = 0; i < points.Length; i++)
            {
                var p = points[i];
                float d = p.x - Middle, far = Mathf.Abs(d);
                float x = far <= OldHalf + 0.01f ? d * (half / OldHalf) : Mathf.Sign(d) * Mathf.Lerp(half, Long * 0.5f, (far - OldHalf) / (Long * 0.5f - OldHalf));
                float y = p.y <= OldHigh + 0.01f ? p.y * (high / OldHigh) : Mathf.Lerp(high, Tall, (p.y - OldHigh) / (Tall - OldHigh));
                if (p.y <= 0.001f) y = p.y;
                var to = new Vector3(Middle + x, y, p.z);
                if (uvs.Length == points.Length)
                {
                    bool flat = normals.Length == points.Length && Mathf.Abs(normals[i].z) > 0.7f;
                    uvs[i] += new Vector2(flat ? (to.x - p.x) * ux : 0f, normals.Length == points.Length && Mathf.Abs(normals[i].y) < 0.7f ? (to.y - p.y) * vy : 0f);
                }
                points[i] = to;
            }
            var wide = Instantiate(mesh);
            wide.name = mesh.name + " (castle)";
            wide.vertices = points;
            if (uvs.Length == points.Length) wide.uv = uvs;
            wide.RecalculateBounds();
            return widened[mesh] = wide;
        }

        // How much u goes with x, and v with y, on the wall's flat faces.
        private static (float ux, float vy) Slope(Vector3[] points, Vector3[] normals, Vector2[] uvs, bool x)
        {
            if (uvs.Length != points.Length || normals.Length != points.Length) return (0f, 0f);
            float n = 0f, sp = 0f, st = 0f, spp = 0f, spt = 0f;
            for (int i = 0; i < points.Length; i++)
            {
                if (normals[i].z < 0.7f) continue;
                float p = x ? points[i].x : points[i].y, t = x ? uvs[i].x : uvs[i].y;
                n++; sp += p; st += t; spp += p * p; spt += p * t;
            }
            float below = n * spp - sp * sp;
            float slope = Mathf.Abs(below) > 1e-5f ? (n * spt - sp * st) / below : 0f;
            return x ? (slope, 0f) : (0f, slope);
        }

        // ------------------------------------------------------------------------------------------------ asleep and awake


        /// <summary>One of this room's pieces again, somewhere else: without what hangs on it (a door's frame stays).</summary>
        public GameObject Copy(Transform like, Transform under, string name, Vector3 at, float turn, bool all = false)
        {
            if (like == null) return null;
            var made = Instantiate(like.gameObject, under);
            made.name = name;
            made.transform.localPosition = at;
            made.transform.localRotation = Quaternion.Euler(0f, turn, 0f);
            made.SetActive(true);
            for (int i = made.transform.childCount - 1; i >= 0 && !all; i--)
                if (made.transform.GetChild(i).name != "Castle_Frame") DestroyImmediate(made.transform.GetChild(i).gameObject);
            return made;
        }

        /// <summary>A plain 3 m wall of this room, one of its posts, one of its floor tiles.</summary>
        public Transform PlainWall => Shown("BR_Kit_Wall_3m");
        public Transform Post => Shown("BR_Kit_Corner");
        public Transform Tile => transform.Find("Floor") is { childCount: > 0 } tiles ? tiles.GetChild(0) : null;

        private Transform Shown(string piece)
        {
            Transform last = null;
            foreach (Transform t in walls) if (t.name.StartsWith(piece) && t.gameObject.activeSelf) last = t;
            return last;
        }

        /// <summary>A small piece of this room's roof (its own is 9 m long) on top of 3 m walls: this wide and deep, round At.</summary>
        public void SmallRoof(Transform under, string name, Vector3 at, float wide, float deep)
        {
            var roof = GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.StartsWith("BR_Kit_Roof") && !t.name.Contains("Rim") && t.GetComponent<Renderer>() != null);
            if (roof == null) { problems.Add("no roof"); return; }
            var above = Copy(roof, under, name, at, 0f).transform;
            var look = above.GetComponent<Renderer>();
            above.localScale = Vector3.one;
            // (By how its own sides lie here.)
            var size = look.localBounds.size;
            above.localScale = new Vector3(wide / Mathf.Max(0.1f, size.x), 1f, deep / Mathf.Max(0.1f, size.z));
            // Wherever that roof part was just then (they fold away 4 m up).
            var middle = look.bounds.center;
            var to = under.TransformPoint(at);
            above.position += new Vector3(to.x - middle.x, under.position.y + 2.98f - look.bounds.min.y, to.z - middle.z);
            foreach (var r in above.GetComponentsInChildren<Renderer>(true)) r.enabled = true;
            // (The kit's roof is only to be looked at: nothing thrown flies out here.)
            var box = above.gameObject.AddComponent<BoxCollider>();
            box.center = look.localBounds.center;
            box.size = look.localBounds.size;
            above.gameObject.layer = LayerMask.NameToLayer("Wall");
        }

        /// <summary>Floor to stand and teleport on: the room's own Teleport Area, this wide and deep, round At. No Fall Edge counts over it.</summary>
        public BoxCollider WalkFloor(Transform under, Vector3 at, float wide, float deep)
        {
            var full = transform.Find("Teleport Area");
            if (full == null) { problems.Add("no Teleport Area"); return null; }
            var area = Copy(full, under, "Floor To Stand On", new Vector3(at.x, full.localPosition.y, at.z), 0f, true);
            var part = area.GetComponentInChildren<BoxCollider>(true);
            var size = Vector3.Scale(part.size, part.transform.lossyScale);
            part.transform.localScale = Vector3.Scale(part.transform.localScale, new Vector3(wide / Mathf.Max(0.1f, size.x), 1f, deep / Mathf.Max(0.1f, size.z)));
            part.transform.localPosition = new Vector3(0f, part.transform.localPosition.y, 0f);
            Game.Locomotion.FallEdge.AddSafeWalk(part);
            return part;
        }

        /// <summary>A dark landing outside a way out, 3 x 3 m, made of the kit's own floor and walls: the next wing isn't built.</summary>
        public static Transform Landing(CastleShell room, Transform door)
        {
            const string wall = "Landing Wall";
            var landing = new GameObject("Castle Landing").transform;
            landing.SetParent(door.parent, false);
            landing.SetPositionAndRotation(door.position, door.rotation);
            room.Copy(room.DoorPiece, landing, wall, new Vector3(-Middle, 0f, 0.35f), 0f);
            room.Copy(room.PlainWall, landing, wall, new Vector3(-1.5f, 0f, 3.35f), 180f);
            room.Copy(room.PlainWall, landing, wall, new Vector3(1.5f, 0f, 3.35f), 270f);
            room.Copy(room.PlainWall, landing, wall, new Vector3(-1.5f, 0f, 0.35f), 90f);
            room.SmallRoof(landing, wall, new Vector3(0f, 0f, 1.8f), 3.2f, 3.4f);
            // (A tile lies from its pivot to -3 on both sides.)
            room.Copy(room.Tile, landing, "Landing Floor", new Vector3(1.5f, 0f, 3.35f), 0f);
            room.WalkFloor(landing, new Vector3(0f, 0f, 1.65f), 3f, 3.3f);
            Physics.SyncTransforms();
            return landing;
        }

        /// <summary>Its walls go (the old road's green path starts there); its floor stays.</summary>
        public static void OpenLanding(Transform landing)
        {
            if (landing == null) return;
            foreach (Transform t in landing) if (t.name == "Landing Wall") t.gameObject.SetActive(false);
        }

        /// <summary>The room before the player comes: no floor to teleport on, no fall edges, no light. Its door is locked.</summary>
        public void Sleep()
        {
            foreach (string part in new[] { "Teleport Area", "Fall Edges", "Floor Trigger" })
            {
                var t = transform.Find(part);
                if (t == null) { problems.Add("no " + part); continue; }
                t.gameObject.SetActive(false);
                floors.Add(t.gameObject);
            }
            if (RoomLight != null) RoomLight.gameObject.SetActive(false);
            if (Kit != null) Kit.Waits = true;
        }

        private readonly List<Game.Locomotion.FallEdge> edgesOff = new();

        /// <summary>
        /// The kit's Fall Edges begin 0.4 m behind its walls. One that lies over the next room doesn't take the player or loose
        /// things any more; its hole for the bugs stays, so no bug walks out through the open door.
        /// </summary>
        public int EdgesOff(Transform next, Vector3 middle, float halfWide, float halfDeep)
        {
            var edges = transform.Find("Fall Edges");
            int off = 0;
            if (edges == null || next == null) return off;
            foreach (var edge in edges.GetComponentsInChildren<Game.Locomotion.FallEdge>(true))
            {
                if (!edge.TryGetComponent(out BoxCollider box)) continue;
                bool over = false;
                for (int x = -4; x <= 4 && !over; x++)
                    for (int z = -4; z <= 4 && !over; z++)
                    {
                        var at = edge.transform.InverseTransformPoint(next.TransformPoint(middle + new Vector3(x * halfWide / 4f, 0.2f, z * halfDeep / 4f))) - box.center;
                        over = Mathf.Abs(at.x) <= box.size.x * 0.5f && Mathf.Abs(at.y) <= box.size.y * 0.5f && Mathf.Abs(at.z) <= box.size.z * 0.5f;
                    }
                if (!over || !edge.enabled) continue;
                edge.enabled = false;
                edgesOff.Add(edge);
                off++;
            }
            return off;
        }

        /// <summary>Its edges all count again: what stood there is gone.</summary>
        public void EdgesBack()
        {
            foreach (var edge in edgesOff) if (edge != null) edge.enabled = true;
            edgesOff.Clear();
        }

        /// <summary>The player is near, and the castle has moved: its floor, the edges round it, and it's the room now.</summary>
        public void Wake()
        {
            foreach (var part in floors) if (part != null) part.SetActive(true);
            floors.Clear();
            if (Kit == null) return;
            Kit.Moved();
            Kit.Waits = false;
        }
    }
}
