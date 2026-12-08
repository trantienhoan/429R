using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Themes
{
    /// <summary>
    /// One seasonal look (user, 2026-12-07: a Christmas event now, other themes later, and Halloween must come back). A
    /// list of swaps, each one value on a prefab part or an asset, with its Halloween value and its theme value. Tools >
    /// 429 Game > Theme > Christmas writes the theme values into the prefabs and assets; Theme > Halloween writes the
    /// Halloween values back (and takes back an override the prefab didn't have before). Nothing is renamed and no prefab
    /// is copied: FSMs and code find things by name, and every reference to a prefab stays as it is.
    ///
    /// Map per prefab, not per model file: pumpkin_1.fbx is a snowball on Pumpkin_On_Tree and on the Pumpkin Man, but
    /// the Pumpkin Man's comes from another menu. The rows are made by the theme's setup menus (they record the Halloween value the first time); they can be
    /// read and fixed by hand in the Inspector.
    /// </summary>
    [CreateAssetMenu(menuName = "429/Theme Pack", fileName = "Theme Pack")]
    public class ThemePack : ScriptableObject
    {
        [Tooltip("The theme's name, as the Theme menu and ThemeState show it.")]
        public string themeName = "Christmas";

        [Tooltip("Every value this theme changes.")]
        public List<ThemeSwap> swaps = new();
    }

    public enum ThemeValueKind { Object, Color, Float, Active }

    /// <summary>
    /// One value. On a prefab: the component (by type name; "GameObject" for the part's own on/off) on the part at Path
    /// (from the root, "" = the root), and its serialized property (m_Mesh, m_Materials.Array.data[0] ...). On a material:
    /// a shader property (_BaseMap, _EmissionColor ...). On any other asset (a settings asset): a serialized property.
    /// </summary>
    [Serializable]
    public class ThemeSwap
    {
        [Tooltip("A prefab, a material or another asset.")]
        public Object asset;
        [Tooltip("Prefab only: the part, from the root (\"\" = the root).")]
        public string path = "";
        [Tooltip("Prefab only: the component's type name, or GameObject for the part's own on/off.")]
        public string component = "";
        [Tooltip("The serialized property (a shader property on a material).")]
        public string property = "";
        public ThemeValueKind kind;

        [Header("Halloween")]
        public Object halloweenObject;
        public Color halloweenColor;
        public float halloweenFloat;
        [Tooltip("The Halloween value was an override of a nested prefab or a model: going back takes the override away.")]
        public bool halloweenWasOverride;

        [Header("Theme")]
        public Object themeObject;
        public Color themeColor;
        public float themeFloat;

        [Tooltip("What this row is for (shown in reports).")]
        public string note = "";

        /// <summary>True when the row says where it goes (asset, property and, on a prefab, a component).</summary>
        public bool IsComplete => asset != null && !string.IsNullOrEmpty(property) &&
                                  (!(asset is GameObject) || !string.IsNullOrEmpty(component));

        /// <summary>True when the theme value is set (an empty theme object = not made yet: the row is skipped).</summary>
        public bool HasThemeValue => kind != ThemeValueKind.Object || themeObject != null;

        public string Label => (asset != null ? asset.name : "(none)") +
                               (string.IsNullOrEmpty(path) ? "" : "/" + path) +
                               (string.IsNullOrEmpty(component) ? "" : " " + component) + " " + property;
    }
}
