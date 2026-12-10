using System.Collections.Generic;
using Game.Enemies;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using FsmFloat = HutongGames.PlayMaker.FsmFloat;
using FsmVariables = HutongGames.PlayMaker.FsmVariables;

namespace Game.PlayGround
{
    /// <summary>
    /// Gate 1 as a junkyard (user, 2026-11-27): "make this junk yard a endless ground ... if Player go to far, to the edge
    /// of map, player will go around the map ... only the middle of the map, which light up by the fire of the cauldron
    /// ... darkness for the rest of the map) walking in the dark too long Player's health would drop by time."
    /// Goes on the PlayGround's root (Play_Ground_Z). While it's out:
    /// - The yard is Half Size metres each way round its middle (where the cauldron pops out). Walk past an edge and you
    ///   come in at the other side; slimes, junk and candies too. The floor reaches a little past the edges (the Teleport
    ///   Area, set up by Tools > 429 Game > PlayGround > Set Up Junkyard) and the enemies' NavMesh is stretched over it
    ///   (Live NavMesh Extend). A dark ground plane reaches far beyond, so the edge never shows.
    /// - Dark: the house's ambient and fog are swapped for Ambient and a black Fog. One strong light high over the cauldron
    ///   (Light Height) lights a circle round it, flickering like the fire.
    /// - The dark hurts: outside Safe Radius of the light for Grace Seconds, Drain health every tick, the ticks getting
    ///   faster the longer they stay out (from Tick Seconds x to y over Ramp Seconds). Never below Lowest Health (like
    ///   poison: only a real hit finishes the player). Back in the light it stops at once.
    /// Everything is put back when the PlayGround goes (the exit, a Game Over).
    /// </summary>
    [DisallowMultipleComponent]
    public class JunkyardYard : MonoBehaviour
    {
        [Header("The yard")]
        [Tooltip("Half the yard's size, in metres from its middle: past it you come in at the other side.")]
        [Min(5f)] public float halfSize = 30f;
        [Tooltip("Its middle, in the PlayGround's own space, when the PlayGround's field isn't measured (else the field's middle).")]
        public Vector3 middleSpot = new(0f, 0f, 1.4f);
        [Tooltip("A ground plane this many metres wide under the yard and far beyond it (looks only, no collider), so the " +
                 "yard's edge never shows. 0 = none.")]
        [Min(0f)] public float groundBeyond = 240f;
        [Tooltip("Its look: a copy of the field's ground material with this name (tiled to fit), else this colour.")]
        public string groundMaterialName = "Grass_Ground_Mat";
        [Min(0.1f)] public float groundTileMetres = 6f;
        public Color groundColour = new(0.05f, 0.06f, 0.05f);
        [Tooltip("Seconds between looks for slimes, junk and candies past an edge.")]
        [Min(0.05f)] public float wrapThingsEvery = 0.25f;
        [Tooltip("The field's walls go down this many seconds after the PlayGround comes (the yard is open). Negative: left.")]
        public float wallsDownAfter = 3f;
        [Tooltip("The PlayGround's magic hat spawner, switched off (no hat: a hit on the pot shows the recipe).")]
        public string hatSpawner = "Recipe_Hat_Pos";

        [Header("The fire's light")]
        public Color lightColour = new(1f, 0.6f, 0.32f);
        [Tooltip("How high over the cauldron the light hangs, in metres (it points down).")]
        [Min(1f)] public float lightHeight = 9f;
        [Min(1f)] public float lightRange = 17f;
        [Min(0f)] public float lightIntensity = 26f;
        [Range(10f, 170f)] public float spotAngle = 95f;
        [Tooltip("How much it flickers like a fire (0 = steady).")]
        [Range(0f, 0.5f)] public float flicker = 0.12f;
        [Tooltip("The PlayGround's own lamps (its overhead Point Light) burn at this share while the yard is out (user " +
                 "2026-12-07: the cauldron's is the only main light): 0 = off, 1 = as they are. Seeds, gear, the fairy's, " +
                 "effects, weapons and monsters keep theirs.")]
        [Range(0f, 1f)] public float otherLights = 0f;
        [Tooltip("A lamp under something with one of these in its name is a candle (the junk's and the props').")]
        public string[] lampNames = { "Candle", "Chandelier", "Lamp", "Lantern", "Torch", "Pole_Light" };
        [Tooltip("The candles burn at this share of their own (flickering) brightness while the yard is out (user " +
                 "2026-12-07: \"Small glows\"): 0 = off, 1 = as they are. Their flames always show.")]
        [Range(0f, 1f)] public float candleGlow = 0.6f;
        [Tooltip("...and reach at most this many metres: a small glow round the flame, not a light over the field " +
                 "(0 = their own reach).")]
        [Min(0f)] public float candleRange = 2f;

