using System;
using System.Collections.Generic;
using Game.Adventure;
using Game.Combat;
using Game.Locomotion;
using Game.Weapons;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using Object = UnityEngine.Object;

namespace Game.Tower
{
    /// <summary>
    /// The Knight's Arsenal on the tower: the sword and the shield on loan, as in gate 1's third game. A hard cut throws an air
    /// blade that goes through everyone in its way, each once. The shield stops a bomb meant for a clover of the rail (it has to
    /// be near it and face it), a slime that leaps on foot, and pushed forward it bashes those right before it. The trigger makes
    /// both big, as ever.
    /// </summary>
    public class TowerArsenal : TowerWeapon
    {
        private const int BladesKept = 3;
        private readonly List<ArsenalBlade> blades = new();
        private readonly int[] attacks = new int[BladesKept];
        private readonly Collider[][] solid = new Collider[2][];
        private readonly GameObject[] lent = new GameObject[2];
        private readonly Rigidbody[] hung = new Rigidbody[2];
        private readonly RigidbodyConstraints[] was = new RigidbodyConstraints[2];
        private readonly float[] goneAt = { -9f, -9f };
        private ArmSwingMoveProvider swing;
        private BoxCollider plate;
        private IXRSelectInteractor pushedBy;
        private float pushedSince, bashedAt = -9f, sworeAt = -9f;
        private Vector3 pushWas, push;
        private bool open;

        public override string Id => Arsenal;
        public SwordAirBlade Sword { get; private set; }
        public LegendaryGear Shield { get; private set; }
        public int Cuts { get; private set; }
        public int Bashes { get; private set; }

        private WinterRangeSettings Its => game.Field.Set;

        public override void Open()
        {
            open = true;
            // Nobody walks by swinging a sword.
            swing = Object.FindAnyObjectByType<ArmSwingMoveProvider>(FindObjectsInactive.Include);
            if (swing != null) swing.TemporaryMode = ArmSwingMoveProvider.SwingMode.Off;
            for (int i = 0; i < BladesKept; i++) blades.Add(ArsenalBlade.Make(game.Field));
        }

        public override void Moved()
        {
            for (int i = 0; i < lent.Length; i++)
            {
                if (lent[i] == null || Held(lent[i])) continue;
                Object.Destroy(lent[i]);
                lent[i] = null;
                goneAt[i] = -9f;
            }
        }

        public override void Tick(float dt)
        {
            if (!open) return;
            Supply(0, Its.arsenalSword, new Vector3(0.44f, 0.86f, 0.34f), -90f);
            Supply(1, Its.arsenalShield, new Vector3(-0.55f, 0.95f, 0.3f), 55f);
            Pass();
            Feel(dt);
            Own();
            Bash();
            for (int i = 0; i < blades.Count; i++)
            {
                int k = i;
                blades[i].Move(dt, game.Field, (b, step) => Meets(b, step, attacks[k]));
            }
        }

        // ------------------------------------------------------------------------------------------------ the sword

