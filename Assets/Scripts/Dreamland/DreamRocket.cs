using System.Collections.Generic;
using UnityEngine;

namespace Game.Dreamland
{
    /// <summary>
    /// A paper rocket: its tip dipped in a paint pot takes the colour (two at most, a third takes the older one's place), a cap
    /// says what the burst looks like. Only on the stand its fuse can burn. The flight is a drawn path, not physics: nothing is
    /// hit or pushed.
    /// </summary>
    [RequireComponent(typeof(DreamToy))]
    public class DreamRocket : MonoBehaviour
    {
        public static readonly List<DreamRocket> All = new();

        public enum Step { Building, Docked, Fuse, Flying }

        [Header("The parts")]
        [Tooltip("The two bands that take the paints.")]
        public Renderer[] bands = new Renderer[2];
        [Tooltip("Star, ring, pumpkin: shown by the cap that's on.")]
        public GameObject[] caps = new GameObject[3];
        [Tooltip("Where a cap goes and where the paint dips.")]
        public Transform nose;
        [Tooltip("The fuse's end.")]
        public Transform fuse;
        [Tooltip("Shorter as it burns.")]
        public Transform fuseLook;
        [Header("The flight")]
        [Min(0.1f)] public float fuseSeconds = 1.9f;
        [Min(1f)] public float high = 15f;
        [Tooltip("Metres it leans away from the player on the way.")]
        [Min(0f)] public float away = 7f;
        [Min(0.1f)] public float flightSeconds = 1.35f;
        [Min(0f)] public float wobble = 0.35f;
        [Header("Sounds")]
        public AudioClip[] fizz = System.Array.Empty<AudioClip>();
        public AudioClip[] whooshes = System.Array.Empty<AudioClip>();
        [Range(0f, 1f)] public float volume = 0.45f;

        public DreamToy Toy { get; private set; }
        public Step Now { get; private set; }
        public DreamBurstShape Shape { get; private set; }
        public int Paints { get; private set; }
        public bool IsRainbow { get; private set; }
        public Color One => Paints > 0 ? colours[0] : new Color(1f, 0.85f, 0.5f);
        public Color Two => Paints > 1 ? colours[1] : Paints > 0 ? Color.Lerp(colours[0], Color.white, 0.45f) : Color.white;
        public Vector3 Nose => nose.position;
        public bool CanBuild => Now == Step.Building || Now == Step.Docked;

        private readonly Color[] colours = new Color[2];
        private DreamPaintPot dippedIn;
        private Vector3 from, over, fuseSize;
        private float since, nextSpark, seed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => All.Clear();

        private void Awake()
        {
            Toy = GetComponent<DreamToy>();
            fuseSize = fuseLook.localScale;
        }

        // Out of the supply: a plain one again.
        private void OnEnable()
        {
            All.Add(this);
            Now = Step.Building;
            Shape = DreamBurstShape.Round;
            Paints = 0;
            IsRainbow = false;
            dippedIn = null;
            fuseLook.localScale = fuseSize;
            Show();
        }

        private void OnDisable() => All.Remove(this);

        private void Show()
        {
            for (int i = 0; i < caps.Length; i++) if (caps[i] != null) caps[i].SetActive((int)Shape == i + 1);
            for (int i = 0; i < bands.Length; i++) DreamPaint.Tint(bands[i], Paints > i ? colours[i] : Color.white, Paints > i ? 0.3f : 0.05f);
        }

        public void PutCap(DreamBurstShape shape)
        {
            Shape = shape;
            Show();
        }

        public void Dip(Color c, bool rainbow = false)
        {
            IsRainbow = rainbow;
            if (Paints == 2)
            {
                colours[0] = colours[1];
                colours[1] = c;
            }
            else colours[Paints++] = c;
            Show();
        }

        internal void Dock() => Now = Step.Docked;
        internal void Undock() { if (Now == Step.Docked) Now = Step.Building; }

