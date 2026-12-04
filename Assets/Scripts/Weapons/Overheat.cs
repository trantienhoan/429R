using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using Random = UnityEngine.Random;

namespace Game.Weapons
{
    /// <summary>
    /// Stops a gun being spammed. Fire it Shots times within Seconds and it overheats: it beeps, shakes, puffs smoke and
    /// buzzes the hand for Fuse seconds (time to throw it away!), then explodes like a grenade. Enemies in the blast are
    /// hurt, the player too if they still hold it or stand close, and the gun breaks into its pieces. The last shots
    /// before that buzz the hand as a warning. Counts trigger pulls (the grab's Activate). Goes on the gun's root, next
    /// to its XR Grab Interactable; Tools > 429 Game > Weapons > Make Boong Gun Overheat adds it.
    /// User 2026-12-04 ("the broken stage comes too late even when the gun breaks in the player's hand", "lack of red
    /// blinking before the gun explodes"):
    /// - Red blink: the game's hit blink (Hit Settings > Hit Blink, the red an enemy goes when a hit hurts it) once on
    ///   each warning shot, then over and over while it burns, faster and faster (like the bee's ticking bomb).
    /// - Break At Once: when its health reaches 0 (worn out or blown up) the whole gun goes in that frame: out of the
    ///   hand, hidden, its colliders off, so only its falling pieces are seen. Before, its Health FSM's Activate Parts
    ///   showed the pieces inside the still-whole gun, which stayed in the hand and shrank away over 1 s (90% size at
    ///   0.35 s, half at 0.76 s); the FSM still removes it after that second, now unseen.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(XRGrabInteractable))]
    public class Overheat : MonoBehaviour
    {
        [Header("Overheat")]
        [Tooltip("This many shots...")]
        [Min(2)]
        [SerializeField] private int shots = 7;
        [Tooltip("...fired within this many seconds overheat it.")]
        [Min(0.1f)]
        [SerializeField] private float seconds = 3f;
        [Tooltip("Once this many shots have been fired within Seconds, each shot buzzes the hand: it's getting hot. " +
                 "0 = no warning.")]
        [Min(0)]
        [SerializeField] private int warnFrom = 5;
        [Tooltip("Seconds from overheating to exploding: time to throw it away.")]
        [Min(0f)]
        [SerializeField] private float fuse = 1.5f;

        [Header("Shot")]
        [Tooltip("Played on every trigger pull (the shot itself), e.g. elon_boong_shoot. Empty: none.")]
        [SerializeField] private AudioClip shotSound;
        [Tooltip("More takes of the shot: each shot plays one of these or Shot Sound, at random (user 2026-11-27: the " +
                 "same loud shot over and over was \"really annoying\").")]
        [SerializeField] private AudioClip[] moreShotSounds = Array.Empty<AudioClip>();
        [Range(0f, 1f)]
        [SerializeField] private float shotVolume = 0.9f;
        [Tooltip("Each shot's pitch, at random in this range (1, 1 = always the same).")]
        [SerializeField] private Vector2 shotPitch = Vector2.one;

        [Header("About to blow")]
        [Tooltip("Optional: the part that shakes, e.g. its model. Empty: nothing shakes.")]
        [SerializeField] private Transform shakePart;
        [Tooltip("How far it shakes, in metres.")]
        [Min(0f)]
        [SerializeField] private float shake = 0.008f;
        [Tooltip("Played over and over until it explodes, e.g. a beep.")]
        [SerializeField] private AudioClip warningSound;
        [Tooltip("Optional: puffed out a few times a second until it explodes, e.g. smoke.")]
        [SerializeField] private GameObject smoke;
        [Tooltip("Size of each puff. The Hyper Casual FX smoke is about 13 m wide, so 0.04 makes it about half a metre.")]
        [Min(0f)]
        [SerializeField] private float smokeScale = 0.04f;
        [Tooltip("Blinks red, the game's hit blink (Hit Settings > Hit Blink sets the colour and how strong): once, short, " +
                 "on each warning shot (Warn From), then over and over while it burns. Off: no blink.")]
        [SerializeField] private bool blinkRed = true;
        [Tooltip("Red blinks a second while it burns: x as it starts to burn, y just before it explodes (faster and " +
                 "faster, like the bee's ticking bomb). 3 to 8 makes 7 blinks in a 1.5 s fuse.")]
        [SerializeField] private Vector2 burnBlinks = new(3f, 8f);

