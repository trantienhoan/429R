# Play-through bot, 2026-12-23 10:41

**Result:** FAILED: stuck in 'BOSS' for 720 s, no shortcut used. 34.6 real minutes, 64 stage changes, 6 rooms checked.

Bot: walked 1600 m, 1 teleports (stuck), 0 touches, 2459 punches, 5 hats lifted, **0 shortcuts**. Saves/_test_bot deleted.

## Main game and gates

- (nothing finished)
- Acceptance run: no shortcuts outside a gate's own yard; bonus offers: play. A FAILED result above = stuck there.
- board 'BONUS ROUND!' (You beat every bug before the seed. Nothing hunts you here. Lower your arms.): play/take/heal/rest -> play
- board 'REST STOP' (Nothing hunts you here. Lower your arms.): heal/rest/go -> go
- board 'BONUS ROUND!' (You beat every bug before the seed. Play, or take the small prize?): play/take -> play
- board 'THE LAST SEED' (6 seed pieces. The tree will have 414 health (120%). Pick your weapons. Take your time.): plant/rest -> plant

Pictures: 75 in `Exports/Tests\PlayThroughBot_2026-12-23_1007` (numbered in order, named by stage).

## Player damage (god mode on; the bot never dodges or blocks)

Punches: a player's (1, every third one 2). Hurt 49082 in all, healed 8. A 120-health player taking the same: **244 downs** (in `Mini Enemy`, `Mini Enemy`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Enemy1 - Wait`, `Magic_Table`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Enemy2 - Wait`, `Bonus Round LR`, `Bonus Round LR`, `Jenga Tower`, `Boss Escape Jenga`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `Enemy 3 Stuffs`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`, `BOSS`).

- 42311 in `BOSS`
- 2617 in `Enemy 3 Stuffs`
- 2346 in `Enemy1 - Wait`
- 966 in `Enemy2 - Wait`
- 295 in `Mini Enemy`
- 251 in `Bonus Round LR`
- 175 in `Jenga Tower`
- 62 in `Boss Escape Jenga`
- 22 in `Magic_Table`
- 22 in `Wait For the Punch`
- 15 in `Clean Enemy 3`

## Rooms: what each room made that was still there after its clean-up stage

- **Room 1** (`Walk Tuttorial` ... cleaned by `Clean Stage 1`, next `2 - The BR`): 10 things it made are still here:
  - 1 x Green_Path_Run (under scene root), first seen in `Green Path - Start`
  - 1 x Green_Path (under scene root), first seen in `Green Path Out - Start`
  - 1 x Green_Path_Dark (under scene root), first seen in `Green Path Out - Start`
  - 1 x Story_Seed_Voice (under scene root), first seen in `Green Path - Start`
  - 1 x Green_Hallway (under scene root), first seen in `Green Path Out - Start`
  - 1 x Glove Shape (under Fist (Right Controller)), first seen in `Stage 1 - The Start`
  - 1 x Glove Shape (under Fist (Left Controller)), first seen in `Stage 1 - The Start`
  - (kept on purpose: 3 candies / room kits going on to the next room)
- **Room 2** (`2 - The BR` ... cleaned by `Clean Mini`, next `Green Path Out - Storage`): 3 things it made are still here:
  - 1 x Pumpkin_On_Tree (under CurrentlySpawnedStuffs), first seen in `Mini Enemy`
  - (kept on purpose: 2 candies / room kits going on to the next room)
- **Room 3** (`Green Path Out - Storage` ... cleaned by `Clean Enemy 1`, next `Green Path Out - Bedroom`): clean.
- **Room 4** (`Green Path Out - Bedroom` ... cleaned by `Clean Enemy 2`, next `Green Path Out - Living Room`): 3 things it made are still here:
  - 1 x Unlock Card (under scene root), first seen in `Enemy2 - Wait`
  - (kept on purpose: 2 candies / room kits going on to the next room)
- **Room 5** (`Green Path Out - Living Room` ... cleaned by `Clean Enemy 3`, next `Green Path Out - Playroom`): 6 things it made are still here:
  - 2 x Block_Gate_Pack (under CurrentlySpawnedStuffs), first seen in `Jenga Tower`
  - 2 x Block_Gate_Pack_2 (under CurrentlySpawnedStuffs), first seen in `Jenga Tower`
  - 1 x Lair_Jar_Huddle (under CurrentlySpawnedStuffs), first seen in `Jenga Tower`
  - 1 x Story_Cold (under Story_Laugh_Chill), first seen in `Jenga Tower`
