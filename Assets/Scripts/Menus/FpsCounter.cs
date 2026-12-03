using TMPro;
using UnityEngine;

namespace Game.Menus
{
    /// <summary>
    /// The frame rate in the corner of the view, switched on and off in the pause menu (user 2026-12-03: "add it in menu a
    /// fps show on and off"). Off for a new player; the choice is kept between sessions (PlayerPrefs "429 Game.ShowFps").
    /// Shows "72 fps" (averaged over a quarter second) and the slowest frame of that time when it was slow ("72 fps  48 ms"),
    /// white when smooth, yellow under 60 fps, red under 45. Rides on the headset camera, top left, drawn over the world
    /// (the damage numbers' overlay look). Makes itself.
    /// </summary>
    public class FpsCounter : MonoBehaviour
    {
        private const string EnabledKey = "429 Game.ShowFps";
        private const string LookMaterial = "Damage Number";
        private const float Every = 0.25f;
        private const float SlowMs = 25f;
        private static readonly Vector3 Spot = new Vector3(-0.24f, 0.19f, 0.8f);

        private static bool? chosen;
        private static FpsCounter instance;

        /// <summary>The player's choice (pause menu), kept between sessions. Off for a new player.</summary>
        public static bool Enabled
        {
            get => chosen ??= PlayerPrefs.GetInt(EnabledKey, 0) != 0;
            set
            {
                if (value == Enabled) return;
                chosen = value;
                PlayerPrefs.SetInt(EnabledKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static string Label() => Enabled ? "FPS: on" : "FPS: off";

        /// <summary>After Reset Progress: read the choice again (back to off).</summary>
        public static void ForgetChoice() => chosen = null;

        /// <summary>For tests: the text shown now ("" when hidden).</summary>
        public static string Shown => instance != null && instance.text != null && instance.text.gameObject.activeSelf ? instance.text.text : "";

        private TextMeshPro text;
        private Material material;
        private Camera eyes;
        private int frames;
        private float since, worstMs;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Make()
        {
            if (instance != null) return;
            var go = new GameObject("FPS Counter") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            instance = go.AddComponent<FpsCounter>();
        }

        private void Update()
        {
            frames++;
            float ms = Time.unscaledDeltaTime * 1000f;
            if (ms > worstMs) worstMs = ms;
            since += Time.unscaledDeltaTime;

            bool want = Enabled;
            if (!want)
            {
                if (text != null && text.gameObject.activeSelf) text.gameObject.SetActive(false);
                return;
            }
            if (!Ready()) return;
            if (!text.gameObject.activeSelf) text.gameObject.SetActive(true);
            if (since < Every) return;

            float fps = frames / since;
            text.text = worstMs > SlowMs ? $"{fps:0} fps  {worstMs:0} ms" : $"{fps:0} fps";
            text.color = fps < 45f ? new Color(1f, 0.35f, 0.3f) : fps < 60f ? new Color(1f, 0.85f, 0.3f) : Color.white;
            frames = 0;
            since = 0f;
            worstMs = 0f;
        }

        // The text on the headset camera (made again if the camera changed, e.g. a scene load).
        private bool Ready()
        {
            var cam = Camera.main;
            if (cam == null) return false;
            if (text != null && eyes == cam) return true;
            eyes = cam;
            if (text == null)
            {
                var go = new GameObject("FPS Text");
                text = go.AddComponent<TextMeshPro>();
                text.font = TMP_Settings.defaultFontAsset;
                if (text.font != null)
                {
                    material = new Material(text.font.material) { name = "FPS Text" };
                    var look = Resources.Load<Material>(LookMaterial);
                    if (look != null) material.shader = look.shader;
                    if (material.HasProperty(ShaderUtilities.ID_OutlineWidth))
                    {
                        material.EnableKeyword("OUTLINE_ON");
                        material.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.25f);
                        material.SetColor(ShaderUtilities.ID_OutlineColor, Color.black);
                    }
                    text.fontSharedMaterial = material;
                }
                text.fontSize = 10f;
                text.alignment = TextAlignmentOptions.TopLeft;
                text.textWrappingMode = TextWrappingModes.NoWrap;
                text.rectTransform.sizeDelta = new Vector2(20f, 3f);
                text.rectTransform.pivot = new Vector2(0f, 1f);
                text.text = "";
            }
            var t = text.transform;
            t.SetParent(cam.transform, false);
            t.localPosition = Spot;
            t.localRotation = Quaternion.identity;
            // Font size 10 is about 1 unit tall: about 2.8 cm at 0.8 m.
            t.localScale = Vector3.one * 0.028f;
            return true;
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
            if (material != null) Destroy(material);
        }
    }
}
