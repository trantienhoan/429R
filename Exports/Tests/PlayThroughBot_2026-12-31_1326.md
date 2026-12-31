# Play-through bot, 2026-12-31 13:32

**Result:** stopped from the menu. 6.5 real minutes, 33 stage changes, 2 rooms checked.

Bot: walked 222 m, 1 teleports (stuck), 1 touches, 456 punches, 3 hats lifted, **0 shortcuts**. Saves/_claude_test deleted.

## Main game and gates

- (nothing finished)
- board 'Pick a candy' (Both hands <voffset=0.22em><b>.</b></voffset> Until this run ends): freeze/bubble/heal -> freeze
- board 'Bonus round' (): play/take -> play
- board 'Pick a candy' (Both hands <voffset=0.22em><b>.</b></voffset> Until this run ends): chain/magnet/heal -> chain

Pictures: 29 in `Exports/Tests\PlayThroughBot_2026-12-31_1326` (numbered in order, named by stage).

## Player damage (god mode on; the bot never dodges or blocks)

Punches: a player's (1, every third one 2). Hurt 1657 in all, healed 1. A 120-health player taking the same: **12 downs** (in `Mini Enemy`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`).

- 1443 in `Enemy1 - Wait`
- 202 in `Mini Enemy`
- 12 in `Run BR_Stuffs`

## Rooms: what each room made that was still there after its clean-up stage

- **Room 1** (`Walk Tuttorial` ... cleaned by `Clean Stage 1`, next `2 - The BR`): 11 things it made are still here:
  - 1 x Green_Path_Run (under scene root), first seen in `Green Path Out - Start`
  - 1 x Green_Path_Dark (under scene root), first seen in `Green Path Out - Start`
  - 1 x Glove Shape (under Fist (Right Controller)), first seen in `Stage 1 - The Start`
  - 1 x Glove Shape (under Fist (Left Controller)), first seen in `Stage 1 - The Start`
  - 1 x Green_Path (under scene root), first seen in `Green Path Out - Start`
  - 1 x Green_Hallway (under scene root), first seen in `Green Path Out - Start`
  - 1 x Story_Seed_Voice (under scene root), first seen in `Green Path Out - Start`
  - (kept on purpose: 4 candies / room kits going on to the next room)
- **Room 2** (`2 - The BR` ... cleaned by `Clean Enemy 1`, next `Green Path Out - Bedroom`): 5 things it made are still here:
  - 1 x Castle Landing (under CurrentlySpawnedStuffs), first seen in `BRM_COME`
  - 1 x Silk Threads (under scene root), first seen in `Mini Enemy`
  - 1 x Castle Run (under scene root), first seen in `BRM_COME`
  - (kept on purpose: 2 candies / room kits going on to the next room)

## At the end: things the run made at the scene's top (outside CurrentlySpawnedStuffs: no clean-up removes them)

- 1 x Silk Threads (first seen in `Mini Enemy`)
- 1 x Story_Seed_Voice (first seen in `Green Path Out - Start`)

## Stages in order

| # | Stage | Seconds | Moved on by |
|---|---|---|---|
| 1 | Walk Tuttorial | 1.1 | the game |
| 2 | Move to Fairy | 5.2 | the game |
| 3 | Send death | 0.1 | the game |
| 4 | Stage 1 - The Start | 19.4 | the game |
| 5 | Green Path - Start | 0.1 | the game |
| 6 | Green Path Out - Start | 14.5 | the game |
| 7 | Clean Stage 1 | 3.0 | the game |
| 8 | 2 - The BR | 0.5 | the game |
| 9 | BRM_COME | 2.5 | the game |
| 10 | Green Path Arrive - Start | 3.7 | the game |
| 11 | MiniBR_MagicTable | 6.6 | bot: lifted Hat_Green |
| 12 | Smoke P Wait | 0.2 | bot: lifted Hat_Green |
| 13 | Run Mini Pumpkins | 15.4 | bot: punched Pumpkin_1 |
| 14 | Boss Escape Mini | 1.6 | bot: punched Pumpkin_1 |
| 15 | Mini Enemy | 47.9 | bot: punched Spider_Small |
| 16 | Castle Door - Storage | 11.6 | the game |
| 17 | BR_Magic_Table | 7.7 | bot: lifted Hat_Green |
| 18 | Smoke Wait 2 | 0.2 | bot: lifted Hat_Green |
| 19 | Run BR_Stuffs | 10.4 | bot: punched Pumpkin_2 |
| 20 | Boss Escape BR | 2.2 | bot: punched Pumpkin_2 |
| 21 | Enemy1 - Wait | 148.1 | bot: opened Treasure_Chest_and_Seed_Head |
| 22 | Castle Door - Bedroom | 3.9 | the game |
| 23 | Green Path - Bedroom | 0.0 | the game |
| 24 | Clean Enemy 1 | 3.0 | the game |
| 25 | Green Path Out - Bedroom | 11.0 | the game |
| 26 | BR_GO | 2.0 | the game |
| 27 | Green Path Arrive - Bedroom | 4.2 | the game |
| 28 | Bonus Round BR | 29.3 | the game |
| 29 | Magic Candy 2 | 2.1 | bot: answered chain |
| 30 | 3 - LivingRoom | 14.2 | the game |
| 31 | Magic_Table | 10.2 | bot: lifted Hat_Green |
| 32 | Smoke S Wait | 0.3 | bot: lifted Hat_Green |
| 33 | Run LR - Stuffs | 0.0 | (still here) |

