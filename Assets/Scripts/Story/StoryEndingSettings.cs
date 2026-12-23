using UnityEngine;

namespace Game.Story
{
    /// <summary>
    /// The ending's numbers and sounds (user 2026-11-30: "Make it simple, make it fun. We beat the boss, the Fairy
    /// shows up with the spiral of green dust, congrats us for what us did, leave a chest and say 'We will meet again very
    /// soooooooon' as she teleports away. She should teleport first then the chest comes ... Picking up the seed and the
    /// green smoke will show up. Thank you for playing credit starts and prepare to restart the game."). Read by Story
    /// Ending. Assets/Resources/Story Ending Settings.asset (Tools > 429 Game > Story > Ending: Set Up
    /// Fairy Ending fills in its sounds and the dust's material).
    /// </summary>
    [CreateAssetMenu(menuName = "429 Game/Story/Story Ending Settings", fileName = "Story Ending Settings")]
    public class StoryEndingSettings : ScriptableObject
    {
        private const string ResourceName = "Story Ending Settings";

        [Header("She comes: a spiral of green dust")]
        [Tooltip("How far in front of the player she comes (metres).")]
        [Min(0.5f)] public float fairyDistance = 2.2f;
        [Tooltip("She (and the chest) stay at least this far inside the arena's border (metres).")]
        [Min(0f)] public float edgeMargin = 2f;
        [Tooltip("Seconds the dust spirals in before she pops out of it.")]
        [Min(0.2f)] public float spiralSeconds = 2.4f;
        [Tooltip("How wide the spiral starts (metres from its middle); it closes in to her.")]
        [Min(0.1f)] public float spiralRadius = 1.5f;
        [Tooltip("Where it closes in: this high over the floor (her middle, metres).")]
        [Min(0f)] public float spiralHeight = 1.05f;
        [Tooltip("Times it goes round.")]
        [Min(0.25f)] public float spiralTurns = 2.5f;
        [Tooltip("Green wisps in the spiral, each a star with a comet tail of glitter.")]
        [Range(1, 6)] public int spiralWisps = 3;
        [Tooltip("How much glitter they trail (1 = the green path's wisps).")]
        [Range(0.1f, 1.5f)] public float spiralStrength = 0.7f;
        [Tooltip("The dust's look: the green path band's additive material (Green Path Line) and its green.")]
        public Material dustMaterial;
        public Color dustColour = new Color(0.55f, 1f, 0.45f, 1f);
        [Tooltip("The spiral's sound.")]
        public AudioClip spiralSound;
        [Range(0f, 1f)] public float spiralVolume = 0.8f;

        [Header("She talks (her recorded voice lines only: no words on screen)")]
        [Tooltip("Seconds of her hello (she waves) before she cheers.")]
        [Min(0f)] public float helloSeconds = 1.2f;
        [Tooltip("Least seconds she cheers and talks: her thank-you line (Story Fairy Settings' Thank You Lines) and the " +
                 "green shower; her voice lines may make it longer.")]
        [Min(0f)] public float congratsSeconds = 4f;
        [Tooltip("Her talk lines after the thank-you (Story Fairy Settings' Talk Lines) are said too.")]
        public bool sayTalkLines = true;
        [Tooltip("Her goodbye as she goes, \"We will meet again very soooooooon\" (the user's recording, to come). Empty = " +
                 "she only waves.")]
        public AudioClip goodbyeVoice;
        [Tooltip("Seconds she stays after her goodbye (or her wave), then her teleport move and the flash.")]
        [Min(0f)] public float goodbyeHold = 0.4f;

        [Header("The chest (after she is gone)")]
        [Tooltip("Seconds after her flash before the chest drops where she was.")]
        [Min(0f)] public float chestDelay = 0.7f;
        [Tooltip("It never lands closer than this to the player (metres along the floor): it opens on any touch.")]
        [Min(0.5f)] public float chestClear = 1.6f;
        [Tooltip("It falls from this high (metres) and lands with a puff and a thump.")]
        [Min(0f)] public float chestDropHeight = 3f;
        [Tooltip("The landing's puff (Lana's Smoke_Blast) and its size.")]
        public GameObject landPuff;
        [Min(0.01f)] public float landPuffSize = 0.6f;
        [Tooltip("The landing's thump (chest_drop).")]
        public AudioClip landSound;
        [Range(0f, 1f)] public float landVolume = 1f;

        [Header("Thank you for playing (the chest's own: its banner, song, notice and fireworks)")]
        [Tooltip("Only if the chest has no Thank You banner: seconds after the seed is taken before the new run starts.")]
        [Min(0f)] public float afterSeedSeconds = 2.5f;
        [Tooltip("Seconds to fade to black (as the banner flies up) and back (once the new run has begun).")]
        [Min(0.1f)] public float fadeSeconds = 1.2f;

        [Header("The secret early win (a room's grown laughing pumpkin beaten before the real fight; Early Win)")]
        [Tooltip("The card's title, as the boss bursts. Empty title and text: no card.")]
        public string earlyWinTitle = "SECRET WIN!";
        [TextArea(2, 4)]
        [Tooltip("The words under it.")]
        public string earlyWinText = "<size=180%>YOU BEAT THE\nPUMPKIN KING EARLY!</size>";
        [Tooltip("Seconds the card stays (a hit breaks it sooner).")]
        [Min(1f)] public float earlyWinSeconds = 7f;

        private static StoryEndingSettings instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;

        /// <summary>The settings asset, or the defaults when it's missing.</summary>
        public static StoryEndingSettings Instance
        {
            get
            {
                if (instance == null) instance = Resources.Load<StoryEndingSettings>(ResourceName);
                if (instance == null) instance = CreateInstance<StoryEndingSettings>();
                return instance;
            }
        }
    }
}
