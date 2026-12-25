using System.Collections;
using System.Collections.Generic;
using Clover429;
using Game.Bonus;
using Game.Locomotion;
using Game.Saving;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Game.Adventure
{
    /// <summary>
    /// A won room's little chest (user, 2026-12-24, docs/429-Room-Rewards.md): it pops up within reach, its lid opens with the
    /// paid sound, green Wraps fly to the wrist, and the room's candies to eat wait in the air beside it.
    /// - Only a show: the Wraps are in the pocket and in the save before it comes. Its look has no colliders and no loot; the
    ///   flying Wraps are drawings. No seed, no armor, nothing to wait for: it goes by itself.
    /// - The candies are the game's own, picked at random, made once. Nobody has to take them.
    /// - Another run or slot, or the coins in the air: what isn't out yet doesn't come.
    /// </summary>
    public class RewardChest : MonoBehaviour
    {
        public static RewardChest Current { get; private set; }

        /// <summary>For tests: candies made since the game started, and where the last chest stood.</summary>
        public static int CandiesMade { get; private set; }
        public static Vector3 LastSpot { get; private set; }

        private const float LidAt = 0.28f, WrapsAt = 0.5f, FlySeconds = 0.6f, FlyEvery = 0.07f, WrapSize = 0.075f;
        // The candies stand this far to the sides of the chest (degrees round the player), the nearest to the front first.
        private static readonly float[] Sides = { 40f, -40f, 80f, -80f, 60f, -60f, 100f, -100f };
        // The open lid's top, as a share of how wide the chest is (from its floor), and how far under the eyes the candies wait.
        private const float LidTop = 1.15f, CandyUnder = 0.48f;
        // Half of a candy's looks, and how far apart two of them stand at least.
        private const float CandyLooks = 0.2f, CandiesApart = 0.4f;
        // Everything solid but the player, their hands and weapons, and see-through helpers.
        private static int Solid => Physics.DefaultRaycastLayers & ~((1 << 3) | (1 << 5) | (1 << 7) | (1 << 9) | (1 << 29) | (1 << 30));

        private WrapPay.Receipt receipt;
        private AdventureSettings.Rewards set;
        private int candies;
        private Transform look;
        private RectTransform wraps;
        private bool closing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
            CandiesMade = 0;
            LastSpot = default;
        }

        public static void Begin(WrapPay.Receipt receipt, int candies)
        {
            if (Current != null) Current.Close();
            Current = new GameObject("Reward Chest").AddComponent<RewardChest>();
            Current.receipt = receipt;
            Current.candies = candies;
            Current.set = AdventureSettings.I.rewards;
        }

        /// <summary>It goes now, and what hasn't come out of it stays in it (candies already out stay).</summary>
        public void Close()
        {
            if (Current == this) Current = null;
            closing = true;
            if (this != null) Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
            if (wraps != null) Destroy(wraps.gameObject);
        }

        private bool Stale => closing || !receipt.Current;

        private IEnumerator Start()
        {
            // (Down as the room was won: it waits for how the coins land. A game over starts another run.)
            while (!Stale && (Camera.main == null || Checkpoints.IsDying)) yield return null;
            if (Stale) { Close(); yield break; }

            var head = Camera.main.transform;
            float yaw = Spot(head, out var at);
            LastSpot = at;
            transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw + 180f, 0f));
            bool still = set.lessMotion;
            Animator lid = null;
            if (set.chest && set.chestLook != null)
            {
                look = Instantiate(set.chestLook, transform, false).transform;
                lid = look.GetComponentInChildren<Animator>();
                if (lid != null)
                {
                    // Shut, on its foot (the state it starts in is its fall from above).
                    lid.Play(OpenState, 0, 0f);
                    lid.Update(0f);
                    lid.speed = 0f;
                }
                Fit();
                Puff(at, 0.3f);
            }
            for (float s = 0f; s < LidAt && look != null && !still; s += Time.deltaTime)
            {
                // Up with a small bounce.
                float k = s / LidAt - 1f;
                transform.localScale = Vector3.one * Mathf.Max(0.02f, 1f + 2.2f * k * k * k + 1.2f * k * k);
                yield return null;
            }
            transform.localScale = Vector3.one;
            if (Stale) { Close(); yield break; }
            if (lid != null)
            {
                lid.speed = 1f;
                // (Less motion: open already.)
                lid.Play(OpenState, 0, still ? 1f : 0f);
            }
            TrialSound.Play(AdventureSettings.I.offers.paidSound, at, 0.8f);

            yield return new WaitForSeconds(WrapsAt - LidAt);
            if (Stale) { Close(); yield break; }
            if (!still && set.flying > 0 && set.chest) StartCoroutine(Fly(at + Vector3.up * set.chestSize * 0.45f));
            yield return Candies(head, yaw, still);

            yield return new WaitForSeconds(Mathf.Max(0.5f, set.chestSeconds - WrapsAt));
            while (wraps != null) yield return null;
            if (look != null && !still)
                for (float s = 0f; s < 0.2f; s += Time.deltaTime)
                {
                    transform.localScale = Vector3.one * Mathf.Max(0.02f, 1f - s / 0.2f);
                    yield return null;
                }
            if (look != null) Puff(at, 0.25f);
            Close();
        }

        // The next choice is up: it's never in front of that.
        private void Update()
        {
            if (look == null || ChoiceBoard.Current == null || !ChoiceBoard.Current.Placed) return;
            Destroy(look.gameObject);
            look = null;
        }

        private static readonly int OpenState = Animator.StringToHash("Chest_Open");

        private static void Puff(Vector3 at, float size)
        {
            var puff = AdventureSettings.I.rooms.puff;
            if (puff != null) EffectPool.Play(puff, at, size);
        }

        // As wide as it should be, its foot on the spot, its front (its lid opens away from it) to the player.
        private void Fit()
        {
            look.localPosition = Vector3.zero;
            look.localRotation = Quaternion.Euler(0f, 180f, 0f);
            look.localScale = Vector3.one;
            var box = new Bounds(look.position, Vector3.zero);
            bool any = false;
            foreach (var r in look.GetComponentsInChildren<Renderer>())
            {
                var b = r.bounds;
                // (A skinned one tells its old size until it's drawn: worked out from its bone as it is now.)
                if (r is SkinnedMeshRenderer skin && skin.rootBone != null)
                {
                    var l = skin.localBounds;
                    b = new Bounds(skin.rootBone.TransformPoint(l.center), Vector3.zero);
                    for (int i = 0; i < 8; i++)
                        b.Encapsulate(skin.rootBone.TransformPoint(l.center + Vector3.Scale(l.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i >> 1 & 2) - 1))));
                }
                if (!any) { box = b; any = true; }
                else box.Encapsulate(b);
            }
            float wide = Mathf.Max(box.size.x, box.size.z);
            if (wide < 0.001f) return;
            float by = set.chestSize / wide;
            look.localScale = Vector3.one * by;
            look.position = transform.position - new Vector3(box.center.x - transform.position.x, box.min.y - transform.position.y, box.center.z - transform.position.z) * by;
        }

        // ------------------------------------------------------------------------------------------------ where

        private static float FloorUnder(Transform head)
        {
            var rig = head.GetComponentInParent<Unity.XR.CoreUtils.XROrigin>();
            return rig != null ? rig.transform.position.y : head.position.y - 1.6f;
        }

        // In front of the player, within reach of somebody sitting; to the side, or nearer, when something solid is there.
        private float Spot(Transform head, out Vector3 at)
        {
            var ahead = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (ahead.sqrMagnitude < 0.01f) ahead = Vector3.ProjectOnPlane(head.up, Vector3.up);
            float yaw = Quaternion.LookRotation(ahead).eulerAngles.y, least = FloorUnder(head) + 0.3f;
            float y = Mathf.Max(least, head.position.y - set.chestUnderEyes);
            foreach (float turn in new[] { 0f, 28f, -28f, 56f, -56f, 84f, -84f })
                foreach (float far in new[] { set.chestAhead, set.chestAhead * 0.8f })
                {
                    at = On(head, yaw + turn, far, y);
                    if (Free(head, at + Vector3.up * set.chestSize * 0.4f, set.chestSize * 0.5f)) return yaw + turn;
                }
            at = On(head, yaw, set.chestAhead * 0.8f, y);
            return yaw;
        }

        private static Vector3 On(Transform head, float yaw, float far, float y)
        {
            var at = head.position + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * far;
            at.y = y;
            return at;
        }

        private static bool Free(Transform head, Vector3 at, float radius) =>
            !Physics.CheckSphere(at, radius, Solid, QueryTriggerInteraction.Ignore) &&
            !Physics.Linecast(head.position, at, Solid, QueryTriggerInteraction.Ignore);

        // ------------------------------------------------------------------------------------------------ the candies to eat

        // (One a frame: four at once is a frame too long.)
        private IEnumerator Candies(Transform head, float yaw, bool still)
        {
            if (candies <= 0 || set.candies == null || set.candies.Length == 0) yield break;
            var holder = Game.Gates.GateExit.Global("CurrentlySpawnedStuffs");
            float floor = FloorUnder(head), y = Mathf.Max(floor + 0.45f, head.position.y - CandyUnder);
            // Where, before any is made: with room for it, else any spot at all; never over a hole in the floor.
            var spots = new List<(Vector3 at, float side)>();
            for (int round = 0; round < 2 && spots.Count < candies; round++)
                foreach (float side in Sides)
                {
                    if (spots.Count >= candies) break;
                    var at = On(head, yaw + side, set.chestAhead, y);
                    if (spots.Exists(s => (s.at - at).sqrMagnitude < CandiesApart * CandiesApart)) continue;
                    if (FallEdge.Covers(new Vector3(at.x, floor + 0.05f, at.z))) continue;
                    if (round == 0 && !Free(head, at, CandyLooks)) continue;
                    spots.Add((at, side));
                }
            var left = new List<GameObject>();
            var bodies = new List<Collider[]>();
            int made = 0;
            foreach (var (at, side) in spots)
            {
                // (Not the same one again before each has come.)
                if (left.Count == 0) left.AddRange(set.candies);
                int i = Random.Range(0, left.Count);
                var prefab = left[i];
                left.RemoveAt(i);
                if (prefab == null) continue;
                var candy = Instantiate(prefab, at, Quaternion.Euler(0f, yaw + side, 0f), holder != null ? holder.transform : null);
                // (What they bump with is wider than they look: these never push each other away.)
                var own = candy.GetComponentsInChildren<Collider>();
                foreach (var before in bodies)
                    foreach (var a in before)
                        if (a != null)
                            foreach (var b in own) Physics.IgnoreCollision(a, b);
                bodies.Add(own);
                candy.AddComponent<WaitingCandy>().Begin(set.candiesWait, !still);
                Puff(at, 0.12f);
                made++;
                CandiesMade++;
                yield return null;
                if (Stale) break;
            }
            Debug.Log($"[Wraps] {receipt.From}: {made} of {candies} candies to eat beside the chest.");
        }

        // ------------------------------------------------------------------------------------------------ the flying Wraps

        // Drawings on one canvas: nothing to pick up, no physics.
        private IEnumerator Fly(Vector3 from)
        {
            int count = Mathf.Min(set.flying, Mathf.Max(3, receipt.Credited));
            wraps = WorldUI.CreatePanel("Flying Wraps", 10f, 10f, 0.001f, Color.clear);
            wraps.position = from;
            wraps.GetComponent<Canvas>().sortingOrder = 20;
            var icons = new RectTransform[count];
            var side = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                icons[i] = CloverIcon.Make(wraps, "Wrap", CloverIcon.Kind.Candy, Color.white).rectTransform;
                icons[i].sizeDelta = new Vector2(WrapSize * 1300f, WrapSize * 1000f);
                icons[i].gameObject.SetActive(false);
                side[i] = Random.insideUnitSphere * 0.12f + Vector3.up * Random.Range(0.16f, 0.3f);
            }
            for (float s = 0f; s < FlySeconds + (count - 1) * FlyEvery && !Stale; s += Time.deltaTime)
            {
                if (Camera.main == null) break;
                var head = Camera.main.transform;
                var to = Pocket(head);
                for (int i = 0; i < count; i++)
                {
                    float k = (s - i * FlyEvery) / FlySeconds;
                    bool on = k > 0f && k < 1f;
                    if (icons[i].gameObject.activeSelf != on) icons[i].gameObject.SetActive(on);
                    if (!on) continue;
                    float e = k * k * (3f - 2f * k);
                    var at = Vector3.Lerp(Vector3.Lerp(from, from + side[i], e * 2f), Vector3.Lerp(from + side[i], to, e), e);
                    icons[i].position = at;
                    icons[i].rotation = Quaternion.LookRotation(at - head.position, Vector3.up) * Quaternion.Euler(0f, 0f, Mathf.Sin(k * 6f + i) * 25f);
                    icons[i].localScale = Vector3.one * (k < 0.2f ? k * 5f : k > 0.75f ? Mathf.Lerp(1f, 0.35f, (k - 0.75f) * 4f) : 1f);
                }
                yield return null;
            }
            if (wraps != null) Destroy(wraps.gameObject);
            wraps = null;
        }

        private Transform wrist;

        // The wrist the inventory is on; with no hand to be seen there, a place low in the view.
        /// <summary>The open lid's top edge while a chest stands there (null: none): the receipt stays above it.</summary>
        public static Vector3? Top => Current != null && Current.look != null
            ? Current.transform.position - Current.transform.forward * Current.set.chestSize * 0.4f + Vector3.up * Current.set.chestSize * LidTop : null;

        private Vector3 Pocket(Transform head)
        {
            if (wrist == null)
            {
                var pocket = FindAnyObjectByType<Game.Inventory.WristInventoryUI>(FindObjectsInactive.Include);
                if (pocket != null) wrist = pocket.transform.parent;
            }
            if (wrist != null && wrist.gameObject.activeInHierarchy)
            {
                float far = Vector3.Distance(wrist.position, head.position);
                if (far > 0.12f && far < 1.3f) return wrist.position;
            }
            var ahead = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
            return head.position + ahead * 0.55f + Vector3.down * 0.35f - Vector3.Cross(Vector3.up, ahead) * 0.15f;
        }
    }

    /// <summary>
    /// A candy that waits in the air to be taken (Reward Chest). Taken, hit by the player or pulled by the magnet, or after its
    /// seconds, it's the candy it always was: this goes. The broken pumpkin's pieces and loose pillows don't knock it down. (Held in place by its body's own locks, so the grab and the throw work as ever.)
    /// </summary>
    public class WaitingCandy : MonoBehaviour
    {
        private Rigidbody body;
        private XRGrabInteractable grab;
        private RigidbodyConstraints was;
        private Vector3 full;
        private float until, grow = 1f;
        private bool waiting;

        public bool Waiting => waiting;

        public void Begin(float seconds, bool grows)
        {
            until = Time.time + seconds;
            full = transform.localScale;
            if (TryGetComponent(out body))
            {
                was = body.constraints;
                body.constraints = RigidbodyConstraints.FreezeAll;
            }
            if (TryGetComponent(out grab)) grab.selectEntered.AddListener(OnTaken);
            waiting = true;
            if (!grows) return;
            grow = 0f;
            transform.localScale = full * 0.2f;
        }

        private void Update()
        {
            if (grow < 1f)
            {
                grow = Mathf.Min(1f, grow + Time.deltaTime / 0.25f);
                transform.localScale = full * Mathf.Lerp(0.2f, 1f, grow * (2f - grow));
            }
            // (The magnet takes its weight away as it pulls.)
            if (waiting && (Time.time >= until || (body != null && !body.useGravity))) LetGo();
        }

        private void OnTaken(SelectEnterEventArgs _) => LetGo();

        private void OnCollisionEnter(Collision hit)
        {
            if (waiting && hit.relativeVelocity.sqrMagnitude > 1f && ByHand(hit.rigidbody)) LetGo();
        }

        // The player's fist, or something in their hand.
        private static bool ByHand(Rigidbody by) =>
            by != null && (Game.Combat.Fist.IsFistBall(by) || (by.TryGetComponent(out XRGrabInteractable thing) && thing.isSelected));

        private void LetGo()
        {
            waiting = false;
            transform.localScale = full;
            if (body != null)
            {
                body.constraints = was;
                body.WakeUp();
            }
            Destroy(this);
        }

        private void OnDestroy()
        {
            if (grab != null) grab.selectEntered.RemoveListener(OnTaken);
        }
    }
}
