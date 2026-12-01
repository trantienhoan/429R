using System;
using System.Collections.Generic;
using Game.Locomotion;
using UnityEngine;

namespace Game.Runner
{
    /// <summary>
    /// The back road itself (user 2026-12-01): one big straight green road out of the start rooftop's south end, 3 lanes
    /// wide, but the player moves freely across it. It never ends: Tile Length pieces are kept from just behind the
    /// player (or the giant, whichever is further back) to Tiles Ahead pieces in front, and the piece left behind is
    /// moved to the front with new barrels and candies. Everything is pooled: nothing is made during the chase.
    /// - Barrels (the whack barrels' look, filled with candies) block one or two lanes, never all three.
    ///   They are solid. Bumping one is a stumble.
    /// - Candies float in lines; running through one picks it up (score only).
    /// - One floor box and two side walls follow the player (no falling off). The floor is a Fall Edge safe walk.
    /// - The ground shakes: Shake bounces the pieces near the giant's landing, in a wave towards the player. The road's
    ///   lights go from green to red as the giant gets close (Danger).
    /// Made at runtime by Back Road Runner; its space is the road's: x across, z out along the road (0 = the doorway).
    /// </summary>
    public class RunnerRoad : MonoBehaviour
    {
        /// <summary>A candy look: one of the 6 candies' mesh and materials (their look is the user's, kept as it is).</summary>
        [Serializable]
        public struct CandyLook
        {
            public Mesh mesh;
            public Material[] materials;
        }

        /// <summary>The look and sizes, from Back Road Runner.</summary>
        public class Setup
        {
            public float width = 4.8f;
            public float tileLength = 12f;
            public int tilesAhead = 6;
            public int tilesBehind = 2;
            public int quietTiles = 2;
            public Material floor;
            public Material lights;
            public Color safeColour = new(0.55f, 1f, 0.45f, 1f);
            public Color dangerColour = new(1f, 0.12f, 0.08f, 1f);
            public Mesh barrelMesh;
            public Material[] barrelMaterials;
            public Vector3 barrelScale = Vector3.one;
            public float barrelRadius = 0.43f;
            public float barrelHeight = 0.85f;
            public int candiesOnBarrel = 2;
            public CandyLook[] candies;
            public float candyScale = 1.4f;
            public float candyHeight = 0.8f;
            public float pickRadius = 0.6f;
            public float bodyRadius = 0.25f;
            public float shakeHeight = 0.07f;
            public float shakeWaveSpeed = 30f;
        }

        private class Barrel
        {
            public GameObject go;
            public Transform t;
            public readonly List<Piece> tops = new();
            public bool bumped;
        }

        private class Piece
        {
            public GameObject go;
            public Transform t;
            public MeshFilter filter;
            public MeshRenderer renderer;
            public float y;
            public float spin;
        }

        private class Tile
        {
            public Transform root;
            public float start;
            public float shownAt;
            public float shakeAt = -10f;
            public float shake;
            public readonly List<Barrel> barrels = new();
            public readonly List<Piece> candies = new();
        }

        private class Flyer
        {
            public Piece piece;
            public Vector3 from;
            public Transform to;
            public float start;
        }

        private const float FlySeconds = 0.4f;
        private const float UnrollSeconds = 0.25f;

        private Setup setup;
        private readonly List<Tile> tiles = new();
        private readonly Stack<Barrel> spareBarrels = new();
        private readonly Stack<Piece> spareCandies = new();
        private readonly List<Flyer> flyers = new();
        private Mesh floorMesh, lightsMesh;
        private Material lightsMaterial;
        private BoxCollider floorBox, leftWall, rightWall;
        private Transform colliders;
        private float danger;
        private int laneFreeLast = 1;
        private float collidersFrom = float.NaN, collidersTo = float.NaN;
        private System.Random random;

        /// <summary>How far the road reaches now (metres from the doorway).</summary>
        public float FormedTo { get; private set; }

        /// <summary>Difficulty for new pieces: 0 (a calm start) to 1 (two rows, two lanes shut).</summary>
        public float Difficulty { get; set; }

