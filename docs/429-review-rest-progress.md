# The rest of GPT's review: what is built and what was measured

2026-12-28. Plan: [GPT's review](../plan/game/429-After-Overnight-Review.md). Its Hard boxing rule ([progress](429-hard-boxing-progress.md)) and its skull ([README](../Tools/Art/Spider_Skull/README.md)) came first. This note is everything after them.
Tested in the Unity Editor only, on a throwaway save, with fighters and guards that hit by script. **Nothing here has been in a headset yet.**

## 1. Expert boxing: five knockdowns in all are a K.O. too

Only the bonus after the Living Room, only on Expert. Three knockdowns in one round still end the bout. Now the fifth knockdown of the whole bout ends it as well. The board shows both counts: `DOWN 1/3  ALL 4/5`. Whichever comes first pays the K.O. bonus, once.

20 bouts a row, the same 20 starts for both rules. A full bout is 84 s.

| Expert | Punches a second | Middle bout | Middle half of the bouts | K.O. | K.O. in round 1 | Full 84 s |
|---|---:|---:|---:|---:|---:|---:|
| Before | 2 | 84 s | 84 to 84 s | 0 of 20 | 0 | 20 |
| **Now** | 2 | **71 s** | 68 to 83 s | 15 of 20 | 0 | 5 |
| Before | 3 | 84 s | 84 to 84 s | 4 of 20 | 3 | 16 |
| **Now** | 3 | **67 s** | 65 to 68 s | 20 of 20 | 3 | 0 |

- **The goal was 55 to 75 s.** Both middle bouts are in it.
- **The early wins are the same three.** They end after about 26 s, on three knockdowns in round 1.
- He hits a little less often in all, because the bout is shorter: 329 instead of 380 damage thrown at the slower fighter, before Toughness.

Switch: `Tools > 429 Game > Adventure > Hunt And War > On or Off: Living Room Boxing, Expert's K.O. On Five Knockdowns`. Numbers: `Assets/Resources/Hunt And War.asset` > Box: `expertStops`, `expertDowns` (5).

## 2. Boxing candies: fewer after the first 120

Only the bonus after the Living Room, on every level. The first 120 candies from hits are paid in full, then one for every four more. The K.O. bonus comes on top, once. 300 from hits is 165 now.

| | Punches a second | Paid before | Paid now |
|---|---:|---:|---:|
| Expert, new rule | 2 | 270 | 166 |
| Expert, new rule | 3 | 287 | 173 |
| Hard | 2 | 100 | 96 |
| Hard | 3 | 90 | 88 |

**The two reasons to throw it out again, checked:**

- *Hard players lose too much:* no. 9 of 40 Hard bouts went over 120. The average loss is 3 candies, the largest 25.
- *An early K.O. pays worse than stalling:* it still pays a little less, but the gap is nearly gone. Under the three-knockdown rule at 3 punches a second, an early K.O. paid 200 against 352 for the full distance. Now that is 151 against 178, in less than half the time.

**Healing.** Every candy of a bout eaten afterwards, rolled with the game's own healing rule (Expert, 3 punches a second):

| Health at the end of the bout | Healed before | Healed now |
|---:|---:|---:|
| 60 | 200 | 172 |
| 120 | 143 | 117 |
| 180 | 89 | 64 |

So a quarter of the overheal is gone, and nobody is left short: from 60 health you still get far over 120. Health stays uncapped.

**Checked in all 120 bouts:** the candies the hits earned, the payout and the end board agree. The fountain was counted in two trial bouts and agreed too (175 and 178).

Switch: `... > On or Off: Living Room Boxing, Fewer Candies After 120`. Numbers: `fewerCandies`, `candiesInFull` (120), `thenOneFor` (4).

Easy is unchanged. Gate 2, Free Play, the boxer you draw, your stats and the last boss are untouched.

## 3. The rooftop tree on Defence II and III: measured, last two gates a little later

GPT's bands for the damage to the tree: 20 to 35% on Defence II, 30 to 45% on III, Defence I as it is. Five fights a level, the same five starts, five seed pieces (345 health), at Christmas.
The guard is a script that takes out one bug every 1.6 s within 3 m of the tree. You hit harder, so expect less damage. A perfect defence can still take none.

| Level | Gates open at | Tree damage, five fights | Average | Health lost |
|---|---|---|---:|---:|
| Defence I, unchanged | 12, 62, 93, 124 s | 24, 23, 26% (3 fights) | 24% | 79 to 88 |
| Defence II before | 12, 40, 75, 110 s | 35, 40, 37, 38, 37% | 37% | 119 to 138 |
| **Defence II now** | 12, 40, **82, 114** s | 33, 36, 33, 36, 28% | **33%** | 96 to 123 |
| Defence III before | 10, 32, 58, 84 s | 46, 48, 47, 52, 44% | 47% | 152 to 178 |
| **Defence III now** | 10, 32, **72, 102** s | 33, 38, 39, 39, 40% | **38%** | 115 to 139 |

- **Why the last two gates:** two open gates bring about as many bugs as the guard can take out. From the third on they pile up. So the first two gates are as before, and the start is as fast as it was.
- The first bug comes after 9 s (I and II) or 7 s (III), and bites the tree after 30 to 71 s. The tree stood in every fight. The guard was never hurt: the bugs all go for the tree.
- Two of the five fights on Defence II are still at 36%, one point over the band. The average is inside.
- Extra seed pieces still make the tree stronger, and healing drops are as before.
- The guard never watered the tree. The new [water drops](429-last-garden-progress.md) give back up to 24% more in one fight.
- **The numbers in the morning report's table were single fights** with another script (26% on II, 46% on III).

Numbers: `Assets/Resources/Hunt And War.asset` > Bigger > `gatesTwo`, `gatesThree`. To go back: 12, 40, 75, 110 and 10, 32, 58, 84.

## 4. The seven other hide-and-seek rooms: built, on since 29 December

You switched them on in chat on 29 December 2026 ("Turn them on"), before the headset test of Midnight Reading. **They come up in normal runs now, and in every build made from here on.**

Checked again that day, in the Editor, because the rooms had changed the evening before:

- All seven played through at Christmas on a first run: he hides out of sight, is found twice, the room pays once, the bugs come. Four of them (Moving Day, Pillow Fort, Dinner Party, Crooked Castle) also on the hardest level, with three finds. No errors.
- 2,400 runs drawn on paper, 600 for each level: no rule broken, never the same room game twice in a row in the same room. About **one of the seven comes up in each run**.
- Frame time in the Editor 7.2 to 9.9 ms (Book Lanes the most). Two older rooms in the same session: 7.7 and 8.0 ms.
- Later that day: Book Lanes, the Reading Nook and Twin Forts on the hardest level too, and four rooms with the Halloween look (below). Not checked: Moving Day, Pillow Fort and Dinner Party with the Halloween look, and the headset.

The table and the list under it are from 28 December.

| Room (one play each) | Bugs | From the win to the last bug | Hiding places with a way to them |
|---|---:|---:|---:|
| Storage: Book Lanes | 5 | 12 s | 5 of 5 |
| Storage: Moving Day | 12 | 19 s | 7 of 7 |
| Bedroom: Pillow Fort | 33 | 44 s | 7 of 7 |
| Living Room: Dinner Party | 11 | 39 s | 4 of 4 |
| Living Room: The Reading Nook | 22 | 38 s | 7 of 7 |
| Playroom: Twin Forts | 35 | 31 s | 5 of 5 |
| Playroom: Crooked Castle | 35 | 28 s | 6 of 6 |

- **Played through by script at Christmas, every room:** he hides in two places, is found twice, the room pays once, the fight ends with the seed piece, and the room is cleared for the next one. No errors. All seven were played at Halloween too.
- **At his first hiding place** 80 to 100% of him is covered, seen from 1.0 m (seated) and 1.6 m (standing). Nothing stands within 0.95 m of you.
- **2,400 runs drawn on paper:** the rules for which room comes when were never broken, and with the switch off the new rooms never came.

What changed from the first measurements: [the end of the measured note](../plan/game/429-Room-Layouts-Measured.md).

**Try one at once:** press Play, start a run, then `Tools > 429 Game > Adventure > Hunt And War > Next (Play Mode)` and pick the room.

**Switch them off again:** `Tools > 429 Game > Adventure > Hunt And War > On or Off: The Seven Other Hide And Seek Rooms`.

### Twin Forts and Crooked Castle, furnished anew (29 December)

GPT's review, part 2: both looked alike and gave no reason to visit the edges.

- **Twin Forts, a siege:** a low couch on the left wall with a pillow and a book to throw, two barrels and a crate opposite, crates and boxes in the corners behind you. New places to hide: behind the couch's arm and behind the barrels. The middle stays open.
- **Crooked Castle, a toppled banquet:** the table stands askew on the right with two chairs out of place and a bottle, a low chest with books faces it. A crate in the near corner and two books on the floor lead to the blocks. New places to hide: beside the chest and behind the chairs.
- Small things are left out when their place is taken. Boxes are ordinary boxes, no snow on the table.

| | Twin Forts | Crooked Castle |
|---|---|---|
| Places to hide | 7 | 8 |
| Out of sight at the start, from 1.0 m and 1.6 m | 7 of 7 | 7 of 8 (the one on your side can be seen; he never starts there) |
| Floor you can stand on, and reach | 2,366 squares, 2,364 | 2,356 squares, 2,346 |
| First run and hardest level | played, he is found 2 and 3 times | the same |
| All walls knocked over | he stops getting away and can be broken, no way is shut | the same |
| Frame time in the Editor, hardest level | 7.3 ms | 7.5 ms |

- **Book Lanes and the Reading Nook on the hardest level:** played through, no errors. All places out of sight, but for two in the Nook on your own side.
- When the walls are down there is often nowhere left to hide. Then the sign says so and the last find begins. That is on purpose.
- **Halloween, with the real pumpkin look** (29 December, the whole project switched over for the test and put back byte for byte): both rooms played through, Book Lanes and the Reading Nook looked at. Same places out of sight, plain crates where presents stand at Christmas, no snow.
- He was sent to each of the 15 places three times, and picked up ten times in Twin Forts: he always lands where he should and stays there.
- **Not tested:** the headset, and how the search feels.
- The Playroom is 11.3 m wide, not 9 m as the first drawings say.

One thing seen on the way, not from this work: in the plain Storage the wardrobe with the Bus Boong tips over by itself.
