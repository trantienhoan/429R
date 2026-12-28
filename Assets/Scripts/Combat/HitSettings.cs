using UnityEngine;

namespace Game.Combat
{
    /// <summary>What one hit did: how strong it was, the damage it did, and whether it was a big hit (or a smash).</summary>
    public readonly struct HitResult
    {
        public HitResult(float power, float damage, bool isBig, bool isSmash = false)
        {
            Power = power;
            Damage = damage;
            IsBig = isBig || isSmash;
            IsSmash = isSmash;
        }

        /// <summary>Hit speed (metres per second) x the weapon's Power / the enemy's Toughness.</summary>
        public float Power { get; }
        public float Damage { get; }
        public bool IsBig { get; }
        /// <summary>A really big swing (Hit Settings' Smash Hit Power): the third step, above a hard hit. Always big too.</summary>
        public bool IsSmash { get; }

        /// <summary>The same hit with other damage (still big, or a smash).</summary>
        public HitResult WithDamage(float damage) => new HitResult(Power, damage, IsBig, IsSmash);
    }

    /// <summary>
    /// How hard a hit has to be to hurt, and how much it hurts. A hit's power is its speed in metres per second, times
    /// the weapon's Power, divided by the enemy's Toughness. Steps, whole numbers (user, 2026-10-27): too weak does
    /// nothing, a normal hit does the weapon's Damage (a punch 1, a hammer 2), and a hard hit twice that (a hard throw
    /// three times) and knocks the enemy back. Since 2026-11-19 (user: "feel good before anything else") a third step
    /// above that, the SMASH, so swinging harder still pays: three times (a throw four), a bigger pop and crunch, a
    /// longer knock-back and hit freeze. The player's hits that hurt an enemy also freeze it a moment (Hit Freeze).
    /// Shared by every enemy, piece of furniture and prop; Tools > 429 Game > Combat > Set Up Hit Damage makes it.
    /// </summary>
    [CreateAssetMenu(menuName = "429 Game/Combat/Hit Settings", fileName = "Hit Settings")]
    public class HitSettings : ScriptableObject
    {
        [Tooltip("Hits weaker than this do no damage; the enemy only flinches.")]
        [Min(0f)]
        [SerializeField] private float minHitPower = 3f;
        [Tooltip("Hits at least this strong are hard hits: Hard Hit Times the damage, and the enemy is knocked back.")]
        [Min(0f)]
        [SerializeField] private float bigHitPower = 8f;
        [Tooltip("A hard hit does this many times a normal hit's damage (2: a punch 1, a hard punch 2).")]
        [Min(1)]
        [SerializeField] private int hardHitTimes = 2;
        [Tooltip("A hard hit with a thrown thing (on what it hits, and on the thrown thing itself) does this many times a " +
                 "normal hit's damage instead: a good hard throw counts the most (user, 2026-10-27: 3, a thrown book 6).")]
        [Min(1)]
        [SerializeField] private int hardThrowTimes = 3;
        // Set by Tools > 429 Game > Combat > Whole Numbers > 1. Halve Health And Blasts, so it only ever halves once.
        [SerializeField, HideInInspector] private bool healthHalved;

