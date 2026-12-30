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
    /// Exports/Whack/Whack_Machine.blend); since 2026-12-28 it wears the workbench look, same holes (Tools > 429 Game > Bonus >
    /// Whack Workbench: New Look / Old Look). The old setup menu (Tools > 429 Game > Bonus > Set Up Whack-a-Pumpkin) would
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
        private float stoolBack;
        private UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation.TeleportationArea stoolArea;
        private Mesh stepMesh;

        private void OnDestroy()
        {
            if (stepMesh != null) Destroy(stepMesh);
        }

        private void Awake()
        {
            if (body == null) body = transform;
            Show(messageText, "");
        }

        /// <summary>Comes up out of the floor (a little past, then settles).</summary>
        public IEnumerator Rise()
        {
            if (stoolArea != null) stoolArea.enabled = false;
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
            if (stoolArea != null) stoolArea.enabled = true;
        }

        /// <summary>Goes back down into the floor, shaking.</summary>
        public IEnumerator Sink()
        {
            if (stoolArea != null) stoolArea.enabled = false;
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
        public void Hide()
        {
            if (stoolArea != null) stoolArea.enabled = false;
            SetHeight(-depth);
        }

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
        /// One solid step in world metres, its middle this far back from the stand spot (the ring goes with it). Only its
        /// settled top accepts teleport rays.
        /// </summary>
        public GameObject AddStool(Material finish, Vector3 size, float back, UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation.TeleportationArea template)
        {
            if (finish == null || stoolPart != null || size.x <= 0.05f || size.y <= 0.01f || size.z <= 0.05f) return null;
            if (body == null) body = transform;
            var stool = new GameObject("Whack_Stool");
            stool.SetActive(false);
            // On the machine itself, not in Body: Body's kinematic Rigidbody would make the stool a "small loose thing"
            // Stay On Ground walks the player through (play test 2026-12-17). It follows Body's height (Set Height).
            stool.transform.SetParent(transform, false);
            stoolPart = stool.transform;
            // In metres from here on (the machine is scaled; the stool keeps its own size).
            var parentScale = transform.lossyScale;
            stool.transform.localScale = new Vector3(1f / Mathf.Max(0.0001f, Mathf.Abs(parentScale.x)),
                1f / Mathf.Max(0.0001f, Mathf.Abs(parentScale.y)), 1f / Mathf.Max(0.0001f, Mathf.Abs(parentScale.z)));

            stoolBack = back / Mathf.Max(0.0001f, Mathf.Abs(parentScale.z));
            stool.transform.localPosition = new Vector3(0f, body != transform ? body.localPosition.y : 0f, -stoolBack);

            stepMesh = BuildStep(size);
            stool.AddComponent<MeshFilter>().sharedMesh = stepMesh;
            var surface = stool.AddComponent<MeshRenderer>();
            surface.sharedMaterial = finish;
            surface.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // What the player stands on.
            int teleportLayer = LayerMask.NameToLayer("Teleport");
            if (teleportLayer >= 0) stool.layer = teleportLayer;
            var box = stool.AddComponent<BoxCollider>();
            box.size = size;
            box.center = new Vector3(0f, size.y * 0.5f, 0f);
            var area = stool.AddComponent<UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation.TeleportationArea>();
            stoolArea = area;
            area.enabled = false;
            area.filterSelectionByHitNormal = true;
            area.upNormalToleranceDegrees = 10f;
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
                var p = ring.position - transform.forward * back;
                ring.position = new Vector3(p.x, transform.position.y + size.y + 0.012f, p.z);
            }
            return stool;
        }

        // One flat-shaded mesh. The top and outermost band share the walk box's exact bounds.
        private static Mesh BuildStep(Vector3 size)
        {
            var points = new System.Collections.Generic.List<Vector3>();
            var colours = new System.Collections.Generic.List<Color32>();
            var indices = new System.Collections.Generic.List<int>();
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int rgb, float shade)
            {
                int i = points.Count;
                points.Add(a); points.Add(b); points.Add(c); points.Add(d);
                var colour = new Color32((byte)((rgb >> 16) * shade), (byte)(((rgb >> 8) & 255) * shade),
                    (byte)((rgb & 255) * shade), 0);
                for (int j = 0; j < 4; j++) colours.Add(colour);
                indices.Add(i); indices.Add(i+1); indices.Add(i+2);
                indices.Add(i); indices.Add(i+2); indices.Add(i+3);
            }
            // Normalised bands and flush inlays. Top faces wind upward.
            void Band(float x, float z, float y, float w, float depth, float h, int colour)
            {
                var a = Vector3.Scale(size, new Vector3(x-w/2, y, z-depth/2));
                var b = a + Vector3.forward * (depth * size.z);
                var c = b + Vector3.right * (w * size.x);
                var d = a + Vector3.right * (w * size.x);
                var u = Vector3.up * (h * size.y);
                Quad(a+u,b+u,c+u,d+u,colour,1f);
                Quad(a,b,b+u,a+u,colour,.78f);
                Quad(b,c,c+u,b+u,colour,.85f);
                Quad(c,d,d+u,c+u,colour,.78f);
                Quad(d,a,a+u,d+u,colour,.92f);
                Quad(d,c,b,a,colour,.55f);
            }
            Band(0,0,0,.98f,.98f,.12f,0x233345);
            Band(0,0,.12f,.98f,.98f,.06f,0xDE983A);
            Band(0,0,.18f,.96f,.96f,.55f,0x087358);
            Band(0,0,.73f,1,1,.08f,0xFFD060);
            Band(0,0,.81f,1,1,.18f,0x653920);
            // Oak tread with contrasting gold edge and a clear centre for the stand ring.
            for (int j = 0; j < 5; j++)
                Band(0,(j-2)*.19f,.99f,.945f,.182f,.01f,j%2 == 0 ? 0xD58A43 : 0xEBA455);
            for (int side = -1; side <= 1; side += 2)
            {
                Band(side*.48625f,0,.99f,.0275f,1,.01f,0xFFCE63);
                Band(0,side*.4875f,.99f,.945f,.025f,.01f,0xFFCE63);
                Band(side*.39f,0,.18f,.065f,.99f,.55f,0xCD8835);
            }
            var mesh = new Mesh { name = "Whack | Clover step" };
            mesh.SetVertices(points);
            mesh.SetColors(colours);
            mesh.SetTriangles(indices,0);
            return mesh;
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
            if (stoolPart != null) stoolPart.localPosition = new Vector3(0f, y, -stoolBack);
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
