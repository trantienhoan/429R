using System.Collections;
using Game.Leveling;
using UnityEngine;

namespace Game.VFX
{
    /// <summary>
    /// Right after the player gets high (a boong's buff: Elon, Bone, Green or Bus; user, 2026-12-09: "Right after getting
    /// a high buff, make Player exhale a big smoke"), a big breath of smoke comes out of their mouth: a stream of the
    /// shared 3D Smoke_Puff that reaches out in front of them, growing as it goes, its end floating up. Looks only. It
    /// starts itself (no scene or prefab changes): it listens to Player Buffs' Given, and plays only when High Exhale
    /// Settings is in Resources (Tools > 429 Game > Effects > Set Up High Exhale makes it).
    /// </summary>
    public class HighExhale : MonoBehaviour
    {
        // The Mouth ball under the Main Camera (as BoongSmoke finds it); without it, a little below and in front of the eyes.
        private const string MouthTag = "Mouth";
        private static readonly Vector3 MouthOffset = new(0f, -0.09f, 0.07f);

        private static HighExhale runner;
        private static Transform mouth;
        private Coroutine breath;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            runner = null;
            mouth = null;
        }

        // After Player Buffs clears its events (Subsystem Registration), before anything can give a buff.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            PlayerBuffs.Given -= OnGiven;
            PlayerBuffs.Given += OnGiven;
        }

        private static void OnGiven(Buff buff)
        {
            if (!PlayerBuffs.MakesHigh(buff)) return;
            var settings = HighExhaleSettings.Instance;
            if (settings == null || settings.Puff == null || Camera.main == null) return;
            if (runner == null)
            {
                var go = new GameObject("High Exhale");
                runner = go.AddComponent<HighExhale>();
                EffectPool.Warm(settings.Puff, 4);
            }
            // A second boong while still breathing out: the breath starts over.
            if (runner.breath != null) runner.StopCoroutine(runner.breath);
            runner.breath = runner.StartCoroutine(runner.Breathe(settings));
        }

        private IEnumerator Breathe(HighExhaleSettings settings)
        {
            if (settings.Delay > 0f) yield return new WaitForSeconds(settings.Delay);
            float start = Time.time, next = 0f;
            while (true)
            {
                float t = (Time.time - start) / settings.Seconds;
                if (t > 1f) break;
                if (Time.time >= next)
                {
                    next = Time.time + settings.PuffEvery;
                    Puff(settings, t);
                }
                yield return null;
            }
            breath = null;
        }

        // One puff, t (0..1) along the breath: its front eases out (fast first, then slowing), the puffs grow, the end rises.
        private static void Puff(HighExhaleSettings settings, float t)
        {
            var head = Camera.main != null ? Camera.main.transform : null;
            if (head == null) return;
            var at = MouthPoint(head);
            var look = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (look.sqrMagnitude < 1e-4f) look = Vector3.ProjectOnPlane(head.up, Vector3.up);
            look.Normalize();
            // The way the player looks, a little down (never straight up or down: a breath goes out).
            float pitch = Mathf.Clamp(Vector3.SignedAngle(look, head.forward, Vector3.Cross(Vector3.up, look)), -60f, 60f);
            var dir = Quaternion.AngleAxis(pitch + settings.Down, Vector3.Cross(Vector3.up, look)) * look;
            float ease = 1f - (1f - t) * (1f - t);
            float far = Mathf.Lerp(settings.Reach.x, settings.Reach.y, ease);
            var point = at + dir * far + Vector3.up * (settings.Rise * t * t);
            float scale = Mathf.Lerp(settings.Size.x, settings.Size.y, ease);
            EffectPool.Play(settings.Puff, point, Quaternion.LookRotation(dir), scale);
        }

        private static Vector3 MouthPoint(Transform head)
        {
            if (mouth == null || !mouth.gameObject.activeInHierarchy)
            {
                mouth = null;
                try
                {
                    var found = GameObject.FindWithTag(MouthTag);
                    if (found != null) mouth = found.transform;
                }
                catch (UnityException)
                {
                    // No Mouth tag in this project's tags: the point below the eyes.
                }
            }
            return mouth != null ? mouth.position : head.TransformPoint(MouthOffset);
        }
    }
}
