> Reference copy • [Open current project source](../../../../../Exports/Gates/gate1/JUNKYARD_PLAN.md). If the files differ, use the current source.

# Gate 1 Junkyard (2026-11-27): BUILT + Editor-tested (not in the headset, nothing committed)

USER DESIGN (2026-11-27): a huge dark junkyard that wraps round, lit only round the cauldron's fire; the dark hurts
over time; random mountains of house junk falling on each other (chaos rooms); the purple hole DROPS a new junk
mountain when the yard gets too clean; slimes: playful ones that hop and slide about, hunters that chase and dodge by
sliding; slow walk, fast slide with a cooldown; a mini boss after a number of kills; slimes drop candies + random
junk. Then: big slimes drop a piece of the seed; no hat (hit the pot, the recipe flies up); 3 cooks of 1:10, each a
new recipe of new candies; while it cooks the pot smokes and the smoke calls the slimes in.

**One menu: Tools > 429 Game > PlayGround > Set Up Junkyard** (re-runnable, prefabs only, never the scene or GAMESTAGES).
Undo: "Junkyard Off (Back To One Cook)". Backups: `Documents/429R_claude_backups/2026-11-27/junkyard/` (+ `gate1_kit_removal/`).

## What it does

- **Kit removed:** Kit_Dressing (60), Prefabs/PlayGround/Kit (41), the kit FBX (41), palette + material, the stew
  pumpkin, PlayGroundKitMenu.cs (Recycle Bin).
- **The cook** (Fire_Woods_n_Cauldron, Cauldron Defence `Junkyard`): no hat. The pot shows `??? x ?` over it; a punch or a
  weapon hit makes the recipe rise out of it (the hat's card sound). 3 dishes, 70 s each (logs still speed it up):
  3 / 4 / 5 candies, never the kinds of the dish before. The fire burns big from the start (it's the yard's light).
  While a dish cooks: a smoke puff over the pot every 1.5-2.5 s, monsters out of the dark 12-18 m away
  (2 hunters : 1 playful; most alive 6 / 7 / 8). Shown on the countdown: `COOK n/3 m:ss`.
- **Mini bosses:** 8 / 10 / 12 kills in a dish (or the cook done) bring Big Blue / Red / Yellow; each drops its seed
  piece where it dies (Seed_Chest / Seed_Head / Seed_Shield, kept from the purple hole). All dishes cooked and all
  3 bosses beaten = the win: purple hole sweep, the pot bursts, The_Seed, Gate Exit, rooftop (Whack 6).
- **Slimes:** Slime_Hunter / Slime_Playful (new variants of Slime_Small, normal size). Slow walk (0.6), slides
  3.5-4.5 m in 0.45-0.55 s, cooldown 3.5 s (hunter) / 2.5 s (playful). A slide shoves loose junk (Bulldozer; heavy
  pieces barely move) and a slide into the player hits them (Damage) and pushes them on. Hunters dodge swings and
  throws with a slide (55%) and lunge from 2.5-6 m. Playful ones never come for anyone (they wander, hop and slide
  about). 3 playful slimes roam the yard all the time (between cooks too). Slimes come in a candy's colour (60% a
  colour the recipe still needs), drop 1-2 of that candy, and 25-35% a bottle, book or box.
  Big slimes: slow walk, slides 4 m (cooldown 5 s), lunges, dodge 20%, shove junk; specials unchanged.
