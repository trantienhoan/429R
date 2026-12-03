using UnityEngine;

namespace Game.VFX
{
    /// <summary>
    /// On a hit splash (Enemy_Hit_Splash): colours it for the enemy that was hit, every time it plays (Hit Settings sends
    /// the colour, see Hit Splash Colour). The light parts (named Splat, Flash or Puff) get some white mixed in, the drops
    /// are the colour itself up to a little lighter. Tools > 429 Game > Enemies > Build Enemy Hit Splash adds it.
    /// </summary>
    [DisallowMultipleComponent]
    public class HitSplashTint : MonoBehaviour
    {
        [Tooltip("The light parts (the splat shape, a flash, a puff): how much white is mixed in, from x to y (each " +
                 "particle somewhere in between).")]
        [SerializeField] private Vector2 lightWhite = new(0.15f, 0.5f);
        [Tooltip("The drops: how much white is mixed in, from x to y (0 = the colour itself).")]
        [SerializeField] private Vector2 dropWhite = new(0f, 0.45f);

        private ParticleSystem[] systems;
        private bool[] light;

        private void Awake() => Find();

        private void Find()
        {
            systems = GetComponentsInChildren<ParticleSystem>(true);
            light = new bool[systems.Length];
            for (int i = 0; i < systems.Length; i++)
            {
                string n = systems[i].name;
                light[i] = n == "Splat" || n == "Flash" || n == "Puff";
            }
        }

        /// <summary>Colours the splash (its next particles: call it right after it starts playing).</summary>
        public void Tint(Color colour)
        {
            if (systems == null) Find();
            colour.a = 1f;
            for (int i = 0; i < systems.Length; i++)
            {
                if (systems[i] == null) continue;
                var white = light[i] ? lightWhite : dropWhite;
                var main = systems[i].main;
                main.startColor = new ParticleSystem.MinMaxGradient(Color.Lerp(colour, Color.white, white.x),
                    Color.Lerp(colour, Color.white, white.y));
            }
        }
    }
}
