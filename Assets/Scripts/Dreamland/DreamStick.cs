using UnityEngine;

namespace Game.Dreamland
{
    /// <summary>
    /// A marshmallow on a stick: held at the campfire it goes from raw over golden to burnt, and burnt right through it hops away
    /// as a tiny soot creature. Friends and the player can eat it in any state. A fresh one pops up on the stick by itself.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DreamToy), typeof(DreamFood))]
    public class DreamStick : MonoBehaviour
    {
        public enum Roast { Raw, Golden, Burnt, Gone }

        [Tooltip("The marshmallow on the end.")]
        public Renderer marshmallow;
        [Header("Seconds of full heat")]
        [Min(0.1f)] public float goldenAt = 4.5f;
        [Min(0.1f)] public float burntAt = 10f;
        [Min(0.1f)] public float sootAt = 13.5f;
        [Tooltip("A fresh one after this long, in seconds.")]
        [Min(0.1f)] public float freshAfter = 2.5f;
        [Header("Looks")]
        public Color raw = new(1f, 0.96f, 0.92f);
        public Color golden = new(0.93f, 0.6f, 0.22f);
        public Color burnt = new(0.12f, 0.08f, 0.07f);
        public AudioClip[] sizzles = System.Array.Empty<AudioClip>();
        public AudioClip[] readySounds = System.Array.Empty<AudioClip>();
        public AudioClip[] freshSounds = System.Array.Empty<AudioClip>();

        public Roast State { get; private set; }
        public float Heat { get; private set; }

        private DreamFood food;
        private Vector3 size;
        private float goneAt, nextSizzle, freshAt = -1f;

        private void Awake()
        {
            food = GetComponent<DreamFood>();
            food.staysInHand = true;
            food.Eaten = _ => Gone();
            size = marshmallow.transform.localScale;
            Paint();
        }

        private void Update()
        {
            if (freshAt >= 0f)
            {
                float t = (Time.time - freshAt) / 0.3f;
                marshmallow.transform.localScale = size * (t >= 1f ? 1f : Mathf.Sin(t * Mathf.PI * 0.5f) * (1f + 0.3f * (1f - t)));
                if (t >= 1f) freshAt = -1f;
            }
            var fire = DreamFire.Current;
            float hot = fire != null ? fire.Heat(food.Middle) : 0f;
            if (State == Roast.Gone)
            {
                if (Time.time - goneAt >= freshAfter && hot <= 0f) Fresh();
                return;
            }
            if (hot <= 0f) return;
            Heat += hot * Time.deltaTime;
            if (Time.time > nextSizzle)
            {
                nextSizzle = Time.time + Random.Range(0.9f, 1.6f);
                DreamSound.Play(sizzles, food.Middle, 0.3f, new Vector2(0.95f, 1.2f));
            }
            var was = State;
            State = Heat >= burntAt ? Roast.Burnt : Heat >= goldenAt ? Roast.Golden : Roast.Raw;
            if (was != State && State == Roast.Golden) DreamSound.Play(readySounds, food.Middle, 0.5f, Vector2.one);
            Paint();
            if (Heat < sootAt) return;
            fire.Soot(food.Middle);
            Gone();
        }

        private void Paint()
        {
            // Golden for a good while: easy to get right.
            float g = Mathf.InverseLerp(goldenAt * 0.35f, goldenAt, Heat), b = Mathf.InverseLerp(Mathf.Lerp(goldenAt, burntAt, 0.55f), burntAt, Heat);
            var c = Color.Lerp(Color.Lerp(raw, golden, g), burnt, b);
            food.colour = c;
            DreamPaint.Tint(marshmallow, c, 0.12f);
        }

        private void Gone()
        {
            State = Roast.Gone;
            goneAt = Time.time;
            food.enabled = false;
            marshmallow.gameObject.SetActive(false);
        }

        private void Fresh()
        {
            State = Roast.Raw;
            Heat = 0f;
            food.enabled = true;
            marshmallow.gameObject.SetActive(true);
            freshAt = Time.time;
            Paint();
            DreamSound.Play(freshSounds, food.Middle, 0.3f, new Vector2(1f, 1.2f));
        }
    }
}
