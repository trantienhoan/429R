using System;
using System.Collections.Generic;
using Clover429;
using UnityEngine;

namespace Game.Menus
{
    /// <summary>When a tip card fits what the player is doing (Tip Coach looks). A card never shows when it doesn't.</summary>
    public enum TipWhen
    {
        Always,
        NoJabYet, CanPunch, SwingReady, UppercutReady, ThrowPower, SkillPoints, ShopReady, DrawingOn, ArmSwingOn,
        BookRoom, BugRoom, Rooftop, BossNear, RecipePot, SealedPath, SeedChest, RewardCandies, CanContinue, RevivesLeft,
        HoldingHammer, HoldingTwoHanded, HoldingBoong, HoldingElonBoong, HoldingBoneBoong, HoldingGreenBoong, HoldingBusBoong,
        HoldingCandleOut, HoldingBoongGun,
        AfterDeath, AfterOwnBlast, AfterWeaponBroke, AfterShieldBroke, AfterDrawingLost, AfterWebbed, FallenBee,
    }

    /// <summary>
    /// The Knight's tip cards (docs/429-Hands-and-Tips.md, 2026-12-24): one list for his board and the pause menu's Help.
    /// Tip Coach picks the one that fits. Resources/Tip Catalog; Tools > 429 Game > Menu > Tip Cards makes it. On off: the
    /// old lists on the Tip Board and the Pause Menu, as before.
    /// In the words, {Shop}, {Bag}, {Pause} and {Run} become the button they are on now.
    /// </summary>
    [CreateAssetMenu(menuName = "429 Game/Menu/Tip Catalog", fileName = "Tip Catalog")]
    public class TipCatalog : ScriptableObject
    {
        public const string ResourcePath = "Tip Catalog";

        /// <summary>What comes first when the board or Pause picks one by itself.</summary>
        public enum Kind { Retry, New, Basic, Flavor }

        /// <summary>When it stops coming up by itself (it can still be browsed to).</summary>
        public enum Until { Learned, ShownOnce, OnceARun, NeverStops }

        public enum Button { None, Shop, Bag, Pause, Run }

        public enum Theme { Any, Halloween, Christmas }

        [Serializable]
        public class Tip
        {
            [Tooltip("Never change it: the save remembers learned cards by it.")]
            public string id;
            public string title;
            [TextArea(1, 2)] public string detail;
            [Tooltip("Instead of the detail when it doesn't apply (arm swing without a button; no Next key). Empty: the detail.")]
            [TextArea(1, 2)] public string otherDetail;
            [Tooltip("The whole sentence for the pause menu. Empty: this card isn't shown there.")]
            [TextArea(1, 2)] public string pauseLine;
            public bool onBoard = true;
            [Tooltip("On the board the detail is there at once (else it shows at a touch).")]
            public bool detailAtOnce;
            public CloverIcon.Kind icon = CloverIcon.Kind.Star;
            [Tooltip("Shows this button's letter instead of the icon.")]
            public Button button;
            public Kind kind = Kind.Basic;
            public TipWhen when;
            public Until until;
            public Theme theme;
            [Tooltip("Never picked by itself, only found by browsing.")]
            public bool browseOnly;
            [Tooltip("Kept here, never shown.")]
            public bool archived;
        }

        [Tooltip("Untick to go back to the old tips on the Tip Board and the Pause Menu.")]
        public bool on = true;
        [Tooltip("A small Next key under the Knight's board, for a ray or a finger.")]
        public bool nextKey = true;
        [Tooltip("The board's first card each time the game is launched.")]
        public Tip opening = new();
        [Tooltip("Shown when nothing else fits.")]
        public string boardFallback = "curious";
        public string pauseFallback = "fist-note";
        public List<Tip> tips = new();

        private static TipCatalog instance;
        private static bool looked;

        /// <summary>The catalog when it's there and on, else null (the old lists).</summary>
        public static TipCatalog I
        {
            get
            {
                if (instance == null && !looked)
                {
                    looked = true;
                    instance = Resources.Load<TipCatalog>(ResourcePath);
                }
                return instance != null && instance.on ? instance : null;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            looked = false;
        }

        public Tip Find(string id)
        {
            foreach (var tip in tips) if (tip.id == id) return tip;
            return null;
        }
    }
}
