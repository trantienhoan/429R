using System;
using Game.Combat;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;

namespace Game.FaceWorkshop
{
    /// <summary>
    /// The board that is drawn on, and who draws: a pen (or the eraser) held in either hand, touching it, or a hand's pick-up
    /// ray with the trigger pulled (from a chair, or from further off). One of them at a time owns the line. The line stops
    /// when the pen leaves the board or its edge, the trigger or the pen is let go, the hand loses its tracking or jumps, the
    /// game pauses or a menu page comes up; it never goes on across the gap. The board and the snowman beside it show the same
    /// one texture, sent to the graphics card at most once a frame and only when something changed.
    /// While a sticker or a photo is being placed the same hands drag it instead.
    /// </summary>
    [DisallowMultipleComponent]
    public class FaceBoard : MonoBehaviour
    {
        /// <summary>How far a line may go in one frame (of the board's width) before it's taken for lost tracking.</summary>
        private const float Jump = 0.4f;
        private const int Nobody = -1, Rays = 10;

        [Tooltip("The drawing's rectangle on the board.")]
        public RectTransform area;
        public RawImage view;
        [Tooltip("A ring that shows where a ray or a near pen points, as wide as the pen.")]
        public RectTransform cursor;
        public Graphic cursorLook;
        public FaceMarker[] tools = Array.Empty<FaceMarker>();

        public FaceCanvas Canvas { get; private set; }
        /// <summary>The drawing as a look (the snowman beside the board and the fight wear it as it is).</summary>
        public FaceLook Look { get; private set; }

        /// <summary>Hands count now (the page with the drawing is up and no question is asked).</summary>
        public bool Open { get; set; }
        /// <summary>A sticker or photo is being placed: hands drag it.</summary>
        public bool Dragging { get; set; }
        public Color32 Ink { get; set; } = new(18, 15, 23, 255);
        public float Width { get; set; } = 16f;
        public bool Erase { get; set; }
        public bool Mirror { get; set; }
        public bool Busy => owner != Nobody;

        /// <summary>While Dragging: moved by this many pixels.</summary>
        public event Action<Vector2> Dragged;
        /// <summary>A line is done (true: it changed the drawing).</summary>
        public event Action<bool> LineDone;

        /// <summary>Tests: this hand (0 left, 1 right) has no tracking.</summary>
        public static readonly bool[] TestLost = new bool[2];
        /// <summary>Uploads so far (tests).</summary>
        public int Uploads { get; private set; }

        private int owner = Nobody, shown = -1;
        private Vector2 last;
        private bool[] near = Array.Empty<bool>(), taken = Array.Empty<bool>();
        private readonly bool[] pulled = new bool[2];
        private readonly Vector2[] smooth = new Vector2[2];
        private readonly bool[] aimed = new bool[2];
        private readonly Fist[] fists = new Fist[2];
        private static readonly XRNode[] Nodes = { XRNode.LeftHand, XRNode.RightHand };

        private void Awake()
        {
            Canvas = new FaceCanvas(FaceWorkshopSettings.Instance.undoSteps);
            var texture = new Texture2D(FaceCanvas.Size, FaceCanvas.Size, TextureFormat.RGBA32, false)
            {
                name = "Face Being Drawn", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave,
            };
            Look = new FaceLook("", texture);
            if (view != null) view.texture = texture;
            near = new bool[tools.Length];
            taken = new bool[tools.Length];
            Show();
        }

        private void OnDestroy() => Look?.Destroy();
        private void OnDisable() => Break();
        private void OnApplicationFocus(bool focused) { if (!focused) Break(); }
        private void OnApplicationPause(bool paused) { if (paused) Break(); }

        /// <summary>The line ends here; nobody goes on until they've let go of the board and come back.</summary>
        public void Break()
        {
            Stop();
            for (int i = 0; i < near.Length; i++) near[i] = true;
            pulled[0] = pulled[1] = true;
        }

        private void Stop()
        {
            if (owner == Nobody) return;
            owner = Nobody;
            if (Canvas != null && Canvas.Drawing) LineDone?.Invoke(Canvas.End());
        }

        private void Update()
        {
            bool open = Open && Time.timeScale > 0f && area != null;
            if (!open && Busy) Break();
            Vector2 point = default;
            bool hover = false;
            for (int i = 0; i < tools.Length; i++) Pen(i, open, ref point, ref hover);
            for (int i = 0; i < 2; i++) Ray(i, open, ref point, ref hover);
#if UNITY_EDITOR
            Mouse(open, ref point, ref hover);
#endif
            if (cursor != null)
            {
                if (cursor.gameObject.activeSelf != hover) cursor.gameObject.SetActive(hover);
                if (hover) Cursor(point);
            }
        }

