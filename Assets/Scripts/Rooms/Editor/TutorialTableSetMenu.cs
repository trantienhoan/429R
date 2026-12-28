using Game.Rooms;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Rooftop > Set Up Tutorial Table Set (user 2026-12-03: "I want to set up a table and 4 chairs on
    /// the rooftop in tutorial stage"). Puts "Tutorial_Table_Set" (Tutorial Table Set) in the open 2 Game Scene: the
    /// living room's wooden table (Livingroom_Table) and 4 of its chairs (Livingroom_Chair), made in the plaza's south-east
    /// corner of the start rooftop, turned 45 degrees to the corner, clear of the Fairy's cage, the gate stones and the
    /// way out. Re-runnable: an existing one keeps where the user moved it, only its pieces are set again. SAVE the scene.
    /// </summary>
    public static class TutorialTableSetMenu
    {
        private const string Name = "Tutorial_Table_Set";
        private const string TablePath = "Assets/Prefabs/BedRoom/Livingroom_Table.prefab";
        private const string ChairPath = "Assets/Prefabs/BedRoom/Livingroom_Chair.prefab";
        private const string PuffPath = "Assets/Prefabs/Effects/Smoke/Smoke_Flash_Small_Puff.prefab";
        // The plaza's south-east corner: on the right of the way in from the south arm (user 2026-12-03: "the other right
        // corner, the one closer to the path Player walks in"). The first spot, (4.2, 0, 4.2), was the far right corner.
        private static readonly Vector3 Spot = new Vector3(4.2f, 0f, -4.2f);
        private static readonly Vector3 OldSpot = new Vector3(4.2f, 0f, 4.2f);
        private const float Turn = 135f;

        [MenuItem("Tools/429 Game/Rooftop/Set Up Tutorial Table Set")]
        public static void SetUp()
        {
            var scene = EditorSceneManager.GetActiveScene();
            var table = AssetDatabase.LoadAssetAtPath<GameObject>(TablePath);
            var chair = AssetDatabase.LoadAssetAtPath<GameObject>(ChairPath);
            if (table == null || chair == null)
            {
                Debug.LogError("[Tutorial Table Set] No " + (table == null ? TablePath : ChairPath) + ": nothing changed.");
                return;
            }
            TutorialTableSet set = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                set = root.GetComponentInChildren<TutorialTableSet>(true);
                if (set != null) break;
            }
            bool fresh = set == null;
            if (fresh)
            {
                var go = new GameObject(Name);
                Undo.RegisterCreatedObjectUndo(go, "Tutorial table set");
                go.transform.SetPositionAndRotation(Spot, Quaternion.Euler(0f, Turn, 0f));
                set = go.AddComponent<TutorialTableSet>();
            }
            else if (Vector3.Distance(set.transform.position, OldSpot) < 0.1f)
            {
                Undo.RecordObject(set.transform, "Tutorial table set corner");
                set.transform.SetPositionAndRotation(Spot, Quaternion.Euler(0f, Turn, 0f));
            }
            var so = new SerializedObject(set);
            so.FindProperty("table").objectReferenceValue = table;
            so.FindProperty("chair").objectReferenceValue = chair;
            so.FindProperty("candle").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Light/Candle_Land.prefab");
            so.FindProperty("cup").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/BedRoom/Wood_Cup.prefab");
            so.FindProperty("lowerBook").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Items/Breakable/Bedroom_Book_8.prefab");
            so.FindProperty("upperBook").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Items/Breakable/Bedroom_Book_9.prefab");
            so.FindProperty("readingBook").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Items/Breakable/Bedroom_Book_12.prefab");
            so.FindProperty("puff").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(PuffPath);
            so.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"[Tutorial Table Set] {(fresh ? "made" : "set again")} at {set.transform.position} (turned {set.transform.eulerAngles.y:0}). SAVE 2 Game Scene.");
        }

        [MenuItem("Tools/429 Game/Rooftop/Set Up Tutorial Table Set", true)]
        private static bool CanSetUp() => !EditorApplication.isPlayingOrWillChangePlaymode;
    }
}
