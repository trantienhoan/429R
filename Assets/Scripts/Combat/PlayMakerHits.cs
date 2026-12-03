using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// For PlayMaker breakables that judge a hit by its speed alone: a "Damage" FSM that stores the hit's speed in its
    /// "collisionForce" float and checks it in a "Check force" state (the whack pumpkins, the old breakables). Judge puts
    /// in the hit's real strength instead (a punch's power, a weapon's) and has the FSM check again. Fist does it for
    /// punches, Fair Hits for weapons.
    /// </summary>
    public static class PlayMakerHits
    {
        public const string DamageFsm = "Damage";
        public const string ForceVariable = "collisionForce";
        public const string CheckState = "Check force";

        /// <summary>
        /// Collision Events Fair Hits has switched off (so only the player's hits count): they still mark a state as
        /// listening for a hit.
        /// </summary>
        public static readonly HashSet<HutongGames.PlayMaker.Actions.CollisionEvent> Muted = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Muted.Clear();

        /// <summary>
        /// Has the Damage FSMs on <paramref name="hit"/> judge this collision with <paramref name="force"/> as its force,
        /// if they're waiting for a hit, or have just turned this very hit down by its speed alone (the FSM heard the
        /// collision first). A hit that already counted isn't counted again.
        /// </summary>
        public static void Judge(GameObject hit, Collision collision, float force)
        {
            bool charged = false;
            foreach (var fsm in hit.GetComponents<PlayMakerFSM>())
            {
                if (!fsm.enabled || fsm.FsmName != DamageFsm) continue;
                var variable = fsm.FsmVariables.FindFsmFloat(ForceVariable);
                if (variable == null || Array.Find(fsm.FsmStates, state => state.Name == CheckState) == null) continue;
                // Already hurt by this hit (or by one just before): not twice.
                if (!Waiting(fsm) && !JustJudged(fsm, variable.Value, collision)) continue;
                // A Fairy palm charge (Fairy Hand, user 2026-12-03): the player's next hit counts harder.
                if (!charged && FairyHand.StoredCharge > 0f && HeldThings.ByPlayer(collision))
                {
                    charged = true;
                    var spot = collision.contactCount > 0 ? collision.GetContact(0).point : hit.transform.position;
                    force *= FairyHandsSettings.Instance.DamageTimes(FairyHand.SpendCharge(spot));
                }
                variable.Value = force;
                fsm.SetState(CheckState);
                // A whack that counts splashes (Hit Settings' Hit Splash), on Fair Hits' enemies (the whack pumpkins)
                // only, not the old breakables a punch also judges here.
                if (Counts(fsm, force) && hit.TryGetComponent<FairHits>(out var enemy))
                {
                    var at = collision.contactCount > 0 ? collision.GetContact(0).point : hit.transform.position;
                    HitSettings.Shared.PlayEffect(at, new HitResult(force, 1f, false), WhackSplashSize, enemy);
                }
            }
        }

        // The whack pumpkins are big: their splash is this much bigger than a spider's.
        private const float WhackSplashSize = 1.25f;

        // Each Damage FSM's threshold: the float its Check Force state compares the force with (null: none found).
        private static readonly Dictionary<int, HutongGames.PlayMaker.Actions.FloatCompare> thresholds = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetThresholds() => thresholds.Clear();

        // Force passes the FSM's own threshold (Whack 6: over 12, Whack 7: over 15): one whack.
        private static bool Counts(PlayMakerFSM fsm, float force)
        {
            int id = fsm.GetInstanceID();
            if (!thresholds.TryGetValue(id, out var compare))
            {
                var check = Array.Find(fsm.FsmStates, state => state.Name == CheckState);
                if (check != null)
                {
                    foreach (var action in check.Actions)
                    {
                        if (action is HutongGames.PlayMaker.Actions.FloatCompare found && found.float1 != null &&
                            found.float1.Name == ForceVariable && found.float2 != null) { compare = found; break; }
                    }
                }
                if (thresholds.Count >= 256) thresholds.Clear();
                thresholds[id] = compare;
            }
            return compare != null && force > compare.float2.Value + (compare.tolerance != null ? compare.tolerance.Value : 0f);
        }

        // Waiting for a hit, or checking one (the whack pumpkins' "wait for collision" too), or in any state that listens
        // for a hit's force (a whack pumpkin's laugh, which a real hit cuts short).
        private static bool Waiting(PlayMakerFSM fsm)
        {
            string state = fsm.ActiveStateName;
            if (string.Equals(state, "Wait for Collision", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(state, "shake", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(state, CheckState, StringComparison.OrdinalIgnoreCase)) return true;
            var active = fsm.Fsm.ActiveState;
            if (active == null) return false;
            foreach (var action in active.Actions)
            {
                if (action is HutongGames.PlayMaker.Actions.CollisionEvent listens && (listens.Enabled || Muted.Contains(listens)) &&
                    listens.storeForce != null && listens.storeForce.Name == ForceVariable) return true;
            }
            return false;
        }

        // It has just turned this very hit down by its speed alone: it went on from Check Force with this collision's
        // speed as its force, and not to where a hit that counts goes ("next": it already counted, not twice).
        private static bool JustJudged(PlayMakerFSM fsm, float force, Collision collision)
        {
            var before = fsm.Fsm.PreviousActiveState;
            if (before == null || !string.Equals(before.Name, CheckState, StringComparison.OrdinalIgnoreCase) ||
                Mathf.Abs(force - collision.relativeVelocity.magnitude) >= 0.01f) return false;
            foreach (var passed in before.Transitions)
            {
                if (passed.EventName == "next" && passed.ToState == fsm.ActiveStateName) return false;
            }
            return true;
        }
    }
}