        [Header("Smash (a really big swing: the third step, user 2026-11-19)")]
        [Tooltip("Hits at least this strong are SMASHES: Smash Hit Times the damage (a thrown thing Smash Throw Times), a " +
                 "bigger pop and a crunch, a longer knock-back and hit freeze. Twice Big Hit Power = a swing twice as hard as " +
                 "a hard hit. 0 = no smashes (two steps, as before).")]
        [Min(0f)]
        [SerializeField] private float smashHitPower = 16f;
        [Tooltip("A smash does this many times a normal hit's damage (3: a hammer 2 does 6; a hard hit does 4).")]
        [Min(1)]
        [SerializeField] private int smashHitTimes = 3;
        [Tooltip("A smashing throw does this many times instead (4: a thrown book 2 does 8; a hard throw does 6).")]
        [Min(1)]
        [SerializeField] private int smashThrowTimes = 4;
        [Tooltip("A smashing flying jab does this much more than a normal one (a hard one Flying Hard Bonus more).")]
        [Min(0)]
        [SerializeField] private int flyingSmashBonus = 2;
        [Tooltip("How much farther a smash knocks the enemy back (x) and how much higher it hops (y), as times a hard " +
                 "hit's; it lies stunned Smash Stun seconds longer.")]
        [SerializeField] private Vector2 smashKnock = new(1.5f, 1.4f);
        [Min(0f)]
        [SerializeField] private float smashStun = 0.3f;
        [Tooltip("A smash's pop is this many times as big as a hard hit's.")]
        [Min(0.1f)]
        [SerializeField] private float smashEffectSize = 1.6f;
        [Tooltip("Played where a smash lands, on top of the enemy's own hit sound. One at random.")]
        [SerializeField] private AudioClip[] smashSounds = System.Array.Empty<AudioClip>();
        [Range(0f, 1f)]
        [SerializeField] private float smashVolume = 1f;

        [Header("Hit freeze (the enemy only: the player's view never stops)")]
        [Tooltip("When the player's hit hurts an enemy, the enemy stops dead this long, in seconds (its animation and its " +
                 "walking; a knock-back waits), so the hit lands with weight: x a normal hit, y a hard one, z a smash. 0 = none.")]
        [SerializeField] private Vector3 hitFreeze = new(0.04f, 0.07f, 0.11f);
        [Tooltip("A killing blow freezes it this much longer.")]
        [Min(0f)]
        [SerializeField] private float killFreeze = 0.05f;
        [Tooltip("After a freeze the same enemy isn't frozen again for this long (a killing blow always is), so fast " +
                 "punches don't keep a boss stuttering.")]
        [Min(0f)]
        [SerializeField] private float freezeRest = 0.12f;

        [Header("Hit blink (the enemy goes red a moment when a hit hurts it, user 2026-11-19)")]
        [Tooltip("The colour it blinks: its paint turns towards it and it glows a little of it. Alpha 0 = no blink.")]
        [SerializeField] private Color blinkColour = new(1f, 0.1f, 0.06f, 1f);
        [Tooltip("How far its paint turns that colour at the start of the blink: 0 = not at all, 1 = all the way.")]
        [Range(0f, 1f)]
        [SerializeField] private float blinkTint = 0.8f;
        [Tooltip("How strongly it glows that colour at the start (where its material glows; a black glow map stays black).")]
        [Min(0f)]
        [SerializeField] private float blinkGlow = 0.6f;
        [Tooltip("How long the blink lasts, in seconds: x a normal hit, y a hard one, z a smash. It stays full red for the " +
                 "first third, then fades.")]
        [SerializeField] private Vector3 blinkSeconds = new(0.14f, 0.18f, 0.24f);

        [Header("Punches (the last resort: little damage, a big shove)")]
        [Tooltip("The combo (user, 2026-10-27): a punch that hurts knocks the enemy back out of the fist's reach but into " +
                 "the flying jab's, whatever its Fist Size: this share of how far a good jab flies now (0.4-0.75 m at Fist " +
                 "Size 1, up to about 1.9 m at 10), x for a normal punch, y for a hard one. Heavier enemies (the bosses) go " +
                 "less far.")]
        [SerializeField] private Vector2 punchPush = new(0.55f, 0.75f);
        [Tooltip("How high a punched enemy hops (shares of a hard hit's hop): x normal punch, y hard.")]
        [SerializeField] private Vector2 punchHop = new(0.35f, 0.5f);
        [Tooltip("How long a punched enemy stays stunned after it lands, in seconds (time for the follow-up jab): x normal " +
                 "punch, y hard.")]
        [SerializeField] private Vector2 punchStun = new(0.7f, 1f);
        [Tooltip("A punch too weak to hurt still shoves the enemy this share of a good jab's reach (and stuns it Weak " +
                 "Punch Stun seconds). 0 = it only flinches.")]
        [Range(0f, 1f)]
        [SerializeField] private float weakPunchPush = 0.3f;
        [Min(0f)]
        [SerializeField] private float weakPunchStun = 0.25f;

