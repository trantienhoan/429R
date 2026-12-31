using System.Collections.Generic;
using Game.Inventory;
using Game.PlayGround;
using HutongGames.PlayMaker;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// What a chase head pays (see Chase Head; its Rewards switch): its trail as ever, the two sweets in its shell as ever,
    /// and at the end enough more for three in all (one at least after a long chase), one for a midair finish or a throw or
    /// shot from 4 m, and one for a midair finish with an ordinary thing of the room. Nobody's doing (lost, cleared away,
    /// its room gone) pays nothing. It's counted when its shell drops, by Chase Head Sweets, once.
    /// </summary>
    public partial class ChaseHead
    {
        private CandyTrail trail;
        private readonly HashSet<int> before = new();
        private bool pays, paid, trailSet;
        private int skills;
        private string skillsWhy = "";
        private float breakAt = -1f;

        /// <summary>The sweets its trail has left so far.</summary>
        public int TrailSweets => trail != null ? trail.Dropped : 0;

        private bool Rewards => Set != null && Set.rewards;

        private void FindSweets()
        {
            TryGetComponent(out trail);
            if (trail != null && Rewards) trail.CarefulUpTo(Mathf.Max(0, Set.most - Set.keptForTheEnd));
        }

        // The last hit: what it's worth. Paid when the shell drops.
        private void Owe(ChaseHit kind, Vector3 at, Rigidbody by, bool inTheAir)
        {
            pays = kind != ChaseHit.None;
            if (Reacts && kind is not (ChaseHit.None or ChaseHit.Approach)) breakAt = Time.time + Set.breaksAfter;
            if (!pays || !Rewards || kind == ChaseHit.Approach) return;
            bool far = kind is ChaseHit.Thrown or ChaseHit.Shot && Eyes(out var eyes) && Vector3.Distance(eyes.position, at) >= Set.farHit;
            if (inTheAir || far)
            {
                skills++;
                skillsWhy = inTheAir ? "midair" : "far";
            }
            if (inTheAir && kind == ChaseHit.Thrown && by != null && Set.IsRoomThing(CookingIngredient.BaseName(by.name)))
            {
                skills++;
                skillsWhy += " + a room thing";
            }
        }

        // Its Health FSM laughs, then drops the shell: when it does, the sweets are counted out.
        private void End()
        {
            if (paid || healthFsm == null) return;
            string now = healthFsm.ActiveStateName;
            if (now == LaughState || now == "Wait Trigger")
            {
                // (Everything there already: what comes after this is the shell's.)
                before.Clear();
                var made = Made();
                if (made != null) foreach (Transform thing in made) before.Add(thing.GetInstanceID());
                // Knocked out by a hit it doesn't laugh to the end first.
                if (now == LaughState && breakAt >= 0f && Time.time >= breakAt)
                {
                    breakAt = -1f;
                    healthFsm.SendEvent("FINISHED");
                    now = healthFsm.ActiveStateName;
                }
                if (now == LaughState || now == "Wait Trigger") return;
            }
            paid = true;
            if (pays && Rewards && trail != null)
                ChaseHeadSweets.Pay(Middle, trail.Kinds, before, TrailSweets, skills, skillsWhy, Set, CookingIngredient.BaseName(name));
        }

        /// <summary>The stage's made things (the PlayMaker global), where its sweets go.</summary>
        internal static Transform Made()
        {
            var made = FsmVariables.GlobalVariables.FindFsmGameObject("CurrentlySpawnedStuffs");
            return made != null && made.Value != null ? made.Value.transform : null;
        }

        /// <summary>
        /// Crush Candy found a sweet under it: one of its own trail isn't crushed, it squirts out at the side (user's
        /// brief, 2026-12-30: "protect its own fresh trail"). False: not its own, it's crushed as before.
        /// </summary>
        public bool Spares(Rigidbody sweet)
        {
            if (!Rewards || trail == null || !trail.IsOwn(sweet)) return false;
            float half = shell != null ? Mathf.Max(shell.bounds.extents.x, shell.bounds.extents.z) : 0.28f;
            float turn = Random.Range(0f, 360f);
            for (int i = 0; i < 8; i++)
            {
                var way = Quaternion.Euler(0f, turn + i * 45f, 0f) * Vector3.forward;
                var spot = Middle + way * (half + 0.16f);
                if (rescue == null || !rescue.ClearFloor(spot, 0.09f, out var land)) continue;
                sweet.position = land + Vector3.up * 0.1f;
                sweet.linearVelocity = way * 0.5f + Vector3.up;
                break;
            }
            return true;
        }
    }
}
