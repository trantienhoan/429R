> Reference copy • [Open current project source](../../../docs/audit/01-game-overview.md). If the files differ, use the current source.

# 01 — Game overview: 429 – Four Twenty Knight (as built, 2026-12-22)

Audit only. Nothing in the game was changed. Sources: the repository at HEAD `74c6b17f` plus uncommitted work, read from
disk. "Verified" means read in code, prefab, scene YAML or settings. "Inferred" means worked out from code without
running it. "Notes" means taken from the project's own notes (`Assets/NOTES_Next_Time.md`,
`Exports/Notes/NOTES_History.md`) and not checked again.

## 0. Platform and build facts

| Fact | Value | Evidence |
|---|---|---|
| Unity | 6000.3.10f1 (matches the brief) | `ProjectSettings/ProjectVersion.txt` |
| Product | "Four Twenty Knight - 429", company MeLikePie, version `0.0.0.7C` | `ProjectSettings/ProjectSettings.asset` |
| Targets | **Both PC VR (Steam, Standalone + Steamworks.NET) and Quest (Android, IL2CPP, "Horizon" APK).** The brief says PC VR only, but the code tunes for Quest throughout (e.g. `EnemyLimit` maxOnQuest 12 vs maxOnPC 20; notes' "Headset pass (Quest)"). | `HORIZON_BUILD.md`, `Assets/XR/XRGeneralSettings.asset` (OpenXR loader for Standalone and Android), `Packages/manifest.json` |
| XR | XR Interaction Toolkit 3.3.1, OpenXR 1.16.1 | `Packages/manifest.json` |
| Shipping scene | Only `Assets/Scenes/2 Game Scene.unity` is enabled. `1 Start Scene`, `3 Mini Stair`, `4 … Livingroom`, `5 … Rooftop` are disabled. `BreakableTest`, `SampleScene` and `Assets/_Recovery/*.unity` are not in the list. | `ProjectSettings/EditorBuildSettings.asset` |
| Flow | One PlayMaker FSM, **GAMESTAGES**: 123 states, start `Init - Stage1`, global events `GameOver`, `Win`, `DOOR_SHORTCUT`. | Scene YAML (~line 231009); `Exports/Tests/PlayThroughBot_2026-12-17_0936.md` |
| Code | ~507 runtime C# files (~150k lines) in `Assets/Scripts`, plus PlayMaker custom actions in `Assets/PlayMaker Custom Actions`. **152 runtime files install themselves through `[RuntimeInitializeOnLoadMethod]`.** | grep counts |
| Theme | **Christmas** is the current theme (`Assets/Resources/Theme State.asset`, `current: Christmas`). It is chosen in the Editor, not at runtime. | `Assets/Scripts/Themes/ThemePack.cs`, `ThemeState.cs` |

**About the old memory note "Assets/Scripts C# is legacy":** that is out of date. Most gameplay now lives in
`Assets/Scripts`. A script-reference scan (section 10) sorts the scripts into active and unused.

## 1. Player journey: launch to ending

### 1.1 Launch
1. **Splash and health warning.** `Menus/HealthWarning.cs` shows once per launch. A trigger, Enter or Space closes it
   after a reading delay. *Verified.*
2. **Opening cutscene.** `Menus/OpeningCutscene.cs` builds `Resources/Opening_Battle.prefab`.
   - Knights slap the player awake. The giant pumpkin boss (a snowman at Christmas) flings them and throws pumpkins, and
     the player's eyes close as it body-slams.
   - It plays once per launch (static `playedThisLaunch`). Holding any button for 2.5 s skips it. *Verified.*
3. **Save slots.** `Menus/SaveSlotMenu.cs` with `Save/SaveManager.cs`.
   - 3 slots, stored in `persistentDataPath/Saves/<Local|SteamID>/slotN.json`. The game also writes `.bak`, `.tmp` and
     `.damaged` copies there.
   - Hold the trigger 2 s on a slot to start it (1 s with both triggers). Delete asks for confirmation.
   - The slot line shows "Lvl.N - …". *Verified.*
4. **Height.** There is no prompt at first launch. Height is a pause-menu offset in 0.05 m steps, stored in
   PlayerPrefs. The only nudge is the Knight's first tip, "High Recommended" (`Prefabs/Player/Knight.prefab`,
   TipBoard). *Verified.*

