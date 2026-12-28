> Reference copy • [Open current project source](../../../../Exports/Achievements/ACHIEVEMENTS_PLAN_2026-12-15.md). If the files differ, use the current source.

# Achievements + tracking (built 2026-12-15, NOT tested)

**Goal (user):** "track the Player's gameplay, behaviours, where they drop the game, what they do a lot".
- Achievements for firsts, such as the first thing broken by throwing, smashing or punching.
- **No Sweat:** kill a mini boss without losing health.

**How the tracking works:**
- **Where players stop:** Steamworks shows what % of players have each achievement. The ROOM_* steps below are one
  achievement per checkpoint, so the % drop from one step to the next shows where people quit.
- **What they do a lot:** the stats are summed over all players when "Aggregated" is ticked on Steamworks: kills by fist,
  weapon, throw, arrow, blast and beam; things broken by each way; throws; deaths; damage taken.
  - **Read them:** `python Exports/Achievements/read_steam_stats.py` (plain Python, no key, no login). It prints, and
    saves in `Exports/Achievements/stats/` (`steam_stats_<date>.md` + `.csv`):
    - where players stop: the % of players at each funnel step and the points lost since the step before;
    - the % of players for every achievement;
    - every stat's all-players total, plus shares (kills by way, breaks by way, mini bosses by kind) and enemies per
      death;
    - from the second run on, a +/- column: the change since the newest saved run before today.
  - It takes the names from `Achievements.cs`, so new achievements or stats show up by themselves.
  - Checked 2026-12-15:
    - On TF2 (`--appid 440`), it reads the achievement %, and the +/- column works.
    - On Valve's example stat (`--appid 17740 --stat global.map.emp_isle`), it reads the total.
    - On our game, Steam answers "No stats defined" and 403 for the %, which is expected before Steamworks is set up.
  - Steam's own date range (startdate / enddate) sent back the all-time total for 1, 7 and 59 days alike, so the
    "lately" numbers come from the saved runs: run it e.g. once a week.
  - The BEST_* stats add up each player's best, so their totals mean little.

## State

- **Built (code only, offline compile 0 errors):**
  - `Assets/Scripts/Steam/Achievements.cs`: the hub.
  - `Assets/Scripts/Combat/PlayerEvents.cs`: throw, grab, hurt, died and one-off milestones.
  - Small hooks in EnemyHitDamage (what a hit came from: `LastHitSource`), FairyBeam, ThrowAssist, HitRumbleOnGrab,
    ReviveActions (Try Revive), DamageVignette, GateExit, BallValleyGate, BonusRound, SpiderBrain (cling), SecretRoom,
    PicturePuzzle, BossWinPower, SteamAchievements (warn once, `RaiseStat`, `IsUnlocked`, `ShowProgress`), FatPumpkin
    (`Broke` event).
