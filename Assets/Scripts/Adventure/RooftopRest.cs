using System.Collections;
using System.Collections.Generic;
using Game.Bonus;
using Game.Gates;
using Game.Saving;
using Game.Story;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using UnityEngine;

namespace Game.Adventure
{
    /// <summary>
    /// The quiet stop on the rooftop before the tree (docs/429-Adventure-and-Gates.md P0): what Prepare_Whack_6 to Whack 7 did
    /// that the finale needs, without their fights. It raises the four gates, lets the rooftop's weapons, candies and lamps
    /// come (the barrels stay away: no bees, no clocks), and stands the last seed on a pedestal with the pieces round it and a
    /// board: the tree's strength, PLANT THE SEED and, while the run's one heal is left, a small HEAL. Nothing starts by itself:
    /// only a press on the plant card plants (2026-12-23, 429-Fight-On: no rest or quit offer, no SURE?).
    /// Planting eats the final seed just as the second barrel fight's chest gave it (Seed_Whack: The_Seed, the heal, one piece
    /// item, "Damage" to the lid), then the state goes on to Damage The Lid, the tree and the boss, as before. A gate that gave
    /// The_Seed already gets no second one: the seed it gave is planted (it counts as one piece, as it did).
    /// Made by the state Rooftop Rest (Adventure Flow), on the main road, after a gate and from CP Rooftop alike.
    /// </summary>
    public class RooftopRest : MonoBehaviour
    {
        private const string PropsHolder = "--Rofftop_Whack_Pumpkin_6--";
        private const string BarrelPoint = "Wood_Barrel";
        private const string TheSeed = "The_Seed";
        private const string SeedWaits = "Rotate and Wait";
        private const string SeedEaten = "next";
        private const string PlantId = "plant";

        public static RooftopRest Current { get; private set; }

        /// <summary>The seed is in the ground's hands: the state goes on.</summary>
        public bool Planted { get; private set; }
        /// <summary>For tests: the board is up.</summary>
        public bool Ready { get; private set; }
        /// <summary>The pieces the tree will grow from, and its health in percent.</summary>
        public int Pieces { get; private set; }
        public int Percent { get; private set; }
        public int Health { get; private set; }

        private AdventureSettings.Rooftop set;
        private ChoiceBoard board;
        private Transform stand, seed;
        private readonly List<Transform> pieces = new();
        private readonly List<GameObject> barrels = new();
        private GameObject props;
        private bool planting;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        public static RooftopRest Begin()
        {
            if (Current != null) return Current;
            Current = new GameObject("Rooftop Rest").AddComponent<RooftopRest>();
            return Current;
        }

        private void Start()
        {
            set = AdventureSettings.I.rooftop;
            StartCoroutine(Run());
        }

        private void OnDestroy()
        {
            if (board != null) board.Close();
            if (Current == this) Current = null;
            // The barrels' places as they were (the old rooftop, should it be switched back on), once their set has gone off.
            foreach (var b in barrels) if (b != null && !b.activeInHierarchy) b.SetActive(true);
        }

        private IEnumerator Run()
        {
            // The rooftop's own preparations.
            Send(GateExit.Global("Rooftop_Base"), "Info", "OpenUp");
            Props();
            yield return new WaitForSeconds(set.settleSeconds);
            // A gate's way out has the player in the dark until it has put them by the tree.
            while (GateExit.Running || Dark() || BoxDown()) yield return null;
            Count();
            Stand();
            // Behind the player, or far off: a card says where to go.
            var eyes = Camera.main != null ? Camera.main.transform : transform;
            var to = Vector3.ProjectOnPlane(transform.position - eyes.position, Vector3.up);
            var card = FindAnyObjectByType<Game.Leveling.LevelUpNotice>();
            if (card != null && (to.magnitude > 2.6f || Vector3.Angle(Vector3.ProjectOnPlane(eyes.forward, Vector3.up), to) > 50f))
                card.ShowTitleCard("THE LAST SEED", "It waits by the tree's soil. Take your time.", 3.5f);
            yield return Rise();
            Ask();
        }

        // The weapons, candy baskets, lamps and music of the first barrel fight, without its barrels.
        private void Props()
        {
            var stages = GameStages.Fsm();
            var holder = stages != null ? stages.transform.Find(PropsHolder) : null;
            if (holder == null)
            {
                Debug.LogWarning($"[Adventure] No '{PropsHolder}': the rooftop comes without its weapons and lamps.");
                return;
            }
            props = holder.gameObject;
            foreach (Transform t in holder)
            {
                if (!t.name.StartsWith(BarrelPoint) || !t.gameObject.activeSelf) continue;
                t.gameObject.SetActive(false);
                barrels.Add(t.gameObject);
            }
            props.SetActive(true);
        }

