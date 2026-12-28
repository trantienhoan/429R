# The Last Tower (Gate 1): where it stands, and what is left for tonight

28 December 2026, stopped at 17:20 because the owner had to go. Briefs: [The Last Tower](../plan/game/429-Gate1-Last-Tower.md) and [Skills and hordes](../plan/game/429-Tower-Skills-and-Hordes.md) (the second one's numbers count).

**In one line:** the whole game is written and in the project, and it is switched **off**. The bow, the fall and the retry are tested. The hammer, the Arsenal, the enemies and the skills have each run once without an error, but are not finished testing. Nobody has worn a headset for any of it.

Everything below was done by a script in the Unity Editor. A script can't say how it feels.

## Start here tonight

Say to Claude: **"Go on with The Last Tower, docs/429-last-tower-progress.md."** Then it does these steps, in this order:

| # | Step | Done when |
|---|---|---|
| 1 | **The old Gate 1 games again.** Run `boards;bow;hammer` with `-tbTests` and compare with `runs/base/`. This comes first: 13 old files got small changes, and the old games have **not** been played since | Archery and Hammer still give 170 points, 12 hits, gold, 9 coins each; the boards are the same with the switch off; Arsenal tests 55 good; coin tests good (one more line than the 192 of before, now 9 first wins) |
| 2 | **The light that gets darker.** In my test the games got darker one after the other (light 0.30, 0.21, 0.11, 0.05, 0.03). Only the one started with AGAIN had 0.62 | The cause is found and it's clear if the old games have it too, see "Open questions" |
| 3 | **Sitting.** Only 6 of 28 arrows hit from sitting height (0.95 m), against 8 of 8 standing | The bow is in the test hand and all three supports can be hit, sitting and standing |
| 4 | **A whole round with each weapon,** by the bot, till the tower falls and to the end on foot: `play,bow,1`, and the same for the hammer and the Arsenal | A round from wave 1 to the end, no errors |
| 5 | **Coins, cash-out, records, leaving in the middle:** `cash;leave;tboards` | 2 coins after wave 3, once; no coins for leaving; TOP 3 kept for each weapon |
| 6 | **What it costs:** `cost` | Milliseconds with 0, 24 and 40 slimes, next to the gate's own slimes |
| 7 | **Halloween, and new pictures:** `halloween;kinds,halloween;christmas` | Both looks seen; afterwards `git status` shows nothing new |
| 8 | **The smaller open points** below | |
| 9 | Switch to **Trial**, a short part in the [playtest checklist](429-playtest-checklist.md), one line in [the story file](429-Story.md) (a side game, no lore), test files out, compile check | The task is finished |

The tests for steps 1, 5, 6 and 7 are written and only have to be run and looked at. Steps 2, 3 and 4 need a small addition to the test first: the light printed in the old games too, the bow held in the test hand, and whole rounds for the hammer and the Arsenal.

## Trying it yourself before that

1. Open the project. Not in Play: **Tools > 429 Game > Last Tower > Trial**.
2. Press Play, start a run, and wait till you can walk.
3. **Tools > 429 Game > Last Tower > Play It Now**. (Or go to Gate 1: it's the wide card under the others.)
4. Shoot the ring. That starts wave 1.
5. Back again: **Tools > 429 Game > Last Tower > Off**.

More in the same menu, in Play: `Start Wave`, `Break` (left, middle, right, all), `Crowd` (100 slimes, a merge to 50 health), `Skills` (Fire 5 + Blast 3, give a Bloom, Dragon's Breath now), and `What's Going On`, which writes health, merges and lanes to the Console. After any of these the round says TEST: NOTHING COUNTS.

I left it on **Off** and not on Trial, so that a test build made before tonight doesn't show a game that is only half checked.

## What is built

| Stage of the brief | Written | Checked |
|---|---|---|
| Before: today's Gate 1 games measured | yes | yes, before the tower came in |
| 1. Bow, Hoppers, three supports, the fall, 100 health on foot, defeat, again | yes | yes, standing. Sitting is open |
| 2. Infinity Hammer; Knight's Arsenal only when it is unlocked | yes | first run each; no full round yet |
| 3. One crowd for all slimes, merging | yes | rules: 89 tests good. In the game: one merge to exactly 50.00 health |
| 4. Rams, Flyers, Gifts, King, waves, score, records, coins, both looks | yes | waves 2 to 5 seen at Christmas; records, coins and Halloween not |
| 5. Fire, Blast, Dragon's Breath, level cards | yes | damage measured, 5+2 refused, 5+3 taken; cards seen |
| Lightning, Frost, the other Ultimates | no | the brief says to wait until you have felt the first one |

## Measured in Unity

**The bow and the fall** (standing, 1.6 m)
- Wave 1: 8 slimes. The first wind-up came 6.3 s after the start. 8 arrows, 8 hits, 255 points.
- The fall: dark after 1.60 s, then 2.20 m down in one fully dark frame, over after 2.11 s. No side step (0.000 m), the view's own position in the room unchanged (0.000 m). The same slimes with the same health afterwards.
- On foot, standing still: hit after 2.53 s (100 > 50) and after 3.43 s (50 > 0). In the rule tests it was 8.9 s; it depends on who is near when it falls.
- Your real health stayed 120, and no "hurt" was sent to the campaign.

**The hammer.** A direct hit beat a Hopper (20). The ones 1.57 m and 2.90 m away got nothing, as they should (the splash is 0.8 m). Wave 2: 28 thrown, 19 hit.

**The Arsenal.** Not on offer without the two Bronze medals, even when asked for; on offer with them. One cut across three slimes took 10 from each. A Flyer's bomb took 8 from a support after 2.6 s. The shield stops what comes from its front, not from the side, not 1 m beside it, and not a big hit with the small shield.

**The crowd.** 20 + 14 + 9 + 6 + 1 became one stack of 50.00 health after 0.56 s. With 100 waiting, at most 24 were out in 26 s (40 are allowed on PC), and all were drawn in one go.

**The skills.** The same six arrows into the same 20 slimes:

| Skills | Health taken |
|---|---:|
| none | 120 |
| Fire 1 | 201 |
| Fire 5 | 1,439 |
| Fire 5 + Blast 3 | 1,634 |
| the same with Dragon's Breath | 4,192 (2.6 times as much; the brief wants 2 to 3) |

**Rules alone, without Unity** (`offline/build.py`): 89 good, 0 bad. Bots that only play the rules:

| Bot | Without skills | With skills |
|---|---|---|
| quick | all 30 waves | not tried |
| steady | tower falls in wave 7 to 9 | all 30 waves |
| slow | falls in wave 3 or 4 | gets 10 to 20 waves |

So with skills, a steady player isn't stopped by wave 30 yet. That is a fact for you to judge, I changed nothing.

**Before the tower came in** (17:00, `runs/base/`): Archery and Hammer 170 points, 12 hits, gold, 9 coins each; Arsenal tests 55 good, coin tests 192 good; board with the Arsenal locked `Archery, Hammer`, unlocked `Archery, Hammer, Arsenal`.

## Open questions

1. **The light.** In one test five games in a row had the light 0.30, 0.21, 0.11, 0.05 and 0.03. Only the one started with AGAIN had 0.62, which is the gate's own Christmas light (`christmasLight` in `Winter Range Settings.asset`). So something writes over the gate's light. My guess is the dark walk at the place where the test starts (`StoryDarkWalk.cs` or `GreenPathDarkness.cs` dims the light and takes the dimmed value for the normal one). The old Hammer picture also looks darker than the old Archery picture, so it may be older than the tower. Not proven. Check: print the light over three rounds of `range.bow` alone, and once from a place without the dark walk.
2. **Sitting.** The arrows to the left and right supports stopped after 1 to 3 hundredths of a second, beside the resting gloves and the hanging bow. The test shoots without holding the bow, so I think it is only the test. Not proven.
3. **One mark in the save.** After the Arsenal round the save had one line more: the tip `Tip.guard-up` counts as seen. Nothing else changed, and the game's own check found no difference. Check if today's Knight's Arsenal does the same.
4. **Merging is rare in normal rounds,** because the limit of 24 or 40 slimes is hardly ever reached. In 26 s with 100 waiting, only 24 of 40 were out. Look at how fast they are let in.
5. **The picture of all five kinds side by side** was taken too early, they were still growing. Take it again.
6. **The Knight's Arsenal in the test** never fought a whole wave.

## Good to know

- **The TOP 3 of Gate 3 doesn't exist here.** The brief says to copy it, but there is no such thing in this copy of the project or its history. It may be on your other PC. The tower has a small one of its own (`TowerRecords.cs`), for each weapon.
- **The left and right supports stand a little further out** than in the brief: (-2.9, 4), (0, 4.9), (2.9, 4) metres. Closer in, the deck's edge hides them when you sit.
- **Coins:** 2, 5, 9 and 14 for waves 3, 5, 10 and 15, only the highest. The first win pays 3 more, as in every game, so first wins are 27 in all now (24 before).
- **The three clovers lie by your feet** inside the wall, so they don't hide the supports, not when sitting either. For the shield, the bombs still come to the top of the wall.

## For whoever goes on

**Where things are.** In the project: `Assets/Scripts/Tower/` (21 files, plus `Editor/LastTowerMenu.cs` and `Editor/TowerTests.cs`), `Assets/Shader/TowerSlime.shader`, `Assets/Models/Tower/`, `Assets/Resources/Last Tower.asset`, and 14 lines `range.tower` in `Assets/Resources/Adventure Settings.asset`. Outside it: `C:/Users/Admin/Documents/429R_claude_backups/2026-12-28/tower/` with

- `new/`: the same code. **Change it here first,** the run script copies it in.
- `go.sh <name> "<steps>" [-tbTests] [-tbRules] [-tbSetup] [-tbLimit 300]`: compile check, waits for its turn with Unity, copies in the tower and the test files, runs Unity hidden, puts back `EditorStartupPrefs.asset`, frees the lock. Start it in the background. Results in `runs/<name>/`: `tower.txt`, pictures, `save_before.json`, `save_after.json`.
- Steps, with `;` between them: `boards`, `bow`, `hammer` (the old games); `grey`, `play,<weapon>,<seed>,<degrees off>,<seconds between shots>,<most seconds>`, `hammer1`, `arsenal1`, `kinds,<look>`, `cost`, `skills`, `cash`, `leave`, `tboards`, `halloween`, `christmas`.
- `play` shoots arrows only. For the hammer use the throwing in `Hammers1`, for the Arsenal the cut in `Arsenal1`, in `bench/ClaudeTowerBench.Tower.cs`.
- `offline/check.py both`: compile check with the test files. `offline/check_nobench.py both`: without them, as the project is now. `offline/build.py`: the 89 rule tests in 1 second.
- `hooks/hooks.py`: the changes in the 13 old files; `hooks/originals/`: those files as they were before.
- `uninstall_bench.sh`: takes the test files out of the project again. **Always at the end.**

**The 13 old files with small changes:** in `Assets/Scripts/Adventure/`: `AdventureSettings.cs` (new kind `LastTower` = 27, at the end), `GateGamesList.cs`, `WinterRangeSettings.cs`, `GatePicker.cs`, `ChoiceBoard.cs` (a wide card), `RangeSlime.cs`, `RangeHammers.cs`, `FieldArsenalGame.cs`, `Editor/ArsenalTests.cs`; in `Assets/Scripts/Coins/`: `CoinClaim.cs`, `CoinSettings.cs`, `Editor/CoinTests.cs`; and `Assets/Scripts/Combat/DamageVignette.cs`.

**Traps found today**
- A board ignores its keys for the first moment. A test has to try again until it takes.
- `csc_check.py` ends with "exit 1, 0 errors" until Unity has opened the project once more: Unity's file list still names the test files that are gone. `check_nobench.py` gives the real answer: 0 errors in both parts at 17:20.
- `git status` also shows new `Range_Present_*` prefabs, `WinterRangeMenu.cs` and `Winter Range Settings.asset`. They came in while I was working and are not the tower's. Leave them.
- The other session's test file `ClaudeFreeBench.cs` was in `Assets/Scripts/Testing/` at 17:15. It is not the tower's either.

**How it was left:** switch Off, the tower's test files out of the project, no Unity of mine running, the lock file empty, nothing committed.

## Switching it off, or taking it out

- **Off:** Tools > 429 Game > Last Tower > Off. The game is gone from the board; nothing else notices.
- **Out completely:** delete `Assets/Scripts/Tower/`, `Assets/Models/Tower/`, `Assets/Shader/TowerSlime.shader`, `Assets/Resources/Last Tower.asset` and the `range.tower` lines, and take the small changes in the 13 files back. Compare with `hooks/originals/` and don't just copy those over: other work may have gone into the same files since.
