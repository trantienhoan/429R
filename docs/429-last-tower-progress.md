# The Last Tower (Gate 1): where it stands

28 December 2026, evening. Briefs: [The Last Tower](../plan/game/429-Gate1-Last-Tower.md), [Skills and hordes](../plan/game/429-Tower-Skills-and-Hordes.md) (its numbers count) and [the look](../plan/art/429-Last-Tower.md).

**In one line:** finished and tested by a bot in the Unity Editor, slimes from all sides now, and switched to **Trial**: it's on Gate 1's board in the Editor and in test builds only. Nobody has worn a headset for any of it.

## Trying it

1. Play, start a run, go to Gate 1: the wide card under the others. (Or, in Play, once you can walk: **Tools > 429 Game > Last Tower > Play It Now**.)
2. Take the weapon, shoot the ring. That starts wave 1.
3. Off, Trial, On: **Tools > 429 Game > Last Tower** (not in Play). Back to slimes from ahead only: **Layout > From Ahead**.

In Play the same menu has `Start Wave`, `Break`, `Crowd`, `Skills` and `What's Going On`. After any of these the round says TEST: NOTHING COUNTS.

## New this evening: all around the tower

- **An open deck:** flat oak planks in a gold rim, nothing on it stands up. Its three sides, 120 degrees apart, each have a green shield in the deck with a live clover on it.
- **Six dunes,** two to each side. Before slimes come, a dune shakes, a slit opens with eyes in it, then its cap lifts. From a new side that takes 4 s, from the same side 1.5 s.
- **One side at a time:** two waves ahead, three to one side, three to the other, and so on. Never two sides at once, never a turn of more than 120 degrees.
- **Which way to turn:** a gold arrow at the edge of the view and a light that runs along the deck's rim. The game never turns the player.
- **The boards** show only while nobody comes. CASH OUT between two waves stops at once; while a dune shakes it stops after that wave.
- No more HALF! and BROKEN! words (the owner's rule: no effect words).
- The Arsenal's air blade goes 9 m in the tower. At its own 6 m it fell short of the slimes at the supports. The Arsenal's own game still has 6 m.
- At Halloween the dunes are heaps of earth.

## Later this evening: one round tower, soft dunes

The owner's correction: **one uninterrupted round tower, no legs.** Built after [the look](../plan/art/429-Last-Tower.md).

- **The tower:** 2.9 m high (it was 2.2), six rows of blue-grey stones, one row of six warm windows, jade flags, corbels, an oak edge with gold studs. The big clover and the three shields lie flat in the deck. Snow on its foot at Christmas only.
- **The three sides** keep their own 100 health. At half, a split runs across the side's shield. At nothing, the shield goes dark and the wall under it cracks. The deck stays whole and nothing shakes.
- **Slimes jump at the wall.** They wind up 6.8 m out, where you see them sitting too, jump, hit the stones (a gold ring flashes there) and bounce back. The Ram runs, the King lands and sends a ridge of snow. The hit still comes at the same moment as before. Stop or beat one on its way, and there is no hit.
- **The dunes** are soft heaps of snow now. They stir, crack, open a slit with two pairs of golden eyes, lift, and settle. The powder is white. At Halloween: earth, moss and a violet hollow, the same movement.
- **Triangles:** tower 2,936 (the look allows 3,000), a dune 486 (500). Nothing on or under the tower can be bumped into; only the deck carries you.
- Back to slimes from ahead: `Layout > From Ahead` still has the first greybox with its three legs.

## Tested in the Editor

| What | Result |
|---|---|
| Rules | 171 good, 0 bad |
| Coins, Arsenal | 202 good, 55 good, 0 bad |
| Archery, Hammer, Arsenal game | Gold, 9 coins each, full round, nothing left behind |
| Sitting (eyes 0.95 m), new tower | 84 of 105 arrows hit; standing 73 of 96. Four waves, all three sides stayed at 100 |
| First hit after a new side | at least 5 s after its dune opened |
| Cash-out | after wave 4: 2 + 3 coins; after wave 1: none, and the board says why |
| Leaving in the middle | no coins, no record, light and save as before |
| Cost of the new tower and dunes | 0 to 0.2 ms a frame (PC, no headset). 40 slimes cost no more than 5 |
| Halloween | tower, dunes and the King's wave seen, then back |
| After the fall, and a second round | rubble gone, nothing left to bump into, all leaves back |

**The same bot with each weapon** (a shot every 1.2 s, 60% aimed well, whole rounds):

| Weapon | Before, legs and 2.2 m | Now, round and 2.9 m |
|---|---|---|
| Bow | 13 waves, fell in wave 12 (one round) | 15 and 15 waves, fell in 14 and 15 |
| Hammer | 3 waves, fell in wave 4 | 3 waves, fell in wave 4 |
| Arsenal, shield not used | 3 waves, fell in wave 4 (one round) | 2 waves twice, fell in wave 3 |

- The Arsenal lost about one wave: a slime that jumps at the wall is out of the blade's way for a moment. A lower deck (2.4 m) and a longer blade (10.8 m) were both tried, two rounds each, and changed nothing (2 waves again), so both stay as they were.

**Three faults found and fixed on the way:**

- When a slime's own hit brought the tower down, the round could hang there.
- On foot, Flyers slid along with your look: watch one, and it never stopped to attack. Now it does.
- **The Arsenal's shield never stopped a leap on foot.** The game asked where the slime lands, at the Knight's feet, behind the shield. Now it asks where it comes from. Checked in Play: 25 seconds behind the shield, 12 attacks stopped, no health lost. Before, the Knight died behind it.

Bots that only play the rules, slimes from all sides:

| Bot | Without skills | With skills |
|---|---|---|
| quick | all 30 waves | not tried |
| steady | tower falls in wave 8 or 9 | all 30 waves |
| slow | falls in wave 4 | 17 to 22 waves |

So with skills, a steady player isn't stopped by wave 30 yet. That is for the owner to judge.

**The skills.** The same six arrows into the same 20 slimes:

| Skills | Health taken |
|---|---:|
| none | 120 |
| Fire 1 | 201 |
| Fire 5 | 1,439 |
| Fire 5 + Blast 3 | 1,634 |
| the same with Dragon's Breath | 4,192 (2.6 times as much; the brief wants 2 to 3) |

**The light that got darker** is fixed. The dark walk at the start place dimmed the light of whatever game came after it, in the old games too. Now it steps aside while a game is on (`StoryDarkWalk.cs`).

## Last thing on 28 December: GPT's three changes

From [First headset pass](../plan/game/429-Last-Tower-First-Headset.md), all three built. Editor only, nobody has felt them yet.

1. **Fire, Blast and the Dragon's Breath for every weapon.** Same XP, cards and rewards as the bow.
   - One throw, one swing or one push sets them off once, on the first slime it hits. Bombs, splash, blocks and empty pushes set off nothing. Both hands count together.
   - **Shield:** what it stops charges it, and a green leaf lights up behind it. The next push sends a wave down the side the attack came from.
   - **Cards:** HEAVY HAMMERS and BIG SPLASH, SHARP SWORD and WIDE BLADES. Splash and blade grow 5% a card, 25% at most. The bow keeps its 5 cm.
   - The three small leaves of the Dragon's Breath sit at the wrist for hammer and sword, one set at each hammer.
2. **One Ram in wave 2,** the last to come. Wave 7 and later are as before. Wave 2 has 13 slimes now.
3. **On foot nobody attacks for 2.5 s** (it was 1.5), also when bombs were in the air as the tower fell.

**The same bot again** (a shot every 1.2 s, 60% aimed well, whole rounds):

| Weapon | Skills off | Skills on |
|---|---|---|
| Bow | not tried again | 15 waves (15 before) |
| Hammer | 3 | 20 and 21, stopped by the clock, not beaten |
| Arsenal, shield not used | 2 | 7 and 8 |
| Arsenal with the shield | not tried | 16; the shield stopped 16 attacks, 12 pushes |

- Each weapon now reaches the first King, and has the Dragon's Breath after wave 5.
- With skills off nothing changed, so it is the skills that help, not the easier wave 2.
- **The hammer's number flatters it:** the bot drops the hammer right on the slime. A person has to throw it.
- **Change 3 hardly shows.** With 8 slimes around you the first hit came after 3.8 and 4.2 s, before 3.8 and 3.9 s: they need that long to walk up anyway. Without a grown weapon it is over after about 5 s, far from GPT's 15 to 40 s. With one it lasted 14 s and more, except once: the Arsenal without its shield was hit after 4 s.
- Checks: rules 182 good, coins 202, Arsenal 55, 0 bad.

## Still open

1. **The headset:** turning, the arrow, the height, the fall, how hard it is. See the [playtest checklist](429-playtest-checklist.md).
2. **The hammer may be too strong now,** and the sword without the shield is still the weakest (7 and 8 waves). Only real throws can tell.
3. **On foot two hits end it** (100 health, 50 a hit). Fall early, with a weapon that hasn't grown, and it is over in about 5 seconds, even with the longer pause.
4. **Merging is rare in normal rounds:** the limit of 40 slimes is hardly ever reached.
5. On the deck the Arsenal's shield stops only the Flyers' bombs: the slimes hit the wall below it.
6. **Two empty fists at the face stop everything on foot, for as long as you like.** In the Adventure that guard breaks; here nothing wears it down. Left as it is for now.
7. Lightning, Frost and the other Ultimates wait until the owner has felt the first one (the brief says so).
8. The optional repair bolt of the brief is left out.

## Good to know

- **Coins:** 2, 5, 9 and 14 for waves 3, 5, 10 and 15, only the highest. The first win pays 3 more, as in every game.
- **TOP 3** is kept for each weapon (`TowerRecords.cs`).
- The Arsenal is offered only with its two Bronze medals.

## For whoever goes on

**In the project:** `Assets/Scripts/Tower/` (`TowerSim.Sides.cs` = which side is next, `TowerDunes.cs` = dunes, arrow and rim light, `TowerMasonry.cs` = the round tower's shapes, `TowerDrifts.cs` = the dunes' and the King's ridge, `TowerPainter.cs` = colours painted on the corners, `TowerPowder.cs` = white powder), `Assets/Shader/TowerPaint.shader`, `Editor/LastTowerMenu.cs`, `Editor/TowerTests.cs`, `Assets/Shader/TowerSlime.shader`, `Assets/Models/Tower/`, `Assets/Resources/Last Tower.asset` (`layout`, `aroundHigh`, `padOut`, `aroundBack`, `wall` for each slime, `duneOut`, `turnWarn`, `sameWarn`, `turnSafe`, `bladeFar`), and the `range.tower` lines in `Assets/Resources/Adventure Settings.asset`.

**The skills on each weapon:** `TowerGame.Spark` is called once an attack, by `TowerWeapon.cs` (bow), `TowerHammers.cs` and `TowerArsenal.cs`; `TowerSim.Following` gives it its own number, so the slime that was hit isn't hurt twice. Numbers: `orient`, `skillRules.wideTimes` in `Last Tower.asset`.

**Tests, outside the project:** `C:/Users/ADMIN/Documents/429R_claude_backups/2026-12-28/tower/bench/`: `play.sh`, `f.sh "tower bow 2|took|begin|tbot 0.6 1 100 4 3|tend leave" 85`, `stop.sh`; commands in `GreenTower.cs` and `GreenGate.cs`. `tests.cs` runs the rules in 1 second. No test files are in the project.

**Small changes in older files:** in `Assets/Scripts/Adventure/`: `AdventureSettings.cs` (kind `LastTower` = 27), `GateGamesList.cs`, `WinterRangeSettings.cs`, `GatePicker.cs`, `ChoiceBoard.cs`, `RangeSlime.cs`, `RangeHammers.cs`, `FieldArsenalGame.cs`, `Editor/ArsenalTests.cs`; in `Assets/Scripts/Coins/`: `CoinClaim.cs`, `CoinSettings.cs`, `Editor/CoinTests.cs`; and `Assets/Scripts/Combat/DamageVignette.cs`.

**Trap:** a board ignores its keys for the first moment. A test has to try again until it takes.

**Out completely:** delete `Assets/Scripts/Tower/`, `Assets/Models/Tower/`, `Assets/Shader/TowerSlime.shader`, `Assets/Resources/Last Tower.asset` and the `range.tower` lines, and take the small changes above back.
