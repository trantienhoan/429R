using System.Collections.Generic;
using System.IO;
using Game.Combat;
using Game.Enemies;
using UnityEditor;
using UnityEngine;

namespace Game.PlayGround.Editor
{
    /// <summary>
    /// Gate 1 as a junkyard (user, 2026-11-27). Tools > 429 Game > PlayGround > Set Up Junkyard, re-runnable, prefabs only
    /// (never the scene, never GAMESTAGES):
    /// - Slime_Hunter and Slime_Playful (new variants of Slime_Small, normal size, in Prefabs/Enemies/PLAYGROUND): they
    ///   walk slowly and slide fast with a cooldown (Spider Brain Slides, a Bulldozer shoving junk), Slime Mood Hunter (comes
    ///   for the player and the pot, dodges swings and throws with a slide, lunges) or Playful (never comes for anyone,
    ///   wanders, hops, slides about); both drop candies and sometimes a bottle, a book or a box.
    /// - The 4 big slimes (only gate 1 uses them): slow walk, slides, a hunter's lunges, a Bulldozer.
    /// - Fire_Woods_n_Cauldron: Cauldron Defence Junkyard on with 3 dishes (70 s each, 3/4/5 candies, new kinds each;
    ///   a mini boss after 8/10/12 kills dropping Seed_Chest/Head/Shield), the smoke, the slimes' candy colours; the
    ///   cauldron's reveal sound (the magic hat's).
    /// - Play_Ground_Z: Junkyard Yard (the wrap-round yard, the fire light, the dark that hurts, no hat) and Junk Piles
    ///   (the junk mountains, the purple hole's junk rain); Play Ground Game's lifted fog and light off; the old PlayGround
    ///   decorations taken out (trees and grass, posters, toys, the pumpkin vine tree, pole lights, the floor candle).
    /// "Junkyard Off (Back To One Cook)" takes the PlayGround and the cauldron back (the slimes stay as they are).
    /// The first run backs the prefabs up to Documents/429R_claude_backups/2026-11-27/junkyard.
    /// </summary>
    public static class JunkyardSetupMenu
    {
        private const string Log = "[Junkyard]";
        private const string PlayGroundPath = "Assets/Prefabs/Bases/Play_Ground_Z.prefab";
        private const string CauldronPath = "Assets/Prefabs/PlayGround/Fire_Woods_n_Cauldron.prefab";
        private const string SlimeFolder = "Assets/Prefabs/Enemies/PLAYGROUND/";
        private const string SmallSlimePath = SlimeFolder + "Slime_Small.prefab";
        private const string HunterPath = SlimeFolder + "Slime_Hunter.prefab";
        private const string PlayfulPath = SlimeFolder + "Slime_Playful.prefab";
        private const string SkinPath = "Assets/Materials/Flying_Slime/Slime_Candy_{0}_Mat.mat";
        private const string HatPath = "Assets/Prefabs/PlayGround/Recipe_Hat.prefab";
        private const string GroundName = "Junkyard_Ground";
        private const string GroundMaterialPath = "Assets/Materials/Junkyard_Ground_Mat.mat";
        private const float GroundMetres = 240f;
        private static readonly string[] BigSlimes = { "Slime_Big", "Slime_Big_Blue", "Slime_Big_Red", "Slime_Big_Yellow" };

        private struct DishPlan
        {
            public string label;
            public int candies, maxAlive, kills;
            public Vector2 wait;
            public string boss, seed, gear;
            public int hunters, playful;
        }

        // User 2026-11-27: "after 1 minute and 10 seconds, the cauldron cook will stop and ask for new ingredients ... so we
        // will have to cook 3 times"; "big slimes drop a piece of the seed when they die".
        private static readonly DishPlan[] Dishes =
        {
            new() { label = "COOK 1/3", candies = 3, maxAlive = 6, wait = new Vector2(1.6f, 3f), kills = 8, boss = "Slime_Big_Blue", seed = "Seed_Chest", gear = "Chest_Gear", hunters = 2, playful = 1 },
            new() { label = "COOK 2/3", candies = 4, maxAlive = 7, wait = new Vector2(1.4f, 2.6f), kills = 10, boss = "Slime_Big_Red", seed = "Seed_Head", gear = "Head_Gear", hunters = 2, playful = 1 },
            new() { label = "COOK 3/3", candies = 5, maxAlive = 8, wait = new Vector2(1.2f, 2.3f), kills = 12, boss = "Slime_Big_Yellow", seed = "Seed_Shield", gear = "Shield_Gear", hunters = 3, playful = 1 },
        };

