using Game.Themes;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Game.Bonus
{
    /// <summary>
    /// The Snowman Bridge snowman's real punches (user, 2026-12-10: "make the snowman punch with its real punch animation,
    /// left right left right if many things need to be hit with rocket punch, I mean do real rocket punch"). The bridge's
    /// snowman is the Snowman Boss's parts, standing still; the boss's own punch clips (punch_L, punch_R: the fist pulls
    /// back and swells, then thrusts out about 2.5 m) play on a hidden copy of the boss's rig, one per arm, and that arm's
    /// elbow and fist balls follow their bones the way the boss's skin does (bone x bind pose), measured from the rig's
    /// root, so the fists go exactly where the boss's go (straight out at chest height, about 2.9 m); the body and
    /// shoulders stay put (the Snow Arm Chain fills the stretched arm with snowballs). (Not from the chest or the hips:
    /// the boss leans and turns into the punch, and taking that out swung the fist up and out, play test 2026-12-10.) Each arm has its own rig, so the left can be out while the right throws.
    /// Daruma Stage drives it: Punch(arm), wait for At Peak, Hold, then Reach: the fist goes on out to the target with the
    /// arm stretching behind it like rubber (user 2026-12-10: "like Luffy" - the fist stays on the arm; the Snow Arm Chain's
    /// Stretch Balls keep the long arm joined), then snaps back; let go: the clip finishes and the arm eases back to rest. Set up by Tools > 429 Game > Gates > Set Up Snowman Bridge.
    /// </summary>
    public class SnowmanArms : MonoBehaviour
    {
        /// <summary>How the arms wait between punches.</summary>
        public enum Pose
        {
            /// <summary>Hanging down (the model's own pose).</summary>
            Rest,
            /// <summary>Both hands over his eyes (singing with his back turned, like Daruma's "it").</summary>
            CoverFace,
            /// <summary>Both fists up before his chest, ready to punch (the first frame of the boss's punch clips).</summary>
            Guard,
            /// <summary>Hands on his belly, hopping with each "ho" (laughing at the player's fall).</summary>
            Laugh
        }

        [System.Serializable]
        public class Arm
        {
            [Tooltip("The boss's punch clip for this arm (punch_L / punch_R).")]
            public AnimationClip clip;
            [Tooltip("This arm's parts that move, and the bone each follows (elbow: LowerArm, fist: Hand).")]
            public Transform[] parts = System.Array.Empty<Transform>();
            public string[] bones = System.Array.Empty<string>();
            [Tooltip("The fist (hidden while its rocket flies, when it flies off).")]
            public Renderer fist;
            [Tooltip("The shoulder ball: a stretched arm runs from it.")]
            public Transform shoulder;
        }

        [Tooltip("The boss's rigged model (Pumpkin_Boss_Z.fbx): a hidden copy per arm plays the clips.")]
        [SerializeField] private GameObject rig;
        [Tooltip("The parts' model root (Snowman): the rig sits on it, as the boss's skin sits on its parts.")]
        [SerializeField] private Transform model;
        [Tooltip("Empty: the arms are measured from the rig's root (the boss's own fist path). A bone's name: from that bone.")]
        [SerializeField] private string anchorBone = "";
        [SerializeField] private Arm left = new(), right = new();
        [Tooltip("Times the clips' speed (the boss plays its punches at 1.6).")]
        [Min(0.1f)] [SerializeField] private float speed = 1.6f;
        [Tooltip("Where in the clip the arm is stretched out furthest (0-1): the fist fires there.")]
        [Range(0.1f, 0.95f)] [SerializeField] private float peak = 0.58f;
        [Tooltip("Seconds to ease from rest into the clip and back.")]
        [Min(0.01f)] [SerializeField] private float blend = 0.15f;
        [Header("Stretch (Reach)")]
        [Tooltip("The fist's size at the end of a stretched arm, x its own (the punch swells it 2.8x).")]
        [Min(0.2f)] [SerializeField] private float reachFistSize = 1.6f;
        [Tooltip("Where the elbow goes along a stretched arm (0 = at the shoulder, 1 = at the fist).")]
        [Range(0f, 1f)] [SerializeField] private float reachElbow = 0.35f;
        [Header("Rubber wobble (user 2026-12-10: \"make the stretched arm wobble more like rubber\")")]
        [Tooltip("The arm's snowball chain: it lays its balls on the wave.")]
        [SerializeField] private SnowArmChain chain;
        [Tooltip("Waves a second running from the shoulder to the fist, and how many fit on the arm.")]
        [Min(0f)] [SerializeField] private float waveSpeed = 3.5f;
        [Min(0.25f)] [SerializeField] private float waveCount = 1.25f;
        [Tooltip("How fast a wobble dies away (per second: 4.5 = to a tenth in half a second).")]
        [Min(0f)] [SerializeField] private float waveDamping = 4.5f;
        [Tooltip("A wobble's size grows with the arm: x (length / this), from 0.3x to 1.2x.")]
        [Min(0.5f)] [SerializeField] private float waveLength = 8f;
        [Tooltip("Metres a stretched arm sags at its middle, per metre of arm.")]
        [Min(0f)] [SerializeField] private float sagPerMetre = 0.02f;
        [Tooltip("How much thinner a long stretched arm gets (0 = not at all), full at Thin Length metres.")]
        [Range(0f, 0.9f)] [SerializeField] private float thinning = 0.35f;
        [Min(3.5f)] [SerializeField] private float thinLength = 15f;
        [Header("Poses (user 2026-12-10: \"Idle pose ... both hands blocking his face. When he turns back, both hand pose before his chest for ready to throw punches\")")]
        [Tooltip("The pose the arms start in.")]
        [SerializeField] private Pose startPose = Pose.CoverFace;
        [Tooltip("Seconds to move from one pose to another.")]
        [Min(0.01f)] [SerializeField] private float poseBlend = 0.3f;
        [Tooltip("Guard: this time (s) in each arm's punch clip (0 = its first frame: fists up before the chest, elbows out; " +
                 "the punch starts and ends there).")]
        [Min(0f)] [SerializeField] private float guardTime = 0f;
        [Tooltip("Cover Face: the boss clip and time whose hands-together pose the cover starts from (clap at 0.83 s: " +
                 "the fists together before his chin); the fists are then moved onto his face.")]
        [SerializeField] private AnimationClip coverClip;
        [Min(0f)] [SerializeField] private float coverTime = 0.83f;
        [Tooltip("Cover Face: the left fist's middle and the left elbow's middle in the model (the right arm mirrors them; " +
                 "the head's middle is at 0, 2, 0, the eyes at 0, 2.07, 0.25).")]
        [SerializeField] private Vector3 coverFist = new(-0.14f, 2.06f, 0.43f);
        [SerializeField] private Vector3 coverElbow = new(-0.44f, 1.55f, 0.22f);
        [Header("Boxer bounce in the guard (user 2026-12-10: \"make the guard pose bounce a little like a boxer\")")]
        [Tooltip("Bounces a second. 0 = no bounce.")]
        [Min(0f)] [SerializeField] private float bounceRate = 2.2f;
        [Tooltip("How high his upper body hops each bounce (in the model: 1 = the model's metre; the bridge snowman is 1.47x).")]
        [Min(0f)] [SerializeField] private float bodyBounce = 0.05f;
        [Tooltip("His weight shifting from side to side, one way each bounce.")]
        [Min(0f)] [SerializeField] private float bodySway = 0.025f;
        [Tooltip("The fists bobbing a little after the body, and the one on the side he sways to poking forward.")]
        [Min(0f)] [SerializeField] private float fistBob = 0.03f;
        [Min(0f)] [SerializeField] private float fistPump = 0.06f;
        [Tooltip("The parts that hop with him. Empty: all the model's parts but the base snowball, the elbows and fists (and the Head Pivot).")]
        [SerializeField] private Transform[] bounceParts = System.Array.Empty<Transform>();
        [Header("Laugh (user 2026-12-10: \"make the snowman laugh when the player falls off\")")]
        [Tooltip("Laugh: the left fist's middle and the left elbow's middle in the model (on his belly; the right mirrors them). " +
                 "It starts from the guard frame, moved there.")]
        [SerializeField] private Vector3 laughFist = new(-0.24f, 1.32f, 0.31f);
        [SerializeField] private Vector3 laughElbow = new(-0.52f, 1.45f, 0.05f);
        [Tooltip("Ho's a second, how high his upper body hops on each, and how much more his hands bounce on his belly.")]
        [Min(0f)] [SerializeField] private float laughRate = 4.5f;
        [Min(0f)] [SerializeField] private float laughBounce = 0.04f;
        [Min(0f)] [SerializeField] private float laughHands = 0.03f;
        [Header("Shake while covering his face (user 2026-12-10: \"make the cover face pose shake a little while singing\")")]
        [Tooltip("Shakes a second. 0 = no shake.")]
        [Min(0f)] [SerializeField] private float shakeRate = 7f;
        [Tooltip("How far the hands shake side to side and up and down on his face (in the model), and his upper body with them.")]
        [Min(0f)] [SerializeField] private float shakeSide = 0.02f;
        [Min(0f)] [SerializeField] private float shakeUp = 0.015f;
        [Min(0f)] [SerializeField] private float shakeBody = 0.008f;

        private class Runner
        {
            public Arm arm;
            public Transform rigRoot;
            public PlayableGraph graph;
            public AnimationClipPlayable playable;
            public Transform[] bones;
            public int[] boneIndex;
            public Matrix4x4[] bindPoses;
            public int anchorIndex;
            public Matrix4x4 meshToRig;
            public Vector3[] restPos, restScale;
            public Quaternion[] restRot;
            // The poses (model space, per part), the pose now (base) and where a change started from.
            public Vector3[] guardPos, guardScale, coverPos, coverScale, laughPos, laughScale, basePos, baseScale, fromPos, fromScale;
            public Quaternion[] guardRot, coverRot, laughRot, baseRot, fromRot;
            public float poseT = 1f;
            public Vector3[] centre;
            public Vector3 shoulderCentre;
            public Vector3 reachPoint;
            public float reach, wobble, phase;
            public float time, weight;
            public bool playing, held, ok;
        }

        private Runner l, r;
        private Pose pose;
        private Transform[] hoppers;
        private Vector3[] hopRest;
        private float bounceWeight, bounceTime, shakeWeight, shakeTime, laughWeight, laughTime;
        private Vector3 bodyOffset;

        /// <summary>The pose the arms are in, or going to.</summary>
        public Pose Current => pose;

        /// <summary>Punches thrown (tests).</summary>
        public int Punches { get; private set; }

        private void Awake()
        {
            if (chain == null && model != null) chain = model.GetComponentInChildren<SnowArmChain>(true);
            l = Make(left, "Arm Rig L", true);
            r = Make(right, "Arm Rig R", false);
            pose = startPose;
            foreach (var run in new[] { l, r }) PoseNow(run, pose);
            FindHoppers();
        }

        // The parts that hop with him in the guard, and where they rest.
        private void FindHoppers()
        {
            var list = new System.Collections.Generic.List<Transform>();
            if (bounceParts != null && bounceParts.Length > 0) list.AddRange(bounceParts);
            else if (model != null)
            {
                foreach (Transform child in model)
                {
                    string n = child.name;
                    bool part = n == "Head Pivot" || n.StartsWith("Snowman_") && n != "Snowman_Base" &&
                                !n.StartsWith("Snowman_Elbow") && !n.StartsWith("Snowman_Fist");
                    if (part) list.Add(child);
                }
            }
            list.RemoveAll(x => x == null);
            hoppers = list.ToArray();
            hopRest = new Vector3[hoppers.Length];
            for (int i = 0; i < hoppers.Length; i++) hopRest[i] = hoppers[i].localPosition;
        }

        private Runner Make(Arm arm, string name, bool isLeft)
        {
            var run = new Runner { arm = arm };
            int n = arm.parts.Length;
            run.restPos = new Vector3[n];
            run.restRot = new Quaternion[n];
            run.restScale = new Vector3[n];
            run.centre = new Vector3[n];
            run.basePos = new Vector3[n];
            run.baseRot = new Quaternion[n];
            run.baseScale = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                if (arm.parts[i] == null) continue;
                run.centre[i] = MeshCentre(arm.parts[i]);
                run.restPos[i] = arm.parts[i].localPosition;
                run.restRot[i] = arm.parts[i].localRotation;
                run.restScale[i] = arm.parts[i].localScale;
                run.basePos[i] = run.restPos[i];
                run.baseRot[i] = run.restRot[i];
                run.baseScale[i] = run.restScale[i];
            }
            if (arm.shoulder != null) run.shoulderCentre = MeshCentre(arm.shoulder);
            if (rig == null || model == null || arm.clip == null) return run;
            var copy = Instantiate(rig, model);
            copy.name = name;
            run.rigRoot = copy.transform;
            run.rigRoot.localPosition = Vector3.zero;
            run.rigRoot.localRotation = Quaternion.identity;
            run.rigRoot.localScale = Vector3.one;
            var skin = copy.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (skin == null || skin.sharedMesh == null) return run;
            var all = skin.bones;
            run.bindPoses = skin.sharedMesh.bindposes;
            run.meshToRig = run.rigRoot.worldToLocalMatrix * skin.transform.localToWorldMatrix;
            run.anchorIndex = string.IsNullOrEmpty(anchorBone) ? -1 : System.Array.FindIndex(all, b => b != null && b.name == anchorBone);
            var index = new int[n];
            for (int i = 0; i < n; i++)
            {
                string want = i < arm.bones.Length ? arm.bones[i] : "";
                index[i] = System.Array.FindIndex(all, b => b != null && b.name == want);
            }
            run.bones = all;
            run.boneIndex = index;
            // Hidden: only its bones are wanted.
            foreach (var rend in copy.GetComponentsInChildren<Renderer>(true))
            {
                rend.enabled = false;
                Destroy(rend);
            }
            run.ok = string.IsNullOrEmpty(anchorBone) || run.anchorIndex >= 0;
            // The poses, from the boss's own clips (sampled once, before the punch graph takes the rig).
            if (run.ok)
            {
                Sample(run, arm.clip, guardTime, out run.guardPos, out run.guardRot, out run.guardScale);
                if (coverClip != null && Sample(run, coverClip, coverTime, out run.coverPos, out run.coverRot, out run.coverScale))
                    MoveOnto(run, isLeft, run.coverPos, run.coverRot, run.coverScale, coverFist, coverElbow);
                if (Sample(run, arm.clip, guardTime, out run.laughPos, out run.laughRot, out run.laughScale))
                    MoveOnto(run, isLeft, run.laughPos, run.laughRot, run.laughScale, laughFist, laughElbow);
            }
            var animator = copy.GetComponent<Animator>();
            if (animator == null) animator = copy.AddComponent<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            run.graph = PlayableGraph.Create(name);
            run.graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var output = AnimationPlayableOutput.Create(run.graph, "Punch", animator);
            run.playable = AnimationClipPlayable.Create(run.graph, arm.clip);
            run.playable.SetApplyFootIK(false);
            output.SetSourcePlayable(run.playable);
            run.graph.Play();
            return run;
        }

        private void OnDestroy()
        {
            foreach (var run in new[] { l, r }) if (run != null && run.graph.IsValid()) run.graph.Destroy();
        }

        // ------------------------------------------------------------------ the stage's side

        public bool Ready(bool leftArm) => Get(leftArm).ok;

        /// <summary>Both arms go to this pose (over Pose Blend seconds); a punch starts from it and comes back to it.</summary>
        public void SetPose(Pose next)
        {
            if (next == pose) return;
            pose = next;
            foreach (var run in new[] { l, r })
            {
                if (run == null || run.basePos == null) continue;
                run.fromPos = (Vector3[])run.basePos.Clone();
                run.fromRot = (Quaternion[])run.baseRot.Clone();
                run.fromScale = (Vector3[])run.baseScale.Clone();
                run.poseT = 0f;
            }
        }

        /// <summary>A look of one of the arms (elbow, fist, the stretched arm's chain), not of the body.</summary>
        public bool IsArm(Renderer look)
        {
            if (look == null) return false;
            if (look == left.fist || look == right.fist || (chain != null && chain.IsBall(look))) return true;
            foreach (var p in left.parts) if (p != null && look.transform.IsChildOf(p)) return true;
            foreach (var p in right.parts) if (p != null && look.transform.IsChildOf(p)) return true;
            return false;
        }

        /// <summary>Busy: punching, or its fist still out.</summary>
        public bool Busy(bool leftArm) => Get(leftArm).playing;

        /// <summary>Throws a punch with that arm (the clip from the start).</summary>
        public void Punch(bool leftArm)
        {
            var run = Get(leftArm);
            run.time = 0f;
            run.held = false;
            run.playing = true;
            Punches++;
        }

        /// <summary>Stretched out furthest: the fist fires now.</summary>
        public bool AtPeak(bool leftArm)
        {
            var run = Get(leftArm);
            return !run.ok || run.arm.clip == null || run.time >= run.arm.clip.length * peak;
        }

        /// <summary>
        /// Stretches the arm: Amount 0 = the fist where the punch puts it, 1 = at Point (world); past them (above 1 or
        /// under 0) it overshoots. The elbow goes along the stretched arm. Only while the arm is held out.
        /// </summary>
        public void Reach(bool leftArm, Vector3 point, float amount)
        {
            var run = Get(leftArm);
            run.reachPoint = point;
            run.reach = amount;
        }

        /// <summary>
        /// Shakes the arm like rubber: a wave of at least Metres (for an 8 m arm; it grows with the arm) runs along it and
        /// dies away (Wave Damping).
        /// </summary>
        public void Jiggle(bool leftArm, float metres)
        {
            var run = Get(leftArm);
            run.wobble = Mathf.Max(run.wobble, metres);
        }

        /// <summary>The fist's middle now (world).</summary>
        public Vector3 FistCentre(bool leftArm)
        {
            var run = Get(leftArm);
            int f = run.arm.parts.Length - 1;
            return f >= 0 && run.arm.parts[f] != null ? run.arm.parts[f].TransformPoint(run.centre[f]) : transform.position;
        }

        /// <summary>Holds the arm out (on), or lets the clip go on (off: it finishes and eases back).</summary>
        public void Hold(bool leftArm, bool on) => Get(leftArm).held = on;

        public Renderer Fist(bool leftArm) => Get(leftArm).arm.fist;

        private Runner Get(bool leftArm) => leftArm ? l : r;

        // A part's mesh middle in its own space (the parts' pivots sit at the model's origin).
        private static Vector3 MeshCentre(Transform part)
        {
            var filter = part.GetComponent<MeshFilter>();
            return filter != null && filter.sharedMesh != null ? filter.sharedMesh.bounds.center : Vector3.zero;
        }

        // Where a part's mesh middle is in the model, for this pose.
        private static Vector3 Centre(Vector3 pos, Quaternion rot, Vector3 scale, Vector3 centre) =>
            pos + rot * Vector3.Scale(scale, centre);

        // ------------------------------------------------------------------ poses

        // The parts where this clip at this time puts them (model space), as the boss's skin moves them.
        private bool Sample(Runner run, AnimationClip clip, float time, out Vector3[] pos, out Quaternion[] rot, out Vector3[] scale)
        {
            int n = run.arm.parts.Length;
            pos = new Vector3[n];
            rot = new Quaternion[n];
            scale = new Vector3[n];
            if (clip == null || run.rigRoot == null) { pos = null; rot = null; scale = null; return false; }
            clip.SampleAnimation(run.rigRoot.gameObject, Mathf.Clamp(time, 0f, clip.length));
            for (int i = 0; i < n; i++)
            {
                pos[i] = run.restPos[i];
                rot[i] = run.restRot[i];
                scale[i] = run.restScale[i];
                if (run.arm.parts[i] == null || run.boneIndex[i] < 0) continue;
                var now = Moved(run, run.boneIndex[i]) * Matrix4x4.TRS(run.restPos[i], run.restRot[i], run.restScale[i]);
                pos[i] = now.GetColumn(3);
                rot[i] = now.rotation;
                scale[i] = now.lossyScale;
            }
            return true;
        }

        // A bone's move now (bone x bind pose), measured from the anchor, in the model's space.
        private Matrix4x4 Moved(Runner run, int bone)
        {
            var toRig = run.rigRoot.worldToLocalMatrix;
            var meshBack = run.meshToRig.inverse;
            var anchorBack = run.anchorIndex < 0 ? Matrix4x4.identity
                : (toRig * run.bones[run.anchorIndex].localToWorldMatrix * run.bindPoses[run.anchorIndex] * meshBack).inverse;
            return anchorBack * (toRig * run.bones[bone].localToWorldMatrix * run.bindPoses[bone] * meshBack);
        }

        // A sampled pose with the fist turned and moved to Fist (the left arm's; mirrored for the right) and the elbow moved
        // to Elbow (Cover Face: onto his eyes; Laugh: onto his belly).
        private void MoveOnto(Runner run, bool isLeft, Vector3[] posePos, Quaternion[] poseRot, Vector3[] poseScale, Vector3 fist, Vector3 elbow)
        {
            var parts = run.arm.parts;
            int f = parts.Length - 1;
            if (f < 0 || parts[f] == null) return;
            var side = isLeft ? new Vector3(1f, 1f, 1f) : new Vector3(-1f, 1f, 1f);
            var fistAt = Vector3.Scale(fist, side);
            var shoulder = run.arm.shoulder != null
                ? Centre(run.arm.shoulder.localPosition, run.arm.shoulder.localRotation, run.arm.shoulder.localScale, run.shoulderCentre)
                : Vector3.up * fistAt.y;
            var from = Centre(posePos[f], poseRot[f], poseScale[f], run.centre[f]);
            var before = from - shoulder;
            var now = fistAt - shoulder;
            var turn = before.sqrMagnitude > 1e-6f && now.sqrMagnitude > 1e-6f ? Quaternion.FromToRotation(before, now) : Quaternion.identity;
            poseRot[f] = turn * poseRot[f];
            posePos[f] = fistAt - poseRot[f] * Vector3.Scale(poseScale[f], run.centre[f]);
            if (f < 1 || parts[0] == null) return;
            var elbowAt = Centre(posePos[0], poseRot[0], poseScale[0], run.centre[0]);
            posePos[0] += Vector3.Scale(elbow, side) - elbowAt;
        }

        // The pose's parts (Rest when that pose couldn't be made).
        private void Target(Runner run, Pose which, out Vector3[] pos, out Quaternion[] rot, out Vector3[] scale)
        {
            if (which == Pose.Guard && run.guardPos != null) { pos = run.guardPos; rot = run.guardRot; scale = run.guardScale; return; }
            if (which == Pose.CoverFace && run.coverPos != null) { pos = run.coverPos; rot = run.coverRot; scale = run.coverScale; return; }
            if (which == Pose.Laugh && run.laughPos != null) { pos = run.laughPos; rot = run.laughRot; scale = run.laughScale; return; }
            pos = run.restPos;
            rot = run.restRot;
            scale = run.restScale;
        }

        // Straight into a pose (no blend).
        private void PoseNow(Runner run, Pose which)
        {
            if (run == null || run.basePos == null) return;
            Target(run, which, out var pos, out var rot, out var scale);
            System.Array.Copy(pos, run.basePos, pos.Length);
            System.Array.Copy(rot, run.baseRot, rot.Length);
            System.Array.Copy(scale, run.baseScale, scale.Length);
            run.poseT = 1f;
        }

        // The pose now: on its way from where the last change started to the pose wanted.
        private void BlendPose(Runner run, float dt)
        {
            if (run.basePos == null) return;
            Target(run, pose, out var pos, out var rot, out var scale);
            if (run.poseT >= 1f || run.fromPos == null)
            {
                System.Array.Copy(pos, run.basePos, pos.Length);
                System.Array.Copy(rot, run.baseRot, rot.Length);
                System.Array.Copy(scale, run.baseScale, scale.Length);
                return;
            }
            run.poseT = Mathf.Min(1f, run.poseT + dt / poseBlend);
            float k = run.poseT * run.poseT * (3f - 2f * run.poseT);
            for (int i = 0; i < pos.Length; i++)
            {
                run.basePos[i] = Vector3.Lerp(run.fromPos[i], pos[i], k);
                run.baseRot[i] = Quaternion.Slerp(run.fromRot[i], rot[i], k);
                run.baseScale[i] = Vector3.Lerp(run.fromScale[i], scale[i], k);
            }
        }

        // ------------------------------------------------------------------ moving the parts

        // Before the Snow Arm Chain (order 1000) lays its balls along the arm.
        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            Bounce(dt);
            Step(l, dt);
            Wobble(l, true, dt);
            Step(r, dt);
            Wobble(r, false, dt);
        }

        // The boxer's bounce: in the guard his upper body hops on the beat and sways side to side (the base snowball stays
        // on the ground); the arms get the same move (Step), plus their own bob and the forward poke.
        private void Bounce(float dt)
        {
            bool on = pose == Pose.Guard && bounceRate > 0f;
            bounceWeight = Mathf.MoveTowards(bounceWeight, on ? 1f : 0f, dt / poseBlend);
            if (bounceWeight <= 0f) bounceTime = 0f;
            else bounceTime += dt;
            float w = bounceWeight * bounceWeight * (3f - 2f * bounceWeight);
            float p = Mathf.PI * bounceRate * bounceTime;
            bodyOffset = new Vector3(bodySway * Mathf.Sin(p), bodyBounce * Mathf.Abs(Mathf.Sin(p)), 0f) * w;
            // The shake while covering his face: a quick tremble side to side (two speeds, so it isn't a steady buzz).
            bool shaking = pose == Pose.CoverFace && shakeRate > 0f;
            shakeWeight = Mathf.MoveTowards(shakeWeight, shaking ? 1f : 0f, dt / poseBlend);
            if (shakeWeight <= 0f) shakeTime = 0f;
            else shakeTime += dt;
            if (shakeWeight > 0f)
            {
                float q = 2f * Mathf.PI * shakeRate * shakeTime;
                float ws = shakeWeight * shakeWeight * (3f - 2f * shakeWeight);
                bodyOffset += new Vector3(shakeBody * (0.7f * Mathf.Sin(q) + 0.3f * Mathf.Sin(1.63f * q)), 0f, 0f) * ws;
            }
            // The laugh: a quick hop on each "ho" (|sin|), the hands bouncing on his belly a little after (ArmBob).
            bool laughing = pose == Pose.Laugh && laughRate > 0f;
            laughWeight = Mathf.MoveTowards(laughWeight, laughing ? 1f : 0f, dt / poseBlend);
            if (laughWeight <= 0f) laughTime = 0f;
            else laughTime += dt;
            if (laughWeight > 0f)
            {
                float wl = laughWeight * laughWeight * (3f - 2f * laughWeight);
                bodyOffset += new Vector3(0f, laughBounce * Mathf.Abs(Mathf.Sin(Mathf.PI * laughRate * laughTime)), 0f) * wl;
            }
            if (hoppers == null) return;
            for (int i = 0; i < hoppers.Length; i++)
                if (hoppers[i] != null) hoppers[i].localPosition = hopRest[i] + bodyOffset;
        }

        // An arm's own bob in the guard (added to its pose): the fist a little after the body, the one on the side he
        // sways to poking forward; the elbow half as much.
        private Vector3 ArmBob(bool isLeft, float share)
        {
            var laugh = Vector3.zero;
            if (laughWeight > 0f)
            {
                float wl = laughWeight * laughWeight * (3f - 2f * laughWeight);
                laugh = new Vector3(0f, laughHands * Mathf.Abs(Mathf.Sin(Mathf.PI * laughRate * laughTime - 0.5f)), 0f) * (wl * share);
            }
            if (bounceWeight <= 0f) return laugh;
            float w = bounceWeight * bounceWeight * (3f - 2f * bounceWeight);
            float p = Mathf.PI * bounceRate * bounceTime;
            float side = isLeft ? -1f : 1f;
            // (Sway is +x on sin p: the right arm's side pokes then, the left's on the next bounce.)
            float poke = fistPump * Mathf.Max(0f, side * Mathf.Sin(p));
            return laugh + new Vector3(0f, -fistBob * Mathf.Cos(2f * p - 0.8f), poke) * (w * share);
        }

        // An arm's own shake on his face: side to side and up and down at different speeds, the hands a little out of step.
        private Vector3 ArmShake(bool isLeft, float share)
        {
            if (shakeWeight <= 0f) return Vector3.zero;
            float ws = shakeWeight * shakeWeight * (3f - 2f * shakeWeight);
            float q = 2f * Mathf.PI * shakeRate * shakeTime + (isLeft ? 0f : 1.3f);
            return new Vector3(shakeSide * Mathf.Sin(q), shakeUp * Mathf.Sin(1.7f * q + 0.5f), 0f) * (ws * share);
        }

        private void Step(Runner run, float dt)
        {
            if (run == null || !run.ok) return;
            BlendPose(run, dt);
            if ((bounceWeight > 0f || laughWeight > 0f) && run.basePos != null)
            {
                int last = run.basePos.Length - 1;
                bool isLeft = run == l;
                for (int i = 0; i <= last; i++) run.basePos[i] += ArmBob(isLeft, i == last ? 1f : 0.5f);
            }
            if (shakeWeight > 0f && run.basePos != null)
            {
                int last = run.basePos.Length - 1;
                bool isLeft = run == l;
                for (int i = 0; i <= last; i++) run.basePos[i] += ArmShake(isLeft, i == last ? 1f : 0.4f);
            }
            if (run.playing)
            {
                if (!run.held) run.time += dt * speed;
                if (run.time >= run.arm.clip.length)
                {
                    run.time = run.arm.clip.length;
                    run.playing = false;
                }
            }
            // Eases into the clip as it starts and back to the pose after it.
            run.weight = Mathf.MoveTowards(run.weight, run.playing ? 1f : 0f, dt / blend);
            var parts = run.arm.parts;
            if (run.weight <= 0f)
            {
                for (int i = 0; i < parts.Length; i++)
                {
                    if (parts[i] == null) continue;
                    parts[i].localPosition = run.basePos[i] + bodyOffset;
                    parts[i].localRotation = run.baseRot[i];
                    parts[i].localScale = run.baseScale[i];
                }
                return;
            }
            run.playable.SetTime(run.time);
            run.graph.Evaluate(0f);
            // Each part as the boss's skin moves it (bone x bind pose), measured from the anchor: the arm swings, the
            // body stays.
            float w = run.weight * run.weight * (3f - 2f * run.weight);
            for (int i = 0; i < parts.Length; i++)
            {
                var part = parts[i];
                int b = run.boneIndex[i];
                if (part == null || b < 0) continue;
                var move = Moved(run, b);
                var rest = Matrix4x4.TRS(run.restPos[i], run.restRot[i], run.restScale[i]);
                var now = move * rest;
                var pos = (Vector3)now.GetColumn(3);
                var scale = now.lossyScale;
                var rot = now.rotation;
                part.localPosition = Vector3.Lerp(run.basePos[i], pos, w) + bodyOffset;
                part.localRotation = Quaternion.Slerp(run.baseRot[i], rot, w);
                part.localScale = Vector3.Lerp(run.baseScale[i], scale, w);
            }
            if (run.held && Mathf.Abs(run.reach) > 0.0001f) Stretch(run);
        }

        // Reach: the fist out to the point (aimed along the arm, back to Reach Fist Size), the elbow along the arm.
        private void Stretch(Runner run)
        {
            var parts = run.arm.parts;
            int f = parts.Length - 1;
            if (f < 0 || parts[f] == null || model == null) return;
            var fist = parts[f];
            var shoulder = run.arm.shoulder != null
                ? Centre(run.arm.shoulder.localPosition, run.arm.shoulder.localRotation, run.arm.shoulder.localScale, run.shoulderCentre)
                : Vector3.zero;
            var from = Centre(fist.localPosition, fist.localRotation, fist.localScale, run.centre[f]);
            var target = model.InverseTransformPoint(run.reachPoint);
            var to = Vector3.LerpUnclamped(from, target, run.reach);
            var before = from - shoulder;
            var now = to - shoulder;
            var turn = before.sqrMagnitude > 1e-6f && now.sqrMagnitude > 1e-6f ? Quaternion.FromToRotation(before, now) : Quaternion.identity;
            var rot = turn * fist.localRotation;
            var scale = Vector3.Lerp(fist.localScale, run.restScale[f] * reachFistSize, Mathf.Clamp01(run.reach));
            fist.localRotation = rot;
            fist.localScale = scale;
            fist.localPosition = to - rot * Vector3.Scale(scale, run.centre[f]);
            if (f < 1 || parts[0] == null) return;
            // The elbow: along the stretched arm (Wobble puts it on the wave).
            var elbow = parts[0];
            var at = Centre(elbow.localPosition, elbow.localRotation, elbow.localScale, run.centre[0]);
            var line = shoulder + now * reachElbow;
            var want = Vector3.Lerp(at, line, Mathf.Clamp01(run.reach));
            elbow.localPosition += want - at;
        }

        // The rubber wave: dies away, runs along the arm; the elbow rides it, the chain lays its balls on it.
        private void Wobble(Runner run, bool isLeft, float dt)
        {
            if (run == null) return;
            run.wobble *= Mathf.Exp(-waveDamping * dt);
            if (run.wobble < 0.005f) run.wobble = 0f;
            run.phase = Mathf.Repeat(run.phase + dt * waveSpeed * 2f * Mathf.PI, 2f * Mathf.PI);
            var wave = default(SnowArmChain.Wave);
            var parts = run.arm.parts;
            int f = parts.Length - 1;
            float stretch = run.held ? Mathf.Clamp01(run.reach) : 0f;
            if (run.ok && run.weight > 0f && f >= 1 && parts[0] != null && parts[f] != null && run.arm.shoulder != null &&
                (run.wobble > 0f || stretch > 0f))
            {
                var s = run.arm.shoulder.TransformPoint(run.shoulderCentre);
                var span = parts[f].TransformPoint(run.centre[f]) - s;
                float length = span.magnitude;
                if (length > 0.01f)
                {
                    wave.amount = run.wobble * Mathf.Clamp(length / waveLength, 0.3f, 1.2f);
                    wave.phase = run.phase;
                    wave.count = waveCount;
                    wave.sag = sagPerMetre * length * stretch;
                    wave.thick = Mathf.Lerp(1f, 1f - thinning, Mathf.Clamp01((length - 3f) / (thinLength - 3f)) * stretch);
                    var elbow = parts[0];
                    float u = Vector3.Dot(elbow.TransformPoint(run.centre[0]) - s, span) / (length * length);
                    elbow.position += SnowArmChain.WaveOffset(wave, span / length, u);
                }
            }
            if (chain == null) return;
            if (isLeft) chain.leftWave = wave;
            else chain.rightWave = wave;
        }
    }
}
