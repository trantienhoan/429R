using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Adventure
{
    /// <summary>
    /// Storage: a bounded pile of big boxes with the laughing pumpkin inside. He laughs in there; dig him out. Real paper boxes
    /// (they break, spit books and go off like any other), so any fist or weapon will do.
    /// </summary>
    public class BoxMountain : Encounter
    {
        private readonly List<GameObject> boxes = new();
        private Vector3 middle;

        public int BoxesLeft { get { boxes.RemoveAll(b => b == null); return boxes.Count; } }

        protected override Vector3 OutAt() => middle;

        protected override IEnumerator Play()
        {
            middle = Clear(new Vector3(0f, 0f, 1f), 1f, 1.2f);
            float size = Set.boxScale;
            var box = Set.boxes.Length > 0 ? Set.boxes[0] : null;
            var one = box != null && box.TryGetComponent(out BoxCollider solid)
                ? Vector3.Scale(solid.size, box.transform.localScale) * size : new Vector3(0.6f, 0.45f, 0.55f);
            float cell = Mathf.Max(one.x, one.z) + 0.03f, high = one.y + 0.01f;
            // He goes in first (kept on his spot until the pile is open), then the boxes round and over him.
            var him = MakePumpkin(middle);
            if (him != null && him.TryGetComponent(out Rigidbody body)) body.constraints |= RigidbodyConstraints.FreezePositionX | RigidbodyConstraints.FreezePositionZ;
            for (int x = -1; x <= 1; x++)
                for (int z = -1; z <= 1; z++)
                    if (x != 0 || z != 0) Box(middle + new Vector3(x * cell, 0f, z * cell), size);
            for (int i = 0; i < 4; i++) Box(middle + new Vector3((i % 2 - 0.5f) * cell, high, (i / 2 - 0.5f) * cell), size);
            Box(middle + new Vector3(0f, 2f * high, 0f), size);
            // Dug out: enough of the pile is gone (or he's broken already: the room goes on by itself).
            int all = boxes.Count;
            if (all == 0)
            {
                GiveUp("no boxes to pile up");
                yield break;
            }
            Goal = Mathf.CeilToInt(all * (1f - Set.boxesLeftShare));
            float next = Time.time + 2f;
            while (him != null && Done < Goal)
            {
                Done = all - BoxesLeft;
                if (Time.time >= next)
                {
                    next = Time.time + Set.laughEvery;
                    Sound(Laugh(), middle + Vector3.up * 0.4f, 1f, 0.85f, 1f);
                }
                yield return null;
            }
            if (him != null && him.TryGetComponent(out body)) body.constraints &= ~(RigidbodyConstraints.FreezePositionX | RigidbodyConstraints.FreezePositionZ);
        }

        private void Box(Vector3 at, float size)
        {
            var prefab = Set.boxes.Length > 0 ? Set.boxes[Dice(Set.boxes.Length)] : null;
            if (prefab == null) return;
            var made = Instantiate(prefab, at + Vector3.up * 0.03f, Quaternion.Euler(0f, Dice(-6f, 6f) + 180f * Dice(2), 0f), Things);
            made.transform.localScale = prefab.transform.localScale * size;
            boxes.Add(made);
        }

        protected override void StepAside()
        {
            foreach (var b in boxes)
            {
                if (b == null) continue;
                Puff(b.transform.position, 0.5f);
                Destroy(b);
            }
            boxes.Clear();
        }
    }

    /// <summary>
    /// Storage and Living Room: heads pop out of barrels, laugh a moment and duck again. Hit enough of them and the barrels
    /// burst: the last one had the pumpkin in it. The Living Room's has more of them, and one wave of bees halfway.
    /// </summary>
    public class PopUpBarrels : Encounter
    {
        private class Spot
        {
            public Transform barrel, head;
            public HitTarget target;
            public float top, up, until, wait, tellUntil = -1f, far;
            public bool showing, hit;
        }

        private readonly List<Spot> spots = new();
        private bool bees;
        private Vector3 last;

        public int BarrelCount => spots.Count;

        protected override Vector3 OutAt() => spots.Count > 0 ? last : base.OutAt();

        protected override IEnumerator Play()
        {
            Goal = HuntSettings.By(b => b.heads, Mathf.Max(1, Variant.goalCount));
            // In an arc round where the player looks, each on a free spot.
            var from = new Vector3(Mathf.Clamp(Eyes.x, -1.2f, 1.2f), 0f, Mathf.Clamp(Eyes.z, -1.2f, 1.2f));
            var ahead = Ahead;
            wide = WideRooms.BarrelsOn;
            var places = wide ? Places(ahead) : null;
            int count = wide ? places.Count : Mathf.Max(3, Variant.pieces);
            for (int i = 0; i < count; i++)
            {
                float angle = Mathf.Lerp(-100f, 100f, i / (count - 1f));
                var at = wide ? places[i] : Clear(from + Quaternion.Euler(0f, angle, 0f) * ahead * Set.barrelDistance, 0.36f, 1f);
                if (!wide && Close(at)) continue;
                var barrel = Look(Set.barrel, at, 1f);
                if (barrel == null) break;
                var box = BoundsOf(barrel);
                var solid = barrel.gameObject.AddComponent<BoxCollider>();
                solid.center = barrel.transform.InverseTransformPoint(box.center);
                solid.size = box.size / Mathf.Max(0.0001f, barrel.transform.lossyScale.x);
                var head = Look(Set.headLook, at, Set.headScale);
                var s = new Spot { barrel = barrel.transform, top = box.max.y, wait = 0.4f + i * 0.35f };
                if (head != null)
                {
                    s.head = head.transform;
                    float ball = BoundsOf(head).extents.magnitude * 0.55f;
                    s.target = HitTarget.Make(head.gameObject, _ => Whacked(s), ball, Vector3.up * ball * 0.8f);
                    head.gameObject.SetActive(false);
                }
                spots.Add(s);
                last = at;
                Puff(at + Vector3.up * 0.3f, 0.7f);
                StartCoroutine(Grow(barrel.transform, 0.35f));
                yield return new WaitForSeconds(0.12f);
            }
            if (spots.Count == 0)
            {
                GiveUp("no barrel to put up");
                yield break;
            }
            while (Done < Goal)
            {
                int up = 0;
                foreach (var s in spots) if (s.showing) up++;
                foreach (var s in spots) Tick(s, ref up);
                if (!bees && Variant.bees > 0 && Done * 2 >= Goal)
                {
                    bees = true;
                    for (int i = 0; i < Variant.bees; i++)
                    {
                        var bee = Enemy(Set.bee, Quaternion.Euler(0f, i * 360f / Variant.bees, 0f) * Vector3.forward * (Half * 0.6f));
                        // They dive one at a time (Adventure Spiders and Bees): before their Start.
                        Game.Enemies.AdventureSpidersAndBees.GiveBeeRole(bee, Set.bee, gameObject);
                    }
                }
                yield return null;
            }
            yield return new WaitForSeconds(0.4f);
            StepAside();
        }

        private bool wide;

        /// <summary>Their middles on the floor, and each one's own time up (tests).</summary>
        public List<Vector3> At() { var at = new List<Vector3>(); foreach (var s in spots) at.Add(s.barrel.position); return at; }
        public int Up { get { int n = 0; foreach (var s in spots) if (s.showing) n++; return n; } }

        // Over the floor before the player, near ones and far ones by turns, none within a swing of another. The first ones stand in view.
        private List<Vector3> Places(Vector3 ahead)
        {
            Physics.SyncTransforms();
            var w = WideRooms.I;
            bool living = Variant.room == RoomPlan.Living;
            int count = living ? w.livingBarrels : w.storageBarrels;
            var far = living ? w.livingFar : w.storageFar;
            float apart = living ? w.livingApart : w.storageApart, most = Half - 0.62f;
            var start = Feet;
            var floor = new RoomFloor(Half, 0.28f);
            var before = floor.From(start);
            var made = new List<Vector3>();
            for (int i = 0; i < count; i++)
            {
                var best = Vector3.zero;
                float worth = float.MinValue;
                // (No room that far apart: a little nearer to each other, but never within a swing.)
                for (int pass = 0; pass < 3 && worth <= float.MinValue; pass++)
                    for (int k = 0; k < 60; k++)
                    {
                        float spread = i < 3 ? 42f : pass < 2 ? 115f : 180f;
                        float angle = Dice(-spread, spread), reach = Mathf.Lerp(far.x, far.y, i % 2 == 0 ? Dice(0f, 0.45f) : Dice(0.45f, 1f));
                        var at = start + Quaternion.Euler(0f, angle, 0f) * ahead * reach;
                        if (Mathf.Abs(at.x) > most || Mathf.Abs(at.z) > most || RoomFloor.Solid(at, 0.4f, 1f)) continue;
                        float least = 99f;
                        foreach (var other in made) least = Mathf.Min(least, (at - other).magnitude);
                        if (least < apart * (1f - 0.1f * pass)) continue;
                        float its = Mathf.Min(least, 3f) - Mathf.Abs(angle) * 0.004f;
                        if (its <= worth) continue;
                        // (Room to walk round it, and no part of the floor closed off, with the hat table say.)
                        floor.Put(at, 0.4f);
                        var ways = floor.From(start);
                        bool ok = floor.Reaches(ways, at, 0.95f) && floor.Lost(before, ways, at, 0f) <= 2;
                        foreach (var other in made) ok &= floor.Reaches(ways, other, 0.95f);
                        floor.TakeBack();
                        if (!ok) continue;
                        worth = its;
                        best = at;
                    }
                if (worth <= float.MinValue) continue;
                made.Add(best);
                floor.Put(best, 0.4f);
                before = floor.From(start);
            }
            return made;
        }

        // How long a head stays up: longer on a first run, and for one that takes some steps to get at.
        private float UpFor(Spot s)
        {
            if (!wide) return Variant.upSeconds;
            var w = WideRooms.I;
            float own = GreenChallenge.Now > 0 ? Variant.upSeconds : Mathf.Max(Variant.upSeconds, w.headSeconds);
            return own + Mathf.Max(0f, Vector3.ProjectOnPlane(s.barrel.position - Eyes, Vector3.up).magnitude - 1.3f) / w.headWalk;
        }

        private bool Close(Vector3 at)
        {
            foreach (var s in spots) if ((s.barrel.position - at).sqrMagnitude < 0.5f) return true;
            return false;
        }

        private void Tick(Spot s, ref int up)
        {
            if (s.head == null) return;
            if (!s.showing)
            {
                s.wait -= Time.deltaTime;
                if (s.tellUntil < 0f)
                {
                    if (s.wait > 0f || up + Telling() >= Mathf.Max(1, Variant.atOnce)) return;
                    if (wide)
                    {
                        // It rattles and laughs first, longer behind the player's back.
                        var way = Vector3.ProjectOnPlane(s.barrel.position - Eyes, Vector3.up);
                        bool seen = Vector3.Angle(Ahead, way) < 50f;
                        s.tellUntil = Time.time + (seen ? WideRooms.I.headTell : WideRooms.I.headTellBehind);
                        if (!seen) Sound(Laugh(), s.barrel.position + Vector3.up * 0.6f, 1f, Random.Range(1.1f, 1.35f), 1.6f);
                        Sound(Set.hitSound, s.barrel.position + Vector3.up * 0.4f, 0.35f, 0.7f, 1.4f);
                        return;
                    }
                }
                else if (Time.time < s.tellUntil)
                {
                    s.barrel.rotation = Quaternion.Euler(Mathf.Sin(Time.time * 47f) * 3.5f, 0f, Mathf.Cos(Time.time * 41f) * 3.5f);
                    return;
                }
                if (s.tellUntil >= 0f)
                {
                    s.tellUntil = -1f;
                    s.barrel.rotation = Quaternion.identity;
                }
                up++;
                s.showing = true;
                s.hit = false;
                s.up = 0f;
                s.until = Time.time + UpFor(s);
                s.head.gameObject.SetActive(true);
                var to = Vector3.ProjectOnPlane(Eyes - s.barrel.position, Vector3.up);
                if (to.sqrMagnitude > 0.01f) s.head.rotation = Quaternion.LookRotation(to);
                var over = new Vector3(s.barrel.position.x, s.top, s.barrel.position.z);
                Puff(over, 0.4f);
                Sound(Laugh(), over, 0.7f, Random.Range(1.1f, 1.35f), 1.2f);
            }
            bool down = s.hit || Time.time >= s.until;
            s.up = Mathf.MoveTowards(s.up, down ? 0f : 1f, Time.deltaTime / 0.16f);
            float high = s.top - Set.headHide * (1f - s.up);
            s.head.position = new Vector3(s.barrel.position.x, high + (down ? 0f : Mathf.Sin(Time.time * 9f) * 0.015f), s.barrel.position.z);
            if (!down || s.up > 0f) return;
            s.showing = false;
            s.wait = Random.Range(0.5f, 1.5f);
            s.head.gameObject.SetActive(false);
        }

        private int Telling()
        {
            int n = 0;
            foreach (var s in spots) if (s.tellUntil >= 0f) n++;
            return n;
        }

        private void Whacked(Spot s)
        {
            if (!s.showing || s.hit || Done >= Goal) return;
            s.hit = true;
            Done++;
            var at = s.head.position + Vector3.up * 0.15f;
            Puff(at, 0.7f);
            Sound(Set.hitSound, at, 0.9f, 0.9f + 0.4f * Done / Goal);
            if (Done >= Goal) last = new Vector3(s.barrel.position.x, 0f, s.barrel.position.z);
        }

        protected override void StepAside()
        {
            bool any = false;
            foreach (var s in spots)
            {
                if (s.barrel != null && s.barrel.gameObject.activeSelf)
                {
                    any = true;
                    Puff(s.barrel.position + Vector3.up * 0.3f, 1f);
                    s.barrel.gameObject.SetActive(false);
                }
                if (s.head != null) s.head.gameObject.SetActive(false);
            }
            if (any) Sound(Set.breakSound, last, 0.8f);
        }
    }

    /// <summary>
    /// Bedroom: little pumpkins sit up on the furniture, and a heap of pillows lies in front of the player. Knock them down:
    /// throw a pillow, or anything else that hits them.
    /// </summary>
    public class PillowFight : Encounter
    {
        private readonly List<Transform> targets = new();
        private readonly List<float> scales = new();
        private readonly List<GameObject> pillows = new();
        // Where furniture stands in the Bedroom (its tops are looked for as they are now).
        private static readonly Vector2[] tops =
        {
            new(2.37f, 2.2f), new(-3.41f, -0.24f), new(0.96f, -3.29f), new(3.41f, -3.16f), new(1.34f, 3.47f), new(-3.24f, -1.67f),
            new(2.37f, 3.2f), new(0.12f, -3.43f), new(-2.94f, 3.6f), new(-3.2f, -2.73f), new(1.26f, -2.81f), new(3.36f, 1.7f),
        };

        public int Left => targets.Count;

        protected override IEnumerator Play()
        {
            int want = HuntSettings.By(b => b.heads, Mathf.Max(1, Variant.goalCount));
            int start = Dice(tops.Length);
            for (int i = 0; i < tops.Length && targets.Count < want; i++)
            {
                var spot = tops[(start + i * 5) % tops.Length];
                if (!Top(new Vector3(spot.x, 0f, spot.y), out var at)) continue;
                Target(at);
                yield return new WaitForSeconds(0.1f);
            }
            // (Too little furniture left standing: the rest on the floor along the walls.)
            for (int i = 0; targets.Count < want && i < 12; i++)
                Target(Clear(Quaternion.Euler(0f, i * 137f, 0f) * Vector3.forward * (Half - 0.7f), 0.25f, 0.5f));
            Goal = targets.Count;
            if (Goal == 0)
            {
                GiveUp("no target to put up");
                yield break;
            }
            Heap();
            float again = Time.time + 12f;
            while (Done < Goal)
            {
                // Always something to throw near the player.
                if (Time.time > again)
                {
                    again = Time.time + 12f;
                    pillows.RemoveAll(p => p == null);
                    bool close = false;
                    foreach (var p in pillows) close |= Vector3.ProjectOnPlane(p.transform.position - Eyes, Vector3.up).magnitude < 1.4f;
                    if (!close && pillows.Count < Variant.pieces * 2) Heap();
                }
                for (int i = 0; i < targets.Count; i++)
                    targets[i].localScale = Vector3.one * (scales[i] * (1f + 0.05f * Mathf.Sin(Time.time * 6f + i * 1.3f)));
                yield return null;
            }
            yield return new WaitForSeconds(0.5f);
        }

        // The highest thing under this point a pumpkin can sit on, no higher than the player can hit.
        private bool Top(Vector3 over, out Vector3 at)
        {
            at = default;
            if (!Physics.SphereCast(over + Vector3.up * 2.35f, 0.1f, Vector3.down, out var hit, 2.3f, Physics.AllLayers, QueryTriggerInteraction.Ignore)) return false;
            if (hit.point.y < 0.25f || hit.point.y > 1.9f || hit.normal.y < 0.7f) return false;
            at = hit.point;
            foreach (var t in targets) if ((t.position - at).sqrMagnitude < 0.2f) return false;
            return true;
        }

        private void Target(Vector3 at)
        {
            var prefab = Set.targetLooks.Length > 0 ? Set.targetLooks[Dice(Set.targetLooks.Length)] : Set.headLook;
            var look = Look(prefab, at, Set.targetScale);
            if (look == null) return;
            var to = Vector3.ProjectOnPlane(Eyes - at, Vector3.up);
            look.transform.rotation = Quaternion.LookRotation(to.sqrMagnitude > 0.01f ? to : Vector3.forward);
            float ball = BoundsOf(look).extents.magnitude * 0.62f;
            HitTarget.Make(look.gameObject, hit => Down(look.transform, hit), ball, Vector3.up * ball * 0.8f);
            targets.Add(look.transform);
            scales.Add(look.transform.localScale.x);
            Puff(at + Vector3.up * 0.15f, 0.5f);
        }

        private void Heap()
        {
            if (Set.pillow == null) return;
            var at = Clear(Feet + Ahead * 0.9f, 0.3f, 0.6f);
            for (int i = 0; i < Variant.pieces; i++)
                pillows.Add(Instantiate(Set.pillow, at + new Vector3(0.18f * (i % 2 - 0.5f), 0.2f + 0.16f * i, 0.12f * (i % 3 - 1)), Quaternion.Euler(0f, 60f * i, 0f), Things));
            Puff(at + Vector3.up * 0.3f, 0.8f);
        }

        private void Down(Transform t, HitTarget.Hit hit)
        {
            int i = targets.IndexOf(t);
            if (i < 0) return;
            targets.RemoveAt(i);
            scales.RemoveAt(i);
            Done++;
            Sound(Set.hitSound, t.position, 0.9f, 0.9f + 0.4f * Done / Mathf.Max(1, Goal));
            StartCoroutine(Tumble(t, hit.way));
        }

        // Off the shelf the way it was hit, head over heels, and gone in a puff.
        private IEnumerator Tumble(Transform t, Vector3 way)
        {
            if (t.TryGetComponent(out HitTarget target)) target.enabled = false;
            foreach (var c in t.GetComponents<Collider>()) c.enabled = false;
            way.y = 0f;
            if (way.sqrMagnitude < 0.2f) way = Vector3.ProjectOnPlane(t.position - Eyes, Vector3.up);
            var speed = way.normalized * 1.6f + Vector3.up * 2.4f;
            var axis = Vector3.Cross(Vector3.up, speed).normalized;
            for (float s = 0f; s < 0.9f && t != null && t.position.y > 0.05f; s += Time.deltaTime)
            {
                speed += Physics.gravity * Time.deltaTime;
                t.position += speed * Time.deltaTime;
                t.Rotate(axis, 540f * Time.deltaTime, Space.World);
                yield return null;
            }
            if (t == null) yield break;
            Puff(t.position + Vector3.up * 0.1f, 0.6f);
            Destroy(t.gameObject);
        }

        protected override Vector3 OutAt() => Clear(Feet + Ahead * 1.3f, 0.35f);

        protected override void StepAside()
        {
            foreach (var t in targets)
            {
                if (t == null) continue;
                Puff(t.position + Vector3.up * 0.15f, 0.5f);
                Destroy(t.gameObject);
            }
            targets.Clear();
            scales.Clear();
        }
    }

    /// <summary>
    /// Bedroom: four laughing pumpkins, one of them real. Only the real one laughs (you hear where), turns to look at you and
    /// breathes a little green. The three others stand still, and each has a spider in it.
    /// </summary>
    public class TheImposter : Encounter
    {
        private readonly List<GameObject> decoys = new();

        public int DecoysLeft => decoys.Count;
        public IReadOnlyList<GameObject> Decoys => decoys;

        /// <summary>For tests: the look the player has to find now (null: the last one, the real one himself).</summary>
        public GameObject Laugher { get; private set; }
        private bool found;

        protected override IEnumerator Play()
        {
            // (The goal is the real one himself. After a win he's found more than once: Defence I and up.)
            int finds = HuntSettings.By(b => b.imposterFinds, 1);
            Goal = finds > 1 ? finds : 0;
            int all = HuntSettings.By(b => b.imposterHeads, Mathf.Max(2, Variant.pieces) + 1);
            for (int i = 1; i < finds; i++) yield return Again(Spots(all));
            var spots = Spots(all);
            int real = Dice(spots.Count);
            if (Laugher != null)
            {
                real = Farthest(spots, Laugher.transform.position);
                yield return Hop(spots[real]);
            }
            var him = MakePumpkin(spots[real]);
            HeIsLast = him != null;
            Others(spots, real);
            float next = Time.time + 3f;
            while (him != null)
            {
                if (Time.time >= next)
                {
                    next = Time.time + Set.laughEvery;
                    LaughAt(him.transform.position);
                }
                yield return null;
            }
            // (Broken: Stage Over ends it from here.)
            while (true) yield return null;
        }

        // A round before the last: one of the looks is him. Found, he laughs, and hops to where he hides in the next round.
        private IEnumerator Again(List<Vector3> spots)
        {
            int real = Dice(spots.Count);
            if (Laugher != null)
            {
                real = Farthest(spots, Laugher.transform.position);
                yield return Hop(spots[real]);
            }
            Others(spots, real);
            var look = Stand(spots[real], () => found = true);
            Laugher = look;
            found = false;
            float next = Time.time + 3f;
            while (!found && look != null)
            {
                if (Time.time >= next)
                {
                    next = Time.time + Set.laughEvery;
                    LaughAt(look.transform.position);
                }
                yield return null;
            }
            Done++;
            var at = look != null ? look.transform.position : spots[real];
            Sound(Set.hitSound, at, 1f);
            LaughAt(at);
            ClearDecoys();
            yield return new WaitForSeconds(0.7f);
        }

        // He goes there for all to see (the others come up only once he's there).
        private IEnumerator Hop(Vector3 to)
        {
            var t = Laugher.transform;
            var from = t.position;
            int hops = Mathf.Clamp(Mathf.RoundToInt(Vector3.Distance(from, to) / 0.9f), 1, 5);
            for (float s = 0f; s < 1f && t != null; s += Time.deltaTime / (0.32f * hops))
            {
                t.position = Vector3.Lerp(from, to, s) + Vector3.up * (0.45f * Mathf.Abs(Mathf.Sin(s * hops * Mathf.PI)));
                yield return null;
            }
            Puff(to + Vector3.up * 0.3f, 1.2f);
            if (t != null) Destroy(t.gameObject);
            Laugher = null;
        }

        private static int Farthest(List<Vector3> spots, Vector3 from)
        {
            int best = 0;
            for (int i = 1; i < spots.Count; i++) if ((spots[i] - from).sqrMagnitude > (spots[best] - from).sqrMagnitude) best = i;
            return best;
        }

        private void LaughAt(Vector3 where)
        {
            var at = where + Vector3.up * 0.3f;
            Sound(Laugh(), at, 1f, 1f, 0.8f);
            if (Set.clue != null) Game.EffectPool.Play(Set.clue, at + Vector3.up * 0.15f, 0.5f);
        }

        private List<Vector3> Spots(int all)
        {
            var spots = new List<Vector3>();
            float turn = Dice(0f, 360f);
            for (int i = 0; i < 16 && spots.Count < all; i++)
            {
                var at = Clear(Quaternion.Euler(0f, turn + i * 360f / all + (i >= all ? 40f : 0f), 0f) * Vector3.forward * (Half * 0.6f), 0.35f, 0.7f);
                bool close = Vector3.ProjectOnPlane(at - Eyes, Vector3.up).magnitude < 1f;
                foreach (var s in spots) close |= (s - at).sqrMagnitude < 1f;
                if (!close) spots.Add(at);
            }
            if (spots.Count == 0) spots.Add(Clear(Vector3.zero, 0.35f));
            return spots;
        }

        private void Others(List<Vector3> spots, int real)
        {
            for (int i = 0; i < spots.Count; i++)
            {
                if (i == real) continue;
                GameObject decoy = null;
                decoy = Stand(spots[i], () => Pop(decoy));
                if (decoy != null) decoys.Add(decoy);
            }
        }

        // As big as he is once he has grown in, looking anywhere but at the player.
        private GameObject Stand(Vector3 at, System.Action hit)
        {
            var look = Look(Set.PumpkinOf(Variant.room), at, Set.pumpkinScale);
            if (look == null) return null;
            look.transform.rotation = Quaternion.Euler(0f, Dice(0f, 360f), 0f);
            var box = BoundsOf(look);
            HitTarget.Make(look.gameObject, _ => hit(), Mathf.Min(box.extents.x, box.extents.y) * 1.05f, Vector3.up * box.extents.y);
            Puff(at + Vector3.up * 0.3f, 0.8f);
            StartCoroutine(GrowAsHe(look.transform, Set.pumpkinGrowSeconds));
            return look.gameObject;
        }

        // As his own Health FSM grows him in (a fifth to full, slow first): the growing gives nobody away.
        private static IEnumerator GrowAsHe(Transform t, float seconds)
        {
            var full = t.localScale;
            for (float s = 0f; s < seconds; s += Time.deltaTime)
            {
                if (t == null) yield break;
                float k = s / seconds;
                t.localScale = full * Mathf.Lerp(0.2f, 1f, k * k);
                yield return null;
            }
            if (t != null) t.localScale = full;
        }

        private void Pop(GameObject decoy)
        {
            if (!decoys.Remove(decoy)) return;
            var at = decoy.transform.position;
            Puff(at + Vector3.up * 0.3f, 1.2f);
            Sound(Set.wrongSound, at, 0.9f);
            Destroy(decoy);
            Enemy(Set.surprise, at);
        }

        protected override void StepAside()
        {
            ClearDecoys();
            if (Laugher != null) Destroy(Laugher);
            Laugher = null;
        }

        private void ClearDecoys()
        {
            foreach (var d in decoys)
            {
                if (d == null) continue;
                Puff(d.transform.position + Vector3.up * 0.3f, 0.8f);
                Destroy(d);
            }
            decoys.Clear();
        }
    }
}
