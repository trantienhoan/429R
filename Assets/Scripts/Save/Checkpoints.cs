using System;
using Unity.XR.CoreUtils;
using UnityEngine;

namespace Game.Saving
{
    /// <summary>
    /// The player's run: the last stage start reached (e.g. "CP Bedroom"), and how many times this run they can still
    /// die and get back up where they fell (Revives Left: 1 a run, plus Extra Revives earned for good, e.g. from a
    /// special chest, plus the Extra Revive level-up bonus; Player Revive does the getting up). Each revive left is a
    /// lucky coin flipped when the player goes down (Revive Coins): a clover gets them up and uses one up, all skulls
    /// and the game is over: back to the last checkpoint with all revives again (user, 2026-12-22), without what a run
    /// carries (candy points, gloves); level, EXP, items, the Knight's armor (whole again) and the seed pieces stay. With no checkpoint yet (the
    /// start rooftop, a gate) it's the start again, a new run. A run starts at the very start and ends when the player
    /// beats the game or picks "Re-Dream" in the pause menu's Quit box. Reaching a checkpoint
    /// saves the game at once (the Save Manager, with the small "Saved" sign). Starting the game in a save slot goes on
    /// from that slot's last checkpoint, with the revives left and the health kept by "Get a Rest". The Save Manager
    /// keeps it all, one save per slot. GAMESTAGES uses the PlayMaker actions "Set Checkpoint", "Go To Checkpoint",
    /// "Start New Run" and "Add Extra Revive" (Save category); PlayerDeath uses "Try Revive".
    /// The run's gloves are kept with it too (user, 2026-11-12, see Gloves): the pair worn, the Knight's pair this run and
    /// his pair the run before, so a player resuming at a checkpoint (past the Knight) still has theirs. A new run takes
    /// them off.
    /// </summary>
    public static class Checkpoints
    {
        /// <summary>Revives every run has, before any extra ones.</summary>
        public const int BaseRevives = 1;

        /// <summary>What the save keeps.</summary>
        [Serializable]
        public class SavedCheckpoint
        {
            public string checkpoint = "";
            // -1: never saved (a fresh run, all revives).
            public int revivesLeft = -1;
            public int extraRevives;
            // The player's health when they last picked Get a Rest (-1: none, they start with full health).
            public float restHealth = -1f;
            // The run's gloves (Gloves, by their Glove Kinds Id; "" = none): the pair worn, the Knight's pair this run,
            // and his pair the run before (the next run's is another kind). Older saves: none.
            public string gloves = "";
            public string glovesOffered = "";
            public string glovesLastRun = "";
            // Her lost things found this run (Knight Armor: "Keepsake:0"; "" = none) and the armor left (0: broken, -1: all).
            // Saves from before 2026-12-28 have the run's armor pieces in here ("Helmet,Boots"): they became the slot's own.
            public string armor = "";
            public float armorLeft = -1f;
            // The Fairy's last chance in this run's boss fight (Last Chance): 0 not asked yet, 1 she came, 2 she didn't.
            public int lastChance;
        }

        /// <summary>Raised when anything here changes, so the save is written.</summary>
        public static event Action Changed;

        /// <summary>Raised when the player reaches a new checkpoint (after Changed): the Save Manager saves at once.</summary>
        public static event Action<string> Reached;

        /// <summary>
        /// Raised once the game has gone on from the save (Go To Checkpoint as the game starts: the player is at the
        /// checkpoint, or at the start). The loading screen waits for it.
        /// </summary>
        public static event Action Resumed;

        /// <summary>
        /// Raised when a new run starts (Start New Run: "Re-Dream", beating the game) and at a game over (Game Over: also
        /// when it goes back to a checkpoint), after Changed: whatever only lasts for a run goes. Getting up with a revive
        /// goes on with the same run and doesn't raise it. Player Level drops the candy points then.
        /// </summary>
        public static event Action RunStarted;

        /// <summary>The checkpoint reached this run ("" = none: the game goes on from the start).</summary>
        public static string Current { get; private set; } = "";

