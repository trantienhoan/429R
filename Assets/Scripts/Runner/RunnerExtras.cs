using System.Collections.Generic;
using Game.Bonus;
using UnityEngine;

namespace Game.Runner
{
    /// <summary>
    /// What makes one back road run differ from the next (docs/429-Special-Stages.md P1-7, 2026-12-22; Stage Trials >
    /// Runner, every part with its own switch):
    /// - Pick-ups: a candy magnet (candies come flying for some seconds) and a Fairy shield (smashes the one barrel or bug
    ///   it takes) lie in a free lane now and then. While one works a ring lies round the player's feet and its seconds are
    ///   by the score; the last ones blink and tick. A run that took one goes on its own best list.
    /// - Scenery: the roadside changes at 100, 250, 500 and 1,000 m (forest, candy village, clouds, giant pumpkins), then a
    ///   mix. Only the props beside the road: the road, the speed and the rows are the same.
    /// - The stumble gag: now and then the giant trips behind the player: a sound from behind and its shadow falls over the
    ///   road ahead for a moment. It isn't slower or faster for it.
    /// Back Road Runner puts it on the road when the giant drops; it goes with the road.
    /// </summary>
    public class RunnerExtras : MonoBehaviour
    {
        public enum Kind { Magnet, Shield }

        private StageTrials.RunnerTrial trial;
        private BackRoadRunner runner;
        private RunnerRoad road;
        private TrialCard card;
        private Kind lying;
        private bool lies, stopped;
        // A riddle's prizes (shown by a picture and seconds, not by a word), and where a magnet won there starts.
        private bool magnetWon, shieldWon;
        private float magnetFrom = float.NaN;
        private float nextPickup, magnetUntil, shieldUntil, freeUntil, nextStumble, firstTrip = float.MaxValue, shadowAt = -10f;
        private int lastTick;
        private MeshRenderer ring, shadow;
        private MaterialPropertyBlock block;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly float[] Lanes = { -1.6f, 0f, 1.6f };
        private const float PickHeight = 1.05f, PickReach = 0.75f, ShadowSeconds = 1.3f;

        /// <summary>Pick-ups taken this run.</summary>
        public int Taken { get; private set; }
        public int Saves { get; private set; }
        public int Stumbles { get; private set; }

        public bool MagnetOn => Time.time < magnetUntil;
        public bool ShieldOn => Time.time < shieldUntil;

        /// <summary>A bump now is taken by the shield (or comes right after one it took).</summary>
        public bool Shielded => ShieldOn || Time.time < freeUntil;

        /// <summary>For the score line.</summary>
        public string Line => (MagnetOn && !magnetWon ? $"\nMAGNET {Mathf.CeilToInt(magnetUntil - Time.time)}" : "") +
                              (ShieldOn && !shieldWon ? $"\nSHIELD {Mathf.CeilToInt(shieldUntil - Time.time)}" : "");

        /// <summary>What a riddle gave that still works, and its seconds left (null: nothing).</summary>
        public Texture Prize(out int left)
        {
            left = 0;
            if (!float.IsNaN(magnetFrom))
            {
                left = Mathf.CeilToInt(trial.magnetSeconds);
                return trial.magnetIcon;
            }
            if (MagnetOn && magnetWon)
            {
                left = Mathf.CeilToInt(magnetUntil - Time.time);
                return trial.magnetIcon;
            }
            if (!ShieldOn || !shieldWon) return null;
            left = Mathf.CeilToInt(shieldUntil - Time.time);
            return trial.shieldIcon;
        }

        /// <summary>For tests: where the pick-up lies (road space), if one does.</summary>
        public Vector3? Lying => lies ? card.Place : null;

