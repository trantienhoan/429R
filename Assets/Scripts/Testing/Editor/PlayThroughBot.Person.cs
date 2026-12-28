using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Game.Combat;
using Game.Enemies;
using Game.Leveling;
using Game.Locomotion;
using Game.Saving;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Game.EditorTools.Testing
{
    // Start (Like A Person) (user 2026-12-25: "playtest like a normal human should play, take pictures along the way"):
    // the same bot, but it only does what a player's body can. It looks, walks, punches, swings, grabs and throws through
    // PC Controls' test input, so the game's own fists, hit windows, walking speed and hand rules decide everything: it
    // misses, gets hurt, loses coin flips and gets the game over. It takes a moment to react, steps back or guards from
    // some of the blows, eats candy when hurt, picks up weapons, spends its level points, reads notices and boards, and
    // watches the opening. After Real Game Overs game overs it's kept alive so the run still gets to the ending, and the
    // report says so. Pictures also at blows, deaths, notices, boards and new weapons.
    public static partial class PlayThroughBot
    {
        private const string PrefPerson = "429.PlayThroughBot.Person";
        private static int RealGameOvers => SessionState.GetInt("PlayThroughBot.RealGameOvers", 1);
        private const float PersonStallSeconds = 420f;

        [MenuItem("Tools/429 Game/Test/Play-Through Bot/Start (Like A Person)")]
        public static void StartPerson()
        {
            SessionState.SetBool(PrefPerson, true);
            StartBot();
        }

        private sealed partial class Runner
        {
            private readonly bool person;
            private PcControls.TestInput sim;
            private Vector3 bodyRest;
            private bool haveRest;
            private float lookSpeed = 0.12f;

            // What it has gone through.
            private int deaths, gameOvers, helped, candiesEaten, weaponsTaken, thrown, guards, dodges, landed, pointsSpent, swings;
            private readonly List<string> lifeStory = new();
            private float nextHurtPicture;
            private int eventShots;

            // ---------- set up and down ----------

            private static FieldInfo PcField(string name) => typeof(PcControls).GetField(name, Any);

            private void PersonBegin()
            {
                sim = new PcControls.TestInput();
                PcControls.Simulated = sim;
                PlayerEvents.Died += OnDied;
                PlayerEvents.Hurt += OnHurt;
                Fist.Landed += OnLanded;
                Game.Menus.GameOverHold.Shown += OnGameOver;
                GuardShield.Raised += OnGuard;
                Game.Weapons.Blast.Went += OnBlast;
            }

            private void PersonEnd()
            {
                PlayerEvents.Died -= OnDied;
                PlayerEvents.Hurt -= OnHurt;
                Fist.Landed -= OnLanded;
                Game.Menus.GameOverHold.Shown -= OnGameOver;
                GuardShield.Raised -= OnGuard;
                Game.Weapons.Blast.Went -= OnBlast;
                HandsAt(Pose.Rest);
                PcControls.Simulated = null;
            }

            private void OnLanded(Fist.PunchLanded p) => landed++;
            private void OnGuard() => guards++;

            private void OnHurt(float amount)
            {
                hurtTotal += amount;
                string at = state ?? "boot";
                hurtIn.TryGetValue(at, out float had);
                hurtIn[at] = had + amount;
                lastHurtAt = Time.time;
                if (amount >= 15f) Note($"a hard hit: {amount:F0} ({NearestName()}{Cause()})");
                if (Time.time >= dodgeUntil && Time.time >= reactAt)
                {
                    float r = Random.value;
                    if (r < 0.35f) React(Move.Back, 0.25f);
                    else if (r < 0.65f) React(Move.Guard, 0.25f);
                }
                if (Time.time < nextHurtPicture) return;
                nextHurtPicture = Time.time + 30f;
                EventShot("hurt");
            }

            // What may have done it: a blast a moment ago, what the hands hold, what the nearest enemy is doing.
            private float blastAt = -10f, blastFar;
            private bool blastMine;

            private void OnBlast(Vector3 at, float radius, bool byPlayer)
            {
                blastAt = Time.time;
                blastFar = Vector3.Distance(at, Head());
                blastMine = byPlayer;
            }

            private string Cause()
            {
                string s = "";
                Foe near = foes.Where(f => f.hits != null).OrderBy(f => Flat(f.hits.BodyCenter - Head())).FirstOrDefault();
                if (near != null) s += $" {Flat(near.hits.BodyCenter - Head()):F1} m{(near.brain != null ? " " + near.brain.Doing : "")}";
                if (Time.time - blastAt < 0.4f) s += $"; a blast {blastFar:F1} m away, {(blastMine ? "the player's" : "not the player's")}";
                foreach (var h in new[] { leftHand, rightHand })
                    if (h != null && h.hasSelection) s += $"; {(h == leftHand ? "left" : "right")} hand holds {Clean(h.firstInteractableSelected.transform.name)}";
                return s;
            }

            private void OnDied(bool withoutLoss)
            {
                deaths++;
                string line = $"down {deaths} in '{state}' after {(Time.realtimeSinceStartup - startReal) / 60f:F1} min, {Checkpoints.RevivesLeft} coins left ({NearestName()} nearest)";
                lifeStory.Add(line);
                Note("DIED: " + line);
                pictureAt = Time.unscaledTime + 1.2f;
                pictureName = "down";
            }

            private void OnGameOver()
            {
                gameOvers++;
                string line = $"GAME OVER {gameOvers} in '{state}' after {(Time.realtimeSinceStartup - startReal) / 60f:F1} min";
                lifeStory.Add(line);
                Note(line);
                pictureAt = Time.unscaledTime + 0.8f;
                pictureName = "game_over";
                if (gameOvers == RealGameOvers) Note("from the next run on it is kept alive (health filled up at 100, at the last boss at 250), so it gets to the ending");
            }

            private string NearestName()
            {
                Foe near = foes.OrderBy(f => f.hits != null ? Flat(f.hits.BodyCenter - Head()) : 99f).FirstOrDefault();
                return near != null && near.hits != null ? Clean(near.hits.name) : "nothing near";
            }

            private float pictureAt = -1f;
            private string pictureName;

            private void EventShot(string name)
            {
                if (eventShots >= 160) return;
                eventShots++;
                Snap(state + "_" + name);
            }

            // ---------- every frame, paused or not ----------

            private object readingWhat;
            private float readingSince;
            private bool readingShot;
            private readonly HashSet<string> readBefore = new();

            private void PersonKeep()
            {
                sim.move = Vector2.zero;
                sim.leftPunch = sim.rightPunch = sim.leftGrab = sim.rightGrab = sim.jump = sim.hard = sim.upper = false;
                if (PcControls.Simulated != sim) PcControls.Simulated = sim;
                if (!haveRest && PcControls.Active != null)
                {
                    bodyRest = (Vector3)PcField("restLeft").GetValue(PcControls.Active);
                    lookSpeed = (float)PcField("lookSpeed").GetValue(PcControls.Active);
                    haveRest = true;
                }
                if (pictureAt > 0f && Time.unscaledTime >= pictureAt) { pictureAt = -1f; EventShot(pictureName); }
                if (PlayerBoosts.TryGetHealthAndCap(out float health, out float cap))
                {
                    if (lastHp >= 0f && health > lastHp && !Checkpoints.IsDying) healTotal += health - lastHp;
                    // (The last boss's landing alone takes 240.)
                    if (gameOvers >= RealGameOvers && health > 0f && health < (state == "BOSS" ? 250f : 100f))
                    {
                        hp.Value = health = Mathf.Max(cap, state == "BOSS" ? 400f : 160f);
                        if (++helped <= 5 || helped % 10 == 0) Note($"kept alive ({helped})");
                    }
                    lastHp = health;
                }
                Notices();
                AnswerBoards();
                SpendPoints();
            }

            // Notices are read, then pressed on: a second for a picture, longer the first time than when it's one seen before.
            private void Notices()
            {
                var tn = Game.Menus.TutorialNotice.Find();
                if (tn != null && tn.IsShowing)
                {
                    string words = string.Join(" ", tn.GetComponentsInChildren<TMPro.TMP_Text>().Select(t => t.text).Where(t => !string.IsNullOrWhiteSpace(t)));
                    if (!Equals(readingWhat, words)) { readingWhat = words; readingSince = Time.unscaledTime; readingShot = false; }
                    float read = Time.unscaledTime - readingSince;
                    if (!readingShot && read > 1.2f)
                    {
                        readingShot = true;
                        if (!readBefore.Contains(words)) EventShot("notice");
                    }
                    if (read < (readBefore.Contains(words) ? 1.5f : Mathf.Clamp(1.5f + words.Length * 0.03f, 2.5f, 8f))) return;
                    if (readBefore.Add(words)) Note("read a notice: " + words.Replace("\n", " "));
                    readingWhat = null;
                    tn.Next();
                    return;
                }
                foreach (var lv in Object.FindObjectsByType<Game.Leveling.LevelUpNotice>(FindObjectsSortMode.None))
                {
                    if (!lv.IsShowing || Time.timeScale > 0f) continue;
                    var shown = typeof(Game.Leveling.LevelUpNotice).GetField("shownAt", Any);
                    if (shown != null && Time.unscaledTime - (float)shown.GetValue(lv) < 3f) continue;
                    lv.Close();
                    Note("closed a level-up card");
                }
            }

            // Level points, in a breather, as a player who likes punching spends them.
            private static readonly Stat[] Wishes = { Stat.FistSize, Stat.MaxHealth, Stat.FistSize, Stat.Toughness, Stat.WeaponEfficiency, Stat.MoveSpeed };
            private float nextSpend;

            private void SpendPoints()
            {
                var level = PlayerLevel.Instance;
                if (level == null || Time.time < nextSpend || level.UnspentPoints <= 0 || Busy()) return;
                nextSpend = Time.time + 1.5f;
                for (int i = 0; i < Wishes.Length; i++)
                {
                    var stat = Wishes[(pointsSpent + i) % Wishes.Length];
                    if (!level.CanRaise(stat) || !level.Raise(stat)) continue;
                    pointsSpent++;
                    Note($"spent a point on {PlayerLevel.Name(stat)} (level {level.Level})");
                    return;
                }
            }

            // ---------- what's around ----------

            private class Foe
            {
                public EnemyHitDamage hits;
                public SpiderBrain brain;
                public float half;
            }

            private readonly List<Foe> foes = new();
            private float nextLookRound, nextThings;
            private readonly List<XRGrabInteractable> weapons = new(), candies = new(), throwables = new();
            private static readonly Regex CandyName = new(@"^Candy_\d+$");
            private readonly Dictionary<int, float> notNow = new();
            private NearFarInteractor leftHand, rightHand;

            private void LookRound()
            {
                if (Time.time >= nextLookRound)
                {
                    nextLookRound = Time.time + 0.12f;
                    foes.Clear();
                    foreach (var e in AliveEnemies())
                        foes.Add(new Foe { hits = e, brain = e.GetComponent<SpiderBrain>(), half = ReachOf(e) - 0.7f });
                }
                else foes.RemoveAll(f => f.hits == null || f.hits.IsDead);
                if (leftHand == null || rightHand == null)
                    foreach (var f in Fist.All)
                    {
                        if (f == null) continue;
                        var hand = f.GetComponentInChildren<NearFarInteractor>(true);
                        if (f.IsLeftHand) leftHand = hand; else rightHand = hand;
                    }
                if (Time.time < nextThings) return;
                nextThings = Time.time + 0.7f;
                weapons.Clear();
                candies.Clear();
                throwables.Clear();
                var head = Head();
                foreach (var g in Object.FindObjectsByType<XRGrabInteractable>(FindObjectsSortMode.None))
                {
                    if (!g.isActiveAndEnabled || g.isSelected || (g.transform.position - head).sqrMagnitude > 25f) continue;
                    if (notNow.TryGetValue(g.GetInstanceID(), out float until) && Time.time < until) continue;
                    if (g.GetComponentInParent<Canvas>() != null || g.transform.IsChildOf(origin.transform)) continue;
                    string n = Clean(g.name);
                    if (CandyName.IsMatch(n)) candies.Add(g);
                    else if (n.StartsWith("Hammer_") || (n.StartsWith("Weapon_") && !n.Contains("Shield"))) weapons.Add(g);
                    else if (n.StartsWith("Empty_Bottle") || n.StartsWith("Bedroom_Book") || n.StartsWith("Flip_Flop") || n.StartsWith("Skull_") || n.StartsWith("Wood_Cup")) throwables.Add(g);
                }
            }

            private float NearestFoe()
            {
                float best = 99f;
                foreach (var f in foes) if (f.hits != null) best = Mathf.Min(best, Flat(f.hits.BodyCenter - Head()) - f.half);
                return best;
            }

            private bool Busy() => NearestFoe() < 4f || state == "BOSS";

            private bool Down()
            {
                var up = PlayerRevive.Instance;
                var coins = ReviveCoins.Instance;
                return Checkpoints.IsDying || (up != null && up.IsReviving) || (coins != null && coins.IsFlipping) || (hp != null && hp.Value <= 0f);
            }

            // ---------- the body ----------

            private enum Pose { Rest, Guard, Mouth }
            private Pose pose = Pose.Rest;

            private void HandsAt(Pose want)
            {
                if (!haveRest || PcControls.Active == null || want == pose) return;
                pose = want;
                var at = want == Pose.Guard ? new Vector3(-0.12f, -0.09f, 0.26f) : want == Pose.Mouth ? new Vector3(-0.01f, -0.1f, 0.06f) : bodyRest;
                PcField("restLeft").SetValue(PcControls.Active, at);
            }

            private bool lookedNow;
            private Vector3 lookSlip;
            private float nextSlip;

            // Turns the view towards a point, quicker the farther off it is, never quite still. How far off it was, in degrees.
            private float Look(Vector3 at, float dt, float most = 300f)
            {
                lookedNow = true;
                if (Time.time > nextSlip) { nextSlip = Time.time + Random.Range(0.4f, 1.1f); lookSlip = Random.insideUnitSphere * 0.035f; }
                var eyes = Camera.main.transform;
                var to = at + lookSlip - eyes.position;
                float flat = Flat(to);
                var ahead = Vector3.ProjectOnPlane(eyes.forward, Vector3.up);
                float yaw = flat < 0.12f || ahead.sqrMagnitude < 0.0001f ? 0f : Vector3.SignedAngle(ahead, new Vector3(to.x, 0f, to.z), Vector3.up);
                float down = Mathf.Clamp(-Mathf.Atan2(to.y, Mathf.Max(0.05f, flat)) * Mathf.Rad2Deg, -70f, 74f) + Mathf.Asin(Mathf.Clamp(eyes.forward.y, -1f, 1f)) * Mathf.Rad2Deg;
                float off = Mathf.Sqrt(yaw * yaw + down * down);
                if (off < 0.05f || dt <= 0f) return off;
                float step = Mathf.Min(off, Mathf.Clamp(off * 7f, 25f, most) * dt);
                sim.look = new Vector2(yaw, -down) * (step / off / lookSpeed);
                return off;
            }

            // The thumbstick, towards a way in the world.
            private void Stick(Vector3 way, float amount)
            {
                way.y = 0f;
                if (way.sqrMagnitude < 0.0001f || Camera.main == null) return;
                var ahead = Vector3.ProjectOnPlane(Camera.main.transform.forward, Vector3.up);
                if (ahead.sqrMagnitude < 0.0001f) return;
                var local = Quaternion.Inverse(Quaternion.LookRotation(ahead)) * way.normalized;
                sim.move = new Vector2(local.x, local.z) * Mathf.Clamp01(amount);
            }

            private static readonly RaycastHit[] ahead8 = new RaycastHit[16];
            private float turnSide = 1f;
            private float turnSideUntil;

            private bool Free(Vector3 way, float far, Transform goalThing)
            {
                var from = new Vector3(Head().x, origin.transform.position.y + 0.55f, Head().z);
                // Where the floor ends, as anyone sees it (2026-12-25: it backed off the last arena's rim 41 times).
                for (float d = 0.3f; d <= far + 0.3f; d += 0.3f)
                    if (Game.Locomotion.FallEdge.Covers(from + way * d)) return false;
                int n = Physics.SphereCastNonAlloc(from, 0.18f, way, ahead8, far, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++)
                {
                    var c = ahead8[i].collider;
                    if (c == null || c.transform.IsChildOf(origin.transform.root)) continue;
                    if (ahead8[i].rigidbody != null && !ahead8[i].rigidbody.isKinematic) continue;   // (light things are pushed)
                    if (goalThing != null && c.transform.IsChildOf(goalThing)) continue;
                    if (c.CompareTag("Enemy")) continue;
                    return false;
                }
                return true;
            }

            // The nearest way to the one wanted that isn't into a wall or a wardrobe.
            private Vector3 Around(Vector3 way, float far, Transform goalThing)
            {
                if (Free(way, Mathf.Min(0.9f, far), goalThing)) return way;
                for (int step = 1; step <= 5; step++)
                    for (int s = 0; s < 2; s++)
                    {
                        float side = s == 0 ? turnSide : -turnSide;
                        var turned = Quaternion.AngleAxis(side * step * 25f, Vector3.up) * way;
                        if (!Free(turned, 0.9f, goalThing)) continue;
                        if (side != turnSide && Time.time < turnSideUntil) continue;
                        if (side != turnSide || Time.time >= turnSideUntil) { turnSide = side; turnSideUntil = Time.time + 1.5f; }
                        return turned;
                    }
                return way;
            }

            private float pushAsideUntil;

            // The way there on the NavMesh, as anyone sees the way round a wall or a table: its next corner and its length.
            private readonly List<Vector3> route = new();
            private Vector3 routeTo;
            private float nextRoute, routeLength;
            private readonly NavMeshPath navPath = new();

            private Vector3 NextCorner(Vector3 target)
            {
                var feet = new Vector3(Head().x, origin.transform.position.y, Head().z);
                if (Time.time >= nextRoute || (routeTo - target).sqrMagnitude > 1f)
                {
                    nextRoute = Time.time + 0.5f;
                    routeTo = target;
                    route.Clear();
                    float best = float.MaxValue;
                    var to = new Vector3(target.x, feet.y, target.z);
                    for (int i = 0; i < NavMesh.GetSettingsCount(); i++)
                    {
                        var filter = new NavMeshQueryFilter { agentTypeID = NavMesh.GetSettingsByIndex(i).agentTypeID, areaMask = NavMesh.AllAreas };
                        if (!NavMesh.SamplePosition(feet, out var a, 1f, filter) || !NavMesh.SamplePosition(to, out var b, 1.5f, filter)) continue;
                        if (!NavMesh.CalculatePath(a.position, b.position, filter, navPath) || navPath.status != NavMeshPathStatus.PathComplete || navPath.corners.Length < 2) continue;
                        float length = 0f;
                        for (int k = 1; k < navPath.corners.Length; k++) length += Flat(navPath.corners[k] - navPath.corners[k - 1]);
                        if (length >= best) continue;
                        best = length;
                        route.Clear();
                        route.AddRange(navPath.corners);
                    }
                    routeLength = route.Count > 0 ? best : Flat(target - feet);
                }
                while (route.Count > 1 && Flat(route[0] - feet) < 0.35f) route.RemoveAt(0);
                return route.Count > 1 ? route[0] : target;
            }

            // No nearer for a while (walking up and down a wall counts as stuck too).
            private Vector3 progressTo;
            private float progressBest, progressAt;

            private bool PersonWalk(Vector3 target, float stop, float dt, string what)
            {
                if (!hasGoal || goalWhat != what)
                {
                    hasGoal = true;
                    goalWhat = what;
                    stuckSince = -1f;
                    teleportsAtGoal = 0;
                    progressTo = target;
                    progressBest = float.MaxValue;
                    progressAt = Time.time;
                }
                goal = target;
                var head = Head();
                var to = target - head;
                to.y = 0f;
                float d = to.magnitude;
                if (d <= stop) { stuckSince = -1f; return true; }
                var corner = NextCorner(target) - head;
                corner.y = 0f;
                if ((progressTo - target).sqrMagnitude > 1f || routeLength < progressBest - 0.3f) { progressTo = target; progressBest = routeLength; progressAt = Time.time; }
                bool noNearer = Time.time - progressAt > 7f;
                if (corner.sqrMagnitude > 0.01f) to = corner.normalized * d;
                var way = Time.time < pushAsideUntil ? Quaternion.AngleAxis(turnSide * 80f, Vector3.up) * (to / d) : Around(to / d, Mathf.Min(corner.magnitude, d - stop + 0.2f), null);
                // The eyes go to where it's going: at the thing when it's near, else down the way, at about chest height.
                if (!lookedNow) Look(d < 2.5f ? target : head + way * 3f + Vector3.down * 0.5f, dt, 220f);
                Stick(way, d - stop < 0.3f ? 0.5f : 1f);
                if (Flat(Head() - lastPos) > 0.25f) { lastPos = Head(); stuckSince = -1f; }
                else if (stuckSince < 0f) stuckSince = Time.time;
                if (noNearer || (stuckSince > 0f && Time.time - stuckSince > 1.6f))
                {
                    stuckSince = -1f;
                    if (noNearer) teleportsAtGoal += 2 - teleportsAtGoal % 3;
                    progressAt = Time.time;
                    int tries = ++teleportsAtGoal;
                    if (tries % 3 != 0) { turnSide = -turnSide; pushAsideUntil = Time.time + 0.8f; return false; }
                    if (tries > 9)
                    {
                        Note($"gave up on '{what}' for 30 s (can't reach it)");
                        giveUp?.Invoke();
                        teleportsAtGoal = 0;
                        hasGoal = false;
                        return false;
                    }
                    Teleport(target, stop);
                    EventShot("stuck_teleport");
                }
                return false;
            }

            // Along the green light, a step ahead of the feet, as anyone follows it; at its end the doorway and the zone.
            private Vector3 AlongPath(Game.Story.GreenPathRun run)
            {
                var last = run.NextGoal(Head());
                var points = run.Path.Points;
                if (Flat(last - run.Path.End) > 0.5f || points.Count < 2) return last;
                int near = 0;
                float best = float.MaxValue;
                for (int i = 0; i < points.Count; i++)
                {
                    float d = Flat(points[i] - Head());
                    if (d <= best) { best = d; near = i; }
                }
                if (best > 0.9f) return points[near];
                float walk = 0f;
                for (int i = near + 1; i < points.Count; i++)
                {
                    walk += Flat(points[i] - points[i - 1]);
                    if (walk > 1.1f) return points[i];
                }
                return last;
            }

            // ---------- hits ----------

            private bool leftNext;
            private int flurry;
            private XRGrabInteractable weapon;

            // One punch (or a swing of what's in the right hand) at a point, once the eyes are on it: mostly jabs, some
            // hooks and uppercuts, a breath after a flurry.
            private bool Strike(Vector3 at, float dt, bool? withLeft = null)
            {
                if (Look(at, dt) > 11f || Time.time < nextPunch || PcControls.Active == null) return false;
                bool armed = rightHand != null && rightHand.hasSelection;
                bool left = withLeft ?? (armed ? Random.value < 0.25f : leftNext);
                if (leftHand != null && leftHand.hasSelection && withLeft == null) left = false;
                leftNext = !left;
                float r = Random.value;
                bool swing = armed && !left;
                sim.hard = r < 0.28f;
                sim.upper = !sim.hard && r < 0.36f;
                if (left) sim.leftPunch = true; else sim.rightPunch = true;
                punches++;
                if (swing) swings++;
                nextPunch = Time.time + (swing ? Random.Range(0.6f, 0.85f) : sim.hard || sim.upper ? Random.Range(0.5f, 0.7f) : Random.Range(0.28f, 0.45f));
                if (++flurry >= 10) { flurry = 0; nextPunch += Random.Range(0.5f, 1.1f); }
                return true;
            }

            // ---------- dodging ----------

            private enum Move { None, Back, Side, Guard, Jump }
            private Move react = Move.None, nowDoing = Move.None;
            private float reactAt = -1f, dodgeUntil = -1f, lastHurtAt = -10f;
            private readonly Dictionary<int, float> judged = new();
            private string bossAct = "";
            private PumpkinBossBrain bossBrain;
            private float dodgeSide = 1f;

            private void React(Move how, float after)
            {
                if (Time.time < dodgeUntil) return;
                react = how;
                reactAt = Time.time + after * Random.Range(0.8f, 1.5f);
            }

            // Sees a blow coming (two times in three) and does something about it, a moment later.
            private void Watch()
            {
                if (react != Move.None || Time.time < dodgeUntil) return;
                foreach (var f in foes)
                {
                    if (f.brain == null || f.hits == null) continue;
                    float d = Flat(f.hits.BodyCenter - Head()) - f.half;
                    string doing = f.brain.Doing;
                    bool threat = (doing == "Prepare" && d < 2.2f) || (doing == "Special" && d < 3.5f);
                    if (!threat) continue;
                    int id = f.hits.GetInstanceID();
                    if (judged.TryGetValue(id, out float was) && Time.time - was < 1.6f) continue;
                    judged[id] = Time.time;
                    if (Random.value > 0.66f) continue;
                    float r = Random.value;
                    // (A third of the time the answer is a punch: a hit stops most wind-ups.)
                    if (r < 0.35f) React(Move.Back, 0.28f);
                    else if (r < 0.5f) React(Move.Side, 0.28f);
                    else if (r < 0.68f) React(Move.Guard, 0.28f);
                    return;
                }
                if (state != "BOSS") return;
                if (bossBrain == null) bossBrain = Object.FindAnyObjectByType<PumpkinBossBrain>();
                if (bossBrain == null) return;
                string act = bossBrain.ActNow;
                if (act == bossAct) return;
                bossAct = act;
                if (Random.value > 0.72f) return;
                if (act == "PunchL" || act == "PunchR" || act == "Vomit") React(Random.value < 0.5f ? Move.Guard : Move.Back, 0.3f);
                else if (act == "Slam" || act == "JumpSlam" || act == "Clap") React(Random.value < 0.3f ? Move.Jump : Move.Back, 0.4f);
                else if (act == "Charge" || act == "Cyclone") React(Move.Side, 0.35f);
                else if (act == "Throw") React(Random.value < 0.5f ? Move.Side : Move.Guard, 0.35f);
            }

            private bool Dodging(float dt)
            {
                if (react != Move.None && Time.time >= reactAt)
                {
                    nowDoing = react;
                    react = Move.None;
                    dodges++;
                    dodgeSide = Random.value < 0.5f ? -1f : 1f;
                    bool boss = state == "BOSS";
                    dodgeUntil = Time.time + (nowDoing == Move.Guard ? 0.9f : boss ? 1.1f : 0.5f);
                    if (nowDoing == Move.Jump) sim.jump = true;
                }
                if (Time.time >= dodgeUntil) { if (pose == Pose.Guard) HandsAt(Pose.Rest); return false; }
                var from = Vector3.zero;
                float best = float.MaxValue;
                foreach (var f in foes)
                {
                    if (f.hits == null) continue;
                    float d = Flat(f.hits.BodyCenter - Head()) - f.half;
                    if (d < best) { best = d; from = f.hits.BodyCenter; }
                }
                if (state == "BOSS" && bossBrain != null) from = bossBrain.transform.position + Vector3.up;
                if (from == Vector3.zero) { dodgeUntil = -1f; HandsAt(Pose.Rest); return false; }
                var head = Head();
                var away = Vector3.ProjectOnPlane(head - from, Vector3.up).normalized;
                var side = Vector3.Cross(Vector3.up, away) * dodgeSide;
                if (nowDoing == Move.Guard) HandsAt(Pose.Guard);
                // (Guarding, the eyes stay level enough for the fists to be in front of the face.)
                Look(nowDoing == Move.Guard ? new Vector3(from.x, Mathf.Max(from.y, head.y - 0.4f), from.z) : from, dt);
                var way = nowDoing == Move.Side ? side + away * 0.3f : away + side * 0.35f;
                if (nowDoing == Move.Jump) return true;
                Stick(Around(way.normalized, 0.9f, null), nowDoing == Move.Guard ? 0.35f : 1f);
                return true;
            }

            // ---------- hands on things ----------

            private enum For { Weapon, Candy, Throw, Lift, Mallet }

            private class Reach
            {
                public XRGrabInteractable thing;
                public For what;
                public bool left;
                public float since, pressed = -1f, got = -1f;
                public int tries;
                public Action done;
            }

            private Reach reach;

            private void StartReach(XRGrabInteractable thing, For what, bool left, Action done = null) =>
                reach = new Reach { thing = thing, what = what, left = left, since = Time.time, done = done };

            private void StopReach(string why, float leaveFor)
            {
                if (reach.thing != null) notNow[reach.thing.GetInstanceID()] = Time.time + leaveFor;
                if (why != null) Note($"left {(reach.thing != null ? Clean(reach.thing.name) : "it")}: {why}");
                HandsAt(Pose.Rest);
                sim.leftThrow = sim.rightThrow = false;
                reach = null;
            }

            private bool Reaching(float dt)
            {
                if (reach == null) return false;
                var hand = reach.left ? leftHand : rightHand;
                bool gone = reach.thing == null;
                bool held = !gone && hand != null && hand.hasSelection && reach.thing.isSelected;
                if (gone)
                {
                    if (reach.what == For.Candy && reach.got > 0f) { candiesEaten++; Did("ate a candy"); }
                    StopReach(null, 0f);
                    return false;
                }
                bool calm = reach.what == For.Mallet || reach.what == For.Throw || NearestFoe() > 1.1f;
                if (reach.got < 0f)
                {
                    if (!calm) { StopReach(null, 4f); return false; }
                    if (Time.time - reach.since > 7f) { StopReach("couldn't get hold of it", 60f); return false; }
                    if (held)
                    {
                        reach.got = Time.time;
                        if (reach.what == For.Weapon)
                        {
                            weapon = reach.thing;
                            weaponsTaken++;
                            Note("took " + Clean(weapon.name));
                            Did("took " + Clean(weapon.name));
                            StopReach(null, 0f);
                            pictureAt = Time.unscaledTime + 0.6f;
                            pictureName = "weapon";
                            return true;
                        }
                        if (reach.what == For.Mallet) { StopReach(null, 0f); return true; }
                        return true;
                    }
                    // (A hand still full of something else lets go of it first.)
                    var at = reach.thing.TryGetComponent(out Rigidbody rb) ? rb.worldCenterOfMass : reach.thing.transform.position;
                    float off = Look(at, dt);
                    if (Flat(at - Head()) > 1.5f) PersonWalk(at, 1.4f, dt, "reach for " + Clean(reach.thing.name));
                    else if (off < 4f && Time.time - reach.pressed > 0.9f)
                    {
                        if (reach.tries++ >= 3) { StopReach("the hand didn't take it in 3 tries", 60f); return false; }
                        reach.pressed = Time.time;
                        if (reach.left) sim.leftGrab = true; else sim.rightGrab = true;
                    }
                    return true;
                }
                float holding = Time.time - reach.got;
                switch (reach.what)
                {
                    case For.Candy:
                        HandsAt(Pose.Mouth);
                        if (holding > 2f)
                        {
                            if (held) { if (reach.left) sim.leftGrab = true; else sim.rightGrab = true; }
                            StopReach("holding it at the mouth didn't eat it", 90f);
                        }
                        return true;
                    case For.Lift:
                        // Lifted: the hand comes up with it, it's looked under, then put down.
                        Look(Head() + Camera.main.transform.forward, dt);
                        if (holding < 1.4f) return true;
                        if (held) { if (reach.left) sim.leftGrab = true; else sim.rightGrab = true; }
                        var after = reach.done;
                        StopReach(null, 30f);
                        after?.Invoke();
                        return true;
                    case For.Throw:
                    {
                        if (!held && holding > 0.3f)
                        {
                            thrown++;
                            Did("threw " + Clean(reach.thing.name));
                            StopReach(null, 20f);
                            return true;
                        }
                        Foe to = foes.Where(f => f.hits != null).OrderBy(f => Flat(f.hits.BodyCenter - Head())).FirstOrDefault();
                        if (to == null || holding > 4f)
                        {
                            if (held) { if (reach.left) sim.leftGrab = true; else sim.rightGrab = true; }
                            StopReach(null, 30f);
                            return true;
                        }
                        float off = Look(to.hits.BodyCenter + Vector3.up * 0.1f * Flat(to.hits.BodyCenter - Head()), dt);
                        bool wind = holding < 0.9f || off > 8f;
                        if (reach.left) sim.leftThrow = wind; else sim.rightThrow = wind;
                        return true;
                    }
                }
                StopReach(null, 5f);
                return true;
            }

            private void WatchWeapon()
            {
                if (weapon == null && !ReferenceEquals(weapon, null)) { Note("the weapon is gone (worn out or cleared away)"); weapon = null; }
                else if (weapon != null && !weapon.isSelected) { Note(Clean(weapon.name) + " is out of the hand"); weapon = null; }
            }

            // Something it didn't mean to take (a snowball beside the candy) is put down again.
            private float wrongSince = -1f, nextDrop;

            private void DropWrong()
            {
                if (PlayerLevel.InSpecialStage || Game.Bonus.WhackRound.Running != null) { wrongSince = -1f; return; }
                bool Wrong(NearFarInteractor h) => h != null && h.hasSelection && h.firstInteractableSelected as XRGrabInteractable is { } g && g != weapon && (reach == null || g != reach.thing);
                bool left = Wrong(leftHand), right = Wrong(rightHand);
                if (!left && !right) { wrongSince = -1f; return; }
                if (wrongSince < 0f) wrongSince = Time.time;
                if (Time.time - wrongSince < 0.35f || Time.time < nextDrop) return;
                nextDrop = Time.time + 0.7f;
                Note("put down " + Clean((left ? leftHand : rightHand).firstInteractableSelected.transform.name) + " (taken by mistake)");
                if (left) sim.leftGrab = true; else sim.rightGrab = true;
            }

            private XRGrabInteractable Nearest(List<XRGrabInteractable> from, float within)
            {
                XRGrabInteractable best = null;
                float bestD = within;
                foreach (var g in from)
                {
                    if (g == null || g.isSelected || (notNow.TryGetValue(g.GetInstanceID(), out float until) && Time.time < until)) continue;
                    var at = g.transform.position;
                    if (at.y < origin.transform.position.y - 0.3f || at.y > Head().y + 0.6f) continue;
                    float d = Flat(at - Head());
                    if (d < bestD) { bestD = d; best = g; }
                }
                return best;
            }

            // ---------- what it does, in a player's order ----------

            private float nextCandy, nextThrow, nextWeapon;

            private void PersonAct(float dt)
            {
                lookedNow = false;
                giveUp = null;
                if (Down() || Camera.main == null || PcControls.Active == null)
                {
                    react = Move.None;
                    dodgeUntil = -1f;
                    if (reach != null) StopReach(null, 5f);
                    HandsAt(Pose.Rest);
                    return;
                }
                var here = Head();
                walked += Mathf.Min(0.5f, Flat(here - lastHead));
                lastHead = here;
                LookRound();
                WatchWeapon();
                DropWrong();
                float inState = Time.time - stateSince;
                bool special = PlayerLevel.InSpecialStage;
                Watch();
                if (Dodging(dt)) return;
                if (HumanBonus(dt)) return;
                if (Reaching(dt)) return;
                float near = NearestFoe();
                PlayerBoosts.TryGetHealthAndCap(out float health, out float cap);
                // Hurt, with a breather: a candy.
                if (!special && health < cap * 0.75f && near > 2f && Time.time > nextCandy && Eat(health < cap * 0.4f ? 4.5f : 3f)) return;
                if (state == "BOSS" && inState > 2f && BossFight(dt)) return;
                if (inState > 1f && Fight(dt, 2.5f)) return;
                if (!special && weapon == null && near > 2.5f && Time.time > nextWeapon && rightHand != null && !rightHand.hasSelection)
                {
                    var w = Nearest(weapons, 3.5f);
                    if (w != null) { nextWeapon = Time.time + 8f; StartReach(w, For.Weapon, false); return; }
                }
                if (!special && near > 2f && near < 7f && Time.time > nextThrow && leftHand != null && !leftHand.hasSelection)
                {
                    var t = Nearest(throwables, 1.8f);
                    if (t != null) { nextThrow = Time.time + Random.Range(10f, 18f); StartReach(t, For.Throw, true); return; }
                }
                if (TryStageThing(dt, inState)) return;
                if (inState > 1f && Fight(dt, 14f)) return;
                if (!special && near > 5f && Time.time > nextCandy && candiesEaten < 4 + room * 3 && Eat(3.5f)) return;
                if (inState > 2f && TryPickups(dt)) return;
                hasGoal = false;
                goalWhat = null;
                Wait(dt);
            }

            private Vector3 lastHead;

            private bool Eat(float within)
            {
                if (leftHand == null || leftHand.hasSelection) return false;
                var c = Nearest(candies, within);
                if (c == null) { nextCandy = Time.time + 1f; return false; }
                nextCandy = Time.time + 1.5f;
                StartReach(c, For.Candy, true);
                return true;
            }

            // Nothing to do: it looks about.
            private float lookAboutUntil;
            private Vector3 lookAbout;

            private void Wait(float dt)
            {
                if (Time.time > lookAboutUntil)
                {
                    lookAboutUntil = Time.time + Random.Range(1.5f, 3f);
                    lookAbout = Quaternion.AngleAxis(Random.Range(-70f, 70f), Vector3.up) * Vector3.ProjectOnPlane(Camera.main.transform.forward, Vector3.up).normalized;
                }
                Look(Head() + lookAbout * 3f + Vector3.down * 0.35f, dt, 90f);
            }

            private int foeId;
            private float foeSince, foeSeen, strafe = 1f, nextStrafe;

            private bool Fight(float dt, float within)
            {
                Foe best = null;
                float bestScore = float.MaxValue, bestD = 0f;
                var head = Head();
                var ahead = Vector3.ProjectOnPlane(Camera.main.transform.forward, Vector3.up);
                foreach (var f in foes)
                {
                    if (f.hits == null || f.hits.IsDead) continue;
                    var to = f.hits.BodyCenter - head;
                    float d = Flat(to) - f.half;
                    if (d + f.half > within) continue;
                    // The nearest, those in view first, and no hopping from one to the next.
                    float score = d + Vector3.Angle(ahead, new Vector3(to.x, 0f, to.z)) / 90f + Mathf.Max(0f, to.y - 0.6f) * 2f - (f.hits.GetInstanceID() == foeId ? 0.7f : 0f);
                    if (f.brain != null && f.brain.IsPlayingDead) score += 3f;
                    if (score < bestScore) { bestScore = score; best = f; bestD = d; }
                }
                if (best == null) return false;
                int id = best.hits.GetInstanceID();
                if (id != foeId || Time.time - foeSeen > 2f) { foeId = id; foeSince = Time.time; }
                foeSeen = Time.time;
                if (Time.time - foeSince > 45f)
                {
                    giveUpUntil[id] = Time.time + 30f;
                    Note($"gave up on '{Clean(best.hits.name)}' for 30 s (45 s on it, health {(HealthOf(best.hits.gameObject)?.Value ?? -1f):F0}, {(best.brain != null ? best.brain.Doing : "no brain")}, {bestD:F1} m, {best.hits.BodyCenter.y - origin.transform.position.y:F1} m up)");
                    EventShot("gave_up");
                    foeId = 0;
                    foes.Remove(best);
                    return false;
                }
                giveUp = () => giveUpUntil[id] = Time.time + 30f;
                Hit(best.hits.BodyCenter, bestD, dt, "fight " + Clean(best.hits.name));
                return true;
            }

            // Up to it, on it, round it: a target Gap metres from the body's edge.
            private void Hit(Vector3 at, float gap, float dt, string what)
            {
                var head = Head();
                var to = Vector3.ProjectOnPlane(at - head, Vector3.up);
                Look(at, dt);
                if (gap > 0.62f) PersonWalk(at, Mathf.Max(0.05f, to.magnitude - gap + 0.55f), dt, what);
                else
                {
                    stuckSince = -1f;
                    hasGoal = true;
                    goalWhat = what;
                    if (Time.time > nextStrafe) { nextStrafe = Time.time + Random.Range(0.8f, 2f); strafe = Random.Range(-1f, 1f); }
                    var side = Vector3.Cross(Vector3.up, to.normalized) * strafe;
                    var way = gap < 0.25f ? -to.normalized + side * 0.4f : side;
                    Stick(Around(way.normalized, 0.6f, null), gap < 0.25f ? 0.6f : Mathf.Abs(strafe) * 0.35f);
                }
                if (gap < 0.95f && Strike(at, dt)) Did("hit at " + what);
            }

            private float nextBossNote;

            private bool BossFight(float dt)
            {
                EnemyHitDamage boss = null;
                foreach (var e in bossHits != null && !bossHits.IsDead ? new[] { bossHits } : Object.FindObjectsByType<EnemyHitDamage>(FindObjectsSortMode.None))
                    if (!e.IsDead && Clean(e.name).StartsWith("pumpkin_boss_Z")) { boss = e; break; }
                bossHits = boss;
                if (boss == null) return false;
                // A bug right on it first, now and then.
                if (NearestFoe() < 0.9f && punches % 3 == 0 && Fight(dt, 1.8f)) return true;
                var head = Head();
                var at = boss.BodyCenter;
                float best = float.MaxValue;
                foreach (var c in boss.GetComponentsInChildren<Collider>())
                {
                    if (!c.enabled || c.isTrigger || HitZone.ShareOf(c) < 0.99f) continue;
                    var near = c.bounds.ClosestPoint(head + Vector3.down * 0.25f);
                    float d = (near - head).sqrMagnitude;
                    if (d < best) { best = d; at = Vector3.Lerp(near, c.bounds.center, 0.35f); }
                }
                Hit(at, Flat(at - head) - 0.15f, dt, "the boss");
                if (Time.time > nextBossNote)
                {
                    nextBossNote = Time.time + 30f;
                    PlayerBoosts.TryGetHealth(out float mine);
                    Note($"the boss has {(HealthOf(boss.gameObject)?.Value ?? -1f):F0} health left, the player {mine:F0}");
                }
                return true;
            }

            private EnemyHitDamage bossHits;

            // A thing of the stage it hits: a pumpkin, a barrel, a chest.
            private void PersonHit(Vector3 at, float dt, string what)
            {
                if (Strike(at, dt)) Did("hit at " + what);
            }

            // A magic hat, taken in the hand and lifted; three misses: lifted as the plain bot does, and said.
            private readonly Dictionary<int, int> hatTries = new();

            private void PersonLift(GameObject hat, float dt)
            {
                int id = hat.GetInstanceID();
                hatTries.TryGetValue(id, out int tries);
                var grab = hat.GetComponentInChildren<XRGrabInteractable>();
                if (grab != null && tries < 3)
                {
                    if (!PersonWalk(hat.transform.position, 1f, dt, "lift " + Clean(hat.name))) return;
                    if (Time.time < nextPunch) return;
                    hatTries[id] = tries + 1;
                    notNow.Remove(grab.GetInstanceID());
                    StartReach(grab, For.Lift, true, () => { liftedHats.Add(id); lifts++; Note("lifted " + Clean(hat != null ? hat.name : "a hat") + " by hand"); Did("lifted a hat"); });
                    EventShot("hats");
                    return;
                }
                if (!PersonWalk(hat.transform.position, 0.7f, dt, "lift " + Clean(hat.name))) return;
                hat.transform.position += Vector3.up * 1.5f;
                Physics.SyncTransforms();
                liftedHats.Add(id);
                lifts++;
                Note("NOT BY HAND: moved " + Clean(hat.name) + " up (the hand couldn't take it)");
            }

            // ---------- the bonus rounds ----------

            private Game.Bonus.PaintHands paintHands;
            private Game.Bonus.PaintBucket[] buckets = Array.Empty<Game.Bonus.PaintBucket>();
            private float nextBuckets;

            private bool HumanBonus(float dt)
            {
                var whack = Game.Bonus.WhackRound.Running;
                if (whack != null && !whack.Finished && whack.Hammers != null && whack.Hammers.Count > 0) return Whack(whack, dt);
                foreach (var pb in PaintRounds())
                {
                    if (pb == null || pb.Finished) continue;
                    var hands = typeof(Game.Bonus.PaintBeesRound).GetField("hands", Any)?.GetValue(pb) as Game.Bonus.PaintHands;
                    if (hands == null) return false;
                    Game.Bonus.PaintBee next = null;
                    float best = 2.2f;
                    foreach (var b in Object.FindObjectsByType<Game.Bonus.PaintBee>(FindObjectsSortMode.None))
                    {
                        float d = (b.transform.position - Head()).magnitude;
                        if (b.Leaving || d > best) continue;
                        best = d;
                        next = b;
                    }
                    if (next == null) { if (Flat(pb.transform.position - Head()) > 0.5f) PersonWalk(pb.transform.position, 0.3f, dt, "the ring"); else Look(Head() + pb.Looking * 3f, dt, 120f); return true; }
                    PaintHit(hands, next.Colour, next.transform.position, dt);
                    return true;
                }
                return false;
            }

            private Game.Bonus.PaintBeesRound[] paintRounds = Array.Empty<Game.Bonus.PaintBeesRound>();
            private float nextRounds;

            private Game.Bonus.PaintBeesRound[] PaintRounds()
            {
                if (Time.time < nextRounds) return paintRounds;
                nextRounds = Time.time + 0.5f;
                return paintRounds = Object.FindObjectsByType<Game.Bonus.PaintBeesRound>(FindObjectsSortMode.None);
            }

            // A hand of the right colour (dipped in its bucket first) at a target.
            private void PaintHit(Game.Bonus.PaintHands hands, int colour, Vector3 at, float dt)
            {
                Game.Bonus.PaintHands.Hand with = null;
                foreach (var h in hands.Hands) if (colour < 0 ? h.colour >= 0 : h.colour == colour) with = h;
                if (with != null)
                {
                    float d = Flat(at - Head());
                    if (d > 0.95f && Game.Adventure.Encounter.Current != null) { Look(at, dt); PersonWalk(at, 0.85f, dt, "a slime"); }
                    if ((at - Head()).magnitude < 1.5f) PersonHitWith(at, dt, with.fist.IsLeftHand);
                    else Look(at, dt);
                    return;
                }
                if (Time.time > nextBuckets) { nextBuckets = Time.time + 1f; buckets = Object.FindObjectsByType<Game.Bonus.PaintBucket>(FindObjectsSortMode.None); }
                var bucket = buckets.Where(b => b != null && (colour < 0 || b.Colour == colour)).OrderBy(b => Flat(b.PaintMiddle - Head())).FirstOrDefault();
                if (bucket == null) { Look(at, dt); return; }
                Look(bucket.PaintMiddle, dt);
                if (Flat(bucket.PaintMiddle - Head()) > 0.9f) PersonWalk(bucket.PaintMiddle, 0.75f, dt, "the paint");
                else PersonHitWith(bucket.PaintMiddle, dt, bucket.Colour % 2 == 0);
            }

            private void PersonHitWith(Vector3 at, float dt, bool left)
            {
                if (Strike(at, dt, left)) Did("hit with paint");
            }

            private bool Whack(Game.Bonus.WhackRound round, float dt)
            {
                foreach (var h in round.Hammers)
                {
                    if (h == null || h.Held) continue;
                    if (reach != null) return Reaching(dt);
                    bool left = leftHand != null && !leftHand.hasSelection;
                    if (!left && rightHand != null && rightHand.hasSelection)
                    {
                        // Both hands full of something else: put it down.
                        sim.rightGrab = Time.time > nextPunch;
                        if (sim.rightGrab) { nextPunch = Time.time + 0.8f; weapon = null; }
                        return true;
                    }
                    notNow.Remove(h.Grab.GetInstanceID());
                    StartReach(h.Grab, For.Mallet, left);
                    return true;
                }
                if (round.Machine == null) return false;
                var head = Head();
                Game.Bonus.WhackHead best = null;
                float bestD = float.MaxValue;
                foreach (var w in round.Machine.Heads)
                {
                    if (!w.Whackable || w.Current == Game.Bonus.WhackHead.Kind.Skull) continue;
                    float d = (w.Top - head).magnitude;
                    if (d < bestD) { bestD = d; best = w; }
                }
                var middle = Vector3.zero;
                foreach (var w in round.Machine.Heads) middle += w.Top;
                middle /= Mathf.Max(1, round.Machine.Heads.Length);
                if (Flat(middle - head) > 1.05f) PersonWalk(middle, 0.95f, dt, "the machine");
                if (best == null) { Look(middle, dt, 160f); return true; }
                if (Look(best.Top, dt) < 9f && Time.time >= nextPunch)
                {
                    bool left = Vector3.Dot(best.Top - head, Camera.main.transform.right) < 0f ? Random.value < 0.8f : Random.value < 0.2f;
                    if (left) sim.leftPunch = true; else sim.rightPunch = true;
                    punches++;
                    nextPunch = Time.time + Random.Range(0.35f, 0.5f);
                    Did("swung a mallet");
                }
                return true;
            }

            // ---------- the report ----------

            private void PersonReport(System.Text.StringBuilder sb)
            {
                sb.AppendLine("## Played like a person");
                sb.AppendLine();
                sb.AppendLine("Real fists, real health: it reacts late, misses, gets hurt and dies. " +
                              (helped > 0 ? $"**After {RealGameOvers} game overs it was kept alive ({helped} times).**" : "Never kept alive."));
                sb.AppendLine();
                sb.AppendLine($"- {punches} punches and swings ({swings} with a weapon), {landed} punches landed; {dodges} dodges or guards ({guards} shields raised).");
                sb.AppendLine($"- Hurt {hurtTotal:F0} in all, healed {healTotal:F0}; {deaths} times down, {gameOvers} game overs.");
                sb.AppendLine($"- {candiesEaten} candies eaten, {weaponsTaken} weapons taken, {thrown} things thrown, {pointsSpent} level points spent.");
                foreach (var l in lifeStory) sb.AppendLine("- " + l);
                sb.AppendLine();
                foreach (var kv in hurtIn.OrderByDescending(k => k.Value).Take(12)) sb.AppendLine($"- hurt {kv.Value:F0} in `{kv.Key}`");
                sb.AppendLine();
            }
        }
    }
}
