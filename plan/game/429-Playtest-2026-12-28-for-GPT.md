# 429 | Playtest of 28 December 2026, for GPT

Written by Claude on 2026-12-28 from the owner's recording, the game's log and the project files. The owner played in the headset (PC VR, Christmas look, a slot with one win, so level Defence I): 35 minutes, two runs. Times are times in the video. Health is read off the screen, so times are right to about 2 seconds.

**Nothing has been fixed or changed yet.** The owner wants this report first, then a plan made together, then the fixes.

## What the owner said

> "There are some game mode is kind of weird and too easy. Like sender or something. The skull need to remodel also, the jigsaw puzzle picture when there is no puzzle is using old pumpkin image. We create beautiful rooms for player to play hide and seek with snowman head, I want more rooms with different set up of furnitures and hide places instead of just break snowman head right away and get the game going, this make Player have no time to enjoy around and discover stuffs. The boxing match is too easy also. Right now only the last boss gives a fight, the rest are too easy."

## The short version

1. **The rooms go by too fast.** A decorated room lasted 8 to 58 seconds, then its walls went away.
2. **Hide and seek loses to the other hat.** It was on offer at all four hat choices, and the owner took the other hat each time. At three of the four, the other hat paid clearly more (17 to 29 Wraps against 12). At the fourth, hide and seek paid more but was the dark, upside-down room.
3. **Each room has one furniture layout** (plus a messy "chaos" one), so a second visit has nothing new to find.
4. **The challenges are tiny**, and most of them also make the fight after them smaller.
5. **Return To Sender is confusing**: the sender can't be hit, and one target was out of sight.
6. **The living-room boxing match ended in about 24 seconds, twice, on Expert.**
7. **Health piles up to 300 to 500**, so later fights stop being dangerous. It even went up during the rooftop defence.
8. **Two looks are old**: the skulls under the hats and the storage room's wall pictures.

Pictures: [wall pictures, skull, sender sign](playtest-2026-12-28/1-pictures-skull-sender.jpg) · [the four hat choices](playtest-2026-12-28/2-hat-choices.jpg) · [Return To Sender](playtest-2026-12-28/3-return-to-sender.jpg) · [boxing on Expert](playtest-2026-12-28/4-boxing-expert.jpg)

## The two runs

| Part | Run 1 | Run 2 |
|---|---|---|
| Storage, challenge | Under The Crates, about 54 s | Barrel Surprise, about 22 s |
| Storage, fight | 58 s, health 175 to 133 | 34 s, health stayed near 220 |
| Bedroom, challenge | Take Cover, about 16 s | The Imposter, **about 8 s** |
| Bedroom, fight | 66 s, health 220 to 0, revived | 66 s, health 273 to 0, revived |
| Living Room, challenge | Return To Sender, 58 s, mostly lost | The Giant, about 24 s |
| Living Room, fight | 75 s, health 393 to 48 | about 25 to 40 s, health 350 to 264 |
| Boxing bonus, Expert | K.O. in round 1, about 24 s, 20 hits | K.O. in round 1, about 24 s, 23 hits |
| Playroom, challenge | Paint Panic, 22 s | Paint Panic again, 24 s |
| Playroom, fight | 105 s, health 420 to 35 | 58 s, health about 420 all through |
| Rooftop, protect the tree | 100 s, **health up from 359 to 467** | Quit here with about 505 health |
| Last boss | 90 s, the owner lost | Not reached |

**What works:** the Bedroom's fight took the owner to 0 both times, and in run 1 the Living Room and the Playroom went down to 48 and 35. So the mini bosses do bite. What has no fight in it: the challenges, the boxing, the rooftop, and later rooms once health is high. It ran at 89 to 90 frames a second, with no errors that matter.

## Findings, with the cause

### 1. Hide and seek is there, but the hats talk players out of it

In the Storage and the Playroom the game picks the room. In the Bedroom and the Living Room the player picks one of two hats:

| Time | Hide-and-seek hat | The other hat (taken every time) |
|---|---|---|
| 5:50 | The Bedroom: 12 Wraps, 1 candy, eight bugs after | Take Cover: 17 Wraps, 2 candies, five bugs after |
| 9:38 | Chaos Living Room: 29 Wraps, 4 candies, dark | Return To Sender: 23 Wraps, 3 candies, four bugs after |
| 26:38 | The Bedroom: 12 Wraps, 1 candy, eight bugs after | The Imposter: 23 Wraps, 3 candies |
| 29:54 | The Living Room: 12 Wraps, 1 candy, seven bugs after | The Giant: 29 Wraps, 4 candies, one big bug |

