using Game.Combat;
using Game.PlayGround;
using Game.Runner;
using Game.Themes;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Changes a snowball's drawn face with what's happening to it (user, 2026-12-25: "faces that can swap to show its
    /// status"). Between those moments it wears the funny one Random Face picked for it. Runners are scared while they
    /// run or are held, pant when they're tired; the bowling ball and the thrown one turn angry; the fat one and the
    /// giant are angry with the game; a hit hurts. Only looks: it reads what they do and changes nothing about it, and a
    /// snowball wearing one of the player's own drawings (the Face Workshop) keeps that.
    /// Sits next to Random Face, put there by Tools > 429 Game > Theme > Christmas Setup > 32 New Snow Pumpkins. The room
    /// pumpkins 3, 5 and 7 and their bad twins have none, on purpose: a face must never tell which one is bad.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RandomFace), typeof(MeshFilter))]
    public class SnowMood : MonoBehaviour
    {
        public enum Mood { Funny, Laugh, Fight, Hurt, Tired, Scared, Dizzy }

        [Tooltip("The same patch with the laughing, angry, hurt, tired, scared and dizzy drawing.")]
        public Mesh laugh, fight, hurt, tired, scared, dizzy;

        // It looks this often; a hit shows this long; another face stays at least Shortest, so it doesn't flicker.
        private const float LookEvery = 0.08f, HurtSeconds = 0.45f, Shortest = 0.2f;

        private RandomFace funny;
        private MeshFilter filter;
        private EnemyHitDamage hits;
        private RunAwayPumpkin runner;
        private LaughingPumpkin laugher;
        private BowlingPumpkin bowler;
        private BugPumpkin thrown;
        private FatPumpkin fat;
        private RunnerGiant giant;
        private PlayMakerFSM[] fsms = System.Array.Empty<PlayMakerFSM>();
        private float nextLook, shownAt, hurtUntil, lastHealth, bornAt;

        /// <summary>The face it shows now.</summary>
        public Mood Shown { get; private set; }

        private void Awake()
        {
            funny = GetComponent<RandomFace>();
            filter = GetComponent<MeshFilter>();
            hits = GetComponentInParent<EnemyHitDamage>(true);
            runner = GetComponentInParent<RunAwayPumpkin>(true);
            laugher = GetComponentInParent<LaughingPumpkin>(true);
            bowler = GetComponentInParent<BowlingPumpkin>(true);
            thrown = GetComponentInParent<BugPumpkin>(true);
            fat = GetComponentInParent<FatPumpkin>(true);
            giant = GetComponentInParent<RunnerGiant>(true);
            // The whack mob is run by PlayMaker alone: its GetHit and Laugh states tell.
            if (hits == null && runner == null && laugher == null && bowler == null && thrown == null && fat == null && giant == null)
            {
                var mob = GetComponentInParent<Animator>(true);
                if (mob != null) fsms = mob.GetComponents<PlayMakerFSM>();
            }
        }

        // (Random Face has just picked its funny one, or puts it on in this same frame.)
        private void OnEnable()
        {
            Shown = Mood.Funny;
            hurtUntil = 0f;
            shownAt = float.NegativeInfinity;
            lastHealth = HealthNow();
            bornAt = Time.time;
            nextLook = Time.time + Random.value * LookEvery;
        }

        private void LateUpdate()
        {
            float now = Time.time;
            if (now < nextLook) return;
            nextLook = now + LookEvery;
            if (funny == null || funny.WearsDrawing) { Shown = Mood.Funny; return; }
            if (JustHit()) hurtUntil = now + HurtSeconds;
            var mood = now < hurtUntil ? Mood.Hurt : Reading();
            if (mood == Shown || (mood != Mood.Hurt && now < shownAt + Shortest)) return;
            var mesh = MeshOf(mood);
            if (mesh == null) return;
            filter.sharedMesh = mesh;
            Shown = mood;
            shownAt = now;
        }

        private bool JustHit()
        {
            // Its health went down: a punch, a blast or the Fairy's beam, all the same. (Not in its first moment: its health
            // is still being set then.)
            float health = HealthNow();
            bool less = health < lastHealth - 0.001f && Time.time - bornAt > 0.3f;
            lastHealth = health;
            return less || (hits == null && fat == null && InState("GetHit"));
        }

        private float HealthNow() => hits != null ? hits.HealthLeft : fat != null ? fat.HealthNow : 0f;

        private Mood Reading()
        {
            if (runner != null)
                return runner.Current switch
                {
                    RunAwayPumpkin.Mood.Fleeing or RunAwayPumpkin.Mood.Held => Mood.Scared,
                    RunAwayPumpkin.Mood.Tired => Mood.Tired,
                    RunAwayPumpkin.Mood.Done => Mood.Dizzy,
                    _ => runner.IsLaughing ? Mood.Laugh : Mood.Funny,
                };
            if (laugher != null)
                return laugher.Current switch
                {
                    LaughingPumpkin.Mood.Fleeing or LaughingPumpkin.Mood.Held => Mood.Scared,
                    LaughingPumpkin.Mood.Stunned or LaughingPumpkin.Mood.Broken => Mood.Dizzy,
                    _ => Mood.Funny,
                };
            if (bowler != null) return bowler.IsSentAway ? Mood.Dizzy : bowler.IsAttacking ? Mood.Fight : Mood.Funny;
            if (thrown != null || giant != null) return Mood.Fight;
            if (fat != null) return fat.IsOut ? Mood.Dizzy : fat.IsAngry ? Mood.Fight : Mood.Funny;
            return InState("Laugh") ? Mood.Laugh : Mood.Funny;
        }

        private bool InState(string state)
        {
            foreach (var fsm in fsms)
                if (fsm != null && fsm.enabled && fsm.ActiveStateName == state) return true;
            return false;
        }

        private Mesh MeshOf(Mood mood) => mood switch
        {
            Mood.Laugh => laugh,
            Mood.Fight => fight,
            Mood.Hurt => hurt,
            Mood.Tired => tired,
            Mood.Scared => scared,
            Mood.Dizzy => dizzy,
            _ => funny.Picked,
        };
    }
}
