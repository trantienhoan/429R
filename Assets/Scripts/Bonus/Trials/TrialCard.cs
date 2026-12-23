using System;
using UnityEngine;

namespace Game.Bonus
{
    /// <summary>
    /// A flat glowing picture that turns to the player's eyes (the skull's rim, a mallet's empty post, a runner's pick-up;
    /// docs/429-Special-Stages.md, 2026-12-22): one see-through quad, no shadow, no collider, drawn only while Shown. It
    /// goes with what it was put on.
    /// </summary>
    public class TrialCard : MonoBehaviour
    {
        /// <summary>Asked every frame; null: always.</summary>
        public Func<bool> Shown { get; set; }

        /// <summary>Its size in metres, and how much of it comes and goes with Beat (times a second).</summary>
        public float Size { get; set; } = 0.3f;
        public float Pulse { get; set; }
        public float Beat { get; set; } = 1.5f;

        /// <summary>This much nearer to the eyes than its place, in metres (below 0: behind it).</summary>
        public float Nearer { get; set; }

        private MeshRenderer look;
        private MaterialPropertyBlock block;
        private Color colour;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");

        public bool Visible => look != null && look.enabled;

        /// <summary>Makes one at 'at' under 'parent' (null material: none).</summary>
        public static TrialCard Make(string name, Transform parent, Vector3 at, Material material, Color colour, float size, Texture picture = null)
        {
            if (material == null) return null;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            go.AddComponent<MeshFilter>().sharedMesh = SpitTell.Quad;
            var card = go.AddComponent<TrialCard>();
            card.look = go.AddComponent<MeshRenderer>();
            card.look.sharedMaterial = material;
            card.look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            card.look.receiveShadows = false;
            card.look.enabled = false;
            card.block = new MaterialPropertyBlock();
            if (picture != null) card.block.SetTexture(BaseMap, picture);
            card.Size = size;
            card.place = go.transform.localPosition;
            card.Paint(colour);
            return card;
        }

        private Vector3 place;

        /// <summary>Its place under its parent.</summary>
        public Vector3 Place { get => place; set => place = value; }

        public void Paint(Color to)
        {
            colour = to;
            block.SetColor(BaseColor, colour);
            look.SetPropertyBlock(block);
        }

        private void LateUpdate()
        {
            bool show = Shown == null || Shown();
            if (look.enabled != show) look.enabled = show;
            if (!show) return;
            var eyes = Camera.main;
            if (eyes == null) return;
            var parent = transform.parent;
            var at = parent != null ? parent.TransformPoint(place) : place;
            var toEyes = eyes.transform.position - at;
            if (toEyes.sqrMagnitude < 0.0001f) return;
            transform.SetPositionAndRotation(at + toEyes.normalized * Nearer, Quaternion.LookRotation(-toEyes));
            float size = Size * (1f + Pulse * Mathf.Sin(Time.time * Beat * Mathf.PI * 2f));
            float scale = parent != null ? Mathf.Max(0.001f, parent.lossyScale.y) : 1f;
            transform.localScale = Vector3.one * (size / scale);
        }
    }

    /// <summary>One sound at a place, at its own pitch, now or a moment later.</summary>
    public static class TrialSound
    {
        public static void Play(AudioClip clip, Vector3 at, float volume, float pitch = 1f, float later = 0f, float near = 3f)
        {
            if (clip == null || volume <= 0f) return;
            var go = new GameObject("Trial Sound");
            go.transform.position = at;
            var source = go.AddComponent<AudioSource>();
            source.clip = clip;
            source.pitch = pitch;
            source.volume = volume;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = near;
            source.maxDistance = 35f;
            source.PlayDelayed(later);
            UnityEngine.Object.Destroy(go, later + clip.length / Mathf.Max(0.1f, pitch) + 0.1f);
        }
    }
}
