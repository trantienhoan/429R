using System.Collections;
using System.Collections.Generic;
using Game.Locomotion;
using Unity.XR.CoreUtils;
using UnityEngine;

namespace Game.Story
{
    /// <summary>
    /// One green light path from start to end (the Story Green Path action makes it; it runs on its own object):
    /// - Exit Zone (a room's way on, user 2026-11-27): the way out of the room opens (the wall or door piece at the
    ///   exit spot, or the rooftop's battlements, sink into the floor), the green path shows from the player's feet (the
    ///   seed piece just taken) to that doorway, and the hallway reaches out of it over the drop: a dark walkway with
    ///   green light down both sides, safe to walk (no Fall Edge counts over it), long enough that the whole walk is at
    ///   least Min Walk. The teleport zone is at its far end. Standing in the zone: everything goes dark but the path,
    ///   a poof of the seed's green smoke, the teleport tube rises and runs round them, a flash, and they stand in the
    ///   room's middle inside the tube; the hallway goes, the wall rises again, the tube sinks away, the light comes back
    ///   and it is Done (the room goes and the next one comes, as before).
    /// - Lead (the start of the game): the path shows from the player's feet up to someone (the Fairy) and stays until
    ///   the state ends.
    /// Off the path in the room for a while (Reroute From / After in the settings), it joins them back to it. Without
    /// the looks (Set Up Green Path not run) an Exit Zone run is Done at once, so the game goes on as it did.
    /// </summary>
    public class GreenPathRun : MonoBehaviour
    {
        public enum Kind
        {
            ExitZone,
            Lead,
        }

        /// <summary>The run going now, if any (for tests).</summary>
        public static GreenPathRun Current { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
            lastWay = Vector3.zero;
        }

        /// <summary>The teleport is over (the player is in the middle, the light coming back).</summary>
        public bool Done { get; private set; }

        /// <summary>The player is in the zone and the teleport is under way.</summary>
        public bool Teleporting { get; private set; }

        /// <summary>The path showing (null before it shows).</summary>
        public GreenPath Path => path;

        /// <summary>The hallway out of the room (null before it shows, or without one).</summary>
        public GreenHallway Hallway => hall;

        /// <summary>The tube (while it runs).</summary>
        public TeleportTube Tube => tube;

        /// <summary>How many times it joined the player back to the path.</summary>
        public int Reroutes { get; private set; }

        /// <summary>The wall pieces opened for the doorway, and the models cut open (for tests).</summary>
        public int OpenedPieces => opened.Count + swapped.Count + hidden.Count;

        /// <summary>
        /// Let go by its Story Green Path (Finish When: Once It Shows; user 2026-11-28): the game goes on while the player
        /// walks (the purple hole, the old room going, the next coming), and the zone only works once the next room is
        /// ready (Room Ready, set by a Story Green Path Wait for the teleport).
        /// </summary>
        public bool Released { get; private set; }

        /// <summary>The next room is ready: the zone may send the player there.</summary>
        public bool RoomReady { get; set; }

        /// <summary>The player is out on the hallway past every room's walls (Room Reach): the room may change.</summary>
        public bool PlayerOut { get; private set; }

        /// <summary>The whole walk: the path in the room plus the hallway (metres).</summary>
        public float Walk => (path != null ? path.Length : 0f) + (hall != null ? hall.Length : 0f);

        private Kind kind;
        private Vector3 goal, centre, outward, outwardHint;
        private Transform target;
        private GreenPathSettings settings;
        private GreenPath path;
        private GreenHallway hall;
        private TeleportTube tube;
        private GreenPathClouds clouds;
        private XROrigin origin;
        private HeadsetFade fader;
        private Color fadeColourWas;
        private float showAt, offSince = -1f, nextCheck, releasedAt, offHallSince = -1f;
        // The random way out: its doorway's name on the rooftop (Start Exits), and whether the purple hole was seen.
        private string exitKey;
        private float exitWalls = 1.5f;
        private float begunAt;
        private bool holeSeen;
        private struct Exit
        {
            public Vector3 spot, way;
            public string key;
            public float walls;
        }
        // The way the last one went: the next one goes another way when it can.
        private static Vector3 lastWay;
        private readonly List<Exit> exits = new List<Exit>();
        private static readonly float[] LookOffsets = { 0f, -1.5f, 1.5f, -3f, 3f, -4.5f, 4.5f };

        /// <summary>The way out picked (for tests): a rooftop exit's name or the spot.</summary>
        public string PickedExit { get; private set; }
        private bool faded, stopped;

        private struct Piece
        {
            public Transform transform;
            public Vector3 local;
            public Vector3 drop;
        }

