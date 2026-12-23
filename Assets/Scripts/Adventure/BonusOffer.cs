using System;
using System.Collections.Generic;
using Game.Bonus;
using UnityEngine;

namespace Game.Adventure
{
    /// <summary>
    /// An earned bonus round asks first (docs/429-Adventure-and-Gates.md P0): play it, or take a small reward now and go on.
    /// Never both, once a run each (Adventure Run's keys), and a quit in between asks again. The small reward is candies straight
    /// into the pocket (no healing, no candy buffs, no achievement). In the Bedroom the stop's small HEAL is on the same board
    /// (while it helps), and no second board comes after it.
    /// </summary>
    public class BonusOffer
    {
        private readonly AdventureSettings.Offer offer;
        private readonly Action play, skip;
        private ChoiceBoard board;

        public bool Open => board != null;

        /// <summary>The offer for a round's prefab, or null: it starts by itself, as before.</summary>
        public static AdventureSettings.Offer For(GameObject round)
        {
            if (!AdventureSettings.On || !AdventureSettings.I.offers.on || round == null) return null;
            return AdventureSettings.I.offers.Find(round.name);
        }

        /// <summary>The player earned it and never answered (they left the game).</summary>
        public static bool Waits(AdventureSettings.Offer offer) => offer != null && AdventureRun.Pending == offer.key;

        public BonusOffer(AdventureSettings.Offer offer, Action play, Action skip)
        {
            this.offer = offer;
            this.play = play;
            this.skip = skip;
            AdventureRun.SetPending(offer.key);
            AdventureRun.SaveNow();
            var set = AdventureSettings.I;
            var choices = new List<ChoiceBoard.Choice>
            {
                new() { id = "play", title = offer.title, line = offer.line, tag = offer.time, model = offer.model, colour = new Color(0.36f, 0.22f, 0.08f) },
                new() { id = "take", title = $"{offer.candies} CANDIES", line = "Take them and go on.", tag = "NO GAME", model = set.offers.candyLook },
            };
            // (The Bedroom's stop: a small HEAL too, while it helps. It never answers the offer.)
            bool heal = set.rest.on && offer.key == RestBoard.WithBonus && RestBoard.CanHeal();
            if (heal) RestBoard.AddHeal(choices);
            board = ChoiceBoard.Open("BONUS ROUND!", "You beat every bug before the seed. Play, or take the small prize?", choices, Picked);
        }

        private bool Picked(string id)
        {
            if (RestBoard.Do(id, board)) return false;
            if (id != "play" && id != "take") return false;
            // Answered: the key goes, and what it changes goes into the save with it.
            bool first = AdventureRun.Settle(offer.key);
            // (The Bedroom's stop was this board: no second one after the round.)
            if (offer.key == RestBoard.WithBonus) RestBoard.Pass();
            if (id == "play")
            {
                AdventureRun.SaveNow();
                board = null;
                if (first) play(); else skip();
                return true;
            }
            if (first) Pay();
            AdventureRun.SaveNow();
            board = null;
            skip();
            return true;
        }

        private void Pay()
        {
            var set = AdventureSettings.I.offers;
            var inventory = Game.Inventory.PlayerInventory.Instance;
            int got = inventory != null && set.candy != null ? inventory.Add(set.candy, offer.candies) : 0;
            Debug.Log($"[Adventure] {offer.key}: {got} candies instead of the round.");
            var eyes = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
            TrialSound.Play(set.paidSound, eyes, 0.8f);
            var notice = UnityEngine.Object.FindAnyObjectByType<Game.Leveling.LevelUpNotice>();
            if (notice != null) notice.ShowTitleCard($"+{got} CANDIES", "Straight into your pocket.", 2f);
        }

        /// <summary>The state was left (dead, the game over): the board goes. The offer still waits, unless a game over ends it.</summary>
        public void Close()
        {
            if (board != null) board.Close();
            board = null;
        }
    }

    /// <summary>
    /// The stop after the Bedroom: no clock, nothing hunts. Hurt, with this run's one heal left: HEAL or FIGHT ON, and either
    /// goes on. Full, or the heal used: it goes on by itself. The heal is the run's one, shared with the rooftop's seed board.
    /// </summary>
    public class RestBoard : MonoBehaviour
    {
        /// <summary>The bonus offered at the same stop (its board has the HEAL too).</summary>
        public const string WithBonus = "bonus.tower";
        public const string HealKey = "rest.heal";

