using UnityEngine;

namespace Game.Story
{
    /// <summary>
    /// The green path's fairy dust (user 2026-11-29: "Green path: option 2, fairy dust stream, but need improvement for this
    /// option ... Make it more fantasy feeling. This path only comes when everything almost gone, so no worry about how
    /// expensive it can be"). No lines, no arrows: a river of soft light flowing along the way towards the portal, long
    /// wisps of it overlapping with a brighter current down its middle, some of it lighting the floor for real; glittering
    /// star dust drifting along it and hanging in the air over it (Stream); golden glitter along the hallway's edges where
    /// the floor ends (Banks); fireflies drifting beside and above it, some carrying a little light; wisps flying ahead at
    /// chest height towards the portal like little fairies, each a sparkling star in a glow trailing a long comet tail of
    /// glitter (Wisp); and at the portal a fairy ring of sparkles swirling up round its edge, a swirling column inside and
    /// fairy lights circling it (Ring). In the Seed's green, with gold and pale mint glints. The game has no bloom, so the
    /// glow is drawn into the sprites themselves.
    /// Runtime-made particle systems with runtime-drawn sprites, on a copy of the band's own (additive) material. The path
    /// (Green Path) and the hallway (Green Hallway) each own one and feed it their way (a Sample: point and direction at
    /// so many metres along).
    /// </summary>
    public class FairyDust : MonoBehaviour
    {
        /// <summary>The way at so many metres along it: the point on the floor and the direction it goes (flat, unit).</summary>
        public delegate void Sample(float metres, out Vector3 point, out Vector3 along);

        [Header("How much (a second, for every metre of the way)")]
        [SerializeField] private float glitterPerMetre = 60f;
        [Tooltip("Share of the glitter hanging in the air over the stream (up to Air Height metres) instead of near the floor.")]
        [Range(0f, 1f)]
        [SerializeField] private float airShare = 0.3f;
        [SerializeField] private float airHeight = 0.7f;
        [Tooltip("The river of light: wide long wisps, and the brighter current down its middle.")]
        [SerializeField] private float riverPerMetre = 7f;
        [SerializeField] private float currentPerMetre = 4f;
        [SerializeField] private float firefliesPerMetre = 1.4f;
        [Tooltip("Glitter a second along each edge for every metre (Banks).")]
        [SerializeField] private float bankPerMetre = 20f;
        [Tooltip("Glitter a second each wisp leaves behind it.")]
        [SerializeField] private float trailPerSecond = 1000f;
        [SerializeField] private float ringPerSecond = 320f;
        [SerializeField] private float columnPerSecond = 80f;
        [Tooltip("Fairy lights circling the portal, a second.")]
        [SerializeField] private float ringLightsPerSecond = 7f;

        [Header("Fireflies")]
        [Tooltip("How far to either side of the way (metres) and how high over the floor (metres) they drift.")]
        [SerializeField] private Vector2 fireflySide = new Vector2(0.3f, 1.1f);
        [SerializeField] private Vector2 fireflyHeight = new Vector2(0.2f, 1.8f);

        [Header("Real light (moving little lights on the floor)")]
        [Tooltip("This share of the fireflies, and of the river's wisps, carry a real little light.")]
        [Range(0f, 0.3f)]
        [SerializeField] private float fireflyLightShare = 0.1f;
        [Range(0f, 0.3f)]
        [SerializeField] private float riverLightShare = 0.035f;
        [SerializeField] private int maxLights = 14;
        [SerializeField] private float lightRange = 1.5f;
        [SerializeField] private float lightIntensity = 1.3f;

        private static readonly Color Gold = new Color(1f, 0.86f, 0.5f, 1f);
        private static readonly Color Mint = new Color(0.8f, 1f, 0.9f, 1f);
        private static Texture2D starTexture, wispTexture, streakTexture;

