using UnityEngine;

namespace Game.Enemies
{
    /// <summary>What a paper box turns out to be (see Box Roll).</summary>
    public enum BoxKind { Normal, Bomb, Spitter }

    /// <summary>
    /// The one roll a box gets when it appears (user, 2026-12-22): 15% a Box Bomb, 10% a Spitter Box, else a plain box. One
    /// random number decides all of it, so a box is never two things. The chances are in the Inspector: Chance on its Box
    /// Bomb and on its Spitter Box. A box with only a Box Bomb (the Christmas present) rolls as it always did. A box that
    /// may not spit (a paid box's boxes, Keep Box Plain, a thing a Spitter Box spat) is a plain box where the roll says
    /// spitter; its bomb chance stays the same.
    /// </summary>
    public static class BoxRoll
    {
        /// <summary>Test only: every new box that may spit is a Spitter Box.</summary>
        public static bool ForceSpitter { get; set; }

        /// <summary>Test only: every new box is a plain box.</summary>
        public static bool ForceNormal { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ForceSpitter = false;
            ForceNormal = false;
        }

        /// <summary>What this box is. The first one to ask (its Box Bomb or its Spitter Box) rolls; the other gets the same answer.</summary>
        internal static BoxKind KindOf(GameObject box)
        {
            box.TryGetComponent<BoxBomb>(out var bomb);
            box.TryGetComponent<SpitterBox>(out var spitter);
            if (bomb != null && bomb.Rolled.HasValue) return bomb.Rolled.Value;
            if (spitter != null && spitter.Rolled.HasValue) return spitter.Rolled.Value;

            var kind = Roll(bomb, spitter);
            if (bomb != null) bomb.Rolled = kind;
            if (spitter != null) spitter.Rolled = kind;
            return kind;
        }

        private static BoxKind Roll(BoxBomb bomb, SpitterBox spitter)
        {
            bool maySpit = spitter != null && spitter.MaySpit;
            // A box a Spitter Box spat (should one be on its list) is only that: no bomb in it either.
            var box = bomb != null ? (Component)bomb : spitter;
            if (ForceNormal || (box != null && box.TryGetComponent<SpitterProjectile>(out _))) return BoxKind.Normal;
            if (BoxBomb.ForceArm && bomb != null) return BoxKind.Bomb;
            if (ForceSpitter && maySpit) return BoxKind.Spitter;
            return Decide(Random.value, bomb != null ? bomb.Chance : 0f, spitter != null ? spitter.Chance : 0f, maySpit);
        }

        /// <summary>The roll itself: Value (0-1) below the bomb's chance is a bomb, below both together a spitter.</summary>
        public static BoxKind Decide(float value, float bombChance, float spitterChance, bool maySpit)
        {
            if (value < bombChance) return BoxKind.Bomb;
            return maySpit && value < bombChance + spitterChance ? BoxKind.Spitter : BoxKind.Normal;
        }
    }
}