        // As Seeds Into Soil and the tree will count them, with the seed that's about to be planted.
        private void Count()
        {
            int flags = 0;
            foreach (string b in set.pieceBools)
                if (b == TheSeed || GameStages.GetBool(b)) flags++;
            int count = SeedsIntoSoil.Total(flags);
            var inventory = Game.Inventory.PlayerInventory.Instance;
            // (The final seed is one piece item more, either way.)
            int carried = inventory != null && set.pieceItem != null ? inventory.GetCount(set.pieceItem) + 1 : 0;
            Pieces = StorySeedsFlight.PiecesFor(count, carried);
            float own = 345f, health = own;
            var tree = set.tree != null ? set.tree.GetComponent<SeedTreeHealth>() : null;
            if (tree != null)
            {
                foreach (var fsm in set.tree.GetComponents<PlayMakerFSM>())
                {
                    var h = fsm.FsmName == "Health" ? fsm.FsmVariables.FindFsmFloat("health") : null;
                    if (h != null && h.Value > 0f) own = h.Value;
                }
                health = tree.HealthFor(Pieces, own);
            }
            Health = Mathf.RoundToInt(health);
            Percent = Mathf.RoundToInt(100f * health / own);
        }

        private void Stand()
        {
            var eyes = Camera.main != null ? Camera.main.transform : transform;
            var roof = GateExit.Global("Rooftop_Base");
            var middle = roof != null ? roof.transform.position : Vector3.zero;
            var ahead = Vector3.ProjectOnPlane(eyes.forward, Vector3.up);
            if (ahead.sqrMagnitude < 0.01f) ahead = Vector3.forward;
            var at = eyes.position + ahead.normalized * set.ahead;
            var off = Vector3.ProjectOnPlane(at - middle, Vector3.up);
            // Never past the edge of the free middle, whichever way the player looks: turned towards it there.
            if (off.magnitude > set.mostFromMiddle) off = off.normalized * set.mostFromMiddle;
            var here = Vector3.ProjectOnPlane(eyes.position - middle, Vector3.up);
            if ((off - here).magnitude < 0.8f) off = here - here.normalized * set.ahead;
            transform.position = new Vector3(middle.x + off.x, Floor(middle.y, middle + off), middle.z + off.z);
            transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(transform.position - eyes.position, Vector3.up).normalized);

            stand = new GameObject("Pedestal").transform;
            stand.SetParent(transform, false);
            var look = ModelLook.Make(set.pedestal, stand, set.pedestalHeight, true);
            if (look != null)
            {
                look.Turn = 0f;
                foreach (var r in look.GetComponentsInChildren<MeshRenderer>())
                {
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                    r.receiveShadows = true;
                }
            }
            seed = new GameObject("Last Seed").transform;
            seed.SetParent(transform, false);
            seed.localPosition = Vector3.up * (set.pedestalHeight + 0.22f);
            ModelLook.Make(set.seedLook, seed, 0.3f);
            var glow = new GameObject("Glow").AddComponent<Light>();
            glow.transform.SetParent(seed, false);
            glow.type = LightType.Point;
            glow.color = new Color(0.55f, 1f, 0.45f);
            glow.range = 2.5f;
            glow.intensity = 1.6f;
            glow.shadows = LightShadows.None;
            int most = Mathf.Min(Pieces, StorySeedSettings.Instance.MostPiecesShown);
            for (int i = 0; i < most; i++)
            {
                var p = new GameObject("Piece").transform;
                p.SetParent(transform, false);
                ModelLook.Make(set.pieceLook, p, 0.09f);
                pieces.Add(p);
            }
        }

        private static float Floor(float roof, Vector3 at)
        {
            if (Physics.Raycast(at + Vector3.up * 2.5f, Vector3.down, out var hit, 5f, ~0, QueryTriggerInteraction.Ignore) && Mathf.Abs(hit.point.y - roof) < 0.6f)
                return hit.point.y;
            return roof + 0.03f;
        }

        private IEnumerator Rise()
        {
            if (set.puff != null) Destroy(Instantiate(set.puff, transform.position, Quaternion.identity), 5f);
            TrialSound.Play(set.riseSound, transform.position + Vector3.up, 0.8f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.6f)
            {
                float s = 1f - (1f - t) * (1f - t);
                transform.localScale = new Vector3(1f, Mathf.Max(0.02f, s), 1f);
                yield return null;
            }
            transform.localScale = Vector3.one;
        }

        private void Update()
        {
            if (seed == null) return;
            seed.localPosition = Vector3.up * (set.pedestalHeight + 0.22f + 0.02f * Mathf.Sin(Time.time * 1.6f));
            for (int i = 0; i < pieces.Count; i++)
            {
                float a = Time.time * 0.6f + i * Mathf.PI * 2f / pieces.Count;
                pieces[i].localPosition = new Vector3(Mathf.Cos(a) * 0.3f, set.pedestalHeight + 0.2f + 0.04f * Mathf.Sin(a * 2f), Mathf.Sin(a) * 0.3f);
            }
        }

