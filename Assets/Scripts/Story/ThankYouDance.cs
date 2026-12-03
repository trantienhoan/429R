using System;
using UnityEngine;

namespace Game.Story
{
    /// <summary>
    /// The end chest's Thank You For Playing banner (Thank_You_GAME_OVER), its letters dancing to its song (user
    /// 2026-12-03: "animate those letters without rigging them ... the text dances to the beat and thanks the player
    /// properly", then "remove the rig and animate new letter for them dance livelier, funnier"). Each letter is its own
    /// piece (Tools > 429 Game > Story > Ending: Dancing Thank You Letters cut them out of the user's banner, same
    /// materials and texture, and took the rig off), moved by this script. The banner's own FSM still plays the song,
    /// shows the CONGRATULATIONS notice, flies up ("GO UP!") and ends the game; its fireworks stay.
    /// - Where: Distance metres in front of the player, past the chest, its middle Raise metres over their eyes, turned to
    ///   face them wherever they walk (upright). THANK YOU on one line, FOR PLAYING! under it (Two Lines).
    /// - The beat: the song's tempo (Beats Per Minute, First Beat = the second the beat drops after its quiet start) and
    ///   how loud it is right now (the banner's AudioSource output): louder = bigger moves. The letters wait for the drop
    ///   (Drop Level) and jump as it is heard, so the beat stays on the music even when the song starts a moment late.
    /// - The show (beats counted from the drop):
    ///   coming in: one by one the letters fall out of the sky and land with a jelly wobble; as the drop comes they
    ///   crouch, shaking, and wait for it;
    ///   0: the drop, everyone jumps high;
    ///   to Take Turns Until (8): the two lines take turns to hop, neighbours tilting opposite ways, the "!" hopping twice
    ///   as fast;
    ///   to Wave Until (16): a spin runs along the words, then a hop wave runs one way and back again;
    ///   to Bow At Beat (24): solos, each beat one letter jumps high and flips while the others lean in to watch, and
    ///   the words squeeze together and spread out;
    ///   Bow At Beat: they bow to the player; Game Over At Beat (28): THANK YOU... rockets off, flipping, and GAME OVER!
    ///   (the user's design) drops in, shuffles side to side with a spin now and then, and waves goodbye as the song
    ///   ends.
    ///   Every letter is a little different (Quirk): its hop height and timing.
    /// Moves stay small next to a letter's size, so the words read. Nothing moves the player's view.
    /// </summary>
    [DisallowMultipleComponent]
    public class ThankYouDance : MonoBehaviour
    {
        [Serializable]
        public class Letter
        {
            [Tooltip("The letter's piece (its pivot is the bottom middle of the letter).")]
            public Transform piece;
            [Tooltip("Where it sits in the user's own layout: metres, x along the words, y up (its bottom middle).")]
            public Vector3 home;
            [Tooltip("How tall the letter is, in metres (before Letter Size).")]
            public float height = 0.5f;
            [Tooltip("Which word it's in: 0 = the first.")]
            public int word;
            [NonSerialized] public Vector3 spot;
            [NonSerialized] public Renderer look;
        }

        [Header("Letters (filled in by the menu)")]
        [Tooltip("Holds the letters; placed and turned by this script.")]
        [SerializeField] private Transform holder;
        [SerializeField] private Letter[] thanks = new Letter[0];
        [SerializeField] private Letter[] gameOver = new Letter[0];

        [Header("Where")]
        [Tooltip("Metres from the player's eyes to the words (flat), at least Behind Chest past the chest.")]
        [SerializeField] private float distance = 4.5f;
        [Tooltip("Metres the words stand at least past the chest.")]
        [SerializeField] private float behindChest = 1.5f;
        [Tooltip("Metres the middle of the words is over the player's eyes.")]
        [SerializeField] private float raise = 1.2f;
        [Tooltip("THANK YOU on one line, FOR PLAYING! under it. Off: one long line, as the user made it.")]
        [SerializeField] private bool twoLines = true;
        [Tooltip("The first word of the second line (0 = THANK, 1 = YOU, 2 = FOR).")]
        [SerializeField] private int secondLineFromWord = 2;
        [Tooltip("Metres between the two lines (before Letter Size).")]
        [SerializeField] private float lineGap = 0.2f;
        [Tooltip("THANK YOU FOR PLAYING!'s letters, times the user's size (0.49 m tall).")]
        [SerializeField] private float letterSize = 0.75f;
        [Tooltip("GAME OVER!'s letters, times the user's size (0.74 m tall).")]
        [SerializeField] private float gameOverSize = 0.6f;
        [Tooltip("How fast the words turn to face the player as they walk round.")]
        [SerializeField] private float turnSpeed = 3f;

