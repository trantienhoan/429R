using System.Collections.Generic;
using Game.Combat;
using Game.Enemies;
using Game.Leveling;
using Game.Saving;
using UnityEngine;

namespace Game.Steam
{
    /// <summary>
    /// The Steam achievements and stats (user, 2026-12-15: "the goal is that we can track the Player's gameplay,
    /// behaviours, where they drop the game, what they do a lot"). It only listens to the game's events and calls
    /// Steam Achievements' Unlock / Add To Stat / Raise Stat: it never changes the game. Steam's global achievement
    /// percentages then show how far players get (the ROOM_* steps) and what they do; the stats add up their behaviour
    /// (kills by fist, weapon, throw...; things broken; deaths).
    ///
    /// The names below are the API names to create on Steamworks (App Admin > Stats &amp; Achievements), all INT stats
    /// set by the client; the table to copy is in Exports/Achievements. A name not on Steamworks yet only logs one
    /// warning. Nothing happens on Quest, in the demo, or with Steam closed; in the Editor with Steam closed each
    /// achievement logs "[Achievements] Would unlock ..." once, for testing.
    /// </summary>
    public static class Achievements
    {
        // ---- Achievement API names ----

        // Where players get to (the funnel: each checkpoint reached).
        public const string RoomStorage = "ROOM_STORAGE", RoomBedroom = "ROOM_BEDROOM", RoomLivingRoom = "ROOM_LIVINGROOM",
            RoomPlayroom = "ROOM_PLAYROOM", ReachRooftop = "REACH_ROOFTOP", BossFight = "BOSS_FIGHT",
            BeatTheBoss = "BEAT_THE_BOSS", TheWholeSeed = "THE_WHOLE_SEED", BossAgain3 = "BOSS_AGAIN_3",
            FoundShortcut = "FOUND_SHORTCUT";

        // Gates and their bonus stages.
        public const string Gate1 = "GATE_CAULDRON", Gate2 = "GATE_BOXING", Gate3 = "GATE_VALLEY", AllGates = "ALL_GATES",
            SlimesHard = "SLIMES_HARD", SnowmanBridge = "SNOWMAN_BRIDGE", BowlingAll = "BOWLING_ALL";

        // House bonus rounds.
        public const string TotemTop = "TOTEM_TOP", Knockout = "KNOCKOUT", WhackPro = "WHACK_PRO", RoadRunner = "ROAD_RUNNER";

        // Fighting.
        public const string Enemies100 = "ENEMIES_100", Enemies1000 = "ENEMIES_1000", FistKills100 = "FIST_KILLS_100",
            WeaponKills100 = "WEAPON_KILLS_100", ThrowKill = "THROW_KILL", ArrowKill = "ARROW_KILL",
            FairyPower = "FAIRY_POWER", HotHandsOn = "HOT_HANDS", SlapOff = "SLAP_OFF", BugBosses = "BUG_BOSSES",
            NoSweat = "NO_SWEAT", Slimes100 = "SLIMES_100", Heads100 = "HEADS_100";

        // Bugs smashed, by count (the last one is the "keep counting" one: Steam needs an end number).
        public const string Bugs500 = "BUGS_500", Bugs1000 = "BUGS_1000", Bugs2000 = "BUGS_2000", Bugs3000 = "BUGS_3000",
            Bugs10000 = "BUGS_10000";

        // Breaking things (the first by each way, then a hundred).
        public const string FirstBreak = "FIRST_BREAK", BreakThrow = "BREAK_THROW", BreakSmash = "BREAK_SMASH",
            BreakPunch = "BREAK_PUNCH", Break100 = "BREAK_100";

        // Growing stronger.
        public const string Level10 = "LEVEL_10", Level21 = "LEVEL_21", LevelUpGesture = "LEVEL_UP_GESTURE",
            FullArmor = "FULL_ARMOR", Legendary = "LEGENDARY", SweetTooth = "SWEET_TOOTH";

        // Fun and secrets.
        public const string FirstDeath = "FIRST_DEATH", SecretRoom = "SECRET_ROOM", Puzzle = "PUZZLE";

