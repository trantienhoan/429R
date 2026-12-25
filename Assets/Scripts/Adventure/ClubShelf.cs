using Game.Menus;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Game.Adventure
{
    /// <summary>
    /// What Gate 2's corner shows once the Arena is won (docs/429-All-Gates-and-Runner.md section 4): the Champion's belt to
    /// pick up, and one line of records under it. Only a toy: it can't be stored or sold, it pays nothing, and it comes and goes
    /// with the gate's board. A belt thrown away is back at the next visit.
    /// </summary>
    public sealed class ClubShelf : MonoBehaviour
    {
        private static readonly string[] Levels = { "EASY", "HARD", "EXPERT" };
        private GateLobby seen;
        private GameObject belt;

        /// <summary>For tests: the belt lies there; what's written under it.</summary>
        public static GameObject Belt { get; private set; }
        public static string Words { get; private set; } = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Begin()
        {
            Belt = null;
            Words = "";
            var go = new GameObject("Club Shelf") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            go.AddComponent<ClubShelf>();
        }

        private void Update()
        {
            var now = GateLobby.Current;
            // (Unity calls a destroyed lobby equal to none: the belt would stay.)
            if (ReferenceEquals(now, seen) && (now != null || belt == null)) return;
            seen = now;
            if (belt != null) Destroy(belt);
            belt = Belt = null;
            Words = "";
            if (now != null && GateGameSettings.Gate2 && ChoiceBoard.Current != null && System.Linq.Enumerable.Contains(ChoiceBoard.Current.Ids, "box.arena")) Put(now.transform);
        }

        private void Put(Transform lobby)
        {
            var arena = System.Array.Find(AdventureSettings.I.gates.list, a => a.id == "box.arena");
            var club = System.Array.Find(AdventureSettings.I.gates.list, a => a.id == "box.club");
            GameObject look = null;
            foreach (var rival in GateGameSettings.I.rivals) if (rival.belt != null) look = rival.belt;
            if (arena == null || look == null) return;
            // The highest level won, and the most knockdowns of all rivals.
            int won = -1, most = 0;
            for (int level = 0; level < 3; level++)
            {
                if (FreePlayBests.Best(arena.id + ":" + level) != null) won = level;
                if (club != null) foreach (var rival in GateGameSettings.I.rivals) most = Mathf.Max(most, FreePlayBests.Best($"{club.id}:{level}.{rival.way}") ?? 0);
            }
            if (won < 0) return;
            string time = FreePlayBests.Say(arena, FreePlayBests.Best(arena.id + ":" + won).Value);
            Words = $"{Levels[won]} CHAMPION \u2022 {time}" + (most > 0 ? $" \u2022 {most} {(most == 1 ? "KO" : "KOs")}" : "");

            // To the left, over the shelf of medals.
            var at = lobby.TransformPoint(new Vector3(-1.1f, 1.42f, 0.7f));
            var face = Quaternion.LookRotation(Vector3.ProjectOnPlane(at - lobby.position, Vector3.up));
            belt = Belt = new GameObject("Champion Belt (toy)");
            belt.transform.SetPositionAndRotation(at, face * Quaternion.Euler(0f, 180f, 0f));
            var shown = Instantiate(look, belt.transform).transform;
            shown.localPosition = Vector3.zero;
            shown.localRotation = Quaternion.identity;
            shown.localScale = Vector3.one * 0.55f;
            var size = new Bounds(at, Vector3.zero);
            foreach (var r in shown.GetComponentsInChildren<Renderer>()) size.Encapsulate(r.bounds);
            var box = belt.AddComponent<BoxCollider>();
            box.center = belt.transform.InverseTransformPoint(size.center);
            box.size = new Vector3(0.34f, 0.14f, 0.3f);
            // (It hangs there till a hand takes it.)
            var body = belt.AddComponent<Rigidbody>();
            body.mass = 0.6f;
            body.isKinematic = true;
            var grab = belt.AddComponent<XRGrabInteractable>();
            grab.useDynamicAttach = true;
            grab.throwOnDetach = true;
            grab.selectExited.AddListener(_ =>
            {
                body.isKinematic = false;
                body.useGravity = true;
            });

            var sign = WorldUI.CreatePanel("Records", 420f, 54f, 0.0011f, Clover429.CloverLook.On ? Color.clear : new Color(0.1f, 0.08f, 0.16f, 0.9f));
            sign.SetParent(lobby, true);
            sign.SetPositionAndRotation(at + Vector3.down * 0.17f, face);
            if (Clover429.CloverLook.On)
            {
                Clover429.CloverLook.Panel(sign, false, 16f);
                Clover429.CloverLook.Stretch(Clover429.CloverLook.Text("Text", sign, Words, true, 24f, 12f, Clover429.CloverLook.Gold).rectTransform, 12f);
                return;
            }
            var text = WorldUI.CreateText("Text", sign, Words, 24f, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center, Color.white, null);
            WorldUI.Stretch(text.rectTransform);
            text.enableAutoSizing = true;
            text.fontSizeMin = 12f;
            text.fontSizeMax = 24f;
        }
    }
}
