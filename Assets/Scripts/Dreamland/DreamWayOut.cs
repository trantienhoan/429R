using UnityEngine;
using UnityEngine.UI;

namespace Game.Dreamland
{
    /// <summary>
    /// The way back: the arch's moon charm, and Return to Rooftop on the pause menu (only during a visit). Both work with full
    /// hands: a toy in the hand stays on the island.
    /// </summary>
    [DisallowMultipleComponent]
    public class DreamWayOut : MonoBehaviour
    {
        public DreamTouch charm;
        [Tooltip("The words on the pause menu's button.")]
        public string menuLabel = "Return to Rooftop";
        public Color menuColour = new(0.42f, 0.36f, 0.72f, 1f);

        private Game.Menus.PauseMenu menu;
        private Button button;
        private Vector3 charmAt;

        public Button MenuButton => button;

        private void Awake()
        {
            if (charm != null)
            {
                charm.Touched += OnCharm;
                charmAt = charm.transform.localPosition;
            }
            Game.Menus.PauseMenu.PauseChanged += OnPause;
        }

        private void OnDestroy()
        {
            Game.Menus.PauseMenu.PauseChanged -= OnPause;
            if (charm != null) charm.Touched -= OnCharm;
            if (button != null) Destroy(button.gameObject);
        }

        private void Update()
        {
            if (charm == null) return;
            charm.transform.localPosition = charmAt + Vector3.up * (Mathf.Sin(Time.time * 1.6f) * 0.03f);
            charm.transform.Rotate(0f, 25f * Time.deltaTime, 0f, Space.World);
        }

        private static void OnCharm(DreamTouch _)
        {
            if (DreamSession.Instance != null) DreamSession.Instance.Leave();
        }

        private void OnPause()
        {
            bool show = Game.Menus.PauseMenu.IsPaused && DreamSession.Instance != null && DreamSession.Instance.Now == DreamSession.Phase.Visiting;
            if (show && button == null)
            {
                menu = FindAnyObjectByType<Game.Menus.PauseMenu>(FindObjectsInactive.Include);
                if (menu != null) button = menu.ExtraButton(menuLabel, menuColour, FromMenu);
            }
            if (button != null) button.gameObject.SetActive(show);
        }

        /// <summary>The button's click: the menu closes first (time runs again), then home.</summary>
        public void FromMenu()
        {
            if (menu != null) menu.Resume();
            if (DreamSession.Instance != null) DreamSession.Instance.Leave();
        }
    }
}
