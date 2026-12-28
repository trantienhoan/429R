# Knight's Endurance: what is built and what was measured

2026-12-27. Plan: [429-Knight-Endurance.md](../plan/game/429-Knight-Endurance.md).
Tested in the Unity Editor only. **Not tried in a headset yet, neither on PC VR nor on a Quest. It is switched on.**

The Back Road is a secret, so this is one too: it shows only on the results of a run, nowhere else.

## What the player gets

- Every 1,000 active metres on the Back Road, all runs together, are one level: 1% more walking speed in the Adventure, for good. 25 levels at most (25,000 m, +25%).
- Active metres are the metres the player really played, the same ones the coins go by. A stretch of standing still counts for nothing.
- Caught and Finish the Run both count, also with a shield or another help. Leaving, walking back to the rooftop and practice count for nothing.
- Metres after level 25 are still counted.
- It belongs to the save slot. It stays after a death, a new run and a victory. A deleted slot begins at 0 again.

## Where it counts

| Place | Walking speed |
|---|---|
| The Adventure | With the Endurance |
| The Back Road, from the moment it opens to HOME, also after RETRY | Without, so all runs are fair |
| The gates' games, Free Play, Dreamland, practice, bonus rounds, stages without stats | Without |

It is added to the Move Speed stat, not multiplied with it. Webs, hits and the boong slow the player as before.

Speed with everything: the Move Speed stat can reach +40%, so with 25 levels the Knight walks at 1.65 of the normal speed.

## The numbers and the switch

`Assets/Resources/Clover Coins.asset` > Endurance:

| Setting | Now | What it does |
|---|---|---|
| `on` | on | Off: normal walking at once, no row, no new metres. Nothing saved is lost |
| `metresEach` | 1000 | Metres for one level |
| `levels` | 25 | The last level |
| `speedEach` | 0.01 | 1% a level |
| `coinsPastTheTop`, `coinsEach` | off, 1 | The plan's option: a coin for every full 1,000 m after the last level. Off |
| `icon`, `sound`, `volume` | Winged Boot, `levelup.wav`, 0.3 | The row's picture (new, drawn for this) and an existing sound |

## Saves

The metres are kept with the Clover Coins, one file per slot (`slot<N>.coins.json`), written in one go with the coins of the same run. So a run can't be counted twice, and a level can't come without its run.

- **Old saves load as they are.** Coins, first wins and receipts stay, the metres begin at 0. Older runs are not added afterwards.
- The file becomes version 2 at the next payout or counted run.
- **After that, an older build shows this slot's coins as locked.** Nothing is lost: the newer build reads them again.
- If the file can't be written, the row says "Saving progress..." with the last saved total, the game tries again, and the same row then shows the result.

## Where it is in the code

`Assets/Scripts/Coins/Endurance.cs` (sums, level, where it rests), `EnduranceRow.cs` (the row), `CoinBook.cs`, `CloverWallet.cs`, `CoinClaim.cs`, `CoinReceipt.cs`, `CoinSettings.cs`, `CoinLog.cs` (saving with the coins), `Level/PlayerLevel.cs` (the speed), `Runner/BackRoadRunner.cs` and `BackRoadRunner.Solo.cs` (rests on the road, the results), `Adventure/ChoiceBoard.cs` (room for a row), `Adventure/DefenceNow.cs` (its log line). No scene or prefab was changed.

## What was measured (Editor, throwaway save)

**File tests:** 183 good, 0 bad (menu Tools > 429 Game > Clover Coins > Test The Files And Numbers). In them: the sums, the same run settled twice, a full disk, old receipts cleared away after 64 runs, separate slots, a real version 1 file, both switches off.

**Walking speed** (1.00 = normal):

| Metres | Move Speed stat | Speed |
|---:|---|---:|
| 0 | none | 1.00 |
| 7,000 | none | 1.07 |
| 25,000 | none | 1.25 |
| 0 | full (+40%) | 1.40 |
| 25,000 | full (+40%) | 1.65 |
| 25,000 | full, high on a boong | 1.155 |

| Walking with | Normal | Level 25 | Level 25 and full stat |
|---|---:|---:|---:|
| Stick (`DynamicMoveProvider`) | 1.000 m/s | 1.250 | 1.650 |
| Swinging arms (`ArmSwingMoveProvider`) | 1.500 m/s | 1.875 | 2.475 |

- Really walked, level 25 against level 0: stick 1.2499, arms 1.2500 times as far.
- Setting the speed 100 times in a row adds nothing up. After webs and hits it goes back to the right speed.
- Asking for the bonus 100,000 times: 9.8 ms, no memory used.

**Fair runs:** with the same input for 4 seconds of the chase, the player's own distance was the same at level 0 and level 25: 4.014 m with the stick, 5.101 m with the arms. The road's own pull differs a little from run to run, with or without the Endurance.

**Runs, each played in the Editor:**

| Run | Result |
|---|---|
| Finish the Run, 960 + 45 m | Level 1, no coins (under 100 m), first win still to come |
| Caught at 320 m | 1,280 m, +8 coins |
| Leave, or back to the rooftop | Nothing written |
| Standing still | 13 m on the counter, 0 active metres |
| Practice | Nothing |
| With a pick-up | Counted. Only its own list of best runs changed |
| Outside the top ten | Counted. The list of best runs stayed as it was |
| RETRY | Normal speed again on the road, only its own metres in the row |
| HOME | The Adventure's speed is back |
| The disk is full, then works again | Waits, then the same row shows it, one cheer |

**Kept through:** a game over and a new run, a real death, a victory and the new run after it, other slots, closing and starting the game (Play stopped and started again). A deleted slot begins at 0 m and normal speed.

**The row** was looked at in pictures: one level, several levels, the last level, nothing gained, saving, saved late, caught, with the Halloween look and with the old plain menus.

## Not seen yet

- Nothing in a headset: **PC VR and Quest are both open.** Above all, whether +25% (and 1.65 with a full stat) feels comfortable.
- The last boss's own ending was not played for this: the test jumped to the end state and gave the signal that the opened chest gives.
- The two long results in the pictures (2,100 and 2,200 m) had their metres set by the test. The longest run really run was 320 m.
- Restarting was tested by stopping and starting Play, not with a build.
