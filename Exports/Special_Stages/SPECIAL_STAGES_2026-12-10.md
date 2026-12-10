# Special stages: what we have and where they are (2026-12-10)

Checked on the Christmas theme. Pictures: `special_stages_sheet_2026-12-10.png` (all in one) and `pics/`.
New pictures were taken in Play on `_claude_test` (deleted after), 0 errors from the game. The runner pictures are
from 2026-12-09, the real sparring view is from the 2026-12-09 bot run. Nothing was changed in the project.

## The map

```
START ROOFTOP (Stage 1 - The Start) ......... BACK ROAD RUNNER (walk south, any time)
  -> Room 1 Storage ("Mini") ................ (no bonus round)
  -> Room 2 Bedroom ......................... "Bonus Round BR" = TOTEM TOWER
  -> Room 3 Living room ..................... "Bonus Round LR" = PUMPKIN SPARRING (plays in the Playroom)
  -> Room 4 Playroom (Jenga) ................ "Bonus Round PR" = WHACK-A-PUMPKIN
  -> Rooftop: Whack 6, Whack 7, the lid, the boss

Gates (rooftop, Path 1/2/3): Defend the Cauldron, Boxing Gate, Ball Valley (listed at the end only)
Built but NOT in the game now: PAINT BEES, DARUMA BRIDGE, SLIME BOWLING
```

How a house bonus round is earned (all 3 the same): kill **every** enemy of that room **before** you take its
Yellow Seed (`Watch Bonus Round` in "Enemy1 - Wait", "Enemy2 - Wait", "Enemy 3 Stuffs"). Not earned = the state just
goes on. All 3 use the action `Play Bonus Round` (`Assets/PlayMaker Custom Actions/Bonus/PlayBonusRound.cs`). Inside
any special stage the player plays with level-0 stats (`SpecialStageStats`), health is kept.

---

## IN THE GAME NOW

### 1. Totem Tower ("Special Stage 1", the nesting pumpkin bonus)
- **Code / prefab:** `Assets/Prefabs/Bases/Bonus_Round.prefab`, `Assets/Scripts/Bonus/BonusRound.cs`,
  `NestingPumpkin.cs`, end board `BonusBoard.cs`.
- **Where:** GAMESTAGES "Bonus Round BR", right after "Green Path Arrive - Bedroom", before "Demo?" -> "3 - LivingRoom".
  Spot `--Bedroom--MiniGame--` (0,0,0): the room has sunk (Bedroom_GO), open night sky (`Bonus_Stage_Sky`), stone
  blocks round a snow floor. Sets checkpoint **CP LivingRoom** first.
- **How it plays:** punch the chest; a 6-floor pumpkin tower grows out. Only the bottom floor glows and can be hurt;
  break it and the floors above drop one down. Break all 6 = the hat on top drops, 1 hit pops it.
- **Numbers (prefab):** time 30 s + 12 s per floor broken (90 s at most). Health 68 / 75 / 82 / 88 / 95 / 102 = 510.
  Toughness 1.0 -> 1.5. Candies 6 a floor, 15 the top one = 45; the hat = 12 of each of the 6 candy kinds = 72.
  EXP 55. Time up = the floor left blows up (throws you 0.8 m up, 2 m back), no reward for what's left.
- **Christmas:** the floors are grey snowballs with snow on top, Santa hat on top (`Runner_Santa_Hat`). No song.

### 2. Pumpkin Sparring (Christmas: the Boxing Snowman)
- **Code / prefab:** `Assets/Prefabs/Bonus/Sparring/Sparring_Round.prefab`, `Pumpkin_Man.prefab`,
  `Assets/Scripts/Bonus/SparringRound.cs`, `PumpkinBoxer.cs`, `BoxerPick.cs`, payout `CandyFountain.cs`.
