# The Connected Castle: the two-room prototype

31 December 2026 · [the brief](../429-Connected-Castle.md) · [the audit](../Connected-Castle-Audit.md) · [summary for GPT](../429-Connected-Castle-for-GPT.md)

You leave Storage by a real door with whatever you hold, walk down a dark hallway from lantern to lantern, and come into an empty Bedroom. A runner head comes first. Break it, and the hat table comes. Pick a hat, and the furniture comes. You hunt the hopping head and take the room's Seed Piece. Then the next door opens. While bugs attack, the room's light is red.

**Status:** plays in the Editor. **Not tried in a headset, and not on a Quest.** The test player is a script. It can't tell you whether it's fun, comfortable or easy to understand.

![The hallway from Storage](pictures/03_hallway.jpg)

## Try it

1. In Unity, choose **Tools > 429 Game > Connected Castle > Try It Now**. Play starts by itself on a practice save, in Storage. Your three slots and your achievements aren't touched.
2. Pick a hat. When the bugs come and the battle song starts, **the light turns red**. Clear the room, open the chest and **take the Seed Piece**. The light is normal again, the chains fall and the clover over the door lights up.
3. Grab a weapon in each hand and walk through the door into the **dark hallway**. The door shuts behind you. Follow the lanterns: they light ahead of you and go out behind you.
4. Near the end the Bedroom's door unlocks and opens. Walk in, and it shuts behind you. The room is empty.
5. A **runner head** comes (or its bad twin, the bomb: a coin toss, as today). Break it, and the hat table comes.
6. **Tap a hat** with a weapon. The furniture comes. Find the hopping head and hit it. Clear the room and take the piece.
7. Now two doors are open to you. The chained one **on the left** as you came in is the secret: break it. The one **on the right**, with the clover over it, leads on to the Living Room by the old green path.
8. Press Play again to stop. The practice save is thrown away.

![The empty Bedroom and its runner head](pictures/06_runner_head.jpg)
![Storage in a fight](pictures/07_red_storage.jpg)

More: [pictures](pictures/), Christmas and Halloween.

## The hallway: loading place and rest

| When | What happens |
|---|---|
| You pick up Storage's piece | Storage's door unlocks. You come near: it opens |
| The door opens | The first two lanterns light, one after the other |
| You are through, head and body | The door shuts and stays shut. Storage makes nothing more. A bug that slipped in with you goes in a green puff |
| 5.5 m before the Bedroom's door | Storage and its things are taken away, a few each frame. The Bedroom gets its floor and its light, one after the other |
| 0.1 s later | The Bedroom's door unlocks: chains gone, clover lit, light through the gap. The run is saved here |
| 2 m before it | It opens. The room behind it is lit and empty |
| You are in, head and body | The door shuts and stays shut. The hallway goes, with anything left lying in it |
| The door is shut | The runner head comes (`Pumpkin_5`). Broken: the hat table, 1.5 s later the hats. Hat picked: the furniture |

- It is 9.7 m from door to door and 3 m wide, about 5 seconds of walking. It is made of the Bedroom's own walls, floor, roof and posts, in the theme that is on.
- No bugs, no traps and nothing to pick up. A thrown weapon can't fly out of it.
- If you stop in the hallway, everything waits. If you quit there after the Bedroom's door has unlocked, you go on in the Bedroom. Before that, at Storage's open door.

## Numbers you can change

Click `Assets/Resources/Connected Castle` and look in the Inspector. Change them while the game isn't playing.

| Setting | Now | What it does |
|---|---|---|
| Hall Pieces | 3 | Length: each one is 3 m more |
| Hall Dark | 0.3 | Lower is darker. 1 is as bright as a room |
| Lantern Power / Reach | 7 / 3.4 m | How bright, and how far each lantern shines |
| Lantern Ahead / Behind | 4.2 / 2.2 m | When the next one lights, and when the last one goes out |
| Loads At | 5.5 m | How near the next door the loading starts |
| Battle Light | on | The red light, on or off |
| Battle Colour | red | |
| Battle Fade | 1 s | How long it takes to turn red, and back |
| Battle Pulse / Depth | 0.4 / 0.35 | How often the red breathes in a second, and how much darker it gets. 0 is steady |

