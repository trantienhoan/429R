using System.Collections.Generic;
using Game.Adventure;
using UnityEngine;

namespace Game.Castle
{
    /// <summary>
    /// The owner, 31 December 2026: "When enemies come and battle song starts, I want the light goes red, dangerous atmosphere."
    /// While the active castle room's enemy manager is on (it brings the bugs and plays the fight song), the room's light, the
    /// fight's own light and the lamp are red and breathe slowly. The fight won, they go back to what they were.
    /// Only colours: how bright they are stays with whoever sets it (the lamp's flicker, the room's waking).
    /// </summary>
    public class CastleBattleLight : MonoBehaviour
    {
        /// <summary>0: calm, 1: all red.</summary>
        public float Red { get; private set; }
        /// <summary>The room's bugs are here and its fight song is on.</summary>
        public bool Fighting { get; private set; }

        private readonly Dictionary<Light, Color> lights = new();
        private readonly List<Renderer> lamps = new();
        private GameObject room;
        private Transform manager;
        private MaterialPropertyBlock block;
        private float since;
        private static readonly int[] Glass = { Shader.PropertyToID("_BaseColor"), Shader.PropertyToID("_Color"), Shader.PropertyToID("_1st_ShadeColor"), Shader.PropertyToID("_2nd_ShadeColor"), Shader.PropertyToID("_EmissionColor") };

        private void OnDisable() => Calm();

        // (After the game has set its lights.)
        private void LateUpdate()
        {
            var run = CastleRun.I;
            var set = CastleSettings.I;
            var shell = run == null ? null : run.Active == RoomPlan.Storage ? run.Storage : run.Bedroom;
            if (shell == null || set == null) return;
            if (room != shell.gameObject) Take(shell, run.Active);
            bool now = set.battleLight && manager != null && manager.gameObject.activeInHierarchy;
            if (now && !Fighting) since = Time.time;
            Fighting = now;
            if (!now && Red <= 0f) return;
            Red = Mathf.MoveTowards(Red, now ? 1f : 0f, Time.deltaTime / set.battleFade);
            // It breathes from bright, slowly: no flashing.
            float breath = 1f - set.battleDepth * (0.5f - 0.5f * Mathf.Cos((Time.time - since) * set.battlePulse * 2f * Mathf.PI));
            var red = set.battleColour * breath;
            red.a = 1f;
            foreach (var (light, calm) in lights) if (light != null) light.color = Color.Lerp(calm, red, Red);
            Lamp(red);
        }

        private void Take(CastleShell shell, string active)
        {
            Calm();
            room = shell.gameObject;
            lights.Clear();
            lamps.Clear();
            var stages = Game.GameStages.Fsm();
            manager = stages != null && stages.transform.parent != null ? stages.transform.parent.Find(active == RoomPlan.Storage ? "-EnemyManager 0" : "-EnemyManager 1") : null;
            if (shell.RoomLight != null) lights[shell.RoomLight] = shell.RoomLight.color;
            if (manager != null) foreach (var light in manager.GetComponentsInChildren<Light>(true)) lights[light] = light.color;
            foreach (var look in shell.GetComponentsInChildren<Renderer>(true)) if (look.name == "BR_Kit_Lamp") lamps.Add(look);
        }

        // The lamp's glass (its first material; the second is its timber).
        private void Lamp(Color red)
        {
            block ??= new MaterialPropertyBlock();
            foreach (var lamp in lamps)
            {
                if (lamp == null) continue;
                var glass = lamp.sharedMaterial;
                if (Red <= 0f || glass == null) { lamp.SetPropertyBlock(null, 0); continue; }
                lamp.GetPropertyBlock(block, 0);
                foreach (int part in Glass)
                    if (glass.HasProperty(part)) block.SetColor(part, Color.Lerp(glass.GetColor(part), red, Red));
                lamp.SetPropertyBlock(block, 0);
            }
        }

        // The colours as they were (the fight's light is the scene's own).
        private void Calm()
        {
            foreach (var (light, calm) in lights) if (light != null) light.color = calm;
            foreach (var lamp in lamps) if (lamp != null) lamp.SetPropertyBlock(null, 0);
            Red = 0f;
            Fighting = false;
        }
    }
}
