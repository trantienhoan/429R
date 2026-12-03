using System.Collections;
using Game.Leveling;
using UnityEngine;

namespace Game.Story
{
    /// <summary>
    /// On the end chest's Thank You For Playing banner (Thank_You_GAME_OVER), which comes out the moment the chest is
    /// punched open (user 2026-12-03: "a big smoke appears; it makes the player high, with High Eyes on during that time",
    /// then "add high eye after the chest pop out a big green smoke").
    /// As the banner appears: a big puff of GREEN smoke bursts out of the chest (Chest Smoke, the seed's green), and a
    /// moment later a second one rolls over the player (Wash Smoke, part way from the chest to them). Each is its own
    /// copy of a shared 3D smoke puff (the Effect Pool's copies stay white for everyone else), tinted the way the seed's
    /// smoke bombs are, and gone after Smoke Seconds.
    /// When it reaches them they get high, as on a boong (Player Buffs: Hold High: 1.5x damage taken and heals, 30% slower
    /// walk; no boong buff, no leftover, no countdown), so High Eye fades in, green and stronger than a boong's (High Eye
    /// Strength), unless the player switched it off in the pause menu. It lasts the whole Thank You moment: it ends when
    /// the banner goes (it ends the game behind the black fade), and High Eye fades out. No controller buzz (user rule).
    /// Tools > 429 Game > Story > Ending: Dancing Thank You Letters puts it on the banner.
    /// </summary>
    [DisallowMultipleComponent]
    public class ThankYouHigh : MonoBehaviour
    {
        [Header("Big green smoke")]
        [Tooltip("Bursts out of the chest as it opens (a shared smoke puff; this gets its own green copy).")]
        [SerializeField] private GameObject chestSmoke;
        [Tooltip("Times its own size.")]
        [SerializeField] private float chestSmokeSize = 2.5f;
        [Tooltip("Metres over the chest it bursts.")]
        [SerializeField] private float chestSmokeHeight = 0.4f;
        [Tooltip("Rolls over the player a moment later (a shared smoke puff; its own green copy).")]
        [SerializeField] private GameObject washSmoke;
        [Tooltip("Times its own size.")]
        [SerializeField] private float washSmokeSize = 1.6f;
        [Tooltip("Seconds after the chest's smoke.")]
        [SerializeField] private float washDelay = 0.35f;
        [Tooltip("How far from the chest to the player it puffs (0 = at the chest, 1 = at the player).")]
        [Range(0f, 1f)] [SerializeField] private float washAt = 0.6f;
        [Tooltip("The smoke's colour (the seed's green).")]
        [SerializeField] private Color smokeColour = new Color(0.55f, 1f, 0.45f, 1f);
        [Tooltip("Seconds the smoke copies are kept.")]
        [SerializeField] private float smokeSeconds = 4f;
        [Tooltip("Played as the smoke bursts out (optional; the five puffs play their own puff sound).")]
        [SerializeField] private AudioClip smokeSound;
        [SerializeField] private float smokeVolume = 0.8f;

        [Header("High")]
        [Tooltip("Seconds after the chest opens the player gets high (the smoke reaching them).")]
        [SerializeField] private float highAfter = 0.7f;
        [Tooltip("High Eye's edge colour.")]
        [SerializeField] private Color highColour = new Color(0.45f, 1f, 0.45f, 1f);
        [Tooltip("Seconds for High Eye's colour to go once round the rainbow from High Colour. 0 = it stays High Colour.")]
        [SerializeField] private float colourCycleSeconds = 0f;
        [Tooltip("How strong High Eye is (1 = as on a boong): richer colours, a darker, greener edge, more colour fringe.")]
        [Range(1f, 2.5f)] [SerializeField] private float highEyeStrength = 1.8f;

        private bool holding;
        private Transform head;

        /// <summary>The player is high from this banner now (for tests).</summary>
        public bool Holding => holding;

        private void OnEnable() => StartCoroutine(Run());

        private void OnDisable() => LetGo();

        private void OnDestroy() => LetGo();

        private IEnumerator Run()
        {
            if (head == null && Camera.main != null) head = Camera.main.transform;
            var chest = transform.position;
            var burst = chest + Vector3.up * chestSmokeHeight;
            GreenSmoke(chestSmoke, burst, chestSmokeSize);
            if (smokeSound != null) AudioSource.PlayClipAtPoint(smokeSound, burst, smokeVolume);

            float waited = 0f;
            if (washSmoke != null)
            {
                yield return new WaitForSeconds(washDelay);
                waited = washDelay;
                var eyes = head != null ? head.position : chest + Vector3.up * 1.5f;
                GreenSmoke(washSmoke, Vector3.Lerp(burst, eyes - Vector3.up * 0.4f, washAt), washSmokeSize);
            }
            if (highAfter > waited) yield return new WaitForSeconds(highAfter - waited);

            holding = true;
            PlayerBuffs.HeldHighStrength = highEyeStrength;
            PlayerBuffs.HoldHigh(this);
            while (true)
            {
                if (colourCycleSeconds > 0f)
                {
                    Color.RGBToHSV(highColour, out float hue, out float sat, out float val);
                    PlayerBuffs.HeldHighColour = Color.HSVToRGB(Mathf.Repeat(hue + Time.unscaledTime / colourCycleSeconds, 1f), sat, val);
                }
                else PlayerBuffs.HeldHighColour = highColour;
                yield return null;
            }
        }

        // Its own copy of the smoke, tinted green before its first puff (as the seed's smoke bombs), no bigger on screen
        // than the Effect Pool lets its copies get, gone after Smoke Seconds.
        private void GreenSmoke(GameObject prefab, Vector3 at, float size)
        {
            if (prefab == null) return;
            var smoke = Instantiate(prefab, at, Quaternion.identity);
            smoke.transform.localScale = prefab.transform.localScale * size;
            var parts = smoke.GetComponentsInChildren<ParticleSystem>(true);
            var names = new string[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                parts[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                names[i] = parts[i].name;
            }
            StorySeed.TintGlow(smoke, smokeColour, names);
            foreach (var look in smoke.GetComponentsInChildren<ParticleSystemRenderer>(true))
                look.maxParticleSize = Mathf.Min(look.maxParticleSize, EffectPool.MaxScreenSize);
            foreach (var part in parts)
                if (part.transform.parent == null || part.transform.parent.GetComponentInParent<ParticleSystem>() == null) part.Play(true);
            Destroy(smoke, Mathf.Max(0.5f, smokeSeconds));
        }

        private void LetGo()
        {
            if (!holding) return;
            holding = false;
            PlayerBuffs.ReleaseHigh(this);
            if (!PlayerBuffs.HeldHigh) PlayerBuffs.HeldHighStrength = 1f;
        }
    }
}
