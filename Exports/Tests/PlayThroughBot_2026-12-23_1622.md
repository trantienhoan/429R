# Play-through bot, 2026-12-23 16:44

**Result:** the main game played (Main Game Only). 21.9 real minutes, 70 stage changes, 7 rooms checked.

Bot: walked 994 m, 1 teleports (stuck), 0 touches, 1438 punches, 2 hats lifted, **0 shortcuts**. Saves/_test_bot deleted.

## Main game and gates

- **Main game:** a full run, back at the start after the ending, 21.9 min.
- Acceptance run: no shortcuts outside a gate's own yard; bonus offers: take. A FAILED result above = stuck there.
- board 'PICK A MAGIC CANDY' (Both hands get it.): heal/freeze/chain -> heal
- board 'BONUS ROUND!' (You beat every bug before the seed. Nothing hunts you here. Lower your arms.): play/take/heal/rest -> take
- board 'PICK A MAGIC CANDY' (Both hands get it.): magnet/freeze/push -> magnet
- board 'PICK A MAGIC CANDY' (Both hands get it.): push/bubble/freeze -> push
- board 'BONUS ROUND!' (You beat every bug before the seed. Play, or take the small prize?): play/take -> take
- board 'THE LAST SEED' (6 seed pieces. The tree will have 414 health (120%). Pick your weapons. Take your time.): plant/rest -> plant

Pictures: 69 in `Exports/Tests\PlayThroughBot_2026-12-23_1622` (numbered in order, named by stage).

## Player damage (god mode on; the bot never dodges or blocks)

Punches: a player's (1, every third one 2). Hurt 12000 in all, healed 85. A 120-health player taking the same: **80 downs** (in `Mini Enemy`, `Mini Enemy`, `BR_Magic_Table`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`).

- 5109 in `BOSS`
- 2311 in `Enemy 3 Stuffs`
- 2138 in `Enemy2 - Wait`
- 2036 in `Enemy1 - Wait`
- 348 in `Mini Enemy`
- 24 in `BR_Magic_Table`
- 21 in `Magic_Table`
- 7 in `Boss Escape Mini`
- 6 in `Clean Mini`

## Rooms: what each room made that was still there after its clean-up stage

- **Room 1** (`Walk Tuttorial` ... cleaned by `Clean Stage 1`, next `2 - The BR`): 11 things it made are still here:
  - 1 x Green_Path (under scene root), first seen in `Green Path Out - Start`
  - 1 x Story_Seed_Voice (under scene root), first seen in `Green Path Out - Start`
  - 1 x Green_Path_Dark (under scene root), first seen in `Green Path Out - Start`
  - 1 x Green_Hallway (under scene root), first seen in `Green Path Out - Start`
  - 1 x Glove Shape (under Fist (Right Controller)), first seen in `Stage 1 - The Start`
  - 1 x Green_Path_Run (under scene root), first seen in `Green Path Out - Start`
  - 1 x Glove Shape (under Fist (Left Controller)), first seen in `Stage 1 - The Start`
  - (kept on purpose: 4 candies / room kits going on to the next room)
- **Room 2** (`2 - The BR` ... cleaned by `Clean Mini`, next `Green Path Out - Storage`): 2 things it made are still here:
  - 1 x Empty_Bottle_2_Drop (under CurrentlySpawnedStuffs), first seen in `Mini Enemy`
  - (kept on purpose: 1 candies / room kits going on to the next room)
- **Room 3** (`Green Path Out - Storage` ... cleaned by `Clean Enemy 1`, next `Green Path Out - Bedroom`): 3 things it made are still here:
  - 1 x Pumpkin_On_Tree (under CurrentlySpawnedStuffs), first seen in `Enemy1 - Wait`
  - 1 x Lair_Jar_Huddle (under CurrentlySpawnedStuffs), first seen in `BR_Stuffs`
  - (kept on purpose: 1 candies / room kits going on to the next room)
- **Room 4** (`Green Path Out - Bedroom` ... cleaned by `Clean Enemy 2`, next `Green Path Out - Living Room`): 2 things it made are still here:
  - 1 x Lair_Jar_Huddle (under CurrentlySpawnedStuffs), first seen in `LR - Stuffs`
  - (kept on purpose: 1 candies / room kits going on to the next room)
- **Room 5** (`Green Path Out - Living Room` ... cleaned by `Clean Enemy 3`, next `Green Path Out - Playroom`): 6 things it made are still here:
  - 2 x Block_Gate_Pack_2 (under CurrentlySpawnedStuffs), first seen in `Jenga Tower`
  - 1 x Block_Gate_Pack (under CurrentlySpawnedStuffs), first seen in `Jenga Tower`
  - 1 x Lair_Jar_Huddle (under CurrentlySpawnedStuffs), first seen in `Jenga Tower`
  - (kept on purpose: 2 candies / room kits going on to the next room)