        private void LateUpdate() => Show();

        /// <summary>The drawing as it is now, on the graphics card (nothing when nothing changed).</summary>
        public void Show()
        {
            if (Canvas == null || shown == Canvas.Revision || Look?.Picture == null) return;
            shown = Canvas.Revision;
            Look.Picture.SetPixelData(Canvas.Pixels, 0);
            Look.Picture.Apply(false, false);
            Uploads++;
        }

        // ------------------------------------------------------------------------------------------------ pens

        private void Pen(int i, bool open, ref Vector2 point, ref bool hover)
        {
            var pen = tools[i];
            if (pen == null || !pen.Held || pen.tip == null || !open || !Tracked(pen.Hand))
            {
                if (owner == i) Stop();
                // (Tracking lost for a moment: a new line can start where it comes back. Anything else: off the board first.)
                near[i] = !open || pen == null || !pen.Held;
                if (pen == null || !pen.Held) taken[i] = true;
                return;
            }
            var contact = FaceWorkshopSettings.Instance.contact;
            bool inside = OnBoard(pen.tip.position, out var at, out float off);
            bool touch = off <= contact.x && off >= -contact.y;
            // (Taken off the ledge it points through the board: it draws only once it has been in front of it.)
            if (inside && off > contact.x + 0.01f) taken[i] = false;
            if (inside && off < 0.12f && off >= -contact.y)
            {
                point = at;
                hover = true;
            }
            if (owner == i)
            {
                if (touch && inside && Near(at)) Go(at);
                else Stop();
            }
            else if (touch && inside && !near[i] && owner == Nobody) StartStroke(i, at, pen.eraser);
            // (Over the edge and back in is a new line; a pen still stuck in the board after a page change isn't.)
            if ((!touch || !inside) && !taken[i]) near[i] = false;
        }

        // ------------------------------------------------------------------------------------------------ rays

        private void Ray(int i, bool open, ref Vector2 point, ref bool hover)
        {
            int me = Rays + i;
            var hand = Hand(i);
            var fist = Fist(i, hand);
            var from = hand != null ? hand.RayOrigin : null;
            if (!open || from == null || fist == null || !Tracked(i))
            {
                if (owner == me) Stop();
                pulled[i] = true;
                aimed[i] = false;
                return;
            }
            var s = FaceWorkshopSettings.Instance;
            // A hand whose pen is at the board draws with the pen.
            if (owner != me)
                for (int t = 0; t < tools.Length; t++)
                    if (tools[t] != null && tools[t].Held && tools[t].Hand == i && (owner == t || PenClose(tools[t]))) { pulled[i] = true; aimed[i] = false; return; }
            bool on = Aim(from.position, from.forward, out var at);
            if (on)
            {
                float keep = aimed[i] ? Mathf.Pow(s.raySmoothing, Time.deltaTime * 72f) : 0f;
                at = smooth[i] = Vector2.Lerp(at, smooth[i], keep);
                if (!hover || owner == me) point = at;
                hover = true;
            }
            aimed[i] = on;
            float pull = fist.TriggerValue;
            if (owner == me)
            {
                if (on && pull > s.trigger.y && Near(at)) Go(at);
                else Stop();
            }
            else if (on && pull >= s.trigger.x && !pulled[i] && owner == Nobody) StartStroke(me, at, false);
            // (Only a trigger pulled while it points at the board starts a line: not one pulled on a button and dragged over.)
            if (pull >= s.trigger.x) pulled[i] = true;
            else if (pull <= s.trigger.y) pulled[i] = false;
        }

#if UNITY_EDITOR
        // Played in the Editor without a headset (Pc Controls): the crosshair draws with the left mouse button.
        private const int Crosshair = Rays + 2;
        private bool mouseWas = true;
        internal static bool PcPlay => Locomotion.PcControls.Active != null && Locomotion.PcControls.Active.isActiveAndEnabled;

        private void Mouse(bool open, ref Vector2 point, ref bool hover)
        {
            var eyes = Camera.main;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (!open || !PcPlay || eyes == null || mouse == null)
            {
                if (owner == Crosshair) Stop();
                mouseWas = true;
                return;
            }
            bool down = mouse.leftButton.isPressed, on = Aim(eyes.transform.position, eyes.transform.forward, out var at);
            if (on)
            {
                point = at;
                hover = true;
            }
            if (owner == Crosshair)
            {
                if (on && down && Near(at)) Go(at);
                else Stop();
            }
            else if (on && down && !mouseWas && owner == Nobody) StartStroke(Crosshair, at, false);
            mouseWas = down;
        }
#endif