        /// <summary>For tests: barrels and candies on the road now.</summary>
        public int BarrelCount
        {
            get
            {
                int n = 0;
                foreach (var tile in tiles) n += tile.barrels.Count;
                return n;
            }
        }

        public int CandyCount
        {
            get
            {
                int n = 0;
                foreach (var tile in tiles) n += tile.candies.Count;
                return n;
            }
        }

        /// <summary>For tests (a bot that runs well): no barrel blocks across x between fromZ and toZ (road space).</summary>
        public bool LaneClear(float x, float fromZ, float toZ)
        {
            float reach = setup.barrelRadius + setup.bodyRadius + 0.1f;
            foreach (var tile in tiles)
            {
                foreach (var barrel in tile.barrels)
                {
                    var p = tile.root.localPosition + barrel.t.localPosition;
                    if (p.z < fromZ || p.z > toZ) continue;
                    if (Mathf.Abs(p.x - x) < reach) return false;
                }
            }
            return true;
        }

        /// <summary>Half the road's width.</summary>
        public float HalfWidth => setup.width * 0.5f;

        /// <summary>Makes the road (under parent, at the doorway, going out along outward) and unrolls it.</summary>
        public static RunnerRoad Make(Transform parent, Vector3 worldStart, Vector3 outward, Setup setup, int seed)
        {
            var go = new GameObject("Back_Road");
            go.transform.SetParent(parent, true);
            outward.y = 0f;
            go.transform.SetPositionAndRotation(worldStart, Quaternion.LookRotation(outward.normalized, Vector3.up));
            var road = go.AddComponent<RunnerRoad>();
            road.setup = setup;
            road.random = new System.Random(seed);
            road.Build();
            return road;
        }

        private void Build()
        {
            floorMesh = FloorMesh(setup.width, setup.tileLength);
            lightsMesh = LightsMesh(setup.width, setup.tileLength);
            lightsMaterial = setup.lights != null ? new Material(setup.lights) : null;
            if (lightsMaterial != null) lightsMaterial.name = setup.lights.name + " (Back Road)";
            SetColour(0f);

            colliders = new GameObject("Colliders").transform;
            colliders.SetParent(transform, false);
            floorBox = Box("Floor", Vector3.zero, Vector3.one);
            leftWall = Box("Side Left", Vector3.zero, Vector3.one);
            rightWall = Box("Side Right", Vector3.zero, Vector3.one);
            FallEdge.AddSafeWalk(floorBox);

            // The road rolls out of the doorway, piece by piece.
            int count = setup.tilesAhead + 1;
            for (int i = 0; i < count; i++)
            {
                var tile = NewTile(i * setup.tileLength);
                tile.shownAt = Time.time + i * 0.12f;
                tiles.Add(tile);
            }
            FormedTo = count * setup.tileLength;
            FitColliders(0f, true);
        }

        private BoxCollider Box(string name, Vector3 center, Vector3 size)
        {
            var go = new GameObject(name);
            go.layer = 0;
            go.transform.SetParent(colliders, false);
            var box = go.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
            return box;
        }

        private void OnDestroy()
        {
            if (floorBox != null) FallEdge.RemoveSafeWalk(floorBox);
            if (floorMesh != null) Destroy(floorMesh);
            if (lightsMesh != null) Destroy(lightsMesh);
            if (lightsMaterial != null) Destroy(lightsMaterial);
        }

        // ---------- each frame (Back Road Runner calls it) ----------

