using System;
using System.Collections;
using System.Linq;
using Game.Adventure;
using Game.Coins;
using Game.Combat;
using Game.Weapons;
using UnityEngine;
using What = Game.Tower.TowerSim.What;
using Phase = Game.Tower.TowerSim.Phase;
using Object = UnityEngine.Object;

namespace Game.Tower
{
    /// <summary>
    /// The Last Tower (plan/game/429-Gate1-Last-Tower.md): one try. The Knight stands on a deck, slimes come for its three
    /// supports in waves without an end; when the last support goes, whoever is still there comes for the Knight, who has 100 of
    /// their own health for this and nothing of the campaign's. This class ties the rules (Tower Sim), the skills (Tower Skills),
    /// the place, the crowd's looks and the weapon together. The boards are in TowerGame.Boards.cs, the test commands in .Trials.
    /// </summary>
    public partial class TowerGame : YardGame, ICoinGame
    {
        /// <summary>The one that's played now, or null.</summary>
        public static TowerGame Current { get; private set; }
        /// <summary>For tests: the same waves every time. 0: as it comes.</summary>
        public static int Seed;

        public TowerSim Sim { get; private set; }
        public TowerSkills Skills { get; private set; }
        public TowerPlace Place { get; private set; }
        public TowerCrowd Crowd { get; private set; }
        /// <summary>The dunes they come out of, all around the tower (or null: they come from ahead).</summary>
        public TowerDunes Dunes { get; private set; }
        public TowerWeapon Weapon { get; private set; }
        public WinterField Field { get; private set; }
        public string Loadout { get; private set; }

        /// <summary>The ring was hit: it counts from here on.</summary>
        public bool Begun { get; private set; }
        /// <summary>It's over, or left.</summary>
        public bool Closed { get; private set; }
        /// <summary>A test command was used: it isn't scored and pays nothing.</summary>
        public bool Tainted { get; private set; }
        public int Shots { get; set; }
        /// <summary>Hits that set off the skills: one an attack at most.</summary>
        public int Sparks { get; private set; }
        public int Hits { get; set; }
        /// <summary>Its place among the three best, once it's over (0: none).</summary>
        public int Rank { get; private set; }

        private TowerSettings set;
        private Vector3 origin;
        private int seed;
        private bool cashed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
            Seed = 0;
        }

        // ------------------------------------------------------------------------------------------------ what Free Play asks

        public override bool Over => Sim != null && Sim.Now == Phase.Over;
        public override bool Endless => false;
        public override int Score => Sim?.Points ?? 0;
        public override bool Scored => Begun && !Tainted;
        // (Cashed out too: that's only between two waves, with at least one cleared.)
        public override bool PlayedOut => Begun && !Tainted && Over;
        public override string BestKey => A.id + ":" + Loadout;
        public override float ResultsAfter => 1.4f;
        public override string Extra => TowerLoadout.Legal().Count > 1 ? "SWITCH WEAPON" : null;
        public override void OnExtra() => TowerLoadout.Next(Loadout);
        protected override string Now => "";

        public override string Line
        {
            get
            {
                if (!Begun) return "Hit the ring to start.";
                string first = Sim.Cleared > 0 ? $"WAVE {Sim.Cleared} CLEARED" : "NO WAVE CLEARED";
                first += Sim.OnFoot ? $"   TOWER FELL IN WAVE {Mathf.Max(1, Sim.FellInWave)}   ON FOOT {Sim.KillsOnFoot}" : "   THE TOWER STANDS";
                if (Tainted) return first + "\nTEST: NOTHING COUNTS";
                var top = TowerRecords.Top(Loadout);
                return first + (top.Count > 0 ? "\nTOP 3   " + string.Join("   ", top.Select((r, i) => i + 1 == Rank ? $"<color=#FFD54A>{r.points}</color>" : r.points.ToString())) : "");
            }
        }

        /// <summary>Coins for the highest mark of cleared waves, once. Only a try that ended by itself or was cashed out.</summary>
        public CoinClaim? Claim => Begun && !Tainted && Over ? CoinClaim.Tower(Sim.Cleared) : null;

        // ------------------------------------------------------------------------------------------------ starting