        // A mountain's layers, the chaos rooms' own stuff (--Bedroom_Chaos--, --Livingroom_Chaos--, --MiniBedroom_Chaos--:
        // Lair furniture, wood boxes, barrels, candy baskets, then heaps of paper boxes, books and bottles). Only pieces
        // with physics: not Random_Breakable_Box (an unseen spawner) or Lair_Jar_Huddle (no Rigidbody: it would float).
        private static readonly string[] BigJunk =
        {
            "Lair/Lair_Bed", "Lair/Lair_Wardrobe", "Lair/Lair_Book_Shelf", "Lair/Lair_Stuffs_Shelf", "Lair/Lair_Coffer",
            "Lair/Lair_Work_Table", "Lair/Lair_LR_Table_2", "Lair/Lair_Bedroom_Shelf_03",
            "Lair/Lair_Bedroom_Shelf_01", "BedRoom/Livingroom_Sofa_Couple", "BedRoom/Livingroom_Sofa_Small",
            "BedRoom/Bedroom_Bed_Metal", "BedRoom/Bedroom_Coffer_Metal", "BedRoom/Bedroom_Shelf_03_Metal",
            "BedRoom/Livingroom_Book_Shelf_Metal", "BedRoom/Livingroom_Table_Metal", "BedRoom/Livingroom_Table_2_Metal",
            "BedRoom/Bedroom_Work_Table_Metal",
        };

        private static readonly string[] MidJunk =
        {
            "Lair/Lair_Work_Chair", "Lair/Lair_Chair", "Lair/Lair_Bed_Stool", "Lair/Lair_LR_Stool", "Lair/Lair_Table_Small",
            "BedRoom/Wood_Box", "BedRoom/Wood_Box", "BedRoom/Wood_Box_Weapon_Main",
            "BedRoom/Wood_Barrel", "BedRoom/Wood_Barrel", "BedRoom/Livingroom_Chair", "BedRoom/LivingRoom_Stool",
            "BedRoom/Bedroom_Bed_Stool_Metal", "BedRoom/Bedroom_Work_Table_Chair_Metal", "BedRoom/Bedroom_Candy_Basket",
            "BedRoom/Bedroom_Candy_Basket_Metal",
        };

        private static readonly string[] SmallJunk =
        {
            "Items/Breakable/Paper_Box_1", "Items/Breakable/Paper_Box_2", "Items/Breakable/Paper_Box_3",
            "Items/Breakable/Paper_Box_4", "Items/Breakable/Paper_Box_4", "Items/Breakable/Paper_Box_5",
            "Items/Breakable/Paper_Box_5", "Items/Breakable/Paper_Box_3",
            "Items/Breakable/Bedroom_Book_1", "Items/Breakable/Bedroom_Book_2", "Items/Breakable/Bedroom_Book_3",
            "Items/Breakable/Bedroom_Book_5", "Items/Breakable/Bedroom_Book_8", "Items/Breakable/Bedroom_Book_11",
            "Items/Breakable/Empty_Bottle_4", "Items/Breakable/Empty_Bottle_5",
        };

        // The old PlayGround decorations the user had taken out (2026-11-27: "Yes, remove them"): its trees and grass, the
        // posters and the hanging BooBoo, the toys, the pumpkin vine tree, the pole lights and the floor candle. Kept: the
        // field, its floor, the spawn spots that matter (start chest, music, hat), the junk-like breakables (barrels,
        // pipes, table, giant skull, candy baskets, the house props), the concrete pillar and the lights the game uses.
        private static readonly string[] OldDecorations =
        {
            "Grass_Deco",
            // On the field's wall bones (they ride the walls up and down).
            "Play_Ground_Z_Armature/Bone_1/Mouth_Poster", "Play_Ground_Z_Armature/Bone_1/Eye_Poster_L",
            "Play_Ground_Z_Armature/Bone_1/Eye_Poster_R", "Play_Ground_Z_Armature/Bone_1/Eye_Poster_M",
            "Play_Ground_Z_Armature/Bone_2/BooBoo_Hang", "Play_Ground_Z_Armature/Bone_3/BooHoo_Poster",
            "Play_Ground_Z_Armature/Bone_4/Butterfly_and_Flower", "Play_Ground_Z_Armature/Bone_5/chubby_cat",
            "Play_Ground_Z_Armature/Bone_5/chubby_dog",
            "PlayGround_Phase_1/Big_Tree_01_04_Pos", "PlayGround_Phase_1/Big_Tree_01_01_Pos", "PlayGround_Phase_1/Light_Pos",
            "Bedroom_Models/Pumpkin_Tree_24", "Bedroom_Models/Rooftop_Pole_Light_12", "Bedroom_Models/Rooftop_Pole_Light_13",
            "Bedroom_Models/PG_Big_Tree_Textured_26", "Bedroom_Models/PG_Big_Tree_Textured_27",
            "Bedroom_Models/House_Magical_Tree_Big_25", "Bedroom_Models/House_Tank_03_1", "Bedroom_Models/House_Dino_Rex_2",
            "Bedroom_Models/House_Sleigh_3",
        };

