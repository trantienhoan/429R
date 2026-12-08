using System.Collections.Generic;
using UnityEngine;

namespace Game.Themes
{
    /// <summary>
    /// The gates stay Halloween (user, 2026-12-08: "gate 1 drops pumpkins at Christmas"). A prefab the theme reskins
    /// (Pumpkin_On_Tree becomes a snowball, its broken pieces snow chunks) also comes out in gate 1, the junkyard: the
    /// house furniture in its junk piles and props breaks into pieces that each turn into a Pumpkin_On_Tree. While gate
    /// 1 is out (JunkyardYard or CauldronDefence), an instance made there wears its Gate Twin's look instead: a copy of
    /// the prefab kept out of every theme's swaps (Prefabs/Gates/..._Gate, made by Tools > 429 Game > Theme > Gate 1
    /// Keeps Pumpkins). Each part takes the twin's mesh, materials and collider mesh, matched by its path; nothing else
    /// changes (its FSMs, sizes, ingredient id and references stay). On Halloween both look the same: it does nothing.
    /// </summary>
    [DisallowMultipleComponent]
    public class ThemeGateTwin : MonoBehaviour
    {
        [Tooltip("The same prefab kept Halloween for the gates (Prefabs/Gates/..._Gate). Set by Theme > Gate 1 Keeps Pumpkins.")]
        public GameObject gateTwin;

        private sealed class Look
        {
            public string path;
            public Mesh mesh;
            public Material[] materials;
            public Mesh colliderMesh;
            public bool hasFilter, hasRenderer, hasCollider;
        }

        private static readonly Dictionary<GameObject, List<Look>> Looks = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Looks.Clear();

        /// <summary>Whether gate 1 (the junkyard) is out now.</summary>
        public static bool InGate1 => Game.PlayGround.JunkyardYard.Current != null || Game.PlayGround.CauldronDefence.Current != null;

        private void Awake()
        {
            if (gateTwin == null || ThemeState.Is(ThemeState.Halloween) || !InGate1) return;
            WearTwin();
        }

        /// <summary>Puts the twin's look on this object (mesh, materials, collider mesh, part by part).</summary>
        public void WearTwin()
        {
            if (gateTwin == null) return;
            if (!Looks.TryGetValue(gateTwin, out var looks)) Looks[gateTwin] = looks = Read(gateTwin.transform);
            foreach (var look in looks)
            {
                var part = look.path.Length == 0 ? transform : transform.Find(look.path);
                if (part == null) continue;
                if (look.hasFilter && part.TryGetComponent(out MeshFilter mf)) mf.sharedMesh = look.mesh;
                if (look.hasRenderer && part.TryGetComponent(out Renderer r)) r.sharedMaterials = look.materials;
                if (look.hasCollider && part.TryGetComponent(out MeshCollider mc) && mc.sharedMesh != look.colliderMesh) mc.sharedMesh = look.colliderMesh;
            }
        }

        private static List<Look> Read(Transform root)
        {
            var list = new List<Look>();
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                var look = new Look { path = PathOf(t, root) };
                if (t.TryGetComponent(out MeshFilter mf)) { look.hasFilter = true; look.mesh = mf.sharedMesh; }
                if (t.TryGetComponent(out MeshRenderer r)) { look.hasRenderer = true; look.materials = r.sharedMaterials; }
                if (t.TryGetComponent(out MeshCollider mc)) { look.hasCollider = true; look.colliderMesh = mc.sharedMesh; }
                if (look.hasFilter || look.hasRenderer || look.hasCollider) list.Add(look);
            }
            return list;
        }

        private static string PathOf(Transform t, Transform root)
        {
            if (t == root) return "";
            var parts = new List<string>();
            for (var p = t; p != null && p != root; p = p.parent) parts.Add(p.name);
            parts.Reverse();
            return string.Join("/", parts);
        }
    }
}
