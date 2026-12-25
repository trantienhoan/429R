using Game.Enemies;
using UnityEngine;

namespace Game.Dreamland
{
    /// <summary>
    /// The paint slime: a hand with paint on it (Dream Paint) turns it that colour, a dish or candy turns it the food's, rainbow
    /// soup all of them. A rocket's tip dipped into it takes that colour along. Caught asleep in the clouds, it sleeps until petted.
    /// </summary>
    public class DreamPaintSlime : DreamFriend
    {
        [Header("Paint")]
        public Renderer[] coat = System.Array.Empty<Renderer>();
        public Color colour = new(0.45f, 0.9f, 0.55f);
        [Min(0.05f)] public float turnSeconds = 0.5f;
        [Tooltip("What a rocket is dipped in (on its body).")]
        public DreamPaintPot pot;
        public ParticleSystem splash;
        public AudioClip[] paintSounds = System.Array.Empty<AudioClip>();

        [Header("Asleep (the one from the clouds)")]
        public bool asleep;
        [Tooltip("Shown awake, and shown asleep.")]
        public GameObject openEyes, shutEyes;
        public AudioClip[] snores = System.Array.Empty<AudioClip>();
        [Min(0.5f)] public float snoreEvery = 3.2f;

        public bool Rainbow { get; private set; }
        public Color Colour => Rainbow ? DreamPaint.Rainbow() : colour;
        public int Painted { get; private set; }

        private Color now;
        private float nextSnore;

        protected override void Awake()
        {
            base.Awake();
            now = colour;
            face = Drawn();
            Show();
            Eyes();
        }

        // The new model (user, 2026-12-25) has its eyes and mouth in its paint: its body takes the slimes' own material, the one
        // its old eyes wore. Null on the old model.
        private SlimeFace face;
        private SlimeFace Drawn()
        {
            if (coat.Length == 0 || !SlimeFace.HasFace(coat[0]) || openEyes == null) return null;
            var eye = openEyes.GetComponentInChildren<Renderer>(true);
            if (eye == null || eye.sharedMaterial == null) return null;
            foreach (var r in coat) r.sharedMaterial = eye.sharedMaterial;
            return SlimeFace.Of(this);
        }

        private void Eyes()
        {
            if (openEyes != null) openEyes.SetActive(!asleep && face == null);
            if (shutEyes != null) shutEyes.SetActive(asleep && face == null);
            face?.Show(asleep ? SlimeFeeling.Blink : SlimeFeeling.Calm);
            eats = !asleep;
        }

        private void LateUpdate() => Skin();
        internal override void Carried() => Skin();

        // Its colour, its snores, painted hands on it.
        private void Skin()
        {
            face?.Tick(asleep ? SlimeFeeling.Blink : SlimeFeeling.Calm);
            if (Rainbow || (Vector4)(now - colour) != Vector4.zero)
            {
                now = Color.Lerp(now, Colour, 1f - Mathf.Exp(-Time.deltaTime / turnSeconds * 3f));
                if (!Rainbow && ((Vector4)(now - colour)).sqrMagnitude < 0.0001f) now = colour;
                Show();
            }
            if (asleep)
            {
                if (Time.time < nextSnore) return;
                nextSnore = Time.time + snoreEvery;
                DreamSound.Play(snores, Middle, volume * 0.6f, new Vector2(1.1f, 1.2f));
                return;
            }
            float reach = radius * Grown + 0.12f;
            for (int i = 0; i < DreamHands.Count; i++)
            {
                var hand = DreamHands.Get(i);
                if (hand == null || (DreamHands.At(hand) - Middle).sqrMagnitude > reach * reach) continue;
                if (DreamPaint.Of(hand, out var c) && (Rainbow || (Vector4)(c - colour) != Vector4.zero)) Paint(c, false);
            }
        }

        private void Show()
        {
            for (int i = 0; i < coat.Length; i++) DreamPaint.Tint(coat[i], now, 0.18f);
        }

        public void Paint(Color c, bool rainbow)
        {
            colour = c;
            Rainbow = rainbow;
            Painted++;
            if (pot != null) { pot.colour = c; pot.rainbow = rainbow; }
            Joy(1f);
            face?.Hold(SlimeFeeling.Laugh, 1.4f);
            DreamSound.Play(paintSounds, Middle, volume, pitch);
            if (splash == null) return;
            for (int i = 0; i < 12; i++)
                splash.Emit(new ParticleSystem.EmitParams { startColor = rainbow ? Color.HSVToRGB(i / 12f, 0.7f, 1f) : Color.Lerp(c, Color.white, Random.Range(0f, 0.3f)), applyShapeToPosition = true }, 1);
        }

        public void Wake()
        {
            if (!asleep) return;
            asleep = false;
            Eyes();
            Joy(1.4f);
            face?.Hold(SlimeFeeling.Alert, 0.7f);
        }

        protected override void OnPetted(Game.Combat.Fist hand)
        {
            face?.Hold(SlimeFeeling.Laugh, 1.4f);
            Wake();
        }
        protected override void OnFed(string kind, Color c, bool dish) => Paint(LastWasRainbow ? Color.white : c, LastWasRainbow);

        protected override void Think(float dt)
        {
            if (!asleep) base.Think(dt);
        }
    }
}
