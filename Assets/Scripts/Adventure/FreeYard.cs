using System;
using System.Collections.Generic;
using Game.Bonus;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Adventure
{
    /// <summary>
    /// A Free Play game of its own making (the archery range, the gallery, the kitchen toss, the yard, the bag): played against
    /// the clock, or for as long as the player likes. A board stands at its side with the score, the best and DONE, so the way
    /// out is always a press away.
    /// </summary>
    public abstract class YardGame : FreeGame
    {
        /// <summary>Seconds it lasts; 0: until DONE.</summary>
        protected float seconds;
        protected int points;
        private float from = -1f, nextSay;
        private bool finished;
        private ChoiceBoard side;
        private Vector3 sideAt;
        private string best;
        private readonly List<FreePop> pops = new();

        protected AdventureSettings.Games Set => AdventureSettings.I.games;

        /// <summary>It's under way (its clock runs).</summary>
        protected bool Running => from >= 0f && !finished;
        protected float Elapsed => from < 0f ? 0f : Time.time - from;
        protected float Left => seconds <= 0f ? 0f : Mathf.Max(0f, seconds - Elapsed);

        public override bool Over => finished || (seconds > 0f && from >= 0f && Elapsed >= seconds);
        public override bool Endless => seconds <= 0f;
        public override int Score => points;

        /// <summary>What the side board says while it's played.</summary>
        protected abstract string Now { get; }
        /// <summary>One more button on the side board ("STACK IT AGAIN"), or null.</summary>
        protected virtual string More => null;
        protected virtual void OnMore() { }

        /// <summary>Starts the clock and puts the side board up: Side metres to the right (left: below 0) of the player.</summary>
        protected void Go(Vector3 board)
        {
            from = Time.time;
            sideAt = board;
        }

        public override void Tick()
        {
            if (!Running || Over)
            {
                if (side != null && Over) side.Close();
                return;
            }
            if (side == null && !ChoiceBoard.IsOpen && !Menus.PauseMenu.IsPaused)
            {
                best = FreePlayBests.Best(BestKey) is int b && Scored ? "BEST " + FreePlayBests.Say(A, b) : "";
                var choices = new List<ChoiceBoard.Choice>();
                if (More != null) choices.Add(new ChoiceBoard.Choice { id = "more", title = More, small = true });
                choices.Add(new ChoiceBoard.Choice { id = "done", title = "DONE", small = true });
                side = ChoiceBoard.Open(A.title, " \n ", choices, id =>
                {
                    if (id == "more")
                    {
                        OnMore();
                        return false;
                    }
                    finished = true;
                    return true;
                }, sideAt);
                nextSay = 0f;
            }
            if (side == null || Time.time < nextSay) return;
            nextSay = Time.time + 0.25f;
            side.Say(Now + (seconds > 0f ? "   TIME " + Clock(Left) : "") + (best.Length > 0 ? "\n" + best : ""));
        }

        public override void End()
        {
            if (side != null) side.Close();
            foreach (var p in pops) if (p != null) Object.Destroy(p.gameObject);
            pops.Clear();
        }

        /// <summary>A word where something was hit.</summary>
        protected void Pop(Vector3 at, string word, Color colour, float size = 1f)
        {
            FreePop free = null;
            foreach (var p in pops) if (p != null && !p.Showing) free = p;
            if (free == null && pops.Count < 8) pops.Add(free = FreePop.Make());
            if (free != null) free.Show(at, word, colour, size, Head);
        }

        protected static void Sound(AudioClip clip, Vector3 at, float volume = 0.8f)
        {
            if (clip != null) TrialSound.Play(clip, at, volume);
        }

        protected static AudioClip One(AudioClip[] of) => of != null && of.Length > 0 ? of[UnityEngine.Random.Range(0, of.Length)] : null;

        protected static void Puff(Vector3 at, float size)
        {
            var puff = AdventureSettings.I.games.puff;
            if (puff != null) EffectPool.Play(puff, at, size);
        }

        /// <summary>Only the look of a prefab, standing or by its middle, still.</summary>
        protected static ModelLook Look(GameObject prefab, Transform under, Vector3 at, float size, bool standing, float turn = 0f)
        {
            var look = ModelLook.Make(prefab, under, size, standing);
            if (look == null) return null;
            look.Turn = 0f;
            look.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, turn, 0f));
            return look;
        }
    }

    /// <summary>A short word that rises and fades where something was hit; used again.</summary>
    public class FreePop : MonoBehaviour
    {
        private const float Seconds = 0.9f;
        private RectTransform panel;
        private TMP_Text text;
        private Transform head;
        private Vector3 from;
        private float at = -9f, size;

        public bool Showing => gameObject.activeSelf;

        public static FreePop Make()
        {
            var go = new GameObject("Free Pop");
            if (FreePlay.Holder() != null) go.transform.SetParent(FreePlay.Holder(), false);
            var pop = go.AddComponent<FreePop>();
            pop.panel = WorldUI.CreatePanel("Word", 360f, 90f, 0.002f, Color.clear);
            pop.panel.SetParent(go.transform, false);
            pop.text = WorldUI.CreateText("Text", pop.panel, "", 60f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, null);
            WorldUI.Stretch(pop.text.rectTransform);
            pop.text.textWrappingMode = TextWrappingModes.NoWrap;
            go.SetActive(false);
            return pop;
        }

        public void Show(Vector3 where, string word, Color colour, float big, Transform eyes)
        {
            head = eyes;
            from = where;
            text.text = word;
            text.color = colour;
            // (As big to the eye far off as near.)
            size = 0.0011f * big * Mathf.Clamp(Vector3.Distance(where, eyes.position), 1f, 14f);
            at = Time.time;
            gameObject.SetActive(true);
            Update();
        }

        private void Update()
        {
            float t = (Time.time - at) / Seconds;
            if (t >= 1f || head == null)
            {
                gameObject.SetActive(false);
                return;
            }
            panel.position = from + Vector3.up * (t * 0.25f * size / 0.0011f * 0.3f);
            panel.rotation = Quaternion.LookRotation(panel.position - head.position);
            panel.localScale = Vector3.one * (size * Mathf.Min(1f, t * 8f));
            text.alpha = Mathf.Clamp01((1f - t) * 2.5f);
        }
    }
}