        [Header("Flying jabs (the skill move: unlocked and grown by Fist Size)")]
        [Tooltip("A hard, fast flying jab does this much more than a normal one (not twice): 2 at the 1st Fist Size point, " +
                 "3 hard (user, 2026-10-27).")]
        [Min(0)]
        [SerializeField] private int flyingHardBonus = 1;
        [Tooltip("A flying jab that hurts knocks the enemy back much farther than a punch: shares of a hard hit's " +
                 "knock-back, x normal, y hard.")]
        [SerializeField] private Vector2 flyingPush = new(1.6f, 2.2f);
        [Tooltip("How high it hops (shares of a hard hit's hop): x normal, y hard.")]
        [SerializeField] private Vector2 flyingHop = new(0.8f, 1.2f);
        [Tooltip("How long it stays stunned after it lands, in seconds: x normal, y hard.")]
        [SerializeField] private Vector2 flyingStun = new(1f, 1.4f);

        [Header("Blasts (more push than damage)")]
        [Tooltip("A blast's damage at its edge, as a share of its damage in the middle (1 = the same everywhere). Like a " +
                 "hit's, it's divided by the Toughness and made whole: a tough enemy near the edge is only pushed.")]
        [Range(0f, 1f)]
        [SerializeField] private float blastEdgeDamage = 0.5f;
        [Tooltip("How far a blast throws an enemy in its middle, in shares of the enemy's own Knock Back Distance (less " +
                 "towards the edge, none at it). Enemies with Knock Back off (bosses that stand their ground) stay put.")]
        [Min(0f)]
        [SerializeField] private float blastKnockBack = 1.5f;
        [Tooltip("How high it hops in the middle, in shares of its own Knock Back Hop.")]
        [Min(0f)]
        [SerializeField] private float blastHop = 1.2f;
        [Tooltip("How long it lies stunned after landing, in seconds, in the middle.")]
        [Min(0f)]
        [SerializeField] private float blastStun = 0.8f;
        [Tooltip("Loose things (props, furniture, weapons) are pushed this many times as hard as each blast's own Push.")]
        [Min(0f)]
        [SerializeField] private float blastPushScale = 1.5f;

        [Header("Hit effect (every enemy)")]
        [Tooltip("The small pop shown where a hit hurts an enemy (Enemy_Hit_Pop), when there's no Hit Splash (below) or " +
                 "Keep Pop With Splash is on. Empty: none. Tools > 429 Game > Enemies > Build Enemy Hit FX makes it.")]
        [SerializeField] private GameObject hitEffect;
        [Tooltip("The bigger pop for a big hit or a knock-out (Enemy_Hit_Big). Empty: the normal pop.")]
        [SerializeField] private GameObject bigHitEffect;
        [Tooltip("Hits doing less damage than this show no pop. 1 = every hit that hurts.")]
        [Min(0f)]
        [SerializeField] private float effectMinDamage = 1f;
        [Tooltip("Only the player's hits pop (a fist, a thing they hold or just threw, a shot). Off: also a chair " +
                 "tipping over or a book falling onto an enemy.")]
        [SerializeField] private bool effectOnlyPlayerHits = true;
        [Tooltip("How big the pop is: x for a 1-damage hit, y for a 4-damage hit (in between, in proportion).")]
        [SerializeField] private Vector2 effectSize = new(0.8f, 1.3f);