        internal void Light()
        {
            if (Now != Step.Docked) return;
            Now = Step.Fuse;
            since = Time.time;
            Toy.Grab.enabled = false;   // (no hand on a burning one)
            DreamSound.Play(fizz, fuse.position, volume, new Vector2(0.95f, 1.1f));
        }

        private void Update()
        {
            if (IsRainbow) for (int i = 0; i < Paints; i++) DreamPaint.Tint(bands[i], DreamPaint.Rainbow(i * 0.33f), 0.3f);
            switch (Now)
            {
                case Step.Building:
                case Step.Docked:
                    if (!Toy.IsHeld) { dippedIn = null; return; }
                    var pot = DreamPaintPot.Under(nose.position);
                    if (pot != null && pot != dippedIn)
                    {
                        Dip(pot.colour, pot.rainbow);
                        DreamSound.Play(pot.dipSounds, pot.At, 0.5f, new Vector2(0.9f, 1.1f));
                    }
                    dippedIn = pot;
                    return;
                case Step.Fuse:
                    float k = (Time.time - since) / fuseSeconds;
                    fuseLook.localScale = new Vector3(fuseSize.x, fuseSize.y * Mathf.Clamp(1f - k, 0.05f, 1f), fuseSize.z);
                    Sparks(fuse.position, Vector3.up * 0.2f + Random.insideUnitSphere * 0.5f, new Color(1f, 0.8f, 0.45f), 0.028f, 0.3f, 0.03f);
                    if (k < 1f || FaceOver()) return;
                    Go();
                    return;
                case Step.Flying:
                    Fly();
                    return;
            }
        }

        // Somebody leans over it: it waits.
        private bool FaceOver()
        {
            var head = DreamHands.Head;
            return head != null && DreamHands.Flat(head.position, transform.position) < 0.42f;
        }

        private void Go()
        {
            Now = Step.Flying;
            since = Time.time;
            seed = Random.value * 10f;
            from = transform.position;
            var head = DreamHands.Head;
            var out_ = head != null ? from - head.position : transform.forward;
            out_.y = 0f;
            over = out_.normalized * away + Quaternion.Euler(0f, 90f, 0f) * out_.normalized * Random.Range(-2.5f, 2.5f);
            fuseLook.localScale = Vector3.zero;
            DreamSound.Play(whooshes, from, volume, new Vector2(1.05f, 1.2f));
        }

        private Vector3 Path(float k)
        {
            float up = 1f - (1f - k) * (1f - k);
            var p = from + Vector3.up * (high * up) + over * (k * k);
            float w = wobble * Mathf.Sin(k * Mathf.PI);
            return p + new Vector3(Mathf.Sin(k * 13f + seed), 0f, Mathf.Cos(k * 11f + seed)) * w;
        }

        private void Fly()
        {
            float k = (Time.time - since) / flightSeconds;
            if (k >= 1f)
            {
                if (DreamFireworks.Current != null) DreamFireworks.Current.Burst(Path(1f), Shape, One, Two, IsRainbow);
                Toy.Grab.enabled = true;
                Now = Step.Building;
                Toy.GiveBack();
                return;
            }
            var at = Path(k);
            var way = Path(k + 0.02f) - at;
            transform.SetPositionAndRotation(at, Quaternion.FromToRotation(Vector3.up, way));
            Toy.Body.position = at;
            Sparks(fuse.position, -way.normalized * 1.5f + Random.insideUnitSphere * 0.4f, Random.value < 0.5f ? One : new Color(1f, 0.8f, 0.45f), 0.24f, 0.9f, 0.01f);
        }

        private void Sparks(Vector3 at, Vector3 speed, Color c, float size, float life, float every)
        {
            var f = DreamFireworks.Current;
            if (f == null || Time.time < nextSpark) return;
            nextSpark = Time.time + every * (f.Calm ? 2.5f : 1f);
            f.Trail(at, speed, c, size, life);
        }
    }
}
