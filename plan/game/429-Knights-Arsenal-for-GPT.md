# 429 | Knight's Arsenal: what is built, what was measured, for GPT

> **Out of date in part:** your first balance pass is built, and the owner has since asked for five snowballs a minute and slimes from every side and the sky. Both are in. What came of it, with ten rounds each way: [429-Arsenal-Balance-Pass-1-Results.md](429-Arsenal-Balance-Pass-1-Results.md).

Written by Claude on 27 December 2026, after the tests. **Tested in the Unity Editor with a bot that uses the real hands, sword and shield. Nobody has played it in a headset yet.**

**What the owner wants from you:** ideas to improve this game mode. The questions are in part 5, what your answer should look like in part 6.

## 1. The game in short

429 is a VR game (PC VR now, Quest later). The Knight fights in the Adventure; the gates are side games to relax: no story, no seed, no achievement.

Knight's Arsenal is gate 1's third game. It opens after Bronze in Archery and in Infinity Hammer. There you attack the slimes. **Here they fight back**, and you answer with a borrowed legendary sword and shield. One minute, you stand still, everything comes from the front.

| Move | What you see | What happens |
|---|---|---|
| Wide cut | Three small slimes side by side | One sideways cut throws an air blade that pops all three |
| Down cut | Three small slimes in a wobbling tower | One cut from above pops all three. A sideways cut takes one, the rest tumble and laugh |
| Block | A slime puffs its cheeks and lobs a slow snowball at your chest | The shield sends it back and pops the thrower |
| Bash | The same ball | Push the shield forward as it lands: it goes back faster, through a whole row |
| Go big | The giant throws a giant snowball | Hold the trigger: the big shield sends it back, or the big sword cuts it in two |

The minute: 0 to 20 s rows and towers; 20 to 40 s now and then a snowball; from 40 s the giant, and a flying slime crosses. At most 6 slimes at once, one snowball in the air at a time. A snowball that gets through does no harm.

## 2. What works

| Check | Result |
|---|---|
| Sideways cut at a row | Popped all 3 in 23 of 24 tries, either hand, with a shaky arm too |
| Cut from above at a tower | All 3 in 12 of 12 |
| Wrong cut | One slime in 34 of 36, two in the others. So the direction really matters |
| Both hands on the sword | All 3 in 6 of 6 |
| Shield before the chest, ball comes | Sent back and thrower popped, 5 of 5. Only the thrower goes, even out of a row |
| Bash, the thrower stands in a row | All three of the row, 3 of 3 |
| Shield held edge-on, or hanging low | Not sent back |
| Sword held still or waved slowly | No blade |
| Let go of sword or shield | Back in its place after 0.7 to 1.1 s |
| 20 rematches, leaving with both hands full | Nothing left over |
| Christmas and Halloween | Both played through |
| Speed on this PC | 5.4 to 5.9 ms a frame on average with up to 5 slimes out; a single frame of 31 ms twice. Quest not measured |

## 3. The bot's rounds

"Waits" is the time the bot takes before each cut. "Wrong" is how often it picks the wrong cut on purpose.

| Player | Waits | Wrong | Slimes popped | Points | Groups met | Left uncut | Balls sent back |
|---|---|---|---|---|---|---|---|
| Quick, sword and shield | 0.45 s | 15% | 52 | 720 | 18 | 0 | 3 of 5 |
| Steady, sword and shield | 0.9 s | 25% | 45 | 630 | 16 | 2 | 3 of 6 |
| Steady, and holds the trigger for the giant | 0.9 s | 25% | 41 and 43 | 565 and 620 | 14 | 2 | 4 of 4, 4 of 5 |
| Average, sword and shield | 1.4 s | 35% | 36 | 495 | 14 | 2 | 3 of 6 |
| Beginner, sword and shield | 2.0 s | 50% | 16 | 230 | 11 | 7 | 3 of 6 |
| Sword only | 0.9 s | 25% | 46 | 625 | 17 | 0 | none (it cuts them; 2 of 5 got through) |
| **Shield only** | | | **3** | **75** | 10 | 8 | 3 of 6 |
| Nothing in the hands | | | 0 | 0 | 10 | 8 | 0 |

One round each (two for the trigger row), so read them as a rough guide. The bot never gets tired, always sees everything and turns at once. **Real players will do worse.** I set the medals from this: **Bronze 10, Silver 20, Gold 32** slimes. They need real rounds.

Points: 10 a slime, 15 a flying one, 25 the giant or a slime popped by its own ball, 5 more for each extra slime in one cut. Clover Coins: 4, 5 or 6 a round by medal, 3 for the first win.

