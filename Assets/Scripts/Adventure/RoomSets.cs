using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Clover429;
using Game.Combat;
using Game.Enemies;
using Game.Rooms;
using HutongGames.PlayMaker;
using TMPro;
using UnityEngine;

namespace Game.Adventure
{
    /// <summary>
    /// The four rooms' variants at work (docs/429-Adventure-and-Gates.md P2): which one a room gets (Room Plan, or the hat the
    /// player lifted), its furniture (the room's own set, a few spawn points left out), its encounter, and how long the wave
    /// after it is. GAMESTAGES' own states and bools carry the story on: the room's laughing pumpkin breaks, the boss runs off
    /// with the seed piece, the wave, the way out. The enemy managers' and sets' own values are put back afterwards.
    /// </summary>
    public class RoomSets : MonoBehaviour
    {
        public static RoomSets Instance { get; private set; }

        /// <summary>The variant the player is in now (null: none, or the room as it was).</summary>
        public static AdventureSettings.Variant Now { get; private set; }

        private AdventureSettings.Rooms set;
        private PlayMakerFSM stages;
        private readonly Dictionary<string, int> waves = new();
        private readonly List<GameObject> hidden = new();
        private Transform holder;
        private bool giantOut;
        private int kills;
        private float giantAt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            Now = null;
        }

        public static void Begin(PlayMakerFSM stages)
        {
            if (Instance != null) return;
            Instance = stages.gameObject.AddComponent<RoomSets>();
            Instance.stages = stages;
            Instance.set = AdventureSettings.I.rooms;
            SpiderBarrelDirector.Begin(stages);
        }

        private void OnEnable()
        {
            SpiderBrain.Started += OnStarted;
            EnemyHitDamage.Died += OnDied;
            Game.Bonus.BonusRound.AlsoNeeds = BonusEarned;
            AdventureRun.Reloaded += Forget;
        }

        private void OnDisable()
        {
            SpiderBrain.Started -= OnStarted;
            EnemyHitDamage.Died -= OnDied;
            if (Game.Bonus.BonusRound.AlsoNeeds == BonusEarned) Game.Bonus.BonusRound.AlsoNeeds = null;
            AdventureRun.Reloaded -= Forget;
            StaggeredSpawn.Skip = null;
            if (Instance == this) Instance = null;
        }

        private void Forget()
        {
            if (SpiderBarrelDirector.Instance != null) SpiderBarrelDirector.Instance.Leave("the run was loaded again");
            if (Encounter.Current != null) Encounter.Current.Clear(false);
            PutBackPoints();
            Now = null;
        }

        // ------------------------------------------------------------------------------------------------ a room starts

        /// <summary>
        /// The room's variant for this run: the one it committed to, or one picked now and committed. (With two hats it's
        /// committed as the hat comes off.)
        /// </summary>
        public AdventureSettings.Variant Commit(string room)
        {
            string id = AdventureRun.VariantOf(room);
#if UNITY_EDITOR
            // (The Force menu: this room as one of the Spider Barrels' rooms, whatever the hat or the seed said.)
            if (SpiderBarrelDirector.ForceNext || SpiderBarrelDirector.ForcePack != SpiderBarrelDirector.Pack.None)
                foreach (string its in SpiderBarrelDirector.Rooms)
                    if (its.StartsWith(room + ".")) AdventureRun.SetVariant(room, id = its);
#endif
            var v = set.Find(id);
            if (v == null || !v.Plays || v.room != room)
            {
                id = RoomPlan.Pick(RoomPlan.Live(), room);
                v = set.Find(id);
                AdventureRun.SetVariant(room, id);
                AdventureRun.SaveNow();
            }
            return v;
        }

