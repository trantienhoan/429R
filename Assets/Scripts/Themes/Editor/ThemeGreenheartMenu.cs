using System.Linq;
using Game.Story;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Greenheart on the Christmas seed tree (owner, 2026-12-27; plan/art/Pumpkin-Tree/Snow-Fruit/Greenheart): the stem and the
    /// eight leaves that hold the snowball, see GreenheartBloom. Christmas Setup > 44 Snow Fruit Tree calls Put, so running it
    /// again keeps everything. The two menus here only switch it: "45 Greenheart" and "45 Greenheart Off" (the tree as it was
    /// before). Halloween never has it: it sits on Snow_Core, which is only there at Christmas.
    /// </summary>
    public static class ThemeGreenheartMenu
    {
        private const string Tag = "[Greenheart]";
        private const string MenuPath = "Tools/429 Game/Theme/Christmas Setup/45 Greenheart";
        private const string TreePrefab = "Assets/Prefabs/Items/Breakable/Pumpkin_Tree.prefab";
        private const string MatPath = ChristmasThemeSetup.MaterialsFolder + "/Greenheart_Mat.mat";
        private const string ShaderName = "429/Greenheart Facets";

        // On the grown tree, in metres from its foot: the middle of the green pool in the fork, and the four green lines on the
        // trunk from below (Snow_Fruit_Tree_2.blend's; two behind, two on the side the player comes from).
        private static readonly Vector3 Pool = new(0f, 2.22f, 0.24f);
        private static readonly Vector3[] Lines =
        {
            new(0.42f, 0.64f, -0.68f), new(0.40f, 0.85f, -0.61f), new(0.40f, 1.04f, -0.50f), new(0.43f, 1.42f, -0.34f),
            new(-0.26f, 0.64f, -0.74f), new(-0.21f, 0.84f, -0.69f), new(-0.13f, 1.02f, -0.64f), new(0.01f, 1.41f, -0.55f),
            new(0.83f, 0.33f, 1.32f), new(0.52f, 0.68f, 0.91f), new(0.15f, 1.11f, 0.74f), new(-0.06f, 1.96f, 0.74f),
            new(-0.92f, 0.27f, 1.34f), new(-0.62f, 0.64f, 0.92f), new(-0.44f, 1.04f, 0.69f), new(-0.30f, 1.48f, 0.52f),
        };
        private const float OffTheWood = 0.07f; // the sparks run this far in front of the bark

        [MenuItem(MenuPath, false, 85)]
        private static void OnMenu() => Debug.Log(Switch(true));
        [MenuItem(MenuPath + " Off", false, 85)]
        private static void OffMenu() => Debug.Log(Switch(false));

        public static string Switch(bool on)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return $"{Tag} Stop play mode first.";
            var root = PrefabUtility.LoadPrefabContents(TreePrefab);
            try
            {
                var bloom = root.GetComponentInChildren<GreenheartBloom>(true);
                if (bloom == null) return $"{Tag} not on the tree yet: run Christmas Setup > 44 Snow Fruit Tree first.";
                bloom.enabled = on;
                PrefabUtility.SaveAsPrefabAsset(root, TreePrefab);
                return $"{Tag} {(on ? "on" : "off")}.";
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        /// <summary>Puts it on this tree's Snow_Core (or links it again; its switch stays as it is). Says what it did.</summary>
        public static string Put(Transform tree, Transform shell, Transform core)
        {
            var skin = tree.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(s => s.sharedMesh != null && s.sharedMesh.subMeshCount == 2);
            var mesh = skin.sharedMesh;
            int trunk = System.Array.FindIndex(skin.bones, b => b.name == "Bone"), fork = System.Array.FindIndex(skin.bones, b => b.name == "Bone.001");
            if (trunk < 0 || fork < 0) return "  Greenheart: the tree has no Bone or Bone.001, not put on";
            // The mesh stands as the grown tree does; a skinned place is each bone's own copy of it, by the weights there.
            var toMesh = (tree.worldToLocalMatrix * skin.transform.localToWorldMatrix).inverse;
            var binds = mesh.bindposes;
            var corners = mesh.vertices;
            var weights = mesh.boneWeights;
            var sap = Lines.Select(at =>
            {
                var out_ = new Vector3(at.x, 0f, at.z).normalized;
                Vector3 on = toMesh.MultiplyPoint3x4(at), off = toMesh.MultiplyPoint3x4(at + out_ * OffTheWood);
                int near = 0;
                for (int i = 1; i < corners.Length; i++)
                    if ((corners[i] - on).sqrMagnitude < (corners[near] - on).sqrMagnitude) near = i;
                float low = On(weights[near], trunk), high = On(weights[near], fork);
                return new GreenheartBloom.Sap
                {
                    onTrunk = binds[trunk].MultiplyPoint3x4(off), onFork = binds[fork].MultiplyPoint3x4(off),
                    fork = low + high > 0f ? high / (low + high) : 1f,
                };
            }).ToArray();
            var bloom = core.GetComponent<GreenheartBloom>();
            bool first = bloom == null;
            if (first) bloom = core.gameObject.AddComponent<GreenheartBloom>();
            bloom.SetUp(shell.GetComponent<MeshRenderer>(), Facets(), skin.bones[trunk], skin.bones[fork],
                binds[fork].MultiplyPoint3x4(toMesh.MultiplyPoint3x4(Pool)), sap);
            return $"  Greenheart {(first ? "put on" : "linked again")}, {(bloom.enabled ? "on" : "off")}: {sap.Length / GreenheartShape.LinePoints} green lines";
        }

        private static float On(BoneWeight w, int bone) =>
            (w.boneIndex0 == bone ? w.weight0 : 0f) + (w.boneIndex1 == bone ? w.weight1 : 0f) + (w.boneIndex2 == bone ? w.weight2 : 0f) + (w.boneIndex3 == bone ? w.weight3 : 0f);

        // One material for every tree. Its numbers stay as they are tuned.
        private static Material Facets()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
            var shader = Shader.Find(ShaderName);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, MatPath);
            }
            else if (mat.shader != shader) mat.shader = shader;
            return mat;
        }
    }
}
