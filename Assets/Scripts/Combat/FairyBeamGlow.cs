using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// The two-hand beam's look (Fairy Beam; user 2026-12-04: "let it start weak, but end up really flashy in the end
    /// when it fully charged"). One prefab (Prefabs/Player/Fairy_Beam_Glow, made by Tools > 429 Game > Player > Build
    /// Fairy Hands):
    /// - Charging (Show Charge): a faint green spark that grows slowly at first (it follows charge x charge): a hot core
    ///   turning from green to white, a soft halo breathing faster as it fills, motes of light drawn into it, sparkles
    ///   circling it from half way, crackling sparks near the end, a lens star from 70%; at full a pop (flash, burst of
    ///   sparks) and then it keeps flashing: rays turning behind it, rings pulsing out, the light flickering.
    /// - Firing (Show Beam): a green beam with a white-hot core line inside it (both wider and brighter the more it was
    ///   charged), sparks along it, a flare where it leaves the hands and one where it hits.
    /// - Sounds (user 2026-12-04: "make the beam sound flashier too"): a hum rising with the charge, a throbbing crackle
    ///   when full, a pop at full (and overdrive), the shot, the beam's roar, a zap at the hit on every damage tick, and a
    ///   power-down as it fades (Audio/SFX/fairy_beam_*; ElevenLabs prompts in Exports/Audio/FAIRY_BEAM_PROMPTS.md).
    /// Billboards are quads turned to the eyes every frame; their colour is set per renderer (_BaseColor). No buzz.
    /// </summary>
    [DisallowMultipleComponent]
    public class FairyBeamGlow : MonoBehaviour
    {
        [Header("Billboards (turned to the eyes)")]
        [SerializeField] private Renderer core;
        [SerializeField] private Renderer halo;
        [SerializeField] private Renderer star;
        [SerializeField] private Renderer rays;
        [SerializeField] private Renderer ring;
        [SerializeField] private Renderer flash;
        [SerializeField] private Renderer impact;
        [Tooltip("Full charge only: a fat gold star and gold rays turning the other way, and the shockwave ring of a pop.")]
        [SerializeField] private Renderer star2;
        [SerializeField] private Renderer rays2;
        [SerializeField] private Renderer shock;

        [Header("Particles")]
        [Tooltip("Motes of light drawn into the ball while it charges.")]
        [SerializeField] private ParticleSystem motes;
        [Tooltip("Sparkles circling the ball (from half charged).")]
        [SerializeField] private ParticleSystem orbit;
        [Tooltip("Short crackling sparks (near full, and all the time when full).")]
        [SerializeField] private ParticleSystem crackle;
        [Tooltip("The burst when it's fully charged.")]
        [SerializeField] private ParticleSystem pop;
        [Tooltip("Sparks along the fired beam.")]
        [SerializeField] private ParticleSystem beamSparks;

        [Header("Light and beam")]
        [SerializeField] private Light lamp;
        [SerializeField] private LineRenderer outerLine;
        [SerializeField] private LineRenderer coreLine;
        [Header("Fired beam extras (user 2026-12-04: \"make the beam itself flashier too\")")]
        [Tooltip("A wide soft glow round the beam, thin at the hands.")]
        [SerializeField] private LineRenderer auraLine;
        [Tooltip("Two thin lines twisting round the beam (from 60% charge), gold and mint.")]
        [SerializeField] private LineRenderer spiralA;
        [SerializeField] private LineRenderer spiralB;
        [Tooltip("Bright blobs racing down the beam.")]
        [SerializeField] private ParticleSystem pulses;
        [Tooltip("Sparks spraying back where it hits, and a light there.")]
        [SerializeField] private ParticleSystem impactSparks;
        [SerializeField] private Light impactLamp;
        [Tooltip("Rings shooting out of the hands along the beam (they face along it, not the eyes).")]
        [SerializeField] private Renderer[] muzzleRings = System.Array.Empty<Renderer>();
        [Header("Impact (user 2026-12-04: \"make the impact flashier too\")")]
        [Tooltip("Billboards where the beam hits: a big soft halo, a white-hot core, green and gold rays turning both ways, " +
                 "and rings pulsing out.")]
        [SerializeField] private Renderer impactHalo;
        [SerializeField] private Renderer impactCore;
        [SerializeField] private Renderer impactRays;
        [SerializeField] private Renderer impactRays2;
        [SerializeField] private Renderer[] impactRings = System.Array.Empty<Renderer>();
        [Tooltip("A spiky splash spreading flat over the surface it hits.")]
        [SerializeField] private Renderer surfaceRing;
        [Tooltip("Gold embers floating up from the hit, and lightning arcs (a burst on every damage tick).")]
        [SerializeField] private ParticleSystem impactEmbers;
        [SerializeField] private ParticleSystem impactArcs;
        [Tooltip("Scales everything at the hit (1 = as made). Close to the eyes (under 1.5 m) it gets smaller by itself.")]
        [Range(0.3f, 2f)]
        [SerializeField] private float impactSize = 1f;

        [Header("Seed Power (user 2026-12-04)")]
        [Tooltip("One gold ring (a bright dot in it) per seed piece picked up since the last HEE HEE: circling the charging " +
                 "ball, and the hands while it fires.")]
        [SerializeField] private Renderer[] seedRings = System.Array.Empty<Renderer>();
        [SerializeField] private Renderer[] seedDots = System.Array.Empty<Renderer>();

        [Header("Size and colours")]
        [Tooltip("Scales the big flashy parts near the eyes (lens star, rays, rings, the full-charge flash, the muzzle while " +
                 "firing): 1 = as made. The ball sits about 40 cm from the eyes, so too big covers the view.")]
        [Range(0.3f, 2f)]
        [SerializeField] private float flashSize = 1f;
        [SerializeField] private Color green = new Color(0.45f, 1f, 0.55f);
        [SerializeField] private Color white = new Color(0.92f, 1f, 0.94f);
        [SerializeField] private Color gold = new Color(1f, 0.86f, 0.45f);

        [Header("Sounds (user 2026-12-04: \"make the beam sound flashier too\")")]
        [Tooltip("Loops: the hum while it charges (higher and louder as it fills), the crackle while it's full (louder and " +
                 "faster in overdrive), the beam while it shines (louder and deeper the more it was charged).")]
        [SerializeField] private AudioClip chargeLoop;
        [SerializeField] private AudioClip fullLoop;
        [SerializeField] private AudioClip beamLoop;
        [Tooltip("One-shots: the full-charge pop (again, higher, in overdrive), the shot, a zap where it hits on every damage " +
                 "tick (one of these at random), the beam dying away (also a short fizzle when a good charge is dropped).")]
        [SerializeField] private AudioClip popSound;
        [SerializeField] private AudioClip fireSound;
        [SerializeField] private AudioClip[] zapSounds = System.Array.Empty<AudioClip>();
        [SerializeField] private AudioClip endSound;
        [Tooltip("All the beam's sounds (1 = as made).")]
        [Range(0f, 1f)]
        [SerializeField] private float volume = 1f;

        private const float TwoPi = Mathf.PI * 2f;
        // One-shot speakers (the pop, the shot, zaps, the end); they live outside the glow so hiding it doesn't cut them.
        private const int ShotSpeakers = 8;
        private const int MaxSpiralPoints = 400;
        // How fast the blobs race down the beam (metres per second).
        private const float PulseSpeed = 20f;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static Mesh quad;

        private MaterialPropertyBlock block;
        private bool wasFull;
        private float fullAt = -10f;
        private float starSpin, raySpin, impactSpin, star2Spin, ray2Spin;
        private float shockAt = -10f;
        private float popAt = -10f, impactRaySpin, impactRay2Spin;
        private bool overdrive;
        private ParticleSystemRenderer crackleLook;
        private readonly Vector3[] spiralPoints = new Vector3[MaxSpiralPoints];
        private float crackleLength = 4f;

        private enum Mode { None, Charge, Beam }
        private Mode mode;
        private float lastCharge, lastPower;
        private bool ended;
        private AudioSource humSpeaker, fullSpeaker, beamSpeaker;
        private AudioSource[] shotSpeakers;
        private GameObject shotHolder;
        private int nextSpeaker;
        private float seedSpin;
        // The run's sweet colour (Wear Sweets), instead of these three of its own.
        private PalmTint tint;
        private Color ownGreen, ownWhite, ownGold;
        private LineRenderer edgeLine;
        private Renderer edgeBall;

        /// <summary>It has its own sounds (Fairy Beam then plays none of its old shot and hit sounds).</summary>
        public bool HasSounds => fireSound != null;

        /// <summary>
        /// Scales the charging ball (core, halo, the flashy parts, the seed rings) of this copy, set while the game runs:
        /// 1 = the two-hand beam's. The Magic Bow's charging arrow uses a smaller copy (user 2026-12-07: the arrow lights
        /// up with the same power).
        /// </summary>
        public float SizeTimes { get; set; } = 1f;

        /// <summary>
        /// The player's palm power (Fairy Beam) has the colour of the sweet eaten most this run (Palm Colours). The Magic Bow's
        /// copy never asks for it: its arrow keeps the green.
        /// </summary>
        public void WearSweets()
        {
            if (tint != null) return;
            (ownGreen, ownWhite, ownGold) = (green, white, gold);
            tint = new PalmTint(gameObject);
            var set = PalmColourSettings.Instance;
            if (set != null && set.edgeLine != null && outerLine != null)
            {
                edgeLine = Instantiate(outerLine, transform);
                edgeLine.name = "Edge";
                edgeLine.sharedMaterial = set.edgeLine;
                edgeLine.enabled = false;
            }
            if (set != null && set.edgeSoft != null && halo != null)
            {
                edgeBall = Instantiate(halo, transform);
                edgeBall.name = "Edge Ball";
                edgeBall.sharedMaterial = set.edgeSoft;
                edgeBall.enabled = false;
            }
            if (isActiveAndEnabled) OnEnable();
        }

        private void OnEnable()
        {
            if (tint == null) return;
            tint.Listen();
            Recolour();
        }

        private void OnDisable() => tint?.Stop();

        private void Recolour()
        {
            (green, white, gold) = tint.Coloured ? (tint.Now.main, tint.Now.hot, tint.Now.light) : (ownGreen, ownWhite, ownGold);
        }

        // White on snow: a faint grey edge behind the ball and the beam (nothing with a colour).
        private void Edge(float ball, float ballAlpha, Vector3 from, Vector3 end, float width, float lineAlpha)
        {
            if (tint == null) return;
            var set = PalmColourSettings.Instance;
            float strength = tint.Coloured ? tint.Now.edge * set.edgeStrength : 0f;
            Board(edgeBall, ball, set.edge, ballAlpha * strength);
            SetLine(edgeLine, from, end, width, new Color(set.edge.r, set.edge.g, set.edge.b, lineAlpha * strength));
        }

        private void Awake()
        {
            humSpeaker = LoopSpeaker(chargeLoop);
            fullSpeaker = LoopSpeaker(fullLoop);
            beamSpeaker = LoopSpeaker(beamLoop);
            block = new MaterialPropertyBlock();
            foreach (var board in new[] { core, halo, star, rays, ring, flash, impact, star2, rays2, shock })
            {
                if (board != null && board.TryGetComponent(out MeshFilter filter)) filter.sharedMesh = Quad();
                if (board != null) board.enabled = false;
            }
            if (crackle != null && crackle.TryGetComponent(out crackleLook)) crackleLength = crackleLook.lengthScale;
            foreach (var muzzle in muzzleRings)
            {
                if (muzzle != null && muzzle.TryGetComponent(out MeshFilter filter)) filter.sharedMesh = Quad();
                if (muzzle != null) muzzle.enabled = false;
            }
            foreach (var board in ImpactBoards())
            {
                if (board != null && board.TryGetComponent(out MeshFilter filter)) filter.sharedMesh = Quad();
                if (board != null) board.enabled = false;
            }
            foreach (var list in new[] { seedRings, seedDots })
                foreach (var board in list)
                {
                    if (board != null && board.TryGetComponent(out MeshFilter filter)) filter.sharedMesh = Quad();
                    if (board != null) board.enabled = false;
                }
        }

        /// <summary>Everything off (and the next full charge pops again).</summary>
        public void Hide()
        {
            // The beam cut off (hands apart) before its fade: it powers down now. A good charge dropped: a short fizzle.
            if (mode == Mode.Beam && !ended) OneShot(endSound, transform.position, Mathf.Lerp(0.5f, 0.85f, lastPower), Mathf.Lerp(1.15f, 0.95f, lastPower));
            else if (mode == Mode.Charge && lastCharge >= 0.35f) OneShot(endSound, transform.position, 0.4f * lastCharge, 1.6f);
            mode = Mode.None;
            wasFull = false;
            overdrive = false;
            if (gameObject.activeSelf) gameObject.SetActive(false);
        }

        /// <summary>Out of sight for a moment, silently (a hand left the palm pose while charging); the next ShowCharge
        /// brings it back as it was (no second pop).</summary>
        public void Out()
        {
            if (gameObject.activeSelf) gameObject.SetActive(false);
        }

        /// <summary>Everything off with no dropped-charge fizzle: the charge was used (the Magic Bow shot its arrow).</summary>
        public void Release()
        {
            mode = Mode.None;
            Hide();
        }

        /// <summary>The beam's shot sound at 'at', deeper and louder the more charged (the Magic Bow's charged arrow).</summary>
        public void ShotSound(Vector3 at, float power)
        {
            power = Mathf.Clamp01(power);
            OneShot(fireSound, at, Mathf.Lerp(0.35f, 0.85f, power), Mathf.Lerp(1.3f, 1f, power));
        }

        /// <summary>One of the beam's zaps at 'at' (a charged arrow's hit), louder the more charged.</summary>
        public void Zap(Vector3 at, float power)
        {
            if (zapSounds == null || zapSounds.Length == 0) return;
            power = Mathf.Clamp01(power);
            OneShot(zapSounds[Random.Range(0, zapSounds.Length)], at, Mathf.Lerp(0.45f, 0.9f, power), Random.Range(0.9f, 1.15f));
        }

        /// <summary>The charging ball at 'at': 'charge' 0 to 1 (weak to flashy); 'full' once fully charged.</summary>
        public void ShowCharge(Vector3 at, float charge, bool full)
        {
            Show(at);
            float t = Time.time;
            charge = Mathf.Clamp01(charge);
            // Weak for a long while, then fast: most of the show is in the last part.
            float e = charge * charge;
            // This copy's size (the Magic Bow's arrow is smaller than the two-hand beam's ball).
            float bs = Mathf.Max(0.05f, SizeTimes), fs = flashSize * bs;
            float pulse = 1f + Mathf.Lerp(0.03f, 0.2f, e) * Mathf.Sin(t * Mathf.Lerp(2f, 9f, charge) * TwoPi);
            if (full && !wasFull)
            {
                fullAt = t;
                overdrive = false;
                Pop();
            }
            if (!full) overdrive = false;
            wasFull = full;
            float sinceFull = t - fullAt;
            // Full (user 2026-12-04: "make the full charge even flashier"): it throbs like a heartbeat, faster and harder the
            // longer it's held (overdrive over 1.5 s, then a second pop), shimmering white and gold.
            float over = full ? Mathf.Clamp01(sinceFull / 1.5f) : 0f;
            if (full && over >= 1f && !overdrive)
            {
                overdrive = true;
                Pop();
            }
            float beatEvery = Mathf.Lerp(0.42f, 0.24f, over);
            float beatPhase = full ? (sinceFull % beatEvery) / beatEvery : 1f;
            float beat = full ? Mathf.Exp(-beatPhase * 6f) : 0f;
            var hot = full ? Color.Lerp(white, gold, 0.35f * (0.5f + 0.5f * Mathf.Sin(t * 5f))) : Color.Lerp(green, white, e);

            Board(core, Mathf.Lerp(0.015f, 0.075f, e) * bs * pulse * (1f + 0.5f * beat), hot, Mathf.Lerp(0.35f, 1f, charge));
            Board(halo, Mathf.Lerp(0.04f, 0.22f, e) * bs * pulse * (1f + 0.35f * beat), green, full ? 0.8f + 0.2f * beat : Mathf.Lerp(0.15f, 0.75f, e));
            float starShare = Mathf.InverseLerp(0.7f, 1f, charge);
            starSpin += Time.deltaTime * (full ? 140f + 120f * over : 60f);
            Board(star, Mathf.Lerp(0.08f, 0.32f, starShare) * fs * (full ? (1f + 0.25f * Mathf.Sin(t * 14f)) * (1f + 0.3f * beat) : 1f), hot, starShare * 0.9f, starSpin);
            star2Spin -= Time.deltaTime * (90f + 90f * over);
            Board(star2, full ? 0.26f * fs * (1f + 0.2f * Mathf.Sin(t * 11f)) * (1f + 0.25f * beat) : 0f, gold, full ? 0.5f + 0.2f * beat : 0f, star2Spin);
            raySpin -= Time.deltaTime * (30f + 60f * over);
            Board(rays, 0.4f * fs * (1f + 0.1f * Mathf.Sin(t * 9f)), green, full ? 0.55f + 0.25f * beat : 0f, raySpin);
            ray2Spin += Time.deltaTime * (45f + 70f * over);
            Board(rays2, 0.34f * fs * (1f + 0.12f * Mathf.Sin(t * 7f)), gold, full ? 0.35f + 0.2f * beat : 0f, ray2Spin);
            // A ring pulses out on every beat.
            Board(ring, full ? Mathf.Lerp(0.06f, 0.42f, beatPhase) * fs : 0f, white, full ? (1f - beatPhase) * 0.85f : 0f);
            // The pop's flash, and a small one on every beat.
            float popFlash = full ? 1f - Mathf.Clamp01(Mathf.Min(sinceFull, t - shockAt) / 0.3f) : 0f;
            float flashAlpha = Mathf.Max(popFlash, 0.45f * beat);
            Board(flash, (popFlash > 0.45f * beat ? Mathf.Lerp(0.6f, 0.2f, popFlash) : 0.3f) * fs, white, full ? flashAlpha : 0f);
            // The pop's spiky shockwave, flying out fast.
            float shockK = Mathf.Clamp01((t - shockAt) / 0.35f);
            Board(shock, full ? Mathf.Lerp(0.1f, 0.75f, shockK) * fs : 0f, Color.Lerp(white, gold, 0.4f), full ? (1f - shockK) * 0.9f : 0f, shockK * 40f);
            Board(impact, 0f, white, 0f);

            Rate(motes, Mathf.Lerp(3f, 70f, e));
            Rate(orbit, full ? 90f : Mathf.Lerp(0f, 45f, Mathf.InverseLerp(0.35f, 1f, charge)));
            Orbit(full ? 13f : 7f);
            Rate(crackle, full ? Mathf.Lerp(60f, 110f, over) : Mathf.Lerp(0f, 12f, Mathf.InverseLerp(0.75f, 1f, charge)));
            Lightning(full ? Mathf.Lerp(6f, 10f, over) : crackleLength, full ? 1.8f : 1f);
            Rate(beamSparks, 0f);
            Lamp(full ? (4f + 2f * beat + 1.5f * over) * Flicker(t) : Mathf.Lerp(0.15f, 3.5f, e), full ? 4.5f : Mathf.Lerp(0.6f, 3.2f, charge));
            if (outerLine != null) outerLine.enabled = false;
            if (coreLine != null) coreLine.enabled = false;
            Edge(Mathf.Lerp(0.05f, 0.28f, e) * bs * pulse, Mathf.Lerp(0.3f, 1f, e), at, at, 0f, 0f);
            BeamExtrasOff();
            // Seed Power: its gold rings circle the ball (round it as the eyes see it), faster as it fills.
            var eyes = Camera.main;
            SeedRings(at, eyes != null ? at - eyes.transform.position : Vector3.forward,
                Mathf.Lerp(0.05f, 0.09f, e) * bs * (1f + 0.12f * beat), full ? 6f + 3f * over : Mathf.Lerp(1.5f, 4f, charge),
                0.03f * bs * (1f + 0.2f * beat), Mathf.Lerp(0.45f, 0.95f, charge));

            // A hum rising from a whisper (pitch and volume with the charge); full: a throbbing crackle on top, louder and
            // faster in overdrive, the hum up high.
            mode = Mode.Charge;
            lastCharge = charge;
            Loop(humSpeaker, full ? 0.4f : Mathf.Lerp(0.06f, 0.5f, e), full ? 1.5f + 0.15f * over + 0.03f * Mathf.Sin(t * 30f) : Mathf.Lerp(0.7f, 1.45f, charge));
            Loop(fullSpeaker, full ? Mathf.Lerp(0.55f, 0.9f, over) * (0.85f + 0.15f * beat) : 0f, Mathf.Lerp(1f, 1.3f, over));
            Loop(beamSpeaker, 0f, 1f);
        }

        /// <summary>
        /// The fired beam from 'from' to 'end' ('hit': something is in it there); 'power' = the charge it was fired with,
        /// 'fade' 1 down to 0 as it ends, 'width' = its full width (metres), 'normal' = the hit surface's (towards the hands).
        /// </summary>
        public void ShowBeam(Vector3 from, Vector3 end, bool hit, float power, float fade, float width, Vector3 normal = default)
        {
            Show(from);
            float t = Time.time;
            power = Mathf.Clamp01(power);
            fade = Mathf.Clamp01(fade);
            float flicker = 1f + 0.15f * Mathf.Sin(t * 45f) + 0.05f * Mathf.Sin(t * 97f);
            float pulse = 1f + 0.12f * Mathf.Sin(t * 22f);
            float big = power * power;

            Board(core, Mathf.Lerp(0.05f, 0.12f, big) * pulse, white, Mathf.Lerp(0.7f, 1f, power) * Mathf.Lerp(0.4f, 1f, fade));
            Board(halo, Mathf.Lerp(0.12f, 0.24f, big) * pulse, green, Mathf.Lerp(0.5f, 0.85f, power) * fade);
            starSpin += Time.deltaTime * 200f;
            float starShare = Mathf.InverseLerp(0.6f, 1f, power);
            Board(star, Mathf.Lerp(0.16f, 0.34f, starShare) * flashSize * flicker, white, starShare * 0.85f * fade, starSpin);
            raySpin -= Time.deltaTime * 45f;
            Board(rays, 0.36f * flashSize * pulse, green, power >= 0.95f ? 0.35f * fade : 0f, raySpin);
            float phase = (t % 0.3f) / 0.3f;
            Board(ring, Mathf.Lerp(0.08f, 0.32f, phase) * flashSize, white, power >= 0.9f ? (1f - phase) * 0.5f * fade : 0f);
            Board(flash, 0f, white, 0f);
            star2Spin -= Time.deltaTime * 160f;
            Board(star2, power >= 0.95f ? 0.24f * flashSize * flicker : 0f, gold, power >= 0.95f ? 0.45f * fade : 0f, star2Spin);
            ray2Spin += Time.deltaTime * 70f;
            Board(rays2, 0.3f * flashSize * pulse, gold, power >= 0.95f ? 0.25f * fade : 0f, ray2Spin);
            Board(shock, 0f, white, 0f);
            Orbit(7f);
            Lightning(crackleLength, 1f);

            var line = end - from;
            float length = line.magnitude;
            impactSpin += Time.deltaTime * 260f;
            if (impact != null)
            {
                Board(impact, hit ? Mathf.Lerp(0.2f, 0.5f, big) * flicker * (1f + 0.6f * PopNow(t)) * ImpactScale(end) : 0f, white, hit ? 0.9f * fade : 0f, impactSpin);
                impact.transform.position = end;
            }

            float outerWidth = width * Mathf.Lerp(0.6f, 1.3f, power) * flicker * Mathf.Lerp(0.3f, 1f, fade);
            SetLine(outerLine, from, end, outerWidth, new Color(green.r, green.g, green.b, Mathf.Lerp(0.55f, 1f, power)));
            SetLine(coreLine, from, end, outerWidth * 0.33f, new Color(white.r, white.g, white.b, Mathf.Lerp(0.3f, 1f, power) * fade));
            Edge(Mathf.Lerp(0.16f, 0.3f, big) * pulse, fade, from, end, outerWidth * 1.7f, fade);
            BeamExtras(from, end, hit, power, fade, outerWidth, t);
            Impact(from, end, hit, power, fade, normal, t);
            // Seed Power: its gold rings whirl round the beam where it leaves the hands.
            SeedRings(from, line, outerWidth * 0.5f + 0.03f, 9f, 0.035f, 0.9f * fade);

            if (beamSparks != null && length > 0.01f)
            {
                var sparks = beamSparks.transform;
                sparks.position = from + line * 0.5f;
                sparks.rotation = Quaternion.LookRotation(line / length);
                var shape = beamSparks.shape;
                shape.scale = new Vector3(outerWidth, outerWidth, length);
                Rate(beamSparks, 8f * length * Mathf.Lerp(0.3f, 1.8f, power) * fade);
            }
            Rate(motes, 0f);
            Rate(orbit, 20f * power);
            Rate(crackle, power >= 0.9f ? 25f : 0f);
            Lamp(Mathf.Lerp(1.5f, 4f, big) * Flicker(t) * Mathf.Lerp(0.3f, 1f, fade), 3f);

            // The shot (deeper the more it was charged), then the beam's roar at the hands (the zaps are at the hit);
            // it powers down as it starts to fade.
            if (mode != Mode.Beam)
            {
                mode = Mode.Beam;
                ended = false;
                OneShot(fireSound, from, Mathf.Lerp(0.6f, 1f, power), Mathf.Lerp(1.15f, 0.92f, power));
            }
            lastPower = power;
            Loop(humSpeaker, 0f, 1f);
            Loop(fullSpeaker, 0f, 1f);
            Loop(beamSpeaker, Mathf.Lerp(0.35f, 0.8f, power) * Mathf.Lerp(0.1f, 1f, fade),
                Mathf.Lerp(1.2f, 0.88f, power) * Mathf.Lerp(0.8f, 1f, fade) * (1f + 0.02f * Mathf.Sin(t * 13f)));
            if (fade < 0.98f && !ended)
            {
                ended = true;
                OneShot(endSound, from, Mathf.Lerp(0.5f, 0.85f, power), Mathf.Lerp(1.15f, 0.95f, power));
            }
        }

        private void Show(Vector3 at)
        {
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            transform.position = at;
            if (tint != null && tint.Step()) Recolour();
        }

        // Billboards face the eyes, after everything has moved.
        private void LateUpdate()
        {
            var eyes = Camera.main;
            if (eyes == null) return;
            Face(core, eyes, 0f);
            Face(halo, eyes, 0f);
            Face(edgeBall, eyes, 0f);
            Face(star, eyes, starSpin);
            Face(rays, eyes, raySpin);
            Face(ring, eyes, 0f);
            Face(flash, eyes, 0f);
            Face(impact, eyes, impactSpin);
            Face(star2, eyes, star2Spin);
            Face(rays2, eyes, ray2Spin);
            Face(shock, eyes, 0f);
            Face(impactHalo, eyes, 0f);
            Face(impactCore, eyes, 0f);
            Face(impactRays, eyes, impactRaySpin);
            Face(impactRays2, eyes, impactRay2Spin);
            foreach (var ringBoard in impactRings) Face(ringBoard, eyes, 0f);
            foreach (var seed in seedRings) Face(seed, eyes, 0f);
            foreach (var seed in seedDots) Face(seed, eyes, 0f);
        }

        // One gold ring (a bright dot in it) per piece of Seed Power, evenly round 'at' in the plane across 'axis',
        // turning at 'speed' (radians a second); none without Seed Power.
        private void SeedRings(Vector3 at, Vector3 axis, float radius, float speed, float size, float alpha)
        {
            int count = SeedPower.Level;
            seedSpin += Time.deltaTime * speed;
            axis = axis.sqrMagnitude > 1e-6f ? axis.normalized : Vector3.forward;
            var side = Vector3.Cross(axis, Vector3.up);
            if (side.sqrMagnitude < 1e-4f) side = Vector3.Cross(axis, Vector3.right);
            side.Normalize();
            var up = Vector3.Cross(side, axis);
            for (int i = 0; i < Mathf.Max(seedRings.Length, seedDots.Length); i++)
            {
                bool on = i < count;
                float angle = seedSpin + i * TwoPi / Mathf.Max(1, count);
                var spot = at + (side * Mathf.Cos(angle) + up * Mathf.Sin(angle)) * radius;
                float twinkle = 1f + 0.15f * Mathf.Sin(Time.time * 7f + i * 1.7f);
                var ringBoard = i < seedRings.Length ? seedRings[i] : null;
                if (ringBoard != null)
                {
                    ringBoard.transform.position = spot;
                    Board(ringBoard, on ? size * twinkle : 0f, gold, on ? alpha : 0f);
                }
                var dot = i < seedDots.Length ? seedDots[i] : null;
                if (dot != null)
                {
                    dot.transform.position = spot;
                    Board(dot, on ? size * 0.45f * twinkle : 0f, Color.Lerp(gold, white, 0.5f), on ? alpha : 0f);
                }
            }
        }

        private static void Face(Renderer board, Camera eyes, float spin)
        {
            if (board == null || !board.enabled) return;
            var away = board.transform.position - eyes.transform.position;
            if (away.sqrMagnitude < 1e-8f) return;
            board.transform.rotation = Quaternion.LookRotation(away, eyes.transform.up) * Quaternion.Euler(0f, 0f, spin);
        }

        // A billboard at a size (metres across) and colour; nothing at 0.
        private void Board(Renderer board, float size, Color colour, float alpha, float spin = 0f)
        {
            if (board == null) return;
            bool on = size > 0.001f && alpha > 0.01f;
            board.enabled = on;
            if (!on) return;
            board.transform.localScale = Vector3.one * size;
            colour.a = Mathf.Clamp01(alpha);
            board.GetPropertyBlock(block);
            block.SetColor(BaseColor, colour);
            board.SetPropertyBlock(block);
        }

        private static void SetLine(LineRenderer line, Vector3 from, Vector3 end, float width, Color colour)
        {
            if (line == null) return;
            line.enabled = width > 0.001f && colour.a > 0.01f;
            if (!line.enabled) return;
            line.positionCount = 2;
            line.SetPosition(0, from);
            line.SetPosition(1, end);
            line.widthMultiplier = width;
            line.startColor = line.endColor = colour;
        }

        private static void Rate(ParticleSystem system, float perSecond)
        {
            if (system == null) return;
            var emission = system.emission;
            emission.rateOverTime = Mathf.Max(0f, perSecond);
            if (perSecond > 0f && !system.isPlaying) system.Play();
        }

        // The fired beam's extras, all bigger and brighter the more it was charged: a soft aura, two twisting spirals,
        // blobs racing down it, rings shooting out of the hands, and sparks plus a light where it hits.
        private void BeamExtras(Vector3 from, Vector3 end, bool hit, float power, float fade, float width, float t)
        {
            var line = end - from;
            float length = line.magnitude;
            if (length < 0.05f)
            {
                BeamExtrasOff();
                return;
            }
            var dir = line / length;
            float big = power * power;
            var shimmer = Color.Lerp(green, gold, 0.25f + 0.25f * Mathf.Sin(t * 6f));

            // Aura: wide and soft, thin where it leaves the hands (its width curve), pulsing.
            float auraPulse = 1f + 0.15f * Mathf.Sin(t * 18f) + 0.08f * Mathf.Sin(t * 41f);
            SetLine(auraLine, from, end, width * Mathf.Lerp(1.8f, 2.8f, big) * auraPulse,
                new Color(shimmer.r, shimmer.g, shimmer.b, Mathf.Lerp(0.12f, 0.35f, power) * fade));

            // Spirals: from 60% charge, twisting round the beam and turning as it fires.
            float spiralShare = Mathf.InverseLerp(0.6f, 1f, power);
            float radius = width * Mathf.Lerp(0.5f, 0.9f, big);
            Spiral(spiralA, from, dir, length, radius, t * 14f, gold, spiralShare * 0.9f * fade, width * 0.12f);
            Spiral(spiralB, from, dir, length, radius, t * 14f + Mathf.PI, white, spiralShare * 0.8f * fade, width * 0.1f);

            // Blobs racing down to the target.
            if (pulses != null)
            {
                pulses.transform.SetPositionAndRotation(from, Quaternion.LookRotation(dir));
                var main = pulses.main;
                main.startSpeed = PulseSpeed;
                main.startLifetime = Mathf.Max(0.05f, length / PulseSpeed);
                float blob = width * Mathf.Lerp(0.5f, 1.1f, big);
                main.startSize = new ParticleSystem.MinMaxCurve(0.6f * blob, blob);
                Rate(pulses, Mathf.Lerp(5f, 22f, power) * fade);
            }

            // Rings shooting out of the hands, one after another, growing and fading.
            for (int i = 0; i < muzzleRings.Length; i++)
            {
                var muzzle = muzzleRings[i];
                if (muzzle == null) continue;
                float phase = Mathf.Repeat(t * 2.2f + i / (float)muzzleRings.Length, 1f);
                float reach = Mathf.Min(1.6f, length);
                muzzle.transform.SetPositionAndRotation(from + dir * (0.15f + phase * reach), Quaternion.LookRotation(dir));
                float alpha = (1f - phase) * Mathf.Lerp(0.25f, 0.75f, power) * fade;
                RingBoard(muzzle, Mathf.Lerp(0.12f, 0.5f, phase) * Mathf.Lerp(0.6f, 1f, power) * flashSize, Color.Lerp(white, gold, phase * 0.5f), alpha);
            }

            // Where it hits: sparks spraying back and a light on the target.
            if (impactSparks != null)
            {
                impactSparks.transform.SetPositionAndRotation(end, Quaternion.LookRotation(-dir));
                Rate(impactSparks, hit ? Mathf.Lerp(25f, 110f, power) * fade : 0f);
            }
            if (impactLamp != null)
            {
                impactLamp.transform.position = end - dir * 0.25f;
                impactLamp.intensity = hit ? Mathf.Lerp(1.5f, 6f, big) * Flicker(t) * (1f + PopNow(t)) * fade : 0f;
                impactLamp.range = 4f;
            }
        }

        private void BeamExtrasOff()
        {
            if (auraLine != null) auraLine.enabled = false;
            if (spiralA != null) spiralA.enabled = false;
            if (spiralB != null) spiralB.enabled = false;
            Rate(pulses, 0f);
            Rate(impactSparks, 0f);
            if (impactLamp != null) impactLamp.intensity = 0f;
            foreach (var muzzle in muzzleRings)
                if (muzzle != null) muzzle.enabled = false;
            ImpactOff();
        }

        // A thin line twisting round the beam: small at the hands, full radius past half a metre.
        private void Spiral(LineRenderer spiral, Vector3 from, Vector3 dir, float length, float radius, float turn, Color colour,
            float alpha, float lineWidth)
        {
            if (spiral == null) return;
            if (alpha <= 0.01f || length < 0.3f)
            {
                spiral.enabled = false;
                return;
            }
            var side = Vector3.Cross(dir, Vector3.up);
            if (side.sqrMagnitude < 1e-4f) side = Vector3.Cross(dir, Vector3.right);
            side.Normalize();
            var up = Vector3.Cross(side, dir);
            // About 20 points a turn, so it reads as a smooth twist (8 looked like a zigzag).
            int count = Mathf.Clamp(Mathf.CeilToInt(length * 26f), 24, MaxSpiralPoints);
            const float turnsPerMetre = 1.2f;
            for (int i = 0; i < count; i++)
            {
                float s = length * i / (count - 1);
                float r = radius * Mathf.SmoothStep(0.15f, 1f, Mathf.Clamp01(s / 0.6f));
                float a = s * turnsPerMetre * TwoPi - turn;
                spiralPoints[i] = from + dir * s + (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * r;
            }
            spiral.enabled = true;
            spiral.positionCount = count;
            spiral.SetPositions(spiralPoints);
            spiral.widthMultiplier = lineWidth;
            colour.a = Mathf.Clamp01(alpha);
            spiral.startColor = spiral.endColor = colour;
        }

        // A ring quad facing along the beam (not the eyes).
        private void RingBoard(Renderer board, float size, Color colour, float alpha)
        {
            bool on = size > 0.001f && alpha > 0.01f;
            board.enabled = on;
            if (!on) return;
            board.transform.localScale = Vector3.one * size;
            colour.a = Mathf.Clamp01(alpha);
            board.GetPropertyBlock(block);
            block.SetColor(BaseColor, colour);
            board.SetPropertyBlock(block);
        }

        /// <summary>A damage tick landed at 'at' (Fairy Beam): the impact flashes bigger and throws lightning and embers.</summary>
        public void ImpactPop(Vector3 at, float power)
        {
            popAt = Time.time;
            power = Mathf.Clamp01(power);
            if (zapSounds != null && zapSounds.Length > 0)
                OneShot(zapSounds[Random.Range(0, zapSounds.Length)], at, Mathf.Lerp(0.45f, 0.8f, power), Random.Range(0.9f, 1.15f));
            if (impactArcs != null)
            {
                impactArcs.transform.position = at;
                impactArcs.Emit(Mathf.RoundToInt(Mathf.Lerp(10f, 28f, power)));
            }
            if (impactEmbers != null)
            {
                impactEmbers.transform.position = at;
                impactEmbers.Emit(Mathf.RoundToInt(Mathf.Lerp(3f, 8f, power)));
            }
        }

        // Right after a damage tick: 1, down to 0 in 0.18 s.
        private float PopNow(float t) => 1f - Mathf.Clamp01((t - popAt) / 0.18f);

        // Impact Size, smaller when the hit is close to the eyes.
        private float ImpactScale(Vector3 at)
        {
            var eyes = Camera.main;
            float near = eyes != null ? Mathf.Clamp01(Vector3.Distance(eyes.transform.position, at) / 1.5f) : 1f;
            return impactSize * Mathf.Max(0.25f, near);
        }

        private System.Collections.Generic.IEnumerable<Renderer> ImpactBoards()
        {
            yield return impactHalo;
            yield return impactCore;
            yield return impactRays;
            yield return impactRays2;
            yield return surfaceRing;
            foreach (var ringBoard in impactRings) yield return ringBoard;
        }

        // Where the beam hits (by the shot's charge): halo, hot core, rays both ways, rings pulsing out, a splash spreading
        // over the surface, embers and lightning, all a little flash bigger on every damage tick.
        private void Impact(Vector3 from, Vector3 end, bool hit, float power, float fade, Vector3 normal, float t)
        {
            var line = end - from;
            if (!hit || line.sqrMagnitude < 1e-4f)
            {
                ImpactOff();
                return;
            }
            var dir = line.normalized;
            if (normal.sqrMagnitude < 1e-6f) normal = -dir;
            normal.Normalize();
            float big = power * power;
            float scale = ImpactScale(end) * Mathf.Lerp(0.6f, 1.2f, big);
            float pop = PopNow(t);
            float flick = Flicker(t);
            // A little out of the surface, towards the hands, so it isn't cut by what it hits.
            var spot = end - dir * 0.08f;
            var shimmer = Color.Lerp(green, gold, 0.2f + 0.2f * Mathf.Sin(t * 7f));

            Place(impactHalo, spot);
            Board(impactHalo, Mathf.Lerp(0.5f, 1.1f, big) * scale * (1f + 0.12f * Mathf.Sin(t * 20f)) * (1f + 0.5f * pop), shimmer, (0.35f + 0.3f * big) * fade);
            Place(impactCore, spot);
            Board(impactCore, 0.18f * scale * flick * (1f + 0.6f * pop), white, 0.95f * fade);
            impactRaySpin += Time.deltaTime * 90f;
            Place(impactRays, spot);
            Board(impactRays, 0.9f * scale * (1f + 0.3f * pop), green, 0.5f * big * fade, impactRaySpin);
            impactRay2Spin -= Time.deltaTime * 130f;
            Place(impactRays2, spot);
            Board(impactRays2, 0.75f * scale * (1f + 0.25f * pop), gold, 0.4f * big * fade, impactRay2Spin);
            for (int i = 0; i < impactRings.Length; i++)
            {
                float phase = Mathf.Repeat(t * 2.2f + i / (float)impactRings.Length, 1f);
                Place(impactRings[i], spot);
                Board(impactRings[i], Mathf.Lerp(0.1f, 1.1f, phase) * scale, Color.Lerp(white, gold, phase), (1f - phase) * 0.7f * power * fade);
            }
            if (surfaceRing != null)
            {
                // Lying on the surface (facing out of it), turning slowly, spreading out again and again.
                float phase = Mathf.Repeat(t * 1.6f, 1f);
                surfaceRing.transform.SetPositionAndRotation(end + normal * 0.02f, Quaternion.LookRotation(-normal) * Quaternion.Euler(0f, 0f, t * 60f));
                RingBoard(surfaceRing, Mathf.Lerp(0.2f, 1.4f, phase) * scale, Color.Lerp(gold, white, phase), (1f - phase) * 0.8f * power * fade);
            }
            if (impactEmbers != null)
            {
                impactEmbers.transform.position = spot;
                Rate(impactEmbers, Mathf.Lerp(4f, 14f, power) * fade);
            }
            if (impactArcs != null)
            {
                impactArcs.transform.position = spot;
                Rate(impactArcs, 12f * big * fade);
            }
        }

        private void ImpactOff()
        {
            foreach (var board in ImpactBoards())
                if (board != null) board.enabled = false;
            Rate(impactEmbers, 0f);
            Rate(impactArcs, 0f);
        }

        private static void Place(Renderer board, Vector3 at)
        {
            if (board != null) board.transform.position = at;
        }

        // The pop: a burst of sparks and a spiky shockwave (at full, and again at full overdrive).
        private void Pop()
        {
            shockAt = Time.time;
            if (pop != null) pop.Emit(90);
            OneShot(popSound, transform.position, overdrive ? 0.9f : 0.75f, overdrive ? 1.25f : 1f);
        }

        // A looping 3D speaker on the glow (hiding the glow silences it).
        private AudioSource LoopSpeaker(AudioClip clip)
        {
            if (clip == null) return null;
            var speaker = gameObject.AddComponent<AudioSource>();
            Speaker(speaker);
            speaker.clip = clip;
            speaker.loop = true;
            return speaker;
        }

        private static void Speaker(AudioSource speaker)
        {
            speaker.playOnAwake = false;
            speaker.spatialBlend = 1f;
            speaker.dopplerLevel = 0f;
            speaker.rolloffMode = AudioRolloffMode.Logarithmic;
            speaker.minDistance = 1f;
            speaker.maxDistance = 25f;
        }

        // 'vol' 0 stops it; otherwise it plays on at this volume and pitch.
        private void Loop(AudioSource speaker, float vol, float pitch)
        {
            if (speaker == null) return;
            vol = Mathf.Clamp01(vol * volume);
            if (vol <= 0.001f)
            {
                if (speaker.isPlaying) speaker.Stop();
                return;
            }
            speaker.volume = vol;
            speaker.pitch = pitch;
            if (!speaker.isPlaying) speaker.Play();
        }

        // A one-shot at 'at' on a free speaker (or the next one if all are busy).
        private void OneShot(AudioClip clip, Vector3 at, float vol, float pitch)
        {
            if (clip == null || vol * volume <= 0.001f) return;
            if (shotSpeakers == null)
            {
                // Next to the glow, under the same parent (the Fairy Beam, which stays on): the end sound outlives it.
                shotHolder = new GameObject("Fairy Beam Sounds");
                shotHolder.transform.SetParent(transform.parent, false);
                shotSpeakers = new AudioSource[ShotSpeakers];
                for (int i = 0; i < ShotSpeakers; i++)
                {
                    var child = new GameObject("Speaker " + i);
                    child.transform.SetParent(shotHolder.transform, false);
                    shotSpeakers[i] = child.AddComponent<AudioSource>();
                    Speaker(shotSpeakers[i]);
                }
            }
            AudioSource speaker = null;
            for (int i = 0; i < ShotSpeakers && speaker == null; i++)
            {
                var next = shotSpeakers[(nextSpeaker + i) % ShotSpeakers];
                if (next != null && !next.isPlaying) speaker = next;
            }
            if (speaker == null) speaker = shotSpeakers[nextSpeaker % ShotSpeakers];
            nextSpeaker = (nextSpeaker + 1) % ShotSpeakers;
            if (speaker == null) return;
            speaker.transform.position = at;
            speaker.clip = clip;
            speaker.volume = Mathf.Clamp01(vol * volume);
            speaker.pitch = pitch;
            speaker.Play();
        }

        private void OnDestroy()
        {
            if (shotHolder != null) Destroy(shotHolder);
        }

        private void Orbit(float speed)
        {
            if (orbit == null) return;
            var velocity = orbit.velocityOverLifetime;
            velocity.orbitalYMultiplier = speed;
        }

        // Crackles as long, fast streaks: lightning.
        private void Lightning(float length, float speed)
        {
            if (crackleLook != null) crackleLook.lengthScale = length;
            if (crackle == null) return;
            var main = crackle.main;
            main.startSpeedMultiplier = speed;
        }

        private void Lamp(float intensity, float range)
        {
            if (lamp == null) return;
            lamp.intensity = intensity;
            lamp.range = range;
        }

        private static float Flicker(float t) => 1f + 0.25f * Mathf.Sin(t * 31f) + 0.1f * Mathf.Sin(t * 67f);

        // A 1 x 1 quad facing -Z with white vertex colours (the particle shader multiplies by them). Seed Flash uses it too.
        internal static Mesh Quad()
        {
            if (quad != null) return quad;
            quad = new Mesh { name = "Fairy Beam Board" };
            quad.vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f) };
            quad.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
            quad.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            quad.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            quad.RecalculateBounds();
            quad.RecalculateNormals();
            return quad;
        }
    }
}
