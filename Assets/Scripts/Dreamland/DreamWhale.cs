using UnityEngine;

namespace Game.Dreamland
{
    /// <summary>
    /// A huge cloud whale asleep, drifting past over the clouds: first after a minute or so, then now and then. A slow tail, soft
    /// breath, sometimes a tiny puff. Nothing more: no camera, no reward, no word.
    /// </summary>
    [DisallowMultipleComponent]
    public class DreamWhale : MonoBehaviour
    {
        [Tooltip("The whale itself (off between two passes). Its forward is +Z.")]
        public Transform whale;
        public Transform tail, fluke, finL, finR;
        [Header("When (seconds)")]
        public Vector2 firstAfter = new(60f, 90f);
        public Vector2 thenAfter = new(140f, 320f);
        [Header("The way (round the island's middle)")]
        [Tooltip("How far off it passes, in metres.")]
        [Min(10f)] public float distance = 46f;
        public float height = 9f;
        [Tooltip("From and to this bearing, in degrees (0 = north, 90 = east).")]
        public float fromBearing = -95f, toBearing = 110f;
        [Min(5f)] public float passSeconds = 75f;
        [Tooltip("It grows out of the haze and back into it at both ends, over this share of the way.")]
        [Range(0.01f, 0.4f)] public float hazeShare = 0.14f;
        [Header("Breath")]
        [Min(1f)] public float breathSeconds = 7f;
        [Range(0f, 0.2f)] public float breath = 0.03f;
        public float tailDegrees = 13f;
        public float finDegrees = 9f;
        public ParticleSystem puff;
        public Vector2 puffEvery = new(14f, 26f);
        public AudioSource hum;

        private float nextPass, at = -1f, nextPuff, humVolume;
        private Vector3 size;
        private bool back;

        public bool Passing => at >= 0f;
        public int Passes { get; private set; }

        private void Awake()
        {
            size = whale.localScale;
            whale.gameObject.SetActive(false);
            nextPass = Time.time + Random.Range(firstAfter.x, firstAfter.y);
            if (hum != null) humVolume = hum.volume;
        }

        /// <summary>It comes now (Tools > 429 Game > Dreamland > Preview Whale).</summary>
        [ContextMenu("Pass now")]
        public void Pass()
        {
            if (!Application.isPlaying || Passing) return;
            at = 0f;
            Passes++;
            back = Passes % 2 == 0;
            whale.gameObject.SetActive(true);
            nextPuff = Time.time + Random.Range(puffEvery.x, puffEvery.y) * 0.5f;
            if (hum != null) hum.Play();
            Pose(0f);
        }

        private void Update()
        {
            if (!Passing)
            {
                if (Time.time >= nextPass) Pass();
                return;
            }
            at += Time.deltaTime / passSeconds;
            if (at >= 1f)
            {
                at = -1f;
                whale.gameObject.SetActive(false);
                if (hum != null) hum.Stop();
                nextPass = Time.time + Random.Range(thenAfter.x, thenAfter.y);
                return;
            }
            Pose(at);
            if (puff == null || Time.time < nextPuff) return;
            nextPuff = Time.time + Random.Range(puffEvery.x, puffEvery.y);
            puff.Emit(9);
        }

        private Vector3 Spot(float bearing)
        {
            float a = bearing * Mathf.Deg2Rad;
            return transform.position + new Vector3(Mathf.Sin(a) * distance, height, Mathf.Cos(a) * distance);
        }

        private void Pose(float t)
        {
            float a = back ? toBearing : fromBearing, b = back ? fromBearing : toBearing;
            float bearing = Mathf.Lerp(a, b, t), wave = Time.time / breathSeconds * Mathf.PI * 2f;
            var p = Spot(bearing) + Vector3.up * (Mathf.Sin(wave * 0.5f) * 0.9f);
            var ahead = Spot(bearing + Mathf.Sign(b - a) * 2f) + Vector3.up * (Mathf.Sin(wave * 0.5f + 0.25f) * 0.9f);
            whale.SetPositionAndRotation(p, Quaternion.LookRotation(ahead - p));
            float haze = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Min(t, 1f - t) / hazeShare));
            float s = Mathf.Sin(wave) * breath;
            whale.localScale = Vector3.Scale(size, new Vector3(1f + s, 1f + s * 1.4f, 1f)) * Mathf.Max(0.001f, haze);
            if (tail != null) tail.localRotation = Quaternion.Euler(Mathf.Sin(wave * 0.75f) * tailDegrees, 0f, 0f);
            if (fluke != null) fluke.localRotation = Quaternion.Euler(Mathf.Sin(wave * 0.75f - 0.9f) * tailDegrees * 1.5f, 0f, 0f);
            if (finL != null) finL.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(wave * 0.5f) * finDegrees);
            if (finR != null) finR.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Sin(wave * 0.5f) * finDegrees);
            if (hum != null) hum.volume = humVolume * haze;
        }
    }
}