        // A hard swing, towards where the player looks: the blade goes there, straight at whom they look at.
        private bool OnCut(SwordAirBlade.Cut c)
        {
            if (!open || game.Closed || game.Place.Falling) return false;
            var eyes = game.Eyes;
            Vector3 way = c.velocity.normalized, look = eyes.forward, level = Vector3.ProjectOnPlane(look, Vector3.up).normalized;
            if (Mathf.Max(Vector3.Dot(way, look), Vector3.Dot(way, level)) < Its.cutFacing || way.y > 0.6f) return false;
            if (Vector3.Dot(c.tip - eyes.position, level) < 0.3f) return false;
            var to = Aim(c.tip);
            Vector3 d = to.HasValue ? (to.Value - c.tip).normalized
                : Quaternion.AngleAxis(Mathf.Clamp(Mathf.Asin(Mathf.Clamp(look.y, -1f, 1f)) * Mathf.Rad2Deg, -45f, 45f), Vector3.Cross(level, Vector3.up)) * level;
            // The line it leaves in the air: the way the tip goes, or the plane the blade sweeps, whichever says it more clearly.
            Vector3 goes = Vector3.ProjectOnPlane(way, d), sweeps = Vector3.Cross(Vector3.Cross(c.blade.normalized, way), d);
            var side = goes.sqrMagnitude >= sweeps.sqrMagnitude ? goes : sweeps;
            if (side.magnitude < 0.3f) side = Vector3.ProjectOnPlane(c.edge, d);
            side = side.sqrMagnitude > 0.001f ? side.normalized : Vector3.Cross(Vector3.up, d).normalized;
            int at = 0;
            for (int i = 0; i < blades.Count; i++) if (!blades[i].On) at = i;
            Cuts++;
            game.Shots++;
            attacks[at] = Sim.NewAttack();
            blades[at].Throw(c.tip, d, side, Its.bladeHalf * (c.big ? Its.bladeBig : 1f), c.big, Sword.Glow, Its);
            return true;
        }

        // Whom the player looks at: the one nearest to the middle of the view, up and down counting less than to the side.
        private Vector3? Aim(Vector3 from)
        {
            var eyes = game.Eyes;
            Vector3 best = default;
            float least = Its.bladeTurn;
            void Try(Vector3 at)
            {
                var local = eyes.InverseTransformDirection(at - eyes.position);
                if (local.z <= 0f) return;
                float off = Mathf.Abs(Mathf.Atan2(local.x, local.z)) * Mathf.Rad2Deg + 0.6f * Mathf.Abs(Mathf.Atan2(local.y, local.z)) * Mathf.Rad2Deg;
                if (off >= least) return;
                least = off;
                best = at;
            }
            foreach (var s in Sim.Slimes) if (s.live) Try(game.Out(Sim.Middle(s)));
            for (int i = 0; i < Sim.Bombs.Length; i++) if (Sim.Bombs[i].live) Try(game.Out(Sim.BombAt(Sim.Bombs[i])));
            var ring = game.RingMark;
            if (ring != null) Try(ring.Middle);
            return least < Its.bladeTurn ? best : (Vector3?)null;
        }

        private bool Meets(ArsenalBlade b, float step, int attack)
        {
            var ring = game.RingMark;
            if (ring != null && b.Touches(ring.Middle, ring.radius, step)) game.HitRing();
            foreach (var s in Sim.Slimes)
            {
                if (!s.live) continue;
                var middle = game.Out(Sim.Middle(s));
                float r = Sim.Radius(s.kind);
                bool crown = s.kind == TowerKind.King && b.Touches(game.Out(Sim.CrownOf(s)), r * 0.55f, step);
                if (!crown && !b.Touches(middle, r, step)) continue;
                var at = game.In(Vector3.MoveTowards(middle, b.At, r));
                bool weak = crown || s.kind != TowerKind.King && TowerSim.IsFront(s, Sim.Middle(s), at, r);
                if (!Sim.Strike(new TowerSim.Touch { slime = s, bomb = -1, at = at, weak = weak }, attack, b.Big ? Set.bladeBig : Set.blade, b.Big)) continue;
                if (b.Count++ == 0) game.Hits++;
            }
            for (int i = 0; i < Sim.Bombs.Length; i++)
                if (Sim.Bombs[i].live && b.Touches(game.Out(Sim.BombAt(Sim.Bombs[i])), Sim.Rules.bombBall, step))
                    Sim.Strike(new TowerSim.Touch { bomb = i, at = Sim.BombAt(Sim.Bombs[i]) }, attack, 1f);
            return true;
        }

        // The sword's own blade, swung on foot (or down over the rail): it cuts whom it touches, once a swing.
        private int ownAttack;

