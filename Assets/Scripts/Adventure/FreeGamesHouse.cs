using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.Bonus;
using Game.PlayGround;
using HutongGames.PlayMaker;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Object = UnityEngine.Object;

namespace Game.Adventure
{
    /// <summary>The Totem Tower by itself: ten points a floor, and one for each second left once it's all down.</summary>
    public class TotemTowerGame : FreeGame
    {
        private BonusRound round;
        private int broken, punches, floors;
        private float left;

        protected override string Start()
        {
            round = House<BonusRound>("--Bedroom--MiniGame--", 2f, out string why);
            return why;
        }

        public override void Tick()
        {
            if (round == null) return;
            broken = round.Broken;
            punches = round.Punches;
            floors = round.PumpkinCount;
            if (broken < floors) left = round.TimeLeft;
        }

        public override bool Over => round == null || round.Finished;
        public override int Score => broken * 10 + (broken >= floors && floors > 0 ? Mathf.CeilToInt(Mathf.Max(0f, left)) : 0);
        public override string Line => $"FLOORS {broken} OF {floors}   PUNCHES {punches}\n{Score} POINTS";
    }

    /// <summary>The mallet game by itself: heads whacked.</summary>
    public class WhackGame : FreeGame
    {
        private WhackRound round;
        private int whacked, misses, combo;

        protected override string Start()
        {
            round = House<WhackRound>(null, 2f, out string why);
            if (round != null) round.WithoutChest();
            return why;
        }

        public override void Tick()
        {
            if (round == null) return;
            whacked = round.Whacked;
            misses = round.Misses;
            combo = round.BestCombo;
        }

        public override bool Over => round == null || round.Finished;
        public override int Score => whacked;
        public override string Line => $"HEADS {whacked}   MISSES {misses}\nBEST COMBO {combo}";
    }

    /// <summary>The Paint Bees round (made before the mallet game took its place): slimes swatted with the right colour.</summary>
    public class PaintBeesGame : FreeGame
    {
        private PaintBeesRound round;
        private int swatted, stings, beat;

        protected override string Start()
        {
            // (On its ring already: the round starts when the player stands there.)
            round = House<PaintBeesRound>("--Playroom--MiniGame--", 0f, out string why);
            return why;
        }

        public override void Tick()
        {
            if (round == null) return;
            swatted = round.Swatted;
            stings = round.Stings;
            beat = round.OnBeat;
        }

        public override bool Over => round == null || round.Finished;
        public override int Score => swatted;
        public override string Line => $"SWATTED {swatted}   ON THE BEAT {beat}\nSPLATS {stings}";
    }

    /// <summary>
    /// One of the old barrel fights (Whack 6 or 7) far from the rooftop: copies of the scene's own fight and its barrels, with
    /// an end of their own. No chest, no seed, no rooftop flag, and the rooftop's bee nest stays asleep. Less time is better.
    /// </summary>
    public class BarrelsGame : FreeGame
    {
        private readonly string which;
        private PlayMakerFSM flow;
        private float from, took, clearSince = -1f, waitSince = -1f;
        private bool won;

        public BarrelsGame(string which) => this.which = which;

        protected override string Start()
        {
            var fight = SceneThing($"-Wood_Barrels_Whack_Pumpkin_{which}-");
            // ("Rofftop": the scene's own spelling of 6.)
            var places = SceneThing($"--Rofftop_Whack_Pumpkin_{which}--") ?? SceneThing($"--Rooftop_Whack_Pumpkin_{which}--");
            if (fight == null || places == null) return "no barrel fight " + which + " in the scene";
            var place = Floor(A.at, 18f);
            Put(A.at, 0f);
            var off = new GameObject("Free Play Barrels");
            off.SetActive(false);
            var barrels = Object.Instantiate(places.gameObject, A.at, places.rotation, off.transform);
            // Only the barrels: the rooftop's boxes, lamps and music stay there.
            foreach (Transform t in barrels.transform)
                if (!t.name.StartsWith("Wood_Barrel_Random_Pos")) t.gameObject.SetActive(false);
                else t.gameObject.SetActive(true);
            var made = Object.Instantiate(fight.gameObject, A.at, Quaternion.identity, off.transform);
            flow = made.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "GAME-Pumpkin" + which);
            if (flow == null) return "no GAME-Pumpkin" + which;
            barrels.SetActive(true);
            made.SetActive(true);
            barrels.transform.SetParent(place.transform, true);
            made.transform.SetParent(place.transform, true);
            Object.Destroy(off);
            // Its own end instead of the chest, the seed and the flag; the rooftop's bee nest isn't woken. (Only now: an FSM
            // reads its actions afresh when it wakes.)
            Quiet("Deactivate", a => a is HutongGames.PlayMaker.Actions.ActivateGameObject);
            Quiet("Deactivate Self", _ => true);
            Quiet("Chest Opened", _ => true);
            return null;
        }

