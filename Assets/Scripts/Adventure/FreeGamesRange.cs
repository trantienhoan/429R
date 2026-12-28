using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Adventure
{
    /// <summary>What the range and the gallery put up: a look with a target on it, that stands, slides, flies past or turns.</summary>
    public class RangeTarget : MonoBehaviour
    {
        public enum Way { Still, Slide, Fly, Cross }

        public Way way;
        public int worth;
        public bool ghost;
        public float half = 3f, speed = 1.2f, high = 3f, seconds = 4f;
        /// <summary>Gone by itself (flown past, slid out): no loss.</summary>
        public bool Gone { get; private set; }
        public Vector3 Middle => target != null ? target.Middle : transform.position;

        private HitTarget target;
        private Vector3 from;
        private float at, sway;

        public void Begin(HitTarget t, float phase)
        {
            target = t;
            from = transform.position;
            at = Time.time;
            sway = phase;
        }

        private void Update()
        {
            float t = Time.time - at;
            switch (way)
            {
                case Way.Slide:
                    transform.position = from + Vector3.right * (Mathf.Sin(t * speed / half + sway) * half);
                    break;
                case Way.Fly:
                    // Up from behind the edge, over and down again, like a thrown plate.
                    float x = t / seconds;
                    if (x >= 1f) Gone = true;
                    transform.position = from + Vector3.right * (Mathf.Sign(sway) * (x - 0.5f) * 2f * half) + Vector3.up * (high * 4f * x * (1f - x));
                    break;
                case Way.Cross:
                    float along = t * speed;
                    if (along >= half * 2f) Gone = true;
                    transform.position = from + Vector3.right * (Mathf.Sign(sway) * (along - half)) +
                                         Vector3.up * (ghost ? Mathf.Sin(t * 2.2f + sway) * 0.3f : 0f);
                    if (!ghost) transform.Rotate(0f, 40f * Time.deltaTime, 0f, Space.World);
                    break;
            }
        }
    }

    /// <summary>The bow in front of the player and what flies out there: shared by the archery range and the shooting gallery.</summary>
    public abstract class RangeGame : YardGame
    {
        protected readonly List<RangeTarget> up = new();
        protected Transform place;
        protected int shot, hit, streak, bestStreak;

        protected void Field()
        {
            place = Floor(A.at, 9f, solid: true).transform;
            Put(A.at, 0f);
            // One bow hangs in front of the player; put down or thrown away, it's back in its place soon after.
            var supply = place.gameObject.AddComponent<FreeSupply>();
            supply.most = 1;
            supply.lies = 1.5f;
            supply.Add(Set.bow, A.at + new Vector3(0.28f, 1.15f, 0.5f));
        }

        /// <summary>Arrows flying now that weren't the frame before are shots.</summary>
        private readonly HashSet<Weapons.LightArrow> flying = new();

        public override void Tick()
        {
            base.Tick();
            foreach (var a in Weapons.LightArrow.Flying)
                if (a != null && flying.Add(a)) shot++;
            // An arrow that is down without having hit a target ends the row, wherever it went (most miss into the night).
            if (flying.RemoveWhere(a => a == null || !Weapons.LightArrow.Flying.Contains(a)) > 0 && Time.time - hitAt > 0.15f) streak = 0;
            for (int i = up.Count - 1; i >= 0; i--)
            {
                if (up[i] != null && !up[i].Gone) continue;
                if (up[i] != null) Object.Destroy(up[i].gameObject);
                up.RemoveAt(i);
            }
        }

        protected float hitAt = -9f;

        protected void Good(int gives)
        {
            hit++;
            streak++;
            hitAt = Time.time;
            bestStreak = Mathf.Max(bestStreak, streak);
            points += gives;
        }

        protected string Aim => $"HITS {hit} OF {Mathf.Max(shot, hit)}   BEST ROW {bestStreak}";
    }

    /// <summary>
    /// The archery range: discs that stand, slide or fly past, whichever the player picked. The middle gives 10, round it 5, the
    /// rim 2, a flying one twice that. A minute for a score, or no clock at all.
    /// </summary>
    public class ArcheryGame : RangeGame
    {
        [System.Serializable]
        private class Terms { public int kind, time; }

        private static readonly string[] KindNames = { "ALL OF THEM", "STANDING", "SLIDING", "FLYING" };
        private static readonly int[] Times = { 60, 0 };
        private static bool sameAgain;

        private Terms terms;
        private ChoiceBoard board;
        private bool ready, going;
        private float nextUp;
        private int turn;

        protected override string Start()
        {
            if (Set.bow == null || Set.rings.Length == 0) return "no bow or no target rings in the settings";
            Field();
            string kept = FreePlayBests.Setting(A.id);
            terms = string.IsNullOrEmpty(kept) ? new Terms() : JsonUtility.FromJson<Terms>(kept) ?? new Terms();
            ready = sameAgain;
            sameAgain = false;
            seconds = 1f;   // (Not endless before the player said so.)
            return null;
        }

        private string TimeWords => Times[terms.time % Times.Length] == 0 ? "NO CLOCK" : Times[terms.time % Times.Length] + " SECONDS";

        public override bool Over => going && base.Over;
        public override bool Endless => going && base.Endless;
        public override bool Scored => going && seconds > 0f;
        public override string BestKey => $"{A.id}:{terms.kind}";

        public override void Tick()
        {
            if (!ready)
            {
                if (board == null && !Menus.PauseMenu.IsPaused)
                    board = ChoiceBoard.Open(A.title, "Press a card to change it.", new[]
                    {
                        new ChoiceBoard.Choice { id = "kind", title = KindNames[terms.kind % KindNames.Length], line = "The targets", model = Set.rings[0] },
                        new ChoiceBoard.Choice { id = "time", title = TimeWords, line = "How long" },
                        new ChoiceBoard.Choice { id = "start", title = "START", line = "Take the bow!", model = Set.bow, colour = new Color(0.13f, 0.36f, 0.16f) },
                    }, id =>
                    {
                        if (id == "kind") board.Allow(id, true, KindNames[terms.kind = (terms.kind + 1) % KindNames.Length]);
                        else if (id == "time")
                        {
                            terms.time = (terms.time + 1) % Times.Length;
                            board.Allow(id, true, TimeWords);
                        }
                        else ready = true;
                        return id == "start";
                    });
                return;
            }
            if (!going)
            {
                going = true;
                FreePlayBests.Setting(A.id, JsonUtility.ToJson(terms));
                seconds = Times[terms.time % Times.Length];
                Go(A.at + new Vector3(-1.25f, 1.35f, 0.75f));
            }
            base.Tick();
            if (!Running || Over || Time.time < nextUp || up.Count >= Set.targetsUp) return;
            nextUp = Time.time + 0.45f;
            Put_();
        }

        private void Put_()
        {
            var way = terms.kind == 1 ? RangeTarget.Way.Still : terms.kind == 2 ? RangeTarget.Way.Slide : terms.kind == 3 ? RangeTarget.Way.Fly : (RangeTarget.Way)(turn % 3);
            int lane = turn++ % 5;
            float far = way == RangeTarget.Way.Fly ? 11f : 8f + lane % 3 * 3f;
            var at = A.at + new Vector3(way == RangeTarget.Way.Still ? (lane - 2) * 2.1f : 0f, way == RangeTarget.Way.Fly ? -0.6f : 1.25f + lane % 2 * 0.9f, far);
            foreach (var t in up) if (t.way == way && way == RangeTarget.Way.Still && Mathf.Abs(t.transform.position.x - at.x) < 1.2f) return;
            var go = new GameObject("Target");
            go.transform.SetParent(place, false);
            go.transform.position = at;
            // Rings one in another, facing the player.
            for (int i = 0; i < Set.rings.Length; i++)
            {
                var ring = ModelLook.Make(Set.rings[i], go.transform, Set.ringSize * (1f - i / (float)Set.rings.Length));
                if (ring == null) continue;
                ring.Turn = 0f;
                ring.transform.localPosition = Vector3.back * (0.02f * i);
                ring.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            }
            var plate = go.AddComponent<BoxCollider>();
            plate.size = new Vector3(Set.ringSize, Set.ringSize, 0.12f);
            var range = go.AddComponent<RangeTarget>();
            range.way = way;
            range.half = way == RangeTarget.Way.Fly ? 5f : 2.6f;
            range.speed = 1.1f + 0.25f * (lane % 3);
            range.high = 4.2f;
            range.seconds = 4.5f;
            range.Begin(HitTarget.Make(go, h => OnHit(range, h)), (turn % 2 == 0 ? 1f : -1f) * (0.5f + lane));
            Puff(at, 0.4f);
        }

        private void OnHit(RangeTarget t, HitTarget.Hit h)
        {
            if (!Running || Over || t == null) return;
            var off = t.transform.InverseTransformPoint(h.at);
            float r = new Vector2(off.x, off.y).magnitude / (Set.ringSize * 0.5f);
            int gives = (r < 0.34f ? 10 : r < 0.67f ? 5 : 2) * (t.way == RangeTarget.Way.Fly ? 2 : 1);
            Good(gives);
            Pop(h.at + Vector3.back * 0.3f, (r < 0.34f ? "BULLSEYE! " : "") + "+" + gives, r < 0.34f ? new Color(1f, 0.85f, 0.3f) : Color.white, r < 0.34f ? 1.3f : 1f);
            Sound(r < 0.34f ? Set.bullSound : Set.hitSound, t.transform.position);
            Puff(t.transform.position, 0.7f);
            up.Remove(t);
            Object.Destroy(t.gameObject);
        }

        protected override string Now => points + " POINTS   " + Aim;
        public override string Line => points + " POINTS\n" + Aim;
        public override string Extra => "CHANGE IT";
        public override void OnAgain() => sameAgain = true;
    }

    /// <summary>
    /// The shooting gallery: pumpkins, bottles and ghosts cross on three rails for a minute. The Fairy crosses too: she's not a
    /// target, and hitting her takes points.
    /// </summary>
    public class GalleryGame : RangeGame
    {
        private const float Half = 5.5f;
        private float nextOut;
        private int turn, fairies;
        // Pumpkin, bottle, ghost, and now and then the Fairy.
        private static readonly int[] Order = { 0, 1, 0, 2, 1, 0, 3, 2, 1, 0, 2, 0, 1, 3 };

        protected override string Start()
        {
            if (Set.bow == null || Set.galleryPumpkin == null) return "no bow or no pumpkin in the settings";
            Field();
            var lamp = new GameObject("Gallery Lamp").AddComponent<Light>();
            lamp.transform.SetParent(place, false);
            lamp.transform.position = A.at + new Vector3(0f, 3.6f, 3f);
            lamp.type = LightType.Point;
            lamp.color = new Color(1f, 0.86f, 0.62f);
            lamp.range = 11f;
            lamp.intensity = 26f;
            lamp.shadows = LightShadows.None;
            seconds = 60f;
            return null;
        }

        public override System.Collections.IEnumerator Settle()
        {
            yield return new WaitForSeconds(0.3f);
            Go(A.at + new Vector3(-1.25f, 1.35f, 0.75f));
        }

        public override void Tick()
        {
            base.Tick();
            if (!Running || Over || Time.time < nextOut || up.Count >= 9) return;
            nextOut = Time.time + Mathf.Lerp(1.1f, 0.65f, Elapsed / Mathf.Max(1f, seconds));
            int what = Order[turn % Order.Length], rail = turn % 3;
            turn++;
            var at = A.at + new Vector3(0f, 0.95f + rail * 0.95f, 5f + rail * 1.4f);
            var prefab = what == 1 && Set.bottles.Length > 0 ? Set.bottles[turn % Set.bottles.Length] : what == 2 ? Set.galleryGhost : what == 3 ? Set.fairy : Set.galleryPumpkin;
            float size = what == 1 ? 0.75f : what == 3 ? 0.7f : what == 2 ? 1f : 0.85f;
            var go = new GameObject(what == 3 ? "The Fairy" : "Gallery Target");
            go.transform.SetParent(place, false);
            go.transform.position = at + Vector3.left * Half;
            var look = ModelLook.Make(prefab != null ? prefab : Set.galleryPumpkin, go.transform, size);
            if (look != null)
            {
                look.Turn = 0f;
                look.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            }
            var range = go.AddComponent<RangeTarget>();
            range.way = RangeTarget.Way.Cross;
            range.half = Half;
            range.ghost = what >= 2;
            range.speed = 1.3f + rail * 0.35f + Elapsed * 0.012f;
            range.worth = what == 3 ? -10 : what == 2 ? 15 : what == 1 ? 10 : 5;
            go.transform.position = at;
            range.Begin(HitTarget.Make(go, h => OnHit(range, h, what), size * 0.5f, Vector3.zero), rail % 2 == 0 ? 1f : -1f);
        }

        private void OnHit(RangeTarget t, HitTarget.Hit h, int what)
        {
            if (!Running || Over || t == null) return;
            var at = t.transform.position;
            if (what == 3)
            {
                fairies++;
                streak = 0;
                hitAt = Time.time;
                points = Mathf.Max(0, points + t.worth);
                Pop(at, "NOT HER! " + t.worth, new Color(1f, 0.45f, 0.5f), 1.2f);
                Sound(Set.oopsSound, at, 1f);
            }
            else
            {
                Good(t.worth);
                Pop(at, "+" + t.worth, Color.white);
                Sound(what == 1 ? One(Set.glassSounds) : what == 2 ? Set.ghostSound : Set.hitSound, at);
            }
            Puff(at, 0.8f);
            up.Remove(t);
            Object.Destroy(t.gameObject);
        }

        protected override string Now => points + " POINTS   " + Aim;
        public override string Line => points + " POINTS   " + (fairies > 0 ? "FAIRY HIT " + fairies : "FAIRY SAFE") + "\n" + Aim;
    }
}
