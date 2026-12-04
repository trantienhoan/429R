using Game.Locomotion;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.VFX
{
    /// <summary>
    /// Spider web on the player's view (user 2026-12-03, picked "C: Splat + Frame"): the web meter the heart shows as
    /// rings (Player Web), shown on the view as well, the way the slime bomber's paint splats on it.
    /// - Every ring of web is a web splat (a sticky glob in a torn web) on one of five spots round the view. It pops in
    ///   on the side the web ball came from.
    /// - From the third ring the edge of the view starts to web over (one ring of web at 3, two at 4).
    /// - Webbed (all five): the splats link up and the edge web closes in, for as long as the player is stuck.
    /// - When being webbed ends it all tears away outwards. As the web melts, the oldest splat fades first.
    /// - Going down or a new run clears it.
    /// - Each splat has the colour of the web that made it (Player Web's Tint: white for a spider's, purple for the bees'
    ///   poison web, user 2026-12-04); the edge web has the colour of the last web that hit.
    /// It has no rules of its own: it only shows Player Web, so it always matches the heart. The middle of the view stays
    /// clear and nothing on the view shakes (a head-locked shake is unpleasant in VR). It draws over walls like the heart
    /// HUD, just under it. Puts itself on the XR Origin when the game starts. Its pictures, materials and numbers are in
    /// Resources/Web On View Settings (Tools > 429 Game > Player > Set Up Web On View); without that, it does nothing.
    /// </summary>
    [DisallowMultipleComponent]
    public class WebOnView : MonoBehaviour
    {
        private const string HealthFsm = "PlayerHealth";
        private const int FrameSegments = 128;
        private const int FrameRings = 16;
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");

        private enum Leave { None, Melt, Tear, Clear }

        private sealed class Spot
        {
            public Transform transform;
            public MeshRenderer renderer;
            public bool live;
            public float bornAt = -100f;
            public Leave leave;
            public float leaveAt;
            public float leaveAlpha;
            public float alpha;
            public float spin;
            public int picture;
            public Color tint = Color.white;
        }

        private static Vector3 hitFrom;
        private static float hitAt = -100f;

        private Transform head;
        private Transform root;
        private Spot[] spots = new Spot[0];
        private MeshRenderer frameNow;
        private MeshRenderer frameBefore;
        private MaterialPropertyBlock block;
        private bool wasLocked;
        private int level;
        private int levelBefore;
        private float levelAt = -100f;
        private float tearAt = -100f;
        private bool anything;

        /// <summary>
        /// A web ball hit the player from here (its spider, or where it hit): the splat its web makes lands on that side
        /// of the view. Call it right before Player Web's Add.
        /// </summary>
        public static void ReportHit(Vector3 from)
        {
            hitFrom = from;
            hitAt = Time.time;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => hitAt = -100f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AddToPlayer()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            AddNow();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => AddNow();

        // On the XR Origin that has the PlayerHealth FSM (where Player Web goes), once there are settings for it.
        private static void AddNow()
        {
            var settings = WebOnViewSettings.Instance;
            if (settings == null || !settings.show) return;
            var origin = FindAnyObjectByType<XROrigin>();
            if (origin == null || origin.GetComponent<WebOnView>() != null) return;
            foreach (var fsm in origin.GetComponents<PlayMakerFSM>())
            {
                if (fsm.FsmName != HealthFsm) continue;
                origin.gameObject.AddComponent<WebOnView>();
                return;
            }
        }

        private void Update()
        {
            var settings = WebOnViewSettings.Instance;
            int rings = PlayerWeb.Rings;
            bool locked = PlayerWeb.Locked;
            if (settings == null || !settings.show)
            {
                if (root != null) root.gameObject.SetActive(false);
                wasLocked = locked;
                return;
            }
            // Nothing on the view and no web: nothing to do.
            if (!anything && rings == 0 && !locked && !wasLocked) return;
            if (!Build(settings))
            {
                wasLocked = locked;
                return;
            }
            if (!root.gameObject.activeSelf) root.gameObject.SetActive(true);

            float now = Time.time;
            if (wasLocked && !locked) TearAway(now);
            int live = Live();
            if (rings > live) Land(rings - live, now, settings);
            else if (rings < live)
            {
                // Melting takes one ring at a time; several gone at once is going down or a new run.
                if (rings == 0 && live > 1) ClearAll(now);
                else Melt(live - rings, now);
            }
            wasLocked = locked;

            int want = locked ? 3 : Mathf.Clamp(rings - settings.frameFromRings + 1, 0, 2);
            if (want != level && now - tearAt >= settings.tearSeconds)
            {
                levelBefore = level;
                level = want;
                levelAt = now;
            }
            anything = Draw(now, locked, settings);
        }

        // ------------------------------------------------------------------------------------------- what to show

        private int Live()
        {
            int n = 0;
            foreach (var s in spots) if (s.live) n++;
            return n;
        }

        // Count new splats: the first on the spot nearest the side the web ball came from, the rest next to it (a giant
        // web lands all five, one after the other).
        private void Land(int count, float now, WebOnViewSettings settings)
        {
            var side = HitSide(now, settings);
            for (int n = 0; n < count; n++)
            {
                Spot best = null;
                float bestScore = float.MinValue;
                for (int i = 0; i < spots.Length; i++)
                {
                    var s = spots[i];
                    if (s.live) continue;
                    var at = SpotAt(settings, i);
                    float score = Vector2.Dot(side, at.sqrMagnitude > 0.0001f ? at.normalized : Vector2.down);
                    if (s.leave != Leave.None) score -= 0.5f;   // rather a spot that's clear already
                    if (score > bestScore)
                    {
                        bestScore = score;
                        best = s;
                    }
                }
                if (best == null) return;
                best.live = true;
                best.leave = Leave.None;
                best.bornAt = now + n * settings.giantStagger;
                best.spin = Random.Range(0f, 360f);
                best.picture = settings.splatPictures.Length > 0 ? Random.Range(0, settings.splatPictures.Length) : 0;
                best.tint = PlayerWeb.Tint;
            }
        }

        // Which way on the view the hit came from (x right, y up), a little downwards (web balls hit the chest).
        private Vector2 HitSide(float now, WebOnViewSettings settings)
        {
            if (head != null && now - hitAt <= settings.hitReportSeconds)
            {
                var local = head.InverseTransformPoint(hitFrom);
                if (local.sqrMagnitude > 0.0001f)
                {
                    local.Normalize();
                    var side = new Vector2(local.x, local.y - 0.35f);
                    if (side.sqrMagnitude > 0.0001f) return side.normalized;
                }
            }
            return Random.insideUnitCircle.normalized;
        }

        // Count splats melt away, the oldest first.
        private void Melt(int count, float now)
        {
            for (int n = 0; n < count; n++)
            {
                Spot oldest = null;
                foreach (var s in spots)
                {
                    if (s.live && (oldest == null || s.bornAt < oldest.bornAt)) oldest = s;
                }
                if (oldest == null) return;
                Go(oldest, Leave.Melt, now);
            }
        }

        private void ClearAll(float now)
        {
            foreach (var s in spots) if (s.live) Go(s, Leave.Clear, now);
        }

        // Being webbed is over: every splat and the edge web tear away outwards.
        private void TearAway(float now)
        {
            foreach (var s in spots) if (s.live) Go(s, Leave.Tear, now);
            tearAt = now;
            levelBefore = 0;
            level = 0;
            levelAt = -100f;
        }

        private static void Go(Spot s, Leave how, float now)
        {
            s.live = false;
            s.leave = how;
            s.leaveAt = now;
            s.leaveAlpha = s.alpha;
        }

        // ------------------------------------------------------------------------------------------- drawing

        // Returns whether anything is still on the view.
        private bool Draw(float now, bool locked, WebOnViewSettings settings)
        {
            bool showing = false;
            for (int i = 0; i < spots.Length; i++) showing |= DrawSpot(spots[i], i, now, locked, settings);

            float tear = settings.tearSeconds > 0f ? (now - tearAt) / settings.tearSeconds : 1f;
            if (tear >= 0f && tear < 1f)
            {
                // The webbed edge tears outwards and fades.
                float k = tear;
                frameNow.transform.localScale = new Vector3(1f + 0.35f * k, 1f + 0.35f * k, 1f);
                ShowFrame(frameNow, 3, settings.webbedFrameOpacity * (1f - k) * (1f - k), settings);
                ShowFrame(frameBefore, 0, 0f, settings);
                return true;
            }
            frameNow.transform.localScale = Vector3.one;
            float fade = settings.frameFadeSeconds > 0f ? Mathf.Clamp01((now - levelAt) / settings.frameFadeSeconds) : 1f;
            ShowFrame(frameNow, level, FrameOpacity(level, settings) * fade, settings);
            ShowFrame(frameBefore, levelBefore, fade < 1f ? FrameOpacity(levelBefore, settings) * (1f - fade) : 0f, settings);
            return showing || level != 0 || fade < 1f;
        }

        private static float FrameOpacity(int frameLevel, WebOnViewSettings settings) =>
            frameLevel <= 0 ? 0f : frameLevel >= 3 ? settings.webbedFrameOpacity : settings.frameOpacity;

        private bool DrawSpot(Spot s, int index, float now, bool locked, WebOnViewSettings settings)
        {
            var at = SpotAt(settings, index);
            float alpha, scale, drop = 0f;
            if (s.live)
            {
                float t = now - s.bornAt;
                if (t < 0f)
                {
                    Hide(s);
                    return true;
                }
                float grow = settings.growSeconds > 0f ? Mathf.Clamp01(t / settings.growSeconds) : 1f;
                float pop = settings.popSeconds > 0f ? Mathf.Clamp01(t / settings.popSeconds) : 1f;
                scale = grow * (1f + settings.popSize * Mathf.Sin(pop * Mathf.PI));
                alpha = locked ? settings.webbedSplatOpacity : settings.splatOpacity;
            }
            else if (s.leave != Leave.None)
            {
                float seconds = s.leave == Leave.Melt ? settings.meltSeconds : s.leave == Leave.Tear ? settings.tearSeconds : settings.clearSeconds;
                float k = seconds > 0f ? (now - s.leaveAt) / seconds : 1f;
                if (k >= 1f)
                {
                    s.leave = Leave.None;
                    Hide(s);
                    return false;
                }
                switch (s.leave)
                {
                    case Leave.Melt:
                        alpha = s.leaveAlpha * (1f - k);
                        drop = settings.meltSlide * k * k;
                        scale = 1f + 0.1f * k;
                        break;
                    case Leave.Tear:
                        alpha = s.leaveAlpha * (1f - k) * (1f - k);
                        at *= 1f + settings.tearPush * k;
                        scale = 1f + 0.25f * k;
                        break;
                    default:
                        alpha = s.leaveAlpha * (1f - k);
                        scale = 1f;
                        break;
                }
            }
            else
            {
                Hide(s);
                return false;
            }

            // On the flat screen in front of the eyes, at Distance, facing them (so splats and the edge web line up).
            float yaw = Mathf.Clamp(at.x, -80f, 80f) * Mathf.Deg2Rad;
            float pitch = Mathf.Clamp(at.y, -80f, 80f) * Mathf.Deg2Rad;
            var p = new Vector3(Mathf.Tan(yaw), Mathf.Tan(pitch) / Mathf.Cos(yaw), 1f) * settings.distance;
            p.y -= drop;
            float size = 2f * Mathf.Tan(settings.splatDegrees * 0.5f * Mathf.Deg2Rad) * p.magnitude * scale;
            s.transform.localPosition = p;
            s.transform.localRotation = Quaternion.LookRotation(p, Vector3.up) * Quaternion.Euler(0f, 0f, s.spin);
            s.transform.localScale = new Vector3(size, size, 1f);
            s.alpha = alpha;
            var picture = settings.splatPictures.Length > 0 ? settings.splatPictures[Mathf.Clamp(s.picture, 0, settings.splatPictures.Length - 1)] : null;
            Paint(s.renderer, picture, alpha, s.tint);
            return true;
        }

        private static Vector2 SpotAt(WebOnViewSettings settings, int index) =>
            settings.spots != null && index < settings.spots.Length ? settings.spots[index] : Vector2.down * 25f;

        private static void Hide(Spot s)
        {
            s.alpha = 0f;
            if (s.renderer.enabled) s.renderer.enabled = false;
        }

        private void ShowFrame(MeshRenderer frame, int frameLevel, float alpha, WebOnViewSettings settings)
        {
            var pictures = settings.framePictures;
            var picture = frameLevel >= 1 && pictures != null && frameLevel <= pictures.Length ? pictures[frameLevel - 1] : null;
            if (picture == null || alpha <= 0.001f)
            {
                if (frame.enabled) frame.enabled = false;
                return;
            }
            Paint(frame, picture, alpha, PlayerWeb.Tint);
        }

        private void Paint(MeshRenderer part, Texture picture, float alpha, Color tint)
        {
            if (picture == null || alpha <= 0.001f)
            {
                if (part.enabled) part.enabled = false;
                return;
            }
            block ??= new MaterialPropertyBlock();
            part.GetPropertyBlock(block);
            block.SetTexture(MainTexId, picture);
            block.SetColor(ColorId, new Color(tint.r, tint.g, tint.b, alpha));
            part.SetPropertyBlock(block);
            if (!part.enabled) part.enabled = true;
        }

        // ------------------------------------------------------------------------------------------- the parts

        // The splats and the edge web, under the headset camera (made the first time there's web, and again if the
        // camera was replaced). False when there's no camera or no materials yet.
        private bool Build(WebOnViewSettings settings)
        {
            if (root != null && head != null && settings.splatMaterial != null && settings.frameMaterial != null) return true;
            if (settings.splatMaterial == null || settings.frameMaterial == null) return false;
            var origin = GetComponent<XROrigin>();
            var cam = origin != null && origin.Camera != null ? origin.Camera : Camera.main;
            if (cam == null) return false;
            if (root != null) Destroy(root.gameObject);
            head = cam.transform;
            root = new GameObject("Web On View").transform;
            root.SetParent(head, false);

            var quad = QuadMesh();
            int count = settings.spots != null ? settings.spots.Length : 0;
            spots = new Spot[count];
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Web Splat " + (i + 1));
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = quad;
                var part = Renderer(go, settings.splatMaterial);
                spots[i] = new Spot { transform = go.transform, renderer = part };
            }
            var ring = FrameMesh(settings);
            frameNow = FramePart("Web Frame", ring, settings.frameMaterial);
            frameBefore = FramePart("Web Frame (fading)", ring, settings.frameMaterial);
            level = 0;
            levelBefore = 0;
            return true;
        }

        private MeshRenderer FramePart(string name, Mesh mesh, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            return Renderer(go, material);
        }

        private static MeshRenderer Renderer(GameObject go, Material material)
        {
            var part = go.AddComponent<MeshRenderer>();
            part.sharedMaterial = material;
            part.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            part.receiveShadows = false;
            part.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            part.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            part.allowOcclusionWhenDynamic = false;
            part.enabled = false;
            return part;
        }

        // A 1 x 1 square facing -Z (towards the eyes once turned to face them), white vertex colours for the shader.
        private static Mesh QuadMesh()
        {
            var mesh = new Mesh { name = "Web Splat Quad" };
            mesh.vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f) };
            mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
            mesh.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            mesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            mesh.RecalculateBounds();
            return mesh;
        }

        // A flat ring at Distance in front of the eyes, from Frame Inner to Frame Outer degrees off the middle (the middle
        // of the view isn't drawn at all), mapped round: u = the angle (0 = right, going up), v = degrees off the middle.
        private static Mesh FrameMesh(WebOnViewSettings settings)
        {
            int columns = FrameSegments + 1, rows = FrameRings + 1;
            var vertices = new Vector3[columns * rows];
            var uv = new Vector2[vertices.Length];
            var colours = new Color[vertices.Length];
            float inner = Mathf.Clamp(settings.frameInnerDegrees, 1f, 80f), outer = Mathf.Clamp(settings.frameOuterDegrees, inner + 1f, 85f);
            for (int r = 0; r < rows; r++)
            {
                float v = r / (float)FrameRings;
                float radius = Mathf.Tan(Mathf.Lerp(inner, outer, v) * Mathf.Deg2Rad) * settings.distance;
                for (int c = 0; c < columns; c++)
                {
                    float u = c / (float)FrameSegments;
                    float angle = u * Mathf.PI * 2f;
                    int i = r * columns + c;
                    vertices[i] = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, settings.distance);
                    uv[i] = new Vector2(u, v);
                    colours[i] = Color.white;
                }
            }
            var triangles = new int[FrameSegments * FrameRings * 6];
            int t = 0;
            for (int r = 0; r < FrameRings; r++)
            {
                for (int c = 0; c < FrameSegments; c++)
                {
                    int a = r * columns + c, b = a + 1, d = a + columns, e = d + 1;
                    triangles[t++] = a; triangles[t++] = d; triangles[t++] = b;
                    triangles[t++] = b; triangles[t++] = d; triangles[t++] = e;
                }
            }
            var mesh = new Mesh { name = "Web Frame Ring" };
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.colors = colours;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            return mesh;
        }

        private void OnDestroy()
        {
            if (root != null) Destroy(root.gameObject);
        }
    }
}