## The switch and the way back

| Menu (Tools > 429 Game > Connected Castle) | What it does |
|---|---|
| **Try It Now** | One practice run in the castle, whatever the switch says |
| **Off** (now) | Every new run takes today's Adventure |
| **On** | New runs take the castle, also in your own slots. Only in the Editor and in development builds |

- A run keeps the road it began on. Switch it off in the middle, and that run still finishes in the castle. The next one takes the old road.
- If the castle can't be built, the run takes the old road before it leaves the rooftop.
- Nothing is changed in `2 Game Scene` or in GAMESTAGES on disk. The castle's states are laid in memory when Play starts. So there is **nothing to save** and nothing to undo. Delete `Assets/Scripts/Castle`, `Assets/Resources/Connected Castle.asset` and `Assets/Models/Castle_Doors/Castle_Frame_Wide.asset`, take back the small hooks below, and it's gone.

## Results

Unity Editor, no headset, a scripted player on a throwaway save. Checks passed, and how long the test took. Every test can be run again from **Connected Castle > Tests**: each presses Play, writes its table to `Exports/Tests/Castle/` and stops.

| Test | Christmas | Halloween |
|---|---|---|
| Doors, carrying, hallway, the Bedroom's order | 57 of 57, 64 s | 53 of 53, 59 s |
| Hats, both hands full | 17 of 17, 27 s | 15 of 15, 23 s |
| Hats, table smashed first | 19 of 19, 24 s | 17 of 17, 26 s |
| Red light, secret, way out | 26 of 26, 57 s | 24 of 24, 58 s |
| What can go wrong | 26 of 26, 70 s | 22 of 22, 68 s |
| Game over, and again | 14 of 14, 30 s | 10 of 10, 29 s |
| Quit and go on, 1st Play | 7 of 7, 20 s | 5 of 5, 19 s |
| 2nd Play | 6 of 6, 12 s | 6 of 6, 12 s |
| 3rd Play | 11 of 11, 11 s | 9 of 9, 10 s |
| A castle save with the switch off | 10 of 10, 31 s | 10 of 10, 31 s |
| Lights in the hallway | 8 of 8, 15 s | 6 of 6, 15 s |
| **All** | **201 of 201** | **177 of 177** |

The Halloween column is from before the last fix (a wall check that has nothing to do with the theme). Christmas was run again after it, all of it.

**The bot's walk.** A second scripted player played from the first stage to the Living Room, once in the castle and once on today's road. Both got there, with no errors in the castle and one console message on today's road. An earlier walk had found a real mistake: after the hallway the game looked for the Bedroom's walls in the wrong place, so it took the runner head for lost, and walking up to it did nothing. That's fixed, and six tests now check it.

What the tests cover:

