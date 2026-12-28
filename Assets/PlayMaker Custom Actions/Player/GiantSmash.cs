using UnityEngine;

namespace HutongGames.PlayMaker.Actions
{
    [ActionCategory("Player")]
    [Tooltip("The rooftop giants' smash, once: throws the player Height metres straight up. With the Pumpkin Tree still " +
             "standing, the tree takes the whole hit (it breaks) and the player stays on the ground, unhurt (The Last " +
             "Garden's switch; off: thrown up too, landing unhurt). With the tree gone, the " +
             "player gets Player Event when they land (Pumpkin_Boss_Damage: the Health Check, always 240).")]
    public class GiantSmash : FsmStateAction
    {
        [Tooltip("How high the player is thrown, in metres. Toughness doesn't cut it.")]
        public FsmFloat height;

        [Tooltip("The tree's tag: while one with health left stands, it takes the hit.")]
        [UIHint(UIHint.Tag)]
        public FsmString treeTag;

        [Tooltip("Sent to the player's PlayerHealth FSM when they land, if no tree took the hit.")]
        public FsmString playerEvent;

        [Tooltip("Played from the tree as it takes the hit and saves the player. Empty: none.")]
        [ObjectType(typeof(AudioClip))]
        public FsmObject treeSaveSound;

        [HasFloatSlider(0f, 1f)]
        public FsmFloat treeSaveVolume;

        [Tooltip("Played for the player (not from anywhere) as they're thrown up, tree or no tree. Empty: none.")]
        [ObjectType(typeof(AudioClip))]
        public FsmObject launchSound;

        [HasFloatSlider(0f, 1f)]
        public FsmFloat launchVolume;

        public override void Reset()
        {
            height = 5f;
            treeTag = "PumpkinTree";
            playerEvent = "Pumpkin_Boss_Damage";
            treeSaveSound = null;
            treeSaveVolume = 1f;
            launchSound = null;
            launchVolume = 1f;
        }

        public override void OnEnter()
        {
            var position = Owner != null ? Owner.transform.position : Vector3.zero;
            var standing = StandingTree();
            int fight = Owner != null ? Owner.transform.root.gameObject.GetInstanceID() : 0;
            // The tree takes it, or took the other giant's a moment ago (owner, 2026-12-28: "The Knight stays grounded when the
            // tree saves them"): no throw, no launch sound, no landing hurt and no shake of the view. Decided before anything
            // is thrown, and kept for this whole fight; a new rooftop starts afresh.
            if (Game.Adventure.GardenSettings.Grounded && (standing != null || (savedFight != 0 && savedFight == fight)))
            {
                savedFight = fight;
                StillView();
                if (standing != null) Save(standing);
                Finish();
                return;
            }
            fighting = false;
            bool thrown = Game.Combat.PlayerLaunch.Launch(position, height.Value, 0f, true, false);
            if (thrown) Play("Launch Sound", Clip(launchSound), position, Volume(launchVolume), 0f);
            if (standing != null) Save(standing);
            // A second giant's smash a moment after the tree took one is the same hit: no 240 (the 2026-11-26 run: the
            // tree broke at 31:05.75 and the player still lost 240 at 31:06).
            else if (thrown && Time.time - treeSavedAt > SameSmash) Game.Combat.PlayerLaunch.HurtOnLanding(playerEvent.Value);
            Finish();
        }

        private void Save(PlayMakerFSM tree)
        {
            Play("Tree Save Sound", Clip(treeSaveSound), tree.transform.position, Volume(treeSaveVolume), 0.5f);
            TreeSaved?.Invoke(tree.gameObject);
            Break(tree);
            treeSavedAt = Time.time;
        }

        // No shake of the view with this blow: neither the state's own, sent right after this, nor one from what bursts now.
        private void StillView()
        {
            Game.ViewShake.Still(SameSmash);
            if (State == null) return;
            foreach (var action in State.Actions)
                if (action is SendEvent send && send.sendEvent != null && send.sendEvent.Name.StartsWith("Shake")) send.Enabled = false;
        }

        /// <summary>A new rooftop's fight: nobody is saved yet.</summary>
        public static void NewFight()
        {
            savedFight = 0;
            fighting = true;
        }

        /// <summary>A tree is taking the giants' blow for the player, or just did: their pounding hands don't shake the view.</summary>
        public static bool TreeTakesIt => fighting && Game.Adventure.GardenSettings.Grounded &&
                                          (savedFight != 0 ? Time.time - treeSavedAt < 1f : Standing("PumpkinTree") != null);

        // A rooftop's tree fight has begun, and no giant has thrown the player up yet.
        private static bool fighting;

        // The rooftop whose tree took the blow.
        private static int savedFight;

        /// <summary>A tree that stood took the giants' blow for the player (just before it breaks).</summary>
        public static event System.Action<GameObject> TreeSaved;

        private const float SameSmash = 2f;
        private static float treeSavedAt = -100f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            treeSavedAt = -100f;
            savedFight = 0;
            fighting = false;
            TreeSaved = null;
        }

        private static AudioClip Clip(FsmObject sound) => sound != null ? sound.Value as AudioClip : null;

        private static float Volume(FsmFloat volume) => volume != null && !volume.IsNone ? volume.Value : 1f;

        // A one-shot on its own object (the roof and the tree are gone a moment later). Blend 0: for the player, not
        // from anywhere; 0.5: from At but heard all over the roof (full loudness for 8 m).
        private static void Play(string name, AudioClip clip, Vector3 at, float volume, float blend)
        {
            if (clip == null) return;
            var speaker = new GameObject(name);
            speaker.transform.position = at;
            var source = speaker.AddComponent<AudioSource>();
            source.clip = clip;
            source.volume = volume;
            source.spatialBlend = blend;
            source.minDistance = 8f;
            source.maxDistance = 60f;
            source.dopplerLevel = 0f;
            source.Play();
            UnityEngine.Object.Destroy(speaker, clip.length + 0.1f);
        }

        // The tree with health left, if one stands.
        private PlayMakerFSM StandingTree() => string.IsNullOrEmpty(treeTag.Value) ? null : Standing(treeTag.Value);

        /// <summary>The Health FSM of the tree with this tag that has health left, or null.</summary>
        public static PlayMakerFSM Standing(string tag)
        {
            foreach (var thing in GameObject.FindGameObjectsWithTag(tag))
            {
                foreach (var fsm in thing.GetComponents<PlayMakerFSM>())
                {
                    if (fsm.FsmName != "Health") continue;
                    var health = fsm.FsmVariables.FindFsmFloat("health");
                    if (health != null && health.Value > 0f) return fsm;
                }
            }
            return null;
        }

        // Its Health FSM breaks it the usual way (Dead). No EXP: the giants broke it, not the player.
        private static void Break(PlayMakerFSM health)
        {
            Game.Leveling.PlayerLevel.NoRewardFor(health.gameObject);
            health.SendEvent("Dead");
            health.FsmVariables.FindFsmFloat("health").Value = 0f;
        }
    }
}
