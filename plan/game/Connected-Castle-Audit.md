# Connected Castle: audit of today's Adventure

31 December 2026. Written before the castle was built. The brief is [429-Connected-Castle.md](429-Connected-Castle.md).

Read from the open scene in the Editor (`Assets/Scenes/2 Game Scene.unity`, the only scene the build ships), from the source, and from one bot run of the current route on the throwaway save `_claude_test`. Nothing in the scene was changed.

## Short answer

- The names in the brief are right: `2 Game Scene`, the FSM `GAMESTAGES` (123 states), `GreenPath`, `RoomKit`, `PumpkinRoomFill`, `SecretRoom`, `StagePumpkinRescue`, `StoryBossEscape`, `RunAwayPumpkin` all exist.
- The castle can be laid over GAMESTAGES **in memory**, the way `AdventureFlow` already lays the shorter road. The scene and its FSM are not changed. Switch off = the old Adventure, untouched.
- The largest hidden assumption is that **every room stands at the world's middle (0, 0, 0)**. The prototype keeps that true: once the door has sealed, the whole castle and the player move together in one frame, so the room they are in is the middle.
- The current route takes 402 s from the opening to the Living Room for the bot. Its worst frame is 234.5 ms, its 99 % frame 56.6 ms (Editor). Full table: [Baseline-Frame-Times.md](Connected-Castle/Baseline-Frame-Times.md).

## Conflicts for the owner (not settled by me)

| # | The brief | What was decided or built before | What the prototype does |
|---|---|---|---|
| 1 | The Green Path only goes rooftop → castle → rooftop | 22 Dec: "keep the 36 m walk every run", between all rooms | One Green Path into Storage. The walks between Storage and Bedroom are gone in a castle run |
| 2 | No walk between rooms | Cloud fishing and the candy on each crossing live on those walks | Not replaced. One crossing's fishing and candy are missing in a castle run |
| 3 | The house stands the whole time | "The walls go, the bugs come" is each room's big moment | The walls stay up. The fight voice, the light going out and the bugs are kept |
| 4 | Exactly one forward exit | Game Direction says to keep shortcuts and the secret early win. Two room doors toss a coin for a shortcut or an early boss | Both coin doors are out of the castle rooms. The grown boss's early win is not touched |
| 5 | Four required pieces | The tree counts five kept pieces (100 %), and The_Seed can make a sixth | Tree numbers untouched. The door asks only for that room's own piece |
| 6 | A room's piece must really be picked up | An untouched piece counts as taken after 300 s | In a castle run it waits as long as it takes |
| 7 | The secret pays once and gives no piece | The secret room may drop a chest with a small piece (25 %). It sets no room flag, but it does heal and give a seed item | Kept as it is, and it can't open the door |
| 8 | Hats first, then the hopping head. One head at a time | `Pumpkin_5` comes before the Bedroom's hats, and the room's own head after them: two heads | **Settled by the owner later on 31 December:** an empty room, `Pumpkin_5` first, then the hat table, as in today's Adventure. Then the room's own head, so still never two at a time |
| 9 | A dead clover fountain, a courtyard, one castle | The story note calls the place a house with four lairs | Built as a trial only. Written in the story note as an open question |
| 10 | "No long empty corridors", and the dark next room seen straight through the open door | — | **Settled by the owner later on 31 December:** a dark hallway with wall lanterns between the two rooms, and all loading and clearing happens in it |
| 11 | A 2.2 m wide door | The kit's own doors are single doors, 1.4 m wide. Two side by side looked wrong | **Settled by the owner later on 31 December:** one single door in each frame, 1.4 m wide |

Death: game over goes back to the first stage as a new run (decided 23 Dec). The brief agrees. An older note that said "last checkpoint" was out of date.

## Hidden assumptions found

