using Game.Themes;
using UnityEngine;

namespace Game.Bowling
{
    /// <summary>
    /// The winter sports' own models in the season's colours: made of snow at Christmas, of pumpkin otherwise. The same meshes and
    /// colour chart, only the chart is another one.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SeasonPaint : MonoBehaviour
    {
        [SerializeField] private Material snow, pumpkin;

        private void Awake()
        {
            foreach (var look in GetComponentsInChildren<Renderer>(true)) Paint(look);
        }

        /// <summary>In the season's colours (also a copy that only shows the model, on a card).</summary>
        public void Paint(Renderer look)
        {
            if (snow == null || pumpkin == null || ThemeState.Is(ThemeState.Christmas)) return;
            if (look.sharedMaterial == snow) look.sharedMaterial = pumpkin;
        }
    }
}
