using System;
using System.Collections.Generic;
using Game.Adventure;
using UnityEngine;
using UnityEngine.Rendering;
using What = Game.Tower.TowerSim.What;
using Doing = Game.Tower.TowerSim.Doing;

namespace Game.Tower
{
    /// <summary>
    /// Draws the whole crowd: one mesh, one material and one call for each shape, whatever their number, and every slime's place,
    /// squash, colour and face from the rules' plain data (Tower Sim). It also shows what happens to them: the marks on the ground
    /// before a big attack, the bombs, the presents, the fire, the blasts, the pops. It decides nothing: with this switched
    /// off the same slimes would be hit and would hit.
    /// </summary>
    public class TowerCrowd : MonoBehaviour
    {
        // One mesh drawn many times.
        private class Batch
        {
            public Mesh mesh;
            public Material look;
            public Matrix4x4[] at;
            public Vector4[] paint, more;
            public MaterialPropertyBlock block;
            public int count;
            public bool shadows, plain;

            public Batch(Mesh mesh, Material look, int most, bool shadows, bool plain = false)
            {
                this.mesh = mesh;
                this.look = look;
                this.shadows = shadows;
                this.plain = plain;
                at = new Matrix4x4[most];
                paint = new Vector4[most];
                more = new Vector4[most];
                block = new MaterialPropertyBlock();
            }

            public void Add(in Matrix4x4 m, Color colour, float face, Vector4 mark)
            {
                if (count >= at.Length || mesh == null) return;
                at[count] = m;
                var c = colour.linear; // (An array of colours goes to the shader as it is.)
                paint[count] = new Vector4(c.r, c.g, c.b, face);
                more[count++] = mark;
            }

            public void Draw(Bounds where, int layer)
            {
                if (count == 0 || mesh == null || look == null) return;
                if (!plain)
                {
                    block.SetVectorArray(PaintId, paint);
                    block.SetVectorArray(LookId, more);
                }
                var p = new RenderParams(look) { worldBounds = where, matProps = block, layer = layer, receiveShadows = !plain, shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off };
                Graphics.RenderMeshInstanced(p, mesh, 0, at, count);
                count = 0;
            }
        }

        private static readonly int PaintId = Shader.PropertyToID("_Paint"), LookId = Shader.PropertyToID("_Look"), BaseColor = Shader.PropertyToID("_BaseColor");
        // The drawn faces (Slime Feeling).
        private const float Calm = 0f, Attack = 1f, Alert = 2f, HurtFace = 3f, Laugh = 4f, Dizzy = 5f, Blink = 7f;

        // What each slot shows of its own: the jelly's wobble, the white of a hit.
        private struct Show
        {
            public int id;
            public float squash, speed, flash, lift, born, phase, wings;
            /// <summary>Squeezed flat under the dune's lip, till its first hop.</summary>
            public bool pressed;
        }

        private class Mark
        {
            public Transform at;
            public MeshRenderer look;
            public float from, until, size;
            public bool grows;
            public Color colour;
        }

        private class Box
        {
            public Transform at;
            public int id;
            public bool flies;
            public Vector3 speed, spin;
        }

        private TowerSettings set;
        private TowerSim sim;
        private WinterField field;
        private Transform place;
        private Show[] shows;
        private Batch body, ram, flyer, left, right, flames;
        private Batch[] all;
        private List<Mark>[] moving;
        private readonly List<Mark> rings = new(), strips = new(), blasts = new(), patches = new();
        private readonly List<Transform> bombs = new();
        private readonly List<Box> boxes = new();
        private readonly List<MeshRenderer> waves = new();
        private TowerPlace tower;
        private float dustAt;
        private readonly float[] breathFrom = new float[3];
        private readonly TowerSim.Breath[] breathWas = new TowerSim.Breath[3];
        private readonly float[] patchFrom = new float[6], patchUntil = new float[6];
        private readonly Vector4[] patchAt = new Vector4[6];
        private MaterialPropertyBlock block;
        private Bounds bounds;
        private int popsNow, popFrame, hopFrame;
        private float hopAt, laughAt;