        protected override string Start()
        {
            set = TowerSettings.I;
            if (set == null) return "no " + TowerSettings.ResourceName + " in Resources";
            if (WinterRangeSettings.I == null) return "no slime field to stand it in";
            Current = this;
            origin = A.at;
            Loadout = TowerLoadout.Now;
            seed = Seed != 0 ? Seed : Environment.TickCount & 0xffffff;

            var place = FreeGame.Floor(A.at, 40f, lamp: false, solid: true).transform;
            Field = WinterField.Make(place, WinterRangeSettings.I, Head);
            var ground = Field.Dress.ground;
            if (ground != null) place.Find("Free Play Floor").GetComponent<MeshRenderer>().sharedMaterial = ground;
            Clear();

            Sim = new TowerSim(set.rules, Application.isMobilePlatform ? set.rules.mostQuest : set.rules.mostPc, seed);
            Sim.Blocks = (from, at, heavy) => Weapon != null && Weapon.Blocks(Out(from), Out(at), heavy) || Sim.OnFoot && GuardShield.Up;
            Place = TowerPlace.Make(place, Field, Play.Origin, set);
            Crowd = TowerCrowd.Make(place, Field, Sim, set, Place);
            if (Around) Dunes = TowerDunes.Make(place, Field, Place, Head, set);
            Put(A.at + new Vector3(0f, set.rules.High, StartsAt), 0f);
            Arm();
            Ring();
            OpenHud();
            return null;
        }

        // The yard's piles, wall and arch go: it's the slimes' way in. So do the trees that stand on it.
        private void Clear()
        {
            foreach (var p in Field.pieces)
            {
                p.left = 0;
                if (p.root != null) p.root.gameObject.SetActive(false);
            }
            foreach (Transform body in Field.transform)
            {
                if (body.name is "Boxes" or "Wall" or "Arch" or "Corners") body.gameObject.SetActive(false);
                if (body.name != "Far Trees") continue;
                foreach (Transform tree in body)
                {
                    var at = tree.position - origin;
                    for (int i = 0; i < set.rules.Mouths; i++)
                    {
                        var m = new Vector2(set.rules.MouthAt(i).x, set.rules.MouthAt(i).z);
                        if (Between(new Vector2(at.x, at.z), m * 0.3f, m * 1.12f) < 1.9f) tree.gameObject.SetActive(false);
                    }
                }
            }

            static float Between(Vector2 p, Vector2 a, Vector2 b)
            {
                float t = Mathf.Clamp01(Vector2.Dot(p - a, b - a) / (b - a).sqrMagnitude);
                return (p - Vector2.Lerp(a, b, t)).magnitude;
            }
        }

        // The weapon that's picked now, and its skills: the same for each, and none left from the one before.
        private void Arm()
        {
            Weapon?.Close();
            Weapon = TowerWeapon.Make(Loadout, this);
            Skills = set.skills ? new TowerSkills(set.skillRules, seed) : null;
            Skills?.Start(TowerLoadout.Element);
            Sim.Rail = Loadout == TowerWeapon.Arsenal ? Enumerable.Range(0, TowerSim.Supports).Select(Place.RailAt).ToArray() : null;
            if (settled) Weapon.Open();
            Leaves();
        }

        private bool settled;

        public override IEnumerator Settle()
        {
            yield return new WaitForSeconds(0.3f);
            settled = true;
            Weapon.Open();
            Place.Holds = true;
        }

        /// <summary>The ring was hit: the weapon and the element are fixed, the first wave comes.</summary>
        public void Begin()
        {
            if (Begun || Closed) return;
            Begun = true;
            TowerLoadout.Now = Loadout;
            if (ring != null) ring.SetActive(false);
            CloseSide();
            Shots = Hits = 0;
            calm = true;
            Sim.StartWave(1);
        }

        // ------------------------------------------------------------------------------------------------ where things are

