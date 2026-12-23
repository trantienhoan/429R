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
        private static readonly Color Warm = new(0.36f, 0.22f, 0.08f), Cool = new(0.12f, 0.26f, 0.42f);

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
                                             !FreePlay.On && AdventureSettings.I.gates.For(gate).Any();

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

        private static void First(int gate)
        {
            var set = AdventureSettings.I.gates;
            var games = set.For(gate).ToList();
            var main = set.FindChallenge(gate);
            var choices = new List<ChoiceBoard.Choice>
            {
                new() { id = "challenge", title = main != null ? main.title : "CHALLENGE", line = main != null ? main.line : "", tag = main != null ? main.gives : "SEED PIECES", model = main?.model, colour = Warm },
                new() { id = "free", title = "FREE PLAY", line = games.Count == 1 ? Nice(games[0].title) : games.Count + " games to pick from", tag = "JUST FOR FUN", model = set.freeLook, colour = Cool },
            };
            string lastId = FreePlayBests.LastAt(gate);
            var last = lastId != null ? games.Find(a => a.id == lastId) : null;
            if (last != null) choices.Add(new ChoiceBoard.Choice { id = "last", title = last.title, line = "The last one again.", tag = "JUST FOR FUN", model = last.model, colour = Cool });
            choices.Add(new ChoiceBoard.Choice { id = "no", title = "NOT NOW", small = true });
            board = ChoiceBoard.Open("GATE " + gate, "Free Play gives nothing and costs nothing.", choices, id =>
            {
                switch (id)
                {
                    case "challenge":
                        var go = challenge;
                        Forget();
                        go?.Invoke();
                        break;
                    case "free":
                        Games(gate, 0, Start, () => First(gate));   // (another board takes its place)
                        break;
                    case "last":
                        Start(last);
                        break;
                    default:
                        Forget();
                        break;
                }
                return true;
            });
            if (GameStages.ActiveState() != "Stage 1 - The Start") board.Allow("challenge", false, "NOT YET");
            string why = FreePlay.WhyNot();
            if (why == null)
            {
                // Its corner: the medals, and one bang on the pan for the last game (or the first there is).
                var again = last ?? games[0];
                GateLobby.Open(gate, board, "BANG IT: " + again.title, () => Bang(again, Start));
                return;
            }
            board.Allow("free", false);
            board.Allow("last", false);
            Debug.Log("[Free Play] Not now: " + why + ".");
        }

        // The gate's games, six a page.
        private static void Games(int gate, int page, Action<AdventureSettings.Activity> picked, Action back)
        {
            var all = AdventureSettings.I.gates.For(gate).ToList();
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

        private static string Nice(string title) => title.Length < 2 ? title : title[0] + title.Substring(1).ToLowerInvariant();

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