        /// <summary>For the checks: draw calls of the crowd in the last frame, bodies in them.</summary>
        public int Calls { get; private set; }
        public int Bodies { get; private set; }

        public static TowerCrowd Make(Transform place, WinterField field, TowerSim sim, TowerSettings set, TowerPlace tower)
        {
            var go = new GameObject("Tower Crowd");
            go.transform.SetParent(place, false);
            var c = go.AddComponent<TowerCrowd>();
            c.set = set;
            c.sim = sim;
            c.field = field;
            c.place = place;
            c.tower = tower;
            c.block = new MaterialPropertyBlock();
            c.shows = new Show[sim.Most];
            bool shadows = Application.isMobilePlatform ? set.shadowsQuest : set.shadowsPc;
            // (A stack is up to six of them in one.)
            c.body = new Batch(set.hopper, set.slimes, sim.Most * 3, shadows);
            c.ram = new Batch(set.ram != null ? set.ram : set.hopper, set.slimes, sim.Most, shadows);
            c.flyer = new Batch(set.flyer, set.slimes, sim.Most, shadows);
            c.left = new Batch(set.wingLeft, set.slimes, sim.Most, false);
            c.right = new Batch(set.wingRight, set.slimes, sim.Most, false);
            c.flames = new Batch(TowerShapes.Flame, set.fire, 160, false, true);
            c.all = new[] { c.body, c.ram, c.flyer, c.left, c.right, c.flames };
            c.moving = new[] { c.rings, c.strips, c.blasts };
            c.bounds = new Bounds(place.position + new Vector3(0f, 2f, set.rules.Around ? 0f : 7f), new Vector3(34f, 14f, 34f));
            for (int i = 0; i < 4; i++) c.strips.Add(c.Flat("Ram's Way", TowerShapes.Strip));
            for (int i = 0; i < 6; i++) c.rings.Add(c.Flat("Landing Ring", TowerShapes.Ring(0.16f)));
            for (int i = 0; i < 6; i++) c.blasts.Add(c.Flat("Blast Ring", TowerShapes.Ring(0.3f)));
            for (int i = 0; i < 6; i++) c.patches.Add(c.Flat("Burning Ground", TowerShapes.Ring(1f)));
            var ball = field.Dress.ball;
            for (int i = 0; i < sim.Bombs.Length; i++)
            {
                var b = new GameObject("Snow Bomb").transform;
                b.SetParent(go.transform, false);
                var look = ball != null ? ModelLook.Make(ball, b, set.rules.bombBall * 2.2f) : null;
                if (look != null) look.Turn = 120f;
                b.gameObject.SetActive(false);
                c.bombs.Add(b);
            }
            for (int i = 0; i < 8; i++) c.boxes.Add(c.Present(i));
            for (int i = 0; i < 2 && set.rules.Around; i++)
            {
                var w = TowerShapes.Show("King's Wave", go.transform, TowerDrifts.Ridge(tower.Dark), set.finish);
                w.enabled = false;
                c.waves.Add(w);
            }
            return c;
        }

        private Mark Flat(string name, Mesh mesh)
        {
            var r = TowerShapes.Show(name, transform, mesh, set.flat, false);
            r.enabled = false;
            return new Mark { at = r.transform, look = r };
        }

        private Box Present(int i)
        {
            var b = new Box { at = new GameObject("Present").transform };
            b.at.SetParent(transform, false);
            var of = field.Dress.boxes;
            if (of.Length > 0)
            {
                var look = ModelLook.Make(of[i % of.Length], b.at, 0.76f * set.rules.gift.size);
                if (look != null) look.enabled = false;
            }
            b.at.gameObject.SetActive(false);
            return b;
        }

        // ------------------------------------------------------------------------------------------------ what happened

