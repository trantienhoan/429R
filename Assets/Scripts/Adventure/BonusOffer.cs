using System;
using System.Collections.Generic;
using Game.Bonus;
using UnityEngine;

namespace Game.Adventure
{
    /// <summary>
    /// An earned bonus round asks first (docs/429-Adventure-and-Gates.md P0): play it, or take a small reward now and go on.
    /// Never both, once a run each (Adventure Run's keys), and a quit in between asks again. The small reward is candies straight
    /// into the pocket (no healing, no candy buffs, no achievement). In the Bedroom the rest stop's HEAL and GET A REST are on the
    /// same board.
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
            bool rest = set.rest.on && offer.key == RestBoard.WithBonus;
            if (rest) RestBoard.AddTo(choices, false);
            board = ChoiceBoard.Open("BONUS ROUND!", rest ? "You beat every bug before the seed. " + set.rest.line : "You beat every bug before the seed. Play, or take the small prize?", choices, Picked);
            if (rest && AdventureRun.IsSettled(RestBoard.HealKey)) board.Allow("heal", false);
        }

        private bool Picked(string id)
        {
            if (RestBoard.Do(id, board)) return false;
            // Answered: the key goes, and what it changes goes into the save with it.
            bool first = AdventureRun.Settle(offer.key);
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
            if (offer.key == RestBoard.WithBonus) RestBoard.Passed = true;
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

    /// <summary>The rest stop after the Bedroom: no clock, nothing hunts. Heal once a run, Get a Rest, or go on.</summary>
    public class RestBoard : MonoBehaviour
    {
        /// <summary>The bonus offered at the same stop (its board has the rest stop's buttons too).</summary>
        public const string WithBonus = "bonus.tower";
        public const string HealKey = "rest.heal";

        /// <summary>The player was at the stop's board already and went on.</summary>
        public static bool Passed { get; set; }

        public bool Over { get; private set; }

        private ChoiceBoard board;
        private ModelLook fire;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Passed = false;

        public static RestBoard Begin()
        {
            bool passed = Passed;
            Passed = false;
            if (passed || !AdventureSettings.On || !AdventureSettings.I.rest.on) return null;
            return new GameObject("Rest Stop").AddComponent<RestBoard>();
        }

        private void Start()
        {
            var set = AdventureSettings.I.rest;
            var choices = new List<ChoiceBoard.Choice>();
            AddTo(choices, true);
            board = ChoiceBoard.Open(set.title, set.line, choices, id =>
            {
                if (Do(id, board)) return false;
                Over = true;
                return true;
            });
            if (AdventureRun.IsSettled(HealKey)) board.Allow("heal", false);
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

        /// <summary>HEAL (while this run's is left), GET A REST and, alone, GO ON.</summary>
        public static void AddTo(List<ChoiceBoard.Choice> choices, bool goOn)
        {
            var set = AdventureSettings.I.rest;
            bool healed = AdventureRun.IsSettled(HealKey);
            choices.Add(new ChoiceBoard.Choice { id = "heal", title = healed ? "HEALED" : "HEAL (ONCE)", line = "", small = true, colour = new Color(0.5f, 0.14f, 0.2f) });
            choices.Add(new ChoiceBoard.Choice { id = "rest", title = "GET A REST", small = true });
            if (goOn) choices.Add(new ChoiceBoard.Choice { id = "go", title = "GO ON", small = true, colour = new Color(0.13f, 0.36f, 0.16f) });
        }

        /// <summary>One of the rest stop's own buttons: done here, the board stays (true).</summary>
        public static bool Do(string id, ChoiceBoard on)
        {
            if (id == "rest")
            {
                AdventureRun.SaveNow();
                var menu = FindAnyObjectByType<Game.Menus.PauseMenu>();
                if (menu != null) menu.GetARest();
                return true;
            }
            if (id != "heal") return false;
            if (AdventureRun.Settle(HealKey))
            {
                var set = AdventureSettings.I.rest;
                Game.Saving.PlayerBoosts.HealToFull();
                AdventureRun.SaveNow();
                var eyes = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
                TrialSound.Play(set.healSound, eyes, 0.8f);
                if (set.healEffect != null) Destroy(Instantiate(set.healEffect, eyes + Vector3.down * 0.5f, Quaternion.identity), 5f);
            }
            if (on != null) on.Allow("heal", false, "HEALED");
            return true;
        }
    }
}