        /// <summary>
        /// Sets the room up for its variant. False: it's the room as it always was, its own state does it (only the wave's
        /// length is set).
        /// </summary>
        public bool SetUp(string room, string holderName, string manager)
        {
            Now = Commit(room);
            if (SpiderBarrelDirector.Instance != null) SpiderBarrelDirector.Instance.Enter(room, Now, holderName, manager);
            kills = 0;
            giantOut = false;
            Debug.Log($"[Adventure] {room}: {(Now != null ? Now.id : "as it was")}.");
            if (Now == null) return false;
            Wave(manager, HuntSettings.WaveOf(Now));
            if (!Encounter.MakesPumpkin(Now.kind)) return false;

            holder = stages.transform.Find(holderName);
            if (holder == null)
            {
                Debug.LogError($"[Adventure] No {holderName}: {room} stays as it was.");
                return false;
            }
            // The points it leaves out: the ones that wait for their turn are skipped, the ones that are on by themselves go
            // off until the room is done.
            StaggeredSpawn.Skip = LeavesOut;
            LayOut(HuntSettings.I != null ? HuntSettings.I.LayoutOf(Now.id) : null);
            hidden.Clear();
            foreach (Transform t in holder)
                if (t.gameObject.activeSelf && LeavesOut(t.gameObject))
                {
                    t.gameObject.SetActive(false);
                    hidden.Add(t.gameObject);
                }
            holder.gameObject.SetActive(true);
            Encounter.Begin(Now);
            return true;
        }

        private static bool LeavesOut(GameObject point)
        {
            if (Now == null || point == null) return false;
            var layout = HuntSettings.I != null ? HuntSettings.I.LayoutOf(Now.id) : null;
            if (layout != null && layout.LeavesOut(point.transform)) return true;
            foreach (string s in Now.leaveOut) if (!string.IsNullOrEmpty(s) && point.name.Contains(s)) return true;
            return false;
        }

        // Another layout of the same furniture (Hunt And War): its spawn points stand elsewhere for this one room. They go back
        // once they have made their things (or the scene is loaded again).
        private readonly List<(Transform point, Vector3 at, Quaternion turn)> moved = new();

        private void LayOut(HuntSettings.Layout layout)
        {
            PutBackPoints();
            StaggeredSpawn.LowFirst = layout != null;
            if (layout == null) return;
            foreach (var m in layout.moves)
            {
                var point = layout.PointOf(holder, m.point, m.which);
                if (point == null)
                {
                    Debug.LogWarning($"[Hide And Seek] {Now.id}: no {m.point} ({m.which}) in {holder.name}.");
                    continue;
                }
                moved.Add((point, point.localPosition, point.localRotation));
                point.localPosition = m.at;
                point.localRotation = Quaternion.Euler(0f, m.turn, 0f);
            }
            var parent = Game.Gates.GateExit.Global("CurrentlySpawnedStuffs");
            foreach (var e in layout.extras)
                if (e.prefab != null) Instantiate(e.prefab, e.at, Quaternion.Euler(0f, e.turn, 0f), parent != null ? parent.transform : null);
        }

        private void PutBackPoints()
        {
            foreach (var (point, at, turn) in moved)
            {
                if (point == null) continue;
                point.localPosition = at;
                point.localRotation = turn;
            }
            moved.Clear();
        }

        /// <summary>The room's pumpkin broke (its state ends): the encounter pays and steps aside, the set is whole again.</summary>
        public void PumpkinBroke(bool broken)
        {
            StaggeredSpawn.Skip = null;
            PutBackPoints();
            foreach (var go in hidden) if (go != null) go.SetActive(true);
            hidden.Clear();
            if (Encounter.Current != null) Encounter.Current.StageOver(broken);
        }

        /// <summary>The room is cleared: what an encounter left goes with it.</summary>
        public void Cleared()
        {
            if (SpiderBarrelDirector.Instance != null) SpiderBarrelDirector.Instance.Leave("the room is cleared");
            if (Encounter.Current != null) Encounter.Current.Clear(true);
        }

        /// <summary>
        /// The room's way out opens: a hat whose reward was for the whole fight pays now. Fought: from the room's fight, by its
        /// seed piece being taken, which is what wins a room (it isn't needed that the player's own blow was the last one on a
        /// bug). Any other way here (a jump, a clean-up) pays nothing.
        /// </summary>
        public void RoomWon(string room, bool fought)
        {
            if (Now == null || Now.room != room) return;
            // (A room with an encounter paid as that was won.)
            if (!Encounter.MakesPumpkin(Now.kind))
            {
                if (fought) RoomReward.Pay(Now, "seed taken");
                else Debug.Log($"[Wraps] {Now.id}: its way out opened without its fight, so nothing is paid.");
            }
            Now = null;
        }

