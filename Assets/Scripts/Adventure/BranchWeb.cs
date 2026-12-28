using System.Collections.Generic;
using UnityEngine;

namespace Game.Adventure
{
    /// <summary>
    /// A web over a branch of the rooftop's tree, tied to the ground (Garden Surprises, 2026-12-28). The fruits in it can't
    /// drop. The Knight's punch, swing, throw, shot or blast tears it, and so does a drop of water; then its fruits fall as
    /// ordinary balls. Left alone it falls by itself. It stops nobody: neither the Knight nor a bug.
    /// </summary>
    public class BranchWeb : MonoBehaviour
    {
        private const float Tears = 0.28f, Thick = 6.5f, Thin = 4.5f;

        /// <summary>It's torn or falling already.</summary>
        public bool Gone { get; private set; }
        public Vector3 Middle => hub;
        /// <summary>Where the thickest thread is tied.</summary>
        public Vector3 Foot => foot;
        public int Holds => held.Count;

        private GardenSurprises owner;
        private GardenSettings set;
        private Vector3 hub, foot, outward;
        private Transform net;
        private readonly List<Transform> threads = new();
        private readonly List<(Transform look, float size)> held = new();
        private readonly List<Vector3> ties = new();
        private float born, clearAt;
        private float goneAt = -1f;

        /// <summary>Its middle, in front of a branch's fruit.</summary>
        public static Vector3 Hub(Vector3 branch, Vector3 outward) => branch + outward * 0.34f;

        public static BranchWeb Make(GardenSurprises owner, Vector3 branch, Vector3 outward, float ground, List<Transform> fruits)
        {
            var set = GardenSettings.I;
            var go = new GameObject("Branch Web");
            go.transform.SetParent(owner.transform, false);
            var web = go.AddComponent<BranchWeb>();
            web.owner = owner;
            web.set = set;
            web.outward = outward;
            web.hub = Hub(branch, outward);
            web.foot = web.hub + outward * 0.75f;
            web.foot.y = ground;
            web.born = Time.time;
            go.transform.position = web.hub;
            web.Build(fruits);
            return web;
        }

        private void Build(List<Transform> fruits)
        {
            // The fruits stay as pictures while they're tied up.
            foreach (var f in fruits)
            {
                float size = 0.5f * f.localScale.x;
                var at = new GameObject("Tied Fruit").transform;
                at.SetParent(transform, false);
                at.position = f.position + Vector3.down * (0.23f * f.localScale.x);
                var look = ModelLook.Make(set.fruit, at, size);
                if (look != null) look.Turn = 0f;
                held.Add((at, size));
                Destroy(f.gameObject);
            }
            net = new GameObject("Net").transform;
            net.SetParent(transform, false);
            net.position = hub;
            net.rotation = Quaternion.LookRotation((outward + Vector3.down * 0.25f).normalized);
            var round = ModelLook.Make(set.webRound, net, set.webSize);
            if (round != null) round.Turn = 0f;
            Pale(net);
            // One thick thread down to the floor, two beside it.
            var across = Vector3.Cross(Vector3.up, outward);
            Thread(hub + Vector3.down * (set.webSize * 0.3f), foot, Thick);
            Thread(hub + across * (set.webSize * 0.42f), foot + across * 0.75f - outward * 0.1f, Thin);
            Thread(hub - across * (set.webSize * 0.42f), foot - across * 0.75f - outward * 0.1f, Thin);
            // What the Knight can hit: the net and the threads.
            var ball = gameObject.AddComponent<SphereCollider>();
            ball.radius = set.webSize * 0.42f;
            var rope = new GameObject("Threads To Hit");
            rope.transform.SetParent(transform, false);
            rope.transform.position = (hub + foot) * 0.5f;
            rope.transform.rotation = Quaternion.LookRotation(outward, (hub - foot).normalized);
            var wide = rope.AddComponent<BoxCollider>();
            wide.size = new Vector3(0.95f, Vector3.Distance(hub, foot), 0.16f);
            var walker = FindAnyObjectByType<CharacterController>();
            if (walker != null) { Physics.IgnoreCollision(walker, ball); Physics.IgnoreCollision(walker, wide); }
            HitTarget.Make(gameObject, _ => Free(false));
            LateUpdate();
        }

