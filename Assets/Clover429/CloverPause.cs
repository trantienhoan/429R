using System.Collections.Generic;
using System.Reflection;
using System.Text;
using Game.Combat;
using Game.Leveling;
using Game.Menus;
using Game.Saving;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Clover429
{
    /// <summary>
    /// The Clover Knight pause screen: a green-and-gold shield with the Knight on a plinth, Resume, the save slot being
    /// played with Switch Slot under it (PauseMenu.SwitchSlot: saves, then the start menu asks for a slot again; greyed
    /// out with the reason while it can't be), Settings and Rest &amp;
    /// Exit, drawn over the original pause menu's panel (this component sits on that panel, Pause Menu Panel). The
    /// original PauseMenu still owns everything: opening and closing, time and sound, the options and both ways out. Each
    /// key here only presses the original control it stands for (its own onClick, only while that control is
    /// available), and the original controls stay in the scene, hidden while this shows. The original Quit and Reset
    /// Progress boxes are used as they are: while one is open the shield steps aside, and it comes back on the home page
    /// when the box closes. Buttons others add to the menu (PauseMenu.ExtraButton: Dreamland, the Face Workshop, Free Play)
    /// get keys of their own under Rest &amp; Exit. Show Clover off (or removing this) brings the original menu back
    /// unchanged. Built once, the first time the menu opens; set up by Tools &gt; 429 Game &gt; Clover Knight.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CloverPause : MonoBehaviour
    {
        private enum Page
        {
            Home,
            Settings,
            Help,
            MyKnight,
            Leave,
            Saves,
            Confirm,
            Switch,
        }

        private enum Style
        {
            Primary,
            Secondary,
            Danger,
        }

        // A button someone added to the menu, and the key that stands for it here.
        private sealed class Extra
        {
            public Button source;
            public RectTransform key;
            public TMP_Text label;
            public CanvasGroup veil;
            public bool madeVeil;
        }

        [Tooltip("Off: the original pause menu shows, as it always did.")]
        [SerializeField] private bool showClover = true;

        [Header("Bound by Tools > 429 Game > Clover Knight > Install")]
        [Tooltip("The headset camera. Left empty, Camera.main is used.")]
        [SerializeField] private Transform head;
        [SerializeField] private Texture2D front;
        [SerializeField] private Texture2D back;
        [SerializeField] private TMP_FontAsset font;
        [Tooltip("For smaller reading text (settings values, Help, My Knight). Empty = the title font.")]
        [SerializeField] private TMP_FontAsset bodyFont;
        [Tooltip("The Knight model on the plinth (a child of this panel, off until the menu builds). Empty, or if it can't " +
                 "be built: the Knight pictures.")]
        [SerializeField] private CloverKnight miniature;
        [SerializeField] private Button resume;
        [SerializeField] private Button quit;
        [SerializeField] private GameObject quitPanel;
        [SerializeField] private GameObject resetPanel;
        [Tooltip("The original Quit box's Re-Dream and Get a Rest buttons: the Rest & Exit page here presses them (their " +
                 "owner, the Pause Menu, does the leaving). Either empty: the original box opens instead.")]
        [SerializeField] private Button redream;
        [SerializeField] private Button rest;
        [Tooltip("The Pause Menu (Resume before the game starts again after Empty Slot or Reset Options).")]
        [SerializeField] private PauseMenu menu;
        [Tooltip("The original menu's tip (PauseMenu picks a new one each time it opens), shown on the Help page.")]
        [SerializeField] private TMP_Text tip;
        [Tooltip("The original menu's own parts, hidden while this shows: Background, Title, Tip, Buttons, Options.")]
        [SerializeField] private Transform[] original;
        [Tooltip("Arm swing, height -, height +, vignette, damage numbers, health, High Eye, FPS, volume -, volume +.")]
        [SerializeField] private Button[] actions;
        [Tooltip("Arm swing, height, vignette, damage numbers, health, High Eye, FPS, volume.")]
        [SerializeField] private TMP_Text[] labels;
        [Tooltip("Played on each press here (not Resume: the menu's own close sound plays). Empty = none.")]
        [SerializeField] private AudioClip pressSound;
        [Range(0f, 1f)]
        [SerializeField] private float pressVolume = 0.6f;

        [Header("Placing")]
        [Tooltip("Where it opens, in metres from the head (x right, y up, z forward), turning with the head.")]
        [SerializeField] private Vector3 offset = new(0f, -0.04f, 0.85f);
        [Tooltip("Closer, to poke it with a finger: opened at Near Distance and made smaller, so it looks the same size.")]
        [SerializeField] private bool near;
        [Min(0.3f)]
        [SerializeField] private float nearDistance = 0.55f;

        [Header("Save slot")]
        [Tooltip("Empty Slot and Reset Options & Tips fire only after the key is held this long.")]
        [Min(0.5f)]
        [SerializeField] private float confirmHoldSeconds = 2f;

        private const float Width = 780f;
        private const float Height = 540f;
        private const float ColumnX = 155f;
        // How far keys stay inside the shield's outline: the gold rim and a little air.
        private const float RimInset = 34f;
        private const string BossQuitMessage =
            "No resting in the boss fight.\n\n" +
            "Re-Dream: start over from the very beginning. Your candies, items and level are kept; this run's candy " +
            "points, gloves, armor and seed pieces are not.";

        private static readonly Color DeepGreen = Hex(0x073A27);
        private static readonly Color Emerald = Hex(0x0D664C);
        private static readonly Color Gold = Hex(0xFFD34D);
        private static readonly Color Ivory = Hex(0xFFF3D4);
        private static readonly Color GoldDark = Hex(0xA8781A);
        private static readonly Color EmeraldDark = Hex(0x04301F);
        private static readonly Color Recess = Hex(0x042A1B);
        private static readonly Color RecessEdge = Hex(0x0F5A3B);
        private static readonly Color Leaf = Hex(0x5CC93B);
        private static readonly Color LeafDark = Hex(0x174F14);
        private static readonly Color LeafLight = Hex(0x9BE878);
        private static readonly Color Danger = Hex(0xA8322A);
        private static readonly Color DangerDark = Hex(0x55140F);

        private readonly List<GameObject> hidden = new();
        private readonly List<Extra> extras = new();
        private readonly List<RectTransform> column = new();
        private readonly TMP_Text[] values = new TMP_Text[8];
        private readonly Button[] mirrors = new Button[10];
        private RectTransform page;
        private RectTransform home;
        private RectTransform settings;
        private RectTransform help;
        private RectTransform myKnight;
        private RectTransform leave;
        private RectTransform saves;
        private RectTransform confirm;
        private RectTransform change;
        private TMP_Text slotText;
        private Button switchKey;
        private CanvasGroup switchLook;
        private TMP_Text switchTitle;
        private TMP_Text switchText;
        private TMP_Text stayLabel;
        private TMP_Text goLabel;
        private GameObject stayKey;
        private float nextSlotLook;
        private TMP_Text leaveText;
        private Button restKey;
        private Button redreamKey;
        private TMP_Text redreamLabel;
        private TMP_Text saveText;
        private Button emptyKey;
        private TMP_Text emptyLabel;
        private Button optionsKey;
        private TMP_Text optionsNote;
        private TMP_Text confirmTitle;
        private TMP_Text confirmText;
        private TMP_Text confirmHoldLabel;
        private SaveSlotMenu slotMenu;
        private bool confirmSlot;
        private RectTransform stage;
        private TMP_Text gearText;
        private TMP_Text powersText;
        private TMP_Text motionLabel;
        private RectTransform title;
        private RawImage knight;
        private TMP_Text exitLabel;
        private TMP_Text helpText;
        private TMP_Text quitMessage;
        private string quitMessageNormal;
        private AudioSource voice;
        private bool built;
        private bool broken;
        private bool dialogWasOpen;
        private bool warned;

        /// <summary>Whether the Clover screen is what the pause menu shows (off: the original menu).</summary>
        public bool ShowClover => showClover;

        private void OnEnable()
        {
            if (!showClover || !Build())
            {
                ShowOriginals();
                return;
            }

            HideOriginals();
            Place();
            exitLabel.text = Checkpoints.AtBoss ? "Leave Run" : "Rest & Exit";
            knight.texture = front;
            if (miniature != null && miniature.Ready) miniature.Dress();
            Show(Page.Home);
            dialogWasOpen = DialogOpen();
            page.gameObject.SetActive(!dialogWasOpen);
            SyncExtras();
        }

        private void OnDisable()
        {
            RestoreQuitMessage();
            if (page != null) page.gameObject.SetActive(false);
            // The menu closing switches the panel off: the original parts stay hidden for next time. Only switching this
            // off (or Show Clover off) brings them back.
            if (!enabled || !showClover)
            {
                ShowOriginals();
                Unveil();
            }
        }

        private void OnDestroy()
        {
            ShowOriginals();
            Unveil();
        }

        private void LateUpdate()
        {
            if (!built || !showClover) return;

            // The original Quit or Reset Progress box opened (from here, or any other way): the shield steps aside.
            // Closed again (Back, Cancel): the home page comes back.
            bool dialog = DialogOpen();
            if (dialog != dialogWasOpen)
            {
                dialogWasOpen = dialog;
                if (!dialog)
                {
                    RestoreQuitMessage();
                    Show(Page.Home);
                }
                page.gameObject.SetActive(!dialog);
            }
            SyncExtras();
            // (What keeps the slot from being switched can pass while it's paused, e.g. a fade.)
            if (home.gameObject.activeInHierarchy && Time.unscaledTime >= nextSlotLook) DescribeSlot();

            // The figure is placed for where the eyes are, every frame: leaning while paused, he stays on his plinth.
            if (page.gameObject.activeSelf && stage.gameObject.activeSelf && miniature != null && miniature.Ready)
            {
                var eyes = Eyes();
                if (eyes != null) miniature.ViewFrom(stage.InverseTransformPoint(eyes.position));
            }
        }

        private Transform Eyes() => head != null ? head : Camera.main != null ? Camera.main.transform : null;

        // ------------------------------------------------------------------------------------------------ what the keys do

        private void Show(Page which)
        {
            if (which == Page.Settings) Refresh();
            if (which == Page.Help && helpText != null) helpText.text = tip != null && tip.text.Length > 0 ? tip.text : "Press the menu button any time to pause.";
            if (which == Page.MyKnight) Describe();
            if (which == Page.Leave) DescribeLeave();
            if (which == Page.Saves) DescribeSaves();
            if (which == Page.Home) DescribeSlot();
            home.gameObject.SetActive(which == Page.Home);
            change.gameObject.SetActive(which == Page.Switch);
            if (leave != null) leave.gameObject.SetActive(which == Page.Leave);
            saves.gameObject.SetActive(which == Page.Saves);
            confirm.gameObject.SetActive(which == Page.Confirm);
            settings.gameObject.SetActive(which == Page.Settings);
            help.gameObject.SetActive(which == Page.Help);
            myKnight.gameObject.SetActive(which == Page.MyKnight);
            // The Knight stands on his plinth on the home page and his own page.
            stage.gameObject.SetActive(which == Page.Home || which == Page.MyKnight);
        }

        // Presses an original control, only while it can be pressed (an option that isn't set up stays as it is).
        private static void Forward(Button button)
        {
            if (button != null && button.enabled && button.interactable) button.onClick.Invoke();
        }

        private void Option(int index, bool click)
        {
            if (click) Press();
            Forward(actions[index]);
            Refresh();
        }

        private void OpenExit()
        {
            Press();
            // The Rest & Exit page here: its keys press the original box's own buttons.
            if (leave != null)
            {
                Show(Page.Leave);
                return;
            }
            // Not set up for it: the original box asks how to leave; at the boss it has no Get a Rest, and says why.
            if (Checkpoints.AtBoss && quitMessage != null)
            {
                quitMessageNormal ??= quitMessage.text;
                quitMessage.text = BossQuitMessage;
            }
            Forward(quit);
        }

        private void RestoreQuitMessage()
        {
            if (quitMessage != null && quitMessageNormal != null) quitMessage.text = quitMessageNormal;
        }

        // The pictures (only when the model isn't there): front and back.
        private void Flip()
        {
            Press();
            knight.texture = knight.texture == front ? back : front;
        }

        private void ToggleMotion()
        {
            Press();
            CloverKey.ReducedMotion = !CloverKey.ReducedMotion;
            motionLabel.text = MotionWords();
        }

        private static string MotionWords() => CloverKey.ReducedMotion ? "Motion: Less" : "Motion: Full";

        // The My Knight page: what he wears and holds, and what his points do. Read only.
        private void Describe()
        {
            var gear = new System.Text.StringBuilder();
            string[] pieces = { "Helmet", "Chest", "Bracers", "Boots" };
            int found = 0;
            foreach (var piece in pieces)
                if (KnightArmor.Has(piece)) found++;
            gear.Append("<b>Armor</b>  ");
            if (found == 0) gear.Append("none found this run");
            else
            {
                bool first = true;
                foreach (var piece in pieces)
                {
                    if (!KnightArmor.Has(piece)) continue;
                    gear.Append(first ? "" : ", ").Append(piece);
                    first = false;
                }
            }
            if (KnightArmor.MaxArmor > 0f) gear.Append("  (").Append(Mathf.CeilToInt(KnightArmor.Armor)).Append("/").Append(Mathf.CeilToInt(KnightArmor.MaxArmor)).Append(")");
            gear.Append("\n<b>Gloves</b>  ").Append(Gloves.Worn != null ? Gloves.Worn.title : "none");
            CloverKnight.Holding(out bool sword, out bool shield);
            gear.Append("\n<b>Holding</b>  ").Append(sword && shield ? "sword and shield" : sword ? "a sword" : shield ? "a shield" : "nothing special");
            gearText.text = gear.ToString();

            var level = PlayerLevel.Instance;
            if (level == null)
            {
                powersText.text = "Start a run to see your powers.";
                return;
            }
            var powers = new System.Text.StringBuilder();
            powers.Append("<b>Level ").Append(level.Level).Append("</b>");
            foreach (var stat in PlayerLevel.NormalStats)
            {
                int points = level.Points(stat);
                if (points <= 0) continue;
                powers.Append("\n").Append(PlayerLevel.Name(stat)).Append(" ").Append(points).Append(": <color=#FFD34D>")
                      .Append(level.Describe(stat)).Append("</color>");
            }
            if (powers.Length < 24) powers.Append("\nNo points spent yet.");
            powersText.text = powers.ToString();
        }

        // -------------------------------------------------------------------------------------------------- Switch Slot

        // "Slot 2 - Level 8" and the checkpoint it's saved at; while it can't be switched, why.
        private void DescribeSlot()
        {
            nextSlotLook = Time.unscaledTime + 0.5f;
            string why = PauseMenu.WhyNoSwitch();
            int slot = SaveManager.CurrentSlot;
            string words;
            if (!SaveManager.IsValidSlot(slot)) words = why;
            else
            {
                words = "Slot " + slot;
                if (PlayerLevel.Instance != null) words += " - Level " + PlayerLevel.Instance.Level;
                string room = Room(Checkpoints.Current);
                words += why == null ? "\n<size=82%>" + room + "</size>" : " - " + room + "\n<size=82%><color=#FFD34D>" + why + "</color></size>";
            }
            if (slotText.text != words) slotText.text = words;
            if (switchKey.interactable != (why == null)) switchKey.interactable = why == null;
            switchLook.alpha = why == null ? 1f : 0.5f;
        }

        private void AskSwitch()
        {
            Press();
            if (PauseMenu.WhyNoSwitch() != null)
            {
                DescribeSlot();
                return;
            }
            ShowSwitch(false);
        }

        // Failed: it couldn't be saved just now, and nothing changed.
        private void ShowSwitch(bool failed)
        {
            int slot = SaveManager.CurrentSlot;
            string to = Checkpoints.GoesOnFrom(Checkpoints.Current);
            switchTitle.text = failed ? "Couldn't save Slot " + slot + "." : "Save Slot " + slot + " and choose another game?";
            switchText.text = failed ? "You're still here."
                : "You'll return to the " + (to == "" ? "start" : Room(to)) + " when you load this slot.\nProgress since that checkpoint may be lost.";
            stayLabel.text = failed ? "Back" : "Stay Here";
            goLabel.text = failed ? "Retry" : "Save & Choose";
            Show(Page.Switch);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(stayKey);
        }

        private void SwitchNow()
        {
            Press();
            // (Looked at again: something may have changed since the question.)
            if (PauseMenu.WhyNoSwitch() != null)
            {
                Show(Page.Home);
                return;
            }
            if (menu == null) menu = FindFirstObjectByType<PauseMenu>(FindObjectsInactive.Include);
            if (menu != null && menu.SwitchSlot()) return;
            ShowSwitch(true);
        }

        // ---------------------------------------------------------------------------------------- Rest & Exit, Save Slot

        // What each way out does, from what the Pause Menu does (Get a Rest: Checkpoints.Rest + save + close; Re-Dream:
        // Checkpoints.StartNewRun, which drops what a run carries) and what this run holds now.
        private void DescribeLeave()
        {
            bool boss = Checkpoints.AtBoss;
            bool canRest = !boss;
            bool canDream = redream.gameObject.activeSelf;
            restKey.gameObject.SetActive(canRest);
            redreamKey.gameObject.SetActive(canDream);
            redreamLabel.text = boss ? "Leave Run" : Words(redream);
            ((RectTransform)restKey.transform).anchoredPosition = new Vector2(canDream ? 135f : 0f, -95f);
            ((RectTransform)redreamKey.transform).anchoredPosition = new Vector2(canRest ? -135f : 0f, -95f);

            var words = new StringBuilder();
            string room = Room(Checkpoints.Current);
            if (canRest)
            {
                words.Append("<b>").Append(Words(rest)).Append("</b>: the game closes");
                if (Game.Bonus.Practice.HoldsSaves)
                    words.Append(". Practising: nothing is saved now; the slot goes on from where it was last saved.");
                else
                {
                    words.Append(", saved. Next time, ").Append(SaveManager.IsValidSlot(SaveManager.CurrentSlot) ? "save slot " + SaveManager.CurrentSlot : "this save")
                         .Append(" goes on from ").Append(room);
                    if (PlayerBoosts.TryGetHealth(out float health)) words.Append(" with the health you have now (").Append(Mathf.CeilToInt(health)).Append(")");
                    words.Append(".");
                }
                words.Append("\n\n");
            }
            else words.Append("No resting in the boss fight.\n\n");
            if (canDream)
            {
                words.Append("<b>").Append(redreamLabel.text).Append("</b>: a new run from the very beginning, now. ")
                     .Append("Kept: your level, candies and items. ").Append(Forfeits(room));
            }
            leaveText.text = words.ToString();
        }

        // What a new run drops that this one has.
        private static string Forfeits(string room)
        {
            var lost = new List<string>();
            if (!string.IsNullOrEmpty(Checkpoints.Current)) lost.Add("your place (" + room + ")");
            var armor = new List<string>();
            foreach (var piece in new[] { "Helmet", "Chest", "Bracers", "Boots" })
                if (KnightArmor.Has(piece)) armor.Add(piece);
            if (armor.Count > 0) lost.Add("armor (" + string.Join(", ", armor) + ")");
            if (Gloves.Worn != null) lost.Add("gloves (" + Gloves.Worn.title + ")");
            int seeds = RunSeedPieces.Kept;
            if (seeds > 0) lost.Add(seeds + (seeds == 1 ? " seed piece" : " seed pieces"));
            foreach (Stat stat in System.Enum.GetValues(typeof(Stat)))
                if (PlayerLevel.CandyPoints(stat) > 0f)
                {
                    lost.Add("candy points");
                    break;
                }
            return lost.Count == 0 ? "Nothing this run found is lost yet." : "Lost: " + string.Join(", ", lost) + ".";
        }

        private string Room(string checkpoint)
        {
            if (slotMenu == null) slotMenu = FindFirstObjectByType<SaveSlotMenu>(FindObjectsInactive.Include);
            if (slotMenu != null) return slotMenu.RoomOf(checkpoint);
            return string.IsNullOrEmpty(checkpoint) ? "the start" : checkpoint.Replace("CP ", "");
        }

        private void DescribeSaves()
        {
            int slot = SaveManager.CurrentSlot;
            bool playing = SaveManager.IsValidSlot(slot);
            if (!playing) saveText.text = "No save slot is being played yet.";
            else
            {
                var info = SaveManager.SlotSummary(slot);
                saveText.text = "<b>Save slot " + slot + "</b>, this run's\n" +
                                (info.HasSave ? "Level " + info.Level + " - " + Room(info.Checkpoint) + " - saved " + info.SavedAt.ToString("d MMM, HH:mm")
                                    : info.Damaged ? "Its file can't be read." : "Nothing saved in it yet.");
            }
            emptyLabel.text = playing ? "Empty Slot " + slot : "Empty Slot";
            emptyKey.interactable = playing;
            optionsKey.interactable = !Checkpoints.AtBoss;
            optionsNote.text = Checkpoints.AtBoss ? "Not in the boss fight." : "For every slot on this PC.\nThe saves stay.";
        }

        private void AskConfirm(bool slotOnly)
        {
            Press();
            confirmSlot = slotOnly;
            int slot = SaveManager.CurrentSlot;
            if (slotOnly)
            {
                var others = new List<string>();
                for (int i = 1; i <= SaveManager.SlotCount; i++)
                    if (i != slot) others.Add(i.ToString());
                // A Steam player's slots (a Steam ID folder) are in Steam Cloud too: deleted while the game runs, so is that copy.
                bool cloud = ulong.TryParse(SaveManager.Profile, out _);
                confirmTitle.text = "Empty Slot " + slot + "?";
                confirmText.text = "Deletes everything saved in slot " + slot + ": level and points, candies and items, the shop, " +
                                   "unlocks, best scores and the checkpoint" + (cloud ? ", and its Steam Cloud copy" : "") + ".\n" +
                                   "Slots " + string.Join(" and ", others) + " and your options stay as they are.\n\n" +
                                   "The game starts again at the save-slot menu. This can't be undone.";
                confirmHoldLabel.text = "Hold to Empty";
            }
            else
            {
                confirmTitle.text = "Reset Options?";
                confirmText.text = "For every save slot on this PC: the options (arm swing, height, comfort vignette, damage " +
                                   "numbers, health, High Eye, FPS, volume, turning, Motion) go back to how they start, and " +
                                   "every tutorial, notice, tip board and the health warning show again. The saves stay.\n\n" +
                                   "The game starts again from " + Room(Checkpoints.Current) + " with the health you have now.";
                confirmHoldLabel.text = "Hold to Reset";
            }
            Show(Page.Confirm);
        }

        private void Confirmed()
        {
            if (confirmSlot) EmptySlot();
            else ResetOptions();
        }

        // As the original Reset Progress, but only the slot: this PC's options and tips (PlayerPrefs, shared by every
        // slot) are left alone.
        private void EmptySlot()
        {
            if (!SaveManager.IsValidSlot(SaveManager.CurrentSlot)) return;
            Press();
            if (SaveManager.Instance != null) SaveManager.Instance.ResetProgress();
            else
            {
                SaveManager.DeleteSaveFiles();
                SaveManager.ForgetSlot();
                Unlocks.Reset();
            }
            StartAgain();
        }

        // The other half of the original Reset Progress (Pause Menu's like-a-new-install step), without touching a save:
        // saved first as Get a Rest does, so the game goes on from the same checkpoint and health.
        private void ResetOptions()
        {
            if (Checkpoints.AtBoss) return;
            var likeNew = typeof(PauseMenu).GetMethod("LikeANewInstall", BindingFlags.NonPublic | BindingFlags.Static);
            if (likeNew == null)
            {
                Debug.LogWarning("[Clover] Reset Options: the Pause Menu has no LikeANewInstall step any more; nothing was reset.", this);
                return;
            }
            Press();
            if (PlayerBoosts.TryGetHealth(out float health)) Checkpoints.Rest(health);
            if (SaveManager.Instance != null) SaveManager.Instance.SaveNow();
            likeNew.Invoke(null, null);
            CloverKey.ForgetChoice();
            StartAgain();
        }

        private void StartAgain()
        {
            if (menu != null) menu.Resume();
            else Forward(resume);
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void Refresh()
        {
            for (int i = 0; i < values.Length; i++)
                if (values[i] != null && labels[i] != null) values[i].text = labels[i].text;
            for (int i = 0; i < mirrors.Length; i++)
                if (mirrors[i] != null) mirrors[i].interactable = actions[i] != null && actions[i].enabled && actions[i].interactable;
        }

        private bool DialogOpen() => quitPanel.activeSelf || resetPanel.activeSelf;

        private void Press()
        {
            if (pressSound == null) return;
            if (voice == null)
            {
                voice = gameObject.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                voice.spatialBlend = 0f;
                // Heard while the game's sound is paused; it still follows the game's volume (AudioListener.volume).
                voice.ignoreListenerPause = true;
            }
            voice.PlayOneShot(pressSound, pressVolume);
        }

        // Opens where the original menu would, turned with the head's yaw, but at this screen's own distance.
        private void Place()
        {
            var eyes = head != null ? head : Camera.main != null ? Camera.main.transform : null;
            if (eyes == null) return;

            var forward = Vector3.ProjectOnPlane(eyes.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.0001f) forward = Vector3.ProjectOnPlane(eyes.up, Vector3.up);
            if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;
            var yaw = Quaternion.LookRotation(forward.normalized, Vector3.up);
            float scale = near && offset.z > 0.01f ? nearDistance / offset.z : 1f;
            var at = eyes.position + yaw * (offset * scale);
            transform.SetPositionAndRotation(at, Quaternion.LookRotation(at - eyes.position, Vector3.up));
            page.localScale = Vector3.one * scale;
            if (miniature != null && miniature.Ready && stage != null) miniature.ViewFrom(stage.InverseTransformPoint(eyes.position));
        }

        // ------------------------------------------------------------------------------------------- the original menu

        private void HideOriginals()
        {
            if (hidden.Count > 0) return;
            foreach (var part in original)
            {
                if (part == null || !part.gameObject.activeSelf) continue;
                hidden.Add(part.gameObject);
                part.gameObject.SetActive(false);
            }
        }

        private void ShowOriginals()
        {
            foreach (var part in hidden)
                if (part != null) part.SetActive(true);
            hidden.Clear();
        }

        private bool IsOurs(Transform child)
        {
            if (child == page || child == quitPanel.transform || child == resetPanel.transform) return true;
            if (miniature != null && child == miniature.transform) return true;
            foreach (var part in original)
                if (child == part) return true;
            return false;
        }

        // Finds buttons others added to the panel (PauseMenu.ExtraButton), hides each one (alive, only see-through and
        // not hit), and shows a key for it while its owner has it switched on. Nothing is made unless something changed.
        private void SyncExtras()
        {
            bool changed = false;
            for (int i = 0; i < transform.childCount; i++)
            {
                var child = transform.GetChild(i);
                if (IsOurs(child) || !child.TryGetComponent<Button>(out var button) || Known(button)) continue;
                extras.Add(new Extra { source = button });
                changed = true;
            }

            for (int i = extras.Count - 1; i >= 0; i--)
            {
                var extra = extras[i];
                if (extra.source == null)
                {
                    if (extra.key != null) Destroy(extra.key.gameObject);
                    extras.RemoveAt(i);
                    changed = true;
                    continue;
                }
                if (extra.key == null)
                {
                    MakeExtraKey(extra);
                    changed = true;
                }
                Veil(extra);
                bool on = extra.source.gameObject.activeSelf;
                if (extra.key.gameObject.activeSelf != on)
                {
                    extra.key.gameObject.SetActive(on);
                    changed = true;
                }
                if (on)
                {
                    var words = Words(extra.source);
                    if (extra.label.text != words) extra.label.text = words;
                }
            }
            if (changed) LayOutColumn();
        }

        private bool Known(Button button)
        {
            foreach (var extra in extras)
                if (extra.source == button) return true;
            return false;
        }

        private static string Words(Button button)
        {
            var label = button.GetComponentInChildren<TMP_Text>(true);
            return label != null && label.text.Length > 0 ? label.text : button.name;
        }

        private void MakeExtraKey(Extra extra)
        {
            // Red stays for danger: an owner's red button (Leave the Fight) keeps a red key, the rest are green.
            var c = extra.source.targetGraphic != null ? extra.source.targetGraphic.color : Emerald;
            var style = c.r > c.g + 0.25f && c.r > c.b + 0.25f ? Style.Danger : Style.Secondary;
            var source = extra.source;
            var key = Key(home, "Extra " + source.name, Words(source), ColumnX, -190f, 280f, 50f, style, () =>
            {
                Press();
                Forward(source);
            });
            extra.key = (RectTransform)key.transform;
            extra.label = key.GetComponentInChildren<TMP_Text>(true);
        }

        private static void Veil(Extra extra)
        {
            if (extra.veil == null)
            {
                extra.madeVeil = !extra.source.TryGetComponent(out extra.veil);
                if (extra.madeVeil) extra.veil = extra.source.gameObject.AddComponent<CanvasGroup>();
            }
            if (extra.veil.alpha != 0f) extra.veil.alpha = 0f;
            if (extra.veil.blocksRaycasts) extra.veil.blocksRaycasts = false;
        }

        private void Unveil()
        {
            foreach (var extra in extras)
            {
                if (extra.veil == null) continue;
                if (extra.madeVeil) Destroy(extra.veil);
                else
                {
                    extra.veil.alpha = 1f;
                    extra.veil.blocksRaycasts = true;
                }
                extra.veil = null;
            }
        }

        // Down the right side: Resume (the biggest), the slot being played with Switch Slot right under it, Settings, and a
        // little apart Rest & Exit and any keys for added buttons. With more keys they get closer and smaller, and each one
        // is kept inside the shield as it narrows. An added button means a game outside the campaign (Dreamland, Free Play,
        // the Face Workshop), where the slot can't be switched: that key makes room.
        private void LayOutColumn()
        {
            int added = 0;
            foreach (var extra in extras)
                if (extra.key != null && extra.key.gameObject.activeSelf) added++;
            switchKey.gameObject.SetActive(added == 0);

            int others = added;
            for (int i = 1; i < column.Count; i++)
                if (column[i].gameObject.activeSelf) others++;
            bool crowded = others > 3;
            const float top = 98f;
            float bottom = crowded ? -188f : -174f;
            const float words = 42f;
            // Rest & Exit starts this many gaps under Settings.
            const float apart = 1.7f;
            float first = crowded ? 46f : 57f;
            float other = crowded ? 36f : 42f;
            float gap = Mathf.Clamp((top - bottom - first - words - others * other) / (others + apart), 3f, 14f);

            float y = top;
            void Put(RectTransform key, float wanted, float h)
            {
                // (Its bottom corners are cut off, so it can come a little closer than its lower edge would.)
                float right = RightEdge(y - h * 0.75f) - RimInset;
                float w = Mathf.Min(wanted, 2f * (right - ColumnX));
                key.anchoredPosition = new Vector2(ColumnX, y - h / 2f);
                key.sizeDelta = new Vector2(w, h);
                y -= h + gap;
            }

            for (int i = 0; i < column.Count; i++)
            {
                if (!column[i].gameObject.activeSelf) continue;
                if (i == column.Count - 1) y -= gap * (apart - 1f);
                Put(column[i], i == 0 ? 302f : 280f, i == 0 ? first : other);
                if (i == 0) Put(slotText.rectTransform, 300f, words);
            }
            foreach (var extra in extras)
                if (extra.key != null && extra.key.gameObject.activeSelf) Put(extra.key, 280f, other);
        }

        // The shield's right edge (page units) at a height (page units), from its outline.
        private static float RightEdge(float y)
        {
            float ny = y / Height + 0.5f;
            float best = 0.5f;
            var outline = CloverPlate.ShieldOutline;
            for (int i = 0; i < outline.Length; i++)
            {
                var a = outline[i];
                var b = outline[(i + 1) % outline.Length];
                if (Mathf.Approximately(a.y, b.y) || (a.y - ny) * (b.y - ny) > 0f) continue;
                best = Mathf.Max(best, Mathf.Lerp(a.x, b.x, (ny - a.y) / (b.y - a.y)));
            }
            return (best - 0.5f) * Width;
        }

        // ------------------------------------------------------------------------------------------------------- building

        private bool Build()
        {
            if (built) return true;
            if (broken || !Valid()) return false;

            try
            {
                MakeShield();
                built = true;
                return true;
            }
            catch (System.Exception problem)
            {
                broken = true;
                if (page != null) Destroy(page.gameObject);
                page = null;
                Debug.LogException(problem, this);
                return false;
            }
        }

        private bool Valid()
        {
            bool ok = front != null && back != null && font != null && resume != null && quit != null && quitPanel != null
                      && resetPanel != null && original != null && original.Length > 0 && actions != null
                      && actions.Length == mirrors.Length && labels != null && labels.Length == values.Length
                      && quitPanel.transform.parent == transform && resetPanel.transform.parent == transform;
            if (ok)
            {
                foreach (var part in original)
                    if (part == null || part.parent != transform) ok = false;
                foreach (var action in actions)
                    if (action == null) ok = false;
                foreach (var label in labels)
                    if (label == null) ok = false;
            }
            if (!ok && !warned)
            {
                warned = true;
                Debug.LogWarning("[Clover] Not set up (run Tools > 429 Game > Clover Knight > Install on selected Pause Menu): " +
                                 "the original pause menu shows instead.", this);
            }
            return ok;
        }

        private void MakeShield()
        {
            page = Box(transform, "Clover UI", 0f, 0f, Width, Height);
            page.gameObject.SetActive(false);
            page.SetAsFirstSibling();

            // The shield: a soft shadow, the gold rim (it also stops pointer rays going through to the world behind), a
            // darker inner band, then the green enamel.
            Plate(page, "Shadow", CloverPlate.Shape.Shield, new Color(0f, 0.04f, 0.02f, 0.45f), 0f, 0f, -9f, Width + 14f, Height + 10f);
            Plate(page, "Rim", CloverPlate.Shape.Shield, Gold, 0.42f, 0f, 0f, Width, Height).raycastTarget = true;
            // A bevel on the rim: a light edge up top and a dark one below, from two offset copies inside it.
            Plate(page, "Rim Light", CloverPlate.Shape.Shield, Hex(0xFFE9A0), 0.1f, 0f, 2.5f, Width - 12f, Height - 12f);
            Plate(page, "Rim Dark", CloverPlate.Shape.Shield, Hex(0xC8941F), 0.3f, 0f, -2.5f, Width - 12f, Height - 12f);
            Plate(page, "Rim Face", CloverPlate.Shape.Shield, Gold, 0.35f, 0f, 0f, Width - 18f, Height - 18f);
            Plate(page, "Rim Inner", CloverPlate.Shape.Shield, GoldDark, 0.25f, 0f, -1f, Width - 30f, Height - 30f);
            Plate(page, "Enamel", CloverPlate.Shape.Shield, Hex(0x0B4A33), 0.4f, 0f, -2f, Width - 42f, Height - 42f);

            home = Box(page, "Home", 0f, 0f, Width, Height);
            settings = Box(page, "Settings", 0f, 0f, Width, Height);
            help = Box(page, "Help", 0f, 0f, Width, Height);
            myKnight = Box(page, "My Knight", 0f, 0f, Width, Height);
            if (redream != null && rest != null) leave = Box(page, "Rest & Exit", 0f, 0f, Width, Height);
            saves = Box(page, "Save Slot", 0f, 0f, Width, Height);
            confirm = Box(page, "Confirm", 0f, 0f, Width, Height);
            change = Box(page, "Switch Slot", 0f, 0f, Width, Height);
            stage = Box(page, "Stage", 0f, 0f, Width, Height);
            stage.SetSiblingIndex(home.GetSiblingIndex());
            MakeStage();
            MakeHome();
            MakeSettings();
            MakeHelp();
            MakeMyKnight();
            if (leave != null) MakeLeave();
            MakeSaves();
            MakeConfirm();
            MakeSwitch();
            MakeEmblem();
            LayOutColumn();
        }

        private void MakeStage()
        {
            // The recess on the left, the Knight on a gold plinth inside it.
            var recess = new[]
            {
                new Vector2(0.05f, 0.67f), new Vector2(0.07f, 0.80f), new Vector2(0.35f, 0.85f), new Vector2(0.47f, 0.75f),
                new Vector2(0.48f, 0.22f), new Vector2(0.40f, 0.12f), new Vector2(0.19f, 0.13f), new Vector2(0.06f, 0.29f),
            };
            Plate(stage, "Recess Edge", CloverPlate.Shape.Custom, RecessEdge, 0f, 0f, 0f, Width, Height).Points = Grow(recess, 0.012f);
            Plate(stage, "Recess", CloverPlate.Shape.Custom, Recess, 0.15f, 0f, 0f, Width, Height).Points = recess;

            Plate(stage, "Plinth Base", CloverPlate.Shape.Disc, Hex(0x4A2F1A), 0.3f, -160f, -138f, 252f, 60f);
            Plate(stage, "Plinth Rim", CloverPlate.Shape.Disc, Hex(0xE3B341), 0.35f, -160f, -130f, 236f, 50f);
            Plate(stage, "Plinth Top", CloverPlate.Shape.Disc, Hex(0x1B6B35), 0.2f, -160f, -127f, 204f, 34f);

            knight = Box(stage, "Knight", -160f, 18f, 279f, 279f).gameObject.AddComponent<RawImage>();
            knight.texture = front;
            knight.raycastTarget = true;

            // The model, standing on the plinth top. Its hit area is the figure's outline, not the whole square.
            if (miniature != null)
            {
                var stand = (RectTransform)miniature.transform;
                stand.SetParent(stage, false);
                stand.anchorMin = stand.anchorMax = new Vector2(0.5f, 0.5f);
                stand.pivot = new Vector2(0.5f, 0f);
                stand.sizeDelta = new Vector2(190f, 290f);
                stand.anchoredPosition = new Vector2(-160f, -130f);
                stand.localRotation = Quaternion.identity;
                stand.localScale = Vector3.one;
                if (!stand.TryGetComponent<CloverPlate>(out var area)) area = stand.gameObject.AddComponent<CloverPlate>();
                area.Kind = CloverPlate.Shape.Custom;
                area.Points = new[]
                {
                    new Vector2(0.1f, 0.02f), new Vector2(0.9f, 0.02f), new Vector2(1f, 0.45f), new Vector2(0.92f, 0.85f),
                    new Vector2(0.5f, 1f), new Vector2(0.08f, 0.85f), new Vector2(0f, 0.45f),
                };
                area.color = new Color(0f, 0f, 0f, 0f);
                area.raycastTarget = true;
                miniature.gameObject.SetActive(true);
                if (miniature.Build()) knight.gameObject.SetActive(false);
                else miniature.gameObject.SetActive(false);
            }
            if (knight.gameObject.activeSelf)
            {
                var turn = knight.gameObject.AddComponent<Button>();
                Tints(turn, knight);
                turn.onClick.AddListener(Flip);
            }
        }

        private void MakeHome()
        {
            // His gold nameplate under the plinth: opens his page.
            var plate = Key(home, "My Knight", "You", -150f, -172f, 196f, 42f, Style.Primary, () =>
            {
                Press();
                Show(Page.MyKnight);
            });
            Shift(plate.GetComponentInChildren<TMP_Text>(true).rectTransform, -10f);
            Chevron(plate.transform, 74f, DeepGreen, false);

            // Paused, with a dark drop shadow (a second text: no extra material).
            title = Box(home, "Title", ColumnX, 134f, 340f, 74f);
            Text(title, "Shadow", "Paused", 3f, -4f, 340f, 74f, 66f, new Color(0.01f, 0.08f, 0.05f, 0.85f));
            // (The original title's hidden 7 s Reset Progress hold is not here: Settings > Save Slot does it in the open.)
            Text(title, "Words", "Paused", 0f, 0f, 340f, 74f, 66f, Ivory);

            // (Placed and sized by Lay Out Column.)
            var resumeKey = Key(home, "Resume", "Resume", ColumnX, 70f, 302f, 58f, Style.Primary, () => Forward(resume));
            Play(resumeKey.transform, DeepGreen);
            slotText = Text(home, "Slot", "", ColumnX, 5f, 300f, 44f, 22f, Ivory, true, 14f);
            slotText.font = Body;
            switchKey = Key(home, "Switch Slot", "Switch Slot", ColumnX, -50f, 280f, 43f, Style.Secondary, AskSwitch);
            Book(switchKey.transform, Ivory);
            switchLook = switchKey.transform.Find("Look").gameObject.AddComponent<CanvasGroup>();
            switchLook.blocksRaycasts = false;
            var settingsKey = Key(home, "Settings", "Settings", ColumnX, -110f, 280f, 43f, Style.Secondary, () =>
            {
                Press();
                Show(Page.Settings);
            });
            Gear(settingsKey.transform, Ivory);
            var exitKey = Key(home, "Rest & Exit", "Rest & Exit", ColumnX, -165f, 280f, 43f, Style.Secondary, OpenExit);
            Moon(exitKey.transform, Ivory);
            exitLabel = exitKey.GetComponentInChildren<TMP_Text>(true);
            column.Add((RectTransform)resumeKey.transform);
            column.Add((RectTransform)switchKey.transform);
            column.Add((RectTransform)settingsKey.transform);
            column.Add((RectTransform)exitKey.transform);

            var quitWords = quitPanel.transform.Find("Message");
            if (quitWords != null) quitMessage = quitWords.GetComponent<TMP_Text>();
        }

        private void MakeSettings()
        {
            Text(settings, "Title", "Settings", -195f, 152f, 280f, 60f, 50f, Ivory);
            var slotKey = Key(settings, "Save Slot", "Save Slot", 190f, 146f, 210f, 48f, Style.Secondary, () =>
            {
                Press();
                Show(Page.Saves);
            });
            Shift(slotKey.GetComponentInChildren<TMP_Text>(true).rectTransform, -10f);
            Chevron(slotKey.transform, 82f, Ivory, false);
            int at = 0;
            for (int row = 0; row < 8; row++)
            {
                float x = row < 4 ? -170f : 170f;
                float y = 90f - (row % 4) * 62f;
                if (row == 1 || row == 7)
                {
                    // Height and Volume: - and + either side of the value.
                    int down = at++;
                    int up = at++;
                    bool volume = row == 7;
                    mirrors[down] = Key(settings, "-", "-", x - 131f, y, 56f, 52f, Style.Secondary, () => Option(down, !volume));
                    values[row] = Text(settings, "Value", "", x, y, 196f, 52f, 24f, Ivory);
                    values[row].font = Body;
                    mirrors[up] = Key(settings, "+", "+", x + 131f, y, 56f, 52f, Style.Secondary, () => Option(up, !volume));
                }
                else
                {
                    int index = at++;
                    mirrors[index] = Key(settings, "Option " + row, "", x, y, 318f, 52f, Style.Secondary, () => Option(index, true));
                    values[row] = mirrors[index].GetComponentInChildren<TMP_Text>(true);
                }
            }
            Key(settings, "Back", "Back", -190f, -165f, 160f, 52f, Style.Primary, () =>
            {
                Press();
                Show(Page.Home);
            });
            // Less motion: keys and the Knight don't move (colours still change).
            motionLabel = Key(settings, "Motion", MotionWords(), 0f, -165f, 160f, 52f, Style.Secondary, ToggleMotion).GetComponentInChildren<TMP_Text>(true);
            motionLabel.font = Body;
            motionLabel.fontSizeMax = motionLabel.fontSize = 22f;
            Key(settings, "Help", "Help", 190f, -165f, 160f, 52f, Style.Secondary, () =>
            {
                Press();
                Show(Page.Help);
            });
        }

        private void MakeHelp()
        {
            Text(help, "Title", "Help", -195f, 152f, 280f, 60f, 50f, Ivory);
            helpText = Text(help, "Tip", "", 0f, 10f, 600f, 210f, 34f, Ivory, true, 22f);
            helpText.font = Body;
            Key(help, "Back", "Back", 0f, -165f, 200f, 52f, Style.Primary, () =>
            {
                Press();
                Show(Page.Settings);
            });
        }

        // His page: the model stays on the plinth (drag it round, tap his helmet or sword arm); on the right what he
        // wears and holds, and what his points do. Nothing here changes anything.
        private void MakeMyKnight()
        {
            Text(myKnight, "Title", "You", ColumnX, 132f, 330f, 70f, 56f, Ivory);
            Plate(myKnight, "Card", CloverPlate.Shape.Key, Hex(0x093F2B), 0.15f, ColumnX - 4f, -12f, 330f, 214f);
            gearText = Text(myKnight, "Gear", "", ColumnX - 4f, 52f, 300f, 80f, 21f, Ivory, true, 15f);
            gearText.font = Body;
            gearText.alignment = TextAlignmentOptions.TopLeft;
            gearText.lineSpacing = 6f;
            powersText = Text(myKnight, "Powers", "", ColumnX - 4f, -60f, 300f, 130f, 19f, Ivory, true, 13f);
            powersText.font = Body;
            powersText.alignment = TextAlignmentOptions.TopLeft;
            powersText.lineSpacing = 4f;
            Text(myKnight, "Hint", "Drag to turn. Tap the head or sword arm.", -160f, -200f, 300f, 26f, 15f, new Color(1f, 0.95f, 0.83f, 0.7f)).font = Body;
            Key(myKnight, "Back", "Back", ColumnX, -165f, 200f, 52f, Style.Primary, () =>
            {
                Press();
                Show(Page.Home);
            });
        }

        // The original Quit box, in the shield: what each way out does, and the keys that press its own buttons.
        private void MakeLeave()
        {
            // Titles on these pages sit in the middle, under the clover (a long title would run under it at the side).
            Text(leave, "Title", "Rest & Exit", 0f, 110f, 520f, 46f, 42f, Ivory, false, 26f);
            leaveText = Text(leave, "Words", "", 0f, 10f, 620f, 148f, 21f, Ivory, true, 14f);
            leaveText.font = Body;
            leaveText.alignment = TextAlignmentOptions.TopLeft;
            leaveText.lineSpacing = 4f;
            redreamKey = Key(leave, "Re-Dream", Words(redream), -135f, -95f, 240f, 56f, Style.Secondary, () =>
            {
                Press();
                Forward(redream);
            });
            redreamLabel = redreamKey.GetComponentInChildren<TMP_Text>(true);
            restKey = Key(leave, "Get a Rest", Words(rest), 135f, -95f, 240f, 56f, Style.Primary, () =>
            {
                Press();
                Forward(rest);
            });
            Moon(restKey.transform, DeepGreen);
            Key(leave, "Back", "Back", 0f, -170f, 170f, 50f, Style.Secondary, () =>
            {
                Press();
                Show(Page.Home);
            });
        }

        // Save management, in the open: emptying this slot only, and this PC's options and tips (every slot), kept apart.
        private void MakeSaves()
        {
            Text(saves, "Title", "Save Slot", 0f, 110f, 520f, 46f, 42f, Ivory, false, 26f);
            Plate(saves, "Card", CloverPlate.Shape.Key, Hex(0x093F2B), 0.15f, 0f, 38f, 560f, 88f);
            saveText = Text(saves, "Slot", "", 0f, 38f, 520f, 74f, 22f, Ivory, true, 15f);
            saveText.font = Body;
            emptyKey = Key(saves, "Empty Slot", "Empty Slot", -150f, -48f, 270f, 54f, Style.Danger, () => AskConfirm(true));
            emptyLabel = emptyKey.GetComponentInChildren<TMP_Text>(true);
            var emptyNote = Text(saves, "Empty Note", "Only this slot.\nThe others and your options stay.", -150f, -100f, 270f, 40f, 15f, new Color(1f, 0.95f, 0.83f, 0.75f), true, 12f);
            emptyNote.font = Body;
            optionsKey = Key(saves, "Reset Options", "Reset Options", 150f, -48f, 270f, 54f, Style.Secondary, () => AskConfirm(false));
            optionsNote = Text(saves, "Options Note", "", 150f, -100f, 270f, 40f, 15f, new Color(1f, 0.95f, 0.83f, 0.75f), true, 12f);
            optionsNote.font = Body;
            Key(saves, "Back", "Back", 0f, -165f, 180f, 50f, Style.Primary, () =>
            {
                Press();
                Show(Page.Settings);
            });
        }

        // Are you sure: says exactly what goes and what stays; the red key must be held (gold fills it) to go ahead.
        private void MakeConfirm()
        {
            confirmTitle = Text(confirm, "Title", "", 0f, 110f, 520f, 46f, 42f, Ivory, false, 26f);
            confirmText = Text(confirm, "Words", "", 0f, 8f, 620f, 150f, 21f, Ivory, true, 14f);
            confirmText.font = Body;
            confirmText.alignment = TextAlignmentOptions.TopLeft;
            confirmText.lineSpacing = 4f;
            Key(confirm, "Cancel", "Cancel", -128f, -150f, 220f, 54f, Style.Primary, () =>
            {
                Press();
                Show(Page.Saves);
            });
            var holdKey = Key(confirm, "Hold", "Hold to Empty", 128f, -150f, 240f, 54f, Style.Danger, Press);
            confirmHoldLabel = holdKey.GetComponentInChildren<TMP_Text>(true);
            confirmHoldLabel.fontSizeMax = confirmHoldLabel.fontSize = 26f;
            // The gold fill, under the label, grows from the key's left edge while held.
            var look = holdKey.transform.Find("Look");
            var fill = Plate(look, "Fill", CloverPlate.Shape.Key, Gold, 0.3f, 0f, 0f, 0f, 0f);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(0f, 1f);
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
            fill.color = new Color(Gold.r, Gold.g, Gold.b, 0.55f);
            fill.transform.SetSiblingIndex(confirmHoldLabel.transform.GetSiblingIndex());
            fill.gameObject.SetActive(false);
            var hold = holdKey.gameObject.AddComponent<CloverHold>();
            hold.Seconds = confirmHoldSeconds;
            hold.Fill = fill.rectTransform;
            hold.Held += Confirmed;
        }

        // Switch Slot asks once: staying is the gold key, and nothing is lost but what's since the checkpoint. The same page
        // says so when the save fails.
        private void MakeSwitch()
        {
            switchTitle = Text(change, "Title", "", 0f, 100f, 600f, 50f, 36f, Ivory, false, 22f);
            // (Each line stays on one line: a long room name makes them smaller.)
            switchText = Text(change, "Words", "", 0f, 14f, 640f, 96f, 25f, Ivory, false, 16f);
            switchText.font = Body;
            switchText.lineSpacing = 8f;
            var stay = Key(change, "Stay", "Stay Here", -136f, -95f, 240f, 60f, Style.Primary, () =>
            {
                Press();
                Show(Page.Home);
            });
            stayKey = stay.gameObject;
            stayLabel = stay.GetComponentInChildren<TMP_Text>(true);
            var go = Key(change, "Save & Choose", "Save & Choose", 142f, -95f, 290f, 60f, Style.Secondary, SwitchNow);
            Book(go.transform, Ivory);
            goLabel = go.GetComponentInChildren<TMP_Text>(true);
        }

        private TMP_FontAsset Body => bodyFont != null ? bodyFont : font;

        // The raised three-leaf clover at the top, on its darker plate under the shield's point.
        private void MakeEmblem()
        {
            var plate = new[]
            {
                new Vector2(0.35f, 0.85f), new Vector2(0.5f, 0.95f), new Vector2(0.65f, 0.85f),
                new Vector2(0.535f, 0.75f), new Vector2(0.465f, 0.75f),
            };
            Plate(page, "Emblem Plate", CloverPlate.Shape.Custom, Hex(0x052E1F), 0.1f, 0f, 0f, Width, Height).Points = plate;

            var emblem = Box(page, "Clover", 0f, 200f, 0f, 0f);
            var stem = Plate(emblem, "Stem", CloverPlate.Shape.Key, LeafDark, 0f, 7f, -16f, 9f, 34f);
            stem.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 24f);
            float[] angles = { 90f, 205f, 335f };
            foreach (float angle in angles) MakeLeaf(emblem, angle, 38f, LeafDark, 1.2f);
            foreach (float angle in angles) MakeLeaf(emblem, angle, 38f, Leaf, 1f);
            foreach (float angle in angles) MakeLeaf(emblem, angle, 38f, LeafLight, 0.42f, 0.18f);
        }

        // A heart-shaped leaf, its tip at the clover's middle, pointing at the angle: two discs and a triangle.
        private static void MakeLeaf(RectTransform clover, float angle, float size, Color c, float scale, float lift = 0f)
        {
            var leaf = Box(clover, "Leaf", 0f, 0f, size, size);
            leaf.pivot = new Vector2(0.5f, 0f);
            leaf.anchoredPosition = Vector2.zero;
            leaf.localRotation = Quaternion.Euler(0f, 0f, angle - 90f);
            float s = size * scale;
            float up = size * lift;
            Plate(leaf, "Lobe", CloverPlate.Shape.Disc, c, 0f, -0.23f * size, 0.62f * size + up - 0.5f * size, 0.56f * s, 0.56f * s);
            Plate(leaf, "Lobe", CloverPlate.Shape.Disc, c, 0f, 0.23f * size, 0.62f * size + up - 0.5f * size, 0.56f * s, 0.56f * s);
            if (lift > 0f) return;
            var tipOf = Plate(leaf, "Point", CloverPlate.Shape.Custom, c, 0f, 0f, 0.4f * size - 0.5f * size, size * scale, 0.8f * size * scale);
            tipOf.Points = new[] { new Vector2(0.02f, 0.78f), new Vector2(0.98f, 0.78f), new Vector2(0.5f, 0f) };
        }

        // ---------------------------------------------------------------------------------------------- building blocks

        private Button Key(RectTransform parent, string name, string words, float x, float y, float w, float h, Style style, UnityAction click)
        {
            var (face, edge, ink) = style switch
            {
                Style.Primary => (Gold, GoldDark, DeepGreen),
                Style.Danger => (Danger, DangerDark, Ivory),
                _ => (Emerald, EmeraldDark, Ivory),
            };
            var root = Box(parent, name, x, y, w, h);
            // The hit area: the key's own shape, never moving. What shows (edge, face, label, icon) sits in Look, which
            // lifts when pointed at and sinks when pressed (CloverKey).
            var hit = Plate(root, "Hit", CloverPlate.Shape.Key, new Color(0f, 0f, 0f, 0f), 0f, 0f, 0f, 0f, 0f);
            Stretch(hit.rectTransform, Vector2.zero, Vector2.zero);
            hit.raycastTarget = true;
            var look = Box(root, "Look", 0f, 0f, 0f, 0f);
            Stretch(look, Vector2.zero, Vector2.zero);
            Stretch(Plate(look, "Edge", CloverPlate.Shape.Key, edge, 0.2f, 0f, 0f, 0f, 0f).rectTransform, new Vector2(-4f, -7f), new Vector2(4f, 3f));
            var top = Plate(look, "Face", CloverPlate.Shape.Key, face, 0.3f, 0f, 0f, 0f, 0f);
            Stretch(top.rectTransform, Vector2.zero, Vector2.zero);
            var label = Text(look, "Label", words, 0f, 0f, 0f, 0f, h * 0.6f, ink);
            Stretch(label.rectTransform, new Vector2(8f, 2f), new Vector2(-8f, -2f));
            var button = root.gameObject.AddComponent<Button>();
            Tints(button, top);
            button.onClick.AddListener(click);
            root.gameObject.AddComponent<CloverKey>().Look = look;
            return button;
        }

        private static void Tints(Button button, Graphic target)
        {
            button.targetGraphic = target;
            var colours = button.colors;
            colours.normalColor = new Color(0.92f, 0.92f, 0.92f, 1f);
            colours.highlightedColor = Color.white;
            colours.selectedColor = colours.normalColor;
            colours.pressedColor = new Color(0.74f, 0.8f, 0.76f, 1f);
            colours.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.55f);
            colours.fadeDuration = 0.06f;
            button.colors = colours;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
        }

        private static RectTransform Box(Transform parent, string name, float x, float y, float w, float h)
        {
            var box = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            box.SetParent(parent, false);
            box.sizeDelta = new Vector2(w, h);
            box.anchoredPosition = new Vector2(x, y);
            return box;
        }

        private static CloverPlate Plate(Transform parent, string name, CloverPlate.Shape shape, Color c, float shade, float x, float y, float w, float h)
        {
            var plate = Box(parent, name, x, y, w, h).gameObject.AddComponent<CloverPlate>();
            plate.Kind = shape;
            plate.color = c;
            plate.Shade = shade;
            plate.raycastTarget = false;
            return plate;
        }

        private TMP_Text Text(Transform parent, string name, string words, float x, float y, float w, float h, float size, Color c, bool wrap = false, float smallest = 18f)
        {
            var text = Box(parent, name, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.text = words;
            text.color = c;
            text.fontSize = size;
            text.enableAutoSizing = true;
            text.fontSizeMax = size;
            text.fontSizeMin = Mathf.Min(smallest, size);
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private static void Stretch(RectTransform box, Vector2 min, Vector2 max)
        {
            box.anchorMin = Vector2.zero;
            box.anchorMax = Vector2.one;
            box.offsetMin = min;
            box.offsetMax = max;
        }

        private static void Shift(RectTransform box, float x)
        {
            box.offsetMin += new Vector2(x, 0f);
            box.offsetMax += new Vector2(x, 0f);
        }

        private static Vector2[] Grow(Vector2[] outline, float by)
        {
            var middle = Vector2.zero;
            foreach (var p in outline) middle += p;
            middle /= outline.Length;
            var grown = new Vector2[outline.Length];
            for (int i = 0; i < outline.Length; i++) grown[i] = middle + (outline[i] - middle) * (1f + by * 4f);
            return grown;
        }

        // An icon on a key's left; the label takes the rest (smaller if it must), so they never run into each other.
        private static RectTransform Icon(Transform key, string name, float size)
        {
            var label = key.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.rectTransform.offsetMin = new Vector2(44f + size / 2f + 3f, label.rectTransform.offsetMin.y);
            var look = key.Find("Look");
            var icon = Box(look != null ? look : key, name, 0f, 0f, size, size);
            icon.anchorMin = icon.anchorMax = new Vector2(0f, 0.5f);
            icon.anchoredPosition = new Vector2(44f, 0f);
            return icon;
        }

        private static void Play(Transform key, Color c)
        {
            var icon = Icon(key, "Play", 30f);
            var triangle = Plate(icon, "Triangle", CloverPlate.Shape.Custom, c, 0f, 3f, 0f, 26f, 30f);
            triangle.Points = new[] { new Vector2(0f, 0f), new Vector2(1f, 0.5f), new Vector2(0f, 1f) };
        }

        private static void Gear(Transform key, Color c)
        {
            var icon = Icon(key, "Gear", 30f);
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f;
                var tooth = Plate(icon, "Tooth", CloverPlate.Shape.Custom, c, 0f,
                    Mathf.Cos(a * Mathf.Deg2Rad) * 13f, Mathf.Sin(a * Mathf.Deg2Rad) * 13f, 9f, 9f);
                tooth.Points = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) };
                tooth.rectTransform.localRotation = Quaternion.Euler(0f, 0f, a);
            }
            var ring = Plate(icon, "Ring", CloverPlate.Shape.Ring, c, 0f, 0f, 0f, 27f, 27f);
            ring.Hole = 0.42f;
        }

        // An open book: save slots.
        private static void Book(Transform key, Color c)
        {
            var icon = Icon(key, "Book", 30f);
            var left = Plate(icon, "Left Page", CloverPlate.Shape.Custom, c, 0f, -8.5f, 0f, 15f, 25f);
            left.Points = new[] { new Vector2(0f, 0.2f), new Vector2(1f, 0f), new Vector2(1f, 0.82f), new Vector2(0f, 1f) };
            var right = Plate(icon, "Right Page", CloverPlate.Shape.Custom, c, 0f, 8.5f, 0f, 15f, 25f);
            right.Points = new[] { new Vector2(0f, 0f), new Vector2(1f, 0.2f), new Vector2(1f, 1f), new Vector2(0f, 0.82f) };
        }

        private static void Moon(Transform key, Color c)
        {
            var icon = Icon(key, "Moon", 30f);
            var moon = Plate(icon, "Crescent", CloverPlate.Shape.Crescent, c, 0f, 0f, 0f, 30f, 30f);
            moon.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 20f);
        }

        private static void Chevron(Transform key, float x, Color c, bool left)
        {
            var look = key.Find("Look");
            var icon = Box(look != null ? look : key, "Chevron", x, 0f, 14f, 18f);
            float turn = left ? -1f : 1f;
            var upper = Plate(icon, "Upper", CloverPlate.Shape.Key, c, 0f, 0f, 4f, 4.5f, 12f);
            upper.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 42f * turn);
            var lower = Plate(icon, "Lower", CloverPlate.Shape.Key, c, 0f, 0f, -4f, 4.5f, 12f);
            lower.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -42f * turn);
        }

        private static Color Hex(int rgb) => new(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);
    }
}
