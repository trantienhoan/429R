# 429 | Playtest of 29 December 2026, for GPT

Written by Claude on 2026-12-29 from the owner's recording (22:42 minutes, their own build, PC VR, Christmas look, Defence I), the owner's notes and the project files. Times are times in the recording. Causes come from reading the code and the prefabs. Nothing was test-run for this report.

**Update, 30 December:** [GPT's plan](429-Playtest-2026-12-29-Action-Plan.md) came the same evening and is built: [progress](../../docs/429-playtest-12-29-progress.md). What follows is the state before it.

## What the owner said

> "The game is better but still too many tip board show up, like he's not this he's not that or this is not the game, please respect the Player, don't see them as stupid, leave them some discovery for them for find out themself. The fighting part is fun because there is at least few challenge in it, but the finding the snowball head feel not satisfying enough, make it harder, snowball head with more awareness, like they really want to hide from the Player, also, don't set the shelf in middle of the room, that's weird."

> "And the Whack the snowball head special stage when Player hit the snowman, there is no feeling or contact there, make it more satisfying like bigger break or impact effect, bomb does not look like a bomb at all, I don't like coal and that stool is too big it's overlapsing the game machine."

> "I didn't beat the boss but I really like the challenge, after beating the boss 1st time and the Fairy is rescused, when Player is about to die in boss fight, give a high chance for Fairy to come and give life for the Player. Oh there is also the candle in rooftop stage, help me re-new it to our style now."

## The points

| # | Point | Cause | Size of the fix |
|---|---|---|---|
| 1 | Too many boards | 19 dark cards in 16 minutes. 13 only repeat what the player just saw or chose | Small |
| 2 | Finding him is too easy | He stands still until the player is 1.3 m away, and his own hints give him away | Large |
| 3 | Shelves in the middle | Six of the hide-and-seek layouts put tall shelves there on purpose | Medium |
| 4 | Whack has no contact | The mallet goes through the head, and the head is gone in the same moment | Medium |
| 5 | The bomb is a lump of coal | A Christmas swap for the skull. It sits low in a red ring | Small, art |
| 6 | The stool is too big | It reaches 5 to 14 cm into the table | Small |
| 7 | The Fairy saves the player at the boss | New | Medium |
| 8 | The rooftop candle looks wrong | The start rooftop's candle wears the **rock floor** texture | Small, art |

**Keep as they are:** the bug fights, the mini bosses and the last boss's challenge. The owner likes them. The run held about 90 frames a second.

## 1. Fewer boards

Pictures: [the cards](playtest-2026-12-29/1-boards.jpg)

There are two kinds. The **dark cards** float in front of the eyes by themselves. The **green boards** are choices, prizes and the guide Knight.

### The 19 dark cards

| Kind | Cards | Suggestion |
|---|---|---|
| Says what he just did (7) | NOT HIM! 5:36, 5:45, 5:58 · THAT WAS HIM! 5:53 · THERE HE IS! 9:33 · HE GOT AWAY! 14:18 · LAST TIME! 14:28 | Take out |
| Repeats a choice just made (6) | SWEETHEART 5:07 · CANDY MAGNET 8:46 · CHAIN ZAP 13:28 · BONUS ROUND! 7:47, 11:25, 17:01 | Take out |
| Name and goal of a room game (4) | MOVING DAY 2:16 · THE IMPOSTER 5:31 · SNOWBALL WAR 9:15 · TWIN FORTS 14:00 | Name only, the first time on a save. Then nothing |
| News (2) | NEW POWER! 1:05 · LEVEL UP 10:41 | Keep NEW POWER! once. LEVEL UP stands beside its own chest, so the chest can say it. **Correction, 30 December:** that was wrong. It was the Level 10 card next to a mini boss's chest |

- **The Imposter is what the owner means:** five cards in 27 seconds, from 5:31 to 5:58.
- The game already shows all of it without words. A wrong head pops with its own sound and a bug jumps out. The real one laughs. A beaten one has stars round his head.
- The same kind of card can also show **BEES!**, **HE CAME OUT!**, **OVER THERE!**, **THE GIANT!** and the lines of the mini bosses that come back. They need the same decision.

### The green boards

- **Ten choices:** the path, three magic candies, three bonus rounds, two hat tables and planting the last seed. Keep them. They ask something.
- **Shorter words on them.** A hat sign has a name, two lines, two prizes and a warning ("The wrong ones bite"). The name and the prize are enough, and the trap becomes a surprise.
- **Four ROOM CLEARED signs and one score board.** The Wraps already fly to the player. GPT may decide.
- **The guide Knight's tips** (0:57, 22:04) stand on the start rooftop only. They can wait until the player walks up to him.

### A rule to agree on

**Show it. If that isn't enough, let him be heard, then let the room help. Words come last, and only once.** A lost first-time player still needs help. After about 40 seconds without progress the room could give a clue: a laugh, a wobbling box, footprints.

**Where:** nearly all the dark cards go through one function, `Encounter.Say` in `Assets/Scripts/Adventure/Encounter.cs`. The bonus title is in `PlayBonusRound.cs`, the news cards in `LevelUpNotice.cs`. One switch per kind is possible.

## 2. A head that really wants to hide

| Room | Game | Time | What happened |
|---|---|---|---|
| Storage | Moving Day | about 85 s | The player smashed everything. No place hid him any more, so he gave up hiding |
| Bedroom | The Imposter | 38 s | Four heads, hit one after the other |
| Living Room | Snowball War | 18 s | Five heads that throw. No search in it |
| Playroom | Twin Forts | 46 s | Found after 18 s, again after 10 s, broken 18 s later |

**Why it is easy** (`Assets/Scripts/Adventure/HideAndSeek.cs`, numbers in `Assets/Resources/Hunt And War.asset`):

- He picks a good place, then **stays there** until the player is 1.3 m away. He never looks or listens.
- When found, he vanishes in a puff and appears elsewhere. There is no chase to win.
- He helps the player: a laugh after 8 s, two jumps after 16 s, and after 25 s he moves **closer**.
- Smashing beats searching. When the furniture is gone, so are his places.

**Ideas, for GPT to choose from:**

1. **He watches.** He notices the player coming at about 3 m and hears smashing nearby.
2. **He sneaks away while the player looks elsewhere**, on foot, to the next cover. Turn round fast and you see a hat slip behind the bed. This is the best moment to build.
3. **He goes quiet when you are near.** He laughs only from far off. Close by, the clues are a wobbling box, a falling book or tracks in the snow.
4. **He pretends.** Eyes shut among the ordinary snowballs. Looked at for long, he peeks.
5. **He runs when found**, instead of the puff. The player can cut him off or throw something.
6. **He tricks once a room:** he knocks something over in another corner.
7. **Some places survive.** Three or four solid ones in each room, so smashing never ends the hunt.

`Assets/Scripts/PlayGround/RunAwayPumpkin.cs` already knows seen and unseen, walking paths, getting tired, turning his back and hiding among snowballs. Much of this can use it.

**Keep it fair:** never a vanish in plain sight, no win by a hit the player didn't see, gentle on the first run, sharper with each victory, and help after a while without a find.

## 3. No shelves in the middle

Pictures: [the wardrobe and the block](playtest-2026-12-29/2-hiding-and-shelf.jpg)

In Moving Day two tall wardrobes stand 2 to 2.3 m from the nearest wall. They also stay in the way of the bug fight after it (3:56).

| Layout | Tall pieces away from the walls |
|---|---|
| Moving Day (Storage) | 2 wardrobes |
| Book Lanes (Storage) | 4 book shelves |
| Midnight Reading (Bedroom) | 2 to 4 shelves |
| Pillow Fort (Bedroom) | 1 shelf |
| The Reading Nook (Living Room) | 3 shelves |
| Dinner Party (Living Room) | 2 shelves |

Twin Forts and Crooked Castle have none.

- **Suggested rule:** tall pieces stand with their back to a wall or in a corner. Only low things stand free: beds, sofas, tables, crates, barrels, toy blocks.
- He then needs new cover away from the walls: behind a sofa, under a table, in a crate stack, between two barrels.
- Book Lanes is built from its shelves. It needs another idea or can be switched off.
- The owner's own corner hiding spots stay where they are.

## 4 to 6. Whack-a-Snowman

Pictures: [stool, hits and coal](playtest-2026-12-29/3-whack.jpg)

**No contact.**

- The mallet passes straight through. The head only notices that it was touched (`WhackHead.TryWhack`).
- The head disappears in the same moment (`WhackRound.Shatter`), so its squash is never seen.
- The pieces are small and slow, 0.7 to 1.4 m/s. The table doesn't move. I found no buzz in the hand for a whack.

**Ideas:** the mallet you see stops on the head for a blink. The head squashes flat, then bursts. Bigger and faster pieces, some towards the player's sides. The neighbours duck, the table jolts, snow jumps off its edge. A short buzz is allowed, because this hit does damage. A hard swing breaks more than a soft one. Existing smokes and sounds only.

**The bomb.** It should read as a bomb from its shape alone: a round dark iron ball with a gold band, a rope fuse and a spark, higher out of the hole than the coal. The old `Bomb` prefabs in the project no longer load, so it needs a new model. `bomb_beep.wav` and `bomb_beep2.wav` are there for it. At Halloween this head is a skull.

**The stool.** It is 86 × 68 cm and 25 cm high. In the middle, the table's front edge is only 20 to 29 cm from the player's standing point, and the stool reaches 34 cm. Suggested: about 60 × 45 cm, moved back so there is a gap of at least 5 cm. Numbers: `stoolSize` in `Assets/Prefabs/Bonus/Whack/Whack_Round.prefab`.

**Also seen:** the table still shows the words MISS and OOPS. The owner's rule is no pop-up effect words. They could go in the same pass.

## 7. The Fairy saves the Knight

Pictures: [the boss fight](playtest-2026-12-29/5-boss.jpg)

- The fight lasted 69 seconds, from 20:44 to 21:53. The player had 608 health at the start and died at 21:29. The coin landed on the clover and they got up. They died again at 21:53, with no coin left, and lost 605 Wraps.
- **Lore:** it fits. After the first victory she is free for good, and she isn't in the last fight at all. Now she comes by her own choice. Before the first victory she is the prisoner in that fight, so she can't.

**Suggested rules, for GPT to settle:**

- Only in the last boss fight, only on a save that has beaten him, once a fight.
- She comes **when it would be game over**: no coin left, or only skulls. The coin keeps its own moment.
- "A high chance": 75% as a start.
- She pops out of green light, touches the Knight's chest, and they stand up with about half their health. A soft green push moves the giant back. Then she is gone.
- No board and no hint anywhere. The first time should be a surprise.
- Quitting during it must not cheat, as with the coin today.

**Where:** `TryRevive` in `Assets/PlayMaker Custom Actions/Player/ReviveActions.cs`. It already decides between getting up and game over. Her green light, pop-out and flash exist from the ending.

## 8. The rooftop candle

Pictures: [the three flames](playtest-2026-12-29/4-rooftop-candles.jpg)

| What | Where | State |
|---|---|---|
| **Brown candle** (`Candle_Fat`) | Start rooftop, 4 of them | Uses the rock floor texture. Clearly the odd one |
| **Pole lantern** (`Rooftop_Pole_Light`) | Rooftop of the tree fight | Still a carved pumpkin at Christmas, on an old metal texture |
| Fire bowl | Tree fight, by two gates | In our style, and part of the game: a snowball thrown through it becomes water |

- **Suggested:** a new candle with cream wax, soft drips and a small dark iron dish with a gold rim. A new lantern for the pole with a clover at Christmas and the pumpkin at Halloween. Same size, same flame, same light, same places.
- The owner said "the candle in rooftop stage". The brown one is the most likely. The lantern is worth doing in the same pass.

## Rules that still hold

- No pop-up effect words. No new sounds made by us. Buzz only when dealing damage.
- Gentle for a first-time player. Strong upgrades stay strong. The last boss stays hard.
- The Halloween look must keep working. No snow on tables.
- No hint of Dreamland or the Back Road.

## What GPT should decide

1. Which boards stay, and the exact short words on those that stay.
2. Which of the seven hiding ideas come first, with numbers for a first run and for Defence I to III.
3. New places for the shelves in the six layouts, and what becomes of Book Lanes.
4. The Fairy: chance, health given, and what the giant does meanwhile.
5. Pictures for the bomb, the candle and the pole lantern.
6. Is Snowball War, with nothing to search, still a room of the hunt, or a fight that the owner already enjoys?

**Suggested order:** boards, stool, shelves (small, felt at once), then the hiding head, then Whack's contact and bomb, then the Fairy, then the candle.
