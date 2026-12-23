using System.Collections.Generic;
using Game.Menus;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Clover429
{
    /// <summary>
    /// Dresses one of the game's notices in the Clover Knight look while the game runs: the health and safety warning,
    /// the tutorial notice (pages in front of the player and boards floating above something alike), or the save notice
    /// (the loading screen and the small Saved sign). A bevelled gold rim round deep green enamel takes the place of the
    /// old dark (or wooden) background, a small raised clover sits on the top edge, titles and footers are gold, texts
    /// ivory, and long texts in the readable body font. While a page can't be closed yet (its reading time), a gold bar
    /// fills where the "Pull a trigger" line comes, so an early press isn't a mystery.
    /// It never deletes or moves anything of the notice: the old backgrounds are only made see-through, and the owner
    /// (HealthWarning, TutorialNotice, SaveNotice) still lays out, shows, hides and closes it. Show Clover off brings the
    /// old look back at once. Tools > 429 Game > Clover Knight > Install Notice Skins adds it; it never saves the scene.
    /// </summary>
    [AddComponentMenu("429 Game/Clover Notice Skin")]
    public sealed class CloverNoticeSkin : MonoBehaviour
    {
        public enum Kind
        {
            HealthWarning,
            TutorialNotice,
            SaveNotice,
        }

        [Tooltip("Off = the notice's old look (switch it in Play too).")]
        [SerializeField] private bool showClover = true;
        [Tooltip("Which notice this object owns (the installer sets it).")]
        [SerializeField] private Kind kind;
        [Tooltip("Long texts (the warning, tutorial pages). Empty = left as they are.")]
        [SerializeField] private TMP_FontAsset bodyFont;
        [Tooltip("The gold rim's width, panel units.")]
        [Min(2f)]
        [SerializeField] private float rim = 12f;
        [Tooltip("How far the corners are cut, panel units.")]
        [Min(0f)]
        [SerializeField] private float bevel = 30f;

        private static readonly Color DeepGreen = Hex(0x073A27);
        private static readonly Color Enamel = Hex(0x0B4A33);
        private static readonly Color Gold = Hex(0xFFD34D);
        private static readonly Color GoldDark = Hex(0xA8781A);
        private static readonly Color GoldLight = Hex(0xFFE9A0);
        private static readonly Color Ivory = Hex(0xFFF3D4);
        private static readonly Color EmeraldDark = Hex(0x04301F);
        private static readonly Color Leaf = Hex(0x5CC93B);
        private static readonly Color LeafDark = Hex(0x174F14);
        private static readonly Color LeafLight = Hex(0x9BE878);

        // A bevelled face: its plates, each inset from the panel's edge, and the size its outlines were made for.
        private sealed class Face
        {
            public RectTransform Panel;
            public readonly List<(CloverPlate plate, float inset, float bevel)> Plates = new();
            public Vector2 Size;
            public GameObject Root;
        }

        private readonly List<Face> faces = new();
        // What the skin changed, and how it was (put back when Show Clover goes off).
        private readonly List<(Graphic graphic, Color colour)> colours = new();
        private readonly List<(TMP_Text text, TMP_FontAsset font, Material material)> fonts = new();
        private readonly List<GameObject> made = new();
        private readonly List<Graphic> hidden = new();
        private HealthWarning warning;
        private TutorialNotice tutorial;
        private RectTransform readBar;
        private RectTransform readFill;
        private float readWidth;
        private bool built;
        private bool shown;

        /// <summary>Which notice it dresses.</summary>
        public Kind Notice
        {
            get => kind;
            set => kind = value;
        }

        /// <summary>The Clover look on (true) or the old look (false).</summary>
        public bool ShowClover
        {
            get => showClover;
            set
            {
                showClover = value;
                if (built) Apply(value);
            }
        }

        public TMP_FontAsset BodyFont
        {
            get => bodyFont;
            set => bodyFont = value;
        }

        // Before the owner first shows its panel (the warning measures its text as it comes up, in the body font).
        private void Awake()
        {
            Build();
            Apply(showClover);
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (Application.isPlaying && built && shown != showClover) Apply(showClover);
        }
#endif

        private void OnDestroy()
        {
            foreach (var go in made)
            {
                if (go != null) Destroy(go);
            }
        }

        private void Build()
        {
            if (built) return;
            built = true;
            switch (kind)
            {
                case Kind.HealthWarning:
                {
                    warning = GetComponent<HealthWarning>();
                    var panel = Child(transform, "Health Warning Panel");
                    if (panel == null) return;
                    Hide(panel, "Background");
                    MakeFace(panel, null, true);
                    Tint(panel, "Title", Gold);
                    Tint(panel, "Body", Ivory, true);
                    Tint(panel, "Continue", Gold);
                    MakeReadBar(panel, 52f);
                    break;
                }
                case Kind.TutorialNotice:
                {
                    tutorial = GetComponent<TutorialNotice>();
                    var panel = Child(transform, "Tutorial Notice Panel");
                    if (panel == null) return;
                    // One look for pages in front and boards above something (they were dark navy and wood).
                    Hide(panel, "Background");
                    Hide(panel, "Board Frame");
                    Hide(panel, "Board Wood");
                    MakeFace(panel, null, true);
                    Tint(panel, "Title", Gold);
                    Tint(panel, "Body", Ivory, true);
                    Tint(panel, "Continue", Gold);
                    Tint(panel, "Page", new Color(Gold.r, Gold.g, Gold.b, 0.6f));
                    Tint(panel, "Arrow", Gold);
                    MakeReadBar(panel, 44f);
                    break;
                }
                case Kind.SaveNotice:
                {
                    // Both draw over everything (the headset's fade too): the plates take the icon's overlay material.
                    var loading = Child(transform, "Loading Screen");
                    if (loading != null)
                    {
                        MakeFace(loading, OverlayOf(loading), false);
                        Tint(loading, "Loading", Ivory);
                        Tint(loading, "Reminder", new Color(Ivory.r, Ivory.g, Ivory.b, 0.85f));
                    }
                    var saved = Child(transform, "Saved Sign");
                    if (saved != null)
                    {
                        Hide(saved, "Plate");
                        MakeFace(saved, OverlayOf(saved), false, 0.5f);
                        Tint(saved, "Saved", Ivory);
                    }
                    break;
                }
            }
        }

        private void Apply(bool on)
        {
            shown = on;
            foreach (var go in made)
            {
                if (go != null) go.SetActive(on);
            }
            foreach (var (graphic, colour) in colours)
            {
                if (graphic == null) continue;
                bool isHidden = hidden.Contains(graphic);
                graphic.color = on ? isHidden ? Color.clear : Recolour(graphic, colour) : colour;
            }
            foreach (var (text, font, material) in fonts)
            {
                if (text == null || bodyFont == null) continue;
                text.font = on ? bodyFont : font;
                if (!on) text.fontSharedMaterial = material;
            }
        }

        // The Clover colour the skin gave it (kept beside the old one).
        private readonly Dictionary<Graphic, Color> cloverColours = new();

        private Color Recolour(Graphic graphic, Color old) => cloverColours.TryGetValue(graphic, out var c) ? c : old;

        private void Update()
        {
            if (!shown) return;
            foreach (var face in faces)
            {
                if (face.Panel == null) continue;
                var size = face.Panel.rect.size;
                if (size == face.Size) continue;
                face.Size = size;
                foreach (var (plate, inset, cut) in face.Plates) plate.Points = Bevel(size - 2f * inset * Vector2.one, cut);
            }
            UpdateReadBar();
        }

        // The gold bar under the text while the page can't be closed yet: it fills over the reading time, then gives way
        // to the "Pull a trigger" line.
        private void UpdateReadBar()
        {
            if (readBar == null) return;
            float progress = warning != null ? warning.ReadProgress : tutorial != null ? tutorial.ReadProgress : 1f;
            bool waiting = progress > 0f && progress < 1f;
            if (readBar.gameObject.activeSelf != waiting) readBar.gameObject.SetActive(waiting);
            if (waiting) readFill.sizeDelta = new Vector2(readWidth * progress, readFill.sizeDelta.y);
        }

        // ---------------------------------------------------------------------------------------------- building

        // Shadow, rim (light top edge, dark bottom edge), inner rim and enamel, behind everything else on the panel, and
        // the clover on the top edge. Plates follow the panel's size (the owners resize their panels per page).
        private void MakeFace(RectTransform panel, Material material, bool clover, float scale = 1f)
        {
            var root = new GameObject("Clover Face", typeof(RectTransform));
            root.layer = panel.gameObject.layer;
            var box = (RectTransform)root.transform;
            box.SetParent(panel, false);
            box.SetAsFirstSibling();
            Stretch(box, 0f);
            made.Add(root);

            var face = new Face { Panel = panel, Root = root };
            float r = rim * scale;
            float b = bevel * scale;
            AddPlate(face, box, "Shadow", new Color(0f, 0.04f, 0.02f, 0.45f), 0f, -r * 0.8f, b, material, 0f, -7f * scale);
            AddPlate(face, box, "Rim", Gold, 0.4f, 0f, b, material);
            AddPlate(face, box, "Rim Light", GoldLight, 0.1f, r * 0.35f, b * 0.9f, material, 0f, 2f * scale);
            AddPlate(face, box, "Rim Dark", Hex(0xC8941F), 0.3f, r * 0.35f, b * 0.9f, material, 0f, -2f * scale);
            AddPlate(face, box, "Rim Face", Gold, 0.35f, r * 0.5f, b * 0.85f, material);
            AddPlate(face, box, "Rim Inner", GoldDark, 0.25f, r * 0.85f, b * 0.75f, material);
            AddPlate(face, box, "Enamel", Enamel, 0.35f, r, b * 0.7f, material);
            faces.Add(face);
            if (clover) MakeClover(panel);
        }

        private static void AddPlate(Face face, RectTransform parent, string name, Color c, float shade, float inset, float cut,
            Material material, float x = 0f, float y = 0f)
        {
            var plate = Plate(parent, name, CloverPlate.Shape.Custom, c, shade, material);
            Stretch(plate.rectTransform, inset);
            plate.rectTransform.anchoredPosition += new Vector2(x, y);
            face.Plates.Add((plate, inset, cut));
        }

        // A small raised clover on a round gold-ringed badge, centred on the top edge, mostly above it (the titles sit
        // just under the edge).
        private void MakeClover(RectTransform panel)
        {
            var badge = new GameObject("Clover Badge", typeof(RectTransform));
            badge.layer = panel.gameObject.layer;
            var box = (RectTransform)badge.transform;
            box.SetParent(panel, false);
            box.anchorMin = box.anchorMax = new Vector2(0.5f, 1f);
            box.pivot = new Vector2(0.5f, 0.5f);
            box.sizeDelta = new Vector2(76f, 76f);
            box.anchoredPosition = new Vector2(0f, 22f);
            made.Add(badge);

            Disc(box, "Shadow", new Color(0f, 0.04f, 0.02f, 0.45f), 80f, 0f, -5f);
            Disc(box, "Ring", Gold, 76f, 0f, 0f, 0.35f);
            Disc(box, "Ring Inner", GoldDark, 64f, 0f, -1f, 0.25f);
            Disc(box, "Enamel", DeepGreen, 58f, 0f, -1f, 0.3f);
            var clover = new GameObject("Clover", typeof(RectTransform));
            clover.layer = badge.layer;
            var leaves = (RectTransform)clover.transform;
            leaves.SetParent(box, false);
            leaves.sizeDelta = Vector2.zero;
            leaves.anchoredPosition = new Vector2(0f, 2f);
            var stem = Plate(leaves, "Stem", CloverPlate.Shape.Key, LeafDark, 0f, null);
            stem.rectTransform.sizeDelta = new Vector2(4f, 16f);
            stem.rectTransform.anchoredPosition = new Vector2(3f, -8f);
            stem.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 24f);
            float[] angles = { 90f, 205f, 335f };
            foreach (float a in angles) MakeLeaf(leaves, a, 19f, LeafDark, 1.2f);
            foreach (float a in angles) MakeLeaf(leaves, a, 19f, Leaf, 1f);
            foreach (float a in angles) MakeLeaf(leaves, a, 19f, LeafLight, 0.42f, 0.18f);
        }

        // A heart-shaped leaf, its tip at the clover's middle, pointing at the angle: two discs and a triangle (as on the
        // pause menu's shield).
        private static void MakeLeaf(RectTransform clover, float angle, float size, Color c, float scale, float lift = 0f)
        {
            var go = new GameObject("Leaf", typeof(RectTransform));
            go.layer = clover.gameObject.layer;
            var leaf = (RectTransform)go.transform;
            leaf.SetParent(clover, false);
            leaf.sizeDelta = new Vector2(size, size);
            leaf.pivot = new Vector2(0.5f, 0f);
            leaf.anchoredPosition = Vector2.zero;
            leaf.localRotation = Quaternion.Euler(0f, 0f, angle - 90f);
            float s = size * scale;
            float up = size * lift;
            Disc(leaf, "Lobe", c, 0.56f * s, -0.23f * size, 0.62f * size + up - 0.5f * size);
            Disc(leaf, "Lobe", c, 0.56f * s, 0.23f * size, 0.62f * size + up - 0.5f * size);
            if (lift > 0f) return;
            var point = Plate(leaf, "Point", CloverPlate.Shape.Custom, c, 0f, null);
            point.rectTransform.sizeDelta = new Vector2(size * scale, 0.8f * size * scale);
            point.rectTransform.anchoredPosition = new Vector2(0f, 0.4f * size - 0.5f * size);
            point.Points = new[] { new Vector2(0.02f, 0.78f), new Vector2(0.98f, 0.78f), new Vector2(0.5f, 0f) };
        }

        // A thin dark track with a gold fill, centred where the footer line shows.
        private void MakeReadBar(RectTransform panel, float fromBottom)
        {
            var go = new GameObject("Clover Read Bar", typeof(RectTransform));
            go.layer = panel.gameObject.layer;
            readBar = (RectTransform)go.transform;
            readBar.SetParent(panel, false);
            readBar.anchorMin = readBar.anchorMax = new Vector2(0.5f, 0f);
            readBar.pivot = new Vector2(0.5f, 0.5f);
            readWidth = 300f;
            readBar.sizeDelta = new Vector2(readWidth + 8f, 18f);
            readBar.anchoredPosition = new Vector2(0f, fromBottom);
            made.Add(go);
            var track = Plate(readBar, "Track", CloverPlate.Shape.Key, EmeraldDark, 0.1f, null);
            Stretch(track.rectTransform, 0f);
            var fill = Plate(readBar, "Fill", CloverPlate.Shape.Key, Gold, 0.3f, null);
            readFill = fill.rectTransform;
            readFill.anchorMin = readFill.anchorMax = new Vector2(0f, 0.5f);
            readFill.pivot = new Vector2(0f, 0.5f);
            readFill.sizeDelta = new Vector2(0f, 10f);
            readFill.anchoredPosition = new Vector2(4f, 0f);
            go.SetActive(false);
        }

        // ---------------------------------------------------------------------------------------------- helpers

        private void Hide(RectTransform panel, string name)
        {
            var graphic = Child(panel, name)?.GetComponent<Graphic>();
            if (graphic == null) return;
            colours.Add((graphic, graphic.color));
            hidden.Add(graphic);
        }

        private void Tint(RectTransform panel, string name, Color c, bool body = false)
        {
            var graphic = Child(panel, name)?.GetComponent<Graphic>();
            if (graphic == null) return;
            colours.Add((graphic, graphic.color));
            cloverColours[graphic] = c;
            if (body && bodyFont != null && graphic is TMP_Text text && text.font != bodyFont)
                fonts.Add((text, text.font, text.fontSharedMaterial));
        }

        // The overlay material the canvas's icon draws with (so the plates draw over everything as it does).
        private static Material OverlayOf(RectTransform panel)
        {
            var icon = Child(panel, "Save Icon")?.GetComponent<Graphic>();
            return icon != null ? icon.material : null;
        }

        private static RectTransform Child(Transform parent, string name) => parent.Find(name) as RectTransform;

        private static CloverPlate Disc(RectTransform parent, string name, Color c, float size, float x, float y, float shade = 0f)
        {
            var plate = Plate(parent, name, CloverPlate.Shape.Disc, c, shade, null);
            plate.rectTransform.sizeDelta = new Vector2(size, size);
            plate.rectTransform.anchoredPosition = new Vector2(x, y);
            return plate;
        }

        private static CloverPlate Plate(Transform parent, string name, CloverPlate.Shape shape, Color c, float shade, Material material)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var plate = go.AddComponent<CloverPlate>();
            plate.Kind = shape;
            plate.color = c;
            plate.Shade = shade;
            plate.raycastTarget = false;
            if (material != null) plate.material = material;
            return plate;
        }

        private static void Stretch(RectTransform rect, float inset)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }

        // An eight-sided outline (0..1) with its corners cut by Cut panel units, for a box this size.
        private static Vector2[] Bevel(Vector2 size, float cut)
        {
            float x = size.x > 1f ? Mathf.Clamp(cut / size.x, 0f, 0.45f) : 0.1f;
            float y = size.y > 1f ? Mathf.Clamp(cut / size.y, 0f, 0.45f) : 0.1f;
            return new[]
            {
                new Vector2(0f, 1f - y), new Vector2(x, 1f), new Vector2(1f - x, 1f), new Vector2(1f, 1f - y),
                new Vector2(1f, y), new Vector2(1f - x, 0f), new Vector2(x, 0f), new Vector2(0f, y),
            };
        }

        private static Color Hex(int rgb) => new(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);
    }
}
