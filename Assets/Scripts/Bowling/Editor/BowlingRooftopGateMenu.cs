using UnityEditor;
using UnityEngine;

namespace Game.Bowling.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Bowling > Hand Set Up > Rooftop Kit Gate At Lane Ends (gate 2, 2026-12-02; user: "I want the
    /// gate from the rooftop kit, the more we can reuse the better"). Re-runnable, out of Play, never the scene.
    /// - Bowling_Lane prefab (all 4 lanes follow): hides SlimeBowl_Kit_Pumpkin_Arch and adds "Rooftop Gate" in its place:
    ///   the SAME mesh and material as Assets/Prefabs/Rooftop/Kit/Rooftop_Kit_Gate.prefab (so a re-export or a repaint of
    ///   the rooftop gate shows here too), 0.75x (opening 3.66 m over the 3.5 m lane, 4.8 m tall), facing the island, its
    ///   front just behind the deck's back edge (the fall edge at 22.6 m).
    /// - No collider and layer Default, like the pumpkin arch (the rooftop prefab's Wall-layer mesh collider is NOT copied),
    ///   so pins knocked off the back still fall into the sky.
    /// Back To Pumpkin Arch deletes the gate and shows the arch again. A backup of the lane prefab goes to
    /// Exports/Gates/gate2/backups/ on every run.
    /// Rooftop Kit Block As Pin Deck (2026-12-02; user: "Swap the Block_0 in Rooftop kit for SlimeBowl_Kit_Deck") works
    /// the same way: hides SlimeBowl_Kit_Deck and adds "Rooftop Block" = Rooftop_Kit_Block_0's mesh + its 2 materials,
    /// 0.62x (4.92 x 2.48 x 4.92 m), back edge on the fall edge (22.66 m), top 1 cm above the lane, no collider.
    /// Back To Kit Deck undoes it.
    /// </summary>
    public static class BowlingRooftopGateMenu
    {
        private const string Log = "[Bowling]";
        private const string Root = "Tools/429 Game/Bowling/Hand Set Up/";
        private const string GateItem = Root + "Rooftop Kit Gate At Lane Ends (instead of the pumpkin arch)";
        private const string ArchItem = Root + "Back To Pumpkin Arch (undo the rooftop gate)";
        private const string LanePath = "Assets/Prefabs/Bowling/Bowling_Lane.prefab";
        private const string GatePrefab = "Assets/Prefabs/Rooftop/Kit/Rooftop_Kit_Gate.prefab";
        private const string Kit = "SlimeBowl Kit";
        private const string Arch = "SlimeBowl_Kit_Pumpkin_Arch";
        private const string GateName = "Rooftop Gate";

        // In the lane's frame (metres): x = side, z = along (out from the arena's centre), y = up from the lane top.
        private const float Scale = 0.75f;
        private const float FrontAt = 22.66f;   // the gate's island-side face, just past the deck's back edge (22.65)
        private const float Height = 0f;        // its feet level with the deck top

        // The pin deck (user 2026-12-02: "Swap the Block_0 in Rooftop kit for SlimeBowl_Kit_Deck"): the rooftop's 7.94 m
        // stone block at 0.62x (4.92 x 2.48 x 4.92 m), its back edge on the fall edge, its top just under the lane top
        // (the lane's last boards run onto it; 1 cm lower so the two never flicker), the kit deck hidden.
        private const string BlockItem = Root + "Rooftop Kit Block As Pin Deck (instead of the kit deck)";
        private const string DeckItem = Root + "Back To Kit Deck (undo the rooftop block)";
        private const string BlockPrefab = "Assets/Prefabs/Rooftop/Kit/Rooftop_Kit_Block_0.prefab";
        private const string Deck = "SlimeBowl_Kit_Deck";
        private const string BlockName = "Rooftop Block";
        private const float BlockScale = 0.62f;
        private const float BlockBack = 22.66f;
        private const float BlockTop = -0.01f;

        [MenuItem(GateItem)]
        public static void UseGate() => Apply(true);

        [MenuItem(ArchItem)]
        public static void UseArch() => Apply(false);

        [MenuItem(BlockItem)]
        public static void UseBlock() => Swap(true, BlockPrefab, Deck, BlockName, BlockScale, 0f, BlockBack, BlockTop, "rooftop block deck");

        [MenuItem(DeckItem)]
        public static void UseDeck() => Swap(false, BlockPrefab, Deck, BlockName, BlockScale, 0f, BlockBack, BlockTop, "kit deck");

        [MenuItem(GateItem, true)]
        [MenuItem(ArchItem, true)]
        [MenuItem(BlockItem, true)]
        [MenuItem(DeckItem, true)]
        private static bool CanRun() => !EditorApplication.isPlaying;

        // Hides kit piece 'oldName' in the lane's kit and adds 'newName' = the mesh + materials of 'prefabPath' (no
        // collider, the old piece's layer, static flags and shadows), turned 'turn', its island-side face at 'front' and
        // its top at 'top' (lane frame). use = false takes it out and shows the old piece again.
        private static void Swap(bool use, string prefabPath, string oldName, string newName, float scale, float turn, float back, float top, string what)
        {
            if (EditorApplication.isPlaying) { Debug.LogError($"{Log} Stop Play mode first; nothing changed."); return; }
            MeshFilter srcFilter = null;
            MeshRenderer srcRenderer = null;
            if (use)
            {
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                srcFilter = src != null ? src.GetComponentInChildren<MeshFilter>(true) : null;
                srcRenderer = srcFilter != null ? srcFilter.GetComponent<MeshRenderer>() : null;
                if (srcFilter == null || srcFilter.sharedMesh == null || srcRenderer == null)
                {
                    Debug.LogError($"{Log} {prefabPath} has no mesh to reuse; nothing changed.");
                    return;
                }
            }
            string backup = Backup(use ? "before_" + newName.Replace(' ', '_') : "before_" + oldName);
            var lane = PrefabUtility.LoadPrefabContents(LanePath);
            try
            {
                var kit = lane.transform.Find(Kit);
                var old = kit != null ? kit.Find(oldName) : null;
                if (kit == null || old == null)
                {
                    Debug.LogError($"{Log} {LanePath}: '{Kit}/{oldName}' not found. Nothing saved.");
                    return;
                }
                var made = kit.Find(newName);
                if (made != null) Object.DestroyImmediate(made.gameObject);
                old.gameObject.SetActive(!use);
                string said = $"{newName} removed; {oldName} shown";
                if (use)
                {
                    var go = new GameObject(newName);
                    go.layer = old.gameObject.layer;
                    GameObjectUtility.SetStaticEditorFlags(go, GameObjectUtility.GetStaticEditorFlags(old.gameObject));
                    var t = go.transform;
                    t.SetParent(kit, false);
                    t.SetSiblingIndex(old.GetSiblingIndex() + 1);
                    var mesh = srcFilter.sharedMesh;
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterials = srcRenderer.sharedMaterials;
                    var oldRenderer = old.GetComponentInChildren<MeshRenderer>(true);
                    if (oldRenderer != null)
                    {
                        mr.shadowCastingMode = oldRenderer.shadowCastingMode;
                        mr.receiveShadows = oldRenderer.receiveShadows;
                    }
                    t.localRotation = Quaternion.Euler(0f, turn, 0f);
                    t.localScale = Vector3.one * scale;
                    t.localPosition = Vector3.zero;
                    // place by the real bounds (works for any turn): back face at 'back', top at 'top', centred on the lane
                    var b = mr.bounds;
                    t.localPosition = new Vector3(-b.center.x, top - b.max.y, back - b.max.z);
                    b = mr.bounds;
                    said = $"{newName} (mesh '{mesh.name}', {mesh.triangles.Length / 3} tris, materials " +
                           $"{string.Join(", ", System.Array.ConvertAll(mr.sharedMaterials, m => m != null ? m.name : "none"))}) x{scale:0.##}: " +
                           $"{b.size.x:0.00} x {b.size.y:0.00} x {b.size.z:0.00} m, along {b.min.z:0.00}-{b.max.z:0.00} m, top {b.max.y:0.00} m; {oldName} hidden";
                }
                PrefabUtility.SaveAsPrefabAsset(lane, LanePath, out bool saved);
                if (!saved) { Debug.LogError($"{Log} Could not save {LanePath}; nothing changed."); return; }
                AssetDatabase.SaveAssets();
                Debug.Log($"{Log} Lane {what}: {said}. Backup: {backup}");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(lane);
            }
        }

        private static void Apply(bool gate)
        {
            if (EditorApplication.isPlaying) { Debug.LogError($"{Log} Stop Play mode first; nothing changed."); return; }

            MeshFilter srcFilter = null;
            MeshRenderer srcRenderer = null;
            if (gate)
            {
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(GatePrefab);
                srcFilter = src != null ? src.GetComponentInChildren<MeshFilter>(true) : null;
                srcRenderer = srcFilter != null ? srcFilter.GetComponent<MeshRenderer>() : null;
                if (srcFilter == null || srcFilter.sharedMesh == null || srcRenderer == null)
                {
                    Debug.LogError($"{Log} {GatePrefab} has no mesh to reuse; nothing changed.");
                    return;
                }
            }

            string backup = Backup(gate ? "before_rooftop_gate" : "before_pumpkin_arch");
            var lane = PrefabUtility.LoadPrefabContents(LanePath);
            try
            {
                var kit = lane.transform.Find(Kit);
                var arch = kit != null ? kit.Find(Arch) : null;
                if (kit == null || arch == null)
                {
                    Debug.LogError($"{Log} {LanePath}: '{Kit}/{Arch}' not found. Nothing saved.");
                    return;
                }
                var old = kit.Find(GateName);
                if (old != null) Object.DestroyImmediate(old.gameObject);
                arch.gameObject.SetActive(!gate);

                string said;
                if (gate)
                {
                    var go = new GameObject(GateName);
                    go.layer = arch.gameObject.layer;
                    GameObjectUtility.SetStaticEditorFlags(go, GameObjectUtility.GetStaticEditorFlags(arch.gameObject));
                    var t = go.transform;
                    t.SetParent(kit, false);
                    t.SetSiblingIndex(arch.GetSiblingIndex() + 1);

                    var mesh = srcFilter.sharedMesh;
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterials = srcRenderer.sharedMaterials;
                    var archRenderer = arch.GetComponentInChildren<MeshRenderer>(true);
                    if (archRenderer != null)
                    {
                        mr.shadowCastingMode = archRenderer.shadowCastingMode;
                        mr.receiveShadows = archRenderer.receiveShadows;
                    }

                    // Turned 180 like the rooftop's Gate North (faces the centre); the mesh's back (+z) then points to the
                    // island, so its island-side face sits at -(bounds.max.z) * Scale from the pivot.
                    var b = mesh.bounds;
                    t.localRotation = Quaternion.Euler(0f, 180f, 0f);
                    t.localScale = Vector3.one * Scale;
                    t.localPosition = new Vector3(0f, Height - b.min.y * Scale, FrontAt + b.max.z * Scale);

                    said = $"Rooftop Gate (mesh '{mesh.name}', {mesh.triangles.Length / 3} tris, material " +
                           $"{string.Join(", ", System.Array.ConvertAll(mr.sharedMaterials, m => m != null ? m.name : "none"))}) " +
                           $"x{Scale:0.##}: {b.size.x * Scale:0.00} m wide, {b.size.y * Scale:0.00} m tall, front at {FrontAt:0.00} m; pumpkin arch hidden";
                }
                else said = "Rooftop Gate removed; pumpkin arch shown";

                PrefabUtility.SaveAsPrefabAsset(lane, LanePath, out bool saved);
                if (!saved) { Debug.LogError($"{Log} Could not save {LanePath}; nothing changed."); return; }
                AssetDatabase.SaveAssets();
                Debug.Log($"{Log} Lane ends: {said}. Backup: {backup}");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(lane);
            }
        }

        private static string Backup(string why)
        {
            try
            {
                string dir = System.IO.Path.GetFullPath("Exports/Gates/gate2/backups");
                System.IO.Directory.CreateDirectory(dir);
                string file = System.IO.Path.Combine(dir, $"Bowling_Lane_{System.DateTime.Now:yyyy-MM-dd_HHmmss}_{why}.prefab");
                System.IO.File.Copy(System.IO.Path.GetFullPath(LanePath), file, true);
                return "Exports/Gates/gate2/backups/" + System.IO.Path.GetFileName(file);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"{Log} No backup made ({e.Message}).");
                return "none";
            }
        }
    }
}
