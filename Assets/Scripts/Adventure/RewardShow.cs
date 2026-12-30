using System.Collections.Generic;
using Clover429;
using Game.Bonus;
using Game.Inventory;
using Game.Leveling;
using Game.Menus;
using Game.Saving;
using TMPro;
using UnityEngine;

namespace Game.Adventure
{
    /// <summary>
    /// What the player sees when Wraps went into the pocket (Wrap Pay; user, 2026-12-24, docs/429-Room-Rewards.md): after a
    /// won room the chest (Reward Chest), and for Wraps owed from before a small receipt with what went in and what's there now. Only a show: the
    /// Wraps are saved before any of it, and nothing here can be pressed or waited for.
    /// - It hangs under the player's view, further off than the hands, above the chest's open lid, or over a choice board that's open. It goes out of the way
    ///   while the game is paused or the Level Up menu is up, and its seconds wait with it.
    /// - Another run, another slot or a death: it goes.
    /// </summary>
    public class RewardShow : MonoBehaviour
    {
        // The receipt, in metres and degrees: how far off, how far under the eyes, how far the eyes turn before it comes along.
        private const float Ahead = 1.0f, Under = 0.29f, Slack = 24f, Scale = 0.0011f, OverBoard = 0.05f;
        private const float FadeIn = 0.15f, FadeOut = 0.3f;

        public static RewardShow Instance { get; private set; }

        private readonly Queue<WrapPay.Receipt> waiting = new();
        private WrapPay.Receipt now;
        private bool up, placed, turning;
        private float age, yaw;
        private int shownBalance;
        private RectTransform panel;
        private CanvasGroup group;
        private TMP_Text balance;

        /// <summary>For tests: a receipt is there (also while it waits out of the way), its words and where it is.</summary>
        public bool Up => up;
        public string Words { get; private set; } = "";
        public RectTransform Panel => panel;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        public static void Begin(GameObject on)
        {
            if (Instance == null) Instance = on.AddComponent<RewardShow>();
        }

        private void OnEnable()
        {
            WrapPay.Credited += OnCredited;
            AdventureRun.Reloaded += Drop;
        }

        private void OnDisable()
        {
            WrapPay.Credited -= OnCredited;
            AdventureRun.Reloaded -= Drop;
            Drop();
            if (Instance == this) Instance = null;
        }

        // Another run, or another slot: what the old one showed isn't about this one.
        private void Drop()
        {
            waiting.Clear();
            Down();
            if (RewardChest.Current != null) RewardChest.Current.Close();
        }

        private void OnCredited(WrapPay.Receipt receipt)
        {
            // (Paid while a save was being read: it's in the log.)
            if (!Checkpoints.HasResumed) return;
            // (Won or taken just now: the hat or the card said how much, and the Wraps fly to the wrist. Only what was owed
            // from before is news. Owner, 2026-12-29.)
            if (!receipt.First) waiting.Enqueue(receipt);
            var set = AdventureSettings.I;
            // The first Wraps of a won room bring the chest and the candies to eat, once; the rest of a reward doesn't.
            if (RoomReward.IsRoom(receipt.Key) && receipt.First) RewardChest.Begin(receipt, RoomReward.CandiesOf(receipt));
            else TrialSound.Play(set.offers.paidSound, Camera.main != null ? Camera.main.transform.position : Vector3.up, 0.8f);
        }

        // ------------------------------------------------------------------------------------------------ the receipt

        private void LateUpdate()
        {
            if (up && (!now.Current || Checkpoints.IsDying)) Down();
            if (Camera.main == null) return;
            var head = Camera.main.transform;
            bool clear = !PauseMenu.IsPaused && !PauseMenu.IsHeld && !Checkpoints.IsDying && !Dreamland.DreamSession.IsAway && !LevelUpOpen();
            if (!up)
            {
                if (!clear || waiting.Count == 0) return;
                now = waiting.Dequeue();
                if (!now.Current) return;
                Build();
            }
            if (panel.gameObject.activeSelf != clear) panel.gameObject.SetActive(clear);
            if (!clear) return;

            // (A long frame isn't time to read.)
            float step = Mathf.Min(Time.unscaledDeltaTime, 0.1f), seconds = AdventureSettings.I.rewards.receiptSeconds;
            age += step;
            if (age >= seconds)
            {
                Down();
                return;
            }
            group.alpha = Mathf.Clamp01(Mathf.Min(age / FadeIn, (seconds - age) / FadeOut));
            Count();
            Place(head, step);
        }

