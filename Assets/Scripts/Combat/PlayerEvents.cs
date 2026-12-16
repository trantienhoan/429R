using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Game.Combat
{
    /// <summary>
    /// What the player does, in one place, for the achievements and stats (Game.Steam.Achievements): a throw, a grab,
    /// being hurt, dying. The scripts that see it happen raise these; listening never changes the game.
    /// </summary>
    public static class PlayerEvents
    {
        /// <summary>A real throw (Throw Assist: let go at its Min Speed or faster): the thing and its speed (m/s).</summary>
        public static event Action<Rigidbody, float> Thrown;

        /// <summary>The player took hold of something with a hand (Hit Rumble On Grab sees every grab).</summary>
        public static event Action<XRGrabInteractable> Grabbed;

        /// <summary>The player's health went down from a hit (Damage Vignette): how much. Poison and other set health come
        /// through Player Boosts' Health Set instead.</summary>
        public static event Action<float> Hurt;

        /// <summary>The player died (the Revive? state's Try Revive, every death, revived or not): true for a death that
        /// costs nothing (the back road runner's catch).</summary>
        public static event Action<bool> Died;

        /// <summary>
        /// A one-off moment that has no event of its own (its name: one of the constants below), raised where it happens.
        /// </summary>
        public static event Action<string> Milestone;

        /// <summary>A gate's end began (Gate Exit), won: the player goes back to the rooftop with The_Seed.</summary>
        public const string GateWon = "GateWon";
        /// <summary>Gate 3's Snowball Bowling bonus: every round won.</summary>
        public const string BowlingAllWon = "BowlingAllWon";
        /// <summary>The Totem tower bonus round: all its floors broken in time.</summary>
        public const string TotemToppled = "TotemToppled";
        /// <summary>A bug clinging to the face was knocked off (slapped, punched or hit).</summary>
        public const string ClingKnockedOff = "ClingKnockedOff";
        /// <summary>The player walked into a secret room (bedroom or living room).</summary>
        public const string SecretRoomFound = "SecretRoomFound";
        /// <summary>A picture puzzle was finished.</summary>
        public const string PuzzleSolved = "PuzzleSolved";
        /// <summary>The big picture puzzle (a Big frame, Picture_Hang_8) was finished, right after Puzzle Solved.</summary>
        public const string BigPuzzleSolved = "BigPuzzleSolved";
        /// <summary>The big boss was beaten (Boss Win Power: one more win in the save).</summary>
        public const string BossBeaten = "BossBeaten";

        public static void RaiseThrown(Rigidbody thing, float speed) => Thrown?.Invoke(thing, speed);
        public static void RaiseGrabbed(XRGrabInteractable grab) => Grabbed?.Invoke(grab);
        public static void RaiseHurt(float amount) => Hurt?.Invoke(amount);
        public static void RaiseDied(bool withoutLoss) => Died?.Invoke(withoutLoss);
        public static void RaiseMilestone(string name) => Milestone?.Invoke(name);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Thrown = null;
            Grabbed = null;
            Hurt = null;
            Died = null;
            Milestone = null;
        }
    }
}
