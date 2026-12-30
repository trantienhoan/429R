# 429 | Pass 5: where it stands

**Done the same evening on the K: PC. The results are in [429-Grips-Pass-5-for-GPT.md](429-Grips-Pass-5-for-GPT.md).** What follows is the note from the afternoon, when the work was going to move to another PC. It didn't. Its table and its "not started" are out of date.

Written 30 December 2026, evening, on the K: PC. The brief is [429-Grips-Pass-5.md](429-Grips-Pass-5.md). The owner asked to stop here and go on with it on another PC.

**In one line:** the runaway that freezes Unity is found, nothing is fixed yet, and the other five points have not been started. No game file was changed in Pass 5.

## Before anything else

1. **Passes 1 to 4 of 30 December are not committed.** On the K: PC they sit on top of `d5aef00f`: 71 changed files and about 65 new files and folders. They reach the other PC only after a commit and a push from the K: PC. This note and the test tools are part of that.
2. On the other PC: pull, let Unity import, check for 0 errors. `plan/game/429-Grips-Pass-4-for-GPT.md` must be there, and Tools > 429 Game > Weapons > Grip Trials > Compare In Play must exist. If not, the push is missing: don't start.
3. Close Unity on the K: PC. It still holds about 10 GB from the test. The scene has no unsaved changes.

## The six points

| Point | State | Next |
|---|---|---|
| 1. Freezes, memory | **Runaway found and reproduced. Not fixed** | Part below |
| 2. Metal chair, two hands | Not started | Part 5 and question 1 of the Pass 4 report. GPT wants it held where the player touches it. That goes against Pass 4, which always puts the back post in the hand, and the glove trial (`HandOnHandle`) with it |
| 3. Slim hammer and broom | Ready since Pass 4, off in the game | Only check again that Compare In Play still works |
| 4. Bat, glove off | Not started | Known from Pass 4: after some handovers the drawn glove is 114 mm off, because the hand is past the end of the handle |
| 5. Shield proposal | Not started. **GPT's suggested values are missing** | They are not in the brief, and a search for "absorb" in `plan/`, `docs/` and the K: PC's Downloads found none. Ask the owner for them. The measured numbers are in part 3 of the Pass 4 report. A proposal only, nothing built. The Last Tower keeps its own numbers |
| 6. PC VR build, checklist | Not started | Last, after 1 and 2 |

## 1. The freeze

**Cause, read in the prefabs:** a small pumpkin (`Items/Breakable/pumpkin_Z`) drops the same pile as the big bag (`Items/Broken_Stuffs/pumpkin_bag_drop`), and that pile makes three new small pumpkins. So every small pumpkin that breaks gives three more, without an end.

**A second fault feeds it.** The small pumpkin picks a random look from all its 12 children, but three of those are not looks: `Attach`, `Smoke_Blast` and `Pumpkin_bag_drop_pos`. Its FSM "Pumpkin" should skip them. The three Game Object Compare actions look at the variable `randomSpider`, which is always empty, instead of `randomPumpkin`. So:
- 3 of 12 have no look at all. Counted: 41 of 161.
- 1 of 12 switches on `Pumpkin_bag_drop_pos` and makes three more at birth, without being hit.

**Measured in Play, on the start rooftop, with a hard stop at 120 to 150:**

| Test | Result |
|---|---|
| 1 bag broken on the floor, 3 times | 3 small pumpkins each time, quiet for 5 s |
| 1 bag dropped from 1 m (twice), 3 m and 10 m | Does not break |
| 5 bags broken side by side, once | 24 small ones, quiet for 3 s, then **161 alive (222 made) at 3.6 s**. Hard stop |
| After that stop | My clean-up missed piles that were still opening. The chain went on without a limit: **3,387 alive, one frame of 12 s** |

**Memory:** the Unity process had 4.6 GB before Play, 8.4 GB during the chain and 10.6 GB after Play stopped. Leaving Play took over two minutes. Afterwards 306 small pumpkins that belong to no scene were still in memory, and unloading unused assets did not free them. Only closing Unity does.

**Pooling:** these three prefabs have none. Pieces and pumpkins are made and destroyed each time (read in the FSMs).

**Not known yet:**
- What sets the chain off after 3 quiet seconds. A guess: the small ones weigh 420 kg each, are made very close together and get pushed apart hard enough to break each other (a hit counts from about 10 m/s).
- Whether Pass 4's two freezes were this same chain. It fits well (the last thing in the test was a pumpkin bag, 11.5 GB), but it is not proven.
- The test "1 bag from 60 m" (`result-1-bag-60m.txt`) **doesn't count**: the chain above was still running into it. Do it again.

**This can happen to a player:** `Bases/Play_Ground_Z` puts two such bags in the PlayGround. `Adventure Settings` also names the bag as a prop for gate 2 (not checked if that one can break).

**Suggested fix, not built:**
1. Point the three compares at `randomPumpkin`. Then every small pumpkin has a look, and none bursts at birth.
2. A small pumpkin breaks into pieces but makes no new pumpkins. The bag still gives its three. That changes what the owner sees, so say it to them.
3. Then the same tests again: 1, 5 and 10 bags, plus the count of objects and memory before and after.

## Keep

- Everything from Pass 4, each with its own switch in Grip Trials.
- **For the candle remodel:** `m_FarAttachMode: 1` on `Candle_Land`, `Candle_Land_2`, `Lair_Candle_Green` and `Lair_Candle_Hang_Green`. Check it after every new export or prefab change. `Candle_Hang`, which GPT's candle brief also names, was left alone (still 0): Pass 4 found nothing that ships using it.
- No more grip changes for many things at once until the owner has played.

## Only on the K: PC, not in git

- GPT's candle brief: `Downloads/429-Cup-and-Candles.md` and `.zip`, from 16:02. Not started. Bring them along by hand if the candles are next.
- The copies from before each pass, for undoing: `Documents/429R_claude_backups/2026-12-30/`.

## Test tools

In [429-Grips-Pass-5-Tools](429-Grips-Pass-5-Tools/README.md).