        /// <summary>
        /// Keeps the pieces from behind <paramref name="backS"/> to Tiles Ahead past <paramref name="playerS"/>, the
        /// colliders under the player, and the candies spinning.
        /// </summary>
        public void Tick(float playerS, float backS)
        {
            float tileLength = setup.tileLength;
            // The road always reaches Tiles Ahead pieces past the player. A piece behind everyone (the player and the
            // giant, with Tiles Behind to spare) goes to the front with new things on it; with none free, one behind
            // the player goes once the pool is full, else a new piece is made.
            float keepFrom = Mathf.Min(playerS, backS) - setup.tilesBehind * tileLength;
            float aheadTo = Mathf.Max(0f, playerS) + setup.tilesAhead * tileLength;
            int most = setup.tilesAhead + setup.tilesBehind + 5;
            for (int guard = 0; guard < 20 && FormedTo < aheadTo; guard++)
            {
                var first = tiles.Count > 0 ? tiles[0] : null;
                bool free = first != null && (first.start + tileLength < keepFrom ||
                                              (tiles.Count >= most && first.start + tileLength < playerS - 6f));
                Tile tile;
                if (free)
                {
                    tiles.RemoveAt(0);
                    Clear(first);
                    tile = first;
                    tile.start = FormedTo;
                    tile.root.localPosition = new Vector3(0f, 0f, tile.start);
                    Fill(tile);
                }
                else tile = NewTile(FormedTo);
                tile.shownAt = Time.time;
                tile.root.localScale = new Vector3(1f, 1f, 0.001f);
                tiles.Add(tile);
                FormedTo += tileLength;
            }
            FitColliders(playerS, false);

            float now = Time.time;
            foreach (var tile in tiles)
            {
                // Unrolling: grows out along the road.
                float u = Mathf.Clamp01((now - tile.shownAt) / UnrollSeconds);
                var scale = new Vector3(1f, 1f, Mathf.Max(0.001f, u * u * (3f - 2f * u)));
                if (tile.root.localScale != scale) tile.root.localScale = scale;
                // The ground shake: a quick bounce that dies away.
                float y = 0f;
                float since = now - tile.shakeAt;
                if (since >= 0f && since < 0.6f) y = -tile.shake * Mathf.Sin(since * 30f) * Mathf.Exp(-since * 7f);
                var p = tile.root.localPosition;
                if (!Mathf.Approximately(p.y, y)) tile.root.localPosition = new Vector3(p.x, y, p.z);
                foreach (var candy in tile.candies)
                {
                    candy.spin += 120f * Time.deltaTime;
                    candy.t.localRotation = Quaternion.Euler(0f, candy.spin, 0f);
                    var cp = candy.t.localPosition;
                    cp.y = candy.y + 0.05f * Mathf.Sin(now * 2.5f + candy.spin * 0.01f);
                    candy.t.localPosition = cp;
                }
            }
            Fly(now);
        }

        // The floor and side walls: along the road around the player (from the doorway at the nearest), moved only
        // when the player has gone a good way (so physics isn't rebuilt every frame).
        private void FitColliders(float playerS, bool force)
        {
            float from = Mathf.Max(-0.6f, playerS - 40f);
            float to = Mathf.Min(FormedTo, playerS + 120f);
            if (!force && !float.IsNaN(collidersFrom) && Mathf.Abs(from - collidersFrom) < 8f && to <= collidersTo + 0.01f &&
                to > playerS + 30f) return;
            to = Mathf.Max(to, from + 1f);
            collidersFrom = from;
            collidersTo = to;
            float mid = (from + to) * 0.5f, length = to - from;
            floorBox.center = new Vector3(0f, -0.25f, mid);
            floorBox.size = new Vector3(setup.width, 0.5f, length);
            leftWall.center = new Vector3(-HalfWidth - 0.1f, 1.25f, mid);
            leftWall.size = new Vector3(0.2f, 2.5f, length);
            rightWall.center = new Vector3(HalfWidth + 0.1f, 1.25f, mid);
            rightWall.size = new Vector3(0.2f, 2.5f, length);
        }

        // ---------- pieces ----------

        private Tile NewTile(float start)
        {
            var tile = new Tile { start = start };
            tile.root = new GameObject("Piece").transform;
            tile.root.SetParent(transform, false);
            tile.root.localPosition = new Vector3(0f, 0f, start);
            tile.root.localScale = new Vector3(1f, 1f, 0.001f);
            var floor = new GameObject("Floor");
            floor.transform.SetParent(tile.root, false);
            floor.AddComponent<MeshFilter>().sharedMesh = floorMesh;
            var fr = floor.AddComponent<MeshRenderer>();
            fr.sharedMaterial = setup.floor;
            fr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var lights = new GameObject("Lights");
            lights.transform.SetParent(tile.root, false);
            lights.AddComponent<MeshFilter>().sharedMesh = lightsMesh;
            var lr = lights.AddComponent<MeshRenderer>();
            lr.sharedMaterial = lightsMaterial;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            Fill(tile);
            return tile;
        }

