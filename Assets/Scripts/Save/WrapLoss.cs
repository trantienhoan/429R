using System.Collections.Generic;
using Game.Inventory;
using UnityEngine;

namespace Game.Saving
{
    /// <summary>
    /// What a game over costs in Wraps: all of them that weren't spent (GPT's brief of 2026-12-30,
    /// plan/game/429-Armor-Wraps-and-Magic-Candies.md; from 2026-12-24 till then it was half). A clover, the Fairy's help,
    /// winning, quitting alive, the back road, Practice and Free Play cost none.
    /// - Charged once, from what the player really has, when the game over is settled (Checkpoints.GameOver).
    /// - While the revive coins are in the air the save already says it (Take From, on the copy that is written), so quitting
    ///   then costs the same; the player's own Wraps aren't touched until the coins have landed.
    /// It isn't spending: the shop's and the lifetime numbers don't change.
    /// </summary>
    public static class WrapLoss
    {
        /// <summary>The last game over's: how many were lost and kept (the game over picture says so).</summary>
        public static int Lost { get; private set; }
        public static int Kept { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Forget();

        /// <summary>How many a game over takes from this many.</summary>
        public static int LossOf(int balance) => Mathf.Max(0, balance);

        /// <summary>The Wraps: what the shop is paid in.</summary>
        public static ItemDefinition Item
        {
            get
            {
                var shop = Game.Shopping.Shop.Main;
                if (shop != null && shop.Catalog != null && shop.Catalog.Currency != null) return shop.Catalog.Currency;
                var set = Game.Adventure.AdventureSettings.I;
                return set != null ? set.offers.candy : null;
            }
        }

        public static void Forget() => Lost = Kept = 0;

        /// <summary>The game is over: the Wraps go, from what the player has. Only Checkpoints calls it, once a game over.</summary>
        internal static void Charge(string why)
        {
            Forget();
            var inventory = PlayerInventory.Instance;
            var item = Item;
            if (inventory == null || item == null)
            {
                Debug.LogWarning($"[Wraps] {why}: no {(inventory == null ? "inventory" : "Wrap item")} here, so nothing was taken.");
                return;
            }
            int before = inventory.GetCount(item), loss = LossOf(before);
            try { if (loss > 0) inventory.TakeAway(item, loss); }
            // (Somebody listening to the pocket failed: the game over goes on, and what's in it is what counts.)
            catch (System.Exception e) { Debug.LogException(e); }
            Kept = inventory.GetCount(item);
            Lost = Mathf.Max(0, before - Kept);
            Debug.Log($"[Wraps] {why} | lost {Lost} | balance {before} > {Kept} | slot {SaveManager.CurrentSlot}, run {Game.Adventure.AdventureRun.Id}");
        }

        /// <summary>The same, from a copy of what the player carries (the save written while the coins are in the air).</summary>
        internal static void TakeFrom(List<PlayerInventory.SavedEntry> carried)
        {
            var item = Item;
            if (item == null || carried == null) return;
            foreach (var entry in carried)
                if (entry.id == item.Id) entry.count -= LossOf(entry.count);
        }
    }
}
