using System;
using TMPro;
using UnityEngine;

namespace Game.Bonus
{
    /// <summary>
    /// One pumpkin head in a hole of the whack-a-pumpkin machine (Special Stage Type 4, see WhackRound). It hides in the
    /// hole until the round pops it up as a kind (normal, gold, rainbow, clock or skull: one Look each), stays up a while,
    /// then goes back down. A mallet (WhackHammer) striking it while it's up, quickly enough (Min Whack Speed) and not
    /// upward, whacks it: it counts at once (Whacked), its look is pressed flat for a blink and then bursts (Burst; a skull
    /// bursts right away). Gone down without a whack: Went Down. Hands and
    /// anything else do nothing. Its hit zone is a trigger, on only while it's up.
    /// The gold head spins all the time it's up; the clock (time) head shows the seconds it gives, "+2s" (user, 2026-11-23).
    /// </summary>
    [DisallowMultipleComponent]
    public class WhackHead : MonoBehaviour
    {
        public enum Kind { Normal, Gold, Rainbow, Clock, Skull }

        [Tooltip("One look per kind, in this order: Normal, Gold, Rainbow, Clock, Skull (only the one popped is on).")]
        [SerializeField] private GameObject[] looks = new GameObject[5];
        [Tooltip("The time head's label (on the Clock look): it shows the seconds that head gives, e.g. \"+2s\", and turns to the player.")]
        [SerializeField] private TMP_Text clockLabel;
        [Tooltip("How fast the gold head spins round while it's up (degrees per second).")]
        [SerializeField] private float goldSpin = 300f;
        [Tooltip("The moving part (the looks and the hit zone): this object's child, at the hole's top when up.")]
        [SerializeField] private Transform body;
        [Tooltip("The hit zone (a trigger), on only while the head is up.")]
        [SerializeField] private Collider hitZone;
        [Tooltip("How far below the hole's top the head hides (metres).")]
        [Min(0f)]
        [SerializeField] private float hiddenDepth = 0.24f;
        [Tooltip("Seconds it takes to come up, and to go back down unwhacked.")]
        [Min(0.01f)]
        [SerializeField] private float riseSeconds = 0.12f;
        [Min(0.01f)]
        [SerializeField] private float sinkSeconds = 0.16f;
        [Tooltip("A whack: the head is pressed flat this long before it bursts, for a soft and for a hard blow (seconds).")]
        [SerializeField] private Vector2 squashFor = new(0.065f, 0.045f);
        [Tooltip("Pressed flat: this much of its width and of its height.")]
        [SerializeField] private Vector2 squashTo = new(1.15f, 0.65f);
        [Tooltip("Burst, it drops back in this fast, unseen (seconds).")]
        [Min(0.01f)]
        [SerializeField] private float dropSeconds = 0.08f;

        private enum State { Down, Rising, Up, Squashed, Sinking }

        private State state = State.Down;
        private float since;
        private float upFor;
        private float minWhackSpeed = 1.2f;
        private Vector3 bodyScale = Vector3.one;
        private Renderer[] rainbowRenderers = Array.Empty<Renderer>();
        private MaterialPropertyBlock block;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        /// <summary>Whacked by a mallet (the head, the mallet).</summary>
        public event Action<WhackHead, WhackHammer> Whacked;

        /// <summary>Gone back down without a whack (or pulled down by the round: see Hide).</summary>
        public event Action<WhackHead> WentDown;

        /// <summary>Whacked and pressed flat: now it bursts (its look still shows; see Break).</summary>
        public event Action<WhackHead> Burst;

        /// <summary>How hard the whack was, for the look and the sound only: 0 at 0.8 m/s, 1 from 3 m/s on.</summary>
        public float Strength { get; private set; }

        /// <summary>How flat it's pressed now (1: not at all).</summary>
        public float Flat => body != null && bodyScale.y > 0.0001f ? body.localScale.y / bodyScale.y : 1f;

        /// <summary>Which way along the table the mallet was going (no longer than 1).</summary>
        public Vector3 Push { get; private set; }

        /// <summary>The kind it popped up as.</summary>
        public Kind Current { get; private set; }

        /// <summary>The seconds a time (clock) head gives, as its label shows them (0 for the other kinds).</summary>
        public int ClockSeconds { get; private set; }

