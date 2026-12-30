using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using Doing = Game.Tower.TowerSim.Doing;
using Phase = Game.Tower.TowerSim.Phase;
using Slime = Game.Tower.TowerSim.Slime;
using What = Game.Tower.TowerSim.What;

namespace Game.Tower.Editor
{
    /// <summary>
    /// The Last Tower's rules, tried out by themselves: no scene, no Play mode, no save. Tools > 429 Game > Last Tower > Test The
    /// Rules. The same numbers every time.
    /// </summary>
    public static class TowerTests
    {
        private static readonly StringBuilder log = new();
        private static int good, bad;
        private static TowerRules rules;
        private static TowerSkillRules skillRules;

        public static string Run(string only = "", TowerRules with = null, TowerSkillRules withSkills = null)
        {
            log.Clear();
            good = bad = 0;
            rules = with ?? new TowerRules();
            skillRules = withSkills ?? new TowerSkillRules();
            foreach (var (name, test) in new (string, Action)[]
            {
                ("merge", Merge), ("splash", Splash), ("cap", Cap), ("support", Supports), ("kinds", Kinds), ("fall", Fall), ("foot", Foot),
                ("waves", Waves), ("xp", Xp), ("cards", Cards), ("once", Once), ("evolve", Evolve), ("power", Power), ("long", Long), ("around", Around),
            })
            {
                if (only.Length > 0 && !only.Contains(name)) continue;
                log.AppendLine("-- " + name);
                try { test(); }
                catch (Exception e) { Check(name + ": no exception", false, e.ToString()); }
            }
            return $"[Last Tower] Rules: {good} good, {bad} bad.\n{log}";
        }

        private static void Check(string what, bool ok, object more = null)
        {
            if (ok) good++;
            else bad++;
            log.AppendLine($"{(ok ? "ok  " : "BAD ")} {what}{(more != null ? " | " + more : "")}");
        }

        private static void Note(string text) => log.AppendLine("     " + text);

        // ------------------------------------------------------------------------------------------------ helpers

        private static TowerSim Sim(int most = 24, int seed = 1) => new(rules, most, seed);

        // Thinks on; what's wrong at any moment stops it.
        private static readonly List<TowerSim.Event> seen = new();

        private static string Go(TowerSim sim, float seconds, Action each = null, Func<bool> until = null)
        {
            seen.Clear();
            for (float t = 0f; t < seconds; t += TowerSim.Step)
            {
                sim.Advance(TowerSim.Step);
                seen.AddRange(sim.Events);
                string wrong = sim.Wrong();
                if (wrong != null) return $"at {sim.Time:0.00}: {wrong}";
                each?.Invoke();
                if (until != null && until()) break;
            }
            return null;
        }

        private static int Saw(What what)
        {
            int n = 0;
            foreach (var e in seen) if (e.what == what) n++;
            return n;
        }

        // Five hoppers near each other, well back, with these healths.
        private static Slime[] Five(TowerSim sim, params float[] hp)
        {
            var all = new Slime[hp.Length];
            for (int i = 0; i < hp.Length; i++) all[i] = sim.Put(TowerKind.Hopper, 1, new Vector3((i - 2) * 0.62f, 0f, 9f + i % 2 * 0.5f), hp[i]);
            foreach (var s in all) s.post = 1;
            return all;
        }

        private static bool Strike(TowerSim sim, Slime s, float damage, int attack = 0, bool weak = false, bool low = false) =>
            sim.Strike(new TowerSim.Touch { slime = s, bomb = -1, at = sim.Middle(s) + Vector3.up * (low ? -0.2f : 0.2f), weak = weak }, attack == 0 ? sim.NewAttack() : attack, damage);

        private static Slime Stack(TowerSim sim)
        {
            foreach (var s in sim.Slimes) if (s.live && s.kind == TowerKind.Stack) return s;
            return null;
        }

        // ------------------------------------------------------------------------------------------------ merges

        private static void Merge()
        {
            var sim = Sim();
            var five = Five(sim, 20f, 14f, 9f, 6f, 1f);
            sim.Gather(five);
            string wrong = Go(sim, 0.4f);
            Check("still five while they huddle", sim.Out == 5 && sim.Merges == 0 && wrong == null, wrong ?? $"{sim.Out} out");
            wrong = Go(sim, 0.4f);
            var stack = Stack(sim);
            Check("20 14 9 6 1 make one stack of 50", stack != null && stack.hp == 50f && stack.count == 5 && sim.Out == 1, stack != null ? $"{stack.hp} HP of {stack.count}, {sim.Out} out" : "none");
            Check("a merge is no kill, no points, no XP", sim.Kills == 0 && sim.Points == 0 && sim.Xp == 0 && wrong == null, wrong);
            Strike(sim, stack, 30f);
            Check("30 off it: 20 left, nothing paid yet", stack.live && stack.hp == 20f && sim.Kills == 0);
            int attack = sim.NewAttack();
            Strike(sim, stack, 99f, attack);
            Strike(sim, stack, 99f, attack);
            Strike(sim, stack, 99f);
            Check("beaten: its five paid once", !stack.live && sim.Kills == 5 && sim.Points == 50 && sim.Xp == 5 && sim.PaidTwice == 0, $"{sim.Kills} kills, {sim.Points} points, {sim.Xp} XP");

            sim = Sim();
            five = Five(sim, 20f, 14f, 9f, 6f, 1f);
            sim.Gather(five);
            Go(sim, 0.3f);
            Strike(sim, five[2], 9f);
            wrong = Go(sim, 0.5f);
            stack = Stack(sim);
            Check("the 9 falls before: a stack of 41", stack != null && stack.hp == 41f && stack.count == 4 && sim.Kills == 1 && sim.Points == 10, stack != null ? $"{stack.hp} HP of {stack.count}, {sim.Points} points" : wrong);
            if (stack != null) Strike(sim, stack, 99f);
            Check("and in all still five paid", sim.Kills == 5 && sim.Points == 50 && sim.Xp == 5, $"{sim.Kills} kills, {sim.Points} points");

            sim = Sim();
            five = Five(sim, 20f, 14f, 9f, 6f, 1f);
            sim.Gather(five);
            Go(sim, 0.2f);
            for (int i = 1; i < 5; i++) Strike(sim, five[i], 99f);
            wrong = Go(sim, 0.6f);
            Check("one left: no stack, it goes on by itself", Stack(sim) == null && sim.Huddles == 0 && five[0].live && five[0].hp == 20f && five[0].group < 0 && five[0].doing != Doing.Huddle && wrong == null, wrong ?? $"{sim.Huddles} huddles");

            // No room: a ram stands there.
            sim = Sim();
            five = Five(sim, 20f, 20f, 20f, 20f, 20f);
            sim.Gather(five);
            var ram = sim.Put(TowerKind.Ram, 1, new Vector3(0f, 0f, 9.2f));
            ram.until = 99f;
            ram.doing = Doing.Dizzy;
            wrong = Go(sim, 0.8f);
            Check("no room for it: called off, all five as they were", Stack(sim) == null && sim.Huddles == 0 && sim.Out == 6 && five[3].live && five[3].hp == 20f && wrong == null, wrong ?? $"{sim.Out} out");

            // Fire: what's still owed goes along, to its own end.
            sim = Sim();
            five = Five(sim, 20f, 20f, 20f, 20f, 20f);
            sim.Gather(five);
            sim.Burn(five[0].pos, 0.05f, 8f, 2f);
            int lit = 0;
            foreach (var s in five) if (s.Burning) lit++;
            Go(sim, 0.7f);
            stack = Stack(sim);
            float before = stack != null ? stack.hp - TowerSim.Owes(stack) : 0f;
            Go(sim, 2f);
            Check("a burn goes along with its rest, no more", stack != null && lit > 0 && Mathf.Abs(100f - lit * 8f - stack.hp) < 0.01f && Mathf.Abs(before - stack.hp) < 0.01f, stack != null ? $"{lit} lit x 8, {stack.hp:0.000} HP left of 100, {before:0.000} expected" : "no stack");
        }