        /// <summary>One thing the rules say happened.</summary>
        public void React(in TowerSim.Event e)
        {
            var at = place.TransformPoint(e.at);
            var games = field.Set;
            switch (e.what)
            {
                case What.Came:
                    Fresh(e.index, e.id);
                    shows[e.index].pressed = set.rules.Around && e.kind != TowerKind.Flyer;
                    break;
                case What.Hurt:
                    Kick(e.index, 3.2f, 1f);
                    field.Sound(WinterField.One(games.hopSounds), at, 0.55f, 1.25f);
                    break;
                case What.Stopped:
                    Kick(e.index, 5f, 1f);
                    field.Sound(WinterField.One(games.knockSounds), at, 0.6f, 1.1f);
                    break;
                case What.ShellOff:
                    BoxOff(e.id, at);
                    break;
                case What.Died:
                    Pop(at, e.kind);
                    break;
                case What.Left:
                    field.Puff(at, 0.8f);
                    break;
                case What.Tell:
                    TellMark(e);
                    break;
                case What.Contact:
                    Kick(e.index, 4f, 0f);
                    break;
                case What.Huddle:
                    if (Time.time > laughAt) field.Sound(WinterField.One(games.laughs), at, 0.7f, 1.2f);
                    laughAt = Time.time + 1.5f;
                    break;
                case What.Merged:
                    Fresh(e.index, e.id);
                    Kick(e.index, 7f, 0.6f);
                    field.Puff(at, 2.2f);
                    field.Sound(WinterField.One(games.popSounds), at, 0.8f, 0.7f);
                    break;
                case What.BombShot:
                case What.BombBlocked:
                case What.BombLanded:
                    field.Puff(at, 1.1f);
                    field.Sound(WinterField.One(games.knockSounds), at, 0.7f, e.what == What.BombLanded ? 0.8f : 1.3f);
                    break;
                case What.Blast:
                    Blow(at, e.value, new Color(3f, 2.1f, 0.8f), 0.22f);
                    if (popsNow < 4) field.Puff(at, 0.9f + e.value * 0.9f);
                    break;
                case What.Breath:
                    Breathe(e, at);
                    break;
                case What.Patch:
                    patchFrom[e.index] = Time.time;
                    break;
            }
        }

        private void Fresh(int i, int id)
        {
            shows[i] = new Show { id = id, born = Time.time, phase = Mathf.Repeat(id * 0.618f, 1f) };
        }

        private void Kick(int i, float speed, float flash)
        {
            if (i < 0 || i >= shows.Length) return;
            shows[i].speed += speed;
            shows[i].flash = Mathf.Max(shows[i].flash, flash);
        }

        // Many at once: the first few with everything, the others are gone with a pop you can't tell apart.
        private void Pop(Vector3 at, TowerKind kind)
        {
            if (popFrame != Time.frameCount)
            {
                popFrame = Time.frameCount;
                popsNow = 0;
            }
            if (++popsNow > 4) return;
            float size = set.rules.Of(kind).size * (kind == TowerKind.Flyer ? 0.4f : 1f);
            var games = field.Set;
            if (games.popEffect != null) Game.EffectPool.Play(games.popEffect, at, games.popEffectSize * size);
            field.Sound(WinterField.One(games.popSounds), at, 0.8f, Mathf.Lerp(1.15f, 0.75f, Mathf.InverseLerp(0.85f, 2f, size)));
        }

        // Where a big attack will land, on the ground, before it does.
        private void TellMark(in TowerSim.Event e)
        {
            var s = sim.Slimes[e.index];
            bool ranLine = e.kind == TowerKind.Ram, big = sim.Rules.Of(e.kind).heavy;
            if (e.kind == TowerKind.Flyer || !big && !sim.OnFoot) return;
            var use = ranLine ? strips : rings;
            var m = Free(use);
            m.from = Time.time;
            m.until = Time.time + e.value + sim.LeapOf(s);
            m.colour = big ? new Color(1.6f, 0.22f, 0.12f) : new Color(1.6f, 0.75f, 0.12f);
            m.grows = false;
            var to = ranLine || !sim.OnFoot ? Aim(s) : s.to;
            if (ranLine)
            {
                var way = TowerSim.Flat(to - s.pos);
                m.at.localPosition = new Vector3(s.pos.x, 0.03f, s.pos.z) + way.normalized * 0.4f;
                m.at.localRotation = Quaternion.LookRotation(way.sqrMagnitude > 0.01f ? way : Vector3.forward);
                m.at.localScale = new Vector3(0.34f, 1f, Mathf.Max(0.5f, way.magnitude - 0.4f));
            }
            else
            {
                float r = big ? 1.15f : 0.6f;
                m.at.localPosition = new Vector3(to.x, 0.035f, to.z);
                m.at.localScale = new Vector3(r, 1f, r);
            }
            Colour(m.look, m.colour);
            m.look.enabled = true;
        }

