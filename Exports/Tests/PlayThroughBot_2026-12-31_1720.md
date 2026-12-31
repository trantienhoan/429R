# Play-through bot, 2026-12-31 17:29

**Result:** stopped from the menu. 8.8 real minutes, 34 stage changes, 2 rooms checked.

Bot: walked 429 m, 1 teleports (stuck), 79 touches, 414 punches, 3 hats lifted, **1 shortcuts**. Saves/_claude_test deleted.

## Main game and gates

- (nothing finished)
- board 'Pick a candy' (Both hands <voffset=0.22em><b>.</b></voffset> Until this run ends): freeze/bubble/magnet -> freeze

Pictures: 32 in `Exports/Tests\PlayThroughBot_2026-12-31_1720` (numbered in order, named by stage).

## Player damage (god mode on; the bot never dodges or blocks)

Punches: a player's (1, every third one 2). Hurt 1382 in all, healed 9. A 120-health player taking the same: **10 downs** (in `Mini Enemy`, `Mini Enemy`, `Mini Enemy`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Magic_Table`).

- 825 in `Enemy1 - Wait`
- 418 in `Mini Enemy`
- 55 in `Clean Enemy 1`
- 43 in `Castle Door - Bedroom`
- 26 in `Magic_Table`
- 15 in `Run Mini Stuffs Chaos`

## Rooms: what each room made that was still there after its clean-up stage

- **Room 1** (`Walk Tuttorial` ... cleaned by `Clean Stage 1`, next `2 - The BR`): 10 things it made are still here:
  - 1 x Green_Hallway (under scene root), first seen in `Green Path Out - Start`
  - 1 x Glove Shape (under Fist (Left Controller)), first seen in `Stage 1 - The Start`
  - 1 x Story_Seed_Voice (under scene root), first seen in `Green Path Out - Start`
  - 1 x Green_Path_Dark (under scene root), first seen in `Green Path Out - Start`
  - 1 x Glove Shape (under Fist (Right Controller)), first seen in `Stage 1 - The Start`
  - 1 x Green_Path_Run (under scene root), first seen in `Green Path Out - Start`
  - 1 x Green_Path (under scene root), first seen in `Green Path Out - Start`
  - (kept on purpose: 3 candies / room kits going on to the next room)
- **Room 2** (`2 - The BR` ... cleaned by `Clean Enemy 1`, next `Green Path Out - Bedroom`): 19 things it made are still here:
  - 1 x Lair_Jar_Huddle (under CurrentlySpawnedStuffs), first seen in `Run BR_Stuffs`
  - 1 x Castle Landing (under CurrentlySpawnedStuffs), first seen in `BRM_COME`
  - 1 x Book_drop (under CurrentlySpawnedStuffs), first seen in `Castle Door - Bedroom`
  - 1 x Silk Threads (under scene root), first seen in `Mini Enemy`
  - 1 x Castle Run (under scene root), first seen in `BRM_COME`
  - (kept on purpose: 14 candies / room kits going on to the next room)

## At the end: things the run made at the scene's top (outside CurrentlySpawnedStuffs: no clean-up removes them)

- 1 x Story_Seed_Voice (first seen in `Green Path Out - Start`)
- 1 x Silk Threads (first seen in `Mini Enemy`)

## Stages in order

| # | Stage | Seconds | Moved on by |
|---|---|---|---|
| 1 | Walk Tuttorial | 1.1 | the game |
| 2 | Move to Fairy | 5.2 | the game |
| 3 | Send death | 0.1 | the game |
| 4 | Stage 1 - The Start | 22.1 | the game |
| 5 | Green Path - Start | 0.1 | the game |
| 6 | Green Path Out - Start | 20.1 | the game |
| 7 | Clean Stage 1 | 3.0 | the game |
| 8 | 2 - The BR | 0.5 | the game |
| 9 | BRM_COME | 2.5 | the game |
| 10 | Green Path Arrive - Start | 3.7 | the game |
| 11 | MiniBR_MagicTable | 6.8 | bot: lifted Hat_Green |
| 12 | Smoke Wait 3 | 0.2 | bot: lifted Hat_Green |
| 13 | Run Mini Stuffs Chaos | 15.5 | bot: punched Pumpkin_1 |
| 14 | Boss Escape Mini | 2.6 | bot: punched Pumpkin_1 |
| 15 | Mini Enemy | 81.6 | bot: opened Treasure_Chest_and_Seed_Shield |
| 16 | Castle Door - Storage | 6.3 | the game |
| 17 | Castle - Bedroom, Inside | 5.0 | the game |
| 18 | Pumpkin_5 | 153.1 | SHORTCUT: broke Pumpkin_5 |
| 19 | BR_Magic_Table | 6.7 | bot: lifted Hat_Green |
| 20 | Smoke Wait 2 | 0.2 | bot: lifted Hat_Green |
| 21 | Run BR_Stuffs | 10.8 | bot: punched Pumpkin_2 |
| 22 | Boss Escape BR | 2.7 | bot: punched Pumpkin_2 |
| 23 | Enemy1 - Wait | 108.5 | bot: punched Spider_Small |
| 24 | Castle Door - Bedroom | 4.8 | bot: punched Spider_Small |
| 25 | Green Path - Bedroom | 0.0 | bot: punched Spider_Small |
| 26 | Clean Enemy 1 | 3.0 | the game |
| 27 | Green Path Out - Bedroom | 10.8 | the game |
| 28 | BR_GO | 2.0 | the game |
| 29 | Green Path Arrive - Bedroom | 4.1 | the game |
| 30 | Magic Candy 2 | 2.0 | bot: answered freeze |
| 31 | 3 - LivingRoom | 7.2 | the game |
| 32 | Magic_Table | 24.6 | bot: lifted Hat_Green |
| 33 | Smoke S Wait | 0.3 | bot: lifted Hat_Green |
| 34 | Run LR - Stuffs | 0.0 | (still here) |

