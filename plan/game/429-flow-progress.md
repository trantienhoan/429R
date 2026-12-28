> Reference copy • [Open current project source](../../docs/429-flow-progress.md). If the files differ, use the current source.

# 429 · Shorter Adventure and three replayable gates: progress

Plan: [429-Adventure-and-Gates.md](../../docs/429-Adventure-and-Gates.md). Started 2026-12-23 (from commit `74c6b17f` plus the uncommitted work of 2026-12-22).

**Switch:** `Assets/Resources/Adventure Settings.asset`, field *Where* (or Tools > 429 Game > Adventure > Off / Editor Only / Everyone). It stands on **Editor Only**: a build plays the old game until you flip it. *Off* is the whole rollback: the scene, its FSMs and both barrel prefabs are not changed; the new road is laid over GAMESTAGES in memory as the scene loads.

## Where it stands

| Phase | State |
|---|---|
| P0 trace | done (tables below) |
| P0 quiet rooftop, saves, offers, rest stop, shorter tree | built; checked in hidden Editor Play runs |
| P0 whole-run and gate runs | see "Runs" |
| P1 gate picker, Free Play, Home or Tree | built; every game and every gate end checked in hidden Editor Play runs |
| P1-P2 rooms, hats, powers | built; every variant and all six powers checked in hidden Editor Play runs |
| P2-P3 repeat visits (range, gallery, toss, yard, punching bag, snooker cue, medals, gate corners) | built; each one checked in hidden Editor Play runs |
| P4 | future plan only (bottom of this page) |

Nothing here has been checked in a headset or on a Quest.

## P0 trace: what each old state did and who does it now

### Main route, Playroom to boss

| State (GAMESTAGES) | Side effects | Goes on when | New owner |
|---|---|---|---|
| Bonus Round PR | SetCheckpoint CP Rooftop; Play Bonus Round (Whack_Round, `--Playroom--MiniGame--`) | the round ends, or it wasn't earned | same state; the offer (play / small reward) is asked inside Play Bonus Round |
| Rooftop_ON | builds Rooftop_Base, clears the playroom, gates up, music | FINISHED | same state, now to **Rooftop Rest** |
| Rooftop_ON PG | the same for the three gate paths; The_Seed is already true | FINISHED | same state, now to **Rooftop Rest** |
| Prepare_Whack_6 | SetCheckpoint CP Rooftop; `OpenUp` to $Rooftop_Base Info; props holder `--Rofftop_Whack_Pumpkin_6--` on | FINISHED | Rooftop Rest does all three; the barrel places under the holder stay off, and come back on when it ends |
| Whack 6 | spawns the bees and barrels | GAMESTAGES bool `whack_6` (Bee_Boss_PumpkinButt dead) | not on the road; the state is still there |
| Just Wait | 1.5 s | FINISHED | not on the road |
| Prepare_Whack_7 / Whack 7 | the second set of barrels, more bees; its chest gives Seed_Whack | bool `whack_7` (Bee_Boss dead) | not on the road; Seed_Whack now comes from the pedestal, as the player plants |
| Damage The Lid | SetCheckpoint **CP Boss**, wait 4 s. It does not damage the lid itself: Seed_Whack sends `Damage` to $Lid's Info | FINISHED | same state, entered only after PLANT THE SEED was pressed twice |
| Wait For the Punch | waits for the tree and the rooftop's own FSM | bool `BOSSPUNCH` | same |
| clean it, BOSS | cleans up, the boss | boss dead | same |

Rooftop FSM (`Info` on Rooftop_Base): `Roof_Start` grows the tree and plays Rooftop_Song (180.0 s); it goes to `Call Boss` on the song's end or a dead tree, waits 7.2 s, then sets `BOSSPUNCH` and `GiantSmash`. The new *Tree Seconds* (120) only fades the song and sends that FSM its own `FINISHED`; `BOSSPUNCH` is never forced.

### Rewards and seeds