        private Vector3 Aim(TowerSim.Slime s) => s.to.sqrMagnitude > 0.01f && s.doing is Doing.Tell or Doing.Leap ? s.to : s.post < TowerSim.Supports ? sim.Posts[s.post].pad : sim.KnightAt;

        private static Mark Free(List<Mark> of)
        {
            Mark best = of[0];
            foreach (var m in of)
            {
                if (!m.look.enabled) return m;
                if (m.until < best.until) best = m;
            }
            return best;
        }

        private void Colour(Renderer r, Color c)
        {
            block.Clear();
            block.SetColor(BaseColor, c);
            r.SetPropertyBlock(block);
        }

        private void Blow(Vector3 at, float reach, Color colour, float seconds)
        {
            var m = Free(blasts);
            m.from = Time.time;
            m.until = Time.time + seconds;
            m.size = reach;
            m.grows = true;
            // (Flat round where it hit, never lower than the ground.)
            m.at.position = new Vector3(at.x, Mathf.Max(place.position.y + 0.06f, at.y - 0.1f), at.z);
            m.at.localRotation = Quaternion.identity;
            Colour(m.look, colour);
            m.look.enabled = true;
        }

        private void Breathe(in TowerSim.Event e, Vector3 at)
        {
            breathWas[e.index] = sim.Breaths[e.index];
            breathFrom[e.index] = Time.time;
            Blow(at, e.value, new Color(4f, 1.5f, 0.25f), 0.3f);
            Blow(at, e.value * 0.6f, new Color(5f, 3.4f, 1.4f), 0.2f);
            field.Puff(at, 3.6f);
            var games = field.Set;
            if (games.popEffect != null) Game.EffectPool.Play(games.popEffect, at, games.popEffectSize * 2.4f);
            var bang = games.Of(WinterRangeSettings.Stuff.Wood);
            if (bang != null) field.Sound(WinterField.One(bang.sounds), at, 0.9f, 0.6f);
            field.Sound(WinterField.One(games.popSounds), at, 1f, 0.55f);
        }

        // ------------------------------------------------------------------------------------------------ the presents

        private void BoxOff(int id, Vector3 at)
        {
            foreach (var b in boxes)
            {
                if (b.id != id || b.flies) continue;
                b.flies = true;
                b.speed = place.TransformDirection(new Vector3(UnityEngine.Random.Range(-0.9f, 0.9f), 3.4f, 1.5f));
                b.spin = new Vector3(UnityEngine.Random.Range(240f, 420f), UnityEngine.Random.Range(-120f, 120f), 0f);
                break;
            }
            var of = field.Set.Of(field.Dress.boxStuff);
            if (of != null) field.Sound(WinterField.One(of.sounds), at, of.volume * 0.7f, 1.25f);
        }

        private void Wear(TowerSim.Slime s, in Matrix4x4 m)
        {
            Box mine = null, spare = null;
            foreach (var b in boxes)
            {
                if (b.id == s.id && !b.flies) mine = b;
                else if (b.id == 0) spare ??= b;
            }
            mine ??= spare;
            if (mine == null) return;
            if (mine.id == 0) mine.at.gameObject.SetActive(true);
            mine.id = s.id;
            mine.at.SetPositionAndRotation(m.MultiplyPoint3x4(Vector3.up * 0.66f), m.rotation * Quaternion.Euler(8f, 14f, 5f));
        }