        [Header("The beat")]
        [Tooltip("Plays the song (the banner's FSM starts it as the banner appears). Its output tells how loud it is.")]
        [SerializeField] private AudioSource song;
        [Tooltip("The song's tempo (Thank_You_For_Playing_Song: 112).")]
        [SerializeField] private float beatsPerMinute = 112f;
        [Tooltip("Seconds into the song of its first big beat, where it drops after the quiet start (6.24).")]
        [SerializeField] private float firstBeat = 6.24f;
        [Tooltip("The song's length in seconds; after it the letters only sway.")]
        [SerializeField] private float songSeconds = 30f;
        [Tooltip("Seconds the moves come later (the headset's sound delay). 0 = none.")]
        [SerializeField] private float beatDelay = 0f;
        [Tooltip("How loud the song's loud part is (its output level): this loud = the biggest moves.")]
        [SerializeField] private float loudLevel = 0.14f;
        [Tooltip("Lines the beat up with the drop as it is heard (the song can start a moment late): the letters wait for a sound this loud near First Beat, then jump on it. 0 = off.")]
        [SerializeField] private float dropLevel = 0.1f;
        [Tooltip("Seconds either side of First Beat it listens for the drop. Not heard by then: it goes by the clock.")]
        [SerializeField] private float dropWindow = 1f;

        [Header("Coming in")]
        [Tooltip("Seconds into the song the first letter falls in.")]
        [SerializeField] private float popStart = 0.6f;
        [Tooltip("Seconds between letters falling in.")]
        [SerializeField] private float popGap = 0.16f;
        [Tooltip("Extra seconds between words.")]
        [SerializeField] private float wordGap = 0.3f;
        [Tooltip("Metres over its spot a letter falls in from.")]
        [SerializeField] private float dropFrom = 1.4f;
        [Tooltip("Seconds a letter takes to fall in.")]
        [SerializeField] private float fallSeconds = 0.4f;
        [Tooltip("How low they crouch, shaking, waiting for the drop (0.25 = 25% shorter).")]
        [Range(0f, 0.5f)] [SerializeField] private float crouch = 0.25f;
        [Tooltip("Seconds before the drop they start to crouch.")]
        [SerializeField] private float crouchSeconds = 1.3f;

        [Header("Dance")]
        [Tooltip("How high a letter hops on a beat, times its height.")]
        [Range(0f, 1f)] [SerializeField] private float hopHeight = 0.45f;
        [Tooltip("The jump on the drop (the first beat), times a hop.")]
        [SerializeField] private float dropJump = 2.2f;
        [Tooltip("How much a letter squashes as it lands and wobbles like jelly after (0.3 = 30% shorter).")]
        [Range(0f, 0.5f)] [SerializeField] private float jelly = 0.3f;
        [Tooltip("Degrees a letter tilts to each side.")]
        [Range(0f, 25f)] [SerializeField] private float swayDegrees = 12f;
        [Tooltip("Beats the hop wave takes to run from one end of the words to the other.")]
        [SerializeField] private float waveBeats = 0.75f;
        [Tooltip("Beats a spin takes.")]
        [SerializeField] private float spinBeats = 0.6f;
        [Tooltip("How different the letters are from each other (hop height and timing). 0 = all the same.")]
        [Range(0f, 1f)] [SerializeField] private float quirk = 0.35f;

