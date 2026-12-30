using System.Collections;
using System.Collections.Generic;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using UnityEngine;

namespace Game.Adventure
{
    /// <summary>
    /// The tree's leaf shield (The Last Garden, 2026-12-28): as the rooftop tree bends, light runs up from its
    /// roots and opens into a translucent canopy across the roof. A ripple runs over it where the first giant's fist comes down,
    /// it gives a little, and when the tree really takes the blow (Giant Smash says so) it cracks and breaks outward with the
    /// tree. Only a picture and two sounds: who is saved, the giants, the tree's health and the fruits are Giant Smash's and
    /// Last Gift's own. The Knight's view never moves. A tree that falls before the blow takes the light with it: it fades,
    /// nothing breaks. It stands on its own, so that the rooftop's end can't cut it short. (Tree Echo starts and opens it.)
    /// </summary>
    public class LeafShield : MonoBehaviour
    {
        public enum Step { Waiting, Opening, Up, Hit, Broken, Fading }

        private const int Leaves = 4, Across = 16, Along = 7;
        // Four continuous quarters. The outer scallops are beyond the covered radius.
        private const float Half = 45f;
        private const float OpenSeconds = 0.9f, CrackSeconds = 0.14f, BrokenSeconds = 1.25f, FadeSeconds = 0.45f, Longest = 14f;

        private static readonly int OpenId = Shader.PropertyToID("_Open"), FadeId = Shader.PropertyToID("_Fade"),
            HitId = Shader.PropertyToID("_Hit"), CrackId = Shader.PropertyToID("_Crack"), BurstId = Shader.PropertyToID("_Burst");

        public static LeafShield Current { get; private set; }

        /// <summary>For tests.</summary>
        public Step Now { get; private set; }
        public int Hits { get; private set; }
        public float Open { get; private set; }
        public Vector3 Middle => transform.position;

        private GardenSettings set;
        private Transform tree;
        private FsmFloat health;
        private MeshRenderer look;
        private Mesh mesh;
        private Material paint;
        private Vector4 hit = new(0f, 1f, 0f, -1f);
        private readonly List<Transform> palms = new();
        private readonly List<float> heights = new();
        private float radius;
        private float since, hitAt = -1f, brokenAt = -1f, give, giveSpeed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        /// <summary>The giants are coming: it's made now, unseen, so that nothing has to be made at the blow.</summary>
        public static LeafShield Begin(PlayMakerFSM treeHealth)
        {
            if (Current != null) Destroy(Current.gameObject);
            Current = null;
            if (!GardenSettings.ShieldOn || treeHealth == null) return null;
            var made = new GameObject("Leaf Shield").AddComponent<LeafShield>();
            Current = made;
            made.set = GardenSettings.I;
            made.tree = treeHealth.transform;
            made.health = treeHealth.FsmVariables.FindFsmFloat("health");
            made.Make();
            return made;
        }

        private bool Alive => tree != null && health != null && health.Value > 0f;

        private void Make()
        {
            since = Time.time;
            // Capture the standing crown once, before TreeEcho tilts it. Never follow the headset.
            var foot = tree.position;
            float apex = foot.y + 3.1f + set.shieldSize;
            foreach (var skin in tree.GetComponentsInChildren<SkinnedMeshRenderer>())
                if (skin.enabled && skin.sharedMesh != null && Game.Story.SeedTreeLeaves.LeafSubmesh(skin) >= 0)
                    apex = Mathf.Max(apex, skin.bounds.max.y + 0.5f);
            transform.position = new Vector3(foot.x, apex - set.shieldSize, foot.z);
            radius = RoofRadius(foot);
            mesh = Clover(radius, set.shieldSize);
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            look = gameObject.AddComponent<MeshRenderer>();
            paint = new Material(set.shieldPaint);
            look.sharedMaterial = paint;
            look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            look.receiveShadows = false;
            look.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            look.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            Paint();
            GiantSmash.TreeSaved += OnSaved;
        }

