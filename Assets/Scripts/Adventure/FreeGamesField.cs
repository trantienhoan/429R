using System.Collections.Generic;
using System.Linq;
using Game.Coins;
using Game.Combat;
using Game.Weapons;
using UnityEngine;

namespace Game.Adventure
{
    /// <summary>
    /// Gate 1's slime field (docs/429-Gate1-Winter-Range.md), the part both its games share: slimes pop up, hop between things
    /// that break, fly round the trees and puff up in the middle, for a minute. Hitting the ring in the middle starts it, so
    /// anyone can practise first as long as they like. A slime gives 10, a flying one 15, a giant caught puffing up 25; the bell
    /// on his hat, one hit through cover, or a present knocked off a slime's head, 5 more. Things alone give nothing. Nothing
    /// comes at the player. Medals (and Clover Coins) go by the slimes popped in a whole minute, not by the points.
    /// </summary>
    public abstract class SlimeFieldGame : YardGame, ICountsForMedal, ICoinGame
    {
        protected WinterField field;
        protected WinterRangeSettings Field => WinterRangeSettings.I;
        protected int tries, pops;

        private readonly List<RangeSlime> slimes = new();
        private readonly List<RangeMark> rings = new();
        private bool begun, fresh, closed;
        private float nextLook, unseen, begunAt;
        private RangeSlime second;
        private static readonly Color Plain = Color.white, Gold = new(1f, 0.85f, 0.3f);

        /// <summary>For the checks: seconds of the round, seconds of it with nobody in sight, the longest of those.</summary>
        public float PlayedSeconds { get; private set; }
        public float UnseenSeconds { get; private set; }
        public float LongestUnseen { get; private set; }
        public WinterField Place => field;
        public IReadOnlyList<RangeSlime> Slimes => slimes;
        public bool Begun => begun;
        /// <summary>Slimes popped in this round, however many points each gave.</summary>
        public int Pops => pops;
        /// <summary>The whole minute, and every slime popped in it once (a bell or a hit through cover gives points, not coins).</summary>
        public virtual CoinClaim? Claim => begun && Over ? CoinClaim.Range(CoinKind, ValidTargets, FullRound) : null;
        protected abstract CoinGame CoinKind { get; }
        /// <summary>What medals and coins count: each life of a slime once, popped with the bow or a hammer after the start.
        /// Not practice, things, a bell by itself, a present off a head, or a fist.</summary>
        public int ValidTargets => pops;
        /// <summary>The whole minute was played (not DONE, HOME or SWITCH before the bell).</summary>
        public bool FullRound => begun && PlayedSeconds >= RoundSeconds - 0.5f;
        protected virtual float RoundSeconds => Field.seconds;
        /// <summary>Nothing stands between the player and the middle, and no fresh boxes drop in there.</summary>
        protected virtual bool OpenField => false;
        /// <summary>Lives of slimes that could be seen in this round: the chances there were (for the playtest log).</summary>
        public int Chances { get; private set; }
        /// <summary>Presents knocked off heads in this round.</summary>
        public int BoxesOff { get; private set; }
        public virtual int MedalCount => FullRound ? ValidTargets : 0;

        // (Before the ring is hit there's no clock and no score; leaving then is just leaving.)
        public override bool Endless => false;
        public override bool Scored => begun;
        public override bool Over => base.Over;
        public override bool PlayedOut => FullRound && Over;
        public override string Line => begun ? points + " POINTS\n" + Aim : "Hit the ring in the middle to start.";
        protected override string Now => begun ? points + " POINTS" : "Hit the ring to start.";
        protected string Aim => $"HITS {pops} OF {Mathf.Max(tries, pops)}";

        // (With the Knight's Arsenal open there's more than one other: picked on the board.)
        public override AdventureSettings.Activity Switch => Arsenal.Open ? null :
            AdventureSettings.I.gates.For(A.gate).FirstOrDefault(a => a.id != A.id && WinterRangeSettings.IsRange(a.kind));

