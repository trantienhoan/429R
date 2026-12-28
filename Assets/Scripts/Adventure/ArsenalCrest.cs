using Clover429;
using UnityEngine;

namespace Game.Adventure
{
    /// <summary>
    /// The Knight's Arsenal's seal, on gate 1's board under its two games while it isn't won: a lock, what it takes, and a medal's
    /// place for each of the two games, empty or in the medal's colour. Only shows; nothing on it can be pressed.
    /// </summary>
    public class ArsenalCrest : MonoBehaviour
    {
        /// <summary>The room it takes on the board.</summary>
        public const float High = 84f;
        private const float Socket = 66f, Edge = 14f, LockHigh = 26f;

        /// <summary>For tests: the medals it shows (bow, hammer).</summary>
        public (int bow, int hammer) Shown { get; private set; }

        public static ArsenalCrest Put(ChoiceBoard board)
        {
            if (board == null || board.Strip == null) return null;
            var crest = board.Strip.gameObject.AddComponent<ArsenalCrest>();
            crest.Make((RectTransform)crest.transform);
            return crest;
        }

        private void Make(RectTransform at)
        {
            bool clover = CloverLook.On;
            float wide = at.sizeDelta.x;
            var back = WorldUI.CreateImage("Back", at, clover ? new Color(CloverLook.StepDark.r, CloverLook.StepDark.g, CloverLook.StepDark.b, 0.6f) : new Color(0f, 0f, 0f, 0.35f));
            back.raycastTarget = false;
            WorldUI.Place(back, 0f, 0f, wide, High);
            Shown = (Medal(at, Arsenal.Bow, Edge), Medal(at, Arsenal.Hammer, wide - Edge - Socket));
            float left = Edge + Socket + 6f, room = wide - 2f * left;
            var padlock = CloverIcon.Make(at, "Lock", CloverIcon.Kind.Lock, clover ? CloverLook.Gold : Color.white);
            CloverLook.Place(padlock, (wide - LockHigh) * 0.5f, 5f, LockHigh, LockHigh);
            var title = CloverLook.Text("Title", at, Arsenal.Title, clover, 22f, 12f, clover ? CloverLook.Gold : Color.white, wrap: false);
            CloverLook.Place(title, left, 6f + LockHigh, room, 26f);
            var line = CloverLook.Text("Line", at, Arsenal.Wanted, false, 18f, 11f, clover ? CloverLook.Ivory : Color.white, wrap: false);
            CloverLook.Place(line, left, 56f, room, 22f);
        }

        // One medal's place, with the game's own weapon in it.
        private static int Medal(RectTransform at, AdventureSettings.Activity a, float left)
        {
            int medal = Arsenal.Medal(a);
            var set = AdventureSettings.I.games;
            var colour = medal == 3 ? set.gold : medal == 2 ? set.silver : medal == 1 ? set.bronze : CloverLook.Step;
            float top = (High - Socket) * 0.5f;
            // (A thin ring stays round an empty one: there's a place to fill.)
            var ring = CloverIcon.Make(at, "Ring " + a.id, CloverIcon.Kind.Badge, medal > 0 ? CloverLook.GoldLight : CloverLook.Dull);
            CloverLook.Place(ring, left, top, Socket, Socket);
            var disc = CloverIcon.Make(at, "Medal " + a.id, CloverIcon.Kind.Badge, colour);
            CloverLook.Place(disc, left + 4f, top + 4f, Socket - 8f, Socket - 8f);
            if (a.model == null) return medal;
            var holder = new GameObject("Model Holder", typeof(RectTransform));
            holder.transform.SetParent(at, false);
            var rect = (RectTransform)holder.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            float scale = at.lossyScale.y;
            rect.anchoredPosition3D = new Vector3(left + Socket * 0.5f, -High * 0.5f, -0.02f / scale);
            ModelLook.Make(a.model, holder.transform, Socket * 0.62f * scale, card: true);
            return medal;
        }
    }
}