        /// <summary>From the world into the rules' metres, and back.</summary>
        public Vector3 In(Vector3 world) => world - origin;
        public Vector3 Out(Vector3 at) => at + origin;
        /// <summary>A place near where the player starts, on the deck or on the ground: x to the right, y over the floor, z ahead (all around: towards the side they come from).</summary>
        public Vector3 Floor(Vector3 near) => origin + Vector3.up * (near.y + (Place != null && Place.Down ? 0f : set.rules.High)) + Way * new Vector3(near.x, 0f, near.z + StartsAt);
        /// <summary>The side they come from: what hangs ready for the hands goes along to it.</summary>
        public Quaternion Way { get; private set; } = Quaternion.identity;
        private bool Around => set.rules.Around;
        private float StartsAt => Around ? 0f : set.start;
        public float SharpTimes => Skills?.SharpTimes ?? 1f;
        public float WideMore => Skills?.WideMore ?? 0f;
        public float WideTimes => Skills?.WideTimes ?? 1f;
        public Transform Eyes => Head;
        public Unity.XR.CoreUtils.XROrigin Origin => Play.Origin;

        /// <summary>The first slime an attack hit: what the skills add to it. After: the number for that (Tower Sim's Following).</summary>
        public void Spark(Vector3 at, int lane, int after)
        {
            if (Skills == null) return;
            Sparks++;
            Skills.Hit(Sim, at, lane, after);
            Leaves();
        }

        // ------------------------------------------------------------------------------------------------ every frame

        public override void Tick()
        {
            if (Closed || Sim == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f || Menus.PauseMenu.IsPaused) return;
            Sim.KnightAt = TowerSim.Flat(In(Head.position));
            Sim.KnightLooks = TowerSim.Flat(Head.forward);
            // (An arc round the player, never through them.)
            if (Around) Way = Quaternion.RotateTowards(Way, Quaternion.Euler(0f, TowerRules.Bearing(Sim.Side), 0f), 110f * dt);
            if (settled && !Place.Falling) Weapon.Tick(dt);
            if (Sim.Now == Phase.Practice) Dummies();
            Sim.Carry(dt);
            points = Sim.Points;
            // (What the hits of this frame and the rules' own time made happen; hits from physics between two frames too.)
            sum = 0;
            for (int i = 0; i < Sim.Events.Count; i++) On(Sim.Events[i]);
            Sim.Events.Clear();
            if (sum > 0) Pop(Vector3.MoveTowards(Out(sumAt), Head.position, 0.8f), "+" + sum, sum > 25 ? Gold : Color.white, sum > 25 ? 1.3f : 1f);
            EarnXp();
            Crowd.Draw(dt);
            Boards();
            LateLeaves();
            if (Over) Finish();
        }

        private static readonly Color Gold = new(1f, 0.85f, 0.3f);
        private int sum, xpWas;
        private Vector3 sumAt;

        private void On(in TowerSim.Event e)
        {
            Crowd.React(e);
            if (Dunes != null) Dunes.React(e);
            switch (e.what)
            {
                case What.Open:
                    calm = false;
                    break;
                case What.Died:
                    if (e.value > 0f)
                    {
                        sum += (int)e.value;
                        sumAt = e.at + Vector3.up * 0.3f;
                    }
                    break;
                case What.Tell:
                    // (Up to the hit itself.)
                    if (!Sim.OnFoot && Sim.Slimes[e.index].post < TowerSim.Supports) Place.Warn(Sim.Slimes[e.index].post, e.value + (Around ? Sim.LeapOf(Sim.Slimes[e.index]) : 0f));
                    break;
                case What.Contact:
                    if (Around && !Sim.OnFoot) Place.Struck(e.at);
                    break;
                case What.SupportHurt:
                    Place.Hurt(e.index, Sim.Posts[e.index].hp / Sim.Posts[e.index].full);
                    Chips(e.index, e.value >= 15f);
                    break;
                case What.SupportCracked:
                    Chips(e.index, true);
                    break;
                case What.SupportBroke:
                    Place.Broke(e.index);
                    Chips(e.index, true);
                    if (!Around) Field.Puff(Place.FootOf(e.index), 3f);
                    break;
                case What.Fell:
                    Fall();
                    break;
                case What.KnightHurt:
                    Hurt(e);
                    break;
                case What.KnightBlocked:
                case What.BombBlocked:
                    Sound(Field.Set.bellSound, Out(e.at), 0.7f);
                    break;
                case What.WaveOn:
                    if (Begun) Say(Sim.Wave % 5 == 0 ? $"WAVE {Sim.Wave}: THE KING!" : $"WAVE {Sim.Wave}");
                    break;
                case What.WaveOff:
                    calm = true;
                    Say($"WAVE {Sim.Wave} CLEARED  +{(int)e.value}");
                    Sound(Field.Set.bellSound, Head.position + Head.forward * 2f, 0.6f);
                    if (Skills != null && Skills.WaveCleared(Sim.Wave)) Bloomed();
                    break;
            }
        }

