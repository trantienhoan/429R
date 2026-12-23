using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Clover429
{
    /// <summary>
    /// Hold to confirm, for the keys that can't be undone (Empty Slot, Reset Options): the gold fill grows while a ray or
    /// finger holds the key and fires once when full. Letting go or moving off drains it. Paused time (unscaled).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CloverHold : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [Min(0.2f)]
        [SerializeField] private float seconds = 2f;

        private readonly HashSet<int> pressing = new();
        private float progress;
        private bool fired;

        /// <summary>Full: once per press (let go to fire again).</summary>
        public event Action Held;

        /// <summary>Grows from the key's left edge to its right edge as it is held (its right anchor follows).</summary>
        public RectTransform Fill { get; set; }

        public float Seconds
        {
            get => seconds;
            set => seconds = Mathf.Max(0.2f, value);
        }

        public float Progress => progress;

        public void OnPointerDown(PointerEventData eventData) => pressing.Add(eventData.pointerId);

        public void OnPointerUp(PointerEventData eventData) => LetGo(eventData.pointerId);

        public void OnPointerExit(PointerEventData eventData) => LetGo(eventData.pointerId);

        private void LetGo(int pointer)
        {
            pressing.Remove(pointer);
            if (pressing.Count == 0) fired = false;
        }

        private void OnDisable()
        {
            pressing.Clear();
            fired = false;
            progress = 0f;
            Show();
        }

        private void Update()
        {
            if (pressing.Count == 0 && progress <= 0f) return;

            float step = Time.unscaledDeltaTime / seconds;
            progress = pressing.Count > 0 && !fired ? Mathf.Min(1f, progress + step) : Mathf.Max(0f, progress - step * 3f);
            Show();
            if (progress < 1f || fired) return;

            fired = true;
            progress = 0f;
            Show();
            Held?.Invoke();
        }

        private void Show()
        {
            if (Fill == null) return;
            Fill.anchorMax = new Vector2(progress, Fill.anchorMax.y);
            if (Fill.gameObject.activeSelf != progress > 0f) Fill.gameObject.SetActive(progress > 0f);
        }
    }
}
