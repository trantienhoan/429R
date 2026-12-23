using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Object = UnityEngine.Object;

namespace Game.Dreamland.EditorTools
{
    /// <summary>What the Dreamland builders share: assets, models without their gameplay, toys, touch spots, sounds.</summary>
    public static class DreamKit
    {
        public const string Root = "Assets/Dreamland";
        public const string Resource = "Assets/Resources/Dreamland";
        public const string M = "Assets/Models/";
        public const string P = "Assets/Prefabs/";

        /// <summary>True = toy prefabs, materials and stations are made anew; false = what's there is kept as it is.</summary>
        public static bool Fresh;
        public static readonly List<string> Missing = new();

        // ------------------------------------------------------------------------------------------------ assets

        public static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string up = Path.GetDirectoryName(path).Replace('\\', '/');
            Folder(up);
            AssetDatabase.CreateFolder(up, Path.GetFileName(path));
        }

        public static T Load<T>(string path) where T : Object
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a == null && !Missing.Contains(path)) Missing.Add(path);
            return a;
        }

        public static AudioClip Sfx(string name) => Load<AudioClip>("Assets/Audio/SFX/" + name + (name.Contains('.') ? "" : ".wav"));
        public static AudioClip[] Clips(params string[] names) => names.Select(Sfx).Where(c => c != null).ToArray();
        /// <summary>One of the stand-in sounds made for Dreamland (Assets/Dreamland/Sounds).</summary>
        public static AudioClip Own(string name) => Load<AudioClip>($"{Root}/Sounds/{name}.wav");

        public static Material Palette => Load<Material>("Assets/Materials/Bowling/SlimeBowl_Palette.mat");

        public static Mesh Save(string name, DreamMesh shape)
        {
            string path = $"{Root}/Meshes/{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool made = mesh == null;
            if (made) mesh = new Mesh { name = name };
            shape.Make(mesh);
            if (made) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        /// <summary>A material of Dreamland's own. One that exists keeps its numbers (tune it freely) unless it's all made anew.</summary>
        public static Material Mat(string name, string shader, Action<Material> set)
        {
            string path = $"{Root}/Materials/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            var s = Shader.Find(shader);
            if (s == null) { Missing.Add("shader " + shader); return mat; }
            bool made = mat == null;
            if (made) mat = new Material(s) { name = name };
            if (made || Fresh)
            {
                mat.shader = s;
                set?.Invoke(mat);
            }
            if (made) AssetDatabase.CreateAsset(mat, path);
            else EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>See-through or glowing, no fog: for particles, glows, lines.</summary>
        public static Material Glow(string name, Color colour, Texture tex = null, bool add = true, bool vertexColour = true) =>
            Mat(name, "429/Particles/Unlit No Fog", m =>
            {
                m.SetColor("_BaseColor", colour);
                if (tex != null) m.SetTexture("_BaseMap", tex);
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", add ? 2f : 0f);
                m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)(add ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
                m.SetFloat("_SrcBlendAlpha", 1f);
                m.SetFloat("_DstBlendAlpha", (float)(add ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
                m.SetFloat("_ZWrite", 0f);
                m.SetFloat("_Cull", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = 3000;
                m.SetOverrideTag("RenderType", "Transparent");
            });

        public static Texture SoftDot()
        {
            string path = $"{Root}/Materials/Dream_Soft_Dot.png";
            if (!File.Exists(path))
            {
                const int n = 64;
                var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float d = new Vector2(x - n / 2f + 0.5f, y - n / 2f + 0.5f).magnitude / (n / 2f);
                        float a = Mathf.Clamp01(1f - d);
                        t.SetPixel(x, y, new Color(1f, 1f, 1f, a * a * (3f - 2f * a)));
                    }
                File.WriteAllBytes(path, t.EncodeToPNG());
                Object.DestroyImmediate(t);
                AssetDatabase.ImportAsset(path);
                if (AssetImporter.GetAtPath(path) is TextureImporter ti)
                {
                    ti.alphaIsTransparency = true;
                    ti.wrapMode = TextureWrapMode.Clamp;
                    ti.SaveAndReimport();
                }
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ------------------------------------------------------------------------------------------------ objects

        public static GameObject Child(Transform parent, string name, Vector3 at = default, Vector3 euler = default)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localEulerAngles = euler;
            return go;
        }

        public static GameObject Shape(Transform parent, string name, Mesh mesh, Vector3 at = default, Vector3 euler = default, Material mat = null)
        {
            var go = Child(parent, name, at, euler);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat != null ? mat : Palette;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        /// <summary>A model as it is, only its look: scaled so its longest side (or its height) is Size.</summary>
        public static GameObject Model(Transform parent, string name, string path, float size, Vector3 at = default, Vector3 euler = default, bool byHeight = false, Material mat = null)
        {
            var asset = Load<GameObject>(path);
            if (asset == null) return Child(parent, name, at, euler);
            var holder = Child(parent, name, at, euler);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, holder.transform);
            go.transform.localPosition = Vector3.zero;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                if (mat != null) r.sharedMaterials = Enumerable.Repeat(mat, r.sharedMaterials.Length).ToArray();
            }
            var b = Bounds(holder);
            float now = byHeight ? b.size.y : Mathf.Max(b.size.x, b.size.y, b.size.z);
            if (now > 0.0001f && size > 0f) go.transform.localScale *= size / now;
            return holder;
        }

        /// <summary>The bounds of its looks, in its own space.</summary>
        public static Bounds Bounds(GameObject go)
        {
            var parent = go.transform.parent;
            var at = go.transform.localPosition;
            var turn = go.transform.localRotation;
            var scale = go.transform.localScale;
            go.transform.SetParent(null, false);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            go.transform.localScale = Vector3.one;
            var b = new Bounds();
            bool any = false;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer or LineRenderer or TrailRenderer) continue;
                if (!any) b = r.bounds;
                else b.Encapsulate(r.bounds);
                any = true;
            }
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localRotation = turn;
            go.transform.localScale = scale;
            return b;
        }

        /// <summary>Moves the look inside its holder so its middle (or its foot) is at the holder's origin.</summary>
        public static GameObject Centre(GameObject holder, bool foot)
        {
            var b = Bounds(holder);
            var off = foot ? new Vector3(b.center.x, b.min.y, b.center.z) : b.center;
            foreach (Transform t in holder.transform) t.localPosition -= off;
            return holder;
        }

        public static BoxCollider Box(GameObject go, float shrink = 1f)
        {
            var b = Bounds(go);
            var c = go.AddComponent<BoxCollider>();
            c.center = b.center;
            c.size = b.size * shrink;
            return c;
        }

        // ------------------------------------------------------------------------------------------------ toys

        /// <summary>
        /// A loose toy prefab: Look builds it under the root. A body, a grab like the game's own candies' (velocity tracking, held
        /// where it's grabbed), Dream Toy, no throw help. No tag, no FSM, no damage, on the Default layer.
        /// </summary>
        public static GameObject Toy(string name, Action<GameObject> look, float mass, string[] knocks = null, bool round = false, Action<GameObject> more = null)
        {
            string path = $"{Root}/Prefabs/{name}.prefab";
            var was = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (was != null && !Fresh) return was;
            var go = new GameObject(name);
            try
            {
                look(go);
                if (go.GetComponentInChildren<Collider>() == null)
                {
                    var b = Bounds(go);
                    if (round)
                    {
                        var s = go.AddComponent<SphereCollider>();
                        s.center = b.center;
                        s.radius = (b.size.x + b.size.y + b.size.z) / 6f;
                    }
                    else Box(go, 0.94f);
                }
                MakeToy(go, mass, knocks);
                more?.Invoke(go);
                return PrefabUtility.SaveAsPrefabAsset(go, path);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        public static DreamToy MakeToy(GameObject go, float mass, string[] knocks = null)
        {
            var body = go.AddComponent<Rigidbody>();
            body.mass = mass;
            body.linearDamping = 0.1f;
            body.angularDamping = 1.2f;   // (nothing rolls on for ever)
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var grab = go.AddComponent<XRGrabInteractable>();
            grab.movementType = XRBaseInteractable.MovementType.VelocityTracking;
            grab.useDynamicAttach = true;
            grab.matchAttachPosition = true;
            grab.matchAttachRotation = true;
            grab.snapToColliderVolume = true;
            grab.attachEaseInTime = 0.15f;
            grab.throwOnDetach = true;
            grab.throwVelocityScale = 1.3f;
            grab.farAttachMode = UnityEngine.XR.Interaction.Toolkit.Attachment.InteractableFarAttachMode.Near;
            go.AddComponent<Game.Combat.NoThrowAssist>();
            var toy = go.AddComponent<DreamToy>();
            if (knocks != null) toy.knocks = Clips(knocks);
            return toy;
        }

        /// <summary>Held at one fixed point, turned like the game's own weapon of that kind.</summary>
        public static void HeldAt(GameObject go, Vector3 at, Quaternion turn)
        {
            var hold = Child(go.transform, "Attach", at).transform;
            hold.localRotation = turn;
            var grab = go.GetComponent<XRGrabInteractable>();
            grab.useDynamicAttach = false;
            grab.attachTransform = hold;
        }

        /// <summary>The material of a gameplay prefab's look (its model file has none).</summary>
        public static Material LookOf(string prefab)
        {
            var go = Load<GameObject>(prefab);
            var r = go != null ? go.GetComponentsInChildren<Renderer>(true).FirstOrDefault(x => x is MeshRenderer or SkinnedMeshRenderer) : null;
            return r != null ? r.sharedMaterial : null;
        }

        // The hands' rays pass triggers by: a solid ball then, that touches nothing.
        private static SphereCollider Pick(GameObject go, float radius)
        {
            var c = go.AddComponent<SphereCollider>();
            c.excludeLayers = ~0;
            c.radius = radius / Mathf.Max(0.0001f, go.transform.lossyScale.x);
            var i = go.AddComponent<XRSimpleInteractable>();
            i.colliders.Add(c);
            return c;
        }

        /// <summary>A part a hand takes hold of (Dream Handle).</summary>
        public static DreamHandle Handle(GameObject go, float radius)
        {
            Pick(go, radius);
            return go.AddComponent<DreamHandle>();
        }

        /// <summary>Touched by a hand or picked with the ray.</summary>
        public static DreamTouch Touch(GameObject go, float reach, float pointRadius, params string[] sounds)
        {
            Pick(go, pointRadius);
            var t = go.AddComponent<DreamTouch>();
            t.reach = reach;
            t.sounds = Clips(sounds);
            return t;
        }

        public static Transform Place(Transform parent, string name, Vector3 at, Vector3 euler = default) => Child(parent, name, at, euler).transform;

        public static Light Lamp(Transform parent, string name, Vector3 at, Color colour, float power, float range)
        {
            var l = Child(parent, name, at).AddComponent<Light>();
            l.type = LightType.Point;
            l.color = colour;
            l.intensity = power;
            l.range = range;
            l.shadows = LightShadows.None;
            return l;
        }

        public static void Solid(GameObject go, int layer = 21)
        {
            foreach (var f in go.GetComponentsInChildren<MeshFilter>())
            {
                if (f.TryGetComponent<Collider>(out _)) continue;
                var c = f.gameObject.AddComponent<MeshCollider>();
                c.sharedMesh = f.sharedMesh;
                f.gameObject.layer = layer;
            }
        }

        public static void Layer(GameObject go, int layer)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
        }
    }
}
