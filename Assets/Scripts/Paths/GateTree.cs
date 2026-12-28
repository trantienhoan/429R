using System.Collections.Generic;
using System.Linq;
using Game.Adventure;
using Game.Combat;
using UnityEngine;

namespace Game.Paths
{
    /// <summary>
    /// A decorated pine in place of a stone that blocks a gate (Gate Trees.asset). It's only the look, the shape to hit and the
    /// price board: the Seed Lock on the same object keeps the price, the payment, the saved unlock and the circle, so old
    /// slots are as they were. The Seed Lock puts it on itself as it wakes.
    /// - Hit: snow falls off, its ornaments rattle, and a green and gold board opens at eye level: what's behind, what it costs,
    ///   how much of that the player has, and BACK. A hit never pays; more hits only rattle it.
    /// - Paid: the tree folds up into green sparks and snow. Nothing of it is left on the way.
    /// </summary>
    [DisallowMultipleComponent]
    public class GateTree : MonoBehaviour
    {
        private SeedLock seal;
        private GateTreeSettings set;
        private Transform tree;
        private int gate;
        private float shaken, shakenAt = -9f, foldAt = -1f, opensAfter;
        private Vector3 shakeAxis = Vector3.right, treeSize;
        private ChoiceBoard board;

        /// <summary>For the checks.</summary>
        public ChoiceBoard Board => board;
        public bool Folding => foldAt >= 0f;

        /// <summary>Turns this stone into its tree, or returns null (trees off, or a seal of another kind).</summary>
        public static GateTree Dress(SeedLock seal)
        {
            if (!GateTreeSettings.On || seal.CubeBool == null || !seal.CubeBool.StartsWith("Cube_") || !int.TryParse(seal.CubeBool.Substring(5), out int gate)) return null;
            var made = seal.gameObject.AddComponent<GateTree>();
            made.seal = seal;
            made.set = GateTreeSettings.I;
            made.gate = gate;
            made.Build();
            return made;
        }

        // ------------------------------------------------------------------------------------------------ the tree

