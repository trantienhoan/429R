using Clover429;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace Game.Menus
{
    /// <summary>What a tip card adds to the Knight's board (Tip Board): one icon, or the letter of the button it is about, in
    /// the top left corner, and a small Next key hanging under the board.</summary>
    public static class TipFace
    {
        // On the board, in its units (1 = 1 mm).
        private const float IconSize = 104f;
        private static readonly Vector2 IconAt = new(84f, -78f);
        private static readonly Vector2 KeySize = new(210f, 76f);
        private const float KeyDrop = 12f;

        public static GameObject Icon(RectTransform board, TipCatalog.Tip tip)
        {
            if (board == null || tip == null) return null;
            string letter = TipCoach.NamesButton(tip) ? TipCoach.ButtonName(tip.button) : null;
            // (Not a lettered button: the card's own icon.)
            bool lettered = letter != null && letter.Length == 1;
            if (!lettered && tip.icon == CloverIcon.Kind.Crest) return Clover(board);
            var icon = CloverIcon.Make(board, "Tip Icon", lettered ? CloverIcon.Kind.Badge : tip.icon,
                lettered ? CloverLook.Emerald : tip.icon == CloverIcon.Kind.Star ? CloverLook.Gold : Color.white);
            var rect = icon.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.sizeDelta = new Vector2(IconSize, IconSize);
            rect.anchoredPosition = IconAt;
            if (!lettered) return icon.gameObject;
            var text = CloverLook.Text("Letter", rect, letter, true, IconSize * 0.6f, 20f, CloverLook.Ivory, TextAlignmentOptions.Center, false);
            CloverLook.Stretch(text.rectTransform);
            return icon.gameObject;
        }

        // A plain clover (the crest's points would stick out over the board's corner).
        private static GameObject Clover(RectTransform board)
        {
            var go = new GameObject("Tip Icon", typeof(RectTransform)) { layer = board.gameObject.layer };
            var rect = (RectTransform)go.transform;
            rect.SetParent(board, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.sizeDelta = new Vector2(IconSize, IconSize) * 0.85f;
            rect.anchoredPosition = IconAt;
            var mark = go.AddComponent<Game.Leveling.CloverMark>();
            mark.raycastTarget = false;
            mark.Filled = true;
            return go;
        }

        public static GameObject NextKey(RectTransform board, UnityAction press)
        {
            if (board == null) return null;
            // Only the key takes a ray or a finger; the board itself is hit with the hands, as before.
            foreach (var graphic in board.GetComponentsInChildren<Graphic>(true)) graphic.raycastTarget = false;
            if (!board.TryGetComponent<TrackedDeviceGraphicRaycaster>(out _)) board.gameObject.AddComponent<TrackedDeviceGraphicRaycaster>();

            var go = new GameObject("Next", typeof(RectTransform)) { layer = board.gameObject.layer };
            var rect = (RectTransform)go.transform;
            rect.SetParent(board, false);
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(1f, 1f);
            rect.sizeDelta = KeySize;
            rect.anchoredPosition = new Vector2(-30f, -KeyDrop);
            var box = go.AddComponent<Image>();
            box.color = Color.clear;
            box.canvasRenderer.cullTransparentMesh = true;
            var button = go.AddComponent<Button>();
            button.targetGraphic = box;
            button.onClick.AddListener(press);
            var face = (RectTransform)new GameObject("Face", typeof(RectTransform)) { layer = go.layer }.transform;
            face.SetParent(rect, false);
            CloverLook.Stretch(face);
            var plate = CloverFrame.Make(face, "Plate", CloverFrame.Kind.Card, 18f);
            CloverTouch.Add(button, face, plate);
            CloverLook.Stretch(CloverLook.Text("Label", face, "Next", true, 40f, 20f, CloverLook.Ivory, TextAlignmentOptions.Center, false).rectTransform);
            return go;
        }
    }
}
