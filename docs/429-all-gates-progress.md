# 429 | All gates, the Back Road and Clover Coins: progress

Plan: [429-All-Gates-and-Runner.md](429-All-Gates-and-Runner.md). Started 2026-12-25. Gate 1 is built by another session: [429-gate1-range-progress.md](429-gate1-range-progress.md). The tests at the end: [429-final-test-run.md](429-final-test-run.md).

Originals, drafts, tools and test bench: `C:/Users/ADMIN/Documents/429R_claude_backups/2026-12-25/all_gates` (`before`, `draft`, `tools`, `tests`, `pictures`).

## Where it stands

| Step | State |
|---|---|
| 1 Baseline | Done, numbers below |
| 2 Clover Coins | In the project. 114 file and number checks, then in Play: payments, failed writes, slots, Switch Slot, a save from before the coins. All good |
| 3 Gate 2: Boxing Arena, Fight Club | Played through in the Editor: Arena won and lost, the whole 180 s Club, coins once each |
| 4 Gate 3: Ball Valley, Snow Bowling | Played through in the Editor: Peaceful, Battle with the black ball, three bowling rounds, coins once each |
| 5 The Back Road by itself | Entry, turning back, catch, finish, leaving, RETRY and HOME are good |
| 6 Gate 1's coins, the acceptance list | Coins are connected. The list is worked through as far as a bot can, results below. The whole test run: [429-final-test-run.md](429-final-test-run.md). For the owner: the build `Builds/429_PCVR_2026-12-25` and [429-playtest-checklist.md](429-playtest-checklist.md) |

Everything goes through the lock: `tests/take.sh "<what for>"` waits for it, `tests/play.sh` starts Play, `tests/run.sh "<commands>"` runs, `tests/reload.sh` takes in a changed bench, `tests/stop.sh` ends.

## Results, 25 December 2026 (Editor, a bot, no headset)

A bot raises punches, arrows and balls itself, so its times and scores say that a game works, not how hard it is.

| Game | Played | Coins (match + extra + first win) | Main thread: usual, 95% under, worst | Batches |
|---|---|---|---|---|
| Archery | A whole minute, 49 slimes | 6 + 0 + 3, once | see Gate 1's note | |
| Infinity Hammer | A whole minute, 32 slimes | 6 + 0 + 3, once; AGAIN and SWITCH WEAPON pay nothing | see Gate 1's note | |
| Boxing Arena, Easy | Six fighters, won | 10 + 0 + 3 | 5.5, 6.8, 26.7 ms | 112 |
| Boxing Arena, Hard | Won, 8 knockdowns | 15 + 0 + 3 | 5.4, 6.7, 8.6 ms | 121 |
| Boxing Arena, Expert | Lost on purpose | 0, "NO COINS YET" | 5.6, 6.9, 8.5 ms | |
| Fight Club, Hard | The whole 180 s, 40 knockdowns | 10 + 8 + 3 | 5.3, 6.4, 7.4 ms | 116 |
| Ball Valley, Peaceful | Six in | 5 + 0 + 3 | 5.3, 6.4, 27.4 ms | 108 |
| Ball Valley, Battle | 15 and the black ball | 20 + 0 + 3 | 5.9, 7.6, 29.8 ms | 93 |
| Snow Bowling | Three rounds won | 15 + 1 + 3 | 5.1, 6.4, 8.4 ms | 108 |
| Back Road | Caught at 344 m | 5 + 0 + 3 | 4.9, 6.0, 7.9 ms | 87 |
| Back Road, a long run | Finished past 1,600 m | 25 + 0 + 3 | 5.2, 6.5, 32.8 ms | 112 |

The old games before this work: 4.8 to 6.2 ms, 95% under 5.7 to 8.1 ms (Baseline, below).
Each time: the campaign's save the same afterwards but for its time stamp, Practice clean, no coins for looking at the results, HOME or AGAIN.