        private bool PenClose(FaceMarker pen) => pen.tip != null && OnBoard(pen.tip.position, out _, out float off) && off < 0.05f && off > -0.12f;

        // ------------------------------------------------------------------------------------------------ the line

        private void StartStroke(int who, Vector2 at, bool eraser)
        {
            owner = who;
            last = at;
            if (Dragging) return;
            bool rub = Erase || eraser;
            Canvas.Begin(at, Ink, rub ? Width * FaceWorkshopSettings.Instance.eraserTimes : Width, rub, Mirror);
        }

        private void Go(Vector2 at)
        {
            if (Dragging) Dragged?.Invoke(at - last);
            else Canvas.Add(at);
            last = at;
        }

        private bool Near(Vector2 at) => (at - last).sqrMagnitude < Jump * Jump * FaceCanvas.Size * FaceCanvas.Size;

        private void Cursor(Vector2 at)
        {
            var r = area.rect;
            cursor.anchoredPosition = new Vector2((at.x / FaceCanvas.Size - 0.5f) * r.width, (at.y / FaceCanvas.Size - 0.5f) * r.height);
            float wide = Mathf.Max(5f, (Erase ? Width * FaceWorkshopSettings.Instance.eraserTimes : Width) / FaceCanvas.Size * r.width);
            cursor.sizeDelta = Dragging ? new Vector2(16f, 16f) : new Vector2(wide, wide);
            if (cursorLook != null) cursorLook.color = Erase || Dragging ? new Color(0.35f, 0.4f, 0.5f, 0.8f) : new Color32(Ink.r, Ink.g, Ink.b, 200);
        }

        // ------------------------------------------------------------------------------------------------ where

        /// <summary>Where a point is on the drawing (pixels), and how far in front of the board (metres; behind it: below 0).</summary>
        public bool OnBoard(Vector3 world, out Vector2 at, out float off)
        {
            var local = area.InverseTransformPoint(world);
            off = -local.z * area.lossyScale.z;
            return Pixel(local, out at);
        }

        private bool Aim(Vector3 from, Vector3 way, out Vector2 at)
        {
            at = default;
            // (The board's front looks along its -Z.)
            float facing = Vector3.Dot(way, area.forward);
            if (facing < 0.05f) return false;
            float far = Vector3.Dot(area.position - from, area.forward) / facing;
            return far > 0.02f && far < 4f && Pixel(area.InverseTransformPoint(from + way * far), out at);
        }

        private bool Pixel(Vector3 local, out Vector2 at)
        {
            var r = area.rect;
            float u = (local.x - r.xMin) / r.width, v = (local.y - r.yMin) / r.height;
            at = new Vector2(u, v) * FaceCanvas.Size;
            return u >= 0f && u <= 1f && v >= 0f && v <= 1f;
        }

        /// <summary>Where a spot of the drawing (pixels) is in the world (tests).</summary>
        public Vector3 WorldOf(Vector2 at)
        {
            var r = area.rect;
            return area.TransformPoint(new Vector3(r.xMin + at.x / FaceCanvas.Size * r.width, r.yMin + at.y / FaceCanvas.Size * r.height, 0f));
        }

        // ------------------------------------------------------------------------------------------------ hands

        /// <summary>The left (0) or right (1) hand.</summary>
        public static FairyHand Hand(int i)
        {
            var all = FairyHand.All;
            for (int n = 0; n < all.Count; n++)
                if (all[n] != null && all[n].IsLeft == (i == 0)) return all[n];
            return null;
        }

        private Fist Fist(int i, FairyHand hand)
        {
            if (hand == null) return null;
            if (fists[i] == null || fists[i].gameObject != hand.gameObject) fists[i] = hand.GetComponent<Fist>();
            return fists[i];
        }

        // (No device at all, the Editor's keyboard play: nothing to lose.)
        private static bool Tracked(int i)
        {
            if (i is < 0 or > 1) return true;
            if (TestLost[i]) return false;
            var device = InputDevices.GetDeviceAtXRNode(Nodes[i]);
            return !device.isValid || !device.TryGetFeatureValue(CommonUsages.isTracked, out bool has) || has;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => TestLost[0] = TestLost[1] = false;
    }
}
