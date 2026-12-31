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
    /// 31 December (429-Followup-2026-12-31): the last grey sacs too, on headboards, in room corners and in the nests
    /// (Web_Sac, Web_Sac_Cluster; every room takes them from two prefabs); the cockroaches' brown eggs keep the old model.
    /// And how silk moves: Resources/Spider Silk (threads behind a shot, strips off a swatted one, stirring cocoons), with
    /// Silk_Shreds and its purple twin, and Silk Cocoon on the ones that hold spiders. "Go Back" is for the looks; the
    /// movement has its three switches in Resources/Spider Silk.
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
        private const string Lair = "Assets/Prefabs/Lair/";
        private const string OldSac = "Assets/Models/Lair/Lair_Egg_Sac.fbx";
        private const string OldCluster = "Assets/Models/Lair/Lair_Egg_Sac_Cluster.fbx";
        private const string SettingsPath = "Assets/Resources/Spider Silk.asset";
        private const string ThreadPath = "Assets/Data/Effects/Web Silk Thread.mat";
        private const string ShredPrefab = "Assets/Prefabs/Effects/Silk_Shreds.prefab";
        private const string PoisonShredPrefab = "Assets/Prefabs/Effects/Silk_Shreds_Poison.prefab";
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
            // Every part of it that wears the sac's model, wherever it is.
            public bool everySac;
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
            },
            new() { prefab = Lair + "Lair_Egg_Sac.prefab", model = Models + "Web_Sac.fbx", oldModel = OldSac, parts = new[] { "Lair_Egg_Sac" } },
            new() { prefab = Lair + "Lair_Egg_Sac_Cluster.prefab", model = Models + "Web_Sac_Cluster.fbx", oldModel = OldCluster, parts = new[] { "Lair_Egg_Sac_Cluster" } },
            new() { prefab = Lair + "Lair_Web_Strand_Sac.prefab", model = Models + "Web_Sac.fbx", oldModel = OldSac, parts = new[] { "Lair_Egg_Sac" } },
            // (These take the sac's prefab for the cockroaches' eggs, with a brown material: they keep the model it had.)
            new() { prefab = Lair + "Lair_Roach_Eggs.prefab", model = OldSac, oldModel = OldSac, material = null, oldMaterial = null, everySac = true },
            new() { prefab = Lair + "Lair_Roach_Nest.prefab", model = OldSac, oldModel = OldSac, material = null, oldMaterial = null, everySac = true }
        };

        // The cocoons that hold spiders, and which part shows each.
        private static readonly (string prefab, string[] parts)[] Occupied =
        {
            (Items + "Web_Ball_On_Web.prefab", new string[] { null }), (Items + "Web_Ball_On_Barrel.prefab", new string[] { null }),
            (Items + "Web_Ball_On_Flea.prefab", new string[] { null }),
            ("Assets/Prefabs/BedRoom/Spider_Web.prefab", new[] { "Web_Balls/Web_Ball", "Web_Balls/Web_Ball (1)", "Web_Balls/Web_Ball (2)" })
        };

        [MenuItem(Root + "Put On")]
        public static void PutOn() => Run(true, true);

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
            if (silk) changes += SetMotion(write, log);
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
            if (MeshOf(Models + "Web_Shred.fbx") == null) missing.Add(Models + "Web_Shred.fbx");
            foreach (var name in new[] { "Web_Silk", "Web_Silk_Poison" })
                if (Texture(name) == null) missing.Add(Textures + name + ".png");
            foreach (var path in new[] { OldMaterialPath, PoisonMaterialPath })
                if (AssetDatabase.LoadAssetAtPath<Material>(path) == null) missing.Add(path);
            foreach (var target in Targets)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(target.prefab);
                if (prefab == null) missing.Add(target.prefab);
                else
                    foreach (var part in target.everySac ? new string[0] : target.parts ?? new string[] { null })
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
            var shown = target.everySac
                ? root.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh != null && (f.sharedMesh == mesh || f.sharedMesh == MeshOf(Models + "Web_Sac.fbx"))).Select(f => f.transform)
                : (target.parts ?? new string[] { null }).Select(part => part == null ? root.transform : root.transform.Find(part));
            foreach (var at in shown.ToArray())
            {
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

        // How the silk moves: its settings, the threads' material, the strips, and Silk Cocoon on the occupied ones.
        private static int SetMotion(bool write, List<string> log)
        {
            int changes = 0;
            void Note(string what)
            {
                changes++;
                log.Add(what + (write ? "" : " (would be)"));
            }

            var thread = AssetDatabase.LoadAssetAtPath<Material>(ThreadPath);
            if (thread == null)
            {
                Note("Web Silk Thread: made");
                // Plain and not see-through: a thread ends in a point, and nothing has to be sorted or laid over.
                if (write)
                {
                    thread = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                    thread.SetColor("_BaseColor", Color.white);
                    thread.SetFloat("_Cull", 0f);
                    AssetDatabase.CreateAsset(thread, ThreadPath);
                }
            }
            var set = AssetDatabase.LoadAssetAtPath<Game.Enemies.SpiderSilkSettings>(SettingsPath);
            if (set == null || set.thread == null)
            {
                Note("Resources/Spider Silk: " + (set == null ? "made" : "gets its thread"));
                if (write)
                {
                    if (set == null)
                    {
                        set = ScriptableObject.CreateInstance<Game.Enemies.SpiderSilkSettings>();
                        AssetDatabase.CreateAsset(set, SettingsPath);
                    }
                    set.thread = thread;
                    EditorUtility.SetDirty(set);
                }
            }
            foreach (var (path, material) in new[] { (ShredPrefab, SilkMaterialPath), (PoisonShredPrefab, PoisonMaterialPath) })
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) continue;
                Note(System.IO.Path.GetFileNameWithoutExtension(path) + ": made");
                if (write) MakeShreds(path, AssetDatabase.LoadAssetAtPath<Material>(material));
            }
            foreach (var (path, strips, colour) in new[]
                     {
                         (ShotPrefab, ShredPrefab, new Color(0.58f, 0.64f, 0.82f)), (Bugs + "Bee_Poison_Sting.prefab", PoisonShredPrefab, new Color(0.72f, 0.46f, 0.95f, 0f))
                     })
            {
                var ball = AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<Game.Enemies.WebBall>();
                var shreds = AssetDatabase.LoadAssetAtPath<GameObject>(strips);
                var so = new SerializedObject(ball);
                if (shreds != null && so.FindProperty("shreds").objectReferenceValue == shreds) continue;
                Note(ball.name + ": strips and the threads' colour");
                if (!write) continue;
                so.FindProperty("shreds").objectReferenceValue = shreds;
                so.FindProperty("threadColour").colorValue = colour;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SavePrefabAsset(ball.gameObject);
            }
            foreach (var (path, parts) in Occupied)
            {
                bool Has(GameObject root) => parts.All(p => (p == null ? root.transform : root.transform.Find(p)).GetComponent<Game.Enemies.SilkCocoon>() != null);
                if (Has(AssetDatabase.LoadAssetAtPath<GameObject>(path))) continue;
                Note(System.IO.Path.GetFileNameWithoutExtension(path) + ": Silk Cocoon");
                if (!write) continue;
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    foreach (var part in parts)
                    {
                        var at = part == null ? root.transform : root.transform.Find(part);
                        if (at.GetComponent<Game.Enemies.SilkCocoon>() == null) at.gameObject.AddComponent<Game.Enemies.SilkCocoon>();
                    }
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            return changes;
        }

        // Seven little curls of the band, thrown out, turning over, gone within three quarters of a second.
        private static void MakeShreds(string path, Material material)
        {
            var go = new GameObject(System.IO.Path.GetFileNameWithoutExtension(path));
            try
            {
                var system = go.AddComponent<ParticleSystem>();
                system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = system.main;
                main.duration = 0.8f;
                main.loop = false;
                main.playOnAwake = false;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.75f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.7f, 1.9f);
                main.startSize = new ParticleSystem.MinMaxCurve(1.2f, 2.2f);
                main.startRotation3D = true;
                main.startRotationX = main.startRotationY = main.startRotationZ = new ParticleSystem.MinMaxCurve(-Mathf.PI, Mathf.PI);
                main.gravityModifier = 0.55f;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                main.maxParticles = 7;
                var emission = system.emission;
                emission.rateOverTime = 0f;
                emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 6, 7) });
                var shape = system.shape;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 0.05f;
                var turn = system.rotationOverLifetime;
                turn.enabled = true;
                turn.separateAxes = true;
                turn.x = turn.y = turn.z = new ParticleSystem.MinMaxCurve(-6f, 6f);
                var size = system.sizeOverLifetime;
                size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.7f), new Keyframe(0.2f, 1f), new Keyframe(0.65f, 0.85f), new Keyframe(1f, 0f)));
                var drag = system.limitVelocityOverLifetime;
                drag.enabled = true;
                drag.drag = 1.6f;
                drag.limit = 100f;
                var look = go.GetComponent<ParticleSystemRenderer>();
                look.renderMode = ParticleSystemRenderMode.Mesh;
                look.alignment = ParticleSystemRenderSpace.Local;
                look.mesh = MeshOf(Models + "Web_Shred.fbx");
                look.sharedMaterial = material;
                look.enableGPUInstancing = false;
                look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                look.receiveShadows = false;
                PrefabUtility.SaveAsPrefabAsset(go, path);
            }
            finally { Object.DestroyImmediate(go); }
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