- **Where:** GAMESTAGES "Bonus Round LR", after "Green Path Arrive - Living Room", before "Pumpkin_7". It plays
  **inside the Playroom** (you arrive there by the Living room's green path). Spot `--LivingRoom--Sparring--` (no field,
  no sky). No checkpoint of its own.
- **How it plays:** open the chest; 3 heads float up: EASY / HARD / EXPERT, punch one (none in 60 s = EASY). Then
  3 rounds of 28 s (3 s rests). Block, dodge, counter; your head hits win candies. Only the clock ends it (no win,
  no lose). He bows, the candies pour out and the helmet feeds them to you.
- **Numbers (prefab):**

  |                               | Easy  | Hard  | Expert |
  |-------------------------------|-------|-------|--------|
  | Stamina (his punches)         | 5     | 10    | 13     |
  | Breather                      | 3.5 s | 2.5 s | 2 s    |
  | Candy x                       | 1     | 2     | 3      |
  | Hits to knock him down, round 1/2/3 | 5/6/6 | 6/7/8 | 7/8/9 |

  Candies: head hit 1, counter 2, knockdown 3; his landed punch takes 2 back (haymaker 3). No EXP.
  Songs `Puzzle_Countdown_90_1` / `Last_Piece_Standing_90_2` (0.6).
- **Christmas:** Boxing Snowman (snowball body, snow arms, drawn faces, no glove glow, snow hit splat).
- **Open:** never earned in a real Living room round by hand (tests forced it); not checked in the headset.

### 3. Whack-a-Pumpkin ("Stage 4")
- **Code / prefab:** `Assets/Prefabs/Bonus/Whack/Whack_Round.prefab` (+ `Whack_Machine`, `Whack_Hammer`),
  `Assets/Scripts/Bonus/WhackRound.cs`, `WhackMachine.cs`, `WhackHead.cs`, `WhackHammer.cs`, `WhackChestSeed.cs`,
  scores `Assets/Scripts/Save/WhackScores.cs`.
- **Where:** GAMESTAGES "Bonus Round PR", after "Green Path Arrive - Playroom" (the Playroom sinks: LR GO 4), before
  "Rooftop_ON". Spot `--Playroom--MiniGame--`. Sets checkpoint **CP Rooftop** first.
- **How it plays:** open the chest; the machine rises (13 holes, 3 rows, 90 deg fan, table 0.4 m). Grab **both**
  mallets = GO. A quick downward blow (1.2 m/s or more) whacks a head; hands do nothing. Each whack in a row makes it
  faster; a miss resets the combo.
- **Numbers (prefab):** 60 s. Heads every 1.0 s, up 1.4 s, 2 at once (+1 every 6 whacks, most 5). Normal head
  1 candy; gold 4% = 5 candies + 3 s gold frenzy (1 candy each); rainbow 2.5% = 8; time head 3% = +1..3 s;
  skull 10% = -3 candies, combo lost, knocks the mallet home. Payout = candies x whacked / (whacked + missed).
  Best score on the board (save slot). No EXP. Same 2 songs as the sparring.
- **Christmas:** heads are white snowballs with faces; board still says "WHACK-A-PUMPKIN".
- **Don't** run Set Up Whack-a-Pumpkin (it rebuilds the old 20-hole machine).

### 4. Back Road Runner (tutorial endless runner)
- **Code / prefab:** on `Assets/Prefabs/Bases/Rooftop_Base_Z.prefab`: `Assets/Scripts/Runner/BackRoadRunner.cs`,
  `RunnerRoad.cs` (made at run time), `BackRoadLook.cs`, `BackRoadSide.cs`, `RunnerSky.cs`; death
  `Assets/Scripts/Menus/DeathGlass.cs`.
- **Where:** the START rooftop, south arm, while GAMESTAGES is in "Stage 1 - The Start". Walk south past z -20: the
  wall sinks, a road rolls out, a "THE BACK ROAD" board (once per save). Step on the road = the giant Fat Pumpkin
  drops behind you and chases. Free, any time on the start rooftop.
