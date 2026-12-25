using Game.Combat;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// A small flying slime the Rainbow Slime poops out (user 2026-11-05: "sometime poop out a colored flying slime that
    /// dive bomb into Player's face"). It plops out and drops a little, flies up in front of the player's face, hovers a
    /// moment, winds up and dive-bombs the face (a short swoosh). On the face: a bite (Face Share of a bee's), its
    /// paint splatted on the view, and it's gone. Dodged: it overshoots, turns and comes again (Dives times at most, then
    /// it pops by itself). One good punch (or anything that hurts it) pops it. Its Flying Slime is its look; Enemy Hit
    /// Damage and its SlimeHealth FSM take the hits. Set Up Slime Enemies builds Prefabs/Enemies/Slime_Bomber.
    /// Dive At sends one at a spot instead of the face (2026-12-05: the junkyard's pot divers, Slime_Pot_Diver).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(FlyingSlime))]
    public class SlimeBomber : MonoBehaviour
    {
        private enum State { Drop, Roam, Approach, Hover, WindUp, Dive, Overshoot, Gone }

        [Header("Dive bomb")]
        [Tooltip("It hovers this far in front of the face (metres) before it dives.")]
        [SerializeField] private float hoverDistance = 1.5f;
        [Tooltip("Metres a second it flies about, and dives (it speeds up from the first to the second as it dives).")]
        [SerializeField] private float flySpeed = 2.4f;
        [SerializeField] private Vector2 diveSpeed = new(2f, 5.5f);
        [Tooltip("Seconds it hovers in front of the face, then winds up, before the dive.")]
        [SerializeField] private float hoverSeconds = 0.45f;
        [SerializeField] private float windUpSeconds = 0.35f;
        [Tooltip("Dives at most, then it pops by itself.")]
        [Min(1)]
        [SerializeField] private int dives = 3;
        [Tooltip("It hits the face within this (metres) of the head.")]
        [SerializeField] private float faceRadius = 0.22f;
        [Tooltip("When it winds up it holds still and keeps the spot the eyes are at then, and dives straight at that spot " +
                 "(not following the head), so a step or a duck during the wind-up or the dive makes it miss (user, " +
                 "2026-11-20). Off: it follows the face through the wind-up and a little during the dive, the old way.")]
        [SerializeField] private bool lockAimAtWindUp = true;
        [Tooltip("A hit on the face is this share of a bee's bite.")]
        [Range(0f, 2f)]
        [SerializeField] private float faceShare = 0.5f;
        [Tooltip("Seconds it lives at most (it pops by itself after this).")]
        [SerializeField] private float lifeSeconds = 16f;

        [Header("Look and sound")]
        [Tooltip("Paint splatted on the view when it hits the face (the paint stage's splat blob).")]
        [SerializeField] private Material splatMaterial;
        [Tooltip("Its dive's swoosh (user, 2026-11-06: not the long falling-bomb whistle): it rides along with the slime and " +
                 "stops the moment it's hit, knocked back, splats on the face or pops.")]
        [SerializeField] private AudioClip[] diveSounds = System.Array.Empty<AudioClip>();
        [SerializeField] private Vector2 divePitch = new(1.15f, 1.35f);
        [SerializeField] private AudioClip[] faceSounds = System.Array.Empty<AudioClip>();
        [SerializeField] private AudioClip[] popSounds = System.Array.Empty<AudioClip>();
        [Range(0f, 1f)]
        [SerializeField] private float volume = 0.8f;

        private FlyingSlime look;
        private EnemyHitDamage hits;
        private State state;
        private float stateAt;
        private float bornAt;
        private Vector3 velocity;
        private Vector3 diveFrom;
        private Vector3 diveTo;
        private int divesLeft;
        private float sideOffset;
        private bool gone;
        // The dive's swoosh while it plays (on the slime, so it can be stopped).
        private AudioSource diveVoice;
        // Dive At: sent at a spot (the junkyard's pot), not the face.
        private bool atSpot;
        private Vector3 spotAt;
        private Vector3 spotHover;
        private float spotHoverFor;
        private float spotRadius;
        private System.Action<SlimeBomber> spotLanded;
        // Roam: it flies round the player a while before it comes to the face (Shooting Slimes).
        private float roamSeconds;
        private float roamRadius;
        private float roamHeight;
        private float roamFloor;
        private float roamAngle;
        private float roamTurn = 1f;

        /// <summary>Raised when one splats on the player's face (e.g. Special Stage 3 pushes them off the bridge).</summary>
        public static event System.Action<SlimeBomber> FaceHit;

        /// <summary>Its paint colour (it's pooped out in this one).</summary>
        public Color Colour => look != null ? look.Colour : Color.white;

        /// <summary>Popped (it may still be playing its pop) or gone.</summary>
        public bool Gone => gone;

        /// <summary>
        /// Sends it at a spot instead of the face (2026-12-05, the junkyard's pot divers, Pot Divers): it flies to Hover,
        /// hovers there Hover For seconds eyeing the player, winds up and dives into Spot; within Radius of it, it calls
        /// Landed and is gone (no bite, no paint on the view). Hit, it's knocked back and comes round again, as at the face.
        /// </summary>
        public void DiveAt(Vector3 spot, Vector3 hover, float hoverFor, float radius, System.Action<SlimeBomber> landed)
        {
            atSpot = true;
            spotAt = spot;
            spotHover = hover;
            spotHoverFor = Mathf.Max(0f, hoverFor);
            spotRadius = Mathf.Max(0.05f, radius);
            spotLanded = landed;
        }

        /// <summary>
        /// Flies round the player first (user 2026-12-10, Shooting Slimes: "before slamming at Player's face, they would fly
        /// around a bit"): after its drop it circles the player Radius metres out, Height metres over Floor (a world
        /// height), for Seconds, bobbing, then comes to the face as usual, hovering Hover metres in front (0 = its own).
        /// Call right after Launch.
        /// </summary>
        public void Roam(float seconds, float radius, float height, float floor, float hover = 0f)
        {
            roamSeconds = Mathf.Max(0f, seconds);
            roamRadius = Mathf.Max(0.5f, radius);
            roamHeight = height;
            roamFloor = floor;
            roamTurn = Random.value < 0.5f ? -1f : 1f;
            if (hover > 0f) hoverDistance = hover;
        }

        /// <summary>Pops it now, with no EXP (e.g. its round is over).</summary>
        public void PopAway()
        {
            if (gone) return;
            if (hits != null) hits.noReward = true;
            SlimeKit.Play(popSounds, transform.position, volume * 0.6f, new Vector2(1f, 1.3f));
            Pop(false);
        }

        /// <summary>Starts it off: its colour, and how it's flung out (metres a second).</summary>
        public void Launch(Color colour, Vector3 push)
        {
            if (look == null) look = GetComponent<FlyingSlime>();
            look.Dress(colour, false);
            velocity = push;
            Enter(State.Drop);
        }

        private void Awake()
        {
            look = GetComponent<FlyingSlime>();
            TryGetComponent(out hits);
            divesLeft = dives;
            bornAt = Time.time;
            sideOffset = Random.Range(-0.35f, 0.35f);
        }

        private void OnEnable()
        {
            EnemyHitDamage.AnyHit += OnHit;
            EnemyHitDamage.WeakHit += OnWeakHit;
        }

        private void OnDisable()
        {
            EnemyHitDamage.AnyHit -= OnHit;
            EnemyHitDamage.WeakHit -= OnWeakHit;
            StopDiveSound();
        }

        private void StopDiveSound()
        {
            if (diveVoice != null) Destroy(diveVoice.gameObject);
            diveVoice = null;
        }

        private void Enter(State next)
        {
            state = next;
            stateAt = Time.time;
            // Its face warns: friendly until it winds up; "oh?" when it missed.
            look.Mood = next switch
            {
                State.WindUp or State.Dive => SlimeFeeling.Attack,
                State.Overshoot => SlimeFeeling.Alert,
                _ => SlimeFeeling.Calm,
            };
        }

        private float InState => Time.time - stateAt;

        private void Update()
        {
            if (gone) return;
            if (hits != null && hits.IsDead)
            {
                // Popped by the player (its EXP is the hit's).
                Burst(true);
                return;
            }
            var head = SlimeKit.Head;
            if (head == null) return;
            if (Time.time - bornAt > lifeSeconds)
            {
                Burst(false);
                return;
            }
            float dt = Time.deltaTime;
            var pos = transform.position;
            var eyes = head.position;
            // What it dives at: the spot it was sent at (Dive At), else the face.
            var aim = atSpot ? spotAt : eyes;
            switch (state)
            {
                case State.Drop:
                    // Plopped out: it drops a little, slowing, then flaps up.
                    velocity += Vector3.down * 4f * dt;
                    velocity = Vector3.Lerp(velocity, Vector3.zero, 1f - Mathf.Exp(-3f * dt));
                    pos += velocity * dt;
                    if (InState > 0.45f)
                    {
                        if (roamSeconds > 0f)
                        {
                            var from = pos - eyes;
                            roamAngle = Mathf.Atan2(from.z, from.x);
                            Enter(State.Roam);
                        }
                        else Enter(State.Approach);
                    }
                    break;
                case State.Roam:
                {
                    // Round the player, a little up and down, then in to the face.
                    roamAngle += roamTurn * (flySpeed * 1.6f / roamRadius) * dt;
                    var round = new Vector3(Mathf.Cos(roamAngle), 0f, Mathf.Sin(roamAngle)) * roamRadius;
                    var spot = new Vector3(eyes.x, roamFloor + roamHeight + Mathf.Sin(InState * 3.1f + sideOffset * 9f) * 0.35f, eyes.z) + round;
                    var want = spot - pos;
                    var desired = Vector3.ClampMagnitude(want * 3f, flySpeed * 1.8f);
                    velocity = Vector3.MoveTowards(velocity, desired, 10f * dt);
                    pos += velocity * dt;
                    Face(eyes, 6f);
                    if (InState >= roamSeconds) Enter(State.Approach);
                    break;
                }
                case State.Approach:
                {
                    var spot = HoverSpot(head);
                    var want = spot - pos;
                    var desired = want.sqrMagnitude > 0.0001f ? want.normalized * Mathf.Min(flySpeed, want.magnitude * 3f) : Vector3.zero;
                    velocity = Vector3.MoveTowards(velocity, desired, 8f * dt);
                    pos += velocity * dt;
                    // Sent at a spot it faces where it flies (it comes from far off); at the face, the face.
                    Face(atSpot ? spot : eyes, 8f);
                    if (want.magnitude < 0.12f) Enter(State.Hover);
                    break;
                }
                case State.Hover:
                {
                    // In front of the face (it follows the head), getting ready.
                    pos = Vector3.Lerp(pos, HoverSpot(head), 1f - Mathf.Exp(-6f * dt));
                    velocity = Vector3.zero;
                    Face(eyes, 10f);
                    if (InState >= (atSpot ? spotHoverFor : hoverSeconds))
                    {
                        look.WindUp(windUpSeconds);
                        lockedEyes = aim;
                        Enter(State.WindUp);
                    }
                    break;
                }
                case State.WindUp:
                    // Lock Aim At Wind-Up: it holds where it is, eyeing the spot it locked.
                    if (!lockAimAtWindUp) pos = Vector3.Lerp(pos, HoverSpot(head), 1f - Mathf.Exp(-6f * dt));
                    Face(lockAimAtWindUp ? lockedEyes : aim, 12f);
                    if (InState >= windUpSeconds)
                    {
                        diveFrom = pos;
                        diveTo = lockAimAtWindUp ? lockedEyes : aim;
                        StopDiveSound();
                        diveVoice = SlimeKit.PlayOn(diveSounds, transform, volume, divePitch);
                        Enter(State.Dive);
                    }
                    break;
                case State.Dive:
                {
                    // At the face, faster and faster (without Lock Aim At Wind-Up, following the head a little). Locked,
                    // it keeps one straight line through the spot, so a dodged dive flies on past it (re-aimed every
                    // frame at a fixed spot it would only jiggle there).
                    if (!lockAimAtWindUp) diveTo = Vector3.Lerp(diveTo, aim, 1f - Mathf.Exp(-2f * dt));
                    var way = lockAimAtWindUp ? diveTo - diveFrom : diveTo - pos;
                    float speed = Mathf.Lerp(diveSpeed.x, diveSpeed.y, Mathf.Clamp01(InState / 0.4f));
                    var dir = way.sqrMagnitude > 0.0001f ? way.normalized : transform.forward;
                    velocity = dir * speed;
                    pos += velocity * dt;
                    Face(pos + velocity, 15f);
                    if (atSpot)
                    {
                        // Sent at a spot: into it (it never bites the face on the way).
                        if ((spotAt - pos).magnitude <= spotRadius)
                        {
                            transform.position = pos;
                            LandAtSpot();
                            return;
                        }
                    }
                    else if ((eyes - pos).magnitude <= faceRadius)
                    {
                        HitFace();
                        return;
                    }
                    // Past where the face was (dodged): it carries on, then comes round again.
                    if (Vector3.Dot(pos - diveTo, diveTo - diveFrom) > 0f && (pos - diveTo).magnitude > 0.25f) Enter(State.Overshoot);
                    break;
                }
                case State.Overshoot:
                    velocity = Vector3.Lerp(velocity, Vector3.zero, 1f - Mathf.Exp(-3f * dt));
                    pos += velocity * dt;
                    if (InState > 0.6f)
                    {
                        divesLeft--;
                        if (divesLeft <= 0)
                        {
                            Burst(false);
                            return;
                        }
                        Enter(State.Approach);
                    }
                    break;
            }
            transform.position = pos;
        }

        // Lock Aim At Wind-Up: where the eyes were as it began to wind up.
        private Vector3 lockedEyes;

        // In front of the face, where the player looks (a little to one side), at eye height.
        private Vector3 HoverSpot(Transform head)
        {
            // Sent at a spot (Dive At): where it was told to hover.
            if (atSpot) return spotHover;
            var ahead = head.forward;
            ahead.y = 0f;
            if (ahead.sqrMagnitude < 0.0001f) ahead = Vector3.forward;
            ahead.Normalize();
            var right = Vector3.Cross(Vector3.up, ahead);
            return head.position + ahead * hoverDistance + right * sideOffset + Vector3.up * 0.05f;
        }

        private void Face(Vector3 target, float sharpness)
        {
            var to = target - transform.position;
            if (to.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), 1f - Mathf.Exp(-sharpness * Time.deltaTime));
        }

        // Splat on the face: the bite, its paint on the view, and it's gone.
        private void HitFace()
        {
            SlimeKit.HurtPlayer(faceShare);
            Game.VFX.PaintOnView.Splat(splatMaterial, Colour);
            SlimeKit.Play(faceSounds, transform.position, volume, new Vector2(0.95f, 1.1f));
            if (hits != null) hits.noReward = true;
            FaceHit?.Invoke(this);
            Pop(false);
        }

        // Dive At: into the spot (the pot): a splat there, Landed, and it's gone.
        private void LandAtSpot()
        {
            SlimeKit.Play(faceSounds, transform.position, volume, new Vector2(0.85f, 1f));
            if (hits != null) hits.noReward = true;
            spotLanded?.Invoke(this);
            Pop(false);
        }

        // Hit but not hurt to death: knocked back, then it comes again.
        private void OnHit(EnemyHitDamage who, HitResult hit)
        {
            if (who != hits || gone || (hits != null && hits.IsDead)) return;
            Knocked(1f);
        }

        private void OnWeakHit(EnemyHitDamage who)
        {
            if (who != hits || gone) return;
            Knocked(0.6f);
        }

        private void Knocked(float strength)
        {
            StopDiveSound();
            var head = SlimeKit.Head;
            var from = head != null ? head.position : transform.position - transform.forward;
            look.Bonk(from, strength);
            var away = transform.position - from;
            velocity = (away.sqrMagnitude > 0.0001f ? away.normalized : -transform.forward) * 2.5f * strength + Vector3.up * 0.5f;
            Enter(State.Overshoot);
            look.Mood = SlimeFeeling.Dizzy;
        }

        private void Burst(bool byPlayer)
        {
            if (byPlayer) SlimeKit.Play(popSounds, transform.position, volume, new Vector2(1f, 1.3f));
            Pop(byPlayer);
        }

        private void Pop(bool byPlayer)
        {
            if (gone) return;
            gone = true;
            state = State.Gone;
            // Popped however (a punch, a blast, the face): its swoosh stops with it.
            StopDiveSound();
            var head = SlimeKit.Head;
            look.Pop(byPlayer && head != null ? head.position : (Vector3?)null);
        }
    }
}
