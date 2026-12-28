using Game.Combat;
using UnityEngine;

namespace Game.Rooms
{
    /// <summary>
    /// How a castle door looks and answers (plan/art/Doors/README.md, 2026-12-26). It sits on the door's look ("Castle_Look",
    /// inside the door): the door itself, its health, its collider, its coin, secret room and pieces are untouched, and this
    /// only reads its health.
    /// - Damage: at 75, 50 and 25% of its health the wood cracks more; the lock (or the ring) tilts at 50%, the chain (or the
    ///   Lucky door's upper strap) sags at 25%. A hit makes the lock rattle.
    /// - A knock: a gentle tap with a fist, too soft to hurt, gets a quiet tick and then an answer: the Lucky coin flips and
    ///   rings, a secret room knocks back twice with a warm glow, the W/C drips, the Abyss door lets a gust and a pebble
    ///   fall. The same every time: it never says how the coin will land or what is in the room.
    /// - The Lucky coin turns slowly while it can be seen, so both its faces show.
    /// Set up by Tools > 429 Game > Art > Castle Doors > Put Them In. Its switches and sounds: Resources/Castle Doors.
    /// </summary>
    [DisallowMultipleComponent]
    public class CastleDoor : MonoBehaviour
    {
        public enum Kind { Lucky, Forgotten, WC, Royal, Abyss }

        [SerializeField] private Kind kind;
        [Tooltip("The door's own Enemy Hit Damage: its health is read from here.")]
        [SerializeField] private EnemyHitDamage hits;
        [Tooltip("Where the door makes its broken pieces: once this is on, the look goes.")]
        [SerializeField] private GameObject pieces;
        [Tooltip("The Room Kit set the door stands in: no knocking while that room comes or goes.")]
        [SerializeField] private string roomSet = "Big";
        [Tooltip("Half its width and its height, in metres, for the knocks.")]
        [SerializeField] private Vector2 size = new(0.5335f, 1.907f);

        [Header("Its parts")]
        [Tooltip("Everything that shows.")]
        [SerializeField] private GameObject body;
        [SerializeField] private MeshFilter cracks;
        [Tooltip("The cracks at 75, 50 and 25% health.")]
        [SerializeField] private Mesh[] crackLooks = System.Array.Empty<Mesh>();
        [Tooltip("The padlock, the shield or the ring.")]
        [SerializeField] private Transform hangs;
        [Tooltip("The chain, or the Lucky door's upper strap (it turns instead of sagging).")]
        [SerializeField] private Transform chain;
        [Tooltip("How much the chain stretches down when it sags (0.22 = 22%); for the strap, degrees.")]
        [SerializeField] private float sag = 0.22f;
        [Tooltip("How far the lock comes down with the sagging chain, in metres.")]
        [SerializeField] private float sagDrop = 0.05f;
        [SerializeField] private Transform coin;
        [SerializeField] private Transform roll;
        [SerializeField] private Transform chevrons;
        [Tooltip("What glows for a moment in an answer.")]
        [SerializeField] private Renderer[] glows = System.Array.Empty<Renderer>();

        private const float Tilt = 10f;
        private const float RattleSeconds = 0.4f;
        // The answer's movement is over by then (its sounds sooner).
        private const float AnswerSeconds = 0.9f;
        // A contact counts as a knock only once this long has gone by without it hurting the door.
        private const float JudgeSeconds = 0.05f;
        // (The door's collider stands a few centimetres out: a punch lands on it before the hand is at the wood.)
        private const float HurtSeconds = 0.3f;
        // A hand often stops the moment it lands: it was moving in this lately.
        private const float SwingSeconds = 0.1f;
        private const float CoinTurn = 24f;
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        private static MaterialPropertyBlock block;

        private CastleDoorSettings settings;
        private RoomKit kit;
        private float full;
        private int stage = -1;
        private bool broken, hidden, glowing;
        private Vector3 hangsAt, chainScale, chevronsAt;
        private Quaternion hangsTurn, chainTurn, coinTurn, rollTurn;
        private Color emission;
        private float coinAngle, rattleAt = -9f, hurtAt = -9f;
        // The knock: each hand (0 left, 1 right) knocks once and then has to come away.
        private readonly float[] was = { float.MaxValue, float.MaxValue };
        private readonly bool[] touching = new bool[2];
        private readonly float[] swungAt = { -9f, -9f };
        private float judgeAt = -1f, answerAt = -1f, nextKnock;
        private int played;

        /// <summary>How broken it looks: 0 whole, 1 to 3 (75, 50, 25% health).</summary>
        public int Stage => Mathf.Max(0, stage);
        public Kind Which => kind;
        /// <summary>Knocks it has answered (for tests).</summary>
        public int Answers { get; private set; }
        /// <summary>It's answering a knock now.</summary>
        public bool Answering => answerAt >= 0f;

