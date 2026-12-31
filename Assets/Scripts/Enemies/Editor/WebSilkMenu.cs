using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// The spider silk look (429-Web-Ball-Implementation, 2026-12-30): new models and one small painted texture for the web
    /// shots and the cocoons. Only looks: the prefabs keep their size, hit radius, colliders, FSMs and spawn points.
    /// - Web_Shot: the spiders' shot (Spider_Web_Ball) and, in purple, the bees' (Bee_Poison_Sting; the small one follows it).
    /// - Web_Cocoon_Eyes: the cocoons that always hold spiders (On_Web 1, On_Barrel 1-3, On_Flea 3), and the three
    ///   hanging in Spider_Web that drop On_Web.
    /// - Web_Cocoon, no eyes: On_FleaBig, which hatches nothing (its spawns are off).
    /// Checks everything first and changes nothing when something is missing. A second run changes nothing. "Go Back" puts
    /// the old models and materials on again. The other menus that make these prefabs (Smarter Spider, Bee Poison Web)
    /// ask this one what they should wear.
    /// </summary>
    public static class WebSilkMenu
    {
        private const string Root = "Tools/429 Game/Enemies/Spider Silk Look/";
        private const string LogTitle = "[Spider Silk]";
        private const string Models = "Assets/Models/Web_Balls/";
        private const string Textures = "Assets/M_Textures/Web_Balls/";
        private const string SilkMaterialPath = "Assets/Materials/Web_Silk_Mat.mat";
        private const string PoisonMaterialPath = "Assets/Data/Effects/Bee Poison Web.mat";
        private const string OldMaterialPath = "Assets/Materials/Bedroom_Set_1_Mat.mat";
        private const string OldShot = "Assets/Models/Bedroom_Stuffs/New_Web_Ball.fbx";
        private const string OldCocoon = "Assets/Models/Bedroom_Stuffs/Web_Ball.fbx";
        private const string Bugs = "Assets/Prefabs/Enemies/Enemies_Smarter/";
        private const string Items = "Assets/Prefabs/Items/Breakable/";
        private const string ShotPrefab = Bugs + "Spider_Web_Ball.prefab";
        // As much of its own colour as it glows by itself, like the old web balls: enough to read in the dark rooms.
        private const float SelfLight = 0.16f;

        private sealed class Target
        {
            public string prefab;
            // The parts under its root that show it (null = the root itself).
            public string[] parts;
            // The new and the old model; null = the one it inherits.
            public string model, oldModel;
            public string material = SilkMaterialPath, oldMaterial = OldMaterialPath;
        }

        // In this order: the bees' shots are variants of the spiders'.
        private static readonly Target[] Targets =
        {
            new() { prefab = ShotPrefab, model = Models + "Web_Shot.fbx", oldModel = OldShot },
            new() { prefab = Bugs + "Bee_Poison_Sting.prefab", material = PoisonMaterialPath, oldMaterial = PoisonMaterialPath },
            new() { prefab = Bugs + "Bee_Poison_Sting_Small.prefab", material = null, oldMaterial = null },
            new() { prefab = Items + "Web_Ball_On_Web.prefab", model = Models + "Web_Cocoon_Eyes.fbx", oldModel = OldCocoon },
            new() { prefab = Items + "Web_Ball_On_Barrel.prefab", model = Models + "Web_Cocoon_Eyes.fbx", oldModel = OldCocoon },
            new() { prefab = Items + "Web_Ball_On_Flea.prefab", model = Models + "Web_Cocoon_Eyes.fbx", oldModel = OldCocoon },
            new() { prefab = Items + "Web_Ball_On_FleaBig.prefab", model = Models + "Web_Cocoon.fbx", oldModel = OldCocoon },
            new()
            {
                prefab = "Assets/Prefabs/BedRoom/Spider_Web.prefab", model = Models + "Web_Cocoon_Eyes.fbx", oldModel = OldCocoon,
                parts = new[] { "Web_Balls/Web_Ball", "Web_Balls/Web_Ball (1)", "Web_Balls/Web_Ball (2)" }
            }
        };

        [MenuItem(Root + "Put On")]
        private static void PutOn() => Run(true, true);

        [MenuItem(Root + "Check Only (Changes Nothing)")]
        private static void Check() => Run(true, false);

        [MenuItem(Root + "Go Back to the Old Web Balls")]
        private static void GoBack() => Run(false, true);

        [MenuItem(Root + "Put On", true)]
        [MenuItem(Root + "Go Back to the Old Web Balls", true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        /// <summary>The spiders' shot wears the new silk (the other menus then keep it on).</summary>
        public static bool IsOn
        {
            get
            {
                var shot = AssetDatabase.LoadAssetAtPath<GameObject>(ShotPrefab);
                // (Not made yet: a new one gets the silk.)
                return ShotMesh != null && SilkMaterial != null &&
                       (shot == null || (shot.TryGetComponent(out MeshFilter filter) && filter.sharedMesh == ShotMesh));
            }
        }

        /// <summary>The web shot's model, without eyes.</summary>
        public static Mesh ShotMesh => MeshOf(Models + "Web_Shot.fbx");

        /// <summary>The white silk.</summary>
        public static Material SilkMaterial => AssetDatabase.LoadAssetAtPath<Material>(SilkMaterialPath);

        /// <summary>The bees' purple silk on this material: its own painted copy of the texture, so nothing is tinted twice.</summary>
        public static void DressPoison(Material material) => Dress(material, Texture("Web_Silk_Poison"));

        private static void Run(bool silk, bool write)
        {
            var missing = Missing();
            if (missing.Count > 0)
            {
                Debug.LogError(LogTitle + " Nothing changed. Missing: " + string.Join(", ", missing));
                return;
            }
            var log = new List<string>();
            int changes = 0;
            if (silk) changes += SetMaterials(write, log);
            foreach (var target in Targets) changes += SetTarget(target, silk, write, log);
            if (!silk && write) BeePoisonWebMenu.DressOld(AssetDatabase.LoadAssetAtPath<Material>(PoisonMaterialPath));
            if (write) AssetDatabase.SaveAssets();
            Debug.Log($"{LogTitle} {(silk ? "New silk" : "Old web balls")}{(write ? "" : ", check only")}: " +
                      (changes == 0 ? "already so, nothing to change" : $"{changes} {(write ? "changed" : "would change")}") + ".\n" + string.Join("\n", log));
        }

        private static List<string> Missing()
        {
            var missing = new List<string>();
            foreach (var path in Targets.SelectMany(t => new[] { t.model, t.oldModel }).Where(p => p != null).Distinct())
                if (MeshOf(path) == null) missing.Add(path);
            foreach (var name in new[] { "Web_Silk", "Web_Silk_Poison" })
                if (Texture(name) == null) missing.Add(Textures + name + ".png");
            foreach (var path in new[] { OldMaterialPath, PoisonMaterialPath })
                if (AssetDatabase.LoadAssetAtPath<Material>(path) == null) missing.Add(path);
            foreach (var target in Targets)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(target.prefab);
                if (prefab == null) missing.Add(target.prefab);
                else
                    foreach (var part in target.parts ?? new string[] { null })
                    {
                        var at = part == null ? prefab.transform : prefab.transform.Find(part);
                        if (at == null || !at.TryGetComponent(out MeshFilter _) || !at.TryGetComponent(out MeshRenderer _))
                            missing.Add($"{prefab.name}'s {part ?? "own"} model");
                    }
            }
            return missing;
        }

        // One prefab's model(s) and material; how many of them weren't so yet.
        private static int SetTarget(Target target, bool silk, bool write, List<string> log)
        {
            string name = System.IO.Path.GetFileNameWithoutExtension(target.prefab);
            var mesh = MeshOf(silk ? target.model : target.oldModel);
            string materialPath = silk ? target.material : target.oldMaterial;
            var material = materialPath == null ? null : AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            int changes = Set(AssetDatabase.LoadAssetAtPath<GameObject>(target.prefab), target, mesh, material, silk, false, out string says);
            if (changes == 0 || !write)
            {
                log.Add($"{name}: {(changes == 0 ? "as it should be" : "would get " + says)}");
                return changes;
            }
            var root = PrefabUtility.LoadPrefabContents(target.prefab);
            try
            {
                Set(root, target, mesh, material, silk, true, out says);
                PrefabUtility.SaveAsPrefabAsset(root, target.prefab);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            log.Add($"{name}: {says}");
            return changes;
        }

        private static int Set(GameObject root, Target target, Mesh mesh, Material material, bool silk, bool write, out string says)
        {
            int changes = 0;
            var notes = new List<string>();
            foreach (var part in target.parts ?? new string[] { null })
            {
                var at = part == null ? root.transform : root.transform.Find(part);
                var filter = at.GetComponent<MeshFilter>();
                var renderer = at.GetComponent<MeshRenderer>();
                if (mesh != null && filter.sharedMesh != mesh)
                {
                    changes++;
                    notes.Add(mesh.name);
                    if (write) filter.sharedMesh = mesh;
                }
                // A variant with its own copy of the model: it follows the spiders' shot again.
                if (mesh == null)
                {
                    var own = new SerializedObject(filter).FindProperty("m_Mesh");
                    if (own.prefabOverride)
                    {
                        changes++;
                        notes.Add("the spiders' shot's model");
                        if (write) PrefabUtility.RevertPropertyOverride(own, InteractionMode.AutomatedAction);
                    }
                }
                // (Before the first run there is no silk material yet.)
                if (silk && target.material == SilkMaterialPath && material == null || material != null && renderer.sharedMaterial != material)
                {
                    changes++;
                    notes.Add(material != null ? material.name : "Web_Silk_Mat");
                    if (write && material != null) renderer.sharedMaterial = material;
                }
            }
            says = string.Join(", ", notes.GroupBy(n => n).Select(g => g.Count() > 1 ? $"{g.Key} x{g.Count()}" : g.Key));
            return changes;
        }

        // The white silk's material, made once, and the bees' purple one, both plain: one texture, no shine, no bumps.
        private static int SetMaterials(bool write, List<string> log)
        {
            int changes = 0;
            var silk = SilkMaterial;
            if (silk == null)
            {
                changes++;
                if (write)
                {
                    silk = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    Dress(silk, Texture("Web_Silk"));
                    AssetDatabase.CreateAsset(silk, SilkMaterialPath);
                }
                log.Add("Web_Silk_Mat: " + (write ? "made" : "would be made"));
            }
            else changes += Redress(silk, Texture("Web_Silk"), write, log);
            return changes + Redress(AssetDatabase.LoadAssetAtPath<Material>(PoisonMaterialPath), Texture("Web_Silk_Poison"), write, log);
        }

        private static int Redress(Material material, Texture2D texture, bool write, List<string> log)
        {
            if (IsDressed(material, texture))
            {
                log.Add(material.name + ": as it should be");
                return 0;
            }
            if (write) Dress(material, texture);
            log.Add($"{material.name}: {(write ? "" : "would get ")}{texture.name}");
            return 1;
        }

        private static Color Glow => new(SelfLight, SelfLight, SelfLight, 1f);

        private static bool IsDressed(Material material, Texture2D texture) =>
            material.GetTexture("_BaseMap") == texture && material.GetTexture("_EmissionMap") == texture &&
            material.GetColor("_BaseColor") == Color.white && material.GetColor("_EmissionColor") == Glow &&
            material.GetTexture("_BumpMap") == null && material.GetTexture("_MetallicGlossMap") == null &&
            material.GetFloat("_Smoothness") == 0f && material.IsKeywordEnabled("_EMISSION") &&
            !material.IsKeywordEnabled("_NORMALMAP") && !material.IsKeywordEnabled("_METALLICSPECGLOSSMAP");

        private static void Dress(Material material, Texture2D texture)
        {
            foreach (var map in new[] { "_BaseMap", "_MainTex", "_EmissionMap" }) material.SetTexture(map, texture);
            foreach (var map in new[] { "_BumpMap", "_MetallicGlossMap", "_OcclusionMap" }) material.SetTexture(map, null);
            foreach (var colour in new[] { "_BaseColor", "_Color" }) material.SetColor(colour, Color.white);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", 0f);
            material.SetColor("_EmissionColor", Glow);
            material.EnableKeyword("_EMISSION");
            // (Not None: with that flag the material's own check switches the glow off again.)
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            foreach (var keyword in new[] { "_NORMALMAP", "_METALLICSPECGLOSSMAP", "_OCCLUSIONMAP" }) material.DisableKeyword(keyword);
            EditorUtility.SetDirty(material);
        }

        private static Texture2D Texture(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + name + ".png");

        private static Mesh MeshOf(string path) => path == null ? null : AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().FirstOrDefault();
    }
}
