using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Game.Inventory;
using Game.Leveling;
using Game.Saving;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Game.Combat.EditorTools
{
    /// <summary>
    /// The permanent armor (docs/429-Permanent-Armor.md), tried out without Play mode: the save slots, the old saves, the
    /// rolls and the protection against bad luck, and a simulation of many players. In a save folder of its own
    /// ("_armor_test"), which is deleted after; no real save is read or written.
    /// Tools > 429 Game > Items > Test The Permanent Armor.
    /// </summary>
    public static class KnightArmorTests
    {
        private const string Profile = "_armor_test";
        private const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static readonly StringBuilder log = new();
        private static int good, bad;
        private static Scene scene;
        private static SaveManager saves;
        private static KnightArmorSettings real, forced;
        private static int completed, equipped;

        [MenuItem("Tools/429 Game/Items/Test The Permanent Armor", true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem("Tools/429 Game/Items/Test The Permanent Armor")]
        public static void RunMenu() => Debug.Log(Run());

        public static string Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return "[Knight Armor] Not in Play mode.";
            log.Clear();
            good = bad = 0;
            string profile = SaveManager.Profile;
            var settingsField = typeof(KnightArmorSettings).GetField("instance", Any);
            void OnComplete() => completed++;
            void OnEquip(KnightArmorSettings.Piece p) => equipped++;
            try
            {
                SaveManager.Profile = Profile;
                if (Directory.Exists(SaveManager.SaveFolder)) Directory.Delete(SaveManager.SaveFolder, true);
                scene = EditorSceneManager.NewPreviewScene();
                real = KnightArmorSettings.Instance;
                forced = Object.Instantiate(real);
                KnightArmor.Completed += OnComplete;
                KnightArmor.Equipped += OnEquip;
                Settings();
                Slots();
                OldSaves();
                Rolls();
                BadLuck();
                settingsField.SetValue(null, real);
                Players();
            }
            catch (Exception e) { Check("no exception", false, e.ToString()); }
            finally
            {
                settingsField.SetValue(null, real);
                KnightArmor.Completed -= OnComplete;
                KnightArmor.Equipped -= OnEquip;
                try { EndGame(); }
                catch (Exception e) { Check("ends clean", false, e.Message); }
                if (scene.IsValid()) EditorSceneManager.ClosePreviewScene(scene);
                if (forced != null) Object.DestroyImmediate(forced);
                if (SaveManager.Profile == Profile && Directory.Exists(SaveManager.SaveFolder)) Directory.Delete(SaveManager.SaveFolder, true);
                SaveManager.Profile = profile;
            }
            return $"[Knight Armor] Tests: {good} good, {bad} bad.\n{log}";
        }

        private static void Check(string what, bool ok, object more = null)
        {
            if (ok) good++;
            else bad++;
            log.AppendLine($"{(ok ? "ok  " : "BAD ")} {what}{(more != null ? " | " + more : "")}");
        }

        private static string Now =>
            $"{(KnightArmor.Found.Count == 0 ? "bare" : string.Join("+", KnightArmor.Found))} {KnightArmor.Armor:0.##}/{KnightArmor.MaxArmor:0.##}";

        private static void Is(string what, string want) => Check(what, Now == want, Now == want ? want : $"{Now}, wanted {want}");

        // --------------------------------------------------------------------------------------------- a game without a scene

        private static object Call(object on, Type type, string name, params object[] with) =>
            type.GetMethod(name, Any).Invoke(on, with);

        // The game starts anew: nothing in memory, the start menu asks for a slot.
        private static void StartGame()
        {
            EndGame();
            foreach (var type in new[] { typeof(SaveManager), typeof(Unlocks), typeof(Checkpoints), typeof(PlayerBoosts), typeof(Game.Adventure.AdventureRun), typeof(KnightArmor) })
                Call(null, type, "ResetStatics");
            SaveManager.Profile = Profile;
            LoadScene();
        }

        // The scene is loaded (again): a new Save Manager; a slot being played goes on by itself, as in the game.
        private static void LoadScene()
        {
            if (saves != null)
            {
                Call(saves, typeof(SaveManager), "OnDestroy");
                Object.DestroyImmediate(saves.gameObject);
            }
            var go = new GameObject("Armor Test Saves");
            SceneManager.MoveGameObjectToScene(go, scene);
            var pocket = go.AddComponent<PlayerInventory>();
            saves = go.AddComponent<SaveManager>();
            typeof(SaveManager).GetField("inventory", Any).SetValue(saves, pocket);
            Call(saves, typeof(SaveManager), "Awake");
            if (SaveManager.CurrentSlot > 0) Call(saves, typeof(SaveManager), "ReadSlot", SaveManager.CurrentSlot);
        }

        private static void EndGame()
        {
            if (saves == null) return;
            Call(saves, typeof(SaveManager), "OnDestroy");
            Object.DestroyImmediate(saves.gameObject);
            saves = null;
        }

        private static void Play(int slot)
        {
            if (!SaveManager.ChooseSlot(slot)) Check($"slot {slot} can be played", false);
        }

        private static void SwitchTo(int slot)
        {
            Check($"switch to slot {slot}", saves.SaveAndLetGo(80f));
            LoadScene();
            saves.ForgetProgress();
            Play(slot);
        }

        // Closed and started again in the same slot.
        private static void Reload(int slot)
        {
            saves.SaveIfChanged();
            StartGame();
            Play(slot);
        }

        private static void EmptyFolder()
        {
            if (SaveManager.Profile != Profile) throw new InvalidOperationException("not the test's own save folder");
            Directory.CreateDirectory(SaveManager.SaveFolder);
            foreach (string f in Directory.GetFiles(SaveManager.SaveFolder)) File.Delete(f);
        }

        private static string File1(int slot) => File.ReadAllText(SaveManager.SlotPath(slot));

        // ------------------------------------------------------------------------------------------------ the settings

        private static void Settings()
        {
            string numbers = string.Join(", ", real.Pieces.Select(p => $"{p.id} {p.armor:0}+{p.points:0} {p.stat}"));
            Check("the four pieces have pickups", real.Pieces.Length == 4 && real.Pieces.All(p => p.pickup != null), numbers);
            Check("50 armor and 5 points in all (the permanent numbers)", Mathf.Approximately(real.Pieces.Sum(p => p.armor), 50f) && Mathf.Approximately(real.Pieces.Sum(p => p.points), 5f));
            foreach (var (size, armor) in new[] { ("Small", 5f), ("Large", 15f), ("Secret", 25f) })
                Check($"the {size} crystal gives {armor:0}", real.FindMend(size) is { } m && m.pickup != null && Mathf.Approximately(m.armor, armor));
        }

        // ------------------------------------------------------------------------------------------------ the slots

        private static void Slots()
        {
            StartGame();
            Check("nothing before a slot is picked", KnightArmor.WhyNot != null && !KnightArmor.Equip("Helmet") && Now == "bare 0/0", KnightArmor.WhyNot);
            Play(1);
            Is("fresh slot 1 is bare", "bare 0/0");
            KnightArmor.Room = KnightArmorHunt.Storage;
            KnightArmor.Hunt.dry = 4;
            equipped = 0;
            Check("the helmet is put on", KnightArmor.Equip("Helmet"));
            Is("... and is whole", "Helmet 10/10");
            Check("... only once", !KnightArmor.Equip("Helmet") && equipped == 1 && Now == "Helmet 10/10");
            Check("... in the save at once", File1(1).Contains("\"Armor_Helmet\"") && SaveManager.SlotSummary(1).HasSave);
            Check("... the dry rooms start over", KnightArmor.Hunt.dry == 0 && KnightArmor.Hunt.done.Contains(KnightArmorHunt.Storage));
            Check("... its stat counts", Mathf.Approximately(KnightArmor.PointsFor(Stat.Toughness), 1f));
            Check("a hit of 4 is taken whole", Mathf.Approximately(KnightArmor.Absorb(4f), 0f) && Now == "Helmet 6/10", Now);
            Check("a hit asks for a save, but writes none", (bool)typeof(SaveManager).GetField("dirty", Any).GetValue(saves) && File1(1).Contains("\"armorLeft\": 10.0"));
            Checkpoints.UseRevive();
            Is("a revive keeps what's left", "Helmet 6/10");
            Checkpoints.Reach("CP 2.5 - BR");
            Is("so does a new room", "Helmet 6/10");
            LoadScene();
            Is("and the scene loaded again", "Helmet 6/10");
            Reload(1);
            Is("and the game started again", "Helmet 6/10");
            Check("a hit of 9 goes through by 3", Mathf.Approximately(KnightArmor.Absorb(9f), 3f) && Now == "Helmet 0/10", Now);
            Check("broken, its stat still counts", Mathf.Approximately(KnightArmor.PointsFor(Stat.Toughness), 1f));
            Reload(1);
            Is("broken stays broken", "Helmet 0/10");

            // The coins are in the air: closing the game now is a game over.
            Checkpoints.StartDying();
            Check("down: no piece can be put on", !KnightArmor.Equip("Boots"));
            string dying = File1(1);
            Check("down: the save still owns the helmet", dying.Contains("\"Armor_Helmet\""));
            Checkpoints.StopDying();
            Is("up again: as it was", "Helmet 0/10");
            Checkpoints.StartDying();
            StartGame();
            Play(1);
            Is("closed while down: a new Adventure, whole", "Helmet 10/10");
            KnightArmor.Absorb(7f);
            Checkpoints.GameOver();
            Is("a game over: owned and whole", "Helmet 10/10");
            Check("... no piece can be put on till the new run is there", !KnightArmor.Equip("Boots"));
            Checkpoints.Die();
            Reload(1);
            Is("... and after the game started again", "Helmet 10/10");
            KnightArmor.Absorb(10f);
            Check("3/10 and the Chest is 23/30: 0 + 3", KnightArmor.Repair(3f) && KnightArmor.Equip("Chest") && Now == "Helmet+Chest 23/30", Now);

            SwitchTo(2);
            Is("slot 2 is bare", "bare 0/0");
            Check("... and knows nothing of slot 1", KnightArmor.Hunt.dry == 0 && KnightArmor.Hunt.waiting.Count == 0 && !Unlocks.Has("Armor_Helmet"));
            KnightArmor.Equip("Boots");
            KnightArmor.Hunt.waiting.Add("Bracers");
            KnightArmor.Hunt.dry = 7;
            KnightArmor.Absorb(1f);
            SwitchTo(1);
            Is("back in slot 1", "Helmet+Chest 23/30");
            Check("... nothing of slot 2 waits here", KnightArmor.Hunt.waiting.Count == 0 && KnightArmor.Hunt.dry == 0 && !Unlocks.Has("Armor_Boots"));
            SwitchTo(2);
            Is("slot 2 again", "Boots 9/10");
            Check("... with what waited there", KnightArmor.Hunt.waiting.Contains("Bracers") && KnightArmor.Hunt.dry == 7);
            SwitchTo(1);
            Check("slot 2 is deleted", SaveManager.DeleteSlot(2) && !SaveManager.SlotSummary(2).HasSave);
            Is("... slot 1 keeps its own", "Helmet+Chest 23/30");
            SwitchTo(2);
            Is("... slot 2 is bare again", "bare 0/0");
            Check("... and nothing waits", KnightArmor.Hunt.waiting.Count == 0 && KnightArmor.Hunt.dry == 0);
            KnightArmor.Equip("Bracers");
            SwitchTo(1);
            saves.ResetProgress();
            Is("Reset Progress in slot 1", "bare 0/0");
            LoadScene();
            Play(1);
            Is("... played again: bare", "bare 0/0");
            Check("... no key left", !Unlocks.ToSaveData().Any(k => k.StartsWith("Armor_")) && !File1(1).Contains("Armor_"));
            SwitchTo(2);
            Is("... slot 2 keeps its own", "Bracers 10/10");

            // The whole set.
            completed = 0;
            KnightArmor.Equip("Helmet");
            KnightArmor.Equip("Chest");
            KnightArmor.Absorb(33f);
            Is("three pieces, 7 left", "Helmet+Chest+Bracers 7/40");
            KnightArmor.Equip("Boots");
            Is("the fourth makes all of it whole", "Helmet+Chest+Bracers+Boots 50/50");
            Check("... with one celebration", completed == 1, completed);
            Check("points 1, 1, 1, 2", new[] { Stat.Toughness, Stat.MaxHealth, Stat.FistSize, Stat.MoveSpeed }.Select(KnightArmor.PointsFor).SequenceEqual(new[] { 1f, 1f, 1f, 2f }));
            Check("nothing to mend at 50", !KnightArmor.Repair(5f) && Now.EndsWith("50/50"));
            KnightArmor.Absorb(1f);
            Check("at 49 a crystal of 5 fills it to 50", KnightArmor.Repair(5f) && Now.EndsWith("50/50"), Now);
            KnightArmor.Absorb(200f);
            Check("at 0 a crystal of 15 gives 15", KnightArmor.Repair(15f) && Now.EndsWith("15/50"), Now);
            Reload(2);
            Check("read again: 15 of 50, no second celebration", Now.EndsWith("15/50") && completed == 1, Now);
            Checkpoints.StartNewRun();
            Check("a new Adventure: 50 of 50, no second celebration", Now.EndsWith("50/50") && completed == 1, Now);

            // Practice neither gives nor takes.
            KnightArmor.Absorb(10f);
            SwitchTo(3);
            KnightArmor.Equip("Helmet");
            string before = saves.Snapshot();
            Call(null, typeof(Game.Bonus.Practice), "Begin");
            try
            {
                Check("practice: no piece, no wear, no mending",
                    !KnightArmor.Equip("Boots") && Mathf.Approximately(KnightArmor.Absorb(5f), 5f) && !KnightArmor.Repair(5f) && Now == "Helmet 10/10", $"{KnightArmor.WhyNot}: {Now}");
            }
            finally { Call(null, typeof(Game.Bonus.Practice), "End"); }
            Check("practice: the slot is exactly as it was", saves.Snapshot() == before);

            // The disk says no: tried again later, and the piece is there.
            using (new FileStream(SaveManager.SlotPath(3), FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                Check("the file can't be written: the piece is put on all the same", KnightArmor.Equip("Boots") && Now == "Helmet+Boots 20/20", Now);
            Check("... and is written the next time", (bool)typeof(SaveManager).GetField("dirty", Any).GetValue(saves) && saves.SaveNow() && File1(3).Contains("Armor_Boots"));
            Reload(3);
            Is("... for good", "Helmet+Boots 20/20");
        }

        // ------------------------------------------------------------------------------------------------ saves from before

        private static string Old(string checkpoint, string armor, string left, string unlocks = "\"Cube_1\"", string more = "") =>
            "{\"version\":1,\"savedAtUtc\":\"2026-12-27T10:00:00Z\",\"unlocks\":[" + unlocks + "],\"slotId\":\"old\",\"tutorialsKept\":true," +
            "\"checkpoint\":{\"checkpoint\":\"" + checkpoint + "\",\"revivesLeft\":1,\"armor\":\"" + armor + "\"" + (left != null ? ",\"armorLeft\":" + left : "") + "}" + more + "}";

        private static void OldSaves()
        {
            foreach (var (what, text, want) in new[]
                     {
                         ("no armor", Old("CP Bedroom", "", "0.0"), "bare 0/0"),
                         ("Helmet and Chest at 20 of 40", Old("CP 2.5 - BR", "Helmet,Chest", "20.0"), "Helmet+Chest 15/30"),
                         ("broken", Old("CP 2.5 - BR", "Helmet,Chest", "0.0"), "Helmet+Chest 0/30"),
                         ("all four, whole", Old("CP Rooftop", "Boots,Chest,Helmet,Bracers", "70.0"), "Helmet+Chest+Bracers+Boots 50/50"),
                         ("all four, 7 of 70", Old("CP Rooftop", "Helmet,Chest,Bracers,Boots", "7.0"), "Helmet+Chest+Bracers+Boots 5/50"),
                         ("left at the boss, 10 of 40", Old("CP Boss", "Helmet,Chest", "10.0"), "Helmet+Chest 30/30"),
                         ("no number (whole)", Old("CP LivingRoom", "Boots", null), "Boots 10/10"),
                         ("a number below 0 (whole)", Old("CP LivingRoom", "Boots", "-1.0"), "Boots 10/10"),
                         ("too big a number", Old("CP LivingRoom", "Boots", "999.0"), "Boots 10/10"),
                         ("twice, spaces, unknown names and weapons", Old("CP LivingRoom", "Boots, Boots,Crown,Weapon:0,", "7.5"), "Boots 5/10"),
                         ("her things come along", Old("CP LivingRoom", "Keepsake:1,Helmet", "15.0"), "Helmet+Keepsake:1 10/10"),
                         ("keys and an old list together", Old("CP LivingRoom", "Boots", "15.0", "\"Armor_Helmet\",\"Cube_1\""), "Helmet+Boots 20/20"),
                     })
            {
                StartGame();
                EmptyFolder();
                File.WriteAllText(SaveManager.SlotPath(1), text);
                completed = equipped = 0;
                // Read, but the game ends before anything is written: the next time it's the old save again.
                Call(null, typeof(SaveManager), "HoldSaves");
                Play(1);
                Is("old save, " + what, want);
                Check("... nothing was written yet", File.ReadAllText(SaveManager.SlotPath(1)) == text);
                StartGame();
                Play(1);
                Is("... read again, now for good", want);
                Reload(1);
                Is("... and a second time from the new save", want);
                Check("... its other unlocks are there, no celebration, no piece counted as found",
                    Unlocks.Has("Cube_1") && completed == 0 && equipped == 0);
            }

            // Reset, and an old list left in a file by mistake: it brings nothing back.
            StartGame();
            File.WriteAllText(SaveManager.SlotPath(1), Old("CP LivingRoom", "Helmet,Boots", "5.0", "\"Cube_1\"", ",\"armor\":{\"version\":1}"));
            Play(1);
            Is("a new save's own list is no longer read as pieces", "bare 0/0");

            // A full set, then hits: the celebration doesn't come with a later piece or load either.
            StartGame();
            EmptyFolder();
        }

        // ------------------------------------------------------------------------------------------------ the rolls

        private static void Set(KnightArmorSettings on, string field, float value)
        {
            var so = new SerializedObject(on);
            var p = so.FindProperty(field);
            if (p.propertyType == SerializedPropertyType.Integer) p.intValue = Mathf.RoundToInt(value);
            else p.floatValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static KnightArmorHider MakeHider()
        {
            var go = new GameObject("Armor Test Hider");
            SceneManager.MoveGameObjectToScene(go, scene);
            var hider = go.AddComponent<KnightArmorHider>();
            Call(hider, typeof(KnightArmorHider), "Awake");
            return hider;
        }

        private static void Gone(KnightArmorHider hider)
        {
            Call(hider, typeof(KnightArmorHider), "OnDestroy");
            Object.DestroyImmediate(hider.gameObject);
        }

        private static KnightArmorChest MakeChest()
        {
            var go = new GameObject("Armor Test Chest");
            SceneManager.MoveGameObjectToScene(go, scene);
            return go.AddComponent<KnightArmorChest>();
        }

        private static Dictionary<Object, string> HiddenIn(KnightArmorHider hider) =>
            (Dictionary<Object, string>)typeof(KnightArmorHider).GetField("hidden", Any).GetValue(hider);

        // A room's furniture has come: this many things, and the batch closes.
        private static void Furnish(KnightArmorHider hider, int things)
        {
            var batch = (List<EnemyHitDamage>)typeof(KnightArmorHider).GetField("batch", Any).GetValue(hider);
            for (int i = 0; i < things; i++)
            {
                var go = new GameObject("Armor Test Box " + i);
                SceneManager.MoveGameObjectToScene(go, scene);
                go.SetActive(false);
                var hit = go.AddComponent<EnemyHitDamage>();
                go.SetActive(true);
                batch.Add(hit);
            }
            Call(hider, typeof(KnightArmorHider), "CloseBatch");
        }

        private static void Rolls()
        {
            var settingsField = typeof(KnightArmorSettings).GetField("instance", Any);
            settingsField.SetValue(null, forced);
            foreach (string chance in new[] { "roomChance", "chestChance", "secretRoomChance", "miniBossChance", "fatPumpkinChance", "finalBossChance" }) Set(forced, chance, 1f);
            Set(forced, "weaponRoomChance", 0f);
            string[] ids = { "Helmet", "Chest", "Bracers", "Boots" };
            foreach (int owned in new[] { 0, 1, 3, 4 })
            {
                StartGame();
                EmptyFolder();
                Play(1);
                for (int i = 0; i < owned; i++) KnightArmor.Equip(ids[i]);
                var hider = MakeHider();
                int wrong = 0;
                var seen = new HashSet<string>();
                // Every source, over many runs. What's owned never comes.
                for (int run = 0; run < 60; run++)
                {
                    KnightArmor.Hunt.waiting.Clear();
                    KnightArmor.NewRun();
                    foreach (string state in new[] { "2 - The BR", "2.5 - BR", "3 - LivingRoom", "Scale LR", "Rooftop_ON" })
                    {
                        hider.Enter(state);
                        if (run % 2 == 0) Furnish(hider, 4);
                        var chest = MakeChest();
                        hider.ChestAppeared(chest);
                        var room = MakeChest();
                        hider.SecretPumpkinUp(room, room.transform);
                        foreach (string item in HiddenIn(hider).Values)
                        {
                            seen.Add(item);
                            if (owned == 4 ? !item.StartsWith("Mend:") : KnightArmor.Has(item) || KnightArmor.Hunt.waiting.Count(w => w == item) != 1) wrong++;
                        }
                        if (HiddenIn(hider).Values.Count(v => !v.StartsWith("Mend:")) != HiddenIn(hider).Values.Where(v => !v.StartsWith("Mend:")).Distinct().Count()) wrong++;
                    }
                }
                Check($"{owned} owned: only what's missing comes, each once at a time", wrong == 0 && seen.Count > 0 && (owned == 4 || seen.SetEquals(ids.Skip(owned))), string.Join(", ", seen));
                Gone(hider);
            }

            // One a room, a secret room its own, and no second roll.
            StartGame();
            EmptyFolder();
            Play(1);
            var h = MakeHider();
            h.Enter("2.5 - BR");
            Furnish(h, 3);
            Check("three things are no room's set", HiddenIn(h).Count == 0);
            Furnish(h, 4);
            Check("furniture: one piece", HiddenIn(h).Count == 1);
            var c = MakeChest();
            h.ChestAppeared(c);
            Check("the room's chest: no second one", HiddenIn(h).Count == 1);
            var s = MakeChest();
            h.SecretPumpkinUp(s, s.transform);
            Check("the secret room: one of its own", HiddenIn(h).Count == 2);
            string first = HiddenIn(h).First().Value;
            h.SecretPumpkinGone(s);
            Reload(1);
            Check("the save read again: both still wait", KnightArmor.Hunt.waiting.Count == 2 && KnightArmor.Hunt.rolled.Contains("Bedroom:Furniture"), string.Join(", ", KnightArmor.Hunt.waiting));
            Set(forced, "roomChance", 0f);
            Set(forced, "chestChance", 0f);
            Set(forced, "secretRoomChance", 0f);
            h.Enter("2.5 - BR");
            Furnish(h, 5);
            Check("one of them hides again without a roll", HiddenIn(h).Count == 1);
            h.Enter("3 - LivingRoom");
            c = MakeChest();
            h.ChestAppeared(c);
            Check("the other in the next room's chest", HiddenIn(h).Count == 2 && HiddenIn(h).ContainsKey(c));
            Check("putting one on takes it off the list", KnightArmor.Equip(first, KnightArmor.Room) && !KnightArmor.Hunt.waiting.Contains(first) && KnightArmor.Hunt.waiting.Count == 1);
            h.Enter("Clean for Path 1");
            Check("a gate is no room", KnightArmor.Room == "");
            KnightArmor.NewRun();
            Set(forced, "roomChance", 1f);
            Set(forced, "chestChance", 1f);
            h.Enter("Path 1 ON");
            Furnish(h, 6);
            h.ChestAppeared(MakeChest());
            Check("... and hides nothing", HiddenIn(h).Count == 0);
            Gone(h);

            // A roll is a roll: the same source of a room can't be asked twice in a run.
            var hunt = new KnightArmorHunt();
            Check("a room's furniture rolls once a run", hunt.Roll(forced, KnightArmorHunt.Source.Furniture, "Storage", 0f) && !hunt.Roll(forced, KnightArmorHunt.Source.Furniture, "Storage", 0f));
            hunt.NewRun();
            Check("... and again in the next run", hunt.Roll(forced, KnightArmorHunt.Source.Furniture, "Storage", 0f));
        }

        // ------------------------------------------------------------------------------------------------ bad luck

        private static void BadLuck()
        {
            var settingsField = typeof(KnightArmorSettings).GetField("instance", Any);
            settingsField.SetValue(null, real);
            var hunt = new KnightArmorHunt();
            (float f, float c, float s, float m, float p, float b) At(int dry)
            {
                hunt.dry = dry;
                float C(KnightArmorHunt.Source x) => hunt.Chance(real, x);
                return (C(KnightArmorHunt.Source.Furniture), C(KnightArmorHunt.Source.Chest), C(KnightArmorHunt.Source.Secret), C(KnightArmorHunt.Source.MiniBoss), C(KnightArmorHunt.Source.FatPumpkin), C(KnightArmorHunt.Source.FinalBoss));
            }
            // (Either of the two tables: Armor Chances, Slower or Before.)
            var now = KnightArmorMenu.Slower.Are(real) ? KnightArmorMenu.Slower : KnightArmorMenu.Before;
            Check("the chances are one of the two tables", now.Are(real), now.name);
            Check("0 to 5 dry rooms", At(0) == (0.08f, now.chest, now.secret, now.miniBoss, 0.03f, now.boss) && At(5) == At(0), At(5));
            Check("6 to 9", At(6) == (0.16f, 0.2f, now.secret, now.miniBoss, 0.03f, now.boss) && At(9) == At(6), At(6));
            Check("10: a chest or the last boss for sure", At(10) == (0.16f, 1f, now.secret, now.miniBoss, 0.03f, 1f), At(10));

            // Counted by the states of the game's flow, once a room.
            StartGame();
            EmptyFolder();
            Play(1);
            var hider = MakeHider();
            string[] run =
            {
                "Walk Tuttorial", "2 - The BR", "MiniBR_MagicTable", "Mini Enemy", "Green Path - Storage", "Clean Mini", "2.5 - BR", "BR_Stuffs", "Enemy1 - Wait",
                "Green Path - Bedroom", "Clean Enemy 1", "3 - LivingRoom", "Enemy2 - Wait", "Green Path - Living Room", "Clean Enemy 2", "Scale LR", "Enemy 3 Stuffs",
                "Green Path - Playroom", "Clean Enemy 3", "Rooftop_ON", "Whack 6", "Whack 7", "Damage The Lid", "clean it", "BOSS", "Thank For Playing", "clean all",
            };
            void Go(int from, int to) { for (int i = from; i <= to; i++) hider.Enter(run[i]); }
            Go(0, 3);
            Check("in the first room: none yet", KnightArmor.Hunt.dry == 0);
            Go(4, 5);
            Check("it's finished: 1, once", KnightArmor.Hunt.dry == 1, KnightArmor.Hunt.dry);
            hider.Enter("Mini Enemy");
            hider.Enter("Green Path - Storage");
            Check("the same room again: still 1", KnightArmor.Hunt.dry == 1);
            Go(6, run.Length - 1);
            Check("a whole Adventure: 4", KnightArmor.Hunt.dry == 4, KnightArmor.Hunt.dry);
            Checkpoints.StartNewRun();
            Check("kept in the next run", KnightArmor.Hunt.dry == 4 && KnightArmor.Hunt.done.Count == 0);
            Go(0, 4);
            Check("5: base chances", KnightArmor.Hunt.dry == 5 && Mathf.Approximately(KnightArmor.Hunt.Chance(real, KnightArmorHunt.Source.Furniture), 0.08f));
            Go(5, 9);
            Check("6: more often", KnightArmor.Hunt.dry == 6 && Mathf.Approximately(KnightArmor.Hunt.Chance(real, KnightArmorHunt.Source.Furniture), 0.16f));
            Reload(1);
            Check("read again: 6", KnightArmor.Hunt.dry == 6);
            Checkpoints.GameOver();
            Checkpoints.Die();
            Check("a game over: 6", KnightArmor.Hunt.dry == 6);
            Go(0, 14);
            Check("9: nothing sure yet", KnightArmor.Hunt.dry == 9 && !KnightArmor.Hunt.Sure(real), KnightArmor.Hunt.dry);
            Go(15, 18);
            Check("10: sure", KnightArmor.Hunt.dry == 10 && KnightArmor.Hunt.Sure(real));
            KnightArmor.NewRun();
            Go(0, 4);
            Check("no more than 10", KnightArmor.Hunt.dry == 10);
            hider.Enter("2.5 - BR");
            var chest = MakeChest();
            hider.ChestAppeared(chest);
            string sure = HiddenIn(hider).TryGetValue(chest, out string got) ? got : null;
            Check("the next chest holds one", sure != null && KnightArmor.IsMissing(sure), sure);
            // Missed: the room goes on, and it comes again, the same one, no second.
            Object.DestroyImmediate(chest.gameObject);
            Call(hider, typeof(KnightArmorHider), "Scan", 0f);
            hider.Enter("3 - LivingRoom");
            chest = MakeChest();
            hider.ChestAppeared(chest);
            Check("missed: the same one in the next chest", HiddenIn(hider).TryGetValue(chest, out got) && got == sure && KnightArmor.Hunt.waiting.Count == 1 && KnightArmor.Hunt.Sure(real), got);
            Object.DestroyImmediate(chest.gameObject);
            Call(hider, typeof(KnightArmorHider), "Scan", 0f);
            Reload(1);
            hider.Enter("Scale LR");
            Furnish(hider, 5);
            Check("read again: it hides in the furniture", HiddenIn(hider).Count == 1 && HiddenIn(hider).Values.First() == sure);
            chest = MakeChest();
            hider.ChestAppeared(chest);
            Check("still there when the chest comes: it's in the chest now, no second one", HiddenIn(hider).Count == 1 && HiddenIn(hider).ContainsKey(chest) && KnightArmor.Hunt.waiting.Count == 1);
            Check("put on: the count starts over", KnightArmor.Equip(sure, KnightArmor.Room) && KnightArmor.Hunt.dry == 0 && KnightArmor.Hunt.waiting.Count == 0);
            hider.Enter("Green Path - Playroom");
            Check("... and its own room isn't a dry one", KnightArmor.Hunt.dry == 0, KnightArmor.Hunt.dry);
            Call(null, typeof(Game.Bonus.Practice), "Begin");
            try
            {
                hider.Enter("2 - The BR");
                hider.Enter("Green Path - Storage");
                Check("practice counts nothing", KnightArmor.Hunt.dry == 0);
            }
            finally { Call(null, typeof(Game.Bonus.Practice), "End"); }
            Gone(hider);
        }

        // ------------------------------------------------------------------------------------------------ many players

        /// <summary>How a player plays, for the simulation.</summary>
        private struct Player
        {
            public string name;
            // How often a room is won (else the Adventure ends there), and the last boss.
            public float room, boss;
            // How often a hidden piece is found: in furniture (most is broken), out of a chest or an enemy.
            public float finds, takes;
            // How often each of the two secret rooms (Bedroom, Living Room) is opened.
            public float secret;
        }

        // Last: Adventures from the third piece to the fourth. Longest: the most of them between any two pieces.
        private static int Campaign(System.Random luck, Player p, KnightArmorSettings real, out int rooms, out int last, out int longest)
        {
            int run = 0, had = 0, since = 1, most = 0, wait = 0;
            // (Counted from the Adventure the piece before was found in.)
            void Count(int owns)
            {
                while (had < owns)
                {
                    had++;
                    wait = run - since;
                    most = Mathf.Max(most, wait);
                    since = run;
                }
            }
            int all = Campaign(luck, p, real, out rooms, n => run = n, Count);
            last = wait;
            longest = most;
            return all;
        }

        private static int Campaign(System.Random luck, Player p, KnightArmorSettings real, out int rooms, Action<int> starts, Action<int> owns)
        {
            var hunt = new KnightArmorHunt();
            var owned = new HashSet<string>();
            var ids = real.Pieces.Select(x => x.id).ToList();
            rooms = 0;
            float R() => (float)luck.NextDouble();
            for (int adventure = 1; adventure <= 400; adventure++)
            {
                hunt.NewRun();
                starts(adventure);
                foreach (string room in new[] { KnightArmorHunt.Storage, KnightArmorHunt.Bedroom, KnightArmorHunt.LivingRoom, KnightArmorHunt.Playroom, KnightArmorHunt.Rooftop })
                {
                    int lying = 0;
                    // Wins a piece here, or takes one that waits; found by this much.
                    bool Give(KnightArmorHunt.Source source, float found, bool waitingToo)
                    {
                        string place = KnightArmorHunt.PlaceOf(room, source);
                        if (!hunt.HasSpace(real, place, place == room ? lying : 0)) return false;
                        string item = waitingToo && hunt.waiting.Count > 0 ? hunt.waiting[0] : null;
                        if (item == null)
                        {
                            if (!hunt.Roll(real, source, room, R())) return false;
                            var missing = ids.Where(i => !owned.Contains(i) && !hunt.waiting.Contains(i)).ToList();
                            if (missing.Count == 0) return false;
                            item = missing[luck.Next(missing.Count)];
                            hunt.waiting.Add(item);
                        }
                        if (R() < found)
                        {
                            owned.Add(item);
                            owns(owned.Count);
                            hunt.PutOn(item, place, room);
                            return true;
                        }
                        // For sure, and it wasn't found: it's in the chest instead (the game does the same).
                        if (place == room && !(source == KnightArmorHunt.Source.Furniture && hunt.Sure(real))) lying++;
                        return false;
                    }
                    bool rooftop = room == KnightArmorHunt.Rooftop;
                    bool won = R() < p.room;
                    if (!rooftop) Give(KnightArmorHunt.Source.Furniture, p.finds, true);
                    if ((room == KnightArmorHunt.Bedroom || room == KnightArmorHunt.LivingRoom) && R() < p.secret) Give(KnightArmorHunt.Source.Secret, p.takes, true);
                    // (A fat pumpkin: about every other room.)
                    if (R() < 0.5f) Give(KnightArmorHunt.Source.FatPumpkin, p.takes, false);
                    if (!won) goto over;
                    if (!rooftop) Give(KnightArmorHunt.Source.MiniBoss, p.takes, false);
                    Give(KnightArmorHunt.Source.Chest, p.takes, true);
                    if (owned.Count == ids.Count) return adventure;
                    if (!rooftop) rooms++;
                    hunt.RoomDone(real, room, true);
                }
                if (R() < p.boss)
                {
                    string item = hunt.waiting.Count > 0 ? hunt.waiting[0] : null;
                    if (item == null && hunt.Roll(real, KnightArmorHunt.Source.FinalBoss, KnightArmorHunt.Boss, R()))
                    {
                        var missing = ids.Where(i => !owned.Contains(i)).ToList();
                        hunt.waiting.Add(item = missing[luck.Next(missing.Count)]);
                    }
                    if (item != null && R() < p.takes)
                    {
                        owned.Add(item);
                        owns(owned.Count);
                        hunt.PutOn(item, KnightArmorHunt.PlaceOf(KnightArmorHunt.Boss, KnightArmorHunt.Source.FinalBoss), KnightArmorHunt.Boss);
                    }
                }
                over:
                if (owned.Count == ids.Count) return adventure;
            }
            return 401;
        }

        private static void Players()
        {
            const int campaigns = 5000;
            var tried = Object.Instantiate(real);
            foreach (var table in new[] { KnightArmorMenu.Before, KnightArmorMenu.Slower })
            {
            table.Put(tried);
            log.AppendLine($"     Chances, {table.name}{(table.Are(real) ? " (the game's now)" : "")}: seed chest {table.chest}, mini boss {table.miniBoss}, secret room {table.secret}, last boss {table.boss}.");
            log.AppendLine($"     Adventures to the whole set, {campaigns} players each (4 main rooms with furniture, a mini boss and a seed chest, the rooftop " +
                           "with a chest, a fat pumpkin in every other room, 2 secret rooms):");
            foreach (var p in new[]
                     {
                         new Player { name = "always wins, looks well, no secret rooms", room = 1f, boss = 1f, finds = 0.8f, takes = 0.95f },
                         new Player { name = "always wins, looks well, half the secret rooms", room = 1f, boss = 1f, finds = 0.8f, takes = 0.95f, secret = 0.5f },
                         new Player { name = "typical (90% a room, boss 60%), no secret rooms", room = 0.9f, boss = 0.6f, finds = 0.7f, takes = 0.95f },
                         new Player { name = "typical (90% a room, boss 60%), half the secret rooms", room = 0.9f, boss = 0.6f, finds = 0.7f, takes = 0.95f, secret = 0.5f },
                         new Player { name = "typical, every secret room", room = 0.9f, boss = 0.6f, finds = 0.7f, takes = 0.95f, secret = 1f },
                         new Player { name = "new (75% a room, boss 30%), no secret rooms", room = 0.75f, boss = 0.3f, finds = 0.5f, takes = 0.9f },
                         new Player { name = "new, every secret room", room = 0.75f, boss = 0.3f, finds = 0.5f, takes = 0.9f, secret = 1f },
                     })
            {
                var luck = new System.Random(429);
                var all = new List<int>();
                var rooms = new List<int>();
                var lasts = new List<int>();
                var longest = new List<int>();
                for (int i = 0; i < campaigns; i++)
                {
                    all.Add(Campaign(luck, p, tried, out int r, out int last, out int most));
                    rooms.Add(r);
                    lasts.Add(last);
                    longest.Add(most);
                }
                all.Sort();
                rooms.Sort();
                lasts.Sort();
                longest.Sort();
                int At(List<int> list, float share) => list[Mathf.Min(list.Count - 1, (int)(list.Count * share))];
                log.AppendLine($"     {p.name}: median {At(all, 0.5f)}, 90% within {At(all, 0.9f)}, longest {all[all.Count - 1]} (won rooms: median {At(rooms, 0.5f)}, 90% {At(rooms, 0.9f)}); " +
                               $"after the third piece the last one takes {At(lasts, 0.5f)} more, 90% within {At(lasts, 0.9f)}, longest {lasts[lasts.Count - 1]}; the longest wait between two: {At(longest, 0.5f)}, 90% {At(longest, 0.9f)}");
                // (A piece at the latest every 10 won rooms and the next chest or two.)
                Check($"{p.name}: everyone gets there", all[all.Count - 1] <= 400);
            }
            }
            Object.DestroyImmediate(tried);
        }
    }
}
