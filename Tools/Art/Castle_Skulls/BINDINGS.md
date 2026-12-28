# Castle Skulls: what is bound where

Written for the Unity side. The same list is in `CastleSkullMenu.cs` (`Rows()`); all 88 rows were held against `unity_skulls.json` and match.

## Where the files go

| File here | Goes to |
|---|---|
| Castle_Skulls.fbx | Assets/Models/Castle_Skulls/Castle_Skulls.fbx (default import settings, like Castle_Barrels.fbx) |
| Castle_Skulls.png, Castle_Skulls_Glow.png | Assets/M_Textures/Castle_Skulls/ (the menu sets mipmaps, 512, aniso 2, Android ASTC 6x6) |
| CastleSkullMenu.cs | Assets/Scripts/Rooms/Editor/ |
| (made by the menu) | Assets/Materials/Castle_Skulls/Castle_Skulls_Mat.mat, Tools/Art/Castle_Skulls/old_looks.json |

## Expected bounds in Unity

The menu refuses to run if a mesh is more than 4 mm off these (wrong axis or scale on import).

| Mesh | Triangles old -> new | min | max | Slots |
|---|---|---|---|---|
| Castle_Skull_Stuffs | 1084 -> 574 | -.1175, -.0454, -.1340 | .1450, .2066, .1340 | 1 |
| Castle_Skull_Chaos | 1084 -> 568 | -.1175, -.0454, -.1340 | .1450, .2066, .1340 | 1 |
| Castle_Skull_Chip | 1056 -> 550 | -.2113, -.0618, -.1700 | .1737, .2502, .1700 | 1 |
| Castle_Skull_Grump | 1056 -> 580 | -.2123, -.0659, -.2125 | .2377, .2841, .2125 | 1 |
| Castle_Skull_Candle | 1256 -> 748 | -.1269, -.0454, -.1410 | .1545, .3847, .1422 | 1 |
| Castle_Skull_Curse | 1256 -> 748 | -.1269, -.0454, -.1410 | .1545, .3847, .1422 | 1 |
| Castle_Skull_Curse_Big | 1284 -> 744 | -.1269, -.0454, -.1410 | .1545, .3729, .1422 | 1 |
| Castle_Skull_Neutral | 1084 -> 532 | -.1335, -.0454, -.1310 | .1610, .2006, .1310 | 1 |
| Castle_Skull_Mask_000 | 1016 -> 616 | -.0429, -.0340, -.2525 | .1665, .2171, .2525 | 1 |
| Castle_Skull_Mask_002 | 556 -> 316 | -.0429, -.0340, -.2525 | .1665, .2171, .0060 | 1 |
| Castle_Skull_Mask_003 | 624 -> 294 | -.0428, -.0340, -.0441 | .1665, .2171, .2525 | 1 |
| Castle_Skull_Giant | 2056 -> 982 | -.8450, -.0500, -.9530 | .8450, 1.1965, .7750 | 2 |
| Castle_Skull_Mini | 2056 -> 404 | -.2999, -.0177, -.3382 | .2999, .4246, .2750 | 2 |
| Castle_Skull_Drop_000 | 212 -> 76 | -.0889, -.1242, -.1775 | .0980, .1826, .1279 | 1 |
| Castle_Skull_Drop_001 | 324 -> 104 | -.1219, -.1226, -.1287 | .1366, .1451, .0823 | 1 |
| Castle_Skull_Drop_002 | 510 -> 166 | -.1375, -.0828, -.1246 | .1309, .1194, .1672 | 1 |
| Castle_Skull_Drop_003 | 180 -> 86 | -.1364, -.1491, -.0993 | .1698, .0795, .1505 | 1 |
| Castle_Skull_Drop_004 | 346 -> 220 | -.0272, -.0838, -.0806 | .1165, .1095, .1087 | 1 |

## Parts

"Follows" = the part comes from another prefab in this list and changes with it; nothing is written into the prefab that shows it.

New material: `Castle_Skulls_Mat` in slot 1 everywhere. The giant and the mini keep `Giant_Slime_Mat` in slot 2 (their eyeballs).

### 1 Magic Hats

| Prefab | Part | Old mesh, material | New mesh | How |
|---|---|---|---|---|
| Items/Breakable/Skull_Stuffs.prefab | (root) | Skull_Blue, Bedroom_Set_1_Mat | Castle_Skull_Stuffs | here |
| Items/Breakable/Skull_Chaos.prefab | (root) | Skull, Bedroom_Set_1_Mat | Castle_Skull_Chaos | here |

