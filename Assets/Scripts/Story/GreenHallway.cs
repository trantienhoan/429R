using System.Collections.Generic;
using Game.Locomotion;
using UnityEngine;

namespace Game.Story
{
    /// <summary>
    /// The green path's hallway out of the room (user 2026-11-27: "the path I want should be more like a dark hallway,
    /// with green light on 2 sides of the path, lead the Player outside of the room's floor to somewhere out the fall
    /// edge, create a walk path for Player can safe walk on it without falling to the fall edge"). A dark floor that
    /// reaches out from the room's doorway over the drop, lit by green light down both sides: a glowing line along each
    /// edge, green dots on the floor along both edges like a runway's lights (user 2026-11-27: "remove the pole, leave
    /// only the green dot on the ground, like the one that lit the way for plane") with their glow, a few green lamps
    /// over the floor and embers. With Fairy Dust (user 2026-11-29: "Green path: option 2, fairy dust stream ... Make it more
    /// fantasy feeling") none of those lines, dots, arrows or lamps: a stream of glittering dust flows down its middle to
    /// the portal over a soft river of light, glitter marks its edges, fireflies drift over it and beside it (some carry
    /// a little light), and wisps shoot along it to the portal. Its floor is solid and a
    /// teleport area, and no Fall Edge counts over it (Fall Edge's safe walks), so the player walks out safely; stepping
    /// off its sides still falls. The teleport zone is at its far end (the Green Path's zone).
    /// Made by <see cref="GreenPathRun"/>; its parts by Tools > 429 Game > Story > Set Up Green Path
    /// (Prefabs/Story/Green_Hallway).
    /// </summary>
    public partial class GreenHallway : MonoBehaviour
    {
        [Header("Parts (made by Set Up Green Path)")]
        [Tooltip("The floor: a box (solid, a teleport area), scaled to the hallway.")]
        [SerializeField] private Transform floor;
        [Tooltip("The light line along an edge (copied for the other).")]
        [SerializeField] private LineRenderer edge;
        [Tooltip("A green light dot on the floor (off; copied along both edges).")]
        [SerializeField] private GameObject post;
        [Tooltip("A green lamp over the floor (off; copied along it).")]
        [SerializeField] private Light lamp;
        [SerializeField] private ParticleSystem embers;
        [SerializeField] private ParticleSystem lampGlow;

        [Header("Size and light")]
        [Tooltip("The floor's width and thickness (metres).")]
        [SerializeField] private float width = 1.6f;
        [SerializeField] private float thickness = 0.12f;
        [Tooltip("Metres between the light dots along each edge, and how far past the floor's edge they sit (below 0: " +
                 "on the floor, in from its edge).")]
        [SerializeField] private float postSpacing = 1.5f;
        [SerializeField] private float postOut = -0.06f;
        [Tooltip("The dots' soft glow: this high over the floor (metres).")]
        [SerializeField] private float glowHeight = 0.05f;
        [Tooltip("The edge lines' width (metres).")]
        [SerializeField] private float edgeWidth = 0.1f;
        [Tooltip("How fast it reaches out from the doorway (metres a second).")]
        [SerializeField] private float formSpeed = 8f;
        [Tooltip("Metres between the lamps over the floor (four at most).")]
        [SerializeField] private float lampSpacing = 5f;
        [SerializeField] private float lampIntensity = 1.4f;
        [SerializeField] private float lampRange = 3.4f;
        [SerializeField] private float lampHeight = 1.3f;
        [SerializeField] private float embersPerMetre = 2.5f;
        [Tooltip("Seconds between each orb's soft glows.")]
        [SerializeField] private float glowEvery = 0.35f;

        [Header("Arrows and the forward blink (user 2026-11-27)")]
        [Tooltip("Green arrows down the middle of the floor, pointing out: metres between them, where the first is (metres " +
                 "from the doorway), and their size (width, depth, stroke; metres).")]
        [SerializeField] private float arrowSpacing = 1.2f;
        [SerializeField] private float arrowsFrom = 0.8f;
        [SerializeField] private Vector3 arrowSize = new Vector3(0.62f, 0.3f, 0.1f);
        [Tooltip("The arrows and the side dots blink forward to the end like a runway's lead-in lights: a bright wave runs " +
                 "out at this speed (metres a second), one every Chase Spacing metres, Chase Length metres long; between " +
                 "the waves they glow at Dim Share.")]
        [SerializeField] private float chaseSpeed = 7f;
        [SerializeField] private float chaseSpacing = 8f;
        [SerializeField] private float chaseLength = 2.4f;
        [Range(0f, 1f)]
        [SerializeField] private float dimShare = 0.3f;

