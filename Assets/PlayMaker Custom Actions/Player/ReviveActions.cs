using Game.Combat;
using Game.Saving;

namespace HutongGames.PlayMaker.Actions
{
    [ActionCategory("Player")]
    [Tooltip("The player just died. With Revive Coins on the XR Origin: the revives left this run are lucky coins; " +
             "it flips them and waits. A clover sends Revive (one coin used up, the health the clovers won); all skulls, " +
             "or no coin left, sends Game Over. Without Revive Coins: with a revive left it uses one up and sends " +
             "Revive; otherwise Game Over, and the game over goes on as before. A Game Over with no revive left is " +
             "saved at once: back to the start with all revives, and the unspent Wraps gone (Wrap Loss; a revive costs none). Every " +
             "death takes the boongs' leftover buffs. At the last boss, once she's free, the Fairy may come instead of that " +
             "Game Over, once a fight (Fairy Last Chance).")]
    public class TryRevive : FsmStateAction
    {
        [RequiredField]
        [Tooltip("Sent when the player gets back up (a revive was used up).")]
        public FsmEvent revive;

        [Tooltip("Sent when there's no revive left: the game is over.")]
        public FsmEvent gameOver;

        public override void Reset()
        {
            revive = null;
            gameOver = FsmEvent.Finished;
        }

        private bool flipping, rescuing;

        public override void OnEnter()
        {
            flipping = rescuing = false;
            // Dead again: the strength the Fairy gave is gone.
            Game.Story.FairyBoost.Drop();
            // Every death, for the achievements and stats (Player Events).
            PlayerEvents.RaiseDied(Game.Combat.DeathWithoutLoss.On);
            // A death that costs nothing (the back road runner's catch, user 2026-12-01: "no losing anything ... no revive
            // here"): no coins, no revive used, the boong leftovers kept; straight to the game over and a new start.
            if (Game.Combat.DeathWithoutLoss.On)
            {
                Game.Combat.DeathWithoutLoss.End();
                WrapLoss.Forget();
                Finish();
                Fsm.Event(gameOver);
                return;
            }
            // The share of each run-out boong buff the player kept lasts until they die (user, 2026-11-02).
            Game.Leveling.PlayerBuffs.LoseLeftovers();
            var coins = ReviveCoins.Instance;
            if (PlayerRevive.Instance != null && coins != null && coins.isActiveAndEnabled)
            {
                if (coins.CoinsNow > 0)
                {
                    coins.Flip();
                    // Nothing hurts the player while they're down: a hit used to start the death over, throwing the
                    // coins away.
                    PlayerRevive.Instance.GoDown();
                    // A coin is spent as they're thrown, before anyone can see how they land (quitting during the show
                    // can't dodge the cost), and until they land the save says the game is over.
                    Checkpoints.UseRevive();
                    Checkpoints.StartDying();
                    flipping = true;
                    return;
                }
                NobodyGetsUp();
                return;
            }

            if (PlayerRevive.Instance != null && Checkpoints.UseRevive())
            {
                Finish();
                Fsm.Event(revive);
            }
            else NobodyGetsUp();
        }

        // No coin helped (or there was none). The one place where it would be a game over: at the last boss the Fairy may
        // come instead, once a fight. Asked and written down before anything shows; till she has the player up, the save
        // says the game is over, as while the coins fly, so quitting then can't dodge anything.
        private void NobodyGetsUp()
        {
            if (PlayerRevive.Instance != null && Game.Story.FairyLastChance.Offer())
            {
                PlayerRevive.Instance.GoDown();
                Checkpoints.StartDying();
                rescuing = true;
                Game.Story.FairyLastChance.Begin();
                return;
            }
            Finish();
            GameOver();
        }

        // The game is over. With no revive left it's settled and saved at once (back to the last checkpoint, without what
        // the run carried), so quitting during the game over can't dodge it either.
        private void GameOver()
        {
            if (Checkpoints.RevivesLeft <= 0) Checkpoints.GameOver();
            Fsm.Event(gameOver);
        }

        // Waits for the coins (they run in real time while the game is stopped).
        public override void OnUpdate()
        {
            if (rescuing)
            {
                if (Game.Story.FairyLastChance.IsShowing) return;
                rescuing = false;
                Checkpoints.StopDying();
                var her = Game.Story.FairyLastChanceSettings.Instance;
                PlayerRevive.Instance.SetRescue(her.healthShare, her.safeSeconds);
                // (The giant fell in the same moment: the fight is won, and there's nothing left to be strong for.)
                if (Game.Story.FairyLastChance.GiantStands) Game.Story.FairyBoost.Ready(her);
                Finish();
                Fsm.Event(revive);
                return;
            }
            if (!flipping) return;
            var coins = ReviveCoins.Instance;
            if (coins != null && coins.IsFlipping) return;

            flipping = false;
            if (coins != null && coins.Clovers > 0 && PlayerRevive.Instance != null)
            {
                Checkpoints.StopDying();
                PlayerRevive.Instance.SetCoinResult(coins.HealthShare);
                Finish();
                Fsm.Event(revive);
            }
            else
            {
                // Out of luck: the revives are gone, so it's a game over (back to the last checkpoint).
                Checkpoints.UseAllRevives();
                NobodyGetsUp();
            }
        }

        public override void OnExit()
        {
            // Left some other way while the coins were up: put them away (the save keeps the run again).
            if (flipping && ReviveCoins.Instance != null) ReviveCoins.Instance.Cancel();
            if (rescuing) Game.Story.FairyLastChance.Cancel();
            if (flipping || rescuing) Checkpoints.StopDying();
            if ((flipping || rescuing) && PlayerRevive.Instance != null) PlayerRevive.Instance.CancelDown();
            flipping = rescuing = false;
        }
    }

    [ActionCategory("Player")]
    [Tooltip("Gets the player back up where they fell: Player Revive on the XR Origin plays \"Not yet\", the death fall " +
             "backwards, full health (or what the lucky coins won) and the wake-up aura. Finishes once the player can be " +
             "hurt again.")]
    public class RevivePlayer : FsmStateAction
    {
        public override void OnEnter()
        {
            var reviver = PlayerRevive.Instance;
            if (reviver == null)
            {
                Finish();
                return;
            }
            reviver.Revive();
        }

        public override void OnUpdate()
        {
            var reviver = PlayerRevive.Instance;
            if (reviver == null || !reviver.IsReviving) Finish();
        }
    }
}
