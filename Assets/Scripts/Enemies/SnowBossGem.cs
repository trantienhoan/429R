using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// The snowman boss's purple gem (user, 2026-12-25: "make the purple gem shines, give it some purple evil aura"): it
    /// glows and beats like a heart, glints, and dark purple smoke with violet sparks pours off it. It flares up for every
    /// attack and roar (a warning, too), burns harder in his last form, and goes out as he dies. Out of sight while only
    /// his head is up: his chest is under the floor then. Only a look: nothing here can be hit.
    /// On his Chest bone (Snow_Boss_Gem, off on Halloween), put there by Tools > 429 Game > Theme > Christmas Setup >
    /// 33 New Snowman Boss.
    /// </summary>
    [DefaultExecutionOrder(1100)] // after Snow Boss Face
    [DisallowMultipleComponent]
    public class SnowBossGem : MonoBehaviour
    {
        [Tooltip("The gem itself, a little over the one on his model.")]
        public Renderer gem;
        [Tooltip("The soft light round it: a quad that turns to the eyes.")]
        public Renderer halo;
        [Tooltip("Star glints on it, the smoke off it, and the sparks in that smoke.")]
        public ParticleSystem glints, smoke, sparks;
        [ColorUsage(false, true)] public Color shine = new(1.5f, 0.35f, 2.6f);
        public Color light = new(0.62f, 0.16f, 1f);
        [Tooltip("The halo's width (his model's metres).")]
        [Min(0f)] public float haloSize = 1.6f;
        [Tooltip("Beats a second at rest, and when it flares.")]
        public Vector2 beat = new(0.7f, 2.2f);

        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor"), BaseId = Shader.PropertyToID("_BaseColor");
        private MaterialPropertyBlock block;
        private SnowBossFace face;
        private PumpkinBossBrain brain;
        private Transform feet;
        private float power, phase, glintRate, smokeRate, sparkRate;
        private bool showing = true;

        /// <summary>How strongly it burns (0: out, 1: a flare; more in his last form). For tests.</summary>
        public float Power => power;

        private void Awake()
        {
            block = new MaterialPropertyBlock();
            brain = GetComponentInParent<PumpkinBossBrain>(true);
            var top = GetComponentInParent<Animator>(true);
            if (top != null) face = top.GetComponentInChildren<SnowBossFace>(true);
            feet = top != null ? top.transform : transform.root;
            glintRate = Rate(glints);
            smokeRate = Rate(smoke);
            sparkRate = Rate(sparks);
        }

        private void OnEnable()
        {
            power = 0f;
            phase = 0f;
        }

        private void LateUpdate()
        {
            bool head = brain != null && brain.IsHead, dying = brain != null && brain.IsDying;
            float want = 0.45f;
            if (face != null && face.Shown is SnowBossFace.Mood.Attack or SnowBossFace.Mood.Roar or SnowBossFace.Mood.Spew) want = 1f;
            if (brain != null && brain.IsFurious) want += 0.35f;
            if (head || dying) want = 0f;
            power = Mathf.MoveTowards(power, want, Time.deltaTime * (want > power ? 3f : 1.2f));
            Show(!head);

            phase += Time.deltaTime * Mathf.Lerp(beat.x, beat.y, power);
            // A heart's beat: a strong one, a weaker one right after, a rest.
            float t = phase % 1f, thump = Bump(t, 0.12f) + 0.55f * Bump(t, 0.36f);
            float glow = power * (0.6f + 0.6f * thump);
            if (gem != null)
            {
                block.Clear();
                block.SetColor(EmissionId, shine * (0.12f + glow));
                gem.SetPropertyBlock(block);
            }
            if (halo != null && halo.enabled)
            {
                var eyes = Camera.main;
                if (eyes != null) halo.transform.rotation = Quaternion.LookRotation(halo.transform.position - eyes.transform.position, Vector3.up);
                float width = haloSize * (0.75f + 0.35f * power + 0.18f * thump * power);
                // Never down into the floor: the floor would cut it off with a hard line.
                float room = (halo.transform.position.y - feet.position.y) / Mathf.Max(0.01f, Mathf.Abs(halo.transform.parent.lossyScale.y));
                halo.transform.localScale = Vector3.one * Mathf.Clamp(width, 0.2f, Mathf.Max(0.2f, 1.6f * room));
                block.Clear();
                block.SetColor(BaseId, new Color(light.r, light.g, light.b, Mathf.Clamp01(1.1f * glow)));
                halo.SetPropertyBlock(block);
            }
            Rate(glints, glintRate * power);
            Rate(smoke, smokeRate * power);
            Rate(sparks, sparkRate * power);
        }

        private static float Bump(float t, float at)
        {
            float d = Mathf.Abs(t - at) / 0.12f;
            return d >= 1f ? 0f : (1f - d) * (1f - d) * (1f + 2f * d);
        }

        private void Show(bool on)
        {
            if (on == showing) return;
            showing = on;
            if (gem != null) gem.enabled = on;
            if (halo != null) halo.enabled = on;
        }

        private static float Rate(ParticleSystem system) => system != null ? system.emission.rateOverTimeMultiplier : 0f;

        private static void Rate(ParticleSystem system, float perSecond)
        {
            if (system == null) return;
            var emission = system.emission;
            emission.rateOverTimeMultiplier = perSecond;
        }
    }
}