        private static void Splash()
        {
            // One blast, the same moment as the merge: before it on the five, and again after it on the stack.
            var sim = Sim();
            var five = Five(sim, 20f, 20f, 20f, 20f, 20f);
            sim.Gather(five);
            Go(sim, 0.55f);
            int blast = sim.NewAttack();
            int n = sim.Area(new Vector3(0f, 0.3f, 9.2f), 3f, 5f, 1f, blast);
            Go(sim, 0.15f);
            var stack = Stack(sim);
            float hp = stack != null ? stack.hp : 0f;
            sim.Area(new Vector3(0f, 0.3f, 9.2f), 3f, 5f, 1f, blast);
            Check("a blast in the merge's moment hits each once", n == 5 && stack != null && hp == 75f && stack.hp == 75f, $"{n} hit, {hp} HP, then {stack?.hp}");
            // Only some of them were hit before.
            sim = Sim();
            five = Five(sim, 20f, 20f, 20f, 20f, 20f);
            sim.Gather(five);
            Go(sim, 0.5f);
            blast = sim.NewAttack();
            Strike(sim, five[0], 5f, blast);
            Go(sim, 0.2f);
            stack = Stack(sim);
            Check("an attack that hit one of them doesn't hit the stack again", stack != null && stack.hp == 95f && !Strike(sim, stack, 5f, blast) && stack.hp == 95f && Strike(sim, stack, 5f) && stack.hp == 90f, stack?.hp);
        }

        private static void Cap()
        {
            // Nobody merges when nobody may: the ones that wait just wait.
            var sim = Sim(8);
            sim.StartTest(TowerKind.Ram, 12, 12);
            string wrong = Go(sim, 12f);
            Check("a full field of rams: no merge, the rest waits", sim.Merges == 0 && sim.Out == 8 && sim.Waiting == 4 && wrong == null, wrong ?? $"{sim.Out} out, {sim.Waiting} wait");
            foreach (int most in new[] { 24, 40 })
            {
                // A hundred, and only after a while someone who fights.
                sim = Sim(most, 7);
                for (int i = 0; i < 3; i++) sim.Posts[i].hp = sim.Posts[i].full = 99999f;
                sim.StartTest(TowerKind.Hopper, 100, 5);
                wrong = Go(sim, 100f);
                int merges = sim.Merges, waiting = sim.Waiting, peak = sim.Peak, held = 0;
                float hp = 0f;
                foreach (var s in sim.Slimes)
                {
                    if (!s.live) continue;
                    hp += s.hp;
                    held += s.count;
                }
                Check($"100 with {most} at most, nobody beaten: never more out, all counted, all their health there", wrong == null && peak <= most && held + waiting == 100 && Mathf.Abs(hp - held * 20f) < 0.01f && sim.Kills == 0, wrong ?? $"{peak} at most, {merges} merges, {held} out in {sim.Out} bodies with {hp:0} HP, {waiting} wait");
                var dice = new TowerDice(3);
                float next = 0f;
                wrong = Go(sim, 400f, () =>
                {
                    if (sim.Time < next) return;
                    next = sim.Time + 0.5f;
                    int from = dice.Of(sim.Most);
                    for (int i = 0; i < sim.Most; i++)
                    {
                        var s = sim.Slimes[(from + i) % sim.Most];
                        if (!s.live) continue;
                        Strike(sim, s, 20f);
                        break;
                    }
                }, () => sim.Now == Phase.Break);
                Check($"100 beaten: 100 paid, 1000 points and the wave's own", wrong == null && sim.Kills == 100 && sim.Points == 1000 + rules.waveClear + 3 * rules.standing && sim.Xp == 100 && sim.Now == Phase.Break, wrong ?? $"{sim.Kills} kills, {sim.Points} points, {sim.Xp} XP");
            }
        }

        // ------------------------------------------------------------------------------------------------ supports

        private static void Supports()
        {
            // Two hoppers at one support, nobody stops them.
            var sim = Sim();
            var a = sim.Put(TowerKind.Hopper, 0, new Vector3(-3f, 0f, 5.5f));
            var b = sim.Put(TowerKind.Hopper, 0, new Vector3(-3.6f, 0f, 5.8f));
            a.post = b.post = 0;
            string wrong = Go(sim, 20f, null, () => sim.Posts[0].hp < 100f);
            float first = sim.Time;
            Check("the first hit takes 4", sim.Posts[0].hp == 96f && wrong == null, wrong ?? $"{sim.Posts[0].hp} after {first:0.0} s");
            wrong = Go(sim, 16f);
            Note($"two hoppers take {(96f - sim.Posts[0].hp) / 16f:0.00} HP a second from a support (4 every 1.6 s each is 5.00)");
            Check("two together: about 5 a second", 96f - sim.Posts[0].hp is > 64f and < 84f, 96f - sim.Posts[0].hp);

            // Stopped before the contact.
            sim = Sim();
            a = sim.Put(TowerKind.Hopper, 0, new Vector3(-2.6f, 0f, 4.2f));
            a.post = 0;
            Go(sim, 10f, null, () => a.doing == Doing.Tell);
            Strike(sim, a, 5f);
            Check("hit while it tells: stopped, no damage", a.doing == Doing.Dizzy && sim.Posts[0].hp == 100f, a.doing);
            Go(sim, 10f, null, () => a.doing == Doing.Tell);
            Go(sim, 0.3f);
            Strike(sim, a, 99f);
            wrong = Go(sim, 3f);
            Check("beaten before the contact: no damage", sim.Posts[0].hp == 100f && wrong == null, wrong ?? $"{sim.Posts[0].hp}");

            // A dozen at one: two attack.
            sim = Sim();
            for (int i = 0; i < 12; i++) sim.Put(TowerKind.Hopper, 1, new Vector3(-1.5f + i % 4, 0f, 6f + i / 4 * 0.8f)).post = 1;
            int most = 0;
            wrong = Go(sim, 12f, () =>
            {
                int n = 0;
                foreach (var s in sim.Slimes) if (s.live && s.post == 1 && s.doing is Doing.Tell or Doing.Leap) n++;
                most = Mathf.Max(most, n);
            });
            Check("twelve at one support: two attack at once", most == 2 && wrong == null, wrong ?? $"{most}, the support has {sim.Posts[1].hp}");

            // Cracks, breaks, and the others aren't hurt by it.
            sim = Sim();
            a = sim.Put(TowerKind.Hopper, 0, new Vector3(-2.6f, 0f, 4.2f));
            a.post = 0;
            Go(sim, 1f);
            sim.Break(0);
            Check("one breaks: the others keep all theirs, the tower stands", !sim.Posts[0].Stands && sim.Posts[1].hp == 100f && sim.Posts[2].hp == 100f && sim.Now != Phase.Falling && sim.Standing == 2);
            Check("its slime goes to another", a.post != 0, a.post);
            sim.Break(1);
            sim.Break(1);
            Check("on the last support it still stands", sim.Standing == 1 && sim.Now != Phase.Falling);
        }

