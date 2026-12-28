using System.Collections.Generic;
using Game.Combat;
using Game.Enemies;
using Game.Locomotion;
using Game.Rooms;
using UnityEngine;
using UnityEngine.AI;
using Debug = UnityEngine.Debug;

namespace Game.Adventure
{
    /// <summary>
    /// Spider Barrels as packs (plan/game/429-Spider-Barrel-Packs.md, 2026-12-28; Adventure Settings, Spider Barrels, Packs):
    /// a corner with barrels stands in every room that has one written down. One roll for the whole corner, from the run's
    /// seed: two of them have a spider in them, or three, or none has and it's an ordinary stash. They sleep until the Knight
    /// looks their way, or hits one: two knocks from two barrels, legs on the first, then one after another they rush, never
    /// two at once and never more than two spiders out. A barrel somebody breaks before it ran lets its spider out too; one
    /// that was picked up never runs again. Nobody looks: one more chance as the fight starts, then they stay barrels.
    /// Everything the single barrel keeps to holds: the same warning, rush, break, landing and dizzy spider, nothing of it
    /// counts for the room, and Leave calls it all off.
    /// </summary>
    public partial class SpiderBarrelDirector
    {
        public enum Pack { None, Ordinary, Pair, Trio }

        /// <summary>One barrel of the pack. Armed: asleep, its spider in it. Running: the warning or the rush. Broken: it's done. Off: only a barrel.</summary>
        public enum Part { Armed, Running, Broken, Off }

        private enum Phase { Search, Between, Fight, Over }

        private const float SettleSeconds = 1.5f, FallingSeconds = 4f, KnockApart = 0.32f, KnocksToLegs = 0.62f, PeekSeconds = 0.6f, Apart = 0.8f, FromPlayer = 1.2f;

        public class Member
        {
            public int id;
            public GameObject barrel;
            public Part part;
            public string why = "";
            public SpiderBarrelCharge charge;
            public SpiderBrain spider;
            public float outAt;
            // It was in a hand: it never runs by itself any more, its spider is still in it.
            public bool moved;
            internal object prop;
        }

        /// <summary>The next room that may have a pack has this one, whatever the roll says (menus and tests; every safety check stays). None: the dice.</summary>
        public static Pack ForcePack;
        /// <summary>Its corners are drawn in the Scene view, with why a place can't be used.</summary>
        public static bool ShowCorners;

        /// <summary>For tests: what the roll said, what stands there, how many woke, the most spiders out at once, and every line of it.</summary>
        public Pack Rolled { get; private set; }
        public Pack Armed { get; private set; }
        public int Revealed { get; private set; }
        public int MostOut { get; private set; }
        public IReadOnlyList<Member> Members => members;
        public IReadOnlyList<GameObject> Extras => extras;
        public static readonly List<string> Told = new();

        private bool packed;
        private AdventureSettings.BarrelPacks packs;
        private readonly List<AdventureSettings.BarrelCorner> corners = new();
        private AdventureSettings.BarrelCorner corner;
        private readonly List<Member> members = new();
        private readonly List<GameObject> extras = new();
        private readonly List<(Transform point, Vector3 at)> shifted = new();
        private readonly List<(Vector3 at, string no)> places = new();
        private readonly List<Prop> waiting = new();
        private readonly List<Transform> gone = new();
        private StaggeredSpawn filler;
        private string rejects = "", placeless = "";
        private Member running, leader;
        private float placedAt, readyAt, lookedFor, nextAt, waitsFrom, hintAt, fightAt, lookAgainAt;
        private bool put, fought, knockedAgain, hinted, quietTell;

        // ------------------------------------------------------------------------------------------------ the roll

        /// <summary>
        /// What a corner is in this run: from its seed, the room, the variant and its layout, so it's the same after a quit. A
        /// slot without a win never has three.
        /// </summary>
        public static Pack RollPack(int seed, string room, string variant, bool won, AdventureSettings.BarrelPacks packs)
        {
            float all = packs.ordinary + packs.pair + packs.trio;
            if (all <= 0f) return Pack.Ordinary;
            string layout = HuntSettings.I != null && HuntSettings.I.LayoutOf(variant) != null ? "moved" : "own";
            float roll = RoomPlan.Roll(seed, $"spiderpack.{room}.{variant}.{layout}") * all;
            if (roll < packs.ordinary) return Pack.Ordinary;
            return roll < packs.ordinary + packs.pair || !won ? Pack.Pair : Pack.Trio;
        }