        private static float RoofRadius(Vector3 foot)
        {
            // The long south arm is asymmetric. Include the furthest corner of every floor
            // slab in world metres, excluding fall triggers, walls and the scenery.
            float reach = 8f;
            var roof = Game.Gates.GateExit.Global("Rooftop_Base");
            if (roof != null)
                foreach (var slab in roof.GetComponentsInChildren<BoxCollider>(true))
                {
                    if (slab.isTrigger || slab.name is not ("North" or "South" or "East" or "West")) continue;
                    for (int x = -1; x <= 1; x += 2)
                        for (int z = -1; z <= 1; z += 2)
                        {
                            var corner = slab.center + new Vector3(x * slab.size.x, 0f, z * slab.size.z) * 0.5f;
                            var delta = slab.transform.TransformPoint(corner) - foot;
                            delta.y = 0f;
                            reach = Mathf.Max(reach, delta.magnitude);
                        }
                }
            return reach * 1.04f;
        }

        public void Raise()
        {
            if (Now != Step.Waiting) return;
            Now = Step.Opening;
            FindPalms();
            StartCoroutine(Opening());
        }

        private IEnumerator Opening()
        {
            var protect = ProtectSettings.I;
            var band = protect != null ? protect.band : null;
            StartCoroutine(Light(band));
            yield return new WaitForSeconds(set.shieldRun);
            if (Now != Step.Opening) yield break;
            Game.Bonus.TrialSound.Play(set.shieldSound, transform.position + Vector3.up, 0.45f, 1.1f, 0f, 8f);
            for (float t = 0f; t < 1f && Now is Step.Opening or Step.Hit; t += Time.deltaTime / OpenSeconds)
            {
                Open = 1f - (1f - t) * (1f - t);
                yield return null;
            }
            Open = 1f;
            if (Now == Step.Opening) Now = Step.Up;
        }

        // Three lines of light from the roots, round the trunk to the crown, where
        // they stay: it hangs from the tree.
        private IEnumerator Light(Material band)
        {
            if (band == null || tree == null) yield break;
            const int lines = 3, n = 24;
            var all = new LineRenderer[lines];
            for (int k = 0; k < lines; k++)
            {
                var line = all[k] = new GameObject("Light From The Roots").AddComponent<LineRenderer>();
                line.transform.SetParent(transform, false);
                line.sharedMaterial = band;
                line.useWorldSpace = true;
                line.positionCount = n;
                line.numCapVertices = 2;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                line.receiveShadows = false;
            }
            var ways = new Vector3[n];
            float from = Time.time;
            while (Now is Step.Opening or Step.Up or Step.Hit && tree != null)
            {
                for (int k = 0; k < lines; k++)
                {
                    float age = Time.time - from - 0.08f * k, run = Mathf.Clamp01(age / set.shieldRun);
                    for (int i = 0; i < n; i++) ways[i] = Way(run * i / (n - 1f), k - 1);
                    all[k].SetPositions(ways);
                    float glow = Mathf.Lerp(1f, 0.4f, Mathf.Clamp01((age - set.shieldRun) / 0.8f));
                    all[k].startWidth = 0.1f;
                    all[k].endWidth = Mathf.Lerp(0.34f, 0.05f, run * run);
                    all[k].startColor = set.green * (glow * 0.5f);
                    all[k].endColor = set.green * glow;
                }
                yield return null;
            }
            foreach (var line in all) if (line != null) Destroy(line.gameObject);
        }

        // How far from its middle the tree's bark is, by height (metres): wide roots, a narrow waist, the branches apart.
        private static readonly Vector2[] Bark = { new(0.15f, 1.75f), new(0.45f, 1.2f), new(0.8f, 0.75f), new(1.2f, 0.55f), new(1.9f, 0.85f), new(2.6f, 1.25f) };

        private Vector3 Way(float s, int side)
        {
            const float turn = 0.66f;
            var to = Quaternion.AngleAxis(side * 120f, Vector3.up) * Vector3.forward;
            Vector3 Up(float up)
            {
                float at = up * (Bark.Length - 1);
                int i = Mathf.Min(Bark.Length - 2, (int)at);
                var bark = Vector2.Lerp(Bark[i], Bark[i + 1], at - i);
                float round = side * 34f * (1f - 0.4f * up) + 9f * Mathf.Sin(up * 7f + side * 2f);
                return tree.position + tree.up * bark.x + Quaternion.AngleAxis(round, Vector3.up) * to * bark.y;
            }
            if (s <= turn) return Up(s / turn);
            var a = Up(1f);
            var c = transform.position + Vector3.up * (set.shieldSize * transform.localScale.y);
            var b = Vector3.Lerp(a, c, 0.4f) + Vector3.up * 0.7f;
            float t = (s - turn) / (1f - turn);
            return Vector3.Lerp(Vector3.Lerp(a, b, t), Vector3.Lerp(b, c, t), t);
        }