A second read of the new code found five bugs, all mended: after pressing LANES the new lane stood empty and gave free strikes; "Other Games" in the pause menu sent the player home while a game's first board was up; only the first blue ball split; the Champion's belt stayed in the air after the gate's board closed; a finished Back Road run stayed open for good if the player walked home past its results.

### Twenty tries in a row, without going home

Counted after each try, between two tries. A leak would climb.

| Game | Objects, try 2 and try 20 | Meshes | Materials | Memory in all | Coins |
|---|---|---|---|---|---|
| Ball Valley, Peaceful | 2688, 2686 | 1286, 1286 | 3727, 3745: one more each try. Mended, and since then 3823 on each of 4 tries | 2060, 2061 MB | 5 each time |
| Snow Bowling | 2814, 2814 | 1224, 1224 | 3711, 3711 | 2056, 2058 MB | Once each time |
| Fight Club | 2786, 2793 | 1230, 1230 | 3730, 3730 | 2055, 2056 MB | 18 each time |

### Coins for the time they take

The first win adds 3 once for each game and slot. "A minute" is worked out from the length the game is meant to have; the bot's own times are far too short to use. Real numbers come from `Playtest/Clover_Coins.csv` when people play.

| Game | Coins | Meant to take | Coins a minute |
|---|---|---|---|
| Archery, Infinity Hammer | 4, 5 or 6 (3, 7, 11 slimes) | 1 min | 4 to 6 |
| Boxing Arena | 10, 15 or 20 | About 3 min | 3 to 7 |
| Fight Club | 10, and up to 8 for knockdowns | 3 min | 3 to 6 |
| Ball Valley, Peaceful | 5 | 1 to 2 min | 2.5 to 5 |
| Ball Valley, Battle | 20 | 3 to 5 min | 4 to 7 |
| Snow Bowling | 0, 6, 11 or 15, and 1 each for a strike and a spare | About 3 min | 2 to 6 |
| Back Road | 2, 5, 10, 18, 25 at 100, 250, 500, 1000, 1600 m | 20 s to 5 min | About 5 |

## The plan's acceptance list (section 8)

"Editor" is a bot in the Unity Editor. "Open" is not done yet or can't be done by a bot.

| # | Asked | State |
|---|---|---|
| 1 | Baseline, switches, both themes | Done. Halloween only by changing the theme while the game runs: the rooftop, the ring's fighters and the bowling island keep their Christmas look that way |
| 2 | Wallet before the games: limits, rounding, first wins, a finish sent twice, another slot, a failed write | Done: 114 checks without Play, then in Play |
| 3 | A scored minute with each weapon, a full Arena, 180 s of Fight Club, both Ball Valleys, three bowling rounds, the road | Done, Editor, every one paid once |
| 4 | Slot states: new, before and after the first meeting, a save from before the coins, gate shut, paid, after the first win | Editor: a new slot and one that has met the Fairy, gates shut and paid, one payment, the same after a reload, a save from before the coins; and a slot that has won, where the freed Fairy's board shows only bought gates, each asks with its two games, a game starts and HOME comes back to her |
| 4 | Home and Retry many times, pause, leaving in the middle | Done, Editor: pause holds every game still, leaving pays nothing, 34 of 35 quick leaves (the 35th was two test runs at the same time) |
| 4 | Headset off, battery out, the game without focus | Open: needs a headset |
| 4 | No old challenge can be reached; the Adventure still reaches its ending | Done, Editor. The three old roads are closed and only the start goes on from there. A bot played the whole Adventure from the start to the ending and back to the rooftop in 27.6 minutes, with all three bonus rounds, no shortcut and 0 warnings or errors in the console (`Exports/Tests/PlayThroughBot_2026-12-25_0406.md`) |
| 5 | Main thread, garbage, number of objects, 20 tries | Done, Editor, tables above. Graphics card and dropped frames: open, needs a headset |
| 5 | Seated and standing, left and right hand, off centre in the room | Open: needs a player |
| 6 | 10 matched tries for each level | Open: needs players. The log for it is in the build |
| 7 | This note | Done |

## Switches

