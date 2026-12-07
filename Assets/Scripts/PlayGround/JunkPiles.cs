using System.Collections;
using System.Collections.Generic;
using Game.Enemies;
using UnityEngine;
using FsmVariables = HutongGames.PlayMaker.FsmVariables;

namespace Game.PlayGround
{
    /// <summary>
    /// Gate 1's junk mountains (user, 2026-11-27: "like the chaos room, stuffs get to fall on each other like a real mess,
    /// now in this junk yard, there will be more mountains of stuffs put randomly on the yard, when the map is too clean,
    /// we use purple hole, but this time purple hole will drop down a lot of junk to make mountain of stuffs"; "This is a
    /// junk yard, let there be mountains of junk, check chaos room for stuffs like that"; "don't need that hill thingy ...
    /// just learn from chaos room, a lot of stuffs are enough").
    /// Goes on the PlayGround's root (Play_Ground_Z), next to its Junkyard Yard. While it's out:
    /// - a moment after it comes, Start Piles mountains go up at random spots round the yard (Pile Ring metres from its
    ///   middle, Pile Spacing apart, clear of the trees and boulders; user 2026-12-07: close round the pot, the nearer the
    ///   middle the more junk: Near Far Size; the middle is the pot, or the start chest's spot before the pot is out), built
    ///   the way the chaos rooms pile their stuff
    ///   (--Livingroom_Chaos--: mostly upright, median tilt 7 degrees, stacks of 2-5 things reaching 2-2.6 m, lots of
    ///   boxes): Stacks of junk close together, each a piece of furniture (or a box, barrel or chair) with stuff piled on
    ///   it, round by round so the stacks grow together, then loose paper boxes, books and bottles thrown in between
    ///   (Fill). Every piece is set down just over what's under its whole footprint, so it stacks: no falls that break it,
    ///   no launches. Two a frame, never a hitch.
    /// - every Check Every seconds it counts the junk still standing; under Refill Below the purple hole opens high over the
    ///   barest spot in Rain Ring round the middle (clear of the player) and rains a new heap of furniture, boxes and
    ///   barrels (the sturdy ones: furniture doesn't break in its first seconds; more near the middle), then closes. Never
    ///   more than Max Pieces at once.
    /// The junk is the house's own breakables (Health and Damage FSMs, Enemy Hit Damage), like in the chaos rooms: punch,
    /// smash, throw; wooden pieces may drop wooden weapons, paper boxes may be box bombs. It's always loose (the unused
    /// Metal furniture's Freeze All is released). It goes under Currently Spawned Stuffs (cleared with the PlayGround).
    /// </summary>
    [DisallowMultipleComponent]
    public class JunkPiles : MonoBehaviour
    {
        [Header("What a mountain is made of (the chaos rooms' stuff)")]
        [Tooltip("Big pieces (beds, wardrobes, shelves, sofas, tables, coffers).")]
        public GameObject[] bigJunk = System.Array.Empty<GameObject>();
        [Tooltip("Middle pieces (chairs, stools, small tables, wood boxes, barrels, candy baskets).")]
        public GameObject[] midJunk = System.Array.Empty<GameObject>();
        [Tooltip("Small things (paper boxes, books, bottles).")]
        public GameObject[] smallJunk = System.Array.Empty<GameObject>();

