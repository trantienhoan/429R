using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Runner
{
    /// <summary>
    /// The back road's sky (Back Road Look 1 and 2): while Tick is asked for it, the Skydome's renderers are hidden and
    /// the fog's colour blends to the road's night blue; when it isn't (or on Release), the fog blends back and the
    /// dome shows again. Never fights: if something else sets the fog colour meanwhile, it lets the fog go.
    /// </summary>
    public class RunnerSky
    {
        private readonly List<Renderer> hidden = new();
        private bool owning, fogOwned;
        private float k;
        private Color fogWas, lastSet;

        /// <summary>For tests: how far the fog has gone to its road colour (0 to 1), and how many dome parts are hidden.</summary>
        public float Blend => k;
        public int HiddenParts => hidden.Count;

        public void Tick(bool want, float dt)
        {
            var look = BackRoadLook.Instance;
            bool any = look != null && (look.OpenSky || look.TintFog);
            if (!any)
            {
                if (owning) Release();
                return;
            }
            if (want && !owning)
            {
                owning = true;
                k = 0f;
                fogOwned = look.TintFog;
                fogWas = RenderSettings.fogColor;
                lastSet = fogWas;
                if (look.OpenSky) HideDome(look.DomeName);
            }
            if (!owning) return;
            // Something else changed the fog (a new stage's sky): it's theirs now.
            if (fogOwned && RenderSettings.fogColor != lastSet) fogOwned = false;
            k = Mathf.MoveTowards(k, want ? 1f : 0f, dt / Mathf.Max(0.05f, look.FogSeconds));
            if (fogOwned)
            {
                float u = k * k * (3f - 2f * k);
                lastSet = Color.Lerp(fogWas, look.FogColour, u);
                RenderSettings.fogColor = lastSet;
            }
            if (!want) ShowDome();
            if (!want && k <= 0f) Release();
        }

        /// <summary>All back as it was, at once (the run is over, the rooftop goes).</summary>
        public void Release()
        {
            if (fogOwned && RenderSettings.fogColor == lastSet) RenderSettings.fogColor = fogWas;
            fogOwned = false;
            ShowDome();
            owning = false;
            k = 0f;
        }

        private void HideDome(string name)
        {
            if (string.IsNullOrEmpty(name)) return;
            var scene = SceneManager.GetActiveScene();
            foreach (var root in scene.GetRootGameObjects()) Look(root.transform, name, 0);
        }

        // The dome sits near the top (under CurrentlySpawnedStuffs): only the first few levels are looked through.
        private void Look(Transform t, string name, int depth)
        {
            if (t.name.StartsWith(name))
            {
                Hide(t);
                return;
            }
            if (depth >= 3) return;
            foreach (Transform child in t) Look(child, name, depth + 1);
        }

        private void Hide(Transform dome)
        {
            foreach (var r in dome.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled) continue;
                r.enabled = false;
                hidden.Add(r);
            }
        }

        private void ShowDome()
        {
            foreach (var r in hidden)
                if (r != null) r.enabled = true;
            hidden.Clear();
        }
    }
}
