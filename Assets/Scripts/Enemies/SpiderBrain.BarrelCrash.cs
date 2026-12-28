using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// The spider out of a spider barrel (plan/game/429-Spider-Barrels.md, 2026-12-26): it sits dizzy where the barrel broke,
    /// stars over its head, for a fixed time. Hits hurt it and can kill it, but nothing wakes it sooner. Then it comes for
    /// the player as any normal spider does. It's an extra: it never joins a group, never merges, never turns rare, and the
    /// room doesn't count it (Is From Barrel). Every other spider runs as before: all of this is off for them.
    /// </summary>
    public partial class SpiderBrain
    {
        private const float BarrelWobbleDegrees = 9f, BarrelWobbleSpeed = 5.5f;
        // Its stars ring its back, easy to see from across the room (metres, at size 1).
        private const float BarrelStarsLift = 0.27f, BarrelStarsRadius = 0.14f;

        // Set round the Instantiate only: this one is never the rare white bug (its Awake asks).
        private static bool makingBarrelSpider;
        private static string barrelLook;

        private bool fromBarrel, barrelDizzy;
        private float barrelDizzyUntil, barrelApproachSeconds, barrelHitLookUntil;

        /// <summary>It came out of a spider barrel: an extra the room doesn't count.</summary>
        public bool IsFromBarrel => fromBarrel;

        /// <summary>It still sits dizzy where its barrel broke.</summary>
        public bool IsBarrelDizzy => barrelDizzy;

        /// <summary>When it stops being dizzy (Time.time).</summary>
        public float BarrelDizzyUntil => barrelDizzyUntil;

        /// <summary>It's biting, winding up to, on a face or in a special move.</summary>
        public bool IsStriking => state == State.Prepare || state == State.Attack || state == State.Special || state == State.Cling;

        /// <summary>Whether this enemy came out of a spider barrel (the room's own counts leave it out).</summary>
        public static bool IsBarrelSpider(GameObject enemy) =>
            enemy != null && enemy.TryGetComponent(out SpiderBrain brain) && brain.fromBarrel;

        /// <summary>A bug is biting, winding up or on the player's face this near to them.</summary>
        public static bool AnyStrikingNear(Vector3 player, float within)
        {
            foreach (var bug in spiders)
            {
                if (bug == null || !bug.IsStriking) continue;
                Vector3 to = bug.transform.position - player;
                to.y = 0f;
                if (to.sqrMagnitude < within * within) return true;
            }
            return false;
        }

        /// <summary>Makes the one spider of a broken spider barrel, in this look: dizzy from its first moment on.</summary>
        public static SpiderBrain MakeBarrelSpider(GameObject prefab, string look, Vector3 at, Quaternion facing, Transform parent, float dizzySeconds, float approachSeconds)
        {
            if (prefab == null) return null;
            GameObject made;
            makingBarrelSpider = true;
            barrelLook = look;
            // (At the big end of its random sizes: a small one would be lost among the pieces.)
            ForceNextSizeRoll = Random.Range(1.2f, 1.33f);
            try { made = Instantiate(prefab, at, facing, parent); }
            finally
            {
                makingBarrelSpider = false;
                ForceNextSizeRoll = null;
            }
            if (!made.TryGetComponent(out SpiderBrain brain)) return null;
            // (Its Awake turned it some random way.)
            made.transform.rotation = facing;
            brain.BeginBarrelCrashStun(dizzySeconds, approachSeconds);
            return brain;
        }

        /// <summary>
        /// Dizzy for this many seconds of game time: it stands still, stars over its head, and takes hits; none of them ends it
        /// early. Then it comes for the player, and for Approach Seconds it only closes in (no web). Straight after
        /// Instantiate, before its Start.
        /// </summary>
        public void BeginBarrelCrashStun(float seconds, float approachSeconds)
        {
            if (seconds <= 0f || state == State.Dead) return;
            fromBarrel = true;
            // (Never merges, joins a group or turns rare.)
            calledMinion = true;
            barrelDizzy = true;
            barrelDizzyUntil = Time.time + seconds;
            barrelApproachSeconds = approachSeconds;
            if (hasStarted) SitDizzy();
        }

        // In Start (instead of climbing out), or at once if it had started.
        private void SitDizzy()
        {
            noticed = false;
            noticeOnSpawn = false;
            holdUntil = 0f;
            GiveUpTurn();
            StopShooting();
            Enter(State.Idle, 1f);
            Stop();
            Play(idleAnimation, true);
            if (TryGetComponent(out Game.Combat.EnemyHitDamage hits)) hits.ShowStunned(barrelDizzyUntil - Time.time, transform, BarrelStarsLift * sizeRollNow, BarrelStarsRadius * sizeRollNow);
        }

        // Every frame while dizzy, after its death and a knock-back were looked at. True: nothing else of it runs.
        private bool StaysDizzy()
        {
            if (!barrelDizzy) return false;
            if (state != State.Idle) Enter(State.Idle, 1f);
            Stop();
            bool frozen = (freezer != null || TryGetComponent(out freezer)) && freezer.FrozenUntil > Time.time;
            if (Time.time < barrelDizzyUntil || frozen)
            {
                if (Time.time >= barrelHitLookUntil) Play(idleAnimation);
                return true;
            }
            EndDizzy();
            nextWeb = Mathf.Max(nextWeb, Time.time + barrelApproachSeconds);
            ComeAtOnce();
            return false;
        }

        // A hit while dizzy: it shows, and that's all.
        private void HitWhileDizzy()
        {
            Play(HitLook, true);
            barrelHitLookUntil = Time.time + flinchSeconds;
        }

        // After the Animator: it sways where it sits.
        private void SwayDizzy()
        {
            if (models == null) return;
            float t = Time.time * BarrelWobbleSpeed;
            models.localRotation = modelsHomeRotation * Quaternion.Euler(Mathf.Sin(t) * BarrelWobbleDegrees, 0f, Mathf.Cos(t * 0.83f) * BarrelWobbleDegrees);
        }

        private void EndDizzy()
        {
            if (!barrelDizzy) return;
            barrelDizzy = false;
            barrelHitLookUntil = 0f;
            Game.VFX.StunStars.Hide(transform);
            if (models != null) models.localRotation = modelsHomeRotation;
        }

        // Switched on again (from a pool): an ordinary spider.
        private void ForgetBarrel()
        {
            if (!fromBarrel) return;
            EndDizzy();
            fromBarrel = false;
            calledMinion = false;
        }
    }
}
