# Permanent armor: what is built and what was measured

2026-12-28. Brief: [429-Permanent-Armor.md](429-Permanent-Armor.md). Source: the owner, 2026-12-28 ("the armor piece after pick up does not stay with the knight, I want them to be permanent items").
Tested in the Unity Editor only. **Not tried in a headset, and no PC VR build was made. It is switched on.**

## What the player gets

- A piece put on in the Adventure belongs to that save slot for good: Helmet, Chest, Bracers, Boots. It shows on the Knight and gives its bonus even when the armor is used up.
- An owned piece never comes again. Dying, reviving, a new run and changing slots keep it. Only Reset Progress or deleting the slot takes it away.
- What's left of the armor stays through a revive, a room, a reload and a slot change. It is whole again only in a genuinely new Adventure, and once when the fourth piece is put on.
- Practice, Free Play, the gates, boxing and Dreamland give no pieces, and hits there don't use the armor up. The bonuses count as the level's own points do.
- With all four, green crystals come in place of pieces and mend the armor. At full armor a candy comes in place of the crystal.

## The numbers and the way back

All in `Assets/Resources/Knight Armor Settings.asset`.

| Piece | Now | Before |
|---|---|---|
| Helmet | 10 armor, 1 Toughness | 15, 2 |
| Chest | 20 armor, 1 Max Health | 25, 2 |
| Bracers | 10 armor, 1 Fist Size | 15, 2 |
| Boots | 10 armor, 2 Move Speed | 15, 2 |

**The owner hasn't confirmed the smaller numbers.** Menus under Tools > 429 Game > Items: `Armor Numbers: Permanent (10, 20, 10, 10)` and `Armor Numbers: Old (15, 25, 15, 15)`. They change only these numbers, never who owns what.