        [Header("Blast")]
        [Tooltip("How far the blast reaches, in metres.")]
        [Min(0.1f)]
        [SerializeField] private float radius = 2f;
        [Tooltip("Health everything in the blast loses (a flip-flop grenade takes 3).")]
        [Min(0f)]
        [SerializeField] private float damage = 3f;
        [Tooltip("How fast loose objects in the middle of the blast are pushed away, in metres per second. 0 = no push.")]
        [Min(0f)]
        [SerializeField] private float push = 5f;
        [Tooltip("Event sent to the player's Damage FSM if they're in the blast (holding it counts): Damage (a bug " +
                 "bite), DamageHeavy, ... Empty: it never hurts the player.")]
        [SerializeField] private string playerEvent = "Damage";
        [Tooltip("On: it breaks the way it normally breaks (its Health FSM drops its pieces). Off: it just vanishes.")]
        [SerializeField] private bool breakApart = true;

        [Header("Breaking")]
        [Tooltip("When it breaks (its Health FSM's health reaches 0: worn out by hits, or blown up) the whole gun goes at " +
                 "once: it leaves the hand, hides, and its colliders go off, so only its pieces are left. Off: it stays in " +
                 "the hand, whole, and shrinks away over its Health FSM's second (the old way).")]
        [SerializeField] private bool breakAtOnce = true;

        [Header("Effects")]
        [Tooltip("Particle effects that appear where it explodes.")]
        [SerializeField] private GameObject[] effects = Array.Empty<GameObject>();
        [SerializeField] private AudioClip sound;
        [Range(0f, 1f)]
        [SerializeField] private float volume = 1f;
        [Tooltip("How hard the hand holding it (or that threw it) buzzes when it explodes (0-1).")]
        [Range(0f, 1f)]
        [SerializeField] private float rumbleStrength = 1f;
        [Min(0f)]
        [SerializeField] private float rumbleDuration = 0.4f;

        private const float PuffEvery = 0.5f;
        private const float BuzzEvery = 0.1f;

        private XRGrabInteractable grab;
        private Rigidbody body;
        private AudioSource speaker;
        private XRBaseInputInteractor lastHand;
        private float[] shotTimes;
        private int nextShot;
        // When it explodes; below 0 while it isn't burning.
        private float blowAt = -1f;
        private float nextBeep, nextPuff, nextBuzz;
        private Vector3 shakeOffset;
        private bool exploded;
        // How far to the next red blink while it burns (1 = blink now).
        private float blinkPhase;
        // Its Health FSM's health (found at Start), and whether it has broken (Break At Once done).
        private HutongGames.PlayMaker.FsmFloat health;
        private bool broken;
        // The gun's own body: its meshes and colliders, the ones on at load. Its pieces and break smoke start switched
        // off, so they're not in these.
        private readonly List<Renderer> ownRenderers = new();
        private readonly List<Collider> ownColliders = new();