        [Header("Fairy dust (user 2026-11-29: \"option 2, fairy dust stream ... more fantasy feeling\")")]
        [Tooltip("On: the fairy dust look (no lines, dots, arrows or lamps). Off: the green lines, runway dots and arrows.")]
        [SerializeField] private bool fairyDust = true;
        [Tooltip("Metres either side of the middle the dust stream spreads.")]
        [SerializeField] private float dustHalfWidth = 0.4f;
        [Tooltip("The wisps that shoot along it to the portal: metres a second, one every so many metres, how high they fly.")]
        [SerializeField] private float wispSpeed = 3.2f;
        [SerializeField] private float wispSpacing = 7f;
        [SerializeField] private float wispHeight = 1f;

        [Header("The carry (user 2026-11-27: on the arrows the player moves out by themself, the stick adds speed; 2026-12-01: faster and faster)")]
        [Tooltip("Metres a second the floor carries the player out when they step on the arrows (their own stick move " +
                 "adds to it). It stops at the portal.")]
        [SerializeField] private float carrySpeed = 1.1f;
        [Tooltip("The longer they stay on it, the faster it carries them (user 2026-12-01: \"move the player faster and " +
                 "faster the longer player stand on it\"): up to this many metres a second ...")]
        [Min(0f)]
        [SerializeField] private float carryMaxSpeed = 5f;
        [Tooltip("... after this many seconds on it, speeding up slowly at first, then quicker and quicker.")]
        [Min(0.1f)]
        [SerializeField] private float carryRampSeconds = 10f;
        [Tooltip("Off the arrows longer than this (seconds), it starts slow again.")]
        [Min(0f)]
        [SerializeField] private float carryResetSeconds = 1f;
        [Tooltip("Slowing down into the portal: at most this many metres a second for each metre still to go (2 = 5 m/s " +
                 "from 2.5 m out, 2 m/s from 1 m), never under Carry Speed.")]
        [Min(0.5f)]
        [SerializeField] private float carryBrake = 2f;
        [Tooltip("Metres a second it eases them back to the middle when they stand more than Centre Free metres off it.")]
        [SerializeField] private float centreSpeed = 0.3f;
        [SerializeField] private float centreFree = 0.3f;

        private readonly List<Renderer> arrows = new List<Renderer>();
        private readonly List<float> arrowAt = new List<float>();
        private readonly List<Renderer> dots = new List<Renderer>();
        private MaterialPropertyBlock block;
        private GameObject endCap;
        private Unity.XR.CoreUtils.XROrigin origin;
        private CharacterController body;
        private bool carrying;
        // Seconds on the arrows so far (the speed-up), and off them since.
        private float carriedFor;
        private float offFor;

        /// <summary>How fast the floor carries the player now (metres a second; 0 while it doesn't).</summary>
        public float CarryingSpeed { get; private set; }

        private readonly List<Transform> posts = new List<Transform>();
        private readonly List<float> postAt = new List<float>();
        private readonly List<Light> lamps = new List<Light>();
        private readonly List<float> lampAt = new List<float>();
        private LineRenderer[] edges = new LineRenderer[0];
        private BoxCollider floorBox;
        private Color colour = new Color(0.55f, 1f, 0.45f, 1f);
        private FairyDust dust;
        private FairyDust.Sample dustWay;
        private float length, formed, alpha, fadeSpeed = 2f, owedEmbers, nextGlow, leftAt = -1f;

        /// <summary>
        /// The portal's middle is this many metres short of the floor's far end, and the road (the edge lines, the light
        /// dots, the arrows) ends there, in the middle of its circle (user 2026-11-29: "the end road is in the center of
        /// the circle, not on the edge"); the floor goes on under the rest of the circle.
        /// </summary>
        public const float PortalBack = 1f;

        // Where the road ends: the portal's middle.
        private float RoadEnd => Mathf.Max(0.5f, length - PortalBack);
        private bool leaving, built;