        // Picture Perfect 2 (user, 2026-12-16: "Add 1 more achievement when finish the big one also"): the big frame's
        // picture puzzle (Picture_Hang_8) finished.
        public const string PuzzleBig = "PUZZLE_BIG";

        // A secret (user, 2026-12-16: "breaking the tutorial head with a chair? 'You know something'"): the start
        // pumpkin's killing blow is one of the tutorial table set's chairs, swung or just thrown by the player.
        public const string TutorialChair = "TUTORIAL_CHAIR";

        // ---- Stat API names (all INT) ----

        public const string StatEnemies = "ENEMIES_KILLED", StatKillsFist = "KILLS_FIST", StatKillsWeapon = "KILLS_WEAPON",
            StatKillsThrown = "KILLS_THROWN", StatKillsArrow = "KILLS_ARROW", StatKillsBlast = "KILLS_BLAST",
            StatKillsBeam = "KILLS_BEAM", StatMiniBosses = "MINI_BOSSES_KILLED", StatMiniSpider = "MINI_SPIDER",
            StatMiniRoach = "MINI_ROACH", StatMiniBee = "MINI_BEE", StatBroken = "THINGS_BROKEN",
            StatBreaksThrown = "BREAKS_THROWN", StatBreaksWeapon = "BREAKS_WEAPON", StatBreaksFist = "BREAKS_FIST",
            StatWeaponsWornOut = "WEAPONS_WORN_OUT", StatThrows = "THROWS", StatDeaths = "DEATHS",
            StatRunnerCatches = "RUNNER_CATCHES", StatDamageTaken = "DAMAGE_TAKEN", StatCandies = "CANDIES_EATEN",
            StatGatesWon = "GATES_WON", StatBossWins = "BOSS_WINS", StatBestLevel = "BEST_LEVEL",
            StatBestWhack = "BEST_WHACK", StatBestRunMetres = "BEST_RUN_METRES", StatBugs = "BUGS_SMASHED",
            StatSlimes = "SLIMES_KILLED", StatHeads = "HEADS_KILLED";

        // ---- Targets (change here) ----

        private const int EnemiesFew = 100, EnemiesMany = 1000, FistKillsTarget = 100, WeaponKillsTarget = 100,
            BreaksTarget = 100, CandiesTarget = 500, BossWinsTarget = 3, WhackTarget = 50, RunMetresTarget = 500,
            LevelFew = 10, LevelMax = 21;

        // Slimes (user, 2026-12-15: "killing 100 slimes"): on Steamworks give SLIMES_100 the Progress Stat SLIMES_KILLED,
        // 0 to Slimes Target, so its page shows the count; Steam's progress popup every Slimes Show Every on the way.
        private const int SlimesTarget = 100, SlimesShowEvery = 25;

        // Heads (user, 2026-12-15: "killing 100 pumpkins", then "use the word Head instead of pumpkin or snowball": the
        // Christmas theme can show a pumpkin as a snowball): on Steamworks give HEADS_100 the Progress Stat HEADS_KILLED,
        // 0 to Heads Target; Steam's progress popup every Heads Show Every on the way.
        private const int HeadsTarget = 100, HeadsShowEvery = 25;

        // Bugs smashed (user, 2026-12-15: "count number of bugs smashed", then "1000, 2000, 3000 bugs and 1 for keep
        // counting"): each achievement at its count. On Steamworks give each the Progress Stat BUGS_SMASHED, 0 to its
        // count, so its page shows the count (e.g. 1213 / 2000); change a count here and there together. Steam's
        // progress popup for the next one shows every Bugs Show Every bugs, every Bugs Show Every Later from Bugs Later.
        private static readonly (int count, string id)[] BugTiers =
        {
            (500, Bugs500), (1000, Bugs1000), (2000, Bugs2000), (3000, Bugs3000), (10000, Bugs10000),
        };
        private const int BugsShowEvery = 100, BugsShowEveryLater = 500, BugsLater = 1000;