        public override IEnumerator Settle()
        {
            yield return new WaitForSeconds(2f);
            from = Time.time;
        }

        private void Quiet(string state, System.Func<FsmStateAction, bool> these)
        {
            var s = flow.Fsm.GetState(state);
            if (s == null) return;
            foreach (var a in s.Actions)
                if (these(a)) a.Enabled = false;
        }

        public override void Tick()
        {
            if (won || flow == null) return;
            took = Time.time - from;
            string now = flow.ActiveStateName;
            if (now is not ("Wait Bool" or "Deactivate Self" or "Chest Opened")) return;
            if (waitSince < 0f) waitSince = Time.time;
            // The swarm is out (its boss last, after a while): over once all of it is down for a moment.
            bool any = false;
            foreach (var bug in FreePlay.Holder().GetComponentsInChildren<Enemies.SpiderBrain>())
                if (Enemies.EnemyWave.IsAlive(bug.gameObject)) any = true;
            if (any) clearSince = -1f;
            else if (clearSince < 0f) clearSince = Time.time;
            bool bossDown = now != "Wait Bool";
            if (clearSince >= 0f && Time.time - clearSince > (bossDown ? 1f : 6f) && Time.time - waitSince > 8f) won = true;
        }

        public override bool Over => won || flow == null;
        public override int Score => Mathf.CeilToInt(took);
        public override bool Scored => won;
        public override string Line => won ? "ALL CLEAR!\nTIME " + Clock(took) : "";
    }

    /// <summary>
    /// Cooking with nothing to defend: the witch's pot without the gate round it, three recipes, and what they ask for floating
    /// round the player. The recipe shows from the start; a wrong pot spits a slime out and can be tried again. Less time is
    /// better.
    /// </summary>
    public class CookingGame : FreeGame
    {
        private const int Dishes = 3;
        private Cauldron pot;
        private int cooked, wrong;
        private float from, took;
        private bool done;

        protected override string Start()
        {
            var place = Floor(A.at, 16f);
            pot = Pot(A.prefab, A.at + Vector3.forward * 1.15f, place.transform);
            if (pot == null) return "no Cauldron in " + A.prefab.name;
            Put(A.at + Vector3.back * 0.2f, 0f);
            var supply = place.AddComponent<FreeSupply>();
            var things = pot.CandyKinds.Where(c => c != null).ToList();
            if (pot.PumpkinPrefab != null) things.Add(pot.PumpkinPrefab);
            // To the left and right of the player, at hand height; they hang there till they're taken.
            for (int i = 0; i < things.Count; i++)
            {
                float turn = Mathf.Lerp(-1f, 1f, things.Count == 1 ? 1f : i / (float)(things.Count - 1));
                turn = Mathf.Sign(turn) * Mathf.Lerp(50f, 125f, Mathf.Abs(turn));
                supply.Add(things[i], A.at + Vector3.back * 0.2f + Quaternion.Euler(0f, turn, 0f) * Vector3.forward * 0.72f + Vector3.up * 1f);
            }
            Cauldron.CookDone += OnCooked;
            Cauldron.CookFailed += OnWrong;
            return null;
        }

        private static void Strip<T>(GameObject from) where T : Component
        {
            foreach (var c in from.GetComponentsInChildren<T>(true)) Object.DestroyImmediate(c);
        }

        /// <summary>The gate's pot with only its cooking left on it.</summary>
        public static Cauldron Pot(GameObject prefab, Vector3 at, Transform under)
        {
            var off = new GameObject("Free Play Pot");
            off.SetActive(false);
            var made = Object.Instantiate(prefab, at, Quaternion.identity, off.transform);
            var pot = made.GetComponentInChildren<Cauldron>(true);
            if (pot == null) return null;
            // What watches over it in the gate goes, the ones that need others first.
            Strip<PotDivers>(made);
            Strip<CauldronDefence>(made);
            Strip<CauldronHealth>(made);
            Strip<PlayGroundRounds>(made);
            Strip<CookingRewards>(made);
            Strip<SpecialStage3Trigger>(made);
            Strip<Weapons.WeaponStand>(made);
            made.transform.SetParent(under, true);
            Object.Destroy(off);
            pot.KeepRecipeUp = true;
            return pot;
        }

        public override IEnumerator Settle()
        {
            yield return new WaitForSeconds(0.3f);
            Next();
            from = Time.time;
        }

        private void Next()
        {
            pot.UseOneDish(Mathf.Min(2 + cooked, 4), cooked > 0 ? 1 : 0, 4f);
            pot.RevealRecipe();
        }

        private void OnCooked(Cauldron c)
        {
            if (c != pot || done) return;
            cooked++;
            if (cooked >= Dishes) done = true;
            else Next();
        }

        private void OnWrong(Cauldron c)
        {
            if (c == pot) wrong++;
        }

        public override void Tick()
        {
            if (!done) took = Time.time - from;
        }

        public override void End()
        {
            Cauldron.CookDone -= OnCooked;
            Cauldron.CookFailed -= OnWrong;
        }

        public override bool Over => done || pot == null;
        public override bool Scored => done;
        public override int Score => Mathf.CeilToInt(took);
        public override string Line => $"DISHES {cooked} OF {Dishes}   WRONG POTS {wrong}\nTIME {Clock(took)}";
    }

    /// <summary>
    /// Things to take, each in its place: one gone (taken, thrown, used up) is made again a moment later. No more than Most of
    /// each are ever about; the oldest that's in no hand goes first. One that was taken falls when it's let go, it doesn't go on
    /// hanging in the air.
    /// </summary>
    public class FreeSupply : MonoBehaviour
    {
        public float again = 0.8f;
        public int most = 5;
        /// <summary>The only one of its kind, put down: it lies there this long before it's back in its place.</summary>
        public float lies = 6f;
        /// <summary>They hang in their place till they're taken.</summary>
        public bool still = true;
        /// <summary>Each new one, as it's made.</summary>
        public System.Action<GameObject> Made;

        private class Place
        {
            public GameObject prefab, now;
            public Vector3 at;
            public Quaternion turn;
            public float goneAt = -1f;
            public readonly List<GameObject> about = new();
            /// <summary>The one that still hangs, and how its body was before.</summary>
            public Rigidbody hung;
            public RigidbodyConstraints was;
        }

        private readonly List<Place> places = new();

        public int About => places.Sum(p => p.about.Count(a => a != null));

        public void Add(GameObject prefab, Vector3 at, float turn = 0f)
        {
            if (prefab != null) places.Add(new Place { prefab = prefab, at = at, turn = Quaternion.Euler(0f, turn, 0f), goneAt = -100f });
        }

        private void Update()
        {
            foreach (var p in places)
            {
                if (p.hung != null && (Held(p.hung.gameObject) || Off(p, p.hung.transform))) Free(p);
                if (p.now != null)
                {
                    if (!Held(p.now) && !Off(p, p.now.transform)) continue;
                    p.now = null;
                    p.goneAt = Time.time;
                }
                if (p.goneAt < 0f && p.goneAt > -50f) p.goneAt = Time.time;
                if (Time.time - p.goneAt < again) continue;
                p.about.RemoveAll(a => a == null);
                if (most == 1 && p.about.Count > 0)
                {
                    if (Held(p.about[0])) p.goneAt = Time.time;
                    if (Time.time - p.goneAt < lies) continue;
                }
                while (p.about.Count >= most)
                {
                    int i = p.about.FindIndex(a => !Held(a));
                    if (i < 0) break;
                    Destroy(p.about[i]);
                    p.about.RemoveAt(i);
                }
                if (p.about.Count >= most) continue;
                p.now = Instantiate(p.prefab, p.at, p.turn, transform);
                p.about.Add(p.now);
                p.goneAt = -1f;
                if (still && p.now.TryGetComponent(out Rigidbody body)) Hang(p, body);
                Made?.Invoke(p.now);
            }
        }

        // Frozen, not kinematic: the grab gives a kinematic body that state back as it's let go, and it hung in the air again
        // instead of flying or falling (user 2026-12-26: "there is still one bow hanging in the air").
        private static void Hang(Place p, Rigidbody body)
        {
            p.hung = body;
            p.was = body.constraints;
            body.constraints = RigidbodyConstraints.FreezeAll;
        }

        // Taken, or off its place: it falls and rolls as it always does.
        private static void Free(Place p)
        {
            p.hung.constraints = p.was;
            p.hung = null;
        }

        private static bool Off(Place p, Transform thing) => (thing.position - p.at).sqrMagnitude >= 0.09f;

        private static bool Held(GameObject go)
        {
            var grab = go.GetComponentInChildren<XRBaseInteractable>();
            return grab != null && grab.isSelected;
        }
    }
}