        [Header("The dark")]
        [Tooltip("The ambient light while the yard is out (nearly black).")]
        public Color ambient = new(0.03f, 0.03f, 0.045f);
        [Tooltip("The fog while the yard is out: start, end in metres (the camera sees 40 m).")]
        public Vector2 fog = new(4.5f, 20f);
        public Color fogColour = Color.black;

        [Header("The dark hurts")]
        [Tooltip("Within this many metres of the light (flat) the player is safe.")]
        [Min(1f)] public float safeRadius = 10f;
        [Tooltip("Seconds in the dark before it starts to hurt.")]
        [Min(0f)] public float graceSeconds = 5f;
        [Tooltip("Health a tick (before the player's toughness; whole, at least 1).")]
        [Min(0f)] public float drain = 1f;
        [Tooltip("Seconds between ticks: x at first, y after Ramp Seconds in the dark.")]
        public Vector2 tickSeconds = new(2f, 0.75f);
        [Min(0.1f)] public float rampSeconds = 30f;
        [Tooltip("The dark never takes the player below this health.")]
        [Min(1f)] public float lowestHealth = 1f;

        /// <summary>The yard out now (null when there's none).</summary>
        public static JunkyardYard Current { get; private set; }
        /// <summary>The yard's middle (world).</summary>
        public Vector3 Middle => middle;
        /// <summary>Seconds the player has been out in the dark (0 in the light).</summary>
        public float DarkSeconds => darkFor;
        /// <summary>How many times the player has come round an edge (for tests).</summary>
        public int PlayerWraps { get; private set; }
        /// <summary>Health the dark has taken so far (for tests).</summary>
        public float DarkTaken { get; private set; }

        private const string HealthFsm = "PlayerHealth";
        private const string HealthVariable = "PlayerHealth";
        private const string SpawnedStuffVariable = "CurrentlySpawnedStuffs";

        private Vector3 middle;
        private XROrigin origin;
        private FsmFloat health;
        private Light fireLight;
        private GameObject ground;
        private Material groundMaterial;
        private bool lookSet;
        private float fogStartWas, fogEndWas;
        private Color fogColourWas, ambientWas;
        private bool fogWas;
        private UnityEngine.Rendering.SphericalHarmonicsL2 probeWas;
        private float darkFor;
        private float nextDrain;
        private float nextThings;
        private float flickerSeed;
        private readonly List<Rigidbody> bodies = new();
        private readonly List<NavMeshAgent> agents = new();
        private GameObject floor;
        private float enabledAt;
        private bool wallsDone;
        // Each lamp quieted, with its own brightness (last seen), whether it was on, its own reach, what we set, and
        // whether it's a candle (Candle Glow / Candle Range) or one of the PlayGround's own (Other Lights).
        private struct Quieted
        {
            public float own, setTo, rangeWas;
            public bool wasOn, candle;
        }
        private readonly Dictionary<Light, Quieted> dimmed = new();
        private readonly List<Light> lampKeys = new();
        private float nextDim;