        // The checkpoints in game order and the step each one is (GAMESTAGES' Set Checkpoint names).
        private static readonly (string checkpoint, string id)[] Funnel =
        {
            ("CP Bedroom", RoomStorage), // (the Storage room: the bedroom's small room)
            ("CP 2.5 - BR", RoomBedroom),
            ("CP LivingRoom", RoomLivingRoom),
            ("CP Scale LR", RoomPlayroom),
            ("CP Rooftop", ReachRooftop),
            ("CP Boss", BossFight),
        };

        private static readonly HashSet<string> given = new();
        private static readonly Dictionary<string, int> localStats = new();
        private static readonly Dictionary<SpiderBrain, bool> bossHurt = new();
        // When the last no-loss death (the back road runner's catch) came: its emptied health bar is not damage.
        private static float noLossDeathAt = -99f;
        private static readonly List<SpiderBrain> bossKeys = new();
        private static bool hooked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            given.Clear();
            localStats.Clear();
            bossHurt.Clear();
            noLossDeathAt = -99f;
            hooked = false;
        }

        // After Subsystem Registration (where the game's scripts clear their static events) and before the save is read.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Hook()
        {
            if (hooked || DemoBuild.IsDemo) return;
            hooked = true;

            EnemyHitDamage.Died += OnDied;
            FatPumpkin.Broke += _ => OnHeadGone();
            SpiderBrain.Started += OnBugStarted;
            PlayerEvents.Hurt += OnHurt;
            PlayerBoosts.HealthSet += change => { if (change < -0.01f) OnHurt(-change); };
            PlayerEvents.Died += OnPlayerDied;
            PlayerEvents.Thrown += (_, _) => { if (!Dreamland.DreamSession.IsAway) Count(StatThrows); }; // (toys thrown in Dreamland aren't weapons)
            PlayerEvents.Milestone += OnMilestone;

            Checkpoints.Reached += OnCheckpoint;
            SaveManager.SlotChosen += _ => CatchUp();
            Story.StorySeed.WholeSeedTaken += _ => Give(TheWholeSeed);

            Bonus.ShootingSlimesStage.Ended += (stage, _) => { if (stage != null && stage.Hard) Give(SlimesHard); };
            Bonus.SparringRound.KnockOut += _ => Give(Knockout);
            Bonus.DarumaStage.Ended += (stage, won) => { if (won && stage != null && stage.BackWhenDone) Give(SnowmanBridge); };
            WhackScores.Changed += CheckWhack;
            Runner.RunnerScores.Changed += CheckRunner;

            HotHands.Changed += on => { if (on) Give(HotHandsOn); };
            PlayerLevel.LeveledUp += CheckLevel;
            PlayerLevel.CandyEaten += _ => CountTo(StatCandies, CandiesTarget, SweetTooth);
            LevelUpMenu.Opened += () => Give(LevelUpGesture);
            KnightArmor.Equipped += _ => CheckArmor();
            Shopping.Shop.AnyPurchased += (shop, item, _, _) =>
            {
                if (shop != null && item != null && shop.IsLegendaryOffer && shop.CurrentSpecial != null &&
                    shop.CurrentSpecial.item == item) Give(Legendary);
            };

            var runner = new GameObject("Achievements") { hideFlags = HideFlags.HideAndDontSave };
            Object.DontDestroyOnLoad(runner);
            runner.AddComponent<StageWatcher>();
        }

        // ---- Giving ----

        /// <summary>Unlocks an achievement (once a session is enough: Steam keeps it).</summary>
        public static void Give(string id)
        {
            if (string.IsNullOrEmpty(id) || Bonus.Practice.Refuse("achievement") || !given.Add(id)) return;
            if (SteamAchievements.IsAvailable) SteamAchievements.Unlock(id);
            else if (Application.isEditor) Debug.Log($"[Achievements] Would unlock {id} (Steam off).");
        }

        private static bool Has(string id) => given.Contains(id) || SteamAchievements.IsUnlocked(id);

