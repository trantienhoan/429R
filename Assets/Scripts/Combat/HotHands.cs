using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Game.Combat
{
    /// <summary>
    /// Hot hands, the red hands (user, 2026-10-31; reworked 2026-12-04: "make the condition for red hand to appear be
    /// something like hitting anything fast and strong in a short time, like 7 punches in less than 3 seconds, red hand
    /// will increase damage and fist size for 3 seconds, that duration can be reset when Player keep on punching"):
    /// (Trial 2026-12-23, power plan: 5 in 3.5 s, was 7 in 3 s; the hands warm up on the way there, Warm Glow.)
    /// Punches Needed strong punches (landing at Strong Speed or faster on anything: enemies, furniture, walls, props;
    /// the fist's own and flying ones) within Within Seconds overheat the hands, so they glow bright red with embers
    /// coming off them. With Both Hands on, the two hands' punches count together and both go red together (off: each
    /// hand on its own, as from 2026-11-01). They stay hot while the player keeps punching: every punch that lands
    /// starts Keep Seconds again, and Keep Seconds with none cools them down. While hot, the punches (the fist's own and
    /// flying ones) and the things a hot hand throws do Damage Bonus more (user, 2026-10-28: not weapons in the hand,
    /// shots or blasts), and the fists and their flying punches are Hot Size bigger. Swollen Hand (user, 2026-11-02;
    /// Fist Size unlocks it, Player Level) adds Swollen Size more on top. The last second before it ends, the glow
    /// flickers. Goes on the XR Origin (Tools > 429 Game > Player > Hot Hands And Punch Shockwave puts it there).
    /// </summary>
    public class HotHands : MonoBehaviour
    {
        [Header("The combo")]
        [Tooltip("Strong punches it takes (landing on anything at Strong Speed or faster; trial 2026-12-23: 5, was 7 in 3 s; " +
                 "always on? Try 6)...")]
        [Min(1)]
        [SerializeField] private int punchesNeeded = 5;
        [Tooltip("...within this many seconds, to make the hands red.")]
        [Min(0.1f)]
        [SerializeField] private float withinSeconds = 3.5f;
        [Tooltip("Only punches landing at least this fast count towards it (metres per second; a flying punch counts its " +
                 "hit speed). A jab is 2.6.")]
        [Min(0f)]
        [SerializeField] private float strongSpeed = 2.5f;
        [Tooltip("On: both hands' punches count together, and both hands go red together (user 2026-12-04). Off: each hand " +
                 "on its own (its own punches, its own red).")]
        [SerializeField] private bool bothHands = true;
        [Tooltip("How long the hands stay red after the last punch, in seconds (every punch that lands while red starts it " +
                 "again).")]
        [Min(0.1f)]
        [SerializeField] private float keepSeconds = 3f;
        [Tooltip("While red, the punches and a red hand's throws do this much more damage (whole points: 1 = a punch 2).")]
        [Min(0)]
        [SerializeField] private int damageBonus = 1;
        [Tooltip("While red, the fists and their flying punches are this share bigger (0.3 = +30%; user 2026-12-04).")]
        [Min(0f)]
        [SerializeField] private float hotSize = 0.3f;
        [Tooltip("Swollen Hand (once Fist Size has unlocked it): a red fist, and its flying punches, are this share bigger " +
                 "again (0.42 = +42%), on top of Hot Size.")]
        [Min(0f)]
        [SerializeField] private float swollenSize = 0.42f;

        [Header("Looks")]
        [Tooltip("A hot hand's glow (bright: an HDR colour).")]
        [ColorUsage(false, true)]
        [SerializeField] private Color glow = new(4f, 0.32f, 0.1f);
        [Tooltip("Its colour while hot (multiplies the armour's own).")]
        [SerializeField] private Color tint = new(1f, 0.42f, 0.35f);
        [Tooltip("On the way to red, the hands glow this share of it by the last punch still missing (a step a strong punch; " +
                 "only the glow: not bigger, no more damage). 0 = nothing shows before they're red.")]
        [Range(0f, 0.6f)]
        [SerializeField] private float warmGlow = 0.35f;
        [Tooltip("Seconds to heat up, and to cool down.")]
        [Min(0.01f)]
        [SerializeField] private float heatUpSeconds = 0.2f;
        [Min(0.01f)]
        [SerializeField] private float coolDownSeconds = 0.6f;
        [Tooltip("Comes off a hand while it's hot (e.g. Hot_Hands_Embers). Empty: none.")]
        [SerializeField] private GameObject embers;
        [Tooltip("Played as a hand overheats. Empty: none.")]
        [SerializeField] private AudioClip startSound;
        [Range(0f, 1f)]
        [SerializeField] private float startVolume = 0.8f;

        // One hand's heat.
        private class Hand
        {
            public Fist fist;
            public readonly Queue<float> hits = new();
            // The stroke each thing was last hit by, and when: one hit per thing per swing.
            public readonly Dictionary<UnityEngine.Object, (int stroke, float at)> lastHitOn = new();
            public readonly HashSet<Renderer> painted = new();
            public bool hot;
            public float until;
            public float heat;
            // The glow on the way there (Warm Glow): only looks.
            public float warm;
            // One hit short: the gold seam, and how long that hit had when it lit up.
            public GoldSeam seam;
            public float seamFull;
            public ParticleSystem embers;
        }

        private static HotHands instance;

        /// <summary>Either hand is hot now.</summary>
        public static bool Active
        {
            get
            {
                if (instance == null) return false;
                foreach (var hand in instance.hands.Values) if (hand.hot) return true;
                return false;
            }
        }

        /// <summary>This fist's hand is hot now.</summary>
        public static bool IsHot(Fist fist) => instance != null && fist != null && instance.hands.TryGetValue(fist, out var hand) && hand.hot;

        /// <summary>How much more damage this fist's punches do: Damage Bonus while its hand is hot, else 0.</summary>
        public static int BonusFor(Fist fist) => IsHot(fist) ? instance.damageBonus : 0;

        /// <summary>Swollen Hand is unlocked (Player Level sets it from the Fist Size points).</summary>
        public static bool SwollenHand { get; set; }

        /// <summary>
        /// How many times its size this fist is for now: 1 + Hot Size (+ Swollen Size with Swollen Hand) while its hand
        /// is hot (in between as it heats up and cools down); else 1.
        /// </summary>
        public static float SizeOf(Fist fist) =>
            instance != null && fist != null && instance.hands.TryGetValue(fist, out var hand)
                ? 1f + (instance.hotSize + (SwollenHand ? instance.swollenSize : 0f)) * hand.heat
                : 1f;

        /// <summary>How much more damage a thing thrown by this hand (the interactor that let go of it) does.</summary>
        public static int BonusForThrower(IXRSelectInteractor thrower)
        {
            if (instance == null || thrower == null || thrower.transform == null) return 0;
            foreach (var fist in instance.hands.Keys)
                if (fist != null && thrower.transform.IsChildOf(fist.transform)) return BonusFor(fist);
            return 0;
        }

        /// <summary>The hot glow's colour (for things that glow with the hands, e.g. the punch's shockwave).</summary>
        public static Color GlowColor => instance != null ? instance.glow : new Color(4f, 0.32f, 0.1f);

        /// <summary>A hand overheated (true) or cooled down (false).</summary>
        public static event Action<bool> Changed;

        private const float SameBumpSeconds = 0.3f;
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        private readonly Dictionary<Fist, Hand> hands = new();
        // Both Hands: the strong punches of either hand, when they landed.
        private readonly Queue<float> bothHits = new();
        private readonly List<Renderer> renderers = new();
        private readonly Dictionary<Renderer, (Color emission, Color colour)> plain = new();
        private MaterialPropertyBlock block;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            Changed = null;
            SwollenHand = false;
        }

        private void OnEnable()
        {
            instance = this;
            Fist.Landed += OnLanded;
            KnightArmor.RunSet += Forget;
        }

        private void OnDisable()
        {
            Fist.Landed -= OnLanded;
            KnightArmor.RunSet -= Forget;
            foreach (var hand in hands.Values)
            {
                hand.hot = false;
                hand.heat = 0f;
                hand.warm = 0f;
                Untint(hand);
                hand.seam?.Show(0f);
                if (hand.embers != null) hand.embers.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
            if (instance == this) instance = null;
        }

        // A new run (or a loaded one): the hits counted so far and the red are forgotten.
        private void Forget()
        {
            bothHits.Clear();
            foreach (var hand in hands.Values)
            {
                hand.hits.Clear();
                hand.lastHitOn.Clear();
                if (hand.hot) CoolDown(hand);
            }
        }

        private void Start()
        {
            foreach (var fist in FindObjectsByType<Fist>(FindObjectsInactive.Include, FindObjectsSortMode.None)) MakeEmbers(HandOf(fist));
        }

        private Hand HandOf(Fist fist)
        {
            if (fist == null) return null;
            if (!hands.TryGetValue(fist, out var hand)) hands[fist] = hand = new Hand { fist = fist };
            return hand;
        }

        // Embers on the hand. A hand still switched off at the start has no skin yet: it gets them when it first
        // overheats.
        private void MakeEmbers(Hand hand)
        {
            if (embers == null || hand == null || hand.embers != null || hand.fist.HandSkin == null) return;
            var made = Instantiate(embers, hand.fist.HandSkin.transform, false);
            made.name = "Hot Hands Embers";
            foreach (var system in made.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = system.main;
                main.playOnAwake = false;
                system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            // The first system plays the ones under it.
            hand.embers = made.GetComponentInChildren<ParticleSystem>(true);
        }

        // A punch landed: red, any punch keeps the hands red; not yet, a strong one counts towards making them red.
        private void OnLanded(Fist.PunchLanded punch)
        {
            // Not in the Pumpkin Sparring: red hands would look like the man's glowing gloves (his tells).
            if (Game.Bonus.PumpkinBoxer.Running != null) return;
            var hand = HandOf(punch.By);
            if (hand == null) return;
            float now = Time.time;
            if (!NewHit(hand, punch, now)) return;
            if (bothHands)
            {
                bool anyHot = false;
                foreach (var other in hands.Values) anyHot |= other.hot;
                if (anyHot)
                {
                    foreach (var other in hands.Values) if (other.hot) other.until = now + keepSeconds;
                    // (One that only just came into play, cold, joins in.)
                    foreach (var other in hands.Values) if (!other.hot && other.fist != null) HeatUp(other, now, false);
                    return;
                }
                if (punch.Speed < strongSpeed) return;
                bothHits.Enqueue(now);
                while (bothHits.Count > 0 && now - bothHits.Peek() > withinSeconds) bothHits.Dequeue();
                if (bothHits.Count < punchesNeeded) return;
                bothHits.Clear();
                bool first = true;
                foreach (var other in hands.Values)
                {
                    if (other.fist == null) continue;
                    HeatUp(other, now, first);
                    first = false;
                }
                return;
            }
            if (hand.hot)
            {
                hand.until = now + keepSeconds;
                return;
            }
            if (punch.Speed < strongSpeed) return;
            hand.hits.Enqueue(now);
            while (hand.hits.Count > 0 && now - hand.hits.Peek() > withinSeconds) hand.hits.Dequeue();
            if (hand.hits.Count >= punchesNeeded) HeatUp(hand, now);
        }

        // Each thing a swing hits is a hit (user, 2026-10-31: "if in 1 swing Player hit 5 things then that'd be count as 5
        // hits"), but a thing only once a swing: not again for its other colliders, the fist bouncing on it or the other
        // fists of a triple punch. A bump with no swing counts once per Same Bump Seconds on a thing.
        private bool NewHit(Hand hand, Fist.PunchLanded punch, float now)
        {
            if (punch.Hit == null) return true;
            UnityEngine.Object thing = punch.Hit.attachedRigidbody != null ? punch.Hit.attachedRigidbody : punch.Hit;
            var seen = hand.lastHitOn;
            if (seen.TryGetValue(thing, out var last) &&
                (punch.Stroke != 0 ? last.stroke == punch.Stroke : now - last.at < SameBumpSeconds)) return false;
            if (seen.Count > 64)
            {
                var old = new List<UnityEngine.Object>();
                foreach (var entry in seen) if (entry.Key == null || now - entry.Value.at > withinSeconds) old.Add(entry.Key);
                foreach (var key in old) seen.Remove(key);
            }
            seen[thing] = (punch.Stroke, now);
            return true;
        }

        private void HeatUp(Hand hand, float now, bool sound = true)
        {
            hand.hot = true;
            hand.until = now + keepSeconds;
            hand.hits.Clear();
            MakeEmbers(hand);
            if (hand.embers != null) hand.embers.Play(true);
            if (sound && startSound != null) AudioSource.PlayClipAtPoint(startSound, hand.fist.transform.position, startVolume);
            Changed?.Invoke(true);
        }

        private void CoolDown(Hand hand)
        {
            hand.hot = false;
            hand.hits.Clear();
            bothHits.Clear();
            if (hand.embers != null) hand.embers.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            Changed?.Invoke(false);
        }

        private void Update()
        {
            DropOld(bothHits);
            foreach (var hand in hands.Values)
            {
                if (hand.fist == null) continue;
                if (hand.hot && Time.time >= hand.until) CoolDown(hand);
                hand.heat = Mathf.MoveTowards(hand.heat, hand.hot ? 1f : 0f, Time.deltaTime / (hand.hot ? heatUpSeconds : coolDownSeconds));
                DropOld(hand.hits);
                float warm = hand.hot ? 0f : warmGlow * Mathf.Clamp01((bothHands ? bothHits : hand.hits).Count / Mathf.Max(1f, punchesNeeded - 1f));
                hand.warm = Mathf.MoveTowards(hand.warm, warm, Time.deltaTime / (warm > hand.warm ? heatUpSeconds : coolDownSeconds));
                if (hand.heat > 0f || hand.warm > 0f) Tint(hand);
                else if (hand.painted.Count > 0) Untint(hand);
                Seam(hand, bothHands ? bothHits : hand.hits);
            }
        }

        // One strong hit short of red: a gold seam round the glove, fading out exactly when the first hit stops counting.
        private void Seam(Hand hand, Queue<float> hits)
        {
            float left = 0f;
            if (!hand.hot && punchesNeeded > 1 && hits.Count >= punchesNeeded - 1) left = withinSeconds - (Time.time - hits.Peek());
            if (left <= 0f)
            {
                hand.seamFull = 0f;
                hand.seam?.Show(0f);
                return;
            }
            var settings = HandsFeedbackSettings.I;
            if (settings == null || !settings.goldSeam) return;
            hand.seam ??= new GoldSeam(hand.fist, settings);
            hand.seamFull = Mathf.Max(hand.seamFull, left);
            hand.seam.Show(left / hand.seamFull);
        }

        /// <summary>For tests: whether a gold seam shows now, the strong hits counted, and the numbers in use.</summary>
        public static string Now
        {
            get
            {
                if (instance == null) return "none";
                bool seam = false;
                foreach (var hand in instance.hands.Values) seam |= hand.seam != null && hand.seam.Showing;
                return $"{instance.punchesNeeded} in {instance.withinSeconds} s; hits {instance.bothHits.Count}; seam {seam}; hot {Active}";
            }
        }

        // The punches too long ago to count.
        private void DropOld(Queue<float> hits)
        {
            while (hits.Count > 0 && Time.time - hits.Peek() > withinSeconds) hits.Dequeue();
        }

        // The hand (and its flying punches' echoes) glows, flickering in the last second.
        private void Tint(Hand hand)
        {
            block ??= new MaterialPropertyBlock();
            renderers.Clear();
            hand.fist.CollectHandRenderers(renderers);
            float heat = Mathf.Max(hand.heat, hand.warm);
            float left = hand.until - Time.time;
            float flicker = hand.hot && left < 1f ? 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.time * 18f)) : 0.88f + 0.12f * Mathf.Sin(Time.time * 9f);
            foreach (var part in renderers)
            {
                if (part == null) continue;
                if (!plain.TryGetValue(part, out var colours))
                {
                    var material = part.sharedMaterial;
                    colours = (material != null && material.HasProperty(EmissionColor) ? material.GetColor(EmissionColor) : Color.black,
                               material != null && material.HasProperty(BaseColor) ? material.GetColor(BaseColor) : Color.white);
                    plain[part] = colours;
                }
                part.GetPropertyBlock(block);
                block.SetColor(EmissionColor, Color.Lerp(colours.emission, glow * flicker, heat));
                block.SetColor(BaseColor, Color.Lerp(colours.colour, colours.colour * tint, heat));
                part.SetPropertyBlock(block);
                hand.painted.Add(part);
            }
        }

        private static void Untint(Hand hand)
        {
            foreach (var part in hand.painted) if (part != null) part.SetPropertyBlock(null);
            hand.painted.Clear();
        }

        /// <summary>For tests: overheat this fist's hand now (or both hands, with none), as Punches Needed punches would.</summary>
        public static void HeatUpNow(Fist fist = null)
        {
            if (instance == null) return;
            if (fist != null)
            {
                var hand = instance.HandOf(fist);
                if (!hand.hot) instance.HeatUp(hand, Time.time);
                return;
            }
            foreach (var hand in instance.hands.Values) if (!hand.hot) instance.HeatUp(hand, Time.time);
        }
    }
}
