using Game.Weapons;
using UnityEngine;

namespace Game.Bonus
{
    /// <summary>
    /// One big slime's shot in the Shooting Slimes (docs/429-Special-Stages.md P0-2, 2026-12-22): it sits, opens its mouth,
    /// breathes in (cheeks out, a glow in the mouth growing to red), and only then spits. A light arrow into the mouth
    /// meanwhile stops that one shot: it gulps, swells and burps candy confetti, and its next shot comes later. The stage
    /// (Shooting Slimes Stage) makes one for each big slime, asks it in turn and runs its time only while the round's clock
    /// runs, so a pause, the player down or the end never leave a shot behind. The Giant Slime itself is as it was.
    /// </summary>
    public class SpitTell : MonoBehaviour
    {
        private StageTrials.SlimeTrial numbers;
        private GiantSlime slime;
        private Transform glow;
        private MeshRenderer glowLook;
        private MaterialPropertyBlock block;
        private float seconds, left, gulp;
        private static Mesh quad;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        /// <summary>It sits at its spot (between two runs): it may start a shot.</summary>
        public bool Sitting { get; set; }

        /// <summary>A shot is on its way: the mouth is open.</summary>
        public bool Active => left > 0f;

        /// <summary>A shot, or the gulp after a stopped one: it stays where it is.</summary>
        public bool Busy => left > 0f || gulp > 0f;

        /// <summary>How near the mouth's middle an arrow counts, in metres.</summary>
        public float Reach => numbers.mouthRadius * slime.Size;

        public static SpitTell Make(GiantSlime slime)
        {
            var numbers = StageTrials.I.slimes;
            if (!numbers.interrupt || slime == null) return null;
            var tell = slime.gameObject.AddComponent<SpitTell>();
            tell.numbers = numbers;
            tell.slime = slime;
            return tell;
        }

        /// <summary>It starts to breathe in: the shot comes after this many seconds.</summary>
        public void Begin(float tellSeconds)
        {
            seconds = left = Mathf.Max(0.05f, tellSeconds);
            slime.OpenFor(seconds + 0.1f);
            slime.Kick(-0.12f);
            Sound(numbers.inhaleSound, 1.15f);
            if (glow == null) MakeGlow();
            if (glow != null) glow.gameObject.SetActive(true);
        }

        /// <summary>The round's clock ran on: true once, when the shot is due.</summary>
        public bool Tick(float dt)
        {
            if (gulp > 0f)
            {
                gulp -= dt;
                slime.Puff = numbers.puff * 1.6f * Mathf.Clamp01(1f - gulp / numbers.gulpSeconds);
                if (gulp <= 0f) Burp();
                return false;
            }
            if (left <= 0f) return false;
            left -= dt;
            float k = 1f - Mathf.Clamp01(left / seconds);
            slime.Puff = numbers.puff * k;
            slime.OpenFor(0.1f);
            if (left > 0f) return false;
            Close();
            return true;
        }

        /// <summary>An arrow went into the open mouth: this shot is off (false: there was none to stop).</summary>
        public bool Stop()
        {
            if (left <= 0f) return false;
            left = 0f;
            gulp = numbers.gulpSeconds;
            if (glow != null) glow.gameObject.SetActive(false);
            slime.CloseMouth();
            slime.Kick(0.5f);
            Sound(numbers.gulpSound, 0.8f);
            return true;
        }

        /// <summary>Off without a word (the player is down, the round is over).</summary>
        public void Cancel()
        {
            left = 0f;
            gulp = 0f;
            Close();
        }

        private void Burp()
        {
            gulp = 0f;
            slime.Puff = 0f;
            slime.OpenFor(0.45f);
            slime.Kick(-0.45f);
            Sound(numbers.burpSound, 0.75f);
            if (numbers.burpEffect == null) return;
            var eyes = Camera.main;
            var way = eyes != null ? eyes.transform.position - slime.Mouth : slime.transform.forward;
            EffectPool.Play(numbers.burpEffect, slime.Mouth, Quaternion.LookRotation(way + Vector3.up * way.magnitude * 0.35f), numbers.burpEffectSize * slime.Size);
        }

        private void Close()
        {
            if (slime != null) slime.Puff = 0f;
            if (glow != null) glow.gameObject.SetActive(false);
        }

        /// <summary>An arrow flying from 'from' to 'to' goes into the mouth.</summary>
        public bool Takes(Vector3 from, Vector3 to)
        {
            var mouth = slime.Mouth;
            var way = to - from;
            float k = way.sqrMagnitude > 0.0001f ? Mathf.Clamp01(Vector3.Dot(mouth - from, way) / way.sqrMagnitude) : 0f;
            // (From the front: through the back of its head isn't into the mouth.)
            if (Vector3.Dot(way, slime.transform.forward) > 0f) return false;
            return (from + way * k - mouth).sqrMagnitude <= Reach * Reach;
        }

        private void LateUpdate()
        {
            if (glow == null || !glow.gameObject.activeSelf || slime == null) return;
            var eyes = Camera.main;
            float k = 1f - Mathf.Clamp01(left / Mathf.Max(0.05f, seconds));
            var mouth = slime.Mouth;
            var look = eyes != null ? eyes.transform.position - mouth : slime.transform.forward;
            glow.SetPositionAndRotation(mouth + look.normalized * (0.12f * slime.Size), Quaternion.LookRotation(-look));
            glow.localScale = Vector3.one * (Reach * 2f * Mathf.Lerp(0.5f, 1.25f, k) * (1f + 0.08f * Mathf.Sin(Time.time * 26f)));
            var colour = Color.Lerp(numbers.mouthGlow, new Color(numbers.mouthGlow.r, numbers.mouthGlow.g * 0.35f, numbers.mouthGlow.b * 0.35f, 1f), k * k);
            colour.a = Mathf.Clamp01(k * 5f);
            block.SetColor(BaseColor, colour);
            glowLook.SetPropertyBlock(block);
        }

        private void OnDestroy()
        {
            if (glow != null) Destroy(glow.gameObject);
        }

        private void MakeGlow()
        {
            if (numbers.glowMaterial == null) return;
            var go = new GameObject("Mouth Glow");
            go.transform.SetParent(transform.parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = Quad;
            glowLook = go.AddComponent<MeshRenderer>();
            glowLook.sharedMaterial = numbers.glowMaterial;
            glowLook.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            glowLook.receiveShadows = false;
            block = new MaterialPropertyBlock();
            glow = go.transform;
        }

        /// <summary>A 1 m square, its picture seen from its back (-Z), as the game's world signs.</summary>
        public static Mesh Quad
        {
            get
            {
                if (quad != null) return quad;
                quad = new Mesh
                {
                    name = "Trial Quad",
                    vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f) },
                    uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) },
                    triangles = new[] { 0, 2, 1, 2, 3, 1 },
                    hideFlags = HideFlags.DontSave,
                };
                quad.RecalculateNormals();
                quad.RecalculateBounds();
                return quad;
            }
        }

        private void Sound(AudioClip clip, float pitch) => TrialSound.Play(clip, slime.Mouth, numbers.volume, pitch);
    }
}
