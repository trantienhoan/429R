using System.Collections.Generic;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// The flash on a palm when a seed piece is picked up (Seed Power; user 2026-12-04: "make the seed pickup flash
    /// flashier too"). One per hand (Prefabs/Player/Fairy_Seed_Flash, made by Tools > 429 Game > Player > Build Fairy
    /// Hands), following the palm for Seconds:
    /// - a white-gold flash and a light burst, a spinning gold star with rays turning the other way, a spiky shockwave
    ///   flying out and a green ring after it, a burst of gold and green sparkles, gold motes floating up, a green glow;
    /// - the Seed Power itself: one gold ring per piece whirling round the palm (the new piece's ring pops in big), then
    ///   spiralling into the hand.
    /// Billboards are quads turned to the eyes; their colour is set per renderer (_BaseColor). No buzz.
    /// </summary>
    [DisallowMultipleComponent]
    public class SeedFlash : MonoBehaviour
    {
        [Header("Billboards (turned to the eyes)")]
        [SerializeField] private Renderer flash;
        [SerializeField] private Renderer halo;
        [SerializeField] private Renderer star;
        [SerializeField] private Renderer rays;
        [SerializeField] private Renderer shock;
        [SerializeField] private Renderer ring;
        [Tooltip("One gold ring (a bright dot in it) per piece of Seed Power.")]
        [SerializeField] private Renderer[] seedRings = System.Array.Empty<Renderer>();
        [SerializeField] private Renderer[] seedDots = System.Array.Empty<Renderer>();

        [Header("Particles and light")]
        [Tooltip("The burst of gold and green sparkles.")]
        [SerializeField] private ParticleSystem sparkles;
        [Tooltip("Gold motes floating up off the hand.")]
        [SerializeField] private ParticleSystem motes;
        [SerializeField] private Light lamp;

        [Header("Size, time and colours")]
        [Tooltip("Scales all of it (1 = as made). It's on the hands, often close to the eyes.")]
        [Range(0.3f, 2f)]
        [SerializeField] private float size = 1f;
        [Min(0.3f)]
        [SerializeField] private float seconds = 1.5f;
        [SerializeField] private Color green = new Color(0.45f, 1f, 0.55f);
        [SerializeField] private Color white = new Color(0.95f, 1f, 0.95f);
        [SerializeField] private Color gold = new Color(1f, 0.86f, 0.45f);

        private const float TwoPi = Mathf.PI * 2f;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly Dictionary<FairyHand, SeedFlash> made = new Dictionary<FairyHand, SeedFlash>();

        private MaterialPropertyBlock block;
        private FairyHand hand;
        private float startAt = -10f, starSpin, raySpin;
        private int level, fresh;
        // The palms' own colour (Palm Colours) instead of these three.
        private PalmTint tint;
        private Color ownGreen, ownWhite, ownGold;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => made.Clear();

        /// <summary>
        /// Flashes this hand's palm: 'level' = the Seed Power now (its rings), 'fresh' = how many of them are new (they pop
        /// in). The flash is made from 'prefab' the first time, one per hand.
        /// </summary>
        public static void Play(SeedFlash prefab, FairyHand hand, int level, int fresh)
        {
            if (prefab == null || hand == null) return;
            if (!made.TryGetValue(hand, out var flash) || flash == null)
            {
                // Under the player's rig, like the beam: the dark walks switch off every glow that isn't the player's.
                var rig = hand.GetComponentInParent<Unity.XR.CoreUtils.XROrigin>(true);
                flash = Instantiate(prefab, rig != null ? rig.transform : null);
                flash.name = "Seed Flash " + (hand.IsLeft ? "Left" : "Right");
                flash.hand = hand;
                made[hand] = flash;
            }
            flash.Begin(level, fresh);
        }

        private void Awake()
        {
            block = new MaterialPropertyBlock();
            foreach (var board in Boards())
            {
                if (board != null && board.TryGetComponent(out MeshFilter filter)) filter.sharedMesh = FairyBeamGlow.Quad();
                if (board != null) board.enabled = false;
            }
        }

        private void OnEnable()
        {
            if (tint == null)
            {
                (ownGreen, ownWhite, ownGold) = (green, white, gold);
                tint = new PalmTint(gameObject);
            }
            tint.Listen();
            Recolour();
        }

        private void OnDisable() => tint?.Stop();

        private void Recolour()
        {
            (green, white, gold) = tint.Coloured ? (tint.Now.main, tint.Now.hot, tint.Now.light) : (ownGreen, ownWhite, ownGold);
        }

        private void Begin(int seeds, int newOnes)
        {
            level = Mathf.Max(0, seeds);
            fresh = Mathf.Clamp(newOnes, 0, level);
            startAt = Time.time;
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            else
            {
                // (Still on from the last piece: its new sparkles have today's colour at once.)
                tint.Listen();
                Recolour();
            }
            if (hand != null) transform.position = hand.PalmPoint;
            if (sparkles != null) sparkles.Emit(50);
            if (motes != null) motes.Emit(16);
        }

        private void LateUpdate()
        {
            float t = Time.time - startAt;
            if (t > seconds || hand == null)
            {
                foreach (var board in Boards()) if (board != null) board.enabled = false;
                if (lamp != null) lamp.intensity = 0f;
                // Let the last sparkles fly out before it switches off.
                if (t > seconds + 1f || hand == null) gameObject.SetActive(false);
                return;
            }
            transform.position = hand.PalmPoint;
            if (tint.Step()) Recolour();
            float k = t / seconds;
            float end = 1f - Smooth(Mathf.InverseLerp(0.7f, 1f, k));

            // The first moment: a flash (swelling in 0.06 s, gone by 0.35 s) and the light burst.
            float flashK = Mathf.Clamp01(t / 0.35f);
            Board(flash, Mathf.Lerp(0.1f, 0.3f, Mathf.Clamp01(t / 0.06f)) * (1f - 0.6f * flashK) * size, Color.Lerp(white, gold, 0.3f), 1f - flashK);
            Board(halo, 0.2f * size * (1f + 0.1f * Mathf.Sin(t * 20f)), green, 0.75f * end);
            starSpin += Time.deltaTime * 300f;
            float starK = Mathf.Clamp01(t / 0.7f);
            Board(star, 0.26f * size * (1f - 0.5f * starK) * (1f + 0.15f * Mathf.Sin(t * 30f)), gold, 1f - starK, starSpin);
            raySpin -= Time.deltaTime * 160f;
            float rayK = Mathf.Clamp01(t / 0.8f);
            Board(rays, 0.34f * size * Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(t / 0.2f)), gold, 0.7f * (1f - rayK), raySpin);
            // A spiky shockwave flying out, a green ring after it.
            float shockK = Mathf.Clamp01(t / 0.4f);
            Board(shock, Mathf.Lerp(0.06f, 0.5f, EaseOut(shockK)) * size, Color.Lerp(white, gold, 0.4f), 0.9f * (1f - shockK), shockK * 40f);
            float ringK = Mathf.Clamp01((t - 0.1f) / 0.5f);
            Board(ring, t > 0.1f ? Mathf.Lerp(0.05f, 0.4f, EaseOut(ringK)) * size : 0f, green, 0.8f * (1f - ringK));
            if (lamp != null)
            {
                lamp.intensity = 7f * Mathf.Exp(-t * 6f) + 1.5f * end;
                lamp.range = 2.5f;
            }
            SeedRings(t, k, end);
            FaceAll();
        }

        // The Seed Power's rings whirl round the palm (the new ones pop in big), then spiral into the hand.
        private void SeedRings(float t, float k, float end)
        {
            var eyes = Camera.main;
            var axis = eyes != null ? transform.position - eyes.transform.position : Vector3.forward;
            axis = axis.sqrMagnitude > 1e-6f ? axis.normalized : Vector3.forward;
            var side = Vector3.Cross(axis, Vector3.up);
            if (side.sqrMagnitude < 1e-4f) side = Vector3.Cross(axis, Vector3.right);
            side.Normalize();
            var up = Vector3.Cross(side, axis);
            float radius = Mathf.Lerp(0.13f, 0.05f, Smooth(k)) * size;
            float spin = t * 9f;
            for (int i = 0; i < Mathf.Max(seedRings.Length, seedDots.Length); i++)
            {
                bool on = i < level;
                bool isNew = i >= level - fresh;
                float popK = Mathf.Clamp01((t - 0.05f) / 0.35f);
                float ringSize = (isNew ? Mathf.Lerp(0.11f, 0.035f, EaseOut(popK)) : 0.035f) * size;
                float alpha = (isNew ? 1f : 0.85f) * end * Mathf.Clamp01(t / 0.08f);
                float angle = spin + i * TwoPi / Mathf.Max(1, level);
                var spot = transform.position + (side * Mathf.Cos(angle) + up * Mathf.Sin(angle)) * radius;
                var ringBoard = i < seedRings.Length ? seedRings[i] : null;
                if (ringBoard != null)
                {
                    ringBoard.transform.position = spot;
                    Board(ringBoard, on ? ringSize : 0f, gold, on ? alpha : 0f);
                }
                var dot = i < seedDots.Length ? seedDots[i] : null;
                if (dot != null)
                {
                    dot.transform.position = spot;
                    Board(dot, on ? ringSize * 0.45f : 0f, Color.Lerp(gold, white, 0.5f), on ? alpha : 0f);
                }
            }
        }

        private IEnumerable<Renderer> Boards()
        {
            yield return flash;
            yield return halo;
            yield return star;
            yield return rays;
            yield return shock;
            yield return ring;
            foreach (var board in seedRings) yield return board;
            foreach (var board in seedDots) yield return board;
        }

        private void FaceAll()
        {
            var eyes = Camera.main;
            if (eyes == null) return;
            Face(flash, eyes, 0f);
            Face(halo, eyes, 0f);
            Face(star, eyes, starSpin);
            Face(rays, eyes, raySpin);
            Face(shock, eyes, 0f);
            Face(ring, eyes, 0f);
            foreach (var board in seedRings) Face(board, eyes, 0f);
            foreach (var board in seedDots) Face(board, eyes, 0f);
        }

        private static void Face(Renderer board, Camera eyes, float spin)
        {
            if (board == null || !board.enabled) return;
            var away = board.transform.position - eyes.transform.position;
            if (away.sqrMagnitude < 1e-8f) return;
            board.transform.rotation = Quaternion.LookRotation(away, eyes.transform.up) * Quaternion.Euler(0f, 0f, spin);
        }

        // A billboard at a size (metres across) and colour; nothing at 0.
        private void Board(Renderer board, float metres, Color colour, float alpha, float spin = 0f)
        {
            if (board == null) return;
            bool on = metres > 0.001f && alpha > 0.01f;
            board.enabled = on;
            if (!on) return;
            board.transform.localScale = Vector3.one * metres;
            colour.a = Mathf.Clamp01(alpha);
            board.GetPropertyBlock(block);
            block.SetColor(BaseColor, colour);
            board.SetPropertyBlock(block);
        }

        private static float EaseOut(float x) => 1f - (1f - x) * (1f - x);
        private static float Smooth(float x) => x * x * (3f - 2f * x);

        private void OnDestroy()
        {
            if (hand != null && made.TryGetValue(hand, out var flash) && flash == this) made.Remove(hand);
        }
    }
}
