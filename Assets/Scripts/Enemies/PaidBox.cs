using System.Collections.Generic;
using UnityEngine;
using FsmFloat = HutongGames.PlayMaker.FsmFloat;

namespace Game.Enemies
{
    /// <summary>
    /// A box the player paid for (the shop's Paper_Box_0), or one that fell out of such a box: nothing that comes out of
    /// it is ever a Spitter Box (user, 2026-12-22). The boxes inside are made loose in the world by PlayMaker, so they
    /// can't ask their parent: a box that appears where a paid box has just broken counts as coming out of it, and is
    /// marked itself (a Paper_Box_5 can hold one more box). Tools > 429 Game > Enemies > Spitter Box > Set Up Spitter Boxes puts
    /// it on Paper_Box_0.
    /// </summary>
    [DisallowMultipleComponent]
    public class PaidBox : MonoBehaviour
    {
        // What falls out of a box appears this close to where it broke, and this soon after.
        private const float Near = 1f;
        private const float Seconds = 2f;

        private struct Spot { public Vector3 At; public float Until; }

        private static readonly List<PaidBox> boxes = new();
        private static readonly List<Spot> spots = new();

        private FsmFloat health;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            boxes.Clear();
            spots.Clear();
        }

        /// <summary>Whether something that appears here now falls out of a paid box.</summary>
        public static bool BrokeNear(Vector3 at)
        {
            foreach (var box in boxes)
            {
                if (box != null && box.health != null && box.health.Value <= 0f && Close(box.transform.position, at)) return true;
            }
            for (int i = spots.Count - 1; i >= 0; i--)
            {
                if (Time.time > spots[i].Until) spots.RemoveAt(i);
                else if (Close(spots[i].At, at)) return true;
            }
            return false;
        }

        private static bool Close(Vector3 a, Vector3 b) => (a - b).sqrMagnitude <= Near * Near;

        private void OnEnable() => boxes.Add(this);

        private void Start()
        {
            foreach (var fsm in GetComponents<PlayMakerFSM>())
            {
                if (fsm.FsmName == "Health") health = fsm.FsmVariables.FindFsmFloat("health");
            }
        }

        private void OnDisable()
        {
            boxes.Remove(this);
            // Broken, not cleared away with its room.
            if (health != null && health.Value <= 0f) spots.Add(new Spot { At = transform.position, Until = Time.time + Seconds });
        }
    }
}
