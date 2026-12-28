# Defence I to III after a victory: what is built and what was measured

2026-12-27. Plan: [429-Defence-Rebalance.md](../plan/game/429-Defence-Rebalance.md). Story: [429-Story.md](429-Story.md).
Tested in the Unity Editor only, with a scripted player. **Nothing here has been in a headset yet.**

The player keeps everything: weapons, levels, candies and the last boss's own damage rules are untouched. Only the enemies of a run after a victory changed. A first run (Calm) is exactly as before.

## What changed

| Part | Defence I | Defence II | Defence III | Off switch |
|---|---|---|---|---|
| Ordinary enemies' health | x1.10 | x1.15 | x1.20 | Enemies' Numbers |
| How often they attack | x1.10 | x1.20 | x1.30 | the same |
| Their blows on the Knight | x1.05 | x1.10 | x1.15 | the same |
| Mini bosses' health | x1.15 | x1.25 | x1.40 | the same |
| Last boss's health | 838 | 948 | 1094 | The Last Boss |
| Harder rooms on the full route | Storage, Playroom | and Living Room | and Bedroom | The Harder Rooms |
| Wraps of the main rooms (15 becomes) | 17 | 20 | 23 | The Rooms' Wraps |

**Two numbers are lower than the plan's.** It started ordinary enemies at x1.20 and x1.35 for II and III, and asks for less health if an ordinary run gets over 20% longer. With an ordinary weapon the rooms' bugs took 34% longer at III, so they are x1.15 and x1.20 now: 18% and 19% longer. Every new move stays.

**One blow never grows into a defeat.** The Knight has 120 health. A mini boss's charge, giant web or bomb already takes 95 to 120 on Calm, so the level adds nothing to a blow of more than 100.

The switches are in `Tools > 429 Game > Adventure > Defence Rebalance`. The numbers are in `Assets/Resources/Protect The Green.asset`, under Defence. A switch off, or an empty table, is the game as it was on 26 December.

**Tactics** (switch: Enemies' Tactics). Every planned move shows first (raised feet, a twitch), comes one or two at a time and lands at least 0.55 s after the last blow. Nobody signals while the player is stuck in a web, and then only one may come at a time (the bugs a dying mini boss calls still come non-stop, the owner's rule of 2026-12-10).

| Enemy | Defence I | Defence II | Defence III |
|---|---|---|---|
| Spiders | Open with a web | A friend comes in after a web that hits | One more follows after a web that misses |
| Cockroaches | Dodge more often | One comes round by the side, in view | One plays dead, twitches hard, then comes |
| Barrel bees | Change sides before a dive | Dive from two angles | Two dives in a row, then a long hang |
| Mini bosses | Back off less | Their big move comes once early, under 75% health; one without a big move gets its kind's, twice at most | Under 30% health: two attacks, then 2.2 s of rest |
| Giant fat one | Leaps sooner | Shakes one bug loose now and then | Every other leap it charges straight on, then stands dazed 2.2 s |

**Harder rooms.** A protection room comes in its changed form, as before. A scheduled room without its protection has one staged move in its wave instead, never both: Storage a web and a partner, Bedroom one from the side, Living Room one from the side behind another in front, Playroom one marks its run and the next comes as it backs off.

**The last boss** has three parts after a victory: The Challenge, The Resistance (under 65%) and The Last Stand (under 30%).

- His moves add up: Defence I the second slam, II also the two slow balls, III both in turn.
- Quick hits used to bring his spin every time, so a strong player never saw a new move (0 of 3 test fights). Now his level's own move follows right after that spin, each once a fight.
- For a slam that has a second he slides back a step as his arms go up. It used to land 3.8 m in front of him, so a player close to his body had nothing to fear.
- His answer to quick hits waits while he stands open after a new move.
- If nothing has touched the player by 65%, he calls one or two bugs, once. Never more than two of them live.
- In the last stand he strikes twice, then stands open for 2.2 s. At Defence III the second slam is followed by the two balls, then the same rest.
- His damage, his true form at 40%, his dizzy times and the one-second warnings are as before. He never heals and is never protected.

## The last boss, measured

Five fights for each line, with the same random numbers before and after. The scripted player walks in and swings; every second one steps aside from what it sees coming. It never blocks. Seconds are the middle fight, with the fastest and slowest in brackets.