        public static RunnerExtras Begin(BackRoadRunner runner, RunnerRoad road)
        {
            var trial = StageTrials.I.runner;
            if (road == null || (!trial.pickups && !trial.stumbleGag && road.Gates == null)) return null;
            var extras = road.gameObject.AddComponent<RunnerExtras>();
            extras.trial = trial;
            extras.runner = runner;
            extras.road = road;
            extras.block = new MaterialPropertyBlock();
            extras.nextPickup = trial.firstMetres;
            extras.nextStumble = Time.time + Random.Range(trial.stumbleEvery.x, trial.stumbleEvery.y);
            // By distance: the player hears it trip early on, wherever the clock is.
            extras.firstTrip = runner.Pacing != null ? runner.Pacing.firstTrip : float.MaxValue;
            if (road.Gates != null)
            {
                // (A riddle can give both: their ring and sparks are ready before the run needs them.)
                if (trial.ringMaterial != null) extras.ring = extras.Flat("Pick-up Ring", trial.ringMaterial);
                EffectPool.Warm(trial.takeEffect);
                EffectPool.Warm(trial.shieldBreakEffect);
            }
            return extras;
        }

        /// <summary>The run is over: everything it gave goes.</summary>
        public void Stop()
        {
            stopped = true;
            magnetUntil = shieldUntil = freeUntil = 0f;
            magnetFrom = float.NaN;
            road.Magnet = 0f;
            road.PopBugs = false;
            lies = false;
            shadowAt = -10f;
            if (ring != null) ring.enabled = false;
            if (shadow != null) shadow.enabled = false;
        }

        private void OnDisable()
        {
            if (road != null) Stop();
        }

        /// <summary>The shield took a bump there: it's gone, and nothing else bumps the player for a moment.</summary>
        public void Took(Vector3 at)
        {
            if (!ShieldOn) return;   // (the moment after)
            shieldUntil = 0f;
            freeUntil = Time.time + trial.shieldAfter;
            Saves++;
            StageLog.Count("shield saves");
            TrialSound.Play(trial.shieldBreakSound, at + Vector3.up, 0.9f);
            EffectPool.Play(trial.shieldBreakEffect, at + Vector3.up * 0.7f, 1f);
        }

        private void Update()
        {
            if (stopped || runner == null || road == null || runner.Now != BackRoadRunner.Phase.Chasing || Time.deltaTime <= 0f) return;
            var me = road.transform.InverseTransformPoint(runner.HeadPosition);
            if (trial.pickups) PickUps(me);
            if (me.z >= magnetFrom)
            {
                magnetFrom = float.NaN;
                magnetUntil = Time.time + trial.magnetSeconds;
                lastTick = 0;
            }
            road.Magnet = MagnetOn ? trial.magnetReach : 0f;
            Ring(me);
            if (trial.stumbleGag) Gag(me);
        }

        // ---------- pick-ups ----------

        private void PickUps(Vector3 me)
        {
            if (lies)
            {
                var d = card.Place - me;
                d.y = 0f;
                if (d.sqrMagnitude <= PickReach * PickReach) Take();
                else if (d.z < -3f) Next(me.z);
            }
            else if (me.z >= nextPickup) Lay(me.z + 26f);
        }

        // In a lane no barrel is near, so it never pulls the player into one.
        private void Lay(float z)
        {
            if (z > road.FormedTo - 1f) return;
            if (road.Gates != null && road.Gates.Holds(z)) return;   // (not in a riddle's stretch: after it)
            int from = Random.Range(0, 3), lane = -1;
            for (int i = 0; i < 3 && lane < 0; i++)
                if (road.LaneClear(Lanes[(from + i) % 3], z - 3.5f, z + 3.5f)) lane = (from + i) % 3;
            if (lane < 0)
            {
                nextPickup += 3f;
                return;
            }
            lying = Random.value < 0.5f ? Kind.Magnet : Kind.Shield;
            var at = new Vector3(Lanes[lane], PickHeight, z);
            var picture = lying == Kind.Magnet ? trial.magnetIcon : trial.shieldIcon;
            if (card != null) Destroy(card.gameObject);
            card = TrialCard.Make("Pick-up", road.transform, road.transform.TransformPoint(at), trial.iconMaterial, Color.white, 0.75f, picture);
            if (card == null)
            {
                nextPickup = float.MaxValue;
                return;
            }
            card.Pulse = 0.1f;
            card.Shown = () => lies;
            lies = true;
        }

