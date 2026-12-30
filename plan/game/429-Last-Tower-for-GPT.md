# 429 | The Last Tower: what is built, what was measured, for GPT

Written by Claude on 28 December 2026, after the tests, and brought up to date the same evening for the round tower. **Tested in the Unity Editor by a bot. Nobody has played it in a headset yet.** It is on Trial: on Gate 1's board in the Editor and in test builds only.

It follows your two briefs, [The Last Tower](429-Gate1-Last-Tower.md) and [Skills and hordes](429-Tower-Skills-and-Hordes.md). Part 4 says where it differs, part 5 what is weak, part 6 what I'd like from you.

![The round tower, seen from the deck sitting, a dune with eyes, a Jelly Stack leaping at the wall, a side at half health, Halloween](429-Last-Tower-All-Around.jpg)

> **Late the same evening your three changes went in** ([First headset pass](429-Last-Tower-First-Headset.md)). Part 3 has the new numbers. Parts 4 to 6 are updated where they changed.

## 1. The game in short

429 is a VR game (PC VR now, Quest later). The gates are side games to relax: no story, no achievement. The Last Tower has no clock.

1. You stand on a round stone tower, 2.9 m high, its deck 3.6 m across, no railing. Its wall has three sides, 120 degrees apart, each with its own health and its own shield in the deck.
2. Take a weapon and shoot the ring. Slimes come in waves and jump at the wall. You are safe while one side stands.
3. When the last side breaks, the view fades and you stand on the ground among the slimes that are left. Now they come for you. Two normal hits, or one big one, end the round.
4. You can cash out between waves. Coins: 2, 5, 9 and 14 for waves 3, 5, 10 and 15, only the highest; 3 more for the first win.

## 2. What is built

**Where they come from.** Six dunes, two to each side. Only one side attacks at a time: two waves from the first side, three from the second, two from the first, three from the third, and so on. A dune shakes, eyes look out of a slit, the cap lifts, they spill out. The warning is 4 s for a new side and 1.5 s for the same side. For a new side there is also a gold arrow at the edge of the view and a light running along the deck's edge. The game never turns the player.

**The slimes**

| Slime | Health | Hits a side for | Stop it by |
|---|---:|---:|---|
| Hopper | 20 | 4, every 1.6 s | any full shot |
| Ram | 55 | 18, every 4 s | hitting its face while it winds up |
| Flyer | 20 | 8 a bomb, every 3 s | shooting it or its bomb |
| Gift Hopper | 20, and a present | 4 | knocking the present off, or aiming low |
| Slime King (every fifth wave) | 120 | 30, after a 2 s warning | hitting its crown |
| Jelly Stack (4 to 6 Hoppers merged) | what they had left, added up | 8 | hitting its front |

Each side has 100 health. At most two slimes hit one side at once. They wind up 6.8 m out, leap at the stones, hit and bounce back; the Ram runs, the King sends a ridge of snow. Beat or stop one on its way and there is no hit.

**The waves**

| Wave | 1 | 2 | 3 | 4 | 5 | 10 | 15 | 20 | 25 | 29 | 30 |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Slimes in all | 8 | 13 | 18 | 22 | 16 | 22 | 29 | 33 | 37 | 46 | 41 |

Wave 2 has one Ram, the last to come. Health and damage never grow. From wave 15 on every fifth wave has two Kings.

**The weapons**

| Weapon | What it does | Skills |
|---|---|---|
| Bow | 20 a full arrow; the Fairy's charged one up to 60, through three slimes | yes |
| Infinity Hammer | 20, and a small splash of up to 10 | yes |
| Knight's Arsenal (needs its two Bronze medals) | air blade 10 to each it crosses, 20 with the trigger; the shield stops bombs and leaps, and what it stops charges the next push; bash 20 | yes |

**The skills, for every weapon.** One throw, swing or push sets them off once, on the first slime it hits. Start with Fire or Blast, pick up to two cards after a wave. Five ranks each. Fire 5 and Blast 3 (or the other way round) and the reward of a fifth wave make **Dragon's Breath**: every third hit is a 3.2 m explosion and a 6 m wave of fire. Weapon cards: +15% damage, and wider arrows (5 cm), a wider splash or a wider blade (5% a card, 25% at most), five of each.

## 3. What was measured

