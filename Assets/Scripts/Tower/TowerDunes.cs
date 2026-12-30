using Game.Adventure;
using UnityEngine;
using What = Game.Tower.TowerSim.What;

namespace Game.Tower
{
    /// <summary>
    /// The six dunes round the Last Tower, two to each side, and the signs that say which one is next (Tower Sim decides it; no
    /// clock of its own). A dune rests as one soft heap; it stirs, cracks and drops crumbs; its lip lifts a little with eyes under
    /// it; it opens with a push of white powder; it stays open while they come; it settles. The cap is one sheet of snow, joined to
    /// the ground at both sides (Tower Drifts, the shader's Lid). From a new side also a gold arrow at the edge of the view the
    /// short way round, and a light that runs along the deck's rim to it. Nothing here turns the player, and nothing here can be hit.
    /// </summary>
    public class TowerDunes : MonoBehaviour
    {
        private class Dune
        {
            public Transform root;
            public MeshRenderer cap, crack, branches;
            public readonly MeshRenderer[] eyes = new MeshRenderer[2];
            public float from, seconds, openAt, shutAt, lid, goes, crunchAt, crumbAt, fallAt, fallFrom;
            public int crumbs;
            public bool shakes, open, up;
        }

        // A bit of snow that rolls or flies: no physics, the ground is flat.
        private class Crumb
        {
            public Transform at;
            public Vector3 speed;
            public float size, until;
        }

        private const float Slit = 17f, Wide = 44f, Settle = 0.35f, Stir = 0.3f;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), LidId = Shader.PropertyToID("_Lid");
        private static readonly Color Gold = new(1f, 0.78f, 0.16f);

        private readonly Dune[] dunes = new Dune[TowerSim.Supports * 2];
        private readonly Crumb[] crumbs = new Crumb[14];
        private readonly MeshRenderer[] run = new MeshRenderer[3];
        private TowerSettings set;
        private WinterField field;
        private TowerPlace tower;
        private Transform head;
        private MeshRenderer arrow;
        private MaterialPropertyBlock block;
        private Vector3 to;
        private float signFrom = -99f, signUntil = -99f, seenFor, shown, runShown, lookWas;
        private bool turn;

        /// <summary>For the checks: how clearly the arrow shows (0-1), and which way it points (+1: to the right).</summary>
        public float ArrowShown => shown;
        public int ArrowWay { get; private set; }
        /// <summary>For the checks: how far a dune's cap is up, in degrees.</summary>
        public float Lid(int dune) => dunes[dune].lid;
        /// <summary>For the checks: nothing of its warning shows any more (closed, no eyes, no cracks).</summary>
        public bool Rests(int dune)
        {
            var d = dunes[dune];
            return !d.up && d.lid == 0f && !d.eyes[0].enabled && !d.eyes[1].enabled && !d.crack.enabled && !d.branches.enabled;
        }

        public static TowerDunes Make(Transform place, WinterField field, TowerPlace tower, Transform head, TowerSettings set)
        {
            var go = new GameObject("Dunes");
            go.transform.SetParent(place, false);
            var d = go.AddComponent<TowerDunes>();
            d.set = set;
            d.field = field;
            d.tower = tower;
            d.head = head;
            d.block = new MaterialPropertyBlock();
            // (On dark ground they're earth and moss, else snow.)
            bool dark = tower.Dark;
            for (int i = 0; i < d.dunes.Length; i++) d.dunes[i] = d.Build(i, dark);
            for (int i = 0; i < d.crumbs.Length; i++)
            {
                var c = d.crumbs[i] = new Crumb { at = TowerShapes.Show("Crumb", go.transform, TowerDrifts.Crumb(dark), set.finish, false).transform };
                c.at.gameObject.SetActive(false);
            }
            for (int i = 0; i < d.run.Length; i++)
            {
                d.run[i] = TowerShapes.Show("Rim Light", go.transform, TowerShapes.Arc(set.rules.deckWide * 0.5f + 0.02f, 0.1f, 20f), set.flat, false);
                d.run[i].enabled = false;
            }
            d.arrow = TowerShapes.Show("Turn Arrow", go.transform, TowerShapes.Chevron, set.flat, false);
            d.arrow.enabled = false;
            return d;
        }

