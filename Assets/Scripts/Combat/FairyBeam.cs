using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// The two-hand beam (user 2026-12-03: "move both controller closer, so in game both hand are touching each other and
    /// hold only trigger in both hands, then the green light can be charged, to a point and when Player open both hand, a
    /// green beam can be shot out from both palm, if 2 hands are far from each other, the beam ends right away ... no
    /// name or tutorial ... a fun extra thing in the game, which can do real damage").
    /// - Charging: both hands empty, trigger only (the Fairy Hands palm pose), palms within Beam Touch: a green ball
    ///   grows between them over Beam Charge Seconds (a chime when full). Hands apart, or a hand doing something else for
    ///   a moment: the charge fades away.
    /// - Firing: open both hands (let go of the triggers) while they're still together, with at least Beam Min Charge: a
    ///   green beam from between the palms, the way they face (with the head's line as a help when they face each
    ///   other), up to Beam Range, stopping at the first thing in it. That thing takes Beam Damage every Beam Tick (the
    ///   blast rule: Toughness counts, drops and breaking as usual), with a green burst. It lasts Beam Seconds x the
    ///   charge (at least 1 s) and ends at once when the hands are more than Beam Break Gap apart.
    /// Numbers: Resources/Fairy Hands Settings. Made by the first Fairy Hand; one for both hands. No buzz, no words.
    /// </summary>
    [DisallowMultipleComponent]
    public class FairyBeam : MonoBehaviour
    {
        private enum State { Idle, Charging, Firing }

        // A hand may open a moment before the other: this long, in seconds, before the charge counts as dropped.
        private const float OpenGrace = 0.35f;
        private const float HitSoundEvery = 0.25f;

        private static FairyBeam instance;
        private static readonly RaycastHit[] hits = new RaycastHit[32];

        private State state;
        private float charge, fireCharge, fireUntil, nextTick, nextSound, waitSince = -1f;
        private bool cued;
        private LineRenderer line;
        private GameObject glow;
        private Light glowLamp;
        private ParticleSystem glowSparkles;
        private Vector3 glowScale = Vector3.one;
        private float glowIntensity = 1f;

        /// <summary>The beam is charging or firing (the palms are its: no single-palm charge).</summary>
        public static bool Busy => instance != null && instance.state != State.Idle;

        /// <summary>For tests: charging, firing or idle; the charge (0-1); what the beam hits now.</summary>
        public static string Now => instance == null ? "none" : $"{instance.state} {instance.charge:0.00}";

        /// <summary>
        /// Makes the one beam (the Fairy Hands call it), under the player's rig (the hand's root): the dark walks
        /// (StoryDarkWalk, GreenPathDarkness) switch off every glow that isn't the player's, and its ball is one.
        /// Its line and ball are placed in world space every frame, so the rig's moves don't matter.
        /// </summary>
        public static void Ensure(Transform hand)
        {
            if (instance != null) return;
            var go = new GameObject("Fairy Beam");
            if (hand != null)
            {
                var rig = hand.GetComponentInParent<Unity.XR.CoreUtils.XROrigin>(true);
                go.transform.SetParent(rig != null ? rig.transform : hand.root, false);
            }
            instance = go.AddComponent<FairyBeam>();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        private void Update()
        {
            var settings = FairyHandsSettings.Instance;
            FairyHand left = null, right = null;
            foreach (var hand in FairyHand.All)
            {
                if (hand == null || !hand.isActiveAndEnabled) continue;
                if (hand.IsLeft) left = hand;
                else right = hand;
            }
            if (!settings.Beam || left == null || right == null || Time.timeScale <= 0f)
            {
                if (state != State.Idle) Stop();
                return;
            }

            float gap = Vector3.Distance(left.PalmPoint, right.PalmPoint);
            var middle = (left.PalmPoint + right.PalmPoint) * 0.5f;
            switch (state)
            {
                case State.Idle:
                    if (left.PalmPose && right.PalmPose && gap <= settings.BeamTouch)
                    {
                        state = State.Charging;
                        charge = 0f;
                        cued = false;
                        waitSince = -1f;
                    }
                    break;

                case State.Charging:
                    if (gap > settings.BeamTouch * 1.6f) { Stop(); break; }
                    if (left.PalmPose && right.PalmPose)
                    {
                        waitSince = -1f;
                        charge = Mathf.Min(1f, charge + Time.deltaTime / settings.BeamChargeSeconds);
                        if (charge >= 1f && !cued)
                        {
                            cued = true;
                            if (settings.ChargedSound != null) AudioSource.PlayClipAtPoint(settings.ChargedSound, middle, settings.ChargedVolume);
                            if (glowSparkles != null) glowSparkles.Emit(25);
                        }
                    }
                    else if (left.IsOpen && right.IsOpen)
                    {
                        if (charge >= settings.BeamMinCharge) Fire(settings, middle);
                        else Stop();
                        break;
                    }
                    else
                    {
                        // One hand opened first (or slipped): wait a moment for the other.
                        if (waitSince < 0f) waitSince = Time.time;
                        if (Time.time - waitSince > OpenGrace) { Stop(); break; }
                    }
                    // Big enough to show past the cupped hands (the light's own orb is 8.5 cm).
                    ShowGlow(middle, Mathf.Lerp(0.6f, 2.6f, charge) * (1f + 0.08f * Mathf.Sin(Time.time * 18f)));
                    break;

                case State.Firing:
                    if (gap > settings.BeamBreakGap || Time.time >= fireUntil) { Stop(); break; }
                    Shine(settings, left, right, middle);
                    break;
            }
        }

        private void Fire(FairyHandsSettings settings, Vector3 middle)
        {
            state = State.Firing;
            fireCharge = charge;
            fireUntil = Time.time + Mathf.Lerp(1f, settings.BeamSeconds, charge);
            nextTick = Time.time;
            var shots = settings.ShotSounds;
            if (shots != null && shots.Length > 0)
            {
                var clip = shots[Random.Range(0, shots.Length)];
                if (clip != null) AudioSource.PlayClipAtPoint(clip, middle, settings.ShotVolume);
            }
            MakeLine(settings);
        }

        // The beam this frame: from between the palms, to the first thing in its way (not the player or what they hold).
        private void Shine(FairyHandsSettings settings, FairyHand left, FairyHand right, Vector3 middle)
        {
            var direction = Lift(Direction(left, right, middle), settings.BeamLift);
            var from = middle + direction * 0.06f;
            float radius = settings.BeamRadius * Mathf.Lerp(0.6f, 1f, fireCharge);
            Vector3 end = from + direction * settings.BeamRange;
            Collider target = null;
            int count = Physics.SphereCastNonAlloc(from, radius, direction, hits, settings.BeamRange, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                var hit = hits[i];
                if (hit.collider == null || Weapons.Blast.IsPlayer(hit.collider) || Held(hit.collider)) continue;
                if (hit.distance >= best) continue;
                best = hit.distance;
                target = hit.collider;
                end = hit.distance > 0f ? hit.point : hit.collider.ClosestPoint(from);
            }

            line.enabled = true;
            line.SetPosition(0, from);
            line.SetPosition(1, end);
            float width = settings.BeamWidth * Mathf.Lerp(0.6f, 1f, fireCharge);
            float flicker = 1f + 0.15f * Mathf.Sin(Time.time * 45f) + 0.05f * Mathf.Sin(Time.time * 97f);
            // Thins out over its last half second.
            float fade = Mathf.Clamp01((fireUntil - Time.time) / 0.5f);
            line.widthMultiplier = width * flicker * Mathf.Lerp(0.3f, 1f, fade);
            ShowGlow(from, Mathf.Lerp(0.8f, 1.6f, fireCharge) * flicker);

            if (target == null || Time.time < nextTick) return;
            nextTick = Time.time + settings.BeamTick;
            Weapons.Blast.Damage(target, end, settings.BeamDamage);
            if (settings.Burst != null) EffectPool.Play(settings.Burst, end, 0.8f + 0.6f * fireCharge);
            if (settings.HitSound != null && Time.time >= nextSound)
            {
                nextSound = Time.time + HitSoundEvery;
                AudioSource.PlayClipAtPoint(settings.HitSound, end, settings.HitVolume * 0.6f);
            }
        }

        // Where the player looks, through the hands; the palms steer it only when they push the same way (palms out, the
        // way the player looks). Palms facing each other, tilted, would otherwise shoot it at the floor.
        private static Vector3 Direction(FairyHand left, FairyHand right, Vector3 middle)
        {
            var facing = left.Facing + right.Facing;
            var eyes = Camera.main;
            // Mostly where the head looks (hands held low at the chest would aim it at the floor), some of the hands' line.
            var look = facing;
            if (eyes != null)
            {
                var hands = middle - eyes.transform.position;
                look = eyes.transform.forward * 0.6f + (hands.sqrMagnitude > 1e-6f ? hands.normalized : eyes.transform.forward) * 0.4f;
            }
            look = look.sqrMagnitude > 1e-6f ? look.normalized : Vector3.forward;
            // Palms facing each other (or apart) never steer it: only both pushed the same way, near where the head looks.
            if (Vector3.Dot(left.Facing, right.Facing) < 0.3f || facing.magnitude < 0.8f || Vector3.Dot(facing.normalized, look) < 0.5f) return look;
            return (facing.normalized * 0.6f + look * 0.4f).normalized;
        }

        // Turned up by 'degrees' (user 2026-12-03: it pointed at the ground), never past 70 degrees up.
        private static Vector3 Lift(Vector3 direction, float degrees)
        {
            if (degrees <= 0f) return direction;
            var flat = Vector3.ProjectOnPlane(direction, Vector3.up);
            if (flat.sqrMagnitude < 1e-6f) return direction;
            float pitch = Mathf.Asin(Mathf.Clamp(direction.y, -1f, 1f)) * Mathf.Rad2Deg;
            float up = Mathf.Min(pitch + degrees, 70f) * Mathf.Deg2Rad;
            return (flat.normalized * Mathf.Cos(up) + Vector3.up * Mathf.Sin(up)).normalized;
        }

        private static bool Held(Collider collider)
        {
            var body = collider.attachedRigidbody;
            return body != null && body.TryGetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>(out var grab) && grab.isSelected;
        }

        private void Stop()
        {
            state = State.Idle;
            charge = 0f;
            waitSince = -1f;
            if (line != null) line.enabled = false;
            if (glow != null) glow.SetActive(false);
        }

        private void MakeLine(FairyHandsSettings settings)
        {
            if (line != null) return;
            line = gameObject.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.numCapVertices = 6;
            line.alignment = LineAlignment.View;
            line.textureMode = LineTextureMode.Stretch;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.widthCurve = new AnimationCurve(new Keyframe(0f, 0.7f), new Keyframe(0.08f, 1f), new Keyframe(1f, 0.85f));
            if (settings.LineMaterial != null) line.sharedMaterial = settings.LineMaterial;
            line.startColor = line.endColor = Color.white;
            line.enabled = false;
        }

        // The green ball between the palms (the Fairy light, bigger).
        private void ShowGlow(Vector3 at, float size)
        {
            var settings = FairyHandsSettings.Instance;
            if (glow == null)
            {
                if (settings.LightPrefab == null) return;
                glow = Instantiate(settings.LightPrefab, transform);
                glow.name = "Fairy Beam Glow";
                glowScale = glow.transform.localScale;
                glowLamp = glow.GetComponentInChildren<Light>(true);
                if (glowLamp != null) glowIntensity = glowLamp.intensity;
                foreach (var system in glow.GetComponentsInChildren<ParticleSystem>(true))
                    if (system.name == "Sparkles") glowSparkles = system;
            }
            if (!glow.activeSelf) glow.SetActive(true);
            glow.transform.position = at;
            glow.transform.localScale = glowScale * size;
            if (glowLamp != null) glowLamp.intensity = glowIntensity * Mathf.Clamp(size, 0.3f, 1.5f);
        }
    }
}