| Thing | What it really is |
|---|---|
| Whack 6's chest (`Treasure_Chest_and_Seed_CULUA`) | one of: a spider boss, a small spider, a Seed_Bracer. Nothing the run needs, so nothing was moved |
| Whack 7's chest | `Seed_Whack`: sets The_Seed, heals, gives +1 Yellow_Seed, sends `Damage` to the lid. Now made once, when planted |
| Pieces the tree counts (Seeds Into Soil) | 5 gear bools + The_Seed; a gate's *Gate Pieces* replaces that count; *Bonus Pieces* are added; never fewer than the Yellow_Seeds carried |
| Main run | 6 pieces: tree 345 x 1.2 = 414 hp, the same before and after |
| Gate run | The_Seed is already true: no second seed is made; one Yellow_Seed for the pedestal's seed, then the lid's `Damage` |

### Gates

| Gate | Path | Ends through |
|---|---|---|
| 1 | Clean for Path 1, Demo? Path 1, Path 1 ON (waits for 4 gear bools + The_Seed) | CauldronDefence (2 places) to GateExit.Begin |
| 2 | ... Path 2 ON | BoxingGate to GateExit.Begin; Gate Boss Finale is the older end |
| 3 | ... Path 3 ON | BallValleyGate, ShootingSlimesStage to GateExit.Begin |

GateExit.Begin raises `GateWon` at once (achievements), eats The_Seed after 20 s if it wasn't, fades to black and waits for the new Rooftop_Base. So a choice has to be asked **before** Begin.

### Baseline (bot, diagnostic only)

2026-12-22 20:30, god mode, ten shortcuts: 32.8 minutes, 2,286 punches, 1,360 m walked, 13,637 damage "taken". Rooftop barrels (Prepare_Whack_6 to Damage The Lid): 463 s. Tree: 150 s until a shortcut. Boss: 150 s until a shortcut. These say nothing about how hard or tiring it is for a person.

## P0: what was built

