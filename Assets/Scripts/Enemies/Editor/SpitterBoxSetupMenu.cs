using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Enemies;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Enemies > Spitter Box (user, 2026-12-22). Set Up puts a Spitter Box on Paper_Box_1-5, next to their
    /// Box Bomb (its numbers aren't touched), with its opening look taken from each box's own broken model; a Paid Box on
    /// Paper_Box_0 (what falls out of it never spits); and makes Resources/Spitter Box Settings with the 13 bedroom books and the 2 skulls.
    /// It changes only those six prefab files (each copied to Documents/429R_claude_backups/2026-12-22/spitter_box/ first; a
    /// later run keeps the first copies) and its own settings, never the scene, the books or a PlayMaker FSM. Running it
    /// again changes nothing: slots already filled by hand are kept. Remove takes the components off again and keeps the
    /// settings. The "(Play Mode)" items save nothing.
    /// </summary>
    public static class SpitterBoxSetupMenu
    {
        private const string Menus = "Tools/429 Game/Enemies/Spitter Box/";
        private const string SetUpPath = Menus + "Set Up Spitter Boxes";
        private const string RemovePath = Menus + "Remove Spitter Boxes";
        private const string ForcePath = Menus + "Force Spitter Box (Play Mode)";
        private const string NormalPath = Menus + "Force Normal Behaviour (Play Mode)";
        private const string FirePath = Menus + "Test Fire Book (Play Mode)";

        private const string Tag = "[Spitter Box]";
        private const string Breakable = "Assets/Prefabs/Items/Breakable/";
        private const string Broken = "Assets/Prefabs/Items/Broken_Stuffs/";
        private const string PaidBoxPath = Breakable + "Paper_Box_0.prefab";
        private const string SettingsPath = "Assets/Resources/Spitter Box Settings.asset";
        // The boxes that can spit (not Paper_Box_0 or the shop's Candy_Box: paid items).
        private static readonly string[] Boxes = { "Paper_Box_1", "Paper_Box_2", "Paper_Box_3", "Paper_Box_4", "Paper_Box_5" };

        // Filled only where a slot is empty.
        private static readonly (string property, string[] paths)[] Lists =
        {
            ("giggles", new[] { "Assets/Audio/SFX/cute_laugh.wav", "Assets/Audio/SFX/cute_laugh_2.wav" }),
            ("spits", new[] { "Assets/Audio/SFX/Slime_Splat_Cartoon.wav" }),
            ("pops", new[] { "Assets/Audio/SFX/bubble_pop_1.wav" }),
            ("coughs", new[] { "Assets/Audio/SFX/cute_laugh_2.wav" }),
            ("thuds", new[] { "Assets/Audio/SFX/bone_bonk_2.wav" }),
            ("returnEffects", new[]
            {
                "Assets/Prefabs/Effects/Smoke/Smoke_Flash_Small_Puff_Purple.prefab",
                "Assets/Lana Studio/Hyper Casual FX/Prefabs/Flash/Flash_round_yellow.prefab",
            }),
        };

        private static readonly (string property, string path)[] Singles =
        {
            ("eyeMaterial", "Assets/Materials/Flying_Slime/Flying_Slime_Eye_Mat.mat"),
            ("spitPuff", "Assets/Prefabs/Effects/Smoke/Smoke_Flash_Small_Puff_Purple.prefab"),
            ("hitPuff", "Assets/Prefabs/Effects/Smoke/Smoke_Flash_Small_Puff.prefab"),
        };

        [MenuItem(SetUpPath, false, 100)]
        public static void SetUp()
        {
            var log = new List<string> { Settings() };
            foreach (var box in Boxes) log.Add(Change(Breakable + box + ".prefab", (root, notes) => AddSpitter(root, box, notes)));
            log.Add(Change(PaidBoxPath, AddPaid));
            AssetDatabase.SaveAssets();
            Debug.Log($"{Tag} Set up:\n" + string.Join("\n", log));
        }

        [MenuItem(RemovePath, false, 101)]
        public static void Remove()
        {
            var log = new List<string>();
            foreach (var box in Boxes) log.Add(Change(Breakable + box + ".prefab", TakeOff<SpitterBox>));
            log.Add(Change(PaidBoxPath, TakeOff<PaidBox>));
            Debug.Log($"{Tag} Removed (the settings are kept):\n" + string.Join("\n", log));
        }

        [MenuItem(SetUpPath, true)]
        [MenuItem(RemovePath, true)]
        private static bool NotPlaying() => !EditorApplication.isPlayingOrWillChangePlaymode;

        // Every new box that may spit does, until it's clicked again or Play stops.
        [MenuItem(ForcePath, false, 120)]
        private static void ForceSpitter()
        {
            BoxRoll.ForceSpitter = !BoxRoll.ForceSpitter;
            if (BoxRoll.ForceSpitter)
            {
                BoxRoll.ForceNormal = false;
                BoxBomb.ForceArm = false;
            }
            Debug.Log(BoxRoll.ForceSpitter
                ? $"{Tag} Every new box that may spit is a Spitter Box (test; {SpitterBox.Count} now). Start a room from its checkpoint so its boxes appear again."
                : $"{Tag} Back to the normal roll for new boxes ({SpitterBox.Count} spitters now).");
        }

        [MenuItem(NormalPath, false, 121)]
        private static void ForceNormal()
        {
            BoxRoll.ForceNormal = !BoxRoll.ForceNormal;
            if (BoxRoll.ForceNormal)
            {
                BoxRoll.ForceSpitter = false;
                BoxBomb.ForceArm = false;
            }
            Debug.Log(BoxRoll.ForceNormal
                ? $"{Tag} Every new box is a plain box: no spitters, no bombs (test)."
                : $"{Tag} Back to the normal roll for new boxes.");
        }

        [MenuItem(FirePath, false, 122)]
        private static void TestFire() => Debug.Log($"{Tag} Test Fire: {SpitterBox.TestFire()}");

        [MenuItem(ForcePath, true)]
        private static bool CanForceSpitter()
        {
            Menu.SetChecked(ForcePath, EditorApplication.isPlaying && BoxRoll.ForceSpitter);
            return EditorApplication.isPlaying;
        }

        [MenuItem(NormalPath, true)]
        private static bool CanForceNormal()
        {
            Menu.SetChecked(NormalPath, EditorApplication.isPlaying && BoxRoll.ForceNormal);
            return EditorApplication.isPlaying;
        }

        [MenuItem(FirePath, true)]
        private static bool CanTestFire() => EditorApplication.isPlaying;

        // ---------------------------------------------------------------- the settings

        private static string Settings()
        {
            var notes = new List<string>();
            var settings = AssetDatabase.LoadAssetAtPath<SpitterBoxSettings>(SettingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<SpitterBoxSettings>();
                AssetDatabase.CreateAsset(settings, SettingsPath);
                notes.Add("made");
            }
            var so = new SerializedObject(settings);
            var shots = so.FindProperty("shots");
            if (shots.arraySize == 0)
            {
                var books = Enumerable.Range(1, 13).Select(i => $"Bedroom_Book_{i}").Concat(new[] { "Skull_2", "Skull_3" })
                    .Select(n => AssetDatabase.LoadAssetAtPath<GameObject>($"{Breakable}{n}.prefab")).Where(b => b != null).ToList();
                shots.arraySize = books.Count;
                for (int i = 0; i < books.Count; i++)
                {
                    var shot = shots.GetArrayElementAtIndex(i);
                    shot.FindPropertyRelative("prefab").objectReferenceValue = books[i];
                    shot.FindPropertyRelative("weight").floatValue = 1f;
                }
                notes.Add($"shots: {books.Count} (the books and two skulls)");
            }
            foreach (var (property, path) in Singles)
            {
                var slot = so.FindProperty(property);
                if (slot.objectReferenceValue != null) continue;
                slot.objectReferenceValue = Load(path, notes);
                notes.Add($"{property}: {Path.GetFileNameWithoutExtension(path)}");
            }
            foreach (var (property, paths) in Lists)
            {
                var list = so.FindProperty(property);
                if (list.arraySize > 0) continue;
                var found = paths.Select(p => Load(p, notes)).Where(o => o != null).ToList();
                list.arraySize = found.Count;
                for (int i = 0; i < found.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = found[i];
                notes.Add($"{property}: {string.Join(" + ", found.Select(o => o.name))}");
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            return "Settings: " + (notes.Count > 0 ? string.Join(", ", notes) : "already set up");
        }

        // A sound, or the prefab or material at that path.
        private static Object Load(string path, List<string> notes)
        {
            var found = AssetDatabase.LoadMainAssetAtPath(path);
            if (found == null) notes.Add($"{path} is missing, left out");
            return found;
        }

        // ---------------------------------------------------------------- the boxes

        private static bool AddSpitter(GameObject root, string box, List<string> notes)
        {
            bool changed = false;
            if (!root.TryGetComponent<SpitterBox>(out var spitter))
            {
                spitter = root.AddComponent<SpitterBox>();
                notes.Add("Spitter Box: added");
                changed = true;
            }
            var so = new SerializedObject(spitter);
            var pieces = so.FindProperty("pieces");
            if (pieces.arraySize == 0) changed |= FillPieces(root, box, pieces, notes);
            so.ApplyModifiedPropertiesWithoutUndo();
            if (!changed) notes.Add("already set up");
            return changed;
        }

        // The pieces it breaks into, where they sit on the whole box: one over the other is a body and its lid, side by side
        // two halves.
        private static bool FillPieces(GameObject root, string box, SerializedProperty pieces, List<string> notes)
        {
            string path = $"{Broken}{box}_Drop.prefab";
            var drop = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var whole = root.TryGetComponent<MeshFilter>(out var filter) ? filter.sharedMesh : null;
            var found = drop == null ? null : drop.GetComponentsInChildren<MeshFilter>(true)
                .Where(f => f.sharedMesh != null && f.name.StartsWith("Paper_Box")).ToList();
            if (whole == null || found == null || found.Count != 2)
            {
                notes.Add($"no two pieces in {path}: it stays in one piece (it can't open)");
                return false;
            }
            var all = Moved(found[0]);
            all.Encapsulate(Moved(found[1]));
            var shift = whole.bounds.center - all.center;
            Vector3 a = Moved(found[0]).center, b = Moved(found[1]).center;
            bool halves = Mathf.Abs(a.x - b.x) > Mathf.Abs(a.y - b.y);
            pieces.arraySize = 2;
            for (int i = 0; i < 2; i++)
            {
                var kind = halves ? SpitterBox.PieceKind.Half : (i == 0) == (a.y > b.y) ? SpitterBox.PieceKind.Lid : SpitterBox.PieceKind.Body;
                var piece = pieces.GetArrayElementAtIndex(i);
                piece.FindPropertyRelative("mesh").objectReferenceValue = found[i].sharedMesh;
                piece.FindPropertyRelative("position").vector3Value = found[i].transform.localPosition + shift;
                piece.FindPropertyRelative("bounds").boundsValue = found[i].sharedMesh.bounds;
                piece.FindPropertyRelative("kind").enumValueIndex = (int)kind;
            }
            notes.Add($"its look: {(halves ? "two halves" : "a body and a lid")} (box {whole.bounds.size:F3}, put together {all.size:F3})");
            return true;
        }

        private static Bounds Moved(MeshFilter piece)
        {
            var bounds = piece.sharedMesh.bounds;
            bounds.center += piece.transform.localPosition;
            return bounds;
        }

        private static bool AddPaid(GameObject root, List<string> notes)
        {
            if (root.GetComponent<PaidBox>() != null)
            {
                notes.Add("already set up");
                return false;
            }
            root.AddComponent<PaidBox>();
            notes.Add("Paid Box: added");
            return true;
        }

        private static bool TakeOff<T>(GameObject root, List<string> notes) where T : Component
        {
            if (!root.TryGetComponent<T>(out var it))
            {
                notes.Add("nothing to remove");
                return false;
            }
            Object.DestroyImmediate(it);
            notes.Add(typeof(T).Name + ": removed");
            return true;
        }

        // Loads the prefab, lets Edit change it and saves it only if something changed (a backup copy first).
        private static string Change(string path, System.Func<GameObject, List<string>, bool> edit)
        {
            string label = Path.GetFileNameWithoutExtension(path);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return label + ": missing, skipped";
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage != null && stage.assetPath == path) return label + ": open in Prefab Mode, skipped (close it and run again)";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var notes = new List<string>();
                if (!edit(root, notes)) return $"{label}: {string.Join(", ", notes)}";
                Backup(path);
                PrefabUtility.SaveAsPrefabAsset(root, path);
                return $"{label}: {string.Join(", ", notes)}, saved";
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // A copy of the prefab file from before the first change (a later run keeps it).
        private static void Backup(string assetPath)
        {
            string folder = Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyDocuments),
                "429R_claude_backups", "2026-12-22", "spitter_box");
            Directory.CreateDirectory(folder);
            string to = Path.Combine(folder, Path.GetFileName(assetPath));
            if (!File.Exists(to)) File.Copy(assetPath, to);
        }
    }
}