**The same bot with each weapon, whole rounds, on the round tower.** It sees only what is in front of it, turns at a person's speed, shoots every 1.2 s and aims well 60% of the time.

| Weapon | Waves cleared | First side lost | Fell in | Points | Coins, without the first win |
|---|---:|---|---|---:|---:|
| Bow, with skills | **15, 15 and 15** | wave 2 | waves 14, 15 and 15 | 5,835 to 5,935 | 14 |
| Infinity Hammer, skills off | **3** | wave 3 | wave 4 | 1,145 | 2 |
| Infinity Hammer, skills on, two rounds | **20 and 21**, stopped by the clock | waves 13 and 16 | wave 17, the other never | 8,775 and 9,355 | 14 |
| Arsenal, skills off, shield not used | **2** | wave 2 | wave 3 | 650 | 0 |
| Arsenal, skills on, shield not used, two rounds | **7 and 8** | waves 4 and 2 | waves 7 and 9 | 2,385 and 2,895 | 5 |
| Arsenal, skills on, with the shield | **16** | wave 14 | wave 15 | 6,750 | 14 |

- Every weapon reaches the first King, with the Dragon's Breath after wave 5.
- The easier wave 2 alone changed nothing: with skills off, hammer and Arsenal end where they did before.
- The hammer's number flatters it: the bot drops it right on the slime. A person has to throw it.
- The shield stopped 16 attacks in its round; 12 pushes sent a wave.

On the first tower (three legs, 2.2 m) it was bow 13, hammer 3, Arsenal 3. The Arsenal lost a wave: a slime that jumps at the wall is out of the blade's way for a moment. A lower deck and a longer blade were tried, and neither helped.

**The longer pause on foot hardly shows.** With 8 slimes around, the first hit came 3.8 and 4.2 s after landing; with the old 1.5 s it was 3.8 and 3.9 s. They need that long to walk up. A weapon that hasn't grown is beaten after about 5 s. A grown one held out 14 to 37 s and more, but once the Arsenal without its shield was hit after 4 s. Few rounds, so read all this as a rough guide.

**The rules alone, without the game around them: bow, four rounds each, stopped after wave 30.** These bots never have to turn or look, so they do better than a player.

| Bot | Without skills | With skills |
|---|---|---|
| Quick: every 0.6 s, 90% hits | all 30 waves | not tried |
| Steady: every 1 s, 80% | 7 to 9 waves | **all 30 waves** |
| Slow: every 1.5 s, 70% | 3 or 4 waves | 17 to 22 waves |

**The same six arrows into the same 20 slimes:** no skills 120 damage, Fire 1 201, Fire 5 1,439, Fire 5 and Blast 3 1,634, Dragon's Breath 4,192.

**Other checks**
- Sitting (eyes 0.95 m over the deck) 84 of 105 arrows hit, standing 73 of 96.
- The first hit comes at least 5 s after a dune on a new side opens.
- On foot, a player who does nothing is dead about 6 s after landing.
- The new tower and dunes cost 0 to 0.2 ms a frame on this PC, and 40 slimes cost no more than 5, without a headset. Quest is not measured.
- Christmas and Halloween both work. Coins, cash-out, TOP 3 for each weapon and leaving early work.

## 4. Where it differs from your brief

- The Arsenal's air blade goes 9 m here. Its usual 6 m fell short of the slimes.
- Lightning, Frost and the other five Ultimates are not built. Your brief says to feel the first one before that.
- The repair bolt is left out.
- A push of the shield carries the skills only after the shield stopped something.

## 5. What is weak

1. **The hammer may be too strong now, the sword alone is still weak.** Hammer 20 waves and more, bow 15, Arsenal with the shield 16, without it 7 or 8. The air blade needs two hits for a Hopper, the bow and the hammer one.
2. **The first side falls too early for an average player.** Bow and sword still lose a side in waves 2 to 4, with one Ram less. The skills carry them past it: all of them reached wave 5, the first King and the first big reward.
3. **With skills the danger ends for a good player.** Slimes never get stronger and the waves grow slowly, while the bow grows up to 35 times against a dense crowd. By the rules alone the steady bot goes from 7 to 9 waves to all 30.
4. **The crowd never gets big.** The limit is 40 slimes at once (24 on Quest), but the biggest wave up to 30 has 46, and players beat them as they come. In all these rounds not one merge happened. The Jelly Stack is built, and a normal round never shows it.
5. **After Dragon's Breath there is nothing left to wish for.** It can come after wave 5. Then only the weapon cards are left, because the other two elements don't exist yet.
6. **The fight on foot depends on the weapon.** With a grown weapon it is the best part of the round. Fall early and it is over in about 5 seconds. Two empty fists held at the face stop everything there and never wear out (in the Adventure that guard breaks).
7. **Coins for the time.** Wave 10 takes about 5 minutes and pays 9. A gold round of Archery takes one minute and pays 6.
8. **The Arsenal's shield has little to do on the deck:** the slimes hit the wall below it. It stops the Flyers' bombs there. On foot it stops leaps.