        private void Awake()
        {
            settings = CastleDoorSettings.Shared;
            kit = GetComponentInParent<RoomKit>(true);
            if (hangs != null) { hangsAt = hangs.localPosition; hangsTurn = hangs.localRotation; }
            if (chain != null) { chainScale = chain.localScale; chainTurn = chain.localRotation; }
            if (chevrons != null) chevronsAt = chevrons.localPosition;
            if (coin != null) coinTurn = coin.localRotation;
            if (roll != null) rollTurn = roll.localRotation;
            // (Edge-on: neither face first.)
            coinAngle = 90f;
            if (glows.Length > 0 && glows[0] != null && glows[0].sharedMaterial != null && glows[0].sharedMaterial.HasProperty(EmissionColor))
                emission = glows[0].sharedMaterial.GetColor(EmissionColor);
            if (coin != null) coin.localRotation = coinTurn * Quaternion.Euler(0f, coinAngle, 0f);
        }

        private void OnEnable()
        {
            EnemyHitDamage.AnyHit += OnHit;
            EnemyHitDamage.Died += OnDied;
            stage = -1;
            Dress();
        }

        private void OnDisable()
        {
            EnemyHitDamage.AnyHit -= OnHit;
            EnemyHitDamage.Died -= OnDied;
            Quiet();
        }

        private void OnHit(EnemyHitDamage who, HitResult hit)
        {
            if (who != hits) return;
            hurtAt = Time.time;
            rattleAt = Time.time;
            // A punch, not a knock: whatever was coming doesn't.
            Quiet();
            Dress();
        }

        private void OnDied(EnemyHitDamage who)
        {
            if (who != hits || broken) return;
            broken = true;
            Quiet();
            var answer = settings.AnswerOf(kind);
            if (answer != null && answer.breakClip != null) Voice.Say(answer.breakClip, Middle, answer.breakVolume);
        }

        private Vector3 Middle => transform.TransformPoint(new Vector3(0f, size.y * 0.55f, 0f));

        // How broken it looks, by the share of its health that's left.
        private void Dress()
        {
            if (hits == null) return;
            float health = hits.HealthLeft;
            // (Its health isn't found before its Start.)
            if (health < 0f && full <= 0f) return;
            if (health > full) full = health;
            float left = full > 0f ? health / full : 1f;
            int now = !settings.DamageLooks || left > 0.75f ? 0 : left > 0.5f ? 1 : left > 0.25f ? 2 : 3;
            if (now == stage) return;
            stage = now;
            if (cracks != null)
            {
                if (now > 0 && now <= crackLooks.Length) cracks.sharedMesh = crackLooks[now - 1];
                cracks.gameObject.SetActive(now > 0);
            }
            if (chain != null)
            {
                bool sags = now == 3;
                chain.localScale = sags && kind != Kind.Lucky ? Vector3.Scale(chainScale, new Vector3(1f, 1f + sag, 1f)) : chainScale;
                chain.localRotation = sags && kind == Kind.Lucky ? chainTurn * Quaternion.Euler(0f, 0f, sag) : chainTurn;
            }
            Hang(0f);
        }

        // The lock where it hangs now (tilted, dropped with the chain), swung this many degrees more.
        private void Hang(float swing)
        {
            if (hangs == null) return;
            hangs.localPosition = stage == 3 && kind != Kind.Lucky ? hangsAt + Vector3.down * sagDrop : hangsAt;
            hangs.localRotation = hangsTurn * Quaternion.Euler(0f, 0f, (stage >= 2 ? Tilt : 0f) + swing);
        }

        private void Update()
        {
            if (hidden) return;
            if (stage < 0) Dress();
            if (broken)
            {
                // Its pieces are there: the look goes the same moment.
                if (pieces != null && pieces.activeInHierarchy && body != null)
                {
                    body.SetActive(false);
                    hidden = true;
                }
                return;
            }
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (settings.Knocks) Listen();
            Answer();
            float since = Time.time - rattleAt;
            if (since < RattleSeconds + dt) Hang(since < RattleSeconds ? Mathf.Sin(since * 42f) * 9f * (1f - since / RattleSeconds) : 0f);
            if (coin != null && glows.Length > 0 && glows[0].isVisible)
            {
                coinAngle = Mathf.Repeat(coinAngle + CoinTurn * dt, 360f);
                coin.localRotation = coinTurn * Quaternion.Euler(0f, coinAngle + Flip(), 0f);
            }
        }

        // ---- The knock ----

        private void Listen()
        {
            if (judgeAt >= 0f && Time.time >= judgeAt)
            {
                judgeAt = -1f;
                if (Time.time - hurtAt > HurtSeconds) Knocked();
            }
            var fists = Fist.All;
            for (int i = 0; i < fists.Count; i++)
            {
                var fist = fists[i];
                if (fist == null) continue;
                int hand = fist.IsLeftHand ? 0 : 1;
                var at = transform.InverseTransformPoint(fist.Knuckles);
                float away = at.z - fist.BallSize;
                float before = was[hand];
                was[hand] = away;
                bool inside = Mathf.Abs(at.x) < size.x && at.y > 0f && at.y < size.y;
                if (inside && away < 0.3f && SwingsIn(fist)) swungAt[hand] = Time.time;
                if (touching[hand])
                {
                    if (!inside || away > settings.KnockApart) touching[hand] = false;
                    continue;
                }
                if (away > 0f || !inside) continue;
                // It got here from the room's side just now (not a hand that was already in the door).
                touching[hand] = true;
                if (before <= 0f || before > 1f) continue;
                if (!fist.IsMadeFist || fist.IsHolding || Time.time < nextKnock || judgeAt >= 0f) continue;
                if (kit != null && !kit.IsUp(roomSet)) continue;
                if (Time.time - swungAt[hand] > SwingSeconds) continue;
                judgeAt = Time.time + JudgeSeconds;
                nextKnock = Time.time + settings.KnockEvery;
            }
        }

