namespace HutongGames.PlayMaker.Actions
{
    [ActionCategory(ActionCategory.Math)]
    [Tooltip("Subtracts a random amount between Min and Max from a Float Variable, e.g. damage of 1 to 3. With Player " +
             "Toughness ticked (damage to the player), the amount is cut by the player's Toughness level-up stat.")]
    public class FloatSubtractRandom : FsmStateAction
    {
        [RequiredField]
        [UIHint(UIHint.Variable)]
        [Tooltip("The Float Variable to subtract from.")]
        public FsmFloat floatVariable;

        [RequiredField]
        [Tooltip("The smallest amount to subtract.")]
        public FsmFloat min;

        [RequiredField]
        [Tooltip("The largest amount to subtract.")]
        public FsmFloat max;

        [Tooltip("Only whole numbers (1, 2, 3 ...), Min and Max included. Off: any amount in between, like 2.37.")]
        public FsmBool wholeNumbers;

        [UIHint(UIHint.Variable)]
        [Tooltip("Optional: store the amount that was rolled.")]
        public FsmFloat storeAmount;

        [Tooltip("Tick for damage to the player: the amount is cut by the player's Toughness (a level-up stat), is " +
                 "1.5x while the player is high on a boong, and half for a bite a bare fist blocked; never below 1. " +
                 "Then the guard shield (both fists up in front of the face), a run's Bubble (it takes whatever got past " +
                 "the guard) and the Knight's armor found this run take it first, and only the rest comes off this variable.")]
        public FsmBool playerToughness;

        public override void Reset()
        {
            floatVariable = null;
            min = 1f;
            max = 3f;
            wholeNumbers = true;
            storeAmount = null;
            playerToughness = false;
        }

        public override void OnEnter()
        {
            float amount = RandomAmount.Roll(min.Value, max.Value, wholeNumbers.Value);
            // Added after FSMs already used this action, so it can be missing (unticked) in them.
            if (playerToughness != null && playerToughness.Value && amount > 0f)
            {
                // A hit that says itself how much it does (a share of the player's health: the giant snowman's ice).
                if (Game.Combat.PlayerDamageShare.TakeExactly(out float exactly)) amount = exactly;
                // A hit only partly blocked (a bare fist in the way) does its share (Player Damage Share).
                amount *= Game.Leveling.PlayerLevel.DamageShare * Game.Leveling.PlayerBuffs.DamageTakenScale * Game.Combat.PlayerDamageShare.Take(out float ofLevel);
                amount = Game.Adventure.DefenceNow.Survivable(amount, ofLevel);
                if (wholeNumbers.Value) amount = Game.Adventure.DefenceNow.WholeBlow(amount);
                amount = UnityEngine.Mathf.Max(amount, 1f);
                // Getting up from a revive, or the Fairy is saving them: nothing counts, and nothing of theirs is used up.
                if (Game.Combat.PlayerRevive.Unhurt) amount = 0f;
                else
                {
                    // The guard shield takes the hit first (Guard Shield). A run's Bubble (Adventure's magic candies) takes
                    // whatever got past it, whole: a hit the guard stopped never costs the Bubble. Then the Knight's armor
                    // found this run; health only what they can't (Knight Armor).
                    amount = Game.Combat.GuardShield.Absorb(amount);
                    amount = Game.Adventure.RunPowers.Take(amount);
                    amount = Game.Combat.KnightArmor.Absorb(amount);
                }
            }
            floatVariable.Value -= amount;
            if (!storeAmount.IsNone) storeAmount.Value = amount;
            Finish();
        }
    }
}