        [Header("The show (beats counted from the drop)")]
        [Tooltip("Until this beat the two lines take turns to hop.")]
        [SerializeField] private float takeTurnsUntil = 8f;
        [Tooltip("Then a spin runs along the words and a hop wave runs one way and back, until this beat. Then solos.")]
        [SerializeField] private float waveUntil = 16f;
        [Tooltip("Solos: one letter a beat jumps this many times a hop and flips; the others lean in to watch.")]
        [SerializeField] private float soloJump = 2.2f;
        [Tooltip("Beats a solo flip takes.")]
        [SerializeField] private float flipBeats = 0.8f;
        [Tooltip("Solos: the words squeeze together and spread out by this much (0.1 = 10%).")]
        [Range(0f, 0.3f)] [SerializeField] private float squeeze = 0.1f;
        [Tooltip("The beat the letters bow to the player. -1 = no bow.")]
        [SerializeField] private float bowAtBeat = 24f;
        [Tooltip("Degrees they bow.")]
        [SerializeField] private float bowDegrees = 35f;
        [Tooltip("The beat THANK YOU FOR PLAYING! rockets off and GAME OVER! drops in (the user's design). -1 = never.")]
        [SerializeField] private float gameOverAtBeat = 28f;
        [Tooltip("GAME OVER!: metres it steps side to side.")]
        [SerializeField] private float shuffleStep = 0.12f;

        private readonly float[] samples = new float[256];
        private float songTime;
        private float energy;
        private float loudestHeard;
        private bool dropHeard;
        private Transform head;
        private Vector3 offsetFromBanner;
        private bool placed;

        // One letter's moves this frame.
        private struct Moves
        {
            public float lift, side, squeeze, sy, rx, ry, rz, flip;
            public static Moves None => new Moves { squeeze = 1f, sy = 1f };
        }

        /// <summary>Seconds into the song (for tests).</summary>
        public float SongTime => songTime;

        /// <summary>The drop was heard and the beat lined up with it (for tests).</summary>
        public bool DropHeard => dropHeard;

        /// <summary>How hard they dance now, 0-1, from the song's loudness (for tests).</summary>
        public float Energy => energy;

        /// <summary>The beat now, counted from the first big one (negative before it; for tests).</summary>
        public float Beat => (songTime - beatDelay - firstBeat) * beatsPerMinute / 60f;

        private void OnEnable()
        {
            songTime = 0f;
            energy = 0f;
            loudestHeard = 0f;
            dropHeard = false;
            placed = false;
            if (holder == null) return;
            Lay(thanks, letterSize, false);
            Lay(gameOver, gameOverSize, true);
            foreach (var l in thanks) Hide(l);
            foreach (var l in gameOver) Hide(l);
        }

        private void LateUpdate()
        {
            if (holder == null) return;
            if (!AudioListener.pause) songTime += Time.unscaledDeltaTime;
            Listen();
            Place();

            float t = songTime - beatDelay;
            // Waiting for the drop: no beat yet, so the first jump lands on the sound.
            if (Listening()) t = Mathf.Min(t, firstBeat - 0.001f);
            float beat = (t - firstBeat) * beatsPerMinute / 60f;
            float bow = BowWeight(beat);
            Dance(thanks, t, beat, bow, false);
            if (gameOverAtBeat >= 0f) Dance(gameOver, t, beat, 0f, true);
        }

        // The song's loudness now (its last few milliseconds of output), smoothed: rises fast, falls slowly. If nothing
        // is heard well after the drop (the output can't be read), the song's known shape stands in for it.
        private void Listen()
        {
            float level = 0f;
            if (song != null && song.isActiveAndEnabled)
            {
                song.GetOutputData(samples, 0);
                float sum = 0f;
                for (int i = 0; i < samples.Length; i++) sum += samples[i] * samples[i];
                level = Mathf.Sqrt(sum / samples.Length);
            }
            loudestHeard = Mathf.Max(loudestHeard, level);
            if (Listening() && songTime > firstBeat - dropWindow && level >= dropLevel)
            {
                dropHeard = true;
                songTime = firstBeat;
            }
            float target = Mathf.Clamp01(level / Mathf.Max(0.001f, loudLevel));
            if (songTime > firstBeat + 1.5f && loudestHeard < 0.002f) target = KnownLoudness(songTime);
            float rate = target > energy ? 12f : 2.5f;
            energy = Mathf.MoveTowards(energy, target, rate * Time.unscaledDeltaTime);
        }

        // Still waiting to hear the drop: on, not heard yet, and not past the window.
        private bool Listening() => dropLevel > 0f && !dropHeard && songTime < firstBeat + dropWindow;

