using Game.VFX;
using UnityEngine;

namespace Game.Runner
{
    /// <summary>
    /// The back road's chaser (user 2026-12-01): the giant Fat Pumpkin. It has the Fat Pumpkin's model, Animator and
    /// jiggle but no brain of its own: the Runner_Giant prefab made by Tools > 429 Game > Runner > Set Up Back Road
    /// Runner. Back Road Runner starts it.
    /// - It drops from the sky on the Fairy's spot, lands with a thud and roars.
    /// - By distance (Runner Pacing, 2026-12-24): it lands a set way behind the player, can't catch anyone for the first
    ///   250 m, then roars and closes in (Runner Chase). Its speed never grows with time.
    /// - The old pacing (Nobody Outruns It, below): it hops after the player: squash down, leap, thud. Its speed is Start
    ///   Speed + Speed Gain a second, never
    ///   less than Follow Share of the player's own speed, and quicker still while it is more than Far Gap behind.
    ///   So nobody outruns it ("no matter how far Player run, they can't outrun that giant pumpkin").
    /// - Barrels under its hop get eaten (user: "it can feel like it stops a bit to eat candies"): it stops for Eat Pause,
    ///   chomps and plays its nom nom.
    /// - Landing within Radius + Catch Reach of the player catches them (Back Road Runner.Catch).
    /// </summary>
    [DisallowMultipleComponent]
    public class RunnerGiant : MonoBehaviour
    {
        public enum Step
        {
            Off,
            Dropping,
            Roaring,
            Resting,
            WindingUp,
            Flying,
            Landing,
            Eating,
            Caught,
            Over,
            Happy,
        }

        [Header("Look")]
        [Tooltip("Squashed and stretched (the Fat Pumpkin's Model, which holds its Animator).")]
        [SerializeField] private Transform model;
        [SerializeField] private Jiggle jiggle;
        [SerializeField] private Animator animator;
        [Tooltip("Candies from eaten barrels fly in here.")]
        [SerializeField] private Transform mouth;
        [Tooltip("Its body's radius in metres: landing this close to the player catches them, and barrels this close to its " +
                 "hop get eaten.")]
        [Min(0.5f)]
        [SerializeField] private float radius = 2.2f;
        [Tooltip("It stays red (an angry giant, like the Fat Pumpkin's).")]
        [SerializeField] private Color angryColour = new(1f, 0.3f, 0.2f, 1f);

        [Header("Sounds")]
        [SerializeField] private AudioSource voice;
        [SerializeField] private AudioClip roar;
        [Range(0f, 1f)] [SerializeField] private float roarVolume = 1f;
        [Tooltip("Every landing.")]
        [SerializeField] private AudioClip thud;
        [Range(0f, 1f)] [SerializeField] private float thudVolume = 0.9f;
        [Tooltip("Eating a barrel of candies (user: \"Give nom nom sound for the giant pumpkin as it eats candies\").")]
        [SerializeField] private AudioClip nom;
        [Range(0f, 1f)] [SerializeField] private float nomVolume = 1f;
        [Tooltip("A short growl on some of its leaps.")]
        [SerializeField] private AudioClip growl;
        [Range(0f, 1f)] [SerializeField] private float growlVolume = 0.6f;
        [Tooltip("Every this many hops, about (0 = never).")]
        [Min(0)] [SerializeField] private int growlEvery = 4;

        [Header("Effects (pooled)")]
        [SerializeField] private GameObject[] landEffects = System.Array.Empty<GameObject>();
        [SerializeField] private float landEffectSize = 2.5f;
        [Tooltip("The big landing after the drop is this many times bigger.")]
        [SerializeField] private float dropEffectTimes = 1.8f;
        [SerializeField] private GameObject[] eatEffects = System.Array.Empty<GameObject>();
        [SerializeField] private float eatEffectSize = 1.2f;
        [Tooltip("Every landing also slams these out (user 2026-12-01: \"Add some particle fly out as the fat ass jump on " +
                 "Player and slam the ground\"; e.g. the boss's Boss_Ground_Blast: dust ring, dirt, shockwave), this big " +
                 "(the drop: Drop Effect Times bigger).")]
        [SerializeField] private GameObject[] slamEffects = System.Array.Empty<GameObject>();
        [SerializeField] private float slamEffectSize = 0.7f;