        // What flies off a support as it's hit: wood while it stands, more of it for a big hit.
        private void Chips(int post, bool big)
        {
            var at = Place.FootOf(post);
            if (Around)
            {
                // (Under their feet: a knock and a cloud of snow at the wall, no smoke up through the deck.)
                var out_ = Sim.Posts[post].outward;
                Place.Powder.Blow(at, out_ * 1.6f, big ? 1.8f : 1f, big ? 14 : 5, big ? 0.42f : 0.26f);
                Field.Sound(One(Field.Set.Of(WinterRangeSettings.Stuff.Wood)?.sounds), at, big ? 0.9f : 0.55f, big ? 0.75f : 0.95f);
                return;
            }
            Field.Crumble(WinterRangeSettings.Stuff.Wood, new Bounds(at, Vector3.one * (big ? 0.8f : 0.35f)));
            if (big) Field.Puff(at + Vector3.up * 0.3f, 1.6f);
        }

        // One hit on the Knight on foot: their health here only. Nothing of it reaches the campaign's.
        private void Hurt(in TowerSim.Event e)
        {
            var from = Out(e.at);
            if (vignette == null) vignette = Object.FindAnyObjectByType<DamageVignette>();
            if (vignette != null) vignette.Show(e.value, from);
            Sound(One(Field.Set.knockSounds), Head.position + (from - Head.position).normalized * 0.4f, 0.9f);
        }

        private DamageVignette vignette;

        private void Fall()
        {
            CloseSide();
            calm = false;
            Sound(One(Field.Set.Of(WinterRangeSettings.Stuff.Wood)?.sounds), Head.position + Vector3.down * 1.5f, 1f);
            Say("THE TOWER FALLS!");
            Place.Fall(() =>
            {
                if (Closed) return;
                Weapon.Moved();
                OpenHud();
            }, () =>
            {
                if (Closed) return;
                Sim.Land(In(Head.position), Head.forward);
                Say("ON FOOT! THEY WANT YOU!");
            });
        }

        // Slimes to try the weapon on before the first wave: they stand about and do nothing.
        private float dummyAt;

        private void Dummies()
        {
            if (Begun || Time.time < dummyAt) return;
            dummyAt = Time.time + 1.2f;
            var spots = new[] { new Vector3(-2.2f, 0f, 6.4f), new Vector3(0.9f, 0f, 7.6f), new Vector3(3.1f, 0f, 6.2f), new Vector3(-0.8f, 0f, 9.2f) };
            for (int i = 0; i < spots.Length; i++)
            {
                bool there = false;
                foreach (var s in Sim.Slimes) there |= s.live && TowerSim.Flat(s.goal - spots[i]).sqrMagnitude < 0.6f;
                if (there) continue;
                Sim.Put(TowerKind.Hopper, i % 3, spots[i], pretend: true);
                return;
            }
        }

        private void EarnXp()
        {
            int now = Sim.Xp;
            if (now == xpWas) return;
            Skills?.Earn(now - xpWas);
            xpWas = now;
        }

        // Over: written down once, and the hands are the player's own again.
        private void Finish()
        {
            if (Closed) return;
            Closed = true;
            Place.Holds = false;
            if (Scored) Rank = TowerRecords.Note(Loadout, Sim.Points, Sim.Cleared);
            CloseSide();
            Weapon.Close();
            Debug.Log($"[Last Tower] {Loadout}, seed {seed}: {Line.Replace("\n", " / ")}; {Sim.Points} points, {Sim.Kills} beaten, {Sim.Merges} merges, {(cashed ? "cashed out" : "the Knight fell")}{(Tainted ? ", a test" : "")}");
        }

        public override void End()
        {
            Closed = true;
            if (Current == this) Current = null;
            if (Place != null) Place.Holds = false;
            Weapon?.Close();
            CloseSide();
            if (hud != null) hud.Close();
            if (Field != null) Field.Leave();
            base.End();
        }
    }
}