        // Adds to a stat; returns its value now (Steam's, or this session's count with Steam off).
        private static int Count(string stat, int amount = 1)
        {
            if (Bonus.Practice.Refuse("stat")) return Stat(stat);
            localStats.TryGetValue(stat, out int local);
            localStats[stat] = local + amount;
            if (!SteamAchievements.IsAvailable) return local + amount;
            SteamAchievements.AddToStat(stat, amount);
            return SteamAchievements.GetStat(stat);
        }

        private static void CountTo(string stat, int target, string id)
        {
            if (Count(stat) >= target) Give(id);
        }

        private static void Best(string stat, int value)
        {
            if (Bonus.Practice.On) return;
            if (SteamAchievements.IsAvailable) SteamAchievements.RaiseStat(stat, value);
        }

        // ---- Kills and breaks ----

        private static void OnDied(EnemyHitDamage e)
        {
            if (e == null) return;
            if (e.LastHitByPlayer && IsStartPumpkin(e) && IsChair(e.LastHitBody)) Give(TutorialChair);
            // A head is an enemy even where it's ticked as Furniture (the hide-and-seek pumpkins): a kill, not a break.
            bool head = IsHead(e);
            if (e.IsFurniture && !head)
            {
                // A candy is furniture too (its health), but it's eaten, not broken: a fast hand on it lands as a punch.
                if (!IsCandy(e)) OnBroke(e);
                return;
            }
            if (head ? !e.KilledByPlayer && !e.LastHitByPlayer : !e.CountsAsKill || !e.KilledByPlayer) return;

            CountEnemy();
            switch (e.LastHitSource)
            {
                case EnemyHitDamage.HitSource.Fist: CountTo(StatKillsFist, FistKillsTarget, FistKills100); break;
                case EnemyHitDamage.HitSource.Weapon: CountTo(StatKillsWeapon, WeaponKillsTarget, WeaponKills100); break;
                case EnemyHitDamage.HitSource.Thrown: Count(StatKillsThrown); Give(ThrowKill); break;
                case EnemyHitDamage.HitSource.Arrow: Count(StatKillsArrow); Give(ArrowKill); break;
                case EnemyHitDamage.HitSource.Blast: Count(StatKillsBlast); break;
                case EnemyHitDamage.HitSource.FairyBeam: Count(StatKillsBeam); Give(FairyPower); break;
            }
            if (head)
            {
                CountShown(StatHeads, HeadsTarget, Heads100, HeadsShowEvery);
                return;
            }

            var brain = e.GetComponent<SpiderBrain>();
            if (brain == null) brain = e.GetComponentInParent<SpiderBrain>();
            string kind = brain != null ? brain.KindTag ?? "" : "";
            if (IsSlime(e, kind)) CountShown(StatSlimes, SlimesTarget, Slimes100, SlimesShowEvery);
            else if (brain != null) OnBugSmashed();
            if (brain == null || !brain.IsBoss) return;
            Count(StatMiniBosses);
            if (kind.Contains("Spider")) Count(StatMiniSpider);
            else if (kind.Contains("Cockroach")) Count(StatMiniRoach);
            else if (kind.Contains("Bee")) Count(StatMiniBee);
            if (Stat(StatMiniSpider) > 0 && Stat(StatMiniRoach) > 0 && Stat(StatMiniBee) > 0) Give(BugBosses);
            // No Sweat: the player lost no health from the moment this mini boss came in until it died.
            if (bossHurt.TryGetValue(brain, out bool hurt) && !hurt) Give(NoSweat);
            bossHurt.Remove(brain);
        }

        // A bug the player killed, any way: a spider, cockroach, bee or flea, small to mini boss, snow bugs too (the bug
        // brains that aren't slimes: the hit splash's rule for a bug).
        private static void OnBugSmashed()
        {
            int bugs = Count(StatBugs);
            string next = null;
            int nextCount = 0;
            foreach (var (count, id) in BugTiers)
            {
                if (bugs >= count) Give(id);
                else if (next == null)
                {
                    next = id;
                    nextCount = count;
                }
                if (bugs == count) return; // just unlocked: its own popup, not a progress one as well
            }
            if (next == null) return;
            if (bugs % (bugs < BugsLater ? BugsShowEvery : BugsShowEveryLater) != 0) return;
            Progress(next, bugs, nextCount);
        }