        [Header("Body")]
        [Tooltip("It has no collider (it hops by hand), so the player could walk into it (user 2026-12-01: \"the pumpkin " +
                 "can get too closed to Player, which make it really hard to see\"): on the ground, a player whose head is " +
                 "closer to its middle than this share of Radius is moved out to it. 0 = off.")]
        [Range(0f, 1f)] [SerializeField] private float bodyBlock = 0.85f;

        [Header("The drop")]
        [SerializeField] private float dropHeight = 28f;
        [SerializeField] private float dropSeconds = 1.1f;
        [Tooltip("After the drop it roars this long before the chase starts.")]
        [SerializeField] private float roarSeconds = 1.6f;

        [Header("Hops")]
        [SerializeField] private float windUp = 0.28f;
        [Tooltip("Seconds in the air for a short hop; a Longest Hop takes 1.5 times as long.")]
        [SerializeField] private float flight = 0.5f;
        [SerializeField] private float recover = 0.18f;
        [SerializeField] private float hopHeight = 1.4f;
        [SerializeField] private float hopHeightPerMetre = 0.12f;
        [SerializeField] private float shortestHop = 2f;
        [SerializeField] private float longestHop = 16f;

        [Header("Nobody outruns it (the old pacing only; by distance: Back Road Pacing)")]
        [Tooltip("Metres a second as the chase starts.")]
        [SerializeField] private float startSpeed = 2.4f;
        [Tooltip("Metres a second it gets faster every second of the chase.")]
        [SerializeField] private float speedGain = 0.05f;
        [Tooltip("Never slower than this share of the player's own speed.")]
        [Range(0f, 1.5f)] [SerializeField] private float followShare = 0.9f;
        [Tooltip("More than this far behind (metres), it hurries ...")]
        [SerializeField] private float farGap = 24f;
        [Tooltip("... by this many metres a second for every metre over Far Gap.")]
        [SerializeField] private float catchUpPerMetre = 0.25f;
        [Tooltip("Its last leap aims this share of the way ahead of where the player is going.")]
        [Range(0f, 1.5f)] [SerializeField] private float lead = 0.8f;
        [Tooltip("Landing within Radius + this of the player catches them.")]
        [SerializeField] private float catchReach = 0.4f;

        [Header("Eating the barrels")]
        [Tooltip("Seconds it stops to eat a barrel of candies ...")]
        [SerializeField] private float eatPause = 0.6f;
        [Tooltip("... plus this for each more barrel in the same hop ...")]
        [SerializeField] private float eatPauseEach = 0.15f;
        [Tooltip("... never more than this.")]
        [SerializeField] private float mostEatPause = 1.2f;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        private static readonly int EatTrigger = Animator.StringToHash("Eat");
        private static readonly int LaughTrigger = Animator.StringToHash("Laugh");
        private static readonly int WalkingBool = Animator.StringToHash("Walking");

        private BackRoadRunner runner;
        private Vector3 from, to, spot;
        private float stepStart, stepSeconds, chaseStart = -1f, hopLength;
        // The last stop after a landing (Recover, or a meal), and evened out.
        private float stopped, stops;
        private Vector3 modelScale = Vector3.one;
        private bool hasEat, hasLaugh, hasWalking;

        /// <summary>What it is doing.</summary>
        public Step Now { get; private set; }

        /// <summary>Its body's radius (metres).</summary>
        public float Radius => radius;

        /// <summary>Where it stands (its feet; in the air: under it).</summary>
        public Vector3 Feet => new(transform.position.x, spot.y, transform.position.z);