- **The yard** (Play_Ground_Z, Junkyard Yard): 60 x 60 m round the field's middle; walk past an edge and you come in
  at the other side (slimes and loose things too). Its own floor (Teleport layer: walk, teleport, enemies' NavMesh,
  stretched past the house's 40 m at runtime). PLAIN FIELD (user: "only a plane for now, no need wall and rig"): the
  field's model and rig (wall colliders) are switched off, its Animator and Play Ground Field off; the ground is one
  plane, Junkyard_Ground (240 m, Materials/Junkyard_Ground_Mat = the field's grass, a tile every 6 m). Scenery
  (Junkyard Scenery): Ball Valley's twisted tree and orange tree (11-14) and mossy boulder (8-11) at random each visit,
  9-29 m out but fewer the closer to the cauldron (user: "the closer to the cauldron the less tree and boulder";
  Outward 3: tested 0 within 15 m, 2 at 15-22 m, 19 past 22 m), 4.5 m apart, solid on the Wall layer (slimes walk
  round them; junk keeps clear). Dark: ambient 0.03, black fog 4.5-20 m,
  other lamps at 25%; one spot light 9 m over the pot (95 deg, 17 m). The dark hurts: past 10 m from the light for
  5 s, 1 health a tick, every 2 s down to every 0.75 s over 30 s; never below 1 health; stops in the light, before
  the pot is out and after the win.
- **Junk heaps** (Junk Piles; user: "let there be mountains of junk ... just learn from chaos room, a lot of stuffs are
  enough", no hills): 4-5 heaps 8-26 m out, built the way the chaos rooms pile their stuff (--Livingroom_Chaos--:
  mostly upright, median tilt 7 deg, stacks of 2-5 things up to 2-2.6 m, lots of boxes): 7-9 stacks close together,
  each a piece of furniture (60%) or a box, barrel or chair with 2-4 things piled on it (a chair or box first, then
  paper boxes, books, bottles), plus 8-12 loose ones thrown in between. Every piece is set down just over what is
  under its whole footprint (no falls that break it, no launches); the Metal furniture's Freeze All is released.
  Left out: Random_Breakable_Box (an unseen spawner), Lair_Jar_Huddle (no physics), Lair_LR_Table_3 (its own radio).
  Under 100 pieces left: the purple hole opens over a spot near the player and rains 18-26 sturdy pieces (cap 220).

## Tested in the Editor (_claude_test, deleted; numbers)

- Full gate: chest -> Bracer seed -> pot -> punch shows the recipe (risen) -> cook 1 (6 slimes, 50 slides in 65 s)
  -> 8 kills -> Big Blue -> killed -> Seed_Chest at its spot -> dish 2 (new candies) -> Big Red -> Seed_Head ->
  dish 3 -> Big Yellow -> Seed_Shield -> won (all 4 gear bools) -> pot burst -> The_Seed -> Tween PlayGroundZ ->
  Whack 6. Nothing of the yard left on the rooftop (floor, light, junk gone), fog back to 6-22.
- Wrap: head at +30.5 m -> -29.5 m, still on the floor. Dark: first point taken 7 s after leaving the light.
- Purple hole rain: hole at 8 m, 19 pieces fell (picture). Hunter dodges: 8 of 17 throws (each within 0.03 s; throws at hunters over 8 m from the player are ignored by design).
- Plain field + scenery (Play): 18 placed (11 trees, 7 boulders), all solid on Wall, NavMesh cut at each (18/18), NavMesh
  reaches the yard's far points (5/5), 0 junk on them, slimes moving (up to 6.7 m in 4 s), 0 errors.
- Junk heaps (last run): 5 heaps, 176 pieces (44-61 each), 0 hovering, heap tops 1.4-2.1 m (top 10%); Quest cost not measured.
- Pictures: `Documents/429R_claude_backups/2026-11-27/junkyard/shots/` (50-52 = the plain field, C0-C2 = the chaos-style heaps).
- Test gotcha: jumping to gate 1 from the tutorial drops its bad pumpkins: their spiders killed the idle test player
  twice (not a game bug).

## Open (for the user)

- Headset: darkness level, smoke amount (big 3D puffs over the pot), slide feel, Quest frame time with ~100 junk pieces.
- DONE (user "Yes, remove them"): the old PlayGround decorations are out of Play_Ground_Z (22: Grass_Deco with its jelly
  trees, the 2 tree spawners, the floor candle, the pumpkin vine tree, 2 pole lights, the 2 textured trees, the magical
  tree, tank, dino, sleigh, the 4 posters + BooHoo poster + BooBoo hang, butterflies, chubby dog and cat). Part of Set Up
  Junkyard; copy before: `Documents/429R_claude_backups/2026-11-27/junkyard/Play_Ground_Z_before_decor_removal.prefab`.
  Kept as junk: barrels, pipes, table, giant skull, candy baskets, house props (cage, jenga, stone cube + bat candles,
  bucket, armour signs), concrete pillar; kept working: start chest, music player, the field and its light.
  Re-running "Reset Bedroom Models" would bring its 9 back.
- 64 unused Prefabs/PlayGround/House_Pieces prefabs: delete?
- Fairy ring stand-and-fight / Magic Bow defence (planned for the PlayGround): not built.
