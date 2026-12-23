using System.Collections.Generic;
using UnityEngine;

namespace Game.Dreamland
{
    /// <summary>
    /// What every friend on the island shares: a rest spot, coming over, being petted and fed, a happy reaction and going back.
    /// It goes over the island's flat floor by itself (no NavMesh, no physics body, no Enemy tag, nothing the campaign counts),
    /// round the island's blocks, and always keeps out of the player's head space. The kinds add their one thing. Only Body hops
    /// and squashes; the root just moves over the floor.
    /// </summary>
    public class DreamFriend : MonoBehaviour
    {
        public static readonly List<DreamFriend> All = new();

        [Header("Friend")]
        public string friendName = "Friend";
        [Tooltip("The model that hops and squashes (a child).")]
        public Transform body;
        [Tooltip("Where it rests. Empty = where it stands.")]
        public Transform restSpot;
        [Min(0f)] public float walkSpeed = 0.9f;
        [Min(1f)] public float turnSpeed = 260f;
        [Tooltip("Its size over the floor, in metres.")]
        [Min(0.05f)] public float radius = 0.25f;
        [Tooltip("Its middle over the floor, in metres (where it's petted and fed).")]
        [Min(0.02f)] public float middle = 0.2f;
        [Tooltip("It never comes nearer to the player's head than this (over the floor), in metres.")]
        [Min(0.3f)] public float headClear = 0.55f;
        [Tooltip("Each step hops this high, in metres (0 = it glides, or its clip walks).")]
        [Min(0f)] public float hop = 0.05f;
        [Min(0.1f)] public float hopsASecond = 2.6f;
        [Tooltip("Breathes: this share taller and back.")]
        [Range(0f, 0.2f)] public float breath = 0.03f;

        [Header("Petting and feeding")]
        public bool pets = true;
        public bool eats = true;
        [Tooltip("A food this near its side is eaten, in metres.")]
        [Min(0.02f)] public float mouthReach = 0.15f;
        [Tooltip("After a bite it grows this many times bigger...")]
        [Min(1f)] public float growBy = 1.35f;
        [Tooltip("...stays so this long, hiccups, and shrinks again, in seconds.")]
        [Min(0f)] public float growSeconds = 1.6f;
        [Tooltip("Food in the player's hand this near makes it come over, in metres (0 = it waits).")]
        [Min(0f)] public float smellsFood = 3f;
        public GameObject happyEffect;
        [Min(0.01f)] public float happyEffectSize = 0.5f;

        [Header("Sounds")]
        public AudioClip[] petSounds = System.Array.Empty<AudioClip>();
        public AudioClip[] eatSounds = System.Array.Empty<AudioClip>();
        public AudioClip[] hiccups = System.Array.Empty<AudioClip>();
        [Tooltip("At its biggest, after a bite (the baby boss roars).")]
        public AudioClip[] bigSounds = System.Array.Empty<AudioClip>();
        [Range(0f, 1f)] public float volume = 0.6f;
        public Vector2 pitch = new(1.1f, 1.3f);
        public Vector2 hiccupPitch = new(1.3f, 1.5f);

        [Header("Clips (friends with a skeleton)")]
        public DreamClips clips;

        private enum Meal { None, Growing, Big, Shrinking }

        protected DreamIsland Island { get; private set; }
        public int Bites { get; private set; }
        public int Pets { get; private set; }
        public Color LastColour { get; private set; } = Color.white;
        public bool LastWasRainbow { get; private set; }
        /// <summary>Among the nearest few (Dreamland Settings > Active Friends); the others doze where they are.</summary>
        public bool Active { get; internal set; } = true;
        /// <summary>Doing its one thing (a race, a carry): nothing else calls it meanwhile.</summary>
        public bool Busy { get; protected set; }
        /// <summary>Dozing, but there's something for it to do: it is woken before the nearer ones.</summary>
        public virtual bool Called => false;
        public bool Moving { get; private set; }
        public float Grown => grown;
        public bool IsHappy => joy > 0.05f;

