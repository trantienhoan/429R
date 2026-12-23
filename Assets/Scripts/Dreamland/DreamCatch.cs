using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Dreamland
{
    /// <summary>
    /// Something out of the clouds. It hangs on the line until it's taken, sleeps in a nest (kept for this visit), lives about
    /// the island, or goes back into the clouds with a splash. One that's alive walks by itself as soon as it's let go, and it
    /// can be picked up again at any time. It's never taken away while it's held or in a nest.
    /// </summary>
    [RequireComponent(typeof(DreamToy))]
    public class DreamCatch : MonoBehaviour
    {
        public enum Place { Hanging, Held, Loose, Nest, Leaving }

        public static readonly List<DreamCatch> All = new();

        public string catchName = "Catch";
        [Tooltip("Alive: this is what it does on the ground (switched off until then).")]
        public DreamFriend friend;
        [Tooltip("The cockroach: takes a free lane of the race.")]
        public bool races;
        [Tooltip("Held, it waves its legs (its walking clip).")]
        public bool wavesLegs;
        [Tooltip("How near a hand has to be to stroke it, in metres.")]
        [Min(0f)] public float petReach = 0.24f;
        public AudioClip[] shownSounds = Array.Empty<AudioClip>();
        public Vector2 shownPitch = new(1f, 1.1f);
        public AudioClip[] byeSounds = Array.Empty<AudioClip>();
        public AudioClip[] splashSounds = Array.Empty<AudioClip>();
        public GameObject splashEffect;

        public DreamToy Toy { get; private set; }
        public Place Now { get; private set; }
        public DreamNest Nest { get; private set; }
        public bool Walking => friend != null && friend.enabled;
        public event Action<DreamCatch> Changed;

        private DreamIsland island;
        private float quiet, stroke, nextPet, since;
        private Vector3 goFrom, goTo;
        private bool gone;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => All.Clear();

        private void Awake()
        {
            Toy = GetComponent<DreamToy>();
            Toy.homeAfter = 0f;   // (its home is over the clouds: it stays where it is)
            island = GetComponentInParent<DreamIsland>();
        }

        // (The toy finds its body in its own Awake.)
        private void OnEnable()
        {
            All.Add(this);
            Toy.Grabbed += OnTaken;
            Toy.Released += OnLetGo;
            Toy.Lost += OnLost;
        }

        private void OnDisable()
        {
            All.Remove(this);
            Toy.Grabbed -= OnTaken;
            Toy.Released -= OnLetGo;
            Toy.Lost -= OnLost;
            if (Nest != null) Nest.Forget(this);
            QuitRace();
        }

        private void Set(Place p)
        {
            Now = p;
            since = Time.time;
            Changed?.Invoke(this);
        }

        /// <summary>On the line, in the air: the rod moves it.</summary>
        internal void Hang()
        {
            Toy.IsStill = true;
            Set(Place.Hanging);
        }

        internal void Shown() => DreamSound.Play(shownSounds, transform.position, 0.55f, shownPitch);

        private void OnTaken(DreamToy _)
        {
            if (Nest != null) Nest.Forget(this);
            Nest = null;
            Sit();
            Set(Place.Held);
        }

        private void OnLetGo(DreamToy _)
        {
            if (gone) return;
            var nest = DreamNest.Near(transform.position);
            if (nest != null) nest.Keep(this);
            else Loose();
        }

        private void Loose()
        {
            quiet = 0f;
            Set(Place.Loose);
        }

        internal void InNest(DreamNest nest)
        {
            Nest = nest;
            Sit();
            Toy.PutAt(nest.place.position, nest.place.rotation);
            Toy.IsStill = true;
            Set(Place.Nest);
        }

        /// <summary>Another one takes its nest: it hops out and stays about.</summary>
        internal void OutOfNest(Vector3 way)
        {
            Nest = null;
            Toy.IsStill = false;
            Toy.Body.linearVelocity = way.normalized * 1.1f + Vector3.up * 2.2f;
            Loose();
        }

        // No walking by itself now.
        private void Sit()
        {
            QuitRace();
            if (friend != null) friend.enabled = false;
        }

        private void QuitRace()
        {
            if (races && friend != null && DreamRace.Current != null) DreamRace.Current.Quit(friend);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            switch (Now)
            {
                case Place.Leaving:
                    float k = (Time.time - since) / 1.1f;
                    if (k >= 1f) { Splash(); return; }
                    var at = Vector3.Lerp(goFrom, goTo, k);
                    at.y += Mathf.Sin(k * Mathf.PI) * 2.2f;
                    transform.position = at;
                    transform.Rotate(0f, 0f, 360f * dt, Space.Self);
                    return;
                case Place.Loose:
                    if (transform.position.y < DreamCloudSea.Height(transform.position) - 0.1f) { Splash(); return; }
                    if (friend != null && !friend.enabled) Settle(dt);
                    break;
            }
            if (friend == null) return;
            if (friend.enabled)
            {
                if (races && !friend.Busy && DreamRace.Current != null) DreamRace.Current.Join(friend);
                return;
            }
            Stroke(dt);
            friend.Carried();
            if (friend.clips == null) return;
            bool waves = wavesLegs && Now is Place.Held or Place.Hanging;
            friend.clips.Show(waves ? DreamClips.Kind.Walk : DreamClips.Kind.Idle);
        }

        // Lying still on the ground: up on its feet.
        private void Settle(float dt)
        {
            quiet = Toy.Body.linearVelocity.sqrMagnitude < 0.3f ? quiet + dt : 0f;
            if (quiet < 0.25f || island == null || Mathf.Abs(transform.position.y - island.FloorY) > 0.6f) return;
            var turn = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            var at = transform.position;
            at.y = island.FloorY;
            Toy.PutAt(at, turn);
            Toy.IsStill = true;
            friend.SetRest(at, turn);
            friend.enabled = true;
        }

        // Stroked while it's held, hangs or lies in its nest (on its feet, the friend feels it itself).
        private void Stroke(float dt)
        {
            var mid = Toy.Body.worldCenterOfMass;
            for (int i = 0; i < DreamHands.Count; i++)
            {
                var hand = DreamHands.Get(i);
                if (hand == null || hand.IsHolding || (DreamHands.At(hand) - mid).sqrMagnitude > petReach * petReach || DreamHands.Speed(hand) < 0.08f) continue;
                stroke += dt;
                if (stroke < 0.45f || Time.time < nextPet) return;
                stroke = 0f;
                nextPet = Time.time + 0.9f;
                friend.Pet(hand);
                return;
            }
            stroke = Mathf.Max(0f, stroke - dt * 0.5f);
        }

        /// <summary>Back into the clouds by itself, in a high hop. Never out of a hand or a nest.</summary>
        public void Leave()
        {
            if (Now is Place.Held or Place.Nest or Place.Leaving || island == null) return;
            Sit();
            Toy.IsStill = true;
            Toy.Grab.enabled = false;
            goFrom = transform.position;
            var mid = island.transform.position;
            var way = goFrom - mid;
            way.y = 0f;
            way = way.sqrMagnitude > 0.1f ? way.normalized : Vector3.forward;
            // (From the pier it goes over the side.)
            goTo = goFrom.z - mid.z > island.radius ? goFrom + Vector3.right * (goFrom.x >= mid.x ? 4f : -4f) : mid + way * (island.radius + 3f);
            goTo.y = DreamCloudSea.Height(goTo);
            DreamSound.Play(byeSounds, goFrom, 0.5f, new Vector2(1.1f, 1.25f));
            Set(Place.Leaving);
        }

        private void OnLost(DreamToy _) => Splash();

        private void Splash()
        {
            DreamSound.Play(splashSounds, transform.position, 0.6f, new Vector2(0.95f, 1.1f));
            if (splashEffect != null) EffectPool.Play(splashEffect, transform.position, 1f);
            Used();
        }

        /// <summary>Gone for good (splashed, burst).</summary>
        public void Used()
        {
            if (gone) return;
            gone = true;
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
