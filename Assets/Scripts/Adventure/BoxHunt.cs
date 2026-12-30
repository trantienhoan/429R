using System.Collections;
using System.Collections.Generic;
using Game.Combat;
using HutongGames.PlayMaker;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Game.Adventure
{
    /// <summary>
    /// Storage, Box Mountain (user 2026-12-28: "the snowball head should not hide so obvious place like in middle of a stacks of
    /// boxes and there is only 1 stack of boxes in the middle of the room, at least place more stack of boxes in some corners"):
    /// four or five piles of barrels and boxes in the corners and along the walls, all alike, and he sits behind one of them,
    /// never the nearest nor the one in view as the player comes up. He laughs there. Found: seen from near, hit, picked up, or
    /// his pile is gone. Breaking the other piles only gives what's in them.
    /// Till he's found only the player can hurt him, and nothing breaks him: a box that goes off never wins the room.
    /// (Wide Rooms, Piles. Off: Box Mountain, the one pile.)
    /// </summary>
    public class BoxHunt : Encounter
    {
        /// <summary>One pile: its middle, the way out into the room, and what it's made of.</summary>
        public class Pile
        {
            public Vector3 at, into;
            public bool corner, visited;
            public int all;
            public readonly List<GameObject> things = new();
            /// <summary>Behind it, where he may sit.</summary>
            public Vector3 Niche => at - into * 0.36f;
            public int Left { get { things.RemoveAll(t => t == null || !t.activeInHierarchy); return things.Count; } }
        }

        private const float Spare = 500f, Round = 0.5f;
        private static readonly RaycastHit[] rays = new RaycastHit[24];

        private readonly List<Pile> piles = new();
        private Pile his;
        private GameObject him;
        private Rigidbody body;
        private XRGrabInteractable grab;
        private EnemyHitDamage hits;
        private FsmFloat health;
        private float own, seenFor, quietFrom, nextLaugh, nextShake, readyAt;
        private int broken;
        private bool found, picked;

        public IReadOnlyList<Pile> Piles => piles;
        public Pile His => his;
        /// <summary>For tests: what found him, and when (seconds after the piles stood): a pile looked behind first, and he.</summary>
        public string FoundBy { get; private set; } = "";
        public float FirstSearchAfter { get; private set; } = -1f;
        public float FoundAfter { get; private set; } = -1f;
        public int Shakes { get; private set; }

        protected override Vector3 OutAt() => him != null ? new Vector3(him.transform.position.x, 0f, him.transform.position.z) : his != null ? his.Niche : base.OutAt();

        protected override IEnumerator Play()
        {
            var w = WideRooms.I;
            Goal = 1;
            HeIsLast = true;
            Physics.SyncTransforms();
            var start = Feet;
            var look = Ahead;
            Choose(w, start);
            if (piles.Count < 2)
            {
                GiveUp("no room for the piles");
                yield break;
            }
            his = Hide(start, look);
            foreach (var pile in piles)
            {
                Build(pile, w);
                if (pile == his) PutHim(pile);
                Puff(pile.at + Vector3.up * 0.3f, 0.9f);
                yield return new WaitForSeconds(0.06f);
            }
            if (him == null)
            {
                GiveUp("no pumpkin");
                yield break;
            }
            Debug.Log($"[Box Mountain] {piles.Count} piles, he is behind number {piles.IndexOf(his) + 1}, {(his.at - start).magnitude:0.0} m off.");
            readyAt = quietFrom = Time.time;
            nextLaugh = Time.time + 1f;
            nextShake = 0f;
            int stood = Standing();
            while (him != null && !found)
            {
                Guard();
                Search(w);
                if (Standing() is var now && now < stood)
                {
                    stood = now;
                    quietFrom = Time.time;
                }
                if (Time.time >= nextLaugh)
                {
                    nextLaugh = Time.time + w.pileLaughEvery;
                    Sound(Laugh(), him.transform.position + Vector3.up * 0.2f, 1f, 0.9f, 1.2f);
                }
                if (Time.time - quietFrom > w.pileShakeAfter && Time.time >= nextShake)
                {
                    nextShake = Time.time + w.pileShakeEvery;
                    Shake();
                }
                yield return null;
            }
            // (He's gone, and not by the player's hand: another one, or the room would wait for ever.)
            if (him == null)
            {
                yield return new WaitForSeconds(2.5f);
                him = MakePumpkin(Clear(his.Niche + his.into * 0.9f, 0.3f));
                health = null;
                grab = null;
                if (him == null) while (!Over) yield return null;
                him.TryGetComponent(out body);
                FoundBy = "came back";
            }
            Done = Goal;
            FoundAfter = Time.time - readyAt;
            Debug.Log($"[Box Mountain] Found after {FoundAfter:0.0} s ({FoundBy}), {broken} things broken.");
            Free();
            Puff(him.transform.position + Vector3.up * 0.25f, 0.8f);
            Sound(Laugh(), him.transform.position, 1f, 1.1f);
        }

        private int Standing()
        {
            int all = 0, left = 0;
            foreach (var p in piles) { all += p.all; left += p.Left; }
            broken = all - left;
            return left;
        }

        // ------------------------------------------------------------------------------------------------ where the piles go

        // Corners first, then along the walls, then further in. One goes where nothing stands, with free floor round it, and only
        // if every other place stays within reach.
        private void Choose(WideRooms w, Vector3 start)
        {
            var floor = new RoomFloor(Half, 0.3f);
            var ways = floor.From(start);
            var spots = new List<Pile>();
            float c = Half - 0.57f, s = Half - 0.68f;
            Add(spots, true, new Vector3(c, 0f, c), new Vector3(-c, 0f, c), new Vector3(c, 0f, -c), new Vector3(-c, 0f, -c));
            Add(spots, false, new Vector3(s, 0f, 0f), new Vector3(-s, 0f, 0f), new Vector3(0f, 0f, s), new Vector3(0f, 0f, -s));
            float t = Half * 0.42f;
            Add(spots, false, new Vector3(s, 0f, t), new Vector3(s, 0f, -t), new Vector3(-s, 0f, t), new Vector3(-s, 0f, -t),
                new Vector3(t, 0f, s), new Vector3(-t, 0f, s), new Vector3(t, 0f, -s), new Vector3(-t, 0f, -s));
            Add(spots, false, new Vector3(t, 0f, t), new Vector3(-t, 0f, t), new Vector3(t, 0f, -t), new Vector3(-t, 0f, -t));
            int most = Mathf.Max(w.pileCount.x, w.pileCount.y);
            // (The room is full: nearer to each other, before there are fewer of them.)
            for (int pass = 0; pass < 2 && piles.Count < (pass == 0 ? most : w.pileCount.x); pass++)
                foreach (var spot in spots)
                {
                    if (piles.Count >= (pass == 0 ? most : w.pileCount.x)) break;
                    if (piles.Contains(spot)) continue;
                    // (A little further in, if the wall's own things stand there.)
                    for (int step = 0; step < 4; step++)
                    {
                        var at = spot.at + spot.into * (step * 0.2f);
                        if (!Fits(w, floor, ways, at, start, pass == 0 ? w.pileGap : w.pileGap * 0.6f)) continue;
                        spot.at = at;
                        spot.corner &= step == 0;
                        piles.Add(spot);
                        floor.Put(at, Round);
                        // (What's behind this one is out of reach from now on: that's no fault of the next one's.)
                        ways = floor.From(start);
                        break;
                    }
                }
        }

        private void Add(List<Pile> to, bool corner, params Vector3[] places)
        {
            for (int i = places.Length - 1; i > 0; i--)
            {
                int j = Dice(i + 1);
                (places[i], places[j]) = (places[j], places[i]);
            }
            foreach (var at in places)
            {
                var into = corner || Mathf.Abs(Mathf.Abs(at.x) - Mathf.Abs(at.z)) < 0.1f ? -at.normalized
                    : Mathf.Abs(at.x) > Mathf.Abs(at.z) ? new Vector3(-Mathf.Sign(at.x), 0f, 0f) : new Vector3(0f, 0f, -Mathf.Sign(at.z));
                to.Add(new Pile { at = at, into = into, corner = corner });
            }
        }

        private bool Fits(WideRooms w, RoomFloor floor, int[] ways, Vector3 at, Vector3 start, float gap)
        {
            if (Vector3.ProjectOnPlane(at - start, Vector3.up).magnitude < Round + w.pileFromPlayer) return false;
            foreach (var other in piles)
                if (Vector3.ProjectOnPlane(at - other.at, Vector3.up).magnitude < 2f * Round + gap) return false;
            if (RoomFloor.Solid(at, Round - 0.06f, 1f)) return false;
            // Tried: he can be got at, and so can every other place.
            floor.Put(at, Round);
            var after = floor.From(start);
            bool ok = floor.Lost(ways, after, at, Round + 0.75f) == 0 && floor.Reaches(after, at, Round + 0.7f);
            foreach (var other in piles) ok &= floor.Reaches(after, other.at, Round + 0.7f);
            floor.TakeBack();
            return ok;
        }

        // Never the nearest one, and not one in the player's view as they come up, if there is another.
        private Pile Hide(Vector3 start, Vector3 look)
        {
            var from = new List<Pile>(piles);
            from.Sort((a, b) => (a.at - start).sqrMagnitude.CompareTo((b.at - start).sqrMagnitude));
            from.RemoveAt(0);
            var aside = from.FindAll(p => Vector3.Angle(look, Vector3.ProjectOnPlane(p.at - start, Vector3.up)) > 35f);
            if (aside.Count > 0) from = aside;
            return from[Dice(from.Count)];
        }

        // ------------------------------------------------------------------------------------------------ a pile

        // A barrel, two boxes on top of each other beside it, a third on the barrel, and mostly one more at the side: four or five things,
        // all piles from the same dice.
        private void Build(Pile pile, WideRooms w)
        {
            Vector3 into = pile.into, side = Vector3.Cross(Vector3.up, into) * (Dice(2) == 0 ? 1f : -1f);
            float wide = pile.corner ? 0.07f : 0f;
            var middle = pile.at + into * (pile.corner ? 0.08f : 0f);
            float top = Thing(pile, w.pileBarrel, middle + into * 0.16f - side * (0.35f + wide), 90f * Dice(4), 1f);
            float turn = Quaternion.LookRotation(into).eulerAngles.y;
            float high = Thing(pile, Box(), middle + into * 0.14f + side * (0.27f + wide), turn + Dice(-7f, 7f), w.pileBoxScale);
            Close(pile, side);
            var on = pile.things[pile.things.Count - 1].transform.position;
            Thing(pile, Box(), new Vector3(on.x, 0f, on.z) - into * 0.01f + Vector3.up * high, turn + Dice(-12f, 12f), w.pileBoxScale);
            if (Dice(3) > 0)
            {
                Thing(pile, Box(), pile.Niche + side * (0.47f + wide * 0.5f) + into * 0.06f, turn + Dice(-10f, 10f), w.pileBoxScale * 0.9f);
                Fit(pile);
            }
            Thing(pile, Box(), middle + into * 0.16f - side * (0.35f + wide) + Vector3.up * top, turn + Dice(-20f, 20f), w.pileBoxScale * 0.8f);
            pile.all = pile.things.Count;
        }

        // The first box right up to the barrel, so nobody sees him through the gap from the middle of the room.
        private static void Close(Pile pile, Vector3 side)
        {
            if (pile.things.Count < 2) return;
            Physics.SyncTransforms();
            if (!pile.things[0].TryGetComponent(out Collider barrel) || !pile.things[1].TryGetComponent(out Collider box)) return;
            float gap = Along(box, side, -1f) - Along(barrel, side, 1f);
            if (gap > 0.01f) pile.things[1].transform.position -= side * (gap - 0.01f);
        }

        // The one squeezed in behind them: smaller till it touches nothing, or it would push the pile over.
        private static void Fit(Pile pile)
        {
            var thing = pile.things[pile.things.Count - 1];
            if (!thing.TryGetComponent(out Collider its)) return;
            for (int i = 0; i < 5; i++)
            {
                Physics.SyncTransforms();
                bool stuck = false;
                foreach (var other in Physics.OverlapSphere(its.bounds.center, 0.6f, Physics.AllLayers, QueryTriggerInteraction.Ignore))
                    if (other != its && !other.transform.IsChildOf(thing.transform) && !Weapons.Blast.IsPlayer(other)
                        && Physics.ComputePenetration(its, its.transform.position, its.transform.rotation, other, other.transform.position, other.transform.rotation, out var way, out float deep)
                        && deep > 0.008f && way.y < 0.7f) stuck = true;
                if (!stuck) return;
                thing.transform.localScale *= 0.86f;
            }
            // No room for it at all (the trim round a door or a window): then without it.
            pile.things.Remove(thing);
            Destroy(thing);
        }

        // How far a thing reaches along this way, to its near (-1) or its far (1) end.
        private static float Along(Collider of, Vector3 way, float end)
        {
            var from = of.bounds.center + way * (end * 5f);
            return Vector3.Dot(of.ClosestPoint(from), way);
        }

        private GameObject Box() => Set.boxes.Length > 0 ? Set.boxes[Dice(Set.boxes.Length)] : null;

        // How high the next one on it stands.
        private float Thing(Pile pile, GameObject prefab, Vector3 at, float turn, float scale)
        {
            if (prefab == null) return 0f;
            var made = Instantiate(prefab, at + Vector3.up * 0.02f, Quaternion.Euler(0f, turn, 0f), Things);
            made.transform.localScale = prefab.transform.localScale * scale;
            pile.things.Add(made);
            var solid = made.GetComponent<BoxCollider>();
            return solid != null ? (solid.center.y + solid.size.y * 0.5f) * made.transform.localScale.y + 0.03f : 0.4f;
        }

        // ------------------------------------------------------------------------------------------------ him

        private void PutHim(Pile pile)
        {
            // (Not "caught": that one laughs and puffs where he comes up.)
            him = MakePumpkin(pile.Niche, false);
            if (him == null) return;
            if (him.TryGetComponent(out Game.PlayGround.RunAwayPumpkin run)) run.enabled = false;
            him.TryGetComponent(out body);
            him.TryGetComponent(out grab);
            him.TryGetComponent(out hits);
            foreach (var fsm in him.GetComponents<PlayMakerFSM>())
                if (fsm.FsmName == "Health") health = fsm.FsmVariables.FindFsmFloat("health");
            if (body != null) body.constraints |= RigidbodyConstraints.FreezePositionX | RigidbodyConstraints.FreezePositionZ;
            if (hits != null) hits.PlayerHitsOnly = true;
            if (health != null) own = health.Value;
            if (grab != null) grab.selectEntered.AddListener(OnPicked);
        }

        private void OnPicked(SelectEnterEventArgs args) => picked = true;

        // Till he's found nothing breaks him; a hit of the player's is a find, and it counts.
        private void Guard()
        {
            if (health == null) return;
            float hurt = own + Spare - health.Value;
            if (health.Value > own + 0.01f && hurt > 0.01f && hits != null && hits.LastHitByPlayer)
            {
                own = Mathf.Max(1f, own - hurt);
                Found("hit");
                return;
            }
            health.Value = own + Spare;
        }

        private void Found(string by)
        {
            if (found) return;
            found = true;
            FoundBy = by;
            if (FirstSearchAfter < 0f) FirstSearchAfter = Time.time - readyAt;
        }

        // From now on he's the dizzy one of every encounter.
        private void Free()
        {
            if (grab != null) grab.selectEntered.RemoveListener(OnPicked);
            if (health != null && health.Value > own) health.Value = own;
            health = null;
            if (body != null) body.constraints &= ~(RigidbodyConstraints.FreezePositionX | RigidbodyConstraints.FreezePositionZ);
        }

        private void Search(WideRooms w)
        {
            var feet = Feet;
            foreach (var pile in piles)
            {
                if (pile.visited || Vector3.ProjectOnPlane(pile.at - feet, Vector3.up).magnitude > 1.35f) continue;
                pile.visited = true;
                quietFrom = Time.time;
                if (FirstSearchAfter < 0f) FirstSearchAfter = Time.time - readyAt;
            }
            if (picked) Found("picked up");
            else if (his.Left <= 1) Found("his pile is gone");
            else if (Vector3.ProjectOnPlane(him.transform.position - his.Niche, Vector3.up).magnitude > 0.9f) Found("out of his pile");
            else
            {
                seenFor = Sees(w.pileSeeWithin) ? seenFor + Time.deltaTime : 0f;
                if (seenFor > 0.2f) Found("seen");
            }
        }

        // Two of four points of him in plain view, near enough, about where the player looks.
        private bool Sees(float within)
        {
            var eyes = Eyes;
            var middle = him.transform.position + Vector3.up * 0.14f;
            var to = middle - eyes;
            if (to.magnitude > within || Camera.main == null || Vector3.Angle(Camera.main.transform.forward, to) > 38f) return false;
            var side = Vector3.Cross(Vector3.up, to).normalized * 0.08f;
            int clear = 0;
            for (int i = 0; i < 4; i++)
            {
                var at = middle + (i == 1 ? Vector3.up * 0.07f : i == 2 ? side : i == 3 ? -side : Vector3.zero);
                int n = Physics.RaycastNonAlloc(eyes, (at - eyes).normalized, rays, Vector3.Distance(eyes, at) - 0.03f, Physics.AllLayers, QueryTriggerInteraction.Ignore);
                bool hidden = false;
                for (int k = 0; k < n && !hidden; k++)
                {
                    var c = rays[k].collider;
                    hidden = !Weapons.Blast.IsPlayer(c) && !Fist.IsFistBall(c) && !c.transform.IsChildOf(him.transform);
                }
                if (!hidden) clear++;
            }
            return clear >= 2;
        }

        /// <summary>For the bot, which has no eyes: it stands at his pile.</summary>
        public void LookBehind(Pile pile)
        {
            if (pile == his && him != null) Found("the bot");
            pile.visited = true;
        }

        // The top one of his pile hops: over there.
        private void Shake()
        {
            GameObject top = null;
            foreach (var t in his.things) if (t != null && (top == null || t.transform.position.y > top.transform.position.y)) top = t;
            if (top == null || !top.TryGetComponent(out Rigidbody it) || it.isKinematic) return;
            Shakes++;
            it.linearVelocity += Vector3.up * 0.9f;
            it.angularVelocity += new Vector3(Random.Range(-1.6f, 1.6f), Random.Range(-1f, 1f), Random.Range(-1.6f, 1.6f));
            Sound(Set.hitSound, top.transform.position, 0.6f, 0.75f, 1.5f);
        }

        protected override void StepAside()
        {
            Free();
            foreach (var pile in piles)
            {
                foreach (var t in pile.things)
                {
                    if (t == null) continue;
                    // (One in the player's hand stays theirs.)
                    if (t.TryGetComponent(out XRGrabInteractable its) && its.isSelected)
                    {
                        t.transform.SetParent(transform.parent, true);
                        continue;
                    }
                    Puff(t.transform.position, 0.5f);
                    Destroy(t);
                }
                pile.things.Clear();
            }
            piles.Clear();
        }

        protected override void OnDestroy()
        {
            if (grab != null) grab.selectEntered.RemoveListener(OnPicked);
            base.OnDestroy();
        }
    }
}