        // How many bugs come before the boss; 0 = the manager's own number.
        private void Wave(string manager, int size)
        {
            var t = stages.transform.parent != null ? stages.transform.parent.Find(manager) : null;
            if (t == null) { Debug.LogError($"[Adventure] No {manager}."); return; }
            foreach (var fsm in t.GetComponents<PlayMakerFSM>())
            {
                var v = fsm.FsmVariables.FindFsmInt("waveSize");
                if (v == null) continue;
                if (!waves.ContainsKey(manager)) waves[manager] = v.Value;
                v.Value = size > 0 ? Mathf.Min(size, waves[manager]) : waves[manager];
            }
        }

        // ------------------------------------------------------------------------------------------------ the giant, and the bonus

        private void OnStarted(SpiderBrain bug)
        {
            if (Now == null || Now.kind != AdventureSettings.EncounterKind.Giant || giantOut || !bug.IsBoss || bug.IsChaos) return;
            if (stages == null || stages.ActiveStateName != "Enemy2 - Wait") return;
            giantOut = true;
            giantAt = Time.time;
            bug.MakeGiant(set.giantSize, set.giantHealth);
            Encounter.Say("THE GIANT!", "Only one. A big one.");
        }

        private void OnDied(EnemyHitDamage enemy)
        {
            // (Not the one out of a spider barrel: the bonus is for the room's own bugs.)
            if (enemy != null && enemy.CountsAsKill && enemy.KilledByPlayer && !SpiderBrain.IsBarrelSpider(enemy.gameObject)) kills++;
        }

