using System.Collections.Generic;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// The Christmas snowman boss's drawn face (user, 2026-12-25: "faces that can swap to show its status", "funnier,
    /// friendlier and then even deadlier"; later that day: "Make the last boss rarely use his cute face, he is a mean one").
    /// It follows the move he plays: between the moves of his first form he glares, smirks or grins at the player, one after
    /// another, and only now and then slips into his cute smile for a second; he bares his teeth for every attack, cackles,
    /// roars, reels, spews and dies with a face of its own; in his last form, or with chaos in him, there is no smile at all. A hit hurts for a moment, but never while he attacks: the attack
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

        [Header("Mean (user 2026-12-25)")]
        [Tooltip("The same patch for his mean drawings: glare, smirk, grin, cackle. Empty = he smiles as before.")]
        public Mesh[] mean = System.Array.Empty<Mesh>();
        [Tooltip("The picture those are on.")]
        public Material meanSkin;
        [Tooltip("How often a pause between two moves shows his cute smile instead (0.1: one in ten).")]
        [Range(0f, 1f)] public float cuteChance = 0.1f;
        [Tooltip("The smile lasts this long at most, and comes this many seconds apart at least.")]
        public Vector2 cuteSeconds = new(1.2f, 15f);
        [Tooltip("A mean face stays this long before the next one (seconds).")]
        public Vector2 meanSeconds = new(2.2f, 4.5f);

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
        private float lastHealth, hurtUntil, nextHurt, shownAt, nextRest, nextCute;
        private new MeshRenderer renderer;
        private Material skin;
        private int resting = -1;

        private const int Cackle = 3;

        /// <summary>His cute smile is showing (for tests).</summary>
        public bool Cute => Shown == Mood.Calm && resting < 0;

        /// <summary>The face he shows now.</summary>
        public Mood Shown { get; private set; }

        private void Awake()
        {
            filter = GetComponent<MeshFilter>();
            renderer = GetComponent<MeshRenderer>();
            if (renderer != null) skin = renderer.sharedMaterial;
            animator = GetComponentInParent<Animator>(true);
            brain = GetComponentInParent<PumpkinBossBrain>(true);
        }

        private void OnEnable()
        {
            lastHealth = brain != null ? brain.HealthShare : 1f;
            hurtUntil = nextHurt = 0f;
            shownAt = float.NegativeInfinity;
            nextCute = Time.time + cuteSeconds.y;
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
            if (mood == Shown && (mood != Mood.Calm || now < nextRest)) return;
            if (now < shownAt + Shortest && mood != Mood.Dead) return;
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
                if (brain.IsCackling) return Mood.Laugh;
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
            var drawing = faces[(int)mood];
            bool evil = false;
            if (mean.Length > Cackle && meanSkin != null)
            {
                if (mood == Mood.Calm) resting = Rest();
                int pick = mood == Mood.Calm ? resting : mood == Mood.Laugh ? Cackle : -1;
                if (pick >= 0 && mean[pick] != null)
                {
                    drawing = mean[pick];
                    evil = true;
                }
            }
            filter.sharedMesh = drawing;
            if (renderer != null && skin != null) renderer.sharedMaterial = evil ? meanSkin : skin;
            Shown = mood;
            shownAt = Time.time;
        }

        // The face for a pause: another mean one than the last, or (rarely, and never twice in a row) his cute smile (-1).
        private int Rest()
        {
            float now = Time.time;
            if (now >= nextCute && Shown != Mood.Calm && !(brain != null && brain.Stand == 2) && Random.value < cuteChance)
            {
                nextRest = now + cuteSeconds.x;
                nextCute = now + cuteSeconds.y;
                return -1;
            }
            nextRest = now + Random.Range(meanSeconds.x, meanSeconds.y);
            return resting < 0 ? Random.Range(0, Cackle) : (resting + Random.Range(1, Cackle)) % Cackle;
        }
    }
}