        /// <summary>Seconds since the chase began (0 before).</summary>
        public float ChaseSeconds => chaseStart < 0f ? 0f : Time.time - chaseStart;

        /// <summary>For tests: hops, barrels eaten, the speed it wants now.</summary>
        public int Hops { get; private set; }
        public int Eaten { get; private set; }
        public float SpeedNow { get; private set; }

        private void Awake()
        {
            if (model != null) modelScale = model.localScale;
            if (animator != null)
            {
                foreach (var p in animator.parameters)
                {
                    if (p.nameHash == EatTrigger && p.type == AnimatorControllerParameterType.Trigger) hasEat = true;
                    if (p.nameHash == LaughTrigger && p.type == AnimatorControllerParameterType.Trigger) hasLaugh = true;
                    if (p.nameHash == WalkingBool && p.type == AnimatorControllerParameterType.Bool) hasWalking = true;
                }
            }
            Redden();
        }

        /// <summary>Drops from the sky onto the spot (the Fairy's), then chases the runner's player.</summary>
        public void Begin(BackRoadRunner owner, Vector3 dropSpot, Vector3 faceTowards)
        {
            runner = owner;
            stopped = stops = recover;
            spot = dropSpot;
            var face = faceTowards - dropSpot;
            face.y = 0f;
            transform.rotation = face.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(face.normalized, Vector3.up) : transform.rotation;
            transform.position = spot + Vector3.up * dropHeight;
            gameObject.SetActive(true);
            Go(Step.Dropping, dropSeconds);
        }

        private void Go(Step step, float seconds)
        {
            Now = step;
            stepStart = Time.time;
            stepSeconds = Mathf.Max(0.01f, seconds);
        }

        private float Progress => Mathf.Clamp01((Time.time - stepStart) / stepSeconds);

        private void Update()
        {
            if (runner == null || Time.deltaTime <= 0f) return;
            float u = Progress;
            switch (Now)
            {
                case Step.Dropping:
                    // Falls faster and faster, stretched.
                    transform.position = Vector3.Lerp(spot + Vector3.up * dropHeight, spot, u * u);
                    Shape(new Vector3(0.88f, 1.18f, 0.88f));
                    if (u >= 1f) Landed(true);
                    break;
                case Step.Roaring:
                    Settle(u);
                    if (u >= 1f)
                    {
                        chaseStart = Time.time;
                        Go(Step.Resting, 0.05f);
                    }
                    break;
                case Step.Resting:
                    Shape(Vector3.one);
                    FacePlayer(4f);
                    if (u >= 1f) WindUp();
                    break;
                case Step.WindingUp:
                {
                    float k = u * u;
                    Shape(new Vector3(Mathf.Lerp(1f, 1.18f, k), Mathf.Lerp(1f, 0.74f, k), Mathf.Lerp(1f, 1.18f, k)));
                    // (A hop back, or on the spot: it keeps its eyes on the player.)
                    if (runner.Pacing != null) FacePlayer(10f);
                    else Face(to - from, 10f);
                    if (u >= 1f) TakeOff();
                    break;
                }
                case Step.Flying:
                {
                    float h = hopHeight + hopHeightPerMetre * hopLength;
                    var at = Vector3.Lerp(from, to, u);
                    at.y = spot.y + 4f * h * u * (1f - u);
                    transform.position = at;
                    Shape(new Vector3(0.9f, 1.14f, 0.9f));
                    // The playful catch: this hop would come down on them, so it goes over their head instead.
                    if (u >= 0.5f && runner.Playful && runner.CanCatch && runner.PlayerWithin(to - runner.PlayerVelocity * ((1f - u) * stepSeconds), radius + catchReach))
                    {
                        runner.Catch();
                        break;
                    }
                    if (u >= 1f) Landed(false);
                    break;
                }
                case Step.Landing:
                    Settle(u);
                    if (u >= 1f) Go(Step.Resting, 0.04f);
                    break;
                case Step.Eating:
                    // Chewing: a little bounce while it eats.
                    float chew = Mathf.Abs(Mathf.Sin((Time.time - stepStart) * 14f));
                    Shape(new Vector3(1f + 0.06f * chew, 1f - 0.08f * chew, 1f + 0.06f * chew));
                    FacePlayer(3f);
                    if (u >= 1f) Go(Step.Resting, 0.04f);
                    break;
                case Step.Caught:
                    Settle(Mathf.Clamp01(u * 2f));
                    break;
                case Step.Over:
                {
                    var at = Vector3.Lerp(from, to, u);
                    at.y = Mathf.Lerp(from.y, spot.y, u) + 4f * OverHeight * u * (1f - u);
                    transform.position = at;
                    FacePlayer(12f);
                    Shape(new Vector3(0.9f, 1.14f, 0.9f));
                    if (u >= 1f) DownInFront();
                    break;
                }
                case Step.Happy:
                {
                    // Little hops on the spot: it has won, and it is pleased.
                    float hop = Mathf.Abs(Mathf.Sin(u * 2f * Mathf.PI));
                    transform.position = spot + Vector3.up * (0.3f * hop);
                    Shape(new Vector3(1.06f - 0.12f * hop, 0.92f + 0.16f * hop, 1.06f - 0.12f * hop));
                    FacePlayer(4f);
                    if (u < 1f) break;
                    if (hasLaugh) animator.SetTrigger(LaughTrigger);
                    Go(Step.Happy, HappySeconds);
                    break;
                }
            }
            if (hasWalking) animator.SetBool(WalkingBool, false);
        }