### 1.2 Start rooftop (tutorial)
GAMESTAGES goes `Init - Stage1` → `Resume?`. A save with a checkpoint jumps to its `CP …` state. Otherwise the run goes
`Walk Tuttorial` → `Move to Fairy` → (`Send death`) → `Stage 1 - The Start`.

`Story/StoryStart.cs` gives the start rooftop three versions:
- **First Meeting** (a new save):
  - It starts with a dark walk where the Fairy is the only light (`StoryDarkWalk`).
  - **There is no guide Knight**: `PlayMaker Custom Actions/Story/StoryStartMeeting.cs` turns `Knight_pos` off. So
    there is no tip board. Since 2026-12-22 the Fairy leaves a pair of gloves as she goes (`StoryFairyActs`,
    `Gloves_From_Fairy.prefab`); before that, the whole first run had none (see `02-gameplay-audit.md` §1).
  - A pumpkin drops on the Fairy.
  - The start pumpkin shows a tutorial page: "THIS IS YOUR ENEMY! / THROW STUFF AT IT! / MAKE A FIST!"
    (`StartGamePumpkin`, key `StartPumpkinTutorial`). The last page shows only to a player wearing gloves
    (`glovePages` 1).
- **Fairy Gone** (after the first meeting): an empty jail. The Knight stands there with the tip board and one random
  pair of gloves.
- **Fairy Free** (after the first win): touching the Fairy opens her board (`Story/StoryFairyBoard.cs`). You choose
  "The Path" or any gate you have bought.

To leave, break `StartGamePumpkin`. It lets out the runner `Pumpkin_0`, whose chest holds the `Seed_Bracer` gear seed.
The green fairy-dust path (`Story/GreenPath.cs`, `GreenPathRun.cs`) then leads to the next room through a dark hallway
and a portal.

The **Back Road Runner** is optional: walk down the rooftop's south arm during the start states (section 3).

### 1.3 House rooms (the mandatory core)
Every room follows the same pattern:
1. A **magic hat table** (or a stage pumpkin) appears. Lifting a hat picks the room's variant: Chaos, Stuffs or
   Pumpkins.
2. A **laughing/runner pumpkin** (`PlayGround/RunAwayPumpkin.cs`) runs and hides. You catch it and break it.
3. `Boss Escape X` plays (`Story/StoryBossEscape.cs`): the mini boss flees in a smoke bomb.
4. The walls drop (`Rooms/RoomKit.cs`), and the room's **EnemyManager** runs its waves: Init/StartWave → wait for slot →
   spawn on the NavMesh → wait cleared → call boss.
5. The **mini boss** dies and drops a chest with the room's gear seed.
6. A green path leads to the next room.
7. If every room enemy is killed before the seed is taken, a **bonus round** starts (`WatchBonusRound`,
   `PlayBonusRound` shows a "BONUS ROUND!" card).

Each room's runner also counts down 360 s (FSM "Wait and Transform" on `Pumpkin_1.prefab`; 300 s on some). At zero it
becomes a full `pumpkin_boss_Z`, with a green glow that warns of it (`Story/StoryPumpkinGlow.cs`).

| # | Room (story name) | GAMESTAGES states (key) | Enemies (EnemyManager) | Mini boss | Gear seed | Bonus round | Checkpoint |
|---|---|---|---|---|---|---|---|
| 1 | **Storage** ("Mini") | `2 - The BR`, `MiniBR_MagicTable`, `Mini Stuffs*`/`Mini Pumpkins`, `Mini Enemy` | EM0: Spider_Small | Spider_Boss | Shield_Gear | none (user decision 12-15; Paint Bees was dropped) | CP Bedroom |
| 2 | **Bedroom** | `2.5 - BR`, `Pumpkin_5`, `BR_Magic_Table`, `BR_Chaos/Stuffs/Pumpkins`, `Enemy1 - Wait` | EM1: Spider_Small, Spider_Normal, plus a WaveRush | Spider_Boss_PumpkinButt (Giant Web special) | Head_Gear | **Totem Tower** (`Bonus Round BR`) | CP 2.5 - BR; CP LivingRoom set in the bonus |
| 3 | **Living room** | `3 - LivingRoom`, `Magic_Table` (2 hats), `LR - Chaos/Stuffs`, `Enemy2 - Wait` | EM2: Cockroach_Small; plus wall portals (`Brick_Wall_Breakable`, `WallPortal.cs`) | Cockroach_Boss | Chest_Gear | **Pumpkin Sparring / Boxing Snowman** (`Bonus Round LR`, played in the playroom) | CP LivingRoom |
| 4 | **Playroom** (the scaled living room with a Jenga tower) | `Scale LR`, `Pumpkin_7`, `Jenga Tower(2)`, `Enemy 3 Stuffs` | EM3: Cockroach_Small, Cockroach_Normal; Jenga blocks drop spiders | Cockroach_Boss_PumpkinButt (Bull Charge) | Boots_Gear | **Whack-a-Pumpkin / Whack-a-Snowman** (`Bonus Round PR`) | CP Scale LR; CP Rooftop set in the bonus |

