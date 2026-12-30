using Game.Combat;
using UnityEngine;

namespace Game.Rooms
{
    /// <summary>
    /// A cup thrown or dropped hard enough breaks at once, by the same break as after enough blows (its Health FSM). Only with
    /// Cup And Candles > Cup Breaks on. Goes on the cup's root, next to its Enemy Hit Damage.
    /// </summary>
    [DisallowMultipleComponent]
    public class CupBreak : MonoBehaviour
    {
        // Right after it appears it may still drop onto its table.
        private const float Settle = 0.6f;
        private EnemyHitDamage hit;
        private UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable grab;
        private Rigidbody body;
        private Vector3 way;
        private float since;
        private bool broken;

        private void Awake()
        {
            hit = GetComponent<EnemyHitDamage>();
            body = GetComponent<Rigidbody>();
            grab = GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
        }

        private void OnEnable()
        {
            since = Time.time;
            broken = false;
        }

        // How it flew before this step's collisions: what the collision itself says can already be slowed down.
        private void FixedUpdate() { if (body != null) way = body.linearVelocity; }

        private void OnCollisionEnter(Collision c)
        {
            if (broken || hit == null || !CupAndCandles.CupsBreak || Time.time < since + Settle || (grab != null && grab.isSelected) || c.contactCount == 0) return;
            // Only the speed straight into it: sliding along something doesn't break it.
            var into = c.GetContact(0).normal;
            var flew = c.rigidbody != null ? way - c.rigidbody.linearVelocity : way;
            if (Mathf.Max(Mathf.Abs(Vector3.Dot(c.relativeVelocity, into)), -Vector3.Dot(flew, into)) < CupAndCandles.I.cupBreakSpeed) return;
            broken = hit.Crush();
        }
    }
}
