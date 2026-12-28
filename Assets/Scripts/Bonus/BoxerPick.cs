using System.Collections;
using System.Collections.Generic;
using Game.Combat;
using Game.VFX;
using TMPro;
using UnityEngine;

namespace Game.Bonus
{
    /// <summary>
    /// The pumpkin man's level pick (user 2026-12-05: "Punch one to fight that level"): three of his heads float up in
    /// front of the player, each wearing a face, with a name and a line over it; a fist near one makes it perk up and
    /// wiggle; the first one punched is the pick, the others sink away, and the picked one can fly off to where the man
    /// comes and burst there. Used by the Living room's Pumpkin Sparring (EASY / HARD / DEVIL, candies x1-3) and by the
    /// Boxing Gate (EASY / HARD / EXPERT, 4 / 6 / 9 seed pieces). Added at runtime by them (AddComponent), set up with
    /// Set Up, then Run.
    /// </summary>
    public class BoxerPick : MonoBehaviour
    {
        /// <summary>One of the heads: its name (big), its line (small, under), its colour and face.</summary>
        public struct Choice
        {
            public string name;
            public string line;
            public Color colour;
            public PumpkinBoxer.Face face;
        }

        private const float RiseSeconds = 0.7f;
        private const float LabelAbove = 0.3f;
        // The same over a head with a hat: this far over the top of what it wears, at size 1.
        private const float LabelOverHat = 0.17f;
        // A fist this near a head makes it perk up.
        private const float EagerReach = 0.35f;

        // A head floating up for the pick: its holder (moved, sized, punched back on a spring), the copied head in it (it
        // jiggles), its name over it.
        private class Pick
        {
            public int index;
            public Transform holder;
            public Jiggle jiggle;
            public TextMeshPro label;
            public Vector3 spot;
            public float born;
            public Vector3 knock, knockVel;
            public float spin, spinVel;
            // A fist near it (0-1): it perks up and wiggles, asking for the punch.
            public float eager;
            // Gone (sinking away, or flying off to be the man): moved by its own coroutine.
            public bool leaving;
        }

        private readonly List<Pick> picks = new();
        private readonly Dictionary<Collider, Pick> pickParts = new();
        private PumpkinBoxer boxer;
        private GameObject model;
        private float labelAbove = LabelAbove;
        private TMP_FontAsset font;
        private float boardScale = 0.1f;
        private GameObject puffEffect;
        private float puffSize = 1f;
        private AudioClip riseSound;
        private AudioClip hitSound;
        private float distance = 0.75f, spread = 0.5f, belowEyes = 0.32f, size = 0.8f;
        private float floor;
        private Transform head;
        private bool listening;

        /// <summary>The heads are up, waiting for a punch.</summary>
        public bool Picking { get; private set; }

        /// <summary>The head punched (0, 1, 2), or the first if none was punched in time; -1 before the end.</summary>
        public int Picked { get; private set; } = -1;

        /// <summary>Where a board over the middle head goes (it rises with them).</summary>
        public Vector3 BoardAt { get; private set; }

        /// <summary>Test: as if head Index (0, 1, 2) were punched now (only while picking).</summary>
        public void TestPunch(int index)
        {
            if (Picking && pending < 0) pending = index;
        }

        /// <summary>A head's collider (0, 1, 2) while they're up: for tests.</summary>
        public Collider PickCollider(int index)
        {
            foreach (var pair in pickParts)
                if (pair.Value.index == index && pair.Key != null) return pair.Key;
            return null;
        }

        /// <summary>
        /// What the heads look like and where they float: the man (his head pumpkin is copied, his hit sound plays), the
        /// words' font and size (0.1 = about 5 cm letters), a puff and a sound as each rises, how far in front of the
        /// player's eyes the middle one floats, how far apart, how far under the eyes, how big (times his head), and the
        /// floor's height.
        /// </summary>
        public void SetUp(PumpkinBoxer man, TMP_FontAsset words, float wordsScale, GameObject puff, float puffScale,
            AudioClip rise, float ahead, float apart, float under, float headSize, float floorY)
        {
            boxer = man;
            model = man != null ? man.HeadPumpkin : null;
            labelAbove = LabelAbove;
            font = words;
            boardScale = wordsScale;
            puffEffect = puff;
            puffSize = puffScale;
            riseSound = rise;
            distance = ahead;
            spread = apart;
            belowEyes = under;
            size = headSize;
            floor = floorY;
        }

