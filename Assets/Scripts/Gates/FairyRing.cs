using System;
using System.Collections;
using System.Collections.Generic;
using Game.Bonus;
using Game.Enemies;
using Game.Rooms;
using Game.Story;
using Game.Weapons;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace Game.Gates
{
    /// <summary>
    /// The Fairy's ring (user PLAN 2026-11-27 item 1: "a ring of her green light with a weapon rack in it, the bugs come to
    /// you in waves, step out and the ring fades", for the playground; 2026-12-05: on gate 2's dirt island after round 3's
    /// chest, and the player steps in to start it). A gate lights it (Begin) on the floor with its weapon rack (the Weapon
    /// Stands under it) and it waits: the player steps in and the Waves come one after the other (bugs out at the gate's
    /// spawn points, coming for the player at once, under the Enemy Limit). Every wave beaten: a candy burst. Out of the
    /// ring for Leave Seconds: it fades, no more waves, and the bugs still about go into a purple hole (nothing for them).
    /// Not stepped into within Wait Seconds: skipped. Either way the gate hears it (Begin's done) once the ring has faded;
    /// the rack's weapons go with it (one in a hand stays until it's let go). A wave not beaten in Wave Max Seconds lets
    /// the next one come anyway (the last one: its leftovers go into the hole and the candies still come), so it never
    /// gets stuck. The look is the green path's fairy ring (Fairy Dust) and a soft green light in its middle.
    /// Gate 2: Prefabs/Bowling/Fairy_Ring, made and linked by Tools > 429 Game > Bowling > Set Up Fairy Ring.
    /// Since 2026-12-08 (user: "Gate 1, last stand"): gate 1's junkyard lights it by the pot once every dish is cooked and
    /// every mini boss beaten, before the pot bursts The_Seed (Cauldron Defence's Fairy Ring; Tools > 429 Game > PlayGround >
    /// Fairy Ring Last Stand). Gate 1 has no gate HUD, so the ring shows its own line there.
    /// </summary>
    [DisallowMultipleComponent]
    public class FairyRing : MonoBehaviour
    {
        /// <summary>One wave: Count bugs, the Bugs list in turn (it repeats), at most Most Alive of them out at once.</summary>
        [Serializable]
        public class Wave
        {
            [Tooltip("The bugs, in turn (the list repeats: spider, roach = spider, roach, spider ...). " +
                     "Prefabs/Enemies/Enemies_Smarter.")]
            public GameObject[] bugs = Array.Empty<GameObject>();
            [Min(1)] public int count = 4;
            [Tooltip("At most this many of them out at once (the next comes as one goes).")]
            [Min(1)] public int mostAlive = 4;
        }

        public enum Step { Off, Lighting, Waiting, Fighting, Cleared, Faded, Skipped }

        [Header("The ring")]
        [Tooltip("Its size (metres round its middle). The player is in it while their head is over it.")]
        [Min(0.3f)] [SerializeField] private float radius = 1.05f;
        [Tooltip("The player has stepped in when their head is this far inside the edge (metres).")]
        [Min(0f)] [SerializeField] private float stepInDepth = 0.1f;
        [Tooltip("Out past the edge by this much (metres)...")]
        [Min(0f)] [SerializeField] private float outMargin = 0.15f;
        [Tooltip("...for this long (seconds): it fades and the fight is over.")]
        [Min(0f)] [SerializeField] private float leaveSeconds = 1.5f;
        [Tooltip("Not stepped into this long after it lit (seconds): skipped, the gate goes on.")]
        [Min(1f)] [SerializeField] private float waitSeconds = 20f;
        [Tooltip("Seconds it takes to light up, and to fade away.")]
        [Min(0.05f)] [SerializeField] private float lightSeconds = 1f;
        [Min(0.05f)] [SerializeField] private float fadeSeconds = 1.5f;

        [Header("Look (the green path's fairy ring)")]
        [SerializeField] private Color colour = new(0.55f, 1f, 0.45f, 1f);
        [Tooltip("The fairy dust's (additive) material: Data/Effects/Green Path Line.")]
        [SerializeField] private Material dustMaterial;
        [Tooltip("How much fairy dust (1 = as much as the green path's portal ring).")]
        [Range(0f, 2f)] [SerializeField] private float dustAmount = 0.6f;
        [Tooltip("While the player is out (before it fades) it runs this dim: the warning.")]
        [Range(0f, 1f)] [SerializeField] private float outDim = 0.3f;
        [Tooltip("A soft green light in its middle (the game has no bloom: this lights the floor for real).")]
        [Min(0f)] [SerializeField] private float lightIntensity = 2.5f;
        [Min(0.1f)] [SerializeField] private float lightRange = 3.2f;
        [SerializeField] private float lightHeight = 1.4f;
        [Tooltip("The shared puff where it lights and where each bug comes out (Smoke_Flash_Small_Puff_Green).")]
        [SerializeField] private GameObject puff;
        [Min(0.01f)] [SerializeField] private float puffSize = 0.5f;

        [Header("Waves")]
        [SerializeField] private Wave[] waves = Array.Empty<Wave>();
        [Tooltip("Seconds from one bug to the next (random between).")]
        [SerializeField] private Vector2 spawnEvery = new(0.6f, 1.2f);
        [Tooltip("Seconds after the player steps in before the first bug, and after a wave is beaten before the next.")]
        [Min(0f)] [SerializeField] private float firstAfter = 1f;
        [Min(0f)] [SerializeField] private float waveBreak = 3f;
        [Tooltip("A wave not beaten this long after it came (seconds): the next one comes anyway (never stuck).")]
        [Min(5f)] [SerializeField] private float waveMaxSeconds = 60f;
        [Tooltip("A bug comes out within this far of its spawn point, on the NavMesh (metres).")]
        [Min(0.1f)] [SerializeField] private float navReach = 2.5f;

        [Header("Reward (all waves beaten)")]
        [Min(0)] [SerializeField] private int rewardCandies = 10;
        [SerializeField] private GameObject[] candies = Array.Empty<GameObject>();

        [Header("The gate's HUD line ({0} the wave, {1} the waves)")]
        [SerializeField] private string waitLine = "STEP INTO THE RING";
        [SerializeField] private string waveLine = "WAVE {0}/{1}";
        [SerializeField] private string waveFlash = "WAVE {0}";

        [Header("Its own label (a gate with no HUD, e.g. gate 1's junkyard: the line floats over the ring)")]
        [Tooltip("How far out from its middle, on the rack's side (metres).")]
        [SerializeField] private float labelOut = 1.7f;
        [Tooltip("How high over the floor (metres).")]
        [SerializeField] private float labelHeight = 2.05f;
        [Min(0.1f)] [SerializeField] private float labelSize = 2.4f;
        [SerializeField] private Color labelColour = new(0.75f, 1f, 0.6f, 1f);

        [Header("Sounds (the user's own clips; empty = none)")]
        [SerializeField] private AudioClip lightSound;
        [Range(0f, 1f)] [SerializeField] private float lightVolume = 0.8f;
        [SerializeField] private AudioClip waveSound;
        [Range(0f, 1f)] [SerializeField] private float waveVolume = 0.8f;
        [SerializeField] private AudioClip clearSound;
        [Range(0f, 1f)] [SerializeField] private float clearVolume = 0.8f;

        /// <summary>Raised once when it's over (cleared, faded or skipped), as the gate hears it.</summary>
        public static event Action<FairyRing> Finished;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Finished = null;

        public Step Now { get; private set; } = Step.Off;
        public float Radius => radius;
        /// <summary>The wave now (1..Waves), 0 before the first.</summary>
        public int WaveNow { get; private set; }
        public int Waves => waves != null ? waves.Length : 0;
        /// <summary>Its bugs still alive.</summary>
        public int Alive => EnemyWave.Alive(this);
        /// <summary>Bugs sent out, and those the hole took when it ended (tests and the log).</summary>
        public int Spawned { get; private set; }
        public int Eaten { get; private set; }
        /// <summary>Seconds from stepping in to the end (0 if never stepped in).</summary>
        public float FightSeconds { get; private set; }
        /// <summary>The player's head is over the ring now.</summary>
        public bool PlayerInside => FlatToHead() <= radius;

        private Func<Vector3> spawnPoint;
        private Action<FairyRing> done;
        private Action<string> line, flash;
        private FairyDust dust;
        private Light glow;
        private float strength, target;
        private XROrigin origin;
        private Transform head;
        private HutongGames.PlayMaker.FsmFloat playerHealth;
        private float nextNudge;
        private readonly List<GameObject> mine = new();
        private readonly List<WeaponStand> rack = new();
        private TMPro.TextMeshPro label;
        private string labelLine, labelFlash;
        private float labelFlashUntil;

        /// <summary>
        /// Lights it here and runs it: Spawn At gives a bug's spawn point (a floor point; snapped to the NavMesh), Done is
        /// called once when it's over and has faded, Hud Line / Hud Flash show the gate's HUD text. No Hud Line: the ring
        /// shows its line (and flashes) itself, floating over its rack side (gate 1 has no gate HUD).
        /// </summary>
        public void Begin(Func<Vector3> spawnAt, Action<FairyRing> whenDone, Action<string> hudLine = null, Action<string> hudFlash = null)
        {
            if (Now != Step.Off) return;
            spawnPoint = spawnAt;
            done = whenDone;
            line = hudLine ?? (Action<string>)OwnLine;
            flash = hudFlash;
            if (flash == null && hudLine == null) flash = OwnFlash;
            StartCoroutine(Run());
        }

        private void Awake()
        {
            GetComponentsInChildren(true, rack);
            dust = FairyDust.Make(transform, dustMaterial, colour);
            var lamp = new GameObject("Ring Light");
            lamp.transform.SetParent(transform, false);
            lamp.transform.localPosition = Vector3.up * lightHeight;
            glow = lamp.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = colour;
            glow.range = lightRange;
            glow.intensity = 0f;
            glow.shadows = LightShadows.None;
            glow.enabled = false;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            float seconds = target > strength ? lightSeconds : fadeSeconds;
            strength = Mathf.MoveTowards(strength, target, dt / Mathf.Max(0.05f, seconds));
            if (dust != null) dust.Ring(transform, radius, strength * dustAmount, dt);
            if (glow != null)
            {
                glow.intensity = lightIntensity * strength;
                glow.enabled = strength > 0.001f;
            }
            UpdateLabel();
        }

        // ------------------------------------------------------------------ its own label (no gate HUD)

        private void OwnLine(string text)
        {
            labelLine = text;
            MakeLabel();
        }

        private void OwnFlash(string text)
        {
            labelFlash = text;
            labelFlashUntil = Time.time + 1.5f;
            MakeLabel();
        }

        private void MakeLabel()
        {
            if (label != null) return;
            var go = new GameObject("Ring Label");
            go.transform.SetParent(transform, false);
            label = go.AddComponent<TMPro.TextMeshPro>();
            label.alignment = TMPro.TextAlignmentOptions.Center;
            label.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            label.fontSize = labelSize;
            label.fontStyle = TMPro.FontStyles.Bold;
            label.outlineWidth = 0.2f;
            label.outlineColor = new Color32(10, 30, 5, 255);
            label.rectTransform.sizeDelta = new Vector2(4f, 0.8f);
            label.text = "";
            UpdateLabel();
        }

        // Over the rack's side of the ring, upright and turned to the player; it lights and fades with the ring.
        private void UpdateLabel()
        {
            if (label == null) return;
            bool flashing = Time.time < labelFlashUntil && !string.IsNullOrEmpty(labelFlash);
            string text = flashing ? labelFlash : labelLine ?? "";
            if (label.text != text) label.text = text;
            var c = labelColour;
            c.a *= Mathf.Clamp01(strength);
            label.color = c;
            label.transform.localScale = Vector3.one * (flashing ? 1.4f : 1f);
            var outward = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
            if (outward.sqrMagnitude < 0.0001f) outward = Vector3.forward;
            label.transform.position = transform.position + outward.normalized * labelOut + Vector3.up * labelHeight;
            var h = Head();
            if (h == null) return;
            var away = label.transform.position - h.position;
            away.y = 0f;
            if (away.sqrMagnitude > 0.0001f) label.transform.rotation = Quaternion.LookRotation(away, Vector3.up);
        }

        private void OnDestroy()
        {
            // Gone mid-fight (the gate cleared away): its bugs are no wave of anyone's any more.
            EnemyWave.Start(this);
        }

        private IEnumerator Run()
        {
            Now = Step.Lighting;
            target = 1f;
            Play(lightSound, lightVolume);
            if (puff != null) EffectPool.Play(puff, transform.position + Vector3.up * 0.3f, puffSize * 2f);
            Say(waitLine);
            for (float t = 0f; t < lightSeconds; t += Time.deltaTime) yield return null;

            // Waiting for the player to step in (the wait only runs while they're up and the game goes).
            Now = Step.Waiting;
            float waited = 0f;
            while (DistanceIn() < stepInDepth)
            {
                if (!Held()) waited += Time.deltaTime;
                if (waited >= waitSeconds)
                {
                    yield return End(Step.Skipped);
                    yield break;
                }
                yield return null;
            }

            Now = Step.Fighting;
            EnemyWave.Start(this);
            float fightStart = Time.time;
            Debug.Log("[Fairy Ring] Stepped in after " + waited.ToString("0.0") + " s: " + Waves + " waves.", this);
            if (Waves == 0)
            {
                yield return End(Step.Cleared);
                yield break;
            }
            int w = -1, sent = 0;
            float waveLeft = 0f, spawnIn = 0f, breakLeft = firstAfter, outFor = 0f;
            while (true)
            {
                float dt = Time.deltaTime;
                bool held = Held();
                // Out of the ring too long: it fades. While out it runs dim (the warning).
                if (!held)
                {
                    outFor = DistanceIn() < -outMargin ? outFor + dt : 0f;
                    if (outFor >= leaveSeconds)
                    {
                        FightSeconds = Time.time - fightStart;
                        yield return End(Step.Faded);
                        yield break;
                    }
                }
                target = outFor > 0f ? Mathf.Lerp(1f, outDim, outFor / Mathf.Max(0.01f, leaveSeconds)) : 1f;
                if (held)
                {
                    yield return null;
                    continue;
                }
                Nudge();

                // Between waves (and before the first).
                if (breakLeft >= 0f)
                {
                    breakLeft -= dt;
                    if (breakLeft < 0f)
                    {
                        w++;
                        sent = 0;
                        waveLeft = waveMaxSeconds;
                        spawnIn = 0.2f;
                        WaveNow = w + 1;
                        flash?.Invoke(string.Format(waveFlash, WaveNow, Waves));
                        Say(string.Format(waveLine, WaveNow, Waves));
                        Play(waveSound, waveVolume);
                    }
                    yield return null;
                    continue;
                }

                var wave = waves[w];
                int count = wave != null ? Mathf.Max(1, wave.count) : 0;
                waveLeft -= dt;
                int alive = EnemyWave.Alive(this);
                if (sent < count)
                {
                    spawnIn -= dt;
                    if (spawnIn <= 0f)
                    {
                        if (alive < Mathf.Max(1, wave.mostAlive) && EnemyLimit.TryTakeSlot())
                        {
                            if (SpawnOne(wave, sent)) Spawned++;
                            sent++;   // a missing prefab still counts, so the wave can end
                            spawnIn = Random.Range(spawnEvery.x, Mathf.Max(spawnEvery.x, spawnEvery.y));
                        }
                        else spawnIn = 0.25f;   // no room yet: soon again
                    }
                }
                bool beaten = sent >= count && alive == 0;
                if (beaten || waveLeft <= 0f)
                {
                    Debug.Log("[Fairy Ring] Wave " + WaveNow + "/" + Waves + (beaten ? " beaten" : " ran out of time (" + alive + " left)") +
                              " " + (waveMaxSeconds - waveLeft).ToString("0.0") + " s after it came.", this);
                    if (w + 1 >= Waves)
                    {
                        // The last one: beaten, or out of time (a stuck bug must not cost the player the candies).
                        FightSeconds = Time.time - fightStart;
                        yield return End(Step.Cleared);
                        yield break;
                    }
                    breakLeft = waveBreak;
                }
                yield return null;
            }
        }

        private IEnumerator End(Step how)
        {
            Now = how;
            target = 0f;
            Say(null);
            if (how == Step.Cleared)
            {
                Play(clearSound, clearVolume);
                if (rewardCandies > 0 && candies != null && candies.Length > 0)
                    CandyFountain.Play(RewardSpot(), rewardCandies, candies, 1f, new Vector2(3f, 4.2f), new Vector2(0.3f, 1f));
            }
            // What's still about goes into a purple hole over the ring (it fades, or the last wave ran out of time).
            var left = new List<GameObject>();
            foreach (var bug in mine)
                if (bug != null && EnemyWave.IsAlive(bug)) left.Add(bug);
            Eaten = left.Count;
            if (left.Count > 0 && !PurpleHole.EatOnly(left, transform.position))
                foreach (var bug in left) EnemyWave.Kill(bug);
            EnemyWave.Start(this);
            foreach (var stand in rack)
                if (stand != null) stand.Retire();
            Debug.Log("[Fairy Ring] " + how + ": wave " + WaveNow + "/" + Waves + ", " + Spawned + " bugs came, " + Eaten +
                      " went into the hole, " + FightSeconds.ToString("0.0") + " s in the ring.", this);

            for (float t = 0f; t < fadeSeconds; t += Time.deltaTime) yield return null;
            for (float t = 0f; t < 4f && left.Count > 0 && PurpleHole.Busy; t += Time.deltaTime) yield return null;
            Finished?.Invoke(this);
            var call = done;
            done = null;
            try { call?.Invoke(this); }
            catch (Exception e) { Debug.LogException(e, this); }

            // Gone once the rack is (a weapon in a hand stays until it's let go) and the last sparkles are out.
            float earliest = Time.time + 4.5f;
            while (Time.time < earliest || rack.Exists(stand => stand != null)) yield return null;
            Destroy(gameObject);
        }

        // One bug of the wave, out at a spawn point (on the NavMesh), coming for the player at once.
        private bool SpawnOne(Wave wave, int index)
        {
            if (wave.bugs == null || wave.bugs.Length == 0) return false;
            var prefab = wave.bugs[index % wave.bugs.Length];
            if (prefab == null) return false;
            var at = transform.position + transform.forward * 10f;
            bool onNav = false;
            for (int tries = 0; tries < 4 && !onNav; tries++)
            {
                var p = spawnPoint != null ? spawnPoint() : at;
                if (NavMesh.SamplePosition(p, out var hit, navReach, NavMesh.AllAreas))
                {
                    at = hit.position;
                    onNav = true;
                }
                else at = p;
            }
            if (!onNav) Debug.LogWarning("[Fairy Ring] No NavMesh within " + navReach + " m of a spawn point: the bug comes out at " + at + ".", this);
            var face = transform.position - at;
            face.y = 0f;
            var turn = face.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(face) : Quaternion.identity;
            var holder = GateExit.Global("CurrentlySpawnedStuffs");
            var bug = Instantiate(prefab, at, turn, holder != null ? holder.transform : null);
            mine.Add(bug);
            EnemyWave.Add(this, bug);
            if (bug.TryGetComponent(out SpiderBrain brain)) brain.ComeAtOnce();
            if (puff != null) EffectPool.Play(puff, at + Vector3.up * 0.2f, puffSize);
            return true;
        }

        // Its bugs that lost interest (far up a lane, out of sight) come again.
        private void Nudge()
        {
            if (Time.time < nextNudge) return;
            nextNudge = Time.time + 2f;
            mine.RemoveAll(bug => bug == null);
            foreach (var bug in mine)
                if (EnemyWave.IsAlive(bug) && bug.TryGetComponent(out SpiderBrain brain)) brain.Notice();
        }

        // The candies: up out of a point in front of the player, kept over the ring.
        private Vector3 RewardSpot()
        {
            var centre = transform.position;
            var h = Head();
            if (h == null) return centre + Vector3.up * 1.2f;
            var fwd = Vector3.ProjectOnPlane(h.forward, Vector3.up);
            if (fwd.sqrMagnitude < 0.0001f) fwd = transform.forward;
            var at = new Vector3(h.position.x, centre.y, h.position.z) + fwd.normalized * 0.8f;
            var off = at - centre;
            off.y = 0f;
            float keep = Mathf.Max(0.2f, radius - 0.3f);
            if (off.magnitude > keep) at = centre + off.normalized * keep;
            return at + Vector3.up * 1.1f;
        }

        private void Say(string text) => line?.Invoke(text);

        private void Play(AudioClip clip, float volume)
        {
            if (clip != null) AudioSource.PlayClipAtPoint(clip, transform.position + Vector3.up * 1.2f, volume);
        }

        // How far the player's head is inside the edge (metres; below 0 = outside).
        private float DistanceIn() => radius - FlatToHead();

        private float FlatToHead()
        {
            var h = Head();
            if (h == null) return float.MaxValue;
            var d = h.position - transform.position;
            d.y = 0f;
            return d.magnitude;
        }

        private Transform Head()
        {
            if (head != null && head.gameObject.activeInHierarchy) return head;
            if (origin == null) origin = FindAnyObjectByType<XROrigin>();
            head = origin != null && origin.Camera != null ? origin.Camera.transform : (Camera.main != null ? Camera.main.transform : null);
            return head;
        }

        // Nothing moves on while the player is down (health out, the lucky coins, a revive) or the game is stopped.
        private bool Held()
        {
            if (Time.timeScale <= 0f || Game.Menus.PauseMenu.IsPaused || Game.Menus.PauseMenu.IsHeld) return true;
            if (playerHealth == null)
            {
                if (origin == null) origin = FindAnyObjectByType<XROrigin>();
                if (origin != null)
                    foreach (var fsm in origin.GetComponents<PlayMakerFSM>())
                        if (fsm.FsmName == "PlayerHealth") playerHealth = fsm.FsmVariables.FindFsmFloat("PlayerHealth");
            }
            return Game.Saving.Checkpoints.IsDying ||
                   (Game.Combat.PlayerRevive.Instance != null && Game.Combat.PlayerRevive.Instance.IsReviving) ||
                   (playerHealth != null && playerHealth.Value <= 0f);
        }

        // ---------------------------------------------------------------- tests

        /// <summary>Every bug of it alive now dies (as if beaten).</summary>
        [ContextMenu("Test: Beat Its Bugs")]
        public void TestBeatBugs()
        {
            foreach (var bug in mine.ToArray())
                if (bug != null) EnemyWave.Kill(bug);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.55f, 1f, 0.45f, 0.9f);
            const int n = 32;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n, b = (i + 1) * Mathf.PI * 2f / n;
                Gizmos.DrawLine(transform.position + new Vector3(Mathf.Cos(a), 0.02f, Mathf.Sin(a)) * radius,
                                transform.position + new Vector3(Mathf.Cos(b), 0.02f, Mathf.Sin(b)) * radius);
            }
        }
    }
}
