using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Game.Dreamland
{
    /// <summary>
    /// Plays a friend's own model clips (idle, walk, happy) with a soft blend, without an Animator Controller: the clips of the
    /// game's bugs and pumpkins as they are, with none of their gameplay events or states.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    public class DreamClips : MonoBehaviour
    {
        public enum Kind { Idle, Walk, Happy }

        public AnimationClip idle, walk, happy;
        [Min(0.05f)] public float idleSpeed = 1f;
        [Min(0.05f)] public float walkSpeed = 1f;
        [Min(0.05f)] public float happySpeed = 1f;
        [Min(0.01f)] public float blendSeconds = 0.2f;

        private PlayableGraph graph;
        private AnimationMixerPlayable mixer;
        private readonly AnimationClipPlayable[] playing = new AnimationClipPlayable[3];
        private readonly float[] lengths = new float[3];
        private Kind now;

        public Kind Now => now;

        private void OnEnable()
        {
            var animator = GetComponent<Animator>();
            animator.applyRootMotion = false;
            animator.fireEvents = false;
            graph = PlayableGraph.Create("Dream Clips");
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            mixer = AnimationMixerPlayable.Create(graph, 3);
            for (int i = 0; i < 3; i++)
            {
                var clip = i == 0 ? idle : i == 1 ? walk : happy;
                if (clip == null) clip = idle;
                if (clip == null) continue;
                playing[i] = AnimationClipPlayable.Create(graph, clip);
                playing[i].SetApplyFootIK(false);
                playing[i].SetSpeed(i == 0 ? idleSpeed : i == 1 ? walkSpeed : happySpeed);
                lengths[i] = clip.length;
                graph.Connect(playing[i], 0, mixer, i);
                mixer.SetInputWeight(i, i == (int)now ? 1f : 0f);
            }
            AnimationPlayableOutput.Create(graph, "Out", animator).SetSourcePlayable(mixer);
            graph.Play();
        }

        private void OnDisable()
        {
            if (graph.IsValid()) graph.Destroy();
        }

        public void Show(Kind kind) => now = kind;

        private void Update()
        {
            if (!graph.IsValid()) return;
            float step = Time.deltaTime / blendSeconds;
            for (int i = 0; i < 3; i++)
            {
                if (lengths[i] <= 0f) continue;
                mixer.SetInputWeight(i, Mathf.MoveTowards(mixer.GetInputWeight(i), i == (int)now ? 1f : 0f, step));
                // The clips aren't all set to loop: over to the start at the end.
                double t = playing[i].GetTime();
                if (t >= lengths[i]) playing[i].SetTime(t % lengths[i]);
            }
        }
    }
}
