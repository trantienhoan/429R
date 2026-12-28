# Play-through bot, 2026-12-26 12:47

**Result:** FAILED: stuck in 'BOSS' for 720 s, no shortcut used. 31.5 real minutes, 65 stage changes, 6 rooms checked.

Bot: walked 1966 m, 0 teleports (stuck), 0 touches, 1545 punches, 3 hats lifted, **0 shortcuts**. Saves/_test_bot deleted.

## Main game and gates

- (nothing finished)
- Acceptance run: no shortcuts outside a gate's own yard; bonus offers: take. A FAILED result above = stuck there.
- board 'PICK A MAGIC CANDY' (Both hands <voffset=0.22em><b>.</b></voffset> Until this run ends): push/bubble/freeze -> push
- board 'PICK A MAGIC CANDY' (Both hands <voffset=0.22em><b>.</b></voffset> Until this run ends): freeze/bubble/chain -> freeze
- board 'BONUS ROUND!' (You beat every bug before the seed. Play, or take the small prize?): play/take -> take
- board 'PICK A MAGIC CANDY' (Both hands <voffset=0.22em><b>.</b></voffset> Until this run ends): chain/magnet/heal -> chain
- board 'BONUS ROUND!' (You beat every bug before the seed. Play, or take the small prize?): play/take -> take
- board 'THE LAST SEED' (6 seed pieces - Tree HP 414 (120%) Plant to start the defense.): plant -> plant

Pictures: 71 in `Exports/Tests\PlayThroughBot_2026-12-26_1216` (numbered in order, named by stage).

## Player damage (god mode on; the bot never dodges or blocks)

Punches: a player's (1, every third one 2). Hurt 16820 in all, healed 6. A 120-health player taking the same: **108 downs** (in `Mini Enemy`, `Mini Enemy`, `BR_Magic_Table`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Jenga Tower 2`, `Jenga Tower 2`, `Jenga Tower 2`, `Jenga Tower 2`, `Jenga Tower 2`, `Jenga Tower 2`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`).

- 6756 in `BOSS`
- 3412 in `Enemy 3 Stuffs`
- 3102 in `Enemy2 - Wait`
- 2187 in `Enemy1 - Wait`
- 871 in `Jenga Tower 2`
- 329 in `Mini Enemy`
- 54 in `Boss Escape Jenga`
- 50 in `Wait For the Punch`
- 41 in `BR_Magic_Table`
- 18 in `Magic_Table`

## Rooms: what each room made that was still there after its clean-up stage

- **Room 1** (`Walk Tuttorial` ... cleaned by `Clean Stage 1`, next `2 - The BR`): 10 things it made are still here:
  - 1 x Green_Path (under scene root), first seen in `Green Path Out - Start`
  - 1 x Story_Seed_Voice (under scene root), first seen in `Green Path Out - Start`
  - 1 x Green_Hallway (under scene root), first seen in `Green Path Out - Start`
  - 1 x Glove Shape (under Fist (Left Controller)), first seen in `Stage 1 - The Start`
  - 1 x Glove Shape (under Fist (Right Controller)), first seen in `Stage 1 - The Start`
  - 1 x Green_Path_Run (under scene root), first seen in `Green Path Out - Start`
  - 1 x Green_Path_Dark (under scene root), first seen in `Green Path Out - Start`
  - (kept on purpose: 3 candies / room kits going on to the next room)
- **Room 2** (`2 - The BR` ... cleaned by `Clean Mini`, next `Green Path Out - Storage`): 16 things it made are still here:
  - (kept on purpose: 16 candies / room kits going on to the next room)
- **Room 3** (`Green Path Out - Storage` ... cleaned by `Clean Enemy 1`, next `Green Path Out - Bedroom`): 2 things it made are still here:
  - 1 x Lair_Jar_Huddle (under CurrentlySpawnedStuffs), first seen in `Run BR_Stuffs`
  - (kept on purpose: 1 candies / room kits going on to the next room)
- **Room 4** (`Green Path Out - Bedroom` ... cleaned by `Clean Enemy 2`, next `Green Path Out - Living Room`): 14 things it made are still here:
  - 4 x Book_drop (under CurrentlySpawnedStuffs), first seen in `Enemy2 - Wait`
  - 3 x Empty_Bottle_2_Drop (under CurrentlySpawnedStuffs), first seen in `Enemy2 - Wait`
  - 3 x Empty_Bottle_3_Drop (under CurrentlySpawnedStuffs), first seen in `Enemy2 - Wait`
  - 2 x Pumpkin_On_Tree (under CurrentlySpawnedStuffs), first seen in `Enemy2 - Wait`
  - 1 x Lair_Jar_Huddle (under CurrentlySpawnedStuffs), first seen in `Run LR - Stuffs`
  - (kept on purpose: 1 candies / room kits going on to the next room)
