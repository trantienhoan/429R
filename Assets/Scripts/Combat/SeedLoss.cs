using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// The Seed Power lost at the HEE HEE (user 2026-12-04: "make the seed loss at heehee flashier too"). It plays on the
    /// game over's black right after Dying... (while dying, the death look turns every colour grey), riding on the
    /// camera: the lost pieces' gold rings come up round the middle of the view, tremble and turn white-hot (a glass
    /// crack), then shatter: a flash, a gold star, a spiky shockwave and a ring flying out, gold shards bursting out of
    /// every ring and falling, gold dust drifting down, the shatter and a falling power-down.
    /// Prefabs/Player/Fairy_Seed_Loss (Tools > 429 Game > Player > Build Fairy Hands; the beam's materials). It draws its
    /// own copies of them on Overlay (429/Particles Overlay Additive: nothing in front, such as the hands, hides it) after
    /// the headset fade's black (Draw Queue 4003; the HEE HEE picture is 4001). No buzz.
    /// </summary>
    [DisallowMultipleComponent]
    public class SeedLoss : MonoBehaviour
    {
        [Header("Billboards (they ride on the camera, facing the eyes)")]
        [SerializeField] private Renderer glow;
        [SerializeField] private Renderer flash;
        [SerializeField] private Renderer star;
        [SerializeField] private Renderer shock;
        [SerializeField] private Renderer ring;
        [Tooltip("One gold ring (a bright dot in it) per piece lost.")]
        [SerializeField] private Renderer[] seedRings = System.Array.Empty<Renderer>();
        [SerializeField] private Renderer[] seedDots = System.Array.Empty<Renderer>();

        [Header("Particles")]
        [Tooltip("Gold shards bursting out of every ring and falling.")]
        [SerializeField] private ParticleSystem shards;
        [Tooltip("Gold dust drifting down after.")]
        [SerializeField] private ParticleSystem dust;

        [Header("Sounds")]
        [Tooltip("As the rings turn white-hot, when they shatter, and the power falling away after.")]
        [SerializeField] private AudioClip crackSound;
        [SerializeField] private AudioClip shatterSound;
        [SerializeField] private AudioClip drainSound;
        [Range(0f, 1f)]
        [SerializeField] private float volume = 0.8f;

        [Header("Place, size, time and colours")]
        [Tooltip("How far in front of the eyes (metres).")]
        [Min(0.2f)]
        [SerializeField] private float distance = 0.6f;
        [Tooltip("Scales all of it (1 = as made).")]
        [Range(0.3f, 2f)]
        [SerializeField] private float size = 1f;
        [Tooltip("Seconds from the rings coming up to the shatter.")]
        [Min(0.3f)]
        [SerializeField] private float crackAt = 0.85f;
        [Min(1f)]
        [SerializeField] private float seconds = 2.8f;
        [SerializeField] private Color white = new Color(0.95f, 1f, 0.95f);
        [SerializeField] private Color gold = new Color(1f, 0.86f, 0.45f);
        [Tooltip("Drawn after this render queue's black (the headset fade is 4000, the HEE HEE picture 4001).")]
        [SerializeField] private int drawQueue = 4003;
        [Tooltip("Additive, with no depth test (429/Particles Overlay Additive): the hands can't hide it.")]
        [SerializeField] private Shader overlay;

        private const float TwoPi = Mathf.PI * 2f;
        private const int ShardsPerRing = 24;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int Tint = Shader.PropertyToID("_Color");
        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        private static readonly int MainTex = Shader.PropertyToID("_MainTex");
        private static SeedLoss made;

        private MaterialPropertyBlock block;
        private AudioSource voice, drainVoice;
        private float startAt = -100f, starSpin;
        private int level;
        private bool cracked, shattered, drained;
        private readonly Vector3[] ringSpots = new Vector3[8];

        /// <summary>For tests: it's playing.</summary>
        public static bool Playing => made != null && made.isActiveAndEnabled && Time.unscaledTime - made.startAt <= made.seconds;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => made = null;

        /// <summary>The loss of 'level' pieces of Seed Power, in front of the eyes (made from 'prefab' the first time).</summary>
        public static void Play(SeedLoss prefab, int level)
        {
            var eyes = Camera.main;
            if (prefab == null || level <= 0 || eyes == null) return;
            if (made == null)
            {
                made = Instantiate(prefab);
                made.name = "Seed Loss";
            }
            made.Begin(eyes.transform, level);
        }

        private void Awake()
        {
            block = new MaterialPropertyBlock();
            // Its own copies of the materials, drawn over the black (a saved URP material's queue goes back to 3000),
            // on Overlay with no depth test.
            foreach (var part in GetComponentsInChildren<Renderer>(true))
            {
                var sources = part.sharedMaterials;
                var copies = new Material[sources.Length];
                for (int i = 0; i < sources.Length; i++) copies[i] = OnTop(sources[i]);
                part.sharedMaterials = copies;
            }
            foreach (var board in Boards())
            {
                if (board != null && board.TryGetComponent(out MeshFilter filter)) filter.sharedMesh = FairyBeamGlow.Quad();
                if (board != null) board.enabled = false;
            }
            voice = Voice();
            drainVoice = Voice();
        }

        private Material OnTop(Material source)
        {
            if (source == null) return null;
            Material copy;
            if (overlay != null)
            {
                copy = new Material(overlay) { name = source.name + " (Seed Loss)" };
                if (source.HasProperty(BaseMap))
                {
                    copy.SetTexture(MainTex, source.GetTexture(BaseMap));
                    copy.SetTextureScale(MainTex, source.GetTextureScale(BaseMap));
                    copy.SetTextureOffset(MainTex, source.GetTextureOffset(BaseMap));
                }
                if (source.HasProperty(BaseColor)) copy.SetColor(Tint, source.GetColor(BaseColor));
            }
            else copy = new Material(source);
            copy.renderQueue = drawQueue;
            return copy;
        }

        private AudioSource Voice()
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.ignoreListenerPause = true;
            return source;
        }

        private void Begin(Transform eyes, int lost)
        {
            // On the camera, so it stays in view while the player is put back for the restart.
            transform.SetParent(eyes, false);
            transform.localPosition = new Vector3(0f, 0f, distance);
            transform.localRotation = Quaternion.identity;
            level = Mathf.Clamp(lost, 1, Mathf.Min(seedRings.Length, ringSpots.Length));
            startAt = Time.unscaledTime;
            cracked = shattered = drained = false;
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            if (shards != null) shards.Clear();
            if (dust != null) dust.Clear();
        }

        private void LateUpdate()
        {
            float t = Time.unscaledTime - startAt;
            if (t > seconds)
            {
                gameObject.SetActive(false);
                return;
            }
            float fadeIn = Mathf.Clamp01(t / 0.25f);
            float hot = Mathf.InverseLerp(crackAt * 0.6f, crackAt, t);
            float after = t - crackAt;

            if (!cracked && t >= crackAt * 0.6f)
            {
                cracked = true;
                Say(voice, crackSound, 0.8f, 1.15f);
            }
            if (!shattered && t >= crackAt)
            {
                shattered = true;
                Shatter();
                Say(voice, shatterSound, 1f, 1f);
            }
            if (!drained && t >= crackAt + 0.15f)
            {
                drained = true;
                Say(drainVoice, drainSound, 0.9f, 0.7f);
            }

            // The rings: coming in, circling slowly, trembling harder and turning white-hot; gone at the shatter.
            float radius = Mathf.Lerp(0.24f, 0.14f, EaseOut(Mathf.Clamp01(t / (crackAt * 0.6f)))) * size;
            float spin = t * 1.2f;
            float shake = Mathf.Lerp(0f, 0.008f, hot) * size;
            for (int i = 0; i < Mathf.Max(seedRings.Length, seedDots.Length); i++)
            {
                bool on = i < level && !shattered;
                float angle = spin + i * TwoPi / level;
                var spot = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius;
                spot += new Vector3(Random.Range(-shake, shake), Random.Range(-shake, shake), 0f);
                if (i < ringSpots.Length) ringSpots[i] = spot;
                var colour = Color.Lerp(gold, white, hot);
                float metres = 0.085f * size * (1f + 0.3f * hot);
                var ringBoard = i < seedRings.Length ? seedRings[i] : null;
                if (ringBoard != null)
                {
                    ringBoard.transform.localPosition = spot;
                    Board(ringBoard, on ? metres : 0f, colour, on ? fadeIn : 0f);
                }
                var dot = i < seedDots.Length ? seedDots[i] : null;
                if (dot != null)
                {
                    dot.transform.localPosition = spot;
                    Board(dot, on ? metres * 0.5f * (1f + hot) : 0f, white, on ? fadeIn : 0f);
                }
            }

            // A soft gold glow behind them, then the shatter: a flash, a star, a shockwave and a ring flying out.
            float glowAlpha = shattered ? 0.6f * (1f - Mathf.Clamp01(after / 0.6f)) : 0.4f * fadeIn + 0.3f * hot;
            Board(glow, 0.6f * size * (1f + 0.15f * hot), gold, glowAlpha);
            float flashK = shattered ? Mathf.Clamp01(after / 0.35f) : 1f;
            Board(flash, Mathf.Lerp(0.2f, 0.55f, EaseOut(flashK)) * size, Color.Lerp(white, gold, 0.3f), 1f - flashK);
            starSpin += Time.unscaledDeltaTime * 260f;
            float starK = shattered ? Mathf.Clamp01(after / 0.6f) : 1f;
            Board(star, Mathf.Lerp(0.45f, 0.15f, starK) * size, gold, 1f - starK, starSpin);
            float shockK = shattered ? Mathf.Clamp01(after / 0.45f) : 1f;
            Board(shock, Mathf.Lerp(0.15f, 0.95f, EaseOut(shockK)) * size, Color.Lerp(white, gold, 0.5f), 0.9f * (1f - shockK), shockK * 40f);
            float ringK = shattered ? Mathf.Clamp01((after - 0.08f) / 0.8f) : 1f;
            Board(ring, after > 0.08f ? Mathf.Lerp(0.25f, 0.8f, EaseOut(ringK)) * size : 0f, gold, 0.8f * (1f - ringK));
        }

        // Every ring bursts into gold shards (flying out from the middle, falling), and gold dust drifts down.
        private void Shatter()
        {
            if (shards != null)
            {
                var emit = new ParticleSystem.EmitParams();
                for (int i = 0; i < level; i++)
                {
                    var spot = ringSpots[i];
                    var outward = spot.sqrMagnitude > 1e-6f ? spot.normalized : Vector3.up;
                    for (int n = 0; n < ShardsPerRing; n++)
                    {
                        var spray = Random.insideUnitSphere;
                        spray.z *= 0.3f;
                        emit.position = spot;
                        emit.velocity = (outward * Random.Range(0.25f, 0.8f) + spray * 0.35f) * size;
                        emit.startSize = Random.Range(0.008f, 0.022f) * size;
                        emit.startLifetime = Random.Range(0.8f, 1.5f);
                        emit.startColor = Random.value < 0.3f ? (Color32)white : (Color32)gold;
                        shards.Emit(emit, 1);
                    }
                }
            }
            if (dust != null) dust.Emit(12 + 6 * level);
        }

        private void Say(AudioSource source, AudioClip clip, float loudness, float pitch)
        {
            if (source == null || clip == null) return;
            source.pitch = pitch;
            source.PlayOneShot(clip, volume * loudness);
        }

        private System.Collections.Generic.IEnumerable<Renderer> Boards()
        {
            yield return glow;
            yield return flash;
            yield return star;
            yield return shock;
            yield return ring;
            foreach (var board in seedRings) yield return board;
            foreach (var board in seedDots) yield return board;
        }

        // A billboard at a size (metres across), colour and turn; nothing at 0. They face the eyes as children of the
        // camera (turned only round their middle).
        private void Board(Renderer board, float metres, Color colour, float alpha, float spin = 0f)
        {
            if (board == null) return;
            bool on = metres > 0.001f && alpha > 0.01f;
            board.enabled = on;
            if (!on) return;
            board.transform.localScale = Vector3.one * metres;
            board.transform.localRotation = Quaternion.Euler(0f, 0f, spin);
            colour.a = Mathf.Clamp01(alpha);
            board.GetPropertyBlock(block);
            block.SetColor(BaseColor, colour);
            block.SetColor(Tint, colour);
            board.SetPropertyBlock(block);
        }

        private static float EaseOut(float x) => 1f - (1f - x) * (1f - x);

        private void OnDestroy()
        {
            if (made == this) made = null;
        }
    }
}