        protected override string Start()
        {
            if (Field == null) return "no " + WinterRangeSettings.ResourceName + " in Resources";
            var place = Floor(A.at, 40f, lamp: false, solid: true).transform;
            Put(A.at, 0f);
            field = WinterField.Make(place, Field, Head, OpenField);
            var ground = field.Dress.ground;
            if (ground != null) place.Find("Free Play Floor").GetComponent<MeshRenderer>().sharedMaterial = ground;
            foreach (Transform body in field.transform)
                if (body.GetComponentInChildren<BoxCollider>() != null) HitTarget.Make(body.gameObject, OnScenery);
            Ring(RangeMark.What.Start, new Vector3(0f, 1.35f, 4.6f), 0.9f);
            Fill();
            string wrong = Arm();
            if (wrong != null) return wrong;
            seconds = 0f;
            return null;
        }

        /// <summary>The slimes of the field, and what there is to practise on.</summary>
        protected virtual void Fill()
        {
            Ring(RangeMark.What.Ring, new Vector3(-1.35f, 1.7f, 6.6f), 0.6f);
            Ring(RangeMark.What.Ring, new Vector3(2.95f, 1.55f, 6f), 0.6f);
            for (int i = 0; i < Field.hoppers; i++) Take(RangeSlime.Make(field, RangeSlime.Kind.Hopper, i));
            for (int i = 0; i < Field.flyers; i++) Take(RangeSlime.Make(field, RangeSlime.Kind.Flyer, i));
            for (int i = 0; i < Field.giants; i++) Take(RangeSlime.Make(field, RangeSlime.Kind.Giant, i));
            second = Take(RangeSlime.Make(field, RangeSlime.Kind.Flyer, 1));
            second.Away(-1f);
            foreach (var s in slimes) if (s.What == RangeSlime.Kind.Giant) s.Away(-1f);
        }

        /// <summary>The minute has started: who comes later.</summary>
        protected virtual void Began()
        {
            foreach (var s in slimes) if (s.What == RangeSlime.Kind.Giant) s.Away(Field.giantAfter);
            second.Away(Field.secondFlyerAfter);
        }

        /// <summary>The bell rang, or it was left.</summary>
        protected bool Closed => closed;

        /// <summary>What the player throws or shoots with; what's wrong, or null.</summary>
        protected abstract string Arm();
        /// <summary>It's over, or left: the hands are the player's own again.</summary>
        protected virtual void Disarm() { }

        public override System.Collections.IEnumerator Settle()
        {
            yield return new WaitForSeconds(0.3f);
            Go(Board);
        }

        private Vector3 Board => A.at + new Vector3(-1.25f, 1.35f, 0.75f);

        /// <summary>One more slime of the field: it can be hit from now on.</summary>
        protected RangeSlime Take(RangeSlime s)
        {
            slimes.Add(s);
            if (s.Mark == null) return s;
            HitTarget.Make(s.Mark.gameObject, h => Struck(s.Mark, h.at, false, h.fist != null), s.What == RangeSlime.Kind.Flyer ? s.Mark.radius : 0f, Vector3.zero);
            field.marks.Add(s.Mark);
            if (s.Bell == null) return s;
            HitTarget.Make(s.Bell.gameObject, h => Struck(s.Bell, h.at, false, h.fist != null), s.Bell.radius, Vector3.zero);
            field.marks.Add(s.Bell);
            return s;
        }

        // Rings one in another, facing the player.
        private void Ring(RangeMark.What what, Vector3 at, float size)
        {
            var go = new GameObject(what == RangeMark.What.Start ? "Start Ring" : "Practice Ring");
            go.transform.SetParent(field.transform, false);
            go.transform.localPosition = at;
            for (int i = 0; i < Set.rings.Length; i++)
            {
                var ring = ModelLook.Make(Set.rings[i], go.transform, size * (1f - i / (float)Set.rings.Length));
                if (ring == null) continue;
                ring.enabled = false;
                ring.transform.localPosition = Vector3.back * (0.02f * i);
                ring.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            }
            go.AddComponent<BoxCollider>().size = new Vector3(size, size, 0.12f);
            var mark = go.AddComponent<RangeMark>();
            mark.what = what;
            mark.radius = size * 0.42f;
            HitTarget.Make(go, h => Struck(mark, h.at, false));
            field.marks.Add(mark);
            rings.Add(mark);
        }

        // ------------------------------------------------------------------------------------------------ hits

        // An arrow (or a fist) on a thing: it breaks. No points for that.
        private void OnScenery(HitTarget.Hit h)
        {
            if (closed) return;
            field.Hit(field.Nearest(h.at), h.at, h.way * 0.3f);
        }