        private readonly List<Piece> opened = new List<Piece>();
        // Models swapped for their cut copy (the rooftop) and the wall colliders switched off with them.
        private readonly List<(Component renderer, Mesh whole)> swapped = new List<(Component, Mesh)>();
        private readonly List<Collider> shut = new List<Collider>();
        private readonly List<Renderer> hidden = new List<Renderer>();
        private float openShare;
        private Coroutine sliding;

        /// <summary>Starts a run. Goal: the exit spot, on the room's wall (Exit Zone), or who to lead to (Lead; Target,
        /// when set, wins and is followed). Centre: where the zone sends the player (the room's middle, on its floor).</summary>
        public static GreenPathRun Begin(Kind kind, Vector3 goal, Vector3 centre, Transform target) => Begin(kind, goal, centre, target, Vector3.zero);

        /// <summary>As above; Outward (when set) is the way out through the doorway, for an exit in a side wall (the
        /// start rooftop's: east, out of the south arm's mouth). Zero: the world axis nearest the exit's way from the
        /// middle.</summary>
        public static GreenPathRun Begin(Kind kind, Vector3 goal, Vector3 centre, Transform target, Vector3 outwardHint)
        {
            // One run at a time: one let go and never finished (its game flow went elsewhere) goes now.
            if (Current != null && !Current.Done) Current.Stop();
            var go = new GameObject(kind == Kind.Lead ? "Green_Path_Run (lead)" : "Green_Path_Run");
            var run = go.AddComponent<GreenPathRun>();
            run.kind = kind;
            run.goal = goal;
            run.centre = centre;
            run.target = target;
            outwardHint.y = 0f;
            run.outwardHint = outwardHint.sqrMagnitude > 0.01f ? outwardHint.normalized : Vector3.zero;
            run.settings = GreenPathSettings.Instance;
            run.showAt = Time.time + run.settings.ShowAfter;
            run.begunAt = Time.time;
            Current = run;
            if (kind == Kind.ExitZone && (run.settings.PathPrefab == null || run.settings.TubePrefab == null))
            {
                Debug.LogWarning("[Green Path] No looks (Tools > 429 Game > Story > Set Up Green Path): the room goes on at once.");
                run.Done = true;
            }
            return run;
        }

        /// <summary>The state was left before the end: everything goes away (the dark, the tube, the path, the hallway)
        /// and the doorway closes at once.</summary>
        public void Stop()
        {
            if (stopped) return;
            stopped = true;
            StopAllCoroutines();
            if (path != null) path.Leave(0.5f);
            if (hall != null) hall.Leave(0.3f);
            if (tube != null) tube.End(0.3f);
            if (clouds != null) clouds.End();
            // The walk's dark or the teleport's: back to the light.
            GreenPathDarkness.End(0.4f);
            ShowWorld();
            if (faded && fader != null)
            {
                fader.FadeIn(0.2f);
                fader.Color = fadeColourWas;
            }
            CloseNow();
            if (Current == this) Current = null;
            Destroy(gameObject, 1f);
        }

        /// <summary>Its state lets the game go on: the run keeps going by itself (see Released).</summary>
        public void Release()
        {
            if (Released || stopped) return;
            Released = true;
            releasedAt = Time.time;
        }

        /// <summary>For tests: puts the player in the zone (their head over its middle).</summary>
        public bool TestStepIntoZone()
        {
            if (path == null || !path.HasZone || origin == null) return false;
            MovePlayer(path.ZoneAt);
            return true;
        }

        /// <summary>For the play-through bot: where to walk next (the doorway, then the zone).</summary>
        public Vector3 NextGoal(Vector3 head)
        {
            if (path == null) return head;
            if (hall == null || hall.Holds(head) || Flat(head - path.End) < 0.6f) return path.ZoneAt;
            return path.End;
        }

        // ---------- the black behind (user 2026-12-03: "when I travel on the green path and looking back, I can still see
        // the room moving and changing, I want them to be black out like infront") ----------

        private readonly List<Renderer> blacked = new List<Renderer>();
        private readonly List<Canvas> blackedCanvases = new List<Canvas>();
        private bool canvasesDone;
        private float nextBlack;