| Switch | Off means |
|---|---|
| `gate2`, `gate3` in `Assets/Resources/Gate Games.asset` | That gate's cards say they aren't there now. The old challenges never come back |
| `road`, same file | The Back Road as it was before 25 December: caught there is a normal death |
| `pay` in `Assets/Resources/Clover Coins.asset`, and one for each game | Nothing is paid; what's in the files stays |

## The old challenges

Owner, 25 December 2026: they're removed, not moved, and no switch brings them back. `RetiredGates` takes their three roads out of GAMESTAGES as the scene loads (in memory). The other ways in are taken out by the Gate 1 session. A save never stood inside a gate (there's no checkpoint in one), so an old save that was closed in a gate goes on from its last checkpoint as before; one closed on the rooftop after a gate finishes its tree and boss.

Steam achievements that can't be earned any more: GATE_CAULDRON, GATE_BOXING, GATE_VALLEY, ALL_GATES, SLIMES_HARD, SNOWMAN_BRIDGE, BOWLING_ALL, and the GATES_WON count. Nothing is taken from anyone who has them.

## Read through before it went in (25 December)

A second pair of eyes read the changed shared files. Mended: Ball Valley's first board came back for ever after a pick; the Fairy's board could send the player to Gate 2 or 3 with nothing there any more (now every gate asks with its two games, or says "Closed for now."); every RETRY on the Back Road left wall boxes behind (thousands after 15); the world's edge stayed open if the scene was loaded again during Snow Bowling; a catch during "Leave the Run" still paid; the road ended 50 metres on while its results were up; what was dropped on the road was gone afterwards.
Different from before with the Back Road's switch off: EXP from a run before the first meeting with the Fairy waits till after it.

## Baseline, 2026-12-25

- HEAD `46e53bbf`, 248 changed or new files (`baseline_status.txt`). Christmas is live. Free Play is on for everyone (`where: 2`).
- Gate 1: Defend the Pot (challenge), Shooting Slimes (extra), Free Play cooking, slimes, whack, bees, barrels 6 and 7, archery, gallery, toss, yard.
- Gate 2: Pumpkin Boxing (challenge), Snowman Bridge (extra), Free Play quick, workout, totem, bridge, draw, punch.
- Gate 3: Run and Snooker (challenge), Bowling (extra), Free Play valley, snooker, bowling, road.

