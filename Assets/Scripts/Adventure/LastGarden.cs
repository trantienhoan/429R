using System.Collections;
using System.Collections.Generic;
using Game.Combat;
using HutongGames.PlayMaker;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Game.Adventure
{
    /// <summary>
    /// The Last Garden (plan/game/429-Last-Garden-Direction.md, 2026-12-28), on the rooftop while the tree is guarded: two warm
    /// stone bowls stand by opposite gates. An ordinary ball the Knight throws through the warmth melts into a drop
    /// (WaterDrop); the drop thrown at the tree heals it a little and opens more of its crown. Nobody has to: no menu, no
    /// clock, nothing asked for, and the fight, the song, the bugs and the giants are as they were. One ball rolls through
    /// the warmth by itself at the start, to show it. A fallen tree is never woken. (Adventure Flow starts it.)
    /// </summary>
    public class LastGarden : MonoBehaviour
    {
        // The Info FSM guards the tree in this state.
        private const string Guard = "Roof_Start";
        private const string Ball = "Pumpkin_On_Tree";
        private const float WatchSeconds = 5f;
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        private sealed class Bowl
        {
            public Transform at, flame;
            public Vector3 heat;
            public float size;
        }

        private sealed class Thrown
        {
            public XRGrabInteractable grab;
            public Rigidbody body;
            public Vector3 last;
            public float since;
        }

        public static LastGarden Current { get; private set; }

        /// <summary>For tests: what happened so far.</summary>
        public int Melted { get; private set; }
        public int MeltedByCandle { get; private set; }
        public int Caught { get; private set; }
        public int Waterings { get; private set; }
        public int Splashed { get; private set; }
        public int Grown { get; private set; }
        public float Healed { get; private set; }
        public float Most { get; private set; } = -1f;
        public bool Shown { get; private set; }
        public GardenSurprises Surprises => surprises;
        public IReadOnlyList<WaterDrop> Drops => drops;
        public IEnumerable<Vector3> Heats { get { foreach (var b in bowls) yield return b.heat; } }
        /// <summary>A drop would still do the tree good.</summary>
        public bool Useful => Alive && ((surprises != null && surprises.Webbed) || Grown < set.grows || (Most > 0f && health.Value < Most - 0.5f && Healed < Most * set.healsInAll - 0.01f));

        private GardenSettings set;
        private PlayMakerFSM info;
        private Transform roof, tree;
        private FsmFloat health;
        private float ground, warmth, shine, crown;
        private readonly List<Bowl> bowls = new();
        private readonly List<Thrown> thrown = new();
        private readonly List<WaterDrop> drops = new();
        private readonly HashSet<Collider> treeParts = new();
        private readonly List<Transform> opening = new();
        private SkinnedMeshRenderer leaves;
        private int leafPart;
        private Color plain;
        private MaterialPropertyBlock block;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        /// <summary>The rooftop's fight for the tree is on.</summary>
        public static void Begin()
        {
            if (Current != null) Destroy(Current.gameObject);
            Current = null;
            if (GardenSettings.WaterOn) Current = new GameObject("Last Garden").AddComponent<LastGarden>();
        }

        /// <summary>How much its leaves shine on their own now, for whoever paints them next (Tree Echo).</summary>
        public static float Crown => Current != null ? Current.crown : 0f;

        /// <summary>The fight for the tree is on.</summary>
        public bool Guarding => info != null && info.ActiveStateName == Guard;
        public bool Alive => tree != null && health != null && health.Value > 0f;

        private IEnumerator Start()
        {
            set = GardenSettings.I;
            var base_ = Game.Gates.GateExit.Global("Rooftop_Base");
            if (base_ != null)
                foreach (var fsm in base_.GetComponents<PlayMakerFSM>()) if (fsm.FsmName == "Info") info = fsm;
            while (info != null && !Guarding) yield return null;
            // The tree comes a moment after, and its health goes by the seed pieces a frame later (Seed Tree Health).
            Game.Story.SeedTreeHealth found = null;
            while (Guarding && found == null) { found = FindAnyObjectByType<Game.Story.SeedTreeHealth>(); yield return null; }
            if (found == null) { Destroy(gameObject); yield break; }
            for (int i = 0; i < 4; i++) yield return null;
            roof = base_.transform;
            tree = found.transform;
            foreach (var fsm in tree.GetComponents<PlayMakerFSM>()) if (fsm.FsmName == "Health") health = fsm.FsmVariables.FindFsmFloat("health");
            if (!Alive) { Destroy(gameObject); yield break; }
            Most = health.Value;
            ground = roof.position.y;
            foreach (var c in tree.GetComponentsInChildren<Collider>(true)) if (!c.isTrigger) treeParts.Add(c);
            FindLeaves();
            foreach (var at in set.bowlAt) Stand(at);
            HeldThings.LetGo += OnLetGo;
            if (set.showAfter > 0f) StartCoroutine(Show());
            if (GardenSettings.SurprisesOn)
            {
                surprises = gameObject.AddComponent<GardenSurprises>();
                surprises.Begin(this, tree, roof, ground);
            }
            while (Guarding && Alive) yield return null;
            // The song is over, or the tree is gone: what's in the air ends quietly, the bowls go out.
            HeldThings.LetGo -= OnLetGo;
            if (surprises != null) surprises.Over();
            foreach (var d in drops.ToArray()) if (d != null) d.Finish(true);
            thrown.Clear();
            // (The crown keeps its light while Tree Echo bends it; all goes with the rooftop.)
            while (Alive) yield return null;
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            HeldThings.LetGo -= OnLetGo;
            if (Current == this) Current = null;
        }

        // ------------------------------------------------------------------------------------------------ the warm bowls

        private void Stand(Vector3 at)
        {
            var holder = new GameObject("Warm Bowl").transform;
            holder.SetParent(transform, false);
            var place = roof.TransformPoint(at);
            place.y = ground;
            holder.position = place;
            holder.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(roof.position - place, Vector3.up).normalized);
            var bowl = new Bowl { at = holder };
            if (set.bowl != null)
            {
                var look = ModelLook.Make(set.bowl, holder, 1f, true);
                if (look != null)
                {
                    look.Turn = 0f;
                    // As high as asked, whatever its longest side is.
                    float high = High(look.transform);
                    if (high > 0.01f) look.transform.localScale *= set.bowlHeight / high;
                }
            }
            if (set.flame != null)
            {
                var hearth = new GameObject("Flame").transform;
                hearth.SetParent(holder, false);
                hearth.localPosition = Vector3.up * (set.bowlHeight * 0.86f);
                var look = ModelLook.Make(set.flame, hearth, 1f, true);
                if (look != null)
                {
                    look.Turn = 0f;
                    float high = High(look.transform);
                    if (high > 0.01f) look.transform.localScale *= set.flameHeight / high;
                }
                bowl.flame = hearth;
            }
            bowl.heat = place + Vector3.up * (set.bowlHeight * 0.86f + set.flameHeight * 0.35f);
            bowls.Add(bowl);
        }

        private static float High(Transform look)
        {
            float low = float.MaxValue, top = float.MinValue;
            foreach (var r in look.GetComponentsInChildren<Renderer>()) { low = Mathf.Min(low, r.bounds.min.y); top = Mathf.Max(top, r.bounds.max.y); }
            return top > low ? top - low : 0f;
        }

        // A hand let go of something: an ordinary ball of this rooftop is watched for a moment.
        private void OnLetGo(XRGrabInteractable thing)
        {
            if (thing == null || !Guarding || !thing.name.StartsWith(Ball) || !thing.TryGetComponent(out LiveLimit _) || !thing.TryGetComponent(out Rigidbody body)) return;
            thrown.RemoveAll(t => t.grab == thing);
            thrown.Add(new Thrown { grab = thing, body = body, last = body.position, since = Time.time });
        }

        private void FixedUpdate()
        {
            for (int i = thrown.Count - 1; i >= 0; i--)
            {
                var t = thrown[i];
                if (t.grab == null || !t.grab.isActiveAndEnabled || t.grab.isSelected || Time.time - t.since > WatchSeconds) { thrown.RemoveAt(i); continue; }
                // Where it was, and where this step will take it: before it can break on the wall behind.
                var now = t.body.position;
                var next = now + t.body.linearVelocity * Time.fixedDeltaTime;
                foreach (var b in bowls)
                {
                    if (Near(t.last, next, b.heat) > set.heat || !Room || !Useful) continue;
                    thrown.RemoveAt(i);
                    Melt(t.grab.gameObject, b.heat, b.at.position);
                    t.grab = null;
                    break;
                }
                // A lit candle nobody holds does it too (Cup And Candles > Candles Melt Snowballs; off unless switched on).
                if (t.grab != null && Game.Rooms.CupAndCandles.CandlesMelt && Room && Useful && Game.Weapons.Lighter.LitOnTheWay(t.last, next, Game.Rooms.CupAndCandles.I.meltNear) is { } candle)
                {
                    thrown.RemoveAt(i);
                    Melt(t.grab.gameObject, candle.FlamePoint, candle.transform.position);
                    MeltedByCandle++;
                }
                t.last = now;
            }
        }

        private static float Near(Vector3 a, Vector3 b, Vector3 p)
        {
            var way = b - a;
            float t = way.sqrMagnitude > 1e-6f ? Mathf.Clamp01(Vector3.Dot(p - a, way) / way.sqrMagnitude) : 0f;
            return Vector3.Distance(a + way * t, p);
        }

        private bool Room { get { drops.RemoveAll(d => d == null || d.Now == WaterDrop.Step.Gone); return drops.Count < set.most; } }

        private void Melt(GameObject ball, Vector3 heat, Vector3 waitsBy)
        {
            var at = ball.transform.position;
            Melted++;
            warmth = 1f;
            ball.SetActive(false);
            Destroy(ball);
            Steam(heat);
            drops.Add(WaterDrop.Make(this, Vector3.Lerp(at, heat, 0.5f), WaitsAt(waitsBy)));
        }

        private void Steam(Vector3 at)
        {
            if (set.steam != null) EffectPool.Play(set.steam, at + Vector3.up * 0.15f, 0.7f);
            Game.Bonus.TrialSound.Play(set.meltSound, at, 0.6f, 0.85f);
        }

        /// <summary>
        /// Where a drop from this bowl waits: at the Knight's chest (by the height of their eyes now), an arm away on the
        /// bowl's side, never in the fire, in the tree or over the wall.
        /// </summary>
        public Vector3 WaitsAt(Vector3 bowl)
        {
            var eyes = Camera.main != null ? Camera.main.transform.position : tree.position + Vector3.up * 1.6f;
            float high = ground + Mathf.Clamp((eyes.y - ground) * set.waitHigh, 0.6f, 1.35f);
            var to = Vector3.ProjectOnPlane(bowl - eyes, Vector3.up);
            to = to.sqrMagnitude > 0.01f ? to.normalized : Vector3.forward;
            var best = eyes + to * set.waitNear;
            float most = -1f;
            foreach (float turn in new[] { 0f, 35f, -35f, 70f, -70f, 105f, -105f, 140f, -140f, 180f })
            {
                var p = eyes + Quaternion.AngleAxis(turn, Vector3.up) * to * set.waitNear;
                float free = Mathf.Min(Flat(p - bowl) - 1f, Flat(p - tree.position) - 1.1f);
                var inRoof = roof.InverseTransformPoint(p);
                free = Mathf.Min(free, 4.7f - Mathf.Max(Mathf.Abs(inRoof.x), Mathf.Abs(inRoof.z)));
                if (free >= 0f) { best = p; break; }
                if (most < 0f && free > most || most < free) { most = free; best = p; }
            }
            best.y = high;
            return best;
        }

        private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        // One ball rolls through the warmth by itself, and its drop goes to the roots.
        private IEnumerator Show()
        {
            yield return new WaitForSeconds(set.showAfter);
            if (!Guarding || !Alive || bowls.Count == 0) yield break;
            // By the bowl the Knight sees best.
            var eyes = Camera.main != null ? Camera.main.transform : null;
            var bowl = bowls[0];
            foreach (var b in bowls)
                if (eyes != null && Vector3.Angle(eyes.forward, b.heat - eyes.position) < Vector3.Angle(eyes.forward, bowl.heat - eyes.position)) bowl = b;
            var foot = bowl.at.position;
            var side = Vector3.Cross(Vector3.up, (tree.position - foot).normalized);
            if (Flat(foot + side * 2f - roof.position) > Flat(foot - side * 2f - roof.position)) side = -side;
            var ball = new GameObject("Rolling Ball").transform;
            ball.SetParent(transform, false);
            const float size = 0.34f;
            var look = ModelLook.Make(set.fruit, ball, size);
            if (look != null) look.Turn = 0f;
            Vector3 from = foot + side * 2.2f + (tree.position - foot).normalized * 0.75f, to = foot + (tree.position - foot).normalized * 0.42f;
            from.y = to.y = ground + size * 0.5f;
            var axis = Vector3.Cross(Vector3.up, (to - from).normalized);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.5f)
            {
                ball.position = Vector3.Lerp(from, to, 1f - (1f - t) * (1f - t));
                ball.rotation = Quaternion.AngleAxis(Flat(ball.position - from) / (size * 0.5f) * Mathf.Rad2Deg, axis);
                yield return null;
            }
            Destroy(ball.gameObject);
            if (!Alive) yield break;
            warmth = 1f;
            Steam(bowl.heat);
            var roots = tree.position + (foot - tree.position).normalized * 0.7f;
            roots.y = ground + 0.15f;
            showing = WaterDrop.Make(this, to + Vector3.up * 0.3f, roots, true);
        }

        private WaterDrop showing;
        private GardenSurprises surprises;
        private bool onWeb;

        // ------------------------------------------------------------------------------------------------ the tree

        public bool IsTree(Collider c) => treeParts.Contains(c);

        /// <summary>The way from A to B touches the trunk, the roots or the ball in its fork (a little generous).</summary>
        public bool Reaches(Vector3 a, Vector3 b)
        {
            if (!Alive) return false;
            // (A web on one of its branches is as good: the drop frees it.)
            if (surprises != null && surprises.Wets(a, b)) { onWeb = true; return true; }
            Vector3 foot = tree.position, mid = (a + b) * 0.5f;
            float high = mid.y - foot.y;
            if (high < -0.2f || high > 3.2f) return false;
            // The roots spread below, the trunk is slimmer, the fork holds the ball.
            float wide = high < 0.6f ? 0.95f : high < 1.4f ? 0.7f : 0.85f;
            return Near(new Vector3(a.x, 0f, a.z), new Vector3(b.x, 0f, b.z), new Vector3(foot.x, 0f, foot.z)) < wide;
        }

        public void Took(WaterDrop drop) => Caught++;

        /// <summary>It ended without the tree (the one that showed the way ends in the roots).</summary>
        public void Lost(WaterDrop drop)
        {
            if (drop != showing) { Splashed++; return; }
            Shown = true;
            if (!Alive) return;
            shine = 1f;
            set.Splash(drop.transform.position, 0.6f);
            Green(drop.transform.position + Vector3.up * 0.2f, 0.7f, 0.35f);
        }

        /// <summary>A drop reached the tree.</summary>
        public void Watered(WaterDrop drop, Vector3 at)
        {
            if (!Alive) return;
            Waterings++;
            shine = 1f;
            float gives = Mathf.Min(set.heals * Most, set.healsInAll * Most - Healed, Most - health.Value);
            if (gives > 0.01f)
            {
                health.Value += gives;
                Healed += gives;
            }
            set.Splash(at, 0.8f);
            if (onWeb) surprises.Wet();
            onWeb = false;
            Green(tree.position + Vector3.up * 0.35f, 1.1f, 0.6f);
            if (Grown < set.grows) Open();
        }

        private void Green(Vector3 at, float size, float volume)
        {
            var protect = ProtectSettings.I;
            if (protect != null && protect.greenPuff != null) EffectPool.Play(protect.greenPuff, at, size);
            Game.Bonus.TrialSound.Play(set.waterSound, at, volume, 0.95f + 0.08f * Grown, 0f, 5f);
        }

        // One more part of the crown: more leaves (as more seed pieces give), a few small fruits, and a steadier light. Only looks.
        private void Open()
        {
            Grown++;
            if (tree.TryGetComponent(out Game.VFX.LeafBurst burst)) burst.Burst(14);
            if (tree.TryGetComponent(out Game.Story.SeedTreeLeaves crownLeaves))
                crownLeaves.ShowForPieces((firstPieces < 0 ? firstPieces = crownLeaves.Pieces > 0 ? crownLeaves.Pieces : 5 : firstPieces) + Grown);
            // Where the tree's own fruits hang (in its model, under the trunk's root).
            if (slots == null)
                foreach (var t in tree.GetComponentsInChildren<Transform>(true)) if (t.name == "Pumpkin_Spawn") slots = t;
            if (slots == null || slots.childCount == 0) return;
            for (int i = 0; i < set.fruitsEach; i++)
            {
                // Beside the tree's own fruit, a third of the crown further each time.
                var slot = slots.GetChild(((Grown - 1) * 5 + i * 2 + 1) % slots.childCount);
                var fruit = new GameObject("Small Fruit").transform;
                fruit.SetParent(slot, false);
                var outward = Vector3.ProjectOnPlane(slot.position - tree.position, Vector3.up).normalized;
                fruit.position = slot.position + outward * 0.2f + Vector3.down * 0.12f + Vector3.Cross(Vector3.up, outward) * (i % 2 == 0 ? 0.36f : -0.36f);
                var look = ModelLook.Make(set.fruit, fruit, 0.24f + 0.03f * i);
                if (look != null) look.Turn = 0f;
                fruit.localScale = Vector3.zero;
                opening.Add(fruit);
            }
            openedAt = Time.time;
        }

        private Transform slots;
        private int firstPieces = -1;
        private float openedAt = -10f;

        private void FindLeaves()
        {
            foreach (var r in tree.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                int part = r.sharedMesh != null ? Game.Story.SeedTreeLeaves.LeafSubmesh(r) : -1;
                if (part < 0) continue;
                var mat = r.sharedMaterials[part];
                if (mat == null || !mat.HasProperty(EmissionColor)) continue;
                leaves = r;
                leafPart = part;
                plain = mat.IsKeywordEnabled("_EMISSION") ? mat.GetColor(EmissionColor) : Color.black;
                block = new MaterialPropertyBlock();
                return;
            }
        }

        private void LateUpdate()
        {
            if (set == null || tree == null) return;
            float dt = Time.deltaTime;
            // The flames: warm while a drop would help, low when there's nothing left to do or the fight is over.
            warmth = Mathf.MoveTowards(warmth, 0f, dt * 1.6f);
            float want = Guarding && Useful ? 1f : Guarding ? 0.4f : 0f;
            for (int i = 0; i < bowls.Count; i++)
            {
                var b = bowls[i];
                if (b.flame == null) continue;
                b.size = Mathf.MoveTowards(b.size, want, dt * 1.2f);
                float lick = 1f + 0.07f * Mathf.Sin(Time.time * 9f + i * 2f) + 0.05f * Mathf.Sin(Time.time * 14.3f + i);
                b.flame.localScale = new Vector3(1f + 0.25f * warmth, lick + 0.45f * warmth, 1f + 0.25f * warmth) * b.size;
            }
            // The small fruits swell open.
            float age = Time.time - openedAt;
            for (int i = opening.Count - 1; i >= 0; i--)
            {
                if (opening[i] == null) { opening.RemoveAt(i); continue; }
                float t = Mathf.Clamp01(age / 0.5f);
                opening[i].localScale = Vector3.one * (t < 0.7f ? Mathf.SmoothStep(0f, 1.15f, t / 0.7f) : Mathf.Lerp(1.15f, 1f, (t - 0.7f) / 0.3f));
                if (t >= 1f) opening.RemoveAt(i);
            }
            // The crown's own light: a pulse as it drinks, and a little more for good with each part that opened.
            shine = Mathf.MoveTowards(shine, 0f, dt * 0.8f);
            crown = Mathf.MoveTowards(crown, Alive ? Grown * 0.07f : 0f, dt * 0.2f);
            if (leaves == null || !Guarding || (crown <= 0f && shine <= 0f && !painted)) return;
            painted = crown > 0f || shine > 0f;
            block.SetColor(EmissionColor, plain + set.green * (crown + 0.5f * shine));
            leaves.SetPropertyBlock(block, leafPart);
        }

        private bool painted;
    }
}