        [Header("Hit splash (every enemy; user 2026-12-03)")]
        [Tooltip("The coloured splash shown where a hit hurts an enemy (Enemy_Hit_Splash: the Cartoon Splat the user picked). " +
                 "It plays instead of the pop above. Empty: the pop as before. Tools > 429 Game > Enemies > Build Enemy Hit " +
                 "Splash makes it; the other examples are in Prefabs/Enemies/Hit_FX/Splash_Examples.")]
        [SerializeField] private GameObject splashEffect;
        [Tooltip("Off (user 2026-12-03): the splash replaces the pop. On: the pop plays too.")]
        [SerializeField] private bool keepPopWithSplash;
        [Tooltip("How big the splash is: x for a 1-damage hit, y for a 4-damage hit (in between, in proportion), times the " +
                 "enemy's own Hit Effect Size.")]
        [SerializeField] private Vector2 splashSize = new(0.9f, 1.15f);
        [Tooltip("A big hit or a knock-out splashes this many times bigger (a smash: Smash Effect Size instead).")]
        [Min(1f)]
        [SerializeField] private float splashBigSize = 1.25f;
        [Tooltip("Pumpkins (and anything not named below) splash this colour. An enemy with a Hit Splash Colour " +
                 "component splashes that one's colour instead.")]
        [SerializeField] private Color pumpkinSplash = new(1f, 0.52f, 0.02f, 1f);
        [Tooltip("... and this one on Christmas, when they are snowballs and snowmen (as the snowman boss).")]
        [SerializeField] private Color snowSplash = new(0.8f, 0.9f, 1f, 1f);
        [Tooltip("Bugs (spiders, cockroaches, bees, fleas) splash this colour.")]
        [SerializeField] private Color bugSplash = new(0.55f, 0.95f, 0.12f, 1f);
        [Tooltip("Ghost balloons splash this colour.")]
        [SerializeField] private Color ghostSplash = new(0.82f, 0.95f, 1f, 1f);
        [Tooltip("On: a slime splashes its own colour (its paint or its material's, made bright), a rainbow one a new colour " +
                 "every hit. Off: Slime Splash.")]
        [SerializeField] private bool slimesOwnColour = true;
        [Tooltip("Slimes, when Slimes Own Colour is off.")]
        [SerializeField] private Color slimeSplash = new(0.45f, 0.9f, 1f, 1f);

        [Header("Stunned (mini bosses and the pumpkin boss)")]
        [Tooltip("Stars circling over the head while a mini boss is knocked back and stunned, or the pumpkin boss is " +
                 "dizzy (Stun_Stars; Tools > 429 Game > Enemies > Build Stun Stars FX makes it). Empty: none.")]
        [SerializeField] private GameObject stunStars;
        [Tooltip("How big a mini boss's ring of stars is, compared with the head it's over (1 = as wide as the head; " +
                 "0.6 since 2026-10-29). The pumpkin boss's own Dizzy Stars size isn't changed by this.")]
        [Min(0.1f)]
        [SerializeField] private float stunStarsSize = 0.6f;
        [Tooltip("Low on health, a mini boss or the pumpkin boss is hard to stun (user, 2026-11-10): below this share of " +
                 "its health, a hit stops it only Low Health Stun Chance of the time. 0 = never harder.")]
        [Range(0f, 1f)]
        [SerializeField] private float lowHealthBelow = 0.4f;
        [Tooltip("The chance a hit still stuns it then (a mini boss's knock-back, flinch and stars; the pumpkin boss's dizzy " +
                 "spell after its cyclone). One roll per hit; a hit it shrugs off still hurts, and still starts a mini " +
                 "boss's Stun Guard, so fast punches can't roll again on every hit. 1 = always, as before.")]
        [Range(0f, 1f)]
        [SerializeField] private float lowHealthStunChance = 0.35f;