- **Quiet rooftop** (`RooftopRest`): no barrels on the road. Plant the Seed (two presses), heal, Get a Rest, or go home. The pedestal hands over the one Seed the barrels' chest used to give.
- **Bonus offers** (`BonusOffer`): Totem Tower, Sparring and Whack-a-Pumpkin ask first: play, or a small reward (20, 6 and 15 candies). Never both.
- **Rest stop** after the Bedroom: no clock, one heal a run.
- **Shorter tree**: 120 s instead of 180, by fading its song. The boss still waits for the tree's own signal.
- **Run save** (`AdventureRun`, inside the slot's own file): route, picks, what has been paid.

Files: `Assets/Scripts/Adventure/` AdventureSettings, AdventureRun, AdventureFlow, FlowPatch, AdventureActions, ChoiceBoard, ModelLook, RooftopRest, BonusOffer, Editor/AdventureMenu. Small edits: PlayBonusRound, SeedsIntoSoil, CheckpointActions, ReviveActions.

Tuning (Adventure Settings): Tree Seconds, the three small rewards, Sparring Health Share (1 = as before).

## P1: what was built

- **Gate picker** (`GatePicker`): stand in a gate's circle for 3 s and a board asks: the Challenge, or Free Play, or not now. The Fairy's cards open the same board. Walking off closes it; a gate never starts by itself.
- **Free Play** (`FreePlay` and one small class a game). It takes a picture of the save, refuses every campaign gain at its source, holds GAMESTAGES still, and compares the save again on the way out. If a single line differs, nothing more is saved in that session and the Console says what.
- **Home or tree** (`GateEnd`): after a gate's Challenge the board asks: the extra stage, the tree, or home. Home shows how many pieces are left behind and wants a second press. The win counts once either way.

| Gate | Challenge (as before) | Free Play |
|---|---|---|
| 1 | Defend the Pot, then Shooting Slimes | Cooking, Shooting Slimes, Whack-a-Pumpkin, Barrels, More Barrels, Paint Bees |
| 2 | Pumpkin Boxing, then the Snowman Bridge | Quick Fight, Workout, Totem Tower, Snowman Bridge, Draw Your Opponent |
| 3 | Run and Snooker, then Bowling | Ball Valley, Peaceful Snooker, Bowling, Back Road |

Whack 6 and Whack 7 live on here as Barrels and More Barrels: copies of the scene's own fights, with the originals untouched.

Files: `Assets/Scripts/Adventure/` FreePlay, FreePlayAside, FreePlayBests, FreeGame, FreeGamesBoxing, FreeGamesHouse, FreeGamesGates, GateEnd, GatePicker. Small edits: PathGate, BoxingGate, GateBossFinale, GateExit, CauldronDefence, BallValleyGate, ShootingSlimesStage, SparringRound, PumpkinBoxer, WhackRound, BackRoadRunner, StoryFairyBoard, FallOutOfWorld.

Tuning: Adventure Settings > Gates (switches for the picker, home or tree, and asking about the extra; each game's words, place and medals).

### P1 tests (hidden Editor Play, throwaway profile, Steam off)

| What | Result |
|---|---|
| Picker | asks after 3.0 s on the circle; walking off closes it; "not now" isn't asked again until you step off and on; after all of it the normal gate Challenge still starts |
| Ten Quick Fights in a row, left every way (again, other level, home, pause menu, in the middle of a round, other games) | pass, the campaign the same after each (179 saved values compared) |
| Every other game once: Cooking, Shooting Slimes, Whack-a-Pumpkin, Barrels, More Barrels, Paint Bees, Workout, Totem Tower, Snowman Bridge (won and lost), Draw Your Opponent, Ball Valley (won and lost), Peaceful Snooker, Bowling, Back Road | pass, the campaign the same after each. Played by their own test buttons or by thrown hits, not by hands |
| Gate 1, 2, 3 won, then **Home** | pass. SURE is asked first, the win is raised once, the start rooftop is clean, Free Play can start |
| Gate 2 won, the Snowman Bridge played and lost, asked again, then **Tree** | pass: 5 pieces, 345 hp, the pedestal stands |
| Each gate's extra stage **won**, asked again: gate 1 then tree, gate 2 then home, gate 3 then tree (afternoon, with P2 and P3 in) | pass: 5 + 2 pieces (483 hp), 4 + 3 left behind and none waiting for the next tree, 5 + 6 pieces (759 hp); the win raised once each |

Found by these runs and fixed: Barrels woke the campaign's own bees; the player lost 55 health on the way home from the Back Road; Ball Valley broke loose things on the start rooftop; Paint Bees never started because the player stood outside its ring; **Home left the gate's Seed pieces in the inventory although the board said they stay behind**; the results board was too small to read; Whack-a-Pumpkin waited for its chest before showing the result.

Not tested: hands, reach, comfort, how readable the boards are, a real Quest. Bowling and the Back Road were started and left, not played to their end.

## P2: what was built

- **Room variants.** Each room now holds one of these: one encounter with its own way to win it, then the room's normal pumpkin and a shorter enemy wave. The rooms as they always were are in the draw too.

| Room | Variant | What you do | Tired (1 light to 3 heavy) | Enemy wave after | Candies |
|---|---|---|---|---|---|
| Storage | as it was | | 2 | 4 | 0 |
| | BOX MOUNTAIN | dig him out of a pile of boxes | 2 | 3 | 10 |
| | BARREL SURPRISE | hit 6 heads that pop out of the barrels | 1 | 3 | 10 |
| Bedroom | stuffs, as it was | | 2 | 8 | 10 |
| | chaos, as it was | | 3 | 8 | 25 |
| | PUMPKIN PARTY (as it was, now named) | | 2 | 8 | 15 |
| | PILLOW FIGHT | knock 6 down with pillows | 1 | 6 | 15 |
| | THE IMPOSTER | which of the four laughs? A wrong one lets a spider out | 1 | 6 | 20 |
| Living Room | stuffs, as it was | | 2 | 7 | 10 |
| | chaos, as it was | | 3 | 7 | 25 |
| | THE GIANT | one big pumpkin instead of a swarm | 2 | 1 | 25 |
| | BARREL AMBUSH | hit 10 heads, with one wave of 3 bees | 2 | 5 | 20 |
| Playroom | THE TOWER (Jenga), as it was | | 3 | 7 | 0 |
| | TOY FORTRESS | break the 4 glowing blocks | 2 | 7 | 15 |
| | PAINT PANIC | dip a fist and match the colour, 8 times | 1 | 5 | 15 |

- **Who picks.** Storage and Playroom: the run's own seed number. Bedroom and Living Room: you, by lifting one of two hats with a card over each (name, one line, reward, risk). Fortress and Paint do not lead to Jenga.
- **Rules of the draw** (`RoomPlan`): no two heavy rooms in a row, never both barrel encounters in one run, at least one light room, what the last runs had comes up less, and the room as it always was is the way out when nothing else fits. The same run offers the same after a quit. A save's first run is as it always was.
- **One of three Magic Candies** after each of the first three rooms: CHAIN ZAP, DEEP FREEZE, BIG SHOVE, BUBBLE, CANDY MAGNET, SWEET HEART. They last until the run ends, work for both hands, and sleep in bonus rounds and Free Play.

Files: `Assets/Scripts/Adventure/` RoomPlan, RoomSets, Encounter, EncountersHouse, EncountersPlay, HitTarget, RunPowers. Small edits: AdventureFlow, AdventureSettings, AdventureMenu, StaggeredSpawn, Blast, BonusRound, SpiderBrain, GreenPathSettings, FloatSubtractRandom, FloatAddRandom.

Tuning: Adventure Settings > Rooms (each variant: on or off, weight, tired, wave, candies; first run as it was; how much less a repeat comes up) and > Powers.

Rollback: one variant's *on* off and it never comes; *Variants* off and the rooms are as they were; *Two Hats* off and the seed picks everywhere.

### P2 tests (hidden Editor Play, throwaway profile, Steam off)

| What | Result |
|---|---|
| The draw, 100 runs with a reload in each | 0 against the rules, 0 different after the reload, 0 the same as the run before, 66 different combinations |
| The draw, 1,000 runs | 0 against the rules, 1 the same as the run before, 103 different combinations |
| All eight new variants, each in its real room | won; the pumpkin comes out; the wave is as set; candies paid once |
| The Giant | 364 health, gone after 10 s of test hits, doesn't come back |
| Three candies, two hats | the same three after a quit; never offered twice; the pick is kept |
| All six powers | each does what its card says; a new run has none |
| Frame time in the new rooms (main thread, this PC's Editor) | median 3.6 to 4.9 ms, 95% under 7.5 ms; memory made each frame about 6.6 KB |

Found by these runs and fixed: the Imposter's decoys stood on colliders kilometres wide and threw the real pumpkin up to 119 m; a room's candies were also paid when you died or quit in it; the encounters' bugs were the old prefabs without a brain and only stood there; the hat card's picture covered its title.

Known: pocket candies are lost at every death (your rule), the ones a room paid too. Its card doesn't promise them again.

Not tested: hands on pillows and paint, how clear the Imposter's laugh is from one side, how tired it makes a person, a real Quest.

## P3: what was built

| Gate | New in Free Play | How it goes |
|---|---|---|
| 1 | **Archery** | standing, sliding or flying targets, or all; 60 seconds or no clock; the bow is the game's own |
| 1 | **Shooting Gallery** | a minute of pumpkins, bottles and ghosts on three rails; hitting the Fairy costs 10 |
| 1 | **Kitchen Toss** | throw what lies round you into three pots; the lit one gives more |
| 1 | **Smash Yard** | stacks of boxes, barrels and furniture; a new one comes when the last is down. Glowing barrels go BANG and never hurt you. At most 45 loose things: the oldest bits go first |
| 2 | **Just Punch** | the club's man hangs on a rope (your own drawn face if there is one), says ouch and laughs. Counts left and right, hits in a row, the fastest hand and a *game score*. A harder hit gives nothing extra |
| 3 | **Peaceful Snooker** | now with a broom to push with if you'd rather not use fists, and a board: SET THEM UP AGAIN, DONE. The balls lie still until something hits them |

- **Medals and bests**: bronze, silver, gold on the results board, one best for each game and setting. Only a look: no candies, no Steam.
- **Gate corners** (`GateLobby`): while a gate's board is up, a shelf with one small pumpkin for each game (gold, silver, bronze or dark), a few props, and a pan: **BANG IT** starts your last game again. The corner is only there while the board is.
- Quick Fight, Workout (rounds 1/3/5/endless, 30/60/90 seconds, breaks 10/20/30, four tempers), solo Bowling and the Back Road came with P1.

Files: `Assets/Scripts/Adventure/` FreeYard, FreeGamesRange, FreeGamesFun, GateLobby. Small edits: AdventureSettings, FreeGame, FreePlay, FreePlayBests, GatePicker, FreeGamesHouse, FreeGamesGates, ModelLook, ChoiceBoard, RoomSets, AdventureMenu, Fist (IsLeftHand can be read), BallValleyStage + Tuning (Spawn Clear: 0 in the campaign).

Tuning: Adventure Settings > Games (target size, how many are up, pot size and mouth, most things in the yard, the barrels' bang, how tall the bag is, the corner's props) and > Gates > each game's medals. **The medal scores are first guesses, not balanced.**

Rollback: *Lobby* off takes the corners away; a game's *on* off takes it off the board.

### P3 tests (hidden Editor Play, throwaway profile, Steam off)

| What | Result |
|---|---|
| Archery, gallery, toss, yard, punching bag, snooker with the broom: each started from the gate's board, played by thrown hits or shot arrows, finished, home | pass; 179 saved values the same after each |
| Smash Yard, six stacks smashed at once | never more than 45 loose things; 12 barrels went off, health 120 before and after |
| Three corners, and one bang on the pan | pass: the last game starts |
| Ten Quick Fights, ten yards, ten archery rounds in a row | memory 545 MB before, 546 after; colliders 167 before, 165 after; the rooftop's frame 3.2 ms before, 3.5 after (this PC's Editor, median) |

Found by these runs and fixed: everything loose fell through the Free Play floor (it was only a teleport floor); the yard's clean-up took the start rooftop's own furniture away; hits in a row in Archery ended by themselves; the punching bag swung a metre into your face and stood in front of its own results; a broom or hammer put down was taken away after less than a second (now 6); a snooker ball could drop in right on you.

Not tested: hands, throwing, reach, comfort, a real Quest. GPU time can't be measured in a hidden run.

## Runs

All runs are hidden Editor Play runs on throwaway profiles with Steam off. A bot's times and hits say what the game does, never how hard or tiring it is for a person.

| Run | What it was | Result |
|---|---|---|
| 2026-12-23 09:01, `Skipped` | whole main run, no shortcuts, both offers answered "small reward", start to the boss | Start to BOSS in 20.7 min with **0 forced states**. Neither barrel fight ran. Both offers left their stage. The tree started once (6 pieces, 414 hp). Rooftop Rest 7.3 s, Damage The Lid 4.0 s, tree 128.2 s. **Then failed:** 720 s in BOSS without beating it |
| 2026-12-23 10:07, `Played` | the same with both bonuses played; the bot hits the boss from the front | Start to BOSS in 22.6 min, **0 forced states**, both bonuses played and left, one rest stop, one tree (6 pieces, 414 hp). **Then failed:** the boss was at 426 of 1,090 health after 720 s |
| 2026-12-23 10:43, `GatesEnd` | each gate's yard (with the gate's own test buttons: a bot can't cook, box or roll), then rooftop, tree, boss and ending without any; the bot now stays on the boss | **All three gates to the ending and back on a clean start rooftop. The boss died by hits alone each time** (727, 1,310 and about 1,300 health; 319, 355 and 494 s). No forced state after a yard. One tree and one seed each (345 hp from 5 pieces) |
| 2026-12-23 16:22, `Skipped` as a second run (P2 in) | the whole main run with the new rooms in the draw, both bonuses answered "small reward" | **Start to the ending and back at the start in 21.9 min, 0 forced states.** Start to BOSS 17.7 min. Room by room 91, 186, 262, 232 s; tree 128 s; boss 180 s. One new room came (Barrel Surprise) |
| 2026-12-23 16:47, `Played` as a second run (P2 in) | the same with both bonuses played and new rooms in the draw | **Start to the ending and back at the start in 24.1 min, 0 forced states.** Start to BOSS 17.1 min, bonuses included. Box Mountain, The Imposter, chaos living room, Paint Panic: 112, 145, 188, 195 s; tree 128 s; boss 345 s |
| 2026-12-23 17:12, `GatesEnd` after P2 and P3 | the three gates to the ending once more | **Not finished: stopped at 17:31, we were moving.** Gate 1 went from its yard to the ending and a clean start (boss 279 s). Gate 2 had answered "tree" and was at the tree. Gate 3 wasn't reached. To be run again |

Why the boss stood in both: the bot, not the game. In the first run it always hit the boss's middle, and that is the pumpkin butt, whose Hit Zone lets a fifth of the damage through. In the second it hit the right part, but went for every small bug first, and the boss's punches keep making new ones. It now stays on the boss and gives one hit in four to a bug that is right on it. The gates run then beat it three times out of three. The main road and the gates share everything from Rooftop Rest on, so that part is proven for both. The two whole main runs of the afternoon then went all the way to the ending.

What the short road leaves lying about when the boss comes: 70 things (74 and 92 on the old road, 2026-12-22). Among them are 10 candy baskets and 3 weapon boxes from the same prop set as before; the barrel fights used to break most of those, so a player now has them for the boss.

Bot seconds in that run (6 rooms, 2,706 punches, 1,641 m walked, 4 teleports):

| Room | Hat table | Stage pumpkin | Enemy wave | Way out |
|---|---|---|---|---|
| Storage | 9.7 | 3.0 | 102.7 | 12.1 |
| Bedroom | 16.2 | 3.6 + 29.3 | 156.5 | 12.4 |
| Living Room | 22.2 | 7.2 + 21.5 | 190.7 | 11.8 |
| Playroom | - | 4.7 + Jenga 57.8 | 299.6 | 15.7 |

The enemy waves are 750 of the 1,240 seconds: that is where the shorter waves of the room variants (P2) take time off.

The same bot on the road before and after P2 (seconds until the boss, both bonuses played):

| | P0 and P1 only (10:07) | with the new rooms (16:47) |
|---|---|---|
| Start to BOSS | 22.6 min | 17.1 min |
| The four enemy waves | 750 s (09:01 run) | 450 s |


## For the headset (nobody but a person can say these)

1. Old road and new road on two separate rested days, same gear: minutes, effort 1 to 5 after each room, effort before the boss (aim: 3 or less), would you play again.
2. The pedestal: is PLANT THE SEED in reach standing and seated? Do two presses feel safe or slow?
3. The two hats: before lifting one, say what you think you'll get. If that's wrong, the card is wrong.
4. The boards: readable, both hands, touch and ray, seated.
5. Free Play: ten Quick Fights in a row. Anything still in a hand, any sound still going, any place you can't teleport from?
6. The green path: the whole walk is still on every run, as you decided on 2026-12-22. *Direct Green Path* in the settings makes it short from the second run on (straight to the doorway, 10 m of hallway instead of 36). Off until you say so.
7. Quest: frame time in the Playroom variants and the destruction yard.

## P4: later, not built

One at a time, each behind its own switch, only after P0 to P3 have been played in a headset.

| Gate or room | Idea | What it leans on |
|---|---|---|
| Gate 1 | chain-reaction archery; other gallery weapons | the range and gallery games of Free Play |
| Gate 2 | training pads; survival boxing | Quick Fight, Workout |
| Gate 3 | Last Ball Standing, Crazy Physics, Time Attack, giant golf, sandbox rules | Peaceful Snooker's local rules |
| Adventure | haunted furniture, giant bedroom, moving decoys, pinball | the room variants' list: a new one is one more entry and one Encounter class |
| Powers | ice plus heavy = shatter; floating lightning | only when the six candies are stable |
| Steam | leaderboards | kept apart from all of this |
