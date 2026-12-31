using System;
using System.Collections.Generic;
using System.Linq;
using Game.Bonus;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Game.Castle
{
    /// <summary>
    /// A castle door (plan/game/429-Connected-Castle.md, section 4): one door (the owner, 31 December: no double doors) that slides
    /// into the wall on its hinges' side. Locked until Unlock;
    /// then it stands a little open, and opens for a player who comes near, whatever they hold. Nothing breaks it.
    /// It shuts behind a player whose head and body are both through; back before it is shut: it opens again. A thing in the
    /// player's hands goes through it till it's clear of it, a loose one in the way is pushed to its own side.
    /// Shut behind the player: Shut is raised, once.
    /// This object's place is the middle of the opening on the floor, its z the way forward.
    /// </summary>
    public class CastleDoor : MonoBehaviour
    {
        public enum State { Locked, Unlocked, Opening, Open, Closing, Sealed }

        // Half as thick as it is.
        private const float Thick = 0.07f;
        private readonly List<Renderer> bolts = new();

        public State Now { get; private set; } = State.Locked;
        /// <summary>0 shut, 1 all the way open.</summary>
        public float Share { get; private set; }
        /// <summary>How long the player has been all the way through (seconds).</summary>
        public float ThroughFor { get; private set; }
        /// <summary>Times it opened, began to shut, and gave up shutting because the player came back.</summary>
        public int Opened { get; private set; }
        public int Closings { get; private set; }
        public int TurnedBack { get; private set; }
        /// <summary>Times it waited for a head, a hand or the body in its way, and things it pushed out of its way (for tests).</summary>
        public int Waits { get; private set; }
        public int Pushed { get; private set; }
        /// <summary>Hits on it while it was locked.</summary>
        public int Knocks { get; private set; }

        /// <summary>The door is shut behind the player.</summary>
        public event Action Shut;
        /// <summary>The door never shuts behind the player (the last one of the prototype): it only says they are through.</summary>
        public bool StaysOpen { get; set; }
        public event Action Through;

        private CastleSettings set;
        private float half, high;
        private Transform leaf;
        private BoxCollider leafPart, seal;
        private Transform clover;
        private Light glow;
        private AudioSource voice;
        private XROrigin origin;
        private CharacterController body;
        private readonly List<XRBaseInteractor> hands = new();
        private readonly Dictionary<Collider, float> letThrough = new();
        private readonly Dictionary<Rigidbody, float> inTheWay = new();
        private readonly List<Collider> done = new();
        private static readonly Collider[] found = new Collider[48];
        private float nextLook, nextKnock, glowTo;
        private bool waiting, toldThrough;

        /// <summary>Puts one up. Its look: a copy of Look, or a plain one of this material.</summary>
        public static CastleDoor Make(Transform under, Vector3 at, Quaternion forward, GameObject look, Material plain)
        {
            var door = new GameObject("Castle Door").AddComponent<CastleDoor>();
            door.transform.SetParent(under, false);
            door.transform.SetPositionAndRotation(at, forward);
            door.Build(look, plain);
            return door;
        }

        private void Build(GameObject look, Material plain)
        {
            set = CastleSettings.I;
            half = set.wide * 0.5f;
            high = set.high;
            int wall = LayerMask.NameToLayer("Wall");
            Leaf(look, plain, wall);
            // (A body of its own, so a knock on the seal is told to this door.)
            var solid = gameObject.AddComponent<Rigidbody>();
            solid.isKinematic = true;
            solid.useGravity = false;
            // The whole doorway, as deep as its two walls: up while the door is locked or sealed. Nothing goes past its edges.
            seal = new GameObject("Seal") { layer = wall }.AddComponent<BoxCollider>();
            seal.transform.SetParent(transform, false);
            seal.center = new Vector3(0f, high * 0.5f, 0f);
            seal.size = new Vector3(half * 2f, high, 0.3f);
            // No bug walks through a castle door, open or not: only the player's room has bugs.
            var block = new GameObject("No Bugs").AddComponent<NavMeshObstacle>();
            block.transform.SetParent(transform, false);
            block.shape = NavMeshObstacleShape.Box;
            block.center = new Vector3(0f, 1f, 0f);
            block.size = new Vector3(half * 2f + 0.4f, 2.4f, 0.75f);
            block.carving = true;
            Clover();
            glow = new GameObject("Door Light").AddComponent<Light>();
            glow.transform.SetParent(transform, false);
            glow.transform.localPosition = new Vector3(0f, high - 0.35f, 0f);
            glow.type = LightType.Point;
            glow.range = 4.5f;
            glow.color = set.doorLight;
            glow.intensity = 0f;
            glow.shadows = LightShadows.None;
            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 1f;
            voice.minDistance = 1.5f;
            voice.maxDistance = 14f;
            origin = FindAnyObjectByType<XROrigin>();
            if (origin != null)
            {
                body = origin.GetComponentInChildren<CharacterController>();
                origin.GetComponentsInChildren(true, hands);
            }
            Pose();
        }

        private void Leaf(GameObject look, Material plain, int layer)
        {
            var t = leaf = new GameObject("Door Leaf") { layer = layer }.transform;
            t.SetParent(transform, false);
            leafPart = t.gameObject.AddComponent<BoxCollider>();
            // (Its own middle is its foot, in the middle of it.)
            leafPart.center = new Vector3(0f, high * 0.5f, 0f);
            leafPart.size = new Vector3(half * 2f, high, Thick * 2f);
            var solid = t.gameObject.AddComponent<Rigidbody>();
            solid.isKinematic = true;
            solid.useGravity = false;
            if (look != null)
            {
                // (The model has a front only: one front for each room.)
                foreach (float face in new[] { 1f, -1f })
                {
                    var front = Instantiate(look, t);
                    front.name = "Look";
                    foreach (var c in front.GetComponentsInChildren<Collider>(true)) Destroy(c);
                    foreach (var b in front.GetComponentsInChildren<MonoBehaviour>(true)) if (b is PlayMakerFSM) Destroy(b);
                    foreach (var r in front.GetComponentsInChildren<Renderer>(true))
                    {
                        r.enabled = true;
                        if (r.name.StartsWith("Chain") || r.name.StartsWith("Lock")) bolts.Add(r);
                    }
                    front.SetActive(true);
                    Fit(front.transform, t, face);
                }
            }
            else
            {
                var shape = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(shape.GetComponent<Collider>());
                shape.transform.SetParent(t, false);
                shape.transform.localPosition = new Vector3(0f, high * 0.5f, 0f);
                shape.transform.localScale = new Vector3(half * 2f, high, Thick * 2f);
                if (plain != null) shape.GetComponent<Renderer>().sharedMaterial = plain;
            }
        }

        // The door model fills the opening: as wide and high as that, its front to that side.
        private void Fit(Transform shape, Transform t, float face)
        {
            shape.localPosition = Vector3.zero;
            shape.localRotation = Quaternion.identity;
            shape.localScale = Vector3.one;
            // (By its leaf alone: chains and locks stand out of it.)
            var wood = shape.GetComponentsInChildren<Transform>(true).FirstOrDefault(p => p.name == "Leaf");
            if (wood == null) wood = shape;
            var box = LocalBounds(wood, t);
            if (box.size.x < 0.05f || box.size.y < 0.05f) return;
            var size = new Vector3(half * 2f / box.size.x, high / box.size.y, 1f);
            var turn = face > 0f ? Quaternion.identity : Quaternion.Euler(0f, 180f, 0f);
            shape.localRotation = turn;
            shape.localScale = size;
            box = LocalBounds(wood, t);
            // Back to back in the door's middle.
            shape.localPosition = new Vector3(-box.center.x, high * 0.5f - box.center.y, face > 0f ? -box.min.z : -box.max.z);
        }

        private static Bounds LocalBounds(Transform shape, Transform space)
        {
            var all = new Bounds();
            bool any = false;
            foreach (var look in shape.GetComponentsInChildren<MeshFilter>(true))
            {
                if (look.sharedMesh == null) continue;
                var b = look.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = space.InverseTransformPoint(look.transform.TransformPoint(corner));
                    if (!any) { all = new Bounds(p, Vector3.zero); any = true; }
                    else all.Encapsulate(p);
                }
            }
            return all;
        }

        // A clover over the door on both sides: dark, and bright once the Piece is taken.
        private void Clover()
        {
            if (set.clover == null) return;
            clover = new GameObject("Clovers").transform;
            clover.SetParent(transform, false);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                var one = Instantiate(set.clover, clover);
                foreach (var b in one.GetComponentsInChildren<MonoBehaviour>(true)) Destroy(b);
                foreach (var b in one.GetComponentsInChildren<Collider>(true)) Destroy(b);
                foreach (var b in one.GetComponentsInChildren<Rigidbody>(true)) Destroy(b);
                foreach (var b in one.GetComponentsInChildren<ParticleSystem>(true)) Destroy(b.gameObject);
                var box = LocalBounds(one.transform, one.transform);
                float size = 0.34f / Mathf.Max(0.01f, Mathf.Max(box.size.x, Mathf.Max(box.size.y, box.size.z)));
                one.transform.localScale = Vector3.one * size;
                // (A coin lies flat or stands: its thin side looks out of the wall.)
                var thin = box.size.x < box.size.y && box.size.x < box.size.z ? Vector3.right : box.size.y < box.size.z ? Vector3.up : Vector3.forward;
                one.transform.localRotation = Quaternion.FromToRotation(thin, Vector3.forward * side);
                one.transform.localPosition = new Vector3(0f, high + (3f - high) * 0.5f + 0.05f, side * 0.4f) - one.transform.localRotation * (box.center * size);
            }
            Light(false);
        }

        private static readonly int BaseColour = Shader.PropertyToID("_BaseColor"), Emission = Shader.PropertyToID("_EmissionColor");

        private void Light(bool on)
        {
            if (clover == null) return;
            var block = new MaterialPropertyBlock();
            foreach (var r in clover.GetComponentsInChildren<Renderer>())
            {
                r.GetPropertyBlock(block);
                block.SetColor(BaseColour, on ? Color.white : new Color(0.12f, 0.13f, 0.12f));
                block.SetColor(Emission, on ? new Color(0.2f, 0.9f, 0.25f) : Color.black);
                r.SetPropertyBlock(block);
            }
        }

        // ------------------------------------------------------------------------------------------------ what it's told

        /// <summary>The Piece is taken: the clover lights, the bolt turns, the door stands a little open. Twice does nothing.</summary>
        public bool Unlock()
        {
            if (Now != State.Locked) return false;
            Now = State.Unlocked;
            Light(true);
            glowTo = set.doorLightPower;
            Say(set.boltSound, 1f);
            Game.Story.StorySeed.GreenPoof(transform.position + Vector3.up * (high + 0.3f), set.puff);
            foreach (var bolt in bolts) if (bolt != null) bolt.enabled = false;
            seal.enabled = false;
            return true;
        }

        /// <summary>Shut for good, and at once: the door the player came in by, in a run that goes on from here.</summary>
        public void SealNow()
        {
            Now = State.Sealed;
            Share = 0f;
            Pose();
            seal.enabled = true;
            Light(true);
        }

        /// <summary>The light at the door goes out (it went on into the room).</summary>
        public void Dim() => glowTo = 0f;

        public Light Glow => glow;

        // ------------------------------------------------------------------------------------------------ every frame

        private void Update()
        {
            if (origin == null || origin.Camera == null) return;
            glow.intensity = Mathf.MoveTowards(glow.intensity, glowTo, Time.deltaTime * 4f);
            // (Out, it takes no place among the four lights a wall can have.)
            if (glow.enabled != glow.intensity > 0f) glow.enabled = glow.intensity > 0f;
            float dt = Time.deltaTime;
            Clear();
            if (Now is State.Unlocked or State.Opening or State.Open) ClearTheWay();
            if (Now is State.Locked or State.Sealed) FreeTheStuck();
            switch (Now)
            {
                case State.Unlocked:
                    Move(set.crack / (half * 2f), dt / set.openSeconds);
                    if (Near()) Open();
                    break;
                case State.Opening:
                    Move(1f, dt / set.openSeconds);
                    if (Share >= 1f) Now = State.Open;
                    break;
                case State.Open:
                    if (!IsThrough(set.through)) { ThroughFor = 0f; break; }
                    ThroughFor += dt;
                    if (ThroughFor < set.throughSeconds) break;
                    if (StaysOpen)
                    {
                        if (!toldThrough) Through?.Invoke();
                        toldThrough = true;
                        break;
                    }
                    Now = State.Closing;
                    Closings++;
                    Say(set.closeSound, 1f);
                    HeldGoThrough();
                    break;
                case State.Closing:
                    if (!IsThrough(set.back))
                    {
                        TurnedBack++;
                        ThroughFor = 0f;
                        Open();
                        break;
                    }
                    if (InTheSweep())
                    {
                        if (!waiting) Waits++;
                        waiting = true;
                        break;
                    }
                    waiting = false;
                    HeldGoThrough();
                    PushOut();
                    Move(0f, dt / set.closeSeconds);
                    if (Share <= 0f && inTheWay.Count == 0) Seal();
                    break;
            }
            Pose();
        }

        private void Open()
        {
            if (Now != State.Opening) { Opened++; Say(set.openSound, 1f); }
            Now = State.Opening;
            seal.enabled = false;
        }

        private void Seal()
        {
            Now = State.Sealed;
            Pose();
            seal.enabled = true;
            foreach (var held in letThrough.Keys) if (held != null) Physics.IgnoreCollision(held, seal, true);
            Say(set.sealSound, 1f);
            Shut?.Invoke();
        }

        private void Move(float to, float step) => Share = Mathf.MoveTowards(Share, to, step);

        // Shut it fills the opening; open it's out of it, in the wall on the left (as the player comes: where its hinges are).
        private void Pose()
        {
            float eased = Share * Share * (3f - 2f * Share);
            leaf.localPosition = new Vector3(-half * 2f * eased, 0f, 0f);
        }

        private Vector3 Local(Vector3 world) => transform.InverseTransformPoint(world);

        /// <summary>The player's head this near its middle (metres, along the floor).</summary>
        public bool PlayerWithin(float metres)
        {
            if (origin == null || origin.Camera == null) return false;
            var head = Local(origin.Camera.transform.position);
            return new Vector2(head.x, head.z).magnitude < metres;
        }

        /// <summary>The player's head is on its other side.</summary>
        public bool PlayerPast => origin != null && origin.Camera != null && Local(origin.Camera.transform.position).z > 0f;

        private bool Near()
        {
            var head = Local(origin.Camera.transform.position);
            return new Vector2(head.x, head.z).magnitude < set.opensAt && head.y > -0.5f && head.y < 3.5f;
        }

        /// <summary>The player's body: where the game moves it (Body Under Head keeps it under the headset).</summary>
        private Vector3 Body => body != null ? body.transform.TransformPoint(body.center) : origin.Camera.transform.position;

        // The head and the body both this far past the door. (Not a hand, a weapon or a thrown thing: those are never asked.)
        private bool IsThrough(float far) => Local(origin.Camera.transform.position).z > far && Local(Body).z > far;

        // The head, the body or a hand where the door runs.
        private bool InTheSweep()
        {
            if (Sweeps(origin.Camera.transform.position, 0.16f) || Sweeps(Body, body != null ? body.radius : 0.2f)) return true;
            foreach (var hand in hands)
                if (hand != null && hand.isActiveAndEnabled && Sweeps(hand.transform.position, 0.08f)) return true;
            return false;
        }

        private bool Sweeps(Vector3 world, float more)
        {
            var p = Local(world);
            return Mathf.Abs(p.z) < Thick + more && Mathf.Abs(p.x) < half + more && p.y > -0.3f && p.y < high + 0.2f;
        }

        // ------------------------------------------------------------------------------------------------ things in the doorway

        /// <summary>It's in one of the player's hands (or in a socket on them).</summary>
        public static bool IsHeld(Rigidbody thing) =>
            thing != null && thing.TryGetComponent(out XRGrabInteractable grab) && grab.isSelected;

        // What the player holds goes through the door (it'd jam it, or be jammed) till it's clear of it.
        private void HeldGoThrough()
        {
            foreach (var hand in hands)
            {
                if (hand == null || !hand.isActiveAndEnabled || !hand.hasSelection) continue;
                foreach (var held in hand.interactablesSelected)
                {
                    if (held == null) continue;
                    foreach (var part in held.transform.GetComponentsInChildren<Collider>())
                    {
                        if (part.isTrigger) continue;
                        if (!letThrough.ContainsKey(part)) Ignore(part, true);
                        letThrough[part] = Time.time;
                    }
                }
            }
        }

        private void Ignore(Collider part, bool on)
        {
            Physics.IgnoreCollision(part, leafPart, on);
            Physics.IgnoreCollision(part, seal, on);
        }

        // Solid again for each other once the thing is out of the doorway.
        private void Clear()
        {
            if (letThrough.Count == 0 || Now == State.Closing || Time.time < nextLook) return;
            nextLook = Time.time + 0.15f;
            done.Clear();
            foreach (var part in letThrough.Keys)
                if (part == null || !Touches(part.bounds)) done.Add(part);
            foreach (var part in done)
            {
                if (part != null) Ignore(part, false);
                letThrough.Remove(part);
            }
        }

        /// <summary>Things still let through it (for tests).</summary>
        public int LetThrough => letThrough.Count;

        private bool Touches(Bounds box)
        {
            var way = transform.forward;
            float far = Mathf.Abs(Vector3.Dot(box.center - transform.position, way));
            float deep = Mathf.Abs(way.x) * box.extents.x + Mathf.Abs(way.z) * box.extents.z;
            return far < deep + 0.17f;
        }

        // A loose thing in the door's way: after a moment it goes to the side it's more on, a little every step.
        private void PushOut()
        {
            int n = Physics.OverlapBoxNonAlloc(transform.TransformPoint(new Vector3(0f, high * 0.5f, 0f)), new Vector3(half, high * 0.5f, Thick + 0.04f),
                found, transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            var now = new HashSet<Rigidbody>();
            for (int i = 0; i < n; i++)
            {
                var thing = found[i].attachedRigidbody;
                if (thing == null || thing.isKinematic || thing.transform.IsChildOf(transform) || thing.transform.IsChildOf(origin.transform) || IsHeld(thing)) continue;
                now.Add(thing);
                if (!inTheWay.TryGetValue(thing, out float since)) { inTheWay[thing] = Time.time; continue; }
                if (Time.time - since < set.debrisSeconds) continue;
                float side = Local(thing.worldCenterOfMass).z >= 0f ? 1f : -1f;
                if (Time.time - since < set.debrisSeconds + 0.1f) Pushed++;
                thing.WakeUp();
                var way = transform.forward * side;
                thing.linearVelocity = way * 1.4f + Vector3.up * Mathf.Min(0.2f, thing.linearVelocity.y);
                // (Wedged there: a nudge as well.)
                if (Time.time - since > set.debrisSeconds + 1f) thing.position += way * 0.12f;
            }
            done.Clear();
            gone.Clear();
            foreach (var thing in inTheWay.Keys) if (thing == null || !now.Contains(thing)) gone.Add(thing);
            foreach (var thing in gone) inTheWay.Remove(thing);
        }

        /// <summary>Things handed back out of the shut door (for tests).</summary>
        public int Freed { get; private set; }
        private float nextFree;

        // What the hands held a moment ago, near the shut door.
        private readonly Dictionary<Rigidbody, float> letGo = new();

        // A hand can push what it holds into the shut door or right through it, as through any wall. Let go there, it comes out on
        // the player's side: no weapon is lost behind the door or stays stuck in it.
        private void FreeTheStuck()
        {
            foreach (var hand in hands)
                if (hand != null && hand.isActiveAndEnabled && hand.hasSelection)
                    foreach (var held in hand.interactablesSelected)
                        if (held is XRGrabInteractable && held.transform.TryGetComponent(out Rigidbody thing)) letGo[thing] = Time.time;
            if (Time.time < nextFree) return;
            nextFree = Time.time + 0.1f;
            gone.Clear();
            foreach (var (thing, at) in letGo)
            {
                if (thing == null || Time.time - at > 1f) { gone.Add(thing); continue; }
                var here = Local(thing.worldCenterOfMass);
                if (Mathf.Abs(here.x) < half + 0.3f && Mathf.Abs(here.z) < 1.5f) HandOut(thing);
            }
            foreach (var thing in gone) letGo.Remove(thing);
            int n = Physics.OverlapBoxNonAlloc(transform.TransformPoint(new Vector3(0f, high * 0.5f, 0f)), new Vector3(half, high * 0.5f, 0.1f), found, transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (found[i].attachedRigidbody is { } stuck && stuck != null) HandOut(stuck);
        }

        private void HandOut(Rigidbody thing)
        {
            if (thing.isKinematic || thing.transform.IsChildOf(transform) || thing.transform.IsChildOf(origin.transform) || IsHeld(thing)) return;
            var way = transform.forward * (Local(origin.Camera.transform.position).z >= 0f ? 1f : -1f);
            float least = float.MaxValue;
            foreach (var part in thing.GetComponentsInChildren<Collider>())
            {
                if (part.isTrigger || !part.enabled) continue;
                var box = part.bounds;
                least = Mathf.Min(least, Vector3.Dot(box.center - transform.position, way) - Mathf.Abs(way.x) * box.extents.x - Mathf.Abs(way.z) * box.extents.z);
            }
            if (least >= 0.15f || least == float.MaxValue) return;
            thing.position += way * (0.18f - least);
            thing.linearVelocity = Vector3.zero;
            thing.angularVelocity = Vector3.zero;
            thing.WakeUp();
            Freed++;
        }

        /// <summary>Things eased out of the walkway (for tests).</summary>
        public int Eased => walkway.Eased;
        private readonly CastleWalkway walkway = new();
        private readonly List<Rigidbody> gone = new();

        // Loose things lying in the walkway of an unlocked door go gently to its side: nobody is shut in by a box.
        private void ClearTheWay() => walkway.Clear(transform.position, transform.rotation, origin.transform, set.debrisSeconds);

        // ------------------------------------------------------------------------------------------------ knocking

        // A hit on the locked door rings, and does nothing else (the giants behind it are the brief's phase 4).
        private void OnCollisionEnter(Collision collision)
        {
            if (Now != State.Locked || Time.time < nextKnock || collision.relativeVelocity.magnitude < 1.2f) return;
            nextKnock = Time.time + 0.35f;
            Knocks++;
            Say(set.knockSound, Mathf.Clamp01(collision.relativeVelocity.magnitude / 5f));
        }

        private void Say(AudioClip clip, float loud)
        {
            if (clip != null && voice != null) voice.PlayOneShot(clip, loud * set.volume);
        }

        /// <summary>
        /// The door goes along with its rooms when the castle is moved (Castle Run). What the hands hold follows a moment later in
        /// the frame, so where it is isn't asked before the next steps of the physics: asked at once, a sword still in the
        /// doorway counted as out of it, the door was solid for it again and kicked it 7 cm.
        /// </summary>
        public void Moved() => nextLook = Time.time + 0.3f;
    }
}