        [Header("Stun-lock escape (mini bosses; user 2026-12-17: \"when enemy mini bosses feel like getting stun locks, " +
                "make them fart black smoke and run away or at least try to\")")]
        [Tooltip("Off: a mini boss never breaks out of a stun lock.")]
        [SerializeField] private bool stunLockEscape = true;
        [Tooltip("It feels stun-locked when this many hits stopped it (flinch, knock-back) within Stun Lock Window...")]
        [Min(1)]
        [SerializeField] private int stunLockStops = 3;
        [Tooltip("...or when this many hits landed on it at all (stopped or shrugged off) within Stun Lock Window.")]
        [Min(1)]
        [SerializeField] private int stunLockHits = 7;
        [Tooltip("The window, in seconds.")]
        [Min(0.5f)]
        [SerializeField] private float stunLockWindow = 4f;
        [Tooltip("After an escape, no other one for this long, in seconds.")]
        [Min(0f)]
        [SerializeField] private float stunLockCooldown = 12f;
        [Tooltip("How long it runs away, in seconds: nothing stops it meanwhile (hits still hurt).")]
        [Min(0.2f)]
        [SerializeField] private float stunLockRunSeconds = 2.2f;
        [Tooltip("How far it runs from the player, in metres.")]
        [Min(1f)]
        [SerializeField] private float stunLockRunDistance = 6f;
        [Tooltip("Its speed then, times its run speed.")]
        [Min(0.5f)]
        [SerializeField] private float stunLockRunSpeed = 1.4f;
        [Tooltip("The fart: black smoke out of its back end (Prefabs/Story/Smoke_Bomb_Black). Empty: no smoke.")]
        [SerializeField] private GameObject stunLockSmoke;
        [Tooltip("The smoke's size, times the bug's size.")]
        [Min(0.05f)]
        [SerializeField] private float stunLockSmokeSize = 0.4f;
        [Tooltip("Its sound (a toot). Empty: the bug's hit sound.")]
        [SerializeField] private AudioClip stunLockSound;

        [Header("Headshot (thrown things)")]
        [Tooltip("A thrown thing (not a fist, not a weapon in the hand) that hurts an enemy on the head knocks it out for " +
                 "this many seconds: it's shoved back and lies stunned (a boss with its Stun Guard up shrugs that part " +
                 "off). The hit's own damage is unchanged. 0 = no headshots.")]
        [Min(0f)]
        [SerializeField] private float headshotStunSeconds = 1.2f;
        [Tooltip("How far a headshot knocks it back and how high it hops (shares of a big hit's knock-back).")]
        [SerializeField] private Vector2 headshotPush = new(0.7f, 0.8f);
        [Tooltip("EXP the player gets for a headshot, on top of the enemy's own. 0 = none.")]
        [Min(0f)]
        [SerializeField] private float headshotExp = 1f;
        [Tooltip("Played on the enemy's head at a headshot, e.g. a comic bonk. One at random.")]
        [SerializeField] private AudioClip[] headshotSounds = System.Array.Empty<AudioClip>();
        [Range(0f, 1f)]
        [SerializeField] private float headshotVolume = 1f;

        // A pop lasts under half a second, so its copy is free again soon (a swarm fight needs only a few copies).
        private const float EffectSeconds = 0.6f;
        // Moved this far towards the eyes, so the enemy's own body doesn't hide half of it.
        private const float EffectTowardsEyes = 0.05f;

        private static HitSettings defaults;
        private static HitSettings shared;

        /// <summary>The numbers used when no settings asset is assigned.</summary>
        public static HitSettings Defaults
        {
            get
            {
                if (defaults == null)
                {
                    makingDefaults = true;
                    defaults = CreateInstance<HitSettings>();
                    makingDefaults = false;
                    defaults.hideFlags = HideFlags.HideAndDontSave;
                }
                return defaults;
            }
        }

        /// <summary>
        /// The game's Hit Settings asset once anything using it has loaded (every enemy and breakable points at it), else
        /// the defaults: for code with no asset of its own, e.g. the blasts.
        /// </summary>
        public static HitSettings Shared => shared != null ? shared : Defaults;

        private static bool makingDefaults;

        private void OnEnable()
        {
            if (!makingDefaults) shared = this;
        }

