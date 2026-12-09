using Game.Locomotion;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Rooms > Playroom Corner Fall Edges (user 2026-11-29: "check the Playroom, the black ground without
    /// texture should be the fall edge, right now player can walk on that black dark ground"). The playroom (the living
    /// room kit's cross: a 9 m middle and four 3 m wide arms out to 7.5 m, all x1.5 in the game) stands on the scene's
    /// invisible Ground, and its fall edges only ringed it from 7.6 m out (the living room's own ring stops counting once
    /// the playroom's floor grows), so the black corners between the arms were solid ground. Eight fall edges now fill
    /// those corners (two each, from 4 cm past the floor's edge out to the ring; 0.25 m until 2026-12-09), counting only once the playroom's
    /// floor has grown (Only While Bigger Than 2.5 on the same Livingroom_Floor marker the round-1 ring watches): never in
    /// the living room. Each copies Fall Edge North's settings. Prefab only (Prefabs/Bases/Livingroom_Kit_Base),
    /// re-runnable; "Back As Before" takes them out. No scene change.
    /// </summary>
    public static class PlayroomCornerEdgesMenu
    {
        private const string Tag = "[Playroom Corners]";
        private const string PrefabPath = "Assets/Prefabs/Bases/Livingroom_Kit_Base.prefab";
        private const string Prefix = "Fall Edge Corner ";
        // In the kit base's own (x1) metres: the middle floor's half width, the arms' half width, and the outer ring's
        // inner face (Fall Edge North/South/East/West), a little past it so nothing is left between.
        private const float Middle = 4.5f;
        private const float Arm = 1.5f;
        private const float Ring = 7.7f;
        // 4 cm, as the bedrooms' (was 0.25: things lying on the black strip left stayed; user 2026-12-09).
        private const float Margin = LivingroomFallEdgesMenu.Margin;
        private const float Bigger = 2.5f;

        [MenuItem("Tools/429 Game/Rooms/Playroom Corner Fall Edges")]
        public static void Run() => Apply(false);

        [MenuItem("Tools/429 Game/Rooms/Playroom Corner Fall Edges: Back As Before")]
        public static void Undo() => Apply(true);

        [MenuItem("Tools/429 Game/Rooms/Playroom Corner Fall Edges", true)]
        [MenuItem("Tools/429 Game/Rooms/Playroom Corner Fall Edges: Back As Before", true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        private static void Apply(bool undo)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null)
            {
                Debug.LogWarning($"{Tag} no {PrefabPath}");
                return;
            }
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var edges = root.transform.Find("Fall Edges");
                var north = edges != null ? edges.Find("Fall Edge North") : null;
                Transform marker = null;
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    if (t.name == "Livingroom_Floor") marker = t;
                if (edges == null || north == null || marker == null)
                {
                    Debug.LogWarning($"{Tag} {PrefabPath} has no Fall Edges / Fall Edge North / Livingroom_Floor marker: nothing changed.");
                    return;
                }
                int removed = 0;
                for (int i = edges.childCount - 1; i >= 0; i--)
                {
                    var c = edges.GetChild(i);
                    if (!c.name.StartsWith(Prefix)) continue;
                    Object.DestroyImmediate(c.gameObject);
                    removed++;
                }
                int made = 0;
                if (!undo)
                {
                    var template = north.GetComponent<FallEdge>();
                    foreach (int sx in new[] { 1, -1 })
                    {
                        foreach (int sz in new[] { 1, -1 })
                        {
                            string corner = (sz > 0 ? "N" : "S") + (sx > 0 ? "E" : "W");
                            // Beside the north/south arm and past the middle floor's side...
                            Make(edges, north, template, marker, Prefix + corner + " A",
                                 new Vector2(sx * (Arm + Margin + Ring) * 0.5f, sz * (Middle + Margin + Ring) * 0.5f),
                                 new Vector2(Ring - Arm - Margin, Ring - Middle - Margin));
                            // ...and beside the east/west arm, up to that.
                            Make(edges, north, template, marker, Prefix + corner + " B",
                                 new Vector2(sx * (Middle + Margin + Ring) * 0.5f, sz * (Arm + Margin + Middle + Margin) * 0.5f),
                                 new Vector2(Ring - Middle - Margin, Middle - Arm));
                            made += 2;
                        }
                    }
                }
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                Debug.Log($"{Tag} {PrefabPath}: {(undo ? $"{removed} corner fall edges taken out" : $"{made} corner fall edges (count from Livingroom_Floor x{Bigger})" + (removed > 0 ? $", {removed} old ones replaced" : ""))}.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // One corner box at this middle and size (the base's x1 metres, from above), as tall as Fall Edge North.
        private static void Make(Transform parent, Transform north, FallEdge template, Transform marker, string name, Vector2 middle, Vector2 size)
        {
            var go = new GameObject(name);
            go.layer = north.gameObject.layer;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(middle.x, north.localPosition.y, middle.y);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            var northBox = north.GetComponent<BoxCollider>();
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = Vector3.zero;
            box.size = new Vector3(size.x, northBox != null ? northBox.size.y : 3.5f, size.y);
            var edge = go.AddComponent<FallEdge>();
            if (template != null) EditorUtility.CopySerialized(template, edge);
            var so = new SerializedObject(edge);
            so.FindProperty("onlyWhileSmallerThan").floatValue = 0f;
            so.FindProperty("onlyWhileBiggerThan").floatValue = Bigger;
            so.FindProperty("sizeOf").objectReferenceValue = marker;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
