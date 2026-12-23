using UnityEngine;

namespace Game.Dreamland
{
    /// <summary>
    /// The sky over the island: sunset, moonlight, gentle snow, starry night. The dial by the gramophone clicks to the next one
    /// (it turns and shows the sky's colour); the light, haze, sky, clouds and snow go over softly. Dream Look puts the rooftop's
    /// own back after the visit. The last choice stays for this play session.
    /// </summary>
    [DisallowMultipleComponent]
    public class DreamWeather : MonoBehaviour
    {
        public DreamSky[] skies = System.Array.Empty<DreamSky>();
        [Tooltip("The sky a first visit starts with.")]
        [Min(0)] public int first = 1;
        [Min(0.1f)] public float changeSeconds = 3f;
        [Header("The dial")]
        public DreamTouch dial;
        [Tooltip("Turns to the sky's mark.")]
        public Transform needle;
        [Tooltip("Degrees between two marks.")]
        public float stepDegrees = 60f;
        public float firstDegrees = -90f;
        [Header("What it colours")]
        public Light moon;
        public Renderer[] clouds = System.Array.Empty<Renderer>();
        [Tooltip("A few flakes round the player; on only in a sky with snow.")]
        public ParticleSystem snow;
        [Min(0f)] public float snowOver = 4.5f;

        private static readonly int LowId = Shader.PropertyToID("_Low"), HighId = Shader.PropertyToID("_High");
        private static int chosen = -1;

        private DreamIsland island;
        private Material sky, from;
        private MaterialPropertyBlock block;
        private DreamSky was;
        private float t = 1f, turned;
        private bool begun;

        public int Now { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => chosen = -1;

        private void Awake()
        {
            island = GetComponentInParent<DreamIsland>();
            block = new MaterialPropertyBlock();
            if (dial != null) dial.Touched += OnDial;
        }

        private void Start()
        {
            if (skies.Length == 0) return;
            Now = Mathf.Clamp(chosen >= 0 ? chosen : first, 0, skies.Length - 1);
            sky = new Material(skies[Now].skybox) { hideFlags = HideFlags.HideAndDontSave };
            from = new Material(sky) { hideFlags = HideFlags.HideAndDontSave };
            was = skies[Now];
            begun = true;
            Snow();
            Apply(1f);
            turned = Angle(Now);
            if (needle != null) needle.localEulerAngles = new Vector3(0f, 0f, -turned);
        }

        private void OnDestroy()
        {
            if (dial != null) dial.Touched -= OnDial;
            if (sky != null) Destroy(sky);
            if (from != null) Destroy(from);
        }

        private void OnDial(DreamTouch _) => Set((Now + 1) % Mathf.Max(1, skies.Length));

        private float Angle(int i) => firstDegrees + i * stepDegrees;

        public void Set(int index)
        {
            if (!begun || index < 0 || index >= skies.Length || index == Now) return;
            // From what's shown now, also halfway a change.
            was = Shown();
            from.CopyPropertiesFromMaterial(sky);
            Now = index;
            chosen = index;
            t = 0f;
            Snow();
        }

        private void Snow()
        {
            if (snow == null) return;
            if (skies[Now].snow) snow.Play();
            else snow.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        private DreamSky Shown()
        {
            float k = Mathf.SmoothStep(0f, 1f, t);
            var to = skies[Now];
            return new DreamSky
            {
                ambient = Color.Lerp(was.ambient, to.ambient, k), fog = Color.Lerp(was.fog, to.fog, k),
                fogFrom = Mathf.Lerp(was.fogFrom, to.fogFrom, k), fogTo = Mathf.Lerp(was.fogTo, to.fogTo, k),
                moon = Color.Lerp(was.moon, to.moon, k), moonPower = Mathf.Lerp(was.moonPower, to.moonPower, k),
                cloudLow = Color.Lerp(was.cloudLow, to.cloudLow, k), cloudHigh = Color.Lerp(was.cloudHigh, to.cloudHigh, k),
            };
        }

        private void Update()
        {
            if (!begun) return;
            var head = DreamHands.Head;
            if (snow != null && head != null) snow.transform.position = head.position + Vector3.up * snowOver;
            float want = Angle(Now);
            if (needle != null && !Mathf.Approximately(turned, want))
            {
                turned = Mathf.MoveTowards(turned, want, 420f * Time.deltaTime);
                needle.localEulerAngles = new Vector3(0f, 0f, -turned);
            }
            if (t >= 1f) return;
            t = Mathf.Min(1f, t + Time.deltaTime / changeSeconds);
            Apply(Mathf.SmoothStep(0f, 1f, t));
        }

        private void Apply(float k)
        {
            var to = skies[Now];
            sky.Lerp(from, to.skybox, k);
            if (island != null && island.Session != null)
                island.Session.Look.Show(Color.Lerp(was.fog, to.fog, k), Mathf.Lerp(was.fogFrom, to.fogFrom, k), Mathf.Lerp(was.fogTo, to.fogTo, k),
                    Color.Lerp(was.ambient, to.ambient, k), sky);
            if (moon != null)
            {
                moon.color = Color.Lerp(was.moon, to.moon, k);
                moon.intensity = Mathf.Lerp(was.moonPower, to.moonPower, k);
            }
            block.SetColor(LowId, Color.Lerp(was.cloudLow, to.cloudLow, k));
            block.SetColor(HighId, Color.Lerp(was.cloudHigh, to.cloudHigh, k));
            foreach (var c in clouds)
                if (c != null) c.SetPropertyBlock(block);
        }
    }
}
