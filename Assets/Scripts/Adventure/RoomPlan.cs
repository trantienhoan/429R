using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Game.Adventure
{
    /// <summary>
    /// Which variant each room of a run gets (docs/429-Adventure-and-Gates.md P2). Worked out from the run's own seed number and
    /// what it committed to so far, never from the fights' luck, so the same run always offers the same: after a quit too.
    /// The rules, on what a pick may be:
    /// - no two heavy rooms (Tired 3) in a row, and never both barrel encounters in one run;
    /// - at least one light room (Tired 1) a run: with none by the Playroom, the Playroom is light;
    /// - what the last runs had comes up less;
    /// - a slot's first run: the Storage and the Playroom are the ones everybody knows (First Run As It Was).
    /// The Bedroom's and the Living Room's are picked by the player: two hats, at least one of them a new encounter. Since
    /// 2026-12-28 (Hunt And War's Picks): one a challenge, the other always hide and seek; a room's challenge never comes twice
    /// in a row.
    /// If the rules leave nothing, the room as it always was (its Fallback) is there: that one is always possible.
    /// </summary>
    public static class RoomPlan
    {
        public const string Storage = "storage", Bedroom = "bedroom", Living = "living", Playroom = "playroom";
        public static readonly string[] Rooms = { Storage, Bedroom, Living, Playroom };

        /// <summary>A run as the picks see it (a real one: Live; the simulation makes its own).</summary>
        public class Run
        {
            public int seed;
            public bool first;
            // After a win (Green Challenge): its level, and its first run (that one's Storage is Under The Crates).
            public int challenge;
            public bool back;
            public Dictionary<string, string> done = new();
            public List<string> recent = new();

            public string In(string room) => done.TryGetValue(room, out var id) ? id : null;
        }

        /// <summary>This run, from Adventure Run.</summary>
        public static Run Live()
        {
            var run = new Run { seed = AdventureRun.Seed, first = AdventureRun.FirstRun, challenge = GreenChallenge.Now, back = GreenChallenge.FirstReturn };
            foreach (string room in Rooms)
            {
                string id = AdventureRun.VariantOf(room);
                if (id != null) run.done[room] = id;
            }
            foreach (string s in AdventureRun.Recent)
            {
                int at = s.IndexOf('=');
                run.recent.Add(at >= 0 ? s.Substring(at + 1) : s);
            }
            return run;
        }

        private static AdventureSettings.Rooms Set => AdventureSettings.I.rooms;

        /// <summary>The Storage's or the Playroom's variant.</summary>
        public static string Pick(Run run, string room)
        {
            var from = Allowed(run, room);
            if (run.back && room == Storage && from.Exists(v => v.kind == AdventureSettings.EncounterKind.Uncover))
                return from.Find(v => v.kind == AdventureSettings.EncounterKind.Uncover).id;
            if (run.first && Set.firstRunAsItWas && from.Exists(v => v.fallback)) return Fallback(room);
            if (HuntSettings.PicksOn) NotAgain(run, room, from);
            return from.Count == 0 ? Fallback(room) : Choose(run, room, from, 0);
        }

        // What this room had the last time doesn't come again, as long as there's another (the Storage and the Playroom as they
        // always were may: Any is for the hide and seek hats).
        private static void NotAgain(Run run, string room, List<AdventureSettings.Variant> from, bool any = false)
        {
            if (from.Count < 2) return;
            string last = run.recent.Find(id => id.StartsWith(room + "."));
            var v = last != null ? from.Find(x => x.id == last) : null;
            if (v != null && (any || v.kind != AdventureSettings.EncounterKind.None)) from.Remove(v);
        }

        /// <summary>The two hats' variants (different ones; the first is a new encounter when one may come).</summary>
        public static string[] Offer(Run run, string room)
        {
            var from = Allowed(run, room);
            bool picks = HuntSettings.PicksOn;
            var fresh = from.FindAll(v => v.newOne && !(picks && HuntSettings.IsHide(v)));
            if (picks) NotAgain(run, room, fresh);
            string a = fresh.Count > 0 ? Choose(run, room, fresh, 1) : from.Count > 0 ? Choose(run, room, from, 1) : Fallback(room);
            var rest = from.FindAll(v => v.id != a);
            // (The other one a different amount of work, if there is one: a choice, not two of the same.)
            var other = rest.FindAll(v => v.tired != Set.Find(a)?.tired);
            // (A heavy one that's the only different one: every other time, not in every run.)
            var easier = rest.FindAll(v => v.tired < 3);
            if (other.TrueForAll(v => v.tired >= 3) && easier.Count > 0 && Roll(run.seed, room + ".heavy") < 0.5f) rest = easier;
            else if (other.Count > 0) rest = other;
            // (The other hat is always hide and seek: the furniture is there to look behind.)
            var hides = picks ? from.FindAll(v => v.id != a && HuntSettings.IsHide(v)) : null;
            if (hides != null && hides.Count > 0)
            {
                NotAgain(run, room, hides, true);
                rest = hides;
            }
            string b = rest.Count > 0 ? Choose(run, room, rest, 2) : Fallback(room);
            // (Only one may come: another all the same, two hats are two rooms. Never barrels, and a heavy one last.)
            if (b == a)
                foreach (var v in Set.list)
                    if (v.room == room && v.Plays && v.id != a && !v.barrels && (b == a || v.tired < Set.Find(b).tired)) b = v.id;
            // Which hat is which: also the seed's.
            return Roll(run.seed, room + ".side") < 0.5f ? new[] { a, b } : new[] { b, a };
        }

        /// <summary>The variants a room may have in this run.</summary>
        public static List<AdventureSettings.Variant> Allowed(Run run, string room)
        {
            var list = new List<AdventureSettings.Variant>();
            int at = Array.IndexOf(Rooms, room);
            var before = at > 0 ? Set.Find(run.In(Rooms[at - 1])) : null;
            bool barrels = false, light = false;
            for (int i = 0; i < at; i++)
            {
                var v = Set.Find(run.In(Rooms[i]));
                barrels |= v != null && v.barrels;
                light |= v != null && v.tired <= 1;
            }
            bool last = at == Rooms.Length - 1;
            foreach (var v in Set.list)
            {
                if (v.room != room || !v.Plays) continue;
                if (v.tired >= 3 && before != null && before.tired >= 3) continue;
                if (v.barrels && barrels) continue;
                if (last && !light && v.tired > 1) continue;
                list.Add(v);
            }
            return list;
        }

        public static string Fallback(string room)
        {
            foreach (var v in Set.list) if (v.room == room && v.fallback) return v.id;
            return room + ".classic";
        }

        // One of them: the ones the last runs had weigh less.
        private static string Choose(Run run, string room, List<AdventureSettings.Variant> from, int turn)
        {
            float all = 0f;
            var weights = new float[from.Count];
            for (int i = 0; i < from.Count; i++)
            {
                int ago = run.recent.IndexOf(from[i].id);
                weights[i] = Mathf.Max(0.01f, from[i].weight) * (ago < 0 ? 1f : ago < Rooms.Length ? Set.lastRunShare : Set.olderRunShare) *
                             (run.challenge > 0 && ProtectSettings.Is(from[i].kind) ? ProtectSettings.I.defenceWeight : 1f);
                all += weights[i];
            }
            float at = Roll(run.seed, room + "." + turn) * all;
            for (int i = 0; i < from.Count; i++)
            {
                at -= weights[i];
                if (at < 0f) return from[i].id;
            }
            return from[from.Count - 1].id;
        }

        /// <summary>0 to 1 out of the run's seed and a word: the same every time (FNV-1a, then mixed).</summary>
        public static float Roll(int seed, string word)
        {
            unchecked
            {
                uint h = 2166136261u ^ (uint)seed;
                h *= 16777619u;
                foreach (char c in word) h = (h ^ c) * 16777619u;
                h ^= h >> 16; h *= 2246822507u; h ^= h >> 13; h *= 3266489909u; h ^= h >> 16;
                return (h & 0xFFFFFF) / (float)0x1000000;
            }
        }

        /// <summary>
        /// Plays the picks of this many runs one after another, no rooms (a player who takes either hat; every pick asked for
        /// twice, as after a quit): what breaks a rule, and how often each comes.
        /// </summary>
        public static string Simulate(int runs, int from = 1, int challenge = 0, bool newSlot = true)
        {
            var report = new StringBuilder();
            var count = new Dictionary<string, int>();
            var combos = new Dictionary<string, int>();
            var recent = new List<string>();
            int bad = 0, changed = 0, sameAsLast = 0, noNew = 0, noHide = 0, again_ = 0;
            var guards = new int[Rooms.Length + 1];
            string last = "";
            for (int n = 0; n < runs; n++)
            {
                var run = new Run { seed = from + n * 7919, first = newSlot && n == 0, recent = new List<string>(recent), challenge = challenge, back = challenge == 1 && n == 0 };
                var told = new List<string>();
                foreach (string room in Rooms)
                {
                    string id;
                    if (room == Bedroom || room == Living)
                    {
                        var two = Offer(run, room);
                        var again = Offer(Copy(run), room);
                        if (two[0] != again[0] || two[1] != again[1]) changed++;
                        if (two[0] == two[1]) { bad++; report.AppendLine($"seed {run.seed}: {room} offers {two[0]} twice"); }
                        if (Set.Find(two[0])?.newOne != true && Set.Find(two[1])?.newOne != true) noNew++;
                        if (!HuntSettings.IsHide(Set.Find(two[0])) && !HuntSettings.IsHide(Set.Find(two[1]))) noHide++;
                        id = two[(n >> (room == Bedroom ? 0 : 1)) & 1];
                    }
                    else
                    {
                        id = Pick(run, room);
                        if (Pick(Copy(run), room) != id) changed++;
                    }
                    if (Set.Find(id) == null || Set.Find(id).room != room) { bad++; report.AppendLine($"seed {run.seed}: {room} has '{id}'"); }
                    if (Set.Find(id) is { } picked && picked.kind != AdventureSettings.EncounterKind.None && recent.Find(r => r.StartsWith(room + ".")) == id)
                    {
                        again_++;
                        report.AppendLine($"seed {run.seed}: {id} again (after {string.Join(" > ", told)})");
                    }
                    run.done[room] = id;
                    told.Add(id);
                    count.TryGetValue(id, out int c);
                    count[id] = c + 1;
                }
                int heavyRow = 0, barrels = 0, light = 0;
                AdventureSettings.Variant was = null;
                foreach (string id in told)
                {
                    var v = Set.Find(id);
                    if (v == null) continue;
                    if (v.tired >= 3 && was != null && was.tired >= 3) heavyRow++;
                    if (v.barrels) barrels++;
                    if (v.tired <= 1) light++;
                    was = v;
                }
                guards[told.FindAll(id => Set.Find(id) != null && ProtectSettings.Is(Set.Find(id).kind)).Count]++;
                string combo = string.Join(" > ", told);
                if (heavyRow > 0 || barrels > 1 || light == 0)
                {
                    bad++;
                    report.AppendLine($"seed {run.seed}: {combo} (heavy in a row {heavyRow}, barrels {barrels}, light {light})");
                }
                if (combo == last) { sameAsLast++; report.AppendLine($"seed {run.seed}: the same as the run before: {combo}"); }
                last = combo;
                combos.TryGetValue(combo, out int m);
                combos[combo] = m + 1;
                for (int i = 0; i < told.Count; i++) recent.Insert(0, told[i]);
                if (recent.Count > 12) recent.RemoveRange(12, recent.Count - 12);
            }
            report.Insert(0, $"{runs} runs: {bad} against the rules, {changed} different after a reload, {sameAsLast} the same as the run before, " +
                             $"{combos.Count} different combinations, {noNew} offers with no new encounter, {noHide} with no hide and seek, {again_} rooms with the same encounter as the time before\n");
            report.AppendLine($"  runs with 0, 1, 2, 3, 4 protection rooms: {string.Join(", ", guards)}");
            foreach (var pair in count) report.AppendLine($"  {pair.Key}: {pair.Value}");
            return report.ToString();
        }

        private static Run Copy(Run run) => new()
        {
            seed = run.seed, first = run.first, challenge = run.challenge, back = run.back, done = new Dictionary<string, string>(run.done), recent = new List<string>(run.recent),
        };
    }
}
