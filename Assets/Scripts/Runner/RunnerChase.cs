using UnityEngine;

namespace Game.Runner
{
    /// <summary>
    /// How the back road's giant chases by distance (Runner Pacing): where he wants to land, how fast he comes on. No scene
    /// and no clock in it, so the chase test runs the very same numbers.
    /// - He wants to land Follow metres behind a player who runs well. Further off he hurries; closer (after a bump) he only
    ///   drops back slowly, so bumps in a row add up.
    /// - Once he can catch he never comes on slower than Chase Speed. That is capped: it stops growing at the last point.
    /// - While he can't, every landing stays Keep metres off the player, and he hops back if they walk up to him.
    /// </summary>
    public static class RunnerChase
    {
        /// <summary>After a landing: Recover (or a meal), then the two short rests before the next wind-up, in seconds.</summary>
        public const float Rests = 0.09f;
        private const float HurryPerMetre = 0.5f, MostHurry = 4f, MealShare = 0.35f;

        /// <summary>His stop after a landing, evened out: barrels eaten take longer, and the next hops make up for it.</summary>
        public static float Stops(float before, float stop) => Mathf.Lerp(before, stop, MealShare);

        /// <summary>
        /// The speed he wants now, metres a second. Progress: the player's own along the road, smoothed. Stopped: how long he
        /// just stood there.
        /// </summary>
        public static float Speed(in RunnerPacing.Point p, float progress, float gap, float stopped, bool canCatch)
        {
            progress = Mathf.Max(0f, progress);
            // (The player has run on since he landed: that isn't ground he lost.)
            float off = gap - progress * (stopped + Rests) - p.follow;
            float speed = progress + (off > 0f ? Mathf.Min(off * HurryPerMetre, MostHurry) : Mathf.Max(off * HurryPerMetre, -p.fallBack));
            return Mathf.Max(speed, canCatch ? p.chaseSpeed : 0f);
        }

        /// <summary>Seconds in the air for a hop this long.</summary>
        public static float FlightFor(float flight, float length, float longestHop) =>
            flight * (1f + 0.5f * Mathf.Clamp01(length / Mathf.Max(1f, longestHop)));

        /// <summary>A hop as long as the speed asks for in one hop's time, stops and all (a longer hop flies a little longer).</summary>
        public static float HopLength(float speed, float windUp, float flight, float stops, float longestHop)
        {
            float length = speed * (windUp + stops + Rests + flight) / Mathf.Max(0.05f, 1f - speed * flight * 0.5f / Mathf.Max(1f, longestHop));
            return Mathf.Clamp(length, 0f, longestHop);
        }

        /// <summary>
        /// Where the hop ends (all on the floor). Player: now; ahead: where they'll be as he lands. Keep: the closest he may
        /// land to either (0: he can catch, and a hop that reaches them comes down on them).
        /// </summary>
        public static Vector3 Landing(Vector3 from, Vector3 player, Vector3 ahead, float length, float radius, float keep)
        {
            var toward = ahead - from;
            toward.y = 0f;
            float distance = toward.magnitude;
            var way = distance > 0.001f ? toward / distance : Vector3.zero;
            if (keep <= 0f) return distance <= length + radius * 0.5f ? new Vector3(ahead.x, from.y, ahead.z) : from + way * length;
            var to = from + way * Mathf.Min(length, distance);
            to = Off(to, ahead, from, keep);
            return Off(to, player, from, keep);
        }

        // At least Keep from there, on the side he comes from.
        private static Vector3 Off(Vector3 to, Vector3 there, Vector3 from, float keep)
        {
            var d = new Vector2(to.x - there.x, to.z - there.z);
            if (d.sqrMagnitude >= keep * keep) return to;
            var side = new Vector2(from.x - there.x, from.z - there.z);
            if (side.sqrMagnitude < 0.0001f) return to;
            side = side.normalized * keep;
            return new Vector3(there.x + side.x, to.y, there.z + side.y);
        }

        /// <summary>
        /// The same after the landing was moved onto the road: further back along the road (back: a unit vector on the floor,
        /// from the player towards him) until it's Keep off again.
        /// </summary>
        public static Vector3 BackOff(Vector3 to, Vector3 player, Vector3 back, float keep)
        {
            var d = new Vector3(to.x - player.x, 0f, to.z - player.z);
            float c = d.sqrMagnitude - keep * keep;
            if (keep <= 0f || c >= 0f) return to;
            float b = Vector3.Dot(back, d);
            return to + back * (-b + Mathf.Sqrt(b * b - c));
        }
    }
}
