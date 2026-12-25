using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// What the guard shield shows (Guard Shield): a thin rim that closes from the chin up while both fists are held up,
    /// gone soon after the shield is there, and one crack in from the rim once the shield is below half. It rides in front
    /// of the eyes, out at the rim, so the view straight ahead stays clear. Only a look; no sound, no buzz.
    /// </summary>
    [DisallowMultipleComponent]
    // After the headset's pose has moved the camera this frame.
    [DefaultExecutionOrder(200)]
    public class GuardRim : MonoBehaviour
    {
        private const int Points = 64;
        // Where the crack starts on the rim, in degrees from straight up: high on the right (the raised fists hide it lower).
        private const float CrackAt = 50f;
        // The crack's zigzag: how far in (0 at the rim, 1 at its end), and how far sideways as a share of its length.
        private static readonly Vector2[] Zigzag =
            { new(0f, 0f), new(0.24f, 0.13f), new(0.42f, -0.08f), new(0.68f, 0.1f), new(0.82f, -0.03f), new(1f, 0.05f) };

        private static GuardRim instance;
        private HandsFeedbackSettings settings;
        private Transform eyes;
        private LineRenderer rim, crack;
        private float closed;
        private float fade;
        private float crackUntil = -1f;
        private bool forming, crackHeld;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;

        /// <summary>The rim's share closed now, 0 when it isn't drawn (tests).</summary>
        public static float Shown => instance != null && instance.rim.enabled ? instance.closed : 0f;

        /// <summary>The crack is drawn now (tests).</summary>
        public static bool Cracked => instance != null && instance.crack.enabled;

        private static GuardRim Get(Transform eyes)
        {
            var settings = HandsFeedbackSettings.I;
            if (settings == null || eyes == null) return null;
            if (instance == null)
            {
                var go = new GameObject("Guard Rim");
                // Under the rig, like the beam: the dark walks switch off every glow that isn't the player's.
                var rig = eyes.GetComponentInParent<Unity.XR.CoreUtils.XROrigin>(true);
                if (rig != null) go.transform.SetParent(rig.transform, false);
                instance = go.AddComponent<GuardRim>();
                instance.settings = settings;
                instance.rim = settings.MakeLine("Rim", go.transform, settings.rimThickness);
                instance.crack = settings.MakeLine("Crack", go.transform, settings.rimThickness * 0.8f);
                instance.crack.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.25f));
            }
            instance.eyes = eyes;
            instance.enabled = true;
            return instance;
        }

        /// <summary>The fists have been up this share of the time it takes (0 to 1).</summary>
        public static void Form(Transform eyes, float share)
        {
            var settings = HandsFeedbackSettings.I;
            if (settings == null || !settings.guardRim) return;
            var it = Get(eyes);
            if (it == null) return;
            it.forming = true;
            it.closed = Mathf.Clamp01(share);
            it.fade = 1f;
        }

        /// <summary>The shield is up: the rim closes and fades.</summary>
        public static void Close()
        {
            if (instance == null || !instance.forming) return;
            instance.forming = false;
            instance.closed = 1f;
        }

        /// <summary>The fists came down before it was made: the rim is gone at once.</summary>
        public static void Cancel()
        {
            if (instance == null || !instance.forming) return;
            instance.forming = false;
            instance.fade = 0f;
        }

        /// <summary>A shield below half took a hit.</summary>
        public static void Crack(Transform eyes)
        {
            var settings = HandsFeedbackSettings.I;
            if (settings == null || !settings.guardCrack) return;
            var it = Get(eyes);
            if (it != null) it.crackUntil = Time.time + settings.crackSeconds;
        }

        /// <summary>The fists are up behind a shield below half (true), or not.</summary>
        public static void Hold(Transform eyes, bool held)
        {
            var settings = HandsFeedbackSettings.I;
            if (instance == null && !held) return;
            if (settings == null || !settings.guardCrack) held = false;
            var it = held ? Get(eyes) : instance;
            if (it != null) it.crackHeld = held;
        }

        /// <summary>No shield any more (broken, or a new run).</summary>
        public static void Hide()
        {
            if (instance == null) return;
            instance.forming = instance.crackHeld = false;
            instance.fade = 0f;
            instance.crackUntil = -1f;
        }

        private void LateUpdate()
        {
            if (eyes == null) return;
            if (!forming) fade = Mathf.MoveTowards(fade, 0f, Time.deltaTime / settings.rimFade);
            bool showRim = fade > 0f && closed > 0.01f && settings.guardRim;
            float left = crackHeld ? 1f : Mathf.Clamp01((crackUntil - Time.time) / 0.3f);
            bool showCrack = left > 0f && settings.guardCrack;
            if (rim.enabled != showRim) rim.enabled = showRim;
            if (crack.enabled != showCrack) crack.enabled = showCrack;
            if (!showRim && !showCrack)
            {
                enabled = false;
                return;
            }
            transform.SetPositionAndRotation(eyes.position + eyes.forward * settings.rimDistance, eyes.rotation);
            float radius = settings.rimSize * 0.5f;
            if (showRim) DrawRim(radius);
            if (showCrack) DrawCrack(radius, left);
        }

        // From the chin up both sides at once, meeting over the forehead.
        private void DrawRim(float radius)
        {
            int count = Mathf.Max(2, Mathf.CeilToInt(Points * closed) + 1);
            rim.positionCount = count;
            float half = 180f * closed;
            for (int i = 0; i < count; i++) rim.SetPosition(i, At(180f - half + 2f * half * i / (count - 1), radius));
            var colour = settings.rimColour;
            colour.a *= fade;
            rim.startColor = rim.endColor = colour;
        }

        private void DrawCrack(float radius, float left)
        {
            var from = At(CrackAt, radius);
            var inward = -from.normalized;
            var side = new Vector3(-inward.y, inward.x, 0f);
            float length = radius * settings.crackLength;
            crack.positionCount = Zigzag.Length;
            for (int i = 0; i < Zigzag.Length; i++) crack.SetPosition(i, from + (inward * Zigzag[i].x + side * Zigzag[i].y) * length);
            var colour = settings.crackColour;
            colour.a *= left;
            crack.startColor = crack.endColor = colour;
        }

        // On the rim, this many degrees clockwise from straight up.
        private static Vector3 At(float degrees, float radius)
        {
            float a = degrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0f) * radius;
        }
    }
}
