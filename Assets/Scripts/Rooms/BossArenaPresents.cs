using System.Collections.Generic;
using Game.Combat;
using Game.Enemies;
using UnityEngine;

namespace Game.Rooms
{
    /// <summary>
    /// Presents by the corner fires of the last boss's arena (user 2026-12-25: "Near the fire in last boss arena, leave some
    /// present for Player to open and use to fight back"): each is the rooms' candy box (Wood_Box: a present at Christmas,
    /// candies and a weapon in it; grab it, throw it, break it). A few by every fire when the fight begins; when a fire's are
    /// all gone, another comes there a while later, as long as the boss lives. They never fly at the player as the rooms'
    /// may (Box Bomb), and those left go with the arena. Only in the last boss's arena (grown), never in the bonus stages.
    /// On Boss_Area's Arena Border: Tools > 429 Game > Enemies > Boss Arena Presents.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BossArenaBorder))]
    public class BossArenaPresents : MonoBehaviour
    {
        [SerializeField] private GameObject box;
        [Tooltip("By each fire when the fight begins.")]
        [Range(0, 3)] [SerializeField] private int each = 2;
        [Tooltip("Another by a fire this many seconds after its last one was opened or carried off (0 = none).")]
        [Min(0f)] [SerializeField] private float againSeconds = 60f;
        [Tooltip("The arena has stood this long before they come.")]
        [Min(0f)] [SerializeField] private float after = 2.5f;
        [Tooltip("This far from the fire, towards the middle (metres), and this far apart.")]
        [Min(0.5f)] [SerializeField] private float inward = 2.4f, apart = 1f;
        [SerializeField] private GameObject puff;
        [Min(0f)] [SerializeField] private float puffSize = 1f;

        private sealed class Fire
        {
            public Vector3 at;
            public readonly List<GameObject> boxes = new();
            public float nextAt = -1f;
        }

        private const string SweepTag = "Fairy_Shield";
        private readonly List<Fire> fires = new();
        private BossArenaBorder border;
        private PumpkinBossBrain boss;
        private float since, next;

        /// <summary>Presents standing there now (for tests).</summary>
        public int Standing
        {
            get
            {
                int n = 0;
                foreach (var f in fires)
                    foreach (var b in f.boxes) if (b != null) n++;
                return n;
            }
        }

        private void OnEnable()
        {
            border = GetComponent<BossArenaBorder>();
            since = -1f;
        }

        private void Update()
        {
            if (box == null || !border.Grown || Time.time < next) return;
            next = Time.time + 0.5f;
            // The sweep that clears the place as the fight begins breaks boxes as well (their Health FSM: Dead on its touch).
            if (GameObject.FindWithTag(SweepTag) != null) since = Time.time;
            if (since < 0f) since = Time.time;
            if (Time.time - since < after) return;
            if (fires.Count == 0)
            {
                Find();
                // (The rooftop's own falling edges, while it still shrinks away, would take them.)
                foreach (var f in fires)
                    if (Locomotion.FallEdge.Covers(f.at))
                    {
                        fires.Clear();
                        return;
                    }
                foreach (var f in fires)
                    for (int i = 0; i < each; i++) Make(f, i - (each - 1) * 0.5f);
                Debug.Log($"[Boss Arena Presents] {Standing} presents by {fires.Count} fires.");
                return;
            }
            if (againSeconds <= 0f || !Fighting()) return;
            foreach (var f in fires)
            {
                // Carried off counts as gone: the next one comes either way.
                f.boxes.RemoveAll(b => b == null || Flat(b.transform.position - f.at) > 3f);
                if (f.boxes.Count > 0) { f.nextAt = -1f; continue; }
                if (f.nextAt < 0f) f.nextAt = Time.time + againSeconds;
                else if (Time.time >= f.nextAt)
                {
                    if (Locomotion.FallEdge.Covers(f.at)) continue;
                    f.nextAt = -1f;
                    Make(f, 0f);
                }
            }
        }

        private bool Fighting()
        {
            if (boss == null) boss = FindAnyObjectByType<PumpkinBossBrain>();
            return boss != null && boss.isActiveAndEnabled && !boss.IsDying;
        }

        private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        private void Find()
        {
            var middle = transform.TransformPoint(new Vector3(0f, border.floorY, 0f));
            if (transform.parent == null) return;
            foreach (Transform part in transform.parent)
            {
                if (!part.name.StartsWith("Danger_Flame") || !part.gameObject.activeInHierarchy) continue;
                var to = middle - part.position;
                to.y = 0f;
                if (to.magnitude < inward + 1f) continue;
                var at = part.position + to.normalized * inward;
                at.y = middle.y;
                fires.Add(new Fire { at = at });
            }
        }

        private readonly List<GameObject> all = new();

        private void Make(Fire f, float side)
        {
            var middle = transform.TransformPoint(new Vector3(0f, border.floorY, 0f));
            var across = Vector3.Cross(Vector3.up, (middle - f.at).normalized);
            var at = f.at + across * (side * apart);
            var made = Instantiate(box, at + Vector3.up * 0.02f, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            // (No nasty surprise here: these are the player's.)
            if (made.TryGetComponent(out BoxBomb bomb)) Destroy(bomb);
            f.boxes.Add(made);
            all.Add(made);
            if (puff != null) EffectPool.Play(puff, at + Vector3.up * 0.25f, puffSize);
        }

        // The arena goes (or the game stops): those still there go with it.
        private void OnDisable()
        {
            bool tidy = gameObject.scene.isLoaded && Application.isPlaying;
            foreach (var b in all)
            {
                if (b == null) continue;
                if (tidy && puff != null) EffectPool.Play(puff, b.transform.position + Vector3.up * 0.25f, puffSize);
                Destroy(b);
            }
            all.Clear();
            fires.Clear();
        }
    }
}