| | Check | Measured | Test |
|---|---|---|---|
| T1 | Everything fits together | 0 problems; Storage ready 6 s after leaving the rooftop. No gap in the hallway's walls, roof or floor. Never more than 4 lights on one piece of it (a Quest takes 4) | door, look |
| T2 | A door, open and shut | One single door. Open, it is 1.34 m wide and 2.37 m high inside its frame, and clear. It slides into the wall, so it can't hit you. Opens about 1 s after you walk up. Standing on the threshold for 1.5 s: it stays open. Hands and weapons through, head not: it stays open. Turning back while it closes: it opens again | door |
| T3 | Door frames | Both sides of all three castle doors, 1.34 m wide inside | door |
| T4 | Carrying | A sword and a pan, one in each hand, through both doors and the move: both still held, no jump (0.1 cm). One bat in two hands: 0.0 cm. A weapon let go inside the shut door comes back out on your side | door |
| T5 | Locked and sealed | Walking into it, three teleport lines, a bat thrown three times at 12 m/s, two explosions: still locked. Behind you: you can't walk or teleport back | door, extra |
| T6 | The hallway as loading place | Storage's door shuts and nothing else happens yet. 5.5 m before the Bedroom, Storage goes and the Bedroom starts, once. Its door opens on an empty room. Its door shuts, and the hallway is gone. The same by teleport | door, extra |
| T7 | The old room | Its things are gone, 0 left, before the player is in the Bedroom. No bug of Storage is awake, and its bug maker is off. A late kill there does nothing | door, extra |
| T8 | The red light | Red 1.0 s after the bugs and the song (*Last Stand*) begin, in both rooms. It breathes every 2 to 3 seconds, no flashing. Fight won: the room's own colour is back | door, secret |
| T9 | The piece | Objective done: still locked. Piece picked up: unlocked once, paid once. The same signal twice more: nothing. Piece lost: its chest is back after 2.8 s, and there is only one | door, extra |
| T10 | The Bedroom's order | Seen from the hallway: 0 things in it. In, door shut: the runner head, alone. The hat table waits till it's broken. Then two hats, still no furniture. With the hat, all 6 big pieces and the rest come, and nothing stands in the player | door, hats, save |
| T11 | Hats once | Both hands full, a tap with the pan picks one. A second tap does nothing. The room you picked is the one that comes. Table smashed first: the same two hats float there and one can be picked. Time stopped for 1 s: the same two hats. | hats, smashed, extra |
| T12 | The runner head and the hopping head | The runner head: walking up to it takes 1 of its 3 health, a hit works too. The hopping head: never more than one. Put 2.4 m behind the wall, it's back in 0.3 s. One hit of 9999: the room goes on, once | door, extra |
| T13 | The secret, and the way out | A hit of 400 before the piece: still shut. After it: opens. One prize, noted in the run. It counts for nothing on the way. Then out by the next door, and the old Adventure goes on | secret |
| T14 | Stop and go on | Quit at Storage's open door: you start there again. Quit in the hallway with the Bedroom's door unlocked: you start in the Bedroom. Same run, same hats, nothing paid twice | save |
| T15 | Game over | The castle is gone, a new run begins at the first stage, and its castle works again | death |
| T16 | Today's Adventure | Switch off: the run goes the old way | bot, saveoff |

**Time between the rooms:** you walk about 5 s, then the runner head comes. Once it's broken the hats are there after 1.5 s. On the old road it's 22.8 s from Storage's piece to the Bedroom, and 7.5 s for the hats.

## Frame times

Unity Editor on the owner's PC, no headset, one bot run each. These numbers compare the two roads. They don't tell you how it runs on a Quest.

| Part | Old road: time | mean ms | longest ms | Castle: time | mean ms | longest ms |
|---|---|---|---|---|---|---|
| Storage's fight | 76 s | 28.3 | 357 | 64 s | 22.2 | 127 |
| From Storage's piece to the Bedroom's runner head | 25 s | 15.6 | 105 | 12 s | 17.0 | 98 |
| The runner head and the hats | 28 s | 14.7 | 65 | 17 s | 16.5 | 63 |
| The Bedroom comes, its hunt | 10 s | 28.1 | 82 | 10 s | 24.1 | 194 |
| The Bedroom's fight | 148 s | 19.4 | 239 | 78 s | 30.4 | 212 |
| The whole way to the Living Room | 439 s | 17.2 | 357 | 347 s | 20.2 | 212 |

- From Storage's piece to the Bedroom's runner head the castle takes about half the time.
- **The Bedroom's fight was slower in the castle:** 30 ms a frame against 19 ms. The cause isn't known yet. The fights weren't alike (a different length and number of bugs), and it's one run each. It needs a look before more rooms are added.

## How it works, in short

- Both rooms are today's own kits. The Bedroom stands at the hallway's other end from the start, dark and asleep behind its locked door: no bugs, no light, no moving things.
- The game's rooms only work at the world's middle. So in the hallway, with both doors shut and no window, the castle, the player and what they hold move together by 18.4 m in one frame. Nothing moves in the player's view.
- The hallway is darker because its walls, floor and roof use darker copies of the room's materials. The game's overall light isn't touched, so hands and weapons stay easy to see.
- The red light changes only the colour of three things: the room's lamp, its light and the fight's own light. The overall light stays, so bugs stay readable. The Christmas chains and candles keep their colours.
- The doors are the kit's own single door and frame, made a little larger (4%) to fit. The owner's model isn't changed. The larger frame is a file of its own.
- Objective, pick-up and walking through are three separate events, each counted once.
- The Bedroom starts as in today's Adventure: `Pumpkin_5`, hat table, furniture. Only the big furniture stands in places of its own, so it doesn't block the castle's doors.
- The candy board that today comes before `Pumpkin_5` waits at Storage's open door.