        /// <summary>The room variants that may have one now (their ids).</summary>
        public static IEnumerable<string> Rooms
        {
            get
            {
                var its = AdventureSettings.I.spiderBarrels;
                if (!its.packs.on) return its.variants;
                var ids = new List<string>();
                foreach (var c in its.packs.corners) if (c.on && !ids.Contains(c.variant)) ids.Add(c.variant);
                return ids;
            }
        }

        // ------------------------------------------------------------------------------------------------ the room starts

        private void EnterPack(AdventureSettings.Variant variant, string holderName, string managerName)
        {
            packs = set.packs;
            var forced = ForcePack;
            if (ForceNext && forced == Pack.None) forced = Pack.Pair;
            corners.Clear();
            foreach (var c in packs.corners) if (c.on && c.variant == variant.id && c.places.Length > 1) corners.Add(c);
            if (corners.Count == 0 || variant.barrels || set.spider == null || set.prefabs.Length == 0)
            {
                Say($"{variant.id}: no corner for a pack here.");
                return;
            }
            ForcePack = Pack.None;
            ForceNext = false;
            if (!FindRoom(variant.id, holderName, managerName)) return;
            // (Which corner first, if it has more than one: the seed's too, and nothing else goes by this roll.)
            if (corners.Count > 1 && RoomPlan.Roll(AdventureRun.Seed, $"spiderpack.where.{variant.id}") < 0.5f) corners.Reverse();
            corner = corners[0];
            bool won = BossWinPower.Wins > 0;
            Rolled = forced != Pack.None ? forced : RollPack(AdventureRun.Seed, room, variant.id, won, packs);
            string as_ = forced != Pack.None ? " (forced)" : "";
            if (forced == Pack.None && corner.notFirstRun && AdventureRun.FirstRun) (Rolled, as_) = (Pack.Ordinary, " (the first run: only barrels)");
            if (corner.roomsOwn)
            {
                points.Clear();
                foreach (var fsm in holder.GetComponentsInChildren<PlayMakerFSM>(true)) points.Add(fsm);
                foreach (var move in corner.moves) Shift(move);
            }
            packed = true;
            put = fought = false;
            setAt = -1f;
            rejects = placeless = "";
            lookAgainAt = 0f;
            Revealed = MostOut = 0;
            Armed = Pack.None;
            fightAt = -1f;
            Go(Step.Room, $"{variant.id}, seed {AdventureRun.Seed}, {(won ? "won before" : "no win yet")}: {Rolled}{as_} in the {corner.name}");
        }

        // One of the room's own barrels is made somewhere else this once: its spawn point stands there until it has made it.
        private void Shift(AdventureSettings.BarrelMove move)
        {
            Transform best = null;
            float nearest = 0.15f;
            foreach (Transform t in holder)
            {
                float far = Vector3.Distance(t.localPosition, move.from);
                if (far >= nearest || !t.name.Contains("Barrel")) continue;
                nearest = far;
                best = t;
            }
            if (best == null)
            {
                Debug.LogWarning($"[Spider Barrel] {room}: no barrel's point at {move.from:F2}, so it stays as it is.");
                return;
            }
            shifted.Add((best, best.localPosition));
            best.localPosition = move.to;
        }

        private void PutPointsBack()
        {
            foreach (var (point, at) in shifted) if (point != null) point.localPosition = at;
            shifted.Clear();
        }

        // ------------------------------------------------------------------------------------------------ tenth of a second by tenth of a second

        private Phase Where
        {
            get
            {
                string now = stages.ActiveStateName ?? "";
                if (now == corner.fightState)
                {
                    if (EnemyWave.Alive(manager.Fsm) > 0) { fought = true; return Phase.Fight; }
                    return fought && WaveOver ? Phase.Over : Phase.Between;
                }
                if (now == corner.searchState) return Phase.Search;
                return now.StartsWith("Boss Escape") || now.StartsWith("Smoke") ? Phase.Between : Phase.Over;
            }
        }

