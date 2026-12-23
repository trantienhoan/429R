using System.Collections.Generic;
using System.Linq;
using Game.Combat;
using Game.FaceWorkshop;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Object = UnityEngine.Object;

namespace Game.Adventure
{
    /// <summary>
    /// The kitchen toss: candies and pumpkins at the player's sides, three pots further and further off. One lights up at a
    /// time and counts double. A minute.
    /// </summary>
    public class TossGame : YardGame
    {
        private class Pot
        {
            public Vector3 mouth;
            public int worth;
        }

        private readonly List<Pot> pots = new();
        private readonly List<Rigidbody> things = new();
        private Light glow;
        private int lit, inPot;
        private float litUntil;

        /// <summary>For tests: the pots' mouths, and the one that's lit.</summary>
        public IReadOnlyList<Vector3> Mouths => pots.ConvertAll(p => p.mouth);
        public int LitPot => lit;

        protected override string Start()
        {
            if (Set.pot == null || Set.toss.Length == 0) return "no pot or nothing to throw in the settings";
            var place = Floor(A.at, 14f, solid: true).transform;
            Put(A.at, 0f);
            seconds = 60f;
            var at = new[] { new Vector3(-0.75f, 0f, 1.7f), new Vector3(0.75f, 0f, 2.7f), new Vector3(-0.1f, 0f, 4f) };
            for (int i = 0; i < at.Length; i++)
            {
                var look = Look(Set.pot, place, A.at + at[i], Set.potSize, true, 180f);
                if (look == null) return "the pot shows nothing";
                Bounds box = default;
                bool any = false;
                foreach (var r in look.GetComponentsInChildren<Renderer>())
                {
                    if (any) box.Encapsulate(r.bounds); else box = r.bounds;
                    any = true;
                }
                pots.Add(new Pot { mouth = new Vector3(box.center.x, box.max.y, box.center.z), worth = i + 1 });
                // Its side: what misses the mouth bounces off (eight thin walls round it).
                float half = Mathf.Min(box.extents.x, box.extents.z) * 0.9f;
                for (int w = 0; w < 8; w++)
                {
                    var wall = new GameObject("Pot Side").AddComponent<BoxCollider>();
                    wall.transform.SetParent(place, false);
                    var turn = Quaternion.Euler(0f, w * 45f, 0f);
                    wall.transform.SetPositionAndRotation(new Vector3(box.center.x, box.min.y + box.size.y * 0.45f, box.center.z) + turn * Vector3.forward * half, turn);
                    wall.size = new Vector3(half * 0.86f, box.size.y * 0.9f, 0.05f);
                }
            }
            glow = new GameObject("Pot Glow").AddComponent<Light>();
            glow.transform.SetParent(place, false);
            glow.type = LightType.Point;
            glow.range = 2.2f;
            glow.intensity = 9f;
            glow.color = new Color(0.45f, 1f, 0.5f);
            var supply = place.gameObject.AddComponent<FreeSupply>();
            supply.most = 4;
            supply.again = 0.5f;
            supply.Made = go =>
            {
                if (go.TryGetComponent(out Rigidbody body)) things.Add(body);
            };
            for (int i = 0; i < Set.toss.Length; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                supply.Add(Set.toss[i], A.at + Quaternion.Euler(0f, side * (42f + 26f * (i / 2)), 0f) * Vector3.forward * 0.62f + Vector3.up);
            }
            Light(0);
            return null;
        }

        public override System.Collections.IEnumerator Settle()
        {
            yield return new WaitForSeconds(0.4f);
            Go(A.at + new Vector3(1.7f, 1.45f, 1.2f));
        }

        private void Light(int which)
        {
            lit = which;
            litUntil = Time.time + 9f;
            glow.transform.position = pots[which].mouth + Vector3.up * 0.25f;
        }

        private void NextLight() => Light((lit + Random.Range(1, pots.Count)) % pots.Count);

