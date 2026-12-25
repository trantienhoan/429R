using UnityEngine;

namespace Game.Menus
{
    /// <summary>
    /// Shows this object's signs (its canvases and meshes) only until the save slot being played has seen them (Show Once;
    /// a new save slot shows them again): after that, switching it on shows nothing. Once it has been shown and is switched off again (e.g. GAMESTAGES
    /// hides the walk tutorial signs when the player reaches the Fairy), it's remembered; quitting while it's up shows it
    /// again next time. Goes on the root of the signs, e.g. "Walk Tutorial Signs".
    /// </summary>
    public class OncePerInstall : MonoBehaviour
    {
        [Tooltip("The name it's remembered by (one of Show Once's keys).")]
        [SerializeField] private string key = "WalkTutorialSigns";

        private static bool quitting;
        private bool showing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            quitting = false;
            Application.quitting -= OnQuitting;
            Application.quitting += OnQuitting;
        }

        private static void OnQuitting() => quitting = true;

        /// <summary>
        /// The game is being reset to a new install: signs showing now aren't remembered as seen when the scene goes, so
        /// they show again.
        /// </summary>
        public static void ForgetShowing()
        {
            foreach (var signs in FindObjectsByType<OncePerInstall>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                signs.showing = false;
        }

        /// <summary>
        /// A save slot was read (Show Once): signs that are switched on already show or hide by what that slot has seen.
        /// </summary>
        public static void Recheck()
        {
            foreach (var signs in FindObjectsByType<OncePerInstall>(FindObjectsSortMode.None))
                signs.Decide();
        }

        private void Awake()
        {
            if (key != "WalkTutorialSigns") return;
            foreach (var canvas in GetComponentsInChildren<Canvas>(true))
            {
                var line = canvas.transform.Find("Line")?.GetComponent<TMPro.TMP_Text>();
                TipBoard.DressSign((RectTransform)canvas.transform, line, false);
                foreach (var picture in canvas.GetComponentsInChildren<UnityEngine.UI.RawImage>(true)) TutorialPictures.Dress(picture);
            }
        }

        private void OnEnable() => Decide();

        private void Decide()
        {
            showing = !ShowOnce.WasShown(key);
            // Hidden by switching its parts off (it can't switch itself off while it's being switched on).
            foreach (var canvas in GetComponentsInChildren<Canvas>(true)) canvas.enabled = showing;
            foreach (var look in GetComponentsInChildren<Renderer>(true)) look.enabled = showing;
        }

        private void OnDisable()
        {
            if (showing && !quitting) ShowOnce.Remember(key);
            showing = false;
        }
    }
}
