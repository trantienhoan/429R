using System.Collections.Generic;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// The drawn faces of the new bugs, in the order of their picture (2 across, 4 down, from the top left).
    /// </summary>
    public enum BugMood { Calm, Attack, Alert, Hurt, Laugh, Dizzy, Dead, Sleepy }

    /// <summary>
    /// Changes a new bug's drawn face with what it's doing (user, 2026-12-25: "faces that can swap to show its status").
    /// The new models (Christmas Setup > 30 New Snow Bugs) wear two materials: their body, and a face patch showing one
    /// of the 8 drawings of a face picture. This picks the drawing. Only looks: it never touches how a bug acts, and a
    /// bug without a face material (every bug on Halloween, the mini bosses) is left alone. Nothing to add to a prefab:
    /// it puts itself on a bug as it appears.
    /// </summary>
    [DisallowMultipleComponent]
    public class BugFace : MonoBehaviour
    {
        // A face material is known by its name (it must hold this).
        private const string FacesName = "_Faces_Mat";
        private const int Across = 2, Down = 4, Moods = Across * Down;
        // A hit shows the hurt face this long; another face stays at least Shortest, so it doesn't flicker; a bug that
        // hasn't noticed the player for Sleepy After seconds dozes off when it stands still.
        private const float HurtSeconds = 0.4f, Shortest = 0.15f, SleepyAfter = 7f;

        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        // Each face material's 8 copies, one per drawing, shared by every bug of its kind.
        private static readonly Dictionary<Material, Material[]> sheets = new();
        private static readonly List<Material> slots = new();

        private struct Part
        {
            public SkinnedMeshRenderer skin;
            public int slot;
            public Material[] sheet;
        }

        private readonly List<Part> parts = new();
        private SpiderBrain brain;
        private float lastHealth, hurtUntil, calmSince, shownAt;

        /// <summary>The face it shows now.</summary>
        public BugMood Shown { get; private set; } = BugMood.Calm;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => sheets.Clear();

        // After SpiderBrain cleared its own Started.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Listen()
        {
            SpiderBrain.Started -= PutOn;
            SpiderBrain.Started += PutOn;
        }

        /// <summary>True for a face material (the body's slots aren't).</summary>
        public static bool IsFaces(Material material) => material != null && material.name.Contains(FacesName);

        private static void PutOn(SpiderBrain bug)
        {
            if (bug == null || bug.TryGetComponent<BugFace>(out _)) return;
            List<Part> found = null;
            // Only the model it shows (the others stay switched off).
            foreach (var skin in bug.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                skin.GetSharedMaterials(slots);
                for (int i = 0; i < slots.Count; i++)
                    if (IsFaces(slots[i])) (found ??= new List<Part>()).Add(new Part { skin = skin, slot = i, sheet = SheetOf(slots[i]) });
            }
            slots.Clear();
            if (found == null) return;
            var face = bug.gameObject.AddComponent<BugFace>();
            face.brain = bug;
            face.parts.AddRange(found);
            face.lastHealth = bug.HealthNow;
            face.calmSince = Time.time;
        }

        private static Material[] SheetOf(Material source)
        {
            if (sheets.TryGetValue(source, out var sheet) && sheet[0] != null) return sheet;
            sheet = new Material[Moods];
            for (int i = 0; i < Moods; i++)
            {
                sheet[i] = new Material(source) { name = source.name + " " + (BugMood)i };
                sheet[i].SetTextureOffset(BaseMapId, OffsetOf((BugMood)i));
            }
            sheets[source] = sheet;
            return sheet;
        }

        /// <summary>
        /// Puts one drawing on a bug's model that has no brain (the one in a spider barrel). Nothing on a model without a
        /// face material (Halloween's spiders).
        /// </summary>
        public static void Wear(SkinnedMeshRenderer skin, BugMood mood)
        {
            if (skin == null) return;
            skin.GetSharedMaterials(slots);
            bool any = false;
            for (int i = 0; i < slots.Count; i++)
            {
                if (!IsFaces(slots[i])) continue;
                Material[] sheet = null;
                foreach (var one in sheets.Values) if (System.Array.IndexOf(one, slots[i]) >= 0) sheet = one;
                slots[i] = (sheet ?? SheetOf(slots[i]))[(int)mood];
                any = true;
            }
            if (any) skin.SetSharedMaterials(slots);
            slots.Clear();
        }

        // The face patch's UVs lie on the first drawing (top left).
        private static Vector2 OffsetOf(BugMood mood) => new((int)mood % Across / (float)Across, -((int)mood / Across) / (float)Down);

        private void LateUpdate()
        {
            if (brain == null) return;
            float now = Time.time, health = brain.HealthNow;
            if (health < lastHealth - 0.001f) hurtUntil = now + HurtSeconds;
            lastHealth = health;

            var mood = brain.Mood;
            if (mood != BugMood.Calm) calmSince = now;
            else if (now - calmSince > SleepyAfter && brain.IsStandingAbout) mood = BugMood.Sleepy;
            if (mood != BugMood.Dead && now < hurtUntil) mood = BugMood.Hurt;

            if (mood == Shown) return;
            if (mood != BugMood.Dead && mood != BugMood.Hurt && now < shownAt + Shortest) return;
            Show(mood);
        }

        private void Show(BugMood mood)
        {
            Shown = mood;
            shownAt = Time.time;
            foreach (var part in parts)
            {
                if (part.skin == null) continue;
                part.skin.GetSharedMaterials(slots);
                if (part.slot >= slots.Count || slots[part.slot] == null) continue;
                var worn = slots[part.slot];
                bool shared = worn == part.sheet[0] || System.Array.IndexOf(part.sheet, worn) >= 0 || sheets.ContainsKey(worn);
                if (shared)
                {
                    slots[part.slot] = part.sheet[(int)mood];
                    part.skin.SetSharedMaterials(slots);
                }
                // A rare bug wears its own darker copies: the drawing changes on its copy.
                else worn.SetTextureOffset(BaseMapId, OffsetOf(mood));
            }
            slots.Clear();
        }
    }
}
