> Reference copy • [Open current project source](../../../docs/room-rewards/TEST_LOG.md). If the files differ, use the current source.

# Room rewards: what was tested (2026-12-24)

Throwaway saves only (`_test_bot`, `_claude_test`), deleted afterwards. The user's own save files are byte for byte the same as before the tests. Log lines: `wallet_log.txt` (its one "Exception: TEST" line is made on purpose).

## 1. Editor, without Play: 201 of 201 checks passed

Earlier rounds: 185 of 187 (two misses, a slip in the test itself), then 187 of 187. The 14 checks added later cover the new-run bug below; on the code without its fix 9 of the checks failed.

| What | Result |
| --- | --- |
| 27 Wraps, Pillow Fight won | 42, on disk too, claim in the same save |
| Same room again, and after 3 reloads | nothing more, sign promises nothing |
| All 15 room variants | sign = payout: 0/0, 10/1, 15/2, 20/3, 25/4 |
| The 3 bonus takes (20, 6, 15), then again | paid once |
| No inventory when the room is won | owed 15, kept over a reload, paid once |
| Owed at the very start or at a game over | paid first, then the new run or the half |
| Only 3 of 15 fit | 3 paid, 12 owed, then paid |
| Save file locked | old file whole, 42 written later, not added twice |
| Asked again, a save asked for, or an error half way | paid once, no half save |
| Practice, no slot read, game already over | refused, nothing changed |
| Game over, then the same room in the new run | paid again, as a new run should |
| Slot 3 paid | slot 2 untouched |
| A save from before (no "owed") | loads as it was |

Losses, each with 0, 1, 15 and 42 Wraps (kept: 0, 1, 8, 21):

| Way | Wraps |
| --- | --- |
| Clover, direct revive, victory, quitting while standing | all kept |
| All skulls, no coins left | half, once, also when settled twice and after 2 reloads |
| Quit with the coins in the air | half, once, also after 3 reloads |
| Re-Dream with the coins in the air | half, once |
| Shop's spent and collected numbers | unchanged |

## 2. Editor in Play, no headset (a test driver plays)

| What | Result |
| --- | --- |
| Pillow Fight really won, 27 Wraps (6 times, once with reduced motion) | 42 in the pocket and on disk; "ROOM CLEARED / +15 WRAPS / Balance 42" |
| Quit at 42, start again, ask for the same room | still 42, "already paid", no chest, no receipt |
| Death with 42, 15, 1, 0 Wraps, a clover | all kept |
| The same with all skulls, and with no coins left | 21, 8, 1, 0 kept; the claims are empty and a new run starts |
| Real quit at 92 with the coins in the air | 46 after the reload, once |
| A death that costs nothing (what the Back Road's catch uses), 15 Wraps | 15 kept, no line; the catch itself was not run |
| Practice switched on | pays nothing, takes nothing; a Free Play game itself was not run |
| Signs and bonus board, old look and Clover | right numbers, no text over its edge |
| Magic candy board, pause menu, Level Up menu during the receipt | the receipt moves above the board; hides under the menus and comes back |
| Receipt | no raycast target, no collider |
| Chest, seated eyes at 1.5 m | 0.70 m under the eyes, 0.62 m ahead; candies 0.40 m to each side, 0.47 m ahead, 0.48 m under the eyes |

Frame time (Editor on this PC, pictures off; Unity's own work is in these numbers, so not a headset result):

| Moment | Worst frame |
| --- | --- |
| Quiet spot, nothing happening | 5.9 ms |
| Payout with its save (the call alone) | 8 to 9 ms |
| Quiet spot, 4 candies made in one frame | 23.2 ms; now one candy a frame (not measured again in a quiet spot) |
| Pillow Fight, the moment of the win | 42 ms, with the bug wave starting at the same time; then 9 to 18 ms |

## 3. Found and fixed on the way

- **A game over did not always start a new Adventure run** (from before this work, depends on Unity's start-up order): the claims stayed, so the next run's rooms would have paid nothing. Fixed in `Checkpoints.cs`.
- A room won just after a confirmed game over still paid, over the HEE HEE. It is refused now.
- The open lid hid the receipt, and flying things knocked the candies away. Both fixed.
- After all skulls the coins' dark veil lay over "7 Wraps lost". The line is drawn over it now, like the HEE HEE.

## 4. Not tested

- Headset: reach when seated, reading distance, both eyes, grabbing the candies with real hands, comfort, frame time.
- PC build and Quest build: none was made.
- A real Back Road catch, a whole Free Play game, a real victory and a bonus round played to its end, in Play (the money side of each is checked in part 1 or 2).
- Classic Storage and Jenga pay 0 and show no receipt: checked in part 1 only.

Pictures: `01_hat_signs.jpg`, `02_bonus_board.jpg`, `03_pillow_fight_won.jpg`, `04_game_over.jpg`.
