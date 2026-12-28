# 429 | Knight's Arsenal: first balance pass, results

27 December 2026. The plan: [429-Arsenal-Balance-Pass-1.md](429-Arsenal-Balance-Pass-1.md). The numbers before: [429-Knights-Arsenal-for-GPT.md](429-Knights-Arsenal-for-GPT.md).

**Built and tested in the Unity Editor with a bot that uses the real hands, sword and shield. Nobody has played it in a headset yet, so this is not VR verified.** Only gate 1's third game changed. The Adventure's sword and shield are as they were, with their stray blades too.

# Last change: the fifth snowball comes from a row too

The owner, 27 December 2026, late evening: "make the fifth snowball come from a row too". Only the first is thrown by a slime alone now, the other four from the middle of a row, so there are four rows to bash instead of three.

**19 of 40 planned bot rounds, stopped early because the owner wanted to play.** The same seeds before and now, in the Unity Editor, not in a headset. All ten rounds with only the shield are in, the others are too few to be sure.

| Player (averages) | Slimes, before | Slimes, now | Points, before | Points, now | Medals, before | Medals, now |
|---|---|---|---|---|---|---|
| **Shield only, bash** (10 rounds) | 9.6 (6 to 15) | 11.1 (8 to 15) | 240 | 278 | 5 Bronze of 10 | 7 Bronze of 10 |
| Sword only (4 rounds) | 42 (37 to 47) | 44 (35 to 49) | 618 | 649 | 4 Gold | 4 Gold |
| Both, bash (5 rounds) | 43 (35 to 52) | 40 (26 to 49) | 719 | 673 | 5 Gold | 4 Gold, 1 Silver |

- Four rows threw in every one of the 19 rounds. Five ordinary snowballs in 18 of them; one had four, because the bot cut a thrower first.
- Never two balls at once, no stuck group, no health lost.
- Not played after this change: a shield that only blocks, sword with a shield that only blocks, Halloween.

The tables below are from before this change.

# Since then: five snowballs, and from every side

The owner asked for two changes in the evening of 27 December 2026: "lower the snowballs to five a minute like the plan" and "I want to fight slime in everything directions, even sky". Both are in, only in Knight's Arsenal. **Tested in the Unity Editor with the bot, not in a headset.**

![A row with three overhead, a tower behind the player, a snowball from the sky, a row behind, the gold arrow to the giant, and two groups seen from above.](429-Knights-Arsenal-All-Around.jpg)

**What it does now**
- **All around:** the round starts in front with a row and a tower. After that groups, throwers and the giant come from anywhere, except the front left on the ground, where the score board and the presents stand. They pop out of the snow about 3 m away and laugh when they come from behind.
- **The sky:** about every third group is three small flying slimes side by side overhead. One cut across takes all three. Some of them throw, so the shield goes up. They use your own Flying Slime model.
- **The arrow:** a small gold arrow at the edge of the view points to a thrower or a snowball you can't see. With no slime in view for half a second it points to the nearest one. No words.
- **Fair:** a slime waits up to 1.6 s for you to look before it swells up and throws. Whoever comes second comes near the one who is already there, never opposite. The first try didn't do that: once no slime was in view for 7.6 s. The game rather turns you back than round and round, because of a cable.
- **Five ordinary snowballs** in every full round, the giant's come on top. Once there were four, because the bot cut two throwers before they could throw. The pause is 2 s, and shorter when throwers had to wait for your look.

**The rounds.** The same bot and settings. Front only: 5 rounds each, with five snowballs. All around: 10 each, passive 5. The bot turns its head at 260 degrees a second, notices what is out of view after 0.3 s, and follows the arrow.

| Player (averages) | Slimes, front only | Slimes, all around | Points, front only | Points, all around | Medals, front only | Medals, all around |
|---|---|---|---|---|---|---|
| Sword only | 47 (45 to 49) | 44 (37 to 49) | 644 | 648 | 5 Gold of 5 | 10 Gold of 10 |
| Shield only, passive | 6.6 (6 to 7) | 6.6 (6 to 7) | 165 | 165 | none of 5 | none of 5 |
| Shield only, bash | 10.2 (8 to 14) | 9.6 (6 to 15) | 255 | 240 | 2 Bronze of 5 | 5 Bronze of 10 |
| Both, passive | 43 (40 to 48) | 37 (33 to 43) | 624 | 582 | 5 Gold of 5 | 5 Gold of 5 |
| Both, bash | 44 (40 to 50) | 42 (35 to 52) | 649 | 698 | 5 Gold of 5 | 10 Gold of 10 |

