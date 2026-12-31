using System.Collections.Generic;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// A cocoon with spiders in it: now and then something stirs inside (Spider Silk). One cocoon at a time, near the player
    /// and in sight. Only its picture moves: while it stirs, one stand-in (the same for all cocoons) is drawn instead of
    /// it, so its collider, its body, its FSMs and what is lying on it stay as still as before.
    /// Goes next to the cocoon's Mesh Renderer.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class SilkCocoon : MonoBehaviour
    {
        private static readonly List<SilkCocoon> all = new();
        private static Stirrer stirrer;

        private MeshRenderer look;
        private MeshFilter model;

        /// <summary>The one that stirs now, or null, and how often one has (Play tests).</summary>
        public static SilkCocoon Now => stirrer != null ? stirrer.now : null;
        public static int Stirs { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            all.Clear();
            stirrer = null;
            Stirs = 0;
        }

        private void Awake()
        {
            look = GetComponent<MeshRenderer>();
            model = GetComponent<MeshFilter>();
        }

        private void OnEnable()
        {
            all.Add(this);
            if (stirrer == null) stirrer = new GameObject("Silk Stirrer").AddComponent<Stirrer>();
        }

        private void OnDisable()
        {
            all.Remove(this);
            if (stirrer != null && stirrer.now == this) stirrer.Rest();
        }

        private sealed class Stirrer : MonoBehaviour
        {
            public SilkCocoon now;
            private MeshFilter model;
            private MeshRenderer look;
            private MaterialPropertyBlock block;
            private float startedAt, next;
            private Vector3 axis;

            private void Awake()
            {
                model = gameObject.AddComponent<MeshFilter>();
                look = gameObject.AddComponent<MeshRenderer>();
                look.enabled = false;
                block = new MaterialPropertyBlock();
                next = Time.time + 2f;
            }

            public void Rest()
            {
                if (now != null && now.look != null) now.look.forceRenderingOff = false;
                now = null;
                look.enabled = false;
            }

            private void LateUpdate()
            {
                var set = SpiderSilkSettings.Instance;
                if (now != null)
                {
                    float t = set != null && set.wiggles ? (Time.time - startedAt) / Mathf.Max(0.1f, set.seconds) : 1f;
                    if (t >= 1f || !now.look.enabled) Rest();
                    else Show(set, t);
                    return;
                }
                if (set == null || !set.wiggles || Time.time < next) return;
                next = Time.time + Random.Range(set.every.x, set.every.y);
                Pick(set);
            }

            private void Pick(SpiderSilkSettings set)
            {
                var eyes = Camera.main;
                if (eyes == null) return;
                int fit = 0;
                foreach (var one in all)
                {
                    if (one.look == null || !one.look.enabled || !one.look.isVisible) continue;
                    if ((one.transform.position - eyes.transform.position).sqrMagnitude > set.near * set.near) continue;
                    // Any of them, each as likely.
                    if (Random.Range(0, ++fit) == 0) now = one;
                }
                if (now == null) return;
                startedAt = Time.time;
                axis = Quaternion.AngleAxis(Random.value * 360f, Vector3.up) * Vector3.right;
                model.sharedMesh = now.model.sharedMesh;
                look.shadowCastingMode = now.look.shadowCastingMode;
                look.receiveShadows = now.look.receiveShadows;
                look.renderingLayerMask = now.look.renderingLayerMask;
                gameObject.layer = now.gameObject.layer;
                now.look.forceRenderingOff = true;
                look.enabled = true;
                Stirs++;
                Show(set, 0f);
            }

            // Two pushes from inside, the second one smaller, about its own middle.
            private void Show(SpiderSilkSettings set, float t)
            {
                var from = now.transform;
                // (A red blink of a hit shows on the stand-in too.)
                look.sharedMaterial = now.look.sharedMaterial;
                now.look.GetPropertyBlock(block);
                look.SetPropertyBlock(block);
                float push = Mathf.Sin(t * Mathf.PI * 6f) * (1f - t) * (1f - t);
                var turn = Quaternion.AngleAxis(push * set.degrees, axis);
                var size = from.lossyScale;
                float wide = 1f + push * set.squash;
                var scale = new Vector3(size.x * wide, size.y / wide, size.z * wide);
                var middle = model.sharedMesh.bounds.center;
                var home = from.TransformPoint(middle);
                var rotation = turn * from.rotation;
                transform.localScale = scale;
                transform.SetPositionAndRotation(home - rotation * Vector3.Scale(scale, middle), rotation);
            }
        }
    }
}