- **Room 6** (`Green Path Out - Playroom` ... cleaned by `clean it`, next `BOSS`): 70 things it made are still here (2 of them enemies still alive):
  - 10 x Bedroom_Candy_Basket_P (under CurrentlySpawnedStuffs), first seen in `Rooftop Rest`
  - 8 x Pumpkin_On_Tree (under CurrentlySpawnedStuffs), first seen in `Wait For the Punch`
  - 3 x Wood_Box (under scene root), first seen in `Rooftop Rest`
  - 2 x Wood_Box_Weapon_Main (under CurrentlySpawnedStuffs), first seen in `Rooftop Rest`
  - 2 x Pumpkin_Boss (under CurrentlySpawnedStuffs), first seen in `Wait For the Punch`
  - 2 x Spider_Tree (under CurrentlySpawnedStuffs), first seen in `Wait For the Punch`
  - 1 x Stone_Pumpkin_Gate.000_Drop (under CurrentlySpawnedStuffs), first seen in `Wait For the Punch`
  - 1 x Livingroom_pumpkin_music_player_JACK_ (under CurrentlySpawnedStuffs), first seen in `Rooftop Rest`
  - 1 x Round_Gate.000_Drop (under CurrentlySpawnedStuffs), first seen in `Wait For the Punch`
  - 1 x Fat_Pumpkin_Enemy (under CurrentlySpawnedStuffs), first seen in `Wait For the Punch`
  - 1 x Weapon_Frying_Pan (under CurrentlySpawnedStuffs), first seen in `Rooftop Rest`
  - 1 x Boong_Gun (under CurrentlySpawnedStuffs), first seen in `Rooftop Rest`
  - (kept on purpose: 37 candies / room kits going on to the next room)

## At the end: things the run made at the scene's top (outside CurrentlySpawnedStuffs: no clean-up removes them)

- 1 x Snow_Vomit_Stream (first seen in `clean it`)
- 1 x Story_Seed_Voice (first seen in `Green Path - Start`)
- 1 x Snow_Vomit_Cloud (first seen in `clean it`)
- 1 x Boss Fight Sky (first seen in `BOSS`)
- 1 x Boss Fight Moon (first seen in `BOSS`)
- 1 x Boss Fight Sky Ground (first seen in `BOSS`)

## Stages in order

| # | Stage | Seconds | Moved on by |
|---|---|---|---|
| 1 | Walk Tuttorial | 1.1 | the game |
| 2 | Move to Fairy | 5.4 | the game |
| 3 | Send death | 0.1 | the game |
| 4 | Stage 1 - The Start | 22.2 | the game |
| 5 | Green Path - Start | 0.2 | the game |
| 6 | Green Path Out - Start | 21.2 | the game |
| 7 | Clean Stage 1 | 3.0 | the game |
| 8 | 2 - The BR | 0.5 | the game |
| 9 | BRM_COME | 2.5 | the game |
| 10 | Green Path Arrive - Start | 4.0 | the game |
| 11 | MiniBR_MagicTable | 9.3 | bot: lifted Hat_Green |
| 12 | Smoke Wait | 0.2 | bot: lifted Hat_Green |
| 13 | Mini Stuffs | 3.0 | the game |
| 14 | Boss Escape Mini | 2.8 | the game |
| 15 | Mini Enemy | 96.3 | bot: opened Treasure_Chest_and_Seed_Shield |
| 16 | Green Path - Storage | 0.0 | bot: opened Treasure_Chest_and_Seed_Shield |
| 17 | Clean Mini | 3.0 | the game |
| 18 | Green Path Out - Storage | 12.0 | the game |
| 19 | BR_Mini_GO | 1.0 | the game |
| 20 | 2.5 - BR | 4.2 | the game |
| 21 | Green Path Arrive - Storage | 3.7 | the game |
| 22 | Pumpkin_5 | 7.7 | the game |
| 23 | BR_Magic_Table | 10.1 | bot: lifted Hat_Blue |
| 24 | SmokeP Wait 2 | 0.2 | bot: lifted Hat_Blue |
| 25 | BR_Pumpkins | 22.7 | bot: punched Pumpkin_2 |
| 26 | Boss Escape BR | 2.7 | bot: punched Pumpkin_2 |
| 27 | Enemy1 - Wait | 161.2 | bot: opened Treasure_Chest_and_Seed_Head |
| 28 | Green Path - Bedroom | 0.0 | bot: opened Treasure_Chest_and_Seed_Head |
| 29 | Clean Enemy 1 | 3.0 | the game |
| 30 | Green Path Out - Bedroom | 11.5 | the game |
| 31 | BR_GO | 2.0 | the game |
| 32 | Green Path Arrive - Bedroom | 4.5 | the game |
| 33 | Bonus Round BR | 25.1 | the game |
| 34 | Rest Stop | 2.0 | bot: answered go |
| 35 | 3 - LivingRoom | 7.3 | the game |
| 36 | Magic_Table | 15.9 | bot: lifted Hat_Green |
| 37 | Smoke S Wait | 0.3 | bot: lifted Hat_Green |
| 38 | LR - Stuffs | 5.2 | bot: punched Pumpkin_4 |
| 39 | Boss Escape LR | 2.2 | bot: punched Pumpkin_4 |
| 40 | Enemy2 - Wait | 166.3 | bot: punched Spider_Small |
| 41 | Green Path - Living Room | 0.0 | bot: punched Spider_Small |
| 42 | Clean Enemy 2 | 3.0 | the game |
| 43 | Green Path Out - Living Room | 12.0 | the game |
| 44 | LR_GO | 2.0 | the game |
| 45 | Scale LR | 4.2 | the game |
| 46 | Green Path Arrive - Living Room | 3.6 | the game |
| 47 | Bonus Round LR | 174.0 | the game |
| 48 | Pumpkin_7 | 3.2 | bot: punched Spider_Small |
| 49 | Smoke Stuffs | 0.2 | bot: punched Spider_Small |
| 50 | Jenga Tower | 77.4 | bot: punched Pumpkin_6 |
| 51 | Boss Escape Jenga | 1.5 | bot: punched Pumpkin_6 |
| 52 | Enemy 3 Stuffs | 178.5 | bot: opened Treasure_Chest_and_Seed_Boot |
| 53 | Green Path - Playroom | 0.0 | bot: opened Treasure_Chest_and_Seed_Boot |
| 54 | Clean Enemy 3 | 3.0 | the game |
| 55 | Green Path Out - Playroom | 16.3 | the game |
| 56 | LR GO 4 | 1.0 | the game |
| 57 | Green Path Arrive - Playroom | 5.7 | the game |
| 58 | Bonus Round PR | 70.9 | the game |
| 59 | Rooftop_ON | 2.1 | the game |
| 60 | Rooftop Rest | 7.3 | bot: answered plant |
| 61 | Damage The Lid | 4.0 | the game |
| 62 | Wait For the Punch | 127.8 | the game |
| 63 | clean it | 0.4 | the game |
| 64 | BOSS | 720.0 | (still here) |