Extras inside the rooms (all verified to exist; how often they show up is random):
- Secret rooms behind chained doors in the bedroom and living room (`Rooms/SecretRoom.cs`).
- Picture puzzles (section 3).
- Bug hordes inside furniture (`BugHorde`, 12% chance).
- Pumpkin rooms (`PumpkinRoomFill`).
- Box bombs (15% of paper boxes, `Enemies/BoxBomb.cs`).
- Wooden-weapon drops from wooden furniture (`WoodWeaponDrops`, 40%).
- The storage room's breakable **shortcut door**. A coin toss on it either skips the three other rooms straight to the
  rooftop (`DOOR_SHORTCUT` → `Door Shortcut`), or turns the runner into the boss at once.

### 1.4 Rooftop and finale
1. `Rooftop_ON` → `Prepare_Whack_6` (CP Rooftop) → `Whack 6` → `Just Wait` → `Prepare_Whack_7` → `Whack 7`.
   - These are **barrel stages**: bees, bee bosses and a pumpkin-skeleton mob come out of
     `-Wood_Barrels_Whack_Pumpkin_6/7-` (`SpawnFromBarrels`, `BarrelBossCaller`).
   - They are **not** the Whack-a-Pumpkin minigame, despite the name.
2. `Damage The Lid` (CP Boss). The seed pieces fly into the soil (`SeedsIntoSoil`), and the **Pumpkin Tree** grows
   (69 health per piece; 5 pieces = 345).
3. You defend the tree from bugs (Spider_Tree) and 2 giants. It is meant to fall; then `Wait For the Punch`
   (`BOSSPUNCH`) → `clean it` → `BOSS`.
4. **The final boss** (`Enemies/PumpkinBossBrain.cs` on `pumpkin_boss_Z`; a mesh-swapped snowman at Christmas). See
   section 5.
5. **The ending**:
   - The boss dies (`Gone()` sends `Win`) → `wait` → `Thank For Playing`.
   - The Fairy arrives in a green spiral. She speaks voiced lines with no text (`Story/StoryEnding.cs`).
   - The chest `Treasure_Chest_GAMEOVER` drops. Punching it gives the EXP jackpot (`Bonus/EndGameJackpot.cs`) and
     `The_Boss_Seed`, then the `Thank_You_GAME_OVER` banner with dancing letters (`ThankYouDance.cs`) and fireworks
     (`VFX/FireworkShow.cs`).
   - The banner sets `GAMEOVER`, which leads to `clean all` → `Restart Loop` → a **new run**. Level, items and bought
     gates are kept.
   - Each win makes the next boss bigger, harder-pushing and tougher: +10% size, +15% push, +20% health per win, capped
     at 5 wins (`Enemies/BossWinPower.cs`, `Resources/Boss Win Power.asset`).

### 1.5 Post-game: the three gates
Gates unlock after the first clear (inferred from the Boss Seed price).
1. Pay seeds at a `Stone_Cube_Dice` (`Paths/SeedLock.cs`; e.g. 1 Boss Seed, or 50 Yellow, or 5 Green). This sets `Cube_N`.
2. Stand 3 s in the gate's circle (or pick the gate on the Fairy board). This sets `Gate_N` → `Clean for Path N` →
   `Path N ON`.
3. The gate shows a "WORKING SITE" notice that the user chose to keep.
4. Every gate replaces the house route and ends at the same rooftop tree and boss (`Gates/GateExit.cs`). Each gate's
   bonus stage adds seed pieces, which make the tree tougher.

