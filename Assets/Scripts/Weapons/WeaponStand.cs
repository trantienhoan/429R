using Game.Rooms;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Game.Weapons
{
    /// <summary>
    /// A floating stand that keeps a weapon that must not get lost (2026-12-05: the Magic Bow by the junkyard's pot, for its
    /// bow defence). It makes the weapon from Weapon where it stands, at the weapon's own size (not a child of the stand,
    /// which may be scaled), and keeps it: on the stand it floats, bobbing and slowly turning, ready to take; let go
    /// anywhere, it hangs in the air a moment (Return After), then flies back (Return Seconds); gone (anything destroyed
    /// it), a new one appears after Remake After. It is never thrown (Throw On Detach off) and the purple hole leaves it.
    /// It goes with the stand: hidden while the stand is off, destroyed with it (the cauldron, its stage).
    /// </summary>
    [DisallowMultipleComponent]
    public class WeaponStand : MonoBehaviour
    {
        [Tooltip("The weapon kept here (e.g. Prefabs/Weapon/Magic_Bow).")]
        [SerializeField] private XRGrabInteractable weapon;
        [Tooltip("Let go, it hangs where it was let go this long (seconds), then flies back.")]
        [Min(0f)] [SerializeField] private float returnAfter = 1.5f;
        [Tooltip("The flight back takes this long (seconds).")]
        [Min(0.05f)] [SerializeField] private float returnSeconds = 0.6f;
        [Tooltip("Gone (destroyed by anything), a new one comes after this long (seconds).")]
        [Min(0f)] [SerializeField] private float remakeAfter = 3f;
        [Tooltip("On the stand it bobs this far (metres), this many times a second, and turns this many degrees a second.")]
        [Min(0f)] [SerializeField] private float bob = 0.03f;
        [Min(0f)] [SerializeField] private float bobSpeed = 0.4f;
        [SerializeField] private float turnSpeed = 20f;
        [Tooltip("Played (Effect Pool) where a new one appears.")]
        [SerializeField] private GameObject appearEffect;
        [Min(0.01f)] [SerializeField] private float appearEffectSize = 0.5f;

        private XRGrabInteractable made;
        private Rigidbody body;
        private float letGoAt = -1f;
        private bool returning;
        private float returnStart;
        private Vector3 returnFrom;
        private Quaternion returnFromTurn;
        private float remakeAt = -1f;
        private float turn;

        /// <summary>The weapon now (none between one gone and the next one made).</summary>
        public XRGrabInteractable Weapon => made;

        /// <summary>Floating on the stand, ready to take (not held, not let go somewhere, not flying back).</summary>
        public bool OnStand => made != null && !made.isSelected && letGoAt < 0f && !returning;

        private bool retiring;

        /// <summary>
        /// The stand is done (2026-12-05: the Fairy ring's rack as the ring fades): its weapon goes now with the appear puff
        /// (one in a hand stays until it's let go, then goes), nothing new is made, and the stand removes itself.
        /// </summary>
        public void Retire() => retiring = true;

        private void OnEnable()
        {
            if (made == null) return;
            // Back on: the weapon shows again, on the stand.
            made.gameObject.SetActive(true);
            letGoAt = -1f;
            returning = false;
        }

        private void Start()
        {
            if (made == null) Make();
        }

        private void OnDisable()
        {
            if (made != null) made.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (made != null) Destroy(made.gameObject);
        }

        private void Update()
        {
            if (retiring)
            {
                if (made != null && made.isSelected) return;
                if (made != null)
                {
                    if (appearEffect != null) EffectPool.Play(appearEffect, made.transform.position, appearEffectSize);
                    Destroy(made.gameObject);
                    made = null;
                }
                Destroy(gameObject);
                return;
            }
            if (made == null)
            {
                if (weapon == null) return;
                if (remakeAt < 0f) remakeAt = Time.time + remakeAfter;
                if (Time.time >= remakeAt) Make();
                return;
            }
            if (made.isSelected)
            {
                letGoAt = -1f;
                returning = false;
                return;
            }
            Still();
            turn += turnSpeed * Time.deltaTime;
            var home = Home(out var homeTurn);
            if (returning)
            {
                float t = Mathf.Clamp01((Time.time - returnStart) / returnSeconds);
                float e = t * t * (3f - 2f * t);
                var at = Vector3.Lerp(returnFrom, home, e) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 0.2f);
                made.transform.SetPositionAndRotation(at, Quaternion.Slerp(returnFromTurn, homeTurn, e));
                if (t >= 1f) returning = false;
                return;
            }
            if (letGoAt >= 0f)
            {
                // Hangs where it was let go, then flies back.
                if (Time.time - letGoAt < returnAfter) return;
                letGoAt = -1f;
                returning = true;
                returnStart = Time.time;
                returnFrom = made.transform.position;
                returnFromTurn = made.transform.rotation;
                return;
            }
            made.transform.SetPositionAndRotation(home, homeTurn);
        }

        private void Make()
        {
            remakeAt = -1f;
            if (weapon == null) return;
            var at = Home(out var turnNow);
            made = Instantiate(weapon, at, turnNow);
            made.name = weapon.name;
            // Never thrown: it floats where it's let go (and a kinematic body can't be thrown).
            made.throwOnDetach = false;
            if (!made.TryGetComponent(out KeepFromPurpleHole _)) made.gameObject.AddComponent<KeepFromPurpleHole>();
            body = made.GetComponent<Rigidbody>();
            Still();
            made.selectEntered.AddListener(OnTaken);
            made.selectExited.AddListener(OnLetGo);
            letGoAt = -1f;
            returning = false;
            if (appearEffect != null) EffectPool.Play(appearEffect, at, appearEffectSize);
        }

        private void OnTaken(SelectEnterEventArgs args)
        {
            letGoAt = -1f;
            returning = false;
        }

        private void OnLetGo(SelectExitEventArgs args)
        {
            if (made == null || made.isSelected) return;
            letGoAt = Time.time;
            Still();
        }

        // Not in a hand: no falling, no drifting.
        private void Still()
        {
            if (body == null || (made != null && made.isSelected)) return;
            if (!body.isKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                body.isKinematic = true;
            }
            body.useGravity = false;
        }

        // Where it floats on the stand now (bobbing) and how it's turned (slowly round).
        private Vector3 Home(out Quaternion turnNow)
        {
            turnNow = Quaternion.Euler(0f, transform.eulerAngles.y + turn, 0f);
            float rise = bob > 0f ? Mathf.Sin(Time.time * bobSpeed * Mathf.PI * 2f) * bob : 0f;
            return transform.position + Vector3.up * rise;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.4f, 1f, 0.5f, 0.8f);
            Gizmos.DrawWireSphere(transform.position, 0.12f);
        }
    }
}
