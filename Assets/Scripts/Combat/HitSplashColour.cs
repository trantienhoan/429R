using System.Collections.Generic;
using Game.Enemies;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// The colour an enemy splashes when a hit hurts it (Hit Settings' Hit Splash; user 2026-12-03). Put this on an enemy
    /// only to choose its colour by hand. Without it the colour is worked out from what the enemy is, with Hit Settings'
    /// colours:
    /// - a slime (a flying paint slime, or anything wearing a *Slime* material): its own colour, made bright; a rainbow
    ///   slime a new colour every hit (Slimes Own Colour off: Slime Splash);
    /// - a ghost balloon: Ghost Splash;
    /// - a bug (a spider, cockroach, bee or flea brain): Bug Splash;
    /// - anything else (the pumpkins): Pumpkin Splash; Snow Splash on Christmas, when they are snowballs.
    /// </summary>
    [DisallowMultipleComponent]
    public class HitSplashColour : MonoBehaviour
    {
        [Tooltip("The colour this enemy splashes when it's hit.")]
        [SerializeField] private Color colour = new(1f, 0.52f, 0.02f, 1f);

        public Color Colour => colour;

        // Worked-out colours, per enemy (alpha below 0 = a rainbow slime).
        private static readonly Dictionary<int, Color> known = new();
        private const int MaxKnown = 512;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => known.Clear();

        /// <summary>The colour Enemy splashes (nothing given: Pumpkin Splash).</summary>
        public static Color Of(Component enemy, HitSettings settings)
        {
            if (settings == null) settings = HitSettings.Shared;
            if (enemy == null) return settings.PlainSplash;
            var own = enemy.GetComponentInParent<HitSplashColour>();
            if (own != null) return own.colour;
            // A flying paint slime is dressed in its paint when it's made (and may be dressed again): asked every hit.
            var paint = enemy.GetComponentInChildren<FlyingSlime>();
            if (paint != null && settings.SlimesOwnColour) return paint.Rainbow ? RainbowColour() : Bright(paint.Colour);

            int id = enemy.GetInstanceID();
            if (!known.TryGetValue(id, out var found))
            {
                found = WorkOut(enemy, settings);
                if (known.Count >= MaxKnown) known.Clear();
                known[id] = found;
            }
            return found.a < 0f ? RainbowColour() : found;
        }

        /// <summary>The enemy's middle, which a splash flies out from: its body's middle, else its Rigidbody's.</summary>
        public static Vector3 MiddleOf(Component enemy)
        {
            if (enemy is EnemyHitDamage hits) return hits.BodyCenter;
            var body = enemy.GetComponentInParent<Rigidbody>();
            return body != null ? body.worldCenterOfMass : enemy.transform.position;
        }

        private static Color WorkOut(Component enemy, HitSettings settings)
        {
            foreach (var r in enemy.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer) continue;
                var material = r.sharedMaterial;
                if (material == null || !IsSlime(material)) continue;
                if (!settings.SlimesOwnColour) return settings.SlimeSplash;
                if (material.name.Contains("Rainbow")) return new Color(1f, 1f, 1f, -1f);
                return Bright(BaseColour(material));
            }
            if (enemy.GetComponentInParent<GhostBalloon>() != null) return settings.GhostSplash;
            if (enemy.GetComponentInParent<SpiderBrain>() != null) return settings.BugSplash;
            return settings.PlainSplash;
        }

        private static bool IsSlime(Material material) =>
            material.name.Contains("Slime") || (material.shader != null && material.shader.name.Contains("Slime"));

        private static Color BaseColour(Material material)
        {
            if (material.HasProperty("_BaseColor")) return material.GetColor("_BaseColor");
            if (material.HasProperty("_Color")) return material.color;
            return Color.white;
        }

        // The same colour at full brightness (its brightest part at 1), so a dark slime still splashes clearly.
        private static Color Bright(Color c)
        {
            float top = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
            return top > 0.01f ? new Color(c.r / top, c.g / top, c.b / top, 1f) : Color.white;
        }

        private static Color RainbowColour() => Color.HSVToRGB(Random.value, 0.75f, 1f);
    }
}