- **Room 6** (`Green Path Out - Playroom` ... cleaned by `clean it`, next `BOSS`): 55 things it made are still here:
  - 2 x Pumpkin_Boss (under CurrentlySpawnedStuffs), first seen in `Wait For the Punch`
  - 1 x Stone_Pumpkin_Gate.000_Drop (under CurrentlySpawnedStuffs), first seen in `Wait For the Punch`
  - 1 x Weapon_Baseball_Bat (under CurrentlySpawnedStuffs), first seen in `Wait For the Punch`
  - 1 x Round_Gate.000_Drop (under CurrentlySpawnedStuffs), first seen in `Wait For the Punch`
  - 1 x Weapon_Baseball_Bat (under scene root), first seen in `Wait For the Punch`
  - 1 x Wood_Box_Drop (under CurrentlySpawnedStuffs), first seen in `Wait For the Punch`
  - 1 x Fat_Pumpkin_Enemy (under CurrentlySpawnedStuffs), first seen in `Wait For the Punch`
  - (kept on purpose: 47 candies / room kits going on to the next room)
- **Room 7** (`BOSS` ... cleaned by `clean all`, next `Restart Loop`): 1 things it made are still here:
  - 1 x Story Ending (under scene root), first seen in `Thank For Playing`

## At the end: things the run made at the scene's top (outside CurrentlySpawnedStuffs: no clean-up removes them)

- 1 x Story_Seed_Voice (first seen in `Green Path Out - Start`)
- 1 x Story Ending (first seen in `Thank For Playing`)

## Stages in order

| # | Stage | Seconds | Moved on by |
|---|---|---|---|
| 1 | Walk Tuttorial | 1.1 | the game |
| 2 | Move to Fairy | 5.4 | the game |
| 3 | Send death | 0.1 | the game |
| 4 | Stage 1 - The Start | 20.1 | bot: opened Treasure_Chest_and_Seed_Bracer |
| 5 | Green Path - Start | 0.2 | bot: opened Treasure_Chest_and_Seed_Bracer |
| 6 | Green Path Out - Start | 20.7 | the game |
| 7 | Clean Stage 1 | 3.0 | the game |
| 8 | 2 - The BR | 0.5 | the game |
| 9 | BRM_COME | 2.5 | the game |
| 10 | Green Path Arrive - Start | 3.6 | the game |
| 11 | MiniBR_MagicTable | 9.6 | bot: lifted Hat_Green |
| 12 | Smoke P Wait | 0.2 | bot: lifted Hat_Green |
| 13 | Run Mini Pumpkins | 7.9 | bot: punched Pumpkin_1 |
| 14 | Boss Escape Mini | 2.6 | the game |
| 15 | Mini Enemy | 63.7 | bot: punched Spider_Small |
| 16 | Green Path - Storage | 0.0 | bot: punched Spider_Small |
| 17 | Clean Mini | 3.0 | the game |
| 18 | Green Path Out - Storage | 12.7 | the game |
| 19 | BR_Mini_GO | 1.0 | the game |
| 20 | 2.5 - BR | 4.2 | the game |
| 21 | Green Path Arrive - Storage | 3.6 | the game |
| 22 | Magic Candy 1 | 2.0 | bot: answered heal |
| 23 | Pumpkin_5 | 3.6 | the game |
| 24 | BR_Magic_Table | 17.1 | bot: lifted Hat_Green |
| 25 | Smoke Wait 2 | 0.2 | bot: lifted Hat_Green |
| 26 | BR_Stuffs | 23.0 | bot: punched Pumpkin_2 |
| 27 | Boss Escape BR | 2.6 | bot: punched Pumpkin_2 |
| 28 | Enemy1 - Wait | 129.2 | bot: opened Treasure_Chest_and_Seed_Head |
| 29 | Green Path - Bedroom | 0.0 | bot: opened Treasure_Chest_and_Seed_Head |
| 30 | Clean Enemy 1 | 3.0 | the game |
| 31 | Green Path Out - Bedroom | 12.1 | the game |
| 32 | BR_GO | 2.0 | the game |
| 33 | Green Path Arrive - Bedroom | 4.5 | the game |
| 34 | Bonus Round BR | 2.0 | bot: answered take |
| 35 | Magic Candy 2 | 1.0 | bot: answered magnet |
| 36 | 3 - LivingRoom | 7.2 | the game |
| 37 | Magic_Table | 23.7 | bot: punched Spider_Small |
| 38 | Smoke S Wait | 0.3 | bot: punched Spider_Small |
| 39 | LR - Stuffs | 36.3 | bot: punched Pumpkin_4 |
| 40 | Boss Escape LR | 2.6 | bot: punched Pumpkin_4 |
| 41 | Enemy2 - Wait | 192.3 | bot: opened Treasure_Chest_and_Seed_Chest |
| 42 | Green Path - Living Room | 0.0 | bot: opened Treasure_Chest_and_Seed_Chest |
| 43 | Clean Enemy 2 | 3.0 | the game |
| 44 | Green Path Out - Living Room | 12.0 | the game |
| 45 | LR_GO | 2.0 | the game |
| 46 | Scale LR | 4.2 | the game |
| 47 | Green Path Arrive - Living Room | 3.6 | the game |
| 48 | Magic Candy 3 | 2.0 | bot: answered push |
| 49 | Pumpkin_7 | 17.2 | the game |
| 50 | Smoke Stuffs | 0.2 | the game |
| 51 | Jenga Tower | 23.1 | bot: punched Pumpkin_6 |
| 52 | Boss Escape Jenga | 2.6 | bot: punched Pumpkin_6 |
| 53 | Enemy 3 Stuffs | 189.4 | bot: opened Treasure_Chest_and_Seed_Boot |
| 54 | Green Path - Playroom | 0.0 | bot: opened Treasure_Chest_and_Seed_Boot |
| 55 | Clean Enemy 3 | 3.0 | the game |
| 56 | Green Path Out - Playroom | 15.2 | the game |
| 57 | LR GO 4 | 1.0 | the game |
| 58 | Green Path Arrive - Playroom | 5.5 | the game |
| 59 | Bonus Round PR | 2.0 | bot: answered take |
| 60 | Rooftop_ON | 2.1 | bot: answered take |
| 61 | Rooftop Rest | 7.3 | bot: answered plant |
| 62 | Damage The Lid | 4.0 | the game |
| 63 | Wait For the Punch | 127.6 | bot: punched Spider_Tree |
| 64 | clean it | 0.4 | bot: punched Spider_Tree |
| 65 | BOSS | 180.1 | bot: punched Spider_Normal |
| 66 | Thank For Playing | 60.6 | the game |
| 67 | clean all | 4.2 | the game |
| 68 | Restart Loop | 1.3 | the game |
| 69 | Recreate | 1.9 | the game |
| 70 | Walk Tuttorial | 0.0 | (still here) |