        private ParticleSystem glitter, river, fireflies, wispGlow, ring, ringLights;
        private Material source;
        private Color green = new Color(0.55f, 1f, 0.45f, 1f);
        private float owedGlitter, owedRiver, owedCurrent, owedFlies, owedBanks, owedTrail, owedRing, owedColumn, owedRingLights;
        private ParticleSystem.EmitParams emit = new ParticleSystem.EmitParams { applyShapeToPosition = false };

        /// <summary>A fairy dust under this parent, in this colour, on copies of this (additive) material.</summary>
        public static FairyDust Make(Transform parent, Material material, Color colour)
        {
            var go = new GameObject("Fairy Dust");
            go.transform.SetParent(parent, false);
            var dust = go.AddComponent<FairyDust>();
            dust.source = material;
            dust.green = colour;
            dust.Build();
            return dust;
        }

        private void Build()
        {
            glitter = NewSystem("Glitter", StarTexture(), 16000, ParticleSystemRenderMode.Billboard, transform);
            Twinkle(glitter);
            var spin = glitter.rotationOverLifetime;
            spin.enabled = true;
            spin.z = new ParticleSystem.MinMaxCurve(-2.5f, 2.5f);
            Wander(glitter, 0.12f, 1.4f);

            // Flat quads lying on the floor, each turned along the flow (mesh particles take a full 3D turn).
            river = NewSystem("River", StreakTexture(), 4000, ParticleSystemRenderMode.Mesh, transform);
            var main = river.main;
            main.startSize3D = true;
            main.startRotation3D = true;
            var riverLook = river.GetComponent<ParticleSystemRenderer>();
            riverLook.mesh = FlatQuad();
            riverLook.alignment = ParticleSystemRenderSpace.World;
            Fade(river, new[] { 0f, 0.3f, 0.7f, 1f }, new[] { 0f, 1f, 1f, 0f });
            var grow = river.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.75f, 1f, 1.25f));
            CarryLights(river, riverLightShare, false, 0.7f);

            fireflies = NewSystem("Fireflies", WispTexture(), 1500, ParticleSystemRenderMode.Billboard, transform);
            Pulse(fireflies);
            Wander(fireflies, 0.35f, 0.55f);
            CarryLights(fireflies, fireflyLightShare, true, 1f);

