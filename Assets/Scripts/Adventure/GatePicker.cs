using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Game.Adventure
{
    /// <summary>
    /// What a gate asks as the player has stood on its circle, or picked its card on the Fairy's board (docs §4): the Challenge
    /// (the gate as it always was), one of its Free Play games, or not now. Nothing starts before a press here. The same board
    /// from both ways in; a walk off the circle is a no.
    /// </summary>
    public static class GatePicker
    {
        private const int APage = 6;
        public const float CardGlow = 2.2f;
        private const float CardRock = 35f;
        private static readonly Color Cool = new(0.12f, 0.26f, 0.42f);

        private static ChoiceBoard board;
        private static object asker;
        private static Action challenge;
        private static Vector3 home;
        private static float yaw;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Forget();

        /// <summary>Its board is up.</summary>
        public static bool IsOpen => board != null && ChoiceBoard.Current == board;

        /// <summary>The gate's number from its bool ("Gate_2"), or 0.</summary>
        public static int GateOf(string boolName) =>
            boolName != null && boolName.StartsWith("Gate_") && int.TryParse(boolName.Substring(5), out int n) ? n : 0;

        /// <summary>
        /// This gate asks (else its Challenge starts by itself, as before). The demo has no gates: its circle keeps leading to
        /// the demo's end.
        /// </summary>
        public static bool Asks(int gate) => gate > 0 && AdventureSettings.On && AdventureSettings.I.gates.picker && !Steam.DemoBuild.IsDemo &&
                                             !FreePlay.On;

        /// <summary>
        /// Its old challenge is gone (user, 2026-12-25): when it can't ask, nothing starts, whatever is switched off. (The demo's
        /// circle isn't a gate: it leads to the demo's end.)
        /// </summary>
        public static bool Retired(int gate) => gate > 0 && !Steam.DemoBuild.IsDemo;

        /// <summary>
        /// Opens it. Start: what the gate did before. Back: where a Free Play game brings the player back to, outside the circle.
        /// </summary>
        public static void Open(object by, int gate, Action start, Vector3 back, float backYaw)
        {
            asker = by;
            challenge = start;
            home = back;
            yaw = backYaw;
            First(gate);
        }

        /// <summary>The one who opened it takes it back (the player walked off).</summary>
        public static void Cancel(object by)
        {
            if (asker == null || asker != by) return;
            if (IsOpen) board.Close();
            Forget();
        }

        private static void Forget()
        {
            board = null;
            asker = null;
            challenge = null;
        }

        private static void First(int gate) => Range(gate);

        // Gate 1's slime field: its two games and BACK, on one board. Defend the Pot is retired (user, 2026-12-25: "Remove all
        // legacy gate challenges and their entrances. Do not relocate them."): a gate with nothing on is closed for now.
        private static void Range(int gate)
        {
            var games = AdventureSettings.I.gates.For(gate).ToList();
            string why = FreePlay.WhyNot();
            // (Its two games are there to win it with.)
            bool seal = gate == 1 && games.Count(a => WinterRangeSettings.IsRange(a.kind)) > 1 && Arsenal.Sealed;
            var choices = games.Select(a =>
            {
                string best = FreePlayBests.BestLine(a);
                return new ChoiceBoard.Choice { id = a.id, title = a.title, line = a.line, tag = best.Length > 0 ? best : a.time, model = a.model, colour = Cool, wide = a.kind == AdventureSettings.Kind.LastTower };
            }).ToList();
            choices.Add(new ChoiceBoard.Choice { id = "no", title = "BACK", small = true });
            board = ChoiceBoard.Open(gate == 2 ? "BOXING CLUB" : gate == 3 ? "WINTER SPORTS CLUB" : "SLIME RANGE",
                games.Count == 0 ? "Closed for now." : "Just for fun.", choices, id =>
            {
                if (id == "no") Forget();
                else Start(games.Find(a => a.id == id));
                return true;
            }, strip: seal ? ArsenalCrest.High : 0f, low: true);
            if (seal) ArsenalCrest.Put(board);
            // (A dark weapon on a dark card: lit by its own colours.)
            Light(board);
            if (games.Count == 0) return;
            if (why == null)
            {
                string lastId = FreePlayBests.LastAt(gate);
                var again = games.Find(a => a.id == lastId) ?? games[0];
                GateLobby.Open(gate, board, "BANG IT: " + again.title, () => Bang(again, Start));
                return;
            }
            foreach (var a in games) board.Allow(a.id, false);
            board.Say("Not now.");
            Debug.Log("[Free Play] Not now: " + why + ".");
        }

        /// <summary>A board's models shine by themselves and rock with their front to the player.</summary>
        public static void Light(ChoiceBoard board)
        {
            foreach (var look in board.GetComponentsInChildren<ModelLook>(true))
            {
                look.Glow(CardGlow);
                // (A thin one like the bow leans on its card and stays so.)
                if (look.Turn <= 0f) continue;
                look.Face = look.Deep ? 90f : 0f;
                look.Rock = CardRock;
            }
        }

        // The gate's games, six a page.
        private static void Games(int gate, int page, Action<AdventureSettings.Activity> picked, Action back)
        {
            var all = AdventureSettings.I.gates.For(gate).ToList();
            if (all.Count == 0)
            {
                picked(null);
                return;
            }
            int pages = Mathf.Max(1, (all.Count + APage - 1) / APage);
            page %= pages;
            var choices = all.Skip(page * APage).Take(APage).Select(a =>
            {
                string best = FreePlayBests.BestLine(a);
                return new ChoiceBoard.Choice { id = a.id, title = a.title, line = a.line, tag = best.Length > 0 ? best : a.time, model = a.model };
            }).ToList();
            if (pages > 1) choices.Add(new ChoiceBoard.Choice { id = "more", title = $"MORE ({page + 1} OF {pages})", small = true });
            choices.Add(new ChoiceBoard.Choice { id = "back", title = back != null ? "BACK" : "HOME", small = true });
            board = ChoiceBoard.Open("FREE PLAY", "Pick a game.", choices, id =>
            {
                if (id == "more") Games(gate, page + 1, picked, back);
                else if (id != "back") picked(all.Find(a => a.id == id));
                else if (back != null) back();
                else picked(null);
                return true;
            });
            string lastId = FreePlayBests.LastAt(gate);
            var again = all.Find(a => a.id == lastId) ?? all[0];
            GateLobby.Open(gate, board, "BANG IT: " + again.title, () => Bang(again, picked));
        }

        // The pan: that game at once, whatever board is up.
        private static void Bang(AdventureSettings.Activity a, Action<AdventureSettings.Activity> picked)
        {
            if (IsOpen) board.Close();
            picked(a);
        }

        private static void Start(AdventureSettings.Activity a)
        {
            var back = home;
            float turn = yaw;
            Forget();
            if (a == null) return;
            if (a.kind == AdventureSettings.Kind.DrawOpponent) FreePlay.VisitWorkshop();
            else FreePlay.Go(a, back, turn);
        }

        /// <summary>The same gate's games again from inside one; null picked: home.</summary>
        public static void OtherGames(int gate, Action<AdventureSettings.Activity> picked)
        {
            asker = null;
            Games(gate, 0, a =>
            {
                Forget();
                picked(a);
            }, null);
        }

        /// <summary>
        /// Where a game brings the player back to: Metres from a circle's middle towards the rooftop's, on the floor.
        /// </summary>
        public static Vector3 Beside(Vector3 circle, float metres)
        {
            var roof = Gates.GateExit.Global("Rooftop_Base");
            var way = (roof != null ? roof.transform.position : Vector3.zero) - circle;
            way.y = 0f;
            var at = circle + (way.sqrMagnitude > 0.01f ? way.normalized : Vector3.back) * metres;
            if (Physics.Raycast(at + Vector3.up * 1.2f, Vector3.down, out var hit, 4f, LayerMask.GetMask("Teleport"), QueryTriggerInteraction.Ignore)) at.y = hit.point.y;
            return at;
        }
    }
}