        /// <summary>
        /// Checkpoints the game never goes on from (user, 2026-11-16: "Quit boss = Re-dream", every gate and the main
        /// game): leaving during the boss fight, any way at all (Get a Rest, closing the game), starts the next game in
        /// that slot as a new run, as Re-Dream does (candies, items and level kept).
        /// </summary>
        public static readonly string[] NoResume = { "CP Boss" };

        /// <summary>
        /// Where a game over during the tree defence or the boss fight (a No Resume checkpoint) goes back to (user,
        /// 2026-12-22): the rooftop's two barrel fights, then the seal, the tree and the boss again.
        /// </summary>
        public const string BeforeBoss = "CP Rooftop";

        /// <summary>
        /// The checkpoint a game over goes back to: always "" now, the first stage (Walk Tuttorial) as a new run (user,
        /// 2026-12-23: "when we die we go back to the 1st stage"; was the last checkpoint, or Before Boss at the boss).
        /// </summary>
        public static string GameOverCheckpoint => "";

        // Game Over has settled it already (as the player died): Go To Checkpoint only has to go there.
        private static bool gameOver;

        /// <summary>The game is over and the new run isn't there yet: nothing more is won (Wrap Pay).</summary>
        public static bool IsGameOver => gameOver;

        /// <summary>The run is at the boss fight (a No Resume checkpoint): quitting now means Re-Dream.</summary>
        public static bool AtBoss => Array.IndexOf(NoResume, Current) >= 0;

        /// <summary>
        /// Where a save left at this checkpoint really goes on from: itself, or "" (the start, a new run) at the boss fight
        /// and past the Steam demo's end.
        /// </summary>
        public static string GoesOnFrom(string checkpoint) =>
            string.IsNullOrEmpty(checkpoint) || Array.IndexOf(NoResume, checkpoint) >= 0 ||
            (Game.Steam.DemoBuild.IsDemo && !Game.Steam.DemoBuild.IsInDemo(checkpoint)) ? "" : checkpoint;

        /// <summary>How many more times this run the player can die and get back up.</summary>
        public static int RevivesLeft { get; private set; } = BaseRevives;

        /// <summary>Revives added for good (every run gets them), e.g. from a special chest.</summary>
        public static int ExtraRevives { get; private set; }

        /// <summary>Revives from the Extra Revive level-up bonus (Player Level tells this how many; saved with the level).</summary>
        public static int LevelRevives { get; private set; }

        /// <summary>Whether the save has been read yet (until then the checkpoint isn't known). False until a save slot is picked.</summary>
        public static bool IsLoaded { get; private set; }

        /// <summary>Whether the game has gone on from the save in this scene yet (see Resumed).</summary>
        public static bool HasResumed { get; private set; }

        /// <summary>Revives a run starts with.</summary>
        public static int RevivesPerRun => BaseRevives + ExtraRevives + LevelRevives;

        /// <summary>How many times the player has died and got back up this run (the health HUD's heart cracks after one).</summary>
        public static int DeathsThisRun => Mathf.Max(0, RevivesPerRun - RevivesLeft);

        /// <summary>The player's health when they last picked Get a Rest, until it's given back (-1: none).</summary>
        public static float RestHealth { get; private set; } = -1f;

        /// <summary>
        /// The Fairy's last chance in this run's boss fight (owner, 2026-12-29; Game.Story.FairyLastChance): asked once, and
        /// kept with the run, so nothing asks again in the same fight. A new run, or reaching the boss, starts it over.
        /// </summary>
        public static LastChance FairyChance
        {
            get => fairyChance;
            private set
            {
                fairyChance = value;
                // Another fight (or none): what she left behind in the last one is gone too.
                if (value == LastChance.Unused) Game.Story.FairyBoost.Drop();
            }
        }
        private static LastChance fairyChance;

        public enum LastChance { Unused = 0, Came = 1, Missed = 2 }

        /// <summary>The Fairy's one chance of this boss fight is used up: she came, or she didn't. Before anyone can see it.</summary>
        public static void SpendLastChance(bool came)
        {
            if (FairyChance != LastChance.Unused) return;
            FairyChance = came ? LastChance.Came : LastChance.Missed;
            Changed?.Invoke();
        }