- **Room 5** (`Green Path Out - Living Room` ... cleaned by `Clean Enemy 3`, next `Green Path Out - Playroom`): 8 things it made are still here:
  - 2 x Block_Gate_Pack_2 (under CurrentlySpawnedStuffs), first seen in `Jenga Tower 2`
  - 1 x Story_Cold (under Story_Laugh_Chill), first seen in `Jenga Tower 2`
  - 1 x Chain Bolt (under Adventure Flow), first seen in `Pumpkin_7`
  - 1 x Jenga_Block Chaos (under CurrentlySpawnedStuffs), first seen in `Jenga Tower 2`
  - (kept on purpose: 3 candies / room kits going on to the next room)
- **Room 6** (`Green Path Out - Playroom` ... cleaned by `clean it`, next `BOSS`): 59 things it made are still here:
  - 2 x Pumpkin_Boss (under CurrentlySpawnedStuffs), first seen in `Wait For the Punch`
  - 1 x Rooftop_Gate_Metal_Drop (under CurrentlySpawnedStuffs), first seen in `Wait For the Punch`
  - 1 x Fat_Pumpkin_Enemy (under CurrentlySpawnedStuffs), first seen in `Wait For the Punch`
  - (kept on purpose: 55 candies / room kits going on to the next room)

## At the end: things the run made at the scene's top (outside CurrentlySpawnedStuffs: no clean-up removes them)

- 1 x Story_Seed_Voice (first seen in `Green Path Out - Start`)
- 1 x Snow_Vomit_Stream (first seen in `clean it`)
- 7 x Wood_Box (first seen in `BOSS`)
- 1 x Boss Fight Moon (first seen in `BOSS`)
- 1 x Snow_Vomit_Cloud (first seen in `clean it`)
- 1 x Boss Fight Sky (first seen in `BOSS`)
- 1 x Boss Fight Sky Ground (first seen in `BOSS`)

## Stages in order

| # | Stage | Seconds | Moved on by |
|---|---|---|---|
| 1 | Walk Tuttorial | 1.2 | the game |
| 2 | Move to Fairy | 5.2 | the game |
| 3 | Send death | 0.1 | the game |
| 4 | Stage 1 - The Start | 22.0 | bot: opened Treasure_Chest_and_Seed_Bracer |
| 5 | Green Path - Start | 0.1 | bot: opened Treasure_Chest_and_Seed_Bracer |
| 6 | Green Path Out - Start | 14.6 | the game |
| 7 | Clean Stage 1 | 3.0 | the game |
| 8 | 2 - The BR | 0.5 | the game |
| 9 | BRM_COME | 2.5 | the game |
| 10 | Green Path Arrive - Start | 3.6 | the game |
| 11 | MiniBR_MagicTable | 10.1 | bot: lifted Hat_Green |
| 12 | Smoke P Wait | 0.2 | bot: lifted Hat_Green |
| 13 | Mini Pumpkins | 17.0 | bot: punched Pumpkin_1 |
| 14 | Boss Escape Mini | 2.6 | bot: punched Pumpkin_1 |
| 15 | Mini Enemy | 58.6 | bot: punched Spider_Small |
| 16 | Green Path - Storage | 0.0 | bot: punched Spider_Small |
| 17 | Clean Mini | 3.0 | the game |
| 18 | Green Path Out - Storage | 11.0 | the game |
| 19 | BR_Mini_GO | 1.0 | the game |
| 20 | 2.5 - BR | 4.2 | the game |
| 21 | Green Path Arrive - Storage | 3.6 | the game |
| 22 | Magic Candy 1 | 2.0 | bot: answered push |
| 23 | Pumpkin_5 | 4.1 | the game |
| 24 | BR_Magic_Table | 21.9 | bot: lifted Hat_Green |
| 25 | Smoke Wait 2 | 0.2 | bot: lifted Hat_Green |
| 26 | Run BR_Stuffs | 14.8 | bot: punched Pumpkin_2 |
| 27 | Boss Escape BR | 1.5 | bot: punched Pumpkin_2 |
| 28 | Enemy1 - Wait | 131.9 | bot: punched Spider_Small |
| 29 | Green Path - Bedroom | 0.0 | bot: punched Spider_Small |
| 30 | Clean Enemy 1 | 3.0 | the game |
| 31 | Green Path Out - Bedroom | 10.7 | the game |
| 32 | BR_GO | 2.0 | the game |
| 33 | Green Path Arrive - Bedroom | 4.1 | the game |
| 34 | Magic Candy 2 | 2.0 | bot: answered freeze |
| 35 | 3 - LivingRoom | 7.1 | the game |
| 36 | Magic_Table | 18.7 | bot: lifted Hat_Green |
| 37 | Smoke S Wait | 0.3 | bot: lifted Hat_Green |
| 38 | Run LR - Stuffs | 22.2 | bot: punched Pumpkin_4 |
| 39 | Boss Escape LR | 1.5 | bot: punched Pumpkin_4 |
| 40 | Enemy2 - Wait | 210.2 | bot: opened Treasure_Chest_and_Seed_Chest |
| 41 | Green Path - Living Room | 0.0 | bot: opened Treasure_Chest_and_Seed_Chest |
| 42 | Clean Enemy 2 | 3.0 | the game |
| 43 | Green Path Out - Living Room | 10.7 | the game |
| 44 | LR_GO | 2.0 | the game |
| 45 | Scale LR | 4.2 | the game |
| 46 | Green Path Arrive - Living Room | 3.6 | the game |
| 47 | Bonus Round LR | 2.0 | bot: answered take |
| 48 | Magic Candy 3 | 1.0 | bot: answered chain |
| 49 | Pumpkin_7 | 7.9 | bot: punched Spider_Small |
| 50 | Smoke Chaos | 0.2 | bot: punched Spider_Small |
| 51 | Jenga Tower 2 | 130.4 | bot: punched Pumpkin_6_Chaos |
| 52 | Boss Escape Jenga | 1.5 | bot: punched Pumpkin_6_Chaos |
| 53 | Enemy 3 Stuffs | 209.6 | bot: opened Treasure_Chest_and_Seed_Boot |
| 54 | Green Path - Playroom | 0.0 | bot: opened Treasure_Chest_and_Seed_Boot |
| 55 | Clean Enemy 3 | 3.0 | the game |
| 56 | Green Path Out - Playroom | 14.4 | the game |
| 57 | LR GO 4 | 1.0 | the game |
| 58 | Green Path Arrive - Playroom | 5.1 | the game |
| 59 | Bonus Round PR | 2.0 | bot: answered take |
| 60 | Rooftop_ON | 2.1 | bot: answered take |
| 61 | Rooftop Rest | 6.3 | bot: answered plant |
| 62 | Damage The Lid | 4.0 | the game |
| 63 | Wait For the Punch | 127.6 | bot: punched Spider_Tree |
| 64 | clean it | 0.4 | bot: punched Spider_Tree |
| 65 | BOSS | 720.0 | (still here) |