        [Header("A mountain: stacks of junk, the chaos rooms' way")]
        [Tooltip("Stacks in a mountain (random between).")]
        public Vector2Int stacks = new(7, 9);
        [Tooltip("This share of the stacks stand on big furniture, the rest on a box, barrel or chair.")]
        [Range(0f, 1f)] public float bigBaseShare = 0.6f;
        [Tooltip("Things piled on each stack after its base (random between): a middle piece or a small one first, then " +
                 "small ones.")]
        public Vector2Int stackHeight = new(2, 4);
        [Tooltip("A stack stops growing once it's this high (metres; the chaos rooms' heaps reach about 2.6 m). A base taller " +
                 "than Tall Base (a wardrobe, a shelf) gets nothing on it.")]
        [Min(0.5f)] public float stackTop = 2.6f;
        [Min(0.5f)] public float tallBase = 1.7f;
        [Tooltip("How far from the mountain's middle the stacks stand (metres), and at least how far apart.")]
        [Min(0.5f)] public float stackRadius = 2.3f;
        [Min(0.2f)] public float stackSpacing = 0.9f;
        [Tooltip("Loose paper boxes, books and bottles thrown in between the stacks (random between).")]
        public Vector2Int fill = new(8, 12);
        [Tooltip("How much a piece may lie tipped (degrees): a stack's base, a piled piece, a loose one.")]
        public Vector3 tilts = new(5f, 12f, 40f);
        [Tooltip("How far over what's under it a piece is set down (metres, between).")]
        public Vector2 dropGap = new(0.04f, 0.15f);
        [Tooltip("Pieces put out a frame (never a hitch), and seconds between the rounds of a mountain's stacks.")]
        [Min(1)] public int perFrame = 2;
        [Min(0f)] public float roundPause = 0.2f;

        [Header("Mountains at the start")]
        public Vector2Int startPiles = new(4, 5);
        [Tooltip("Seconds after the PlayGround comes before the first mountain goes up.")]
        [Min(0f)] public float startDelay = 2f;
        [Tooltip("The junk's middle before the pot is out: the PlayGround's start chest spot with this name (the pot pops out " +
                 "of its seed there). Once the pot is out, the pot. Not found: the yard's middle.")]
        public string potSpot = "Cauldron_Pos";
        [Tooltip("Where mountains go: this far from the junk's middle (the pot, or the start chest's spot before it's out), in " +
                 "metres (between). User 2026-12-07: close round the fire, not far out in the dark.")]
        public Vector2 pileRing = new(6.5f, 12f);
        [Tooltip("...at least this far apart, and this far from the player.")]
        [Min(0f)] public float pileSpacing = 8f;
        [Min(0f)] public float clearOfPlayer = 5f;
        [Tooltip("And this far from the yard's trees and boulders (Junkyard Scenery).")]
        [Min(0f)] public float clearOfScenery = 4f;

        [Header("Bigger near the middle (user 2026-12-07)")]
        [Tooltip("How much junk a mountain or a rain gets at Pile Ring's inner edge (x) and at its outer edge (y), times " +
                 "Stacks, Fill and Rain Pieces (a mountain's width grows with it); in between it goes down in a straight " +
                 "line. 1, 1 = all the same.")]
        public Vector2 nearFarSize = new(1.4f, 0.5f);

        [Header("The purple hole's junk rain")]
        [Tooltip("Junk still standing under this: the purple hole rains a new heap.")]
        [Min(0)] public int refillBelow = 100;
        [Tooltip("Pieces it rains (random between): furniture, boxes, barrels (the sturdy ones). Times the size there (Near " +
                 "Far Size).")]
        public Vector2Int rainPieces = new(18, 26);
        [Min(1f)] public float checkEvery = 6f;
        [Tooltip("Seconds after a rain before another can come.")]
        [Min(0f)] public float rainCooldown = 40f;
        [Tooltip("Where it rains: this far from the junk's middle (the pot; metres, between; not from the player), at the " +
                 "barest spot of that ring (the farthest from the junk still standing), Clear Of Player from the player.")]
        public Vector2 rainRing = new(6.5f, 12f);
        [Tooltip("Never more junk than this in the yard at once.")]
        [Min(1)] public int maxPieces = 220;
        [Tooltip("The purple hole's look (Prefabs/Effects/Purple_Hole), hung over the spot while it rains.")]
        public GameObject holeLook;
        [Min(1f)] public float holeHeight = 8f;
        [Min(0.1f)] public float holeScale = 1.4f;
        [Tooltip("Seconds it's open before the junk starts falling, and after the last piece.")]
        public Vector2 holeOpenClose = new(1.2f, 1.5f);
        [Tooltip("Played as it opens (the purple hole's own sound, if any).")]
        public AudioClip holeSound;
        [Range(0f, 1f)] public float holeVolume = 0.9f;
        [Tooltip("A puff where each rained piece appears (Prefabs/Effects/Smoke: Smoke_Flash_Small_Puff).")]
        public GameObject rainPuff;
        [Min(0.01f)] public float rainPuffScale = 0.5f;