        private void PackTick()
        {
            var phase = Where;
            if (Now == Step.Room)
            {
                if (setAt >= 0f && phase == Phase.Over) Rest("the room went on before they stood");
                else Prepare();
                return;
            }
            WatchMembers();
            if (Now == Step.Out)
            {
                if (Out() == 0) Go(Step.Over, "its spiders are gone");
                return;
            }
            if (phase == Phase.Over)
            {
                StopRunning(false);
                Rest(fought ? "the fight is over" : "the room went on");
                return;
            }
            // The boss runs off with the seed, or no bug is out yet: nothing new, and what had begun stops.
            if (phase == Phase.Between || Resting)
            {
                StopRunning(true);
                waitsFrom = Time.time;
                lookedFor = 0f;
                return;
            }
            if (phase == Phase.Fight && fightAt < 0f)
            {
                fightAt = Time.time;
                waitsFrom = Time.time + set.waitSeconds;
            }
            switch (Now)
            {
                case Step.Quiet: Listen(phase); break;
                case Step.Hint: Hint(); break;
                case Step.Awake: Run(phase); break;
            }
        }

        // The player isn't playing right now: a menu, a board, the hats, a fall.
        private static bool Resting => Game.Saving.Checkpoints.IsDying || Time.timeScale <= 0f || HatOffer.Current != null || ChoiceBoard.IsOpen;

        // ------------------------------------------------------------------------------------------------ the corner is filled

        private void Prepare()
        {
            if (setAt < 0f)
            {
                if (!holder.gameObject.activeInHierarchy) return;
                setAt = placedAt = Time.time;
                holder.TryGetComponent(out filler);
            }
            if (corner.roomsOwn) Catch();
            else if (!put)
            {
                // Once the room's own things are there (a third of a second, under the smoke).
                if (filler != null && filler.Filling && Time.time - setAt < 2f) return;
                put = true;
                placedAt = Time.time;
                while (!Fill(corner))
                {
                    corners.Remove(corner);
                    if (corners.Count == 0) { Go(Step.Over, "no room for two barrels: " + rejects); return; }
                    corner = corners[0];
                }
            }
            if (Time.time - placedAt < SettleSeconds) return;
            PutPointsBack();
            Watch();
            Arm();
        }

        // Its barrels, all or none: first every place is looked at, then they're made.
        private bool Fill(AdventureSettings.BarrelCorner c)
        {
            var stuff = Stuff;
            places.Clear();
            var free = new List<Vector3>();
            foreach (var place in c.places)
            {
                Vector3 at = holder.TransformPoint(place);
                string no = Taken(at, free);
                places.Add((at, no));
                if (no != null) { rejects += $"[{place.x:F2} {place.z:F2} {no}] "; continue; }
                if (free.Count < packs.props) free.Add(at);
            }
            if (stuff == null || free.Count < 2) return false;
            placeless = rejects;
            foreach (var at in free) Aside(at, free);
            // (Each a quarter turn on, so they don't look the same. Turned more than a little, their square colliders reach into each other's room.)
            for (int i = 0; i < free.Count; i++)
            {
                var made = Instantiate(set.prefabs[0], free[i], holder.rotation * Quaternion.Euler(0f, i * 90f + (i % 2 == 0 ? c.turn : -c.turn), 0f), stuff);
                extras.Add(made);
                Add(made);
            }
            return true;
        }

        // A candy on the floor makes way (the pumpkin that hid the hats leaves some just there). Nothing else does.
        private static bool Rolls(Collider thing) => SpiderBarrelCharge.SmallAndLoose(thing) && thing.attachedRigidbody.name.StartsWith("Candy_");

        // It's put out from under the barrel, towards the middle of the room.
        private void Aside(Vector3 at, List<Vector3> all)
        {
            int count = Physics.OverlapBoxNonAlloc(at + Vector3.up * 0.4f, new Vector3(FootRoom, 0.5f, FootRoom), near, holder.rotation, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (near[i].transform.IsChildOf(player.transform) || !Rolls(near[i])) continue;
                var body = near[i].attachedRigidbody;
                Vector3 to = body.position, step = Flat(holder.position - at) * 0.3f;
                for (int tries = 0; tries < 8 && all.Exists(b => Flat(b - to, false).magnitude < 0.62f); tries++) to += step;
                body.position = to;
                body.transform.position = to;
            }
        }