        // ---------- the hop ----------

        private void WindUp()
        {
            from = Feet;
            if (runner.Pacing != null)
            {
                PacedHop();
                return;
            }
            float speed = SpeedWanted();
            SpeedNow = speed;
            // A hop as long as the speed asks for in one hop's time (a longer hop flies a little longer).
            // (FlightFor: a hop of length L flies flight * (1 + 0.5 L / Longest Hop), so L = speed * hop time, solved.)
            float length = speed * (windUp + recover + flight) /
                           Mathf.Max(0.05f, 1f - speed * flight * 0.5f / Mathf.Max(1f, longestHop));
            length = Mathf.Clamp(length, shortestHop, longestHop);
            // Where the player will be as it lands, if this hop reaches them: the last leap.
            var feet = runner.PlayerFeet;
            var ahead = feet + runner.PlayerVelocity * ((windUp + FlightFor(length)) * lead);
            var toward = ahead - from;
            toward.y = 0f;
            float distance = toward.magnitude;
            if (distance <= length + radius * 0.5f) to = new Vector3(ahead.x, spot.y, ahead.z);
            else to = from + toward / Mathf.Max(0.001f, distance) * length;
            to.y = spot.y;
            to = runner.KeepOnTheWay(to, radius);
            hopLength = Vector3.Distance(from, to);
            Go(Step.WindingUp, windUp);
        }

        // The hop by distance (Runner Chase): a set way behind the player, or down on them once it can catch.
        private void PacedHop()
        {
            var point = runner.Pace;
            float keep = runner.KeepOff(radius + catchReach);
            SpeedNow = RunnerChase.Speed(point, runner.Progress, runner.Gap, stopped, runner.CanCatch);
            float length = RunnerChase.HopLength(SpeedNow, windUp, flight, stops, longestHop);
            var feet = runner.PlayerFeet;
            var ahead = feet + runner.PlayerVelocity * ((windUp + FlightFor(length)) * lead);
            to = RunnerChase.Landing(from, feet, ahead, length, radius, keep);
            to = runner.KeepOnTheWay(new Vector3(to.x, spot.y, to.z), radius);
            to = RunnerChase.BackOff(to, feet, runner.BackAlong(from), keep);
            hopLength = Vector3.Distance(from, to);
            Go(Step.WindingUp, windUp);
        }

