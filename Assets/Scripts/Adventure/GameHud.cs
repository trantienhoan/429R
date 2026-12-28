using Clover429;
using Game.Menus;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Adventure
{
    /// <summary>
    /// The one small board every gate game counts on while it's played (docs/429-All-Gates-and-Runner.md, 2026-12-25): the
    /// clock, one number, one bar and one short line, in the Clover look. A game opens it, says where it stands and sets what
    /// changed; what isn't used isn't there. It always faces the player, is out of the way while the game is paused, and
    /// makes nothing new while its numbers stay the same.
    ///     hud = GameHud.Open("ARCHERY", "HITS");  hud.At(spot);  hud.Clock(left);  hud.Count(hits);  hud.Say("Ring the bell.");
    /// The results aren't here: that's the Choice Board, and over it the Clover Coins' receipt (a game says Claim: ICoinGame).
    /// </summary>
    public class GameHud : MonoBehaviour
    {
        private const float Wide = 380f, Pad = 20f, Head = 34f, Number = 78f, Word = 24f, BarHigh = 20f, LineHigh = 27f;
        /// <summary>Metres a pixel at size 1: 0.6 m wide, read well from 2 to 5 m.</summary>
        private const float Scale = 0.0016f;
        /// <summary>The clock is red from here on (seconds).</summary>
        private const int Late = 10;

        private static readonly Color Red = new(1f, 0.42f, 0.32f, 1f);

        private RectTransform panel;
        private Image bar;
        private TMP_Text title, clock, count, word, barName, line;
        private RawImage picture;
        private float lineTop;
        private bool clockOn, countOn, barOn;
        private int lines, seconds = int.MinValue, number = int.MinValue;
        private float share = -1f, size = 1f;
        private Transform follow, eyes;
        private Vector3 above, at;
        private bool ahead, placed, held;
        private float yaw;

        /// <summary>For tests and pictures: what it says now.</summary>
        public string Words => $"{Of(title)} | {(clockOn ? Of(clock) : "-")} | {(countOn ? Of(count) + " " + Of(word) : "-")} | {(barOn ? Of(barName) + " " + share.ToString("0.00") : "-")} | {Of(line)}";
        private static string Of(TMP_Text t) => t != null ? t.text : "";

        /// <summary>
        /// Makes one. Counts: the word under its number ("HITS"), null: no number. BarName: the word before its bar, null: no bar.
        /// Lines: how many the line under it may have (0 to 3).
        /// </summary>
        public static GameHud Open(string title, string counts = null, string barName = null, bool clock = true, int lines = 1, float size = 1f)
        {
            var hud = new GameObject("Game Hud").AddComponent<GameHud>();
            var holder = FreePlay.Holder();
            if (holder != null) hud.transform.SetParent(holder, false);
            hud.clockOn = clock;
            hud.countOn = counts != null;
            hud.barOn = barName != null;
            hud.lines = Mathf.Clamp(lines, 0, 3);
            hud.size = Mathf.Max(0.2f, size);
            hud.Build(title, counts, barName);
            return hud;
        }

        // ------------------------------------------------------------------------------------------------ where

        /// <summary>It stands here (the middle of its lower edge).</summary>
        public void At(Vector3 spot)
        {
            follow = null;
            ahead = false;
            at = spot;
        }

        /// <summary>It goes along with this, this far from it (a boxer's head).</summary>
        public void Over(Transform what, Vector3 offset)
        {
            follow = what;
            above = offset;
            ahead = false;
        }

        /// <summary>It hangs under the player's view and comes along slowly (the road).</summary>
        public void Ahead()
        {
            follow = null;
            ahead = true;
            placed = false;
        }

        /// <summary>It's fixed on this (what stands by the player's heart), its lower left corner there, and turns with it.</summary>
        public void On(Transform holder, bool corner = true)
        {
            follow = null;
            ahead = false;
            held = true;
            panel.SetParent(holder, false);
            panel.pivot = corner ? Vector2.zero : new Vector2(0.5f, 0.5f);
            panel.localPosition = Vector3.zero;
            panel.localRotation = Quaternion.identity;
            foreach (var t in panel.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = holder.gameObject.layer;
        }

        // ------------------------------------------------------------------------------------------------ what it says

        public void Title(string words) => Set(title, words);

        /// <summary>Seconds, shown as 1:05. Late: red for its last ten.</summary>
        public void Clock(float left, bool late = true)
        {
            int whole = Mathf.Max(0, Mathf.CeilToInt(left));
            if (whole == seconds || clock == null) return;
            seconds = whole;
            clock.text = whole / 60 + ":" + (whole % 60).ToString("00");
            clock.color = late && whole <= Late ? Red : CloverLook.Gold;
        }

        public void Count(int n)
        {
            if (n == number || count == null) return;
            number = n;
            count.text = n.ToString();
        }

        /// <summary>The number's place taken by words ("2 / 6").</summary>
        public void Count(string words)
        {
            number = int.MinValue;
            Set(count, words);
        }

        /// <summary>The word under the number changes ("BALL LEFT").</summary>
        public void Unit(string words) => Set(word, words);

        /// <summary>0 to 1. Low: red under a quarter.</summary>
        public void Bar(float full, Color? colour = null)
        {
            full = Mathf.Clamp01(full);
            if (bar == null || Mathf.Abs(full - share) < 0.002f) return;
            share = full;
            bar.rectTransform.anchorMax = new Vector2(Mathf.Max(0.001f, full), 1f);
            bar.color = colour ?? (full < 0.25f ? Red : CloverLook.Leaf);
        }

        public void Say(string words) => Set(line, words);

        /// <summary>A small picture before the line's words (null: none).</summary>
        public void Picture(Texture of)
        {
            if (picture == null)
            {
                if (line == null) return;
                picture = new GameObject("Picture", typeof(RectTransform)).AddComponent<RawImage>();
                picture.transform.SetParent(panel, false);
                picture.gameObject.layer = panel.gameObject.layer;
                picture.raycastTarget = false;
                CloverLook.Place(picture, Wide * 0.5f - 52f, lineTop - 6f, 38f, 38f);
                picture.enabled = false;
            }
            if (of != null) picture.texture = of;
            if (picture.enabled != (of != null)) picture.enabled = of != null;
        }

        public void Close()
        {
            if (this != null) Destroy(gameObject);
        }

        // (On something else's: it isn't gone with this one.)
        private void OnDestroy()
        {
            if (held && panel != null) Destroy(panel.gameObject);
        }

        // (The same words, the same object even: nothing is drawn again.)
        private static void Set(TMP_Text to, string words)
        {
            if (to == null || ReferenceEquals(to.text, words) || to.text == words) return;
            to.text = words ?? "";
        }

        // ------------------------------------------------------------------------------------------------ building it

        private void Build(string titled, string counts, string barred)
        {
            bool numbers = clockOn || countOn;
            float high = Pad * 0.6f + Head + (numbers ? Number + (countOn ? Word - 8f : 0f) : 0f) + (barOn ? BarHigh + 10f : 0f) + lines * LineHigh + Pad * 0.8f;
            bool clover = CloverLook.On;
            panel = WorldUI.CreatePanel("Panel", Wide, high, Scale * size, clover ? Color.clear : new Color(0.07f, 0.06f, 0.12f, 0.85f));
            panel.SetParent(transform, false);
            panel.GetComponent<Canvas>().sortingOrder = 12;
            if (clover) CloverLook.Panel(panel, false, 22f);
            float top = Pad * 0.6f, inside = Wide - 2f * Pad;
            title = Text("Title", titled, true, 27f, 14f, CloverLook.LeafLight);
            CloverLook.Place(title, Pad, top, inside, Head);
            top += Head;
            if (numbers)
            {
                float half = inside * 0.5f;
                bool both = clockOn && countOn;
                if (clockOn)
                {
                    clock = Text("Clock", "0:00", true, 66f, 30f, CloverLook.Gold);
                    CloverLook.Place(clock, Pad, top, both ? half : inside, Number + (both ? Word - 8f : 0f));
                }
                if (countOn)
                {
                    float left = both ? Pad + half : Pad;
                    count = Text("Count", "0", true, 66f, 26f, CloverLook.Ivory);
                    CloverLook.Place(count, left, top - 4f, both ? half : inside, Number);
                    word = Text("Word", counts, true, 21f, 12f, CloverLook.LeafLight);
                    CloverLook.Place(word, left, top + Number - 14f, both ? half : inside, Word);
                }
                top += Number + (countOn ? Word - 8f : 0f);
            }
            if (barOn)
            {
                barName = Text("Bar Name", barred, true, 19f, 11f, CloverLook.LeafLight);
                CloverLook.Place(barName, Pad, top + 1f, 84f, BarHigh);
                var barBack = WorldUI.CreateImage("Bar Back", panel, CloverLook.StepDark);
                CloverLook.Place(barBack, Pad + 90f, top + 2f, inside - 90f, BarHigh - 2f);
                bar = WorldUI.CreateImage("Bar", barBack.transform, CloverLook.Leaf);
                var r = bar.rectTransform;
                r.anchorMin = Vector2.zero;
                r.anchorMax = Vector2.one;
                r.offsetMin = new Vector2(2f, 2f);
                r.offsetMax = new Vector2(-2f, -2f);
                Bar(1f);
                top += BarHigh + 10f;
            }
            if (lines > 0)
            {
                line = Text("Line", "", false, 22f, 13f, CloverLook.Ivory);
                line.textWrappingMode = lines > 1 ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
                CloverLook.Place(line, Pad, top, inside, lines * LineHigh);
                lineTop = top;
            }
            foreach (var g in panel.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;

            TMP_Text Text(string name, string words, bool big, float most, float least, Color colour)
            {
                if (clover) return CloverLook.Text(name, panel, words, big, most, least, colour, wrap: false);
                var plain = WorldUI.CreateText(name, panel, words, most, FontStyles.Bold, TextAlignmentOptions.Center, colour, null);
                plain.enableAutoSizing = true;
                plain.fontSizeMin = least;
                plain.fontSizeMax = most;
                return plain;
            }
        }

        private void LateUpdate()
        {
            if (panel == null)
            {
                Destroy(gameObject);
                return;
            }
            // (The results take its place.)
            bool results = FreePlay.On && FreePlay.Instance.Now == FreePlay.Phase.Results && ChoiceBoard.IsOpen;
            bool show = !PauseMenu.IsPaused && !PauseMenu.IsHeld && !results;
            if (panel.gameObject.activeSelf != show) panel.gameObject.SetActive(show);
            if (!show || held) return;
            if (eyes == null)
            {
                if (Camera.main == null) return;
                eyes = Camera.main.transform;
            }
            if (ahead) HangAhead();
            else
            {
                if (follow != null) at = follow.position + above;
                panel.position = at;
            }
            WorldUI.Face(panel, eyes);
        }

        // Low in the view, and it comes along only once the head has turned well away: nothing sticks to the eyes.
        private void HangAhead()
        {
            var way = Vector3.ProjectOnPlane(eyes.forward, Vector3.up);
            if (way.sqrMagnitude < 0.01f) way = Vector3.ProjectOnPlane(eyes.up, Vector3.up);
            float want = Quaternion.LookRotation(way.sqrMagnitude > 0.0001f ? way : Vector3.forward).eulerAngles.y;
            float off = Mathf.DeltaAngle(yaw, want);
            if (!placed) yaw = want;
            else if (Mathf.Abs(off) > 22f) yaw = Mathf.LerpAngle(yaw, want, 1f - Mathf.Exp(-4f * Time.unscaledDeltaTime));
            placed = true;
            panel.position = eyes.position + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, -0.62f, 1.5f);
        }
    }
}
