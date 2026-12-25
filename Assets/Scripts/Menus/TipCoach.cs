using System.Collections.Generic;
using Game.Adventure;
using Game.Combat;
using Game.Enemies;
using Game.Leveling;
using Game.Locomotion;
using Game.Paths;
using Game.PlayGround;
using Game.Saving;
using Game.Shopping;
using Game.Themes;
using Game.Weapons;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Game.Menus
{
    /// <summary>
    /// Picks the Tip Catalog's card that fits: for the Knight's board when he appears, and for Pause when it opens. Never by
    /// itself in between. First something that just went wrong, then something new, then basics not done yet, then the rest;
    /// not one of the last five shown if there's another. A card stops coming up once the player has done what it says
    /// (Did); that's remembered in the save slot, once a card, like the tutorials (Show Once). What went wrong is kept until
    /// the next board (he only stands at the start of a run), or another slot.
    /// </summary>
    public static class TipCoach
    {
        private const string Prefix = "Tip.";
        private const int Remembered = 5;

        // Cards learned: in the save slot being played (before one is read: only since the launch).
        private static readonly HashSet<string> learned = new();
        private static readonly HashSet<string> shownThisRun = new();
        private static readonly HashSet<TipWhen> happened = new();
        private static readonly List<string> recent = new();
        private static readonly List<TipCatalog.Tip> pool = new();
        private static readonly List<GameObject> held = new();
        private static readonly List<XRBaseInteractor> grabbers = new();
        private static ArmSwingMoveProvider armSwing;

        /// <summary>Tests: only this counts as fitting (null: as the game is).</summary>
        public static System.Func<TipWhen, bool> TestNow;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            learned.Clear();
            TestNow = null;
            armSwing = null;
            ForgetSlot();
        }

        // (After every class has cleared its events for this launch.)
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Listen()
        {
            if (TipCatalog.I == null) return;
            KnightArmor.RunSet += shownThisRun.Clear;
            PlayerLevel.CandyEaten += _ =>
            {
                Did("keep-wrap");
                if (RewardChest.Current != null) Did("your-prize");
            };
            EnemyHitDamage.AnyHit += OnHit;
            EnemyHitDamage.Died += OnBroke;
            PlayerEvents.Died += free =>
            {
                Happened(TipWhen.AfterDeath);
                if (!free && Checkpoints.RevivesLeft > 0) Did("lucky-coin");
            };
            LevelUpMenu.Opened += () => Did("spend-points");
            PlayerBuffs.Given += buff =>
            {
                if (PlayerBuffs.MakesHigh(buff)) Did("light-boong");
            };
            Checkpoints.Resumed += () => Did("continue-save");
            Cauldron.RecipeRevealed += _ => Did("witch-recipe");
            AdventureRun.Changed += () =>
            {
                if (!string.IsNullOrEmpty(AdventureRun.Pending)) Did("bonus-round");
            };
            GuardShield.Raised += () =>
            {
                Did("guard-up");
                if (happened.Contains(TipWhen.AfterShieldBroke)) Did("shield-broken");
            };
            GuardShield.Broke += () => Happened(TipWhen.AfterShieldBroke);
            HotHands.Changed += hot =>
            {
                if (hot) Did("hot-hands");
            };
            FairyShape.Drawn += lost =>
            {
                Did("draw-air");
                if (lost) Happened(TipWhen.AfterDrawingLost);
            };
            FairyShape.Punched += () => Did("send-flying");
            Shop.AnyPurchased += (_, item, _, _) =>
            {
                if (item != null && item.WorldPrefab != null && item.WorldPrefab.CompareTag("Weapon")) Did("spend-wraps");
            };
        }

        private static void OnHit(EnemyHitDamage enemy, HitResult hit)
        {
            if (enemy == null || !enemy.LastHitByPlayer) return;
            if (enemy.LastHitSource == EnemyHitDamage.HitSource.Fist) Did("empty-hands");
            else if (enemy.LastHitSource == EnemyHitDamage.HitSource.Thrown && !enemy.IsFurniture)
            {
                Did("book-throw");
                if (!learned.Contains("snowball-return") && enemy.GetComponentInParent<PumpkinBossBrain>() != null) Did("snowball-return");
            }
        }

        // A weapon worn out in the hand (or just thrown).
        private static void OnBroke(EnemyHitDamage thing)
        {
            if (thing == null || !thing.IsFurniture || happened.Contains(TipWhen.AfterWeaponBroke) || !thing.CompareTag("Weapon")) return;
            if (thing.TryGetComponent(out UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable grab) && HeldThings.InUse(grab))
                Happened(TipWhen.AfterWeaponBroke);
        }

        /// <summary>The player did what this card says: it stops coming up in this save slot.</summary>
        public static void Did(string id)
        {
            if (TipCatalog.I == null || Game.Bonus.Practice.On || !learned.Add(id)) return;
            if (ShowOnce.HasSlot) ShowOnce.Remember(Prefix + id);
        }

        /// <summary>Whether the player has done what this card says.</summary>
        public static bool Knows(string id) => learned.Contains(id);

        /// <summary>Something went wrong that a card helps with.</summary>
        public static void Happened(TipWhen what)
        {
            if (TipCatalog.I != null && !Game.Bonus.Practice.On) happened.Add(what);
        }

        /// <summary>A save slot was read (Show Once), or every tutorial was forgotten: what its player has learned.</summary>
        public static void UseSlot(IEnumerable<string> seen)
        {
            learned.Clear();
            if (seen != null)
                foreach (var key in seen)
                    if (key.StartsWith(Prefix, System.StringComparison.Ordinal)) learned.Add(key.Substring(Prefix.Length));
            ForgetSlot();
        }

        private static void ForgetSlot()
        {
            recent.Clear();
            shownThisRun.Clear();
            happened.Clear();
        }

        // ------------------------------------------------------------------ picking

        /// <summary>The card for the board (or for Pause) now; null when the catalog is off.</summary>
        public static TipCatalog.Tip Pick(bool forPause)
        {
            var catalog = TipCatalog.I;
            if (catalog == null) return null;
            LookAtHands();
            // Twice: the second time the last five count too. What doesn't fit never does.
            for (int again = 0; again < 2; again++)
            {
                for (var kind = TipCatalog.Kind.Retry; kind <= TipCatalog.Kind.Flavor; kind++)
                {
                    pool.Clear();
                    foreach (var tip in catalog.tips)
                    {
                        if (tip.kind != kind || tip.browseOnly || !On(tip, forPause) || Over(tip) || (again == 0 && recent.Contains(tip.id))) continue;
                        if (Fits(tip)) pool.Add(tip);
                    }
                    if (pool.Count > 0) return Shown(pool[Random.Range(0, pool.Count)]);
                }
            }
            return catalog.Find(forPause ? catalog.pauseFallback : catalog.boardFallback) ?? catalog.opening;
        }

        /// <summary>The board's next card after this one, in the catalog's order: everything that fits, learned or not.</summary>
        public static TipCatalog.Tip Next(TipCatalog.Tip after)
        {
            var catalog = TipCatalog.I;
            if (catalog == null || catalog.tips.Count == 0) return after;
            LookAtHands();
            int count = catalog.tips.Count, from = catalog.tips.IndexOf(after);
            for (int i = 1; i <= count; i++)
            {
                var tip = catalog.tips[(from + i + count) % count];
                if (On(tip, false) && Fits(tip)) return Shown(tip);
            }
            return after;
        }

        private static TipCatalog.Tip Shown(TipCatalog.Tip tip)
        {
            recent.Remove(tip.id);
            recent.Add(tip.id);
            if (recent.Count > Remembered) recent.RemoveAt(0);
            if (tip.until == TipCatalog.Until.ShownOnce) Did(tip.id);
            else if (tip.until == TipCatalog.Until.OnceARun)
            {
                shownThisRun.Add(tip.id);
                happened.Remove(tip.when);
            }
            return tip;
        }

        private static bool On(TipCatalog.Tip tip, bool forPause) =>
            !tip.archived && (forPause ? !string.IsNullOrEmpty(tip.pauseLine) : tip.onBoard);

        private static bool Over(TipCatalog.Tip tip) => tip.until switch
        {
            TipCatalog.Until.NeverStops => false,
            TipCatalog.Until.OnceARun => shownThisRun.Contains(tip.id),
            _ => learned.Contains(tip.id),
        };

        /// <summary>Whether the card fits the theme and what's going on now.</summary>
        public static bool Fits(TipCatalog.Tip tip)
        {
            if (tip.theme != TipCatalog.Theme.Any && ThemeState.Is("Christmas") != (tip.theme == TipCatalog.Theme.Christmas)) return false;
            return TestNow != null ? TestNow(tip.when) : Now(tip.when);
        }

        // Only asked when a card is picked, so looking around the scene is fine.
        private static bool Now(TipWhen when)
        {
            var level = PlayerLevel.Instance;
            switch (when)
            {
                case TipWhen.Always: return true;
                case TipWhen.NoJabYet: return !Fist.JabUnlocked;
                case TipWhen.CanPunch: return Gloves.CanPunch;
                case TipWhen.SwingReady: return Fist.SwingUnlocked && Gloves.CanPunch;
                case TipWhen.UppercutReady: return Fist.UppercutUnlocked && Gloves.CanPunch;
                case TipWhen.ThrowPower: return level != null && PlayerLevel.ExplodingThrows;
                case TipWhen.SkillPoints: return level != null && level.UnspentPoints > 0;
                case TipWhen.ShopReady: return Shop.AllAvailable && Shop.Main != null && Shop.Main.Available && !Game.Dreamland.DreamSession.IsAway;
                case TipWhen.DrawingOn: return FairyHandsSettings.Instance.FingerLight;
                case TipWhen.ArmSwingOn: return Swing != null && Swing.Mode != ArmSwingMoveProvider.SwingMode.Off;
                case TipWhen.BookRoom: return AdventureRun.Room == "Living Room";
                case TipWhen.BugRoom: return AdventureRun.Room is "Bedroom" or "Living Room" or "Playroom";
                case TipWhen.Rooftop: return AdventureRun.Room == "Rooftop";
                case TipWhen.BossNear: return Checkpoints.AtBoss || RooftopRest.Current != null;
                case TipWhen.RecipePot:
                    foreach (var pot in Object.FindObjectsByType<Cauldron>(FindObjectsSortMode.None)) if (!pot.RecipeKnown) return true;
                    return false;
                case TipWhen.SealedPath:
                    foreach (var seal in Object.FindObjectsByType<SeedLock>(FindObjectsSortMode.None)) if (seal.IsSealed) return true;
                    return false;
                case TipWhen.SeedChest:
                    foreach (var chest in Object.FindObjectsByType<KnightArmorChest>(FindObjectsSortMode.None)) if (!chest.Opened) return true;
                    return false;
                case TipWhen.RewardCandies: return RewardChest.Current != null && RewardChest.CandiesMade > 0;
                case TipWhen.CanContinue: return !Checkpoints.IsGameOver && !string.IsNullOrEmpty(Checkpoints.GoesOnFrom(Checkpoints.Current));
                case TipWhen.RevivesLeft: return Checkpoints.RevivesLeft > 0;
                case TipWhen.HoldingHammer: return Holds<TriggeredBoost>(out _);
                case TipWhen.HoldingTwoHanded: return Holds<TwoHandedGrip>(out _);
                case TipWhen.HoldingBoong: return Holds<BoongSmoke>(out _);
                case TipWhen.HoldingElonBoong: return Boong(Buff.ElonBoong);
                case TipWhen.HoldingBoneBoong: return Boong(Buff.BoneBoong);
                case TipWhen.HoldingGreenBoong: return Boong(Buff.GreenBoong);
                case TipWhen.HoldingBusBoong: return Boong(Buff.BusBoong);
                case TipWhen.HoldingCandleOut: return Holds<Lighter>(out var candle) && !candle.IsLit;
                case TipWhen.HoldingBoongGun: return Holds<Overheat>(out _);
                case TipWhen.AfterWeaponBroke: return happened.Contains(when) && level != null && level.Points(Stat.WeaponEfficiency) == 0;
                case TipWhen.AfterWebbed: return PlayerWeb.Rings > 0;
                case TipWhen.FallenBee:
                    foreach (var bug in Object.FindObjectsByType<SpiderBrain>(FindObjectsSortMode.None))
                        if (!bug.IsFlying && bug.name.StartsWith("Bee", System.StringComparison.OrdinalIgnoreCase)) return true;
                    return false;
                default: return happened.Contains(when);
            }
        }

        private static ArmSwingMoveProvider Swing => armSwing != null ? armSwing : armSwing = Object.FindAnyObjectByType<ArmSwingMoveProvider>();

        private static bool Boong(Buff buff) => (Holds<BoongSmoke>(out var boong) && boong.Gives == buff) || PlayerBuffs.IsActive(buff);

        // What the two hands hold now.
        private static void LookAtHands()
        {
            held.Clear();
            foreach (var fist in Fist.All)
            {
                if (fist == null) continue;
                fist.GetComponentsInChildren(false, grabbers);
                foreach (var hand in grabbers)
                    foreach (var thing in hand.interactablesSelected)
                        if (thing != null && thing.transform != null) held.Add(thing.transform.gameObject);
            }
            grabbers.Clear();
        }

        private static bool Holds<T>(out T part) where T : Component
        {
            foreach (var thing in held)
            {
                part = thing != null ? thing.GetComponentInChildren<T>() : null;
                if (part != null) return true;
            }
            part = null;
            return false;
        }

        // ------------------------------------------------------------------ words

        /// <summary>The card's detail as it is now (another one when its button isn't used).</summary>
        public static string Detail(TipCatalog.Tip tip) => Words(Other(tip) ? tip.otherDetail : tip.detail);

        /// <summary>The card's sentence for Pause.</summary>
        public static string PauseLine(TipCatalog.Tip tip) => Words(Other(tip) ? tip.otherDetail : tip.pauseLine);

        /// <summary>The card's words name its button now (not when walking needs no button).</summary>
        public static bool NamesButton(TipCatalog.Tip tip) => tip.button != TipCatalog.Button.None && !Other(tip);

        private static bool Other(TipCatalog.Tip tip)
        {
            if (string.IsNullOrEmpty(tip.otherDetail)) return false;
            if (tip.when == TipWhen.ArmSwingOn) return Swing != null && Swing.Mode == ArmSwingMoveProvider.SwingMode.NoButton;
            return TipCatalog.I != null && !TipCatalog.I.nextKey;
        }

        /// <summary>The theme's words, with each {Shop}, {Bag}, {Pause} and {Run} as the button it is on now.</summary>
        public static string Words(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            if (text.IndexOf('{') >= 0)
                for (var button = TipCatalog.Button.Shop; button <= TipCatalog.Button.Run; button++)
                {
                    string mark = "{" + button + "}";
                    if (text.Contains(mark)) text = text.Replace(mark, ButtonName(button));
                }
            return ThemeWords.Text(text);
        }

        /// <summary>The button this is on now, e.g. "B"; its own name when it isn't a lettered one.</summary>
        public static string ButtonName(TipCatalog.Button button)
        {
            var action = button switch
            {
                TipCatalog.Button.Shop => Shop.Main != null ? Shop.Main.OpenAction : null,
                TipCatalog.Button.Bag => Found<Game.Inventory.WristInventoryUI>()?.ShowAction,
                TipCatalog.Button.Pause => Found<PauseMenu>()?.OpenAction,
                TipCatalog.Button.Run => Swing != null ? Swing.SwingAction : null,
                _ => null,
            };
            return Letter(action) ?? "the " + button + " button";
        }

        private static T Found<T>() where T : Component => Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);

        /// <summary>A, B, X or Y when the action is on one of them, else null.</summary>
        public static string Letter(InputAction action)
        {
            if (action == null) return null;
            foreach (var binding in action.bindings)
            {
                string path = binding.effectivePath;
                if (string.IsNullOrEmpty(path)) continue;
                path = path.ToLowerInvariant();
                bool left = path.Contains("{lefthand}"), right = path.Contains("{righthand}");
                if (!left && !right) continue;
                if (path.Contains("primarybutton")) return left ? "X" : "A";
                if (path.Contains("secondarybutton")) return left ? "Y" : "B";
            }
            return null;
        }
    }
}