At 9:38 the hide-and-seek room paid more, but it is the dark one. The Giant is hide and seek too (he hides, then one big bug comes), and it was the only time in eight rooms that the owner got to look for him.

The hiding itself is already rich. `Assets/Scripts/PlayGround/RunAwayPumpkin.cs` makes him hide, run, laugh and turn away. But he breaks after 7 to 15 damage, and **the room ends the moment he breaks**: the walls go and the bugs come. Finding him fast means losing the room fast.

### 2. One furniture layout per room

Each room is a list of marker points under one parent in GAMESTAGES (`Assets/Scenes/2 Game Scene.unity`):

| Room | Normal layout | Chaos layout | Size inside |
|---|---|---|---|
| Storage | `--MiniBedroom--`, 70 points | `--MiniBedroom_Chaos--`, 85 | about 7.4 m |
| Bedroom | `--Bedroom--`, 59 points | `--Bedroom_Chaos--`, 65 | about 7.4 m |
| Living Room | `--Livingroom--`, 65 points | `--Livingroom_Chaos--`, 71 | about 9 m |
| Playroom | `--Livingroom_Jenga--`, 50 points | `--Livingroom_Jenga Chaos--`, 35 | bigger, the block tower in the middle |

The plain room and every challenge use the normal layout (Pumpkin Party has its own set of pumpkins). Some challenges even leave furniture out. So the Bedroom looks the same in Take Cover, The Imposter, Pillow Fight and plain hide and seek. A new layout can be a new parent with its own marker points and the furniture that already exists.

### 3. The challenges are small, and they shrink the fight after them

From `Assets/Resources/Adventure Settings.asset`:

| Room | Challenge | What it asks | Bugs after | Bugs after the plain room |
|---|---|---|---|---|
| Storage | Under The Crates | 2 boxes | 3 | 4 |
| Storage | Box Mountain | Dig him out | 3 | 4 |
| Storage | Barrel Surprise | 6 heads | 3 | 4 |
| Bedroom | Take Cover | Block 3 shots | 5 | 8 |
| Bedroom | Pillow Fight | 6 heads | 6 | 8 |
| Bedroom | The Imposter | Pick 1 of 4, once | 6 | 8 |
| Living Room | Return To Sender | 2 hits | 4 | 7 |
| Living Room | Barrel Ambush | 10 heads and some bees | 5 | 7 |
| Playroom | Paint Panic | 8 slimes | 5 | 7 |
| Playroom | Build It Back | 2 blocks | 4 | 7 |
| Playroom | Toy Fortress | 4 blocks | 7 | 7 |

After a challenge he comes out dizzy with only 3 to 5 health, so there is no hunt at all. The levels after a win make bugs a little stronger (Defence I: health and pace x1.10, damage x1.05, mini boss health x1.15) but **never make these waves longer**.

### 4. Return To Sender

Two purple signs float left and right of a small plant. A snowman throws one slow ball at a time, and a ball that is knocked back flies to a sign by itself. Two hits and it is over.

- **Weird:** the name says to send it back to him, but he can't be hit. He only stands there.
- **Weird:** one sign was half out of view. After breaking the first, the owner spent about 36 seconds (10:02 to 10:38) walking after a loose ball with a purple diamond over it.
- **Easy:** a ball that gets through only makes the plant shake. Nothing is lost and nothing speeds up.

Code: class `ReturnToSender` in `Assets/Scripts/Adventure/EncountersGreenMore.cs`, numbers in `Protect The Green.asset`.

### 5. The living-room boxing match

Three rounds of 28 seconds, and three knockdowns in a round is a K.O. On Expert the three knockdowns need 7, 8 and 9 points of daze, times 1.8. A counter punch counts double, which is probably why about 20 good hits were enough. His punches never take the player's last health point.

