# Play-through bot, 2026-12-23 17:11

**Result:** the main game played (Main Game Only). 24.1 real minutes, 71 stage changes, 7 rooms checked.

Bot: walked 1094 m, 4 teleports (stuck), 2 touches, 1411 punches, 3 hats lifted, **0 shortcuts**. Saves/_test_bot deleted.

## Main game and gates

- **Main game:** a full run, back at the start after the ending, 24.1 min.
- Acceptance run: no shortcuts outside a gate's own yard; bonus offers: play. A FAILED result above = stuck there.
- board 'PICK A MAGIC CANDY' (Both hands get it.): push/chain/magnet -> push
- board 'BONUS ROUND!' (You beat every bug before the seed. Nothing hunts you here. Lower your arms.): play/take/heal/rest -> play
- board 'REST STOP' (Nothing hunts you here. Lower your arms.): heal/rest/go -> go
- board 'PICK A MAGIC CANDY' (Both hands get it.): bubble/freeze/heal -> bubble
- board 'PICK A MAGIC CANDY' (Both hands get it.): magnet/freeze/chain -> magnet
- board 'BONUS ROUND!' (You beat every bug before the seed. Play, or take the small prize?): play/take -> play
- board 'THE LAST SEED' (6 seed pieces. The tree will have 414 health (120%). Pick your weapons. Take your time.): plant/rest -> plant

Pictures: 71 in `Exports/Tests\PlayThroughBot_2026-12-23_1647` (numbered in order, named by stage).

## Player damage (god mode on; the bot never dodges or blocks)

Punches: a player's (1, every third one 2). Hurt 20206 in all, healed 42. A 120-health player taking the same: **96 downs** (in `Mini Enemy`, `Mini Enemy`, `Mini Enemy`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Magic_Table`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`).

- 16326 in `BOSS`
- 1585 in `Enemy 3 Stuffs`
- 1088 in `Enemy1 - Wait`
- 595 in `Enemy2 - Wait`
- 537 in `Mini Enemy`
- 61 in `Magic_Table`
- 7 in `Run Jenga Tower 2`
- 6 in `LR - Chaos`
- 1 in `Thank For Playing`

## Rooms: what each room made that was still there after its clean-up stage

- **Room 1** (`Walk Tuttorial` ... cleaned by `Clean Stage 1`, next `2 - The BR`): 10 things it made are still here:
  - 1 x Green_Hallway (under scene root), first seen in `Green Path Out - Start`
  - 1 x Green_Path_Dark (under scene root), first seen in `Green Path Out - Start`
  - 1 x Glove Shape (under Fist (Left Controller)), first seen in `Stage 1 - The Start`
  - 1 x Glove Shape (under Fist (Right Controller)), first seen in `Stage 1 - The Start`
  - 1 x Green_Path_Run (under scene root), first seen in `Green Path Out - Start`
  - 1 x Green_Path (under scene root), first seen in `Green Path Out - Start`
  - 1 x Story_Seed_Voice (under scene root), first seen in `Green Path Out - Start`
  - (kept on purpose: 3 candies / room kits going on to the next room)
- **Room 2** (`2 - The BR` ... cleaned by `Clean Mini`, next `Green Path Out - Storage`): 15 things it made are still here:
  - 1 x Empty_Bottle_2_Drop (under CurrentlySpawnedStuffs), first seen in `Mini Enemy`
  - 1 x Lair_Wardrobe_Drop (under CurrentlySpawnedStuffs), first seen in `Mini Enemy`
  - 1 x Empty_Bottle_3_Drop (under CurrentlySpawnedStuffs), first seen in `Mini Enemy`
  - 1 x Lair_Jar_Huddle (under CurrentlySpawnedStuffs), first seen in `Run Mini Stuffs Chaos`
  - (kept on purpose: 11 candies / room kits going on to the next room)
- **Room 3** (`Green Path Out - Storage` ... cleaned by `Clean Enemy 1`, next `Green Path Out - Bedroom`): 1 things it made are still here:
  - 1 x Lair_Jar_Huddle (under CurrentlySpawnedStuffs), first seen in `Run BR_Stuffs`
- **Room 4** (`Green Path Out - Bedroom` ... cleaned by `Clean Enemy 2`, next `Green Path Out - Living Room`): 8 things it made are still here:
  - 2 x RunBack (under CurrentlySpawnedStuffs), first seen in `Enemy2 - Wait`
  - 1 x Treasure_Chest_Drop 1 (under CurrentlySpawnedStuffs), first seen in `Enemy2 - Wait`
  - (kept on purpose: 5 candies / room kits going on to the next room)