        public override void Tick()
        {
            base.Tick();
            if (!Running || Over) return;
            if (Time.time > litUntil) NextLight();
            for (int i = things.Count - 1; i >= 0; i--)
            {
                var b = things[i];
                if (b == null)
                {
                    things.RemoveAt(i);
                    continue;
                }
                if (b.isKinematic) continue;
                var at = b.worldCenterOfMass;
                if (at.y < A.at.y - 3f)
                {
                    things.RemoveAt(i);
                    Object.Destroy(b.gameObject);
                    continue;
                }
                if (b.TryGetComponent(out XRBaseInteractable grab) && grab.isSelected) continue;
                for (int p = 0; p < pots.Count; p++)
                {
                    var off = at - pots[p].mouth;
                    if (off.y > 0.12f || off.y < -0.45f || new Vector2(off.x, off.z).sqrMagnitude > Set.potMouth * Set.potMouth || b.linearVelocity.y > 0.5f) continue;
                    things.RemoveAt(i);
                    In(p, b);
                    break;
                }
            }
        }

        private void In(int p, Rigidbody b)
        {
            int gives = pots[p].worth * (p == lit ? 2 : 1);
            points += gives;
            inPot++;
            Pop(pots[p].mouth + Vector3.up * 0.3f, "+" + gives, p == lit ? new Color(0.5f, 1f, 0.55f) : Color.white, 1.2f);
            Sound(Set.potSound, pots[p].mouth);
            Puff(pots[p].mouth, 0.6f);
            Object.Destroy(b.gameObject);
            if (p == lit) NextLight();
        }

        protected override string Now => points + " POINTS   IN " + inPot;
        public override string Line => $"{points} POINTS\nIN THE POTS {inPot}";
    }

    /// <summary>
    /// The destruction yard: stacks of boxes, barrels, bottles and furniture, a glowing barrel in some that goes off when it
    /// breaks, and things to hit them with. No clock; STACK IT AGAIN puts it all up new. Never more than Most Things loose at
    /// once: the oldest broken bits go first. Nothing in here hurts the player: the bangs spare them, and no box wakes up.
    /// </summary>
    public class DestructionGame : YardGame
    {
        private class Keg
        {
            public GameObject go;
            public Renderer[] looks;
            public Vector3 at;
        }

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private readonly List<GameObject> made = new();
        private readonly List<Keg> kegs = new();
        private MaterialPropertyBlock block;
        private Transform place;
        private int broken, stacks, bangs;
        private float nextCount;

        protected override string More => "STACK IT AGAIN";
        public override bool Scored => false;
        /// <summary>For tests: loose things about now, and what still stands.</summary>
        public int Things { get; private set; }
        public IReadOnlyList<GameObject> Standing => made;
        public int Kegs => kegs.Count;
        public int Bangs => bangs;
        public void StackAgain() => Stack();

        protected override string Start()
        {
            if (Set.stack.Length == 0) return "nothing to break in the settings";
            place = Floor(A.at, 16f, solid: true).transform;
            // Walls nobody sees, so nothing rolls away.
            for (int i = 0; i < 4; i++)
            {
                var wall = new GameObject("Yard Wall").AddComponent<BoxCollider>();
                wall.transform.SetParent(place, false);
                var turn = Quaternion.Euler(0f, i * 90f, 0f);
                wall.transform.SetPositionAndRotation(A.at + turn * Vector3.forward * 8f + Vector3.up * 1.5f, turn);
                wall.size = new Vector3(16f, 3f, 0.3f);
            }
            var stand = A.at + Vector3.back * 2.2f;
            Put(stand, 0f);
            var tools = place.gameObject.AddComponent<FreeSupply>();
            tools.most = 1;
            for (int i = 0; i < Set.tools.Length; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                tools.Add(Set.tools[i], stand + Quaternion.Euler(0f, side * (48f + 30f * (i / 2)), 0f) * Vector3.forward * 0.65f + Vector3.up * 1.05f);
            }
            Stack();
            return null;
        }

