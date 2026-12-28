using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Game.Coins;
using Game.Combat;
using UnityEngine;

namespace Game.Bonus
{
    /// <summary>
    /// What both sides do in the boxing club's fights (plan/game/429-Gate2-Pressure-and-Gate3-Smash.md, 2026-12-28): one line for
    /// each fighter in Playtest/Boxing_Bouts.csv and one for every ten seconds in Playtest/Boxing_Windows.csv, next to the Saves
    /// folder. Only where the coins' playtest log is written too (the Editor, development builds, a build with playtest_log.txt).
    /// No player, no slot, nothing is sent anywhere. It only looks: it changes nothing in the fight.
    /// - Time counts only between the bells, while he stands, in reach, not paused.
    /// - Pressure and accuracy are kept apart: punches begun, punches that got out, punches that landed.
    /// - A punch of the player's is one movement of one hand at him, however often it touches him.
    /// </summary>
    public class BoutLog : MonoBehaviour
    {
        public const float WindowSeconds = 10f;

        public static bool On => CoinLog.Playtest && CoinSettings.I != null && CoinSettings.I.log;
        private static string Folder => TestFolder ?? Path.Combine(Application.persistentDataPath, "Playtest");
        /// <summary>A test's own lines go here instead (null: the player's folder).</summary>
        internal static string TestFolder;
        public static string BoutsPath => Path.Combine(Folder, "Boxing_Bouts.csv");
        public static string WindowsPath => Path.Combine(Folder, "Boxing_Windows.csv");

        /// <summary>One side's punches, and the time they took.</summary>
        public class Count
        {
            /// <summary>In reach, both able to box.</summary>
            public float active;
            public int tried, head, body, onGlove, counters;
            /// <summary>His: wind-ups, punches that flew, that landed, wind-ups that never flew, punches of his stopped or dodged.</summary>
            public int begun, thrown, landed, cancelled, stopped;
            public int Hits => head + body;
        }

        public readonly Count All = new();
        public readonly List<float> UpToPunch = new(), Between = new();
        public int LongestFree { get; private set; }
        public float LongestFreeSeconds { get; private set; }
        /// <summary>The two of his punches that came nearest together (seconds from one landing to the next).</summary>
        public float Closest { get; private set; } = 99f;
        /// <summary>The most of his punches that landed with less than a second between them.</summary>
        public int MostInARow { get; private set; }

        private SparringRound round;
        private PumpkinBoxer man;
        private string game, rules;
        private Count window = new();
        private readonly List<Count> windows = new();
        private int headWas, bodyWas, gloveWas, counterWas, begunWas, downsWas, free, row;
        private bool threw, winding, down;
        private float upFor = -1f, sinceDown, freeFor, lastLanded = -99f;
        private readonly Dictionary<Fist, bool> out_ = new();

        /// <summary>Follows this fighter till he's gone, then writes his lines.</summary>
        public static BoutLog Follow(SparringRound round, PumpkinBoxer man, string game, string rules)
        {
            if (!On || man == null) return null;
            var log = man.gameObject.AddComponent<BoutLog>();
            log.round = round;
            log.man = man;
            log.game = game;
            log.rules = rules;
            man.PunchEnded += log.OnEnded;
            return log;
        }

        private void OnEnded(PumpkinBoxer.Move move, PumpkinBoxer.Outcome outcome)
        {
            if (!round.Fighting) return;
            if (outcome != PumpkinBoxer.Outcome.Hit)
            {
                All.stopped++;
                window.stopped++;
                return;
            }
            All.landed++;
            window.landed++;
            Closest = Mathf.Min(Closest, Time.time - lastLanded);
            row = Time.time - lastLanded < 1f ? row + 1 : 1;
            lastLanded = Time.time;
            if (row > MostInARow) MostInARow = row;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || round == null || man == null || !round.Fighting) return;
            var cam = Camera.main;
            if (cam == null) return;

            // Knocked down: how long since the last time, and how soon he punches after he stands.
            bool nowDown = man.IsDown;
            if (man.Knockdowns != downsWas)
            {
                downsWas = man.Knockdowns;
                Between.Add(sinceDown);
                sinceDown = 0f;
            }
            if (down && !nowDown) upFor = 0f;
            down = nowDown;
            if (nowDown)
            {
                winding = threw = false;
                begunWas = man.Punches;
                Take();
                return;
            }
            sinceDown += dt;

            Take();
            var way = man.HeadPoint - cam.transform.position;
            way.y = 0f;
            bool near = way.magnitude <= Reach;
            if (near)
            {
                All.active += dt;
                window.active += dt;
            }
            if (upFor >= 0f && near) upFor += dt;