| Player | Level | Before, seconds | Now, seconds | Plan's goal | His new move shown | True-form attack |
|---|---|---|---|---|---|---|
| Legendary sword, +10 | Calm | **21** (16 to 39) | **21** (21 to 22) | 20 to 30 | - | 2 of 2 |
| Legendary sword, +10 | Defence I | **30** (20 to 47) | **37** (22 to 78) | 25 to 40 | 5 of 5 | 5 of 5 |
| Legendary sword, +10 | Defence II | **26** (23 to 43) | **31** (22 to 59) | 30 to 45 | 5 of 5 | 5 of 5 |
| Legendary sword, +10 | Defence III | **25** (24 to 42) | **42** (39 to 56) | 35 to 55 | 5 of 5 | 5 of 5 |
| Wooden sword, +4 | Calm | **114** (90 to 128) | as before (nothing changed on Calm) | - | - | - |
| Wooden sword, +4 | Defence I | not measured | **128** (122 to 152) | - | 5 of 5 | 5 of 5 |
| Wooden sword, +4 | Defence II | not measured | **138** (103 to 158) | - | 5 of 5 | 5 of 5 |
| Wooden sword, +4 | Defence III | not measured | **137** (115 to 223) | - | 5 of 5 | 5 of 5 |
| Wooden sword, nothing spent | Calm | not over in 150 s, 253 to 333 health left | as before (nothing changed on Calm) | - | - | - |
| Wooden sword, nothing spent | Defence I | not measured | not over in 150 s, 424 to 487 health left | - | 5 of 5 | 0 of 5 |
| Wooden sword, nothing spent | Defence II | not measured | not over in 150 s, 290 to 428 health left | - | 5 of 5 | 3 of 5 |
| Wooden sword, nothing spent | Defence III | not measured | not over in 150 s, 453 to 643 health left | - | 5 of 5 | 0 of 5 |

Other builds at Defence III, each fight in seconds:

| Player | Fights |
|---|---|
| One legendary sword in both hands, +10 | 17, 17 |
| Two legendary swords, +10 | 26 |
| Two wooden swords, +10 | 34 |
| Legendary sword and shield, +10 | over 149 (153 health left) |
| Wooden sword and shield, +10 | 112 |
| Boong Gun, +10 | 33, 35 |
| Nothing spent, but a legendary sword found | 96, 111, 90 |
| Chaos boss, legendary sword +10 | 43, 68, 44 |

- **The one with both hands on a legendary sword stays quick on purpose** (the owner, 2026-12-27: leave it).
- The scripted player is healed all the time, so these are lengths, not wins. A player who only stands and swings has lost his 120 health after 4 to 9 seconds at every level, Calm too: blocking, stepping aside and healing decide it. How often a real player wins is for the headset.

## Groups of enemies, measured

One group at a time for 28 seconds, against a player who stands there and hits for 2 (nothing spent). Each cell is Calm / I / II / III.

| Group | Health of the first one | Attacks in 28 s | Damage to the player | Planned moves shown |
|---|---|---|---|---|
| 6 small spiders, Storage | 10 / 11 / 12 / 12 | 23 / 29 / 23 / 24 | 156 / 234 / 216 / 219 | 0 / 2 / 1 / 2 |
| 6 spiders, Bedroom | 12 / 13 / 14 / 14 | 26 / 22 / 23 / 21 | 269 / 263 / 291 / 263 | 0 / 0 / 3 / 10 |
| 6 small roaches, Living Room | 12 / 13 / 14 / 14 | 29 / 28 / 24 / 24 | 172 / 176 / 201 / 212 | 0 / 0 / 8 / 7 |
| 6 roaches, Playroom | 19 / 21 / 22 / 23 | 22 / 22 / 19 / 21 | 217 / 163 / 122 / 148 | 0 / 6 / 12 / 12 |
| 5 barrel bees | 9 / 10 / 10 / 11 | 15 / 15 / 10 / 19 | 135 / 154 / 117 / 242 | 0 / 2 / 3 / 7 |
| Mini spider | 68 / 78 / 85 / 95 | 6 / 6 / 5 / 5 | 136 / 166 / 153 / 148 | 0 / 0 / 0 / 0 |
| Pumpkin-butt spider | 203 / 233 / 254 / 284 | 5 / 5 / 5 / 5 | 224 / 241 / 242 / 249 | 0 / 0 / 0 / 0 |
| Mini roach | 208 / 239 / 260 / 291 | 6 / 7 / 6 / 4 | 351 / 376 / 290 / 200 | 0 / 0 / 0 / 0 |
| Pumpkin-butt roach | 324 / 373 / 405 / 454 | 7 / 7 / 7 / 6 | 367 / 337 / 349 / 343 | 0 / 0 / 0 / 0 |
| Mini bee | 85 / 98 / 106 / 119 | 0 / 0 / 0 / 0 | 124 / 129 / 132 / 173 | 0 / 0 / 0 / 0 |