- **No scene, prefab or GAMESTAGES change.** The hub starts by itself at game start.
- **Play-tested 2026-12-15** in the Editor (throwaway save; Steam was open, so the test switched the hub to its Steam-off
  path: nothing went to Steam; the real save folder untouched). With the counts set just under each target, then a kill:
  - spider: BUGS 499 -> 500, BUGS_500; at 600 the progress line `BUGS_1000: 600 / 1000`;
  - Slime_Small + Slime_Bomber: SLIMES 98 -> 100, SLIMES_100;
  - heads: Pumpkin_0 (Enemy Hit Damage), Fat_Pumpkin_Enemy (`Broke`), Pumpkin_3 (PlayMaker, Head Watch): 97 -> 100,
    HEADS_100; Pumpkin_0 gave no FIRST_BREAK; a watched Bad_Pumpkin_3 destroyed with health left did not count;
  - ENEMIES 95 -> 100 (ENEMIES_100), KILLS_BLAST counted; a beehive prop: FIRST_BREAK, THINGS_BROKEN 1;
  - a checkpoint jump to CP Bedroom: ROOM_STORAGE;
  - mini boss after the player was hurt: no NO_SWEAT; a clean one: NO_SWEAT; MINI_BOSSES 2, MINI_SPIDER 2;
  - console: only the old Pipeline port message, no game errors.
  - Gates and bonus rounds (a second round the same day, each gate from "Clean for Path N" to the rooftop, test
    shortcuts for the fights):
    - gate 1: Shooting Slimes on Hard ends -> GATE_CAULDRON + SLIMES_HARD, GATES_WON 1, no ALL_GATES;
    - gate 2: 5 men + the Super Man, the Snowman Bridge won -> SNOWMAN_BRIDGE, then GATE_BOXING at the exit; with
      gate 1 marked won beforehand, still no ALL_GATES (2 of 3);
    - gate 3: all 3 snowball bowling rounds won -> BOWLING_ALL; the Seed eaten -> GATE_VALLEY, and with gates 1 and 2
      marked won, ALL_GATES;
    - Totem: 6/6 floors -> TOTEM_TOP; sparring: 3 knockdowns in one round -> K.O. -> KNOCKOUT;
    - whack table 49 -> nothing, 50 -> WHACK_PRO; runner table 499 m -> nothing, 500 m -> ROAD_RUNNER (the scores went
      straight into the tables, not through a played whack round or run);
    - 0 game errors in every run.
  - Two fixes from that round (break counting, Achievements.cs):
    - A candy is furniture to Enemy Hit Damage; a fast hand touching one lands as a punch, so eating candies counted as
      fist breaks (a gate 2 run showed 15). Candies (Candy_<digit>) never count as broken things now.
    - A Weapon-tagged thing counted as "worn out" wherever it broke, so a paper box punched on the floor was a weapon
      worn out, not a broken thing. Now worn out = in use (held, or let go under 2.5 s ago: Held Things); anything
      else the player breaks is a broken thing. Re-tested: candy 0, box on the floor = 1 broken (FIRST_BREAK,
      BREAK_PUNCH), box just let go = 1 worn out.
  - Levels and shop (third round the same day, one run):
    - SWEET_TOOTH: CANDIES_EATEN set to 497, real candies eaten: 499 nothing, 500 SWEET_TOOTH;
    - FULL_ARMOR: 3 of the 4 pieces (Helmet Chest Bracers Boots) nothing, the 4th FULL_ARMOR (Knight Armor Equip, the
      pickup's call);
    - LEVEL_10 / LEVEL_21: EXP added (Player Level Add Exp): level 9 nothing, 10 LEVEL_10; 20 nothing, 21 LEVEL_21;
    - LEVEL_UP_GESTURE: the Level Up menu's Open (what the gesture calls);
    - LEGENDARY: the candy shop's ordinary special (Hammer_Pillow) bought: nothing; restocked until a legendary
      special (Pie_Knight_Shield_Legendary, 4 restocks): bought -> LEGENDARY;
    - BEST_LEVEL / BEST_WHACK / BEST_RUN_METRES go to Steam only (no count with Steam off), so not seen here.
  - Found, kept as is (user, 2026-12-15: "Keep as is"): CANDIES_EATEN counts a candy only when it adds a buff (Player Level's Candy
    Eaten). A kind stops counting at the candy cap: 75 Candy_1 eaten counted 60. Candy buffs reset every run, so one
    run counts at most about 6 x 60 = 360; SWEET_TOOTH (500) needs 2 runs or more, and the stat isn't every candy.
  - Played through (fourth round the same day):
    - whack round (GAMESTAGES "Bonus Round PR", its chest, both mallets grabbed and swung with the Editor's PC
      controls): 99 whacked, 7 misses; at 50 whacks nothing yet (by design: the score table decides at the end), at
      time up WHACK_PRO;
    - back-road run from Stage 1 (lane steering + walking 1.1 m/s): caught after 135 s at 623 m; at 500 m nothing yet,
      at the catch ROAD_RUNNER, RUNNER_CATCHES 1 and FIRST_DEATH (a catch is the no-loss death);
    - the catch also added 120 to DAMAGE_TAKEN (it empties the health bar). User 2026-12-15: "Leave it out". Fixed:
      a hurt while DeathWithoutLoss is on, or under 2 s after a no-loss death, is not counted (the damage vignette
      sees the drop a frame after Try Revive ends DeathWithoutLoss). Re-run: 586 m, RUNNER_CATCHES 1, no DAMAGE_TAKEN;
      an ordinary 17-point hit still counts 17;
    - 0 game errors.
  - Not tested: PlayMaker breakables; anything with Steam itself on.
  - With Steam OPEN and the achievements published, the Editor unlocks on your REAL account: reset with Tools > 429 Game
    > Steam > Reset My Achievements And Stats.
- **KNOCKOUT** is hooked to the sparring K.O. (`Game.Bonus.SparringRound.KnockOut`, the S2 K.O. from the special stages
  session): tested 12-15 (3 downs in one round = KNOCKOUT).
- **Old saves:** when a save is read, the hub also unlocks what that save already shows (level, boss wins, the checkpoint
  it is at, the whack and runner bests).
- **Not on Quest** (Steam only). Not in the demo.

## Steamworks: what to create (App Admin > Stats & Achievements)

### Stats first (all: Type INT, Set By Client, Aggregated ticked, Increment Only ticked)
ENEMIES_KILLED, KILLS_FIST, KILLS_WEAPON, KILLS_THROWN, KILLS_ARROW, KILLS_BLAST, KILLS_BEAM, MINI_BOSSES_KILLED,
MINI_SPIDER, MINI_ROACH, MINI_BEE, THINGS_BROKEN, BREAKS_THROWN, BREAKS_WEAPON, BREAKS_FIST, WEAPONS_WORN_OUT, THROWS,
DEATHS, RUNNER_CATCHES, DAMAGE_TAKEN, CANDIES_EATEN, GATES_WON, BOSS_WINS, BEST_LEVEL, BEST_WHACK, BEST_RUN_METRES,
BUGS_SMASHED, SLIMES_KILLED, HEADS_KILLED (29). BEST_LEVEL, BEST_WHACK and BEST_RUN_METRES are bests: the game only ever raises them.

### Achievements (55). For each: API name, Display name, Description, Hidden, 2 icons (`Icons/`, 256 x 256)

| API name | Name | Description | Hidden |
|---|---|---|---|
| ROOM_STORAGE | Into the Storage | Reach the Storage room. | |
| ROOM_BEDROOM | Lights Out | Reach the Bedroom. | |
| ROOM_LIVINGROOM | Couch Potato | Reach the Living Room. | |
| ROOM_PLAYROOM | Big Kid | Reach the Playroom. | |
| REACH_ROOFTOP | Up on the Roof | Reach the rooftop. | |
| BOSS_FIGHT | Face the Boss | Reach the boss fight. | |
| BEAT_THE_BOSS | Big Pumpkin Down | Beat the boss. | |
| THE_WHOLE_SEED | Happy Ending | Take the whole Seed. | yes |
| BOSS_AGAIN_3 | Again! Again! | Beat the boss 3 times. | |
| FOUND_SHORTCUT | Lucky Clover | Take the clover door's shortcut. | yes |
| GATE_CAULDRON | Too Many Cooks | Win gate 1, Defend the Cauldron. | |
| GATE_BOXING | Champion | Win gate 2, the Boxing Gate. | |
| GATE_VALLEY | Ball Valley | Win gate 3, Ball Valley. | |
| ALL_GATES | Gatekeeper | Win all 3 gates. | |
| SLIMES_HARD | Sharp Shooter | Win Shooting Slimes on HARD. | |
| SNOWMAN_BRIDGE | Rubber Arms | Cross the Snowman Bridge in time. | |
| BOWLING_ALL | Snow Strike | Win every round of Snowball Bowling. | |
| TOTEM_TOP | Top Floor | Break every floor of the Totem tower. | |
| KNOCKOUT | K.O.! | Knock out your sparring partner. | |
| WHACK_PRO | Whack Pro | Whack 50 pumpkins in one round. | |
| ROAD_RUNNER | Road Runner | Run 500 m on the back road. | |
| ENEMIES_100 | Pest Control | Defeat 100 enemies. | |
| ENEMIES_1000 | Exterminator | Defeat 1,000 enemies. | |
| FIST_KILLS_100 | Knuckle Sandwich | Defeat 100 enemies with your fists. | |
| WEAPON_KILLS_100 | Batter Up | Defeat 100 enemies with a weapon in your hand. | |
| THROW_KILL | Heads Up! | Defeat an enemy with something you threw. | |
| ARROW_KILL | Bullseye | Defeat an enemy with a light arrow. | |
| FAIRY_POWER | Fairy Power | Defeat an enemy with the Fairy beam. | |
| HOT_HANDS | Hot Hands | Punch so fast your hands go red-hot. | |
| SLAP_OFF | Get Off Me! | Knock a bug off your face. | |
| BUG_BOSSES | Bug Bosses | Defeat a spider, a cockroach and a bee mini boss. | |
| NO_SWEAT | No Sweat | Defeat a mini boss without losing any health. | |
| SLIMES_100 | Slime Squisher | Defeat 100 slimes. | |
| HEADS_100 | Heads Will Roll | Defeat 100 heads. | |
| BUGS_500 | Bug Smasher | Smash 500 bugs. | |
| BUGS_1000 | Squish Squash | Smash 1,000 bugs. | |
| BUGS_2000 | Splat Master | Smash 2,000 bugs. | |
| BUGS_3000 | Bugs' Worst Nightmare | Smash 3,000 bugs. | |
| BUGS_10000 | Still Counting... | Smash 10,000 bugs. | |
| FIRST_BREAK | Oops | Break something. | |
| BREAK_THROW | Yeet! | Break something by throwing. | |
| BREAK_SMASH | Smash! | Break something with a weapon. | |
| BREAK_PUNCH | Karate | Break something with your fist. | |
| BREAK_100 | Wrecking Ball | Break 100 things. | |
| LEVEL_10 | Getting Strong | Reach level 10. | |
| LEVEL_21 | Max Level | Reach level 21. | |
| LEVEL_UP_GESTURE | Power Pose | Open the Level Up menu. | |
| FULL_ARMOR | Shining Knight | Wear every piece of the knight armor. | |
| LEGENDARY | Legendary | Buy a legendary weapon from the shop. | |
| SWEET_TOOTH | Sweet Tooth | Eat 500 candies. | |
| FIRST_DEATH | Hee Hee | Die for the first time. | |
| SECRET_ROOM | Behind the Wall | Find a secret room. | yes |
| PUZZLE | Picture Perfect | Finish a picture puzzle. | |
| PUZZLE_BIG | Picture Perfect 2 | Finish the big picture puzzle. | |
| TUTORIAL_CHAIR | You Know Something | Break the tutorial pumpkin with a chair. | yes |

**Targets** are constants at the top of `Achievements.cs`: 100/1,000 enemies, 100 fist kills, 100 weapon kills,
100 breaks, 500 candies, 3 boss wins, 50 whacks, 500 m, levels 10/21, bugs 500/1,000/2,000/3,000/10,000 (the `BugTiers` list), 100 slimes.

**SLIMES_100 shows the count too** (user, 2026-12-15: "killing 100 slimes"): on Steamworks set its **Progress Stat =
SLIMES_KILLED, min 0, max 100**. Steam's progress popup shows at 25, 50 and 75 (`SlimesShowEvery`).

**HEADS_100 the same:** Progress Stat = HEADS_KILLED, min 0, max 100; popup at 25, 50, 75 (user, 2026-12-15: "killing 100
pumpkins", then "use the word Head instead of pumpkin or snowball": the Christmas theme can show a pumpkin as a snowball,
so the name, text and icon say Head and fit both looks).

**The BUGS_* achievements show the count** (user, 2026-12-15: "count number of bugs smashed", then "1000, 2000, 3000
bugs and 1 for keep counting"). On Steamworks, in each one's settings, set **Progress Stat = BUGS_SMASHED, min 0, max =
its count** (500, 1000, 2000, 3000, 10000). Each page then shows e.g. "1213 / 2000", and Steam unlocks it at its count.
- BUGS_10000 is the "keep counting" one: Steam needs an end number for every achievement, so it is a far one. The
  BUGS_SMASHED stat itself never stops counting (and `read_steam_stats.py` reads its all-players total).
- The game shows Steam's progress popup for the next one every 100 bugs up to 1,000, then every 500 (not on the count
  that unlocks one).
- To change a count, change it in `BugTiers` in `Achievements.cs` and the max on Steamworks.

**What unlocks each, in short:**
- ROOM_*, REACH_ROOFTOP, BOSS_FIGHT: GAMESTAGES' checkpoints (CP Bedroom = the Storage room, CP 2.5 - BR, CP LivingRoom,
  CP Scale LR, CP Rooftop, CP Boss).