        /// <summary>
        /// The same with any model in place of the man's head (gate 3's bowling: three snowballs, user 2026-12-10): it is
        /// copied for each choice (made active; its colliders take the punches) and Hit Sound plays on a punch.
        /// </summary>
        public void SetUp(GameObject headModel, AudioClip punchSound, TMP_FontAsset words, float wordsScale, GameObject puff,
            float puffScale, AudioClip rise, float ahead, float apart, float under, float headSize, float floorY)
        {
            SetUp((PumpkinBoxer)null, words, wordsScale, puff, puffScale, rise, ahead, apart, under, headSize, floorY);
            model = headModel;
            hitSound = punchSound;
        }

        private void OnDestroy()
        {
            Listen(false);
            Clear(true);
        }

        /// <summary>
        /// The heads float up (towards <paramref name="toward"/> from the player, left to right), and the first one
        /// punched within <paramref name="waitSeconds"/> is Picked (none: 0); the others sink away. <paramref name="say"/>
        /// shows a line on the round's board ("PUNCH ONE!", then the pick's name).
        /// </summary>
        public IEnumerator Run(Choice[] choices, Vector3 toward, float waitSeconds, System.Action<string, Color> say)
        {
            Picked = -1;
            var eyes = Head();
            if (model == null || eyes == null || choices == null || choices.Length == 0)
            {
                Picked = 0;
                yield break;
            }
            var ahead = Flat(toward - eyes.position);
            if (ahead.magnitude < 0.3f) ahead = Flat(eyes.forward);
            if (ahead.sqrMagnitude < 0.0001f) ahead = Vector3.forward;
            ahead.Normalize();
            var right = Vector3.Cross(Vector3.up, ahead);
            float high = Mathf.Max(floor + 0.5f, eyes.position.y - belowEyes);
            var middle = new Vector3(eyes.position.x, high, eyes.position.z) + ahead * distance;
            BoardAt = middle + Vector3.up * (labelAbove + 0.2f);
            int punched = -1;
            Picking = true;
            pending = -1;
            Listen(true);
            float mid = (choices.Length - 1) * 0.5f;
            for (int i = 0; i < choices.Length; i++)
            {
                // (The side ones a little nearer: an arc round the player.)
                var at = middle + right * ((i - mid) * spread) - ahead * (Mathf.Abs(i - mid) * 0.12f);
                var pick = MakePick(choices[i], i, at);
                if (pick == null) continue;
                picks.Add(pick);
                Puff(new Vector3(at.x, floor + 0.08f, at.z), puffSize * 0.7f);
                Play(riseSound, at, 0.6f);
                yield return new WaitForSeconds(0.18f);
            }
            if (picks.Count == 0)
            {
                Listen(false);
                Picking = false;
                Picked = 0;
                yield break;
            }
            say?.Invoke("PUNCH ONE!", new Color(1f, 0.82f, 0.25f, 1f));
            for (float waited = 0f; waited < waitSeconds; waited += Time.deltaTime)
            {
                punched = pending;
                if (punched >= 0) break;
                yield return null;
            }
            // (Still listening: the picked head takes a quick second punch as it wobbles, until it flies off.)
            Picking = false;
            Picked = Mathf.Clamp(punched >= 0 ? punched : 0, 0, choices.Length - 1);
            say?.Invoke(choices[Picked].name, choices[Picked].colour);
            foreach (var p in picks)
                if (p.index != Picked) StartCoroutine(Sink(p));
            // (A moment to see it wobble from the punch.)
            yield return new WaitForSeconds(0.45f);
        }

        /// <summary>The picked head flies over to <paramref name="spot"/> (a floor point; it goes 1.1 m over it), spinning
        /// and growing, and bursts there; then every head is gone and punches aren't listened to any more.</summary>
        public IEnumerator FlyPickedTo(Vector3 spot)
        {
            var chosen = picks.Find(p => p.index == Picked);
            if (chosen != null) yield return FlyToMan(chosen, spot);
            Clear(false);
            Listen(false);
        }

