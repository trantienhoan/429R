using Game.Saving;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Game.Combat
{
    /// <summary>
    /// A found piece of the Knight's armor (Knight Armor Hider puts it where its hiding place broke): it floats and turns,
    /// glowing, in its green aura. Put on, it's the slot's for good (Knight Armor, 2026-12-28).
    /// - Walk Over (GPT's brief of 2026-12-30, plan/game/429-Armor-Wraps-and-Magic-Candies.md): the player walks to it and it
    ///   is on: the head over it, by stick or on their own feet, on the same floor, with no wall between. It can still be
    ///   grabbed and brought to the body; a hand, the mouth or a throw alone does nothing. Only for the real pieces
    ///   (Knight Armor Settings' list).
    /// - Else as before (user 2026-11-26: "make the armor act like candies, let's player can grab and eat it"): what has Touch
    ///   Tag takes it. Mouth: the green crystals (Mend:...) that give armor back, at full armor they stay; Player (the body
    ///   or hands): her lost things.
    /// Let go, it falls and lies like a candy. Gone untaken (the room cleared away, the purple hole), it hides again in the
    /// next room. Made by Tools > 429 Game > Items > Set Up Knight Armor Hunt and Knight Armor: Rarer, With Its Grab.
    /// </summary>
    public class KnightArmorPickup : MonoBehaviour
    {
        [Tooltip("Which piece (its id in Knight Armor Settings).")]
        [SerializeField] private string pieceId = "Helmet";
        [Tooltip("What has to touch it for it to be taken: Mouth (eaten, like a candy) or Player (picked up on touch).")]
        [SerializeField] private string touchTag = "Player";
        [Tooltip("A piece of armor: put on by walking to it (Touch Tag doesn't count then). Off: Touch Tag, as before.")]
        [SerializeField] private bool walkOver;
        [Tooltip("Degrees a second it turns while it floats.")]
        [SerializeField] private float spin = 70f;
        [Tooltip("How far it bobs up and down while it floats (metres), and how fast.")]
        [SerializeField] private float bob = 0.05f;
        [SerializeField] private float bobSpeed = 2f;

        private Vector3 home;
        private bool started;
        private bool taken;
        // The save slot it came for (Knight Armor's Turn), and where it came from.
        private int turn;
        private string place = "";
        // Grabbed once: it no longer floats; let go, it falls.
        private bool loose;
        private XRGrabInteractable grab;
        private Rigidbody body;

        // Walking over it: how near the head comes, seen from above (metres); in a hand, how near the body it's brought; how
        // high over the player's floor it may lie; how long it's seen first; and the wait after it couldn't be put on.
        private const float WalkReach = 0.45f, BodyReach = 0.3f, Lowest = -0.35f, Highest = 0.75f, SeenFirst = 0.6f, TryAgain = 0.5f;
        // A jump of the head this big between two frames is a teleport, not a step.
        private const float BiggestStep = 1.5f;
        private static readonly RaycastHit[] between = new RaycastHit[12];

        private XROrigin player;
        private bool isPiece, sawHead;
        private Vector3 lastHead;
        private float shownAt, nextTry;

        public string PieceId => pieceId;

        /// <summary>It's put on by walking over it.</summary>
        public bool WalkOver => walkOver && isPiece;

        /// <summary>Picked up by a hand now (for tests).</summary>
        public bool IsHeld => grab != null && grab.isSelected;

        /// <summary>Which piece it is, and where it came from (Knight Armor Hunt's Place Of).</summary>
        public void Set(string id, string from = "")
        {
            pieceId = id;
            place = from ?? "";
        }

        private void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            body = GetComponent<Rigidbody>();
            turn = KnightArmor.Turn;
        }

        private void OnEnable()
        {
            if (grab == null) return;
            grab.selectEntered.AddListener(OnGrabbed);
            grab.selectExited.AddListener(OnLetGo);
        }

        private void OnDisable()
        {
            if (grab == null) return;
            grab.selectEntered.RemoveListener(OnGrabbed);
            grab.selectExited.RemoveListener(OnLetGo);
        }

        private void Start()
        {
            home = transform.position;
            started = true;
            shownAt = Time.time;
            isPiece = KnightArmorSettings.Instance != null && KnightArmorSettings.Instance.Find(pieceId) != null;
            if (WalkOver) player = FindAnyObjectByType<XROrigin>();
        }

        private void Update()
        {
            if (!started) return;
            if (WalkOver && !taken && Reached() && CanWear)
            {
                Take();
                if (taken) return;
                nextTry = Time.time + TryAgain;
            }
            if (loose) return;
            transform.Rotate(0f, spin * Time.deltaTime, 0f, Space.World);
            transform.position = home + Vector3.up * (Mathf.Sin(Time.time * bobSpeed) * bob);
        }

        // The player stands at it (or walked past it since the last frame), or holds it to their body.
        private bool Reached()
        {
            if (player == null || player.Camera == null) return false;
            var head = player.Camera.transform.position;
            var from = sawHead && (head - lastHead).sqrMagnitude < BiggestStep * BiggestStep ? lastHead : head;
            lastHead = head;
            sawHead = true;
            if (Time.time < shownAt + SeenFirst || Time.time < nextTry) return false;

            var at = body != null ? body.worldCenterOfMass : transform.position;
            float floor = player.transform.position.y, high = at.y - floor;
            if (IsHeld) return high > 0.2f && at.y < head.y + 0.1f && Aside(head, head, at) <= BodyReach;
            if (high < Lowest || high > Highest || Aside(from, head, at) > WalkReach) return false;
            return !Walled(at, new Vector3(head.x, Mathf.Max(at.y, floor + 0.3f), head.z));
        }

        // How far a point is from the way between two others, seen from above.
        private static float Aside(Vector3 a, Vector3 b, Vector3 at)
        {
            Vector2 start = new(a.x, a.z), way = new(b.x - a.x, b.z - a.z), to = new(at.x - a.x, at.z - a.z);
            float along = way.sqrMagnitude > 1e-6f ? Mathf.Clamp01(Vector2.Dot(to, way) / way.sqrMagnitude) : 0f;
            return Vector2.Distance(start + way * along, start + to);
        }

        // Something that stands still is between them (a wall, a closed door; not the piece, the player or loose things). From
        // the piece out: what it lies in, a chest's box, doesn't count.
        private bool Walled(Vector3 from, Vector3 to)
        {
            var way = to - from;
            float far = way.magnitude;
            if (far < 0.05f) return false;
            int n = Physics.RaycastNonAlloc(from, way / far, between, far, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var hit = between[i].collider;
                if (hit == null || hit.transform.IsChildOf(transform) || hit.transform.IsChildOf(player.transform)) continue;
                if (hit.attachedRigidbody != null && !hit.attachedRigidbody.isKinematic) continue;
                return true;
            }
            return false;
        }

        // Now, or it stays and tries again (the player is down, a gate, practice). One of another slot's: Take clears it away.
        private bool CanWear => turn != KnightArmor.Turn || (KnightArmor.WhyNot == null && !Checkpoints.IsDying && !Checkpoints.IsGameOver);

        private void OnGrabbed(SelectEnterEventArgs args) => loose = true;

        // XR Interaction Toolkit has just given the body back as it was (floating, kinematic): it falls and can be thrown
        // now (the throw is applied at the end of this frame).
        private void OnLetGo(SelectExitEventArgs args)
        {
            if (grab.isSelected || body == null) return;
            body.isKinematic = false;
            body.useGravity = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!taken && !WalkOver && other.CompareTag(touchTag)) Take();
        }

        /// <summary>
        /// Puts it on (walked over, eaten, touched, or a test), with its sound and a puff, and it's gone. Not now (the player is down, or
        /// it's a crystal at full armor): it stays as it is.
        /// </summary>
        public void Take()
        {
            if (taken) return;
            taken = true;
            var settings = KnightArmorSettings.Instance;
            // One of her lost things: kept for the run (the Knight Armor Hider plays her sound, and her thanks for the last).
            if (pieceId.StartsWith(KnightArmorSettings.KeepsakePrefix))
            {
                if (KnightArmor.Collect(pieceId) && settings != null && settings.FoundPuff != null)
                    Destroy(Instantiate(settings.FoundPuff, transform.position, Quaternion.identity), 4f);
                Destroy(gameObject);
                return;
            }
            // (Left over from another save slot: it's nobody's.)
            bool good = turn == KnightArmor.Turn;
            bool mends = pieceId.StartsWith(KnightArmorSettings.MendPrefix);
            var mend = mends && settings != null ? settings.FindMend(pieceId) : null;
            if (good && (mends ? mend != null && KnightArmor.Repair(mend.armor) : KnightArmor.Equip(pieceId, place)))
            {
                KnightArmorHider.PlayAt(settings.EquipSound, transform.position, settings.EquipVolume);
                if (settings.FoundPuff != null) Destroy(Instantiate(settings.FoundPuff, transform.position, Quaternion.identity), 4f);
            }
            else if (good && (mends ? mend != null : KnightArmor.IsMissing(pieceId)))
            {
                taken = false;
                return;
            }
            // (Still in a hand: that hand is let go of it first.)
            if (IsHeld && grab.interactionManager != null) grab.interactionManager.CancelInteractableSelection((IXRSelectInteractable)grab);
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            // Gone untaken: it hides again (not when the game is closing: the hider may be gone first).
            if (taken || !started || turn != KnightArmor.Turn || KnightArmorHider.Instance == null || !gameObject.scene.isLoaded) return;
            KnightArmorHider.Instance.Lost(pieceId);
        }
    }
}
