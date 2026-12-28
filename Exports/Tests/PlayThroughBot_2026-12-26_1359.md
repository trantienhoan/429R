# Play-through bot, 2026-12-26 14:09

**Result:** stopped from the menu. 10.8 real minutes, 41 stage changes, 3 rooms checked.

Bot: walked 381 m, 4 teleports (stuck), 0 touches, 734 punches, 3 hats lifted, **0 shortcuts**. Saves/_test_bot deleted.

## Main game and gates

- (nothing finished)
- Acceptance run: no shortcuts outside a gate's own yard; bonus offers: play. A FAILED result above = stuck there.
- board 'PICK A MAGIC CANDY' (Both hands <voffset=0.22em><b>.</b></voffset> Until this run ends): freeze/magnet/push -> freeze
- board 'BONUS ROUND!' (You beat every bug before the seed. Play, or take the small prize?): play/take -> play
- board 'PICK A MAGIC CANDY' (Both hands <voffset=0.22em><b>.</b></voffset> Until this run ends): chain/heal/push -> chain

Pictures: 39 in `Exports/Tests\PlayThroughBot_2026-12-26_1359` (numbered in order, named by stage).

## Player damage (god mode on; the bot never dodges or blocks)

Punches: a player's (1, every third one 2). Hurt 4342 in all, healed 5. A 120-health player taking the same: **28 downs** (in `Mini Enemy`, `BR_Magic_Table`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`).

- 2491 in `Enemy2 - Wait`
- 1466 in `Enemy1 - Wait`
- 205 in `Mini Enemy`
- 116 in `BR_Magic_Table`
- 55 in `Bonus Round BR`
- 9 in `Clean Mini`

## Rooms: what each room made that was still there after its clean-up stage

- **Room 1** (`Walk Tuttorial` ... cleaned by `Clean Stage 1`, next `2 - The BR`): 11 things it made are still here:
  - 1 x Green_Hallway (under scene root), first seen in `Green Path Out - Start`
  - 1 x Green_Path_Dark (under scene root), first seen in `Green Path Out - Start`
  - 1 x Story_Seed_Voice (under scene root), first seen in `Green Path Out - Start`
  - 1 x Green_Path (under scene root), first seen in `Green Path Out - Start`
  - 1 x Green_Path_Run (under scene root), first seen in `Green Path Out - Start`
  - 1 x Glove Shape (under Fist (Left Controller)), first seen in `Stage 1 - The Start`
  - 1 x Glove Shape (under Fist (Right Controller)), first seen in `Stage 1 - The Start`
  - (kept on purpose: 4 candies / room kits going on to the next room)
- **Room 2** (`2 - The BR` ... cleaned by `Clean Mini`, next `Green Path Out - Storage`): 7 things it made are still here:
  - 1 x Green_Path_Run (under scene root), first seen in `Green Path - Storage`
  - 1 x Empty_Bottle_4_Drop (under CurrentlySpawnedStuffs), first seen in `Mini Enemy`
  - 1 x Smoke_Flash_Five_Puffs (under scene root), first seen in `Green Path - Storage`
  - (kept on purpose: 4 candies / room kits going on to the next room)
- **Room 3** (`Green Path Out - Storage` ... cleaned by `Clean Enemy 1`, next `Green Path Out - Bedroom`): 2 things it made are still here:
  - 1 x Lair_Jar_Huddle (under CurrentlySpawnedStuffs), first seen in `Run BR_Stuffs`
  - (kept on purpose: 1 candies / room kits going on to the next room)

## At the end: things the run made at the scene's top (outside CurrentlySpawnedStuffs: no clean-up removes them)

- 1 x Story_Seed_Voice (first seen in `Green Path Out - Start`)
- 1 x Unlock Card (first seen in `Enemy2 - Wait`)

## Stages in order

