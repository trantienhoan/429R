using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Whether the giant snowman's ice touches the player this frame (Pumpkin Boss Brain, Ice), on the floor's plane. A front
    /// is followed over the whole frame, so a slow frame can't jump over them, and the marks are drawn from the same numbers.
    /// Only sums, nothing of the game: the Editor's menu checks them.
    /// </summary>
    public static class IceHit
    {
        /// <summary>
        /// A front that ran from FrontWas to FrontNow along a lane, against a player who went from Was to Now. Jumped: they
        /// teleported there; only where they are now counts, against where the front is now.
        /// </summary>
        public static bool Lane(Vector2 from, Vector2 dir, float length, float half, float thick, float frontWas, float frontNow,
            Vector2 was, Vector2 now, bool jumped)
        {
            var side = new Vector2(dir.y, -dir.x);
            float a0 = Vector2.Dot(was - from, dir), a1 = Vector2.Dot(now - from, dir);
            float s0 = Vector2.Dot(was - from, side), s1 = Vector2.Dot(now - from, side);
            if (jumped) { a0 = a1; s0 = s1; frontWas = frontNow; }
            // The part of the frame in which the front is on them (its tip past them by no more than its thickness)...
            float lo = 0f, hi = 1f;
            if (!Within(ref lo, ref hi, frontWas - a0, frontNow - a1, 0f, thick)) return false;
            // ...on the lane's length...
            if (!Within(ref lo, ref hi, a0, a1, 0f, length)) return false;
            // ...and inside its width.
            return Within(ref lo, ref hi, s0, s1, -half, half);
        }

        // Cuts [lo, hi] down to where a value that goes evenly from V0 to V1 is between Least and Most. False: nowhere.
        private static bool Within(ref float lo, ref float hi, float v0, float v1, float least, float most)
        {
            float d = v1 - v0;
            if (Mathf.Abs(d) < 1e-6f) return v0 >= least && v0 <= most && lo <= hi;
            float a = (least - v0) / d, b = (most - v0) / d;
            if (a > b) (a, b) = (b, a);
            lo = Mathf.Max(lo, a);
            hi = Mathf.Min(hi, b);
            return lo <= hi;
        }

        /// <summary>
        /// A ring that grew from RingWas to RingNow. Gaps are Gaps openings of GapDegrees each, evenly round, the first one's
        /// middle at FirstGap degrees.
        /// </summary>
        public static bool Ring(Vector2 middle, float ringWas, float ringNow, float thick, int gaps, float gapDegrees, float firstGap,
            Vector2 was, Vector2 now, bool jumped)
        {
            if (jumped) { was = now; ringWas = ringNow; }
            const int parts = 12;
            float before = 0f;
            for (int i = 0; i <= parts; i++)
            {
                float s = i / (float)parts;
                var at = Vector2.Lerp(was, now, s) - middle;
                float past = Mathf.Lerp(ringWas, ringNow, s) - at.magnitude;
                bool on = past >= 0f && past <= thick;
                // (Fast or a slow frame: it went over them between two of these.)
                if (!on && i > 0 && before < 0f && past > thick) on = true;
                before = past;
                if (on && !Open(Angle(at), gaps, gapDegrees, firstGap)) return true;
            }
            return false;
        }

        /// <summary>Degrees round the middle, as Unity turns things: 0 is forward (+Z), 90 right (+X).</summary>
        public static float Angle(Vector2 at) => Mathf.Atan2(at.x, at.y) * Mathf.Rad2Deg;

        /// <summary>This way out of the ring is a gap. Also what the marks and the teeth are drawn from.</summary>
        public static bool Open(float degrees, int gaps, float gapDegrees, float firstGap) =>
            Mathf.Abs(ToGap(degrees, gaps, firstGap)) <= gapDegrees * 0.5f;

        /// <summary>Degrees from here to the middle of the nearest gap (turning right is more).</summary>
        public static float ToGap(float degrees, int gaps, float firstGap)
        {
            float every = 360f / Mathf.Max(1, gaps);
            return -Mathf.Repeat(degrees - firstGap + every * 0.5f, every) + every * 0.5f;
        }

        /// <summary>A fan in front of a point, out to a front that grows from FrontWas to FrontNow (the breath).</summary>
        public static bool Fan(Vector2 from, Vector2 dir, float halfDegrees, float frontNow, Vector2 now)
        {
            var at = now - from;
            float far = at.magnitude;
            return far <= frontNow && (far < 0.01f || Vector2.Angle(dir, at) <= halfDegrees);
        }

        /// <summary>A ball that rolled from BallWas to BallNow, against a player who went from Was to Now: how near they came.</summary>
        public static float Nearest(Vector2 ballWas, Vector2 ballNow, Vector2 was, Vector2 now, bool jumped)
        {
            if (jumped) { was = now; ballWas = ballNow; }
            var d0 = was - ballWas;
            var move = now - ballNow - d0;
            float k = move.sqrMagnitude > 1e-8f ? Mathf.Clamp01(-Vector2.Dot(d0, move) / move.sqrMagnitude) : 0f;
            return (d0 + move * k).magnitude;
        }
    }
}
