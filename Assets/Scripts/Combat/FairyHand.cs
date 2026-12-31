using System.Collections.Generic;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// The fairy hands (user, 2026-12-03). An empty hand (holding nothing, its Fist working):
    /// - Grip only (the index points): after Light After seconds the fingertip lights up and lights a boong like a candle
    ///   (Boong Smoke asks Try Light; it stays lit). After Full After seconds it's fully charged (a chime) and paints a
    ///   glowing line in the air as the fingertip moves (Fairy Shape), up to Ink metres; letting go of the grip, or the
    ///   ink running out, finishes the shape. It floats for Shape Seconds; a punch (either fist) sends it flying as one
    ///   piece. To paint again, let go of the grip and squeeze it again. No painting while arm-swing walking.
    /// - Trigger only (the index curls): the palm charges up over Charge Seconds (its light grows; a chime when full).
    ///   Leaving the pose (letting go, or closing a fist) keeps the charge for Keep Seconds: the player's next hit that
    ///   hurts an enemy (a punch, a throw, a weapon, a flying shape, either hand) uses it all: damage times up to Max
    ///   Damage Times and a stun of up to Max Stun Seconds (Enemy Hit Damage, PlayMaker Hits call Spend Charge). One
    ///   charge at a time, for the player; a new one replaces it.
    /// No buzz (user rule). Numbers: Resources/Fairy Hands Settings. Each Fist adds one to its controller by itself.
    /// </summary>
    [DisallowMultipleComponent]
    public class FairyHand : MonoBehaviour
    {
        // Fingertips lit now, for the boongs.
        private static readonly List<FairyHand> lit = new();
        // Both hands (for the two-hand beam).
        private static readonly List<FairyHand> hands = new();

        /// <summary>The fairy hands now (enabled ones).</summary>
        public static IReadOnlyList<FairyHand> All => hands;

        /// <summary>The hands are busy with something else (painting at the Face Workshop's board): no fingertip light, no
        /// palm charge and no two-hand beam meanwhile.</summary>
        public static bool Quiet { get; set; }

        /// <summary>This hand is empty in the trigger-only pose right now (whether or not the beam is using it).</summary>
        public bool PalmPose { get; private set; }

        /// <summary>This hand is empty and open (grip and trigger both let go).</summary>
        public bool IsOpen { get; private set; }

        /// <summary>The left hand (by its controller's name).</summary>
        public bool IsLeft => name.IndexOf("Left", System.StringComparison.OrdinalIgnoreCase) >= 0;

        /// <summary>Just out of the palm, in world space.</summary>
        public Vector3 PalmPoint => (palm != null ? palm.position : transform.position) + Facing * 0.045f;

        /// <summary>Which way the palm faces (world).</summary>
        public Vector3 Facing => fist != null ? fist.PalmFacing : transform.forward;

        /// <summary>
        /// Which way this hand's pick-up line points (world, unit): its Near-Far Interactor's far ray, from where the line
        /// starts. False when the hand has none.
        /// </summary>
        public bool TryRay(out Vector3 direction)
        {
            var origin = RayOrigin;
            direction = origin != null ? origin.forward : Vector3.zero;
            return origin != null;
        }

        /// <summary>Where this hand's pick-up line starts (world), or none.</summary>
        public Transform RayOrigin
        {
            get
            {
                if (rayCaster == null)
                {
                    if (rayLooked) return null;
                    rayLooked = true;
                    var interactor = GetComponentInChildren<UnityEngine.XR.Interaction.Toolkit.Interactors.NearFarInteractor>(true);
                    rayCaster = interactor != null ? interactor.farInteractionCaster as UnityEngine.XR.Interaction.Toolkit.Interactors.Casters.InteractionCasterBase : null;
                    if (rayCaster == null) return null;
                }
                return rayCaster.effectiveCastOrigin != null ? rayCaster.effectiveCastOrigin : rayCaster.transform;
            }
        }

        private UnityEngine.XR.Interaction.Toolkit.Interactors.Casters.InteractionCasterBase rayCaster;
        private bool rayLooked;

        // The player's palm charge, kept after the pose (one at a time).
        private static float stored;
        private static float storedUntil = -1f;
        private static FairyHand storedBy;

        private Fist fist;
        private Transform indexBase, indexTip, palm;
        private Glow finger, palmGlow;
        // The palm's light has the run's sweet colour (Palm Colours); the finger's stays the Fairy's green.
        private PalmTint palmTint;
        private float pointingSince = -1f;
        private bool fullCharged, inkSpent;
        private FairyShape shape;
        // What the line was worth when it last sparkled (Tier Sparkle).
        private int worth;
        // Cut short by a menu, the face board or a lost controller: grip and trigger must both be let go first.
        private bool mustLetGo;
        private bool charging;
        private float charge;
        private bool chargeCued;
        private Game.Locomotion.ArmSwingMoveProvider armSwing;
        private bool armSwingLooked;

        // A light made from the light prefab: its Light and sparkles, shown at a size and brightness.
        private class Glow
        {
            public GameObject go;
            public Light lamp;
            public ParticleSystem sparkles;
            public Vector3 scale = Vector3.one;
            public float intensity = 1f;
            public float level;

            public void Show(Vector3 at, float size)
            {
                if (go == null) return;
                bool on = size > 0.001f;
                if (go.activeSelf != on) go.SetActive(on);
                if (!on) return;
                go.transform.position = at;
                go.transform.localScale = scale * size;
                if (lamp != null) lamp.intensity = intensity * Mathf.Clamp01(size);
            }
        }

        /// <summary>Puts one on this fist's controller (the Fist calls it).</summary>
        public static void Ensure(Fist fist)
        {
            if (fist != null && !fist.TryGetComponent<FairyHand>(out _)) fist.gameObject.AddComponent<FairyHand>();
        }

        /// <summary>A lit fingertip that touches the sphere at 'point' with 'radius' (world space), for a boong.</summary>
        public static bool TryLight(Vector3 point, float radius, out FairyHand hand)
        {
            hand = null;
            float best = float.MaxValue;
            float reach = Mathf.Max(0f, radius) + FairyHandsSettings.Instance.LightReach;
            foreach (var candidate in lit)
            {
                if (candidate == null || !candidate.IsLit) continue;
                float distance = (candidate.LightPoint - point).sqrMagnitude;
                if (distance > reach * reach || distance >= best) continue;
                best = distance;
                hand = candidate;
            }
            return hand != null;
        }

        /// <summary>The player's palm charge right now (0 = none), kept after the pose until it runs out.</summary>
        public static float StoredCharge => Time.time < storedUntil ? stored : 0f;

        /// <summary>
        /// A hit of the player's that hurts uses the palm charge: returns how much it was (0 to 1; 0 = none) and empties it,
        /// with a green burst and a sound at 'at'.
        /// </summary>
        public static float SpendCharge(Vector3 at)
        {
            float charge = StoredCharge;
            if (charge <= 0f) return 0f;
            stored = 0f;
            storedUntil = -1f;
            storedBy = null;
            var settings = FairyHandsSettings.Instance;
            if (settings.Burst != null) EffectPool.Play(settings.Burst, at, 1.2f + 1.3f * charge);
            if (settings.HitSound != null) AudioSource.PlayClipAtPoint(settings.HitSound, at, settings.HitVolume);
            return charge;
        }

        /// <summary>Whether the fingertip is lit (it lights boongs).</summary>
        public bool IsLit => finger != null && finger.level > 0f && finger.go != null && finger.go.activeInHierarchy;

        /// <summary>Where the fingertip light is, in world space.</summary>
        public Vector3 LightPoint => finger != null && finger.go != null ? finger.go.transform.position : FingerTip;

        /// <summary>The fingertip lit a boong at 'at': a burst of sparkles and a chime.</summary>
        public void LitSomething(Vector3 at)
        {
            if (finger != null && finger.sparkles != null) finger.sparkles.Emit(30);
            var settings = FairyHandsSettings.Instance;
            if (settings.BoongSound != null) AudioSource.PlayClipAtPoint(settings.BoongSound, at, settings.BoongVolume);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            lit.Clear();
            hands.Clear();
            Quiet = false;
            stored = 0f;
            storedUntil = -1f;
            storedBy = null;
        }

        private void Awake()
        {
            fist = GetComponent<Fist>();
            foreach (var bone in GetComponentsInChildren<Transform>(true))
            {
                string boneName = bone.name;
                if (indexBase == null && boneName.StartsWith("f_index.01")) indexBase = bone;
                else if (indexTip == null && boneName.StartsWith("f_index.03")) indexTip = bone;
                else if (palm == null && boneName.StartsWith("palm.02")) palm = bone;
            }
            FairyBeam.Ensure(transform);
        }

        private void OnEnable()
        {
            if (!hands.Contains(this)) hands.Add(this);
            palmTint?.Listen();
        }

        private void OnDisable()
        {
            hands.Remove(this);
            palmTint?.Stop();
            PalmPose = false;
            IsOpen = false;
            mustLetGo = false;
            StopPointing();
            charging = false;
            charge = 0f;
            lit.Remove(this);
            if (finger != null && finger.go != null) finger.go.SetActive(false);
            if (palmGlow != null && palmGlow.go != null) palmGlow.go.SetActive(false);
        }

        private void OnDestroy()
        {
            if (finger != null && finger.go != null) Destroy(finger.go);
            if (palmGlow != null && palmGlow.go != null) Destroy(palmGlow.go);
        }

        private void Update()
        {
            var settings = FairyHandsSettings.Instance;
            bool working = fist != null && fist.isActiveAndEnabled;
            float grip = working ? fist.GripValue : 0f;
            float trigger = working ? fist.TriggerValue : 0f;
            // Paused (a menu or a notice up): the trigger is clicking buttons, so nothing charges or lights (2026-12-03:
            // the palm light stayed on through menus, and a kept charge's clock stands still while paused).
            bool paused = Time.timeScale <= 0f;
            bool lost = working && HandTracking.Lost(fist.IsLeftHand);
            var feedback = HandsFeedbackSettings.I;
            if (grip <= settings.Loose && trigger <= settings.Loose) mustLetGo = false;
            else if ((paused || Quiet || lost) && feedback != null && feedback.freshGesture) mustLetGo = true;
            bool empty = working && !fist.IsHolding && !paused && !Quiet && !lost && !mustLetGo;
            bool pointing = empty && settings.FingerLight && grip >= settings.Squeeze && trigger <= settings.Loose;
            PalmPose = empty && trigger >= settings.Squeeze && grip <= settings.Loose;
            IsOpen = empty && trigger <= settings.Loose && grip <= settings.Loose;
            // While the two-hand beam charges or fires, the palms are its: no single-palm charge (and nothing kept).
            bool beamBusy = FairyBeam.Busy;
            bool palming = PalmPose && settings.PalmCharge && !beamBusy;

            WatchFinger(settings, pointing);
            WatchPalm(settings, palming, beamBusy);
            if (IsLit) { if (!lit.Contains(this)) lit.Add(this); }
            else lit.Remove(this);
        }

        // After the hand's animation: the lights sit at the fingertip and just out of the palm.
        private void LateUpdate()
        {
            var settings = FairyHandsSettings.Instance;
            bool paused = Time.timeScale <= 0f;
            if (finger != null) finger.Show(FingerTip, paused ? 0f : finger.level);
            if (palmGlow != null)
            {
                palmTint?.Step();
                var centre = palm != null ? palm.position : transform.position;
                palmGlow.Show(centre + fist.PalmFacing * 0.045f, paused ? 0f : palmGlow.level * settings.PalmSize);
            }
            if (shape == null) return;
            shape.Add(FingerTip);
            // Worth one more damage: a few sparkles (the line itself shows the first step, its glint).
            int now = shape.Worth;
            var feedback = HandsFeedbackSettings.I;
            if (now > worth && now > 1 && feedback != null && feedback.tierSparkle && finger?.sparkles != null) finger.sparkles.Emit(8);
            worth = now;
        }

        // ------------------------------------------------------------------ the finger

        private void WatchFinger(FairyHandsSettings settings, bool pointing)
        {
            if (!pointing)
            {
                StopPointing();
                return;
            }
            if (pointingSince < 0f) pointingSince = Time.time;
            float held = Time.time - pointingSince;
            if (!fullCharged && held >= settings.FullAfter)
            {
                fullCharged = true;
                Cue(settings, FingerTip);
                if (finger?.sparkles != null) finger.sparkles.Emit(20);
            }
            float size = held < settings.LightAfter ? 0f : fullCharged && !inkSpent ? settings.FingerSize.y : settings.FingerSize.x;
            if (size > 0f) Make(ref finger, settings, "Fairy Finger Light");
            if (finger != null) finger.level = Mathf.MoveTowards(finger.level, size, Time.deltaTime * 2f);

            // Painting: fully charged, ink left, not walking by swinging the arms, the game running.
            bool paint = fullCharged && !inkSpent && Time.timeScale > 0f && !ArmSwinging();
            if (paint && shape == null)
            {
                shape = FairyShape.Begin(FingerTip, settings);
                worth = 0;
            }
            else if (!paint && shape != null) EndShape();
            if (shape != null && shape.InkLeft <= 0f) EndShape();
        }

        private void StopPointing()
        {
            if (shape != null) EndShape();
            pointingSince = -1f;
            fullCharged = false;
            inkSpent = false;
            if (finger != null) finger.level = 0f;
        }

        private void EndShape()
        {
            if (shape != null) shape.Finish();
            shape = null;
            inkSpent = true;
        }

        /// <summary>The tip of the index finger (a little past its last joint), or the controller.</summary>
        public Vector3 Tip => FingerTip;

        private Vector3 FingerTip
        {
            get
            {
                if (indexBase == null || indexTip == null) return transform.position;
                var finger = indexTip.position - indexBase.position;
                return indexTip.position + finger.normalized * (finger.magnitude * 0.35f);
            }
        }

        private bool ArmSwinging()
        {
            if (!armSwingLooked)
            {
                armSwingLooked = true;
                armSwing = FindAnyObjectByType<Game.Locomotion.ArmSwingMoveProvider>();
            }
            return armSwing != null && armSwing.isActiveAndEnabled && armSwing.SwingAmount > 0.05f;
        }

        // ------------------------------------------------------------------ the palm

        private void WatchPalm(FairyHandsSettings settings, bool palming, bool beamBusy)
        {
            if (palming)
            {
                if (!charging)
                {
                    charging = true;
                    charge = 0f;
                    chargeCued = false;
                    Make(ref palmGlow, settings, "Fairy Palm Light");
                    if (palmTint == null && palmGlow != null)
                    {
                        palmTint = new PalmTint(palmGlow.go);
                        palmTint.Listen();
                    }
                }
                charge = Mathf.Min(1f, charge + Time.deltaTime / Mathf.Max(settings.ChargeSeconds, 0.05f));
                if (charge >= 1f && !chargeCued)
                {
                    chargeCued = true;
                    Cue(settings, transform.position);
                    if (palmGlow?.sparkles != null) palmGlow.sparkles.Emit(25);
                }
            }
            else if (charging)
            {
                // Out of the pose (let go, or closed into a fist): the charge is kept a while, or lost if it's small.
                charging = false;
                if (charge >= settings.MinCharge && !beamBusy)
                {
                    stored = charge;
                    storedUntil = Time.time + settings.KeepSeconds;
                    storedBy = this;
                }
                charge = 0f;
            }

            if (palmGlow == null) return;
            float level = 0f;
            if (charging) level = Mathf.Lerp(0.25f, 1f, charge);
            else if (storedBy == this && StoredCharge > 0f)
            {
                // Kept: it dims as it runs out (all of the last second).
                float left = (storedUntil - Time.time) / Mathf.Max(settings.KeepSeconds, 0.01f);
                level = Mathf.Lerp(0.25f, 1f, stored) * Mathf.Clamp01(left * 3f);
            }
            palmGlow.level = level;
        }

        // ------------------------------------------------------------------ shared

        private void Make(ref Glow glow, FairyHandsSettings settings, string glowName)
        {
            if (glow != null || settings.LightPrefab == null) return;
            var go = Instantiate(settings.LightPrefab, transform);
            go.name = glowName;
            glow = new Glow { go = go, scale = go.transform.localScale };
            glow.lamp = go.GetComponentInChildren<Light>(true);
            if (glow.lamp != null) glow.intensity = glow.lamp.intensity;
            foreach (var system in go.GetComponentsInChildren<ParticleSystem>(true))
            {
                if (system.name == "Sparkles") glow.sparkles = system;
            }
            go.SetActive(false);
        }

        private static void Cue(FairyHandsSettings settings, Vector3 at)
        {
            if (settings.ChargedSound != null) AudioSource.PlayClipAtPoint(settings.ChargedSound, at, settings.ChargedVolume);
        }
    }
}