        /// <summary>Busy: up, or on its way up or down (it can't pop again yet).</summary>
        public bool Busy => state != State.Down;

        /// <summary>Up and whackable (coming up counts too).</summary>
        public bool Whackable => state == State.Rising || state == State.Up;

        /// <summary>The top of the head, where things pop out of it (world space).</summary>
        public Vector3 Top => body != null ? body.position + transform.up * 0.08f : transform.position;

        /// <summary>The look showing now (the kind it popped up as), or null while it's down.</summary>
        public GameObject CurrentLook
        {
            get
            {
                int i = (int)Current;
                if (state == State.Down || looks == null || i >= looks.Length || looks[i] == null || !looks[i].activeSelf) return null;
                return looks[i];
            }
        }

        /// <summary>The middle of one of its looks as it is now (up or down), in the world.</summary>
        public Vector3 MiddleOf(Kind kind)
        {
            int i = (int)kind;
            var r = looks != null && i < looks.Length && looks[i] != null ? looks[i].GetComponentInChildren<Renderer>(true) : null;
            return r != null ? r.transform.TransformPoint(r.localBounds.center) : Top;
        }

        /// <summary>What moves up and down (its looks hang on it).</summary>
        public Transform Body => body;

        /// <summary>
        /// Bursting into pieces (see WhackPieces): its look goes. It still drops back into its hole, unseen, before it can
        /// pop again.
        /// </summary>
        public void Break()
        {
            if (state == State.Squashed) ShowLook(-1);
        }

        private void Awake()
        {
            if (body == null && transform.childCount > 0) body = transform.GetChild(0);
            if (body != null) bodyScale = body.localScale;
            if (hitZone != null) hitZone.enabled = false;
            int rainbow = (int)Kind.Rainbow;
            if (looks != null && looks.Length > rainbow && looks[rainbow] != null)
                rainbowRenderers = looks[rainbow].GetComponentsInChildren<Renderer>(true);
            Place(-hiddenDepth);
            ShowLook(-1);
        }

        /// <summary>
        /// Pops up as 'kind' for 'seconds' (then goes down unless whacked). Whacks need a blow this fast (m/s). A time
        /// (clock) head gives 'clockSeconds' and shows them on its label.
        /// </summary>
        public void Pop(Kind kind, float seconds, float whackSpeed, int clockSeconds = 0)
        {
            if (Busy) return;
            Current = kind;
            ClockSeconds = kind == Kind.Clock ? Mathf.Max(0, clockSeconds) : 0;
            if (kind == Kind.Clock && clockLabel != null) clockLabel.text = "+" + ClockSeconds + "s";
            upFor = Mathf.Max(0.1f, seconds);
            minWhackSpeed = whackSpeed;
            spun = 0f;
            Spin();
            ShowLook((int)kind);
            if (kind == Kind.Clock) FaceLabel();
            if (body != null) body.localScale = bodyScale;
            state = State.Rising;
            since = Time.time;
            if (hitZone != null) hitZone.enabled = true;
        }

        /// <summary>Goes down now if it's up, without counting as a miss (Went Down is not raised): the round is over.</summary>
        public void Hide()
        {
            if (!Busy || state == State.Sinking || state == State.Squashed) return;
            if (hitZone != null) hitZone.enabled = false;
            StartSinking(true);
        }

        private void StartSinking(bool silent)
        {
            state = State.Sinking;
            since = Time.time;
            quiet = silent;
            sinkFrom = body != null ? Mathf.Min(0f, body.localPosition.y) : 0f;
        }

        private bool quiet;
        private float sinkFrom;