        private void Ask()
        {
            var anchor = transform.position + transform.forward * 0.28f + Vector3.up * (set.pedestalHeight + 0.72f);
            var choices = new List<ChoiceBoard.Choice>
            {
                new()
                {
                    id = PlantId, title = "PLANT THE SEED", line = "The tree grows. Guard it, then the boss comes.",
                    model = set.seedLook, colour = new Color(0.13f, 0.36f, 0.16f),
                },
            };
            // The run's one heal, if the Bedroom didn't take it: it stays on the board (dimmed once used), so the plant card
            // never moves under the hand.
            if (RestBoard.CanHeal()) RestBoard.AddHeal(choices);
            board = ChoiceBoard.Open("THE LAST SEED", Line(), choices, Picked, anchor);
            Ready = true;
        }

        private string Line() => $"{Pieces} seed pieces - Tree HP {Health} ({Percent}%)\nPlant to start the defense.";

        private bool Picked(string id)
        {
            if (planting) return true;
            if (RestBoard.Do(id, board)) return false;
            // Only the plant card plants, once (a held trigger's next press is the board's to ignore).
            if (id != PlantId || !Ready)
            {
                Debug.LogWarning($"[Adventure] The seed board ignored '{id}'.");
                return false;
            }
            planting = true;
            StartCoroutine(Plant());
            return true;
        }

        private IEnumerator Plant()
        {
            Ready = false;
            TrialSound.Play(set.plantSound, seed.position, 0.9f);
            foreach (var p in pieces) if (p != null) Destroy(p.gameObject);
            pieces.Clear();
            var at = seed.position;
            Destroy(seed.gameObject);
            seed = null;
            bool held = GameStages.GetBool(TheSeed);
            var lid = GateExit.Global("Lid");
            if (!held && set.finalSeed != null)
            {
                // The chest's own seed, eaten for the player as soon as it has grown (1.5 s): its flag, heal, item and the lid.
                var made = Instantiate(set.finalSeed, at, Quaternion.identity);
                PlayMakerFSM fsm = null;
                foreach (var f in made.GetComponents<PlayMakerFSM>()) if (f.Fsm.GetState(SeedWaits) != null) fsm = f;
                for (float t = 0f; t < 4f && made != null && !GameStages.GetBool(TheSeed); t += Time.deltaTime)
                {
                    if (fsm != null && fsm.ActiveStateName == SeedWaits) fsm.SendEvent(SeedEaten);
                    yield return null;
                }
                if (!GameStages.GetBool(TheSeed))
                {
                    Debug.LogWarning("[Adventure] The final seed didn't answer: planted without it.");
                    GameStages.SetBool(TheSeed, true, this);
                    Send(lid, "Info", "Damage");
                }
            }
            else
            {
                // The seed the gate gave goes in: one piece, as the second fight's seed was, and no more.
                if (!held) GameStages.SetBool(TheSeed, true, this);
                var inventory = Game.Inventory.PlayerInventory.Instance;
                if (inventory != null && set.pieceItem != null) inventory.Add(set.pieceItem, 1);
                Send(lid, "Info", "Damage");
            }
            if (set.puff != null) Destroy(Instantiate(set.puff, transform.position + Vector3.up * 0.4f, Quaternion.identity), 5f);
            Debug.Log($"[Adventure] Planted: {Pieces} pieces, the tree {Percent}% ({(held ? "the gate's seed" : "the final seed")}).");
            Planted = true;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.5f)
            {
                transform.localScale = new Vector3(1f, Mathf.Max(0.02f, 1f - t), 1f);
                yield return null;
            }
            stand.gameObject.SetActive(false);
        }

        /// <summary>The state is left: planted (it goes once its barrels' places are set back), or dead or gone.</summary>
        public void Leave()
        {
            if (board != null) board.Close();
            if (!Planted) Destroy(gameObject);
            else StartCoroutine(GoLater());
        }

        private IEnumerator GoLater()
        {
            float until = Time.time + 12f;
            while (Time.time < until && props != null && props.activeSelf) yield return null;
            Destroy(gameObject);
        }

        private static bool Dark()
        {
            var fade = Game.Locomotion.HeadsetFade.Find();
            return fade != null && fade.Alpha > 0.1f;
        }

        private static bool BoxDown() => Checkpoints.IsDying || Enemies.BoxBomb.IsPlayerDown;

        private static void Send(GameObject to, string fsmName, string eventName)
        {
            if (to != null)
                foreach (var fsm in to.GetComponents<PlayMakerFSM>())
                    if (fsm.FsmName == fsmName)
                    {
                        fsm.SendEvent(eventName);
                        return;
                    }
            Debug.LogWarning($"[Adventure] '{eventName}' wasn't sent: no FSM '{fsmName}' on {(to != null ? to.name : "nothing")}.");
        }
    }
}