## GAMESTAGES coverage: 69 of 140 states seen

Not seen this run: `Init - Stage1`, `Game Over`, `Mini Stuffs`, `Whack 6`, `Whack 7`, `Just Wait`, `fairy reward`, `recreate`, `wait`, `Smoke Wait`, `Smoke C Wait`, `LR - Chaos`, `SmokeC Wait`, `BR_Chaos`, `Smoke Chaos`, `Jenga Tower 2`, `Prepare_Whack_6`, `Prepare_Whack_7`, `Clean for Path 1`, `Path 1 ON`, `Re-Create Stuffs Hodler`, `Tween PlayGroundZ`, `Destroy PlayGroundZ`, `Enemy 4 - Get the Seed`, `CP Bedroom`, `CP LivingRoom`, `CP Rooftop`, `CP Boss`, `CP Boss Lid`, `Checkpoint?`, `Resume?`, `Door Shortcut`, `CP 2.5 - BR`, `CP Scale LR`, `CP Scale LR Size`, `Smoke Wait 3`, `Mini Stuffs Chaos`, `Mini Pumpkins`, `BR_Pumpkins`, `SmokeP Wait 2`, `Rooftop_ON PG`, `Clean for Path 2`, `Path 2 Holder`, `Path 2 ON`, `Demo End`, `Demo Store`, `Demo?`, `Demo? Door`, `Demo? Path 1`, `Demo? Path 2`, `Gate 3 Pick`, `Tween PlayGroundZ To Boss`, `Destroy PlayGroundZ To Boss`, `Boss PG`, `Clean for Path 3`, `Demo? Path 3`, `Path 3 Holder`, `Path 3 ON`, `Bonus Round LR`, `Rest Stop`, `Bonus Left BR`, `Bonus Left PR`, `Run Mini Stuffs`, `Run Mini Stuffs Chaos`, `Run BR_Stuffs`, `Run BR_Chaos`, `Run BR_Pumpkins`, `Run LR - Stuffs`, `Run LR - Chaos`, `Run Jenga Tower`, `Run Jenga Tower 2`.

## Console: 4 different warnings/errors

- 1 x Warning: Couldn't create a Convex Mesh from source mesh, within the maximum polygons limit (256). The partial hull will be used. Consider simplifying your mesh. Source mesh name: pumpkin_0 (first in Stage 1 - The Start | )
- 1 x Warning: Couldn't create a Convex Mesh from source mesh, within the maximum polygons limit (256). The partial hull will be used. Consider simplifying your mesh. Source mesh name: pumpkin_ev (first in MiniBR_MagicTable | )
- 1 x Warning: Couldn't create a Convex Mesh from source mesh, within the maximum polygons limit (256). The partial hull will be used. Consider simplifying your mesh. Source mesh name: Skull_3 (first in BR_Stuffs | )
- 1 x Warning: Couldn't create a Convex Mesh from source mesh, within the maximum polygons limit (256). The partial hull will be used. Consider simplifying your mesh. Source mesh name: pumpkin_mu (first in LR - Stuffs | )
