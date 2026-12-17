using System.Collections;
using TMPro;
using UnityEngine;

namespace Game.Bonus
{
    /// <summary>
    /// The whack-a-pumpkin machine (Special Stage Type 4, see WhackRound): a table in front of the spot the player
    /// stands on (this object's origin, facing +Z) with holes (a pumpkin head in each: Heads), two posts the mallets
    /// wait on (Hammer Spots) and the scoreboard behind the far row (its texts). It rises out of the floor when the chest
    /// opens and sinks back when the round is over. Since 2026-12-04 the table is Whack_Cabinet_Fan_13 (the user's
    /// half-ring squeezed to a 90 deg fan, 13 holes in 3 rows, heads Hole_00 ... Hole_12; made by make_fan.py from
    /// Exports/Whack/Whack_Machine.blend). The old setup menu (Tools > 429 Game > Bonus > Set Up Whack-a-Pumpkin) would
    /// build the 20-hole half-ring again: don't run it.
    /// </summary>
    [DisallowMultipleComponent]
    public class WhackMachine : MonoBehaviour
    {
        [Tooltip("The part that rises and sinks (the table, heads, posts and board).")]
        [SerializeField] private Transform body;
        [Tooltip("The pumpkin heads, one per hole.")]
        [SerializeField] private WhackHead[] heads = System.Array.Empty<WhackHead>();
        [Tooltip("Where the two mallets wait (left, right).")]
        [SerializeField] private Transform[] hammerSpots = System.Array.Empty<Transform>();
        [Tooltip("Where the candies come out at the end (the top of the board).")]
        [SerializeField] private Transform candySpout;
        [Tooltip("The glowing ring on the spot to stand on.")]
        [SerializeField] private GameObject standRing;

        [Header("Scoreboard")]
        [SerializeField] private TMP_Text timeText;
        [SerializeField] private TMP_Text candiesText;
        [SerializeField] private TMP_Text comboText;
        [SerializeField] private TMP_Text bestText;
        [SerializeField] private TMP_Text messageText;

        [Header("Rise and sink")]
        [Tooltip("How far under the floor it waits, and goes back (metres).")]
        [Min(0f)]
        [SerializeField] private float depth = 1.3f;
        [Min(0.05f)]
        [SerializeField] private float riseSeconds = 0.7f;
        [Min(0.05f)]
        [SerializeField] private float sinkSeconds = 0.9f;

        public WhackHead[] Heads => heads;
        public Transform[] HammerSpots => hammerSpots;
        public Vector3 CandySpout => candySpout != null ? candySpout.position : transform.position + Vector3.up * 2f;

        /// <summary>Rising or sinking now.</summary>
        public bool Moving { get; private set; }

        // The footstool (Add Stool), if made: it rises and sinks with Body.
        private Transform stoolPart;

        private void Awake()
        {
            if (body == null) body = transform;
            Show(messageText, "");
        }

        /// <summary>Comes up out of the floor (a little past, then settles).</summary>
        public IEnumerator Rise()
        {
            Moving = true;
            for (float t = 0f; t < riseSeconds; t += Time.deltaTime)
            {
                float k = t / riseSeconds;
                float y = Mathf.Lerp(-depth, 0f, 1f - (1f - k) * (1f - k)) + Mathf.Sin(k * Mathf.PI) * 0.06f;
                SetHeight(y);
                yield return null;
            }
            SetHeight(0f);
            Moving = false;
        }

        /// <summary>Goes back down into the floor, shaking.</summary>
        public IEnumerator Sink()
        {
            Moving = true;
            if (standRing != null) standRing.SetActive(false);
            for (float t = 0f; t < sinkSeconds; t += Time.deltaTime)
            {
                float k = t / sinkSeconds;
                SetHeight(Mathf.Lerp(0f, -depth, k * k));
                if (body != transform) body.localPosition += new Vector3(Mathf.Sin(t * 70f) * 0.01f, 0f, 0f);
                yield return null;
            }
            SetHeight(-depth);
            Moving = false;
        }