| Assumption | Where | What the castle has to do |
|---|---|---|
| The room is at (0, 0, 0) | All 13 room holders, 5 enemy managers, `RoomSets` layouts, `HideAndSeek` spots, `HatOffer`, `GreenPath`, `StoryBossEscape`, `LiveNavMesh` (40 × 8 × 40 m round the middle) | Move the castle and the player so the live room is the middle |
| A room keeps a map of its walls, by place in the world | `RoomKit` (`BehindWall`, `InRoom`, `RoomMiddle`): the rescue of lost heads, runners and candy go by it | The map is looked up again after the castle's move, and a room that waits doesn't count. Found by the bot: after the walk every head in the Bedroom counted as lost behind a wall, and walking up to it did nothing |
| One base at a time | `Bedroom_Base` global, set by the kit's `Info` FSM. The secret, the light and the wall animation all go by it | The second kit is made without its `Info`; the global is handed over at the seal |
| Storage and Bedroom are one prefab | `Bedroom_Kit_Base`: wall sets `Mini` and `Big` round one floor | Two copies, one set each |
| Walls are only solid while they stand still | `RoomKit` animates them in and out | One new call that stands a set at once |
| The floor is one box | `Teleport Area` (9.4 × 9.1 m). The visible tiles have no colliders | The hallway gets a floor of its own. The Bedroom's is off until the player is near its door |
| Whatever is outside the walls is falling | Four big `Fall Edges` in the kit. They begin 0.4 m behind the walls: exactly where the next room stands. The player, a thrown weapon and every shelf left in the old room count as fallen there | An edge that lies over the neighbour doesn't take anything any more. Its hole in the bugs' floor stays, so no bug walks out. Found by test: the player was put back at the door, and later all of Storage broke at once (600 new things, a frame of 1.3 s) |
| Everything made in play sits under one object | `CurrentlySpawnedStuffs`, and loose roots | Only things made since the room began are cleaned; what the player holds is left out |
| Broken doors leave debris at fixed spots | `Door_Break_Pos` under the managers | Off in a castle run |
| A big jump of the player drags held things along | `CarryHeldThings` (runs early in the frame) | The castle moves earlier in the same frame, so held things come along at once |
| Zero bugs left ends the fight | The managers drop the chest themselves | Kept. The chest is not the piece: the door waits for the pick-up |
| Other systems look for state names | `KnightArmorHunt`, `AdventureFlow`, `StorySeed`, `GreenSigns` | The old states are reused wherever possible |

## The seed today

- One piece per room, each sets one flag: Start `Bracer_Gear`, Storage `Shield_Gear`, Bedroom `Head_Gear`, Living Room `Chest_Gear`, Playroom `Boots_Gear`. `The_Seed` is the whole one.
- `RunSeedPieces` stores the flags at each checkpoint. The rooftop tree reads how many there are; five is 100 %.
- Extra pieces: gates and bonus stages add theirs through `SeedsIntoSoil`. The secret room's `Seed_Secret` heals and gives a seed item, but sets no flag.
- Each piece also heals, gives 6 candies' worth of health and one seed item, whichever way it is taken.

## Saves today

- Checkpoints are written by the `SetCheckpoint` states: CP Bedroom (in Storage), CP 2.5 - BR, CP LivingRoom, CP Scale LR, CP Rooftop, CP Boss.
- `AdventureRun` is saved with them: run id, road, room, room choices, settled rewards, candies. Hat offers, hat picks, candy picks and room rewards are saved at once.
- A held weapon in the hands is **not** saved. That is true today and stays true.
- The castle adds only choices and settled keys to `AdventureRun`. Old saves load as before, on the old road.

## Every Adventure state, before and after

`T1`–`T12` are the tests in [Connected-Castle/README.md](Connected-Castle/README.md).