        private string Taken(Vector3 at, List<Vector3> free)
        {
            foreach (var other in free) if (Flat(other - at, false).magnitude < Apart) return "too near another";
            if (Flat(player.Camera.transform.position - at, false).magnitude < FromPlayer) return "the player is there";
            int count = Physics.OverlapBoxNonAlloc(at + Vector3.up * 0.4f, new Vector3(FootRoom, 0.3f, FootRoom), near, holder.rotation, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++) if (!near[i].transform.IsChildOf(player.transform) && !Rolls(near[i])) return near[i].name + " is there";
            if (!FloorUnder(at, player.transform, out float floor) || Mathf.Abs(floor - at.y) > 0.08f) return "no floor";
            return FallEdge.Covers(at) ? "over the edge" : null;
        }

        // Which of them have a spider: one after another (their legs are made ahead of time), each with a way out once the ones before it have run.
        private void Arm()
        {
            if (Rolled == Pack.Ordinary)
            {
                Armed = Pack.Ordinary;
                Go(Step.Over, $"an ordinary stash, {props.Count} barrels");
                return;
            }
            if (waiting.Count == 0 && members.Count == 0) Line();
            if (Time.time < lookAgainAt) return;
            int want = Mathf.Min(Rolled == Pack.Trio ? 3 : 2, corner.places.Length);
            bool falling = Time.time - placedAt < FallingSeconds;
            while (waiting.Count > 0 && members.Count < want)
            {
                var p = waiting[0];
                waiting.RemoveAt(0);
                string no = Standing(p);
                var charge = no == null ? SpiderBarrelCharge.PutOn(p.go, set, player) : null;
                if (no == null && charge == null) no = "a part is missing";
                if (no == null) no = NoWay(p, charge);
                if (no == null)
                {
                    members.Add(new Member { id = members.Count + 1, barrel = p.go, charge = charge, prop = p });
                    gone.Add(p.go.transform);
                    // (Legs for one barrel a tick.)
                    return;
                }
                if (charge != null) charge.CallOff(true);
                rejects += $"[{p.go.transform.position.x:F2} {p.go.transform.position.z:F2} {no}] ";
            }
            if (members.Count < want && falling)
            {
                // (What hung on the walls may still be falling: it looks again in a second.)
                lookAgainAt = Time.time + 1f;
                rejects = placeless;
                waiting.Clear();
                foreach (var p in Ordered()) if (members.Find(m => m.barrel == p.go) == null) waiting.Add(p);
                return;
            }
            if (members.Count < 2)
            {
                foreach (var m in members) Off(m, "alone");
                Go(Step.Over, "fewer than two could run, so none: " + rejects);
                return;
            }
            Armed = members.Count == 3 ? Pack.Trio : Pack.Pair;
            foreach (var m in members) m.charge.Vacated = null;
            EnemyHitDamage.Died += OnBarrelDied;
            EnemyHitDamage.AnyHit += OnBarrelHit;
            readyAt = Time.time + packs.quietSeconds;
            lookedFor = 0f;
            string all = "";
            foreach (var m in members) all += $" {m.id} at ({m.barrel.transform.position.x:F2}, {m.barrel.transform.position.z:F2})";
            Go(Step.Quiet, $"{Armed} armed of {props.Count} barrels:{all}{(rejects.Length > 0 ? "; not " + rejects : "")}");
        }

        private void Line()
        {
            waiting.Clear();
            gone.Clear();
            waiting.AddRange(Ordered());
        }

        // As the corner names its places, the first one first. A barrel on none of them never has a spider.
        private List<Prop> Ordered()
        {
            var list = new List<Prop>();
            foreach (var place in corner.places)
            {
                Vector3 at = holder.TransformPoint(place);
                Prop best = null;
                float nearest = 0.35f;
                foreach (var p in props)
                {
                    if (p.go == null || list.Contains(p)) continue;
                    float far = Vector3.Distance(p.go.transform.position, at);
                    if (far >= nearest) continue;
                    nearest = far;
                    best = p;
                }
                if (best != null) list.Add(best);
            }
            return list;
        }