| All around, 40 rounds | |
|---|---|
| Where they came from: front / sides / behind / sky | 20 / 25 / 31 / 25% |
| Turning in a round | 3.7 full turns added up, 5.1 at most |
| Longest time with slimes there but none in view | 2.8 s |
| Throws in a round that started out of view | 1.3 |
| Most slimes at once | 6 |
| Two balls at once, or a group that got stuck | 0 |
| Health lost | 0 |
| Time for a frame, average (this PC, Editor) | 5.4 to 6.1 ms |

| Check | Result |
|---|---|
| The right cut, rows from 7 directions, towers from 4, the sky from 8 | All three popped, 19 of 19 |
| The wrong cut | One at most, 15 of 15 |
| Block and bash, ground from 7 directions, sky from 4 | Sent back with the right points, 15 of 15 |
| Starting at the ring | A cut with the sword starts it, a push with only the shield too |
| Coins | 6 for a Gold round, once. Nothing for leaving or Rematch |
| 20 rematches | Nothing left over |
| Two hands on the sword, cutting a ball, dropping and getting it back | As before |
| Archery and Infinity Hammer | 13 slimes and 150 points in 20 s, as before |
| The Adventure's sword | The same 7, 7 and 6 blades. Not touched |
| Lock tests / coin tests | 55 good, 0 bad / 192 good, 0 bad |
| Christmas and Halloween | Both played |

- **All around costs a few slimes, not the medals.** With a sword every round is still Gold, so 32 may still be too low.
- **Only the shield is close to the limit.** With five snowballs the bot earns Bronze in half of its rounds (with six it was 9 of 10). It needs nearly every bash. That is why the fifth snowball comes from a row too now, see the top.
- **An older fault found and fixed on the way** (`StoryDarkWalk.cs`): every time you came home from a side game before freeing the Fairy, she got one more light. After about ten games the snow and trees went dark. Now she keeps the one she has: 13 games in a row, still bright.

**For the headset:** is there room to turn? Do you find those behind you? Does the neck or the cable get in the way? Are 10, 20 and 32 slimes still right now that turning costs time?

**Off again:** `allAround` in `Assets/Resources/Winter Range Settings.asset` brings back everything from the front.

# The first pass, as it was tested before that

## In short

- **The shield is worth raising now.** With only the shield and pushes the bot earned Bronze in 9 of 10 rounds, before it was 3 of 10.
- **Sword plus bash scores highest on average:** 731 points, before 610. Sword alone: 663, before 602. The rounds differ a lot, so this lead is small and not certain.
- **You can see over the shield.** At the chest, also grown, both eyes see the slime that throws and the ball's whole way. Only the grown shield held high still hides the field.
- **Twice as many ordinary snowballs:** 6 a minute instead of 3, and 4 rows instead of 1.
- Medals (10, 20, 32), the coins and the lock are unchanged. No blockers.

![What the player sees: relaxed, held high, grown. Below: the signs for the push, the trigger and the start.](429-Arsenal-Balance-Pass-1-Pictures.jpg)

## 1. The rounds, old against new

The same bot, the same ten seeds, one full minute each. It waits 0.9 s before a cut, picks the wrong cut 25% of the time and has a shaky arm. "Passive" holds the shield in the way, "bash" pushes it forward as the ball lands.

| Player (10 rounds each, averages) | Slimes, old | Slimes, new | Points, old | Points, new | Medals, old | Medals, new |
|---|---|---|---|---|---|---|
| Sword only | 44 (39 to 49) | 48 (40 to 59) | 602 | 663 | 10 Gold | 10 Gold |
| Shield only, passive | 4.5 (4 to 5) | 7.3 (6 to 8) | 112 | 182 | none | none |
| **Shield only, bash** | 8.7 (6 to 11) | **12.6 (6 to 15)** | 168 | **315** | 3 Bronze | **9 Bronze** |
| Both, passive | 43 (34 to 50) | 44 (39 to 52) | 600 | 654 | 10 Gold | 10 Gold |
| **Both, bash** | 44 (37 to 49) | 47 (39 to 56) | 610 | **731** | 10 Gold | 10 Gold |

