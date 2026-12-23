using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

namespace Game.Dreamland
{
    /// <summary>The old boot: squeaks when it's taken and every time the trigger squeezes it.</summary>
    [RequireComponent(typeof(DreamToy))]
    public class DreamBoot : MonoBehaviour
    {
        public Transform look;
        public AudioClip[] squeaks = System.Array.Empty<AudioClip>();
        [Range(0f, 1f)] public float volume = 0.6f;

        public int Squeaks { get; private set; }

        private DreamToy toy;
        private Vector3 size;
        private float at = -10f;

        private void Start()
        {
            toy = GetComponent<DreamToy>();
            size = look.localScale;
            toy.Grabbed += _ => Squeak();
            toy.Grab.activated.AddListener(OnSqueeze);
        }

        private void OnDestroy()
        {
            if (toy != null && toy.Grab != null) toy.Grab.activated.RemoveListener(OnSqueeze);
        }

        private void OnSqueeze(ActivateEventArgs _) => Squeak();

        public void Squeak()
        {
            Squeaks++;
            at = Time.time;
            DreamSound.Play(squeaks, transform.position, volume, new Vector2(0.9f, 1.25f));
        }

        private void Update()
        {
            float t = (Time.time - at) / 0.35f;
            if (t > 1.2f) return;
            float s = t >= 1f ? 0f : Mathf.Sin(t * Mathf.PI) * 0.28f;
            look.localScale = Vector3.Scale(size, new Vector3(1f + s * 0.6f, 1f - s, 1f + s * 0.6f));
        }
    }
}
