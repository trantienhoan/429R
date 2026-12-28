using System.Collections;
using System.Collections.Generic;
using Game.Combat;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Game.Story
{
    /// <summary>
    /// The life in the clouds beside the green path's hallway (user 2026-12-25, Cloud Fishing Settings: Fish and Candy
    /// Catch). On the way out a pumpkin fish's fin cuts through the clouds beside the player, it leaps and, with Candy
    /// Catch, tosses a candy that glides beside a free hand for a moment; missed, it sinks into the clouds and the second
    /// fish, on the other side, tosses the same one again. One candy a crossing at most, two tries, nothing said when it's
    /// missed. It only looks at the run and never holds it up: the walk, the room change and the portal don't know of it.
    /// It belongs to the run (made by Green Path Run with the hallway) and is gone when the teleport starts, the run stops
    /// or the hallway goes. A crossing whose path is started again within moments (the same way out) goes on where it was,
    /// so a second path is never a second candy.
    /// Everything is placed along the hallway, by how far out the player's rig has come (never backwards) and how fast.
    /// </summary>
    [DefaultExecutionOrder(650)] // after the clouds (Green Path Clouds)
    public sealed class CloudFishing : MonoBehaviour
    {
        /// <summary>A candy is in the air for the player now (the ride leaves the reaching player alone).</summary>
        public static bool Offering { get; private set; }

        /// <summary>The one going now, if any (for tests).</summary>
        public static CloudFishing Current { get; private set; }

        // A run stopped this lately and started again is the same crossing (a path may wait 20 s for its room's clean-up).
        private const float SameCrossing = 25f;
        private static float leftAt = -100f;
        private static int leftTries, leftKind;
        private static bool leftClaimed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Offering = false;
            Current = null;
            leftAt = -100f;
        }

        public int Tries { get; private set; }
        public bool Claimed { get; private set; }
        public CloudCandy Candy { get; private set; }
        public Flight Now { get; private set; }

        public enum Flight { None, InMouth, Tossed, Gliding, Sinking }

        private enum Step { Hidden, Fin, Leap, Gone }

        private class Swimmer
        {
            public CloudFish fish;
            public Step step;
            public float since, side, size, aside, ahead, turn;
            public bool tosses;
        }

        // Metres ahead of the player: where a fin shows, where it leaps, where it goes in again.
        private const float FinAhead = 6.5f, LeapAhead = 3.6f, DiveAhead = 2.3f, FinSeconds = 1.1f, FinAtLeast = 0.7f;
        // Its middle is this deep as it swims (its back, stem and tail show), and this deep as it goes in.
        private const float SwimDeep = 0f, DiveDeep = 0.7f, NoClouds = -1.6f;
        // The share of the leap where the candy leaves the mouth.
        private const float TossAt = 0.4f;

        private GreenPathRun run;
        private GreenHallway hall;
        private CloudFishingSettings settings;
        private Camera eyes;
        private Unity.XR.CoreUtils.XROrigin origin;
        private readonly Swimmer[] swimmers = new Swimmer[2];
        private readonly float[] finAt = new float[2], leapAt = new float[2];
        private readonly Swimmer[] acts = new Swimmer[2];
        private readonly bool[] actDone = new bool[2];
        private float firstSide = 1f;
        private ParticleSystem splash;
        private AudioSource plops, chime;
        private bool ended;
        // How far out: the head's farthest, the rig's farthest, the rig's speed.
        private float best, ridden = float.MinValue, speed;
        private int kind;
        // The candy in the air.
        private float flightSince, glideFor;
        private Vector3 tossedFrom, catchAt, sinkFrom;
        private float sinkSide;
        private Swimmer mouth;

        /// <summary>Starts it beside this run's hallway (nothing while Fish is off).</summary>
        public static void Begin(GreenPathRun run)
        {
            if (run == null || run.Hallway == null) return;
            GreenPathTimes.Watch(run);
            var settings = CloudFishingSettings.Instance;
            if (!settings.Fish) return;
            var go = new GameObject("Cloud_Fishing");
            go.transform.SetParent(run.transform, false);
            go.transform.SetPositionAndRotation(run.Hallway.transform.position, run.Hallway.transform.rotation);
            var made = go.AddComponent<CloudFishing>();
            made.run = run;
            made.hall = run.Hallway;
            made.settings = settings;
            Current = made;
            made.Plan();
            made.StartCoroutine(made.GetReady());
        }

        private void Plan()
        {
            firstSide = Random.value < 0.5f ? -1f : 1f;
            finAt[0] = settings.firstFin + Random.Range(0f, settings.jitter);
            leapAt[0] = settings.firstLeap + Random.Range(0f, settings.jitter);
            finAt[1] = settings.secondFin + Random.Range(0f, settings.jitter);
            leapAt[1] = settings.secondLeap + Random.Range(0f, settings.jitter);
            kind = settings.candies.Length > 0 ? Random.Range(0, settings.candies.Length) : 0;
            if (Time.time - leftAt > SameCrossing) return;
            Tries = leftTries;
            Claimed = leftClaimed;
            kind = leftKind;
        }

        // Everything it needs is made while the hallway forms, a piece a frame, far from the room change.
        private IEnumerator GetReady()
        {
            yield return null;
            splash = MakeSplash();
            // Their own places, so a plop goes on when its fish is hidden, and never bends the chime.
            plops = Voice("Plops");
            chime = Voice("Chime");
            for (int i = 0; i < 2; i++)
            {
                yield return null;
                var go = Instantiate(settings.fishPrefab, transform);
                go.name = "Cloud Fish " + (i + 1);
                go.transform.localPosition = Vector3.down * 30f;
                var s = new Swimmer { fish = go.GetComponent<CloudFish>() };
                if (s.fish == null) { Destroy(go); yield break; }
                yield return null;
                go.SetActive(false);
                swimmers[i] = s;
            }
            if (!settings.CandyCatch || Claimed || Tries >= 2) yield break;
            yield return null;
            Candy = CloudCandy.Make(settings.candies[Mathf.Clamp(kind, 0, settings.candies.Length - 1)], transform, settings);
            if (Candy == null) yield break;
            Candy.Taken += OnTaken;
            yield return null;
            if (Now == Flight.None && Candy != null && !Candy.Caught) Candy.gameObject.SetActive(false);
        }

        private AudioSource Voice(string called)
        {
            var on = new GameObject(called);
            on.transform.SetParent(transform, false);
            var a = on.AddComponent<AudioSource>();
            a.playOnAwake = false;
            a.spatialBlend = 1f;
            a.dopplerLevel = 0f;
            a.rolloffMode = AudioRolloffMode.Linear;
            a.minDistance = 1.5f;
            a.maxDistance = 20f;
            return a;
        }

        private void LateUpdate()
        {
            if (ended) return;
            if (run == null || hall == null || GreenPathRun.Current != run || run.Teleporting || run.Done)
            {
                End();
                return;
            }
            float dt = Time.deltaTime;
            if (dt <= 0f || !hall.Formed || !FindPlayer()) return;
            // (Again and again: the dark forgets what it keeps when the light comes back on the way.)
            GreenPathDarkness.Keep(transform);

            var head = transform.InverseTransformPoint(eyes.transform.position);
            float rig = transform.InverseTransformPoint(origin.transform.position).z;
            if (ridden == float.MinValue) ridden = rig;
            float went = Mathf.Max(0f, rig - ridden);
            ridden += went;
            speed = Mathf.Lerp(speed, went / dt, 1f - Mathf.Exp(-6f * dt));
            bool on = hall.Holds(transform.TransformPoint(new Vector3(head.x, 0f, head.z)));
            if (on) best = Mathf.Max(best, head.z);

            for (int i = 0; i < 2; i++) Act(i, on, head);
            float surface = Surface;
            float glow = Mathf.Lerp(settings.glowInTheLight, settings.glowInTheDark, GreenPathDarkness.Darkness);
            foreach (var s in swimmers)
                if (s != null && (s.step == Step.Fin || s.step == Step.Leap)) Swim(s, dt, surface, head, rig, glow);
            Fly(dt, surface, head, rig);
        }

        private bool FindPlayer()
        {
            if (origin == null) origin = FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>();
            eyes = origin != null ? origin.Camera : null;
            return eyes != null;
        }

        private float Surface => (GreenPathClouds.Current != null ? GreenPathClouds.Current.SurfaceY - transform.position.y : NoClouds);

        // Metres left before the part that stays clear.
        private float Runway => hall.Length - GreenHallway.PortalBack - settings.clearEnd - best;

        // ---------- the two fish ----------

        private void Act(int i, bool on, Vector3 head)
        {
            if (actDone[i]) return;
            var s = acts[i];
            if (s == null)
            {
                if (!on || best < finAt[i]) return;
                // Too late for it (a sprint, a short way out), or no room before the end.
                if (best > leapAt[i] + 2f || Runway < Mathf.Max(speed, 1f) * (FinAtLeast + settings.leapSeconds))
                {
                    actDone[i] = true;
                    return;
                }
                s = FreeSwimmer();
                if (s == null) return;
                acts[i] = s;
                float side = i == 0 ? firstSide : -firstSide;
                // With one hand full it comes on the free one's side.
                if (WantsCandy && Hands(out bool left, out bool right) && left != right) side = left ? -1f : 1f;
                // Never through a wall beside the path (the start rooftop's arm runs along its east way out).
                if (Blocked(side) && !Blocked(-side)) side = -side;
                if (i == 0) firstSide = side;
                Show(s, side, Random.value < settings.goldenShare);
                return;
            }
            if (s.step == Step.Fin && s.since >= FinAtLeast && best >= leapAt[i] && Now == Flight.None) Leap(s, i);
            else if (s.step == Step.Gone || s.step == Step.Hidden || (s.step == Step.Fin && Runway < 0f))
            {
                if (s.step == Step.Fin) Hide(s);
                actDone[i] = true;
            }
        }

        // Something solid where a fish on this side would swim and leap, from here to where it goes in again.
        private bool Blocked(float side)
        {
            var from = transform.TransformPoint(new Vector3(side * settings.swimSide, 0.2f, best + 0.5f));
            var to = transform.TransformPoint(new Vector3(side * settings.swimSide, 0.2f, best + FinAhead + 3f));
            return Physics.CheckCapsule(from, to, 0.45f, ~(1 << 2), QueryTriggerInteraction.Ignore);
        }

        private Swimmer FreeSwimmer()
        {
            foreach (var s in swimmers)
                if (s != null && (s.step == Step.Hidden || s.step == Step.Gone)) return s;
            return null;
        }

        private void Show(Swimmer s, float side, bool gold)
        {
            s.step = Step.Fin;
            s.since = 0f;
            s.side = side;
            s.size = settings.fishSize * (gold ? 0.75f : 1f);
            s.aside = s.ahead = s.turn = 0f;
            s.tosses = false;
            s.fish.gameObject.SetActive(true);
            s.fish.Dress(gold);
            s.fish.Wave = 0.6f;
        }

        private void Leap(Swimmer s, int act)
        {
            s.step = Step.Leap;
            s.since = 0f;
            s.fish.Wave = 1.6f;
            Plop(s, 1f);
            if (CanToss())
            {
                Tries++;
                s.tosses = true;
                mouth = s;
                Now = Flight.InMouth;
                flightSince = 0f;
                Offering = true;
                Candy.gameObject.SetActive(true);
            }
            // Now and then a small friend goes with the first one.
            if (act != 0 || Random.value >= settings.pairShare) return;
            var friend = FreeSwimmer();
            if (friend == null || friend == s) return;
            Show(friend, s.side, false);
            friend.step = Step.Leap;
            friend.since = -0.25f;
            friend.size = settings.fishSize * 0.6f;
            friend.aside = 0.7f;
            friend.ahead = 0.9f;
        }

        // One in the air at a time, only with a free hand, and only with the way left for all of it.
        private bool CanToss()
        {
            if (!WantsCandy || Candy == null || Now != Flight.None || !Hands(out _, out _)) return false;
            float v = Mathf.Max(speed, Mathf.Min(settings.topSpeed, speed + 0.8f));
            glideFor = Mathf.Min(settings.glideSeconds, Runway / Mathf.Max(0.5f, v) - settings.leapSeconds * TossAt - settings.tossSeconds);
            return glideFor >= settings.glideAtLeast;
        }

        private bool WantsCandy => settings.CandyCatch && !Claimed && Tries < 2;

        // Which hands are free; false when none is.
        private static bool Hands(out bool left, out bool right)
        {
            left = right = false;
            var all = Fist.All;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i] == null || all[i].IsHolding) continue;
                if (all[i].IsLeftHand) left = true;
                else right = true;
            }
            return left || right;
        }

        // Places a fish: its back through the clouds, then the leap, turning its face to the player at the top.
        private void Swim(Swimmer s, float dt, float surface, Vector3 head, float rig, float glow)
        {
            s.since += dt;
            float ahead, x, y, turn = 0f, pitch = 0f;
            var was = s.fish.transform.localPosition;
            float at = ridden + (head.z - rig);
            if (s.step == Step.Fin)
            {
                bool shows = s.turn > 0f;
                float up = Ease(s.since / 0.35f);
                ahead = Mathf.Lerp(FinAhead, LeapAhead, Ease(s.since / FinSeconds));
                x = settings.swimSide + 0.18f * Mathf.Sin(s.since * 4f);
                y = surface - Mathf.Lerp(DiveDeep, SwimDeep, up) + 0.05f * Mathf.Sin(s.since * 7f);
                turn = 14f * Mathf.Cos(s.since * 4f);
                if (!shows && up > 0.5f)
                {
                    // Out it comes: a soft plop on that side.
                    s.turn = 1f;
                    Place(s, x, y, at + ahead, 1f);
                    Plop(s, 0.6f);
                }
            }
            else
            {
                float k = Mathf.Clamp01(s.since / settings.leapSeconds);
                float arc = Mathf.Sin(k * Mathf.PI);
                float from = surface - SwimDeep, to = surface - DiveDeep;
                float top = Mathf.Max(surface + 1f, head.y - settings.leapUnderEyes - s.size * 0.12f);
                ahead = Mathf.Lerp(LeapAhead, DiveAhead, k) + s.ahead;
                x = Mathf.Lerp(settings.swimSide, settings.leapSide, arc) + s.aside;
                y = Mathf.Lerp(from, to, k) + (top - (from + to) * 0.5f) * 4f * k * (1f - k);
                // Its face to the player at the top, its nose up on the way up and down on the way down.
                turn = 150f * arc;
                pitch = Mathf.Lerp(-55f, 65f, k) * (1f - 0.8f * arc);
                if (k >= 1f)
                {
                    Plop(s, 0.8f);
                    Hide(s);
                    s.step = Step.Gone;
                    return;
                }
            }
            s.fish.Glow(glow);
            float grown = s.step == Step.Fin ? Ease(s.since / 0.25f) : s.since < 0f ? 0f : 1f;
            Place(s, x, y, at + ahead, Mathf.Max(0.01f, grown));
            // (Towards the player: inwards, then back.)
            s.fish.transform.localRotation = Quaternion.Euler(pitch, -s.side * turn, 0f);
            if (s.tosses && mouth == s && Now == Flight.InMouth && s.since >= settings.leapSeconds * TossAt) Toss(head, rig);
        }

        private static void Place(Swimmer s, float x, float y, float z, float grown)
        {
            s.fish.transform.localPosition = new Vector3(s.side * x, y, z);
            s.fish.transform.localScale = Vector3.one * (s.size * grown);
        }

        private static void Hide(Swimmer s)
        {
            s.step = Step.Hidden;
            s.fish.gameObject.SetActive(false);
        }

        private void Plop(Swimmer s, float loud)
        {
            var at = s.fish.transform.localPosition;
            at.y = Surface;
            var world = transform.TransformPoint(at);
            if (settings.splashSound != null && plops != null)
            {
                plops.transform.position = world;
                plops.pitch = Random.Range(1.05f, 1.3f) * (s.size < settings.fishSize * 0.7f ? 1.25f : 1f);
                plops.PlayOneShot(settings.splashSound, settings.splashVolume * loud);
            }
            if (splash == null) return;
            var look = GreenPathSettings.Instance.Clouds;
            float light = GreenPathClouds.Current != null ? GreenPathClouds.Current.Bright : 1f - GreenPathDarkness.Darkness;
            var colour = (look != null && look.HasProperty("_High") ? look.GetColor("_High") : new Color(0.34f, 0.4f, 0.58f)) * 1.5f;
            colour = Color.Lerp(colour, Color.white, 0.3f) * light;
            int n = Mathf.RoundToInt(13 * loud);
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n + Random.value;
                var out_ = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                colour.a = Random.Range(0.8f, 1f);
                splash.Emit(new ParticleSystem.EmitParams
                {
                    position = world + out_ * 0.12f,
                    velocity = out_ * Random.Range(0.4f, 1f) + Vector3.up * Random.Range(0.7f, 1.6f) * loud + transform.forward * (speed * 0.6f),
                    startColor = colour,
                    startSize = Random.Range(0.35f, 0.65f),
                    startLifetime = Random.Range(0.5f, 0.95f),
                }, 1);
            }
        }

        private ParticleSystem MakeSplash()
        {
            if (settings.splash == null) return null;
            var go = new GameObject("Splash");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 64;
            main.gravityModifier = 0.35f;
            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.5f, 1f, 1.3f));
            var colour = ps.colorOverLifetime;
            colour.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0f, 1f) });
            colour.color = fade;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = settings.splash;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            ps.Play();
            return ps;
        }

        // ---------- the candy ----------

        // From the mouth to beside the free hand's side: where the head is as it's tossed, kept over the hallway.
        private void Toss(Vector3 head, float rig)
        {
            Now = Flight.Tossed;
            flightSince = 0f;
            tossedFrom = Candy.transform.localPosition;
            tossedFrom.z -= ridden;
            float x = Mathf.Clamp(head.x + mouth.side * settings.catchSide, -0.6f, 0.6f);
            catchAt = new Vector3(x, Mathf.Max(0.35f, head.y - settings.catchUnderEyes), head.z - rig + settings.catchAhead.x);
            sinkSide = mouth.side;
            mouth = null;
        }

        private void Fly(float dt, float surface, Vector3 head, float rig)
        {
            if (Now == Flight.None) return;
            if (Candy == null || Candy.Caught)
            {
                Now = Flight.None;
                Offering = false;
                return;
            }
            var t = Candy.transform;
            flightSince += dt;
            switch (Now)
            {
                case Flight.InMouth:
                    if (mouth == null || mouth.step != Step.Leap) { Sink(); break; }
                    // In front of its face.
                    t.position = mouth.fish.transform.TransformPoint(new Vector3(0f, 0.02f, 0.13f));
                    t.localRotation = Quaternion.Euler(0f, 90f - mouth.side * 25f, 0f);
                    break;
                case Flight.Tossed:
                {
                    float k = Mathf.Clamp01(flightSince / settings.tossSeconds);
                    // Fast out of the mouth, gently in beside the hand.
                    float eased = 1f - (1f - k) * (1f - k);
                    var at = Vector3.Lerp(tossedFrom, catchAt, eased);
                    at.y += 0.1f * Mathf.Sin(k * Mathf.PI);
                    at.z += ridden;
                    t.localPosition = at;
                    t.Rotate(0f, 260f * (1f - k) * dt, 0f, Space.Self);
                    // It may be gripped as soon as it's nearly there.
                    Candy.Open = k > 0.7f;
                    if (k < 1f) break;
                    Now = Flight.Gliding;
                    flightSince = 0f;
                    break;
                }
                case Flight.Gliding:
                {
                    float k = Mathf.Clamp01(flightSince / glideFor);
                    var at = catchAt;
                    at.z += ridden + (settings.catchAhead.y - settings.catchAhead.x) * k;
                    at.y += 0.015f * Mathf.Sin(flightSince * 5f);
                    t.localPosition = at;
                    t.Rotate(0f, 40f * dt, 0f, Space.Self);
                    if (k >= 1f) Sink();
                    break;
                }
                case Flight.Sinking:
                {
                    float k = Mathf.Clamp01(flightSince / settings.sinkSeconds);
                    var at = sinkFrom;
                    at.x = Mathf.Lerp(sinkFrom.x, sinkSide * settings.swimSide, 1f - (1f - k) * (1f - k));
                    at.y = Mathf.Lerp(sinkFrom.y, surface - 0.35f, k * k);
                    at.z += ridden - 0.4f * k;
                    t.localPosition = at;
                    if (k < 1f) break;
                    Now = Flight.None;
                    Candy.gameObject.SetActive(false);
                    break;
                }
            }
        }

        // Missed: it can't be gripped any more and dips back into the clouds, without a word.
        private void Sink()
        {
            Candy.Open = false;
            Offering = false;
            Now = Flight.Sinking;
            flightSince = 0f;
            sinkFrom = Candy.transform.localPosition;
            sinkFrom.z -= ridden;
            if (mouth != null) sinkSide = mouth.side;
            mouth = null;
        }

        private void OnTaken(XRBaseInputInteractor hand)
        {
            Claimed = true;
            Offering = false;
            Now = Flight.None;
            mouth = null;
            if (settings.catchSound == null || chime == null) return;
            chime.transform.position = Candy.transform.position;
            chime.pitch = 1f;
            chime.PlayOneShot(settings.catchSound, settings.catchVolume);
        }

        // ---------- the end ----------

        // The crossing is over or was stopped: the fish go, a candy nobody caught goes, and so does one dropped out here. One
        // in a hand (or back in the room) is the player's.
        private void End()
        {
            if (ended) return;
            ended = true;
            Offering = false;
            Now = Flight.None;
            if (Current == this) Current = null;
            bool crossed = run != null && (run.Teleporting || run.Done);
            leftAt = crossed ? -100f : Time.time;
            leftTries = Tries;
            leftClaimed = Claimed;
            leftKind = kind;
            foreach (var s in swimmers)
                if (s != null && s.fish != null) s.fish.gameObject.SetActive(false);
            if (Candy != null && (!Candy.Caught || (!Candy.Held && transform.InverseTransformPoint(Candy.transform.position).z > 0.5f)))
                Destroy(Candy.gameObject);
        }

        private void OnDestroy()
        {
            // (They go with it: nothing to hide.)
            swimmers[0] = swimmers[1] = null;
            End();
        }

        private static float Ease(float k)
        {
            k = Mathf.Clamp01(k);
            return k * k * (3f - 2f * k);
        }
    }
}