            wispGlow = NewSystem("Wisps", WispTexture(), 800, ParticleSystemRenderMode.Billboard, transform);
            Fade(wispGlow, new[] { 0f, 0.15f, 1f }, new[] { 0f, 1f, 0f });
        }

        // An empty, playing, script-fed particle system in world space.
        private ParticleSystem NewSystem(string name, Texture2D texture, int max, ParticleSystemRenderMode mode, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = max;
            main.startSpeed = 0f;
            main.startLifetime = 1f;
            main.startSize = 0.03f;
            main.gravityModifier = 0f;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            main.playOnAwake = false;
            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;
            var look = go.GetComponent<ParticleSystemRenderer>();
            look.sharedMaterial = MaterialFor(texture);
            look.renderMode = mode;
            look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            look.receiveShadows = false;
            look.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            look.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            look.minParticleSize = 0f;
            look.maxParticleSize = 1f;
            ps.Play();
            return ps;
        }

        private Material MaterialFor(Texture2D texture)
        {
            var m = source != null ? new Material(source) : new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            m.name = "Fairy Dust " + texture.name;
            if (m.HasProperty("_BaseMap"))
            {
                m.SetTexture("_BaseMap", texture);
                m.SetTextureScale("_BaseMap", Vector2.one);
                m.SetTextureOffset("_BaseMap", Vector2.zero);
            }
            else m.mainTexture = texture;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            return m;
        }

        // Some of its particles carry a real point light (their colour; Alpha Light: fainter with the particle).
        private void CarryLights(ParticleSystem ps, float share, bool alphaLight, float intensity)
        {
            if (share <= 0f || maxLights <= 0) return;
            var template = new GameObject(ps.name + " Light");
            template.transform.SetParent(transform, false);
            var light = template.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = lightRange;
            light.intensity = lightIntensity * intensity;
            light.color = green;
            light.shadows = LightShadows.None;
            template.SetActive(false);
            var lights = ps.lights;
            lights.enabled = true;
            lights.light = light;
            lights.ratio = share;
            lights.maxLights = maxLights;
            lights.useParticleColor = true;
            lights.sizeAffectsRange = false;
            lights.alphaAffectsIntensity = alphaLight;
            lights.useRandomDistribution = true;
        }

        // Each sparkle flickers bright and dim a few times, fading in and out.
        private static void Twinkle(ParticleSystem ps)
        {
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            var curve = new AnimationCurve(
                new Keyframe(0f, 0f), new Keyframe(0.08f, 1f), new Keyframe(0.22f, 0.4f), new Keyframe(0.38f, 1f),
                new Keyframe(0.55f, 0.45f), new Keyframe(0.72f, 0.95f), new Keyframe(0.88f, 0.5f), new Keyframe(1f, 0f));
            size.size = new ParticleSystem.MinMaxCurve(1f, curve);
            Fade(ps, new[] { 0f, 0.1f, 0.75f, 1f }, new[] { 0f, 1f, 1f, 0f });
        }

        // Fireflies and fairy lights glow up and down slowly.
        private static void Pulse(ParticleSystem ps)
        {
            Fade(ps, new[] { 0f, 0.12f, 0.3f, 0.45f, 0.62f, 0.78f, 1f }, new[] { 0f, 1f, 0.25f, 1f, 0.3f, 1f, 0f });
        }

        private static void Fade(ParticleSystem ps, float[] at, float[] alpha)
        {
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var keys = new GradientAlphaKey[at.Length];
            for (int i = 0; i < at.Length; i++) keys[i] = new GradientAlphaKey(alpha[i], at[i]);
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, keys);
            col.color = new ParticleSystem.MinMaxGradient(g);
        }

        // A gentle wandering drift (it never moves in a straight line).
        private static void Wander(ParticleSystem ps, float strength, float frequency)
        {
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = strength;
            noise.frequency = frequency;
            noise.scrollSpeed = 0.4f;
            noise.damping = true;
            noise.quality = ParticleSystemNoiseQuality.Medium;
        }

        // A system swirling round its own middle (Y), drifting in a little.
        private static void Swirl(ParticleSystem ps, float turn, float inward)
        {
            var swirl = ps.velocityOverLifetime;
            swirl.enabled = true;
            swirl.space = ParticleSystemSimulationSpace.Local;
            swirl.x = 0f;
            swirl.y = 0f;
            swirl.z = 0f;
            swirl.orbitalX = 0f;
            swirl.orbitalY = turn;
            swirl.orbitalZ = 0f;
            swirl.radial = -inward;
        }

        // ---------- feeding it ----------

        /// <summary>
        /// The stream along the way from From to Up To metres (Half Width metres either side of its middle): the river of
        /// light, the glitter in it and over it, and the fireflies; Strength scales how much (0 = none, e.g. fading away).
        /// </summary>
        public void Stream(Sample way, float from, float upTo, float halfWidth, float strength, float dt)
        {
            float span = upTo - from;
            if (span <= 0.05f || strength <= 0.001f || way == null) return;
            owedGlitter += glitterPerMetre * span * dt * strength;
            for (int n = Take(ref owedGlitter); n > 0; n--)
            {
                float d = Random.Range(from, upTo);
                // Thinner where the stream runs dim (its patches drift towards where it leads).
                if (Random.value > 0.35f + 0.65f * Patch(d)) continue;
                way(d, out var at, out var along);
                var side = Vector3.Cross(Vector3.up, along);
                bool air = Random.value < airShare;
                emit.position = at + side * (Meander(d, halfWidth) + Spread() * halfWidth * (air ? 1.3f : 1f)) +
                                Vector3.up * (air ? Random.Range(0.15f, airHeight) : Random.Range(0.02f, 0.15f));
                emit.velocity = along * Random.Range(0.3f, 1.2f) + Vector3.up * Random.Range(0f, air ? 0.05f : 0.1f);
                emit.startSize = Random.value < 0.06f ? Random.Range(0.07f, 0.12f) : Random.Range(0.015f, 0.042f);
                emit.startLifetime = Random.Range(1.2f, 2.4f);
                emit.startColor = Pick();
                emit.rotation = Random.Range(0f, 360f);
                glitter.Emit(emit, 1);
            }
            // The river: long soft wisps lying on the floor along the flow, overlapping into one stream of light.
            owedRiver += riverPerMetre * span * dt * strength;
            for (int n = Take(ref owedRiver); n > 0; n--)
                RiverWisp(way, from, upTo, halfWidth, Random.Range(0.5f, 0.9f) * Mathf.Max(0.7f, halfWidth / 0.3f),
                          Random.Range(1.3f, 2.2f), Random.Range(0.03f, 0.055f), 0.6f);
            // ...and its brighter current down the middle.
            owedCurrent += currentPerMetre * span * dt * strength;
            for (int n = Take(ref owedCurrent); n > 0; n--)
                RiverWisp(way, from, upTo, halfWidth, Random.Range(0.18f, 0.34f), Random.Range(1f, 1.8f), Random.Range(0.07f, 0.13f), 0.25f);
            owedFlies += firefliesPerMetre * span * dt * strength;
            for (int n = Take(ref owedFlies); n > 0; n--)
            {
                way(Random.Range(from, upTo), out var at, out var along);
                var side = Vector3.Cross(Vector3.up, along);
                float off = Random.Range(fireflySide.x, fireflySide.y) * (Random.value < 0.5f ? -1f : 1f);
                emit.position = at + side * off + Vector3.up * Random.Range(fireflyHeight.x, fireflyHeight.y);
                emit.velocity = along * Random.Range(0.1f, 0.35f) + Vector3.up * Random.Range(-0.04f, 0.08f);
                emit.startSize = Random.Range(0.05f, 0.11f);
                emit.startLifetime = Random.Range(3f, 6f);
                emit.startColor = Random.value < 0.65f ? Color.Lerp(green, Color.white, Random.Range(0.1f, 0.4f)) : Gold;
                emit.rotation = 0f;
                fireflies.Emit(emit, 1);
            }
        }

        // One long soft wisp of the river on the floor, laid along the flow (Across x Long metres, this bright), following
        // the stream's bends, brighter or dimmer with its drifting patches.
        private void RiverWisp(Sample way, float from, float upTo, float halfWidth, float across, float lengthWise, float bright, float spread)
        {
            float d = Random.Range(from, upTo);
            bright *= 0.25f + Patch(d);
            way(d, out var at, out var along);
            var side = Vector3.Cross(Vector3.up, along);
            emit.position = at + side * (Meander(d, halfWidth) + Spread() * halfWidth * spread) + Vector3.up * Random.Range(0.01f, 0.03f);
            emit.velocity = along * Random.Range(0.25f, 0.5f);
            emit.startSize3D = new Vector3(across, 1f, lengthWise);
            emit.startLifetime = Random.Range(2.5f, 4f);
            var c = Color.Lerp(green, Random.value < 0.3f ? Gold : Mint, Random.Range(0f, 0.3f));
            c.a = bright;
            emit.startColor = c;
            emit.rotation3D = new Vector3(0f, Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg, 0f);
            river.Emit(emit, 1);
        }

        /// <summary>Golden glitter hugging both edges of the floor (Half Width metres either side), where it ends over the drop.</summary>
        public void Banks(Sample way, float from, float upTo, float halfWidth, float strength, float dt)
        {
            float span = upTo - from;
            if (span <= 0.05f || strength <= 0.001f || way == null) return;
            owedBanks += bankPerMetre * 2f * span * dt * strength;
            for (int n = Take(ref owedBanks); n > 0; n--)
            {
                way(Random.Range(from, upTo), out var at, out var along);
                var side = Vector3.Cross(Vector3.up, along);
                float edge = (Random.value < 0.5f ? -1f : 1f) * (halfWidth - Random.Range(0f, 0.1f));
                emit.position = at + side * edge + Vector3.up * Random.Range(0.01f, 0.08f);
                emit.velocity = along * Random.Range(0.02f, 0.15f) + Vector3.up * Random.Range(0f, 0.06f);
                emit.startSize = Random.value < 0.06f ? Random.Range(0.05f, 0.08f) : Random.Range(0.014f, 0.032f);
                emit.startLifetime = Random.Range(1.5f, 3f);
                emit.startColor = Random.value < 0.4f ? Pick() : Color.Lerp(Gold, Color.white, Random.Range(0f, 0.4f));
                emit.rotation = Random.Range(0f, 360f);
                glitter.Emit(emit, 1);
            }
        }

        /// <summary>A wisp at this point, flying along: a sparkling star in a glow, trailing a comet tail of glitter.</summary>
        public void Wisp(Vector3 at, Vector3 along, float strength, float dt)
        {
            if (strength <= 0.001f) return;
            emit.position = at;
            emit.velocity = along * 0.3f;
            emit.startSize = Random.Range(0.13f, 0.17f);
            emit.startLifetime = 0.06f;
            var glow = Color.Lerp(green, Color.white, 0.35f);
            glow.a = strength;
            emit.startColor = glow;
            emit.rotation = 0f;
            wispGlow.Emit(emit, 1);
            // The star at its heart.
            emit.startSize = Random.Range(0.16f, 0.22f);
            emit.startLifetime = 0.06f;
            var star = Color.Lerp(Color.white, Gold, 0.25f);
            star.a = strength;
            emit.startColor = star;
            emit.rotation = Random.Range(0f, 360f);
            glitter.Emit(emit, 1);
            owedTrail += trailPerSecond * dt * strength;
            for (int n = Take(ref owedTrail); n > 0; n--)
            {
                emit.position = at + Random.insideUnitSphere * 0.06f;
                emit.velocity = Random.insideUnitSphere * 0.2f - along * 0.15f + Vector3.up * 0.03f;
                emit.startSize = Random.value < 0.1f ? Random.Range(0.035f, 0.05f) : Random.Range(0.01f, 0.03f);
                emit.startLifetime = Random.Range(0.6f, 1.6f);
                emit.startColor = Pick();
                emit.rotation = Random.Range(0f, 360f);
                glitter.Emit(emit, 1);
            }
        }

        /// <summary>A puff of glitter flying out from this point, round a short glow (she comes or goes right there).</summary>
        public void Burst(Vector3 at, int sparkles, float speed)
        {
            emit.position = at;
            emit.velocity = Vector3.zero;
            emit.startSize = 0.7f;
            emit.startLifetime = 0.22f;
            var glow = green;
            glow.a = 0.45f;
            emit.startColor = glow;
            emit.rotation = 0f;
            wispGlow.Emit(emit, 1);
            for (int n = 0; n < sparkles; n++)
            {
                var way = Random.onUnitSphere;
                emit.position = at + way * Random.Range(0.05f, 0.16f);
                emit.velocity = way * (speed * Random.Range(0.25f, 1f)) + Vector3.up * 0.1f;
                emit.startSize = Random.value < 0.15f ? Random.Range(0.04f, 0.07f) : Random.Range(0.012f, 0.035f);
                emit.startLifetime = Random.Range(0.45f, 1.2f);
                emit.startColor = Pick();
                emit.rotation = Random.Range(0f, 360f);
                glitter.Emit(emit, 1);
            }
        }

        /// <summary>
        /// The fairy ring round the portal (made the first time, at this centre): sparkles swirling up round its edge, a
        /// swirling column inside and fairy lights circling it; Strength scales it (0 = none).
        /// </summary>
        public void Ring(Transform centre, float radius, float strength, float dt)
        {
            if (centre == null) return;
            if (ring == null)
            {
                ring = NewSystem("Fairy Ring", StarTexture(), 5000, ParticleSystemRenderMode.Billboard, centre);
                Twinkle(ring);
                Swirl(ring, 1.7f, 0.05f);
                ringLights = NewSystem("Fairy Lights", WispTexture(), 300, ParticleSystemRenderMode.Billboard, centre);
                Pulse(ringLights);
                Swirl(ringLights, 1.1f, 0f);
            }
            if (strength <= 0.001f) return;
            var middle = centre.position;
            owedRing += ringPerSecond * dt * strength;
            for (int n = Take(ref owedRing); n > 0; n--)
            {
                float a = Random.value * Mathf.PI * 2f;
                float r = radius * Random.Range(0.9f, 1.06f);
                emit.position = middle + new Vector3(Mathf.Cos(a) * r, Random.Range(0.02f, 0.1f), Mathf.Sin(a) * r);
                emit.velocity = Vector3.up * Random.Range(0.12f, 0.55f);
                emit.startSize = Random.value < 0.08f ? Random.Range(0.06f, 0.1f) : Random.Range(0.015f, 0.042f);
                emit.startLifetime = Random.Range(1.2f, 2.2f);
                emit.startColor = Pick();
                emit.rotation = Random.Range(0f, 360f);
                ring.Emit(emit, 1);
            }
            owedColumn += columnPerSecond * dt * strength;
            for (int n = Take(ref owedColumn); n > 0; n--)
            {
                var d = Random.insideUnitCircle * radius * 0.8f;
                emit.position = middle + new Vector3(d.x, Random.Range(0.02f, 0.4f), d.y);
                emit.velocity = Vector3.up * Random.Range(0.4f, 1.1f);
                emit.startSize = Random.Range(0.012f, 0.034f);
                emit.startLifetime = Random.Range(1.5f, 2.6f);
                emit.startColor = Random.value < 0.5f ? Color.Lerp(green, Color.white, 0.5f) : Gold;
                emit.rotation = Random.Range(0f, 360f);
                ring.Emit(emit, 1);
            }
            owedRingLights += ringLightsPerSecond * dt * strength;
            for (int n = Take(ref owedRingLights); n > 0; n--)
            {
                float a = Random.value * Mathf.PI * 2f;
                float r = radius * Random.Range(1f, 1.3f);
                emit.position = middle + new Vector3(Mathf.Cos(a) * r, Random.Range(0.25f, 1.8f), Mathf.Sin(a) * r);
                emit.velocity = Vector3.up * Random.Range(-0.05f, 0.12f);
                emit.startSize = Random.Range(0.05f, 0.1f);
                emit.startLifetime = Random.Range(2.5f, 4f);
                emit.startColor = Random.value < 0.6f ? Color.Lerp(green, Color.white, Random.Range(0.1f, 0.4f)) : Gold;
                emit.rotation = 0f;
                ringLights.Emit(emit, 1);
            }
        }

        // How far the stream's middle swings to one side here (metres): it snakes gently, and its bends drift slowly, so it
        // never lies like a straight band (user 2026-11-29: "Don't make the green light trail like a line path").
        private static float Meander(float metres, float halfWidth)
        {
            float t = Time.time;
            return (Mathf.Sin(metres * 0.75f + t * 0.5f) * 0.45f + Mathf.Sin(metres * 1.9f - t * 0.35f + 1.3f) * 0.18f) * halfWidth;
        }

        // How bright the stream runs here (0..1): bright and dim patches drifting along it towards where it leads.
        private static float Patch(float metres) => Mathf.Clamp01(Mathf.PerlinNoise(metres * 0.42f - Time.time * 0.55f, 0.37f) * 1.25f - 0.1f);

        // Whole particles owed now (the rest stays owed).
        private static int Take(ref float owed)
        {
            int n = Mathf.FloorToInt(owed);
            owed -= n;
            return Mathf.Min(n, 600);
        }

        // -1..1, most near the middle (a stream, thicker in its middle).
        private static float Spread() => (Random.value + Random.value + Random.value) / 1.5f - 1f;

        // The Seed's green mostly, some gold, some pale mint, each a little lighter or not.
        private Color Pick()
        {
            float k = Random.value;
            if (k < 0.55f) return Color.Lerp(green, Color.white, Random.Range(0.05f, 0.4f));
            return k < 0.8f ? Gold : Mint;
        }

        // ---------- the sprites (drawn once) ----------

        // A four-point star with faint diagonal rays, a bright core and a soft halo: glitter.
        private static Texture2D StarTexture()
        {
            if (starTexture != null) return starTexture;
            starTexture = Draw("Fairy Star", 64, (u, v) =>
            {
                float r = Mathf.Sqrt(u * u + v * v);
                float core = Mathf.Exp(-r * r * 45f) + 0.35f * Mathf.Exp(-r * r * 6f);
                float cross = Mathf.Exp(-Mathf.Abs(v) * 26f) * Mathf.Max(0f, 1f - Mathf.Abs(u)) +
                              Mathf.Exp(-Mathf.Abs(u) * 26f) * Mathf.Max(0f, 1f - Mathf.Abs(v));
                float du = (u + v) * 0.7071f, dv = (u - v) * 0.7071f;
                float diag = (Mathf.Exp(-Mathf.Abs(dv) * 40f) * Mathf.Max(0f, 1f - Mathf.Abs(du) * 1.5f) +
                              Mathf.Exp(-Mathf.Abs(du) * 40f) * Mathf.Max(0f, 1f - Mathf.Abs(dv) * 1.5f)) * 0.4f;
                return (core + cross * 0.95f + diag) * Mathf.Clamp01((1f - r) * 5f);
            });
            return starTexture;
        }

        // A long soft wisp, fading smoothly to nothing all round (no edge, so they overlap into one river without
        // stripes), a little brighter down its middle: the river, laid along the flow.
        private static Texture2D StreakTexture()
        {
            if (streakTexture != null) return streakTexture;
            streakTexture = Draw("Fairy Streak", 64, (u, v) =>
            {
                float across = Mathf.Clamp01(1f - u * u);
                float lengthWise = Mathf.Clamp01(1f - v * v);
                return across * across * lengthWise * lengthWise * (0.8f + 0.2f * across);
            });
            return streakTexture;
        }

        // A 1 x 1 quad lying flat (facing up), its texture's V along +Z: the river's wisps.
        private static Mesh flatQuad;
        private static Mesh FlatQuad()
        {
            if (flatQuad != null) return flatQuad;
            flatQuad = new Mesh { name = "Fairy Flat Quad" };
            flatQuad.vertices = new[] { new Vector3(-0.5f, 0f, -0.5f), new Vector3(-0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, -0.5f) };
            flatQuad.uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) };
            flatQuad.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            flatQuad.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            flatQuad.RecalculateBounds();
            return flatQuad;
        }

        // A bright little core in a wide halo: fireflies, fairy lights and wisps.
        private static Texture2D WispTexture()
        {
            if (wispTexture != null) return wispTexture;
            wispTexture = Draw("Fairy Wisp", 64, (u, v) =>
            {
                float r2 = u * u + v * v;
                return (Mathf.Exp(-r2 * 30f) + 0.5f * Mathf.Exp(-r2 * 4.5f)) * Mathf.Clamp01((1f - Mathf.Sqrt(r2)) * 5f);
            });
            return wispTexture;
        }

        private static Texture2D Draw(string name, int size, global::System.Func<float, float, float> alpha)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * 2f - 1f, v = (y + 0.5f) / size * 2f - 1f;
                    px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha(u, v)) * 255f));
                }
            }
            t.SetPixels32(px);
            t.Apply(true, true);
            return t;
        }

        private void OnDestroy()
        {
            foreach (var ps in GetComponentsInChildren<ParticleSystem>(true)) DropMaterial(ps);
            foreach (var ps in new[] { ring, ringLights })
            {
                if (ps == null) continue;
                DropMaterial(ps);
                Destroy(ps.gameObject);
            }
        }

        private static void DropMaterial(ParticleSystem ps)
        {
            var look = ps.GetComponent<ParticleSystemRenderer>();
            if (look != null && look.sharedMaterial != null) Destroy(look.sharedMaterial);
        }
    }
}
