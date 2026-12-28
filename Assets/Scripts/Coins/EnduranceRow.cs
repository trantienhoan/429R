using System.Globalization;
using Clover429;
using Game.Adventure;
using Game.Bonus;
using Game.Menus;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Coins
{
    /// <summary>
    /// The Knight's Endurance on a Back Road run's results: what this run added, the level, and how far to the next one. Only
    /// what's in the file is told as gained. Still waiting to be written: "Saving progress" with the last saved total, and it
    /// turns into the real thing when that very run is written. Only shows: nothing on it can be pressed, it takes nothing
    /// from RETRY and HOME, and it never adds a metre.
    /// </summary>
    public class EnduranceRow : MonoBehaviour
    {
        /// <summary>The room it takes on the board.</summary>
        public const float High = 106f;
        private const float Edge = 12f, Boot = 66f, GlintSeconds = 0.9f, GlintWide = 220f, GlintMost = 0.32f;

        /// <summary>What it says, for a run and what the file has.</summary>
        public readonly struct Words
        {
            public readonly string Title, Run, Rest;
            /// <summary>Of the bar, 0 to 1. Below 0: no bar (the last level, or nothing saved yet).</summary>
            public readonly float Bar;

            public Words(string title, string run, string rest, float bar)
            {
                Title = title;
                Run = run;
                Rest = rest;
                Bar = bar;
            }
        }

        private CloverWallet.Receipt run;
        private bool waiting;
        private float glint = -1f, wide;
        private RectTransform at;
        private TMP_Text title, line, rest;
        private Image back, bar, fill, shine;
        private RectTransform boot;

        /// <summary>For tests.</summary>
        public Words Now { get; private set; }
        public int Celebrated { get; private set; }

        /// <summary>Whether a run's results have it: only a real run by itself, with the Endurance switched on.</summary>
        public static bool For(in CloverWallet.Receipt run) =>
            CoinSettings.I != null && EnduranceMath.Counts(CoinSettings.I, run.Claim) && run.Status != CloverWallet.Status.Refused;

        /// <summary>Onto the results' strip (Choice Board, its room under the words).</summary>
        public static EnduranceRow Put(ChoiceBoard board, in CloverWallet.Receipt run)
        {
            if (board == null || board.Strip == null) return null;
            var row = board.Strip.gameObject.AddComponent<EnduranceRow>();
            row.Make(run);
            return row;
        }

        // ------------------------------------------------------------------------------------------------ its words

        private static string N(long number) => number.ToString("N0", CultureInfo.InvariantCulture);

        private static string Percent(CoinSettings set, int levels) =>
            (EnduranceMath.Speed(set, levels) * 100f).ToString("0.#", CultureInfo.InvariantCulture) + "%";

        /// <summary>Saved: the slot's lifetime as the file has it. Pending: this run isn't in it yet.</summary>
        public static Words Say(CoinSettings set, in EnduranceStep step, long saved, bool pending)
        {
            int level = EnduranceMath.Level(set, saved), most = EnduranceMath.Most(set), each = EnduranceMath.Each(set);
            bool full = level >= most;
            // (The first levels of all are the whole of it: said once.)
            bool all = level > 0 && (pending || step.Gained < level);
            string title = "Knight's Endurance \u2022 " + (full ? $"MAX \u2022 +{Percent(set, level)}" : $"Lv. {level}" + (all ? $" \u2022 +{Percent(set, level)}" : ""));
            string run = pending ? "Saving progress..." : $"+{N(step.Metres)} active m" + (step.Gained > 0 ? $" \u2022 +{Percent(set, step.Gained)} permanent move speed" : "");
            int into = EnduranceMath.Progress(set, saved);
            string rest = pending ? $"{N(saved)} active m saved" : full ? $"{N(saved)} active m in all" : $"{N(into)} / {N(each)} m to next level";
            return new Words(title, run, rest, full ? -1f : into / (float)each);
        }

        // ------------------------------------------------------------------------------------------------ on the board

        private void Make(in CloverWallet.Receipt of)
        {
            run = of;
            at = (RectTransform)transform;
            wide = at.sizeDelta.x;
            bool clover = CloverLook.On;
            var set = CoinSettings.I;
            var sprite = set.endurance.icon;
            back = Box("Back", clover ? new Color(CloverLook.StepDark.r, CloverLook.StepDark.g, CloverLook.StepDark.b, 0.6f) : new Color(0f, 0f, 0f, 0.35f), 0f, 0f, wide, High);
            shine = Box("Glint", Color.clear, 0f, 0f, GlintWide, High);
            shine.sprite = Soft;
            float left = Edge;
            if (sprite != null)
            {
                var picture = Box("Winged Boot", Color.white, Edge, (High - Boot) * 0.5f, Boot, Boot);
                picture.sprite = sprite;
                picture.preserveAspect = true;
                boot = picture.rectTransform;
                // (It grows from its middle.)
                boot.pivot = new Vector2(0.5f, 0.5f);
                boot.anchoredPosition += new Vector2(Boot * 0.5f, -Boot * 0.5f);
                left += Boot + 12f;
            }
            float room = wide - left - Edge;
            title = Text("Title", true, 23f, clover ? CloverLook.Gold : Color.white, left, 6f, room, 30f);
            line = Text("This Run", false, 20f, clover ? CloverLook.Ivory : Color.white, left, 36f, room, 27f);
            rest = Text("To The Next", false, 18f, clover ? CloverLook.LeafLight : AdventureSettings.I.boards.lit, left, 63f, room, 24f);
            bar = Box("Bar", clover ? CloverLook.Step : new Color(0f, 0f, 0f, 0.6f), left, 90f, room, 7f);
            fill = Box("Fill", clover ? CloverLook.Leaf : AdventureSettings.I.boards.lit, left, 90f, room, 7f);
            waiting = run.Status == CloverWallet.Status.Pending;
            if (!waiting || !Written()) Show(run.Road);
            // (Paid before: the same receipt again, so nothing to cheer.)
            if (run.Status == CloverWallet.Status.Paid) Cheer(run.Road);
        }

        // (Paused, the board is away: what was written meanwhile is told as it comes back.)
        private void OnEnable()
        {
            CloverWallet.Changed += OnWallet;
            OnWallet();
        }

        private void OnDisable()
        {
            CloverWallet.Changed -= OnWallet;
            glint = -1f;
            if (shine != null) shine.color = Color.clear;
        }

        // The file has something new (this run, or another one's), or another slot is read.
        private void OnWallet()
        {
            if (at == null) return;
            if (!waiting || !Written()) Show(run.Road);
        }

        // This run waited: is it in the file now? Then what it really added is told, once.
        private bool Written()
        {
            var book = CloverWallet.Book;
            if (book == null || book.Find(run.Attempt) is not { } entry) return false;
            waiting = false;
            var step = EnduranceMath.Add(CoinSettings.I, entry.metresBefore, entry.metres);
            run = run.As(step);
            Show(step);
            Cheer(step);
            return true;
        }

        private void Show(in EnduranceStep step)
        {
            Now = Say(CoinSettings.I, step, Endurance.Metres, waiting);
            Set(title, Now.Title);
            Set(line, Now.Run);
            Set(rest, Now.Rest);
            bar.enabled = fill.enabled = Now.Bar >= 0f;
            fill.rectTransform.sizeDelta = new Vector2(bar.rectTransform.sizeDelta.x * Mathf.Clamp01(Now.Bar), fill.rectTransform.sizeDelta.y);
        }

        private void Cheer(in EnduranceStep step)
        {
            if (step.Gained <= 0) return;
            Celebrated++;
            glint = 0f;
            var set = CoinSettings.I.endurance;
            TrialSound.Play(set.sound, Camera.main != null ? Camera.main.transform.position : transform.position, set.volume);
        }

        private void Update()
        {
            if (glint < 0f) return;
            glint += Mathf.Min(Time.unscaledDeltaTime, 0.1f) / GlintSeconds;
            float u = Mathf.Clamp01(glint), up = Mathf.Sin(u * Mathf.PI);
            shine.rectTransform.anchoredPosition = new Vector2((wide - GlintWide) * u, 0f);
            var green = CloverLook.LeafLight;
            green.a = GlintMost * up;
            shine.color = green;
            if (boot != null) boot.localScale = Vector3.one * (1f + 0.14f * up);
            if (glint >= 1f) glint = -1f;
        }

        // Light with soft sides, for the glint: made once, nothing at its edges and full in its middle.
        private static Sprite soft;
        private static Sprite Soft
        {
            get
            {
                if (soft != null) return soft;
                const int n = 64;
                var picture = new Texture2D(n, 1, TextureFormat.RGBA32, false) { name = "Endurance Glint", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
                for (int i = 0; i < n; i++)
                {
                    float up = Mathf.Sin((i + 0.5f) / n * Mathf.PI);
                    picture.SetPixel(i, 0, new Color(1f, 1f, 1f, up * up));
                }
                picture.Apply(false, true);
                soft = Sprite.Create(picture, new Rect(0f, 0f, n, 1f), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
                soft.hideFlags = HideFlags.DontSave;
                return soft;
            }
        }

        private static void Set(TMP_Text text, string words)
        {
            words = CloverLook.Safe(text.font, words);
            if (text.text != words) text.text = words;
        }

        private TMP_Text Text(string name, bool big, float size, Color colour, float left, float top, float width, float height)
        {
            var text = CloverLook.On
                ? CloverLook.Text(name, at, "", big, size, 12f, colour, TextAlignmentOptions.Left, wrap: false)
                : WorldUI.CreateText(name, at, "", size, big ? FontStyles.Bold : FontStyles.Normal, TextAlignmentOptions.Left, colour, null);
            if (!CloverLook.On)
            {
                text.enableAutoSizing = true;
                text.fontSizeMin = 12f;
                text.fontSizeMax = size;
                text.textWrappingMode = TextWrappingModes.NoWrap;
                text.raycastTarget = false;
            }
            CloverLook.Place(text, left, top, width, height);
            return text;
        }

        private Image Box(string name, Color colour, float left, float top, float width, float height)
        {
            var box = WorldUI.CreateImage(name, at, colour);
            box.raycastTarget = false;
            CloverLook.Place(box, left, top, width, height);
            return box;
        }
    }
}