        // A clear start in at least two directions into the room, with the ones that run before it gone, and floor a spider can walk on.
        private string NoWay(Prop p, SpiderBarrelCharge charge)
        {
            charge.Vacated = gone;
            Vector3 from = p.go.transform.position;
            int clear = 0;
            string first = "";
            for (int i = 0; i < 5; i++)
            {
                Vector3 to = i == 0 ? player.Camera.transform.position : holder.TransformPoint(new Vector3(i == 1 ? 1f : i == 2 ? -1f : 0f, 0f, i == 3 ? 1f : i == 4 ? -1f : 0f));
                Vector3 way = Flat(to - from, false);
                if (way.magnitude < set.clearLane) continue;
                way.Normalize();
                if (charge.ClearLane(way, set.clearLane, out string ends) < set.clearLane - 0.01f)
                {
                    if (first == "") first = ends;
                    continue;
                }
                if (NavMesh.SamplePosition(from + way * 0.6f, out var start, 0.4f, charge.Walk) && Reaches(start.position, from.y, charge.Walk)) clear++;
                else if (first == "") first = "no way for a spider";
            }
            return clear >= 2 ? null : $"boxed in by {first}";
        }

        // ------------------------------------------------------------------------------------------------ asleep

        private void WatchMembers()
        {
            int alive = 0;
            foreach (var m in members)
            {
                // (Its health is only known a moment after it's made. Before that it's no less alive.)
                if (m.spider != null && (m.spider.IsDead || Time.time - m.outAt > 0.5f && m.spider.HealthNow <= 0f)) m.spider = null;
                if (m.spider != null) alive++;
                if (m.part != Part.Armed) continue;
                if (m.barrel == null || !m.barrel.activeInHierarchy) { m.part = Part.Off; m.why = "gone"; continue; }
                var p = (Prop)m.prop;
                if (p.hits.IsDead) { BrokenAsleep(m); continue; }
                bool held = p.grab.isSelected;
                if (held) m.charge.EndPeek();
                // (Pushed aside by a bug or a burst, it may still run from where it stands then. Whether it can is asked before it wakes.)
                if (m.moved || !held) continue;
                m.moved = true;
                m.why = "a hand has it";
                Say($"{m.id}: {m.why}, so it never runs by itself (its spider is still in it).");
                Alarm("one was picked up");
            }
            MostOut = Mathf.Max(MostOut, alive);
        }

        private int Out()
        {
            int alive = 0;
            foreach (var m in members) if (m.spider != null) alive++;
            return alive;
        }

        // Asleep: does the Knight look at them, from the right distance, for a moment? In the fight nobody has to.
        private void Listen(Phase phase)
        {
            if (Left() == 0) { Finish(); return; }
            if (phase == Phase.Fight)
            {
                if (Time.time - fightAt >= set.waitSeconds) Alarm("the fight started");
                return;
            }
            if (Time.time < readyAt) return;
            lookedFor = Looks() ? lookedFor + Tick : 0f;
            // (No knock for nothing: one of them has to be able to run from here.)
            if (lookedFor >= packs.lookSeconds && Next(out _) != null) Alarm("the player looked");
        }

        private bool Looks()
        {
            var eyes = player.Camera.transform;
            foreach (var m in members)
            {
                if (m.part != Part.Armed) continue;
                Vector3 to = Flat(m.barrel.transform.position - eyes.position, false);
                if (to.magnitude < packs.wakeDistance.x || to.magnitude > packs.wakeDistance.y) continue;
                if (Vector3.Angle(Flat(eyes.forward), to) <= packs.wakeAngle && Sees(eyes.position, m.barrel.transform)) return true;
            }
            return false;
        }

        // They're awake, all of them: only once a room.
        private void Alarm(string by)
        {
            if (Now != Step.Quiet) return;
            leader = Next(out _) ?? members.Find(m => m.part == Part.Armed && !m.moved);
            hintAt = Time.time;
            knockedAgain = hinted = false;
            quietTell = false;
            waitsFrom = Time.time;
            nextAt = 0f;
            if (leader == null) { Go(Step.Awake, by); return; }
            Go(Step.Hint, $"{by}: {leader.id} knocks");
            Knock(leader, 1f);
        }

