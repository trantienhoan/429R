using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Dreamland
{
    /// <summary>
    /// What the cauldron makes of what's in it (Assets/Resources/Dreamland/Dream Recipes.asset): add rows freely. A row fits when
    /// the pot holds exactly its kinds, in any number and order; what fits no row is the mystery stew. Nothing ever fails.
    /// </summary>
    [CreateAssetMenu(menuName = "429 Game/Dreamland Recipes", fileName = "Dream Recipes")]
    public class DreamRecipes : ScriptableObject
    {
        [Serializable]
        public class Dish
        {
            public string name = "Dish";
            [Tooltip("The kinds it needs (Dream Food > Kind): candy, pumpkin, berries, marshmallow...")]
            public string[] needs = Array.Empty<string>();
            [Tooltip("At least this many different colours among them (mixed candies: 2).")]
            [Min(1)] public int colours = 1;
            [Tooltip("The soup, the bubbles and what a slime turns. Mystery stew mixes its own.")]
            public Color colour = Color.white;
            public bool rainbow;
            [Tooltip("Which look in the bowl (Dream Bowl > Looks).")]
            [Min(0)] public int look;
            [Tooltip("What it sounds like when it's scooped and carried about.")]
            public AudioClip[] sounds = Array.Empty<AudioClip>();
        }

        public Dish[] dishes = Array.Empty<Dish>();
        [Tooltip("Everything else.")]
        public Dish mystery = new() { name = "Mystery Stew", look = 3 };

        /// <summary>The dish these make.</summary>
        public Dish Find(List<(string kind, Color colour)> pot)
        {
            foreach (var d in dishes)
            {
                bool fits = d.needs.Length > 0 && Colours(pot) >= d.colours;
                foreach (var n in d.needs) fits &= pot.Exists(p => p.kind == n);
                foreach (var p in pot) fits &= Array.IndexOf(d.needs, p.kind) >= 0;
                if (fits) return d;
            }
            return mystery;
        }

        private static int Colours(List<(string kind, Color colour)> pot)
        {
            int n = 0;
            for (int i = 0; i < pot.Count; i++)
            {
                bool seen = false;
                for (int k = 0; k < i; k++) seen |= ((Vector4)(pot[k].colour - pot[i].colour)).sqrMagnitude < 0.01f;
                if (!seen) n++;
            }
            return n;
        }
    }
}
