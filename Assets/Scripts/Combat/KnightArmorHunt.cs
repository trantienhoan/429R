using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// How the hunt for the Knight's armor stands in a save slot (owner, 2026-12-28: "I want them to be permanent items";
    /// docs/429-Permanent-Armor.md): what this run's rooms have rolled already, how many rooms gave nothing new, and the
    /// pieces already won by a roll but not put on yet. Only names and numbers, and no Unity time or scene in it: the Knight
    /// Armor Hider plays by it, and so does the simulation in the Editor test.
    /// Which pieces the player owns is not in here: the slot's Unlocks say that (Knight Armor).
    /// </summary>
    [Serializable]
    public class KnightArmorHunt
    {
        /// <summary>What can give a piece.</summary>
        public enum Source { Furniture, Chest, Secret, MiniBoss, FatPumpkin, FinalBoss }

        public const string Storage = "Storage", Bedroom = "Bedroom", LivingRoom = "Living Room", Playroom = "Playroom",
            Rooftop = "Rooftop", Boss = "Boss";

        /// <summary>The rooms whose end counts for the protection against bad luck.</summary>
        public static readonly string[] MainRooms = { Storage, Bedroom, LivingRoom, Playroom };

        /// <summary>Main rooms finished in a row without a new piece (kept through deaths and runs).</summary>
        public int dry;
        /// <summary>"room:source" rolled this run: a save read again, or a set that comes twice, never rolls again.</summary>
        public List<string> rolled = new();
        /// <summary>Main rooms of this run that were counted (or where a piece was put on: that one isn't dry).</summary>
        public List<string> done = new();
        /// <summary>Where this run's pieces came from, one entry a piece (a room has only so many).</summary>
        public List<string> got = new();
        /// <summary>Won by a roll and not put on yet: they come again, without a roll, until they are.</summary>
        public List<string> waiting = new();

        // ------------------------------------------------------------------------------------------------- the rooms

        // The GAMESTAGES states of each room, all of them: some last only a frame, and the hider looks once a frame. "" = no
        // room (the start, a gate, a game over). States that aren't here (Checkpoint?, the rooftop's fights, which a gate has
        // too) change nothing.
        private static readonly Dictionary<string, string[]> States = new()
        {
            { Storage, new[]
            {
                "Clean Stage 1", "2 - The BR", "CP Bedroom", "BRM_COME", "Green Path Arrive - Start", "MiniBR_MagicTable",
                "Smoke Wait", "Smoke Wait 3", "Smoke P Wait", "Mini Stuffs", "Mini Stuffs Chaos", "Mini Pumpkins",
                "Boss Escape Mini", "Mini Enemy", "Green Path - Storage"
            } },
            { Bedroom, new[]
            {
                "Clean Mini", "Green Path Out - Storage", "BR_Mini_GO", "2.5 - BR", "CP 2.5 - BR",
                "Green Path Arrive - Storage", "Pumpkin_5", "BR_Magic_Table", "SmokeC Wait", "Smoke Wait 2", "SmokeP Wait 2",
                "BR_Stuffs", "BR_Chaos", "BR_Pumpkins", "Boss Escape BR", "Enemy1 - Wait", "Green Path - Bedroom"
            } },
            { LivingRoom, new[]
            {
                "Clean Enemy 1", "Green Path Out - Bedroom", "BR_GO", "Green Path Arrive - Bedroom", "Bonus Round BR",
                "3 - LivingRoom", "CP LivingRoom", "Magic_Table", "Smoke C Wait", "Smoke S Wait", "LR - Stuffs", "LR - Chaos",
                "Boss Escape LR", "Enemy2 - Wait", "Green Path - Living Room"
            } },
            { Playroom, new[]
            {
                "Clean Enemy 2", "Green Path Out - Living Room", "LR_GO", "Scale LR", "CP Scale LR", "CP Scale LR Size",
                "Green Path Arrive - Living Room", "Bonus Round LR", "Pumpkin_7", "Smoke Chaos", "Smoke Stuffs", "Jenga Tower",
                "Jenga Tower 2", "Boss Escape Jenga", "Enemy 3 Stuffs", "Green Path - Playroom"
            } },
            { Rooftop, new[]
            {
                "Clean Enemy 3", "Green Path Out - Playroom", "LR GO 4", "Green Path Arrive - Playroom", "Bonus Round PR",
                "Rooftop_ON", "CP Rooftop"
            } },
            { Boss, new[]
            {
                "CP Boss", "CP Boss Lid", "clean it", "BOSS", "wait", "fairy reward", "Thank For Playing"
            } },
            { "", new[]
            {
                "Init - Stage1", "Walk Tuttorial", "Move to Fairy", "Send death", "Stage 1 - The Start", "Green Path - Start",
                "Green Path Out - Start", "Game Over", "Restart Loop", "clean all", "Demo End", "Demo Store", "Door Shortcut",
                "Gate 3 Pick", "Clean for Path 1", "Clean for Path 2", "Clean for Path 3", "Demo? Path 1", "Demo? Path 2",
                "Demo? Path 3", "Re-Create Stuffs Hodler", "Path 2 Holder", "Path 3 Holder", "Path 1 ON", "Path 2 ON",
                "Path 3 ON", "Tween PlayGroundZ", "Destroy PlayGroundZ", "Enemy 4 - Get the Seed", "Rooftop_ON PG",
                "Tween PlayGroundZ To Boss", "Destroy PlayGroundZ To Boss", "Boss PG"
            } },
        };

        // The states that only come once a room's fight is won: its green path, or (no path) what follows it.
        private static readonly Dictionary<string, string[]> Ends = new()
        {
            { Storage, new[] { "Green Path - Storage", "Clean Mini", "Green Path Out - Storage" } },
            { Bedroom, new[] { "Green Path - Bedroom", "Clean Enemy 1", "Green Path Out - Bedroom" } },
            { LivingRoom, new[] { "Green Path - Living Room", "Clean Enemy 2", "Green Path Out - Living Room" } },
            { Playroom, new[] { "Green Path - Playroom", "Clean Enemy 3", "Green Path Out - Playroom" } },
        };

        /// <summary>The room this GAMESTAGES state is in, "" for a place that is none, null when it says nothing.</summary>
        public static string RoomOf(string state) => Find(States, state);

        /// <summary>The main room this GAMESTAGES state means the end of, or null.</summary>
        public static string RoomEndedBy(string state) => Find(Ends, state);

        private static string Find(Dictionary<string, string[]> lists, string state)
        {
            foreach (var pair in lists)
                if (Array.IndexOf(pair.Value, state) >= 0) return pair.Key;
            return null;
        }

        /// <summary>
        /// Where a piece from here counts as found: its room, which has only so many (Pieces Per Room). A secret room and
        /// the last boss's reward are places of their own.
        /// </summary>
        public static string PlaceOf(string room, Source source) =>
            source == Source.Secret ? room + " (secret)" : source == Source.FinalBoss ? room + " (won)" : room;

        // ------------------------------------------------------------------------------------------------- the rolls

        /// <summary>The next seed chest (or the last boss) gives a missing piece for sure.</summary>
        public bool Sure(KnightArmorSettings settings) => settings.SureRooms > 0 && dry >= settings.SureRooms;

        /// <summary>The dry rooms are counted up to here: more would change nothing.</summary>
        public static int MostDry(KnightArmorSettings settings) => Mathf.Max(0, Mathf.Max(settings.SureRooms, settings.DryRooms));

        /// <summary>How likely this source gives one now.</summary>
        public float Chance(KnightArmorSettings settings, Source source)
        {
            bool late = settings.DryRooms > 0 && dry >= settings.DryRooms;
            switch (source)
            {
                case Source.Furniture: return late ? Mathf.Max(settings.RoomChance, settings.DryRoomChance) : settings.RoomChance;
                case Source.Chest:
                    return Sure(settings) ? 1f : late ? Mathf.Max(settings.ChestChance, settings.DryChestChance) : settings.ChestChance;
                case Source.Secret: return settings.SecretRoomChance;
                case Source.MiniBoss: return settings.MiniBossChance;
                case Source.FatPumpkin: return settings.FatPumpkinChance;
                case Source.FinalBoss: return Sure(settings) ? 1f : settings.FinalBossChance;
                default: return 0f;
            }
        }

        /// <summary>The place can still give one: Lying = pieces of it hidden or lying there now.</summary>
        public bool HasSpace(KnightArmorSettings settings, string place, int lying)
        {
            int count = lying;
            foreach (string at in got) if (at == place) count++;
            return count < settings.PiecesPerRoom;
        }

        /// <summary>
        /// Rolls it, once a run for each source of a room (a fat pumpkin: each time one bursts). Luck: 0 to 1, small = lucky.
        /// </summary>
        public bool Roll(KnightArmorSettings settings, Source source, string room, float luck)
        {
            if (string.IsNullOrEmpty(room)) return false;
            if (source != Source.FatPumpkin)
            {
                string key = room + ":" + source;
                if (rolled.Contains(key)) return false;
                rolled.Add(key);
            }
            return luck < Chance(settings, source);
        }

        // ------------------------------------------------------------------------------------------------- what happens

        /// <summary>A main room is finished: one more dry one, unless a piece was put on in it. False: counted already.</summary>
        public bool RoomDone(KnightArmorSettings settings, string room, bool piecesMissing)
        {
            if (Array.IndexOf(MainRooms, room) < 0 || done.Contains(room)) return false;
            done.Add(room);
            dry = piecesMissing ? Mathf.Min(dry + 1, MostDry(settings)) : 0;
            return true;
        }

        /// <summary>A piece was put on. Place: where it came from; room: where the player is.</summary>
        public void PutOn(string id, string place, string room)
        {
            dry = 0;
            waiting.Remove(id);
            if (!string.IsNullOrEmpty(place)) got.Add(place);
            if (Array.IndexOf(MainRooms, room) >= 0 && !done.Contains(room)) done.Add(room);
        }

        /// <summary>A new Adventure: its rooms can give again. The dry rooms and what waits stay.</summary>
        public void NewRun()
        {
            rolled.Clear();
            done.Clear();
            got.Clear();
        }

        /// <summary>As read from a file: nothing missing, nothing twice, nothing out of range.</summary>
        public void Tidy(Predicate<string> stillMissing, int mostDry)
        {
            rolled ??= new List<string>();
            done ??= new List<string>();
            got ??= new List<string>();
            waiting ??= new List<string>();
            dry = Mathf.Clamp(dry, 0, Mathf.Max(0, mostDry));
            for (int i = waiting.Count - 1; i >= 0; i--)
                if (waiting.IndexOf(waiting[i]) != i || !stillMissing(waiting[i])) waiting.RemoveAt(i);
        }

        public KnightArmorHunt Copy() => new()
        {
            dry = dry, rolled = new List<string>(rolled), done = new List<string>(done), got = new List<string>(got),
            waiting = new List<string>(waiting),
        };
    }
}