        // A head: a pumpkin (or the snowball the Christmas theme shows instead: the theme swaps only looks, the names stay)
        // that gives EXP, so not a music box, chest, bag or tree pumpkin; and not a bug (the PumpkinButt mini bosses).
        private static bool IsHead(EnemyHitDamage e) =>
            e.Exp >= 1 && IsPumpkinName(e.name) && e.GetComponentInParent<SpiderBrain>(true) == null;

        // The tutorial's first pumpkin (StartGamePumpkin: its body pumpkin_Start).
        private static bool IsStartPumpkin(EnemyHitDamage e)
        {
            for (var t = e.transform; t != null; t = t.parent)
                if (t.name.StartsWith("StartGamePumpkin")) return true;
            return false;
        }

        // A chair (the tutorial table set's Livingroom_Chair, or any other chair).
        private static bool IsChair(Rigidbody body) =>
            body != null && body.name.IndexOf("chair", System.StringComparison.OrdinalIgnoreCase) >= 0;

        private static bool IsPumpkinName(string name) =>
            name != null && name.IndexOf("pumpkin", System.StringComparison.OrdinalIgnoreCase) >= 0;

        private static void CountEnemy()
        {
            int all = Count(StatEnemies);
            if (all >= EnemiesFew) Give(Enemies100);
            if (all >= EnemiesMany) Give(Enemies1000);
        }

        // A head that died outside Enemy Hit Damage: a fat pumpkin burst, or a PlayMaker-only pumpkin (Head Watch).
        private static void OnHeadGone()
        {
            CountEnemy();
            CountShown(StatHeads, HeadsTarget, Heads100, HeadsShowEvery);
        }

        // The pumpkins that live only in PlayMaker (Pumpkin_3/5/7-10, the Bad pumpkins: a Health FSM with a "health"
        // float, no Enemy Hit Damage) get this from the Stage Watcher. Destroyed with its health run out = a head
        // killed; destroyed with health left (its room cleared, the game stopped) = not.
        private sealed class HeadWatch : MonoBehaviour
        {
            internal HutongGames.PlayMaker.FsmFloat health;

            private void OnDestroy()
            {
                if (health != null && health.Value <= 0f && hooked) OnHeadGone();
            }
        }

        private static void WatchPlayMakerHeads()
        {
            var list = HutongGames.PlayMaker.Fsm.FsmList;
            for (int i = 0; i < list.Count; i++)
            {
                var fsm = list[i];
                if (fsm == null || fsm.Name != "Health") continue;
                var go = fsm.GameObject;
                if (go == null || !IsPumpkinName(go.name) || go.TryGetComponent<HeadWatch>(out _)) continue;
                if (go.GetComponentInChildren<EnemyHitDamage>(true) != null || go.GetComponentInParent<EnemyHitDamage>(true) != null ||
                    go.GetComponentInParent<SpiderBrain>(true) != null) continue;
                var health = fsm.Variables.FindFsmFloat("health");
                if (health == null) continue;
                go.AddComponent<HeadWatch>().health = health;
            }
        }

        // A slime the player killed: a PlayGround slime (a Spider Brain of kind Slime), a flying slime (Slime Bomber: the
        // Shooting Slimes' and the pot divers; Rainbow Slime: the ghost slimes too), a giant slime.
        private static bool IsSlime(EnemyHitDamage e, string kind) =>
            kind.Contains("Slime") || e.GetComponentInParent<SlimeBomber>() != null ||
            e.GetComponentInParent<RainbowSlime>() != null || e.GetComponentInParent<Bonus.GiantSlime>() != null ||
            e.GetComponentInChildren<FlyingSlime>() != null;

        // Adds one to a stat that an achievement shows the progress of: unlocks it at Target, else shows Steam's progress
        // popup every Every.
        private static void CountShown(string stat, int target, string id, int every)
        {
            int n = Count(stat);
            if (n >= target) Give(id);
            else if (n % every == 0) Progress(id, n, target);
        }