| # | Stage | Seconds | Moved on by |
|---|---|---|---|
| 1 | Walk Tuttorial | 1.1 | the game |
| 2 | Move to Fairy | 5.2 | the game |
| 3 | Send death | 0.1 | the game |
| 4 | Stage 1 - The Start | 19.5 | the game |
| 5 | Green Path - Start | 0.0 | the game |
| 6 | Green Path Out - Start | 20.5 | the game |
| 7 | Clean Stage 1 | 3.0 | the game |
| 8 | 2 - The BR | 0.5 | the game |
| 9 | BRM_COME | 2.5 | the game |
| 10 | Green Path Arrive - Start | 3.7 | the game |
| 11 | MiniBR_MagicTable | 10.1 | bot: lifted Hat_Green |
| 12 | Smoke Wait | 0.2 | bot: lifted Hat_Green |
| 13 | Mini Stuffs | 8.0 | bot: punched Pumpkin_1 |
| 14 | Boss Escape Mini | 2.6 | bot: punched Pumpkin_1 |
| 15 | Mini Enemy | 65.1 | bot: punched Spider_Small |
| 16 | Green Path - Storage | 0.0 | bot: punched Spider_Small |
| 17 | Clean Mini | 3.0 | the game |
| 18 | Green Path Out - Storage | 10.9 | the game |
| 19 | BR_Mini_GO | 1.0 | the game |
| 20 | 2.5 - BR | 4.2 | the game |
| 21 | Green Path Arrive - Storage | 3.6 | the game |
| 22 | Magic Candy 1 | 2.0 | bot: answered freeze |
| 23 | Pumpkin_5 | 4.0 | the game |
| 24 | BR_Magic_Table | 27.5 | bot: lifted Hat_Green |
| 25 | Smoke Wait 2 | 0.2 | bot: lifted Hat_Green |
| 26 | Run BR_Stuffs | 20.8 | bot: punched Pumpkin_2 |
| 27 | Boss Escape BR | 2.6 | bot: punched Pumpkin_2 |
| 28 | Enemy1 - Wait | 134.5 | bot: opened Treasure_Chest_and_Seed_Head |
| 29 | Green Path - Bedroom | 0.0 | bot: opened Treasure_Chest_and_Seed_Head |
| 30 | Clean Enemy 1 | 3.0 | the game |
| 31 | Green Path Out - Bedroom | 10.7 | the game |
| 32 | BR_GO | 2.0 | the game |
| 33 | Green Path Arrive - Bedroom | 4.1 | the game |
| 34 | Bonus Round BR | 29.1 | the game |
| 35 | Magic Candy 2 | 2.0 | bot: answered chain |
| 36 | 3 - LivingRoom | 14.6 | the game |
| 37 | Magic_Table | 8.1 | bot: lifted Hat_Green |
| 38 | Smoke S Wait | 0.3 | bot: lifted Hat_Green |
| 39 | Run LR - Stuffs | 30.2 | bot: punched Pumpkin_4 |
| 40 | Boss Escape LR | 2.0 | bot: punched Pumpkin_4 |
| 41 | Enemy2 - Wait | 177.9 | (still here) |

## GAMESTAGES coverage: 41 of 140 states seen

Not seen this run: `Init - Stage1`, `Wait For the Punch`, `Game Over`, `LR - Stuffs`, `Recreate`, `Clean Enemy 2`, `Restart Loop`, `Whack 6`, `Whack 7`, `Just Wait`, `Jenga Tower`, `Clean Enemy 3`, `BOSS`, `fairy reward`, `clean all`, `recreate`, `wait`, `BR_Stuffs`, `Smoke C Wait`, `Rooftop_ON`, `Scale LR`, `Smoke Stuffs`, `LR - Chaos`, `LR_GO`, `LR GO 4`, `SmokeC Wait`, `BR_Chaos`, `Enemy 3 Stuffs`, `Pumpkin_7`, `Smoke Chaos`, `Jenga Tower 2`, `Thank For Playing`, `Prepare_Whack_6`, `Prepare_Whack_7`, `Damage The Lid`, `clean it`, `Clean for Path 1`, `Path 1 ON`, `Re-Create Stuffs Hodler`, `Tween PlayGroundZ`, `Destroy PlayGroundZ`, `Enemy 4 - Get the Seed`, `CP Bedroom`, `CP LivingRoom`, `CP Rooftop`, `CP Boss`, `CP Boss Lid`, `Checkpoint?`, `Resume?`, `Door Shortcut`, `CP 2.5 - BR`, `CP Scale LR`, `CP Scale LR Size`, `Bonus Round PR`, `Smoke Wait 3`, `Mini Stuffs Chaos`, `Mini Pumpkins`, `Smoke P Wait`, `BR_Pumpkins`, `SmokeP Wait 2`, `Rooftop_ON PG`, `Clean for Path 2`, `Path 2 Holder`, `Path 2 ON`, `Demo End`, `Demo Store`, `Demo?`, `Demo? Door`, `Demo? Path 1`, `Demo? Path 2`, `Gate 3 Pick`, `Tween PlayGroundZ To Boss`, `Destroy PlayGroundZ To Boss`, `Boss PG`, `Clean for Path 3`, `Demo? Path 3`, `Path 3 Holder`, `Path 3 ON`, `Boss Escape Jenga`, `Green Path - Living Room`, `Green Path - Playroom`, `Green Path Out - Living Room`, `Green Path Arrive - Living Room`, `Green Path Out - Playroom`, `Green Path Arrive - Playroom`, `Bonus Round LR`, `Rooftop Rest`, `Rest Stop`, `Bonus Left BR`, `Bonus Left PR`, `Run Mini Stuffs`, `Run Mini Stuffs Chaos`, `Run Mini Pumpkins`, `Run BR_Chaos`, `Run BR_Pumpkins`, `Run LR - Chaos`, `Run Jenga Tower`, `Run Jenga Tower 2`, `Magic Candy 3`.

## Console: 2 different warnings/errors

- 6 x Warning: Couldn't create a Convex Mesh from source mesh, within the maximum polygons limit (256). The partial hull will be used. Consider simplifying your mesh. Source mesh name: Skull_3 (first in Run BR_Stuffs | )
- 3 x Warning: Attempting to get `time` on an audio source that has a resource that is not a clip will always return 0. (first in Enemy2 - Wait | )
