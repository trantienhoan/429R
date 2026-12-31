using Game.Combat;
using Game.Locomotion;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using FsmVariables = HutongGames.PlayMaker.FsmVariables;

namespace Game.Enemies
{
    /// <summary>How a web ball ended: swatted (a fist, a held thing, a legendary shield), on the player, on scenery, or just gone.</summary>
    public enum WebEnd { Swatted, HitPlayer, Missed, Gone }

    /// <summary>
    /// A spider's web shot (Spider Brain launches it). It flies with gravity (straight, with its Rigidbody's Use Gravity
    /// off: the bees' purple poison web, Bee_Poison_Sting); reaching the player's body it hurts them (Player Event, sent
    /// to their Damage FSM), adds web to them (Web Added; a full web slows them and stops teleporting for a while, Player
    /// Web) and poisons them if it carries Poison (Player Poison). The bees' poison web (user 2026-12-04: "make the bee
    /// spit out purple web ... stronger than the spider's web") adds more web than a spider's, holds the player longer
    /// once full (Web Hold Times) and shows purple on the view and the heart (Web Colour). A weapon held in its way, or a fist, swats it: no web,
    /// no poison. Anything else just splats it (its splat comes from the shared Effect Pool). It has no collider of its
    /// own and finds what it hits by sweeping
    /// along its flight, so it never knocks things over, hurts other enemies, or sets off other objects' trigger FSMs.
    /// A boss's giant web (MakeGiant) goes straight through fists and held weapons, and smashes through what's in its way
    /// (user, 2026-11-05: "strong enough to break almost everything that block its path"): furniture, props and loose
    /// things break (Smash Damage, not the player's kill) and are flung ahead; walls, the floor, the Pumpkin Tree and the
    /// heaviest blocks still stop it.
    /// Goes on the web ball prefab's root, next to its Rigidbody.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public class WebBall : MonoBehaviour
    {
        [Tooltip("Sent to the player's Damage FSM when it hits them: Damage (1-3 health), DamageHeavy (6-12), ...")]
        [SerializeField] private string playerEvent = "Damage";
        [Tooltip("How much web it adds to the player when it hits them (0.2 = 20% of a full web). A full web slows them " +
                 "and stops teleporting for a while (Player Web on the XR Origin).")]
        [Range(0f, 1f)]
        [SerializeField] private float webAdded = 0.2f;
        [Tooltip("A full web it finishes holds the player this many times as long as a spider's (Player Web's Lock " +
                 "Seconds, 5 s): the bees' poison web 1.4 = 7 s. 1 = a spider's.")]
        [Min(0.1f)]
        [SerializeField] private float webHoldTimes = 1f;
        [Tooltip("The colour of its web on the player, on the view (Web On View) and over the heart: white for a spider's " +
                 "web, purple for the bees' poison web.")]
        [SerializeField] private Color webColour = Color.white;
        [Tooltip("Poison (the bees' poison web; user, 2026-11-10): when it hits the player they also lose this much " +
                 "health every second for Poison Seconds (Player Poison: cut by Toughness like any hit, never below 1 " +
                 "health). Only with Poison Seconds above 0.")]
        [Min(0f)]
        [SerializeField] private float poisonPerSecond;
        [Tooltip("How long its poison lasts, in seconds. 0 = no poison (the spiders' web balls).")]
        [Min(0f)]
        [SerializeField] private float poisonSeconds;
        [Tooltip("How big it is for hitting things (radius, metres at size 1).")]
        [Min(0.01f)]
        [SerializeField] private float radius = 0.1f;
        [Tooltip("It splats on its own after this many seconds.")]
        [Min(0.5f)]
        [SerializeField] private float lifetime = 4f;

        [Header("Giant web")]
        [Tooltip("A boss's giant web breaks what's in its way with this much damage (furniture, props, loose things) and " +
                 "flies on. Walls, the floor, the Pumpkin Tree and the heaviest blocks still stop it.")]
        [Min(0f)]
        [SerializeField] private float smashDamage = 1000f;
        [Tooltip("How fast what it smashes is flung along its flight, in metres per second.")]
        [Min(0f)]
        [SerializeField] private float smashShove = 4f;

        [Header("Effects")]
        [Tooltip("Appears where it splats, e.g. a puff.")]
        [SerializeField] private GameObject splatEffect;
        [Tooltip("Size of the splat effect for a ball at its prefab's size; a bigger ball (a boss's, a giant web) splats " +
                 "bigger in step. Smoke_Flash_Small_Puff: 0.03 is a dot (about 7 cm across at most), 0.3 a puff about as " +
                 "wide as the 26 cm web ball, 0.4 (user 2026-12-04: \"bigger\") a little wider than it.")]
        [Min(0f)]
        [SerializeField] private float splatScale = 0.4f;
        [Tooltip("Strips of silk that come off when it's swatted (Silk_Shreds; the bees' purple). Empty = none.")]
        [SerializeField] private GameObject shreds;
        [Tooltip("The colour of the threads it draws behind it in the air (Resources/Spider Silk). Its alpha " +
                 "0: none (the bees' has a trail of its own).")]
        [SerializeField] private Color threadColour = new(0.58f, 0.64f, 0.82f);
        [Tooltip("Played when it sticks to the player.")]
        [SerializeField] private AudioClip hitSound;
        [Tooltip("Played when it splats anywhere else or is swatted.")]
        [SerializeField] private AudioClip splatSound;
        [Range(0f, 1f)]
        [SerializeField] private float volume = 1f;

        private const string PlayerVariable = "Player";
        private const string PlayerDamageFsm = "Damage";
        private static readonly RaycastHit[] hits = new RaycastHit[16];
        private static readonly NearestFirst nearestFirst = new();
        private static int wallLayer = -2;

        private Rigidbody body;
        // Its prefab's size (before Spider Brain sizes it): the splat grows with the ball from there.
        private float baseSize = 1f;
        // A giant web smashes through things; each is smashed once.
        private bool smashes;
        private readonly System.Collections.Generic.HashSet<Object> smashed = new();
        private Transform shooter;
        // The player's FSM its hit goes to, and whether fists and held weapons stop it (not a giant web).
        private string playerFsm = PlayerDamageFsm;
        private bool swattable = true;
        private Vector3 lastPosition;
        private float dieAt;
        private bool done;
        private bool held;
        private bool threaded;
        // Who hears how it ends, once, and under which shot's number (Tell End; user 2026-12-24).
        private SpiderBrain listener;
        private int shotNumber;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.interpolation = RigidbodyInterpolation.Interpolate;
            baseSize = Mathf.Max(0.0001f, transform.localScale.x);
            lastPosition = body.position;
            dieAt = Time.time + lifetime;
            // Its splat ready before the first one (a bee boss shoots every few seconds).
            if (splatEffect != null) EffectPool.Warm(splatEffect);
            if (shreds != null) EffectPool.Warm(shreds);
        }

