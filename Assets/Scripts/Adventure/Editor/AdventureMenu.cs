using System.Linq;
using System.Text;
using Game.Adventure;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Adventure (docs/429-Adventure-and-Gates.md): the shorter Adventure and the replayable gates' one asset,
    /// Assets/Resources/Adventure Settings.asset. No scene, prefab or FSM is touched: the road is laid in memory as the game
    /// starts, so the switch here is the whole rollback.
    /// - Set Up Assets (re-runnable): fills the empty slots; what's in one, every number and every switch stay.
    /// - Off / Editor Only / Everyone: the switch.
    /// </summary>
    public static class AdventureMenu
    {
        private const string Tag = "[Adventure]";
        private const string Root = "Tools/429 Game/Adventure/";
        public const string AssetPath = "Assets/Resources/" + AdventureSettings.ResourceName + ".asset";
        private const string Sfx = "Assets/Audio/SFX/";
        private const string Clicks = "Assets/Audio/Kenney Audio/kenney_interface-sounds/Audio/";
        private const string Items = "Assets/Prefabs/Items/";
        private const string Fx = "Assets/Lana Studio/Hyper Casual FX/Prefabs/";

        [MenuItem(Root + "Open Settings", false, 0)]
        private static void Open()
        {
            Selection.activeObject = Load();
            EditorGUIUtility.PingObject(Selection.activeObject);
        }

        [MenuItem(Root + "Set Up Assets", false, 1)]
        private static void SetUpMenu() => SetUp();

        [MenuItem(Root + "Set Up Room Rewards", false, 2)]
        private static void SetUpRewardsMenu() => SetUpRewardsOnly();

        /// <summary>Only the rewards' empty slots (the chest's look, the six candies): nothing else in the asset is touched.</summary>
        public static string SetUpRewardsOnly()
        {
            var report = new StringBuilder(Tag + " Set Up Room Rewards:\n");
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log(report.Append("  not in Play mode.").ToString());
            var set = Load();
            SetUpRewards(set, report);
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssetIfDirty(set);
            return Log(report.ToString());
        }

        [MenuItem(Root + "Off (The Game As It Was)", false, 20)]
        public static void Off() => Switch(AdventureSettings.Availability.Off);

        [MenuItem(Root + "Editor Only", false, 21)]
        public static void EditorOnly() => Switch(AdventureSettings.Availability.EditorOnly);

        [MenuItem(Root + "Everyone (Builds Too)", false, 22)]
        public static void Everyone() => Switch(AdventureSettings.Availability.Everyone);

        private static void Switch(AdventureSettings.Availability to)
        {
            var set = Load();
            Undo.RecordObject(set, "Adventure " + to);
            set.where = to;
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssetIfDirty(set);
            Debug.Log($"{Tag} {to}. It counts from the next Play or build.");
        }

        private static AdventureSettings Load()
        {
            var set = AssetDatabase.LoadAssetAtPath<AdventureSettings>(AssetPath);
            if (set != null) return set;
            set = ScriptableObject.CreateInstance<AdventureSettings>();
            AssetDatabase.CreateAsset(set, AssetPath);
            return set;
        }

        public static string SetUp()
        {
            var report = new StringBuilder(Tag + " Set Up Assets:\n");
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log(report.Append("  not in Play mode.").ToString());
            var set = Load();

            var r = set.rooftop;
            Fill(ref r.finalSeed, Items + "Chest/Seed_Whack.prefab", report);
            Fill(ref r.seedLook, Items + "Chest/Seed_Whack.prefab", report);
            Fill(ref r.pieceLook, Items + "Chest/Seed_Bracer.prefab", report);
            Fill(ref r.pedestal, "Assets/Prefabs/PlayGround/PG_Concrete_Pillar.prefab", report);
            Fill(ref r.tree, Items + "Breakable/Pumpkin_Tree.prefab", report);
            Fill(ref r.pieceItem, "Assets/Data/Inventory/Items/Yellow_Seed.asset", report);
            Fill(ref r.puff, "Assets/Prefabs/Effects/Smoke/Smoke_Flash_Small_Puff_Green.prefab", report);
            Fill(ref r.riseSound, Sfx + "A_magical_glowing.wav", report);
            Fill(ref r.plantSound, Sfx + "A_gentle_miracle_sound_1.wav", report);

            var o = set.offers;
            if (o.list == null || o.list.Length == 0)
                o.list = new[]
                {
                    new AdventureSettings.Offer { round = "Bonus_Round", key = AdventureFlow.TowerKey, title = "TOTEM TOWER", line = "Punch the tower down, floor by floor.", time = "ABOUT 90 SECONDS", candies = 20 },
                    new AdventureSettings.Offer { round = "Sparring_Round", key = AdventureFlow.SparringKey, title = "SPARRING", line = "Box the pumpkin man.", time = "ABOUT 2 MINUTES", candies = 6 },
                    new AdventureSettings.Offer { round = "Whack_Round", key = AdventureFlow.WhackKey, title = "WHACK-A-PUMPKIN", line = "Hit the heads, not the skulls.", time = "ABOUT 1 MINUTE", candies = 15 },
                };
            foreach (var offer in o.list)
                Fill(ref offer.model, offer.key == AdventureFlow.TowerKey ? Items + "Breakable/Nesting_Pumpkin_3.prefab"
                    : offer.key == AdventureFlow.SparringKey ? "Assets/Prefabs/Bonus/Sparring/Pumpkin_Man.prefab" : "Assets/Prefabs/Bonus/Whack/Whack_Hammer.prefab", report);
            Fill(ref o.candy, "Assets/Data/Inventory/Items/Candy.asset", report);
            Fill(ref o.candyLook, Items + "Breakable/Candy_Box.prefab", report);
            Fill(ref o.paidSound, Sfx + "ka_ching.wav", report);

            var h = set.rest;
            // REST STOP is FIGHT ON now (2026-12-23, 429-Fight-On): the old words go, words the user wrote stay.
            if (string.IsNullOrEmpty(h.title) || h.title == "REST STOP") h.title = "FIGHT ON";
            if (string.IsNullOrEmpty(h.line) || h.line == "Nothing hunts you here. Lower your arms.") h.line = "Nothing hunts you here. Heal once, or fight on.";
            Fill(ref h.restLook, "Assets/Prefabs/BedRoom/Bedroom_Bed.prefab", report);
            Fill(ref h.healEffect, "Assets/Prefabs/Effects/Smoke/Smoke_Flash_Small_Puff_Green.prefab", report);
            Fill(ref h.healSound, Sfx + "health_sfx.wav", report);

            SetUpGates(set, report);
            SetUpRooms(set, report);
            SetUpRewards(set, report);
            SetUpGames(set, report);

            var b = set.boards;
            Fill(ref b.openSound, Sfx + "ui_menu_open.wav", report);
            Fill(ref b.pressSound, Clicks + "click_003.ogg", report);

            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            report.Append($"  the switch: {set.where}.");
            return Log(report.ToString());
        }

        // ------------------------------------------------------------------------------------------------ what rooms pay

        private const string ChestSource = Items + "Chest/Treasure_Chest_and_Seed.prefab";
        private const string ChestLook = Items + "Chest/Reward_Chest_Look.prefab";

        private static void SetUpRewards(AdventureSettings set, StringBuilder report)
        {
            var w = set.rewards;
            if (w.chestLook == null)
            {
                w.chestLook = MakeChestLook(report);
                if (w.chestLook != null) report.AppendLine("  + the reward chest's look: " + ChestLook);
            }
            // (Always the six in the game, never a retired one.)
            var six = Game.Inventory.CandyKinds.Paths.Select(AssetDatabase.LoadAssetAtPath<GameObject>).Where(c => c != null).ToArray();
            if (six.Length == Game.Inventory.CandyKinds.Numbers.Length && !six.SequenceEqual(w.candies ?? new GameObject[0]))
            {
                w.candies = six;
                report.AppendLine("  + the six candies to eat");
            }
        }

        // The seed chest's model with its lid's animation, and nothing else of it: no FSM, no seed, no colliders, no body, no
        // particles.
        private static GameObject MakeChestLook(StringBuilder report)
        {
            var made = AssetDatabase.LoadAssetAtPath<GameObject>(ChestLook);
            if (made != null) return made;
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(ChestSource);
            var lid = source != null ? source.GetComponentInChildren<Animator>(true) : null;
            if (lid == null)
            {
                report.AppendLine("  ! no chest with an Animator in " + ChestSource);
                return null;
            }
            var root = new GameObject("Reward_Chest_Look");
            var copy = Object.Instantiate(lid.gameObject, root.transform, false);
            copy.name = lid.name;
            copy.transform.localPosition = Vector3.zero;
            copy.SetActive(true);
            foreach (var t in copy.GetComponentsInChildren<Transform>(true).Reverse().ToArray())
            {
                if (t == null) continue;
                bool shows = t.GetComponentsInChildren<Renderer>(true).Any(r => r is MeshRenderer or SkinnedMeshRenderer);
                if (t != copy.transform && !shows && t.GetComponentsInParent<Animator>(true).Length > 0 && t.GetComponent<ParticleSystem>() != null)
                {
                    Object.DestroyImmediate(t.gameObject);
                    continue;
                }
                // (Twice: some can only go after what needs them.)
                for (int round = 0; round < 2; round++)
                    foreach (var part in t.GetComponents<Component>())
                        if (part != null && part is not (Transform or MeshFilter or MeshRenderer or SkinnedMeshRenderer or Animator)) Object.DestroyImmediate(part);
            }
            foreach (var r in copy.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            made = PrefabUtility.SaveAsPrefabAsset(root, ChestLook);
            Object.DestroyImmediate(root);
            return made;
        }

        // ------------------------------------------------------------------------------------------------ the gates

        private const string Kit = "Assets/Prefabs/BallValley/Kit/BallValley_Kit_";
        private const string Bonus = "Assets/Prefabs/Bonus/";
        private const string BedRoom = "Assets/Prefabs/BedRoom/";

        private static void SetUpGates(AdventureSettings set, StringBuilder report)
        {
            var g = set.gates;
            Fill(ref g.club, "Assets/Prefabs/Gates/Boxing_Gate.prefab", report);
            Fill(ref g.freeLook, BedRoom + "Bedroom_pumpkin_music_player.prefab", report);
            Fill(ref g.treeLook, Items + "Breakable/Pumpkin_Tree.prefab", report);
            Fill(ref g.homeLook, BedRoom + "Livingroom_WhaleCome_Matt.prefab", report);
            Fill(ref g.snowGround, "Assets/Themes/Christmas/Materials/Room_Snow_Floor_Mat_Xmas.mat", report);
            if (g.ground == null)
            {
                var green = Game.Bonus.StageTrials.I.runner.greenGround;
                if (green.Length > 0 && green[0].materials != null && green[0].materials.Length > 0) g.ground = green[0].materials[0];
            }

            Cards(ref g.challenges, report,
                (1, "DEFEND THE POT", "Cook the dishes. Keep the pot alive.", "5 SEED PIECES", "Assets/Prefabs/PlayGround/Recipe_Hat.prefab"),
                (2, "PUMPKIN BOXING", "Five men, then the Super Man.", "4, 6 OR 9 PIECES", Bonus + "Sparring/Pumpkin_Man.prefab"),
                (3, "RUN AND SNOOKER", "Pocket 15 balls before the field closes.", "5 SEED PIECES", Kit + "Giant_Jack_O_Lantern.prefab"));
            Cards(ref g.extras, report,
                (1, "SHOOTING SLIMES", "Bow against giants. You can die in there!", "+3 OR +6 PIECES", "Assets/Prefabs/Weapon/Magic_Bow.prefab"),
                (2, "SNOWMAN BRIDGE", "Cross while he looks away.", "+3 PIECES", Bonus + "Snowman_Rocket_Fist.prefab"),
                (3, "BOWLING", "Three rounds. Nothing to lose.", "UP TO +9 PIECES", "Assets/Prefabs/Bowling/Bowling_Ball.prefab"));

            // (The medals are first guesses: nobody has played for them yet.)
            Game_(set, report, "quick", 2, AdventureSettings.Kind.QuickFight, "QUICK FIGHT", "One man, one round.", "28 SECONDS", "POINTS", false, (15, 35, 60), Bonus + "Sparring/Pumpkin_Man.prefab", Bonus + "Sparring/Sparring_Round.prefab");
            Game_(set, report, "workout", 2, AdventureSettings.Kind.Workout, "WORKOUT", "Rounds, breaks, his temper: yours.", "AS LONG AS YOU LIKE", "POINTS", false, (0, 0, 0), BedRoom + "Livingroom_Clock_Tower.prefab", Bonus + "Sparring/Sparring_Round.prefab");
            Game_(set, report, "totem", 2, AdventureSettings.Kind.TotemTower, "TOTEM TOWER", "Punch it down, floor by floor.", "ABOUT 90 SECONDS", "POINTS", false, (30, 60, 100), Items + "Breakable/Nesting_Pumpkin_3.prefab", "Assets/Prefabs/Bases/Bonus_Round.prefab");
            Game_(set, report, "bridge", 2, AdventureSettings.Kind.SnowmanBridge, "SNOWMAN BRIDGE", "Cross while he looks away.", "ABOUT 2 MINUTES", "SECONDS LEFT", false, (1, 20, 45), Bonus + "Snowman_Rocket_Fist.prefab", Bonus + "Snowman_Bridge.prefab");
            Game_(set, report, "draw", 2, AdventureSettings.Kind.DrawOpponent, "DRAW YOUR OPPONENT", "Paint a face, then box it.", "THE PAINTING BOOTH", "", false, (0, 0, 0), Items + "Deco/Picture_Hang_1.prefab", null);

            Game_(set, report, "cooking", 1, AdventureSettings.Kind.Cooking, "COOKING", "Three dishes. Nobody attacks.", "ABOUT 2 MINUTES", "time", true, (180, 120, 75), "Assets/Prefabs/PlayGround/Recipe_Hat.prefab", "Assets/Prefabs/PlayGround/Fire_Woods_n_Cauldron.prefab");
            Game_(set, report, "slimes", 1, AdventureSettings.Kind.ShootingSlimes, "SHOOTING SLIMES", "Bow against the giants.", "ABOUT 90 SECONDS", "IN THE FACE", true, (6, 3, 0), "Assets/Prefabs/Weapon/Magic_Bow.prefab", Bonus + "Shooting_Slimes.prefab");
            Game_(set, report, "whack", 1, AdventureSettings.Kind.Whack, "WHACK-A-PUMPKIN", "Hit the heads, not the skulls.", "ABOUT 1 MINUTE", "HEADS", false, (25, 45, 70), Bonus + "Whack/Whack_Hammer.prefab", Bonus + "Whack/Whack_Round.prefab");
            Game_(set, report, "bees", 1, AdventureSettings.Kind.PaintBees, "PAINT BEES", "Dip the swatter, match the colour.", "ABOUT 90 SECONDS", "SWATTED", false, (15, 30, 45), Bonus + "Paint_Bucket.prefab", "Assets/Prefabs/Bases/Paint_Bees_Round.prefab");
            Game_(set, report, "barrels6", 1, AdventureSettings.Kind.Barrels6, "BARRELS", "Something is in them.", "ABOUT 2 MINUTES", "time", true, (180, 120, 80), BedRoom + "Wood_Barrel_1.prefab", null);
            Game_(set, report, "barrels7", 1, AdventureSettings.Kind.Barrels7, "MORE BARRELS", "Something worse is in them.", "ABOUT 3 MINUTES", "time", true, (240, 160, 110), BedRoom + "Wood_Barrel_6.prefab", null);

            Game_(set, report, "valley", 3, AdventureSettings.Kind.BallValley, "BALL VALLEY", "Pocket them before the field closes.", "ABOUT 4 MINUTES", "time", true, (270, 210, 150), Kit + "Giant_Jack_O_Lantern.prefab", "Assets/Prefabs/BallValley/Ball_Valley.prefab");
            Game_(set, report, "snooker", 3, AdventureSettings.Kind.PeacefulSnooker, "PEACEFUL SNOOKER", "No clock. Nobody hunts you.", "AS LONG AS YOU LIKE", "", false, (0, 0, 0), Kit + "Ball_Medium.prefab", "Assets/Prefabs/BallValley/Ball_Valley.prefab");
            Game_(set, report, "bowling", 3, AdventureSettings.Kind.Bowling, "BOWLING", "Three rounds, one to three lanes.", "ABOUT 3 MINUTES", "POINTS", false, (1, 3, 6), "Assets/Prefabs/Bowling/Bowling_Ball.prefab", "Assets/Prefabs/BallValley/Ball_Valley.prefab");
            Game_(set, report, "road", 3, AdventureSettings.Kind.BackRoad, "BACK ROAD", "Run. Don't look back.", "UNTIL HE HAS YOU", "POINTS", false, (300, 800, 1800), "Assets/Prefabs/Runner/Runner_Giant.prefab", null);
        }

        private static void Cards(ref AdventureSettings.Card[] slot, StringBuilder report, params (int gate, string title, string line, string gives, string model)[] want)
        {
            var list = (slot ?? new AdventureSettings.Card[0]).ToList();
            foreach (var w in want)
            {
                var card = list.Find(c => c.gate == w.gate);
                if (card == null) list.Add(card = new AdventureSettings.Card { gate = w.gate, title = w.title, line = w.line, gives = w.gives });
                Fill(ref card.model, w.model, report);
            }
            slot = list.ToArray();
        }

        // ------------------------------------------------------------------------------------------------ Free Play's own games

        private const string House = "Assets/Prefabs/PlayGround/House_Pieces/";

        private static void SetUpGames(AdventureSettings set, StringBuilder report)
        {
            var g = set.games;
            const string bowl = "Assets/Prefabs/Bowling/Kit/SlimeBowl_Kit_";
            Fill(ref g.bow, "Assets/Prefabs/Weapon/Magic_Bow.prefab", report);
            All(ref g.rings, report, bowl + "Rune_Ring_Blue.prefab", bowl + "Rune_Ring_Yellow.prefab", bowl + "Rune_Ring_Red.prefab");
            Fill(ref g.galleryPumpkin, Break + "Pumpkin_2.prefab", report);
            Fill(ref g.galleryGhost, "Assets/Prefabs/Enemies/PLAYGROUND/Ghost_Balloon_1.prefab", report);
            Fill(ref g.fairy, "Assets/Prefabs/Player/Fairy.prefab", report);
            All(ref g.bottles, report, Break + "Empty_Bottle_1.prefab", Break + "Empty_Bottle_2.prefab", Break + "Empty_Bottle_3.prefab");
            Fill(ref g.bullSound, Sfx + "Clear,_resonant_bell_1.wav", report);
            Fill(ref g.hitSound, Sfx + "pumpkin_get_hit_1.wav", report);
            Fill(ref g.ghostSound, Sfx + "Balloon_Pop.wav", report);
            Fill(ref g.oopsSound, Sfx + "fairy_oh_no.wav", report);
            All(ref g.glassSounds, report, Sfx + "glass_break_1.wav", Sfx + "glass_break_2.wav", Sfx + "glass_break_3.wav");
            Fill(ref g.puff, "Assets/Prefabs/Effects/Smoke/Smoke_Flash_Small_Puff.prefab", report);
            Fill(ref g.pot, House + "House_Magical_Pot.prefab", report);
            All(ref g.toss, report, Break + "Candy_1.prefab", Break + "Candy_2.prefab", Break + "Candy_4.prefab", Break + "Candy_7.prefab");
            Fill(ref g.potSound, Sfx + "bubble_pop_1.wav", report);
            All(ref g.stack, report, BedRoom + "Wood_Box.prefab", Break + "Paper_Box_2.prefab", Break + "Empty_Bottle_2.prefab", BedRoom + "Wood_Barrel.prefab", BedRoom + "LivingRoom_Stool.prefab",
                Break + "Paper_Box_3.prefab", BedRoom + "Bedroom_Bed_Stool.prefab", Break + "Empty_Bottle_4.prefab", Break + "Paper_Box_4.prefab");
            Fill(ref g.bomb, BedRoom + "Wood_Barrel.prefab", report);
            // (Its bang is the bad pumpkins': the same effects and sound.)
            var bang = AssetDatabase.LoadAssetAtPath<GameObject>(Break + "Bad_Pumpkin_3.prefab");
            if (bang != null && bang.TryGetComponent(out Game.Enemies.BombPumpkin like))
            {
                var from = new SerializedObject(like);
                if (g.bombSound == null) g.bombSound = from.FindProperty("bangSound").objectReferenceValue as AudioClip;
                if (g.bombEffects.Length == 0)
                {
                    var effects = from.FindProperty("effects");
                    g.bombEffects = new GameObject[effects.arraySize];
                    for (int i = 0; i < effects.arraySize; i++) g.bombEffects[i] = effects.GetArrayElementAtIndex(i).objectReferenceValue as GameObject;
                }
            }
            All(ref g.tools, report, "Assets/Prefabs/Weapon/Weapon_Baseball_Bat.prefab", "Assets/Prefabs/Weapon/Hammer_Tool.prefab");
            Fill(ref g.stackSound, Sfx + "stage_swap_poof_1.wav", report);
            if (g.rope == null) g.rope = set.powers.chainLine;
            Fill(ref g.bagSound, Sfx + "sofa_hit_1.wav", report);
            All(ref g.ouches, report, Sfx + "ouch_pumpkin_1.wav", Sfx + "ouch_pumpkin_2.wav", Sfx + "ouch_pumpkin_3.wav", Sfx + "ouch_pumpkin_4.wav");
            All(ref g.bagLaughs, report, Sfx + "laughing_pumpkin_1.wav", Sfx + "laughing_pumpkin_3.wav", Sfx + "pumpkin_laugh_2.wav", Sfx + "cute_laugh_2.wav");
            Fill(ref g.cue, "Assets/Prefabs/Weapon/Hammer_Broom.prefab", report);
            Fill(ref g.shelf, BedRoom + "Shelf_Hang_Wood.prefab", report);
            Fill(ref g.cup, House + "House_Stone_Pumpkin_2.prefab", report);
            Fill(ref g.pan, "Assets/Prefabs/Weapon/Weapon_Frying_Pan.prefab", report);
            Fill(ref g.panSound, Sfx + "Clear,_resonant_bell_2.wav", report);
            if (g.props.Length == 0)
            {
                var props = new System.Collections.Generic.List<AdventureSettings.Prop>();
                void Prop(int gate, string look, float x, float y, float z, float turn, float size)
                {
                    var p = new AdventureSettings.Prop { gate = gate, at = new Vector3(x, y, z), turn = turn, size = size };
                    Fill(ref p.look, look, report);
                    if (p.look != null) props.Add(p);
                }
                // The carnival, the boxing gym's training corner, the sports lodge.
                Prop(1, House + "House_Wood_Barrel_Jack.prefab", -1.7f, 0f, 1.7f, 160f, 0.95f);
                Prop(1, House + "House_pumpkin_bucket.prefab", 1.25f, 0f, 1.35f, 200f, 0.45f);
                Prop(1, House + "House_Parasol.prefab", 1.9f, 0f, 2.1f, 0f, 2.3f);
                Prop(2, House + "House_Stool.prefab", 1.3f, 0f, 1.4f, 20f, 0.55f);
                Prop(2, House + "House_pumpkin_music_player.prefab", -1.7f, 0f, 1.6f, 150f, 0.6f);
                Prop(2, Break + "pumpkin_bag.prefab", 1.9f, 0f, 1.9f, 200f, 0.6f);
                Prop(3, "Assets/Prefabs/PlayGround/PG_Bench.prefab", 1.8f, 0f, 1.9f, 200f, 1.4f);
                Prop(3, Kit + "Ball_Medium.prefab", -1.55f, 0f, 1.6f, 30f, 0.6f);
                Prop(3, bowl + "Slime_Pin.prefab", -1.05f, 0f, 1.85f, 180f, 0.6f);
                g.props = props.ToArray();
            }

            // (The medals are first guesses: nobody has played for them yet.)
            Game_(set, report, "archery", 1, AdventureSettings.Kind.Archery, "ARCHERY", "Rings that stand, slide or fly.", "A MINUTE, OR NO CLOCK", "POINTS", false, (60, 130, 220), "Assets/Prefabs/Weapon/Magic_Bow.prefab", null);
            Game_(set, report, "gallery", 1, AdventureSettings.Kind.Gallery, "SHOOTING GALLERY", "Hit everything. Not the Fairy!", "1 MINUTE", "POINTS", false, (80, 170, 280), "Assets/Prefabs/Enemies/PLAYGROUND/Ghost_Balloon_1.prefab", null);
            Game_(set, report, "toss", 1, AdventureSettings.Kind.KitchenToss, "KITCHEN TOSS", "Throw it in the pot that glows.", "1 MINUTE", "POINTS", false, (10, 25, 45), House + "House_Magical_Pot.prefab", null);
            Game_(set, report, "yard", 1, AdventureSettings.Kind.DestructionYard, "SMASH YARD", "Break it all. Stack it again.", "AS LONG AS YOU LIKE", "", false, (0, 0, 0), BedRoom + "Wood_Barrel.prefab", null);
            Game_(set, report, "punch", 2, AdventureSettings.Kind.JustPunch, "JUST PUNCH", "He hangs there. He laughs.", "AS LONG AS YOU LIKE", "GAME POINTS", false, (0, 0, 0), Bonus + "Sparring/Pumpkin_Man.prefab", Bonus + "Sparring/Pumpkin_Man.prefab");
        }

        // One game: added when its id isn't there yet; one that is keeps its words and numbers (only its empty slots are filled).
        private static void Game_(AdventureSettings set, StringBuilder report, string id, int gate, AdventureSettings.Kind kind, string title, string line,
            string time, string unit, bool lower, (int bronze, int silver, int gold) medals, string model, string prefab)
        {
            var a = System.Array.Find(set.gates.list, x => x.id == id);
            if (a == null)
            {
                a = new AdventureSettings.Activity
                {
                    id = id, gate = gate, kind = kind, title = title, line = line, time = time, unit = unit, lowerIsBetter = lower,
                    medals = new Vector3Int(medals.bronze, medals.silver, medals.gold),
                };
                set.gates.list = set.gates.list.Append(a).ToArray();
                report.AppendLine($"  Free Play: {title} (gate {gate})");
            }
            Fill(ref a.model, model, report);
            if (prefab != null) Fill(ref a.prefab, prefab, report);
        }

        // ------------------------------------------------------------------------------------------------ the rooms and the candies

        private const string Break = Items + "Breakable/";

        private static void SetUpRooms(AdventureSettings set, StringBuilder report)
        {
            var r = set.rooms;
            All(ref r.pumpkins, report, Break + "Pumpkin_1.prefab", Break + "Pumpkin_2.prefab", Break + "Pumpkin_4.prefab", Break + "Pumpkin_6.prefab");
            Fill(ref r.skullStuffs, Break + "Skull_Stuffs.prefab", report);
            Fill(ref r.skullChaos, Break + "Skull_Chaos.prefab", report);
            Fill(ref r.skullPumpkins, Break + "Skull_Pumpkin.prefab", report);
            Fill(ref r.puff, "Assets/Prefabs/Effects/Smoke/Smoke_Flash_Small_Puff.prefab", report);
            All(ref r.laughs, report, Sfx + "laughing_pumpkin_1.wav", Sfx + "laughing_pumpkin_2.wav", Sfx + "laughing_pumpkin_3.wav", Sfx + "laughing_pumpkin_4.wav", Sfx + "laughing_pumpkin_5.wav");
            Fill(ref r.hitSound, Sfx + "bubble_pop_1.wav", report);
            Fill(ref r.breakSound, Sfx + "Balloon_Pop.wav", report);
            Fill(ref r.wrongSound, Sfx + "cute_laugh.wav", report);
            All(ref r.boxes, report, Break + "Paper_Box_2.prefab", Break + "Paper_Box_3.prefab", Break + "Paper_Box_4.prefab");
            Fill(ref r.barrel, BedRoom + "Wood_Barrel.prefab", report);
            Fill(ref r.headLook, Break + "Pumpkin_2.prefab", report);
            Fill(ref r.bee, "Assets/Prefabs/Enemies/Enemies_Smarter/Bee_Small.prefab", report);
            Fill(ref r.pillow, "Assets/Prefabs/Weapon/Hammer_Pillow.prefab", report);
            All(ref r.targetLooks, report, Break + "Pumpkin_1.prefab", Break + "Pumpkin_4.prefab", Break + "Pumpkin_6.prefab");
            Fill(ref r.clue, "Assets/Prefabs/Effects/Smoke/Smoke_Flash_Small_Puff_Green.prefab", report);
            Fill(ref r.surprise, "Assets/Prefabs/Enemies/Enemies_Smarter/Spider_Small.prefab", report);
            All(ref r.blocks, report, Items + "Metal_Block/Jenga_Block.000.prefab", Items + "Metal_Block/Jenga_Block.001.prefab", Items + "Metal_Block/Jenga_Block.002.prefab",
                Items + "Metal_Block/Jenga_Block.003.prefab", Items + "Metal_Block/Jenga_Block.004.prefab", Items + "Metal_Block/Jenga_Block.005.prefab");
            if (r.bucket == null)
            {
                r.bucket = AssetDatabase.LoadAssetAtPath<Game.Bonus.PaintBucket>(Bonus + "Paint_Bucket.prefab");
                report.AppendLine(r.bucket != null ? "  Paint_Bucket" : "  MISSING: Paint_Bucket");
            }
            Fill(ref r.slime, Bonus + "Paint_Slime.prefab", report);
            // (Its paint: Paint Bees' own materials and sounds.)
            var bees = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Bases/Paint_Bees_Round.prefab");
            if (bees != null && bees.TryGetComponent(out Game.Bonus.PaintBeesRound round))
            {
                var from = new SerializedObject(round);
                if (r.paintDrops == null) r.paintDrops = from.FindProperty("burstMaterial").objectReferenceValue as Material;
                if (r.paintSplat == null) r.paintSplat = from.FindProperty("floorSplatMaterial").objectReferenceValue as Material;
                if (r.paintCoat == null) r.paintCoat = from.FindProperty("coatMaterial").objectReferenceValue as Material;
                var dips = from.FindProperty("dipSounds");
                var pops = from.FindProperty("popSounds");
                if (r.dipSound == null && dips.arraySize > 0) r.dipSound = dips.GetArrayElementAtIndex(0).objectReferenceValue as AudioClip;
                if (r.popSound == null && pops.arraySize > 0) r.popSound = pops.GetArrayElementAtIndex(0).objectReferenceValue as AudioClip;
            }

            const string s = RoomPlan.Storage, b = RoomPlan.Bedroom, l = RoomPlan.Living, p = RoomPlan.Playroom;
            var none = AdventureSettings.EncounterKind.None;
            // (The numbers are first guesses: only the bot has played them.)
            Room(r, report, s, "classic", none, "THE STORAGE", "Search the boxes.", "", "", 2, v => { v.fallback = true; v.wave = 4; }, Break + "Paper_Box_3.prefab");
            Room(r, report, s, "boxes", AdventureSettings.EncounterKind.BoxMountain, "BOX MOUNTAIN", "Dig him out.", "He laughs in there. Dig him out!", "", 2,
                v => { v.newOne = true; v.pumpkinHealth = 3; v.wave = 3; v.candies = 10; v.leaveOut = new[] { "Pumpkin_1_Pos", "Box_" }; }, Break + "Paper_Box_5.prefab");
            Room(r, report, s, "barrels", AdventureSettings.EncounterKind.Barrels, "BARREL SURPRISE", "Hit the heads.", "Hit the heads that pop up!", "", 1,
                v => { v.newOne = true; v.barrels = true; v.goalCount = 6; v.pieces = 5; v.pumpkinHealth = 3; v.wave = 3; v.candies = 10; v.leaveOut = new[] { "Pumpkin_1_Pos", "Paper_Box_4_Pos", "Paper_Box_5_Pos" }; }, BedRoom + "Wood_Barrel.prefab");

            Room(r, report, b, "stuffs", none, "THE BEDROOM", "He hides in the furniture.", "", "Eight bugs after", 2, v => { v.fallback = true; v.wave = 8; v.candies = 10; }, BedRoom + "Bedroom_Bed.prefab");
            Room(r, report, b, "chaos", none, "CHAOS BEDROOM", "All upside down, lights out.", "", "It is dark in there", 3,
                v => { v.wave = 8; v.candies = 25; v.skull = AdventureSettings.Skull.Chaos; }, Break + "Skull_Chaos.prefab");
            Room(r, report, b, "pumpkins", none, "PUMPKIN PARTY", "A room full of them. One is him.", "", "They all look alike", 2,
                v => { v.wave = 8; v.candies = 15; v.skull = AdventureSettings.Skull.Pumpkins; }, Break + "Skull_Pumpkin.prefab");
            Room(r, report, b, "pillows", AdventureSettings.EncounterKind.Pillows, "PILLOW FIGHT", "Throw pillows. Knock them down.", "Throw the pillows. Knock them down!", "Six bugs after", 1,
                v => { v.newOne = true; v.goalCount = 6; v.pieces = 5; v.pumpkinHealth = 4; v.wave = 6; v.candies = 15; v.leaveOut = new[] { "Pumpkin_2_Random_Pos" }; }, "Assets/Prefabs/Weapon/Hammer_Pillow.prefab");
            Room(r, report, b, "imposter", AdventureSettings.EncounterKind.Imposter, "THE IMPOSTER", "Four of them. One laughs.", "One of them is real. Listen!", "The wrong ones bite", 1,
                v => { v.newOne = true; v.pieces = 3; v.pumpkinHealth = 5; v.wave = 6; v.candies = 20; v.leaveOut = new[] { "Pumpkin_2_Random_Pos", "Box_4_Pos", "Box_5_Pos" }; }, Break + "Pumpkin_2.prefab");

            Room(r, report, l, "stuffs", none, "THE LIVING ROOM", "He hides in the furniture.", "", "Seven bugs after", 2, v => { v.fallback = true; v.wave = 7; v.candies = 10; }, BedRoom + "Livingroom_Sofa_Small.prefab");
            Room(r, report, l, "chaos", none, "CHAOS LIVING ROOM", "All upside down, lights out.", "", "It is dark in there", 3,
                v => { v.wave = 7; v.candies = 25; v.skull = AdventureSettings.Skull.Chaos; }, Break + "Skull_Chaos.prefab");
            Room(r, report, l, "giant", AdventureSettings.EncounterKind.Giant, "THE GIANT", "No swarm. One big one.", "", "He hits hard", 2,
                v => { v.newOne = true; v.wave = 1; v.candies = 25; }, "Assets/Prefabs/Enemies/Cockroach.prefab");
            Room(r, report, l, "barrels", AdventureSettings.EncounterKind.Barrels, "BARREL AMBUSH", "Hit the heads. Mind the bees.", "Hit the heads that pop up!", "One swarm of bees", 2,
                v => { v.newOne = true; v.barrels = true; v.goalCount = 10; v.pieces = 6; v.bees = 3; v.pumpkinHealth = 4; v.wave = 5; v.candies = 20;
                       v.leaveOut = new[] { "Pumpkin_4_Pos", "Wood_Barrel_Pos", "Livingroom_Table_Pos", "Livingroom_Table_3_Pos", "Livingroom_Sofa_Small_Pos" }; }, BedRoom + "Wood_Barrel_6.prefab");

            Room(r, report, p, "jenga", none, "THE TOWER", "Bring the tower down.", "", "", 3, v => { v.fallback = true; v.wave = 7; }, Items + "Metal_Block/Jenga_Block.000.prefab");
            Room(r, report, p, "fortress", AdventureSettings.EncounterKind.Fortress, "TOY FORTRESS", "Break the glowing blocks.", "Break the blocks that glow!", "", 2,
                v => { v.newOne = true; v.goalCount = 4; v.pumpkinHealth = 5; v.wave = 7; v.candies = 15; v.leaveOut = new[] { "Jenga_Tower_Pos", "Block_Gate_Pos" }; }, Items + "Metal_Block/Jenga_Block.003.prefab");
            Room(r, report, p, "paint", AdventureSettings.EncounterKind.Paint, "PAINT PANIC", "Dip a fist. Match the colour.", "Dip a fist. Pop that colour!", "", 1,
                v => { v.newOne = true; v.goalCount = 8; v.pieces = 2; v.atOnce = 3; v.pumpkinHealth = 5; v.wave = 5; v.candies = 15; v.leaveOut = new[] { "Jenga_Tower_Pos", "Block_Gate_Pos" }; }, Bonus + "Paint_Bucket.prefab");

            var w = set.powers;
            Fill(ref w.taken, "Assets/Prefabs/Effects/Smoke/Smoke_Flash_Small_Puff_Purple.prefab", report);
            Fill(ref w.takenSound, Sfx + "A_gentle_miracle_sound_1.wav", report);
            if (w.chainLine == null) w.chainLine = AssetDatabase.LoadAssetAtPath<Material>("Assets/Data/Effects/Fairy Hands/Fairy Beam Line.mat");
            Fill(ref w.chainSpark, "Assets/Prefabs/Effects/Smoke/Smoke_Flash_Small_Puff.prefab", report);
            Fill(ref w.chainSound, Sfx + "fairy_beam_pop.wav", report);
            Fill(ref w.freezePuff, "Assets/Prefabs/Effects/Smoke/Smoke_Flash_Small_Puff.prefab", report);
            Fill(ref w.freezeSound, Sfx + "Clear,_resonant_bell_2.wav", report);
            Fill(ref w.bubblePop, "Assets/Prefabs/Effects/Smoke/Smoke_Flash_Circle_Puff.prefab", report);
            Fill(ref w.bubbleSound, Sfx + "bubble_pop_1.wav", report);
            Power_(w, report, RunPowers.Chain, "CHAIN ZAP", "A bug nearby takes 33% of each hit.", new Color(0.4f, 0.29f, 0.03f));
            Power_(w, report, RunPowers.Freeze, "DEEP FREEZE", "Hit a bug 3 times quickly to freeze it.", new Color(0.07f, 0.32f, 0.58f));
            Power_(w, report, RunPowers.Push, "BIG SHOVE", "Knock small bugs farther away.", new Color(0.56f, 0.2f, 0.05f));
            Power_(w, report, RunPowers.Bubble, "BUBBLE", "Blocks a hit. Recharges in 20s.", new Color(0.03f, 0.38f, 0.34f));
            Power_(w, report, RunPowers.Magnet, "CANDY MAGNET", "Pull nearby sweets to you.", new Color(0.38f, 0.14f, 0.52f));
            Power_(w, report, RunPowers.Heal, "SWEET HEART", "Candy heals 75% more.", new Color(0.58f, 0.1f, 0.28f));
        }

        // ------------------------------------------------------------------------------------------------ the magic candies' numbers

        private const string Candies = Root + "Magic Candy Numbers/";

        // GPT's brief of 30 December 2026 (plan/game/429-Armor-Wraps-and-Magic-Candies.md, 3), and what they were till then.
        [MenuItem(Candies + "New (30 December)", false, 60)] private static void CandyNew() => Debug.Log(CandyNumbers(true));
        [MenuItem(Candies + "Before", false, 61)] private static void CandyOld() => Debug.Log(CandyNumbers(false));
        [MenuItem(Candies + "New (30 December)", true)] private static bool CandyNewCan() { Menu.SetChecked(Candies + "New (30 December)", CandiesAreNew()); return !EditorApplication.isPlayingOrWillChangePlaymode; }
        [MenuItem(Candies + "Before", true)] private static bool CandyOldCan() { Menu.SetChecked(Candies + "Before", !CandiesAreNew()); return !EditorApplication.isPlayingOrWillChangePlaymode; }

        public static bool CandiesAreNew() => AdventureSettings.I.powers.chainPercent > 0;

        /// <summary>The six magic candies' numbers, and the lines that say them (a line changed by hand stays).</summary>
        public static string CandyNumbers(bool now)
        {
            var set = AdventureSettings.I;
            var w = set.powers;
            (w.chainPercent, w.chainReach, w.chainRest) = now ? (33, 3.5f, 0.5f) : (0, 3f, 0.7f);
            w.freezeSeconds = now ? 1.8f : 1.4f;
            (w.pushTimes, w.pushMost) = now ? (2.2f, 4f) : (1.8f, 3f);
            w.bubbleRest = now ? 20f : 25f;
            (w.magnetReach, w.magnetSpeed) = now ? (3.5f, 5f) : (2.2f, 3f);
            w.healTimes = now ? 1.75f : 1.5f;
            var kept = new StringBuilder();
            void Line(string id, string old, string fresh)
            {
                var p = w.Find(id);
                if (p == null) return;
                if (p.line == old || p.line == fresh) p.line = now ? fresh : old;
                else kept.Append($" {p.title} keeps its own line: \"{p.line}\".");
            }
            Line(RunPowers.Chain, "Spark hits one nearby bug.", "A bug nearby takes 33% of each hit.");
            Line(RunPowers.Bubble, "Blocks a hit. Recharges in 25s.", "Blocks a hit. Recharges in 20s.");
            Line(RunPowers.Heal, "Candy heals 50% more.", "Candy heals 75% more.");
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssetIfDirty(set);
            return $"[Adventure] Magic candies: {(now ? "the numbers of 30 December" : "as they were before 30 December")}.{kept}";
        }

        // ------------------------------------------------------------------------------------------------ ranks and finds (trials, off)

        private const string Ranks = Root + "Magic Candy Ranks (Trial)/", Finds = Root + "Magic Candy Finds (Trial)/";

        private static bool NotPlaying => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem(Ranks + "Off (Each Candy Once)", false, 62)] private static void RanksOff() => Debug.Log(CandyRanks(1));
        [MenuItem(Ranks + "Up To Rank 2", false, 63)] private static void RanksTwo() => Debug.Log(CandyRanks(2));
        [MenuItem(Ranks + "Up To Rank 3", false, 64)] private static void RanksThree() => Debug.Log(CandyRanks(3));
        [MenuItem(Ranks + "Off (Each Candy Once)", true)] private static bool RanksOffCan() { Menu.SetChecked(Ranks + "Off (Each Candy Once)", RanksNow() == 1); return NotPlaying; }
        [MenuItem(Ranks + "Up To Rank 2", true)] private static bool RanksTwoCan() { Menu.SetChecked(Ranks + "Up To Rank 2", RanksNow() == 2); return NotPlaying; }
        [MenuItem(Ranks + "Up To Rank 3", true)] private static bool RanksThreeCan() { Menu.SetChecked(Ranks + "Up To Rank 3", RanksNow() == 3); return NotPlaying; }

        // (0: not the same for all six, set by hand.)
        private static int RanksNow()
        {
            var w = AdventureSettings.I.powers;
            if (!w.ranks) return 1;
            int most = w.list.Length > 0 ? w.list[0].mostRank : 1;
            return System.Array.TrueForAll(w.list, p => p.mostRank == most) ? most : 0;
        }

        /// <summary>How often one run can take the same magic candy: 1 (as before), 2 or 3. The cards' lines are filled in where there are none.</summary>
        public static string CandyRanks(int most)
        {
            var set = AdventureSettings.I;
            set.powers.ranks = most > 1;
            void Lines(string id, string two, string three)
            {
                var p = set.powers.Find(id);
                if (p == null) return;
                if (most > 1) p.mostRank = most;
                if (string.IsNullOrEmpty(p.line2)) p.line2 = two;
                if (string.IsNullOrEmpty(p.line3)) p.line3 = three;
            }
            Lines(RunPowers.Chain, "45% to 2 bugs. Now 33% to 1.", "60% to 3 bugs. Now 45% to 2.");
            Lines(RunPowers.Freeze, "2 quick hits freeze a bug. Now 3.", "Your next hit breaks the ice: 50% more.");
            Lines(RunPowers.Push, "A shoved bug hurts the one it hits.", "It hurts all the bugs around, too.");
            Lines(RunPowers.Bubble, "Recharges in 15s. Now 20s.", "It pops: small bugs fly back.");
            Lines(RunPowers.Magnet, "Pulls from 5m. Now 3.5m.", "Now and then it pulls from the whole room.");
            Lines(RunPowers.Heal, "Candy heals double. Now 75% more.", "Too much healing makes a small shield.");
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssetIfDirty(set);
            return most > 1 ? $"[Adventure] Magic candies can be taken again, up to rank {most}." : "[Adventure] Each magic candy once a run, as before.";
        }

        [MenuItem(Finds + "On", false, 66)] private static void FindsOn() => Debug.Log(CandyFindsOn(true));
        [MenuItem(Finds + "Off (Only The Three Boards)", false, 67)] private static void FindsOff() => Debug.Log(CandyFindsOn(false));
        [MenuItem(Finds + "On", true)] private static bool FindsOnCan() { Menu.SetChecked(Finds + "On", AdventureSettings.I.finds.on); return NotPlaying; }
        [MenuItem(Finds + "Off (Only The Three Boards)", true)] private static bool FindsOffCan() { Menu.SetChecked(Finds + "Off (Only The Three Boards)", !AdventureSettings.I.finds.on); return NotPlaying; }

        /// <summary>Magic candies from bugs, the thief, the first mini boss, the secret room and the tree, or only the three boards.</summary>
        public static string CandyFindsOn(bool on)
        {
            var set = AdventureSettings.I;
            set.finds.on = on;
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssetIfDirty(set);
            return on ? "[Adventure] Magic candies from more places. (With each candy once a run there are only six to have: Magic Candy Ranks.)"
                : "[Adventure] Magic candies only from the three boards, as before.";
        }

        [MenuItem(Finds + "Simulate 200 Runs A Defence Level", false, 78)] private static void FindsSimulate() => Debug.Log(SimulateFinds(200, null));

        /// <summary>The live rules and rooms, played out without the game, as if both trials were on.</summary>
        public static string SimulateFinds(int runs, StringBuilder rows)
        {
            var set = AdventureSettings.I;
            var (ranks, on) = (set.powers.ranks, set.finds.on);
            var report = new StringBuilder("[Adventure] Magic candy finds, simulated:\n");
            try
            {
                set.powers.ranks = set.finds.on = true;
                for (int level = 0; level <= 3; level++) report.Append(CandyFinds.Simulate(set.finds, runs, level, CandyFinds.Player.Good, rows));
            }
            finally { (set.powers.ranks, set.finds.on) = (ranks, on); }
            return report.ToString();
        }

        // One variant: added when its id isn't there yet; one that is keeps its words and numbers.
        private static void Room(AdventureSettings.Rooms r, StringBuilder report, string room, string id, AdventureSettings.EncounterKind kind, string title, string line, string goal, string risk,
            int tired, System.Action<AdventureSettings.Variant> more, string look)
        {
            id = room + "." + id;
            var v = r.Find(id);
            if (v == null)
            {
                v = new AdventureSettings.Variant { id = id, room = room, kind = kind, title = title, line = line, goal = goal, risk = risk, tired = tired };
                more(v);
                r.list = r.list.Append(v).ToArray();
                report.AppendLine($"  Room variant: {id}");
            }
            Fill(ref v.look, look, report);
        }

        private static void Power_(AdventureSettings.Powers w, StringBuilder report, string id, string title, string line, Color colour)
        {
            var p = w.Find(id);
            if (p == null)
            {
                p = new AdventureSettings.Power { id = id, title = title, line = line, colour = colour };
                w.list = w.list.Append(p).ToArray();
                report.AppendLine($"  Magic candy: {id}");
            }
            // The magic candies have models of their own (2026-12-24, docs/candy-art). Before, a card showed a candy to eat: that
            // one is changed for its own; a model picked by hand stays.
            string now = p.model != null ? AssetDatabase.GetAssetPath(p.model) : "";
            if (now.Length > 0 && now == WrappedCandiesMenu.OldPreviewPath(id)) p.model = null;
            else if (now.Length > 0 && now != WrappedCandiesMenu.PreviewPath(id)) report.AppendLine($"  Magic candy {id}: shows {now} (picked by hand, kept)");
            Fill(ref p.model, WrappedCandiesMenu.PreviewPath(id), report);
        }

        private static void All<T>(ref T[] slot, StringBuilder report, params string[] paths) where T : Object
        {
            if (slot != null && slot.Length > 0) return;
            var list = new System.Collections.Generic.List<T>();
            foreach (string path in paths)
            {
                T one = null;
                Fill(ref one, path, report);
                if (one != null) list.Add(one);
            }
            slot = list.ToArray();
        }

        // ------------------------------------------------------------------------------------------------ slots

        private static void Fill<T>(ref T slot, string path, StringBuilder report) where T : Object
        {
            if (slot != null) return;
            slot = AssetDatabase.LoadAssetAtPath<T>(path);
            report.AppendLine(slot != null ? $"  {typeof(T).Name}: {path}" : $"  MISSING: {path} (the slot stays empty)");
        }

        private static string Log(string text)
        {
            if (text.Contains("MISSING")) Debug.LogWarning(text); else Debug.Log(text);
            return text;
        }
    }
}
