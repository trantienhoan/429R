using System.Collections;
using System.Collections.Generic;
using Game.Combat;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Game.Adventure
{
    /// <summary>What the bot and the tests need of a bridge: a block to take, and a gap it goes in.</summary>
    public interface IMendBridge
    {
        XRGrabInteractable NextBlock { get; }
        Vector3 NextGap { get; }
    }

    /// <summary>
    /// Playroom, Build It Back as long as the room allows (user 2026-12-28: "The place the jenga game is too short also, when the
    /// place the room is so so big, we only 1 small space of that room"): five metres, four pieces missing, a pile of blocks at
    /// each end, and he laughs at the far one. The gaps may be filled in any order, from either end; near enough is in, and a
    /// block that's lost is only a new one at the piles. The little green light comes along as far as the bridge is whole.
    /// After a win one or two slip out again (Hunt And War, Gaps); in its changed form the last gap is a fork, and only the way
    /// that shines holds.
    /// (Wide Rooms, Bridge. Off: Build It Back.)
    /// </summary>
    public class LongBridge : GreenEncounter, IMendBridge
    {
        private class Gap
        {
            public Vector3 at;
            public LineRenderer frame;
            public bool filled, wrong;
            public Transform block;
        }

        private class Supply
        {
            public Vector3 at;
            public XRGrabInteractable hangs;
            public float emptyAt;
        }

        private class Loose
        {
            public XRGrabInteractable block;
            public float since;
        }

        private const int Pieces = 9, MostLoose = 4;
        private static readonly Collider[] around = new Collider[24];

        private readonly List<Gap> gaps = new();
        private readonly List<Supply> supplies = new();
        private readonly List<Loose> loose = new();
        private readonly List<Vector3> way = new();
        private Transform bridge, glow, head;
        private Vector3 middle, along, look, hides;
        private float length, thick, high, fork;
        private int reached;
        private bool running, slipping;
        private float nextLaugh;

        public float Long => length * Pieces;
        public int Slipped { get; private set; }
        /// <summary>The sockets' places (tests).</summary>
        public Vector3 GapAt(int i) => gaps[i].at;
        public int Gaps => gaps.Count;
        public Vector3 Head => hides;
        public XRGrabInteractable NextBlock
        {
            get
            {
                foreach (var l in loose) if (l.block != null && !l.block.isSelected) return l.block;
                foreach (var s in supplies) if (s.hangs != null) return s.hangs;
                return null;
            }
        }
        public Vector3 NextGap { get { foreach (var g in gaps) if (!g.filled && !g.wrong) return g.at; return hides; } }
        private float Snap => Mathf.Max(P.snapReach, length * 0.5f) * (Misses >= 2 || Easy ? P.easierTimes : 1f);

        protected override Vector3 OutAt() => hides;

        private Vector3 At(float spans, float back = 0f) => middle + along * (spans * length) + look * back + Vector3.up * high;

        protected override IEnumerator Protect()
        {
            // (A slip after a win is one more to put in.)
            int slips = Mathf.Max(0, HuntSettings.By(b => b.gaps, 2) - 2);
            Goal = 4 + slips;
            Lay();
            thick = Mathf.Min(length / 3f, 0.19f);
            fork = thick * 2.2f;
            bridge = new GameObject("Long Bridge").transform;
            bridge.SetParent(Things, false);
            int right = Defence ? Dice(2) : 0;
            float turn = !Defence ? 0f : right == 0 ? fork : -fork;
            var up = Vector3.up * (thick * 0.5f + 0.045f);
            for (int i = 0; i < Pieces; i++)
            {
                float span = i - (Pieces - 1) / 2;
                bool last = i >= Pieces - 2;
                if (i % 2 == 0)
                {
                    Deck(At(span, last ? turn : 0f));
                    if (last && Defence) Deck(At(span, -turn));
                }
                else
                {
                    AddGap(At(span, last ? turn : 0f), false);
                    if (last && Defence) AddGap(At(span, -turn), true);
                }
                way.Add(At(span, last ? turn : 0f) + up);
            }
            float end = (Pieces - 1) / 2;
            Shoot = GreenShoot.Make(Things, At(end, turn) + along * (length * 0.3f) + Vector3.up * (thick * 0.5f), P.shootHeight * 0.75f, P.leaf);
            Shoot.FaceTo(Eyes);
            Shoot.Lean(along, 0.3f);
            Shoot.Grow();
            StartCoroutine(Grow(bridge, 0.4f));
            for (int i = 0; i < 3; i++) Puff(At((i - 1) * 3f), 1f);
            Sound(P.growSound, middle + Vector3.up * high, 0.6f);
            // He sits at the far end, and laughs.
            var him = Look(Set.PumpkinOf(Variant.room), hides, Set.pumpkinScale);
            if (him != null) head = him.transform;
            Puff(hides + Vector3.up * 0.2f, 0.8f);
            var spark = LightSign.Make(LightSign.Shape.Star, Things, P.band, 0.13f);
            var tint = new MaterialPropertyBlock();
            tint.SetColor("_BaseColor", P.green);
            spark.SetPropertyBlock(tint);
            glow = spark.transform;
            glow.position = way[0];
            // A pile of blocks at each end, on the player's side.
            float reach = Mathf.Max(0.55f, Eyes.y - 0.6f);
            foreach (float at in new[] { -end + 1.6f, end - 1.6f })
            {
                var foot = middle + along * (at * length) - look * 0.62f;
                Heap(foot);
                supplies.Add(new Supply { at = foot + Vector3.up * reach, emptyAt = -10f });
            }
            nextLaugh = Time.time + 1.5f;
            while (Done < Goal)
            {
                Light();
                Bring();
                for (int i = loose.Count - 1; i >= 0; i--) Mind(i);
                if (!running && Whole() is var now && now != reached) StartCoroutine(Along(now));
                if (!slipping && Done < Goal && gaps.TrueForAll(g => g.filled || g.wrong)) StartCoroutine(Slip());
                Him();
                yield return null;
            }
            foreach (var g in gaps) if (g.frame != null) g.frame.enabled = false;
            while (running) yield return null;
            yield return Along(way.Count - 1);
            Answer(Shoot.Heart);
            while (Shoot.OpenOne()) { }
            Shoot.Point(hides);
            yield return Run(hides + Vector3.up * 0.4f);
            GreenPuff(hides + Vector3.up * 0.4f, 1f);
            if (head != null) Destroy(head.gameObject);
        }

        // ------------------------------------------------------------------------------------------------ where it runs

        // Across the way the player faces, or the way that has room, as long as it can be; he sits past its far
        // end.
        private void Lay()
        {
            Physics.SyncTransforms();
            var ahead = Ahead;
            var feet = Feet;
            float edge = Half - 0.4f;
            bool has = false;
            foreach (float total in WideRooms.I.bridgeLengths)
            {
                float best = float.MinValue;
                foreach (float turn in new[] { 0f, 30f, -30f, 60f, -60f, 90f, -90f, 120f, -120f, 180f })
                {
                    var l = Quaternion.Euler(0f, turn, 0f) * ahead;
                    // (Along the room's own sides it can be longest.)
                    l = Mathf.Abs(l.x) > Mathf.Abs(l.z) ? new Vector3(Mathf.Sign(l.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(l.z));
                    var a = Vector3.Cross(Vector3.up, l);
                    foreach (float far in new[] { 1.15f, 1.5f, 1.9f, 2.4f })
                        foreach (float shift in new[] { 0f, 0.6f, -0.6f, 1.2f, -1.2f, 1.8f, -1.8f })
                        {
                            var m = feet + l * far + a * shift;
                            Vector3 one = m - a * (total * 0.5f), two = m + a * (total * 0.5f);
                            if (Mathf.Max(Out(one), Out(two)) > edge) continue;
                            if (!Empty(m, a, total)) continue;
                            float worth = -Mathf.Abs(turn) / 90f - Mathf.Abs(shift) * 0.5f - Mathf.Abs(far - 1.15f);
                            if (worth <= best) continue;
                            best = worth;
                            (middle, look, along) = (m, l, a);
                        }
                }
                length = total / Pieces;
                has = best > float.MinValue;
                if (has) break;
            }
            if (!has)
            {
                // Nowhere is wholly free: the shortest one, before the player.
                look = Mathf.Abs(ahead.x) > Mathf.Abs(ahead.z) ? new Vector3(Mathf.Sign(ahead.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(ahead.z));
                along = Vector3.Cross(Vector3.up, look);
                middle = Clear(feet + look * 1.2f, 0.5f);
            }
            middle.y = 0f;
            high = Mathf.Min(0.72f, Eyes.y * 0.44f);
            hides = Clear(middle + along * (length * Pieces * 0.5f + 0.45f) + look * 0.5f, 0.35f);
        }

        private static float Out(Vector3 at) => Mathf.Max(Mathf.Abs(at.x), Mathf.Abs(at.z));

        private static bool Empty(Vector3 m, Vector3 a, float total)
        {
            int n = Physics.OverlapBoxNonAlloc(m + Vector3.up * 0.55f, new Vector3(0.5f, 0.4f, total * 0.5f), around, Quaternion.LookRotation(a), Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (!Weapons.Blast.IsPlayer(around[i]) && !Fist.IsFistBall(around[i]) && (around[i].attachedRigidbody == null || around[i].bounds.size.magnitude > 0.6f)) return false;
            return true;
        }

        // ------------------------------------------------------------------------------------------------ what it's made of

        private void Deck(Vector3 at)
        {
            Piece(at, Quaternion.LookRotation(along), length, bridge, true);
            float leg = high - thick * 0.5f;
            Piece(new Vector3(at.x, leg * 0.5f, at.z), Quaternion.Euler(90f, 0f, 0f), leg, bridge, true);
        }

        // Two blocks crosswise on the floor under the one that hangs: here they come from. (Only looks: nobody trips over them.)
        private void Heap(Vector3 at)
        {
            Piece(at + Vector3.up * (thick * 0.5f), Quaternion.LookRotation(along) * Quaternion.Euler(0f, 24f, 0f), length * 0.94f, bridge, false);
            Piece(at + Vector3.up * (thick * 1.5f), Quaternion.LookRotation(along) * Quaternion.Euler(0f, 84f, 0f), length * 0.94f, bridge, false);
        }

        // A toy block this long, its long side along Z before the turn.
        private Transform Piece(Vector3 at, Quaternion turn, float size, Transform parent, bool solid)
        {
            var prefab = Set.blocks.Length > 0 ? Set.blocks[Dice(Set.blocks.Length)] : null;
            var made = ModelLook.Make(prefab, parent, size);
            if (made == null) return null;
            made.Turn = 0f;
            var root = new GameObject("Piece").transform;
            root.SetParent(parent, false);
            var box = BoundsOf(made);
            var straight = box.size.x > box.size.z && box.size.x > box.size.y ? Quaternion.Euler(0f, 90f, 0f) : box.size.y > box.size.z ? Quaternion.Euler(90f, 0f, 0f) : Quaternion.identity;
            made.transform.SetParent(root, true);
            made.transform.localPosition = Vector3.zero;
            made.transform.localRotation = straight;
            root.SetPositionAndRotation(at, turn);
            if (!solid) return root;
            var c = root.gameObject.AddComponent<BoxCollider>();
            c.size = new Vector3(thick, thick, size);
            return root;
        }

        private void AddGap(Vector3 at, bool wrong)
        {
            var g = new Gap { at = at, wrong = wrong, frame = Line("Gap", 0.02f) };
            float a = length * 0.46f, b = thick * 0.55f;
            g.frame.loop = true;
            g.frame.positionCount = 4;
            g.frame.SetPositions(new[] { at + along * a + look * b, at - along * a + look * b, at - along * a - look * b, at + along * a - look * b });
            gaps.Add(g);
        }

        // Every open gap breathes green; the wrong way of a fork is only drawn thin.
        private void Light()
        {
            foreach (var g in gaps)
            {
                g.frame.enabled = !g.filled;
                float k = g.wrong ? 0.16f : 0.75f + 0.5f * Mathf.Sin(Time.time * (Quiet > P.cueSeconds ? 9f : 6f));
                g.frame.widthMultiplier = g.wrong ? 0.012f : 0.028f;
                g.frame.startColor = g.frame.endColor = new Color(P.green.r * k, P.green.g * k, P.green.b * k, k);
            }
            if (running) return;
            // It leans out over the next gap and comes back: this way.
            var home = way[reached];
            var to = reached + 1 < way.Count ? way[reached + 1] : home;
            float lean = 0.5f - 0.5f * Mathf.Cos(Time.time * (Quiet > P.cueSeconds ? 5f : 3f));
            glow.position = Vector3.Lerp(home, to, lean * 0.75f);
            Facing();
        }

        private void Facing()
        {
            var to = glow.position - Eyes;
            if (to.sqrMagnitude > 0.001f) glow.rotation = Quaternion.LookRotation(to);
            glow.localScale = Vector3.one * (0.13f * (1f + 0.25f * Mathf.Sin(Time.time * 8f)));
        }

        // How far the bridge is whole, from the light's end: the last piece it can stand on.
        private int Whole()
        {
            int gap = 0;
            for (int i = 1; i < way.Count; i += 2)
            {
                while (gap < gaps.Count && gaps[gap].wrong) gap++;
                if (gap >= gaps.Count || !gaps[gap].filled) return i - 1;
                gap++;
            }
            return way.Count - 1;
        }

        private IEnumerator Along(int to)
        {
            running = true;
            while (reached != to)
            {
                reached += to > reached ? 1 : -1;
                yield return Run(way[reached]);
            }
            running = false;
        }

        private IEnumerator Run(Vector3 to)
        {
            var from = glow.position;
            float seconds = Mathf.Clamp((to - from).magnitude / 1.5f, 0.12f, 1.6f);
            for (float t = 0f; t < 1f && glow != null; t += Time.deltaTime / seconds)
            {
                glow.position = Vector3.Lerp(from, to, t);
                Facing();
                yield return null;
            }
            if (glow != null) glow.position = to;
        }

        private void Him()
        {
            if (head == null) return;
            var to = Vector3.ProjectOnPlane(Eyes - head.position, Vector3.up);
            if (to.sqrMagnitude > 0.01f) head.rotation = Quaternion.Slerp(head.rotation, Quaternion.LookRotation(to), 4f * Time.deltaTime);
            head.position = hides + Vector3.up * (Mathf.Abs(Mathf.Sin(Time.time * 4.5f)) * 0.07f);
            if (Time.time < nextLaugh) return;
            nextLaugh = Time.time + Set.laughEvery;
            Sound(Laugh(), head.position + Vector3.up * 0.2f, 0.9f, 1f, 1.5f);
        }

        // ------------------------------------------------------------------------------------------------ the blocks

        // One hangs ready at each pile, always; taken, the next one comes.
        private void Bring()
        {
            foreach (var s in supplies)
            {
                if (s.hangs != null)
                {
                    if (s.hangs.TryGetComponent(out HangsInReach reach) && !reach.Taken) continue;
                    loose.Add(new Loose { block = s.hangs, since = -1f });
                    s.hangs = null;
                    s.emptyAt = Time.time;
                    continue;
                }
                if (loose.Count >= MostLoose || Time.time < s.emptyAt + WideRooms.I.bridgeRefill) continue;
                var prefab = Set.blocks.Length > 0 ? Set.blocks[Dice(Set.blocks.Length)] : null;
                if (prefab == null) continue;
                s.hangs = LooseProp.Make("Toy Block", prefab, Things, s.at, length * 0.94f, false, 40f);
                s.hangs.transform.rotation = Quaternion.LookRotation(along);
                HangsInReach.Make(s.hangs.gameObject, s.at);
                Puff(s.at, 0.4f);
            }
        }

        // Near a gap: it's in. Lying about for a while, or far off: gone (there's one at the piles).
        private void Mind(int i)
        {
            var l = loose[i];
            if (l.block == null)
            {
                loose.RemoveAt(i);
                return;
            }
            var at = l.block.transform.position;
            Gap near = null;
            float best = Snap * (l.block.isSelected ? 0.6f : 1f);
            foreach (var g in gaps)
            {
                float far = (at - g.at).magnitude;
                if (g.filled || far >= best) continue;
                best = far;
                near = g;
            }
            if (near != null && !near.wrong && !slipping)
            {
                loose.RemoveAt(i);
                Fill(l.block, near);
                return;
            }
            if (l.block.isSelected)
            {
                l.since = -1f;
                return;
            }
            // (The way that doesn't hold.)
            if (near != null && near.wrong)
            {
                Misses++;
                Sound(P.missSound, at, 0.6f, 1.2f);
                Lost(i);
                return;
            }
            if (l.since < 0f) l.since = Time.time;
            if (Time.time - l.since > P.backSeconds * 2f || at.y < -0.4f) Lost(i);
        }

        private void Lost(int i)
        {
            Puff(loose[i].block.transform.position, 0.4f);
            Destroy(loose[i].block.gameObject);
            loose.RemoveAt(i);
        }

        private void Fill(XRGrabInteractable b, Gap g)
        {
            g.filled = true;
            g.block = b.transform;
            LooseProp.LetGo(b);
            if (b.TryGetComponent(out HangsInReach hangs)) Destroy(hangs);
            b.enabled = false;
            b.transform.SetParent(bridge, true);
            if (b.TryGetComponent(out Rigidbody body)) body.isKinematic = true;
            StartCoroutine(Settle(b.transform, g.at));
            Step();
            Answer(g.at + Vector3.up * 0.1f);
            Sound(P.tapSound, g.at, 0.8f);
        }

        private IEnumerator Settle(Transform b, Vector3 at)
        {
            var from = b.position;
            var turn = b.rotation;
            var solid = b.GetComponent<BoxCollider>();
            var own = solid != null && solid.size.x > solid.size.z ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity;
            Quaternion one = Quaternion.LookRotation(along) * own, two = Quaternion.LookRotation(-along) * own;
            var end = Quaternion.Angle(turn, one) < Quaternion.Angle(turn, two) ? one : two;
            for (float t = 0f; t < 1f && b != null; t += Time.deltaTime / 0.18f)
            {
                b.SetPositionAndRotation(Vector3.Lerp(from, at, t), Quaternion.Slerp(turn, end, t));
                yield return null;
            }
            if (b != null) b.SetPositionAndRotation(at, end);
        }

        // All in, and more to do: he pulls one out again (not the last one in, if there's another).
        private IEnumerator Slip()
        {
            slipping = true;
            yield return new WaitForSeconds(0.7f);
            var can = gaps.FindAll(g => g.filled);
            var g = can[Dice(can.Count)];
            var b = g.block;
            Sound(Laugh(), hides + Vector3.up * 0.3f, 1f, 0.8f, 2f);
            for (float t = 0f; t < 0.9f && b != null; t += Time.deltaTime)
            {
                b.position = g.at + Random.insideUnitSphere * 0.018f;
                yield return null;
            }
            for (float t = 0f; t < 0.45f && b != null; t += Time.deltaTime)
            {
                b.position += Vector3.down * (3.2f * t * Time.deltaTime * 2f);
                b.Rotate(0f, 0f, 160f * Time.deltaTime, Space.Self);
                yield return null;
            }
            if (b != null)
            {
                Puff(b.position, 0.5f);
                Destroy(b.gameObject);
            }
            Sound(P.missSound, g.at, 0.6f);
            g.filled = false;
            g.block = null;
            Slipped++;
            slipping = false;
        }

        protected override void StepAside()
        {
            foreach (var l in loose) Go(l.block);
            foreach (var s in supplies) Go(s.hangs);
            loose.Clear();
            supplies.Clear();
            if (glow != null) Destroy(glow.gameObject);
            if (head != null) Destroy(head.gameObject);
            foreach (var g in gaps) if (g.frame != null) g.frame.enabled = false;
            if (bridge != null)
            {
                for (int i = 0; i < 3; i++) Puff(At((i - 1) * 3f), 1f);
                Destroy(bridge.gameObject);
            }
            base.StepAside();
        }

        // (The room is cleared in the middle of it: a block that was in a hand once isn't the encounter's child any more.)
        protected override void OnDestroy()
        {
            foreach (var l in loose)
            {
                if (l.block == null) continue;
                if (l.block.isSelected) l.block.gameObject.AddComponent<GoneAfterUse>();
                else Destroy(l.block.gameObject);
            }
            loose.Clear();
            base.OnDestroy();
        }

        private void Go(XRGrabInteractable b)
        {
            if (b == null) return;
            if (b.isSelected)
            {
                b.transform.SetParent(transform.parent, true);
                b.gameObject.AddComponent<GoneAfterUse>();
                return;
            }
            Puff(b.transform.position, 0.4f);
            Destroy(b.gameObject);
        }
    }
}
