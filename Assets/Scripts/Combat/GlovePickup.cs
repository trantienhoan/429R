using System.Collections.Generic;
using Game.Menus;
using Unity.XR.CoreUtils;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// The pair of gloves hanging from the Knight's boong at the start (user, 2026-11-12): a kind picked at random each
    /// run (Gloves, Glove Kinds), tied by their cuffs to a short string so they hang down and swing a little whatever the
    /// Knight does. The player picks them up just by touching them, with a hand or the body, as they walk past: a puff and
    /// a sound, the pair is gone from the boong, and both hands are gloved for the run (grip + trigger pops a glove on).
    /// The Knight wears his pair's colour (Glove Kinds' Knight paint: green Throwing, red Boxing, blue Soldier), and a hard
    /// hit on him (Tip Board) changes him and the pair to the next kind (Next Kind; user, 2026-12-09).
    /// The first time in a save slot a short tutorial says how to punch with them (Show Tutorial). If the player already
    /// wears gloves this run (a save resumed at the very start), the Knight carries none. Walked past without a touch:
    /// no gloves this run.
    /// Goes on "Hanging Gloves" under the Knight's boong (Knight.prefab: Cay_boong); Tools > 429 Game > Combat > Set Up
    /// Gloves puts it there. Its children: Pivot (what swings, in metres; String, Left Slot and Right Slot under it: the
    /// gloves hang by their cuffs from the slots). Anything called "Preview" under it is only for seeing it in Prefab
    /// Mode: it goes when the game starts.
    /// The Fairy's pair (Prefabs/Story/Gloves_From_Fairy; user, 2026-12-22) is the same thing with Lie Down ticked: no string
    /// and no swinging, the gloves lie on the floor where she stood on the first meeting (Story Fairy Acts).
    /// </summary>
    [DisallowMultipleComponent]
    public class GlovePickup : MonoBehaviour
    {
        [Header("Hanging")]
        [Tooltip("What swings (it hangs straight down from here, whatever way the boong is turned). Its scale is set so " +
                 "everything under it is in metres.")]
        [SerializeField] private Transform pivot;
        [Tooltip("Where the left glove hangs by its cuff (under Pivot).")]
        [SerializeField] private Transform leftSlot;
        [Tooltip("Where the right glove hangs by its cuff (under Pivot).")]
        [SerializeField] private Transform rightSlot;
        [Tooltip("How big the hanging gloves are, compared with a glove on the player's fist (1 = the same).")]
        [Min(0.1f)]
        [SerializeField] private float hangSize = 1f;
        [Tooltip("How far the pair swings to and fro, in degrees.")]
        [Range(0f, 45f)]
        [SerializeField] private float swingDegrees = 8f;
        [Tooltip("Swings a second.")]
        [Min(0f)]
        [SerializeField] private float swingSpeed = 0.7f;
        [Tooltip("The pair lies on the floor instead of hanging (the Fairy's pair on the first meeting): this object is " +
                 "on the floor, the gloves side by side at the slots, pointing the way it faces. No swinging.")]
        [SerializeField] private bool lieDown;

        [Header("Picking up")]
        [Tooltip("A hand this close to the pair, in metres (from its middle), picks it up.")]
        [Min(0.01f)]
        [SerializeField] private float handReach = 0.25f;
        [Tooltip("The player's body (a column from the floor up to a little over the head, this many metres round) " +
                 "touching the pair within Hand Reach picks it up too, so walking past it is enough.")]
        [Min(0f)]
        [SerializeField] private float bodyRadius = 0.22f;
        [Tooltip("Played where the pair is picked up. Empty: silent.")]
        [SerializeField] private AudioClip pickupSound;
        [Range(0f, 1f)]
        [SerializeField] private float pickupVolume = 0.8f;
        [Tooltip("A puff where the pair was (e.g. Smoke_Flash_Small_Puff). Empty: none.")]
        [SerializeField] private GameObject puff;
        [Tooltip("Its size, compared with its prefab.")]
        [Min(0.01f)]
        [SerializeField] private float puffSize = 0.6f;
        [Tooltip("How long the pair takes to shrink away once picked up, in seconds.")]
        [Min(0.01f)]
        [SerializeField] private float goneSeconds = 0.18f;

        [Header("Tutorial (once per save slot)")]
        [Tooltip("The first time in a save slot, picking a pair up shows a short tutorial (the scene's Tutorial Notice; it " +
                 "pauses the game until a trigger closes it). Untick: never.")]
        [SerializeField] private bool showTutorial = true;
        [SerializeField] private string tutorialTitle = "GLOVES!";
        [TextArea(1, 3)]
        [SerializeField] private string tutorialText = "Hold GRIP + TRIGGER to punch.";
        [Tooltip("Its picture (e.g. Tutorial_3_Fist). Empty: a short page without one.")]
        [SerializeField] private Texture tutorialPicture;

        /// <summary>The key Show Once remembers the tutorial by (Show Tutorials Again forgets it).</summary>
        public const string TutorialKey = "GloveTutorial";

        // The body's column goes this far over the eyes, in metres.
        private const float OverHead = 0.2f;

        private GloveKinds.Kind kind;
        private readonly List<Transform> looks = new();
        private readonly List<Vector3> lookSizes = new();
        // A hanging glove's length, in metres.
        private float gloveLength = 0.25f;
        private float pickedAt = -1f;
        private float phase;
        private Transform facing;
        private Transform head;
        private XROrigin rig;
        private Fist[] hands = System.Array.Empty<Fist>();
        private float nextHandSearch;
        // The Knight's own renderers (not the gloves) and their materials as the prefab has them: the slots holding a
        // kind's Knight paint take the paint of the kind he carries (Paint).
        private Renderer[] knightParts = System.Array.Empty<Renderer>();
        private Material[][] knightOwn = System.Array.Empty<Material[]>();

        /// <summary>The kind this pair is (null before it's set up, or with none this run).</summary>
        public GloveKinds.Kind Kind => kind;

        /// <summary>Whether it's still hanging there to be picked up.</summary>
        public bool Waiting => kind != null && pickedAt < 0f && isActiveAndEnabled;

        /// <summary>The middle of the pair (between the two gloves, half a glove under the slots), for touching it.</summary>
        public Vector3 Middle
        {
            get
            {
                if (leftSlot == null || rightSlot == null) return pivot != null ? pivot.position : transform.position;
                var along = lieDown ? leftSlot.forward : -Vector3.up;
                return (leftSlot.position + rightSlot.position) * 0.5f + along * (gloveLength * 0.5f);
            }
        }

        private void Awake()
        {
            // The preview is only for Prefab Mode.
            foreach (var part in GetComponentsInChildren<Transform>(true))
            {
                if (part != null && part != transform && part.name == "Preview") Destroy(part.gameObject);
            }
            phase = Random.Range(0f, 10f);
            var animator = GetComponentInParent<Animator>();
            facing = animator != null ? animator.transform : lieDown ? transform : transform.root;
            if (animator != null)
            {
                var parts = new List<Renderer>();
                foreach (var part in animator.GetComponentsInChildren<Renderer>(true))
                {
                    if (part != null && !part.transform.IsChildOf(transform) && part is not ParticleSystemRenderer) parts.Add(part);
                }
                knightParts = parts.ToArray();
                knightOwn = new Material[knightParts.Length][];
                for (int i = 0; i < knightParts.Length; i++) knightOwn[i] = knightParts[i].sharedMaterials;
            }
        }

        private void Start()
        {
            // Already gloved this run (a save resumed at the very start), or no kinds: the Knight carries none.
            kind = Gloves.Has ? null : Gloves.OfferForThisRun();
            if (kind == null)
            {
                // Already gloved: he wears the colour of the pair the player has.
                Paint(Gloves.Worn);
                gameObject.SetActive(false);
                return;
            }
            if (pivot == null)
            {
                pivot = new GameObject("Pivot").transform;
                pivot.SetParent(transform, false);
            }
            // In metres under the pivot, whatever the boong's scale (it's under the Knight's bones).
            float scale = Mathf.Abs(transform.lossyScale.x);
            if (scale > 0.0001f) pivot.localScale = Vector3.one / scale;
            Hang(kind.For(true), leftSlot, true);
            Hang(kind.For(false), rightSlot, false);
            Paint(kind);
            if (puff != null) EffectPool.Warm(puff);
            Gloves.Changed += OnGlovesChanged;
        }

        /// <summary>
        /// The Knight was hit hard (Tip Board; user, 2026-12-09: "By hitting the tip knight, Player can change the color
        /// of him and the glove he gives"): he and the pair hanging from his boong change to the next kind (Glove Kinds'
        /// order, round and round), with a puff. Only while the pair still hangs there. Returns whether it changed.
        /// </summary>
        public bool NextKind()
        {
            if (!Waiting) return false;
            var all = Gloves.Kinds != null ? Gloves.Kinds.All : null;
            if (all == null || all.Count < 2) return false;
            int at = 0;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i] == kind) at = i;
            }
            GloveKinds.Kind next = null;
            for (int step = 1; step < all.Count && next == null; step++)
            {
                var other = all[(at + step) % all.Count];
                if (other != null && other != kind && (other.left != null || other.right != null)) next = other;
            }
            if (next == null || !Gloves.Offer(next)) return false;
            kind = next;
            foreach (var look in looks)
            {
                if (look != null) Destroy(look.gameObject);
            }
            looks.Clear();
            lookSizes.Clear();
            Hang(kind.For(true), leftSlot, true);
            Hang(kind.For(false), rightSlot, false);
            Paint(kind);
            if (puff != null) EffectPool.Play(puff, Middle, puffSize);
            return true;
        }

        // The Knight in this kind's paint (its Knight material) on every slot that holds a kind's paint; his own where it
        // has none (or with no kind).
        private void Paint(GloveKinds.Kind showing)
        {
            var kinds = Gloves.Kinds != null ? Gloves.Kinds.All : null;
            if (kinds == null) return;
            for (int p = 0; p < knightParts.Length; p++)
            {
                var part = knightParts[p];
                if (part == null) continue;
                var own = knightOwn[p];
                var now = part.sharedMaterials;
                bool changed = false;
                for (int s = 0; s < own.Length && s < now.Length; s++)
                {
                    if (!IsPaint(own[s], kinds)) continue;
                    var want = showing != null && showing.knight != null ? showing.knight : own[s];
                    if (now[s] == want) continue;
                    now[s] = want;
                    changed = true;
                }
                if (changed) part.sharedMaterials = now;
            }
        }

        private static bool IsPaint(Material material, IReadOnlyList<GloveKinds.Kind> kinds)
        {
            if (material == null) return false;
            foreach (var other in kinds)
            {
                if (other != null && other.knight == material) return true;
            }
            return false;
        }

        private void OnDestroy()
        {
            Gloves.Changed -= OnGlovesChanged;
        }

        // Gloved some other way meanwhile: the pair goes.
        private void OnGlovesChanged()
        {
            if (this != null && Gloves.Has && pickedAt < 0f) gameObject.SetActive(false);
        }

        // One glove, hanging by its cuff from its slot: its punching end down, its cuff's end at the slot. Lying down: its
        // punching end ahead, its lowest point at the slot's height.
        private void Hang(GameObject prefab, Transform slot, bool left)
        {
            if (prefab == null || slot == null) return;
            var look = Gloves.MakeLook(prefab, slot);
            look.localRotation = Quaternion.Euler(lieDown ? 0f : 90f, left ? -12f : 12f, 0f);
            float slotScale = Mathf.Abs(slot.lossyScale.x);
            look.localScale = prefab.transform.localScale * (hangSize / Mathf.Max(0.0001f, slotScale));
            var bounds = Gloves.LookBounds(look);
            gloveLength = Mathf.Max(0.05f, bounds.size.z * Mathf.Abs(prefab.transform.localScale.z) * hangSize);
            // The cuff's end (the back of the glove, -Z) at the slot.
            var cuff = new Vector3(bounds.center.x, lieDown ? bounds.min.y : bounds.center.y, bounds.min.z);
            look.localPosition = -(look.localRotation * Vector3.Scale(cuff, look.localScale));
            looks.Add(look);
            lookSizes.Add(look.localScale);
        }

        private void LateUpdate()
        {
            if (kind == null) return;
            if (pickedAt >= 0f)
            {
                // Picked up: the gloves shrink away, then the pair is gone.
                float left = 1f - (Time.time - pickedAt) / goneSeconds;
                if (left <= 0f)
                {
                    gameObject.SetActive(false);
                    return;
                }
                for (int i = 0; i < looks.Count; i++)
                {
                    if (looks[i] != null) looks[i].localScale = lookSizes[i] * left;
                }
                return;
            }
            Swing();
            if (Touched()) PickUp();
        }

        // Hangs straight down, turned the way the Knight faces, swinging a little to and fro and side to side.
        private void Swing()
        {
            if (lieDown) return;
            var ahead = facing != null ? Vector3.ProjectOnPlane(facing.forward, Vector3.up) : Vector3.forward;
            if (ahead.sqrMagnitude < 0.0001f) ahead = Vector3.forward;
            float t = (Time.time + phase) * swingSpeed * 2f * Mathf.PI;
            var sway = Quaternion.Euler(swingDegrees * Mathf.Sin(t), 0f, swingDegrees * 0.5f * Mathf.Sin(t * 0.73f + 1.3f));
            pivot.rotation = Quaternion.LookRotation(ahead.normalized, Vector3.up) * sway;
        }

        // A hand within Hand Reach of the pair's middle, or the body's column within Body Radius + Hand Reach of it.
        private bool Touched()
        {
            var middle = Middle;
            if (hands.Length == 0 && Time.time >= nextHandSearch)
            {
                nextHandSearch = Time.time + 1f;
                hands = FindObjectsByType<Fist>(FindObjectsSortMode.None);
            }
            float reach = handReach * handReach;
            foreach (var hand in hands)
            {
                if (hand == null || !hand.isActiveAndEnabled) continue;
                if ((hand.Knuckles - middle).sqrMagnitude <= reach || (hand.transform.position - middle).sqrMagnitude <= reach) return true;
            }
            if (head == null)
            {
                if (rig == null) rig = FindAnyObjectByType<XROrigin>();
                if (rig != null && rig.Camera != null) head = rig.Camera.transform;
                else if (Camera.main != null) head = Camera.main.transform;
                if (head == null) return false;
            }
            // The body: a column from just over the floor up to a little over the head (the top of the head, a hat).
            var eyes = head.position;
            float floor = rig != null ? rig.transform.position.y : eyes.y - 1.6f;
            // Lying on the floor: down to the pair, also when the rig stands a little over it (a seat, a step).
            if (lieDown) floor = Mathf.Min(floor, middle.y - 0.1f);
            float top = eyes.y + OverHead;
            var nearest = new Vector3(eyes.x, Mathf.Clamp(middle.y, Mathf.Min(top, floor + 0.1f), top), eyes.z);
            float body = bodyRadius + handReach;
            return (nearest - middle).sqrMagnitude <= body * body;
        }

        /// <summary>Picks the pair up now, as a touch does (also for tests).</summary>
        public void PickUp()
        {
            if (!Waiting) return;
            var at = Middle;
            pickedAt = Time.time;
            Gloves.PickUp(kind);
            if (pickupSound != null) AudioSource.PlayClipAtPoint(pickupSound, at, pickupVolume);
            if (puff != null) EffectPool.Play(puff, at, puffSize);
            if (showTutorial) ShowTutorialOnce();
        }

        // The first time in this save slot: how to punch with them (pauses the game; skipped while another notice is up).
        private void ShowTutorialOnce()
        {
            if (ShowOnce.WasShown(TutorialKey)) return;
            var notice = TutorialNotice.Find();
            if (notice == null || notice.IsShowing) return;
            var levelUp = FindAnyObjectByType<Game.Leveling.LevelUpNotice>();
            if (levelUp != null && levelUp.IsShowing) return;
            ShowOnce.Remember(TutorialKey);
            notice.Show(new List<TutorialNotice.Page> { new(tutorialTitle, tutorialText, tutorialPicture) });
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.6f, 0.1f, 0.8f);
            Gizmos.DrawWireSphere(Middle, handReach);
        }
#endif
    }
}
