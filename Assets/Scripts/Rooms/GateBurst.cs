using UnityEngine;

namespace Game.Rooms
{
    /// <summary>
    /// The metal part of a rooftop gate breaking (user, 2026-12-25: "when minions show up, just break the metal part for they to
    /// get in"): its pieces are knocked into the rooftop, as if the minions outside had rammed it. On the prefab
    /// Rooftop_Gate_Metal_Drop; the pieces then fall and shrink away with their own FSMs.
    /// </summary>
    [DisallowMultipleComponent]
    public class GateBurst : MonoBehaviour
    {
        [Tooltip("How fast the pieces fly into the rooftop (m/s): the least and the most.")]
        [SerializeField] private Vector2 push = new(1.4f, 2.8f);
        [Tooltip("How fast they hop up at first (m/s).")]
        [SerializeField] private Vector2 hop = new(0.4f, 1.6f);
        [Tooltip("How fast they tumble (degrees a second, at most).")]
        [SerializeField] private float tumble = 200f;

        private void Start()
        {
            // The gate's own axes: its back (-z) looks to the rooftop's middle.
            var inward = -transform.forward;
            foreach (var body in GetComponentsInChildren<Rigidbody>())
            {
                // (The pieces lie into each other at first: let them part gently, not shoot off.)
                body.maxDepenetrationVelocity = 0.8f;
                var aside = transform.right * (Vector3.Dot(body.position - transform.position, transform.right) * 0.5f);
                body.linearVelocity = inward * Random.Range(push.x, push.y) + aside + Vector3.up * Random.Range(hop.x, hop.y);
                body.angularVelocity = Random.insideUnitSphere * (tumble * Mathf.Deg2Rad);
            }
        }
    }
}