        /// <summary>Hidden or shown (the pause menu comes up where they float): never switched off.</summary>
        public void Hide(bool hide)
        {
            foreach (var p in picks)
            {
                if (p.holder != null)
                    foreach (var r in p.holder.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = hide;
                if (p.label != null && p.label.TryGetComponent<Renderer>(out var words)) words.forceRenderingOff = hide;
            }
        }

        private void LateUpdate() => UpdatePicks();

        private int pending = -1;

        private void Listen(bool on)
        {
            if (on == listening) return;
            listening = on;
            if (on) Fist.Landed += OnPickPunched;
            else Fist.Landed -= OnPickPunched;
        }

        // A head: a copy of the man's head pumpkin (it jiggles) in a holder that floats it, wearing its face, with its name
        // over it; it rises from the floor (see Update Picks).
        private Pick MakePick(Choice choice, int index, Vector3 at)
        {
            var holder = new GameObject("Level Pick " + choice.name).transform;
            holder.SetParent(SpawnedStuff(), true);
            holder.position = new Vector3(at.x, floor, at.z);
            holder.localScale = Vector3.one * 0.01f;
            // (Moving colliders: a kinematic body.)
            var body = holder.gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            var copy = Instantiate(model, holder);
            copy.SetActive(true);
            copy.name = "Head";
            copy.transform.localPosition = Vector3.zero;
            copy.transform.localRotation = Quaternion.identity;
            copy.transform.localScale = Vector3.one;
            // Its middle on the holder (the copy's pivot is at its base).
            var look = FindChild(copy.transform, "Model");
            var r = look != null ? look.GetComponent<Renderer>() : copy.GetComponentInChildren<Renderer>();
            if (r != null) copy.transform.localPosition = -holder.InverseTransformPoint(r.bounds.center);
            // (Christmas's snowman wears a tall hat: the names go over it.)
            foreach (var worn in copy.GetComponentsInChildren<MeshRenderer>())
                if (worn.enabled) labelAbove = Mathf.Max(labelAbove, (holder.InverseTransformPoint(worn.bounds.max).y + LabelOverHat) * 0.8f);
            var faces = FindChild(copy.transform, "Faces");
            if (faces != null)
                foreach (Transform face in faces)
                    face.gameObject.SetActive(face.name == "Face_" + choice.face);
            var pick = new Pick
            {
                index = index,
                holder = holder,
                jiggle = copy.GetComponent<Jiggle>(),
                spot = at,
                born = Time.time,
            };
            foreach (var c in copy.GetComponentsInChildren<Collider>(true)) pickParts[c] = pick;
            pick.label = MakeText("Level Pick Label " + choice.name);
            pick.label.text = choice.name + (string.IsNullOrEmpty(choice.line) ? "" : "\n<size=60%>" + choice.line + "</size>");
            pick.label.color = choice.colour;
            pick.label.transform.localScale = Vector3.zero;
            return pick;
        }

        // The heads float: rising from the floor (overshooting a little), bobbing, turned to the player with a little
        // sway, knocked back and spun by a punch (on springs); their names over them.
        private void UpdatePicks()
        {
            if (picks.Count == 0) return;
            float dt = Time.deltaTime;
            float t = Time.time;
            var eyes = Head();
            float mid = (picks.Count - 1) * 0.5f;
            foreach (var p in picks)
            {
                if (p.holder == null || p.leaving) continue;
                // A player who was bent over (opening the chest) stands up: the heads rise to their eyes (never down).
                if (eyes != null)
                {
                    float want = Mathf.Max(floor + 0.5f, eyes.position.y - belowEyes);
                    if (want > p.spot.y) p.spot.y = Mathf.MoveTowards(p.spot.y, want, dt * 0.6f);
                    if (Mathf.Abs(p.index - mid) < 0.6f) BoardAt = new Vector3(BoardAt.x, p.spot.y + labelAbove + 0.2f, BoardAt.z);
                }
                float k = Mathf.Clamp01((t - p.born) / RiseSeconds);
                float grown = EaseOutBack(k);
                var at = Vector3.LerpUnclamped(new Vector3(p.spot.x, floor, p.spot.z), p.spot, grown);
                at.y += Mathf.Sin(t * 2.2f + p.index * 1.7f) * 0.035f * k;
                if (dt > 0f)
                {
                    Spring(ref p.knock, ref p.knockVel, 2.6f, 0.32f, dt);
                    float w = 2f * Mathf.PI * 2.2f;
                    p.spinVel += (-p.spin * w * w - p.spinVel * (2f * 0.3f * w)) * dt;
                    p.spin += p.spinVel * dt;
                }
                p.knock = Vector3.ClampMagnitude(p.knock, 0.35f);
                p.holder.position = at + p.knock;
                // A fist coming near: it perks up (a little bigger) and wiggles, asking for the punch.
                float near = float.MaxValue;
                var fists = Fist.All;
                for (int f = 0; f < fists.Count; f++)
                    if (fists[f] != null && fists[f].isActiveAndEnabled)
                        near = Mathf.Min(near, Vector3.Distance(fists[f].Knuckles, p.holder.position));
                p.eager = Mathf.MoveTowards(p.eager, k >= 1f && near < EagerReach ? 1f : 0f, dt * 4f);
                var toEyes = eyes != null ? Flat(eyes.position - p.holder.position) : Vector3.zero;
                var facing = toEyes.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(toEyes.normalized, Vector3.up) : p.holder.rotation;
                float wiggle = Mathf.Sin(t * 18f + p.index * 2f) * 7f * p.eager;
                p.holder.rotation = facing * Quaternion.Euler(0f, Mathf.Sin(t * 1.3f + p.index * 2f) * 8f + p.spin, Mathf.Sin(t * 1.7f + p.index) * 4f + wiggle);
                p.holder.localScale = Vector3.one * (size * Mathf.Max(0.01f, grown) * (1f + 0.12f * p.eager));
                if (p.label == null) continue;
                var lt = p.label.transform;
                lt.position = at + Vector3.up * (labelAbove * size / 0.8f);
                lt.localScale = Vector3.one * (boardScale * Mathf.Clamp01(grown));
                Face(lt);
            }
        }

        // A punch on a head: it's knocked back and spun (as hard as the punch), jiggles, thocks; the first one punched is
        // the pick.
        private void OnPickPunched(Fist.PunchLanded hit)
        {
            if (hit.Hit == null || !pickParts.TryGetValue(hit.Hit, out var p) || p.holder == null || p.leaving) return;
            float s = Mathf.InverseLerp(1f, 9f, hit.Speed);
            var eyes = Head();
            var hand = PumpkinBoxer.WorldVelocity(hit.By);
            var dir = hand.sqrMagnitude > 0.25f ? hand.normalized :
                eyes != null ? (p.holder.position - eyes.position).normalized : -p.holder.forward;
            p.knockVel += dir * Mathf.Lerp(1.2f, 3.5f, s);
            // (It turns the way the side it was hit on goes: a punch on its left cheek turns it one way, the right the other.)
            var at = hit.Hit.ClosestPoint(hit.By != null ? hit.By.Knuckles : hit.Hit.bounds.center);
            float spinWay = Vector3.Dot(Vector3.Cross(Vector3.up, dir), p.holder.position - at) >= 0f ? 1f : -1f;
            p.spinVel += spinWay * Mathf.Lerp(250f, 800f, s);
            if (p.jiggle != null) p.jiggle.Hit(Mathf.Lerp(1f, 1.8f, s), hit.By != null ? hit.By.gameObject : null);
            if (boxer != null) boxer.PlayHitSound(p.holder.position, Mathf.Lerp(0.5f, 1f, s));
            else if (hitSound != null) AudioSource.PlayClipAtPoint(hitSound, p.holder.position, Mathf.Lerp(0.5f, 1f, s));
            if (Picking && pending < 0) pending = p.index;
        }

        // Not picked: it sinks back into the floor, shrinking, and goes with a puff.
        private IEnumerator Sink(Pick p)
        {
            p.leaving = true;
            if (p.label != null) Destroy(p.label.gameObject);
            p.label = null;
            if (p.holder == null) yield break;
            var from = p.holder.position;
            var scaleFrom = p.holder.localScale;
            const float sink = 0.4f;
            for (float t = 0f; t < sink && p.holder != null; t += Time.deltaTime)
            {
                float k = t / sink;
                p.holder.position = Vector3.Lerp(from, new Vector3(from.x, floor, from.z), k * k);
                p.holder.localScale = scaleFrom * (1f - 0.9f * k);
                yield return null;
            }
            if (p.holder == null) yield break;
            Puff(new Vector3(from.x, floor + 0.08f, from.z), puffSize * 0.5f);
            Destroy(p.holder.gameObject);
        }

        // Picked: its head flies over to where the man comes, spinning and growing, and bursts there.
        private IEnumerator FlyToMan(Pick p, Vector3 spot)
        {
            p.leaving = true;
            if (p.label != null) Destroy(p.label.gameObject);
            p.label = null;
            if (p.holder == null) yield break;
            var from = p.holder.position;
            var to = spot + Vector3.up * 1.1f;
            var scaleFrom = p.holder.localScale;
            var turn = p.holder.rotation;
            const float fly = 0.5f;
            for (float t = 0f; t < fly && p.holder != null; t += Time.deltaTime)
            {
                float k = t / fly;
                float eased = k * k * (3f - 2f * k);
                p.holder.position = Vector3.Lerp(from, to, eased) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.35f);
                p.holder.rotation = Quaternion.AngleAxis(540f * eased, Vector3.up) * turn;
                p.holder.localScale = scaleFrom * (1f + 0.3f * eased);
                yield return null;
            }
            if (p.holder == null) yield break;
            Puff(p.holder.position, puffSize * 1.5f);
            Destroy(p.holder.gameObject);
        }

