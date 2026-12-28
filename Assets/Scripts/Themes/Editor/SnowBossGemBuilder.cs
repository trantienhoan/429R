using System.Linq;
using Game.Enemies;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Builds the snowman boss's burning gem (Snow Boss Gem) on his Chest bone, for "33 New Snowman Boss": a gem of light
    /// over the painted one, a soft halo, star glints, dark purple smoke and violet sparks. Everything is in his model's
    /// metres (the object undoes the bone's own scale). At most about 50 small particles, no light, no shadow.
    /// </summary>
    internal static class SnowBossGemBuilder
    {
        internal const string Name = "Snow_Boss_Gem";
        private const string MeshPath = ChristmasThemeSetup.ModelsFolder + "/New_Snowman_Boss_Gem.asset";
        private const string Materials = ChristmasThemeSetup.MaterialsFolder + "/";

        internal static bool Put(SkinnedMeshRenderer body, int chest, Mesh gemPart, Material skin, out Transform root)
        {
            var bone = body.bones[chest];
            root = bone.Find(Name);
            bool fresh = root == null;
            if (fresh)
            {
                root = new GameObject(Name) { layer = body.gameObject.layer }.transform;
                root.SetParent(bone, false);
                root.gameObject.SetActive(false); // Halloween's value (the row records it)
            }
            var bind = body.sharedMesh.bindposes[chest];
            root.localPosition = bind.GetColumn(3);
            root.localRotation = bind.rotation;
            root.localScale = bind.lossyScale;
            // Made anew each time, so a change here is all it takes.
            foreach (var old in root.Cast<Transform>().ToList()) Object.DestroyImmediate(old.gameObject);
            if (!root.TryGetComponent<SnowBossGem>(out var look)) look = root.gameObject.AddComponent<SnowBossGem>();

            var at = gemPart.bounds.center;
            var gem = Child(root, "Gem", at);
            gem.AddComponent<MeshFilter>().sharedMesh = Gem(gemPart);
            look.gem = Renderer(gem.AddComponent<MeshRenderer>(), skin);
            var halo = Child(root, "Halo", at + Vector3.forward * 0.12f);
            halo.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            look.halo = Renderer(halo.AddComponent<MeshRenderer>(), Copy("Snow_Boss_Gem_Halo", "Assets/Data/Effects/Danger Glow.mat", 3010));

            look.smoke = System(root, "Smoke", at, 13f, new Vector2(1.2f, 2f), new Vector2(0.05f, 0.2f), new Vector2(0.2f, 0.34f), 30,
                Copy("Snow_Boss_Gem_Smoke", "Assets/Data/Effects/Danger Smoke.mat", 3000), 0.16f, 0.5f,
                Fade(new Color(0.42f, 0.1f, 0.72f), new Color(0.1f, 0.01f, 0.2f), 0.6f), Curve(0.45f, 1f, 1.5f));
            look.sparks = System(root, "Sparks", at, 9f, new Vector2(0.8f, 1.5f), new Vector2(0.1f, 0.35f), new Vector2(0.025f, 0.055f), 16,
                Copy("Snow_Boss_Gem_Spark", "Assets/Data/Effects/Danger Glow.mat", 3015), 0.16f, 0.6f,
                Fade(new Color(0.95f, 0.6f, 1f), new Color(0.55f, 0.1f, 1f), 1f), Curve(1f, 0.8f, 0f));
            look.glints = System(root, "Glints", at + Vector3.forward * 0.1f, 2.6f, new Vector2(0.35f, 0.6f), Vector2.zero, new Vector2(0.16f, 0.34f), 4,
                Copy("Snow_Boss_Gem_Glint", "Assets/Data/Effects/Fairy Hands/Fairy Light Star.mat", 3020), 0.11f, 0f,
                Fade(Color.white, new Color(0.85f, 0.6f, 1f), 1f), Curve(0f, 1f, 0f));
            var main = look.glints.main;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            EditorUtility.SetDirty(look);
            return true;
        }

        private static GameObject Child(Transform parent, string name, Vector3 at)
        {
            var go = new GameObject(name) { layer = parent.gameObject.layer };
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            return go;
        }

        // A hair bigger than the painted gem, round its own middle.
        private static Mesh Gem(Mesh part)
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
            bool create = mesh == null;
            if (create) mesh = new Mesh();
            mesh.Clear();
            mesh.name = "New_Snowman_Boss_Gem";
            var middle = part.bounds.center;
            mesh.vertices = part.vertices.Select(v => (v - middle) * 1.07f).ToArray();
            mesh.normals = part.normals;
            mesh.uv = part.uv;
            mesh.triangles = part.triangles;
            mesh.RecalculateBounds();
            if (create) AssetDatabase.CreateAsset(mesh, MeshPath);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        // An effect material of the game's, as our own copy (its colour white, so the particles' colours count).
        private static Material Copy(string name, string from, int queue)
        {
            var source = AssetDatabase.LoadAssetAtPath<Material>(from);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(Materials + name + ".mat");
            if (mat == null) AssetDatabase.CreateAsset(mat = new Material(source), Materials + name + ".mat");
            else { mat.shader = source.shader; mat.CopyPropertiesFromMaterial(source); }
            mat.name = name;
            mat.SetColor("_BaseColor", Color.white);
            mat.renderQueue = queue;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static T Renderer<T>(T r, Material mat) where T : Renderer
        {
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            return r;
        }

        private static Gradient Fade(Color from, Color to, float alpha)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(from, 0f), new GradientColorKey(to, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(alpha, 0.2f), new GradientAlphaKey(alpha * 0.7f, 0.6f), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        private static AnimationCurve Curve(float start, float middle, float end) => new(new Keyframe(0f, start), new Keyframe(0.5f, middle), new Keyframe(1f, end));

        private static ParticleSystem System(Transform root, string name, Vector3 at, float rate, Vector2 life, Vector2 speed, Vector2 size, int most,
            Material mat, float spread, float rise, Gradient colour, AnimationCurve sizes)
        {
            var system = Child(root, name, at).AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life.x, life.y);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
            main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.maxParticles = most;
            var emission = system.emission;
            emission.rateOverTime = rate;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = spread;
            if (rise > 0f)
            {
                var velocity = system.velocityOverLifetime;
                velocity.enabled = true;
                velocity.space = ParticleSystemSimulationSpace.World;
                velocity.x = new ParticleSystem.MinMaxCurve(-0.08f, 0.08f);
                velocity.y = new ParticleSystem.MinMaxCurve(rise * 0.5f, rise);
                velocity.z = new ParticleSystem.MinMaxCurve(-0.08f, 0.08f);
                var turn = system.rotationOverLifetime;
                turn.enabled = true;
                turn.z = new ParticleSystem.MinMaxCurve(-0.8f, 0.8f);
            }
            var over = system.colorOverLifetime;
            over.enabled = true;
            over.color = colour;
            var grow = system.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1f, sizes);
            Renderer(system.GetComponent<ParticleSystemRenderer>(), mat);
            return system;
        }
    }
}
