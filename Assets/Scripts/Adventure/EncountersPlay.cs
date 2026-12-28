using System.Collections;
using System.Collections.Generic;
using Game.Bonus;
using Game.Combat;
using UnityEngine;

namespace Game.Adventure
{
    /// <summary>
    /// Playroom: the laughing pumpkin stands on a fort of giant toy blocks. Four of the blocks hold it up; they glow and shake.
    /// Break those (three hits each) and the fort comes down with him on it. No tower to climb or push over.
    /// </summary>
    public class ToyFortress : Encounter
    {
        private class Support
        {
            public Transform block;
            public HitTarget target;
            public Renderer[] looks;
            public int left;
            public Vector3 home;
            public float shakeUntil;
            // What falls with it: the wall on its corner.
            public readonly List<Transform> wall = new();
        }

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        private readonly List<Support> supports = new();
        private readonly List<Transform> roof = new();
        private Transform king;
        private Vector3 middle;
        private float kingHigh;
        private MaterialPropertyBlock block;
        private bool built;

        public int SupportsLeft => supports.Count;

        protected override Vector3 OutAt() => middle;

        protected override IEnumerator Play()
        {
            block = new MaterialPropertyBlock();
            float s = Set.blockScale;
            // The blocks are half a metre thick and one and a half long, times the scale.
            float thick = 0.5f * s, length = 1.5f * s, half = length * 0.5f + thick * 0.5f;
            middle = Clear(new Vector3(0f, 0f, 1f), half + 0.4f, 1.4f);
            Goal = Mathf.Clamp(HuntSettings.By(b => b.supports, Variant.goalCount), 2, 5);
            // (A fifth one stands in the middle, behind the walls.)
            int count = Mathf.Min(Goal, 4);
            var corners = count == 2 ? new[] { new Vector2(-1f, 0f), new Vector2(1f, 0f) }
                : count == 3 ? new[] { new Vector2(-1f, -1f), new Vector2(1f, -1f), new Vector2(0f, 1f) }
                : new[] { new Vector2(-1f, -1f), new Vector2(1f, -1f), new Vector2(1f, 1f), new Vector2(-1f, 1f) };
            if (Goal == 5) corners = new[] { corners[0], corners[1], corners[2], corners[3], Vector2.zero };
            var upright = Quaternion.Euler(90f, 0f, 0f);
            foreach (var c in corners)
            {
                var at = middle + new Vector3(c.x * half, 0f, c.y * half);
                var look = Block(at + Vector3.up * (length * 0.5f), upright, s);
                if (look == null)
                {
                    GiveUp("no blocks to build with");
                    yield break;
                }
                var one = new Support { block = look, left = Mathf.Max(1, Set.supportHits), home = look.position, looks = look.GetComponentsInChildren<Renderer>() };
                one.target = HitTarget.Make(look.gameObject, hit => Struck(one, hit));
                supports.Add(one);
                Puff(at + Vector3.up * 0.3f, 0.8f);
                StartCoroutine(Grow(look, 0.3f));
                yield return new WaitForSeconds(0.12f);
            }
            // The walls between them: two blocks high, each leaning on the support before it.
            for (int i = 0; i < count && count > 2; i++)
            {
                Vector3 a = supports[i].home, b = supports[(i + 1) % count].home;
                var along = Vector3.ProjectOnPlane(b - a, Vector3.up);
                var turn = Quaternion.LookRotation(along);
                var mid = (a + b) * 0.5f;
                for (int row = 0; row < 2; row++)
                {
                    var wall = Block(new Vector3(mid.x, thick * (row + 0.5f), mid.z), turn, s);
                    supports[i].wall.Add(wall);
                    StartCoroutine(Grow(wall, 0.3f));
                }
                yield return new WaitForSeconds(0.08f);
            }
            // The roof, and him on it.
            for (int i = -1; i <= 1; i++)
            {
                var plank = Block(middle + new Vector3(i * thick * 1.02f, length + thick * 0.5f, 0f), Quaternion.identity, s * 1.15f);
                roof.Add(plank);
                StartCoroutine(Grow(plank, 0.3f));
            }
            kingHigh = length + thick * 1.05f;
            var him = Look(Set.PumpkinOf(Variant.room), middle + Vector3.up * kingHigh, Set.pumpkinScale);
            if (him != null)
            {
                king = him.transform;
                Puff(king.position + Vector3.up * 0.2f, 0.8f);
            }
            float next = Time.time + 0.5f;
            built = true;
            while (Done < Goal)
            {
                foreach (var one in supports) Mark(one);
                if (king != null)
                {
                    var to = Vector3.ProjectOnPlane(Eyes - king.position, Vector3.up);
                    if (to.sqrMagnitude > 0.01f) king.rotation = Quaternion.Slerp(king.rotation, Quaternion.LookRotation(to), 4f * Time.deltaTime);
                    king.position = middle + Vector3.up * (kingHigh + Mathf.Abs(Mathf.Sin(Time.time * 5f)) * 0.06f);
                    if (Time.time >= next)
                    {
                        next = Time.time + Set.laughEvery;
                        Sound(Laugh(), king.position, 0.9f);
                    }
                }
                yield return null;
            }
            yield return Fall();
        }