        private static void Kinds()
        {
            // The ram: 18, four seconds apart; its face stops it, its back doesn't.
            var sim = Sim();
            var ram = sim.Put(TowerKind.Ram, 0, new Vector3(-4.2f, 0f, 6.5f));
            ram.post = 0;
            var at = new List<float>();
            string wrong = Go(sim, 30f, () => { foreach (var e in sim.Events) if (e.what == What.SupportHurt) at.Add(sim.Time); }, () => at.Count == 3);
            Check("the ram takes 18 a time, 4 s apart or more", at.Count == 3 && sim.Posts[0].hp == 46f && at[1] - at[0] >= 3.95f && at[2] - at[1] >= 3.95f && wrong == null, wrong ?? $"{sim.Posts[0].hp} HP, {at[1] - at[0]:0.0} s and {at[2] - at[1]:0.0} s");
            Check("and it cracked at half", sim.Posts[0].cracked);
            Go(sim, 10f, null, () => ram.doing == Doing.Tell);
            Strike(sim, ram, 10f);
            bool back = ram.doing == Doing.Tell;
            Strike(sim, ram, 10f, 0, true);
            Check("a hit on its back doesn't stop it, its face does", back && ram.doing == Doing.Dizzy, ram.doing);

            // The king: 30, its crown stops it.
            sim = Sim();
            var king = sim.Put(TowerKind.King, 1, new Vector3(0f, 0f, 8f));
            king.post = 1;
            Go(sim, 20f, null, () => king.doing == Doing.Tell);
            float told = sim.Time;
            Go(sim, 6f, null, () => sim.Posts[1].hp < 100f);
            Check("the king tells for 2 s, then takes 30", sim.Posts[1].hp == 70f && sim.Time - told >= 2f, $"{sim.Posts[1].hp} HP after {sim.Time - told:0.00} s");
            float slam = sim.Time;
            Go(sim, 20f, null, () => king.doing == Doing.Tell);
            Check("then rests about 6 s", sim.Time - slam is > 4.8f and < 8f, $"{sim.Time - slam:0.0} s");
            var eye = new Vector3(0f, rules.High + 1.6f, 0f);
            var crown = sim.CrownOf(king);
            var touch = sim.Line(eye, eye + (crown - eye) * 1.3f, 0.02f);
            bool stopped = sim.Strike(touch, sim.NewAttack(), 20f) && king.doing == Doing.Dizzy;
            wrong = Go(sim, 3f);
            Check("an arrow at its crown stops the slam", touch.weak && stopped && sim.Posts[1].hp == 70f && king.hp == 100f, $"weak {touch.weak}, {sim.Posts[1].hp} HP");

            // The flyer: a bomb of 8, three seconds apart, and it can be shot.
            sim = Sim();
            var flyer = sim.Put(TowerKind.Flyer, 2, new Vector3(5f, 2f, 9f));
            flyer.post = 2;
            at.Clear();
            wrong = Go(sim, 30f, () => { foreach (var e in sim.Events) if (e.what == What.SupportHurt) at.Add(sim.Time); }, () => at.Count == 2);
            Check("the flyer's bomb takes 8, 3 s apart or more", at.Count == 2 && sim.Posts[2].hp == 84f && at[1] - at[0] >= 2.95f, wrong ?? $"{sim.Posts[2].hp} HP, {(at.Count > 1 ? at[1] - at[0] : 0f):0.0} s");
            Go(sim, 10f, null, () => sim.Bombs[0].live);
            Go(sim, 0.3f);
            var bomb = sim.BombAt(sim.Bombs[0]);
            touch = sim.Line(eye, eye + (bomb - eye) * 1.05f, 0.02f);
            bool shot = touch.bomb >= 0 && sim.Strike(touch, sim.NewAttack(), 20f);
            Go(sim, 1f);
            Check("its bomb can be shot out of the air", shot && sim.Posts[2].hp == 84f && sim.Kills == 0, touch.bomb);

            // The present.
            sim = Sim();
            var gift = sim.Put(TowerKind.Gift, 1, new Vector3(0f, 0f, 9f));
            Strike(sim, gift, 20f);
            Check("a hit on the present takes the present, and it's dizzy for 1 s", gift.live && gift.hp == 20f && !gift.shell && gift.doing == Doing.Dizzy && Mathf.Abs(gift.until - sim.Time - 1f) < 0.01f);
            Strike(sim, gift, 20f);
            Check("then it's beaten and paid as one", !gift.live && sim.Kills == 1 && sim.Points == 10 && sim.Xp == 1);
            gift = sim.Put(TowerKind.Gift, 1, new Vector3(0f, 0f, 9f));
            Strike(sim, gift, 20f, 0, false, true);
            Check("a low hit goes under the present", !gift.live && sim.Kills == 2);

            // The stack's own attack.
            sim = Sim();
            var five = Five(sim, 20f, 20f, 20f, 20f, 20f);
            sim.Gather(five);
            Go(sim, 40f, null, () => sim.Posts[1].hp < 100f);
            Check("a stack hits for two hoppers, not five", sim.Posts[1].hp == 92f, sim.Posts[1].hp);
        }

        // ------------------------------------------------------------------------------------------------ the fall and the fight on foot

        private static void Fall()
        {
            var sim = Sim(24, 5);
            sim.StartWave(4);
            string wrong = Go(sim, 14f);
            var back = new List<Slime>();
            foreach (var s in sim.Slimes) if (s.live && s.kind == TowerKind.Hopper && s.doing == Doing.Free && back.Count < 3) back.Add(s);
            if (back.Count >= 2) sim.Gather(back.ToArray());
            var hurt = back[0];
            Strike(sim, hurt, 7f);
            int fell = 0, huddles = sim.Huddles, waiting = sim.Waiting, foes = sim.Foes, kills = sim.Kills;
            float hp = 0f;
            foreach (var s in sim.Slimes) if (s.live) hp += s.hp;
            sim.Break(0);
            sim.Break(1);
            sim.Break(2);
            sim.Break(2);
            foreach (var e in sim.Events) if (e.what == What.Fell) fell++;
            Check("the last support: it falls, once", fell == 1 && sim.Now == Phase.Falling && huddles == 1 && sim.Huddles == 0, $"{fell} falls, {huddles} huddle before, {sim.Huddles} after");
            float at = sim.Time;
            wrong ??= Go(sim, 1.2f);
            float hpNow = 0f;
            foreach (var s in sim.Slimes) if (s.live) hpNow += s.hp;
            Check("everyone is still there with what they had, nobody new", sim.Foes == foes && sim.Waiting == waiting && hpNow == hp && sim.Kills == kills && Stack(sim) == null, $"{sim.Foes} out, {sim.Waiting} wait, {hpNow} HP");
            sim.Land(Vector3.zero, Vector3.forward);
            float near = 99f;
            foreach (var s in sim.Slimes) if (s.live && s.kind != TowerKind.Flyer) near = Mathf.Min(near, TowerSim.Flat(s.pos).magnitude);
            Check("nobody within 3 m when the Knight lands", near >= 3f, $"{near:0.0} m");
            float landed = sim.Time;
            wrong ??= Go(sim, 6f, null, () => Saw(What.Tell) > 0);
            Check($"the first tell comes {rules.orient:0.0} s later at least", sim.Time - landed >= rules.orient && Saw(What.Tell) > 0, $"{sim.Time - landed:0.0} s");
            wrong ??= Go(sim, 12f, null, () => sim.Now == Phase.Over);
            // Whatever was on its way as it fell: nothing gets at the Knight in that moment either.
            {
                int early = 0;
                var air = Sim(24, 8);
                for (int i = 0; i < 3; i++) air.Posts[i].hp = air.Posts[i].full = 99999f;
                for (int i = 0; i < 6; i++) air.Put(TowerKind.Flyer, i % 3, air.Posts[i % 3].pad + air.Posts[i % 3].outward * 2f + Vector3.up * 3f);
                foreach (var kind in new[] { TowerKind.Hopper, TowerKind.Ram, TowerKind.King }) air.Put(kind, 1, air.Posts[1].pad + air.Posts[1].outward * 2.5f);
                bool flies = false;
                Go(air, 20f, null, () =>
                {
                    foreach (var bomb in air.Bombs) flies |= bomb.live;
                    return flies;
                });
                for (int i = 0; i < 3; i++) air.Break(i);
                Go(air, 1f);
                air.Land(Vector3.zero, Vector3.forward);
                Go(air, rules.orient - 0.05f, () => { foreach (var e in air.Events) if (e.what is What.Tell or What.KnightHurt or What.KnightBlocked or What.KnightMissed or What.BombOut) early++; });
                Check("it falls with bombs in the air: nothing starts and nothing lands before that", flies && early == 0 && air.KnightHealth == 100f, $"{early} too early, {air.KnightHealth} HP");
            }
            Check("and nobody else hurts: the tower's supports are gone, the Knight is the target", sim.KnightHealth < 100f && wrong == null, wrong ?? $"{sim.KnightHealth} HP, {sim.Time - landed:0.0} s after landing");
        }

        private static TowerSim OnFoot(int most = 24, int seed = 1)
        {
            var sim = Sim(most, seed);
            sim.StartTest(TowerKind.Hopper, 40, 40);
            for (int i = 0; i < 3; i++) sim.Break(i);
            sim.Land(Vector3.zero, Vector3.forward);
            return sim;
        }

