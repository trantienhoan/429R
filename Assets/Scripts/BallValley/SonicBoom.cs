using UnityEngine;
using UnityEngine.Rendering;

namespace Balls
{
    /// <summary>
    /// 429R gate 3 (2026-12-07, user: "add effect on the special move of those balls, make it super sonic effect, break the
    /// air when the special move activate"). When a special move fires the air breaks:
    /// - a ball's charged launch (<see cref="BallPlayer"/>.Launch, the bots' special move): a shockwave ring standing across
    ///   its way plus a smaller one inside it, a flat ring on the ground with dust thrown out under it, a vapour cone round
    ///   the ball for a moment, speed streaks running along with it, and an air crack (no whoosh: the launch already plays
    ///   its roll; cracks keep 0.2 s apart, as bots launch ~2 a second over the field). Its size follows the ball's
    ///   size and how long it charged. Near the player (Sonic Shake Near) the view shakes a little.
    /// - the player's two-fist dash (<see cref="BallValleyPlayer"/>): a ring on the ground at their feet, a ring ahead that
    ///   they burst through, streaks rushing past at their sides (never at eye height, no cone round the head), the crack
    ///   and the whoosh, and a small view shake. No haptics (user rule).
    /// Three particle systems made once per stage (like Gfx's sparks and puffs, which it also uses): a boom is a few Emit
    /// calls, nothing is made or destroyed while playing. Knobs on the stage: Sonic Boom (on/off), Sonic Ball Size, Sonic
    /// Player Size, Sonic Shake Near; set by Tools > 429 Game > Ball Valley > Gate 3: Supersonic Special Move (+ Off).
    /// </summary>
    public static class SonicBoom
    {
        static ParticleSystem rings, cones, streaks;
        static Texture2D ringTex, coneTex;
        static Material ringMat, coneMat, streakMat;
        static Mesh coneMesh;

        /// <summary>Booms so far this stage (tests), and how long the last one took to set off (milliseconds).</summary>
        public static int Count { get; private set; }
        public static int PlayerCount { get; private set; }
        public static float LastMs { get; private set; }
        public static Vector3 LastAt { get; private set; }

        public static bool Ready => rings != null;

        static readonly Color Dust = new Color(0.72f, 0.74f, 0.8f, 0.55f);

