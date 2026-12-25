using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Bonus;
using Game.Combat;
using Game.Menus;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Game.FaceWorkshop
{
    /// <summary>
    /// The painting booth on the start rooftop (docs/429-Face-Workshop.md): the board with its pens and colours, the
    /// snowman's head beside it that wears the drawing as it's drawn, the gallery, stickers and photos, and LET'S FIGHT. It
    /// folds away for the fight (the snowman stacks up where the board was, so the player never has to turn or move) and comes
    /// back after it. Buttons are the game's usual ray and trigger, or a poke with a finger, a fist or a pen.
    /// The drawing that isn't saved yet lives in Draft: it survives the fight, walking off, and the rooftop coming and going.
    /// </summary>
    [DisallowMultipleComponent]
    public class FaceBooth : MonoBehaviour
    {
        public enum Page { Draw, Stickers, Photos, Place, Gallery }

        [Header("Parts")]
        [Tooltip("All that folds away for the fight.")]
        public Transform folding;
        [Tooltip("The board and all beside it: set to the player's eye height.")]
        public Transform rising;
        public FaceBoard board;
        public GameObject drawPage, placePage, stickersPage, photosPage, galleryPage, galleryTools, question, results;
        [Tooltip("The drawing's own rectangle (shown while drawing and placing).")]
        public GameObject paper;
        public GameObject guide, mirrorLine;
        [Tooltip("The snowman's head stands here.")]
        public Transform bustAt;
        [Min(0.1f)] public float bustSize = 0.52f;
        public Light lamp;

        [Header("Words")]
        public TMP_Text title;
        public TMP_Text status, hint, questionText, resultText, galleryText, photosText, pageText;

        [Header("Poking")]
        [Tooltip("A button is pressed as a fingertip comes this near its front, in metres.")]
        [Min(0f)] public float pokeAt = 0.008f;
        [Tooltip("It can be pressed again once the finger is this far off, in metres.")]
        [Min(0.01f)] public float pokeOff = 0.03f;

        private static readonly string[] LevelNames = { "EASY", "HARD", "EXPERT" };
        private static readonly string[] ModeNames = { "THE GAME'S OWN", "MIXED", "ONLY MINE", "THE PICKED ONE" };

        /// <summary>What was being drawn, kept while the booth isn't there.</summary>
        private sealed class Kept
        {
            public Color32[] pixels;
            public string id, name;
            public bool changed;
        }

        private static Kept draft;

        private FaceWorkshopSettings settings;
        private FaceButton[] buttons;
        private FaceGallery Gallery => FaceLooks.Gallery;
        private Page page;
        private string id, faceName;
        private int savedAt, ink, pen = 1, size = 1, level;
        private bool erase, mirror, showGuide = true;
        private FaceGallery.Job saving;
        private Action yes;
        private float statusUntil, fold, foldWant;
        private bool near, fitted, waitForAway;
        // gallery, photos
        private int galleryAt, photoAt, thumbNext;
        private string shownFace;
        private readonly List<string> slots = new();
        private Texture2D[] thumbs;
        private List<string> photos = new();
        private readonly Dictionary<string, string> photoSays = new();
        // the sticker or photo being placed
        private FaceStamp stamp;
        private FacePicture photo, photoPlain;
        private bool placingPhoto, noWhite;
        // the head
        private GameObject bust;
        private FaceHead bustHead;
        private FaceReactions bustFeels;
        private Game.VFX.Jiggle bustJiggle;
        private float bustTurn, bustWant, nextBoop;
        // pokes: per tip, whether it has to back off first
        private readonly bool[] pressed = new bool[6];
        private readonly Fist[] fists = new Fist[2];
        private Game.Locomotion.ArmSwingMoveProvider swing;
        private bool swingOff;
        private readonly List<XRPokeInteractor> pokers = new();

        public Page Now => page;
        public bool Asking => question != null && question.activeSelf;
        public bool Changed => board.Canvas.Revision != savedAt;
        public string Id => id;
        public string FaceName => faceName;
        public int Size => size;
        public int Level => level;
        public FaceHead Bust => bustHead;
        public bool IsFolded => fold >= 1f;
        public string Status => status != null ? status.text : "";

        /// <summary>LET'S FIGHT, and what's chosen on the results.</summary>
        public event Action FightAsked;
        public event Action<FaceAction> ResultChosen;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => draft = null;

        // ------------------------------------------------------------------------------------------------ coming and going

        private void Start()
        {
            settings = FaceWorkshopSettings.Instance;
            buttons = GetComponentsInChildren<FaceButton>(true);
            Game.Adventure.KnightSkin.Booth(this, buttons);
            board.Dragged += OnDragged;
            board.LineDone += _ => Refresh();
            for (int i = 0; i < pressed.Length; i++) pressed[i] = true;
            foreach (var b in buttons)
                if (b.action == FaceAction.Ink && b.value < settings.inks.Length) { b.off = b.on = settings.inks[b.value]; b.Chosen = false; }
            if (question != null) question.SetActive(false);
            if (results != null) results.SetActive(false);
            MakeBust();
            if (draft != null)
            {
                board.Canvas.Load(draft.pixels);
                (id, faceName) = (draft.id, draft.name);
                savedAt = draft.changed ? -1 : board.Canvas.Revision;
                // (A face deleted meanwhile, or another player's: it's a new drawing now.)
                if (id != null && Gallery.Find(id) == null) { id = null; savedAt = -1; }
            }
            else NewFace();
            Show(Page.Draw);
        }

        private void OnDestroy()
        {
            HandsFor(false);
            TakePokes(false);
            KeepDraft();
            foreach (var pen in board.tools)
                if (pen != null)
                {
                    pen.GiveBack();
                    Destroy(pen.gameObject);
                }
            if (thumbs != null)
                foreach (var t in thumbs) if (t != null) Destroy(t);
        }

        private void KeepDraft()
        {
            if (board == null || board.Canvas == null || settings == null) return;
            board.Break();
            if (board.Canvas.Placing) board.Canvas.Drop();
            draft = new Kept { pixels = (Color32[])board.Canvas.Pixels.Clone(), id = id, name = faceName, changed = Changed };
        }

        /// <summary>
        /// Folds the booth away (for the fight) or brings it back: where one stands to draw it comes back round the player,
        /// but never into them (a sign asks them to step back).
        /// </summary>
        public void Fold(bool away)
        {
            foldWant = away ? 1f : 0f;
            waitForAway = !away;
            waitedFrom = Time.time;
            if (!away) return;
            foreach (var pen in board.tools) if (pen != null) pen.GiveBack();
            board.Open = false;
            board.Break();
        }

        private void Update()
        {
            if (settings == null) return;
            if (Time.timeScale <= 0f)
            {
                // (A menu is up: the hands are its.)
                HandsFor(false);
                TakePokes(false);
                return;
            }
            var head = Dreamland.DreamHands.Head;
            float far = head != null ? Dreamland.DreamHands.Flat(head.position, transform.position) : 100f;
            if (waitForAway && (head == null || !InTheWay(transform.InverseTransformPoint(head.position)))) waitForAway = false;
            StepBack(waitForAway && Time.time > waitedFrom + 0.6f, head);
            float want = waitForAway ? 1f : foldWant;
            if (!Mathf.Approximately(fold, want))
            {
                fold = Mathf.MoveTowards(fold, want, Time.deltaTime / 0.35f);
                float open = 1f - fold;
                folding.localScale = Vector3.one * Mathf.Max(0.001f, open * open * (3f - 2f * open));
                if (folding.gameObject.activeSelf != fold < 1f) folding.gameObject.SetActive(fold < 1f);
            }
            near = far < settings.nearBooth * (near ? 1.15f : 1f);
            if (!near) fitted = false;
            else if (!fitted && fold <= 0f && head != null)
            {
                // Once each time they come: a board that follows the head can't be drawn on.
                fitted = true;
                heightWant = Mathf.Clamp(head.position.y - transform.position.y - settings.boardUnderEyes, settings.boardHeights.x, settings.boardHeights.y);
            }
            if (rising != null && !board.Busy && !Mathf.Approximately(rising.localPosition.y, heightWant))
                rising.localPosition = new Vector3(rising.localPosition.x, Mathf.MoveTowards(rising.localPosition.y, heightWant, Time.deltaTime * 0.8f), rising.localPosition.z);
            if (lamp != null) lamp.enabled = fold < 0.5f;

            // (The level up menu can be opened here, and doesn't pause: the hands are its, and nothing is drawn behind it.)
            bool menu = Leveling.LevelUpMenu.Instance is { IsOpen: true };
            bool up = near && fold <= 0f && !menu;
            board.Open = up && !Asking && page is Page.Draw or Page.Place;
            board.Dragging = page == Page.Place;
            HandsFor(up);
            TakePokes(up || (!menu && results != null && results.activeSelf));
            if (!menu) Pokes();
            TurnBust();
            if (page == Page.Gallery) NextThumb();
            if (statusUntil > 0f && Time.unscaledTime > statusUntil)
            {
                statusUntil = 0f;
                Refresh();
            }
            Boop();
        }

        private float heightWant = 1.2f, waitedFrom;
        private TextMeshPro stepBack;

        // Where the frame, the board and its two wings will be.
        private static bool InTheWay(Vector3 at)
        {
            float side = Mathf.Abs(at.x);
            return side < 1.2f && at.z < 0.6f && at.z > (side < 0.45f ? -0.42f : -0.85f);
        }

        private void StepBack(bool ask, Transform head)
        {
            if (!ask || head == null)
            {
                if (stepBack != null) Destroy(stepBack.gameObject);
                stepBack = null;
                return;
            }
            if (stepBack == null)
            {
                stepBack = new GameObject("Step Back").AddComponent<TextMeshPro>();
                stepBack.transform.SetParent(transform, false);
                if (settings.font != null) stepBack.font = settings.font;
                Game.Adventure.KnightSkin.Letters(stepBack);
                stepBack.fontSize = 6f;
                stepBack.alignment = TextAlignmentOptions.Center;
                stepBack.color = new Color(1f, 0.82f, 0.25f, 1f);
                stepBack.rectTransform.sizeDelta = new Vector2(16f, 4f);
                stepBack.transform.localScale = Vector3.one * 0.1f;
                stepBack.text = "STEP BACK A LITTLE:\nTHE BOARD COMES BACK HERE";
            }
            var flat = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (flat.sqrMagnitude < 0.01f) return;
            stepBack.transform.SetPositionAndRotation(head.position + flat.normalized * 1.2f, Quaternion.LookRotation(flat, Vector3.up));
        }

        // At the booth the hands only paint: no fingertip light or palm charge meanwhile, and an arm that draws doesn't walk.
        private void HandsFor(bool painting)
        {
            FairyHand.Quiet = painting;
            bool holds = painting && board.Busy;
            foreach (var tool in board.tools) holds |= painting && tool != null && tool.Held;
            if (holds == swingOff) return;
            if (swing == null) swing = FindAnyObjectByType<Game.Locomotion.ArmSwingMoveProvider>();
            swingOff = holds;
            if (swing != null) swing.TemporaryMode = holds ? Game.Locomotion.ArmSwingMoveProvider.SwingMode.Off : null;
        }

        // ------------------------------------------------------------------------------------------------ poking

        // The rig's own finger presses the game's other panels, at a point ahead of the hand; here the fingertip that's seen
        // does (and a pen, and a fist), so meanwhile that one is off, as the shop does: with both, everything was pressed twice.
        private void TakePokes(bool take)
        {
            if (take == (pokers.Count > 0)) return;
            if (!take)
            {
                foreach (var p in pokers) if (p != null) p.enableUIInteraction = true;
                pokers.Clear();
                return;
            }
            for (int i = 0; i < 2; i++)
            {
                var hand = FaceBoard.Hand(i);
                var poke = hand != null ? hand.GetComponentInChildren<XRPokeInteractor>(true) : null;
                if (poke == null || !poke.enableUIInteraction) continue;
                poke.enableUIInteraction = false;
                pokers.Add(poke);
            }
        }

        private bool Mine(FairyHand hand)
        {
            // (No such finger on the rig, or somebody else switched it off: ours counts all the same.)
            if (pokers.Count == 0) return hand.GetComponentInChildren<XRPokeInteractor>() is not { enableUIInteraction: true };
            return true;
        }

        // Fingertips (closed: the knuckles) and held pens against every button in reach.
        private void Pokes()
        {
#if UNITY_EDITOR
            // Played in the Editor without a headset: a click presses what the crosshair is on (its jabs don't).
            if (FaceBoard.PcPlay)
            {
                var mouse = UnityEngine.InputSystem.Mouse.current;
                if (mouse != null && mouse.leftButton.wasPressedThisFrame) PressAhead(Camera.main.transform);
                return;
            }
#endif
            for (int i = 0; i < 2; i++)
            {
                var hand = FaceBoard.Hand(i);
                bool busy = false;
                foreach (var tool in board.tools) busy |= tool != null && tool.Held && tool.Hand == i;
                if (hand == null || busy || !Mine(hand)) { pressed[i] = true; continue; }
                if (fists[i] == null || fists[i].gameObject != hand.gameObject) fists[i] = hand.GetComponent<Fist>();
                bool closed = fists[i] != null && fists[i].GripValue > 0.6f && fists[i].TriggerValue > 0.6f;
                Poke(i, closed ? fists[i].Knuckles : hand.Tip);
            }
            for (int i = 0; i < board.tools.Length && i + 2 < pressed.Length; i++)
            {
                var tool = board.tools[i];
                if (tool == null || !tool.Held || board.Busy) { pressed[i + 2] = true; continue; }
                Poke(i + 2, tool.tip.position);
            }
        }

        private void Poke(int who, Vector3 tip)
        {
            FaceButton hit = null;
            float nearest = float.MaxValue;
            foreach (var b in buttons)
            {
                if (b == null || !b.isActiveAndEnabled) continue;
                var local = b.Rect.InverseTransformPoint(tip);
                if (!b.Rect.rect.Contains(new Vector2(local.x, local.y))) continue;
                float off = -local.z * b.Rect.lossyScale.z;
                // (Behind it: a hand coming through from the back isn't a poke.)
                if (off > pokeOff || off < -0.06f || Mathf.Abs(off) >= nearest) continue;
                nearest = Mathf.Abs(off);
                hit = b;
            }
            if (hit == null) { pressed[who] = false; return; }
            float front = -hit.Rect.InverseTransformPoint(tip).z * hit.Rect.lossyScale.z;
            if (front > pokeAt || pressed[who]) return;
            pressed[who] = true;
            hit.Click();
        }

#if UNITY_EDITOR
        /// <summary>Presses the nearest button straight ahead of these eyes.</summary>
        public void PressAhead(Transform eyes)
        {
            FaceButton hit = null;
            float nearest = 4f;
            foreach (var b in buttons)
            {
                if (b == null || !b.isActiveAndEnabled) continue;
                float facing = Vector3.Dot(eyes.forward, b.Rect.forward);
                if (facing < 0.05f) continue;
                float far = Vector3.Dot(b.Rect.position - eyes.position, b.Rect.forward) / facing;
                if (far < 0.02f || far >= nearest) continue;
                Vector2 local = b.Rect.InverseTransformPoint(eyes.position + eyes.forward * far);
                if (!b.Rect.rect.Contains(local)) continue;
                nearest = far;
                hit = b;
            }
            if (hit != null) hit.Click();
        }
#endif

        // ------------------------------------------------------------------------------------------------ the buttons

        public void Press(FaceButton b)
        {
            if (settings == null) return;
            // (A question or the results are up: only their own buttons count.)
            if (Asking && b.action is not (FaceAction.Yes or FaceAction.No)) return;
            Play(settings.press);
            switch (b.action)
            {
                case FaceAction.Ink: ink = b.value; erase = false; break;
                case FaceAction.Pen: pen = b.value; break;
                case FaceAction.Eraser: erase = !erase; break;
                case FaceAction.Undo: board.Canvas.Undo(); break;
                case FaceAction.Redo: board.Canvas.Redo(); break;
                case FaceAction.Clear: board.Canvas.Clear(); break;
                case FaceAction.Mirror: mirror = !mirror; break;
                case FaceAction.Guide: showGuide = !showGuide; break;
                case FaceAction.Save: Save(id); return;
                case FaceAction.SaveNew: Save(null); return;
                case FaceAction.ToStickers: Show(Page.Stickers); return;
                case FaceAction.ToPhotos: LookForPhotos(); Show(Page.Photos); return;
                case FaceAction.ToGallery: Show(Page.Gallery); return;
                case FaceAction.ToDrawing: Show(Page.Draw); return;

                case FaceAction.Face: PickSlot(b.value); return;
                case FaceAction.Page: galleryAt += b.value; ShowGallery(); return;
                case FaceAction.New: Unsaved(() => { NewFace(); Show(Page.Draw); }); return;
                case FaceAction.Edit: Unsaved(() => Edit(shownFace)); return;
                case FaceAction.Favourite: Flip(f => Gallery.SetFavourite(f.id, !f.favourite)); return;
                case FaceAction.Wear: Flip(f => Gallery.SetEnabled(f.id, !f.enabled)); return;
                case FaceAction.Pick:
                    Flip(f =>
                    {
                        bool off = Gallery.Mode == FaceMode.Selected && Gallery.Selected == f.id;
                        Gallery.Selected = off ? "" : f.id;
                        Gallery.Mode = off ? FaceMode.Original : FaceMode.Selected;
                    });
                    return;
                case FaceAction.NewName: Flip(f => { string n = FaceNames.Any(); Gallery.Rename(f.id, n); if (f.id == id) faceName = n; }); return;
                case FaceAction.Copy: CopyFace(shownFace); return;
                case FaceAction.Delete:
                    var gone = Gallery.Find(shownFace);
                    if (gone != null) Ask("DELETE\n" + gone.name.ToUpperInvariant() + "\nFOR GOOD?", () => DeleteFace(gone.id));
                    return;
                case FaceAction.Mode: SetMode((FaceMode)b.value); return;
                case FaceAction.StockOnly:
                    Gallery.StockOnly = !Gallery.StockOnly;
                    FaceLooks.Apply();
                    ShowGallery();
                    return;

                case FaceAction.Sticker: PlaceSticker(b.value); return;
                case FaceAction.Photo: OpenPhoto(b.value); return;
                case FaceAction.PhotoPage: photoAt += b.value; ShowPhotos(); return;
                case FaceAction.Refresh: LookForPhotos(); ShowPhotos(); return;
                case FaceAction.OpenFolder: OpenFolder(); return;
                case FaceAction.Bigger: Restamp(s => { s.width = Mathf.Min(s.width * 1.12f, 1400f); s.apart *= placingPhoto ? 1f : 1.06f; return s; }); return;
                case FaceAction.Smaller: Restamp(s => { s.width = Mathf.Max(s.width / 1.12f, 16f); s.apart /= placingPhoto ? 1f : 1.06f; return s; }); return;
                case FaceAction.TurnLeft: Restamp(s => { s.turn += 10f; return s; }); return;
                case FaceAction.TurnRight: Restamp(s => { s.turn -= 10f; return s; }); return;
                case FaceAction.Flip: Restamp(s => { s.flip = !s.flip; return s; }); return;
                case FaceAction.Wider: Restamp(s => { s.apart = Mathf.Min(s.apart + 16f, 420f); return s; }); return;
                case FaceAction.Narrower: Restamp(s => { s.apart = Mathf.Max(s.apart - 16f, 20f); return s; }); return;
                case FaceAction.Oval: Restamp(s => { s.oval = !s.oval; return s; }); return;
                case FaceAction.NoWhite:
                    noWhite = !noWhite;
                    photoPlain ??= photo?.WithoutWhiteBackground();
                    Restamp(s => { s.picture = noWhite ? photoPlain : photo; return s; });
                    return;
                case FaceAction.Stamp: KeepStamp(); return;
                case FaceAction.Cancel: board.Canvas.Drop(); Show(placingPhoto ? Page.Photos : Page.Stickers); return;

                case FaceAction.BustLeft: bustWant += 35f; return;
                case FaceAction.BustRight: bustWant -= 35f; return;
                case FaceAction.Size: size = b.value; break;
                case FaceAction.Level: level = b.value; break;
                case FaceAction.CalmFace: FaceReactions.ReducedMotion = !FaceReactions.ReducedMotion; break;
                case FaceAction.Fight: if (page == Page.Place) KeepStamp(); FightAsked?.Invoke(); return;

                case FaceAction.Yes:
                {
                    var then = yes;
                    CloseQuestion();
                    then?.Invoke();
                    return;
                }
                case FaceAction.No: CloseQuestion(); return;
                case FaceAction.Rematch or FaceAction.EditFace or FaceAction.Leave: ResultChosen?.Invoke(b.action); return;
            }
            Refresh();
        }

        // ------------------------------------------------------------------------------------------------ pages

        public void Show(Page to)
        {
            if (page == Page.Place && to != Page.Place && board.Canvas.Placing) board.Canvas.Drop();
            page = to;
            board.Break();
            On(paper, to is Page.Draw or Page.Place);
            On(drawPage, to == Page.Draw);
            On(placePage, to == Page.Place);
            On(stickersPage, to == Page.Stickers);
            On(photosPage, to == Page.Photos);
            On(galleryPage, to == Page.Gallery);
            On(galleryTools, to == Page.Gallery);
            for (int i = 0; i < pressed.Length; i++) pressed[i] = true;
            if (to == Page.Gallery) ShowGallery();
            if (to == Page.Photos) ShowPhotos();
            Refresh();
        }

        private static void On(GameObject go, bool on)
        {
            if (go != null && go.activeSelf != on) go.SetActive(on);
        }

        // Everything the buttons and words say, from what is.
        private void Refresh()
        {
            if (settings == null) return;
            bool mirrored = mirror && page == Page.Draw;
            board.Ink = settings.inks[Mathf.Clamp(ink, 0, settings.inks.Length - 1)];
            board.Width = settings.brushes[Mathf.Clamp(pen, 0, settings.brushes.Length - 1)];
            board.Erase = erase;
            board.Mirror = mirrored;
            On(guide, showGuide && page is Page.Draw or Page.Place);
            On(mirrorLine, mirrored);
            foreach (var tool in board.tools)
                if (tool != null && !tool.eraser) tool.ShowInk(settings.inks[Mathf.Clamp(ink, 0, settings.inks.Length - 1)]);
            var face = Gallery.Find(shownFace);
            var mode = Gallery.Mode;
            bool failed = saving is { Failed: true };
            foreach (var b in buttons)
            {
                switch (b.action)
                {
                    case FaceAction.ToDrawing: b.Chosen = page == Page.Draw; break;
                    case FaceAction.ToStickers: b.Chosen = page == Page.Stickers || (page == Page.Place && !placingPhoto); break;
                    case FaceAction.ToPhotos: b.Chosen = page == Page.Photos || (page == Page.Place && placingPhoto); break;
                    case FaceAction.ToGallery: b.Chosen = page == Page.Gallery; break;
                    case FaceAction.Ink: b.Chosen = b.value == ink && !erase; break;
                    case FaceAction.Pen: b.Chosen = b.value == pen; break;
                    case FaceAction.Eraser: b.Chosen = erase; break;
                    case FaceAction.Mirror: b.Chosen = mirror; break;
                    case FaceAction.Guide: b.Chosen = showGuide; break;
                    case FaceAction.Undo: b.Usable = board.Canvas.CanUndo; break;
                    case FaceAction.Redo: b.Usable = board.Canvas.CanRedo; break;
                    case FaceAction.Save: b.Say(failed ? "TRY AGAIN" : "SAVE"); b.Usable = saving is not { Done: false } && (Changed || failed); b.Chosen = b.Usable; break;
                    case FaceAction.SaveNew: b.Usable = saving is not { Done: false } && id != null; break;
                    case FaceAction.Size: b.Chosen = b.value == size; break;
                    case FaceAction.Level: b.Chosen = b.value == level; break;
                    case FaceAction.CalmFace: b.Chosen = FaceReactions.ReducedMotion; break;
                    case FaceAction.Mode: b.Chosen = (int)mode == b.value; b.Usable = CanUse((FaceMode)b.value); break;
                    case FaceAction.StockOnly: b.Chosen = Gallery.StockOnly; break;
                    case FaceAction.Edit or FaceAction.NewName or FaceAction.Copy or FaceAction.Delete: b.Usable = face != null; break;
                    case FaceAction.Favourite: b.Usable = face != null; b.Chosen = face is { favourite: true }; break;
                    case FaceAction.Wear: b.Usable = face != null; b.Chosen = face is { enabled: true }; break;
                    case FaceAction.Pick: b.Usable = face != null; b.Chosen = face != null && Gallery.Selected == face.id && mode == FaceMode.Selected; break;
                    case FaceAction.Wider or FaceAction.Narrower: On(b.gameObject, page == Page.Place && stamp.pair); break;
                    case FaceAction.Oval: On(b.gameObject, page == Page.Place && placingPhoto); b.Chosen = stamp.oval; break;
                    case FaceAction.NoWhite: On(b.gameObject, page == Page.Place && placingPhoto); b.Chosen = noWhite; break;
                    case FaceAction.Flip: b.Chosen = page == Page.Place && stamp.flip; break;
                    case FaceAction.Stamp: b.Say(placingPhoto ? "USE IT" : "STAMP IT"); b.Chosen = true; break;
                }
            }
            Say(title, page switch
            {
                Page.Gallery => "MY FACES",
                Page.Stickers => "STICKERS",
                Page.Photos => "PHOTOS",
                Page.Place => placingPhoto ? "MOVE IT, THEN USE IT" : "MOVE IT, THEN STAMP IT",
                _ => (faceName ?? "").ToUpperInvariant(),
            });
            if (statusUntil <= 0f) Say(status, saving is { Done: false } ? "SAVING..." : failed ? "NOT SAVED: TRY AGAIN" : id == null ? "NOT SAVED YET" : Changed ? "CHANGED" : "SAVED");
            Say(hint, page switch
            {
                Page.Place => "DRAG IT ON THE BOARD",
                Page.Gallery or Page.Stickers or Page.Photos => "",
                _ => "TAKE THE PEN, OR POINT AND PULL THE TRIGGER",
            });
        }

        private static void Say(TMP_Text text, string words)
        {
            if (text != null && text.text != words) text.text = words;
        }

        private void Tell(string words, float seconds = 3f)
        {
            Say(status, words);
            statusUntil = Time.unscaledTime + seconds;
        }

        private void Play(AudioClip clip)
        {
            if (clip != null) AudioSource.PlayClipAtPoint(clip, rising != null ? rising.position : transform.position, settings.volume);
        }

        private void Ask(string words, Action onYes)
        {
            yes = onYes;
            Say(questionText, words);
            board.Break();
            On(question, true);
            for (int i = 0; i < pressed.Length; i++) pressed[i] = true;
        }

        private void CloseQuestion()
        {
            yes = null;
            On(question, false);
            board.Break();
            for (int i = 0; i < pressed.Length; i++) pressed[i] = true;
        }

        private void Unsaved(Action then)
        {
            if (Changed && !board.Canvas.IsEmpty) Ask("THIS DRAWING ISN'T SAVED.\nTHROW IT AWAY?", then);
            else then();
        }

        // ------------------------------------------------------------------------------------------------ the drawing

        private void NewFace()
        {
            board.Canvas.Load(null);
            id = null;
            faceName = FaceNames.Any();
            savedAt = board.Canvas.Revision;
            saving = null;
        }

        private void Edit(string which)
        {
            var face = Gallery.Find(which);
            var pixels = face != null ? FaceFile.ReadFace(Gallery.PathOf(which)) : null;
            if (pixels == null)
            {
                Play(settings.wrong);
                Tell("THIS ONE CAN'T BE READ");
                return;
            }
            board.Canvas.Load(pixels);
            id = which;
            faceName = face.name;
            savedAt = board.Canvas.Revision;
            saving = null;
            Show(Page.Draw);
        }

        /// <summary>Writes the drawing as it is this moment (To null: as a new face). It can be drawn on meanwhile.</summary>
        public void Save(string to)
        {
            if (saving is { Done: false }) return;
            board.Break();
            if (board.Canvas.Placing) board.Canvas.Drop();
            if (board.Canvas.IsEmpty)
            {
                Play(settings.wrong);
                Tell("DRAW SOMETHING FIRST");
                return;
            }
            string named = to == null && id != null ? FaceNames.Any() : faceName;
            statusUntil = 0f;
            var g = Gallery;
            saving = g.Save(to, named, (Color32[])board.Canvas.Pixels.Clone(), board.Canvas.Revision, job =>
            {
                if (!job.Failed) FaceLooks.Reload(job.Id);
                if (this == null) return;
                if (saving != job)
                {
                    // (Slow disk: another drawing is on the board by now. That one mustn't get this one's id.)
                    if (page == Page.Gallery) ShowGallery();
                    return;
                }
                if (job.Failed) Play(settings.wrong);
                else
                {
                    Play(settings.saved);
                    id = job.Id;
                    faceName = named;
                    savedAt = job.Revision;
                    if (page == Page.Gallery) ShowGallery();
                }
                Refresh();
            });
            Refresh();
        }

        // ------------------------------------------------------------------------------------------------ the gallery

        private void ShowGallery()
        {
            var all = Gallery.Sorted();
            int each = buttons.Count(b => b.action == FaceAction.Face), pages = Mathf.Max(1, Mathf.CeilToInt(all.Count / (float)Mathf.Max(1, each)));
            galleryAt = (galleryAt % pages + pages) % pages;
            slots.Clear();
            slots.AddRange(all.Skip(galleryAt * each).Take(each).Select(f => f.id));
            if (Gallery.Find(shownFace) == null || !slots.Contains(shownFace)) shownFace = slots.Contains(id) ? id : slots.Count > 0 ? slots[0] : null;
            thumbs ??= new Texture2D[each];
            foreach (var b in buttons)
            {
                if (b.action == FaceAction.Page) On(b.gameObject, pages > 1);
                if (b.action != FaceAction.Face) continue;
                var f = b.value < slots.Count ? Gallery.Find(slots[b.value]) : null;
                On(b.gameObject, f != null);
                if (f == null) continue;
                b.Chosen = f.id == shownFace;
                b.Say((f.favourite ? "* " : "") + f.name + (f.enabled ? "" : "\n(resting)"));
                if (b.picture != null) b.picture.enabled = false;
            }
            thumbNext = 0;
            Say(pageText, pages > 1 ? galleryAt + 1 + " / " + pages : "");
            int wearing = Mathf.Min(Gallery.Enabled().Count, settings.mostFaces);
            Say(galleryText, (all.Count == 0 ? "NOTHING SAVED YET.\n" : "") +
                "SNOWBALLS WEAR:\n" + (Gallery.StockOnly ? "THE GAME'S OWN\n(MY DRAWINGS ARE HIDDEN)" : ModeNames[(int)Gallery.Mode]) +
                (Gallery.ModeNow is FaceMode.Mixed or FaceMode.CustomOnly ? "\n" + wearing + (wearing == 1 ? " DRAWING" : " DRAWINGS") : "") +
                "\n\nGALLERY: " + Whose() + "\nThe 3 save slots share it.\nDrawings stay on this device.");
            Refresh();
        }

        // (Never the whole Steam number: the headset may be on a stream.)
        private static string Whose()
        {
            string p = FaceLooks.Gallery.Profile;
            return p.Length > 8 && p.All(char.IsDigit) ? "STEAM ..." + p[^4..] : p.ToUpperInvariant();
        }

        private void PickSlot(int slot)
        {
            if (slot >= slots.Count) return;
            shownFace = slots[slot];
            foreach (var b in buttons) if (b.action == FaceAction.Face) b.Chosen = b.value == slot;
            Refresh();
        }

        private void Flip(Action<FaceGallery.Face> set)
        {
            var f = Gallery.Find(shownFace);
            if (f == null) return;
            set(f);
            // (Nothing left to wear: the game's own.)
            if (!CanUse(Gallery.Mode)) Gallery.Mode = FaceMode.Original;
            FaceLooks.Apply();
            ShowGallery();
        }

        private bool CanUse(FaceMode mode) => mode switch
        {
            FaceMode.Original => true,
            FaceMode.Selected => Gallery.Selected.Length > 0,
            _ => Gallery.Faces.Any(f => f.enabled),
        };

        private void SetMode(FaceMode mode)
        {
            if (!CanUse(mode)) return;
            Gallery.Mode = mode;
            if (mode == FaceMode.Original) FaceLooks.StripAll();
            FaceLooks.Apply();
            ShowGallery();
        }

        private void CopyFace(string which)
        {
            var f = Gallery.Find(which);
            var pixels = f != null ? FaceFile.ReadFace(Gallery.PathOf(which)) : null;
            if (pixels == null) { Play(settings.wrong); return; }
            Gallery.Save(null, FaceNames.Any(), pixels, 0, job =>
            {
                if (!job.Failed) { FaceLooks.Apply(); shownFace = job.Id; }
                if (this != null && page == Page.Gallery) ShowGallery();
            });
        }

        private void DeleteFace(string which)
        {
            Gallery.Delete(which);
            FaceLooks.Apply();
            // (It's on the board now: it stays there, as a drawing that isn't saved.)
            if (which == id) { id = null; savedAt = -1; }
            shownFace = null;
            ShowGallery();
        }

        // One small picture a frame: from Thumbs, or from the drawing itself (and then into Thumbs).
        private void NextThumb()
        {
            if (thumbs == null || thumbNext >= slots.Count) return;
            int slot = thumbNext++;
            string which = slots[slot], small = Gallery.ThumbOf(which);
            var texture = thumbs[slot];
            if (texture == null)
                texture = thumbs[slot] = new Texture2D(2, 2, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            bool ready = false;
            try { ready = File.Exists(small) && FaceFile.Look(File.ReadAllBytes(small), out var info) && info.width == 128 && info.height == 128 && texture.LoadImage(File.ReadAllBytes(small)); }
            catch (Exception) { /* (made again below) */ }
            if (!ready)
            {
                var pixels = FaceFile.ReadFace(Gallery.PathOf(which));
                if (pixels != null)
                {
                    var made = new FacePicture(FaceCanvas.Size, FaceCanvas.Size, pixels).Half().Half();
                    texture.Reinitialize(made.Width, made.Height, TextureFormat.RGBA32, false);
                    texture.SetPixels32(made.Pixels);
                    texture.Apply(false, false);
                    Gallery.SaveThumb(which, texture.EncodeToPNG());
                    ready = true;
                }
            }
            foreach (var b in buttons)
                if (b.action == FaceAction.Face && b.value == slot && b.picture != null)
                {
                    b.picture.texture = texture;
                    b.picture.enabled = ready;
                    if (!ready) b.Say("BROKEN");
                }
        }

        // ------------------------------------------------------------------------------------------------ stickers

        private void PlaceSticker(int which)
        {
            if (which >= settings.stickers.Length || settings.stickers[which].picture == null) return;
            var s = settings.stickers[which];
            var picture = Picture(s.picture);
            if (picture == null) { Play(settings.wrong); return; }
            placingPhoto = false;
            stamp = new FaceStamp { picture = picture, at = s.at * FaceCanvas.Size, width = s.width * FaceCanvas.Size, pair = s.apart > 0f, apart = s.apart * FaceCanvas.Size };
            Show(Page.Place);
            board.Canvas.Place(stamp);
        }

        private static readonly Dictionary<Texture2D, FacePicture> Pictures = new();

        private static FacePicture Picture(Texture2D texture)
        {
            if (Pictures.TryGetValue(texture, out var p)) return p;
            if (!texture.isReadable)
            {
                Debug.LogWarning("[Face Workshop] The sticker " + texture.name + " isn't readable (its import setting Read/Write).");
                return null;
            }
            return Pictures[texture] = new FacePicture(texture.width, texture.height, texture.GetPixels32());
        }

        private void Restamp(Func<FaceStamp, FaceStamp> change)
        {
            if (page != Page.Place) return;
            stamp = change(stamp);
            board.Canvas.Place(stamp);
            Refresh();
        }

        private void OnDragged(Vector2 by)
        {
            if (page != Page.Place) return;
            stamp.at = new Vector2(Mathf.Clamp(stamp.at.x + by.x, 0f, FaceCanvas.Size), Mathf.Clamp(stamp.at.y + by.y, 0f, FaceCanvas.Size));
            board.Canvas.Place(stamp);
        }

        private void KeepStamp()
        {
            if (page != Page.Place) return;
            bool left = board.Canvas.Keep();
            Play(left ? settings.stamp : settings.wrong);
            if (placingPhoto)
            {
                // (A photo is a face of its own; the file it came from is never touched.)
                photo = photoPlain = null;
                stamp.picture = null;
            }
            Show(Page.Draw);
        }

        // ------------------------------------------------------------------------------------------------ photos

        private void LookForPhotos()
        {
            photos.Clear();
            photoSays.Clear();
            string folder = Gallery.MakeImportFolder();
            if (folder == null) return;
            try
            {
                foreach (string path in Directory.GetFiles(folder))
                {
                    string kind = Path.GetExtension(path).ToLowerInvariant();
                    if (kind is ".png" or ".jpg" or ".jpeg" && photos.Count < 200) photos.Add(path);
                }
                photos = photos.OrderByDescending(File.GetLastWriteTimeUtc).ToList();
            }
            catch (Exception e) { Debug.LogWarning("[Face Workshop] The Import folder can't be read: " + e.Message); }
        }

        private void ShowPhotos()
        {
            int each = buttons.Count(b => b.action == FaceAction.Photo), pages = Mathf.Max(1, Mathf.CeilToInt(photos.Count / (float)Mathf.Max(1, each)));
            photoAt = (photoAt % pages + pages) % pages;
            foreach (var b in buttons)
            {
                if (b.action == FaceAction.PhotoPage) On(b.gameObject, pages > 1);
                if (b.action == FaceAction.OpenFolder) On(b.gameObject, Application.platform != RuntimePlatform.Android);
                if (b.action != FaceAction.Photo) continue;
                int n = photoAt * each + b.value;
                On(b.gameObject, n < photos.Count);
                if (n >= photos.Count) continue;
                string name = Path.GetFileName(photos[n]);
                name = name.Length > 34 ? name[..31] + "..." : name;
                name = name.Replace("<", "").Replace(">", "");
                b.Say(photoSays.TryGetValue(photos[n], out string says) ? name + "\n<size=70%><color=#FF9A7A>" + says + "</color></size>" : name);
            }
            Say(photosText, photos.Count > 0
                ? "PICK A PICTURE.\n\nIt's copied into your drawing; the file itself is never changed."
                : "THE FOLDER IS EMPTY.\n\nPut PNG or JPG pictures into the gallery's Import folder on this device, then press LOOK AGAIN.");
            Refresh();
        }

        private void OpenPhoto(int slot)
        {
            int each = buttons.Count(b => b.action == FaceAction.Photo), n = photoAt * each + slot;
            if (n >= photos.Count) return;
            string path = photos[n];
            Unsaved(() =>
            {
                var p = FaceFile.Open(path, (long)(settings.mostMegabytes * 1048576f), settings.mostSide, settings.mostPixels, 1024, out string why);
                if (p == null)
                {
                    photoSays[path] = why;
                    Play(settings.wrong);
                    ShowPhotos();
                    return;
                }
                NewFace();
                photo = p;
                photoPlain = null;
                noWhite = false;
                placingPhoto = true;
                // The whole picture in the face's middle: its longer side as long as the safe part.
                float fit = FaceCanvas.Size * 0.8f / Mathf.Max(1f, p.Height / (float)p.Width);
                bool clear = p.Pixels.Any(c => c.a < 128);
                stamp = new FaceStamp { picture = p, at = Vector2.one * (FaceCanvas.Size * 0.5f), width = fit, oval = !clear };
                Show(Page.Place);
                board.Canvas.Place(stamp);
            });
        }

        private void OpenFolder()
        {
            string folder = Gallery.MakeImportFolder();
            if (folder == null) { Play(settings.wrong); return; }
            Application.OpenURL("file:///" + folder.Replace('\\', '/'));
            Say(photosText, "THE FOLDER IS OPEN ON THE COMPUTER'S SCREEN.\n\nPut pictures into it, then press LOOK AGAIN.");
        }

        // ------------------------------------------------------------------------------------------------ the snowman's head

        private void MakeBust()
        {
            var man = settings.Boxer;
            if (man == null || bustAt == null) return;
            bust = new GameObject("Snowman Head");
            bust.transform.SetParent(bustAt, false);
            bust.transform.localScale = Vector3.one * bustSize;
            var body = man.transform.Find("Body");
            var top = body != null ? body.Find("Head") : null;
            if (top == null) return;
            var copy = Instantiate(top.gameObject, bust.transform);
            copy.name = top.name;
            copy.transform.SetLocalPositionAndRotation(Vector3.zero, top.localRotation);
            copy.transform.localScale = top.localScale;
            foreach (var c in copy.GetComponentsInChildren<Collider>(true)) Destroy(c);
            foreach (var r in copy.GetComponentsInChildren<Rigidbody>(true)) Destroy(r);
            foreach (var r in copy.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            bustHead = FaceHead.Wear(copy, board.Look);
            bustJiggle = copy.GetComponentInChildren<Game.VFX.Jiggle>(true);
            // Only one of its faces: the drawing is the same on all.
            bool one = false;
            foreach (var f in copy.GetComponentsInChildren<Transform>(true))
            {
                if (!f.name.StartsWith("Face_")) continue;
                f.gameObject.SetActive(!one);
                one = true;
            }
            if (bustHead == null) Debug.LogWarning("[Face Workshop] The snowman's head has no face to draw on: run Tools > 429 Game > Face Workshop > Check.");
            else bustFeels = FaceReactions.On(bustHead, null);
        }

        private void TurnBust()
        {
            if (bust == null) return;
            bustTurn = Mathf.Lerp(bustTurn, bustWant, 1f - Mathf.Exp(-7f * Time.deltaTime));
            bust.transform.localRotation = Quaternion.Euler(0f, bustTurn + Mathf.Sin(Time.time * 0.8f) * 7f, 0f);
        }

        // A quick hand on its nose: it squashes, like the real one.
        private void Boop()
        {
            if (bustFeels == null || Time.time < nextBoop || fold > 0f) return;
            var at = bustHead.transform.position;
            for (int i = 0; i < Fist.All.Count; i++)
            {
                var fist = Fist.All[i];
                if (fist == null || (fist.Knuckles - at).sqrMagnitude > 0.17f * 0.17f) continue;
                float fast = fist.HandVelocity.magnitude;
                if (fast < 0.7f) continue;
                nextBoop = Time.time + 0.25f;
                bustFeels.Hit(fist.HandVelocity.normalized, Mathf.InverseLerp(0.7f, 5f, fast));
                if (bustJiggle != null) bustJiggle.Hit(1f, fist.gameObject);
                if (settings.Boxer != null) settings.Boxer.PlayHitSound(at, Mathf.Lerp(0.3f, 0.8f, fast / 5f));
                return;
            }
        }

        // ------------------------------------------------------------------------------------------------ the fight

        public PumpkinBoxer.Level FightLevel => (PumpkinBoxer.Level)Mathf.Clamp(level, 0, 2);
        public float FightSize => size switch { 0 => settings.sizes.x, 2 => settings.sizes.z, _ => settings.sizes.y };
        public string FightName => (faceName ?? "SNOWMAN").ToUpperInvariant();
        public string LevelName => LevelNames[Mathf.Clamp(level, 0, 2)];

        /// <summary>The results in front of the player: Rematch, Edit This Face, Back To The Rooftop.</summary>
        public void ShowResults(string words, Vector3 at, Quaternion turn)
        {
            if (results == null) return;
            Say(resultText, words);
            results.transform.SetPositionAndRotation(at, turn);
            On(results, true);
            for (int i = 0; i < pressed.Length; i++) pressed[i] = true;
        }

        public void HideResults() => On(results, false);
    }
}