## Known limits

- **Two rooms only.** No courtyard, no Living Room or Playroom in the castle, no fountain. After the Bedroom the old road goes on.
- **The red light is only in the castle's rooms** so far, not in today's Adventure.
- **The hallway has no windows.** The brief wants the courtyard to be seen from every wing. A window in the hallway would show the sky jump when the castle moves, so that needs a solution first.
- **Fixed rooms:** Storage is always the box room. The Bedroom offers Midnight Reading and the pillow fight.
- **Not built, for later phases of the brief:** the giants who answer a beaten door, the furniture audit, more secrets, more layouts.
- The hat table's thump can shake the whole play area, hands and all: up to 22 cm for a moment in one early test, 0 in the last ones. It's the game's own effect and happens on the old road too.
- One long frame when the hopping head's room is built: 149 to 169 ms in the tests, 194 ms in the last bot run and up to 372 ms in an earlier one. On the old road that stage's longest frame was between 82 and 217 ms. The very first version once stood still for 6.8 s there. It hasn't happened again, and the cause isn't known. It needs a look on the Quest before more rooms are added.
- A game over within the first second of the hats prints a harmless "no hat table came" line in the console.

## Not tested

- Anything in a headset: comfort, seated reach, leaning, the feel of the doors, how dark the hallway really looks, whether the red light is pleasant for a whole fight.
- Quest and PC builds. The scripts compile for both, nothing more.
- 100 random layouts per theme: the prototype has one fixed layout.
- A bug that runs into the hallway with you. It should go in a green puff as the door shuts, but in every test run no bug was left to try it on.
- A beam at the door, slot switching in the middle of the castle, the Fairy's rescue, a whole run to the rooftop and the boss from the castle.
- Whether a new player understands the doors and the lanterns.

## Questions for you

The conflicts with earlier decisions are in the [audit](../Connected-Castle-Audit.md#conflicts-for-the-owner-not-settled-by-me). These matter before four rooms are built:

1. **The green path between rooms** was "keep the walk every run" on 22 December. The hallway now takes its place, and with the walk one cloud fishing spot and a candy are gone. Is that what you want?
2. **The red light:** only in the castle, or in today's Adventure and the gates too?
3. **The secret** may still drop its small seed chest (25%). Keep it as a bonus?

## Files

New: `Assets/Scripts/Castle/` (settings, shell, hallway, door, run, battle light, hats, walkway, flow, actions, and in `Editor/` the menus, tests, Try It and frame recorder), `Assets/Resources/Connected Castle.asset`, `Assets/Models/Castle_Doors/Castle_Frame_Wide.asset`, this folder, [the audit](../Connected-Castle-Audit.md), [the brief](../429-Connected-Castle.md) and `Exports/Tests/Castle/`.

Small hooks in six existing scripts. They do nothing on the old road:

| Script | Hook |
|---|---|
| `Rooms/RoomKit.cs` | Stand a wall set at once, swap or move one wall. Know that a room waits, and that it was moved |
| `Rooms/StaggeredSpawn.cs` | Two empty hooks the castle fills: spots to leave out, floor to keep free |
| `Adventure/RoomSets.cs`, `Adventure/HideAndSeek.cs` | Put nothing, and hide no head, before the doors |
| `Story/StorySeed.cs` | Tell when a piece is shown and when it's taken |
| `Testing/Editor/PlayThroughBot.cs` | A save profile of its own; walks through castle doors and down the hallway |

Notes updated: `plan/README.md`, `plan/game/INDEX.md`, `plan/game/429-Game-Direction.md`, `docs/429-Story.md` (as a direction and open questions, not as canon). Nothing is committed.

For the Halloween tests the project's own theme switch was used, there and back. Afterwards every file it had changed was put back to the copy made before, byte for byte.