        private void Update()
        {
            float t = Time.time - since;
            switch (state)
            {
                case State.Rising:
                {
                    float k = Mathf.Clamp01(t / riseSeconds);
                    // A little overshoot: it pops.
                    float pop = Mathf.Sin(k * Mathf.PI * 0.5f) + Mathf.Sin(k * Mathf.PI) * 0.12f;
                    Place(Mathf.Lerp(-hiddenDepth, 0f, pop));
                    if (k >= 1f)
                    {
                        state = State.Up;
                        since = Time.time;
                        Place(0f);
                    }
                    break;
                }
                case State.Up:
                    if (t >= upFor)
                    {
                        if (hitZone != null) hitZone.enabled = false;
                        StartSinking(false);
                    }
                    break;
                case State.Squashed:
                {
                    float k = Mathf.Clamp01(t / Mathf.Max(0.01f, Mathf.Lerp(squashFor.x, squashFor.y, Strength)));
                    float now = 1f - (1f - k) * (1f - k);
                    float wide = Mathf.Lerp(1f, squashTo.x, now);
                    if (body != null && !burst) body.localScale = Vector3.Scale(bodyScale, new Vector3(wide, Mathf.Lerp(1f, squashTo.y, now), wide));
                    if (k < 1f) break;
                    BurstNow();
                    StartSinking(true);
                    break;
                }
                case State.Sinking:
                {
                    float seconds = quiet ? dropSeconds : sinkSeconds;
                    float k = Mathf.Clamp01(t / seconds);
                    Place(Mathf.Lerp(sinkFrom, -hiddenDepth, k * k));
                    if (k >= 1f)
                    {
                        Place(-hiddenDepth);
                        ShowLook(-1);
                        if (body != null) body.localScale = bodyScale;
                        state = State.Down;
                        if (!quiet) WentDown?.Invoke(this);
                        quiet = false;
                    }
                    break;
                }
            }
            if (state != State.Down)
            {
                if (Current == Kind.Rainbow) Rainbow();
                else if (Current == Kind.Gold)
                {
                    spun = Mathf.Repeat(spun + goldSpin * Time.deltaTime, 360f);
                    Spin();
                }
                else if (Current == Kind.Clock) FaceLabel();
            }
        }

        private float spun;

        // The gold head turns round its own upright axis (its look is centred on it).
        private void Spin()
        {
            int gold = (int)Kind.Gold;
            if (looks != null && looks.Length > gold && looks[gold] != null)
                looks[gold].transform.localRotation = Quaternion.Euler(0f, spun, 0f);
        }

        // The time head's "+2s" turns to the player's eyes, so it reads from wherever they stand.
        private void FaceLabel()
        {
            if (clockLabel == null) return;
            var eyes = Camera.main;
            if (eyes == null) return;
            var t = clockLabel.transform;
            var away = t.position - eyes.transform.position;
            if (away.sqrMagnitude > 0.0001f) t.rotation = Quaternion.LookRotation(away, Vector3.up);
        }

        private void OnTriggerEnter(Collider other) => TryWhack(other);

        private void OnTriggerStay(Collider other) => TryWhack(other);

        private void TryWhack(Collider other)
        {
            if (!Whackable) return;
            var hammer = other.GetComponentInParent<WhackHammer>();
            // Only a mallet in a hand whacks: not one flying back to its post (let go, or knocked away by a skull).
            if (hammer == null || !hammer.Held) return;
            var v = hammer.Velocity;
            // Quick enough, and not swinging up (a mallet brought up from under the head doesn't count).
            if (v.magnitude < minWhackSpeed || v.y > 0.25f * v.magnitude) return;
            if (hitZone != null) hitZone.enabled = false;
            state = State.Squashed;
            since = Time.time;
            burst = false;
            Strength = Mathf.InverseLerp(0.8f, 3f, v.magnitude);
            Push = Vector3.ClampMagnitude(Vector3.ProjectOnPlane(v, Vector3.up) / 3f, 1f);
            Whacked?.Invoke(this, hammer);
            // (Iron doesn't give.)
            if (Current == Kind.Skull) BurstNow();
        }

        private bool burst;

        private void BurstNow()
        {
            if (burst) return;
            burst = true;
            Burst?.Invoke(this);
        }

        private void Place(float y)
        {
            if (body == null) return;
            var p = body.localPosition;
            p.y = y;
            body.localPosition = p;
        }

        private void ShowLook(int index)
        {
            if (looks == null) return;
            for (int i = 0; i < looks.Length; i++)
                if (looks[i] != null) looks[i].SetActive(i == index);
        }

        // The rainbow head cycles through the colours.
        private void Rainbow()
        {
            if (rainbowRenderers.Length == 0) return;
            block ??= new MaterialPropertyBlock();
            var colour = Color.HSVToRGB(Mathf.Repeat(Time.time * 0.9f, 1f), 0.75f, 1f);
            foreach (var r in rainbowRenderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetColor(BaseColor, colour);
                block.SetColor(ColorId, colour);
                r.SetPropertyBlock(block);
            }
        }
    }
}
