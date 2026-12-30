using Game.Combat;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Game.Weapons
{
    /// <summary>
    /// A magical bow with endless arrows of light. Hold the bow in one hand; with the other, grab the glowing string
    /// (grip) and pull it back: a light arrow appears on the string, brighter the further it's drawn. Aim along the arrow
    /// and let go of the string: the arrow flies, faster (and so harder-hitting) the further it was drawn. A pull shorter
    /// than Min Draw just lets the string go. The arrow points from the hand on the string through the bow, like a real
    /// arrow, so where it points is where it goes.
    /// Only the other hand can take the string, only from close by (String Reach), and only while the bow is held; that
    /// hand can't take the bow away from the first one. Let go of the bow and the string goes slack.
    /// Fairy charge (user 2026-12-07: "when the bow is being draw and Player hold trigger, the arrow will light up the same
    /// kind of power the finger hold, charge it up and it will make the power do bigger damage"): hold a trigger while the
    /// string is drawn and the arrow lights up (fingertip light + the two-hand beam's charging ball and sounds), full after
    /// Charge Seconds; the shot does up to Charge Damage Times the damage and flies straighter (Light Arrow).
    /// Goes on the bow's root, next to its XR Grab Interactable; the string is a child XR Simple Interactable. Tools >
    /// 429 Game > Weapons > Build Magic Bow makes the whole prefab.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(XRGrabInteractable))]
    public class MagicBow : MonoBehaviour, IXRSelectFilter
    {
        [Header("Parts")]
        [Tooltip("What the drawing hand grabs: an XR Simple Interactable with a small solid collider on the string's middle.")]
        [SerializeField] private XRSimpleInteractable stringGrab;
        [Tooltip("The string's two ends, at the limb tips.")]
        [SerializeField] private Transform stringTop;
        [SerializeField] private Transform stringBottom;
        [Tooltip("Where the arrow sits on the string when it isn't drawn (the middle of the slack string).")]
        [SerializeField] private Transform nockRest;
        [Tooltip("Where the arrow passes the bow, just above the hand. The arrow points from the string through here.")]
        [SerializeField] private Transform arrowRest;
        [Tooltip("Draws the string: three points, top - nock - bottom.")]
        [SerializeField] private LineRenderer stringLine;
        [Tooltip("The arrow shown on the string while drawing (looks only). Its tail is its pivot, pointing along its Z.")]
        [SerializeField] private Transform nockedArrow;
        [Tooltip("Sparkles at the nocked arrow's tip that show at full draw.")]
        [SerializeField] private ParticleSystem fullDrawSparkles;

        [Header("Draw")]
        [Tooltip("How far back the string pulls, in metres past where it rests.")]
        [Min(0.05f)]
        [SerializeField] private float maxDraw = 0.55f;
        [Tooltip("Shorter pulls than this share of Max Draw don't shoot: the string just goes back.")]
        [Range(0f, 1f)]
        [SerializeField] private float minDraw = 0.15f;
        [Tooltip("The drawing hand can be at most this many degrees off the bow's back for the string to follow it.")]
        [Range(0f, 90f)]
        [SerializeField] private float maxAimAngle = 60f;
        [Tooltip("The other hand takes the string only when it's this close to it, in metres.")]
        [Min(0.02f)]
        [SerializeField] private float stringReach = 0.22f;

        [Header("Shoot")]
        [SerializeField] private LightArrow arrowPrefab;
        [Tooltip("Arrow speed in metres per second: x at Min Draw, y at full draw. Faster arrows hit harder.")]
        [SerializeField] private Vector2 arrowSpeed = new(18f, 50f);
        [Tooltip("At least this many seconds between two shots.")]
        [Min(0f)]
        [SerializeField] private float shotInterval = 0.15f;

        [Header("Looks")]
        [Tooltip("The nocked arrow's size: x when the string is just taken, y at full draw.")]
        [SerializeField] private Vector2 arrowGrow = new(0.8f, 1f);
        [Tooltip("Distance from the bow centreline to the shaft, mirrored for the bow hand (metres).")]
        [Min(0f)] [SerializeField] private float restSide = 0.046f;
        private Vector3 nockedScale;
        private float side;
        [Tooltip("How long the string shakes after it's let go, in seconds, and how far, in metres.")]
        [Min(0.01f)]
        [SerializeField] private float twangSeconds = 0.3f;
        [Min(0f)]
        [SerializeField] private float twangSize = 0.025f;

        [Header("Sounds")]
        [Tooltip("Loops while the string is held, louder and higher the further it's drawn.")]
        [SerializeField] private AudioSource drawSound;
        [SerializeField] private AudioSource shootSound;
        [SerializeField] private AudioClip[] shootClips = System.Array.Empty<AudioClip>();

        [Header("Fairy charge (user 2026-12-07)")]
        [Tooltip("Hold a trigger (either hand) while the string is drawn past Min Draw: the arrow lights up with the " +
                 "Fairy's power (the fingertip light and the two-hand beam's charging ball, weak at first, flashy when full) " +
                 "and is full after this many seconds. Let go of the trigger: the charge stays (it stops growing) until the " +
                 "shot; letting the bow go drops it.")]
        [Min(0.1f)]
        [SerializeField] private float chargeSeconds = 1.5f;
        [Tooltip("A fully charged arrow does this many times the damage; half charged, half way (3: x1 / x2 / x3).")]
        [Min(1f)]
        [SerializeField] private float chargeDamageTimes = 3f;
        [Tooltip("The charging ball on the arrow, as times the two-hand beam's (it sits right on the aiming line).")]
        [Range(0.2f, 1f)]
        [SerializeField] private float chargeGlowSize = 0.5f;

        private XRGrabInteractable grab;
        private IXRSelectInteractor drawHand;
        // How far the string is drawn (metres) and where the arrow points, as of the last frame.
        private float draw;
        private Vector3 aim;
        private Vector3 nock;
        private float nockedSince;
        private float lastShot = -10f;
        private float twangStart = -10f;
        private float twangAmount;
        // The Fairy charge on the nocked arrow (0-1) and its looks: the beam's charging ball (a smaller copy), the
        // fingertip light, the arrow's own colour.
        private float charge;
        private bool chargeFull;
        private FairyBeamGlow chargeGlow;
        private GameObject tipLight;
        private Light tipLamp;
        private ParticleSystem tipSparkles;
        private Vector3 tipLightScale = Vector3.one;
        private float tipLampIntensity = 1f;
        private float nockedTipZ = 0.8f;
        private Renderer[] nockedLooks = System.Array.Empty<Renderer>();
        private Color nockedColour = new(1f, 0.72f, 0.32f);
        private MaterialPropertyBlock block;
        private Fist drawFist, bowFist;
        private Vector3 stringRestLocal;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        /// <summary>The Fairy's colours (the beam's green, its white-hot core).</summary>
        public static readonly Color FairyGreen = new(0.45f, 1f, 0.55f);
        public static readonly Color FairyWhite = new(0.92f, 1f, 0.94f);

        /// <summary>How far the string is drawn now, 0 (slack) to 1 (full draw).</summary>
        public float Draw01 => drawHand != null ? draw / maxDraw : 0f;

        /// <summary>The Fairy charge on the nocked arrow now, 0 (none) to 1 (full).</summary>
        public float Charge01 => drawHand != null ? charge : 0f;

        /// <summary>A fully charged arrow's damage times (x1 uncharged).</summary>
        public float ChargeDamageTimes => chargeDamageTimes;

        /// <summary>The damage times for a charge (0-1): x1 uncharged, Charge Damage Times full.</summary>
        public float DamageTimesFor(float charged) => Mathf.Lerp(1f, chargeDamageTimes, Mathf.Clamp01(charged));

        /// <summary>The arrow's speed (metres per second) for a draw (0-1).</summary>
        public float SpeedFor(float drawn) => Mathf.Lerp(arrowSpeed.x, arrowSpeed.y, Mathf.InverseLerp(minDraw, 1f, drawn));

        /// <summary>The hand holding the bow (not the string), or none.</summary>
        public XRBaseInputInteractor BowHand
        {
            get
            {
                foreach (var interactor in grab.interactorsSelecting)
                    if (interactor is XRBaseInputInteractor hand) return hand;
                return null;
            }
        }

        public bool canProcess => isActiveAndEnabled;

        /// <summary>Its arrows also hit what stands nearer than they are long (Light Arrow). A game that looks over their way
        /// itself switches it off on its own bow.</summary>
        public bool NearHits { get; set; } = true;

        private void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            grab.selectFilters.Add(this);
            if (stringGrab != null)
            {
                stringGrab.selectFilters.Add(this);
                stringRestLocal = stringGrab.transform.localPosition;
            }
            block = new MaterialPropertyBlock();
            if (nockedArrow != null)
            {
                nockedScale = nockedArrow.localScale;
                nockedLooks = nockedArrow.GetComponentsInChildren<Renderer>(true);
                // Its tip: the furthest point of its meshes along its Z (its tail is its pivot), in its own units.
                float tip = 0f;
                foreach (var filter in nockedArrow.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (filter.sharedMesh == null) continue;
                    var b = filter.sharedMesh.bounds;
                    for (int i = 0; i < 8; i++)
                    {
                        var corner = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                        tip = Mathf.Max(tip, nockedArrow.InverseTransformPoint(filter.transform.TransformPoint(corner)).z);
                    }
                }
                if (tip > 0.05f) nockedTipZ = tip;
                foreach (var look in nockedLooks)
                {
                    var material = look.sharedMaterial;
                    if (material != null && material.HasProperty(BaseColor)) { nockedColour = material.GetColor(BaseColor); break; }
                }
            }
            ShowArrow(false);
        }

        private void OnEnable()
        {
            grab.selectEntered.AddListener(OnBowTaken);
            grab.selectExited.AddListener(OnBowLetGo);
            if (stringGrab == null) return;
            stringGrab.enabled = grab.isSelected;
            stringGrab.selectEntered.AddListener(OnStringTaken);
            stringGrab.selectExited.AddListener(OnStringLetGo);
        }

        private void OnDisable()
        {
            grab.selectEntered.RemoveListener(OnBowTaken);
            grab.selectExited.RemoveListener(OnBowLetGo);
            if (stringGrab != null)
            {
                stringGrab.selectEntered.RemoveListener(OnStringTaken);
                stringGrab.selectExited.RemoveListener(OnStringLetGo);
            }
            drawHand = null;
            ShowArrow(false);
            DropCharge(false);
            if (drawSound != null) drawSound.Stop();
        }

        // The bow: only one hand at a time (the drawing hand can't take it over). The string: only another hand than
        // the one holding the bow, close to it, while the bow is held.
        public bool Process(IXRSelectInteractor interactor, IXRSelectInteractable interactable)
        {
            if (ReferenceEquals(interactable, grab))
                return !grab.isSelected || HeldBy(grab, interactor);

            if (stringGrab == null || !ReferenceEquals(interactable, stringGrab)) return true;
            if (!grab.isSelected || HeldBy(grab, interactor)) return false;
            // Holding on is always fine; taking it needs the hand right at the string.
            if (HeldBy(stringGrab, interactor)) return true;
            return (interactor.transform.position - nockRest.position).sqrMagnitude <= stringReach * stringReach;
        }

        private static bool HeldBy(IXRSelectInteractable thing, IXRSelectInteractor hand)
        {
            var hands = thing.interactorsSelecting;
            for (int i = 0; i < hands.Count; i++)
                if (ReferenceEquals(hands[i], hand)) return true;
            return false;
        }

        private void OnStringTaken(SelectEnterEventArgs args)
        {
            drawHand = args.interactorObject;
            nockedSince = Time.time;
            draw = 0f;
            DropCharge(false);
            drawFist = drawHand != null ? drawHand.transform.GetComponentInParent<Fist>() : null;
            var bowHand = BowHand;
            // A right-hand draw passes left of the riser. Lock the side for the whole draw.
            bool leftDraw = drawHand is XRBaseInputInteractor input && input.handedness != InteractorHandedness.None
                ? input.handedness == InteractorHandedness.Left
                : bowHand != null && bowHand.handedness == InteractorHandedness.Right;
            side = leftDraw ? restSide : -restSide;
            bowFist = bowHand != null ? bowHand.GetComponentInParent<Fist>() : null;
            ShowArrow(true);
            if (drawSound != null)
            {
                drawSound.volume = 0f;
                drawSound.Play();
            }
        }

        private void OnStringLetGo(SelectExitEventArgs args)
        {
            if (!ReferenceEquals(args.interactorObject, drawHand)) return;
            float drawn = draw / maxDraw;
            float charged = charge;
            drawHand = null;
            drawFist = bowFist = null;
            ShowArrow(false);
            if (drawSound != null) drawSound.Stop();
            // The string snaps back and shakes, more the further it was drawn.
            twangStart = Time.time;
            twangAmount = drawn;
            // Let go because the bow was let go (or the hand slipped off), or too short a pull: no shot, the charge fizzles.
            bool shoots = !args.isCanceled && grab.isSelected && drawn >= minDraw && Time.time - lastShot >= shotInterval;
            DropCharge(shoots);
            if (shoots) Shoot(drawn, charged);
        }

        // A trigger squeezed on either hand (the one on the string or the one holding the bow).
        private bool TriggerHeld()
        {
            float squeeze = FairyHandsSettings.Instance.Squeeze;
            return (drawFist != null && drawFist.TriggerValue >= squeeze) || (bowFist != null && bowFist.TriggerValue >= squeeze);
        }

        // The charge's looks off and the charge gone: used by a shot ('used'), or dropped (a fizzle if it was big).
        private void DropCharge(bool used)
        {
            charge = 0f;
            chargeFull = false;
            if (chargeGlow != null)
            {
                if (used) chargeGlow.Release();
                else chargeGlow.Hide();
            }
            if (tipLight != null) tipLight.SetActive(false);
            Tint(0f);
        }

        // Nobody holds the bow: its string can't be taken either, so a hand near the string finds the bow (12-30: 15-22 cm
        // behind the bow a squeeze took nothing).
        private void OnBowTaken(SelectEnterEventArgs args)
        {
            if (stringGrab != null) stringGrab.enabled = true;
        }

        // The bow was let go: the string can't stay drawn.
        private void OnBowLetGo(SelectExitEventArgs args)
        {
            if (grab.isSelected || stringGrab == null) return;
            var manager = stringGrab.interactionManager;
            if (stringGrab.isSelected && manager != null)
                for (int i = stringGrab.interactorsSelecting.Count - 1; i >= 0; i--)
                    manager.SelectCancel(stringGrab.interactorsSelecting[i], stringGrab);
            stringGrab.enabled = false;
        }

        private void Shoot(float drawn, float charged)
        {
            lastShot = Time.time;
            if (arrowPrefab != null)
                LightArrow.Shoot(arrowPrefab, nock, aim, SpeedFor(drawn), this, BowHand, charged, DamageTimesFor(charged));
            if (shootSound != null && shootClips.Length > 0)
            {
                shootSound.pitch = Random.Range(0.94f, 1.06f);
                shootSound.PlayOneShot(shootClips[Random.Range(0, shootClips.Length)], Mathf.Lerp(0.55f, 1f, drawn));
            }
            // A charged arrow leaves with the beam's shot too (deeper the more charged).
            if (charged > 0.05f && chargeGlow != null) chargeGlow.ShotSound(nock, charged);
        }

        /// <summary>A charged arrow of this bow hit at 'at': one of the beam's zaps there.</summary>
        public void ChargedHit(Vector3 at, float charged)
        {
            if (chargeGlow != null && charged > 0.05f) chargeGlow.Zap(at, charged);
        }

        // The Fairy charge this frame (the string is drawn): it grows while a trigger is held past Min Draw; the arrow's tip
        // gets the fingertip light and the beam's charging ball, its body turns from gold to the Fairy's green.
        private void UpdateCharge(float drawn)
        {
            var settings = FairyHandsSettings.Instance;
            if (drawn >= minDraw && Time.timeScale > 0f && TriggerHeld())
                charge = Mathf.Min(1f, charge + Time.deltaTime / chargeSeconds);
            if (charge <= 0f || nockedArrow == null) return;

            var tip = nockedArrow.TransformPoint(0f, 0f, nockedTipZ);
            // Full: the fingertip's full cue (the chime and its sparkles); the ball pops by itself.
            if (charge >= 1f && !chargeFull)
            {
                chargeFull = true;
                if (settings.ChargedSound != null) AudioSource.PlayClipAtPoint(settings.ChargedSound, tip, settings.ChargedVolume);
                if (tipSparkles != null) tipSparkles.Emit(20);
            }

            if (chargeGlow == null && settings.BeamGlow != null)
            {
                chargeGlow = Instantiate(settings.BeamGlow, transform);
                chargeGlow.name = "Arrow Charge Glow";
                chargeGlow.SizeTimes = chargeGlowSize;
                chargeGlow.Hide();
            }
            if (chargeGlow != null) chargeGlow.ShowCharge(tip, charge, chargeFull);

            // The fingertip light (the finger's sizes: lit, then full).
            if (tipLight == null && settings.LightPrefab != null)
            {
                tipLight = Instantiate(settings.LightPrefab, transform);
                tipLight.name = "Arrow Fairy Light";
                tipLightScale = tipLight.transform.localScale;
                tipLamp = tipLight.GetComponentInChildren<Light>(true);
                if (tipLamp != null) tipLampIntensity = tipLamp.intensity;
                foreach (var system in tipLight.GetComponentsInChildren<ParticleSystem>(true))
                    if (system.name == "Sparkles") tipSparkles = system;
            }
            if (tipLight != null)
            {
                if (!tipLight.activeSelf) tipLight.SetActive(true);
                float size = Mathf.Lerp(settings.FingerSize.x, settings.FingerSize.y, charge);
                tipLight.transform.position = tip;
                tipLight.transform.localScale = Vector3.Scale(tipLightScale, Vector3.one * size);
                if (tipLamp != null) tipLamp.intensity = tipLampIntensity * Mathf.Lerp(0.4f, 1f, charge);
            }
            Tint(charge);
        }

        // The nocked arrow's colour: its gold, turning to the Fairy's green with the charge, shimmering white-hot when full.
        private void Tint(float charged)
        {
            if (block == null || nockedLooks.Length == 0) return;
            foreach (var look in nockedLooks)
            {
                if (look == null) continue;
                if (charged <= 0f)
                {
                    look.SetPropertyBlock(null);
                    continue;
                }
                look.GetPropertyBlock(block);
                block.SetColor(BaseColor, FairyColour(nockedColour, charged, Time.time));
                look.SetPropertyBlock(block);
            }
        }

        /// <summary>An arrow's colour for a Fairy charge: 'gold' at 0, the Fairy's green, white-hot shimmer when full.</summary>
        public static Color FairyColour(Color gold, float charged, float time)
        {
            var colour = Color.Lerp(gold, FairyGreen, Mathf.Clamp01(charged * 1.4f));
            if (charged >= 1f) colour = Color.Lerp(colour, FairyWhite, 0.35f + 0.25f * Mathf.Sin(time * 14f));
            colour.a = 1f;
            return colour;
        }

        // After the hands (and the bow with them) have moved this frame.
        private void LateUpdate()
        {
            // Keep the relaxed string centred. Only the shaft contact moves sideways.
            Vector3 rest = arrowRest.position + transform.right * side;
            float restLength = Vector3.Distance(nockRest.position, rest);
            var back = -transform.forward;

            if (drawHand != null)
            {
                var pull = drawHand.transform.position - rest;
                float length = pull.magnitude;
                // The hand's direction from the arrow rest, kept within Max Aim Angle of the bow's back.
                var direction = length > 0.001f
                    ? Vector3.RotateTowards(back, pull / length, maxAimAngle * Mathf.Deg2Rad, 0f)
                    : back;
                draw = Mathf.Clamp(length - restLength, 0f, maxDraw);
                nock = rest + direction * (restLength + draw);
                aim = -direction;
            }
            else
            {
                draw = 0f;
                aim = transform.forward;
                // The slack string shakes for a moment after a shot.
                float t = (Time.time - twangStart) / twangSeconds;
                float shake = t < 1f ? Mathf.Sin(t * 28f) * (1f - t) * (1f - t) * twangSize * twangAmount : 0f;
                nock = nockRest.position + transform.forward * shake;
            }

            if (stringLine != null)
            {
                stringLine.SetPosition(0, stringTop.position);
                stringLine.SetPosition(1, nock);
                stringLine.SetPosition(2, stringBottom.position);
            }

            // The string's grab point stays in the drawing hand (2026-12-07: the hand's own rule "a squeezed trigger only
            // holds things within reach" dropped the string, so the shot, as soon as the trigger was squeezed at more than
            // ~0.4 m of draw); slack, it's back on the string.
            if (stringGrab != null)
            {
                if (drawHand != null) stringGrab.transform.position = drawHand.transform.position;
                else stringGrab.transform.localPosition = stringRestLocal;
            }

            if (drawHand == null) return;
            float drawn = draw / maxDraw;
            if (nockedArrow != null)
            {
                nockedArrow.SetPositionAndRotation(nock, Quaternion.LookRotation(aim, transform.up));
                // It pops in over a tenth of a second, then grows with the draw.
                float pop = Mathf.Clamp01((Time.time - nockedSince) / 0.1f);
                nockedArrow.localScale = nockedScale * (Mathf.Lerp(arrowGrow.x, arrowGrow.y, drawn) * pop);
            }
            UpdateCharge(drawn);
            if (fullDrawSparkles != null)
            {
                var emission = fullDrawSparkles.emission;
                emission.enabled = drawn >= 0.95f;
            }
            if (drawSound != null)
            {
                drawSound.volume = Mathf.Lerp(0.15f, 0.8f, drawn);
                drawSound.pitch = Mathf.Lerp(0.8f, 1.35f, drawn);
            }
        }

        private void ShowArrow(bool show)
        {
            if (nockedArrow != null) nockedArrow.gameObject.SetActive(show);
            if (fullDrawSparkles == null) return;
            var emission = fullDrawSparkles.emission;
            emission.enabled = false;
        }
    }
}
