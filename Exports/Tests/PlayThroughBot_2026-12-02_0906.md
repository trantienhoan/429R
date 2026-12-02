# Play-through bot, 2026-12-02 09:19

**Result:** the main game and gates 1-3 played. 12.9 real minutes, 21 stage changes, 5 rooms checked.

Bot: walked 680 m, 5 teleports (stuck), 0 touches, 178 punches, 0 hats lifted, **9 shortcuts**. Saves/_test_bot deleted.

## Main game and gates

- **Main game:** skipped (Start (Gates Only)).
- **Gate 1:** reached the rooftop ('Rooftop_ON PG') 6.8 min after 'Clean for Path 1' (3 shortcuts).
- **Gate 2:** reached the rooftop ('Rooftop_ON PG') 4.1 min after 'Clean for Path 2' (2 shortcuts).
- **Gate 3:** reached the rooftop ('Rooftop_ON PG') 1.6 min after 'Clean for Path 3' (3 shortcuts).

Pictures: 30 in `Exports/Tests\PlayThroughBot_2026-12-02_0906` (numbered in order, named by stage).

## Rooms: what each room made that was still there after its clean-up stage

- **Room 1** (`Clean for Path 1` ... cleaned by `Clean for Path 1`, next `Re-Create Stuffs Hodler`): clean.
- **Room 2** (`Re-Create Stuffs Hodler` ... cleaned by `clean all`, next `Restart Loop`): clean.
- **Room 3** (`Restart Loop` ... cleaned by `Clean for Path 2`, next `Path 2 Holder`): 1 things it made are still here:
  - 1 x CurrentlySpawnedStuffs (under -LevelManger), first seen in `clean all`
- **Room 4** (`Path 2 Holder` ... cleaned by `clean all`, next `Restart Loop`): 4 things it made are still here:
  - 1 x Bowling_Arena (under Gate Boss Finale), first seen in `Path 2 ON`
  - 1 x Hit_Blast (under scene root), first seen in `Path 2 ON`
  - 1 x Gate Boss Finale (under scene root), first seen in `Path 2 ON`
  - 1 x Bowling_Arena Line (under scene root), first seen in `Path 2 ON`
- **Room 5** (`Restart Loop` ... cleaned by `Clean for Path 3`, next `Path 3 Holder`): 2 things it made are still here:
  - 2 x CurrentlySpawnedStuffs (under -LevelManger), first seen in `clean all`

## At the end: things the run made at the scene's top (outside CurrentlySpawnedStuffs: no clean-up removes them)

- 1 x Hit_Blast (first seen in `Path 3 ON`)

## Stages in order

| # | Stage | Seconds | Moved on by |
|---|---|---|---|
| 1 | Clean for Path 1 | 0.5 | the game |
| 2 | Re-Create Stuffs Hodler | 0.5 | the game |
| 3 | Path 1 ON | 99.8 | SHORTCUT: killed the enemies left |
| 4 | Tween PlayGroundZ | 5.0 | the game |
| 5 | Rooftop_ON PG | 0.1 | the game |
| 6 | clean all | 4.2 | the game |
| 7 | Restart Loop | 1.3 | the game |
| 8 | Recreate | 1.9 | the game |
| 9 | Walk Tuttorial | 0.1 | the game |
| 10 | Clean for Path 2 | 0.5 | the game |
| 11 | Path 2 Holder | 0.5 | the game |
| 12 | Path 2 ON | 96.2 | SHORTCUT (gate 2): Bowling: Win This Round |
| 13 | Rooftop_ON PG | 0.1 | bot: punched Pumpkin_Ball_Boss_Bowling |
| 14 | clean all | 4.2 | the game |
| 15 | Restart Loop | 1.3 | the game |
| 16 | Recreate | 2.0 | the game |
| 17 | Walk Tuttorial | 0.1 | the game |
| 18 | Clean for Path 3 | 0.5 | the game |
| 19 | Path 3 Holder | 0.5 | the game |
| 20 | Path 3 ON | 27.3 | SHORTCUT (gate 3): Ball Valley: Test: Pocket All Balls (0) + Break The Black Pumpkin |
| 21 | Rooftop_ON PG | 0.0 | (still here) |

## GAMESTAGES coverage: 15 of 122 states seen

Not seen this run: `Init - Stage1`, `2.5 - BR`, `3 - LivingRoom`, `Enemy2 - Wait`, `Wait For the Punch`, `Smoke Wait 2`, `Enemy1 - Wait`, `Game Over`, `Stage 1 - The Start`, `LR - Stuffs`, `Clean Enemy 2`, `2 - The BR`, `Mini Stuffs`, `Mini Enemy`, `Clean Mini`, `Send death`, `Whack 6`, `Clean Enemy 1`, `Whack 7`, `Just Wait`, `Jenga Tower`, `Clean Enemy 3`, `BOSS`, `fairy reward`, `recreate`, `wait`, `BRM_COME`, `Move to Fairy`, `Smoke Wait`, `BR_Stuffs`, `Smoke C Wait`, `Rooftop_ON`, `Scale LR`, `Smoke Stuffs`, `Magic_Table`, `LR - Chaos`, `Smoke S Wait`, `BR_Mini_GO`, `BR_GO`, `LR_GO`, `LR GO 4`, `Pumpkin_5`, `BR_Magic_Table`, `SmokeC Wait`, `BR_Chaos`, `Enemy 3 Stuffs`, `Pumpkin_7`, `Smoke Chaos`, `Jenga Tower 2`, `Thank For Playing`, `Clean Stage 1`, `Prepare_Whack_6`, `Prepare_Whack_7`, `Damage The Lid`, `clean it`, `Destroy PlayGroundZ`, `Enemy 4 - Get the Seed`, `CP Bedroom`, `CP LivingRoom`, `CP Rooftop`, `CP Boss`, `CP Boss Lid`, `Checkpoint?`, `Resume?`, `Door Shortcut`, `CP 2.5 - BR`, `CP Scale LR`, `CP Scale LR Size`, `Bonus Round BR`, `Bonus Round PR`, `MiniBR_MagicTable`, `Smoke Wait 3`, `Mini Stuffs Chaos`, `Mini Pumpkins`, `Smoke P Wait`, `BR_Pumpkins`, `SmokeP Wait 2`, `Demo End`, `Demo Store`, `Demo?`, `Demo? Door`, `Demo? Path 1`, `Demo? Path 2`, `Gate 3 Pick`, `Tween PlayGroundZ To Boss`, `Destroy PlayGroundZ To Boss`, `Boss PG`, `Demo? Path 3`, `Boss Escape Mini`, `Boss Escape BR`, `Boss Escape LR`, `Boss Escape Jenga`, `Green Path - Start`, `Green Path - Storage`, `Green Path - Bedroom`, `Green Path - Living Room`, `Green Path - Playroom`, `Green Path Out - Start`, `Green Path Arrive - Start`, `Green Path Out - Storage`, `Green Path Arrive - Storage`, `Green Path Out - Bedroom`, `Green Path Arrive - Bedroom`, `Green Path Out - Living Room`, `Green Path Arrive - Living Room`, `Green Path Out - Playroom`, `Green Path Arrive - Playroom`.

## Console: 0 different warnings/errors