        /// <summary>
        /// What a hit of this power does with a weapon of this Damage (see Weapon Power, a whole number, at least 1): a
        /// normal hit does the Damage, a hard hit Hard Hit Times it (and knocks the enemy back), or Hard Throw Times it when
        /// a thrown thing is in it (Thrown); a smash (Smash Hit Power) Smash Hit Times or Smash Throw Times.
        /// </summary>
        /// <summary>
        /// Evaluate, with Flat of the Damage (Throw Power's bonus on a throw) kept out of a hard hit's or a smash's times
        /// and added after: only the thing's own damage is multiplied (user, 2026-11-22).
        /// </summary>
        public HitResult Evaluate(float power, float damage, float flat, bool thrown, bool flyingFist)
        {
            flat = Mathf.Clamp(flat, 0f, Mathf.Max(0f, damage - 1f));
            var hit = Evaluate(power, damage - flat, thrown, flyingFist);
            return hit.Damage > 0f && flat > 0f ? hit.WithDamage(hit.Damage + Whole(flat)) : hit;
        }

        public HitResult Evaluate(float power, float damage, bool thrown = false, bool flyingFist = false)
        {
            if (power < minHitPower) return new HitResult(power, 0f, false);

            damage = Mathf.Max(1f, Whole(damage));
            bool hard = power >= bigHitPower;
            if (!hard) return new HitResult(power, damage, false);
            bool smash = smashHitPower > 0f && power >= Mathf.Max(smashHitPower, bigHitPower);
            // A hard flying jab: one more (technique, user 2026-10-27), not twice; a smashing one Flying Smash Bonus more.
            if (flyingFist) return new HitResult(power, damage + (smash ? flyingSmashBonus : flyingHardBonus), true, smash);
            int times = smash ? (thrown ? smashThrowTimes : smashHitTimes) : (thrown ? hardThrowTimes : hardHitTimes);
            return new HitResult(power, damage * times, true, smash);
        }

        /// <summary>
        /// A punch's or a big hit's knock-back (x distance, y hop, z stun seconds) made a smash's: farther, higher and
        /// longer (Smash Knock, Smash Stun).
        /// </summary>
        public Vector3 SmashKnock(Vector3 knock) =>
            new Vector3(knock.x * smashKnock.x, knock.y * smashKnock.y, knock.z + smashStun);

        /// <summary>
        /// How long the player's hit that hurt an enemy freezes it, in seconds (Hit Freeze): by its step, longer for a
        /// killing blow. 0 = none.
        /// </summary>
        public float FreezeSeconds(HitResult hit, bool kill)
        {
            if (hit.Damage <= 0f) return 0f;
            float seconds = hit.IsSmash ? hitFreeze.z : hit.IsBig ? hitFreeze.y : hitFreeze.x;
            if (seconds <= 0f) return 0f;
            return kill ? seconds + killFreeze : seconds;
        }

        /// <summary>After a freeze, the same enemy isn't frozen again for this many seconds (except by a killing blow).</summary>
        public float FreezeRest => freezeRest;

        /// <summary>Blinks this enemy red (Hit Blink) for a hit that hurt it: longer for a hard hit or a smash.</summary>
        public void Blink(Component target, HitResult hit)
        {
            if (target == null || hit.Damage <= 0f || blinkColour.a <= 0f) return;
            float seconds = hit.IsSmash ? blinkSeconds.z : hit.IsBig ? blinkSeconds.y : blinkSeconds.x;
            HitBlink.Play(target.gameObject, blinkColour, blinkTint, blinkGlow, seconds);
        }

        /// <summary>The smash's crunch where it landed (on top of the enemy's own hit sound).</summary>
        public void PlaySmash(Vector3 at)
        {
            if (smashSounds == null || smashSounds.Length == 0) return;
            var clip = smashSounds[Random.Range(0, smashSounds.Length)];
            if (clip != null) AudioSource.PlayClipAtPoint(clip, at, smashVolume);
        }

        /// <summary>What a hit of this power does with a Damage of 1 (a punch): 0, 1, or a hard hit's 2.</summary>
        public HitResult Evaluate(float power) => Evaluate(power, 1f);