## 6. Questions for you

1. If the hammer is too strong in the owner's hands too, what should give way first: its splash, or what the skills add?
2. Is one Ram in wave 2 enough? Bow and sword still lose a side early, but no longer the round.
3. What makes waves 10 to 30 dangerous for a player with Dragon's Breath? Prefer new situations to more health.
4. How do we get a real crowd and visible merges by wave 6 to 8, without more than 24 slimes at once on Quest?
5. The longer pause changed little on foot. What gives a weapon that hasn't grown its 15 to 40 seconds there?
6. Which comes next: Lightning, Frost, or a second use for the reward of the fifth wave?
7. Are the coins fair, and should a fall pay less than a cash-out? Now both pay the same.

## 7. What your answer should look like

- A short list, best idea first. For each: what the player sees and does, the numbers to start with, and how we notice in the headset that it works.
- **At most three changes before the owner's first headset round.** Say what can wait.
- Changes of numbers and order before new systems.

### Rules that stay

- The owner wants slimes from every side. One side at a time, no forced turning, no camera shake or push.
- An open deck: no railing, nothing standing on it.
- Slimes only, made from the owner's two models. New sizes, colours and stacks are fine.
- Only sounds that are already in the game. No pop-up words for effects.
- The hand buzzes only for a hit that counts, and for a block.
- Few words on screen, simple ones.
- Side game: no story, no seed, no achievement. Nothing won here makes the Knight stronger in the Adventure.
- The bow, hammer, sword and shield stay as they are in the other games.
- Christmas and Halloween both have to work, standing and sitting.

### Numbers you can move without code

All in `Assets/Resources/Last Tower.asset`.

| Value | Now | What it does |
|---|---|---|
| `mostPc` / `mostQuest` | 40 / 24 | Slimes out at once |
| `mergeLeast` / `mergeMost` / `stacksPerLane` | 4 / 6 / 1 | How many merge, and stacks at once |
| `inGroup` / `groupGap` / `groupLeast` | 0.6 / 6.5 / 3.5 s | Between two slimes, between groups, and the shortest gap |
| `blockTimes` | 0.92 | How much faster each five waves come |
| `early` | 2 | The next group comes when this few are left |
| `aroundHigh` / `padOut` | 2.9 / 6.8 m | Height of the deck, and where they wind up |
| `wall` (each slime) | 0.32 to 0.95 s | How long before its hit a slime leaves for the wall |
| `perSupport` / `heavies` | 2 / 2 | Attackers at one side, big attacks at once |
| `turnWarn` / `sameWarn` / `turnSafe` | 4 / 1.5 / 3 s | Warnings, and time without a hit after a turn |
| `support` / `knight` | 100 / 100 | Health of a side, and of the Knight on foot |
| `orient` / `footAttackers` / `guard` | 2.5 s / 2 / 0.8 s | The Knight's start on foot, attackers at once, pause after a hit |
| `levels` / `picksPerBreak` / `bloomEvery` | 6 to 18 / 2 / 5 | XP for a level, cards in a break, the big reward |
| `breathEvery` / `breathReach` / `breathHurts` | 3 / 3.2 m / 3 | Dragon's Breath: every which hit, how wide, how strong |

What is in each wave, and which side comes when, is in code: `TowerSim.Waves.cs` and `TowerSim.Sides.cs`.

## 8. Only the headset can tell

Whether turning is tiring or makes you dizzy. Whether the height without a railing is fine. Whether you notice the next side in time. Whether the fall is comfortable. Whether the fight on foot feels fair. Please don't treat the bot's numbers as proof of fun.
