using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Story;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Story > Set Up Green Path (user 2026-11-27: "a new way to go to the next room ... when we pick
    /// up the piece of the seed, from that point create a green light path, check the light that works as border of
    /// boss area, follow that green light path will reach to a zone to teleport player back to the center and the new
    /// room will come, like normal. We can use that green light path to lead Player at the start of the game to reach
    /// to the Fairy in tutorial stage. At the end of that green light path, when player reach that teleport zone,
    /// everything should be dark there only the green light path, then poof, create a teleport tube run around Player
    /// then move them to center"). Re-runnable; "Undo Green Path" takes the GAMESTAGES changes out (looks and settings stay).
    /// 1. Looks, rebuilt every run: Data/Effects/Green Path Line.mat (the boss arena border's line, seen from both
    ///    sides), Teleport Tube.mat + .png (light streaks, both sides), Prefabs/Story/Green_Path (the band, embers, soft
    ///    floor glows, pulse sparks, the zone: ring, glow, curtain, embers, light, hum) and Prefabs/Story/Teleport_Tube.
    ///    The particles use the bonfires' Danger Glow, the border's own glow.
    /// 2. Resources/Green Path Settings: made if missing; its two prefabs set, empty sounds filled.
    /// 3. GAMESTAGES (the open 2 Game Scene; SAVE IT after): each room's fight state, where it waited for the seed piece
    ///    and then went straight to its clean-up, now goes to a new "Green Path - ..." state first (Story Green Path, To
    ///    Exit Zone: the zone at the spot below, the player sent to the room's middle), and that state's FINISHED goes on
    ///    to the clean-up (the purple hole, the room goes, the next comes, as before). The walk to the Fairy ("Move to
    ///    Fairy") had a Story Green Path (Lead To Target: Fairy_Pos) until 2026-12-03: the user took it out ("no one
    ///    need that line"); a re-run takes it out, as does Story > Green Path: No Line To The Fairy.
    /// 4. The room changes on the way (user 2026-11-28: "when ever the path is show up, the purple hole should come and
    ///    clean everything ... when player reach to teleport point and get teleported back to the room, the new room
    ///    should already be ready"): each Story Green Path finishes Once It Shows, so the clean-up (the purple hole)
    ///    runs as the path shows; a "Green Path Out - ..." state (Story Green Path Wait: Player Is Out) holds the room's
    ///    GO until the player is out on the hallway past every room's walls (the start: before Clean Stage 1, which
    ///    sinks the rooftop they stand on); a "Green Path Arrive - ..." state (Teleported) right before the next room's
    ///    first state that needs the player opens the zone and waits for the teleport. Undo Green Path takes them out.
    /// The zones (the rooms sit at the world's middle; each moves to the nearest walkable floor within Exit Snap): start
    /// rooftop: a door in the south arm's east wall at its mouth, the hallway east (2026-11-28; the other arms are
    /// shut by their gates); storage room south-east; bedroom by the west W/C door; living room by
    /// the east double door (fixed, does nothing); playroom (the living room x1.5) east. Change one in its state's action.
    /// </summary>
    public static class GreenPathMenu
    {
        private const string Tag = "[Green Path]";
        private const string SettingsPath = "Assets/Resources/Green Path Settings.asset";
        private const string PathPrefabPath = "Assets/Prefabs/Story/Green_Path.prefab";
        private const string TubePrefabPath = "Assets/Prefabs/Story/Teleport_Tube.prefab";
        private const string HallwayPrefabPath = "Assets/Prefabs/Story/Green_Hallway.prefab";
        private const string FloorMaterialPath = "Assets/Data/Effects/Green Hallway Floor.mat";
        private const string PoleMaterialPath = "Assets/Data/Effects/Green Hallway Pole.mat";
        private const string OrbMaterialPath = "Assets/Data/Effects/Green Hallway Orb.mat";
        private const string RooftopPath = "Assets/Prefabs/Bases/Rooftop_Base_Z.prefab";
        private const string LineSourcePath = "Assets/Data/Effects/Boss Arena Line.mat";
        private const string GlowPath = "Assets/Data/Effects/Danger Glow.mat";
        private const string LinePath = "Assets/Data/Effects/Green Path Line.mat";
        private const string TubeMaterialPath = "Assets/Data/Effects/Teleport Tube.mat";
        private const string TubeTexturePath = "Assets/Data/Effects/Teleport Tube.png";
        private const string Sfx = "Assets/Audio/SFX/";
        private const string SciFi = "Assets/Audio/Kenney Audio/kenney_sci-fi-sounds/Audio/";
        private const string LeadState = "Move to Fairy";
        private const string FairyPoint = "Fairy_Pos";
        // The tutorial's path to the Fairy: off (user 2026-12-03, "no one need that line"); Story > Green Path: No Line To
        // The Fairy takes it out of the scene without a full Set Up.
        private const bool LeadToFairy = false;

        [MenuItem("Tools/429 Game/Story/Green Path: No Line To The Fairy")]
        public static void NoFairyLine()
        {
            var scene = SceneManager.GetActiveScene();
            int removed = 0;
            foreach (var fsm in Resources.FindObjectsOfTypeAll<PlayMakerFSM>())
            {
                if (fsm.gameObject.scene != scene || fsm.hideFlags != HideFlags.None || fsm.FsmName != "GAMESTAGES") continue;
                if (!fsm.Fsm.Initialized) fsm.Fsm.Init(fsm);
                var lead = fsm.Fsm.GetState(LeadState);
                if (lead == null) continue;
                lead.LoadActions();
                if (lead.ActionData.ActionCount != lead.Actions.Length)
                {
                    Debug.LogError($"{Tag} '{LeadState}' has an action that could not be read: left alone (saving would drop it).");
                    return;
                }
                int before = lead.Actions.Length;
                lead.Actions = lead.Actions.Where(a => !(a is StoryGreenPath)).ToArray();
                if (lead.Actions.Length == before) continue;
                removed += before - lead.Actions.Length;
                Undo.RecordObject(fsm, "No line to the Fairy");
                lead.SaveActions();
                EditorUtility.SetDirty(fsm);
            }
            if (removed > 0) EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"{Tag} " + (removed > 0 ? $"{removed} path(s) to the Fairy taken out of '{LeadState}'. SAVE 2 Game Scene." : $"no path to the Fairy in '{LeadState}': nothing changed."));
        }

        [MenuItem("Tools/429 Game/Story/Green Path: No Line To The Fairy", true)]
        private static bool CanNoFairyLine() => !EditorApplication.isPlayingOrWillChangePlaymode;

        // The fight state, its event to the clean-up, the clean-up, the new state, the zone's spot.
        private static readonly (string fight, string ev, string clean, string name, Vector3 exit)[] Rooms =
        {
            // The start: a door in the east wall of the rooftop's south arm, right at its mouth, ~8 m from the seed
            // (user 2026-11-28: the north, east and west arms are shut by their gates and seed locks, and not back down
            // the long south arm the player came in by). Start Outward sends the hallway east through it.
            ("Stage 1 - The Start", "next", "Clean Stage 1", "Green Path - Start", new Vector3(5.2f, 0f, -8.2f)),
            ("Mini Enemy", "next", "Clean Mini", "Green Path - Storage", new Vector3(0.05f, 0f, -3.75f)),
            ("Enemy1 - Wait", "next", "Clean Enemy 1", "Green Path - Bedroom", new Vector3(-3.75f, 0f, -2.3f)),
            ("Enemy2 - Wait", "FINISHED", "Clean Enemy 2", "Green Path - Living Room", new Vector3(4.5f, 0f, 1.5f)),
            ("Enemy 3 Stuffs", "FINISHED", "Clean Enemy 3", "Green Path - Playroom", new Vector3(10.65f, 0f, 0f)),
        };

        // The waits (user 2026-11-28): Player Is Out between the first two states (before the room goes), Teleported
        // between the last two (before the next room needs the player). Each on the first state's FINISHED.
        private static readonly (string room, string outFrom, string outTo, string arriveFrom, string arriveTo)[] Waits =
        {
            ("Green Path - Start", "Green Path - Start", "Clean Stage 1", "BRM_COME", "MiniBR_MagicTable"),
            ("Green Path - Storage", "Clean Mini", "BR_Mini_GO", "2.5 - BR", "Pumpkin_5"),
            ("Green Path - Bedroom", "Clean Enemy 1", "BR_GO", "BR_GO", "Bonus Round BR"),
            ("Green Path - Living Room", "Clean Enemy 2", "LR_GO", "Scale LR", "Pumpkin_7"),
            ("Green Path - Playroom", "Clean Enemy 3", "LR GO 4", "LR GO 4", "Bonus Round PR"),
        };

        // The start's door: its way out, the rooftop wall it is cut into, and the door's span along that wall's own long
        // axis (its local Z: -9.45 to -6.95 = 2.5 m round z -8.2, the wall's local frame is the world's in the game).
        private static readonly Vector3 StartOutward = Vector3.right;
        private const string StartWall = "Wall South Arm East";
        private static readonly Vector2 StartWindow = new Vector2(-9.45f, -6.95f);
        // The tutorial rooftop's ways out, one picked at random (user 2026-11-29: "make it random in every room"): a door in
        // either side wall of the south arm, right at its mouth (the N/E/W arms are shut; never back down the arm). Both
        // walls take the same window (their colliders share one frame).
        private static readonly (string name, string wall, Vector3 spot, Vector3 outward)[] StartExits =
        {
            ("East", "Wall South Arm East", new Vector3(5.2f, 0f, -8.2f), Vector3.right),
            ("West", "Wall South Arm West", new Vector3(-5.2f, 0f, -8.2f), Vector3.left),
            // (User 2026-12-25: "make the green path not only go south, make it can go to more direction".) Out over the
            // plaza's corners, between two arms: no wall name = the corner itself, cut at 45 degrees. Not the south east one:
            // the table and chairs stand there.
            ("North East", null, new Vector3(CornerSpot, 0f, CornerSpot), new Vector3(1f, 0f, 1f).normalized),
            ("North West", null, new Vector3(-CornerSpot, 0f, CornerSpot), new Vector3(-1f, 0f, 1f).normalized),
            ("South West", null, new Vector3(-CornerSpot, 0f, -CornerSpot), new Vector3(-1f, 0f, -1f).normalized),
        };
        // A corner's exit spot (x and z, just inside the low wall), how far out from it the walls reach, half the doorway.
        private const float CornerSpot = 5.2f, CornerWalls = 3.4f, CornerHalf = 1.25f;

        private static string OutName(string room) => room.Replace("Green Path - ", "Green Path Out - ");
        private static string ArriveName(string room) => room.Replace("Green Path - ", "Green Path Arrive - ");

        // Where a room's arrive wait goes on to: the Living room's goes to its Pumpkin Sparring ("Bonus Round LR", Set Up
        // Pumpkin Sparring) when that's there, so a re-run (or its undo) keeps the sparring in the flow.
        private static string ArriveTo(Fsm fsm, string arriveTo) =>
            arriveTo == "Pumpkin_7" && fsm.GetState("Bonus Round LR") != null ? "Bonus Round LR" : arriveTo;

        private static readonly Color Green = new Color(0.55f, 1f, 0.45f, 1f);

        [MenuItem("Tools/429 Game/Story/Set Up Green Path")]
        public static void SetUp()
        {
            var lineSource = AssetDatabase.LoadAssetAtPath<Material>(LineSourcePath);
            var glow = AssetDatabase.LoadAssetAtPath<Material>(GlowPath);
            if (lineSource == null || glow == null)
            {
                Debug.LogError($"{Tag} Needs {LineSourcePath} (Set Up Boss Arena Border makes it) and {GlowPath}; nothing changed.");
                return;
            }
            var notes = new List<string>();
            var line = LineMaterial(lineSource);
            var tubeMaterial = TubeMaterial(glow);
            Directory.CreateDirectory(Path.GetDirectoryName(PathPrefabPath));
            BuildPath(line, glow);
            BuildTube(tubeMaterial, line, glow);
            BuildHallway(line, glow);
            notes.Add("looks built (Green_Path, Teleport_Tube, Green_Hallway)");
            // The start's exit is on the rooftop's north end wall (its middle line 0.65 m past the exit spot).
            var doorways = RooftopExitDoorways();
            notes.Add($"rooftop doorway meshes: {doorways.Count}");
            notes.Add(Settings(doorways));
            notes.AddRange(Wire(false));
            AssetDatabase.SaveAssets();
            Debug.Log($"{Tag} {string.Join("; ", notes)}.");
        }

        [MenuItem("Tools/429 Game/Story/Green Path: Random Rooftop Exits")]
        public static void RandomRooftopExits()
        {
            var doorways = RooftopExitDoorways();
            var note = Settings(doorways);
            AssetDatabase.SaveAssets();
            Debug.Log($"{Tag} rooftop doorway meshes: {doorways.Count} ({string.Join(", ", doorways.ConvertAll(d => d.exit))}); {note}.");
        }

        [MenuItem("Tools/429 Game/Story/Green Path: Random Rooftop Exits", true)]
        private static bool CanRunExits() => !EditorApplication.isPlayingOrWillChangePlaymode;

        // Every Start Exit's doorway cut in the rooftop's battlements, named for its exit.
        private static List<(Mesh whole, Mesh opened, string exit)> RooftopExitDoorways()
        {
            var all = new List<(Mesh, Mesh, string)>();
            foreach (var e in StartExits)
                foreach (var (whole, opened) in e.wall == null ? CornerDoorways(e.name, e.spot, e.outward) : RooftopDoorways(e.wall, StartWindow, e.name == "East" ? null : e.name))
                    all.Add((whole, opened, e.name));
            return all;
        }

        [MenuItem("Tools/429 Game/Story/Undo Green Path")]
        public static void UndoGreenPath()
        {
            var notes = Wire(true);
            Debug.Log($"{Tag} {(notes.Count == 0 ? "nothing to undo" : string.Join("; ", notes))}.");
        }

        [MenuItem("Tools/429 Game/Story/Set Up Green Path", true)]
        [MenuItem("Tools/429 Game/Story/Undo Green Path", true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        // ---------- GAMESTAGES ----------

        private static List<string> Wire(bool undo)
        {
            var notes = new List<string>();
            PlayMakerFSM stages = null;
            foreach (var f in Resources.FindObjectsOfTypeAll<PlayMakerFSM>())
            {
                if (!f.gameObject.scene.IsValid() || f.FsmName != "GAMESTAGES") continue;
                stages = f;
                break;
            }
            if (stages == null)
            {
                notes.Add("GAMESTAGES NOT CHANGED: open 2 Game Scene and run it again");
                return notes;
            }
            if (!stages.Fsm.Initialized) stages.Fsm.Init(stages);
            var fsm = stages.Fsm;
            bool changed = false;
            if (undo)
            {
                foreach (var w in Waits)
                {
                    changed |= Between(fsm, w.outFrom, w.outTo, OutName(w.room), StoryGreenPathWait.Until.PlayerIsOut, true, notes);
                    changed |= Between(fsm, w.arriveFrom, ArriveTo(fsm, w.arriveTo), ArriveName(w.room), StoryGreenPathWait.Until.Teleported, true, notes);
                }
            }
            foreach (var room in Rooms)
            {
                var fight = fsm.GetState(room.fight);
                var clean = fsm.GetState(room.clean);
                var mine = fsm.GetState(room.name);
                var exit = fight?.Transitions.FirstOrDefault(t => t.EventName == room.ev);
                if (undo)
                {
                    if (exit != null && exit.ToState == room.name)
                    {
                        exit.ToState = room.clean;
                        notes.Add($"'{room.fight}' {room.ev} -> '{room.clean}' again");
                        changed = true;
                    }
                    if (mine != null)
                    {
                        fsm.States = fsm.States.Where(s => s != mine).ToArray();
                        notes.Add($"'{room.name}' removed");
                        changed = true;
                    }
                    continue;
                }
                if (fight == null || clean == null || exit == null)
                {
                    notes.Add($"'{room.fight}' ({room.ev}) or '{room.clean}' missing: skipped");
                    continue;
                }
                if (mine == null)
                {
                    var action = new StoryGreenPath();
                    action.Reset();
                    action.mode = StoryGreenPath.Mode.ToExitZone;
                    action.exitPosition = new FsmVector3 { Value = room.exit };
                    action.centre = new FsmVector3 { Value = Vector3.zero };
                    action.finishWhen = StoryGreenPath.FinishWhen.OnceItShows;
                    action.outward = room.name == Rooms[0].name ? new FsmVector3 { Value = StartOutward } : new FsmVector3 { UseVariable = true };
                    var at = fight.Position;
                    mine = new FsmState(fsm)
                    {
                        Name = room.name,
                        Position = new Rect((at.x + clean.Position.x) * 0.5f + 40f, (at.y + clean.Position.y) * 0.5f + 40f, at.width, at.height),
                        Actions = new FsmStateAction[] { action },
                        Transitions = new[] { new FsmTransition { FsmEvent = FsmEvent.Finished, ToState = room.clean } },
                    };
                    fsm.States = fsm.States.Append(mine).ToArray();
                    mine.SaveActions();
                    notes.Add($"'{room.name}' made (zone at {room.exit})");
                    changed = true;
                }
                else
                {
                    mine.LoadActions();
                    var path = mine.Actions.OfType<StoryGreenPath>().FirstOrDefault();
                    if (path != null && mine.ActionData.ActionCount == mine.Actions.Length)
                    {
                        bool save = false;
                        if (path.exitPosition == null || path.exitPosition.Value != room.exit)
                        {
                            path.exitPosition = new FsmVector3 { Value = room.exit };
                            notes.Add($"'{room.name}' exit -> {room.exit}");
                            save = true;
                        }
                        bool isStart = room.name == Rooms[0].name;
                        bool hasWay = path.outward != null && !path.outward.IsNone;
                        if (isStart ? !hasWay || path.outward.Value != StartOutward : hasWay)
                        {
                            path.outward = isStart ? new FsmVector3 { Value = StartOutward } : new FsmVector3 { UseVariable = true };
                            notes.Add($"'{room.name}' way out -> {(isStart ? StartOutward.ToString() : "auto")}");
                            save = true;
                        }
                        if (path.finishWhen != StoryGreenPath.FinishWhen.OnceItShows)
                        {
                            path.finishWhen = StoryGreenPath.FinishWhen.OnceItShows;
                            notes.Add($"'{room.name}' finishes once the path shows");
                            save = true;
                        }
                        if (save)
                        {
                            mine.SaveActions();
                            changed = true;
                        }
                    }
                    // On to the clean-up (or to the start's Green Path Out state, which leads there).
                    var on = mine.Transitions.FirstOrDefault(t => t.EventName == "FINISHED");
                    if (on == null)
                    {
                        mine.Transitions = mine.Transitions.Append(new FsmTransition { FsmEvent = FsmEvent.Finished, ToState = room.clean }).ToArray();
                        changed = true;
                    }
                    else if (on.ToState != room.clean && on.ToState != OutName(room.name))
                    {
                        on.ToState = room.clean;
                        changed = true;
                    }
                }
                if (exit.ToState != room.name)
                {
                    notes.Add($"'{room.fight}' {room.ev} -> '{room.name}' (was '{exit.ToState}')");
                    exit.ToState = room.name;
                    changed = true;
                }
            }

            // The start's purple hole right as the seed piece is taken (user 2026-11-28: "Right when Player pick the seed,
            // the purple hole should come and clean everything"): Clean Stage 1's shield goes first in Green Path - Start
            // and is switched off there (Clean Stage 1 still sinks the rooftop, once the player is out on the hallway).
            changed |= StartHole(fsm, undo, notes);

            // The room changes on the way: the waits.
            if (!undo)
            {
                foreach (var w in Waits)
                {
                    changed |= Between(fsm, w.outFrom, w.outTo, OutName(w.room), StoryGreenPathWait.Until.PlayerIsOut, false, notes);
                    changed |= Between(fsm, w.arriveFrom, ArriveTo(fsm, w.arriveTo), ArriveName(w.room), StoryGreenPathWait.Until.Teleported, false, notes);
                }
            }

            // The walk to the Fairy at the start.
            var lead = fsm.GetState(LeadState);
            if (lead == null) notes.Add($"no '{LeadState}': no path to the Fairy");
            else
            {
                lead.LoadActions();
                if (lead.ActionData.ActionCount != lead.Actions.Length)
                    notes.Add($"'{LeadState}' has an action that could not be read: left alone (saving would drop it)");
                else
                {
                    bool has = lead.Actions.OfType<StoryGreenPath>().Any();
                    // User 2026-12-03: "remove the green light go to the Fairy in tutorial stage, no one need that line":
                    // not added any more, and taken out by a re-run.
                    if ((undo || !LeadToFairy) && has)
                    {
                        lead.Actions = lead.Actions.Where(a => !(a is StoryGreenPath)).ToArray();
                        lead.SaveActions();
                        notes.Add($"path to the Fairy out of '{LeadState}'");
                        changed = true;
                    }
                    else if (!undo && LeadToFairy && !has)
                    {
                        var fairy = SceneObject(stages.gameObject.scene, FairyPoint);
                        if (fairy == null) notes.Add($"no {FairyPoint} in the scene: no path to the Fairy");
                        else
                        {
                            var action = new StoryGreenPath();
                            action.Reset();
                            action.mode = StoryGreenPath.Mode.LeadToTarget;
                            action.target = new FsmGameObject { Value = fairy };
                            lead.Actions = lead.Actions.Append(action).ToArray();
                            lead.SaveActions();
                            notes.Add($"path to the Fairy ({FairyPoint}) last in '{LeadState}'");
                            changed = true;
                        }
                    }
                }
            }
            if (changed)
            {
                EditorUtility.SetDirty(stages);
                EditorSceneManager.MarkSceneDirty(stages.gameObject.scene);
                notes.Add("SAVE 2 Game Scene");
            }
            else notes.Add(undo ? "GAMESTAGES already as before" : "GAMESTAGES already set");
            return notes;
        }

        private const string StartPath = "Green Path - Start";
        private const string StartClean = "Clean Stage 1";
        private const string Shield = "Shield_Sphere";

        // Clean Stage 1's Activate Game Objects (the shield = the purple hole, and the old clean-up's two smoke blasts that
        // the hole hides as it opens) move to the front of Green Path - Start, in their order: copies go there, the
        // originals are switched off (Undo: back on, the copies out). Clean Stage 1 keeps the rooftop's sinking and its wait.
        private static bool StartHole(Fsm fsm, bool undo, List<string> notes)
        {
            var path = fsm.GetState(StartPath);
            var clean = fsm.GetState(StartClean);
            if (clean == null) return false;
            clean.LoadActions();
            if (clean.ActionData.ActionCount != clean.Actions.Length)
            {
                notes.Add($"'{StartClean}' has an action that could not be read: the start's hole left alone");
                return false;
            }
            var originals = clean.Actions.OfType<ActivateGameObject>().Where(a => Target(a) != null).ToList();
            if (!originals.Any(a => Target(a).name == Shield))
            {
                notes.Add($"no {Shield} action in '{StartClean}': the start's hole left alone");
                return false;
            }
            bool changed = false;
            if (path != null)
            {
                path.LoadActions();
                if (path.ActionData.ActionCount != path.Actions.Length)
                {
                    notes.Add($"'{StartPath}' has an action that could not be read: the start's hole left alone");
                    return false;
                }
                var targets = new HashSet<GameObject>(originals.Select(Target));
                var copies = path.Actions.OfType<ActivateGameObject>().Where(a => Target(a) != null && targets.Contains(Target(a))).ToList();
                if (undo && copies.Count > 0)
                {
                    path.Actions = path.Actions.Where(a => !copies.Contains(a)).ToArray();
                    path.SaveActions();
                    changed = true;
                }
                else if (!undo)
                {
                    var missing = originals.Where(o => !copies.Any(c => Target(c) == Target(o))).ToList();
                    if (missing.Count > 0)
                    {
                        // Rebuilt in the originals' order, in front of the path.
                        var front = new List<FsmStateAction>();
                        foreach (var o in originals)
                        {
                            var have = copies.FirstOrDefault(c => Target(c) == Target(o));
                            front.Add(have ?? new ActivateGameObject
                            {
                                gameObject = new FsmOwnerDefault { OwnerOption = OwnerDefaultOption.SpecifyGameObject, GameObject = new FsmGameObject { Value = Target(o) } },
                                activate = new FsmBool { Value = o.activate == null || o.activate.Value },
                                recursive = new FsmBool { Value = o.recursive != null && o.recursive.Value },
                                resetOnExit = false,
                                everyFrame = false,
                            });
                        }
                        var rest = path.Actions.Where(a => !copies.Contains(a));
                        path.Actions = front.Concat(rest).ToArray();
                        path.SaveActions();
                        notes.Add($"'{StartPath}' now opens the purple hole as the seed piece is taken ({string.Join(", ", originals.Select(o => Target(o).name))})");
                        changed = true;
                    }
                }
            }
            bool wantOn = undo || path == null;
            bool flipped = false;
            foreach (var o in originals)
            {
                if (o.Enabled == wantOn) continue;
                o.Enabled = wantOn;
                flipped = true;
            }
            if (flipped)
            {
                clean.SaveActions();
                notes.Add($"'{StartClean}' activations {(wantOn ? "on again" : "switched off")}");
                changed = true;
            }
            return changed;
        }

        private static GameObject Target(ActivateGameObject a) =>
            a.gameObject != null && a.gameObject.OwnerOption == OwnerDefaultOption.SpecifyGameObject && a.gameObject.GameObject != null
                ? a.gameObject.GameObject.Value
                : null;

        // A Story Green Path Wait state put on From's FINISHED, leading on to To (made, or checked). Undo takes it out and
        // From leads to To again. A flow changed by hand since (From no longer leading to To) is left alone.
        private static bool Between(Fsm fsm, string from, string to, string name, StoryGreenPathWait.Until until, bool undo, List<string> notes)
        {
            var a = fsm.GetState(from);
            var b = fsm.GetState(to);
            var mine = fsm.GetState(name);
            var link = a?.Transitions.FirstOrDefault(t => t.EventName == "FINISHED");
            if (undo)
            {
                bool any = false;
                if (link != null && link.ToState == name)
                {
                    link.ToState = to;
                    any = true;
                }
                if (mine != null)
                {
                    fsm.States = fsm.States.Where(s => s != mine).ToArray();
                    any = true;
                }
                if (any) notes.Add($"'{name}' out ('{from}' -> '{to}' again)");
                return any;
            }
            if (a == null || b == null || link == null)
            {
                notes.Add($"'{from}' (FINISHED) or '{to}' missing: no '{name}'");
                return false;
            }
            if (link.ToState != to && link.ToState != name)
            {
                notes.Add($"'{from}' FINISHED goes to '{link.ToState}', not '{to}': no '{name}' (left alone)");
                return false;
            }
            bool changed = false;
            if (mine == null)
            {
                var wait = new StoryGreenPathWait();
                wait.Reset();
                wait.until = until;
                var pa = a.Position;
                var pb = b.Position;
                mine = new FsmState(fsm)
                {
                    Name = name,
                    Position = new Rect((pa.x + pb.x) * 0.5f + 30f, (pa.y + pb.y) * 0.5f + 30f, Mathf.Max(pa.width, 170f), pa.height),
                    Actions = new FsmStateAction[] { wait },
                    Transitions = new[] { new FsmTransition { FsmEvent = FsmEvent.Finished, ToState = to } },
                };
                fsm.States = fsm.States.Append(mine).ToArray();
                mine.SaveActions();
                notes.Add($"'{name}' made between '{from}' and '{to}'");
                changed = true;
            }
            else
            {
                var on = mine.Transitions.FirstOrDefault(t => t.EventName == "FINISHED");
                if (on == null)
                {
                    mine.Transitions = mine.Transitions.Append(new FsmTransition { FsmEvent = FsmEvent.Finished, ToState = to }).ToArray();
                    changed = true;
                }
                else if (on.ToState != to)
                {
                    on.ToState = to;
                    changed = true;
                }
            }
            if (link.ToState != name)
            {
                link.ToState = name;
                changed = true;
            }
            return changed;
        }

        private static GameObject SceneObject(Scene scene, string name)
        {
            foreach (var root in scene.GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    if (t.name == name) return t.gameObject;
            return null;
        }

        // ---------- settings ----------

        private static string Settings(List<(Mesh whole, Mesh opened, string exit)> doorways)
        {
            var settings = AssetDatabase.LoadAssetAtPath<GreenPathSettings>(SettingsPath);
            bool made = false;
            if (settings == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath));
                settings = ScriptableObject.CreateInstance<GreenPathSettings>();
                AssetDatabase.CreateAsset(settings, SettingsPath);
                made = true;
            }
            var so = new SerializedObject(settings);
            so.FindProperty("pathPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(PathPrefabPath);
            so.FindProperty("tubePrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(TubePrefabPath);
            so.FindProperty("hallwayPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(HallwayPrefabPath);
            var list = so.FindProperty("doorways");
            list.arraySize = doorways.Count;
            for (int i = 0; i < doorways.Count; i++)
            {
                var item = list.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("whole").objectReferenceValue = doorways[i].whole;
                item.FindPropertyRelative("opened").objectReferenceValue = doorways[i].opened;
                item.FindPropertyRelative("exit").stringValue = doorways[i].exit;
            }
            var exits = so.FindProperty("startExits");
            exits.arraySize = StartExits.Length;
            for (int i = 0; i < StartExits.Length; i++)
            {
                var item = exits.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("name").stringValue = StartExits[i].name;
                item.FindPropertyRelative("spot").vector3Value = StartExits[i].spot;
                item.FindPropertyRelative("outward").vector3Value = StartExits[i].outward;
                item.FindPropertyRelative("walls").floatValue = StartExits[i].wall == null ? CornerWalls : 1.5f;
            }
            Fill(so, "appearSound", Sfx + "A_magical_glowing.wav");
            Fill(so, "zoneHum", SciFi + "forceField_000.ogg");
            Fill(so, "poofSound", Sfx + "stage_swap_poof_1.wav");
            Fill(so, "tubeSound", SciFi + "forceField_002.ogg");
            Fill(so, "jumpSound", Sfx + "fairy_teleport_blink_1.wav");
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
            return (made ? "made " : "updated ") + SettingsPath;
        }

        private static void Fill(SerializedObject so, string field, string clipPath)
        {
            var p = so.FindProperty(field);
            if (p != null && p.objectReferenceValue == null) p.objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
        }

        // ---------- materials ----------

        // The boss border's line material, seen from both sides (the band lies flat on the floor).
        private static Material LineMaterial(Material source)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(LinePath);
            if (m == null)
            {
                m = new Material(source) { name = "Green Path Line" };
                AssetDatabase.CreateAsset(m, LinePath);
            }
            m.SetFloat("_Cull", 0f);
            EditorUtility.SetDirty(m);
            return m;
        }

        // The glow with streaks of light that run up the tube, seen from inside too.
        private static Material TubeMaterial(Material glow)
        {
            var texture = TubeTexture();
            var m = AssetDatabase.LoadAssetAtPath<Material>(TubeMaterialPath);
            if (m == null)
            {
                m = new Material(glow) { name = "Teleport Tube" };
                AssetDatabase.CreateAsset(m, TubeMaterialPath);
            }
            m.mainTexture = texture;
            m.mainTextureScale = Vector2.one;
            m.mainTextureOffset = Vector2.zero;
            m.SetFloat("_Cull", 0f);
            EditorUtility.SetDirty(m);
            return m;
        }

        // Light streaks: each column its own brightness with soft dashes running up it; repeats both ways.
        private static Texture2D TubeTexture()
        {
            var full = Path.Combine(Path.GetDirectoryName(Application.dataPath), TubeTexturePath);
            if (!File.Exists(full))
            {
                const int w = 128, h = 64;
                var random = new System.Random(429);
                var column = new float[w];
                var phase = new float[w];
                var dashes = new int[w];
                for (int x = 0; x < w; x++)
                {
                    column[x] = random.NextDouble() < 0.28 ? 0.7f + 0.3f * (float)random.NextDouble() : 0.06f + 0.3f * (float)random.NextDouble();
                    phase[x] = (float)random.NextDouble();
                    dashes[x] = 1 + random.Next(3);
                }
                var soft = new float[w];
                for (int x = 0; x < w; x++) soft[x] = 0.25f * column[(x + w - 1) % w] + 0.5f * column[x] + 0.25f * column[(x + 1) % w];
                var picture = new Texture2D(w, h, TextureFormat.RGBA32, false);
                for (int y = 0; y < h; y++)
                {
                    float v = (y + 0.5f) / h;
                    for (int x = 0; x < w; x++)
                    {
                        float wave = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * (v * dashes[x] + phase[x]));
                        float a = Mathf.Clamp01(soft[x] * (0.35f + 0.65f * wave));
                        picture.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                }
                Directory.CreateDirectory(Path.GetDirectoryName(full));
                File.WriteAllBytes(full, picture.EncodeToPNG());
                Object.DestroyImmediate(picture);
                AssetDatabase.ImportAsset(TubeTexturePath);
                if (AssetImporter.GetAtPath(TubeTexturePath) is TextureImporter importer)
                {
                    importer.wrapMode = TextureWrapMode.Repeat;
                    importer.alphaIsTransparency = true;
                    importer.mipmapEnabled = true;
                    importer.SaveAndReimport();
                }
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(TubeTexturePath);
        }

        // ---------- the path ----------

        private static void BuildPath(Material line, Material glow)
        {
            var preview = EditorSceneManager.NewPreviewScene();
            var root = new GameObject("Green_Path");
            SceneManager.MoveGameObjectToScene(root, preview);
            try
            {
                var path = root.AddComponent<GreenPath>();
                var band = Line(root.transform, "Path Line", line, true, LineAlignment.TransformZ, 0.26f);
                band.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                band.numCapVertices = 4;
                band.numCornerVertices = 3;

                var embers = Particles(root.transform, "Path Embers", glow, 500, ParticleSystemRenderMode.Billboard,
                    new Vector2(1.2f, 2.2f), new Vector2(0.035f, 0.075f), new Color(0.45f, 1f, 0.35f), new Color(0.8f, 1f, 0.65f),
                    new Vector2(0.15f, 0.5f), 0.2f, 0.12f, 0.6f);
                var floorGlow = Particles(root.transform, "Path Glow", glow, 220, ParticleSystemRenderMode.HorizontalBillboard,
                    new Vector2(1.6f, 2.6f), new Vector2(0.45f, 0.75f), new Color(0.35f, 1f, 0.3f, 0.2f), new Color(0.5f, 1f, 0.4f, 0.28f),
                    Vector2.zero, 0f, 0.3f, 0.65f);
                var sparks = Particles(root.transform, "Path Sparks", glow, 300, ParticleSystemRenderMode.Billboard,
                    new Vector2(0.3f, 0.6f), new Vector2(0.03f, 0.07f), new Color(0.75f, 1f, 0.7f), new Color(1f, 1f, 0.9f),
                    new Vector2(0.1f, 0.4f), 0.15f, 0.05f, 0.4f);

                var zone = Child(root.transform, "Zone");
                var ring = Line(zone, "Zone Ring", line, true, LineAlignment.TransformZ, 0.07f);
                ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                ring.loop = true;
                var zoneGlow = Particles(zone, "Zone Glow", glow, 24, ParticleSystemRenderMode.HorizontalBillboard,
                    new Vector2(1.2f, 1.8f), new Vector2(1.4f, 1.8f), new Color(0.4f, 1f, 0.35f, 0.3f), new Color(0.55f, 1f, 0.45f, 0.38f),
                    Vector2.zero, 0f, 0.3f, 0.6f);
                var curtain = Particles(zone, "Zone Curtain", glow, 220, ParticleSystemRenderMode.VerticalBillboard,
                    new Vector2(1.4f, 2.2f), new Vector2(1f, 1f), new Color(0.45f, 1f, 0.4f, 0.16f), new Color(0.6f, 1f, 0.5f, 0.12f),
                    new Vector2(0.03f, 0.12f), 0f, 0.3f, 0.7f);
                var curtainMain = curtain.main;
                curtainMain.startSize3D = true;
                curtainMain.startSizeX = new ParticleSystem.MinMaxCurve(0.3f, 0.45f);
                curtainMain.startSizeY = new ParticleSystem.MinMaxCurve(1.2f, 1.9f);
                curtainMain.startSizeZ = 1f;
                var zoneEmbers = Particles(zone, "Zone Embers", glow, 220, ParticleSystemRenderMode.Billboard,
                    new Vector2(1.2f, 2f), new Vector2(0.04f, 0.08f), new Color(0.5f, 1f, 0.4f), new Color(0.85f, 1f, 0.7f),
                    new Vector2(0.5f, 1.1f), 0.25f, 0.12f, 0.6f);
                var lightGo = Child(zone, "Zone Light");
                lightGo.localPosition = Vector3.up * 0.7f;
                var light = lightGo.gameObject.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(0.5f, 1f, 0.42f);
                light.range = 3.5f;
                light.intensity = 0f;
                light.shadows = LightShadows.None;
                var hum = Child(zone, "Zone Hum").gameObject.AddComponent<AudioSource>();
                hum.playOnAwake = false;
                hum.loop = true;
                hum.volume = 0f;
                hum.spatialBlend = 1f;
                hum.rolloffMode = AudioRolloffMode.Linear;
                hum.minDistance = 1f;
                hum.maxDistance = 9f;
                hum.dopplerLevel = 0f;
                var voice = Child(root.transform, "Voice").gameObject.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                voice.spatialBlend = 0.6f;
                voice.minDistance = 2f;
                voice.maxDistance = 15f;
                voice.dopplerLevel = 0f;

                var so = new SerializedObject(path);
                so.FindProperty("line").objectReferenceValue = band;
                so.FindProperty("embers").objectReferenceValue = embers;
                so.FindProperty("glow").objectReferenceValue = floorGlow;
                so.FindProperty("sparks").objectReferenceValue = sparks;
                so.FindProperty("zone").objectReferenceValue = zone;
                so.FindProperty("zoneRing").objectReferenceValue = ring;
                so.FindProperty("zoneGlow").objectReferenceValue = zoneGlow;
                so.FindProperty("zoneCurtain").objectReferenceValue = curtain;
                so.FindProperty("zoneEmbers").objectReferenceValue = zoneEmbers;
                so.FindProperty("zoneLight").objectReferenceValue = light;
                so.FindProperty("zoneHum").objectReferenceValue = hum;
                so.FindProperty("voice").objectReferenceValue = voice;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, PathPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
                EditorSceneManager.ClosePreviewScene(preview);
            }
        }

        // ---------- the tube ----------

        private static void BuildTube(Material tubeMaterial, Material line, Material glow)
        {
            var preview = EditorSceneManager.NewPreviewScene();
            var root = new GameObject("Teleport_Tube");
            SceneManager.MoveGameObjectToScene(root, preview);
            try
            {
                var tube = root.AddComponent<TeleportTube>();
                var body = Child(root.transform, "Tube");
                var filter = body.gameObject.AddComponent<MeshFilter>();
                var renderer = body.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = tubeMaterial;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                var rings = new LineRenderer[3];
                for (int i = 0; i < rings.Length; i++)
                {
                    rings[i] = Line(root.transform, "Ring " + (i + 1), line, false, LineAlignment.View, 0.035f);
                    rings[i].loop = true;
                }
                var sparks = Particles(root.transform, "Tube Sparks", glow, 400, ParticleSystemRenderMode.Billboard,
                    new Vector2(0.5f, 0.9f), new Vector2(0.03f, 0.06f), new Color(0.6f, 1f, 0.5f), new Color(0.95f, 1f, 0.85f),
                    Vector2.zero, 0.1f, 0.08f, 0.6f);
                var sound = Child(root.transform, "Tube Sound").gameObject.AddComponent<AudioSource>();
                sound.playOnAwake = false;
                sound.loop = true;
                sound.volume = 0f;
                sound.spatialBlend = 0f;

                var so = new SerializedObject(tube);
                so.FindProperty("tubeMesh").objectReferenceValue = filter;
                so.FindProperty("tube").objectReferenceValue = renderer;
                var list = so.FindProperty("rings");
                list.arraySize = rings.Length;
                for (int i = 0; i < rings.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = rings[i];
                so.FindProperty("sparks").objectReferenceValue = sparks;
                so.FindProperty("sound").objectReferenceValue = sound;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, TubePrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
                EditorSceneManager.ClosePreviewScene(preview);
            }
        }

        // ---------- the hallway ----------

        // The dark hallway out of the room: its floor (a dark box, solid and a teleport area like the rooms' own), a light
        // line for its edges, a post with a green orb, a green lamp, embers and the orbs' soft glow; Green Hallway sizes
        // and places them at run time.
        private static void BuildHallway(Material line, Material glow)
        {
            var floorMaterial = LitMaterial(FloorMaterialPath, "Green Hallway Floor", new Color(0.045f, 0.05f, 0.045f), 0.35f);
            // (the posts' pole material is gone with the poles)
            if (AssetDatabase.LoadAssetAtPath<Material>(PoleMaterialPath) != null) AssetDatabase.DeleteAsset(PoleMaterialPath);
            var orbMaterial = AssetDatabase.LoadAssetAtPath<Material>(OrbMaterialPath);
            if (orbMaterial == null)
            {
                orbMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "Green Hallway Orb" };
                AssetDatabase.CreateAsset(orbMaterial, OrbMaterialPath);
            }
            orbMaterial.SetColor("_BaseColor", new Color(0.62f, 1f, 0.5f, 1f));
            EditorUtility.SetDirty(orbMaterial);

            var preview = EditorSceneManager.NewPreviewScene();
            var root = new GameObject("Green_Hallway");
            SceneManager.MoveGameObjectToScene(root, preview);
            try
            {
                var hall = root.AddComponent<GreenHallway>();
                var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
                floor.name = "Floor";
                floor.transform.SetParent(root.transform, false);
                var floorRenderer = floor.GetComponent<MeshRenderer>();
                floorRenderer.sharedMaterial = floorMaterial;
                floorRenderer.shadowCastingMode = ShadowCastingMode.Off;
                int teleportLayer = LayerMask.NameToLayer("Teleport");
                if (teleportLayer >= 0) floor.layer = teleportLayer;
                var area = floor.AddComponent<UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation.TeleportationArea>();
                var rooftop = AssetDatabase.LoadAssetAtPath<GameObject>(RooftopPath);
                var source = rooftop != null ? rooftop.transform.Find("Teleport Area") : null;
                var sourceArea = source != null ? source.GetComponent<UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation.TeleportationArea>() : null;
                if (sourceArea != null) area.interactionLayers = sourceArea.interactionLayers;

                var edge = Line(root.transform, "Edge", line, true, LineAlignment.TransformZ, 0.1f);
                edge.numCapVertices = 3;

                // A runway light: a flat green dot on the floor (user 2026-11-27: "remove the pole, leave only the green dot
                // on the ground, like the one that lit the way for plane").
                var post = new GameObject("Light Dot");
                post.transform.SetParent(root.transform, false);
                var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                orb.name = "Dot";
                Object.DestroyImmediate(orb.GetComponent<Collider>());
                orb.transform.SetParent(post.transform, false);
                orb.transform.localPosition = new Vector3(0f, 0.02f, 0f);
                orb.transform.localScale = new Vector3(0.14f, 0.06f, 0.14f);
                var orbRenderer = orb.GetComponent<MeshRenderer>();
                orbRenderer.sharedMaterial = orbMaterial;
                orbRenderer.shadowCastingMode = ShadowCastingMode.Off;
                post.SetActive(false);

                var lampGo = Child(root.transform, "Lamp");
                var lamp = lampGo.gameObject.AddComponent<Light>();
                lamp.type = LightType.Point;
                lamp.color = new Color(0.5f, 1f, 0.42f);
                lamp.range = 3.4f;
                lamp.intensity = 0f;
                lamp.shadows = LightShadows.None;
                lampGo.gameObject.SetActive(false);

                var embers = Particles(root.transform, "Embers", glow, 400, ParticleSystemRenderMode.Billboard,
                    new Vector2(1.2f, 2.2f), new Vector2(0.035f, 0.07f), new Color(0.45f, 1f, 0.35f), new Color(0.8f, 1f, 0.65f),
                    new Vector2(0.2f, 0.6f), 0.2f, 0.12f, 0.6f);
                var lampGlow = Particles(root.transform, "Lamp Glow", glow, 200, ParticleSystemRenderMode.Billboard,
                    new Vector2(0.9f, 1.3f), new Vector2(0.3f, 0.42f), new Color(0.45f, 1f, 0.4f, 0.45f), new Color(0.6f, 1f, 0.5f, 0.55f),
                    Vector2.zero, 0f, 0.3f, 0.6f);

                var so = new SerializedObject(hall);
                so.FindProperty("floor").objectReferenceValue = floor.transform;
                so.FindProperty("edge").objectReferenceValue = edge;
                so.FindProperty("post").objectReferenceValue = post;
                so.FindProperty("lamp").objectReferenceValue = lamp;
                so.FindProperty("embers").objectReferenceValue = embers;
                so.FindProperty("lampGlow").objectReferenceValue = lampGlow;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, HallwayPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
                EditorSceneManager.ClosePreviewScene(preview);
            }
        }

        private static Material LitMaterial(string path, string name, Color colour, float smoothness)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", colour);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(m);
            return m;
        }

        // ---------- the rooftop's doorway ----------

        // The start rooftop's walls (with their crenellations) are one mesh, the battlements, under a bone the rooftop's
        // Animator holds every frame (so they can't sink like the rooms' kit pieces): a copy with the door cut out of
        // the wall is saved as a mesh asset and Green Path Run swaps it in while the hallway is there. The wall is found
        // by its own collider (under the battlements, so the box holds in any pose). Window (its local Z span along the
        // wall, x < y) cuts only a door of that width out of a long wall, slicing the triangles at its two edges, and
        // everything above it (the crenellations); no window: the whole wall's box, a little bigger. Made fresh every run.
        private static List<(Mesh whole, Mesh opened)> RooftopDoorways(string wallName, Vector2 window, string suffix = null)
        {
            var result = new List<(Mesh, Mesh)>();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RooftopPath);
            if (prefab == null) return result;
            var preview = EditorSceneManager.NewPreviewScene();
            var root = (GameObject)PrefabUtility.InstantiatePrefab(prefab, preview);
            try
            {
                foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (!r.name.EndsWith("Battlements") || !r.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null) continue;
                    BoxCollider wall = null;
                    foreach (var c in r.GetComponentsInChildren<BoxCollider>(true))
                        if (c.name == wallName) wall = c;
                    if (wall == null)
                    {
                        Debug.LogWarning($"{Tag} {r.name} has no '{wallName}' collider: no rooftop doorway.");
                        continue;
                    }
                    var wallToBat = r.transform.worldToLocalMatrix * wall.transform.localToWorldMatrix;
                    var whole = filter.sharedMesh;
                    // The cut, in the wall's own space: its box, 0.25 m wider round, up to 1.5 m over its top; with a
                    // window, only that span along the wall's Z.
                    var min = wall.center - wall.size * 0.5f - Vector3.one * 0.25f;
                    var max = wall.center + wall.size * 0.5f + new Vector3(0.25f, 1.5f, 0.25f);
                    bool windowed = window.y > window.x;
                    if (windowed)
                    {
                        min.z = window.x;
                        max.z = window.y;
                    }
                    int removed;
                    var cut = CutBox(whole, wallToBat.inverse, min, max, windowed, out removed);
                    cut.name = whole.name + " (" + wallName + " open)";
                    string path = "Assets/Data/Effects/Rooftop Doorway - " + whole.name + (string.IsNullOrEmpty(suffix) ? "" : " - " + suffix) + ".asset";
                    if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null) AssetDatabase.DeleteAsset(path);
                    AssetDatabase.CreateAsset(cut, path);
                    result.Add((whole, AssetDatabase.LoadAssetAtPath<Mesh>(path)));
                    Debug.Log($"{Tag} {whole.name}: {removed} of {whole.triangles.Length / 3} triangles cut ('{wallName}'{(windowed ? $" z {window.x}..{window.y}" : "")}) -> {path}");
                    // The Christmas snow caps on the battlements' tops (a child of theirs, off on Halloween): the caps over
                    // the doorway go with it, or they'd hang in the air (user 2026-12-09). Green Path Run swaps them like
                    // the battlements (any model with a cut copy). Run this again after the Christmas Decor makes new caps.
                    foreach (var caps in r.GetComponentsInChildren<MeshFilter>(true))
                    {
                        if (caps == filter || !windowed || caps.sharedMesh == null || !caps.name.StartsWith("Xmas_Snow_Caps")) continue;
                        var capsToWall = wallToBat.inverse * (r.transform.worldToLocalMatrix * caps.transform.localToWorldMatrix);
                        var capsCut = CutPieces(caps.sharedMesh, capsToWall, min, max, out int capsGone);
                        capsCut.name = caps.sharedMesh.name + " (" + wallName + " open)";
                        string capsPath = "Assets/Data/Effects/Rooftop Doorway - " + caps.sharedMesh.name + (string.IsNullOrEmpty(suffix) ? "" : " - " + suffix) + ".asset";
                        if (AssetDatabase.LoadAssetAtPath<Mesh>(capsPath) != null) AssetDatabase.DeleteAsset(capsPath);
                        AssetDatabase.CreateAsset(capsCut, capsPath);
                        result.Add((caps.sharedMesh, AssetDatabase.LoadAssetAtPath<Mesh>(capsPath)));
                        Debug.Log($"{Tag} {caps.sharedMesh.name}: {capsGone} snow caps over the doorway taken off -> {capsPath}");
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(root);
                EditorSceneManager.ClosePreviewScene(preview);
            }
            // The first try's cut of the rooftop's main model (it has no wall there) is not used any more.
            if (AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Data/Effects/Rooftop Doorway - Rooftop_Base_Z.asset") != null)
                AssetDatabase.DeleteAsset("Assets/Data/Effects/Rooftop Doorway - Rooftop_Base_Z.asset");
            return result;
        }

        // One of the plaza's corners opened at 45 degrees: the low wall's corner (part of the rooftop's own model), the ends of
        // the two arms' battlements beside it, and the snow on all of them. The rooftop stands as its "come" animation leaves
        // it, which is how the game has it, with its middle at 0.
        private static List<(Mesh whole, Mesh opened)> CornerDoorways(string exit, Vector3 spot, Vector3 outward)
        {
            var result = new List<(Mesh, Mesh)>();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RooftopPath);
            var come = AssetDatabase.LoadAllAssetsAtPath("Assets/Models/Walls/Rooftop_Base_Z.fbx").OfType<AnimationClip>().FirstOrDefault(a => a.name.EndsWith("Rooftop_Base_COME"));
            if (prefab == null || come == null)
            {
                Debug.LogWarning($"{Tag} no rooftop or no come animation: no corner doorway {exit}.");
                return result;
            }
            var preview = EditorSceneManager.NewPreviewScene();
            var root = (GameObject)PrefabUtility.InstantiatePrefab(prefab, preview);
            try
            {
                root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                var animator = root.GetComponentInChildren<Animator>(true);
                come.SampleAnimation(animator != null ? animator.gameObject : root, come.length);
                // The door's own space: X the way out, Y up, Z across. The floor stays (it lies under Y 0.03).
                var toDoor = Matrix4x4.TRS(spot, Quaternion.LookRotation(Vector3.Cross(outward, Vector3.up), Vector3.up), Vector3.one).inverse;
                Vector3 min = new Vector3(-1.7f, 0.03f, -CornerHalf), max = new Vector3(CornerWalls, 4f, CornerHalf);
                foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                {
                    var skin = r as SkinnedMeshRenderer;
                    var whole = skin != null ? skin.sharedMesh : r is MeshRenderer && r.TryGetComponent(out MeshFilter filter) ? filter.sharedMesh : null;
                    if (whole == null || !(skin != null && r.name == "Rooftop_Base_Z" || r.name.EndsWith("Battlements") || r.name.StartsWith("Xmas_Snow_Caps"))) continue;
                    if (result.Exists(x => x.Item1 == whole)) continue;
                    var cut = skin != null ? CutSkin(skin, toDoor, min, max, out int removed) : CutBox(whole, toDoor * r.transform.localToWorldMatrix, min, max, true, out removed);
                    if (removed == 0)
                    {
                        Object.DestroyImmediate(cut);
                        continue;
                    }
                    cut.name = whole.name + " (" + exit + " open)";
                    string of = r.transform.parent != null && r.name.StartsWith("Xmas_Snow_Caps") ? r.transform.parent.name + " Snow" : whole.name;
                    string path = "Assets/Data/Effects/Rooftop Doorway - " + of + " - " + exit + ".asset";
                    if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null) AssetDatabase.DeleteAsset(path);
                    AssetDatabase.CreateAsset(cut, path);
                    result.Add((whole, AssetDatabase.LoadAssetAtPath<Mesh>(path)));
                    Debug.Log($"{Tag} {exit}: {of}: {removed} of {whole.triangles.Length / 3} triangles cut -> {path}");
                }
            }
            finally
            {
                Object.DestroyImmediate(root);
                EditorSceneManager.ClosePreviewScene(preview);
            }
            return result;
        }

        // Cut Box on a skinned model as it stands now. Every point of it hangs on one bone, so a cut edge stays that bone's:
        // the bone's number rides along as the points' colour.
        private static Mesh CutSkin(SkinnedMeshRenderer skin, Matrix4x4 toDoor, Vector3 min, Vector3 max, out int removed)
        {
            var whole = skin.sharedMesh;
            var weights = whole.boneWeights;
            var poses = whole.bindposes;
            var bones = skin.bones;
            var place = new Matrix4x4[poses.Length];
            for (int i = 0; i < place.Length; i++) place[i] = (bones[i] != null ? bones[i].localToWorldMatrix : Matrix4x4.identity) * poses[i];
            var posed = Object.Instantiate(whole);
            var pos = whole.vertices;
            var nrm = whole.normals;
            var number = new Color[pos.Length];
            for (int i = 0; i < pos.Length; i++)
            {
                int bone = weights[i].boneIndex0;
                pos[i] = place[bone].MultiplyPoint3x4(pos[i]);
                if (nrm.Length > 0) nrm[i] = place[bone].inverse.transpose.MultiplyVector(nrm[i]).normalized;
                number[i] = new Color(bone / 255f, 0f, 0f, 1f);
            }
            posed.vertices = pos;
            if (nrm.Length > 0) posed.normals = nrm;
            posed.colors = number;
            var cut = CutBox(posed, toDoor, min, max, true, out removed);
            Object.DestroyImmediate(posed);
            pos = cut.vertices;
            nrm = cut.normals;
            number = cut.colors;
            var hang = new BoneWeight[pos.Length];
            for (int i = 0; i < pos.Length; i++)
            {
                int bone = Mathf.RoundToInt(number[i].r * 255f);
                hang[i] = new BoneWeight { boneIndex0 = bone, weight0 = 1f };
                pos[i] = place[bone].inverse.MultiplyPoint3x4(pos[i]);
                if (nrm.Length > 0) nrm[i] = place[bone].transpose.MultiplyVector(nrm[i]).normalized;
            }
            cut.vertices = pos;
            if (nrm.Length > 0) cut.normals = nrm;
            cut.colors = null;
            cut.boneWeights = hang;
            cut.bindposes = poses;
            cut.RecalculateBounds();
            return cut;
        }

        // A copy of the mesh with what lies inside the box (in the wall's space: toWall takes the mesh's points there)
        // taken out. Sliced: triangles crossing the box's two Z faces are cut there and only their part inside goes, and
        // the wall's two cut ends are closed (user 2026-12-09: "it creates a bug to wall, make you see through the wall":
        // open, they let you see into the hollow wall and out through it): its cross-section at each side of the door is
        // filled, facing the door. A face lying on one of those sides stays only when it faces the door (it closes what
        // stands beyond); one facing away was the end of a merlon that went. Otherwise a triangle goes when its middle is
        // inside.
        private static Mesh CutBox(Mesh whole, Matrix4x4 toWall, Vector3 min, Vector3 max, bool sliced, out int removed)
        {
            removed = 0;
            var pos = new List<Vector3>(whole.vertices);
            var nrm = new List<Vector3>(whole.normals);
            var tan = new List<Vector4>(whole.tangents);
            var uv = new List<Vector2>(whole.uv);
            var uv2 = new List<Vector2>(whole.uv2);
            var col = new List<Color>(whole.colors);
            var subs = new List<List<int>>();
            var box = new Bounds();
            box.SetMinMax(min, max);

            Vector3 W(int i) => toWall.MultiplyPoint3x4(pos[i]);
            // A new point on the edge a-b where its wall Z is z (all its other data mixed the same way).
            int Between(int a, int b, float z)
            {
                float za = W(a).z, zb = W(b).z;
                float t = Mathf.Approximately(za, zb) ? 0.5f : Mathf.Clamp01((z - za) / (zb - za));
                pos.Add(Vector3.Lerp(pos[a], pos[b], t));
                if (nrm.Count > 0) nrm.Add(Vector3.Lerp(nrm[a], nrm[b], t).normalized);
                if (tan.Count > 0) { var tt = Vector4.Lerp(tan[a], tan[b], t); tt.w = tan[a].w; tan.Add(tt); }
                if (uv.Count > 0) uv.Add(Vector2.Lerp(uv[a], uv[b], t));
                if (uv2.Count > 0) uv2.Add(Vector2.Lerp(uv2[a], uv2[b], t));
                if (col.Count > 0) col.Add(Color.Lerp(col[a], col[b], t));
                return pos.Count - 1;
            }
            // The polygon's part on one side of wall Z = z (keepBelow: z' <= z).
            List<int> Clip(List<int> poly, float z, bool keepBelow)
            {
                var outPoly = new List<int>();
                for (int i = 0; i < poly.Count; i++)
                {
                    int a = poly[i], b = poly[(i + 1) % poly.Count];
                    float za = W(a).z, zb = W(b).z;
                    bool ina = keepBelow ? za <= z : za >= z, inb = keepBelow ? zb <= z : zb >= z;
                    if (ina) outPoly.Add(a);
                    if (ina != inb) outPoly.Add(Between(a, b, z));
                }
                return outPoly;
            }
            void Fan(List<int> poly, List<int> into)
            {
                for (int i = 1; i + 1 < poly.Count; i++)
                {
                    into.Add(poly[0]);
                    into.Add(poly[i]);
                    into.Add(poly[i + 1]);
                }
            }

            for (int sub = 0; sub < whole.subMeshCount; sub++)
            {
                var tris = whole.GetTriangles(sub);
                var keep = new List<int>(tris.Length);
                for (int i = 0; i + 2 < tris.Length; i += 3)
                {
                    int a = tris[i], b = tris[i + 1], c = tris[i + 2];
                    Vector3 pa = W(a), pb = W(b), pc = W(c);
                    var tb = new Bounds(pa, Vector3.zero);
                    tb.Encapsulate(pb);
                    tb.Encapsulate(pc);
                    if (!tb.Intersects(box))
                    {
                        keep.Add(a); keep.Add(b); keep.Add(c);
                        continue;
                    }
                    var mid = (pa + pb + pc) / 3f;
                    bool acrossXY = mid.x >= min.x && mid.x <= max.x && mid.y >= min.y && mid.y <= max.y;
                    if (!sliced)
                    {
                        if (box.Contains(mid)) { removed++; continue; }
                        keep.Add(a); keep.Add(b); keep.Add(c);
                        continue;
                    }
                    if (!acrossXY)
                    {
                        keep.Add(a); keep.Add(b); keep.Add(c);
                        continue;
                    }
                    // A face lying on one of the door's two sides: it stays only when it looks into the door.
                    bool onMin = Mathf.Abs(pa.z - min.z) < OnSide && Mathf.Abs(pb.z - min.z) < OnSide && Mathf.Abs(pc.z - min.z) < OnSide;
                    bool onMax = Mathf.Abs(pa.z - max.z) < OnSide && Mathf.Abs(pb.z - max.z) < OnSide && Mathf.Abs(pc.z - max.z) < OnSide;
                    if (onMin || onMax)
                    {
                        float looks = toWall.MultiplyVector(Vector3.Cross(pos[b] - pos[a], pos[c] - pos[a])).z;
                        if (onMin ? looks > 0f : looks < 0f) { keep.Add(a); keep.Add(b); keep.Add(c); }
                        else removed++;
                        continue;
                    }
                    // Sliced at the door's two edges: what lies before it and after it stays, the part in it goes.
                    var tri = new List<int> { a, b, c };
                    var before = Clip(tri, min.z, true);
                    var after = Clip(tri, max.z, false);
                    if (before.Count >= 3) Fan(before, keep);
                    if (after.Count >= 3) Fan(after, keep);
                    removed++;
                }
                subs.Add(keep);
            }
            if (sliced)
            {
                var toMesh = toWall.inverse;
                // The stone's texture as many UV units a metre as on the wall's sides round the cut.
                var rates = new List<float>();
                foreach (var z in new[] { min.z, max.z })
                    for (int sub = 0; sub < whole.subMeshCount && uv.Count > 0; sub++)
                    {
                        var tris = whole.GetTriangles(sub);
                        for (int i = 0; i + 2 < tris.Length; i += 3)
                        {
                            if (!Across(tris[i], tris[i + 1], tris[i + 2], z)) continue;
                            for (int e = 0; e < 3; e++)
                            {
                                int p = tris[i + e], q = tris[i + (e + 1) % 3];
                                float metres = (pos[p] - pos[q]).magnitude;
                                if (metres > 0.01f) rates.Add((uv[p] - uv[q]).magnitude / metres);
                            }
                        }
                    }
                rates.Sort();
                float rate = rates.Count > 0 ? rates[rates.Count / 2] : 1f;
                Close(min.z, 1f, toMesh, rate);
                Close(max.z, -1f, toMesh, rate);
            }

            // Whether a triangle (the whole mesh's corners) crosses wall Z = z, inside the box's X and Y.
            bool Across(int a, int b, int c, float z)
            {
                Vector3 pa = W(a), pb = W(b), pc = W(c);
                float lo = Mathf.Min(pa.z, Mathf.Min(pb.z, pc.z)), hi = Mathf.Max(pa.z, Mathf.Max(pb.z, pc.z));
                if (lo >= z - OnSide || hi <= z + OnSide) return false;
                var mid = (pa + pb + pc) / 3f;
                return mid.x >= min.x && mid.x <= max.x && mid.y >= min.y && mid.y <= max.y;
            }

            // The wall's cross-section at wall Z = z (where the triangles crossing it meet it) filled with a face looking
            // along Facing (+1: +Z), in its triangles' submesh, its texture at Rate UV units a metre.
            void Close(float z, float facing, Matrix4x4 toMesh, float rate)
            {
                var points = new List<(Vector3 mesh, Vector2 wall)>();
                int PointAt(Vector3 m)
                {
                    var w = W3(m);
                    var flat = new Vector2(w.x, w.y);
                    for (int k = 0; k < points.Count; k++)
                        if ((points[k].wall - flat).sqrMagnitude < 1e-6f) return k;
                    points.Add((m, flat));
                    return points.Count - 1;
                }
                var edges = new List<(int a, int b, int sub, int from)>();
                for (int sub = 0; sub < whole.subMeshCount; sub++)
                {
                    var tris = whole.GetTriangles(sub);
                    for (int i = 0; i + 2 < tris.Length; i += 3)
                    {
                        if (!Across(tris[i], tris[i + 1], tris[i + 2], z)) continue;
                        var ends = new List<int>(2);
                        for (int e = 0; e < 3; e++)
                        {
                            int p = tris[i + e], q = tris[i + (e + 1) % 3];
                            float zp = W(p).z - z, zq = W(q).z - z;
                            if (Mathf.Abs(zp) < OnSide) ends.Add(PointAt(pos[p]));
                            else if (Mathf.Abs(zq) >= OnSide && zp * zq < 0f) ends.Add(PointAt(Vector3.Lerp(pos[p], pos[q], zp / (zp - zq))));
                        }
                        if (ends.Count != 2 || ends[0] == ends[1]) continue;
                        if (edges.Exists(x => (x.a == ends[0] && x.b == ends[1]) || (x.a == ends[1] && x.b == ends[0]))) continue;
                        edges.Add((ends[0], ends[1], sub, tris[i]));
                    }
                }
                // The edges joined into rings (an open one, e.g. no face under the wall, is closed straight across).
                var used = new bool[edges.Count];
                int Next(int end)
                {
                    for (int q = 0; q < edges.Count; q++)
                    {
                        if (used[q]) continue;
                        if (edges[q].a == end) { used[q] = true; return edges[q].b; }
                        if (edges[q].b == end) { used[q] = true; return edges[q].a; }
                    }
                    return -1;
                }
                var normal = toMesh.MultiplyVector(new Vector3(0f, 0f, facing)).normalized;
                var tangent = toMesh.MultiplyVector(Vector3.right).normalized;
                for (int s = 0; s < edges.Count; s++)
                {
                    if (used[s]) continue;
                    used[s] = true;
                    var ring = new List<int> { edges[s].a, edges[s].b };
                    for (int n = Next(ring[ring.Count - 1]); n >= 0 && n != ring[0]; n = Next(ring[ring.Count - 1])) ring.Add(n);
                    for (int n = Next(ring[0]); n >= 0 && n != ring[ring.Count - 1]; n = Next(ring[0])) ring.Insert(0, n);
                    // Corners only (points along a straight side add nothing).
                    for (int k = 0; ring.Count > 3 && k < ring.Count;)
                    {
                        Vector2 a = points[ring[(k + ring.Count - 1) % ring.Count]].wall, b = points[ring[k]].wall, c = points[ring[(k + 1) % ring.Count]].wall;
                        if (Mathf.Abs((b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x)) < 1e-6f) ring.RemoveAt(k);
                        else k++;
                    }
                    if (ring.Count < 3) continue;
                    var flat = ring.ConvertAll(k => points[k].wall);
                    var ears = Ears(flat);
                    int first = pos.Count;
                    foreach (int k in ring)
                    {
                        var w = points[k].wall;
                        pos.Add(points[k].mesh);
                        if (nrm.Count > 0) nrm.Add(normal);
                        if (tan.Count > 0) tan.Add(new Vector4(tangent.x, tangent.y, tangent.z, 1f));
                        if (uv.Count > 0) uv.Add(new Vector2(w.x * rate, w.y * rate));
                        if (uv2.Count > 0) uv2.Add(Vector2.zero);
                        if (col.Count > 0) col.Add(col[edges[s].from]);
                    }
                    for (int k = 0; k + 2 < ears.Count; k += 3)
                    {
                        int a = first + ears[k], b = first + ears[k + 1], c = first + ears[k + 2];
                        if (Vector3.Dot(Vector3.Cross(pos[b] - pos[a], pos[c] - pos[a]), normal) < 0f) (b, c) = (c, b);
                        subs[edges[s].sub].Add(a);
                        subs[edges[s].sub].Add(b);
                        subs[edges[s].sub].Add(c);
                    }
                }
            }
            Vector3 W3(Vector3 m) => toWall.MultiplyPoint3x4(m);

            var cut = new Mesh();
            if (pos.Count > 65000) cut.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            cut.SetVertices(pos);
            if (nrm.Count == pos.Count) cut.SetNormals(nrm);
            if (tan.Count == pos.Count) cut.SetTangents(tan);
            if (uv.Count == pos.Count) cut.SetUVs(0, uv);
            if (uv2.Count == pos.Count) cut.SetUVs(1, uv2);
            if (col.Count == pos.Count) cut.SetColors(col);
            cut.subMeshCount = subs.Count;
            for (int sub = 0; sub < subs.Count; sub++) cut.SetTriangles(subs[sub], sub);
            cut.RecalculateBounds();
            return cut;
        }

        // How near (metres) a point counts as on one of the door's sides.
        private const float OnSide = 0.0005f;

        // A flat polygon (its corners in order) in triangles: three corner indices each (ear clipping).
        private static List<int> Ears(List<Vector2> p)
        {
            var left = new List<int>();
            for (int i = 0; i < p.Count; i++) left.Add(i);
            float area = 0f;
            for (int i = 0; i < p.Count; i++) area += p[i].x * p[(i + 1) % p.Count].y - p[(i + 1) % p.Count].x * p[i].y;
            if (area < 0f) left.Reverse();
            bool Inside(Vector2 q, Vector2 a, Vector2 b, Vector2 c)
            {
                float d1 = (b.x - a.x) * (q.y - a.y) - (b.y - a.y) * (q.x - a.x);
                float d2 = (c.x - b.x) * (q.y - b.y) - (c.y - b.y) * (q.x - b.x);
                float d3 = (a.x - c.x) * (q.y - c.y) - (a.y - c.y) * (q.x - c.x);
                return d1 >= 0f && d2 >= 0f && d3 >= 0f;
            }
            var ears = new List<int>();
            while (left.Count > 3)
            {
                bool cut = false;
                for (int i = 0; i < left.Count && !cut; i++)
                {
                    int ia = left[(i + left.Count - 1) % left.Count], ib = left[i], ic = left[(i + 1) % left.Count];
                    Vector2 a = p[ia], b = p[ib], c = p[ic];
                    if ((b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x) <= 1e-9f) continue;
                    bool blocked = false;
                    foreach (int j in left)
                        if (j != ia && j != ib && j != ic && Inside(p[j], a, b, c)) { blocked = true; break; }
                    if (blocked) continue;
                    ears.Add(ia); ears.Add(ib); ears.Add(ic);
                    left.RemoveAt(i);
                    cut = true;
                }
                if (!cut) break;
            }
            if (left.Count == 3) { ears.Add(left[0]); ears.Add(left[1]); ears.Add(left[2]); }
            return ears;
        }

        // A copy of the mesh without its pieces (parts joined by shared corners: the snow caps, one a top) whose middle
        // lies inside the box (in the wall's space).
        private static Mesh CutPieces(Mesh whole, Matrix4x4 toWall, Vector3 min, Vector3 max, out int removed)
        {
            var v = whole.vertices;
            var parent = new int[v.Length];
            for (int i = 0; i < parent.Length; i++) parent[i] = i;
            int Root(int x)
            {
                while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; }
                return x;
            }
            for (int sub = 0; sub < whole.subMeshCount; sub++)
            {
                var tris = whole.GetTriangles(sub);
                for (int i = 0; i + 2 < tris.Length; i += 3)
                {
                    int a = Root(tris[i]);
                    parent[Root(tris[i + 1])] = a;
                    parent[Root(tris[i + 2])] = a;
                }
            }
            var spans = new Dictionary<int, Bounds>();
            for (int i = 0; i < v.Length; i++)
            {
                var p = toWall.MultiplyPoint3x4(v[i]);
                int r = Root(i);
                if (spans.TryGetValue(r, out var b)) { b.Encapsulate(p); spans[r] = b; }
                else spans[r] = new Bounds(p, Vector3.zero);
            }
            var box = new Bounds();
            box.SetMinMax(min, max);
            var gone = new HashSet<int>();
            foreach (var pair in spans)
                if (box.Contains(pair.Value.center)) gone.Add(pair.Key);
            removed = gone.Count;
            var cut = Object.Instantiate(whole);
            for (int sub = 0; sub < whole.subMeshCount; sub++)
            {
                var tris = whole.GetTriangles(sub);
                var keep = new List<int>(tris.Length);
                for (int i = 0; i + 2 < tris.Length; i += 3)
                    if (!gone.Contains(Root(tris[i]))) { keep.Add(tris[i]); keep.Add(tris[i + 1]); keep.Add(tris[i + 2]); }
                cut.SetTriangles(keep, sub);
            }
            cut.RecalculateBounds();
            return cut;
        }

        // ---------- parts ----------

        private static Transform Child(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static LineRenderer Line(Transform parent, string name, Material material, bool world, LineAlignment alignment, float width)
        {
            var line = Child(parent, name).gameObject.AddComponent<LineRenderer>();
            line.useWorldSpace = world;
            line.positionCount = 0;
            line.alignment = alignment;
            line.widthMultiplier = width;
            line.textureMode = LineTextureMode.Stretch;
            line.startColor = Green;
            line.endColor = Green;
            line.sharedMaterial = material;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.lightProbeUsage = LightProbeUsage.Off;
            line.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return line;
        }

        // A world-space system the path emits itself (its own emission off): lifetimes, sizes and colours between two
        // values, drifting up (metres a second), a little noise, fading in and out (shares of its life).
        private static ParticleSystem Particles(Transform parent, string name, Material material, int max,
            ParticleSystemRenderMode mode, Vector2 life, Vector2 size, Color colourA, Color colourB, Vector2 up, float noise,
            float fadeIn, float fadeOutFrom)
        {
            var go = Child(parent, name).gameObject;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 5f;
            main.loop = true;
            main.playOnAwake = true;
            main.startSpeed = 0f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life.x, life.y);
            main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            main.startColor = new ParticleSystem.MinMaxGradient(colourA, colourB);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Local;
            main.maxParticles = max;
            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;
            if (up.y > 0f)
            {
                var velocity = ps.velocityOverLifetime;
                velocity.enabled = true;
                velocity.space = ParticleSystemSimulationSpace.World;
                velocity.x = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);
                velocity.y = new ParticleSystem.MinMaxCurve(up.x, up.y);
                velocity.z = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);
            }
            if (noise > 0f)
            {
                var n = ps.noise;
                n.enabled = true;
                n.strength = noise;
                n.frequency = 0.6f;
                n.scrollSpeed = 0.3f;
                n.quality = ParticleSystemNoiseQuality.Low;
            }
            var colour = ps.colorOverLifetime;
            colour.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, fadeIn), new GradientAlphaKey(1f, fadeOutFrom), new GradientAlphaKey(0f, 1f) });
            colour.color = g;
            var sizeOver = ps.sizeOverLifetime;
            sizeOver.enabled = true;
            sizeOver.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.4f));
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = mode;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return ps;
        }
    }
}