            // His punches: begun, flown, or never flown.
            if (man.Punches != begunWas)
            {
                if (winding) Cancelled();
                int more = man.Punches - begunWas;
                begunWas = man.Punches;
                All.begun += more;
                window.begun += more;
                winding = true;
                threw = false;
            }
            if (man.Throwing && !threw)
            {
                threw = true;
                winding = false;
                All.thrown++;
                window.thrown++;
                free = 0;
                freeFor = 0f;
                if (upFor >= 0f)
                {
                    UpToPunch.Add(upFor);
                    upFor = -1f;
                }
            }
            else if (winding && !man.WindingUp && !man.Throwing) Cancelled();
            if (near && !man.Throwing)
            {
                freeFor += dt;
                if (free > 0 && freeFor > LongestFreeSeconds) LongestFreeSeconds = freeFor;
            }

            foreach (var fist in Fist.All) Tried(fist, near);
            if (window.active >= WindowSeconds) Next();
        }

        // (An arm and a half: his place in the fight, a step back and one forward.)
        private float Reach => 1.6f * Mathf.Max(1f, man.SizeTimes);

        private void Cancelled()
        {
            winding = false;
            All.cancelled++;
            window.cancelled++;
        }

        // What landed on him since the last frame (the fighter sorts out one punch touching twice).
        private void Take()
        {
            int head = man.HeadHits - headWas, body = man.BodyShots - bodyWas, glove = man.GloveHits - gloveWas, counter = man.Counters - counterWas;
            headWas = man.HeadHits;
            bodyWas = man.BodyShots;
            gloveWas = man.GloveHits;
            counterWas = man.Counters;
            foreach (var c in new[] { All, window })
            {
                c.head += head;
                c.body += body;
                c.onGlove += glove;
                c.counters += counter;
            }
            if (head + body <= 0) return;
            free += head + body;
            if (free > LongestFree) LongestFree = free;
        }

        // One movement of a hand at his head or his middle, counted as it begins.
        private void Tried(Fist fist, bool near)
        {
            if (fist == null || !fist.isActiveAndEnabled) return;
            out_.TryGetValue(fist, out bool out1);
            var v = PumpkinBoxer.WorldVelocity(fist);
            float speed = v.magnitude;
            var head = man.HeadPoint - fist.Knuckles;
            var middle = head + Vector3.down * (0.42f * man.Size);
            float off = Mathf.Min(Vector3.Angle(v, head), Vector3.Angle(v, middle));
            if (out1)
            {
                if (speed < 1f || off > 80f) out_[fist] = false;
                return;
            }
            if (!near || speed < 2f || off > 35f || head.magnitude > 1.2f) return;
            out_[fist] = true;
            All.tried++;
            window.tried++;
        }

        private void Next()
        {
            windows.Add(window);
            window = new Count();
        }

        private void OnDestroy()
        {
            if (man != null) man.PunchEnded -= OnEnded;
            if (All.active < 1f) return;
            if (window.active >= 3f) windows.Add(window);
            Write();
        }

        private void Write()
        {
            try
            {
                Directory.CreateDirectory(Folder);
                string when = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
                string who = $"{when},{game},{man.name},{man.Difficulty},{rules}";
                float a = Mathf.Max(0.1f, All.active);
                Add(BoutsPath, "when,game,rival,level,rules,played_out,active_s,downs,you_tried,you_head,you_body,you_on_glove,you_counters,he_began,he_threw,he_landed,he_cancelled,he_was_stopped," +
                               "you_tried_per_s,you_hit_per_s,he_threw_per_s,up_to_punch_s,between_downs_s,your_longest_run,your_longest_run_s,his_closest_two_s,his_most_in_a_row,punched_away,went_through,gloves_closed,answers",
                    $"{who},{(round.PlayedOut ? 1 : 0)},{F(All.active)},{man.Knockdowns},{All.tried},{All.head},{All.body},{All.onGlove},{All.counters},{All.begun},{All.thrown},{All.landed},{All.cancelled},{All.stopped}," +
                    $"{F(All.tried / a)},{F(All.Hits / a)},{F(All.thrown / a)},{F(Middle(UpToPunch))},{F(Middle(Between))},{LongestFree},{F(LongestFreeSeconds)},{F(Closest)},{MostInARow},{man.Cuts},{man.WentThrough},{man.GlovesClosed},{man.Answers}");
                for (int i = 0; i < windows.Count; i++)
                {
                    var c = windows[i];
                    Add(WindowsPath, "when,game,rival,level,rules,window,active_s,you_tried,you_hit,you_on_glove,you_counters,he_began,he_threw,he_landed,he_cancelled",
                        $"{who},{i + 1},{F(c.active)},{c.tried},{c.Hits},{c.onGlove},{c.counters},{c.begun},{c.thrown},{c.landed},{c.cancelled}");
                }
            }
            catch (Exception e) { Debug.LogWarning($"[Boxing] The playtest log couldn't be written ({e.Message})."); }
        }

        private static float Middle(List<float> of)
        {
            if (of.Count == 0) return 0f;
            var sorted = new List<float>(of);
            sorted.Sort();
            return sorted[sorted.Count / 2];
        }

        private static void Add(string path, string header, string line)
        {
            if (!File.Exists(path)) File.WriteAllText(path, header + "\n");
            File.AppendAllText(path, line + "\n");
        }

        private static string F(float value) => value.ToString("0.00", CultureInfo.InvariantCulture);
    }
}