        /// <summary>
        /// How a punch knocks an enemy back: x = the distance (for the fist's own punch a share of the flying jab's reach,
        /// for a flying jab a share of a hard hit's knock-back), y = share of a hard hit's hop, z = stun seconds.
        /// Hurt: a punch that did damage (Hard: a hard one); otherwise a punch too weak to hurt (zero x: no shove).
        /// </summary>
        public Vector3 PunchKnock(bool hurt, bool hard, bool flyingFist = false)
        {
            if (!hurt) return new Vector3(weakPunchPush, weakPunchPush, weakPunchStun);
            if (flyingFist)
                return hard ? new Vector3(flyingPush.y, flyingHop.y, flyingStun.y) : new Vector3(flyingPush.x, flyingHop.x, flyingStun.x);
            return hard ? new Vector3(punchPush.y, punchHop.y, punchStun.y) : new Vector3(punchPush.x, punchHop.x, punchStun.x);
        }

        /// <summary>A hit that counts, normal or hard, with a weapon of this Damage (Thrown: a thrown thing is in it).</summary>
        public float HitDamage(float damage, bool hard, bool thrown = false) =>
            Mathf.Max(1f, Whole(damage)) * (hard ? (thrown ? hardThrowTimes : hardHitTimes) : 1);

        /// <summary>Whether this hit shows a pop: it hurt enough, and (with Effect Only Player Hits) the player made it.</summary>
        public bool ShowsEffect(HitResult hit, bool byPlayer)
        {
            return hit.Damage > 0f && hit.Damage >= effectMinDamage && (byPlayer || !effectOnlyPlayerHits);
        }

        /// <summary>
        /// Shows the hit effect at a point, sized by the damage, times Size (the enemy's own Hit Effect Size): the Hit
        /// Splash in the colour of Enemy (the one that was hit; see Hit Splash Colour), or, with no splash set (or Keep Pop
        /// With Splash on), the pop: the big one for a big hit.
        /// </summary>
        public void PlayEffect(Vector3 at, HitResult hit, float size = 1f, Component enemy = null)
        {
            if (splashEffect != null)
            {
                PlaySplash(at, hit, size, enemy);
                if (!keepPopWithSplash) return;
            }
            var effect = hit.IsBig && bigHitEffect != null ? bigHitEffect : hitEffect;
            if (effect == null) return;

            float scale = Mathf.Lerp(effectSize.x, effectSize.y, Mathf.InverseLerp(1f, 4f, hit.Damage)) * size;
            if (hit.IsSmash) scale *= smashEffectSize;
            var eyes = Camera.main;
            if (eyes != null) at = Vector3.MoveTowards(at, eyes.transform.position, EffectTowardsEyes);
            EffectPool.Play(effect, at, scale, EffectSeconds);
        }

        // The splash: off the enemy's surface where it was hit, turned half towards the player's eyes, so its ring of drops
        // opens across the view; coloured for the enemy.
        private void PlaySplash(Vector3 at, HitResult hit, float size, Component enemy)
        {
            float scale = Mathf.Lerp(splashSize.x, splashSize.y, Mathf.InverseLerp(1f, 4f, hit.Damage)) * size;
            scale *= hit.IsSmash ? smashEffectSize : hit.IsBig ? splashBigSize : 1f;
            var eyes = Camera.main;
            var outward = eyes != null ? (eyes.transform.position - at).normalized : Vector3.up;
            if (enemy != null)
            {
                var off = at - HitSplashColour.MiddleOf(enemy);
                if (off.sqrMagnitude > 0.0001f) outward = (off.normalized + outward).normalized;
            }
            if (outward.sqrMagnitude < 0.0001f) outward = Vector3.up;
            if (eyes != null) at = Vector3.MoveTowards(at, eyes.transform.position, EffectTowardsEyes);
            var copy = EffectPool.Play(splashEffect, at, Quaternion.LookRotation(outward), scale, EffectSeconds);
            if (copy != null && copy.TryGetComponent(out Game.VFX.HitSplashTint tint)) tint.Tint(HitSplashColour.Of(enemy, this));
        }