| State | What it does on entry | Leaves on | Clean-up | Save write | In the castle | Test |
|---|---|---|---|---|---|---|
| Clean Stage 1 | TweenPosition, wait 3 s | FINISHED → 2 - The BR | the start rooftop sinks 4.3 m | none | unchanged; it now goes to `Castle Or Road`, which pins the run's road | T1, T12 |
| 2 - The BR | **checkpoint CP Bedroom**, DestroyObject, Bedroom_Base_Pos on, wait 0.5 s | FINISHED → BRM_COME | the start rooftop is destroyed | checkpoint CP Bedroom | unchanged (kit A stands here) | T1 |
| BRM_COME | walls: Bedroom_Mini_COME, wait 2.5 s | FINISHED → Green Path Arrive - Start | — | none | `Castle Run`: Storage stands at once, the Bedroom is built beside it; the wall animation is off in a castle run | T1 |
| Green Path Arrive - Start | StoryGreenPathWait | FINISHED → MiniBR_MagicTable | the walkway goes | none | unchanged (the one Green Path into the castle) | T1 |
| MiniBR_MagicTable | --Bedroom--MagicTable-- on, TriggerEvent, TriggerEvent, TriggerEvent | next → Smoke Wait 3; check → Smoke Wait; pumpkin → Smoke P Wait | — | none | unchanged. Its hats all open the same room (the one the run rolled), so they are not a real choice today | T1 |
| Smoke Wait | SendEvent, Smoke_Blast on, wait 0.15 s | FINISHED → Mini Stuffs | — | the variant, AdventureRun, on change | `RoomSets`, with the castle's furniture places and door-free floor | T1, T8 |
| Smoke Wait 3 | SendEvent, Smoke_Blast on, wait 0.15 s | FINISHED → Mini Stuffs Chaos | — | the variant, AdventureRun, on change | `RoomSets`, with the castle's furniture places and door-free floor | T1, T8 |
| Smoke P Wait | SendEvent, Smoke_Blast on, wait 0.15 s | FINISHED → Mini Pumpkins | — | the variant, AdventureRun, on change | `RoomSets`, with the castle's furniture places and door-free floor | T1, T8 |
| Mini Stuffs | --MiniBedroom-- on, BoolAllTrue | next → Boss Escape Mini | — | the variant, AdventureRun, on change | `RoomSets`, with the castle's furniture places and door-free floor | T1, T8 |
| Mini Stuffs Chaos | Chaos Darkness on, --MiniBedroom_Chaos-- on, BoolAllTrue | next → Boss Escape Mini | — | the variant, AdventureRun, on change | `RoomSets`, with the castle's furniture places and door-free floor | T1, T8 |
| Mini Pumpkins | --MiniBedroom_Pumpkins-- on, BoolAllTrue | next → Boss Escape Mini | — | the variant, AdventureRun, on change | `RoomSets`, with the castle's furniture places and door-free floor | T1, T8 |
| Boss Escape Mini | StoryBossEscapes | FINISHED → Mini Enemy | — | none | unchanged | T8 |
| Mini Enemy | -EnemyManager 0 on, FindChild, $Bedroom_Light off, walls: Bedroom_Mini_GO, SendEvent, waits for `Shield_Gear`, StoryFightVoice | next → Green Path - Storage | walls fold away | none | fight as before; the walls stay. Its end goes to `Castle Door - Storage` instead of the Green Path | T5, T8 |
| Green Path - Storage | StoryGreenPath | FINISHED → Clean Mini | CandyFinds.RoomDone, RoomSets.RoomWon | candy finds | **not entered in a castle run.** Both payments are made once by `Castle Door - Storage` | T5, T12 |
| Clean Mini | Chaos Darkness off, Smoke_Blast_Brown on, Shield_Sphere on, Smoke_Blast_Green on, wait 3 s | FINISHED → Green Path Out - Storage | Chaos Darkness off, smoke, shield, RoomSets.Cleared; bugs and items destroyed | none | **not entered.** The castle's own clean-up of the room behind, after the seal | T4, T12 |
| Green Path Out - Storage | StoryGreenPathWait | FINISHED → BR_Mini_GO | old base's animator | none | **not entered.** The player walks through the door | T2, T12 |
| BR_Mini_GO | wait 1 s | FINISHED → 2.5 - BR | old base's animator | none | **not entered.** The player walks through the door | T2, T12 |
| 2.5 - BR | **checkpoint CP 2.5 - BR**, walls: Bedroom_COME, wait 4.2 s | FINISHED → Green Path Arrive - Storage | — | checkpoint CP 2.5 - BR | **not entered.** `Castle - Bedroom` sets the same checkpoint once, after the seal | T3, T10 |
| Green Path Arrive - Storage | StoryGreenPathWait | FINISHED → Pumpkin_5 | the walkway goes | none | **not entered** | T12 |
| Pumpkin_5 | FindChild, $Bedroom_Light on, makes Pumpkin_5, waits for `Pumpkin_5` | next → BR_Magic_Table | — | none | same state. It waits until the player is in the empty Bedroom and its door has shut (`Castle - Bedroom, Inside`). The candy board before it is offered at Storage's open door | T7 |
| BR_Magic_Table | --Bedroom--MagicTable-- on, TriggerEvent, TriggerEvent, TriggerEvent | next → SmokeC Wait; check → Smoke Wait 2; pumpkin → SmokeP Wait 2 | table and hats destroy themselves | both offers and the pick, at once | same state, once `Pumpkin_5` is broken. The table is up in 1.2 s instead of 6, the hats at 1.5 s instead of 7.5. A held thing can tap a hat. With the table smashed the same two hats float where they were | T6 |
| SmokeC Wait | SendEvent, Smoke_Blast on, wait 0.15 s | FINISHED → BR_Chaos | — | the variant, AdventureRun, on change | `RoomSets`, with the castle's furniture places | T6, T8 |
| Smoke Wait 2 | SendEvent, Smoke_Blast on, wait 0.15 s | FINISHED → BR_Stuffs | — | the variant, AdventureRun, on change | `RoomSets`, with the castle's furniture places | T6, T8 |
| SmokeP Wait 2 | SendEvent, Smoke_Blast on, wait 0.15 s | FINISHED → BR_Pumpkins | — | the variant, AdventureRun, on change | `RoomSets`, with the castle's furniture places | T6, T8 |
| BR_Stuffs | --Bedroom-- on, BoolAllTrue | FINISHED → Boss Escape BR | — | the variant, AdventureRun, on change | `RoomSets`, with the castle's furniture places | T6, T8 |
| BR_Chaos | Chaos Darkness on, --Bedroom_Chaos-- on, BoolAllTrue | FINISHED → Boss Escape BR | — | the variant, AdventureRun, on change | `RoomSets`, with the castle's furniture places | T6, T8 |
| BR_Pumpkins | --Bedroom_Pumpkins-- on, BoolAllTrue | FINISHED → Boss Escape BR | — | the variant, AdventureRun, on change | `RoomSets`, with the castle's furniture places | T6, T8 |
| Boss Escape BR | StoryBossEscapes | FINISHED → Enemy1 - Wait | — | none | unchanged | T8 |
| Enemy1 - Wait | -EnemyManager 1 on, FindChild, $Bedroom_Light off, walls: Bedroom_GO, SendEvent, waits for `Head_Gear`, WatchBonusRound, StoryFightVoice | next → Green Path - Bedroom | walls fold away | none | fight as before; the walls stay. Its end goes to `Castle Door - Bedroom` | T5, T8 |
| Green Path - Bedroom | StoryGreenPath | FINISHED → Clean Enemy 1 | RoomDone, RoomWon | candy finds | unchanged in the prototype: it starts when the player walks out by the Bedroom's forward door | T9 |
| Clean Enemy 1 | Chaos Darkness off, Smoke_Blast_Brown on, Shield_Sphere on, Smoke_Blast_Green on, wait 3 s | FINISHED → Green Path Out - Bedroom | bugs, items and the old base are destroyed | none | old road (the prototype ends at the Bedroom) | T12 |
| Green Path Out - Bedroom | StoryGreenPathWait | FINISHED → BR_GO | — | none | old road (the prototype ends at the Bedroom) | T12 |
| BR_GO | wait 2 s | FINISHED → Green Path Arrive - Bedroom | — | none | old road (the prototype ends at the Bedroom) | T12 |
| Green Path Arrive - Bedroom | StoryGreenPathWait | FINISHED → Bonus Round BR | — | none | old road (the prototype ends at the Bedroom) | T12 |
| Bonus Round BR | **checkpoint CP LivingRoom**, PlayBonusRound | FINISHED → Demo? | — | none | old road; the bonus owed for the Bedroom is still paid there | T12 |
| 3 - LivingRoom | **checkpoint CP LivingRoom**, DestroyObject, DestroyObject, Livingroom_Base_Pos on, waits for `Pumpkin_3` | FINISHED → Magic_Table | — | checkpoint | old road (the prototype ends at the Bedroom) | T12 |
| Magic_Table | --Livingroom--MagicTable-- on, TriggerEvent, TriggerEvent | next → Smoke C Wait; check → Smoke S Wait | — | none | old road (the prototype ends at the Bedroom) | T12 |
| Smoke C Wait | SendEvent, Smoke_Blast on, wait 0.25 s | FINISHED → LR - Chaos | — | none | old road (the prototype ends at the Bedroom) | T12 |
| Smoke S Wait | SendEvent, Smoke_Blast on, wait 0.25 s | FINISHED → LR - Stuffs | — | none | old road (the prototype ends at the Bedroom) | T12 |
| LR - Stuffs | --Livingroom-- on, BoolAllTrue | next → Boss Escape LR | — | none | old road (the prototype ends at the Bedroom) | T12 |
| LR - Chaos | Chaos Darkness on, --Livingroom_Chaos-- on, BoolAllTrue | next → Boss Escape LR | — | none | old road (the prototype ends at the Bedroom) | T12 |
| Boss Escape LR | StoryBossEscapes | FINISHED → Enemy2 - Wait | — | none | old road (the prototype ends at the Bedroom) | T12 |
| Enemy2 - Wait | -EnemyManager 2 on, FindChild, $Livingroom_Light off, walls: LivingRoom_GO, SendEvent, waits for `Chest_Gear`, WatchBonusRound, StoryFightVoice | FINISHED → Green Path - Living Room | — | none | old road (the prototype ends at the Bedroom) | T12 |
| Green Path - Living Room | StoryGreenPath | FINISHED → Clean Enemy 2 | — | none | old road (the prototype ends at the Bedroom) | T12 |
| Clean Enemy 2 | Chaos Darkness off, Smoke_Blast_Brown on, Shield_Sphere on, Smoke_Blast_Green on, wait 3 s | FINISHED → Green Path Out - Living Room | bugs, items and the old base are destroyed | none | old road (the prototype ends at the Bedroom) | T12 |
| Green Path Out - Living Room | StoryGreenPathWait | FINISHED → LR_GO | — | none | old road (the prototype ends at the Bedroom) | T12 |
| LR_GO | TweenScale | FINISHED → Scale LR | — | none | old road (the prototype ends at the Bedroom) | T12 |
| Scale LR | **checkpoint CP Scale LR**, walls: COME2, wait 4.2 s | FINISHED → Green Path Arrive - Living Room | — | checkpoint | old road (the prototype ends at the Bedroom) | T12 |
| Green Path Arrive - Living Room | StoryGreenPathWait | FINISHED → Bonus Round LR | — | none | old road (the prototype ends at the Bedroom) | T12 |
| Bonus Round LR | PlayBonusRound | FINISHED → Pumpkin_7; GameOver → Game Over; Win → wait; DOOR_SHORTCUT → Door Shortcut | — | none | old road (the prototype ends at the Bedroom) | T12 |
| Pumpkin_7 | FindChild, $Livingroom_Light off, makes Pumpkin_7, makes Point Light_LR_Sub, TriggerEvent, TriggerEvent | next → Smoke Chaos; check → Smoke Stuffs | — | none | old road (the prototype ends at the Bedroom) | T12 |
| Smoke Chaos | SendEvent, Smoke_Blast on, wait 0.15 s | FINISHED → Jenga Tower 2 | — | none | old road (the prototype ends at the Bedroom) | T12 |
| Smoke Stuffs | SendEvent, Smoke_Blast on, wait 0.15 s | FINISHED → Jenga Tower | — | none | old road (the prototype ends at the Bedroom) | T12 |
| Jenga Tower | --Livingroom_Jenga-- on, waits for `Pumpkin_6` | next → Boss Escape Jenga | — | none | old road (the prototype ends at the Bedroom) | T12 |
| Jenga Tower 2 | Chaos Darkness on, --Livingroom_Jenga Chaos-- on, waits for `Pumpkin_6` | next → Boss Escape Jenga | — | none | old road (the prototype ends at the Bedroom) | T12 |
| Boss Escape Jenga | StoryBossEscapes | FINISHED → Enemy 3 Stuffs | — | none | old road (the prototype ends at the Bedroom) | T12 |
| Enemy 3 Stuffs | -EnemyManager 3 on, FindChild, $Livingroom_Light off, walls: GO4, SendEvent, waits for `Boots_Gear`, WatchBonusRound, StoryFightVoice | FINISHED → Green Path - Playroom | — | none | old road (the prototype ends at the Bedroom) | T12 |
| Green Path - Playroom | StoryGreenPath | FINISHED → Clean Enemy 3 | — | none | old road (the prototype ends at the Bedroom) | T12 |
| Clean Enemy 3 | Chaos Darkness off, Smoke_Blast_Brown on, Shield_Sphere on, Smoke_Blast_Green on, wait 3 s | FINISHED → Green Path Out - Playroom | bugs, items and the old base are destroyed | none | old road (the prototype ends at the Bedroom) | T12 |
| Green Path Out - Playroom | StoryGreenPathWait | FINISHED → LR GO 4 | — | none | old road (the prototype ends at the Bedroom) | T12 |
| LR GO 4 | wait 1 s | FINISHED → Green Path Arrive - Playroom | — | none | old road (the prototype ends at the Bedroom) | T12 |
| Green Path Arrive - Playroom | StoryGreenPathWait | FINISHED → Bonus Round PR | — | none | old road (the prototype ends at the Bedroom) | T12 |
| Bonus Round PR | **checkpoint CP Rooftop**, PlayBonusRound | FINISHED → Rooftop_ON | — | checkpoint | old road (the prototype ends at the Bedroom) | T12 |
| Rooftop_ON | DestroyObject, DestroyObject, DestroyObject, TweenPosition, Smoke_Blast on, Rooftop_Base_Pos on, wait 2.1 s | FINISHED → Prepare_Whack_6 | — | none | old road (the prototype ends at the Bedroom) | T12 |
| CP Bedroom | Skydome_Base_Pos on, wait 0.3 s | FINISHED → 2 - The BR | — | none | unchanged; goes to `Castle Or Road` | T10 |
| CP 2.5 - BR | Skydome_Base_Pos on, Bedroom_Base_Pos on, wait 0.6 s | FINISHED → 2.5 - BR | — | none | `Castle Bedroom?`: a castle run comes back in the Bedroom with its rear door sealed | T10 |
| CP LivingRoom | Skydome_Base_Pos on, wait 0.3 s | FINISHED → 3 - LivingRoom | — | none | old road (the prototype ends at the Bedroom) | T12 |
| CP Scale LR | Skydome_Base_Pos on, Livingroom_Base_Pos on, wait 0.3 s | FINISHED → CP Scale LR Size | — | none | old road (the prototype ends at the Bedroom) | T12 |
| CP Scale LR Size | SetScale | FINISHED → Scale LR | — | none | old road (the prototype ends at the Bedroom) | T12 |
| CP Rooftop | Skydome_Base_Pos on, wait 0.3 s | FINISHED → Rooftop_ON | — | none | old road (the prototype ends at the Bedroom) | T12 |
| CP Boss | Skydome_Base_Pos on, Rooftop_Base_Pos on, wait 2.1 s | FINISHED → CP Boss Lid | — | none | old road (the prototype ends at the Bedroom) | T12 |
| CP Boss Lid | SendEvent, SendEvent, wait 0.5 s | FINISHED → Damage The Lid | — | none | old road (the prototype ends at the Bedroom) | T12 |
| Checkpoint? | GoToCheckpoint | FINISHED → Walk Tuttorial; CP Bedroom → CP Bedroom; CP 2.5 - BR → CP 2.5 - BR; CP LivingRoom → CP LivingRoom; CP Scale LR → CP Scale LR; CP Rooftop → CP Rooftop; CP Boss → CP Boss | — | none | unchanged | T10 |
| Resume? | GoToCheckpoint | FINISHED → Walk Tuttorial; CP Bedroom → CP Bedroom; CP 2.5 - BR → CP 2.5 - BR; CP LivingRoom → CP LivingRoom; CP Scale LR → CP Scale LR; CP Rooftop → CP Rooftop; CP Boss → CP Boss | — | none | unchanged | T10 |
| Door Shortcut | Chaos Darkness off, -EnemyManager 0 off, -EnemyManager 1 off, -EnemyManager 2 off, -EnemyManager 3 off, Smoke_Blast_Brown on, Shield_Sphere on, Smoke_Blast_Green on, wait 3 s | FINISHED → Demo? Door | managers off, Chaos Darkness off | none | cannot start in a castle room: its two doors (Storage north, Bedroom west) are not there | T9 |
| Game Over | Chaos Darkness off, DestroyObject, -EnemyManager 0 off, -EnemyManager 1 off, -EnemyManager 2 off, -EnemyManager 3 off, -EnemyManager 4 off, -Wood_Barrels_Whack_Pumpkin_6- off, -Wood_Barrels_Whack_Pumpkin_7- off, and 4 more | FINISHED → Recreate | everything spawned, all managers off, flags false | a game over starts a new run | unchanged; `Castle Run` also takes both rooms away | T11 |
| Recreate | CreateNewGameObject, SetGameObject, ArrayGetRandom, AudioPlay | FINISHED → Checkpoint? | everything spawned, all managers off, flags false | a game over starts a new run | unchanged; `Castle Run` also takes both rooms away | T11 |
New states, laid only while the switch is on, or for a run that began in the castle:

| New state | Does | Goes on when |
|---|---|---|
| `Castle Or Road` | A new run: pins its road. If the castle can't be built, the run takes the old road, before departure | At once |
| `Castle Or Road, Again` | A run that is loaded again: keeps the road it has. One with no road began before the castle, so it stays on the old road | At once |
| `Castle Storage?` | Storage already cleared in this run: go straight to its open door | At once |
| `Castle Door - Storage` | Pays the room once, unlocks the door, offers the candy pick while the player looks round | The door has shut behind the player, they are near the Bedroom's door in the hallway, Storage is cleared and the Bedroom is out |
| `Castle - Bedroom` | Sets the checkpoint and the room, once. The player is still in the hallway then | At once |
| `Castle Bedroom Done?` | The Bedroom already cleared in this run: go straight to its open door | At once |
| `Castle Bedroom?` | A run that goes on from the Bedroom's checkpoint | At once |
| `Castle Door - Bedroom` | Pays the room once, unlocks the next door and the secret | The player walks out |

On the old road each of these lets the run through in the same frame.

## Baseline of the current route

Editor, i5-9400F, RTX 3060, Christmas, no headset. Not a Quest number. The states that matter most for the comparison:

| State | Seconds | Mean ms | 95 % | 99 % | Worst | Moving bodies |
|---|---|---|---|---|---|---|
| Storage fight (`Mini Enemy`) | 65.4 | 31.3 | 46.0 | 59.5 | 124.4 | 203 |
| Between the rooms (`Clean Mini` to `Green Path Arrive - Storage`) | 22.8 | 16.8 | up to 28.6 | up to 38.4 | 51.1 | 54 |
| Bedroom built (`Run BR_Stuffs`) | 31.6 | 31.2 | 47.7 | 66.8 | 217.2 | 256 |
| Bedroom fight (`Enemy1 - Wait`) | 75.3 | 28.8 | 49.1 | 76.5 | 234.5 | 306 |

Today the player spends 22.8 s between the end of Storage and the first thing to do in the Bedroom.