Frame times of the game before any of this went in (Editor, no headset, main thread; never the headset's):

| Place | Usual | 95% under | Worst | Batches | Garbage a frame |
|---|---|---|---|---|---|
| Rooftop, four ways | 4.6 to 4.9 ms | 5.5 to 5.7 | 6.3 to 23.5 | 47 to 146 | 47 KB (the Editor's own) |
| Old Quick Fight | 5.1 ms | 5.9 | 7.4 | 97 | 47.5 KB |
| Old Ball Valley | 6.2 ms | 8.1 | 30.0 | 151 | 87.6 KB |
| Old Bowling | 4.8 ms | 5.7 | 25.6 | 50 | 46.5 KB |

## Clover Coins

- `Assets/Scripts/Coins`: Coin Settings (all numbers and switches), Coin Claim (what a finished game says, and the one calculator), Coin Book (the file), Clover Wallet (tickets, paying once, trying again), Coin Desk (watches Free Play), Coin Receipt, Coin Log.
- File: `Saves/<profile>/slotN.coins.json` and `.bak`. It carries the save's own id, which is new: `slotId`, the last field of the save file. Older saves get one the next time they are played.
- Save Manager: a new game gets a new id; deleting a slot deletes its coins; the first start's copy (demo, Local) copies them.
- Paid when the game itself ends, never by the results, AGAIN or HOME. The same try never pays twice, also after a restart.
- Read through by a second pair of eyes before it went in (25 December): the main paths hold; six rare cases mended (disk errors, a crash in the swap, an id read twice), each with a test in Coin Tests. One is left as it is: play here, then delete the slot in an older build and begin a new game there, and back here that new game finds the deleted one's coins.
- **Owner, in Steamworks:** the Steam Cloud rule for the save folder must also take `slot*.coins.json` and its `.bak` (with `*.json` it does). Not to be seen from the project.
- Trying out a build without touching a player's saves (`TestSaves.cs`): `Playtest.bat` beside the game plays in `Saves/_playtest`, slot 1 from `Tools/Playtest/playtest_slot1.json`; a bot starts it with `-testsaves` and plays in `Saves/_claude_test`.
- Menus: Tools > 429 Game > Clover Coins > Set Up Or Select The Settings, and Test The Files And Numbers (no Play).
- The coin: `Tools/CoinArt/build_coin.py` (eight-sided, emerald clover, 396 triangles).

## Gates 2 and 3

- Tools > 429 Game > Gate Games > Set Up Parts And Settings makes `Gate Games.asset`, the prefabs in `Assets/Prefabs/WinterSports` and the four games in Adventure Settings (`box.arena`, `box.club`, `sport.valley`, `sport.bowling`).
- `GameHud`: the one light board over a game (title, clock, count, bar, one line).
- Boxing: `SparringRound.Club.cs` (the match), `PumpkinBoxer.Manners.cs` (the five fighters and the Champion), `ClubGames.cs`.
- Ball Valley: `BallValleyGate.Club.cs`, `CaveFace.cs`. Snow Bowling: `SnowBowling.cs`, `SnowRack.cs`, `SnowPin.cs`. Both games: `WinterGames.cs`.
- Models: `Tools/SportsArt/build_winter_sports.py` (pin, hat, nose, grin, stand, crown, belt, cave face), all closed.
- Not built: a present that tumbles out of a cave (optional in the plan).

## Snow Bowling: how the snowmen fall

Measured with real balls down the lane, with the help a hand's throw gets (every bowl rolls 5 to 9 m/s and is steered to the front snowman). As first built, a throw knocked down 1.8 of 6 and never all: a dead-centre hit left the same four standing, and where the player aimed made no difference. Now:

| | First throw | Strikes | Spares | Racks cleared in two |
|---|---|---|---|---|
| Before | 1.8 of 6 | 0 of 15 | 0 | 0 |
| Now | 5.3 of 6 | 8 of 21 | 12 | 20 of 21 |

What changed: a hit snowman tumbles on into the next one (`domino`), a little of the player's own line is kept (`ownLine`, at most 22 cm at the front snowman), and the second throw is steered to the snowman still standing nearest to that line. All in Gate Games.asset, Bowling. The arena's edges used to destroy snowmen that fell over them, which stopped the game after round 1; now they come back for the next rack.

## Boxing Arena: the first five fighters are tougher (2026-12-27)

User: "Yes, tougher". The five before the Champion take 1.5 times the hits to go down (`arenaTougher` in Gate Games.asset; 1 = as before). The Champion, Fight Club, the
Knight's health and the coins are unchanged. Editor, a test boxer who never blocks on purpose and hits less hard than the user, one match each:

| Level | Before (stopped at 97 s) | Now (whole match) |
|---|---|---|
| Easy | 4-5 hits, 7-17 s a fighter | 5-8 hits, 12-15 s a fighter; won, 94 s of boxing, full health at the end |
| Expert | 3-10 hits, 9-21 s a fighter | 13-15 hits, 20-34 s a fighter; lost to the Champion after 169 s of boxing |

Hard wasn't run. Not in the headset yet.

## The Back Road

- `BackRoadRunner.Solo.cs`: candies and a running Knight on the arm's sign, a gold line that starts the run, the giant's hop and laugh instead of a death, results with RETRY and HOME, Finish and Leave in the pause menu.
- The distance table of the plan was mostly built on 24 December (`Back Road Pacing.asset`); it isn't changed.

## The Knight look on every board

| Board | How |
|---|---|
| All boards to choose on, results | `ChoiceBoard` (was there) |
| Counting while playing: Boxing Arena, Fight Club, Ball Valley, Snow Bowling, Back Road | `GameHud` |
| Coins and balance | `CoinReceipt`, over the results, only what is in the file |
| Back Road: the arm's two boards, START, the milestone signs | Emerald panel and the Knight's letters, `BackRoadRunner.Solo.cs` |
| Painting booth, its fight board, the sparring heads' words | Coloured as they wake up, `KnightSkin.cs`; the prefabs are unchanged |
| Gate signs, tree plaques, the Fairy's board, Gate 1's games | The Gate 1 session |
| `BoxingGate`, `GateRun`, `FairyRing`, `CauldronDefence`, the old valley and bowling signs | Retired, no player sees them |

## What the plan says that the live project doesn't

- All three seals cost 1 Boss Seed. There is no choice of seeds.
- A paid seal flies off (`RocketAway`); there is no stone debris.
- Free Play's own floor puts a real-time lamp over every range.
- There was no persistent id for a save slot.
- The bowling arena's three lanes were already ahead of the player.
- The menu's "about four minutes" for Ball Valley: the song is 300 seconds.
- EXP from a Back Road run on a new save would have skipped the first meeting with the Fairy.

## Changed files

New files are marked +. All under `Assets/Scripts` unless a folder is given. Gate 1's own files: [429-gate1-range-progress.md](429-gate1-range-progress.md).

| Phase | Files |
|---|---|
| Clover Coins | + `Coins/*` (CoinSettings, CoinClaim, CoinBook, CloverWallet, CoinDesk, CoinReceipt, CoinLog, Editor/CoinMenu, Editor/CoinTests), + `Assets/Data/Coins`, + `Assets/Resources/Clover Coins.asset`, + `Save/TestSaves.cs`; `Save/SaveManager.cs` (the slot's id, deleting and copying) |
| Shared by all games | + `Adventure/GateGameSettings.cs`, `GateGamesList.cs`, `GameHud.cs`, `KnightSkin.cs`, `RetiredGates.cs`, `Editor/GateGamesMenu.cs`, + `Assets/Resources/Gate Games.asset`; `Adventure/AdventureSettings.cs`, `FreePlay.cs`, `FreeGame.cs`, `GatePicker.cs`, `ModelLook.cs`, `Assets/Resources/Adventure Settings.asset`; + `Assets/Resources/FairyBoard/Gate_2_*`, `Gate_3_*` |
| Gate 1's coins | `Adventure/FreeGamesField.cs`, `WinterRangeSettings.cs` |
| Gate 2 | + `Adventure/ClubGames.cs`, `ClubShelf.cs`, `Bonus/SparringRound.Club.cs`, `PumpkinBoxer.Manners.cs`; `Adventure/FreeGamesBoxing.cs`, `Bonus/SparringRound.cs`, `PumpkinBoxer.cs`, `BoxerPick.cs`, `FaceWorkshop/FaceBooth.cs`, `FaceBout.cs` |
| Gate 3 | + `Adventure/WinterGames.cs`, `BallValley/BallValleyGate.Club.cs`, `CaveFace.cs`, `Bowling/SnowBowling.cs`, `SnowRack.cs`, `SnowPin.cs`, `SeasonPaint.cs`, + `Assets/Models/Winter_Sports`, `Assets/Prefabs/WinterSports`; `BallValley/BallValleyGate.cs`, `Bowling/BowlingStage.cs`, `BowlingBallSupply.cs`, `PlayGround/BowlingRollAssist.cs`, `Locomotion/FallEdge.cs` |
| The Fairy's line (owner, 2026-12-24) | `Story/StorySeedSettings.cs`: no "Please... find me..." after the first win |
| Back Road | + `Runner/BackRoadRunner.Solo.cs`, + `Assets/Data/BackRoad`; `Runner/BackRoadRunner.cs`, `RunnerGiant.cs`, `RunnerShow.cs` |
| Build and tests | + `Steam/Editor/PcVrBuildMenu.cs`, + `Tools/Playtest/playtest_slot1.json`; `Testing/Editor/PlayThroughBot.cs` (the main game only: the gates have no way through any more) |

Nothing here is in `2 Game Scene.unity`, and no .blend file was changed: the games are made while the game runs.