        public Color PumpkinSplash => pumpkinSplash;
        /// <summary>Pumpkin Splash, or the snow's on Christmas.</summary>
        public Color PlainSplash => Game.Themes.ThemeState.Is("Christmas") ? snowSplash : pumpkinSplash;
        public Color BugSplash => bugSplash;
        public Color GhostSplash => ghostSplash;
        public Color SlimeSplash => slimeSplash;
        public bool SlimesOwnColour => slimesOwnColour;

        /// <summary>
        /// What a blast of this Damage (in its middle) does to something Edge of the way out (0 = in the middle, 1 = at
        /// the edge) with this Toughness: whole, 0 = it's only pushed.
        /// </summary>
        public float BlastDamage(float damage, float edge, float toughness)
        {
            if (damage <= 0f) return 0f;
            return Whole(damage * Mathf.Lerp(1f, blastEdgeDamage, Mathf.Clamp01(edge)) / Mathf.Max(0.1f, toughness));
        }

        /// <summary>
        /// How a blast throws an enemy Edge of the way out: x = shares of its Knock Back Distance, y = shares of its hop,
        /// z = stun seconds (all less towards the edge, nothing at it).
        /// </summary>
        public Vector3 BlastKnock(float edge) => new Vector3(blastKnockBack, blastHop, blastStun) * (1f - Mathf.Clamp01(edge));

        /// <summary>Loose things are pushed this many times as hard as a blast's own Push.</summary>
        public float BlastPushScale => blastPushScale;

        /// <summary>Whether thrown things can land headshots (Headshot Stun Seconds above 0).</summary>
        public bool Headshots => headshotStunSeconds > 0f;

        /// <summary>The stars shown over a stunned boss's head (null: none), and how big (1 = the usual).</summary>
        public GameObject StunStars => stunStars;
        public float StunStarsSize => stunStarsSize;

        /// <summary>
        /// Rolls whether a boss with this share of its health left (0-1) shrugs off a stun: only below Low Health Below,
        /// and then it's stunned Low Health Stun Chance of the time. Call it once per hit.
        /// </summary>
        public bool ResistsStun(float healthShare) => healthShare < lowHealthBelow && Random.value > lowHealthStunChance;

        public bool StunLockEscape => stunLockEscape;
        public int StunLockStops => Mathf.Max(1, stunLockStops);
        public int StunLockHits => Mathf.Max(1, stunLockHits);
        public float StunLockWindow => stunLockWindow;
        public float StunLockCooldown => stunLockCooldown;
        public float StunLockRunSeconds => stunLockRunSeconds;
        public float StunLockRunDistance => stunLockRunDistance;
        public float StunLockRunSpeed => stunLockRunSpeed;
        public GameObject StunLockSmoke => stunLockSmoke;
        public float StunLockSmokeSize => stunLockSmokeSize;
        public AudioClip StunLockSound => stunLockSound;

        public float HeadshotStunSeconds => headshotStunSeconds;
        public Vector2 HeadshotPush => headshotPush;
        public float HeadshotExp => headshotExp;

        /// <summary>The headshot's sound, at the enemy's head.</summary>
        public void PlayHeadshot(Vector3 at)
        {
            if (headshotSounds.Length == 0) return;
            var clip = headshotSounds[Random.Range(0, headshotSounds.Length)];
            if (clip != null) AudioSource.PlayClipAtPoint(clip, at, headshotVolume);
        }

        /// <summary>Gets the hit splash (or the pops) ready, so the first hit doesn't stutter (once; more calls do nothing).</summary>
        public void WarmEffects()
        {
            EffectPool.Warm(splashEffect, 4);
            if (splashEffect != null && !keepPopWithSplash) return;
            EffectPool.Warm(hitEffect, 4);
            EffectPool.Warm(bigHitEffect, 2);
        }

        /// <summary>Rounds halves up (Mathf.Round rounds them to even, which would make 4.5 into 4).</summary>
        public static float Whole(float damage)
        {
            return Mathf.Floor(damage + 0.5f);
        }
    }
}