        private static void Foot()
        {
            var sim = Sim();
            for (int i = 0; i < 3; i++) sim.Break(i);
            sim.Land(Vector3.zero, Vector3.forward);
            var a = sim.Put(TowerKind.Hopper, 1, new Vector3(-0.8f, 0f, 3f));
            var b = sim.Put(TowerKind.Hopper, 1, new Vector3(0.8f, 0f, 3f));
            string wrong = Go(sim, 12f, null, () => sim.KnightHealth < 100f);
            Check("an ordinary contact takes 50", sim.KnightHealth == 50f && wrong == null, wrong ?? $"{sim.KnightHealth}");
            // Both land in the same moment.
            sim = Sim();
            for (int i = 0; i < 3; i++) sim.Break(i);
            sim.Land(Vector3.zero, Vector3.forward);
            a = sim.Put(TowerKind.Hopper, 1, new Vector3(-1.4f, 0f, 2f));
            b = sim.Put(TowerKind.Hopper, 1, new Vector3(1.4f, 0f, 2f));
            Go(sim, 1.6f);
            foreach (var s in new[] { a, b })
            {
                s.doing = Doing.Leap;
                s.since = sim.Time;
                s.until = sim.Time + 0.2f;
                s.from = s.pos;
                s.to = Vector3.zero;
            }
            Go(sim, 0.3f);
            Check("two in the same moment: 50, not 100", sim.KnightHealth == 50f, sim.KnightHealth);

            // A step aside.
            sim = Sim();
            for (int i = 0; i < 3; i++) sim.Break(i);
            sim.Land(Vector3.zero, Vector3.forward);
            a = sim.Put(TowerKind.Hopper, 1, new Vector3(0f, 0f, 3f));
            Go(sim, 12f, null, () => a.doing == Doing.Tell);
            Go(sim, 0.4f);
            sim.KnightAt = new Vector3(0.9f, 0f, 0f);
            wrong = Go(sim, 1f);
            Check("a step aside while it tells: it misses", sim.KnightHealth == 100f && Saw(What.KnightMissed) == 1, $"{sim.KnightHealth}, {Saw(What.KnightMissed)} missed");

            // A shield.
            sim = Sim();
            for (int i = 0; i < 3; i++) sim.Break(i);
            sim.Land(Vector3.zero, Vector3.forward);
            sim.Blocks = (_, _, _) => true;
            var ram = sim.Put(TowerKind.Ram, 1, new Vector3(0f, 0f, 5f));
            Go(sim, 20f, null, () => Saw(What.KnightBlocked) > 0);
            Check("a shield stops even the ram, and it's dizzy", sim.KnightHealth == 100f && ram.doing == Doing.Dizzy, $"{sim.KnightHealth}, {ram.doing}");
            // A shield half a metre before the Knight: what comes at it from that side is on the far side of it.
            foreach (var kind in new[] { TowerKind.Hopper, TowerKind.Ram })
            {
                var other = Sim();
                for (int i = 0; i < 3; i++) other.Break(i);
                other.Land(Vector3.zero, Vector3.forward);
                float before = -1f;
                other.Blocks = (from, at, _) =>
                {
                    before = from.z - at.z;
                    return true;
                };
                other.Put(kind, 1, new Vector3(0f, 0f, 4f));
                Go(other, 20f, null, () => Saw(What.KnightBlocked) > 0);
                Check($"a shield is asked where the {kind} comes from, not where it lands", before > 0.8f, $"{before:0.00} m before the Knight");
            }
            sim.Blocks = null;
            Go(sim, 20f, null, () => sim.Now == Phase.Over);
            Check("without one the ram takes 100: over", sim.KnightHealth == 0f && sim.Now == Phase.Over, sim.KnightHealth);

            // Flyers, and a Knight who keeps the nearest one in sight.
            sim = Sim();
            for (int i = 0; i < 3; i++) sim.Break(i);
            sim.Land(Vector3.zero, Vector3.forward);
            for (int i = 0; i < 4; i++) sim.Put(TowerKind.Flyer, 1, new Vector3(i - 1.5f, 3f, 6f));
            wrong = Go(sim, 10f, () =>
            {
                float least = 999f;
                Vector3 look = sim.KnightLooks;
                foreach (var s in sim.Slimes)
                {
                    if (!s.live) continue;
                    var way = TowerSim.Flat(s.pos - sim.KnightAt);
                    float off = Vector3.Angle(way, sim.KnightLooks);
                    if (off >= least) continue;
                    least = off;
                    look = way.normalized;
                }
                sim.KnightLooks = look;
            }, () => Saw(What.BombOut) > 0);
            Check("looked at, a Flyer still stops and throws", wrong == null && Saw(What.BombOut) > 0, wrong ?? $"{Saw(What.Tell)} tells in 10 s");

            // Behind the Knight.
            sim = Sim();
            for (int i = 0; i < 3; i++) sim.Break(i);
            sim.Land(Vector3.zero, Vector3.forward);
            a = sim.Put(TowerKind.Hopper, 1, new Vector3(0f, 0f, -2.6f));
            ram = sim.Put(TowerKind.Ram, 1, new Vector3(0.5f, 0f, -4.5f));
            float told = -1f, tell = 0f;
            bool behind = false, heavyBehind = false;
            Go(sim, 6f, () =>
            {
                foreach (var e in sim.Events)
                {
                    if (e.what != What.Tell) continue;
                    bool inView = sim.InView(sim.Slimes[e.index].pos);
                    if (!inView && e.kind == TowerKind.Ram) heavyBehind = true;
                    if (told >= 0f) continue;
                    told = sim.Time;
                    tell = e.value;
                    behind = !inView;
                }
            });
            Check("from behind: it comes round to the front, or waits and tells for longer", told > 0f && (!behind || told > rules.unseenWaits && tell > rules.hopper.tell * 1.5f), $"first tell after {told:0.0} s, {(behind ? "behind" : "in view")}, {tell:0.00} s long");
            Check("a big one never starts out of view", !heavyBehind);

            // Forty of them and a Knight who doesn't move: two at a time, never faster than the guard.
            sim = OnFoot();
            int most = 0;
            wrong = Go(sim, 30f, () =>
            {
                int n = 0;
                foreach (var s in sim.Slimes) if (s.live && s.doing is Doing.Tell or Doing.Leap) n++;
                most = Mathf.Max(most, n);
            }, () => sim.Now == Phase.Over);
            Check("a crowd: two attack at once", most == 2 && wrong == null && sim.Now == Phase.Over, wrong ?? $"{most} at once; standing still lasts {sim.Time:0.0} s");
        }

        // ------------------------------------------------------------------------------------------------ waves

        private static void Waves()
        {
            int xp = 0;
            var want = new[] { (8, 8), (13, 15), (18, 18), (22, 26), (16, 23) };
            for (int w = 1; w <= 5; w++)
            {
                var sim = Sim(40, w * 13);
                for (int i = 0; i < 3; i++) sim.Posts[i].hp = sim.Posts[i].full = 99999f;
                sim.StartWave(w);
                int coming = sim.Coming;
                string wrong = Fight(sim, 120f, 0.45f);
                xp += sim.Xp;
                Check($"wave {w}: {want[w - 1].Item1} come, {want[w - 1].Item2} XP", coming == want[w - 1].Item1 && sim.Xp == want[w - 1].Item2 && sim.Kills == coming && wrong == null, wrong ?? $"{coming} come, {sim.Xp} XP, {sim.Points} points, {sim.Time:0} s");
            }
            Check("90 XP after five waves", xp == 90, xp);
            // One Ram to learn it by, with the last group; from the second time round there are two again.
            foreach (int w in new[] { 2, 7 })
            {
                var sim = Sim(40, 5);
                for (int i = 0; i < 3; i++) sim.Posts[i].hp = sim.Posts[i].full = 99999f;
                sim.StartWave(w);
                int came = 0, rams = 0, firstRam = 0;
                Fight(sim, 150f, 0.45f, until: () =>
                {
                    foreach (var e in sim.Events)
                    {
                        if (e.what != What.Came) continue;
                        came++;
                        if (sim.Slimes[e.index].kind != TowerKind.Ram) continue;
                        if (rams++ == 0) firstRam = came;
                    }
                    return sim.Now is Phase.Break or Phase.Over;
                });
                Check(w == 2 ? "wave 2: one Ram, the last to come" : "wave 7: two Rams, as before", w == 2 ? rams == 1 && firstRam == 13 : rams == 2, $"{rams}, the first is number {firstRam} of {came}");
            }

            // The same seed is the same wave.
            string Story(int seed)
            {
                var sim = Sim(24, seed);
                sim.StartWave(8);
                var text = new StringBuilder();
                Go(sim, 40f, () => { foreach (var e in sim.Events) if (e.what == What.Came) text.Append($"{e.kind}{e.at.x:0.00} "); });
                return text.ToString();
            }
            Check("the same seed, the same wave", Story(4) == Story(4));
            Check("another seed, another one", Story(4) != Story(5));

            // Nobody in the field can keep a wave from ending: put anywhere, they come.
            var odd = Sim(40, 3);
            for (int i = 0; i < 3; i++) odd.Posts[i].hp = odd.Posts[i].full = 99999f;
            for (int i = 0; i < 40; i++) odd.Put(i % 5 == 0 ? TowerKind.Ram : TowerKind.Hopper, i % 3, new Vector3(0f, 0f, 9f));
            string w2 = Go(odd, 40f);
            int far = 0;
            foreach (var s in odd.Slimes) if (s.live && TowerSim.Flat(s.pos - s.goal).magnitude > 1.6f) far++;
            Check("forty on one spot: they find their places", w2 == null && far <= 4, w2 ?? $"{far} away from theirs after 40 s, {odd.Rescues} helped on");
        }

