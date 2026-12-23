using System.Collections.Generic;
using Game.Combat;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Game.Weapons
{
    /// <summary>
    /// An arrow of light shot by the Magic Bow. It flies nearly straight (a little Gravity), points where it flies, and
    /// bursts into sparks on the first thing it hits. It hurts what it hits like any thrown weapon (its Weapon Power
    /// times how fast it was going), so a fully drawn shot hits hardest: enemies take damage and get knocked back,
    /// pumpkins and furniture break by their own FSMs, and the hand holding the bow buzzes when it hurts something. It
    /// never hits the bow or the player. Arrows are kept and used again (there are endless arrows), and one that hits
    /// nothing goes out after Life Seconds.
    /// Tools > 429 Game > Weapons > Build Magic Bow makes the prefab (Light_Arrow).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public class LightArrow : MonoBehaviour
    {
        [Tooltip("Share of normal gravity pulling it down: 0 = dead straight, 1 = like a thrown thing.")]
        [Min(0f)]
        [SerializeField] private float gravity = 0.15f;
        [Tooltip("Seconds it flies before it goes out, if it hits nothing.")]
        [Min(0.1f)]
        [SerializeField] private float lifeSeconds = 3f;
        [Tooltip("Shown flying (its glowing body); hidden as it hits. The trail fades out by itself.")]
        [SerializeField] private GameObject body;
        [SerializeField] private TrailRenderer trail;
        [Tooltip("Sparkles along its flight; they stop as it hits.")]
        [SerializeField] private ParticleSystem sparkles;

        [Header("Hit")]
        [Tooltip("The burst where it hits (played from the Effect Pool).")]
        [SerializeField] private GameObject hitEffect;
        [Min(0f)]
        [SerializeField] private float hitEffectSize = 1f;
        [SerializeField] private AudioSource hitSound;
        [SerializeField] private AudioClip[] hitClips = System.Array.Empty<AudioClip>();

        // Kept this long after it hits, so its hit sound and trail play out before it's used again.
        private const float AfterHitSeconds = 0.6f;
        // Ignored from the start: the bow and the player (looked for around the player's head).
        private const float PlayerSearchRadius = 2.5f;

        private static readonly Dictionary<LightArrow, Queue<LightArrow>> pools = new();
        private static readonly Collider[] nearby = new Collider[64];

        private LightArrow prefab;
        private Rigidbody body3d;
        private Collider[] colliders;
        private MagicBow ignoredBow;
        private readonly HashSet<Collider> ignored = new();
        private float goneAt;
        private bool flying;
        // It hit something this physics step: it stops at the next one (stopping it inside the hit could keep the
        // thing it hit from hearing about the hit).
        private bool stopPending;
        // The Fairy charge's looks: the arrow's colours (gold, turned green), the fingertip light at its tip.
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private WeaponPower weapon;
        private Renderer[] looks;
        private Color[] colours;
        private MaterialPropertyBlock block;
        private float tipZ;
        private MagicBow shooter;
        private GameObject fairyLight;
        private Light fairyLamp;
        private ParticleSystem fairySparkles;
        private Vector3 fairyScale = Vector3.one;
        private float fairyIntensity = 1f;

        /// <summary>The hand holding the bow that shot it (it buzzes when the arrow hurts something), or none.</summary>
        public XRBaseInputInteractor Hand { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            pools.Clear();
            Flying.Clear();
        }

        /// <summary>The arrows flying now (the Shooting Slimes look whether one goes into an open mouth).</summary>
        public static readonly List<LightArrow> Flying = new();

        /// <summary>Raised when one hits something: the arrow, where.</summary>
        public static event System.Action<LightArrow, Vector3> HitAt;

        /// <summary>Where it was the frame before.</summary>
        public Vector3 Was { get; private set; }

        /// <summary>It went into something that swallows it: it bursts there and hits nothing.</summary>
        public void Swallow(Vector3 at)
        {
            if (!flying) return;
            if (hitEffect != null) EffectPool.Play(hitEffect, at, hitEffectSize);
            Stop();
        }

        private void LateUpdate() => Was = transform.position;

        private void OnDisable() => Flying.Remove(this);

        /// <summary>The hand behind an arrow (for its hit buzz), or none if this isn't a flying arrow.</summary>
        public static XRBaseInputInteractor HandOf(Component thing)
        {
            return thing != null && thing.TryGetComponent(out LightArrow arrow) ? arrow.Hand : null;
        }

        /// <summary>
        /// Shoots an arrow from 'from' along 'direction' at this speed (metres per second). 'charge' = the bow's Fairy
        /// charge (0-1): a charged arrow does 'damageTimes' the damage, glows green with the fingertip light, flies
        /// straighter (gravity x (1 - charge)) and bursts bigger, with the beam's zap.
        /// </summary>
        public static LightArrow Shoot(LightArrow prefab, Vector3 from, Vector3 direction, float speed, MagicBow bow,
            XRBaseInputInteractor hand, float charge = 0f, float damageTimes = 1f)
        {
            if (!pools.TryGetValue(prefab, out var pool)) pools[prefab] = pool = new Queue<LightArrow>();
            LightArrow arrow = null;
            while (arrow == null && pool.Count > 0) arrow = pool.Dequeue();
            if (arrow == null)
            {
                arrow = Instantiate(prefab);
                arrow.prefab = prefab;
            }
            arrow.Launch(from, direction, speed, bow, hand, charge, damageTimes);
            arrow.Was = from;
            Flying.Add(arrow);
            Game.Bonus.StageLog.Count("arrows");
            return arrow;
        }

        private void Awake()
        {
            body3d = GetComponent<Rigidbody>();
            colliders = GetComponentsInChildren<Collider>(true);
            weapon = GetComponent<WeaponPower>();
            looks = GetComponentsInChildren<Renderer>(true);
            block = new MaterialPropertyBlock();
            colours = new Color[looks.Length];
            for (int i = 0; i < looks.Length; i++)
            {
                var material = looks[i].sharedMaterial;
                colours[i] = material != null && material.HasProperty(BaseColor) ? material.GetColor(BaseColor) : Color.white;
            }
            // Its tip (the Body's furthest point along Z), for the fingertip light of a charged arrow.
            if (body != null)
                foreach (var filter in body.GetComponentsInChildren<MeshFilter>(true))
                    if (filter.sharedMesh != null)
                        tipZ = Mathf.Max(tipZ, transform.InverseTransformPoint(filter.transform.TransformPoint(filter.sharedMesh.bounds.center + Vector3.forward * filter.sharedMesh.bounds.extents.z)).z);
        }

        /// <summary>This arrow's Fairy charge (0 = a plain arrow).</summary>
        public float Charge { get; private set; }

        private void Launch(Vector3 from, Vector3 direction, float speed, MagicBow bow, XRBaseInputInteractor hand,
            float charge, float damageTimes)
        {
            Hand = hand;
            shooter = bow;
            Charge = Mathf.Clamp01(charge);
            if (weapon != null) weapon.boost = Mathf.Max(1f, damageTimes);
            FairyLook();
            IgnoreShooter(bow);

            var rotation = Quaternion.LookRotation(direction);
            transform.SetPositionAndRotation(from, rotation);
            gameObject.SetActive(true);
            body3d.isKinematic = false;
            body3d.position = from;
            body3d.rotation = rotation;
            body3d.linearVelocity = direction * speed;
            body3d.angularVelocity = Vector3.zero;
            foreach (var c in colliders) c.enabled = true;
            if (body != null) body.SetActive(true);
            if (trail != null)
            {
                trail.Clear();
                trail.emitting = true;
            }
            if (sparkles != null)
            {
                sparkles.Clear();
                sparkles.Play();
            }
            flying = true;
            stopPending = false;
            goneAt = Time.time + lifeSeconds;
        }

        // A charged arrow: green (white-hot shimmer when full) with the fingertip light riding its tip; a plain one: gold.
        private void FairyLook()
        {
            for (int i = 0; i < looks.Length; i++)
            {
                var look = looks[i];
                if (look == null) continue;
                if (Charge <= 0f)
                {
                    look.SetPropertyBlock(null);
                    continue;
                }
                look.GetPropertyBlock(block);
                block.SetColor(BaseColor, MagicBow.FairyColour(colours[i], Charge, Time.time));
                look.SetPropertyBlock(block);
            }
            var settings = FairyHandsSettings.Instance;
            if (Charge > 0f && fairyLight == null && settings.LightPrefab != null)
            {
                fairyLight = Instantiate(settings.LightPrefab, transform);
                fairyLight.name = "Fairy Light";
                fairyScale = fairyLight.transform.localScale;
                fairyLamp = fairyLight.GetComponentInChildren<Light>(true);
                if (fairyLamp != null) fairyIntensity = fairyLamp.intensity;
                foreach (var system in fairyLight.GetComponentsInChildren<ParticleSystem>(true))
                    if (system.name == "Sparkles") fairySparkles = system;
            }
            if (fairyLight == null) return;
            fairyLight.SetActive(Charge > 0f);
            if (Charge <= 0f) return;
            fairyLight.transform.localPosition = new Vector3(0f, 0f, tipZ);
            fairyLight.transform.localRotation = Quaternion.identity;
            // The finger's sizes (lit, then full), a little bigger flying.
            float size = Mathf.Lerp(settings.FingerSize.x, settings.FingerSize.y, Charge) * 1.2f;
            fairyLight.transform.localScale = fairyScale * size;
            if (fairyLamp != null) fairyLamp.intensity = fairyIntensity * Mathf.Lerp(0.5f, 1.3f, Charge);
            if (fairySparkles != null && Charge >= 1f) fairySparkles.Emit(10);
        }

        // The bow and every part of the player around it (their body, hands, fists) don't stop the arrow.
        private void IgnoreShooter(MagicBow bow)
        {
            if (bow != null && bow != ignoredBow)
            {
                ignoredBow = bow;
                foreach (var c in bow.GetComponentsInChildren<Collider>(true)) Ignore(c);
            }
            var eyes = Camera.main;
            if (eyes == null) return;
            int count = Physics.OverlapSphereNonAlloc(eyes.transform.position, PlayerSearchRadius, nearby, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var other = nearby[i];
                if (other == null || ignored.Contains(other)) continue;
                var otherBody = other.attachedRigidbody;
                if (other.GetComponentInParent<XROrigin>() != null || (otherBody != null && Fist.IsFistBall(otherBody))) Ignore(other);
            }
        }

        private void Ignore(Collider other)
        {
            if (!ignored.Add(other)) return;
            foreach (var mine in colliders) Physics.IgnoreCollision(mine, other);
        }

        private void FixedUpdate()
        {
            if (stopPending) Stop();
            if (!flying) return;
            var velocity = body3d.linearVelocity;
            // A charged arrow flies straighter (fully charged: dead straight).
            float pull = gravity * (1f - Charge);
            if (pull > 0f) body3d.AddForce(Physics.gravity * pull, ForceMode.Acceleration);
            if (velocity.sqrMagnitude > 0.01f) body3d.MoveRotation(Quaternion.LookRotation(velocity));
        }

        private void Update()
        {
            if (Time.time < goneAt) return;
            if (flying || stopPending) Stop();
            else PutAway();
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!flying) return;
            var point = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;
            // A PlayMaker breakable (a pumpkin, a box) that loses health from it buzzes the bow hand; enemies with
            // Enemy Hit Damage report their own hits.
            HitBuzz.Watch(collision, body3d);
            // A charged arrow bursts bigger, with the Fairy's green burst and one of the beam's zaps.
            if (hitEffect != null) EffectPool.Play(hitEffect, point, hitEffectSize * Mathf.Lerp(1f, 1.8f, Charge));
            if (Charge > 0f)
            {
                var settings = FairyHandsSettings.Instance;
                if (settings.Burst != null) EffectPool.Play(settings.Burst, point, Mathf.Lerp(0.8f, 2.2f, Charge));
                if (shooter != null) shooter.ChargedHit(point, Charge);
            }
            if (fairyLight != null) fairyLight.SetActive(false);
            if (hitSound != null && hitClips.Length > 0)
            {
                hitSound.transform.position = point;
                hitSound.pitch = Random.Range(0.9f, 1.1f);
                hitSound.PlayOneShot(hitClips[Random.Range(0, hitClips.Length)]);
            }
            flying = false;
            stopPending = true;
            Flying.Remove(this);
            HitAt?.Invoke(this, point);
            if (body != null) body.SetActive(false);
            if (trail != null) trail.emitting = false;
        }

        // Out: no more hits; it stays where it is, unseen, while its sound and trail play out.
        private void Stop()
        {
            flying = false;
            stopPending = false;
            Flying.Remove(this);
            foreach (var c in colliders) c.enabled = false;
            body3d.linearVelocity = Vector3.zero;
            body3d.isKinematic = true;
            if (body != null) body.SetActive(false);
            if (trail != null) trail.emitting = false;
            if (sparkles != null) sparkles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (fairyLight != null) fairyLight.SetActive(false);
            goneAt = Time.time + AfterHitSeconds;
        }

        private void PutAway()
        {
            gameObject.SetActive(false);
            Hand = null;
            shooter = null;
            Charge = 0f;
            if (weapon != null) weapon.boost = 1f;
            if (prefab == null) Destroy(gameObject);
            else if (pools.TryGetValue(prefab, out var pool)) pool.Enqueue(this);
        }
    }
}