        private void FindPalms()
        {
            foreach (var giant in FindObjectsByType<Game.Enemies.GiantPumpkin>(FindObjectsSortMode.None))
                foreach (var bone in giant.GetComponentsInChildren<Transform>())
                    if (bone.name is "palm.L" or "palm.R") { palms.Add(bone); heights.Add(bone.position.y); }
        }

        // A fist that comes down on it, the first one only: a ripple from there, and it gives.
        private void Fists(float dt)
        {
            for (int i = 0; i < palms.Count; i++)
            {
                if (palms[i] == null) continue;
                var at = palms[i].position;
                float down = (heights[i] - at.y) / dt;
                heights[i] = at.y;
                if (Now is not (Step.Opening or Step.Up) || Open < 0.3f || down < 2f) continue;
                var relative = at - transform.position;
                float distance = new Vector2(relative.x, relative.z).magnitude;
                if (distance > radius || relative.y < 0f || relative.y > Surface(relative).y + set.shieldReach) continue;
                Struck(at - transform.position);
            }
        }

        private Vector3 Surface(Vector3 offset)
        {
            offset.y = 0f;
            offset = Vector3.ClampMagnitude(offset, radius);
            offset.y = HeightAt(offset.magnitude / radius, set.shieldSize);
            return offset;
        }

        private static float HeightAt(float t, float rise) => rise * (1f - 0.74f * t * t);

        private void Struck(Vector3 from)
        {
            if (hitAt >= 0f) return;
            Now = Step.Hit;
            Hits++;
            hitAt = Time.time;
            from = Surface(from);
            hit = transform.InverseTransformDirection(from.normalized);
            giveSpeed = -1.6f;
            Game.Bonus.TrialSound.Play(set.shieldHitSound, transform.position + from, 0.6f, 0.75f, 0f, 8f);
        }

        // The tree takes the blow for the Knight and breaks: so does this, a moment after its cracks open.
        private void OnSaved(GameObject saved)
        {
            GiantSmash.TreeSaved -= OnSaved;
            if (Now is Step.Broken or Step.Fading) return;
            if (Now == Step.Waiting) { Destroy(gameObject); return; }
            if (hitAt < 0f) Struck(Nearest() - transform.position);
            Open = 1f;
            Now = Step.Broken;
            brokenAt = Time.time;
            Game.Bonus.TrialSound.Play(set.shieldBreakSound, transform.position + Vector3.up * set.shieldSize, 0.6f, 0.85f, CrackSeconds, 8f);
        }

        private Vector3 Nearest()
        {
            var best = transform.position + transform.forward + Vector3.up * 2f;
            float far = float.MaxValue;
            foreach (var p in palms)
            {
                if (p == null || (p.position - transform.position).sqrMagnitude >= far) continue;
                far = (p.position - transform.position).sqrMagnitude;
                best = p.position;
            }
            return best;
        }

        private void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;
            if (Now is not (Step.Broken or Step.Fading) && (!Alive || Time.time - since > Longest))
            {
                // It fell before the blow (or the blow never came): the light goes out.
                if (Now == Step.Waiting) { Destroy(gameObject); return; }
                Now = Step.Fading;
                brokenAt = Time.time;
            }
            if (Now is Step.Broken && Time.time - brokenAt > CrackSeconds + BrokenSeconds || Now == Step.Fading && Time.time - brokenAt > FadeSeconds)
            {
                Destroy(gameObject);
                return;
            }
            if (Now is Step.Opening or Step.Up or Step.Hit)
            {
                Fists(dt);
            }
            giveSpeed += (-give * 160f - giveSpeed * 11f) * dt;
            give += giveSpeed * dt;
            transform.localScale = new Vector3(1f - give * 0.4f, 1f + give, 1f - give * 0.4f);
            Paint();
        }

        private void Paint()
        {
            // (Unseen until it opens, but drawn once, far too small to see: its shader is ready when the light comes.)
            paint.SetFloat(OpenId, Now == Step.Waiting ? 0.002f : Open);
            paint.SetFloat(FadeId, Now == Step.Fading ? Mathf.Clamp01((Time.time - brokenAt) / FadeSeconds) : 0f);
            float broken = Now == Step.Broken ? Time.time - brokenAt : -1f;
            paint.SetFloat(CrackId, broken < 0f ? 0f : Mathf.Clamp01(broken / CrackSeconds));
            paint.SetFloat(BurstId, broken < CrackSeconds ? -1f : broken - CrackSeconds);
            hit.w = hitAt < 0f ? -1f : Time.time - hitAt;
            paint.SetVector(HitId, hit);
        }