        private void Boxes(float dt)
        {
            foreach (var b in boxes)
            {
                if (b.id == 0) continue;
                if (b.flies)
                {
                    b.speed += Physics.gravity * dt;
                    b.at.position += b.speed * dt;
                    b.at.Rotate(b.spin * dt, Space.World);
                    if (b.at.position.y > place.position.y + 0.2f) continue;
                    field.Crumble(field.Dress.boxStuff, new Bounds(b.at.position, Vector3.one * 0.5f));
                    Put(b);
                    continue;
                }
                bool worn = false;
                foreach (var s in sim.Slimes) worn |= s.live && s.id == b.id && s.shell;
                if (!worn) Put(b);
            }

            static void Put(Box b)
            {
                b.id = 0;
                b.flies = false;
                b.at.gameObject.SetActive(false);
            }
        }

        // ------------------------------------------------------------------------------------------------ every frame

        /// <summary>The crowd as it is now.</summary>
        public void Draw(float dt)
        {
            Bodies = 0;
            hopFrame = 0;
            foreach (var s in sim.Slimes) if (s.live) One(s, dt);
            Bodies = body.count + ram.count + flyer.count;
            Waves();
            Bombs();
            Marks();
            Fires();
            Boxes(dt);
            Calls = 0;
            foreach (var b in all)
            {
                if (b.count > 0) Calls++;
                b.Draw(bounds, gameObject.layer);
            }
        }

        private void One(TowerSim.Slime s, float dt)
        {
            ref var v = ref shows[s.index];
            if (v.id != s.id) Fresh(s.index, s.id);
            var of = sim.Rules.Of(s.kind);
            Vector3 feet = sim.Feet(s), face = sim.Facing(s);
            float since = sim.Time - s.since, lift = feet.y - s.pos.y;

            // The jelly: a spring that every landing and every hit knocks.
            if (s.kind != TowerKind.Flyer && v.lift > 0.02f && lift <= 0.02f)
            {
                v.speed += 3.4f;
                if (hopFrame++ == 0 && Time.time > hopAt)
                {
                    hopAt = Time.time + 0.18f;
                    field.Sound(WinterField.One(field.Set.hopSounds), place.TransformPoint(feet), 0.22f, UnityEngine.Random.Range(0.95f, 1.2f));
                }
            }
            float rise = dt > 0f ? (lift - v.lift) / dt : 0f;
            v.lift = lift;
            v.speed += (-v.squash * 170f - v.speed * 9f) * dt;
            v.squash = Mathf.Clamp(v.squash + v.speed * dt, -0.3f, 0.45f);
            v.flash = Mathf.MoveTowards(v.flash, 0f, dt * 7f);

            float flat = v.squash - Mathf.Clamp(Mathf.Abs(rise) * 0.05f, 0f, 0.14f), lean = 0f, puff = 1f, look = Calm, glow = 0f;
            switch (s.doing)
            {
                case Doing.Tell:
                {
                    float t = Mathf.Clamp01(since / Mathf.Max(0.05f, s.until - s.since));
                    look = Attack;
                    glow = of.heavy ? 0.6f + 0.4f * Mathf.Sin(Time.time * 16f) : 0f;
                    if (s.kind == TowerKind.Ram) flat += 0.5f * Mathf.Min(1f, t * 1.6f);
                    else if (s.kind is TowerKind.King or TowerKind.Stack) puff = 1f + 0.3f * t + 0.02f * Mathf.Sin(Time.time * 30f) * t;
                    else if (s.kind == TowerKind.Flyer) puff = 1f + 0.12f * t;
                    else
                    {
                        flat += 0.3f * t;
                        lean = -16f * t;
                    }
                    break;
                }
                case Doing.Leap:
                    look = Attack;
                    // (The king has come down: flat, while his wave runs.)
                    if (sim.WaveOf(s) >= 0f)
                    {
                        flat += 0.22f;
                        break;
                    }
                    flat -= 0.18f;
                    lean = s.kind is TowerKind.King or TowerKind.Stack ? 20f : 28f;
                    break;
                case Doing.Back:
                    // (Off the wall, pleased with itself.)
                    look = Laugh;
                    lean = -22f * (1f - Mathf.Clamp01(since / Mathf.Max(0.05f, s.until - s.since)));
                    break;
                case Doing.Dizzy:
                    look = Dizzy;
                    lean = Mathf.Sin(Time.time * 9f + v.phase * 6f) * 9f;
                    break;
                case Doing.Huddle:
                    look = Alert;
                    flat += 0.1f * Mathf.Sin(Time.time * 22f + v.phase * 6f);
                    break;
                default:
                    if (v.flash > 0.2f) look = HurtFace;
                    else if (Mathf.Repeat(Time.time * 0.31f + v.phase, 1f) < 0.05f) look = Blink;
                    else if (s.place >= sim.Rules.perSupport) look = Laugh;
                    break;
            }
            // Out from under the snow it comes flat, and is itself again with its first hop.
            if (v.pressed)
            {
                look = Calm;
                flat += 0.38f;
                if (lift > 0.03f || Time.time > v.born + 0.7f)
                {
                    v.pressed = false;
                    v.speed -= 3.2f;
                }
            }
            // It comes up out of the ground at its gate.
            float grown = Mathf.Clamp01((Time.time - v.born) * 3.2f);
            float size = of.size * puff * Mathf.Max(0.02f, grown * (2f - grown));
            var turn = Quaternion.LookRotation(face.sqrMagnitude > 0.01f ? new Vector3(face.x, 0f, face.z) : Vector3.back) * Quaternion.Euler(lean, 0f, 0f);
            float high = Mathf.Clamp(1f - flat, 0.4f, 1.35f), wide = 1f / Mathf.Sqrt(high);
            var mark = new Vector4(0f, v.flash, s.Burning ? 1f : 0f, glow);
            var at = place.TransformPoint(feet);
            turn = place.rotation * turn;
            var colour = s.pretend ? Color.Lerp(set.paint.Of(s.kind), Color.white, 0.45f) : set.paint.Of(s.kind);
            switch (s.kind)
            {
                case TowerKind.Flyer:
                    Flyer(s, ref v, at, turn, size, mark, look, colour, dt);
                    break;
                case TowerKind.Ram:
                    ram.Add(Matrix4x4.TRS(at, turn, new Vector3(wide, high, wide) * size), colour, look, mark);
                    break;
                case TowerKind.Stack:
                    Stack(s, v, at, turn, size, high, wide, mark, look, colour);
                    break;
                default:
                {
                    if (s.kind == TowerKind.King) mark.x = 1f;
                    var m = Matrix4x4.TRS(at, turn, new Vector3(wide, high, wide) * size);
                    body.Add(m, colour, s.shell && look != Attack ? Alert : look, mark);
                    if (s.shell) Wear(s, m);
                    break;
                }
            }
        }

