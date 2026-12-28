using System;
using System.Collections;
using Game.Adventure;
using Game.Bonus;
using Game.Locomotion;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace Game.Tower
{
    /// <summary>
    /// The Last Tower itself: a round stone deck to stand on, three supports out into the field, one clover for each on the rail
    /// (a leaf for every quarter of its health), and the fall. It keeps the player in: on the deck, and later round the rubble.
    /// The deck never moves, shakes or tilts with anybody on it; the fall happens in the dark.
    /// Its place is the deck's middle on the ground, z ahead: the rules' own metres (Tower Sim).
    /// </summary>
    public class TowerPlace : MonoBehaviour
    {
        private class Post
        {
            public Transform root, arm, braces, clover;
            public MeshRenderer stone, wood, stem;
            public readonly MeshRenderer[] leaves = new MeshRenderer[4];
            public float share = 1f, shake, hurtAt = -9f, warnUntil = -9f, brokeAt = -1f;
            public int shown = 4;
        }

        private readonly Post[] posts = new Post[TowerSim.Supports];
        private TowerSettings set;
        private WinterField field;
        private XROrigin origin;
        private Transform deck, shell, rubble;
        private TeleportationArea[] floors;
        private BoxCollider stand;
        private MaterialPropertyBlock block;
        private HeadsetFade fade;
        private bool down;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), Emission = Shader.PropertyToID("_EmissionColor");

        public float DeckHigh => set.rules.deckHigh;
        /// <summary>It has fallen, and the player stands on the ground.</summary>
        public bool Down => down;
        /// <summary>The fall is going on.</summary>
        public bool Falling { get; private set; }

        public static TowerPlace Make(Transform place, WinterField field, XROrigin origin, TowerSettings set)
        {
            var go = new GameObject("Last Tower");
            go.transform.SetParent(place, false);
            var t = go.AddComponent<TowerPlace>();
            t.set = set;
            t.field = field;
            t.origin = origin;
            t.block = new MaterialPropertyBlock();
            t.floors = place.GetComponentsInChildren<TeleportationArea>();
            foreach (var f in t.floors) f.enabled = false;
            t.fade = HeadsetFade.Find();
            t.Build();
            return t;
        }

        // ------------------------------------------------------------------------------------------------ building it

        private void Build()
        {
            var r = set.rules;
            float radius = r.deckWide * 0.5f;
            deck = new GameObject("Deck").transform;
            deck.SetParent(transform, false);
            TowerShapes.Show("Body", deck, TowerShapes.Body(r.deckHigh - 0.02f, radius), set.stone);
            var top = TowerShapes.Show("Top", deck, TowerShapes.Top(radius), set.top);
            top.transform.localPosition = Vector3.up * r.deckHigh;
            var gaps = new Vector2[TowerSim.Supports];
            for (int i = 0; i < gaps.Length; i++) gaps[i] = new Vector2(Mathf.Atan2(r.pads[i].x, r.pads[i].y) * Mathf.Rad2Deg, 9f);
            TowerShapes.Show("Rail", deck, TowerShapes.Wall(radius, gaps), set.stone).transform.localPosition = Vector3.up * r.deckHigh;
            var gold = TowerShapes.Show("Deck Clover", deck, TowerShapes.Clover, set.clover, false);
            gold.transform.localPosition = new Vector3(0f, r.deckHigh + 0.004f, -0.05f);
            gold.transform.localScale = new Vector3(0.62f, 0.1f, 0.62f);
            Paint(gold, Gold, 0.15f);

            // What the player stands on, wider than they can get, and thick.
            var ground = new GameObject("Deck Ground") { layer = LayerMask.NameToLayer("Ground") };
            ground.transform.SetParent(deck, false);
            ground.transform.localPosition = Vector3.up * (r.deckHigh - 0.5f);
            stand = ground.AddComponent<BoxCollider>();
            stand.size = new Vector3(r.deckWide * 0.96f, 1f, r.deckWide * 0.96f);

            for (int i = 0; i < posts.Length; i++) posts[i] = Support(i, radius);

            // The fall: its shell, in twelve big stones, and what lies there afterwards.
            shell = new GameObject("Shell").transform;
            shell.SetParent(transform, false);
            for (int i = 0; i < 12; i++)
            {
                var stone = TowerShapes.Show("Stone", shell, TowerShapes.Chunk, set.stone);
                stone.transform.localScale = new Vector3(0.86f, 0.7f, 0.42f);
            }
            shell.gameObject.SetActive(false);
            rubble = TowerShapes.Show("Rubble", transform, TowerShapes.Rubble(1.75f, 2.5f), set.stone).transform;
            rubble.gameObject.SetActive(false);
        }

        private static readonly Color Gold = new(1f, 0.76f, 0.2f);

        private Post Support(int i, float radius)
        {
            var r = set.rules;
            var pad = new Vector3(r.pads[i].x, 0f, r.pads[i].y);
            float far = pad.magnitude, reach = far - 0.42f, rim = radius * 0.72f;
            var p = new Post { root = new GameObject("Support " + (i == 0 ? "Left" : i == 1 ? "Middle" : "Right")).transform };
            p.root.SetParent(transform, false);
            p.root.localRotation = Quaternion.LookRotation(pad);
            p.stone = TowerShapes.Show("Stones", p.root, TowerShapes.Arm(rim, reach, r.deckHigh), set.stone);
            p.wood = TowerShapes.Show("Braces", p.root, TowerShapes.Braces(rim, reach, r.deckHigh), set.wood);
            p.arm = p.stone.transform;
            p.braces = p.wood.transform;
            var badge = TowerShapes.Show("Gold Clover", p.arm, TowerShapes.Clover, set.clover, false);
            badge.transform.localPosition = new Vector3(0f, 0.53f, reach - 0.2f);
            badge.transform.localScale = new Vector3(0.36f, 0.3f, 0.36f);
            Paint(badge, Gold, 0.15f);

            // Its clover, inside the gap of the rail over it: down by the feet, leaning to the player, under the way from the eyes to the support (sitting too).
            p.clover = new GameObject("Clover").transform;
            p.clover.SetParent(transform, false);
            p.clover.localPosition = CloverAt(i);
            p.clover.localRotation = Quaternion.LookRotation(pad.normalized) * Quaternion.Euler(-40f, 0f, 0f);
            p.clover.localScale = Vector3.one * CloverSize;
            for (int k = 0; k < 4; k++)
            {
                p.leaves[k] = TowerShapes.Show("Leaf", p.clover, TowerShapes.Leaf, set.clover, false);
                p.leaves[k].transform.localRotation = Quaternion.Euler(0f, 45f + k * 90f, 0f);
                Paint(p.leaves[k], set.cloverGood, 0.3f);
            }
            p.stem = TowerShapes.Show("Stem", p.clover, TowerShapes.Stem, set.clover, false);
            Paint(p.stem, set.cloverGood, 0.2f);
            return p;
        }

        private const float CloverSize = 0.42f;

        /// <summary>Where a support's clover is, from the tower's place.</summary>
        public Vector3 CloverAt(int i)
        {
            var pad = new Vector3(set.rules.pads[i].x, 0f, set.rules.pads[i].y);
            return pad.normalized * (set.rules.deckWide * 0.5f - 0.38f) + Vector3.up * (set.rules.deckHigh + 0.07f);
        }

        /// <summary>The rail over a support: where a flyer's bomb comes down when there's a shield to stop it.</summary>
        public Vector3 RailAt(int i)
        {
            var pad = new Vector3(set.rules.pads[i].x, 0f, set.rules.pads[i].y);
            return pad.normalized * (set.rules.deckWide * 0.5f - 0.1f) + Vector3.up * (set.rules.deckHigh + 0.3f);
        }

        private void Paint(MeshRenderer r, Color colour, float glow)
        {
            r.GetPropertyBlock(block);
            block.SetColor(BaseColor, colour);
            block.SetColor(Emission, colour * glow);
            r.SetPropertyBlock(block);
        }

        // ------------------------------------------------------------------------------------------------ the supports

        /// <summary>A support was hit: it has this share left.</summary>
        public void Hurt(int i, float share)
        {
            var p = posts[i];
            p.share = share;
            p.shake = 1f;
            p.hurtAt = Time.time;
            Leaves(p);
        }

        /// <summary>Something is about to hit it: its clover pulses.</summary>
        public void Warn(int i, float seconds) => posts[i].warnUntil = Mathf.Max(posts[i].warnUntil, Time.time + seconds);

        public Vector3 FootOf(int i)
        {
            var pad = new Vector3(set.rules.pads[i].x, 0f, set.rules.pads[i].y);
            return transform.position + pad - pad.normalized * 0.75f + Vector3.up * 0.4f;
        }

        public void Broke(int i)
        {
            var p = posts[i];
            p.share = 0f;
            p.brokeAt = Time.time;
            p.wood.enabled = false;
            Leaves(p);
        }

        // One leaf for each quarter: they go one by one, and what's left turns yellow from half on.
        private void Leaves(Post p)
        {
            int leaves = Mathf.CeilToInt(p.share * 4f - 0.001f);
            for (int k = 0; k < 4; k++)
            {
                bool on = k < leaves;
                if (p.leaves[k].enabled && !on) field.Puff(p.leaves[k].transform.TransformPoint(new Vector3(0f, 0f, 0.3f)), 0.35f);
                p.leaves[k].enabled = on;
            }
            p.shown = leaves;
            Colour(p, 0f);
        }

        private void Colour(Post p, float flash)
        {
            var c = p.shown <= 0 ? set.cloverGone : p.share <= 0.5f ? set.cloverHurt : set.cloverGood;
            var now = Color.Lerp(c, new Color(1f, 0.25f, 0.2f), flash);
            foreach (var l in p.leaves) if (l.enabled) Paint(l, now, 0.3f + flash * 0.9f);
            Paint(p.stem, now, 0.2f);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            foreach (var p in posts)
            {
                if (p.brokeAt >= 0f)
                {
                    // It leans out and goes down into the snow, and stays there as a low heap.
                    float t = Mathf.Clamp01((Time.time - p.brokeAt) / 0.7f), e = t * t;
                    p.arm.localPosition = new Vector3(0f, -1.15f * e, 0.35f * e);
                    p.arm.localRotation = Quaternion.Euler(9f * e, 0f, 6f * e);
                    if (t >= 1f) p.brokeAt = -2f;
                }
                else if (p.shake > 0f && p.brokeAt > -1.5f)
                {
                    p.shake = Mathf.Max(0f, p.shake - dt * 4f);
                    p.arm.localPosition = p.braces.localPosition = new Vector3(Mathf.Sin(Time.time * 90f) * 0.018f * p.shake, 0f, 0f);
                }
                if (down) continue;
                float hit = Mathf.Clamp01(1f - (Time.time - p.hurtAt) * 3f), warn = Time.time < p.warnUntil ? 0.35f + 0.35f * Mathf.Sin(Time.time * 14f) : 0f;
                float f = Mathf.Max(hit, warn);
                if (f > 0f || flashed) Colour(p, f);
                p.clover.localScale = Vector3.one * (CloverSize * (1f + 0.22f * hit));
            }
            flashed = Array.Exists(posts, p => Time.time - p.hurtAt < 0.5f || Time.time < p.warnUntil + 0.1f);
        }

        private bool flashed;

        // ------------------------------------------------------------------------------------------------ the fall

        /// <summary>
        /// The last support is gone: the clovers snap, the stones go outwards, it gets dark, and in the dark the player's whole
        /// room is moved straight down to the ground, no turn, no step. Done: they can see again.
        /// </summary>
        public void Fall(Action moved, Action done)
        {
            if (Falling || down) return;
            Falling = true;
            StartCoroutine(FallOver(moved, done));
        }

        private IEnumerator FallOver(Action moved, Action done)
        {
            foreach (var p in posts)
            {
                foreach (var l in p.leaves) l.enabled = false;
                p.stem.enabled = false;
                field.Puff(p.clover.position, 0.6f);
            }
            shell.gameObject.SetActive(true);
            float from = Time.time, seconds = 0.55f + set.fadeOut;
            bool dark = false;
            while (Time.time < from + seconds)
            {
                float t = Time.time - from;
                Shell(t);
                if (!dark && t > 0.55f)
                {
                    dark = true;
                    if (fade != null) fade.FadeOut(set.fadeOut);
                }
                yield return null;
            }
            // (The fade counts in real time.)
            for (float real = Time.realtimeSinceStartup; fade != null && fade.Alpha < 0.995f && Time.realtimeSinceStartup - real < 1f;) yield return null;
            MoveDown();
            moved?.Invoke();
            yield return null;
            yield return null;
            if (fade != null) fade.FadeIn(set.fadeIn);
            yield return new WaitForSeconds(set.fadeIn);
            Falling = false;
            done?.Invoke();
        }

        // Low and away from the player, never up before their eyes.
        private void Shell(float t)
        {
            float radius = set.rules.deckWide * 0.5f, g = 5.5f * t * t;
            for (int i = 0; i < shell.childCount; i++)
            {
                float a = (i + 0.5f) * 30f, y = set.rules.deckHigh * (i % 2 == 0 ? 0.75f : 0.45f) - g, r = radius + 0.05f + t * (1.6f + i % 3 * 0.4f);
                var s = shell.GetChild(i);
                s.localPosition = Quaternion.Euler(0f, a, 0f) * new Vector3(0f, Mathf.Max(0.12f, y), r);
                s.localRotation = Quaternion.Euler(0f, a, 0f) * Quaternion.Euler(t * (150f + i % 4 * 40f), 0f, i % 2 * 20f);
            }
        }

        private void MoveDown()
        {
            deck.gameObject.SetActive(false);
            shell.gameObject.SetActive(false);
            foreach (var p in posts)
            {
                p.clover.gameObject.SetActive(false);
                p.brokeAt = -2f;
                p.wood.enabled = false;
                p.arm.localPosition = new Vector3(0f, -1.15f, 0.35f);
                p.arm.localRotation = Quaternion.Euler(9f, 0f, 6f);
            }
            rubble.gameObject.SetActive(true);
            down = true;
            Shift(Vector3.down * set.rules.deckHigh);
            KeepIn();
            foreach (var f in floors) if (f != null) f.enabled = true;
            FallOutOfWorld.ReturnSpot = transform.position;
        }

        // The whole room, as it is: the head keeps its place in it, and its way.
        private void Shift(Vector3 by)
        {
            var body = origin.GetComponent<CharacterController>();
            bool was = body != null && body.enabled;
            if (was) body.enabled = false;
            origin.transform.position += by;
            if (was) body.enabled = true;
            Physics.SyncTransforms();
        }

        // ------------------------------------------------------------------------------------------------ keeping the player in

        /// <summary>Not once it's over, nor while the player's being taken elsewhere.</summary>
        public bool Holds { get; set; }

        private void LateUpdate()
        {
            if (Holds) KeepIn();
        }

        // As the ropes of the boxing ring do: the rig is put back by what the head is too far out.
        private void KeepIn()
        {
            var off = origin.Camera.transform.position - transform.position;
            off.y = 0f;
            float most = down ? set.keepFoot : set.keepDeck, far = off.magnitude;
            if (far > most) origin.transform.position -= off * ((far - most) / far);
        }

        /// <summary>Left in the middle of the fall: nobody stays in the dark.</summary>
        private void OnDisable()
        {
            if (!Falling) return;
            Falling = false;
            if (fade != null && fade.Alpha > 0.01f && FreePlay.Instance != null && FreePlay.Instance.Now == FreePlay.Phase.Playing) fade.FadeIn(set.fadeIn);
        }
    }
}