        private static readonly string[] SlimeDrops =
        {
            "Items/Breakable/Empty_Bottle_4", "Items/Breakable/Empty_Bottle_5", "Items/Breakable/Bedroom_Book_1",
            "Items/Breakable/Bedroom_Book_2", "Items/Breakable/Bedroom_Book_3", "BedRoom/Wood_Box",
        };

        [MenuItem("Tools/429 Game/PlayGround/Set Up Junkyard")]
        public static void SetUp()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError($"{Log} Stop play mode first; nothing changed.");
                return;
            }
            var notes = new List<string>();
            Backup(notes);

            // 1. The slimes.
            var hunter = MakeVariant(HunterPath, notes);
            var playful = MakeVariant(PlayfulPath, notes);
            SetUpSmallSlime(HunterPath, true, notes);
            SetUpSmallSlime(PlayfulPath, false, notes);
            foreach (var big in BigSlimes) SetUpBigSlime(SlimeFolder + big + ".prefab", notes);

            // 2. The cauldron.
            SetUpCauldron(hunter, playful, notes);

            // 3. The PlayGround.
            SetUpPlayGround(notes);

            AssetDatabase.SaveAssets();
            Debug.Log($"{Log} Set Up Junkyard done:\n- " + string.Join("\n- ", notes));
        }

        [MenuItem("Tools/429 Game/PlayGround/Junkyard Off (Back To One Cook)")]
        public static void Off()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError($"{Log} Stop play mode first; nothing changed.");
                return;
            }
            var notes = new List<string>();
            var root = PrefabUtility.LoadPrefabContents(PlayGroundPath);
            try
            {
                if (root.TryGetComponent(out JunkyardYard yard)) { Object.DestroyImmediate(yard, true); notes.Add("Junkyard Yard removed"); }
                if (root.TryGetComponent(out JunkPiles piles)) { Object.DestroyImmediate(piles, true); notes.Add("Junk Piles removed"); }
                if (root.TryGetComponent(out JunkyardScenery scenery)) { Object.DestroyImmediate(scenery, true); notes.Add("Junkyard Scenery removed"); }
                // The walled field back (its model, rig, Animator and wall driver); the plain ground plane goes.
                var plane = root.transform.Find(GroundName);
                if (plane != null) { Object.DestroyImmediate(plane.gameObject); notes.Add("ground plane removed"); }
                var mesh = root.transform.Find("Play_Ground_Z");
                if (mesh != null) mesh.gameObject.SetActive(true);
                var rig = root.transform.Find("Play_Ground_Z_Armature");
                if (rig != null) rig.gameObject.SetActive(true);
                if (root.TryGetComponent(out Animator animator)) animator.enabled = true;
                if (root.TryGetComponent(out PlayGroundField field)) field.enabled = true;
                notes.Add("field model, rig, Animator, Play Ground Field back on");
                if (root.TryGetComponent(out PlayGroundGame game))
                {
                    game.liftFog = true;
                    game.liftLight = true;
                    EditorUtility.SetDirty(game);
                    notes.Add("Play Ground Game: lifted fog and light back on");
                }
                PrefabUtility.SaveAsPrefabAsset(root, PlayGroundPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            var cauldron = PrefabUtility.LoadPrefabContents(CauldronPath);
            try
            {
                if (cauldron.TryGetComponent(out CauldronDefence defence))
                {
                    var so = new SerializedObject(defence);
                    so.FindProperty("junkyard").boolValue = false;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    notes.Add("Cauldron Defence: Junkyard off (the one 5-minute dish with the hat)");
                }
                PrefabUtility.SaveAsPrefabAsset(cauldron, CauldronPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(cauldron);
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"{Log} Junkyard Off:\n- " + string.Join("\n- ", notes));
        }

        // ------------------------------------------------------------------ the slimes

        // A variant of Slime_Small at the path, made once (then only set up again).
        private static GameObject MakeVariant(string path, List<string> notes)
        {
            var made = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (made != null) return made;
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(SmallSlimePath);
            if (source == null)
            {
                notes.Add("NO Slime_Small: " + Path.GetFileNameWithoutExtension(path) + " not made");
                return null;
            }
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
            instance.name = Path.GetFileNameWithoutExtension(path);
            made = PrefabUtility.SaveAsPrefabAsset(instance, path);
            Object.DestroyImmediate(instance);
            notes.Add(Path.GetFileNameWithoutExtension(path) + " made (a variant of Slime_Small)");
            return made;
        }

        private static void SetUpSmallSlime(string path, bool isHunter, List<string> notes)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return;
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (root.TryGetComponent(out SpiderBrain brain))
                {
                    var so = new SerializedObject(brain);
                    SetEnum(so, "size", "Normal");
                    Set(so, "normal.health", isHunter ? new Vector2Int(6, 8) : new Vector2Int(4, 6));
                    Set(so, "normal.scale", isHunter ? new Vector2(0.6f, 0.8f) : new Vector2(0.55f, 0.75f));
                    Set(so, "normal.speed", 1f);
                    Set(so, "normal.dodgeChance", isHunter ? 0.55f : 0f);
                    Set(so, "walkSpeed", 0.6f);
                    Set(so, "runSpeed", isHunter ? 1.6f : 1.2f);
                    Set(so, "sightRange", isHunter ? 12f : 4f);
                    Set(so, "wanderRadius", isHunter ? 4f : 9f);
                    Set(so, "slides", true);
                    Set(so, "slideDistance", isHunter ? 3.5f : 4.5f);
                    Set(so, "slideSeconds", isHunter ? 0.45f : 0.55f);
                    Set(so, "slideCooldown", isHunter ? 3.5f : 2.5f);
                    Set(so, "slideHitEvent", "Damage");
                    Set(so, "slidePush", isHunter ? new Vector2(0.3f, 1.2f) : new Vector2(0.25f, 1f));
                    Set(so, "peaceful", !isHunter);
                    // Its bite works at normal size too.
                    var attacks = so.FindProperty("attacks");
                    for (int i = 0; attacks != null && i < attacks.arraySize; i++)
                    {
                        var users = attacks.GetArrayElementAtIndex(i).FindPropertyRelative("usedBy");
                        if (users != null) users.intValue |= (int)SpiderBrain.Sizes.Normal;
                    }
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                if (root.TryGetComponent(out SlimeBody body))
                {
                    var so = new SerializedObject(body);
                    Set(so, "candyCount", new Vector2Int(1, 2));
                    SetObjects(so, "junkDrops", Load(SlimeDrops, notes));
                    Set(so, "junkChance", isHunter ? 0.35f : 0.25f);
                    // Its own wet squelches as it slides (the user's clips).
                    var squelch = so.FindProperty("squelchSounds");
                    var slide = so.FindProperty("slideSounds");
                    if (squelch != null && slide != null)
                    {
                        slide.arraySize = squelch.arraySize;
                        for (int i = 0; i < squelch.arraySize; i++)
                            slide.GetArrayElementAtIndex(i).objectReferenceValue = squelch.GetArrayElementAtIndex(i).objectReferenceValue;
                    }
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                if (root.TryGetComponent(out EnemyHitDamage hits))
                {
                    var so = new SerializedObject(hits);
                    Set(so, "exp", isHunter ? 2 : 1);
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                SetUpBulldozer(root, 0.8f, 800f);
                if (!root.TryGetComponent(out SlimeMood mood)) mood = root.AddComponent<SlimeMood>();
                var moodSo = new SerializedObject(mood);
                SetEnum(moodSo, "mood", isHunter ? "Hunter" : "Playful");
                moodSo.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, path);
                notes.Add(Path.GetFileNameWithoutExtension(path) + ": " + (isHunter
                    ? "hunter: 6-8 health, slow walk, slides 3.5 m (cooldown 3.5 s), dodges by sliding (55%), lunges"
                    : "playful: 4-6 health, wanders and hops, slides 4.5 m about (cooldown 2.5 s), never comes for anyone"));
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void SetUpBigSlime(string path, List<string> notes)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            {
                notes.Add("NO " + path);
                return;
            }
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (root.TryGetComponent(out SpiderBrain brain))
                {
                    var so = new SerializedObject(brain);
                    Set(so, "walkSpeed", 0.6f);
                    Set(so, "runSpeed", 2f);
                    Set(so, "boss.dodgeChance", 0.2f);
                    Set(so, "slides", true);
                    Set(so, "slideDistance", 4f);
                    Set(so, "slideSeconds", 0.5f);
                    Set(so, "slideCooldown", 5f);
                    Set(so, "slideHitEvent", "Damage");
                    Set(so, "slidePush", new Vector2(0.5f, 1.8f));
                    Set(so, "peaceful", false);
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                if (root.TryGetComponent(out SlimeBody body))
                {
                    var so = new SerializedObject(body);
                    var squelch = so.FindProperty("squelchSounds");
                    var slide = so.FindProperty("slideSounds");
                    if (squelch != null && slide != null)
                    {
                        slide.arraySize = squelch.arraySize;
                        for (int i = 0; i < squelch.arraySize; i++)
                            slide.GetArrayElementAtIndex(i).objectReferenceValue = squelch.GetArrayElementAtIndex(i).objectReferenceValue;
                    }
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                SetUpBulldozer(root, 0.5f, 2000f);
                if (!root.TryGetComponent(out SlimeMood mood)) mood = root.AddComponent<SlimeMood>();
                var moodSo = new SerializedObject(mood);
                SetEnum(moodSo, "mood", "Hunter");
                Set(moodSo, "lungeRange", new Vector2(3f, 7f));
                Set(moodSo, "lungeChance", 0.25f);
                moodSo.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, path);
                notes.Add(Path.GetFileNameWithoutExtension(path) + ": slow walk, slides 4 m (cooldown 5 s), lunges, dodges 20%, shoves junk");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // A Bulldozer (kept if there's one: only its reach and heavy weight are set): what it slides into is shoved aside.
        private static void SetUpBulldozer(GameObject root, float radius, float heavyMass)
        {
            bool had = root.TryGetComponent(out Bulldozer dozer);
            if (!had) dozer = root.AddComponent<Bulldozer>();
            var so = new SerializedObject(dozer);
            if (!had)
            {
                Set(so, "radius", radius);
                Set(so, "height", 0.25f);
                Set(so, "reachAhead", 0.25f);
                Set(so, "pushSpeed", 4f);
                Set(so, "maxPushSpeed", 8f);
                Set(so, "lift", 0.3f);
                Set(so, "forwardPush", 0.6f);
                Set(so, "minMoveSpeed", 0.5f);
            }
            Set(so, "heavyMass", heavyMass);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------------ the cauldron

        private static void SetUpCauldron(GameObject hunter, GameObject playful, List<string> notes)
        {
            var root = PrefabUtility.LoadPrefabContents(CauldronPath);
            try
            {
                if (!root.TryGetComponent(out CauldronDefence defence) || !root.TryGetComponent(out Cauldron cauldron))
                {
                    notes.Add("NO Cauldron Defence / Cauldron on " + CauldronPath);
                    return;
                }
                // The recipe's candies and the slimes' colours: the same candies.
                var cauldronSo = new SerializedObject(cauldron);
                var candies = new List<GameObject>();
                var candyList = cauldronSo.FindProperty("candies");
                for (int i = 0; candyList != null && i < candyList.arraySize; i++)
                {
                    if (candyList.GetArrayElementAtIndex(i).objectReferenceValue is GameObject candy) candies.Add(candy);
                }
                var hat = AssetDatabase.LoadAssetAtPath<GameObject>(HatPath);
                if (hat != null && hat.TryGetComponent(out MagicHat magic))
                {
                    var hatSo = new SerializedObject(magic);
                    var spit = hatSo.FindProperty("spitSound");
                    if (spit != null) cauldronSo.FindProperty("revealSound").objectReferenceValue = spit.objectReferenceValue;
                }
                cauldronSo.ApplyModifiedPropertiesWithoutUndo();

                var so = new SerializedObject(defence);
                Set(so, "junkyard", true);
                Set(so, "nextDishPause", 2.5f);
                Set(so, "spawnRing", new Vector2(12f, 18f));
                Set(so, "cookSmokeScale", 0.5f);
                Set(so, "cookSmokeEvery", new Vector2(1.5f, 2.5f));
                Set(so, "cookSmokeHeight", 1.8f);
                Set(so, "neededColourShare", 0.6f);
                so.FindProperty("roamer").objectReferenceValue = playful;
                Set(so, "roamers", 3);
                Set(so, "roamerWait", new Vector2(4f, 7f));
                Set(so, "seedHeight", 1.1f);
                so.FindProperty("cookSmoke").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Effects/Smoke/Smoke_Flash_Five_Puffs.prefab");

                var colours = so.FindProperty("slimeColours");
                var skins = new List<(GameObject candy, Material skin)>();
                foreach (var candy in candies)
                {
                    var skin = AssetDatabase.LoadAssetAtPath<Material>(string.Format(SkinPath, candy.name.Replace("Candy_", "")));
                    if (skin != null) skins.Add((candy, skin));
                    else notes.Add("no slime skin for " + candy.name);
                }
                colours.arraySize = skins.Count;
                for (int i = 0; i < skins.Count; i++)
                {
                    var row = colours.GetArrayElementAtIndex(i);
                    row.FindPropertyRelative("candy").objectReferenceValue = skins[i].candy;
                    row.FindPropertyRelative("skin").objectReferenceValue = skins[i].skin;
                }

                var dishes = so.FindProperty("dishes");
                dishes.arraySize = Dishes.Length;
                for (int i = 0; i < Dishes.Length; i++)
                {
                    var plan = Dishes[i];
                    var row = dishes.GetArrayElementAtIndex(i);
                    row.FindPropertyRelative("label").stringValue = plan.label;
                    row.FindPropertyRelative("candies").intValue = plan.candies;
                    row.FindPropertyRelative("pumpkins").intValue = 0;
                    row.FindPropertyRelative("cookSeconds").floatValue = 70f;
                    row.FindPropertyRelative("maxAlive").intValue = plan.maxAlive;
                    row.FindPropertyRelative("spawnWait").vector2Value = plan.wait;
                    row.FindPropertyRelative("bossAfterKills").intValue = plan.kills;
                    row.FindPropertyRelative("boss").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(SlimeFolder + plan.boss + ".prefab");
                    row.FindPropertyRelative("seed").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Items/Chest/" + plan.seed + ".prefab");
                    row.FindPropertyRelative("gearBool").stringValue = plan.gear;
                    var enemies = row.FindPropertyRelative("enemies");
                    var list = new List<GameObject>();
                    for (int h = 0; h < plan.hunters; h++) if (hunter != null) list.Add(hunter);
                    for (int p = 0; p < plan.playful; p++) if (playful != null) list.Add(playful);
                    enemies.arraySize = list.Count;
                    for (int e = 0; e < list.Count; e++) enemies.GetArrayElementAtIndex(e).objectReferenceValue = list[e];
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, CauldronPath);
                notes.Add($"Fire_Woods_n_Cauldron: Junkyard on, 3 dishes of 70 s (3/4/5 candies; mini boss after 8/10/12 kills: " +
                          $"Blue -> Seed_Chest, Red -> Seed_Head, Yellow -> Seed_Shield), {skins.Count} slime colours, no hat");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // ------------------------------------------------------------------ the PlayGround

        private static void SetUpPlayGround(List<string> notes)
        {
            var root = PrefabUtility.LoadPrefabContents(PlayGroundPath);
            try
            {
                if (!root.TryGetComponent(out JunkyardYard yard))
                {
                    yard = root.AddComponent<JunkyardYard>();
                    notes.Add("Play_Ground_Z: Junkyard Yard added (60 m wrap-round yard, fire light, the dark hurts after 5 s)");
                }
                // The look tried in Play (2026-11-27): a tight fire light, the rest dark, other lamps at a quarter.
                yard.spotAngle = 95f;
                yard.lightRange = 17f;
                yard.lightIntensity = 26f;
                yard.ambient = new Color(0.03f, 0.03f, 0.045f);
                yard.fog = new Vector2(4.5f, 20f);
                yard.safeRadius = 10f;
                EditorUtility.SetDirty(yard);
                if (!root.TryGetComponent(out JunkPiles piles))
                {
                    piles = root.AddComponent<JunkPiles>();
                    notes.Add("Play_Ground_Z: Junk Piles added");
                }
                var so = new SerializedObject(piles);
                SetObjects(so, "bigJunk", Load(BigJunk, notes));
                SetObjects(so, "midJunk", Load(MidJunk, notes));
                SetObjects(so, "smallJunk", Load(SmallJunk, notes));
                // Mountains (user: "let there be mountains of junk ... just learn from chaos room, a lot of stuffs are
                // enough", no hills): 4-5 of them, each 7-9 stacks of junk the chaos rooms' way (furniture with things
                // piled on it, mostly upright, up to 2.6 m) and loose boxes, books and bottles in between: about 30-45
                // pieces each (Lair_LR_Table_3 is left out: it brings its own radio).
                Set(so, "startPiles", new Vector2Int(4, 5));
                Set(so, "stacks", new Vector2Int(7, 9));
                Set(so, "bigBaseShare", 0.6f);
                Set(so, "stackHeight", new Vector2Int(2, 4));
                Set(so, "stackTop", 2.6f);
                Set(so, "tallBase", 1.7f);
                Set(so, "stackRadius", 2.3f);
                Set(so, "stackSpacing", 0.9f);
                Set(so, "fill", new Vector2Int(8, 12));
                Set(so, "tilts", new Vector3(5f, 12f, 40f));
                Set(so, "dropGap", new Vector2(0.04f, 0.15f));
                Set(so, "refillBelow", 100);
                Set(so, "rainPieces", new Vector2Int(18, 26));
                Set(so, "maxPieces", 220);
                so.FindProperty("holeLook").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Effects/Purple_Hole.prefab");
                so.FindProperty("rainPuff").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Effects/Smoke/Smoke_Flash_Small_Puff.prefab");
                // The purple hole's own opening sound (the user's whoosh).
                so.FindProperty("holeSound").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/whoosh.wav");
                so.ApplyModifiedPropertiesWithoutUndo();
                notes.Add($"Junk Piles: mountains of the chaos rooms' stuff ({BigJunk.Length} big, {MidJunk.Length} middle, " +
                          $"{SmallJunk.Length} small), 4-5 heaps of 7-9 stacks + loose fill, purple hole rain under 100 left, at most 220");
                // Where they go and the lamps (user 2026-12-07): the Junkyard Near The Pot + One Light numbers.
                notes.Add(JunkyardNearMenu.Apply(piles, yard, true));

                if (root.TryGetComponent(out PlayGroundGame game))
                {
                    game.liftFog = false;
                    game.liftLight = false;
                    EditorUtility.SetDirty(game);
                    notes.Add("Play Ground Game: lifted fog and light off (the yard is dark)");
                }
                RemoveOldDecorations(root, notes);
                PlainField(root, yard, notes);
                SetUpScenery(root, notes);
                PrefabUtility.SaveAsPrefabAsset(root, PlayGroundPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // User 2026-11-27: "playground field now junk yard field should only be a plane for now, no need wall and rig, make
        // it simple": the field's model (its walls and grass) and its rig (the bones with the wall colliders) switched off,
        // its Animator and wall driver (Play Ground Field) off, and one ground plane in their place (Junkyard_Ground,
        // 240 m, the field's grass). Junkyard Yard makes no ground of its own then, and puts no walls down.
        private static void PlainField(GameObject root, JunkyardYard yard, List<string> notes)
        {
            var changed = new List<string>();
            var mesh = root.transform.Find("Play_Ground_Z");
            if (mesh != null && mesh.gameObject.activeSelf) { mesh.gameObject.SetActive(false); changed.Add("field model off"); }
            var rig = root.transform.Find("Play_Ground_Z_Armature");
            if (rig != null && rig.gameObject.activeSelf) { rig.gameObject.SetActive(false); changed.Add("rig and wall colliders off"); }
            if (root.TryGetComponent(out Animator animator) && animator.enabled) { animator.enabled = false; changed.Add("Animator off"); }
            if (root.TryGetComponent(out PlayGroundField field) && field.enabled) { field.enabled = false; changed.Add("Play Ground Field off"); }

            var material = GroundMaterial(notes);
            var plane = root.transform.Find(GroundName);
            if (plane == null)
            {
                var made = GameObject.CreatePrimitive(PrimitiveType.Plane);
                made.name = GroundName;
                Object.DestroyImmediate(made.GetComponent<Collider>());
                made.transform.SetParent(root.transform, false);
                plane = made.transform;
                changed.Add("ground plane added");
            }
            // 240 m wide in the world (a Plane is 10 m), on the old field's ground height.
            var parent = root.transform.lossyScale;
            plane.localPosition = new Vector3(0f, 0.02f / Mathf.Max(0.0001f, parent.y), 0f);
            plane.localRotation = Quaternion.identity;
            plane.localScale = new Vector3(GroundMetres / 10f / Mathf.Max(0.0001f, parent.x), 1f, GroundMetres / 10f / Mathf.Max(0.0001f, parent.z));
            var look = plane.GetComponent<MeshRenderer>();
            if (look != null)
            {
                if (material != null) look.sharedMaterial = material;
                look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            yard.groundBeyond = 0f;
            yard.wallsDownAfter = -1f;
            EditorUtility.SetDirty(yard);
            notes.Add("plain field: " + (changed.Count > 0 ? string.Join(", ", changed) : "already plain") + $"; {GroundName} {GroundMetres} m");
        }

        // A copy of the field's grass, tiled for the 240 m plane (made once; then left for hand edits).
        private static Material GroundMaterial(List<string> notes)
        {
            var have = AssetDatabase.LoadAssetAtPath<Material>(GroundMaterialPath);
            if (have != null) return have;
            var grass = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Grass_Ground_Mat.mat");
            if (grass == null)
            {
                notes.Add("NO Grass_Ground_Mat: the ground plane keeps the default look");
                return null;
            }
            var copy = new Material(grass) { name = "Junkyard_Ground_Mat" };
            copy.mainTextureScale = Vector2.one * (GroundMetres / 6f);
            AssetDatabase.CreateAsset(copy, GroundMaterialPath);
            notes.Add("Junkyard_Ground_Mat made (the field's grass, a tile every 6 m)");
            return copy;
        }

        // Ball Valley's trees and boulder scattered far out each visit (Junkyard Scenery).
        private static void SetUpScenery(GameObject root, List<string> notes)
        {
            if (!root.TryGetComponent(out JunkyardScenery scenery)) scenery = root.AddComponent<JunkyardScenery>();
            var trees = new List<GameObject>();
            foreach (var name in new[] { "BallValley_Kit_Tree_Twisted", "BallValley_Kit_Tree_Twisted", "BallValley_Kit_Tree_Jelly" })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/BallValley/Kit/" + name + ".prefab");
                if (prefab != null) trees.Add(prefab);
                else notes.Add("missing " + name);
            }
            var boulder = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/BallValley/Kit/BallValley_Kit_Boulder_Mossy.prefab");
            scenery.trees = trees.ToArray();
            scenery.boulders = boulder != null ? new[] { boulder } : new GameObject[0];
            // User: "the closer to the cauldron the less tree and boulder".
            scenery.ring = new Vector2(9f, 29f);
            scenery.outward = 3f;
            scenery.treeCount = new Vector2Int(11, 14);
            scenery.boulderCount = new Vector2Int(8, 11);
            EditorUtility.SetDirty(scenery);
            notes.Add($"Junkyard Scenery: Ball Valley's twisted + orange trees ({scenery.treeCount.x}-{scenery.treeCount.y}) and mossy boulders " +
                      $"({scenery.boulderCount.x}-{scenery.boulderCount.y}), {scenery.ring.x}-{scenery.ring.y} m out, solid");
        }

        // The old PlayGround decorations out of the prefab (a copy of the prefab as it was goes to the backup folder first,
        // once). Anything already gone is skipped.
        private static void RemoveOldDecorations(GameObject root, List<string> notes)
        {
            var found = new List<Transform>();
            foreach (var path in OldDecorations)
            {
                var part = root.transform.Find(path);
                if (part != null) found.Add(part);
            }
            if (found.Count == 0) return;
            string folder = Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyDocuments),
                "429R_claude_backups", "2026-11-27", "junkyard");
            Directory.CreateDirectory(folder);
            string copy = Path.Combine(folder, "Play_Ground_Z_before_decor_removal.prefab");
            if (!File.Exists(copy) && File.Exists(PlayGroundPath)) File.Copy(PlayGroundPath, copy);
            var names = new List<string>();
            foreach (var part in found)
            {
                names.Add(part.name);
                Object.DestroyImmediate(part.gameObject);
            }
            notes.Add($"old PlayGround decorations removed ({names.Count}): " + string.Join(", ", names) + " (copy before: " + copy + ")");
        }

        // ------------------------------------------------------------------ helpers

        private static void Backup(List<string> notes)
        {
            string folder = Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyDocuments),
                "429R_claude_backups", "2026-11-27", "junkyard");
            if (Directory.Exists(folder)) return;
            Directory.CreateDirectory(folder);
            var paths = new List<string> { PlayGroundPath, CauldronPath };
            foreach (var big in BigSlimes) paths.Add(SlimeFolder + big + ".prefab");
            foreach (var path in paths)
            {
                if (File.Exists(path)) File.Copy(path, Path.Combine(folder, Path.GetFileName(path)), true);
            }
            notes.Add("backed up to " + folder);
        }

        private static List<GameObject> Load(string[] names, List<string> notes)
        {
            var list = new List<GameObject>();
            foreach (var name in names)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/" + name + ".prefab");
                if (prefab != null) list.Add(prefab);
                else notes.Add("missing " + name);
            }
            return list;
        }

        private static void SetObjects(SerializedObject so, string name, List<GameObject> objects)
        {
            var list = so.FindProperty(name);
            if (list == null) return;
            list.arraySize = objects.Count;
            for (int i = 0; i < objects.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = objects[i];
        }

        private static void SetEnum(SerializedObject so, string name, string value)
        {
            var property = so.FindProperty(name);
            if (property == null) return;
            int index = System.Array.IndexOf(property.enumNames, value);
            if (index >= 0) property.enumValueIndex = index;
        }

        private static void Set(SerializedObject so, string name, float value)
        {
            var property = so.FindProperty(name);
            if (property != null) property.floatValue = value;
        }

        private static void Set(SerializedObject so, string name, int value)
        {
            var property = so.FindProperty(name);
            if (property != null) property.intValue = value;
        }

        private static void Set(SerializedObject so, string name, bool value)
        {
            var property = so.FindProperty(name);
            if (property != null) property.boolValue = value;
        }

        private static void Set(SerializedObject so, string name, string value)
        {
            var property = so.FindProperty(name);
            if (property != null) property.stringValue = value;
        }

        private static void Set(SerializedObject so, string name, Vector2 value)
        {
            var property = so.FindProperty(name);
            if (property != null) property.vector2Value = value;
        }

        private static void Set(SerializedObject so, string name, Vector3 value)
        {
            var property = so.FindProperty(name);
            if (property != null) property.vector3Value = value;
        }

        private static void Set(SerializedObject so, string name, Vector2Int value)
        {
            var property = so.FindProperty(name);
            if (property != null) property.vector2IntValue = value;
        }
    }
}
