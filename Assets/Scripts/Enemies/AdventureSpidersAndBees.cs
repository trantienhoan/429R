using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// The spiders and bees of the main Adventure's rooms with some character (user, 2026-12-24, docs/429-Spider-and-Bee.md).
    /// Spiders (the Storage's and the Bedroom's waves): brave in a crowd. Small ones copy each other's front feet once, hop
    /// aside when a friend dies, and one of them (a normal one when they're all dead) backs up a web shot: swat the web and both recoil, let it miss and the
    /// small one comes in for one ordinary bite. Bees (the Living Room's barrel bees): proud in the air, furious on foot. One
    /// clear dive at a time with no poison meanwhile, an opening after a miss; without its wings a bee tumbles, stomps and
    /// stings once with a short step that sticks in the floor when it misses.
    /// Two switches, one for each. A bug only takes part when its spawner put it in a group (Give Role, Give Bee Role):
    /// the same prefabs anywhere else (gates, Free Play, practice, bonus rounds, minions, portals, the picture puzzle), the
    /// fat ones out of a merge, mini bosses, rare and chaos ones are as they were. No health, damage or number of bugs changes.
    /// Lives in Resources as "Adventure Spiders and Bees"; Tools > 429 Game > Enemies > Set Up Adventure Spiders And Bees makes it.
    /// </summary>
    [CreateAssetMenu(menuName = "429 Game/Enemies/Adventure Spiders and Bees", fileName = "Adventure Spiders and Bees")]
    public class AdventureSpidersAndBees : ScriptableObject
    {
        public const string ResourceName = "Adventure Spiders and Bees";

        [Header("Switches (off = as they were)")]
        [Tooltip("The Storage's and the Bedroom's spiders: copycat feet, the startled hop, and the web shot with a small helper.")]
        [SerializeField] private bool spiders = true;
        [Tooltip("The Living Room's barrel bees: one clear dive at a time, and the tumble and angry sting without wings.")]
        [SerializeField] private bool bees = true;

        [Header("Which ones")]
        [Tooltip("The enemy managers whose waves have these spiders, by name: the Storage's and the Bedroom's.")]
        [SerializeField] private string[] spiderManagers = { "-EnemyManager 0", "-EnemyManager 1" };
        [SerializeField] private GameObject[] spiderPrefabs = Array.Empty<GameObject>();
        [SerializeField] private GameObject[] beePrefabs = Array.Empty<GameObject>();

        [Header("Spiders: copycat feet (once an encounter, looks only)")]
        [Tooltip("The first small one this close to the player lifts its front feet, in metres.")]
        [Min(0f)] [SerializeField] private float copycatNear = 4.5f;
        [Tooltip("Friends this close to it copy it, two at most.")]
        [Min(0f)] [SerializeField] private float copycatFriends = 3f;
        [Tooltip("Seconds between one and the next.")]
        [Min(0f)] [SerializeField] private float copycatGap = 0.12f;
        [Tooltip("Seconds one lift takes, on the move.")]
        [Min(0.05f)] [SerializeField] private float copycatSeconds = 0.25f;
        [Tooltip("How far the front feet go up, in degrees.")]
        [Range(0f, 90f)] [SerializeField] private float feetUp = 80f;

        [Header("Spiders: startled by a friend's death (once an encounter)")]
        [Tooltip("At most this many small ones hop.")]
        [Min(0)] [SerializeField] private int startleCount = 2;
        [Min(0f)] [SerializeField] private float startleRange = 3f;
        [Tooltip("How far sideways, in metres. No room there: no hop.")]
        [Range(0f, 0.25f)] [SerializeField] private float startleHop = 0.25f;
        [Min(0.05f)] [SerializeField] private float startleSeconds = 0.22f;

        [Header("Spiders: the web shot with a helper")]
        [Tooltip("The nearest small one this close to the shooter helps, in metres: one with nothing to do, or walking back from its bite. No small one left alive: a normal one. More: more helpers.")]
        [Min(0f)] [SerializeField] private float pairRange = 3.5f;
        [Tooltip("Seconds from one such shot leaving to the next pair, for the whole room.")]
        [Min(0f)] [SerializeField] private float pairEvery = 5f;
        [Tooltip("Only a small one this close to where the player looks, in degrees to either side, so its rush is seen coming.")]
        [Range(10f, 90f)] [SerializeField] private float pairViewAngle = 60f;
        [Tooltip("Web swatted: the shooter recoils this long, and doesn't attack meanwhile.")]
        [Min(0f)] [SerializeField] private float shooterRecoil = 0.55f;
        [Tooltip("...and its helper.")]
        [Min(0f)] [SerializeField] private float helperRecoil = 0.35f;
        [Tooltip("Web missed: the helper scuttles this far to the side, in metres...")]
        [Range(0f, 0.45f)] [SerializeField] private float scuttleDistance = 0.45f;
        [Tooltip("...and may ask for its turn to bite this many seconds after the miss (a normal one, with its whole wind-up).")]
        [Min(0f)] [SerializeField] private float scuttleSeconds = 0.65f;
        [Tooltip("Web hit the player: the helper only taps a foot, this long.")]
        [Min(0f)] [SerializeField] private float tapSeconds = 0.35f;

        [Header("Bees: the dive")]
        [Tooltip("How often a bee's turn is a dive instead of a poison shot (the group's first turn always is).")]
        [Range(0f, 1f)] [SerializeField] private float diveShare = 0.5f;
        [Tooltip("Seconds after one dive is over before the next.")]
        [Min(0f)] [SerializeField] private float diveGap = 1.25f;
        [Tooltip("No poison is shot during a dive, nor this many seconds after it.")]
        [Min(0f)] [SerializeField] private float quietAfterDive = 0.5f;
        [Tooltip("It starts this far to the left or right of where the player looks, in turns, in degrees...")]
        [Range(0f, 60f)] [SerializeField] private float diveSide = 28f;
        [Tooltip("...at this distance, in metres...")]
        [Min(1f)] [SerializeField] private float diveFrom = 2.4f;
        [Tooltip("...and never comes down further round than this.")]
        [Range(10f, 90f)] [SerializeField] private float diveViewAngle = 45f;
        [Tooltip("Not in place after this many seconds: no dive this time.")]
        [Min(0.5f)] [SerializeField] private float lineUpSeconds = 3.5f;
        [Tooltip("The least its wind-up lasts: nose down, back end up. Where it stings is fixed as it starts.")]
        [Min(0.65f)] [SerializeField] private float diveWindUp = 0.7f;
        [Tooltip("Its sting must come this close to the middle of the player's body, in metres: leaning out of its line dodges it.")]
        [Range(0.1f, 0.5f)] [SerializeField] private float diveTouch = 0.25f;
        [Tooltip("Missed or blocked, it banks off to one side, this far round the player in degrees...")]
        [Range(20f, 120f)] [SerializeField] private float bankAngle = 55f;
        [Tooltip("...to this far from them, in metres...")]
        [Min(0.6f)] [SerializeField] private float bankDistance = 1.1f;
        [Min(0.1f)] [SerializeField] private float bankSeconds = 0.4f;
        [Tooltip("...and hangs there in reach this long. Bees too easy? Shorten this first, 0.1 at a time.")]
        [Min(0f)] [SerializeField] private float missedPause = 0.7f;

        [Header("Bees: without wings")]
        [Tooltip("Seconds on the floor before its first wind-up can start.")]
        [Min(0.6f)] [SerializeField] private float landingRest = 0.6f;
        [Tooltip("Its angry sting takes a straight step this long, in metres.")]
        [Range(0f, 0.35f)] [SerializeField] private float stingStep = 0.35f;
        [Min(0.05f)] [SerializeField] private float stingStepSeconds = 0.18f;
        [Tooltip("Seconds until it may do another one; the stings between are the ordinary ones.")]
        [Min(0f)] [SerializeField] private float stingStepEvery = 5f;
        [Tooltip("It missed: its sting is stuck in the floor this long.")]
        [Min(0f)] [SerializeField] private float stuckSeconds = 0.85f;

        [Header("Bodies")]
        [Tooltip("The height of the middle of a spider's body at scale 1, in metres: it leans about it.")]
        [Min(0f)] [SerializeField] private float spiderBodyHeight = 0.2f;
        [Tooltip("The same for a bee.")]
        [Min(0f)] [SerializeField] private float beeBodyHeight = 0.2f;

        private static AdventureSpidersAndBees loaded;
        private static bool looked;
        private static readonly Dictionary<GameObject, BugGang> gangs = new();
        private static readonly List<GameObject> gone = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            loaded = null;
            looked = false;
            gangs.Clear();
        }

        /// <summary>The settings (Resources/Adventure Spiders and Bees), or null: then they're all as they were.</summary>
        public static AdventureSpidersAndBees Settings
        {
            get
            {
                if (!looked)
                {
                    looked = true;
                    loaded = Resources.Load<AdventureSpidersAndBees>(ResourceName);
                }
                return loaded;
            }
        }

        public bool Spiders { get => spiders; set => spiders = value; }
        public bool Bees { get => bees; set => bees = value; }
        public GameObject[] SpiderPrefabs { get => spiderPrefabs; set => spiderPrefabs = value; }
        public GameObject[] BeePrefabs { get => beePrefabs; set => beePrefabs = value; }
        public float CopycatNear => copycatNear;
        public float CopycatFriends => copycatFriends;
        public float CopycatGap => copycatGap;
        public float CopycatSeconds => copycatSeconds;
        public float FeetUp => feetUp;
        public int StartleCount => startleCount;
        public float StartleRange => startleRange;
        public float StartleHop => startleHop;
        public float StartleSeconds => startleSeconds;
        public float PairRange => pairRange;
        public float PairEvery => pairEvery;
        public float PairViewAngle => pairViewAngle;
        public float ShooterRecoil => shooterRecoil;
        public float HelperRecoil => helperRecoil;
        public float ScuttleDistance => scuttleDistance;
        public float ScuttleSeconds => scuttleSeconds;
        public float TapSeconds => tapSeconds;
        public float DiveShare { get => diveShare; set => diveShare = value; }
        public float DiveGap => diveGap;
        public float QuietAfterDive => quietAfterDive;
        public float DiveSide => diveSide;
        public float DiveFrom => diveFrom;
        public float DiveViewAngle => diveViewAngle;
        public float LineUpSeconds => lineUpSeconds;
        public float DiveWindUp => diveWindUp;
        public float DiveTouch => diveTouch;
        public float BankAngle => bankAngle;
        public float BankDistance => bankDistance;
        public float BankSeconds => bankSeconds;
        public float MissedPause { get => missedPause; set => missedPause = value; }
        public float LandingRest => landingRest;
        public float StingStep => stingStep;
        public float StingStepSeconds => stingStepSeconds;
        public float StingStepEvery => stingStepEvery;
        public float StuckSeconds => stuckSeconds;
        public float SpiderBodyHeight => spiderBodyHeight;
        public float BeeBodyHeight => beeBodyHeight;

        /// <summary>
        /// For a room's enemy manager (or its rush): the bug it has just made joins its room's group, if it's one of these
        /// spiders in the main Adventure. Call it straight after Instantiate, before the bug's Start.
        /// </summary>
        public static bool GiveRole(GameObject bug, GameObject prefab, GameObject manager)
        {
            var settings = Settings;
            if (settings == null || !settings.spiders || prefab == null || manager == null) return false;
            if (Array.IndexOf(settings.spiderManagers, manager.name) < 0 || Array.IndexOf(settings.spiderPrefabs, prefab) < 0) return false;
            return Join(bug, manager);
        }

        /// <summary>For the Living Room's pop-up barrels: the bee they have just let out joins their group.</summary>
        public static bool GiveBeeRole(GameObject bug, GameObject prefab, GameObject encounter)
        {
            var settings = Settings;
            if (settings == null || !settings.bees || prefab == null || encounter == null) return false;
            return Array.IndexOf(settings.beePrefabs, prefab) >= 0 && Join(bug, encounter);
        }

        /// <summary>A manager starts a new wave: its group starts over (Start Wave).</summary>
        public static void NewEncounter(GameObject spawner)
        {
            SpiderBrain.NewDefenceWave();
            if (gangs.Count == 0) return;
            if (spawner != null) gangs.Remove(spawner);
            gone.Clear();
            foreach (var there in gangs.Keys) if (there == null) gone.Add(there);
            foreach (var there in gone) gangs.Remove(there);
        }

        /// <summary>A spawner's group, or null (for tests).</summary>
        public static BugGang GangOf(GameObject spawner) => spawner != null && gangs.TryGetValue(spawner, out var gang) ? gang : null;

        private static bool Join(GameObject bug, GameObject spawner)
        {
            if (bug == null || !AdventureRoaches.InMainAdventure || !bug.TryGetComponent(out SpiderBrain brain)) return false;
            if (!gangs.TryGetValue(spawner, out var gang)) gangs[spawner] = gang = new BugGang();
            return brain.JoinGang(gang);
        }
    }

    /// <summary>
    /// What the spiders, or the bees, of one encounter know together (Adventure Spiders and Bees): what they've done once, which
    /// two are on a web shot, whose dive it is.
    /// </summary>
    public sealed class BugGang
    {
        public readonly List<SpiderBrain> members = new();

        // Spiders: done once.
        public bool copied, startled;
        // The web shot: who shoots, who helps, the shot's own number (a ball that comes back with another one is an old
        // shot's), whether it has left, when it's off whatever happened, and when the next pair may start.
        public SpiderBrain shooter, helper;
        public int shot;
        public bool webOut;
        public float pairUntil, nextPairAt;

        // Bees: whose dive it is, whether it's on its way down (before that it only gets in place), who dived last, how many
        // so far, which side the next one starts from, when the next may come and until when nobody shoots.
        public SpiderBrain diver, lastDiver;
        public bool diveOn;
        public int dives, side = UnityEngine.Random.value < 0.5f ? 1 : -1;
        public float nextDiveAt, quietUntil;
        // Defence III, two dives one after another: 1 the second one is called, 2 it's on.
        public int pair;

        /// <summary>The web shot is over, or off: its number is spent.</summary>
        public void EndPair()
        {
            shooter = helper = null;
            webOut = false;
            shot++;
        }

        /// <summary>A bee of the group (not this one) is winding up a shot.</summary>
        public bool ShotComing(SpiderBrain but)
        {
            foreach (var bug in members) if (bug != null && bug != but && bug.isActiveAndEnabled && bug.IsWindingUpShot) return true;
            return false;
        }

        /// <summary>Another bee of the group flies.</summary>
        public bool AnotherFlies(SpiderBrain but)
        {
            foreach (var bug in members) if (bug != null && bug != but && bug.isActiveAndEnabled && bug.IsFlying && bug.HealthNow > 0f) return true;
            return false;
        }
    }
}
