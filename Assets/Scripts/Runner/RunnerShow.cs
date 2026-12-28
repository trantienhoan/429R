using TMPro;
using UnityEngine;

namespace Game.Runner
{
    /// <summary>
    /// The back road's show during a chase (user picks R1 + R2, 2026-12-15), on the road's object (it goes with the road):
    /// - R1 sparkles: little stars twinkling in the air over the road ahead (gold to ice blue; the 12-09 mock-up's tile 8),
    ///   moving on with the player; they stay where they are made, so the player runs through them;
    /// - R1 fireworks: a burst in the sky by the road ahead now and then, on one side or both (the mock-up's tile 9);
    /// - R2 milestones: every Milestone Every metres a big "100 m!" over the road ahead and a little candy shower onto the
    ///   road (picked like the other candies: points and speed).
    /// Settings on Back Road Runner (Sparkles, Fireworks And Milestones); filled by Tools > 429 Game > Runner > Back Road
    /// Sparkles, Fireworks And Milestones. Not per theme.
    /// </summary>
    public class RunnerShow : MonoBehaviour
    {
        /// <summary>What the show needs (from Back Road Runner).</summary>
        public struct Setup
        {
            public Material sparkleMaterial;
            public float sparklesPerSecond;
            public GameObject fireworks;
            public Vector2 fireworkEvery;
            public float fireworkFirstAfter;
            public float fireworkScale;
            public AudioClip fireworkSound;
            public float fireworkVolume;
            public int milestoneEvery;
            public int milestoneCandies;
            public float milestoneSize;
            public Color milestoneColour;
            public TMP_FontAsset milestoneFont;
            public AudioClip milestoneSound;
            public float milestoneVolume;
            /// <summary>The furthest run so far, in metres: a sign stands there. 0: none.</summary>
            public int bestAt;
        }

        // The sparkle field: its middle this far ahead of the player and this high, this big (across, up, along).
        private const float SparkleAhead = 18f;
        private const float SparkleHeight = 1.5f;
        private static readonly Vector3 SparkleBox = new(9f, 3f, 30f);
        // Fireworks: this far ahead (min, max) and out to the side (min, max), road metres; one in this many is a pair.
        private static readonly Vector2 FireworkAhead = new(18f, 26f);
        private static readonly Vector2 FireworkSide = new(5.5f, 7.5f);
        private const int FireworkPairEvery = 3;
        private const float FireworkLife = 5f;
        // The milestone sign: this far ahead of the player (it keeps there), this high, this long; the candies fall this
        // far ahead, over this much road.
        private const float SignAhead = 14f;
        private const float SignHeight = 3.2f;
        private const float SignSeconds = 2.8f;
        private const float SignPopSeconds = 0.35f;
        private const float SignFadeSeconds = 0.6f;
        private const float ShowerAhead = 9f;
        private const float ShowerSpread = 6f;

        private BackRoadRunner runner;
        private RunnerRoad road;
        private Setup setup;
        private ParticleSystem sparkles;
        private float startedAt, nextFirework;
        private int fireworksShot, lastMilestone;
        private TextMeshPro sign;
        private float signAt = -100f;
        private AudioSource voice;

        /// <summary>Starts the show on the road (its object takes this component).</summary>
        public static RunnerShow Begin(BackRoadRunner runner, RunnerRoad road, Setup setup)
        {
            if (runner == null || road == null) return null;
            var show = road.gameObject.AddComponent<RunnerShow>();
            show.runner = runner;
            show.road = road;
            show.setup = setup;
            show.startedAt = Time.time;
            show.nextFirework = Time.time + Mathf.Max(0f, setup.fireworkFirstAfter);
            show.MakeSparkles();
            return show;
        }

        private float PlayerS => road.transform.InverseTransformPoint(runner.HeadPosition).z;