        // Somebody with a bow: every so often one shot, at the one that's nearest to doing harm.
        private static string Fight(TowerSim sim, float seconds, float every, TowerSkills skills = null, float hits = 1f, int seed = 9, Func<bool> until = null)
        {
            var dice = new TowerDice(seed);
            float next = sim.Time;
            int xp = sim.Xp;
            return Go(sim, seconds, () =>
            {
                if (sim.Xp != xp)
                {
                    skills?.Earn(sim.Xp - xp);
                    xp = sim.Xp;
                }
                if (sim.Time < next) return;
                next = sim.Time + every;
                Slime best = null;
                float least = float.MaxValue;
                foreach (var s in sim.Slimes)
                {
                    if (!s.live || s.pretend) continue;
                    float cost = TowerSim.Flat(s.pos - (s.post == TowerSim.Knight ? sim.KnightAt : sim.Posts[s.post].pad)).magnitude - (s.doing == Doing.Tell ? 3f : 0f);
                    if (cost >= least) continue;
                    least = cost;
                    best = s;
                }
                if (best == null || dice.Roll() >= hits) return;
                var eye = sim.OnFoot ? sim.KnightAt + Vector3.up * 1.6f : new Vector3(0f, rules.High + 1.6f, rules.Around ? 0f : 0.8f);
                var aim = best.kind == TowerKind.King ? sim.CrownOf(best) : sim.Middle(best);
                var touch = sim.Line(eye, eye + (aim - eye) * 1.2f, 0.05f);
                if (!touch.Any) return;
                int attack = sim.NewAttack();
                int lane = touch.slime != null ? touch.slime.lane : 1;
                float damage = skillRules.full * (skills?.SharpTimes ?? 1f);
                if (sim.Strike(touch, attack, damage) && touch.slime != null) skills?.Hit(sim, touch.at, lane, sim.Following(attack));
            }, until ?? (() => sim.Now is Phase.Break or Phase.Over));
        }

        // Many waves, many seeds, players of all sorts: nothing gets lost, nothing gets stuck.
        private static void Long()
        {
            int stuck = 0, runs = 0, rescues = 0, merges = 0;
            string first = null;
            var waves = new List<string>();
            foreach (var (name, every, hits, learns, to) in new[] { ("quick", 0.6f, 0.9f, false, 31), ("steady", 1f, 0.8f, false, 31), ("slow", 1.5f, 0.7f, false, 31), ("steady with skills", 1f, 0.8f, true, 31), ("slow with skills", 1.5f, 0.7f, true, 31) })
                for (int seed = 1; seed <= 4; seed++)
                {
                    TowerSkills skills = null;
                    if (learns)
                    {
                        skills = new TowerSkills(skillRules, seed);
                        skills.Start(TowerElement.Fire);
                    }
                    var sim = Sim(seed % 2 == 0 ? 24 : 40, seed * 101);
                    int fell = 0;
                    sim.StartWave(1);
                    string wrong = null;
                    while (sim.Now != Phase.Over && sim.Wave < to && wrong == null)
                    {
                        int wave = sim.Wave, left = sim.Left;
                        wrong = Fight(sim, 240f, every, skills, hits, seed * 7 + sim.Wave, () => sim.Now is Phase.Break or Phase.Over or Phase.Falling);
                        if (wrong != null) break;
                        if (sim.Now == Phase.Falling)
                        {
                            fell = sim.Wave;
                            wrong = Go(sim, 1f);
                            sim.Land(Vector3.zero, Vector3.forward);
                            continue;
                        }
                        if (sim.Now == Phase.Wave)
                        {
                            wrong = $"wave {wave} isn't over after 240 s: {sim.Left} left of {left}";
                            stuck++;
                        }
                        else if (sim.Now == Phase.Break)
                        {
                            if (skills != null) Learn(skills, sim.Wave);
                            wrong = Go(sim, 5f, null, () => sim.Now == Phase.Wave);
                        }
                    }
                    runs++;
                    rescues += sim.Rescues;
                    merges += sim.Merges;
                    first ??= wrong != null ? $"{name}, seed {seed}: {wrong}" : null;
                    waves.Add($"{name} {sim.Cleared}{(fell > 0 ? $" (fell in {fell})" : "")} {sim.Points}p");
                }
            Check($"{runs} long rounds: nobody lost, no wave stuck", first == null && stuck == 0, first ?? $"{merges} merges, {rescues} helped on");
            Note("cleared, fell in, points: " + string.Join("; ", waves));
        }

        // ------------------------------------------------------------------------------------------------ all around the tower

        private static float Way(Vector3 at) => Mathf.Repeat(Mathf.Atan2(at.x, at.z) * Mathf.Rad2Deg, 360f);

        private static void Around()
        {
            var was = rules;
            rules = JsonUtility.FromJson<TowerRules>(JsonUtility.ToJson(was));
            rules.layout = TowerLayout.Around;
            try
            {
                AroundPlace();
                AroundLeaps();
                AroundWaves();
                AroundBreaks();
                Kinds();
                Fall();
                Foot();
                Waves();
                Long();
            }
            finally { rules = was; }
        }

        private static void AroundPlace()
        {
            bool pads = true, dunes = true;
            for (int i = 0; i < 3; i++) pads &= Mathf.Abs(Mathf.DeltaAngle(Way(rules.PadAt(i)), i * 120f)) < 0.01f && Mathf.Abs(rules.PadAt(i).magnitude - rules.padOut) < 0.01f;
            for (int d = 0; d < 6; d++) dunes &= Mathf.Abs(Mathf.Abs(Mathf.DeltaAngle(Way(rules.MouthAt(d)), d / 2 * 120f)) - rules.duneSide) < 0.01f && rules.MouthAt(d).magnitude is >= 10f and <= 12f;
            Check("three supports 120 degrees apart, two dunes to each, 10 to 12 m out", pads && dunes && rules.Mouths == 6);
            // From the deck's middle, sitting (eyes 0.95 m over it) and standing: over its edge onto a hopper at the support.
            float edge = rules.deckWide * 0.5f;
            foreach (float eye in new[] { 0.95f, 1.6f })
                foreach (var (what, far) in new[] { ("winding up", rules.padOut), ("a ram", rules.padOut + rules.BackOf(TowerKind.Ram)) })
                {
                    float high = rules.middle * (what == "a ram" ? rules.ram : rules.hopper).size, over = Mathf.Lerp(rules.High + eye, high, edge / far) - rules.High;
                    Check($"eyes {eye:0.0} m over the deck: its middle is seen over the edge, {what}", over > 0f, $"{over * 100f:0} cm over it");
                }
        }

        // The leap at the wall: it hits at the old moment, at the wall and not in the snow; stopped or beaten on its way it never
        // does; and nobody stays under the deck.
        private static void AroundLeaps()
        {
            foreach (var kind in new[] { TowerKind.Hopper, TowerKind.Gift, TowerKind.Ram, TowerKind.King })
            {
                var of = rules.Of(kind);
                (TowerSim sim, Slime s) One(int post = 1)
                {
                    var made = Sim();
                    var pad = made.Posts[post].pad;
                    var it = made.Put(kind, post * 2, pad + made.Posts[post].outward * (rules.BackOf(kind) + 0.6f));
                    it.post = post;
                    Go(made, 12f, null, () => it.doing == Doing.Tell);
                    return (made, it);
                }
                var (sim, s) = One();
                float told = sim.Time, hit = -1f, far = 99f, gone = 0f, wave = -1f;
                string wrong = Go(sim, of.tell + of.leap + (kind == TowerKind.Ram ? 2f : kind == TowerKind.King ? 1.4f : 0.75f), () =>
                {
                    if (hit < 0f && Saw(What.SupportHurt) > 0)
                    {
                        hit = sim.Time - told;
                        far = TowerSim.Flat(s.pos).magnitude;
                    }
                    if (hit < 0f) wave = Mathf.Max(wave, sim.WaveOf(s));
                    if (TowerSim.Flat(s.pos).magnitude < 3f) gone += TowerSim.Step;
                });
                float reach = rules.wallOut + sim.Radius(kind) + 0.2f;
                bool there = kind == TowerKind.King ? wave > 0.9f && far > 5f : far <= reach;
                Check($"{kind}: hits {of.tell + of.leap:0.00} s after its tell began, {(kind == TowerKind.King ? "his wave" : "it")} at the wall", wrong == null && Mathf.Abs(hit - of.tell - of.leap) < 0.11f && there && Saw(What.SupportHurt) == 1,
                    wrong ?? $"{hit:0.00} s, {far:0.00} m from the middle{(kind == TowerKind.King ? $", wave {wave:0.00}" : "")}, {sim.Posts[1].hp} HP left");
                Check($"{kind}: and it's out from under the deck at once", gone < 0.75f && TowerSim.Flat(s.pos).magnitude > 6f, $"{gone:0.00} s within 3 m, then {TowerSim.Flat(s.pos).magnitude:0.0} m out");
                // Beaten in the air.
                (sim, s) = One();
                Go(sim, 9f, null, () => s.doing == Doing.Leap && sim.Time - s.since > sim.LeapOf(s) * 0.7f);
                for (int i = 0; i < 9 && s.live; i++) Strike(sim, s, 99f);
                wrong = Go(sim, 1.5f);
                Check($"{kind}: beaten on its way, no hit", !s.live && sim.Posts[1].hp == 100f && wrong == null, wrong ?? $"{sim.Posts[1].hp}");
                // Stopped: as long as before.
                (sim, s) = One();
                Go(sim, 9f, null, () => s.doing == Doing.Leap);
                if (s.shell) Strike(sim, s, 1f);
                else Strike(sim, s, 1f, 0, true);
                bool stopped = s.doing == Doing.Dizzy;
                wrong = Go(sim, 0.6f);
                Check($"{kind}: stopped as it leaps, no hit, and back out where it's seen", stopped && sim.Posts[1].hp == 100f && TowerSim.Flat(s.pos).magnitude > 5.8f && wrong == null, wrong ?? $"{s.doing}, {sim.Posts[1].hp}, {TowerSim.Flat(s.pos).magnitude:0.0} m out");
            }
            // The last side is lost by one's own hit: the tower comes down, and that one is just another on the ground.
            var end = Sim();
            var by = end.Put(TowerKind.Hopper, 0, end.Posts[0].pad + end.Posts[0].outward * 0.3f);
            by.post = 0;
            end.Break(1);
            end.Break(2);
            end.Posts[0].hp = 3f;
            string how = Go(end, 6f, null, () => Saw(What.Fell) > 0);
            Check("the last hit brings it down: whoever did it is on the ground, on nobody's side", how == null && Saw(What.Contact) == 1 && by.live && by.post == TowerSim.Knight && by.lift == 0f, how ?? $"{by.post}, {by.doing}, {by.lift:0.00} up");
            // The side is lost while one is in the air at it.
            var last = Sim();
            var on = last.Put(TowerKind.Hopper, 2, last.Posts[1].pad + last.Posts[1].outward * 0.4f);
            on.post = 1;
            Go(last, 12f, null, () => on.doing == Doing.Leap && last.Time - on.since > 0.3f);
            last.Break(1);
            string bad = Go(last, 0.8f);
            Check("its side breaks while it's in the air: no hit, out again, off to another", bad == null && on.post != 1 && TowerSim.Flat(on.pos).magnitude > 5.8f && last.Posts[on.post].hp == 100f, bad ?? $"{on.post}, {TowerSim.Flat(on.pos).magnitude:0.0} m out");
        }