        private static bool LevelUpOpen() => LevelUpMenu.Instance != null && LevelUpMenu.Instance.IsOpen;

        private void Down()
        {
            up = placed = turning = false;
            if (panel != null) Destroy(panel.gameObject);
            panel = null;
        }

        private const string Title = "WRAPS YOU WERE OWED";

        private void Build()
        {
            up = true;
            age = 0f;
            placed = turning = false;
            const float wide = 300f, high = 142f;
            bool clover = CloverLook.On;
            var boards = AdventureSettings.I.boards;
            panel = WorldUI.CreatePanel("Wrap Receipt", wide, high, Scale, clover ? Color.clear : boards.back);
            panel.SetParent(transform, false);
            panel.GetComponent<Canvas>().sortingOrder = 22;
            group = panel.gameObject.AddComponent<CanvasGroup>();
            group.interactable = group.blocksRaycasts = false;
            group.alpha = 0f;
            string title = Title, wraps = RoomReward.WrapsLine(now.Credited);
            if (clover)
            {
                CloverLook.Panel(panel, false, 24f);
                CloverLook.Place(CloverLook.Text("Title", panel, title, true, 29f, 16f, CloverLook.Gold, wrap: false), 20f, 17f, wide - 40f, 34f);
                CloverLook.IconRow(panel, CloverIcon.Kind.Candy, wraps, true, 31f, CloverLook.LeafLight, 20f, 53f, wide - 40f, 36f, true);
                balance = CloverLook.Text("Balance", panel, "", false, 23f, 15f, CloverLook.Ivory, wrap: false);
            }
            else
            {
                Plain("Title", title, 26f, Color.white, 14f, 34f);
                Plain("Wraps", wraps, 32f, boards.lit, 50f, 40f);
                balance = Plain("Balance", "", 22f, new Color(0.88f, 0.92f, 1f), 92f, 30f);
            }
            CloverLook.Place(balance, 20f, 93f, wide - 40f, 29f);
            shownBalance = -1;
            Count();
            Words = $"{title} / {wraps} / {balance.text}";

            TMP_Text Plain(string name, string words, float size, Color colour, float top, float tall)
            {
                var text = WorldUI.CreateText(name, panel, words, size, FontStyles.Bold, TextAlignmentOptions.Center, colour, null);
                WorldUI.Place(text, 14f, top, wide - 28f, tall);
                text.enableAutoSizing = true;
                text.fontSizeMin = 12f;
                text.fontSizeMax = size;
                return text;
            }
        }

        // What's in the pocket right now, as the shop and the wrist see it.
        private void Count()
        {
            int has = PlayerInventory.Instance != null ? PlayerInventory.Instance.GetCount(WrapLoss.Item) : now.After;
            if (has == shownBalance) return;
            shownBalance = has;
            balance.text = $"Balance {has}";
        }

        // Under the view, turned to the eyes. It stays put for small looks around, and never pulls at the head.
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

            float half = panel.rect.height * Scale * 0.5f;
            var middle = head.position + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * Ahead + Vector3.down * Under;
            // (Never behind the chest's open lid: in the line over its top edge.)
            if (RewardChest.Top is { } lid)
            {
                var to = lid - head.position;
                float far = Mathf.Max(0.2f, new Vector2(to.x, to.z).magnitude);
                middle.y = Mathf.Max(middle.y, head.position.y + Mathf.Min(0f, to.y / far * Ahead + half + 0.03f));
            }
            // (Never over the next choice: above it, and as far off as it is.)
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