- BEAT_THE_BOSS / BOSS_AGAIN_3: Boss Win Power's wins ("Thank For Playing").
- THE_WHOLE_SEED: Story Seed.
- FOUND_SHORTCUT: the GAMESTAGES state "Door Shortcut".
- Gates: Gate Exit (which gate: the Boxing Gate running = 2, Ball Valley = 3, the cauldron or Shooting Slimes = 1).
- Kills and breaks: Enemy Hit Damage's Died with its new Last Hit Source.
  - Breaks count only the player's (not a weapon wearing out in the hand: that is WEAPONS_WORN_OUT, a Weapon-tagged
    thing held or let go under 2.5 s ago). Candies never count.
  - PlayMaker-only breakables (brass Jenga, dice, the rooftop barrels, pictures) don't count yet.
- NO_SWEAT: from the mini boss's start to its death, no health lost from a hit or poison.
- BUGS_* / BUGS_SMASHED: every bug the player kills, any way: spiders, cockroaches, bees, fleas, small to mini boss,
  snow bugs too (a Spider Brain that isn't a slime, the hit splash's rule for a bug). Slimes, pumpkins, ghosts and paint
  bees don't count. The bugs also still count in ENEMIES_KILLED.
- SLIMES_100 / SLIMES_KILLED: every slime the player kills: the PlayGround slimes (Slime_Small/Big/Hunter/Playful), the
  flying Slime Bombers (Shooting Slimes, the pot divers), the Rainbow and ghost slimes (PG_White_Slime). Not the paint
  slimes of Paint Bees, Ball Valley's slimes or bowling's slime pins (they don't die as enemies). Also in ENEMIES_KILLED.
- HEADS_100 / HEADS_KILLED: every head the player kills: an Enemy Hit Damage named *pumpkin* (the theme swaps only the
  looks, so a snowball keeps its pumpkin name) that gives 1 EXP or more and has no Spider Brain (the PumpkinButt mini
  bosses stay bugs): Pumpkin_0/1/2/4/6, the Chaos ones, Pumpkin_Big, the Nesting floors, the boss. Not music boxes,
  chests, bags, the tree and crowd pumpkins (0 EXP).
  - Plus the heads that don't die through Enemy Hit Damage:
    - the Fat Pumpkin (its `Broke` event);
    - the PlayMaker-only pumpkins (Pumpkin_3/5/7-10, the Bad pumpkins: a Health FSM with a "health" float). Once a
      second the hub tags each with a Head Watch; destroyed with health 0 or less = a head (and an enemy); destroyed
      with health left (room cleared, coin-flip swap, game stopped) = not.
  - Not counted: the Skull Pumpkin (its health never runs out), whack's pumpkins, the Pumpkin Man, bowling pumpkins.
  - **Change:** the heads ticked as Furniture (the hide-and-seek pumpkins) used to count as BREAKS (THINGS_BROKEN,
    FIRST_BREAK, BREAK_*). Now they count as KILLS: ENEMIES_KILLED, the KILLS_* ways and HEADS_KILLED.

## Steps left

1. **You:** create the 29 stats and 55 achievements on Steamworks (table above; the BUGS_*, SLIMES_100, HEADS_100 Progress Stat, see
   Targets), then **Publish**. Rename anything
   freely, but keep the API names (or tell me the new ones).
2. **Icons: DONE (2026-12-15).** `Icons/<API_NAME>_ACHIEVED.png` + `<API_NAME>_UNACHIEVED.png`, 256 x 256 (Steam: 256
   recommended, 64 minimum; these are its bulk-upload names; the grey one is made from the colour one).
   - Look over: `sheet_achieved.png`, `sheet_locked.png`, `sheet_64.png` (the size Steam shows them small).
   - Style (user's ask, 2026-12-15: "less color, more silhouette"):
     - A gold-ringed badge like the old Steam icon.
     - A dark inner disc with only a hint of the group's colour: story green, gates purple, bonus orange, fighting red,
       breaking brown, growing blue, fun teal.
     - In the middle, one cream-gold silhouette of the game's own art. Chosen inner parts stay as cut-outs (DETAIL in the
       script), e.g. the boss's carved face, the slime's face, the glove cuff, the cauldron's rim and clover.
     - Numbers in Socake.
   - Art:
     - The shop's item icons (`Assets/Data/Inventory/Icons`).
     - Blender renders of the models (`icon_src/`, made with `icon_src/render_model.py`): spider, cockroach, bee, boss,
       Fairy, gloves, knight, start pumpkin, Magic Bow, slime, cauldron.
     - Drawn shapes: couch, brick wall with a doorway, skull, clover, flames, balls, pins, puzzle piece, flip-flop, bug
       splat, tally marks, round heads (no stem, no snow cap: pumpkin or snowball).
   - Remake: `python Exports/Achievements/make_icons.py` (each icon's recipe is in its ICONS table). The first full-colour
     look: add `--colour` (writes `Icons_Colour/`).
   - Upload: Steamworks' bulk icon upload matches these file names. Or, one achievement at a time: Achieved icon =
     `_ACHIEVED`, Unachieved icon = `_UNACHIEVED`.
3. **Test** with the Editor open: Steam closed for the "Would unlock" log (DONE 12-15, all of them), then once with
   Steam open and a reset after (NOT DONE).
4. Windows build + upload.
