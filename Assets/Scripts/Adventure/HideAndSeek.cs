using System;
using System.Collections;
using System.Collections.Generic;
using Game.Combat;
using Game.PlayGround;
using HutongGames.PlayMaker;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Game.Adventure
{
    /// <summary>
    /// A real hide and seek (plan/game/429-Hunt-Plan-Final.md, Step 2, 2026-12-28; a clever one since 2026-12-29, the action plan's
    /// section 3): furniture laid out for hiding (Hunt And War's layouts), and he has to be found two or three times.
    /// - He keeps still behind his cover and watches. The player near, or something smashed beside him, and he isn't being looked at
    ///   for a moment: he slips off to another place, once or twice till he's found (Wits, by Defence level). What he knocks as he
    ///   goes stirs. That is never a find, and a run once begun is finished, seen or not.
    /// - Found (hit or picked up by the player), he laughs, puts on another face and runs for it across the floor; hit again on the
    ///   way, he's found again. The last time he is only himself: he tires, and breaks as always. Only that ends the room and pays.
    /// - Nobody finds him for a while: something stirs beside him, or he peeks; later he laughs and peeks longer, and stays put; in
    ///   the end he comes out where he can be seen. No clock and no way to lose.
    /// - No place left that hides him (all smashed), or no way to one: out of breath where he stands, easy to catch.
    /// Run Away Pumpkin does the running (Led): only this says when and where.
    /// </summary>
    public class HideAndSeek : Encounter
    {
        // While he may still get away he has this much health more: whatever hurts him is a find, and nothing breaks him.
        private const float Spare = 500f;
        private const float Tick = 0.2f;
        // As wide as the floor he needs, and how far he may be from his place and still be in it.
        private const float Wide = 0.17f, Home = 0.75f;

        private HuntSettings.Hunt hunt;
        private HuntSettings.Wits wits;
        private HuntSettings.Layout layout;
        private RunAwayPumpkin runner;
        private EnemyHitDamage damage;
        private Rigidbody body, lastStruck;
        private XRGrabInteractable grab;
        private FsmFloat health;
        private HuntWays ways;
        private readonly List<Vector3> points = new(), bestWay = new();
        private Vector3 home, ranFrom;
        private float own, safeUntil, quietFrom, healthWas, nextTick, unseen, alarmedAt = -10f, movedAt, dashAt = -1f, nextShow;
        private int step, sneaks, failed;
        private float slippery = -1f;
        private UnityEngine.XR.Interaction.Toolkit.InteractionLayerMask handsOf;
        private bool grabbed, escaping, stopped, lastOne, moving, busy, cameOut;
        private Coroutine peeking;
        private Themes.RandomFace drawn;
        private MeshFilter head;
        private Mesh ownHead;
        private readonly List<GameObject> surprises = new();
        private static readonly Collider[] around = new Collider[32];
        private static readonly RaycastHit[] rays = new RaycastHit[16];

        /// <summary>Times he got away, and which hint was the last one (0 none, 1 something stirs, 2 laugh and long peek, 3 came out).</summary>
        public int Escapes { get; private set; }
        public int Hint => step;
        /// <summary>His place now (one of the layout's), or -1: another one, or on the open floor.</summary>
        public int HideNow { get; private set; } = -1;
        public bool Escaping => escaping;
        /// <summary>Times he slipped off by himself, all in all, and how that and every run ended.</summary>
        public int Sneaked { get; private set; }
        public int Ran { get; private set; }
        public int Failed { get; private set; }
        public bool Running => runner != null && runner.LedRunning;
        public bool Seen { get; private set; }
        /// <summary>Out of breath for good: nothing left to hide behind.</summary>
        public bool Stopped => stopped;
        public HuntWays Ways => ways;
        public IReadOnlyList<GameObject> Surprises => surprises;
        public IReadOnlyList<Vector3> WayNow => bestWay;
        public HuntSettings.Layout Layout => layout;
        public HuntSettings.Wits Wits => wits;

        private bool Last => stopped || Escapes >= Goal - 1;

        protected override IEnumerator Play()
        {
            var set = HuntSettings.I;
            hunt = set != null ? set.hunt : null;
            layout = set != null ? set.LayoutOf(Variant.id) : null;
            if (hunt == null || layout == null || layout.hides.Length == 0 || hunt.wits.Length == 0)
            {
                GiveUp("no layout for " + Variant.id);
                yield break;
            }
            wits = hunt.wits[Mathf.Clamp(GreenChallenge.Now, 0, hunt.wits.Length - 1)];
            Goal = GreenChallenge.Now > 0 ? hunt.findsAfterWin : hunt.finds;
            Physics.SyncTransforms();
            HideNow = First();
            var him = MakePumpkin(HideNow >= 0 ? Clear(layout.hides[HideNow], 0.28f, 0.6f) : Clear(new Vector3(0f, 0f, 1.2f), 0.3f), false);
            if (him == null)
            {
                GiveUp("no pumpkin");
                yield break;
            }
            him.TryGetComponent(out runner);
            him.TryGetComponent(out body);
            him.TryGetComponent(out grab);
            him.TryGetComponent(out damage);
            foreach (var fsm in him.GetComponents<PlayMakerFSM>())
                if (fsm.FsmName == "Health") health = fsm.FsmVariables.FindFsmFloat("health");
            if (health == null || body == null || runner == null)
            {
                Debug.LogError($"[Hide And Seek] {him.name} has no health or can't run: he hides once, as before.");
                yield break;
            }
            own = healthWas = health.Value;
            home = him.transform.position;
            runner.Led = true;
            ways = new HuntWays(Half - 0.1f);
            Faces(him);
            if (grab != null) grab.selectEntered.AddListener(OnGrabbed);
            EnemyHitDamage.Died += Heard;
            Surprise();
            quietFrom = movedAt = Time.time;
            Debug.Log($"[Hide And Seek] {Variant.id}: {Goal} times to find, he starts at place {HideNow + 1} of {layout.hides.Length}, {own:0.#} health.");
            while (him != null && !Over)
            {
                if (Struck())
                {
                    yield return GetAway(him);
                    continue;
                }
                if (health.Value <= 0f) yield break;
                if (slippery > 0f && Time.time >= slippery) HandsAgain();
                if (Time.time >= nextTick)
                {
                    nextTick = Time.time + Tick;
                    Think(him);
                }
                yield return null;
            }
        }

        // ------------------------------------------------------------------------------------------------ found

        // Found: the player hit him or picked him up, once each time. (The last time: hurt, and nothing else.)
        private bool Struck()
        {
            bool byHand = grabbed;
            grabbed = false;
            if (Last)
            {
                // (Set again and again before: his own state may still be growing him in.)
                if (!lastOne)
                {
                    lastOne = true;
                    health.Value = healthWas = own;
                    runner.HurtFrom(own);
                }
                if (health.Value < healthWas - 0.01f)
                {
                    Quiet();
                    if (health.Value > 0f && !stopped) dashAt = Time.time + hunt.safeSeconds;
                }
                healthWas = health.Value;
                return false;
            }
            bool hurt = health.Value > own + 0.01f && health.Value < own + Spare - 0.01f;
            if (hurt || (health.Value <= own + 0.01f && health.Value > 0f)) health.Value = own + Spare;
            if (hurt)
            {
                bool counts = Time.time >= safeUntil && (damage == null || damage.LastHitByPlayer) && !SameThrow();
                if (counts) lastStruck = runner.StruckBy;
                hurt = counts;
            }
            return (hurt || byHand) && Time.time >= safeUntil;
        }

        private void HandsAgain()
        {
            if (slippery > 0f && grab != null) grab.interactionLayers = handsOf;
            slippery = -1f;
        }

        // The thing thrown at him that found him before, still bouncing about: it has to be picked up again first.
        private bool SameThrow() =>
            lastStruck != null && runner.StruckBy == lastStruck && Time.time < safeUntil + 1.5f &&
            lastStruck.TryGetComponent(out XRGrabInteractable thrown) && !thrown.isSelected;

        private void OnGrabbed(UnityEngine.XR.Interaction.Toolkit.SelectEnterEventArgs args)
        {
            if (Won || Over || Last) return;
            // (Slipped out of the hand just now: that press was for the find before.)
            if (escaping || Time.time < safeUntil) StartCoroutine(SlipOut());
            else grabbed = true;
        }

        private IEnumerator SlipOut()
        {
            yield return null;
            LooseProp.LetGo(grab);
        }

        // He laughs in the player's face, and runs for it with another one.
        private IEnumerator GetAway(GameObject him)
        {
            escaping = true;
            // (A peek half done would send him the wrong way.)
            if (peeking != null) StopCoroutine(peeking);
            peeking = null;
            Done++;
            safeUntil = Time.time + hunt.safeSeconds;
            Quiet();
            moving = false;
            runner.StopRun(RunAwayPumpkin.Way.None);
            runner.Rest();
            runner.ShowFace(hunt.safeSeconds);
            Sound(Laugh(), him.transform.position, 1f, 1.1f);
            var looking = StartCoroutine(ways.Look(him.transform, Wide));
            while (Time.time < safeUntil && him != null)
            {
                health.Value = own + Spare;
                yield return null;
            }
            yield return looking;
            if (him == null) yield break;
            health.Value = own + Spare;
            if (grab != null && grab.isSelected)
            {
                LooseProp.LetGo(grab);
                // (Out of the hand first: no throw goes with him, and a grip still pressed doesn't take him back.)
                if (slippery < 0f) handsOf = grab.interactionLayers;
                grab.interactionLayers = 0;
                slippery = Time.time + hunt.safeSeconds;
                yield return new WaitForFixedUpdate();
                if (him == null) yield break;
                body.linearVelocity = body.angularVelocity = Vector3.zero;
            }
            // (Knocked up in the air: down first, then he looks where to.)
            for (float till = Time.time + 0.8f; Time.time < till && !runner.Landed;)
            {
                health.Value = own + Spare;
                yield return null;
                if (him == null) yield break;
            }
            Escapes++;
            bool off = Go(false, false);
            // (The hit knocked him into a gap behind something that he can't get out of by himself: out of it, and away.)
            if (!off && Wedged && PutOut(him, false))
            {
                yield return new WaitForFixedUpdate();
                if (him == null) yield break;
                off = Go(false, false);
            }
            if (off) NextFace();
            else
            {
                Escapes--;
                GiveIn("no place left that hides him");
            }
            escaping = false;
        }

        // How much of the floor he could get to, the last time he looked. Next to nothing: he's wedged in (a corner the player
        // stands in the way out of is bigger: there he's caught, fair and square). Helped out once, not over and over.
        private bool Wedged => InReach() < 12 && Time.time > outAt + 5f;
        private float outAt = -99f;

        private int InReach()
        {
            int n = 0;
            for (int i = 0; i < ways.Squares; i++) if (ways.FarTo(i) < 50f) n++;
            return n;
        }

        // Nothing to hide behind, or no way there: out of breath where he stands. Still his health to break: no gift.
        private void GiveIn(string why)
        {
            if (!stopped) Debug.Log($"[Hide And Seek] {why}: he stops getting away. He is at {body.position}, the player at {Eyes}, {InReach()} of {ways.Squares} squares in reach.");
            stopped = true;
            moving = false;
            dashAt = -1f;
            runner.Tire();
        }

        private void Quiet()
        {
            quietFrom = Time.time;
            step = 0;
            sneaks = 0;
            failed = 0;
            cameOut = false;
        }

        // ------------------------------------------------------------------------------------------------ his wits

        private void Heard(EnemyHitDamage broken)
        {
            if (broken == null || body == null || !broken.IsFurniture || !broken.LastHitByPlayer || broken == damage) return;
            if (Flat(broken.BodyCenter - body.position) <= wits.hear) alarmedAt = Time.time;
        }

        private void Think(GameObject him)
        {
            if (busy) return;
            // In a hand, or the player down: nobody looks for him.
            if ((grab != null && grab.isSelected) || Game.Enemies.BoxBomb.IsPlayerDown)
            {
                quietFrom += Tick;
                unseen = 0f;
                moving = false;
                return;
            }
            var eyes = Eyes;
            var at = body.position;
            float far = Flat(at - eyes);
            Seen = Covered(eyes, Foot(at)) < 4 && Vector3.Angle(Ahead, Vector3.ProjectOnPlane(at - eyes, Vector3.up)) <= hunt.viewAngle * 0.5f;
            unseen = Seen ? 0f : unseen + Tick;
            if (far <= wits.notice) alarmedAt = Time.time;
            if (runner.LedRunning) return;
            if (moving) Arrived(him);
            if (runner.Current != RunAwayPumpkin.Mood.Watching) return;
            if (stopped)
            {
                Hints(him);
                return;
            }

            // Hurt, or knocked or thrown away from his place: he runs for it again (his last breath, the last time).
            bool away = Flat(at - home) > Home && Mathf.Abs(body.linearVelocity.y) < 0.2f && Time.time > movedAt + 1f;
            if ((dashAt > 0f && Time.time >= dashAt) || (away && !cameOut))
            {
                dashAt = -1f;
                StartCoroutine(Move(him, false));
                return;
            }
            Hints(him);
            if (!busy && step < 2 && sneaks < wits.sneaks && Time.time < alarmedAt + 3f && unseen >= wits.away && Time.time >= movedAt + hunt.restSeconds)
                StartCoroutine(Move(him, true));
        }

        private IEnumerator Move(GameObject him, bool sneak)
        {
            busy = true;
            yield return ways.Look(him.transform, Wide);
            busy = false;
            if (him == null || escaping || Over || (grab != null && grab.isSelected)) yield break;
            // (Looked at again meanwhile: he thinks better of it.)
            if (sneak && Covered(Eyes, Foot(body.position)) < 4 && Vector3.Angle(Ahead, Vector3.ProjectOnPlane(body.position - Eyes, Vector3.up)) <= hunt.viewAngle * 0.5f) yield break;
            var was = body.position;
            if (Go(sneak, Last))
            {
                if (!sneak) yield break;
                sneaks++;
                Sneaked++;
                Stir(was);
            }
            // Nowhere to slip off to just now: he waits. In the open with nowhere to go: that was it.
            else if (sneak) movedAt = Time.time - hunt.restSeconds * 0.5f;
            else if (Wedged && PutOut(him, false)) dashAt = Time.time + 0.3f;
            else if (Last && Covered(Eyes, Foot(body.position)) < 4) GiveIn("nowhere to run to");
            else home = body.position;
        }

        private void Arrived(GameObject him)
        {
            moving = false;
            movedAt = Mathf.Max(movedAt, Time.time - 1f);
            unseen = 0f;
            if (runner.LedWay == RunAwayPumpkin.Way.There) { failed = 0; return; }
            if (runner.LedWay != RunAwayPumpkin.Way.Stuck) return;
            // Didn't get through: another way once, then he's done for.
            Failed++;
            home = body.position;
            HideNow = -1;
            // (Wedged in behind or on top of something: out of it, and on.)
            if (Flat(body.position - ranFrom) < 0.4f && PutOut(him, step == 3))
            {
                if (step != 3) dashAt = Time.time + 0.3f;
                return;
            }
            if (Covered(Eyes, Foot(body.position)) >= 4) return;
            if (++failed == 1) dashAt = Time.time + 0.3f;
            else
            {
                failed = 0;
                runner.Tire();
            }
        }

        // Off to a place that hides him from the player as they stand now, by a way he can hop. The layout's places first.
        // (Running for it with the player in the only way out: past their feet. Never back to where he was found, though the
        // hit knocked him a step from it: only when nothing else is left.)
        private bool Go(bool sneak, bool tires)
        {
            notHome = !sneak;
            if (sneak) return Go(true, tires, 1f);
            if (Go(false, tires, 0.55f) || Go(false, tires, 0.3f)) return true;
            notHome = false;
            return Go(false, tires, 0.55f) || Go(false, tires, 0.3f);
        }

        private bool notHome;
        private bool JustThere(Vector3 at) => Flat(at - body.position) < 0.9f || (notHome && Flat(at - home) < 1.1f);

        private bool Go(bool sneak, bool tires, float keepOff)
        {
            var eyes = Eyes;
            ways.Flood(body.position, eyes, keepOff);
            float best = float.MinValue;
            int place = -1;
            var to = Vector3.zero;
            bestWay.Clear();
            for (int i = 0; i < layout.hides.Length; i++)
            {
                if (JustThere(layout.hides[i]) || Flat(layout.hides[i] - eyes) < hunt.leastFar || Blocked(layout.hides[i])) continue;
                if (Covered(eyes, layout.hides[i]) < 4 || !Better(layout.hides[i], eyes, sneak, ref best)) continue;
                place = i;
                to = layout.hides[i];
            }
            // None of them: anywhere on the floor that hides him.
            for (int i = 0; i < 140 && place < 0; i++)
            {
                int square = Dice(ways.Squares);
                if (!ways.Free(square) || ways.FarTo(square) > 7f) continue;
                var at = ways.At(square);
                if (JustThere(at) || Flat(at - eyes) < hunt.leastFar || Covered(eyes, at) < 5) continue;
                if (Better(at, eyes, sneak, ref best)) to = at;
            }
            // Seen over everything from where the player stands: running for it, to the best cover there is, as far off as can be.
            for (int i = 0; i < layout.hides.Length && !sneak && bestWay.Count == 0; i++)
            {
                var at = layout.hides[i];
                if (JustThere(at) || Flat(at - eyes) < hunt.leastFar || Blocked(at) || !StillHides(at, eyes.y)) continue;
                int square = ways.Nearest(at);
                float worth = Covered(eyes, at) + Flat(at - eyes);
                if (square < 0 || (place >= 0 && worth <= best)) continue;
                best = worth;
                place = i;
                to = at;
            }
            if (bestWay.Count == 0 && place >= 0)
            {
                ways.WayTo(ways.Nearest(to), bestWay);
                bestWay.Add(to);
            }
            return bestWay.Count > 0 && Run(place, to, sneak, tires);
        }

        // Its cover still stands: from one side or another it hides him.
        private bool StillHides(Vector3 at, float eyesHigh)
        {
            for (int i = 0; i < 8; i++)
            {
                var from = at + Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward * 2.5f;
                if (Mathf.Abs(from.x) > Half || Mathf.Abs(from.z) > Half) continue;
                if (Covered(new Vector3(from.x, eyesHigh, from.z), at) >= 4) return true;
            }
            return false;
        }

        // Worth more than the best so far: near by foot, far from the player, and (slipping off) little of the way in their sight.
        private bool Better(Vector3 to, Vector3 eyes, bool sneak, ref float best)
        {
            int square = ways.Nearest(to);
            if (square < 0) return false;
            float worth = Dice(0f, 1f) + 0.12f * Flat(to - eyes) - 0.12f * ways.FarTo(square);
            ways.WayTo(square, points);
            if (sneak)
            {
                int open = 0;
                foreach (var p in points) if (Covered(eyes, p) < 4) open++;
                worth -= 0.5f * open;
            }
            if (worth <= best) return false;
            best = worth;
            bestWay.Clear();
            bestWay.AddRange(points);
            if (Flat(bestWay[bestWay.Count - 1] - to) > 0.05f) bestWay.Add(to);
            return true;
        }

        private bool Run(int place, Vector3 to, bool sneak, bool tires)
        {
            if (!runner.RunAlong(bestWay, wits.speed, sneak ? hunt.sneakUp : hunt.runUp, sneak, tires)) return false;
            HideNow = place;
            home = to;
            ranFrom = body.position;
            moving = true;
            movedAt = Time.time;
            Ran++;
            return true;
        }

        // Something small beside him moves a little (nothing of the furniture, nothing in a hand). False: nothing there.
        private bool Stir(Vector3 at)
        {
            Rigidbody best = null;
            float least = 1.1f;
            int n = Physics.OverlapSphereNonAlloc(at + Vector3.up * 0.3f, 1.1f, around, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var it = around[i].attachedRigidbody;
                if (it == null || it == body || it.isKinematic || around[i].bounds.size.magnitude > 0.75f || Weapons.Blast.IsPlayer(around[i]) || Fist.IsFistBall(around[i])) continue;
                if (it.TryGetComponent(out XRGrabInteractable its) && its.isSelected) continue;
                if (it.TryGetComponent(out Game.Enemies.SpiderBrain _)) continue;
                float d = Flat(it.worldCenterOfMass - at);
                if (d >= least) continue;
                least = d;
                best = it;
            }
            if (best == null) return false;
            best.WakeUp();
            best.linearVelocity += Vector3.ProjectOnPlane(best.worldCenterOfMass - at, Vector3.up).normalized * 0.35f + Vector3.up * 0.9f;
            best.angularVelocity += new Vector3(Dice(-2f, 2f), Dice(-2f, 2f), Dice(-2f, 2f));
            return true;
        }

        // ------------------------------------------------------------------------------------------------ hints

        // Not found for a while (slipping off doesn't start it again): something stirs or he peeks; he laughs and peeks longer, and
        // stays from then on; he comes out.
        private void Hints(GameObject him)
        {
            float quiet = Time.time - quietFrom;
            if (step == 0 && quiet > wits.firstClue)
            {
                step = 1;
                if (!Stir(body.position)) peeking = StartCoroutine(PeekOut(him, 1));
            }
            else if (step == 1 && quiet > wits.secondClue)
            {
                step = 2;
                if (!runner.LaughAloud()) Sound(Laugh(), him.transform.position, 1f, 1f, 3f);
                peeking = StartCoroutine(PeekOut(him, 3));
            }
            else if (step == 2 && quiet > hunt.comeOutAt)
            {
                step = 3;
                cameOut = true;
                StartCoroutine(ComeOut(him));
            }
            else if (step == 3 && Time.time >= nextShow)
            {
                nextShow = Time.time + 5f;
                if (!runner.LaughAloud()) Sound(Laugh(), him.transform.position, 1f, 1f, 3f);
                peeking = StartCoroutine(PeekOut(him, 1));
            }
        }

        // Up over whatever he's behind.
        private IEnumerator PeekOut(GameObject him, int times)
        {
            for (int i = 0; i < times && him != null; i++)
            {
                runner.ShowFace(1.2f);
                if (!body.isKinematic && !runner.LedRunning) body.linearVelocity = new Vector3(0f, hunt.peekJump, 0f);
                yield return new WaitForSeconds(1.3f);
            }
        }

        // To the nearest spot the player can see from where they stand, not under their nose; there he stays.
        private IEnumerator ComeOut(GameObject him)
        {
            busy = true;
            yield return ways.Look(him.transform, Wide);
            busy = false;
            nextShow = Time.time + 3f;
            if (him == null || escaping || Over || (grab != null && grab.isSelected)) yield break;
            var eyes = Eyes;
            ways.Flood(body.position, eyes, 1f);
            int best = -1;
            float least = 8f;
            for (int i = 0; i < ways.Squares; i++)
            {
                if (!ways.Free(i) || ways.FarTo(i) >= least) continue;
                float far = Flat(ways.At(i) - eyes);
                if (far < 1.4f || far > 4f || Covered(eyes, ways.At(i)) > 0) continue;
                least = ways.FarTo(i);
                best = i;
            }
            if (best < 0)
            {
                PutOut(him, true);
                yield break;
            }
            ways.WayTo(best, points);
            bestWay.Clear();
            bestWay.AddRange(points);
            Run(-1, ways.At(best), true, false);
        }

        // Wedged in where he can't get out of by himself: to the nearest free spot in a puff (where the player sees him, when he
        // comes out for good). The one time he may.
        private bool PutOut(GameObject him, bool inSight)
        {
            var eyes = Eyes;
            int best = -1;
            float least = float.MaxValue;
            // (Somewhere the player can walk to, not into the next pocket.)
            ways.Flood(eyes, eyes, 0f);
            for (int i = 0; i < ways.Squares; i++)
            {
                float far = Flat(ways.At(i) - eyes), off = Flat(ways.At(i) - body.position);
                if (ways.FarTo(i) >= 50f || off >= least || far < 0.7f) continue;
                if (inSight && (far < 1.4f || far > 4f || Covered(eyes, ways.At(i)) > 0)) continue;
                least = off;
                best = i;
            }
            if (best < 0) return false;
            outAt = Time.time;
            Debug.Log($"[Hide And Seek] He can't get out by himself at {body.position}: put at {ways.At(best)}.");
            Puff(body.position + Vector3.up * 0.1f, 1f);
            home = ways.At(best);
            body.linearVelocity = body.angularVelocity = Vector3.zero;
            body.position = him.transform.position = home + Vector3.up * 0.06f;
            Physics.SyncTransforms();
            Puff(home + Vector3.up * 0.1f, 1f);
            HideNow = -1;
            return true;
        }

        // ------------------------------------------------------------------------------------------------ where

        // The place he starts at: one that hides him from where the player stands.
        private int First()
        {
            var eyes = Eyes;
            int best = -1;
            float most = float.MinValue;
            for (int i = 0; i < layout.hides.Length; i++)
            {
                float far = Flat(layout.hides[i] - eyes);
                if (far < hunt.leastFar || Blocked(layout.hides[i]) || Covered(eyes, layout.hides[i]) < 4) continue;
                float worth = Dice(0f, 1f) + 0.12f * far;
                if (worth <= most) continue;
                most = worth;
                best = i;
            }
            return best;
        }

        private bool Blocked(Vector3 at)
        {
            if (Game.Rooms.StaggeredSpawn.KeepOut != null && Game.Rooms.StaggeredSpawn.KeepOut(at)) return true;
            int n = Physics.OverlapSphereNonAlloc(at + Vector3.up * 0.4f, 0.2f, around, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (!HuntWays.IsLoose(around[i]) && (Pumpkin == null || !around[i].transform.IsChildOf(Pumpkin.transform))) return true;
            return false;
        }

        // How much of him something of the room stands before (of 6 spots on him; 4 and he's hidden).
        private int Covered(Vector3 eyes, Vector3 at)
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
            return covered;
        }

        private bool HiddenFrom(Vector3 eyes, Vector3 at) => Covered(eyes, at) >= 4;

        private static Vector3 Foot(Vector3 at) => new(at.x, 0f, at.z);
        private static float Flat(Vector3 v) => Mathf.Sqrt(v.x * v.x + v.z * v.z);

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
            for (int i = 0; i < layout.hides.Length; i++) if (i != HideNow) free.Add(i);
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

        // (No clock: in the end he comes out by himself.)
        protected override void Update() { }

        protected override void OnDestroy()
        {
            EnemyHitDamage.Died -= Heard;
            HandsAgain();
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