| Gate | Main mode | Bonus stage | Status (notes) |
|---|---|---|---|
| 1 Junkyard | **Defend the Cauldron** (`PlayGround/CauldronDefence.cs`): 3 dishes of 70 s. Slimes drop recipe candies, bow pot-divers (`PotDivers.cs`), an endless dark yard drains health outside the light (`JunkyardYard.cs`). A broken pot brings the chaos boss "doom". | **Shooting Slimes** (`Bonus/ShootingSlimesStage.cs`): Magic Bow, 90 s, EASY/HARD | Shooting Slimes was **never played in the real flow** |
| 2 Boxing | **Boxing Gate** (`Gates/BoxingGate.cs`, `PumpkinBoxer.cs`): 5 Pumpkin Men, then Super Man; EASY/HARD/EXPERT; red gloves lent | **Snowman Bridge** (`Bonus/DarumaStage.cs` gate mode): red light / green light on a 4 m bridge, 6 slime racers | Knockdowns forced in tests |
| 3 Ball Valley | **Ball Valley** (`BallValley/*`): pocket 15 balls while the field shrinks to a song; a closed field = death with no revive | **Snowball Bowling** (`Bowling/BowlingStage.cs`): 1–3 roads, 3 rounds of 120 s, homing assist | Real throws never checked |

## 2. Death, recovery, saving, loading

### 2.1 Death
- The PlayerDeath FSM runs `TryRevive` (`PlayMaker Custom Actions/Player/ReviveActions.cs`).
- **Revive coins** (`Combat/ReviveCoins.cs`; scene: maxCoins 4, cloverChance 0.5, healthPerClover 0.5,
  physicsThrow 0): one coin per revive left.
  - A run has `BaseRevives = 1`, plus extra revives from chests and level-ups (`Save/Checkpoints.cs`).
  - Any clover: you get up where you fell with 50% health per clover.
  - All skulls, or no coins left: `UseAllRevives` → `Checkpoints.GameOver` → "HEE HEE" (`Menus/GameOverHold.cs`) → `Game
    Over` → the last checkpoint.
- **A game over goes back to the last checkpoint** (built 2026-12-22; before, it started a new run). The coins refill.
  From the tree or the boss it's CP Rooftop; with no checkpoint yet, or in a gate, it's the start rooftop.
- **Kept on death:** level, EXP, items, unlocks, and the seed pieces held at that checkpoint.
- **Lost on death:** all Wraps (the candy-wrap currency; the PlayerDeath FSM runs Inventory Remove All), gloves, Knight
  armor, boong buffs and Seed Power.
- **The runner's catch is a "no-loss" death** (`DeathWithoutLoss`, `Menus/DeathGlass.cs` glass shatter).

### 2.2 Pause and quitting
- The pause menu (`Menus/PauseMenu.cs`) offers **Re-Dream** (a new run in the same slot) or **Get a Rest** (save your
  health and close the game).
- Get a Rest is hidden at CP Boss. A save at CP Boss loads as a new run (`Checkpoints.NoResume`). Gates set no
  checkpoint.

### 2.3 Saving (`Save/SaveManager.cs`)
- **Format:** `JsonUtility` `SaveData` with `version = 1`. There is no migration step; a newer version only logs a
  warning.
- **Write:** it writes `.tmp`, then `File.Replace(tmp, path, .bak)`, and falls back to copy/delete/move
  (`WriteReplacing`, line 625).
- **When:** 1.5 s after a change, at once on checkpoints, and on pause, focus loss and quit. A failed write retries
  after 5 s.
- **Read:** it tries the main file, then `.bak`. If both fail, it copies the main file to `.damaged` and starts fresh.
  `ReadSlot` saves straight away.
- **Saved:** inventory and item stats, shop purchases, unlocks, health-cap bonus, level/EXP/points, checkpoint name,
  revives, rest health, gloves, armor, bonus/whack scores, tutorials seen (`ShowOnce`), puzzle plays.
- **Not saved:** current health (except through Get a Rest), candy run points, boong buffs, Seed Power, Hot Hands, and
  the state inside a room.
- Steam profiles copy Local slots in once (marker `local_slots_checked.txt`).

## 3. Game modes and bonus activities (14 playable)