## 4. What is weak

1. **The shield blinds you.** The plate is 0.77 x 0.94 m, twice that with the trigger held. Held before the chest or with a bent elbow it hid all of the slimes' places. Turned half aside it hid the shield's own side, half of the middle and two thirds of the giant. Low by the hip it hid almost nothing. So blocking means looking away from the field, and the giant's part is played nearly blind.
2. **The sword does everything, the shield is a bonus.** Sword only: 46 slimes. Sword and shield: 45. A block earns 25 points and one slime, a good cut 40 points and three slimes. Nothing makes a player want the shield.
3. **Shield only can't win a medal.** Only about 6 balls come in a minute, all after second 20, and the giant's need the trigger. The bot got 3 slimes. By my count 8 is the very best, with every ball bashed. Bronze is 10.
4. **Few snowballs.** 4 to 6 in a minute. "They fight back" is the idea of the game, but the first 20 seconds have none, and a miss costs nothing but the points.
5. **The best move is hidden.** A bash into a row pops three for 25 points each, the most a single move can earn. But only every second thrower stands in a row, nothing in the game shows the move, and the bot never did it by chance in a whole round.
6. **Holding the trigger isn't told.** Without it the giant's ball just breaks on the shield. A new player can't know why.
7. **The front groups are always threes** in three places, a row or a tower. After a few rounds you have seen it all.

## 5. Questions for you

1. How do we make the shield worth raising **without hiding the field**? For example: a smaller shield in this game only, a see-through plate while a ball comes, balls that come in a rhythm, or slimes that can only be beaten by sending something back.
2. How should cutting and blocking alternate in the minute, so that both hands have work and the arm rests between cuts?
3. What should a player with only one hand free, or only the shield, be able to reach?
4. How does a new player learn the trigger and the bash by seeing, without words?
5. Two or three more group shapes that ask for a cut the player can read at once (they must work with the two slime models).
6. Is one minute right? Do the points and medals reward the fun part?

## 6. What your answer should look like

- A short list, best idea first. For each: what the player sees and does, the numbers to start with, and how we notice in the headset that it works.
- **At most three changes for the first round.** Say what to leave for later.
- Prefer changes of numbers and order to new systems.

### Rules that stay

- The player stands on one spot; they come from every side and the sky (the owner, 27 December 2026; before: only from the front); no health is lost, no shaking, nothing over the eyes.
- Only the owner's two slime models (`Giant_Slime`, `Flying_Slime`). New sizes, colours and stacks are fine.
- Only sounds that are already in the game. No pop-up words for effects.
- The hand buzzes only for a hit that counts, and for a block.
- Few words on screen, simple ones.
- Side game: no story, no Boss Seed, no Steam achievement. The Adventure's sword and shield don't change.
- Christmas and Halloween both have to work.
- At most 6 slimes at once until it is measured on a Quest.

### Numbers you can move

All in `Assets/Resources/Winter Range Settings.asset`, header "Knight's Arsenal", without code:

| Value | Now | What it does |
|---|---|---|
| `smallSize` | 0.6 | Size of the small slimes |
| `rowGap` / `towerGap` | 0.55 / 0.42 m | Space between them |
| `groupStays` / `groupGap` | 4.5 / 0.6 s | How long a group waits / pause before the next |
| `ballsFrom` / `giantFrom` | 20 / 40 s | When snowballs and the giant begin |
| `swellSeconds` | 1.2 s | The warning before a throw |
| `ballSeconds` / `ballGap` | 2.1 / 2.2 s | The ball's flight / pause before the next thrower |
| `ballSize` / `giantBallSize` | 0.26 / 0.7 m | |
| `giantCuts` | 3 | Cuts to beat the giant |
| `cutSpeed` / `cutRest` | 3 m/s / 0.45 s | How fast a cut must be / pause between two |
| `bladeSpeed` / `bladeSeconds` / `bladeHalf` | 12 m/s / 0.5 s / 0.65 m | The air blade: speed, how long it flies, half its width |
| `bladeTurn` | 25 degrees | Aim help |
| `bashSpeed` | 1 m/s | How fast the push must be |

The order of the groups and what the giant does are in code: `Assets/Scripts/Adventure/FieldArsenalGame.cs`. The approved design: [429-Knights-Arsenal-Game.md](429-Knights-Arsenal-Game.md).

## 7. Only the headset can tell

Whether a cut goes where you mean. Whether 2 seconds are enough to raise the shield. Whether a minute of cutting tires the arm. Whether players find the bash and the trigger by themselves. Please don't treat the bot's numbers as proof of fun.