        /// <summary>Its length (metres) once formed.</summary>
        public float Length => length;

        /// <summary>The way out (along the floor, from the doorway).</summary>
        public Vector3 Outward => transform.forward;

        /// <summary>Reached all the way out.</summary>
        public bool Formed => built && formed >= length - 0.01f;

        /// <summary>The floor's top, this many metres out along the middle.</summary>
        public Vector3 PointAt(float metres) => transform.TransformPoint(new Vector3(0f, 0f, metres));

        /// <summary>Whether a point (e.g. under the head) is over its floor as far as it has formed.</summary>
        public bool Holds(Vector3 point)
        {
            if (!built) return false;
            var local = transform.InverseTransformPoint(point);
            return Mathf.Abs(local.x) <= width * 0.5f && local.z >= -0.2f && local.z <= formed + 0.1f;
        }

        /// <summary>
        /// A hallway from Start (on the floor at the doorway) out along Outward for Length metres, in the path's colour.
        /// Null without the prefab.
        /// </summary>
        public static GreenHallway Make(GameObject prefab, Vector3 start, Vector3 outward, float length, Color colour)
        {
            if (prefab == null) return null;
            outward.y = 0f;
            if (outward.sqrMagnitude < 0.0001f) return null;
            var go = Instantiate(prefab, start, Quaternion.LookRotation(outward.normalized, Vector3.up));
            go.name = "Green_Hallway";
            var hall = go.GetComponent<GreenHallway>();
            if (hall == null)
            {
                Destroy(go);
                return null;
            }
            hall.colour = colour;
            hall.Build(length);
            return hall;
        }

        /// <summary>Fades it away over these seconds, then it goes (its floor stops being safe at once).</summary>
        public void Leave(float seconds)
        {
            leaving = true;
            fadeSpeed = 1f / Mathf.Max(0.02f, seconds);
            if (floorBox != null) FallEdge.RemoveSafeWalk(floorBox);
        }

        /// <summary>Out of sight at once, with its dust and its lamps (the player's view is out while they are moved).</summary>
        public void Vanish()
        {
            Leave(0f);
            alpha = 0f;
            GreenPath.Unseen(this);
        }

        private void Build(float metres)
        {
            length = Mathf.Max(1f, metres);
            if (floor != null)
            {
                floorBox = floor.GetComponent<BoxCollider>();
                if (floorBox != null) FallEdge.AddSafeWalk(floorBox);
                // With Fairy Dust the dust is the path (user 2026-12-23: "there is a black path, can we remove it"): the
                // dark slab isn't drawn, its box still carries the player.
                if (fairyDust && floor.TryGetComponent<Renderer>(out var slab)) slab.enabled = false;
                // An unseen wall across the far end (user 2026-11-28: the portal may wait for the next room, so nobody
                // walks off the end meanwhile), on the floor's layer so the body bumps into it.
                var cap = new GameObject("End Cap");
                cap.layer = floor.gameObject.layer;
                cap.transform.SetParent(transform, false);
                cap.transform.localPosition = new Vector3(0f, 1.25f, length + 0.05f);
                var wall = cap.AddComponent<BoxCollider>();
                wall.size = new Vector3(width + 0.4f, 2.5f, 0.1f);
                endCap = cap;
                cap.SetActive(false);
            }
            if (edge != null && fairyDust)
            {
                // The dust is the look: the line's material is its, the line itself goes.
                edge.positionCount = 0;
                edge.enabled = false;
            }
            else if (edge != null)
            {
                var other = Instantiate(edge, transform);
                other.name = edge.name + " (other side)";
                edges = new[] { edge, other };
                foreach (var e in edges)
                {
                    e.useWorldSpace = true;
                    e.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                    e.widthMultiplier = edgeWidth;
                    e.positionCount = 0;
                }
            }
            if (post != null && fairyDust) post.SetActive(false);
            else if (post != null)
            {
                post.SetActive(false);
                for (float d = 0.6f; d <= RoadEnd + 0.01f; d += postSpacing)
                {
                    foreach (float side in new[] { -1f, 1f })
                    {
                        var p = Instantiate(post, transform);
                        p.name = post.name + " " + d.ToString("0.0") + (side < 0f ? " L" : " R");
                        p.transform.localPosition = new Vector3(side * (width * 0.5f + postOut), 0f, d);
                        p.transform.localRotation = Quaternion.identity;
                        p.SetActive(false);
                        posts.Add(p.transform);
                        postAt.Add(d);
                        dots.Add(p.GetComponentInChildren<Renderer>(true));
                    }
                }
                MakeArrows(post.GetComponentInChildren<Renderer>(true));
            }
            if (lamp != null && fairyDust) lamp.gameObject.SetActive(false);
            else if (lamp != null)
            {
                lamp.gameObject.SetActive(false);
                int count = Mathf.Clamp(Mathf.RoundToInt(length / Mathf.Max(1f, lampSpacing)), 1, 4);
                for (int i = 0; i < count; i++)
                {
                    float d = length * (i + 0.5f) / count;
                    var l = Instantiate(lamp, transform);
                    l.name = lamp.name + " " + (i + 1);
                    l.transform.localPosition = new Vector3(0f, lampHeight, d);
                    l.color = colour;
                    l.range = lampRange;
                    l.intensity = 0f;
                    l.gameObject.SetActive(true);
                    lamps.Add(l);
                    lampAt.Add(d);
                }
            }
            built = true;
            Shape();
        }