        public bool Over { get; private set; }

        // The run whose stop was the bonus board already (null: none): no second board.
        private static string passedIn;
        private ChoiceBoard board;
        private ModelLook fire;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => passedIn = null;

        /// <summary>The player was at the stop's board already (the bonus offer) this run.</summary>
        public static bool Passed => passedIn != null && passedIn == AdventureRun.Id;
        public static void Pass() => passedIn = AdventureRun.Id;

        /// <summary>The stop's board, or null: nothing to ask (it goes on at once).</summary>
        public static RestBoard Begin()
        {
            bool passed = Passed;
            passedIn = null;
            if (passed || !AdventureSettings.On || !AdventureSettings.I.rest.on || !CanHeal()) return null;
            return new GameObject("Rest Stop").AddComponent<RestBoard>();
        }

        private void Start()
        {
            var set = AdventureSettings.I.rest;
            var choices = new List<ChoiceBoard.Choice>();
            AddHeal(choices);
            choices.Add(new ChoiceBoard.Choice { id = "go", title = "FIGHT ON", small = true, colour = new Color(0.13f, 0.36f, 0.16f) });
            board = ChoiceBoard.Open(set.title, set.line, choices, id =>
            {
                if (id == "heal") TryHeal();
                else if (id != "go") return false;
                Over = true;
                return true;
            });
            var eyes = Camera.main != null ? Camera.main.transform : null;
            if (set.campfire == null || eyes == null) return;
            var ahead = Vector3.ProjectOnPlane(eyes.forward, Vector3.up).normalized;
            var rig = eyes.GetComponentInParent<Unity.XR.CoreUtils.XROrigin>();
            transform.position = new Vector3(eyes.position.x, rig != null ? rig.transform.position.y : 0f, eyes.position.z) + ahead * 2.2f;
            fire = ModelLook.Make(set.campfire, transform, 0.7f, true);
            if (fire != null) fire.Turn = 0f;
        }

        public void Close()
        {
            if (board != null) board.Close();
            Destroy(gameObject);
        }

        /// <summary>The small HEAL (ONCE) button.</summary>
        public static void AddHeal(List<ChoiceBoard.Choice> choices) =>
            choices.Add(new ChoiceBoard.Choice { id = "heal", title = "HEAL (ONCE)", line = "", small = true, colour = new Color(0.5f, 0.14f, 0.2f) });

        /// <summary>This run's heal is left and would help: the player is alive and under their (upgraded) cap.</summary>
        public static bool CanHeal()
        {
            if (!AdventureSettings.On || AdventureRun.IsSettled(HealKey)) return false;
            return Game.Saving.PlayerBoosts.TryGetHealthAndCap(out float health, out float cap) && health > 0f && health < cap - 0.5f;
        }

        /// <summary>
        /// The run's one heal, to the cap (never lowers health over it): checked first, the key and the health change
        /// together, one save, one sound. False: nothing was spent (full, used, refused, no health).
        /// </summary>
        public static bool TryHeal()
        {
            if (!CanHeal() || !AdventureRun.Settle(HealKey)) return false;
            Game.Saving.PlayerBoosts.HealToFull();
            AdventureRun.SaveNow();
            var set = AdventureSettings.I.rest;
            var eyes = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
            TrialSound.Play(set.healSound, eyes, 0.8f);
            if (set.healEffect != null) Destroy(Instantiate(set.healEffect, eyes + Vector3.down * 0.5f, Quaternion.identity), 5f);
            Debug.Log("[Adventure] The run's heal is used.");
            return true;
        }

        /// <summary>The HEAL button on a board that stays: done here (true), the button dimmed.</summary>
        public static bool Do(string id, ChoiceBoard on)
        {
            if (id != "heal") return false;
            bool healed = TryHeal();
            if (on != null) on.Allow("heal", false, healed || AdventureRun.IsSettled(HealKey) ? "HEALED" : "FULL");
            return true;
        }
    }
}
