# Evening playtest of 28 December: what is built

From the owner's 12 wishes ([findings](../plan/game/429-Playtest-2026-12-28-Evening-for-GPT.md)) and [GPT's plan](../plan/game/429-Evening-Playtest-Action-Plan.md). Everything here was tested by a bot in the Editor. **Nothing was in a headset yet.**

| Wish | State |
|---|---|
| Green path gone in the new room | Built, on |
| One minion call a room | Built, on |
| Box Mountain with several piles | Built, on |
| Room games use the whole room | Built, on |
| Whack-a-Snowman table, light only on the board | Built, on |
| Permanent armor | See [its own note](429-permanent-armor-progress.md) |
| New boxes, bottles, broken candy | Built, on. Way back: Tools > 429 Game > Art > Castle Boxes And Bottles > Old Look |
| Bow | Changed by Codex, only checked here: [findings](../plan/game/429-Bow-Grip-Handoff.md) |
| Infinity Hammer | First trial, see below |
| Seven more hide-and-seek rooms | **On since 29 December** (the owner: "Turn them on"): [what was checked](429-review-rest-progress.md) |

## The switches

Tools > 429 Game > Adventure > Wide Rooms. One switch for each part; off is how it was before. "Next (Play Mode)" brings one room game up next. The numbers are in `Assets/Resources/Wide Rooms.asset`.

## Rooms

- **Arrival.** While the screen is covered the path, the hallway, the tube and their lights are gone. Checked from Storage, Living Room and Playroom: in the 3 seconds after landing (about 530 frames each) nothing of the path was left to see, and the covered moment lasts 0.06 s.
- **Minion call.** The first mini boss that calls uses up the room's one call. A second one, or one that comes back, stays quiet; the caller dying ends it. A new room has a new call. Gates, bonus rooms and the last boss keep their own rules.
- **Box Mountain.** Four or five piles in corners and along the walls, he is behind one, never the nearest. He laughs from there; after 12 seconds without progress a box at his pile shakes. Checked: 24 layouts, five piles each time, he was never behind the nearest one, he could not be seen from where the player starts, and no pile fell over or slid (120 piles). The bot found him in 11 seconds in a clean room (4 to 22), by looking behind the piles. Breaking all the wrong piles, or a blast, does not give him away; a hit, a look from near by or picking him up does.
- **Barrel Surprise** (Storage): 6 or 7 barrels, 1.5 to 3 m away. **Barrel Ambush** (Living Room): 8 or 9 barrels, 1.5 to 3.5 m away, two heads at once. Checked: 24 layouts each. No two barrels stand within one swing of each other (1.1 m at the least in Storage, 1.3 m in the Living Room). A walking bot won in 9 and 14 seconds.
- **Build It Back** (Playroom): the bridge is 5 m long, four gaps, a pile of blocks at each end. The bot carried four blocks in 11 seconds and walked 5 m.
- **Toy Fortress** (Playroom): a low fort at 2 m and a tower at 3.6 m, with balls to throw. The bot won with 6 throws.
- **Paint Panic** (Playroom): the slimes start 3.3 to 3.6 m away and come in over 13 seconds; paint balls hang beside the player. A bot that stands still and throws won in 8 seconds, before any slime came nearer than 3 m.
- **Take Cover** (Bedroom): the shoot comes up in two places, 2.4 m apart, with a warning first.
- **Under The Crates** (Storage): two near, one in a corner.

## Infinity Hammer, first trial

On: the next hammer is there at once in both hands, and one that hits is gone in a flash with a few splinters (0.12 s). One that misses lies in the snow for 7 seconds, as before. The Last Tower's hammers are not touched.

The same throws in three rounds of a minute each, old look against new:

| | Hits | Points |
|---|---|---|
| Before | 112 of 181 | 510, 405, 490 |
| Now | 115 of 181 | 415, 490, 530 |
| Now, with faster throws (19 instead of 16 m/s at most), one round | 40 of 61 | 535 |

So it changes how it looks, not how many points you get. No throw ever counted twice. The faster throws are **off** (menu: Infinity Hammer 19 Metres A Second); try them in the headset. Five moving targets in a line: built on 29 December, see below.

## Infinity Hammer, second trial: five in a row (29 December)

From [GPT's review](../plan/game/429-Evening-Build-Review-2026-12-29.md), part 3. The board beside the player and the results have a button, FIVE IN A ROW, and THE FIELD to go back. A fresh visit always starts with the field.

Five slimes in a line 6 m out, 1.5 m apart, together 0.55 m to each side and back in 4 seconds. One that is hit is back after 0.8 s. A round is 45 seconds. It counts for nothing: no best, no coins, no medal. The points are the usual ones. The results show the longest streak, and the console writes one line for each round.

The same throws, two rounds of 45 seconds each:

| | Hits | Points | Longest streak | Between throws |
|---|---|---|---|---|
| The field | 28 of 46, 26 of 45 | 325, 340 | 6, 10 | 1 s (the bot's own pace) |
| Five in a row | 45 of 46, 42 of 45 | 450, 420 | 45, 34 | 1 s (the bot's own pace) |

**For GPT:** for a bot the line is far easier than the field. A giant hammer after eight hits in a row would be ready nearly all the time there. See first how often a person gets eight. Switch: Tools > 429 Game > Adventure > Wide Rooms > Infinity Hammer's Five In A Row (Trial). Numbers in the winter range settings (`row...`).

Not built, as the review wants it: throws without letting go (only if quick throws feel awkward) and the giant hammer.

## An old mistake, found and fixed on 29 December

Since 28 November every one-point hit on the laughing snowball head was given back **once the player had picked him up**: the rule that a weapon doesn't wear when a swing hits nothing took him for a weapon. In hide and seek, picking him up is one of the ways to find him, so afterwards light punches did nothing. The bot hit him 81 times and he stood. Now he breaks after 14. The same went for chairs, books, bottles and blocks picked up before. Weapons and things the player swings wear as before. Code: `WeaponWear.RealHit`.

## Not tested

- In a headset: reach, throwing, comfort, how hard it feels, frame time. In the Editor the new rooms take 6.5 to 6.9 ms a frame.
- The Halloween look: Box Mountain and Build It Back were played through with the real pumpkin look on 29 December, both fine. The other rooms of this list only with the Halloween rules or not at all.
- The harder levels: only Barrel Ambush and Build It Back, on the hardest one. The bot won in 16 and 28 seconds.
- Arriving in a room when the green path ride is skipped or started twice quickly: only read in the code, not played.
- Whack-a-Snowman's new table over a full 60 second round.
