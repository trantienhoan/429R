using System.Collections.Generic;
using System.Linq;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Rooms > Toughen Gate 1 Metal Furniture (user 2026-12-03: "some of the unused [furniture], which
    /// have not been edit to be good enough to use right now are being used in gate 1 ... like the metal table or metal
    /// chair, make their health super high so they really hard to break, check their sounds also").
    /// The *_Metal furniture in Prefabs/BedRoom is used only by gate 1's junk piles (JunkPiles on Play_Ground_Z); the main
    /// game never uses it. For each piece:
    /// - its Health FSM's 'health' = Metal Health (was 3-10, the chair 50; the wooden bed has 27);
    /// - it breaks with its own metal hit sounds (its Break_Complete list held wooden break sounds on 5 pieces);
    /// - Livingroom_Table_2_Metal, silent when hit, gets the same random metal hit its sister table has (metal_object_hit
    ///   1-3: Array Get Random + Audio Play in Damage's "Deal 1 damage").
    /// Re-runnable (a second run changes nothing). Backup of each prefab before the first change. Never the scene.
    /// </summary>
    public static class MetalFurnitureMenu
    {
        private const string Log = "[Metal Furniture]";
        private const string Folder = "Assets/Prefabs/BedRoom";
        private const float MetalHealth = 500f;
        private static readonly string[] TableHits =
        {
            "Assets/Audio/SFX/metal_object_hit_1.wav", "Assets/Audio/SFX/metal_object_hit_2.wav", "Assets/Audio/SFX/metal_object_hit_3.wav",
        };

        [MenuItem("Tools/429 Game/Rooms/Toughen Gate 1 Metal Furniture")]
        public static void Toughen()
        {
            if (EditorApplication.isPlaying) { Debug.LogError($"{Log} Stop Play mode first; nothing changed."); return; }
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            var lines = new List<string>();
            string stamp = System.DateTime.Now.ToString("yyyy-MM-dd_HHmmss");
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { Folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string name = System.IO.Path.GetFileNameWithoutExtension(path);
                if (!name.EndsWith("_Metal") || System.IO.Path.GetDirectoryName(path).Replace('\\', '/') != Folder) continue;
                if (stage != null && stage.assetPath == path) { lines.Add(name + ": open in Prefab Mode, skipped"); continue; }
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var notes = new List<string>();
                    var fsms = root.GetComponents<PlayMakerFSM>();
                    var health = fsms.FirstOrDefault(f => f.FsmName == "Health");
                    var damage = fsms.FirstOrDefault(f => f.FsmName == "Damage");
                    if (health == null || damage == null) { lines.Add(name + ": no Health / Damage FSM, left alone"); continue; }
                    foreach (var f in fsms) { if (!f.Fsm.Initialized) f.Fsm.Init(f); foreach (var s in f.FsmStates) s.LoadActions(); }

                    bool changed = false;
                    var hits = damage.FsmVariables.ArrayVariables.FirstOrDefault(a => a.Name == "randomHitSound");
                    if (hits == null && AddHitSound(damage, notes)) { changed = true; hits = damage.FsmVariables.ArrayVariables.FirstOrDefault(a => a.Name == "randomHitSound"); }
                    var hitClips = hits != null ? hits.Values.OfType<AudioClip>().ToArray() : new AudioClip[0];

                    var breaks = health.FsmVariables.ArrayVariables.FirstOrDefault(a => a.Name == "Break_Complete");
                    if (breaks != null && hitClips.Length > 0)
                    {
                        var now = breaks.Values.OfType<AudioClip>().ToArray();
                        if (!now.SequenceEqual(hitClips))
                        {
                            notes.Add("breaks with " + string.Join("/", hitClips.Select(c => c.name)) + " (was " +
                                      string.Join("/", now.Select(c => c.name)) + ")");
                            breaks.Values = hitClips.Cast<object>().ToArray();
                            breaks.SaveChanges();
                            changed = true;
                        }
                    }
                    else if (breaks == null) notes.Add("no break sound list (pop only)");

                    if (changed)
                    {
                        foreach (var f in fsms) { foreach (var s in f.FsmStates) s.SaveActions(); EditorUtility.SetDirty(f); }
                    }
                    float old = health.FsmVariables.FindFsmFloat("health")?.Value ?? -1f;
                    if (!Mathf.Approximately(old, MetalHealth)) { SetHealth(health, MetalHealth); changed = true; notes.Insert(0, $"health {old:0} > {MetalHealth:0}"); }
                    else notes.Insert(0, $"health {MetalHealth:0} already");

                    if (changed)
                    {
                        Backup(path, name, stamp);
                        PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
                        if (!saved) notes.Add("COULD NOT SAVE");
                    }
                    lines.Add(name + ": " + string.Join("; ", notes) + (changed ? "" : " (nothing to change)"));
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"{Log} {lines.Count} pieces:\n" + string.Join("\n", lines));
        }

        [MenuItem("Tools/429 Game/Rooms/Toughen Gate 1 Metal Furniture", true)]
        private static bool CanRun() => !EditorApplication.isPlaying;

        // A random metal hit in the Damage FSM's "Deal 1 damage", the way Livingroom_Table_Metal has it. The actions point
        // at the very variable instances added (a separate instance with the same name saves blank).
        private static bool AddHitSound(PlayMakerFSM damage, List<string> notes)
        {
            var state = damage.FsmStates.FirstOrDefault(s => s.Name == "Deal 1 damage");
            var clips = TableHits.Select(p => AssetDatabase.LoadAssetAtPath<AudioClip>(p)).Where(c => c != null).ToArray();
            if (state == null || clips.Length == 0) { notes.Add("silent when hit, but no 'Deal 1 damage' state or clips: left silent"); return false; }

            var vars = damage.FsmVariables;
            var array = new FsmArray("randomHitSound") { ElementType = VariableType.Object, ObjectType = typeof(AudioClip) };
            array.Values = clips.Cast<object>().ToArray();
            array.SaveChanges();
            vars.ArrayVariables = vars.ArrayVariables.Concat(new[] { array }).ToArray();
            var pick = new FsmObject("randomHit") { ObjectType = typeof(AudioClip) };
            vars.ObjectVariables = vars.ObjectVariables.Concat(new[] { pick }).ToArray();
            array = vars.ArrayVariables.First(a => a.Name == "randomHitSound");
            pick = vars.ObjectVariables.First(o => o.Name == "randomHit");

            var get = new ArrayGetRandom();
            get.Reset();
            get.array = array;
            get.storeValue = new FsmVar(pick);
            get.noRepeat = true;
            var play = new AudioPlay();
            play.Reset();
            play.oneShotClip = pick;
            play.volume = 1f;
            play.WaitForEndOfClip = false;
            state.Actions = state.Actions.Concat(new FsmStateAction[] { get, play }).ToArray();
            notes.Add("silent when hit: now plays " + string.Join("/", clips.Select(c => c.name)));
            return true;
        }

        private static void SetHealth(PlayMakerFSM fsm, float value)
        {
            var so = new SerializedObject(fsm);
            var floats = so.FindProperty("fsm.variables.floatVariables");
            for (int i = 0; i < floats.arraySize; i++)
            {
                var v = floats.GetArrayElementAtIndex(i);
                if (v.FindPropertyRelative("name").stringValue == "health") v.FindPropertyRelative("value").floatValue = value;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Backup(string path, string name, string stamp)
        {
            try
            {
                string dir = System.IO.Path.GetFullPath($"Exports/Rooms_Backups/metal_furniture_{stamp}");
                System.IO.Directory.CreateDirectory(dir);
                System.IO.File.Copy(System.IO.Path.GetFullPath(path), System.IO.Path.Combine(dir, name + ".prefab"), true);
            }
            catch (System.Exception e) { Debug.LogWarning($"{Log} No backup of {name} ({e.Message})."); }
        }
    }
}
