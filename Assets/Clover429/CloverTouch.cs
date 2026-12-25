using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Clover429
{
    /// <summary>
    /// Shows on a button's Clover plate what the button is doing: pointed at (by either hand), pressed, shut off, or asking
    /// SURE?. It only watches: the button's own box stays the thing that's hit, at its full size, and its clicks go where they
    /// always went. Nothing runs per frame. Whoever shuts the button off or on calls Refresh.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CloverTouch : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        // (Kept when a row is copied from its template.)
        [SerializeField] private Button button;
        [SerializeField] private CloverFrame frame;
        [SerializeField] private CanvasGroup dim;
        [SerializeField] private CloverKey lift;

        private readonly HashSet<int> over = new(), down = new();
        private bool sure;

        /// <summary>
        /// Look: what the player sees of the button (plate, texts, model), a child of it; it dims when the button is shut off,
        /// and lifts a little when pointed at (Clover Key, still for Reduced Motion).
        /// </summary>
        public static CloverTouch Add(Button button, RectTransform look, CloverFrame frame)
        {
            var touch = button.gameObject.AddComponent<CloverTouch>();
            touch.button = button;
            touch.frame = frame;
            touch.dim = look.gameObject.AddComponent<CanvasGroup>();
            touch.dim.blocksRaycasts = false;
            touch.lift = button.gameObject.AddComponent<CloverKey>();
            touch.lift.Look = look;
            // The plate shows the states: the button itself tints nothing.
            button.transition = Selectable.Transition.None;
            touch.Refresh();
            return touch;
        }

        /// <summary>It waits for a second press.</summary>
        public bool Sure
        {
            get => sure;
            set
            {
                sure = value;
                Refresh();
            }
        }

        public void Refresh()
        {
            if (button == null || frame == null) return;
            bool on = button.IsInteractable();
            frame.Show(!on ? CloverFrame.State.Off : sure ? CloverFrame.State.Sure : down.Count > 0 ? CloverFrame.State.Press :
                over.Count > 0 ? CloverFrame.State.Hover : CloverFrame.State.Idle);
            if (dim != null) dim.alpha = on ? 1f : 0.55f;
            if (lift != null && lift.enabled != on) lift.enabled = on;
        }

        public void OnPointerEnter(PointerEventData e)
        {
            over.Add(e.pointerId);
            Refresh();
        }

        public void OnPointerExit(PointerEventData e)
        {
            over.Remove(e.pointerId);
            down.Remove(e.pointerId);
            Refresh();
        }

        public void OnPointerDown(PointerEventData e)
        {
            down.Add(e.pointerId);
            Refresh();
        }

        public void OnPointerUp(PointerEventData e)
        {
            down.Remove(e.pointerId);
            Refresh();
        }

        // Hidden (paused) or closed with a pointer on it: nothing points at it any more.
        private void OnDisable()
        {
            over.Clear();
            down.Clear();
            Refresh();
        }
    }
}
