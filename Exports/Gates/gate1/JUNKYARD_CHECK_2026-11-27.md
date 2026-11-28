# Gate 1 as a junkyard: check + suggestions (2026-11-27)

Check only: nothing in the scene, prefabs or FSMs was changed.
Gate 1 = GAMESTAGES "Path 1 ON" makes `Prefabs/Bases/Play_Ground_Z`; everything in the gate lives in that prefab.

## 1. NEW stuff in gate 1 (made for the PlayGround, 2026-11-23)

| New thing | Where | Gameplay needs it? | Old replacement |
|---|---|---|---|
| **Kit_Dressing**: 60 kit pieces (9 already OFF) from `Prefabs/PlayGround/Kit` (Monster_Gate x4, Hill_Slime x7, Tree_Jelly A/B, Tree_Lantern, Tree_Dead, Bush_Jelly, Stump_Slime, Puddle_Slime, Geode_Candy, Gravestone, Swing_Set, Slide, Merry_Go_Round, Dome_CandyCane, Sandbox, Rocking_Horse, Jack_In_The_Box, Tin_Robot, Beach_Ball, Statue_Knight, Crate, Barrel, Candy_Basket, Pumpkin_Stack, Totem, Toy_Block, Lollipop_Sign) | `Play_Ground_Z/Kit_Dressing` | **No.** Looks only, no colliders, no code reads them at runtime | Junk piles of house furniture (see 3) |
| **Monster_Gate x4** (the corners where waves come in) | Kit_Dressing | No: CauldronDefence picks the corners itself; the gates are only a look | Old **Cement_Pipe** (PlayGround prop since Aug): bugs crawl out of a pipe |
| **Hill_Slime x7, jelly/lantern/dead trees** (the skyline) | Kit_Dressing | No | Tall metal furniture stacks (Book_Shelf_Metal, Shelf_03_Metal, Fire_Place, Clock_Tower, Cloth_Hanger_Tree) |
| **Swing, slide, merry-go-round, seesaw, sandbox, rocking horse, toys** | Kit_Dressing | No | The user's toys already in: House_Tank_03, Dino_Rex, Sleigh (keep: junk toys) |
| **Kit breakables** (Crate, Barrel, Candy_Basket, Pumpkin_Stack, Clay_Pot, Lollipop_Sign + _Broken) | Kit_Dressing (looks only, never broke) | No | The real house breakables: Wood_Box, Wood_Barrel, Bedroom_Candy_Basket, pumpkin_bag |
| **Pumpkin_Ball_Boss_Stew** (the finale's giant stew pumpkin, kit model) | CauldronDefence Finale Boss | **Yes** (the finale boss) | The shared **Pumpkin_Ball_Boss** (old pumpkin_bowling_enemy model, same code, 42 candies) |
| PG_Big_Tree_Textured x2 (user's tree, new FBX) | Bedroom_Models | No (looks) | Keep, or drop for junk |

11 kit prefabs are not used anywhere (Barrel/Candy_Basket/Clay_Pot/Crate/Lollipop_Sign/Pumpkin_Stack _Broken, Clay_Pot, Boulder_Slime, Fence_Picket, Seesaw_Bone, Stepping_Stones).
`Prefabs/PlayGround/House_Pieces`: 64 of its 68 prefabs are used nowhere (only Tank, Dino, Sleigh, Magical_Tree_Big are).

## 2. OLD, working stuff already in gate 1 (keep)

- The field: `Play_Ground_Z.fbx` (walls that rise/sink by Animator, bones with colliders), `Teleport Area` (the ONLY floor collider: x -7.6..7.6, z -7.8..8.9).
- `PlayGround_Phase_1` spawn spots: Cauldron_Pos, Recipe_Hat_Pos, Wood_Barrel2 x6, Cement_Pipe x3, Giant_Skull, Table_2_small, 2 big trees, music player, light.
- Fire_Woods_n_Cauldron, Recipe_Hat / Recipe_Card, fuel logs, the Big Slimes (Prefabs/Enemies/PLAYGROUND), the chests (cauldron Bracer chest + PG_Wood Chest/Head/Shield), The_Seed.
- `Bedroom_Models`: 13 house breakables as SpawnPropHere spots (barrels, box, basket, pumpkin bags, Skull_2, Clock_Tower, 2 pole lights, bat candles, web, Pumpkin_Tree vine) + looks (cage, jenga blocks, stone cube, pumpkin bucket, armour signs, magical tree, toys).
- Grass_Deco, posters (BooHoo, Eye, Mouth), BooBoo_Hang, chubby dog/cat, concrete pillar.
- Code: GateRun, PlayGroundGame, PlayGroundField, CauldronDefence, SpawnPropHere.

## 3. Junkyard layout idea (field ~11 x 12 m, floor 15 x 17 m)

```
        [tall stacks: shelves, wardrobes, fireplace, clock]   <- skyline, looks only
   PIPE  ======= metal bed / table / sofa wall =======  PIPE   <- corner pipes = monster gates
    ||   loose junk strip: boxes, barrels, chairs (breakable) ||
    ||      [pile]                       [pile]               ||
    ||                (FAIRY RING)                            ||
    ||                 cauldron                               ||
    ||      [pile]                       [pile]               ||
   PIPE  ======= junk wall + Stone_Cube2 BOW STAND ======  PIPE
```

- **Border walls** = piles of the 12 **Metal** furniture prefabs (Bed, Bed_Mini, Coffer, Shelf_03, Work_Table, Chair, Book_Shelf, Shelf_01, Table, Table_2, Stool, Candy_Basket: all `_Metal`, all with EnemyHitDamage, none used in the game yet = free "scrap" look). Place as looks-only copies on the Wall layer (kinematic), laid over and stacked, outside the field walls. Not free bodies: 5-100 t pieces topple and cost frame time.
- **4 corners** = old Cement_Pipe (one each) where the waves come in, in place of the kit Monster_Gates.
- **Cover inside the field** = 4 low piles (a sofa + an overturned table + 2 boxes), REAL breakables (house prefabs via SpawnPropHere, like Bedroom_Models does). Wooden ones drop bats/brooms (Wood Weapon Drops, 40%): the junkyard is also the weapon shop.
- **Loose junk strip** between the field walls and the floor edge: Wood_Box, Wood_Barrel, chairs, stools, baskets (already started in Bedroom_Models).
- **Fairy ring stand-and-fight** = the open middle round the cauldron (the pot is what you defend anyway).
- **Magic Bow defence** = the south strip's Stone_Cube2 as a raised stand on top of the junk wall, bees/flying bugs coming over the piles (it must sit on the Teleport Area floor).
- **Finale**: the shared old giant pumpkin rolls out of the burst pot (Pumpkin Finale is on; Daruma code is kept but switched off).

Checks when building it: the purple hole at the win must not eat the piles (KeepFromPurpleHole / outside the field); solid pieces in the field on the Wall layer so LiveNavMesh cuts them out; Quest frame time (look copies share materials, no extra lights).

## 4. Delete safely vs must stay

**Safe to delete** (after the swap; backup first):
1. `Play_Ground_Z/Kit_Dressing` (60 pieces).
2. Point CauldronDefence Finale Boss (on Fire_Woods_n_Cauldron) at `Prefabs/Gates/Pumpkin_Ball_Boss`, then delete `Prefabs/PlayGround/Pumpkin_Ball_Boss_Stew`.
3. `Prefabs/PlayGround/Kit/` (41 prefabs), `Models/Gates/PlayGround/PlayGround_Kit_*.fbx` (41), `M_Textures/Gates/PlayGround/` (palette, emission, PlayGround_Kit_Mat).
4. The 64 unused `Prefabs/PlayGround/House_Pieces` prefabs (only prefabs: the models they point at stay).
5. Editor menus: Build PlayGround Kit / Dress PlayGround With Kit (`PlayGroundKitMenu.cs`) - it REWRITES the stew pumpkin and the dressing, so remove or retire it with the kit.
6. Optional: `Exports/Gates/gate1/PlayGround_Kit.blend` + tools (outside Assets, no game cost; keep as an archive).

**Must stay**: everything in section 2. Order matters: swap the finale boss before deleting the stew pumpkin, or the finale has no boss.