        private void Update()
        {
            if (!built) return;
            float dt = Time.deltaTime;
            alpha = Mathf.MoveTowards(alpha, leaving ? 0f : 1f, dt * fadeSpeed);
            if (!leaving && formed < length)
            {
                formed = Mathf.Min(length, formed + dt * formSpeed);
                Shape();
            }
            for (int i = 0; i < posts.Count; i++)
            {
                bool on = !leaving && postAt[i] <= formed;
                if (posts[i].gameObject.activeSelf != on) posts[i].gameObject.SetActive(on);
            }
            for (int i = 0; i < arrows.Count; i++)
            {
                bool on = !leaving && arrowAt[i] <= formed;
                if (arrows[i].gameObject.activeSelf != on) arrows[i].gameObject.SetActive(on);
                if (on) Tint(arrows[i], arrowAt[i]);
            }
            for (int i = 0; i < dots.Count; i++)
                if (dots[i] != null && posts[i].gameObject.activeSelf) Tint(dots[i], postAt[i]);
            if (endCap != null && endCap.activeSelf != (Formed && !leaving)) endCap.SetActive(Formed && !leaving);
            Carry(dt);
            for (int i = 0; i < lamps.Count; i++)
                lamps[i].intensity = lampAt[i] <= formed ? lampIntensity * alpha : 0f;
            foreach (var e in edges)
            {
                var c = colour;
                c.a = alpha;
                e.startColor = c;
                e.endColor = c;
            }
            if (!leaving) Emit(dt);
            if (fairyDust && !leaving) UpdateDust();
            if (leaving && alpha <= 0f)
            {
                if (leftAt < 0f)
                {
                    leftAt = Time.time;
                    if (floor != null) floor.gameObject.SetActive(false);
                    foreach (var e in edges) e.positionCount = 0;
                }
                if (Time.time - leftAt > 2f) Destroy(gameObject);
            }
        }

        // The floor and the edge lines as far as it has formed.
        private void Shape()
        {
            float z = Mathf.Max(0.01f, formed);
            if (floor != null)
            {
                floor.localPosition = new Vector3(0f, -thickness * 0.5f, z * 0.5f);
                floor.localRotation = Quaternion.identity;
                floor.localScale = new Vector3(width, thickness, z);
            }
            for (int i = 0; i < edges.Length; i++)
            {
                float side = i == 0 ? -1f : 1f;
                float x = side * (width * 0.5f - 0.06f);
                if (formed < 0.15f)
                {
                    edges[i].positionCount = 0;
                    continue;
                }
                edges[i].positionCount = 2;
                edges[i].SetPosition(0, transform.TransformPoint(new Vector3(x, 0.02f, 0.05f)));
                edges[i].SetPosition(1, transform.TransformPoint(new Vector3(x, 0.02f, Mathf.Min(formed, RoadEnd))));
            }
        }

