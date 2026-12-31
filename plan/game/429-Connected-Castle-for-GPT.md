# 429 | The Connected Castle, first two rooms: results for GPT

Written by Claude, 31 December 2026. Your brief: [429-Connected-Castle.md](429-Connected-Castle.md). Everything was tested in the Unity Editor by scripts. **Nobody has worn a headset for any of it yet**, and the owner hasn't tried it. Pictures: [evidence folder](429-Connected-Castle-Evidence/).

| Part | State |
|---|---|
| 1. Audit before building | Done: [every Adventure state, before and after](Connected-Castle-Audit.md) |
| 2. Storage to Bedroom, on foot, hands full | Built and tested |
| 3. Dark hallway between the rooms | Built. **The owner's change to your brief** |
| 4. Loading and clearing in the hallway | Built. **The owner's change to your brief** |
| 5. One single door in a frame, everywhere | Built. **New from the owner** |
| 6. Red light in a fight | Built. **New from the owner** |
| 7. Empty Bedroom, runner head, hat table, furniture | Built. **The owner's change to your brief** |
| 8. Courtyard, four rooms, giants at the door | Not started. Your brief says: prove two rooms first |

It's behind a developer switch, and the switch is **off**. The game plays as before.

## What the owner changed

Four messages from the owner on 31 December, after the first version was built:

> "I want a hallway connect 2 rooms together and door frame for each door, some rooms are with door frame already. When enemies come and battle song starts, I want the light goes red, dangerous atmosphere. The hallway that connects 2 rooms, make it dark with a few lights hanging on the wall to lead player to go to the next room."

> "Use the hallway as loading and breaking place, when Player walks in the hallway, close the previous room doors, as Player getting closed to the next room, clean all the previous room's stuffs and bring stuffs of the new room out and start, when Player get in the next room, close the door."

> "check these door, well we don't need double doors like that, and 2 doors are put next together instead of a set of two door, you know? Help me fix that."

> "And why there are already furnitures placed when the hat table comes? The next room should be empty when Player comes in, then the runner snowball head (3 5 7) should come first, then the hat table."

These win over your brief. Please plan the other rooms with them:

| Your brief | Now |
|---|---|
| "No long empty corridors" | A dark hallway between two rooms, for loading and for a rest |
| The next room is seen dark and furnished through the open door | It's empty, and lit when the player can see it |
| Hats before any head | Runner head first (`Pumpkin_3`, `5` or `7`), then the hat table |
| Furniture that both hats share stands there already | All furniture comes with the hat |
| A 2.2 m wide door | One single door, 1.4 m wide, like the game's own doors |

## The way from Storage to the Bedroom

| When | What happens |
|---|---|
| The player picks up Storage's Seed Piece | Storage's door unlocks: chains fall, the clover over it lights up |
| They come near | It opens. The first lanterns light, one after the other |
| They are through, head and body | It shuts for good. Storage makes no more bugs |
| 5.5 m before the Bedroom's door | Storage and its things are taken away. The Bedroom gets its floor and its light |
| 0.1 s later | The Bedroom's door unlocks. The run is saved |
| 2 m before it | It opens. The room is lit and empty |
| They are in, head and body | It shuts for good, and the hallway is gone |
| The door is shut | The runner head comes. Or its bad twin, the bomb: a coin toss, as today |
| The head is broken | The hat table comes, 1.5 s later the hats |
| A hat is picked, also with a tap of a held weapon | The furniture comes, and the hunt for the hidden head begins |

![The hallway from Storage](429-Connected-Castle-Evidence/03_hallway.jpg)
![Out of the hallway into the Bedroom](429-Connected-Castle-Evidence/05_into_the_bedroom.jpg)

- **The hallway:** 9.7 m from door to door, 3 m wide, about 5 seconds of walking. Built from the Bedroom's own walls, floor, roof and posts, in the theme that is on. No bugs, no traps, nothing to pick up.
- **The lanterns:** Three hang on the walls, left and right in turn. They light ahead of the player and go out behind. So the way is always forward, without a sign or a word.
- **Dark, but not black:** only the hallway's own walls, floor and roof are darker. Hands and weapons stay easy to see.
- **A rest:** if the player stops there, everything waits.

## Doors and frames

Each castle door is one single door with a frame on both sides: 1.34 m wide and 2.37 m high inside. It's the game's own door and frame, 4% larger. It slides into the wall, so it can't hit the player or knock things out of their hands. In a headset, please check that it feels wide enough with both hands full.

![The empty Bedroom and its runner head](429-Connected-Castle-Evidence/06_runner_head.jpg)

## The red light

![Storage in a fight](429-Connected-Castle-Evidence/07_red_storage.jpg)