        private void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            body = GetComponent<Rigidbody>();
            speaker = GetComponent<AudioSource>();
            shotTimes = new float[shots];
            for (int i = 0; i < shotTimes.Length; i++) shotTimes[i] = float.NegativeInfinity;
            grab.activated.AddListener(OnShot);
            grab.selectEntered.AddListener(OnGrabbed);
            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                if (r.enabled && !(r is ParticleSystemRenderer)) ownRenderers.Add(r);
            }
            foreach (var c in GetComponentsInChildren<Collider>())
            {
                if (c.enabled) ownColliders.Add(c);
            }
            // Ready at load, so the first explosion doesn't stutter.
            Blast.Warm(effects);
            EffectPool.Warm(smoke);
        }

        // After every Awake, so its FSMs are set up.
        private void Start()
        {
            if (breakAtOnce) Blast.HasHealth(gameObject, out health, out _);
        }

        private void OnDestroy()
        {
            if (grab == null) return;
            grab.activated.RemoveListener(OnShot);
            grab.selectEntered.RemoveListener(OnGrabbed);
        }

        // Shot Sound or one of the more takes, at random (whichever are set).
        private AudioClip PickShot()
        {
            int count = (shotSound != null ? 1 : 0) + (moreShotSounds != null ? moreShotSounds.Length : 0);
            if (count == 0) return null;
            int pick = Random.Range(0, count);
            if (shotSound != null && pick-- == 0) return shotSound;
            for (int i = 0; moreShotSounds != null && i < moreShotSounds.Length; i++)
                if (pick-- == 0 && moreShotSounds[i] != null) return moreShotSounds[i];
            return shotSound;
        }

        private void OnGrabbed(SelectEnterEventArgs args)
        {
            if (args.interactorObject is XRBaseInputInteractor hand) lastHand = hand;
        }

        private void OnShot(ActivateEventArgs args)
        {
            if (!isActiveAndEnabled || exploded || broken) return;
            // The gun still fires while it burns (the shot is the launcher's), so the shot is heard then too.
            var clip = PickShot();
            if (clip != null)
            {
                if (speaker != null)
                {
                    speaker.pitch = Random.Range(Mathf.Min(shotPitch.x, shotPitch.y), Mathf.Max(shotPitch.x, shotPitch.y));
                    speaker.PlayOneShot(clip, shotVolume);
                }
                else AudioSource.PlayClipAtPoint(clip, transform.position, shotVolume);
            }
            if (blowAt >= 0f) return;
            if (args.interactorObject is XRBaseInputInteractor hand) lastHand = hand;

            // The times of the last 'shots' shots: all of them within 'seconds' overheats it.
            shotTimes[nextShot] = Time.time;
            nextShot = (nextShot + 1) % shotTimes.Length;
            int recent = 0;
            foreach (float time in shotTimes)
            {
                if (Time.time - time <= seconds) recent++;
            }

            if (recent >= shotTimes.Length)
            {
                blowAt = Time.time + fuse;
                nextBeep = nextPuff = nextBuzz = Time.time;
                // The first red blink at once.
                blinkPhase = 1f;
            }
            else if (warnFrom > 0 && recent >= warnFrom)
            {
                Buzz(Mathf.Lerp(0.3f, 0.7f, (recent - warnFrom) / (float)Mathf.Max(1, shotTimes.Length - 1 - warnFrom)), 0.1f);
                // It's getting hot: one short blink (a normal hit's).
                BlinkRed(false);
            }
        }

        private void Update()
        {
            // Broken (worn out, blown up, any blast): the whole gun goes now (its Health FSM is on its way too).
            if (!broken && health != null && health.Value <= 0f)
            {
                BreakNow();
                return;
            }
            if (blowAt < 0f) return;
            StopShaking();

            float now = Time.time;
            if (now >= blowAt)
            {
                Explode();
                return;
            }

            float heat = 1f - (blowAt - now) / Mathf.Max(fuse, 0.01f);
            if (now >= nextBeep && warningSound != null)
            {
                if (speaker != null)
                {
                    speaker.pitch = 1f;
                    speaker.PlayOneShot(warningSound, volume);
                }
                else AudioSource.PlayClipAtPoint(warningSound, transform.position, volume);
                nextBeep = now + Mathf.Max(warningSound.length, 0.2f);
            }
            if (now >= nextPuff && smoke != null)
            {
                // Smoke Scale is the puff's size; the pool scales the prefab's own size.
                float prefabScale = Mathf.Max(smoke.transform.localScale.x, 0.0001f);
                EffectPool.Play(smoke, body.worldCenterOfMass, smokeScale / prefabScale);
                nextPuff = now + PuffEvery;
            }
            if (now >= nextBuzz)
            {
                Buzz(Mathf.Lerp(0.3f, 1f, heat), BuzzEvery);
                nextBuzz = now + BuzzEvery;
            }
            // Red blinks, faster and faster (a hard hit's blink each).
            blinkPhase += Mathf.Lerp(burnBlinks.x, burnBlinks.y, heat * heat) * Time.deltaTime;
            if (blinkPhase >= 1f)
            {
                blinkPhase -= Mathf.Floor(blinkPhase);
                BlinkRed(true);
            }
        }

        // The game's red hit blink on the gun (Hit Settings > Hit Blink): a normal hit's, or a hard hit's (a bit longer).
        private void BlinkRed(bool strong)
        {
            if (!blinkRed) return;
            Game.Combat.HitSettings.Shared.Blink(this, new Game.Combat.HitResult(0f, 1f, strong));
        }

        // Back to its own colours (a blink running when it blows up would turn its pieces red too).
        private void StopBlink()
        {
            if (TryGetComponent(out Game.Combat.HitBlink blink) && blink.enabled) blink.enabled = false;
        }

        // Shaken after the Animator has posed it, and put back before it does again.
        private void LateUpdate()
        {
            if (blowAt < 0f || shakePart == null || shake <= 0f) return;
            var parent = shakePart.parent;
            var offset = Random.insideUnitSphere * shake;
            shakeOffset = parent != null ? parent.InverseTransformVector(offset) : offset;
            shakePart.localPosition += shakeOffset;
        }

        private void StopShaking()
        {
            if (shakePart != null) shakePart.localPosition -= shakeOffset;
            shakeOffset = Vector3.zero;
        }

        private void Explode()
        {
            blowAt = -1f;
            exploded = true;
            StopShaking();
            StopBlink();

            // The player is hurt if they're in the blast, or still holding it.
            // The player's weapon going off (Hot Hands gives blasts no bonus).
            Blast.Explode(body.worldCenterOfMass, radius, damage, push, body, effects, sound, volume, playerEvent, grab.isSelected);
            Buzz(rumbleStrength, rumbleDuration);

            // Breaking the usual way lets its own Health FSM drop the pieces and remove it; otherwise it just vanishes.
            // Weapon Wear is switched off first: it gives back part of a small loss (Weapon Efficiency), so a worn gun
            // would never reach 0 and stay whole.
            if (breakApart && Blast.HasHealth(gameObject, out var ownHealth, out _) && ownHealth != null)
            {
                if (TryGetComponent(out Game.Leveling.WeaponWear wear)) wear.enabled = false;
                // It broke itself, not a hit: no damage number.
                Game.Combat.DamageNumbers.Quiet(gameObject);
                ownHealth.Value = 0f;
                if (breakAtOnce) BreakNow();
            }
            else Destroy(gameObject);
        }

        // Broken: the gun itself goes in this frame and only its pieces are left (its Health FSM shows them now, then
        // shrinks the gun away and removes it a second later; that part is unseen now). Before, it stayed in the hand,
        // whole, around its own pieces until it had shrunk.
        private void BreakNow()
        {
            broken = true;
            blowAt = -1f;
            StopShaking();
            StopBlink();
            // Out of the hand, and nobody can take it again.
            if (grab.isSelected && grab.interactionManager != null)
                grab.interactionManager.CancelInteractableSelection((IXRSelectInteractable)grab);
            grab.enabled = false;
            foreach (var r in ownRenderers)
            {
                if (r != null) r.enabled = false;
            }
            foreach (var c in ownColliders)
            {
                if (c != null) c.enabled = false;
            }
            // Stays where it broke (no colliders now: it would fall through the floor).
            if (body != null) body.constraints = RigidbodyConstraints.FreezeAll;
        }

        // The hand holding it, or failing that the last one that did.
        private void Buzz(float strength, float duration)
        {
            if (strength <= 0f) return;
            var hand = grab.isSelected && grab.firstInteractorSelecting is XRBaseInputInteractor holder ? holder : lastHand;
            Game.Combat.HitBuzz.Other(hand, strength, duration);
        }

    }
}
