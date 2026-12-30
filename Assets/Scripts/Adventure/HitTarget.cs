using System;
using System.Collections.Generic;
using Game.Combat;
using UnityEngine;

namespace Game.Adventure
{
    /// <summary>
    /// Something of an encounter the player can hit that isn't an enemy or furniture (a pop-up head, a decoy, a pillow's target,
    /// a fortress' support): it only tells its encounter about the player's own hits. A punch or a flying fist (Fist Landed), a
    /// thing they hold or just threw, a shot (Held Things), a blast of theirs. One stroke counts once.
    /// </summary>
    [DisallowMultipleComponent]
    public class HitTarget : MonoBehaviour
    {
        public struct Hit
        {
            public Vector3 at;
            public float speed;
            // 1, or 2 for a hard punch, a weapon or a blast.
            public int worth;
            // The fist that did it (null: a weapon, a throw, a blast).
            public Fist fist;
            // What was thrown or swung at it (null: a fist, a blast).
            public GameObject thing;
            public Vector3 way;
        }

        /// <summary>Every one that can be hit now (the play-through bot asks too).</summary>
        public static readonly List<HitTarget> All = new();

        private const float HardPunch = 5f, LeastWeapon = 1.6f, Gap = 0.12f;

        /// <summary>The player hit it.</summary>
        public Action<Hit> Taken;

        private Collider[] own;
        private readonly HashSet<int> strokes = new();
        private float last = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => All.Clear();

        public Vector3 Middle => own != null && own.Length > 0 && own[0] != null ? own[0].bounds.center : transform.position;

        /// <summary>Puts one on a thing: a kinematic body, and a ball or box round it if it has no collider.</summary>
        public static HitTarget Make(GameObject on, Action<Hit> taken, float ball = 0f, Vector3? middle = null)
        {
            if (ball > 0f)
            {
                var round = on.AddComponent<SphereCollider>();
                float scale = Mathf.Max(0.01f, Mathf.Abs(on.transform.lossyScale.x));
                round.radius = ball / scale;
                if (middle.HasValue) round.center = middle.Value / scale;
            }
            if (!on.TryGetComponent(out Rigidbody body)) body = on.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            var target = on.AddComponent<HitTarget>();
            target.Taken = taken;
            target.own = on.GetComponentsInChildren<Collider>();
            return target;
        }

        private void OnEnable()
        {
            All.Add(this);
            Fist.Landed += OnLanded;
            Game.Weapons.Blast.Went += OnBlast;
        }

        private void OnDisable()
        {
            All.Remove(this);
            Fist.Landed -= OnLanded;
            Game.Weapons.Blast.Went -= OnBlast;
        }

        private bool Mine(Collider c)
        {
            if (own == null) return false;
            foreach (var x in own) if (x == c) return c != null;
            return false;
        }

        private void OnLanded(Fist.PunchLanded p)
        {
            if (!Mine(p.Hit) || (p.Stroke != 0 && !strokes.Add(p.Stroke))) return;
            var from = p.By != null ? p.By.Knuckles : Middle;
            Tell(new Hit { at = from, speed = p.Speed, worth = p.Speed >= HardPunch ? 2 : 1, fist = p.By, way = p.By != null ? p.By.HandVelocity : Vector3.zero });
        }

        // (The fists come through Fist Landed.)
        private void OnCollisionEnter(Collision c)
        {
            if (c.rigidbody == null || Fist.IsFistBall(c.rigidbody) || Fist.IsFlyingFist(c.rigidbody)) return;
            float speed = c.relativeVelocity.magnitude;
            if (speed < LeastWeapon || !HeldThings.ByPlayer(c)) return;
            Tell(new Hit { at = c.contactCount > 0 ? c.GetContact(0).point : Middle, speed = speed, worth = 2, thing = c.rigidbody.gameObject, way = -c.relativeVelocity });
        }

        private void OnBlast(Vector3 at, float radius, bool byPlayer)
        {
            if (!byPlayer || (Middle - at).sqrMagnitude > radius * radius) return;
            Tell(new Hit { at = at, speed = 8f, worth = 2, way = (Middle - at).normalized * 6f });
        }

        /// <summary>A hit (tests and the bot: as if a fist's).</summary>
        public void Tell(Hit hit)
        {
            if (!enabled || Time.time < last + Gap) return;
            last = Time.time;
            Taken?.Invoke(hit);
        }
    }
}