        // The bonus round after a room is for a player who beat every bug before the seed: never because none came. The giant
        // is one bug, so it's his clock instead.
        private bool BonusEarned()
        {
            if (Now == null) return true;
            if (kills == 0) return false;
            return Now.kind != AdventureSettings.EncounterKind.Giant || (giantOut && Time.time - giantAt <= set.giantBonusSeconds);
        }
    }

    /// <summary>
    /// Two hats, two rooms (docs/429-Adventure-and-Gates.md P2): the hat table comes up as ever, with two hats on it, and over
    /// each stands what's under it: a picture, its name, what you do, what it pays and what's the catch. Lifting a hat is the
    /// choice, as it always was; no other menu asks again. What's offered and what was taken is in the save.
    /// </summary>
    public class HatOffer : MonoBehaviour
    {
        private class Hat
        {
            public string point, state;
            public AdventureSettings.Variant variant;
            public Transform at;
            public RectTransform card;
        }

        public static HatOffer Current { get; private set; }

        private readonly List<Hat> hats = new();
        private AdventureSettings set;
        private string room;
        private PlayMakerFSM table;
        private Coroutine showing;

        public string Room => room;
        public IReadOnlyList<string> Offered => hats.ConvertAll(h => h.variant.id);
        public bool Shown => hats.Count > 0 && hats[0].card != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        /// <summary>The room's hat table is coming up.</summary>
        public static void Begin(string room)
        {
            if (Current != null) Destroy(Current.gameObject);
            Current = new GameObject("Hat Offer " + room).AddComponent<HatOffer>();
            Current.room = room;
        }

        public static void End()
        {
            if (Current != null) Destroy(Current.gameObject);
            Current = null;
        }

        /// <summary>The two of this room: as they were offered before, or picked now. One, if the run took one already.</summary>
        public static List<string> Pair(string room)
        {
            var rooms = AdventureSettings.I.rooms;
            var taken = rooms.Find(AdventureRun.VariantOf(room));
            if (taken != null && taken.Plays) return new List<string> { taken.id };
            string kept = AdventureRun.ChoiceOf("hats." + room);
            var two = string.IsNullOrEmpty(kept) ? null : kept.Split(',').Where(id => rooms.Find(id) is { Plays: true }).ToList();
            if (two == null || two.Count < 2)
            {
                two = RoomPlan.Offer(RoomPlan.Live(), room).ToList();
                AdventureRun.SetChoice("hats." + room, string.Join(",", two));
                AdventureRun.SaveNow();
            }
            return two;
        }

        private void Start()
        {
            set = AdventureSettings.I;
            showing = StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            float until = Time.time + 6f;
            while (table == null && Time.time < until)
            {
                foreach (var fsm in FindObjectsByType<PlayMakerFSM>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                    if (fsm.FsmName == "Magic_Hat_GAME") table = fsm;
                yield return null;
            }
            if (table == null)
            {
                Debug.LogError($"[Adventure] {room}: no hat table came. The room picks for itself.");
                yield break;
            }
            Lay();
            // (The hats pop out of the table's top 7 and more seconds after it started to rise.)
            while (table != null && !hats.TrueForAll(h => h.at == null || table.transform.Find(HatName(h)) != null)) yield return null;
            foreach (var h in hats)
            {
                if (table == null || h.at == null) continue;
                Card(h);
                TrialSound(h);
                yield return new WaitForSeconds(0.25f);
            }
            while (table != null)
            {
                foreach (var h in hats)
                    if (table.ActiveStateName == h.state)
                    {
                        Taken(h);
                        yield break;
                    }
                yield return null;
            }
        }

        private static string HatName(Hat h) => h.state.StartsWith("Hat_Green") ? "Hat_Green(Clone)" : h.state.StartsWith("Hat_Black") ? "Hat_Black(Clone)" : "Hat_Blue(Clone)";

        // Two of the table's hats, each with its own room's skull under it; a third stays in the table.
        private void Lay()
        {
            var two = Pair(room);
            bool three = table.transform.Find("Hat_3_Pos") != null;
            var points = three ? new[] { ("Hat_1_Pos", "Hat_Green_Random_Stuffs"), ("Hat_3_Pos", "Hat_Blue_Random_Stuffs") }
                : new[] { ("Hat_1_Pos", "Hat_Green_Random_Stuffs"), ("Hat_2_Pos", "Hat_Black_Random_Stuffs") };
            if (three) table.transform.Find("Hat_2_Pos").gameObject.SetActive(false);
            for (int i = 0; i < points.Length; i++)
            {
                var at = table.transform.Find(points[i].Item1);
                if (i >= two.Count)
                {
                    if (at != null) at.gameObject.SetActive(false);
                    continue;
                }
                var h = new Hat { point = points[i].Item1, state = points[i].Item2, variant = set.rooms.Find(two[i]), at = at };
                hats.Add(h);
                var skull = set.rooms.SkullOf(h.variant);
                var under = table.Fsm.GetState(h.state)?.Actions.OfType<HutongGames.PlayMaker.Actions.CreateObject>().FirstOrDefault();
                if (skull != null && under != null) under.gameObject.Value = skull;
                else Debug.LogError($"[Adventure] {room}: no skull for {h.variant.id}.");
            }
        }

        // The catch: on a protection room in its changed form, what's different (and it's told before the hat comes off).
        private static string Catch(AdventureSettings.Variant v) => v.defence.Length > 0 && GreenChallenge.Defends(v) ? v.defence : v.risk;

        private void TrialSound(Hat h) => Game.Bonus.TrialSound.Play(set.boards.openSound, h.at.position, set.boards.volume);

        private void Card(Hat h)
        {
            if (CloverLook.On)
            {
                CloverSign(h);
                return;
            }
            var v = h.variant;
            // (Paid once a run: not promised again after a game over sent the player back here.)
            var (wraps, candies) = RoomReward.Left(v);
            float sweet = candies > 0 ? 26f : 0f;
            const float w = 300f;
            float high = 262f + sweet;
            var look = set.boards;
            var card = WorldUI.CreatePanel("Hat Card " + v.id, w, high, look.scale, look.back);
            card.SetParent(transform, false);
            h.card = card;
            void Text(string s, float top, float tall, float size, Color colour, bool bold)
            {
                var t = WorldUI.CreateText("Text", card, s, size, bold ? FontStyles.Bold : FontStyles.Normal, TextAlignmentOptions.Center, colour, null);
                WorldUI.Place(t, 10f, top, w - 20f, tall);
                t.enableAutoSizing = true;
                t.fontSizeMin = 11f;
                t.fontSizeMax = size;
            }
            Text(v.title, 104f, 38f, 30f, Color.white, true);
            Text(v.line, 142f, 44f, 20f, new Color(0.88f, 0.92f, 1f), false);
            Text(RoomReward.WrapsLine(wraps), 188f, 30f, 22f, look.lit, true);
            Text(RoomReward.CandiesLine(candies), 216f, 26f, 18f, look.lit, false);
            Text(Catch(v), 220f + sweet, 34f, 18f, new Color(1f, 0.55f, 0.45f), false);
            if (v.look != null)
            {
                var holder = new GameObject("Model Holder", typeof(RectTransform));
                holder.transform.SetParent(card, false);
                var rect = (RectTransform)holder.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
                rect.anchoredPosition3D = new Vector3(0f, -46f, -0.07f / look.scale);
                ModelLook.Make(v.look, holder.transform, 0.15f, card: true);
            }
            Hold(h);
        }

        private const float SignWide = 420f, SignNarrow = 300f, SignSide = 25f, SignPicture = 142f;

        // In the Clover look: the picture on the left and its words on the right, or (the hats too close together for two of
        // those) the picture on top. As tall as its words need. Only a sign: the hat under it is what's lifted.
        private void CloverSign(Hat h)
        {
            var v = h.variant;
            var look = set.boards;
            var card = WorldUI.CreatePanel("Hat Card " + v.id, SignWide, 100f, look.scale, Color.clear);
            card.SetParent(transform, false);
            h.card = card;
            CloverLook.Panel(card, true, 26f, 46f);
            // (Some looks show nothing: then the words stand in the middle.)
            var holder = new GameObject("Model Holder", typeof(RectTransform)).GetComponent<RectTransform>();
            holder.SetParent(card, false);
            var picture = ModelLook.Make(Picture(v, out bool over), holder, 0.15f, card: true);

            float apart = float.PositiveInfinity;
            foreach (var other in hats)
                if (other != h && other.at != null && h.at != null) apart = Mathf.Min(apart, Vector3.Distance(other.at.position, h.at.position));
            bool wide = picture != null && apart >= (SignWide + 12f) * look.scale, stacked = picture != null && !wide;
            float width = wide ? SignWide : SignNarrow, left = wide ? SignSide + SignPicture + 8f : SignSide, words = width - left - SignSide + (wide ? 6f : 0f);
            var align = wide ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.Top;

            var name = CloverLook.Text("Name", card, v.title, true, 30f, 17f, CloverLook.Gold, wide ? TextAlignmentOptions.Left : TextAlignmentOptions.Center, false);
            var line = CloverLook.Text("Line", card, v.line, false, 20f, 15f, CloverLook.Ivory, align);
            float lineHigh = CloverLook.Tall(line, v.line, 20f, words);
            // (Paid once a run: not promised again after a game over sent the player back here.)
            var (wraps, candies) = RoomReward.Left(v);
            bool pays = wraps > 0, sweet = candies > 0, risky = !string.IsNullOrEmpty(Catch(v));
            float all = 36f + lineHigh + (pays ? 38f : 0f) + (sweet ? 28f : 0f) + (risky ? 36f : 0f);
            float high = Mathf.Max(wide ? SignPicture : 0f, all + (stacked ? 100f : 0f)) + 2f * SignSide;
            float top = stacked ? SignSide + 100f : (high - all) * 0.5f;
            card.sizeDelta = new Vector2(width, high);

            CloverLook.Place(name, left, top, words, 34f);
            top += 36f;
            float even = CloverLook.Even(line, v.line, 20f, words);
            CloverLook.Place(line, wide ? left : left + (words - even) * 0.5f, top, even, lineHigh + 2f);
            top += lineHigh;
            if (pays)
            {
                CloverLook.IconRow(card, CloverIcon.Kind.Candy, RoomReward.WrapsLine(wraps), true, 23f, CloverLook.LeafLight, left, top + 9f, words, 28f, !wide);
                top += 38f;
            }
            if (sweet)
            {
                // The candies to eat: under the Wraps' words, without their icon (that's the Wrap's).
                var eat = CloverLook.Text("Candies To Eat", card, RoomReward.CandiesLine(candies), false, 20f, 14f, CloverLook.Gold,
                    wide ? TextAlignmentOptions.Left : TextAlignmentOptions.Center, false);
                float under = wide ? 28f * 1.3f + 9f : 0f;
                CloverLook.Place(eat, left + under, top + 3f, words - under, 25f);
                top += 28f;
            }
            if (risky) CloverLook.IconRow(card, CloverIcon.Kind.Warning, Catch(v), false, 20f, CloverLook.Peach, left + (wide ? 4f : 0f), top + 8f, words, 27f, !wide);

            if (picture != null)
            {
                holder.anchorMin = holder.anchorMax = new Vector2(wide ? 0f : 0.5f, 1f);
                holder.anchoredPosition3D = new Vector3(wide ? SignSide + SignPicture * 0.5f : 0f, wide ? -high * 0.5f : -SignSide - 46f, -0.06f / look.scale);
                if (stacked) holder.localScale *= 0.85f;
                // Seen a little from above and from its corner. (Upside down: only this little copy; the room does that itself.)
                if (picture.Turn != 0f)
                {
                    holder.localRotation = Quaternion.Euler(-16f, 0f, 0f) * (over ? Quaternion.Euler(0f, 0f, 170f) : Quaternion.identity);
                    picture.transform.localRotation = Quaternion.Euler(0f, -35f, 0f);
                }
            }
            Hold(h);
        }

        // What stands for the room on its sign: its own look; a chaos room (its look is its skull): the room as it was, upside down.
        private GameObject Picture(AdventureSettings.Variant v, out bool over)
        {
            over = false;
            if (v.skull != AdventureSettings.Skull.Chaos) return v.look;
            var plain = System.Array.Find(set.rooms.list, o => o != null && o.room == v.room && o.fallback);
            over = plain != null && plain != v && plain.look != null;
            return over ? plain.look : v.look;
        }

        // Over its hat, turned to the player (and up out of the hat's way).
        private void Hold(Hat h)
        {
            if (h.card == null || h.at == null || Camera.main == null) return;
            var head = Camera.main.transform;
            var at = h.at.position;
            at.y = Mathf.Clamp(head.position.y - 0.22f, at.y + 0.28f, at.y + 0.75f);
            h.card.position = at;
            WorldUI.Face(h.card, head);
        }

        private void LateUpdate()
        {
            foreach (var h in hats) Hold(h);
        }

        private void Taken(Hat h)
        {
            AdventureRun.SetVariant(room, h.variant.id);
            AdventureRun.SaveNow();
            Debug.Log($"[Adventure] {room}: the hat of {h.variant.id}.");
            foreach (var other in hats)
                if (other != h && other.card != null)
                {
                    if (set.rooms.puff != null) EffectPool.Play(set.rooms.puff, other.card.position + Vector3.up * 0.15f, 0.5f);
                    Destroy(other.card.gameObject);
                }
        }

        private void OnDestroy()
        {
            if (showing != null) StopCoroutine(showing);
            if (Current == this) Current = null;
        }
    }
}