## GAMESTAGES coverage: 34 of 149 states seen

Not seen this run: `Init - Stage1`, `2.5 - BR`, `Enemy2 - Wait`, `Wait For the Punch`, `Game Over`, `LR - Stuffs`, `Recreate`, `Clean Enemy 2`, `Mini Stuffs`, `Clean Mini`, `Restart Loop`, `Whack 6`, `Whack 7`, `Just Wait`, `Jenga Tower`, `Clean Enemy 3`, `BOSS`, `fairy reward`, `clean all`, `recreate`, `wait`, `Smoke Wait`, `BR_Stuffs`, `Smoke C Wait`, `Rooftop_ON`, `Scale LR`, `Smoke Stuffs`, `LR - Chaos`, `BR_Mini_GO`, `LR_GO`, `LR GO 4`, `SmokeC Wait`, `BR_Chaos`, `Enemy 3 Stuffs`, `Pumpkin_7`, `Smoke Chaos`, `Jenga Tower 2`, `Thank For Playing`, `Prepare_Whack_6`, `Prepare_Whack_7`, `Damage The Lid`, `clean it`, `Clean for Path 1`, `Path 1 ON`, `Re-Create Stuffs Hodler`, `Tween PlayGroundZ`, `Destroy PlayGroundZ`, `Enemy 4 - Get the Seed`, `CP Bedroom`, `CP LivingRoom`, `CP Rooftop`, `CP Boss`, `CP Boss Lid`, `Checkpoint?`, `Resume?`, `Door Shortcut`, `CP 2.5 - BR`, `CP Scale LR`, `CP Scale LR Size`, `Bonus Round BR`, `Bonus Round PR`, `Mini Stuffs Chaos`, `Mini Pumpkins`, `Smoke P Wait`, `BR_Pumpkins`, `SmokeP Wait 2`, `Rooftop_ON PG`, `Clean for Path 2`, `Path 2 Holder`, `Path 2 ON`, `Demo End`, `Demo Store`, `Demo?`, `Demo? Door`, `Demo? Path 1`, `Demo? Path 2`, `Gate 3 Pick`, `Tween PlayGroundZ To Boss`, `Destroy PlayGroundZ To Boss`, `Boss PG`, `Clean for Path 3`, `Demo? Path 3`, `Path 3 Holder`, `Path 3 ON`, `Boss Escape LR`, `Boss Escape Jenga`, `Green Path - Storage`, `Green Path - Living Room`, `Green Path - Playroom`, `Green Path Out - Storage`, `Green Path Arrive - Storage`, `Green Path Out - Living Room`, `Green Path Arrive - Living Room`, `Green Path Out - Playroom`, `Green Path Arrive - Playroom`, `Bonus Round LR`, `Rooftop Rest`, `Rest Stop`, `Bonus Left BR`, `Bonus Left PR`, `Run Mini Stuffs`, `Run Mini Pumpkins`, `Run BR_Chaos`, `Run BR_Pumpkins`, `Run LR - Chaos`, `Run Jenga Tower`, `Run Jenga Tower 2`, `Magic Candy 1`, `Magic Candy 3`, `Castle Or Road`, `Castle Or Road, Again`, `Castle - Bedroom`, `Castle Storage?`, `Castle Bedroom Done?`, `Castle Bedroom?`.

## Console: 1 different warnings/errors

- 1 x Warning: Couldn't create a Convex Mesh from source mesh, within the maximum polygons limit (256). The partial hull will be used. Consider simplifying your mesh. Source mesh name: Skull_3 (first in Smoke Wait 2 | )