        /// <summary>Something that counts was hit. Through: by way of a piece of cover. Hands: with a fist, which pops a slime
        /// but gives nothing here.</summary>
        protected virtual bool Struck(RangeMark m, Vector3 at, bool through, bool hands = false)
        {
            if (closed || m == null || !m.Open || (begun && Over)) return false;
            if (m.slime == null)
            {
                Shut(m, m.what == RangeMark.What.Start ? -1f : 1.4f);
                field.Sound(Set.hitSound, at, 0.8f);
                if (m.what == RangeMark.What.Start) Begin();
                return true;
            }
            var s = m.slime;
            if (!s.Out) return false;
            if (s.Boxed && m.what == RangeMark.What.Slime)
            {
                // The present on its head goes first: it's still there, and surprised.
                s.Unbox();
                if (!begun || hands) return true;
                BoxesOff++;
                points += Field.bonus;
                Pop(Vector3.MoveTowards(m.Middle, Head.position, 0.7f), "+" + Field.bonus, Plain);
                return true;
            }
            bool bell = m.what == RangeMark.What.Bell, puffing = s.WindingUp;
            int gives = puffing ? Field.windUpPop : s.What == RangeSlime.Kind.Flyer ? Field.flyingPop : Field.pop;
            if (bell || through) gives += Field.bonus;
            if (bell) field.Sound(Field.bellSound, at, 0.9f);
            var where = m.Middle;
            s.Pop(at);
            if (!begun || hands) return true;
            pops++;
            Give(gives, where + Vector3.up * 0.2f);
            return true;
        }

        /// <summary>Points, and their number where they were made.</summary>
        protected void Give(int gives, Vector3 at)
        {
            points += gives;
            Pop(at, "+" + gives, gives > Field.flyingPop ? Gold : Plain, gives > Field.flyingPop ? 1.3f : 1f);
        }

        private void Shut(RangeMark m, float back)
        {
            field.Puff(m.Middle, 1.2f);
            m.open = false;
            m.backAt = back < 0f ? -1f : Time.time + back;
            m.gameObject.SetActive(false);
        }

        /// <summary>A shot or a throw is gone and hit nothing that counts: the nearest slime has a laugh.</summary>
        protected void Missed(Vector3 at)
        {
            if (closed) return;
            RangeSlime best = null;
            float least = 6f * 6f;
            foreach (var s in slimes)
            {
                if (!s.Out || s.Mark == null) continue;
                float d = (s.Mark.Middle - at).sqrMagnitude;
                if (d >= least) continue;
                least = d;
                best = s;
            }
            if (best != null) best.Laugh(true);
        }

        /// <summary>The ring in the middle was hit: the minute starts (tests call it too).</summary>
        public void Begin()
        {
            if (begun || closed) return;
            begun = true;
            begunAt = Time.time;
            foreach (var r in rings) if (r.gameObject.activeSelf) Shut(r, -1f);
            foreach (var r in rings) r.backAt = -1f;
            seconds = RoundSeconds;
            tries = pops = points = Chances = BoxesOff = 0;
            foreach (var s in slimes) s.Counted = false;
            Go(Board);
            Began();
        }

        // ------------------------------------------------------------------------------------------------ every frame

        public override void Tick()
        {
            base.Tick();
            if (closed) return;
            if (Over)
            {
                Close();
                return;
            }
            foreach (var r in rings)
            {
                if (r.backAt < 0f || Time.time < r.backAt) continue;
                r.backAt = -1f;
                r.gameObject.SetActive(true);
                r.open = true;
            }
            Look();
            if (begun && !fresh && !OpenField && Time.time > begunAt + 15f && Left > 12f && field.Standing <= Field.freshPileShare && field.DropPile(Free)) fresh = true;
        }

        // Who can be seen, a few times a second; nobody for a moment: the nearest comes to the middle.
        private void Look()
        {
            float dt = Time.deltaTime;
            bool any = false;
            foreach (var s in slimes) any |= s.Out && s.Seen;
            if (begun)
            {
                PlayedSeconds += dt;
                if (!any) UnseenSeconds += dt;
            }
            unseen = any ? 0f : unseen + dt;
            if (begun) LongestUnseen = Mathf.Max(LongestUnseen, unseen);
            if (Time.time < nextLook) return;
            nextLook = Time.time + 0.1f;
            RangeSlime near = null;
            float least = float.MaxValue;
            foreach (var s in slimes)
            {
                s.Seen = s.Out && s.Mark != null && !field.Between(Head.position, s.Mark.Middle);
                if (begun && s.Seen && !s.Counted)
                {
                    s.Counted = true;
                    Chances++;
                }
                if (!s.Out || s.What == RangeSlime.Kind.Flyer) continue;
                float d = (s.transform.position - Head.position).sqrMagnitude;
                if (d >= least) continue;
                least = d;
                near = s;
            }
            if (unseen > Field.unseenMost && near != null) near.Call();
        }

