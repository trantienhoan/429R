using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Game.Bowling.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Bowling > Hand Set Up > Clouds Under The Islands (gate 2, 2026-12-02; user: "put cloud under
    /// islands, all of them"). Re-runnable (it first removes the clouds it made before), out of Play, never the scene.
    /// Every cloud is a copy of the kit's SlimeBowl_Kit_Cloud_Puff prefab (504 tris, palette, no collider), named
    /// "Cloud Under ..." so the menu can find it again.
    /// - Bowling_Lane prefab (all 4 lanes follow): one cloud wrapping the lower half of the pin deck, one under the lane-end
    ///   gate (or arch) so its feet stand in cloud instead of in the air.
    /// - Bowling_Arena prefab: two crossed clouds round the bottom of the middle island, a small one under each floating rock.
    /// Remove Clouds Under The Islands deletes them all. Backups of both prefabs go to Exports/Gates/gate2/backups/.
    /// </summary>
    public static class BowlingCloudsMenu
    {
        private const string Log = "[Bowling]";
        private const string Root = "Tools/429 Game/Bowling/Hand Set Up/";
        private const string AddItem = Root + "Clouds Under The Islands";
        private const string RemoveItem = Root + "Remove Clouds Under The Islands";
        private const string LanePath = "Assets/Prefabs/Bowling/Bowling_Lane.prefab";
        private const string ArenaPath = "Assets/Prefabs/Bowling/Bowling_Arena.prefab";
        private const string CloudPath = "Assets/Prefabs/Bowling/Kit/SlimeBowl_Kit_Cloud_Puff.prefab";
        private const string Prefix = "Cloud Under ";
        private const string LaneKit = "SlimeBowl Kit";
        private const string ArenaKit = "X/SlimeBowl Kit";

        // One cloud: where its middle goes (x, z) and its top (y), in the frame of the kit it is added to; turn; size.
        private struct Spot
        {
            public string Name; public float X, Z, Top, Turn; public Vector3 Size;
            public Spot(string name, float x, float z, float top, float turn, Vector3 size)
            { Name = name; X = x; Z = z; Top = top; Turn = turn; Size = size; }
        }

        // Lane frame: x = side, z = along (deck at 21.1 m, its back edge 22.65, gate 22.66-24.23), y = up from the lane top.
        // 2026-12-02 second pass (user: "make the clouds bigger"): about 1.5x, the deck cloud under the middle of the
        // rooftop block deck (17.74-22.66 m, 2.48 m deep) and the gate cloud a little further back.
        private static readonly Spot[] LaneSpots =
        {
            new Spot("Deck", 0f, 20.2f, -0.9f, 0f, new Vector3(1.7f, 1.7f, 1.7f)),
            new Spot("Gate", 0f, 24.0f, 0.3f, 180f, new Vector3(1.9f, 1.5f, 1.1f)),
        };

        // Arena X frame (lanes along +-x and +-z): the island is 5 m square, its rock down to -3.5 m.
        private static readonly Spot[] IslandSpots =
        {
            new Spot("Island 1", 0f, 0f, -0.9f, 45f, new Vector3(1.9f, 1.9f, 1.9f)),
            new Spot("Island 2", 0f, 0f, -1.2f, 135f, new Vector3(1.75f, 1.75f, 1.75f)),
        };

        private const float RockCloud = 0.75f;    // a floating rock's cloud size (x the kit puff)
        private const float RockSink = 0.4f;      // how far up the rock the cloud top comes (x its height)

        [MenuItem(AddItem)]
        public static void Add() => Apply(true);

        [MenuItem(RemoveItem)]
        public static void Remove() => Apply(false);

        [MenuItem(AddItem, true)]
        [MenuItem(RemoveItem, true)]
        private static bool CanRun() => !EditorApplication.isPlaying;

        private static void Apply(bool add)
        {
            if (EditorApplication.isPlaying) { Debug.LogError($"{Log} Stop Play mode first; nothing changed."); return; }
            var cloud = AssetDatabase.LoadAssetAtPath<GameObject>(CloudPath);
            if (add && cloud == null) { Debug.LogError($"{Log} {CloudPath} not found; nothing changed."); return; }

            var notes = new List<string> { "backup: " + Backup(add ? "before_clouds" : "before_no_clouds") };

            // ---- lane ends (deck + gate), all 4 lanes
            var lane = PrefabUtility.LoadPrefabContents(LanePath);
            try
            {
                var kit = lane.transform.Find(LaneKit);
                if (kit == null) { Debug.LogError($"{Log} {LanePath}: '{LaneKit}' not found. Nothing saved."); return; }
                int gone = Clear(kit);
                int made = 0;
                if (add)
                    foreach (var s in LaneSpots) { Place(cloud, kit, s); made++; }
                PrefabUtility.SaveAsPrefabAsset(lane, LanePath, out bool saved);
                notes.Add(saved ? $"lane prefab: {made} clouds (x4 lanes), {gone} old removed" : $"Could not save {LanePath}");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(lane);
            }

            // ---- the middle island and the floating rocks
            var arena = PrefabUtility.LoadPrefabContents(ArenaPath);
            try
            {
                var kit = arena.transform.Find(ArenaKit);
                if (kit == null) { Debug.LogError($"{Log} {ArenaPath}: '{ArenaKit}' not found. Arena not changed."); }
                else
                {
                    int gone = Clear(kit);
                    int made = 0, rocks = 0;
                    if (add)
                    {
                        foreach (var s in IslandSpots) { Place(cloud, kit, s); made++; }
                        var rockList = new List<Transform>();
                        foreach (Transform c in kit) if (c.name.StartsWith("SlimeBowl_Kit_Floating_Rock")) rockList.Add(c);
                        foreach (var r in rockList)
                        {
                            var rr = r.GetComponentInChildren<Renderer>();
                            if (rr == null) continue;
                            var b = rr.bounds;
                            // the rock's middle and bottom in the kit's frame
                            var mid = kit.InverseTransformPoint(b.center);
                            float bottom = kit.InverseTransformPoint(new Vector3(b.center.x, b.min.y, b.center.z)).y;
                            float turn = r.localEulerAngles.y + 90f;
                            Place(cloud, kit, new Spot("Rock " + (rocks + 1), mid.x, mid.z, bottom + b.size.y * RockSink, turn,
                                Vector3.one * RockCloud * Mathf.Max(1f, r.localScale.x)));
                            rocks++;
                        }
                    }
                    PrefabUtility.SaveAsPrefabAsset(arena, ArenaPath, out bool saved);
                    notes.Add(saved ? $"arena prefab: {made} island clouds + {rocks} rock clouds, {gone} old removed" : $"Could not save {ArenaPath}");
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(arena);
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"{Log} {(add ? "Clouds under the islands" : "Clouds under the islands removed")}:\n" + string.Join("\n", notes));
        }

        private static int Clear(Transform kit)
        {
            var old = new List<GameObject>();
            foreach (Transform c in kit) if (c.name.StartsWith(Prefix)) old.Add(c.gameObject);
            foreach (var g in old) Object.DestroyImmediate(g);
            return old.Count;
        }

        // Puts a cloud copy under 'kit' with its middle at (x, z) and its top at 'Top' (kit frame).
        private static void Place(GameObject cloud, Transform kit, Spot s)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(cloud, kit);
            go.name = Prefix + s.Name;
            var t = go.transform;
            t.localRotation = Quaternion.Euler(0f, s.Turn, 0f);
            t.localScale = s.Size;
            t.localPosition = new Vector3(s.X, s.Top, s.Z);

            Bounds b = default; bool any = false;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (any) b.Encapsulate(r.bounds); else { b = r.bounds; any = true; }
            }
            if (!any) return;
            var mid = kit.InverseTransformPoint(b.center);
            float top = kit.InverseTransformPoint(new Vector3(b.center.x, b.max.y, b.center.z)).y;
            t.localPosition += new Vector3(s.X - mid.x, s.Top - top, s.Z - mid.z);
        }

        private static string Backup(string why)
        {
            try
            {
                string dir = System.IO.Path.GetFullPath("Exports/Gates/gate2/backups");
                System.IO.Directory.CreateDirectory(dir);
                string stamp = $"{System.DateTime.Now:yyyy-MM-dd_HHmmss}_{why}";
                foreach (var path in new[] { LanePath, ArenaPath })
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
