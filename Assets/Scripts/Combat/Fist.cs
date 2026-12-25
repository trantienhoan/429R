using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Game.Combat
{
    /// <summary>
    /// Lets the player punch with an empty hand. Squeezing grip and trigger together (a fist) with nothing in that
    /// hand turns on a small invisible ball at the knuckles that follows the hand by physics, so it hits things like a
    /// held weapon does: enemies take damage by how fast the punch was (x Power; it takes several hard punches to kill a
    /// spider, and mini bosses barely feel it), loose things get pushed, and the controller rumbles. The hand itself
    /// never swells (user 2026-11-29: squeezing only pops the gloves on).
    /// Three punches thrown well do more, and fly: an echo of the fist, bigger than the fist (Fly Size), goes on the way
    /// the punch went (a jab as far as the echo is big, Jab Size Reach; a swing or an uppercut Jab Reach) and hits the
    /// first thing in its way. A jab is a fast, straight punch out where the
    /// player is looking, and flies straight ahead. A swing (a hook: the fist sweeps sideways) hits harder (Swing Power)
    /// and flies on sideways, level, the way the fist swept (a left hook sweeping to the right flies to the right). An
    /// uppercut (the fist drives upwards) hits harder (Uppercut Power), flies up, sends things flying up and away and
    /// knocks enemies back (Uppercut Push); on an enemy's head it's a knock-out (Head Power, Knock Out Seconds). A swing
    /// and an uppercut fly bigger than a jab (Big Move Size). They count the same when the fist itself lands. Which one
    /// a punch is goes by where the hand went, from the player's point of view, measured in the play area's own space, so
    /// walking and turning don't count as punching. Slow pushes and hammer fists are just punches.
    /// The Fist Size level-up stat unlocks them (Jab Unlocked, Swing Unlocked, Uppercut Unlocked; until then a punch
    /// doesn't fly; for now only the Jab unlocks, Player Level's Lock Swing And Uppercut) and makes punches hit harder
    /// and flying punches much bigger and fly farther; the glove on the hand grows only a little (Max Glove Growth).
    /// At full Fist
    /// Size (the Triple Punch, now a Double Punch: user 2026-11-28 "reduce to double punch") a jab throws two fists side
    /// by side, and a swing or an uppercut one more in a row along the punch, starting farther out and reaching farther.
    /// A fist doesn't pull things from a distance: with the trigger squeezed too, the hand only grabs what's within its
    /// reach, so making a fist while pointing at something doesn't yank it into the hand instead of punching it.
    /// Pointing (trigger let go) and squeezing the grip still pulls things from afar.
    /// A smoked boong's buff (Player Buffs) makes punches stronger for a while: with the Elon Boong the ball reaches 0.5 m
    /// past the knuckles, punches do double damage, and every punch that hits something explodes once more where it hit
    /// (Elon Boong, never hurting the player; the Explosive Fist bonus stat does that too, harder with each point); the
    /// Elon Boong (0.5 m) and the Green Boong (5 m) make every flying punch fly farther.
    /// Gloves (user, 2026-11-12: "When we press grip and trigger, we pop up a glove for really punching"): with Glove
    /// Kinds set up, a fist takes a pair of gloves (Gloves: the Knight carries one pair at the start of each run).
    /// Without them, grip + trigger does nothing: no fist, no punch, no flying punch, no swelling (the squeezed hands
    /// still count for the fist bump that opens the Level Up menu: Is Made Fist). With them, closing the fist pops a
    /// glove onto the hand (a quick scale-up with a little overshoot and a soft fwump: Glove Kinds' Pop; the hand hides
    /// under it), the glove's own punch shape (its colliders, put onto the ball's body) hits instead of the ball, Fist
    /// Size (and a swollen hot hand) grows the glove instead of the hand, and flying punches throw an echo of the glove.
    /// Letting go, it pops away and the hand is back, grabbing as always. Without Glove Kinds (or with its Need Gloves
    /// unticked and no gloves on) the bare fist punches as before. Flying punches are easier to throw with Boxing gloves
    /// (user, 2026-11-12: Glove Kinds' Easy Flying Punches: the conditions under Flying Jab, Swing and Uppercut, today's);
    /// with any other pair the harder ones under "Flying punches without easy gloves" are used (Easy Flying Punches).
    /// Goes on each controller (Left Controller, Right Controller), next to the hand model.
    /// </summary>
    [DisallowMultipleComponent]
    public class Fist : MonoBehaviour, IXRSelectFilter
    {
        [Tooltip("Multiplies the punch speed for damage, like a weapon's Power. At 1.2 a firm punch hurts small bugs, a " +
                 "hard one hurts spiders and cockroaches, and mini bosses (Toughness 5-7) barely feel it. A fist moves " +
                 "only as fast as the hand, so it stays weaker than a swung weapon.")]
        [Min(0f)]
        [SerializeField] private float power = 2.6f;
        [Tooltip("How far the grip and trigger must be squeezed (0 to 1) to make a fist.")]
        [Range(0.1f, 1f)]
        [SerializeField] private float squeeze = 0.6f;
        [Tooltip("Untick to punch with the grip alone, without the trigger.")]
        [SerializeField] private bool needTrigger = true;
        [Tooltip("Size of the fist ball, in metres (its radius), at the hand's normal size. It grows with Fist Scale.")]
        [Min(0.01f)]
        [SerializeField] private float radius = 0.055f;
        [Tooltip("Moves the fist ball from the knuckles, in the controller's own space, in metres (Z = forward).")]
        [SerializeField] private Vector3 offset = Vector3.zero;
        [Tooltip("The glove turns with the hand's own fist as its animation closes it (user 2026-11-28: \"see the animation " +
                 "of the hand, then rotate the gloves so both thumbs [are at] the same place\"): its punch side along the " +
                 "knuckles (wrist to knuckles), rolled so the glove's thumb points where the hand's thumb is. Off: turned " +
                 "with the controller, as before.")]
        [SerializeField] private bool gloveFollowsHand = true;
        [Tooltip("Turns the glove a little more on the hand (degrees, in the glove's own space: X tips the knuckles " +
                 "up/down, Y left/right, Z rolls it).")]
        [SerializeField] private Vector3 gloveTurn = Vector3.zero;
        [Tooltip("Squeeze held this long, in seconds, before the fist counts, so grabbing something doesn't punch it away first.")]
        [Min(0f)]
        [SerializeField] private float formSeconds = 0.12f;
        [Tooltip("With the trigger squeezed at least this much, the hand doesn't pull things from a distance (it's making " +
                 "a fist); it still grabs what's within its reach. 0 = fists pull things from afar too.")]
        [Range(0f, 1f)]
        [SerializeField] private float noFarGrabTrigger = 0.25f;

        [Tooltip("How much harder things made in PlayMaker feel a punch (pumpkins and the like: a Damage FSM that compares " +
                 "collisionForce in a Check force state). They were tuned for swung weapons (10-15), and a fist only " +
                 "moves 3-6 metres per second: punch speed x this is what they get. 1 = no help.")]
        [Min(1f)]
        [SerializeField] private float pumpkinForce = 2.6f;

        [Tooltip("How hard a punch sends loose things flying, like a throw: the thing leaves at the punch's speed x this. " +
                 "1 = as fast as the fist, 0 = only the bump physics gives by itself. Heavy things give way less: up to " +
                 "Mass 1,000 in full, 100,000 a third of it, 1,000,000 or more not at all (Push Weight).")]
        [Min(0f)]
        [SerializeField] private float punchPush = 1.5f;

        [Header("Fist Size")]
        [Tooltip("The fist flying punches are sized from, in ball sizes (Radius): 1.25 = a quarter bigger. The hand " +
                 "itself never grows (user 2026-11-29: \"remove the function that make holding grip and trigger make a " +
                 "fist bigger, doing that only can pop out the gloves\").")]
        [Min(1f)]
        [SerializeField] private float fistScale = 1.5f;
        [Tooltip("The most Fist Size grows the glove on the hand (0.15 = 15% bigger), however many points (user " +
                 "2026-11-29: \"make the gloves on hand increase not too much, only the fist that fly out bigger much " +
                 "and reach out further\"). Glove Size Per Point on Player Level is how much a point; a swollen hot " +
                 "hand swells on top for a while (Hot Hands).")]
        [Min(0f)]
        [SerializeField] private float maxGloveGrowth = 0.15f;
        [Tooltip("A short rumble when the fist forms, so the player feels it's ready to punch. 0 = none.")]
        [Range(0f, 1f)]
        [SerializeField] private float formRumble = 0.2f;

        [Header("Flying Jab")]
        [Tooltip("A fast, straight punch flies on past the fist and hits what's in front, farther than the arm reaches. " +
                 "Untick to turn it off.")]
        [SerializeField] private bool flyingJab = true;
        [Tooltip("How fast the fist must move at its fastest, in metres per second, for the punch to count as a jab: it " +
                 "lands as hard as a flying jab and is graded for Perfect Jab. To fly it must also reach Fly Speed and Jab " +
                 "Travel. An easy punch is about 2-3, a snappy jab 4-6. This and the other flying-punch conditions here " +
                 "(Top Jab Speed, Jab Seconds, Jab Straightness, Jab Aim, Swing Speed, Uppercut Speed) are the easy ones, " +
                 "with Boxing gloves (user, 2026-11-12); other gloves use the harder ones under Flying punches without easy gloves.")]
        [Min(0.5f)]
        [SerializeField] private float jabSpeed = 2.6f;
        [Tooltip("How fast a jab must be at its fastest to fly, in metres per second (user 2026-11-29: \"right now it's " +
                 "feel too easy to fly out punches\"). A slower jab still lands as a jab. Other gloves use Hard Fly Speed.")]
        [Min(0.5f)]
        [SerializeField] private float flySpeed = 3.4f;
        [Tooltip("How far the fist must travel in a jab, in metres, for it to fly (from getting going to snapping to a " +
                 "stop), so a short poke doesn't fly. Other gloves use Hard Jab Travel.")]
        [Min(0.05f)]
        [SerializeField] private float jabTravel = 0.22f;
        [Tooltip("A jab this fast or faster (and straight, and aimed) flies the farthest.")]
        [Min(0.5f)]
        [SerializeField] private float topJabSpeed = 5f;
        [Tooltip("How far past the fist a flying swing or uppercut goes, in metres: x for a just-good-enough one, y for a " +
                 "perfect one. A flying jab flies its own size instead (Jab Size Reach). The perfect one, grown with Fist " +
                 "Size, also sets how far a closed punch's combo knocks a bug back.")]
        [SerializeField] private Vector2 jabReach = new(0.4f, 0.75f);
        [Tooltip("How far a flying jab flies from where the hand stopped, in its own sizes (user, 2026-11-10: \"if the " +
                 "fist size = 15cm, then the flying fist can fly 15cm\"): 1 = as far as it is big, measured from its look " +
                 "(the copy of the glove or hand, Fist Size growth included) as it's thrown. Fist Size takes it farther " +
                 "still, up to Max Reach Scale times at full Fist Size (user 2026-11-29: \"reach out further\"). The " +
                 "boongs' extra reach comes on top.")]
        [Min(0.1f)]
        [SerializeField] private float jabSizeReach = 1f;
        [Tooltip("Longest the punch may take, in seconds, from starting to move to snapping to a stop. Slower pushes don't fly.")]
        [Min(0.05f)]
        [SerializeField] private float jabSeconds = 0.4f;
        [Tooltip("How straight the punch must be: 1 = a perfectly straight line. Swings, hooks and hammer fists curve, so " +
                 "they don't fly.")]
        [Range(0.5f, 1f)]
        [SerializeField] private float jabStraightness = 0.75f;
        [Tooltip("How far from where the player is looking the punch may go, in degrees.")]
        [Range(10f, 90f)]
        [SerializeField] private float jabAim = 60f;
        [Tooltip("A jab this good or better counts as a perfect jab (the bonus round's board counts them): 0 = just good " +
                 "enough, 1 = at Top Jab Speed, dead straight, right where the player looks. Counted whether or not jabs fly yet.")]
        [Range(0f, 1f)]
        [SerializeField] private float perfectJab = 0.8f;
        [Tooltip("How hard a flying punch hits (a jab, a swing, an uppercut), compared with the fist itself hitting at " +
                 "the punch's top speed; a jab that lands with the fist itself hits this hard too. 1 = the same.")]
        [Min(0f)]
        [SerializeField] private float jabPower = 1.8f;
        [Tooltip("Optional sound when a punch flies, e.g. a whoosh.")]
        [SerializeField] private AudioClip jabSound;
        [Tooltip("More sounds for a flying punch: each punch plays one of these or Jab Sound at random, never the same " +
                 "one twice in a row (user, 2026-10-29: \"1 sound is too boring\").")]
        [SerializeField] private AudioClip[] moreJabSounds;
        [Tooltip("Its pitch, at random between these, so flying punches don't all sound the same.")]
        [SerializeField] private Vector2 jabPitch = new(0.94f, 1.06f);

        [Header("Flying Punches (grow with the Fist Size level-up stat)")]
        [Tooltip("How big a flying jab is compared with the fist (at Fist Scale), before Fist Size: 1.3 = a third bigger. " +
                 "Each Fist Size point makes it much bigger (Flying Fist Size Per Point on Player Level).")]
        [Min(0.5f)]
        [SerializeField] private float flySize = 1.3f;
        [Tooltip("The biggest a flying jab gets compared with the fist (at Fist Scale), however much Fist Size (with the " +
                 "Green Boong's on top), so it never fills the view. Swings and uppercuts are Big Move Size times this; a " +
                 "swollen hot hand's (Hot Hands: Swollen Hand) swell for a while on top of it.")]
        [Min(0.5f)]
        [SerializeField] private float maxFlySize = 4f;
        [Tooltip("A flying swing and a flying uppercut are this many times as big as a flying jab.")]
        [Min(1f)]
        [SerializeField] private float bigMoveSize = 1.35f;
        [Tooltip("At full Fist Size, flying punches go this many times as far as when the Jab is unlocked: a swing or " +
                 "an uppercut Jab Reach x this, a jab its own size x Jab Size Reach x this (user 2026-11-29: \"reach out " +
                 "further\"); in between, step by step. A closed punch's combo knock-back grows the same way.")]
        [Min(1f)]
        [SerializeField] private float maxReachScale = 2.5f;
        [Tooltip("Double Punch (full Fist Size; was the Triple Punch): a jab's two fists fan out this many degrees apart.")]
        [Range(0f, 45f)]
        [SerializeField] private float tripleJabSpread = 10f;
        [Tooltip("Double Punch: a swing's or an uppercut's 2nd fist reaches this share farther than the 1st (0.5 = 1.5x " +
                 "as far). It also starts a fist's width farther out.")]
        [Min(0f)]
        [SerializeField] private float tripleReach = 0.5f;
        [Tooltip("The burst at the wrist of a flying punch, riding along with it (it leaves no trail behind and goes when " +
                 "the punch does), e.g. Flying_Punch_Shockwave (or Smoke_Blast). Its star flash (a part called Star, or for " +
                 "Smoke_Blast the system on its root) shows only with Explosive Fist points; it burns red while the hands " +
                 "are hot (Hot Hands). Empty: none.")]
        [FormerlySerializedAs("flyTrailPuff")]
        [SerializeField] private GameObject wristSmoke;
        [Tooltip("How big that burst is for a flying punch the size of the fist; bigger flying punches have a bigger one " +
                 "(Flying_Punch_Shockwave is made in metres: 1; Smoke_Blast: 0.004).")]
        [FormerlySerializedAs("flyTrailSize")]
        [Min(0f)]
        [SerializeField] private float wristSmokeSize = 1f;

        [Header("Swing")]
        [Tooltip("A fast sideways sweep of the fist (a hook) hits harder, and flies on sideways, level, the way the fist " +
                 "swept. Untick to turn it off.")]
        [SerializeField] private bool swing = true;
        [Tooltip("How fast the fist must sweep at its fastest, in metres per second, to count as a swing.")]
        [Min(0.5f)]
        [SerializeField] private float swingSpeed = 3.2f;
        [Tooltip("How much harder a swing hits than a plain punch of the same speed, when the fist lands and when it flies.")]
        [Min(1f)]
        [SerializeField] private float swingPower = 1.6f;

        [Header("Uppercut")]
        [Tooltip("A fast drive of the fist upwards sends loose things flying, up and away, knocks enemies back with a " +
                 "high hop, and flies on upwards. Untick to turn it off.")]
        [SerializeField] private bool uppercut = true;
        [Tooltip("How fast the fist must rise at its fastest, in metres per second, to count as an uppercut.")]
        [Min(0.5f)]
        [SerializeField] private float uppercutSpeed = 2.8f;
        [Tooltip("How much harder an uppercut hits than a plain punch of the same speed, when the fist lands and when it flies.")]
        [Min(1f)]
        [SerializeField] private float uppercutPower = 1.6f;
        [Tooltip("How much harder an uppercut sends things flying than a plain punch (Punch Push x this), and how much " +
                 "higher a knocked-back enemy hops.")]
        [Min(1f)]
        [SerializeField] private float uppercutPush = 2f;
        [Tooltip("An uppercut that lands on an enemy's head is a knock-out: an extra hit this many times as strong as the " +
                 "punch, thrown back farther and higher.")]
        [Min(1f)]
        [SerializeField] private float headPower = 2.5f;
        [Tooltip("How long a knocked-out enemy lies stunned, in seconds, before it gets up again (bosses that stand their " +
                 "ground only take the damage).")]
        [Min(0f)]
        [SerializeField] private float knockOutSeconds = 2.5f;

        [Header("Bare fists (user, 2026-11-18)")]
        [Tooltip("Without gloves on (while the game wants gloves), a fist still punches, but only taps: 1 damage a hit, " +
                 "never a hard one, no flying punches, no blasts. It still shoves and stuns. Off: no gloves, no punching.")]
        [SerializeField] private bool bareFists = true;

        [Header("Flying punches without easy gloves (harder; user, 2026-11-12)")]
        [Tooltip("With gloves whose kind hasn't Easy Flying Punches (Glove Kinds: all but Boxing), a punch must be this fast " +
                 "to fly (instead of Jab Speed), so flying punches feel easier with Boxing gloves (user: \"with Boxing gloves " +
                 "we can feel it's easier\"). A perfect jab (Perfect Jab) is judged against these too. The fist's own hit " +
                 "doesn't change.")]
        [Min(0.5f)]
        [SerializeField] private float hardJabSpeed = 3.2f;
        [Tooltip("Instead of Fly Speed: how fast a jab must be at its fastest to fly, in metres per second.")]
        [Min(0.5f)]
        [SerializeField] private float hardFlySpeed = 4f;
        [Tooltip("Instead of Jab Travel: how far a jab must travel to fly, in metres.")]
        [Min(0.05f)]
        [SerializeField] private float hardJabTravel = 0.25f;
        [Tooltip("Instead of Top Jab Speed: a jab this fast or faster flies the farthest.")]
        [Min(0.5f)]
        [SerializeField] private float hardTopJabSpeed = 6f;
        [Tooltip("Instead of Jab Seconds: the longest a jab may take, from starting to move to snapping to a stop.")]
        [Min(0.05f)]
        [SerializeField] private float hardJabSeconds = 0.32f;
        [Tooltip("Instead of Jab Straightness: how straight a jab must be (1 = a perfectly straight line).")]
        [Range(0.5f, 1f)]
        [SerializeField] private float hardJabStraightness = 0.85f;
        [Tooltip("Instead of Jab Aim: how far from where the player is looking a jab may go, in degrees.")]
        [Range(10f, 90f)]
        [SerializeField] private float hardJabAim = 40f;
        [Tooltip("Instead of Swing Speed: how fast the fist must sweep to count as a swing.")]
        [Min(0.5f)]
        [SerializeField] private float hardSwingSpeed = 3.8f;
        [Tooltip("Instead of Uppercut Speed: how fast the fist must rise to count as an uppercut.")]
        [Min(0.5f)]
        [SerializeField] private float hardUppercutSpeed = 3.4f;

        [Header("Input (left empty: the hand model's own)")]
        [SerializeField] private InputActionProperty grip;
        [SerializeField] private InputActionProperty trigger;

        [Header("Feel")]
        [Tooltip("Shown where a good punch lands: a flying punch, or the fist itself landing a swing, an uppercut or " +
                 "anything at Jab Speed or faster (e.g. Smoke_Blast). It plays at the hit from copies kept ready (Effect Pool). " +
                 "Not on enemies, which show their own hit pop (Hit Settings). Empty: none.")]
        [SerializeField] private GameObject goodPunchEffect;
        [Tooltip("Size of that effect, compared with its prefab.")]
        [Min(0.01f)]
        [SerializeField] private float goodPunchEffectSize = 0.5f;
        [Tooltip("Played where a punch (the fist or a flying one) lands on anything, e.g. fist_bump_punch. Empty: none.")]
        [SerializeField] private AudioClip punchHitSound;
        [Tooltip("Its loudness: x for the slowest punch that counts, y from Jab Speed on.")]
        [SerializeField] private Vector2 punchHitVolume = new(0.45f, 0.9f);
        [Tooltip("Its pitch, at random between these, so punches don't all sound the same.")]
        [SerializeField] private Vector2 punchHitPitch = new(0.9f, 1.12f);
        [Tooltip("Shown where the closed fist itself lands on anything (not on enemies, which show their own hit pop, nor " +
                 "on the other fist), the harder the punch the bigger (user, 2026-10-29): Fist_Punch_Impact, the fist " +
                 "bump's hit laid flat on the surface in front of the knuckles, sparks bursting out of it (Tools > 429 " +
                 "Game > Player > Build Fist Punch Impact). Its Z axis is turned out of the surface. Flying punches keep " +
                 "the Good Punch Effect. Empty: the fist shows the Good Punch Effect too.")]
        [SerializeField] private GameObject impactEffect;
        [Tooltip("Size of the impact, compared with its prefab: x for the softest punch that counts, y from Impact Top " +
                 "Speed on (1 = a fist bump's hit).")]
        [SerializeField] private Vector2 impactSize = new(0.35f, 1.5f);
        [Tooltip("A punch this hard (metres per second, counting how much harder a jab, a swing or an uppercut lands) " +
                 "shows the biggest impact.")]
        [Min(1.5f)]
        [SerializeField] private float impactTopSpeed = 9f;
        [Tooltip("Pitch of the Punch Hit Sound at Impact Top Speed, compared with a soft punch: under 1 is deeper, so " +
                 "hard punches sound heavier.")]
        [Range(0.5f, 1f)]
        [SerializeField] private float hardPunchPitch = 0.85f;

        [Header("Elon Boong (a smoked boong's buff, see Player Buffs) and Explosive Fist (a bonus stat)")]
        [Tooltip("While the Elon Boong buff is on, or with Explosive Fist points, every punch that hits something explodes " +
                 "once more where it hit (each Explosive Fist point is one Boong Blast Damage), with " +
                 "these effects (the bottles': Flash_round_yellow, Hit_Blast, Smoke_Blast). Empty: the Good Punch Effect. " +
                 "Tools > 429 Game > Player > Set Up Boong Buffs fills them in.")]
        [SerializeField] private GameObject[] boongBlastEffects = System.Array.Empty<GameObject>();
        [Tooltip("Size of those effects, compared with their prefabs (made for a blast about 2 m across).")]
        [Min(0.01f)]
        [SerializeField] private float boongBlastEffectSize = 0.3f;
        [SerializeField] private AudioClip boongBlastSound;
        [Range(0f, 1f)]
        [SerializeField] private float boongBlastVolume = 0.45f;
        [Tooltip("How far that explosion reaches, in metres.")]
        [Min(0.05f)]
        [SerializeField] private float boongBlastRadius = 0.6f;
        [Tooltip("Health everything in it loses, on top of the punch (which does double damage while the buff is on). It " +
                 "never hurts the player.")]
        [Min(0f)]
        [SerializeField] private float boongBlastDamage = 1f;
        [Tooltip("How fast it pushes loose things away, in metres per second.")]
        [Min(0f)]
        [SerializeField] private float boongBlastPush = 2f;
        [Tooltip("Shortest time between two of these explosions from one hand, in seconds (a Triple Punch's three fists " +
                 "landing together explode once).")]
        [Min(0f)]
        [SerializeField] private float boongBlastEvery = 0.2f;
        [Tooltip("Explosive Fist: each point cuts the time before the hand can throw another flying punch by this share " +
                 "(0.25 = 25% a point: 0.25 s, then 0.19, 0.13, 0.06 s at 3 points).")]
        [Range(0f, 0.33f)]
        [SerializeField] private float explosiveFistFaster = 0.25f;

        // Where the fist is when the bones can't be found: a little in front of the controller.
        private static readonly Vector3 FallbackPoint = new(0f, -0.01f, 0.05f);
        // Farther than this from the hand (stuck on a wall), the ball jumps back to it. So it does when the point it
        // follows jumps this far in one step (a snap turn, a teleport), instead of sweeping across.
        private const float SnapDistance = 0.3f;
        private const float MaxSpeed = 25f;
        // The Elon Boong reach: the ball moves out from the knuckles (and catches up after being held back) only this
        // much faster than the hand itself moves, in metres per second, so closing a fist or turning the hand next to
        // something isn't a punch (below what PlayMaker breakables and the tip board count as a hit).
        private const float ReachOutSpeed = 2f;
        // The play area turning or moving more than this in one physics step is a snap turn or a teleport, not walking.
        private const float RigJumpDegrees = 5f;
        private const float RigJumpDistance = 0.1f;
        // A pooled effect copy is busy this long after it starts, in seconds (Effect Pool's Lifetime).
        private const float EffectBusySeconds = 3f;
        // Most copies of each Elon Boong explosion effect made ready at load.
        private const int MaxBoongBlastCopies = 15;
        // The fist's impact: over in this many seconds (Fist_Bump_Impact's longest part, the stars, lasts 0.55 s), so a
        // copy is free again soon; copies made ready at load (two hands punching a wall as fast as they can); this far
        // off the surface it hit, in metres.
        private const float ImpactSeconds = 0.8f;
        private const int ImpactCopies = 6;
        private const float ImpactOffSurface = 0.015f;
        // Things this close to the hand, in metres, are within its reach (the same as Gentle Far Grab's far distance).
        private const float Reach = 0.4f;
        // A punch starts when the hand moves this fast (metres per second)...
        private const float StrokeSpeed = 1f;
        // ...and snaps when it slows to this share of its top speed (or comes back).
        private const float SnapShare = 0.45f;
        // The fist travels at least this far in a jab, a swing or an uppercut, in metres.
        private const float MoveTravel = 0.15f;
        // A swing may be this far off sideways, and an uppercut this far off straight up, in degrees.
        private const float SwingAngle = 50f;
        private const float UppercutAngle = 45f;
        // Longest a swing or an uppercut may take, in seconds (they travel farther than a jab).
        private const float LongMoveSeconds = 0.7f;
        // Shortest time between two flying punches from one hand (Explosive Fist makes it shorter, never under the min).
        private const float FlyCooldown = 0.25f;
        private const float MinFlyCooldown = 0.05f;
        // Fewest flying fists one hand may have out at once (a Double Punch is 2); punches that fly far allow more (Max
        // Flyers). Past it, the one nearest the end of its flight is thrown again.
        private const int MinFlyers = 9;
        // How fast the flying fist flies, in metres per second; its damage is worked out from the punch's own speed.
        private const float FlySpeed = 8f;
        // How far behind a flying fist's middle its wrist smoke sits, in its ball's radii.
        private const float WristBehind = 1.5f;
        // Punches slower than this (metres per second) don't send things flying, and nothing leaves faster than Max.
        // A hand moving slower than this (metres per second) isn't punching: no rumble, push, puff or pumpkin help.
        private const float MinPunchSpeed = 1f;
        private const float MinPushSpeed = 1.5f;
        private const float MaxPushSpeed = 14f;

        private static readonly List<Fist> fists = new();

        /// <summary>The fists on the controllers now (enabled ones).</summary>
        public static IReadOnlyList<Fist> All => fists;

        /// <summary>
        /// Every collider of every fist: its ball (glove shape included) and all its flying fists, flying or waiting
        /// switched off in the pool (2026-12-03: a punched Fairy shape or a sword air blade must fly through them).
        /// </summary>
        public static void CollidersOfAllFists(List<Collider> into)
        {
            foreach (var fist in fists)
            {
                if (fist == null) continue;
                if (fist.body != null) into.AddRange(fist.body.GetComponentsInChildren<Collider>(true));
                foreach (var flyer in fist.flyers)
                    if (flyer != null) into.AddRange(flyer.GetComponentsInChildren<Collider>(true));
            }
        }

        private InputAction gripAction;
        private InputAction triggerAction;
        private readonly List<IXRSelectInteractor> interactors = new();
        private readonly List<NearFarInteractor> nearFars = new();
        private XRBaseInputInteractor rumbler;
        private Transform knuckleA;
        private Transform knuckleB;
        private Transform palm;
        private Transform pinky;
        // The hand's thumb (its middle and last joints) and the glove's own thumb, the way it points from the glove's
        // punch axis in the glove's space (from its mesh, made with the glove).
        private Transform thumbMid;
        private Transform thumbTip;
        private Vector3 gloveThumb = Vector3.up;
        // The glove's turn on the controller (Glove Follows Hand): the hand's fist, or the controller's own.
        private Quaternion gloveLocalTurn = Quaternion.identity;
        private Rigidbody body;
        private SphereCollider ball;
        private WeaponPower weapon;
        private float squeezedSince = -1f;
        private bool closed;
        private Transform handModel;
        private SkinnedMeshRenderer handSkin;
        // The farthest a flying jab of this hand has been sent, in metres (Max Flyers).
        private float jabFlight;
        // Flying fists, made when first needed and used again once they've stopped.
        private readonly List<FlyingFist> flyers = new();
        private readonly List<Collider> playerParts = new();
        // The punch being thrown, in the play area's space (the controller's parent).
        private bool hasLastHand;
        private Vector3 lastHand;
        private Vector3 handVelocity;
        private bool stroking;
        // The last punch is still carrying on the same way: the next one starts once the hand has settled or turned.
        private bool followingThrough;
        private Vector3 lastStrokeDirection;
        private Move strokeMove;
        private float strokeMoveUntil;
        private Vector3 strokeStart;
        private float strokeStartTime;
        private float strokePath;
        private float strokePeak;
        // How good the stroke is: as its move, and as a jab (whether or not jabs fly yet; -1: it isn't one).
        private float strokeQuality;
        private float strokeJab = -1f;
        // Which stroke it is (both hands count up together), so the flying fists of one punch count as one.
        private int strokeId;
        private static int strokeCount;
        private float lastBallHit = -1f;
        private float nextFly;
        private float nextPuff;
        private float nextBoongBlast;
        // The punch hit sound: where it plays from (made on first use), and when it may play again (a hit can be
        // reported several times in one step).
        private AudioSource punchSpeaker;
        private float nextPunchSound;
        private const float PunchSoundEvery = 0.08f;
        // The flying punch sound played last (either hand), so the next one is another.
        private static AudioClip lastJabSound;
        private readonly List<AudioClip> jabSounds = new();
        // The Elon Boong's explosion effects: Boong Blast Effects, or the Good Punch Effect when that's empty.
        private GameObject[] boongEffects;
        // The Elon Boong reach: how far out from the knuckles the ball is now (world space, moving out at Reach Out
        // Speed), and the point it followed last physics step.
        private Vector3 reachOut;
        private Vector3 lastTarget;
        // The play area (the controller's parent) at the last physics step, to tell a snap turn or teleport.
        private bool hasArea;
        private Matrix4x4 lastArea;
        private Quaternion lastAreaTurn;
        private Vector3 lastAreaPosition;

        // Gloves (user, 2026-11-12). The hand is squeezed into a fist, punching or not (the fist bump counts it).
        private bool formed;
        // The glove on this hand (a copy of the worn kind's, under the controller), the kind it's from and its own
        // scale, and what it hits with: its colliders, copied onto the ball's body (Glove Shape).
        private Transform glove;
        private GloveKinds.Kind gloveKind;
        private Vector3 gloveScale = Vector3.one;
        private Transform gloveShape;
        private readonly List<Collider> gloveColliders = new();
        private readonly List<Renderer> gloveLooks = new();
        private float shapeSize = -1f;
        // How thick its punch shape is (as a ball's radius), in its own units.
        private float gloveRadius = 0.06f;
        // Popping on (true) or away; how far (0 hidden, 1 its size, past 1 overshooting), from where, since when.
        private bool gloveUp;
        private float gloveShow;
        private float gloveFrom;
        private float gloveAt;
        // A pair just picked up shows on the empty hand until then (it doesn't punch).
        private float showGloveUntil = -1f;
        // The hand model's own looks (hidden under the glove), and whether they're hidden now.
        private readonly List<Renderer> handLooks = new();
        private bool handHidden;
        private AudioSource gloveSpeaker;
        private float nextGloveSound;
        private const float GloveSoundEvery = 0.06f;
        private float nextGlovePuff;
        private const float GlovePuffEvery = 0.15f;
        // The pop's back-easing strength, worked out once for each overshoot.
        private static float popOvershootFor = -1f;
        private static float popEase;

        private enum Move { None, Jab, Swing, Uppercut }

        /// <summary>
        /// The flying punches the Fist Size level-up stat has unlocked (Player Level sets them from the points spent).
        /// Locked, a punch doesn't fly: a fast straight one, a sideways sweep or an upward drive is just a punch. Locked
        /// again each time the game starts, until the save is read.
        /// </summary>
        public static bool JabUnlocked { get; set; }
        public static bool SwingUnlocked { get; set; }
        public static bool UppercutUnlocked { get; set; }
        /// <summary>Full Fist Size: every flying punch throws two fists (the Double Punch; the name stays Triple Punch in
        /// the code and the saves).</summary>
        public static bool TriplePunch { get; set; }

        /// <summary>A punch that landed (the fist itself, or a flying one), for whoever counts punches.</summary>
        public struct PunchLanded
        {
            /// <summary>What it hit.</summary>
            public Collider Hit;
            /// <summary>
            /// The stroke it came from: one punch can throw three flying fists, or bounce the fist twice. 0 = no stroke
            /// (the fist just bumped into it fast enough).
            /// </summary>
            public int Stroke;
            /// <summary>A jab at least Perfect Jab good.</summary>
            public bool Perfect;
            /// <summary>The hand (its Fist) that threw it.</summary>
            public Fist By;
            /// <summary>How hard it landed: the punch's speed in metres per second (a flying one's hit speed).</summary>
            public float Speed;
            /// <summary>A flying fist landed it (not the hand's own fist).</summary>
            public bool Flying;
        }

        /// <summary>Raised for every punch that lands, e.g. for the bonus round's board.</summary>
        public static event System.Action<PunchLanded> Landed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetUnlocks()
        {
            JabUnlocked = false;
            SwingUnlocked = false;
            UppercutUnlocked = false;
            TriplePunch = false;
            Landed = null;
        }

        // Each move is thrown only when it's switched on here and unlocked.
        private bool CanJab => flyingJab && JabUnlocked;
        private bool CanSwing => swing && SwingUnlocked;
        private bool CanUppercut => uppercut && UppercutUnlocked;

        // The punch the hand is throwing right now (or has just thrown), for when the fist itself lands.
        private Move CurrentMove => stroking || Time.time < strokeMoveUntil ? strokeMove : Move.None;

        /// <summary>Whether the hand is a fist right now (it punches).</summary>
        public bool IsFist => closed;

        /// <summary>
        /// Whether the hand is squeezed into a fist right now (grip and trigger, holding nothing), punching or not: without
        /// gloves it doesn't punch, but two of these still bump (Fist Bump: the Level Up menu).
        /// </summary>
        public bool IsMadeFist => formed;

        /// <summary>Where the fist's knuckles are (the middle of its punching ball).</summary>
        public Vector3 Knuckles => FistPoint();

        /// <summary>
        /// How big the fist's punching ball is right now (its radius, in metres); with a glove on, how thick the glove's
        /// punch shape is.
        /// </summary>
        public float BallSize => closed && GloveMode ? gloveRadius * GloveWorldScale : radius;

        /// <summary>The glove on this hand (its look; null without gloves). It shows while the fist is closed.</summary>
        public Transform Glove => glove;

        /// <summary>Whether a glove shows on this hand right now (popping on, on, or popping away).</summary>
        public bool GloveShowing => glove != null && glove.gameObject.activeSelf;

        // The fist punches with a glove: gloves are worn and this hand's glove is made.
        private bool GloveMode => gloveKind != null && glove != null;

        /// <summary>
        /// Whether flying punches use the easy conditions now (user, 2026-11-12): with a pair whose kind has Easy Flying
        /// Punches (Boxing), or with no gloves on (punching then takes none, as before the gloves). With any other pair,
        /// the harder ones (Flying punches without easy gloves).
        /// </summary>
        public bool EasyFlyingPunches => Gloves.Worn == null || Gloves.Worn.easyFlyingPunches;

        // The flying-punch conditions in use (Easy Flying Punches): the easy set or the harder one.
        private float JabSpeedNow => EasyFlyingPunches ? jabSpeed : hardJabSpeed;
        private float FlySpeedNow => EasyFlyingPunches ? flySpeed : hardFlySpeed;
        private float JabTravelNow => EasyFlyingPunches ? jabTravel : hardJabTravel;
        private float TopJabSpeedNow => EasyFlyingPunches ? topJabSpeed : hardTopJabSpeed;
        private float JabSecondsNow => EasyFlyingPunches ? jabSeconds : hardJabSeconds;
        private float JabStraightnessNow => EasyFlyingPunches ? jabStraightness : hardJabStraightness;
        private float JabAimNow => EasyFlyingPunches ? jabAim : hardJabAim;
        private float SwingSpeedNow => EasyFlyingPunches ? swingSpeed : hardSwingSpeed;
        private float UppercutSpeedNow => EasyFlyingPunches ? uppercutSpeed : hardUppercutSpeed;

        // How big the glove is (1 = its own size): Fist Size grows it a little, up to Max Glove Growth (user 2026-11-29:
        // "make the gloves on hand increase not too much"), and a swollen hot hand more for a while (Hot Hands).
        private float GloveGrowth =>
            (1f + Mathf.Min(Game.Leveling.PlayerLevel.FistSizeBonus, maxGloveGrowth)) * HotHands.SizeOf(this);

        // The glove's world scale when it's fully on (its own scale, grown, on the controller).
        private float GloveWorldScale => Mathf.Abs(gloveScale.x) * GloveGrowth * Mathf.Abs(transform.lossyScale.x);

        // Which hand this is: its interactor's (Left or Right), else by the controller's name ("Left Controller").
        public bool IsLeftHand
        {
            get
            {
                if (rumbler != null && rumbler.handedness != InteractorHandedness.None) return rumbler.handedness == InteractorHandedness.Left;
                return name.IndexOf("Left", System.StringComparison.OrdinalIgnoreCase) >= 0;
            }
        }

        // A collider of a fist's ball (its glove's punch shape) or of a flying fist stands for its body.
        private static Component BodyOf(Component thing) =>
            thing is Collider collider && collider.attachedRigidbody != null ? collider.attachedRigidbody : thing;

        /// <summary>How fast the hand itself is moving, in the play area's space (walking and turning left out).</summary>
        public Vector3 HandVelocity => handVelocity;

        /// <summary>
        /// Which way the palm faces, in world space (a unit vector): from the hand's bones (the middle knuckle out from the
        /// palm, across the knuckles from the little finger to the index); without them, the controller's side (the OpenXR
        /// grip: +X out of the left palm, -X out of the right).
        /// </summary>
        public Vector3 PalmFacing
        {
            get
            {
                if (palm != null && knuckleA != null && knuckleB != null && pinky != null)
                {
                    var punch = knuckleB.position - palm.position;
                    var across = knuckleA.position - pinky.position;
                    var facing = IsLeftHand ? Vector3.Cross(across, punch) : Vector3.Cross(punch, across);
                    if (facing.sqrMagnitude > 1e-10f) return facing.normalized;
                }
                return IsLeftHand ? transform.right : -transform.right;
            }
        }

        /// <summary>A rumble in this hand, e.g. for a fist bump (not damage: silent while Hit Buzz's Only Damage is on).</summary>
        public void Buzz(float strength, float seconds)
        {
            HitBuzz.Other(rumbler, strength, seconds);
        }

        /// <summary>A damage buzz in this hand (Hit Buzz), for a hit that hurts something without Enemy Hit Damage (the
        /// sparring man).</summary>
        public void DamageBuzz(float damage) => HitBuzz.Buzz(rumbler, damage);

        /// <summary>A punch stopped by this hand's glove (the boxing man's, Hit Buzz Blocked): a buzz in this hand.</summary>
        public void BlockBuzz(float strength, float seconds) => HitBuzz.Blocked(rumbler, strength, seconds);

        /// <summary>Whether this hand has a controller to buzz (none: the Editor's PC controls without a headset).</summary>
        public bool CanBuzz => rumbler != null;

        /// <summary>The hand (its interactor, which buzzes) behind this fist ball or flying fist, or null.</summary>
        public static XRBaseInputInteractor HandOf(Component thing)
        {
            thing = BodyOf(thing);
            return thing != null && thing.TryGetComponent<Punch>(out var punch) && punch.owner != null ? punch.owner.rumbler : null;
        }

        // Power (it used to grow with the old Power bonus stat, which is Strong Grip now: held weapons only).
        private float Power => power;

        /// <summary>The Fist (hand) a punching ball or flying fist belongs to; null for anything else.</summary>
        public static Fist OwnerOf(Component thing)
        {
            thing = BodyOf(thing);
            return thing != null && thing.TryGetComponent<Punch>(out var punch) ? punch.owner : null;
        }

        /// <summary>
        /// The punch this fist ball or flying fist is part of now (the same number for the ball and all its flying fists;
        /// see PunchLanded.Stroke); 0 for a weapon, or a fist that isn't punching.
        /// </summary>
        public static int StrokeOf(Component thing)
        {
            thing = BodyOf(thing);
            if (thing == null) return 0;
            if (thing.TryGetComponent<FlyingFist>(out var flyer)) return flyer.Stroke;
            var owner = OwnerOf(thing);
            return owner != null && (owner.stroking || Time.time < owner.strokeMoveUntil) ? owner.strokeId : 0;
        }

        /// <summary>
        /// Whether this is a fist's punching ball (it has a Weapon Power like a weapon, but it's a hand), a glove's punch
        /// shape on it, or a flying fist.
        /// </summary>
        public static bool IsFistBall(Component thing)
        {
            thing = BodyOf(thing);
            return thing != null && thing.TryGetComponent<Punch>(out _);
        }

        /// <summary>
        /// Whether this is a bare fist's ball (user, 2026-11-18): the game wants gloves and this hand has none on, so its
        /// punch only taps: 1 damage a hit, never a hard one, no Hot Hands bonus (Enemy Hit Damage), no flying punches, no
        /// blast, no Elon Boong double. The shove and stun stay.
        /// </summary>
        public static bool IsBareFist(Component thing)
        {
            var owner = OwnerOf(thing);
            return owner != null && owner.Bare && !IsFlyingFist(thing);
        }

        // No glove on this hand while the game wants gloves: a bare fist (Bare Fists).
        private bool Bare => glove == null && Gloves.Required;

        /// <summary>
        /// How far a closed punch's combo reaches, in metres: a punch knocks a bug back a share of this (Enemy Hit Damage).
        /// It's the perfect Jab Reach grown with Fist Size, plus the boongs' extra reach: the flying jab's reach from before
        /// jabs flew their own size, kept apart so the knock-back stays as it was (user, 2026-11-10).
        /// </summary>
        public static float ComboReach
        {
            get
            {
                var fist = fists.Count > 0 ? fists[0] : null;
                if (fist == null) return 0.75f;
                return Mathf.Max(fist.jabReach.x, fist.jabReach.y) *
                       Mathf.Lerp(1f, fist.maxReachScale, Game.Leveling.PlayerLevel.PunchReachGrowth) + Game.Leveling.PlayerBuffs.FlyReach;
            }
        }

        /// <summary>Whether this is a flying punch (a jab carried on ahead of the fist), not the fist's own ball.</summary>
        public static bool IsFlyingFist(Component thing)
        {
            thing = BodyOf(thing);
            return thing != null && thing.TryGetComponent<FlyingFist>(out _);
        }

        /// <summary>The hand's model (its skin), once the fist has found it.</summary>
        public SkinnedMeshRenderer HandSkin => handSkin;

        /// <summary>
        /// Adds what looks like this hand: its model, its glove (with gloves on) and its flying punches' echoes (Hot Hands
        /// makes them glow, Paint Bees paints them).
        /// </summary>
        public void CollectHandRenderers(List<Renderer> into)
        {
            if (handSkin != null) into.Add(handSkin);
            foreach (var look in gloveLooks)
            {
                if (look != null) into.Add(look);
            }
            foreach (var flyer in flyers)
            {
                if (flyer == null) continue;
                if (flyer.echoLook != null) into.Add(flyer.echoLook);
                foreach (var look in flyer.gloveEchoLooks)
                {
                    if (look != null) into.Add(look);
                }
            }
        }

        private void Awake()
        {
            var hand = GetComponentInChildren<AnimateHandOnInput>(true);
            gripAction = Pick(grip, hand != null ? hand.gripAnimationAction : default);
            triggerAction = Pick(trigger, hand != null ? hand.pinchAnimationAction : default);
            if (gripAction == null) Debug.LogWarning($"[Fist] '{name}' has no grip input, so it can't make a fist.", this);
            if (hand != null)
            {
                handModel = hand.transform;
                handSkin = handModel.GetComponentInChildren<SkinnedMeshRenderer>(true);
                // What hides under a glove: the hand model's meshes (not effects added to it later).
                foreach (var look in handModel.GetComponentsInChildren<Renderer>(true))
                {
                    if (look is SkinnedMeshRenderer || look is MeshRenderer) handLooks.Add(look);
                }
            }

            GetComponentsInChildren(true, interactors);
            GetComponentsInChildren(true, nearFars);
            rumbler = GetComponentInChildren<XRBaseInputInteractor>(true);
            FindKnuckles();
            MakeBall();
            // Ready at load, so the first good punch doesn't stutter.
            Game.EffectPool.Warm(goodPunchEffect);
            Game.EffectPool.Warm(impactEffect, ImpactCopies);
            // The Elon Boong's explosions too, with enough copies for a hand blasting as often as it may (Boong Blast
            // Every) for as long as a copy stays busy, so the first Elon fight doesn't make them mid-punch. The other
            // hand and the bottles share them, so nothing more is made for those.
            boongEffects = HasAny(boongBlastEffects) ? boongBlastEffects : new[] { goodPunchEffect };
            int copies = Mathf.Clamp(Mathf.CeilToInt(EffectBusySeconds / Mathf.Max(boongBlastEvery, 0.01f)), 1, MaxBoongBlastCopies);
            foreach (var effect in boongEffects) Game.EffectPool.Warm(effect, copies);
        }

        private static bool HasAny(GameObject[] things)
        {
            if (things == null) return false;
            foreach (var thing in things)
            {
                if (thing != null) return true;
            }
            return false;
        }

        private void OnEnable()
        {
            fists.Add(this);
            // Both fists up in front of the face make a guard shield (user 2026-11-29).
            GuardShield.Ensure(this);
            // The fairy hands: grip only = Fairy Finger, trigger only = Fairy Light (user 2026-12-03).
            FairyHand.Ensure(this);
            foreach (var nearFar in nearFars) nearFar.selectFilters.Add(this);
            if (body != null) body.gameObject.SetActive(true);
            Gloves.PickedUp += OnGlovesPickedUp;
        }

        private void OnDisable()
        {
            Gloves.PickedUp -= OnGlovesPickedUp;
            fists.Remove(this);
            foreach (var nearFar in nearFars)
            {
                if (nearFar != null) nearFar.selectFilters.Remove(this);
            }
            Open();
            formed = false;
            if (body != null) body.gameObject.SetActive(false);
            foreach (var flyer in flyers)
            {
                if (flyer != null) flyer.gameObject.SetActive(false);
            }
            // The glove off at once, the hand back.
            gloveUp = false;
            gloveShow = 0f;
            showGloveUntil = -1f;
            if (glove != null) glove.gameObject.SetActive(false);
            HideHand(false);
            stroking = false;
            strokeMove = Move.None;
            hasLastHand = false;
        }

        private void OnDestroy()
        {
            if (body != null) Destroy(body.gameObject);
            if (punchSpeaker != null) Destroy(punchSpeaker.gameObject);
            if (glove != null) Destroy(glove.gameObject);
            foreach (var flyer in flyers)
            {
                if (flyer != null) Destroy(flyer.gameObject);
            }
        }

        // A pair was just picked up: the glove pops onto this hand for a moment, if it's empty, so the player sees it.
        private void OnGlovesPickedUp(GloveKinds.Kind kind)
        {
            var settings = Gloves.Kinds;
            if (settings != null && settings.ShowOnPickupSeconds > 0f) showGloveUntil = Time.time + settings.ShowOnPickupSeconds;
        }

        /// <summary>
        /// The hand is squeezed into a fist right now (grip, and the trigger if Need Trigger), holding nothing. Unlike
        /// Is Fist it's read from the buttons at once, so it also works while the game is paused (a notice up).
        /// </summary>
        public bool Squeezing => GripNow >= squeeze && (!needTrigger || triggerAction == null || TriggerNow >= squeeze) && !Holding();

        /// <summary>
        /// Set while the game runs by the Editor's PC controls (Game.Locomotion.PcControls, no headset): the grip and the
        /// trigger read as these instead of the controller's. Below 0 = the controller's (always, in VR and in builds).
        /// </summary>
        [System.NonSerialized] public float manualGrip = -1f;
        [System.NonSerialized] public float manualTrigger = -1f;

        /// <summary>How far the grip is squeezed now, 0 to 1 (the PC controls' value in the Editor).</summary>
        public float GripValue => GripNow;
        /// <summary>How far the trigger is squeezed now, 0 to 1 (the PC controls' value in the Editor).</summary>
        public float TriggerValue => TriggerNow;
        /// <summary>Whether this hand holds something (a weapon, a lollipop, ...).</summary>
        public bool IsHolding => Holding();

        private float GripNow => manualGrip >= 0f ? manualGrip : Read(gripAction);
        private float TriggerNow => manualTrigger >= 0f ? manualTrigger : Read(triggerAction);

        private void Update()
        {
            bool squeezing = GripNow >= squeeze && (!needTrigger || triggerAction == null || TriggerNow >= squeeze);
            if (!squeezing || Holding())
            {
                squeezedSince = -1f;
                formed = false;
                Open();
            }
            else
            {
                if (squeezedSince < 0f) squeezedSince = Time.time;
                if (Time.time - squeezedSince >= formSeconds) formed = true;
            }
            // Gloves (user, 2026-11-12): this hand's glove of the pair worn (a new pair, or none once a new run starts).
            // Gloves changing under a closed fist open it; it closes again with the new ones.
            if (gloveKind != Gloves.Worn)
            {
                Open();
                MakeGlove(Gloves.Worn);
            }
            // A fist punches for real with gloves on (or when punching takes no gloves); without, Bare Fists still punches a
            // little (user, 2026-11-18: "can we still do a little damage when we make a fist without calling out gloves").
            if (formed && !closed && (Gloves.CanPunch || bareFists)) Close();
            ShowGlove();
            WatchPunches();
        }

        // After the hand's animation: the glove sits at the knuckles, turned with the hand's fist (Glove Follows Hand).
        private void LateUpdate()
        {
            if (glove == null || !glove.gameObject.activeSelf) return;
            glove.localPosition = transform.InverseTransformPoint(FistPoint());
            TurnGlove();
            glove.localRotation = gloveLocalTurn;
        }

        // The glove's turn on the controller: the hand's own fist (wrist to knuckles = its punch side, pinky's knuckle to
        // the index's = its thumb side), then Glove Turn; without those bones, the controller's own turn.
        private void TurnGlove()
        {
            var extra = Quaternion.Euler(gloveTurn);
            if (gloveFollowsHand && palm != null && knuckleB != null)
            {
                var punch = knuckleB.position - palm.position;
                // Where the hand's thumb is, round the punch axis (its middle and last joints, as the fist closes them);
                // without thumb bones, the knuckles' row (little finger to index).
                Vector3 thumb;
                if (thumbMid != null && thumbTip != null)
                    thumb = Vector3.ProjectOnPlane((thumbMid.position + thumbTip.position) * 0.5f - palm.position, punch);
                else
                    thumb = knuckleA != null && pinky != null ? knuckleA.position - pinky.position : transform.up;
                if (punch.sqrMagnitude > 1e-6f && thumb.sqrMagnitude > 1e-6f && Vector3.Cross(punch, thumb).sqrMagnitude > 1e-8f)
                {
                    // The glove's own thumb (Glove Thumb) onto the hand's.
                    var gloveFrame = Quaternion.LookRotation(Vector3.forward, gloveThumb);
                    gloveLocalTurn = Quaternion.Inverse(transform.rotation) * Quaternion.LookRotation(punch, thumb) * Quaternion.Inverse(gloveFrame) * extra;
                    return;
                }
            }
            gloveLocalTurn = extra;
        }

        private void FixedUpdate()
        {
            // With a glove the punch shape turns with the hand (a ball needn't).
            if (closed && GloveMode)
            {
                body.rotation = transform.rotation * gloveLocalTurn;
                FitGloveShape();
            }
            if (closed)
            {
                if (!GloveMode) ball.radius = radius;
                // Only the hand's own movement hits: walking, turning or being carried along with a still fist adds
                // to how fast the ball goes, but not to the punch.
                float ballSpeed = body.linearVelocity.magnitude;
                weapon.Power = ballSpeed > 0.01f ? Power * Mathf.Clamp01(handVelocity.magnitude / ballSpeed) : Power;
                // A jab lands as hard as a flying jab; a swing and an uppercut land harder.
                weapon.Power *= LandedPower(CurrentMove);
            }
            // The Elon Boong buff: punches do double damage (not a bare fist's: that does 1).
            weapon.boost = Bare ? 1f : Game.Leveling.PlayerBuffs.PunchDamage;
            CarryOnRigJump();
            // ...and the ball reaches out past the knuckles, along the hand (0 without the buff), but only at Reach Out
            // Speed on top of the hand's own movement: closing a fist or turning the hand doesn't throw it out.
            var hand = FistPoint();
            if (closed)
                reachOut = Vector3.MoveTowards(reachOut, transform.forward * Game.Leveling.PlayerBuffs.PunchReach, ReachOutSpeed * Time.fixedDeltaTime);
            var target = hand + reachOut;
            var gap = target - body.position;
            var targetStep = target - lastTarget;
            lastTarget = target;
            float snap = SnapDistance + reachOut.magnitude;
            if (!closed || gap.sqrMagnitude > snap * snap || targetStep.sqrMagnitude > SnapDistance * SnapDistance)
            {
                // Back to the hand, never straight out to the reach, so it can't jump through a wall: it goes out by
                // physics from there, slowly again.
                body.position = hand;
                body.linearVelocity = Vector3.zero;
                reachOut = Vector3.zero;
                lastTarget = hand;
                return;
            }
            var velocity = Vector3.ClampMagnitude(gap / Time.fixedDeltaTime, MaxSpeed);
            bool reaching = reachOut != Vector3.zero;
            // Reaching out, the ball never moves faster than the point it follows plus Reach Out Speed, so after being
            // held back (by a wall, by something it rests on) it doesn't shoot out to catch up.
            if (reaching) velocity = Vector3.ClampMagnitude(velocity, targetStep.magnitude / Time.fixedDeltaTime + ReachOutSpeed);
            body.linearVelocity = velocity;
            // Reaching out (just closed, or the hand turning) the ball moves faster than the hand does: only the hand's
            // own speed hits, measured against the speed it's about to move at.
            if (reaching)
            {
                float newSpeed = body.linearVelocity.magnitude;
                if (newSpeed > 0.01f)
                    weapon.Power = Mathf.Min(weapon.Power, Power * Mathf.Clamp01(handVelocity.magnitude / newSpeed) * LandedPower(CurrentMove));
            }
        }

        // A snap turn or a teleport moves the whole play area at once (a hand near the face can jump less than Snap
        // Distance): the ball jumps along with it, so it doesn't sweep through the air to catch up and hit whatever is
        // on the way. Walking and smooth turning move the play area a little each step and are left to the physics.
        private void CarryOnRigJump()
        {
            var area = transform.parent;
            if (area == null) return;
            var now = area.localToWorldMatrix;
            var turn = area.rotation;
            if (hasArea && (Quaternion.Angle(turn, lastAreaTurn) > RigJumpDegrees ||
                            (area.position - lastAreaPosition).sqrMagnitude > RigJumpDistance * RigJumpDistance))
            {
                var carry = now * lastArea.inverse;
                body.position = carry.MultiplyPoint3x4(body.position);
                lastTarget = carry.MultiplyPoint3x4(lastTarget);
                reachOut = carry.MultiplyVector(reachOut);
            }
            lastArea = now;
            lastAreaTurn = turn;
            lastAreaPosition = area.position;
            hasArea = true;
        }

        // Called by the ball (or the flying fist) when it hits something: what the punch does besides the damage
        // enemies take from the hit itself, and a buzz if it hurt something (Hit Buzz).
        private void OnPunch(Collision collision, FlyingFist flyer, Rigidbody hitter)
        {
            bool flying = flyer != null;
            var move = flying ? flyer.Thrown : CurrentMove;
            // The fist counts only as fast as the hand itself moves (in the play area), so walking into things with a
            // fist held out isn't a punch.
            float punchSpeed = flying ? flyer.HitSpeed : Mathf.Min(collision.relativeVelocity.magnitude, handVelocity.magnitude);
            if (!flying)
            {
                if (punchSpeed < MinPunchSpeed) return;
                // The fist itself landed: that punch already hit, so it doesn't fly on too.
                lastBallHit = Time.time;
                // A jab lands as hard as a flying jab, a swing and an uppercut harder (a flying one already has this in
                // its speed).
                punchSpeed *= LandedPower(move);
            }
            PlayPunchHit(collision, punchSpeed);
            bool stroke = flying || stroking || Time.time < strokeMoveUntil;
            Landed?.Invoke(new PunchLanded
            {
                Hit = collision.collider,
                Stroke = flying ? flyer.Stroke : stroke ? strokeId : 0,
                Perfect = flying ? flyer.Perfect : stroke && strokeJab >= perfectJab,
                By = this,
                Speed = punchSpeed,
                Flying = flying,
            });
            HelpPlayMaker(collision, punchSpeed);
            Push(collision, punchSpeed, flyer, move);
            float puff = 1f;
            // (A bare fist only taps: no knock-outs.)
            if (move == Move.Uppercut && !Bare)
            {
                // Enemies walk by themselves and can't be pushed by physics: an uppercut knocks them back, hopping high,
                // and on the head it knocks them out.
                var enemy = collision.collider.GetComponentInParent<EnemyHitDamage>();
                // Furniture just takes the punch (and is pushed above); knock-outs are for enemies.
                if (enemy != null && !enemy.IsFurniture)
                {
                    var point = collision.contactCount > 0 ? collision.GetContact(0).point : collision.transform.position;
                    if (enemy.IsHead(point))
                    {
                        // A knock-out that hurt: the strongest buzz.
                        if (enemy.KnockOut(punchSpeed * Power * headPower, 1.5f, uppercutPush * 1.5f, knockOutSeconds, WeaponPower.DamageOf(hitter), point))
                        {
                            HitBuzz.Buzz(rumbler, 6f, true);
                            // A knock-out that killed it: the kill thump just after.
                            if (enemy.IsDead && enemy.CountsAsKill) HitBuzz.Killed(rumbler, 6f);
                        }
                        puff = 2f;
                    }
                    else
                    {
                        enemy.KnockBack(1f, uppercutPush);
                    }
                }
            }
            // The Elon Boong's explosion has its own smoke, so the good punch's puff isn't shown on top. The fist itself
            // shows the impact, as big as the punch was hard.
            bool blasted = BoongBlast(collision, hitter);
            if (!blasted && !flying && impactEffect != null) ShowImpact(collision, punchSpeed);
            else if (!blasted && (flying || move != Move.None || punchSpeed >= jabSpeed)) ShowGoodPunch(collision, puff);
            // The hand buzzes only if the punch hurt something, as hard as it hurt (Hit Buzz): enemies and furniture with
            // Enemy Hit Damage report it themselves; PlayMaker breakables are watched for a moment.
            HitBuzz.Watch(collision, hitter);
        }

        // A thump where the punch landed (Punch Hit Sound), louder the faster it was; not when the two fists meet (the
        // Fist Bump has its own).
        private void PlayPunchHit(Collision collision, float punchSpeed)
        {
            if (punchHitSound == null || Time.time < nextPunchSound || IsFistBall(collision.rigidbody)) return;
            nextPunchSound = Time.time + PunchSoundEvery;
            if (punchSpeaker == null)
            {
                var speaker = new GameObject($"{name} Punch Hit Sound");
                punchSpeaker = speaker.AddComponent<AudioSource>();
                punchSpeaker.playOnAwake = false;
                punchSpeaker.spatialBlend = 1f;
            }
            punchSpeaker.transform.position = collision.contactCount > 0 ? collision.GetContact(0).point : collision.transform.position;
            // Harder punches a little deeper (Hard Punch Pitch), so they sound heavier.
            punchSpeaker.pitch = Random.Range(punchHitPitch.x, punchHitPitch.y) * Mathf.Lerp(1f, hardPunchPitch, Strength(punchSpeed));
            float loud = Mathf.InverseLerp(MinPunchSpeed, jabSpeed, punchSpeed);
            punchSpeaker.PlayOneShot(punchHitSound, Mathf.Lerp(punchHitVolume.x, punchHitVolume.y, loud));
        }

        // PlayMaker breakables measure a hit by its speed alone, set for swung weapons, so a punch only ever shook
        // them. A punch counts as Pumpkin Force times faster: the force is put in and the check done again (Play Maker
        // Hits; also when the FSM heard the collision first and turned it down by its speed).
        private void HelpPlayMaker(Collision collision, float punchSpeed)
        {
            if (pumpkinForce <= 1f) return;
            var hit = collision.rigidbody != null ? collision.rigidbody.gameObject : collision.gameObject;
            // Enemy Hit Damage already counts the punch (by its speed and the fist's power): not twice.
            if (hit.TryGetComponent<EnemyHitDamage>(out _)) return;
            // How hard it was, not how much damage it does: the Elon Boong's double damage doesn't make it harder.
            PlayMakerHits.Judge(hit, collision, punchSpeed * pumpkinForce);
        }

        // Sends a loose thing off the way the punch was going, as a throw would: the fist's ball alone is light and
        // only nudges heavy things. An uppercut sends it harder, up and away. The heavier the thing, the less it gives
        // way (Push Weight). Things held in a hand, and things that don't move by physics, are left alone.
        private void Push(Collision collision, float punchSpeed, FlyingFist flyer, Move move)
        {
            var thing = collision.rigidbody;
            if (punchPush <= 0f || thing == null || thing.isKinematic || punchSpeed < MinPushSpeed) return;
            float share = PushWeight.Share(thing);
            if (share <= 0f) return;
            if (thing.TryGetComponent(out XRGrabInteractable grab) && grab.isSelected) return;

            Vector3 direction;
            if (flyer != null) direction = flyer.Direction;
            else if (handVelocity.sqrMagnitude > 0.25f)
                direction = (transform.parent != null ? transform.parent.TransformDirection(handVelocity) : handVelocity).normalized;
            else if (collision.contactCount > 0) direction = -collision.GetContact(0).normal;
            else return;

            float push = punchPush;
            if (move == Move.Uppercut)
            {
                push *= uppercutPush;
                direction = (direction * 0.5f + Vector3.up).normalized;
            }
            // Up to that speed along the punch, not on top of what the bump already gave it.
            float wanted = Mathf.Min(punchSpeed * push, MaxPushSpeed) * share;
            float has = Vector3.Dot(thing.linearVelocity, direction);
            if (has >= wanted) return;
            var at = collision.contactCount > 0 ? collision.GetContact(0).point : thing.worldCenterOfMass;
            thing.AddForceAtPosition(direction * (wanted - has), Vector3.Lerp(at, thing.worldCenterOfMass, 0.7f), ForceMode.VelocityChange);
        }

        // The Elon Boong buff, and the Explosive Fist bonus stat: a punch (the fist's own or a flying one) that hits anything
        // explodes once more where it hit, a small blast that hurts and pushes what's around it but never the player. Each
        // Explosive Fist point is one Boong Blast Damage (the buff alone: one; its leftover: one, for some punches). Once per
        // Boong Blast Every per hand, as a hit can be reported several times in one step (so the leftover rolls once a
        // hit). True if it went off.
        private bool BoongBlast(Collision collision, Rigidbody hitter)
        {
            // A bare fist (no gloves on) only taps: no blast.
            if (Bare && !IsFlyingFist(hitter)) return false;
            if (Time.time < nextBoongBlast) return false;
            nextBoongBlast = Time.time + boongBlastEvery;
            int power = Mathf.Max(Game.Leveling.PlayerBuffs.PunchExplodes() ? 1 : 0, Game.Leveling.PlayerLevel.ExplosiveFist);
            if (power <= 0) return false;
            var at = collision.contactCount > 0 ? collision.GetContact(0).point : collision.transform.position;
            Game.Weapons.Blast.Explode(at, boongBlastRadius, boongBlastDamage * power, boongBlastPush, hitter, boongEffects,
                boongBlastSound, boongBlastVolume, null, false, boongBlastEffectSize);
            return true;
        }

        // A puff where a good punch landed (bigger for a knock-out); the copy is destroyed after it has played. Not on
        // enemies: they show their own small pop where a hit hurts them (Enemy Hit Damage), and nothing for one that didn't.
        // Ones with Hide Hit Effect ticked (room doors, the start pumpkin) still get the puff.
        private void ShowGoodPunch(Collision collision, float scale)
        {
            if (goodPunchEffect == null || Time.time < nextPuff || ShowsOwnHit(collision)) return;
            nextPuff = Time.time + 0.15f;
            var at = collision.contactCount > 0 ? collision.GetContact(0).point : collision.transform.position;
            Game.EffectPool.Play(goodPunchEffect, at, goodPunchEffectSize * scale);
        }

        // The fist itself landing: the fist bump's hit (Impact Effect), from small for a soft punch to Impact Size's
        // biggest at Impact Top Speed. Not where the two fists meet (the Fist Bump shows its own).
        private void ShowImpact(Collision collision, float punchSpeed)
        {
            if (Time.time < nextPuff || IsFistBall(collision.rigidbody) || ShowsOwnHit(collision)) return;
            nextPuff = Time.time + 0.15f;
            var at = collision.contactCount > 0 ? collision.GetContact(0).point : collision.transform.position;
            float size = Mathf.Lerp(impactSize.x, impactSize.y, Strength(punchSpeed));
            // Laid flat on the surface it hit, just off it, in front of the knuckles (user: the fist should hide it), so
            // the wall doesn't cut it off either. Its Z points out of the surface, towards the fist.
            var outward = body.position - at;
            var normal = collision.contactCount > 0 ? collision.GetContact(0).normal : outward;
            if (Vector3.Dot(normal, outward) < 0f) normal = -normal;
            if (normal.sqrMagnitude < 0.000001f) normal = -transform.forward;
            normal.Normalize();
            Game.EffectPool.Play(impactEffect, at + normal * ImpactOffSurface, Quaternion.LookRotation(normal), size, ImpactSeconds);
        }

        // How hard a punch was, from 0 (the softest that counts) to 1 (Impact Top Speed and up).
        private float Strength(float punchSpeed) => Mathf.InverseLerp(MinPunchSpeed, impactTopSpeed, punchSpeed);

        // Enemies show their own small pop where a hit hurts them (Enemy Hit Damage; furniture and ones with Hide Hit
        // Effect don't), and a chase pumpkin its own block (Touch Only Damage).
        private static bool ShowsOwnHit(Collision collision)
        {
            if (collision.collider == null) return false;
            var enemy = collision.collider.GetComponentInParent<EnemyHitDamage>();
            if (enemy != null && enemy.ShowsOwnHitPop) return true;
            return collision.collider.GetComponentInParent<TouchOnlyDamage>() != null;
        }

        private void Close()
        {
            closed = true;
            // Power and size are read each time, so they can be changed while playing.
            weapon.Power = Power;
            weapon.boost = Bare ? 1f : Game.Leveling.PlayerBuffs.PunchDamage;
            ball.radius = radius;
            // Starts right at the hand, so it doesn't sweep through whatever is between (with the Elon Boong it then
            // reaches out slowly).
            var hand = FistPoint();
            body.position = hand;
            body.linearVelocity = Vector3.zero;
            reachOut = Vector3.zero;
            lastTarget = hand;
            // With a glove, its punch shape hits (turned with the hand); bare, the ball.
            if (GloveMode)
            {
                TurnGlove();
                body.rotation = transform.rotation * gloveLocalTurn;
                SetGloveShape(true);
            }
            else
            {
                ball.enabled = true;
            }
            // (Silent while Hit Buzz's Only Damage is on: the user's rule, controllers buzz only for damage dealt.)
            if (formRumble > 0f) HitBuzz.Other(rumbler, formRumble, 0.05f);
        }

        private void Open()
        {
            if (!closed) return;
            closed = false;
            if (ball != null) ball.enabled = false;
            SetGloveShape(false);
        }

        // The glove of this kind for this hand (Glove Kinds: its Left or Right): its look under the controller, hidden
        // until the fist closes, and its colliders moved onto the ball's body as its punch shape (Glove Shape: off until
        // then; a glove without colliders punches with a ball as big as the bare fist's). None: no gloves.
        private void MakeGlove(GloveKinds.Kind kind)
        {
            DropGlove();
            gloveKind = kind;
            var prefab = kind != null ? kind.For(IsLeftHand) : null;
            if (prefab == null || body == null) return;
            glove = Instantiate(prefab, transform, false).transform;
            glove.name = $"Glove ({prefab.name})";
            gloveThumb = GloveThumb(glove);
            gloveScale = prefab.transform.localScale;
            int layer = handSkin != null ? handSkin.gameObject.layer : gameObject.layer;
            foreach (var part in glove.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = layer;

            gloveShape = new GameObject("Glove Shape").transform;
            gloveShape.SetParent(body.transform, false);
            foreach (var collider in glove.GetComponentsInChildren<Collider>(true))
            {
                var copy = Gloves.CopyCollider(collider, gloveShape, glove);
                if (copy != null) gloveColliders.Add(copy);
                collider.enabled = false;
                Destroy(collider);
            }
            if (gloveColliders.Count == 0)
            {
                var round = gloveShape.gameObject.AddComponent<SphereCollider>();
                round.radius = radius * fistScale / Mathf.Max(0.0001f, Mathf.Abs(gloveScale.x));
                gloveColliders.Add(round);
            }
            // Like the ball: tagged a weapon (PlayMaker's collision checks), on its layer, off until the fist closes, and
            // never bumping into the player or the other fist.
            foreach (var part in gloveShape.GetComponentsInChildren<Transform>(true))
            {
                part.gameObject.tag = body.gameObject.tag;
                part.gameObject.layer = body.gameObject.layer;
            }
            foreach (var collider in gloveColliders)
            {
                collider.enabled = false;
                IgnorePlayer(collider);
            }
            gloveRadius = Mathf.Max(0.01f, Gloves.ShapeRadius(gloveColliders, gloveShape));
            glove.GetComponentsInChildren(true, gloveLooks);
            // The pop's puff ready (both hands may pop at once), so the first one doesn't stutter.
            var popSettings = Gloves.Kinds;
            if (popSettings != null && popSettings.PopPuff != null) Game.EffectPool.Warm(popSettings.PopPuff, 2);
            shapeSize = -1f;
            gloveUp = false;
            gloveShow = 0f;
            glove.gameObject.SetActive(false);
        }

        // Which way the glove's thumb points from its punch axis (its Z), in its own space: the middle of its highest
        // part along Y (the thumb stands out on that side; the glove models have it at +Y). +Y when it can't tell.
        private static Vector3 GloveThumb(Transform glove)
        {
            var points = new List<Vector3>();
            foreach (var filter in glove.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = filter.sharedMesh;
                if (mesh == null || !mesh.isReadable) continue;
                foreach (var v in mesh.vertices) points.Add(glove.InverseTransformPoint(filter.transform.TransformPoint(v)));
            }
            if (points.Count == 0) return Vector3.up;
            float top = float.MinValue, bottom = float.MaxValue;
            foreach (var q in points) { top = Mathf.Max(top, q.y); bottom = Mathf.Min(bottom, q.y); }
            float from = top - (top - bottom) * 0.15f;
            var sum = Vector2.zero;
            int count = 0;
            foreach (var q in points)
            {
                if (q.y < from) continue;
                sum += new Vector2(q.x, q.y);
                count++;
            }
            var dir = count > 0 ? new Vector3(sum.x / count, sum.y / count, 0f) : Vector3.up;
            return dir.sqrMagnitude > 1e-8f ? dir.normalized : Vector3.up;
        }

        // Takes this hand's glove away (no gloves now, or another pair): the hand is back.
        private void DropGlove()
        {
            HideHand(false);
            if (glove != null) Destroy(glove.gameObject);
            if (gloveShape != null) Destroy(gloveShape.gameObject);
            glove = null;
            gloveShape = null;
            gloveKind = null;
            gloveColliders.Clear();
            gloveLooks.Clear();
            gloveUp = false;
            gloveShow = 0f;
        }

        // The glove's punch shape on or off (on: sized as the glove is, and kept from bumping into the player, which a
        // collider switched off may forget).
        private void SetGloveShape(bool on)
        {
            if (gloveShape == null) return;
            if (on)
            {
                shapeSize = -1f;
                FitGloveShape();
            }
            foreach (var collider in gloveColliders)
            {
                if (collider == null) continue;
                collider.enabled = on;
                if (on) IgnorePlayer(collider);
            }
        }

        // The punch shape as big as the glove when it's fully on (not while it pops); resized only when that changed.
        private void FitGloveShape()
        {
            if (gloveShape == null) return;
            float size = GloveWorldScale;
            if (Mathf.Abs(size - shapeSize) < 0.005f * Mathf.Max(size, 0.01f)) return;
            shapeSize = size;
            gloveShape.localScale = Vector3.one * size;
        }

        // The glove pops on while the fist is closed (or for a moment after a pair is picked up, Show On Pickup Seconds)
        // with a little overshoot and a fwump, and pops away when it opens; the hand hides under it once it's half on.
        private void ShowGlove()
        {
            if (glove == null) return;
            var settings = Gloves.Kinds;
            bool want = (closed && GloveMode) || (Time.time < showGloveUntil && !Holding());
            if (want != gloveUp)
            {
                gloveUp = want;
                gloveFrom = gloveShow;
                gloveAt = Time.time;
                PlayGloveSound(want, settings);
                if (want) PuffGlove(settings);
            }
            if (gloveUp)
            {
                float seconds = settings != null ? settings.PopSeconds : 0.14f;
                float t = Mathf.Clamp01((Time.time - gloveAt) / seconds);
                gloveShow = Mathf.LerpUnclamped(gloveFrom, 1f, PopCurve(t, settings != null ? settings.PopOvershoot : 0.2f));
            }
            else
            {
                float seconds = settings != null ? settings.AwaySeconds : 0.09f;
                float t = Mathf.Clamp01((Time.time - gloveAt) / seconds);
                gloveShow = Mathf.Lerp(gloveFrom, 0f, t * t);
            }
            bool visible = gloveShow > 0.001f;
            if (glove.gameObject.activeSelf != visible) glove.gameObject.SetActive(visible);
            HideHand(gloveUp && gloveShow >= 0.5f);
            if (!visible) return;
            glove.localScale = gloveScale * (GloveGrowth * gloveShow);
            glove.localPosition = transform.InverseTransformPoint(FistPoint());
            glove.localRotation = gloveLocalTurn;
        }

        // From 0 to 1, shooting past 1 by Overshoot on the way (a back ease-out: 1 + (s+1)(t-1)^3 + s(t-1)^2, whose peak
        // is 1 + 4s^3 / (27 (s+1)^2); s is found for the overshoot asked).
        private static float PopCurve(float t, float overshoot)
        {
            if (t >= 1f) return 1f;
            if (overshoot != popOvershootFor)
            {
                popOvershootFor = overshoot;
                float low = 0f, high = 20f;
                for (int i = 0; i < 30; i++)
                {
                    float s = (low + high) * 0.5f;
                    if (4f * s * s * s / (27f * (s + 1f) * (s + 1f)) < overshoot) low = s;
                    else high = s;
                }
                popEase = (low + high) * 0.5f;
            }
            float u = t - 1f;
            return 1f + (popEase + 1f) * u * u * u + popEase * u * u;
        }

        // The hand model hides under the glove (its meshes only: embers and paint drips on it keep showing).
        private void HideHand(bool hide)
        {
            if (hide == handHidden) return;
            handHidden = hide;
            foreach (var look in handLooks)
            {
                if (look != null) look.forceRenderingOff = hide;
            }
        }

        // A puff of smoke as the glove pops on (user, 2026-11-18: "make a smoke pop out whenever the glove pop out"):
        // Glove Kinds' Pop Puff at the knuckles, as big as the glove (Fist Size grows it too).
        private void PuffGlove(GloveKinds settings)
        {
            if (settings == null || settings.PopPuff == null || Time.time < nextGlovePuff) return;
            nextGlovePuff = Time.time + GlovePuffEvery;
            Game.EffectPool.Play(settings.PopPuff, FistPoint(), settings.PopPuffSize * GloveWorldScale);
        }

        // The glove's soft fwump as it pops on, a lighter one as it pops away (Glove Kinds' sounds), from the hand.
        private void PlayGloveSound(bool on, GloveKinds settings)
        {
            var clip = settings == null ? null : on ? settings.PopSound : settings.AwaySound;
            if (clip == null || Time.time < nextGloveSound) return;
            nextGloveSound = Time.time + GloveSoundEvery;
            if (gloveSpeaker == null)
            {
                gloveSpeaker = new GameObject("Glove Sound").AddComponent<AudioSource>();
                gloveSpeaker.transform.SetParent(transform, false);
                gloveSpeaker.playOnAwake = false;
                gloveSpeaker.spatialBlend = 1f;
                gloveSpeaker.dopplerLevel = 0f;
            }
            gloveSpeaker.transform.position = FistPoint();
            gloveSpeaker.pitch = (on ? 1f : settings.AwayPitch) * Random.Range(0.94f, 1.06f);
            gloveSpeaker.PlayOneShot(clip, on ? settings.PopVolume : settings.AwayVolume);
        }

        // Watches the hand for punches. A punch is one stroke: the hand gets going, then stops short (the snap) or
        // comes back. Positions are in the play area's space (the controller's parent), so walking and turning don't
        // count as punching.
        private void WatchPunches()
        {
            var eyes = Camera.main;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            var hand = InPlayArea(transform.position);
            if (!hasLastHand)
            {
                lastHand = hand;
                hasLastHand = true;
                return;
            }
            var step = hand - lastHand;
            lastHand = hand;
            // Smoothed a little: tracking jitters from frame to frame.
            handVelocity = Vector3.Lerp(handVelocity, step / dt, 0.6f);
            float speed = handVelocity.magnitude;
            // Watched also with no punch unlocked to fly: a perfect jab counts anyway (see Landed).
            if (eyes == null)
            {
                stroking = false;
                strokeMove = Move.None;
                return;
            }

            if (!stroking)
            {
                if (speed < StrokeSpeed)
                {
                    followingThrough = false;
                    return;
                }
                if (followingThrough && Vector3.Dot(handVelocity, lastStrokeDirection) > speed * 0.5f) return;
                stroking = true;
                followingThrough = false;
                strokeMove = Move.None;
                strokeJab = -1f;
                strokeId = ++strokeCount;
                strokeStart = hand - step;
                strokeStartTime = Time.time - dt;
                strokePath = step.magnitude;
                strokePeak = speed;
                return;
            }

            strokePath += step.magnitude;
            strokePeak = Mathf.Max(strokePeak, speed);
            var travel = hand - strokeStart;
            float took = Time.time - strokeStartTime;
            strokeMove = WhichMove(travel, took, eyes.transform, out strokeQuality);
            bool snapped = speed <= strokePeak * SnapShare || Vector3.Dot(handVelocity, travel) <= 0f;
            // Too long for a punch: a push, or the hand just moving about.
            if (!snapped && took <= Mathf.Max(JabSecondsNow, LongMoveSeconds)) return;

            stroking = false;
            followingThrough = true;
            lastStrokeDirection = travel.sqrMagnitude > 0.000001f ? travel.normalized : Vector3.zero;
            // The fist landing just after still counts as that punch.
            strokeMoveUntil = Time.time + 0.1f;
            if (snapped && strokeMove != Move.None && Flies(strokeMove, travel.magnitude)) TryFly(strokeMove, strokeQuality);
        }

        // A jab flies only when it's a real punch: fast enough (Fly Speed) and long enough (Jab Travel) (user 2026-11-29:
        // "right now it's feel too easy to fly out punches"). A slower or shorter jab still lands as a jab.
        private bool Flies(Move move, float travelled) => move != Move.Jab || (strokePeak >= FlySpeedNow && travelled >= JabTravelNow);

        // Which punch a stroke is, by where the hand went from the player's point of view (ahead where they look: a jab;
        // sideways: a swing; upwards: an uppercut; the closest fit wins), how fast and how straight; and how good it
        // was, from 0 (just good enough) to 1.
        private Move WhichMove(Vector3 travel, float took, Transform eyes, out float quality)
        {
            quality = 0f;
            float distance = travel.magnitude;
            if (distance < MoveTravel) return Move.None;
            var direction = travel / distance;
            float straightness = distance / Mathf.Max(strokePath, 0.0001f);

            var move = Move.None;
            // How far off its line the punch may be at most, as a share of what its kind allows.
            float off = 1f;
            float needed = 0f;
            strokeJab = -1f;
            // The easy conditions with Boxing gloves, the harder ones with other gloves (Easy Flying Punches).
            float jabNeeds = JabSpeedNow;
            if (strokePeak >= jabNeeds && took <= JabSecondsNow && straightness >= JabStraightnessNow)
            {
                float jabOff = Vector3.Angle(direction, InPlayAreaDirection(eyes.forward)) / JabAimNow;
                if (jabOff <= 1f) strokeJab = Grade(jabNeeds, jabOff) * StraightGrade(straightness);
                if (CanJab && jabOff <= off)
                {
                    move = Move.Jab;
                    off = jabOff;
                    needed = jabNeeds;
                }
            }
            float uppercutNeeds = UppercutSpeedNow;
            if (CanUppercut && strokePeak >= uppercutNeeds && took <= LongMoveSeconds)
            {
                float upOff = Vector3.Angle(direction, Vector3.up) / UppercutAngle;
                if (upOff < off)
                {
                    move = Move.Uppercut;
                    off = upOff;
                    needed = uppercutNeeds;
                }
            }
            float swingNeeds = SwingSpeedNow;
            if (CanSwing && strokePeak >= swingNeeds && took <= LongMoveSeconds)
            {
                var side = InPlayAreaDirection(eyes.right);
                float sideOff = Mathf.Min(Vector3.Angle(direction, side), Vector3.Angle(direction, -side)) / SwingAngle;
                if (sideOff < off)
                {
                    move = Move.Swing;
                    off = sideOff;
                    needed = swingNeeds;
                }
            }
            if (move == Move.None) return move;

            quality = Grade(needed, off);
            if (move == Move.Jab) quality *= StraightGrade(straightness);
            return move;
        }

        // How good a stroke is for a move that needs this speed, this far off its line (as a share of what it allows):
        // as much faster than needed as Top Jab Speed is than Jab Speed is the best (the set in use: Easy Flying Punches).
        private float Grade(float needed, float off)
        {
            float jab = JabSpeedNow;
            float top = needed * Mathf.Max(TopJabSpeedNow, jab + 0.1f) / jab;
            return Mathf.InverseLerp(needed, top, strokePeak) * Mathf.Lerp(0.6f, 1f, 1f - off);
        }

        // A jab's straightness counts too.
        private float StraightGrade(float straightness) => Mathf.Lerp(0.6f, 1f, Mathf.InverseLerp(JabStraightnessNow, 1f, straightness));

        // A good punch that hit nothing flies on from the knuckles, the way the fist went: a jab straight ahead, a swing
        // sideways (level, the way it swept), an uppercut up. The more Fist Size, the bigger, and a bigger jab flies
        // farther (its own size, see Throw); a swing or an uppercut goes farther the better it was and with Fist Size.
        // At full Fist Size it throws three.
        private void TryFly(Move move, float quality)
        {
            // Flying punches are the gloves' (a bare fist only taps).
            if (Bare) return;
            if (!closed || Time.time < nextFly || lastBallHit >= strokeStartTime) return;

            var direction = transform.parent != null ? transform.parent.TransformDirection(lastStrokeDirection) : lastStrokeDirection;
            // A swing sweeps across, not into the floor or the sky.
            if (move == Move.Swing) direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) return;
            direction.Normalize();
            nextFly = Time.time + FlyCooldownNow;

            // A swing's or an uppercut's reach (a jab's is measured from its look as it's thrown: Throw).
            float reach = Mathf.Lerp(jabReach.x, jabReach.y, quality) * Mathf.Lerp(1f, maxReachScale, Game.Leveling.PlayerLevel.PunchReachGrowth);
            // Sized from the fist at Fist Scale: Fist Size grows it much more than the glove on the hand.
            float flyRadius = radius * fistScale * FlySize(move);
            // It hits as hard as the fist would at the punch's speed (x Jab Power; a swing and an uppercut harder still).
            float hitSpeed = strokePeak * jabPower * MovePower(move);
            // Its back at the knuckles, so a big one starts out in front of the hand, not around the player's face.
            var from = FistPoint() + direction * Mathf.Max(0f, flyRadius - BallSize);
            // A fist's width apart, so they don't overlap.
            float gap = flyRadius * 2.2f;
            if (TriplePunch && move == Move.Jab)
            {
                // Double Punch (user 2026-11-28: "reduce to double punch"): two fists side by side, fanning out a little.
                var side = Vector3.Cross(Vector3.up, direction);
                if (side.sqrMagnitude < 0.01f) side = transform.right;
                side.Normalize();
                for (int s = -1; s <= 1; s += 2)
                    Throw(from + side * (s * gap * 0.5f), Quaternion.AngleAxis(s * tripleJabSpread * 0.5f, Vector3.up) * direction, reach, hitSpeed, move, flyRadius);
            }
            else
            {
                Throw(from, direction, reach, hitSpeed, move, flyRadius);
                // Double Punch: one more in a row along the punch, starting farther out and reaching farther.
                if (TriplePunch) Throw(from + direction * gap, direction, reach * (1f + tripleReach), hitSpeed, move, flyRadius);
            }

            HitBuzz.Other(rumbler, move == Move.Jab ? 0.5f : 0.7f, TriplePunch ? 0.1f : 0.06f);
            var sound = PickJabSound();
            if (sound != null) PlayJabSound(sound, from);
        }

        // As AudioSource.PlayClipAtPoint (a speaker of its own, gone when the sound is over), at a pitch picked between
        // Jab Pitch's two.
        private void PlayJabSound(AudioClip clip, Vector3 at)
        {
            var speaker = new GameObject("Jab Sound").AddComponent<AudioSource>();
            speaker.transform.position = at;
            speaker.clip = clip;
            speaker.spatialBlend = 1f;
            speaker.pitch = Random.Range(jabPitch.x, jabPitch.y);
            speaker.Play();
            Destroy(speaker.gameObject, clip.length / Mathf.Max(0.1f, speaker.pitch) + 0.1f);
        }

        // Jab Sound or one of More Jab Sounds, at random, but not the one played last.
        private AudioClip PickJabSound()
        {
            jabSounds.Clear();
            if (jabSound != null) jabSounds.Add(jabSound);
            if (moreJabSounds != null)
            {
                foreach (var clip in moreJabSounds)
                {
                    if (clip != null && !jabSounds.Contains(clip)) jabSounds.Add(clip);
                }
            }
            if (jabSounds.Count > 1) jabSounds.Remove(lastJabSound);
            if (jabSounds.Count == 0) return null;
            lastJabSound = jabSounds[Random.Range(0, jabSounds.Count)];
            return lastJabSound;
        }

        // How much harder a move hits than a plain punch: a swing and an uppercut more.
        private float MovePower(Move move)
        {
            return move == Move.Swing ? swingPower : move == Move.Uppercut ? uppercutPower : 1f;
        }

        // How much harder the fist itself lands, by the move: a jab as hard as a flying jab (Jab Power), a swing and an
        // uppercut as Move Power says.
        private float LandedPower(Move move) => move == Move.Jab ? jabPower : MovePower(move);

        // How big a flying punch is, compared with the fist at Fist Scale: Fly Size, bigger with each Fist Size point (up
        // to Max Fly Size); a swing and an uppercut bigger than a jab; a swollen hot hand's bigger still (Hot Hands).
        private float FlySize(Move move)
        {
            float size = Mathf.Min(flySize * (1f + Game.Leveling.PlayerLevel.PunchSizeBonus), maxFlySize) * HotHands.SizeOf(this);
            return move == Move.Jab ? size : size * bigMoveSize;
        }

        // Sends a flying fist: one that has stopped, or a new one (or, with too many out, the one nearest the end of its
        // flight again).
        private void Throw(Vector3 from, Vector3 direction, float reach, float hitSpeed, Move move, float flyRadius)
        {
            FlyingFist flyer = null;
            foreach (var free in flyers)
            {
                if (free != null && !free.gameObject.activeSelf)
                {
                    flyer = free;
                    break;
                }
            }
            if (flyer == null)
            {
                flyers.RemoveAll(gone => gone == null);
                if (flyers.Count < MaxFlyers()) flyers.Add(flyer = MakeFlyer());
                else
                {
                    foreach (var busy in flyers)
                    {
                        if (flyer == null || busy.LeftToFly < flyer.LeftToFly) flyer = busy;
                    }
                }
            }
            // The Elon and Green Boong buffs: every fist flies farther by the same metres (not more for a Double Punch's
            // farther one).
            flyer.Launch(from, direction, reach + Game.Leveling.PlayerBuffs.FlyReach, hitSpeed, move, flyRadius);
            if (move == Move.Swing) Game.Menus.TipCoach.Did("sweep-crowd");
            else if (move == Move.Uppercut) Game.Menus.TipCoach.Did("lift-them");
            // A jab flies from where the hand stopped as far as it is big, measured now that it's sized (user, 2026-11-10:
            // "if the fist size = 15cm, then the flying fist can fly 15cm"), so Fist Size, a swollen hand and the Green
            // Boong's bigger fist take it farther; the boongs' extra reach still comes on top.
            if (move == Move.Jab)
            {
                // Fist Size takes it farther still (user 2026-11-29: "reach out further"): up to Max Reach Scale times.
                float flight = flyer.WorldSize * jabSizeReach * Mathf.Lerp(1f, maxReachScale, Game.Leveling.PlayerLevel.PunchReachGrowth) +
                               Game.Leveling.PlayerBuffs.FlyReach;
                flyer.FlyFor(flight);
                jabFlight = Mathf.Max(jabFlight, flight);
            }
            flyer.Stroke = strokeId;
            flyer.Perfect = strokeJab >= perfectJab;
        }

        // Most flying fists one hand may have out at once: as many as it can throw (a punch every Fly Cooldown, two
        // with the Double Punch) while the first of them still flies its farthest (Fist Size and the buffs included) and
        // shrinks away, so none is taken back mid-flight. They're only made when needed.
        private int MaxFlyers()
        {
            float farthest = Mathf.Max(jabReach.x, jabReach.y) * Mathf.Lerp(1f, maxReachScale, Game.Leveling.PlayerLevel.PunchReachGrowth);
            if (TriplePunch) farthest *= 1f + tripleReach;
            farthest += Game.Leveling.PlayerBuffs.FlyReach;
            // A big jab may fly farther than that (its own size, grown with Fist Size).
            farthest = Mathf.Max(farthest, jabFlight);
            // A physics step or two more, as it stops and fades step by step.
            float seconds = farthest / FlySpeed + FlyingFist.FadeSeconds + 2f * Time.fixedDeltaTime;
            return Mathf.Max(MinFlyers, (TriplePunch ? 2 : 1) * Mathf.CeilToInt(seconds / FlyCooldownNow));
        }

        // The time between two flying punches from this hand now: Fly Cooldown, shorter with each Explosive Fist point.
        private float FlyCooldownNow => FlyWait(Game.Leveling.PlayerLevel.ExplosiveFist);

        /// <summary>The seconds between two flying punches of this hand with this many Explosive Fist points (for the Level Up menu).</summary>
        public float FlyWait(int explosiveFist) => Mathf.Max(MinFlyCooldown, FlyCooldown * (1f - explosiveFistFaster * explosiveFist));

        private Vector3 InPlayArea(Vector3 point)
        {
            return transform.parent != null ? transform.parent.InverseTransformPoint(point) : point;
        }

        private Vector3 InPlayAreaDirection(Vector3 direction)
        {
            return transform.parent != null ? transform.parent.InverseTransformDirection(direction) : direction;
        }

        // The flying fist: a ball like the fist's, with a still copy of the hand riding on it.
        private FlyingFist MakeFlyer()
        {
            var go = new GameObject($"Flying Fist ({name})");
            go.SetActive(false);
            go.tag = "Weapon";
            var flyingBody = go.AddComponent<Rigidbody>();
            flyingBody.mass = 3f;
            flyingBody.useGravity = false;
            flyingBody.linearDamping = 0f;
            flyingBody.angularDamping = 0f;
            flyingBody.freezeRotation = true;
            flyingBody.interpolation = RigidbodyInterpolation.Interpolate;
            flyingBody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            go.AddComponent<SphereCollider>();
            go.AddComponent<WeaponPower>();
            var punch = go.AddComponent<Punch>();
            punch.owner = this;

            var flying = go.AddComponent<FlyingFist>();
            flying.owner = this;
            punch.flyer = flying;
            // Echo: sized around the knuckles (the ball's middle). Under it, Echo Mesh: the copy of the hand; or, with
            // gloves on, Glove Echo: a copy of the glove (made at the first glove punch, see FlyingFist.Launch).
            flying.echo = new GameObject("Echo").transform;
            flying.echo.SetParent(go.transform, false);
            if (handSkin != null)
            {
                var echo = flying.echo;
                var echoObject = new GameObject("Echo Mesh");
                echoObject.layer = handSkin.gameObject.layer;
                echoObject.transform.SetParent(echo, false);
                flying.echoMesh = new Mesh { name = "Fist Echo" };
                flying.echoMesh.MarkDynamic();
                echoObject.AddComponent<MeshFilter>().sharedMesh = flying.echoMesh;
                var look = echoObject.AddComponent<MeshRenderer>();
                look.sharedMaterials = handSkin.sharedMaterials;
                look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                look.receiveShadows = false;
                flying.echoShape = echoObject.transform;
                flying.echoLook = look;
            }
            if (wristSmoke != null)
            {
                // Its own copy of the effect, simulated in its own space so it rides along at the wrist (no trail),
                // played at each throw (Launch).
                var smoke = Instantiate(wristSmoke, go.transform, false);
                smoke.name = "Wrist Smoke";
                flying.smoke = smoke.transform;
                flying.smokeSystems = smoke.GetComponentsInChildren<ParticleSystem>(true);
                // Its star flash: a part called "Star" (Flying_Punch_Shockwave), or the system on the effect's own root
                // when the puffs are systems under it (Smoke_Blast).
                var star = smoke.transform.Find("Star");
                if (star != null) flying.smokeStar = star.GetComponent<ParticleSystemRenderer>();
                else if (flying.smokeSystems.Length > 1) flying.smokeStar = smoke.GetComponent<ParticleSystemRenderer>();
                flying.smokeColours = new ParticleSystem.MinMaxGradient[flying.smokeSystems.Length];
                for (int i = 0; i < flying.smokeSystems.Length; i++)
                {
                    var main = flying.smokeSystems[i].main;
                    main.simulationSpace = ParticleSystemSimulationSpace.Local;
                    main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                    main.playOnAwake = false;
                    flying.smokeColours[i] = main.startColor;
                    flying.smokeSystems[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }
            // It ignores the player's body each time it's thrown (Launch), once it's switched on.
            return flying;
        }

        // Fist balls and flying fists don't bump into the player's own body, or into each other.
        private void IgnorePlayer(Collider collider)
        {
            if (playerParts.Count == 0)
            {
                var rig = GetComponentInParent<XROrigin>(true);
                if (rig == null) rig = FindAnyObjectByType<XROrigin>();
                if (rig != null) rig.GetComponentsInChildren(true, playerParts);
            }
            foreach (var part in playerParts) Ignore(collider, part);
            foreach (var other in fists)
            {
                Ignore(collider, other.ball);
                foreach (var shape in other.gloveColliders) Ignore(collider, shape);
                foreach (var flyer in other.flyers)
                {
                    if (flyer != null) Ignore(collider, flyer.Ball);
                }
            }
        }

        private static void Ignore(Collider a, Collider b)
        {
            if (a != null && b != null && a != b) Physics.IgnoreCollision(a, b);
        }

        public bool canProcess => isActiveAndEnabled;

        // Asked by the hand's Near-Far Interactor before it grabs something: with the trigger squeezed (a fist), only
        // things within reach.
        public bool Process(IXRSelectInteractor interactor, IXRSelectInteractable interactable)
        {
            if (noFarGrabTrigger <= 0f || interactor is not NearFarInteractor || TriggerNow < noFarGrabTrigger) return true;
            return GentleFarGrab.HandDistance(interactor.transform, interactable) <= Reach;
        }

        // Anything in this hand (a weapon, a lollipop, ...) means it isn't a fist.
        private bool Holding()
        {
            foreach (var interactor in interactors)
            {
                if (interactor != null && interactor.hasSelection) return true;
            }
            return false;
        }

        // The knuckles of the closed hand: between the palm and the first joints of the index and middle fingers.
        private Vector3 FistPoint()
        {
            Vector3 point;
            if (knuckleA != null && knuckleB != null)
            {
                var knuckles = (knuckleA.position + knuckleB.position) * 0.5f;
                point = palm != null ? Vector3.Lerp(palm.position, knuckles, 0.75f) : knuckles;
            }
            else
            {
                point = transform.TransformPoint(FallbackPoint);
            }
            return point + transform.TransformVector(offset);
        }

        private void FindKnuckles()
        {
            foreach (var bone in GetComponentsInChildren<Transform>(true))
            {
                string boneName = bone.name;
                if (knuckleA == null && boneName.StartsWith("f_index.01")) knuckleA = bone;
                else if (knuckleB == null && boneName.StartsWith("f_middle.01")) knuckleB = bone;
                else if (palm == null && boneName.StartsWith("palm.02")) palm = bone;
                else if (pinky == null && boneName.StartsWith("f_pinky.01")) pinky = bone;
                else if (thumbMid == null && boneName.StartsWith("thumb.02")) thumbMid = bone;
                else if (thumbTip == null && boneName.StartsWith("thumb.03")) thumbTip = bone;
            }
        }

        // The ball lives outside the rig (a body that physics moves can't ride along inside a moving parent), and
        // doesn't bump into the player's own body or the other fist.
        private void MakeBall()
        {
            var go = new GameObject($"Fist ({name})");
            go.tag = "Weapon";
            body = go.AddComponent<Rigidbody>();
            body.mass = 3f;
            body.useGravity = false;
            body.linearDamping = 0f;
            body.angularDamping = 0f;
            body.freezeRotation = true;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            body.position = FistPoint();
            go.transform.position = body.position;

            ball = go.AddComponent<SphereCollider>();
            ball.radius = radius;
            ball.enabled = false;
            weapon = go.AddComponent<WeaponPower>();
            weapon.Power = Power;
            go.AddComponent<Punch>().owner = this;
            IgnorePlayer(ball);
        }

        // Its own input if one is set (an empty field still holds an action, just with no bindings), else the hand's.
        private static InputAction Pick(InputActionProperty own, InputActionProperty fallback)
        {
            if (own.reference != null || (own.action != null && own.action.bindings.Count > 0)) return own.action;
            return fallback.action;
        }

        private static float Read(InputAction action)
        {
            return action != null ? action.ReadValue<float>() : 0f;
        }

        /// <summary>On the fist ball and the flying fist: passes their hits back to the Fist.</summary>
        private class Punch : MonoBehaviour
        {
            public Fist owner;
            // On a flying fist: which one (empty on the fist's own ball).
            public FlyingFist flyer;
            private Rigidbody body;

            private void OnCollisionEnter(Collision collision)
            {
                if (body == null) TryGetComponent(out body);
                if (owner != null) owner.OnPunch(collision, flyer, body);
            }
        }

        /// <summary>
        /// A flying punch: the punch carried on ahead of the fist, seen as a still copy of the fist, bigger (its echo).
        /// It flies straight, hits the first thing in its way (enemies take damage as from the fist, ghost balloons get
        /// pushed, loose things get knocked), then quickly shrinks away where it stopped.
        /// </summary>
        private class FlyingFist : MonoBehaviour
        {
            /// <summary>How long the echo takes to shrink away once it has stopped, in seconds.</summary>
            public const float FadeSeconds = 0.12f;

            public Fist owner;
            public Transform echo;
            public Transform echoShape;
            public Mesh echoMesh;
            // Its puff of smoke at the wrist (Wrist Smoke), its particle systems (the first one plays them all), and its
            // star flash (only with Explosive Fist points).
            public Transform smoke;
            public ParticleSystem[] smokeSystems = System.Array.Empty<ParticleSystem>();
            public ParticleSystemRenderer smokeStar;
            // Each system's own colour (it burns red while the hands are hot), and the echo's renderer (it glows too).
            public ParticleSystem.MinMaxGradient[] smokeColours = System.Array.Empty<ParticleSystem.MinMaxGradient>();
            public MeshRenderer echoLook;
            // With gloves on (user, 2026-11-12): its echo is a copy of the glove (only to look at), the glove prefab it
            // was made from (another pair makes it again), how long its look is in its own units, and its renderers.
            public Transform gloveEcho;
            public GameObject gloveEchoOf;
            public float gloveEchoLength;
            public readonly List<Renderer> gloveEchoLooks = new();

            private Rigidbody body;
            private SphereCollider ball;
            private WeaponPower weapon;
            private Vector3 direction;
            private float reach;
            private float flown;
            // How fast it flies (Fly Speed; a jab a little slower if need be, see Fly For), and how far past its reach the
            // last counted step may end.
            private float speed = FlySpeed;
            private float overshoot;
            private float hitSpeed;
            private Move move;
            private bool done;
            private float fade;
            // How big its echo is, compared with the hand when it was thrown.
            private float size = 1f;

            public float HitSpeed => hitSpeed;
            public Move Thrown => move;
            /// <summary>The stroke that threw it, and whether that was a perfect jab (see Landed).</summary>
            public int Stroke;
            public bool Perfect;
            public Vector3 Direction => direction;
            /// <summary>How far it still has to fly, in metres; below 0 once it has stopped (the more shrunk away, the lower).</summary>
            public float LeftToFly => done ? -fade : reach - flown;
            public SphereCollider Ball => ball != null ? ball : ball = GetComponent<SphereCollider>();

            /// <summary>
            /// How big it looks right now, in metres: the longest side of the bounds its echo renders (the copy of the
            /// hand, or of the glove, sized up with Fist Size), or its ball's width without an echo.
            /// </summary>
            public float WorldSize
            {
                get
                {
                    if (gloveEcho != null && gloveEcho.gameObject.activeSelf)
                    {
                        var scale = gloveEcho.lossyScale;
                        return gloveEchoLength * Mathf.Max(Mathf.Abs(scale.x), Mathf.Max(Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
                    }
                    if (echoLook == null || echoShape == null || echoMesh == null) return Ball.radius * 2f;
                    // The rendered mesh's own bounds in world metres (not the world box), so a hand turned on its side
                    // isn't counted bigger.
                    var side = Vector3.Scale(echoMesh.bounds.size, echoShape.lossyScale);
                    return Mathf.Max(side.x, Mathf.Max(side.y, side.z));
                }
            }

            /// <summary>
            /// Sets how far it flies from where it was thrown, in metres (a jab: its own size, see Fist.Throw), exactly: a
            /// whole number of physics steps, a little slower than Fly Speed if need be, hitting just as hard.
            /// </summary>
            public void FlyFor(float distance)
            {
                reach = Mathf.Max(distance, 0.01f);
                // A step at Fly Speed is 8.9 cm (90 Hz), about half a fist, and counted in those a 15 cm fist flew only
                // 8.9 cm (review, 2026-11-10). So it takes the fewest whole steps that cover its reach, each an even share.
                float step = Mathf.Max(Time.fixedDeltaTime, 0.0001f);
                int steps = Mathf.Max(1, Mathf.CeilToInt(reach / (FlySpeed * step) - 0.001f));
                speed = reach / (steps * step);
                // Enemy Hit Damage reads its speed x Weapon Power: as hard as the punch, however fast it flies.
                weapon.Power = owner.Power * hitSpeed / speed;
                // FixedUpdate counts a step before the physics moves it: half a step of leeway lets the last one move too.
                overshoot = speed * step * 0.5f;
                body.linearVelocity = direction * speed;
            }

            private void Awake()
            {
                body = GetComponent<Rigidbody>();
                ball = GetComponent<SphereCollider>();
                weapon = GetComponent<WeaponPower>();
            }

            /// <summary>
            /// Flies from a point (its middle, where the knuckles are) towards a direction for this many metres, hitting like
            /// a punch this fast, with a ball this big (its radius, in metres).
            /// </summary>
            public void Launch(Vector3 from, Vector3 towards, float distance, float punchSpeed, Move thrown, float flyRadius)
            {
                move = thrown;
                // The echo is the hand (or its glove) as it is now, sized up to the ball.
                size = Mathf.Max(flyRadius, 0.001f) / Mathf.Max(owner.BallSize, 0.001f);
                gameObject.SetActive(false);
                transform.SetPositionAndRotation(from, Quaternion.identity);
                bool gloved = owner.GloveMode;
                if (gloveEcho != null) gloveEcho.gameObject.SetActive(gloved);
                if (echoShape != null) echoShape.gameObject.SetActive(!gloved);
                if (gloved)
                {
                    // A copy of the glove as it is when fully on, placed as it is around the knuckles, then sized up.
                    var prefab = owner.gloveKind.For(owner.IsLeftHand);
                    if (gloveEcho == null || gloveEchoOf != prefab) MakeGloveEcho(prefab);
                    echo.localScale = Vector3.one;
                    gloveEcho.SetPositionAndRotation(owner.glove.position + (from - owner.FistPoint()), owner.glove.rotation);
                    gloveEcho.localScale = owner.gloveScale * (owner.GloveGrowth * Mathf.Abs(owner.transform.lossyScale.x));
                    echo.localScale = Vector3.one * size;
                }
                else if (echo != null && owner.handSkin != null)
                {
                    // A still copy of the hand as it is now (baked in world size), placed as the hand is around the
                    // knuckles, then sized up around them.
                    var skin = owner.handSkin.transform;
                    owner.handSkin.BakeMesh(echoMesh);
                    // Its bounds are its size (World Size: how far a jab flies), so they must be the hand as it is now.
                    echoMesh.RecalculateBounds();
                    echo.localScale = Vector3.one;
                    echoShape.SetPositionAndRotation(skin.position + (from - owner.FistPoint()), skin.rotation);
                    echoShape.localScale = Vector3.one;
                    echo.localScale = Vector3.one * size;
                }
                gameObject.SetActive(true);
                // Switched off, a collider may forget what it ignores.
                owner.IgnorePlayer(Ball);

                // As hard as the fist at the punch's speed, however fast it flies.
                Ball.radius = Mathf.Max(flyRadius, 0.001f);
                Ball.enabled = true;
                weapon.Power = owner.Power * punchSpeed / FlySpeed;
                // The Elon Boong buff: double damage.
                weapon.boost = Game.Leveling.PlayerBuffs.PunchDamage;
                hitSpeed = punchSpeed;
                direction = towards.normalized;
                reach = Mathf.Max(distance, 0.01f);
                flown = 0f;
                // A swing or an uppercut flies at Fly Speed and stops as it always did; a jab sets its own (Fly For).
                speed = FlySpeed;
                overshoot = 0f;
                PuffAtTheWrist();
                fade = 0f;
                done = false;
                body.position = from;
                body.linearVelocity = direction * FlySpeed;
            }

            // The glove's copy to look at (no colliders, no shadows), under Echo.
            private void MakeGloveEcho(GameObject prefab)
            {
                if (gloveEcho != null) Destroy(gloveEcho.gameObject);
                gloveEcho = Gloves.MakeLook(prefab, echo);
                gloveEchoOf = prefab;
                gloveEchoLooks.Clear();
                if (gloveEcho == null) return;
                gloveEcho.name = "Glove Echo";
                int layer = owner.handSkin != null ? owner.handSkin.gameObject.layer : owner.gameObject.layer;
                foreach (var part in gloveEcho.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = layer;
                gloveEcho.GetComponentsInChildren(true, gloveEchoLooks);
                foreach (var look in gloveEchoLooks)
                {
                    look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    look.receiveShadows = false;
                }
                var bounds = Gloves.LookBounds(gloveEcho);
                gloveEchoLength = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
            }

            private void FixedUpdate()
            {
                if (done)
                {
                    // Stopped: it hits nothing more, and the echo shrinks away where it is.
                    if (Ball.enabled) Ball.enabled = false;
                    fade += Time.fixedDeltaTime / FadeSeconds;
                    if (echo != null) echo.localScale = Vector3.one * (size * Mathf.Max(0f, 1f - fade));
                    if (fade >= 1f) gameObject.SetActive(false);
                    return;
                }
                flown += speed * Time.fixedDeltaTime;
                if (flown >= reach + overshoot) Stop();
                else body.linearVelocity = direction * speed;
            }

            // A puff of smoke just behind it, at the wrist, as big as it is; it rides along (Wrist Smoke).
            private void PuffAtTheWrist()
            {
                if (smoke == null) return;
                smoke.localPosition = -direction * (Ball.radius * WristBehind);
                smoke.localRotation = Quaternion.LookRotation(-direction);
                smoke.localScale = Vector3.one * (owner.wristSmokeSize * size);
                // The star flash only with Explosive Fist points: a plain flying punch just puffs.
                if (smokeStar != null) smokeStar.enabled = Game.Leveling.PlayerLevel.ExplosiveFist > 0;
                // Its hand overheated (Hot Hands): it burns their red.
                bool hot = HotHands.IsHot(owner);
                var red = HotHands.GlowColor;
                red = new Color(Mathf.Min(1f, red.r), Mathf.Min(1f, red.g * 1.6f), Mathf.Min(1f, red.b * 1.6f), 1f);
                for (int i = 0; i < smokeSystems.Length; i++)
                {
                    var system = smokeSystems[i];
                    system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    if (i < smokeColours.Length)
                    {
                        var main = system.main;
                        main.startColor = hot ? new ParticleSystem.MinMaxGradient(red) : smokeColours[i];
                    }
                }
                // Every part plays (they needn't sit under one another).
                foreach (var system in smokeSystems) system.Play(false);
            }

            // Its collider goes off next step, so whatever it hit still gets this hit.
            private void Stop()
            {
                done = true;
                body.linearVelocity = Vector3.zero;
            }

            private void OnCollisionEnter(Collision collision)
            {
                if (done) return;
                Stop();
                // Ghost balloons don't take fists' bumps (a hand's punch pushes them by where the hand is), so a punch
                // that reaches one from afar pushes it here.
                var balloon = collision.collider.GetComponentInParent<Game.Enemies.GhostBalloon>();
                if (balloon != null)
                {
                    var point = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;
                    if (move == Move.Uppercut) balloon.Punched(hitSpeed * owner.uppercutPush, point, (direction * 0.5f + Vector3.up).normalized);
                    else balloon.Punched(hitSpeed, point, direction);
                }
            }
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (knuckleA == null) FindKnuckles();
            Gizmos.color = new Color(1f, 0.4f, 0.2f, 0.8f);
            Gizmos.DrawWireSphere(FistPoint(), BallSize);
        }
#endif
    }
}