        /// <summary>Nothing is in the air or hopping within this many metres of a spot.</summary>
        protected virtual bool Free(Vector3 at, float within)
        {
            foreach (var s in slimes) if (s.Out && s.Mark != null && (s.Mark.Middle - at).sqrMagnitude < within * within) return false;
            foreach (var a in LightArrow.Flying) if (a != null && (a.transform.position - at).sqrMagnitude < within * within * 4f) return false;
            return true;
        }

        private void Close()
        {
            if (closed) return;
            closed = true;
            foreach (var s in slimes) s.Laugh(false);
            Disarm();
        }

        public override void End()
        {
            closed = true;
            Disarm();
            if (field != null) field.Leave();
            base.End();
        }
    }

    /// <summary>Archery: one bow floats at the player's right, its arrows never run out.</summary>
    public class FieldBowGame : SlimeFieldGame
    {
        protected override CoinGame CoinKind => CoinGame.Archery;
        private readonly HashSet<LightArrow> flying = new();
        private float hitAt = -9f;
        private int scored;

        protected override string Arm()
        {
            if (Set.bow == null) return "no bow in the settings";
            var supply = field.gameObject.AddComponent<FreeSupply>();
            // One bow only (user 2026-12-26: "just give player 1 bow is enough"): let go, it falls and is back in its place.
            supply.most = 1;
            supply.lies = 1.5f;
            supply.Add(Set.bow, A.at + new Vector3(0.28f, 1.15f, 0.5f));
            return null;
        }

        public override void Tick()
        {
            base.Tick();
            if (pops != scored)
            {
                scored = pops;
                hitAt = Time.time;
            }
            foreach (var a in LightArrow.Flying)
                if (a != null && flying.Add(a) && Begun) tries++;
            foreach (var a in flying)
            {
                if (a != null && LightArrow.Flying.Contains(a)) continue;
                // (One a frame: down without a slime, somebody laughs.)
                if (a != null && Time.time - hitAt > 0.15f) Missed(a.transform.position);
                flying.Remove(a);
                break;
            }
        }
    }

    /// <summary>
    /// The Infinity Hammer: every squeeze of an empty hand is another hammer to throw.
    /// Five in a row (a trial, GPT 2026-12-29; Winter Range Settings, Hammer Row): the same hammers and points against five slimes
    /// in one line, sliding from side to side together, with nothing in between. A button on its own board changes to it and
    /// back; coming in anew it's always the field. A round of it counts for nothing. Either way one line in the log says how the
    /// round's throws went.
    /// </summary>
    public class FieldHammerGame : SlimeFieldGame
    {
        private const int InRow = 5;
        private static bool nextRow;

        protected override CoinGame CoinKind => CoinGame.Hammer;
        public RangeHammers Hammers { get; private set; }
        /// <summary>This try is five in a row.</summary>
        public bool Row { get; private set; }

        private readonly RangeSlime[] row = new RangeSlime[InRow];
        private readonly float[] backAt = new float[InRow];
        private float slideFrom;
        // The round's throws in the order they were thrown: when, and whether each popped a slime.
        private readonly List<(int id, float at)> threw = new();
        private readonly HashSet<int> hit = new(), done = new();
        private bool told;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => nextRow = false;

        protected override float RoundSeconds => Row ? Field.rowSeconds : base.RoundSeconds;
        public override string AgainLine => Row ? $"{Field.rowSeconds:0} SECONDS" : null;
        protected override bool OpenField => Row;
        public override bool Scored => !Row && base.Scored;
        public override string BestKey => Row ? A.id + ":row" : A.id;
        public override CoinClaim? Claim => Row ? null : base.Claim;
        public override int MedalCount => Row ? 0 : base.MedalCount;
        public override string Line => Begun && Field.hammerRow ? base.Line + "\nBEST STREAK " + Streak(out _) : base.Line;