        // Thank_You_For_Playing_Song's shape: a quiet start, loud from the drop to ~24 s, then fading to its end at ~28 s.
        private float KnownLoudness(float t)
        {
            if (t < firstBeat) return 0.1f;
            if (t < 24f) return 1f;
            return Mathf.Lerp(1f, 0.15f, (t - 24f) / 4f);
        }

        // Once: past the chest, Distance from the player's eyes, its middle Raise over them. Every frame: it rides along
        // with the banner (it flies up at the end) and turns to face the player, upright.
        private void Place()
        {
            if (head == null && Camera.main != null) head = Camera.main.transform;
            var bannerAt = transform.position;
            if (!placed)
            {
                placed = true;
                var eyes = head != null ? head.position : bannerAt - Vector3.forward * distance;
                var away = bannerAt - eyes;
                away.y = 0f;
                if (away.sqrMagnitude < 0.01f && head != null) away = Vector3.ProjectOnPlane(head.forward, Vector3.up);
                if (away.sqrMagnitude < 0.0001f) away = Vector3.forward;
                float far = Mathf.Max(distance, away.magnitude + behindChest);
                var spot = new Vector3(eyes.x, eyes.y + raise, eyes.z) + away.normalized * far;
                offsetFromBanner = spot - bannerAt;
                holder.rotation = Quaternion.LookRotation(away.normalized, Vector3.up);
            }
            holder.position = bannerAt + offsetFromBanner;
            if (head == null) return;
            var look = holder.position - head.position;
            look.y = 0f;
            if (look.sqrMagnitude < 0.0001f) return;
            var want = Quaternion.LookRotation(look.normalized, Vector3.up);
            holder.rotation = Quaternion.Slerp(holder.rotation, want, 1f - Mathf.Exp(-turnSpeed * Time.unscaledDeltaTime));
        }

        // The letters' spots in the holder: THANK YOU over FOR PLAYING! (or one line), the block's middle on the holder;
        // GAME OVER! on one line in the middle.
        private void Lay(Letter[] letters, float size, bool oneLine)
        {
            if (letters.Length == 0) return;
            bool split = twoLines && !oneLine;
            float h1 = 0f, h2 = 0f;
            float min1 = float.MaxValue, max1 = float.MinValue, min2 = float.MaxValue, max2 = float.MinValue;
            foreach (var l in letters)
            {
                bool second = split && l.word >= secondLineFromWord;
                float half = HalfWidth(l);
                if (second) { h2 = Mathf.Max(h2, l.height); min2 = Mathf.Min(min2, l.home.x - half); max2 = Mathf.Max(max2, l.home.x + half); }
                else { h1 = Mathf.Max(h1, l.height); min1 = Mathf.Min(min1, l.home.x - half); max1 = Mathf.Max(max1, l.home.x + half); }
            }
            bool twoUsed = split && h2 > 0f;
            float gap = twoUsed ? lineGap : 0f;
            float block = h1 + gap + h2;
            float bottom1 = twoUsed ? h2 + gap - block * 0.5f : -h1 * 0.5f;
            float bottom2 = -block * 0.5f;
            float mid1 = (min1 + max1) * 0.5f, mid2 = (min2 + max2) * 0.5f;
            foreach (var l in letters)
            {
                bool second = twoUsed && l.word >= secondLineFromWord;
                l.spot = new Vector3(l.home.x - (second ? mid2 : mid1), second ? bottom2 : bottom1, 0f) * size;
                if (l.look == null && l.piece != null) l.look = l.piece.GetComponent<Renderer>();
            }
        }

        // Half a letter's width, from its piece's mesh (pivot in the bottom middle).
        private static float HalfWidth(Letter l)
        {
            if (l.piece == null || !l.piece.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null) return 0.15f;
            return filter.sharedMesh.bounds.extents.x;
        }

