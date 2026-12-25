using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Enemies
{
    /// <summary>
    /// The slimes' drawn faces, in the order of their picture (Slimes_Paint.png: 4 across, from the top left). Special is a
    /// flying slime straining, and a giant's eyes alone while its real mouth is open.
    /// </summary>
    public enum SlimeFeeling { Calm, Attack, Alert, Hurt, Laugh, Dizzy, Special, Blink }

    /// <summary>
    /// Changes a new slime's drawn face with what it's doing (user, 2026-12-25: "faces that can swap to show its status").
    /// The new models (Christmas Setup > 35 New Slimes) have one face patch whose second UVs say how far the next drawing
    /// is; the slimes' shader (429/Slime Lit, Face) picks the drawing, so it's still one mesh and one material. The crown is
    /// in the giant's mesh too, and only shows on the big ones (Crown). Only looks: it never touches how a slime acts. Whoever
    /// moves a slime makes one (Of) and tells it the mood every frame (Tick); an old model has no face: Of gives null.
    /// </summary>
    public sealed class SlimeFace
    {
        // A face stays at least this long, so it doesn't flicker (a hurt one comes at once); it blinks now and then.
        private const float Shortest = 0.15f, BlinkSeconds = 0.13f;
        private static readonly Vector2 BlinkEvery = new(2f, 5f);
        private static readonly int FaceId = Shader.PropertyToID("_Face"), CrownId = Shader.PropertyToID("_Crown");
        private static MaterialPropertyBlock scratch;

        private readonly List<Renderer> parts;
        private bool crown;
        private SlimeFeeling held;
        private float heldUntil, shownAt = -1f, nextBlink, blinkUntil;

        private SlimeFace(List<Renderer> parts, bool crown)
        {
            this.parts = parts;
            this.crown = crown;
            nextBlink = Time.time + Random.Range(BlinkEvery.x, BlinkEvery.y);
            Apply();
        }

        /// <summary>The face it shows now.</summary>
        public SlimeFeeling Shown { get; private set; } = SlimeFeeling.Calm;

        /// <summary>The gold crown (the real giants).</summary>
        public bool Crown
        {
            get => crown;
            set
            {
                if (crown == value) return;
                crown = value;
                Apply();
            }
        }

        /// <summary>The face of the slime under this object, or null when its model has none (the old ones).</summary>
        public static SlimeFace Of(Component slime, bool crown = false)
        {
            if (slime == null) return null;
            List<Renderer> found = null;
            foreach (var r in slime.GetComponentsInChildren<MeshRenderer>(true))
                if (HasFace(r) && r.sharedMaterial != null && r.sharedMaterial.HasProperty(FaceId)) (found ??= new List<Renderer>()).Add(r);
            return found == null ? null : new SlimeFace(found, crown);
        }

        /// <summary>True for a part of the new slimes (its mesh has the second UVs).</summary>
        public static bool HasFace(Renderer r) =>
            r != null && r.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null && filter.sharedMesh.HasVertexAttribute(VertexAttribute.TexCoord1);

        /// <summary>The face a renderer shows now, kept in another property block about to be put on it (Hit Blink's old one).</summary>
        public static void Keep(Renderer r, MaterialPropertyBlock onto)
        {
            scratch ??= new MaterialPropertyBlock();
            r.GetPropertyBlock(scratch);
            if (!scratch.HasFloat(FaceId)) return;
            onto.SetFloat(FaceId, scratch.GetFloat(FaceId));
            onto.SetFloat(CrownId, scratch.GetFloat(CrownId));
        }

        /// <summary>Shows this face for some seconds, whatever its mood is (a hit, a laugh).</summary>
        public void Hold(SlimeFeeling mood, float seconds)
        {
            held = mood;
            heldUntil = Time.time + seconds;
        }

        /// <summary>Every frame: its mood now.</summary>
        public void Tick(SlimeFeeling mood)
        {
            float now = Time.time;
            if (now < heldUntil) mood = held;
            if (mood == SlimeFeeling.Calm)
            {
                if (now >= nextBlink)
                {
                    blinkUntil = now + BlinkSeconds;
                    nextBlink = now + Random.Range(BlinkEvery.x, BlinkEvery.y);
                }
                if (now < blinkUntil) mood = SlimeFeeling.Blink;
            }
            if (mood == Shown) return;
            bool quick = mood == SlimeFeeling.Hurt || mood == SlimeFeeling.Blink || Shown == SlimeFeeling.Blink;
            if (!quick && now < shownAt + Shortest) return;
            Show(mood);
        }

        /// <summary>Shows this face now.</summary>
        public void Show(SlimeFeeling mood)
        {
            Shown = mood;
            shownAt = Time.time;
            Apply();
        }

        private void Apply()
        {
            scratch ??= new MaterialPropertyBlock();
            foreach (var r in parts)
            {
                if (r == null) continue;
                r.GetPropertyBlock(scratch);
                scratch.SetFloat(FaceId, (int)Shown);
                scratch.SetFloat(CrownId, crown ? 1f : 0f);
                r.SetPropertyBlock(scratch);
            }
        }
    }
}