## GAMESTAGES coverage: 33 of 148 states seen

Not seen this run: `Init - Stage1`, `2.5 - BR`, `Enemy2 - Wait`, `Wait For the Punch`, `Game Over`, `LR - Stuffs`, `Recreate`, `Clean Enemy 2`, `Mini Stuffs`, `Clean Mini`, `Restart Loop`, `Whack 6`, `Whack 7`, `Just Wait`, `Jenga Tower`, `Clean Enemy 3`, `BOSS`, `fairy reward`, `clean all`, `recreate`, `wait`, `Smoke Wait`, `BR_Stuffs`, `Smoke C Wait`, `Rooftop_ON`, `Scale LR`, `Smoke Stuffs`, `LR - Chaos`, `BR_Mini_GO`, `LR_GO`, `LR GO 4`, `Pumpkin_5`, `SmokeC Wait`, `BR_Chaos`, `Enemy 3 Stuffs`, `Pumpkin_7`, `Smoke Chaos`, `Jenga Tower 2`, `Thank For Playing`, `Prepare_Whack_6`, `Prepare_Whack_7`, `Damage The Lid`, `clean it`, `Clean for Path 1`, `Path 1 ON`, `Re-Create Stuffs Hodler`, `Tween PlayGroundZ`, `Destroy PlayGroundZ`, `Enemy 4 - Get the Seed`, `CP Bedroom`, `CP LivingRoom`, `CP Rooftop`, `CP Boss`, `CP Boss Lid`, `Checkpoint?`, `Resume?`, `Door Shortcut`, `CP 2.5 - BR`, `CP Scale LR`, `CP Scale LR Size`, `Bonus Round PR`, `Smoke Wait 3`, `Mini Stuffs Chaos`, `Mini Pumpkins`, `BR_Pumpkins`, `SmokeP Wait 2`, `Rooftop_ON PG`, `Clean for Path 2`, `Path 2 Holder`, `Path 2 ON`, `Demo End`, `Demo Store`, `Demo?`, `Demo? Door`, `Demo? Path 1`, `Demo? Path 2`, `Gate 3 Pick`, `Tween PlayGroundZ To Boss`, `Destroy PlayGroundZ To Boss`, `Boss PG`, `Clean for Path 3`, `Demo? Path 3`, `Path 3 Holder`, `Path 3 ON`, `Boss Escape LR`, `Boss Escape Jenga`, `Green Path - Storage`, `Green Path - Living Room`, `Green Path - Playroom`, `Green Path Out - Storage`, `Green Path Arrive - Storage`, `Green Path Out - Living Room`, `Green Path Arrive - Living Room`, `Green Path Out - Playroom`, `Green Path Arrive - Playroom`, `Bonus Round LR`, `Rooftop Rest`, `Rest Stop`, `Bonus Left BR`, `Bonus Left PR`, `Run Mini Stuffs`, `Run Mini Stuffs Chaos`, `Run BR_Chaos`, `Run BR_Pumpkins`, `Run LR - Chaos`, `Run Jenga Tower`, `Run Jenga Tower 2`, `Magic Candy 1`, `Magic Candy 3`, `Castle Or Road`, `Castle Or Road, Again`, `Castle - Bedroom`, `Castle Storage?`, `Castle Bedroom Done?`, `Castle Bedroom?`.

## Console: 1 different warnings/errors

- 16 x Warning: Couldn't create a Convex Mesh from source mesh, within the maximum polygons limit (256). The partial hull will be used. Consider simplifying your mesh. Source mesh name: pumpkin_ev (first in MiniBR_MagicTable | )
