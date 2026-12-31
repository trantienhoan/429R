using Game.Castle;
using UnityEngine;

namespace HutongGames.PlayMaker.Actions
{
    [ActionCategory("Story")]
    [Tooltip("The Connected Castle: which road this run takes, picked once at its start and kept. (Castle Flow.)")]
    public class CastleRoadStop : FsmStateAction
    {
        /// <summary>A new run (or one that goes on, with the road it had).</summary>
        public bool begins;

        public override void OnEnter()
        {
            CastleFlow.WallsStay(CastleRun.PickRoad(begins));
            Finish();
        }
    }

    [ActionCategory("Story")]
    [Tooltip("The Connected Castle: sends Castle on a castle run when What is so, else finishes. (Castle Flow.)")]
    public class CastleAsk : FsmStateAction
    {
        public enum What { OnCastle, StorageDone, BedroomDone }

        public What what;
        public FsmEvent castle;

        public override void OnEnter()
        {
            bool so = CastleRun.OnCastle && what switch
            {
                What.StorageDone => CastleRun.HasPiece(Game.Adventure.RoomPlan.Storage),
                What.BedroomDone => CastleRun.HasPiece(Game.Adventure.RoomPlan.Bedroom),
                _ => true,
            };
            if (so) Fsm.Event(castle);
            else Finish();
        }
    }

    [ActionCategory("Story")]
    [Tooltip("The Connected Castle: on a castle run Storage and the Bedroom stand up, a hallway between them. (Castle Flow.)")]
    public class CastleStand : FsmStateAction
    {
        public override void OnEnter()
        {
            if (CastleRun.OnCastle) CastleRun.StandStorage();
            Finish();
        }
    }

    [ActionCategory("Story")]
    [Tooltip("The Connected Castle: the player is in the hallway, before the Bedroom's door. In a run that goes on from here, the Bedroom stands up first. (Castle Flow.)")]
    public class CastleInBedroom : FsmStateAction
    {
        public override void OnEnter()
        {
            if (CastleRun.I == null)
            {
                CastleFlow.WallsStay(true);
                CastleRun.StandBedroom();
            }
            Game.Adventure.AdventureRun.SetRoute("main");
            Game.Adventure.AdventureRun.SetRoom("Bedroom");
            Finish();
        }
    }

    [ActionCategory("Story")]
    [Tooltip("The Connected Castle: waits till the player is in the Bedroom, its door shut behind them. Then its runner head comes. (Castle Flow.)")]
    public class CastleArrive : FsmStateAction
    {
        public override void OnEnter() => Look();
        public override void OnUpdate() => Look();

        private void Look()
        {
            if (CastleRun.I == null || CastleRun.I.Arrived) Finish();
        }
    }

    [ActionCategory("Story")]
    [Tooltip("The Connected Castle: the hat table comes sooner, can be tapped with full hands, and its hats outlive it. (Castle Flow.)")]
    public class CastleHatTable : FsmStateAction
    {
        public override void OnEnter()
        {
            if (CastleRun.OnCastle) CastleHats.Begin();
            Finish();
        }
    }

    [ActionCategory("Story")]
    [Tooltip("The Connected Castle: this room's piece is taken, so its door is unlocked, and GAMESTAGES waits here until the player is through and the next room is out. Not a castle run: sends Old Road at once. (Castle Flow.)")]
    public class CastleDoorStop : FsmStateAction
    {
        public string room;
        public FsmEvent oldRoad;

        // The candy of the way so far is offered here, while the player looks round the room; walking on leaves it, and it's
        // offered again at the next door.
        private const float CandyAfter = 2.5f, CandyFrom = 2.3f;
        private Game.Adventure.CandyChoice candy;
        private float candyAt;

        private bool open;

        public override void OnExit()
        {
            candy?.Close();
            candy = null;
        }

        public override void OnEnter()
        {
            open = false;
            candyAt = Time.time + CandyAfter;
            if (!CastleRun.OnCastle || CastleRun.I == null)
            {
                Fsm.Event(oldRoad);
                return;
            }
            open = CastleRun.I.RoomDone(room);
        }

        public override void OnUpdate()
        {
            var run = CastleRun.I;
            if (run == null) return;
            if (!open)
            {
                if (CastleRun.FlagUp(room)) open = run.RoomDone(room);
                return;
            }
            // The board floats in front of the eyes: at the door it steps aside, back in the room it comes again.
            var door = room == Game.Adventure.RoomPlan.Storage ? run.Door : run.WayOut;
            if (door.PlayerWithin(CandyFrom) || door.PlayerPast)
            {
                candy?.Close();
                candy = null;
                candyAt = Time.time + 1f;
            }
            else if (candy == null && Time.time > candyAt && Game.Adventure.CandyChoice.Waits(1)) candy = new Game.Adventure.CandyChoice(1);
            if (room == Game.Adventure.RoomPlan.Storage)
            {
                if (run.RoomReady) Finish();
                return;
            }
            if (!run.WentOut) return;
            run.HandBack();
            Finish();
        }
    }
}