        // Every head gone (sinking ones too when 'all': this is going away).
        private void Clear(bool all)
        {
            foreach (var p in picks)
            {
                if (p.label != null) Destroy(p.label.gameObject);
                if (p.holder != null && (all || !p.leaving)) Destroy(p.holder.gameObject);
            }
            picks.Clear();
            pickParts.Clear();
        }

        // ---------- Helpers ----------

        // Words in the air: the round's font, outlined.
        private TextMeshPro MakeText(string label)
        {
            var go = new GameObject(label);
            go.transform.SetParent(SpawnedStuff(), true);
            var text = go.AddComponent<TextMeshPro>();
            if (font != null) text.font = font;
            Game.Adventure.KnightSkin.Letters(text);
            text.fontSize = 6f;
            text.alignment = TextAlignmentOptions.Center;
            text.outlineWidth = 0.2f;
            text.outlineColor = new Color32(30, 10, 40, 255);
            text.rectTransform.sizeDelta = new Vector2(10f, 4f);
            text.text = "";
            go.transform.localScale = Vector3.one * boardScale;
            return text;
        }

        // Turned to face the player's eyes (text reads the right way round).
        private void Face(Transform t)
        {
            var eyes = Head();
            if (eyes != null && (t.position - eyes.position).sqrMagnitude > 0.0001f)
                t.rotation = Quaternion.LookRotation(t.position - eyes.position, Vector3.up);
        }

