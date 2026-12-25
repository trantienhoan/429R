using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// The gold seam round a hand's cuff (Hot Hands: one more strong hit makes the hands red), as bright as the time left
    /// for that hit. (Bare hands can't punch, so there it doesn't show.) Only a look.
    /// </summary>
    public sealed class GoldSeam
    {
        private const int Points = 32;

        private readonly HandsFeedbackSettings settings;
        private readonly Fist fist;
        private readonly LineRenderer line;

        public GoldSeam(Fist fist, HandsFeedbackSettings settings)
        {
            this.fist = fist;
            this.settings = settings;
            line = settings.MakeLine("Gold Seam", fist.transform, settings.seamThickness, true);
            line.positionCount = Points;
        }

        /// <summary>Whether it's drawn now (tests).</summary>
        public bool Showing => line != null && line.enabled;

        /// <summary>How bright (0 = off, 1 = full).</summary>
        public void Show(float bright)
        {
            if (line == null) return;
            var glove = fist != null && fist.isActiveAndEnabled && fist.GloveShowing ? fist.Glove : null;
            bool on = bright > 0f && settings.goldSeam && glove != null;
            if (line.enabled != on) line.enabled = on;
            if (!on) return;
            var colour = settings.seamColour;
            colour.a *= Mathf.Clamp01(bright);
            line.startColor = line.endColor = colour;

            var space = line.transform;
            var middle = space.InverseTransformPoint(glove.TransformPoint(settings.gloveSeamAt));
            var across = space.InverseTransformVector(glove.TransformVector(settings.gloveSeamHalf.x, 0f, 0f));
            var up = space.InverseTransformVector(glove.TransformVector(0f, settings.gloveSeamHalf.y, 0f));
            for (int i = 0; i < Points; i++)
            {
                float a = i * 2f * Mathf.PI / Points;
                line.SetPosition(i, middle + across * Mathf.Cos(a) + up * Mathf.Sin(a));
            }
        }
    }
}