### 2 Loose Skulls

| Prefab | Part | Old mesh, material | New mesh | How |
|---|---|---|---|---|
| Items/Breakable/Skull_2.prefab | (root) | Skull_2, Bedroom_Set_1_Mat | Castle_Skull_Chip | here |
| Items/Breakable/Skull_3.prefab | (root) | Skull_3, Bedroom_Set_1_Mat | Castle_Skull_Grump | here |
| Bases/Play_Ground_Z.prefab | Bedroom_Models/Skull_2_10/Look (editor only)/Skull_2_10 | Skull_2, Bedroom_Set_1_Mat | Castle_Skull_Chip | here |

### 3 Candle Skulls

| Prefab | Part | Old mesh, material | New mesh | How |
|---|---|---|---|---|
| Light/Skull_And_Candle.prefab | (root) | Skull_and_Candle, Bedroom_Set_1_Mat | Castle_Skull_Candle | here |
| Player/Door_1-4_Set.prefab | Door_1..4_Frame/Door_1..4_Frame_Armature/Bone/Skull_And_Candle | Skull_and_Candle, Bedroom_Set_1_Mat | Castle_Skull_Candle | follows Skull_And_Candle |

### 3b Purple Candles (dormant)

| Prefab | Part | Old mesh, material | New mesh | How |
|---|---|---|---|---|
| Light/Skull_Candle_Purple.prefab | (root) | Skull_and_Candle, Bedroom_Set_1_Mat | Castle_Skull_Curse | here |
| Light/Skull_Candle_Purple_Big.prefab | (root) | Skull_and_Candle_2, Bedroom_Set_1_Mat | Castle_Skull_Curse_Big | here |

### 4 Enemy Masks

