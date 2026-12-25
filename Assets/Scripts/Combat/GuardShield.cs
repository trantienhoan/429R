using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Combat
{
    /// <summary>
    /// The guard shield (user 2026-11-29: "when Player raise both fists infront of their face, it creates a temporally
    /// shield that can take 10 damage at start, raise more with Player toughness. When that shield is broken, player can
    /// redo the pose to recreate a new shield. Create effect for that shield when it broken, no need for when it raise"):
    /// both hands squeezed into fists (Fist: Is Made Fist, gloves or not) held up in front of the face for Hold Seconds
    /// make a shield, silently. It takes the player's hits (Absorb, from Float Subtract Random with Player Toughness:
    /// before a run's Bubble, the Knight's armor and health) until it has taken its Strength (+ Strength Per Toughness for every Toughness
    /// point), then it shatters in front of the face. The fists must come down before the pose makes a new one; while one
    /// is up, the pose does nothing. Since 2026-12-24 a thin rim closes while the fists are held up, and a shield below half
    /// shows one crack (Guard Rim; Resources/Hands Feedback has a tick for each). A new run (or a loaded one) starts without. Numbers: Resources/Guard Shield Settings.
    /// The Fists put it on the XR Origin by themselves.
    /// </summary>
    [DisallowMultipleComponent]
    public class GuardShield : MonoBehaviour
    {
        /// <summary>Whether a shield is up now.</summary>
        public static bool Up { get; private set; }

        /// <summary>How much more damage the shield takes before it breaks.</summary>
        public static float Left { get; private set; }

        /// <summary>How much damage the shield took in all when it was made.</summary>
        public static float Strength { get; private set; }

        /// <summary>Raised when the pose makes a shield.</summary>
        public static event Action Raised;

        /// <summary>Raised when a shield breaks.</summary>
        public static event Action Broke;

        private static GuardShield current;
        private Transform head;
        private float held;
        // Broken while the pose was still held: the fists must come down first.
        private bool waitForRelease;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Up = false;
            Left = 0f;
            Strength = 0f;
            current = null;
            Raised = null;
            Broke = null;
        }

        /// <summary>Puts the shield on the player's rig (the XR Origin over this fist), once.</summary>
        public static void Ensure(Fist fist)
        {
            if (fist == null) return;
            var rig = fist.GetComponentInParent<Unity.XR.CoreUtils.XROrigin>(true);
            var on = rig != null ? rig.gameObject : fist.transform.root.gameObject;
            if (!on.TryGetComponent<GuardShield>(out _)) on.AddComponent<GuardShield>();
        }

        /// <summary>
        /// A hit on the player of this much (after Toughness): the shield takes what it can, the rest is returned for the
        /// Bubble, the armor and health. No shield: all of it is returned.
        /// </summary>
        public static float Absorb(float damage)
        {
            if (!Up || damage <= 0f) return damage;
            float taken = Mathf.Min(damage, Left);
            Left -= taken;
            if (Left <= 0.001f) Break();
            else if (BelowHalf && current != null) GuardRim.Crack(current.Head);
            return damage - taken;
        }

        /// <summary>Takes the shield away without breaking it (a new run).</summary>
        public static void Clear()
        {
            Up = false;
            Left = 0f;
            GuardRim.Hide();
        }

        // Under half of what it could take: it shows a crack.
        private static bool BelowHalf => Up && Left < Strength * 0.5f;

        private void OnEnable()
        {
            current = this;
            KnightArmor.RunSet += Clear;
        }

        private void OnDisable()
        {
            KnightArmor.RunSet -= Clear;
            if (current == this) current = null;
        }

        private Transform Head
        {
            get
            {
                if (head != null) return head;
                var rig = GetComponent<Unity.XR.CoreUtils.XROrigin>();
                if (rig != null && rig.Camera != null) head = rig.Camera.transform;
                else if (Camera.main != null) head = Camera.main.transform;
                return head;
            }
        }

        private void Update()
        {
            if (Time.timeScale <= 0f) return;
            if (!Posed())
            {
                held = 0f;
                waitForRelease = false;
                GuardRim.Cancel();
                GuardRim.Hold(Head, false);
                return;
            }
            GuardRim.Hold(Head, BelowHalf);
            if (Up || waitForRelease) return;
            held += Time.deltaTime;
            float hold = GuardShieldSettings.Instance.HoldSeconds;
            if (held >= hold) Raise();
            else ShowRim(hold);
        }

        // The rim closes over what's left of the hold after its small wait (a punch past the face shows nothing).
        private void ShowRim(float hold)
        {
            var settings = HandsFeedbackSettings.I;
            if (settings == null || held < settings.rimAfter || hold <= settings.rimAfter) return;
            GuardRim.Form(Head, (held - settings.rimAfter) / (hold - settings.rimAfter));
        }

        /// <summary>How much a shield made now would take in all (Toughness as it counts now; for the Level Up menu too).</summary>
        public static float StrengthNow
        {
            get
            {
                var settings = GuardShieldSettings.Instance;
                return Mathf.Max(1f, Mathf.Round(settings.Strength + settings.StrengthPerToughness * Game.Leveling.PlayerLevel.ToughnessPoints));
            }
        }

        private void Raise()
        {
            Strength = StrengthNow;
            Left = Strength;
            Up = true;
            held = 0f;
            GuardRim.Close();
            Raised?.Invoke();
        }

        // Both hands are fists, held up in front of the face (from the eyes: Ahead, Side, Height).
        private bool Posed()
        {
            var eyes = Head;
            if (eyes == null) return false;
            var settings = GuardShieldSettings.Instance;
            int up = 0;
            foreach (var fist in Fist.All)
            {
                if (fist == null || !fist.isActiveAndEnabled || !fist.IsMadeFist || HandTracking.Lost(fist.IsLeftHand)) continue;
                var d = fist.Knuckles - eyes.position;
                float ahead = Vector3.Dot(d, eyes.forward);
                float side = Vector3.Dot(d, eyes.right);
                float height = Vector3.Dot(d, eyes.up);
                if (ahead < settings.Ahead.x || ahead > settings.Ahead.y || Mathf.Abs(side) > settings.Side ||
                    height < -settings.Height.x || height > settings.Height.y) return false;
                up++;
            }
            return up >= 2;
        }

        private static void Break()
        {
            Up = false;
            Left = 0f;
            GuardRim.Hide();
            if (current != null)
            {
                current.held = 0f;
                current.waitForRelease = true;
                var eyes = current.Head;
                if (eyes != null) Shards.Make(eyes);
            }
            Broke?.Invoke();
        }

        /// <summary>
        /// The broken shield: glass shards burst out from in front of the face, away from the player and outwards, spin,
        /// fall and fade, after a quick soft flash; the punched pop-ups' glass breaking sound.
        /// </summary>
        private class Shards : MonoBehaviour
        {
            private class Shard
            {
                public RectTransform piece;
                public Image look;
                public Vector3 velocity;
                public Vector3 spin;
                public float life;
                public Vector3 size;
                public Color colour;
            }

            // A world canvas this many metres a unit, so the shards' sizes are in millimetres.
            private const float UnitMetres = 0.001f;
            private const float Gravity = 4f;
            private const float FlashSeconds = 0.15f;
            private static Sprite roundSprite;
            private readonly List<Shard> shards = new();
            private Image flashLook;
            private Color flashColour;
            private float age, lasts;

            public static void Make(Transform eyes)
            {
                var settings = GuardShieldSettings.Instance;
                var forward = eyes.forward;
                var centre = eyes.position + forward * settings.BreakDistance - eyes.up * 0.05f;
                var root = new GameObject("Guard Shield Shards", typeof(RectTransform));
                root.transform.SetPositionAndRotation(centre, Quaternion.LookRotation(forward, eyes.up));
                root.transform.localScale = Vector3.one * UnitMetres;
                var canvas = root.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.WorldSpace;
                var area = (RectTransform)root.transform;
                float across = settings.BreakSize / UnitMetres;
                area.sizeDelta = new Vector2(across, across);

                var burst = root.AddComponent<Shards>();
                burst.lasts = settings.ShardSeconds;
                if (settings.Flash > 0f)
                {
                    var flash = new GameObject("Flash", typeof(RectTransform), typeof(Image));
                    var flashRect = (RectTransform)flash.transform;
                    flashRect.SetParent(area, false);
                    flashRect.sizeDelta = new Vector2(across, across);
                    burst.flashLook = flash.GetComponent<Image>();
                    burst.flashLook.raycastTarget = false;
                    burst.flashLook.sprite = RoundSprite();
                    burst.flashColour = settings.Glass;
                    burst.flashColour.a = settings.Flash;
                    burst.flashLook.color = burst.flashColour;
                }
                float radius = across * 0.5f;
                for (int i = 0; i < settings.Shards; i++)
                {
                    var go = new GameObject("Shard", typeof(RectTransform), typeof(Image));
                    var piece = (RectTransform)go.transform;
                    piece.SetParent(area, false);
                    // Slivers and chips anywhere on the round shield.
                    float width = radius * UnityEngine.Random.Range(0.07f, 0.2f);
                    piece.sizeDelta = new Vector2(width, width * UnityEngine.Random.Range(0.25f, 1f));
                    var spot = UnityEngine.Random.insideUnitCircle * radius;
                    piece.localPosition = new Vector3(spot.x, spot.y, 0f);
                    piece.localRotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(0f, 360f));
                    var look = go.GetComponent<Image>();
                    look.raycastTarget = false;
                    var colour = UnityEngine.Random.value < settings.BrightShare ? settings.Bright : settings.Glass;
                    look.color = colour;

                    // Outwards from the middle, away from the player, and a little up.
                    var outward = piece.position - centre;
                    if (outward.sqrMagnitude < 1e-6f) outward = eyes.right;
                    burst.shards.Add(new Shard
                    {
                        piece = piece,
                        look = look,
                        velocity = outward.normalized * UnityEngine.Random.Range(0.7f, 2f) + forward * UnityEngine.Random.Range(0.4f, 1.3f) +
                                   Vector3.up * UnityEngine.Random.Range(0.1f, 0.6f),
                        spin = new Vector3(UnityEngine.Random.Range(-540f, 540f), UnityEngine.Random.Range(-540f, 540f), UnityEngine.Random.Range(-720f, 720f)),
                        life = burst.lasts * UnityEngine.Random.Range(0.7f, 1f),
                        size = piece.localScale,
                        colour = colour,
                    });
                }

                var clip = settings.Sound;
                if (clip != null)
                {
                    var speaker = root.AddComponent<AudioSource>();
                    speaker.playOnAwake = false;
                    speaker.spatialBlend = 0f;
                    speaker.PlayOneShot(clip, settings.Volume);
                    burst.lasts = Mathf.Max(burst.lasts, clip.length);
                }
            }

            private void Update()
            {
                float dt = Time.unscaledDeltaTime;
                age += dt;
                if (flashLook != null)
                {
                    var c = flashColour;
                    c.a *= Mathf.Clamp01(1f - age / FlashSeconds);
                    flashLook.color = c;
                    if (age >= FlashSeconds) flashLook.enabled = false;
                }
                foreach (var shard in shards)
                {
                    if (shard.piece == null) continue;
                    shard.velocity += Vector3.down * (Gravity * dt);
                    shard.piece.position += shard.velocity * dt;
                    shard.piece.Rotate(shard.spin * dt, Space.Self);
                    float left = Mathf.Clamp01(1f - age / shard.life);
                    shard.piece.localScale = shard.size * Mathf.Lerp(0.4f, 1f, left);
                    var c = shard.colour;
                    c.a *= left;
                    shard.look.color = c;
                }
                if (age >= lasts) Destroy(gameObject);
            }

            // A soft round glow (made once) for the flash.
            private static Sprite RoundSprite()
            {
                if (roundSprite != null) return roundSprite;
                const int size = 64;
                var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Guard Shield Flash", wrapMode = TextureWrapMode.Clamp };
                var px = new Color32[size * size];
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float u = (x + 0.5f) / size * 2f - 1f, v = (y + 0.5f) / size * 2f - 1f;
                        float k = Mathf.Clamp01(1f - Mathf.Sqrt(u * u + v * v));
                        px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Sqrt(k) * 255f));
                    }
                }
                t.SetPixels32(px);
                t.Apply(false, true);
                roundSprite = Sprite.Create(t, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
                return roundSprite;
            }
        }
    }
}
