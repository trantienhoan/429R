using System.Collections.Generic;
using Game.Adventure;
using Game.Combat;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Game.Enemies
{
    // After the Knight has won (plan/game/429-Knight-Protects-the-Green.md, 7): the final boss stays as big and pushes as hard as
    // ever, has 5% more health a level, and one move more. Level 1: now and then its slam comes down a second time, where the
    // first one did, 1.2 s later (a ring shows where; hit a glowing fist and it's off). Level 2: two slow balls to catch or
    // knock back, instead of a punch or a throw. Level 3: these two in turn. A blow that hurts lets out a bug, seldom.
    // By the table (429-Defence-Rebalance, 2026-12-27; Protect The Green, Defence, Boss): x1.15, x1.3 and x1.5 health instead,
    // the moves add up (I the second slam, II and the volley, III the two in turn), and the fight has three parts. The Challenge;
    // The Resistance under 65%: nothing has touched the player yet, then it calls one or two bugs, once; The Last Stand under 30%:
    // two blows on end and a rest, at III the second slam and then the volley.
    // Instead of Boss Win Power's (bigger, harder, healthier, up to five bugs a punch, win after win): Protect The Green's
    // Boss switch off is that one again.
    public partial class PumpkinBossBrain
    {
        /// <summary>The level it fights at (Green Challenge): 0 has nothing more than ever.</summary>
        public int Challenge { get; private set; }

        /// <summary>For tests: what it did of its extra moves.</summary>
        public int SecondSlams { get; private set; }
        public int SecondSlamsStopped { get; private set; }
        public int SecondSlamHits { get; private set; }
        public int Volleys { get; private set; }
        public int VolleyBalls { get; private set; }
        public int VolleyHits { get; private set; }
        public int VolleyAnswered { get; private set; }
        public int ChallengeBugs { get; private set; }
        /// <summary>For tests and the bot: the ring of the second slam (null: none), and the balls on their way.</summary>
        public Vector3? SecondSlamAt => act == Act.SecondSlam && !secondDown ? secondAt : null;
        public float SecondSlamReach => Rules.secondReach * Size;
        public IReadOnlyList<SlowBall> VolleyFlying => volley;
        /// <summary>For tests: its next slam is one with a second, its next punch is the volley.</summary>
        public void ForceExtra(bool second)
        {
            forceSecond = second;
            forceVolley = !second;
        }

        private static ProtectSettings Rules => ProtectSettings.I;

        // (The first follow-up at its second slam, then at every third.)
        private int slams = 1;
        private bool secondDue, secondDown, forceSecond, forceVolley, volleyTurn;
        private Vector3 secondAt;
        private LineRenderer ring, closing, edge;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly Color DarkEdge = new(0.16f, 0.03f, 0.1f, 0.85f);
        private readonly List<GameObject> glowing = new();
        private readonly List<SlowBall> volley = new();
        private int volleyThrown;
        private bool volleyReleased;
        private float nextVolley, extraRest, nextChallengeBug, turnAt;
        private readonly List<GameObject> challengeBugs = new();

        /// <summary>True: this boss goes by the levels, not by Boss Win Power.</summary>
        private bool ApplyChallenge()
        {
            if (!GreenChallenge.BossRules) return false;
            winPower = null;
            WinsApplied = 0;
            // Only one whose death wins the run (also a grown laughing pumpkin met early): never a practice one.
            bool real = !string.IsNullOrEmpty(gameStagesEvent) && GameStages.Fsm() != null && !Game.Bonus.Practice.On;
            Challenge = real ? GreenChallenge.Now : 0;
            float times = DefenceNow.BossTimes(Challenge);
            byTable = times > 0f;
            if (byTable && health != null) health.Value = DefenceNow.Whole(health.Value * times);
            else if (Challenge > 0 && health != null) health.Value = Mathf.Round(health.Value * (1f + Rules.bossHealth * Challenge));
            // (By the table its first slam after the opening one has a second.)
            if (byTable) slams = Mathf.Max(1, Rules.secondEvery) - 1;
            eitherFirst = byTable;
            nextVolley = Time.time + 6f;
            volleyTurn = true;
            Debug.Log($"[Pumpkin Boss] Challenge {Challenge}: health {(health != null ? health.Value : 0f):0}, size and push as ever.", this);
            return true;
        }

        private bool HasSecond => Challenge == 1 || (byTable && Challenge == 2) || (Challenge >= 3 && (eitherFirst || !volleyTurn));
        private bool HasVolley => Challenge == 2 || (Challenge >= 3 && (eitherFirst || volleyTurn));

        // A punch or a throw is about to start: the volley instead?
        private bool VolleyInstead()
        {
            // (Level 3: no slam came for a while, the other one's turn.)
            if (Challenge >= 3 && !volleyTurn && !comboOwed && Time.time - turnAt > (byTable ? 15f : 30f)) volleyTurn = true;
            if (pumpkinDrop == null || rageLeft > 0) return false;
            if (!forceVolley && (!HasVolley || Time.time < nextVolley)) return false;
            StartVolley();
            return true;
        }

        private void StartVolley()
        {
            forceVolley = false;
            Volleys++;
            volleyThrown = 0;
            NextVolleyBall();
        }

        private void NextVolleyBall()
        {
            // (As its throws: it climbs out of the floor first.)
            StandUp();
            bool left = volleyThrown % 2 == 0;
            throwHand = left ? handL : handR;
            bool own = !left || HasState(leftThrowState);
            Begin(Act.Volley, left ? (own ? leftThrowState : PunchLState) : ThrowState, 1.6f);
            throwRelease = own ? 0.65f : 0.7f;
            volleyReleased = false;
            PlaySound(attackSound);
        }

        private void UpdateVolley(float t)
        {
            Face(PlayerFloor(), 260f);
            if (!volleyReleased && t >= throwRelease)
            {
                volleyReleased = true;
                volleyThrown++;
                ThrowSlowBall(throwHand);
            }
            if (volleyReleased && t >= 1.5f && volleyThrown < 2) NextVolleyBall();
            else if (volleyThrown >= 2) extraRest = Rules.punishSeconds;
        }

        // At where the player's chest is as it leaves the hand: a step aside, a hand, a fist or a shield, and it's no trouble.
        private void ThrowSlowBall(Transform hand)
        {
            var from = hand != null ? FistPoint(hand) : transform.position + Vector3.up * 3f;
            var made = Instantiate(pumpkinDrop, from, Random.rotation, transform.parent);
            if (made.TryGetComponent(out TurnsIntoBowler bowler)) bowler.enabled = false;
            if (made.TryGetComponent(out TurnsIntoFatPumpkin fat)) fat.enabled = false;
            var ball = SlowBall.Ride(made);
            if (ball == null) return;
            VolleyBalls++;
            ball.PassThrough(GetComponentsInChildren<Collider>());
            ball.Arrived = VolleyPassed;
            ball.Struck = VolleyStruck;
            ball.Caught = _ => VolleyAnswered++;
            ball.Fly(PlayerChest(), Rules.volleySeconds, 1.1f);
            volley.Add(ball);
            nextVolley = Time.time + Rules.volleyEvery;
            eitherFirst = false;
            if (Challenge >= 3) { volleyTurn = false; turnAt = Time.time; }
            if (smoke != null) Game.EffectPool.Play(smoke, from, 0.6f);
        }

        // It got there: the player is still there, or it goes on to the floor.
        private void VolleyPassed(SlowBall ball)
        {
            volley.Remove(ball);
            if (player == null || phase == Phase.Dying) return;
            var at = ball.transform.position;
            if (!PlayerNear(at, 0.22f)) return;
            if (GuardShield.Up) { VolleyAnswered++; return; }
            VolleyHits++;
            if (fx != null) fx.Hit(at, transform.position + Vector3.up * at.y, 1f);
            HitPlayer(upperHitEvent, Vector2.zero, transform.position, Rules.volleyShare, 0f);
        }

        // Knocked away: back at the boss, and the player's hit when it lands.
        private void VolleyStruck(SlowBall ball)
        {
            volley.Remove(ball);
            VolleyAnswered++;
            HeldThings.Released(ball.Grab);
            var way = (head != null ? head.position : transform.position + Vector3.up * 2f) - ball.Body.worldCenterOfMass;
            float seconds = Mathf.Max(0.25f, way.magnitude / 11f);
            ball.Body.linearVelocity = way / seconds - Physics.gravity * (0.5f * seconds);
        }

        // ---------- the second slam ----------

        // A slam starts: one with a second?
        private void CountSlam()
        {
            secondDue = false;
            if (rageLeft > 0) return;
            if (forceSecond) { forceSecond = false; secondDue = true; return; }
            if (!HasSecond) return;
            // (Level 3: the volley was the last one, so the next slam is it.)
            secondDue = Challenge >= 3 || ++slams % Mathf.Max(1, Rules.secondEvery) == 0;
        }

        // The first one has landed (its fists on the floor): where it did is where the second comes down.
        private void MarkSecond()
        {
            if (!secondDue) return;
            var mid = (FistPoint(handL) + FistPoint(handR)) * 0.5f;
            // (On his own floor: the player may still be up in the air from the first one.)
            secondAt = new Vector3(mid.x, transform.position.y, mid.z);
        }

        private void StartSecondSlam()
        {
            secondDue = false;
            secondDown = false;
            SecondSlams++;
            eitherFirst = false;
            if (Challenge >= 3) { volleyTurn = true; turnAt = Time.time; }
            // Its clip from where the fists go up: they land as the ring has closed (1.58 s into the clip).
            float warn = Rules.secondWarn;
            Begin(Act.SecondSlam, Slam, warn + 1.1f, 0.2f, Mathf.Max(0f, 1.58f - warn));
            if (WarnLook == null) return;
            edge = Ring("Second Slam Edge", 0.32f, SecondSlamReach, DarkEdge, 0.03f);
            ring = Ring("Second Slam", 0.17f, SecondSlamReach, Rules.warnColour, 0.05f);
            closing = Ring("Second Slam Closing", 0.1f, SecondSlamReach * 1.8f, Rules.warnColour, 0.05f);
            foreach (var hand in new[] { handL, handR })
            {
                var go = new GameObject("Glowing Fist");
                go.transform.position = FistPoint(hand);
                Star(go.transform, 1.25f * Size, DarkEdge, 0.06f);
                Star(go.transform, 0.9f * Size, Rules.warnColour, 0f);
                HitTarget.Make(go, _ => StopSecond(go.transform.position), 0.55f * Size);
                go.AddComponent<ThrowAssistTarget>();
                glowing.Add(go);
            }
            PlaySound(attackSound);
        }

        private static Material WarnLook => Rules.warn != null ? Rules.warn : Rules.band;

        // (Its dark edge a little behind it: its front is towards the player.)
        private static void Star(Transform on, float size, Color colour, float behind)
        {
            var made = LightSign.Make(LightSign.Shape.Star, on, WarnLook, size);
            made.transform.localPosition = Vector3.forward * behind;
            made.sortingOrder = behind > 0f ? 0 : 1;
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColor, colour);
            made.SetPropertyBlock(block);
        }

        private LineRenderer Ring(string name, float wide, float radius, Color colour, float up)
        {
            var go = new GameObject(name);
            go.transform.position = secondAt + Vector3.up * up;
            var made = go.AddComponent<LineRenderer>();
            made.sharedMaterial = WarnLook;
            made.sortingOrder = up > 0.04f ? 1 : 0;
            made.widthMultiplier = wide;
            made.useWorldSpace = false;
            made.loop = true;
            made.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            made.alignment = LineAlignment.TransformZ;
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            made.positionCount = 40;
            for (int i = 0; i < 40; i++) made.SetPosition(i, new Vector3(Mathf.Cos(i * Mathf.PI / 20f), Mathf.Sin(i * Mathf.PI / 20f), 0f) * radius);
            made.startColor = made.endColor = colour;
            return made;
        }

        private void UpdateSecondSlam(float t)
        {
            float warn = Rules.secondWarn;
            if (!secondDown && t < warn)
            {
                // It doesn't turn: out of the ring is safe.
                float k = Mathf.Clamp01(t / warn);
                if (closing != null) closing.transform.localScale = Vector3.one * Mathf.Lerp(1f, 1f / 1.8f, k);
                if (ring != null) ring.widthMultiplier = 0.17f + 0.06f * Mathf.Sin(t * 18f);
                var eyes = player.Camera.transform.position;
                for (int i = 0; i < glowing.Count; i++)
                {
                    if (glowing[i] == null) continue;
                    var at = FistPoint(i == 0 ? handL : handR);
                    var to = eyes - at;
                    glowing[i].transform.SetPositionAndRotation(at + to.normalized * (0.8f * Size), Quaternion.LookRotation(-to) * Quaternion.Euler(0f, 0f, t * 140f));
                    glowing[i].transform.localScale = Vector3.one * (1f + 0.15f * Mathf.Sin(t * 14f));
                }
                return;
            }
            if (secondDown) return;
            secondDown = true;
            // (Defence III's last stand: the volley comes first, well after the ring; then it stands there.)
            if (byTable && Challenge >= 3 && Stand == 2) comboUntil = Time.time + 5f;
            else extraRest = Rules.punishSeconds;
            EndSecond();
            GroundBlast(secondAt, PumpkinBossFx.Blast.Big);
            SendShake("ShakeMed");
            if (Flat(PlayerFloor() - secondAt) > SecondSlamReach) return;
            SecondSlamHits++;
            HitPlayer(slamLaunch, false);
        }

        // A glowing fist was hit: the blow is off, and it has to catch itself.
        private void StopSecond(Vector3 at)
        {
            if (act != Act.SecondSlam || secondDown) return;
            secondDown = true;
            SecondSlamsStopped++;
            extraRest = Rules.punishSeconds + 0.6f;
            EndSecond();
            if (fx != null) fx.Hit(at, at + Vector3.up, Size);
            if (Rules.greenPuff != null) Game.EffectPool.Play(Rules.greenPuff, at, 1f);
            Say(HurtClip());
            PlayState(StandingIdle(phase == Phase.True), false, 0.25f);
            actUntil = Time.time + 0.3f;
        }

        private void EndSecond()
        {
            if (ring != null) Destroy(ring.gameObject);
            if (closing != null) Destroy(closing.gameObject);
            if (edge != null) Destroy(edge.gameObject);
            ring = closing = edge = null;
            foreach (var go in glowing) if (go != null) Destroy(go);
            glowing.Clear();
        }

        // ---------- between the moves ----------

        // How much longer it stands after an extra move: the player's turn. With something in reach to throw.
        private float ExtraRest()
        {
            float more = extraRest;
            extraRest = 0f;
            if (more > 0f)
            {
                // (Defence: and its answer to quick hits waits as long.)
                if (byTable) nextSpamAnswer = Mathf.Max(nextSpamAnswer, Time.time + more);
                if (friendlyOn) nextFriendly = Time.time;
                else if (nextSupply > Time.time + 0.5f && UsableBalls(PlayerFloor()) < 2) nextSupply = Time.time;
            }
            return more;
        }

        // Every frame: an extra move that was cut short (dizzy, its true form, its death) leaves nothing behind.
        private void KeepChallenge()
        {
            if (act != Act.SecondSlam && glowing.Count + (ring != null ? 1 : 0) > 0) EndSecond();
            if (act != Act.Slam) secondDue = false;
            // (Dizzy, spinning or changing in between: no volley after it.)
            if (comboUntil > 0f && act != Act.None && act != Act.SecondSlam) comboUntil = 0f;
            KeepStand();
            for (int i = volley.Count - 1; i >= 0; i--)
                if (volley[i] == null || !volley[i].Flying) volley.RemoveAt(i);
        }

        // A blow landed: it hurt (no shield took it, nobody was down): a bug, not soon again, and never while an extra is on.
        private void ChallengeHit(Vector3 landed, float healthBefore)
        {
            if (Challenge <= 0 || winBugs == null || secondDue || rageLeft > 0 || (act != Act.PunchL && act != Act.PunchR && act != Act.Slam)) return;
            if (Time.time < nextChallengeBug || PlayerHealthNow() >= healthBefore - 0.01f) return;
            challengeBugs.RemoveAll(b => b == null || !b.activeInHierarchy);
            int room = Rules.mostBossBugs - challengeBugs.Count;
            int count = Mathf.Min(room, Challenge >= 3 ? Random.Range(1, 3) : 1);
            if (count <= 0) return;
            int made = winBugs.LetOut(landed, transform.parent, count, challengeBugs);
            if (made == 0) return;
            ChallengeBugs += made;
            nextChallengeBug = Time.time + Rules.bossBugsEvery;
        }

        // ---------- by the table: three parts ----------

        private bool byTable, eitherFirst, bugsOwed, bugsCalled, rageOwed, comboOwed;
        private float comboUntil;

        /// <summary>0 The Challenge, 1 The Resistance (under 65% health), 2 The Last Stand (under 30%). Always 0 without the table.</summary>
        public int Stand { get; private set; }
        /// <summary>For tests: blows that hurt the player, bugs it called because none had, and second slams followed by a volley.</summary>
        public int BlowsLanded { get; private set; }
        public int BugCalls { get; private set; }
        public int Combos { get; private set; }

        // Each mark once, by the health it has then: nothing waits up, nothing heals, nothing stops the blows.
        private void KeepStand()
        {
            if (!byTable || Stand == 2 || (phase != Phase.Upper && phase != Phase.True)) return;
            int now = HealthShare < 0.3f ? 2 : HealthShare < 0.65f ? 1 : 0;
            if (now <= Stand) return;
            Stand = now;
            bugsOwed = now == 1 && BlowsLanded == 0;
            if (now != 2) return;
            if (Challenge < 3) { rageOwed = true; return; }
            comboOwed = true;
            volleyTurn = false;
            turnAt = Time.time;
        }

        // Its next slam should be the one with a second: the player hasn't seen one yet, or the last stand's is still to come.
        private bool SecondOwed => byTable && HasSecond && (SecondSlams == 0 || comboOwed);

        private bool InNewMove => byTable && (act == Act.SecondSlam || act == Act.Volley || (act == Act.Slam && secondDue));

        // Quick hits always bring its cyclone before it gets to a slow move: a strong player saw none of its new ones (in 0 of
        // 3 fights at Defence I). So right after the spin that answers them, while they're thrown back, comes what its level
        // brought: each once a fight, and at III its last stand's two on end.
        private bool newNext;

        private bool NewOwed => byTable && Challenge > 0 && (SecondOwed || VolleyOwed);
        private bool VolleyOwed => HasVolley && Volleys == 0 && !comboOwed && pumpkinDrop != null && Time.time >= nextVolley;

        // (Waits for a player in its range.)
        private bool NewAfterSpin(float distance)
        {
            if (!newNext) return false;
            if (!NewOwed) { newNext = false; return false; }
            if (VolleyOwed)
            {
                newNext = false;
                StartVolley();
                return true;
            }
            if (distance > SlamTo * Size) return false;
            newNext = false;
            forceSecond = true;
            CountSlam();
            Begin(Act.Slam, Slam, 2.75f, SinkDown(PumpkinBossFx.Blast.Small));
            PlaySound(attackSound);
            return true;
        }

        // Its fists land well in front of it: one who fights right at its body never had a slam to fear. For the ones with a
        // second it slides back as its arms go up (seen, 1.3 s), until the player stands where they come down.
        private void StepBack()
        {
            if (!byTable || !secondDue || agent == null || !agent.enabled || !agent.isOnNavMesh) return;
            var way = transform.position - PlayerFloor();
            way.y = 0f;
            float far = way.magnitude, missing = openingSlamAt.y * Size - far;
            if (far < 0.05f || missing <= 0f) return;
            agent.Move(way / far * Mathf.Min(missing, 2.4f * Time.deltaTime));
        }

        private bool ComboVolley()
        {
            if (comboUntil <= 0f) return false;
            bool still = Time.time < comboUntil && pumpkinDrop != null;
            comboUntil = 0f;
            comboOwed = false;
            if (!still) return false;
            Combos++;
            StartVolley();
            return true;
        }

        // As its roar for minions, but one or two bugs, out of the same count and rest as the ones its blows let out.
        private bool CallsBugs()
        {
            if (!bugsOwed || winBugs == null || Time.time < nextChallengeBug) return false;
            bugsOwed = false;
            if (BugRoom() <= 0 || EnemyLimit.AliveCount >= EnemyLimit.Max) return false;
            BugCalls++;
            StartRoar(false, true);
            return true;
        }

        private int BugRoom()
        {
            challengeBugs.RemoveAll(b => b == null || !b.activeInHierarchy);
            return Rules.mostBossBugs - challengeBugs.Count;
        }

        private void LetCalledBugsOut()
        {
            bugsCalled = false;
            if (winBugs == null) return;
            var ahead = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            ChallengeBugs += winBugs.LetOut(transform.position + ahead * (1.4f * Size), transform.parent, Mathf.Min(BugRoom(), Challenge >= 2 ? 2 : 1), challengeBugs);
            nextChallengeBug = Time.time + Rules.bossBugsEvery;
        }

        private static BossWinPower winBugs => BossWinPower.Instance;

        private float PlayerHealthNow()
        {
            if (player == null) return 0f;
            player.gameObject.GetComponents(fsmBuffer);
            foreach (var fsm in fsmBuffer)
                if (fsm.FsmName == playerHealthFsm) return fsm.FsmVariables.FindFsmFloat("PlayerHealth")?.Value ?? 0f;
            return 0f;
        }
    }
}