| Prefab | Part | Old mesh, material | New mesh | How |
|---|---|---|---|---|
| Enemies/Enemies_Smarter/Bee_Boss.prefab | Jiggle/Bee_Models/bee_smol_armature/Root/Spine/Head/Skull_Mask_Boss | Skull_Mask.000, Bedroom_Set_1_Mat | Castle_Skull_Mask_000 | override here (from Skull_Mask.000.fbx) |
| Enemies/Enemies_Smarter/Bee_Boss_PumpkinButt.prefab | Jiggle/Bee_Models/bee_smol_armature/Root/Spine/Head/Skull_Mask_Boss | Skull_Mask.000, Bedroom_Set_1_Mat | Castle_Skull_Mask_000 | follows Bee_Boss |
| Enemies/Enemies_Smarter/Bee_Boss_PumpkinButt.prefab | Jiggle/Bee_Models/bee_smol_armature/Root/Spine/Head/Skull_Mask.000 | Skull_Mask.000, Bedroom_Set_1_Mat | Castle_Skull_Mask_000 | override here (from Skull_Mask.000.fbx) |
| Enemies/Enemies_Smarter/Cockroach_Boss.prefab | Jiggle/Cockroach_Models/Cockroach_Smol_Armature/Root/Spine/Head/Skull_Mask_Boss | Skull_Mask.000, Bedroom_Set_1_Mat | Castle_Skull_Mask_000 | override here (from Skull_Mask.000.fbx) |
| Enemies/Enemies_Smarter/Cockroach_Boss_PumpkinButt.prefab | Jiggle/Cockroach_Models/Cockroach_Smol_Armature/Root/Spine/Head/Skull_Mask_Boss | Skull_Mask.000, Bedroom_Set_1_Mat | Castle_Skull_Mask_000 | follows Cockroach_Boss |
| Enemies/Enemies_Smarter/Cockroach_Boss_PumpkinButt.prefab | Jiggle/Cockroach_Models/Cockroach_Smol_Armature/Root/Spine/Head/Skull_Mask.000 | Skull_Mask.000, Bedroom_Set_1_Mat | Castle_Skull_Mask_000 | override here (from Skull_Mask.000.fbx) |
| Enemies/Enemies_Smarter/Cockroach_Giant.prefab | Jiggle/Cockroach_Models/Cockroach_Smol_Armature/Root/Spine/Head/Skull_Mask_Boss | Skull_Mask.000, Bedroom_Set_1_Mat | Castle_Skull_Mask_000 | follows Cockroach_Boss |
| Enemies/TheBee 1.prefab | Bee_Models/bee_smol_armature/Root/Spine/Head/Skull_Mask.000 | Skull_Mask.000, Bedroom_Set_1_Mat | Castle_Skull_Mask_000 | override here (from Skull_Mask.000.fbx) |
| Enemies/TheCockroach 1.prefab | Cockroach_Models/Cockroach_Smol_Armature/Root/Spine/Head/Skull_Mask.000 | Skull_Mask.000, Bedroom_Set_1_Mat | Castle_Skull_Mask_000 | override here (from Skull_Mask.000.fbx) |
| Enemies/TheCockroach.prefab | Cockroach_Models/Cockroach_Smol_Armature/Root/Spine/Skull_Mask.000 | Skull_Mask.000, Bedroom_Set_1_Mat | Castle_Skull_Mask_000 | override here (from Skull_Mask.000.fbx) |
| Items/Breakable/Pumpkin_6.prefab | Jiggle/pumpkin_6/Skull_Mask.001 | Skull_Mask.001, Wood_Furniture_Mat | Castle_Skull_Mask_000 | here |
| Items/Breakable/Pumpkin_6_Chaos.prefab | Jiggle/pumpkin_6/Skull_Mask.001 | Skull_Mask.001, Wood_Furniture_Mat | Castle_Skull_Mask_000 | here |
| Items/Breakable/Pumpkin_6 1.prefab | Jiggle/pumpkin_6/Skull_Mask.002 | Skull_Mask.002, Wood_Furniture_Mat | Castle_Skull_Mask_002 | here |
| Items/Breakable/Pumpkin_6 2.prefab | Jiggle/pumpkin_6/Skull_Mask.003 | Skull_Mask.003, Wood_Furniture_Mat | Castle_Skull_Mask_003 | here |
| Enemies/Enemies_Smarter/Spider_Boss_PumpkinButt.prefab | Jiggle/Spider_Models/Spider_Armature/Root/Butt/Skull | Skull, Bedroom_Set_1_Mat | Castle_Skull_Neutral | override here (from Skull.fbx) |
| Enemies/TheSpider.prefab | Spider_Models/Spider_Armature/Root/Butt/Skull | Skull, Bedroom_Set_1_Mat | Castle_Skull_Neutral | override here (from Skull.fbx) |
| Enemies/TheSpider 1.prefab | Spider_Models/Spider_Armature/Root/Butt/Skull | Skull, Bedroom_Set_1_Mat | Castle_Skull_Neutral | override here (from Skull.fbx) |
| Enemies/Spider White.prefab | Spider_Models/Spider_Armature/Root/Butt/Skull | Skull, Bedroom_Set_1_Mat | Castle_Skull_Neutral | here |

### 5 Playground

| Prefab | Part | Old mesh, material | New mesh | How |
|---|---|---|---|---|
| PlayGround/Giant_Skull.prefab | (root) | Giant_Skull, Bedroom_Set_1_Mat + Giant_Slime_Mat | Castle_Skull_Giant | override here (from Giant_Skull.fbx) |
| PlayGround/Skull_Mini.prefab | (root) | Giant_Skull_Mini, Bedroom_Set_1_Mat + Giant_Slime_Mat | Castle_Skull_Mini | here |
| Bases/Play_Ground_Z.prefab | PlayGround_Phase_1/Giant_Skull_Pos/Giant_Skull | Giant_Skull, Bedroom_Set_1_Mat + Giant_Slime_Mat | Castle_Skull_Giant | follows Giant_Skull |

### 6 Break Pieces

