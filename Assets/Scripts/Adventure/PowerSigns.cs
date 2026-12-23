using System.Collections.Generic;
using UnityEngine;

namespace Game.Adventure
{
    /// <summary>
    /// A small white sign for each magic candy (Run Powers' ids), for its card: a bolt, a snowflake, two arrow heads, a
    /// bubble, a magnet, a heart. So the six are told apart by shape too, not only by colour. Drawn once in code when first
    /// asked for.
    /// </summary>
    public static class PowerSigns
    {
        private const int Size = 96;
        private static readonly Dictionary<string, Sprite> made = new();

        private static readonly Vector2[] BoltShape =
            { new(0.2f, 0.95f), new(-0.55f, -0.12f), new(-0.05f, -0.12f), new(-0.2f, -0.95f), new(0.55f, 0.18f), new(0.05f, 0.18f) };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => made.Clear();

        /// <summary>The power's sign, or null for an unknown id.</summary>
        public static Sprite Of(string id)
        {
            if (string.IsNullOrEmpty(id) || System.Array.IndexOf(RunPowers.All, id) < 0) return null;
            if (made.TryGetValue(id, out var sign) && sign != null) return sign;
            var t = new Texture2D(Size, Size, TextureFormat.RGBA32, true) { name = "Power Sign " + id, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    // -1 to 1 across, up is up; how far outside the shape, in pixels, makes its soft edge.
                    var p = new Vector2((x + 0.5f) / Size * 2f - 1f, (y + 0.5f) / Size * 2f - 1f) * 1.05f;
                    float outside = Outside(id, p) * Size * 0.5f;
                    px[y * Size + x] = new Color32(255, 255, 255, (byte)(255f * Mathf.Clamp01(0.5f - outside)));
                }
            t.SetPixels32(px);
            t.Apply(true, true);
            made[id] = sign = Sprite.Create(t, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f), Size);
            return sign;
        }

        // How far the point is outside the sign (below 0: in it).
        private static float Outside(string id, Vector2 p)
        {
            switch (id)
            {
                case RunPowers.Chain: return Polygon(p, BoltShape);
                case RunPowers.Freeze:
                {
                    // One arm with its two twigs, six times round.
                    float turn = Mathf.Repeat(Mathf.Atan2(p.y, p.x) + Mathf.PI / 6f + Mathf.PI / 3f, Mathf.PI / 3f) - Mathf.PI / 6f;
                    var q = new Vector2(Mathf.Cos(turn), Mathf.Abs(Mathf.Sin(turn))) * p.magnitude;
                    return Mathf.Min(Line(q, Vector2.zero, new Vector2(0.88f, 0f)), Line(q, new Vector2(0.48f, 0f), new Vector2(0.72f, 0.26f))) - 0.075f;
                }
                case RunPowers.Push:
                {
                    var q = new Vector2(p.x, Mathf.Abs(p.y));
                    return Mathf.Min(Line(q, new Vector2(-0.65f, 0.68f), new Vector2(-0.02f, 0f)), Line(q, new Vector2(0.05f, 0.68f), new Vector2(0.68f, 0f))) - 0.14f;
                }
                case RunPowers.Bubble:
                    return Mathf.Min(Mathf.Abs(p.magnitude - 0.78f) - 0.09f, (p - new Vector2(-0.28f, 0.32f)).magnitude - 0.15f);
                case RunPowers.Magnet:
                {
                    // A horseshoe, its tips cut off by a gap.
                    var q = new Vector2(p.x, p.y + 0.2f);
                    float shoe = q.y < 0f ? Mathf.Abs(q.magnitude - 0.52f) - 0.2f : Mathf.Max(Mathf.Abs(Mathf.Abs(q.x) - 0.52f) - 0.2f, q.y - 0.98f);
                    return Mathf.Max(shoe, 0.06f - Mathf.Abs(q.y - 0.56f));
                }
                default:
                {
                    var q = new Vector2(Mathf.Abs(p.x), p.y);
                    float lobe = (q - new Vector2(0.4f, 0.3f)).magnitude - 0.45f;
                    return Mathf.Min(lobe, Polygon(p, HeartPoint));
                }
            }
        }

        private static readonly Vector2[] HeartPoint = { new(0f, 0.45f), new(-0.76f, 0.03f), new(0f, -0.88f), new(0.76f, 0.03f) };

        private static float Line(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            return (p - a - ab * Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude)).magnitude;
        }

        private static float Polygon(Vector2 p, Vector2[] shape)
        {
            float least = float.MaxValue;
            bool inside = false;
            for (int i = 0, j = shape.Length - 1; i < shape.Length; j = i++)
            {
                Vector2 a = shape[i], b = shape[j];
                least = Mathf.Min(least, Line(p, a, b));
                if (a.y > p.y != b.y > p.y && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
            }
            return inside ? -least : least;
        }
    }
}