        private void Clear(Tile tile)
        {
            foreach (var barrel in tile.barrels) PutAway(barrel);
            tile.barrels.Clear();
            foreach (var candy in tile.candies) PutAway(candy);
            tile.candies.Clear();
        }

        private float Rand => (float)random.NextDouble();

        private static readonly float[] Lanes = { -1.6f, 0f, 1.6f };

        // New barrels and candies on a piece (user: obstacles that can't be walked through, candies on the road).
        private void Fill(Tile tile)
        {
            int index = Mathf.RoundToInt(tile.start / setup.tileLength);
            float d = Mathf.Clamp01(Difficulty);
            float length = setup.tileLength;
            if (index < setup.quietTiles)
            {
                // The first pieces: no barrels, a candy line down the middle to show the way.
                CandyLine(tile, 1, 2f, length - 1f, 1.2f);
                return;
            }
            int rows = d < 0.3f ? 1 : (Rand < 0.4f + 0.6f * d ? 2 : 1);
            for (int r = 0; r < rows; r++)
            {
                float z = rows == 1 ? length * 0.5f : (r == 0 ? length * 0.25f : length * 0.75f);
                z += (Rand - 0.5f) * 1.6f;
                // The free lane: anywhere, and harder further on (it jumps from side to side).
                int free = random.Next(0, 3);
                if (d > 0.5f && Rand < d && free == laneFreeLast) free = (free + 1 + random.Next(0, 2)) % 3;
                laneFreeLast = free;
                int shut = d < 0.25f ? 1 : (Rand < 0.35f + 0.5f * d ? 2 : 1);
                var shutLanes = new List<int>();
                for (int lane = 0; lane < 3; lane++) if (lane != free) shutLanes.Add(lane);
                while (shutLanes.Count > shut) shutLanes.RemoveAt(random.Next(0, shutLanes.Count));
                foreach (int lane in shutLanes)
                {
                    // Two barrels side by side shut a lane.
                    PlaceBarrel(tile, Lanes[lane] - setup.barrelRadius, z);
                    PlaceBarrel(tile, Lanes[lane] + setup.barrelRadius, z);
                }
                // Candies down the free lane, through the gap.
                CandyLine(tile, free, z - 2.4f, z + 2.4f, 1.2f);
            }
            // Now and then an extra line somewhere.
            if (Rand < 0.35f)
            {
                int lane = random.Next(0, 3);
                float a = Rand * (length * 0.5f);
                CandyLine(tile, lane, a, a + 3f, 1f, true);
            }
        }

        private void CandyLine(Tile tile, int lane, float fromZ, float toZ, float step, bool avoidBarrels = false)
        {
            for (float z = Mathf.Max(0.4f, fromZ); z <= Mathf.Min(setup.tileLength - 0.4f, toZ) + 0.001f; z += step)
            {
                var at = new Vector3(Lanes[lane], setup.candyHeight, z);
                if (avoidBarrels && NearBarrel(tile, at, setup.barrelRadius + 0.5f)) continue;
                var candy = TakeCandy(tile.root);
                candy.t.localPosition = at;
                candy.y = at.y;
                candy.t.localScale = Vector3.one * setup.candyScale;
                tile.candies.Add(candy);
            }
        }

        private static bool NearBarrel(Tile tile, Vector3 at, float within)
        {
            foreach (var b in tile.barrels)
            {
                var p = b.t.localPosition;
                float dx = p.x - at.x, dz = p.z - at.z;
                if (dx * dx + dz * dz < within * within) return true;
            }
            return false;
        }

