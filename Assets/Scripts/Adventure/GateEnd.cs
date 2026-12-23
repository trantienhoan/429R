using System;
using System.Collections;
using System.Collections.Generic;
using Game.Bonus;
using Game.Combat;
using Game.Locomotion;
using Game.Menus;
using HutongGames.PlayMaker.Actions;
using UnityEngine;
using HeadsetFade = Game.Locomotion.HeadsetFade;

namespace Game.Adventure
{
    /// <summary>
    /// A gate's Challenge is won (docs/429-Adventure-and-Gates.md §4): before anything that can't be taken back (the seed eaten,
    /// the rooftop, the tree) one board asks: the gate's extra stage for more pieces, on to the tree with the pieces won, or home.
    /// Home keeps the win (the achievement and count, EXP, candies, unlocks) and leaves the pieces, whose number is on the card.
    /// The gate's win is raised once: here for Home, by Gate Exit for the tree.
    /// </summary>
    public static class GateEnd
    {
        public enum Answer { None, Tree, Extra, Home }

        /// <summary>The gate paths' own pieces: the four gear seeds and The Seed.</summary>
        public const int PathPieces = 5;

        /// <summary>The last answer, and how often Home was taken (for tests).</summary>
        public static Answer Last { get; private set; }
        public static int Homes { get; private set; }

        private static bool goingHome;
        // The seed pieces the player carried as the gate started: what they still have after leaving the gate's own.
        private static int carried = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Last = Answer.None;
            Homes = 0;
            goingHome = false;
            carried = -1;
        }

        /// <summary>A gate's Challenge starts.</summary>
        public static void Started() => carried = Carried();

        private static int Carried()
        {
            var inventory = Inventory.PlayerInventory.Instance;
            var piece = AdventureSettings.I.rooftop.pieceItem;
            return inventory != null && piece != null ? inventory.GetCount(piece) : -1;
        }

        // Home: this gate's pieces are left, as the board said; any from before it stay.
        private static void LeavePieces()
        {
            int more = carried >= 0 ? Carried() - carried : 0;
            if (more > 0) Inventory.PlayerInventory.Instance.TakeAway(AdventureSettings.I.rooftop.pieceItem, more);
            carried = -1;
        }

        /// <summary>A gate asks at its end (else it goes on as before: its extra, then the tree).</summary>
        public static bool Asks => AdventureSettings.On && !Practice.On &&
                                   (AdventureSettings.I.gates.homeOrTree || AdventureSettings.I.gates.askExtra);

        /// <summary>The pieces this gate's tree grows from: the gate's own and what its extra stage won.</summary>
        public static int Pieces(int fromGate) => fromGate + SeedsIntoSoil.BonusPieces;

        /// <summary>
        /// Asks, and waits for the answer. Extra: the gate whose extra stage is offered, or 0 for none. Game over meanwhile: never
        /// answered.
        /// </summary>
        public static IEnumerator Ask(int extra, int pieces, Action<Answer> answered)
        {
            var set = AdventureSettings.I.gates;
            var more = extra > 0 ? set.FindExtra(extra) : null;
            if (extra > 0 && (!set.askExtra || more == null))
            {
                // (Not asked about: it starts by itself, as before.)
                answered(Answer.Extra);
                yield break;
            }
            if (!set.homeOrTree && more == null)
            {
                answered(Answer.Tree);
                yield break;
            }
            while (Busy()) yield return null;
            var choices = new List<ChoiceBoard.Choice>();
            if (more != null)
                choices.Add(new ChoiceBoard.Choice { id = "extra", title = more.title, line = more.line, tag = more.gives, model = more.model, colour = new Color(0.36f, 0.22f, 0.08f) });
            choices.Add(new ChoiceBoard.Choice { id = "tree", title = "TO THE TREE", line = "Plant them, then the boss.", tag = Count(pieces), model = set.treeLook, colour = new Color(0.13f, 0.32f, 0.16f) });
            if (set.homeOrTree)
                choices.Add(new ChoiceBoard.Choice { id = "home", title = "RETURN HOME", line = "Your win counts.", tag = "LEAVES " + Count(pieces), model = set.homeLook, sure = "LEAVE " + pieces + "?" });
            var got = Answer.None;
            var board = ChoiceBoard.Open("GATE WON!", Count(pieces) + " of the Seed so far.", choices, id =>
            {
                got = id == "extra" ? Answer.Extra : id == "home" ? Answer.Home : Answer.Tree;
                return true;
            });
            while (got == Answer.None)
            {
                if (GameStages.ActiveState() == "Game Over")
                {
                    if (board != null) board.Close();
                    yield break;
                }
                yield return null;
                // (Closed by something else: the way on is never lost.)
                if (board == null && got == Answer.None) got = Answer.Tree;
            }
            Last = got;
            Debug.Log($"[Gate End] {got}: {pieces} pieces{(more != null ? ", the extra was offered" : "")}.");
            answered(got);
        }

        /// <summary>
        /// Asks about the tree or home and does what's picked (Tree: what the gate did before). For ends that aren't coroutines.
        /// </summary>
        public static void AskThen(int fromGate, Action tree)
        {
            if (!Asks)
            {
                tree();
                return;
            }
            var runner = new GameObject("Gate End Question").AddComponent<Runner>();
            runner.StartCoroutine(runner.AskThen(Pieces(fromGate), tree));
        }

        /// <summary>
        /// Home: the gate's win counts, the pieces are left, and the start rooftop loads fresh (as the pause menu's own way to the
        /// start). The stage must still stand as this is called: it says which gate was won. Runs by itself.
        /// </summary>
        public static void GoHome(float after = 0f)
        {
            if (goingHome) return;
            goingHome = true;
            Homes++;
            PlayerEvents.RaiseMilestone(PlayerEvents.GateWon);
            var runner = new GameObject("Gate Home").AddComponent<Runner>();
            runner.StartCoroutine(runner.Run(after));
        }

        private class Runner : MonoBehaviour
        {
            private bool leaving;

            public IEnumerator AskThen(int pieces, Action tree)
            {
                var got = Answer.None;
                yield return Ask(0, pieces, a => got = a);
                if (got == Answer.Tree) tree();
                else if (got == Answer.Home) GoHome();
                Destroy(gameObject);
            }

            public IEnumerator Run(float after)
            {
                leaving = true;
                if (after > 0f) yield return new WaitForSeconds(after);
                while (Busy()) yield return null;
                PauseMenu.BlockOpening(this);
                var fade = HeadsetFade.Find();
                if (fade != null) fade.FadeOut(0.8f);
                yield return new WaitForSeconds(0.9f);
                PauseMenu.AllowOpening(this);
                LeavePieces();
                var menu = FindAnyObjectByType<PauseMenu>(FindObjectsInactive.Include);
                if (menu != null) menu.ToTheStart();
                else Debug.LogError("[Gate End] No Pause Menu: no way home.");
            }

            private void OnDestroy()
            {
                if (!leaving) return;
                goingHome = false;
                PauseMenu.AllowOpening(this);
            }
        }

        private static string Count(int pieces) => pieces == 1 ? "1 PIECE" : pieces + " PIECES";

        // Down, getting up, a notice or the menu up, or the view fading.
        private static bool Busy()
        {
            var revive = PlayerRevive.Instance;
            var fade = HeadsetFade.Find();
            var notice = TutorialNotice.Find();
            return Time.timeScale <= 0f || Saving.Checkpoints.IsDying || (revive != null && revive.IsReviving) ||
                   (fade != null && fade.IsFading) || (notice != null && notice.IsShowing) || PauseMenu.IsPaused;
        }
    }
}
