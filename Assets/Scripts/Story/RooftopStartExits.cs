using HutongGames.PlayMaker;
using UnityEngine;

namespace Game.Story
{
    /// <summary>
    /// A start rooftop's own ways out for the green path, in place of Green Path Settings' Start Exits (which are cut in
    /// today's Rooftop_Base_Z battlements at (+-5.2, -8.2)). The kit rooftop (user 2026-12-01: "redo the rooftop stage with
    /// the new kit") has a narrower start arm, so those spots would be off its floor: its exits go out through the plaza's
    /// corners instead (the corner battlement there sinks while the hallway is out). The green path picks one the same way
    /// (random, not right by the player,
    /// its 36 m hallway clear). Spots and ways are in the rooftop's own space. Put on Rooftop_Base_Kit by
    /// Tools > 429 Game > Rooftop > Build Kit Rooftop.
    /// </summary>
    [DisallowMultipleComponent]
    public class RooftopStartExits : MonoBehaviour
    {
        [SerializeField] private GreenPathSettings.StartExit[] exits = new GreenPathSettings.StartExit[0];

        /// <summary>The start rooftop's own exits in the world, or null when it has none (today's rooftop).</summary>
        public static GreenPathSettings.StartExit[] Current()
        {
            var global = FsmVariables.GlobalVariables.FindFsmGameObject("Rooftop_Base");
            var roof = global != null ? global.Value : null;
            if (roof == null || !roof.TryGetComponent(out RooftopStartExits own) || own.exits == null || own.exits.Length == 0)
                return null;
            var t = own.transform;
            var world = new GreenPathSettings.StartExit[own.exits.Length];
            for (int i = 0; i < world.Length; i++)
            {
                var e = own.exits[i];
                if (e == null) continue;
                world[i] = new GreenPathSettings.StartExit
                {
                    name = e.name,
                    spot = t.TransformPoint(e.spot),
                    outward = t.TransformDirection(e.outward),
                };
            }
            return world;
        }
    }
}