        /// <summary>Hidden under the floor (before rising).</summary>
        public void Hide() => SetHeight(-depth);

        /// <summary>
        /// Lower and wider (user 2026-11-30: "the machine is too high and the pumpkin slots are too close to each
        /// other"): the table (Whack_Cabinet) and its holes grow out from the stand spot Spread times, and the table top
        /// comes down to Top (in this machine's own units; 0 = as built). The pumpkin heads, the mallets and the
        /// scoreboard keep their size: the heads go with their holes, the mallets with their posts, and the board and its
        /// texts move back as far as the table's outer edge grew. Call once, right after it's made.
        /// </summary>
        public void Shape(float spread, float top)
        {
            if (body == null) body = transform;
            spread = Mathf.Max(0.1f, spread);
            float built = heads.Length > 0 && heads[0] != null ? heads[0].transform.localPosition.y : 0.82f;
            float h = top > 0f && built > 0.01f ? top / built : 1f;
            if (Mathf.Approximately(spread, 1f) && Mathf.Approximately(h, 1f)) return;

            var cabinet = FindPart(body, "Whack_Cabinet");
            float outer = 1.12f;
            if (cabinet != null)
            {
                if (cabinet.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null)
                {
                    var b = filter.sharedMesh.bounds;
                    outer = Mathf.Max(Mathf.Abs(b.min.z), Mathf.Abs(b.max.z), Mathf.Abs(b.min.x), Mathf.Abs(b.max.x)) * Mathf.Abs(cabinet.localScale.z);
                }
                cabinet.localScale = Vector3.Scale(cabinet.localScale, new Vector3(spread, h, spread));
            }
            foreach (var head in heads)
            {
                if (head == null) continue;
                var p = head.transform.localPosition;
                head.transform.localPosition = new Vector3(p.x * spread, p.y * h, p.z * spread);
            }
            var post = FindPart(body, "Post_L");
            float postTop = post != null ? post.localPosition.y : 0.97f;
            foreach (var spot in hammerSpots)
            {
                if (spot == null) continue;
                var p = spot.localPosition;
                spot.localPosition = new Vector3(p.x * spread, p.y - postTop + postTop * h, p.z * spread);
            }
            // The board, its texts and the candy spout: back by as much as the outer edge grew.
            float back = (spread - 1f) * outer;
            var away = body.forward;
            foreach (var name in new[] { "Whack_Scoreboard", "Scoreboard" })
            {
                var part = FindPart(body, name);
                if (part != null && part.parent != null) part.localPosition += part.parent.InverseTransformDirection(away) * back;
            }
            if (candySpout != null && candySpout.parent != null)
                candySpout.localPosition += candySpout.parent.InverseTransformDirection(away) * back;
        }

