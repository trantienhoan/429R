using System;
using System.Collections.Generic;
using Game.Bonus;
using Game.Combat;
using Game.Enemies;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Game.Adventure
{
    /// <summary>What can be hit for points on the slime field: a ball round its middle.</summary>
    public class RangeMark : MonoBehaviour
    {
        public enum What { Start, Ring, Slime, Bell }

        public What what;
        public float radius = 0.3f;
        public Vector3 middle;
        public RangeSlime slime;
        /// <summary>It's there to be hit now.</summary>
        public bool open = true;
        [NonSerialized] public float backAt = -1f;
        /// <summary>For one without a slime of the field (the Last Tower's): how it goes (metres a second), and whose it is.</summary>
        [NonSerialized] public Vector3 going;
        [NonSerialized] public int seen = -1;

        public Vector3 Middle => transform.TransformPoint(middle);
        public bool Open => open && isActiveAndEnabled;
    }

    /// <summary>
    /// A slime of gate 1's field: one that hops along a lane between the cover, a flying one round the treetops and through the
    /// arch, or the giant that goes from corner to corner, puffs up in the middle and tosses a snowball far away. Only the user's
    /// two models, moved here: no brain, no health, nothing that comes at the player. It's made once and used again.
    /// A lane goes behind the cover for about a second and comes out again with a leap; a spot something stands on is leapt
    /// over. Called, it comes to the middle. Every third hopper peeks out from under a present: the first hit knocks it off.
    /// Led (the Knight's Arsenal, 2026-12-27): it goes nowhere by itself, the game says where it stands and when it hops.
    /// </summary>
    public class RangeSlime : MonoBehaviour
    {
        public enum Kind { Hopper, Flyer, Giant }

        private struct Step
        {
            public float x, z, wait;
            public bool leap;
            public Step(float x, float z, float wait = 0f, bool leap = false) { this.x = x; this.z = z; this.wait = wait; this.leap = leap; }
        }

        // Metres from the player's spot: x to the right, z ahead. A lane begins and ends out of sight.
        private static readonly Step[][] HopperLanes =
        {
            // Behind the front pile, through the gap, the open middle, behind the far pile and round again.
            new Step[] { new(-3.9f, 4.3f), new(-2.9f, 4.2f), new(-2.0f, 4.15f), new(-0.9f, 3.9f, 1.1f, true), new(0.05f, 4.4f, 0.5f), new(0.35f, 5.3f, 0.9f), new(-0.7f, 5.8f), new(-1.7f, 5.8f), new(-2.7f, 5.7f, 0f, true), new(-3.7f, 5.4f) },
            // Behind the wall, over it, the open middle, back behind it.
            new Step[] { new(4.3f, 5.0f), new(3.4f, 4.9f), new(2.5f, 4.85f), new(2.3f, 3.05f, 1.0f, true), new(1.2f, 3.3f, 0.3f), new(0.35f, 3.9f, 1.0f), new(0.4f, 5.0f, 0.4f), new(1.6f, 5.3f), new(2.7f, 5.2f, 0f, true), new(3.8f, 5.3f) },
            // From the far corner down the middle and off behind the far pile.
            new Step[] { new(3.4f, 8.6f), new(2.2f, 8.0f, 0f, true), new(1.3f, 7.5f, 0.6f), new(1.35f, 6.3f, 0f), new(0.5f, 5.0f, 1.0f, true), new(-0.5f, 4.5f, 0.6f), new(-1.0f, 5.9f), new(-2.2f, 6.1f, 0f, true), new(-3.6f, 6.2f) },
        };

        private static readonly Step[] GiantLane =
        {
            new(-4.3f, 9.0f), new(-3.0f, 9.3f), new(-1.5f, 8.7f, 0f, true), new(-0.7f, 8.2f, 2.6f), new(1.4f, 8.6f), new(2.9f, 9.2f, 0f, true), new(4.4f, 9.2f, 0.8f),
            new(2.9f, 9.3f), new(1.5f, 8.7f, 0f, true), new(-0.5f, 8.1f, 2.6f), new(-1.2f, 8.6f), new(-2.8f, 9.4f, 0f, true), new(-4.3f, 9.0f, 0.8f),
        };

        // Round the treetops, down and through the arch, over the piles.
        private static readonly Vector3[] Sky =
        {
            new(-3.4f, 2.3f, 6.6f), new(-1.8f, 1.7f, 5.1f), new(-0.2f, 1.35f, 4.7f), new(1.35f, 1.05f, 6.4f), new(1.5f, 1.8f, 8.2f),
            new(3.4f, 2.6f, 7.2f), new(2.6f, 1.9f, 5.0f), new(0.6f, 2.1f, 4.4f), new(-1.2f, 2.6f, 6.4f), new(-2.4f, 2.7f, 8.4f),
        };

        public Kind What { get; private set; }
        public RangeMark Mark { get; private set; }
        /// <summary>It's out there (not popped and waiting to come back).</summary>
        public bool Out { get; private set; }
        /// <summary>The giant is puffing up for a toss.</summary>
        public bool WindingUp { get; private set; }
        /// <summary>The player's eyes can see it (kept by the game).</summary>
        public bool Seen { get; set; }
        /// <summary>This life of it was seen already (kept by the game).</summary>
        public bool Counted { get; set; }
        /// <summary>It has a present on its head, down to its eyes.</summary>
        public bool Boxed { get; private set; }
        /// <summary>Which way and how fast it goes (metres a second), for the hammer's little help.</summary>
        public Vector3 Going { get; private set; }
        /// <summary>A game says where it goes.</summary>
        public bool Led { get; private set; }
        /// <summary>Led: in the air, or it still has a hop to make.</summary>
        public bool Hopping => What == Kind.Flyer ? stays && Time.time < crossFrom + crossSeconds : hopping || hops.Count > 0;
        /// <summary>Led: how far it leans off its spot (a tower's wobble).</summary>
        public Vector3 Sway { get; set; }

        private WinterField field;
        private GiantSlime jelly;
        private FlyingSlime wings;
        private Transform body, gaze, face;
        private Renderer[] jellySkins;
        private static MaterialPropertyBlock paint;
        private static readonly int BaseColour = Shader.PropertyToID("_BaseColor");
        private Step[] lane;
        private int step, lanes;
        private float size, along, comeAt = -1f, bornAt, waitUntil, hopFrom, hopSeconds, hopHigh, tossAt = -1f, laughAt = -1f, nextLaugh, rang;
        private Vector3 a, b, was;
        private bool hopping, called;
        private readonly Queue<(Vector3 to, bool leap)> hops = new();
        private float swell = 1.6f, crossFrom, crossSeconds;
        private bool stays;
        private Action<Vector3> throws;
        // The present: under the slime's top while it's worn, by itself while it flies off.
        private const int BoxEvery = 3;
        private const float BoxHigh = 0.88f, BoxSize = 0.76f;
        private Transform box, boxOn;
        private Vector3 boxAt, boxScale, boxGoes, boxSpin;
        private Quaternion boxTurn;
        private bool boxFlies;
        private int lives;

        // ------------------------------------------------------------------------------------------------ making one

        /// <summary>Big: its size (0: the field's own for its kind). Led: a game says where it goes.</summary>
        public static RangeSlime Make(WinterField field, Kind kind, int number, float big = 0f, bool led = false)
        {
            var set = field.Set;
            var root = new GameObject(kind + " Slime " + number);
            root.transform.SetParent(field.transform, false);
            var s = root.AddComponent<RangeSlime>();
            s.field = field;
            s.What = kind;
            s.Led = led;
            s.lanes = number;
            // Put together while it's off: its health, its FSM and its damage never wake.
            root.SetActive(false);
            var prefab = kind == Kind.Flyer ? (set.flyer != null ? set.flyer.gameObject : null) : set.slime != null ? set.slime.gameObject : null;
            if (prefab == null) return s;
            var made = Instantiate(prefab, root.transform);
            foreach (var d in made.GetComponentsInChildren<EnemyHitDamage>(true)) DestroyImmediate(d);
            foreach (var f in made.GetComponentsInChildren<PlayMakerFSM>(true)) DestroyImmediate(f);
            s.size = big > 0f ? big : kind == Kind.Flyer ? set.flyerSize : kind == Kind.Giant ? set.giantSize : set.hopperSize;
            made.transform.localPosition = Vector3.zero;
            made.transform.localRotation = Quaternion.identity;
            made.transform.localScale = Vector3.one * s.size;
            s.body = made.transform;
            s.gaze = new GameObject("Gaze").transform;
            s.gaze.SetParent(root.transform, false);
            root.SetActive(true);

            s.jelly = made.GetComponent<GiantSlime>();
            s.wings = made.GetComponent<FlyingSlime>();
            var mark = made.AddComponent<RangeMark>();
            mark.what = RangeMark.What.Slime;
            mark.slime = s;
            s.Mark = mark;
            if (s.jelly != null)
            {
                s.jelly.Unbreakable = true;
                s.jelly.TurnSpeed = 420f;
                s.jelly.FaceTarget = s.gaze;
                // (A hat or a present on its head: no crown.)
                s.jelly.Crown = false;
                // (Its own hit ball: off when it wakes, for the rounds it was made for.)
                var ball = made.GetComponent<SphereCollider>();
                ball.enabled = true;
                mark.middle = ball.center;
                mark.radius = ball.radius * s.size;
            }
            else
            {
                mark.middle = Vector3.zero;
                mark.radius = 0.15f * s.size;
            }
            if (kind == Kind.Giant) s.Hat();
            if (kind == Kind.Hopper && !led) s.Box(number);
            if (kind == Kind.Hopper && set.hopperPaint != null)
            {
                // (Its eyes and its mouth keep their own look.)
                s.jellySkins = Array.FindAll(made.GetComponentsInChildren<Renderer>(true), r => r is SkinnedMeshRenderer or MeshRenderer &&
                    r.name.IndexOf("eye", StringComparison.OrdinalIgnoreCase) < 0 && r.name.IndexOf("mouth", StringComparison.OrdinalIgnoreCase) < 0);
                foreach (var r in s.jellySkins) r.sharedMaterial = set.hopperPaint;
            }
            s.Away(led ? -1f : 0.01f);
            return s;
        }

        private const float DrawnHat = 0.5f;

        // The giant's hat, on its head (it tips up with the mouth), with a gold bell to hit.
        private void Hat()
        {
            foreach (var t in body.GetComponentsInChildren<Transform>(true)) if (t.name.StartsWith("Giant_Slime_Below")) face = t;
            var top = new GameObject("Hat").transform;
            top.SetParent(body, false);
            // (The new slime's top is lower: no stem inside the hat.)
            top.localPosition = Vector3.up * (jelly != null && jelly.Drawn ? DrawnHat : 0.7f);
            if (face != null) top.SetParent(face, true);
            var hat = ModelLook.Make(field.Dress.hat, top, 0.42f * size, true);
            if (hat != null) hat.Turn = 0f;
            var bell = new GameObject("Hat Bell").transform;
            bell.SetParent(top, false);
            bell.position = top.position + Vector3.up * (0.3f * size);
            var look = ModelLook.Make(field.Dress.bell, bell, 0.17f * size);
            if (look != null) look.Turn = 0f;
            var mark = bell.gameObject.AddComponent<RangeMark>();
            mark.what = RangeMark.What.Bell;
            mark.slime = this;
            mark.radius = 0.1f * size;
            Bell = mark;
        }

        public RangeMark Bell { get; private set; }

        // A present on its head, down to its eyes: one of the field's own, but in the slime's colour, so it isn't taken for
        // cover. It tips up with the mouth.
        private void Box(int which)
        {
            var boxes = field.Dress.boxes;
            if (boxes.Length == 0) return;
            boxOn = body;
            foreach (var t in body.GetComponentsInChildren<Transform>(true)) if (t.name.StartsWith("Giant_Slime_Below")) boxOn = t;
            box = new GameObject("Box Helmet").transform;
            box.SetParent(body, false);
            box.localPosition = Vector3.up * BoxHigh;
            box.localRotation = Quaternion.Euler(8f, 14f, 5f);
            var look = ModelLook.Make(boxes[which % boxes.Length], box, BoxSize * size);
            if (look != null) look.enabled = false;
            box.SetParent(boxOn, true);
            (boxAt, boxTurn, boxScale) = (box.localPosition, box.localRotation, box.localScale);
            box.gameObject.SetActive(false);
        }

        private void Wear(bool on)
        {
            if (box == null) return;
            Boxed = on;
            if (boxFlies && !on) return;
            boxFlies = false;
            if (on)
            {
                box.SetParent(boxOn, false);
                (box.localPosition, box.localRotation, box.localScale) = (boxAt, boxTurn, boxScale);
            }
            box.gameObject.SetActive(on);
        }

        /// <summary>The present flies off its head; the slime stands there with its mouth open for a moment.</summary>
        public void Unbox()
        {
            if (!Boxed) return;
            Boxed = false;
            boxFlies = true;
            box.SetParent(field.transform, true);
            boxGoes = field.transform.TransformDirection(new Vector3(Random.Range(-0.9f, 0.9f), 3.4f, 1.5f));
            boxSpin = new Vector3(Random.Range(240f, 420f), Random.Range(-120f, 120f), Random.Range(-90f, 90f));
            var of = field.Set.Of(field.Dress.boxStuff);
            if (of != null) field.Sound(WinterField.One(of.sounds), box.position, of.volume * 0.7f, 1.25f);
            called = false;
            waitUntil = Mathf.Max(waitUntil, Time.time + 0.9f);
            if (jelly == null) return;
            jelly.Kick(0.6f);
            jelly.OpenFor(0.7f);
        }

        // Up, over, and to pieces on the ground.
        private void BoxFlies()
        {
            boxGoes += Physics.gravity * Time.deltaTime;
            box.position += boxGoes * Time.deltaTime;
            box.Rotate(boxSpin * Time.deltaTime, Space.World);
            if (box.position.y > field.transform.position.y + 0.2f) return;
            boxFlies = false;
            box.gameObject.SetActive(false);
            field.Crumble(field.Dress.boxStuff, new Bounds(box.position, Vector3.one * (BoxSize * size * 0.8f)));
        }

        // ------------------------------------------------------------------------------------------------ coming and going

        /// <summary>Out of the field; back after this many seconds (below 0: not by itself).</summary>
        public void Away(float back)
        {
            Out = false;
            WindingUp = false;
            Seen = false;
            Counted = false;
            Wear(false);
            hopping = called = false;
            tossAt = laughAt = -1f;
            hops.Clear();
            Sway = Vector3.zero;
            throws = null;
            comeAt = back < 0f ? -1f : Time.time + back;
            if (body != null) body.gameObject.SetActive(false);
        }

        private void Come()
        {
            comeAt = -1f;
            Out = true;
            bornAt = Time.time;
            step = 0;
            if (What == Kind.Flyer)
            {
                along = lanes * Sky.Length * 0.5f;
                transform.localPosition = On(along);
                if (wings != null) wings.Dress(field.Set.flyerColours.Length > 0 ? field.Set.flyerColours[Random.Range(0, field.Set.flyerColours.Length)] : Color.green);
            }
            else
            {
                lane = What == Kind.Giant ? GiantLane : HopperLanes[lanes % HopperLanes.Length];
                transform.localPosition = new Vector3(lane[0].x, 0f, lane[0].z);
                waitUntil = Time.time + 0.1f;
                if (jelly != null) jelly.Puff = 0f;
                Paint();
            }
            lanes++;
            if (What == Kind.Hopper) Wear(lives++ % BoxEvery == 1);
            was = transform.position;
            body.localScale = Vector3.one * 0.01f;
            body.gameObject.SetActive(true);
        }

        /// <summary>Led: there it is, on this spot (metres from the player's, x to the right, z ahead).</summary>
        public void ComeAt(Vector3 at)
        {
            Away(-1f);
            Out = true;
            bornAt = Time.time;
            waitUntil = 0f;
            transform.localPosition = a = b = at;
            stays = false;
            if (jelly != null) jelly.Puff = 0f;
            Paint();
            if (wings != null) wings.Dress(field.Set.flyerColours.Length > 0 ? field.Set.flyerColours[Random.Range(0, field.Set.flyerColours.Length)] : Color.green);
            was = transform.position;
            body.localScale = Vector3.one * 0.01f;
            body.gameObject.SetActive(true);
        }

        /// <summary>Led: one more hop, after those it still has to make. After: it waits this long first (seconds).
        /// A flying one flies there instead, and stays.</summary>
        public void HopTo(Vector3 to, bool leap = true, float after = 0f)
        {
            if (!Out) return;
            if (What == Kind.Flyer)
            {
                a = transform.localPosition;
                b = to;
                crossFrom = Time.time + after;
                crossSeconds = Mathf.Clamp(Vector3.Distance(a, b) / 4.5f, 0.6f, 1.6f);
                stays = true;
                return;
            }
            if (after > 0f) waitUntil = Mathf.Max(waitUntil, Time.time + after);
            hops.Enqueue((to, leap));
        }

        /// <summary>Led: its cheeks swell for this long, its mouth opens, and it throws.</summary>
        public void Swell(float seconds, Action<Vector3> thrown)
        {
            if (!Out || (jelly == null && wings == null)) return;
            swell = Mathf.Max(0.5f, seconds);
            throws = thrown;
            tossAt = Time.time + swell;
            WindingUp = true;
            if (wings != null) wings.WindUp(swell);
        }

        /// <summary>Led, the flying one: from here to there in this many seconds, then it's gone.</summary>
        public void Cross(Vector3 from, Vector3 to, float seconds)
        {
            ComeAt(from);
            b = to;
            crossFrom = Time.time;
            crossSeconds = Mathf.Max(0.5f, seconds);
        }

        /// <summary>Hit, but still there: it winces.</summary>
        public void Wince()
        {
            if (!Out || jelly == null) return;
            jelly.Kick(0.7f);
            jelly.OpenFor(0.4f);
        }

        // A hopper's colour, another each time.
        private void Paint()
        {
            var colours = field.Set.hopperColours;
            if (jellySkins == null || colours.Length == 0) return;
            paint ??= new MaterialPropertyBlock();
            var colour = colours[Random.Range(0, colours.Length)];
            foreach (var r in jellySkins)
            {
                r.GetPropertyBlock(paint);
                paint.SetColor(BaseColour, colour);
                r.SetPropertyBlock(paint);
            }
        }

        /// <summary>Popped: paint, a squelch (heard this many seconds after), gone for a moment.</summary>
        public void Pop(Vector3 at, float heard = 0f)
        {
            if (!Out) return;
            var set = field.Set;
            if (set.popEffect != null) EffectPool.Play(set.popEffect, Mark.Middle, set.popEffectSize * size * (What == Kind.Flyer ? 0.5f : 1f));
            field.Sound(WinterField.One(set.popSounds), Mark.Middle, 0.9f, What == Kind.Giant ? 0.85f : Random.Range(1f, 1.15f), heard);
            Away(Led ? -1f : What == Kind.Giant ? set.backAfter * 4f : set.backAfter);
        }

        /// <summary>To the middle, now: nobody else can be seen.</summary>
        public void Call()
        {
            if (!Out || called || Led || What == Kind.Flyer) return;
            called = true;
            waitUntil = 0f;
        }

        /// <summary>Missed: it laughs, and tosses something at the far trees.</summary>
        public void Laugh(bool toss)
        {
            if (!Out || Time.time < nextLaugh) return;
            nextLaugh = Time.time + 1.8f;
            field.Sound(WinterField.One(field.Set.laughs), Mark.Middle, 0.7f, What == Kind.Giant ? 0.85f : 1.15f);
            if (jelly != null)
            {
                jelly.Kick(0.35f);
                jelly.Show(SlimeFeeling.Laugh, 1.1f);
            }
            else if (wings != null)
            {
                wings.Wobble(0.8f);
                wings.Show(SlimeFeeling.Laugh, 1.1f);
            }
            if (toss) field.Toss(Mark.Middle + Vector3.up * 0.2f);
        }

        // ------------------------------------------------------------------------------------------------ moving

        private void Update()
        {
            if (body == null || Time.deltaTime <= 0f) return;
            if (boxFlies) BoxFlies();
            if (!Out)
            {
                if (comeAt >= 0f && Time.time >= comeAt) Come();
                return;
            }
            float grown = Mathf.Clamp01((Time.time - bornAt) / 0.25f);
            body.localScale = Vector3.one * (size * Mathf.Max(0.02f, grown));
            if (What == Kind.Flyer) Fly();
            else Hop();
            Going = (transform.position - was) / Time.deltaTime;
            was = transform.position;
        }

        private void Hop()
        {
            if (hopping)
            {
                float t = (Time.time - hopFrom) / hopSeconds;
                if (t < 1f)
                {
                    transform.localPosition = Vector3.Lerp(a, b, t) + Vector3.up * (hopHigh * 4f * t * (1f - t));
                    gaze.position = field.transform.TransformPoint(b + (b - a).normalized * 3f) + Vector3.up * 0.4f;
                    return;
                }
                hopping = false;
                transform.localPosition = b;
                if (jelly != null) jelly.Kick(hopHigh > 0.6f ? 0.5f : 0.28f);
                field.Sound(WinterField.One(field.Set.hopSounds), transform.position, What == Kind.Giant ? 0.5f : 0.22f, What == Kind.Giant ? 0.8f : 1.2f);
            }
            if (field.Head != null) gaze.position = field.Head.position;
            WindUp();
            if (laughAt >= 0f && Time.time >= laughAt)
            {
                laughAt = -1f;
                Laugh(false);
            }
            if (Led)
            {
                transform.localPosition = b + Sway;
                if (hops.Count == 0 || Time.time < waitUntil) return;
                var next = hops.Dequeue();
                Go(next.to, next.leap);
                return;
            }
            if (Time.time < waitUntil) return;
            Next();
        }

        // The giant in the middle: its cheeks swell, its mouth opens, and out goes a snowball, far away.
        private void WindUp()
        {
            if (jelly == null || (What != Kind.Giant && !Led)) return;
            if (tossAt < 0f)
            {
                jelly.Puff = Mathf.MoveTowards(jelly.Puff, 0f, Time.deltaTime);
                return;
            }
            float left = tossAt - Time.time;
            jelly.Puff = Mathf.Clamp01(1f - left / swell) * (What == Kind.Giant ? 0.22f : 0.4f);
            if (left < 0.45f) jelly.OpenFor(0.3f);
            if (left > 0f) return;
            tossAt = -1f;
            WindingUp = false;
            jelly.Kick(-0.5f);
            if (throws != null) throws(jelly.Mouth);
            else field.Toss(jelly.Mouth);
        }

        private void Next()
        {
            var from = transform.localPosition;
            if (called)
            {
                // Straight to the open middle, by leaps, then on from the nearest step of its lane.
                var middle = new Vector3(What == Kind.Giant ? -0.6f : 0.15f, 0f, What == Kind.Giant ? 8.2f : 4.6f);
                var way = middle - from;
                if (way.magnitude > 0.3f)
                {
                    Go(way.magnitude > 1.9f ? from + way.normalized * 1.9f : middle, true);
                    return;
                }
                called = false;
                waitUntil = Time.time + 1f;
                float least = float.MaxValue;
                for (int i = 0; i < lane.Length; i++)
                {
                    float d = new Vector2(lane[i].x - from.x, lane[i].z - from.z).sqrMagnitude;
                    if (d >= least) continue;
                    least = d;
                    step = i;
                }
                return;
            }
            step++;
            if (step >= lane.Length)
            {
                if (What == Kind.Giant) step = 1;
                else
                {
                    // Out of sight at its end: on from another side.
                    lane = HopperLanes[lanes++ % HopperLanes.Length];
                    step = 0;
                    transform.localPosition = new Vector3(lane[0].x, 0f, lane[0].z);
                    was = transform.position;
                    return;
                }
            }
            var to = lane[step];
            bool leap = to.leap;
            // (Something stands there: over it, to the next spot.)
            if (Taken(to) && step + 1 < lane.Length)
            {
                to = lane[++step];
                leap = true;
            }
            Go(new Vector3(to.x, 0f, to.z), leap);
            waitUntil = Time.time + hopSeconds + to.wait;
            if (What == Kind.Giant && to.wait > 2f)
            {
                tossAt = Time.time + hopSeconds + 1.9f;
                WindingUp = true;
            }
            else if (to.wait >= 0.9f && Random.value < 0.35f) laughAt = Time.time + hopSeconds + 0.2f;
        }

        private bool Taken(Step s)
        {
            var at = field.transform.TransformPoint(new Vector3(s.x, 0.25f, s.z));
            float r = Mark.radius * 0.8f;
            foreach (var p in field.pieces)
                if (p.Stands && p.box.enabled && (p.box.ClosestPoint(at) - at).sqrMagnitude < r * r) return true;
            return false;
        }

        private void Go(Vector3 to, bool leap)
        {
            a = transform.localPosition;
            b = to;
            hopping = true;
            hopFrom = Time.time;
            float far = Vector3.Distance(a, b);
            hopSeconds = leap ? Mathf.Clamp(far * 0.36f, 0.5f, 0.78f) : Mathf.Clamp(far * 0.38f, 0.3f, 0.5f);
            if (What == Kind.Giant) hopSeconds *= 1.35f;
            hopHigh = leap ? 1.0f : 0.32f;
            if (jelly != null) jelly.Kick(-0.3f);
        }

        // A flying one about to throw: it swells and shakes, then it lets go at the player.
        private void Blow()
        {
            if (tossAt < 0f) return;
            float left = tossAt - Time.time, full = Mathf.Clamp01(1f - left / swell);
            body.localScale *= 1f + 0.4f * full;
            transform.localPosition += Random.insideUnitSphere * (0.015f * full);
            if (left > 0f) return;
            tossAt = -1f;
            WindingUp = false;
            if (wings != null) wings.Wobble(1f);
            throws?.Invoke(Mark.Middle + (field.Head.position - Mark.Middle).normalized * Mark.radius);
        }

        // Smooth through the points, round and round.
        private static Vector3 On(float t)
        {
            int n = Sky.Length, i = Mathf.FloorToInt(t);
            float k = t - i;
            Vector3 p0 = Sky[((i - 1) % n + n) % n], p1 = Sky[(i % n + n) % n], p2 = Sky[(i + 1) % n], p3 = Sky[(i + 2) % n];
            return 0.5f * (2f * p1 + (p2 - p0) * k + (2f * p0 - 5f * p1 + 4f * p2 - p3) * (k * k) + (3f * p1 - p0 - 3f * p2 + p3) * (k * k * k));
        }

        private void Fly()
        {
            along += Time.deltaTime * 0.95f;
            var at = On(along);
            var ahead = On(along + 0.25f) - at;
            if (Led)
            {
                float t = Mathf.Clamp01((Time.time - crossFrom) / crossSeconds);
                if (t >= 1f && !stays)
                {
                    Away(-1f);
                    return;
                }
                at = stays ? Vector3.Lerp(a, b, Mathf.SmoothStep(0f, 1f, t)) + Sway + Vector3.up * (0.07f * Mathf.Sin(Time.time * 2.6f + lanes * 1.7f))
                    : Vector3.Lerp(a, b, t) + Vector3.up * (0.16f * Mathf.Sin(t * Mathf.PI * 6f));
                ahead = b - a;
            }
            transform.localPosition = at;
            var look = field.transform.TransformDirection(ahead);
            if (field.Head != null) look = Vector3.Lerp(look.normalized, (field.Head.position - transform.position).normalized, 0.45f);
            look.y *= 0.3f;
            if (stays && field.Head != null)
            {
                // (Up there it looks down at the player.)
                look = field.Head.position - transform.position;
                look.y *= 0.7f;
                Blow();
                if (!Out) return;
            }
            if (look.sqrMagnitude > 0.001f) body.rotation = Quaternion.Slerp(body.rotation, Quaternion.LookRotation(look), 1f - Mathf.Exp(-6f * Time.deltaTime));
            // Under the bell: it turns.
            if (!Led && field.Bell != null && Time.time > rang + 2f && (transform.position - field.Bell.position).sqrMagnitude < 0.8f)
            {
                rang = Time.time;
                field.Ring(3f);
            }
        }
    }
}