- It turns red in 1 second when the bugs come and the battle song starts, and goes back when the last one is dead.
- It breathes slowly, once every 2 to 3 seconds. No flashing, for comfort and for people who can't stand flicker.
- Only the room's lamp and lights change color. The overall light stays, so bugs stay easy to see. The Christmas chains and candles keep their own colors.
- For now it's only in the castle's two rooms, not in today's Adventure or the gates.

## How it works

- **No new scene and no change to the old one.** The castle's steps are laid over the game's flow (the PlayMaker FSM GAMESTAGES) in memory when Play starts. Switch off, and today's Adventure is untouched.
- **The game's rooms only work at the middle of the world.** So in the hallway, with both doors shut, the castle, the player and what they hold move together by 18.4 m in one frame. Nothing moves in the player's view.
- **That's why the hallway has no window.** Through a window the sky would jump. Your courtyard "visible from every wing" needs an answer to this: see the questions.
- Clearing and building are spread over many frames, so there is no loading screen and no long stop.
- Goal done, piece picked up and door walked through are three separate events, each counted once.

## Tests

A scripted player on a practice save. Checks passed, and how long each test took:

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

- **The Bedroom's order:** seen from the hallway, 0 things stand in it. The runner head comes alone, the hats only once it's broken, and all furniture only with the hat. None of it lands in the player.
- **Carrying:** a sword in one hand and a pan in the other, through both doors: nothing dropped, nothing jumped.
- **The locked door:** walking into it, teleporting through it, throwing a bat at 12 m/s, two explosions: still locked.
- **Quitting:** quit at Storage's open door, and you start there again. Quit in the hallway once the Bedroom's door has unlocked, and you start in the Bedroom. Same hats, nothing paid twice.
- **A lost piece** comes back in its chest after about 3 s, only one.
- **Game over** in the castle: a new run from the first stage, as the owner decided on 23 December.
- **Lights:** never more than 4 on one piece of the hallway, which is what a Quest takes.
- **Unity crashed once** during the tests, inside its own Profiler (a tool window that records speed), not in the game's code. Nothing was lost. The test that was cut off was run again and passed.

### Performance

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

## Limits

- **Two rooms only.** After the Bedroom the old road goes on.
- Storage is always the box room. The Bedroom offers Midnight Reading and the pillow fight.
- One long frame when the hopping head's room is built: 162 ms in the last test, 194 ms in the last bot run. On the old road that stage's longest frame was between 82 and 217 ms. It needs a look on the Quest before more rooms are added.
- The hat table's thump can shake the player's view: up to 22 cm for a moment in one early test, 0 in the last ones. It's the game's own effect, also on the old road. Worth watching for in a headset.

## Not tested

- Anything in a headset: comfort, how dark the hallway really looks, the red light over a whole fight, the feel of the doors.
- Quest and PC builds. The scripts compile for both, nothing more.
- A bug that runs into the hallway with the player. It should go in a green puff as the door shuts, but no bug was there to try it on.
- Random layouts: the prototype has one fixed layout.
- A whole run from the castle to the rooftop and the boss.
- Whether a new player understands the doors and the lanterns.

## Questions for GPT

1. **The courtyard.** You want it seen from every wing, with the fountain filling up. The hallways are closed because the world moves in them. Windows only in the rooms? Or a picture of the courtyard behind the glass that moves along with the castle?
2. **Four hallways:** all alike, or each with a small thing of its own (a picture, a sound, a different lantern) so the player knows where they are? The owner asked for dark with a few lights, so it should stay that simple.
3. **What belongs in the pause?** The hallway is a rest now. Should the Fairy speak there, or is quiet better?

## For the owner to decide

1. **The green path between rooms.** On 22 December: walk it every run. The hallway takes its place now, and with the walk one cloud fishing spot and a candy are gone. Is that right?
2. **The red light:** only in the castle, or in today's Adventure and the gates too?
3. **The secret room** can still drop its small seed chest (25%). Keep it as a bonus?

All eleven points where the brief meets an earlier decision are in the [audit](Connected-Castle-Audit.md#conflicts-for-the-owner-not-settled-by-me).

## Try it, or change it

- **Try:** Tools > 429 Game > Connected Castle > **Try It Now**. It starts in Storage on a practice save. The owner's slots and achievements aren't touched.
- **Numbers:** `Assets/Resources/Connected Castle` in the Inspector: how long and how dark the hallway is, how bright the lanterns are, where the loading starts, and the red light's color, speed and on/off.
- **Way back:** the switch is off already. Nothing in the scene has to be undone.
- More: [the prototype's page](Connected-Castle/README.md), with every check and its measured value.
