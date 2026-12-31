using System.Collections.Generic;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// The threads that trail behind flying web shots (Spider Silk). A few trails made once and handed from shot to shot, all
    /// with one material; a shot that ends (or is gone) lets go of its own, and they run out where they are.
    /// </summary>
    public sealed class SilkThreads : MonoBehaviour
    {
        private sealed class Thread
        {
            public TrailRenderer line;
            public Transform ball;
            public Vector3 side;
            public float freeAt;
        }

        private static SilkThreads runner;
        private readonly List<Thread> threads = new();

        /// <summary>How many there are, and how many follow a shot now (Play tests).</summary>
        public static int Made => runner != null ? runner.threads.Count : 0;
        public static int Flying { get { int n = 0; if (runner != null) foreach (var t in runner.threads) if (t.ball != null) n++; return n; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => runner = null;

        /// <summary>A shot this big (radius, metres) has just been let go at this velocity.</summary>
        public static void Follow(Transform ball, Vector3 velocity, float radius, Color colour)
        {
            var set = SpiderSilkSettings.Instance;
            float speed = velocity.magnitude;
            if (set == null || !set.trails || set.thread == null || colour.a <= 0f || speed < 0.5f) return;
            if (runner == null) runner = new GameObject("Silk Threads").AddComponent<SilkThreads>();
            // Out of two loose ends of the winding, on both sides of its way.
            var side = Vector3.Cross(velocity / speed, Vector3.up);
            side = side.sqrMagnitude > 0.01f ? side.normalized : Vector3.right;
            float turn = Random.value * 360f;
            for (int i = 0; i < set.threadsEach; i++)
            {
                var thread = runner.Free(set);
                if (thread == null) return;
                thread.ball = ball;
                thread.side = Quaternion.AngleAxis(turn + i * 360f / set.threadsEach, velocity / speed) * side * (radius * 0.62f);
                var line = thread.line;
                line.transform.position = ball.position + thread.side;
                line.Clear();
                line.time = Mathf.Clamp(set.length * Mathf.Clamp(radius / 0.1f, 0.7f, 2.5f) * (i % 2 == 0 ? 1f : 0.7f) / speed, 0.02f, 0.4f);
                line.widthMultiplier = radius * set.width;
                line.startColor = line.endColor = colour;
                line.emitting = true;
                line.enabled = true;
            }
        }

        private Thread Free(SpiderSilkSettings set)
        {
            foreach (var thread in threads) if (thread.ball == null && Time.time >= thread.freeAt) return thread;
            if (threads.Count >= set.most) return null;
            var line = new GameObject("Thread").AddComponent<TrailRenderer>();
            line.transform.SetParent(transform, false);
            line.sharedMaterial = set.thread;
            line.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.35f, 0.7f), new Keyframe(1f, 0f));
            line.minVertexDistance = 0.04f;
            line.numCapVertices = line.numCornerVertices = 0;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            line.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            line.emitting = false;
            var made = new Thread { line = line };
            threads.Add(made);
            return made;
        }

        private void LateUpdate()
        {
            foreach (var thread in threads)
            {
                if (!thread.line.enabled) continue;
                if (thread.ball != null) thread.line.transform.position = thread.ball.position + thread.side;
                else if (thread.line.emitting)
                {
                    thread.ball = null;
                    thread.line.emitting = false;
                    thread.freeAt = Time.time + thread.line.time;
                }
                else if (Time.time >= thread.freeAt) thread.line.enabled = false;
            }
        }
    }
}
