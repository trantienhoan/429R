using UnityEngine;

namespace Game.Dreamland
{
    /// <summary>
    /// The campfire: warm for marshmallows, and any food let go into it goes up in a puff of smoke of its own colour. It burns
    /// nobody. Overcooked marshmallows leave a tiny soot creature (three at most).
    /// </summary>
    [DisallowMultipleComponent]
    public class DreamFire : MonoBehaviour
    {
        [Tooltip("The middle of the flames.")]
        public Transform middle;
        [Tooltip("Full heat up to this far, none beyond the second, in metres.")]
        [Min(0.1f)] public float hot = 0.5f;
        [Min(0.1f)] public float warm = 0.95f;
        [Tooltip("Food let go this near burns, in metres.")]
        [Min(0.1f)] public float burns = 0.55f;
        [Tooltip("Coloured by what burns.")]
        public ParticleSystem smoke;
        [Min(1)] public int puffs = 14;
        public AudioClip[] burnSounds = System.Array.Empty<AudioClip>();
        [Tooltip("The soot creatures (children, off), used in turn.")]
        public DreamSoot[] soots = System.Array.Empty<DreamSoot>();

        public static DreamFire Current { get; private set; }
        public int Burnt { get; private set; }
        public Color LastSmoke { get; private set; }

        private int nextSoot;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        private void Awake() => Current = this;

        private void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        /// <summary>How hot it is there, 0-1.</summary>
        public float Heat(Vector3 at) => 1f - Mathf.InverseLerp(hot, warm, Vector3.Distance(at, middle.position));

        private void Update()
        {
            var foods = DreamFood.All;
            var at = middle.position;
            for (int i = foods.Count - 1; i >= 0; i--)
            {
                var f = foods[i];
                if (f.staysInHand || f.Toy == null || f.Toy.IsHeld || f.Toy.IsStill || (f.Middle - at).sqrMagnitude > burns * burns) continue;
                Burn(f);
                return;
            }
        }

        private void Burn(DreamFood food)
        {
            Burnt++;
            Smoke(food.colour, food.rainbow);
            food.Use();
        }

        public void Smoke(Color colour, bool rainbow = false)
        {
            LastSmoke = colour;
            DreamSound.Play(burnSounds, middle.position, 0.6f, new Vector2(0.9f, 1.15f));
            if (smoke == null) return;
            for (int i = 0; i < puffs; i++)
            {
                var c = rainbow ? Color.HSVToRGB(i / (float)puffs, 0.6f, 1f) : Color.Lerp(colour, Color.white, Random.Range(0f, 0.25f));
                c.a = 0.85f;
                smoke.Emit(new ParticleSystem.EmitParams { startColor = c, applyShapeToPosition = true }, 1);
            }
        }

        /// <summary>A marshmallow burnt right through.</summary>
        public void Soot(Vector3 at)
        {
            if (soots.Length == 0) return;
            soots[nextSoot].Hop(at, middle.position);
            nextSoot = (nextSoot + 1) % soots.Length;
        }

        public int SootsAbout
        {
            get
            {
                int n = 0;
                foreach (var s in soots) if (s != null && s.gameObject.activeSelf) n++;
                return n;
            }
        }
    }
}
