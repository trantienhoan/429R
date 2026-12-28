using System;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// An errand of the rooftop's garden (Garden Surprises, 2026-12-28): a bee that steals a fruit, a spider that webs a
    /// branch. While it's on one, its errand moves it instead of its own mind; its health, its hits, its sounds and its death
    /// stay the ordinary ones. The Knight's hit ends a walker's errand (it's an ordinary bug again); a flier goes on, and
    /// its errand sees that it was hit. Without an errand nothing here runs.
    /// </summary>
    public partial class SpiderBrain
    {
        // Set round the Instantiate only: this one is never the rare white bug (its Awake asks).
        private static bool makingErrand;

        private Action errand;
        private bool errandHit;

        public bool OnErrand => errand != null && state != State.Dead;
        /// <summary>The Knight has hit it since it set off.</summary>
        public bool ErrandHit => errandHit;
        public bool IsDead => state == State.Dead;
        /// <summary>Its middle in the air: where it stands, and how high it flies over that.</summary>
        public Vector3 InTheAir => transform.position + Vector3.up * flyLift;

        /// <summary>Makes one that's on an errand from its first moment (null: the prefab has no Spider Brain).</summary>
        public static SpiderBrain MakeForErrand(GameObject prefab, Vector3 at, Quaternion facing, Transform parent, Action errand)
        {
            if (prefab == null || errand == null) return null;
            GameObject made;
            makingErrand = true;
            ForceNextSizeRoll = 1.15f;
            try { made = Instantiate(prefab, at, facing, parent); }
            finally
            {
                makingErrand = false;
                ForceNextSizeRoll = null;
            }
            if (!made.TryGetComponent(out SpiderBrain brain)) { Destroy(made); return null; }
            made.transform.rotation = facing;
            // (Never merges, joins a group or turns rare; and it's there at once, not growing for seconds.)
            brain.calledMinion = true;
            brain.growSeconds = 0f;
            made.transform.localScale = brain.fullScale;
            brain.SetOff(errand);
            return brain;
        }

        /// <summary>Sends it on an errand: this runs every frame it's free to move. False: not one for it.</summary>
        public bool SetOff(Action what)
        {
            if (what == null || errand != null || state == State.Dead || kindName == SizeClass.Boss || anomaly || rare || rarePending || merged || chaos || gang != null || roach != null) return false;
            errand = what;
            errandHit = false;
            return true;
        }

        /// <summary>The errand is over: it's an ordinary bug again.</summary>
        public void EndErrand()
        {
            if (errand == null) return;
            errand = null;
            StopShooting();
            if (flies || !agent.isOnNavMesh) return;
            agent.isStopped = false;
        }

        // Every frame, after its death and a knock-back were looked at. True: nothing else of it runs.
        private bool RunErrand()
        {
            // A walker climbs out first; a flier is in the air from the start.
            if (state == State.Appear && !flies) return false;
            if (state != State.Idle) Enter(State.Idle, 1f);
            errand();
            return errand != null;
        }

        // The Knight's hit. True: that's all there is to it.
        private bool HitOnErrand(Game.Combat.EnemyHitDamage by)
        {
            // (A fruit that falls on it, a knock by another bug: nothing.)
            if (!by.LastHitByPlayer) return true;
            errandHit = true;
            if (flies)
            {
                Play(HitLook, true);
                return true;
            }
            EndErrand();
            return false;
        }

        /// <summary>A flier: to this place in the air, looking along Way. (Its NavMesh agent waits where it came from.)</summary>
        public void ErrandFly(Vector3 to, Vector3 way)
        {
            agent.updatePosition = false;
            Stop();
            var foot = transform.position;
            transform.position = new Vector3(to.x, foot.y, to.z);
            flyLift = Mathf.Max(0f, to.y - foot.y);
            way.y = 0f;
            if (way.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(way), 420f * Time.deltaTime);
        }

        /// <summary>A walker: runs there. True once it's this near, or there's no way on.</summary>
        public bool ErrandRun(Vector3 to, float near)
        {
            var left = to - transform.position;
            left.y = 0f;
            if (left.magnitude <= near) return true;
            GoTo(to, RunSpeed, true);
            Play(RunLook);
            SetLegs();
            return !agent.pathPending && agent.pathStatus == UnityEngine.AI.NavMeshPathStatus.PathInvalid;
        }

        /// <summary>A walker: stands and turns to this.</summary>
        public void ErrandFace(Vector3 point)
        {
            Stop();
            Face(point);
        }

        /// <summary>It rears and makes a web between its legs, Times as big as its own; seconds till it lets go (0: it can't).</summary>
        public float ErrandMakeWeb(float times)
        {
            Stop();
            if (webBall == null || !HasAnimationQuiet(webAnimation)) return 0f;
            Play(webAnimation, true);
            StartMakingWeb(times);
            return heldWeb != null ? webReleaseTime : 0f;
        }

        /// <summary>The web it made, out of its legs at full size (null: none).</summary>
        public GameObject ErrandThrowWeb()
        {
            if (heldWeb == null) return null;
            var ball = heldWeb;
            heldWeb = null;
            ball.transform.localScale = heldWebScale;
            if (webSound != null) PlayOne(webSound);
            return ball;
        }

        public void ErrandLook(string animation, bool restart = false) => Play(animation, restart);

        /// <summary>Its own sound for having seen something.</summary>
        public void ErrandVoice() => PlayOne(noticeSounds, true);
    }
}
