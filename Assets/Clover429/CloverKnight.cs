using System;
using System.Collections.Generic;
using Game.Combat;
using Game.Weapons;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.EventSystems;
using UnityEngine.Playables;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Clover429
{
    /// <summary>
    /// The Knight on the pause screen's plinth ("You"): a copy of the Knight's bare body (Pie_Knight.fbx, the user
    /// 2026-12-23: naked at first, we are looking for the gear), for looking at only, sized as the full Knight (Knight.fbx).
    /// It has no scripts, physics, lights, sounds or camera, and it is drawn straight in the menu (no second camera).
    /// It wears only the armor pieces the save slot owns (Knight Armor: for good since 2026-12-28, gone with Reset Progress)
    /// and holds a copy of the sword or shield (Legendary Gear: the legendary and the wooden ones) the player holds, in
    /// the same hand. No clover badges on it (user 2026-12-23).
    /// It stands in its Idle clip on unscaled time (the menu stops the game) and only while the menu shows. Drag across
    /// it to turn it; tap the helmet for a nod, the sword arm for a flourish; left alone a while it sways gently.
    /// Nothing here spends, resets, leaves or starts anything. Reduced Motion: it stands still (turning still works).
    /// If the model can't be built, the screen keeps the Knight pictures (CloverPause's fallback).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CloverKnight : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerClickHandler
    {
        // How a held copy sits: on its bone, turned from its own space to the model's, its grip point and size.
        private sealed class Grip
        {
            public Transform bone;
            public Quaternion turn;
            public Vector3 point;
            public Vector3 at;
            public float size;
        }

        [Serializable]
        public sealed class Piece
        {
            [Tooltip("The Knight Armor id: Helmet, Chest, Bracers, Boots.")]
            public string id = "Helmet";
            [Tooltip("Its model, made in the Knight's own space (Models/Knight_Armors).")]
            public GameObject model;
            [Tooltip("The bone it moves with.")]
            public string bone = "mixamorig:Head";
            [Tooltip("Its mesh with the Knight's own bones and weights: it bends with him (Clover Knight > Weight The Armor). " +
                     "Empty: it hangs stiff on the bone above.")]
            public Mesh skinned;
            [Tooltip("A little bigger than the body under it, so the two never flicker through each other.")]
            [Range(1f, 1.1f)] public float grow = 1.02f;
            [Tooltip("Bracers: the two cuffs (left, right), each centred on itself, put round the forearms between elbow " +
                     "and wrist (the bracer model isn't made in the Knight's space). Empty: the model is used as it is.")]
            public Mesh[] cuffs = Array.Empty<Mesh>();
            [Tooltip("Cuffs: how far from the elbow (0) to the wrist (1).")]
            [Range(0f, 1f)] public float along = 0.6f;
        }

        [Tooltip("The full Knight (Knight.fbx): only its size is used, so the bare body stands as big as he always did.")]
        [SerializeField] private GameObject model;
        [Tooltip("The Knight's bare body, no armor (Models/Knight_Armors/Pie_Knight.fbx, the pieces' own space): what " +
                 "stands on the plinth. Empty: the full Knight stands there.")]
        [SerializeField] private GameObject bareModel;
        [SerializeField] private AnimationClip idle;
        [SerializeField] private AnimationClip flourish;
        [Tooltip("Parts of the model left out (the opening's pipe).")]
        [SerializeField] private string[] leaveOut = { "Cay_boong" };
        [SerializeField] private Piece[] armor = Array.Empty<Piece>();
        [Tooltip("His bare body without the feet, while he wears the boots: the skin of his heels bends with the shins and would " +
                 "come through (Clover Knight > Weight The Armor). Empty: the whole body, always.")]
        [SerializeField] private Mesh bodyInBoots;

        [Header("Held gear (copies of what the player holds), as in the approved Knight picture")]
        [Tooltip("Sword: its grip on the hand that holds it (Left/Right put in for *).")]
        [SerializeField] private string swordBone = "mixamorig:*Hand";
        [Tooltip("Where its grip sits from the bone, model metres (x: out to his side, y up, z forward).")]
        [SerializeField] private Vector3 swordAt = new(0.04f, 0f, 0.1f);
        [Tooltip("Where the blade points, in the model's space (x: out to his side, y up, z forward).")]
        [SerializeField] private Vector3 swordPoints = new(0.45f, 1f, 0.45f);
        [Tooltip("Its longest side, model metres (the Knight is 0.94).")]
        [SerializeField] private float swordSize = 0.5f;
        [Tooltip("Shield: its middle off the forearm that holds it.")]
        [SerializeField] private string shieldBone = "mixamorig:*ForeArm";
        [SerializeField] private Vector3 shieldAt = new(0.08f, 0f, 0.05f);
        [Tooltip("Where its face looks, in the model's space (x: out to his side, z forward).")]
        [SerializeField] private Vector3 shieldFaces = new(0.55f, 0f, 0.85f);
        [SerializeField] private float shieldSize = 0.42f;

        [Header("Look and feel")]
        [Tooltip("Its height on the screen (screen units, 0.001 m each).")]
        [SerializeField] private float height = 290f;
        [Tooltip("Turned towards the menu: 180 faces the player straight on.")]
        [SerializeField] private float facing = 158f;
        [Tooltip("Air between the back of the figure and the shield (screen units). The whole figure stands in front of " +
                 "the shield's face, however it is turned: a part behind it would be drawn over by the recess.")]
        [SerializeField] private float standOut = 6f;
        [SerializeField] private float turnPerUnit = 0.45f;
        [SerializeField] private float swayAfter = 6f;
        [SerializeField] private float swayDegrees = 14f;
        [SerializeField] private float nodDegrees = 16f;

        private readonly List<(string id, GameObject part)> worn = new();
        private readonly Dictionary<LegendaryGear, GameObject> held = new();
        private readonly Dictionary<GameObject, Grip> grips = new();
        private readonly List<LegendaryGear> gone = new();
        private Transform root;
        private Transform headBone;
        private Transform swordHand;
        private SkinnedMeshRenderer skin;
        private Mesh wholeBody;
        private PlayableGraph graph;
        private AnimationMixerPlayable mixer;
        private AnimationClipPlayable idlePlay;
        private AnimationClipPlayable actPlay;
        private float modelScale = 1f;
        private float depth;
        private Vector3 eye;
        private bool eyeKnown;
        private float yaw;
        private float lastTouch;
        private float nodAt = -10f;
        private float actAt = -10f;
        private float dragged;
        private bool built;

        /// <summary>Built and showing the model (false: use the pictures).</summary>
        public bool Ready => built;

        /// <summary>Builds the model under this object (the stage on the plinth). False if anything is missing.</summary>
        public bool Build()
        {
            if (built) return true;
            if (model == null || idle == null) return false;

            try
            {
                var holder = (RectTransform)transform;
                // The full Knight, measured (without the parts left out) for the size and reach, then gone.
                Bounds bounds;
                {
                    var full = Instantiate(model, holder, false);
                    foreach (var name in leaveOut)
                    {
                        var part = Find(full.transform, name);
                        if (part != null) part.gameObject.SetActive(false);
                    }
                    bounds = MeshBounds(full.transform);
                    DestroyImmediate(full);
                }
                var copy = Instantiate(bareModel != null ? bareModel : model, holder, false);
                copy.name = "Knight Model";
                root = copy.transform;
                Strip(copy);
                foreach (var name in leaveOut)
                {
                    var part = Find(root, name);
                    if (part != null) part.gameObject.SetActive(false);
                }

                // Size: the full Knight's height to the screen's (from its meshes: the menu is still hidden here, and a
                // hidden renderer has no bounds).
                float tall = bounds.size.y > 0.01f ? bounds.size.y : 1f;
                modelScale = height / Mathf.Max(0.01f, tall);
                root.localScale = Vector3.one * modelScale;
                // Far enough out that no part goes behind the shield while it faces the player or sways (Facing +- 20
                // degrees). Turned further by a drag, its back may dip behind the shield's face for a moment.
                float reach = 0f;
                for (int a = -20; a <= 20; a += 5)
                    for (int i = 0; i < 4; i++)
                    {
                        var corner = new Vector3((i & 1) == 0 ? bounds.min.x : bounds.max.x, 0f, (i & 2) == 0 ? bounds.min.z : bounds.max.z);
                        reach = Mathf.Max(reach, (Quaternion.Euler(0f, facing + a, 0f) * corner).z);
                    }
                depth = reach * modelScale + standOut;
                root.localPosition = new Vector3(0f, 0f, -depth);
                skin = copy.GetComponentInChildren<SkinnedMeshRenderer>(true);
                wholeBody = skin != null ? skin.sharedMesh : null;
                yaw = facing;
                root.localRotation = Quaternion.Euler(0f, yaw, 0f);

                headBone = Find(root, "mixamorig:Head");
                swordHand = Find(root, swordBone.Replace("*", "Right"));

                // In its rest pose now: the armor goes on where they belong, then follow their bones.
                foreach (var piece in armor)
                {
                    if (piece == null || piece.model == null) continue;
                    var look = KnightArmorSettings.Instance != null ? KnightArmorSettings.Instance.Find(piece.id) : null;
                    if (look != null && look.wornPaint != null && MakeSkinned(piece.id, look.worn, look.wornPaint)) continue;
                    var shown = piece.model.GetComponentInChildren<MeshRenderer>(true);
                    if (MakeSkinned(piece.id, piece.skinned, shown != null ? shown.sharedMaterials : skin != null ? skin.sharedMaterials : null)) continue;
                    if (piece.cuffs != null && piece.cuffs.Length >= 2)
                    {
                        MakeCuffs(piece);
                        continue;
                    }
                    var made = Visual(piece.model, root, "Armor " + piece.id);
                    // Made in the Knight's own space: it sits where the body is in its rest pose (grown round the body's
                    // middle), then follows its bone.
                    var grow = Matrix4x4.Translate(bounds.center) * Matrix4x4.Scale(Vector3.one * piece.grow) * Matrix4x4.Translate(-bounds.center);
                    OnBone(made.transform, Find(root, piece.bone), grow);
                    made.name = piece.id;
                    made.SetActive(false);
                    worn.Add((piece.id, made));
                }

                SetLayer(root, gameObject.layer);
                MakeGraph(copy);
                built = true;
                return true;
            }
            catch (Exception problem)
            {
                Debug.LogException(problem, this);
                if (root != null) Destroy(root.gameObject);
                root = null;
                return false;
            }
        }

        /// <summary>
        /// Where the eyes are, in the parent's space (the shield's page), when the menu opens. The figure stands out of the
        /// shield; it is moved along the line from the eyes, and made smaller by as much, so from there it looks exactly
        /// as if it stood on the plinth at its set size (not lower and bigger, over the nameplate).
        /// </summary>
        public void ViewFrom(Vector3 eyeInParent)
        {
            if (!built) return;
            var stand = transform.localPosition;
            float away = stand.z - eyeInParent.z;
            if (away < depth + 50f)
            {
                eyeKnown = false;
                root.localPosition = new Vector3(0f, 0f, -depth);
                root.localScale = Vector3.one * modelScale;
                return;
            }
            eye = eyeInParent;
            eyeKnown = true;
            float t = depth / away;
            var shift = (eyeInParent - stand) * t;
            root.localPosition = new Vector3(shift.x, shift.y, -depth);
            root.localScale = Vector3.one * (modelScale * (1f - t));
        }

        /// <summary>Puts on what the player has now: the save slot's armor, the legendary gear held.</summary>
        public void Dress()
        {
            if (!built) return;
            foreach (var (id, part) in worn)
                if (part != null) part.SetActive(KnightArmor.Has(id));
            if (skin != null && bodyInBoots != null) skin.sharedMesh = KnightArmor.Has("Boots") ? bodyInBoots : wholeBody;

            // What the player holds now: a copy in the same hand, made once per held thing.
            foreach (var pair in held)
                if (pair.Value != null) pair.Value.SetActive(false);
            foreach (var gear in FindObjectsByType<LegendaryGear>(FindObjectsSortMode.None))
            {
                if (!InHand(gear, out bool left)) continue;
                if (!held.TryGetValue(gear, out var copy) || copy == null)
                {
                    bool isShield = IsShield(gear);
                    copy = Hold(gear, isShield, left);
                    held[gear] = copy;

                }
                if (copy == null) continue;
                Pose(copy);
                copy.SetActive(true);
            }
            // Copies of things gone from the world go too.
            gone.Clear();
            foreach (var pair in held)
                if (pair.Key == null) gone.Add(pair.Key);
            foreach (var key in gone)
            {
                if (held[key] != null)
                {
                    grips.Remove(held[key]);
                    Destroy(held[key]);
                }
                held.Remove(key);
            }
        }

        // A piece with the rig's weights: on the body's own bones, so it bends with him. False: it has none (or another rig's).
        private bool MakeSkinned(string id, Mesh mesh, params Material[] paint)
        {
            if (mesh == null || skin == null || mesh.bindposes.Length != skin.bones.Length) return false;
            var go = new GameObject(id);
            go.transform.SetParent(skin.transform.parent, false);
            go.transform.SetLocalPositionAndRotation(skin.transform.localPosition, skin.transform.localRotation);
            go.transform.localScale = skin.transform.localScale;
            var r = go.AddComponent<SkinnedMeshRenderer>();
            r.sharedMesh = mesh;
            r.bones = skin.bones;
            r.rootBone = skin.rootBone;
            r.sharedMaterials = paint;
            Quiet(r);
            go.SetActive(false);
            worn.Add((id, go));
            return true;
        }

        // The bracers: each cuff round its forearm between the elbow and the wrist (rest pose), its top up the arm.
        private void MakeCuffs(Piece piece)
        {
            var shown = piece.model.GetComponentInChildren<MeshRenderer>(true);
            for (int i = 0; i < 2; i++)
            {
                string side = i == 0 ? "Left" : "Right";
                var arm = Find(root, "mixamorig:" + side + "ForeArm");
                var hand = Find(root, "mixamorig:" + side + "Hand");
                if (piece.cuffs[i] == null || !RestOf(arm, out var elbow) || !RestOf(hand, out var wrist)) continue;
                var cuff = new GameObject(piece.id + " " + side);
                cuff.AddComponent<MeshFilter>().sharedMesh = piece.cuffs[i];
                var r = cuff.AddComponent<MeshRenderer>();
                if (shown != null) r.sharedMaterials = shown.sharedMaterials;
                Quiet(r);
                var pose = Matrix4x4.TRS(Vector3.Lerp(elbow, wrist, piece.along), Quaternion.FromToRotation(Vector3.down, wrist - elbow),
                                         Vector3.one * piece.grow);
                OnBone(cuff.transform, arm, pose);
                cuff.SetActive(false);
                worn.Add((piece.id, cuff));
            }
        }

        // A bone's place in the model's rest pose (from the skin's bind poses), in the model's space.
        private bool RestOf(Transform bone, out Vector3 at)
        {
            at = default;
            int index = bone != null && skin != null ? Array.IndexOf(skin.bones, bone) : -1;
            if (index < 0 || index >= skin.sharedMesh.bindposes.Length) return false;
            var skinInRoot = root.worldToLocalMatrix * skin.transform.localToWorldMatrix;
            at = (skinInRoot * skin.sharedMesh.bindposes[index].inverse).GetColumn(3);
            return true;
        }

        /// <summary>What the My Knight page lists: a sword and a shield (Legendary Gear) in the player's hands.</summary>
        public static void Holding(out bool sword, out bool shield)
        {
            sword = false;
            shield = false;
            foreach (var gear in FindObjectsByType<LegendaryGear>(FindObjectsSortMode.None))
            {
                if (!InHand(gear, out _)) continue;
                if (IsShield(gear)) shield = true;
                else sword = true;
            }
        }

        private static bool IsShield(LegendaryGear gear) => gear.name.IndexOf("Shield", StringComparison.OrdinalIgnoreCase) >= 0;

        // Held by a hand (not kept in a wrist or other socket).
        private static bool InHand(LegendaryGear gear, out bool left)
        {
            left = false;
            if (!gear.TryGetComponent<XRGrabInteractable>(out var grab) || !grab.isSelected) return false;
            foreach (var by in grab.interactorsSelecting)
            {
                if (by is XRSocketInteractor) continue;
                left = by.handedness == InteractorHandedness.Left;
                return true;
            }
            return false;
        }

        private void OnEnable()
        {
            lastTouch = Time.unscaledTime;
            if (!built) return;
            yaw = facing;
            root.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Dress();
            if (graph.IsValid())
            {
                mixer.SetInputWeight(0, 1f);
                mixer.SetInputWeight(1, 0f);
                graph.Play();
            }
        }

        private void OnDisable()
        {
            if (graph.IsValid()) graph.Stop();
        }

        private void OnDestroy()
        {
            if (graph.IsValid()) graph.Destroy();
        }

        private void LateUpdate()
        {
            if (!built) return;
            float now = Time.unscaledTime;
            bool still = CloverKey.ReducedMotion;

            if (graph.IsValid())
            {
                // Reduced Motion: the idle pose holds still.
                idlePlay.SetSpeed(still ? 0f : 1f);
                float act = flourish != null && !still ? Mathf.Clamp01((now - actAt) / 0.15f) * Mathf.Clamp01((actAt + flourish.length - now) / 0.25f) : 0f;
                mixer.SetInputWeight(0, 1f - act);
                mixer.SetInputWeight(1, act);
            }

            // Left alone: a gentle sway, back to where it was turned.
            float sway = !still && now - lastTouch > swayAfter ? Mathf.Sin((now - lastTouch - swayAfter) * 0.6f) * swayDegrees : 0f;
            root.localRotation = Quaternion.Euler(0f, yaw + sway, 0f);

            // The nod, after the clip has posed the head.
            float nod = now - nodAt;
            if (!still && headBone != null && nod < 0.7f)
            {
                float angle = Mathf.Sin(nod / 0.7f * Mathf.PI * 2f) * nodDegrees * (1f - nod / 0.7f);
                headBone.rotation = Quaternion.AngleAxis(angle, root.right) * headBone.rotation;
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            dragged = 0f;
            lastTouch = Time.unscaledTime;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!built) return;
            dragged += Mathf.Abs(eventData.delta.x) + Mathf.Abs(eventData.delta.y);
            yaw -= eventData.delta.x * turnPerUnit;
            lastTouch = Time.unscaledTime;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!built || dragged > 8f) return;
            lastTouch = Time.unscaledTime;
            // Where on the Knight: compared on the screen's plane (the ray meets the stage behind the model).
            var page = (RectTransform)transform;
            Vector2 at = page.InverseTransformPoint(eventData.pointerCurrentRaycast.worldPosition);
            float head = headBone != null ? Vector2.Distance(at, OnShield(headBone.position + root.TransformVector(Vector3.up * 0.25f))) : float.MaxValue;
            float hand = swordHand != null ? Vector2.Distance(at, OnShield(swordHand.position)) : float.MaxValue;
            if (head < 80f && head <= hand) Nod();
            else if (hand < 70f) Flourish();
        }

        // Where a point of the figure shows on the shield's face (this object's space): seen from the eyes when known.
        private Vector2 OnShield(Vector3 world)
        {
            var p = transform.InverseTransformPoint(world);
            if (!eyeKnown) return p;
            var e = eye - transform.localPosition;
            float t = e.z / (e.z - p.z);
            return (Vector2)(e + (p - e) * t);
        }

        /// <summary>A nod (also for tests).</summary>
        public void Nod() => nodAt = Time.unscaledTime;

        /// <summary>A small flourish with the sword arm (also for tests).</summary>
        public void Flourish()
        {
            if (flourish == null || !actPlay.IsValid()) return;
            actAt = Time.unscaledTime;
            actPlay.SetTime(0);
        }

        private void MakeGraph(GameObject copy)
        {
            if (!copy.TryGetComponent<Animator>(out var animator)) animator = copy.AddComponent<Animator>();
            animator.runtimeAnimatorController = null;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            graph = PlayableGraph.Create("Clover Knight");
            graph.SetTimeUpdateMode(DirectorUpdateMode.UnscaledGameTime);
            var output = AnimationPlayableOutput.Create(graph, "Pose", animator);
            mixer = AnimationMixerPlayable.Create(graph, 2);
            idlePlay = AnimationClipPlayable.Create(graph, idle);
            actPlay = AnimationClipPlayable.Create(graph, flourish != null ? flourish : idle);
            graph.Connect(idlePlay, 0, mixer, 0);
            graph.Connect(actPlay, 0, mixer, 1);
            mixer.SetInputWeight(0, 1f);
            output.SetSourcePlayable(mixer);
        }

        // Puts a part made in the model's rest-pose space (pose: its place there) on a bone, so it follows the bone.
        // The copy's bones aren't in the rest pose when it's made (the model's file pose), so the bone's rest place
        // comes from the skin's bind poses. No bone: it stays with the model as placed.
        private void OnBone(Transform part, Transform bone, Matrix4x4 pose)
        {
            int index = bone != null && skin != null ? Array.IndexOf(skin.bones, bone) : -1;
            Matrix4x4 local = pose;
            if (index >= 0 && index < skin.sharedMesh.bindposes.Length)
            {
                var skinInRoot = root.worldToLocalMatrix * skin.transform.localToWorldMatrix;
                var boneRest = skinInRoot * skin.sharedMesh.bindposes[index].inverse;
                part.SetParent(bone, false);
                local = boneRest.inverse * pose;
            }
            else part.SetParent(root, false);
            part.localPosition = local.GetColumn(3);
            part.localRotation = local.rotation;
            part.localScale = local.lossyScale;
        }

        // The meshes' bounds in the model's own space (its rest pose), shown parts only.
        private static Bounds MeshBounds(Transform top)
        {
            var b = new Bounds();
            bool any = false;
            var toTop = top.worldToLocalMatrix;
            foreach (var r in top.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.gameObject.activeSelf) continue;
                Mesh mesh = r is SkinnedMeshRenderer skin ? skin.sharedMesh : r.TryGetComponent<MeshFilter>(out var f) ? f.sharedMesh : null;
                if (mesh == null) continue;
                var m = toTop * r.transform.localToWorldMatrix;
                var mb = mesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = m.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
                    if (!any) b = new Bounds(corner, Vector3.zero);
                    else b.Encapsulate(corner);
                    any = true;
                }
            }
            return b;
        }

        // A copy of a held thing for the hand that holds it, turned as in the approved picture. Its own shape decides how:
        // the longest side is the blade (or the shield's height), the thinnest the blade's flat (the shield's face); the
        // grab point (XR attach) marks the grip, so the blade points away from it and the shield faces away from the hand.
        private GameObject Hold(LegendaryGear gear, bool isShield, bool left)
        {
            var bone = Find(root, (isShield ? shieldBone : swordBone).Replace("*", left ? "Left" : "Right"));
            if (bone == null) return null;
            var made = Visual(gear.gameObject, bone, "Held " + gear.name);
            var top = gear.transform;
            var b = new Bounds();
            bool any = false;
            foreach (var f in made.GetComponentsInChildren<MeshFilter>(true))
            {
                var m = Matrix4x4.TRS(f.transform.localPosition, f.transform.localRotation, f.transform.localScale);
                var mb = f.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = m.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
                    if (!any) b = new Bounds(corner, Vector3.zero);
                    else b.Encapsulate(corner);
                    any = true;
                }
            }
            if (!any)
            {
                Destroy(made);
                return null;
            }

            // Its grip, in its own space: the XR grab point if it has one off its middle, else the middle.
            var grab = gear.GetComponent<XRGrabInteractable>();
            var attach = grab != null && grab.attachTransform != null ? grab.attachTransform : null;
            var grip = attach != null ? top.InverseTransformPoint(attach.position) : b.center;
            var size = b.size;
            int longest = size.x >= size.y && size.x >= size.z ? 0 : size.y >= size.z ? 1 : 2;
            int thinnest = size.x <= size.y && size.x <= size.z ? 0 : size.y <= size.z ? 1 : 2;
            if (thinnest == longest) thinnest = (longest + 1) % 3;
            var along = Axis(longest);
            var across = Axis(thinnest);
            float side = left ? -1f : 1f;
            Vector3 up, forward;
            if (isShield)
            {
                // Face away from the hand; top the way the grab point's up goes.
                if (b.center[thinnest] - grip[thinnest] < 0f) across = -across;
                if (attach != null && Vector3.Dot(top.InverseTransformDirection(attach.up), along) < 0f) along = -along;
                up = Vector3.up;
                forward = Vector3.Scale(shieldFaces, new Vector3(side, 1f, 1f)).normalized;
                grip = b.center;
            }
            else
            {
                // The blade is the far end from the grip.
                if (b.max[longest] - grip[longest] < grip[longest] - b.min[longest]) along = -along;
                up = Vector3.Scale(swordPoints, new Vector3(side, 1f, 1f)).normalized;
                forward = Vector3.forward;
            }
            var turn = Quaternion.LookRotation(forward, up) * Quaternion.Inverse(Quaternion.LookRotation(across, along));
            grips[made] = new Grip
            {
                bone = bone,
                turn = turn,
                point = grip,
                at = Vector3.Scale(isShield ? shieldAt : swordAt, new Vector3(side, 1f, 1f)),
                size = (isShield ? shieldSize : swordSize) / Mathf.Max(1e-6f, size[longest]),
            };
            SetLayer(made.transform, gameObject.layer);
            made.SetActive(false);
            return made;
        }

        // Puts a held copy where its grip is now: the bone moves with the clip, the copy keeps the model's directions.
        private void Pose(GameObject copy)
        {
            if (!grips.TryGetValue(copy, out var g) || g.bone == null) return;
            float scale = g.size * root.lossyScale.x;
            var rotation = root.rotation * g.turn;
            var at = g.bone.position + root.TransformVector(g.at);
            copy.transform.SetPositionAndRotation(at - rotation * (g.point * scale), rotation);
            copy.transform.localScale = Vector3.one * (scale / Mathf.Max(1e-9f, g.bone.lossyScale.x));
        }

        private static Vector3 Axis(int i) => i == 0 ? Vector3.right : i == 1 ? Vector3.up : Vector3.forward;

        // A copy of only what can be seen: meshes and their materials, nothing that runs.
        private static GameObject Visual(GameObject source, Transform parent, string name)
        {
            var made = new GameObject(name);
            made.transform.SetParent(parent, false);
            var top = source.transform;
            foreach (var filter in source.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null || !filter.TryGetComponent<MeshRenderer>(out var shown) || !shown.enabled) continue;
                if (!filter.gameObject.activeSelf && filter.transform != top) continue;
                var part = new GameObject(filter.name);
                part.transform.SetParent(made.transform, false);
                var m = top.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                part.transform.localPosition = m.GetColumn(3);
                part.transform.localRotation = m.rotation;
                part.transform.localScale = m.lossyScale;
                part.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                var r = part.AddComponent<MeshRenderer>();
                r.sharedMaterials = shown.sharedMaterials;
                Quiet(r);
            }
            foreach (var skin in source.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (skin.sharedMesh == null) continue;
                var part = new GameObject(skin.name);
                part.transform.SetParent(made.transform, false);
                var m = top.worldToLocalMatrix * skin.transform.localToWorldMatrix;
                part.transform.localPosition = m.GetColumn(3);
                part.transform.localRotation = m.rotation;
                part.transform.localScale = m.lossyScale;
                part.AddComponent<MeshFilter>().sharedMesh = skin.sharedMesh;
                var r = part.AddComponent<MeshRenderer>();
                r.sharedMaterials = skin.sharedMaterials;
                Quiet(r);
            }
            return made;
        }

        // Only meshes stay on the model copy: no animator controller, scripts, physics, lights, sounds or effects.
        private static void Strip(GameObject copy)
        {
            var all = copy.GetComponentsInChildren<Component>(true);
            for (int pass = 0; pass < 3; pass++)
                for (int i = all.Length - 1; i >= 0; i--)
                {
                    var c = all[i];
                    if (c == null || c is Transform || c is MeshFilter || c is Renderer || c is Animator) continue;
                    if (c is ParticleSystem) c.gameObject.SetActive(false);
                    DestroyImmediate(c);
                }
            foreach (var r in copy.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) r.enabled = false;
                Quiet(r);
            }
        }

        private static void Quiet(Renderer r)
        {
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            if (r is SkinnedMeshRenderer skin) skin.updateWhenOffscreen = true;
        }

        private static void SetLayer(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            for (int i = 0; i < t.childCount; i++) SetLayer(t.GetChild(i), layer);
        }

        private static Transform Find(Transform t, string name)
        {
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++)
            {
                var found = Find(t.GetChild(i), name);
                if (found != null) return found;
            }
            return null;
        }
    }
}
