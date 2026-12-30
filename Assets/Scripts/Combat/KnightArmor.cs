using System;
using System.Collections.Generic;
using Game.Leveling;
using Game.Saving;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// The Knight's armor (user 2026-11-26, Knight Armor Settings). Owner, 2026-12-28: "the armor piece after pick up does
    /// not stay with the knight, I want them to be permanent items" (docs/429-Permanent-Armor.md):
    /// - A piece put on in the Adventure belongs to the save slot for good. The slot's Unlocks say which ("Armor_Helmet");
    ///   nothing else keeps a list. Only Reset Progress and deleting the slot take them away.
    /// - Its stat counts always, also with the armor broken (Player Level adds it on top of candies and gloves).
    /// - Its armor is one pool, taken by hits before health (the player's damage action, Float Subtract Random with Player
    ///   Toughness, calls Absorb). What's left is kept through a revive, a room, a save read again and a slot switch
    ///   (Checkpoints' Armor Left), and is full again in a new Adventure.
    /// - Practice, Free Play, the gates, Dreamland and the boxing booths neither give a piece nor use the armor up.
    /// Her lost things (Keepsake:...) are still only found for the run.
    /// The save is read in two steps, as the Unlocks come after the checkpoint: Stage, then Restore (Save Manager).
    /// </summary>
    public static class KnightArmor
    {
        /// <summary>An owned piece's name in the slot's Unlocks starts with this ("Armor_Helmet").</summary>
        public const string KeyPrefix = "Armor_";

        /// <summary>What the save slot keeps besides the owned pieces (its Unlocks) and the armor left (its checkpoint).</summary>
        [Serializable]
        public class Saved
        {
            // 0: a save from before the pieces were permanent.
            public int version;
            // The whole set was put on once (its refill and its thanks came).
            public bool complete;
            public KnightArmorHunt hunt = new();
        }

        private const int CurrentVersion = 1;

        // What the pieces gave before 2026-12-28: an old save's armor left is a share of this.
        private static readonly Dictionary<string, float> OldArmor =
            new() { { "Helmet", 15f }, { "Chest", 25f }, { "Bracers", 15f }, { "Boots", 15f } };

        // The slot's pieces (made from its Unlocks), her things found this run, and both.
        private static readonly List<string> worn = new();
        private static readonly List<string> keepsakes = new();
        private static readonly List<string> found = new();
        private static Saved kept = new();

        // The checkpoint's part of the save, waiting for the Unlocks.
        private static string stagedIds;
        private static float stagedLeft = -1f;
        private static bool stagedNewRun;

        /// <summary>Armor left now (taken by hits before health).</summary>
        public static float Armor { get; private set; }

        /// <summary>All the armor the owned pieces give.</summary>
        public static float MaxArmor { get; private set; }

        /// <summary>The ids of the owned pieces, and of her lost things found this run.</summary>
        public static IReadOnlyList<string> Found => found;

        /// <summary>How many pieces the slot owns, and how many there are.</summary>
        public static int Owned => worn.Count;
        public static int PieceCount
        {
            get
            {
                int count = 0;
                var settings = KnightArmorSettings.Instance;
                if (settings != null) foreach (var piece in settings.Pieces) if (IsReal(piece)) count++;
                return count;
            }
        }

        /// <summary>The slot owns every piece.</summary>
        public static bool IsComplete => worn.Count > 0 && worn.Count >= PieceCount;

        /// <summary>A save slot's armor has been read.</summary>
        public static bool IsReady { get; private set; }

        /// <summary>Goes up each time a slot's armor is read or forgotten: what was begun for another one is no longer good.</summary>
        public static int Turn { get; private set; }

        /// <summary>How the slot's hunt stands (its rolls, dry rooms, pieces that wait). Changed it? Call Checkpoints.RunChanged.</summary>
        public static KnightArmorHunt Hunt => kept.hunt;

        /// <summary>The room the player is in ("" = none that can give a piece). The Knight Armor Hider says.</summary>
        public static string Room { get; set; } = "";

        /// <summary>Anything here changed (the HUD).</summary>
        public static event Action Changed;

        /// <summary>A hit took this much armor.</summary>
        public static event Action<float> TookHit;

        /// <summary>A hit took the last of the armor.</summary>
        public static event Action Broke;

        /// <summary>A piece was put on.</summary>
        public static event Action<KnightArmorSettings.Piece> Equipped;

        /// <summary>The last missing piece was put on, for the first time in this slot (after Equipped).</summary>
        public static event Action Completed;

        /// <summary>The run's armor was set anew (a new run, or the save read or forgotten): what's missing hides again.</summary>
        public static event Action RunSet;

        /// <summary>One of her lost things was found: how many now, of how many.</summary>
        public static event Action<int, int> KeepsakeFound;

        public static bool Has(string id) => found.Contains(id);

        /// <summary>Her lost things found this run.</summary>
        public static int KeepsakesFound => keepsakes.Count;

        /// <summary>
        /// Why armor can be neither earned nor used up right now, or null: the player is in their own Adventure.
        /// </summary>
        public static string WhyNot
        {
            get
            {
                if (!IsReady || !SaveManager.IsLoaded || !Unlocks.IsLoaded) return "no save slot is being played";
                if (Game.Bonus.Practice.HoldsSaves) return "practice";
                if (Game.Adventure.FreePlay.On) return "Free Play";
                if (Game.Dreamland.DreamSession.IsAway) return "Dreamland";
                if (Game.FaceWorkshop.FaceBout.Running != null || Game.Gates.BoxingGate.Running != null) return "a boxing match";
                string route = Game.Adventure.AdventureRun.Route;
                if (Game.Gates.GateRun.Current != null || (route != null && route.StartsWith("gate", StringComparison.Ordinal))) return "a gate";
                return null;
            }
        }

        /// <summary>One of her lost things is found (kept with the run). False if it already was.</summary>
        public static bool Collect(string id)
        {
            if (string.IsNullOrEmpty(id) || !id.StartsWith(KnightArmorSettings.KeepsakePrefix) || keepsakes.Contains(id)) return false;
            keepsakes.Add(id);
            Gather();
            Checkpoints.RunChanged();
            var settings = KnightArmorSettings.Instance;
            KeepsakeFound?.Invoke(KeepsakesFound, settings != null ? settings.KeepsakeCount : KeepsakesFound);
            return true;
        }

        /// <summary>
        /// A hit on the player of this much (after Toughness): the armor takes what it can, the rest is returned for
        /// health. No armor, or not in the Adventure: all of it is returned.
        /// </summary>
        public static float Absorb(float damage)
        {
            if (!(damage > 0f) || Armor <= 0f || WhyNot != null) return damage;
            float taken = Mathf.Min(damage, Armor);
            Armor -= taken;
            if (Armor < 0.01f) Armor = 0f;
            TookHit?.Invoke(taken);
            if (Armor <= 0f) Broke?.Invoke();
            Changed?.Invoke();
            // (Written a moment later with whatever else changed, never at every hit.)
            Checkpoints.RunChanged();
            return damage - taken;
        }

        /// <summary>Gives armor back, never more than the pieces hold. False: nothing to mend (or not now).</summary>
        public static bool Repair(float amount)
        {
            if (!(amount > 0f) || Armor >= MaxArmor || WhyNot != null) return false;
            Armor = Mathf.Min(Armor + amount, MaxArmor);
            Changed?.Invoke();
            Checkpoints.RunChanged();
            return true;
        }

        /// <summary>The points the owned pieces give a stat, also with the armor broken (Player Level adds them).</summary>
        public static float PointsFor(Stat stat)
        {
            if (worn.Count == 0) return 0f;
            var settings = KnightArmorSettings.Instance;
            if (settings == null) return 0f;
            float points = 0f;
            foreach (var id in worn)
            {
                var piece = settings.Find(id);
                if (piece != null && piece.stat == stat) points += piece.points;
            }
            return points;
        }

        /// <summary>
        /// Puts a piece on: it's the slot's for good, saved at once. Its armor comes on top of what's left; the last missing
        /// one makes the whole set new, once. Place: where it came from (Knight Armor Hunt). False if it's unknown, owned
        /// already, or not now (Why Not).
        /// </summary>
        public static bool Equip(string id, string place = "")
        {
            var settings = KnightArmorSettings.Instance;
            var piece = settings != null ? settings.Find(id) : null;
            if (!IsReal(piece) || worn.Contains(piece.id)) return false;
            string no = WhyNot ?? (Checkpoints.IsDying || Checkpoints.IsGameOver ? "the player is down" : null);
            if (no != null)
            {
                Debug.Log($"[Knight Armor] {piece.id} isn't put on: {no}.");
                return false;
            }
            bool done = false;
            SaveManager.HoldSaves();
            try
            {
                Unlocks.Add(KeyPrefix + piece.id);
                // (It can say no without a word.)
                if (!Unlocks.Has(KeyPrefix + piece.id)) return false;
                done = true;
                Wear();
                Armor = Mathf.Min(Armor + piece.armor, MaxArmor);
                kept.hunt.PutOn(piece.id, string.IsNullOrEmpty(place) ? Room : place, Room);
                bool first = IsComplete && !kept.complete;
                if (first)
                {
                    kept.complete = true;
                    Armor = MaxArmor;
                }
                // Its stat counts now; a raised health cap heals by as much (as a glove's does).
                PlayerLevel.GlovesChanged(true);
                Equipped?.Invoke(piece);
                if (first) Completed?.Invoke();
                Changed?.Invoke();
                Checkpoints.RunChanged();
                Debug.Log($"[Knight Armor] {piece.id} is the slot's for good ({worn.Count} of {PieceCount}, armor {Armor:0}/{MaxArmor:0}).");
            }
            finally { SaveManager.LetSavesGo(done); }
            return true;
        }

        // ------------------------------------------------------------------------------------------------- the save

        /// <summary>For the checkpoint in the save: her things found this run ("" = none). The pieces are in the Unlocks.</summary>
        public static string SaveIds => string.Join(",", keepsakes);

        /// <summary>For the save. Dying: as a game over would leave it (Checkpoints.IsDying).</summary>
        public static Saved ToSaveData(bool dying)
        {
            var hunt = kept.hunt.Copy();
            if (dying) hunt.NewRun();
            return new Saved { version = CurrentVersion, complete = kept.complete, hunt = hunt };
        }

        /// <summary>
        /// Step 1, from the checkpoint: nothing of the slot before is left, and this is kept till the Unlocks are read
        /// (Restore). Ids: her things, and in an old save the run's pieces. Armor Left below 0: all of it. New Run: the save
        /// was left at the boss, so it goes on as a new Adventure.
        /// </summary>
        public static void Stage(string ids, float armorLeft, bool newRun)
        {
            Clear();
            stagedIds = ids;
            stagedLeft = armorLeft;
            stagedNewRun = newRun;
        }

        /// <summary>
        /// Step 2, once the slot's Unlocks are read: its pieces, and the armor that was left. A save from before the pieces
        /// were permanent: the ones it has become the slot's, with the same share of their armor. Nothing is given and
        /// nothing is celebrated.
        /// </summary>
        public static void Restore(Saved saved)
        {
            string ids = stagedIds;
            float left = stagedLeft;
            bool newRun = stagedNewRun;
            Clear();
            kept = saved ?? new Saved();
            kept.hunt ??= new KnightArmorHunt();
            var settings = KnightArmorSettings.Instance;
            bool old = kept.version <= 0;

            var had = new List<string>();
            float oldMax = 0f;
            foreach (var part in (ids ?? "").Split(','))
            {
                string id = part.Trim();
                if (id.StartsWith(KnightArmorSettings.KeepsakePrefix, StringComparison.Ordinal))
                {
                    if (!newRun && !keepsakes.Contains(id)) keepsakes.Add(id);
                    continue;
                }
                // (Only an old save's list says what is owned: later on the Unlocks do, and nothing brings a piece back.)
                if (!old || settings == null || !IsReal(settings.Find(id)) || had.Contains(id)) continue;
                had.Add(id);
                Unlocks.Add(KeyPrefix + id);
                oldMax += OldArmor.TryGetValue(id, out float gave) ? gave : settings.Find(id).armor;
            }
            Wear();

            bool counts = !float.IsNaN(left) && !float.IsInfinity(left) && left >= 0f;
            if (newRun || !counts) Armor = MaxArmor;
            else if (old) Armor = oldMax > 0f ? MaxArmor * Mathf.Clamp01(left / oldMax) : MaxArmor;
            else Armor = Mathf.Min(left, MaxArmor);
            if (Armor < 0.01f) Armor = 0f;

            if (IsComplete) kept.complete = true;
            kept.version = CurrentVersion;
            kept.hunt.Tidy(IsMissing, settings != null ? KnightArmorHunt.MostDry(settings) : 0);
            if (newRun) kept.hunt.NewRun();
            IsReady = true;
            if (old && worn.Count > 0)
                Debug.Log($"[Knight Armor] An old save: {string.Join(", ", worn)} are the slot's for good now, armor {Armor:0.#}/{MaxArmor:0}.");
            PlayerLevel.ArmorRead();
            Changed?.Invoke();
            RunSet?.Invoke();
        }

        /// <summary>A new Adventure: the owned pieces stay on, their armor is full again, and the missing ones hide anew.</summary>
        public static void NewRun()
        {
            keepsakes.Clear();
            Wear();
            Armor = MaxArmor;
            kept.hunt.NewRun();
            PlayerLevel.GlovesChanged(false);
            Changed?.Invoke();
            RunSet?.Invoke();
        }

        /// <summary>The slot is let go of or emptied (Reset Progress, Switch Slot): nothing of it is left in memory.</summary>
        public static void Forget()
        {
            Clear();
            PlayerLevel.GlovesChanged(false);
            Changed?.Invoke();
            RunSet?.Invoke();
        }

        /// <summary>The slot doesn't own this piece yet.</summary>
        public static bool IsMissing(string id)
        {
            var settings = KnightArmorSettings.Instance;
            return settings != null && IsReal(settings.Find(id)) && !worn.Contains(id);
        }

        private static bool IsReal(KnightArmorSettings.Piece piece) => piece != null && !string.IsNullOrEmpty(piece.id) && piece.pickup != null;

        // What the slot wears, from its Unlocks.
        private static void Wear()
        {
            worn.Clear();
            MaxArmor = 0f;
            var settings = KnightArmorSettings.Instance;
            if (settings != null)
            {
                foreach (var piece in settings.Pieces)
                {
                    if (!IsReal(piece) || worn.Contains(piece.id) || !Unlocks.Has(KeyPrefix + piece.id)) continue;
                    worn.Add(piece.id);
                    MaxArmor += Mathf.Max(0f, piece.armor);
                }
            }
            Armor = Mathf.Clamp(Armor, 0f, MaxArmor);
            Gather();
        }

        private static void Gather()
        {
            found.Clear();
            found.AddRange(worn);
            found.AddRange(keepsakes);
        }

        private static void Clear()
        {
            worn.Clear();
            keepsakes.Clear();
            found.Clear();
            kept = new Saved();
            stagedIds = null;
            stagedLeft = -1f;
            stagedNewRun = false;
            Armor = 0f;
            MaxArmor = 0f;
            IsReady = false;
            Turn++;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Clear();
            Room = "";
        }
    }
}
