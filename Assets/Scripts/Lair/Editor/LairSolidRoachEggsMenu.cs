using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Lair > Roach Eggs: Solid (user 2026-11-29: "check the play room, add collider for cockroach
    /// shit"): the cockroach egg piles (Prefabs/Lair/Lair_Roach_Eggs, put down by the playroom's and the living room's
    /// Lair_Roach_Eggs_Pos) had no collider at all, so hands, gloves and weapons went through them. Each egg sac gets a
    /// capsule round its mesh (still a looks-only prop: no Rigidbody; the purple hole still eats it through Purple Hole
    /// Food). Re-runnable; "Roach Eggs: Solid: Back As Before" takes the capsules off again. Prefab only, no scene change.
    /// </summary>
    public static class LairSolidRoachEggsMenu
    {
        private const string Tag = "[Roach Eggs]";
        private const string PrefabPath = "Assets/Prefabs/Lair/Lair_Roach_Eggs.prefab";
        private const string EggMesh = "Lair_Egg_Sac";
        // A little inside the mesh's own box, so the round capsule hugs the egg.
        private const float Fit = 0.9f;

        [MenuItem("Tools/429 Game/Lair/Roach Eggs: Solid")]
        public static void Run() => Apply(false);

        [MenuItem("Tools/429 Game/Lair/Roach Eggs: Solid: Back As Before")]
        public static void Undo() => Apply(true);

        [MenuItem("Tools/429 Game/Lair/Roach Eggs: Solid", true)]
        [MenuItem("Tools/429 Game/Lair/Roach Eggs: Solid: Back As Before", true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        private static void Apply(bool undo)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null)
            {
                Debug.LogWarning($"{Tag} no {PrefabPath}");
                return;
            }
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            var notes = new List<string>();
            int changed = 0;
            try
            {
                foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
                {
                    var mesh = filter.sharedMesh;
                    if (mesh == null || !mesh.name.StartsWith(EggMesh)) continue;
                    var capsule = filter.GetComponent<CapsuleCollider>();
                    if (undo)
                    {
                        if (capsule == null) continue;
                        Object.DestroyImmediate(capsule, true);
                        changed++;
                        continue;
                    }
                    if (capsule == null)
                    {
                        capsule = filter.gameObject.AddComponent<CapsuleCollider>();
                        changed++;
                    }
                    var box = mesh.bounds;
                    capsule.direction = 1;
                    capsule.center = box.center;
                    capsule.radius = Mathf.Max(box.size.x, box.size.z) * 0.5f * Fit;
                    capsule.height = Mathf.Max(box.size.y * Fit, capsule.radius * 2f);
                    capsule.isTrigger = false;
                }
                if (changed > 0) PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                notes.Add(undo ? $"{changed} capsules taken off" : $"{changed} egg sacs got a capsule");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            Debug.Log($"{Tag} {PrefabPath}: {string.Join("; ", notes)}{(changed == 0 ? " (already so)" : "")}.");
        }
    }
}
