using System.Collections.Generic;
using Game.Coins;
using Game.Combat;
using Game.Locomotion;
using Game.Weapons;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Game.Adventure
{
    /// <summary>
    /// The Knight's Arsenal, gate 1's third game (plan/game/429-Knights-Arsenal-Game.md; the owner's yes: 2026-12-27): a minute on
    /// the slime field with a legendary sword and shield on loan. The player stands on one spot, and they come from every side and
    /// out of the sky (the owner, 2026-12-27: "in every direction, even sky"; till then only from the front).
    /// - Three small slimes side by side: one cut across. Three on top of each other: one cut from above; a cut across takes one
    ///   and the rest tumble down and laugh. In the sky three small flying ones side by side: one cut across.
    /// - Who isn't in view is heard, and a small gold arrow at the edge of the view points there. One that throws waits a moment
    ///   for the player to look.
    /// - A row, a tower, and from 8 seconds on a slime swells and lobs a slow snowball at the chest: the shield sends it back at
    ///   the one that threw it, and pushed forward as it lands (a bash) it goes back flat and fast, through everybody on its way.
    ///   A cut splits it. The first throws alone, all others from the middle of a row.
    /// - From 40 seconds on the giant throws a giant one: only the big shield (trigger held) sends that back, only a cut of the big
    ///   sword splits it. A flying slime crosses.
    /// - A ball that gets through bursts in front of the player: no health lost, nothing shakes, the slimes laugh.
    /// The blade a cut throws here is the game's own, not the Adventure's: a look moved here that goes through every slime. The
    /// sword and the shield are copies without their time limit, their wear and their candies, and are gone when the bell rings.
    /// The first balance pass (plan/game/429-Arsenal-Balance-Pass-1.md, 2026-12-27): a smaller plate on the lent shield, throws
    /// from early on, signs without words for the push and the trigger, and 25 for each small slime of a bash.
    /// </summary>
    public class FieldArsenalGame : SlimeFieldGame
    {
        /// <summary>Slimes that came together and go together.</summary>
        public class Lot
        {
            public readonly List<RangeSlime> of = new();
            public bool tower, throws, leaving, sky;
            public Vector3 at, from;
            /// <summary>Which way from the player's spot: degrees to the right of the field's front.</summary>
            public float way;
            public float till, waits;
            public int was;
            /// <summary>The one that throws, and what it's doing: 0 on its way, 1 swelling, 2 thrown, 3 all done.</summary>
            public RangeSlime thrower;
            public int phase;
            /// <summary>How far a row leans in to its thrower (0 to 1).</summary>
            public float lean;
        }

        protected override CoinGame CoinKind => CoinGame.Arsenal;

        /// <summary>For the checks (and the bot).</summary>
        public Lot Front { get; private set; }
        public Lot Back { get; private set; }
        public RangeSlime Giant { get; private set; }
        public RangeSlime Flyer { get; private set; }
        public ArsenalBall Ball { get; private set; }
        public SwordAirBlade Sword { get; private set; }
        public LegendaryGear Shield { get; private set; }
        public IReadOnlyList<ArsenalBlade> Blades => blades;
        public int BestCut { get; private set; }
        public int SentBack { get; private set; }
        public int Cuts { get; private set; }
        public int Thrown { get; private set; }
        public int Burst { get; private set; }
        public int Bashes { get; private set; }
        public int GiantLeft { get; private set; }
        /// <summary>Only this kind of group comes (tests): 0 both, 1 rows, 2 towers.</summary>
        public static int Only;

        private readonly List<RangeSlime> small = new(), high = new();
        private readonly List<ArsenalBlade> blades = new();
        private readonly List<GameObject> lentOut = new();
        private readonly List<Collider[]> solid = new();
        private FreeSupply supply;
        private ArmSwingMoveProvider swing;
        private LegendaryGear swordGear;
        private BoxCollider plate;
        private float nextFront, nextBack, nextGiant, nextFlyer;
        private int lots, sameKind, lastSpot = -1, flights, sinceSky;
        private bool lastTower, giantThrew;
        private float giantTurn, giantWaits, wound, yawWas, lost;
        private ArsenalPointer pointer;
        // The hand with the shield, since when, and how it's pushed (from the player's own spot).
        private IXRSelectInteractor pushedBy;
        private float pushedSince, tapped, ballAbout, firstPop, nextShow;
        private Vector3 pushWas, push;
        private ArsenalSigns signs;
        // Once done, nobody has to be shown again (till the game is started anew).
        private static bool knowsPush, knowsBig;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            knowsPush = knowsBig = false;
            Only = 0;
        }

        // Where a group stands (metres from the player's spot), and where it comes out from: behind the front pile on the left,
        // behind the wall on the right.
        private static readonly Vector3[] Spots = { new(-0.9f, 0f, 3.2f), new(0.9f, 0f, 3.2f), new(0f, 0f, 3.7f) };
        private static readonly Vector3 LeftDoor = new(-2.55f, 0f, 4.2f), RightDoor = new(2.45f, 0f, 4.75f);
        private static readonly Vector3[] GiantWay = { new(-4.3f, 0f, 8.8f), new(-3.0f, 0f, 7.3f), new(-1.5f, 0f, 6.5f), new(0f, 0f, 5.7f) };
        // Which ways they come from, degrees to the right of the front, and how often each was used. (On the ground not at the
        // front left: the board and the presents are there. The giant not where the wall is.)
        private static readonly float[] GroundWays = { 0f, 50f, 90f, 135f, 180f, 225f, 258f }, GiantWays = { 0f, 90f, 135f, 180f, 225f, 258f },
            SkyWays = { 0f, 45f, 90f, 135f, 180f, 225f, 270f, 315f };
        private readonly int[] groundCame = new int[GroundWays.Length], giantCame = new int[GiantWays.Length], skyCame = new int[SkyWays.Length];
        private const int Small = 8, High = 3, BladesKept = 3;
        private const float InSight = 42f;
        public static readonly Vector3 SwordPlace = new(0.44f, 0.76f, 0.4f), ShieldPlace = new(-0.62f, 0.9f, 0.34f);

        // ------------------------------------------------------------------------------------------------ what it says

        private string Counts => $"SLIMES {pops}   BEST CUT {BestCut}   SENT BACK {SentBack}";
        public override string Line => Begun ? points + " POINTS\n" + Counts : base.Line;

        // ------------------------------------------------------------------------------------------------ the start

        // (The groups are what there is to practise on.)
        protected override void Fill()
        {
            for (int i = 0; i < Small; i++) small.Add(Take(RangeSlime.Make(field, RangeSlime.Kind.Hopper, i, Field.smallSize, true)));
            for (int i = 0; i < High; i++) high.Add(Take(RangeSlime.Make(field, RangeSlime.Kind.Flyer, i, Field.skySize, true)));
            Giant = Take(RangeSlime.Make(field, RangeSlime.Kind.Giant, 0, 0f, true));
            Flyer = Take(RangeSlime.Make(field, RangeSlime.Kind.Flyer, 0, 0f, true));
            Ball = ArsenalBall.Make(field, Field.ballSize);
            nextFront = Time.time + 1f;
            nextBack = Time.time + 9f;
        }

        protected override string Arm()
        {
            if (Field.arsenalSword == null || Field.arsenalShield == null) return "no sword or shield in the settings";
            // Nobody walks by swinging a sword (and no blade is held back by it).
            swing = Object.FindAnyObjectByType<ArmSwingMoveProvider>(FindObjectsInactive.Include);
            if (swing != null) swing.TemporaryMode = ArmSwingMoveProvider.SwingMode.Off;
            supply = field.gameObject.AddComponent<FreeSupply>();
            supply.most = 1;
            supply.lies = 1.5f;
            supply.Made = Lent;
            // At the sides and low, so the field stays free: the sword by its blade's end down, its grip as high as the chest.
            supply.Add(Field.arsenalSword, A.at + SwordPlace, -90f);
            supply.Add(Field.arsenalShield, A.at + ShieldPlace, 55f);
            for (int i = 0; i < BladesKept; i++) blades.Add(ArsenalBlade.Make(field));
            signs = ArsenalSigns.Make(field, Field);
            pointer = ArsenalPointer.Make(field, Field);
            return null;
        }

        // A copy on loan: no time limit, no wear, no candies, nothing of the Adventure's own in it.
        private void Lent(GameObject go)
        {
            lentOut.RemoveAll(x => x == null);
            lentOut.Add(go);
            foreach (var d in go.GetComponentsInChildren<EnemyHitDamage>(true)) Object.DestroyImmediate(d);
            foreach (var f in go.GetComponentsInChildren<PlayMakerFSM>(true)) Object.DestroyImmediate(f);
            if (!go.TryGetComponent(out LegendaryGear gear)) return;
            gear.Lend(gear.IsShield ? Field.shieldBig : 0f);
            if (gear.IsShield)
            {
                Shield = gear;
                plate = gear.Plate;
                Trim(go.transform, plate, Field);
            }
            else if (go.TryGetComponent(out SwordAirBlade sword))
            {
                Sword = sword;
                swordGear = gear;
                sword.Lend(OnCut, Field.cutSpeed, Field.cutRest);
            }
            solid.Clear();
            foreach (var one in lentOut) if (one != null) solid.Add(System.Array.FindAll(one.GetComponentsInChildren<Collider>(true), c => !c.isTrigger));
            Pass();
        }

        // The plate smaller, what's seen and what stops a ball alike, about the grip; its handle stays as it was, so the hand
        // holds it as ever. (Once, on the copy: with the trigger held the whole thing grows by itself.)
        internal static void Trim(Transform whole, BoxCollider plate, WinterRangeSettings set)
        {
            if (plate == null || plate.transform.parent != whole) return;
            var grip = whole.TryGetComponent(out XRGrabInteractable grab) && grab.attachTransform != null ? whole.InverseTransformPoint(grab.attachTransform.position) : Vector3.zero;
            var t = plate.transform;
            Vector3 at = t.localPosition, big = t.localScale, box = Vector3.Scale(plate.size, big);
            // (Its thin side stays as thick as it is.)
            int thin = box.x <= box.y && box.x <= box.z ? 0 : box.y <= box.z ? 1 : 2;
            var share = Vector3.one * set.shieldSize;
            share[thin] = 1f;
            Vector3 to = grip + Vector3.Scale(at - grip, share) + Vector3.down * set.shieldLower, small = Vector3.Scale(big, share);
            foreach (Transform part in t)
            {
                if (!part.TryGetComponent(out MeshFilter _)) continue;
                var stays = at + Vector3.Scale(big, part.localPosition) - to;
                part.localPosition = new Vector3(stays.x / small.x, stays.y / small.y, stays.z / small.z);
                part.localScale = new Vector3(part.localScale.x / share.x, part.localScale.y / share.y, part.localScale.z / share.z);
            }
            t.localPosition = to;
            t.localScale = small;
        }

        // The sword goes past the shield instead of knocking on it. (Looked at every frame: a far grab, once done, makes a thing
        // solid again for everything.)
        private void Pass()
        {
            for (int i = 0; i < solid.Count; i++)
                for (int k = i + 1; k < solid.Count; k++)
                    foreach (var a in solid[i])
                        foreach (var b in solid[k])
                            if (a != null && b != null && !Physics.GetIgnoreCollision(a, b)) Physics.IgnoreCollision(a, b);
        }

        // The hands are the player's own again, for the board too.
        protected override void Disarm()
        {
            if (swing != null) swing.TemporaryMode = null;
            swing = null;
            if (supply != null) Object.Destroy(supply);
            supply = null;
            foreach (var go in lentOut)
            {
                if (go == null) continue;
                if (go.TryGetComponent(out XRGrabInteractable grab))
                {
                    if (grab.isSelected && grab.interactionManager != null) grab.interactionManager.CancelInteractableSelection((IXRSelectInteractable)grab);
                    field.Puff(grab.attachTransform != null ? grab.attachTransform.position : go.transform.position, 0.8f);
                }
                Object.Destroy(go);
            }
            lentOut.Clear();
            solid.Clear();
            Sword = null;
            Shield = swordGear = null;
            plate = null;
            pushedBy = null;
            if (signs != null) signs.Stop();
            if (pointer != null) pointer.Hide();
            foreach (var b in blades) if (b != null) b.Stop();
            if (Ball != null) Ball.Stop();
        }

        protected override void Began()
        {
            // (Whatever came to practise on: a minute begins with a row, then a tower.)
            BestCut = SentBack = Cuts = Thrown = Burst = Bashes = flights = lots = sameKind = 0;
            lastTower = giantThrew = false;
            sinceSky = 1;
            System.Array.Clear(groundCame, 0, groundCame.Length);
            System.Array.Clear(skyCame, 0, skyCame.Length);
            if (Front != null) Leave(Front);
            if (Back != null) Leave(Back);
            Ball.Stop();
            signs.Stop();
            nextFront = Time.time + 0.4f;
            nextBack = Time.time + Field.ballsFrom;
            nextGiant = Time.time + Field.giantFrom;
            nextFlyer = Time.time + Field.giantFrom + 3f;
        }

        // ------------------------------------------------------------------------------------------------ every frame

        public override void Tick()
        {
            base.Tick();
            if (Closed || field == null || Time.deltaTime <= 0f) return;
            Pass();
            Groups();
            if (Begun) Big();
            Guard();
            if (!Begun) Tap();
            signs.Move();
            Point();
            foreach (var b in blades) b.Move(Time.deltaTime, field, Meets);
        }

        private void Groups()
        {
            if (Front != null && !Tend(Front))
            {
                Front = null;
                nextFront = Mathf.Max(nextFront, Time.time + Field.groupGap);
            }
            // (The end of a ball's way has the player's eyes to itself: who's there stays, nobody new comes.)
            if (Front == null && Time.time >= nextFront && !(Ball.Coming && Ball.Left <= Field.quietBefore))
            {
                // (In front first, a row and then a tower not far from it. From then on anywhere.)
                int n = lots;
                bool sky = Skyward(n);
                bool tower = !sky && (Only == 2 || (Only == 0 && Tower()));
                if (sky) lots++;
                sinceSky = sky ? 0 : sinceSky + 1;
                // (Not far from one that throws, or from the giant: nobody has to look two ways at once. Seldom right behind.)
                bool near = Back != null && !Back.leaving, big = !near && Giant.Out;
                float round = near ? Back.way : big ? giantTurn : Looks, least = near || big ? 0f : 30f,
                    most = near ? 75f : big ? 100f : n > 1 && Random.value < 0.25f ? 180f : 120f;
                float way = !Around || n == 0 ? 0f : sky ? Way(SkyWays, skyCame, round, 0f, most, false) : Way(GroundWays, groundCame, round, least, most, true);
                Front = Come(3, tower, sky ? Vector3.zero : way == 0f ? Spots[Spot()] : new Vector3(0f, 0f, 3.2f), false, way, sky);
            }
            if (Back != null && !Tend(Back))
            {
                // (All of it popped: the pause starts here. Else it did when its throw was done.)
                if (Back.phase < 3) Rested();
                Back = null;
            }
            // (Once the giant is there, he throws; near the bell nobody starts.)
            bool may = Begun ? PlayedSeconds < Field.giantFrom - 3f && Thrown < Field.ballsMost : true;
            // (The pause is counted from the ball's end, also if all of them were popped while it flew.)
            if (may && Ball.Busy) Rested();
            if (Back != null || !may || Time.time < nextBack || Ball.Busy) return;
            // On the side the group in front leaves free: alone, or in the middle of a row (a bash takes them all). Only the
            // first is alone.
            float side = Front == null || Mathf.Abs(Front.at.x) < 0.1f ? Random.value < 0.5f ? -1f : 1f : Front.at.x > 0f ? -1f : 1f;
            bool alone = !Begun || flights == 0;
            var stands = new Vector3(side * (alone ? 0.75f : 0.7f), 0f, 5f);
            if (!Begun || !Around)
            {
                // (Practising: from the front, where the ring is.)
                if (Begun) flights++;
                Back = Come(alone ? 1 : 3, false, stands, true, 0f, false);
                return;
            }
            // The first near where the player looks, a row to the side, one out of the sky, a row from behind, and the sky again.
            bool above = SkyThrow && (Front == null || !Front.sky);
            // (With a group standing there already: not far from that one.)
            bool by = Front != null && !Front.leaving;
            float goes = above ? Way(SkyWays, skyCame, by ? Front.way : Looks, 0f, by ? 75f : alone ? 120f : 70f, false)
                : by ? Way(GroundWays, groundCame, Front.way, 0f, 95f, true)
                : Way(GroundWays, groundCame, Looks, flights == 0 ? 0f : flights == 1 ? 40f : 90f, flights == 0 ? 75f : flights == 1 ? 110f : 180f, true);
            flights++;
            Back = Come(alone ? 1 : 3, false, above ? Vector3.zero : goes == 0f ? stands : new Vector3(0f, 0f, 4.6f), true, goes, above);
        }

        // ------------------------------------------------------------------------------------------------ all around

        // (The tests' one kind of group comes from the front alone.)
        private bool Around => Field.allAround && Only == 0;
        private bool SkyThrow => flights > 0 && flights % 2 == 0;

        private static Vector3 Turned(Vector3 v, float way) => Quaternion.Euler(0f, way, 0f) * v;

        // Which way the player looks, degrees to the right of the field's front.
        private float Looks
        {
            get
            {
                var f = field.transform.InverseTransformDirection(Head.forward);
                return Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
            }
        }

        private bool InView(Vector3 at) => Vector3.Angle(Head.forward, at - Head.position) < InSight;

        // Three in the sky: about every third group, never two in a row, and not when the next that throws is up there.
        private bool Skyward(int n)
        {
            if (!Around || n < 2 || sinceSky < 1 || (Back != null && Back.sky)) return false;
            if (Begun && SkyThrow && Thrown < Field.ballsMost && nextBack - Time.time < Field.groupStays + 2f) return false;
            return sinceSky >= 3 || Random.value < 0.35f;
        }

        // The next way: one that's free and wasn't used much, this far from this one (degrees), and for the player rather back round
        // than on and on the same way round (there may be a cable).
        private float Way(float[] ways, int[] came, float round, float least, float most, bool ground)
        {
            float looks = Looks, good = float.MinValue;
            int best = 0;
            for (int i = 0; i < ways.Length; i++)
            {
                if (ground && Taken(ways[i])) continue;
                float turn = Mathf.DeltaAngle(looks, ways[i]), off = Mathf.Abs(Mathf.DeltaAngle(round, ways[i]));
                float mark = Random.value - came[i] * 0.8f - Mathf.Max(0f, Mathf.Abs(wound + turn) - 200f) / 60f;
                if (off < least || off > most) mark -= 3f + Mathf.Abs(off - Mathf.Clamp(off, least, most)) / 90f;
                if (mark <= good) continue;
                good = mark;
                best = i;
            }
            came[best]++;
            return ways[best];
        }

        // Somebody on the ground is there already.
        private bool Taken(float way)
        {
            foreach (var l in new[] { Front, Back }) if (l != null && !l.sky && Mathf.Abs(Mathf.DeltaAngle(way, l.way)) < 45f) return true;
            return Giant.Out && Mathf.Abs(Mathf.DeltaAngle(way, giantTurn)) < 45f;
        }

        // It begins to throw once the player has it in view, or after a moment (the arrow points there meanwhile).
        private bool Ready(ref float since, Vector3 at)
        {
            if (since <= 0f) since = Time.time;
            if (Around && !InView(at) && Time.time < since + Field.seenWithin) return false;
            since = 0f;
            return true;
        }

        // The arrow at the edge of the view: to a snowball or one about to throw, else, with nobody in view, to the nearest.
        private void Point()
        {
            float yaw = Mathf.Atan2(Play.Origin.transform.InverseTransformDirection(Head.forward).x, Play.Origin.transform.InverseTransformDirection(Head.forward).z) * Mathf.Rad2Deg;
            if (Mathf.Abs(Head.forward.y) < 0.9f)
            {
                wound += Mathf.DeltaAngle(yawWas, yaw);
                yawWas = yaw;
            }
            Vector3? to = null;
            bool throws = true;
            if (!Around || Over) to = null;
            else if (Ball.Coming) to = Ball.At;
            else if (Back != null && !Back.leaving && Back.phase < 2 && Back.thrower != null && Back.thrower.Out) to = Back.thrower.Mark.Middle;
            else if (Giant.Out && Giant.WindingUp) to = Giant.Mark.Middle;
            else
            {
                throws = false;
                float least = float.MaxValue;
                foreach (var s in Slimes)
                {
                    if (!s.Out || s.Mark == null) continue;
                    float off = Vector3.Angle(Head.forward, s.Mark.Middle - Head.position);
                    if (off >= least) continue;
                    least = off;
                    to = s.Mark.Middle;
                }
            }
            if (to.HasValue && InView(to.Value)) to = null;
            // (With nobody in view: only after a moment. Most have turned by then.)
            if (!to.HasValue || throws) lost = Time.time;
            if (Time.time < lost + 0.5f && !throws) to = null;
            pointer.Move(to, throws, Time.deltaTime);
        }

        // (Late, because the ones that throw waited to be seen: a shorter pause, so that all of the minute's snowballs come.)
        private void Rested()
        {
            float due = Field.ballsFrom + Thrown * (Field.giantFrom - Field.ballsFrom) / Mathf.Max(1, Field.ballsMost) - PlayedSeconds;
            nextBack = Mathf.Max(nextBack, Time.time + (Begun ? Mathf.Clamp(due, Mathf.Min(0.9f, Field.ballGap), Field.ballGap) : Field.giantGap));
        }

        // Rows and towers in turn, but never told: three of a kind at most.
        private bool Tower()
        {
            bool tower = lots == 0 ? false : lots == 1 ? true : Random.value < 0.5f;
            if (lots > 1 && tower == lastTower && ++sameKind >= 2) tower = !tower;
            if (tower != lastTower) sameKind = 0;
            lastTower = tower;
            lots++;
            return tower;
        }

        // (Before the start the middle is the ring's. Never before one that throws.)
        private int Spot()
        {
            if (Back != null && !Back.leaving) return lastSpot = Back.at.x > 0f ? 0 : 1;
            int most = Begun && PlayedSeconds < Field.giantFrom - 3f ? 3 : 2;
            int spot = Random.Range(0, most);
            if (spot == lastSpot) spot = (spot + 1) % most;
            return lastSpot = spot;
        }

        // At: as if it were the front, then turned to its way. (Those in the sky have their own place.)
        private Lot Come(int count, bool tower, Vector3 at, bool throws, float way, bool sky)
        {
            float off = Mathf.Abs(Mathf.DeltaAngle(Looks, way));
            // (Time to turn round for them.)
            var lot = new Lot { tower = tower, throws = throws, way = way, sky = sky, till = Time.time + 1f + Field.groupStays + (Around ? off / 180f * 1.5f : 0f) };
            bool left = at.x < 0f || (at.x == 0f && Random.value < 0.5f);
            var from = left ? LeftDoor : RightDoor;
            var eyes = field.transform.InverseTransformPoint(Head.position);
            // (Round the player's own spot, if they stepped off the middle.)
            var middle = way == 0f && !sky ? Vector3.zero : Vector3.ClampMagnitude(new Vector3(eyes.x, 0f, eyes.z), 1.2f);
            if (sky)
            {
                at = new Vector3(0f, eyes.y + Field.skyHigh, Field.skyFar);
                from = at + new Vector3(left ? -3.2f : 3.2f, 1.4f, 4f);
            }
            else if (way != 0f) from = at + new Vector3(left ? -0.5f : 0.5f, 0f, 1.4f);
            lot.at = middle + Turned(at, way);
            lot.from = middle + Turned(from, way);
            foreach (var s in sky ? high : small)
            {
                if (lot.of.Count == count) break;
                if (!s.Out) lot.of.Add(s);
            }
            lot.was = lot.of.Count;
            // (In a row the one that goes farthest goes first.)
            if (!tower && left) lot.of.Reverse();
            for (int i = 0; i < lot.of.Count; i++)
            {
                var s = lot.of[i];
                int order = tower || !left ? i : lot.of.Count - 1 - i;
                s.ComeAt(lot.from + Turned(new Vector3(0.12f * order, 0f, 0.1f * order), way));
                s.HopTo(Place(lot, i), true, 0.06f + 0.14f * order);
            }
            // (Out of the snow, where there's nothing to come out from. Behind the player's back they're heard.)
            if (way != 0f && !sky) field.Puff(field.transform.TransformPoint(lot.from), 1.6f);
            if (off > 75f && lot.of.Count > 0) lot.of[0].Laugh(false);
            if (throws && lot.of.Count > 0) lot.thrower = lot.of[lot.of.Count / 2];
            return lot;
        }

        private Vector3 Place(Lot l, int i) => l.tower
            ? l.at + Vector3.up * (i * Field.towerGap)
            : l.at + Turned(Vector3.right * ((i - (l.was - 1) * 0.5f) * (l.sky ? 0.38f * Field.skySize : Field.rowGap)), l.way);

        // One group's frame. False: there's nobody left of it.
        private bool Tend(Lot l)
        {
            int had = l.of.Count;
            l.of.RemoveAll(s => !s.Out);
            if (l.of.Count == 0) return false;
            if (l.leaving)
            {
                foreach (var s in l.of)
                {
                    if (s.Hopping) continue;
                    if (l.way != 0f && !l.sky) field.Puff(s.transform.position, 1f);
                    s.Away(-1f);
                }
                return true;
            }
            if (l.tower)
            {
                if (l.of.Count < had)
                {
                    // One went from under them (or over them): the rest tumble down, and laugh.
                    for (int i = 0; i < l.of.Count; i++) l.of[i].HopTo(Place(l, i), false);
                    l.of[l.of.Count - 1].Laugh(false);
                }
                float sway = Mathf.Sin(Time.time * 2.3f) * 0.045f;
                for (int i = 0; i < l.of.Count; i++) l.of[i].Sway = Turned(new Vector3(sway * i * (0.7f + 0.3f * i), 0f, 0f), l.way);
            }
            if (l.throws) return Throws(l);
            if (Time.time > l.till) Leave(l);
            return true;
        }

        private void Leave(Lot l)
        {
            if (l.leaving) return;
            l.leaving = true;
            if (l.of.Count > 0) l.of[0].Laugh(false);
            foreach (var s in l.of)
            {
                s.Sway = Vector3.zero;
                s.HopTo(l.from);
            }
        }

        // The group behind: its thrower swells, throws, and waits for what becomes of it.
        private bool Throws(Lot l)
        {
            bool there = l.thrower != null && l.thrower.Out && l.of.Contains(l.thrower);
            if (!there && l.phase < 2)
            {
                l.phase = 3;
                Rested();
            }
            // The others of a row lean in to the one that throws: they belong together.
            l.lean = Mathf.MoveTowards(l.lean, there && l.phase is 1 or 2 ? 1f : 0f, Time.deltaTime / 0.35f);
            if (there)
                foreach (var s in l.of)
                    if (s != l.thrower) s.Sway = Turned(new Vector3(Mathf.Sign(Turned(l.thrower.transform.localPosition - s.transform.localPosition, -l.way).x) * 0.1f, 0f, -0.05f), l.way) * Mathf.SmoothStep(0f, 1f, l.lean);
            switch (l.phase)
            {
                case 0:
                    if (l.thrower.Hopping || Ball.Busy || !Ready(ref l.waits, l.thrower.Mark.Middle)) break;
                    l.phase = 1;
                    var by = l.thrower;
                    // Till it's been done once: a little gold shield beside a row shows the push.
                    if (Begun && !knowsPush && l.of.Count > 1) signs.Push(by.Mark.Middle, ShieldSide, Field.swellSeconds);
                    l.thrower.Swell(Field.swellSeconds, mouth =>
                    {
                        if (l.leaving || Closed) return;
                        l.phase = 2;
                        Throw(by, mouth, false);
                    });
                    break;
                case 2:
                    if (Ball.Busy) break;
                    l.phase = 3;
                    l.till = Time.time + 0.7f;
                    Rested();
                    break;
                case 3:
                    if (Time.time > l.till || !there) Leave(l);
                    break;
            }
            return true;
        }

        // The giant and the flying one.
        private void Big()
        {
            if (!Giant.Out)
            {
                // (Not while a row still stands there: six slimes at most.)
                if (Time.time >= nextGiant && Left > 6f && Back == null)
                {
                    GiantLeft = Field.giantCuts;
                    giantTurn = Around ? Front != null && !Front.leaving ? Way(GiantWays, giantCame, Front.way, 0f, 100f, true) : Way(GiantWays, giantCame, Looks, 45f, 140f, true) : 0f;
                    giantWaits = 0f;
                    Giant.ComeAt(Turned(GiantWay[0], giantTurn));
                    for (int i = 1; i < GiantWay.Length; i++) Giant.HopTo(Turned(GiantWay[i], giantTurn));
                    nextGiant = float.MaxValue;
                }
                else if (nextGiant == float.MaxValue) nextGiant = Time.time + 2.5f;
            }
            // (Only as long as there's time for the ball to come and go back.)
            else if (!Giant.Hopping && !Giant.WindingUp && !Ball.Busy && Back == null && Time.time >= nextBack && Left > Field.swellSeconds + 0.4f + Field.ballSeconds * 1.1f + 1f && Ready(ref giantWaits, Giant.Mark.Middle))
            {
                nextBack = Time.time + Field.swellSeconds + 1.5f;
                // Till it's been done once: beside him, before his first ball, the trigger, and what it makes big.
                if (!giantThrew && !knowsBig) signs.Trigger(Giant.Mark.Middle, ShieldSide, Shield != null && Held(Shield.gameObject), Field.swellSeconds + 0.4f);
                Giant.Swell(Field.swellSeconds + 0.4f, mouth =>
                {
                    if (Closed) return;
                    Throw(Giant, mouth, true);
                    nextBack = Time.time + Field.ballSeconds + Field.giantGap;
                    giantThrew = true;
                });
            }
            if (Flyer.Out || Time.time < nextFlyer || Left < 5f) return;
            float side = Random.value < 0.5f ? -1f : 1f;
            // (Across where the player looks, and higher.)
            float over = Around ? Looks : 0f, up = Around ? 0.9f : 0f;
            Flyer.Cross(Turned(new Vector3(-3.4f * side, 1.9f + up, 4.7f), over), Turned(new Vector3(3.4f * side, 1.7f + up, 4.3f), over), 5.5f);
            nextFlyer = Time.time + 8.5f;
        }

        private void Throw(RangeSlime by, Vector3 from, bool giant)
        {
            Thrown++;
            field.Sound(Field.throwSound, from, Field.throwVolume, giant ? 0.8f : 1.1f);
            Ball.Throw(by, from, giant ? Field.giantBallSize : Field.ballSize, giant, Field.ballSeconds * (giant ? 1.1f : 1f), high.Contains(by) ? 0.1f : 0.45f);
        }

        // ------------------------------------------------------------------------------------------------ the snowball

        private Vector3 Chest => Head.position + Vector3.down * 0.35f;

        // The ball's frame: the shield's plate or the sword's own blade in its way, or it gets through.
        private void Guard()
        {
            float dt = Time.deltaTime;
            var ahead = Vector3.ProjectOnPlane(Head.forward, Vector3.up).normalized;
            bool held = Shield != null && plate != null && Held(Shield.gameObject);
            Feel(held, dt);
            Ball.Move(dt, Chest);
            if (Ball.Busy) ballAbout = Time.time;
            if (Ball.Coming)
            {
                var at = Ball.At;
                if (held && (plate.ClosestPoint(at) - at).sqrMagnitude < Ball.Radius * Ball.Radius)
                {
                    Landed();
                    return;
                }
                if (Sword != null && Held(Sword.gameObject) && Sword.TryGetComponent(out Rigidbody body) && body.GetPointVelocity(Sword.Tip).magnitude > 1.5f &&
                    Off(at, Sword.Root, Sword.Tip) < Ball.Radius + 0.05f && (!Ball.Big || swordGear.IsBig))
                {
                    if (Ball.Big) knowsBig = true;
                    Split(Vector3.Cross(Sword.Tip - Sword.Root, body.GetPointVelocity(Sword.Tip)));
                    Buzz();
                    return;
                }
                // (With the shield up it may come as near as that.)
                bool up = held && Vector3.Angle(plate.transform.TransformPoint(plate.center) - Chest, Ball.At - Chest) < 40f;
                if (Vector3.Distance(at, Chest) - Ball.Radius < (up ? 0.2f : 0.5f)) Through(at, ahead);
                return;
            }
            if (!Ball.Returning) return;
            // On its way back: whoever it touches is popped by it.
            foreach (var s in small) Knock(s);
            foreach (var s in high) Knock(s);
            Knock(Giant);
            Knock(Flyer);
        }

        // How fast the shield is pushed: the way of the hand that holds it, seen from the player's own spot. Not the plate's:
        // walking with the stick, turning the wrist and growing move that too, and so does being taken up.
        private void Feel(bool held, float dt)
        {
            var by = held && Shield.TryGetComponent(out XRGrabInteractable grab) ? grab.interactorsSelecting[0] : null;
            if (by == null)
            {
                pushedBy = null;
                push = Vector3.zero;
                return;
            }
            var now = Play.Origin.transform.InverseTransformPoint(by.transform.position);
            if (by != pushedBy)
            {
                pushedBy = by;
                pushedSince = Time.time;
                pushWas = now;
            }
            push = Time.time - pushedSince < 0.25f ? Vector3.zero : Vector3.Lerp(push, (now - pushWas) / dt, 1f - Mathf.Exp(-dt / 0.05f));
            pushWas = now;
        }

        /// <summary>How the shield is pushed now (metres a second, world).</summary>
        public Vector3 Pushed => pushedBy == null ? Vector3.zero : Play.Origin.transform.TransformDirection(push);

        // Which side the shield is on: the hand that has it, else the one without the sword, else where it hangs.
        private float ShieldSide => pushedBy is XRBaseInputInteractor hand ? hand.handedness == InteractorHandedness.Right ? 1f : -1f :
            Sword != null && Sword.Grab.interactorsSelecting.Count > 0 && Sword.Grab.interactorsSelecting[0] is XRBaseInputInteractor other && other.handedness == InteractorHandedness.Left ? 1f : -1f;

        // With nothing but the shield the ring is out of reach (it takes a cut): pushed hard at it, it's struck too. Meant for it:
        // the eyes and the plate on the ring, a push as long as a hand, no sword held, and no ball about or about to come.
        private void Tap()
        {
            RangeMark ring = null;
            foreach (var m in field.marks) if (m != null && m.what == RangeMark.What.Start && m.Open) ring = m;
            bool throwing = Back != null && !Back.leaving && Back.phase == 1;
            if (ring == null || pushedBy == null || throwing || Ball.Busy || Time.time < ballAbout + 0.8f || (Sword != null && Held(Sword.gameObject)))
            {
                tapped = 0f;
                nextShow = Mathf.Max(nextShow, Time.time + 1f);
                return;
            }
            // (Shown now and then, as nothing else says it.)
            if (Time.time > pushedSince + 2f && Time.time > nextShow && !signs.On)
            {
                nextShow = Time.time + 3.5f;
                signs.Push(ring.Middle, ShieldSide, 1.4f);
            }
            var way = (ring.Middle - plate.transform.TransformPoint(plate.center)).normalized;
            float fast = Vector3.Dot(Pushed, way);
            bool meant = Vector3.Angle(Head.forward, ring.Middle - Head.position) < 15f && Mathf.Abs(Vector3.Dot(Shield.Face, way)) > 0.9f;
            tapped = meant && fast >= Field.bashSpeed ? tapped + fast * Time.deltaTime : 0f;
            if (tapped < 0.12f) return;
            tapped = 0f;
            Struck(ring, ring.Middle, false);
        }

        // It gets through: it bursts before the player, and they laugh. Nothing is lost.
        private void Through(Vector3 at, Vector3 ahead)
        {
            Burst++;
            Ball.Stop();
            field.Crumble(field.Dress.blockStuff, new Bounds(at + ahead * 0.25f + Vector3.down * 0.15f, Vector3.one * (Ball.Radius * 1.4f)));
            foreach (var s in small) if (s.Out && (Back == null || s == Back.thrower)) s.Laugh(false);
            if (Ball.By != null) Ball.By.Laugh(false);
        }

        // On the shield: back to the one that threw it, if the plate faces there. A giant one needs the big shield.
        private void Landed()
        {
            var by = Ball.By;
            var from = Ball.At;
            Shield.Block(from);
            var to = by != null && by.Out ? by.Mark.Middle : Ball.From;
            var face = Shield.Face;
            var way = to - from;
            if (Vector3.Dot(face, way) < 0f) face = -face;
            float pushed = Vector3.Dot(Pushed, way.normalized);
            if ((Ball.Big && !Shield.IsBig) || Vector3.Angle(face, way) > Field.returnWithin)
            {
                Ball.Stop();
                field.Crumble(field.Dress.blockStuff, new Bounds(from, Vector3.one * (Ball.Radius * 1.4f)));
                if (by != null) by.Laugh(false);
                return;
            }
            bool bash = pushed >= Field.bashSpeed;
            SentBack++;
            if (bash) Bashes++;
            knowsPush |= bash;
            knowsBig |= Ball.Big;
            if (bash) signs.Stop();
            Ball.Return(to, bash);
        }

        private void Knock(RangeSlime s)
        {
            if (!s.Out || s.Mark == null || Ball.Hit.Contains(s)) return;
            float near = Ball.Radius + s.Mark.radius + (Ball.Bash ? 0.35f : 0f);
            if ((s.Mark.Middle - Ball.At).sqrMagnitude > near * near) return;
            Ball.Hit.Add(s);
            bool own = s == Ball.By;
            if (s == Giant && !own && --GiantLeft > 0)
            {
                Giant.Wince();
                return;
            }
            // Bashed, every small one it takes gives as much as the one that threw. (They're gone at once, but heard in turn.)
            bool row = Ball.Bash && s != Giant && s != Flyer;
            if (Ball.Hit.Count == 1) firstPop = Time.time;
            float heard = Ball.Bash ? Mathf.Max(0f, firstPop + (Ball.Hit.Count - 1) * Field.popAfterPop - Time.time) : 0f;
            Kill(s, own || row || s == Giant ? Field.windUpPop : Worth(s) + (Ball.Hit.Count > 1 ? Field.bonus : 0), heard);
            if (own && !Ball.Bash) Ball.Break(field);
        }

        // Cut in two: a few points, and no slime for the medal.
        private void Split(Vector3 across)
        {
            var at = Ball.At;
            Ball.Split(field, across);
            if (Begun) Give(Field.bonus, at + Vector3.up * 0.2f);
        }

        // ------------------------------------------------------------------------------------------------ the cut

        private int Worth(RangeSlime s) => s == Giant ? Field.windUpPop : s.What == RangeSlime.Kind.Flyer ? Field.flyingPop : Field.pop;

        private void Kill(RangeSlime s, int gives, float heard = 0f)
        {
            var at = s.Mark.Middle;
            s.Pop(at, heard);
            if (!Begun || Over) return;
            pops++;
            Give(gives, at + Vector3.up * 0.2f);
        }

        // A hard swing of the lent sword. Only towards the front: not the drawing back, and not the lifting before a cut from above.
        private bool OnCut(SwordAirBlade.Cut c)
        {
            if (Closed || (Begun && Over) || field == null) return false;
            var way = c.velocity.normalized;
            var look = Head.forward;
            // (Looking up at those in the sky, a cut straight ahead is as good.)
            if (Mathf.Max(Vector3.Dot(way, look), Vector3.Dot(way, Vector3.ProjectOnPlane(look, Vector3.up).normalized)) < Field.cutFacing || way.y > 0.6f) return false;
            // (Once the tip is before the player: from above it starts behind the head.)
            if (Vector3.Dot(c.tip - Head.position, Vector3.ProjectOnPlane(look, Vector3.up).normalized) < 0.3f) return false;
            Vector3 Lies(Vector3 d)
            {
                // The line the cut leaves in the air, seen along its flight: the way the tip goes, or the plane the blade sweeps
                // (a cut from above starts straight at the front). Whichever says it more clearly.
                var goes = Vector3.ProjectOnPlane(way, d);
                var sweeps = Vector3.Cross(Vector3.Cross(c.blade.normalized, way), d);
                var side = goes.sqrMagnitude >= sweeps.sqrMagnitude ? goes : sweeps;
                if (side.magnitude < 0.3f) side = Vector3.ProjectOnPlane(c.edge, d);
                return side.sqrMagnitude > 0.001f ? side.normalized : Vector3.Cross(Vector3.up, d).normalized;
            }
            var level = Vector3.ProjectOnPlane(look, Vector3.up).normalized;
            bool across = Mathf.Abs(Lies(level).y) < 0.7f;
            var to = Aim(c.tip, across);
            Vector3 d;
            if (to.HasValue) d = (to.Value - c.tip).normalized;
            else d = Quaternion.AngleAxis(Mathf.Clamp(Mathf.Asin(Mathf.Clamp(look.y, -1f, 1f)) * Mathf.Rad2Deg, -25f, Field.allAround ? 55f : 20f), Vector3.Cross(level, Vector3.up)) * level;
            ArsenalBlade blade = blades[0];
            foreach (var b in blades) if (!b.On) blade = b;
            Cuts++;
            blade.AtRing = to.HasValue && atRing;
            blade.Throw(c.tip, d, Lies(d), Field.bladeHalf * (c.big ? Field.bladeBig : 1f), c.big, Sword.Glow, Field);
            return true;
        }

        private bool atRing;

        // What the player looks at: a ball that's near, else the group (or the giant, the flying one, the ring) nearest to the
        // middle of their view, to the side. Null: nothing there.
        private Vector3? Aim(Vector3 from, bool across)
        {
            var eyes = Head.position;
            var look = Vector3.ProjectOnPlane(Head.forward, Vector3.up);
            float Rise(Vector3 to) => Mathf.Asin(Mathf.Clamp(to.normalized.y, -1f, 1f)) * Mathf.Rad2Deg;
            float rise = Rise(Head.forward);
            // (Up or down counts from 25 degrees on: that tells those in the sky from those under them.)
            float Side(Vector3 at) => Vector3.Angle(look, Vector3.ProjectOnPlane(at - eyes, Vector3.up)) + (Field.allAround ? Mathf.Max(0f, Mathf.Abs(Rise(at - eyes) - rise) - 25f) : 0f);
            Vector3 best = default;
            float least = Field.bladeTurn;
            atRing = false;
            void Try(Vector3 at, float more = 0f)
            {
                float off = Side(at) + more;
                if (off >= least) return;
                least = off;
                best = at;
                atRing = false;
            }
            if (Ball.Coming && (Ball.At - eyes).magnitude < 3.4f && Side(Ball.At) < Field.bladeTurn + 10f)
                return Ball.Ahead((Ball.At - from).magnitude / (Field.bladeSpeed + 2f));
            foreach (var l in new[] { Front, Back })
            {
                if (l == null || l.of.Count == 0) continue;
                Vector3 middle = Vector3.zero;
                int n = 0;
                foreach (var s in l.of)
                {
                    if (!s.Out) continue;
                    middle += s.Mark.Middle;
                    n++;
                }
                if (n == 0) continue;
                middle /= n;
                // Across a row, or down a tower: its middle. The wrong way: only one of them.
                if (across == !l.tower || n == 1) Try(middle);
                else if (l.tower) Try(l.of[n / 2].Mark.Middle);
                else foreach (var s in l.of) if (s.Out) Try(s.Mark.Middle);
            }
            if (Giant.Out) Try(Giant.Mark.Middle, 4f);
            if (Flyer.Out) Try(Flyer.Mark.Middle + Flyer.Going * ((Flyer.Mark.Middle - from).magnitude / Field.bladeSpeed));
            if (!Begun)
                foreach (var m in field.marks)
                {
                    if (m == null || m.what != RangeMark.What.Start || !m.Open || Side(m.Middle) >= least) continue;
                    Try(m.Middle);
                    atRing = true;
                }
            return least < Field.bladeTurn ? best : (Vector3?)null;
        }

        /// <summary>What a blade meets between here and here along its flight; false: it stops there.</summary>
        private bool Meets(ArsenalBlade b, float step)
        {
            if (Ball.Coming && b.Touches(Ball.At, Ball.Radius, step) && !b.Did(Ball))
            {
                if (Ball.Big && !b.Big)
                {
                    field.Puff(Ball.At, 1f);
                    return false;
                }
                if (Ball.Big) knowsBig = true;
                Split(Vector3.Cross(b.Side, b.Way));
                Buzz();
            }
            foreach (var m in field.marks)
            {
                if (m == null || !m.Open || m.what == RangeMark.What.Bell || !b.Touches(m.Middle, m.radius, step) || b.Did(m)) continue;
                if (m.slime == null)
                {
                    // (Only a cut meant for it starts the minute, not one that flies on from a slime.)
                    if (!b.AtRing) continue;
                    Struck(m, m.Middle, false);
                    Buzz();
                    continue;
                }
                var s = m.slime;
                if (!s.Out) continue;
                if (b.Count == 0) Buzz();
                if (s == Giant && !b.Big && --GiantLeft > 0)
                {
                    s.Wince();
                    field.Puff(b.Near(m.Middle), 1.2f);
                    return false;
                }
                b.Count++;
                Kill(s, Worth(s) + (b.Count > 1 ? Field.bonus : 0));
                if (Begun) BestCut = Mathf.Max(BestCut, b.Count);
            }
            return true;
        }

        // (A fist, or the sword thrown at them: the giant takes that as one small cut.)
        protected override bool Struck(RangeMark m, Vector3 at, bool through, bool hands = false)
        {
            if (m != null && m.slime == Giant && Giant.Out && !Closed && !(Begun && Over) && --GiantLeft > 0)
            {
                Giant.Wince();
                return true;
            }
            return base.Struck(m, at, through, hands);
        }

        private void Buzz()
        {
            if (Sword == null) return;
            foreach (var by in Sword.Grab.interactorsSelecting)
                if (by is XRBaseInputInteractor hand) HitBuzz.Buzz(hand, 3f);
        }

        private static bool Held(GameObject go) => go.TryGetComponent(out XRGrabInteractable grab) && grab.isSelected;

        private static float Off(Vector3 p, Vector3 a, Vector3 b)
        {
            var way = b - a;
            float t = Mathf.Clamp01(Vector3.Dot(p - a, way) / Mathf.Max(0.0001f, way.sqrMagnitude));
            return Vector3.Distance(p, a + way * t);
        }
    }

    /// <summary>
    /// The crescent a cut throws in the Knight's Arsenal: only a look moved along its flight, one line across the cut. It asks the
    /// game what it met; it goes through slimes and through one thing of the field after another, as long as they break.
    /// </summary>
    public class ArsenalBlade : MonoBehaviour
    {
        private const int Points = 13;
        private LineRenderer line;
        private float half, since, life, speed, thick, wide;
        private readonly HashSet<object> did = new();

        public bool On { get; private set; }
        public bool Big { get; private set; }
        /// <summary>It was aimed at the ring that starts the minute.</summary>
        public bool AtRing { get; set; }
        /// <summary>Slimes this cut popped.</summary>
        public int Count { get; set; }
        public Vector3 At { get; private set; }
        public Vector3 Way { get; private set; }
        /// <summary>Along its line.</summary>
        public Vector3 Side { get; private set; }

        public static ArsenalBlade Make(WinterField field)
        {
            var go = new GameObject("Arsenal Blade");
            go.transform.SetParent(field.transform, false);
            var b = go.AddComponent<ArsenalBlade>();
            b.line = go.AddComponent<LineRenderer>();
            b.line.useWorldSpace = false;
            b.line.positionCount = Points;
            b.line.widthCurve = new AnimationCurve(new Keyframe(0f, 0.1f), new Keyframe(0.5f, 1f), new Keyframe(1f, 0.1f));
            b.line.numCapVertices = 3;
            b.line.numCornerVertices = 2;
            b.line.alignment = LineAlignment.View;
            b.line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            b.line.receiveShadows = false;
            go.SetActive(false);
            return b;
        }

        /// <summary>Far: how many metres it goes (0: as set for this game).</summary>
        public void Throw(Vector3 at, Vector3 way, Vector3 side, float half, bool big, Material glow, WinterRangeSettings set, float far = 0f)
        {
            did.Clear();
            Count = 0;
            On = true;
            Big = big;
            At = at;
            Way = way.normalized;
            Side = Vector3.ProjectOnPlane(side, Way).normalized;
            this.half = half;
            (speed, life, thick) = (set.bladeSpeed, far > 0f ? far / Mathf.Max(1f, set.bladeSpeed) : set.bladeSeconds, set.bladeThick * (big ? set.bladeBig : 1f));
            since = 0f;
            wide = (big ? 1.6f : 1f) * 0.14f;
            float r = half / Mathf.Sin(70f * Mathf.Deg2Rad);
            for (int i = 0; i < Points; i++)
            {
                float a = Mathf.Lerp(-70f, 70f, i / (Points - 1f)) * Mathf.Deg2Rad;
                line.SetPosition(i, new Vector3(Mathf.Sin(a) * r, 0f, (Mathf.Cos(a) - 0.6f) * r * 0.55f));
            }
            if (glow != null) line.sharedMaterial = glow;
            transform.SetPositionAndRotation(At, Quaternion.LookRotation(Way, Vector3.Cross(Way, Side)));
            Fade();
            gameObject.SetActive(true);
        }

        public void Stop()
        {
            On = false;
            gameObject.SetActive(false);
        }

        /// <summary>It meets a ball of this size in the next step (metres) of its flight.</summary>
        public bool Touches(Vector3 middle, float radius, float step)
        {
            var to = middle - At;
            float along = Vector3.Dot(to, Way);
            if (along < -radius || along > step + radius) return false;
            var off = to - Way * along;
            off -= Side * Mathf.Clamp(Vector3.Dot(off, Side), -half, half);
            return off.sqrMagnitude < (radius + thick) * (radius + thick);
        }

        /// <summary>The spot of it nearest to there.</summary>
        public Vector3 Near(Vector3 p) => At + Side * Mathf.Clamp(Vector3.Dot(p - At, Side), -half, half);

        /// <summary>It has met this already (each thing once a cut).</summary>
        public bool Did(object what) => !did.Add(what);

        public void Move(float dt, WinterField field, System.Func<ArsenalBlade, float, bool> meets)
        {
            if (!On) return;
            float step = speed * dt;
            // (Something of the field in its way: it breaks and the cut goes on, or it holds and that was it.)
            var piece = field.OnTheWay(At, Way, step, 0.12f, out float along);
            if (piece != null && !Did(piece) && !field.Hit(piece, At + Way * along, Way * speed))
            {
                Stop();
                return;
            }
            if (!meets(this, step) || (since += dt) >= life)
            {
                Stop();
                return;
            }
            At += Way * step;
            if (At.y < field.transform.position.y)
            {
                // Into the snow.
                field.Puff(At, 1f);
                Stop();
                return;
            }
            transform.position = At;
            Fade();
        }

        private void Fade()
        {
            float left = Mathf.Clamp01((life - since) / (life * 0.35f));
            line.widthMultiplier = wide * (0.5f + 0.5f * left);
            line.startColor = line.endColor = new Color(1f, 1f, 1f, left);
        }
    }

    /// <summary>
    /// The one snowball of the Knight's Arsenal (at Halloween what slimes toss there): a slow arc at the chest, back off the shield,
    /// or in two halves. A look moved here; the game says what it meets.
    /// </summary>
    public class ArsenalBall : MonoBehaviour
    {
        private Transform whole;
        private readonly Transform[] halves = new Transform[2];
        private readonly Vector3[] goes = new Vector3[2];
        private float made, t, seconds, high, splitAt = -1f, past;
        private Vector3 to, spin;
        private WinterField field;

        public bool Coming { get; private set; }
        public bool Returning { get; private set; }
        public bool Busy => Coming || Returning;
        public bool Big { get; private set; }
        public bool Bash { get; private set; }
        public float Radius { get; private set; }
        public RangeSlime By { get; private set; }
        public Vector3 From { get; private set; }
        public Vector3 At => whole.position;
        /// <summary>Whom it hit on its way back.</summary>
        public readonly HashSet<RangeSlime> Hit = new();

        public static ArsenalBall Make(WinterField field, float size)
        {
            var go = new GameObject("Arsenal Ball");
            go.transform.SetParent(field.transform, false);
            var b = go.AddComponent<ArsenalBall>();
            b.field = field;
            b.made = size;
            b.whole = b.Look("Ball", size);
            b.halves[0] = b.Look("Half", size);
            b.halves[1] = b.Look("Half", size);
            return b;
        }

        private Transform Look(string name, float size)
        {
            var t = new GameObject(name).transform;
            t.SetParent(transform, false);
            if (field.Dress.ball != null)
            {
                var look = ModelLook.Make(field.Dress.ball, t, size);
                if (look != null) look.enabled = false;
            }
            t.gameObject.SetActive(false);
            return t;
        }

        public void Throw(RangeSlime by, Vector3 from, float size, bool big, float takes, float arc = 0.45f)
        {
            Stop();
            By = by;
            From = from;
            Big = big;
            Bash = false;
            Radius = size * 0.5f;
            seconds = takes;
            high = arc;
            t = 0f;
            Hit.Clear();
            spin = new Vector3(Random.Range(-160f, -90f), Random.Range(-40f, 40f), 0f);
            whole.localScale = Vector3.one * (size / made);
            whole.position = from;
            whole.gameObject.SetActive(true);
            Coming = true;
        }

        private Vector3 On(float k) => Vector3.LerpUnclamped(From, to, k) + Vector3.up * (high * 4f * k * (1f - k));

        /// <summary>Seconds till it's there (0: it isn't coming).</summary>
        public float Left => Coming ? Mathf.Max(0f, (1f - t) * seconds) : 0f;

        /// <summary>Where it will be this many seconds from now.</summary>
        public Vector3 Ahead(float after) => On(Mathf.Min(1f, t + after / seconds));

        public void Move(float dt, Vector3 chest)
        {
            Halves(dt);
            if (!Busy) return;
            // (It goes for the chest, wherever that is by now.)
            if (Coming) to = chest;
            t += dt / seconds;
            whole.position = On(t);
            whole.Rotate(spin * dt, Space.World);
            if (Returning && t >= 1f + past) Break(field);
        }

        /// <summary>Back it goes: in an arc at the one that threw it, or, bashed, flat and fast and on past them.</summary>
        public void Return(Vector3 there, bool bash)
        {
            Coming = false;
            Returning = true;
            Bash = bash;
            From = whole.position;
            to = there;
            float far = Mathf.Max(0.5f, Vector3.Distance(From, to));
            seconds = far / (bash ? 12f : 7f);
            high = bash ? 0f : 0.5f;
            past = bash ? 1.2f / far : 0f;
            t = 0f;
            spin *= bash ? -4f : -2f;
        }

        /// <summary>Gone to pieces where it is.</summary>
        public void Break(WinterField on)
        {
            if (!Busy) return;
            on.Crumble(on.Dress.blockStuff, new Bounds(At, Vector3.one * (Radius * 1.4f)));
            Stop();
        }

        /// <summary>In two: a half to each side of the cut.</summary>
        public void Split(WinterField on, Vector3 across)
        {
            across = across.sqrMagnitude > 0.0001f ? across.normalized : Vector3.up;
            on.Crumble(on.Dress.blockStuff, new Bounds(At, Vector3.one * (Radius * 1.2f)));
            var away = Vector3.ProjectOnPlane(At - on.Head.position, Vector3.up).normalized;
            for (int i = 0; i < 2; i++)
            {
                var side = across * (i == 0 ? 1f : -1f);
                halves[i].rotation = Quaternion.FromToRotation(Vector3.right, side);
                halves[i].localScale = new Vector3(0.5f, 1f, 1f) * (whole.localScale.x);
                halves[i].position = At + side * (Radius * 0.6f);
                halves[i].gameObject.SetActive(true);
                goes[i] = side * 1.3f + Vector3.up * 0.6f + away * 0.5f;
            }
            splitAt = Time.time;
            Stop();
        }

        private void Halves(float dt)
        {
            if (splitAt < 0f) return;
            bool over = Time.time - splitAt > 0.8f;
            for (int i = 0; i < 2; i++)
            {
                goes[i] += Physics.gravity * (0.7f * dt);
                halves[i].position += goes[i] * dt;
                bool down = halves[i].position.y < field.transform.position.y + 0.08f;
                if (!halves[i].gameObject.activeSelf || !(over || down)) continue;
                field.Puff(halves[i].position, 0.8f);
                halves[i].gameObject.SetActive(false);
            }
            if (over) splitAt = -1f;
        }

        public void Stop()
        {
            Coming = Returning = false;
            if (whole != null) whole.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// What the Knight's Arsenal shows without words, till the player has done it once: a little gold shield that nudges at a row
    /// twice (push it as the ball lands), and beside the giant a controller whose trigger flashes under a gold shield or sword that
    /// grows (hold it). Only looks, beside the one they're about, never before the player's eyes.
    /// </summary>
    public class ArsenalSigns : MonoBehaviour
    {
        private enum Show { Nothing, Push, Trigger }

        private Transform shield, sword, pad;
        private Renderer trigger, lit;
        private Material gold;
        private readonly LineRenderer[] arrows = new LineRenderer[2];
        private static readonly Color Gold = new(1f, 0.82f, 0.25f);
        private WinterField field;
        private Show now;
        private Transform big;
        private Vector3 from, to;
        private float since, lasts, side;

        public bool On => now != Show.Nothing;

        public static ArsenalSigns Make(WinterField field, WinterRangeSettings set)
        {
            var go = new GameObject("Arsenal Signs");
            go.transform.SetParent(field.transform, false);
            var s = go.AddComponent<ArsenalSigns>();
            s.field = field;
            // (Gold that shines by itself: the field is dark.)
            if (set.signGold != null)
            {
                s.gold = new Material(set.signGold) { name = "Sign Gold", globalIlluminationFlags = MaterialGlobalIlluminationFlags.None };
                s.gold.EnableKeyword("_EMISSION");
                s.gold.SetColor("_EmissionColor", new Color(0.9f, 0.5f, 0.06f));
            }
            s.shield = s.Look(set.arsenalShield, 0.4f, true);
            s.sword = s.Look(set.arsenalSword, 0.7f, true);
            s.pad = s.Look(set.signController, 0.62f, false);
            foreach (var r in s.pad.GetComponentsInChildren<Renderer>(true)) if (r.name.Contains("Trigger")) s.trigger = r;
            if (s.trigger != null)
            {
                s.lit = Instantiate(s.trigger.gameObject, s.trigger.transform.parent).GetComponent<Renderer>();
                s.Gild(s.lit);
                // (A little bigger, so it's seen from here.)
                var middle = s.lit.bounds.center;
                s.lit.transform.localScale *= 1.5f;
                s.lit.transform.position += middle - s.lit.bounds.center;
            }
            var white = new MaterialPropertyBlock();
            white.SetColor("_BaseColor", Color.white);
            var line = set.arsenalSword != null && set.arsenalSword.TryGetComponent(out SwordAirBlade blade) ? blade.Glow : null;
            for (int i = 0; i < s.arrows.Length; i++)
            {
                var a = new GameObject("Chevron").AddComponent<LineRenderer>();
                a.transform.SetParent(go.transform, false);
                a.useWorldSpace = true;
                a.positionCount = 3;
                a.widthMultiplier = 0.045f;
                a.numCapVertices = 2;
                a.numCornerVertices = 2;
                a.sharedMaterial = line;
                a.SetPropertyBlock(white);
                a.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                a.receiveShadows = false;
                s.arrows[i] = a;
            }
            s.Stop();
            return s;
        }

        private Transform Look(GameObject of, float size, bool golden)
        {
            var hold = new GameObject("Sign").transform;
            hold.SetParent(transform, false);
            var look = ModelLook.Make(of, hold, size);
            if (look == null) return hold;
            look.enabled = false;
            if (!golden) look.Glow(2.5f);
            else foreach (var r in look.GetComponentsInChildren<Renderer>(true)) Gild(r);
            return hold;
        }

        private void Gild(Renderer r)
        {
            if (gold == null) return;
            var all = r.sharedMaterials;
            for (int i = 0; i < all.Length; i++) all[i] = gold;
            r.sharedMaterials = all;
            r.SetPropertyBlock(null);
            for (int i = 0; i < all.Length; i++) r.SetPropertyBlock(null, i);
        }

        private void OnDestroy() => Destroy(gold);

        // To the right, up and away as the player sees it, whichever side it's on.
        // (Level for those on the ground, along the look for those in the sky.)
        private Quaternion Seen(Vector3 at)
        {
            var to = (at - field.Head.position).normalized;
            return Quaternion.LookRotation(to.y > 0.3f ? to : Vector3.ProjectOnPlane(to, Vector3.up).normalized);
        }

        /// <summary>The push: from beside it at this spot, twice.</summary>
        public void Push(Vector3 at, float handSide, float seconds)
        {
            Stop();
            now = Show.Push;
            (since, lasts, side) = (Time.time, seconds, handSide);
            to = at;
            from = at + Seen(at) * new Vector3(0.4f * side, 0.58f, -1.05f);
            shield.gameObject.SetActive(true);
            Move();
        }

        /// <summary>The trigger, and what it makes big: beside the giant.</summary>
        public void Trigger(Vector3 giant, float handSide, bool withShield, float seconds)
        {
            Stop();
            now = Show.Trigger;
            (since, lasts, side) = (Time.time, seconds, handSide);
            from = giant + Seen(giant) * new Vector3(1.2f * side, 0.3f, -0.6f);
            big = withShield ? shield : sword;
            big.gameObject.SetActive(true);
            pad.gameObject.SetActive(true);
            Move();
        }

        public void Stop()
        {
            now = Show.Nothing;
            shield.gameObject.SetActive(false);
            sword.gameObject.SetActive(false);
            pad.gameObject.SetActive(false);
            foreach (var a in arrows) a.enabled = false;
        }

        public void Move()
        {
            if (now == Show.Nothing) return;
            float t = (Time.time - since) / lasts;
            if (t >= 1f)
            {
                Stop();
                return;
            }
            // (It comes and goes in a tenth of its time.)
            float there = Mathf.SmoothStep(0f, 1f, Mathf.Min(t, 1f - t) * 10f);
            var eye = field.Head.position;
            if (now == Show.Push)
            {
                var way = to - from;
                float k = Mathf.Repeat(t * 2f, 1f);
                float goes = k < 0.45f ? Mathf.SmoothStep(0f, 1f, k / 0.45f) : 1f - Mathf.SmoothStep(0f, 1f, (k - 0.45f) / 0.55f);
                // (Its face to where it's pushed.)
                shield.SetPositionAndRotation(from + way * (0.3f * goes), Quaternion.LookRotation(way) * Quaternion.Euler(0f, 90f, 0f));
                shield.localScale = Vector3.one * Mathf.Max(0.01f, there);
                var ahead = way.normalized;
                for (int i = 0; i < arrows.Length; i++)
                {
                    var tip = from + way * (0.5f + 0.16f * i) + ahead * (0.05f * goes);
                    var across = Vector3.Cross(ahead, eye - tip).normalized * 0.11f;
                    arrows[i].enabled = true;
                    arrows[i].SetPosition(0, tip - ahead * 0.1f + across);
                    arrows[i].SetPosition(1, tip);
                    arrows[i].SetPosition(2, tip - ahead * 0.1f - across);
                    var colour = Gold;
                    colour.a = there * Mathf.Clamp01(goes * 2f - i * 0.5f);
                    arrows[i].startColor = arrows[i].endColor = colour;
                }
                return;
            }
            var look = Quaternion.LookRotation(Vector3.ProjectOnPlane(from - eye, Vector3.up));
            // Seen from the side, its trigger to the front; the trigger goes gold three times.
            pad.SetPositionAndRotation(from, look * Quaternion.Euler(0f, 90f * side, 0f));
            pad.localScale = Vector3.one * Mathf.Max(0.01f, there);
            if (trigger != null) trigger.enabled = !(lit.enabled = Mathf.Repeat(t * 3f, 1f) < 0.6f);
            float grown = 1f + 0.8f * Mathf.Sin(Mathf.Clamp01((t - 0.1f) / 0.8f) * Mathf.PI);
            big.SetPositionAndRotation(from + Vector3.up * 0.62f, look * (big == shield ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.Euler(180f, 90f, 0f)));
            big.localScale = Vector3.one * Mathf.Max(0.01f, there * grown);
        }
    }

    /// <summary>
    /// The Knight's Arsenal's little gold arrow at the edge of the view: who isn't in view is over there. Two chevrons, never in the
    /// middle; for a snowball they beat faster.
    /// </summary>
    public class ArsenalPointer : MonoBehaviour
    {
        private const float Off = 21f, Away = 1.5f;
        private readonly LineRenderer[] lines = new LineRenderer[2];
        private WinterField field;
        private Vector3 lies;
        private float there, round;
        private static readonly Color Gold = new(1f, 0.82f, 0.25f);

        /// <summary>For the checks: it can be seen.</summary>
        public bool On => there > 0.05f;

        public static ArsenalPointer Make(WinterField field, WinterRangeSettings set)
        {
            var go = new GameObject("Arsenal Pointer");
            go.transform.SetParent(field.transform, false);
            var p = go.AddComponent<ArsenalPointer>();
            p.field = field;
            var white = new MaterialPropertyBlock();
            white.SetColor("_BaseColor", Color.white);
            var glow = set.arsenalSword != null && set.arsenalSword.TryGetComponent(out SwordAirBlade blade) ? blade.Glow : null;
            for (int i = 0; i < p.lines.Length; i++)
            {
                var l = new GameObject("Chevron").AddComponent<LineRenderer>();
                l.transform.SetParent(go.transform, false);
                l.useWorldSpace = true;
                l.positionCount = 3;
                l.widthMultiplier = 0.022f;
                l.numCapVertices = 2;
                l.numCornerVertices = 2;
                l.sharedMaterial = glow;
                l.SetPropertyBlock(white);
                l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                l.receiveShadows = false;
                l.enabled = false;
                p.lines[i] = l;
            }
            return p;
        }

        public void Hide()
        {
            there = 0f;
            foreach (var l in lines) if (l != null) l.enabled = false;
        }

        /// <summary>Its frame: to there (null: nowhere).</summary>
        public void Move(Vector3? to, bool throws, float dt)
        {
            float was = there;
            there = Mathf.MoveTowards(there, to.HasValue ? 1f : 0f, dt / 0.15f);
            if (there <= 0f)
            {
                if (was > 0f) Hide();
                return;
            }
            var head = field.Head;
            if (to.HasValue)
            {
                // Seen from the eyes: to the right and up. Far round, only which way round is shorter (and it stays with that).
                var way = head.InverseTransformDirection(to.Value - head.position).normalized;
                float side = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
                if (Mathf.Abs(side) < 150f || round == 0f) round = Mathf.Sign(side);
                var goes = Mathf.Abs(side) > 90f ? new Vector3(round, Mathf.Clamp(way.y, -0.4f, 0.4f), 0f) : new Vector3(way.x, way.y, 0f);
                goes = goes.sqrMagnitude > 0.0001f ? goes.normalized : Vector3.right;
                lies = was <= 0f ? goes : Vector3.Slerp(lies, goes, 1f - Mathf.Exp(-12f * dt)).normalized;
            }
            else round = 0f;
            float beat = Mathf.Repeat(Time.time * (throws ? 2.6f : 1.5f), 1f);
            var middle = new Vector3(lies.x * Mathf.Sin(Off * Mathf.Deg2Rad), lies.y * Mathf.Sin(Off * Mathf.Deg2Rad), Mathf.Cos(Off * Mathf.Deg2Rad)) * Away;
            var across = new Vector3(-lies.y, lies.x, 0f) * 0.055f;
            for (int i = 0; i < lines.Length; i++)
            {
                var tip = middle + lies * (0.065f * i + 0.02f * Mathf.Sin(beat * Mathf.PI));
                lines[i].enabled = true;
                lines[i].SetPosition(0, head.TransformPoint(tip - lies * 0.05f + across));
                lines[i].SetPosition(1, head.TransformPoint(tip));
                lines[i].SetPosition(2, head.TransformPoint(tip - lies * 0.05f - across));
                var colour = Gold;
                colour.a = there * (0.45f + 0.55f * Mathf.Clamp01(Mathf.Sin((beat - i * 0.22f) * Mathf.PI)));
                lines[i].startColor = lines[i].endColor = colour;
            }
        }
    }
}