        private void Emit(float dt)
        {
            if (formed <= 0.2f) return;
            var p = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            if (embers != null)
            {
                owedEmbers += embersPerMetre * formed * dt;
                for (; owedEmbers >= 1f; owedEmbers -= 1f)
                {
                    float side = Random.value < 0.5f ? -1f : 1f;
                    p.position = transform.TransformPoint(new Vector3(side * (width * 0.5f + Random.Range(-0.05f, 0.12f)), 0.05f, Random.Range(0f, formed)));
                    embers.Emit(p, 1);
                }
            }
            if (lampGlow != null && Time.time >= nextGlow)
            {
                nextGlow = Time.time + glowEvery;
                foreach (var t in posts)
                {
                    if (!t.gameObject.activeSelf) continue;
                    p.position = t.TransformPoint(new Vector3(0f, glowHeight, 0f));
                    lampGlow.Emit(p, 1);
                }
            }
        }

        // The fairy dust: the stream down the middle as far as it has formed (to the portal's middle), glitter along both
        // edges, and the wisps shooting out to the portal, weaving a little as they fly.
        private void UpdateDust()
        {
            if (dust == null)
            {
                dust = FairyDust.Make(transform, edge != null ? edge.sharedMaterial : null, colour);
                dustWay = DustWay;
            }
            float dt = Time.deltaTime;
            float upTo = Mathf.Min(formed, RoadEnd);
            dust.Stream(dustWay, 0f, upTo, dustHalfWidth, alpha, dt);
            dust.Banks(dustWay, 0f, Mathf.Min(formed, length), width * 0.5f - 0.04f, alpha, dt);
            float spacing = Mathf.Max(2f, wispSpacing);
            for (float head = Mathf.Repeat(Time.time * wispSpeed, spacing); head <= upTo; head += spacing)
            {
                float weave = Mathf.Sin(head * 1.3f + Time.time * 1.7f);
                var at = transform.TransformPoint(new Vector3(0.3f * weave, wispHeight + 0.15f * Mathf.Sin(Time.time * 3f + head), head));
                dust.Wisp(at, transform.forward, alpha, dt);
            }
        }

        private void DustWay(float metres, out Vector3 point, out Vector3 along)
        {
            point = transform.TransformPoint(new Vector3(0f, 0f, metres));
            along = transform.forward;
        }

        // Green arrows down the middle, pointing out (a flat chevron in the dots' green; no collider).
        private void MakeArrows(Renderer look)
        {
            if (look == null) return;
            var mesh = ChevronMesh(arrowSize.x, arrowSize.y, arrowSize.z);
            for (float d = arrowsFrom; d <= RoadEnd - 0.6f; d += Mathf.Max(0.3f, arrowSpacing))
            {
                var go = new GameObject("Arrow " + d.ToString("0.0"));
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0f, 0.012f, d);
                go.transform.localRotation = Quaternion.identity;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = look.sharedMaterial;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                go.SetActive(false);
                arrows.Add(r);
                arrowAt.Add(d);
            }
        }

        // A flat ">" pointing along +Z, lying on the floor (facing up): two strokes meeting at the tip.
        private static Mesh ChevronMesh(float wide, float deep, float stroke)
        {
            float w = wide * 0.5f, h = deep * 0.5f;
            var v = new[]
            {
                new Vector3(-w, 0f, -h), new Vector3(0f, 0f, h), new Vector3(0f, 0f, h - stroke * 1.6f), new Vector3(-w, 0f, -h - stroke * 1.6f),
                new Vector3(w, 0f, -h), new Vector3(0f, 0f, h), new Vector3(0f, 0f, h - stroke * 1.6f), new Vector3(w, 0f, -h - stroke * 1.6f),
            };
            var t = new List<int>();
            foreach (int o in new[] { 0, 4 })
            {
                Up(t, v, o, o + 1, o + 2);
                Up(t, v, o, o + 2, o + 3);
            }
            var mesh = new Mesh { name = "Green Hallway Arrow" };
            mesh.vertices = v;
            mesh.triangles = t.ToArray();
            mesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            mesh.RecalculateBounds();
            return mesh;
        }

        // A triangle facing up whichever way its corners go round.
        private static void Up(List<int> t, Vector3[] v, int a, int b, int c)
        {
            if (Vector3.Cross(v[b] - v[a], v[c] - v[a]).y >= 0f) t.AddRange(new[] { a, b, c });
            else t.AddRange(new[] { a, c, b });
        }

