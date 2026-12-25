using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Clover429
{
    /// <summary>
    /// The Clover look of the Level Up menu and its Bonus Stats panel, put on when the game starts (Level Up Menu, Awake), so
    /// the scene and its set-up menu stay as they are. The menu keeps its own objects, texts and buttons where they were and
    /// goes on filling them in; the old faces turn clear but still stop the pointer (a click on the menu doesn't close it).
    /// Its rows: Level Up Stat Row, Wear.
    /// </summary>
    public static class CloverLevelUp
    {
        /// <summary>Glow: what lights the bonus arrow up; the menu sets how much.</summary>
        public static void Wear(RectTransform panel, TMP_Text level, TMP_Text points, TMP_Text exp, RectTransform expFill, Button arrow,
            RectTransform bonusPanel, TMP_Text bonusPoints, out CanvasRenderer glow)
        {
            glow = null;
            if (panel.Find("Clover Face") != null) return;
            CloverLook.Panel(panel, true);
            if (panel.Find("Background") is { } back && back.TryGetComponent(out Image face)) Clear(face);
            CloverLook.Dress(level, true, CloverLook.Gold);
            CloverLook.Dress(points, true, CloverLook.LeafLight);
            if (panel.Find("Hint") is { } hint) CloverLook.Dress(hint.GetComponent<TMP_Text>(), false, CloverLook.Ivory);
            if (expFill != null && expFill.parent is RectTransform bar) Exp(bar, expFill, exp);

            if (bonusPanel != null)
            {
                CloverLook.Panel(bonusPanel, true);
                if (bonusPanel.TryGetComponent(out Image own)) Clear(own);
                if (bonusPanel.Find("Title") is { } title) CloverLook.Dress(title.GetComponent<TMP_Text>(), true, CloverLook.Gold);
                CloverLook.Dress(bonusPoints, true, CloverLook.LeafLight);
            }
            if (arrow == null || !(arrow.targetGraphic is Image box)) return;
            var sign = arrow.GetComponentInChildren<TMP_Text>(true);
            Key(arrow, box, sign, out var plate, out _);
            plate.Gold = true;
            if (sign != null) sign.color = CloverLook.StepDark;
            // The same key pointed at, over it: it comes and goes without anything being drawn again.
            var lit = CloverFrame.Make(plate.transform.parent, "Glow", CloverFrame.Kind.Key, 14f);
            lit.Gold = true;
            lit.Show(CloverFrame.State.Lit);
            lit.transform.SetSiblingIndex(1);
            glow = lit.canvasRenderer;
            glow.SetAlpha(0f);
        }

        /// <summary>A button that was there already: its box turns clear, a key's plate shows in it, its sign moves onto the plate.</summary>
        public static void Key(Button button, Image box, TMP_Text sign, out CloverFrame plate, out CloverTouch touch)
        {
            var face = new GameObject("Face", typeof(RectTransform));
            face.layer = button.gameObject.layer;
            face.transform.SetParent(button.transform, false);
            var rect = (RectTransform)face.transform;
            CloverLook.Stretch(rect);
            plate = CloverFrame.Make(rect, "Plate", CloverFrame.Kind.Key, 14f);
            if (sign != null)
            {
                sign.transform.SetParent(rect, false);
                CloverLook.Dress(sign, true, CloverLook.Ivory);
            }
            touch = CloverTouch.Add(button, rect, plate);
            Clear(box);
        }

        // The EXP in words over a thin dark track with a gold fill (the menu stretches the fill, as before).
        private static void Exp(RectTransform bar, RectTransform fill, TMP_Text words)
        {
            if (bar.TryGetComponent(out Image track)) track.enabled = false;
            if (fill.TryGetComponent(out Image old)) old.enabled = false;
            const float high = 17f;
            bar.anchoredPosition += new Vector2(0f, -(bar.sizeDelta.y - high) * bar.pivot.y);
            bar.sizeDelta = new Vector2(bar.sizeDelta.x, high);
            CloverFrame.Make(bar, "Track", CloverFrame.Kind.Bar, 6f).transform.SetAsFirstSibling();
            CloverFrame.Make(fill, "Gold", CloverFrame.Kind.Bar, 6f).Gold = true;
            if (words == null) return;
            CloverLook.Dress(words, false, CloverLook.Ivory);
            words.alignment = TextAlignmentOptions.Left;
            var at = words.rectTransform;
            at.anchorMin = new Vector2(0f, 1f);
            at.anchorMax = Vector2.one;
            at.pivot = new Vector2(0.5f, 0f);
            at.anchoredPosition = new Vector2(0f, 1f);
            at.sizeDelta = new Vector2(-4f, 24f);
        }

        // Not seen, but still in the pointer's way.
        private static void Clear(Image image)
        {
            image.color = Color.clear;
            image.canvasRenderer.cullTransparentMesh = true;
        }
    }
}