Honest note from Claude: two boxing fights were made tougher on 27 December (the drawn snowman's fight and the first five fighters of the Boxing Arena). **This living-room bonus is a third fight, and those changes did not touch it.** It pays a lot too: about 145 candies, and health went from 120 to 263.

Code: `Assets/Scripts/Bonus/SparringRound.cs`, `PumpkinBoxer.cs`, `Assets/Prefabs/Bonus/Sparring/`.

### 6. Health piles up

Candy heals and health has no limit. That is the owner's own design. By the Playroom and the rooftop the owner had 350 to 500, so a normal bite no longer matters. On the rooftop the bugs gave more candy than they took health.

### 7. The skulls

When a hat is lifted, an old cracked skull with a horn appears (2:26, 9:46, 29:58). It does not fit the castle look of the doors, barrels and furniture. A full brief exists and is **not built**: [Castle skulls](../art/Skulls/README.md). The hats' skulls are its third step.

### 8. The storage room's pictures

One spot on the wall shows either the puzzle or a finished picture.

- **The finished picture** (`Picture_Hang_4`) is the old pumpkin king with a green jar. The puzzle beside it already has a Christmas picture.
- It was kept on purpose, as the story portrait of who took the Fairy. **The owner now says it looks wrong**, so that older choice needs a new decision.
- **A second old picture** hangs over the shelves (`Lair_Specimen_Board`): four heads, a spider turning into a pumpkin. It has no Christmas version either.

## Claude's ideas (proposals only, nothing agreed)

**A. Make hide and seek the heart of a room**
- He has to be found about three times. Each time he laughs, bursts away in a puff and hides somewhere else. The third time he is dizzy and can be broken.
- Small things to find in the wrong hiding places: a candy, a coin, a pet spider, a funny picture.
- No clock. The walls stay until the player breaks him.
- It pays as well as the other hat. One of the two hats is always hide and seek.

**B. More layouts:** about three each for the Storage, the Bedroom and the Living Room, with furniture that already exists. For example a library, a pillow fort, a dining room, moving day. The run picks one it did not use last time.

**C. Return To Sender becomes a duel:** he pops up from behind the furniture, the player knocks his ball back **at him**, and he gets faster after each hit.

**D. Challenges after a win:** a second, harder part, and the full number of bugs afterwards. First-time players keep the gentle version.

**E. Living-room boxing:** a K.O. on Expert should take about 60 to 75 seconds, and he should come back angrier after each knockdown.

**F. Rooftop:** more pressure on the tree after a win, so high health alone does not win it.

**G. Looks:** the hats' skulls first, then the storage room's two pictures at Christmas.

## Rules to respect

- First-time players keep a gentle game. Harder things belong to the levels after a win.
- Keep the player's strong upgrades, and health without a limit, unless the owner changes that.
- Christmas is live, and Halloween must still work. Slimes, candies and hats keep the owner's own models and look.
- No made-up sounds, no pop-up effect words, no vibration except when dealing damage (the block buzz stays). No jiggle on furniture. No snow on tables.
- His corner hiding spots belong to the owner: ask before moving them.
- A lost snowman head comes back with the same health and never moves the room on (`StagePumpkinRescue`).
- Models: clean and simple, few faces, no bevels unless a brief says so.
- The rooms must keep 90 frames a second on PC VR and stay possible on Quest.
- The Back Road is a secret: never in tips, trailer or store texts.

## What we need from GPT

1. A design for **hide and seek as a real mode** (A) and **the new layouts** (B): which rooms, where the furniture stands, where he hides, what there is to discover. Top-down sketches with positions in metres help most.
2. A better **Return To Sender** (C), or a reason to drop it.
3. Target times and numbers for D, E and F at first run, Defence I, II and III.
4. A Christmas picture idea for the pumpkin king's frame that still hints at who took the Fairy, without text.

## Questions for the owner

1. How long should one decorated room last? Claude suggests 60 to 90 seconds, with no clock.
2. That adds about 3 to 4 minutes to a run (run 1 took about 21 minutes). Is that fine?
3. The pumpkin king's portrait: new picture only at Christmas, or at Halloween too?
4. Should living-room boxing get tougher on every level, or only on Hard and Expert?
5. Is 300 to 500 health late in a run fun, or should enemies keep up with it?

## Not checked

- Each room was seen at most twice, so most challenges and all three plain hide-and-seek rooms were not in this recording.
- Boxing was only played on Expert here.
- The rooftop's exact number of bugs at Defence I was not measured.
