using System;
using System.Collections.Generic;
using Game.Adventure;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// How the giant snowman's ice looks (Pumpkin Boss Brain, Ice, says what and when): the marks on the floor, the clusters
    /// that shoot up and break, the ring's teeth, the rolling balls and the ice on his fists. Everything is made once, as his
    /// fight begins, and sleeps between two attacks; the marks are drawn from the numbers the hits use, so their edge is the
    /// edge of the danger. Nothing here has a body or hurts anyone (a ball can only be hit).
    /// </summary>
    internal sealed class IceShow : MonoBehaviour
    {
        public const int MostMarks = 5, MostBalls = 5, Ways = 72;

        // A cluster shoots up, stands and sinks (seconds).
        private const float Up = 0.1f, Stand = 0.25f, Down = 0.25f;
        // Above the snow, whose stones lie up to 2 cm higher here and there.
        private const float MarkUp = 0.055f;

        private static readonly Color32 Navy = new(13, 22, 58, 255), Rim = new(40, 150, 255, 255), Seam = new(226, 251, 255, 255),
            Violet = new(92, 70, 240, 255), Green = new(48, 240, 104, 255), GreenDark = new(10, 84, 44, 255);
        private static readonly Color32[] Ice = { new(120, 190, 238, 255), new(148, 212, 248, 255), new(104, 172, 228, 255), new(172, 226, 252, 255) };
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        private class Piece
        {
            public Transform at;
            public MeshFilter shape;
            public GameObject go;
            public float born, high, wide, stand;
            public bool used, broken;
        }

        private class Mark
        {
            public GameObject go;
            public Mesh mesh;
            public MeshRenderer look;
            public bool along;
            public float born, over;
        }

        /// <summary>A rolling snowball (Pumpkin Boss Brain moves it).</summary>
        internal class Ball
        {
            public GameObject go;
            public Transform at;
            public HitTarget target;
            public SphereCollider round;
            public Rigidbody body;
            public bool on, gone;
            public Vector3 from, way, spot;
            public float length, speed, leaves, rolled, nextWake;
            public int mark;
            public MeshFilter shape;
            public MeshRenderer look;
        }

        private IceAttackSettings set;
        private readonly List<Piece> pieces = new();
        private readonly Mark[] marks = new Mark[MostMarks];
        private readonly List<Piece> teeth = new();
        private readonly Piece[] fists = new Piece[2];
        private Piece above;
        internal readonly Ball[] balls = new Ball[MostBalls];
        private AudioSource[] speakers;
        private AudioSource roller;
        private int nextSpeaker, nextPiece;
        private MaterialPropertyBlock block;
        // The mesh being written (kept, so a mark makes no garbage).
        private readonly List<Vector3> v = new(2048);
        private readonly List<Color32> c = new(2048);
        private readonly List<int> tris = new(4096);

        /// <summary>Ice clusters, teeth and balls seen now (for tests and measuring).</summary>
        public int Seen
        {
            get
            {
                int n = 0;
                foreach (var p in pieces) if (p.used) n++;
                foreach (var p in teeth) if (p.used) n++;
                foreach (var b in balls) if (b.on) n++;
                return n;
            }
        }
        public int MarksSeen { get { int n = 0; foreach (var m in marks) if (m.go.activeSelf) n++; return n; } }
        /// <summary>The most clusters and teeth at once so far.</summary>
        public int MostSeen { get; private set; }

        public static IceShow Make(IceAttackSettings settings, AudioSource like)
        {
            var root = new GameObject("Snowman Ice");
            var show = root.AddComponent<IceShow>();
            show.Build(settings, like);
            return show;
        }

        private void Build(IceAttackSettings settings, AudioSource like)
        {
            set = settings;
            block = new MaterialPropertyBlock();
            for (int i = 0; i < set.mostClusters; i++) pieces.Add(NewPiece("Ice " + i, set.clusters[i % set.clusters.Length]));
            for (int i = 0; i < set.mostClusters; i++) teeth.Add(NewPiece("Ice Tooth " + i, set.tooth));
            for (int i = 0; i < 2; i++) fists[i] = NewPiece("Frozen Fist " + i, set.clusters[0]);
            above = NewPiece("Gathered Snow", set.ball);
            above.go.GetComponent<MeshRenderer>().sharedMaterial = set.snow3d;
            for (int i = 0; i < 3; i++) icicles[i] = NewPiece("Icicle " + i, set.clusters[i % set.clusters.Length]);
            for (int i = 0; i < MostMarks; i++)
            {
                var go = new GameObject("Ice Mark " + i);
                go.transform.SetParent(transform, false);
                var mesh = new Mesh { name = "Ice Mark " + i };
                mesh.MarkDynamic();
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var look = go.AddComponent<MeshRenderer>();
                look.sharedMaterial = set.marks;
                Quiet(look);
                go.SetActive(false);
                marks[i] = new Mark { go = go, mesh = mesh, look = look };
            }
            for (int i = 0; i < MostBalls; i++)
            {
                var go = new GameObject("Avalanche Ball " + i);
                go.transform.SetParent(transform, false);
                var shape = go.AddComponent<MeshFilter>();
                shape.sharedMesh = set.ball;
                var look = go.AddComponent<MeshRenderer>();
                look.sharedMaterial = set.snow3d;
                Quiet(look);
                go.transform.localScale = Vector3.one * (set.ballRadius * 2f);
                var target = HitTarget.Make(go, null, set.ballRadius);
                var ball = new Ball { go = go, at = go.transform, target = target, shape = shape, look = look };
                go.TryGetComponent(out ball.round);
                go.TryGetComponent(out ball.body);
                ball.body.interpolation = RigidbodyInterpolation.None;
                go.AddComponent<Game.Combat.ThrowAssistTarget>();
                go.SetActive(false);
                balls[i] = ball;
            }
            speakers = new[] { Speaker(like), Speaker(like) };
            roller = Speaker(like);
            roller.loop = true;
            roller.clip = set.rollSound;
            EffectPool.Warm(set.chips, 6);
            EffectPool.Warm(set.puff, 4);
        }

        private Piece NewPiece(string name, Mesh shape)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = shape;
            var look = go.AddComponent<MeshRenderer>();
            look.sharedMaterial = set.ice3d;
            Quiet(look);
            go.SetActive(false);
            return new Piece { go = go, at = go.transform, shape = filter };
        }

        private static void Quiet(MeshRenderer look)
        {
            look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            look.receiveShadows = false;
            look.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            look.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        }

        private AudioSource Speaker(AudioSource like)
        {
            var go = new GameObject("Ice Speaker");
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 1f;
            s.dopplerLevel = 0f;
            if (like == null) return s;
            s.outputAudioMixerGroup = like.outputAudioMixerGroup;
            s.rolloffMode = like.rolloffMode;
            s.minDistance = like.minDistance;
            s.maxDistance = like.maxDistance;
            return s;
        }

        public void Sound(AudioClip clip, Vector3 at, float loud = 1f, float pitch = 1f)
        {
            if (clip == null) return;
            var s = speakers[nextSpeaker = (nextSpeaker + 1) % speakers.Length];
            s.transform.position = at;
            s.pitch = pitch;
            s.PlayOneShot(clip, set.volume * loud);
        }

        // ---------- every frame ----------

        /// <summary>The clusters come up, stand and sink; near him they break at once. (After the brain's own tick.)</summary>
        public void Tick(Vector3 giant, float room)
        {
            float now = Time.time;
            int seen = 0;
            foreach (var p in pieces)
            {
                if (!p.used) continue;
                float t = now - p.born;
                if (t < 0f) continue;
                if (!p.go.activeSelf) p.go.SetActive(true);
                seen++;
                // He comes through what's left of it.
                if (!p.broken && t > Up && Flat(p.at.position - giant) < room) Break(p);
                float end = Up + p.stand;
                float k = t < Up ? Mathf.Lerp(0.05f, 1.12f, t / Up) : t < Up + 0.08f ? Mathf.Lerp(1.12f, 1f, (t - Up) / 0.08f) : 1f;
                if (t > end)
                {
                    if (!p.broken && t > end + Down * 0.35f) Break(p);
                    k = Mathf.Lerp(1f, 0f, (t - end) / Down);
                }
                if (t >= end + Down) { Sleep(p); continue; }
                p.at.localScale = new Vector3(p.wide * Mathf.Lerp(0.7f, 1f, k), p.high * k, p.wide * Mathf.Lerp(0.7f, 1f, k));
            }
            foreach (var p in teeth) if (p.used) seen++;
            MostSeen = Mathf.Max(MostSeen, seen);
            foreach (var m in marks)
            {
                if (!m.go.activeSelf) continue;
                float t = now - m.born;
                // It runs out from him in a moment, then glows brighter until the blow.
                m.go.transform.localScale = m.along ? new Vector3(1f, 1f, Mathf.Clamp01(t / 0.15f + 0.02f)) : Vector3.one * Mathf.Clamp01(t / 0.15f + 0.02f);
                float glow = 0.86f + 0.34f * Mathf.Clamp01(t / m.over) + 0.12f * Mathf.Sin(t * Mathf.Lerp(9f, 24f, Mathf.Clamp01(t / m.over)));
                block.SetColor(BaseColor, new Color(glow, glow, glow, 1f));
                m.look.SetPropertyBlock(block);
            }
        }

        private int chipped;

        private void Break(Piece p)
        {
            p.broken = true;
            p.stand = Mathf.Min(p.stand, Mathf.Max(0f, Time.time - p.born - Up));
            // (Every other one: chips on all of them at once are more than anybody sees.)
            if (++chipped % 2 == 0) EffectPool.Play(set.chips, p.at.position + Vector3.up * (0.35f * p.high), Mathf.Clamp(p.high, 0.5f, 1.2f), 1f);
        }

        private static void Sleep(Piece p)
        {
            p.used = false;
            if (p.go.activeSelf) p.go.SetActive(false);
        }

        private static float Flat(Vector3 d) { d.y = 0f; return d.magnitude; }

        // ---------- clusters ----------

        /// <summary>One comes up here in After seconds. The oldest makes room when all are out (behind the front).</summary>
        public void Grow(Vector3 at, float turn, float high, float wide, float after = 0f, float stand = Stand)
        {
            Piece pick = null;
            for (int i = 0; i < pieces.Count; i++)
            {
                var p = pieces[(nextPiece + i) % pieces.Count];
                if (p.used) continue;
                pick = p;
                nextPiece = (nextPiece + i + 1) % pieces.Count;
                break;
            }
            if (pick == null)
                foreach (var p in pieces) if (pick == null || p.born < pick.born) pick = p;
            pick.used = true;
            pick.broken = false;
            pick.born = Time.time + after;
            pick.high = high;
            pick.wide = wide;
            pick.stand = stand;
            pick.at.SetPositionAndRotation(at, Quaternion.Euler(0f, turn, 0f));
            pick.at.localScale = new Vector3(wide, 0.05f, wide);
            if (after > 0f && pick.go.activeSelf) pick.go.SetActive(false);
        }

        // ---------- his fists and the snow he gathers ----------

        /// <summary>Ice on a fist (0 left, 1 right): how much of it (0: none), where, and which way it sticks out.</summary>
        public void Fist(int hand, float much, Vector3 at, Vector3 way, float size)
        {
            var p = fists[hand];
            if (much <= 0.01f) { if (p.used) Sleep(p); return; }
            if (!p.used) { p.used = true; p.go.SetActive(true); }
            p.at.SetPositionAndRotation(at, Quaternion.FromToRotation(Vector3.up, way));
            p.at.localScale = new Vector3(size * 1.45f, size, size * 1.45f) * much;
        }

        public void FistsOff()
        {
            foreach (var p in fists)
            {
                if (!p.used) continue;
                EffectPool.Play(set.chips, p.at.position, 1.2f, 1f);
                Sleep(p);
            }
        }

        /// <summary>A snowball growing between his hands (0 metres across: gone).</summary>
        public void Gathered(float across, Vector3 at)
        {
            if (across <= 0.01f) { if (above.used) Sleep(above); return; }
            if (!above.used) { above.used = true; above.go.SetActive(true); }
            above.at.SetPositionAndRotation(at, Quaternion.Euler(Time.time * 140f, Time.time * 90f, 0f));
            above.at.localScale = Vector3.one * across;
        }

        // ---------- the ring's teeth ----------

        /// <summary>The ring as wide as this, teeth only where there's no gap and there's floor (0: none).</summary>
        public void Teeth(Vector3 middle, float radius, int gaps, float gapDegrees, float firstGap, float[] floor, Vector3 eyes)
        {
            int each = radius > 0f ? teeth.Count / Mathf.Max(1, gaps) : 0;
            float every = 360f / Mathf.Max(1, gaps), arc = every - gapDegrees;
            int n = 0;
            for (int g = 0; g < gaps && each > 0; g++)
            {
                for (int i = 0; i < each; i++, n++)
                {
                    var p = teeth[n];
                    float degrees = firstGap + g * every + gapDegrees * 0.5f + (i + 0.5f) * arc / each;
                    var way = Quaternion.Euler(0f, degrees, 0f) * Vector3.forward;
                    bool on = radius <= floor[WayOf(degrees)];
                    if (on != p.used)
                    {
                        p.used = on;
                        p.go.SetActive(on);
                    }
                    if (!on) continue;
                    var at = middle + way * radius;
                    float wide = radius * arc / each * Mathf.Deg2Rad;
                    // Low in front of their eyes.
                    float high = Flat(at - eyes) < 1.1f ? 0.42f : 0.85f + 0.3f * Jitter(n);
                    p.at.SetPositionAndRotation(at, Quaternion.LookRotation(way));
                    p.at.localScale = new Vector3(wide, high, Mathf.Clamp(wide, 0.35f, 0.7f));
                }
            }
            for (; n < teeth.Count; n++) if (teeth[n].used) Sleep(teeth[n]);
        }

        public static int WayOf(float degrees) => Mathf.FloorToInt(Mathf.Repeat(degrees, 360f) / 360f * Ways) % Ways;

        // ---------- marks ----------

        public void MarksOff()
        {
            foreach (var m in marks) if (m.go.activeSelf) m.go.SetActive(false);
        }

        public void MarkOff(int i)
        {
            if (i >= 0 && i < marks.Length && marks[i].go.activeSelf) marks[i].go.SetActive(false);
        }

        private void Lay(int i, Vector3 at, Quaternion turn, bool along, float over)
        {
            var m = marks[i];
            m.mesh.Clear();
            m.mesh.SetVertices(v);
            m.mesh.SetColors(c);
            m.mesh.SetTriangles(tris, 0);
            m.mesh.RecalculateBounds();
            m.along = along;
            m.born = Time.time;
            m.over = Mathf.Max(0.1f, over);
            m.go.transform.SetPositionAndRotation(new Vector3(at.x, at.y + MarkUp, at.z), turn);
            m.go.transform.localScale = new Vector3(along ? 1f : 0.02f, 1f, 0.02f);
            m.go.SetActive(true);
        }

        private void Fresh() { v.Clear(); c.Clear(); tris.Clear(); }

        // A flat piece seen from above, whichever way round its corners come. (Up: which lies on top.)
        private void Tri(Vector2 p, Vector2 q, Vector2 r, Color32 colour, float up)
        {
            int n = v.Count;
            v.Add(new Vector3(p.x, up, p.y)); v.Add(new Vector3(q.x, up, q.y)); v.Add(new Vector3(r.x, up, r.y));
            c.Add(colour); c.Add(colour); c.Add(colour);
            bool right = (q.x - p.x) * (r.y - p.y) - (q.y - p.y) * (r.x - p.x) < 0f;
            tris.Add(n); tris.Add(right ? n + 1 : n + 2); tris.Add(right ? n + 2 : n + 1);
        }

        private void Quad(Vector2 p, Vector2 q, Vector2 r, Vector2 s, Color32 colour, float up)
        {
            Tri(p, q, r, colour, up);
            Tri(p, r, s, colour, up);
        }

        private void Line(Vector2 p, Vector2 q, float wide, Color32 colour, float up)
        {
            var across = q - p;
            across = across.sqrMagnitude > 1e-6f ? new Vector2(-across.y, across.x).normalized * (wide * 0.5f) : Vector2.right * wide;
            Quad(p + across, q + across, q - across, p - across, colour, up);
        }

        // Always the same for the same number: 0 to 1.
        private static float Jitter(int n) => Mathf.Repeat(Mathf.Sin(n * 12.9898f + 4.1f) * 43758.547f, 1f);

        /// <summary>The line on the floor, exactly Half to each side: dark edges with a blue rim, cracked ice, a bright seam.</summary>
        public void Lane(int i, Vector3 from, Vector3 dir, float length, float half, float over)
        {
            Fresh();
            int steps = Mathf.Max(2, Mathf.CeilToInt(length / 0.42f));
            float step = length / steps, edge = half * 0.15f, rim = half * 0.09f, wander = half * 0.2f;
            float inner = half - edge;
            for (int s = 0; s < steps; s++)
            {
                float z0 = s * step, z1 = (s + 1) * step;
                float m0 = (Jitter(s + i * 31) - 0.5f) * 2f * wander, m1 = (Jitter(s + 1 + i * 31) - 0.5f) * 2f * wander;
                for (int side = -1; side <= 1; side += 2)
                {
                    float j0 = Jitter(s * 2 + side + 77) * edge * 0.6f, j1 = Jitter(s * 2 + 2 + side + 77) * edge * 0.6f;
                    Vector2 e0 = new(side * (inner - j0), z0), e1 = new(side * (inner - j1), z1), c0 = new(m0, z0), c1 = new(m1, z1);
                    int tone = Mathf.FloorToInt(Jitter(s * 5 + side + i) * 4f) & 3;
                    Tri(c0, e0, e1, Ice[tone], 0f);
                    Tri(c0, e1, c1, Ice[(tone + 1) & 3], 0f);
                    // The edge itself is straight: outside it is safe.
                    Quad(new Vector2(side * half, z0), new Vector2(side * half, z1), e1, e0, Navy, 0.002f);
                    Quad(e0, e1, new Vector2(e1.x - side * rim, z1), new Vector2(e0.x - side * rim, z0), Rim, 0.004f);
                    // A crack from the seam to the edge.
                    if ((s + (side > 0 ? 1 : 0)) % 2 == 0) Line(c0, Vector2.Lerp(e0, e1, 0.7f), 0.03f, Navy, 0.003f);
                }
                Line(new Vector2(m0, z0), new Vector2(m1, z1), 0.13f, Navy, 0.005f);
                Line(new Vector2(m0, z0), new Vector2(m1, z1), 0.065f, Seam, 0.008f);
            }
            Quad(new Vector2(-half, length - edge), new Vector2(half, length - edge), new Vector2(half, length), new Vector2(-half, length), Navy, 0.006f);
            Quad(new Vector2(-half, 0f), new Vector2(half, 0f), new Vector2(half, edge), new Vector2(-half, edge), Navy, 0.006f);
            Lay(i, from, Quaternion.LookRotation(dir), true, over);
        }

        /// <summary>A ball's way: two dark edges with a blue rim and arrows along it.</summary>
        public void Track(int i, Vector3 from, Vector3 dir, float length, float half, float over)
        {
            Fresh();
            for (int side = -1; side <= 1; side += 2)
            {
                Quad(new Vector2(side * half, 0f), new Vector2(side * half, length), new Vector2(side * (half - 0.08f), length), new Vector2(side * (half - 0.08f), 0f), Navy, 0f);
                Quad(new Vector2(side * (half - 0.08f), 0f), new Vector2(side * (half - 0.08f), length), new Vector2(side * (half - 0.13f), length), new Vector2(side * (half - 0.13f), 0f), Rim, 0.002f);
            }
            for (float z = 0.5f; z < length - 0.45f; z += 0.95f)
            {
                Arrow(new Vector2(0f, z + 0.03f), Vector2.up, half * 0.6f, 0.17f, Navy, 0.002f);
                Arrow(new Vector2(0f, z), Vector2.up, half * 0.52f, 0.1f, Seam, 0.004f);
            }
            Quad(new Vector2(-half, length - 0.08f), new Vector2(half, length - 0.08f), new Vector2(half, length), new Vector2(-half, length), Navy, 0.003f);
            Lay(i, from, Quaternion.LookRotation(dir), true, over);
        }

        // A bent arrow: its tip at AT, going WAY.
        private void Arrow(Vector2 at, Vector2 way, float wing, float wide, Color32 colour, float up)
        {
            var side = new Vector2(way.y, -way.x);
            var tip = at + way * wing;
            for (int s = -1; s <= 1; s += 2)
            {
                var end = at + side * (s * wing);
                Quad(tip, end, end - way * wide * 1.6f, tip - way * wide * 1.6f, colour, up);
            }
        }

        /// <summary>
        /// The ring's marks: rows of violet teeth where it hurts, green arrows between green lines where it doesn't, and a band
        /// as far out as the player is. Drawn way by way with the hit's own rule (Ice Hit, Open).
        /// </summary>
        public void Ring(int i, Vector3 middle, float from, float[] floor, int gaps, float gapDegrees, float firstGap, float playerAt, float over)
        {
            Fresh();
            float every = 360f / Ways;
            for (int w = 0; w < Ways; w++)
            {
                float d0 = w * every, d1 = d0 + every, end = floor[w];
                // A way that is partly gap is drawn to the edge of the gap.
                if (!Cut(ref d0, ref d1, gaps, gapDegrees, firstGap)) continue;
                Vector2 a = Way(d0), b = Way(d1), mid = Way((d0 + d1) * 0.5f);
                int row = 0;
                for (float r = from + 0.2f; r < end - 0.1f; r += 0.85f, row++)
                {
                    float top = Mathf.Min(r + 0.42f, end);
                    Quad(a * r, b * r, b * (r + 0.09f), a * (r + 0.09f), Navy, 0.002f);
                    Tri(a * (r + 0.09f), b * (r + 0.09f), mid * top, row % 2 == 0 ? Violet : Rim, 0f);
                }
                if (playerAt < end)
                {
                    Quad(a * (playerAt - 0.16f), b * (playerAt - 0.16f), b * (playerAt + 0.16f), a * (playerAt + 0.16f), Navy, 0.004f);
                    Quad(a * (playerAt - 0.09f), b * (playerAt - 0.09f), b * (playerAt + 0.09f), a * (playerAt + 0.09f), Violet, 0.006f);
                }
            }
            for (int g = 0; g < gaps; g++)
            {
                float at = firstGap + g * 360f / gaps;
                float end = floor[WayOf(at)];
                for (int s = -1; s <= 1; s += 2)
                {
                    float degrees = at + s * gapDegrees * 0.5f;
                    var way = Way(degrees);
                    float far = floor[WayOf(degrees)];
                    if (far <= from + 0.2f) continue;
                    // (Inside the gap, its outer side on the gap's very edge.)
                    var inside = new Vector2(way.y, -way.x) * -s;
                    Line(way * from + inside * 0.07f, way * far + inside * 0.07f, 0.14f, GreenDark, 0.006f);
                    Line(way * from + inside * 0.08f, way * far + inside * 0.08f, 0.08f, Green, 0.009f);
                }
                for (float r = from + 0.35f; r < end - 0.5f; r += 0.95f)
                {
                    float wing = Mathf.Min(0.5f, r * gapDegrees * Mathf.Deg2Rad * 0.26f);
                    Arrow(Way(at) * (r + 0.03f), Way(at), wing * 1.12f, 0.16f, GreenDark, 0.004f);
                    Arrow(Way(at) * r, Way(at), wing, 0.1f, Green, 0.008f);
                }
            }
            Lay(i, middle, Quaternion.identity, false, over);
        }

        private static Vector2 Way(float degrees) => new(Mathf.Sin(degrees * Mathf.Deg2Rad), Mathf.Cos(degrees * Mathf.Deg2Rad));

        // Leaves the part of [d0, d1] that isn't a gap. False: nothing left. (Ways are far narrower than gaps.)
        private static bool Cut(ref float d0, ref float d1, int gaps, float gapDegrees, float firstGap)
        {
            bool open0 = IceHit.Open(d0, gaps, gapDegrees, firstGap), open1 = IceHit.Open(d1, gaps, gapDegrees, firstGap);
            if (open0 && open1) return false;
            if (open0) d0 += IceHit.ToGap(d0, gaps, firstGap) + gapDegrees * 0.5f;
            else if (open1) d1 += IceHit.ToGap(d1, gaps, firstGap) - gapDegrees * 0.5f;
            return d1 - d0 > 0.05f;
        }

        /// <summary>A fan in front of him (the breath): pale ice with dark edges.</summary>
        public void Fan(int i, Vector3 from, Vector3 dir, float reach, float halfDegrees, float over)
        {
            Fresh();
            const int parts = 12;
            for (int p = 0; p < parts; p++)
            {
                float d0 = Mathf.Lerp(-halfDegrees, halfDegrees, p / (float)parts), d1 = Mathf.Lerp(-halfDegrees, halfDegrees, (p + 1) / (float)parts);
                Vector2 a = Way(d0), b = Way(d1), mid = Way((d0 + d1) * 0.5f);
                for (int row = 0; row < 6; row++)
                {
                    float r = Mathf.Lerp(0.5f, reach - 0.5f, row / 5f);
                    Tri(a * r, b * r, mid * (r + 0.45f), Ice[(p + row) & 3], 0f);
                }
                Quad(a * (reach - 0.1f), b * (reach - 0.1f), b * reach, a * reach, Navy, 0.002f);
                Quad(a * (reach - 0.16f), b * (reach - 0.16f), b * (reach - 0.1f), a * (reach - 0.1f), Rim, 0.002f);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                var way = Way(s * halfDegrees);
                var inside = new Vector2(way.y, -way.x) * -s;
                Line(inside * 0.05f, way * reach + inside * 0.05f, 0.1f, Navy, 0.004f);
                Line(inside * 0.12f, way * reach + inside * 0.12f, 0.05f, Rim, 0.004f);
            }
            Lay(i, from, Quaternion.LookRotation(dir), false, over);
        }

        /// <summary>A round mark (an icicle's, a column's), exactly this wide.</summary>
        public void Round(int i, Vector3 at, float radius, float over)
        {
            Fresh();
            const int parts = 24;
            for (int p = 0; p < parts; p++)
            {
                Vector2 a = Way(p * 360f / parts), b = Way((p + 1) * 360f / parts);
                Quad(a * (radius - 0.09f), b * (radius - 0.09f), b * radius, a * radius, Navy, 0.002f);
                Quad(a * (radius - 0.15f), b * (radius - 0.15f), b * (radius - 0.09f), a * (radius - 0.09f), Rim, 0.002f);
                if (p % 3 == 0) Tri(a * (radius * 0.7f), b * (radius * 0.7f), Vector2.zero, Ice[p / 3 & 3], 0f);
            }
            for (int s = 0; s < 2; s++) Line(Way(45f + s * 90f) * -radius * 0.45f, Way(45f + s * 90f) * radius * 0.45f, 0.09f, Navy, 0.004f);
            Lay(i, at, Quaternion.identity, false, over);
        }

        /// <summary>The prison's marks: a round spot under every column, and a green way out.</summary>
        public void Prison(int i, Vector3 middle, IReadOnlyList<Vector3> columns, float columnRadius, float wayOut, float radius, float over)
        {
            Fresh();
            foreach (var column in columns)
            {
                var o = new Vector2(column.x - middle.x, column.z - middle.z);
                const int parts = 14;
                for (int p = 0; p < parts; p++)
                {
                    Vector2 a = Way(p * 360f / parts), b = Way((p + 1) * 360f / parts);
                    Quad(o + a * (columnRadius - 0.09f), o + b * (columnRadius - 0.09f), o + b * columnRadius, o + a * columnRadius, Navy, 0.002f);
                    Tri(o + a * (columnRadius - 0.12f), o + b * (columnRadius - 0.12f), o, Ice[p & 3], 0f);
                }
            }
            for (float r = 0.5f; r < radius + 1f; r += 0.85f)
            {
                Arrow(Way(wayOut) * (r + 0.03f), Way(wayOut), 0.46f, 0.16f, GreenDark, 0.004f);
                Arrow(Way(wayOut) * r, Way(wayOut), 0.4f, 0.1f, Green, 0.008f);
            }
            Lay(i, middle, Quaternion.identity, false, over);
        }

        // ---------- balls ----------

        public void Rolling(bool on, Vector3 at)
        {
            if (roller.clip == null) return;
            roller.transform.position = at;
            if (on == roller.isPlaying) return;
            roller.volume = set.volume * 0.6f;
            if (on) roller.Play();
            else roller.Stop();
        }

        /// <summary>A ball again, after it was a column.</summary>
        public void AsBall(Ball ball)
        {
            ball.shape.sharedMesh = set.ball;
            ball.look.sharedMaterial = set.snow3d;
            ball.at.localScale = Vector3.one * (set.ballRadius * 2f);
            ball.round.radius = 0.5f;
            ball.round.center = Vector3.zero;
        }

        // ---------- the prison's columns (balls standing in as clusters: something the player can hit) ----------

        private const float ColumnHigh = 1.35f;

        public void Column(Ball ball, Vector3 at, int i, float radius)
        {
            ball.on = true;
            ball.gone = false;
            ball.shape.sharedMesh = set.clusters[i % set.clusters.Length];
            ball.look.sharedMaterial = set.ice3d;
            ball.round.radius = radius / ColumnHigh;
            ball.round.center = Vector3.up * 0.45f;
            ball.spot = at;
            ball.at.SetPositionAndRotation(at, Quaternion.Euler(0f, i * 77f, 0f));
            ColumnGrown(ball, 0.02f);
            ball.go.SetActive(true);
            EffectPool.Play(set.puff, at, 0.8f, 1f);
        }

        public void ColumnGrown(Ball ball, float k) => ball.at.localScale = Vector3.one * (ColumnHigh * Mathf.Max(0.02f, k));

        // ---------- icicles ----------

        private readonly Piece[] icicles = new Piece[3];

        /// <summary>An icicle on its way down (Left: 1 at the top, 0 on the floor; less than 0: not there).</summary>
        public void Falling(int i, Vector3 at, float left, float radius)
        {
            var p = icicles[i];
            if (left < 0f) { if (p.used) Sleep(p); return; }
            if (!p.used) { p.used = true; p.go.SetActive(true); }
            p.at.SetPositionAndRotation(at + Vector3.up * (1.1f + 6f * left * (2f - left)), Quaternion.Euler(180f, i * 70f, 0f));
            p.at.localScale = new Vector3(radius * 1.5f, 1.1f, radius * 1.5f);
        }

        public void BallOff(Ball ball)
        {
            ball.on = false;
            if (ball.go.activeSelf) ball.go.SetActive(false);
        }

        /// <summary>Everything asleep, at once.</summary>
        public void Clear()
        {
            MarksOff();
            foreach (var p in pieces) if (p.used) Sleep(p);
            foreach (var p in teeth) if (p.used) Sleep(p);
            foreach (var p in fists) if (p.used) Sleep(p);
            foreach (var p in icicles) if (p.used) Sleep(p);
            if (above.used) Sleep(above);
            foreach (var b in balls) BallOff(b);
            if (roller != null && roller.isPlaying) roller.Stop();
        }

        private void OnDestroy()
        {
            foreach (var m in marks) if (m != null && m.mesh != null) Destroy(m.mesh);
        }
    }
}