        // Once the player is out (the rooms change from then on): every look in the world but the path, the hallway, the
        // tube and the player's own goes, and what comes up later (the next room rising) too, every quarter second.
        private void BlackOutBehind()
        {
            if (Time.time < nextBlack) return;
            nextBlack = Time.time + 0.25f;
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (r == null || !r.enabled || GreenPathDarkness.IsKept(r.transform) || Ours(r.transform)) continue;
                r.enabled = false;
                blacked.Add(r);
            }
            // The world's signs (world-space canvases) too, once only: a notice that pops up later stays seen.
            if (canvasesDone) return;
            canvasesDone = true;
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (c == null || !c.enabled || !c.isRootCanvas || c.renderMode != RenderMode.WorldSpace ||
                    GreenPathDarkness.IsKept(c.transform) || Ours(c.transform)) continue;
                c.enabled = false;
                blackedCanvases.Add(c);
            }
        }

        // The run's own looks (the path, the hallway, the tube), whatever the dark keeps.
        private bool Ours(Transform t)
        {
            return t.IsChildOf(transform) || (path != null && t.IsChildOf(path.transform)) ||
                   (hall != null && t.IsChildOf(hall.transform)) || (tube != null && t.IsChildOf(tube.transform));
        }

        // Every look blacked out comes back.
        private void ShowWorld()
        {
            foreach (var r in blacked)
                if (r != null) r.enabled = true;
            blacked.Clear();
            foreach (var c in blackedCanvases)
                if (c != null) c.enabled = true;
            blackedCanvases.Clear();
            canvasesDone = false;
        }

        private void OnDestroy()
        {
            ShowWorld();
            CloseNow();
            if (Current == this) Current = null;
        }

        private void Update()
        {
            if (stopped || Done || Teleporting) return;
            if (origin == null) origin = FindAnyObjectByType<XROrigin>();
            if (origin == null || origin.Camera == null) return;
            if (path == null)
            {
                if (Time.time < showAt) return;
                // Cleaned first (user 2026-11-29: "just clean the room 1st"): the purple hole has been and gone.
                if (kind == Kind.ExitZone && settings.CleanFirst && !RoomCleaned()) return;
                if (kind == Kind.ExitZone) StartExit();
                else path = GreenPath.Make(settings, Feet(), Goal(), false, settings.LeadStopShort, centre, 0f);
                if (path != null) GreenPathDarkness.Keep(path.transform);
                return;
            }
            if (hall != null) path.ZoneHeld = !hall.Formed;
            var head = origin.Camera.transform.position;
            bool onHall = hall != null && hall.Holds(new Vector3(head.x, hall.transform.position.y, head.z));
            // The walk out darkens everything (the room behind too), more with every step, all of it at the portal.
            if (kind == Kind.ExitZone && hall != null && hall.Formed && settings.WalkDarkness > 0f)
            {
                float along = Mathf.Clamp01(hall.transform.InverseTransformPoint(head).z / Mathf.Max(1f, hall.Length - GreenHallway.PortalBack));
                GreenPathDarkness.Toward(settings.WalkDarkness * along * along * (3f - 2f * along), 0.4f);
            }
            // Out of the room: on the hallway past every room's walls, and 70% of the whole walk behind them (Room Change At).
            if (!PlayerOut && onHall && hall.Formed && Flat(head - centre) >= settings.RoomReach && WalkedShare(head) >= settings.RoomChangeAt)
                PlayerOut = true;
            // Out of the room, it changes behind them: blacked out like the dark ahead (user 2026-12-03).
            if (PlayerOut && kind == Kind.ExitZone) BlackOutBehind();
            // Let go, the zone works once the next room is ready (or after Ready Anyway, so the player is never stuck).
            bool zoneWorks = !Released || RoomReady || Time.time - releasedAt >= settings.ReadyAnyway;
            if (kind == Kind.ExitZone && path.Drawn && (hall == null || hall.Formed) && zoneWorks && Flat(head - path.ZoneAt) <= settings.ZoneRadius)
            {
                StartCoroutine(Teleport());
                return;
            }
            if (Released && PlayerOut)
            {
                // Out of the room, it changes behind them: no joining them back to the path now. With the next room
                // ready, a player who isn't on the hallway (fell off, walked back) is sent to it from where they are.
                if (!zoneWorks || onHall)
                {
                    offHallSince = -1f;
                    return;
                }
                if (offHallSince < 0f) offHallSince = Time.time;
                if (Time.time - offHallSince >= 1f) StartCoroutine(Teleport());
                return;
            }
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + 0.25f;
            // Out on the hallway (or by the doorway): not off the way.
            if (hall != null && hall.Holds(new Vector3(head.x, hall.transform.position.y, head.z)))
            {
                offSince = -1f;
                return;
            }
            if (path.DistanceOff(head) <= settings.RerouteFrom)
            {
                offSince = -1f;
                return;
            }
            if (offSince < 0f) offSince = Time.time;
            if (Time.time - offSince < settings.RerouteAfter) return;
            path.Rebuild(Feet(), Goal(), StopShort());
            offSince = -1f;
            Reroutes++;
        }

        /// <summary>
        /// How much of the whole green path is behind the player (0..1): the path in the room (all of it once they are on
        /// the hallway), then the hallway as far as the portal's middle.
        /// </summary>
        public float WalkedShare(Vector3 head)
        {
            if (hall == null) return 0f;
            float inRoom = path != null ? path.Length : 0f;
            float toPortal = Mathf.Max(1f, hall.Length - GreenHallway.PortalBack);
            float along = Mathf.Clamp(hall.transform.InverseTransformPoint(head).z, 0f, toPortal);
            return (inRoom + along) / (inRoom + toPortal);
        }

        // The way out: the doorway opens, the path to it shows, the hallway reaches out of it with the zone at its end.
        private void StartExit()
        {
            var feet = Feet();
            if (settings.RandomExit) PickExit(feet);
            outward = outwardHint.sqrMagnitude > 0.01f ? outwardHint : AxisOut(goal, centre);
            // In front of the doorway, inside the room, on its floor.
            var inside = goal - outward * 0.8f;
            inside.y = GreenPath.FloorHeight(inside, feet.y);
            path = GreenPath.Make(settings, feet, inside, false, 0f, centre, 0f);
            if (path == null)
            {
                Done = true;
                return;
            }
            float walkLeft = settings.MinWalk - path.Length;
            float length = Mathf.Clamp(walkLeft + 1f, settings.HallwayMin, settings.HallwayMax);
            var door = new Vector3(goal.x, inside.y, goal.z);
            OpenDoorway(door);
            hall = GreenHallway.Make(settings.HallwayPrefab, door - outward * 0.35f, outward, length + 0.35f, settings.Colour);
            if (hall != null)
            {
                GreenPathDarkness.Keep(hall.transform);
                path.PlaceZoneAt(hall.PointAt(hall.Length - GreenHallway.PortalBack));
                path.ZoneHeld = true;
                clouds = GreenPathClouds.Make(transform, hall, settings.Clouds, settings.CloudsLeft);
                CloudFishing.Begin(this);
            }
            else path.PlaceZoneAt(path.End);
        }

        private IEnumerator Teleport()
        {
            Teleporting = true;
            path.Charge = 1f;
            GreenPathDarkness.Begin(settings.DarkSeconds);
            yield return new WaitForSeconds(settings.DarkSeconds);

            // Poof, and the tube rises round them.
            var feet = Feet();
            StorySeed.GreenPoof(feet + Vector3.up * 0.25f, settings.PoofSize);
            PlayAt(settings.PoofSound, settings.PoofVolume, feet + Vector3.up * 0.4f);
            tube = TeleportTube.Make(settings, origin.Camera.transform, origin.transform);
            if (tube != null) GreenPathDarkness.Keep(tube.transform);
            yield return new WaitForSeconds(settings.TubeSeconds);

            // A green flash, and they stand near the middle (Landing Spread) of a clean room: path, hallway and tube are gone.
            fader = HeadsetFade.Find();
            if (fader != null)
            {
                fadeColourWas = fader.Color;
                fader.Color = settings.JumpColour;
                fader.FadeOut(settings.JumpFade);
                faded = true;
            }
            yield return new WaitForSeconds(settings.JumpFade + 0.02f);
            LandedAt = LandingSpot();
            // The world back while the view is out (the next room is ready by now).
            ShowWorld();
            if (clouds != null) clouds.End();
            MovePlayer(LandedAt);
            PlayAt(settings.JumpSound, settings.JumpVolume, origin.Camera.transform.position);
            if (settings.CleanLanding)
            {
                // (User 2026-12-28: "When Player get teleported to the new room, the green path should be gone by then": the path,
                // the hallway and the tube go while the view is out, the wall is whole and the light is on its way back.)
                if (path != null) path.Vanish();
                if (hall != null) hall.Vanish();
                if (tube != null) tube.Vanish();
                CloseNow();
                // (The room's own light as they see it first, not a room that gets light.)
                GreenPathDarkness.End(Mathf.Min(settings.LightBack, 0.05f));
            }
            else
            {
                if (path != null) path.Leave(0.6f);
                if (hall != null) hall.Leave(0.6f);
                Unswap();
                if (opened.Count > 0) Slide(false, 0.9f);
            }
            if (fader != null) fader.FadeIn(settings.JumpFade * 1.5f);
            yield return new WaitForSeconds(settings.JumpFade * 1.5f + 0.05f);
            if (fader != null) fader.Color = fadeColourWas;
            faded = false;
            yield return new WaitForSeconds(settings.AfterJump);

            // It sinks away and the light comes back.
            if (!settings.CleanLanding)
            {
                if (tube != null) tube.End(0.5f);
                GreenPathDarkness.End(settings.LightBack);
            }
            yield return new WaitForSeconds(0.35f);
            Done = true;
            if (Current == this) Current = null;
            Destroy(gameObject, 3f);
        }

        // ---------- the way out ----------

        // The purple hole has been and gone (or none came within Hole Wait seconds; never more than 20 s).
        private bool RoomCleaned()
        {
            if (Game.Rooms.PurpleHole.Busy)
            {
                holeSeen = true;
                return Time.time - begunAt > 20f;
            }
            return holeSeen || Time.time - begunAt >= settings.HoleWait;
        }

        // A random way out (user 2026-11-29: "make it random in every room, just clean the room 1st and the path can lead
        // anywhere"): on the tutorial rooftop one of its Start Exits (each has its own doorway cut); in a room any side,
        // where its floor ends or a wall stands (it opens), found by looking out from its middle along its sides. Only
        // one whose 36 m hallway would run clear of everything, not right by the player if one can be. None: the exit the
        // state gave.
        private void PickExit(Vector3 feet)
        {
            exits.Clear();
            var starts = settings.StartExits;
            bool rooftop = false;
            if (starts != null)
                foreach (var e in starts)
                    if (e != null && Flat(e.spot - goal) < 1.5f) rooftop = true;
            if (rooftop)
            {
                // A start rooftop with its own exits (the kit rooftop) uses those.
                var own = RooftopStartExits.Current();
                if (own != null) starts = own;
                foreach (var e in starts)
                {
                    if (e == null) continue;
                    var way = new Vector3(e.outward.x, 0f, e.outward.z);
                    if (way.sqrMagnitude > 0.01f) exits.Add(new Exit { spot = e.spot, way = way.normalized, key = e.name, walls = Mathf.Max(0.5f, e.walls) });
                }
            }
            else LookOut(feet.y);
            for (int i = exits.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (exits[i], exits[j]) = (exits[j], exits[i]);
            }
            // (User 2026-12-25: "make the green path not only go south, make it can go to more direction": first one that goes
            // another way than the last one did.)
            for (int pass = 0; pass < 3; pass++)
            {
                foreach (var e in exits)
                {
                    if (pass < 2 && Flat(e.spot - feet) < settings.MinExitDistance) continue;
                    if (pass == 0 && Vector3.Dot(e.way, lastWay) > 0.9f) continue;
                    if (!HallwayClear(e.spot, e.way, e.walls)) continue;
                    lastWay = e.way;
                    goal = e.spot;
                    outwardHint = e.way;
                    exitKey = e.key;
                    exitWalls = e.walls;
                    PickedExit = !string.IsNullOrEmpty(e.key) ? e.key : e.spot.ToString("F1") + " " + e.way.ToString("F0");
                    return;
                }
            }
            PickedExit = "given";
        }

        // Out from the room's middle along its four sides (a few lines side by side), where the floor ends or a wall stands.
        private void LookOut(float floorGuess)
        {
            float floorY = GreenPath.FloorHeight(new Vector3(centre.x, floorGuess, centre.z), floorGuess);
            foreach (var way in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
            {
                var across = Vector3.Cross(Vector3.up, way);
                foreach (float o in LookOffsets)
                {
                    var start = new Vector3(centre.x, floorY, centre.z) + across * o;
                    if (!FloorAt(start, floorY)) continue;
                    if (!Edge(start, way, floorY, out var spot)) continue;
                    // (Not along the room's very corner, half the hallway past the side wall.)
                    var beside = spot - way * 1.2f;
                    if (!FloorAt(beside + across * 0.9f, floorY) || !FloorAt(beside - across * 0.9f, floorY)) continue;
                    exits.Add(new Exit { spot = spot, way = way, walls = 1.5f });
                }
            }
        }

        // From Start along Way over the floor, the first place a wall of the room stands (the way out goes through it) or
        // the floor ends, at most 15 m out; a floor's end only with open drop beyond it, so a hole in the floor is not a
        // way out.
        private bool Edge(Vector3 start, Vector3 way, float floorY, out Vector3 spot)
        {
            const float step = 0.25f;
            spot = start;
            var last = start;
            for (float d = step; d <= 15f; d += step)
            {
                if (Physics.Raycast(last + Vector3.up * 1.1f, way, out var wall, step + 0.01f, ~(1 << 2), QueryTriggerInteraction.Ignore) &&
                    !Players(wall.collider))
                {
                    // A wall of the room still standing opens (the floor may go on past it); anything else in the way (big
                    // furniture the hole kept) is no way out.
                    if (WallPiece(wall.collider.transform) == null) return false;
                    spot = new Vector3(wall.point.x, floorY, wall.point.z);
                    return d > 2f;
                }
                var next = start + way * d;
                if (!FloorAt(next, floorY))
                {
                    spot = last;
                    return d > 2f && OpenBeyond(last + way * 0.5f, way, floorY);
                }
                last = next;
            }
            return false;
        }

        // No floor from here on along the way for 5 m.
        private bool OpenBeyond(Vector3 from, Vector3 way, float floorY)
        {
            for (float d = 0f; d <= 5f; d += 0.5f)
                if (FloorAt(from + way * d, floorY)) return false;
            return true;
        }

        // Floor (a flat, solid surface) about Floor Y under this point, and not a fall area: the scene's invisible Ground
        // runs on under the black past the rooms' floors (the playroom's corners), but a fall edge covers it there.
        private static bool FloorAt(Vector3 p, float floorY)
        {
            if (!Physics.Raycast(new Vector3(p.x, floorY + 1f, p.z), Vector3.down, out var hit, 1.8f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                return false;
            return hit.normal.y > 0.6f && Mathf.Abs(hit.point.y - floorY) < 0.4f && !Players(hit.collider) &&
                   !FallEdge.Covers(hit.point + Vector3.up * 0.5f);
        }

        // Nothing solid where the hallway would run (from just past the wall out to its far end).
        private bool HallwayClear(Vector3 spot, Vector3 way, float walls)
        {
            var from = spot + way * walls + Vector3.up * 1.1f;
            var half = new Vector3(0.75f, 0.75f, 0.05f);
            foreach (var hit in Physics.BoxCastAll(from, half, way, Quaternion.LookRotation(way, Vector3.up), settings.HallwayMax + 1f,
                         ~(1 << 2), QueryTriggerInteraction.Ignore))
            {
                if (hit.collider == null || Players(hit.collider)) continue;
                return false;
            }
            return true;
        }

        private static bool Players(Collider c) => c != null && c.GetComponentInParent<XROrigin>() != null;

        // ---------- the doorway ----------

        // The way out from the room's middle through the exit spot: along whichever of the world's axes is nearest (the
        // rooms' walls run along them).
        private static Vector3 AxisOut(Vector3 spot, Vector3 middle)
        {
            var d = spot - middle;
            d.y = 0f;
            if (d.sqrMagnitude < 0.0001f) return Vector3.forward;
            return Mathf.Abs(d.x) >= Mathf.Abs(d.z) ? new Vector3(Mathf.Sign(d.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(d.z));
        }

        // The wall where the hallway goes out opens: every piece of the room's kit (a wall, a door, a window: what stands
        // under its set) or the rooftop's battlements in a 1.2 m wide doorway there sinks into the floor (and rises again
        // after the teleport, or at once if the run stops).
        private void OpenDoorway(Vector3 door)
        {
            var across = new Vector3(Mathf.Abs(outward.z), 0f, Mathf.Abs(outward.x));
            var size = new Vector3(Mathf.Abs(outward.x) * 1.2f + across.x * 1.2f, 2f, Mathf.Abs(outward.z) * 1.2f + across.z * 1.2f);
            // (Deeper where the walls are: a rooftop corner.)
            float deep = Mathf.Max(0f, exitWalls - 1.5f);
            size += new Vector3(Mathf.Abs(outward.x), 0f, Mathf.Abs(outward.z)) * deep;
            var doorway = new Bounds(door + Vector3.up * 1.2f + outward * (deep * 0.5f), size);
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer) continue;
                if (!r.bounds.Intersects(doorway)) continue;
                // A model with a cut copy (the rooftop's walls, its battlements): the copy goes in, the wall's colliders off.
                if (Swap(r, doorway)) continue;
                if (Decor(r, doorway)) continue;
                var piece = WallPiece(r.transform);
                if (piece == null || opened.Exists(p => p.transform == piece)) continue;
                float depth = Height(piece) + 0.1f;
                var drop = piece.parent != null ? piece.parent.InverseTransformVector(Vector3.down * depth) : Vector3.down * depth;
                opened.Add(new Piece { transform = piece, local = piece.localPosition, drop = drop });
            }
            if (opened.Count > 0) Slide(true, 0.8f);
            if (swapped.Count > 0) Physics.SyncTransforms();
        }

        private bool Swap(Renderer r, Bounds doorway)
        {
            Mesh whole = null;
            MeshFilter filter = null;
            var skin = r as SkinnedMeshRenderer;
            if (skin != null) whole = skin.sharedMesh;
            else if (r.TryGetComponent(out filter)) whole = filter.sharedMesh;
            var cut = settings.OpenedFor(whole, exitKey);
            if (cut == null)
            {
                // The rooftop's battlements without their cut copy (Set Up Green Path not run since): they can't sink
                // (the rooftop's Animator holds them), so they hide while the hallway is there.
                if (!r.name.EndsWith("Battlements")) return false;
                r.enabled = false;
                hidden.Add(r);
                ShutColliders(r, doorway);
                return true;
            }
            if (skin != null) skin.sharedMesh = cut;
            else filter.sharedMesh = cut;
            swapped.Add((skin != null ? skin : filter, whole));
            ShutColliders(r, doorway);
            return true;
        }

        // What stands on the start rooftop's corners (candy canes, the small tree, gifts, pebbles) is out of sight while the
        // hallway goes out there.
        private bool Decor(Renderer r, Bounds doorway)
        {
            if (string.IsNullOrEmpty(exitKey)) return false;
            Transform decor = null;
            for (var p = r.transform; p != null && decor == null; p = p.parent)
                if (p.name.StartsWith("Xmas_") && !p.name.StartsWith("Xmas_Snow") || p.name.Contains("_Pebble.")) decor = p;
            if (decor == null) return false;
            r.enabled = false;
            hidden.Add(r);
            foreach (var c in decor.GetComponentsInChildren<Collider>())
            {
                if (c.isTrigger || !c.enabled || !c.bounds.Intersects(doorway)) continue;
                c.enabled = false;
                shut.Add(c);
            }
            return true;
        }

        private void ShutColliders(Renderer r, Bounds doorway)
        {
            // (The start rooftop's low walls are one skinned model: their boxes are on its bones.)
            var skin = r as SkinnedMeshRenderer;
            bool bones = skin != null && skin.rootBone != null;
            foreach (var c in (bones ? skin.rootBone : r.transform).GetComponentsInChildren<Collider>())
            {
                if (bones && !c.name.StartsWith("Bone.")) continue;
                if (c.isTrigger || !c.enabled || !c.bounds.Intersects(doorway)) continue;
                // A long wall (a side wall of the rooftop's south arm, 28 m) only opens where the doorway is: its box is
                // split in two round it, so the rest of the wall still stands.
                if (c is BoxCollider box && Split(box, doorway)) continue;
                c.enabled = false;
                shut.Add(c);
            }
        }

        // Half the gap a split wall leaves for the hallway (metres; the hallway is 1.6 m wide).
        private const float SplitHalfGap = 1.3f;
        private readonly List<(BoxCollider wall, Vector3 center, Vector3 size, BoxCollider added)> splits = new List<(BoxCollider, Vector3, Vector3, BoxCollider)>();

        private bool Split(BoxCollider wall, Bounds doorway)
        {
            var across = Vector3.Cross(Vector3.up, outward);
            var t = wall.transform;
            int axis = -1;
            float best = 0f;
            for (int i = 0; i < 3; i++)
            {
                var dir = i == 0 ? t.right : i == 1 ? t.up : t.forward;
                float along = Mathf.Abs(Vector3.Dot(dir, across));
                if (along > 0.6f && wall.size[i] * Mathf.Abs(t.lossyScale[i]) > 4f && along > best)
                {
                    best = along;
                    axis = i;
                }
            }
            if (axis < 0) return false;
            float scale = Mathf.Max(0.0001f, Mathf.Abs(t.lossyScale[axis]));
            float door = t.InverseTransformPoint(doorway.center)[axis];
            // (A way out at 45 degrees takes more of a wall.)
            float gap = SplitHalfGap / best / scale;
            float min = wall.center[axis] - wall.size[axis] * 0.5f, max = wall.center[axis] + wall.size[axis] * 0.5f;
            float aMax = Mathf.Clamp(door - gap, min, max), bMin = Mathf.Clamp(door + gap, min, max);
            var oldCenter = wall.center;
            var oldSize = wall.size;
            BoxCollider added = null;
            if (max - bMin > 0.05f)
            {
                added = wall.gameObject.AddComponent<BoxCollider>();
                added.sharedMaterial = wall.sharedMaterial;
                var c = oldCenter; var s = oldSize;
                c[axis] = (bMin + max) * 0.5f;
                s[axis] = max - bMin;
                added.center = c;
                added.size = s;
            }
            if (aMax - min > 0.05f)
            {
                var c = oldCenter; var s = oldSize;
                c[axis] = (min + aMax) * 0.5f;
                s[axis] = aMax - min;
                wall.center = c;
                wall.size = s;
            }
            else wall.enabled = false;
            splits.Add((wall, oldCenter, oldSize, added));
            return true;
        }

        // The piece of the room that stands in the doorway: the child of the room set (Mini, Big, Living, Play) that the
        // renderer is part of, or the rooftop's battlements when they have no cut copy. Null for anything else
        // (furniture, the floor, props).
        private Transform WallPiece(Transform t)
        {
            for (var p = t; p != null; p = p.parent)
            {
                if (p.name.EndsWith("Battlements")) return null;
                var parent = p.parent;
                if (parent == null) break;
                string n = parent.name;
                // The kit rooftop's battlements (pieces under Rooftop_Base_Kit's "Rooftop Kit"; its plaza corners are
                // walled, user 2026-12-01) sink like a room's wall.
                if (n == "Rooftop Kit" && p.name.Contains("Battlement")) return p;
                if ((n == "Mini" || n == "Big" || n == "Living" || n == "Play") && parent.parent != null && parent.parent.name.Contains("_Kit_Base"))
                    return p;
            }
            return null;
        }

        private static float Height(Transform piece)
        {
            bool any = false;
            var box = new Bounds();
            foreach (var r in piece.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer) continue;
                if (!any)
                {
                    box = r.bounds;
                    any = true;
                }
                else box.Encapsulate(r.bounds);
            }
            return any ? box.size.y : 3f;
        }

        private void Slide(bool open, float seconds)
        {
            if (sliding != null) StopCoroutine(sliding);
            sliding = StartCoroutine(Sliding(open ? 1f : 0f, seconds));
        }

        private IEnumerator Sliding(float to, float seconds)
        {
            while (!Mathf.Approximately(openShare, to))
            {
                openShare = Mathf.MoveTowards(openShare, to, Time.deltaTime / Mathf.Max(0.05f, seconds));
                Place(openShare);
                yield return null;
            }
            sliding = null;
        }

        private void Place(float share)
        {
            float eased = share * share * (3f - 2f * share);
            foreach (var p in opened)
                if (p.transform != null) p.transform.localPosition = p.local + p.drop * eased;
            Physics.SyncTransforms();
        }

        // Every piece back where it stood, at once.
        private void CloseNow()
        {
            Unswap();
            if (opened.Count == 0) return;
            openShare = 0f;
            Place(0f);
            opened.Clear();
        }

        // The cut models get their whole mesh back and the wall's colliders come on again.
        private void Unswap()
        {
            foreach (var (renderer, whole) in swapped)
            {
                if (renderer is SkinnedMeshRenderer skin && skin != null) skin.sharedMesh = whole;
                else if (renderer is MeshFilter filter && filter != null) filter.sharedMesh = whole;
            }
            swapped.Clear();
            foreach (var r in hidden)
                if (r != null) r.enabled = true;
            hidden.Clear();
            foreach (var c in shut)
                if (c != null) c.enabled = true;
            shut.Clear();
            foreach (var (wall, center, size, added) in splits)
            {
                if (added != null) Destroy(added);
                if (wall == null) continue;
                wall.center = center;
                wall.size = size;
                wall.enabled = true;
            }
            splits.Clear();
        }

        // ---------- the player ----------

        /// <summary>Where the last jump put the player's head (for tests).</summary>
        public Vector3 LandedAt { get; private set; }

        // A random spot up to Landing Spread metres off the middle (x and z), with the next room's floor under it (within
        // 0.5 m of the middle's height) and nothing solid in the player's way there; the middle if 12 tries find none.
        private Vector3 LandingSpot()
        {
            float spread = settings.LandingSpread;
            if (spread <= 0.01f) return centre;
            for (int i = 0; i < 12; i++)
            {
                var spot = centre + new Vector3(Random.Range(-spread, spread), 0f, Random.Range(-spread, spread));
                if (!Physics.Raycast(spot + Vector3.up * 1.5f, Vector3.down, out var hit, 3f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                    continue;
                if (Mathf.Abs(hit.point.y - centre.y) > 0.5f || Players(hit.collider)) continue;
                spot.y = hit.point.y;
                bool blocked = false;
                foreach (var c in Physics.OverlapCapsule(spot + Vector3.up * 0.45f, spot + Vector3.up * 1.6f, 0.3f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                {
                    if (c == hit.collider || Players(c)) continue;
                    blocked = true;
                    break;
                }
                if (!blocked) return spot;
            }
            return centre;
        }

        // Moves the player so their head is over the spot and their floor on its height (as Teleport Player does).
        private void MovePlayer(Vector3 spot)
        {
            var rig = origin.transform;
            var head = origin.Camera.transform;
            if (rig.TryGetComponent(out Game.Combat.PlayerLaunch launch)) launch.Stop();
            var offset = head.position - rig.position;
            rig.position = new Vector3(spot.x - offset.x, spot.y, spot.z - offset.z);
            Physics.SyncTransforms();
        }

        private Vector3 Feet()
        {
            var head = origin.Camera.transform.position;
            return new Vector3(head.x, origin.transform.position.y, head.z);
        }

        private Vector3 Goal() => target != null ? target.position : goal;

        private float StopShort() => kind == Kind.Lead ? settings.LeadStopShort : 0f;

        private static void PlayAt(AudioClip clip, float volume, Vector3 at)
        {
            if (clip == null) return;
            var go = new GameObject("Green_Path_Sound");
            go.transform.position = at;
            var source = go.AddComponent<AudioSource>();
            source.clip = clip;
            source.volume = volume;
            source.spatialBlend = 0.5f;
            source.minDistance = 2f;
            source.maxDistance = 20f;
            source.Play();
            Destroy(go, clip.length + 0.2f);
        }

        private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
    }
}
