using System;
using Game.Adventure;
using Game.Inventory;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>The three colours of the palm power, and how much of a grey edge it needs (white on snow).</summary>
    public struct PalmLook
    {
        /// <summary>The glow itself, the white-hot middle, and the lighter second colour.</summary>
        public Color main, hot, light;
        public float edge;

        public static PalmLook Lerp(PalmLook a, PalmLook b, float k) => new PalmLook
        {
            main = Color.Lerp(a.main, b.main, k), hot = Color.Lerp(a.hot, b.hot, k), light = Color.Lerp(a.light, b.light, k),
            edge = Mathf.Lerp(a.edge, b.edge, k)
        };
    }

    /// <summary>
    /// The palm power takes the colour of the sweet eaten most this run, white before the first one
    /// (plan/game/429-Roach-Wings-and-Candy-Power.md, 2026-12-30). A look only: charge, reach and damage know nothing of it.
    /// Both hands have the same one. Palm Tint puts it on a glow. The numbers are Eaten Candies', the colours Palm Colour
    /// Settings'.
    /// </summary>
    public static class PalmColours
    {
        /// <summary>Another sweet is in front now, or another run is on.</summary>
        public static event Action Changed;

        private static int shown;
        private static bool warned;

        public static bool On => PalmColourSettings.Instance != null && PalmColourSettings.Instance.on;

        /// <summary>The sweet whose colour it is (Candy_N), or 0: white.</summary>
        public static int Kind => EatenCandies.Outside ? 0 : AdventureRun.SweetLeader;

        public static PalmLook Look => LookOf(Kind);

        /// <summary>The sparks where the beam hits: its own coloured ones, or these.</summary>
        public static GameObject Splash(GameObject old) => On && PalmColourSettings.Instance.splash != null ? PalmColourSettings.Instance.splash : old;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Changed = null;
            shown = 0;
            warned = false;
        }

        // (After every ResetStatics, or these would be gone again.)
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Listen()
        {
            EatenCandies.Eaten += _ => LookAgain();
            AdventureRun.Reloaded += LookAgain;
        }

        private static void LookAgain()
        {
            int kind = Kind;
            if (kind == shown) return;
            shown = kind;
            Changed?.Invoke();
        }

        /// <summary>The look for one kind of sweet (0: white): the palms' own shade of it, or else one as bright as the old green.</summary>
        public static PalmLook LookOf(int kind)
        {
            var set = PalmColourSettings.Instance;
            if (set == null) return default;
            var main = set.plain;
            bool white = kind == 0;
            if (!white)
            {
                if (set.TryGet(kind, out var colour, out bool own))
                {
                    if (own) main = colour;
                    else
                    {
                        float top = Mathf.Max(0.01f, colour.maxColorComponent);
                        main = new Color(Mathf.Pow(colour.r / top, set.deeper), Mathf.Pow(colour.g / top, set.deeper), Mathf.Pow(colour.b / top, set.deeper));
                    }
                }
                else
                {
                    white = true;
                    if (!warned && Debug.isDebugBuild) Debug.LogWarning($"[Palm Colours] No colour for Candy_{kind}: white. (Set Up Palm Colours fills them.)");
                    warned = true;
                }
            }
            main.a = 1f;
            return new PalmLook
            {
                main = main,
                hot = Color.Lerp(Color.white, main, set.inTheMiddle),
                light = Color.Lerp(main, Color.white, set.lighter),
                edge = white ? 1f : 0f
            };
        }
    }
}