        public static void Init(Transform parent)
        {
            Shutdown();
            Count = PlayerCount = 0;
            LastMs = 0f;

            ringTex = RingTexture(128);
            ringMat = Gfx.ParticleMaterialWith(ringTex);
            ringMat.name = "Sonic Ring";
            ringMat.SetFloat("_Cull", 0f);   // seen from both sides (it stands across the way, or lies on the ground)
            rings = MakeSystem("FX Sonic Rings", parent, ringMat, 48, true, false);
            var rr = rings.GetComponent<ParticleSystemRenderer>();
            rr.renderMode = ParticleSystemRenderMode.Billboard;
            rr.alignment = ParticleSystemRenderSpace.Local;   // each ring turned by its own 3D rotation
            var rs = rings.sizeOverLifetime;
            rs.enabled = true;
            rs.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.18f, 0f, 3.2f), new Keyframe(1f, 1f, 0f, 0f)));
            Fade(rings, 1f, 0.55f);

            coneTex = ConeTexture(32, 64);
            coneMat = Gfx.ParticleMaterialWith(coneTex);
            coneMat.name = "Sonic Cone";
            coneMat.SetFloat("_Cull", 0f);
            coneMesh = OpenCone(18);
            cones = MakeSystem("FX Sonic Cones", parent, coneMat, 24, true, true);
            var cr = cones.GetComponent<ParticleSystemRenderer>();
            cr.renderMode = ParticleSystemRenderMode.Mesh;
            cr.mesh = coneMesh;
            cr.alignment = ParticleSystemRenderSpace.Local;
            cr.enableGPUInstancing = false;   // the same shader variant as the other particles: nothing new to load on Quest
            var cs = cones.sizeOverLifetime;
            cs.enabled = true;
            cs.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.8f, 1f, 1.3f));
            Fade(cones, 0.5f, 0.3f);   // a wisp, not a shell (the first try read as a grey lampshade)

            streakMat = Gfx.ParticleMaterialWith(Gfx.SoftTexture());
            streakMat.name = "Sonic Streaks";
            streaks = MakeSystem("FX Sonic Streaks", parent, streakMat, 400, false, false);
            var sr = streaks.GetComponent<ParticleSystemRenderer>();
            sr.renderMode = ParticleSystemRenderMode.Stretch;
            sr.lengthScale = 4f;
            sr.velocityScale = 0.06f;
            var ss = streaks.sizeOverLifetime;
            ss.enabled = true;
            ss.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.35f));
            Fade(streaks, 0.85f, 0.5f);
        }

        public static void Shutdown()
        {
            rings = cones = streaks = null;   // (the systems go with the stage, they're its children)
            Kill(ref ringTex);
            Kill(ref coneTex);
            Kill(ref ringMat);
            Kill(ref coneMat);
            Kill(ref streakMat);
            Kill(ref coneMesh);
        }

        static void Kill<T>(ref T thing) where T : Object
        {
            if (thing) Object.Destroy(thing);
            thing = null;
        }

        static BallValleyStage Stage => BallValleyStage.I;

        /// <summary>
        /// A ball's charged launch: <paramref name="centre"/> its middle, <paramref name="dir"/> the way it goes (flat),
        /// <paramref name="radius"/> its size, <paramref name="speed"/> its launch speed (m/s), <paramref name="charge01"/>
        /// how long it charged (0.12-1).
        /// </summary>
        public static void Ball(Vector3 centre, Vector3 dir, float radius, float speed, float charge01)
        {
            var st = Stage;
            if (!Ready || st == null || !st.sonicBoom) return;
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
            dir.y = 0f;
            if (dir.sqrMagnitude < 1e-4f) return;
            dir.Normalize();
            float s = st.sonicBallSize * Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(charge01));
            float r = Mathf.Max(0.2f, radius);
            var across = Quaternion.LookRotation(dir).eulerAngles;
            var ground = new Vector3(centre.x, centre.y - r + 0.04f, centre.z);
            var ep = new ParticleSystem.EmitParams { startColor = Color.white };

            // The shockwave: a ring standing across its way, bursting out just in front of the ball, and one inside it.
            ep.position = centre + dir * r;
            ep.rotation3D = across;
            ep.velocity = dir * (speed * 0.3f);
            ep.startSize = r * 5.5f * s;
            ep.startLifetime = 0.32f;
            rings.Emit(ep, 1);
            ep.position = centre + dir * (r * 0.4f);
            ep.velocity = dir * (speed * 0.6f);
            ep.startSize = r * 3f * s;
            ep.startLifetime = 0.22f;
            rings.Emit(ep, 1);
            // ... and its skirt on the ground where it left, with dust thrown out under it.
            ep.position = ground;
            ep.rotation3D = new Vector3(90f, 0f, 0f);
            ep.velocity = Vector3.zero;
            ep.startSize = r * 7f * s;
            ep.startLifetime = 0.45f;
            ep.startColor = new Color(1f, 1f, 1f, 0.8f);
            rings.Emit(ep, 1);
            Gfx.PuffRing(ground, Dust, 10, r * 1.1f, r * 1.1f * s, 6f);

            // The vapour cone round the ball, going with it for a moment (its tip just ahead of the ball).
            float len = r * 3.4f * s, wide = r * 2.9f * s;
            ep.position = centre + dir * (r * 1.1f - len * 0.5f);
            ep.rotation3D = across;
            ep.velocity = dir * (speed * 0.92f);
            ep.startSize3D = new Vector3(wide, wide, len);
            ep.startLifetime = 0.2f;
            ep.startColor = Color.white;
            cones.Emit(ep, 1);

            // Speed streaks running with it all round (never under the ground).
            Vector3 side = Vector3.Cross(Vector3.up, dir), up = Vector3.up;
            int n = Mathf.RoundToInt(6f + 12f * s);
            var sp = new ParticleSystem.EmitParams { startColor = Color.white };
            for (int i = 0; i < n; i++)
            {
                var c = Random.insideUnitCircle.normalized * Random.Range(1f, 1.7f) * r;
                c.y = Mathf.Max(c.y, -r * 0.75f);
                sp.position = centre + side * c.x + up * c.y + dir * (Random.Range(-0.6f, 0.4f) * r);
                sp.velocity = dir * (speed * Random.Range(0.55f, 1f));
                sp.startSize = r * Random.Range(0.05f, 0.1f);
                sp.startLifetime = Random.Range(0.18f, 0.32f);
                streaks.Emit(sp, 1);
            }

            // The crack (one at a time: bots launch ~2 a second, Sfx keeps 0.2 s between cracks); no whoosh, a launch
            // already plays its roll.
            Sfx.Play(Sfx.Sound.SonicBoom, centre, 0.6f + 0.4f * charge01);
            var eyes = Camera.main;
            if (eyes && st.sonicShakeNear > 0f && Vector3.Distance(eyes.transform.position, centre) <= st.sonicShakeNear)
                Game.ViewShake.Send(Game.ViewShake.Small);
            Count++;
            LastAt = centre;
            LastMs = (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000f / System.Diagnostics.Stopwatch.Frequency;
        }

        /// <summary>
        /// The player's dash: <paramref name="feet"/> on the ground under their head, <paramref name="dir"/> the way they go
        /// (flat), <paramref name="speed"/> and <paramref name="seconds"/> the dash's (how far the streaks reach).
        /// </summary>
        public static void Player(Vector3 feet, Vector3 dir, float speed, float seconds)
        {
            var st = Stage;
            if (!Ready || st == null || !st.sonicBoom || st.sonicPlayerSize <= 0f) return;
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
            dir.y = 0f;
            if (dir.sqrMagnitude < 1e-4f) return;
            dir.Normalize();
            float s = st.sonicPlayerSize;
            var ep = new ParticleSystem.EmitParams();

            // A ring on the ground at their feet, and one standing ahead at chest height that they burst through.
            ep.position = feet + Vector3.up * 0.04f;
            ep.rotation3D = new Vector3(90f, 0f, 0f);
            ep.startSize = 3.4f * s;
            ep.startLifetime = 0.45f;
            ep.startColor = new Color(1f, 1f, 1f, 0.85f);
            rings.Emit(ep, 1);
            ep.position = feet + Vector3.up * 1.0f + dir * 1.6f;
            ep.rotation3D = Quaternion.LookRotation(dir).eulerAngles;
            ep.startSize = 2.4f * s;
            ep.startLifetime = 0.26f;
            ep.startColor = new Color(1f, 1f, 1f, 0.55f);   // (it's right in front of their eyes: lighter)
            rings.Emit(ep, 1);
            Gfx.PuffRing(feet, Dust, 12, 0.5f, 0.9f * s, 5f);

            // Streaks along the way, at their sides and below the eyes, rushing past as they go.
            Vector3 side = Vector3.Cross(Vector3.up, dir);
            float reach = speed * seconds + 1f;
            int n = Mathf.RoundToInt(22f * s);
            var sp = new ParticleSystem.EmitParams { startColor = Color.white };
            for (int i = 0; i < n; i++)
            {
                float along = Random.Range(0.3f, reach), off = Random.Range(0.55f, 1.5f) * (i % 2 == 0 ? 1f : -1f);
                sp.position = feet + dir * along + side * off + Vector3.up * Random.Range(0.15f, 1.25f);
                sp.velocity = -dir * Random.Range(4f, 6f);
                sp.startSize = Random.Range(0.04f, 0.07f);
                sp.startLifetime = Random.Range(0.3f, 0.45f);
                streaks.Emit(sp, 1);
            }

            Sfx.Play(Sfx.Sound.SonicBoom, feet + dir, 0.9f);
            Sfx.Play(Sfx.Sound.SonicWhoosh, feet + dir, 1f);
            Game.ViewShake.Send(Game.ViewShake.Small);
            PlayerCount++;
            LastAt = feet;
            LastMs = (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000f / System.Diagnostics.Stopwatch.Frequency;
        }

        // ---------- making the systems ----------

        static ParticleSystem MakeSystem(string name, Transform parent, Material mat, int max, bool turn3D, bool size3D)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = max;
            main.gravityModifier = 0f;
            main.startSpeed = 0f;
            main.startLifetime = 0.4f;
            main.startSize = 1f;
            main.startRotation3D = turn3D;
            main.startSize3D = size3D;
            var em = ps.emission;
            em.rateOverTime = 0f;
            var shape = ps.shape;
            shape.enabled = false;
            var ren = go.GetComponent<ParticleSystemRenderer>();
            ren.sharedMaterial = mat;
            ren.shadowCastingMode = ShadowCastingMode.Off;
            ren.receiveShadows = false;
            ren.lightProbeUsage = LightProbeUsage.Off;
            ren.reflectionProbeUsage = ReflectionProbeUsage.Off;
            ps.Play();
            return ps;
        }

        static void Fade(ParticleSystem ps, float startAlpha, float midAlpha)
        {
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(startAlpha, 0f), new GradientAlphaKey(midAlpha, 0.45f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);
        }

        /// <summary>A thin bright ring (at 86% of the half width) with a faint haze inside it: the shock front.</summary>
        static Texture2D RingTexture(int n)
        {
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Sonic Ring" };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n * 0.5f, n * 0.5f)) / (n * 0.5f);
                    float ring = Mathf.Exp(-Mathf.Pow((d - 0.86f) / 0.055f, 2f));
                    float haze = d < 0.86f ? 0.16f * Mathf.Pow(d / 0.86f, 3f) : 0f;
                    float a = Mathf.Clamp01(ring + haze);
                    px[y * n + x] = new Color(1f, 1f, 1f, a);
                }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        /// <summary>The vapour cone's skin: clear at the tip (v 0) and the rim (v 1), misty between, in faint streaks round it.</summary>
        static Texture2D ConeTexture(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Sonic Cone" };
            tex.wrapModeU = TextureWrapMode.Repeat;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = (y + 0.5f) / h;
                float along = v < 0.4f ? Mathf.SmoothStep(0f, 1f, v / 0.4f) : Mathf.SmoothStep(1f, 0f, (v - 0.4f) / 0.6f);
                for (int x = 0; x < w; x++)
                {
                    float streak = 0.65f + 0.35f * Mathf.PerlinNoise(x * 0.9f, 3.7f);
                    px[y * w + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(along * streak * 0.85f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        /// <summary>An open cone along +Z, its tip at z 0.5 and its rim (radius 0.5) at z -0.5, a little bell-shaped; no cap.</summary>
        static Mesh OpenCone(int seg)
        {
            float[] z = { 0.5f, 0.15f, -0.5f };
            float[] rad = { 0.02f, 0.34f, 0.5f };
            float[] v = { 0f, 0.4f, 1f };
            var verts = new Vector3[(seg + 1) * 3];
            var uvs = new Vector2[verts.Length];
            for (int k = 0; k < 3; k++)
                for (int i = 0; i <= seg; i++)
                {
                    float a = i * Mathf.PI * 2f / seg;
                    verts[k * (seg + 1) + i] = new Vector3(Mathf.Cos(a) * rad[k], Mathf.Sin(a) * rad[k], z[k]);
                    uvs[k * (seg + 1) + i] = new Vector2(i / (float)seg * 3f, v[k]);
                }
            var tris = new int[seg * 2 * 6];
            int t = 0;
            for (int k = 0; k < 2; k++)
                for (int i = 0; i < seg; i++)
                {
                    int a = k * (seg + 1) + i, b = a + 1, c = a + seg + 1, d = c + 1;
                    tris[t++] = a; tris[t++] = c; tris[t++] = b;
                    tris[t++] = b; tris[t++] = c; tris[t++] = d;
                }
            var m = new Mesh { name = "Sonic Cone" };
            m.vertices = verts;
            m.uv = uvs;
            m.triangles = tris;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }
}