        public override System.Collections.IEnumerator Settle()
        {
            yield return new WaitForSeconds(0.8f);
            Go(A.at + new Vector3(-1.5f, 1.4f, -1.5f));
        }

        protected override void OnMore() => Stack();

        // Five stacks in a half ring, each of a few things on one another; a glowing barrel in every other one.
        private void Stack()
        {
            kegs.Clear();
            foreach (var go in made) if (go != null) Object.Destroy(go);
            made.Clear();
            Sweep(0);
            stacks++;
            int n = 0;
            for (int s = 0; s < 5; s++)
            {
                var foot = A.at + Quaternion.Euler(0f, (s - 2) * 38f, 0f) * Vector3.forward * (1.6f + s % 2 * 1.3f) + Vector3.back * 0.4f;
                float high = 0.02f;
                int tall = 3 + s % 2;
                for (int i = 0; i < tall && high < 1.7f; i++)
                {
                    bool bomb = i == 1 && s % 2 == 1 && Set.bomb != null;
                    var prefab = bomb ? Set.bomb : Set.stack[n++ % Set.stack.Length];
                    if (prefab == null) continue;
                    var go = Object.Instantiate(prefab, foot + Vector3.up * high, Quaternion.Euler(0f, s * 40f + i * 25f, 0f), place);
                    var box = Box(go);
                    // (Its own foot on the one under it, wherever its middle is.)
                    go.transform.position += Vector3.up * (foot.y + high - box.min.y) + Vector3.ProjectOnPlane(foot - box.center, Vector3.up);
                    high += box.size.y + 0.01f;
                    made.Add(go);
                    // (No box in here wakes up and flies at the player, or spits.)
                    if (go.TryGetComponent(out Enemies.BoxBomb angry)) Object.Destroy(angry);
                    if (go.TryGetComponent(out Enemies.SpitterBox spits)) Object.Destroy(spits);
                    if (bomb) kegs.Add(new Keg { go = go, looks = go.GetComponentsInChildren<MeshRenderer>(), at = Box(go).center });
                }
                Puff(foot + Vector3.up * 0.4f, 0.8f);
            }
            Physics.SyncTransforms();
            Sound(Set.stackSound, A.at + Vector3.up);
        }