        /// <summary>Junk standing in the yard now (pieces it put out, not broken yet).</summary>
        public int Standing => CountStanding();
        /// <summary>Mountains put up so far, and rains (for tests).</summary>
        public int Piles { get; private set; }
        public int Rains { get; private set; }
        /// <summary>Where the mountains stand (world), the rains' heaps after the start's.</summary>
        public IReadOnlyList<Vector3> MountainSpots => spots;
        /// <summary>Pieces put out for each of Mountain Spots (for tests).</summary>
        public IReadOnlyList<int> MountainPieces => heapPieces;

        private const string SpawnedStuffVariable = "CurrentlySpawnedStuffs";
        private readonly List<GameObject> pieces = new();
        private readonly List<Vector3> spots = new();
        private readonly List<int> heapPieces = new();
        private Transform potSpotAt;
        private readonly List<Renderer> looks = new();
        private float nextCheck;
        private float nextRain;
        private bool raining;
        private bool started;

        private void OnEnable()
        {
            started = false;
            raining = false;
            StartCoroutine(StartPiles());
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            raining = false;
        }

        private IEnumerator StartPiles()
        {
            if (startDelay > 0f) yield return new WaitForSeconds(startDelay);
            var middle = Middle();
            int count = Count(startPiles);
            spots.Clear();
            heapPieces.Clear();
            for (int i = 0; i < count; i++)
            {
                if (!PileSpot(middle, pileRing, out var spot)) continue;
                spots.Add(spot);
                yield return BuildMountain(spot);
            }
            started = true;
            nextCheck = Time.time + checkEvery;
            nextRain = Time.time + rainCooldown * 0.5f;
            Debug.Log($"[Junk Piles] {Piles} junk mountains, {CountStanding()} pieces.", this);
        }

        private void Update()
        {
            if (!started || raining || Time.time < nextCheck) return;
            nextCheck = Time.time + checkEvery;
            if (Time.time < nextRain || CountStanding() >= refillBelow) return;
            StartCoroutine(Rain());
        }

        // ------------------------------------------------------------------ a mountain