        private Vector3 bodySize, bodyHome, restAt;
        private Quaternion restTurn;
        private float grown = 1f, mealAt, petFor, nextPet, squash, squashSpeed, hopPhase, joy;
        private Meal meal;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => All.Clear();

        protected virtual void Awake()
        {
            Island = GetComponentInParent<DreamIsland>();
            if (body == null && transform.childCount > 0) body = transform.GetChild(0);
            if (body != null)
            {
                bodySize = body.localScale;
                bodyHome = body.localPosition;
            }
            restAt = restSpot != null ? restSpot.position : transform.position;
            restTurn = restSpot != null ? restSpot.rotation : transform.rotation;
        }

        protected virtual void OnEnable() => All.Add(this);
        protected virtual void OnDisable() => All.Remove(this);

        public Vector3 Middle => transform.position + Vector3.up * (middle * grown + Float());
        public Vector3 RestAt => restAt;
        public Quaternion RestTurn => restTurn;

        /// <summary>From now on it rests there (a catch: where it was put down).</summary>
        public void SetRest(Vector3 at, Quaternion turn)
        {
            restAt = at;
            restTurn = turn;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || Island == null) return;
            Moving = false;
            if (!Active && !Busy) { Move(dt); return; }
            if (eats && meal == Meal.None) LookForFood();
            if (pets) FeelHands(dt);
            if (OnErrand)
            {
                if (WalkTo(errandTo, 0.05f, dt, errandSpeed))
                {
                    AtErrand = true;
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, errandTurn, turnSpeed * dt);
                }
            }
            else if (Busy || !ComeForFood(dt)) Think(dt);
            KeepClear(dt);
            Move(dt);
        }

        /// <summary>What this one does now. By default it rests.</summary>
        protected virtual void Think(float dt) => GoRest(dt);

        // ------------------------------------------------------------------------------------------------ errands (a race)

        private Vector3 errandTo;
        private Quaternion errandTurn = Quaternion.identity;
        private float errandSpeed;
        public bool OnErrand { get; private set; }
        public bool AtErrand { get; private set; }

        /// <summary>Somebody else (the race) sends it there and has it until Dismiss.</summary>
        public void Send(Vector3 to, Quaternion turn, float speed)
        {
            errandTo = to;
            errandTurn = turn;
            errandSpeed = speed;
            OnErrand = Busy = true;
            AtErrand = false;
        }

        public void Dismiss()
        {
            if (!OnErrand) return;
            OnErrand = Busy = false;
        }

        // ------------------------------------------------------------------------------------------------ walking

        /// <summary>A step towards a point on the floor; true once it's within Stop metres.</summary>
        protected bool WalkTo(Vector3 to, float stop, float dt, float speed = -1f)
        {
            var way = to - transform.position;
            way.y = 0f;
            float left = way.magnitude;
            if (left <= stop) return true;
            if (speed < 0f) speed = walkSpeed;
            // Round the island's blocks (the tree, the fire, the cauldron): it slides past them.
            var dir = Walks ? Island.Around(transform.position, way / left, radius) : way / left;
            if (Walks) dir = PastFriends(dir, left);
            transform.position += dir * Mathf.Min(speed * dt, left);
            Face(dir, dt);
            Moving = true;
            return false;
        }

        // Another friend in the way: round it, on the nearer side.
        private Vector3 PastFriends(Vector3 dir, float left)
        {
            for (int i = 0; i < All.Count; i++)
            {
                var other = All[i];
                if (other == this) continue;
                var o = other.transform.position - transform.position;
                o.y = 0f;
                float d = o.magnitude;
                if (d < 0.01f || d > radius + other.radius + 0.2f || d > left || Vector3.Dot(dir, o) <= 0f) continue;
                var side = new Vector3(o.z, 0f, -o.x) / d;
                if (Vector3.Dot(side, dir) < 0f) side = -side;
                dir = (side + dir * 0.15f).normalized;
            }
            return dir;
        }

        protected void Face(Vector3 way, float dt)
        {
            way.y = 0f;
            if (way.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(way), turnSpeed * dt);
        }

        protected bool GoRest(float dt)
        {
            if (!WalkTo(restAt, 0.06f, dt)) return false;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, restTurn, turnSpeed * dt);
            return true;
        }

        // A hand with something it likes: over to it, up to where it can reach.
        private bool ComeForFood(float dt)
        {
            if (!eats || smellsFood <= 0f || meal != Meal.None) return false;
            for (int i = 0; i < DreamHands.Count; i++)
            {
                var hand = DreamHands.Get(i);
                if (hand == null || !hand.IsHolding) continue;
                var at = DreamHands.At(hand);
                if (DreamHands.Flat(at, transform.position) > smellsFood) continue;
                var foods = DreamFood.All;
                for (int k = 0; k < foods.Count; k++)
                {
                    if (foods[k].Toy == null || !foods[k].Toy.IsHeld || (foods[k].Middle - at).sqrMagnitude > 0.16f || !Fancies(foods[k])) continue;
                    if (WalkTo(foods[k].Middle, radius + 0.12f, dt)) Face(foods[k].Middle - transform.position, dt);
                    return true;
                }
            }
            return false;
        }

        // Out of the player's head space, out of the blocks, and not into another friend.
        private void KeepClear(float dt)
        {
            var head = DreamHands.Head;
            var at = transform.position;
            if (head != null) Push(ref at, head.position, headClear + radius * grown, 3f, dt);
            for (int i = 0; i < All.Count; i++)
                if (All[i] != this) Push(ref at, All[i].transform.position, (radius + All[i].radius) * 0.9f, 1f, dt);
            if (Walks) at = Island.KeepOn(at, radius);
            at.y = Island.FloorY;
            transform.position = at;
        }

        private static void Push(ref Vector3 at, Vector3 from, float clear, float speed, float dt)
        {
            float x = at.x - from.x, z = at.z - from.z;
            float d = Mathf.Sqrt(x * x + z * z);
            if (d >= clear) return;
            if (d < 0.001f) { x = 1f; z = 0f; d = 1f; }
            float step = Mathf.Min(clear, speed * dt);
            at.x += x / d * step;
            at.z += z / d * step;
        }

        // ------------------------------------------------------------------------------------------------ petting, eating

        private void FeelHands(float dt)
        {
            float d = DreamHands.Nearest(Middle, out var hand);
            bool near = hand != null && d < radius * grown + 0.12f && !hand.IsHolding;   // (open or closed: gentle is what counts)
            float speed = near ? DreamHands.Speed(hand) : 0f;
            petFor = near && speed > 0.04f && speed < 1.6f ? petFor + dt : Mathf.Max(0f, petFor - dt * 2f);
            if (petFor < 0.35f || Time.time < nextPet) return;
            nextPet = Time.time + 1.4f;
            petFor = 0f;
            Pet(hand);
        }

        /// <summary>A gentle hand on it.</summary>
        public void Pet(Game.Combat.Fist hand = null)
        {
            Pets++;
            Joy(1f);
            DreamSound.Play(petSounds, Middle, volume, pitch);
            if (happyEffect != null) EffectPool.Play(happyEffect, Middle + Vector3.up * radius, happyEffectSize);
            OnPetted(hand);
        }

        private void LookForFood()
        {
            var foods = DreamFood.All;
            float reach = mouthReach + radius * grown;
            var from = Middle;
            for (int i = 0; i < foods.Count; i++)
            {
                var food = foods[i];
                if ((food.Middle - from).sqrMagnitude > reach * reach || !Fancies(food)) continue;
                // Out of a hand or thrown to it; not what just lies in a bowl.
                if (food.Toy != null && !food.Toy.IsHeld && !food.Toy.WasThrown) continue;
                Eat(food);
                return;
            }
        }

        protected virtual bool Fancies(DreamFood food) => true;

        public void Eat(DreamFood food)
        {
            Bites++;
            LastColour = food.colour;
            LastWasRainbow = food.rainbow;
            meal = Meal.Growing;
            mealAt = Time.time;
            Joy(1.4f);
            DreamSound.Play(eatSounds, Middle, volume, pitch);
            var colour = food.colour;
            bool dish = food.dish;
            string kind = food.kind;
            food.Use();
            OnFed(kind, colour, dish);
        }

        /// <summary>A catch in a hand or its nest (this is switched off then): every frame.</summary>
        internal virtual void Carried() { }
        protected virtual void OnFed(string kind, Color colour, bool dish) { }
        protected virtual void OnPetted(Game.Combat.Fist hand) { }

        /// <summary>A happy bounce.</summary>
        public void Joy(float amount)
        {
            joy = Mathf.Max(joy, amount);
            squashSpeed -= 3.5f * amount;
        }

        // ------------------------------------------------------------------------------------------------ the body

        private void Move(float dt)
        {
            switch (meal)
            {
                case Meal.Growing:
                    grown = Mathf.MoveTowards(grown, growBy, (growBy - 1f) * dt / 0.35f + 0.0001f);
                    if (grown < growBy) break;
                    meal = Meal.Big;
                    mealAt = Time.time;
                    DreamSound.Play(bigSounds, Middle, volume, Vector2.one);
                    break;
                case Meal.Big:
                    if (Time.time - mealAt < growSeconds) break;
                    meal = Meal.Shrinking;
                    squashSpeed += 5f;
                    DreamSound.Play(hiccups, Middle, volume, hiccupPitch);
                    break;
                case Meal.Shrinking:
                    grown = Mathf.MoveTowards(grown, 1f, (growBy - 1f) * dt / 0.7f + 0.0001f);
                    if (grown <= 1f) meal = Meal.None;
                    break;
            }
            joy = Mathf.MoveTowards(joy, 0f, dt * 0.9f);
            // A spring in small steps, so a slow frame can't blow it up. Squash > 0 = tall and thin.
            for (float left = Mathf.Min(dt, 0.1f); left > 0f; left -= 0.012f)
            {
                float s = Mathf.Min(left, 0.012f);
                squashSpeed += (-squash * 160f - squashSpeed * 9f) * s;
                squash = Mathf.Clamp(squash + squashSpeed * s, -0.35f, 0.45f);
            }

            float up = 0f;
            if ((Moving || IsHappy) && hop > 0f)
            {
                float before = hopPhase;
                hopPhase += dt * hopsASecond * (IsHappy ? 1.35f : 1f);
                up = Mathf.Abs(Mathf.Sin(hopPhase * Mathf.PI)) * hop * (1f + joy);
                if (Mathf.Floor(before) != Mathf.Floor(hopPhase)) squashSpeed -= 1.4f;
            }
            else hopPhase = 0f;
            float tall = 1f + squash + breath * Mathf.Sin(Time.time * 2.1f + restAt.x * 3f);
            float wide = 1f / Mathf.Sqrt(Mathf.Max(0.3f, tall));
            if (body != null)
            {
                body.localScale = Vector3.Scale(bodySize, new Vector3(wide, tall, wide)) * grown;
                body.localPosition = bodyHome * grown + Vector3.up * (up * grown + Float());
            }
            if (clips != null) clips.Show(Moving ? DreamClips.Kind.Walk : IsHappy ? DreamClips.Kind.Happy : DreamClips.Kind.Idle);
        }

        /// <summary>How high its body floats over the floor now (the ghost).</summary>
        protected virtual float Float() => 0f;
        /// <summary>Kept on the island's round top and out of its blocks; one that floats goes anywhere.</summary>
        protected virtual bool Walks => true;

        /// <summary>The recall bell: stops what it's doing and goes back to its rest spot.</summary>
        public virtual void Recall()
        {
            Dismiss();
            Busy = false;
        }
    }
}