        private void Flyer(TowerSim.Slime s, ref Show v, Vector3 at, Quaternion turn, float size, Vector4 mark, float look, Color colour, float dt)
        {
            v.wings = Mathf.Repeat(v.wings + dt * (s.doing == Doing.Tell ? 7f : 4.4f), 1f);
            float beat = v.wings < 0.4f ? Mathf.Cos(v.wings / 0.4f * Mathf.PI) : -Mathf.Cos((v.wings - 0.4f) / 0.6f * Mathf.PI), angle = beat > 0f ? beat * 38f : beat * 26f;
            var scale = Vector3.one * size;
            flyer.Add(Matrix4x4.TRS(at, turn, scale), colour, look, mark);
            var white = Color.Lerp(colour, Color.white, 0.35f);
            left.Add(Matrix4x4.TRS(at + turn * (set.hingeLeft * size), turn * Quaternion.Euler(0f, 0f, angle * Mathf.Sign(set.hingeLeft.x)), scale), white, 0f, mark);
            right.Add(Matrix4x4.TRS(at + turn * (set.hingeRight * size), turn * Quaternion.Euler(0f, 0f, angle * Mathf.Sign(set.hingeRight.x)), scale), white, 0f, mark);
        }

        // The Jelly Stack: everyone it's made of is in there, squeezed together, each with a face of its own.
        private static readonly Vector4[] Heap =
        {
            new(-0.23f, 0f, 0.13f, 0.66f), new(0.24f, 0f, 0.1f, 0.64f), new(0f, 0.4f, 0.1f, 0.64f), new(0.02f, 0.02f, -0.24f, 0.7f), new(-0.2f, 0.36f, -0.12f, 0.52f), new(0.2f, 0.44f, -0.1f, 0.5f),
        };