        // Stacks close together: each base set down, then round by round a thing piled on every stack that's still open,
        // then the loose fill in between.
        private IEnumerator BuildMountain(Vector3 spot)
        {
            Piles++;
            heapPieces.Add(0);
            int heap = heapPieces.Count - 1;
            var holder = Holder();
            // Its size by how far out it is (Near Far Size): more stacks and fill near the middle, on a wider patch.
            float size = SizeAt(spot);
            float radius = stackRadius * Mathf.Sqrt(size);
            // Where the stacks stand.
            var places = new List<Vector3>();
            int want = Mathf.Max(2, Mathf.RoundToInt(Count(stacks) * size));
            for (int i = 0; i < want * 6 && places.Count < want; i++)
            {
                var flat = Random.insideUnitCircle * radius;
                var at = new Vector3(spot.x + flat.x, spot.y, spot.z + flat.y);
                bool clear = true;
                foreach (var other in places)
                {
                    if (Flat(at - other).magnitude < stackSpacing)
                    {
                        clear = false;
                        break;
                    }
                }
                if (clear) places.Add(at);
            }
            var open = new bool[places.Count];
            var height = new int[places.Count];
            int made = 0;
            // The bases.
            for (int i = 0; i < places.Count; i++)
            {
                if (CountStanding() >= maxPieces) yield break;
                var pool = Random.value < bigBaseShare && bigJunk.Length > 0 ? bigJunk : midJunk.Length > 0 ? midJunk : bigJunk;
                var piece = Put(Pick(pool), places[i], spot.y, 0.05f, tilts.x, holder, out float top, out float tall);
                if (piece != null) heapPieces[heap]++;
                open[i] = piece != null && tall < tallBase && top < stackTop;
                height[i] = Count(stackHeight);
                if (++made % Mathf.Max(1, perFrame) == 0) yield return null;
            }
            if (roundPause > 0f) yield return new WaitForSeconds(roundPause);
            // Round by round, a thing on every open stack.
            for (int round = 0; round < Mathf.Max(1, stackHeight.y); round++)
            {
                bool any = false;
                for (int i = 0; i < places.Count; i++)
                {
                    if (!open[i] || round >= height[i]) continue;
                    if (CountStanding() >= maxPieces) yield break;
                    // The first thing on a stack may be a middle piece (a chair on a table, a box on a bed); then small ones.
                    var pool = round == 0 && Random.value < 0.5f && midJunk.Length > 0 ? midJunk : smallJunk.Length > 0 ? smallJunk : midJunk;
                    var piece = Put(Pick(pool), places[i], spot.y, 0.12f, tilts.y, holder, out float top, out _);
                    if (piece != null) heapPieces[heap]++;
                    if (piece == null || top >= stackTop) open[i] = false;
                    any = true;
                    if (++made % Mathf.Max(1, perFrame) == 0) yield return null;
                }
                if (!any) break;
                if (roundPause > 0f) yield return new WaitForSeconds(roundPause);
            }
            // Loose things in between and round the edge.
            int loose = Mathf.RoundToInt(Count(fill) * size);
            for (int i = 0; i < loose; i++)
            {
                if (CountStanding() >= maxPieces) yield break;
                var flat = Random.insideUnitCircle * (radius + 0.5f);
                if (Put(Pick(smallJunk.Length > 0 ? smallJunk : midJunk), new Vector3(spot.x + flat.x, spot.y, spot.z + flat.y), spot.y, 0f, tilts.z, holder, out _, out _) != null)
                    heapPieces[heap]++;
                if (++made % Mathf.Max(1, perFrame) == 0) yield return null;
            }
        }

        /// <summary>
        /// How much junk a heap at this spot gets (Near Far Size): x at Pile Ring's inner edge, y at its outer edge, a
        /// straight line in between (held at the ends past them).
        /// </summary>
        public float SizeAt(Vector3 at)
        {
            float t = Mathf.InverseLerp(pileRing.x, Mathf.Max(pileRing.x + 0.01f, pileRing.y), Flat(at - Middle()).magnitude);
            return Mathf.Max(0.1f, Mathf.Lerp(nearFarSize.x, nearFarSize.y, t));
        }

        private static GameObject Pick(GameObject[] pool) => pool == null || pool.Length == 0 ? null : pool[Random.Range(0, pool.Length)];

        // Puts the piece down at this spot (Jitter metres off it), tipped up to Tilt degrees: its lowest point Drop Gap over
        // the highest thing under any part of its footprint, so it sits on the stack instead of falling on it. Top: where
        // its top ends up; Tall: how tall it is.
        private GameObject Put(GameObject prefab, Vector3 at, float floor, float jitter, float tilt, Transform holder, out float top, out float tall)
        {
            top = floor;
            tall = 0f;
            if (prefab == null) return null;
            var off = Random.insideUnitCircle * jitter;
            var x = at.x + off.x;
            var z = at.z + off.y;
            var turn = Quaternion.Euler(Random.Range(-tilt, tilt), Random.Range(0f, 360f), Random.Range(-tilt, tilt));
            // Made high up first (nothing under it is part of it while it's measured), then set down.
            var piece = MakePiece(prefab, new Vector3(x, floor + 40f, z), turn, holder);
            Physics.SyncTransforms();
            float under = floor;
            if (Footprint(piece, out var box))
            {
                var ex = box.extents * 0.85f;
                under = Mathf.Max(under, HeapTop(new Vector3(box.center.x, floor, box.center.z), floor));
                under = Mathf.Max(under, HeapTop(new Vector3(box.center.x - ex.x, floor, box.center.z - ex.z), floor));
                under = Mathf.Max(under, HeapTop(new Vector3(box.center.x + ex.x, floor, box.center.z - ex.z), floor));
                under = Mathf.Max(under, HeapTop(new Vector3(box.center.x - ex.x, floor, box.center.z + ex.z), floor));
                under = Mathf.Max(under, HeapTop(new Vector3(box.center.x + ex.x, floor, box.center.z + ex.z), floor));
                float gap = Random.Range(dropGap.x, Mathf.Max(dropGap.x, dropGap.y));
                piece.transform.position += Vector3.up * (under + gap - box.min.y);
                tall = box.size.y;
                top = under + gap + box.size.y;
            }
            else
            {
                // Nothing to measure: just over what's there, never left up high.
                under = HeapTop(new Vector3(x, floor, z), floor);
                piece.transform.position = new Vector3(x, under + 0.3f, z);
                top = under + 0.3f;
            }
            Loosen(piece);
            Physics.SyncTransforms();
            pieces.Add(piece);
            return piece;
        }

