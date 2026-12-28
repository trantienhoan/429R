> Reference copy • [Open current project source](../../docs/429-final-test-run.md). If the files differ, use the current source.

# 429 | One test run at the end

Owner, 25 December 2026: build everything first, then test it all in one run. Each session adds its lines under its own heading and leaves the others alone.

**Tested while building, not postponed:** both assemblies compile, the new thing starts and ends once without errors, and anything that could harm a save (wallet, slots, old saves).
**Postponed to this run:** repeats, matched attempts, balance numbers, long bot runs, both themes, all save states, frame times.

**Approved by the owner on 25 December 2026:** go on through all phases without waiting for a playtest, make reasonable choices, and save the scenes and prefabs you change. Stop only for something destructive, a major design conflict or a blocker you can't solve.

**Saving:** change or save a scene or prefab only while `UNITY_LOCK.txt` has your name. Before saving, check that only expected changes are in it. Leave the owner's existing .blend files alone.

**Checkpoints:** after each major feature, `sh C:/Users/ADMIN/Documents/429R_claude_backups/2026-12-25/checkpoint.sh "what is finished"`. It puts the whole project on the local branch `checkpoints/gates-2026-12-25`; `main` stays as it is and nothing is pushed.

## Scene menus that were run
Write down every menu that changes the scene, and whether it is saved. Never reload the scene while unsaved changes from others are in it.