- **Room 5** (`Green Path Out - Living Room` ... cleaned by `Clean Enemy 3`, next `Green Path Out - Playroom`): clean.
- **Room 6** (`Green Path Out - Playroom` ... cleaned by `clean it`, next `BOSS`): 35 things it made are still here:
  - 2 x Pumpkin_Boss (under CurrentlySpawnedStuffs), first seen in `Wait For the Punch`
  - 1 x Stone_Pumpkin_Gate.000_Drop (under CurrentlySpawnedStuffs), first seen in `Wait For the Punch`
  - 1 x Round_Gate.000_Drop (under CurrentlySpawnedStuffs), first seen in `Wait For the Punch`
  - 1 x Weapon_Baseball_Bat (under CurrentlySpawnedStuffs), first seen in `Rooftop Rest`
  - (kept on purpose: 30 candies / room kits going on to the next room)
- **Room 7** (`BOSS` ... cleaned by `clean all`, next `Restart Loop`): 1 things it made are still here:
  - 1 x Story Ending (under scene root), first seen in `Thank For Playing`

## At the end: things the run made at the scene's top (outside CurrentlySpawnedStuffs: no clean-up removes them)

- 1 x Story Ending (first seen in `Thank For Playing`)
- 1 x Story_Seed_Voice (first seen in `Green Path Out - Start`)

## Stages in order

| # | Stage | Seconds | Moved on by |
|---|---|---|---|
| 1 | Walk Tuttorial | 1.2 | the game |
| 2 | Move to Fairy | 5.4 | the game |
| 3 | Send death | 0.1 | the game |
| 4 | Stage 1 - The Start | 20.7 | bot: opened Treasure_Chest_and_Seed_Bracer |
| 5 | Green Path - Start | 0.2 | bot: opened Treasure_Chest_and_Seed_Bracer |
| 6 | Green Path Out - Start | 21.9 | the game |
| 7 | Clean Stage 1 | 3.0 | the game |
| 8 | 2 - The BR | 0.5 | the game |
| 9 | BRM_COME | 2.5 | the game |
| 10 | Green Path Arrive - Start | 3.6 | the game |
| 11 | MiniBR_MagicTable | 9.2 | bot: lifted Hat_Green |
| 12 | Smoke Wait 3 | 0.2 | bot: lifted Hat_Green |
| 13 | Run Mini Stuffs Chaos | 15.6 | bot: punched Pumpkin_1 |
| 14 | Boss Escape Mini | 2.1 | bot: punched Pumpkin_1 |
| 15 | Mini Enemy | 78.0 | bot: punched Spider_Small |
| 16 | Green Path - Storage | 0.0 | bot: punched Spider_Small |
| 17 | Clean Mini | 3.0 | the game |
| 18 | Green Path Out - Storage | 12.0 | the game |
| 19 | BR_Mini_GO | 1.0 | the game |
| 20 | 2.5 - BR | 4.2 | the game |
| 21 | Green Path Arrive - Storage | 3.6 | the game |
| 22 | Magic Candy 1 | 2.0 | bot: answered push |
| 23 | Pumpkin_5 | 8.9 | the game |
| 24 | BR_Magic_Table | 9.4 | bot: lifted Hat_Green |
| 25 | Smoke Wait 2 | 0.2 | bot: lifted Hat_Green |
| 26 | Run BR_Stuffs | 24.1 | bot: punched Pumpkin_2 |
| 27 | Boss Escape BR | 2.6 | bot: punched Pumpkin_2 |
| 28 | Enemy1 - Wait | 90.4 | bot: punched Spider_Small |
| 29 | Green Path - Bedroom | 0.0 | bot: punched Spider_Small |
| 30 | Clean Enemy 1 | 3.0 | the game |
| 31 | Green Path Out - Bedroom | 11.9 | the game |
| 32 | BR_GO | 2.0 | the game |
| 33 | Green Path Arrive - Bedroom | 4.5 | the game |
| 34 | Bonus Round BR | 25.5 | the game |
| 35 | Rest Stop | 2.0 | bot: answered go |
| 36 | Magic Candy 2 | 1.0 | bot: answered bubble |
| 37 | 3 - LivingRoom | 7.2 | the game |
| 38 | Magic_Table | 24.4 | bot: the skull Skull_Chaos |
| 39 | Smoke C Wait | 0.3 | bot: the skull Skull_Chaos |
| 40 | LR - Chaos | 23.3 | bot: punched Pumpkin_4_Chaos |
| 41 | Boss Escape LR | 2.6 | bot: punched Pumpkin_4_Chaos |
| 42 | Enemy2 - Wait | 130.6 | bot: punched Cockroach_Small |
| 43 | Green Path - Living Room | 0.0 | bot: punched Cockroach_Small |
| 44 | Clean Enemy 2 | 3.0 | the game |
| 45 | Green Path Out - Living Room | 12.2 | the game |
| 46 | LR_GO | 2.0 | the game |
| 47 | Scale LR | 4.2 | the game |
| 48 | Green Path Arrive - Living Room | 3.6 | the game |
| 49 | Magic Candy 3 | 2.0 | bot: answered magnet |
| 50 | Pumpkin_7 | 3.2 | bot: punched Spider_Small |
| 51 | Smoke Chaos | 0.1 | bot: punched Spider_Small |
| 52 | Run Jenga Tower 2 | 38.9 | bot: punched Pumpkin_6 |
| 53 | Boss Escape Jenga | 2.0 | bot: punched Pumpkin_6 |
| 54 | Enemy 3 Stuffs | 151.0 | bot: opened Treasure_Chest_and_Seed_Boot |
| 55 | Green Path - Playroom | 0.0 | bot: opened Treasure_Chest_and_Seed_Boot |
| 56 | Clean Enemy 3 | 3.0 | the game |
| 57 | Green Path Out - Playroom | 15.5 | the game |
| 58 | LR GO 4 | 1.0 | the game |
| 59 | Green Path Arrive - Playroom | 5.6 | the game |
| 60 | Bonus Round PR | 71.3 | the game |
| 61 | Rooftop_ON | 2.1 | the game |
| 62 | Rooftop Rest | 7.3 | bot: answered plant |
| 63 | Damage The Lid | 4.0 | the game |
| 64 | Wait For the Punch | 127.7 | bot: punched Spider_Tree |
| 65 | clean it | 0.4 | bot: punched Spider_Tree |
| 66 | BOSS | 345.0 | bot: punched Bee_Normal |
| 67 | Thank For Playing | 60.6 | the game |
| 68 | clean all | 4.2 | the game |
| 69 | Restart Loop | 1.3 | the game |
| 70 | Recreate | 1.9 | the game |
| 71 | Walk Tuttorial | 0.0 | (still here) |