        private static void Spring(ref Vector3 x, ref Vector3 v, float wobbles, float damping, float dt)
        {
            float w = 2f * Mathf.PI * wobbles;
            v += (-x * (w * w) - v * (2f * damping * w)) * dt;
            x += v * dt;
        }

        private static float EaseOutBack(float k)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            k = Mathf.Clamp01(k) - 1f;
            return 1f + c3 * k * k * k + c1 * k * k;
        }

        private void Puff(Vector3 at, float puff)
        {
            if (puffEffect != null && puff > 0f) EffectPool.Play(puffEffect, at, puff);
        }

        private static void Play(AudioClip clip, Vector3 at, float volume)
        {
            if (clip != null && volume > 0f) AudioSource.PlayClipAtPoint(clip, at, volume);
        }

        private Transform Head()
        {
            if (head == null && Camera.main != null) head = Camera.main.transform;
            return head;
        }

        private static Vector3 Flat(Vector3 v) => new(v.x, 0f, v.z);

        private static Transform FindChild(Transform root, string childName)
        {
            if (root.name == childName) return root;
            foreach (Transform child in root)
            {
                var found = FindChild(child, childName);
                if (found != null) return found;
            }
            return null;
        }

        // Things made go under the global CurrentlySpawnedStuffs, so the stages' clean-ups remove them.
        private static Transform SpawnedStuff()
        {
            var stuff = HutongGames.PlayMaker.FsmVariables.GlobalVariables.FindFsmGameObject("CurrentlySpawnedStuffs");
            return stuff != null && stuff.Value != null ? stuff.Value.transform : null;
        }
    }
}
