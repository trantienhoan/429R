using System.Collections.Generic;
using UnityEngine;

namespace Game.Dreamland
{
    /// <summary>
    /// A bowl, basket or rack that never runs out: each place holds one thing; taken away, the next one pops up. At most Most
    /// of them exist: when that many are about, the one lying loose the longest comes back into the bowl. One that's held is
    /// never taken back.
    /// </summary>
    [DisallowMultipleComponent]
    public class DreamSupply : MonoBehaviour, IDreamRestore
    {
        [Tooltip("What it gives: each place its own, in turn.")]
        public GameObject[] things = System.Array.Empty<GameObject>();
        [Tooltip("Where they lie.")]
        public Transform[] places = System.Array.Empty<Transform>();
        [Tooltip("All of them together, in the bowl and about.")]
        [Min(1)] public int most = 12;
        [Min(0.1f)] public float refillSeconds = 1.2f;
        [Tooltip("Further than this from its place it counts as taken, in metres.")]
        [Min(0.05f)] public float takenAt = 0.25f;
        [Tooltip("They lie still in the bowl until taken (no physics there).")]
        public bool stillInPlace = true;
        public AudioClip[] popSounds = System.Array.Empty<AudioClip>();
        [Range(0f, 1f)] public float popVolume = 0.35f;

        private DreamToy[] lying;
        private float[] refillAt;
        private readonly List<DreamToy> about = new();
        private readonly Dictionary<GameObject, Stack<DreamToy>> spare = new();
        private readonly Dictionary<DreamToy, GameObject> madeOf = new();
        private readonly List<(DreamToy toy, float at)> popping = new();

        public int Made => madeOf.Count;
        public int About => about.Count;

        private void Start()
        {
            lying = new DreamToy[places.Length];
            refillAt = new float[places.Length];
            for (int i = 0; i < places.Length; i++) Fill(i, false);
        }

        private void Update()
        {
            for (int i = popping.Count - 1; i >= 0; i--)
            {
                var (toy, at) = popping[i];
                float t = (Time.time - at) / 0.25f;
                if (toy != null) toy.transform.localScale = madeOf[toy].transform.localScale * (t >= 1f ? 1f : Mathf.Sin(t * Mathf.PI * 0.5f) * (1f + 0.25f * (1f - t)));
                if (t >= 1f || toy == null) popping.RemoveAt(i);
            }
            for (int i = 0; i < places.Length; i++)
            {
                var toy = lying[i];
                if (toy != null)
                {
                    if (!toy.IsHeld && (toy.transform.position - places[i].position).sqrMagnitude < takenAt * takenAt) continue;
                    lying[i] = null;
                    about.Add(toy);
                    refillAt[i] = Time.time + refillSeconds;
                }
                else if (Time.time >= refillAt[i]) Fill(i, true);
            }
        }

        private void Fill(int i, bool pop)
        {
            if (things.Length == 0) return;
            var prefab = things[i % things.Length];
            var toy = Next(prefab);
            if (toy == null)
            {
                refillAt[i] = Time.time + 1f;   // all of them in hands: later
                return;
            }
            lying[i] = toy;
            toy.gameObject.SetActive(true);
            // Frozen, not kinematic: XRI would give Is Kinematic back at the let-go, and the first throw would hang in the air.
            toy.IsStill = stillInPlace;
            toy.transform.SetPositionAndRotation(places[i].position, places[i].rotation);
            toy.SetHome(places[i].position, places[i].rotation);
            toy.PutAt(places[i].position, places[i].rotation);
            if (!pop) return;
            popping.Add((toy, Time.time));
            DreamSound.Play(popSounds, places[i].position, popVolume, new Vector2(0.95f, 1.15f));
        }

        private DreamToy Next(GameObject prefab)
        {
            if (spare.TryGetValue(prefab, out var stack))
                while (stack.Count > 0)
                {
                    var one = stack.Pop();
                    if (one != null) return one;
                }
            if (madeOf.Count < most) return Make(prefab);
            // The one lying loose the longest comes back.
            DreamToy old = null;
            for (int i = about.Count - 1; i >= 0; i--)
            {
                if (about[i] == null) { about.RemoveAt(i); continue; }
                if (about[i].IsHeld || about[i].IsStill || !about[i].isActiveAndEnabled) continue;
                if (old == null || about[i].FreeSince < old.FreeSince) old = about[i];
            }
            if (old == null) return null;
            TakeBack(old);
            return spare.TryGetValue(prefab, out stack) && stack.Count > 0 ? stack.Pop() : Swap(prefab);
        }

        // The spare one is another kind: that one goes, this one is made.
        private DreamToy Swap(GameObject prefab)
        {
            foreach (var pair in spare)
            {
                if (pair.Value.Count == 0) continue;
                var gone = pair.Value.Pop();
                if (gone != null) { madeOf.Remove(gone); Destroy(gone.gameObject); }
                return Make(prefab);
            }
            return null;
        }

        private DreamToy Make(GameObject prefab)
        {
            var go = Instantiate(prefab, transform);
            go.name = prefab.name;
            var toy = go.GetComponent<DreamToy>();
            if (toy == null) return null;
            madeOf[toy] = prefab;
            toy.Lost += TakeBack;
            if (go.TryGetComponent<DreamFood>(out var food)) food.Eaten = f => TakeBack(f.Toy);
            return toy;
        }

        /// <summary>Back into the box, unseen, until a place needs it.</summary>
        public void TakeBack(DreamToy toy)
        {
            if (toy == null || toy.IsHeld || !madeOf.TryGetValue(toy, out var prefab)) return;
            about.Remove(toy);
            for (int i = 0; i < lying.Length; i++)
            {
                if (lying[i] != toy) continue;
                lying[i] = null;
                refillAt[i] = Time.time + refillSeconds;
            }
            toy.gameObject.SetActive(false);
            toy.transform.SetParent(transform, true);
            toy.transform.localScale = prefab.transform.localScale;
            if (!spare.TryGetValue(prefab, out var stack)) spare[prefab] = stack = new Stack<DreamToy>();
            if (!stack.Contains(toy)) stack.Push(toy);
        }

        /// <summary>All that lies about comes back (never one that's held).</summary>
        public void Restore()
        {
            for (int i = about.Count - 1; i >= 0; i--)
                if (about[i] != null && !about[i].IsHeld) TakeBack(about[i]);
        }
    }
}