        private void Next(float z)
        {
            lies = false;
            nextPickup = z + Random.Range(trial.pickupEvery.x, trial.pickupEvery.y);
        }

        private void Take()
        {
            Works(lying, false);
            var at = road.transform.TransformPoint(card.Place);
            TrialSound.Play(trial.takeSound, at, 0.9f);
            EffectPool.Play(trial.takeEffect, at, 0.6f);
            Next(card.Place.z);
        }

        // It works from now on, and counts (such a run is on its own best list), wherever it came from.
        private void Works(Kind kind, bool won)
        {
            Taken++;
            StageLog.Count(kind == Kind.Magnet ? "magnets" : "shields");
            if (kind == Kind.Magnet)
            {
                magnetUntil = Time.time + trial.magnetSeconds;
                magnetWon = won;
            }
            else
            {
                shieldUntil = Time.time + trial.shieldSeconds;
                shieldWon = won;
            }
            lastTick = 0;
        }

        /// <summary>
        /// A riddle's prize: the same power as from a card, with the random pick-ups on or off. The magnet's seconds start when
        /// the player is at Magnet From S (road metres). False: there's nothing to show it with, so it isn't given.
        /// </summary>
        public bool Give(Kind kind, float magnetFromS)
        {
            if (stopped || trial.ringMaterial == null || (kind == Kind.Magnet ? trial.magnetIcon : trial.shieldIcon) == null) return false;
            Works(kind, true);
            if (kind == Kind.Magnet)
            {
                magnetUntil = 0f;
                magnetFrom = magnetFromS;
            }
            EffectPool.Play(trial.takeEffect, runner.HeadPosition + runner.HeadForward * 1.2f + Vector3.down * 0.4f, 0.6f);
            return true;
        }

        // The ring round the feet: the shield's colour over the magnet's; it blinks and ticks as it runs out.
        private void Ring(Vector3 me)
        {
            float left = ShieldOn ? shieldUntil - Time.time : MagnetOn ? magnetUntil - Time.time : 0f;
            bool on = left > 0f && trial.ringMaterial != null;
            if (!on)
            {
                if (ring != null) ring.enabled = false;
                return;
            }
            if (ring == null) ring = Flat("Pick-up Ring", trial.ringMaterial);
            bool ends = left < trial.warnSeconds;
            int tick = Mathf.CeilToInt(left * 2f);
            if (ends && tick != lastTick)
            {
                lastTick = tick;
                TrialSound.Play(trial.warnSound, runner.HeadPosition, 0.45f);
            }
            ring.enabled = !ends || Mathf.Repeat(Time.time * 4f, 1f) < 0.6f;
            ring.transform.localPosition = new Vector3(me.x, 0.03f, me.z + 0.15f);
            ring.transform.localScale = Vector3.one * (MagnetOn && !ShieldOn ? 1.7f : 1.4f);
            block.SetColor(BaseColor, ShieldOn ? trial.shieldColour : trial.magnetColour);
            ring.SetPropertyBlock(block);
        }

        // ---------- the stumble gag ----------