        private void Build()
        {
            // The stone goes on being there for its FSMs, unseen; its box makes way for the tree's own shape.
            float foot = -1.2f;
            foreach (var r in GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = true;
            foreach (var c in GetComponentsInChildren<Collider>(true))
            {
                if (c.isTrigger || !c.enabled) continue;
                // (The third stone lies on its side.)
                if (c is BoxCollider box) foot = transform.TransformPoint(box.center).y - transform.position.y - box.size.y * 0.5f * transform.lossyScale.y;
                c.enabled = false;
            }
            var holder = new GameObject("Tree").transform;
            holder.SetParent(transform, false);
            // (In metres, upright, its foot where the stone's was, its front to the middle of the rooftop.)
            var scale = transform.lossyScale;
            holder.localScale = Vector3.one / Mathf.Max(0.0001f, scale.y);
            holder.position = transform.position + Vector3.up * foot;
            var front = Vector3.ProjectOnPlane(transform.parent != null ? transform.parent.position - transform.position : -transform.position, Vector3.up);
            if (front.sqrMagnitude < 1f) front = Vector3.ProjectOnPlane(-transform.position, Vector3.up);
            holder.rotation = Quaternion.LookRotation(front.sqrMagnitude > 0.01f ? front : Vector3.forward);
            holder.position -= holder.forward * set.back;
            tree = holder;

            var pine = ModelLook.Make(set.pine, tree, set.height, true);
            bool dressed = Game.Themes.ThemeState.Is("Christmas");
            if (pine != null)
            {
                pine.enabled = false;
                if (set.pineMaterial != null)
                    foreach (var r in pine.GetComponentsInChildren<Renderer>()) r.sharedMaterial = set.pineMaterial;
                // As wide as the way it blocks.
                var box = new Bounds(tree.position, Vector3.zero);
                foreach (var r in pine.GetComponentsInChildren<Renderer>()) box.Encapsulate(r.bounds);
                float wide = Mathf.Max(0.1f, Mathf.Max(box.size.x, box.size.z)), by = Mathf.Clamp(set.width / wide, 0.7f, 1.6f);
                pine.transform.localScale = Vector3.Scale(pine.transform.localScale, new Vector3(by, 1f, by));
                // (User 2026-12-25: "don't show its trunk, let the leave cover the ground": it stands in the floor up to its leaves.)
                pine.transform.position += Vector3.down * (set.height * set.sunk);
                if (dressed) Trim(pine.GetComponentInChildren<MeshFilter>().transform);
            }
            if (dressed) Hang();

            // To hit, and to stand in the way: a plain cone, upright whichever way the stone lies. It doesn't shake with the tree.
            var stands = new GameObject("Shape") { layer = gameObject.layer, tag = gameObject.tag }.transform;
            stands.SetParent(transform, false);
            stands.localScale = holder.localScale;
            stands.SetPositionAndRotation(holder.position, holder.rotation);
            var shape = stands.gameObject.AddComponent<MeshCollider>();
            shape.convex = true;
            shape.sharedMesh = Cone(set.width * 0.47f, 0.28f, 0f, set.height * (0.92f - set.sunk));
            // (The same hole in the floor's NavMesh as the stone's: Seed Lock leaves it to this one.)
            var hole = stands.gameObject.AddComponent<UnityEngine.AI.NavMeshObstacle>();
            hole.shape = UnityEngine.AI.NavMeshObstacleShape.Box;
            hole.center = Vector3.up * 1.2f;
            hole.size = new Vector3(set.width * 0.9f, 2.4f, set.width * 0.9f);
            hole.carving = true;
            hole.carveOnlyStationary = false;
        }

        // The snow, ribbons, lights and star, in the pine's own space.
        private void Trim(Transform on)
        {
            var of = set.Of(gate);
            if (of == null || of.trim == null) return;
            var part = new GameObject("Trim");
            part.transform.SetParent(on, false);
            part.AddComponent<MeshFilter>().sharedMesh = of.trim;
            var look = part.AddComponent<MeshRenderer>();
            look.sharedMaterials = set.trimMaterials;
            look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            look.receiveShadows = false;
        }

        // The pine's four skirts, as shares of its height and of its width: rim height, rim radius, top.
        private static readonly Vector3[] Skirts = { new(0.164f, 0.5f, 0.545f), new(0.351f, 0.42f, 0.697f), new(0.539f, 0.325f, 0.848f), new(0.727f, 0.232f, 1f) };

        // How far from the middle something hangs clear of the branches at this height (metres): off the skirt there, or off the
        // rim just above it.
        private float Reach(float high)
        {
            float most = 0f, h = high / set.height + set.sunk;
            foreach (var s in Skirts)
                if (h > s.x - 0.1f && h < s.z) most = Mathf.Max(most, s.y * (s.z - Mathf.Max(h, s.x)) / (s.z - s.x));
            return most * set.width;
        }

        private void Hang()
        {
            var of = set.Of(gate);
            if (of == null) return;
            foreach (var o in of.ornaments)
            {
                if (o == null || o.look == null) continue;
                float high = o.high * (1f + set.things) * 0.5f, r = Reach(high) + o.off * set.things;
                var at = new GameObject("Ornament").transform;
                at.SetParent(tree, false);
                at.localPosition = Quaternion.Euler(0f, o.round, 0f) * Vector3.forward * r + Vector3.up * high;
                at.localRotation = Quaternion.Euler(0f, o.round, 0f) * Quaternion.Euler(0f, 0f, o.turn.z) * Quaternion.Euler(o.turn.x, o.turn.y, 0f);
                var look = ModelLook.Make(o.look, at, o.size * set.things);
                if (look == null) continue;
                look.enabled = false;
                if (o.wears != null)
                    foreach (var part in look.GetComponentsInChildren<Renderer>()) part.sharedMaterial = o.wears;
                if (o.glow > 0f) look.Glow(o.glow);
            }
        }

        private static readonly Dictionary<string, Mesh> cones = new();

        private static Mesh Cone(float low, float top, float from, float to)
        {
            string key = $"{low:0.000} {top:0.000} {from:0.000} {to:0.000}";
            if (cones.TryGetValue(key, out var have) && have != null) return have;
            const int sides = 10;
            var at = new Vector3[sides * 2];
            var tris = new int[sides * 6 + (sides - 2) * 6];
            int n = 0;
            for (int i = 0; i < sides; i++)
            {
                var way = Quaternion.Euler(0f, i * 360f / sides, 0f) * Vector3.forward;
                at[i] = way * low + Vector3.up * from;
                at[i + sides] = way * top + Vector3.up * to;
                int j = (i + 1) % sides;
                foreach (int t in new[] { i, i + sides, j, j, i + sides, j + sides }) tris[n++] = t;
                if (i < 1 || i > sides - 2) continue;
                foreach (int t in new[] { 0, i, i + 1, sides, sides + i + 1, sides + i }) tris[n++] = t;
            }
            var mesh = new Mesh { name = "Gate Tree Shape", vertices = at, triangles = tris };
            mesh.RecalculateBounds();
            return cones[key] = mesh;
        }

        // ------------------------------------------------------------------------------------------------ hit

        /// <summary>It was hit: it shakes, and its board opens (unless another one is up).</summary>
        public void Hit()
        {
            if (Folding) return;
            if (Time.time > shakenAt + 0.35f) Shake();
            if (board != null || Time.time < opensAfter || ChoiceBoard.IsOpen || GatePicker.IsOpen || FreePlay.On) return;
            // (An arrow from far off only shakes it: a board closes past that anyway.)
            if (Camera.main != null && Away() > seal.HideDistance) return;
            Show();
        }

        private void Shake()
        {
            shakenAt = Time.time;
            shaken = 1f;
            var head = Camera.main != null ? Camera.main.transform.position : transform.position + tree.forward;
            var way = Vector3.ProjectOnPlane(transform.position - head, Vector3.up);
            shakeAxis = tree.InverseTransformDirection(Vector3.Cross(Vector3.up, way.sqrMagnitude > 0.01f ? way.normalized : Vector3.forward));
            var from = tree.position + Vector3.up * (set.height * 0.42f);
            if (set.shakeEffect != null) EffectPool.Play(set.shakeEffect, from - way.normalized * 0.5f, set.shakeSize);
            if (set.shakeSounds.Length > 0) Bonus.TrialSound.Play(set.shakeSounds[Random.Range(0, set.shakeSounds.Length)], from, 0.7f);
            var of = set.Of(gate);
            if (of != null) Bonus.TrialSound.Play(of.rattle, from, of.volume);
        }

        private void Show()
        {
            var pay = new List<ChoiceBoard.Choice>();
            var prices = seal.Prices;
            for (int i = 0; i < prices.Count; i++)
            {
                var p = prices[i];
                if (p == null || p.item == null) continue;
                int have = seal.Has(i);
                pay.Add(new ChoiceBoard.Choice
                {
                    id = "pay" + i, title = $"PAY {p.amount} {p.item.DisplayName.ToUpperInvariant()}", line = $"You have {have}.",
                    model = p.item.WorldPrefab, sure = "SURE?", colour = have >= p.amount ? new Color(0.36f, 0.79f, 0.23f) : null,
                });
            }
            if (pay.Count == 0) return;
            int kinds = pay.Count;
            pay.Add(new ChoiceBoard.Choice { id = "back", title = "BACK", small = true });
            string line = Behind(gate) + "\n" + (kinds > 1 ? "Choose ONE seed type." : Missing());
            board = ChoiceBoard.Open("GATE " + gate, line.TrimEnd('\n'), pay, Picked);
            for (int i = 0; i < prices.Count; i++)
                if (prices[i] != null && prices[i].item != null && seal.Has(i) < prices[i].amount) board.Allow("pay" + i, false);
            Game.Menus.TipCoach.Did("sealed-path");
        }

        private bool Picked(string id)
        {
            opensAfter = Time.time + 1f;
            if (id == "back") return true;
            return int.TryParse(id.Substring(3), out int i) && seal.Pay(i);
        }

        /// <summary>What stands behind it, from the gates' own settings.</summary>
        public static string Behind(int gate)
        {
            var all = AdventureSettings.I;
            if (all == null) return "";
            var names = all.gates.For(gate).Select(a => a.title).Where(n => !string.IsNullOrEmpty(n)).Take(2).Select(Name).ToArray();
            return names.Length > 0 ? string.Join(" and ", names) : "Closed for now.";
        }

        // "INFINITY HAMMER" -> "Infinity Hammer".
        private static string Name(string caps) => System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(caps.ToLowerInvariant()).Replace(" And ", " and ").Replace(" The ", " the ");

        // One short line on where a seed that's short comes from.
        private string Missing()
        {
            for (int i = 0; i < seal.Prices.Count; i++)
            {
                var p = seal.Prices[i];
                if (p == null || p.item == null || seal.Has(i) >= p.amount) continue;
                var hint = System.Array.Find(set.hints, h => h != null && h.item == p.item);
                return hint != null ? hint.words : "";
            }
            return "";
        }

        /// <summary>Its board goes (the player went away, the seal is open).</summary>
        public void Hide()
        {
            if (board != null) board.Close();
            board = null;
        }

        // ------------------------------------------------------------------------------------------------ paid

        /// <summary>Paid for: nothing stands in the way from now on, and the tree folds up.</summary>
        public void Fold()
        {
            if (Folding) return;
            Hide();
            foldAt = Time.time;
            treeSize = tree.localScale;
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            foreach (var o in GetComponentsInChildren<UnityEngine.AI.NavMeshObstacle>()) o.enabled = false;
            Bonus.TrialSound.Play(set.foldSound, tree.position + Vector3.up, set.foldVolume);
            Sparks(0.7f);
        }

        private int sparked;

        private void Sparks(float high)
        {
            foreach (var e in set.foldEffects) if (e != null) EffectPool.Play(e, tree.position + Vector3.up * high, set.foldSize);
        }

        private void Update()
        {
            if (Folding)
            {
                float t = (Time.time - foldAt) / set.foldSeconds;
                if (sparked == 0 && t > 0.45f)
                {
                    sparked = 1;
                    Sparks(1.6f);
                }
                float k = 1f - Mathf.SmoothStep(0f, 1f, t);
                tree.localScale = Vector3.Scale(treeSize, new Vector3(Mathf.Max(0.001f, k * k), Mathf.Max(0.001f, k + 0.12f * Mathf.Sin(t * Mathf.PI)), Mathf.Max(0.001f, k * k)));
                tree.Rotate(0f, 520f * t * Time.deltaTime, 0f, Space.Self);
                if (t >= 1f) Destroy(gameObject);
                return;
            }
            if (shaken > 0f)
            {
                shaken = Mathf.MoveTowards(shaken, 0f, Time.deltaTime * 1.3f);
                if (yaw == null) yaw = tree.localRotation;
                tree.localRotation = yaw.Value * Quaternion.AngleAxis(6f * shaken * shaken * Mathf.Sin((Time.time - shakenAt) * 21f), shakeAxis);
            }
            if (board == null || Camera.main == null) return;
            if (Away() > seal.HideDistance) Hide();
        }

        private float Away() => Vector3.ProjectOnPlane(Camera.main.transform.position - transform.position, Vector3.up).magnitude;

        private Quaternion? yaw;

        private void OnDisable() => Hide();
    }
}