        // The hand moves at the door, not along it, and too softly to hurt it.
        private bool SwingsIn(Fist fist)
        {
            var velocity = fist.HandVelocity;
            if (fist.transform.parent != null) velocity = fist.transform.parent.TransformDirection(velocity);
            float into = -Vector3.Dot(velocity, transform.forward);
            return into >= settings.KnockSpeed && into >= velocity.magnitude * 0.5f
                && hits != null && HitSettings.Shared.Evaluate(velocity.magnitude / hits.Toughness).Damage <= 0f;
        }

        private void Knocked()
        {
            Voice.Say(settings.Tick, Middle, settings.TickVolume);
            answerAt = Time.time + settings.AnswerAfter;
            played = 0;
            Answers++;
        }

        /// <summary>Answers as to a knock (for tests; the hands do it in the game).</summary>
        public void KnockForTest() => Knocked();

        // ---- The answer ----

        private void Answer()
        {
            if (answerAt < 0f) return;
            float t = Time.time - answerAt;
            if (t < 0f) return;
            var answer = settings.AnswerOf(kind);
            while (answer != null && played < answer.notes.Length && t >= answer.notes[played].after)
            {
                Voice.Say(answer.notes[played].clip, Middle, answer.notes[played].volume);
                played++;
            }
            if (t >= AnswerSeconds)
            {
                Quiet(false);
                return;
            }
            // Two warm beats for the rooms that knock back, one swell for the others.
            float k = kind == Kind.Forgotten || kind == Kind.Royal
                ? Mathf.Max(Beat(t, 0f), Beat(t, 0.24f))
                : Mathf.Sin(Mathf.PI * t / AnswerSeconds);
            if (kind != Kind.Lucky) Glow(k);
            if (kind == Kind.Forgotten || kind == Kind.Royal) Hang(Mathf.Sin(t * 38f) * 4f * k);
            if (roll != null) roll.localRotation = rollTurn * Quaternion.Euler(Mathf.Sin(t * 26f) * 16f * (1f - t / AnswerSeconds), 0f, 0f);
            // The arrows slip down a little and come back.
            if (chevrons != null) chevrons.localPosition = chevronsAt + Vector3.down * (0.022f * k);
        }

        private static float Beat(float t, float at) => t < at ? 0f : Mathf.Exp(-(t - at) * 7f) * Mathf.Clamp01((t - at) * 40f);

        // The coin's flip on a knock: one and a half turns, quick and then slower, so the other face ends up showing.
        private float Flip()
        {
            if (answerAt < 0f) return 0f;
            float t = Mathf.Clamp01((Time.time - answerAt) / AnswerSeconds);
            return 540f * (1f - (1f - t) * (1f - t) * (1f - t));
        }

        private void Glow(float k)
        {
            block ??= new MaterialPropertyBlock();
            block.Clear();
            block.SetColor(EmissionColor, emission * (1f + settings.Glow * k));
            foreach (var r in glows)
                if (r != null) r.SetPropertyBlock(block);
            glowing = true;
        }

        // No knock, no answer: everything where it was.
        private void Quiet(bool hush = true)
        {
            if (answerAt >= 0f)
            {
                if (coin != null) coinAngle = Mathf.Repeat(coinAngle + Flip(), 360f);
                if (hush) Voice.Hush();
                answerAt = -1f;
            }
            judgeAt = -1f;
            if (glowing)
            {
                foreach (var r in glows)
                    if (r != null) r.SetPropertyBlock(null);
                glowing = false;
            }
            if (roll != null) roll.localRotation = rollTurn;
            if (chevrons != null) chevrons.localPosition = chevronsAt;
            if (stage >= 0) Hang(0f);
        }

        // One speaker for every door, kept (a door that breaks takes its own with it).
        private static class Voice
        {
            private static AudioSource speaker;

            public static void Say(AudioClip clip, Vector3 at, float volume)
            {
                if (clip == null || volume <= 0f) return;
                if (speaker == null)
                {
                    speaker = new GameObject("Castle Door Voice").AddComponent<AudioSource>();
                    speaker.playOnAwake = false;
                    speaker.spatialBlend = 1f;
                    speaker.minDistance = 1f;
                    speaker.maxDistance = 14f;
                    speaker.dopplerLevel = 0f;
                }
                speaker.transform.position = at;
                speaker.PlayOneShot(clip, volume);
            }

            public static void Hush()
            {
                if (speaker != null) speaker.Stop();
            }
        }
    }
}
