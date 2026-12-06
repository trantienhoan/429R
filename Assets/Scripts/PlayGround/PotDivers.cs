using System.Collections.Generic;
using Game.Enemies;
using Game.Gates;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Game.PlayGround
{
    /// <summary>
    /// The junkyard's bow defence (user, 2026-12-05: the Magic Bow defence, in gate 1): while a dish cooks, flying slimes
    /// come out of the dark for the pot. One flies in high, hovers beside the pot a moment (Hover Seconds: the time to shoot
    /// it), winds up and dives in: a splat, and the pot loses Pot Damage health, like a monster's bite. One arrow from the
    /// Magic Bow floating by the pot (its Weapon Stand), a punch or a throw pops it. Per dish (1st, 2nd, 3rd; the last for
    /// any after): at most Most Alive out at once, the next one Every seconds after the last (random between), the first
    /// First After seconds into the cook. They take places under the game's Enemy Limit, don't count towards the dish's mini
    /// boss, and pop when the dish is cooked, the pot breaks or the gate is won. Goes on the cauldron's root
    /// (Fire_Woods_n_Cauldron) next to its Cauldron Defence (Junkyard on); Tools > 429 Game > PlayGround > Set Up Junkyard
    /// Bow Defence adds it.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CauldronDefence))]
    public class PotDivers : MonoBehaviour
    {
        [Tooltip("Off: no divers.")]
        [SerializeField] private bool on = true;
        [Tooltip("The flying slime (Prefabs/Enemies/Slime_Pot_Diver: a Slime Bomber).")]
        [SerializeField] private SlimeBomber diver;

        [Header("How many")]
        [Tooltip("Most divers out at once, per dish (1st, 2nd, 3rd; the last for any after).")]
        [SerializeField] private int[] mostAlive = { 2, 2, 3 };
        [Tooltip("Seconds from one diver to the next (random between x and y), per dish.")]
        [SerializeField] private Vector2[] every = { new(7f, 10f), new(6f, 9f), new(5f, 8f) };
        [Tooltip("The first diver of a cook comes this many seconds into it.")]
        [Min(0f)] [SerializeField] private float firstAfter = 6f;

        [Header("Where")]
        [Tooltip("They come out of the dark this far from the pot (metres, random between).")]
        [SerializeField] private Vector2 ring = new(12f, 16f);
        [Tooltip("...this high over the pot's floor (metres, random between).")]
        [SerializeField] private Vector2 height = new(3f, 4.5f);
        [Tooltip("Each hovers this high over the pot's mouth (metres)...")]
        [Min(0f)] [SerializeField] private float hoverHeight = 1.2f;
        [Tooltip("...and this far out from its middle (metres, random between), on the side it came from: beside the cook's " +
                 "smoke, not in it.")]
        [SerializeField] private Vector2 hoverOut = new(0.9f, 1.3f);
        [Tooltip("Seconds it hovers by the pot before it winds up and dives: the time to shoot it.")]
        [Min(0f)] [SerializeField] private float hoverSeconds = 1.8f;
        [Tooltip("It's in the pot within this of the mouth's middle (metres).")]
        [Min(0.05f)] [SerializeField] private float landRadius = 0.4f;

        [Header("The pot")]
        [Tooltip("Health the pot loses for each diver that gets in (a normal monster's bite is 2; the pot has 150).")]
        [Min(0f)] [SerializeField] private float potDamage = 2f;
        [Tooltip("Their paint, one at random (they glow a little, so they show in the dark).")]
        [SerializeField] private Color[] colours =
        {
            new(0.35f, 0.95f, 0.3f), new(0.7f, 0.35f, 1f), new(1f, 0.55f, 0.1f),
            new(1f, 0.35f, 0.7f), new(0.25f, 0.85f, 1f), new(1f, 0.9f, 0.2f),
        };

        private CauldronDefence defence;
        private CauldronHealth pot;
        private Cauldron cauldron;
        private readonly List<SlimeBomber> divers = new();
        private bool cooking;
        private float nextAt;
        private int dishSent;
        private int dishLanded;

        /// <summary>Raised as a diver comes out (the made one).</summary>
        public static event System.Action<PotDivers, SlimeBomber> Came;
        /// <summary>Raised as a diver gets into the pot.</summary>
        public static event System.Action<PotDivers, SlimeBomber> Landed;

        /// <summary>Divers out now.</summary>
        public int Alive
        {
            get
            {
                Tidy();
                return divers.Count;
            }
        }

        /// <summary>This visit: divers sent, got into the pot, and popped away as a cook ended (for tests and the log).</summary>
        public int Sent { get; private set; }
        public int InThePot { get; private set; }
        public int Swept { get; private set; }

        private void Awake()
        {
            defence = GetComponent<CauldronDefence>();
            pot = GetComponent<CauldronHealth>();
            cauldron = GetComponent<Cauldron>();
        }

        private void OnDisable()
        {
            PopAll();
            cooking = false;
        }

        private void Update()
        {
            bool now = on && diver != null && defence != null && defence.Junkyard && defence.Running && !defence.Doomed &&
                       !defence.HasWon;
            if (now != cooking)
            {
                cooking = now;
                if (now)
                {
                    nextAt = Time.time + firstAfter;
                    dishSent = 0;
                    dishLanded = 0;
                }
                else
                {
                    Debug.Log("[Pot Divers] Cook over: " + dishSent + " divers came, " + dishLanded + " got into the pot (" +
                              (dishLanded * potDamage).ToString("0") + " health).", this);
                    PopAll();
                }
            }
            if (!cooking || Time.time < nextAt) return;
            int dish = Mathf.Max(0, defence.DishIndex);
            // The timer runs out while the most are out: the next one comes as soon as one is gone.
            if (Alive >= Mathf.Max(0, Pick(mostAlive, dish, 2))) return;
            if (!EnemyLimit.TryTakeSlot())
            {
                nextAt = Time.time + 0.5f;
                return;
            }
            Send();
            var wait = Pick(every, dish, new Vector2(6f, 9f));
            nextAt = Time.time + Random.Range(wait.x, Mathf.Max(wait.x, wait.y));
        }

        // One out of the dark: high up on the ring round the pot; it hovers on its own side of the pot, beside the smoke.
        private void Send()
        {
            var mouth = cauldron != null ? cauldron.Mouth : transform.position + Vector3.up;
            var way = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
            var floor = new Vector3(mouth.x, transform.position.y, mouth.z);
            var at = floor + way * Random.Range(ring.x, Mathf.Max(ring.x, ring.y)) +
                     Vector3.up * Random.Range(height.x, Mathf.Max(height.x, height.y));
            var side = Quaternion.Euler(0f, Random.Range(-40f, 40f), 0f) * way;
            var hover = mouth + side * Random.Range(hoverOut.x, Mathf.Max(hoverOut.x, hoverOut.y)) + Vector3.up * hoverHeight;
            var holder = GateExit.Global("CurrentlySpawnedStuffs");
            var made = Instantiate(diver, at, Quaternion.LookRotation(-way), holder != null ? holder.transform : null);
            made.name = diver.name;
            made.Launch(colours != null && colours.Length > 0 ? colours[Random.Range(0, colours.Length)] : Color.green, Vector3.zero);
            made.DiveAt(mouth, hover, hoverSeconds, landRadius, OnLanded);
            divers.Add(made);
            Sent++;
            dishSent++;
            Came?.Invoke(this, made);
        }

        private void OnLanded(SlimeBomber one)
        {
            InThePot++;
            dishLanded++;
            if (pot != null) pot.TakeDamage(potDamage, one != null ? one.transform.position : transform.position);
            Landed?.Invoke(this, one);
        }

        private void PopAll()
        {
            foreach (var one in divers)
            {
                if (one == null || one.Gone) continue;
                one.PopAway();
                Swept++;
            }
            divers.Clear();
        }

        private void Tidy() => divers.RemoveAll(one => one == null || one.Gone);

        private static T Pick<T>(T[] list, int index, T fallback) =>
            list == null || list.Length == 0 ? fallback : list[Mathf.Clamp(index, 0, list.Length - 1)];
    }
}
