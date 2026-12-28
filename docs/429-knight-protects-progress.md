# The Knight protects the Green: what is built and what was measured

Started 2026-12-26. Plan: [429-Knight-Protects-the-Green.md](../plan/game/429-Knight-Protects-the-Green.md). Story: [429-Story.md](429-Story.md).
Tested in the Unity Editor only. **Nothing here has been in a headset yet.**

| Phase | State |
|---|---|
| 1. Bedroom: Take Cover, and the rooftop's tree makes the same move | **Done**, tested in Play in the Editor, ready for a build |
| 2. Storage, Living Room, Playroom | **Done**, tested in Play in the Editor, ready for a build |
| 3. After a victory | **Done**, tested in Play in the Editor, ready for a build |
| 4. The last boss after a victory | **Done**, tested in Play in the Editor, ready for a build |


> **2026-12-28:** Snowball War takes the place of Return To Sender in the Living Room, and the other three protection rooms are bigger after a victory ([final plan](../plan/game/429-Hunt-Plan-Final.md), [morning report](../plan/game/429-Morning-Report.md)). Below is how it was on 2026-12-26.

## Phase 1: Take Cover and the tree

**What the player does.** The Bedroom has a sixth challenge. A green shoot stands on a small pillar an arm's length away, with two pillows floating beside it. A shadow in the corner fires three slow shots at the shoot. Any pillow, hand, thrown thing or the player's own body stops a shot. The shoot straightens, turns to the Knight and opens a leaf. Then the laughing one falls out dizzy and the room goes on as always.

**On the rooftop.** When the two giants climb up and the tree still stands, it trembles away from them. When they stand tall it bends over the Knight with open leaves, then takes the blow as before. The 120 seconds, the gates, the damage and the order of the road are not touched.

| Case (Play in the Editor, profile `_claude_test`) | Result |
|---|---|
| Hand, pillow, thrown pillow, body | Won in 14 to 22 s, 3 shots stopped |
| All shots missed, then the shoot touched | Each touch counts as the step. Won in 19 s; the shots are slower after two misses |
| Nothing done | After 45 s without a step he comes out by himself, no reward (76 s in all) |
| Pause in the middle of a shot | The shot waits, then flies on |
| Falling in the room | A new run, half the Wraps once (15 to 8), nothing left behind |
| Quit in the room and go on | The same room again, paid once |
| Reward | 15 Wraps and 2 candies, once a run. The second time in the same run pays nothing |
| The fight after it | 5 bugs before the seed, then the road as before |
| Tree standing | The tree takes the blow, the player loses 0, then `BOSS` |
| Tree gone | No movement is shown, the player loses 240 as before |
| Switch off | The challenge never comes in 1,000 runs, or the tree stays still |
| Christmas and Halloween | Both work (see Halloween below) |
| Frame time | 6.8 ms, the same as The Imposter's 6.8 ms; 137 batches against 261 |

**While the shoot needs the Knight, no box spits a book and no bomb box rolls in** (`BoxBomb.RestAll`). One danger at a time. They wake again as soon as it is safe.

## Phase 2: the other three rooms

| Room | Challenge | What the player does | Effort | Bugs before the seed | Reward |
|---|---|---|---|---|---|
| Storage | Under The Crates | Take the box off two flattened shoots, by hand or with a punch | 1 | 3 | 10 Wraps, 1 candy |
| Living Room | Return To Sender | Hit or throw slow balls back at two purple seals | 2 | 4 | 20 Wraps, 3 candies |
| Playroom | Build It Back | Put a block in each of two gaps in a small bridge | 1 | 4 | 15 Wraps, 2 candies |

| Case (Play in the Editor) | Result |
|---|---|
| Storage: punched, lifted, box broken | Won in 7 to 10 s |
| Living Room: hit back, caught and thrown, straight at the seal | Won in 5 to 8 s. After four misses, a ball from the floor works too (13 s) |
| Playroom: placed, dropped, thrown away, put in the wrong gap | Won in 9 to 33 s. A lost block comes back |
| Nothing done, any room | After 45 s without a step he comes out by himself, no reward |
| Falling, then a revive | The room goes on where it was |
| Falling for good | A new run, half the Wraps once, nothing left behind |
| Christmas and Halloween | Both work (see Halloween below) |

The bot plays faster than a person: the plan's 20 to 40 seconds can only be judged in a headset.

**Frame time in the Editor** (main thread, 6 seconds each)

