using System.Collections.Generic;
using Clover429;
using Game.FaceWorkshop;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Adventure
{
    /// <summary>
    /// The Knight's colours (emerald, gold, ivory; Clover Look) on boards that were made before them, as they wake up: the
    /// painting booth, and words that stand in the air. Their prefabs stay as they are, and with the Clover look off nothing is
    /// changed.
    /// </summary>
    public static class KnightSkin
    {
        // The booth's own colours (Face Booth Builder), and what each becomes. Its paper and its inks aren't here: they stay.
        private static readonly (Color was, Color now)[] Booth_ =
        {
            (new Color(0.07f, 0.09f, 0.16f), CloverLook.Deep), (new Color(0.16f, 0.2f, 0.32f), CloverLook.Emerald),
            (new Color(1f, 0.58f, 0.1f), CloverLook.GoldWarm), (new Color(1f, 0.62f, 0.12f), CloverLook.GoldWarm),
            (new Color(0.2f, 0.62f, 0.3f), CloverLook.EmeraldLight), (new Color(0.75f, 0.22f, 0.2f), CloverLook.Danger),
            (new Color(1f, 0.86f, 0.35f), CloverLook.Gold), (new Color(0.75f, 0.82f, 0.95f), CloverLook.Ivory),
            (new Color(0.8f, 0.86f, 0.96f), CloverLook.Ivory), (new Color(0.15f, 0.2f, 0.35f), CloverLook.StepDark),
        };

        /// <summary>The painting booth. Before it colours its inks.</summary>
        public static void Booth(FaceBooth booth, IEnumerable<FaceButton> buttons)
        {
            if (!CloverLook.On || booth == null) return;
            foreach (var g in booth.GetComponentsInChildren<Graphic>(true))
            {
                if (g is RawImage) continue;
                g.color = Of(g.color);
                if (g is TMP_Text text) Letters(text, text == booth.title || text.GetComponentInParent<FaceButton>(true) != null);
            }
            foreach (var b in buttons)
            {
                b.off = Of(b.off);
                b.on = Of(b.on);
            }
        }

        /// <summary>Words in the air: the Knight's letters, their colour as it is.</summary>
        public static void Letters(TMP_Text text, bool title = true)
        {
            if (!CloverLook.On || text == null) return;
            CloverLook.Dress(text, title, text.color);
        }

        private static Color Of(Color was)
        {
            foreach (var (from, to) in Booth_)
                if (Mathf.Abs(was.r - from.r) + Mathf.Abs(was.g - from.g) + Mathf.Abs(was.b - from.b) < 0.02f) return new Color(to.r, to.g, to.b, was.a);
            return was;
        }
    }
}