        private void Knock(Member m, float pitch) => Game.Bonus.TrialSound.Play(set.knock, m.barrel.transform.position + Vector3.up * 0.3f, set.knockVolume, pitch);

        // Two knocks from two barrels, then legs on the first while the second only peeks out.
        private void Hint()
        {
            var second = members.Find(m => m != leader && m.part == Part.Armed && !m.moved);
            if (!knockedAgain && Time.time - hintAt >= KnockApart)
            {
                knockedAgain = true;
                if (second != null) Knock(second, 0.88f);
                else if (leader.part == Part.Armed) Knock(leader, 1f);
            }
            if (hinted || Time.time - hintAt < KnocksToLegs) return;
            hinted = true;
            quietTell = true;
            if (second != null) second.charge.Peek(PeekSeconds);
            Go(Step.Awake, second != null ? $"{second.id} answers" : "nobody answers");
            waitsFrom = Time.time;
        }

        // ------------------------------------------------------------------------------------------------ one after another

        private void Run(Phase phase)
        {
            if (running != null)
            {
                waitsFrom = Time.time;
                return;
            }
            if (Left() == 0) { Finish(); return; }
            if (Time.time < nextAt || Out() >= packs.mostOut) { waitsFrom = Mathf.Max(waitsFrom, Time.time); return; }
            var next = Next(out string no);
            if (next == null)
            {
                Why = no;
                if (Time.time - waitsFrom <= (phase == Phase.Fight && Revealed == 0 ? set.windowSeconds : packs.patience)) return;
                if (phase == Phase.Fight) { Rest("no fair moment: " + no); return; }
                // Asleep again until the fight: their one more chance.
                readyAt = float.MaxValue;
                Go(Step.Quiet, "no fair moment, so not before the fight: " + no);
                return;
            }
            FloorUnder(next.barrel.transform.position, next.barrel.transform, out float floor);
            next.charge.EndPeek();
            // (Its two knocks were the pack's, just now.)
            bool knocks = !(quietTell && Time.time - hintAt < KnocksToLegs + 1f);
            quietTell = false;
            if (!next.charge.Wake(floor, knocks)) return;
            running = next;
            next.part = Part.Running;
            next.charge.Broke += OnPackBroke;
            reveals++;
            Revealed++;
            Say($"{next.id} wakes, {Flat(next.barrel.transform.position - player.Camera.transform.position, false).magnitude:F1} m away ({phase}).");
        }

        // The first that could run now, in the corner's order.
        private Member Next(out string no)
        {
            no = "";
            foreach (var m in members)
            {
                if (m.part != Part.Armed || m.moved) continue;
                string its = m.charge.InHandOrBroken ? "in a hand" : Standing((Prop)m.prop) ?? Unfair((Prop)m.prop, m.charge);
                if (its == null) return m;
                no += $"[{m.id} {its}] ";
            }
            return null;
        }

        // Those that could still run.
        private int Left()
        {
            int left = 0;
            foreach (var m in members) if (m.part == Part.Running || m.part == Part.Armed && !m.moved) left++;
            return left;
        }

        // The one that woke: the warning folds away (Again: it may wake later), a rush trips and nothing comes out.
        private void StopRunning(bool again)
        {
            if (running == null) return;
            var m = running;
            if (m.charge == null) { running = null; return; }
            if (m.charge.Now == SpiderBarrelCharge.Phase.Rush) { m.charge.Trip(); return; }
            if (m.charge.Now != SpiderBarrelCharge.Phase.Tell) return;
            m.charge.Broke -= OnPackBroke;
            m.charge.CallOff(false);
            m.charge = null;
            running = null;
            Say($"{m.id} folds away again ({stages.ActiveStateName}).");
            if (again) StartCoroutine(ArmAgain(m, ticket));
            else (m.part, m.why) = (Part.Off, "called off");
        }