        /// <summary>The chase turns real: it roars (Back Road Runner, at the end of the safe metres).</summary>
        public void Warn()
        {
            if (voice != null && roar != null) voice.PlayOneShot(roar, roarVolume);
            if (hasLaugh) animator.SetTrigger(LaughTrigger);
        }

        private const float OverHeight = 5f, OverSeconds = 1f, HappySeconds = 1.6f;

        /// <summary>The playful catch: high over the player's head and down in front of them, where it laughs.</summary>
        public void HopOver(Vector3 front)
        {
            from = transform.position;
            to = new Vector3(front.x, spot.y, front.z);
            if (growl != null && voice != null) voice.PlayOneShot(growl, growlVolume);
            Go(Step.Over, OverSeconds);
        }

        private void DownInFront()
        {
            spot = to;
            transform.position = to;
            if (voice != null && thud != null) voice.PlayOneShot(thud, thudVolume);
            foreach (var effect in landEffects)
                if (effect != null) EffectPool.Play(effect, to + Vector3.up * 0.1f, landEffectSize);
            // (Whatever stood there is eaten, and candies fly.)
            runner.EatBarrels(to, to, radius + 0.3f, mouth != null ? mouth : transform);
            if (voice != null && nom != null) voice.PlayOneShot(nom, nomVolume);
            var at = mouth != null ? mouth.position : to + Vector3.up * radius;
            foreach (var effect in eatEffects)
                if (effect != null) EffectPool.Play(effect, at, eatEffectSize);
            if (jiggle != null) jiggle.Hit(1f);
            if (hasLaugh) animator.SetTrigger(LaughTrigger);
            Go(Step.Happy, HappySeconds);
        }

        /// <summary>It gives up (the player went back to the rooftop): a puff, and it's gone.</summary>
        public void Leave()
        {
            foreach (var effect in landEffects)
                if (effect != null) EffectPool.Play(effect, Feet + Vector3.up * 0.8f, landEffectSize * dropEffectTimes);
            Destroy(gameObject);
        }

        private float FlightFor(float length) => flight * (1f + 0.5f * Mathf.Clamp01(length / Mathf.Max(1f, longestHop)));

        private void TakeOff()
        {
            Hops++;
            if (hasEat) animator.SetTrigger(EatTrigger);
            if (jiggle != null) jiggle.Hit(0.6f);
            if (growl != null && voice != null && growlEvery > 0 && Random.Range(0, growlEvery) == 0)
                voice.PlayOneShot(growl, growlVolume);
            Go(Step.Flying, FlightFor(hopLength));
        }

        private void Landed(bool drop)
        {
            transform.position = Drop(transform.position);
            if (voice != null && thud != null) voice.PlayOneShot(thud, thudVolume);
            foreach (var effect in landEffects)
                if (effect != null) EffectPool.Play(effect, Feet + Vector3.up * 0.1f, landEffectSize * (drop ? dropEffectTimes : 1f));
            foreach (var effect in slamEffects)
                if (effect != null) EffectPool.Play(effect, Feet + Vector3.up * 0.05f, slamEffectSize * (drop ? dropEffectTimes : 1f));
            if (jiggle != null) jiggle.Hit(drop ? 1.6f : 1f);
            runner.GiantLanded(Feet, drop);
            if (drop)
            {
                if (voice != null && roar != null) voice.PlayOneShot(roar, roarVolume);
                if (hasLaugh) animator.SetTrigger(LaughTrigger);
                Go(Step.Roaring, roarSeconds);
                return;
            }
            // On the player: caught (by distance: not while it's safe).
            if (runner.CanCatch && runner.PlayerWithin(Feet, radius + catchReach))
            {
                if (hasLaugh) animator.SetTrigger(LaughTrigger);
                Go(Step.Caught, 0.6f);
                runner.Catch();
                return;
            }
            // The barrels under the hop: eaten (their candies fly into its mouth).
            int eaten = runner.EatBarrels(from, to, radius + 0.3f, mouth != null ? mouth : transform);
            if (eaten > 0)
            {
                Eaten += eaten;
                if (voice != null && nom != null) voice.PlayOneShot(nom, nomVolume);
                if (hasEat) animator.SetTrigger(EatTrigger);
                if (jiggle != null) jiggle.Hit(0.8f);
                var at = mouth != null ? mouth.position : transform.position + Vector3.up * radius;
                foreach (var effect in eatEffects)
                    if (effect != null) EffectPool.Play(effect, at, eatEffectSize);
                Stop(Step.Eating, Mathf.Min(mostEatPause, eatPause + eatPauseEach * (eaten - 1)));
                return;
            }
            Stop(Step.Landing, recover);
        }

