using System.Collections;
using System.Collections.Generic;
using Game.Combat;
using Game.Rooms;
using HutongGames.PlayMaker.Actions;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Game.Adventure
{
    /// <summary>
    /// The tree's last gift (The Last Garden, 2026-12-28): only when it really took the giants' blow for the Knight (Giant
    /// Smash says so), its fruits fly up, and once the final boss's arena stands they come down round the Knight as ordinary
    /// balls to throw: three groups of four. Once for each tree: a second giant, a tree that fell before, the song's end or a
    /// boss tried again bring none. The arena's own presents, the boss and his health are as ever. It ends with the arena,
    /// or as soon as the run goes anywhere else.
    /// </summary>
    public class LastGift : MonoBehaviour
    {
        private const string SweepTag = "Fairy_Shield";
        // GAMESTAGES on the way from the tree to the end of the final fight.
        private static readonly HashSet<string> Road = new() { "Wait For the Punch", "clean it", "BOSS" };
        // The presents come 2.5 s after the sweep; the fruits right behind them.
        private const float After = 3.2f, Fall = 0.6f, KeepOff = 1.25f;

        public static LastGift Current { get; private set; }

        /// <summary>For tests: how many it sent up, and how many lay down.</summary>
        public int Sent { get; private set; }
        public int Landed { get; private set; }
        public int Blocked { get; private set; }
        public IReadOnlyList<GameObject> Fruits => fruits;

        private readonly List<GameObject> fruits = new();
        private GardenSettings set;
        private BossArenaBorder border;
        private Game.Enemies.PumpkinBossBrain boss;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        /// <summary>A new rooftop: nothing is owed from an earlier one.</summary>
        public static void Begin()
        {
            if (Current != null) Destroy(Current.gameObject);
            Current = null;
            GiantSmash.TreeSaved -= OnSaved;
            if (GardenSettings.GiftOn) GiantSmash.TreeSaved += OnSaved;
        }

        private static void OnSaved(GameObject tree)
        {
            // Once for this tree.
            GiantSmash.TreeSaved -= OnSaved;
            if (Current != null || !GardenSettings.GiftOn) return;
            Current = new GameObject("Last Gift").AddComponent<LastGift>();
            Current.set = GardenSettings.I;
            Current.StartCoroutine(Current.Up(tree != null ? tree.transform.position : Vector3.zero));
            Current.StartCoroutine(Current.Run());
        }

        private void Update()
        {
            var stages = GameStages.Fsm();
            if (stages == null || !Road.Contains(stages.ActiveStateName)) Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
            if (!gameObject.scene.isLoaded || !Application.isPlaying) return;
            // Those still lying there go with the arena; one in a hand stays in it.
            foreach (var f in fruits)
            {
                if (f == null || (f.TryGetComponent(out XRGrabInteractable grab) && grab.isSelected)) continue;
                if (set.steam != null) EffectPool.Play(set.steam, f.transform.position + Vector3.up * 0.2f, 0.6f);
                Destroy(f);
            }
        }

        // The fruits leave the breaking tree, straight up and out of sight, each with a line of light.
        private IEnumerator Up(Vector3 tree)
        {
            int count = set.groups * set.groupOf;
            var flying = new List<(Transform it, Vector3 from, Vector3 way, float later)>();
            for (int i = 0; i < count; i++)
            {
                float turn = i * 137.5f * Mathf.Deg2Rad, out_ = 0.9f + 1.4f * ((i * 5) % count) / count;
                var way = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn));
                var from = tree + way * out_ + Vector3.up * (2.6f + 1.3f * ((i * 7) % count) / count);
                flying.Add((Picture(from, 0.45f), from, way, 0.05f * i));
                Sent++;
            }
            const float seconds = 1.5f, high = 24f;
            for (float t = 0f; t < seconds + 0.05f * count; t += Time.deltaTime)
            {
                foreach (var f in flying)
                {
                    if (f.it == null) continue;
                    float s = (t - f.later) / seconds;
                    if (s <= 0f) continue;
                    if (s >= 1f) { Destroy(f.it.gameObject); continue; }
                    f.it.position = f.from + f.way * (0.8f * s) + Vector3.up * (high * s * s);
                }
                yield return null;
            }
            foreach (var f in flying) if (f.it != null) Destroy(f.it.gameObject);
        }

        // A fruit that's only a picture, with a line of light behind it.
        private Transform Picture(Vector3 at, float size)
        {
            var it = new GameObject("Fruit Of Light").transform;
            it.SetParent(transform, false);
            it.position = at;
            var look = ModelLook.Make(set.fruit, it, size);
            if (look != null) look.Turn = 0f;
            var protect = ProtectSettings.I;
            if (protect == null || protect.band == null) return it;
            var line = it.gameObject.AddComponent<TrailRenderer>();
            line.sharedMaterial = protect.band;
            line.time = 0.5f;
            line.startWidth = size * 0.55f;
            line.endWidth = 0f;
            line.minVertexDistance = 0.12f;
            line.startColor = set.green;
            line.endColor = new Color(set.green.r, set.green.g, set.green.b, 0f);
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return it;
        }

        private IEnumerator Run()
        {
            // The final arena stands, its sweep is over, and the rooftop's own edges are gone.
            float since = Time.time;
            while (true)
            {
                if (border == null) border = Grown();
                if (border == null || GameObject.FindWithTag(SweepTag) != null || Locomotion.FallEdge.Covers(Middle)) since = Time.time;
                if (Time.time - since >= After) break;
                yield return new WaitForSeconds(0.2f);
            }
            for (int g = 0; g < set.groups; g++)
            {
                StartCoroutine(Group(g));
                yield return new WaitForSeconds(set.groupGap);
            }
        }

        private static BossArenaBorder Grown()
        {
            foreach (var b in FindObjectsByType<BossArenaBorder>(FindObjectsSortMode.None)) if (b.Grown) return b;
            return null;
        }

        private Vector3 Middle => border != null ? border.transform.TransformPoint(new Vector3(0f, border.floorY, 0f)) : Vector3.zero;

        // Four beside each other: left and right in front of the Knight, then behind.
        private IEnumerator Group(int g)
        {
            var eyes = Camera.main != null ? Camera.main.transform : transform;
            var ahead = Vector3.ProjectOnPlane(eyes.forward, Vector3.up);
            ahead = ahead.sqrMagnitude > 0.01f ? ahead.normalized : Vector3.forward;
            float turn = g == 0 ? -48f : g == 1 ? 48f : 180f + 40f * (g - 2);
            for (int i = 0; i < set.groupOf; i++)
            {
                Vector3 spot = default;
                bool found = false;
                // Blocked ground is tried again, a little further round and out, for a while.
                for (int wait = 0; wait < 20 && !found; wait++)
                {
                    for (int k = 0; k < 14 && !found; k++)
                    {
                        float a = turn + (i - (set.groupOf - 1) * 0.5f) * 13f + (k + 1) / 2 * (k % 2 == 0 ? 17f : -17f);
                        float far = Mathf.Lerp(set.landsAt.x, set.landsAt.y, (i % 2 + 0.35f * (k / 4)) / 2f);
                        spot = eyes.position + Quaternion.AngleAxis(a, Vector3.up) * ahead * far;
                        spot.y = Middle.y;
                        found = Free(spot, eyes.position);
                    }
                    if (!found) yield return new WaitForSeconds(0.5f);
                }
                if (!found) { Blocked++; continue; }
                taken.Add(spot);
                StartCoroutine(Down(spot));
                yield return new WaitForSeconds(0.11f);
            }
        }

        private readonly List<Vector3> taken = new();
        private static readonly Collider[] near = new Collider[16];

        private bool Free(Vector3 at, Vector3 eyes)
        {
            if (Flat(at - eyes) < KeepOff) return false;
            foreach (var t in taken) if (Flat(t - at) < 0.55f) return false;
            // On the arena's floor, not at its edge.
            var on = border.transform.InverseTransformPoint(at);
            var scale = border.transform.lossyScale;
            if (Mathf.Abs(on.x) > border.halfSize.x - 1.3f / Mathf.Max(0.01f, scale.x) || Mathf.Abs(on.z) > border.halfSize.y - 1.3f / Mathf.Max(0.01f, scale.z)) return false;
            if (Locomotion.FallEdge.Covers(at)) return false;
            if (boss == null) boss = FindAnyObjectByType<Game.Enemies.PumpkinBossBrain>();
            if (boss != null && Flat(at - boss.transform.position) < set.offBoss) return false;
            int n = Physics.OverlapSphereNonAlloc(at + Vector3.up * 0.45f, 0.32f, near, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (near[i] != null && !Fist.IsFistBall(near[i])) return false;
            return true;
        }

        private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        private IEnumerator Down(Vector3 spot)
        {
            var picture = Picture(spot + Vector3.up * 11f, 0.34f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / Fall)
            {
                picture.position = spot + Vector3.up * Mathf.Lerp(11f, 0.25f, t);
                yield return null;
            }
            Destroy(picture.gameObject);
            // An ordinary ball from here on, made on the ground so it can't break falling.
            var made = Instantiate(set.fruit, spot + Vector3.up * 0.03f, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            // (No nasty surprise in a gift.)
            if (made.TryGetComponent(out Game.Enemies.TurnsIntoBowler bowler)) Destroy(bowler);
            if (made.TryGetComponent(out Game.Enemies.TurnsIntoFatPumpkin fat)) Destroy(fat);
            fruits.Add(made);
            Landed++;
            var protect = ProtectSettings.I;
            if (protect != null && protect.greenPuff != null) EffectPool.Play(protect.greenPuff, spot + Vector3.up * 0.2f, 0.55f);
            if (Landed % set.groupOf == 1) Game.Bonus.TrialSound.Play(set.landSound, spot, 0.5f, 1f + 0.06f * (Landed / set.groupOf), 0f, 5f);
        }
    }
}