- **How it plays:** no teleport, swing your arms; the road carries you 1.2 -> 2.2 m/s over 60 s. Dodge barrel rows
  (14 m apart -> 8 m after 500 m). Speed candies +0.1 m/s each (+2 at most). From 60 s barrels blow up and 2-3 bugs
  run down your lane: punch them; run into one = it jumps on your face until slapped.
- **End / numbers:** caught = no-loss death (the glass break), new run. Score = metres + 5 per candy (shared board).
  EXP 0.05 per metre + 0.2 per candy, 30 at most, paid at the next start.
- **Christmas:** snow road, lamps, bulbs, candy canes, pines, small tree, gifts.

---

## BUILT, BUT NOT IN THE GAME NOW (nothing starts them)

### 5. Paint Bees ("Special Stage 2")
- **Code / prefab:** `Assets/Prefabs/Bases/Paint_Bees_Round.prefab`, `Assets/Scripts/Bonus/PaintBeesRound.cs`,
  `PaintBee.cs`, `PaintBucket.cs`, `PaintHands.cs`, `PaintSplats.cs`.
- **Was:** the Playroom's bonus ("Bonus Round PR") until 2026-11-23, when Whack-a-Pumpkin took that slot. Now the
  scene uses it nowhere. (The menu Set Up Paint Bees Bonus would put it back in place of the whack: don't run it.)
- **How it plays:** stand on the ring; a giant slime drops on your head (stunned 3.5 s); red, blue and yellow paint
  buckets pop up. Dip a hand, swat the bees of that colour, on the beat of `Pumpkin_Pillow_Party` (100 BPM).
- **Numbers:** 90 s. Each bee 1 candy + 1 EXP; rainbow bee 10 candies + 5 EXP; on the beat +2 candies + 1 EXP;
  no stings = +10 candies. A sting is about 15% of a bee bite.
- **Christmas:** nothing; still Halloween pumpkin bees.

### 6. Daruma Bridge ("Special Stage 3", red light green light)
- **Code / prefab:** `Assets/Prefabs/Bonus/Special_Stage_3.prefab`, `Assets/Scripts/Bonus/DarumaStage.cs`,
  `Assets/Scripts/PlayGround/SpecialStage3Trigger.cs` (on `Fire_Woods_n_Cauldron`, gate 1).
- **Was:** gate 1's prize when the cauldron's pot burst. **Now gate 1 (Defend the Cauldron) switches it off on every
  win** (`CauldronDefence.cs` lines 1008, 1031, 1128: Seed At The End is on), so it never starts.
- **How it plays:** a narrow bridge far away (z 400), no teleport. Walk while the Giant Slime sings (green), freeze
  when it looks (red). Moving while it looks = 14 bomber slimes knock you off; a fall = back to the start + fall
  damage, the clock keeps going. Touch the slime to win.
- **Numbers:** 60 s. Win = 200 EXP + 42 candies (code value; the prefab's old "candies 30" is not used) + fireworks.
  Time out = the run ends.
- **Christmas:** nothing.

### 7. Slime Bowling (gate 2 until 2026-12-07)
- **Code / prefab:** `Assets/Prefabs/Bowling/Bowling_Arena.prefab`, `Assets/Scripts/Bowling/`.
- **Was:** gate 2. The Boxing Gate replaced it; the scene uses it nowhere. User idea 12-05: keep it as a "no-stress
  bonus stage" somewhere. (Menu "Gate 2 Back To Bowling" would make it gate 2 again: don't run it.)
- **How it played:** an X of 4 lanes on a dirt island, slime pins, 3 rounds against the Giant Flying Slime.
- Old pictures: `Exports/Bowling_Concept/Bowling_now_v3_sheet.jpg`.

---

## GATE STAGES (listed only; the user set the gates aside for now)
- **Gate 1 / Path 1: Defend the Cauldron** (`Play_Ground_Z`, `Scripts/PlayGround/CauldronDefence.cs`): cook 3 dishes
  of 70 s while monsters attack the pot (pot health 150), then the Fairy Ring last stand (`Gates/FairyRing.cs`) and the
  bow defence (`PotDivers.cs`, `MagicBow.cs`).
- **Gate 2 / Path 2: Boxing Gate** (`Prefabs/Gates/Boxing_Gate.prefab`, `Scripts/Gates/BoxingGate.cs`): pick
  EASY/HARD/EXPERT (4/6/9 seed pieces), 5 Pumpkin Men one at a time, then Super Man (3 knockdowns).
- **Gate 3 / Path 3: Ball Valley** (`Prefabs/BallValley/Ball_Valley.prefab`, `Scripts/BallValley/`): pocket 15 balls
  while the field shrinks over 300 s, then the Black Pumpkin Ball.

## Not special stages (normal flow, for the record)
Whack 6 / Whack 7 barrel pumpkins on the rooftop, the Jenga Tower (Playroom), the Pumpkin Tree defence, the picture
puzzles (optional, in rooms), the secret rooms, the end chest jackpot, the magic hat tables.

---

## IMPROVEMENT IDEAS (pick by code, e.g. "T1, W2, U1")

Nothing is built. Ideas are for the Christmas main game.

**For all bonus rounds**
- **A1 Tell the player.** I found no text that tells the player how a bonus round is earned. Add one line to the tip
  board ("Kill every enemy before you take the seed = a bonus round!") and a short "BONUS ROUND!" notice when it starts.
- **A2 Storage room bonus.** Room 1 (Storage) is the only room with no bonus round. Give it one, using a stage we
  already have (Paint Bees, Daruma Bridge or Slime Bowling: see U1).

**Totem Tower**
- **T1 Christmas floors.** The 6 floors are the same grey snowball (dull in the picture). Make them a stacked snowman
  tower: scarf, buttons, coal eyes on different floors, Santa hat on top.
- **T2 A song.** It is the only house bonus with no music. Give it a 90 s countdown song (the sparring/whack ones or a
  Christmas one).
- **T3 Floor counter.** The sign shows only seconds ("26"). Add "FLOOR 2/6" and a "+12 s" pop when a floor breaks.

**Pumpkin Sparring / Boxing Snowman**
- **S1 A Christmas ring.** Today he fights in the open Playroom. Add 4 posts + ropes with fairy lights round the spot
  (Christmas only).
- **S2 A real K.O.** Only the clock ends it now. 3 knockdowns in one round = "K.O.!", early end + bonus candies.
- **S3 Earn check.** Play one real Living room round by hand (bot) to prove it starts when earned (open item).

**Whack-a-Pumpkin**
- **W1 Christmas heads.** Gold head = a wrapped present, skull = a lump of coal, time head = a bauble.
- **W2 Christmas machine.** Snow on the cabinet edge, coloured bulbs round the board, title "WHACK-A-SNOWMAN" at
  Christmas (a theme row).
- **W3 Christmas song** for the 60 s (now the same 2 jigsaw countdown songs as the sparring).

**Back Road Runner**
- **R1 Sparkles + fireworks** (the 2 road mock-up ideas from 12-09 that weren't built).
- **R2 Milestones.** Every 100 m a big "100 m!" over the road + a little candy shower.
- **R3 Santa's sleigh** flying over the road now and then (decor only).

**The unplugged ones**
- **U1 Bring one back** in the Storage room slot (A2): Paint Bees, Daruma Bridge or Slime Bowling.
- **U2 Christmas Paint Bees.** Paint the Christmas baubles: red/green/gold buckets, bees as ornament bees.
- **U3 Christmas Daruma.** The Giant Slime becomes a giant snowman that turns round; snow on the bridge.
- **U4 Leave them** as they are (no work).
