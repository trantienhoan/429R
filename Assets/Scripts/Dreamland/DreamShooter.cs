using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

namespace Game.Dreamland
{
    /// <summary>
    /// The toy shooter: hold it, pull the trigger, a soft candy ball pops out. The shots are looks with a ray in front, no bodies:
    /// they push loose toys a little, break bottles, and do nothing at all to the player, friends or anything of the campaign.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DreamToy))]
    public class DreamShooter : MonoBehaviour
    {
        public Transform muzzle;
        [Tooltip("The shot's look; its colours take turns.")]
        public Mesh shotMesh;
        public Material[] shotMaterials = System.Array.Empty<Material>();
        [Min(0.005f)] public float shotSize = 0.05f;
        [Min(1f)] public float speed = 15f;
        [Range(0f, 9.8f)] public float drop = 0.6f;
        [Min(0.05f)] public float every = 0.16f;
        [Min(0.2f)] public float lives = 1.6f;
        [Min(0f)] public float push = 1.6f;
        [Tooltip("What moves back at a shot.")]
        public Transform kicks;
        public AudioClip[] shotSounds = System.Array.Empty<AudioClip>();
        public AudioClip[] hitSounds = System.Array.Empty<AudioClip>();

        public int Shots { get; private set; }

        private const int Most = 14;
        private static readonly int Layers = ~((1 << 2) | (1 << 3) | (1 << 5) | (1 << 29) | (1 << 30) | (1 << 31));
        private readonly Transform[] shot = new Transform[Most];
        private readonly Vector3[] velocity = new Vector3[Most];
        private readonly float[] until = new float[Most];
        private DreamToy toy;
        private bool pulled;
        private float nextShot, kick;
        private Vector3 rest;

        private void Awake()
        {
            toy = GetComponent<DreamToy>();
            toy.Grab.activated.AddListener(OnPull);
            toy.Grab.deactivated.AddListener(OnFree);
            if (kicks != null) rest = kicks.localPosition;
            for (int i = 0; i < Most; i++)
            {
                var go = new GameObject("Toy Shot");
                go.transform.SetParent(transform.parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = shotMesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = shotMaterials.Length > 0 ? shotMaterials[i % shotMaterials.Length] : null;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                go.transform.localScale = Vector3.one * shotSize;
                go.SetActive(false);
                shot[i] = go.transform;
            }
        }

        private void OnDestroy()
        {
            toy.Grab.activated.RemoveListener(OnPull);
            toy.Grab.deactivated.RemoveListener(OnFree);
        }

        private void OnPull(ActivateEventArgs args) => pulled = true;
        private void OnFree(DeactivateEventArgs args) => pulled = false;

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (!toy.IsHeld) pulled = false;
            if (pulled && Time.time >= nextShot) Shoot();
            if (kicks != null && kick > 0f)
            {
                kick = Mathf.MoveTowards(kick, 0f, dt * 8f);
                kicks.localPosition = rest - Vector3.forward * (0.025f * kick);
            }
            for (int i = 0; i < Most; i++)
            {
                if (!shot[i].gameObject.activeSelf) continue;
                velocity[i].y -= drop * dt;
                var step = velocity[i] * dt;
                if (Time.time > until[i]) { shot[i].gameObject.SetActive(false); continue; }
                if (Physics.SphereCast(shot[i].position, shotSize * 0.5f, step.normalized, out var hit, step.magnitude, Layers, QueryTriggerInteraction.Ignore) && hit.rigidbody != toy.Body)
                {
                    shot[i].gameObject.SetActive(false);
                    Hit(hit, velocity[i]);
                    continue;
                }
                shot[i].position += step;
            }
        }

        public void Shoot()
        {
            nextShot = Time.time + every;
            Shots++;
            kick = 1f;
            int i = Shots % Most;
            shot[i].position = muzzle.position;
            velocity[i] = muzzle.forward * speed;
            until[i] = Time.time + lives;
            shot[i].gameObject.SetActive(true);
            DreamSound.Play(shotSounds, muzzle.position, 0.45f, new Vector2(1.05f, 1.3f));
        }

        private void Hit(RaycastHit hit, Vector3 v)
        {
            DreamSound.Play(hitSounds, hit.point, 0.25f, new Vector2(1.2f, 1.5f));
            if (hit.rigidbody == null || !hit.rigidbody.TryGetComponent<DreamToy>(out var t) || t.IsHeld) return;
            if (t.TryGetComponent<DreamBreakable>(out var b)) b.Hit(v);
            if (!t.IsStill) t.Body.AddForceAtPosition(v.normalized * push * Mathf.Min(1f, t.Body.mass * 2f), hit.point, ForceMode.Impulse);
        }
    }
}
