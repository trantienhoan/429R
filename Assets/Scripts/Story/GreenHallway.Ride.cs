using Game.Locomotion;
using UnityEngine;

namespace Game.Story
{
    /// <summary>
    /// The hallway's smoother, faster ride (user 2026-12-25, Cloud Fishing Settings: Smooth Ride; off = Carry, as before).
    /// It eases in from standing still, speeds up along one smooth curve and slows down evenly into the portal. It is the
    /// hallway's one mover: Carry hands over to it, and it moves the player's body the same way (never the camera).
    /// What else is different from the old carry:
    /// - At the portal it lets go: while the next room isn't ready the player may stand and sway there without being tugged
    ///   to its middle (the vignette stays still too). Only someone about to leave the portal's circle past it is eased back
    ///   a little, so nobody is left standing where the portal can't see them.
    /// - It keeps off the edges softly, and leaves a hand alone that reaches for a candy.
    /// - Off it and on again it speeds up from what it was, never with a jerk, and a long frame never makes a big jump.
    /// </summary>
    public partial class GreenHallway
    {
        // Metres: there; how far short of it the ride starts again; past it: eased back from, and to.
        private const float RideThere = 0.01f, RideAgain = 0.35f, RidePast = 0.45f, RideBackTo = 0.3f;
        private const float RideBackSpeed = 0.5f, RideMostAcceleration = 4.5f, RideLongestFrame = 0.05f, RideVignetteOff = 0.3f;
        // The last bit (m) it settles softly instead of stopping dead.
        private const float RideSettle = 0.12f;

        private float rideFor, rideOff, rideSpeed, rideStill;
        private bool rideThere, rideBack;

        /// <summary>The speed (metres a second) after this many seconds on the ride, with this many metres to go.</summary>
        public static float RideSpeed(CloudFishingSettings s, float seconds, float toGo)
        {
            float v = s.startSpeed * Ease(seconds / s.startSeconds) + (s.topSpeed - s.startSpeed) * Ease((seconds - s.startSeconds) / s.rampSeconds);
            float stop = toGo > RideSettle ? Mathf.Sqrt(2f * s.brake * (toGo - RideSettle * 0.5f)) : Mathf.Sqrt(s.brake / RideSettle) * Mathf.Max(0f, toGo);
            return Mathf.Min(v, stop);
        }

        private static float Ease(float k)
        {
            k = Mathf.Clamp01(k);
            return k * k * (3f - 2f * k);
        }

        private void Ride(float dt, CloudFishingSettings s)
        {
            CarryingSpeed = 0f;
            if (dt <= 0f)
            {
                // Paused: nothing moves, nothing is forgotten.
                RideVignette(false);
                return;
            }
            dt = Mathf.Min(dt, RideLongestFrame);
            bool on = false;
            // (The teleport starts at the circle's edge: a ride still going brakes on into its middle, as evenly as before.)
            bool teleporting = GreenPathRun.Current != null && GreenPathRun.Current.Teleporting;
            if (!leaving && Formed && (!teleporting || (rideSpeed > 0f && !rideThere)) && FindBody())
            {
                var head = transform.InverseTransformPoint(origin.Camera.transform.position);
                float feet = transform.InverseTransformPoint(origin.transform.position).y;
                on = Mathf.Abs(head.x) <= width * 0.5f && head.z >= arrowsFrom - 0.4f && head.z <= length + 0.3f && feet > -0.3f && feet < 1.2f;
                if (on) RideOn(head, dt, s);
            }
            if (on) rideOff = 0f;
            else
            {
                rideSpeed = 0f;
                rideOff += dt;
                if (rideOff > carryResetSeconds)
                {
                    rideFor = 0f;
                    rideThere = rideBack = false;
                }
            }
            rideStill = CarryingSpeed > 0.05f ? 0f : rideStill + dt;
            RideVignette(CarryingSpeed > 0.05f || (carrying && on && rideStill < RideVignetteOff));
        }

        private void RideOn(Vector3 head, float dt, CloudFishingSettings s)
        {
            float toGo = RoadEnd - head.z;
            if (!rideThere && toGo <= RideThere) rideThere = true;
            else if (rideThere && toGo > RideAgain)
            {
                rideThere = false;
                rideFor = 0f;
            }
            float ahead = 0f;
            if (!rideThere)
            {
                rideFor += dt;
                float want = RideSpeed(s, rideFor, toGo);
                rideSpeed = Mathf.Min(want, rideSpeed + RideMostAcceleration * dt);
                ahead = Mathf.Min(rideSpeed * dt, Mathf.Max(0f, toGo));
                CarryingSpeed = rideSpeed;
            }
            else
            {
                rideSpeed = 0f;
                if (toGo < -RidePast) rideBack = true;
                else if (toGo > -RideBackTo) rideBack = false;
                if (rideBack) ahead = -Mathf.Min(RideBackSpeed * Ease((-toGo - RideBackTo + 0.05f) / 0.2f) * dt, -toGo - RideBackTo + 0.05f);
            }
            // Off the edges, softly; nearer the middle the nearer the portal is (its circle is 0.65 m). A hand reaching for
            // a candy is only kept from falling off.
            float free = rideThere ? 0.35f : Mathf.Lerp(0.2f, centreFree, Ease(toGo / 6f));
            if (CloudFishing.Offering) free = 0.6f;
            float over = Mathf.Abs(head.x) - free;
            float aside = over > 0f ? Mathf.Sign(head.x) * Mathf.Min(centreSpeed * Ease(over / 0.2f) * dt, over) : 0f;
            var step = transform.forward * ahead - transform.right * aside;
            if (step.sqrMagnitude < 1e-12f) return;
            if (body != null && body.enabled) body.Move(step);
            else origin.transform.position += step;
        }

        private bool FindBody()
        {
            if (origin == null)
            {
                origin = FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>();
                body = origin != null ? origin.GetComponent<CharacterController>() : null;
            }
            return origin != null && origin.Camera != null;
        }

        private void RideVignette(bool want)
        {
            if (want == carrying) return;
            carrying = want;
            if (carrying) ScriptedMoveVignette.Begin(this);
            else ScriptedMoveVignette.End(this);
        }
    }
}