        private static void AroundWaves()
        {
            for (int seed = 2; seed <= 3; seed++)
            {
                var sim = Sim(40, seed);
                for (int i = 0; i < 3; i++) sim.Posts[i].hp = sim.Posts[i].full = 99999f;
                var sides = new StringBuilder();
                string wrong = null, bad = null;
                float shook = -1f, warned = 0f, opened = -1f, least = 99f, safe = 99f;
                bool turned = false;
                int side = -1, came = 0, shakes = 0, opens = 0, shuts = 0, wound = 0, most = 0;
                sim.StartWave(1);
                for (int w = 1; w <= 20 && wrong == null; w++)
                {
                    int first = -1;
                    var before = sim.SupportTook.Clone() as float[];
                    float turnOpen = -99f;
                    wrong = Go(sim, 200f, () =>
                    {
                        foreach (var e in sim.Events)
                            switch (e.what)
                            {
                                case What.Shake:
                                    shakes++;
                                    shook = sim.Time;
                                    warned = e.value;
                                    turned = e.id == 1;
                                    if (turned != (e.index / 2 != side)) bad ??= $"wave {w}: dune {e.index} shakes {e.value} s, the side before was {side}";
                                    if (Mathf.Abs(e.value - (turned ? rules.turnWarn : rules.sameWarn)) > 0.01f) bad ??= $"wave {w}: warned {e.value} s";
                                    break;
                                case What.Open:
                                    opens++;
                                    opened = sim.Time;
                                    if (sim.Time - shook < warned - 0.06f) bad ??= $"wave {w}: open after {sim.Time - shook:0.00} s of {warned}";
                                    if (turned) turnOpen = sim.Time;
                                    if (e.index / 2 != side && side >= 0)
                                    {
                                        wound += (e.index / 2 - side + 3) % 3 == 1 ? 1 : -1;
                                        most = Mathf.Max(most, Mathf.Abs(wound));
                                    }
                                    side = e.index / 2;
                                    break;
                                case What.Shut:
                                    shuts++;
                                    break;
                                case What.Came:
                                    came++;
                                    var s = sim.Slimes[e.index];
                                    if (first < 0) first = s.lane / 2;
                                    if (s.lane / 2 != first || s.post != first) bad ??= $"wave {w}: one from side {s.lane / 2} after support {s.post}, the first came from {first}";
                                    if ((TowerSim.Flat(e.at) - rules.MouthAt(s.lane)).magnitude > 1f) bad ??= $"wave {w}: it came out {(TowerSim.Flat(e.at) - rules.MouthAt(s.lane)).magnitude:0.0} m from its dune";
                                    break;
                                case What.SupportHurt:
                                    if (turnOpen > 0f) safe = Mathf.Min(safe, sim.Time - turnOpen);
                                    turnOpen = -99f;
                                    break;
                            }
                        foreach (var s in sim.Slimes) if (Walks(s)) least = Mathf.Min(least, TowerSim.Flat(s.pos).magnitude);
                    }, () => sim.Now == Phase.Break || Beat(sim, 0.7f));
                    if (sim.Now != Phase.Break) wrong ??= $"wave {w} isn't over";
                    sides.Append("ABC"[Mathf.Max(0, first)]);
                    if (sim.Now == Phase.Break) wrong ??= Go(sim, 6f, null, () => sim.Now == Phase.Wave);
                }
                string want = seed % 2 == 0 ? "AABBBAACCCAABBBAACCC" : "AACCCAABBBAACCCAABBB";
                Check($"seed {seed}: two waves ahead, three to one side, then to the other", sides.ToString() == want, sides);
                Check("a dune shakes first, 4 s from a new side and 1.5 s from the same, and all come from this wave's side", bad == null && wrong == null, bad ?? wrong ?? $"{came} came, {shakes} shook, {opens} opened, {shuts} shut");
                Check("each that shook opens and shuts again", shakes == opens && opens == shuts);
                Check("nothing hits sooner than 3 s after a new side opened", safe >= rules.turnSafe - 0.06f && safe < 60f, $"{safe:0.0} s");
                Check("the way back is always the other way round: one turn of 120 degrees off at most", most == 1, most);
                Check("nobody walks through the tower", least > 3f, $"{least:0.0} m from its middle at least");
            }
        }

        // One shot at the one nearest to harm, every so often. Never ends the watch by itself.
        private static float beatAt;

        // (Not on its leap at the wall, nor on its way back from it.)
        private static bool Walks(Slime s) => s.live && !s.thrown && s.doing is not (Doing.Leap or Doing.Back);

        private static bool Beat(TowerSim sim, float every)
        {
            if (sim.Time < beatAt && beatAt < sim.Time + every + 0.1f) return false;
            beatAt = sim.Time + every;
            Slime best = null;
            float least = float.MaxValue;
            foreach (var s in sim.Slimes)
            {
                if (!s.live || s.pretend || s.post == TowerSim.Knight) continue;
                float far = TowerSim.Flat(s.pos - sim.Posts[s.post].pad).magnitude + (s.doing == Doing.Free ? 4f : 0f);
                if (far >= least) continue;
                least = far;
                best = s;
            }
            // (It lets them get as far as an attack: what they may do then is what's looked at.)
            if (best != null && least < 3.2f) Strike(sim, best, 20f);
            return false;
        }

