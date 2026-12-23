using Game.Adventure;

namespace HutongGames.PlayMaker.Actions
{
    [ActionCategory("Story")]
    [Tooltip("The quiet stop on the rooftop: the seed on its pedestal, PLANT THE SEED and the run's HEAL. Finishes once it's " +
             "planted. (Adventure Flow puts it in GAMESTAGES' Rooftop Rest state as the game runs.)")]
    public class RooftopRestStop : FsmStateAction
    {
        private RooftopRest rest;

        public override void OnEnter() => rest = RooftopRest.Begin();

        public override void OnUpdate()
        {
            if (rest != null && rest.Planted) Finish();
        }

        public override void OnExit()
        {
            if (rest != null) rest.Leave();
            rest = null;
        }
    }

    [ActionCategory("Story")]
    [Tooltip("The FIGHT ON stop after the Bedroom, with no clock: hurt with the run's heal left, HEAL or FIGHT ON; else it " +
             "goes on at once. (Adventure Flow; the state keeps its old name, Rest Stop.)")]
    public class RestStop : FsmStateAction
    {
        private RestBoard rest;

        public override void OnEnter()
        {
            rest = RestBoard.Begin();
            if (rest == null) Finish();
        }

        public override void OnUpdate()
        {
            if (rest == null || rest.Over) Finish();
        }

        public override void OnExit()
        {
            if (rest != null) rest.Close();
            rest = null;
        }
    }

    [ActionCategory("Story")]
    [Tooltip("The game goes on from a checkpoint with a bonus round still unanswered: brings the room it's played in back (cleared, " +
             "its walls down) and sends Pending. Nothing waiting: finishes. (Adventure Flow.)")]
    public class BonusStillWaits : FsmStateAction
    {
        public string key;
        public string roomPoint;
        public string roomGlobal;
        public string wallsDown;
        public float scale = 1f;
        public FsmEvent pending;

        private float at;
        private int step;

        public override void OnEnter()
        {
            step = 0;
            if (!AdventureSettings.On || AdventureRun.Pending != key)
            {
                Finish();
                return;
            }
            RoomFor(roomPoint)?.SetActive(true);
            at = UnityEngine.Time.time;
        }

        public override void OnUpdate()
        {
            var room = FsmVariables.GlobalVariables.FindFsmGameObject(roomGlobal);
            if (step == 0 && UnityEngine.Time.time - at > 0.6f && room != null && room.Value != null)
            {
                step = 1;
                room.Value.transform.localScale = UnityEngine.Vector3.one * scale;
                if (room.Value.TryGetComponent(out UnityEngine.Animator walls)) walls.Play(wallsDown);
            }
            else if (UnityEngine.Time.time - at > (step == 1 ? 1.6f : 6f))
            {
                Finish();
                Fsm.Event(pending);
            }
        }

        private static UnityEngine.GameObject RoomFor(string name)
        {
            foreach (var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (root.name != "Room_Bases") continue;
                var t = root.transform.Find(name);
                return t != null ? t.gameObject : null;
            }
            return null;
        }
    }
}
