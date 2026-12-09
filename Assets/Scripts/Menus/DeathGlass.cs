using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Game.Menus
{
    /// <summary>
    /// The glass-break death (user 2026-12-09, the back road runner: "a few seconds after the hee hee, the view freezes, the
    /// frozen picture cracks like glass, and the pieces fall away as the new run starts underneath"). Only after Next()
    /// (the runner's catch calls it); every other death stays as it was.
    /// 1. Freeze After seconds after the HEE HEE (Game Over Hold's Shown), one picture of the view is rendered from the head
    ///    (a camera of its own, not the headset's, so it works in VR) and shown on a pane in front of the eyes that follows
    ///    the head, drawn over everything. The game goes on under it unchanged (the black, the restart). While the pane
    ///    covers the view the head camera's post-processing is off (the picture already has it; twice made it darker).
    /// 2. It cracks: from a spot near the middle, jagged cracks run out and part rings form round it (glass hit sound),
    ///    then a second wave runs to the edges, then a few small cracks more every Creak Every seconds (ticks); each piece
    ///    shifts and shades a little as its cracks reach it, so the picture breaks at the seams.
    /// 3. When the new run is there (Game Over Hold lifts its black, which then goes at once), the pieces fall away into
    ///    the world with a spin and bright glass edges (glass break sound) and fade, and the new run shows between them.
    /// Settings: Assets/Resources/Death Glass Settings (Tools > 429 Game > Runner > Set Up Glass Break Death); untick On
    /// there (or Tools > 429 Game > Runner > Glass Break Death Off) for the plain HEE HEE and black.
    /// </summary>
    public class DeathGlass : MonoBehaviour
    {
        private const float ArmedFor = 20f;
        private static float armedUntil = -1f;
        private static DeathGlass live;

        // ---------- read-outs for tests (unscaled seconds) ----------
        public static string Why { get; private set; }
        public static float ShownAt { get; private set; } = -1f;
        public static float FrozeAt { get; private set; } = -1f;
        public static float CrackAt { get; private set; } = -1f;
        public static float SecondCrackAt { get; private set; } = -1f;
        public static float LiftedAt { get; private set; } = -1f;
        public static float FallAt { get; private set; } = -1f;
        public static float DoneAt { get; private set; } = -1f;
        public static float CaptureMs { get; private set; }
        public static float FreezeFrameMs { get; private set; }
        public static float FramesBeforeMs { get; private set; }
        public static int Pieces { get; private set; }
        public static int Cracks { get; private set; }
        public static int Creaks { get; private set; }
        public static Vector2Int PictureSize { get; private set; }
        public static string Now => live != null ? live.step.ToString() : "Off";

        /// <summary>The next HEE HEE (within 20 s) breaks like glass. Does nothing when the settings are missing or off.</summary>
        public static void Next(string why)
        {
            var s = DeathGlassSettings.Instance;
            if (s == null || !s.On) return;
            armedUntil = Time.unscaledTime + ArmedFor;
            Why = why;
            if (live == null) live = new GameObject("Death_Glass").AddComponent<DeathGlass>();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            armedUntil = -1f;
            live = null;
            Why = null;
            ShownAt = FrozeAt = CrackAt = SecondCrackAt = LiftedAt = FallAt = DoneAt = -1f;
            CaptureMs = FreezeFrameMs = FramesBeforeMs = 0f;
            Pieces = Cracks = Creaks = 0;
            PictureSize = Vector2Int.zero;
        }

        private enum Step
        {
            Off,
            Waiting,
            Frozen,
            Falling,
        }

        private Step step;
        private DeathGlassSettings set;
        private bool lifted;
        private readonly float[] recentFrames = new float[10];
        private int recentAt;
        private bool measureNext;

        private void OnEnable()
        {
            GameOverHold.Shown += OnShown;
            GameOverHold.Lifting += OnLifting;
        }

        private void OnDisable()
        {
            GameOverHold.Shown -= OnShown;
            GameOverHold.Lifting -= OnLifting;
        }

        private void OnDestroy()
        {
            Clear();
            if (live == this) live = null;
        }

        private void OnShown()
        {
            if (armedUntil < 0f || Time.unscaledTime > armedUntil) return;
            armedUntil = -1f;
            set = DeathGlassSettings.Instance;
            if (set == null || !set.On) return;
            Clear();
            ShownAt = Time.unscaledTime;
            FrozeAt = CrackAt = SecondCrackAt = LiftedAt = FallAt = DoneAt = -1f;
            Creaks = 0;
            lifted = false;
            step = Step.Waiting;
        }

        private void OnLifting()
        {
            if (step == Step.Off) return;
            lifted = true;
            LiftedAt = Time.unscaledTime;
            // The black went before the picture froze (a very quick restart): no glass this time.
            if (step == Step.Waiting) step = Step.Off;
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            float dt = Time.unscaledDeltaTime;
            if (measureNext)
            {
                measureNext = false;
                FreezeFrameMs = dt * 1000f;
            }
            recentFrames[recentAt++ % recentFrames.Length] = dt;

            switch (step)
            {
                case Step.Waiting:
                    if (now >= ShownAt + set.FreezeAfter) Freeze(now);
                    break;
                case Step.Frozen:
                    // Something else turned the camera's post-processing back on: keep it off while the pane covers all.
                    if (postData != null && postData.renderPostProcessing) postData.renderPostProcessing = false;
                    Crack(now);
                    bool cracked = now >= firstCrackDone;
                    if ((lifted && cracked) || now >= FrozeAt + set.MostHold) Fall(now);
                    break;
                case Step.Falling:
                    GameOverHold.LiftAtOnce = false;
                    Drop(now);
                    break;
            }
        }

        // ---------- 1. the freeze ----------

        private Transform root;
        private RenderTexture picture;
        private Material shardMat, lineMat;
        private Mesh shardMesh, lineMesh, rimMesh;
        private AudioSource voice;
        private UniversalAdditionalCameraData postData;
        private bool postWas;
        private float halfW, halfH, depth, reach;
        private Vector2 impact;

        private void Freeze(float now)
        {
            var cam = Camera.main;
            var look = set.Material;
            if (cam == null || look == null)
            {
                if (look == null) Debug.LogWarning("[Death Glass] No Death Glass material: run Tools > 429 Game > Runner > Set Up Glass Break Death.");
                step = Step.Off;
                return;
            }

            float before = 0f;
            foreach (var f in recentFrames) before += f;
            FramesBeforeMs = before / recentFrames.Length * 1000f;

            float tanH = Mathf.Tan(0.5f * set.ViewHeight * Mathf.Deg2Rad);
            float tanW = Mathf.Tan(0.5f * set.ViewWidth * Mathf.Deg2Rad);
            depth = set.Distance;
            halfH = depth * tanH;
            halfW = depth * tanW;
            int w = set.PictureWidth;
            int h = Mathf.Max(64, Mathf.RoundToInt(w * tanH / tanW));

            var watch = System.Diagnostics.Stopwatch.StartNew();
            picture = Capture(cam, w, h, set.ViewHeight, tanW / tanH);
            CaptureMs = (float)watch.Elapsed.TotalMilliseconds;
            measureNext = true;
            PictureSize = new Vector2Int(w, h);
            if (picture == null)
            {
                step = Step.Off;
                return;
            }

            root = new GameObject("Death_Glass_Pane").transform;
            root.SetParent(cam.transform, false);
            root.localPosition = Vector3.zero;
            root.localRotation = Quaternion.identity;
            int layer = (cam.cullingMask & 1) != 0 ? 0 : FirstLayer(cam.cullingMask);

            shardMat = new Material(look) { name = "Death Glass (picture)", mainTexture = picture };
            shardMat.renderQueue = look.shader.renderQueue;
            lineMat = new Material(look) { name = "Death Glass (cracks)", mainTexture = null };
            lineMat.renderQueue = shardMat.renderQueue + 1;
            shardMesh = MakePart("Pieces", shardMat, layer);
            lineMesh = MakePart("Cracks", lineMat, layer);
            rimMesh = MakePart("Edges", lineMat, layer);

            FrozeAt = now;
            BuildPattern();
            WriteShards(now, false);
            WriteLines(now);
            if (voice == null)
            {
                voice = gameObject.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                voice.spatialBlend = 0f;
                voice.ignoreListenerPause = true;
            }

            // The picture already has the camera's post-processing; drawn through it again it came out darker and bluer
            // (measured 0.149 against 0.173). The pane covers the whole view, so the camera does without it till the fall.
            postData = cam.GetUniversalAdditionalCameraData();
            if (postData != null)
            {
                postWas = postData.renderPostProcessing;
                postData.renderPostProcessing = false;
            }

            // Game Over Hold's black goes at once when the new run comes: these pieces are what fades.
            GameOverHold.LiftAtOnce = true;
            step = Step.Frozen;
        }

        private void PostBack()
        {
            if (postData != null) postData.renderPostProcessing = postWas;
            postData = null;
        }

        private static int FirstLayer(int mask)
        {
            for (int i = 0; i < 32; i++)
                if ((mask & (1 << i)) != 0) return i;
            return 0;
        }

        private Mesh MakePart(string name, Material mat, int layer)
        {
            var go = new GameObject(name);
            go.layer = layer;
            go.transform.SetParent(root, false);
            var mesh = new Mesh { name = "Death Glass " + name };
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            r.allowOcclusionWhenDynamic = false;
            return mesh;
        }

        // One picture of what the head sees (the dying look and the HEE HEE words too), from a camera of its own that
        // copies the game's camera: not an XR camera, so the headset's own render is left alone.
        private static RenderTexture Capture(Camera main, int w, int h, float fov, float aspect)
        {
            var go = new GameObject("Death_Glass_Camera");
            var cam = go.AddComponent<Camera>();
            cam.enabled = false;
            cam.CopyFrom(main);
            cam.targetTexture = null;
            cam.usePhysicalProperties = false;
            cam.ResetWorldToCameraMatrix();
            cam.ResetProjectionMatrix();
            go.transform.SetPositionAndRotation(main.transform.position, main.transform.rotation);
            cam.fieldOfView = fov;
            cam.aspect = aspect;
            cam.allowMSAA = false;
            var from = main.GetUniversalAdditionalCameraData();
            var to = cam.GetUniversalAdditionalCameraData();
            if (from != null && to != null)
            {
                to.renderPostProcessing = from.renderPostProcessing;
                to.volumeLayerMask = from.volumeLayerMask;
                to.renderShadows = from.renderShadows;
                to.antialiasing = AntialiasingMode.None;
                to.allowXRRendering = false;
            }

            var desc = new RenderTextureDescriptor(w, h, RenderTextureFormat.ARGB32, 24) { sRGB = true, msaaSamples = 1 };
            var work = RenderTexture.GetTemporary(desc);
            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = work };
            if (RenderPipeline.SupportsRenderRequest(cam, request)) RenderPipeline.SubmitRenderRequest(cam, request);
            else
            {
                cam.targetTexture = work;
                cam.Render();
                cam.targetTexture = null;
            }

            // Kept without its depth buffer.
            var keep = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
            {
                name = "Death Glass Picture",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                antiAliasing = 1,
            };
            keep.Create();
            if (SystemInfo.copyTextureSupport != CopyTextureSupport.None) Graphics.CopyTexture(work, keep);
            else Graphics.Blit(work, keep);
            RenderTexture.ReleaseTemporary(work);
            Destroy(go);
            return keep;
        }

        // ---------- 2. the cracks ----------

        private class Shard
        {
            public Vector3 centre;          // on the pane, in the pane's space
            public Vector3[] corners;       // from the centre
            public Vector2[] uvs;           // centre first, then the corners
            public float cracksAt;          // its cracks have reached it: it shifts a little
            public Vector3 nudge;
            public Quaternion tilt;
            public byte shade;
            public float fallDelay;
            public Vector3 velocity;
            public Vector3 spinAxis;
            public float spinSpeed;
        }

        private struct Seg
        {
            public Vector2 a, b;
            public float from, to;          // metres along the crack where a and b are
        }

        private class Line
        {
            public Seg[] segs;
            public float start, speed;      // grows from its start at speed
            public float width;
            public byte alpha;
        }

        private readonly List<Shard> shards = new();
        private readonly List<Line> lines = new();
        private readonly Dictionary<long, List<Vector2>> paths = new();
        private readonly List<float> creakTimes = new();
        private int creaksHeard;
        private float firstCrackDone, secondCrackStart;
        private bool firstCrackHeard, secondCrackHeard;

        private void BuildPattern()
        {
            shards.Clear();
            lines.Clear();
            paths.Clear();
            creakTimes.Clear();
            creaksHeard = 0;
            int n = set.Rays, m = set.Rings;
            impact = new Vector2(Random.Range(-0.15f, 0.15f) * halfW, Random.Range(-0.12f, 0.12f) * halfH);
            reach = 0f;
            foreach (var c in new[] { new Vector2(halfW, halfH), new Vector2(-halfW, halfH), new Vector2(halfW, -halfH), new Vector2(-halfW, -halfH) })
                reach = Mathf.Max(reach, (c - impact).magnitude);
            reach *= 1.08f;

            // Points: rays out from the impact, rings round it (the last ring past every corner).
            var p = new Vector2[n, m + 1];
            float turn = Random.Range(0f, Mathf.PI * 2f);
            for (int i = 0; i < n; i++)
            {
                float angle = turn + (i + Random.Range(-0.35f, 0.35f)) * Mathf.PI * 2f / n;
                var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                p[i, 0] = impact;
                for (int j = 1; j <= m; j++)
                {
                    float r = j == m ? reach * 1.1f : reach * Mathf.Pow((float)j / m, 1.4f) * Random.Range(0.82f, 1.18f);
                    // Keep the rings in order along each ray.
                    float inner = j > 1 ? (p[i, j - 1] - impact).magnitude + 0.02f * depth : 0.02f * depth;
                    p[i, j] = impact + dir * Mathf.Max(r, inner);
                }
            }

            float t1 = FrozeAt + set.CrackAfter;
            secondCrackStart = t1 + set.SecondCrackAfter;
            float speed = Mathf.Max(0.5f, set.CrackSpeed) * depth;
            const int firstRings = 3;

            // When each ray's crack reaches each ring: the first wave runs to ring 3, the second on from there.
            var arrive = new float[n, m + 1];
            for (int i = 0; i < n; i++)
            {
                arrive[i, 0] = t1;
                float along = 0f, toSecond = 0f;
                for (int j = 1; j <= m; j++)
                {
                    along += (p[i, j] - p[i, j - 1]).magnitude;
                    if (j == firstRings) toSecond = along;
                    arrive[i, j] = j <= firstRings ? t1 + along / speed : secondCrackStart + (along - toSecond) / speed;
                }
            }

            float wide = set.LineWidth * depth;
            for (int i = 0; i < n; i++)
            {
                int k = (i + 1) % n;
                for (int j = 0; j < m; j++)
                {
                    // Along the ray (on from ring 3 with the second wave).
                    float rayAt = j == firstRings ? secondCrackStart : arrive[i, j];
                    AddLine(Path(i, j, p, i, j + 1, n, m), rayAt, speed, wide * (j < firstRings ? 1.15f : 0.9f));
                    // Round the ring, from the end the cracks reach first (not all of it: glass rings don't close).
                    int ring = j + 1;
                    if (ring < m && (ring == 1 || Random.value < set.RingLinesShown))
                    {
                        bool fromI = arrive[i, ring] <= arrive[k, ring];
                        var path = fromI ? Path(i, ring, p, k, ring, n, m) : Path(k, ring, p, i, ring, n, m);
                        float at = Mathf.Min(arrive[i, ring], arrive[k, ring]) + 0.04f + 0.05f * ring;
                        AddLine(path, at, speed * 0.8f, wide * 0.85f);
                    }

                    // The pieces between these two rays and these two rings.
                    if (j == 0)
                    {
                        AddShard(Polygon(p, n, m, (i, 0), (i, 1), (k, 1)), Mathf.Max(arrive[i, 1], arrive[k, 1]));
                        continue;
                    }
                    float cracksAt = Mathf.Max(arrive[i, j + 1], arrive[k, j + 1]);
                    if (j >= 2 && Random.value < set.SplitShare)
                    {
                        float at = Mathf.Max(arrive[i, j], secondCrackStart) + 0.08f;
                        AddLine(Path(i, j, p, k, j + 1, n, m), at, speed * 0.8f, wide * 0.8f);
                        AddShard(Polygon(p, n, m, (i, j), (i, j + 1), (k, j + 1)), cracksAt);
                        AddShard(Polygon(p, n, m, (i, j), (k, j + 1), (k, j)), cracksAt);
                    }
                    else AddShard(Polygon(p, n, m, (i, j), (i, j + 1), (k, j + 1), (k, j)), cracksAt);
                }
            }

            firstCrackDone = t1;
            foreach (var l in lines)
                if (l.start < secondCrackStart - 0.001f) firstCrackDone = Mathf.Max(firstCrackDone, l.start + Length(l) / l.speed);

            // Small cracks round the impact, with the first hit.
            for (int c = 0; c < 12; c++)
            {
                var from = impact + Random.insideUnitCircle * (0.06f * depth);
                var to = from + Random.insideUnitCircle.normalized * Random.Range(0.02f, 0.08f) * depth;
                AddLine(Jagged(from, to), t1 + Random.Range(0f, 0.12f), speed * 0.5f, wide * 0.6f);
            }

            // The creaks: while it waits, every Creak Every seconds a few cracks branch off the ones there.
            int drawn = lines.Count;
            for (int c = 0; c < 8 && set.CreakLines > 0; c++)
            {
                float at = secondCrackStart + set.CreakEvery * (c + 1);
                creakTimes.Add(at);
                for (int b = 0; b < set.CreakLines; b++)
                {
                    var host = lines[Random.Range(0, drawn)];
                    if (host.segs.Length == 0) continue;
                    var seg = host.segs[Random.Range(0, host.segs.Length)];
                    var from = Vector2.Lerp(seg.a, seg.b, Random.value);
                    var along = (seg.b - seg.a).normalized;
                    float bend = Random.Range(25f, 65f) * (Random.value < 0.5f ? -1f : 1f) * Mathf.Deg2Rad;
                    var dir = new Vector2(along.x * Mathf.Cos(bend) - along.y * Mathf.Sin(bend), along.x * Mathf.Sin(bend) + along.y * Mathf.Cos(bend));
                    var to = from + dir * Random.Range(0.05f, 0.22f) * depth;
                    AddLine(Jagged(from, to), at + Random.Range(0f, 0.25f), speed * 0.35f, wide * 0.7f);
                }
            }
            Pieces = shards.Count;
            Cracks = lines.Count;
        }

        // A crack between two points, the same jagged way for both pieces beside it and for its line.
        private List<Vector2> Path(int ia, int ja, Vector2[,] p, int ib, int jb, int n, int m)
        {
            int idA = ja == 0 ? 0 : 1 + ia * (m + 1) + ja;
            int idB = jb == 0 ? 0 : 1 + ib * (m + 1) + jb;
            long key = (long)idA * 1000003L + idB;
            if (paths.TryGetValue(key, out var path)) return path;
            long back = (long)idB * 1000003L + idA;
            if (paths.TryGetValue(back, out var other))
            {
                var turned = new List<Vector2>(other);
                turned.Reverse();
                paths[key] = turned;
                return turned;
            }
            path = Jagged(p[ia, ja], p[ib, jb]);
            paths[key] = path;
            return path;
        }

        private List<Vector2> Jagged(Vector2 a, Vector2 b)
        {
            var d = b - a;
            float len = d.magnitude;
            int parts = Mathf.Clamp(Mathf.RoundToInt(len / (0.1f * depth)), 2, 7);
            var side = len > 1e-6f ? new Vector2(-d.y, d.x) / len : Vector2.zero;
            var list = new List<Vector2>(parts + 1) { a };
            float most = Mathf.Min(set.Jagged * len, 0.018f * depth);
            for (int s = 1; s < parts; s++)
            {
                float t = (s + Random.Range(-0.25f, 0.25f)) / parts;
                list.Add(a + d * t + side * (Random.Range(-1f, 1f) * most));
            }
            list.Add(b);
            return list;
        }

        private List<Vector2> Polygon(Vector2[,] p, int n, int m, params (int i, int j)[] corners)
        {
            var poly = new List<Vector2>();
            for (int c = 0; c < corners.Length; c++)
            {
                var from = corners[c];
                var to = corners[(c + 1) % corners.Length];
                var path = Path(from.i, from.j, p, to.i, to.j, n, m);
                for (int s = 0; s < path.Count - 1; s++) poly.Add(path[s]);
            }
            return poly;
        }

        private static float Length(Line l) => l.segs.Length > 0 ? l.segs[l.segs.Length - 1].to : 0f;

        private void AddLine(List<Vector2> path, float start, float speed, float width)
        {
            // Only the parts on the pane.
            var segs = new List<Seg>(path.Count);
            float along = 0f;
            for (int s = 0; s < path.Count - 1; s++)
            {
                var a = path[s];
                var b = path[s + 1];
                float len = (b - a).magnitude;
                if (ClipToPane(ref a, ref b, out float t0, out float t1))
                    segs.Add(new Seg { a = a, b = b, from = along + t0 * len, to = along + t1 * len });
                along += len;
            }
            if (segs.Count == 0) return;
            lines.Add(new Line
            {
                segs = segs.ToArray(),
                start = start,
                speed = Mathf.Max(0.05f, speed),
                width = width * Random.Range(0.8f, 1.2f),
                alpha = (byte)Mathf.RoundToInt(255f * set.LineColour.a * Random.Range(0.55f, 1f)),
            });
        }

        // Liang-Barsky against the pane; t0, t1 = the kept part of the old a..b.
        private bool ClipToPane(ref Vector2 a, ref Vector2 b, out float t0, out float t1)
        {
            t0 = 0f;
            t1 = 1f;
            var d = b - a;
            float[] pp = { -d.x, d.x, -d.y, d.y };
            float[] qq = { a.x + halfW, halfW - a.x, a.y + halfH, halfH - a.y };
            for (int i = 0; i < 4; i++)
            {
                if (Mathf.Abs(pp[i]) < 1e-6f)
                {
                    if (qq[i] < 0f) return false;
                    continue;
                }
                float r = qq[i] / pp[i];
                if (pp[i] < 0f) t0 = Mathf.Max(t0, r);
                else t1 = Mathf.Min(t1, r);
                if (t0 > t1) return false;
            }
            var from = a;
            a = from + d * t0;
            b = from + d * t1;
            return (b - a).sqrMagnitude > 1e-8f;
        }

        private void AddShard(List<Vector2> polygon, float cracksAt)
        {
            var poly = ClipPolygon(polygon);
            if (poly.Count < 3) return;
            float area = 0f;
            var c = Vector2.zero;
            for (int i = 0; i < poly.Count; i++)
            {
                var a = poly[i];
                var b = poly[(i + 1) % poly.Count];
                float cross = a.x * b.y - b.x * a.y;
                area += cross;
                c += (a + b) * cross;
            }
            if (Mathf.Abs(area) < 1e-6f) return;
            c /= 3f * area;

            var s = new Shard
            {
                centre = new Vector3(c.x, c.y, depth),
                corners = new Vector3[poly.Count],
                uvs = new Vector2[poly.Count + 1],
                cracksAt = cracksAt,
            };
            s.uvs[0] = Uv(c);
            for (int i = 0; i < poly.Count; i++)
            {
                s.corners[i] = new Vector3(poly[i].x - c.x, poly[i].y - c.y, 0f);
                s.uvs[i + 1] = Uv(poly[i]);
            }
            // Cracked: a few millimetres off its old place, a little tilted and shaded (the picture breaks at the seams).
            var off = Random.insideUnitCircle.normalized * Random.Range(0.0025f, 0.007f) * depth;
            s.nudge = new Vector3(off.x, off.y, Random.Range(-0.006f, 0.006f) * depth);
            s.tilt = Quaternion.Euler(Random.Range(-0.8f, 0.8f), Random.Range(-0.8f, 0.8f), Random.Range(-0.6f, 0.6f));
            s.shade = (byte)Random.Range(200, 256);

            // The fall: near the break first; away from the eyes, out from the break, a little up; a spin.
            float far = Mathf.Clamp01((c - impact).magnitude / reach);
            s.fallDelay = set.FallSpread * far + Random.Range(0f, 0.06f);
            var outDir = (c - impact).sqrMagnitude > 1e-6f ? (c - impact).normalized : Random.insideUnitCircle.normalized;
            float outSpeed = Random.Range(set.PushOut.x, set.PushOut.y);
            s.velocity = new Vector3(outDir.x * outSpeed, outDir.y * outSpeed + Random.Range(0f, 0.5f), Random.Range(set.PushAway.x, set.PushAway.y));
            s.spinAxis = Random.onUnitSphere;
            s.spinSpeed = Random.Range(set.Spin.x, set.Spin.y);
            shards.Add(s);
        }

        private Vector2 Uv(Vector2 onPane) => new(0.5f + 0.5f * onPane.x / halfW, 0.5f + 0.5f * onPane.y / halfH);

        // Sutherland-Hodgman against the pane's 4 sides.
        private List<Vector2> ClipPolygon(List<Vector2> poly)
        {
            poly = ClipSide(poly, v => v.x >= -halfW, (a, b) => Cut(a, b, (-halfW - a.x) / (b.x - a.x)));
            poly = ClipSide(poly, v => v.x <= halfW, (a, b) => Cut(a, b, (halfW - a.x) / (b.x - a.x)));
            poly = ClipSide(poly, v => v.y >= -halfH, (a, b) => Cut(a, b, (-halfH - a.y) / (b.y - a.y)));
            poly = ClipSide(poly, v => v.y <= halfH, (a, b) => Cut(a, b, (halfH - a.y) / (b.y - a.y)));
            return poly;
        }

        private static Vector2 Cut(Vector2 a, Vector2 b, float t) => a + (b - a) * t;

        private static List<Vector2> ClipSide(List<Vector2> poly, System.Func<Vector2, bool> inside, System.Func<Vector2, Vector2, Vector2> cut)
        {
            var result = new List<Vector2>(poly.Count + 2);
            for (int i = 0; i < poly.Count; i++)
            {
                var a = poly[i];
                var b = poly[(i + 1) % poly.Count];
                bool ina = inside(a), inb = inside(b);
                if (ina) result.Add(a);
                if (ina != inb) result.Add(cut(a, b));
            }
            return result;
        }

        private void Crack(float now)
        {
            if (!firstCrackHeard && now >= FrozeAt + set.CrackAfter)
            {
                firstCrackHeard = true;
                CrackAt = now;
                Play(set.CrackSounds, set.CrackVolume);
            }
            if (!secondCrackHeard && now >= secondCrackStart)
            {
                secondCrackHeard = true;
                SecondCrackAt = now;
                Play(set.CrackSounds, set.SecondCrackVolume);
            }
            while (creaksHeard < creakTimes.Count && now >= creakTimes[creaksHeard])
            {
                creaksHeard++;
                Creaks = creaksHeard;
                Play(set.CreakSounds, set.CreakVolume);
            }
            // A white flash on each crack.
            float flash = 0f;
            if (CrackAt >= 0f) flash = Mathf.Max(flash, 0.35f * (1f - Mathf.Clamp01((now - CrackAt) / 0.25f)));
            if (SecondCrackAt >= 0f) flash = Mathf.Max(flash, 0.15f * (1f - Mathf.Clamp01((now - SecondCrackAt) / 0.25f)));
            if (shardMat != null) shardMat.color = new Color(1f + flash, 1f + flash, 1f + flash, 1f);
            WriteShards(now, false);
            WriteLines(now);
        }

        private readonly List<Vector3> verts = new();
        private readonly List<Vector2> uvList = new();
        private readonly List<Color32> colours = new();
        private readonly List<int> tris = new();
        private bool shardTrisDone, lineTrisDone, rimTrisDone;

        // Each piece: its centre and its corners, a fan round the centre. Falling, also its bright glass edge.
        private void WriteShards(float now, bool falling)
        {
            if (shardMesh == null) return;
            verts.Clear();
            colours.Clear();
            float t = falling ? now - FallAt : 0f;
            float fade = falling ? 1f - Mathf.Clamp01((t - (set.FallSeconds - 0.4f)) / 0.4f) : 1f;
            byte alpha = (byte)Mathf.RoundToInt(255f * fade);
            var gravity = root != null ? root.InverseTransformVector(Vector3.down * set.Gravity) : Vector3.down * set.Gravity;
            var places = falling ? new List<(Vector3, Quaternion)>(shards.Count) : null;
            foreach (var s in shards)
            {
                float k = Mathf.Clamp01((now - s.cracksAt) / 0.08f);
                var place = s.centre + s.nudge * k;
                var turn = Quaternion.Slerp(Quaternion.identity, s.tilt, k);
                if (falling)
                {
                    float f = Mathf.Max(0f, t - s.fallDelay);
                    place += s.velocity * f + 0.5f * f * f * gravity;
                    turn = Quaternion.AngleAxis(s.spinSpeed * f, s.spinAxis) * turn;
                    places.Add((place, turn));
                }
                byte shade = (byte)Mathf.RoundToInt(Mathf.Lerp(255f, s.shade, k));
                var colour = new Color32(shade, shade, shade, alpha);
                verts.Add(place);
                foreach (var c in s.corners) verts.Add(place + turn * c);
                for (int i = 0; i <= s.corners.Length; i++) colours.Add(colour);
            }
            shardMesh.SetVertices(verts, 0, verts.Count, MeshUpdateFlags.DontRecalculateBounds);
            shardMesh.SetColors(colours);
            if (!shardTrisDone)
            {
                shardTrisDone = true;
                uvList.Clear();
                tris.Clear();
                int at = 0;
                foreach (var s in shards)
                {
                    uvList.AddRange(s.uvs);
                    for (int i = 0; i < s.corners.Length; i++)
                    {
                        tris.Add(at);
                        tris.Add(at + 1 + i);
                        tris.Add(at + 1 + (i + 1) % s.corners.Length);
                    }
                    at += s.corners.Length + 1;
                }
                shardMesh.SetUVs(0, uvList);
                shardMesh.SetTriangles(tris, 0, false);
                shardMesh.bounds = new Bounds(new Vector3(0f, 0f, depth), Vector3.one * 200f);
            }
            if (falling) WriteRims(places, fade);
        }

        private void WriteRims(List<(Vector3 place, Quaternion turn)> places, float fade)
        {
            if (rimMesh == null || set.RimWidth <= 0f) return;
            verts.Clear();
            colours.Clear();
            var c32 = set.LineColour;
            var colour = new Color32((byte)(255 * c32.r), (byte)(255 * c32.g), (byte)(255 * c32.b), (byte)Mathf.RoundToInt(255f * set.RimAlpha * fade));
            float w = set.RimWidth * depth;
            for (int i = 0; i < shards.Count; i++)
            {
                var s = shards[i];
                var (place, turn) = places[i];
                int count = s.corners.Length;
                for (int e = 0; e < count; e++)
                {
                    var a = s.corners[e];
                    var b = s.corners[(e + 1) % count];
                    var ai = a * Mathf.Max(0f, 1f - w / Mathf.Max(a.magnitude, 1e-4f));
                    var bi = b * Mathf.Max(0f, 1f - w / Mathf.Max(b.magnitude, 1e-4f));
                    verts.Add(place + turn * a);
                    verts.Add(place + turn * b);
                    verts.Add(place + turn * bi);
                    verts.Add(place + turn * ai);
                    for (int q = 0; q < 4; q++) colours.Add(colour);
                }
            }
            rimMesh.SetVertices(verts, 0, verts.Count, MeshUpdateFlags.DontRecalculateBounds);
            rimMesh.SetColors(colours);
            if (!rimTrisDone)
            {
                rimTrisDone = true;
                QuadTriangles(rimMesh, verts.Count / 4);
            }
        }

        private void QuadTriangles(Mesh mesh, int quads)
        {
            tris.Clear();
            for (int q = 0; q < quads; q++)
            {
                int a = q * 4;
                tris.Add(a);
                tris.Add(a + 1);
                tris.Add(a + 2);
                tris.Add(a);
                tris.Add(a + 2);
                tris.Add(a + 3);
            }
            mesh.SetTriangles(tris, 0, false);
            mesh.bounds = new Bounds(new Vector3(0f, 0f, depth), Vector3.one * 200f);
        }

        // Each crack: a bright line in a soft glow, grown along its jagged path.
        private void WriteLines(float now)
        {
            if (lineMesh == null) return;
            verts.Clear();
            colours.Clear();
            var lc = set.LineColour;
            byte glow = (byte)Mathf.RoundToInt(255f * set.LineGlow);
            float z = depth - 0.002f * depth;
            foreach (var l in lines)
            {
                float grown = now <= l.start ? 0f : (now - l.start) * l.speed;
                var core = new Color32((byte)(255 * lc.r), (byte)(255 * lc.g), (byte)(255 * lc.b), l.alpha);
                var soft = new Color32(core.r, core.g, core.b, (byte)(glow * l.alpha / 255));
                foreach (var s in l.segs)
                {
                    var end = grown >= s.to ? s.b : grown <= s.from ? s.a : Vector2.Lerp(s.a, s.b, (grown - s.from) / Mathf.Max(1e-5f, s.to - s.from));
                    Quad(s.a, end, l.width * 3.5f, z + 0.0005f * depth, soft);
                    Quad(s.a, end, l.width, z, core);
                }
            }
            lineMesh.SetVertices(verts, 0, verts.Count, MeshUpdateFlags.DontRecalculateBounds);
            lineMesh.SetColors(colours);
            if (!lineTrisDone)
            {
                lineTrisDone = true;
                QuadTriangles(lineMesh, verts.Count / 4);
            }
        }

        private void Quad(Vector2 a, Vector2 b, float width, float z, Color32 colour)
        {
            var d = b - a;
            var side = d.sqrMagnitude > 1e-10f ? new Vector2(-d.y, d.x).normalized * (0.5f * width) : Vector2.zero;
            verts.Add(new Vector3(a.x - side.x, a.y - side.y, z));
            verts.Add(new Vector3(b.x - side.x, b.y - side.y, z));
            verts.Add(new Vector3(b.x + side.x, b.y + side.y, z));
            verts.Add(new Vector3(a.x + side.x, a.y + side.y, z));
            for (int i = 0; i < 4; i++) colours.Add(colour);
        }

        // ---------- 3. the fall ----------

        private void Fall(float now)
        {
            FallAt = now;
            step = Step.Falling;
            // The world shows between the pieces from now: its post-processing back on.
            PostBack();
            // Into the world where it is: the pieces fall there, not with the head.
            if (root != null) root.SetParent(null, true);
            if (lineMesh != null) lineMesh.Clear();
            if (shardMat != null) shardMat.color = Color.white;
            Play(set.ShatterSounds, set.ShatterVolume);
        }

        private void Drop(float now)
        {
            WriteShards(now, true);
            if (now - FallAt < set.FallSeconds) return;
            DoneAt = now;
            Debug.Log($"[Death Glass] {Why}: froze {FrozeAt - ShownAt:F2} s after the HEE HEE (picture {PictureSize.x}x{PictureSize.y}, " +
                      $"render {CaptureMs:F1} ms, that frame {FreezeFrameMs:F1} ms vs {FramesBeforeMs:F1} ms before), " +
                      $"cracked +{CrackAt - FrozeAt:F2} s and +{SecondCrackAt - FrozeAt:F2} s, {Creaks} creaks ({Pieces} pieces, {Cracks} cracks), " +
                      $"new run at {LiftedAt - ShownAt:F2} s, fell {FallAt - ShownAt:F2} to {DoneAt - ShownAt:F2} s.");
            Clear();
            step = Step.Off;
        }

        private void Play(AudioClip[] clips, float volume)
        {
            if (voice == null || clips == null || clips.Length == 0) return;
            var clip = clips[Random.Range(0, clips.Length)];
            if (clip != null) voice.PlayOneShot(clip, volume);
        }

        private void Clear()
        {
            PostBack();
            if (step == Step.Frozen || step == Step.Falling) GameOverHold.LiftAtOnce = false;
            if (root != null) Destroy(root.gameObject);
            root = null;
            if (shardMesh != null) Destroy(shardMesh);
            if (lineMesh != null) Destroy(lineMesh);
            if (rimMesh != null) Destroy(rimMesh);
            shardMesh = lineMesh = rimMesh = null;
            if (shardMat != null) Destroy(shardMat);
            if (lineMat != null) Destroy(lineMat);
            shardMat = lineMat = null;
            if (picture != null)
            {
                picture.Release();
                Destroy(picture);
            }
            picture = null;
            shards.Clear();
            lines.Clear();
            paths.Clear();
            creakTimes.Clear();
            shardTrisDone = lineTrisDone = rimTrisDone = false;
            firstCrackHeard = secondCrackHeard = false;
        }
    }
}
