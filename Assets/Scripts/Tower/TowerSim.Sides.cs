using UnityEngine;

namespace Game.Tower
{
    // All around the tower: three sides, each with its support and two dunes. They come from one side at a time; it changes
    // every two or three waves, and before anybody comes out a dune says so: longer from a new side than from the same one.
    public partial class TowerSim
    {
        /// <summary>Nobody walks nearer to the middle than this while the tower stands.</summary>
        private const float Drum = 3.1f;

        /// <summary>The side they come from now: its support's number.</summary>
        public int Side { get; private set; }
        /// <summary>Seconds until the shaking dunes open (0: none shakes).</summary>
        public float OpensIn => shaken ? Mathf.Max(0f, openAt - Time) : 0f;

        private bool mirrored, shaken;
        private int cuedGroup = -1, cuedSide = -1, wound;
        private float openAt, safeUntil = -99f;
        private readonly bool[] shakes = new bool[Supports * 2];

        // ------------------------------------------------------------------------------------------------ which side

        /// <summary>
        /// Two waves ahead, three to one side with the king at their end; the next five the same with the other side. So the way
        /// back is always the other way round, and nobody winds themselves up in a cable. Every other seed begins on the left.
        /// </summary>
        public int Planned(int wave)
        {
            int block = (wave - 1) / 5, i = (wave - 1) % 5;
            return i < 2 ? 0 : block % 2 == 0 == mirrored ? 2 : 1;
        }

        private void SideFor(int wave)
        {
            int want = Planned(wave);
            // (Only where there's still something to hold: rather no turn than one for nothing.)
            if (!OnFoot && !Posts[want].Stands) want = Posts[Side].Stands ? Side : Another(Side);
            GoTo(want);
        }

        private void GoTo(int side)
        {
            if (side == Side) return;
            wound += (side - Side + Supports) % Supports == 1 ? 1 : -1;
            Side = side;
        }

        // One that stands; with two of them the way that winds back.
        private int Another(int from)
        {
            int right = (from + 1) % Supports, left = (from + 2) % Supports;
            if (Posts[right].Stands && Posts[left].Stands) return wound > 0 || wound == 0 && mirrored ? left : right;
            return Posts[right].Stands ? right : left;
        }

        // Its own side's support; that one gone, where the others go.
        private int ItsSide(Slime s)
        {
            int own = Mathf.Clamp(s.lane / 2, 0, Supports - 1);
            return Posts[own].Stands ? own : Posts[Side].Stands ? Side : Another(own);
        }

        // A support broke. Was it this side's: whoever is out goes round to another, and whoever waits comes from there, with
        // a new warning before.
        private void SideGone(int post)
        {
            if (post == Side)
            {
                GoTo(Another(post));
                Quiet();
                for (int i = nextOrder; i < orders.Count; i++)
                {
                    var o = orders[i];
                    o.lane = Side * 2 + o.lane % 2;
                    orders[i] = o;
                }
            }
            Tell(What.Turn, Side, Posts[Side].pad, Rules.turnWarn);
        }

        // ------------------------------------------------------------------------------------------------ the dunes

        // True: this one's dune has shaken long enough, they may come. It never shakes for nothing: only with room for them.
        private bool Cued(in Order o, float at)
        {
            if (o.group == cuedGroup)
            {
                if (!Due(openAt)) return false;
                if (!shaken) return true;
                shaken = false;
                for (int d = 0; d < shakes.Length; d++) if (shakes[d]) Tell(What.Open, d, MouthAt(d));
                return true;
            }
            bool turn = Side != cuedSide, first = nextOrder == 0 || orders[nextOrder - 1].group != o.group;
            float warn = turn ? Rules.turnWarn : Rules.sameWarn;
            // (A quick player doesn't wait for the clock.)
            if (Time < at - warn && !(first && Foes <= Rules.early) || Out >= Most || Held) return false;
            cuedGroup = o.group;
            cuedSide = Side;
            openAt = Time + warn;
            shift = waveAt + o.at - openAt;
            shaken = true;
            System.Array.Clear(shakes, 0, shakes.Length);
            for (int i = nextOrder; i < orders.Count && orders[i].group == o.group; i++) shakes[orders[i].lane] = true;
            if (turn)
            {
                safeUntil = openAt + Rules.turnSafe;
                Tell(What.Turn, Side, Posts[Side].pad, warn);
            }
            for (int d = 0; d < shakes.Length; d++) if (shakes[d]) Tell(What.Shake, d, MouthAt(d), warn, turn ? 1 : 0);
            return false;
        }

        // The last of its group from this dune: it settles.
        private void CameOut(in Order o)
        {
            for (int i = nextOrder; i < orders.Count && orders[i].group == o.group; i++) if (orders[i].lane == o.lane) return;
            shakes[o.lane] = false;
            Tell(What.Shut, o.lane, MouthAt(o.lane));
        }

        // Nothing shakes any more. Whoever comes next is announced again, as from a new side.
        private void Quiet()
        {
            if (!Rules.Around) return;
            for (int d = 0; d < shakes.Length; d++)
            {
                if (shakes[d]) Tell(What.Shut, d, MouthAt(d));
                shakes[d] = false;
            }
            shaken = false;
            cuedGroup = cuedSide = -1;
        }

        // ------------------------------------------------------------------------------------------------ the ways

        // Round the tower (on foot round the Knight) instead of through it: the next bit of the way to there.
        private Vector3 Past(Slime s, Vector3 goal)
        {
            if (!Rules.Around) return goal;
            bool foot = s.post == Knight;
            var middle = foot ? Flat(KnightAt) : Vector3.zero;
            Vector3 here = Flat(s.pos - middle), there = Flat(goal - middle);
            float far = here.magnitude;
            if (far < 0.1f || there.sqrMagnitude < 0.01f) return goal;
            here /= far;
            there = there.normalized;
            if (Vector3.Dot(here, there) > 0.76f) return goal;
            float least = foot ? Rules.ring + 1f : Rules.goRound;
            return middle + Turn(here, there, 30f) * Mathf.Max(least, far - 1.5f);
        }

        // The field is round, and the tower is in its middle.
        private void KeepRound(Slime s)
        {
            float far = Flat(s.pos).magnitude, least = OnFoot ? 0f : Drum, most = Rules.fieldRound;
            if (far < 0.01f || far >= least && far <= most) return;
            float to = Mathf.Clamp(far, least, most) / far;
            s.pos.x *= to;
            s.pos.z *= to;
        }
    }
}