## GAMESTAGES coverage: 65 of 140 states seen

Not seen this run: `Init - Stage1`, `Game Over`, `LR - Stuffs`, `Recreate`, `Mini Stuffs`, `Restart Loop`, `Whack 6`, `Whack 7`, `Just Wait`, `Jenga Tower`, `fairy reward`, `clean all`, `recreate`, `wait`, `Smoke Wait`, `BR_Stuffs`, `Smoke C Wait`, `Smoke Stuffs`, `LR - Chaos`, `SmokeC Wait`, `BR_Chaos`, `Thank For Playing`, `Prepare_Whack_6`, `Prepare_Whack_7`, `Clean for Path 1`, `Path 1 ON`, `Re-Create Stuffs Hodler`, `Tween PlayGroundZ`, `Destroy PlayGroundZ`, `Enemy 4 - Get the Seed`, `CP Bedroom`, `CP LivingRoom`, `CP Rooftop`, `CP Boss`, `CP Boss Lid`, `Checkpoint?`, `Resume?`, `Door Shortcut`, `CP 2.5 - BR`, `CP Scale LR`, `CP Scale LR Size`, `Bonus Round BR`, `Smoke Wait 3`, `Mini Stuffs Chaos`, `BR_Pumpkins`, `SmokeP Wait 2`, `Rooftop_ON PG`, `Clean for Path 2`, `Path 2 Holder`, `Path 2 ON`, `Demo End`, `Demo Store`, `Demo?`, `Demo? Door`, `Demo? Path 1`, `Demo? Path 2`, `Gate 3 Pick`, `Tween PlayGroundZ To Boss`, `Destroy PlayGroundZ To Boss`, `Boss PG`, `Clean for Path 3`, `Demo? Path 3`, `Path 3 Holder`, `Path 3 ON`, `Rest Stop`, `Bonus Left BR`, `Bonus Left PR`, `Run Mini Stuffs`, `Run Mini Stuffs Chaos`, `Run Mini Pumpkins`, `Run BR_Chaos`, `Run BR_Pumpkins`, `Run LR - Chaos`, `Run Jenga Tower`, `Run Jenga Tower 2`.

## Console: 5 different warnings/errors

- 46 x Warning: Couldn't create a Convex Mesh from source mesh, within the maximum polygons limit (256). The partial hull will be used. Consider simplifying your mesh. Source mesh name: pumpkin_ev (first in MiniBR_MagicTable | )
- 24 x Warning: Couldn't create a Convex Mesh from source mesh, within the maximum polygons limit (256). The partial hull will be used. Consider simplifying your mesh. Source mesh name: Skull_3 (first in Run LR - Stuffs | )
- 4 x Warning: Couldn't create a Convex Mesh from source mesh, within the maximum polygons limit (256). The partial hull will be used. Consider simplifying your mesh. Source mesh name: pumpkin_mu (first in Jenga Tower 2 | )
- 1 x Warning: Couldn't create a Convex Mesh from source mesh, within the maximum polygons limit (256). The partial hull will be used. Consider simplifying your mesh. Source mesh name: pumpkin_0 (first in Stage 1 - The Start | )
- 1 x Warning: Can not play a disabled audio source (first in Enemy2 - Wait | )