        /// <summary>
        /// The player is down and the revive coins are still in the air. Until they land the save says the game is over
        /// (what a game over leaves: Game Over Checkpoint), so quitting during the flip can't dodge it; a clover takes
        /// that back (StopDying), a game over makes it real (GameOver).
        /// </summary>
        public static bool IsDying { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = "";
            RevivesLeft = BaseRevives;
            ExtraRevives = 0;
            LevelRevives = 0;
            RestHealth = -1f;
            IsDying = false;
            FairyChance = LastChance.Unused;
            gameOver = false;
            Changed = null;
            Reached = null;
            Resumed = null;
            // (Not RunStarted: Adventure Run and Seeds Into Soil start listening to it in this same step, and Unity runs those in
            // no fixed order. Emptied here, a game over left the last run's claims and magic candies to the next one.)
            IsLoaded = false;
            HasResumed = false;
        }

        /// <summary>
        /// The scene (re)loaded: the checkpoint counts as not read until the Save Manager reads the save slot again, so Go
        /// To Checkpoint waits for that. The Save Manager calls it as the scene starts.
        /// </summary>
        public static void ForgetLoaded()
        {
            Game.Story.FairyBoost.Drop();
            IsLoaded = false;
            HasResumed = false;
        }

        /// <summary>
        /// The player reached a checkpoint: the game is saved at once, and starting this save slot again (e.g. after Get a
        /// Rest) goes on from here. Reaching the same one again does nothing.
        /// </summary>
        public static void Reach(string checkpoint)
        {
            if (string.IsNullOrEmpty(checkpoint) || checkpoint == Current) return;
            Current = checkpoint;
            if (AtBoss) FairyChance = LastChance.Unused;
            // The seed pieces a game over brings back here (the boss's goes back to the rooftop: that one's are kept).
            if (!AtBoss) RunSeedPieces.Keep();
            Changed?.Invoke();
            Reached?.Invoke(checkpoint);
        }

        /// <summary>
        /// The game is starting: where it goes on from (the saved checkpoint; "" = the very start). Go To Checkpoint calls
        /// it as the game starts; it raises Resumed.
        /// </summary>
        public static string Resume()
        {
            HasResumed = true;
            // The seed pieces the player had here (kept in the save with the shorter Adventure on).
            if (!string.IsNullOrEmpty(Current) && Game.Adventure.AdventureSettings.On) RunSeedPieces.Restore();
            Resumed?.Invoke();
            return Current;
        }

        /// <summary>The player died: uses up one of this run's revives (true), or false when none is left.</summary>
        public static bool UseRevive()
        {
            if (RevivesLeft <= 0) return false;
            RevivesLeft--;
            Changed?.Invoke();
            return true;
        }

        /// <summary>
        /// The player died and stays down although revives were left (the lucky coins all landed on skulls): the
        /// revives are gone, so it's a game over.
        /// </summary>
        public static void UseAllRevives()
        {
            if (RevivesLeft <= 0) return;
            RevivesLeft = 0;
            Changed?.Invoke();
        }

        /// <summary>
        /// The game is over and GAMESTAGES has cleared the rooms: the checkpoint to go back to, with the seed pieces the
        /// player had there, or "" (back to the start, a new run: always, since 2026-12-23). Go To Checkpoint calls it.
        /// Game Over has settled the rest already as the player died; if nothing did, the new run starts here.
        /// </summary>
        public static string Die()
        {
            RestHealth = -1f;
            if (gameOver) gameOver = false;
            else StartOver(GameOverCheckpoint);
            if (!string.IsNullOrEmpty(Current)) RunSeedPieces.Restore();
            return Current;
        }

        /// <summary>
        /// A new run: no checkpoint, all revives, no gloves (beating the game, "Re-Dream"): the next Knight carries a new
        /// pair.
        /// </summary>
        public static void StartNewRun()
        {
            SaveManager.HoldSaves();
            try
            {
                // Re-Dream with the revive coins still in the air: leaving then is the game over it would have been.
                if (IsDying) WrapLoss.Charge("a new run with the coins in the air");
                gameOver = false;
                StartOver("");
            }
            finally { SaveManager.LetSavesGo(false); }
        }