        private void PlaceBarrel(Tile tile, float x, float z)
        {
            Barrel barrel;
            if (spareBarrels.Count > 0) barrel = spareBarrels.Pop();
            else
            {
                barrel = new Barrel();
                barrel.go = new GameObject("Barrel");
                barrel.t = barrel.go.transform;
                var look = new GameObject("Look");
                look.transform.SetParent(barrel.t, false);
                look.transform.localScale = setup.barrelScale;
                look.AddComponent<MeshFilter>().sharedMesh = setup.barrelMesh;
                var r = look.AddComponent<MeshRenderer>();
                r.sharedMaterials = setup.barrelMaterials;
                var capsule = barrel.go.AddComponent<CapsuleCollider>();
                capsule.radius = setup.barrelRadius;
                capsule.height = Mathf.Max(setup.barrelHeight, setup.barrelRadius * 2f);
                capsule.center = new Vector3(0f, setup.barrelHeight * 0.5f, 0f);
                // Candies piled on top: a barrel of candies (user: "Fill the obstacle barrel with candies").
                for (int i = 0; i < setup.candiesOnBarrel; i++)
                {
                    var top = TakeCandy(barrel.t);
                    barrel.tops.Add(top);
                }
            }
            barrel.go.SetActive(true);
            barrel.t.SetParent(tile.root, false);
            barrel.t.localPosition = new Vector3(x, 0f, z);
            barrel.t.localRotation = Quaternion.Euler(0f, Rand * 360f, 0f);
            barrel.t.localScale = Vector3.one;
            barrel.bumped = false;
            for (int i = 0; i < barrel.tops.Count; i++)
            {
                var top = barrel.tops[i];
                if (top.t.parent != barrel.t) top.t.SetParent(barrel.t, false);
                top.go.SetActive(true);
                Dress(top);
                float a = i * Mathf.PI * 2f / Mathf.Max(1, barrel.tops.Count) + Rand;
                top.t.localPosition = new Vector3(Mathf.Cos(a) * setup.barrelRadius * 0.35f, setup.barrelHeight + 0.06f, Mathf.Sin(a) * setup.barrelRadius * 0.35f);
                top.t.localRotation = Quaternion.Euler(Rand * 40f - 20f, Rand * 360f, Rand * 40f - 20f);
                top.t.localScale = Vector3.one * setup.candyScale * 0.9f;
            }
            tile.barrels.Add(barrel);
        }