        private static void AroundBreaks()
        {
            // This side's support goes in the middle of a wave.
            var sim = Sim(40, 2);
            sim.StartWave(4);
            string wrong = Go(sim, 30f, null, () => sim.Out >= 7 && sim.Waiting > 4);
            int foes = sim.Foes, waiting = sim.Waiting, side = sim.Side;
            sim.Break(side);
            int to = sim.Side;
            bool others = true;
            foreach (var s in sim.Slimes) if (s.live) others &= s.post == to;
            float broke = sim.Time, least = 99f, hit = -1f, came = -1f;
            string from = "";
            wrong ??= Go(sim, 25f, () =>
            {
                foreach (var e in sim.Events)
                {
                    if (e.what == What.Came)
                    {
                        if (came < 0f) came = sim.Time - broke;
                        from += sim.Slimes[e.index].lane / 2;
                    }
                    if (e.what == What.SupportHurt && hit < 0f) hit = sim.Time - broke;
                }
                foreach (var s in sim.Slimes) if (Walks(s)) least = Mathf.Min(least, TowerSim.Flat(s.pos).magnitude);
            }, () => hit >= 0f && came >= 0f);
            Check("a support breaks: whoever is out goes to the next one, nobody is lost", others && to != side && foes > 0 && wrong == null, wrong ?? $"{foes} out, {waiting} waiting, from side {side} to {to}");
            Check("round the tower, not through it", least > 3f, $"{least:0.0} m");
            Check("nobody new for 4 s, and then from there", came >= rules.turnWarn - 0.06f && from.Trim(to.ToString()[0]) == "", $"{came:0.0} s, sides {from}");
            Check("and the player has time to turn", hit >= rules.turnSafe, $"the next hit after {hit:0.0} s");

            // Only one stands: everything comes from there, out of both its dunes.
            sim = Sim(40, 5);
            sim.Posts[1].hp = sim.Posts[1].full = 99999f;
            sim.StartWave(1);
            sim.Break(0);
            sim.Break(2);
            var used = new int[6];
            for (int w = 1; w <= 6 && wrong == null; w++)
            {
                wrong = Go(sim, 200f, () => { foreach (var e in sim.Events) if (e.what == What.Came) used[sim.Slimes[e.index].lane]++; }, () => sim.Now == Phase.Break || Beat(sim, 0.5f));
                wrong ??= Go(sim, 6f, null, () => sim.Now == Phase.Wave);
            }
            Check("one support left: all from its two dunes", wrong == null && used[2] > 10 && used[3] > 10 && used[0] + used[1] + used[4] + used[5] == 0, wrong ?? string.Join(" ", used));

            // The fall while a dune shakes: it stops, and the ground's own first ones are announced again.
            sim = Sim(40, 2);
            sim.StartWave(3);
            wrong = Go(sim, 60f, null, () => sim.Out >= 3 && sim.OpensIn > 0f);
            int total = sim.Foes + sim.Waiting + sim.Kills;
            sim.Break(0);
            sim.Break(1);
            sim.Break(2);
            bool still = sim.OpensIn == 0f;
            wrong ??= Go(sim, 1f);
            still &= Saw(What.Came) + Saw(What.Shake) == 0;
            sim.Land(Vector3.zero, Vector3.forward);
            float landed = sim.Time;
            came = -1f;
            wrong ??= Go(sim, 30f, () => { foreach (var e in sim.Events) if (e.what == What.Came && came < 0f) came = sim.Time - landed; }, () => came >= 0f || sim.Now == Phase.Over);
            Check("it falls while a dune shakes: that's off, nobody is lost, and it's said again before the next come", still && total == sim.Coming && came >= rules.turnWarn - 0.06f && wrong == null, wrong ?? $"{total} of {sim.Coming}, the next after {came:0.0} s");
        }

        // The straight way: Fire to five, Blast to three, the evolution, then whatever there is.
        private static void Learn(TowerSkills k, int wave)
        {
            k.WaveCleared(wave);
            if (k.AskEvolve) k.Evolve();
            while (k.PickOpen)
            {
                k.Deal();
                if (k.Cards.Count == 0) break;
                int take = k.Of(TowerElement.Fire) < 5 ? k.Cards.FindIndex(c => c.element == TowerElement.Fire) : k.Cards.FindIndex(c => c.element == TowerElement.Blast);
                k.Take(Mathf.Max(0, take));
                if (k.AskEvolve) k.Evolve();
            }
        }

        // ------------------------------------------------------------------------------------------------ XP and cards

        private static void Xp()
        {
            var k = new TowerSkills(skillRules, 1);
            int sum = 0;
            for (int l = 1; l <= 7; l++) sum += k.Cost(l);
            Check("levels 2-8 cost 84", sum == 84 && k.Cost(1) == 6 && k.Cost(7) == 18, sum);
            // Fire first, then its rank whenever it's there, else Blast.
            int[] gives = { 8, 15, 18, 26, 23 }, picks = new int[5];
            k.Start(TowerElement.Fire);
            for (int w = 1; w <= 5; w++)
            {
                // Beaten one by one, or all in stacks: the same XP.
                for (int i = 0; i < gives[w - 1]; i += w == 4 ? 5 : 1) k.Earn(w == 4 ? Mathf.Min(5, gives[w - 1] - i) : 1);
                k.WaveCleared(w);
                while (k.PickOpen)
                {
                    k.Deal();
                    int take = k.Cards.FindIndex(c => c.element == TowerElement.Fire);
                    if (take < 0 || k.Of(TowerElement.Fire) >= 5) take = k.Cards.FindIndex(c => c.element == TowerElement.Blast);
                    k.Take(take);
                    picks[w - 1]++;
                }
            }
            Check("picks after waves 1-5: 1 1 2 2 1", string.Join(" ", picks) == "1 1 2 2 1", string.Join(" ", picks));
            Check("then Fire V, Blast III, 6 XP over, one bloom: ready", k.Of(TowerElement.Fire) == 5 && k.Of(TowerElement.Blast) == 3 && k.Xp == 6 && k.Blooms == 1 && k.MayEvolve, $"{k.Of(TowerElement.Fire)} {k.Of(TowerElement.Blast)}, {k.Xp} XP, {k.Blooms} bloom");

            // Two levels at once and only two screens a break; the rest is kept.
            k = new TowerSkills(skillRules, 1);
            k.Start(TowerElement.Blast);
            k.Earn(40);
            k.WaveCleared(1);
            int had = k.Picks, done = 0;
            while (k.PickOpen)
            {
                k.Deal();
                k.Take(0);
                done++;
            }
            Check("40 XP: four levels, two picks now, two kept", had == 4 && done == 2 && k.Picks == 2, $"{had}, {done}, {k.Picks} kept");
            k.WaveCleared(2);
            Check("and they're there in the next break", k.PickOpen && k.Waiting);

            // A double tap; another draw, once.
            k = new TowerSkills(skillRules, 1);
            k.Start(TowerElement.Fire);
            k.Earn(6);
            k.WaveCleared(1);
            k.Deal();
            bool one = k.Take(0), two = k.Take(0);
            Check("a double tap takes one card", one && !two && k.Of(TowerElement.Fire) == 2 && k.Picks == 0);
            k.Earn(8);
            k.WaveCleared(2);
            k.Deal();
            int cards = k.Cards.Count;
            Check("three cards, with the next rank and the partner among them", cards == 3 && k.Cards.Exists(c => c.element == TowerElement.Fire && c.rank == 3) && k.Cards.Exists(c => c.element == TowerElement.Blast && c.rank == 1));
            Check("other cards once, then not until the fifth wave", k.Reroll() && !k.Reroll() && k.Cards.Count == 3 && k.Picks == 1);
        }

        // The two cards for what's left over: how much they add at most.
        private static void Cards()
        {
            var k = new TowerSkills(skillRules, 3);
            k.Start(TowerElement.Fire);
            int guard = 0, sharp = 0, wide = 0;
            while (guard++ < 200)
            {
                k.Earn(k.Cost(k.Level));
                k.WaveCleared(1);
                if (k.AskEvolve) k.Later();
                if (!k.PickOpen) break;
                k.Deal();
                if (k.Cards.Count == 0) break;
                int take = k.Cards.FindIndex(c => c.kind == TowerSkills.CardKind.Wide);
                if (take < 0) take = k.Cards.FindIndex(c => c.kind == TowerSkills.CardKind.Sharp);
                k.Take(Mathf.Max(0, take));
                (sharp, wide) = (k.Sharp, k.Wide);
            }
            Check("wide five times: a splash or an air blade 25% bigger, an arrow 25 cm", wide == 5 && Mathf.Abs(k.WideTimes - 1.25f) < 0.001f && Mathf.Abs(k.WideMore - 0.25f) < 0.001f, $"{wide}: x{k.WideTimes:0.00}, {k.WideMore:0.00} m");
            Check("sharp five times and no more", sharp == 5 && k.SharpTimes is > 1.45f and < 1.55f, $"{sharp}: x{k.SharpTimes:0.00}");
        }

