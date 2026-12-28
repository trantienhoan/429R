using System;
using System.Collections;
using System.Collections.Generic;
using Game.Combat;
using HutongGames.PlayMaker;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Game.Adventure
{
    /// <summary>
    /// A real hide and seek (plan/game/429-Hunt-Plan-Final.md, Step 2, 2026-12-28), first in the Bedroom as Midnight Reading:
    /// furniture laid out for hiding (Hunt And War's layouts), and he has to be found two or three times. Found (hit or picked
    /// up), he laughs, is gone in a puff and hides somewhere else with another face; the last time he breaks as always. He
    /// hides and runs as he always did (Run Away Pumpkin), only stays put till the player is near.
    /// - Nobody finds him for a while: he laughs, then peeks out, then moves nearer. No clock and no way to lose.
    /// - An escape pays nothing and never ends the room: only the last break does, once.
    /// - No place left that hides him (all smashed): he stops running off.
    /// </summary>
    public class HideAndSeek : Encounter
    {
        // While he may still get away he has this much health more: whatever hurts him is a find, and nothing breaks him.
        private const float Spare = 500f;

        private HuntSettings.Hunt hunt;
        private HuntSettings.Layout layout;
        private Game.PlayGround.RunAwayPumpkin runner;
        private Rigidbody body;
        private XRGrabInteractable grab;
        private FsmFloat health;
        private float own, foundAt, quietFrom, healthWas;
        private int step, hideNow = -1;
        private bool found, escaping;
        private Coroutine peeking;
        private Themes.RandomFace drawn;
        private MeshFilter head;
        private Mesh ownHead;
        private readonly List<GameObject> surprises = new();
        private static readonly Collider[] around = new Collider[16];
        private static readonly RaycastHit[] rays = new RaycastHit[16];

        /// <summary>Times he got away, and which hint was the last one (0 none, 1 laugh, 2 peek, 3 moved nearer).</summary>
        public int Escapes { get; private set; }
        public int Hint => step;
        public int HideNow => hideNow;
        public bool Escaping => escaping;
        public int Moved { get; private set; }
        public IReadOnlyList<GameObject> Surprises => surprises;
        public HuntSettings.Layout Layout => layout;

        protected override string[] OutWords => null;

        protected override IEnumerator Play()
        {
            var set = HuntSettings.I;
            hunt = set != null ? set.hunt : null;
            layout = set != null ? set.LayoutOf(Variant.id) : null;
            if (hunt == null || layout == null || layout.hides.Length == 0)
            {
                GiveUp("no layout for " + Variant.id);
                yield break;
            }
            Goal = GreenChallenge.Now > 0 ? hunt.findsAfterWin : hunt.finds;
            Physics.SyncTransforms();
            hideNow = Pick(-1, 0f);
            var him = MakePumpkin(hideNow >= 0 ? Clear(layout.hides[hideNow], 0.28f, 0.6f) : Clear(new Vector3(0f, 0f, 1.2f), 0.3f), false);
            if (him == null)
            {
                GiveUp("no pumpkin");
                yield break;
            }
            him.TryGetComponent(out runner);
            him.TryGetComponent(out body);
            him.TryGetComponent(out grab);
            foreach (var fsm in him.GetComponents<PlayMakerFSM>())
                if (fsm.FsmName == "Health") health = fsm.FsmVariables.FindFsmFloat("health");
            if (health == null || body == null)
            {
                Debug.LogError($"[Hide And Seek] {him.name} has no health: he hides once, as before.");
                yield break;
            }
            own = health.Value;
            if (runner != null) runner.FleeOnlyWithin = hunt.fleeWithin;
            Faces(him);
            if (grab != null) grab.selectEntered.AddListener(OnGrabbed);
            Surprise();
            quietFrom = Time.time;
            Debug.Log($"[Hide And Seek] {Variant.id}: {Goal} times to find, he starts at place {hideNow + 1} of {layout.hides.Length}, {own:0.#} health.");
            while (Escapes < Goal - 1 && him != null)
            {
                // (Set again and again: his own state may still be growing him in.)
                if (health.Value > own + 0.01f && health.Value < own + Spare - 0.01f && Time.time > foundAt + 0.2f) found = true;
                else if (health.Value <= own + 0.01f && health.Value > 0f) health.Value = own + Spare;
                if (found)
                {
                    found = false;
                    yield return GetAway(him);
                    if (stopped) break;
                    continue;
                }
                Hints(him);
                yield return null;
            }
            if (him != null) health.Value = own;
            if (runner != null) runner.HurtFrom(own);
            quietFrom = Time.time;
            step = 0;
            healthWas = own;
            StartCoroutine(KeepHinting(him));
            Say("LAST TIME!", stopped ? "Nowhere left to hide. Break him." : "Find him and break him.");
        }

        private bool stopped;

        private void OnGrabbed(UnityEngine.XR.Interaction.Toolkit.SelectEnterEventArgs args)
        {
            if (!escaping && Escapes < Goal - 1 && !stopped && !Won && !Over) found = true;
        }

        // Found: a laugh in the player's face, a puff, and he's somewhere else, with another face.
        private IEnumerator GetAway(GameObject him)
        {
            escaping = true;
            // (A peek half done would give his new place away.)
            if (peeking != null) StopCoroutine(peeking);
            peeking = null;
            Done++;
            foundAt = Time.time;
            health.Value = own + Spare;
            if (runner != null) runner.ShowFace(hunt.laughSeconds + 0.5f);
            Sound(Laugh(), him.transform.position, 1f, 1.1f);
            for (float s = 0f; s < hunt.laughSeconds && him != null; s += Time.deltaTime)
            {
                if (body != null && !body.isKinematic && (grab == null || !grab.isSelected)) body.linearVelocity = new Vector3(0f, Mathf.Min(0f, body.linearVelocity.y), 0f);
                health.Value = own + Spare;
                yield return null;
            }
            if (him == null) yield break;
            LooseProp.LetGo(grab);
            int to = Pick(hideNow, 0f);
            if (to < 0)
            {
                // Everything he could hide behind is gone.
                stopped = true;
                escaping = false;
                Debug.Log("[Hide And Seek] No place left that hides him: he stops getting away.");
                yield break;
            }
            Escapes++;
            yield return GoTo(him, to);
            NextFace();
            Say("HE GOT AWAY!", Goal - Done > 1 ? $"Find him again. {Goal - Done} more!" : "Find him once more.");
            quietFrom = Time.time;
            foundAt = Time.time;
            health.Value = own + Spare;
            step = 0;
            found = false;
            escaping = false;
        }

        private IEnumerator GoTo(GameObject him, int to)
        {
            Puff(body.position + Vector3.up * 0.1f, 1f);
            // (Out of the hand and out of sight before he is moved: no throw goes with him.)
            yield return new WaitForFixedUpdate();
            if (him == null) yield break;
            hideNow = to;
            var at = Clear(layout.hides[to], 0.28f, 0.6f) + Vector3.up * 0.06f;
            body.linearVelocity = body.angularVelocity = Vector3.zero;
            body.position = at;
            him.transform.position = at;
            Physics.SyncTransforms();
            // (A very small puff there: he isn't given away.)
            Puff(at + Vector3.up * 0.1f, 0.25f);
            if (runner != null) runner.PutBack(hunt.calmSeconds);
        }

        // ------------------------------------------------------------------------------------------------ hints

        private IEnumerator KeepHinting(GameObject him)
        {
            while (him != null && !Over)
            {
                // (Hit just now: he isn't lost. From here on it counts again.)
                if (health.Value < healthWas - 0.01f) { quietFrom = Time.time; step = 0; }
                healthWas = health.Value;
                if (health.Value <= 0f) yield break;
                Hints(him);
                yield return null;
            }
        }

        // 8 s: he laughs. 16 s: he peeks, longer. 25 s: he moves to a place nearer the player. And again from there.
        private void Hints(GameObject him)
        {
            if (grab != null && grab.isSelected || Game.Enemies.BoxBomb.IsPlayerDown) { quietFrom = Time.time; return; }
            float quiet = Time.time - quietFrom;
            if (step == 0 && quiet > hunt.laughAt) { step = 1; Sound(Laugh(), him.transform.position, 1f, 1f, 3f); }
            else if (step == 1 && quiet > hunt.peekAt) { step = 2; peeking = StartCoroutine(PeekOut(him)); }
            else if (step == 2 && quiet > hunt.nearerAt)
            {
                step = 0;
                quietFrom = Time.time;
                int to = Pick(hideNow, 1f);
                if (to < 0) return;
                Moved++;
                StartCoroutine(GoTo(him, to));
                Sound(Laugh(), layout.hides[to], 1f, 1.05f, 3f);
            }
        }

        // Twice up over whatever he's behind.
        private IEnumerator PeekOut(GameObject him)
        {
            for (int i = 0; i < 2 && him != null; i++)
            {
                if (runner != null) runner.ShowFace(1.2f);
                if (body != null && !body.isKinematic) body.linearVelocity = new Vector3(0f, hunt.peekJump, 0f);
                Sound(Laugh(), him.transform.position, 0.9f, 1.1f, 3f);
                yield return new WaitForSeconds(1.5f);
            }
        }

        // ------------------------------------------------------------------------------------------------ where

        // A place that hides him from where the player stands: not the last one. Nearer: of those the nearest, else by the dice.
        private int Pick(int but, float nearer)
        {
            var eyes = Eyes;
            int best = -1;
            float most = float.MinValue;
            for (int i = 0; i < layout.hides.Length; i++)
            {
                if (i == but && layout.hides.Length > 1) continue;
                var at = layout.hides[i];
                float far = Vector3.ProjectOnPlane(at - eyes, Vector3.up).magnitude;
                if (far < hunt.leastFar || Blocked(at) || !HiddenFrom(eyes, at)) continue;
                float worth = nearer > 0f ? -far : Dice(0f, 1f) + 0.12f * far;
                if (worth <= most) continue;
                most = worth;
                best = i;
            }
            return best;
        }

        private bool Blocked(Vector3 at)
        {
            int n = Physics.OverlapSphereNonAlloc(at + Vector3.up * 0.4f, 0.2f, around, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (Pumpkin == null || !around[i].transform.IsChildOf(Pumpkin.transform)) return true;
            return false;
        }

        // Something of the room stands before most of him.
        private bool HiddenFrom(Vector3 eyes, Vector3 at)
        {
            var side = Vector3.Cross(Vector3.up, Vector3.ProjectOnPlane(at - eyes, Vector3.up).normalized) * 0.14f;
            int covered = 0;
            for (int i = 0; i < 6; i++)
            {
                var point = at + Vector3.up * (i < 3 ? 0.18f : 0.42f) + side * (i % 3 - 1);
                int n = Physics.RaycastNonAlloc(eyes, (point - eyes).normalized, rays, Vector3.Distance(eyes, point) - 0.02f, Physics.AllLayers, QueryTriggerInteraction.Ignore);
                for (int k = 0; k < n; k++)
                {
                    var c = rays[k].collider;
                    if (Weapons.Blast.IsPlayer(c) || Fist.IsFistBall(c) || (Pumpkin != null && c.transform.IsChildOf(Pumpkin.transform))) continue;
                    if (c.attachedRigidbody != null && c.bounds.size.magnitude < 0.6f) continue;
                    covered++;
                    break;
                }
            }
            return covered >= 4;
        }

        // ------------------------------------------------------------------------------------------------ his faces

        // At Christmas a drawn face of his own (Random Face); a carved pumpkin's face is its body, so he wears another head.
        private void Faces(GameObject him)
        {
            drawn = him.GetComponentInChildren<Themes.RandomFace>();
            if (drawn != null) return;
            head = BodyOf(him);
            if (head != null) ownHead = head.sharedMesh;
        }

        private static MeshFilter BodyOf(GameObject of)
        {
            foreach (var f in of.GetComponentsInChildren<MeshFilter>(true))
                if (f.sharedMesh != null && f.name.StartsWith("pumpkin", StringComparison.OrdinalIgnoreCase)) return f;
            return null;
        }

        private void NextFace()
        {
            if (drawn != null)
            {
                // (Shown again it picks another one, or the player's own drawing.)
                var before = drawn.Picked;
                for (int i = 0; i < 4; i++)
                {
                    drawn.gameObject.SetActive(false);
                    drawn.gameObject.SetActive(true);
                    if (drawn.WearsDrawing || drawn.Picked != before) break;
                }
                return;
            }
            // (Only a head that is one of them: another one may be of another size.)
            int now = head != null ? Array.IndexOf(hunt.carved, head.sharedMesh) : -1;
            if (now < 0 || hunt.carved.Length < 2) return;
            var next = hunt.carved[(now + 1) % hunt.carved.Length];
            if (next == null) return;
            head.sharedMesh = next;
            // (The green light in his eyes is cut for his own head: Story Pumpkin Glow.)
            var glow = head.transform.Find("Story_Face_Glow");
            if (glow != null) glow.gameObject.SetActive(next == ownHead);
        }

        // ------------------------------------------------------------------------------------------------ in the wrong places

        // A sweet, a little skull, a dizzy spider where he isn't: only things to find and throw, nothing they give.
        private void Surprise()
        {
            var free = new List<int>();
            for (int i = 0; i < layout.hides.Length; i++) if (i != hideNow) free.Add(i);
            for (int i = 0; i < hunt.surprises.Length && free.Count > 0; i++)
            {
                if (hunt.surprises[i] == null) continue;
                int at = free[Dice(free.Count)];
                free.Remove(at);
                bool spider = i == hunt.surprises.Length - 1;
                var spot = layout.hides[at] + new Vector3(Dice(-0.12f, 0.12f), spider ? 0.2f : 0.14f, Dice(-0.12f, 0.12f));
                var made = LooseProp.Make("Surprise " + hunt.surprises[i].name, hunt.surprises[i], Things, spot, hunt.surpriseSize, false, 8f);
                // (On its back.)
                if (spider) made.transform.rotation = Quaternion.Euler(180f, Dice(0f, 360f), 0f);
                surprises.Add(made.gameObject);
            }
        }

        // ------------------------------------------------------------------------------------------------ the end

        // (No clock: he comes nearer by himself till he's found.)
        protected override void Update() { }

        protected override void OnDestroy()
        {
            if (grab != null) grab.selectEntered.RemoveListener(OnGrabbed);
            // (Picked up once they no longer hang under this: gone with the room, one in a hand soon after it's let go.)
            foreach (var s in surprises)
            {
                if (s == null) continue;
                if (s.TryGetComponent(out XRGrabInteractable its) && its.isSelected) s.AddComponent<GoneAfterUse>();
                else Destroy(s);
            }
            surprises.Clear();
            base.OnDestroy();
        }
    }
}
