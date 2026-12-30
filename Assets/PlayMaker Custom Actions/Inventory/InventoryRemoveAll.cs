using System;
using Game.Inventory;

namespace HutongGames.PlayMaker.Actions
{
    [ActionCategory("Inventory")]
    [Tooltip("Takes away every one of an item the player carries. It doesn't count as spent in the shop. The Wraps (Candy) " +
             "in a state with Try Revive (PlayerDeath's Revive?): not here. A clover keeps them all, and a game over takes " +
             "them all, once (Wrap Loss).")]
    public class InventoryRemoveAll : FsmStateAction
    {
        [RequiredField]
        [ObjectType(typeof(ItemDefinition))]
        [Tooltip("The item to take away, e.g. Candy (the Wraps).")]
        public FsmObject item;

        [UIHint(UIHint.Variable)]
        [Tooltip("Optional: store how many were taken away.")]
        public FsmInt storeRemoved;

        public override void Reset()
        {
            item = null;
            storeRemoved = null;
        }

        public override void OnEnter()
        {
            // A death that costs nothing (the back road runner's catch, Death Without Loss): the player keeps them.
            if (Game.Combat.DeathWithoutLoss.On)
            {
                if (storeRemoved != null && !storeRemoved.IsNone) storeRemoved.Value = 0;
                Finish();
                return;
            }

            // The player just died and Try Revive, right after this, decides: until it's a game over nothing is lost.
            var what = item.Value as ItemDefinition;
            if (what != null && what == Game.Saving.WrapLoss.Item && Array.Exists(State.Actions, a => a is TryRevive && a.Enabled))
            {
                if (storeRemoved != null && !storeRemoved.IsNone) storeRemoved.Value = 0;
                Finish();
                return;
            }

            var inventory = PlayerInventory.Instance;
            if (inventory == null) LogWarning("There is no PlayerInventory in the scene.");

            int removed = inventory != null ? inventory.RemoveAll(what) : 0;
            if (storeRemoved != null && !storeRemoved.IsNone) storeRemoved.Value = removed;
            Finish();
        }
    }
}
