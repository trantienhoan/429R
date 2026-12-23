using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.FaceWorkshop
{
    /// <summary>What a button of the painting booth does (Value says which one).</summary>
    public enum FaceAction
    {
        None,
        // The drawing page
        Ink = 1, Pen, Eraser, Undo, Redo, Clear, Mirror, Guide, Save, SaveNew,
        // The other pages
        ToStickers = 20, ToPhotos, ToGallery, ToDrawing,
        // The gallery
        Face = 30, Page, New, Edit, Favourite, Wear, Pick, NewName, Copy, Delete, Mode, StockOnly,
        // Stickers and photos
        Sticker = 50, Photo, PhotoPage, Refresh, OpenFolder, Bigger, Smaller, TurnLeft, TurnRight, Flip, Wider, Narrower, Oval, NoWhite, Stamp, Cancel,
        // The snowman beside the board, and the fight
        BustLeft = 70, BustRight, Size, Level, Fight, CalmFace,
        // Questions and results
        Yes = 90, No, Rematch, EditFace, Leave,
    }

    /// <summary>
    /// One button of the booth: pointed at and clicked like every menu of the game, or poked with a fingertip, a fist or a pen
    /// (Face Booth looks for pokes). The booth listens to all of its buttons; what one does is only its Action and Value.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Button))]
    public class FaceButton : MonoBehaviour
    {
        public FaceAction action;
        public int value;
        [Tooltip("Coloured with On while it's the chosen one.")]
        public Graphic fill;
        public TMP_Text label;
        [Tooltip("A picture on it (a face, a sticker).")]
        public RawImage picture;
        [Tooltip("Shown while it's the chosen one.")]
        public GameObject mark;
        public Color off = new(0.16f, 0.2f, 0.32f, 1f);
        public Color on = new(1f, 0.62f, 0.12f, 1f);

        private Button button;
        private FaceBooth booth;
        private bool chosen;

        public RectTransform Rect => (RectTransform)transform;

        public bool Chosen
        {
            get => chosen;
            set
            {
                chosen = value;
                if (fill != null) fill.color = value ? on : off;
                if (mark != null && mark.activeSelf != value) mark.SetActive(value);
            }
        }

        public bool Usable
        {
            get => Button.interactable;
            set { if (Button.interactable != value) Button.interactable = value; }
        }

        private Button Button => button != null ? button : button = GetComponent<Button>();

        public void Say(string words)
        {
            if (label != null && label.text != words) label.text = words;
        }

        private void Awake()
        {
            booth = GetComponentInParent<FaceBooth>(true);
            Button.onClick.AddListener(Click);
        }

        /// <summary>Pressed: by the ray's click or a poke.</summary>
        public void Click()
        {
            if (!Usable || !isActiveAndEnabled) return;
            if (booth == null) booth = GetComponentInParent<FaceBooth>(true);
            if (booth != null) booth.Press(this);
        }
    }
}