        private static void Progress(string id, int n, int target)
        {
            if (SteamAchievements.IsAvailable) SteamAchievements.ShowProgress(id, n, target);
            else if (Application.isEditor) Debug.Log($"[Achievements] {id}: {n} / {target} (Steam off).");
        }

        private static int Stat(string stat)
        {
            if (SteamAchievements.IsAvailable) return SteamAchievements.GetStat(stat);
            return localStats.TryGetValue(stat, out int local) ? local : 0;
        }

        // A breakable prop or piece of furniture the player broke (a weapon wearing out in the hand isn't a break).
        // A candy by its name ("Candy_4", "Candy_4(Clone)"; the same rule as the Cauldron's), never the shop's Candy Box.
        private static bool IsCandy(EnemyHitDamage e)
        {
            string n = e.name;
            return n.StartsWith("Candy_") && n.Length > 6 && char.IsDigit(n[6]);
        }

        private static bool InUse(EnemyHitDamage e)
        {
            var grab = e.GetComponentInParent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
            return grab != null && HeldThings.InUse(grab);
        }

        private static void OnBroke(EnemyHitDamage e)
        {
            if (!e.KilledByPlayer && !e.LastHitByPlayer) return;
            // Worn out in use (held, or let go a moment ago: it broke on what it hit). A Weapon-tagged prop lying around
            // (a paper box, a chair) that the player breaks is a broken thing.
            if (e.CompareTag("Weapon") && InUse(e))
            {
                Count(StatWeaponsWornOut);
                return;
            }
            Give(FirstBreak);
            CountTo(StatBroken, BreaksTarget, Break100);
            switch (e.LastHitSource)
            {
                case EnemyHitDamage.HitSource.Thrown: Count(StatBreaksThrown); Give(BreakThrow); break;
                case EnemyHitDamage.HitSource.Weapon: Count(StatBreaksWeapon); Give(BreakSmash); break;
                case EnemyHitDamage.HitSource.Fist: Count(StatBreaksFist); Give(BreakPunch); break;
            }
        }

        // ---- No Sweat: mini bosses in play, and whether the player was hurt since each came in ----

        private static void OnBugStarted(SpiderBrain brain)
        {
            if (brain == null || !brain.IsBoss) return;
            bossHurt[brain] = false;
        }

        private static void OnHurt(float amount)
        {
            // The back road runner's catch empties the health bar (a no-loss death): not damage (user 2026-12-15).
            // The vignette sees the drop a frame after the kill, when Try Revive has already ended DeathWithoutLoss.
            bool noLoss = Game.Combat.DeathWithoutLoss.On || Time.unscaledTime - noLossDeathAt < 2f;
            if (amount > 0f && !noLoss) Count(StatDamageTaken, Mathf.Max(1, Mathf.RoundToInt(amount)));
            if (bossHurt.Count == 0) return;
            bossKeys.Clear();
            bossKeys.AddRange(bossHurt.Keys);
            foreach (var key in bossKeys)
            {
                // A mini boss gone without dying (escaped, cleared by a Game Over) is dropped.
                if (key == null) bossHurt.Remove(key);
                else bossHurt[key] = true;
            }
        }

        // ---- The player ----

        private static void OnPlayerDied(bool withoutLoss)
        {
            if (withoutLoss) noLossDeathAt = Time.unscaledTime;
            Count(withoutLoss ? StatRunnerCatches : StatDeaths);
            Give(FirstDeath);
        }

        private static void CheckLevel(int level)
        {
            if (level >= LevelFew) Give(Level10);
            if (level >= LevelMax) Give(Level21);
            Best(StatBestLevel, level);
        }

        private static void CheckArmor()
        {
            var settings = KnightArmorSettings.Instance;
            if (settings == null || settings.Pieces == null || settings.Pieces.Length == 0) return;
            var found = KnightArmor.Found;
            foreach (var piece in settings.Pieces)
            {
                if (piece == null || string.IsNullOrEmpty(piece.id) || piece.id.StartsWith("Keepsake:")) continue;
                bool has = false;
                foreach (var id in found) has |= id == piece.id;
                if (!has) return;
            }
            Give(FullArmor);
        }