        private Transform Block(Vector3 at, Quaternion turn, float scale)
        {
            var prefab = Set.blocks.Length > 0 ? Set.blocks[Dice(Set.blocks.Length)] : null;
            var look = prefab != null ? ModelLook.Make(prefab, Things, -scale) : null;
            if (look == null) return null;
            look.Turn = 0f;
            var t = look.transform;
            t.SetPositionAndRotation(at, Quaternion.identity);
            // Its box, taken straight (before it's turned): the longest side runs along the turn.
            var box = BoundsOf(look);
            var solid = look.gameObject.AddComponent<BoxCollider>();
            solid.center = t.InverseTransformPoint(box.center);
            solid.size = box.size / Mathf.Max(0.0001f, t.lossyScale.x);
            var along = box.size.x > box.size.z && box.size.x > box.size.y ? Quaternion.Euler(0f, 90f, 0f)
                : box.size.y > box.size.z ? Quaternion.Euler(90f, 0f, 0f) : Quaternion.identity;
            t.rotation = turn * along;
            return t;
        }

        // The ones to hit breathe a warm light, and shake when hit.
        private void Mark(Support one)
        {
            float k = 0.5f + 0.5f * Mathf.Sin(Time.time * 5f);
            block.SetColor(BaseColor, Color.Lerp(Color.white, Set.markColour, 0.35f + 0.65f * k));
            foreach (var r in one.looks) if (r != null) r.SetPropertyBlock(block);
            one.block.position = one.home + (Time.time < one.shakeUntil ? Random.insideUnitSphere * 0.025f : Vector3.zero);
        }

        private void Struck(Support one, HitTarget.Hit hit)
        {
            // (Not before the whole fort stands.)
            if (!built || !supports.Contains(one)) return;
            one.left -= hit.worth;
            one.shakeUntil = Time.time + 0.2f;
            Puff(hit.at, 0.35f);
            Sound(Set.hitSound, hit.at, 0.8f, 0.7f);
            if (one.left > 0) return;
            supports.Remove(one);
            Done++;
            Sound(Set.breakSound, one.home, 1f, 0.9f + 0.1f * Done);
            one.target.enabled = false;
            StartCoroutine(Topple(one.block, one.home - middle));
            foreach (var w in one.wall) if (w != null) StartCoroutine(Topple(w, w.position - middle));
        }

        // Tips over outwards, and is gone in a puff where it lands (no loose blocks to climb over).
        private IEnumerator Topple(Transform t, Vector3 out_)
        {
            foreach (var c in t.GetComponents<Collider>()) c.enabled = false;
            out_.y = 0f;
            var way = out_.sqrMagnitude > 0.01f ? out_.normalized : Vector3.forward;
            var axis = Vector3.Cross(Vector3.up, way);
            float speed = 0f, turned = 0f;
            while (t != null && turned < 85f)
            {
                speed += 260f * Time.deltaTime;
                float step = speed * Time.deltaTime;
                turned += step;
                t.RotateAround(new Vector3(t.position.x, 0f, t.position.z) + way * 0.1f, axis, step);
                t.position += way * (0.5f * Time.deltaTime);
                yield return null;
            }
            if (t == null) yield break;
            Puff(t.position + Vector3.up * 0.15f, 1f);
            Destroy(t.gameObject);
        }

        private IEnumerator Fall()
        {
            float speed = 0f;
            float y = 0f;
            while (kingHigh + y > 0.05f)
            {
                speed += 9.8f * Time.deltaTime;
                float step = speed * Time.deltaTime;
                y -= step;
                foreach (var p in roof)
                    if (p != null)
                    {
                        p.position += Vector3.down * step;
                        p.Rotate(20f * Time.deltaTime, 0f, 30f * Time.deltaTime, Space.World);
                    }
                if (king != null)
                {
                    king.position += Vector3.down * step;
                    king.Rotate(0f, 0f, 200f * Time.deltaTime, Space.Self);
                }
                yield return null;
            }
            Sound(Set.breakSound, middle, 1f, 0.8f);
            StepAside();
        }

        protected override void StepAside()
        {
            foreach (var one in supports)
            {
                Gone(one.block);
                foreach (var w in one.wall) Gone(w);
            }
            supports.Clear();
            foreach (var p in roof) Gone(p);
            roof.Clear();
            Gone(king);
            king = null;
        }

