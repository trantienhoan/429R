using System.Collections;
using System.Collections.Generic;
using Game.Bonus;
using Game.Combat;
using Game.Dreamland;
using Game.Menus;
using Game.Saving;
using Game.VFX;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.FaceWorkshop
{
    /// <summary>
    /// The fight against the snowman the player drew (docs/429-Face-Workshop.md P2): the campaign's own snowman (Pumpkin
    /// Boxer) with its own fighting and tuning, one round, the drawn face on from its first snowball to its bow. Each time
    /// he's knocked down he comes back quicker and trickier, as in the sparring's next round; his stamina and how near he is
    /// to going down are over his head, and his punches hurt (user 2026-12-27: "the boxing match ends too fast, I can't
    /// feel anything"). Nothing of it counts: from here to the last results Practice is on (nothing earned, lost or
    /// saved), the health he takes comes back, no candies pour out, no K.O. is told to the achievements. It ends by itself
    /// when the game moves on, the player walks off or leaves from the pause menu; whatever ends it, Finish puts
    /// everything back, and only once.
    /// </summary>
    [DisallowMultipleComponent]
    public class FaceBout : MonoBehaviour
    {
        public enum Step { Coming, Ready, Round, Ending, Results, Over }

        public static FaceBout Running { get; private set; }

        private static readonly Color Gold = new(1f, 0.82f, 0.25f, 1f), Pale = new(1f, 1f, 1f, 1f), Red = new(1f, 0.35f, 0.25f, 1f);
        // His stamina's bars, by level (as in the sparring).
        private static readonly Color[] LevelColours = { new(0.55f, 1f, 0.42f, 1f), new(1f, 0.62f, 0.15f, 1f), new(1f, 0.24f, 0.2f, 1f) };
        // Music this long or longer that's playing is muted meanwhile (as Sparring Round does).
        private const float OtherMusicLength = 30f;

        private FaceWorkshopSettings settings;
        private FaceBooth booth;
        private PumpkinBoxer man;
        private GameObject ring;
        private Light lamp;
        private TextMeshPro board;
        private string boardText, metersShown;
        private AudioSource song;
        private readonly List<AudioSource> hushed = new();
        private readonly DreamSuspend asleep = new();
        private float nextHush, healthWas;
        private int lastTick, downs, bouts;
        private string before;
        private bool finished, hidden, resultsHidden;
        private FaceAction choice;
        private Vector3 middle;
        private PauseMenu menu;
        private Button leave;

        public Step Now { get; private set; } = Step.Coming;
        public PumpkinBoxer Man => man;
        public FaceHead Face { get; private set; }
        public FaceReactions Reactions { get; private set; }
        public float TimeLeft { get; private set; }
        public bool KnockedOut { get; private set; }
        public int Bouts => bouts;
        /// <summary>How the last one ended, and what differed in the campaign after it (empty: nothing).</summary>
        public static string LastResult { get; private set; } = "";
        public static string LastDifference { get; private set; } = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Running = null;
            LastResult = LastDifference = "";
        }

        /// <summary>The fight starts, where the booth stands.</summary>
        public static FaceBout Begin(FaceBooth at)
        {
            if (Running != null || at == null || FaceWorkshopSettings.Instance.Boxer == null) return null;
            var it = new GameObject("Face Workshop Fight").AddComponent<FaceBout>();
            it.booth = at;
            return it;
        }

        private void Awake()
        {
            Running = this;
            settings = FaceWorkshopSettings.Instance;
            PauseMenu.PauseChanged += OnPause;
        }

        private void Start()
        {
            // The campaign as it is now goes to its file first; then nothing more is written till this is over.
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.SaveIfChanged();
                before = SaveManager.Instance.Snapshot();
            }
            Practice.Begin();
            PlayerBoosts.TryGetHealth(out healthWas);
            // The start pumpkin's 5-minute boss waits.
            foreach (var fsm in FindObjectsByType<PlayMakerFSM>(FindObjectsSortMode.None))
                if (fsm.FsmName == "Wait and Transform") asleep.Off(fsm);
            // Nobody boxes with bare hands: the Boxing pair, only lent. (Before the stats go to level 0, and given back after
            // they return: else its punches would be told as newly learnt.)
            if (!Gloves.Has && Gloves.Kinds != null) Gloves.Lend(Gloves.Find("Boxing"), this);
            gameObject.AddComponent<Game.Leveling.SpecialStageStats>();
            booth.ResultChosen += OnChosen;
            StartCoroutine(Run());
        }

        private void OnChosen(FaceAction what)
        {
            if (Now == Step.Results) choice = what;
        }

        // ------------------------------------------------------------------------------------------------ the evening

        private IEnumerator Run()
        {
            booth.Fold(true);
            while (booth != null && !booth.IsFolded) yield return null;
            while (true)
            {
                yield return Bout();
                choice = FaceAction.None;
                Now = Step.Results;
                ShowResults();
                for (float t = 0f; t < settings.resultSeconds && choice == FaceAction.None; t += Time.deltaTime) yield return null;
                if (booth != null) booth.HideResults();
                if (choice != FaceAction.Rematch) break;
                yield return new WaitForSeconds(0.2f);
            }
            Finish(choice == FaceAction.EditFace ? "edit" : "left");
        }

        private IEnumerator Bout()
        {
            Now = Step.Coming;
            KnockedOut = false;
            downs = 0;
            bouts++;
            // Where the board stood, but never on top of the player.
            var spot = booth.transform.position;
            var eyes = DreamHands.Head;
            var from = eyes != null ? new Vector3(eyes.position.x, spot.y, eyes.position.z) : spot - booth.transform.forward * settings.comeAt;
            var way = spot - from;
            if (way.sqrMagnitude < 0.01f) way = booth.transform.forward;
            way.Normalize();
            spot = from + way * settings.comeAt;
            middle = Vector3.Lerp(from, spot, 0.5f);

            man = Instantiate(settings.Boxer, spot, Quaternion.identity);
            man.name = "Drawn Snowman";
            man.Difficulty = booth.FightLevel;
            // (As every other fight: Hard and Expert take more to go down. It was forgotten here, so Expert fell like Easy.)
            man.DazeTimes = man.DazeTimesFor(booth.FightLevel) * settings.tougher;
            man.SizeTimes = booth.FightSize;
            man.Teach = StageTrials.I.sparring;
            // The face first, so its head already wears it as it drops in.
            var head = man.transform.Find("Body/Head");
            Face = FaceHead.Wear(head != null ? head.gameObject : man.gameObject, booth.board.Look);
            if (Face == null) Debug.LogWarning("[Face Workshop] The snowman has no face to draw on: he fights with his own (Tools > 429 Game > Face Workshop > Check).");
            else if (settings.reactions) Reactions = FaceReactions.On(Face, man);
            if (settings.puff != null) EffectPool.Play(settings.puff, spot + Vector3.up * 0.6f, settings.puffSize * 2f);
            Play(settings.rise, spot, 1f);
            man.KnockedDown += OnKnockedDown;
            man.PunchEnded += OnPunchEnded;
            man.Begin(spot, -way);
            MakeRing(-way);
            MakeLamp(from, way);
            MakeBoard();
            Say(booth.FightName, Gold);
            while (man != null && !man.Ready) yield return null;
            if (man == null) yield break;

            // Touch gloves, or fists up, or the first punch rings the bell.
            Now = Step.Ready;
            GuardShield.Clear();
            var trial = StageTrials.I.sparring;
            man.OfferGlove = trial.gloveTouch;
            Say((trial.gloveTouch ? "TOUCH GLOVES!\nTHEN " : "") + "FISTS UP!", Gold);
            for (float waited = 0f; waited < settings.startAfter; waited += Time.deltaTime)
            {
                if (man == null || man.Touched > 0 || (GuardShield.Up && (!man.OfferGlove || waited >= trial.gloveTouchSeconds))) break;
                if (man.TouchedOffer())
                {
                    man.OfferGlove = false;
                    yield return new WaitForSeconds(0.35f);
                    break;
                }
                yield return null;
            }
            if (man == null) yield break;
            man.OfferGlove = false;

            Now = Step.Round;
            man.Round = 1;
            // (Fresh for every bout; their own health comes back when it's all over.)
            if (settings.punchesHurt > 0f) PlayerBoosts.HealToFull();
            Play(settings.bell, man.HeadPoint, settings.bellVolume);
            StartMusic();
            // (Grown to the player standing up, if they were bent over when he was built; never smaller.)
            man.Fit(false, true);
            man.Fighting = true;
            lastTick = -1;
            metersShown = null;
            for (TimeLeft = settings.roundSeconds; TimeLeft > 0f; TimeLeft -= Time.deltaTime)
            {
                if (man == null) yield break;
                if (settings.koKnockdowns > 0 && downs >= settings.koKnockdowns)
                {
                    KnockedOut = true;
                    break;
                }
                // (Up again: his next round.)
                if (!man.IsDown && man.Round != downs + 1) man.Round = downs + 1;
                int whole = Mathf.CeilToInt(TimeLeft);
                string meters = man.Meters(LevelColours[Mathf.Clamp((int)man.Difficulty, 0, 2)], downs, settings.koKnockdowns);
                if (whole != lastTick || !ReferenceEquals(meters, metersShown))
                {
                    // (Once a second, or when his meters change: nothing made in between.)
                    if (whole != lastTick && whole is <= 5 and > 0) Play(settings.tick, man.HeadPoint, 0.6f);
                    lastTick = whole;
                    metersShown = meters;
                    Say(booth.FightName + "\n" + whole / 60 + ":" + (whole % 60).ToString("00") + meters, whole <= 5 ? Red : Pale);
                }
                if (song != null && Time.unscaledTime >= nextHush) Hush();
                yield return null;
            }
            TimeLeft = 0f;
            Now = Step.Ending;
            man.Fighting = false;
            if (KnockedOut)
            {
                Say("K.O.!", Gold);
                for (int i = 0; i < 3; i++)
                {
                    Play(settings.endBell != null ? settings.endBell : settings.bell, man.HeadPoint, settings.bellVolume);
                    yield return new WaitForSeconds(0.28f);
                }
                yield return new WaitForSeconds(0.7f);
            }
            else Play(settings.endBell, man.HeadPoint, settings.bellVolume);
            StartCoroutine(FadeMusic(1.2f));
            // (He bows standing.)
            for (float t = 0f; t < 4f && man != null && man.IsDown; t += Time.deltaTime) yield return null;
            Hits = man != null ? man.HeadHits : 0;
            Downs = man != null ? man.Knockdowns : 0;
            if (man != null) yield return man.Leave();
            ClearRound();
        }

        public int Hits { get; private set; }
        public int Downs { get; private set; }

        private void OnKnockedDown(int total)
        {
            if (Now == Step.Round) downs++;
        }

        // His punch landed on the player: it hurts, as in the living room's sparring (its numbers), never below 1.
        private void OnPunchEnded(PumpkinBoxer.Move move, PumpkinBoxer.Outcome outcome)
        {
            if (Now != Step.Round || man == null || outcome != PumpkinBoxer.Outcome.Hit || Checkpoints.IsDying) return;
            if (!PlayerBoosts.TryGetHealth(out float health)) return;
            bool heavy = move == PumpkinBoxer.Move.Haymaker;
            float share = settings.punchesHurt * (heavy ? 0.5f : move == PumpkinBoxer.Move.Jab ? 1f : 1.5f) * (man.LastPower ? 1.5f : 1f) *
                          (man.Difficulty switch { PumpkinBoxer.Level.Easy => 1f, PumpkinBoxer.Level.Hard => 1.25f, _ => 1.5f });
            float room = health - 1f, most = (heavy ? 50f : 9f) * share;
            if (room <= 0f || share <= 0f) return;
            if (most > room) share *= room / most;
            Game.Combat.PlayerDamageShare.Next(share);
            Game.Weapons.Blast.SendToPlayer(heavy ? "DamageHeavy" : "Damage");
        }

        private void ShowResults()
        {
            var eyes = DreamHands.Head;
            if (booth == null || eyes == null) return;
            var flat = Vector3.ProjectOnPlane(eyes.forward, Vector3.up);
            flat = flat.sqrMagnitude > 0.01f ? flat.normalized : booth.transform.forward;
            var at = eyes.position + flat * 1.05f + Vector3.down * 0.12f;
            booth.ShowResults((KnockedOut ? "K.O.!\n" : "TIME!\n") + "<size=55%>" + booth.FightName + ", " + booth.LevelName +
                              "\nHITS " + Hits + "    KNOCKDOWNS " + Downs + "</size>", at, Quaternion.LookRotation(flat, Vector3.up));
        }

        // What one bout made.
        private void ClearRound()
        {
            if (man != null)
            {
                man.KnockedDown -= OnKnockedDown;
                man.PunchEnded -= OnPunchEnded;
                Destroy(man.gameObject);
            }
            man = null;
            Face = null;
            Reactions = null;
            if (board != null)
            {
                // (Its outline gave it a material of its own, which nobody else throws away.)
                Destroy(board.fontMaterial);
                Destroy(board.gameObject);
            }
            board = null;
            boardText = null;
            if (ring != null) Destroy(ring);
            ring = null;
            if (lamp != null) Destroy(lamp.gameObject);
            lamp = null;
        }

        // ------------------------------------------------------------------------------------------------ when it's over

        /// <summary>Over now, whatever it was doing (left, walked off, the game moved on).</summary>
        public void Stop(string why)
        {
            if (finished) return;
            StopAllCoroutines();
            if (booth != null) booth.HideResults();
            Finish(why);
        }

        private void Update()
        {
            if (finished) return;
            var head = DreamHands.Head;
            if (Checkpoints.IsDying || Game.Enemies.BoxBomb.IsPlayerDown) Stop("the player is down");
            else if (booth == null) Stop("the booth is gone");
            else if (head != null && Now != Step.Coming && DreamHands.Flat(head.position, middle) > settings.leaveAt) Stop("walked off");
        }

        private void LateUpdate()
        {
            if (board == null || man == null) return;
            var t = board.transform;
            // (The words grow upwards from here: two lines or four, his hat stays free.)
            t.position = man.Above(settings.boardAbove);
            var eyes = DreamHands.Head;
            if (eyes != null && (t.position - eyes.position).sqrMagnitude > 0.0001f) t.rotation = Quaternion.LookRotation(t.position - eyes.position, Vector3.up);
        }

        private void Finish(string how)
        {
            if (finished) return;
            finished = true;
            Now = Step.Over;
            // (Whatever goes wrong while things are put back, the game must save again afterwards.)
            try { PutBack(how); }
            catch (System.Exception e) { Debug.LogException(e, this); }
            finally { Practice.End(); }
            if (LastDifference.Length > 0) Debug.LogWarning("[Face Workshop] Something of the campaign is different after the fight: " + LastDifference);
            if (booth != null)
            {
                booth.ResultChosen -= OnChosen;
                booth.Fold(false);
            }
            if (Running == this) Running = null;
            Destroy(gameObject);
        }

        private void PutBack(string how)
        {
            PauseMenu.PauseChanged -= OnPause;
            if (leave != null) Destroy(leave.gameObject);
            ClearRound();
            if (song != null) song.Stop();
            Unhush();
            GuardShield.Clear();
            // (Their own stats before their own health: the health cap comes with them.)
            if (TryGetComponent<Game.Leveling.SpecialStageStats>(out var stats)) stats.enabled = false;
            if (PlayerBoosts.TryGetHealth(out float health) && Mathf.Abs(health - healthWas) > 0.01f) PlayerBoosts.SetHealth(healthWas);
            Gloves.GiveBack(this, false);
            asleep.Restore();
            LastDifference = Compare();
            LastResult = $"{how}; {bouts} bouts, last: hits {Hits}, knockdowns {Downs}{(KnockedOut ? ", K.O." : "")}";
        }

        private void OnDestroy()
        {
            // The scene goes in the middle of it (Re-Dream, quit): nothing was written, and nothing stays behind.
            Finish("the scene went");
            if (Running == this) Running = null;
        }

        private string Compare()
        {
            if (before == null || SaveManager.Instance == null) return "";
            string text = "";
            var a = before.Split('\n');
            var b = SaveManager.Instance.Snapshot().Split('\n');
            for (int i = 0; i < Mathf.Max(a.Length, b.Length) && text.Length < 400; i++)
            {
                string x = i < a.Length ? a[i].Trim() : "-", y = i < b.Length ? b[i].Trim() : "-";
                if (x != y) text += x + " -> " + y + "; ";
            }
            before = null;
            return text;
        }

        // ------------------------------------------------------------------------------------------------ paused

        // The pause menu opens where the snowman stands: he's hidden while it's up (never switched off, that would stop
        // him), and the menu has one more button.
        private void OnPause()
        {
            bool paused = PauseMenu.IsPaused;
            if (hidden != paused)
            {
                hidden = paused;
                if (man != null)
                    foreach (var r in man.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = paused;
                if (board != null) board.renderer.forceRenderingOff = paused;
                if (booth != null && booth.results != null)
                {
                    if (paused) resultsHidden = booth.results.activeSelf;
                    if (resultsHidden) booth.results.SetActive(!paused);
                }
            }
            if (paused && leave == null)
            {
                menu = FindAnyObjectByType<PauseMenu>(FindObjectsInactive.Include);
                if (menu != null) leave = menu.ExtraButton("Leave the Fight", new Color(0.8f, 0.3f, 0.25f, 1f), FromMenu);
            }
            if (leave != null) leave.gameObject.SetActive(paused);
        }

        public void FromMenu()
        {
            if (menu != null) menu.Resume();
            Stop("left from the menu");
        }

        // ------------------------------------------------------------------------------------------------ ring, board, sound

        private void MakeRing(Vector3 facing)
        {
            // (The Christmas ring with its lights: only while the game is dressed for it.)
            if (settings.ring == null || !Themes.ThemeState.Is(Themes.ThemeState.Christmas)) return;
            ring = Instantiate(settings.ring, middle, Quaternion.LookRotation(facing, Vector3.up));
            ring.name = "Face Workshop Ring";
            if (!ring.TryGetComponent(out SparringRingKeepIn keepIn)) keepIn = ring.AddComponent<SparringRingKeepIn>();
            keepIn.man = man.transform;
            StartCoroutine(Grow(ring.transform));
        }

        // The booth's own lamp is folded away: this one, from over the player's shoulder, shows the face they drew.
        private void MakeLamp(Vector3 from, Vector3 way)
        {
            if (settings.fightLight <= 0f) return;
            lamp = new GameObject("Face Workshop Lamp").AddComponent<Light>();
            lamp.transform.SetParent(transform, false);
            lamp.transform.position = from + way * 0.25f + Vector3.Cross(Vector3.up, way) * 0.9f + Vector3.up * 2.4f;
            lamp.type = LightType.Point;
            lamp.color = new Color(1f, 0.9f, 0.76f);
            lamp.range = 5f;
            lamp.intensity = settings.fightLight;
            lamp.shadows = LightShadows.None;
        }

        private static IEnumerator Grow(Transform t)
        {
            var full = t.localScale;
            for (float s = 0f; s < 0.5f && t != null; s += Time.deltaTime)
            {
                float u = s / 0.5f;
                t.localScale = new Vector3(full.x, full.y * Mathf.Max(0.01f, u * u * (3f - 2f * u)), full.z);
                yield return null;
            }
            if (t != null) t.localScale = full;
        }

        private void MakeBoard()
        {
            var go = new GameObject("Face Workshop Board");
            go.transform.SetParent(transform, false);
            board = go.AddComponent<TextMeshPro>();
            if (settings.font != null) board.font = settings.font;
            Game.Adventure.KnightSkin.Letters(board);
            board.fontSize = 6f;
            board.alignment = TextAlignmentOptions.Bottom;
            board.rectTransform.pivot = new Vector2(0.5f, 0f);
            board.outlineWidth = 0.2f;
            board.outlineColor = new Color32(30, 10, 40, 255);
            board.rectTransform.sizeDelta = new Vector2(16f, 4f);
            go.transform.localScale = Vector3.one * 0.1f;
        }

        private void Say(string words, Color colour)
        {
            if (board == null) return;
            if (words != boardText) board.text = boardText = words;
            board.color = colour;
        }

        private void StartMusic()
        {
            if (settings.music.Length == 0) return;
            var pick = settings.music[Random.Range(0, settings.music.Length)];
            if (pick == null) return;
            if (song == null)
            {
                song = gameObject.AddComponent<AudioSource>();
                song.playOnAwake = false;
                song.spatialBlend = 0f;
                song.priority = 16;
            }
            song.clip = pick;
            song.loop = pick.length < settings.roundSeconds;
            song.volume = settings.musicVolume;
            Hush();
            song.Play();
            // (Its last bars end with the bell. Set once playing: a streamed song ignores it before.)
            if (pick.length - settings.roundSeconds > 0.05f) song.time = pick.length - settings.roundSeconds;
        }

        private IEnumerator FadeMusic(float seconds)
        {
            if (song != null && song.isPlaying)
            {
                float from = song.volume;
                for (float t = 0f; t < seconds && song != null; t += Time.unscaledDeltaTime)
                {
                    song.volume = from * (1f - t / seconds);
                    yield return null;
                }
                if (song != null) song.Stop();
            }
            Unhush();
        }

        private void Hush()
        {
            nextHush = Time.unscaledTime + 4f;
            // (The radios and the fights at once, by name; whatever else is long and playing below.)
            Game.Audio.PlaylistPlayer.GameSong(this);
            foreach (var s in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            {
                if (s == null || s == song || s.mute || !s.isPlaying || s.clip == null || s.clip.length < OtherMusicLength) continue;
                s.mute = true;
                hushed.Add(s);
            }
        }

        private void Unhush()
        {
            Game.Audio.PlaylistPlayer.GameSongOver(this);
            foreach (var s in hushed) if (s != null) s.mute = false;
            hushed.Clear();
        }

        private static void Play(AudioClip clip, Vector3 at, float volume)
        {
            if (clip != null && volume > 0f) AudioSource.PlayClipAtPoint(clip, at, volume);
        }
    }
}