        private void OnDestroy()
        {
            GiantSmash.TreeSaved -= OnSaved;
            if (Current == this) Current = null;
            if (mesh != null) Destroy(mesh);
            if (paint != null) Destroy(paint);
        }

        // ------------------------------------------------------------------------------------------------ its shape

        /// <summary>A clover on a dome of this size, open below: four leaves like hearts, each in small pieces that share no corner,
        /// so that the shader can throw every piece on its own.</summary>
        public static Mesh Clover(float size, float rise = 2.1f)
        {
            var places = new List<Vector3>();
            var uv0 = new List<Vector4>();
            var uv1 = new List<Vector4>();
            var uv2 = new List<Vector3>();
            var corners = new List<int>();
            for (int leaf = 0; leaf < Leaves; leaf++)
            {
                float middle = 45f + 90f * leaf;
                // Where a corner of the net lies: a little off its place, but never off the rib, the rim or the middle.
                (float v, float t) Corner(int i, int j)
                {
                    float v = -1f + 2f * i / Across, t = (float)j / Along;
                    bool inside = j > 0 && j < Along;
                    if (inside && i > 0 && i < Across && i != Across / 2) v += (Chance(leaf, i, j) - 0.5f) * 1.3f / Across;
                    if (inside && i > 0 && i < Across) t += (Chance(leaf + 7, i, j) - 0.5f) * 0.75f / Along;
                    return (v, t);
                }
                for (int i = 0; i < Across; i++)
                {
                    for (int j = 0; j < Along; j++)
                    {
                        // Every field of the net is two pieces with three corners, cut one way or the other.
                        var one = Corner(i, j);
                        var two = Corner(i + 1, j);
                        var three = Corner(i, j + 1);
                        var four = Corner(i + 1, j + 1);
                        if (Chance(leaf + 21, i, j) < 0.5f) { Piece(one, three, two, i * 2, j); Piece(two, three, four, i * 2 + 1, j); }
                        else { Piece(one, three, four, i * 2, j); Piece(one, four, two, i * 2 + 1, j); }
                    }
                }

                void Piece((float v, float t) a, (float v, float t) b, (float v, float t) c, int i, int j)
                {
                    float chance = Chance(leaf + 13, i, j);
                    var sum = Vector3.zero;
                    for (int k = 0; k < 3; k++)
                    {
                        var (v, t) = k == 0 ? a : k == 1 ? b : c;
                        float side = Mathf.Abs(v), extent = size * Outline(side), distance = extent * t;
                        float round = (middle + Half * v) * Mathf.Deg2Rad;
                        var p = new Vector3(distance * Mathf.Sin(round), HeightAt(distance / size, rise), distance * Mathf.Cos(round));
                        sum += p;
                        float wide = distance * Half * Mathf.Deg2Rad;
                        corners.Add(places.Count);
                        places.Add(p);
                        uv0.Add(new Vector4(v, t, side * wide, Mathf.Min(extent - distance, (1f - side) * wide)));
                        uv1.Add(new Vector4(k == 0 ? 1f : 0f, k == 1 ? 1f : 0f, chance, leaf / (float)Leaves));
                    }
                    for (int k = 0; k < 3; k++) uv2.Add(sum / 3f);
                }
            }
            var made = new Mesh { name = "Leaf Shield" };
            made.SetVertices(places);
            made.SetUVs(0, uv0);
            made.SetUVs(1, uv1);
            made.SetUVs(2, uv2);
            made.SetTriangles(corners, 0);
            // (Room for its pieces to fly.)
            made.bounds = new Bounds(Vector3.zero, Vector3.one * (size + 4f) * 2f);
            made.UploadMeshData(true);
            return made;
        }

        // A notch down each rib and two rounded lobes, with shared radial seams.
        private static float Outline(float v) => 1f + 0.10f * Mathf.Sin(v * Mathf.PI);

        private static float Chance(int a, int b, int c)
        {
            uint h = (uint)(a * 374761393 + b * 668265263 + c * 1274126177);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
        }
    }
}