        private void Dance(Letter[] letters, float t, float beat, float bow, bool isGameOver)
        {
            int n = letters.Length;
            float size = isGameOver ? gameOverSize : letterSize;
            float beatSeconds = 60f / Mathf.Max(1f, beatsPerMinute);
            float swapAt = gameOverAtBeat >= 0f ? firstBeat + gameOverAtBeat * beatSeconds : float.MaxValue;
            float now = Time.unscaledTime;
            for (int i = 0; i < n; i++)
            {
                var l = letters[i];
                if (l.piece == null) continue;
                float u = n > 1 ? i / (float)(n - 1) : 0f;
                float h = l.height * size;
                var m = Moves.None;

                // Coming in: it falls out of the sky and lands with a jelly wobble and a little bounce.
                float inAt = isGameOver
                    ? swapAt + beatSeconds + i * beatSeconds * 0.25f
                    : popStart + i * popGap + l.word * wordGap;
                float since = t - inAt;
                if (since < 0f) { Hide(l); continue; }
                float shown = Mathf.Clamp01(since / 0.08f);
                float fall = Mathf.Max(0.05f, fallSeconds);
                if (since < fall)
                {
                    float f = since / fall;
                    m.lift += dropFrom * (1f - f * f);
                    m.sy = 1f + 0.25f * f;
                }
                else
                {
                    float x = since - fall;
                    m.sy = 1f - jelly * 1.3f * Mathf.Exp(-x * 7f) * Mathf.Cos(x * 22f);
                    if (x < 0.28f) m.lift += 0.18f * h * Mathf.Sin(Mathf.PI * x / 0.28f);
                }

                // Going out (THANK YOU... at Game Over At Beat): one after another they rocket up, flipping.
                if (!isGameOver && t >= swapAt + i * 0.05f)
                {
                    float x = t - (swapAt + i * 0.05f);
                    m.lift += 2.2f * x + 5f * x * x;
                    m.flip -= 720f * x;
                    shown *= 1f - Mathf.Clamp01((x - 0.15f) / 0.35f);
                    if (shown <= 0f) { Hide(l); continue; }
                }

                // How hard it dances: with the song's loudness, never on the quiet start or after the song.
                float amp = beat >= 0f && t < songSeconds ? Mathf.Lerp(0.4f, 1f, energy) * (1f - bow) : 0f;
                if (isGameOver) amp *= Mathf.Clamp01((beat - gameOverAtBeat - 1f - n * 0.25f) / 1.5f);

                float q1 = Quirk(i, isGameOver ? 11 : 1), q2 = Quirk(i, isGameOver ? 12 : 2);
                float hopK = 1f + quirk * (q1 - 0.5f) * 1.2f;
                float b = beat - quirk * (q2 - 0.5f) * 0.25f;

                if (beat < 0f)
                {
                    // Waiting: a gentle bob, then crouching lower and lower, shaking, until the drop.
                    float c = crouchSeconds > 0f ? Mathf.SmoothStep(0f, 1f, (t - (firstBeat - crouchSeconds)) / crouchSeconds) : 0f;
                    if (since < fall + 0.3f) c = 0f;
                    m.lift += (1f - c) * 0.04f * h * (0.5f + 0.5f * Mathf.Sin(t * 3.5f + u * 3f));
                    m.rz += (1f - c) * 3f * Mathf.Sin(t * 1.7f + u * 2.5f) + c * 4f * Mathf.Sin(now * 47f + i * 1.9f);
                    m.sy *= 1f - crouch * c;
                }
                else if (amp > 0f)
                {
                    if (isGameOver) GameOverMoves(ref m, i, n, h, hopK, b, amp);
                    else ThanksMoves(ref m, l, i, n, u, h, hopK, b, amp);
                }

                if (bow > 0f)
                {
                    float fromMiddle = Mathf.Abs(u - 0.5f) * 2f;
                    float lean = Mathf.Clamp01(bow * 1.3f - fromMiddle * 0.3f);
                    m.rx -= bowDegrees * lean;
                    // A shy wiggle while they're down.
                    m.rz += 4f * Mathf.Clamp01(bow * 2f - 1f) * Mathf.Sin(now * 9f + i * 1.3f);
                }

                // As the song ends GAME OVER! waves goodbye (sways slowly from side to side).
                if (isGameOver)
                {
                    float bye = Mathf.Clamp01((t - (songSeconds - 3f)) / 1.5f);
                    m.rz += bye * 12f * Mathf.Sin(now * 4f + u * 1.5f);
                }

                float sy = Mathf.Max(0.5f, m.sy);
                float sx = 1f / Mathf.Sqrt(sy);
                var scale = new Vector3(sx, sy, sx) * (size * shown);
                var rest = Quaternion.Euler(m.rx, m.ry, m.rz);
                var flip = Quaternion.Euler(m.flip, 0f, 0f);
                // A flip turns round the letter's middle; tilts, spins and the bow round its bottom.
                var middle = Vector3.up * (l.height * 0.5f * scale.y);
                var at = new Vector3(l.spot.x * m.squeeze + m.side, l.spot.y + m.lift, l.spot.z) + rest * (middle - flip * middle);
                Show(l, at, rest * flip, scale);
            }
        }