| In a round, on average | Old | New |
|---|---|---|
| Ordinary throws | 3.0 | 5.9 to 6.4 |
| of them from a row (least in any round) | 1.0 (1) | 3.9 to 4.0 (3) |
| The giant's throws | 2.0 to 2.5 | 1.9 to 2.2 |
| Throws prevented by popping the thrower first | 0 to 0.1 | 0 to 0.1 |
| Sent back: shield only / both, with bashes | 4.6 / 3.8 | 7.4 / 5.0 |
| Bashes: shield only / both | 2.1 / 1.0 | 4.2 / 2.4 |
| Bashes that popped two or more: shield only / both | 1.5 / 0.8 | 2.9 / 1.8 |
| Seconds with nobody on the field | 1.9 to 4.8 | 1.2 to 2.6 |
| Most slimes at once | 6 | 6 |
| Two balls at once, or a group that got stuck | 0 | 0 |
| Health lost | 0 | 0 |
| Time for a frame, average (this PC, Editor) | 5.5 to 5.7 ms | 5.8 to 6.0 ms |

- **Against the first report:** its single rounds were typical. Sword only 46 slimes and 625 points then, 44 and 602 over ten rounds now. Both 45 and 630 then, 43 and 600 now. The shield got 3 and 75 then, 4.5 and 112 now.
- The first report said a bash into a row pays 25 for each of the three. That was wrong: it paid 50 or 55. It pays 75 now.
- The sword alone gains too, because more slimes stand there to be cut. It wasn't touched.
- Every round with a sword was Gold, before and after. If real players find Gold easy too, 32 is too low. The bot never tires, so this needs real rounds.
- A shield that only blocks still wins no medal (6 to 8 slimes).
- **Slow frames:** one round had a single frame of 0.87 s and was slower all the way, one had a frame of 0.16 s. The old version had one of 0.16 s as well. All others stayed under 40 ms, and later measurements didn't show it again. I think the PC was busy, but I can't prove it. Quest was not measured.

## 2. What changed

**The shield (only the lent copy)**
- The plate is 0.50 x 0.61 m, grown 0.72 x 0.89 m. Before: 0.77 x 0.94 m and twice that. What you see and what stops a ball shrink together. Handle, palm and wrist are untouched, growing still takes 0.4 s.
- It sits 5 cm lower on its handle. The plan said to try that before anything see-through, and it was needed (table in part 3).
- A push is measured at the hand now, not at the plate.

**The minute**
- 0 to 8 s: always a row, then a tower. From 8 s the first thrower alone, then three rows, then in turn. Pause 0.9 s, measured from the end of the ball.
- A thrower may come when nobody stands in front. The next group in front takes the other side. In the last 0.8 s of a ball nobody new comes.
- The giant waits until the last row is gone, and starts no throw that can't come back before the bell. His own pause stays 2.2 s, and so does the one while practising.

