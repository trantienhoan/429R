using System.Collections.Generic;
using Game.Adventure;
using Game.Weapons;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Game.Tower
{
    /// <summary>
    /// What the Knight defends the tower with: it lends the weapon, finds what it hits, and tells the rules (Tower Sim). One
    /// shot, throw or slash is one attack: each slime takes it once. The weapons themselves are the gate's own, untouched; the
    /// bow's and the hammer's strength outside (Weapon Power, bought upgrades) doesn't count here.
    /// </summary>
    public abstract class TowerWeapon
    {
        public const string Bow = "bow", Hammer = "hammer", Arsenal = "arsenal";

        protected TowerGame game;
        protected TowerSim Sim => game.Sim;
        protected TowerSettings Set => TowerSettings.I;

        public abstract string Id { get; }
        public static string TitleOf(string id) => id switch { Hammer => "HAMMER", Arsenal => "ARSENAL", _ => "BOW" };

        /// <summary>The hands may take it.</summary>
        public abstract void Open();
        /// <summary>Every frame, before the rules go on.</summary>
        public virtual void Tick(float dt) { }
        /// <summary>The tower fell, the player stands on the ground (still in the dark).</summary>
        public virtual void Moved() { }
        /// <summary>Gone, and the hands are the player's own again.</summary>
        public abstract void Close();
        /// <summary>It stops something that comes from there and would land here.</summary>
        public virtual bool Blocks(Vector3 from, Vector3 at, bool heavy) => false;
        /// <summary>The bow, or the hand that holds a hammer or the sword: the leaves that say "the next one is a big one" sit there.</summary>
        public virtual Transform Grip => null;
        public virtual Transform OtherGrip => null;

        public static TowerWeapon Make(string id, TowerGame game)
        {
            TowerWeapon w = id switch { Hammer => new TowerHammers(), Arsenal => new TowerArsenal(), _ => new TowerBow() };
            w.game = game;
            return w;
        }
    }

    /// <summary>The bow: one, at the player's right; its arrows never run out. A full arrow takes a Hopper; nothing aims for them.</summary>
    public class TowerBow : TowerWeapon
    {
        private class Shot
        {
            public int attack, left;
            public float damage;
            public Vector3 last;
            public bool sparked;
        }

        private readonly Dictionary<LightArrow, Shot> shots = new();
        private readonly List<LightArrow> flying = new();
        private GameObject bow;
        private Rigidbody hung;
        private RigidbodyConstraints was;
        private float goneAt = -9f;
        private bool open;

        public override string Id => Bow;
        public override Transform Grip => bow != null ? bow.transform : null;
        /// <summary>For the checks: the bow that's there now.</summary>
        public GameObject Now => bow;

        public override void Open()
        {
            open = true;
            LightArrow.HitAt += OnHit;
        }

        public override void Close()
        {
            if (!open) return;
            open = false;
            LightArrow.HitAt -= OnHit;
            shots.Clear();
            if (bow != null) Object.Destroy(bow);
        }

        // In the hand it came along with the player. Not in a hand: it's at its place on the ground.
        public override void Moved()
        {
            if (bow == null || IsHeld) return;
            Object.Destroy(bow);
            bow = null;
            goneAt = -9f;
        }

        private bool IsHeld
        {
            get
            {
                var grab = bow != null ? bow.GetComponentInChildren<XRBaseInteractable>() : null;
                return grab != null && grab.isSelected;
            }
        }

        private Vector3 Spot => game.Floor(new Vector3(0.28f, 1.15f, 0.5f));

        public override void Tick(float dt)
        {
            Supply();
            flying.Clear();
            flying.AddRange(LightArrow.Flying);
            foreach (var a in flying)
            {
                if (a == null) continue;
                Go(a, Of(a), a.transform.position);
            }
            // (The arrows are used again: one that's down is forgotten.)
            flying.Clear();
            foreach (var a in shots.Keys) if (a == null || !LightArrow.Flying.Contains(a)) flying.Add(a);
            foreach (var a in flying) shots.Remove(a);
        }

        private Shot Of(LightArrow a)
        {
            if (shots.TryGetValue(a, out var s)) return s;
            float full = 0f, speed = a.TryGetComponent(out Rigidbody body) ? body.linearVelocity.magnitude : 0f;
            var by = bow != null ? bow.GetComponentInChildren<MagicBow>() : null;
            if (by != null) full = by.SpeedFor(1f);
            // (Shot without a bow, by a test: a full one.)
            float drawn = full > 0f && speed > 0.1f ? Mathf.InverseLerp(0f, Set.arrowFullFrom, speed / full) : 1f;
            float damage = Set.arrow * Mathf.Lerp(Set.arrowWeak, 1f, drawn) * Mathf.Lerp(1f, Set.arrowCharged, a.Charge) * game.SharpTimes;
            shots[a] = s = new Shot { attack = Sim.NewAttack(), damage = damage, last = a.Was, left = a.Charge > 0.5f ? Set.arrowThrough : 1 };
            game.Shots++;
            return s;
        }

        // It hit a thing of the field: what was on the last bit of its way counts too.
        private void OnHit(LightArrow a, Vector3 at)
        {
            if (!open || game.Closed || !shots.ContainsKey(a) && a.Was == at) return;
            Go(a, Of(a), at);
            shots.Remove(a);
        }

        private void Go(LightArrow a, Shot s, Vector3 to)
        {
            Vector3 from = game.In(s.last), end = game.In(to);
            s.last = to;
            for (int i = 0; i < 8 && s.left > 0; i++)
            {
                var t = Sim.Line(from, end, Set.arrowThick + game.WideMore, s.attack);
                if (!t.Any) return;
                int lane = t.slime?.lane ?? 0;
                bool slime = t.slime != null;
                if (!Sim.Strike(t, s.attack, s.damage)) return;
                game.Hits++;
                if (slime && !s.sparked)
                {
                    s.sparked = true;
                    game.Spark(t.at, lane, Sim.Following(s.attack));
                }
                s.left--;
                from = t.at;
                if (s.left <= 0 || !slime) a.Swallow(game.Out(t.at));
                if (!slime) return;
            }
        }

        // ------------------------------------------------------------------------------------------------ one bow, always there

        private void Supply()
        {
            if (bow != null)
            {
                bool held = IsHeld;
                // (Not taken yet: it goes along to the side they come from.)
                if (hung != null && !held) bow.transform.SetPositionAndRotation(Spot, game.Way);
                bool off = (bow.transform.position - Spot).sqrMagnitude > 0.09f;
                if (hung != null && (held || off))
                {
                    hung.constraints = was;
                    hung = null;
                }
                if (held || !off)
                {
                    goneAt = Time.time;
                    return;
                }
                // Let go: it lies there a moment, and hangs in its place again.
                if (Time.time - goneAt < 1.5f) return;
                Object.Destroy(bow);
                bow = null;
            }
            if (Time.time - goneAt < 0.3f) return;
            var prefab = AdventureSettings.I.games.bow;
            if (prefab == null) return;
            bow = Object.Instantiate(prefab, Spot, game.Way, FreePlay.Holder());
            goneAt = Time.time;
            // (Go looks over the arrow's whole way itself, from the string on: here it flies as it always did.)
            foreach (var by in bow.GetComponentsInChildren<MagicBow>()) by.NearHits = false;
            if (!bow.TryGetComponent(out Rigidbody body)) return;
            hung = body;
            was = body.constraints;
            body.constraints = RigidbodyConstraints.FreezeAll;
        }
    }
}
