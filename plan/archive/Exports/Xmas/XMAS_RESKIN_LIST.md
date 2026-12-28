> Reference copy • [Open current project source](../../../../Exports/Xmas/XMAS_RESKIN_LIST.md). If the files differ, use the current source.

# Christmas reskin list (2026-12-07)

## THE PLAN YOU PICKED (USER, 2026-12-07): keep it simple

The user's words: "re-paint rooftop, bedroom kit, livingroom kit, change Pumpkin to snow ball. Re-draw them bug a bit,
snow spider, cockroach... add a few more x-mas deco. Change the Pumpkin Tree to Pine Tree and drop pine fruit. No need
for all the 3 gates."

| Step | What | Days |
|---|---|---|
| 1 | Theme menu: Tools > 429 Game > Theme > Christmas / Halloween. It swaps models and textures on the prefabs, keeps every name, and switches back after Christmas | 1 |
| 2 | Snowball: one clean model with coal faces and snow chunks when it breaks. Every pumpkin uses it: runners (they keep their hats), fat and rolling ones, whack heads; the Pumpkin Man becomes a snowman | 2 |
| 3 | Pine tree in place of the Pumpkin Tree (its lights glow like the tree of light), pine cones in place of the tree pumpkins | 2 |
| 4 | Snow bugs: spider, roach, bee, new paint on their 9 textures | 1.5 |
| 5 | Repaint the rooftop and the bedroom and living room kits, plus the Halloween prints in the furniture texture (pumpkin paintings, jack-o-lantern rug, ghost sheets) | 2 |
| 6 | Christmas decor: about 8 pieces (wreath, garland, string lights, stockings, gifts, small tree), placed in the rooms and on the rooftop | 2 |
| 7 | Falling snow and a colder night sky (recommended) | 0.5 |
| 8 | Editor test and fixes, then your headset check | 1.5 |
| | **Total** | **about 12.5** |

Not in it: the 3 gates, the candy (it already has peppermints), the sounds (they stay; new ones only from your clips).

Your picks, needed while we work:
- Boss: a snow repaint (0.5 day), or keep the pumpkin?
- A tree pine cone that wakes up (fat pumpkin, rolling bomb): does it turn into a snowball, or stay a pine cone?
- The 3 pumpkin paintings: send pictures, or Claude paints simple ones.

The rows below are the first, bigger estimate (the whole game), kept for later themes.

Made from what `2 Game Scene` really loads, found by following every reference in the scene and `Assets/Resources`:
529 prefabs, 311 models, 274 textures, 223 materials and 319 sounds. About **270 prefabs** fall in the groups below
(pumpkins, bugs, skulls, webs, candy, seeds, hats, barrels, lights, rooms). The other **245 are neutral** (furniture,
books, bottles, weapons, gloves, slimes, smokes) and stay as they are.
Scan: `C:/Users/ADMIN/Documents/429R_claude_backups/2026-12-07/xmas/xmas_scan.py` (`used.json` = the full list).

## Rules for the swap

- **Swap only the look.** Keep every object, mesh and material name, and keep each pivot and size.
  - FSMs and code find things by name.
  - Colliders, jiggle pivots and broken pieces depend on the size.
- A new model needs its broken pieces cut again from it.
- `Pumpkin_On_Tree` keeps its convex mesh collider (your rule).
- The night sky is `Midnight_Sky`: repaint it by hand. Never re-run its 11-18 generator.
- Songs and sounds: your own clips only.
- Repaint copies of the textures, not the originals: then Halloween can come back, or both can live in one game.

## Your picks first: what becomes what

These are my ideas. You decide.

| Halloween | Christmas idea |
|---|---|
| Runner pumpkins with hats | Snowman heads with Santa / elf hats |
| Pumpkin tree of light, tree pumpkins | Christmas tree with baubles |
| Pumpkin Man (stacked pumpkins) | Snowman boxer (stacked snowballs, carrot nose) |
| Pumpkin Boss Z | Giant evil snowman or gingerbread giant |
| Spiders, roaches, bees | The same bugs in Christmas colours with Santa hats |
| Candy | Candy canes, gingerbread, peppermints, cookies |
| Skulls and bone weapons | Snow globes, nutcrackers, candy-cane hammer |
| Webs and bug lairs | Frost and tinsel, a frozen nest |
| Seeds | Star pieces |
| Graveyard (gate 3) | Snowy valley with pine trees |
| Dark orange night | Snowy night, falling snow, warm window light |
| Halloween songs | Christmas songs (your clips) |

## How to read the times

- **Look**: new colours and textures on the same model. Claude does it, you check it.
- **Full**: a new shape where the item needs one. Most of that time is your modeling; Claude does the Unity hookup, the
  broken pieces and the textures. Rows with no remodel show their repaint time again.
- Days are full working days, 5 a week.
- The best value is row 1.1. One 2048 furniture atlas
  (`M_Textures/BedRoom_Set_1/NEW/Bedroom_Furniture_Set1_..._AlbedoTransparency.png`) colours most props, and the
  3 bugs wear 9 textures named `*_Enemy_Pumpkin_*`. A few texture repaints change most of the game.