**Signs without words**
- A little gold shield beside the first rows nudges forward twice with gold arrows, and the row leans in to its thrower. It stops for good after one bash.
- Beside the giant, before his first throw: a controller whose trigger flashes gold, and a gold shield that grows once (a sword, if the shield isn't in a hand). It stops after one giant ball beaten with something big.
- Both stand on the side of the hand that holds the shield.
- A bash pops the row at once, but the three squelches are heard 0.06 s apart. No new sound, no extra buzz.

**The points**
- A bashed ball gives 25 for every small slime it takes. Nothing else changed: 25 for the thrower of a plain block, 10 for another in its way, 15 for the flyer, 25 for the giant, cuts as before. Medals stay 10, 20 and 32 slimes.

**Starting with only the shield**
- It was not possible before from where you stand: only the sword's blade reached the ring. Now a hard push at the ring starts the minute, if you look at it, hold the plate towards it, and have no sword in the other hand and no ball in the air. The little gold shield shows it there too.

## 3. Checks

**What each eye sees of the thrower's face, standing, left eye / right eye**

| Shield | Old | 65% | 65% and 5 cm lower (built) |
|---|---|---|---|
| Relaxed at the chest | 0 / 22% | 100 / 100% | 100 / 100% |
| Held high | 0 / 0% | 0 / 77% | 100 / 100% |
| Grown, at the chest | 0 / 0% | 0 / 66% | 100 / 100% |
| Grown, held high | 0 / 0% | 0 / 0% | 0 / 0% (the giant's face 0 / 66%) |

Seated it is the same or better.

| Check | Result |
|---|---|
| Grip in the left and right hand, standing and seated, first grab and after letting go | The same every time: 0.1 mm off at most, same size, same place, back to its size after growing |
| Relaxed block at the chest, standing and seated | Sent back, 5 of 5 |
| Held edge-on, or hanging low | Not sent back, 6 of 6 |
| Holding still, growing, shrinking, flicking the wrist, walking 2 m/s | Read as 0.00 m/s, so no free bash. Before, walking counted as a full bash |
| Taking the shield and bringing it to the chest | 0.40 m/s, a bash needs 1.0. Before: 1.64, a free bash |
| A real push of 1.5 m/s | Read as 1.47 m/s in both hands |
| Bash points for one, two and three small slimes, thrower first, last and in the middle | 25, 50, 75 in every order, each slime once |
| Plain block / giant / flyer | 25, and 10 for another in its way / 25 / unchanged |
| Starting with only the shield, through gate 1's real board, each hand | Starts with a push of 1.4 m/s at the ring |
| Things that must not start it: holding, blocking, bashing practice balls, waving, a slow push, a twitch, edge-on, looking aside, the sword in the other hand | None started it |
| Practising, then starting | Points, slimes and bashes are 0 at the start. The minute began with a row, then a tower |
| Coins | 6 for a Gold round, once. Nothing for practising, leaving early or pressing Rematch |
| 20 rematches, leaving with both hands full | Nothing left over, the same number of objects after the 2nd and the 20th |
| Sword: cuts at rows and towers, two hands, cutting a ball | As before |
| Archery and Infinity Hammer (they share the field's code) | Start, count and clean up as before |
| The Adventure's sword and shield | The same 7, 7 and 6 blades as in the last report. Not touched |
| Lock tests / coin tests | 55 good, 0 bad / 192 good, 0 bad |
| Christmas and Halloween | Both played, signs readable in both |

## 4. Notes and small deviations

- **Six ordinary throws, not five.** With the plan's 0.9 s pause that is what came. Five since the evening, and only the first from a slime alone, see the top.
- Someone who clears the row and the tower before second 8 gets another group, so nobody waits.
- With only the shield you don't have to walk to the ring: the push counts from your place. Walking up and tapping it still works.
- A push of 14 cm at just under 1 m/s doesn't count as a bash. That is the plan's limit, to be judged in the headset.
- The signs are remembered until the game is closed, not in the save.
- Fixed on the way: closing the game in the middle of a round wrote an error into the log.

## 5. Blockers

None. The build reports one error that is older than this pass and doesn't touch it: the story's dark walk (`StoryDarkWalk.cs`, line 239) complains when the Editor closes the scene. I left it alone.

## 6. Left for the headset

Three rounds: the first one blind, one with only the shield, one with both.

1. Do you still see the slime that throws, over the shield's rim? Also with the shield grown, and with your arm up high?
2. Do you find the bash by yourself? After how many rows? Do you understand the gold shield?
3. Do you see the giant, and do you find the trigger?
4. Is Bronze possible with only the shield? Do you find out how to start with it?
5. Is there time to cut and block in turn, or is it too much between 10 and 40 seconds?
6. Does a short push count as a bash? If a clear push often fails: `bashSpeed` 1.0 to 0.8.
7. Is your arm tired, and do you want another round?

Not started from the plan: the "later" shapes (split pair, tall duo, staircase) and a ghosted push while practising. Both wait for these answers.

## 7. Numbers to move

In `Assets/Resources/Winter Range Settings.asset`, header "Knight's Arsenal": `shieldSize` 0.65, `shieldBig` 1.45, `shieldLower` 0.05 m, `ballsFrom` 8 s, `ballGap` 2 s, `ballsMost` 5, `allAround` on, `skySize` 1.8, `skyHigh` 2.2 m, `skyFar` 2.9 m, `seenWithin` 1.6 s, `giantGap` 2.2 s, `quietBefore` 0.8 s, `popAfterPop` 0.06 s, `bashSpeed` 1 m/s. The code: `Assets/Scripts/Adventure/FieldArsenalGame.cs`.