        private void Own()
        {
            if (Sword == null || !Held(Sword.gameObject) || !Sword.TryGetComponent(out Rigidbody body)) return;
            if (body.GetPointVelocity(Sword.Tip).magnitude < 1.8f)
            {
                ownAttack = 0;
                return;
            }
            if (ownAttack == 0 || Time.time > sworeAt + 0.6f)
            {
                ownAttack = Sim.NewAttack();
                sworeAt = Time.time;
            }
            var t = Sim.Line(game.In(Sword.Root), game.In(Sword.Tip), 0.06f, ownAttack);
            if (t.Any && Sim.Strike(t, ownAttack, Set.bladeBig, true)) game.Hits++;
        }

        // ------------------------------------------------------------------------------------------------ the shield

        /// <summary>It faces what comes from there and is near where it would land. A big one (a ram, the king) needs it big.</summary>
        public override bool Blocks(Vector3 from, Vector3 at, bool heavy)
        {
            if (Shield == null || plate == null || !Held(Shield.gameObject) || heavy && !Shield.IsBig) return false;
            var middle = plate.transform.TransformPoint(plate.center);
            bool foot = Sim.OnFoot;
            // (On foot it's the player who is hit: before them, in the arm's reach. On the deck: near the clover it goes for.)
            if (foot)
            {
                var chest = game.Eyes.position + Vector3.down * 0.35f;
                if ((middle - chest).magnitude > 0.95f) return false;
            }
            else if ((plate.ClosestPoint(at) - at).magnitude > Set.shieldNear) return false;
            var way = Vector3.ProjectOnPlane(from - middle, Vector3.up);
            if (foot && Vector3.Angle(Vector3.ProjectOnPlane(middle - game.Eyes.position, Vector3.up), way) > Set.shieldTurn) return false;
            if (Mathf.Abs(Vector3.Dot(Shield.Face, way.normalized)) < Mathf.Cos(Set.shieldTurn * Mathf.Deg2Rad)) return false;
            Shield.Block(Vector3.MoveTowards(middle, from, 0.3f));
            return true;
        }

        // How the hand that holds it is pushed, seen from the player's own spot (as in the gate's own game).
        private void Feel(float dt)
        {
            var by = Shield != null && Held(Shield.gameObject) && Shield.TryGetComponent(out XRGrabInteractable grab) ? grab.interactorsSelecting[0] : null;
            if (by == null || dt <= 0f)
            {
                pushedBy = null;
                push = Vector3.zero;
                return;
            }
            var now = game.Origin.transform.InverseTransformPoint(by.transform.position);
            if (by != pushedBy)
            {
                pushedBy = by;
                pushedSince = Time.time;
                pushWas = now;
            }
            push = Time.time - pushedSince < 0.25f ? Vector3.zero : Vector3.Lerp(push, (now - pushWas) / dt, 1f - Mathf.Exp(-dt / 0.05f));
            pushWas = now;
        }

        // Pushed hard forward: those right before it.
        private void Bash()
        {
            if (pushedBy == null || plate == null || Time.time < bashedAt + 0.6f) return;
            var middle = plate.transform.TransformPoint(plate.center);
            var face = Shield.Face;
            if (Vector3.Dot(face, middle - game.Eyes.position) < 0f) face = -face;
            if (Vector3.Dot(game.Origin.transform.TransformDirection(push), face) < Its.bashSpeed) return;
            var ring = game.RingMark;
            if (ring != null && !Held(Sword != null ? Sword.gameObject : null) && Vector3.Angle(game.Eyes.forward, ring.Middle - game.Eyes.position) < 15f)
            {
                bashedAt = Time.time;
                game.HitRing();
                return;
            }
            float reach = Set.bashReach * (Shield.IsBig ? 1.3f : 1f);
            var at = game.In(middle + face * (reach * 0.5f));
            bool any = false;
            foreach (var s in Sim.Slimes) any |= s.live && (Sim.Middle(s) - at).magnitude - Sim.Radius(s.kind) < reach * 0.5f;
            if (!any) return;
            bashedAt = Time.time;
            Bashes++;
            game.Shots++;
            game.Hits++;
            Sim.Area(at, reach * 0.5f, Set.bash, 1f, Sim.NewAttack(), 1.2f);
            game.Field.Puff(game.Out(at), 1.2f);
        }