        // ---- Progress ----

        private static void OnCheckpoint(string checkpoint)
        {
            foreach (var step in Funnel)
            {
                if (step.checkpoint == checkpoint) Give(step.id);
            }
        }

        private static void CheckBossWins()
        {
            int wins = BossWinPower.Wins;
            if (wins <= 0) return;
            Give(BeatTheBoss);
            if (wins >= BossWinsTarget) Give(BossAgain3);
            Best(StatBossWins, wins);
        }

        // A save was read: what it already shows counts (players who got there before the achievements came in).
        private static void CatchUp()
        {
            if (PlayerLevel.Instance != null) CheckLevel(PlayerLevel.Instance.Level);
            CheckBossWins();
            OnCheckpoint(Checkpoints.Current);
            CheckWhack();
            CheckRunner();
        }

        private static void OnMilestone(string name)
        {
            switch (name)
            {
                case PlayerEvents.GateWon: OnGateWon(); break;
                case PlayerEvents.BowlingAllWon: Give(BowlingAll); break;
                case PlayerEvents.TotemToppled: Give(TotemTop); break;
                case PlayerEvents.ClingKnockedOff: Give(SlapOff); break;
                case PlayerEvents.SecretRoomFound: Give(SecretRoom); break;
                case PlayerEvents.PuzzleSolved: Give(Puzzle); break;
                case PlayerEvents.BigPuzzleSolved: Give(PuzzleBig); break;
                case PlayerEvents.BossBeaten: CheckBossWins(); break;
            }
        }

        // Which gate: the one whose stage is running as its exit begins.
        private static void OnGateWon()
        {
            string id = Gates.BoxingGate.Running != null ? Gate2
                : Object.FindAnyObjectByType<Balls.BallValleyGate>() != null ? Gate3
                : Object.FindAnyObjectByType<PlayGround.CauldronDefence>() != null ||
                  Object.FindAnyObjectByType<Bonus.ShootingSlimesStage>() != null ? Gate1
                : null;
            if (id == null)
            {
                Debug.LogWarning("[Achievements] A gate was won, but no gate stage was found to tell which.");
                return;
            }
            if (Has(id)) return;
            Give(id);
            Count(StatGatesWon);
            if (Has(Gate1) && Has(Gate2) && Has(Gate3)) Give(AllGates);
        }

        private static void CheckWhack()
        {
            int best = 0;
            foreach (var entry in WhackScores.Best)
            {
                if (entry != null && entry.whacked > best) best = entry.whacked;
            }
            if (best <= 0) return;
            Best(StatBestWhack, best);
            if (best >= WhackTarget) Give(WhackPro);
        }

        private static void CheckRunner()
        {
            int best = 0;
            foreach (var entry in Runner.RunnerScores.Best)
            {
                if (entry != null && entry.metres > best) best = entry.metres;
            }
            if (best <= 0) return;
            Best(StatBestRunMetres, best);
            if (best >= RunMetresTarget) Give(RoadRunner);
        }

        // Watches GAMESTAGES for the states that have no event of their own (the clover door's shortcut).
        private sealed class StageWatcher : MonoBehaviour
        {
            private PlayMakerFSM stages;
            private string last;
            private float nextLook, nextHeads;

            private void Update()
            {
                if (Time.unscaledTime >= nextHeads)
                {
                    nextHeads = Time.unscaledTime + 1f;
                    WatchPlayMakerHeads();
                }
                if (stages == null)
                {
                    if (Time.unscaledTime < nextLook) return;
                    nextLook = Time.unscaledTime + 1f;
                    stages = GameStages.Fsm();
                    if (stages == null) return;
                }
                string now = stages.ActiveStateName;
                if (ReferenceEquals(now, last)) return;
                last = now;
                if (now == "Door Shortcut") Give(FoundShortcut);
            }
        }
    }
}