        private static Bounds Box(GameObject go)
        {
            Bounds box = new(go.transform.position, Vector3.zero);
            bool any = false;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer) continue;
                if (any) box.Encapsulate(r.bounds); else box = r.bounds;
                any = true;
            }
            return box;
        }

        public override void Tick()
        {
            base.Tick();
            Glow();
            if (!Running || Time.time < nextCount) return;
            nextCount = Time.time + 0.2f;
            for (int i = made.Count - 1; i >= 0; i--)
            {
                if (made[i] != null) continue;
                made.RemoveAt(i);
                broken++;
                points = broken;
            }
            Sweep(Set.mostThings);
        }

        // The barrels glow, slowly and then faster; a broken one goes off where it stood, and may take the next with it.
        private void Glow()
        {
            block ??= new MaterialPropertyBlock();
            block.SetColor(BaseColor, Color.Lerp(Color.white, Set.bombGlow, 0.5f + 0.5f * Mathf.Sin(Time.time * 5f)));
            for (int i = kegs.Count - 1; i >= 0; i--)
            {
                var k = kegs[i];
                if (k.go != null)
                {
                    k.at = k.go.transform.position + Vector3.up * 0.3f;
                    foreach (var r in k.looks) if (r != null) r.SetPropertyBlock(block);
                    continue;
                }
                kegs.RemoveAt(i);
                if (!Running) continue;
                bangs++;
                Weapons.Blast.Explode(k.at, Set.bombReach, Set.bombDamage, Set.bombPush, null, Set.bombEffects, Set.bombSound, 0.9f, null);
            }
        }

        // Loose bits over the cap go, the oldest first (never what a hand holds, what still stands, or the tools).
        private void Sweep(int most)
        {
            var bits = new List<GameObject>();
            Under(place, bits);
            Under(FreePlay.Holder(), bits);
            foreach (var go in SceneManager.GetActiveScene().GetRootGameObjects())
                if (Mine(go)) bits.Add(go);
            Things = made.Count + bits.Count;
            int over = Things - Mathf.Max(most, made.Count);
            foreach (var go in bits)
            {
                if (over <= 0) break;
                if (go.GetComponentsInChildren<XRBaseInteractable>().Any(g => g.isSelected)) continue;
                Object.Destroy(go);
                over--;
                Things--;
            }
        }

        private void Under(Transform t, List<GameObject> bits)
        {
            if (t == null) return;
            foreach (Transform c in t)
                if (c != place && !Play.WasThere(c.gameObject) && !made.Contains(c.gameObject) && !Tool(c) && c.GetComponentInChildren<Rigidbody>() != null) bits.Add(c.gameObject);
        }

        private bool Tool(Transform t) => Set.tools.Any(x => x != null && t.name.StartsWith(x.name));

        // At the top of the scene: only a copy made in play that lies in the yard and has a body of its own. (Never a root of
        // the scene itself, whatever hangs under it: the managers follow the player about.)
        private bool Mine(GameObject go)
        {
            if (Play.WasThere(go) || !go.name.EndsWith("(Clone)") || !go.activeInHierarchy || go.GetComponentInChildren<Camera>() != null || go.GetComponent<Weapons.LightArrow>() != null) return false;
            var body = go.GetComponentInChildren<Rigidbody>();
            return body != null && (body.position - A.at).sqrMagnitude < 14f * 14f && !Fist.IsFistBall(body) && !Fist.IsFlyingFist(body);
        }

        protected override string Now => $"BROKEN {broken}\nBarrels that glow go BANG.";
        public override string Line => $"BROKEN {broken}\nSTACKS {stacks}";
    }

    /// <summary>
    /// Just Punch: the club's man himself, hanging from a rope as the punching bag. He swings, squashes, says ouch and laughs.
    /// It counts each hand's hits, hits in a row and the fastest hand, and gives game points: for landing and for changing
    /// hands, no more for hitting harder than a normal punch. A drawn face of the player's own is on him if there is one.
    /// </summary>
    public class JustPunchGame : BoxingGame
    {
        private const float Rope = 1.15f, RowGap = 1.4f;
        private Transform hang, man;
        private FaceHead drawn;
        private readonly List<Transform> faces = new();
        private readonly List<FreePop> pops = new();
        private Vector2 tilt, spin;
        private float squash, squashSpeed, faceUntil, lastHit = -9f, nextLaugh, nextSay, fastest;
        private int left, right, row, bestRow, points, lastHand = -1;
        private bool finished;
        private ChoiceBoard side;

        private AdventureSettings.Games Set => AdventureSettings.I.games;
        /// <summary>For tests: what to hit.</summary>
        public HitTarget Bag { get; private set; }
        public bool Drawn => drawn != null;

        protected override string Start()
        {
            Club();
            Put(A.at + Vector3.back * 0.75f, 0f);
            var body = A.prefab.transform.Find("Body");
            if (body == null) return "no Body on " + A.prefab.name;
            hang = new GameObject("Punching Bag").transform;
            hang.SetParent(FreePlay.Holder(), false);
            float eyes = Mathf.Clamp(Head.position.y - A.at.y, 1f, 1.9f);
            hang.position = A.at + new Vector3(0f, eyes + Set.bagHeight * 0.14f + Rope, 0.05f);

            var copy = Object.Instantiate(body.gameObject, hang);
            copy.name = "The Bag";
            man = copy.transform;
            foreach (var r in copy.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(r);
            foreach (var c in copy.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            man.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 180f, 0f));
            // As tall as he is told to be, his top at the rope's end.
            if (!Tall(copy, out float low, out float high)) return "the bag shows nothing";
            man.localScale *= Set.bagHeight / Mathf.Max(0.1f, high - low);
            Tall(copy, out _, out high);
            man.position += Vector3.up * (hang.position.y - Rope - high);

            // Three balls to hit: his head, his belly, his seat.
            var target = new GameObject("Bag Hits");
            target.transform.SetParent(hang, false);
            Ball(target, -Rope - Set.bagHeight * 0.2f, Set.bagHeight * 0.17f);
            Ball(target, -Rope - Set.bagHeight * 0.52f, Set.bagHeight * 0.21f);
            Ball(target, -Rope - Set.bagHeight * 0.8f, Set.bagHeight * 0.21f);
            Bag = HitTarget.Make(target, OnHit);

            var rope = new GameObject("Rope").AddComponent<LineRenderer>();
            rope.transform.SetParent(hang, false);
            rope.useWorldSpace = false;
            rope.positionCount = 2;
            rope.SetPosition(0, Vector3.up * 2.5f);
            rope.SetPosition(1, Vector3.down * (Rope + 0.03f));
            rope.startWidth = rope.endWidth = 0.035f;
            rope.sharedMaterial = Set.rope;

            foreach (var t in copy.GetComponentsInChildren<Transform>(true)) if (t.name.StartsWith("Face_")) faces.Add(t);
            var look = FaceLooks.Choose();
            var head = copy.transform.Find("Head");
            if (look != null && head != null) drawn = FaceHead.Wear(head.gameObject, look);
            Face("Face_Taunt");
            return null;
        }

        private static bool Tall(GameObject go, out float low, out float high)
        {
            low = float.MaxValue;
            high = float.MinValue;
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
            {
                low = Mathf.Min(low, r.bounds.min.y);
                high = Mathf.Max(high, r.bounds.max.y);
            }
            return high > low;
        }

        private static void Ball(GameObject on, float y, float r)
        {
            var ball = on.AddComponent<SphereCollider>();
            ball.center = Vector3.up * y;
            ball.radius = r;
        }

        private void Face(string name)
        {
            if (faces.Count == 0) return;
            var want = faces.Find(f => f.name.StartsWith(name)) ?? faces[0];
            foreach (var f in faces) f.gameObject.SetActive(f == want);
        }

        public override void Tick()
        {
            if (hang == null) return;
            // A swing on its rope, slowly coming to rest; and his belly's squash.
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            spin += (-tilt * 9f - spin * 1.5f) * dt;
            tilt = Vector2.ClampMagnitude(tilt + spin * dt, 0.4f);
            // (He never swings into the player's face.)
            var near = Vector3.ProjectOnPlane(Head.position - hang.position, Vector3.up).normalized;
            var nearer = new Vector2(near.x, -near.z);
            float into = Vector2.Dot(tilt, nearer);
            if (into > 0.12f)
            {
                tilt -= nearer * (into - 0.12f);
                spin -= nearer * Mathf.Max(0f, Vector2.Dot(spin, nearer));
            }
            hang.localRotation = Quaternion.Euler(tilt.y * Mathf.Rad2Deg, 0f, -tilt.x * Mathf.Rad2Deg);
            squashSpeed += (-squash * 260f - squashSpeed * 12f) * dt;
            squash = Mathf.Clamp(squash + squashSpeed * dt, -0.25f, 0.25f);
            if (drawn != null) drawn.Pose(new FaceHead.FacePose { scale = new Vector2(1f + squash, 1f - squash) });
            if (faceUntil > 0f && Time.time > faceUntil)
            {
                faceUntil = 0f;
                Face(row > 6 ? "Face_Dizzy" : "Face_Taunt");
            }
            if (row > 0 && Time.time - lastHit > RowGap)
            {
                row = 0;
                Laugh();
            }
            Board();
        }

        // The last hit is a moment ago: he laughs at the player.
        private void Laugh()
        {
            if (Time.time < nextLaugh || man == null) return;
            nextLaugh = Time.time + 2.5f;
            Face("Face_Taunt");
            Play_(Set.bagLaughs, man.position, 0.9f);
        }

        private static void Play_(AudioClip[] of, Vector3 at, float volume)
        {
            if (of.Length > 0) Bonus.TrialSound.Play(of[Random.Range(0, of.Length)], at, volume);
        }

        private void Board()
        {
            if (finished) return;
            if (side == null && !ChoiceBoard.IsOpen && !Menus.PauseMenu.IsPaused)
                side = ChoiceBoard.Open(A.title, " \n ", new[] { new ChoiceBoard.Choice { id = "done", title = "DONE", small = true } }, _ => Done(), A.at + new Vector3(-1.05f, 1.35f, 0f));
            if (side == null || Time.time < nextSay) return;
            nextSay = Time.time + 0.2f;
            side.Say($"LEFT {left}   RIGHT {right}   IN A ROW {row}\n{Numbers}");
        }

        // Off he goes: the results stand where he hung.
        private bool Done()
        {
            finished = true;
            if (hang != null) hang.gameObject.SetActive(false);
            return true;
        }

        private string Numbers => $"FASTEST HAND {fastest:F1} M/S   GAME SCORE {points}";

        private void OnHit(HitTarget.Hit h)
        {
            if (finished || hang == null) return;
            var way = Vector3.ProjectOnPlane(h.way.sqrMagnitude > 0.01f ? h.way : hang.position - Head.position, Vector3.up);
            if (way.sqrMagnitude < 0.0001f) way = Vector3.forward;
            // (No harder than a good punch: nothing to gain by swinging wild.)
            float good = Mathf.Clamp(h.speed, 1f, 5f);
            var flat = way.normalized * (good * 0.2f);
            spin += new Vector2(flat.x, -flat.z);
            squashSpeed += good * 0.9f;
            int hand = h.fist == null ? -1 : h.fist.IsLeftHand ? 0 : 1;
            if (hand == 0) left++;
            else if (hand == 1) right++;
            if (hand >= 0) fastest = Mathf.Max(fastest, h.speed);
            row = Time.time - lastHit <= RowGap ? row + 1 : 1;
            bestRow = Mathf.Max(bestRow, row);
            points += (h.speed >= 2.5f ? 2 : 1) + (hand >= 0 && lastHand >= 0 && hand != lastHand ? 1 : 0) + (row % 10 == 0 ? 5 : 0);
            lastHand = hand;
            lastHit = Time.time;
            Face(row % 7 == 6 ? "Face_Crazy" : "Face_Hurt");
            faceUntil = Time.time + 0.35f;
            if (Set.bagSound != null) Bonus.TrialSound.Play(Set.bagSound, h.at, 0.7f, Random.Range(0.9f, 1.1f));
            if (Random.value < 0.35f) Play_(Set.ouches, h.at, 0.9f);
            if (row % 10 != 0) return;
            var free = pops.Find(p => p != null && !p.Showing);
            if (free == null && pops.Count < 3) pops.Add(free = FreePop.Make());
            if (free != null) free.Show(h.at + Vector3.up * 0.3f, row + " IN A ROW!", new Color(1f, 0.85f, 0.3f), 1f, Head);
        }

        public override void End()
        {
            if (side != null) side.Close();
            foreach (var p in pops) if (p != null) Object.Destroy(p.gameObject);
            pops.Clear();
        }

        public override bool Over => finished || hang == null;
        public override bool Endless => true;
        public override int Score => points;
        public override string Line => $"LEFT {left}   RIGHT {right}   BEST ROW {bestRow}\n{Numbers}";
    }
}