        // ------------------------------------------------------------------------------------------------ the two things on loan

        private static bool Held(GameObject go) => go != null && go.TryGetComponent(out XRGrabInteractable grab) && grab.isSelected;

        // It hangs in its place till it's taken; let go it lies there a moment, and is back.
        private void Supply(int i, GameObject prefab, Vector3 near, float turn)
        {
            var spot = game.Floor(near);
            if (lent[i] != null)
            {
                bool held = Held(lent[i]), off = (lent[i].transform.position - spot).sqrMagnitude > 0.09f;
                if (hung[i] != null && (held || off))
                {
                    hung[i].constraints = was[i];
                    hung[i] = null;
                }
                if (held || !off)
                {
                    goneAt[i] = Time.time;
                    return;
                }
                if (Time.time - goneAt[i] < 1.5f) return;
                Object.Destroy(lent[i]);
                lent[i] = null;
            }
            if (prefab == null || Time.time - goneAt[i] < 0.3f) return;
            var go = lent[i] = Object.Instantiate(prefab, spot, Quaternion.Euler(0f, turn, 0f), FreePlay.Holder());
            goneAt[i] = Time.time;
            Lend(go);
            solid[i] = Array.FindAll(go.GetComponentsInChildren<Collider>(true), c => !c.isTrigger);
            if (!go.TryGetComponent(out Rigidbody body)) return;
            hung[i] = body;
            was[i] = body.constraints;
            body.constraints = RigidbodyConstraints.FreezeAll;
        }

        // A copy on loan, as in the gate's own game: no time limit, no wear, no candies, nothing of the Adventure's own in it.
        private void Lend(GameObject go)
        {
            foreach (var d in go.GetComponentsInChildren<EnemyHitDamage>(true)) Object.DestroyImmediate(d);
            foreach (var f in go.GetComponentsInChildren<PlayMakerFSM>(true)) Object.DestroyImmediate(f);
            if (!go.TryGetComponent(out LegendaryGear gear)) return;
            gear.Lend(gear.IsShield ? Its.shieldBig : 0f);
            if (gear.IsShield)
            {
                Shield = gear;
                plate = gear.Plate;
                FieldArsenalGame.Trim(go.transform, plate, Its);
            }
            else if (go.TryGetComponent(out SwordAirBlade sword))
            {
                Sword = sword;
                sword.Lend(OnCut, Its.cutSpeed, Its.cutRest);
            }
        }

        // The sword goes past the shield instead of knocking on it.
        private void Pass()
        {
            if (lent[0] == null || lent[1] == null || solid[0] == null || solid[1] == null) return;
            foreach (var a in solid[0])
                foreach (var b in solid[1])
                    if (a != null && b != null && !Physics.GetIgnoreCollision(a, b)) Physics.IgnoreCollision(a, b);
        }

        public override void Close()
        {
            if (!open) return;
            open = false;
            if (swing != null) swing.TemporaryMode = null;
            for (int i = 0; i < lent.Length; i++)
            {
                var go = lent[i];
                lent[i] = null;
                if (go == null) continue;
                if (go.TryGetComponent(out XRGrabInteractable grab) && grab.isSelected && grab.interactionManager != null)
                    grab.interactionManager.CancelInteractableSelection((IXRSelectInteractable)grab);
                Object.Destroy(go);
            }
            foreach (var b in blades) if (b != null) Object.Destroy(b.gameObject);
            blades.Clear();
            Sword = null;
            Shield = null;
            plate = null;
        }
    }
}
