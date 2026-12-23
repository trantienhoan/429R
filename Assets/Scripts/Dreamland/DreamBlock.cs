using UnityEngine;

namespace Game.Dreamland
{
    /// <summary>A round thing on the island that friends walk round and never stand in (the tree, the fire, a way out).</summary>
    [DisallowMultipleComponent]
    public class DreamBlock : MonoBehaviour
    {
        [Min(0.05f)] public float radius = 0.5f;

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.6f, 0.2f, 0.8f);
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
