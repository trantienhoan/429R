using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Game;
using Game.Coins;
using Game.Combat;
using Game.Themes;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace Balls
{
    /// <summary>
    /// Ball Valley's crash lane, a trial inside Peaceful (plan/game/429-Gate2-Pressure-and-Gate3-Smash.md, 2026-12-28): six balls in
    /// a loose heap, gifts, a fence and a giant snowman behind them, and one broad curved lane of barrels to the next crash.
    /// - Walking, dashing, punching or rolling a ball into a thing breaks it. Nothing stops the player, nothing hurts, no clock.
    /// - The first thing a dash breaks gives part of its rest back; many breaks quickly after each other: fireworks.
    /// - The places follow from a number (the seed), the next game has the next one.
    /// Ball Valley Gate makes it (BallValleyGate.Smash); without it Peaceful is as ever.
    /// </summary>
    public class SmashLane : MonoBehaviour
    {
        /// <summary>Its numbers and parts (Gate Games.asset).</summary>
        [Serializable]
        public class Rules
        {
            [Tooltip("Peaceful is always the crash lane. Off: only where Offer is taken.")]
            public bool on;
            [Tooltip("In the Editor and in a build for testing (playtest_log.txt beside it): a small button on Ball Valley's board, PEACEFUL: AS BEFORE / CRASH LANE.")]
            public bool offer = true;

            [Header("Breaking")]
            [Tooltip("The player walking at it this fast (m/s) breaks it.")]
            [Range(0.1f, 2f)] public float breakWalk = 0.35f;
            [Tooltip("So does a ball this fast (m/s); a slower one bumps into it.")]
            [Range(0.2f, 4f)] public float breakBall = 1.1f;
            [Tooltip("Metres a dash reaches past the player's body.")]
            [Range(0f, 1.5f)] public float dashReach = 0.7f;

            [Header("Rolling")]
            [Tooltip("A ball the player walks into goes this much faster than he does (m/s; Peaceful: 1.2).")]
            [Range(0f, 6f)] public float walkPush = 3f;
            [Tooltip("How soon a rolling ball slows down (Peaceful: 0.9). Lower: it rolls farther.")]
            [Range(0.1f, 1.5f)] public float ballDamping = 0.5f;

            [Header("The dash")]
            [Tooltip("The first thing a dash breaks: so many seconds of its rest are over at once.")]
            [Range(0f, 3f)] public float dashBack = 1.2f;
            [Tooltip("Pressing the left stick in dashes too (the fists' own way stays).")]
            public bool stickDashes = true;

            [Header("Chains")]
            [Tooltip("Breaks this soon after each other (seconds) are one chain; so many make the fireworks, at most every so many seconds.")]
            [Range(0.3f, 3f)] public float chainWithin = 1.2f;
            [Range(2, 20)] public int bigChain = 6;
            [Range(1f, 30f)] public float bigRest = 8f;

            [Header("Back again")]
            [Tooltip("A broken thing stands there again after so many seconds, but only this far from the player (metres), out of his way and with no ball near. 0: never.")]
            [Range(0f, 120f)] public float againAfter = 25f;
            [Range(4f, 30f)] public float againFrom = 11f;

            [Header("Its parts")]
            public SmashProp gifts;
            [Tooltip("Instead of the gifts when it isn't Christmas.")]
            public SmashProp boxes;
            public SmashProp barrel, fence, snowman;
            public Mesh[] wood = Array.Empty<Mesh>(), paper = Array.Empty<Mesh>(), snow = Array.Empty<Mesh>();
            public Material bitsMaterial;
            [Tooltip("The most bits of one kind in the air at once.")]
            [Range(10, 80)] public int mostBits = 40;
            public GameObject firework;
            public AudioClip[] cheers = Array.Empty<AudioClip>();
            [Range(0f, 1f)] public float cheerVolume = 0.35f;

            public bool Ready => gifts != null && boxes != null && barrel != null && fence != null && snowman != null;
        }

        public enum By { Body, Dash, Fist, Ball }

        /// <summary>One thing's place: x and z on the lawn, turned so many degrees.</summary>
        public readonly struct Spot
        {
            public readonly SmashProp.Kind kind;
            public readonly Vector2 at;
            public readonly float turn;
            public Spot(SmashProp.Kind kind, float x, float z, float turn)
            {
                this.kind = kind;
                at = new Vector2(x, z);
                this.turn = turn;
            }
        }

        private Rules rules;
        private BallValleyGate gate;
        private BallValleyStage stage;
        private BallValleyPlayer player;
        private readonly List<SmashProp> props = new();
        private readonly ParticleSystem[] bits = new ParticleSystem[3];
        private readonly List<(Transform thing, Vector3 vel, Vector3 spin, float until)> tossed = new();
        private readonly List<MeshRenderer> tossPool = new();
        private readonly AudioSource[] voices = new AudioSource[6];
        private AudioSource crowd;
        private InputAction stick;
        private int voice, dashSeen = -1, chain, lastCheer = -1;
        private float lastSmash = -99f, nextBig, nextAgain, startedAt, firstSmash = -1f, firstBall = -1f, quickAt = -99f, stillFrom;
        private bool written;
        private readonly int[] by = new int[4];

        public IReadOnlyList<SmashProp> Props => props;
        public int Seed { get; private set; }
        /// <summary>He has done something: from now on every ball that goes in counts.</summary>
        public bool Begun { get; private set; }
        /// <summary>Things he has broken (each place counts once), of how many; the longest chain; the fireworks.</summary>
        public int Smashed { get; private set; }
        public int Of => props.Count;
        public int LongestChain { get; private set; }
        public int BigChains { get; private set; }
        /// <summary>All breaks, also of things that had come back; how often he was stopped short beside a thing or a ball.</summary>
        public int Breaks { get; private set; }
        public int Stops { get; private set; }
        public float Seconds => Time.time - startedAt;
        public float FirstSmash => firstSmash;
        public string Words => Smashed == 0 ? "Rush in! Any cave counts." : "SMASHED " + Smashed;

        // ------------------------------------------------------------------------------------------------ where it all stands

        private const float StartZ = -4f, Arc = 12f;

        /// <summary>The six balls: a wide loose heap, with a run-up before it.</summary>
        public static Vector2[] Heap(int seed)
        {
            var dice = new System.Random(seed * 7919 + 3);
            var at = new Vector2[] { new(0f, 1.2f), new(-1.05f, 3.3f), new(1.05f, 3.3f), new(0f, 5.1f), new(-4.1f, 2.7f), new(4.1f, 2.7f) };
            for (int i = 0; i < at.Length; i++) at[i] += new Vector2(Dice(dice, 0.12f), Dice(dice, 0.12f));
            return at;
        }

        private static float Dice(System.Random dice, float most) => ((float)dice.NextDouble() * 2f - 1f) * most;

        /// <summary>Every thing's place for this seed (the lane bends to the right or to the left).</summary>
        public static List<Spot> Plan(int seed)
        {
            var dice = new System.Random(seed * 6151 + 11);
            float side = (seed & 1) == 0 ? 1f : -1f;
            var plan = new List<Spot>();
            void Put(SmashProp.Kind kind, float x, float z, float turn) => plan.Add(new Spot(kind, x * side, z, turn * side));
            void OnArc(SmashProp.Kind kind, float degrees, float far)
            {
                float a = degrees * Mathf.Deg2Rad;
                Put(kind, Mathf.Sin(a) * far, StartZ + Mathf.Cos(a) * far, degrees);
            }

            // Behind the balls: a thin line of gifts with one gap, and beyond it a fence on one side, a giant snowman on the other.
            int gap = dice.Next(-3, 4);
            for (int i = -4; i <= 4; i++) if (i != gap) OnArc(SmashProp.Kind.Gifts, i * 6.6f + Dice(dice, 0.8f), Arc + Dice(dice, 0.25f));
            // (Where the first rush sends the balls: about 24 degrees to either side, or straight on into the cave.)
            OnArc(SmashProp.Kind.Fence, 17.2f, Arc + 2f);
            OnArc(SmashProp.Kind.Fence, 24.9f, Arc + 2f);
            OnArc(SmashProp.Kind.Snowman, -24.5f + Dice(dice, 1.5f), Arc + 1.9f);
            OnArc(SmashProp.Kind.Fence, 40f, Arc);
            OnArc(SmashProp.Kind.Barrel, -37f + Dice(dice, 1f), Arc - 0.4f);
            OnArc(SmashProp.Kind.Barrel, -43f + Dice(dice, 1f), Arc - 0.4f);

            // The lane: from the fence round the end of the field, rows of barrels at one side of it, then at the other.
            var way = new Vector2[] { new(9.2f, 2.8f), new(14.2f, 1.2f), new(18f, -2.6f), new(19.4f, -7f) };
            const int rows = 6;
            for (int k = 0; k < rows; k++)
            {
                float t = (k + 0.5f) / rows;
                var at = Curve(way, t);
                var on = (Curve(way, t + 0.02f) - Curve(way, t - 0.02f)).normalized;
                var across = new Vector2(on.y, -on.x) * ((k & 1) == 0 ? 1f : -1f);
                float turn = Mathf.Atan2(on.x, on.y) * Mathf.Rad2Deg;
                bool boxes = dice.Next(4) == 0;
                for (int i = 0; i < 2; i++)
                {
                    var spot = at + across * (0.65f + i * 1.15f + Dice(dice, 0.12f)) + on * Dice(dice, 0.25f);
                    Put(boxes ? SmashProp.Kind.Gifts : SmashProp.Kind.Barrel, spot.x, spot.y, turn + Dice(dice, 25f));
                }
            }

            // Its end: the next crash.
            Put(SmashProp.Kind.Snowman, 18.6f + Dice(dice, 0.3f), -8.4f, 15f);
            Put(SmashProp.Kind.Fence, 16.2f, -8.1f, -20f);
            Put(SmashProp.Kind.Fence, 21.1f, -7.3f, 35f);
            return plan;
        }

        private static Vector2 Curve(Vector2[] p, float t)
        {
            float u = 1f - t;
            return u * u * u * p[0] + 3f * u * u * t * p[1] + 3f * u * t * t * p[2] + t * t * t * p[3];
        }

        public void Build(BallValleyGate of, BallValleyStage on, Rules set, int seed)
        {
            gate = of;
            stage = on;
            rules = set;
            Seed = seed;
            player = of.GetComponent<BallValleyPlayer>();
            player.walkPush = set.walkPush;
            startedAt = Time.time;
            bool snowTime = ThemeState.Is(ThemeState.Christmas);
            foreach (var spot in Plan(seed))
            {
                var from = spot.kind switch
                {
                    SmashProp.Kind.Gifts => snowTime ? set.gifts : set.boxes,
                    SmashProp.Kind.Barrel => set.barrel,
                    SmashProp.Kind.Fence => set.fence,
                    _ => set.snowman,
                };
                var at = new Vector3(spot.at.x, 0f, spot.at.y);
                if (stage.valley != null && stage.valley.DistanceToNearestPit(at) < 2f) continue;
                // (A snowman looks at where the player starts.)
                float turn = spot.kind == SmashProp.Kind.Snowman ? Quaternion.LookRotation(new Vector3(0f, 0f, StartZ) - at).eulerAngles.y : spot.turn;
                var p = Instantiate(from, at, Quaternion.Euler(0f, turn, 0f), transform);
                p.Lane = this;
                p.Solid = p.GetComponentInChildren<Collider>();
                if (p.look != null && !p.look.TryGetComponent(out p.Jiggle)) p.Jiggle = p.look.gameObject.AddComponent<PropJiggle>();
                Through(p);
                props.Add(p);
            }
            Pieces(SmashProp.Bits.Wood, set.wood);
            Pieces(SmashProp.Bits.Paper, set.paper);
            Pieces(SmashProp.Bits.Snow, set.snow);
            for (int i = 0; i < voices.Length; i++) voices[i] = Voice("Crash " + i, 1f, 5f);
            crowd = Voice("Cheer", 0.4f, 12f);
            if (set.firework != null) EffectPool.Warm(set.firework);
            if (set.stickDashes)
            {
                stick = new InputAction("Valley Dash", InputActionType.Button, "<XRController>{LeftHand}/thumbstickClicked");
                stick.Enable();
            }
            Fist.Landed += OnPunch;
        }

        // The player's body goes through it (nothing ever stops him short); a collider that was off has forgotten that.
        private void Through(SmashProp p)
        {
            var body = player.BodyCollider;
            if (p.Solid != null && body != null) Physics.IgnoreCollision(p.Solid, body, true);
        }

        private AudioSource Voice(string called, float placed, float near)
        {
            var go = new GameObject(called);
            go.transform.SetParent(transform, false);
            var v = go.AddComponent<AudioSource>();
            v.playOnAwake = false;
            v.spatialBlend = placed;
            v.minDistance = near;
            v.maxDistance = 60f;
            v.dopplerLevel = 0f;
            return v;
        }

        private void OnDestroy()
        {
            Fist.Landed -= OnPunch;
            stick?.Dispose();
            Write(false);
        }

        // ------------------------------------------------------------------------------------------------ breaking

        private void Update()
        {
            if (rules == null || Time.timeScale <= 0f) return;
            if (stick != null && stick.WasPressedThisFrame()) player.DashNow();
            if (player.Able)
            {
                var at = player.Centre;
                var going = player.Velocity;
                bool dash = player.Dashing;
                foreach (var p in props)
                {
                    if (p.Down) continue;
                    float gap = p.Gap(at, out var way) - player.bodyRadius;
                    if (gap > rules.dashReach) continue;
                    float into = Vector3.Dot(going, way);
                    if (dash ? into > -0.5f : (gap < 0.1f && into > rules.breakWalk) || gap < -0.15f) Smash(p, dash ? player.DashWay * player.dashSpeed : going, dash ? By.Dash : By.Body);
                }
                Stopped(going.magnitude, at);
            }
            Toss();
            if (rules.againAfter > 0f && Time.time >= nextAgain)
            {
                nextAgain = Time.time + 0.5f;
                Again();
            }
            if (firstBall < 0f)
                foreach (var b in stage.players)
                    if (b != null && !b.isHuman && b.lastHumanTouch > 0f)
                    {
                        firstBall = Seconds;
                        Begun = true;
                        break;
                    }
        }

        // A thing a fast ball is about to hit breaks a step before, so the ball doesn't bounce off it.
        private void FixedUpdate()
        {
            if (rules == null) return;
            foreach (var b in stage.players)
            {
                if (b == null || b.isHuman || !b.alive || b.head == null || b.lastHumanTouch <= 0f) continue;
                var body = b.head.rb;
                var v = BallValleyStage.Flat(body.linearVelocity);
                float speed = v.magnitude;
                if (speed < rules.breakBall) continue;
                foreach (var p in props)
                {
                    if (p.Down) continue;
                    float gap = p.Gap(body.position, out var way) - b.radius;
                    float into = Vector3.Dot(v, way);
                    if (into < rules.breakBall * 0.5f || gap > into * Time.fixedDeltaTime * 2f + 0.04f) continue;
                    Smash(p, v, By.Ball);
                    v *= p.keeps;
                    body.linearVelocity = new Vector3(v.x, body.linearVelocity.y, v.z);
                }
            }
        }

        private void OnPunch(Fist.PunchLanded landed)
        {
            if (landed.Hit == null) return;
            var p = landed.Hit.GetComponentInParent<SmashProp>();
            if (p == null || p.Lane != this) return;
            var eyes = Camera.main;
            Smash(p, eyes != null ? BallValleyStage.Flat(eyes.transform.forward).normalized * Mathf.Clamp(landed.Speed, 3f, 8f) : Vector3.forward * 4f, By.Fist);
        }

        /// <summary>It breaks: this way, this fast (m/s), by this.</summary>
        public void Smash(SmashProp p, Vector3 going, By how)
        {
            if (p == null || p.Down) return;
            p.Down = true;
            p.DownAt = Time.time;
            Begun = true;
            Breaks++;
            by[(int)how]++;
            if (!p.Counted)
            {
                p.Counted = true;
                Smashed++;
            }
            if (firstSmash < 0f) firstSmash = Seconds;
            float speed = Mathf.Min(going.magnitude, 14f);
            going = speed > 0.1f ? going.normalized * speed : transform.forward;
            Fly(p, going);
            if (p.Solid != null) p.Solid.enabled = false;
            if (p.look != null) p.look.gameObject.SetActive(false);
            Sound(p);

            // The first of a dash: a part of its rest is over.
            if (how == By.Dash && dashSeen != player.Dashes)
            {
                dashSeen = player.Dashes;
                player.DashSooner(rules.dashBack);
            }
            chain = Time.time - lastSmash <= rules.chainWithin ? chain + 1 : 1;
            lastSmash = Time.time;
            LongestChain = Mathf.Max(LongestChain, chain);
            if (chain >= rules.bigChain && Time.time >= nextBig) Big(p.transform.position);
        }

        private void Fly(SmashProp p, Vector3 going)
        {
            var middle = p.transform.position + Vector3.up * (p.high * 0.5f);
            var flat = BallValleyStage.Flat(going);
            var system = bits[(int)p.bits];
            if (system != null)
            {
                var along = p.transform.right * p.half;
                for (int i = 0; i < p.pieces; i++)
                {
                    var off = UnityEngine.Random.insideUnitSphere;
                    system.Emit(new ParticleSystem.EmitParams
                    {
                        position = middle + new Vector3(off.x * p.radius, off.y * p.high * 0.45f, off.z * p.radius) + along * UnityEngine.Random.Range(-1f, 1f),
                        velocity = flat * UnityEngine.Random.Range(0.35f, 0.75f) + new Vector3(off.x, 0f, off.z) * 2.4f + Vector3.up * UnityEngine.Random.Range(1.6f, 4.2f),
                        startSize = UnityEngine.Random.Range(0.8f, 1.45f),
                    }, 1);
                }
            }
            Gfx.Puff(middle, p.bits switch
            {
                SmashProp.Bits.Snow => new Color(0.95f, 0.97f, 1f, 0.85f),
                SmashProp.Bits.Paper => new Color(1f, 0.93f, 0.8f, 0.6f),
                _ => new Color(0.75f, 0.6f, 0.42f, 0.6f),
            }, p.bits == SmashProp.Bits.Snow ? 10 : 5, 0.9f, 3f, false);
            foreach (var part in p.loose)
            {
                if (part == null || tossed.Count >= 8) continue;
                var copy = tossPool.Find(t => !t.gameObject.activeSelf);
                if (copy == null)
                {
                    var go = new GameObject("Tossed");
                    go.transform.SetParent(transform, false);
                    go.AddComponent<MeshFilter>();
                    copy = go.AddComponent<MeshRenderer>();
                    copy.shadowCastingMode = ShadowCastingMode.Off;
                    tossPool.Add(copy);
                }
                copy.GetComponent<MeshFilter>().sharedMesh = part.GetComponent<MeshFilter>().sharedMesh;
                copy.sharedMaterials = part.sharedMaterials;
                copy.transform.SetPositionAndRotation(part.transform.position, part.transform.rotation);
                copy.transform.localScale = part.transform.lossyScale;
                copy.gameObject.SetActive(true);
                tossed.Add((copy.transform, flat * 0.55f + new Vector3(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(3.5f, 5.5f), UnityEngine.Random.Range(-1f, 1f)),
                    UnityEngine.Random.onUnitSphere * 400f, Time.time + 1.8f));
            }
        }

        // The whole parts in the air: they fly, bounce once or twice, and are gone.
        private void Toss()
        {
            for (int i = tossed.Count - 1; i >= 0; i--)
            {
                var (thing, vel, spin, until) = tossed[i];
                if (Time.time >= until)
                {
                    thing.gameObject.SetActive(false);
                    tossed.RemoveAt(i);
                    continue;
                }
                vel += Physics.gravity * Time.deltaTime;
                var at = thing.position + vel * Time.deltaTime;
                if (at.y < 0.08f && vel.y < 0f)
                {
                    at.y = 0.08f;
                    vel = new Vector3(vel.x * 0.6f, -vel.y * 0.35f, vel.z * 0.6f);
                    spin *= 0.5f;
                }
                thing.position = at;
                thing.Rotate(spin * Time.deltaTime, Space.World);
                float left = until - Time.time;
                if (left < 0.3f) thing.localScale *= Mathf.Clamp01(1f - Time.deltaTime / Mathf.Max(0.02f, left));
                tossed[i] = (thing, vel, spin, until);
            }
        }

        private void Pieces(SmashProp.Bits kind, Mesh[] shapes)
        {
            if (shapes == null || shapes.Length == 0 || shapes[0] == null || rules.bitsMaterial == null) return;
            var go = new GameObject("Bits " + kind);
            go.SetActive(false);
            go.transform.SetParent(transform, false);
            var system = go.AddComponent<ParticleSystem>();
            var main = system.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = rules.mostBits;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1f, 1.7f);
            main.startSpeed = 0f;
            main.gravityModifier = 1f;
            main.startRotation3D = true;
            main.startRotationX = main.startRotationY = main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            var emission = system.emission;
            emission.enabled = false;
            var shape = system.shape;
            shape.enabled = false;
            var turn = system.rotationOverLifetime;
            turn.enabled = true;
            turn.separateAxes = true;
            turn.x = turn.y = turn.z = new ParticleSystem.MinMaxCurve(-7f, 7f);
            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.75f, 1f), new Keyframe(1f, 0f)));
            // (One flat floor, no look at the world: cheap.)
            var hit = system.collision;
            hit.enabled = true;
            hit.type = ParticleSystemCollisionType.Planes;
            var floor = new GameObject("Floor").transform;
            floor.SetParent(transform, false);
            floor.position = Vector3.up * 0.03f;
            hit.AddPlane(floor);
            hit.bounce = 0.35f;
            hit.dampen = 0.35f;
            hit.radiusScale = 0.2f;
            var draw = go.GetComponent<ParticleSystemRenderer>();
            draw.renderMode = ParticleSystemRenderMode.Mesh;
            draw.enableGPUInstancing = false;
            draw.SetMeshes(shapes, Mathf.Min(4, shapes.Length));
            draw.alignment = ParticleSystemRenderSpace.World;
            draw.sharedMaterial = rules.bitsMaterial;
            draw.shadowCastingMode = ShadowCastingMode.Off;
            draw.receiveShadows = false;
            go.SetActive(true);
            system.Play();
            bits[(int)kind] = system;
        }

        private float lastSound = -1f;

        private void Sound(SmashProp p)
        {
            if (p.sounds.Length == 0 || Time.time - lastSound < 0.04f) return;
            lastSound = Time.time;
            var v = voices[voice++ % voices.Length];
            v.transform.position = p.transform.position + Vector3.up * 0.5f;
            v.clip = p.sounds[UnityEngine.Random.Range(0, p.sounds.Length)];
            v.pitch = UnityEngine.Random.Range(0.92f, 1.12f);
            v.volume = p.volume;
            v.Play();
        }

        private void Big(Vector3 at)
        {
            nextBig = Time.time + rules.bigRest;
            BigChains++;
            // (Out before the player, never over his head.)
            var from = player.Centre;
            var way = BallValleyStage.Flat(at - from);
            if (way.magnitude < 5f) at = from + (way.sqrMagnitude > 0.01f ? way.normalized : Vector3.forward) * 5f;
            if (rules.firework != null) EffectPool.Play(rules.firework, new Vector3(at.x, 0.2f, at.z), 1f, 6f);
            Cheer(at);
        }

        /// <summary>A ball went into this cave: they cheer there.</summary>
        public void Cheer(Vector3 at)
        {
            if (rules.cheers.Length == 0) return;
            lastCheer = (lastCheer + 1) % rules.cheers.Length;
            crowd.transform.position = at + Vector3.up;
            crowd.Stop();
            crowd.clip = rules.cheers[lastCheer];
            crowd.volume = rules.cheerVolume;
            crowd.Play();
        }

        // Broken things stand up again: far from the player, not where he looks or goes, and no ball beside them.
        private void Again()
        {
            var at = player.Centre;
            var eyes = Camera.main != null ? BallValleyStage.Flat(Camera.main.transform.forward).normalized : Vector3.zero;
            foreach (var p in props)
            {
                if (!p.Down || Time.time - p.DownAt < rules.againAfter) continue;
                var to = BallValleyStage.Flat(p.transform.position - at);
                if (to.magnitude < rules.againFrom || Vector3.Dot(to.normalized, eyes) > 0.6f) continue;
                bool free = true;
                foreach (var b in stage.players)
                    if (b != null && !b.isHuman && b.alive && b.head != null && p.Gap(b.head.rb.position, out _) < b.radius + 1f) free = false;
                if (!free) continue;
                p.Down = false;
                if (p.look != null) p.look.gameObject.SetActive(true);
                if (p.Solid != null) p.Solid.enabled = true;
                Through(p);
                if (p.Jiggle != null) p.Jiggle.PopUp();
                return;   // (one at a time)
            }
        }

        // For the playtest: he was walking and stood still at once, right beside a ball or a thing.
        private void Stopped(float speed, Vector3 at)
        {
            if (speed > 0.1f) stillFrom = Time.time;
            if (speed > 0.9f) quickAt = Time.time;
            // (Still for a moment: one frame between a dash and the next step is no stop.)
            if (Time.time - stillFrom < 0.15f || Time.time - quickAt > 0.4f) return;
            quickAt = -99f;
            foreach (var p in props)
                if (!p.Down && p.Gap(at, out _) < player.bodyRadius + 0.3f)
                {
                    Stops++;
                    return;
                }
            foreach (var b in stage.players)
                if (b != null && !b.isHuman && b.alive && b.head != null && BallValleyStage.Flat(b.head.rb.position - at).magnitude < b.radius + player.bodyRadius + 0.3f)
                {
                    Stops++;
                    return;
                }
        }

        // ------------------------------------------------------------------------------------------------ its line in the playtest log

        private const string Header = "when,seed,theme,result,seconds,first_smash_s,first_ball_s,smashed,of,breaks,longest_chain,big_chains,by_body,by_dash,by_fist,by_ball,dashes,falls,stopped_short,balls_in,play_no";
        private static int plays;
        internal static string TestFolder;
        public static string FilePath => Path.Combine(TestFolder ?? Path.Combine(Application.persistentDataPath, "Playtest"), "Valley_Smash.csv");

        public void Finish() => Write(true);

        private void Write(bool done)
        {
            if (written || rules == null) return;
            written = true;
            plays++;
            if (!CoinLog.Playtest || CoinSettings.I == null || !CoinSettings.I.log) return;
            static string F(float v) => v.ToString("0.0", CultureInfo.InvariantCulture);
            string line = string.Join(",", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture), Seed, ThemeState.Current, done ? "done" : "left", F(Seconds),
                F(firstSmash), F(firstBall), Smashed, Of, Breaks, LongestChain, BigChains, by[0], by[1], by[2], by[3], player != null ? player.Dashes : 0, player != null ? player.Falls : 0, Stops, gate != null ? gate.Pocketed : 0, plays);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                if (!File.Exists(FilePath)) File.WriteAllText(FilePath, Header + "\n");
                File.AppendAllText(FilePath, line + "\n");
            }
            catch (Exception e) { Debug.LogWarning($"[BallValley] The playtest log couldn't be written ({e.Message})."); }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => plays = 0;
    }
}