| Menu | Session | Run at | Saved? |
|---|---|---|---|
| Tools > 429 Game > Lair > Arrange Storage Room (moves only the snowball's spot on the south west wardrobe, `--MiniBedroom--/Pumpkin_1_Pos/2`, 25 cm into the room) | Lost snowball (429-Runner-Rescue) | 25 Dec 00:23 | Yes, 25 Dec 01:17, only this spot was new in it |

## Choices made without asking
| Choice | Picked | Other option | Where to change it |
|---|---|---|---|
| Spiders: may a fat one help the web shooter? (you said yes to a normal one) | No, never | Yes, as slow helpers | `IsNormalSpider` in `SpiderBrain.Gang.cs` |
| Spiders: may one within the player's reach help? | Yes, so helpers stay common, but about half the pairs break when you punch the helper | No: every pair played out, but only 1 of 10 shots with a small one alive had a helper | `PairUp` in `SpiderBrain.Gang.cs` |
| Spiders: how far a helper may stand from the shooter | 3.5 m | 2.5 m, as the plan says | Pair Range in `Assets/Resources/Adventure Spiders and Bees.asset` |
| Boxing: how many knockdowns, and how strong the Champion hits | One each, then three; the Knight has 120 health for the match and gets 30 back after each fighter | Any | Gate Games.asset, Rivals and Knight Health |
| Snow Bowling goals (rounds 1, 2, 3) | One lane 1, 2, 2 racks; two lanes 2, 3, 3; three lanes 2, 3, 4 | One set of goals for all | Gate Games.asset, Bowling, Goals |
| Snow Bowling start | Straight in on one lane, a small LANES button beside the stands; round 1's clock starts with the first ball | A board first | `SnowBowlingGame` |
| Snow Bowling: how the snowmen fall | A hit one tumbles into the next, so a straight throw takes about 5 of 6 and one in three is a strike. As first built a throw took 2 and never all | Harder: 0.35 | Gate Games.asset, Bowling, Domino |
| Peaceful's record | Fewest strokes, shown on the results only | A best on the card | `WinterValleyGame` |
| Slime Field: what counts for a medal | Slimes popped with the weapon in a whole minute (3, 7, 11). Fists, practice, presents and things count nothing; DONE early gives no medal | Points | Adventure Settings.asset, range.bow and range.hammer |
| Slime Field: presents | Every third hopping slime wears one; the first hit knocks it off for 5 points | Fewer, or none | `BoxEvery` in `RangeSlime.cs` |
| Slime Field switched off | Gate 1 and its tree say "Closed for now." (never the old games) | The old Free Play games | `WinterRangeSettings.Shows` |
| Gate 3's tree | A cue, a black 8 and two pins made by the menu (simple shapes, 128 to 368 triangles); the game's own "cue" is a broom | Your own models | `Assets/Resources/Gate Trees.asset` |
| Fairy's board, Gate 1's card | A picture of the slime field, one for each theme | The old "???" | `Assets/Resources/FairyBoard` |
| 30 more seconds for Battle's black ball | Built, off | On | Gate Games.asset, Valley, Black At Least |
| The Back Road by itself | Its own run, not a Free Play game (Free Play can't start before the first meeting) | A Free Play card | `BackRoadRunner.Solo.cs` |
| Coins on the Back Road | Only 50 m parts in which the player steered or ran | Every metre | Gate Games.asset, Back Road, Part/Steer/Runs |
| EXP from a run before the first meeting with the Fairy | Kept till after it (any EXP counts as having met the Fairy) | None at all | `PayExp` in `BackRoadRunner.Solo.cs` |

## Results of the run, 25 December 2026, 03:20 to 06:07 (Editor, bots, no headset)

| Part | Result |
|---|---|
| Main Adventure, start to ending | Whole, 27.6 min, all three bonus rounds played, 0 shortcuts, 0 console warnings or errors. The bot can't die and never dodges |
| How hard the rooms hit | A player who never dodges is hurt about 1.4 to 1.6 times as fast in the Bedroom, Living Room and Playroom as on 24 December at noon, before the roach, spider and bee work (17.5, 15.7 and 13.0 health a second, was 12.8, 9.7 and 9.1; one run each). The final fight isn't harder (49, was 64) |
| Old gate challenges | No way in: the three roads are closed, no board offers them |
| Gates 1, 2 and 3 | Every game to its end, paid once; each gate through its circle and through the freed Fairy's board; 20 tries in a row without growth. Numbers: [429-all-gates-progress.md](../../docs/429-all-gates-progress.md) |
| Gate 1's own tests | `trees`, `pay`, `trees2`, `fairy`, `loop`, `pc`, `early` with both weapons, `menu`: all ok |
| Final fight | Slot that has won: no jar, no lock, nothing shatters. Slot that hasn't: the jar is there and shatters |
| "Please find me" | Storage room's real piece, 06:14 to 06:18: before the first win she calls; after it the piece is silent. Both times it goes up in green smoke and the room moves on. On a slot that has won, the ending still speaks its own line. 0 bad. (This change went in during the run) |
| Bedroom spiders, bare fists | 9 waves, 96.5 s a wave, hit 89 times (before: 97.6 s, 86 times) |
| Bedroom spiders, medium and strong | Off > on: 48.3 > 45.4 s, 35.7 > 36.2 s |
| Storage spiders, bare fists and strong | Off > on: 29.2 > 30.7 s, 13.3 > 12.7 s |
| Every spider test | 77 ok. One round in one test found no helper; the same shows now and then in the first runs |
| Every bee test | 26 ok, none failed |
| The real Pop-Up Barrels | Barrels won in 16.7 s off and on; three bees down in 45.9 s with bare fists, 26.0 s strong |
| Frame times | 10 spiders 5.4 ms, 3 bees 5.0 ms, the same off and on |
| Lost snowball | 320 made in 16 kinds of room: 0 in a bad place, 0 rooms going on by themselves. 18 lost on purpose: all back with their health within 0.3 s. 15 chases: 15 broken by the player, no health lost. Lost twice, then broken: 10, 15, 20 and 15 Wraps, paid once |
| Wall check | Nothing behind a real wall counts as inside. Called outside though inside: storage 0, bedroom 60 (its doors), living room 123 of 7,981 (corners and one wall), playroom 0 (old 1,935) |
| Looked like a fault, but was the test | One Living Room row counted two snowballs: the jump skips the first chase, and that snowball comes 5 s after the room. The Living Room's wall check was all wrong when measured while its walls were still rising; with them up it's right |

**The build:** `Builds/429_PCVR_2026-12-25`, 787 MB, 0 errors. Started twice without a headset and without Steam: it reaches the health warning, no errors of the game in its log, the owner's saves untouched. Not played any further.

**Still not tested by anyone:** a headset; the whole look of Halloween (the theme menu changes project files, so the bot only switched the theme while playing); a graphics card's frame time.

## Editor tests to run
### Spiders and bees
Checked while building (25 Dec, 00:15): both assemblies compile, every spider test passes, a normal helper joins and its pair ends properly, no new console errors. Everything below is a repeat or a balance number.

**Start.** Write your line in `UNITY_LOCK.txt`, then in Git Bash (`export LOCKWORD="<a word of your lock line>"` if you aren't the Spider and Bee session):
```
T=C:/Users/ADMIN/Documents/429R_claude_backups/2026-12-24/spider_bee/tests
sh $T/redo2.sh 1     # test scripts in, compile, Play on _claude_test, held in the Bedroom (0 = Storage, 2 = Living Room)
```
`redo2.sh` stops Play and starts again: use it to change rooms. One test at a time ("BUSY" = one is still running).

| # | Room | Run | Compare with |
|---|---|---|---|
| 1 | 1 | `sh $T/go.sh "waves 1 1 3 fresh 6 on" 110`, then the same with `1 4 3` and `1 7 3` (nine waves, bare fists) | 18 waves on this code: clear 97.6 s (85.9-112.9), hurt 86 times (71-96), 3.3 web shots a wave; a helper in 15 of 18 waves, at 27 of 60 shots (small 12 of 16, normal 15 of 44) |
| 2 | 1 | `sh $T/go.sh "waves 1 1 3 moderate,strong 6" 150` (off and on) | Clear, off > on: medium 46.6 > 43.8 s, strong 35.4 > 32.1 s; a helper in 1 of 3 medium waves, none with strong |
| 3 | 1 | `sh $T/go.sh "spiders copycat,startle,fist,bat,miss" 110`; `"spiders hit,cancel,shooterdies,helperdies,helperhit,slowed,bones,off,excluded"`; `"spiders other,merge"`; `"spiders who,bitten,late,onehelper,justhurt,nfist,nmiss,nhit,nhurt,ndies" 150` | All "ok". A lone FAIL with `RareMolt` in its line is a test spider that turned rare: run that one again |
| 4 | 0 | `sh $T/go.sh "waves 0 1 5 fresh 6" 110` and the same with `strong` | Not run since the helper changes. Before them, off > on: bare fists 29.4 > 31.7 s, strong 13.9 > 13.5 s |
| 5 | 2 | `sh $T/go.sh "bees three,off,reuse" 110`; `"bees still,seated,lean,block,wall" 110`; `"bees wings,wingsdive,wingsshot" 110`; `"bees lethal" 60`; `"bees sting" 60` | All "ok". Only three, off and reuse were run after the helper changes (the bees' own code is the same) |
| 6 | 2 | `sh $T/go.sh "real 1 3 fresh 8" 150`, `"real 4 2 fresh 8"`, and both with `strong` (the real Pop-Up Barrels) | Barrels won in about 17 s off and on; three bees down: never in 90 s off, on 44.0 s bare fists and 25.8 s strong; health lost by a player who never dodges about 4 off, 29 on (of 120) |
| 7 | 2 | `sh $T/go.sh "perf spiders" 110`, `"perf bees" 110` | Editor only: main thread about 5-6 ms with 10 spiders and 4.7-4.8 ms with 3 bees, the same off and on |

**Never tested yet:** all of this under Halloween (3 and 5 again on that theme are enough), a full run from the start to the ending with spiders and bees on, Free Play on its own, frame time on the Quest.

**End.** `sh $T/done.sh` (shows the console errors, stops Play, takes the test scripts out of Assets, deletes the `_claude_test` save, compiles clean), then empty `UNITY_LOCK.txt`. It should say range 3.5, spiders True, bees True, asset dirty False, bench gone True, scene dirty False unless other work is waiting to be saved. "Failed to start Pipeline Server" in the console is old and harmless.

### Lost snowball
What changed on 25 Dec: the wall check (`RoomKit.BehindWall`) no longer counts the corner cobwebs as wall, so the room's snowball (Halloween: pumpkin) stays in its hiding places instead of being taken out of them.
Checked while building (25 Dec, 00:25): both assemblies compile, the storage room and the bedroom start, one snowball on each of their 11 spots stayed there with full health, no new console errors. Everything below is a repeat, or a room not run since the change.

**Start.** Write your line in `UNITY_LOCK.txt`, then in Git Bash (`export LOCKWORD="<a word of your lock line>"` if it doesn't say "Runner Rescue"):
```
T=C:/Users/ADMIN/Documents/429R_claude_backups/2026-12-24/runner_rescue/bench
uv run --python 3.12 python -I $T/build.py $T/RRBench23.dll     # must print 0; again after any code change
```
Press Play in Unity, wait 10 s, then `sh $T/final.sh rooms "start" 90`. It plays on `_claude_test` and refuses to run without your lock. One line at a time. If the first line you run in a Play isn't `start`, nothing works.

| # | Run | Compare with |
|---|---|---|
| 1 | `sh $T/final.sh rooms "room 0 classic\|grid\|webs old\|grid\|webs on"`, the same with rooms 1, 2 and 3 | "called outside" by the game's own plan, and by the old one: storage 0 (old 301), bedroom 60 (old 384, the rest is the thickness of its two doors). Living room and playroom: not measured yet, must be lower than their old number. "behind a real wall called inside" must be 0 everywhere |
| 2 | `sh $T/final.sh rooms "room 0 classic\|spawns 20" 150`, the same with rooms 1, 2 and 3 | 0 bad where made, 0 bad 5 s later, 0 false advances in all four. New: how many were taken out of their spot as they were made (`grep -c RETURNED` in the newest `traces/rooms/*spawns_20.txt`). Before the change storage 20 of 20, bedroom 11 of 20, living room 0, playroom 0; now 0 is right in all four |
| 3 | `sh $T/final.sh rooms "room 0 classic\|near 7 1234 0"` and `"room 1 classic\|near 7 1345 0"` (the player walks up to it) | It stays 4 s, then is down on the floor within 0.9 s of the player standing 1.3 m away; health the same, 0 rescues, "waits" |
| 4 | `sh $T/final.sh rooms "room 0 classic\|matrix fall,edge,behind young,hurt,held" 150`, the same with room 2 | Every line "still waits", the same one, the same health, back within 1.2 s. "behind" is the important one: a real wall must still count |
| 5 | `sh $T/final.sh rooms "room 1 chase\|chase 5" 150`, `"room 2 chase\|chase 5"`, `"room 3 chase\|chase 5"` | 0 of 5 went on with health left, each; no rescue costs health |
| 6 | `sh $T/final.sh rooms "room 0 storage.boxes\|spawns 20" 150`, and `0 storage.barrels`, `1 bedroom.pillows`, `1 bedroom.imposter`, `1 bedroom.chaos`, `1 bedroom.pumpkins`, `2 living.barrels`, `2 living.giant`, `2 living.chaos`, `3 playroom.fortress`, `3 playroom.paint`, `3 playroom.jenga` | 0 false advances and 0 bad places in each |
| 7 | `sh $T/final.sh rooms "room 0 storage.boxes\|pay"`, and `1 bedroom.pillows`, `2 living.barrels`, `3 playroom.fortress` (not `classic`: it has no game to pay for) | 0 Wraps while it is lost, then paid once: storage 10, bedroom 15, living room 20, playroom 15; the same room again 0 |

**Never tested yet:** a run played from the start (the rooms are reached by a jump), the Adventure switched off, quitting in the middle of a rescue, Halloween with the whole room in its look (2 again on that theme is enough).

**End.** Stop Play, delete the `_claude_test` save, `git restore Assets/PlayMaker/Editor/Resources/EditorStartupPrefs.asset`, then empty `UNITY_LOCK.txt`.

### Gate 1
Most of it passed on 25 Dec, 01:15; this is a repeat after the gates 2 and 3 work (`GatePicker`, `FreeGame` and `WinterRangeSettings` are shared). Numbers to compare: `docs/429-gate1-range-progress.md`.

**Start.** Your line in `UNITY_LOCK.txt`, then in Git Bash:
```
T=C:/Users/ADMIN/Documents/429R_claude_backups/2026-12-25/gate1_b/tests
uv run --python 3.12 python -I $T/install.py bench; sh $T/recomp.sh; sh $T/play.sh
```
Then `sh $T/go.sh "<run>" 55`, one at a time; every line starts with "ok", none with "FAIL".

| Run | What |
|---|---|
| `trees`, then `pay` | Hits, no seed, one payment, the circle and its board. Once per Play. On the rooftop first: `sh <pt.sh> $T/mv.cs 20`, 5 s later `$T/nc.cs` (`<pt.sh>` = `C:/Users/ADMIN/Documents/429R_claude_backups/2026-11-20/rooms/pt.sh`) |
| `trees2` | In the next Play, on the rooftop again: still paid after a reload |
| `loop`, `pc` | The two-hand hammer; the PC keys |
| `early range.hammer`, `early range.bow` | Practice and a fist count nothing, a present takes two hits, DONE early gives no medal |
| `fairy` | The Fairy's board and her Gate 1. She is there only once the boss was beaten: run `$T/beaten.cs` through `pt.sh` in one Play, then start the next |
| `menu` | The three gates' boards, and gate 1 "Closed for now." with the off switch |
| `round range.hammer`, `round range.bow` (90 s each) | A scored minute, AGAIN and SWITCH WEAPON |
| `break` | Frame times |
| `looks halloween`, `looks field` | Pictures in `gate1_b/shots` |

**End.** `sh $T/stopplay.sh` (deletes the `_claude_test` save), `install.py unbench`, `sh $T/recomp.sh`, `git restore Assets/PlayMaker/Editor/Resources/EditorStartupPrefs.asset`, empty the lock.

### Gates 2 and 3, Back Road, Clover Coins, Knight UI
**Start.** Write your line in `UNITY_LOCK.txt` with the words "All Gates" in it (the scripts refuse to run without them), then in Git Bash:
```
T=C:/Users/ADMIN/Documents/429R_claude_backups/2026-12-25/all_gates/tests
sh $T/play.sh        # builds the bench, starts Play on _claude_test, slot 3
```
Then one line at a time. Every line ends with "DONE, bad 0" when it is right. Logs in `$T/logs`, pictures in `all_gates/pictures/play`.

| # | Run | Right when |
|---|---|---|
| 1 | `sh $T/run.sh "wallet" 60`, then `"slots"`, then `"old"` after putting an old save in slot 3 | Every payment once; the same try again "Already"; a failed write is paid later, once; another slot refused; the campaign's save untouched |
| 2 | `sh $T/run.sh "retired" 30`, then `"gates" 120` | 3 roads closed, "next" the only way on from the start. Onto each gate's circle: only its two games and BACK, and BACK starts nothing; the same from the Fairy's board |
| 3 | `sh $T/run.sh "free box.arena level0" 400`, the same with `level1`, `level2`, and `level0 1 lose` | Six fighters, the Champion three times; lost: 0 coins; results, HOME, the save unchanged |
| 4 | `sh $T/run.sh "free box.club level0" 300` (the whole 180 s), and each of the six rivals | Ends at 180 s; the KO count on the HUD, the results and the coins agree |
| 5 | `sh $T/run.sh "free sport.valley peaceful" 200`, `"free sport.valley battle" 400` | Six in, 5 coins; the ball nobody touched comes back; 15 and the black ball, 20 coins |
| 6 | `sh $T/run.sh "free sport.bowling -" 400` | Three rounds, 0/6/11/15 coins and 1 each for a strike and a spare |
| 7 | `sh $T/run.sh "road catch 300 home" 200`, `"road finish 600 retry" 300`, `"road leave 150 -" 120`, `"road back 0 -" 60` | GAMESTAGES, story, health and the player's place as before; leaving pays nothing |
| 8 | 20 tries without going home: `sh $T/run.sh "free sport.valley peaceful 20" 1500`, the same with `sport.bowling - 20 quick` and `box.club level0 20 quick` | The number of objects at the end is the number at the start; memory doesn't climb |
| 9 | `sh $T/run.sh "perf 10" 30` on the rooftop, then 3 to 7 with their PERF lines | Main thread and garbage a frame against the rooftop's |
| 10 | 3 to 7 again under Halloween | Pumpkin pins, faces and parcels, no snow |

**Balance (10 matched attempts a level):** needs real players. Each finished or left game writes one line to `Playtest/Clover_Coins.csv` next to the Saves folder, with coins a minute (Editor and development builds). The bot's own lines are taken out again by `stop.sh`.

**End.** `sh $T/stop.sh`, `git restore Assets/PlayMaker/Editor/Resources/EditorStartupPrefs.asset`, empty `UNITY_LOCK.txt`.

### What's new in 429R
- Final fight on a slot that has won: no jar, lock or calls. On a slot that has never won: the jar shows and shatters.
- Room seed piece: "Please find me" before the first win, silent after it.

## Headset (the owner)
Yesterday's work has its headset points in `Assets/NOTES_Next_Time.md`, in the entries dated 2026-12-24.