| Room | Before (the classic challenge) | New challenge |
|---|---|---|
| Storage | 6.7 ms | 6.8 ms |
| Bedroom | 6.8 ms | 6.8 ms |
| Living Room | 6.9 to 7.4 ms | 6.7 to 7.5 ms |
| Playroom | 7.2 ms | 6.4 ms |

## Phase 3: after a victory

**How hard, by the slot's wins.** The newest level is on at first. On the Fairy's card a row of leaves under The Path lets the player pick a lower one, and that choice stays.

| Wins | Level | What is different |
|---|---|---|
| 0 | Calm | Everything as in phases 1 and 2 |
| 1 | Defence I | One protection room a run in its harder form. The first return always starts with Under The Crates |
| 2 | Defence II | Two harder rooms a run |
| 3 and more | Defence III | Still two, so it never grows without end |

| Room | Its harder form |
|---|---|
| Storage | One more box slides back at a shoot, 6 seconds, with its way shown. Stop it or move it aside. If it gets there, a touch raises the shoot |
| Bedroom | The shots come from two sides in turn |
| Living Room | A spider sits on one seal and hops to the other. A hit keeps it off for 5 seconds |
| Playroom | The bridge has a fork. The light shows the right gap; a block in the wrong one comes back |

**Small signs, nothing to press.** A shoot opens its leaves beside the player after a protected room's seed piece. After a real game over a flattened leaf lies at the start and stands up when they raise a hand or walk on. The free Fairy looks over to the way they come from, about a quarter of the time.

| Case (Play in the Editor) | Result |
|---|---|
| The leaves on the card, 0 to 6 wins | Right level each time, the choice is kept over runs and after quitting |
| A run that was already going (old save) | Stays Calm, nothing in it changes. Its next run gets the newest level |
| Storage, harder: stopped, left to slide in, broken, nothing done | Won in 12 to 18 s; nothing done: he comes out by himself after 45 s, no reward |
| Bedroom, harder: all stopped, all missed, quit and go on | Won in 17 s; all missed: he comes out by himself, no reward; the same room again after quitting, paid once |
| Living Room, harder | Won in 7 to 9 s with the spider on a seal |
| Playroom, harder: right and wrong gap | Won in 12 to 15 s; the wrong block comes back |
| Falling for good | A new run, half the Wraps once, nothing left behind, the leaf stands up |
| 1,000 simulated runs for each level, new and used slots | 0 against the rules, 0 different after a reload, 0 the same as the run before |
| Christmas and Halloween | Both work (see Halloween below) |

**Mended while testing**

- A box with furniture right behind it could be pushed for half a minute without counting. A small push by hand is enough now, and the boxes look for a spot with room behind them.
- A box shot or thrown at in its first three seconds was put back every time. Twice at most now.
- The spider on the seals was invisible. The flattened leaf never showed, then was hard to see. All three are right now.
- The box that slides back took 15 seconds instead of 6, because the floor held it.

About one run in six has no protection room at all, because the player's own hat picks decide.

## Phase 4: the last boss after a victory

**Instead of growing with every win, it learns.** It stays as big and pushes as hard as the first time.

| Level | Health | One move more | A bug from a blow that hurts |
|---|---|---|---|
| Calm (no win) | as ever | none | none |
| Defence I | +5% | Every third slam comes down a second time, in the same place, 1.2 s later. A ring on the floor shows where, two stars show his fists. Step out of the ring, or hit a fist and it is off | 1 |
| Defence II | +10% | Two slow balls instead of a punch or throw. Catch them, knock them back, or step aside | 1 |
| Defence III | +15% | These two in turn | 1 or 2 |

A bug comes at most every 12 seconds and never more than two are alive. After an extra move it stands 2.2 s longer, with snowballs in reach.

**This replaces the rule of 30 November** (10% bigger, 15% harder push, 20% more health a win, 1 to 5 bugs a punch). The owner decided it on 2026-12-26: "Keep new moves". The old rule is still there: `On or Off: The Boss After A Win` brings it back.

| Case (Play in the Editor) | Result |
|---|---|
| Defence I, stepped out of the ring | 0 hits |
| Defence I, stood in the ring | Hit each time |
| Defence I, a glowing fist hit | The slam is off every time |
| Defence II, caught or knocked back | Every ball that came close was answered |
| Defence III, 75 s | 3 second slams, 4 throws, 2 or 3 bugs, never more than 2 at once |
| Damage in 75 s to a player who only stands there, 3 wins | 2,835 to 3,056 with the levels, 3,913 with the old rule (one run each) |
| Health with 3 wins | 838 with the levels, 1,166 with the old rule |
| Switch off | The old rule again: bigger, 1,166 health, 7 bugs in 75 s |