        private System.Collections.IEnumerator ArmAgain(Member m, int mine)
        {
            m.part = Part.Off;
            m.why = "folding";
            yield return new WaitForSeconds(0.4f);
            if (mine != ticket || m.barrel == null || ((Prop)m.prop).hits.IsDead) yield break;
            m.charge = SpiderBarrelCharge.PutOn(m.barrel, set, player);
            if (m.charge == null) yield break;
            m.part = Part.Armed;
            m.why = "";
        }

        // Nothing more comes out of any of them: barrels again, in a hand or not.
        private void Rest(string why)
        {
            foreach (var m in members) if (m.part == Part.Armed) Off(m, why);
            Go(Out() > 0 ? Step.Out : Step.Over, $"{why}; {Tally}");
        }

        private void Finish()
        {
            foreach (var m in members) if (m.part == Part.Armed && !m.moved) Off(m, "left over");
            if (members.Exists(m => m.part == Part.Armed)) return;
            Go(Out() > 0 ? Step.Out : Step.Over, "all of them are done; " + Tally);
        }

        private string Tally => $"rolled {Rolled}, armed {Armed}, woke {Revealed}, at most {MostOut} out";

        private void Off(Member m, string why)
        {
            if (m.charge != null)
            {
                m.charge.Broke -= OnPackBroke;
                m.charge.CallOff(true);
                m.charge = null;
            }
            m.part = Part.Off;
            m.why = why;
        }

        // ------------------------------------------------------------------------------------------------ one breaks

        private Member Of(EnemyHitDamage hits)
        {
            foreach (var m in members) if (m.barrel != null && hits != null && hits.gameObject == m.barrel) return m;
            return null;
        }

        private void OnBarrelHit(EnemyHitDamage hits, HitResult hit)
        {
            if (Now == Step.Quiet && !hits.IsDead && Of(hits) is { part: Part.Armed } && Where != Phase.Between) Alarm("one was hit");
        }

        private void OnBarrelDied(EnemyHitDamage hits)
        {
            if (Of(hits) is { part: Part.Armed } m) BrokenAsleep(m);
        }

        // Smashed, or thrown and broken, before it ran: its spider falls out there.
        private void BrokenAsleep(Member m)
        {
            if (m.part != Part.Armed) return;
            m.part = Part.Broken;
            var charge = m.charge;
            charge.EndPeek();
            Vector3 middle = m.barrel.transform.position, away = Flat(middle - player.Camera.transform.position);
            if (away.sqrMagnitude < 0.01f) away = Vector3.forward;
            string look = charge.Look;
            if (!FloorBelow(middle + Vector3.up * 0.3f, m.barrel.transform, out float floor)) m.why = "no floor under it";
            else if (!LandingRound(middle, floor, away, charge, out Vector3 at)) m.why = "no safe place for its spider";
            else LetOut(m, at, look, Vector3.Cross(Vector3.up, away));
            Say($"{m.id} was broken before it ran{(m.why != "" ? ": " + m.why : "")}.");
            Alarm("one was broken");
        }