        // The forward blink: how lit a light this far out is now (1 = the wave's front, Dim Share between the waves).
        private float Chase(float metres)
        {
            float behind = Mathf.Repeat(Time.time * chaseSpeed - metres, Mathf.Max(0.5f, chaseSpacing));
            float wave = behind < chaseLength ? 1f - behind / Mathf.Max(0.05f, chaseLength) : 0f;
            return Mathf.Lerp(dimShare, 1f, wave * wave) * alpha;
        }

        private void Tint(Renderer r, float metres)
        {
            if (block == null) block = new MaterialPropertyBlock();
            float k = Chase(metres);
            var bright = Color.Lerp(colour, Color.white, 0.35f);
            var c = Color.Lerp(Color.black, Color.Lerp(colour, bright, k), k);
            c.a = 1f;
            block.SetColor("_BaseColor", c);
            r.SetPropertyBlock(block);
        }

        // On the arrows the floor carries the player out to the portal, slowly at first, then faster and faster the longer
        // they stay on it; it slows them into the portal. Their own stick move adds to it.
        private void Carry(float dt)
        {
            // (Its own switch: Cloud Fishing Settings, Smooth Ride. Off: the carry below, as it was.)
            if (CloudFishingSettings.Instance.SmoothRide)
            {
                Ride(dt, CloudFishingSettings.Instance);
                return;
            }
            bool want = false;
            CarryingSpeed = 0f;
            if (!leaving && Formed && dt > 0f && carrySpeed > 0f && (GreenPathRun.Current == null || !GreenPathRun.Current.Teleporting))
            {
                if (origin == null)
                {
                    origin = FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>();
                    body = origin != null ? origin.GetComponent<CharacterController>() : null;
                }
                if (origin != null && origin.Camera != null)
                {
                    var head = transform.InverseTransformPoint(origin.Camera.transform.position);
                    var feet = transform.InverseTransformPoint(origin.transform.position);
                    // The portal's middle (Portal Back from the far end, where the road ends): carried into it, and held
                    // there (pulled back if they go past) until it sends them on (user 2026-11-28: "move player to center of
                    // that circle").
                    float end = RoadEnd;
                    float toEnd = end - head.z;
                    want = Mathf.Abs(head.x) <= width * 0.5f && head.z >= arrowsFrom - 0.4f && head.z <= length
                           && Mathf.Abs(toEnd) > 0.03f
                           && feet.y > -0.3f && feet.y < 1.2f; // (the rig stands ~0.45 m over the floor: its body sits under it)
                    if (want)
                    {
                        offFor = 0f;
                        carriedFor += dt;
                        // Faster and faster: an ease-in from Carry Speed up to Carry Max Speed over Carry Ramp Seconds ...
                        float k = Mathf.Clamp01(carriedFor / carryRampSeconds);
                        float speed = Mathf.Lerp(carrySpeed, Mathf.Max(carrySpeed, carryMaxSpeed), k * k);
                        // ... and slowing down into the portal, never under Carry Speed.
                        speed = Mathf.Min(speed, Mathf.Max(carrySpeed, Mathf.Abs(toEnd) * carryBrake));
                        CarryingSpeed = speed;
                        var step = transform.forward * Mathf.Clamp(toEnd, -speed * dt, speed * dt);
                        // Near the portal, right into its middle; on the way, only back off the edges.
                        float free = Mathf.Abs(toEnd) < 1.5f ? 0.03f : centreFree;
                        if (Mathf.Abs(head.x) > free)
                            step -= transform.right * (Mathf.Sign(head.x) * Mathf.Min(centreSpeed * dt, Mathf.Abs(head.x) - free));
                        if (body != null && body.enabled) body.Move(step);
                        else origin.transform.position += step;
                    }
                }
            }
            // Off it (stepped aside, or waiting at the portal) for a while: it starts slow again.
            if (!want && dt > 0f)
            {
                offFor += dt;
                if (offFor > carryResetSeconds) carriedFor = 0f;
            }
            if (want == carrying) return;
            carrying = want;
            if (carrying) ScriptedMoveVignette.Begin(this);
            else ScriptedMoveVignette.End(this);
        }

        private void OnDestroy()
        {
            if (floorBox != null) FallEdge.RemoveSafeWalk(floorBox);
            if (carrying) ScriptedMoveVignette.End(this);
        }
    }
}