**Two faults of the ring, mended:** it could float up to a metre over the snow, and it was drawn with light only, which nobody sees on snow. It is a solid orange now with a dark edge.

**A fault of the game itself, found here and mended.** At Christmas, one hit on the snowman's arm threw the arm out of the arena: the elbow was 72 m from the shoulder in under a second, and it never came back. Two scripts moved the same bones and each took the other's place for the start of its own (`SnowBossBody`, new on 25 December, and `PartJiggle`). Tried with the boss levels off, so it is not from this work. The builds since 25 December should have it. Now 60 hits leave the arms as they are (1.5 m at most, as without a hit).

**The rooms' waves** are the fixed smaller ones of phases 1 and 2. They do not shrink or grow with the wins.

## Halloween

The first Halloween checks of phases 1 to 3 were not real ones: they only changed the code's setting, and the rooms still wore Christmas. On 2026-12-26 the whole project was put on Halloween with the theme menu, tested, and put back. All 158 files are byte for byte as they were.

| Case (Play in the Editor, project on Halloween) | Result |
|---|---|
| Under The Crates, Take Cover, Return To Sender, Build It Back | Won in 8.7, 22.3, 7.4 and 15.8 s. 10, 15, 20 and 15 Wraps, paid once |
| Their harder forms | Won in 17.6, 16.5, 9.0 and 14.6 s |
| Seed sign, fallen leaf | Both show |
| The rooftop's tree | Leans 11 degrees and takes the blow, the player loses nothing, then the last boss |
| The last boss, Defence III | 838 health, the second slam stopped by a fist, throws answered, 2 bugs at most |
| A whole run by the bot, new slot, no shortcuts | Start to ending to a new run in 23.4 minutes, the last boss beaten in 276 s. It drew none of the four new rooms |

## Saves from before

Five slots in the old form (without the new fields), each with a real start of the game in the Editor. They were made from one test slot, not taken from the owner's saves.

| Wins | Left at | What happened |
|---|---|---|
| 0 | The Bedroom | Goes on there. This run and the next are calm |
| 1 | The Living Room | Goes on there with the old boss rule. The next run is Defence I |
| 2 | The rooftop | Goes on there with the old boss rule. The next run is Defence II |
| 3 | The last boss | A new run, as before this work. Defence III |
| 5 | The start | A new run. Defence III, the highest |

Candies, seed pieces, unlocks, revives, health and the seed of a run that goes on are all as they were. Read back without the new fields, as the build before would, nothing else is missing.

## Whole runs at Christmas

The bot played an old slot with one win from the start rooftop to the ending and into a new run, with no shortcuts, in 23.4 minutes (2026-12-26, `PlayThroughBot_2026-12-26_2047.md`). The bot cannot die and does not dodge, so this shows that the road is whole, not how hard it is.

| Part | Result |
|---|---|
| The start after a win | The Fairy is free, her card shows Defence I, The Path starts the run |
| Under The Crates, harder form (the first run back) | Won after 11 s |
| Take Cover, Return To Sender | Won after 22 s and 4 s |
| The last boss, Defence I, in his furious form | 1,145 health, beaten in 343 s |
| After the ending | 2 wins, the next run is Defence II, no shoot, ball or challenge left over |

The bot had never played a second run. It now goes up to the free Fairy, picks The Path and takes her seed (`PlayThroughBot.cs`, a test tool only).

**The secret early win** still works, in an ordinary Living Room and in Return To Sender. While a challenge is on, the laughing one is only a figure; once it is won he comes out for real, and left alone he grows as before (made to grow by his own FSM, without the 300 s wait). He came as the last boss of this run's level (765 health), the card said he was beaten early and the win was counted once. After the game's own ending the player stood at the start again, the Fairy was free and her card was there.

**Simulated:** 1,000 runs for each level, for a new and a played slot, with the real switches: 0 against the rules, 0 different after a reload. Without a win about 7 runs in 10 have at least one of the four rooms, after a win more than 8 in 10.

## Only a headset can show