        private void Stop(Step step, float seconds)
        {
            stopped = seconds;
            stops = RunnerChase.Stops(stops, seconds);
            Go(step, seconds);
        }

        private Vector3 Drop(Vector3 p) => new(p.x, spot.y, p.z);

        // ---------- its body ----------

        private Unity.XR.CoreUtils.XROrigin origin;

        /// <summary>For tests: how many times it moved the player out of its body.</summary>
        public int BodyPushes { get; private set; }

        // On the ground, the player can't stand inside it: moved out to Body Block x Radius from its middle.
        private void LateUpdate()
        {
            if (runner == null || bodyBlock <= 0f) return;
            if (Now == Step.Off || Now == Step.Dropping || Now == Step.Flying || Now is Step.Caught or Step.Over) return;
            if (origin == null) origin = FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>();
            if (origin == null || origin.Camera == null) return;
            var head = origin.Camera.transform.position;
            var gap = new Vector3(head.x - transform.position.x, 0f, head.z - transform.position.z);
            float keep = radius * bodyBlock, d = gap.magnitude;
            if (d >= keep) return;
            var way = d > 0.001f ? gap / d : -transform.forward;
            origin.transform.position += way * (keep - d);
            BodyPushes++;
        }

        // The speed it wants now (metres a second): nobody outruns it.
        private float SpeedWanted()
        {
            float speed = startSpeed + speedGain * ChaseSeconds;
            speed = Mathf.Max(speed, followShare * runner.PlayerSpeed);
            float gap = runner.Gap;
            if (gap > farGap) speed += (gap - farGap) * catchUpPerMetre;
            return speed;
        }

        // ---------- look ----------

        private void Shape(Vector3 times)
        {
            if (model == null) return;
            var want = Vector3.Scale(modelScale, times);
            model.localScale = Vector3.Lerp(model.localScale, want, 1f - Mathf.Exp(-25f * Time.deltaTime));
        }

        // After a landing: squashed flat at once, then back up.
        private void Settle(float u)
        {
            float k = 1f - u;
            k *= k;
            if (model != null) model.localScale = Vector3.Scale(modelScale, new Vector3(1f + 0.22f * k, 1f - 0.3f * k, 1f + 0.22f * k));
        }

        private void FacePlayer(float rate)
        {
            var to = runner.PlayerFeet - transform.position;
            Face(to, rate);
        }

        private void Face(Vector3 direction, float rate)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) return;
            var want = Quaternion.LookRotation(direction.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, want, 1f - Mathf.Exp(-rate * Time.deltaTime));
        }

        // An angry giant stays red.
        private void Redden()
        {
            var block = new MaterialPropertyBlock();
            foreach (var part in GetComponentsInChildren<Renderer>(true))
            {
                var material = part.sharedMaterial;
                if (material == null) continue;
                var own = material.HasProperty(BaseColor) ? material.GetColor(BaseColor) : Color.white;
                var glow = material.HasProperty(EmissionColor) ? material.GetColor(EmissionColor) : Color.black;
                part.GetPropertyBlock(block);
                block.SetColor(BaseColor, own * angryColour);
                block.SetColor(EmissionColor, glow + angryColour * 0.35f);
                part.SetPropertyBlock(block);
            }
        }
    }
}
