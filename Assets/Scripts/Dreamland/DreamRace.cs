using System.Collections.Generic;
using UnityEngine;

namespace Game.Dreamland
{
    /// <summary>
    /// The cockroach race: a tap on the bell and they line up, the bell rings again, they run, the first one is happy. Whoever
    /// joined (the cockroach from the clouds) has a lane too. Nothing to bet, win or lose; it stops when the player walks away.
    /// </summary>
    [DisallowMultipleComponent]
    public class DreamRace : MonoBehaviour
    {
        public DreamTouch bell;
        [Tooltip("The start of each lane, looking along it.")]
        public Transform[] lanes = System.Array.Empty<Transform>();
        [Min(1f)] public float length = 4.2f;
        public List<DreamFriend> racers = new();
        public Vector2 speed = new(1.1f, 1.7f);
        [Tooltip("How much each one's speed wavers on the way.")]
        [Range(0f, 0.8f)] public float waver = 0.45f;
        [Tooltip("The player further away than this: it stops, in metres.")]
        [Min(2f)] public float stopRange = 9f;
        public AudioClip[] readySounds = System.Array.Empty<AudioClip>();
        public AudioClip[] goSounds = System.Array.Empty<AudioClip>();
        public AudioClip[] cheers = System.Array.Empty<AudioClip>();
        public GameObject winEffect;

        public enum Phase { Idle, LiningUp, Ready, Running, Done }

        public Phase Now { get; private set; }
        public static DreamRace Current { get; private set; }
        public DreamFriend Winner { get; private set; }
        public int Races { get; private set; }

        private float since;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        private void OnEnable()
        {
            Current = this;
            bell.Touched += OnBell;
        }

        private void OnDisable()
        {
            if (Current == this) Current = null;
            bell.Touched -= OnBell;
        }

        /// <summary>One more lane is taken (false: all full).</summary>
        public bool Join(DreamFriend friend)
        {
            racers.RemoveAll(r => r == null);
            if (racers.Contains(friend)) return true;
            if (racers.Count >= lanes.Length || Now != Phase.Idle) return false;
            racers.Add(friend);
            return true;
        }

        public void Quit(DreamFriend friend)
        {
            if (racers.Remove(friend) && friend != null) friend.Dismiss();
        }

        private void OnBell(DreamTouch _)
        {
            if (Now != Phase.Idle) return;
            racers.RemoveAll(r => r == null);
            if (racers.Count == 0) return;
            Winner = null;
            for (int i = 0; i < racers.Count; i++) racers[i].Send(lanes[i].position, lanes[i].rotation, 1.4f);
            Set(Phase.LiningUp);
        }

        private void Set(Phase p)
        {
            Now = p;
            since = Time.time;
        }

        private void Update()
        {
            if (Now == Phase.Idle) return;
            float t = Time.time - since;
            var head = DreamHands.Head;
            bool stop = racers.Count == 0 || (head != null && DreamHands.Flat(head.position, transform.position) > stopRange);
            for (int i = 0; i < racers.Count; i++) stop |= racers[i] == null || !racers[i].OnErrand;   // (called back)
            if (stop) { Stop(); return; }
            switch (Now)
            {
                case Phase.LiningUp:
                    bool all = true;
                    for (int i = 0; i < racers.Count; i++) all &= racers[i].AtErrand;
                    if (!all && t < 8f) return;
                    DreamSound.Play(readySounds, bell.transform.position, 0.5f, Vector2.one);
                    Set(Phase.Ready);
                    return;
                case Phase.Ready:
                    if (t < 1.1f) return;
                    DreamSound.Play(goSounds, bell.transform.position, 0.6f, new Vector2(1.2f, 1.2f));
                    Races++;
                    Set(Phase.Running);
                    return;
                case Phase.Running:
                    int home = 0;
                    for (int i = 0; i < racers.Count; i++)
                    {
                        var lane = lanes[i];
                        float along = Vector3.Dot(racers[i].transform.position - lane.position, lane.forward);
                        float own = Mathf.PerlinNoise(Races * 7.3f + i * 3.1f, t * 0.9f);
                        float v = Mathf.Lerp(speed.x, speed.y, own) * (1f + waver * (Mathf.PerlinNoise(i * 5.7f + Races, t * 2.3f) - 0.5f));
                        // Over the line it runs out a little.
                        racers[i].Send(lane.position + lane.forward * (length + 0.35f), lane.rotation, v);
                        if (along < length) continue;
                        home++;
                        if (Winner != null) continue;
                        Winner = racers[i];
                        Winner.Joy(2f);
                        DreamSound.Play(cheers, Winner.Middle, 0.6f, new Vector2(1.2f, 1.35f));
                        if (winEffect != null) EffectPool.Play(winEffect, Winner.Middle + Vector3.up * 0.3f, 1f);
                    }
                    if (home >= racers.Count || t > 14f) Set(Phase.Done);
                    return;
                case Phase.Done:
                    if (t > 1.8f) Stop();
                    return;
            }
        }

        public void Stop()
        {
            Now = Phase.Idle;
            for (int i = 0; i < racers.Count; i++) if (racers[i] != null) racers[i].Dismiss();
        }
    }
}
