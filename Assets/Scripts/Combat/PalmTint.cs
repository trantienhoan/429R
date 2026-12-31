using System.Collections.Generic;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// Puts the palm power's colour (Palm Colours) on one glow of the player's: its sparkles and lights here, its boards and
    /// lines by whoever draws them (Now). Only this copy: no shared material is touched, and a green material is evened out
    /// on it (_BaseColor), or it would swallow the red. Call Listen when the glow comes on (the colour is right from its
    /// first frame), Stop when it goes, and Step every frame it shows: true when Now is another colour than before.
    /// </summary>
    public sealed class PalmTint
    {
        private struct Grains
        {
            public ParticleSystem system;
            public ParticleSystemRenderer look;
            public ParticleSystem.MinMaxGradient born;
            public Color stuff;
        }

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static MaterialPropertyBlock block;

        private readonly List<Grains> grains = new();
        private readonly List<KeyValuePair<Light, Color>> lamps = new();
        private PalmLook from, to;
        private float changedAt = -1f;
        private bool listening, dirty;

        /// <summary>The colours now (between two of them for a moment after a change).</summary>
        public PalmLook Now { get; private set; }

        /// <summary>False: switched off, the glow has its own old colours.</summary>
        public bool Coloured { get; private set; }

        public PalmTint(GameObject glow)
        {
            block ??= new MaterialPropertyBlock();
            foreach (var system in glow.GetComponentsInChildren<ParticleSystem>(true))
            {
                system.TryGetComponent(out ParticleSystemRenderer look);
                var stuff = look != null && look.sharedMaterial != null && look.sharedMaterial.HasProperty(BaseColor) ? look.sharedMaterial.GetColor(BaseColor) : Color.white;
                grains.Add(new Grains { system = system, look = look, born = system.main.startColor, stuff = stuff });
            }
            foreach (var lamp in glow.GetComponentsInChildren<Light>(true)) lamps.Add(new KeyValuePair<Light, Color>(lamp, lamp.color));
        }

        public void Listen()
        {
            if (!listening) PalmColours.Changed += Change;
            listening = true;
            changedAt = -1f;
            Coloured = PalmColours.On;
            Now = from = to = PalmColours.Look;
            Wear();
            dirty = true;
        }

        public void Stop()
        {
            if (listening) PalmColours.Changed -= Change;
            listening = false;
        }

        private void Change()
        {
            from = Now;
            to = PalmColours.Look;
            changedAt = Time.unscaledTime;
        }

        public bool Step()
        {
            bool changed = dirty;
            dirty = false;
            if (Coloured != PalmColours.On)
            {
                Listen();
                dirty = false;
                return true;
            }
            if (changedAt < 0f || !Coloured) return changed;
            float k = Mathf.Clamp01((Time.unscaledTime - changedAt) / PalmColourSettings.Instance.fade);
            if (k >= 1f) changedAt = -1f;
            Now = PalmLook.Lerp(from, to, k);
            Wear();
            return true;
        }

        private void Wear()
        {
            foreach (var g in grains)
            {
                if (g.system == null) continue;
                var main = g.system.main;
                main.startColor = !Coloured ? g.born
                    : g.born.mode == ParticleSystemGradientMode.TwoColors ? new ParticleSystem.MinMaxGradient(Instead(g.born.colorMin * g.stuff), Instead(g.born.colorMax * g.stuff))
                    : new ParticleSystem.MinMaxGradient(Instead(g.born.color * g.stuff));
                if (g.look == null) continue;
                g.look.GetPropertyBlock(block);
                block.SetColor(BaseColor, Coloured ? Color.white : g.stuff);
                g.look.SetPropertyBlock(block);
            }
            foreach (var lamp in lamps) if (lamp.Key != null) lamp.Key.color = Coloured ? Instead(lamp.Value) : lamp.Value;
        }

        // The old green and gold become this colour, the paler ones paler, and white stays the white-hot middle. As bright as it was.
        private Color Instead(Color old)
        {
            float top = old.maxColorComponent;
            if (top <= 0f) return old;
            float pure = 1f - Mathf.Min(old.r, Mathf.Min(old.g, old.b)) / top;
            var colour = Color.Lerp(Now.hot, Now.main, pure * 3f) * top;
            colour.a = old.a;
            return colour;
        }
    }
}