        /// <summary>
        /// A footstool on the stand spot (user 2026-12-17: "add a stool or something for Player's to step up and can
        /// reach better"): Model (the user's living-room stool) made Size big, in metres (wide, tall, deep), with one solid
        /// box over it that the player walks up onto (no Rigidbody, so Stay On Ground never lets them walk through it; keep
        /// it lower than their step) and teleports onto (Teleport layer + a teleport area like Template's). It rises and
        /// sinks with the machine; the stand ring sits on its top. Call once, after Shape. None made: null.
        /// </summary>
        public GameObject AddStool(GameObject model, Vector3 size, UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation.TeleportationArea template)
        {
            if (model == null || size.x <= 0.05f || size.y <= 0.01f || size.z <= 0.05f) return null;
            if (body == null) body = transform;
            var stool = new GameObject("Whack_Stool");
            stool.SetActive(false);
            // On the machine itself, not in Body: Body's kinematic Rigidbody would make the stool a "small loose thing"
            // Stay On Ground walks the player through (play test 2026-12-17). It follows Body's height (Set Height).
            stool.transform.SetParent(transform, false);
            stool.transform.localPosition = body != transform ? new Vector3(0f, body.localPosition.y, 0f) : Vector3.zero;
            stoolPart = stool.transform;
            // In metres from here on (the machine is scaled; the stool keeps its own size).
            var parentScale = transform.lossyScale;
            stool.transform.localScale = new Vector3(1f / Mathf.Max(0.0001f, Mathf.Abs(parentScale.x)),
                1f / Mathf.Max(0.0001f, Mathf.Abs(parentScale.y)), 1f / Mathf.Max(0.0001f, Mathf.Abs(parentScale.z)));

            // The look, squeezed into Size with its bottom middle on the stand spot (its own turn kept, inside a box
            // that does the squeezing).
            var fit = new GameObject("Look").transform;
            fit.SetParent(stool.transform, false);
            var look = Instantiate(model, fit, false);
            look.name = model.name;
            foreach (var c in look.GetComponentsInChildren<Collider>(true)) Destroy(c);
            foreach (var r in look.GetComponentsInChildren<Rigidbody>(true)) Destroy(r);
            bool any = false;
            var bounds = new Bounds();
            foreach (var mf in look.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                var b = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                    var p = fit.InverseTransformPoint(mf.transform.TransformPoint(corner));
                    if (!any) { bounds = new Bounds(p, Vector3.zero); any = true; }
                    else bounds.Encapsulate(p);
                }
            }
            if (any && bounds.size.x > 0.001f && bounds.size.y > 0.001f && bounds.size.z > 0.001f)
            {
                var squeeze = new Vector3(size.x / bounds.size.x, size.y / bounds.size.y, size.z / bounds.size.z);
                fit.localScale = squeeze;
                fit.localPosition = new Vector3(0f, size.y * 0.5f, 0f) - Vector3.Scale(bounds.center, squeeze);
            }

            // What the player stands on.
            int teleportLayer = LayerMask.NameToLayer("Teleport");
            if (teleportLayer >= 0) stool.layer = teleportLayer;
            var box = stool.AddComponent<BoxCollider>();
            box.size = size;
            box.center = new Vector3(0f, size.y * 0.5f, 0f);
            var area = stool.AddComponent<UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation.TeleportationArea>();
            area.colliders.Clear();
            area.colliders.Add(box);
            if (template != null)
            {
                area.interactionLayers = template.interactionLayers;
                area.matchOrientation = template.matchOrientation;
                area.teleportTrigger = template.teleportTrigger;
                if (template.interactionManager != null) area.interactionManager = template.interactionManager;
            }
            stool.SetActive(true);

            // The ring on its top (the ring isn't part of the rising body: it shows once the machine is up).
            if (standRing != null)
            {
                var ring = standRing.transform;
                var p = ring.position;
                ring.position = new Vector3(p.x, transform.position.y + size.y + 0.012f, p.z);
            }
            return stool;
        }

        private static Transform FindPart(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        private void SetHeight(float y)
        {
            if (body == transform) return;
            body.localPosition = new Vector3(0f, y, 0f);
            if (stoolPart != null) stoolPart.localPosition = new Vector3(0f, y, 0f);
        }

        public void ShowRing(bool on)
        {
            if (standRing != null) standRing.SetActive(on);
        }

        // ---------- The scoreboard ----------

        public void ShowTime(float seconds, bool warn)
        {
            if (timeText == null) return;
            timeText.text = Mathf.CeilToInt(Mathf.Max(0f, seconds)).ToString();
            timeText.color = warn ? new Color(1f, 0.3f, 0.2f) : new Color(1f, 0.85f, 0.3f);
        }

        /// <summary>The time's number off (the end board: a big red 0 there read as a score of 0).</summary>
        public void HideTime() => Show(timeText, "");

        public void ShowCandies(int candies) => Show(candiesText, "CANDIES  " + candies);

        public void ShowCombo(int combo) => Show(comboText, combo >= 2 ? "COMBO x" + combo : "");

        public void ShowBest(int best) => Show(bestText, best > 0 ? "BEST  " + best : "");

        public void ShowMessage(string message, Color colour)
        {
            if (messageText == null) return;
            messageText.text = message;
            messageText.color = colour;
        }

        private static void Show(TMP_Text text, string value)
        {
            if (text != null) text.text = value;
        }
    }
}
