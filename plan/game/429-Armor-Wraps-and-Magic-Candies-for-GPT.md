# 429 | Armor, Wraps and Magic Candies: report for GPT

30 December 2026. Brief: [429-Armor-Wraps-and-Magic-Candies.md](429-Armor-Wraps-and-Magic-Candies.md). Tested on `d5aef00f` plus uncommitted work, Unity 6000.3.10f1, in the Editor at Christmas.

**In short:** armor by walking over it, losing every unspent Wrap, and the new rank 1 candies are **on**. Ranks 2 and 3, and candies from bugs, the thief, the mini boss, the secret room and the tree, are **built and off**. **Nothing was seen in a headset or on a Quest.**

| Part | Built | Now | Played in the Editor | Way back |
|---|---|---|---|---|
| 1. Armor by walking over it | yes | **on** | yes | Items > Knight Armor: Eat It (Before) |
| 2. All unspent Wraps lost | yes | **on** | yes | one line, see the end |
| 3. New rank 1 numbers | yes | **on** | yes | Adventure > Magic Candy Numbers > Before |
| 4. Ranks 2 and 3 | yes | off | yes, each rank | Adventure > Magic Candy Ranks (Trial) > Off |
| 5. More places, Candy Thief | yes | off | mostly, see part 5 | Adventure > Magic Candy Finds (Trial) > Off |

All menus are under `Tools > 429 Game`. Parts 1, 2 and 3 are on in **every** build, a release too. Parts 4 and 5 are off in every build.

## 1. Armor

You guessed right: `touchTag` was *Mouth* in all four prefabs, and the menu wrote it again each time. The pieces now have a small collector of their own, 0.45 m around the head's place on the floor. The player's capsule wasn't needed.

| Test | Result |
|---|---|
| Walked to it at 1.4 m/s | worn at 0.44 m |
| Crossed at 7 m/s, 0.2 m beside it | worn |
| A hand sweeps through it, body 1.2 m away | not worn |
| A wall between, head 0.4 m away | not worn. Wall gone: worn at once |
| On a shelf 2.4 m up | not worn |
| Fallen on the floor | worn when walked over |
| In the hand, 0.7 m in front | not worn. Brought to the body: worn, the hand is free |
| One the player owns already | goes away, no second stat |
| All four | armor 50, Toughness +1, Max Health +1, Fist Size +1, Move Speed +2 |

The menu run twice gives the same prefabs. **Not tested:** a Mend crystal at full armor, a second save and reload with loose pieces, Halloween, sitting down for real.

## 2. Wraps

| Had | Coins in the air (what a quitter keeps) | Rescued | Final death |
|---:|---:|---:|---:|
| 0, 1, 2, 15, 100, 2,000,000 | 0 | all of it | 0, all lost |

- Spent 12 of 15, then died: 3 lost.
- Asked twice for the same death: the second time takes nothing.
- A new run while the coins are in the air: lost, once.
- A room owed 15 and had paid 4: the rest is gone with the run and never fills the next one. A rescue keeps the claim.
- What was ever collected isn't changed.

The game over says **Lost 15 Wraps**, one says Wrap, zero says nothing. The optional burst of wrappers isn't built.

## 3. Rank 1

Your numbers, all six. Health really taken by Chain Zap from the bug beside it:

| Hit | 1 | 3 | 6 | 10 | 20 | 50 | 100 |
|---|---:|---:|---:|---:|---:|---:|---:|
| Toughness 1, 3.33 and 7 | 1 | 1 | 2 | 4 | 7 | 17 | 33 |
| Toughness 0.5 | **0** | 1 | 2 | 4 | 7 | 17 | 33 |

- **One miss:** a hit of 1 on a very soft bug (toughness 0.5) zaps for 0, not 1. The blast rule rounds it away. I left it.
- Five hits at once give one zap. A zap can kill, and throws nobody.
- Freeze 1.80 s on the third quick hit. Bubble back after 20.0 s. Magnet eats a candy from 3 m in 0.9 s.

## 4. Ranks 2 and 3 (off)

| Candy | Rank 2, measured | Rank 3, measured |
|---|---|---|
| Chain Zap | 45 to each of two | 60 to each of three |
| Deep Freeze | frozen at the 2nd quick hit | the next hit of 40 does 20 more, once |
| Big Shove | the first bug it runs into loses 10 of 30 | it and the bug beside it lose 10 each |
| Bubble | back in 15.0 s | every small bug within 2.5 m flies back 1.5 m: 61 of 61. The 11 mini bosses among them stayed |
| Candy Magnet | from 4.4 m in 1.1 to 1.8 s | from 7 m in 1.5 to 1.7 s |
| Sweet Heart | heals double | extra healing is a shield, at most 10 of 100 health, for 30 s |

- **Found and fixed:** a shoved bug starts so fast that it jumped over the next one between two frames. Now its whole way counts.
- A fourth of the same can't be taken, and the run counts only three.
- A board shows the rank and what it does: "DEEP FREEZE III: Your next hit breaks the ice: 50% more."
- The My Knight page doesn't list the run's candies, so a rank is only seen on the board and over a found candy.

![A board with a rank](429-Armor-Wraps-and-Magic-Candies-Evidence/pictures/3_board_with_a_rank.jpg)

