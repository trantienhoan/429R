using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// A junkyard slime's mood (user, 2026-11-27: "some are just want to have fun, jump and slide around, some are
    /// aggressive, and like to chase and attack Player, especially very smart and be able to dodge with slide move").
    /// Goes next to a Spider Brain with Slides on (and a Slime Body):
    /// - Playful: never comes for the player (the brain's Peaceful). It wanders, hops now and then, and every few seconds
    ///   slides off somewhere for fun, sometimes across the player's way (a slide that runs into them hits them).
    /// - Hunter: chases and attacks as usual and dodges swings and throws with a slide (the brain's dodge chance); from
    ///   Lunge Range it sometimes closes in on the player with a slide.
    /// The cauldron defence leaves a playful slime alone (it never sends it at the pot or the player).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpiderBrain))]
    public class SlimeMood : MonoBehaviour
    {
        public enum Mood
        {
            Playful,
            Hunter,
        }

        [SerializeField] private Mood mood = Mood.Hunter;

        [Header("Playful")]
        [Tooltip("Seconds between its fun slides (random between).")]
        [SerializeField] private Vector2 playEvery = new(2f, 4.5f);
        [Tooltip("The chance a fun slide goes the player's way while they're within Play Near metres (it may run into them).")]
        [Range(0f, 1f)]
        [SerializeField] private float slideAtPlayerChance = 0.3f;
        [Min(0f)]
        [SerializeField] private float playNear = 7f;
        [Tooltip("Seconds between its happy hops (random between), and how high, in metres times its size.")]
        [SerializeField] private Vector2 hopEvery = new(1.5f, 3.5f);
        [Min(0f)]
        [SerializeField] private float hopHeight = 0.35f;

        [Header("Hunter")]
        [Tooltip("It may close in on the player with a slide from this far (metres, between).")]
        [SerializeField] private Vector2 lungeRange = new(2.5f, 6f);
        [Tooltip("The chance it does, checked every Lunge Check seconds while it's after the player.")]
        [Range(0f, 1f)]
        [SerializeField] private float lungeChance = 0.3f;
        [Min(0.1f)]
        [SerializeField] private float lungeCheck = 0.5f;

        /// <summary>A playful slime (never sent after anything).</summary>
        public bool Playful => mood == Mood.Playful;

        public Mood Kind
        {
            get => mood;
            set
            {
                mood = value;
                Apply();
            }
        }

        private SpiderBrain brain;
        private SlimeBody body;
        private Transform head;
        private float nextMove;
        private float nextHop;

        private void Awake()
        {
            brain = GetComponent<SpiderBrain>();
            TryGetComponent(out body);
            Apply();
            nextMove = Time.time + Random.Range(1f, 2.5f);
            nextHop = Time.time + Random.Range(hopEvery.x, Mathf.Max(hopEvery.x, hopEvery.y));
        }

        private void Apply()
        {
            if (brain == null) brain = GetComponent<SpiderBrain>();
            if (brain != null) brain.Peaceful = mood == Mood.Playful;
        }

        private void Update()
        {
            if (brain == null) return;
            if (head == null && Camera.main != null) head = Camera.main.transform;
            if (mood == Mood.Playful) Play();
            else if (Time.time >= nextMove) Hunt();
        }

        // Fun slides somewhere (now and then the player's way) and happy hops between them.
        private void Play()
        {
            if (body != null && hopHeight > 0f && Time.time >= nextHop && !brain.IsSliding)
            {
                nextHop = Time.time + Random.Range(hopEvery.x, Mathf.Max(hopEvery.x, hopEvery.y));
                body.PlayHop(hopHeight * body.Size);
            }
            if (Time.time < nextMove) return;
            // Tried again soon when it can't slide now (busy, no room that way).
            nextMove = Time.time + 0.5f;
            if (!brain.CanSlide) return;
            var way = Random.insideUnitSphere;
            if (head != null && Random.value < slideAtPlayerChance)
            {
                var to = head.position - transform.position;
                to.y = 0f;
                if (to.magnitude <= playNear) way = to + Random.insideUnitSphere * 1.5f;
            }
            way.y = 0f;
            if (brain.Slide(way, Random.Range(0.8f, 1.4f)))
                nextMove = Time.time + Random.Range(playEvery.x, Mathf.Max(playEvery.x, playEvery.y));
        }

        // After the player and Lunge Range away: sometimes a slide straight at them (a little off to one side).
        private void Hunt()
        {
            nextMove = Time.time + lungeCheck;
            if (head == null || !brain.AfterPlayer || !brain.CanSlide) return;
            var to = head.position - transform.position;
            to.y = 0f;
            float distance = to.magnitude;
            if (distance < lungeRange.x || distance > lungeRange.y || Random.value > lungeChance) return;
            var way = Quaternion.Euler(0f, Random.Range(-15f, 15f), 0f) * to;
            brain.Slide(way, Mathf.Clamp(distance / 3.5f, 0.6f, 1.4f));
        }
    }
}