        private void Stack(TowerSim.Slime s, in Show v, Vector3 at, Quaternion turn, float size, float high, float wide, Vector4 mark, float look, Color colour)
        {
            for (int i = 0; i < Mathf.Clamp(s.count, 3, Heap.Length); i++)
            {
                var h = Heap[i];
                float own = Mathf.Sin(Time.time * (4.6f + i * 0.7f) + i * 2.1f) * 0.05f, tall = high * (1f + own), broad = wide * (1f - own * 0.5f);
                var off = turn * new Vector3(h.x * wide, h.y * high * (1f + own * 0.4f), h.z * wide) * size;
                float face = look == Calm && Mathf.Repeat(Time.time * 0.37f + i * 0.21f + v.phase, 1f) < 0.09f ? Blink : look;
                body.Add(Matrix4x4.TRS(at + off, turn * Quaternion.Euler(0f, (i % 2 * 2 - 1) * (6f + i * 3f), h.x * -14f), new Vector3(broad, tall, broad) * (size * h.w)), Color.Lerp(colour, set.paint.hopper, i % 3 * 0.4f), face, mark);
            }
        }

        // The king's wave: a ridge of snow from where he came down to the tower's wall. It's there when the rules' hit is; he falls
        // or he's stopped, and it falls down too.
        private void Waves()
        {
            int n = 0;
            foreach (var s in sim.Slimes)
            {
                if (n >= waves.Count) break;
                float t = s.live ? sim.WaveOf(s) : -1f;
                if (t < 0f) continue;
                var w = waves[n++].transform;
                Vector3 outward = sim.Posts[s.post].outward, from = TowerSim.Flat(s.pos) - outward * 0.9f, end = outward * (sim.Rules.wallOut + 0.45f);
                float high = Mathf.Lerp(0.55f, 1.25f, Mathf.Clamp01(t * 1.6f));
                w.localPosition = Vector3.Lerp(from, end, t);
                w.localRotation = Quaternion.LookRotation(outward);
                w.localScale = new Vector3(1f + 0.2f * t, high * (1f + 0.07f * Mathf.Sin(Time.time * 31f)), 1f);
                if (Time.time < dustAt) continue;
                dustAt = Time.time + 0.045f;
                tower.Powder.Blow(w.position + Vector3.up * (0.4f * high), place.TransformDirection(-outward) * 2.2f + Vector3.up * 1.1f, 1.1f, 2, 0.3f, 0.5f);
            }
            for (int i = 0; i < waves.Count; i++)
            {
                bool on = i < n;
                if (waves[i].enabled && !on) tower.Powder.Blow(waves[i].transform.position + Vector3.up * 0.4f, Vector3.up * 1.2f, 1.6f, 9, 0.45f);
                waves[i].enabled = on;
            }
        }

        private void Bombs()
        {
            for (int i = 0; i < bombs.Count; i++)
            {
                ref var b = ref sim.Bombs[i];
                if (bombs[i].gameObject.activeSelf != b.live) bombs[i].gameObject.SetActive(b.live);
                if (!b.live) continue;
                bombs[i].position = place.TransformPoint(sim.BombAt(b));
                bombs[i].localScale = Vector3.one;
            }
            // The one a flyer is still blowing up, under it.
            int spare = bombs.Count - 1;
            foreach (var s in sim.Slimes)
            {
                if (!s.live || s.kind != TowerKind.Flyer || s.doing != Doing.Tell) continue;
                while (spare >= 0 && sim.Bombs[spare].live) spare--;
                if (spare < 0) break;
                var t = bombs[spare--];
                if (!t.gameObject.activeSelf) t.gameObject.SetActive(true);
                t.position = place.TransformPoint(sim.Middle(s) + sim.Facing(s) * 0.2f + Vector3.down * 0.3f);
                t.localScale = Vector3.one * Mathf.Clamp((sim.Time - s.since) / Mathf.Max(0.05f, s.until - s.since), 0.1f, 1f);
            }
        }

