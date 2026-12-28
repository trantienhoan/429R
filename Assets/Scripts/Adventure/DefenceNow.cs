using System.Collections.Generic;
using UnityEngine;

namespace Game.Adventure
{
    /// <summary>
    /// What a run after a win asks of a fight right now (plan/game/429-Defence-Rebalance.md, 2026-12-27): the one place that
    /// reads the table in Protect The Green, Defence. The level is the run's own (Green Challenge), never the player's points
    /// or gear. Calm, a part switched off, or anywhere but the main Adventure's rooms and rooftop: everything is times 1.
    /// </summary>
    public static class DefenceNow
    {
        private static readonly ProtectSettings.DefenceLevel Calm = new();

        public static ProtectSettings.Defence Set => ProtectSettings.ChallengeOn ? ProtectSettings.I.defence : null;

        /// <summary>The main Adventure's own fights: not Free Play, practice, a bonus or special stage, a gate or Dreamland, nor before the run has set out.</summary>
        public static bool Here =>
            Game.Enemies.AdventureRoaches.InMainAdventure && AdventureRun.Route != "" && !Dreamland.DreamSession.IsAway;

        private static int LevelIf(bool part) => part && Here ? GreenChallenge.Now : 0;

        /// <summary>The level whose numbers an enemy starts with (0: as ever).</summary>
        public static int StatsLevel => LevelIf(Set is { stats: true });
        /// <summary>The level whose tactics an enemy starts with (0: it fights as ever).</summary>
        public static int TacticsLevel => LevelIf(Set is { tactics: true });
        /// <summary>The rooms go by the table's list.</summary>
        public static bool RoomsOn => LevelIf(Set is { rooms: true }) > 0;

        public static ProtectSettings.DefenceLevel Row(int level)
        {
            var rows = Set?.levels;
            return level > 0 && rows != null && level < rows.Length && rows[level] != null ? rows[level] : Calm;
        }

        /// <summary>The final boss's health times, or 0: the table isn't on for him (then it's the few percent a level from before).</summary>
        public static float BossTimes(int level) => level > 0 && Set is { boss: true } ? Mathf.Max(0.1f, Row(level).bossHealth) : 0f;

        /// <summary>What a room's Wraps are at this run's level.</summary>
        public static int Wraps(int wraps) => Whole(wraps * Mathf.Max(0f, Row(LevelIf(Set is { pay: true })).wraps));

        /// <summary>This room is one of the run's harder ones.</summary>
        public static bool Scheduled(string room) => RoomsOn && room != null && System.Array.IndexOf(Row(GreenChallenge.Now).rooms, room) >= 0;

        public static int ScheduledRooms => RoomsOn ? Row(GreenChallenge.Now).rooms.Length : 0;

        /// <summary>
        /// The room whose ordinary wave comes with its one staged move: a scheduled one that isn't a protection room (that one
        /// has its own changed form: never both), nor Snowball War (its own levels). Null: none.
        /// </summary>
        public static string StagedRoom
        {
            get
            {
                var now = RoomSets.Now;
                return now != null && !ProtectSettings.Is(now.kind) && now.kind != AdventureSettings.EncounterKind.Return && Scheduled(now.room) ? now.room : null;
            }
        }

        /// <summary>A hostile thing's share of its blow on the Knight, with the level's on top.</summary>
        public static float Hurt(float share = 1f) => share * Row(StatsLevel).enemyDamage;

        /// <summary>The next blow on the Knight does this share, with the level's on top (just before its damage event).</summary>
        public static void Share(float share = 1f)
        {
            float level = Hurt();
            if (!Mathf.Approximately(share * level, 1f)) Game.Combat.PlayerDamageShare.Next(share * level, level);
        }

        // Of the Knight's 120 health.
        private const float MostOfOneBlow = 100f;

        /// <summary>
        /// The level's extra never makes one blow a defeat from full health: over 100 it adds nothing (a mini roach's charge is
        /// about 105 as ever, and would be 120 and more at Defence III).
        /// </summary>
        public static float Survivable(float amount, float level) =>
            level > 1f && amount > MostOfOneBlow ? Mathf.Max(amount / level, MostOfOneBlow) : amount;

        private static string told = "";

        /// <summary>In the log once a run and level: what its fights ask, beside what the player has spent (for the playtests).</summary>
        public static void Tell()
        {
            int level = GreenChallenge.Now;
            string now = AdventureRun.Id + "." + level;
            if (level <= 0 || told == now || Set == null || !Here) return;
            told = now;
            var set = Set;
            var row = Row(level);
            Debug.Log($"[Defence] {row.name}: enemies x{row.enemyHealth} health, x{row.often} as often, x{row.enemyDamage} damage; mini bosses x{row.miniHealth}; " +
                      $"last boss x{row.bossHealth}; Wraps x{row.wraps}; harder rooms {string.Join(", ", row.rooms)}. " +
                      $"On: numbers {set.stats}, tactics {set.tactics}, rooms {set.rooms}, boss {set.boss}, Wraps {set.pay}. " +
                      $"The Knight: hits leave {Game.Leveling.PlayerLevel.DamageShare:0.00}, weapon +{Game.Leveling.PlayerLevel.WeaponDamageBonus}, " +
                      $"wear {Game.Leveling.PlayerLevel.WeaponWearShare:0.00}, speed {Game.Leveling.PlayerLevel.SpeedScale + Game.Coins.Endurance.Speed:0.00}. " +
                      "As ever: poison, the slimes' slides, boxes and bombs, the tree's own bugs' bites on it.");
        }

        /// <summary>Whole numbers: a half goes up.</summary>
        public static int Whole(float value) => Mathf.FloorToInt(value + 0.5f);

        /// <summary>A blow on the Knight as a whole number: at a level a half goes up, else as it always was (a half to the even one).</summary>
        public static float WholeBlow(float amount) => StatsLevel > 0 ? Mathf.Floor(amount + 0.5f) : Mathf.Round(amount);
    }
}