        private void Update()
        {
            if (runner == null || road == null) return;
            bool running = runner.Now == BackRoadRunner.Phase.Chasing;
            float s = PlayerS;
            if (sparkles != null)
            {
                sparkles.transform.localPosition = new Vector3(0f, SparkleHeight, s + SparkleAhead);
                if (!running && sparkles.isEmitting) sparkles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
            if (running)
            {
                Fireworks(s);
                Milestones(s);
                Best(s);
            }
            Sign(s);
        }

        // ---------- R1: sparkles ----------

        private void MakeSparkles()
        {
            if (setup.sparkleMaterial == null || setup.sparklesPerSecond <= 0f) return;
            var go = new GameObject("Road Sparkles");
            go.SetActive(false);
            go.transform.SetParent(road.transform, false);
            go.transform.localPosition = new Vector3(0f, SparkleHeight, PlayerS + SparkleAhead);
            sparkles = go.AddComponent<ParticleSystem>();
            sparkles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = sparkles.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = 4f;
            main.startSpeed = 0.15f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);
            main.maxParticles = Mathf.CeilToInt(setup.sparklesPerSecond * 5f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.9f, 0.5f), new Color(0.6f, 0.95f, 1f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = false;
            var emission = sparkles.emission;
            emission.rateOverTime = setup.sparklesPerSecond;
            var shape = sparkles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = SparkleBox;
            var noise = sparkles.noise;
            noise.enabled = true;
            noise.strength = 0.3f;
            noise.frequency = 0.4f;
            var colour = sparkles.colorOverLifetime;
            colour.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            colour.color = fade;
            // A twinkle: the size breathes over each star's life.
            var size = sparkles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.6f), new Keyframe(0.25f, 1f), new Keyframe(0.5f, 0.55f), new Keyframe(0.75f, 1f), new Keyframe(1f, 0.6f)));
            var look = go.GetComponent<ParticleSystemRenderer>();
            look.sharedMaterial = setup.sparkleMaterial;
            look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            look.receiveShadows = false;
            go.SetActive(true);
            sparkles.Play();
        }

        // ---------- R1: fireworks ----------

        private void Fireworks(float s)
        {
            if (setup.fireworks == null || Time.time < nextFirework) return;
            var every = setup.fireworkEvery;
            nextFirework = Time.time + Random.Range(Mathf.Max(1f, every.x), Mathf.Max(1f, every.x, every.y));
            fireworksShot++;
            float side = fireworksShot % 2 == 0 ? 1f : -1f;
            Shoot(s, side);
            if (fireworksShot % FireworkPairEvery == 0) Shoot(s + 4f, -side);
        }

        private void Shoot(float s, float side)
        {
            var local = new Vector3(side * Random.Range(FireworkSide.x, FireworkSide.y), 0f, s + Random.Range(FireworkAhead.x, FireworkAhead.y));
            var at = road.transform.TransformPoint(local);
            var show = Instantiate(setup.fireworks, at, Quaternion.identity, road.transform);
            show.transform.localScale = Vector3.one * Mathf.Max(0.1f, setup.fireworkScale);
            Destroy(show, FireworkLife);
            if (setup.fireworkSound != null) AudioSource.PlayClipAtPoint(setup.fireworkSound, at + Vector3.up * 6f, setup.fireworkVolume);
        }

        // ---------- R2: milestones ----------

        private void Milestones(float s)
        {
            if (setup.milestoneEvery <= 0) return;
            int reached = runner.Metres / setup.milestoneEvery;
            if (reached <= lastMilestone) return;
            lastMilestone = reached;
            int metres = reached * setup.milestoneEvery;
            ShowSign($"{metres} m!");
            if (setup.milestoneCandies > 0) road.Shower(s + ShowerAhead, setup.milestoneCandies, ShowerSpread);
            if (setup.milestoneSound != null)
            {
                if (voice == null)
                {
                    voice = gameObject.AddComponent<AudioSource>();
                    voice.spatialBlend = 0f;
                    voice.playOnAwake = false;
                }
                voice.PlayOneShot(setup.milestoneSound, setup.milestoneVolume);
            }
            Debug.Log($"[Back Road] {metres} m: the sign and {setup.milestoneCandies} candies.");
        }

        private TextMeshPro best;

        // Where the furthest run ended: a sign over the road there, till it's behind the player.
        private void Best(float s)
        {
            if (setup.bestAt <= 20) return;
            if (best == null)
            {
                if (s < setup.bestAt - 40f || s > setup.bestAt) return;
                best = MakeSign("Back Road Best");
                best.text = $"BEST {setup.bestAt} m";
                best.fontSize *= 0.6f;
                best.color = setup.milestoneColour;
                best.transform.localPosition = new Vector3(0f, SignHeight - 0.4f, setup.bestAt);
            }
            else if (best.gameObject.activeSelf && s > setup.bestAt + 1f) best.gameObject.SetActive(false);
            // (Not over a riddle's question.)
            if (runner.Riddles != null && best.enabled == runner.Riddles.Asking) best.enabled = !runner.Riddles.Asking;
        }

        private TextMeshPro MakeSign(string called)
        {
            var go = new GameObject(called);
            go.transform.SetParent(road.transform, false);
            var made = go.AddComponent<TextMeshPro>();
            if (setup.milestoneFont != null) made.font = setup.milestoneFont;
            if (runner.Playful) Game.Adventure.KnightSkin.Letters(made);
            made.textWrappingMode = TextWrappingModes.NoWrap;
            made.alignment = TextAlignmentOptions.Center;
            made.fontStyle = FontStyles.Bold;
            made.fontSize = Mathf.Max(1f, setup.milestoneSize);
            made.rectTransform.sizeDelta = new Vector2(16f, 4f);
            made.outlineWidth = 0.25f;
            made.outlineColor = new Color32(40, 20, 0, 255);
            return made;
        }

        private void ShowSign(string text)
        {
            if (sign == null) sign = MakeSign("Back Road Milestone");
            sign.text = text;
            sign.color = setup.milestoneColour;
            sign.gameObject.SetActive(true);
            signAt = Time.time;
        }

        // The sign keeps Sign Ahead in front of the player, facing them: it pops up, then rises and fades.
        private void Sign(float s)
        {
            if (sign == null || !sign.gameObject.activeSelf) return;
            float t = Time.time - signAt;
            if (t >= SignSeconds || (runner.Riddles != null && runner.Riddles.Asking))   // (never over a riddle's question)
            {
                sign.gameObject.SetActive(false);
                return;
            }
            float pop = Mathf.Clamp01(t / SignPopSeconds);
            float scale = pop < 1f ? Mathf.Sin(pop * Mathf.PI * 0.5f) * 1.2f : 1.2f - 0.2f * Mathf.Clamp01((t - SignPopSeconds) / 0.2f);
            float fade = Mathf.Clamp01((SignSeconds - t) / SignFadeSeconds);
            sign.transform.localPosition = new Vector3(0f, SignHeight + (1f - fade) * 0.8f, s + SignAhead);
            sign.transform.localRotation = Quaternion.identity;
            sign.transform.localScale = Vector3.one * Mathf.Max(0.01f, scale);
            sign.alpha = fade;
        }
    }
}
