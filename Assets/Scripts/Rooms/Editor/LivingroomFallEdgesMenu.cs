using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Rooms > Living Room Fall Edges Meet The Floor (user 2026-12-09: "Sometimes objects fall to the
    /// dark fall edge, but instead of break they stay there"). A thing goes over a fall edge only once its middle is in the
    /// edge's box, and the living room's boxes began past the dark ground: the round-1 ring 0.25 m past the 9 m floor
    /// (4.75; 0.38 m in the game, x1.5), the playroom's outer ring 0.1 m past its arms' ends (7.61) and its black corners
    /// 0.25 m past the floor. Things lying on that strip stayed. Now each box starts 4 cm past the floor, as the bedrooms'
    /// do (4.54 for their 4.5): the round-1 ring at 4.54 and the outer ring at 7.54 (their outer faces kept), and the
    /// corners with a 4 cm margin (Playroom Corner Fall Edges, run again). The secret room still moves them when it opens
    /// (it works from their sizes then). Prefab only (Prefabs/Bases/Livingroom_Kit_Base), re-runnable; Build Living Room
    /// Kit Room does the same.
    /// </summary>
    public static class LivingroomFallEdgesMenu
    {
        private const string Tag = "[Living Room Fall Edges]";
        private const string PrefabPath = "Assets/Prefabs/Bases/Livingroom_Kit_Base.prefab";
        // In the kit base's own (x1) metres: the living room floor's half width, and where the playroom's arms end.
        private const float Middle = 4.5f;
        private const float ArmEnd = 7.5f;
        /// <summary>How far past the floor's edge a fall edge starts (kit base metres).</summary>
        public const float Margin = 0.04f;

        private static readonly (string name, float floor)[] Edges =
        {
            ("Fall Edge Round 1 North", Middle), ("Fall Edge Round 1 South", Middle),
            ("Fall Edge Round 1 East", Middle), ("Fall Edge Round 1 West", Middle),
            ("Fall Edge North", ArmEnd), ("Fall Edge South", ArmEnd),
            ("Fall Edge East", ArmEnd), ("Fall Edge West", ArmEnd),
        };

        [MenuItem("Tools/429 Game/Rooms/Living Room Fall Edges Meet The Floor")]
        private static void Menu() => Run();

        [MenuItem("Tools/429 Game/Rooms/Living Room Fall Edges Meet The Floor", true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        public static string Run()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null) return Log($"{Tag} no {PrefabPath}");
            var notes = new List<string>();
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                Fit(root, notes);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            PlayroomCornerEdgesMenu.Run();
            return Log($"{Tag} {string.Join("; ", notes)}. Playroom corners: from {Margin} m past the floor.");
        }

        /// <summary>
        /// Each ring edge's box starts Margin past the floor's edge, its outer face kept. The edges' boxes aren't turned;
        /// each lies along the axis it sits out on from the room's middle.
        /// </summary>
        public static void Fit(GameObject room, List<string> notes)
        {
            var rootT = room.transform;
            foreach (var (name, floor) in Edges)
            {
                var t = rootT.Find("Fall Edges/" + name);
                if (t == null || !t.TryGetComponent(out BoxCollider box))
                {
                    notes.Add("no " + name);
                    continue;
                }
                var middle = rootT.InverseTransformPoint(t.TransformPoint(box.center));
                bool alongX = Mathf.Abs(middle.x) > Mathf.Abs(middle.z);
                var axis = alongX ? Vector3.right : Vector3.forward;
                // Its depth along the axis in the room's metres (the box's own scale against the room's).
                float scale = rootT.InverseTransformVector(t.TransformVector(axis)).magnitude;
                float at = alongX ? middle.x : middle.z;
                float sign = Mathf.Sign(at);
                float depth = (alongX ? box.size.x : box.size.z) * scale;
                float outer = Mathf.Abs(at) + depth / 2f;
                float inner = floor + Margin;
                float was = Mathf.Abs(at) - depth / 2f;
                if (Mathf.Abs(was - inner) < 0.001f)
                {
                    notes.Add($"{name} already from {inner:0.##}");
                    continue;
                }
                var newMiddle = middle;
                if (alongX) newMiddle.x = sign * (outer + inner) / 2f;
                else newMiddle.z = sign * (outer + inner) / 2f;
                var center = t.InverseTransformPoint(rootT.TransformPoint(newMiddle));
                var size = box.size;
                if (alongX) size.x = (outer - inner) / scale;
                else size.z = (outer - inner) / scale;
                box.center = center;
                box.size = size;
                if (t.TryGetComponent(out NavMeshObstacle hole))
                {
                    hole.center = center;
                    hole.size = size;
                }
                EditorUtility.SetDirty(box);
                notes.Add($"{name}: from {was:0.###} to {inner:0.##}");
            }
        }

        private static string Log(string text)
        {
            Debug.Log(text);
            return text;
        }
    }
}