- ★ = in the "Christmas look" plan (see Totals).

## The list, most visible first

### 1. World (seen all the time)

| # | What | Christmas | Look | Full |
|---|---|---|---|---|
| 1.1 ★ | Furniture atlas, Halloween spots only (about 15): 3 pumpkin paintings, the jack-o-lantern rug, the ghost-bat sheet, bat and spider prints, the witch book, candy-corn cloth | Christmas pictures, rugs, sheets | 2 | 2 |
| 1.2 ★ | Night sky (`Midnight_Sky`), fog colour, light colours, the Horror post profile | Snowy night, warm lights | 1.5 | 1.5 |
| 1.3 ★ | Falling snow (new effect) in every room and on the rooftop | Snow | 0.5 | 0.5 |
| 1.4 ★ | Room kits: `Bedroom_Kit`, `Livingroom_Kit` (wallpaper, floor) | Christmas wallpaper | 1 | 1 |
| 1.5 ★ | `Rooftop_Base_Z` with its stone pumpkin gate, lid and drops | Snow on the stones, snowball gate | 1 | 3 |
| 1.6 ★ | `Boss_Area`, `Bonus_Round`, `Bonus_Stage_Sky`, `Play_Ground_Z`, gate trees, bushes and grass | Snow caps | 1.5 | 1.5 |
| 1.7 ★ | New decor: tree, garland, string lights, wreath, stockings, gift piles (about 8 models), placed in each room | New | 5 | 5 |
| | **World** | | **12.5** | **14.5** |

### 2. Pumpkins (74 prefabs, 35 models: the biggest job)

| # | What | Christmas | Look | Full |
|---|---|---|---|---|
| 2.1 | Runner pumpkins `Pumpkin_0`-`10` + Chaos (16 prefabs; one head `pumpkin_evil`, 8 hats, 4 skull masks) | Snowman heads, Christmas hats | 0.5 | 2.5 |
| 2.2 | `Pumpkin_Tree`, `Pumpkin_On_Tree`, `pumpkin_growing`, Nesting 1-2, `Secret_Giant_Pumpkin`, Bad pumpkins, `pumpkin_bag` | Christmas tree, baubles | 1 | 4 |
| 2.3 | Faced pumpkins: `StartGamePumpkin`, `Pumpkin_00`, `Bug_Pumpkin` (pumpkin_0 + bleh / get-hit / break faces) | Snowman faces | 0.5 | 1.5 |
| 2.4 | `Fat_Pumpkin_Enemy`, `Runner_Giant` (pumpkin_fat), `Bowling_Pumpkin_Enemy` | Fat snowman, rolling snowball | 0.5 | 2 |
| 2.5 | `Pumpkin_Man` (sparring, gate 2) | Snowman boxer | 0.5 | 1.5 |
| 2.6 | `pumpkin_boss_Z` + Doom (18 clips; keep the rig), old `Pumpkin_Boss`, `Pumpkin_Ball_Boss` | Giant snowman or gingerbread giant | 1 | 5 |
| 2.7 | Bug bosses' pumpkin butts (Spider, Cockroach, Bee `_Boss_PumpkinButt`) | Gift-box or bauble butts | 0.5 | 1.5 |
| 2.8 | Whack heads (`Whack_Hit_Pumpkin`, gold heads), `Pumpkin_Mob` 6 and 7 | Snowman heads | 0.5 | 1 |
| 2.9 | Pumpkin music players (3 radios, 1 model) | Gift-box radio | 0.25 | 0.5 |
| 2.10 | `Pumpkin_Candle`, candy pumpkin, paint bucket, Jack barrel face | Christmas candle, sack, bucket | 0.5 | 1.5 |
| 2.11 | Ball Valley Giant Jack-o-Lantern + Pumpkin Lantern | Giant bauble, lantern | 0.25 | 1 |
| | **Pumpkins** | | **6** | **22** |

A repaint keeps the pumpkin shape (red, green or gold "bauble pumpkins"); real snowmen need the Full column.

### 3. Bugs (22 prefabs, 3 rigged models, 9 textures)

| # | What | Christmas | Look | Full |
|---|---|---|---|---|
| 3.1 ★ | Spider, roach and bee with every variant (Normal, Small, Fat, Giant, Boss, Tree): repaint 9 textures + a Santa hat on each rig | Christmas colours, hats | 2.5 | 9 |

Full = 3 new creatures on the same rigs and clips. White bugs and slimes stay.

### 4. Skulls and bones (21 prefabs, 20 models)

| # | What | Christmas | Look | Full |
|---|---|---|---|---|
| 4.1 | Skull props: `Skull_2`/`3`, `Skull_Chaos`, `Skull_Stuffs`, `Skull_And_Candle`, `Giant_Skull`, `Skull_Mini`, `Whack_Hit_Skull` | Snow globes, nutcracker heads | 1 | 3 |
| 4.2 | Boong weapons: `Boong_Gun` + skull bullets, `Hammer_Boong`, `Hammer_Boong_Bone`, `Bus_Boong`, `Elon_Boong`, `Bone_Fuel` | Candy-cane hammer, snowball gun | 1 | 4 |
| | **Skulls** | | **2** | **7** |

