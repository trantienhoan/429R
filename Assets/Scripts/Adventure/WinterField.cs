using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Game.Adventure
{
    /// <summary>One thing of the slime field that breaks: a look, a box to hit, one or two hits.</summary>
    public class RangePiece
    {
        public string name;
        public Transform root;
        public BoxCollider box;
        public WinterRangeSettings.Stuff stuff;
        public int hits, left;
        // Cover (a pile, the wall, the arch) or a thing in a corner.
        public bool cover;
        public Vector3 rest;
        public Quaternion turn;
        // What stands on it goes with it.
        public readonly List<RangePiece> above = new();
        public float shake, breakAt = -1f, dropAt = -1f;
        public Vector3 from;
        // A tree falls over first, away from who hit it.
        public bool topples;
        public float toppleAt = -1f;
        public Vector3 toppleAxis;

        public bool Stands => left > 0;
        public Vector3 Middle => box.bounds.center;
    }

    /// <summary>
    /// Gate 1's slime field (docs/429-Gate1-Winter-Range.md): snow, two piles of boxes on the left, a low wall on the right, an
    /// arch with a bell, and trees, a sled and crates in the far corners. Everything on it breaks in one or two hits and stays
    /// broken for the round. Its parts are looks with simple boxes under three still bodies; what flies off is a few particle
    /// systems with small meshes, its sounds a few voices used again: nothing is made or destroyed when something breaks.
    /// It changes the fog and the ambient light while it's there and puts them back.
    /// </summary>
    public class WinterField : MonoBehaviour
    {
        /// <summary>Its pieces, every one (for the checks).</summary>
        public readonly List<RangePiece> pieces = new();
        /// <summary>Everything that can be hit for points: the rings, the slimes, the bell on the giant's hat.</summary>
        public readonly List<RangeMark> marks = new();

        public WinterRangeSettings Set { get; private set; }
        public WinterRangeSettings.Dress Dress { get; private set; }
        public Transform Head { get; private set; }
        /// <summary>For the checks: pieces broken, piles that dropped in.</summary>
        public int Broken { get; private set; }
        public int FreshPiles { get; private set; }
        /// <summary>A bell rang (where).</summary>
        public Transform Bell { get; private set; }

        private const int Voices = 12;
        private readonly AudioSource[] voices = new AudioSource[Voices];
        private int nextVoice, puffs;
        private float puffsFrom = -1f;
        private readonly Dictionary<WinterRangeSettings.Stuff, ParticleSystem> debris = new();
        private readonly List<RangePiece> busy = new();
        private readonly RaycastHit[] found = new RaycastHit[16];
        private readonly Dictionary<Collider, RangePiece> byBox = new();
        private Transform ball;
        private Vector3 ballFrom, ballTo;
        private float ballAt = -1f, bellSpin, bellTurn;
        private const float BallSeconds = 0.9f;
        private bool lookSet, fogWas;
        private float fogStartWas, fogEndWas;
        private Color fogColourWas, ambientWas;
        private UnityEngine.Rendering.AmbientMode modeWas;

        private bool open;
        private Vector3 ArchAt => open ? new Vector3(0f, 0f, 8.3f) : new Vector3(1.35f, 0f, 6.4f);

        // ------------------------------------------------------------------------------------------------ building it

        /// <summary>Open: nothing stands between the player and the middle, and the arch is further back (five in a row).</summary>
        public static WinterField Make(Transform place, WinterRangeSettings set, Transform head, bool open = false)
        {
            var go = new GameObject("Slime Field");
            go.transform.SetParent(place, false);
            var field = go.AddComponent<WinterField>();
            field.Set = set;
            field.Dress = set.Now;
            field.Head = head;
            field.open = open;
            // (Ready before the view comes back: made at the first break, the puffs cost a 25 ms frame.)
            EffectPool.Warm(set.puff, 5);
            EffectPool.Warm(set.popEffect, 3);
            field.Build();
            field.Light_(true);
            return field;
        }

        private void Build()
        {
            for (int i = 0; i < Voices; i++)
            {
                var v = new GameObject("Voice").AddComponent<AudioSource>();
                v.transform.SetParent(transform, false);
                v.playOnAwake = false;
                v.spatialBlend = 1f;
                v.rolloffMode = AudioRolloffMode.Linear;
                v.minDistance = 3f;
                v.maxDistance = 35f;
                voices[i] = v;
            }
            foreach (var c in Set.chunks) if (c != null && c.material != null && c.meshes.Length > 0 && !debris.ContainsKey(c.stuff)) debris[c.stuff] = Shards(c);

            if (!open) Cover();
            // The arch: two sections a side, the beam across them, the bell in the middle.
            var arch = Body("Arch");
            var bell = Piece(arch, "Bell", Dress.bell, ArchAt + Vector3.up * 1.5f, new Vector3(0.36f, 0.36f, 0.36f), 0f, WinterRangeSettings.Stuff.Gold, 3, false);
            if (Dress.archOfPosts)
            {
                // Two tall canes, hook to hook, the bell between the hooks. (Only their stems stop anything.)
                foreach (float side in new[] { -1f, 1f })
                {
                    var cane = Piece(arch, "Arch Side", Dress.post, ArchAt + Vector3.right * (0.53f * side), new Vector3(1.02f, 2.5f, 0.42f), side < 0f ? 0f : 180f, Dress.postStuff, 1, true);
                    cane.box.size = new Vector3(0.24f, 2.4f, 0.24f);
                    cane.box.center = new Vector3(-0.27f, 1.2f, 0f);
                    cane.above.Add(bell);
                }
            }
            else
            {
                var beam = Piece(arch, "Beam", Dress.beam, ArchAt + Vector3.up * 1.86f, new Vector3(1.9f, 0.24f, 0.26f), 0f, Dress.blockStuff, 1, true);
                beam.above.Add(bell);
                foreach (float side in new[] { -0.8f, 0.8f })
                {
                    var low = Piece(arch, "Arch Foot", Dress.block, ArchAt + Vector3.right * side, new Vector3(0.36f, 0.93f, 0.36f), 0f, Dress.blockStuff, 1, true);
                    var high = Piece(arch, "Arch Side", Dress.block, ArchAt + new Vector3(side, 0.93f, 0f), new Vector3(0.32f, 0.93f, 0.32f), 8f, Dress.blockStuff, 1, true);
                    low.above.Add(high);
                    high.above.Add(beam);
                }
            }
            // The bell swings from its top.
            Bell = new GameObject("Swing").transform;
            Bell.SetParent(bell.root, false);
            Bell.localPosition = Vector3.up * 0.36f;
            for (int i = bell.root.childCount - 1; i >= 0; i--) if (bell.root.GetChild(i) != Bell) bell.root.GetChild(i).SetParent(Bell, true);
            // The far corners: short trees, a sled, crates. A big slime goes from one to the other behind them.
            var corners = Body("Corners");
            Tree(corners, new Vector3(-3.7f, 0f, 7.3f), 1.75f, 0);
            Tree(corners, new Vector3(-2.7f, 0f, 8.6f), 1.5f, 1);
            Tree(corners, new Vector3(3.9f, 0f, 7.9f), 1.7f, 1);
            var crate = Piece(corners, "Crate", Dress.crate, new Vector3(-2.55f, 0f, 7.1f), Vector3.one * 0.62f, 12f, WinterRangeSettings.Stuff.Wood, 2, false);
            crate.above.Add(Piece(corners, "Crate", Dress.crate, new Vector3(-2.5f, 0.62f, 7.12f), Vector3.one * 0.54f, -9f, WinterRangeSettings.Stuff.Wood, 1, false));
            Piece(corners, "Sled", Dress.sled, new Vector3(2.75f, 0f, 7.2f), new Vector3(1.0f, 0.62f, 0.62f), 200f, Dress.sledStuff, 2, false);
            Far();
            ball = new GameObject("Ball").transform;
            ball.SetParent(transform, false);
            if (Dress.ball != null)
            {
                var look = ModelLook.Make(Dress.ball, ball, 0.26f);
                if (look != null) look.Turn = 0f;
            }
            ball.gameObject.SetActive(false);
            if (Set.sky != null) Instantiate(Set.sky, transform);
            Physics.SyncTransforms();
        }

        private void Cover()
        {
            // The two piles, one behind the other with a gap between them a slime can cut through.
            var piles = Body("Boxes");
            Pile(piles, new Vector3(-2.65f, 0f, 3.4f), 3, 2);
            Pile(piles, new Vector3(-1.75f, 0f, 4.95f), 2, 1);
            // The low wall: four sections, each of two blocks, a post at each end.
            var wall = Body("Wall");
            for (int i = 0; i < 4; i++)
            {
                float x = 1.72f + i * 0.5f;
                var low = Piece(wall, "Block", Dress.block, new Vector3(x, 0f, 4f), new Vector3(0.48f, 0.36f, 0.42f), 4f * (i % 2 * 2 - 1), Dress.blockStuff, 1, true);
                var high = Piece(wall, "Block", Dress.block, new Vector3(x + 0.02f, 0.36f, 4f), new Vector3(0.44f, 0.32f, 0.38f), -6f * (i % 2 * 2 - 1), Dress.blockStuff, 1, true);
                low.above.Add(high);
            }
            Piece(wall, "Post", Dress.post, new Vector3(1.32f, 0f, 3.95f), new Vector3(0.2f, 1.15f, 0.2f), 200f, Dress.postStuff, 1, true);
            Piece(wall, "Post", Dress.post, new Vector3(3.62f, 0f, 3.95f), new Vector3(0.2f, 1.15f, 0.2f), 160f, Dress.postStuff, 1, true);
        }

        // One still body for all the boxes under it.
        private Transform Body(string name)
        {
            var body = new GameObject(name);
            body.transform.SetParent(transform, false);
            return body.transform;
        }

        private void Pile(Transform body, Vector3 at, int wide, int second)
        {
            float s = Dress.boxSize;
            var row = new List<RangePiece>();
            for (int i = 0; i < wide; i++)
                row.Add(Piece(body, "Box", Any(Dress.boxes, i + wide), at + new Vector3((i - (wide - 1) * 0.5f) * s * 1.04f, 0f, i % 2 * 0.06f), Vector3.one * s, i * 23f % 11f - 5f, Dress.boxStuff, 1, true));
            for (int i = 0; i < second; i++)
            {
                float x = (i - (second - 1) * 0.5f) * s * 1.04f;
                var top = Piece(body, "Box", Any(Dress.boxes, i + wide * 2 + 1), at + new Vector3(x, s, 0.02f), Vector3.one * (s * 0.9f), 14f - i * 25f, Dress.boxStuff, 1, true);
                foreach (var b in row) if (Mathf.Abs(b.rest.x - top.rest.x) < s * 0.9f) b.above.Add(top);
            }
        }

        private void Tree(Transform body, Vector3 at, float high, int which)
        {
            var tree = Piece(body, "Tree", Any(Dress.trees, which), at, new Vector3(high * 0.42f, high, high * 0.42f), which * 70f, Dress.treeStuff, 2, false);
            tree.topples = true;
        }

        // Its look is as big as its box asks (its longest side), standing on its foot. No look: a plain box.
        private RangePiece Piece(Transform body, string name, GameObject prefab, Vector3 at, Vector3 size, float turn, WinterRangeSettings.Stuff stuff, int hits, bool cover)
        {
            var go = new GameObject(name);
            go.transform.SetParent(body, false);
            go.transform.localPosition = at;
            go.transform.localRotation = Quaternion.Euler(0f, turn, 0f);
            var p = new RangePiece { name = name, root = go.transform, stuff = stuff, hits = hits, left = hits, cover = cover };
            p.rest = go.transform.localPosition;
            p.turn = go.transform.localRotation;
            p.box = go.AddComponent<BoxCollider>();
            p.box.size = size;
            p.box.center = Vector3.up * (size.y * 0.5f);
            var look = prefab != null ? ModelLook.Make(prefab, go.transform, Mathf.Max(size.x, size.y, size.z), true) : null;
            if (look != null)
            {
                look.enabled = false;
                Fit(look, size);
            }
            else
            {
                var plain = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(plain.GetComponent<Collider>());
                plain.transform.SetParent(go.transform, false);
                plain.transform.localScale = size;
                plain.transform.localPosition = Vector3.up * (size.y * 0.5f);
            }
            byBox[p.box] = p;
            pieces.Add(p);
            return p;
        }

        // A block or a beam fills its box: stretched each way. (Things with a shape of their own keep it.)
        private static void Fit(ModelLook look, Vector3 size)
        {
            Bounds box = default;
            bool any = false;
            var root = look.transform.parent;
            foreach (var f in look.GetComponentsInChildren<MeshFilter>())
            {
                var m = root.worldToLocalMatrix * f.transform.localToWorldMatrix;
                var b = f.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var c = m.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
                    if (!any) box = new Bounds(c, Vector3.zero);
                    else box.Encapsulate(c);
                    any = true;
                }
            }
            if (!any || box.size.x < 0.001f || box.size.y < 0.001f || box.size.z < 0.001f) return;
            var by = new Vector3(size.x / box.size.x, size.y / box.size.y, size.z / box.size.z);
            // (Never pulled more than this out of its own shape.)
            float least = Mathf.Min(by.x, by.y, by.z);
            by = Vector3.Min(by, Vector3.one * (least * 1.9f));
            look.transform.localScale = Vector3.Scale(look.transform.localScale, by);
        }

        // The dark wood round the field: far trees that never break, in one shared look.
        private void Far()
        {
            var around = Body("Far Trees");
            if (Dress.hills != null)
            {
                var hills = Instantiate(Dress.hills, around);
                foreach (var c in hills.GetComponentsInChildren<Collider>()) Destroy(c);
            }
            if (Dress.farTree == null) return;
            for (int i = 0; i < 22; i++)
            {
                float a = (i + 0.5f) / 22f * 360f;
                float far = 13.5f + i * 37 % 5 * 0.8f, high = 3.2f + i * 53 % 7 * 0.28f;
                var look = ModelLook.Make(Dress.farTree, around, high, true);
                if (look == null) return;
                look.enabled = false;
                look.transform.localPosition = Quaternion.Euler(0f, a, 0f) * Vector3.forward * far;
                look.transform.localRotation = Quaternion.Euler(0f, i * 97 % 360, 0f);
            }
        }

        private static GameObject Any(GameObject[] of, int i) => of != null && of.Length > 0 ? of[i % of.Length] : null;

        // ------------------------------------------------------------------------------------------------ what flies off

        private ParticleSystem Shards(WinterRangeSettings.Chunks of)
        {
            var go = new GameObject(of.stuff + " Chunks");
            go.transform.SetParent(transform, false);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 96;
            main.startSpeed = 0f;
            main.startLifetime = 1.4f;
            main.gravityModifier = 1f;
            main.startRotation3D = true;
            var emission = system.emission;
            emission.enabled = false;
            var shape = system.shape;
            shape.enabled = false;
            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.72f, 1f), new Keyframe(1f, 0f)));
            var spin = system.rotationOverLifetime;
            spin.enabled = true;
            spin.separateAxes = true;
            spin.x = spin.y = spin.z = new ParticleSystem.MinMaxCurve(-5f, 5f);
            var ground = system.collision;
            ground.enabled = true;
            ground.type = ParticleSystemCollisionType.Planes;
            ground.SetPlane(0, transform);
            ground.bounce = 0.25f;
            ground.dampen = 0.45f;
            ground.lifetimeLoss = 0f;
            ground.radiusScale = 0.4f;
            var look = system.GetComponent<ParticleSystemRenderer>();
            look.renderMode = ParticleSystemRenderMode.Mesh;
            look.SetMeshes(of.meshes);
            look.sharedMaterial = of.material;
            look.alignment = ParticleSystemRenderSpace.World;
            look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            look.receiveShadows = false;
            return system;
        }

        private void Burst(WinterRangeSettings.Stuff stuff, Bounds box, Vector3 way, float share = 1f)
        {
            var of = Set.Of(stuff);
            if (of == null || !debris.TryGetValue(stuff, out var system)) return;
            int count = Mathf.Max(1, Mathf.RoundToInt(of.count * share));
            var emit = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (int i = 0; i < count; i++)
            {
                var off = new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), Random.Range(-1f, 1f));
                emit.position = box.center + Vector3.Scale(off, box.extents * 0.8f);
                emit.velocity = Vector3.Scale(off, new Vector3(1.6f, 1f, 1.6f)) + Vector3.up * Random.Range(1f, 2.6f) + way * 0.35f;
                emit.startSize = Random.Range(of.size.x, of.size.y);
                emit.rotation3D = new Vector3(Random.Range(0f, 360f), Random.Range(0f, 360f), Random.Range(0f, 360f));
                emit.startLifetime = Random.Range(1f, 1.6f);
                system.Emit(emit, 1);
            }
        }

        /// <summary>A few splinters fly off here (a hammer that's spent).</summary>
        public void Splinter(WinterRangeSettings.Stuff stuff, Vector3 at, Vector3 way, float share) => Burst(stuff, new Bounds(at, Vector3.one * 0.18f), way, share);

        /// <summary>Something that isn't a piece of the field goes to pieces like one (a slime's present).</summary>
        public void Crumble(WinterRangeSettings.Stuff stuff, Bounds box)
        {
            Burst(stuff, box, Vector3.zero, 0.7f);
            Puff(box.center, 0.6f);
            var of = Set.Of(stuff);
            if (of != null) Sound(One(of.sounds), box.center, of.volume * 0.8f, Random.Range(0.94f, 1.08f));
        }

        public void Sound(AudioClip clip, Vector3 at, float volume = 0.8f, float pitch = 1f, float after = 0f)
        {
            if (clip == null || volume <= 0f) return;
            var v = voices[nextVoice];
            nextVoice = (nextVoice + 1) % Voices;
            v.Stop();
            v.transform.position = at;
            v.clip = clip;
            v.volume = volume;
            v.pitch = pitch;
            if (after > 0f) v.PlayDelayed(after);
            else v.Play();
        }

        public static AudioClip One(AudioClip[] of) => of != null && of.Length > 0 ? of[Random.Range(0, of.Length)] : null;

        public void Puff(Vector3 at, float size = 1f)
        {
            if (Set.puff != null) EffectPool.Play(Set.puff, at, Set.puffSize * size);
        }

        // ------------------------------------------------------------------------------------------------ hitting it

        public RangePiece PieceOf(Collider c) => c != null && byBox.TryGetValue(c, out var p) ? p : null;

        /// <summary>The nearest standing piece to a spot (an arrow tells only where it hit), within a hand's breadth.</summary>
        public RangePiece Nearest(Vector3 at, float within = 0.35f)
        {
            RangePiece best = null;
            float least = within * within;
            foreach (var p in pieces)
            {
                if (!p.Stands || !p.box.enabled) continue;
                float d = (p.box.ClosestPoint(at) - at).sqrMagnitude;
                if (d >= least) continue;
                least = d;
                best = p;
            }
            return best;
        }

        /// <summary>The first standing piece on a ball's way, or null. Along: how far (metres).</summary>
        public RangePiece OnTheWay(Vector3 from, Vector3 way, float far, float radius, out float along)
        {
            along = far;
            RangePiece best = null;
            int n = Physics.SphereCastNonAlloc(from, radius, way, found, far, 1 << gameObject.layer, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                if (found[i].distance > along) continue;
                var p = PieceOf(found[i].collider);
                if (p == null || !p.Stands) continue;
                along = found[i].distance;
                best = p;
            }
            return best;
        }

        /// <summary>A standing piece between two spots (for who can be seen).</summary>
        public bool Between(Vector3 a, Vector3 b)
        {
            var way = b - a;
            float far = way.magnitude;
            if (far < 0.01f) return false;
            int n = Physics.RaycastNonAlloc(a, way / far, found, far, 1 << gameObject.layer, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var p = PieceOf(found[i].collider);
                if (p != null && p.Stands) return true;
            }
            return false;
        }

        /// <summary>A hit on a piece: it rattles, or breaks (with what stands on it). Whether it broke.</summary>
        public bool Hit(RangePiece p, Vector3 at, Vector3 way)
        {
            if (p == null || !p.Stands) return false;
            p.left--;
            if ((at - Bell.position).sqrMagnitude < 1.2f) Ring(4f);
            if (p.left > 0)
            {
                p.shake = 1f;
                Stir(p);
                Burst(p.stuff, new Bounds(at, Vector3.one * 0.15f), way, 0.3f);
                Sound(One(Set.knockSounds), at, 0.6f, Random.Range(0.95f, 1.1f));
                return false;
            }
            Go(p, way);
            return true;
        }

        // Broken: its box is gone at once; a tree falls over first, all else bursts now. What stood on it follows.
        private void Go(RangePiece p, Vector3 way)
        {
            p.left = 0;
            p.box.enabled = false;
            Broken++;
            if (p.topples && p.toppleAt < 0f)
            {
                var flat = Head != null ? Vector3.ProjectOnPlane(p.root.position - Head.position, Vector3.up) : way;
                p.toppleAxis = Vector3.Cross(Vector3.up, flat.sqrMagnitude > 0.01f ? flat.normalized : Vector3.forward);
                p.toppleAt = Time.time;
                Stir(p);
                Sound(Set.Of(p.stuff) != null ? One(Set.Of(p.stuff).sounds) : null, p.root.position, 0.6f);
            }
            else Shatter(p, way);
            for (int i = 0; i < p.above.Count; i++)
            {
                var a = p.above[i];
                if (!a.Stands || a.breakAt >= 0f) continue;
                a.breakAt = Time.time + 0.09f * (i + 1);
                Stir(a);
            }
        }

        private void Shatter(RangePiece p, Vector3 way)
        {
            var size = p.root.TransformVector(p.box.size);
            var box = new Bounds(p.root.TransformPoint(p.box.center), new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z)));
            var of = Set.Of(p.stuff);
            Burst(p.stuff, box, way);
            // (A whole pile at once: a few puffs hide it as well as all of them.)
            if (Time.time > puffsFrom + 0.3f)
            {
                puffsFrom = Time.time;
                puffs = 0;
            }
            if (puffs++ < 5) Puff(box.center, Mathf.Clamp(box.size.magnitude, 0.5f, 1.6f));
            if (of != null) Sound(One(of.sounds), box.center, of.volume, Random.Range(0.94f, 1.08f));
            if (p.name == "Bell") Ring(10f);
            p.root.gameObject.SetActive(false);
        }

        private void Stir(RangePiece p)
        {
            if (!busy.Contains(p)) busy.Add(p);
        }

        /// <summary>The bell in the arch turns and rings.</summary>
        public void Ring(float hard)
        {
            if (Bell == null || !Bell.gameObject.activeInHierarchy) return;
            if (bellSpin < 2f) Sound(Set.bellSound, Bell.position, Mathf.Clamp01(hard * 0.12f), Random.Range(0.97f, 1.05f));
            bellSpin = Mathf.Max(bellSpin, hard);
        }

        /// <summary>The share of the cover that still stands.</summary>
        public float Standing
        {
            get
            {
                int all = 0, up = 0;
                foreach (var p in pieces)
                {
                    if (!p.cover) continue;
                    all++;
                    if (p.Stands) up++;
                }
                return all == 0 ? 0f : up / (float)all;
            }
        }

        /// <summary>
        /// The first pile of boxes again, dropping out of the sky where it stood; not onto anybody or across something in the air.
        /// </summary>
        public bool DropPile(Func<Vector3, float, bool> free)
        {
            var at = transform.TransformPoint(new Vector3(-2.65f, 0.5f, 3.4f));
            if (Head != null && Vector3.ProjectOnPlane(Head.position - at, Vector3.up).magnitude < 1.6f) return false;
            if (!free(at, 1.3f)) return false;
            int n = 0;
            foreach (var p in pieces)
            {
                if (p.name != "Box" || p.Stands || p.rest.z > 4.2f) continue;
                p.left = p.hits;
                p.breakAt = -1f;
                p.dropAt = Time.time + n * 0.1f;
                p.root.localPosition = p.rest + Vector3.up * 5f;
                p.root.localRotation = p.turn;
                p.root.gameObject.SetActive(true);
                Stir(p);
                n++;
            }
            if (n > 0) FreshPiles++;
            return n > 0;
        }

        /// <summary>Something tossed at a far tree, never at the player.</summary>
        public void Toss(Vector3 from)
        {
            if (ball == null || ballAt >= 0f) return;
            ballFrom = from;
            ballTo = transform.TransformPoint(new Vector3(Random.Range(-5f, 5f), 1.2f, 13f));
            ballAt = Time.time;
            ball.position = from;
            ball.gameObject.SetActive(true);
        }

        private void Update()
        {
            for (int i = busy.Count - 1; i >= 0; i--) if (!Move(busy[i])) busy.RemoveAt(i);
            if (bellSpin > 0f && Bell != null)
            {
                bellTurn += bellSpin * 90f * Time.deltaTime;
                bellSpin = Mathf.MoveTowards(bellSpin, 0f, 4f * Time.deltaTime);
                Bell.localRotation = Quaternion.Euler(Mathf.Sin(bellTurn * 0.1f) * bellSpin * 4f, bellTurn, 0f);
            }
            if (ballAt < 0f) return;
            float t = (Time.time - ballAt) / BallSeconds;
            if (t >= 1f)
            {
                ballAt = -1f;
                Puff(ballTo, 1f);
                ball.gameObject.SetActive(false);
                return;
            }
            ball.position = Vector3.Lerp(ballFrom, ballTo, t) + Vector3.up * (6f * t * (1f - t));
        }

        // A piece that rattles, falls over, drops in or waits to break. False: it's done.
        private bool Move(RangePiece p)
        {
            if (p.breakAt >= 0f)
            {
                if (Time.time < p.breakAt) return true;
                p.breakAt = -1f;
                if (p.Stands) Go(p, Vector3.zero);
                return p.toppleAt >= 0f;
            }
            if (p.toppleAt >= 0f)
            {
                float t = (Time.time - p.toppleAt) / 0.45f;
                p.root.localRotation = Quaternion.AngleAxis(78f * Mathf.Min(1f, t * t), p.toppleAxis) * p.turn;
                if (t < 1f) return true;
                p.toppleAt = -1f;
                Shatter(p, Vector3.zero);
                return false;
            }
            if (p.dropAt >= 0f)
            {
                float t = (Time.time - p.dropAt) / 0.55f;
                if (t < 0f) return true;
                p.root.localPosition = p.rest + Vector3.up * (5f * (1f - Mathf.Min(1f, t) * Mathf.Min(1f, t)));
                if (t < 1f) return true;
                p.dropAt = -1f;
                p.box.enabled = true;
                p.shake = 0.6f;
                Puff(p.root.position, 0.8f);
                Sound(One(Set.knockSounds), p.root.position, 0.4f);
                return true;
            }
            p.shake -= Time.deltaTime * 2.4f;
            if (p.shake <= 0f || !p.Stands)
            {
                p.shake = 0f;
                p.root.localRotation = p.turn;
                return false;
            }
            p.root.localRotation = p.turn * Quaternion.Euler(Mathf.Sin(Time.time * 55f) * 5f * p.shake, 0f, Mathf.Cos(Time.time * 47f) * 5f * p.shake);
            return true;
        }

        // ------------------------------------------------------------------------------------------------ the light

        private void Light_(bool on)
        {
            if (on == lookSet) return;
            lookSet = on;
            if (on)
            {
                fogWas = RenderSettings.fog;
                fogStartWas = RenderSettings.fogStartDistance;
                fogEndWas = RenderSettings.fogEndDistance;
                fogColourWas = RenderSettings.fogColor;
                modeWas = RenderSettings.ambientMode;
                ambientWas = RenderSettings.ambientLight;
                RenderSettings.fogStartDistance = Set.fog.x;
                RenderSettings.fogEndDistance = Set.fog.y;
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight = Dress == Set.christmas ? Set.christmasLight : Set.halloweenLight;
                return;
            }
            RenderSettings.fog = fogWas;
            RenderSettings.fogStartDistance = fogStartWas;
            RenderSettings.fogEndDistance = fogEndWas;
            RenderSettings.fogColor = fogColourWas;
            RenderSettings.ambientMode = modeWas;
            RenderSettings.ambientLight = ambientWas;
        }

        /// <summary>Everything it changed is as it was.</summary>
        public void Leave() => Light_(false);

        private void OnDestroy() => Light_(false);
    }
}