        private void Marks()
        {
            float now = Time.time;
            foreach (var list in moving)
                foreach (var m in list)
                {
                    if (!m.look.enabled) continue;
                    if (now >= m.until)
                    {
                        m.look.enabled = false;
                        continue;
                    }
                    float t = Mathf.InverseLerp(m.from, m.until, now);
                    if (m.grows)
                    {
                        float r = m.size * (1f - (1f - t) * (1f - t));
                        m.at.localScale = new Vector3(r, 1f, r);
                    }
                    else Colour(m.look, m.colour * (0.7f + 0.3f * Mathf.Sin(now * Mathf.Lerp(8f, 26f, t))));
                }
        }

        // The burning ground and the dragon's wave: solid little flames, all in one draw.
        private void Fires()
        {
            float now = Time.time;
            for (int i = 0; i < sim.Grounds.Length; i++)
            {
                ref var g = ref sim.Grounds[i];
                if (g.live)
                {
                    patchAt[i] = new Vector4(g.at.x, g.at.y, g.at.z, g.reach);
                    patchUntil[i] = now + 0.25f;
                }
                float out_ = Mathf.Clamp01((patchUntil[i] - now) * 4f), up = Mathf.Clamp01((now - patchFrom[i]) * 6f) * out_;
                var floor = patches[i];
                bool on = up > 0.01f && patchAt[i].w > 0f;
                floor.look.enabled = on;
                if (!on) continue;
                var at = new Vector3(patchAt[i].x, 0.02f + i * 0.002f, patchAt[i].z);
                float r = patchAt[i].w;
                floor.at.localPosition = at;
                floor.at.localScale = new Vector3(r * up, 1f, r * up);
                Colour(floor.look, new Color(0.9f, 0.2f, 0.04f) * (0.8f + 0.2f * Mathf.Sin(now * 9f + i)));
                int n = Mathf.Clamp(Mathf.RoundToInt(5f + r * 7f), 6, 16);
                for (int k = 0; k < n; k++) Tongue(at, k * 2.4f + i, Mathf.Sqrt((k + 0.6f) / n) * r * 0.92f, 0.42f * up, now, k);
            }
            for (int i = 0; i < breathWas.Length; i++)
            {
                if (breathFrom[i] <= 0f) continue;
                ref var b = ref breathWas[i];
                float t = now - breathFrom[i], burn = b.seconds + 0.55f;
                if (t > burn)
                {
                    breathFrom[i] = 0f;
                    continue;
                }
                float front = Mathf.Clamp01(t / b.seconds) * b.length;
                var side = Vector3.Cross(Vector3.up, b.way);
                for (int k = 0; k < 44; k++)
                {
                    float along = (k + 0.5f) / 44f * b.length, age = (front - along) / Mathf.Max(0.1f, b.length) * b.seconds;
                    if (along > front) break;
                    float high = Mathf.Clamp01(1.25f - age * 1.4f) * Mathf.Clamp01((burn - t) * 3f), off = Mathf.Sin(k * 2.399f) * b.wide * 0.5f;
                    Tongue(b.from + b.way * along + side * off, k, 0f, (0.55f + 0.95f * high * high) * Mathf.Clamp01(high * 3f), now, k);
                }
            }
        }

        private void Tongue(Vector3 at, float angle, float off, float high, float now, int k)
        {
            if (high <= 0.02f) return;
            float lick = 0.72f + 0.28f * Mathf.Sin(now * (11f + k % 5) + k * 1.7f);
            var p = at + new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * off;
            flames.Add(Matrix4x4.TRS(place.TransformPoint(p), place.rotation * Quaternion.Euler(Mathf.Sin(now * 7f + k) * 9f, k * 77f + now * 60f, 0f), new Vector3(high * 0.95f, high * lick * 1.25f, high * 0.95f)), Color.white, 0f, Vector4.zero);
        }
    }
}