        // THANK YOU FOR PLAYING! after the drop. b = the beat (this letter's own timing), amp = how hard.
        private void ThanksMoves(ref Moves m, Letter l, int i, int n, float u, float h, float hopK, float b, float amp)
        {
            int bi = Mathf.FloorToInt(b);
            float p = b - bi;
            float hop = hopHeight * h * hopK * amp;
            bool secondLine = twoLines && l.word >= secondLineFromWord;
            bool cheeky = i == n - 1;

            if (b < 1f)
            {
                // The drop: everyone jumps high, neighbours flinging out to opposite sides.
                m.lift += hop * dropJump * Hop(p);
                m.sy *= Jelly(p, jelly * amp * 1.3f);
                m.rz += swayDegrees * 1.3f * amp * (i % 2 == 0 ? 1f : -1f) * Mathf.Sin(Mathf.PI * p);
            }
            else if (b < takeTurnsUntil)
            {
                // The lines take turns: FOR PLAYING! on odd beats, THANK YOU on even ones; the other line dips.
                bool mine = (bi % 2 == 1) == secondLine;
                if (mine)
                {
                    m.lift += hop * Hop(p);
                    m.sy *= Jelly(p, jelly * amp);
                }
                else m.sy *= 1f - 0.12f * amp * Mathf.Sin(Mathf.PI * p);
                // Neighbours tilt opposite ways, swapping every beat.
                m.rz += swayDegrees * amp * ((i + bi) % 2 == 0 ? 1f : -1f) * Mathf.Sin(Mathf.PI * p);
                // The "!" can't wait: it hops twice a beat.
                if (cheeky)
                {
                    float p2 = b * 2f - Mathf.Floor(b * 2f);
                    m.lift += hop * 0.6f * Hop(p2);
                }
            }
            else if (b < waveUntil || bowAtBeat < 0f || b >= bowAtBeat)
            {
                // A spin runs along the words, then a hop wave runs one way, and back the next bar.
                float wb = b - takeTurnsUntil;
                if (wb >= waveUntil - takeTurnsUntil) wb %= 8f;
                int bar = Mathf.FloorToInt(wb / 4f);
                float at = bar % 2 == 0 ? u : 1f - u;
                float lb = b - at * waveBeats;
                int lbi = Mathf.FloorToInt(lb);
                float lp = lb - lbi;
                float accent = lbi % 2 == 0 ? 1.25f : 0.85f;
                m.lift += hop * accent * Hop(lp);
                m.sy *= Jelly(lp, jelly * amp);
                m.rz += swayDegrees * amp * Mathf.Sin(Mathf.PI * lb);
                float sb = wb - u * 1.5f;
                if (sb >= 0f && sb < spinBeats) m.ry = 360f * Mathf.SmoothStep(0f, 1f, sb / spinBeats);
                float sb2 = wb - 4f - (1f - u) * 1.5f;
                if (sb2 >= 0f && sb2 < spinBeats) m.ry = -360f * Mathf.SmoothStep(0f, 1f, sb2 / spinBeats);
                if (cheeky)
                {
                    float p2 = b * 2f - Mathf.Floor(b * 2f);
                    m.lift += hop * 0.4f * Hop(p2);
                }
            }
            else
            {
                // Solos: each beat one letter jumps high and flips; the rest groove and lean in to watch it.
                float sb = b - waveUntil;
                int k = Mathf.FloorToInt(sb);
                float sp = sb - k;
                int soloist = SoloOf(k, n);
                m.lift += hop * 0.35f * Hop(sp);
                m.sy *= Jelly(sp, jelly * amp * 0.5f);
                if (i == soloist)
                {
                    m.lift += hop * soloJump * Hop(sp);
                    m.flip -= 360f * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(sp / Mathf.Max(0.1f, flipBeats)));
                    m.sy *= Jelly(sp, jelly * amp);
                }
                else m.rz += Mathf.Sign(i - soloist) * 9f * amp * Mathf.Sin(Mathf.PI * Mathf.Min(1f, sp * 1.2f));
                // The words squeeze together and spread out, two beats each way.
                m.squeeze = 1f + squeeze * amp * Mathf.Sin(Mathf.PI * sb * 0.5f);
            }
        }

