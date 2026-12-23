using System.Collections.Generic;
using UnityEngine;

namespace Game.Dreamland
{
    /// <summary>
    /// Freeform cooking: drop food in, the soup and its bubbles take on the colour of what it's becoming and a little picture of
    /// the dish floats in the steam. Dip a bowl in to scoop. A few bowls and the pot is clear again; new food after a scoop starts
    /// a new dish. There is no timer and no wrong recipe (Dream Recipes).
    /// </summary>
    [DisallowMultipleComponent]
    public class DreamCauldron : MonoBehaviour, IDreamRestore
    {
        public DreamRecipes recipes;
        [Tooltip("The soup's surface: its middle and its tinted disc.")]
        public Transform surface;
        public Renderer soup;
        [Min(0.05f)] public float radius = 0.4f;
        [Tooltip("What sinks this far over or under the surface is in, in metres.")]
        [Min(0.02f)] public float depth = 0.22f;
        [Tooltip("Coloured bubbles.")]
        public ParticleSystem bubbles;
        [Min(0f)] public float bubblesASecond = 5f;
        [Tooltip("The dish's picture in the steam: one child per dish look, the first Tinted of them coloured.")]
        public Transform preview;
        public GameObject[] previews = System.Array.Empty<GameObject>();
        public Renderer[] previewTinted = System.Array.Empty<Renderer>();
        public Color water = new(0.35f, 0.75f, 0.85f);
        [Tooltip("This many bowls, then it's empty.")]
        [Min(1)] public int bowls = 4;
        [Tooltip("The most things in it (the oldest is forgotten).")]
        [Min(2)] public int most = 6;
        public AudioClip[] plops = System.Array.Empty<AudioClip>();
        public AudioClip[] scoops = System.Array.Empty<AudioClip>();
        public AudioClip[] cooked = System.Array.Empty<AudioClip>();

        public DreamRecipes.Dish Cooking { get; private set; }
        public int Inside => pot.Count;
        public int Scooped { get; private set; }

        private readonly List<(string kind, Color colour)> pot = new();
        private Color now, want;
        private float bubbleAt, popAt = -10f;
        private Vector3 previewHome;

        private void Awake()
        {
            now = want = water;
            DreamPaint.Tint(soup, now, 0.25f);
            if (preview != null) previewHome = preview.localPosition;
            Show(-1);
        }

        private bool In(Vector3 at)
        {
            var d = at - surface.position;
            return Mathf.Abs(d.y) < depth && d.x * d.x + d.z * d.z < radius * radius;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            var foods = DreamFood.All;
            for (int i = foods.Count - 1; i >= 0; i--)
            {
                var f = foods[i];
                if (f.staysInHand || f.Toy == null || f.Toy.IsHeld || f.Toy.IsStill || !In(f.Middle)) continue;
                Add(f);
                break;
            }
            if (Cooking != null)
            {
                var all = DreamBowl.All;
                for (int i = 0; i < all.Count; i++)
                    if (all[i].Dish == null && !all[i].Toy.IsStill && In(all[i].Rim)) { Scoop(all[i]); break; }
            }
            var c = Cooking != null && Cooking.rainbow ? DreamPaint.Rainbow() : want;
            if ((Vector4)(now - c) != Vector4.zero)
            {
                now = Color.Lerp(now, c, 1f - Mathf.Exp(-3f * dt));
                DreamPaint.Tint(soup, now, 0.25f);
            }
            bubbleAt += dt * bubblesASecond * (Cooking != null ? 2f : 1f);
            for (; bubbleAt >= 1f; bubbleAt -= 1f) Bubble(1);
            if (preview == null || !preview.gameObject.activeSelf) return;
            float t = Mathf.Clamp01((Time.time - popAt) / 0.35f);
            preview.localScale = Vector3.one * (t < 1f ? Mathf.Sin(t * Mathf.PI * 0.5f) * (1f + 0.35f * (1f - t)) : 1f);
            preview.localPosition = previewHome + Vector3.up * (0.03f * Mathf.Sin(Time.time * 1.7f));
            preview.Rotate(0f, 40f * dt, 0f, Space.Self);
        }

        private void Bubble(int n)
        {
            if (bubbles == null) return;
            var c = Cooking != null && Cooking.rainbow ? DreamPaint.Rainbow(Random.value) : now;
            bubbles.Emit(new ParticleSystem.EmitParams { startColor = Color.Lerp(c, Color.white, 0.25f), applyShapeToPosition = true }, n);
        }

        private void Add(DreamFood food)
        {
            if (food.dish) { pot.Clear(); }              // leftovers back in: they start it over
            else if (Scooped > 0) pot.Clear();           // after a scoop: a new dish
            Scooped = 0;
            pot.Add((food.dish ? "leftovers" : food.kind, food.colour));
            if (pot.Count > most) pot.RemoveAt(0);
            DreamSound.Play(plops, surface.position, 0.6f, new Vector2(0.9f, 1.15f));
            food.Use();
            Cooking = recipes.Find(pot);
            want = Cooking.colour;
            if (Cooking == recipes.mystery)
            {
                // What's in it, mixed (a bit murky).
                var mix = Color.black;
                foreach (var p in pot) mix += p.colour / pot.Count;
                want = Color.Lerp(mix, new Color(0.45f, 0.4f, 0.25f), 0.3f);
                want.a = 1f;
            }
            Bubble(8);
            popAt = Time.time;
            Show(Cooking.look);
            if (pot.Count > 1) DreamSound.Play(cooked, surface.position, 0.35f, new Vector2(1f, 1.1f));
        }

        private void Show(int look)
        {
            if (preview == null) return;
            preview.gameObject.SetActive(look >= 0);
            for (int i = 0; i < previews.Length; i++) previews[i].SetActive(i == look);
            if (look >= 0 && look < previewTinted.Length) DreamPaint.Tint(previewTinted[look], want, 0.3f);
        }

        private void Scoop(DreamBowl bowl)
        {
            bowl.Fill(Cooking, want);
            Scooped++;
            DreamSound.Play(scoops, surface.position, 0.6f, new Vector2(0.95f, 1.1f));
            Bubble(4);
            if (Scooped >= bowls) Restore();
        }

        /// <summary>Clear water again.</summary>
        public void Restore()
        {
            pot.Clear();
            Cooking = null;
            Scooped = 0;
            want = water;
            Show(-1);
        }
    }
}