| Where a missing piece may come from | Chance | After 6 rooms without a new piece | After 10 |
|---|---|---|---|
| Furniture (a room's set of 4 or more) | 8% | 16% | 16% |
| The room's seed chest | 5% (was 10%) | 10% | For sure |
| Secret room | 25% (was 50%) | 25% | 25% |
| Mini boss | 5% (was 10%) | 5% | 5% |
| Fat pumpkin or snowman | 3% | 3% | 3% |
| The last boss | 10% (was 25%) | 10% | For sure |

**The slower chances are a trial since 29 December 2026** ([GPT's review](../plan/game/429-Evening-Build-Review-2026-12-29.md), sent by the owner). Only the chances changed. Menus under Tools > 429 Game > Items: `Armor Chances: Slower (5, 5, 25, 10)` and `Armor Chances: Before (10, 10, 50, 25)`.

- One piece a room, the secret room and the last boss apart. Each place rolls once a room in a run, so a reload never rolls again. Every fat pumpkin rolls.
- The rooms that count: Storage, Bedroom, Living Room, Playroom. The count stays after a death and starts over with a new piece.
- A piece that was won and not picked up hides again in the next room, or in the next run.
- Crystals: +5 (furniture, fat pumpkin), +15 (chest, mini boss, last boss), +25 (secret room).
- `Set Up Permanent Armor` writes all of these numbers again and makes the crystals (made in code, 24 to 96 triangles, one material).

## Old saves

A piece that an old save held is the slot's for good at the first load, with the same share of armor left (Helmet and Chest at 20 of 40 become 15 of 30). Nothing is healed, no points are doubled, no other unlocks are lost, nobody is congratulated again. It never goes by achievements: a slot with no pieces in its run begins bare.

Going back to the old code: the files as they were are in `C:/Users/ADMIN/Documents/429R_claude_backups/2026-12-28/evening/permanent_armor/before/`. The old code ignores the new keys in a save, so the pieces would only seem gone.

## Measured in the Editor

`Tools > 429 Game > Items > Test The Permanent Armor` (throwaway profile `_armor_test`, cleaned up after): 171 good, 0 bad. Fresh slots A and B, damage, revive, reload at zero, game over, a new run, A-B-A, delete, reset, old saves (partial, broken, full, in the boss fight, bad numbers) each loaded twice, no repeats, the count at 5, 6, 9 and 10, a missed piece.

Runs to the whole set, 5,000 simulated players of each kind, with both tables (29 December, 180 checks good, 0 bad):

| Player | Before: half / 90% within | **Now: half / 90% within** |
|---|---|---|
| Always wins, no secret rooms | 3 / 5 | **4 / 6** |
| Always wins, half the secret rooms | 2 / 4 | **4 / 5** |
| Typical (9 of 10 rooms, 6 of 10 bosses), no secret rooms | 4 / 7 | **6 / 9** |
| Typical, half the secret rooms | 3 / 5 | **5 / 7** |
| Typical, every secret room | 2 / 4 | **4 / 6** |
| New (75% of the rooms, 30% of the bosses), no secret rooms | 7 / 11 | **8 / 13** |
| New, every secret room | 3 / 6 | **5 / 9** |

The typical player is inside the aim of 5 to 10 runs now. **There is no long tail:** the last piece comes 1 to 2 runs after the third, for 9 of 10 players within 2 to 4, and the unluckiest of 5,000 waited 12. So nothing needs to be slower than this.

The table of 28 December, with the old chances:

| Player | Half of them within | 90% within |
|---|---|---|
| Always wins, no secret rooms | 3 | 5 |
| Always wins, half the secret rooms | 2 | 4 |
| Wins 9 of 10 rooms and 6 of 10 bosses, no secret rooms | 4 | 7 |
| The same, half the secret rooms | 3 | 5 |
| The same, every secret room | 2 | 4 |
| New: 75% of the rooms, 30% of the bosses, no secret rooms | 7 | 11 |

It takes for granted that the player breaks the furniture the piece hides in, picks up what drops, and meets a mini boss and a seed chest in each of the four rooms and a fat pumpkin in every other one. **That is faster than the brief's aim of 5 to 10 runs.** Its chances were kept. With chest 5%, mini boss 5%, last boss 10% and secret room 25% the typical player needs 5 (90% within 8).

Other tests after the change: Clover Coins (saves, coins, Endurance) 202 good, 0 bad. Arsenal 55 good, 0 bad. Back Road pacing 0 wrong.

In Play on `_claude_test`:
- The helmet eaten at the mouth, 6 damage taken (4/10), a coin revive (still 4/10), a game over (still owned, 10/10 in the new run), and on the pause menu's Knight.
- All four: +15 max health, +5 points of candy healing, 4 points less damage and push, +1 flying jab damage, +4% speed, all of it with the armor at 0.
- With the chances set to 100% on a copy: a piece from furniture, a seed chest, a secret room, a killed mini boss, a burst fat pumpkin and the last boss's win event. No errors in the console. (The furniture, bosses, chest and secret pumpkin were put there by the test, not met in a played run. The secret room's and the last boss's events were called by hand.)
- With the whole set: a secret crystal took 30/50 to 50/50, none came at full armor, and a second pickup of an owned piece did nothing.
- At gate 1: a hit of 7 went through to the health, and the armor stayed at 50.

Fixed on the way: the armor's number next to the health was never drawn (only its icon), because the text it was copied from is switched off.

## Not built

- Cracks on the Knight when the armor is low, and the gold trim for the whole set.
- Grey shapes of missing pieces on the Knight: their names are faint in the text instead.
- Looking at one piece to read its bonus.
- A new Fairy animation for the whole set. It uses her thanks sound and the shower of sparks from finding all of her things.
- An offer on the rooftop for a piece that was missed at the end: it comes in the next run instead.

## Still to check

- In the headset: do the crystals read as something to eat, and is the last boss's piece easy to see before the restart?
- A whole Adventure played through with the real chances.
- The candy that comes in place of a crystal at full armor: only seen that no crystal comes.
- Free Play, practice, boxing and Dreamland in Play. Only gate 1 was tried there; practice also in the menu test.
