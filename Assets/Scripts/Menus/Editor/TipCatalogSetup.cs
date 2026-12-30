using System.Collections.Generic;
using System.Text;
using Clover429;
using Game.Leveling;
using Game.Menus;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Kind = Game.Menus.TipCatalog.Kind;
using Theme = Game.Menus.TipCatalog.Theme;
using Until = Game.Menus.TipCatalog.Until;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Menu > Tip Cards (docs/429-Hands-and-Tips.md, 2026-12-24).
    /// Set Up: makes Resources/Tip Catalog with the new cards, and carries over what's been added by hand to the old lists (the
    /// Knight's Tip Board; the Pause Menu's when 2 Game Scene is open): every old line it doesn't know becomes a card of its own
    /// after the others, in order. The old lists stay as they are. A card already in the catalog is never changed, so running it
    /// again changes nothing.
    /// Old Tips / New Cards: the switch.
    /// Pause and level-up lines: the open scene's own texts (what Pause says with the catalog off, and the level-up cards), and
    /// back. Only lines that are still the known ones are changed; the user saves the scene.
    /// </summary>
    public static class TipCatalogSetup
    {
        private const string Root = "Tools/429 Game/Menu/Tip Cards/";
        public const string AssetPath = "Assets/Resources/Tip Catalog.asset";
        private const string KnightPath = "Assets/Prefabs/Player/Knight.prefab";

        // A card: how it reads, then when it comes up. (Old: the tip on the Knight's board it takes the place of.)
        private static TipCatalog.Tip Card(string id, string title, string detail, string pause, TipWhen when, Kind kind, Until until,
            CloverIcon.Kind icon = CloverIcon.Kind.Star, TipCatalog.Button button = TipCatalog.Button.None, string other = "", bool atOnce = false,
            Theme theme = Theme.Any, bool onBoard = true, bool browseOnly = false, bool archived = false) => new()
        {
            id = id, title = title, detail = detail, otherDetail = other, pauseLine = pause, onBoard = onBoard, detailAtOnce = atOnce, icon = icon,
            button = button, kind = kind, when = when, until = until, theme = theme, browseOnly = browseOnly, archived = archived,
        };

        private static TipCatalog.Tip Opening => Card("height", "Your height, Knight", "Too tall or short? Adjust Height in Pause.", "",
            TipWhen.Always, Kind.Basic, Until.NeverStops, atOnce: true);

        private const CloverIcon.Kind Candy = CloverIcon.Kind.Candy, Warn = CloverIcon.Kind.Warning, Seal = CloverIcon.Kind.Lock, Crest = CloverIcon.Kind.Crest;

        // The deck, in the old tips' order (1 to 34), then the ones that were missing.
        private static List<TipCatalog.Tip> Deck() => new()
        {
            Card("keep-wrap", "Keep the Wrap", "Eat candy to heal and earn Wraps.", "Eat candy to heal and earn Wraps.", TipWhen.Always, Kind.Basic, Until.Learned, Candy),
            Card("empty-hands", "Empty hands?", "Hold Grip and Trigger to make a fist.", "Hold Grip and Trigger with an empty hand to make a fist.", TipWhen.Always, Kind.Basic, Until.Learned, Crest, atOnce: true),
            Card("book-throw", "A book will do", "Grab a loose book and throw it at a bug.", "Grab a loose book and throw it at a bug.", TipWhen.BookRoom, Kind.Basic, Until.Learned),
            Card("fight-on", "Fight on, Knight", "Dodge the swing. Take your turn.", "", TipWhen.AfterDeath, Kind.Retry, Until.OnceARun, Crest, atOnce: true),
            Card("water", "Water nearby?", "A sip between rooms is fine.", "", TipWhen.Always, Kind.Flavor, Until.NeverStops, Crest, atOnce: true, browseOnly: true),
            Card("spend-points", "Spend your points", "Hands apart. Bump fists, part slightly, bump again.", "Hands apart. Bump fists, part slightly, bump again to spend your points.", TipWhen.SkillPoints, Kind.New, Until.Learned),
            Card("shake-throw", "Shake and throw", "Toss the bottle before it bursts!", "Shake a bottle, then toss it before it bursts!", TipWhen.ThrowPower, Kind.New, Until.Learned, Warn),
            Card("candy-shop", "Candy Shop", "Hold {Shop} to spend Wraps.", "Hold {Shop} to spend Wraps in the Candy Shop.", TipWhen.ShopReady, Kind.Basic, Until.Learned, Candy, TipCatalog.Button.Shop),
            Card("curious", "Curious, Knight?", "Touch for a hint. Tap Next for another.", "", TipWhen.Always, Kind.Flavor, Until.Learned, Crest, other: "Touch for a hint. Hit me for another.", atOnce: true),
            Card("send-jab", "Send a jab", "Unlock Jab with one point in Fist Size.", "", TipWhen.NoJabYet, Kind.Basic, Until.Learned),
            Card("pack-bag", "Pack your bag", "Hold {Bag} to see what you kept.", "Hold {Bag} to see what you kept.", TipWhen.Always, Kind.Basic, Until.Learned, Crest, TipCatalog.Button.Bag),
            Card("pause-anytime", "Pause anytime", "Press {Pause} for height and sound.", "", TipWhen.Always, Kind.Basic, Until.Learned, Crest, TipCatalog.Button.Pause),
            Card("lollipop", "Lollipop", "Hold it at your mouth for three seconds.", "", TipWhen.Always, Kind.Basic, Until.Learned, Candy, archived: true),
            Card("bigger-hammer", "Bigger hammer", "Hold Trigger to grow the hammerhead.", "Hold Trigger to grow the hammerhead.", TipWhen.HoldingHammer, Kind.New, Until.Learned),
            Card("two-hands", "Two hands, more bite", "Grip the broom with both hands for a harder hit.", "Grip it with both hands for a harder hit.", TipWhen.HoldingTwoHanded, Kind.New, Until.Learned),
            Card("light-boong", "Light a Boong", "Hold it at your mouth. Touch a lit candle to the bowl.", "Hold the Boong upright at your mouth and touch a lit candle to the bowl.", TipWhen.HoldingBoong, Kind.New, Until.Learned),
            Card("elon-boong", "Elon Boong", "Your punches explode on impact.", "Elon Boong: your punches explode on impact.", TipWhen.HoldingElonBoong, Kind.New, Until.ShownOnce, Warn),
            Card("bone-boong", "Bone Boong", "More Toughness, but slower feet.", "Bone Boong: more Toughness, but slower feet.", TipWhen.HoldingBoneBoong, Kind.New, Until.ShownOnce),
            Card("green-boong", "Green Boong", "Grow taller and reach farther.", "Green Boong: grow taller and reach farther.", TipWhen.HoldingGreenBoong, Kind.New, Until.ShownOnce),
            Card("bus-boong", "Bus Boong", "Move faster while it lasts.", "Bus Boong: move faster while it lasts.", TipWhen.HoldingBusBoong, Kind.New, Until.ShownOnce),
            Card("candle-out", "Candle out?", "Give it three quick shakes.", "Candle out? Give it three quick shakes.", TipWhen.HoldingCandleOut, Kind.New, Until.Learned),
            Card("continue-save", "Continue a save", "Pick your slot to load its checkpoint.", "Your save slot goes on from its last checkpoint.", TipWhen.CanContinue, Kind.Basic, Until.Learned, Crest),
            Card("watch-edge", "Watch the edge", "Fight toward the centre of the roof.", "Fight toward the centre of the roof.", TipWhen.Rooftop, Kind.New, Until.OnceARun, Warn),
            Card("lucky-coin", "Lucky coin", "A clover revives you. All skulls end the run.", "If you fall: a clover revives you, all skulls end the run.", TipWhen.RevivesLeft, Kind.Basic, Until.Learned, Crest),
            Card("witch-recipe", "A witch's recipe", "Hit the pot to reveal the recipe.", "Hit the pot to reveal the recipe.", TipWhen.RecipePot, Kind.New, Until.Learned),
            Card("sealed-path", "A sealed path", "Hit the seal to check its seed cost.", "Hit the stone seal to check its seed cost.", TipWhen.SealedPath, Kind.New, Until.Learned, Seal),
            Card("crack-open", "Crack it open", "Hit the chest, then touch the seed.", "Hit the chest, then touch the seed.", TipWhen.SeedChest, Kind.New, Until.Learned, Seal),
            Card("arm-swing", "Arm swing", "Hold {Run} and swing your arms.", "Hold {Run} and swing your arms to run.", TipWhen.ArmSwingOn, Kind.Basic, Until.Learned, Crest, TipCatalog.Button.Run, "Swing your arms to run.", true),
            Card("easy-gunslinger", "Easy, gunslinger", "Space out Boong Gun shots or it may burst.", "Space out Boong Gun shots or it may burst.", TipWhen.HoldingBoongGun, Kind.New, Until.ShownOnce, Warn),
            Card("mind-blast", "Mind the blast", "Throw explosives clear of your feet.", "Throw explosives clear of your feet.", TipWhen.AfterOwnBlast, Kind.Retry, Until.ShownOnce, Warn),
            Card("save-weapon", "Save your weapon", "Weapon Efficiency slows wear.", "Points in Weapon Efficiency slow weapon wear.", TipWhen.AfterWeaponBroke, Kind.Retry, Until.NeverStops),
            Card("watch-giant", "Watch the giant", "Back away when the giant starts spinning.", "Back away when the giant starts spinning.", TipWhen.BossNear, Kind.New, Until.OnceARun, Warn),
            Card("explosive-throw", "Explosive throws", "With Throw Power, hurl a book for a blast.", "With Throw Power, hurl a book for a blast.", TipWhen.ThrowPower, Kind.New, Until.Learned, Warn),
            Card("bonus-round", "Earn a bonus round", "Clear every bug before taking the yellow seed.", "Clear every bug before taking the yellow seed to earn a bonus round.", TipWhen.BugRoom, Kind.Basic, Until.Learned),

            Card("guard-up", "Guard up", "Hold both fists near your cheeks.", "Hold both fists near your cheeks to raise a shield.", TipWhen.Always, Kind.Basic, Until.Learned, Crest),
            Card("shield-broken", "Shield broken?", "Lower both fists, then raise them again.", "Lower both fists after your shield breaks. Raise them to guard again.", TipWhen.AfterShieldBroke, Kind.Retry, Until.Learned, Warn, atOnce: true),
            Card("hot-hands", "Hot Hands", "Land a steady string of punches. Watch your gloves.", "Land a steady string of punches and watch your gloves.", TipWhen.CanPunch, Kind.Basic, Until.Learned),
            Card("draw-air", "Draw in the air", "Hold only Grip with an empty hand. Wait for the glow.", "Hold only Grip with an empty hand, wait for the glow, then draw in the air.", TipWhen.DrawingOn, Kind.Basic, Until.Learned),
            Card("send-flying", "Send it flying", "Release Grip, then punch the glowing line.", "Release Grip, then punch the glowing line to send it flying.", TipWhen.AfterDrawingLost, Kind.Retry, Until.Learned),
            Card("sweep-crowd", "Sweep the crowd", "Swing sideways to send a flying hook.", "Swing sideways to send a flying hook.", TipWhen.SwingReady, Kind.New, Until.Learned),
            Card("lift-them", "Lift them up", "Punch upward for an uppercut.", "Punch upward for an uppercut.", TipWhen.UppercutReady, Kind.New, Until.Learned),
            Card("swat-web", "Swat the web", "Bat a white web away with a fist or weapon.", "Bat a white web away with a fist or weapon.", TipWhen.AfterWebbed, Kind.Retry, Until.OnceARun, Warn),
            Card("still-buzzing", "Still buzzing", "A fallen bee can still walk and sting.", "A fallen bee can still walk and sting.", TipWhen.FallenBee, Kind.New, Until.ShownOnce, Warn),
            Card("snowball-return", "Snowball return", "Grab a snowball and throw it at the giant.", "Grab a snowball and throw it at the giant.", TipWhen.BossNear, Kind.New, Until.Learned, theme: Theme.Christmas),
            Card("your-prize", "Your prize", "Eat the candies floating beside the chest.", "Eat the candies floating beside the chest.", TipWhen.RewardCandies, Kind.New, Until.Learned, Candy),
            Card("spend-wraps", "Spend Wraps", "Spend your Wraps before you fall.", "Spend your Wraps before you fall.", TipWhen.ShopReady, Kind.Basic, Until.Learned, Candy, onBoard: false),
            Card("walk-armor", "Found armor?", "Walk over armor to equip it forever.", "Walk over armor to equip it forever.", TipWhen.Always, Kind.Basic, Until.ShownOnce, Crest),
            Card("fist-note", "Fists", "Grip and Trigger make a fist with an empty hand.", "Grip and Trigger make a fist with an empty hand.", TipWhen.Always, Kind.Flavor, Until.NeverStops, Crest, onBoard: false),
        };

        // The old tips the cards above take the place of, with the hints they had (Set Up Knight Tip Board's own, version 1,
        // and the bonus round's). Anything else on the board is the user's.
        private static Dictionary<string, string> KnownTips()
        {
            var known = new Dictionary<string, string>();
            foreach (var (tip, hint) in TipBoardSetup.Known) known[Plain(tip)] = Plain(hint);
            known[Plain(BonusRoundTipMenu.Tip)] = Plain(BonusRoundTipMenu.Hint);
            return known;
        }

        private const string OldFirst = "High Recommended", OldFirstHint = "Not this high? You can change your height in the menu.";

        // Pause's old lines (the script's own, then as they are in 2 Game Scene) and the ones that take their place.
        private static readonly (string[] old, string now)[] PauseLines =
        {
            (new[] { "Hold Y on your left controller to see your inventory." }, "Hold Y to see what you kept."),
            (new[] { "Hold B on your right controller to open the Candy Shop." }, "Hold B to spend Wraps in the Candy Shop."),
            (new[] { "Every candy you eat heals you and candy's wrap is kept in your inventory.", "Every candy you eat heals you and is kept in your inventory." }, "Eat candy to heal and earn Wraps."),
            (new[] { "Trade your candy wrap for weapons in the Candy Shop.", "Trade your candy for weapons in the Candy Shop.", "Spend Wraps on weapons in the Candy Shop." }, "Spend your Wraps before you fall."),
            (new[] { "Press the menu button any time to pause." }, "Lower both fists after your shield breaks. Raise them to guard again."),
        };

        // The level-up cards' texts (Level Up Notice): the old ones say "twice", which sounds like two wide stretches.
        private static readonly (string field, string old, string now)[] LevelLines =
        {
            ("teachText", "You reached level {level} and have {points} points to spend.\n\nMake two fists, open both arms wide, then bump your fists in front of your chest. Do it twice to open the Level Up menu.",
                "Level {level}: {points} points to spend.\n\nHands apart. Bump fists, part slightly, bump again."),
            ("shortText", "Level {level}: {points} points to spend.\nArms wide, bump your fists in front of you, twice, to open the Level Up menu.",
                "Level {level}: {points} points to spend.\nHands apart. Bump fists, part slightly, bump again."),
            ("bonusText", "Level {level}! Bonus Stats unlocked.\n\nOpen the Level Up menu (arms wide, bump your fists in front of you, twice) and press the arrow on its right.",
                "Level {level}! Bonus Stats unlocked.\n\nHands apart. Bump fists, part slightly, bump again. Then press the arrow on the right."),
        };

        private static string Plain(string text) => (text ?? "").Replace("\r", "").Trim();

        // ------------------------------------------------------------------ the catalog

        [MenuItem(Root + "Set Up")]
        public static void SetUp()
        {
            var done = new List<string>();
            var catalog = AssetDatabase.LoadAssetAtPath<TipCatalog>(AssetPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<TipCatalog>();
                catalog.opening = Opening;
                AssetDatabase.CreateAsset(catalog, AssetPath);
                done.Add("made " + AssetPath);
            }
            int added = 0;
            foreach (var card in Deck())
            {
                if (catalog.Find(card.id) != null) continue;
                catalog.tips.Add(card);
                added++;
            }
            if (added > 0) done.Add(added + " cards");
            CarryOver(catalog, done);
            Check(catalog);
            if (done.Count == 0)
            {
                Debug.Log($"[Tip Cards] The catalog has everything already ({catalog.tips.Count} cards): nothing changed.");
                return;
            }
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssetIfDirty(catalog);
            Debug.Log("[Tip Cards] " + string.Join("; ", done) + ". The old lists are untouched (Tip Cards > Old Tips goes back to them).");
        }

        // What was added by hand to the old lists: a card each, in order, after the others. An edited hint under a known tip is
        // reported and kept as an archived card, so nothing the user wrote is lost and nothing shows twice.
        private static void CarryOver(TipCatalog catalog, List<string> done)
        {
            var known = KnownTips();
            var knight = AssetDatabase.LoadAssetAtPath<GameObject>(KnightPath);
            var board = knight != null ? knight.GetComponentInChildren<TipBoard>(true) : null;
            if (board != null)
            {
                var so = new SerializedObject(board);
                Own(so.FindProperty("firstTip").stringValue, so.FindProperty("firstTipHint").stringValue, OldFirst, OldFirstHint, "The board's first tip");
                var tips = so.FindProperty("tips");
                var hints = so.FindProperty("hints");
                for (int i = 0; i < tips.arraySize; i++)
                {
                    string tip = tips.GetArrayElementAtIndex(i).stringValue, hint = i < hints.arraySize ? hints.GetArrayElementAtIndex(i).stringValue : "";
                    if (Plain(tip).Length == 0) continue;
                    known.TryGetValue(Plain(tip), out var usual);
                    Own(tip, hint, usual != null ? tip : null, usual, "Tip " + (i + 1));
                }
            }
            else Debug.LogWarning("[Tip Cards] No Tip Board on " + KnightPath + ": only the new cards were added.");

            var pause = Object.FindAnyObjectByType<PauseMenu>(FindObjectsInactive.Include);
            if (pause == null) return;
            var lines = new SerializedObject(pause).FindProperty("tips");
            for (int i = 0; i < lines.arraySize; i++)
            {
                string line = lines.GetArrayElementAtIndex(i).stringValue;
                if (Plain(line).Length == 0 || KnownPause(line)) continue;
                Add("custom-pause-" + Slug(line), "", "", line, false);
            }

            void Own(string tip, string hint, string usualTip, string usualHint, string where)
            {
                bool same = usualTip != null && Plain(tip) == Plain(usualTip);
                if (same && Plain(hint) == Plain(usualHint)) return;
                if (Add("custom-" + Slug(tip), tip, hint, "", same) && same)
                    Debug.LogWarning($"[Tip Cards] {where} has a hint of its own: \"{Plain(hint)}\". The new card is used; yours is kept, archived.");
            }

            bool Add(string id, string tip, string hint, string line, bool archived)
            {
                if (catalog.Find(id) != null) return false;
                catalog.tips.Add(Card(id, Plain(tip), Plain(hint), Plain(line), TipWhen.Always, Kind.Flavor, Until.NeverStops, Crest, onBoard: Plain(tip).Length > 0, archived: archived));
                done.Add("carried over \"" + (Plain(tip).Length > 0 ? Plain(tip) : Plain(line)).Replace("\n", " ") + "\"");
                return true;
            }
        }

        private static bool KnownPause(string line)
        {
            foreach (var (old, now) in PauseLines)
            {
                if (Plain(line) == now) return true;
                foreach (var one in old) if (Plain(line) == one) return true;
            }
            return false;
        }

        private static string Slug(string text)
        {
            var slug = new StringBuilder();
            foreach (char c in Plain(text).ToLowerInvariant())
            {
                if (char.IsLetterOrDigit(c)) slug.Append(c);
                else if (slug.Length > 0 && slug[slug.Length - 1] != '-') slug.Append('-');
                if (slug.Length >= 40) break;
            }
            return slug.ToString().Trim('-');
        }

        // Two cards with one id, or a card nobody can see.
        private static void Check(TipCatalog catalog)
        {
            var ids = new HashSet<string>();
            foreach (var tip in catalog.tips)
            {
                if (string.IsNullOrEmpty(tip.id)) Debug.LogWarning($"[Tip Cards] The card \"{tip.title}\" has no id: it can't be remembered.", catalog);
                else if (!ids.Add(tip.id)) Debug.LogWarning($"[Tip Cards] Two cards have the id '{tip.id}': only the first is found.", catalog);
            }
        }

        [MenuItem(Root + "Old Tips")]
        public static void Old() => Switch(false);

        [MenuItem(Root + "New Cards")]
        public static void New() => Switch(true);

        private static void Switch(bool on)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<TipCatalog>(AssetPath);
            if (catalog == null)
            {
                Debug.LogWarning("[Tip Cards] Run Set Up first.");
                return;
            }
            if (catalog.on != on)
            {
                catalog.on = on;
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssetIfDirty(catalog);
            }
            Debug.Log($"[Tip Cards] The {(on ? "new cards" : "old tips")} show.");
        }

        // ------------------------------------------------------------------ the open scene's own lines

        [MenuItem(Root + "Scene Lines: New Pause And Level-Up Words")]
        public static void NewLines() => SetLines(true);

        [MenuItem(Root + "Scene Lines: Back To The Old Words")]
        public static void OldLines() => SetLines(false);

        [MenuItem(Root + "Scene Lines: New Pause And Level-Up Words", true)]
        [MenuItem(Root + "Scene Lines: Back To The Old Words", true)]
        private static bool Stopped() => !EditorApplication.isPlaying;

        private static void SetLines(bool wanted)
        {
            int changed = 0;
            var pause = Object.FindAnyObjectByType<PauseMenu>(FindObjectsInactive.Include);
            if (pause != null)
            {
                var so = new SerializedObject(pause);
                var lines = so.FindProperty("tips");
                for (int i = 0; i < lines.arraySize; i++)
                {
                    var line = lines.GetArrayElementAtIndex(i);
                    foreach (var (old, now) in PauseLines)
                    {
                        bool isOld = System.Array.IndexOf(old, Plain(line.stringValue)) >= 0, isNew = Plain(line.stringValue) == now;
                        if (wanted ? !isOld : !isNew) continue;
                        line.stringValue = wanted ? now : old[0];
                        changed++;
                        break;
                    }
                }
                if (so.ApplyModifiedProperties()) EditorSceneManager.MarkSceneDirty(pause.gameObject.scene);
            }
            var notice = Object.FindAnyObjectByType<LevelUpNotice>(FindObjectsInactive.Include);
            if (notice != null)
            {
                var so = new SerializedObject(notice);
                foreach (var (field, old, now) in LevelLines)
                {
                    var text = so.FindProperty(field);
                    if (text == null) continue;
                    if (Plain(text.stringValue) == (wanted ? old : now))
                    {
                        text.stringValue = wanted ? now : old;
                        changed++;
                    }
                    else if (Plain(text.stringValue) != (wanted ? now : old))
                        Debug.LogWarning($"[Tip Cards] The level-up card's {field} was written by hand: left as it is.", notice);
                }
                if (so.ApplyModifiedProperties()) EditorSceneManager.MarkSceneDirty(notice.gameObject.scene);
            }
            if (pause == null && notice == null) Debug.LogWarning("[Tip Cards] No Pause Menu in the open scene (open 2 Game Scene): nothing changed.");
            else Debug.Log(changed > 0 ? $"[Tip Cards] {changed} lines changed in the open scene. SAVE THE SCENE to keep them." : "[Tip Cards] The scene's lines are like that already: nothing changed.");
        }
    }
}
