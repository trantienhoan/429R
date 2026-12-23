using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Game.Dreamland
{
    /// <summary>
    /// A loose thing on the island that can be picked up and thrown. It's only a body, a grab and this: no damage, loot, EXP,
    /// FSM or save. Lost off the island it comes back home (or to its supply); it's never moved while held. The island puts the
    /// oldest loose ones to sleep over the cap (Dreamland Settings > Awake Props).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public class DreamToy : MonoBehaviour
    {
        public static readonly List<DreamToy> All = new();

        [Tooltip("Fallen this far under the island's floor, or this far out over its edge, it's lost and comes back, in metres.")]
        [Min(0.5f)] public float lostBelow = 4f;
        [Tooltip("Left lying away from home this long, it goes home by itself (0 = never), in seconds.")]
        [Min(0f)] public float homeAfter;
        [Tooltip("At home it lies still (no physics) until a hand takes it.")]
        public bool stillAtHome;
        [Tooltip("It knocks when it hits something at this speed or faster, in m/s.")]
        [Min(0.1f)] public float knockSpeed = 1f;
        public AudioClip[] knocks = Array.Empty<AudioClip>();
        [Range(0f, 1f)] public float knockVolume = 0.5f;
        public Vector2 knockPitch = new(0.9f, 1.1f);

        /// <summary>Lost off the island. A supply that takes it back sets Taken Care Of.</summary>
        public event Action<DreamToy> Lost;
        public event Action<DreamToy, Collision> Knocked;
        public event Action<DreamToy> Grabbed;
        public event Action<DreamToy> Released;

        public Rigidbody Body { get; private set; }
        public XRGrabInteractable Grab { get; private set; }
        public bool IsHeld => Grab != null && Grab.isSelected;
        /// <summary>When it last left a hand or was put somewhere.</summary>
        public float FreeSince { get; private set; }
        public bool WasThrown { get; private set; }
        public Vector3 Home { get; private set; }
        public Quaternion HomeTurn { get; private set; }

        /// <summary>Lies still where it was put (in a bowl, on a shelf) until a hand takes it.</summary>
        public bool IsStill
        {
            get => still;
            set
            {
                still = value;
                Body.constraints = value ? RigidbodyConstraints.FreezeAll : RigidbodyConstraints.None;
            }
        }

        private bool still;
        private float nextKnock, bornMass;
        private bool hasHome;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => All.Clear();

        private void Awake()
        {
            Body = GetComponent<Rigidbody>();
            Grab = GetComponent<XRGrabInteractable>();
            bornMass = Body.mass;
            if (Grab == null) return;
            Grab.selectEntered.AddListener(OnGrab);
            Grab.selectExited.AddListener(OnLetGo);
        }

        private void OnEnable()
        {
            All.Add(this);
            FreeSince = Time.time;
            if (!hasHome) SetHome(transform.position, transform.rotation);
            if (stillAtHome && (transform.position - Home).sqrMagnitude < 0.0001f) IsStill = true;
        }

        private void OnDisable() => All.Remove(this);

        private void OnDestroy()
        {
            if (Grab == null) return;
            Grab.selectEntered.RemoveListener(OnGrab);
            Grab.selectExited.RemoveListener(OnLetGo);
        }

        private void OnGrab(SelectEnterEventArgs args)
        {
            WasThrown = false;
            if (still) IsStill = false;
            Grabbed?.Invoke(this);
        }

        private void OnLetGo(SelectExitEventArgs args)
        {
            FreeSince = Time.time;
            WasThrown = true;
            Released?.Invoke(this);
        }

        public void SetHome(Vector3 at, Quaternion turn)
        {
            Home = at;
            HomeTurn = turn;
            hasHome = true;
        }

        /// <summary>Put there, at rest. Never while held (false).</summary>
        public bool PutAt(Vector3 at, Quaternion turn, bool asleep = false)
        {
            if (IsHeld) return false;
            transform.SetPositionAndRotation(at, turn);
            Body.position = at;
            Body.rotation = turn;
            WasThrown = false;
            FreeSince = Time.time;
            if (Body.isKinematic) return true;
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            if (asleep) Body.Sleep();
            return true;
        }

        public bool GoHome(bool asleep = false)
        {
            if (!PutAt(Home, HomeTurn, asleep)) return false;
            if (stillAtHome) IsStill = true;
            return true;
        }

        /// <summary>Used up: out of the hand and back to its supply (or home).</summary>
        public void GiveBack()
        {
            if (IsHeld) Grab.interactionManager.CancelInteractableSelection((UnityEngine.XR.Interaction.Toolkit.Interactables.IXRSelectInteractable)Grab);
            if (Lost != null) Lost(this);
            else GoHome();
        }

        /// <summary>The island asks now and then (a few toys a frame).</summary>
        internal void Look(float floor, Vector3 middle, float farOut)
        {
            if (IsHeld) return;
            var at = transform.position;
            if (at.y < floor - lostBelow || DreamHands.Flat(at, middle) > farOut)
            {
                if (Lost != null) Lost(this);
                else GoHome();
                return;
            }
            if (homeAfter > 0f && Time.time - FreeSince > homeAfter && (at - Home).sqrMagnitude > 0.25f) GoHome();
        }

        private void OnCollisionEnter(Collision c)
        {
            float speed = c.relativeVelocity.magnitude;
            Knocked?.Invoke(this, c);
            if (speed < knockSpeed || Time.time < nextKnock) return;
            nextKnock = Time.time + 0.12f;
            DreamSound.Play(knocks, transform.position, knockVolume * Mathf.Clamp01(speed / 6f), knockPitch);
        }

        public void SetMass(float share) => Body.mass = bornMass * share;
    }
}