- Each cell is one go, and the same case can come out very differently: the mini roach at Defence III attacked 7 times for 420 in one go and 4 times for 200 in another. Read the whole column, not one cell.
- Against a player who hardly hits back the damage of all ten together is about the same at every level (2151 / 2239 / 2113 / 2197). Three ordinary enemies at most strike at the same time, two of a planned move, and a stuck player has only one on him: that sets the limit, on Calm too. The level shows when the player fights back: see the next table.
- The attack frequency shortens only the rest between attacks, as the plan says. Warnings, run-ups and moves keep their time, so the real number of attacks grows by less than x1.10 to x1.30.
- The shortest time between a planned blow and the one before it was 0.55 s.

How long they last, in seconds. The scripted player stands still and waits for them to come, so a player who goes to them should be quicker.

With an ordinary weapon (6 a hit), each group twice:

| Group | Calm | Defence II | Defence III |
|---|---|---|---|
| 6 small spiders, Storage | 17 | 19 | 20 |
| 6 spiders, Bedroom | 23 | 23 | 25 |
| 6 small roaches, Living Room | 35 | 45 | 44 |
| 6 roaches, Playroom | 49 | 59 | 58 |
| Together | 124 | 146 (+18%) | 147 (+19%) |
| Damage to the player in all eight fights | 926 | 1185 (+28%) | 1373 (+48%) |

Mini bosses with a strong weapon (16 a hit), once each:

| Mini boss | Calm | Defence I | Defence II | Defence III |
|---|---|---|---|---|
| Mini spider | 50 | 57 | 75 | 82 |
| Pumpkin-butt spider | 136 | over 150 | over 150 | over 150 |
| Mini roach | 96 | 108 | 115 | 132 |
| Pumpkin-butt roach | over 150 | over 150 | over 150 | over 150 |

## Checks

| Check | Result |
|---|---|
| Harder rooms, 1,000 planned runs a level | Exactly 0 / 2 / 3 / 4 in every run |
| Wraps of the rooms, Calm / I / II / III | 10: 10 / 12 / 13 / 15. 15: 15 / 17 / 20 / 23. 20: 20 / 23 / 26 / 30. 25: 25 / 29 / 33 / 38. The hat's sign and the payment use the same sum |
| Levels with 0 to 6 wins, Calm chosen after a win, a new win | The newest level is on at first, then the player's choice stays |
| Defence III, a quit in the Bedroom, the game started again | Same run, same room, same level and numbers |
| A game over at Defence III | A new run at the same level |
| Old saves with 0, 1, 2, 3 and 5 wins | Nothing lost; a run that was already going stays Calm, its next run gets the newest level |
| All five switches off, Defence III | Every number is times 1 |
| 16 roaches in the Playroom, on this PC's Editor | 5.5 and 5.7 ms a frame off, 5.6 and 5.8 ms on |
| The boss's last stand, the same | 6.0, 6.3 and 7.3 ms off, 6.3 and 6.8 ms on (each fight in a row a little slower, on or off) |
| A whole run at Defence III, played by the bot (bare fists, nothing spent, before the health was lowered) | Start to victory and on into a new run, 0 shortcuts, 32.1 minutes. Eight runs before the change: storage, bedroom, living room and playroom fights 71 / 147 / 171 / 224 s in the middle, now 103 / 162 / 423 / 362 (the Living Room came with the giant cockroach) |
| The whole project on Halloween, Defence III | Boss with the legendary sword 33, 55 and 78 s with his pumpkin face and new moves; bugs, bees, mini bosses and the fat giant fight as at Christmas. Every one of the 160 season files is back byte for byte |

## Changed files

- New: `Scripts/Adventure/DefenceNow.cs`, `Scripts/Enemies/SpiderBrain.Defence.cs`, `Scripts/Adventure/Editor/DefenceMenu.cs`.
- Changed: `GreenChallenge.cs`, `ProtectSettings.cs`, `Encounter.cs`, `RewardShow.cs`, `SpiderBrain.cs` with its `.Gang`, `.Duel` and `.Roach` parts, `AdventureSpidersAndBees.cs`, `FatPumpkin.cs`, `GhostBalloon.cs`, `BowlingPumpkin.cs`, `SpiderBarrelCharge.cs`, `SnowBossFace.cs`, `PumpkinBossBrain.cs`, `PumpkinBossBrain.Challenge.cs`, `PlayerDamageShare.cs`, the PlayMaker action `FloatSubtractRandom.cs`.
- Asset: `Assets/Resources/Protect The Green.asset`. No scene and no prefab was changed for this.

## Left out, on purpose

- The plan's subtitles for the Fairy's card (The Shadows Return and so on): the owner wants short text.
- The boss's direct damage, as the plan says.

## Still to be tested in a headset

- Is each level fun and fair for a person: with nothing spent, with ordinary gear, with a full legendary sword?
- Do you see each planned move coming, seated and standing? Can one hand block it?
- The boss's step back before his double slam, and his open moment afterwards.
- How often a run is won at each level.
- Frame rate on the Quest itself.