        // (On the board beside the player, and on the results.)
        private string Other => Field == null || (!Field.hammerRow && !Row) ? null : Row ? "THE FIELD" : "FIVE IN A ROW";
        protected override string More => Other;
        public override string Extra => Other;
        public override void OnExtra() => nextRow = !Row;
        public override void OnAgain() => nextRow = Row;

        protected override void OnMore()
        {
            OnExtra();
            Play.Changed();
        }

        protected override string Start()
        {
            Row = nextRow && Field != null && Field.hammerRow;
            nextRow = false;
            return base.Start();
        }

        protected override void Fill()
        {
            if (!Row)
            {
                base.Fill();
                return;
            }
            slideFrom = Time.time;
            for (int i = 0; i < InRow; i++) row[i] = Take(RangeSlime.Make(field, RangeSlime.Kind.Hopper, i, 0f, true));
        }

        protected override void Began()
        {
            if (!Row) base.Began();
        }

        public override void Tick()
        {
            if (Row && !Closed) Slide();
            base.Tick();
            if (Begun && Over) Tell();
        }

        public override void End()
        {
            Tell();
            base.End();
        }

        // One line, one movement; a popped one's place is taken again a moment later.
        private void Slide()
        {
            float x = Field.rowSlide * Mathf.Sin((Time.time - slideFrom) / Field.rowSwing * 2f * Mathf.PI);
            for (int i = 0; i < InRow; i++)
            {
                var s = row[i];
                if (s == null) continue;
                if (s.Out) backAt[i] = Time.time + Field.rowBack;
                else if (Time.time >= backAt[i]) s.ComeAt(new Vector3((i - (InRow - 1) * 0.5f) * Field.rowApart, 0f, Field.rowFar));
                if (s.Out) s.Sway = Vector3.right * x;
            }
        }

        /// <summary>The most slimes popped by throws running, in the order they were thrown (one still in the air counts for neither).</summary>
        public int Streak(out int hits)
        {
            int best = 0, now = 0;
            hits = 0;
            foreach (var (id, _) in threw)
            {
                if (hit.Contains(id))
                {
                    hits++;
                    best = Mathf.Max(best, ++now);
                }
                else if (done.Contains(id)) now = 0;
            }
            return best;
        }

        // For the comparison of the two after a headset test: the player's log keeps it, nothing is sent anywhere.
        private void Tell()
        {
            if (told || !Begun || threw.Count == 0) return;
            told = true;
            var gaps = new List<float>();
            for (int i = 1; i < threw.Count; i++) gaps.Add(threw[i].at - threw[i - 1].at);
            gaps.Sort();
            int streak = Streak(out int hits);
            string between = gaps.Count == 0 ? "-" : $"{gaps[gaps.Count / 2]:0.00} s (quickest quarter {gaps[gaps.Count / 4]:0.00})";
            Debug.Log($"[Infinity Hammer] {(Row ? "five in a row" : "the field")}, {PlayedSeconds:0} s: {threw.Count} throws ({threw.Count / Mathf.Max(1f, PlayedSeconds) * 60f:0} a minute), " +
                      $"{hits} hits, longest streak {streak}, between two throws {between}, {points} points.");
        }

        protected override string Arm()
        {
            Hammers = RangeHammers.Make(field, Play.Origin, field.Set.hammerFlash);
            Hammers.Struck = (m, at, f) =>
            {
                // (A slime behind the present on its head still stands, but it was hit.)
                if (Begun && m.slime != null) hit.Add(f.attack);
                done.Add(f.attack);
                if (Struck(m, at, f.smashed) && m.slime != null) HitBuzz.Buzz(f.hand, 3f);
            };
            Hammers.Wasted = f =>
            {
                done.Add(f.attack);
                Missed(f.at);
            };
            Hammers.Threw = f =>
            {
                if (!Begun) return;
                tries++;
                threw.Add((f.attack, Time.time));
            };
            return null;
        }

        public override System.Collections.IEnumerator Settle()
        {
            yield return base.Settle();
            Hammers.Open();
        }

        protected override void Disarm()
        {
            if (Hammers == null) return;
            Hammers.Shut();
            Hammers.Sweep();
        }

        protected override bool Free(Vector3 at, float within) => Hammers.Flying == 0 && base.Free(at, within);
    }
}
