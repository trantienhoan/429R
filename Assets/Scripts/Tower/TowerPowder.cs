using Game.Adventure;
using UnityEngine;

namespace Game.Tower
{
    /// <summary>
    /// White snow dust (at Halloween: earth) for the Last Tower: the field's own 3D smoke balls in the ground's colour, never grey.
    /// One system for all of it, so any number of puffs is one draw.
    /// </summary>
    public class TowerPowder : MonoBehaviour
    {
        private ParticleSystem dust;
        private Color one, two;

        public static TowerPowder Make(Transform place, WinterField field, bool dark)
        {
            var go = new GameObject("Powder");
            go.transform.SetParent(place, false);
            var p = go.AddComponent<TowerPowder>();
            p.one = dark ? new Color(0.42f, 0.3f, 0.2f) : new Color(1f, 1f, 1f);
            p.two = dark ? new Color(0.3f, 0.21f, 0.2f) : new Color(0.84f, 0.91f, 1f);
            ParticleSystemRenderer look = null;
            if (field.Set.puff != null)
                foreach (var r in field.Set.puff.GetComponentsInChildren<ParticleSystemRenderer>(true))
                    if (r.renderMode == ParticleSystemRenderMode.Mesh && r.mesh != null) look = r;
            if (look != null) p.Fill(look);
            return p;
        }

        private void Fill(ParticleSystemRenderer look)
        {
            dust = gameObject.AddComponent<ParticleSystem>();
            dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = dust.main;
            main.playOnAwake = false;
            main.loop = false;
            main.maxParticles = 140;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.12f;
            main.startSpeed = 0f;
            var emission = dust.emission;
            emission.enabled = false;
            var shape = dust.shape;
            shape.enabled = false;
            var slows = dust.limitVelocityOverLifetime;
            slows.enabled = true;
            slows.limit = 0.35f;
            slows.dampen = 0.14f;
            var size = dust.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.45f), new Keyframe(0.35f, 1f), new Keyframe(1f, 1.15f)));
            var fades = dust.colorOverLifetime;
            fades.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.45f), new GradientAlphaKey(0f, 1f) });
            fades.color = g;
            var r = GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.mesh = look.mesh;
            r.sharedMaterial = look.sharedMaterial;
            r.alignment = look.alignment;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        /// <summary>So many balls of it from here (the world), so big, on their way like this and this far apart from it (metres a second).</summary>
        public void Blow(Vector3 at, Vector3 way, float spread, int count, float size, float seconds = 0.7f)
        {
            if (dust == null) return;
            var emit = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (int i = 0; i < count; i++)
            {
                var off = Random.insideUnitSphere;
                emit.position = at + off * (size * 0.5f);
                emit.velocity = way + off * spread;
                emit.startSize = size * Random.Range(0.6f, 1.15f);
                emit.startLifetime = seconds * Random.Range(0.75f, 1.2f);
                emit.startColor = Color.Lerp(one, two, Random.value);
                dust.Emit(emit, 1);
            }
        }
    }
}