        private void Gag(Vector3 me)
        {
            float t = Time.time - shadowAt;
            if (t < ShadowSeconds && shadow != null)
            {
                // It falls from behind the player over the road ahead, wobbles, and slips back.
                float k = Mathf.Sin(Mathf.Clamp01(t / ShadowSeconds) * Mathf.PI);
                shadow.enabled = true;
                shadow.transform.localPosition = new Vector3(Mathf.Sin(t * 9f) * 0.25f, 0.025f, me.z + Mathf.Lerp(-3f, 4.5f, k));
                shadow.transform.localRotation = Quaternion.Euler(90f, 0f, Mathf.Sin(t * 11f) * 9f);
                shadow.transform.localScale = new Vector3(4.2f, 5.5f, 1f);
                block.SetColor(BaseColor, new Color(0f, 0f, 0f, 0.42f * k));
                shadow.SetPropertyBlock(block);
                return;
            }
            if (shadow != null) shadow.enabled = false;
            if (Time.time < nextStumble && me.z < firstTrip) return;
            if (runner.Riddles != null && runner.Riddles.Asking) return;   // (after the riddle)
            firstTrip = float.MaxValue;
            nextStumble = Time.time + Random.Range(trial.stumbleEvery.x, trial.stumbleEvery.y);
            if (runner.Giant == null || runner.Gap > 45f) return;
            Stumbles++;
            StageLog.Count("giant stumbles");
            TrialSound.Play(trial.stumbleSound, Vector3.MoveTowards(runner.HeadPosition, runner.Giant.Feet + Vector3.up * 2f, 8f), trial.stumbleVolume, 0.8f);
            if (trial.shadowMaterial == null) return;
            if (shadow == null) shadow = Flat("Stumble Shadow", trial.shadowMaterial);
            shadowAt = Time.time;
        }

        /// <summary>Test: the giant trips now.</summary>
        public void TestStumble() => nextStumble = 0f;

        /// <summary>Test: this pick-up now.</summary>
        public void TestTake(Kind kind)
        {
            if (kind == Kind.Magnet) magnetUntil = Time.time + trial.magnetSeconds;
            else shieldUntil = Time.time + trial.shieldSeconds;
            Taken++;
        }

        private MeshRenderer Flat(string name, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(road.transform, false);
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            go.AddComponent<MeshFilter>().sharedMesh = SpitTell.Quad;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.enabled = false;
            return r;
        }

        // ---------- scenery ----------

        /// <summary>What stands beside a road piece that starts at these metres (snow: the theme has its own snowy side).</summary>
        public static System.Func<float, (BackRoadSide.Piece ground, BackRoadSide.Piece props)> SceneryFor(bool snow)
        {
            var trial = StageTrials.I.runner;
            var ground = snow ? trial.snowGround : trial.greenGround;
            var seed = Random.Range(0, 1000);
            return start =>
            {
                int part = PartAt(trial, start, seed);
                if (part < 0 || part >= trial.scenes.Length) return (null, null);
                var pieces = trial.scenes[part].pieces;
                if (pieces == null || pieces.Length == 0) return (null, null);
                int n = Mathf.Abs(Mathf.FloorToInt(start / 12f) + seed);
                return (ground != null && ground.Length > 0 ? ground[n % ground.Length] : null, pieces[n % pieces.Length]);
            };
        }

        /// <summary>The next scenery past these metres, for the results: "CLOUDS AT 500 M" ("": none, or the scenery's off).</summary>
        public static string NextScenery(float metres)
        {
            var trial = StageTrials.I.runner;
            if (!trial.scenery) return "";
            for (int i = 0; i < trial.sceneryMetres.Length && i < trial.scenes.Length; i++)
                if (trial.sceneryMetres[i] > metres) return $"{trial.scenes[i].name.ToUpperInvariant()} AT {trial.sceneryMetres[i]:0} M";
            return "";
        }

        /// <summary>The scenery's number there (-1: the road as it starts).</summary>
        public static int PartAt(StageTrials.RunnerTrial trial, float metres, int seed)
        {
            if (trial.scenes.Length == 0) return -1;
            if (metres >= trial.mixMetres) return Mathf.Abs(Mathf.FloorToInt(metres / 60f) * 7 + seed) % trial.scenes.Length;
            int part = -1;
            for (int i = 0; i < trial.sceneryMetres.Length; i++) if (metres >= trial.sceneryMetres[i]) part = i;
            return Mathf.Min(part, trial.scenes.Length - 1);
        }
    }
}