        /// <summary>
        /// Keeps it still and harmless while the spider makes it (the spider moves it); Launch lets it go.
        /// </summary>
        public void Hold()
        {
            held = true;
            listener = null;
            body.isKinematic = true;
            body.interpolation = RigidbodyInterpolation.None;
        }

        /// <summary>How big it is for hitting things right now (radius, metres).</summary>
        public float HitRadius => radius * Mathf.Max(0.01f, transform.lossyScale.x);

        /// <summary>Sends it flying at this velocity; the shooter's own body is never hit.</summary>
        public void Launch(Vector3 velocity, Transform from)
        {
            shooter = from;
            listener = null;
            if (held)
            {
                held = false;
                body.position = transform.position;
                body.isKinematic = false;
                body.interpolation = RigidbodyInterpolation.Interpolate;
            }
            body.linearVelocity = velocity;
            lastPosition = body.position;
            dieAt = Time.time + lifetime;
            if (!threaded) SilkThreads.Follow(transform, velocity, HitRadius, threadColour);
            threaded = true;
        }

        /// <summary>
        /// Makes it a boss's giant web: on the player it sends <paramref name="eventName"/> to their FSM called
        /// <paramref name="fsmName"/> and fills their web at once (they're webbed); fists and held weapons don't stop it
        /// (a legendary shield still does). Its splat is as much bigger as the ball is (Spider Brain makes it
        /// <paramref name="size"/> times as big).
        /// </summary>
        public void MakeGiant(string eventName, string fsmName, float size)
        {
            playerEvent = eventName;
            playerFsm = fsmName;
            webAdded = 1f;
            swattable = false;
            smashes = smashDamage > 0f;
        }

        /// <summary>The longest it flies, in seconds.</summary>
        public float Lifetime => lifetime;

        /// <summary>
        /// Once it's flying: it tells this spider how it ended (Web Ended), once, with the shot's number. Launching it again
        /// forgets that.
        /// </summary>
        public void TellEnd(SpiderBrain who, int shot)
        {
            listener = who;
            shotNumber = shot;
        }