        private Piece TakeCandy(Transform parent)
        {
            Piece piece;
            if (spareCandies.Count > 0) piece = spareCandies.Pop();
            else
            {
                piece = new Piece();
                piece.go = new GameObject("Candy");
                piece.t = piece.go.transform;
                piece.filter = piece.go.AddComponent<MeshFilter>();
                piece.renderer = piece.go.AddComponent<MeshRenderer>();
                piece.renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            piece.t.SetParent(parent, false);
            piece.go.SetActive(true);
            piece.spin = Rand * 360f;
            Dress(piece);
            return piece;
        }

        // One of the 6 candies' looks, at random.
        private void Dress(Piece piece)
        {
            if (setup.candies == null || setup.candies.Length == 0) return;
            var look = setup.candies[random.Next(0, setup.candies.Length)];
            piece.filter.sharedMesh = look.mesh;
            piece.renderer.sharedMaterials = look.materials;
        }

        private void PutAway(Piece piece)
        {
            piece.go.SetActive(false);
            piece.t.SetParent(transform, false);
            spareCandies.Push(piece);
        }

        private void PutAway(Barrel barrel)
        {
            barrel.go.SetActive(false);
            barrel.t.SetParent(transform, false);
            spareBarrels.Push(barrel);
        }

        // ---------- the player and the giant ----------

        /// <summary>Candies within Pick Radius of the player (road space, across the floor) are picked: how many.</summary>
        public int Pick(Vector3 local)
        {
            int picked = 0;
            float r2 = setup.pickRadius * setup.pickRadius;
            foreach (var tile in tiles)
            {
                if (local.z < tile.start - 1f || local.z > tile.start + setup.tileLength + 1f) continue;
                for (int i = tile.candies.Count - 1; i >= 0; i--)
                {
                    var candy = tile.candies[i];
                    var p = tile.root.localPosition + candy.t.localPosition;
                    float dx = p.x - local.x, dz = p.z - local.z;
                    if (dx * dx + dz * dz > r2) continue;
                    tile.candies.RemoveAt(i);
                    PutAway(candy);
                    picked++;
                }
            }
            return picked;
        }

        /// <summary>A barrel the player just ran into (touching it, once a barrel): its spot (world), or null.</summary>
        public Vector3? Bumped(Vector3 local)
        {
            float reach = setup.barrelRadius + setup.bodyRadius + 0.08f;
            foreach (var tile in tiles)
            {
                if (local.z < tile.start - 1.5f || local.z > tile.start + setup.tileLength + 1.5f) continue;
                foreach (var barrel in tile.barrels)
                {
                    if (barrel.bumped) continue;
                    var p = tile.root.localPosition + barrel.t.localPosition;
                    float dx = p.x - local.x, dz = p.z - local.z;
                    if (dx * dx + dz * dz > reach * reach) continue;
                    barrel.bumped = true;
                    return barrel.t.position;
                }
            }
            return null;
        }

        /// <summary>
        /// The giant hopped from a to b (world): every barrel within reach of that line is eaten. Its candies fly to
        /// the mouth. Returns how many.
        /// </summary>
        public int Eat(Vector3 a, Vector3 b, float reach, Transform mouth)
        {
            var la = transform.InverseTransformPoint(a);
            var lb = transform.InverseTransformPoint(b);
            int eaten = 0;
            foreach (var tile in tiles)
            {
                if (Mathf.Max(la.z, lb.z) + reach < tile.start || Mathf.Min(la.z, lb.z) - reach > tile.start + setup.tileLength) continue;
                for (int i = tile.barrels.Count - 1; i >= 0; i--)
                {
                    var barrel = tile.barrels[i];
                    var p = tile.root.localPosition + barrel.t.localPosition;
                    if (DistanceToLine(new Vector2(p.x, p.z), new Vector2(la.x, la.z), new Vector2(lb.x, lb.z)) > reach) continue;
                    tile.barrels.RemoveAt(i);
                    foreach (var top in barrel.tops)
                    {
                        // Off the barrel and into the air (the barrel takes it back when it comes out of the pool again).
                        var piece = TakeCandy(transform);
                        piece.filter.sharedMesh = top.filter.sharedMesh;
                        piece.renderer.sharedMaterials = top.renderer.sharedMaterials;
                        piece.t.position = top.t.position;
                        piece.t.localScale = top.t.lossyScale;
                        flyers.Add(new Flyer { piece = piece, from = top.t.position, to = mouth, start = Time.time + UnityEngine.Random.value * 0.12f });
                    }
                    PutAway(barrel);
                    eaten++;
                }
            }
            return eaten;
        }

        private static float DistanceToLine(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float t = ab.sqrMagnitude > 0.0001f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
            return Vector2.Distance(p, a + ab * t);
        }

        private void Fly(float now)
        {
            for (int i = flyers.Count - 1; i >= 0; i--)
            {
                var f = flyers[i];
                float u = Mathf.Clamp01((now - f.start) / FlySeconds);
                if (f.to == null || u >= 1f)
                {
                    flyers.RemoveAt(i);
                    PutAway(f.piece);
                    continue;
                }
                var p = Vector3.Lerp(f.from, f.to.position, u * u);
                p.y += Mathf.Sin(u * Mathf.PI) * 0.8f;
                f.piece.t.position = p;
                f.piece.t.localScale = Vector3.one * Mathf.Lerp(setup.candyScale * 0.9f, setup.candyScale * 0.3f, u);
            }
        }

        /// <summary>
        /// The ground shakes from a landing at <paramref name="world"/>: every piece bounces, later and less further
        /// away (a wave at Shake Wave Speed). Strength 0 to 1 (1 = Shake Height).
        /// </summary>
        public void Shake(Vector3 world, float strength)
        {
            if (strength <= 0f) return;
            float at = transform.InverseTransformPoint(world).z;
            foreach (var tile in tiles)
            {
                float d = Mathf.Abs(tile.start + setup.tileLength * 0.5f - at);
                tile.shakeAt = Time.time + d / Mathf.Max(1f, setup.shakeWaveSpeed);
                tile.shake = setup.shakeHeight * strength / (1f + d / 25f);
            }
        }

        /// <summary>The road's lights: green (0, the giant far) to red (1, right behind).</summary>
        public void SetColour(float dangerNow)
        {
            danger = Mathf.Clamp01(dangerNow);
            if (lightsMaterial == null) return;
            var c = Color.Lerp(setup.safeColour, setup.dangerColour, danger);
            if (lightsMaterial.HasProperty("_BaseColor")) lightsMaterial.SetColor("_BaseColor", c);
            if (lightsMaterial.HasProperty("_Color")) lightsMaterial.SetColor("_Color", c);
            if (lightsMaterial.HasProperty("_EmissionColor")) lightsMaterial.SetColor("_EmissionColor", c);
        }

        // ---------- meshes ----------

        // A slab: the top at y 0, thick, with its sides (seen from above at the edges).
        private static Mesh FloorMesh(float width, float length)
        {
            float w = width * 0.5f, t = 0.3f;
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var uv = new List<Vector2>();
            var tris = new List<int>();
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, Vector2 size)
            {
                int i = v.Count;
                v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                for (int k = 0; k < 4; k++) n.Add(normal);
                uv.Add(new Vector2(0f, 0f)); uv.Add(new Vector2(0f, size.y)); uv.Add(new Vector2(size.x, size.y)); uv.Add(new Vector2(size.x, 0f));
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
                tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
            }
            Quad(new Vector3(-w, 0f, 0f), new Vector3(-w, 0f, length), new Vector3(w, 0f, length), new Vector3(w, 0f, 0f), Vector3.up, new Vector2(width * 0.5f, length * 0.5f));
            Quad(new Vector3(-w, -t, 0f), new Vector3(-w, -t, length), new Vector3(-w, 0f, length), new Vector3(-w, 0f, 0f), Vector3.left, new Vector2(t, length * 0.5f));
            Quad(new Vector3(w, 0f, 0f), new Vector3(w, 0f, length), new Vector3(w, -t, length), new Vector3(w, -t, 0f), Vector3.right, new Vector2(t, length * 0.5f));
            var mesh = new Mesh { name = "Back Road Floor" };
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        // The green lights on the floor: an edge line each side, runway dots along them every 1.5 m, and faint dashes
        // between the 3 lanes. Flat (no particles: user, "with less particles").
        private static Mesh LightsMesh(float width, float length)
        {
            float w = width * 0.5f;
            var v = new List<Vector3>();
            var tris = new List<int>();
            const float y = 0.012f;
            void Rect(float x0, float x1, float z0, float z1)
            {
                int i = v.Count;
                v.Add(new Vector3(x0, y, z0)); v.Add(new Vector3(x0, y, z1)); v.Add(new Vector3(x1, y, z1)); v.Add(new Vector3(x1, y, z0));
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
                tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
            }
            void Dot(float x, float z, float r)
            {
                int c = v.Count;
                v.Add(new Vector3(x, y + 0.002f, z));
                const int sides = 8;
                for (int k = 0; k < sides; k++)
                {
                    float a = k * Mathf.PI * 2f / sides;
                    v.Add(new Vector3(x + Mathf.Cos(a) * r, y + 0.002f, z + Mathf.Sin(a) * r));
                }
                for (int k = 0; k < sides; k++)
                {
                    tris.Add(c);
                    tris.Add(c + 1 + (k + 1) % sides);
                    tris.Add(c + 1 + k);
                }
            }
            // Edge lines.
            Rect(-w + 0.04f, -w + 0.12f, 0f, length);
            Rect(w - 0.12f, w - 0.04f, 0f, length);
            // Runway dots inside the lines.
            for (float z = 0.75f; z < length; z += 1.5f)
            {
                Dot(-w + 0.32f, z, 0.07f);
                Dot(w - 0.32f, z, 0.07f);
            }
            // Lane dashes.
            for (float z = 0.3f; z < length; z += 2.4f)
            {
                Rect(-0.82f, -0.78f, z, z + 1f);
                Rect(0.78f, 0.82f, z, z + 1f);
            }
            var mesh = new Mesh { name = "Back Road Lights" };
            mesh.SetVertices(v);
            var n = new Vector3[v.Count];
            for (int i = 0; i < n.Length; i++) n[i] = Vector3.up;
            mesh.normals = n;
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