        // A blade through three, a hammer among them: what one attack sets off hurts each once, and takes nothing from the attack.
        private static void Once()
        {
            var sim = Sim(24, 4);
            var a = sim.Put(TowerKind.Hopper, 1, new Vector3(0f, 0f, 7f), 500f);
            var b = sim.Put(TowerKind.Hopper, 1, new Vector3(0.5f, 0f, 7.3f), 500f);
            var far = sim.Put(TowerKind.Hopper, 1, new Vector3(0f, 0f, 12f), 500f);
            var k = new TowerSkills(skillRules, 1);
            k.SetRanks(0, 1);
            int attack = sim.NewAttack();
            Strike(sim, a, 20f, attack);
            float one = 500f - a.hp;
            k.Hit(sim, sim.Middle(a), 1, sim.Following(attack));
            float other = 500f - b.hp;
            Check("the blast hurts the next one, not the one that was hit, nobody far off", 500f - a.hp == one && one == 20f && other > 0f && far.hp == 500f, $"{500f - a.hp}, {other}, {500f - far.hp}");
            Strike(sim, b, 20f, attack);
            Check("and the blade that set it off still cuts the next one", Mathf.Abs(500f - b.hp - other - 20f) < 0.01f, 500f - b.hp);
            Strike(sim, a, 20f, attack);
            Check("nobody twice", 500f - a.hp == 20f, 500f - a.hp);
        }

        private static TowerSkills Ready(TowerElement main, int a, int b, int blooms)
        {
            var k = new TowerSkills(skillRules, 1);
            var other = main == TowerElement.Fire ? TowerElement.Blast : TowerElement.Fire;
            k.Start(main);
            void To(TowerElement e, int rank)
            {
                int guard = 0;
                while (k.Of(e) < rank && guard++ < 40)
                {
                    k.WaveCleared(1);
                    if (k.Picks == 0) k.Earn(k.Cost(k.Level));
                    k.Deal();
                    k.Take(k.Cards.FindIndex(c => c.kind == TowerSkills.CardKind.Rank && c.element == e));
                }
            }
            To(main, a);
            To(other, b);
            for (int i = 0; i < blooms; i++) k.GiveBloom();
            return k;
        }

        private static void Evolve()
        {
            foreach (var main in TowerSkills.Real)
            {
                var k = Ready(main, 5, 2, 1);
                Check($"{main} 5 and the other at 2: refused", !k.MayEvolve && !k.Evolve() && k.Blooms == 1);
                k = Ready(main, 5, 3, 1);
                Check($"{main} 5 and the other at 3: Dragon's Breath", k.MayEvolve && k.Evolve() && k.HasBreath && k.Blooms == 0 && k.Slot[0] == TowerElement.None && k.Slot[1] == TowerElement.None);
                Check("it keeps what it's made of", (main == TowerElement.Fire ? k.FireNow : k.BlastNow) == 5 && (main == TowerElement.Fire ? k.BlastNow : k.FireNow) == 3, $"fire {k.FireNow}, blast {k.BlastNow}");
                Check("once: a second tap makes nothing", !k.Evolve() && k.Ultimates.Count == 1);
            }
            Check("4 and 4 isn't enough", !Ready(TowerElement.Fire, 4, 4, 1).MayEvolve);
            Check("no bloom: refused", !Ready(TowerElement.Fire, 5, 3, 0).MayEvolve);
            // The bloom first, the recipe later.
            var early = new TowerSkills(skillRules, 1);
            early.Start(TowerElement.Fire);
            bool bloom = early.WaveCleared(5), again = early.WaveCleared(5);
            Check("a bloom for the fifth wave, once, and it's kept", bloom && !again && early.Blooms == 1 && !early.MayEvolve);
            early.SetRanks(5, 3);
            Check("and it's asked as soon as the two are ready", early.AskEvolve);
            early.Later();
            Check("put off: not asked again in this break, but in the next", !early.AskEvolve && early.MayEvolve && !early.WaveCleared(6) && early.AskEvolve);
            // A bloom and a pick in one break.
            early.Earn(6);
            Check("an evolution and a pick at once: both wait", early.AskEvolve && early.PickOpen && early.Waiting);
            early.Evolve();
            early.Deal();
            Check("after it, no element is offered twice", early.Cards.Count > 0 && !early.Cards.Exists(c => c.kind == TowerSkills.CardKind.Rank), early.Cards.Count);
            early.Take(0);
            Check("nothing left to choose", !early.Waiting);
            // A new try.
            var fresh = new TowerSkills(skillRules, 1);
            Check("a new try starts with nothing", fresh.Level == 1 && fresh.Xp == 0 && fresh.Picks == 0 && fresh.Blooms == 0 && fresh.Ultimates.Count == 0 && fresh.FireNow == 0);
        }

        // Six hits into one dense lane, before and after the evolution.
        private static void Power()
        {
            var got = new List<(string name, float damage, int ids, int kills, float clear)>();
            foreach (var (name, fire, blast, evolved) in new[] { ("plain arrows", 0, 0, false), ("Fire I", 1, 0, false), ("Fire V + Blast III", 5, 3, false), ("Blast V + Fire III", 3, 5, false), ("Dragon's Breath", 5, 3, true), ("Dragon's Breath (Blast V)", 3, 5, true) })
            {
                TowerSim Lane(float hp)
                {
                    var s = Sim(40, 2);
                    for (int i = 0; i < 3; i++) s.Posts[i].hp = s.Posts[i].full = 99999f;
                    // Two dozen in the middle lane, with so much health that all of the damage counts.
                    for (int i = 0; i < 24; i++)
                    {
                        var one = s.Put(TowerKind.Hopper, 1, new Vector3((i % 4 - 1.5f) * 0.75f, 0f, 5.2f + i / 4 * 0.8f), hp);
                        one.post = 1;
                    }
                    return s;
                }
                TowerSkills Skills()
                {
                    var k = new TowerSkills(skillRules, 1);
                    k.SetRanks(fire, blast);
                    if (evolved)
                    {
                        k.GiveBloom();
                        k.Evolve();
                    }
                    return k;
                }
                var sim = Lane(400f);
                var skills = Skills();
                Go(sim, 1f);
                int hits = 0;
                float next = 0f;
                var touched = new HashSet<int>();
                Go(sim, 9f, () =>
                {
                    foreach (var s in sim.Slimes) if (s.live && s.hp < 400f) touched.Add(s.index);
                    foreach (var e in sim.Events) if (e.what == What.Died) touched.Add(e.index);
                    if (hits >= 6 || sim.Time < next) return;
                    next = sim.Time + 1f;
                    // At the thick of it.
                    Slime best = null;
                    int round = -1;
                    foreach (var s in sim.Slimes)
                    {
                        if (!s.live) continue;
                        int n = 0;
                        foreach (var o in sim.Slimes) if (o.live && (o.pos - s.pos).sqrMagnitude < 2f) n++;
                        if (n <= round) continue;
                        round = n;
                        best = s;
                    }
                    if (best == null) return;
                    hits++;
                    int attack = sim.NewAttack(), lane = best.lane;
                    var at = sim.Middle(best);
                    Strike(sim, best, skillRules.full, attack);
                    skills.Hit(sim, at, lane, sim.Following(attack));
                });
                // How long the lane lasts at one hit a second.
                var other = Lane(20f);
                Fight(other, 90f, 1f, Skills(), 1f, 9, () => other.Foes == 0);
                got.Add((name, sim.Damage, touched.Count, sim.Kills, other.Time));
            }
            foreach (var g in got) Note($"{g.name}: six hits take {g.damage:0} HP, touch {g.ids} slimes, beat {g.kills}; the lane is empty after {g.clear:0} s");
            float before = Mathf.Max(got[2].damage, got[3].damage), after = got[4].damage;
            Check("Dragon's Breath is 2-3 times Fire V + Blast III over six hits", after / got[2].damage is >= 1.8f and <= 3.2f, $"x{after / got[2].damage:0.00} (from Blast V x{got[5].damage / got[3].damage:0.00})");
            Check("Fire V + Blast III is more than Fire I, which is more than an arrow", got[2].damage > got[1].damage * 1.5f && got[1].damage > got[0].damage);

            // Hits 1, 4, 7 are the big ones, never sooner than 0.8 s; and no big one starts another.
            var sim2 = Sim(40, 2);
            var k2 = new TowerSkills(skillRules, 1);
            k2.SetRanks(5, 3);
            k2.GiveBloom();
            k2.Evolve();
            string pattern = "", leaves = "";
            for (int i = 0; i < 8; i++)
            {
                leaves += k2.Leaves;
                pattern += k2.Hit(sim2, new Vector3(0f, 0.3f, 9f), 1, sim2.NewAttack()) ? "B" : ".";
                Go(sim2, 1f);
            }
            Check("the first hit is big, then every third", pattern == "B..B..B.", pattern + ", leaves " + leaves);
            pattern = "";
            for (int i = 0; i < 12; i++)
            {
                pattern += k2.Hit(sim2, new Vector3(0f, 0.3f, 9f), 1, sim2.NewAttack()) ? "B" : ".";
                Go(sim2, 0.1f);
            }
            Check("ten hits a second don't make more of them", pattern.Split('B').Length - 1 <= 2, pattern);
        }
    }
}
