using System;
using Game.Adventure;
using UnityEngine;

namespace Game.Coins
{
    /// <summary>
    /// Where finished games turn into Clover Coins. It takes a ticket as each try begins (every try is a new Free Game), and the
    /// moment that try says what it earned (ICoinGame's Claim: the bell, the last ball, the boss), it settles it, once. The
    /// results board, AGAIN, OTHER GAMES and HOME come after that and never pay or take back anything.
    /// The Back Road plays outside Free Play too: its runner opens and settles its runs itself (Open, Settle).
    /// </summary>
    public class CoinDesk : MonoBehaviour
    {
        public static CoinDesk Instance { get; private set; }

        /// <summary>A game was settled: paid, waiting, or nothing earned (never: switched off, or paid before).</summary>
        public static event Action<CloverWallet.Receipt> Settled;
        /// <summary>For tests: the last receipt.</summary>
        public static CloverWallet.Receipt? Last { get; private set; }

        private FreeGame game;
        private CloverWallet.Ticket ticket;
        private bool settled;
        private float since;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            Settled = null;
            Last = null;
        }

        // (An object of its own that stays: Free Play clears away what came after it in the scene.)
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Begin()
        {
            if (Instance != null || CoinSettings.I == null) return;
            var go = new GameObject("Clover Coin Desk");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<CoinDesk>();
            go.AddComponent<CoinReceipt>();
            Saving.SaveManager.SlotChosen += Instance.OnSlot;
        }

        private void OnDestroy()
        {
            Saving.SaveManager.SlotChosen -= OnSlot;
            if (Instance == this) Instance = null;
        }

        // A slot was read: its coins too (the wrist shows them), and the player hears of it when they couldn't be.
        private void OnSlot(int slot)
        {
            var book = CloverWallet.Book;
            if (book == null || CoinReceipt.Instance == null) return;
            if (book.Now == CoinBook.State.Locked) CoinReceipt.Instance.Notice("COINS LOCKED", "They can't be opened now. Nothing is lost.");
            else if (book.WasDamaged) CoinReceipt.Instance.Notice("COINS DAMAGED", "The file is kept. Counting starts again.");
        }

        private void OnApplicationQuit() => CloverWallet.Tick(true);

        private void Update()
        {
            CloverWallet.Tick();
            var playing = FreePlay.Instance != null ? FreePlay.Instance.Game_ : null;
            if (!ReferenceEquals(playing, game))
            {
                if (!settled && game is ICoinGame) CoinLog.Left(game.GetType().Name, Time.unscaledTime - since);
                game = playing;
                settled = false;
                since = Time.unscaledTime;
                ticket = game is ICoinGame ? CloverWallet.Begin() : default;
            }
            // (On the way out nothing is won any more: its clock may still run into its end behind the fade.)
            if (settled || game is not ICoinGame coins || FreePlay.Instance.Now == FreePlay.Phase.Leaving || coins.Claim is not { } claim) return;
            settled = true;
            if (claim.wall <= 0f) claim.wall = Time.unscaledTime - since;
            Settle(ticket, claim);
        }

        /// <summary>A run that isn't a Free Play game begins (the Back Road): keep the ticket till its end.</summary>
        public static CloverWallet.Ticket Open() => CloverWallet.Begin();

        /// <summary>That run is really over.</summary>
        public static CloverWallet.Receipt Settle(in CloverWallet.Ticket ticket, in CoinClaim claim)
        {
            var receipt = CloverWallet.Settle(ticket, claim);
            Last = receipt;
            CoinLog.Write(receipt);
            if (receipt.Status is CloverWallet.Status.Refused or CloverWallet.Status.Already) return receipt;
            try { Settled?.Invoke(receipt); }
            catch (Exception e) { Debug.LogException(e); }
            return receipt;
        }
    }
}
