using Game.Themes;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// The chubby Christmas snowman boss (user, 2026-12-25: "the snowman boss should be chubby look like in the concept
    /// art"): his moves were made for the narrow pumpkin boss, whose hands rest where the fat belly is now. The moves stay
    /// as they are; after each one has posed him, this
    /// - sets his shoulders on the sides of the chest ball,
    /// - pushes an elbow or a fist that would be inside his belly, chest or head straight out to the side of it (its height
    ///   stays), and two fists that would be inside each other apart;
    /// - tames how much a move blows up his fists (they are big to begin with), and holds a blow out by what that takes off
    ///   its reach: his punches, slam and cyclone land as far away as the old fists did (measured, 2026-12-25);
    /// - keeps his bottom ball level when no brain does it (the opening; Pumpkin Boss Brain's Hold Hips Still in
    ///   the fight).
    /// In his first form he's nothing but a head on the snow (user, 2026-12-25: "at his first phase, show only the head"):
    /// a model with only the head's parts, and hits don't push him up out of the floor, nor does the flinch throw his head
    /// clear of it. He gets his body when he rises.
    /// It also gives the rest of the boss his new sizes while it's on: the arms' chain of snowballs (Snow Arm Chain), the
    /// parts of him that can be hit, and what each ball bursts into. Off on Halloween. On his Animator object, put there by
    /// Tools > 429 Game > Theme > Christmas Setup > 33 New Snowman Boss, which measures the balls on the model.
    /// </summary>
    [DefaultExecutionOrder(500)] // after PumpkinBossBrain (hips, squash, arm aim), before SnowArmChain and SnowBossFace
    [DisallowMultipleComponent]
    public class SnowBossBody : MonoBehaviour
    {
        [System.Serializable]
        public struct Ball
        {
            public Transform bone;
            [Tooltip("Its middle, in the bone's own space.")] public Vector3 centre;
            [Tooltip("Half as wide, and half as high (model units: the boss at size 1).")] public float across, up;
        }

        [System.Serializable]
        public struct Arm
        {
            public Transform shoulder, elbow, fist;
            [Tooltip("Where the shoulder ball sits, in the Chest bone's own space.")] public Vector3 joint;
        }

        [System.Serializable]
        public struct Hit
        {
            public Collider part;
            public Vector3 centre;
            [Tooltip("In the bone's own units.")] public float radius, height;
        }

        [System.Serializable]
        public struct Burst
        {
            public string bone;
            public Vector3 offset;
            public float size;
        }

        [Tooltip("The balls his arms stay out of.")]
        public Ball belly, chest, head;
        public Arm left, right;
        [Tooltip("The arm balls (model units).")]
        public float shoulderRadius = 0.175f, elbowRadius = 0.16f, fistRadius = 0.36f;
        [Tooltip("A move's swelling of a fist, x this (1 = as made for the small old fists: up to 3 times as big).")]
        [Range(0f, 1f)] public float swell = 0.3f;
        [Tooltip("How far the old fists reached past the hand (model units, at a move's size 1). They were longer than these round ones: a blow is held out by what's missing, so it lands as far away as ever.")]
        [Min(0f)] public float reach = 0.31f;
        [Tooltip("How far an arm ball may sink into the body (0.1 = a tenth of its radius).")]
        [Range(0f, 0.5f)] public float sink = 0.1f;

        [Header("His first form: only his head")]
        public SkinnedMeshRenderer skin;
        [Tooltip("His model without anything that isn't on his head.")] public Mesh headOnly;
        [Tooltip("How deep in the floor he sits then (model units): the bottom of his head just under the snow.")]
        [Min(0f)] public float headDepth = 1.72f;

        [Header("Bottom ball, when no brain holds it")]
        public Transform hips;
        public Transform waist;
        public Quaternion hipsTurn = Quaternion.identity;

        [Header("The arms' chain of snowballs")]
        public Mesh armBall;
        public float armBallRadius = 0.12f;
        [Tooltip("Snow Arm Chain's sizes for these arms: at the shoulder, the elbow and the fist, for all and in the spin, slam and clap.")]
        public float shoulderSize = 0.85f, elbowSize = 1.05f, fistSize = 0.55f, moveSize = 1.15f, spacing = 0.8f;

        [Header("What can be hit, and what it bursts into")]
        public Hit[] hits = System.Array.Empty<Hit>();
        public Burst[] bursts = System.Array.Empty<Burst>();

        // What a move wrote on a bone, and what this made of it: a bone the Animator didn't write since (paused) starts from
        // the move's own values again, so nothing is pushed twice.
        private struct Bone
        {
            public Transform at;
            private Vector3 place, scale, placed, scaled;
            private bool set;

            public Bone(Transform t) : this() => at = t;
            public void Back()
            {
                if (!set) return;
                if (at.localPosition.Equals(placed)) at.localPosition = place;
                if (at.localScale.Equals(scaled)) at.localScale = scale;
            }
            public void Read() { place = at.localPosition; scale = at.localScale; }
            public void Wrote() { placed = at.localPosition; scaled = at.localScale; set = true; }
        }

        private Bone[] bones;
        private PumpkinBossBrain brain;
        private Game.VFX.PartJiggle jiggle;
        private Transform chestBone;
        private Mesh whole;
        private float unit = 1f; // a bone's scale while no move scales it (the armature's)
        private float held; // how far his head is held down on the snow now (model units)

        /// <summary>How far the last pose moved a fist from where the move had it (model units; for tests): left, right.</summary>
        public Vector2 Moved { get; private set; }

        private bool Ready => left.shoulder != null && left.elbow != null && left.fist != null && right.shoulder != null && right.elbow != null &&
                              right.fist != null && belly.bone != null && chest.bone != null && head.bone != null;

        private void OnEnable()
        {
            if (!Ready) { enabled = false; return; }
            brain = GetComponentInParent<PumpkinBossBrain>(true);
            jiggle = GetComponentInParent<Game.VFX.PartJiggle>(true);
            chestBone = chest.bone;
            bones ??= new[] { new Bone(left.shoulder), new Bone(left.elbow), new Bone(left.fist), new Bone(right.shoulder), new Bone(right.elbow), new Bone(right.fist), new Bone(head.bone) };
            var armature = hips != null && hips.parent != null ? hips.parent : chestBone;
            unit = Mathf.Max(1e-4f, Mathf.Abs(armature.lossyScale.x / Size));
            foreach (var hit in hits)
            {
                if (hit.part is SphereCollider ball) { ball.center = hit.centre; ball.radius = hit.radius; }
                else if (hit.part is CapsuleCollider fist) { fist.center = hit.centre; fist.radius = hit.radius; fist.height = hit.height; }
            }
            if (brain != null)
            {
                foreach (var b in bursts) brain.FitBurst(b.bone, b.offset, b.size);
                if (skin != null && headOnly != null) brain.OnlyHeadDepth = headDepth;
            }
            ShowBody();
            if (TryGetComponent<SnowArmChain>(out var chain)) Dress(chain);
        }

        private float Size => Mathf.Max(1e-4f, Mathf.Abs(transform.lossyScale.x));

        private void Dress(SnowArmChain chain)
        {
            void Set(SnowArmChain.Ball ball, Transform bone, float radius) { ball.bone = bone; ball.centre = Vector3.zero; ball.radius = radius / unit; }
            Set(chain.left.shoulder, left.shoulder, shoulderRadius); Set(chain.right.shoulder, right.shoulder, shoulderRadius);
            Set(chain.left.elbow, left.elbow, elbowRadius); Set(chain.right.elbow, right.elbow, elbowRadius);
            Set(chain.left.fist, left.fist, fistRadius); Set(chain.right.fist, right.fist, fistRadius);
            chain.ballMesh = armBall;
            chain.ballMeshRadius = armBallRadius;
            chain.shoulderSize = shoulderSize;
            chain.elbowSize = elbowSize;
            chain.fistSize = fistSize;
            chain.punchSize = 1f;
            chain.fillSize = chain.spinSize = chain.slamSize = moveSize;
            chain.spacing = spacing;
        }

        private void LateUpdate()
        {
            ShowBody();
            Pose();
        }

        // Only his head, or all of him.
        private void ShowBody()
        {
            if (skin == null || headOnly == null) return;
            bool head = brain != null && brain.IsHead;
            if (head == (skin.sharedMesh == headOnly)) return;
            if (head) whole = skin.sharedMesh;
            skin.sharedMesh = head ? headOnly : whole;
        }

        /// <summary>Fits the pose his move just made to his fat body (every frame, after the brain).</summary>
        public void Pose()
        {
            // (A hit's jiggle comes after this and goes first: what it left isn't the move's.)
            if (jiggle != null) jiggle.TakeBack();
            for (int i = 0; i < bones.Length; i++) bones[i].Back();
            for (int i = 0; i < bones.Length; i++) bones[i].Read();
            KeepHeadDown();
            // Bursting: the bones squash away one after another. Leave them alone.
            if (Grown(belly.bone) < 0.05f || Grown(chestBone) < 0.05f || Grown(head.bone) < 0.05f) return;
            if (brain == null && hips != null)
            {
                var turn = waist != null ? waist.rotation : Quaternion.identity;
                hips.rotation = transform.rotation * hipsTurn;
                if (waist != null) waist.rotation = turn;
            }
            // Where the move has them (model units), before anything moves.
            Vector3 elbowL = In(left.elbow), fistL = In(left.fist), elbowR = In(right.elbow), fistR = In(right.fist);
            Vector3 wasL = fistL, wasR = fistR;
            float growL = Grown(left.fist), growR = Grown(right.fist);
            float swellL = Swell(growL), swellR = Swell(growR);
            float radiusL = fistRadius * swellL, radiusR = fistRadius * swellR;
            // (An arm that isn't out yet, scaled to nothing inside the chest, stays there and comes out as it grows.)
            float outL = Out(growL), outR = Out(growR);
            var sideL = Vector3.ProjectOnPlane(In(left.shoulder) - In(right.shoulder), Vector3.up).normalized;
            if (sideL.sqrMagnitude < 0.5f) sideL = Vector3.left;
            fistL = HoldOut(fistL, reach * growL - radiusL);
            fistR = HoldOut(fistR, reach * growR - radiusR);
            fistL = Clear(fistL, radiusL, sideL, outL);
            fistR = Clear(fistR, radiusR, -sideL, outR);
            var apart = fistL - fistR;
            float tight = (radiusL + radiusR) * (1f - 0.5f * sink) * Mathf.Min(outL, outR) - apart.magnitude;
            if (tight > 0f)
            {
                var way = apart.sqrMagnitude > 1e-6f ? apart.normalized : sideL;
                fistL += way * (tight * 0.5f);
                fistR -= way * (tight * 0.5f);
                fistL = Clear(fistL, radiusL, sideL, outL);
                fistR = Clear(fistR, radiusR, -sideL, outR);
            }
            elbowL = Clear(elbowL, elbowRadius * Grown(left.elbow), sideL, outL);
            elbowR = Clear(elbowR, elbowRadius * Grown(right.elbow), -sideL, outR);
            Place(left, elbowL, fistL, growL > 0.01f ? swellL / growL : 1f);
            Place(right, elbowR, fistR, growR > 0.01f ? swellR / growR : 1f);
            Moved = new Vector2(Vector3.Distance(fistL, wasL), Vector3.Distance(fistR, wasR));
            for (int i = 0; i < bones.Length; i++) bones[i].Wrote();
        }

        // Nothing but a head: a flinch may pop it up, but never off the snow. (Let go gently as he rises.)
        private void KeepHeadDown()
        {
            bool onlyHead = brain != null && brain.IsHead && headOnly != null;
            if (!onlyHead && held <= 0f) return;
            var middle = In(head.bone) + transform.InverseTransformVector(head.bone.TransformVector(head.centre));
            // (The floor, from the brain's own place: he hops when he's hit, all of him.)
            float floor = brain != null ? In(brain.transform).y : headDepth;
            float tall = Mathf.Abs(head.bone.lossyScale.y) / (unit * Size); // (a hit squashes it flat)
            float over = middle.y - head.up * tall - floor;
            held = onlyHead ? Mathf.Max(0f, over) : Mathf.MoveTowards(held, 0f, Time.deltaTime);
            if (held > 0f) head.bone.position -= transform.TransformVector(Vector3.up * held);
        }

        private void Place(in Arm arm, Vector3 elbow, Vector3 fist, float fistScale)
        {
            if (Grown(arm.shoulder) < 0.001f || Grown(arm.elbow) < 0.001f) return;
            // (Still hidden: the shoulder waits inside the chest too, where the move has it.)
            arm.shoulder.position = Vector3.Lerp(arm.shoulder.position, chestBone.TransformPoint(arm.joint), Out(Grown(arm.shoulder)));
            arm.elbow.position = transform.TransformPoint(elbow);
            arm.fist.position = transform.TransformPoint(fist);
            arm.fist.localScale *= fistScale;
        }

        private Vector3 In(Transform t) => transform.InverseTransformPoint(t.position);
        private float Grown(Transform bone) => Mathf.Abs(bone.lossyScale.x) / (unit * Size);
        private float Swell(float grown) => grown <= 1f ? grown : 1f + (grown - 1f) * swell;
        private static float Out(float grown) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.1f, 0.7f, grown));

        // A fist well away from him (a blow, not a pose) goes a little further out, level.
        private static Vector3 HoldOut(Vector3 fist, float missing)
        {
            var off = new Vector3(fist.x, 0f, fist.z);
            float far = off.magnitude;
            if (missing <= 0f || far < 1f) return fist;
            return fist + off / far * (missing * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1f, 1.7f, far)));
        }

        /// <summary>This ball of an arm out of his body's balls: straight away from their middle, at its own height.</summary>
        private Vector3 Clear(Vector3 at, float radius, Vector3 side, float share)
        {
            if (share <= 0f) return at;
            // Twice: he leans, so out of the chest can be back into the belly.
            var to = at;
            for (int i = 0; i < 2; i++) to = Clear(Clear(Clear(to, radius, side, chest), radius, side, head), radius, side, belly);
            return Vector3.Lerp(at, to, share);
        }

        private Vector3 Clear(Vector3 at, float radius, Vector3 side, in Ball ball)
        {
            radius *= 1f - sink;
            var middle = transform.InverseTransformPoint(ball.bone.TransformPoint(ball.centre));
            float grown = Grown(ball.bone);
            float high = (at.y - middle.y) / (ball.up * grown + radius);
            if (high * high >= 1f) return at;
            float least = (ball.across * grown + radius) * Mathf.Sqrt(1f - high * high);
            var off = new Vector3(at.x - middle.x, 0f, at.z - middle.z);
            float far = off.magnitude;
            if (far >= least) return at;
            // Near his middle "away" is no direction yet: out to the arm's own side.
            var way = off + side * Mathf.Max(0f, 0.35f * least - far);
            way = way.sqrMagnitude > 1e-8f ? way.normalized : side;
            return new Vector3(middle.x, at.y, middle.z) + way * least;
        }
    }
}
