using UnityEngine;

namespace Game.Dreamland
{
    /// <summary>
    /// Holds up to three rockets. A rocket let go near a free place stands on it by itself. A flame at a fuse lights that one;
    /// the button lights all that stand there, one after the other. Walk far off and nothing new is lit.
    /// </summary>
    public class DreamRocketStand : MonoBehaviour, IDreamRestore
    {
        [Tooltip("Where rockets stand (their middle, up = up).")]
        public Transform[] places = System.Array.Empty<Transform>();
        [Tooltip("A rocket let go this near stands there, in metres.")]
        [Min(0.05f)] public float snap = 0.28f;
        [Tooltip("A flame this near the fuse lights it.")]
        [Min(0.02f)] public float flameReach = 0.13f;
        [Tooltip("Lights them one after the other.")]
        public DreamTouch button;
        [Min(0.1f)] public float between = 0.95f;
        [Min(1f)] public float stopRange = 9f;
        public AudioClip[] dockSounds = System.Array.Empty<AudioClip>();

        private DreamRocket[] on;
        private bool sequence;
        private float nextAt;

        public int Lit { get; private set; }

        public int Docked
        {
            get
            {
                int n = 0;
                for (int i = 0; i < on.Length; i++) if (on[i] != null) n++;
                return n;
            }
        }

        private void Awake()
        {
            on = new DreamRocket[places.Length];
            if (button != null) button.Touched += _ => LightAll();
        }

        public void LightAll()
        {
            if (sequence) return;
            sequence = true;
            nextAt = Time.time;
        }

        private static int Burning()
        {
            int n = 0;
            for (int i = 0; i < DreamRocket.All.Count; i++) if (DreamRocket.All[i].Now >= DreamRocket.Step.Fuse) n++;
            return n;
        }

        private void Update()
        {
            for (int i = 0; i < on.Length; i++)
            {
                var r = on[i];
                if (r == null) continue;
                if (!r.isActiveAndEnabled || r.Toy.IsHeld || r.Now == DreamRocket.Step.Building || r.Now == DreamRocket.Step.Flying)
                {
                    r.Undock();
                    on[i] = null;
                }
            }
            for (int k = 0; k < DreamRocket.All.Count; k++)
            {
                var r = DreamRocket.All[k];
                if (r.Now != DreamRocket.Step.Building || r.Toy.IsHeld || !r.Toy.WasThrown) continue;
                int best = -1;
                float near = snap;
                for (int i = 0; i < places.Length; i++)
                {
                    if (on[i] != null) continue;
                    float d = Vector3.Distance(r.transform.position, places[i].position);
                    if (d < near) { near = d; best = i; }
                }
                if (best < 0) continue;
                on[best] = r;
                r.Toy.PutAt(places[best].position, places[best].rotation);
                r.Toy.IsStill = true;
                r.Dock();
                DreamSound.Play(dockSounds, places[best].position, 0.4f, new Vector2(1f, 1.15f));
            }

            var head = DreamHands.Head;
            if (head != null && DreamHands.Flat(head.position, transform.position) > stopRange) { sequence = false; return; }
            if (Burning() >= Mathf.Min(places.Length, DreamSettings.Instance.rocketsAtOnce)) return;
            for (int i = 0; i < on.Length; i++)
                if (on[i] != null && on[i].Now == DreamRocket.Step.Docked && DreamFlame.Near(on[i].fuse.position, flameReach)) { Light(on[i]); return; }
            if (!sequence || Time.time < nextAt) return;
            for (int i = 0; i < on.Length; i++)
            {
                if (on[i] == null || on[i].Now != DreamRocket.Step.Docked) continue;
                Light(on[i]);
                nextAt = Time.time + between;
                return;
            }
            sequence = false;
        }

        private void Light(DreamRocket r)
        {
            Lit++;
            r.Light();
        }

        public void Restore()
        {
            sequence = false;
            for (int i = 0; i < on.Length; i++)
                if (on[i] != null && on[i].Now == DreamRocket.Step.Docked) { on[i].Undock(); on[i].Toy.GiveBack(); on[i] = null; }
        }
    }
}
