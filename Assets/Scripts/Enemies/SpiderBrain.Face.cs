using UnityEngine;

namespace Game.Enemies
{
    /// <summary>What a bug's drawn face should show (read by BugFace; looks only).</summary>
    public partial class SpiderBrain
    {
        /// <summary>Standing still with nothing to do (it may doze off).</summary>
        internal bool IsStandingAbout => state == State.Idle && !noticed;

        /// <summary>
        /// The face for what it's doing now: watching the player (Alert) looks different from coming at them (Attack), so
        /// the face warns too. A hit's hurt face and the sleepy one are BugFace's.
        /// </summary>
        internal BugMood Mood
        {
            get
            {
                if (state == State.Dead || state == State.PlayDead) return BugMood.Dead;
                if (barrelDizzy) return BugMood.Dizzy;
                // The white one never bites: it laughs at the player and runs.
                if (anomaly) return BugMood.Laugh;
                switch (state)
                {
                    case State.Idle:
                    case State.Wander:
                        return noticed ? BugMood.Alert : BugMood.Calm;
                    case State.Chase:
                    case State.Prepare:
                    case State.Attack:
                    case State.WebShot:
                    case State.Special:
                    case State.Cling:
                    case State.Gang:
                        return BugMood.Attack;
                    // Off after its bite: pleased with itself, unless the bite was blocked.
                    case State.Retreat:
                        return Time.time < hitShownUntil ? BugMood.Hurt : BugMood.Laugh;
                    case State.Dodge:
                        return BugMood.Laugh;
                    case State.Flinch:
                    case State.WingsOff:
                    case State.Panic:
                        return BugMood.Dizzy;
                    case State.Winged:
                        return wing is Wing.Tell or Wing.Dive ? BugMood.Attack : wing is Wing.Recoil or Wing.Drop or Wing.Flinch ? BugMood.Dizzy : BugMood.Alert;
                    default: // Appear, Notice, Circle, Flee, Hide
                        return BugMood.Alert;
                }
            }
        }
    }
}
