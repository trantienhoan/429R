using Game.Bonus;
using UnityEngine;

namespace Game.FaceWorkshop
{
    /// <summary>
    /// A drawing that feels it (docs/429-Face-Workshop.md P4): punched, it's pushed and squashed away from the glove and
    /// springs back; it wobbles while he taunts, trembles when he's scared, droops when he's worn out, slips down his head
    /// when he's knocked down and is put straight when he's up again. It only follows the boxer (his face, his accepted
    /// punches): nothing here changes the fight. A new punch takes over from the one before; a knockout beats a punch, a
    /// punch beats the idle moves.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(FaceHead))]
    public class FaceReactions : MonoBehaviour
    {
        /// <summary>The player's own choice, for this session: only small, short moves.</summary>
        public static bool ReducedMotion { get; set; }

        private FaceHead head;
        private PumpkinBoxer man;
        private Vector2 push, pushSpeed, squash, squashSpeed;
        private float turn, turnSpeed, speed = 20f, slipped;
        private bool wasDown;

        /// <summary>Punches it answered to (tests).</summary>
        public int Hits { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => ReducedMotion = false;

        /// <summary>Follows this boxer (null: only what Hit is told, for the bust).</summary>
        public static FaceReactions On(FaceHead face, PumpkinBoxer boxer)
        {
            if (face == null) return null;
            if (!face.TryGetComponent<FaceReactions>(out var it)) it = face.gameObject.AddComponent<FaceReactions>();
            it.Follow(boxer);
            return it;
        }

        private void Awake() => head = GetComponent<FaceHead>();

        private void Follow(PumpkinBoxer boxer)
        {
            if (man != null) man.HeadPunched -= OnPunched;
            man = boxer;
            if (man != null) man.HeadPunched += OnPunched;
            Still();
        }

        private void OnDisable() => Still();

        private void OnDestroy()
        {
            if (man != null) man.HeadPunched -= OnPunched;
        }

        private void Still()
        {
            push = pushSpeed = squash = squashSpeed = Vector2.zero;
            turn = turnSpeed = slipped = 0f;
            wasDown = false;
            if (head != null) head.Pose(FaceHead.FacePose.Still);
        }

        private void OnPunched(PumpkinBoxer.HeadPunch p) => Hit(p.Direction, p.Strength);

        /// <summary>A punch from this direction (world), 0 to 1 strong.</summary>
        public void Hit(Vector3 direction, float strength)
        {
            if (wasDown) return;
            Hits++;
            var s = FaceWorkshopSettings.Instance;
            float hard = Mathf.Clamp01(strength);
            float much = Mathf.Lerp(0.45f, 1f, hard) * (ReducedMotion ? 0.35f : 1f);
            var way = new Vector2(Vector3.Dot(direction, head.Right), Vector3.Dot(direction, head.Up));
            float side = Mathf.Clamp01(way.magnitude);
            if (side > 0.001f) way /= way.magnitude;
            // (Half a swing of the spring lasts the time asked for: quick out, a small swing back, still.)
            speed = Mathf.PI / Mathf.Max(0.05f, Mathf.Lerp(s.hitSeconds.x, s.hitSeconds.y, hard));
            float kick = speed * 1.7f;
            pushSpeed = way * (side * much * s.push * kick);
            // Hit from the side it's narrower and longer, from below taller, straight on flat and wide.
            var shape = side < 0.45f ? new Vector2(0.6f, -1f) : Mathf.Abs(way.y) > 0.6f ? new Vector2(-0.6f, 1f) : new Vector2(-1f, 0.55f);
            squashSpeed = shape * (much * s.squash * kick);
            turnSpeed = -way.x * side * much * 9f * kick;
        }

        private void LateUpdate()
        {
            if (head == null || head.Look == null) return;
            var s = FaceWorkshopSettings.Instance;
            float dt = Mathf.Min(Time.deltaTime, 0.033f);
            if (dt <= 0f) return;
            bool down = man != null && man.IsDown;
            if (down != wasDown)
            {
                wasDown = down;
                pushSpeed = squashSpeed = Vector2.zero;
                turnSpeed = 0f;
            }
            slipped = Mathf.MoveTowards(slipped, down ? 1f : 0f, dt / (down ? 0.55f : 0.3f));
            Spring(ref push.x, ref pushSpeed.x, dt);
            Spring(ref push.y, ref pushSpeed.y, dt);
            Spring(ref squash.x, ref squashSpeed.x, dt);
            Spring(ref squash.y, ref squashSpeed.y, dt);
            Spring(ref turn, ref turnSpeed, dt);

            var pose = new FaceHead.FacePose { offset = push, scale = Vector2.one + squash, turn = turn };
            float t = Time.time, act = ReducedMotion ? 0f : s.acting;
            if (slipped > 0f)
            {
                float e = slipped * slipped * (3f - 2f * slipped);
                pose.offset += Vector2.down * (s.slip * e);
                pose.turn += s.slipTurn * e;
                pose.droop += 0.05f * e;
            }
            else if (man != null && act > 0f)
            {
                switch (man.FaceNow)
                {
                    case PumpkinBoxer.Face.Taunt:
                        pose.turn += Mathf.Sin(t * 11f) * 6f * act;
                        pose.offset.y += Mathf.Abs(Mathf.Sin(t * 11f)) * 0.012f * act;
                        break;
                    case PumpkinBoxer.Face.Crazy:
                        pose.turn += Mathf.Sin(t * 26f) * 4f * act;
                        pose.scale += Vector2.one * (0.07f * act);
                        break;
                    case PumpkinBoxer.Face.Scared:
                        pose.offset += new Vector2(Mathf.Sin(t * 47f), Mathf.Sin(t * 39f)) * (0.006f * act);
                        pose.scale -= Vector2.one * (0.05f * act);
                        break;
                    case PumpkinBoxer.Face.Tired:
                        pose.droop += (0.07f + Mathf.Sin(t * 3.6f) * 0.02f) * act;
                        pose.offset.y -= 0.02f * act;
                        break;
                    case PumpkinBoxer.Face.Dizzy:
                        pose.offset += new Vector2(Mathf.Cos(t * 6f), Mathf.Sin(t * 6f)) * (0.02f * act);
                        pose.turn += Mathf.Sin(t * 6f) * 7f * act;
                        break;
                    case PumpkinBoxer.Face.Fight:
                        // A tiny bounce now and then.
                        float beat = Mathf.Repeat(t, 2.7f);
                        if (beat < 0.3f) pose.offset.y += Mathf.Sin(beat / 0.3f * Mathf.PI) * 0.012f * act;
                        break;
                }
            }
            pose.offset = Vector2.ClampMagnitude(pose.offset, 0.24f);
            head.Pose(pose);
        }

        private void Spring(ref float at, ref float rate, float dt)
        {
            if (at == 0f && rate == 0f) return;
            // (Small steps, so a slow frame can't make it fly off.)
            int steps = Mathf.CeilToInt(dt / 0.006f);
            float h = dt / steps;
            for (int i = 0; i < steps; i++)
            {
                rate += (-at * speed * speed - 2f * 0.42f * speed * rate) * h;
                at += rate * h;
            }
            if (Mathf.Abs(at) < 0.0002f && Mathf.Abs(rate) < 0.002f) at = rate = 0f;
        }
    }
}