        private void Gone(Transform t)
        {
            if (t == null) return;
            Puff(t.position, 0.7f);
            Destroy(t.gameObject);
        }
    }

    /// <summary>
    /// Playroom: two paint buckets and a room of paint slimes. Dip a fist, pop the slimes of that colour. The wrong colour only
    /// bounces off. No jumps, no ducking: they come to where the arms are.
    /// </summary>
    public class PaintPanic : Encounter
    {
        private class One
        {
            public GameObject go;
            public Game.Enemies.FlyingSlime slime;
            public int colour;
            public float angle, distance, high, phase, bornAt;
            public Vector3 push;
        }

        private readonly List<PaintBucket> buckets = new();
        private readonly List<Transform> stands = new();
        private readonly List<One> live = new();
        private readonly Dictionary<PaintHands.Hand, PaintBucket> dippedIn = new();
        private readonly List<int> colours = new();
        private PaintHands hands;
        private Vector3 middle, front;
        private int made;

        public IReadOnlyList<PaintBucket> Buckets => buckets;
        public PaintHands Hands => hands;

        /// <summary>One that's up now, for the bot and tests: where it is and its colour. False: none.</summary>
        public bool Next(out HitTarget target, out int colour)
        {
            target = null;
            colour = -1;
            foreach (var o in live)
                if (o.go != null && Time.time > o.bornAt + 1f && o.go.TryGetComponent(out target)) { colour = o.colour; return true; }
            return false;
        }

        protected override IEnumerator Play()
        {
            Goal = HuntSettings.By(b => b.slimes, Mathf.Max(1, Variant.goalCount));
            if (Set.bucket == null || Set.slime == null || Set.paints.Length == 0)
            {
                GiveUp("no paint, bucket or slime");
                yield break;
            }
            middle = Feet;
            front = Ahead;
            hands = gameObject.AddComponent<PaintHands>();
            hands.Setup(Set.paints, Set.paintDrops, null, Set.paintSplat, Set.paintCoat);
            var all = new List<int>();
            for (int i = 0; i < Set.paints.Length; i++) all.Add(i);
            int want = Mathf.Clamp(HuntSettings.By(b => b.colours, Variant.pieces), 1, Set.paints.Length);
            while (colours.Count < want)
            {
                int k = Dice(all.Count);
                colours.Add(all[k]);
                all.RemoveAt(k);
            }
            for (int i = 0; i < colours.Count; i++)
            {
                float angle = colours.Count == 1 ? 40f : Mathf.Lerp(-45f, 45f, i / (colours.Count - 1f));
                var under = middle + Quaternion.Euler(0f, angle, 0f) * front * Set.bucketDistance;
                // (On a barrel: the paint is where the hands hang. The bucket's own floor is 17 cm under its paint.)
                var stand = Look(Set.barrel, under, 1f);
                if (stand != null)
                {
                    stand.transform.localScale *= Set.bucketHeight / Mathf.Max(0.05f, BoundsOf(stand).size.y);
                    stands.Add(stand.transform);
                }
                var at = under + Vector3.up * (Set.bucketHeight + 0.175f);
                var b = Instantiate(Set.bucket, at, Quaternion.identity, Things);
                b.Setup(colours[i], Set.paints[colours[i]], at, 0.6f);
                buckets.Add(b);
                Puff(new Vector3(at.x, 0.1f, at.z), 0.7f);
                Sound(Set.dipSound, at, 0.6f);
                yield return new WaitForSeconds(0.15f);
            }
            yield return new WaitForSeconds(0.6f);
            float next = Time.time;
            while (Done < Goal)
            {
                Dip();
                if (Time.time >= next && live.Count < Mathf.Max(1, Variant.atOnce) && Done + live.Count < Goal)
                {
                    next = Time.time + 0.7f;
                    Hatch();
                }
                foreach (var o in live) Hover(o);
                yield return null;
            }
            yield return new WaitForSeconds(0.6f);
            StepAside();
        }

        // The hand in a bucket takes its colour (as in Paint Bees).
        private void Dip()
        {
            foreach (var hand in hands.Hands)
            {
                if (hand.fist == null) continue;
                var point = PaintHands.PointOf(hand);
                PaintBucket inside = null;
                foreach (var b in buckets)
                    if (b != null && b.Dips(point)) { inside = b; break; }
                dippedIn.TryGetValue(hand, out var was);
                dippedIn[hand] = inside;
                if (inside == null) continue;
                if (inside != was || hand.colour != inside.Colour)
                {
                    hands.Paint(hand, inside.Colour);
                    inside.Splash(point);
                    Sound(Set.dipSound, point, 0.9f);
                }
                else
                {
                    hand.dippedAt = Time.time;
                    inside.Stir(point);
                }
                hands.Dip(hand, inside);
            }
        }