        // All revives again and nothing a run carries (candy points, gloves), from this checkpoint ("" = the start). The
        // Knight's armor is the slot's own: it stays on, and is whole again.
        private static void StartOver(string checkpoint)
        {
            Current = checkpoint ?? "";
            if (Current == "") RunSeedPieces.Forget();
            RevivesLeft = RevivesPerRun;
            RestHealth = -1f;
            IsDying = false;
            FairyChance = LastChance.Unused;
            Game.Combat.Gloves.NewRun();
            Game.Combat.KnightArmor.NewRun();
            Changed?.Invoke();
            RunStarted?.Invoke();
        }

        /// <summary>Something else kept with the run changed (the gloves: Gloves), so the save is written soon.</summary>
        public static void RunChanged()
        {
            Changed?.Invoke();
        }

        /// <summary>The revive coins are thrown (Try Revive): saved at once as if the game were over, until they land.</summary>
        public static void StartDying()
        {
            IsDying = true;
            var saves = SaveManager.Instance;
            if (saves != null) saves.SaveNow();
        }

        /// <summary>A clover got the player up again (or the flip was called off): the save keeps the run again, at once.</summary>
        public static void StopDying()
        {
            // (Quitting with the coins in the air closes the scene, and the flip with it: that never takes the game over back.)
            if (!IsDying || SaveManager.Closing) return;
            IsDying = false;
            var saves = SaveManager.Instance;
            if (saves != null) saves.SaveNow();
        }

        /// <summary>
        /// The player died with no revive left (Try Revive's game over): back to the last checkpoint, or the start when
        /// there's none (Game Over Checkpoint; user, 2026-12-22), with all revives again but without what the run carried.
        /// Saved at once, so quitting during the game over (Get a Rest, closing the game) can't dodge it; Go To Checkpoint
        /// after dying then goes there. It costs every unspent Wrap (Wrap Loss), in the same save, and only once: asked again
        /// before Go To Checkpoint went there, it takes nothing.
        /// </summary>
        public static void GameOver()
        {
            SaveManager.HoldSaves();
            try
            {
                if (!gameOver)
                {
                    // (What a room still owes them was won before this.)
                    Game.Adventure.WrapPay.PayOwed("game over");
                    gameOver = true;
                    WrapLoss.Charge("game over");
                    // (What couldn't be paid went down with the run: it never fills the next one's pocket.)
                    Game.Adventure.AdventureRun.ForgetOwed("game over");
                }
                StartOver(GameOverCheckpoint);
            }
            finally { SaveManager.LetSavesGo(true); }
        }

        /// <summary>One more revive every run, for good (and one more right now).</summary>
        public static void AddExtraRevive(int amount = 1)
        {
            if (amount <= 0) return;
            ExtraRevives += amount;
            RevivesLeft += amount;
            Changed?.Invoke();
        }

        /// <summary>
        /// Sets how many revives the Extra Revive level-up bonus gives every run (Player Level calls it, and saves the
        /// points itself). Give: one more revive right now for each new one too (just taken in the Level Up menu).
        /// </summary>
        public static void SetLevelRevives(int amount, bool give)
        {
            amount = Mathf.Max(0, amount);
            if (amount == LevelRevives) return;
            if (give && amount > LevelRevives) RevivesLeft += amount - LevelRevives;
            LevelRevives = amount;
            RevivesLeft = Mathf.Min(RevivesLeft, RevivesPerRun);
            Changed?.Invoke();
        }

        /// <summary>
        /// Puts the player standing at a point (e.g. 0,0,0, the middle of the rooms), keeping the way they face. Go To
        /// Checkpoint does it as the game goes on from a save slot's checkpoint. False with no XR rig.
        /// </summary>
        public static bool PlacePlayer(Vector3 at)
        {
            var origin = UnityEngine.Object.FindAnyObjectByType<XROrigin>();
            var head = origin != null && origin.Camera != null ? origin.Camera.transform : null;
            if (head == null) return false;

            // The rig moves so the head is right above the point and the floor is at its height.
            var rig = origin.transform;
            var under = new Vector3(head.position.x, rig.position.y, head.position.z);
            rig.position += at - under;
            // So the character controller on the rig doesn't put it back.
            Physics.SyncTransforms();
            return true;
        }

        /// <summary>Keeps the player's health for when they come back (Get a Rest in the pause menu).</summary>
        public static void Rest(float health)
        {
            RestHealth = health > 0f ? health : -1f;
            Changed?.Invoke();
        }

