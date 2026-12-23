using UnityEngine;

namespace Game.Dreamland
{
    /// <summary>The recall bell: rung, every friend stops what it's doing and goes back to its rest spot.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DreamTouch))]
    public class DreamBell : MonoBehaviour
    {
        [Tooltip("It swings from here.")]
        public Transform swings;
        [Tooltip("Rings only: a bell of its own station (the race).")]
        public bool onlyRings;

        public int Rings { get; private set; }

        private float swing = 100f;

        private void Awake() => GetComponent<DreamTouch>().Touched += _ => Ring();

        public void Ring()
        {
            Rings++;
            swing = 0f;
            if (onlyRings) return;
            var all = DreamFriend.All;
            for (int i = 0; i < all.Count; i++) all[i].Recall();
        }

        private void Update()
        {
            if (swings == null || swing > 3f) return;
            swing += Time.deltaTime;
            swings.localRotation = Quaternion.Euler(28f * Mathf.Sin(swing * 9f) * Mathf.Exp(-swing * 1.8f), 0f, 0f);
        }
    }
}