| Mode | Where / how it starts | Goal and end | Rewards | Mandatory? |
|---|---|---|---|---|
| Core house run | Always | 4 rooms → rooftop barrels → tree → boss | Seeds, EXP, candy | Yes |
| Back Road Runner (`Runner/BackRoadRunner.cs`, `RunnerRoad.cs`) | Start rooftop, south arm | An endless chase from a giant Fat Pumpkin: dodge barrel rows, grab speed candies; barrels explode into bugs from 60 s. A catch = no-loss death. | Metres + candies score board; EXP ≤ 30; ROAD_RUNNER | No |
| Totem Tower (`Bonus/BonusRound.cs`, `NestingPumpkin.cs`) | Bedroom bonus | Punch the floors of a 6-floor pumpkin tower; 20 s + 6 s per floor | 6 candy + 6 EXP per floor; hat 72 candies; leaderboard | No |
| Pumpkin Sparring / Boxing Snowman (`Bonus/SparringRound.cs`, `PumpkinBoxer.cs`) | Living-room bonus | 3 × 28 s rounds; K.O. at 3 knockdowns; EASY/HARD/EXPERT | Candies; K.O. bonus | No |
| Whack-a-Pumpkin (`Bonus/WhackRound.cs`, `WhackMachine.cs`) | Playroom bonus | Grab both mallets; 60 s; 13 holes in a 90° fan; gold/rainbow/time/skull heads | Candies × accuracy; best score | No |
| Picture puzzles (`Rooms/PicturePuzzle.cs`) | Hit a broken picture | Pieces fly about; 60 s small / 90 s big; failing turns the pieces into roaches | 12 / 30 candies | No |
| Secret rooms (`Rooms/SecretRoom.cs`) | Break a chained door | A giant pumpkin: seed chest (25%), candies, or a giant bug | Seed / candy | No |
| Gate 1 Defend the Cauldron, Gate 2 Boxing, Gate 3 Ball Valley | Gates (post-game) | Section 1.5 | Seed pieces, stat points (gate 1 first clear) | No |
| Shooting Slimes, Snowman Bridge, Snowball Bowling | After each gate | Section 1.5 | Seed pieces; 42 candies (bridge) | No |

