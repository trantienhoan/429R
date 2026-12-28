using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Game.Weapons
{
    /// <summary>
    /// The legendary sword's air blade (user 2026-12-03: "when the sword get swung, a air blade come out or something like
    /// that"; picked "air blade on a hard swing"). Held, a swing whose blade tip moves at Min Tip Speed or faster throws a
    /// glowing crescent (Air Blade) from the tip along the swing: Fly Speed for Fly Seconds (about 6 m), Damage on the
    /// first thing it hits (Damage Big while the sword is big), then Cooldown before the next. Not while walking by
    /// swinging the arms. No buzz (the hit itself buzzes as any hit does). Set up by Tools > 429 Game > Weapons >
    /// Legendary Gear Effects.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(XRGrabInteractable))]
    public class SwordAirBlade : MonoBehaviour
    {
        [Header("When")]
        [Tooltip("The blade tip must move at least this fast, in metres per second (a hard swing).")]
        [Min(0.5f)] [SerializeField] private float minTipSpeed = 3.5f;
        [Tooltip("Seconds after a blade before the next one.")]
        [Min(0f)] [SerializeField] private float cooldown = 0.6f;
        [Tooltip("Only swings towards where you look throw a blade (not a back-swing or the sword bouncing back): the " +
                 "swing must point at least this much along the head's forward (0 = side on, 1 = straight ahead).")]
        [Range(-1f, 1f)] [SerializeField] private float facing = 0.2f;
        [Tooltip("Its flight is tipped up or down at most this many degrees (an overhead chop would bury it in the floor).")]
        [Range(0f, 90f)] [SerializeField] private float maxDown = 20f;
        [Range(0f, 90f)] [SerializeField] private float maxUp = 15f;
        [Tooltip("Seconds after it's picked up before a swing counts (it snaps into the hand fast).")]
        [Min(0f)] [SerializeField] private float settleSeconds = 0.5f;
        [Tooltip("A little aim help: it flies at the enemy nearest its line within this many degrees (0 = off), up to " +
                 "Aim Reach metres away. Most bugs walk on the floor, under a blade thrown at chest height.")]
        [Range(0f, 60f)] [SerializeField] private float aimAngle = 35f;
        [Min(1f)] [SerializeField] private float aimReach = 9f;

        [Header("The blade")]
        [Min(1f)] [SerializeField] private float flySpeed = 12f;
        [Min(0.05f)] [SerializeField] private float flySeconds = 0.5f;
        [Tooltip("Half the crescent's width, in metres (x Big Size while the sword is big).")]
        [Min(0.05f)] [SerializeField] private float radius = 0.45f;
        [Tooltip("The crescent's thickness in the middle, in metres.")]
        [Min(0.005f)] [SerializeField] private float lineWidth = 0.12f;
        [Min(1f)] [SerializeField] private float bigSize = 1.6f;
        [SerializeField] private Material material;

        [Header("Hit")]
        [Tooltip("Weapon Power: how hard it hits (the Fairy shapes' 0.65 gets through a bug's Toughness).")]
        [Min(0f)] [SerializeField] private float power = 0.65f;
        [Min(0f)] [SerializeField] private float damage = 1f;
        [Tooltip("Damage while the sword is big (trigger held).")]
        [Min(0f)] [SerializeField] private float damageBig = 2f;
        [SerializeField] private GameObject hitBurst;
        [SerializeField] private AudioClip hitSound;
        [Range(0f, 1f)] [SerializeField] private float hitVolume = 0.8f;

        [Header("Throw")]
        [SerializeField] private AudioClip throwSound;
        [Range(0f, 1f)] [SerializeField] private float throwVolume = 0.7f;

        private XRGrabInteractable grab;
        private Rigidbody body;
        private LegendaryGear gear;
        private Vector3 tipLocal, baseLocal;
        private float nextAt;
        private readonly List<Collider> own = new();
        private Game.Locomotion.ArmSwingMoveProvider armSwing;
        private bool armSwingLooked;

        /// <summary>Blades thrown so far (for tests).</summary>
        public int Thrown { get; private set; }

        /// <summary>One hard swing, as it's told to a game that lent the sword out.</summary>
        public struct Cut
        {
            /// <summary>The blade's tip, how fast it moves (metres a second), and the blade from the grip's end to the tip.</summary>
            public Vector3 tip, velocity, blade;
            /// <summary>Its sharp side's own line (world).</summary>
            public Vector3 edge;
            public bool big;
        }

        private System.Func<Cut, bool> lent;
        private float lentSpeed, lentRest;
        private Vector3 tipWas;

        /// <summary>
        /// Lent by a game (the Knight's Arsenal, 2026-12-27): a swing whose tip moves this fast is told to it, and the game
        /// throws its own blade; it says whether that was a cut. None of the Adventure's blades then.
        /// </summary>
        public void Lend(System.Func<Cut, bool> cut, float leastSpeed, float rest)
        {
            lent = cut;
            lentSpeed = leastSpeed;
            lentRest = rest;
        }

        /// <summary>The ends of the blade now, the glow it throws, and who holds it.</summary>
        public Vector3 Tip => transform.TransformPoint(tipLocal);
        public Vector3 Root => transform.TransformPoint(baseLocal);
        public Material Glow => material;
        public XRGrabInteractable Grab => grab;

        /// <summary>Set up by the menu.</summary>
        public void SetUp(Material line, GameObject burst, AudioClip hit, AudioClip whoosh)
        {
            material = line;
            hitBurst = burst;
            hitSound = hit;
            throwSound = whoosh;
        }

        private void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            body = GetComponent<Rigidbody>();
            gear = GetComponent<LegendaryGear>();
            FindBlade();
            foreach (var c in GetComponentsInChildren<Collider>(true)) own.Add(c);
        }

        // The blade = its biggest solid box; its tip = that box's end farthest from where it's held.
        private void FindBlade()
        {
            BoxCollider blade = null;
            foreach (var box in GetComponents<BoxCollider>())
            {
                if (box.isTrigger) continue;
                if (blade == null || box.size.sqrMagnitude > blade.size.sqrMagnitude) blade = box;
            }
            if (blade == null) { tipLocal = Vector3.down * 0.3f; baseLocal = Vector3.zero; return; }
            var size = blade.size;
            int axis = size.x >= size.y && size.x >= size.z ? 0 : size.y >= size.z ? 1 : 2;
            var half = Vector3.zero;
            half[axis] = size[axis] * 0.5f;
            var a = blade.center + half;
            var b = blade.center - half;
            var grip = grab.attachTransform != null ? transform.InverseTransformPoint(grab.attachTransform.position) : Vector3.zero;
            bool aFar = (a - grip).sqrMagnitude > (b - grip).sqrMagnitude;
            tipLocal = aFar ? a : b;
            baseLocal = aFar ? b : a;
        }

        private void OnEnable() => grab.selectEntered.AddListener(OnGrabbed);
        private void OnDisable() => grab.selectEntered.RemoveListener(OnGrabbed);
        private void OnGrabbed(UnityEngine.XR.Interaction.Toolkit.SelectEnterEventArgs args) =>
            nextAt = Mathf.Max(nextAt, Time.time + settleSeconds);

        private void FixedUpdate()
        {
            var was = tipWas;
            if (lent != null) tipWas = Tip;
            if (!grab.isSelected || Time.time < nextAt || Time.timeScale <= 0f) return;
            if (lent != null)
            {
                Tell((tipWas - was).magnitude / Time.fixedDeltaTime);
                return;
            }
            if (ArmSwinging()) return;
            var tip = transform.TransformPoint(tipLocal);
            var velocity = body != null ? body.GetPointVelocity(tip) : Vector3.zero;
            if (velocity.magnitude < minTipSpeed) return;
            var eyes = Camera.main;
            if (eyes != null && Vector3.Dot(velocity.normalized, eyes.transform.forward) < facing) return;
            nextAt = Time.time + cooldown;
            Throw(tip, Aim(tip, Flatten(velocity)));
        }

        // (Pressed against the shield, the body has a speed it never gets to: how far the tip really went counts too.)
        private void Tell(float went)
        {
            var tip = Tip;
            var velocity = body != null ? body.GetPointVelocity(tip) : Vector3.zero;
            if (velocity.magnitude < lentSpeed || went < lentSpeed * 0.6f) return;
            var cut = new Cut { tip = tip, velocity = velocity, blade = tip - Root, edge = transform.forward, big = gear != null && gear.IsBig };
            if (!lent(cut)) return;
            nextAt = Time.time + lentRest;
            if (throwSound != null) AudioSource.PlayClipAtPoint(throwSound, tip, throwVolume);
            Thrown++;
        }

        // Turned to the enemy nearest its line (within Aim Angle and Aim Reach), if there is one.
        private Vector3 Aim(Vector3 from, Vector3 velocity)
        {
            if (aimAngle <= 0f) return velocity;
            var direction = velocity.normalized;
            float best = aimAngle;
            Vector3 target = Vector3.zero;
            foreach (var enemy in FindObjectsByType<Game.Combat.EnemyHitDamage>(FindObjectsSortMode.None))
            {
                if (enemy == null || !enemy.isActiveAndEnabled || enemy.IsFurniture || enemy.IsDead || enemy.transform.IsChildOf(transform)) continue;
                var c = enemy.TryGetComponent(out Collider col) ? col.bounds.center : enemy.transform.position;
                var to = c - from;
                if (to.magnitude > aimReach || to.magnitude < 0.3f) continue;
                float angle = Vector3.Angle(direction, to);
                if (angle >= best) continue;
                best = angle;
                target = c;
            }
            return target == Vector3.zero ? velocity : (target - from).normalized * velocity.magnitude;
        }

        // The swing's direction, tipped no more than Max Down / Max Up from level.
        private Vector3 Flatten(Vector3 velocity)
        {
            var flat = Vector3.ProjectOnPlane(velocity, Vector3.up);
            if (flat.sqrMagnitude < 1e-4f) return velocity;
            float pitch = Mathf.Atan2(velocity.y, flat.magnitude) * Mathf.Rad2Deg;
            pitch = Mathf.Clamp(pitch, -maxDown, maxUp);
            return Quaternion.AngleAxis(pitch, Vector3.Cross(flat.normalized, Vector3.up)) * flat.normalized * velocity.magnitude;
        }

        private void Throw(Vector3 tip, Vector3 velocity)
        {
            bool big = gear != null && gear.IsBig;
            var bladeAxis = transform.TransformPoint(tipLocal) - transform.TransformPoint(baseLocal);
            float size = big ? bigSize : 1f;
            AirBlade.Throw(tip, velocity, bladeAxis, radius * size, lineWidth * size, flySpeed, flySeconds, material, power,
                           big ? damageBig : damage, hitBurst, hitSound, hitVolume, own);
            if (throwSound != null) AudioSource.PlayClipAtPoint(throwSound, tip, throwVolume);
            Thrown++;
        }

        private bool ArmSwinging()
        {
            if (!armSwingLooked)
            {
                armSwingLooked = true;
                armSwing = FindAnyObjectByType<Game.Locomotion.ArmSwingMoveProvider>();
            }
            return armSwing != null && armSwing.isActiveAndEnabled && armSwing.SwingAmount > 0.05f;
        }
    }
}