### 5. Webs and lairs (52 prefabs, 12 models)

| # | What | Christmas | Look | Full |
|---|---|---|---|---|
| 5.1 | Webs: `Spider_Web`, web balls, `Lair_Web_*` | Frost, tinsel | 0.5 | 1 |
| 5.2 | Bug lair set: egg sacs, glow jars, specimen board, torn banner + 22 webbed furniture copies | Frozen nest | 1.5 | 4 |
| 5.3 | `Images/Web_On_View` (6 web pictures over the player's view) | Frost on the view | 0.5 | 0.5 |
| | **Webs** | | **2.5** | **5.5** |

### 6. Candy (18 prefabs, 10 models)

| # | What | Christmas | Look | Full |
|---|---|---|---|---|
| 6.1 ★ | `Candy_1`, `2`, `4`, `5`, `7`, `8` | Candy cane, gingerbread, peppermint, cookie | 0.5 | 2 |
| 6.2 | Candy baskets, `Candy_Box` | Stocking, gift sack | 0.25 | 1 |
| 6.3 ★ | Candy icons (inventory, shop, HUD) | New icons | 0.25 | 0.5 |
| | **Candy** | | **1** | **3.5** |

### 7. Hats, graves, bats

| # | What | Christmas | Look | Full |
|---|---|---|---|---|
| 7.1 | Magic hats: `Hat_Black` / `Blue` / `Green`, `Tower_Witch_Hat`, `Recipe_Hat` | Santa and elf hats | 0.25 | 1 |
| 7.2 | Rest of the Ball Valley kit (gate 3): gravestone, twisted tree, ruined gazebo, boulder, jelly trees and volcano | Snowy valley, pines | 1 | 3 |
| 7.3 | `Bat_Candle_Holder`, skull candle | Christmas candles | 0.25 | 0.5 |
| 7.4 | `Fire_Woods_n_Cauldron` (gate 1 cooking) | Cocoa pot | 0.25 | 1 |
| | **Hats, graves** | | **1.75** | **5.5** |

### 8. Seeds, chests, barrels

| # | What | Christmas | Look | Full |
|---|---|---|---|---|
| 8.1 | Magical seed, bad seed, boss seed, seed piece, droplet | Star pieces | 0.5 | 1.5 |
| 8.2 | `Wood_Barrel_1`-`8` (your blood + ember look) | Frosty barrels with ribbons | 0.5 | 1 |
| 8.3 | Treasure chests (optional) | Gift wrap | 0.5 | 0.5 |
| | **Seeds** | | **1.5** | **3** |

### 9. Effects

| # | What | Christmas | Look | Full |
|---|---|---|---|---|
| 9.1 | Purple hole, chaos aura, purple torches, gate circles | Icy blue or red-green | 1 | 1 |

Fireworks, smokes, stun stars and hit effects stay.

### 10. Words, pictures, sound

| # | What | Christmas | Look | Full |
|---|---|---|---|---|
| 10.1 ★ | Notices, boards, item and shop names, the end sign (`Thank_You_GAME_OVER`) | Christmas words (your OK on each line) | 2 | 2 |
| 10.2 | Tutorial boards (5), fairy board (6), Halloween inventory icons (about 12 of 30). HeeHee stays: it's your picture | New pictures | 1.5 | 1.5 |
| 10.3 | Story (`Exports/Story/STORY.md`) + the opening cutscene | Your Christmas story | 0 | 4 |
| 10.4 ★ | 29 long tracks (room, boss and bonus songs): wiring only. Finding or making the songs is your time, not counted | Your Christmas songs | 1 | 1 |
| 10.5 | Sounds: a few spooky ones (laughs, the boss COME) | Your clips (sleigh bells...) | 0.5 | 0.5 |
| | **Words, sound** | | **5** | **9** |

### 11. Store and testing

| # | What | Look | Full |
|---|---|---|---|
| 11.1 | Steam capsule and library art (from the v6 Blender scene) | 2 | 2 |
| 11.2 | Christmas trailer | 2 | 2 |
| 11.3 ★ | Play-through test, editor + headset | 2 | 4 |
| | **Store, test** | **6** | **8** |

## Totals

| Plan | What's in it | Days | Time |
|---|---|---|---|
| **Christmas look** | The ★ rows: world, snow, decor, bug colours and hats, candy, words, songs, test | 21 | about 4 weeks |
| **Christmas characters** | Every Look row + real snowmen, Christmas tree, boss, Pumpkin Man, candy canes | 53 | about 2.5 months |
| **Everything** | The whole Full column | 88 | about 4 months |

- These are counted item by item, so they're higher than my first guesses (2-3 weeks, 1.5-2 months, 4-6 months),
  except the last.
- Claude's repaints and your modeling can run side by side, which shortens the calendar time.
- To keep both seasons in one game, swap the Christmas materials in at start (one switch): about +3 days, plus a mesh
  swap for each remodel.
