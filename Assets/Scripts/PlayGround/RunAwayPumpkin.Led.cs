using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Game.PlayGround
{
    /// <summary>
    /// Hide and seek (Adventure's Hide And Seek, 2026-12-29): led, it never runs off or laughs by itself; it hops along the way
    /// it's given and says whether it got there. Its breath, its stars, its being held, hit and kept in the room stay its own.
    /// </summary>
    public partial class RunAwayPumpkin
    {
        public enum Way { None, Running, There, Stuck }

        /// <summary>Somebody else decides when and where it runs (Run Along).</summary>
        public bool Led { get; set; }
        public Way LedWay { get; private set; }
        public bool LedRunning => Led && LedWay == Way.Running && mood == Mood.Fleeing && !comingBack;
        /// <summary>On the floor or on something (not in the air).</summary>
        public bool Landed => Grounded();
        /// <summary>What hit it last (a fist, a thing thrown or swung; null: something with no body).</summary>
        public Rigidbody StruckBy { get; private set; }

        private const float There = 0.2f;
        private readonly List<Vector3> way = new();
        private int wayAt;
        private float ledSpeed, ledUp;
        private bool ledSneaks, ledTires;

        /// <summary>
        /// Off it goes along these points (the last one is where it stops), at most this fast. Sneaks: low, quiet hops, looking
        /// where it goes; else it spins as ever. Tires: it costs breath, and it may be caught out of it.
        /// </summary>
        public bool RunAlong(List<Vector3> points, float speed, float up, bool sneaks, bool tires)
        {
            if (!Led || points.Count == 0 || mood is Mood.Waiting or Mood.Held or Mood.Done || (tires && mood == Mood.Tired)) return false;
            if (!tires) staminaLeft = stamina;
            way.Clear();
            way.AddRange(points);
            wayAt = 0;
            ledSpeed = speed;
            ledUp = up;
            ledSneaks = sneaks;
            ledTires = tires;
            LedWay = Way.Running;
            mood = Mood.Fleeing;
            comingBack = false;
            target = way[way.Count - 1];
            hasTarget = true;
            targetBlends = blending = false;
            KeepUpright(true);
            TurnBack();
            revealed = false;
            if (sneaks) showFaceUntil = -1f;
            spinYaw = transform.eulerAngles.y;
            spin = (Random.value < 0.5f ? -1f : 1f) * spinWhileRunning;
            stuck = 0;
            progressFrom = body.position;
            progressAt = Time.time;
            nextHop = Time.time;
            return true;
        }

        public void StopRun(Way how)
        {
            LedWay = how;
            hasTarget = false;
            if (mood == Mood.Fleeing) mood = Mood.Watching;
            if (how == Way.There && !body.isKinematic) body.linearVelocity = new Vector3(0f, Mathf.Min(0f, body.linearVelocity.y), 0f);
        }

        /// <summary>Out of breath now: stars over it, and easy to catch for a few seconds.</summary>
        public void Tire()
        {
            if (mood is Mood.Waiting or Mood.Held or Mood.Done) return;
            staminaLeft = 0f;
            hasTarget = false;
            LedWay = Way.None;
            GetTired();
        }

        /// <summary>All its breath back.</summary>
        public void Rest()
        {
            staminaLeft = stamina;
            if (mood == Mood.Tired) mood = Mood.Watching;
        }

        /// <summary>One of its laughs, now, wherever it is.</summary>
        public bool LaughAloud()
        {
            if (voice == null || laughs.Count == 0) return false;
            LaughOnce();
            return true;
        }

        private void OnItsWay()
        {
            if (LedWay != Way.Running)
            {
                StopRun(LedWay);
                return;
            }
            if (ledTires)
            {
                staminaLeft -= staminaUsePerSecond * Time.deltaTime;
                if (staminaLeft <= 0f)
                {
                    Tire();
                    return;
                }
            }
            float left = Flat(target - body.position).magnitude;
            if (left < There && Grounded()) StopRun(Way.There);
            else if (GettingNowhere() && (left < There * 2f || stuck >= 2)) StopRun(left < There * 2f ? Way.There : Way.Stuck);
        }

        private void LedHop()
        {
            KeepUpright(true);
            while (wayAt < way.Count - 1 && Flat(way[wayAt] - body.position).magnitude < 0.25f) wayAt++;
            var to = Flat(way[wayAt] - body.position);
            float air = 2f * ledUp / Mathf.Max(1f, -Physics.gravity.y);
            // (Never past a corner or the end: a shorter hop.)
            float speed = Mathf.Min(ledSpeed, Mathf.Max(0.4f, to.magnitude / air));
            // Stuck against something: a little to the side.
            if (stuck > 0) to = Quaternion.Euler(0f, Random.Range(-50f, 50f), 0f) * to;
            body.linearVelocity = to.normalized * speed + Vector3.up * ledUp;
            nextHop = Time.time + 0.12f;
            Bounce(ledSneaks ? 0.4f : 1f);
            spin = Mathf.Sign(spin) * spinWhileRunning * Random.Range(0.75f, 1.25f);
        }

        // Sneaking: it looks where it's going.
        private void FaceItsWay()
        {
            var ahead = Flat(body.linearVelocity);
            if (!easing)
            {
                easing = true;
                shownYaw = transform.eulerAngles.y;
            }
            if (ahead.sqrMagnitude > 0.04f) shownYaw = Mathf.MoveTowardsAngle(shownYaw, Quaternion.LookRotation(ahead, Vector3.up).eulerAngles.y, 540f * Time.deltaTime);
            transform.rotation = Quaternion.Euler(0f, shownYaw, 0f);
            if (!body.isKinematic) body.angularVelocity = Vector3.zero;
        }
    }
}
