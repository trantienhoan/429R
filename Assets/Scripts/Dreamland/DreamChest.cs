using System.Collections.Generic;
using UnityEngine;

namespace Game.Dreamland
{
    /// <summary>
    /// The chest out of the clouds: taken in the hand it opens and a toy hops out, for this visit only. No coins, no seeds,
    /// nothing of the campaign.
    /// </summary>
    [RequireComponent(typeof(DreamCatch))]
    public class DreamChest : MonoBehaviour
    {
        public Transform lid;
        [Tooltip("The lid's turn when open, in degrees.")]
        public Vector3 openTurn = new(-105f, 0f, 0f);
        [Min(0f)] public float opensAfter = 0.6f;
        [Tooltip("One of these comes out.")]
        public GameObject[] gifts = System.Array.Empty<GameObject>();
        [Tooltip("This many gifts at most are about; the one left alone the longest goes.")]
        [Min(1)] public int most = 4;
        public AudioClip[] openSounds = System.Array.Empty<AudioClip>();
        public GameObject openEffect;

        public bool IsOpen { get; private set; }
        public GameObject Gift { get; private set; }

        private static readonly List<DreamToy> about = new();
        private DreamCatch me;
        private float heldAt = -1f, openedAt;
        private Quaternion shut;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => about.Clear();

        private void Awake()
        {
            me = GetComponent<DreamCatch>();
            me.Changed += c => { if (c.Now == DreamCatch.Place.Held && heldAt < 0f) heldAt = Time.time; };
            shut = lid.localRotation;
        }

        private void Update()
        {
            if (IsOpen)
            {
                float t = Mathf.Clamp01((Time.time - openedAt) / 0.45f);
                float k = 1f - Mathf.Pow(1f - t, 3f) + 0.18f * Mathf.Sin(t * Mathf.PI);
                lid.localRotation = shut * Quaternion.Euler(openTurn * k);
                return;
            }
            if (heldAt < 0f || Time.time - heldAt < opensAfter || me.Now == DreamCatch.Place.Leaving) return;
            IsOpen = true;
            openedAt = Time.time;
            DreamSound.Play(openSounds, transform.position, 0.5f, new Vector2(1f, 1.1f));
            if (openEffect != null) EffectPool.Play(openEffect, transform.position + Vector3.up * 0.1f, 0.7f);
            Give();
        }

        private void Give()
        {
            var island = DreamIsland.Current;
            if (gifts.Length == 0 || island == null) return;
            about.RemoveAll(t => t == null);
            if (about.Count >= most)
            {
                DreamToy old = null;
                for (int i = 0; i < about.Count; i++)
                    if (!about[i].IsHeld && (old == null || about[i].FreeSince < old.FreeSince)) old = about[i];
                if (old != null)
                {
                    about.Remove(old);
                    Destroy(old.gameObject);
                }
            }
            var from = transform.position + Vector3.up * 0.22f;
            Gift = Instantiate(gifts[Random.Range(0, gifts.Length)], from, Quaternion.identity, island.transform);
            if (!Gift.TryGetComponent<DreamToy>(out var toy)) return;
            // Up and a little towards the player.
            var head = DreamHands.Head;
            var way = head != null ? head.position - from : Vector3.back;
            way.y = 0f;
            toy.Body.linearVelocity = Vector3.up * 2.6f + way.normalized * 0.35f;
            toy.SetHome(island.transform.TransformPoint(new Vector3(Random.Range(-1f, 1f), 0.4f, 10.5f)), Quaternion.identity);
            about.Add(toy);
        }
    }
}
