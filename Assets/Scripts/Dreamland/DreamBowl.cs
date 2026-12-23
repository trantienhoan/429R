using System.Collections.Generic;
using UnityEngine;

namespace Game.Dreamland
{
    /// <summary>
    /// A bowl: dipped into the cauldron it's full of what's cooking, then it's food (a dish) for a friend, the player or the
    /// fire. Empty again it goes back to the stack.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DreamToy), typeof(DreamFood))]
    public class DreamBowl : MonoBehaviour
    {
        public static readonly List<DreamBowl> All = new();

        [Tooltip("What's in it, one per dish look (children, off).")]
        public GameObject[] looks = System.Array.Empty<GameObject>();
        [Tooltip("Of each look, what takes the dish's colour (empty = its own colours).")]
        public Renderer[] tinted = System.Array.Empty<Renderer>();
        [Tooltip("Carried about, the dish wobbles and makes its sound now and then, in seconds.")]
        public Vector2 soundEvery = new(2.5f, 5f);

        public DreamRecipes.Dish Dish { get; private set; }
        public DreamToy Toy { get; private set; }
        public Vector3 Rim => transform.position;

        private DreamFood food;
        private float nextSound, wobble, wobbleSpeed;
        private Vector3 lastAt, lookSize;
        private GameObject look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => All.Clear();

        private void Awake()
        {
            Toy = GetComponent<DreamToy>();
            food = GetComponent<DreamFood>();
        }

        private void OnEnable()
        {
            All.Add(this);
            Empty();
        }

        private void OnDisable() => All.Remove(this);

        private void Empty()
        {
            Dish = null;
            food.enabled = false;
            if (look != null) look.transform.localScale = lookSize;
            look = null;
            foreach (var l in looks) if (l != null) l.SetActive(false);
        }

        public void Fill(DreamRecipes.Dish dish, Color colour)
        {
            Empty();
            Dish = dish;
            food.kind = dish.name;
            food.colour = colour;
            food.rainbow = dish.rainbow;
            food.dish = true;
            food.enabled = true;
            if (looks.Length > 0)
            {
                int i = Mathf.Min(dish.look, looks.Length - 1);
                look = looks[i];
                look.SetActive(true);
                lookSize = look.transform.localScale;
                if (i < tinted.Length) DreamPaint.Tint(tinted[i], colour, 0.2f);
            }
            wobbleSpeed = 3f;
            nextSound = Time.time + Random.Range(0.4f, 0.9f);
            lastAt = transform.position;
        }

        private void Update()
        {
            if (Dish == null || look == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            // Jelly: it wobbles with how it's moved.
            var at = transform.position;
            wobbleSpeed += Mathf.Clamp((at - lastAt).magnitude * 3f, 0f, 0.4f);
            lastAt = at;
            for (float left = Mathf.Min(dt, 0.1f); left > 0f; left -= 0.012f)
            {
                float s = Mathf.Min(0.012f, left);
                wobbleSpeed += (-wobble * 260f - wobbleSpeed * 5f) * s;
                wobble = Mathf.Clamp(wobble + wobbleSpeed * s, -0.3f, 0.3f);
            }
            look.transform.localScale = Vector3.Scale(lookSize, new Vector3(1f - wobble * 0.5f, 1f + wobble, 1f - wobble * 0.5f));
            if (Dish.sounds.Length == 0 || Time.time < nextSound || !Toy.IsHeld) return;
            nextSound = Time.time + Random.Range(soundEvery.x, soundEvery.y);
            wobbleSpeed += 2.5f;
            DreamSound.Play(Dish.sounds, at, 0.45f, new Vector2(1.4f, 1.7f));
        }
    }
}