## 5. More places (off)

| Place | Rule | Played |
|---|---|---|
| Bug | 2%, one a room, two a run | yes |
| Fat snowman | 15%, shares that limit | no |
| Spider barrel | 5%, shares that limit | no |
| Two fights without a candy | the next bug gives one for sure | yes |
| Candy Thief | a board when beaten | yes, beaten and escaped |
| First mini boss | a board | yes |
| Secret room | 50%, once | yes |
| Tree that survived | one to the hands, before the giant | yes, by calling it, not a whole tree fight |

- Hard limit of 10 a run with the three boards counted in: reached in the test, and nothing more came.
- **The save was read again** with a candy on the floor: the same candy came back. The board after the thief was the same three.
- **Candy Thief:** one ordinary spider, cockroach or bee with a big candy, 1.5 times the health. After 10 s of fighting he runs: he counts as gone, pays no EXP and drops nothing. His time stands still in a pause.
- **Fixed in the test:** an escaped thief still paid 2 EXP. A board stayed open when new bugs came: now it closes and comes back when it's quiet. The words over a found candy were too small.

![The Candy Thief](429-Armor-Wraps-and-Magic-Candies-Evidence/pictures/2_thief.jpg)

**Left out:** his gold eyes and laugh, a second thief, combinations, cursed thieves.

## 6. 800 simulated runs, both trials on

200 for each level, with the real rooms of the run and the real rules. **The player in it is a guess:** catches the thief 60% of the time, finds the secret room 50%, saves the tree 70%, wins every room.

| | Result |
|---|---|
| Middle, range, average | **6**, 4 to 9, 6.1 |
| Runs with 6 to 8 | **71 to 72%** at every level |
| Limit of 10 reached | never |
| "For sure" candy needed | never |
| Boards a run | 4.6, before 3 |

**Where from, for each run:** boards 3.00, mini boss 1.00, tree 0.70, thief 0.60, bugs 0.40, secret room 0.37, fat one 0.02, barrel 0.01.

**By room:** Storage 2.15, Bedroom 1.60, Living Room 1.42, Playroom 0.21, rooftop 0.70.

| If you change | Middle or average | Runs with 6 to 8 |
|---|---|---|
| Bugs 3%, 4%, 6% | average 6.2, 6.4, 6.7 | 73, 75, 83% |
| A new player | middle 5 | 23% |
| Everything found | middle 7 | 98% |

- Runs that end early aren't in it.
- **Added menu time isn't measured.** It's 1.6 more boards a run, and each waits for 1.5 s of quiet first.
- Every run: `simulated-routes.tsv`.

## What I'd like you to decide

1. **Bugs at 6%?** That gives the most runs with 6 to 8. At 2% a bug's candy is nearly never seen.
2. **The Playroom gets almost nothing** (0.21). Should the thief like it more?
3. **A new player gets 5.** Is that fine, or should the for-sure candy come after one empty fight?
4. **Zap of 0 on a soft bug.** Leave it, or force 1?

## Not done, or not tested

- Headset, Quest, sitting. The PC test build has it all, but was only started, not played. Frame times with many effects at once.
- Halloween for all of it. A save from before this change, with candies in it: old candies count as rank 1 in the code, not played.
- The Last Tower and the gates: their files weren't touched, and they weren't played again.
- A whole Adventure from start to end with the trials on. The parts were called one by one.

## Headset, 5 minutes

1. Walk over a piece of armor with both hands full.
2. Reach for one from a step away: it must not jump on you.
3. Lose a run with Wraps left, then look in the shop.
4. Pick Chain Zap. Do you notice the second bug getting hurt?

## The way back, and the files

- **Wraps:** in `Scripts/Save/WrapLoss.cs`, `LossOf` returns `balance > 0 ? balance / 2 : 0` again. The words follow by themselves.
- **Armor:** `Scripts/Combat/KnightArmorPickup.cs`, `KnightArmorSettings.cs`, `Editor/KnightArmorMenu.cs`, the four `Prefabs/Items/Knight_Armor/*.prefab`
- **Wraps:** `Scripts/Save/WrapLoss.cs`, `Checkpoints.cs`, `SaveManager.cs`, `Scripts/Adventure/AdventureRun.cs`, `Scripts/Menus/GameOverHold.cs`, `PlayMaker Custom Actions/Inventory/InventoryRemoveAll.cs`
- **Candies:** `Scripts/Adventure/RunPowers.cs`, `AdventureSettings.cs`, `Editor/AdventureMenu.cs`, `Resources/Adventure Settings.asset`, `Scripts/Combat/EnemyHitDamage.cs`, `PlayMaker Custom Actions/Math/FloatAddRandom.cs`, `Player/PlayerHealthBonus.cs`
- **More places:** new `CandyFinds.cs`, `CandyThief.cs`, `MagicCandy.cs`, `SpiderBrain.Thief.cs`; changed `AdventureFlow.cs`, `SecretRoom.cs`
- **Tips and notes:** `Editor/TipCatalogSetup.cs`, `Resources/Tip Catalog.asset`, `PauseMenu.cs`, `docs/429-Room-Rewards.md`, `docs/429-Permanent-Armor.md`, `docs/429-Story.md`
