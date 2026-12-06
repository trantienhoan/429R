using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// The fat belly of a bug merge's fat bug (user 2026-12-05: "5~10 spiders can merge into 1 big fat spider"): its belly
    /// bone (Butt on the spider, cockroach and bee) drawn bigger, every frame after the Animator, so it stays fat through
    /// every animation.
    /// </summary>
    public class FatBelly : MonoBehaviour
    {
        [Tooltip("The belly bone's name: Butt on the spider, cockroach and bee.")]
        [SerializeField] private string bone = "Butt";
        [Tooltip("How much bigger the belly is (1 = as it is).")]
        [Min(0.1f)]
        [SerializeField] private float fat = 1.5f;

        private Transform belly;
        private Vector3 restScale, lastSet;

        private void Start()
        {
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (t == transform || t.name != bone) continue;
                belly = t;
                break;
            }
            if (belly == null) enabled = false;
        }

        private void LateUpdate()
        {
            var now = belly.localScale;
            // The Animator set its own size this frame (or this is the first frame): that's the one to fatten.
            if (now != lastSet) restScale = now;
            lastSet = restScale * fat;
            belly.localScale = lastSet;
        }
    }
}
