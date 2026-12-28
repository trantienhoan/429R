using System;
using Game.Combat;
using UnityEngine;

namespace Balls
{
    /// <summary>
    /// A soft thing in Ball Valley's crash lane (plan/game/429-Gate2-Pressure-and-Gate3-Smash.md, 2026-12-28): a stack of gifts, a
    /// barrel, a piece of fence, a giant snowman. It never stops the player: its collider is only there for slow balls, fists and
    /// what he holds. Smash Lane breaks it, just before a fast ball would hit it, so the ball rolls on.
    /// </summary>
    [DisallowMultipleComponent]
    public class SmashProp : MonoBehaviour
    {
        public enum Kind { Gifts, Barrel, Fence, Snowman }
        public enum Bits { Wood, Paper, Snow }

        public Kind kind;
        [Tooltip("Its size on the ground (metres); a fence is also this long to each side, along its X.")]
        [Min(0.02f)] public float radius = 0.45f;
        [Min(0f)] public float half;
        [Min(0.2f)] public float high = 1f;
        [Tooltip("What flies about when it breaks, and how many.")]
        public Bits bits = Bits.Wood;
        [Range(0, 16)] public int pieces = 7;
        [Tooltip("A ball that goes through it keeps this share of its speed.")]
        [Range(0.3f, 1f)] public float keeps = 0.94f;
        [Tooltip("What's hidden when it breaks (it pops up again on this).")]
        public Transform look;
        [Tooltip("Parts of it that fly off whole (a hat, a nose).")]
        public MeshRenderer[] loose = Array.Empty<MeshRenderer>();
        public AudioClip[] sounds = Array.Empty<AudioClip>();
        [Range(0f, 1f)] public float volume = 0.6f;

        [NonSerialized] public bool Down, Counted;
        [NonSerialized] public float DownAt;
        [NonSerialized] public Collider Solid;
        [NonSerialized] public PropJiggle Jiggle;
        [NonSerialized] public SmashLane Lane;

        /// <summary>From this point to its edge, on the ground (below 0: inside it), and the way to its nearest spot.</summary>
        public float Gap(Vector3 from, out Vector3 way)
        {
            var to = BallValleyStage.Flat(transform.position - from);
            if (half > 0f)
            {
                var along = BallValleyStage.Flat(transform.right).normalized;
                to += along * Mathf.Clamp(-Vector3.Dot(to, along), -half, half);
            }
            float far = to.magnitude;
            way = far > 0.001f ? to / far : Vector3.zero;
            return far - radius;
        }

        // What the player swings or threw. (The fists come through Fist.Landed, the balls through Smash Lane.)
        private void OnCollisionEnter(Collision hit)
        {
            if (Down || Lane == null || hit.rigidbody == null || hit.relativeVelocity.sqrMagnitude < 2f || Fist.IsFistBall(hit.rigidbody)) return;
            if (HeldThings.ByPlayer(hit)) Lane.Smash(this, -hit.relativeVelocity, SmashLane.By.Fist);
        }
    }
}
