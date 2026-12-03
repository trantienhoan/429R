using UnityEngine;
using UnityEngine.AI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Game.Rooms
{
    /// <summary>
    /// A second chance for a laughing (stage) pumpkin (user 2026-12-03: "when the Laughing Pumpkin is spawned outside of
    /// the room, instead of killing it right away, if the Laughing Pumpkin dies and not because of Player, under 17
    /// seconds, spawn it back to the room random somewhere, let it have a chance to survive").
    /// Within Window seconds of its birth, a death the player had no part in (over a Fall Edge, fallen out of the room,
    /// behind the walls with no way in) puts it at a random floor spot in the room standing now instead: on the NavMesh,
    /// not behind a wall, not over a Fall Edge, at least Clear Of Player metres from the player, with a puff where it
    /// goes and where it shows up. The player's part: it was held in the last Held Grace seconds, or it has lost health
    /// (stage pumpkins only take the player's hits). At most Most Saves a pumpkin.
    /// Run Away Pumpkin (Pumpkin_0/1/2/4/6) and Lost Out Of Room (Pumpkin_3/5/7) add it by themselves; Fall Edge, Lost Out
    /// Of Room and Run Away Pumpkin ask Try Save before its health runs out.
    /// </summary>
    [DisallowMultipleComponent]
    public class StagePumpkinRescue : MonoBehaviour
    {
        public const float Window = 17f;
        private const float HeldGrace = 3f;
        private const int MostSaves = 4;
        private const float ClearOfPlayer = 2f;
        private const float Spread = 6f;

        /// <summary>The puff (Run Away Pumpkin's blink smoke, set by the first one that has it).</summary>
        public static GameObject Puff;
        public static float PuffSize = 1f;

        private float bornAt;
        private float lastHeld = -100f;
        private int saves;
        private float fullHealth = -1f;
        private XRGrabInteractable grab;

        /// <summary>Puts one on this pumpkin (once).</summary>
        public static void Ensure(GameObject pumpkin)
        {
            if (pumpkin != null && !pumpkin.TryGetComponent<StagePumpkinRescue>(out _)) pumpkin.AddComponent<StagePumpkinRescue>();
        }

        private void Awake()
        {
            bornAt = Time.time;
            grab = GetComponent<XRGrabInteractable>();
        }

        private void Update()
        {
            if (grab != null && grab.isSelected) lastHeld = Time.time;
            if (fullHealth < 0f && Game.Weapons.Blast.HasHealth(gameObject, out var health, out _) && health != null && health.Value > 0f)
                fullHealth = health.Value;
        }

        /// <summary>
        /// Its health is about to run out with no help from the player: if it's young enough, it's put back in the room
        /// instead (true: don't kill it).
        /// </summary>
        public static bool TrySave(GameObject thing, string why)
        {
            if (thing == null || !thing.TryGetComponent<StagePumpkinRescue>(out var rescue)) return false;
            return rescue.Save(why);
        }

        private bool Save(string why)
        {
            if (Time.time - bornAt > Window || saves >= MostSaves) return false;
            if (Time.time - lastHeld < HeldGrace || (grab != null && grab.isSelected)) return false;
            if (Game.Weapons.Blast.HasHealth(gameObject, out var health, out _) && health != null)
            {
                if (health.Value <= 0f) return false;
                if (fullHealth > 0f && health.Value < fullHealth - 0.01f) return false;
            }
            if (!Spot(out var land)) return false;
            saves++;

            var from = transform.position;
            float lift = 0.05f;
            var body = GetComponent<Rigidbody>();
            var bounds = new Bounds(from, Vector3.zero);
            bool any = false;
            foreach (var part in GetComponentsInChildren<Collider>())
            {
                if (part.isTrigger) continue;
                if (!any) { bounds = part.bounds; any = true; }
                else bounds.Encapsulate(part.bounds);
            }
            // Its bottom just over the floor there.
            var to = new Vector3(land.x, land.y + lift + (from.y - (any ? bounds.min.y : from.y)), land.z);
            if (body != null)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                body.position = to;
            }
            transform.position = to;
            Physics.SyncTransforms();
            if (Puff != null)
            {
                EffectPool.Play(Puff, from, PuffSize);
                EffectPool.Play(Puff, to + Vector3.up * 0.3f, PuffSize);
            }
            Debug.Log($"[Stage Pumpkin Rescue] {name} ({why}, {Time.time - bornAt:0.0} s old): put back in the room at {land} (save {saves}).");
            return true;
        }

        // A random floor spot in the room standing now (the rooms sit at the world's middle).
        private bool Spot(out Vector3 land)
        {
            land = default;
            var here = transform.position;
            if (!RoomKit.RoomMiddle(here, out var middle)) middle = new Vector3(0f, here.y, 0f);
            var eyes = Camera.main;
            var player = eyes != null ? eyes.transform.position : middle + Vector3.forward * 100f;
            for (int i = 0; i < 40; i++)
            {
                var guess = middle + new Vector3(Random.Range(-Spread, Spread), 0f, Random.Range(-Spread, Spread));
                if (!NavMesh.SamplePosition(guess, out var onMesh, 2f, NavMesh.AllAreas)) continue;
                var p = onMesh.position;
                if (RoomKit.BehindWall(p) || Game.Locomotion.FallEdge.Covers(p + Vector3.up * 0.3f)) continue;
                var flat = p - player;
                flat.y = 0f;
                if (flat.magnitude < ClearOfPlayer) continue;
                land = p;
                return true;
            }
            return false;
        }
    }
}