        /// <summary>The health kept by Get a Rest, given back once (-1: none). The Save Manager calls it when it reads the save slot.</summary>
        public static float TakeRestHealth()
        {
            float health = RestHealth;
            RestHealth = -1f;
            return health;
        }

        public static SavedCheckpoint ToSaveData()
        {
            // While the coins are in the air it counts as a game over (see IsDying): back at its checkpoint, no gloves, and
            // this run's pair is the one the next Knight won't carry.
            if (IsDying)
            {
                return new SavedCheckpoint
                {
                    checkpoint = GameOverCheckpoint,
                    revivesLeft = RevivesPerRun,
                    extraRevives = ExtraRevives,
                    restHealth = -1f,
                    gloves = "",
                    glovesOffered = "",
                    glovesLastRun = Game.Combat.Gloves.Offered != null ? Game.Combat.Gloves.OfferedId : Game.Combat.Gloves.LastRunId,
                    armor = "",
                    armorLeft = -1f,
                };
            }
            return new SavedCheckpoint
            {
                checkpoint = Current,
                revivesLeft = RevivesLeft,
                extraRevives = ExtraRevives,
                restHealth = RestHealth,
                // The player's own pair, never one only lent (the Boxing Gate's Red gloves: Gloves.Lend).
                gloves = Game.Combat.Gloves.OwnId,
                glovesOffered = Game.Combat.Gloves.OfferedId,
                glovesLastRun = Game.Combat.Gloves.LastRunId,
                armor = Game.Combat.KnightArmor.SaveIds,
                armorLeft = Game.Combat.KnightArmor.Armor,
                lastChance = (int)FairyChance,
            };
        }

        /// <summary>
        /// The saved checkpoint, from the Save Manager when the save slot is read (null with no save: a fresh run). The
        /// game goes on from it (Go To Checkpoint), with the revives left and the health kept by Get a Rest. Read the
        /// level first, so its revives count.
        /// </summary>
        public static void LoadSaveData(SavedCheckpoint saved)
        {
            // Another save slot, or this one read again: nothing of a fight goes along.
            Game.Story.FairyBoost.Drop();
            ExtraRevives = saved != null ? Mathf.Max(0, saved.extraRevives) : 0;
            Current = saved != null && saved.checkpoint != null ? saved.checkpoint : "";
            RevivesLeft = saved != null && saved.revivesLeft >= 0 ? Mathf.Min(saved.revivesLeft, RevivesPerRun) : RevivesPerRun;
            RestHealth = saved != null && saved.restHealth > 0f ? saved.restHealth : -1f;
            FairyChance = saved != null && saved.lastChance > 0 && saved.lastChance < 3 ? (LastChance)saved.lastChance : LastChance.Unused;
            IsDying = false;
            gameOver = false;
            RunSeedPieces.Forget();
            // The run's gloves (none in older saves).
            Game.Combat.Gloves.Load(saved?.gloves, saved?.glovesOffered, saved?.glovesLastRun);
            // The Knight's armor: only noted here, as its pieces are in the Unlocks, which are read later (Save Manager).
            Game.Combat.KnightArmor.Stage(saved?.armor, saved != null ? saved.armorLeft : -1f, AtBoss);
            // Left during the boss fight: this game is a new run (Re-Dream), from the very start, all revives, no gloves.
            if (AtBoss)
            {
                Debug.Log("[Checkpoints] The save was left at " + Current + " (the boss fight): a new run from the start (Re-Dream).");
                Current = "";
                RevivesLeft = RevivesPerRun;
                RestHealth = -1f;
                FairyChance = LastChance.Unused;
                Game.Combat.Gloves.NewRun();
            }
            IsLoaded = true;
        }

        /// <summary>Forgets everything, extra revives and the run's gloves too (Reset Progress).</summary>
        public static void Reset()
        {
            ExtraRevives = 0;
            Current = "";
            RestHealth = -1f;
            RevivesLeft = RevivesPerRun;
            IsDying = false;
            FairyChance = LastChance.Unused;
            gameOver = false;
            RunSeedPieces.Forget();
            Game.Combat.Gloves.Forget();
            Game.Combat.KnightArmor.Forget();
        }
    }
}