        private void Hatch()
        {
            // (Every colour comes: they take turns, not dice.)
            int colour = colours[made % colours.Count];
            made++;
            float angle = Free();
            var o = new One
            {
                colour = colour, angle = angle, distance = Random.Range(0.72f, 0.95f), high = Random.Range(-0.42f, -0.12f), phase = Random.value * 10f, bornAt = Time.time,
            };
            var from = middle + Quaternion.Euler(0f, angle, 0f) * front * Mathf.Min(3f, Half - 0.5f) + Vector3.up * (Eyes.y + o.high);
            o.go = Instantiate(Set.slime, from, Quaternion.identity, Things);
            // Its Paint Bees brain stays home: here it only hovers.
            if (o.go.TryGetComponent(out PaintBee bee)) { bee.enabled = false; Destroy(bee); }
            o.slime = o.go.GetComponent<Game.Enemies.FlyingSlime>();
            if (o.slime != null) o.slime.Dress(Set.paints[colour]);
            HitTarget.Make(o.go, hit => Struck(o, hit), 0.15f);
            live.Add(o);
            Puff(from, 0.4f);
        }

        // An angle in front of the player with no other slime at it.
        private float Free()
        {
            float best = 0f, room = -1f;
            for (int i = 0; i < 8; i++)
            {
                float a = Random.Range(-60f, 60f), least = 999f;
                foreach (var o in live) least = Mathf.Min(least, Mathf.Abs(o.angle - a));
                if (least > room) { room = least; best = a; }
            }
            return best;
        }

        private void Hover(One o)
        {
            if (o.go == null) return;
            var t = o.go.transform;
            // (It follows a player who walks, at arm's length, round the way they faced at the start.)
            var home = Feet + Quaternion.Euler(0f, o.angle + Mathf.Sin(Time.time * 0.7f + o.phase) * 9f, 0f) * front * o.distance
                       + Vector3.up * (Eyes.y + o.high + Mathf.Sin(Time.time * 2.1f + o.phase) * 0.06f);
            o.push = Vector3.MoveTowards(o.push, Vector3.zero, 1.2f * Time.deltaTime);
            t.position = Vector3.Lerp(t.position, home + o.push, 1f - Mathf.Exp(-3.2f * Time.deltaTime));
            var to = Vector3.ProjectOnPlane(Eyes - t.position, Vector3.up);
            if (to.sqrMagnitude > 0.001f) t.rotation = Quaternion.LookRotation(to);
        }

        private void Struck(One o, HitTarget.Hit hit)
        {
            if (!live.Contains(o)) return;
            int colour = ColourOf(hit);
            if (colour != o.colour)
            {
                if (o.slime != null) o.slime.Bonk(Eyes, 1f);
                o.push = Vector3.ProjectOnPlane(o.go.transform.position - Eyes, Vector3.up).normalized * 0.7f;
                Sound(Set.wrongSound, hit.at, 0.6f, 1.3f);
                return;
            }
            live.Remove(o);
            Done++;
            if (o.go.TryGetComponent(out HitTarget target)) target.enabled = false;
            foreach (var c in o.go.GetComponents<Collider>()) c.enabled = false;
            Sound(Set.popSound, hit.at, 0.8f, 0.95f + 0.3f * Done / Goal);
            if (o.slime != null)
            {
                o.slime.Pop(Eyes);
                Destroy(o.go, 2f);
            }
            else Destroy(o.go);
        }

        // The fist's paint; a held weapon's or a throw's: the nearer hand's.
        private int ColourOf(HitTarget.Hit hit)
        {
            PaintHands.Hand best = null;
            float least = 9f;
            foreach (var h in hands.Hands)
            {
                if (h.fist == null) continue;
                if (hit.fist == h.fist) return h.colour;
                float far = (PaintHands.PointOf(h) - hit.at).sqrMagnitude;
                if (far < least) { least = far; best = h; }
            }
            return best != null ? best.colour : PaintHands.None;
        }

        protected override void StepAside()
        {
            foreach (var b in buckets) if (b != null) b.Sink(0.5f);
            buckets.Clear();
            foreach (var t in stands)
            {
                if (t == null) continue;
                Puff(t.position + Vector3.up * 0.3f, 0.7f);
                Destroy(t.gameObject);
            }
            stands.Clear();
            foreach (var o in live)
            {
                if (o.go == null) continue;
                Puff(o.go.transform.position, 0.5f);
                Destroy(o.go);
            }
            live.Clear();
            if (hands != null) Destroy(hands);
            hands = null;
        }
    }
}
