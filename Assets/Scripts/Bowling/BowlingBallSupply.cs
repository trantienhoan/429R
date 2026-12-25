using System.Collections;
using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Game.Bowling
{
    /// <summary>
    /// Grows bowling pumpkins out of the pad's sprout spots: at most Max On Pad on the pad at once, and only at the first
    /// Open Spots spots (the vines grown so far). When there are fewer, it waits Regrow Delay, then grows a new one at
    /// the free open spot most in front of the player (never right under them): it starts tiny with a puff and a whoosh
    /// and grows over Grow Seconds, and can only be picked up once grown. With a Growing Pumpkin set, it grows the way
    /// the Pumpkin_Tree grows its pumpkins: the tree's green pumpkin grows at the spot, then a puff and the ball is there.
    /// No new ball while Max Alive of its balls exist
    /// (on the pad or rolling). A ball stuck off the pad (on a lane, too slow to reach anything) pops after Stall
    /// Seconds. Put it on a child aligned with the pad (its local X/Z run along the pad's sides); the balls become its
    /// children. Begin starts it; Stop And Clear pops every ball it made.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BowlingBallSupply : MonoBehaviour
    {
        [Header("Balls")]
        [Tooltip("The ball to grow (Prefabs/Bowling/Bowling_Ball).")]
        [SerializeField] private GameObject ballPrefab;
        [Tooltip("Where balls grow, on the pad. A spot is used only when no ball is near it.")]
        [SerializeField] private Transform[] spots;
        [Tooltip("Most balls on the pad at once (growing ones count).")]
        [Min(1)]
        [SerializeField] private int maxOnPad = 2;
        [Tooltip("Only the first this many spots are used (the stage opens more as vines grow).")]
        [Min(0)]
        [SerializeField] private int openSpots = 8;
        [Tooltip("No new ball while this many of its balls exist (on the pad, held or rolling).")]
        [Min(1)]
        [SerializeField] private int maxAlive = 9;
        [Tooltip("Seconds a ball takes to grow.")]
        [Min(0.1f)]
        [SerializeField] private float growSeconds = 3f;
        [Tooltip("Seconds to wait, once there are too few balls on the pad, before the next one starts growing.")]
        [Min(0f)]
        [SerializeField] private float regrowDelay = 1f;

        [Header("Grows like the Pumpkin Tree's pumpkins")]
        [Tooltip("Optional (2026-12-02, user: \"check Pumpkin_Tree, see how normal pumpkin grow, reuse it\"): the Pumpkin_Tree's " +
                 "growing pumpkin, Prefabs/Items/Breakable/pumpkin_growing. Only its look is used (mesh and materials; not its " +
                 "FSM, collider or the tree pumpkin it turns into). As on the tree, the green pumpkin grows at the spot, " +
                 "straight from Growing From of its size to the ball's (the tree's Tween Scale), then a puff and the real ball " +
                 "takes its place (as the ripe Pumpkin_On_Tree does on the tree). Empty: the ball itself grows, as before.")]
        [SerializeField] private GameObject growingPumpkin;
        [Tooltip("The growing pumpkin starts at this share of its full size (the tree's: 0.1).")]
        [Range(0.01f, 1f)]
        [SerializeField] private float growingFrom = 0.1f;

        [Header("From the sky (gate 3's snowball bowling)")]
        [Tooltip("User 2026-12-10: \"remove the vines that grown pumpkin, it's snowball bowling now, make snowball bowling keep " +
                 "coming from the sky\". On: no growing; each new ball drops from Sky Height straight down onto its spot (a " +
                 "tumble, faster and faster), lands with a puff of snow and a splat, squashes a little and can be picked up. " +
                 "Off: they grow (as before).")]
        [SerializeField] private bool fromSky;
        [Tooltip("How high over its spot a ball starts falling, in metres.")]
        [Min(1f)] [SerializeField] private float skyHeight = 10f;
        [Tooltip("Seconds a ball takes to fall.")]
        [Min(0.2f)] [SerializeField] private float fallSeconds = 1.1f;
        [Tooltip("Its puff of snow on landing (Snow_Jump_Landing).")]
        [SerializeField] private GameObject landPuff;
        [Min(0f)] [SerializeField] private float landPuffScale = 0.35f;
        [Tooltip("Played where it will land as it starts falling (whoosh), and as it lands (a snowy splat).")]
        [SerializeField] private AudioClip fallSound;
        [SerializeField] private AudioClip landSound;
        [Range(0f, 1f)] [SerializeField] private float landVolume = 0.8f;
        [Tooltip("User 2026-12-10: \"make the Bowling Snowball grow from small to big\". It falls this small (of its full " +
                 "size) and, on the snow, grows to full size in Sky Grow Seconds, rolling a little as if it gathered snow. " +
                 "1: it falls full size (no growing).")]
        [Range(0.05f, 1f)] [SerializeField] private float skyStartSize = 0.3f;
        [Min(0.1f)] [SerializeField] private float skyGrowSeconds = 1.2f;
        [Tooltip("How far it rolls while it grows (degrees).")]
        [SerializeField] private float skyGrowRoll = 300f;

        /// <summary>The ball it makes (prefab).</summary>
        public GameObject BallPrefab => ballPrefab;

        /// <summary>Balls drop from the sky instead of growing.</summary>
        public bool FromSky
        {
            get => fromSky;
            set => fromSky = value;
        }

        public int MaxAlive
        {
            get => maxAlive;
            set => maxAlive = Mathf.Max(1, value);
        }

        [Header("Pad")]
        [Tooltip("Half the pad's width, in metres, along this object's local X and Z (dirt 5 m: 2.5 + 0.1 = 2.6). " +
                 "A ball inside it is on the pad.")]
        [Min(0.1f)]
        [SerializeField] private float padHalfSize = 2.6f;
        [Tooltip("A ball off the pad that has moved slower than Stall Speed this many seconds is popped.")]
        [Min(0.5f)]
        [SerializeField] private float stallSeconds = 8f;
        [Tooltip("Slower than this, in metres per second, a ball off the pad counts as stuck.")]
        [Min(0f)]
        [SerializeField] private float stallSpeed = 0.2f;
        [Tooltip("A spot closer than this to the player's feet, in metres, is skipped.")]
        [Min(0f)]
        [SerializeField] private float keepFromHead = 0.6f;
        [Tooltip("A spot with a ball closer than this, in metres, is taken.")]
        [Min(0.1f)]
        [SerializeField] private float spotTaken = 0.5f;

        [Header("Look and sound")]
        [Tooltip("Puff when a ball starts growing or pops (Smoke_Flash_Small_Puff).")]
        [SerializeField] private GameObject puff;
        [Tooltip("Size of the puff (Smoke_Flash_Small_Puff's root is scale 3, so about 0.5).")]
        [Min(0f)]
        [SerializeField] private float puffScale = 0.5f;
        [Tooltip("Played when a ball starts growing (whoosh).")]
        [SerializeField] private AudioClip growSound;
        [Tooltip("Played when a stuck ball pops, and when the balls are cleared (bubble_pop_1).")]
        [SerializeField] private AudioClip popSound;
        [Tooltip("Volume of both sounds.")]
        [Range(0f, 1f)]
        [SerializeField] private float volume = 0.7f;

        [Header("Fall edge")]
        [Tooltip("A ball (not held) that reaches a Fall Edge (past a lane's end, off the dirt or a lane's side) breaks at " +
                 "once: a puff and this sound (user, 2026-11-23: \"ball goes to fall edge = break\"); a new one grows in a cup. " +
                 "Off: it falls out of sight as anything else does.")]
        [SerializeField] private bool breakAtFallEdge = true;
        [Tooltip("A ball (not held) this far below the ball supply breaks too (one that slipped between the Fall Edges).")]
        [Min(0.5f)]
        [SerializeField] private float breakBelow = 4f;
        [Tooltip("The break (pumpkin_explode_1). Empty: the pop sound.")]
        [SerializeField] private AudioClip breakSound;
        [Range(0f, 1f)]
        [SerializeField] private float breakVolume = 0.8f;
        [Tooltip("Size of the break's puff.")]
        [Min(0f)]
        [SerializeField] private float breakPuffScale = 1f;

        private sealed class Ball
        {
            public GameObject go;
            public Rigidbody body;
            public XRGrabInteractable grab;
            public bool growing;
            public float stillFor;
        }

        private readonly List<Ball> balls = new();
        private readonly List<Rigidbody> live = new();
        private float waited;
        private Transform head;
        private XROrigin origin;

        /// <summary>True between Begin and Stop And Clear: balls keep growing.</summary>
        public bool Running { get; private set; }

        /// <summary>Balls on the pad (grown or still growing).</summary>
        public int OnPad
        {
            get
            {
                int n = 0;
                foreach (var ball in balls)
                {
                    if (ball.go != null && (ball.growing || IsOnPad(ball.go.transform.position))) n++;
                }
                return n;
            }
        }

        /// <summary>Every live ball it made.</summary>
        public int Alive
        {
            get
            {
                int n = 0;
                foreach (var ball in balls)
                {
                    if (ball.go != null) n++;
                }
                return n;
            }
        }

        /// <summary>Most balls on the pad at once (growing ones count); at least 1.</summary>
        public int MaxOnPad
        {
            get => maxOnPad;
            set => maxOnPad = Mathf.Max(1, value);
        }

        /// <summary>Only spots 0 .. Open Spots - 1 grow balls (clamped to the spots there are).</summary>
        public int OpenSpots
        {
            get => openSpots;
            set => openSpots = Mathf.Clamp(value, 0, spots != null ? spots.Length : 0);
        }

        /// <summary>Its live balls that have finished growing and are not held (rolling or lying about).</summary>
        public IReadOnlyList<Rigidbody> Balls
        {
            get
            {
                live.Clear();
                foreach (var ball in balls)
                {
                    if (ball.go == null || ball.growing || ball.body == null) continue;
                    if (ball.grab != null && ball.grab.isSelected) continue;
                    live.Add(ball.body);
                }
                return live;
            }
        }

        /// <summary>A ball was just made and starts to grow or fall (Snow Bowling dresses it: gold, rubber...).</summary>
        public event System.Action<GameObject> Made;

        /// <summary>The puff as a ball starts to grow.</summary>
        public float PuffScale { get => puffScale; set => puffScale = value; }

        /// <summary>Other places for the balls than its own (Snow Bowling's stands), used up to this near the player's feet.</summary>
        public void UseSpots(Transform[] places, float nearFeet)
        {
            spots = places;
            openSpots = maxOnPad = places.Length;
            keepFromHead = nearFeet;
        }

        /// <summary>A ball has finished growing and can be picked up.</summary>
        public event System.Action<GameObject> Grown;

        /// <summary>Starts growing balls: the first ones at once (ready after Grow Seconds).</summary>
        public void Begin()
        {
            if (ballPrefab == null)
            {
                Debug.LogError("[Bowling] Ball Supply has no ball prefab.", this);
                return;
            }
            Running = true;
            waited = 0f;
            for (int i = OnPad; i < maxOnPad; i++)
            {
                if (!Sprout()) break;
            }
        }

        /// <summary>Stops growing and pops every ball it made, held ones too (they're let go of first).</summary>
        public void StopAndClear()
        {
            Running = false;
            StopAllCoroutines();
            bool any = false;
            foreach (var ball in balls)
            {
                if (ball.go == null) continue;
                LetGo(ball.grab);
                Puff(ball.go.transform.position);
                Destroy(ball.go);
                any = true;
            }
            balls.Clear();
            if (any) Sound(popSound, transform.position);
        }

        private void OnDestroy()
        {
            // Balls that left their parent (carried off) go with the supply.
            foreach (var ball in balls)
            {
                if (ball.go != null && !ball.go.transform.IsChildOf(transform)) Destroy(ball.go);
            }
            balls.Clear();
        }

        private void Update()
        {
            balls.RemoveAll(b => b.go == null);
            float dt = Time.deltaTime;
            for (int i = balls.Count - 1; i >= 0; i--)
            {
                var ball = balls[i];
                if (ball.growing || ball.body == null) continue;
                bool held = ball.grab != null && ball.grab.isSelected;
                var middle = ball.body.worldCenterOfMass;
                if (!held && breakAtFallEdge && (Game.Locomotion.FallEdge.Covers(middle) || middle.y < transform.position.y - breakBelow))
                {
                    Break(ball.go.transform.position);
                    Destroy(ball.go);
                    balls.RemoveAt(i);
                    continue;
                }
                var v = ball.body.linearVelocity;
                if (held || ball.body.isKinematic || IsOnPad(ball.go.transform.position) ||
                    new Vector2(v.x, v.z).magnitude >= stallSpeed)
                {
                    ball.stillFor = 0f;
                    continue;
                }
                ball.stillFor += dt;
                if (ball.stillFor < stallSeconds) continue;
                Puff(ball.go.transform.position);
                Sound(popSound, ball.go.transform.position);
                Destroy(ball.go);
                balls.RemoveAt(i);
            }

            if (!Running || ballPrefab == null) return;
            if (OnPad >= maxOnPad || Alive >= maxAlive)
            {
                waited = 0f;
                return;
            }
            waited += dt;
            if (waited >= regrowDelay && Sprout()) waited = 0f;
        }

        // ------------------------------------------------------------------ growing

        private bool Sprout()
        {
            if (Alive >= maxAlive) return false;
            var spot = PickSpot();
            if (spot == null) return false;
            // Made at full size first, so the ball's Bowling Roll Assist reads its real radius in Awake.
            var go = Instantiate(ballPrefab, spot.position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), transform);
            var ball = new Ball
            {
                go = go,
                body = go.GetComponent<Rigidbody>(),
                grab = go.GetComponent<XRGrabInteractable>(),
                growing = true,
            };
            // Rests on the dirt and rolls on the lanes (their Teleport layer; the cups held the grown pumpkins up).
            if (ball.body != null) ball.body.includeLayers = ball.body.includeLayers.value | BowlingLayout.FloorMask;
            balls.Add(ball);
            Made?.Invoke(go);
            StartCoroutine(fromSky ? Fall(ball, spot.position) : Grow(ball, spot.position));
            return true;
        }

        // From tiny to full size, sitting on the floor. With a Growing Pumpkin: the tree's way (its green pumpkin grows
        // straight at the spot, then the ball takes its place with a puff); the hidden ball grows with it, so it is as
        // solid as what shows and pushes things aside gently (a ball turning up full size in a chest would be shot off).
        // Without: the ball itself grows, with a little overshoot (PlayGroundField.GrowIn's curve).
        private IEnumerator Grow(Ball ball, Vector3 floor)
        {
            var go = ball.go;
            var full = go.transform.localScale;
            float lift = Lift(go);
            var mode = CollisionDetectionMode.Discrete;
            var smoothing = RigidbodyInterpolation.None;
            if (ball.body != null)
            {
                mode = ball.body.collisionDetectionMode;
                smoothing = ball.body.interpolation;
                ball.body.interpolation = RigidbodyInterpolation.None; // moved by hand while it grows
                // Kinematic bodies can't use Continuous Dynamic.
                ball.body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                ball.body.isKinematic = true;
            }
            if (ball.grab != null) ball.grab.enabled = false;
            Puff(floor + Vector3.up * 0.2f);
            Sound(growSound, floor);

            var look = TreeLook(go, floor);
            if (look != null)
            {
                for (float t = 0f; t < growSeconds; t += Time.deltaTime)
                {
                    if (go == null) yield break;
                    float s = Mathf.Lerp(growingFrom, 1f, t / growSeconds);
                    go.transform.localScale = full * s;
                    go.transform.position = floor + Vector3.up * (lift * s);
                    look.Place(s);
                    yield return null;
                }
                if (go == null) yield break;
                look.Ripe();
                Puff(go.transform.position);
            }
            else
            {
                go.transform.localScale = full * 0.05f;
                go.transform.position = floor + Vector3.up * (lift * 0.05f);
                for (float t = 0f; t < growSeconds; t += Time.deltaTime)
                {
                    if (go == null) yield break;
                    float k = t / growSeconds;
                    float s = Mathf.SmoothStep(0.05f, 1f, k) + Mathf.Sin(k * Mathf.PI) * 0.08f;
                    go.transform.localScale = full * s;
                    go.transform.position = floor + Vector3.up * (lift * s);
                    yield return null;
                }
                if (go == null) yield break;
            }

            go.transform.localScale = full;
            go.transform.position = floor + Vector3.up * lift;
            if (ball.body != null)
            {
                ball.body.isKinematic = false;
                ball.body.collisionDetectionMode = mode;
                ball.body.interpolation = smoothing;
                ball.body.linearVelocity = Vector3.zero;
                ball.body.angularVelocity = Vector3.zero;
            }
            if (ball.grab != null) ball.grab.enabled = true;
            ball.growing = false;
            ball.stillFor = 0f;
            Grown?.Invoke(go);
        }

        // From the sky: small (Sky Start Size), Sky Height over its spot, falling faster and faster (t squared) with a tumble;
        // on the floor a puff of snow, a splat and a quick squash; then it grows to full size, rolling a little (gathering
        // snow), and it's a ball like any other (no second puff: five land round the player at a round's start).
        private IEnumerator Fall(Ball ball, Vector3 floor)
        {
            var go = ball.go;
            var full = go.transform.localScale;
            float lift = Lift(go);
            var mode = CollisionDetectionMode.Discrete;
            var smoothing = RigidbodyInterpolation.None;
            if (ball.body != null)
            {
                mode = ball.body.collisionDetectionMode;
                smoothing = ball.body.interpolation;
                ball.body.interpolation = RigidbodyInterpolation.None;
                ball.body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                ball.body.isKinematic = true;
            }
            if (ball.grab != null) ball.grab.enabled = false;
            float small = Mathf.Clamp(skyStartSize, 0.05f, 1f);
            var smallScale = full * small;
            go.transform.localScale = smallScale;
            var land = floor + Vector3.up * (lift * small);
            var top = land + Vector3.up * skyHeight;
            var axis = Vector3.Cross(Vector3.up, Random.onUnitSphere);
            if (axis.sqrMagnitude < 0.01f) axis = Vector3.right;
            axis.Normalize();
            var turn = go.transform.rotation;
            go.transform.position = top;
            if (fallSound != null) AudioSource.PlayClipAtPoint(fallSound, land, volume);
            for (float t = 0f; t < fallSeconds; t += Time.deltaTime)
            {
                if (go == null) yield break;
                float k = t / fallSeconds;
                go.transform.SetPositionAndRotation(Vector3.LerpUnclamped(top, land, k * k), Quaternion.AngleAxis(540f * k, axis) * turn);
                yield return null;
            }
            if (go == null) yield break;
            go.transform.position = land;
            if (landPuff != null && landPuffScale > 0f) EffectPool.Play(landPuff, floor + Vector3.up * 0.05f, landPuffScale * Mathf.Lerp(0.6f, 1f, small));
            if (landSound != null && landVolume > 0f) AudioSource.PlayClipAtPoint(landSound, land, landVolume);
            // The squash: flat and wide, then a little tall, then round (its bottom on the floor).
            const float squash = 0.3f;
            for (float t = 0f; t < squash; t += Time.deltaTime)
            {
                if (go == null) yield break;
                float k = t / squash;
                float s = Mathf.Sin(k * Mathf.PI * 2f) * (1f - k) * 0.22f;
                var scale = new Vector3(smallScale.x * (1f + s * 0.7f), smallScale.y * (1f - s), smallScale.z * (1f + s * 0.7f));
                go.transform.localScale = scale;
                go.transform.position = floor + Vector3.up * (lift * small * (1f - s));
                yield return null;
            }
            if (go == null) yield break;
            go.transform.localScale = smallScale;
            go.transform.position = land;
            // The growing: small to full size (a little past it, then back), its bottom on the floor, rolling one way.
            if (small < 0.999f)
            {
                var roll = Vector3.Cross(Vector3.up, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward).normalized;
                var start = go.transform.rotation;
                for (float t = 0f; t < skyGrowSeconds; t += Time.deltaTime)
                {
                    if (go == null) yield break;
                    float k = t / skyGrowSeconds;
                    float eased = 1f - (1f - k) * (1f - k);
                    float s = Mathf.Lerp(small, 1f, Mathf.SmoothStep(0f, 1f, k)) + Mathf.Sin(k * Mathf.PI) * 0.06f;
                    go.transform.localScale = full * s;
                    go.transform.SetPositionAndRotation(floor + Vector3.up * (lift * s), Quaternion.AngleAxis(skyGrowRoll * eased, roll) * start);
                    yield return null;
                }
                if (go == null) yield break;
            }
            go.transform.localScale = full;
            land = floor + Vector3.up * lift;
            go.transform.position = land;
            if (ball.body != null)
            {
                ball.body.isKinematic = false;
                ball.body.collisionDetectionMode = mode;
                ball.body.interpolation = smoothing;
                ball.body.linearVelocity = Vector3.zero;
                ball.body.angularVelocity = Vector3.zero;
            }
            if (ball.grab != null) ball.grab.enabled = true;
            ball.growing = false;
            ball.stillFor = 0f;
            Grown?.Invoke(go);
        }

        // The Pumpkin_Tree's growing pumpkin as a look only: a child of the ball (it goes when the ball goes), turned as
        // the ball, its bottom on the floor at the spot, as wide as the ball at full size. The ball's own renderers are
        // off until Ripe (its colliders stay: it grows with the look). Null without a Growing Pumpkin (or one with no mesh).
        private GrowingLook TreeLook(GameObject ball, Vector3 floor)
        {
            if (growingPumpkin == null || !growingPumpkin.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null ||
                !growingPumpkin.TryGetComponent(out MeshRenderer source)) return null;
            var mesh = filter.sharedMesh;
            var b = mesh.bounds;
            float width = Mathf.Max(b.size.x, b.size.z) * Mathf.Abs(growingPumpkin.transform.localScale.x);
            float radius = Radius(ball);
            if (width < 0.001f || radius <= 0f) return null;

            var look = new GrowingLook
            {
                ball = ball.transform,
                floor = floor,
                bottom = new Vector3(b.center.x, b.min.y, b.center.z) * Mathf.Abs(growingPumpkin.transform.localScale.x),
                fullScale = 2f * radius / width,
                renderers = ball.GetComponentsInChildren<Renderer>(),
            };
            look.rendererOn = new bool[look.renderers.Length];
            for (int i = 0; i < look.renderers.Length; i++)
            {
                look.rendererOn[i] = look.renderers[i].enabled;
                look.renderers[i].enabled = false;
            }
            look.go = new GameObject("Growing Pumpkin (Pumpkin Tree look)");
            look.go.transform.SetParent(ball.transform, false);
            look.go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var shown = look.go.AddComponent<MeshRenderer>();
            shown.sharedMaterials = source.sharedMaterials;
            shown.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            look.Place(growingFrom);
            return look;
        }

        private sealed class GrowingLook
        {
            public GameObject go;
            public Transform ball;
            public Vector3 floor, bottom;
            public float fullScale;
            public Renderer[] renderers;
            public bool[] rendererOn;

            // Its size as this share of full, its bottom kept on the floor.
            public void Place(float share)
            {
                if (go == null || ball == null) return;
                float s = fullScale * share;
                go.transform.position = floor - ball.rotation * (bottom * s);
                go.transform.localScale = Vector3.one * (s / Mathf.Max(0.0001f, Mathf.Abs(ball.lossyScale.x)));
            }

            // The green pumpkin goes; the ball shows.
            public void Ripe()
            {
                if (go != null) Destroy(go);
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i] != null) renderers[i].enabled = rendererOn[i];
                }
            }
        }

        // The ball's radius at full size (its sphere), or 0.
        private static float Radius(GameObject go)
        {
            if (!go.TryGetComponent(out SphereCollider sphere)) return 0f;
            var scale = go.transform.lossyScale;
            return sphere.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
        }

        // How far above the floor the ball's pivot sits when it rests on it, at full size.
        private static float Lift(GameObject go)
        {
            var t = go.transform;
            if (go.TryGetComponent(out SphereCollider sphere))
            {
                var scale = t.lossyScale;
                float r = sphere.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
                float centre = t.TransformPoint(sphere.center).y - t.position.y;
                return Mathf.Max(0f, r - centre) + 0.005f;
            }
            if (go.GetComponentInChildren<Collider>() is { } other) return Mathf.Max(0f, t.position.y - other.bounds.min.y) + 0.005f;
            return 0.2f;
        }

        // The free spot most in front of the player, not right under them.
        private Transform PickSpot()
        {
            if (spots == null || spots.Length == 0) return null;
            FindHead();
            var feet = head != null ? new Vector3(head.position.x, 0f, head.position.z) : transform.position;
            var forward = head != null ? Vector3.ProjectOnPlane(head.forward, Vector3.up) : transform.forward;
            if (forward.sqrMagnitude < 0.0001f) forward = transform.forward;
            forward.Normalize();

            Transform best = null;
            float bestScore = float.MinValue;
            int open = Mathf.Min(openSpots, spots.Length);
            for (int i = 0; i < open; i++)
            {
                var spot = spots[i];
                if (spot == null || IsTaken(spot.position)) continue;
                var toSpot = spot.position - feet;
                toSpot.y = 0f;
                if (toSpot.magnitude < keepFromHead) continue;
                float score = Vector3.Dot(toSpot.normalized, forward);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = spot;
                }
            }
            return best;
        }

        private bool IsTaken(Vector3 spot)
        {
            foreach (var ball in balls)
            {
                if (ball.go == null) continue;
                var d = ball.go.transform.position - spot;
                d.y = 0f;
                if (d.sqrMagnitude < spotTaken * spotTaken) return true;
            }
            return false;
        }

        private bool IsOnPad(Vector3 position)
        {
            var local = transform.InverseTransformPoint(position);
            return Mathf.Abs(local.x) <= padHalfSize && Mathf.Abs(local.z) <= padHalfSize;
        }

        private void FindHead()
        {
            if (head != null) return;
            if (origin == null) origin = FindAnyObjectByType<XROrigin>();
            head = origin != null && origin.Camera != null ? origin.Camera.transform
                : (Camera.main != null ? Camera.main.transform : null);
        }

        // ------------------------------------------------------------------ helpers

        private static void LetGo(XRGrabInteractable grab)
        {
            if (grab == null || !grab.isSelected || grab.interactionManager == null) return;
            grab.interactionManager.CancelInteractableSelection((IXRSelectInteractable)grab);
        }

        // A ball breaking at a fall edge: a bigger puff and the break sound.
        private void Break(Vector3 at)
        {
            if (puff != null && breakPuffScale > 0f) EffectPool.Play(puff, at, breakPuffScale);
            var clip = breakSound != null ? breakSound : popSound;
            if (clip != null && breakVolume > 0f) AudioSource.PlayClipAtPoint(clip, at, breakVolume);
        }

        private void Puff(Vector3 at)
        {
            if (puff != null) EffectPool.Play(puff, at, puffScale);
        }

        private void Sound(AudioClip clip, Vector3 at)
        {
            if (clip != null) AudioSource.PlayClipAtPoint(clip, at, volume);
        }
    }
}
