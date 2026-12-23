using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Dreamland
{
    /// <summary>One sky over the island: its light, haze and sky material (Dream Weather on the island holds the list).</summary>
    [System.Serializable]
    public class DreamSky
    {
        public string name = "Moonlight";
        public Material skybox;
        public Color ambient = new(0.42f, 0.42f, 0.62f);
        public Color fog = new(0.32f, 0.31f, 0.52f);
        public float fogFrom = 30f;
        public float fogTo = 125f;
        public Color moon = new(0.75f, 0.82f, 1f);
        public float moonPower = 0.7f;
        public Color cloudLow = new(0.5f, 0.45f, 0.72f);
        public Color cloudHigh = new(0.93f, 0.92f, 1f);
        [Tooltip("Gentle snow (its own few flakes round the player).")]
        public bool snow;
        [Range(0f, 1f)] public float stars = 0.6f;
        [Tooltip("The dial's glow for this sky.")]
        public Color dial = new(0.7f, 0.8f, 1f);
    }

    /// <summary>
    /// The scene's light, fog, sky and the head's far plane during a visit; Give Back puts back exactly what was there before.
    /// (As the Ball Valley does its own look.)
    /// </summary>
    public class DreamLook
    {
        private struct Look
        {
            public bool fog;
            public Color fogColor, ambient, sky, equator, ground;
            public FogMode fogMode;
            public float fogFrom, fogTo, density, intensity, reflections;
            public AmbientMode mode;
            public SphericalHarmonicsL2 probe;
            public Material skybox;
            public Light sun;

            public static Look Now() => new()
            {
                fog = RenderSettings.fog, fogColor = RenderSettings.fogColor, fogMode = RenderSettings.fogMode,
                fogFrom = RenderSettings.fogStartDistance, fogTo = RenderSettings.fogEndDistance, density = RenderSettings.fogDensity,
                mode = RenderSettings.ambientMode, ambient = RenderSettings.ambientLight, sky = RenderSettings.ambientSkyColor,
                equator = RenderSettings.ambientEquatorColor, ground = RenderSettings.ambientGroundColor,
                intensity = RenderSettings.ambientIntensity, reflections = RenderSettings.reflectionIntensity,
                probe = RenderSettings.ambientProbe, skybox = RenderSettings.skybox, sun = RenderSettings.sun,
            };

            public readonly void Apply()
            {
                RenderSettings.fog = fog; RenderSettings.fogColor = fogColor; RenderSettings.fogMode = fogMode;
                RenderSettings.fogStartDistance = fogFrom; RenderSettings.fogEndDistance = fogTo; RenderSettings.fogDensity = density;
                RenderSettings.ambientMode = mode; RenderSettings.ambientSkyColor = sky; RenderSettings.ambientEquatorColor = equator;
                RenderSettings.ambientGroundColor = ground; RenderSettings.ambientLight = ambient;
                RenderSettings.ambientIntensity = intensity; RenderSettings.reflectionIntensity = reflections;
                RenderSettings.ambientProbe = probe; RenderSettings.skybox = skybox; RenderSettings.sun = sun;
            }
        }

        private Look was;
        private bool taken;
        private Camera cam;
        private float farWas, farNow;
        private Color fog, ambient;
        private float fogFrom, fogTo;
        private Material skybox;

        public bool Taken => taken;

        public void Take(float far)
        {
            if (taken) return;
            taken = true;
            was = Look.Now();
            cam = Camera.main;
            farNow = far;
            if (cam != null)
            {
                farWas = cam.farClipPlane;
                cam.farClipPlane = Mathf.Max(farWas, far);
            }
            fog = was.fogColor; fogFrom = was.fogFrom; fogTo = was.fogTo; ambient = was.ambient; skybox = was.skybox;
        }

        /// <summary>The sky as it is now, on its way from one to the next (Dream Weather sends it).</summary>
        public void Show(Color fogColour, float from, float to, Color ambientColour, Material sky)
        {
            if (!taken) return;
            fog = fogColour; fogFrom = from; fogTo = to; ambient = ambientColour;
            if (sky != null) skybox = sky;
            Set();
        }

        private void Set()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = fog;
            RenderSettings.fogStartDistance = fogFrom;
            RenderSettings.fogEndDistance = fogTo;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = ambient;
            var sh = new SphericalHarmonicsL2();
            sh.AddAmbientLight(ambient);
            RenderSettings.ambientProbe = sh;
            RenderSettings.skybox = skybox;
        }

        /// <summary>Something of the game changed the look meanwhile: the island's again (what it set isn't kept).</summary>
        public void Keep()
        {
            if (!taken) return;
            if (RenderSettings.fogColor != fog || RenderSettings.ambientLight != ambient || RenderSettings.skybox != skybox || !RenderSettings.fog) Set();
            if (cam != null && cam.farClipPlane < farNow) cam.farClipPlane = farNow;
        }

        public void GiveBack()
        {
            if (!taken) return;
            taken = false;
            was.Apply();
            if (cam != null && farWas > 0f) cam.farClipPlane = farWas;
            cam = null;
        }

        /// <summary>The scene is going: nothing to put back into it.</summary>
        public void Forget() => taken = false;
    }
}
