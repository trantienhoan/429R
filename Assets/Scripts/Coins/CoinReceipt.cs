using System.Collections.Generic;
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
    /// The one receipt for Clover Coins, the same after every game: how many, what for, and the balance. It only shows what the
    /// wallet has written already, and nothing on it can be pressed.
    /// - It hangs under the player's view till the results board is there, then over that board, for as long as the board is.
    /// - Couldn't be written: REWARD PENDING, never a paid total; it turns into the receipt when it is.
    /// - Nothing earned: one line that helps the next time.
    /// It's out of the way while the game is paused, and its seconds wait with it.
    /// </summary>
    public class CoinReceipt : MonoBehaviour
    {
        private const float Ahead = 1.0f, Under = 0.29f, Slack = 24f, Scale = 0.0011f, OverBoard = 0.05f, FadeIn = 0.15f, FadeOut = 0.3f;
        private const float Wide = 340f;

        public static CoinReceipt Instance { get; private set; }

        // One sheet: a receipt, or a notice about the coins (its title and one line).
        private readonly Queue<(CloverWallet.Receipt receipt, string title, string line)> waiting = new();
        private (CloverWallet.Receipt receipt, string title, string line) sheet;
        private CloverWallet.Receipt now;
        private bool up, placed, turning, withBoard;
        private float age, going, yaw, high;
        private RectTransform panel;
        private CanvasGroup group;
        private readonly List<RectTransform> hops = new();

        /// <summary>For tests: it's there (also while it waits out of the way), its words and where it is.</summary>
        public bool Up => up;
        public string Words { get; private set; } = "";
        public RectTransform Panel => panel;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        private void OnEnable()
        {
            Instance = this;
            CoinDesk.Settled += Show;
            CloverWallet.PaidLate += OnPaidLate;
            Saving.SaveManager.SlotChosen += OnSlot;
        }

        private void OnDisable()
        {
            CoinDesk.Settled -= Show;
            CloverWallet.PaidLate -= OnPaidLate;
            Saving.SaveManager.SlotChosen -= OnSlot;
            Down();
            if (Instance == this) Instance = null;
        }

        // Another slot: the old one's coins aren't this one's. (A notice about this one's may be there already.)
        private void OnSlot(int slot)
        {
            var kept = waiting.ToArray();
            waiting.Clear();
            foreach (var one in kept)
                if (one.title != null) waiting.Enqueue(one);
            Down();
        }

        public void Show(CloverWallet.Receipt receipt)
        {
            // (Nothing earned and nothing to say: no panel. A run written for its metres alone earned no coins either: the line
            // that helps, as ever, never "paid" or "pending". The run's own results tell the metres.)
            if ((receipt.Status == CloverWallet.Status.Nothing || receipt.OnlyMetres) && string.IsNullOrEmpty(receipt.Pay.Tip)) return;
            waiting.Enqueue((receipt, null, null));
        }

        /// <summary>Something about the coins that isn't a receipt.</summary>
        public void Notice(string title, string line) => waiting.Enqueue((default, title, line));

        private void OnPaidLate(CloverWallet.Receipt receipt)
        {
            if (receipt.OnlyMetres) return;
            if (up && now.Status == CloverWallet.Status.Pending && now.Attempt == receipt.Attempt) Down();
            waiting.Enqueue((receipt, null, null));
        }

        private void LateUpdate()
        {
            var camera = up || waiting.Count > 0 ? Camera.main : null;
            if (camera == null) return;
            bool clear = !PauseMenu.IsPaused && !PauseMenu.IsHeld;
            if (!up)
            {
                if (!clear) return;
                sheet = waiting.Dequeue();
                now = sheet.receipt;
                Build();
                if (now.Total > 0 && now.Status == CloverWallet.Status.Paid)
                    TrialSound.Play(CoinSettings.I.paidSound, camera.transform.position, CoinSettings.I.volume);
            }
            if (panel == null)
            {
                up = false;
                return;
            }
            if (panel.gameObject.activeSelf != clear) panel.gameObject.SetActive(clear);
            if (!clear) return;

            // (A long frame isn't time to read.)
            float step = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            age += step;
            bool board = ChoiceBoard.Current != null && ChoiceBoard.Current.Placed;
            withBoard |= board;
            // With the results: till they close. Without: its own seconds. A next one waiting: this one has been read by then.
            bool over = withBoard ? !board : age >= CoinSettings.I.receiptSeconds;
            if (over || (waiting.Count > 0 && age > 2.5f)) going += step;
            if (going >= FadeOut)
            {
                Down();
                return;
            }
            group.alpha = Mathf.Clamp01(Mathf.Min(age / FadeIn, (FadeOut - going) / FadeOut));
            Hop();
            Place(camera.transform, step);
        }

        private void Down()
        {
            up = placed = turning = withBoard = false;
            going = 0f;
            hops.Clear();
            if (panel != null) Destroy(panel.gameObject);
            panel = null;
        }

        // ------------------------------------------------------------------------------------------------ its words

        private static string Coins(int count) => count == 1 ? "CLOVER COIN" : "CLOVER COINS";

        /// <summary>"Match +10 • KOs +6 • First win +3", or "" when it's only the one.</summary>
        public static string Parts(in CloverWallet.Receipt receipt)
        {
            if (receipt.Extra <= 0 && receipt.First <= 0) return "";
            string words = (receipt.Claim.game == CoinGame.Road ? receipt.Claim.earned + " m +" : "Match +") + receipt.Match;
            if (receipt.Extra > 0) words += $" \u2022 {receipt.Pay.ExtraName} +{receipt.Extra}";
            if (receipt.First > 0) words += $" \u2022 First win +{receipt.First}";
            return words;
        }

        private void Build()
        {
            up = true;
            age = going = 0f;
            placed = turning = withBoard = false;
            var set = CoinSettings.I;
            // (An empty receipt says Paid too: a notice never does.)
            bool notice = sheet.title != null, coins = !notice && !now.OnlyMetres;
            bool paid = coins && now.Status == CloverWallet.Status.Paid, pending = coins && now.Status == CloverWallet.Status.Pending;
            string title = notice ? sheet.title : paid ? $"+{now.Total} {Coins(now.Total)}" : pending ? "REWARD PENDING" : "NO COINS YET";
            string middle = notice ? sheet.line : paid ? Parts(now) : pending ? $"{now.Total} coins are waiting to be saved." : now.Pay.Tip;
            // (A slot's very first coins: what they're for.)
            string end = paid && now.Balance == now.Total && !string.IsNullOrEmpty(set.forWhat) ? $"Balance {now.Balance}\n{set.forWhat}" : $"Balance {(notice ? CloverWallet.Balance : now.Balance)}";
            bool two = end.Contains("\n");
            bool clover = CloverLook.On;
            const float left = 20f, coin = 62f;
            float top = 18f;
            float middleHigh = middle.Length > 0 ? 34f : 0f, endHigh = two ? 58f : 30f;
            high = top + coin + 6f + middleHigh + endHigh + 16f;
            panel = WorldUI.CreatePanel("Clover Coin Receipt", Wide, high, Scale, clover ? Color.clear : AdventureSettings.I.boards.back);
            panel.SetParent(transform, false);
            panel.GetComponent<Canvas>().sortingOrder = 23;
            group = panel.gameObject.AddComponent<CanvasGroup>();
            group.interactable = group.blocksRaycasts = false;
            group.alpha = 0f;
            if (clover) CloverLook.Panel(panel, false, 24f);

            bool sign = set.icon != null;
            var words = Line("Coins", title, true, 34f, 18f, paid ? CloverLook.Gold : CloverLook.Ivory, sign ? TextAlignmentOptions.Left : TextAlignmentOptions.Center);
            float room = Wide - left * 2f - (sign ? coin + 10f : 0f), from = left + (sign ? coin + 10f : 0f);
            if (sign)
            {
                // The coin and its words together in the middle.
                float own = Mathf.Min(room, words.GetPreferredValues(words.text, float.PositiveInfinity, float.PositiveInfinity).x + 2f), more = (room - own) * 0.5f;
                Picture("Coin", set.icon, left + more, top, coin, paid ? Color.white : new Color(1f, 1f, 1f, 0.45f));
                from += more;
                room = own;
            }
            CloverLook.Place(words, from, top, room, coin);
            top += coin + 6f;
            if (middleHigh > 0f) CloverLook.Place(Line("Parts", middle, false, 24f, 14f, CloverLook.Ivory, TextAlignmentOptions.Center), left, top, Wide - left * 2f, middleHigh);
            top += middleHigh;
            CloverLook.Place(Line("Balance", end, false, 23f, 13f, clover ? CloverLook.LeafLight : AdventureSettings.I.boards.lit, TextAlignmentOptions.Center), left, top, Wide - left * 2f, endHigh);
            Words = $"{title} / {middle} / {end.Replace("\n", " / ")}";

            // Small coins that hop out of the big one: only pictures, and only once it's really in the wallet.
            hops.Clear();
            if (paid && sign)
                for (int i = 0; i < Mathf.Min(set.hops, now.Total); i++) hops.Add(Picture("Hop", set.icon, 0f, 0f, 24f, Color.white));

            TMP_Text Line(string name, string text, bool big, float size, float least, Color colour, TextAlignmentOptions align)
            {
                if (clover) return CloverLook.Text(name, panel, text, big, size, least, colour, align, wrap: text.Contains("\n"));
                var plain = WorldUI.CreateText(name, panel, text, size, FontStyles.Bold, align, colour, null);
                plain.enableAutoSizing = true;
                plain.fontSizeMin = least;
                plain.fontSizeMax = size;
                plain.raycastTarget = false;
                return plain;
            }
        }

        private RectTransform Picture(string name, Sprite sprite, float left, float top, float size, Color colour)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = panel.gameObject.layer };
            go.transform.SetParent(panel, false);
            var picture = go.AddComponent<Image>();
            picture.sprite = sprite;
            picture.color = colour;
            picture.preserveAspect = true;
            picture.raycastTarget = false;
            CloverLook.Place(picture, left, top, size, size);
            return picture.rectTransform;
        }

        // Up out of the coin and down behind the panel's edge, one after the other.
        private void Hop()
        {
            for (int i = hops.Count - 1; i >= 0; i--)
            {
                float t = (age - 0.1f - i * 0.07f) / 0.75f;
                if (t >= 1f)
                {
                    hops[i].gameObject.SetActive(false);
                    hops.RemoveAt(i);
                    continue;
                }
                float side = (i % 2 == 0 ? 1f : -1f) * (40f + 26f * i);
                hops[i].localScale = t <= 0f ? Vector3.zero : Vector3.one * (1f - 0.4f * t);
                hops[i].anchoredPosition = new Vector2(Wide * 0.5f + side * t, -40f + 260f * t * (1f - t) - 40f * t);
            }
        }

        // ------------------------------------------------------------------------------------------------ where (as Reward Show)

        private void Place(Transform head, float step)
        {
            var ahead = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (ahead.sqrMagnitude < 0.01f) ahead = Vector3.ProjectOnPlane(head.up, Vector3.up);
            float want = Quaternion.LookRotation(ahead.sqrMagnitude > 0.0001f ? ahead : Vector3.forward).eulerAngles.y;
            if (!placed) yaw = want;
            float off = Mathf.Abs(Mathf.DeltaAngle(yaw, want));
            if (off > Slack) turning = true;
            else if (off < 2f) turning = false;
            if (turning) yaw = Mathf.LerpAngle(yaw, want, 1f - Mathf.Exp(-6f * step));

            float half = high * Scale * 0.5f;
            var middle = head.position + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * Ahead + Vector3.down * Under;
            var board = ChoiceBoard.Current;
            if (board != null && board.Placed) middle = new Vector3(board.Middle.x, board.Top + OverBoard + half, board.Middle.z);
            var at = placed ? Vector3.Lerp(panel.TransformPoint(panel.rect.center), middle, 1f - Mathf.Exp(-10f * step)) : middle;
            placed = true;
            var away = at - head.position;
            if (away.sqrMagnitude > 0.0001f) panel.rotation = Quaternion.LookRotation(away, Vector3.up);
            // (Its pivot is the middle of its bottom edge.)
            panel.position = at - panel.up * half;
        }
    }
}