        private Dune Build(int i, bool dark)
        {
            var at = set.rules.MouthAt(i);
            var d = new Dune { root = new GameObject("Dune " + i).transform };
            d.root.SetParent(transform, false);
            d.root.localPosition = at;
            d.root.localRotation = Quaternion.LookRotation(at);
            // (Not all six alike.)
            d.root.localScale = new Vector3(1f + 0.09f * Mathf.Sin(i * 2.3f), 1f, 1f);
            TowerShapes.Show("Bed", d.root, TowerDrifts.Bed(dark), set.finish);
            MeshRenderer OnCap(string name, Mesh mesh, bool shadows)
            {
                var r = TowerShapes.Show(name, d.root, mesh, set.finish, shadows);
                r.transform.localPosition = TowerDrifts.Hinge;
                return r;
            }
            d.cap = OnCap("Cap", TowerDrifts.Cap(dark), true);
            d.crack = OnCap("First Crack", TowerDrifts.Cracks(dark, true), false);
            d.branches = OnCap("Cracks", TowerDrifts.Cracks(dark, false), false);
            d.crack.enabled = d.branches.enabled = false;
            for (int k = 0; k < 2; k++)
            {
                var e = d.eyes[k] = TowerShapes.Show("Eyes", d.root, TowerDrifts.Eyes, set.finish, false);
                e.transform.localPosition = k == 0 ? new Vector3(-0.38f, 0.27f, -0.56f) : new Vector3(0.52f, 0.24f, -0.48f);
                e.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);
                e.enabled = false;
            }
            return d;
        }

        private void Lift(Renderer r, Vector4 lid)
        {
            block.Clear();
            block.SetVector(LidId, lid);
            r.SetPropertyBlock(block);
        }

        private void Paint(Renderer r, Color c)
        {
            block.Clear();
            block.SetColor(BaseColor, c);
            r.SetPropertyBlock(block);
        }

        // ------------------------------------------------------------------------------------------------ what the rules say

        public void React(in TowerSim.Event e)
        {
            switch (e.what)
            {
                case What.Turn:
                    // (Till a dune says it's the one: that side's support.)
                    Sign(set.rules.PadAt(e.index), e.value, true);
                    break;
                case What.Shake:
                    var d = dunes[e.index];
                    d.shakes = true;
                    d.open = false;
                    d.from = Time.time;
                    d.seconds = e.value;
                    d.crunchAt = Time.time;
                    d.crumbs = 0;
                    d.fallAt = -1f;
                    d.up = true;
                    bool two = false;
                    for (int i = 0; i < dunes.Length; i++) two |= i != e.index && dunes[i].shakes;
                    if (e.id == 1) Sign(two ? set.rules.PadAt(e.index / 2) : e.at, e.value, true);
                    else Sign(two ? set.rules.PadAt(e.index / 2) : e.at, e.value, false);
                    // Somebody in there can't keep quiet.
                    if (e.id == 1) field.Sound(WinterField.One(field.Set.laughs), d.root.position + Vector3.up * 0.6f, 0.9f, 1.25f, e.value * 0.3f);
                    break;
                case What.Open:
                    Burst(dunes[e.index]);
                    break;
                case What.Shut:
                    dunes[e.index].shakes = false;
                    // (Open a moment more: the last of them is still under it.)
                    dunes[e.index].shutAt = Time.time + (dunes[e.index].open ? 1.1f : 0f);
                    dunes[e.index].open &= dunes[e.index].shutAt > Time.time;
                    break;
                case What.Fell:
                case What.Over:
                    signUntil = -99f;
                    break;
            }
        }

        // Out they push: the powder goes to both sides, low, and leaves the first one's face free.
        private void Burst(Dune d)
        {
            d.shakes = false;
            d.open = true;
            d.openAt = Time.time;
            d.shutAt = float.MaxValue;
            d.fallAt = -1f;
            Vector3 front = -d.root.forward, side = d.root.right, lip = d.root.position + front * 0.95f;
            foreach (float s in new[] { -1f, 1f })
            {
                tower.Powder.Blow(lip + side * (0.7f * s) + Vector3.up * 0.3f, side * (2.6f * s) + front * 0.7f + Vector3.up * 0.7f, 0.9f, 9, 0.42f, 0.75f);
                for (int i = 0; i < 2; i++) Throw(lip + side * (0.55f * s) + Vector3.up * 0.5f, side * (Random.Range(1.2f, 2.4f) * s) + front * Random.Range(0.4f, 1.3f) + Vector3.up * Random.Range(1.6f, 2.6f), Random.Range(0.13f, 0.24f));
            }
            var of = field.Set.Of(Stuff);
            if (of != null) field.Sound(WinterField.One(of.sounds), lip + Vector3.up * 0.4f, of.volume, Random.Range(0.94f, 1.08f));
        }

        private void Throw(Vector3 at, Vector3 speed, float size)
        {
            Crumb best = null;
            foreach (var c in crumbs)
                if (best == null || !c.at.gameObject.activeSelf && best.at.gameObject.activeSelf || c.until < best.until && c.at.gameObject.activeSelf == best.at.gameObject.activeSelf) best = c;
            best.at.SetPositionAndRotation(at, Random.rotationUniform);
            best.speed = speed;
            best.size = size;
            best.until = Time.time + 1.9f;
            best.at.localScale = Vector3.one * size;
            best.at.gameObject.SetActive(true);
        }

        // They hop, roll out and are gone.
        private void Crumbs(float dt)
        {
            float floor = transform.position.y;
            foreach (var c in crumbs)
            {
                if (!c.at.gameObject.activeSelf) continue;
                float left = c.until - Time.time;
                if (left <= 0f)
                {
                    c.at.gameObject.SetActive(false);
                    continue;
                }
                c.speed += Vector3.down * (9.8f * dt);
                var p = c.at.position + c.speed * dt;
                float low = floor + c.size * 0.45f;
                if (p.y < low)
                {
                    p.y = low;
                    c.speed = new Vector3(c.speed.x * 0.8f, c.speed.y < -0.8f ? -c.speed.y * 0.3f : 0f, c.speed.z * 0.8f);
                }
                c.at.position = p;
                var flat = new Vector3(c.speed.x, 0f, c.speed.z);
                c.at.Rotate(Vector3.Cross(Vector3.up, flat) * (dt * Mathf.Rad2Deg / (c.size * 0.5f)), Space.World);
                c.at.localScale = Vector3.one * (c.size * Mathf.Clamp01(left * 3f));
            }
        }

        private WinterRangeSettings.Stuff Stuff => field.Dress.blockStuff;

        private void Sign(Vector3 at, float seconds, bool newSide)
        {
            // (A dune of the side that was just said: the same sign, at the dune now.)
            bool same = turn && newSide && Time.time < signFrom + 0.2f;
            to = at;
            turn = newSide;
            signUntil = Time.time + seconds + (newSide ? 2.5f : 0f);
            if (same) return;
            signFrom = Time.time;
            seenFor = 0f;
            lookWas = Yaw(head.forward);
        }

        // ------------------------------------------------------------------------------------------------ every frame

        private static float Yaw(Vector3 way) => Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            foreach (var d in dunes) if (d.up) Move(d, dt);
            Crumbs(dt);
            Signs(dt);
        }

        private void Move(Dune d, float dt)
        {
            float shake = 0f, step = Mathf.Min(dt, 0.03f);
            Vector3 front = -d.root.forward, side = d.root.right;
            if (d.shakes)
            {
                // First it only stirs: a short crack, a few crumbs. Then the lip strains upwards, and somebody looks out.
                float t = Mathf.Clamp01((Time.time - d.from) / d.seconds);
                float want = Slit * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Stir, 0.75f, t)) * (1f + 0.06f * Mathf.Sin(Time.time * 5.5f));
                shake = Mathf.Lerp(0.35f, 1f, t);
                Spring(d, want, 60f, 14f, step);
                if (!d.crack.enabled) d.crack.enabled = t > 0.06f;
                if (!d.branches.enabled) d.branches.enabled = t > Stir;
                if (Time.time >= d.crunchAt)
                {
                    d.crunchAt = Time.time + 0.95f;
                    var of = field.Set.Of(Stuff);
                    if (of != null) field.Sound(WinterField.One(of.sounds), d.root.position + Vector3.up * 0.4f, 0.5f + 0.3f * t, 0.8f + 0.15f * t);
                    tower.Powder.Blow(d.root.position + front * 0.95f + Vector3.up * 0.12f, front * 0.5f, 0.5f, 3, 0.2f + 0.1f * t);
                }
                if (d.crumbs < 3 && t > 0.05f + 0.1f * d.crumbs)
                {
                    float s = d.crumbs == 1 ? -0.5f : d.crumbs == 0 ? 0.28f : 0.62f;
                    Throw(d.root.position + side * s + front * (0.9f - 0.2f * s * s) + Vector3.up * 0.5f, front * Random.Range(1f, 1.5f) + side * (s * 0.7f), Random.Range(0.11f, 0.18f));
                    d.crumbs++;
                }
            }
            else if (d.open && Time.time < d.shutAt) Spring(d, Wide, 130f, 13f, step);
            else
            {
                // It settles: down, and once up again a little.
                if (d.fallAt < 0f)
                {
                    d.fallAt = Time.time;
                    d.fallFrom = d.lid;
                }
                float t = Mathf.Clamp01((Time.time - d.fallAt) / Settle);
                d.goes = 0f;
                d.lid = t < 0.68f ? d.fallFrom * (1f - t / 0.68f * (t / 0.68f)) : d.fallFrom * 0.09f * Mathf.Sin((t - 0.68f) / 0.32f * Mathf.PI);
                if (t >= 1f)
                {
                    if (d.fallFrom > 5f) tower.Powder.Blow(d.root.position + front * 0.95f + Vector3.up * 0.1f, front * 0.6f, 1.1f, 7, 0.26f);
                    d.up = d.open = d.crack.enabled = d.branches.enabled = false;
                    d.lid = 0f;
                }
            }
            // (Only its middle moves: at both sides it's part of the ground.)
            var lid = new Vector4(d.lid + Mathf.Sin(Time.time * 41f) * 0.55f * shake, Mathf.Sin(Time.time * 33f) * 0.016f * shake, 0f, 0f);
            Lift(d.cap, lid);
            if (d.crack.enabled) Lift(d.crack, lid);
            if (d.branches.enabled) Lift(d.branches, lid);
            // The eyes: there as soon as there's a slit, a blink now and then, gone when the first of them is out.
            float peek = d.shakes ? Mathf.InverseLerp(9f, 14f, d.lid) : 0f;
            for (int k = 0; k < 2; k++)
            {
                bool on = peek > 0.05f;
                if (d.eyes[k].enabled != on) d.eyes[k].enabled = on;
                if (!on) continue;
                float blink = Mathf.Repeat(Time.time + k * 0.7f, 1.6f) < 0.1f ? 0.15f : 1f, size = k == 0 ? 1.1f : 0.8f;
                d.eyes[k].transform.localScale = new Vector3(size, size * peek * blink, size);
            }
        }

        // On a soft spring.
        private static void Spring(Dune d, float want, float pull, float slows, float dt)
        {
            d.goes += ((want - d.lid) * pull - d.goes * slows) * dt;
            d.lid = Mathf.Max(0f, d.lid + d.goes * dt);
            if (d.lid <= 0f && d.goes < 0f) d.goes = 0f;
        }

        private void Signs(float dt)
        {
            bool on = Time.time < signUntil;
            var place = transform.position;
            float look = Yaw(head.forward), there = Yaw(place + to - new Vector3(head.position.x, 0f, head.position.z));
            float off = Mathf.DeltaAngle(look, there);
            if (on && Mathf.Abs(off) < 34f) seenFor += dt;
            bool seen = seenFor > 0.25f;

            // The arrow, at the edge of the view: the way to turn. Gone once it's in view, and it doesn't come back for this one.
            shown = Mathf.MoveTowards(shown, on && turn && !seen && Mathf.Abs(off) >= 34f ? 1f : 0f, dt * 4f);
            arrow.enabled = shown > 0.01f;
            if (arrow.enabled)
            {
                if (on && !seen) ArrowWay = off > 0f ? 1 : -1;
                float nudge = 0.02f * Mathf.Abs(Mathf.Sin(Time.time * 4.5f));
                var at = head.position + Quaternion.Euler(0f, look + ArrowWay * 25f, 0f) * new Vector3(ArrowWay * nudge, -0.1f, 1f);
                arrow.transform.position = at;
                arrow.transform.rotation = Quaternion.LookRotation(at - head.position) * Quaternion.Euler(0f, 0f, ArrowWay > 0 ? 0f : 180f);
                arrow.transform.localScale = Vector3.one * 0.13f;
                Paint(arrow, new Color(Gold.r * 1.25f, Gold.g * 1.25f, Gold.b, shown));
            }

            // The light on the rim: from where they look the short way to it, again and again; there it stays and beats.
            runShown = Mathf.MoveTowards(runShown, on && !tower.Down && !tower.Falling ? 1f : 0f, dt * 5f);
            float mid = Yaw(to), way = Mathf.DeltaAngle(lookWas, mid), t = Mathf.Repeat(Time.time - signFrom, 1.5f) / 1.1f;
            for (int i = 0; i < run.Length; i++)
            {
                run[i].enabled = runShown > 0.01f;
                if (!run[i].enabled) continue;
                bool runs = turn && !seen;
                float k = runs ? Mathf.SmoothStep(0f, 1f, t - i * 0.07f) : 1f;
                float a = runs ? lookWas + way * k : mid + (i - 1) * 20f, alpha = runs ? 1f - i * 0.32f : (i == 1 ? 0.95f : 0.45f) * (0.7f + 0.3f * Mathf.Sin(Time.time * 11f));
                run[i].transform.localPosition = Vector3.up * (set.rules.High + 0.012f + i * 0.001f);
                run[i].transform.localRotation = Quaternion.Euler(0f, a, 0f);
                Paint(run[i], new Color(Gold.r * 1.4f, Gold.g * 1.4f, Gold.b * 1.2f, alpha * runShown));
            }
        }
    }
}
