using UnityEngine;

namespace Game
{
    /// <summary>
    /// A flinch of the player's view (user, 2026-12-10: "make getting punch by snowman flinch Player's view a bit"). The
    /// view snaps a few degrees away from a blow (the head knocked back along it, and turned with it for a hook) and a few
    /// cm along it in 0.06 s, then eases back in 0.3 s.
    /// Looks only. It's laid on the camera just before each frame is drawn (after the headset's own pose) and taken off
    /// again before the next frame's scripts run (or the headset's next pose replaces it), so aiming, hits and the rig
    /// never see it. The rig's own shake (ViewShake, the camera offset's punch) works on top. It runs on real time: a
    /// notice that pauses the game doesn't freeze the view tilted. Enabled = false turns it off.
    /// Used by: the Boxing Snowman / Pumpkin Man's landed punches (Pumpkin Boxer, Player Flinch), the snowman bridge's
    /// rocket punch (Daruma Stage).
    /// </summary>
    [DefaultExecutionOrder(-32000)] // its Update takes the flinch off before anything else reads the camera
    public class ViewFlinch : MonoBehaviour
    {
        /// <summary>Off: Hit does nothing.</summary>
        public static bool Enabled = true;

        private const float OutSeconds = 0.06f;
        private const float BackSeconds = 0.3f;
        // It starts this far in, so the very next frame (drawn the same game frame as the hit) already shows it.
        private const float FirstStep = 0.015f;

        private static ViewFlinch runner;
        private static Transform cam;
        private static float since = -1f; // real time it started; under 0: none going
        private static Vector3 axis;       // world: the tilt's axis
        private static float tilt, turn;   // degrees
        private static Vector3 knock;      // world metres
        private static bool hooked;
        // What it laid on the camera last (to take it off): the camera's local pose before, and the one it gave it.
        private static bool laid;
        private static Vector3 prePos, laidPos;
        private static Quaternion preRot, laidRot;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Unhook();
            runner = null;
            cam = null;
            since = -1f;
            laid = false;
            Enabled = true;
        }

        /// <summary>
        /// A blow at the head, going along 'direction' (world): the view tilts 'tiltDegrees' away along it, turns up to
        /// 'turnDegrees' the way it goes across the face (a hook), and is knocked 'metres' along it. A new one replaces
        /// the one going.
        /// </summary>
        public static void Hit(Vector3 direction, float tiltDegrees, float turnDegrees, float metres)
        {
            if (!Enabled || !Application.isPlaying) return;
            var c = Camera.main;
            if (c == null) return;
            if (cam != c.transform)
            {
                Lift();
                cam = c.transform;
            }
            var flat = Vector3.ProjectOnPlane(direction, Vector3.up);
            if (flat.sqrMagnitude < 1e-6f) flat = -Vector3.ProjectOnPlane(cam.forward, Vector3.up);
            if (flat.sqrMagnitude < 1e-6f) return;
            flat.Normalize();
            // (Up and across its way: the head tips back along the blow.)
            axis = Vector3.Cross(Vector3.up, flat);
            tilt = tiltDegrees;
            turn = turnDegrees * Vector3.Dot(flat, Vector3.ProjectOnPlane(cam.right, Vector3.up).normalized);
            knock = flat * metres;
            since = Time.unscaledTime - FirstStep;
            if (runner == null)
            {
                var go = new GameObject("View Flinch") { hideFlags = HideFlags.HideAndDontSave };
                DontDestroyOnLoad(go);
                runner = go.AddComponent<ViewFlinch>();
            }
            runner.enabled = true;
            if (!hooked)
            {
                Application.onBeforeRender += OnBeforeRender;
                hooked = true;
            }
        }

        // 0..1: out quickly, back slowly.
        private static float Amount()
        {
            if (since < 0f) return 0f;
            float t = Time.unscaledTime - since;
            if (t < OutSeconds) return Smooth(t / OutSeconds);
            t -= OutSeconds;
            return t < BackSeconds ? 1f - Smooth(t / BackSeconds) : 0f;
        }

        private static float Smooth(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3f - 2f * x);
        }

        // Last frame's flinch off the camera, unless the headset (or the PC look) has set it since: then it's gone already.
        private static void Lift()
        {
            if (laid && cam != null && cam.localPosition == laidPos && cam.localRotation == laidRot)
                cam.SetLocalPositionAndRotation(prePos, preRot);
            laid = false;
        }

        private static void OnBeforeRender()
        {
            Lift();
            if (cam == null || since < 0f || Time.unscaledTime - since >= OutSeconds + BackSeconds)
            {
                since = -1f;
                Unhook();
                return;
            }
            float k = Amount();
            if (k <= 0f) return;
            prePos = cam.localPosition;
            preRot = cam.localRotation;
            var by = Quaternion.AngleAxis(tilt * k, axis) * Quaternion.AngleAxis(turn * k, Vector3.up);
            cam.SetPositionAndRotation(cam.position + knock * k, by * cam.rotation);
            laidPos = cam.localPosition;
            laidRot = cam.localRotation;
            laid = true;
        }

        private static void Unhook()
        {
            if (!hooked) return;
            Application.onBeforeRender -= OnBeforeRender;
            hooked = false;
            if (runner != null) runner.enabled = laid;
        }

        // First thing each frame: off again, so the game never reads the flinched camera.
        private void Update()
        {
            Lift();
            if (!hooked) enabled = false;
        }

        private void OnDestroy()
        {
            Lift();
            Unhook();
            if (runner == this) runner = null;
        }
    }
}