        // Junk is loose: no frozen axes (the unused Metal furniture is set to Freeze All and would hang in the air), and
        // anything it overlaps pushes it out gently (never launches it).
        private static void Loosen(GameObject piece)
        {
            foreach (var body in piece.GetComponentsInChildren<Rigidbody>())
            {
                if (!body.isKinematic) body.constraints = RigidbodyConstraints.None;
                body.maxDepenetrationVelocity = 1.5f;
            }
        }

        // No stage pumpkins out of the junk (user 2026-12-02: "what's with the pumpkin in gate 1?", "fix the junk
        // pumpkins"). The metal bed, coffer and work table carry the bedroom's spawn spots (Pumpkin_2_Pos, Pumpkin_3_Pos,
        // Pumpkin_1_Pos: a Create Object as the piece wakes up), so the junk let out Pumpkin_2 / Pumpkin_3 / a random
        // stage pumpkin, and Pumpkin_1 / Pumpkin_2 turn into the pumpkin boss after 360 / 300 s, whose death is the game's
        // Win (gate 1 once ended at the ending). Each piece is made under a switched-off holder, so nothing in it has woken
        // up while those spots are taken out (removing them after it was made was too late: their FSMs had already fired);
        // then it goes where it belongs. The other spots (boxes, skulls, candles, random weapons, gear) stay.
        private GameObject staging;

        private GameObject MakePiece(GameObject prefab, Vector3 at, Quaternion turn, Transform holder)
        {
            if (staging == null || staging.transform.parent != holder)
            {
                if (staging != null) Destroy(staging);
                staging = new GameObject("Junk Staging");
                staging.SetActive(false);
                staging.transform.SetParent(holder, false);
            }
            var piece = Instantiate(prefab, at, turn, staging.transform);
            foreach (var spot in piece.GetComponentsInChildren<Transform>(true))
                if (spot != null && spot != piece.transform && IsStagePumpkinSpot(spot.name)) DestroyImmediate(spot.gameObject);
            piece.transform.SetParent(holder, true);
            return piece;
        }

        // "Pumpkin_<number>_Pos" (Pumpkin_bag_Pos and the like are not stage pumpkins).
        private static bool IsStagePumpkinSpot(string name)
        {
            const string head = "Pumpkin_", tail = "_Pos";
            if (!name.StartsWith(head) || !name.EndsWith(tail) || name.Length <= head.Length + tail.Length) return false;
            for (int i = head.Length; i < name.Length - tail.Length; i++)
                if (!char.IsDigit(name[i])) return false;
            return true;
        }

