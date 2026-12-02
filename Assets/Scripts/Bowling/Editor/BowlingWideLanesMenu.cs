using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Game.Bowling.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Bowling > Hand Set Up > Wide Lanes 3.5 m + Big Pins (gate 2, 2026-12-02; user's old asks from
    /// 11-23: "wider path, bigger pins, no portals at the end, only the fall edge"). Re-runnable, out of Play, never the
    /// scene. Goes with the wide SlimeBowl kit export (3.5 m lane pieces, wider trestles and arrows, a deck cut straight at
    /// the lane floor's end, the Pumpkin_Arch without its purple mist).
    /// - Bowling_Lane prefab (all 4 lanes follow): floor 3.5 m wide (still 2.4 to 22.6 m out), rail colliders and the kit's
    ///   candy rails at the new sides, the 6 pin slots 1.5x apart with the head pin at 20.2 m (aim, hover, deck light, deck,
    ///   rune ring x1.4, braziers and flames moved with them), the arch x1.5 just behind the deck's back edge, the small
    ///   pumpkin and the chain rocks out to the new sides, the sparkle boxes widened.
    /// - Slime_Pin prefab: 1.5x (lands 0.99 m tall and 0.36 m wide, grows to 0.54 x 0.60 m), a bigger hatch puff.
    /// - Then Fit Fall Edges To Lanes (the red boxes round the new width).
    /// Back To 2 m Lanes + Small Pins puts the old numbers back (the old kit shapes come back only with the old FBX:
    /// Exports/Gates/gate2/backups/SlimeBowl_Kit_2026-12-02_before_wide_lanes.fbx over
    /// Assets/Models/Gates/SlimeBowl/SlimeBowl_Kit.fbx). Backups of the 3 prefabs go to Exports/Gates/gate2/backups/.
    /// </summary>
    public static class BowlingWideLanesMenu
    {
        private const string Log = "[Bowling]";
        private const string Root = "Tools/429 Game/Bowling/Hand Set Up/";
        private const string WideItem = Root + "Wide Lanes 3.5 m + Big Pins (fit to the wide kit)";
        private const string NarrowItem = Root + "Back To 2 m Lanes + Small Pins (undo the wide lanes)";
        private const string ArenaPath = "Assets/Prefabs/Bowling/Bowling_Arena.prefab";
        private const string LanePath = "Assets/Prefabs/Bowling/Bowling_Lane.prefab";
        private const string PinPath = "Assets/Prefabs/Bowling/Slime_Pin.prefab";
        private const string Kit = "SlimeBowl Kit";
        private const string LitKit = "Lit/SlimeBowl Kit (lit)";

        // All in the lane's frame (metres): x = side (right +), z = along (out from the arena's centre).
        private sealed class Layout
        {
            public string Name;
            public float LaneWidth, RailCollider, RailKit, HeadPin, RowDepth, PinSpacing, DeckAt, FireSide, RingScale;
            public float ArchAt, ArchScale, ChainSide, HatchPuff;
            public Vector3 SmallPumpkin, OutlineBox, DeckTwinkleBox;
            public Vector2 PinStart, PinFull;
        }

        private static readonly Layout Wide = new()
        {
            Name = "wide (3.5 m lanes, 1.5x pins)",
            LaneWidth = 3.5f, RailCollider = 1.70f, RailKit = 1.75f,
            HeadPin = 20.2f, RowDepth = 0.675f, PinSpacing = 0.78f, DeckAt = 21.1f, FireSide = 2.05f, RingScale = 1.4f,
            ArchAt = 23.35f, ArchScale = 1.5f, ChainSide = 1.75f, HatchPuff = 0.5f,
            SmallPumpkin = new Vector3(2.05f, 0f, 21.8f), OutlineBox = new Vector3(3.4f, 0f, 19.8f), DeckTwinkleBox = new Vector3(3.0f, 2.0f, 2.6f),
            PinStart = new Vector2(0.99f, 0.36f), PinFull = new Vector2(0.54f, 0.60f),
        };

        // The numbers before 2026-12-02 (read from the prefabs that day).
        private static readonly Layout Narrow = new()
        {
            Name = "narrow (2 m lanes, small pins)",
            LaneWidth = 2f, RailCollider = 0.95f, RailKit = 1f,
            HeadPin = 20.8f, RowDepth = 0.45f, PinSpacing = 0.52f, DeckAt = 21.3f, FireSide = 1.6f, RingScale = 1f,
            ArchAt = 23.1f, ArchScale = 1f, ChainSide = 1f, HatchPuff = 0.35f,
            SmallPumpkin = new Vector3(1f, 0f, 22.55f), OutlineBox = new Vector3(1.9f, 0f, 19.8f), DeckTwinkleBox = new Vector3(1.8f, 1.6f, 2.2f),
            PinStart = new Vector2(0.66f, 0.24f), PinFull = new Vector2(0.36f, 0.40f),
        };

        [MenuItem(WideItem)]
        public static void MakeWide() => Apply(Wide, "before_wide_lanes");

        [MenuItem(NarrowItem)]
        public static void MakeNarrow() => Apply(Narrow, "before_narrow_lanes");

        [MenuItem(WideItem, true)]
        [MenuItem(NarrowItem, true)]
        private static bool CanRun() => !EditorApplication.isPlaying;

        private static void Apply(Layout L, string why)
        {
            if (EditorApplication.isPlaying) { Debug.LogError($"{Log} Stop Play mode first; nothing changed."); return; }
            var notes = new List<string> { "backup: " + Backup(why) };
            var missing = new List<string>();

            // ---- the lane prefab (the 4 lanes in the arena are its instances)
            var lane = PrefabUtility.LoadPrefabContents(LanePath);
            try
            {
                var t = lane.transform;
                Scale(t, "Floor", missing, x: L.LaneWidth);
                Move(t, "Rail L", missing, x: -L.RailCollider);
                Move(t, "Rail R", missing, x: L.RailCollider);
                float half = L.PinSpacing * 0.5f;
                var slots = new[]
                {
                    new Vector2(0f, L.HeadPin), new Vector2(-half, L.HeadPin + L.RowDepth), new Vector2(half, L.HeadPin + L.RowDepth),
                    new Vector2(-L.PinSpacing, L.HeadPin + 2f * L.RowDepth), new Vector2(0f, L.HeadPin + 2f * L.RowDepth),
                    new Vector2(L.PinSpacing, L.HeadPin + 2f * L.RowDepth),
                };
                for (int i = 0; i < slots.Length; i++) Move(t, "Slot " + i, missing, x: slots[i].x, z: slots[i].y);
                Move(t, "Aim", missing, z: L.HeadPin);
                Move(t, "Hover", missing, z: L.DeckAt);
                Move(t, "Lit/Deck Light", missing, z: L.DeckAt);
                Move(t, "Lit/Fire Column L", null, x: -L.FireSide, z: L.DeckAt);   // the old fire columns (off), kept in step
                Move(t, "Lit/Fire Column R", null, x: L.FireSide, z: L.DeckAt);
                Move(t, "Lit/Sparkles/Deck Twinkle", missing, z: L.DeckAt);
                Shape(t, "Lit/Sparkles/Outline Twinkle", L.OutlineBox, missing);
                Shape(t, "Lit/Sparkles/Deck Twinkle", L.DeckTwinkleBox, missing);

                int rails = 0, fires = 0, braziers = 0, chains = 0, rings = 0;
                var kit = t.Find(Kit);
                if (kit == null) missing.Add(Kit);
                else
                    foreach (Transform p in kit)
                    {
                        string n = p.name;
                        if (n == "SlimeBowl_Kit_Rail_4m") { SetX(p, L.RailKit); rails++; }
                        else if (n == "SlimeBowl_Kit_Brazier") { SetX(p, L.FireSide); SetZ(p, L.DeckAt); braziers++; }
                        else if (n == "SlimeBowl_Kit_Chain_Rock") { SetX(p, L.ChainSide); chains++; }
                        else if (n == "SlimeBowl_Kit_Deck") SetZ(p, L.DeckAt);
                        else if (n == "SlimeBowl_Kit_Pumpkin_Arch") { SetZ(p, L.ArchAt); p.localScale = Vector3.one * L.ArchScale; }
                        else if (n == "SlimeBowl_Kit_Pumpkin_Small") p.localPosition = L.SmallPumpkin;
                    }
                var lit = t.Find(LitKit);
                if (lit == null) missing.Add(LitKit);
                else
                    foreach (Transform p in lit)
                    {
                        if (p.name == "SlimeBowl_Kit_Flame") { SetX(p, L.FireSide); SetZ(p, L.DeckAt); fires++; }
                        else if (p.name.StartsWith("SlimeBowl_Kit_Rune_Ring_")) { SetZ(p, L.DeckAt); p.localScale = Vector3.one * L.RingScale; rings++; }
                    }
                notes.Add($"lane prefab: floor {L.LaneWidth:0.##} m wide, rails at +-{L.RailCollider:0.##} m (kit rails {rails} at +-{L.RailKit:0.##}), " +
                          $"head pin {L.HeadPin:0.##} m, pins {L.PinSpacing:0.##} m apart in rows {L.RowDepth:0.###} m deep, deck/ring/light/hover at {L.DeckAt:0.##} m, " +
                          $"ring x{L.RingScale:0.##} ({rings}), braziers {braziers} + flames {fires} at +-{L.FireSide:0.##} m, chain rocks {chains} at +-{L.ChainSide:0.##} m, " +
                          $"arch x{L.ArchScale:0.##} at {L.ArchAt:0.##} m");
                if (missing.Count > 0)
                {
                    Debug.LogError($"{Log} {LanePath}: not found: {string.Join(", ", missing)}. Nothing saved.");
                    return;
                }
                PrefabUtility.SaveAsPrefabAsset(lane, LanePath, out bool saved);
                if (!saved) { Debug.LogError($"{Log} Could not save {LanePath}; nothing changed."); return; }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(lane);
            }

            // ---- the slime pins
            var pin = PrefabUtility.LoadPrefabContents(PinPath);
            try
            {
                var sp = pin.GetComponentInChildren<SlimePin>(true);
                if (sp == null) { Debug.LogError($"{Log} {PinPath} has no Slime Pin; the pins were not changed."); }
                else
                {
                    var so = new SerializedObject(sp);
                    so.FindProperty("startSize").vector2Value = L.PinStart;
                    so.FindProperty("fullSize").vector2Value = L.PinFull;
                    so.FindProperty("hatchPuff").floatValue = L.HatchPuff;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    PrefabUtility.SaveAsPrefabAsset(pin, PinPath, out bool saved);
                    notes.Add(saved
                        ? $"slime pins: land {L.PinStart.x:0.##} m tall x {L.PinStart.y:0.##} m wide, grow to {L.PinFull.x:0.##} x {L.PinFull.y:0.##} m, hatch puff {L.HatchPuff:0.##}"
                        : $"Could not save {PinPath} (pins not changed)");
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(pin);
            }
            AssetDatabase.SaveAssets();

            // ---- what the 4 lanes in the arena read now, then the fall edges round them
            var arena = AssetDatabase.LoadAssetAtPath<GameObject>(ArenaPath);
            if (arena != null)
                foreach (var l in arena.GetComponentsInChildren<BowlingLane>(true))
                    notes.Add($"lane {l.Index}: {l.HalfWidth * 2f:0.00} m wide, {l.StartAlong:0.00}-{l.EndAlong:0.00} m, head pin {l.HeadPinAlong:0.00} m, {l.SlotCount} slots");
            Debug.Log($"{Log} Lanes now {L.Name}:\n" + string.Join("\n", notes));
            BowlingHandSetUpMenu.FitFallEdges();
        }

        // ---------------------------------------------------------------- helpers

        private static Transform Get(Transform root, string path, List<string> missing)
        {
            var t = root.Find(path);
            if (t == null) missing?.Add(path);
            return t;
        }

        private static void Move(Transform root, string path, List<string> missing, float? x = null, float? z = null)
        {
            var t = Get(root, path, missing);
            if (t == null) return;
            var p = t.localPosition;
            if (x.HasValue) p.x = x.Value;
            if (z.HasValue) p.z = z.Value;
            t.localPosition = p;
        }

        private static void Scale(Transform root, string path, List<string> missing, float x)
        {
            var t = Get(root, path, missing);
            if (t == null) return;
            var s = t.localScale;
            s.x = x;
            t.localScale = s;
        }

        // Keeps the piece on its own side (left stays left).
        private static void SetX(Transform t, float side)
        {
            var p = t.localPosition;
            p.x = (p.x < 0f ? -1f : 1f) * side;
            t.localPosition = p;
        }

        private static void SetZ(Transform t, float along)
        {
            var p = t.localPosition;
            p.z = along;
            t.localPosition = p;
        }

        private static void Shape(Transform root, string path, Vector3 box, List<string> missing)
        {
            var t = Get(root, path, missing);
            if (t == null) return;
            if (!t.TryGetComponent(out ParticleSystem ps)) { missing.Add(path + " (particle system)"); return; }
            var shape = ps.shape;
            shape.scale = box;
        }

        private static string Backup(string why)
        {
            try
            {
                string dir = System.IO.Path.GetFullPath("Exports/Gates/gate2/backups");
                System.IO.Directory.CreateDirectory(dir);
                string stamp = $"{System.DateTime.Now:yyyy-MM-dd_HHmmss}_{why}";
                foreach (var path in new[] { ArenaPath, LanePath, PinPath })
                {
                    string name = System.IO.Path.GetFileNameWithoutExtension(path);
                    System.IO.File.Copy(System.IO.Path.GetFullPath(path), System.IO.Path.Combine(dir, $"{name}_{stamp}.prefab"), true);
                }
                return "Exports/Gates/gate2/backups/*_" + stamp + ".prefab";
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"{Log} No backup made ({e.Message}).");
                return "none";
            }
        }
    }
}