        private void Tell(WebEnd end)
        {
            var who = listener;
            listener = null;
            if (who != null) who.WebEnded(shotNumber, end);
        }

        private void OnDestroy() => Tell(WebEnd.Gone);

        /// <summary>Bursts where it is, e.g. a half-made ball when its spider is interrupted.</summary>
        public void Burst()
        {
            if (!done) Splat(transform.position, splatSound, WebEnd.Gone);
        }

        /// <summary>
        /// The starting velocity at about <paramref name="speed"/> that lands on <paramref name="target"/>: the low arc,
        /// or the furthest-reaching one if it can't get there at that speed.
        /// </summary>
        public static Vector3 Aim(Vector3 from, Vector3 target, float speed, float gravity)
        {
            var to = target - from;
            var flat = new Vector3(to.x, 0f, to.z);
            float x = flat.magnitude, y = to.y;
            if (x < 0.05f || gravity <= 0.01f) return to.normalized * speed;
            float v2 = speed * speed;
            float root = v2 * v2 - gravity * (gravity * x * x + 2f * y * v2);
            float angle = root >= 0f ? Mathf.Atan((v2 - Mathf.Sqrt(root)) / (gravity * x)) : Mathf.PI / 4f;
            return flat / x * (speed * Mathf.Cos(angle)) + Vector3.up * (speed * Mathf.Sin(angle));
        }

        // Sweeps from where it was to where it is: the first thing in between decides.
        private void FixedUpdate()
        {
            if (done || held) return;
            var now = body.position;
            var step = now - lastPosition;
            float size = Mathf.Max(0.01f, transform.lossyScale.x);
            if (step.sqrMagnitude > 0.000001f)
            {
                int count = Physics.SphereCastNonAlloc(lastPosition, radius * size, step.normalized, hits, step.magnitude, Physics.AllLayers, QueryTriggerInteraction.Collide);
                // Nearest first: a giant web smashes through things until something stops it.
                System.Array.Sort(hits, 0, count, nearestFirst);
                for (int i = 0; i < count; i++)
                {
                    var other = hits[i].collider;
                    if (!Counts(other)) continue;
                    var point = hits[i].distance > 0f ? hits[i].point : now;
                    if (smashes && Smashable(other))
                    {
                        Smash(other, point);
                        continue;
                    }
                    // Scenery it already touches as it sets off (a big ball made near the floor) doesn't splat it.
                    if (hits[i].distance <= 0f && !IsPlayer(other) && !IsHeldOrFist(other)) continue;
                    HitSomething(other, point);
                    return;
                }
            }
            lastPosition = now;
            if (Time.time >= dieAt) Splat(now, splatSound, WebEnd.Gone);
        }

        // What it can hit: the player (any of their colliders), held weapons and fists, and solid scenery. Not its
        // shooter, other enemies, loose triggers, or other web balls.
        private bool Counts(Collider other)
        {
            if (other == null || (shooter != null && other.transform.IsChildOf(shooter))) return false;
            if (IsHeldOrFist(other)) return swattable;
            if (IsPlayer(other)) return true;
            if (other.isTrigger || other.GetComponentInParent<NavMeshAgent>() != null || other.GetComponentInParent<WebBall>() != null) return false;
            return true;
        }

        // What a giant web breaks and flies on through: furniture and props (Enemy Hit Damage in Furniture mode, or a
        // health FSM) and loose things. Not the player, walls (the Wall layer), the floor and other fixed scenery, the
        // Pumpkin Tree, the heaviest blocks, enemies, or candy (it just passes those).
        private bool Smashable(Collider other)
        {
            if (IsPlayer(other) || IsHeldOrFist(other)) return false;
            if (wallLayer == -2) wallLayer = LayerMask.NameToLayer("Wall");
            if (wallLayer >= 0 && other.gameObject.layer == wallLayer) return false;
            for (var t = other.transform; t != null; t = t.parent)
            {
                if (t.CompareTag("PumpkinTree")) return false;
            }
            var thing = other.attachedRigidbody;
            if (thing != null && Game.Combat.PushWeight.IsImmovable(thing)) return false;
            var breakable = other.GetComponentInParent<EnemyHitDamage>();
            if (breakable != null) return breakable.IsFurniture;
            if (thing != null && Game.Weapons.Blast.HasHealth(thing.gameObject, out _, out _)) return true;
            if (Game.Weapons.Blast.HasHealth(other.gameObject, out _, out _)) return true;
            return thing != null && !thing.isKinematic;
        }