## GAMESTAGES coverage: 64 of 127 states seen

Not seen this run: `Init - Stage1`, `Smoke Wait 2`, `Game Over`, `Recreate`, `Restart Loop`, `Whack 6`, `Whack 7`, `Just Wait`, `fairy reward`, `clean all`, `recreate`, `wait`, `BR_Stuffs`, `Smoke C Wait`, `LR - Chaos`, `SmokeC Wait`, `BR_Chaos`, `Smoke Chaos`, `Jenga Tower 2`, `Thank For Playing`, `Prepare_Whack_6`, `Prepare_Whack_7`, `Clean for Path 1`, `Path 1 ON`, `Re-Create Stuffs Hodler`, `Tween PlayGroundZ`, `Destroy PlayGroundZ`, `Enemy 4 - Get the Seed`, `CP Bedroom`, `CP LivingRoom`, `CP Rooftop`, `CP Boss`, `CP Boss Lid`, `Checkpoint?`, `Resume?`, `Door Shortcut`, `CP 2.5 - BR`, `CP Scale LR`, `CP Scale LR Size`, `Smoke Wait 3`, `Mini Stuffs Chaos`, `Mini Pumpkins`, `Smoke P Wait`, `Rooftop_ON PG`, `Clean for Path 2`, `Path 2 Holder`, `Path 2 ON`, `Demo End`, `Demo Store`, `Demo?`, `Demo? Door`, `Demo? Path 1`, `Demo? Path 2`, `Gate 3 Pick`, `Tween PlayGroundZ To Boss`, `Destroy PlayGroundZ To Boss`, `Boss PG`, `Clean for Path 3`, `Demo? Path 3`, `Path 3 Holder`, `Path 3 ON`, `Bonus Left BR`, `Bonus Left PR`.

## Console: 4 different warnings/errors

- 1 x Warning: Couldn't create a Convex Mesh from source mesh, within the maximum polygons limit (256). The partial hull will be used. Consider simplifying your mesh. Source mesh name: pumpkin_0 (first in Stage 1 - The Start | )
- 1 x Warning: Couldn't create a Convex Mesh from source mesh, within the maximum polygons limit (256). The partial hull will be used. Consider simplifying your mesh. Source mesh name: pumpkin_ev (first in BR_Magic_Table | )
- 1 x Warning: Couldn't create a Convex Mesh from source mesh, within the maximum polygons limit (256). The partial hull will be used. Consider simplifying your mesh. Source mesh name: pumpkin_mu (first in LR - Stuffs | )
- 1 x Warning: Couldn't create a Convex Mesh from source mesh, within the maximum polygons limit (256). The partial hull will be used. Consider simplifying your mesh. Source mesh name: Skull_3 (first in LR - Stuffs | )
