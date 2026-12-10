using System.Collections;
using UnityEngine;

namespace Game.Bonus
{
    /// <summary>
    /// Seed pieces a special stage gives (user 2026-12-10: gate 1's Shooting Slimes, gate 2's snowman bridge, gate 3's
    /// bowling): each one pops out at From, arcs up and flies into the player's chest with a chime, and counts (On
    /// Arrive). They only show: the count goes to SeedsIntoSoil.AddBonusPieces (the caller's job), not to the GAMESTAGES
    /// gear bools, so the tree's flight shows them on top of the gate's own.
    /// </summary>
    public static class BonusPieces
    {
        /// <summary>One piece's flight (start it as a coroutine on the stage). Piece: a Seed_* prefab, shown only.</summary>
        public static IEnumerator Fly(GameObject piece, Vector3 from, Transform parent, GameObject effect, AudioClip sound, System.Action onArrive)
        {
            var head = Camera.main != null ? Camera.main.transform : null;
            if (head == null)
            {
                onArrive?.Invoke();
                yield break;
            }
            GameObject made = null;
            var size = Vector3.one;
            if (piece != null)
            {
                made = Object.Instantiate(piece, from, Quaternion.identity, parent);
                var settings = Game.Story.StorySeedSettings.Instance;
                Game.Story.StorySeedsFlight.OnlyShows(made, settings.GlowParts);
                Game.Story.StorySeed.TintGlow(made, settings.Glow, settings.GlowParts);
                size = made.transform.localScale;
                made.transform.localScale = Vector3.zero;
            }
            if (effect != null) EffectPool.Play(effect, from, 0.8f);
            var up = from + Vector3.up * 2.5f;
            const float seconds = 1.1f;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = t / seconds;
                var to = head.position + Vector3.down * 0.35f;
                var a = Vector3.Lerp(from, up, k);
                var b = Vector3.Lerp(up, to, k);
                if (made != null)
                {
                    made.transform.position = Vector3.Lerp(a, b, k);
                    made.transform.Rotate(0f, 400f * Time.deltaTime, 0f, Space.World);
                    float grow = Mathf.Min(1f, k * 4f) * (k > 0.85f ? Mathf.Lerp(1f, 0.3f, (k - 0.85f) / 0.15f) : 1f);
                    made.transform.localScale = size * grow;
                }
                yield return null;
            }
            var chest = head.position + Vector3.down * 0.35f;
            if (sound != null) AudioSource.PlayClipAtPoint(sound, chest, 0.8f);
            if (effect != null) EffectPool.Play(effect, chest, 0.6f);
            if (made != null) Object.Destroy(made);
            onArrive?.Invoke();
        }
    }
}