        private void Smash(Collider other, Vector3 point)
        {
            var thing = other.attachedRigidbody;
            // Candy is the player's: passed, not smashed.
            if ((thing != null ? thing.name : other.name).StartsWith("Candy")) return;
            if (!smashed.Add(thing != null ? thing : other)) return;
            Game.Weapons.Blast.Damage(other, point, smashDamage, false);
            if (thing != null && !thing.isKinematic)
                thing.AddForce(body.linearVelocity.normalized * smashShove + Vector3.up * (smashShove * 0.3f), ForceMode.VelocityChange);
            PlaySplat(point, 0.5f);
            if (splatSound != null) AudioSource.PlayClipAtPoint(splatSound, point, volume);
        }

        private sealed class NearestFirst : System.Collections.Generic.IComparer<RaycastHit>
        {
            public int Compare(RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance);
        }

        private void HitSomething(Collider other, Vector3 point)
        {
            if (IsHeldOrFist(other))
            {
                Splat(point, splatSound, WebEnd.Swatted);
                return;
            }
            if (IsPlayer(other) && Game.Weapons.LegendaryGear.TryBlock(lastPosition))
            {
                Splat(point, splatSound, WebEnd.Swatted);
                return;
            }
            if (IsPlayer(other))
            {
                DamageVignette.HitFrom(shooter != null ? shooter.position : point);
                // Its shooter has hurt the player (a mini boss then won't come back as a chaos one; a chaos one's ball
                // hurts more).
                if (shooter != null && shooter.TryGetComponent(out SpiderBrain brain)) brain.ShotLanded();
                SendToPlayer(playerEvent, playerFsm);
                // Its web on the view lands on this side (Web On View shows the web meter on the view too).
                if (webAdded > 0f) Game.VFX.WebOnView.ReportHit(shooter != null ? shooter.position : point);
                PlayerWeb.Add(webAdded, webHoldTimes, webColour);
                if (poisonSeconds > 0f && poisonPerSecond > 0f) PlayerPoison.Add(poisonPerSecond, poisonSeconds);
                Splat(point, hitSound != null ? hitSound : splatSound, WebEnd.HitPlayer);
                return;
            }
            Splat(point, splatSound, WebEnd.Missed);
        }

        // A few strips of it unwind and drop.
        private void Shred(Vector3 point)
        {
            var set = SpiderSilkSettings.Instance;
            if (shreds == null || set == null || !set.shreds) return;
            EffectPool.Play(shreds, point, Mathf.Clamp(transform.localScale.x / baseSize, 0.7f, 2f), 1f);
        }

        private void Splat(Vector3 point, AudioClip sound, WebEnd end)
        {
            done = true;
            PlaySplat(point, 1f);
            if (end == WebEnd.Swatted) Shred(point);
            if (sound != null) AudioSource.PlayClipAtPoint(sound, point, volume);
            Tell(end);
            Destroy(gameObject);
        }

        // Its splat effect at Splat Scale (times Times), as much bigger as the ball is than its prefab (a boss's ball, a
        // giant web; a half-made one that bursts is smaller), from the shared pool instead of a new copy each time:
        // whatever the effect prefab's own root scale (Smoke_Flash_Small_Puff's is 3).
        private void PlaySplat(Vector3 point, float times)
        {
            if (splatEffect == null) return;
            float rootScale = Mathf.Max(0.0001f, splatEffect.transform.localScale.x);
            float ballSize = Mathf.Max(0.05f, transform.lossyScale.x / baseSize);
            EffectPool.Play(splatEffect, point, splatScale * times * ballSize / rootScale);
        }

        private static bool IsPlayer(Collider other)
        {
            return other.GetComponentInParent<XROrigin>() != null;
        }

        private static bool IsHeldOrFist(Collider other)
        {
            var held = other.attachedRigidbody;
            if (held == null) return false;
            if (Fist.IsFistBall(held)) return true;
            return held.TryGetComponent(out XRGrabInteractable grab) && grab.isSelected;
        }

        private static void SendToPlayer(string eventName, string fsmName)
        {
            if (string.IsNullOrEmpty(eventName)) return;
            var global = FsmVariables.GlobalVariables.FindFsmGameObject(PlayerVariable);
            var origin = FindAnyObjectByType<XROrigin>();
            var target = global != null && global.Value != null ? global.Value : origin != null ? origin.gameObject : null;
            if (target == null) return;
            foreach (var fsm in target.GetComponents<PlayMakerFSM>())
            {
                if (fsm.FsmName == fsmName) fsm.SendEvent(eventName);
            }
        }
    }
}