        // GAME OVER!: a shuffle, side to side together (two beats each way), a hop every beat, a spin now and then.
        private void GameOverMoves(ref Moves m, int i, int n, float h, float hopK, float b, float amp)
        {
            int bi = Mathf.FloorToInt(b);
            float p = b - bi;
            m.side += shuffleStep * amp * Mathf.Sin(Mathf.PI * b * 0.5f);
            m.rz += -swayDegrees * amp * Mathf.Cos(Mathf.PI * b * 0.5f);
            m.lift += hopHeight * h * hopK * amp * 0.8f * Hop(p);
            m.sy *= Jelly(p, jelly * amp);
            int k = Mathf.FloorToInt(b / 4f);
            float sp = b - k * 4f;
            if (i == SoloOf(k, n) && sp < spinBeats) m.ry = 360f * Mathf.SmoothStep(0f, 1f, sp / spinBeats);
        }

        // One hop over a beat (p = 0..1): up and back down.
        private static float Hop(float p) => 4f * p * (1f - p);

        // Squash and stretch over a hop: squashed as it lands (p = 0), wobbling back like jelly, stretched as it flies
        // fast (taking off and coming down), round at the top.
        private static float Jelly(float p, float s)
        {
            float settle = Mathf.Exp(-p * 6f);
            return 1f - s * settle * Mathf.Cos(p * Mathf.PI * 5f) + 0.3f * s * Mathf.Abs(Mathf.Cos(Mathf.PI * p)) * (1f - settle);
        }

        // Which letter has the solo on the k-th beat: every letter in turn, spread over the words.
        private static int SoloOf(int k, int n)
        {
            if (n <= 1) return 0;
            int stride = n % 7 == 0 ? 5 : 7;
            return ((k * stride + 3) % n + n) % n;
        }

        // A letter's own quirk, 0-1, the same every time.
        private static float Quirk(int i, int salt)
        {
            uint h = (uint)(i + 1) * 2654435761u ^ (uint)salt * 40503u;
            h ^= h >> 15;
            h *= 2246822519u;
            h ^= h >> 13;
            return (h & 0xFFFFu) / 65535f;
        }

        // The bow: down over 1.5 beats from Bow At Beat (from the middle out), held 1 beat, up over 1.5 beats.
        private float BowWeight(float beat)
        {
            if (bowAtBeat < 0f) return 0f;
            float b = beat - bowAtBeat;
            if (b <= 0f || b >= 4f) return 0f;
            if (b < 1.5f) return Mathf.SmoothStep(0f, 1f, b / 1.5f);
            if (b < 2.5f) return 1f;
            return Mathf.SmoothStep(1f, 0f, (b - 2.5f) / 1.5f);
        }

        private static void Hide(Letter l)
        {
            if (l.look != null && l.look.enabled) l.look.enabled = false;
        }

        private static void Show(Letter l, Vector3 at, Quaternion turn, Vector3 scale)
        {
            if (l.piece == null) return;
            if (scale.y <= 0.001f) { Hide(l); return; }
            if (l.look != null && !l.look.enabled) l.look.enabled = true;
            l.piece.localPosition = at;
            l.piece.localRotation = turn;
            l.piece.localScale = scale;
        }

#if UNITY_EDITOR
        /// <summary>For the menu: the letters and the song.</summary>
        public void SetLetters(Transform holder, Letter[] thanks, Letter[] gameOver, AudioSource song)
        {
            this.holder = holder;
            this.thanks = thanks;
            this.gameOver = gameOver;
            this.song = song;
        }
#endif
    }
}