## GAMESTAGES coverage: 70 of 140 states seen

Not seen this run: `Init - Stage1`, `Game Over`, `LR - Stuffs`, `Mini Stuffs`, `Whack 6`, `Whack 7`, `Just Wait`, `Jenga Tower`, `fairy reward`, `recreate`, `wait`, `Smoke Wait`, `BR_Stuffs`, `Smoke Stuffs`, `Smoke S Wait`, `SmokeC Wait`, `BR_Chaos`, `Jenga Tower 2`, `Prepare_Whack_6`, `Prepare_Whack_7`, `Clean for Path 1`, `Path 1 ON`, `Re-Create Stuffs Hodler`, `Tween PlayGroundZ`, `Destroy PlayGroundZ`, `Enemy 4 - Get the Seed`, `CP Bedroom`, `CP LivingRoom`, `CP Rooftop`, `CP Boss`, `CP Boss Lid`, `Checkpoint?`, `Resume?`, `Door Shortcut`, `CP 2.5 - BR`, `CP Scale LR`, `CP Scale LR Size`, `Mini Stuffs Chaos`, `Mini Pumpkins`, `Smoke P Wait`, `BR_Pumpkins`, `SmokeP Wait 2`, `Rooftop_ON PG`, `Clean for Path 2`, `Path 2 Holder`, `Path 2 ON`, `Demo End`, `Demo Store`, `Demo?`, `Demo? Door`, `Demo? Path 1`, `Demo? Path 2`, `Gate 3 Pick`, `Tween PlayGroundZ To Boss`, `Destroy PlayGroundZ To Boss`, `Boss PG`, `Clean for Path 3`, `Demo? Path 3`, `Path 3 Holder`, `Path 3 ON`, `Bonus Round LR`, `Bonus Left BR`, `Bonus Left PR`, `Run Mini Stuffs`, `Run Mini Pumpkins`, `Run BR_Chaos`, `Run BR_Pumpkins`, `Run LR - Stuffs`, `Run LR - Chaos`, `Run Jenga Tower`.

## Console: 3 different warnings/errors

- 1 x Warning: Couldn't create a Convex Mesh from source mesh, within the maximum polygons limit (256). The partial hull will be used. Consider simplifying your mesh. Source mesh name: pumpkin_0 (first in Stage 1 - The Start | )
- 1 x Warning: Couldn't create a Convex Mesh from source mesh, within the maximum polygons limit (256). The partial hull will be used. Consider simplifying your mesh. Source mesh name: Skull_3 (first in Run BR_Stuffs | )
- 1 x Warning: Couldn't create a Convex Mesh from source mesh, within the maximum polygons limit (256). The partial hull will be used. Consider simplifying your mesh. Source mesh name: pumpkin_mu (first in LR - Chaos | )