| Prefab | Part | Old mesh, material | New mesh | How |
|---|---|---|---|---|
| Items/Broken_Stuffs/Skull_drop.prefab | Skull_drop.000 | Skull_drop.000, Bedroom_Set_1_Mat | Castle_Skull_Drop_000 | here |
| Items/Broken_Stuffs/Skull_drop.prefab | Skull_drop.001 | Skull_drop.001, Bedroom_Set_1_Mat | Castle_Skull_Drop_001 | here |
| Items/Broken_Stuffs/Skull_drop.prefab | Skull_drop.002 | Skull_drop.002, Bedroom_Set_1_Mat | Castle_Skull_Drop_002 | here |
| Items/Broken_Stuffs/Skull_drop.prefab | Skull_drop.003 | Skull_drop.003, Bedroom_Set_1_Mat | Castle_Skull_Drop_003 | here |
| Items/Broken_Stuffs/Skull_drop.prefab | Skull_drop.004 | Skull_drop.004, Bedroom_Set_1_Mat | Castle_Skull_Drop_004 | here |
| Light/Skull_And_Candle.prefab | Skull_drop/Skull_drop.000 | Skull_drop.000, Bedroom_Set_1_Mat | Castle_Skull_Drop_000 | here |
| Light/Skull_And_Candle.prefab | Skull_drop/Skull_drop.001 | Skull_drop.001, Bedroom_Set_1_Mat | Castle_Skull_Drop_001 | here |
| Light/Skull_And_Candle.prefab | Skull_drop/Skull_drop.002 | Skull_drop.002, Bedroom_Set_1_Mat | Castle_Skull_Drop_002 | here |
| Light/Skull_And_Candle.prefab | Skull_drop/Skull_drop.003 | Skull_drop.003, Bedroom_Set_1_Mat | Castle_Skull_Drop_003 | here |
| Light/Skull_And_Candle.prefab | Skull_drop/Skull_drop.004 | Skull_drop.004, Bedroom_Set_1_Mat | Castle_Skull_Drop_004 | here |
| Light/Skull_Candle_Purple.prefab | Skull_drop/Skull_drop.000 | Skull_drop.000, Bedroom_Set_1_Mat | Castle_Skull_Drop_000 | here |
| Light/Skull_Candle_Purple.prefab | Skull_drop/Skull_drop.001 | Skull_drop.001, Bedroom_Set_1_Mat | Castle_Skull_Drop_001 | here |
| Light/Skull_Candle_Purple.prefab | Skull_drop/Skull_drop.002 | Skull_drop.002, Bedroom_Set_1_Mat | Castle_Skull_Drop_002 | here |
| Light/Skull_Candle_Purple.prefab | Skull_drop/Skull_drop.003 | Skull_drop.003, Bedroom_Set_1_Mat | Castle_Skull_Drop_003 | here |
| Light/Skull_Candle_Purple.prefab | Skull_drop/Skull_drop.004 | Skull_drop.004, Bedroom_Set_1_Mat | Castle_Skull_Drop_004 | here |
| Light/Skull_Candle_Purple_Big.prefab | Skull_drop/Skull_drop.000 | Skull_drop.000, Bedroom_Set_1_Mat | Castle_Skull_Drop_000 | here |
| Light/Skull_Candle_Purple_Big.prefab | Skull_drop/Skull_drop.001 | Skull_drop.001, Bedroom_Set_1_Mat | Castle_Skull_Drop_001 | here |
| Light/Skull_Candle_Purple_Big.prefab | Skull_drop/Skull_drop.002 | Skull_drop.002, Bedroom_Set_1_Mat | Castle_Skull_Drop_002 | here |
| Light/Skull_Candle_Purple_Big.prefab | Skull_drop/Skull_drop.003 | Skull_drop.003, Bedroom_Set_1_Mat | Castle_Skull_Drop_003 | here |
| Light/Skull_Candle_Purple_Big.prefab | Skull_drop/Skull_drop.004 | Skull_drop.004, Bedroom_Set_1_Mat | Castle_Skull_Drop_004 | here |
| Player/Door_1-4_Set.prefab | Door_1..4_Frame/Door_1..4_Frame_Armature/Bone/Skull_And_Candle/Skull_drop/Skull_drop.000 | Skull_drop.000, Bedroom_Set_1_Mat | Castle_Skull_Drop_000 | follows Skull_And_Candle |
| Player/Door_1-4_Set.prefab | Door_1..4_Frame/Door_1..4_Frame_Armature/Bone/Skull_And_Candle/Skull_drop/Skull_drop.001 | Skull_drop.001, Bedroom_Set_1_Mat | Castle_Skull_Drop_001 | follows Skull_And_Candle |
| Player/Door_1-4_Set.prefab | Door_1..4_Frame/Door_1..4_Frame_Armature/Bone/Skull_And_Candle/Skull_drop/Skull_drop.002 | Skull_drop.002, Bedroom_Set_1_Mat | Castle_Skull_Drop_002 | follows Skull_And_Candle |
| Player/Door_1-4_Set.prefab | Door_1..4_Frame/Door_1..4_Frame_Armature/Bone/Skull_And_Candle/Skull_drop/Skull_drop.003 | Skull_drop.003, Bedroom_Set_1_Mat | Castle_Skull_Drop_003 | follows Skull_And_Candle |
| Player/Door_1-4_Set.prefab | Door_1..4_Frame/Door_1..4_Frame_Armature/Bone/Skull_And_Candle/Skull_drop/Skull_drop.004 | Skull_drop.004, Bedroom_Set_1_Mat | Castle_Skull_Drop_004 | follows Skull_And_Candle |