namespace HutongGames.PlayMaker.Actions
{
    [ActionCategory("Story")]
    [Tooltip("Between a hat's smoke and the room's own state: the run's variant for this room. The room as it was: sends Classic. " +
             "Another one: sets it up and finishes once the room's laughing pumpkin is broken. (Adventure Flow.)")]
    public class RoomVariantStop : FsmStateAction
    {
        public string room, holder, manager, pumpkinBool;
        public FsmEvent classic;

        private FsmBool broke;
        private bool mine;

        public override void OnEnter()
        {
            var sets = Game.Adventure.RoomSets.Instance;
            Game.Adventure.HatOffer.End();
            mine = sets != null && sets.SetUp(room, holder, manager);
            if (!mine)
            {
                Fsm.Event(classic);
                return;
            }
            broke = Fsm.Variables.FindFsmBool(pumpkinBool);
            Game.Rooms.StagePumpkinRescue.StartWaiting();
            if (broke == null) UnityEngine.Debug.LogError($"[Adventure] GAMESTAGES has no bool '{pumpkinBool}' ({room}): the room waits for its pumpkin itself to break.");
        }

        /// <summary>Its room waits, and GAMESTAGES has no bool by that name.</summary>
        public bool NoBool => mine && broke == null;

        // (No such bool: a wrong name must never open the next room. The pumpkin itself tells.)
        private bool Broke => broke != null ? broke.Value : Game.Rooms.StagePumpkinRescue.BrokeIn(State.Name);

        public override void OnUpdate()
        {
            if (mine && Broke) Finish();
        }

        public override void OnExit()
        {
            if (mine && Game.Adventure.RoomSets.Instance != null) Game.Adventure.RoomSets.Instance.PumpkinBroke(Broke);
            mine = false;
        }
    }

    [ActionCategory("Story")]
    [Tooltip("One of three magic candies, once a run for each of rooms 1 to 3. Nothing to pick: finishes. (Adventure Flow.)")]
    public class CandyStop : FsmStateAction
    {
        public int after = 1;

        private Game.Adventure.CandyChoice choice;

        public override void OnEnter()
        {
            choice = Game.Adventure.CandyChoice.Waits(after) ? new Game.Adventure.CandyChoice(after) : null;
            if (choice == null) Finish();
        }

        public override void OnUpdate()
        {
            if (choice == null || choice.Over) Finish();
        }

        public override void OnExit()
        {
            choice?.Close();
            choice = null;
        }
    }
}