Built but **not reachable** in the current build (*verified* from prefab/scene references):
- Paint Bees (`Bonus/PaintBeesRound.cs`): referenced only by `_Recovery` scenes.
- The original Special Stage 3 Daruma bridge (`SpecialStage3Trigger` is switched off by `CauldronDefence`).
- The PlayGround 3-round cooking (`PlayGroundRounds`, `GateRun`, `PlayGroundField`: `m_Enabled: 0`).
- Laughing pumpkins, wild bell slimes and the candy pot in gate 1.
- The Fairy Ring last stand (`Gates/FairyRing.cs`: gate 1's link is empty).
- The gate giant pumpkin (`Gates/PumpkinBallBoss.cs`).
- Slime Bowling as gate 2.
- Random jigsaw pictures (`Data/Rooms/Puzzle Pictures.asset` lists are empty).

**Parked** by the user (notes): the Pumpkin Beat rhythm game, more booths, the weapon repair bench, the spooky save menu
restyle, the boss butt round 3, and Chopper.

## 4. Weapons and combat

### 4.1 How a hit is judged
Everything goes through `Combat/EnemyHitDamage.cs` `OnCollisionEnter`, which is on 236 prefabs.
- **Power** = `relativeVelocity.magnitude × WeaponPower / toughness`.
- **Grading** (`Combat/HitSettings.cs` `Evaluate`):
  - below 3: no hit;
  - 3–8: a normal hit;
  - 8 and up: a hard hit (×2 held, ×3 thrown);
  - 16 and up: a smash (×3 held, ×4 thrown).
- **Damage:** the weapon's Damage plus level bonuses (`WeaponPower.DamageOf`).
  - Thrown items get a bonus for 2.5 s after the throw.
  - Two hands on a weapon give ×1.5 damage and ×2 wear (`Weapons/TwoHandedGrip.cs`).
- **Repeat hits:** each hitter has a 0.3 s cooldown per enemy.
- **Turning rule:** walking and turning must never count as a swing. `Locomotion/CarryHeldThings.cs` (execution order
  −200) and `Locomotion/HeldSwingLimit.cs` cap a held body's speed to the hand's own speed.

### 4.2 Weapons
- **Melee** (Power/Damage): bat 2/2, frying pan 1.5/2 (+stun), broom 1.4/2, pillow 1.15/2, candy cane 1.4/2,
  hammers 2/2 (the trigger grows the head, `TriggeredBoost`), wooden sword 1.5/2, wooden shield 1/1.
- **Legendary gear** (`LegendaryGear.cs`): the sword 2.5/3 fires an air blade at tip speed 3.5+; the shield blocks.
  Both grow on the trigger and last 210 s.
- **Ranged:**
  - Skull Gun (`Boong_Gun`; overheats after 7 shots in 3 s and explodes, `Weapons/Overheat.cs`).
  - **Magic Bow** (`Weapons/MagicBow.cs`; light arrows at 18–50 m/s by draw; Fairy charge ×1–3).
- **Throwables:** bottles (shake to charge them into grenades), flip-flops (explode), books, candies, pumpkins,
  furniture.
- **Wear:** weapons wear out (`WeaponWear`) and break. Hard knocks from 12 m/s wear every weapon.
- **Fists** (`Combat/Fist.cs`):
  - **Gloves make the real punch** (`Resources/Glove Kinds.asset` `needGloves: 1`). Without gloves a bare fist still
    punches, but only taps: 1 damage a hit, no hard hits, no flying punches, no blasts (`Fist.cs` Bare Fists, scene
    `bareFists: 1`, a user rule of 2026-11-18).
  - With gloves, grip + trigger makes a physics fist ball (mass 3).
  - **Flying punches** unlock with Fist Size points: jab at 1, swing at 3, uppercut at 5, Swollen Hand at 6, double at
    10.
  - **Hot Hands:** 7 strong punches in 3 s give +1 damage and bigger fists.
  - **Guard shield:** fists up in front of the face.
  - **Fairy Hands** (`Combat/FairyHand*.cs`): fingertip light and painting, a palm charge, and a two-palm beam.

### 4.3 Feedback
- `HitFreeze` freezes the enemy only: 0.04, 0.07 or 0.11 s.
- `HitBlink` flashes it red. A cartoon hit splash is coloured per enemy kind.
- Damage numbers (optional), stun stars, per-weapon hit sounds, a smash crunch.
- **Haptics only when you deal damage** (`HitBuzz.OnlyDamage`; the user's rule), plus one exception: the blocked boxer
  punch.

## 5. Enemies

One brain, `Enemies/SpiderBrain.cs` (~6k lines, plus `SpiderBrain.Rare.cs`), drives spiders, cockroaches, bees and
ground slimes on a NavMesh.
- **Senses:** sight 8 m with line of sight, hearing 2.5 m.
- **Attack queue:** at most 3 attackers at a time, until they are "brave in numbers" (more than 7 of a kind).
- **Wind-up:** 0.6 s, with the aim locked at wind-up, so stepping back makes them miss.
- **Warning:** a hiss when the strike comes from outside your view.
- **Blocking:** any held object or fist in the bite sphere blocks the bite. A bare fist blocks half.
- **Dodging:** they read your swings and incoming throws.

| Enemy | Behaviour | Counterplay | Where |
|---|---|---|---|
| Spiders (Small/Normal/Boss/PumpkinButt/Tree/Giant) | Lunge bites; web balls (max 1 shooter) fill the web meter (`Locomotion/PlayerWeb.cs`): at 100% you are slow and can't teleport for 5 s | Step back, block, kill the shooter | Storage, bedroom, rooftop tree, secret room |
| Cockroaches (Small/Normal/Boss/PumpkinButt/Giant) | **Face cling** (one at a time) and bites until slapped off; hide in rotting pumpkins that burst into roaches; the boss bull-charges from 60% health | Slap the face, teleport or jump; smash the pumpkin | Living room, playroom, secret room |
| Bees (Small/Normal/Boss/PumpkinButt) | Fly, circle, dive; 17% kamikaze dives; the boss stays high and shoots purple **poison web balls**; loses its wings at low health; the PumpkinButt boss has a ticking bomb | Swat during the dive; kill the boss before the bomb | Rooftop barrels |
| Slimes (Big/Small/Hunter/Playful, PG_White, Flying, Rainbow, Bomber) | Splitting, diving at the face, bombing | One punch pops a bomber | Gate 1, gate bonus stages |
| Fat Pumpkin (`FatPumpkin.cs`) | Eats candy and grows into a giant; stomp leap 50–62 damage that throws you about 5 m | Keep candy away; dodge | Pumpkin Tree, rooms |
| Bowling Pumpkin, Bomb Pumpkin (50% bad twin), Box Bomb | Rolling explosion; fused head; a box flies at the eyes | Step aside; grab or hit it | Rooms |
| Runner / laughing pumpkins | Flee and hide on a stamina budget; not attackers | Catch them | Every room |
| **Final boss** (`PumpkinBossBrain.cs`) | Phases Head → Rising → Upper → True (below 40%) → Dying. Acts: punches, slam, bug-pumpkin throws, butt bounce, vomit bugs, cyclone, clap, slide charge, roar (calls minions when fewer than 3 are left), killer moves (rage combo, pumpkin rain, thunder clap). 33% chaos version (729 → 1094 health). The butt takes 1/5 damage but cracks. | Aim lock at wind-up; a stun guard; dropped pumpkins to throw | Boss area |

**Systemic modifiers:**
- **Mini-boss chaos rebirth:** a mini boss killed without it ever hurting you comes back ×2 health 75% of the time
  (`MiniBossChaos`).
- **Rare molt:** 3.5% chance, from player level 3 (`Resources/Rare Bugs.asset`).
- **Bug merge** at the enemy limit (`BugMerge.cs`).
- **Anomaly swap** to a Rainbow Slime (0.3%).
- **Enemy limit:** 20 on PC, 12 on Quest (`EnemyLimit.cs`).

## 6. Rewards, currencies, upgrades, progression

| Currency / item | Gained | Spent / effect |
|---|---|---|
| **Wraps** (candy wrappers) | Eating candy | Candy Shop (`Shop/Shop.cs`, hold B, restocks every 42 s); **all lost on death** |
| Candy (6 kinds, `Inventory/CandyKinds.cs`) | Drops, bonus rounds | Heals (tapering above max) plus a run-only stat buff: full value up to 5 points, 0.1 each up to 10 |
| Yellow seed pieces ("A piece of the Seed") | Mini bosses, bonus stages | The seal/tree; shop special line (15); dice |
| Green Seed, Boss Seed | Story, final boss | Dice/gates; the Boss Seed raises the health cap (`PlayerBoosts`) |
| EXP / levels (`Level/PlayerLevel.cs`) | Kills, breaks, jackpot | 21 levels (15,280 EXP); 2 points per level, 10 per stat; 6 stats (Max Health, Weapon Efficiency, Move Speed, Toughness, Throw Power, Fist Size) plus 3 bonus stats at levels 10/20/21. The menu opens **only** by the arms-wide, fists-bump-twice gesture (`FistBump.cs`). |
| Gloves (`Combat/Gloves.cs`) | The Knight, one random pair per run | +3 stat points and unlocks for the run |
| Knight armor (`KnightArmor`) | Hidden pieces | Absorbs damage (Helmet 15, Chest 25, Bracers 15, Boots 15) |
| Boongs (`Weapons/BoongSmoke.cs`) | World and shop | Light with a candle, hold upright at the mouth: a 60 s buff (Elon exploding punches, Bone +7 Toughness, Green taller, Bus speed) but "high" (×1.5 damage taken, slower) |
| Revive coins | 1 per run, plus extras | Section 2 |
| Steam achievements (`Steam/Achievements.cs`) | 53 achievements, 29 stats | **Not yet created on Steamworks** (the bot logs "no stat called …" warnings) |

## 7. Tutorial and guidance

- **TipBoard** (`Menus/TipBoard.cs` on the Knight): 34 tips (`TIPS_TO_EDIT.md` says 33 and is stale). Touch it for a
  hint; hit it hard for the next tip. It is **absent on the first-meeting run**.
- **TutorialNotice** (`Menus/TutorialNotice.cs`): pause pages that follow the head, remembered per slot
  (`Menus/ShowOnce.cs`). They are the start pumpkin page, the runner pumpkin page and the glove page.
- **Other guidance:** the green fairy-dust path to each exit, level-up and unlock cards, a "BONUS ROUND!" card, 5
  pause-menu tips, the laughing pumpkin's growing green glow as a countdown, and the hiss warning for off-screen
  attacks.
- **What I found missing:** no first-launch height or comfort setup, no objective reminder or room counter that I
  found, and no in-game turn-style option (section 8).

## 8. Comfort and locomotion

- **Teleport:** blocked while webbed.
- **Arm-swing run:** hold X; modes Hold/NoButton/Off (`ArmSwingMoveProvider`).
- **Snap turn 45°** by default. Smooth turn (90°/s) exists, but **only the non-shipping `1 Start Scene` sets the
  `UseSnapTurn` pref** (`SetOptionFromUI.cs`). The shipping pause menu has no turn option (*verified*).
- **Vignette:** Off/Low/Medium/High, default Low.
- **Other:** height offset, scripted-move vignette in gates, `BodyUnderHead`, `StayOnGround`.
- **Fall edges** cost 55 health and put you back (`FallOutOfWorld`).
- **PC keyboard controls** (`Locomotion/PcControls.cs`) are Editor-only (`#if UNITY_EDITOR`).

## 9. Seasonal themes and optional content

- **Christmas (current).** Editor menus (Tools > 429 Game > Theme, setup menus 1–29) swap:
  - enemies and characters: snowball enemies, snow bugs, the snowman boss (a mesh on the pumpkin boss's bones), the
    boxing snowman;
  - weapons: the candy-cane weapon;
  - rooms and props: the rooms, the decor (`ThemeDecor`), the paintings and prints, the presents;
  - snow and sky: the sky, the snow and glints;
  - bonus content: the whack and sparring dressing, the back-road snow and the holiday jigsaw.
- **Runtime-only pieces:** `ThemeSnowfall` and `ThemeGateTwin`.
- **What stays Halloween:** the three gates, the slimes and the whack mob's pants.
- **Halloween** is the original theme and is restored by the same menu. A build ships one theme; there is no date check.
- **Demo build:** `Steam/DemoBuild.cs` and `Resources/Demo Settings.asset` (app 5604260). GAMESTAGES ends the demo after
  the bedroom bonus (`Demo?` → `Demo End` → `Demo Store`).

## 10. Status of features

How I sorted the scripts: I matched each runtime script's GUID against the shipping scene and every
`.prefab`/`.asset`, then searched for `AddComponent<T>`, `GetComponent<T>`, `typeof(T)` and
`RuntimeInitializeOnLoadMethod`.

Result for 507 runtime files: **57 in the scene, 234 on prefabs or assets, 216 code-only.** Of the code-only
MonoBehaviours, **41 have no reference anywhere**.

| Status | Features |
|---|---|
| **Implemented, active, played by the bot** (`Exports/Tests/PlayThroughBot_2026-12-17_0936.md`: full main run, 33.7 min, 71/123 states, 0 errors) | The core run, 4 rooms, the 3 house bonus rounds, rooftop, tree, boss, ending, restart loop |
| **Implemented, active, Editor-tested only (never in a headset since 12-05)** | Everything Christmas; the gates and their bonus stages; the runner; the 12-17 list (fart-run, roach goo, Big Snowball, bowling homing, ropes, boss swarm, whack gifts and stool); rare bugs; Steam hooks |
| **Implemented, active, never played for real** | Gate 1 Shooting Slimes in its real flow; bowling real throws; the Totem's new clock; the whack-stool teleport |
| **Built but unreachable** | Section 3 list |
| **Legacy / unused code** (no references) | `Items/Weapon.cs`, `ShadowMonster*`, `SpiderPool`, `MonsterManager`, `BaseMonster` with every `*State.cs`, `SpawnPoint`, `SpiderAttackHitbox`, `AttackHitboxCollider`, `GameStartMenu`, `SceneTransitionManager`, `SetOptionFromUI` (only the unused start scene), `AudioManager.cs`, `Door/DoorManager`, `Portal`, `MagicalSeed*`, `IK*`, `Spaceship`, `Scan`, `VR/PhysicsSetup`, `PlayerPhysicsInteraction`, `ScenePhysicsSetup`, `NoThrowAssist`, `SuckToEat` (lollipops; only an Editor menu adds it), `StashableItem` (chest stash) |
| **Parked** | Section 3 list |

**Caveats:**
- Some "code-only" scripts are active through PlayMaker actions or `AddComponent`, for example `EndGameJackpot`,
  `BugMerge`, `RottingPumpkin`, `Knockback` and `FlagWhenAllGone`. The table above lists only scripts with no reference
  found in any of those ways.
- References by string (`AddComponent(Type.GetType(...))`) or from non-shipping scenes would not show up in the scan.