### 6b Hammer And Skull Gun Break Pieces

| Prefab | Part | Old mesh, material | New mesh | How |
|---|---|---|---|---|
| Items/Broken_Stuffs/Hammer_Skull_drop.prefab | Skull_drop.000 | Skull_drop.000, Bedroom_Set_1_Mat | Castle_Skull_Drop_000 | here |
| Items/Broken_Stuffs/Hammer_Skull_drop.prefab | Skull_drop.001 | Skull_drop.001, Bedroom_Set_1_Mat | Castle_Skull_Drop_001 | here |
| Items/Broken_Stuffs/Hammer_Skull_drop.prefab | Skull_drop.002 | Skull_drop.002, Bedroom_Set_1_Mat | Castle_Skull_Drop_002 | here |
| Items/Broken_Stuffs/Hammer_Skull_drop.prefab | Skull_drop.003 | Skull_drop.003, Bedroom_Set_1_Mat | Castle_Skull_Drop_003 | here |
| Items/Broken_Stuffs/Hammer_Skull_drop.prefab | Skull_drop.004 | Skull_drop.004, Bedroom_Set_1_Mat | Castle_Skull_Drop_004 | here |
| Items/Broken_Stuffs/Hammer_Skull_drop.prefab | Skull_drop.000 (1) | Skull_drop.000, Bedroom_Set_1_Mat | Castle_Skull_Drop_000 | here |
| Items/Broken_Stuffs/Hammer_Skull_drop.prefab | Skull_drop.001 (1) | Skull_drop.001, Bedroom_Set_1_Mat | Castle_Skull_Drop_001 | here |
| Items/Broken_Stuffs/Hammer_Skull_drop.prefab | Skull_drop.002 (1) | Skull_drop.002, Bedroom_Set_1_Mat | Castle_Skull_Drop_002 | here |
| Items/Broken_Stuffs/Hammer_Skull_drop.prefab | Skull_drop.003 (1) | Skull_drop.003, Bedroom_Set_1_Mat | Castle_Skull_Drop_003 | here |
| Items/Broken_Stuffs/Hammer_Skull_drop.prefab | Skull_drop.004 (1) | Skull_drop.004, Bedroom_Set_1_Mat | Castle_Skull_Drop_004 | here |
| Weapon/Boong_Gun.prefab | Skull_drop/Skull_drop.000 | Skull_drop.000, Bedroom_Set_1_Mat | Castle_Skull_Drop_000 | here |
| Weapon/Boong_Gun.prefab | Skull_drop/Skull_drop.001 | Skull_drop.001, Bedroom_Set_1_Mat | Castle_Skull_Drop_001 | here |
| Weapon/Boong_Gun.prefab | Skull_drop/Skull_drop.002 | Skull_drop.002, Bedroom_Set_1_Mat | Castle_Skull_Drop_002 | here |
| Weapon/Boong_Gun.prefab | Skull_drop/Skull_drop.003 | Skull_drop.003, Bedroom_Set_1_Mat | Castle_Skull_Drop_003 | here |
| Weapon/Boong_Gun.prefab | Skull_drop/Skull_drop.004 | Skull_drop.004, Bedroom_Set_1_Mat | Castle_Skull_Drop_004 | here |

## Left alone on purpose

- Whack_Machine (13 heads), XRI_Examples/SkullProjectile, Skull_Pumpkin, Castle_Skull_Door and Skull_Stand, Boong_Gun's Skull_Gun mesh, Boong_Skull_Bullet, every collider (they still use the old meshes).
- PlayGround/House_Pieces/House_Skull, House_Skull_3, House_Skull_and_Candle_2, House_Skull_Mask: copies of the old models that no prefab, scene or asset uses.
- Giant_Skul_Drop (what the giant breaks into): a separate old model outside the brief, so the giant still breaks into old-look pieces.

## Themes

Christmas Theme.asset has no row that swaps a mesh or a material on any part above. It only switches some of them off (masks and skulls of the *_Boss and *_PumpkinButt mini bosses), and swaps the pumpkin body under the Pumpkin_6 masks. Rows find parts by path and the menu renames nothing, so nothing has to be done for a theme switch.
