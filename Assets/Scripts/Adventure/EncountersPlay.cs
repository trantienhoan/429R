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
            public Fort fort;
            public Transform block;
            public HitTarget target;
            public Renderer[] looks;
            public int left;
            public Vector3 home;
            public float shakeUntil;
            // What falls with it: the wall on its corner.
            public readonly List<Transform> wall = new();
        }

        // One of them: the only one as it was, or the low fort and the tower (Wide Rooms).
        private class Fort
        {
            public Vector3 middle;
            public float kingHigh;
            public bool down;
            public readonly List<Transform> roof = new(), rest = new();
        }

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        private readonly List<Support> supports = new();
        private readonly List<Fort> forts = new();
        private readonly List<ThrowRack> racks = new();
        private Fort his;
        private Transform king;
        private MaterialPropertyBlock block;
        private bool built, hopping;

        public int SupportsLeft => supports.Count;
        /// <summary>For tests: where the forts stand, and how high the glowing blocks are.</summary>
        public List<Vector3> Forts() => forts.ConvertAll(f => f.middle);
        public List<float> Heights() => supports.ConvertAll(s => s.home.y);
        public IReadOnlyList<ThrowRack> Racks => racks;

        protected override Vector3 OutAt() => his != null ? his.middle : base.OutAt();

        protected override IEnumerator Play()
        {
            block = new MaterialPropertyBlock();
            float s = Set.blockScale;
            // The blocks are half a metre thick and one and a half long, times the scale.
            float thick = 0.5f * s, length = 1.5f * s, half = length * 0.5f + thick * 0.5f;
            int want = Mathf.Clamp(HuntSettings.By(b => b.supports, Variant.goalCount), 2, 5);
            bool two = WideRooms.FortsOn;
            Vector3 feet = Feet, look = Ahead;
            if (two)
            {
                Physics.SyncTransforms();
                var w = WideRooms.I;
                // (The low one's weak blocks stand on the floor behind its walls; the tower's are up high, over a wall.)
                forts.Add(new Fort { middle = Clear(feet + Quaternion.Euler(0f, w.fortTurn.x, 0f) * look * w.fortFar.x, half + 0.35f, 1.4f) });
                yield return Low(forts[0], Mathf.Clamp(want - 1, 3, 4), s);
                if (GaveUp) yield break;
                Physics.SyncTransforms();
                forts.Add(new Fort { middle = Clear(feet + Quaternion.Euler(0f, w.fortTurn.y, 0f) * look * w.fortFar.y, 0.95f, 1.9f) });
                yield return Tower(forts[1], want > 4 ? 3 : 2, s * 0.85f, feet);
                if (GaveUp) yield break;
                var ball = HuntSettings.I != null ? HuntSettings.I.war.ball : null;
                float high = Mathf.Max(0.55f, Eyes.y - 0.6f);
                var beside = Vector3.Cross(Vector3.up, look);
                foreach (var at in new[] { feet + look * 0.42f + beside * 0.5f, feet + look * 0.42f - beside * 0.5f, Vector3.Lerp(forts[1].middle, feet, 0.55f) + beside * 0.5f })
                    if (ThrowRack.Make(Things, ball, new Vector3(at.x, high, at.z), w.ballSize, w.ballRefill, Set.puff) is { } rack) racks.Add(rack);
            }
            else
            {
                forts.Add(new Fort { middle = Clear(new Vector3(0f, 0f, 1f), half + 0.4f, 1.4f) });
                yield return Low(forts[0], want, s);
                if (GaveUp) yield break;
            }
            Goal = supports.Count;
            his = forts[0];
            var him = Look(Set.PumpkinOf(Variant.room), his.middle + Vector3.up * his.kingHigh, Set.pumpkinScale);
            if (him != null)
            {
                king = him.transform;
                Puff(king.position + Vector3.up * 0.2f, 0.8f);
            }
            float next = Time.time + 0.5f;
            built = true;
            while (forts.Exists(f => !f.down))
            {
                foreach (var one in supports) Mark(one);
                foreach (var f in forts)
                    if (!f.down && !supports.Exists(one => one.fort == f))
                    {
                        f.down = true;
                        // He hops over to the one that still stands; with the last one he falls.
                        var other = f == his ? forts.Find(o => !o.down) : null;
                        if (other != null) StartCoroutine(Hop(other));
                        if (other == null && f == his) yield return Fall(f, king);
                        else StartCoroutine(Fall(f, null));
                    }
                if (king != null && !hopping && !his.down)
                {
                    var to = Vector3.ProjectOnPlane(Eyes - king.position, Vector3.up);
                    if (to.sqrMagnitude > 0.01f) king.rotation = Quaternion.Slerp(king.rotation, Quaternion.LookRotation(to), 4f * Time.deltaTime);
                    king.position = his.middle + Vector3.up * (his.kingHigh + Mathf.Abs(Mathf.Sin(Time.time * 5f)) * 0.06f);
                    if (Time.time >= next)
                    {
                        next = Time.time + Set.laughEvery;
                        Sound(Laugh(), king.position, 0.9f);
                    }
                }
                yield return null;
            }
            Sound(Set.breakSound, his.middle, 1f, 0.8f);
            StepAside();
        }

        // Pillars at its corners glow, with walls two blocks high between them, and he stands on the roof.
        private IEnumerator Low(Fort fort, int goal, float s)
        {
            float thick = 0.5f * s, length = 1.5f * s, half = length * 0.5f + thick * 0.5f;
            var middle = fort.middle;
            // (A fifth one stands in the middle, behind the walls.)
            int count = Mathf.Min(goal, 4);
            var corners = count == 2 ? new[] { new Vector2(-1f, 0f), new Vector2(1f, 0f) }
                : count == 3 ? new[] { new Vector2(-1f, -1f), new Vector2(1f, -1f), new Vector2(0f, 1f) }
                : new[] { new Vector2(-1f, -1f), new Vector2(1f, -1f), new Vector2(1f, 1f), new Vector2(-1f, 1f) };
            if (goal == 5) corners = new[] { corners[0], corners[1], corners[2], corners[3], Vector2.zero };
            var upright = Quaternion.Euler(90f, 0f, 0f);
            var its = new List<Support>();
            foreach (var c in corners)
            {
                var at = middle + new Vector3(c.x * half, 0f, c.y * half);
                var one = Glowing(fort, at + Vector3.up * (length * 0.5f), upright, s, Mathf.Max(1, Set.supportHits));
                if (one == null) yield break;
                its.Add(one);
                Puff(at + Vector3.up * 0.3f, 0.8f);
                yield return new WaitForSeconds(0.12f);
            }
            // The walls between them: two blocks high, each leaning on the support before it.
            for (int i = 0; i < count && count > 2; i++)
            {
                Vector3 a = its[i].home, b = its[(i + 1) % count].home;
                var along = Vector3.ProjectOnPlane(b - a, Vector3.up);
                var turn = Quaternion.LookRotation(along);
                var mid = (a + b) * 0.5f;
                for (int row = 0; row < 2; row++)
                {
                    var wall = Block(new Vector3(mid.x, thick * (row + 0.5f), mid.z), turn, s);
                    its[i].wall.Add(wall);
                    StartCoroutine(Grow(wall, 0.3f));
                }
                yield return new WaitForSeconds(0.08f);
            }
            Roof(fort, length, s);
        }

        // Two (or three) legs, each a plain block with a glowing one on it, and a wall before it: over that one throws.
        private IEnumerator Tower(Fort fort, int legs, float s, Vector3 from)
        {
            float thick = 0.5f * s, length = 1.5f * s;
            var upright = Quaternion.Euler(90f, 0f, 0f);
            var to = Vector3.ProjectOnPlane(from - fort.middle, Vector3.up);
            to = to.sqrMagnitude > 0.01f ? to.normalized : Vector3.back;
            var side = Vector3.Cross(Vector3.up, to);
            for (int i = 0; i < legs; i++)
            {
                var at = fort.middle + side * ((i - (legs - 1) * 0.5f) * (legs == 2 ? length * 0.75f : length * 0.5f)) - (legs == 3 && i == 1 ? to * thick : Vector3.zero);
                var foot = Block(at + Vector3.up * (length * 0.5f), upright, s);
                if (foot != null)
                {
                    fort.rest.Add(foot);
                    StartCoroutine(Grow(foot, 0.3f));
                }
                if (Glowing(fort, at + Vector3.up * (length * 1.5f), upright, s, WideRooms.I.towerHits) == null) yield break;
                Puff(at + Vector3.up * 0.4f, 0.8f);
                yield return new WaitForSeconds(0.12f);
            }
            for (int i = 0; i < 2; i++)
            {
                var wall = Block(fort.middle + to * (thick * 1.9f) + side * ((i - 0.5f) * length * 1.02f) + Vector3.up * (thick * 0.5f), Quaternion.LookRotation(side), s);
                if (wall == null) continue;
                fort.rest.Add(wall);
                StartCoroutine(Grow(wall, 0.3f));
            }
            Roof(fort, length * 2f, s);
        }

        private void Roof(Fort fort, float at, float s)
        {
            float thick = 0.5f * s;
            for (int i = -1; i <= 1; i++)
            {
                var plank = Block(fort.middle + new Vector3(i * thick * 1.02f, at + thick * 0.5f, 0f), Quaternion.identity, s * 1.15f);
                fort.roof.Add(plank);
                StartCoroutine(Grow(plank, 0.3f));
            }
            fort.kingHigh = at + thick * 1.05f;
        }

        private Support Glowing(Fort fort, Vector3 at, Quaternion turn, float s, int hits)
        {
            var look = Block(at, turn, s);
            if (look == null)
            {
                GiveUp("no blocks to build with");
                return null;
            }
            var one = new Support { fort = fort, block = look, left = hits, home = look.position, looks = look.GetComponentsInChildren<Renderer>() };
            one.target = HitTarget.Make(look.gameObject, hit => Struck(one, hit));
            supports.Add(one);
            StartCoroutine(Grow(look, 0.3f));
            return one;
        }

        // From one roof to the other, in a bow, laughing.
        private IEnumerator Hop(Fort to)
        {
            hopping = true;
            his = to;
            if (king != null) Sound(Laugh(), king.position, 1f, 1.1f);
            var from = king != null ? king.position : to.middle;
            for (float t = 0f; t < 1f && king != null; t += Time.deltaTime / 0.8f)
            {
                var end = to.middle + Vector3.up * to.kingHigh;
                king.position = Vector3.Lerp(from, end, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 0.7f);
                king.Rotate(0f, 360f * Time.deltaTime, 0f, Space.World);
                yield return null;
            }
            if (king != null) Puff(king.position, 0.5f);
            hopping = false;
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
            StartCoroutine(Topple(one.block, one.home - one.fort.middle));
            foreach (var w in one.wall) if (w != null) StartCoroutine(Topple(w, w.position - one.fort.middle));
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

        // Its roof comes down, and he with it.
        private IEnumerator Fall(Fort fort, Transform with)
        {
            float speed = 0f;
            float y = 0f;
            foreach (var r in fort.rest) if (r != null) StartCoroutine(Topple(r, r.position - fort.middle));
            fort.rest.Clear();
            while (fort.kingHigh + y > 0.05f)
            {
                speed += 9.8f * Time.deltaTime;
                float step = speed * Time.deltaTime;
                y -= step;
                foreach (var p in fort.roof)
                    if (p != null)
                    {
                        p.position += Vector3.down * step;
                        p.Rotate(20f * Time.deltaTime, 0f, 30f * Time.deltaTime, Space.World);
                    }
                if (with != null)
                {
                    with.position += Vector3.down * step;
                    with.Rotate(0f, 0f, 200f * Time.deltaTime, Space.Self);
                }
                yield return null;
            }
            foreach (var p in fort.roof) Gone(p);
            fort.roof.Clear();
            if (with == null) Sound(Set.breakSound, fort.middle, 1f, 0.9f);
        }

        protected override void StepAside()
        {
            foreach (var one in supports)
            {
                Gone(one.block);
                foreach (var w in one.wall) Gone(w);
            }
            supports.Clear();
            foreach (var f in forts)
            {
                foreach (var p in f.roof) Gone(p);
                foreach (var p in f.rest) Gone(p);
                f.roof.Clear();
                f.rest.Clear();
            }
            foreach (var rack in racks) if (rack != null) rack.Close();
            racks.Clear();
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
            public float angle, distance, high, phase, bornAt, comes;
            public Vector3 push;
        }

        private readonly List<PaintBucket> buckets = new();
        private readonly List<Transform> stands = new();
        private readonly List<One> live = new();
        private readonly Dictionary<PaintHands.Hand, PaintBucket> dippedIn = new();
        private readonly List<int> colours = new();
        private readonly List<ThrowRack> racks = new();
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
                // A ball of its paint hangs beside it, to throw at one that's still far off.
                if (WideRooms.PaintOn && HuntSettings.I != null)
                {
                    float round = angle + (angle < 0f ? -34f : 34f);
                    var beside = middle + Quaternion.Euler(0f, round, 0f) * front * (Set.bucketDistance + 0.05f);
                    var rack = ThrowRack.Make(Things, HuntSettings.I.war.ball, new Vector3(beside.x, Mathf.Max(0.6f, Eyes.y - 0.55f), beside.z), WideRooms.I.ballSize, WideRooms.I.ballRefill,
                        Set.puff, Set.paints[colours[i]], colours[i]);
                    if (rack != null) racks.Add(rack);
                }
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
            if (WideRooms.PaintOn)
            {
                // From well out of reach, slowly in: time for a throw first.
                var w = WideRooms.I;
                o.distance = w.slimeFar.y + Random.Range(-0.08f, 0.08f);
                o.comes = Mathf.Max(1f, WideRooms.ByLevel(w.slimeSeconds, 12f));
                o.high = Random.Range(-0.4f, -0.05f);
                from = Inside(Feet + Quaternion.Euler(0f, angle, 0f) * front * (w.slimeFar.x + 0.4f)) + Vector3.up * (Eyes.y + o.high);
            }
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
            float far = o.distance;
            if (o.comes > 0f) far = Mathf.Lerp(Mathf.Max(far, WideRooms.I.slimeFar.x), far, Mathf.Clamp01((Time.time - o.bornAt - 1f) / o.comes));
            var home = Inside(Feet + Quaternion.Euler(0f, o.angle + Mathf.Sin(Time.time * 0.7f + o.phase) * (o.comes > 0f ? 5f : 9f), 0f) * front * far)
                       + Vector3.up * (Eyes.y + o.high + Mathf.Sin(Time.time * 2.1f + o.phase) * 0.06f);
            o.push = Vector3.MoveTowards(o.push, Vector3.zero, 1.2f * Time.deltaTime);
            t.position = Vector3.Lerp(t.position, home + o.push, 1f - Mathf.Exp(-3.2f * Time.deltaTime));
            var to = Vector3.ProjectOnPlane(Eyes - t.position, Vector3.up);
            if (to.sqrMagnitude > 0.001f) t.rotation = Quaternion.LookRotation(to);
        }

        // Within the walls.
        private Vector3 Inside(Vector3 at)
        {
            float most = Half - 0.45f;
            return new Vector3(Mathf.Clamp(at.x, -most, most), at.y, Mathf.Clamp(at.z, -most, most));
        }

        /// <summary>How far off each of them is now (tests).</summary>
        public List<float> Far() => live.FindAll(o => o.go != null).ConvertAll(o => Vector3.ProjectOnPlane(o.go.transform.position - Eyes, Vector3.up).magnitude);
        public IReadOnlyList<ThrowRack> Racks => racks;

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
            foreach (var rack in racks) if (rack != null) rack.Spend(hit.thing);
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

        // The fist's paint; a paint ball's own; a held weapon's or another throw's: the nearer hand's.
        private int ColourOf(HitTarget.Hit hit)
        {
            foreach (var rack in racks) if (rack != null && rack.Gave(hit.thing)) return rack.Mark;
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
            foreach (var rack in racks) if (rack != null) rack.Close();
            racks.Clear();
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