        private void Thread(Vector3 top, Vector3 tie, float thick)
        {
            var at = new GameObject("Thread").transform;
            at.SetParent(transform, false);
            at.position = (top + tie) * 0.5f;
            at.rotation = Quaternion.FromToRotation(Vector3.up, top - tie);
            var look = ModelLook.Make(set.webStrand, at, 1f);
            if (look != null) look.Turn = 0f;
            at.localScale = new Vector3(thick, Vector3.Distance(top, tie), thick);
            Pale(at);
            threads.Add(at);
            ties.Add(tie);
        }

        // The same web, pale: its own brown is lost in the night. One material for all of it.
        private static Material pale;

        private void Pale(Transform of)
        {
            foreach (var part in of.GetComponentsInChildren<Renderer>())
            {
                if (pale == null)
                {
                    pale = new Material(part.sharedMaterial) { name = "Branch Web (pale)", hideFlags = HideFlags.DontSave };
                    if (pale.HasProperty("_BaseMap")) pale.SetTexture("_BaseMap", null);
                }
                pale.SetColor("_BaseColor", set.webColour);
                part.sharedMaterial = pale;
            }
        }

        /// <summary>A drop on this way gets wet on it (generous).</summary>
        public bool Touches(Vector3 a, Vector3 b)
        {
            if (Gone) return false;
            for (int i = 0; i <= 4; i++)
            {
                var p = Vector3.Lerp(a, b, i / 4f);
                if ((p - hub).magnitude < set.webSize * 0.5f + 0.1f) return true;
                var rope = foot - hub;
                float t = Mathf.Clamp01(Vector3.Dot(p - hub, rope) / rope.sqrMagnitude);
                if ((p - (hub + rope * t)).magnitude < 0.4f) return true;
            }
            return false;
        }

        /// <summary>The Knight tore it, or watered it.</summary>
        public void Free(bool wet)
        {
            if (Gone) return;
            owner.WebGone(wet ? "washed off" : "torn", true);
            End(true);
        }

        /// <summary>By itself. Drop: its fruits fall as the tree's own do.</summary>
        public void Fall(bool drop)
        {
            if (Gone) return;
            owner.WebGone("fell by itself", false);
            End(drop);
        }

        private void End(bool drop)
        {
            Gone = true;
            goneAt = Time.time;
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            if (set.steam != null) EffectPool.Play(set.steam, hub, 0.8f);
            Game.Bonus.TrialSound.Play(set.tearSound, hub, 0.7f, 0.8f);
            foreach (var (look, _) in held)
            {
                if (look == null) continue;
                if (drop) owner.Ripe(look.position, outward * 0.7f + Vector3.down * 0.2f);
                Destroy(look.gameObject);
            }
            held.Clear();
            Destroy(gameObject, Tears + 0.02f);
        }

        private void LateUpdate()
        {
            float now = Time.time, age = now - born;
            if (!Gone && age > set.webSeconds) Fall(true);
            // It snaps tight, trembles, sags at the end, and shrivels when it's torn.
            float open = age < 0.2f ? Mathf.Lerp(0.15f, 1.15f, age / 0.2f) : Mathf.Lerp(1.15f, 1f, (age - 0.2f) / 0.15f);
            float left = Mathf.Clamp01((set.webSeconds - age) / 2.5f), torn = Gone ? Mathf.Clamp01((now - goneAt) / Tears) : 0f;
            float shiver = Mathf.Sin(now * (age < 1f ? 34f : 3.1f)) * (age < 1f ? 0.05f * (1f - age) : 0.012f);
            net.localScale = Vector3.one * (Mathf.Max(0.02f, (open + shiver) * (1f - torn)) * Mathf.Lerp(0.8f, 1f, left));
            for (int i = 0; i < threads.Count; i++)
            {
                var s = threads[i].localScale;
                float thick = (i == 0 ? Thick : Thin) * Mathf.Lerp(0.35f, 1f, left) * (1f - torn);
                threads[i].localScale = new Vector3(thick, s.y, thick);
                // Torn, they drop to where they're tied.
                if (Gone) threads[i].position = Vector3.Lerp(threads[i].position, ties[i], torn);
            }
            if (Gone || now < clearAt) return;
            clearAt = now + 0.5f;
            owner.KeepClear(hub - outward * 0.34f, 0.6f);
        }
    }
}
