using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Game.Dreamland.EditorTools
{
    /// <summary>Tools > 429 Game > Dreamland: build, check, preview, take away. None of it touches a scene or PlayMaker.</summary>
    public static class DreamMenu
    {
        private const string Menu = "Tools/429 Game/Dreamland/";

        [MenuItem(Menu + "Build Or Refresh", priority = 0)]
        public static void Refresh() => EditorUtility.DisplayDialog("Dreamland", DreamBuild.Refresh() + "\n\nNo scene was changed: Dreamland makes itself when the game starts.", "OK");

        [MenuItem(Menu + "Rebuild Every Station...", priority = 1)]
        public static void Rebuild()
        {
            if (!EditorUtility.DisplayDialog("Dreamland", "Make every station, toy and material of Dreamland anew?\n\nStations stay where they now stand; changes made by hand inside them, to the toys and to the materials are lost.", "Rebuild", "Cancel")) return;
            EditorUtility.DisplayDialog("Dreamland", DreamBuild.Rebuild(), "OK");
        }

        [MenuItem(Menu + "Build Or Refresh", true), MenuItem(Menu + "Rebuild Every Station...", true), MenuItem(Menu + "Remove Dreamland...", true)]
        private static bool NotPlaying() => !EditorApplication.isPlaying;

        [MenuItem(Menu + "Settings", priority = 2)]
        public static void Settings()
        {
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<DreamSettings>(DreamBuild.SettingsPath);
            EditorGUIUtility.PingObject(Selection.activeObject);
        }

        [MenuItem(Menu + "Check References", priority = 3)]
        public static void CheckMenu()
        {
            var wrong = Check();
            EditorUtility.DisplayDialog("Dreamland", wrong.Count == 0 ? "All good: every reference is there, and nothing on the island can hurt, reward or save." : string.Join("\n", wrong.Take(25)), "OK");
        }

        /// <summary>Empty references, missing scripts, and anything the campaign could react to.</summary>
        public static List<string> Check()
        {
            var wrong = new List<string>();
            var paths = new List<string> { DreamBuild.IslandPath, DreamBuild.EntrancePath };
            if (AssetDatabase.IsValidFolder(DreamKit.Root + "/Prefabs"))
                paths.AddRange(AssetDatabase.FindAssets("t:Prefab", new[] { DreamKit.Root + "/Prefabs" }).Select(AssetDatabase.GUIDToAssetPath));
            if (AssetDatabase.LoadAssetAtPath<DreamSettings>(DreamBuild.SettingsPath) == null) wrong.Add("No settings asset.");
            foreach (string path in paths)
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                string file = Path.GetFileNameWithoutExtension(path);
                if (go == null) { wrong.Add(file + ": not there. Run Build Or Refresh."); continue; }
                foreach (var t in go.GetComponentsInChildren<Transform>(true))
                {
                    if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) > 0) wrong.Add($"{file}/{t.name}: a missing script.");
                    if (!t.CompareTag("Untagged")) wrong.Add($"{file}/{t.name}: tagged {t.tag}.");
                    if (t.TryGetComponent<PlayMakerFSM>(out _)) wrong.Add($"{file}/{t.name}: has a PlayMaker FSM.");
                    if (t.TryGetComponent<Game.Combat.EnemyHitDamage>(out _)) wrong.Add($"{file}/{t.name}: has Enemy Hit Damage.");
                    if (t.TryGetComponent<Game.Combat.WeaponPower>(out _)) wrong.Add($"{file}/{t.name}: has Weapon Power.");
                }
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                    if (r is not ParticleSystemRenderer && r.sharedMaterials.Any(m => m == null)) wrong.Add($"{file}/{r.name}: a missing material.");
                foreach (var b in go.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (b == null || b.GetType().Namespace != "Game.Dreamland") continue;
                    if (b is DreamRod && b.transform.parent == null) continue;   // (its line and reel are wired on the pier)
                    var p = new SerializedObject(b).GetIterator();
                    bool Fine(string n) => Optional.Contains(b.GetType().Name + "." + n) || (b is DreamFriend && Optional.Contains("DreamFriend." + n));
                    while (p.NextVisible(true))
                        if (p.propertyType == SerializedPropertyType.ObjectReference && p.objectReferenceValue == null && !Fine(p.name) && p.name != "data")
                            wrong.Add($"{file}/{b.name}: {b.GetType().Name} > {p.displayName} is empty.");
                        else if (p.propertyType == SerializedPropertyType.ObjectReference && p.objectReferenceValue == null && p.name == "data")
                            wrong.Add($"{file}/{b.name}: {b.GetType().Name} > {p.propertyPath} is empty.");
                }
            }
            return wrong;
        }

        // Empty on purpose: "where it stands", "no clips", "nothing under the songs".
        private static readonly HashSet<string> Optional = new()
        {
            "DreamFriend.restSpot", "DreamFriend.clips", "DreamRecord.under", "DreamFood.point", "DreamCatch.friend", "DreamFlame.point", "DreamPaintPot.surface", "DreamPaintSlime.shutEyes", "DreamPaintSlime.openEyes",
        };

        public static void AlsoOptional(string name) => Optional.Add(name);

        // ------------------------------------------------------------------------------------------------ while playing, on the island

        private static bool There() => Application.isPlaying && DreamIsland.Current != null;

        [MenuItem(Menu + "Play Mode: Go To Dreamland", priority = 20)]
        public static void Go()
        {
            if (DreamSession.Instance != null) DreamSession.Instance.TryEnter();
        }

        [MenuItem(Menu + "Play Mode: Go To Dreamland", true)]
        private static bool CanGo() => Application.isPlaying && DreamSession.Instance != null && !DreamSession.IsAway;

        [MenuItem(Menu + "Play Mode: Preview Whale", priority = 21)]
        public static void WhaleNow() => DreamIsland.Current.GetComponentInChildren<DreamWhale>().Pass();

        // The next one on the rod (order = the Dream Catches asset as built).
        private static void Force(int i)
        {
            DreamCatches.Force = i;
            Debug.Log("[Dreamland] The next catch: number " + (i + 1) + ".");
        }

        private const string Next = Menu + "Play Mode: Force Catch/";
        [MenuItem(Next + "Pumpkin Fish", priority = 23)] private static void Force0() => Force(0);
        [MenuItem(Next + "Sleeping Slime", priority = 23)] private static void Force1() => Force(1);
        [MenuItem(Next + "Old Boot", priority = 23)] private static void Force2() => Force(2);
        [MenuItem(Next + "Treasure Chest", priority = 23)] private static void Force3() => Force(3);
        [MenuItem(Next + "Oversized Cockroach", priority = 23)] private static void Force4() => Force(4);
        [MenuItem(Next + "Miniature Pumpkin Boss", priority = 23)] private static void Force5() => Force(5);
        [MenuItem(Next + "Firework Bomb", priority = 23)] private static void Force6() => Force(6);

        [MenuItem(Next + "Pumpkin Fish", true), MenuItem(Next + "Sleeping Slime", true), MenuItem(Next + "Old Boot", true), MenuItem(Next + "Treasure Chest", true), MenuItem(Next + "Oversized Cockroach", true), MenuItem(Next + "Miniature Pumpkin Boss", true), MenuItem(Next + "Firework Bomb", true)]
        private static bool CanForce() => There();

        [MenuItem(Menu + "Play Mode: Reset Toys", priority = 22)]
        public static void ResetToys() => DreamIsland.Current.RestoreAll();

        [MenuItem(Menu + "Play Mode: Preview Whale", true), MenuItem(Menu + "Play Mode: Reset Toys", true)]
        private static bool OnIsland() => There();

        // ------------------------------------------------------------------------------------------------ away with it

        [MenuItem(Menu + "Remove Dreamland...", priority = 60)]
        public static void Remove()
        {
            int pick = EditorUtility.DisplayDialogComplex("Dreamland", "Take Dreamland out of the game?\n\nSwitch Off keeps everything and only hides the entrance (Settings > Availability). Delete also removes its built prefabs, meshes, materials and settings; the scripts, sounds and shaders stay, so Build Or Refresh brings it back.", "Switch Off", "Cancel", "Delete");
            if (pick == 0) SwitchOff();
            else if (pick == 2) Delete();
        }

        public static void SwitchOff()
        {
            var s = AssetDatabase.LoadAssetAtPath<DreamSettings>(DreamBuild.SettingsPath);
            if (s == null) return;
            s.availability = DreamSettings.Availability.Off;
            EditorUtility.SetDirty(s);
            AssetDatabase.SaveAssets();
            Debug.Log("[Dreamland] Off: no entrance on the rooftop.");
        }

        public static void Delete()
        {
            foreach (string f in new[] { DreamKit.Resource, DreamKit.Root + "/Prefabs", DreamKit.Root + "/Meshes", DreamKit.Root + "/Materials" })
                if (AssetDatabase.IsValidFolder(f)) AssetDatabase.DeleteAsset(f);
            Debug.Log("[Dreamland] Deleted what the builder made. Build Or Refresh makes it again.");
        }
    }
}