        // The highest thing (the junk, the ground) under this point; not the player or a slime that walked in.
        private static float HeapTop(Vector3 at, float floor)
        {
            if (Physics.Raycast(new Vector3(at.x, floor + 15f, at.z), Vector3.down, out var hit, 30f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                hit.collider.GetComponentInParent<Unity.XR.CoreUtils.XROrigin>() == null &&
                hit.collider.GetComponentInParent<UnityEngine.AI.NavMeshAgent>() == null)
                return Mathf.Max(floor, hit.point.y);
            return floor;
        }

        // Its looks' world box (still up where it was made).
        private bool Footprint(GameObject piece, out Bounds box)
        {
            box = default;
            piece.GetComponentsInChildren(looks);
            bool any = false;
            foreach (var look in looks)
            {
                if (look == null || look is ParticleSystemRenderer || !look.enabled) continue;
                if (!any) box = look.bounds;
                else box.Encapsulate(look.bounds);
                any = true;
            }
            looks.Clear();
            return any;
        }

        private static int Count(Vector2Int range) => Random.Range(Mathf.Max(0, range.x), Mathf.Max(range.x, range.y) + 1);

        // ------------------------------------------------------------------ the purple hole's rain

        // The purple hole opens high over the barest spot of the rain ring round the middle, rains a heap of the sturdy junk
        // (more near the middle), and closes.
        private IEnumerator Rain()
        {
            raining = true;
            if (!RainSpot(out var spot))
            {
                raining = false;
                yield break;
            }
            GameObject hole = null;
            var holeAt = spot + Vector3.up * holeHeight;
            if (holeLook != null)
            {
                hole = Instantiate(holeLook, holeAt, Quaternion.identity, Holder());
                hole.transform.localScale = Vector3.one * holeScale;
            }
            if (holeSound != null) AudioSource.PlayClipAtPoint(holeSound, holeAt, holeVolume);
            if (holeOpenClose.x > 0f) yield return new WaitForSeconds(holeOpenClose.x);
            int amount = Mathf.Max(1, Mathf.RoundToInt(Count(rainPieces) * SizeAt(spot)));
            spots.Add(spot);
            heapPieces.Add(0);
            int heap = heapPieces.Count - 1;
            Rains++;
            Piles++;
            var holder = Holder();
            for (int i = 0; i < amount; i++)
            {
                if (CountStanding() >= maxPieces) break;
                // A few big pieces first, then boxes, barrels and chairs (the sturdy junk: furniture doesn't break in its
                // first seconds, so the fall doesn't smash it).
                var pool = i < 4 && bigJunk.Length > 0 ? bigJunk : midJunk.Length > 0 ? midJunk : bigJunk;
                var prefab = Pick(pool);
                if (prefab == null) continue;
                var flat = Random.insideUnitCircle * 0.8f;
                var at = holeAt + new Vector3(flat.x, -0.5f, flat.y);
                var turn = Quaternion.Euler(Random.Range(-30f, 30f), Random.Range(0f, 360f), Random.Range(-30f, 30f));
                var piece = MakePiece(prefab, at, turn, holder);
                // A little sideways, so they spread into a heap instead of a tower; overlaps push out gently.
                if (piece.TryGetComponent(out Rigidbody body) && !body.isKinematic)
                    body.linearVelocity = new Vector3(flat.x, 0f, flat.y) * 2.5f;
                Loosen(piece);
                pieces.Add(piece);
                heapPieces[heap]++;
                if (rainPuff != null) EffectPool.Play(rainPuff, at, rainPuffScale);
                if (i % Mathf.Max(1, perFrame) == perFrame - 1) yield return new WaitForSeconds(0.12f);
            }
            if (holeOpenClose.y > 0f) yield return new WaitForSeconds(holeOpenClose.y);
            if (hole != null) Destroy(hole);
            nextRain = Time.time + rainCooldown;
            raining = false;
            Debug.Log($"[Junk Piles] The purple hole rained {heapPieces[heap]} pieces of junk {Flat(spot - Middle()).magnitude:F1} m " +
                      $"from the middle (standing now {CountStanding()}).", this);
        }

        // The rain's spot: of a few random spots in Rain Ring round the middle (in the yard, Clear Of Player from the player,
        // clear of the trees and boulders), the one farthest from the junk still standing: the barest one.
        private bool RainSpot(out Vector3 spot)
        {
            var middle = Middle();
            var head = Camera.main != null ? Camera.main.transform.position : middle;
            float best = -1f;
            spot = default;
            CountStanding();
            for (int i = 0; i < 24; i++)
            {
                var way = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
                var at = middle + way * Random.Range(rainRing.x, Mathf.Max(rainRing.x, rainRing.y));
                if (!InYard(at, 2f) || Flat(at - head).magnitude < clearOfPlayer || NearScenery(at)) continue;
                float bare = 100f;
                foreach (var piece in pieces) bare = Mathf.Min(bare, Flat(piece.transform.position - at).magnitude);
                if (bare <= best) continue;
                best = bare;
                spot = Floor(at);
            }
            return best >= 0f;
        }

        private bool NearScenery(Vector3 at)
        {
            foreach (var other in JunkyardScenery.Spots)
            {
                if (Flat(at - other).magnitude < clearOfScenery) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ where

        // A spot on the yard's floor, in the ring round its middle, clear of the other mountains, the player and the
        // trees and boulders.
        private bool PileSpot(Vector3 middle, Vector2 ring, out Vector3 spot)
        {
            var head = Camera.main != null ? Camera.main.transform.position : middle;
            // The ring is small now (user 2026-12-07): if nothing is clear at Pile Spacing, a little closer together.
            for (int i = 0; i < 60; i++)
            {
                var way = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
                var at = middle + way * Random.Range(ring.x, Mathf.Max(ring.x, ring.y));
                if (!InYard(at, 3f) || TooClose(at, pileSpacing * (i < 40 ? 1f : 0.8f))) continue;
                if (Flat(at - head).magnitude < clearOfPlayer) continue;
                spot = Floor(at);
                return true;
            }
            spot = default;
            return false;
        }

        private bool TooClose(Vector3 at, float distance)
        {
            foreach (var other in spots)
            {
                if (Flat(at - other).magnitude < distance) return true;
            }
            return NearScenery(at);
        }

        private bool InYard(Vector3 at, float inset)
        {
            var yard = JunkyardYard.Current;
            if (yard == null) return true;
            var offset = at - yard.Middle;
            float half = yard.halfSize - inset;
            return Mathf.Abs(offset.x) <= half && Mathf.Abs(offset.z) <= half;
        }

        private int CountStanding()
        {
            pieces.RemoveAll(p => p == null || !p.activeInHierarchy);
            return pieces.Count;
        }

        /// <summary>
        /// The junk's middle (world, on the yard's floor): the pot once it's out (the fire's light is over it), before that
        /// the start chest's spot (Pot Spot: the pot pops out of its seed there), else the yard's middle.
        /// </summary>
        public Vector3 Middle()
        {
            var yard = JunkyardYard.Current;
            var floor = yard != null ? yard.Middle : transform.position;
            var pot = CauldronDefence.Current;
            if (pot != null) return new Vector3(pot.transform.position.x, floor.y, pot.transform.position.z);
            if (potSpotAt == null && !string.IsNullOrEmpty(potSpot))
            {
                foreach (var t in GetComponentsInChildren<Transform>(true))
                {
                    if (t.name != potSpot) continue;
                    potSpotAt = t;
                    break;
                }
            }
            return potSpotAt != null ? new Vector3(potSpotAt.position.x, floor.y, potSpotAt.position.z) : floor;
        }

        private static Vector3 Floor(Vector3 at)
        {
            if (Physics.Raycast(at + Vector3.up * 6f, Vector3.down, out var hit, 20f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                hit.rigidbody == null)
                return hit.point;
            return at;
        }

        private static Vector3 Flat(Vector3 v) => new(v.x, 0f, v.z);

        private Transform Holder()
        {
            var holder = FsmVariables.GlobalVariables.FindFsmGameObject(SpawnedStuffVariable);
            return holder != null && holder.Value != null ? holder.Value.transform : transform;
        }

        /// <summary>Test only: the purple hole rains a heap now (whatever is standing).</summary>
        [ContextMenu("Test: Rain Junk Now")]
        public void TestRainNow()
        {
            if (!raining) StartCoroutine(Rain());
        }
    }
}
