using System;
using System.Collections.Generic;
using System.Linq;
using HutongGames.PlayMaker;

namespace Game.Adventure
{
    /// <summary>
    /// Changes a running PlayMaker FSM in memory only: adds states, points transitions elsewhere. The scene and its asset stay
    /// as they are, so a scene load without the patch is the original flow. Every change is noted, and what can't be done
    /// (a state renamed since) is said, not guessed.
    /// </summary>
    public class FlowPatch
    {
        private readonly Fsm fsm;
        public readonly List<string> Done = new();
        public readonly List<string> Problems = new();

        public FlowPatch(PlayMakerFSM on) => fsm = on.Fsm;

        public bool Has(string state) => fsm.GetState(state) != null;

        /// <summary>A new state with these actions, going to Next when it finishes (FINISHED).</summary>
        public FsmState Add(string name, string next, params FsmStateAction[] actions)
        {
            if (Has(name))
            {
                Problems.Add($"'{name}' is there already");
                return fsm.GetState(name);
            }
            var state = new FsmState(fsm) { Name = name };
            state.Actions = actions;
            state.Transitions = Array.Empty<FsmTransition>();
            fsm.States = fsm.States.Append(state).ToArray();
            foreach (var a in actions) a.Init(state);
            if (next != null) On(name, "FINISHED", next);
            Done.Add("+ " + name);
            return state;
        }

        /// <summary>State goes to Next on this event (its transition is made when there's none).</summary>
        public bool On(string state, string eventName, string next)
        {
            var from = fsm.GetState(state);
            var to = fsm.GetState(next);
            if (from == null || to == null)
            {
                Problems.Add($"no '{(from == null ? state : next)}' ({state} > {eventName} > {next})");
                return false;
            }
            var t = from.Transitions.FirstOrDefault(x => x.EventName == eventName);
            if (t == null)
            {
                t = new FsmTransition { FsmEvent = FsmEvent.GetFsmEvent(eventName) };
                from.Transitions = from.Transitions.Append(t).ToArray();
            }
            string was = t.ToState;
            t.ToState = next;
            t.ToFsmState = to;
            Done.Add($"{state} > {eventName} > {next}" + (string.IsNullOrEmpty(was) || was == next ? "" : $" (was {was})"));
            return true;
        }

        /// <summary>Every transition of State that goes to Old goes to Next instead. False: it has none.</summary>
        public bool Repoint(string state, string old, string next)
        {
            var from = fsm.GetState(state);
            var to = fsm.GetState(next);
            var found = from?.Transitions.Where(t => t.ToState == old).ToArray();
            if (from == null || to == null || found.Length == 0)
            {
                Problems.Add($"'{state}' doesn't go to '{old}'" + (to == null ? $", and there's no '{next}'" : ""));
                return false;
            }
            foreach (var t in found)
            {
                t.ToState = next;
                t.ToFsmState = to;
            }
            Done.Add($"{state} > {next} (was {old})");
            return true;
        }

        /// <summary>One more action at the end of a state.</summary>
        public bool Append(string state, FsmStateAction action)
        {
            var at = fsm.GetState(state);
            if (at == null)
            {
                Problems.Add($"no '{state}'");
                return false;
            }
            action.Init(at);
            at.Actions = at.Actions.Append(action).ToArray();
            Done.Add($"{state}: {action.GetType().Name} added");
            return true;
        }
    }
}