1. **The four rooms, without reading anything.** Is it clear what to do? Does the shoot matter to you?
2. **Take Cover:** is guarding the shoot comfortable, seated and standing, with either hand? You should never need to crouch or raise an arm over your shoulder.
3. **Under The Crates, Build It Back:** are the boxes and blocks in easy reach? Is a small push enough?
4. **Return To Sender:** is there time to catch or hit the ball? Do you see which seal it belongs to?
5. **The rooftop:** do you notice the tree making the same move, or are you too busy fighting?
6. **The last boss after a win:** do you see the orange ring in time to step out? Is hitting a glowing fist fun? Is he hard enough, now that he no longer grows?
7. **The leaves on the Fairy's card:** clear, and easy to point at?
8. **Length:** the plan wants 13 to 19 minutes for a run. Are your arms tired at the end?
9. Without sound, in the dark rooms, and in a small play space.
10. **Frame rate** in the headset, above all with three giants and with the boss's two bugs.

If the four rooms feel different enough from each other, the plan has four more: Divert (Storage), Lantern (Bedroom), Grip (Living Room), Domino (Playroom). They are **not built**; they wait for this answer.

## The switches

`Tools > 429 Game > Adventure > Protect The Green` turns each part on or off, without a scene to save. They are also ticks on `Assets/Resources/Protect The Green.asset`.

## How it worked before (the before numbers)

Read from the saved scene, prefabs and settings on 2026-12-26, before any change. Measured times are marked.

### The Bedroom

| Thing | Before |
|---|---|
| The road | Checkpoint `CP 2.5 - BR` → green path → hat table with two hats → the room's own set → the laughing one breaks (`Pumpkin_2`) → the mini boss escapes → the fight (`Enemy1 - Wait`) → seed piece → green path out → bonus round → Living Room |
| Variants | 5: The Bedroom, Chaos Bedroom, Pumpkin Party, Pillow Fight, The Imposter. All on, equal weight. One hat of the two is always one of the last two |
| Effort (1 light, 3 heavy) | 2, 3, 2, 1, 1 |
| Bugs before the seed | 8, 8, 8, 6, 6. The manager's own number is 12. At most 5 at a time, the boss comes with 2 left |
| Wraps | 10, 25, 15, 15, 20, paid once a run |
| Where things stand | 59 spawn points under `--Bedroom--`. The laughing one comes from `Pumpkin_2_Random_Pos`. Rooms with an encounter leave that point out and make him themselves |
| Stuck | After 150 s he comes out by himself, without the reward |

### All rooms

15 variants: 3 Storage, 5 Bedroom, 4 Living Room, 3 Playroom. The run's own seed number picks them, so a reload offers the same. Never two heavy rooms in a row, never two barrel rooms, always one light room. In a slot's first run the Storage and the Playroom are the ones everybody knows.

### The rooftop's tree fight

| Step (`Info` on `Rooftop_Base_Z`) | What happens |
|---|---|
| `Roof_Start` | The tree grows from the planted seed. Five pieces are 100% health and leaves, each piece more or less 20%. Bugs come for it for 120 s, a gate opens every 31 s |
| `Call Boss` | Two giants come up |
| `Wait` | A sound and a last breath |
| `End` | The giants smash. A tree that still stands takes the whole blow and breaks, with the sound `A_magical_glowing`. With no tree the player loses 240 on landing |
| Then | `BOSS`, the final fight |

The rooftop in the game is `Rooftop_Base_Z`, not the kit rooftop the plan names (the owner went back to it on 3 December). The tree already took the blow; nothing told the player that it chose to.

### What is saved, and when

| What | When |
|---|---|
| Run number, seed, chosen rooms and hats, rewards taken | In the slot, at a choice and at a payout (`AdventureRun`) |
| Checkpoint | On entering each room, the rooftop and after a bonus round. The final boss is a checkpoint that loads as a new run |
| Boss wins | `Boss_Win_1` to `Boss_Win_5` and `Story_Boss_Beaten`, in the state `Thank For Playing` |
| Wraps, Boss Seeds, coins, armor, health upgrades | In the slot, kept over runs |

### What each player sees

| Player | At the start | In the rooms | At the end |
|---|---|---|---|
| First time | Darkness, the Fairy's weak light and calls, the laughing attacker, she is gone | Her "Please... find me..." at each seed piece | The jar, the rescue, the spiral, the chest |
| Fell before winning | An empty purple cage, the guide Knight on the path | The same | The same |
| Has won | The Fairy, free, asks "Choose your path" | The same rooms, no calls. Nothing says why the Knight goes back | No jar. The giant is 10% bigger, pushes 15% harder and has 20% more health for each win, up to five wins. Its punches let out 1 to 5 bugs |
