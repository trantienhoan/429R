using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Bonus
{
    /// <summary>
    /// Slime racers on the Snowman Bridge (user, 2026-12-10: "Add some slime bot to go with Player. Some are smart, some
    /// are careful, some are hasty, some even jump on other to make them go with them when they are about to get
    /// punched"; picked: 6 racers, the clinger can jump on the player too). Little slimes (the Giant Slime model in
    /// the slimes' own glossy jelly paint, one colour per kind: "look more like slimes, not pumpkins", then "use the old slime
    /// model") line up beside the player and hop over the bridge while the snowman sings, leaving splats of their paint on
    /// the snow ("make them drop some paint on the snow as they move"):
    /// - SMART (blue): quick, and stops just before he turns; caught now and then.
    /// - CAREFUL (green): slow, starts late and stops early; hardly ever caught, often runs out of time.
    /// - HASTY (orange): fast, stops at the very last moment; caught about half the time.
    /// - CLINGER (purple): likes company and walks near the others. Caught, it jumps on the nearest racer within Leap Reach
    ///   (a slime, or the player's head) so they're punched off together: the player on its head is caught, as if they
    ///   moved (the rocket punch).
    /// A racer still moving when he looks is caught: it shivers, then the snowman throws a real rocket punch at it (the
    /// stage's: the boss's punch clip, the fist fires off the end of the arm, left and right in turn with the player's and
    /// the others') and knocks it off the bridge into the fog. It's back at the start
    /// Respawn Seconds later. One that reaches him waits by him and cheers. Racers never change the player's prize, never
    /// block or push the player (no colliders: the player walks through them) and stay out of their way while walking.
    /// While he looks, a racer that stopped is perfectly still. Everything is on the stage (Daruma Stage hooks: Song Ends
    /// At, Look Delay, Catch Player). Tools > 429 Game > Gates > Set Up Snowman Bridge puts it on; Snowman Bridge Racers
    /// Off takes it off.
    /// </summary>
    [RequireComponent(typeof(DarumaStage))]
    public class DarumaRacers : MonoBehaviour
    {
        public enum Kind { Smart, Careful, Hasty, Clinger }

        [Header("Racers")]
        [Tooltip("The racer's look (the Giant Slime model); shrunk to Height, its front along +Z.")]
        [SerializeField] private GameObject model;
        [SerializeField] private float height = 0.55f;
        [Tooltip("The white slime paint its colour goes on (the model's own texture is red paint: a colour on that comes out dark).")]
        [SerializeField] private Texture paint;
        [Tooltip("The body's material (429/Slime Lit with no paint map: one jelly colour, tinted per racer). Empty = the model's own.")]
        [SerializeField] private Material bodyMaterial;
        [Tooltip("The eyes' and the smile's material (the slimes' atlas: glowing eyes, a dark smile). Empty = the model's own.")]
        [SerializeField] private Material faceMaterial;
        [SerializeField] private Kind[] racers = { Kind.Smart, Kind.Hasty, Kind.Careful, Kind.Clinger, Kind.Hasty, Kind.Smart };
        [SerializeField] private Color smartColour = new(0.3f, 0.6f, 1f);
        [SerializeField] private Color carefulColour = new(0.4f, 0.95f, 0.45f);
        [SerializeField] private Color hastyColour = new(1f, 0.5f, 0.15f);
        [SerializeField] private Color clingerColour = new(0.8f, 0.35f, 1f);
        [Tooltip("Metres a second hopping along: smart, careful, hasty, clinger (each racer +-12%).")]
        [SerializeField] private Vector4 speeds = new(1.35f, 0.8f, 1.9f, 1.2f);
        [Tooltip("The chance a look catches it still moving: smart, careful, hasty, clinger.")]
        [SerializeField] private Vector4 caughtChance = new(0.08f, 0.03f, 0.45f, 0.25f);
        [Tooltip("Half the bridge's width and the start platform's (metres); racers keep 0.3 m in from the edge.")]
        [SerializeField] private float bridgeHalfWidth = 2f;
        [SerializeField] private float startHalfWidth = 2.6f;
        [SerializeField] private float hostHalfWidth = 3.5f;
        [Tooltip("A caught clinger jumps on a racer (or the player) this near (metres, along the floor).")]
        [SerializeField] private float leapReach = 1.5f;
        [SerializeField] private float respawnSeconds = 3f;

        [Tooltip("The size of the snowman's rocket punch's flash and blast on a racer, times the player's.")]
        [Min(0.1f)] [SerializeField] private float hitScale = 0.6f;
        [Tooltip("The puff a racer comes back in at the start.")]
        [SerializeField] private GameObject popEffect;

        [Header("Paint on the snow: each hop leaves a splat of its colour")]
        [Tooltip("A soft round blob, alpha blended (the Paint Bees' floor splat). Empty = no paint.")]
        [SerializeField] private Material paintMaterial;
        [Tooltip("A splat's size across, metres (random between).")]
        [SerializeField] private Vector2 paintSize = new(0.2f, 0.34f);
        [Tooltip("The chance a hop leaves one.")]
        [Range(0f, 1f)]
        [SerializeField] private float paintChance = 0.85f;
        [Tooltip("Seconds a splat stays (it fades at the end).")]
        [Min(1f)]
        [SerializeField] private float paintSeconds = 14f;
        [Tooltip("The paint's shade of the racer's colour: 1 = the same, lower = darker.")]
        [Range(0.3f, 1.2f)]
        [SerializeField] private float paintShade = 0.85f;

        [Header("Sounds")]
        [SerializeField] private AudioClip caughtSound;
        [SerializeField] private AudioClip hitSound;
        [SerializeField] private AudioClip fallSound;
        [SerializeField] private AudioClip popSound;
        [SerializeField] private AudioClip giggleSound;
        [SerializeField] private AudioClip cheerSound;

        // For tests and notes.
        public int RacersCaught { get; private set; }
        public int RacersPunched { get; private set; }
        public int ClingerLeaps { get; private set; }
        public int PlayerGrabs { get; private set; }
        public int RacersHome { get; private set; }
        public int Splats { get; private set; }
        public string LastEvent { get; private set; } = "";
        public IReadOnlyList<Racer> All => list;

        public enum State { Stop, Go, Caught, Leap, Ride, Fly, Gone, Party }

        // Its drawn face: nervous while he looks, pleased at the end and up on a head.
        private static Game.Enemies.SlimeFeeling Feels(Racer r, bool looking) => r.state switch
        {
            State.Caught => Game.Enemies.SlimeFeeling.Hurt,
            State.Leap => Game.Enemies.SlimeFeeling.Attack,
            State.Ride or State.Party => Game.Enemies.SlimeFeeling.Laugh,
            State.Fly => Game.Enemies.SlimeFeeling.Dizzy,
            _ when r.pose > 0.5f => Game.Enemies.SlimeFeeling.Laugh,
            State.Stop when looking => Game.Enemies.SlimeFeeling.Alert,
            _ => Game.Enemies.SlimeFeeling.Calm,
        };

        public class Racer
        {
            public Kind kind;
            public Transform root, model;
            public Renderer[] skins;
            public Vector3 home;        // its spot at the start (stage space)
            public Vector3 pos;         // stage space, on the floor
            public State state;
            public float lane, speed;
            public float goAt = float.MaxValue, stopAt = -1f;
            public float hop, settle, timer, yaw;
            public float popIn = 1f;
            public Vector3 velocity, spinAxis;
            public Racer rideOn;
            public bool onPlayer;
            public int fallsAtRide;
            public Vector3 party;
            // Standing on its head (0-1), and off to do it (Stage Trials > Bridge > Show Off).
            public float pose;
            public bool showOff;
            public Game.Enemies.SlimeFace face;   // (the new slimes' drawn one; null on another model)
        }

        private DarumaStage stage;
        private readonly List<Racer> list = new();
        private readonly HashSet<Racer> sent = new();
        private bool wasSinging, wasLooking;
        private MaterialPropertyBlock block;
        private ParticleSystem paintSystem;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private void Start()
        {
            stage = GetComponent<DarumaStage>();
            if (model == null || stage == null) return;
            block = new MaterialPropertyBlock();
            MakePaint();
            float startZ = stage.StartSpot != null ? transform.InverseTransformPoint(stage.StartSpot.position).z : 0.2f;
            float pathEnd = stage.PathEnd != null ? transform.InverseTransformPoint(stage.PathEnd.position).z : 25.5f;
            float hostZ = stage.Host != null ? transform.InverseTransformPoint(stage.Host.transform.position).z : pathEnd + 3.5f;
            // Beside the player at the start, three each side (the player stands in the middle).
            int n = racers.Length;
            for (int i = 0; i < n; i++)
            {
                int side = i % 2 == 0 ? -1 : 1;
                int rank = i / 2;
                float x = side * Mathf.Min(startHalfWidth - 0.45f, 0.8f + rank * 0.65f);
                var r = Make(racers[i], i, new Vector3(x, 0f, startZ + 0.35f));
                r.lane = x * (bridgeHalfWidth - 0.35f) / Mathf.Max(0.01f, startHalfWidth - 0.45f);
                // Its place by the snowman (in front of him, spread out).
                float across = n > 1 ? Mathf.Lerp(-2.4f, 2.4f, i / (float)(n - 1)) : 0f;
                r.party = new Vector3(across, 0f, Mathf.Min(pathEnd + 1.1f + (i % 2) * 0.35f, hostZ - 1.8f));
                list.Add(r);
            }
        }

        private Racer Make(Kind kind, int i, Vector3 at)
        {
            var r = new Racer { kind = kind, home = at, pos = at, state = State.Stop };
            var go = new GameObject($"Racer {i} {kind}");
            r.root = go.transform;
            r.root.SetParent(transform, false);
            var look = Instantiate(model, r.root);
            look.name = "Look";
            foreach (var c in look.GetComponentsInChildren<Collider>(true)) Destroy(c);
            r.skins = look.GetComponentsInChildren<Renderer>(true);
            // Its size: Height tall, its bottom on the floor, its middle over the spot.
            look.transform.localPosition = Vector3.zero;
            look.transform.localRotation = Quaternion.identity;
            look.transform.localScale = Vector3.one;
            var bounds = MeasureBounds(r.skins, r.root);
            float scale = height / Mathf.Max(0.01f, bounds.size.y);
            look.transform.localScale = Vector3.one * scale;
            look.transform.localPosition = new Vector3(-bounds.center.x * scale, -bounds.min.y * scale, -bounds.center.z * scale);
            // A squash pivot at the bottom middle, between the racer and its look.
            var squash = new GameObject("Squash").transform;
            squash.SetParent(r.root, false);
            look.transform.SetParent(squash, true);
            r.model = squash;
            var colour = Colour(kind);
            foreach (var skin in r.skins)
            {
                if (skin == null) continue;
                skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                // The eyes and the smile keep their own colour.
                if (skin.name.IndexOf("eye", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                    skin.name.IndexOf("mouth", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    if (faceMaterial != null) skin.sharedMaterial = faceMaterial;
                    continue;
                }
                if (bodyMaterial != null) skin.sharedMaterial = bodyMaterial;
                skin.GetPropertyBlock(block);
                if (paint != null && !Game.Enemies.SlimeFace.HasFace(skin)) block.SetTexture(BaseMapId, paint);
                block.SetColor(BaseColorId, colour);
                block.SetColor(ColorId, colour);
                skin.SetPropertyBlock(block);
            }
            r.face = Game.Enemies.SlimeFace.Of(look.transform);
            float k = kind switch { Kind.Smart => speeds.x, Kind.Careful => speeds.y, Kind.Hasty => speeds.z, _ => speeds.w };
            r.speed = k * Random.Range(0.88f, 1.12f);
            Place(r, 0f, 1f, 1f);
            return r;
        }

        // The renderers' bounds in this space (from their local bounds: right for the model as it was made).
        private static Bounds MeasureBounds(Renderer[] renderers, Transform space)
        {
            bool any = false;
            var b = new Bounds();
            foreach (var r in renderers)
            {
                if (r == null || r is ParticleSystemRenderer) continue;
                var lb = r.localBounds;
                for (int c = 0; c < 8; c++)
                {
                    var corner = lb.center + Vector3.Scale(lb.extents, new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1));
                    var p = space.InverseTransformPoint(r.transform.TransformPoint(corner));
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; }
                    else b.Encapsulate(p);
                }
            }
            return b;
        }

        private Color Colour(Kind kind) => kind switch
        {
            Kind.Smart => smartColour,
            Kind.Careful => carefulColour,
            Kind.Hasty => hastyColour,
            _ => clingerColour,
        };

        private float Chance(Kind kind) => kind switch
        {
            Kind.Smart => caughtChance.x,
            Kind.Careful => caughtChance.y,
            Kind.Hasty => caughtChance.z,
            _ => caughtChance.w,
        };

        // ------------------------------------------------------------------ each frame

        private void Update()
        {
            if (stage == null || list.Count == 0) return;
            bool singing = stage.Singing && stage.Started && !stage.Over;
            bool looking = stage.Looking;
            if (singing && !wasSinging)
            {
                foreach (var r in list) Plan(r);
                PickShowOff();
            }
            if (looking && !wasLooking) CatchMoving();
            wasSinging = singing;
            wasLooking = looking;
            float dt = Time.deltaTime;
            foreach (var r in list)
            {
                Step(r, dt);
                Pose(r, dt);
                r.face?.Tick(Feels(r, looking));
            }
        }

        /// <summary>Times a slime passed the player to show off (tests).</summary>
        public int ShowOffs { get; private set; }

        // Now and then a quick one just behind the player hops past them (round them, as ever) and stops well before the
        // song ends, standing on its head: only while he sings, never in the way (no colliders), and down again with the
        // next song.
        private void PickShowOff()
        {
            foreach (var r in list) r.showOff = false;
            var trial = StageTrials.I.bridge;
            if (!trial.showOff || stage.SongEndsAt - Time.time < 1.8f || Random.value >= trial.showOffChance || !PlayerLocal(out var player)) return;
            Racer best = null;
            float nearest = float.MaxValue;
            foreach (var r in list)
            {
                if (r.state != State.Stop || r.kind == Kind.Careful || r.kind == Kind.Clinger) continue;
                float behind = player.z - r.pos.z;
                if (behind < -0.3f || behind > 2.5f || behind >= nearest) continue;
                nearest = behind;
                best = r;
            }
            if (best == null) return;
            best.showOff = true;
            best.goAt = Time.time;
            best.stopAt = stage.SongEndsAt - 0.5f;
        }

        // Onto its head (and off it); perfectly still once there, as every racer while he looks.
        private void Pose(Racer r, float dt)
        {
            bool up = r.showOff && r.state == State.Stop && r.settle >= 1f && !stage.Won;
            if (!up && r.pose <= 0f) return;
            float to = up ? 1f : 0f;
            if (!(up && stage.Looking)) r.pose = Mathf.MoveTowards(r.pose, to, dt / 0.3f);
            float k = Mathf.SmoothStep(0f, 1f, r.pose);
            r.model.localRotation = Quaternion.Euler(0f, 0f, 180f * k);
            r.model.localPosition = Vector3.up * (height * k + 0.25f * Mathf.Sin(k * Mathf.PI));
        }

        // A new song: when each one sets off and stops (a caught one stops only after he's looking).
        private void Plan(Racer r)
        {
            if (r.state != State.Stop) return;
            float now = Time.time;
            float end = stage.SongEndsAt;
            float look = stage.LookDelay;
            r.goAt = now + r.kind switch
            {
                Kind.Careful => Random.Range(0.35f, 0.7f),
                Kind.Hasty => Random.Range(0f, 0.1f),
                _ => Random.Range(0.1f, 0.3f),
            };
            if (Random.value < Chance(r.kind)) r.stopAt = end + look + Random.Range(0.08f, 0.45f);
            else
            {
                float last = look - 0.12f;
                r.stopAt = end + r.kind switch
                {
                    Kind.Smart => Random.Range(-0.35f, last),
                    Kind.Careful => Random.Range(-1.2f, -0.5f),
                    Kind.Hasty => Random.Range(Mathf.Min(0.1f, last), last),
                    _ => Random.Range(-0.3f, last),
                };
            }
        }

        // He's looking: whoever still moves is caught.
        private void CatchMoving()
        {
            bool first = true;
            foreach (var r in list)
            {
                if (r.state != State.Go) continue;
                r.state = State.Caught;
                r.timer = 0f;
                RacersCaught++;
                LastEvent = $"{r.root.name} caught";
                if (first) Sound(caughtSound, r.root.position, 0.55f, 1.25f);
                first = false;
            }
            // Clingers jump first (on a racer that may be caught already), the rest wait for the fist.
            foreach (var r in list)
            {
                if (r.state != State.Caught || sent.Contains(r)) continue;
                if (r.kind == Kind.Clinger && TryLeap(r)) continue;
                Punch(r);
            }
        }

        private void Step(Racer r, float dt)
        {
            switch (r.state)
            {
                case State.Stop:
                    if (stage.Started && !stage.Over && !stage.Looking && !stage.Caught && Time.time >= r.goAt && Time.time < r.stopAt)
                    {
                        r.state = State.Go;
                        r.settle = 0f;
                    }
                    if (r.state == State.Stop)
                    {
                        // Lands from its hop and is still (a won game: it bounces where it stands).
                        if (stage.Won) { Party(r, dt); return; }
                        r.settle = Mathf.MoveTowards(r.settle, 1f, dt / 0.1f);
                        float t = Mathf.Repeat(r.hop / Mathf.PI, 1f);
                        float y = Mathf.Lerp(HopHeight(r) * 4f * t * (1f - t), 0f, r.settle);
                        PopIn(r, dt);
                        Place(r, y, 1f, r.popIn);
                    }
                    break;
                case State.Go:
                    if (stage.Over || stage.Caught || Time.time >= r.stopAt)
                    {
                        r.state = State.Stop;
                        r.settle = 0f;
                        break;
                    }
                    Walk(r, dt);
                    break;
                case State.Caught:
                    // A shiver: it knows.
                    r.timer += dt;
                    var shake = new Vector3(Mathf.Sin(Time.time * 70f), 0f, Mathf.Cos(Time.time * 57f)) * 0.012f;
                    r.root.localPosition = r.pos + shake;
                    r.model.localScale = new Vector3(1.05f, 0.9f, 1.05f);
                    break;
                case State.Leap:
                    break; // (its coroutine moves it)
                case State.Ride:
                    Ride(r, dt);
                    break;
                case State.Fly:
                    r.velocity += Physics.gravity * dt;
                    r.root.position += r.velocity * dt;
                    r.root.rotation = Quaternion.AngleAxis(540f * dt, r.spinAxis) * r.root.rotation;
                    r.timer += dt;
                    if (r.timer > 2.2f)
                    {
                        r.state = State.Gone;
                        r.timer = 0f;
                        r.root.gameObject.SetActive(false);
                    }
                    break;
                case State.Gone:
                    r.timer += dt;
                    if (r.timer > respawnSeconds && !stage.Over) Respawn(r);
                    break;
                case State.Party:
                    Party(r, dt);
                    break;
            }
        }

        private float HopHeight(Racer r) => 0.07f + 0.035f * r.speed;

        // Hopping on along the bridge, out of the player's way and round the racer ahead; past the end, to its place by him.
        private void Walk(Racer r, float dt)
        {
            var p = r.pos;
            float speed = r.speed;
            if (r.showOff && PlayerLocal(out var passed))
            {
                // Past the player and a little on: there it stops.
                speed *= 1.7f;
                if (r.pos.z > passed.z + 1.5f)
                {
                    r.stopAt = Time.time;
                    ShowOffs++;
                    LastEvent = $"{r.root.name} shows off";
                    Sound(giggleSound, r.root.position, 0.6f, Random.Range(1.2f, 1.35f));
                    return;
                }
            }
            float endZ = Local(stage.PathEnd, 25.5f);
            float startZ = Local(stage.PathStart, 1.5f);
            if (p.z >= endZ - 0.2f)
            {
                // Onto his platform, to its place.
                var to = new Vector3(r.party.x, 0f, r.party.z);
                p = Vector3.MoveTowards(p, to, speed * dt);
                Face(r, to - r.pos, dt);
                r.pos = p;
                if ((p - to).sqrMagnitude < 0.0025f)
                {
                    r.state = State.Party;
                    r.timer = 0f;
                    RacersHome++;
                    LastEvent = $"{r.root.name} reached the snowman";
                    Sound(cheerSound, r.root.position, 0.6f, Random.Range(1.1f, 1.3f));
                }
                Hop(r, dt, speed);
                return;
            }
            float want = r.lane;
            if (r.kind == Kind.Clinger)
            {
                // It likes company: it walks beside the nearest one.
                var near = Nearest(r, 3f, out var at);
                if (near) want = at.x + (p.x >= at.x ? 0.7f : -0.7f);
            }
            // The player: out of their way, and never through them.
            if (PlayerLocal(out var player))
            {
                float dz = player.z - p.z, dx = p.x - player.x;
                if (Mathf.Abs(dz) < 0.9f && Mathf.Abs(dx) < 0.7f)
                {
                    want = player.x + (dx >= 0f ? 0.75f : -0.75f);
                    if (dz > 0f && dz < 0.6f) speed *= 0.35f;
                }
            }
            // The racer ahead in its way: slow behind it and go round.
            foreach (var o in list)
            {
                if (o == r || !(o.state == State.Stop || o.state == State.Go || o.state == State.Caught)) continue;
                float dz = o.pos.z - p.z, dx = p.x - o.pos.x;
                if (dz <= 0f || dz > 0.6f || Mathf.Abs(dx) > 0.45f) continue;
                speed = Mathf.Min(speed, o.state == State.Go ? o.speed : 0.25f);
                want = o.pos.x + (dx >= 0f ? 0.5f : -0.5f);
            }
            float half = (p.z + 0.6f < startZ ? startHalfWidth : bridgeHalfWidth) - 0.3f;
            want = Mathf.Clamp(want, -half, half);
            float before = p.x;
            p.x = Mathf.MoveTowards(p.x, want, 1.1f * dt);
            p.z += speed * dt;
            // On the bridge, inside its edges whatever happens.
            if (p.z >= startZ - 0.1f) p.x = Mathf.Clamp(p.x, -(bridgeHalfWidth - 0.3f), bridgeHalfWidth - 0.3f);
            Face(r, new Vector3(p.x - before, 0f, speed * dt), dt);
            r.pos = p;
            Hop(r, dt, speed);
        }

        private void Hop(Racer r, float dt, float speed)
        {
            int hops = Mathf.FloorToInt(r.hop / Mathf.PI);
            r.hop += dt * (1.6f + speed) * Mathf.PI;
            // Landed: a splat of its paint (now and then a little drop beside it).
            if (Mathf.FloorToInt(r.hop / Mathf.PI) != hops && Random.value < paintChance)
            {
                Splat(r, Random.Range(paintSize.x, paintSize.y), Vector2.zero);
                if (Random.value < 0.35f) Splat(r, Random.Range(0.3f, 0.45f) * paintSize.x, Random.insideUnitCircle.normalized * Random.Range(0.18f, 0.3f));
            }
            float t = Mathf.Repeat(r.hop / Mathf.PI, 1f);
            float y = HopHeight(r) * 4f * t * (1f - t);
            // Squashed as it lands and takes off, stretched in the air.
            float land = Mathf.Clamp01(1f - Mathf.Min(t, 1f - t) / 0.15f);
            float sy = 1f + 0.08f * (1f - land) - 0.2f * land;
            PopIn(r, dt);
            Place(r, y, sy, r.popIn);
        }

        private void PopIn(Racer r, float dt) => r.popIn = Mathf.MoveTowards(r.popIn, 1f, dt / 0.25f);

        private void Face(Racer r, Vector3 way, float dt)
        {
            if (way.sqrMagnitude < 1e-8f) return;
            float target = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
            r.yaw = Mathf.MoveTowardsAngle(r.yaw, target, 360f * dt);
        }

        private void Place(Racer r, float y, float squashY, float size)
        {
            r.root.localPosition = r.pos + Vector3.up * y;
            r.root.localRotation = Quaternion.Euler(0f, r.yaw, 0f);
            float side = 1f / Mathf.Sqrt(Mathf.Max(0.3f, squashY));
            r.model.localScale = new Vector3(side, squashY, side) * size;
        }

        // By the snowman (or the game won): a happy bounce now and then, facing the start.
        private void Party(Racer r, float dt)
        {
            r.timer += dt;
            float t = Mathf.Repeat(r.timer / 1.1f, 1f);
            float y = t < 0.35f ? 0.18f * Mathf.Sin(t / 0.35f * Mathf.PI) : 0f;
            r.yaw = Mathf.MoveTowardsAngle(r.yaw, 180f, 240f * dt);
            Place(r, y, t < 0.35f ? 1.08f : 1f, 1f);
        }

        // ------------------------------------------------------------------ the clinger

        // The nearest racer on its feet (or the player) within 'reach' along the floor, in stage space.
        private bool Nearest(Racer r, float reach, out Vector3 at)
        {
            at = default;
            float best = reach * reach;
            bool found = false;
            foreach (var o in list)
            {
                if (o == r || !(o.state == State.Stop || o.state == State.Go || o.state == State.Caught)) continue;
                var d = o.pos - r.pos;
                d.y = 0f;
                if (d.sqrMagnitude >= best) continue;
                best = d.sqrMagnitude;
                at = o.pos;
                found = true;
            }
            if (PlayerLocal(out var player))
            {
                var d = player - r.pos;
                d.y = 0f;
                if (d.sqrMagnitude < best)
                {
                    at = player;
                    found = true;
                }
            }
            return found;
        }

        private bool TryLeap(Racer r)
        {
            Racer target = null;
            bool player = false;
            float best = leapReach * leapReach;
            foreach (var o in list)
            {
                if (o == r || o.rideOn != null || !(o.state == State.Stop || o.state == State.Go || o.state == State.Caught)) continue;
                var d = o.pos - r.pos;
                d.y = 0f;
                if (d.sqrMagnitude >= best) continue;
                best = d.sqrMagnitude;
                target = o;
            }
            if (!stage.PlayerExcused && PlayerLocal(out var at))
            {
                var d = at - r.pos;
                d.y = 0f;
                if (d.sqrMagnitude < best)
                {
                    target = null;
                    player = true;
                }
            }
            if (target == null && !player) return false;
            StartCoroutine(Leap(r, target, player));
            return true;
        }

        private IEnumerator Leap(Racer r, Racer target, bool player)
        {
            r.state = State.Leap;
            ClingerLeaps++;
            LastEvent = $"{r.root.name} jumps on {(player ? "the PLAYER" : target.root.name)}";
            Sound(giggleSound, r.root.position, 0.8f, Random.Range(1.05f, 1.2f));
            var from = r.root.position;
            const float seconds = 0.45f;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = t / seconds;
                var to = player ? PlayerTop() : Top(target);
                r.root.position = Vector3.Lerp(from, to, k) + Vector3.up * 0.8f * Mathf.Sin(k * Mathf.PI);
                r.model.localScale = new Vector3(0.9f, 1.15f, 0.9f);
                yield return null;
            }
            if (player)
            {
                r.onPlayer = true;
                r.fallsAtRide = stage.Falls;
                r.state = State.Ride;
                r.timer = 0f;
                if (stage.CatchPlayer())
                {
                    PlayerGrabs++;
                    LastEvent = $"{r.root.name} on the player's head: the player is CAUGHT";
                }
                yield break;
            }
            if (target == null || !(target.state == State.Stop || target.state == State.Go || target.state == State.Caught))
            {
                // It got away: punched alone.
                r.state = State.Caught;
                r.pos = Floor(r.root.position);
                Punch(r);
                yield break;
            }
            r.rideOn = target;
            r.state = State.Ride;
            r.timer = 0f;
            if (target.state != State.Caught)
            {
                target.state = State.Caught;
                target.timer = 0f;
                RacersCaught++;
            }
            Punch(target);
        }

        private void Ride(Racer r, float dt)
        {
            r.timer += dt;
            if (r.onPlayer)
            {
                var head = stage.PlayerHead;
                // The player fell (or got up after), the game ended, or it's been long enough: it lets go and drops.
                if (head == null || stage.Falls != r.fallsAtRide || stage.Over || (!stage.Caught && r.timer > 1.2f) || r.timer > 6f)
                {
                    r.onPlayer = false;
                    KnockOff(r, Vector3.up * 0.5f + transform.right * (Random.value < 0.5f ? -1f : 1f));
                    return;
                }
                r.root.position = PlayerTop();
                r.root.rotation = Quaternion.Euler(0f, head.eulerAngles.y, 0f);
                r.model.localScale = new Vector3(1.1f, 0.85f, 1.1f);
                return;
            }
            var under = r.rideOn;
            if (under == null || under.state == State.Gone)
            {
                r.rideOn = null;
                KnockOff(r, Vector3.up);
                return;
            }
            if (under.state == State.Fly)
            {
                // Off together.
                r.rideOn = null;
                r.state = State.Fly;
                r.timer = 0f;
                r.velocity = under.velocity + Random.insideUnitSphere * 0.6f;
                r.spinAxis = Random.onUnitSphere;
                return;
            }
            r.root.position = Top(under);
            r.root.rotation = under.root.rotation;
        }

        private Vector3 Top(Racer o) => o.root.position + Vector3.up * height * 0.85f;

        private Vector3 PlayerTop()
        {
            var head = stage.PlayerHead;
            return head != null ? head.position + Vector3.up * 0.16f : transform.position;
        }

        // ------------------------------------------------------------------ the fist

        // The snowman's rocket punch at it (the stage's: a real punch, left and right in turn with the others').
        private void Punch(Racer r)
        {
            if (!sent.Add(r)) return;
            stage.RocketAt(r.root, height * 0.5f, () => r.state == State.Caught, (at, way) =>
            {
                Sound(hitSound, at, 0.8f, Random.Range(1.15f, 1.35f));
                // (No view shake: the shake moves the player's head and hands in the rig, and he'd count that as moving.)
                RacersPunched++;
                KnockOff(r, way);
            }, () => sent.Remove(r), hitScale);
        }

        // Off the bridge: thrown over the nearer edge, spinning, into the fog; whoever rides on it goes too.
        private void KnockOff(Racer r, Vector3 push)
        {
            float x = transform.InverseTransformPoint(r.root.position).x;
            float side = Mathf.Abs(x) < 0.1f ? (Random.value < 0.5f ? -1f : 1f) : Mathf.Sign(x);
            // Punched where it stood: a big splash of its paint (one riding on another or the player leaves none).
            if (r.rideOn == null && !r.onPlayer && (r.state == State.Caught || r.state == State.Go || r.state == State.Stop))
            {
                Splat(r, paintSize.y * 2.2f, Vector2.zero);
                for (int i = 0; i < 4; i++) Splat(r, Random.Range(0.25f, 0.5f) * paintSize.y, Random.insideUnitCircle.normalized * Random.Range(0.3f, 0.65f));
            }
            r.state = State.Fly;
            r.timer = 0f;
            r.rideOn = null;
            r.velocity = transform.right * side * Random.Range(3f, 4.2f) + Vector3.up * Random.Range(2.8f, 3.6f) + Vector3.ProjectOnPlane(push, Vector3.up) * 1.5f;
            r.spinAxis = Random.onUnitSphere;
            r.model.localScale = Vector3.one;
            LastEvent = $"{r.root.name} knocked off";
            Sound(fallSound, r.root.position, 0.7f, Random.Range(1.1f, 1.4f));
        }

        private void Respawn(Racer r)
        {
            r.state = State.Stop;
            r.pos = r.home;
            r.lane = r.home.x * (bridgeHalfWidth - 0.35f) / Mathf.Max(0.01f, startHalfWidth - 0.45f);
            r.yaw = 0f;
            r.hop = 0f;
            r.settle = 1f;
            r.popIn = 0f;
            r.goAt = float.MaxValue;
            r.stopAt = -1f;
            r.root.gameObject.SetActive(true);
            Place(r, 0f, 1f, 0.01f);
            var at = r.root.position + Vector3.up * height * 0.5f;
            if (popEffect != null) EffectPool.Play(popEffect, at, 0.6f);
            Sound(popSound, at, 0.5f, Random.Range(1f, 1.2f));
            // Back while he still has a while to sing: off it goes with this song.
            if (stage.Singing && Time.time < stage.SongEndsAt - 0.6f) Plan(r);
        }

        // ------------------------------------------------------------------ paint

        // One world-space system for every racer's splats: flat on the floor, facing up, out to their size in a flash,
        // then they lie there and fade at the end.
        private void MakePaint()
        {
            if (paintMaterial == null) return;
            var go = new GameObject("Racer Paint");
            go.transform.SetParent(transform, false);
            paintSystem = go.AddComponent<ParticleSystem>();
            paintSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = paintSystem.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 1f;
            main.startLifetime = paintSeconds;
            main.startSpeed = 0f;
            main.startSize = 0.2f;
            main.gravityModifier = 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 900;
            var emission = paintSystem.emission;
            emission.enabled = false;
            var shape = paintSystem.shape;
            shape.enabled = false;
            var grow = paintSystem.sizeOverLifetime;
            grow.enabled = true;
            float flash = 0.12f / paintSeconds;
            grow.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.35f), new Keyframe(flash, 1.1f), new Keyframe(flash * 2f, 1f), new Keyframe(1f, 1f)));
            var fade = paintSystem.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.85f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            renderer.sharedMaterial = paintMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            paintSystem.Play();
        }

        // A splat of r's paint on the floor under it (Offset: metres aside, stage x and z).
        private void Splat(Racer r, float size, Vector2 offset)
        {
            if (paintSystem == null) return;
            // A hair above the snow, each a hair above the last few (so new ones lie on the old ones, not in them).
            var at = transform.TransformPoint(new Vector3(r.pos.x + offset.x, 0.004f + (Splats % 12) * 0.0004f, r.pos.z + offset.y));
            var colour = Colour(r.kind) * paintShade;
            colour.a = 0.92f;
            paintSystem.Emit(new ParticleSystem.EmitParams
            {
                position = at,
                applyShapeToPosition = false,
                velocity = Vector3.zero,
                startColor = colour,
                startSize = size,
                startLifetime = paintSeconds * Random.Range(0.9f, 1.1f),
                rotation = Random.Range(0f, 360f),
            }, 1);
            Splats++;
        }

        // ------------------------------------------------------------------ helpers

        private float Local(Transform t, float fallback) => t != null ? transform.InverseTransformPoint(t.position).z : fallback;

        private Vector3 Floor(Vector3 world)
        {
            var p = transform.InverseTransformPoint(world);
            p.y = 0f;
            return p;
        }

        // The player's head over the floor, in stage space (false: no head, or not near the stage).
        private bool PlayerLocal(out Vector3 at)
        {
            var head = stage.PlayerHead;
            at = default;
            if (head == null) return false;
            at = Floor(head.position);
            return at.sqrMagnitude < 60f * 60f;
        }

        private static void Sound(AudioClip clip, Vector3 at, float volume, float pitch)
        {
            if (clip == null) return;
            var go = new GameObject("Racer Sound");
            go.transform.position = at;
            var source = go.AddComponent<AudioSource>();
            source.clip = clip;
            source.volume = volume;
            source.pitch = pitch;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 2f;
            source.maxDistance = 35f;
            source.Play();
            Destroy(go, clip.length / Mathf.Max(0.1f, pitch) + 0.1f);
        }
    }
}