        private static bool FloorBelow(Vector3 from, Transform but, out float height)
        {
            height = float.MinValue;
            int count = Physics.RaycastNonAlloc(from, Vector3.down, seen, 4f, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (seen[i].normal.y > 0.6f && seen[i].rigidbody == null && !seen[i].collider.transform.IsChildOf(but) && seen[i].point.y > height) height = seen[i].point.y;
            return height > float.MinValue;
        }

        // Where it stood, else round it: the far side from the player first.
        private bool LandingRound(Vector3 middle, float floor, Vector3 away, SpiderBarrelCharge barrel, out Vector3 at)
        {
            middle.y = floor;
            if (Good(middle, barrel.transform, middle, floor, barrel.Walk, out at)) return true;
            foreach (float off in new[] { 0.35f, 0.7f })
                for (int i = 0; i < 8; i++)
                {
                    float turn = (i + 1) / 2 * 45f * (i % 2 == 0 ? 1f : -1f);
                    if (Good(middle + Quaternion.Euler(0f, turn, 0f) * away * off, barrel.transform, middle, floor, barrel.Walk, out at)) return true;
                }
            return false;
        }

        // It ran and broke.
        private void OnPackBroke(SpiderBarrelCharge barrel)
        {
            barrel.Broke -= OnPackBroke;
            var m = members.Find(x => x.charge == barrel);
            if (m == null || m.part != Part.Running) return;
            m.part = Part.Broken;
            if (running == m) running = null;
            nextAt = Time.time + packs.nextTell;
            Say($"{m.id} broke on {barrel.BrokeOn} ({barrel.BrokeBy}) after {barrel.Travelled:F2} m{(barrel.HurtPlayer ? ", the player is hurt" : "")}.");
            if (barrel.BrokeBy == SpiderBarrelCharge.Cause.WaveOver) { m.why = "called off as it ran"; return; }
            if (!Landing(barrel, out Vector3 at))
            {
                m.why = "no safe place for its spider";
                Debug.LogError($"[Spider Barrel] {room}: no safe place for its spider ({barrel.BrokeBy} on {barrel.BrokeOn}, at {barrel.transform.position:F2}), so none came out.");
                return;
            }
            LetOut(m, at, barrel.Look, Vector3.Cross(Vector3.up, barrel.Heading));
        }

        // The one way a spider comes out, once for each barrel and never more than the most at once.
        private void LetOut(Member m, Vector3 at, string look, Vector3 side)
        {
            if (m.spider != null) return;
            WatchMembers();
            if (Out() >= packs.mostOut) { m.why = $"{packs.mostOut} spiders are out already"; return; }
            Vector3 to = Flat(player.Camera.transform.position - at, false);
            m.spider = SpiderBrain.MakeBarrelSpider(set.spider, look, at, to.sqrMagnitude > 0.001f ? Quaternion.LookRotation(to) : Quaternion.identity, Stuff, set.dizzySeconds, set.approachSeconds);
            if (m.spider == null) { m.why = "no spider brain"; return; }
            SpiderAt = m.outAt = Time.time;
            MostOut = Mathf.Max(MostOut, Out());
            Say($"{m.id}'s spider sits at {at:F2}.");
            StartCoroutine(PiecesAway(at, side));
        }

        // ------------------------------------------------------------------------------------------------ the room is over

        private void LeavePack()
        {
            EnemyHitDamage.Died -= OnBarrelDied;
            EnemyHitDamage.AnyHit -= OnBarrelHit;
            PutPointsBack();
            if (members.Count > 0) Say($"{room} left: {Tally}, {Out()} spiders taken away.");
            foreach (var m in members)
            {
                if (m.charge != null)
                {
                    m.charge.Broke -= OnPackBroke;
                    m.charge.CallOff(true);
                }
                TakeAway(m.spider);
            }
            members.Clear();
            waiting.Clear();
            gone.Clear();
            places.Clear();
            running = leader = null;
            filler = null;
            packed = false;
        }

        // The barrels it brought itself (never the room's own).
        private void ClearExtras()
        {
            foreach (var go in extras) if (go != null) Destroy(go);
            extras.Clear();
        }

#if UNITY_EDITOR
        private void DrawPack()
        {
            foreach (var (at, no) in places)
            {
                if (!ShowCorners && no == null) continue;
                Gizmos.color = no == null ? Color.green : Color.red;
                Gizmos.DrawWireCube(at + Vector3.up * 0.4f, new Vector3(FootRoom * 2f, 0.6f, FootRoom * 2f));
                if (no != null) UnityEditor.Handles.Label(at + Vector3.up * 0.9f, no);
            }
            foreach (var m in members)
            {
                if (m.spider != null)
                {
                    Gizmos.color = Color.magenta;
                    Gizmos.DrawWireSphere(m.spider.transform.position, SpiderRadius);
                }
                if (m.barrel == null) continue;
                Gizmos.color = m.part == Part.Running ? Color.red : m.part != Part.Armed ? Color.gray : m.moved ? Color.blue : Color.yellow;
                Vector3 top = m.barrel.transform.position + Vector3.up * 0.7f;
                Gizmos.DrawWireSphere(top, 0.14f);
                if (m.part == Part.Armed && !m.moved && player != null && player.Camera != null)
                    Gizmos.DrawLine(top, top + Flat(player.Camera.transform.position - top) * set.clearLane);
                UnityEditor.Handles.Label(top + Vector3.up * 0.2f, $"{m.id} {m.part} {m.why}");
            }
        }
#endif
    }
}