        private void Awake()
        {
            // No magic hat in the junkyard.
            if (string.IsNullOrEmpty(hatSpawner)) return;
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name != hatSpawner) continue;
                foreach (var fsm in t.GetComponents<PlayMakerFSM>()) fsm.enabled = false;
            }
        }

        private void OnEnable()
        {
            Current = this;
            enabledAt = Time.time;
            wallsDone = false;
            flickerSeed = Random.Range(0f, 100f);
            middle = FindMiddle();
            // The dark look comes in Update, once no green path darkness is fading the house light (it would put the
            // house light back over ours, and we'd remember its dimmed light as the house's).
            MakeLight();
            MakeGround();
            MakeFloor();
            LiveNavMesh.Extend(this, YardBounds());
        }

        private void OnDisable()
        {
            if (Current == this) Current = null;
            LiveNavMesh.Release(this);
            PutLookBack();
            foreach (var pair in dimmed)
            {
                if (pair.Key == null) continue;
                pair.Key.intensity = pair.Value.own;
                pair.Key.range = pair.Value.rangeWas;
                pair.Key.enabled = pair.Value.wasOn;
            }
            dimmed.Clear();
            if (fireLight != null) Destroy(fireLight.gameObject);
            if (ground != null) Destroy(ground);
            if (groundMaterial != null) Destroy(groundMaterial);
            if (floor != null) Destroy(floor);
            fireLight = null;
            ground = null;
            groundMaterial = null;
            floor = null;
        }

        private void Start()
        {
            // Measured again once the field has its size (its Start runs after this OnEnable).
            middle = FindMiddle();
            if (ground != null) ground.transform.position = new Vector3(middle.x, ground.transform.position.y, middle.z);
            if (floor != null) floor.transform.position = new Vector3(middle.x, middle.y - 0.5f, middle.z);
            LiveNavMesh.Extend(this, YardBounds());
        }

        private Bounds YardBounds() =>
            new(middle + Vector3.up * 2f, new Vector3((halfSize + 3f) * 2f, 8f, (halfSize + 3f) * 2f));

        // The yard's floor: a box on the Teleport layer reaching a little past the edges, so the player walks (and
        // teleports) anywhere in it and the enemies' NavMesh covers it. Teleporting works like on the PlayGround's own floor.
        private void MakeFloor()
        {
            if (floor != null) return;
            var template = GetComponentInChildren<TeleportationArea>(true);
            floor = new GameObject("Junkyard Floor");
            floor.SetActive(false);
            int layer = LayerMask.NameToLayer("Teleport");
            if (layer >= 0) floor.layer = layer;
            floor.transform.SetPositionAndRotation(new Vector3(middle.x, middle.y - 0.5f, middle.z), Quaternion.identity);
            floor.transform.SetParent(transform, true);
            var box = floor.AddComponent<BoxCollider>();
            var scale = floor.transform.lossyScale;
            float width = (halfSize + 3f) * 2f;
            box.size = new Vector3(width / Mathf.Max(0.0001f, scale.x), 1f / Mathf.Max(0.0001f, scale.y), width / Mathf.Max(0.0001f, scale.z));
            var area = floor.AddComponent<TeleportationArea>();
            area.colliders.Clear();
            area.colliders.Add(box);
            if (template != null)
            {
                area.interactionLayers = template.interactionLayers;
                area.matchOrientation = template.matchOrientation;
                area.teleportTrigger = template.teleportTrigger;
                if (template.interactionManager != null) area.interactionManager = template.interactionManager;
            }
            floor.SetActive(true);
        }

        private Vector3 FindMiddle()
        {
            if (TryGetComponent(out PlayGroundField field) && field.Field.width > 2f && field.Field.height > 2f)
                return new Vector3(field.Field.center.x, transform.position.y, field.Field.center.y);
            return transform.TransformPoint(middleSpot);
        }

        private void Update()
        {
            if (origin == null)
            {
                origin = FindAnyObjectByType<XROrigin>();
                if (origin == null) return;
            }
            // Gate 1's Shooting Slimes runs far off (2026-12-10): the yard sleeps meanwhile (no wrapping the player or
            // things back round its edges, no look of its own); the stage puts the look back as it ends.
            if (Game.Bonus.ShootingSlimesStage.Running != null) return;
            if (!lookSet)
            {
                if (Game.Story.GreenPathDarkness.Darkness <= 0f) SetLook();
            }
            else KeepLook();
            if (!wallsDone && wallsDownAfter >= 0f && Time.time - enabledAt >= wallsDownAfter)
            {
                wallsDone = true;
                if (TryGetComponent(out PlayGroundField field)) field.WallsDown(0);
            }
            WrapPlayer();
            if (Time.time >= nextThings)
            {
                nextThings = Time.time + wrapThingsEvery;
                WrapThings();
            }
            UpdateLight();
            if (Time.time >= nextDim)
            {
                nextDim = Time.time + 1f;
                DimOtherLights();
            }
            DarkHurts();
        }

        // The fire is the only main light (user 2026-12-07): the candles in the yard keep a small glow (Candle Glow x their
        // brightness, Candle Range at most; user: "Small glows"), the PlayGround's own lamps burn at Other Lights (0 =
        // switched off), set once each. Not the player's, the cauldron's, a seed's (Seed_, The_Seed) or an effect's (the
        // purple hole's): those must show. Anything else (gear, monsters, arrows) isn't a lamp: left alone.
        private void DimOtherLights()
        {
            // Lamps gone (a candle smashed) are forgotten.
            lampKeys.Clear();
            foreach (var pair in dimmed) if (pair.Key == null) lampKeys.Add(pair.Key);
            foreach (var gone in lampKeys) dimmed.Remove(gone);
            var pot = CauldronDefence.Current;
            foreach (var lamp in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (lamp == null || lamp == fireLight || lamp.type == LightType.Directional || dimmed.ContainsKey(lamp)) continue;
                var at = lamp.transform.position;
                if (Mathf.Abs(at.x - middle.x) > halfSize + 5f || Mathf.Abs(at.z - middle.z) > halfSize + 5f || at.y - middle.y > 30f) continue;
                if (origin != null && lamp.transform.IsChildOf(origin.transform)) continue;
                if (pot != null && lamp.transform.IsChildOf(pot.transform)) continue;
                if (KeepsItsLight(lamp.transform)) continue;
                bool candle = IsCandle(lamp.transform);
                if (!candle && !lamp.transform.IsChildOf(transform)) continue;
                float share = candle ? candleGlow : otherLights;
                bool cap = candle && candleRange > 0f && lamp.range > candleRange;
                if (share >= 1f && !cap) continue;
                var was = new Quieted { own = lamp.intensity, wasOn = lamp.enabled, rangeWas = lamp.range, candle = candle };
                if (share <= 0f) lamp.enabled = false;
                else lamp.intensity = was.own * share;
                if (cap) lamp.range = candleRange;
                was.setTo = lamp.intensity;
                dimmed[lamp] = was;
            }
        }

        // Candles keep their own flicker (an Animator on the light writes its brightness every frame, which undid the old
        // dimming; it never touches the reach): after it, each quieted lamp is set again: off stays off, a dimmed one is
        // its own brightness x its share (Candle Glow / Other Lights).
        private void LateUpdate()
        {
            if (dimmed.Count == 0) return;
            lampKeys.Clear();
            lampKeys.AddRange(dimmed.Keys);
            foreach (var lamp in lampKeys)
            {
                if (lamp == null) continue;
                var was = dimmed[lamp];
                float share = was.candle ? candleGlow : otherLights;
                if (share <= 0f)
                {
                    if (lamp.enabled) lamp.enabled = false;
                    continue;
                }
                if (!lamp.enabled && was.wasOn) lamp.enabled = true;
                if (was.candle && candleRange > 0f && lamp.range > candleRange) lamp.range = candleRange;
                if (Mathf.Approximately(lamp.intensity, was.setTo)) continue;
                was.own = lamp.intensity;
                lamp.intensity = was.own * share;
                was.setTo = lamp.intensity;
                dimmed[lamp] = was;
            }
        }

        // A candle: under something named with a Lamp Names word (the junk's and the props' candles).
        private bool IsCandle(Transform t)
        {
            for (; t != null; t = t.parent)
            {
                foreach (var word in lampNames)
                {
                    if (!string.IsNullOrEmpty(word) && t.name.Contains(word)) return true;
                }
            }
            return false;
        }

        private static bool KeepsItsLight(Transform t)
        {
            for (; t != null; t = t.parent)
            {
                var name = t.name;
                if (name.StartsWith("Seed_") || name.StartsWith("The_Seed") || name.StartsWith("Purple_Hole") || name.Contains("Smoke")) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ the edges

        // How far something this far from the middle is moved to come in at the other side (zero inside the yard).
        private Vector3 Shift(Vector3 at)
        {
            var offset = at - middle;
            var shift = Vector3.zero;
            if (offset.x > halfSize) shift.x = -2f * halfSize;
            else if (offset.x < -halfSize) shift.x = 2f * halfSize;
            if (offset.z > halfSize) shift.z = -2f * halfSize;
            else if (offset.z < -halfSize) shift.z = 2f * halfSize;
            return shift;
        }

        // The head past an edge: the whole rig goes round, with whatever the hands hold.
        private void WrapPlayer()
        {
            var cam = origin.Camera;
            if (cam == null) return;
            var shift = Shift(cam.transform.position);
            if (shift == Vector3.zero) return;
            var rig = origin.transform;
            if (rig.TryGetComponent(out Game.Combat.PlayerLaunch launch)) launch.Stop();
            var held = new List<Transform>();
            foreach (var grab in FindObjectsByType<XRGrabInteractable>(FindObjectsSortMode.None))
            {
                if (grab != null && grab.isSelected) held.Add(grab.transform);
            }
            rig.position += shift;
            foreach (var thing in held)
            {
                thing.position += shift;
                if (thing.TryGetComponent(out Rigidbody body)) body.position = thing.position;
            }
            Physics.SyncTransforms();
            PlayerWraps++;
        }

        // Slimes walk round (Warp), loose junk and candies are moved round: anything under Currently Spawned Stuffs past
        // an edge (not what the player holds: that went with them).
        private void WrapThings()
        {
            var holder = FsmVariables.GlobalVariables.FindFsmGameObject(SpawnedStuffVariable);
            if (holder == null || holder.Value == null) return;
            holder.Value.GetComponentsInChildren(agents);
            foreach (var agent in agents)
            {
                if (agent == null || !agent.isActiveAndEnabled) continue;
                var shift = Shift(agent.transform.position);
                if (shift == Vector3.zero) continue;
                agent.Warp(agent.transform.position + shift);
            }
            holder.Value.GetComponentsInChildren(bodies);
            foreach (var body in bodies)
            {
                if (body == null || body.isKinematic || body.GetComponent<NavMeshAgent>() != null) continue;
                var shift = Shift(body.position);
                if (shift == Vector3.zero) continue;
                if (body.TryGetComponent(out XRGrabInteractable grab) && grab.isSelected) continue;
                body.position += shift;
                body.transform.position = body.position;
            }
            agents.Clear();
            bodies.Clear();
        }

        // ------------------------------------------------------------------ the light and the dark

        private void SetLook()
        {
            if (lookSet) return;
            fogWas = RenderSettings.fog;
            fogStartWas = RenderSettings.fogStartDistance;
            fogEndWas = RenderSettings.fogEndDistance;
            fogColourWas = RenderSettings.fogColor;
            ambientWas = RenderSettings.ambientLight;
            probeWas = RenderSettings.ambientProbe;
            RenderSettings.fog = true;
            RenderSettings.fogStartDistance = fog.x;
            RenderSettings.fogEndDistance = Mathf.Max(fog.x + 1f, fog.y);
            RenderSettings.fogColor = fogColour;
            RenderSettings.ambientLight = ambient;
            // The probe the lit shaders read, scaled the same as the ambient colour.
            float was = Mathf.Max(0.0001f, ambientWas.grayscale);
            RenderSettings.ambientProbe = probeWas * Mathf.Clamp(ambient.grayscale / was, 0f, 1f);
            lookSet = true;
        }

        // Something else put its own light or fog over the yard's (a fading green path darkness, a story moment): the
        // yard's dark comes back (what to put back at the end stays what was there first).
        private void KeepLook()
        {
            if (Game.Story.GreenPathDarkness.Darkness > 0f) return;
            bool same = RenderSettings.ambientLight == ambient && RenderSettings.fogColor == fogColour &&
                        Mathf.Approximately(RenderSettings.fogStartDistance, fog.x) &&
                        Mathf.Approximately(RenderSettings.fogEndDistance, Mathf.Max(fog.x + 1f, fog.y)) && RenderSettings.fog;
            if (same) return;
            RenderSettings.fog = true;
            RenderSettings.fogStartDistance = fog.x;
            RenderSettings.fogEndDistance = Mathf.Max(fog.x + 1f, fog.y);
            RenderSettings.fogColor = fogColour;
            RenderSettings.ambientLight = ambient;
            float was = Mathf.Max(0.0001f, ambientWas.grayscale);
            RenderSettings.ambientProbe = probeWas * Mathf.Clamp(ambient.grayscale / was, 0f, 1f);
        }

        private void PutLookBack()
        {
            if (!lookSet) return;
            RenderSettings.fog = fogWas;
            RenderSettings.fogStartDistance = fogStartWas;
            RenderSettings.fogEndDistance = fogEndWas;
            RenderSettings.fogColor = fogColourWas;
            RenderSettings.ambientLight = ambientWas;
            RenderSettings.ambientProbe = probeWas;
            lookSet = false;
        }

        private void MakeLight()
        {
            if (fireLight != null) return;
            var go = new GameObject("Junkyard Fire Light");
            go.transform.SetParent(transform, true);
            go.transform.SetPositionAndRotation(middle + Vector3.up * lightHeight, Quaternion.LookRotation(Vector3.down, Vector3.forward));
            fireLight = go.AddComponent<Light>();
            fireLight.type = LightType.Spot;
            fireLight.spotAngle = spotAngle;
            fireLight.innerSpotAngle = spotAngle * 0.55f;
            fireLight.range = lightRange;
            fireLight.color = lightColour;
            fireLight.intensity = lightIntensity;
            fireLight.shadows = LightShadows.None;
            fireLight.renderMode = LightRenderMode.ForcePixel;
        }

        // Over the cauldron (once it's out), flickering like its fire.
        private void UpdateLight()
        {
            if (fireLight == null) return;
            var pot = CauldronDefence.Current;
            var over = pot != null ? pot.transform.position : middle;
            fireLight.transform.position = new Vector3(over.x, over.y + lightHeight, over.z);
            float wobble = flicker > 0f ? (Mathf.PerlinNoise(flickerSeed, Time.time * 3.1f) - 0.5f) * 2f * flicker : 0f;
            fireLight.intensity = lightIntensity * (1f + wobble);
        }

        // A big plane under the yard and far round it (looks only), in the field's ground, tiled to fit.
        private void MakeGround()
        {
            if (groundBeyond <= 0f || ground != null) return;
            ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Junkyard Ground Beyond";
            Destroy(ground.GetComponent<Collider>());
            ground.transform.SetParent(transform, true);
            ground.transform.SetPositionAndRotation(new Vector3(middle.x, middle.y - 0.03f, middle.z), Quaternion.identity);
            // A Plane is 10 m wide at scale 1.
            float scale = groundBeyond / 10f;
            ground.transform.localScale = Vector3.one;
            ground.transform.localScale = new Vector3(scale / Mathf.Max(0.0001f, ground.transform.lossyScale.x),
                1f, scale / Mathf.Max(0.0001f, ground.transform.lossyScale.z));
            Material source = null;
            foreach (var look in GetComponentsInChildren<Renderer>(true))
            {
                foreach (var mat in look.sharedMaterials)
                {
                    if (mat != null && mat.name == groundMaterialName)
                    {
                        source = mat;
                        break;
                    }
                }
                if (source != null) break;
            }
            var shape = ground.GetComponent<Renderer>();
            shape.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            shape.receiveShadows = false;
            if (source != null)
            {
                groundMaterial = new Material(source) { name = "Junkyard Ground (copy)" };
                groundMaterial.mainTextureScale = Vector2.one * (groundBeyond / groundTileMetres);
            }
            else
            {
                groundMaterial = new Material(shape.sharedMaterial) { name = "Junkyard Ground (colour)" };
                groundMaterial.color = groundColour;
            }
            shape.sharedMaterial = groundMaterial;
        }

        // Out in the dark too long: the health drains, faster the longer they stay; back in the light it stops.
        private void DarkHurts()
        {
            var cam = origin.Camera;
            if (cam == null) return;
            if (health == null)
            {
                foreach (var fsm in origin.GetComponents<PlayMakerFSM>())
                {
                    if (fsm.FsmName == HealthFsm) health = fsm.FsmVariables.FindFsmFloat(HealthVariable);
                }
                if (health == null) return;
            }
            var lit = fireLight != null ? fireLight.transform.position : middle;
            var head = cam.transform.position;
            float x = head.x - lit.x, z = head.z - lit.z;
            bool inLight = x * x + z * z <= safeRadius * safeRadius;
            bool down = health.Value <= 0f || Game.Saving.Checkpoints.IsDying ||
                        (Game.Combat.PlayerRevive.Instance != null && Game.Combat.PlayerRevive.Instance.IsReviving);
            // Only while the cauldron is out and the gate isn't won yet (not before it pops out, not on the way out).
            var pot = CauldronDefence.Current;
            bool playing = pot != null && !pot.HasWon;
            if (inLight || down || !playing)
            {
                darkFor = 0f;
                return;
            }
            darkFor += Time.deltaTime;
            if (darkFor < graceSeconds || drain <= 0f)
            {
                nextDrain = Time.time + tickSeconds.x;
                return;
            }
            if (Time.time < nextDrain) return;
            float ramp = Mathf.Clamp01((darkFor - graceSeconds) / rampSeconds);
            nextDrain = Time.time + Mathf.Lerp(tickSeconds.x, Mathf.Max(0.1f, tickSeconds.y), ramp);
            float amount = drain * Game.Leveling.PlayerLevel.DamageShare * Game.Leveling.PlayerBuffs.DamageTakenScale;
            amount = Mathf.Max(1f, Mathf.Round(amount));
            float now = health.Value;
            float after = Mathf.Max(lowestHealth, now - amount);
            if (after >= now) return;
            DarkTaken += now - after;
            Game.Saving.PlayerBoosts.SetHealth(after);
        }
    }
}
