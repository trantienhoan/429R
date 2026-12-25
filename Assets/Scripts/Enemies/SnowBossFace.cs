using System.Collections.Generic;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// The Christmas snowman boss's drawn face (user, 2026-12-25: "faces that can swap to show its status", "funnier,
    /// friendlier and then even deadlier"). It follows the move he plays: he smiles between the moves of his first form,
    /// bares his teeth for every attack, laughs, roars, reels, spews and dies with a face of its own; in his last form, or
    /// with chaos in him, the smile is gone for good. A hit hurts for a moment, but never while he attacks: the attack
    /// face is a warning, too. Only looks: it reads what he does and changes nothing about it. The opening's boss, who has
    /// no brain, never smiles.
    /// On his Head bone (Snow_Boss_Face, off on Halloween), put there by Tools > 429 Game > Theme > Christmas Setup >
    /// 33 New Snowman Boss.
    /// </summary>
    [DefaultExecutionOrder(1000)] // after PumpkinBossBrain
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MeshFilter))]
    public class SnowBossFace : MonoBehaviour
    {
        /// <summary>His drawings, in the order of the picture (4 across, 2 down).</summary>
        public enum Mood { Calm, Attack, Roar, Hurt, Laugh, Dizzy, Dead, Spew }

        [Tooltip("The same patch of his head once per drawing: calm, attack, roar, hurt, laugh, dizzy, dead, spew.")]
        public Mesh[] faces = System.Array.Empty<Mesh>();

        // A hit shows this long and not again for a while; another face stays at least Shortest, so it doesn't flicker.
        private const float HurtSeconds = 0.35f, HurtAgain = 0.9f, Shortest = 0.15f;

        // His Animator's states (the fight's and the opening's). One that isn't here is a pause between two moves.
        private static readonly Dictionary<int, Mood> MoveFaces = new()
        {
            [Animator.StringToHash("laugh")] = Mood.Laugh, [Animator.StringToHash("laugh_true")] = Mood.Laugh,
            [Animator.StringToHash("gethit")] = Mood.Hurt, [Animator.StringToHash("being_hit")] = Mood.Hurt,
            [Animator.StringToHash("come")] = Mood.Roar, [Animator.StringToHash("transform")] = Mood.Roar,
            [Animator.StringToHash("notice")] = Mood.Roar,
            [Animator.StringToHash("attack")] = Mood.Attack, [Animator.StringToHash("clap")] = Mood.Attack,
            [Animator.StringToHash("punch_L")] = Mood.Attack, [Animator.StringToHash("punch_R")] = Mood.Attack,
            [Animator.StringToHash("throw")] = Mood.Attack, [Animator.StringToHash("throw_L")] = Mood.Attack,
            [Animator.StringToHash("jump_slam")] = Mood.Attack, [Animator.StringToHash("cyclone")] = Mood.Attack,
            [Animator.StringToHash("run")] = Mood.Attack,
            [Animator.StringToHash("vomit")] = Mood.Spew,
            [Animator.StringToHash("dizzy_true")] = Mood.Dizzy,
            [Animator.StringToHash("death")] = Mood.Dead,
        };

        private MeshFilter filter;
        private Animator animator;
        private PumpkinBossBrain brain;
        private float lastHealth, hurtUntil, nextHurt, shownAt;

        /// <summary>The face he shows now.</summary>
        public Mood Shown { get; private set; }

        private void Awake()
        {
            filter = GetComponent<MeshFilter>();
            animator = GetComponentInParent<Animator>(true);
            brain = GetComponentInParent<PumpkinBossBrain>(true);
        }

        private void OnEnable()
        {
            lastHealth = brain != null ? brain.HealthShare : 1f;
            hurtUntil = nextHurt = 0f;
            shownAt = float.NegativeInfinity;
            Show(Reading(out _));
        }

        private void LateUpdate()
        {
            float now = Time.time;
            var mood = Reading(out bool pausing);
            if (brain != null)
            {
                float health = brain.HealthShare;
                if (health < lastHealth - 0.0001f && now >= nextHurt)
                {
                    hurtUntil = now + HurtSeconds;
                    nextHurt = now + HurtAgain;
                }
                lastHealth = health;
            }
            if (pausing && now < hurtUntil) mood = Mood.Hurt;
            if (mood == Shown || (now < shownAt + Shortest && mood != Mood.Dead)) return;
            Show(mood);
        }

        private Mood Reading(out bool pausing)
        {
            pausing = false;
            if (brain != null)
            {
                if (brain.IsDying) return Mood.Dead;
                if (brain.IsDizzy) return Mood.Dizzy;
                if (brain.IsRoaring) return Mood.Roar;
            }
            if (animator != null && animator.isActiveAndEnabled && animator.runtimeAnimatorController != null)
            {
                var state = animator.IsInTransition(0) ? animator.GetNextAnimatorStateInfo(0) : animator.GetCurrentAnimatorStateInfo(0);
                if (MoveFaces.TryGetValue(state.shortNameHash, out var mood)) return mood;
            }
            pausing = true;
            return brain == null || brain.IsFurious ? Mood.Attack : Mood.Calm;
        }

        private void Show(Mood mood)
        {
            if ((int)mood >= faces.Length || faces[(int)mood] == null) return;
            filter.sharedMesh = faces[(int)mood];
            Shown = mood;
            shownAt = Time.time;
        }
    }
}
