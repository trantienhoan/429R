using UnityEngine;

namespace Game.Locomotion
{
    /// <summary>
    /// A stage pumpkin (Pumpkin_3, 5, 7: the game waits for it to break) that gets out of the room (user, 2026-11-20:
    /// "When Pumpkin 3 5 7 somehow jumps out of the room and drop to fall edge, drop their health to 0"): over a fall
    /// edge's spot (at any height, so a fast fall past the edge's box still counts) or Drop metres below where it
    /// appeared, its health runs out, so the stage goes on. Not while it's held.
    /// Behind the room's walls (user 2026-11-28: "if the laughing pumpkin get outside of walls, make it find its way into
    /// the room, if can't, drop its health to 0"): one that can't walk (no Run Away Pumpkin, which runs back in by
    /// itself) can't find its way in, so after Behind Wall Seconds its health runs out too.
    /// Not the one the room waits for (user 2026-12-24): Stage Pumpkin Rescue puts that one back, with the health it had.
    /// </summary>
    [DisallowMultipleComponent]
    public class LostOutOfRoom : MonoBehaviour
    {
        [Tooltip("Lost once it's this far below where it appeared (m).")]
        [Min(0.5f)]
        [SerializeField] private float drop = 2.5f;
        [Tooltip("Behind the walls of the house room standing now this many seconds: lost (a runner runs back in instead).")]
        [Min(0f)]
        [SerializeField] private float behindWallSeconds = 3f;

        private float startY, next, behindSince = -1f;
        private bool done, runner;
        private UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable grab;

        private void Awake() => Game.Rooms.StagePumpkinRescue.Ensure(gameObject);

        private void Start()
        {
            startY = transform.position.y;
            grab = GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
            runner = GetComponent<Game.PlayGround.RunAwayPumpkin>() != null;
        }

        private void Update()
        {
            if (done || Time.time < next) return;
            next = Time.time + 0.25f;
            if (grab != null && grab.isSelected)
            {
                behindSince = -1f;
                return;
            }
            var at = transform.position;
            bool below = at.y < startY - drop;
            bool overEdge = false;
            if (!below)
            {
                // Over an edge's spot: the edge's own box, from far below to well above.
                for (float y = -6f; y <= 3f && !overEdge; y += 1.5f) overEdge = FallEdge.Covers(new Vector3(at.x, startY + y, at.z));
            }
            string why = below ? "fell" : "over a fall edge";
            if (!below && !overEdge)
            {
                if (runner || !Game.Rooms.RoomKit.BehindWall(at))
                {
                    behindSince = -1f;
                    return;
                }
                if (behindSince < 0f) behindSince = Time.time;
                if (Time.time - behindSince < behindWallSeconds) return;
                why = "behind the room's walls, no way in";
            }
            // The one the room waits for (or a young one the player had no part in): back in the room instead.
            var outcome = Game.Rooms.StagePumpkinRescue.Lost(gameObject, why);
            if (outcome != Game.Rooms.RescueOutcome.NotObjective)
            {
                behindSince = -1f;
                if (outcome == Game.Rooms.RescueOutcome.Returned) startY = transform.position.y;
                return;
            }
            done = true;
            Debug.Log($"[Lost Out Of Room] {name} got out of the room ({why}): its health runs out.");
            FallEdge.RunOut(gameObject);
        }
    }
}
