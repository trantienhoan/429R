# Gate 2 (Slime Bowling): hand-over notes

Session: gate 2, started 2026-11-22 night. New order from the coordinator 2026-11-23 (`../GATES_PLAN.md` §0):
1 kit, 2 logic fixes, 3 GateRun (waits for the coordinator), 4 fun and pacing, 5 kit into Unity + full run.

## 0. 2026-11-23 evening (coordinator, second PC)

- The giant pumpkin's health is now 150 (was 100), the user's call: `Bowling_Arena.prefab` finaleHealth (and the code
  default). Editor-tested: it came in with 150.
- **The user wants to add something to this gate's game later; they haven't decided what.** Ask them first.
- Gate 2's fix list: `../GATES_REVIEW_2026-11-23.md` §4.

## 1. The SlimeBowl kit (step 1, done, waiting for the user's fixes)

- `SlimeBowl_Kit.blend`, built by `tools/slimebowl_kit.py` (headless, ~10 s):
  `blender -b --factory-startup --python Exports/Gates/gate2/tools/slimebowl_kit.py -- Exports/Gates/gate2/SlimeBowl_Kit.blend`
  An existing .blend is never overwritten without `--force` (the new one goes to `*_generated.blend`). Once the user
  edits the .blend it's theirs: re-run only with `--force` on purpose.
- Renders next to it: `arena_concept_angle.png` (the concept's camera), `arena_eye_level.png` (from the island, down
  lane 0), `kit_sheet.png` (every piece, real size and triangles in the label).
- 23 pieces, `SlimeBowl_Kit_<Piece>`, one collection each, pivots on snap points, the game's real metres
  (BowlingLayout.cs): Island (5 x 5 m top at 0.02), Approach_Stone, Vine (ball cup at 0.8 m: balls at hand height),
  Lantern_Post, Pumpkin_Small, Lane_End (1.2 m), Lane_4m, Lane_Arrows, Rail_4m (the 0.1 x 0.2 m rail), Trestle,
  Deck (r 2 m stone stage at 21.3 m, cut where the wood ends at 19.6 m), Rune_Ring_Green/Red/Blue/Yellow (r 1 m),
  Brazier, Flame (a mesh: no particles), Pumpkin_Arch (behind the deck, 1,745 tris), Slime_Pin (0.66 m),
  Lantern, Chain_Rock, Floating_Rock, Cloud_Puff. Placement table: the script's header.
- One palette: `textures/SlimeBowl_Palette.png` (alpha = gloss for URP smoothness) + `_Emission.png`, 31 swatches,
  UVs set by the script (palette_kit.py method).
- `Sample_Arena` and `Kit_Sheet` collections are not exported. `Sample_*` objects (balls, giant slime, moon) are
  stand-ins, not kit pieces.
- Not done: the export (FBX to `Assets/Models/Gates/SlimeBowl/`, palette to `Assets/M_Textures/Gates/SlimeBowl/`) and
  the `Tools > 429 Game > Gates > Build SlimeBowl Kit` menu: after the user's fixes (step 5). Ideas for then: the deck
  stone reaches 23.3 m (the floor collider ends at 22.6 m: extend it), Flame + Brazier replace the 8 Danger_Flame
  copies, a gate 2 giant pumpkin look (bowling-ball pumpkin with finger holes).

## 2. Logic fixes (step 2, done, editor-tested 2026-11-23)

Changed (backups: `Documents/429R_claude_backups/2026-11-23/gate2/backup_before_step2/`):
- `BowlingStage.cs`: the giant pumpkin comes through `GateBossFinale.Begin` (lane hooks in its set-up; the seed spot
  kept on the dirt) and the exit is `GateExit` only. Gate 2's own exit copy is gone (ToTheRooftop, GearGuard,
  RooftopSpot, MovePlayer...). The arena rides under the finale's object, so GateExit takes it out of
  CurrentlySpawnedStuffs (the floor stays under the player) and removes it after the move. When the new rooftop is up
  the arena's Fall Edges go off and fog/moving/return spot are given back. (Since step 3 the finale comes through
  GateRun's `Finale`, which calls the same GateBossFinale.)
- The boss's candies (its Break Candies, same number) drop on the dirt beside the player, clear of The_Seed.
- Thumbstick back for the boss fight; `arenaCentre` follows the boss's hops.
- Bowl at the boss: a ball and the boss meeting at 3 m/s or more = +4 damage (8 dizzy) on top of the normal hit.
- The thumbstick movers are looked up once, not every 0.5 s.
- `BowlingRollAssist.cs`: new `LaneAim` (point + steer) and `BallHit` hooks. A bowl whose line would cross the lane's
  mouth more than 0.6 m off-centre (it rolled off the dirt) is steered into the lane.
- `BowlingArenaSetupMenu.cs`: a re-run keeps every Bowling Stage value it doesn't build (finale boss, strikes add up,
  rules, numbers). Re-run once on 2026-11-23: "kept 60 values". Its own budget warnings (13 lights, particle max 1,454)
  are old: the kit replaces the fires.
- New `Editor/BowlingPlayMenu.cs`: Tools > 429 Game > Bowling > Play Bowling (Play mode).

Measured (editor, `_claude_test`, deleted after):
- Clean for Path 2 -> Path 2 ON 1 s; start chest 1 s later; slime 4 s after the seed; first rack 24 s after the seed
  (27 s after arriving, + the time to open the chest).
- 4 lanes lit: 659 particles alive (53 systems), 5 lights on, 4.0 ms editor frame.
- Boss: drop 1.4 s, wind-up 1.6 s, charge 1.5 s, dizzy at 3.9 m out, hop 1.2 s: lane mode works after the 11-20 aim lock.
- Win -> seed -> Rooftop_ON PG -> Whack 6 in 5 s; player 3.5 m south of the roof's middle; arena gone; fog back to
  6-22; GateExit.Running false; 0 console errors; no gear warning.

## 3. On GateRun (step 3, done, editor-tested 2026-11-23)

- `Bowling_Arena` has `GateRun` (card "BOWL AND FIGHT / Strike the slime pins. Fight what hatches.", the shared Bracer
  + Chest/Head/Shield chests, 120 s rounds, finale boss = the shared giant pumpkin until gate 2's own variant
  `Prefabs/Bowling/Pumpkin_Ball_Boss_Bowling` exists, The_Seed). Made by `Tools > 429 Game > Bowling > Gate 2: Use
  Gate Run` (new `Editor/Gate2RunMenu.cs`, re-runnable: an existing Gate Run keeps its values; it also moved the old
  start pace: no laps, 5 s descent, 1 s delay, racks every 8/12/16 s, and removed the old Rules Sign).
  `Set Up Bowling Arena` calls the same and keeps the old Gate Run's values.
- `BowlingStage` implements `IGateGame`: GateStart = first vines/balls + the slime comes; RoundBegin(1..3) = that
  round's slimes (1, 2, 4), `run.Goal("STRIKES", n)`, more vines from round 2; strikes call `run.Progress`, all slimes
  hurt = `run.RoundWon()`; round 3's small slimes pop on 1 strike (Round Strikes 3/2/1); RoundTimeUp hurts the rest;
  FinaleBegin = `run.Finale(laneEnd, 1.5 s, lane hooks, seed on the dirt)`. `run.chestSpot` keeps chests on the dirt.
- Gone from gate 2 (GateRun or the new round 3 does it): its own chest drops and seed watching, the rules sign, the win
  sign, the old phase 3 (wing loss) and the 4-slime showdown. The code is in git (b568870) and in
  `Documents/429R_claude_backups/2026-11-23/gate2/backup_before_gaterun/`. `Slime_Showdown_*` prefabs are now unused.
- Kept for `GateFinalesMenu` only (hidden): `pumpkinFinale`, `finaleBoss`, `rulesText` (request
  `requests/gate2-gatefinales.md`).
- Test run (GAMESTAGES "Clean for Path 2", `_claude_test`, strikes simulated 3 s after each rack, seeds eaten 2.5 s
  after each chest): card + start chest 2.5 s; first rack 9.5 s after the start seed; round 1 44 s (racks every 16 s
  then: now 8 s), round 2 28 s, round 3 12 s; 4 chests dropped (Shield too); giant pumpkin 1.5 s after the Shield seed;
  The_Seed auto-eaten after 20 s; Rooftop_ON PG -> Whack 6; 0 console errors. Round 3 busiest: 5.0 ms editor frame,
  1,009 particles (budget 650: the kit's flame meshes replace Danger_Flame).

## 4. The kit into Unity (step 5, done 2026-11-23, editor-tested; pictures `unity_*.png` here)

- Kit rebuilt 2026-11-23 01:15 with a 24th piece, `Boss_Pumpkin` (gate 2's giant pumpkin: a bowling-ball pumpkin, its
  three finger holes are its eyes and nose, a carved grin; radius 1 m, the game grows it).
- Export: `blender -b Exports/Gates/gate2/SlimeBowl_Kit.blend --python Exports/Gates/gate2/tools/export_slimebowl_kit.py`
  -> `Assets/Models/Gates/SlimeBowl/SlimeBowl_Kit.fbx` (one mesh per piece, pivots kept) + the palette PNGs in
  `Assets/M_Textures/Gates/SlimeBowl/`. Never saves the .blend.
- Then `Tools > 429 Game > Bowling > Build SlimeBowl Kit` (`Editor/SlimeBowlKitMenu.cs`): import settings, material
  `Materials/Bowling/SlimeBowl_Palette` (URP Lit, gloss from the palette's alpha, glow map), piece prefabs in
  `Prefabs/Bowling/Kit/`, gate 2's giant pumpkin variant `Prefabs/Bowling/Pumpkin_Ball_Boss_Bowling` (set as Gate Run's
  Finale Boss), and the arena dressed (placeholder looks hidden, every collider kept; the Danger_Flame columns replaced
  by brazier flame meshes with `KitFlame`; balls wait in the vine cups at hand height: `KitSprout` pops a vine up when its
  spot opens, a 3-sphere cradle holds the ball, the spots are raised). `Remove SlimeBowl Kit (placeholder look)` undoes it.
- BowlingStage: the fog takes a dusk violet while the stage runs (`tintFog`, given back on exit); the 2 hidden fields for
  Gate Finales are gone (the coordinator's menu now leaves gates with Gate Run alone).
- Every palette colour glows a little (`BASE_GLOW` 0.16 in the kit script): the night arena was too dark in Unity.
- `Set Up Bowling Arena` re-applies the kit after a full rebuild (when the FBX exists).
- Run once (2026-11-23): 153 kit parts, 8 ball vines (balls rest at 1.01 m, their middle), 8 flames; the arena's particle
  max sum 1,454 -> 142; Gate Run's Finale Boss = `Pumpkin_Ball_Boss_Bowling`. Play test (Play Bowling): balls wait in
  the cups, lanes light with rune rings and flames, a round that ran out of time moved on, the giant pumpkin dropped,
  charged and got dizzy 4.1 m out, broke; 0 errors.
- To change a piece: edit `SlimeBowl_Kit.blend` (it's yours now: re-run the kit script only with `--force` if you want
  it rebuilt), run the export script, then `Build SlimeBowl Kit`.

## 5. Open

- DONE 2026-11-23 (K: PC, user: "add sounds, clean up"): strike = `Clear,_resonant_bell_1`, miss (a ball reached the rack,
  no strike) = Kenney `lowThreeTone`, played at the player (BowlingStage Strike/Miss Sound; Gate 2: Use Gate Run fills them).
  The 4 `Slime_Showdown_*` deleted (GiantSlimeSetupMenu no longer makes them). Giant pumpkin candies 42 (E2).
- The user's fixes to the kit (look, colours, sizes), then export + Build SlimeBowl Kit again.
- The deck's stone reaches 23.3 m but the lane's floor collider ends at 22.6 m (a ball rolling past the pins drops
  through the stone's last 0.7 m into the fall edge). Small; fix with a deck collider if it shows in the headset.
- (Done 01:40) Full GAMESTAGES run with the kit, `_claude_test`, strikes simulated 3 s after each rack: round 1 36 s,
  round 2 26 s, round 3 12 s; gate 2's own giant pumpkin; seed -> Rooftop_ON PG -> Whack 6; arrival to seed 109 s;
  fog back to 6-22 and the house colour; 4 gears set; 0 errors.

## 6. K: PC gate 2 session, 2026-11-23 morning: groundwork (no edits to the game)

- Pictures: `compare_concept_kit_unity.png` (concept | kit in Blender | Unity from the concept's camera | Unity from the
  island), `unity_concept_angle.png`, `deck_gap.png` (green = lane floor collider to 22.6 m, red = stone with no floor
  22.6-23.3 m, right in front of the pumpkin arch's portal). Scripts: `K:/WORK_2026/08_04/_claude/gate2_2026-11-23/`
  (`g2_look.cs` run by `gates_2026-11-23/run_test.sh`, `deck_gap.py` headless, `side_by_side.py`).
- Measured (editor, `_claude_bot`, chests skipped by the hook): card 2.5 s, start chest 3.0 s, round 1 at 4.8 s, first rack
  9.2 s into round 1 (14.0 s after arriving). Round 1 at 22 s: 59 particles, 3 lights, 2 racks. Round 3 at 20 s: 167
  particles, 5 lights, 4 racks, 5 flyers; at 35 s: 284 particles (budget 650), 4 racks, 4 balls; editor frame 8-9 ms avg.
- Brightness (0-1 mean): concept 0.30, Blender kit 0.17, Unity same camera 0.08 (fog off), Unity from the island 0.13.
- Seen: the start rooftop's tutorial boards stand on lanes 2/3 about 8 m out (thin slivers from above; the TELEPORT board
  behind the giant pumpkin in `unity_giant_pumpkin.png`): shared scene, the coordinator's. Gate Run's round start/won
  sounds are empty in all 3 gates.
- Waiting for the user's choices (model, flow, rewards, saving, ending).

## 7. Hand set up (2026-11-23 morning, K: PC; user: "no portals at the end, only fall edge, ball goes to fall edge =
## break ... wider path, bigger pins ... I set them up my style"; "Yes, one lane prefab")

- **One lane prefab:** `Prefabs/Bowling/Bowling_Lane.prefab` (made from lane 0 by `Tools > 429 Game > Bowling > Hand Set
  Up > Make One Lane Prefab`); the arena's 4 lanes are its instances (each keeps its turn, index and rune ring colour:
  Red/Blue/Yellow as overrides). The 4 lanes now share lane 0's small decorations. Undo: `Back To 4 Separate Lanes`.
  Arena prefab 704 KB -> 213 KB. Backups: `Exports/Gates/gate2/backups/` (the menus make one before each change).
- **Hand Set Up tick** on Bowling Stage (on): `Set Up Bowling Arena`, `Build SlimeBowl Kit` and `Remove SlimeBowl Kit`
  refuse to run (tested). Kit shapes now come in with `Hand Set Up > Import SlimeBowl Kit Pieces (no placing)`: import
  settings, the palette material, a prefab for every NEW piece; nothing placed or moved (the placed pieces are prefab
  instances whose mesh is the FBX's, so they change by themselves).
- **The lane's size is read from Unity, not from fixed numbers** (`BowlingLane`: Floor collider = width, start, end;
  Aim/slot 0 = head pin): the strike watch (PinSet: head pin = slot 0, half width = the floor's), the roll help
  (BowlingStage `mouthMargin` 0.4 m inside the floor's edge replaces `mouthSafe` 0.6), the giant pumpkin's lane runs and
  landing spot. Select a lane: green = its floor as the game reads it, yellow = the head pin line.
- **Fall edge = break:** a ball (not held) over any Fall Edge breaks at once (`BowlingBallSupply` Break At Fall Edge: a
  puff x1 and `pumpkin_explode_1`), a new one grows in a cup. `Fit Fall Edges To Lanes` re-fits the 12 boxes round the
  lanes' floors and the dirt (same boxes as before for 2 m lanes: checked).
- **Export fix:** `tools/export_slimebowl_kit.py` keeps a piece's Object Mode size/turn (was reset to 1/0 and lost).
  Tested: Lane_4m scaled 1.5 in X came out 3.0 m wide.
- Compile-checked (0 errors, runtime + editor). Play test (`_claude_bot`, `g2_hand.cs`, GAMESTAGES "Clean for Path 2"):
  lanes read 2.00 m, 2.40-22.60 m, head pin 20.80 m; a real ball rolled down lane 0 at 8 m/s reached the rack (miss: 0
  strikes, miss tone), ran on and broke at 22.6 m (`pumpkin_explode_1`, 4.9 s after the roll); a ball dropped beside lane
  0 broke in 0.11 s; rounds by the hook -> giant pumpkin -> 42 fountain -> Whack 6, 67 s; 0 game errors.
- **Next:** the user edits `SlimeBowl_Kit.blend` (wider lane, no portal, deck end), then: export -> `Import SlimeBowl Kit
  Pieces` -> the user sets the lane up by hand (Floor width, rails, slots, `Slime_Pin` Start/Full Size) -> `Fit Fall
  Edges To Lanes` -> Play test. Then the user's details on the flow.

## 8. Wide lanes + big pins (2026-12-02, K: PC side session; user's picks: lane 3.5 m, pins 1.5x, "arch, no glow")

- **Kit (Blender, headless):** `slimebowl_kit.py` run with new numbers (a patched copy, job folder) made 5 pieces again:
  Lane_End and Lane_4m 3.5 m wide (10 boards, was 6), Lane_Arrows spread x1.75, Trestle x1.75 wide, Deck = stone circle
  r 2.35 at 21.1 m cut straight at the wood's end (19.6 m) AND at the lane floor's end (22.6 m: the fall edge). The
  Pumpkin_Arch lost only its purple mist face (1 face, 9 triangles; sky shows through). Swapped into a COPY of the user's
  .blend (`K:/WORK_2026/08_04/_claude/gate2_kit_2026-12-02/SlimeBowl_Kit_wide.blend`; `SlimeBowl_Kit.blend` untouched;
  the copy's Sample_Arena still shows the old placements). Exported with the FBX's own Boss_Pumpkin (638 tris), not the
  .blend's newer one (1,146 tris on the bedroom atlas). Other 18 meshes identical (tris + size checked in Unity).
  Old FBX: `backups/SlimeBowl_Kit_2026-12-02_before_wide_lanes.fbx`.
- **Unity:** `Tools > 429 Game > Bowling > Hand Set Up > Wide Lanes 3.5 m + Big Pins (fit to the wide kit)`
  (`BowlingWideLanesMenu.cs`, re-runnable; undo `Back To 2 m Lanes + Small Pins`; backups of the 3 prefabs each run; it
  ends with Fit Fall Edges). Bowling_Lane: Floor 3.5 m wide (still 2.4-22.6 m), rail colliders +-1.70, kit rails +-1.75,
  slots 1.5x apart (head pin 20.2, rows 20.875 / 21.55, sides +-0.39 / +-0.78), Aim 20.2, Hover / Deck Light / Deck / rune
  ring (x1.4) 21.1, braziers + flames +-2.05, arch x1.5 at 23.35 (just behind the deck), small pumpkin (2.05, 21.8),
  chain rocks +-1.75, sparkle boxes widened. Slime_Pin: lands 0.99 x 0.36 m, grows to 0.54 x 0.60 m, hatch puff 0.5.
  Fall Edges: 3.5 m lanes, dirt 5 m. Scene not touched.
- **Play test** (`_claude_test`, deleted after; test player's health topped up): straight roll at 8 m/s on an empty lane
  3.2 -> 22.56 m in 2.4 s, broke at the back edge; centre roll at a full rack 5/6 (1 left) then a 2nd centre roll STRIKE;
  pocket roll (0.3 -> 0.2 m) STRIKE; roll along 1.4 m off centre passed the rack (miss) and broke at 22.47 m; angled roll hit
  the rail at ~12 m, rode it at 1.49-1.50 m, broke at 22.55 m; giant pumpkin finale: lands at 21.1 m, rolls to 3.9 m, leaps
  on, 6 lanes in 50 s. 0 game errors. One run reset to "Move to Fairy" while the test player stood still (round-1 divers).
- Pictures: `K:/WORK_2026/08_04/_claude/gate2_kit_2026-12-02/WIDE_before_after.png`, `WIDE_deck.png`, `wide/`.
- Not changed: Slime_Pin_Flyer (what hatches) keeps its size; BowlingLayout constants (only fallbacks now).

## 9. Rooftop kit gate at the lane ends (2026-12-02, K: PC side session; user: "I want the gate from rooftop kit, the
## more we can reuse the better ... those pumpkin gates")

- Gemini round 3 prompts + now-sheets: `Exports/Bowling_Concept/PROMPTS_v3.md` (user's first result = key art with
  bright stacked jack-o'-lantern arches).
- `Tools > 429 Game > Bowling > Hand Set Up > Rooftop Kit Gate At Lane Ends (instead of the pumpkin arch)`
  (`BowlingRooftopGateMenu.cs`, re-runnable; undo `Back To Pumpkin Arch (undo the rooftop gate)`; backs up
  Bowling_Lane each run). Bowling_Lane > SlimeBowl Kit: Pumpkin_Arch hidden (kept), new child "Rooftop Gate" = the same
  mesh (Gate.0, 1,506 tris) and material (Rooftop_Kit_Wall_Mat) as `Prefabs/Rooftop/Kit/Rooftop_Kit_Gate.prefab`, so a
  re-export or repaint of the rooftop gate shows here too. x0.75: 6.21 m wide, 4.78 m tall, opening 3.66 m over the
  3.5 m lane, turned 180 (faces the island), front face at 22.66 m (deck's back edge 22.65), feet at deck level.
  No collider, layer Default (the rooftop prefab's Wall-layer mesh collider is not copied), like the old arch.
- Play check (`_claude_test`, deleted): pictures in `K:/WORK_2026/08_04/_claude/gate2_kit_2026-12-02/GATE_before_after.jpg`
  (+ `gemini/stage_gate/`). The gate reads almost black in gate 2's night light and its towers float behind the deck.
  User's pick (2026-12-02): keep it plain (no pumpkins on the towers, no cube feet).

## 10. Clouds under the islands (2026-12-02, user: "put cloud under islands, all of them")

- `Tools > 429 Game > Bowling > Hand Set Up > Clouds Under The Islands` (`BowlingCloudsMenu.cs`, re-runnable: removes its
  own "Cloud Under ..." children first; undo `Remove Clouds Under The Islands`; backs up Bowling_Lane + Bowling_Arena).
  Every cloud = a copy of `Kit/SlimeBowl_Kit_Cloud_Puff.prefab` (504 tris, palette, no collider). Bowling_Lane (x4):
  "Cloud Under Deck" (x1.1, middle at 20.6 m, top -0.9 m: wraps the deck's lower half) + "Cloud Under Gate" (1.35 x 1.2 x
  0.85, middle 23.6 m, top +0.35 m: the gate's feet stand in it). Bowling_Arena X/SlimeBowl Kit: "Cloud Under Island
  1/2" (crossed at 45/135 deg, tops -1.0 / -1.3 m) + "Cloud Under Rock 1-4" (x0.5, top 40% up each floating rock).
  14 clouds placed in all (8 + 2 + 4) = +7,056 tris.
- Play check (`_claude_test`, deleted): `Exports/Gates/gate2/CLOUDS_before_after.jpg`. No cloud comes up through a
  deck top; the cloud behind each deck sits level with its back edge (balls roll off into cloud).

## 11. Bigger clouds, rooftop block deck, new ball vine (2026-12-02; user: "make the clouds bigger. Swap the Block_0 in
## Rooftop kit for SlimeBowl_Kit_Deck. Re-do the pumpkin vine for Bowling Pumpkin, the current vine looks sad.")

- **Clouds ~1.5x** (same menu, new numbers in `BowlingCloudsMenu.cs`): deck cloud x1.7 under the block's middle (20.2 m,
  top -0.9), gate cloud 1.9 x 1.5 x 1.1 at 24.0 m (top +0.3), island clouds x1.9 / x1.75 (tops -0.9 / -1.2), rock clouds
  x0.75. Re-running replaced the 14 old ones.
- **Block deck:** `Tools > 429 Game > Bowling > Hand Set Up > Rooftop Kit Block As Pin Deck (instead of the kit deck)`
  (in `BowlingRooftopGateMenu.cs`; undo `Back To Kit Deck (undo the rooftop block)`). Bowling_Lane > SlimeBowl Kit:
  SlimeBowl_Kit_Deck hidden, new "Rooftop Block" = Rooftop_Kit_Block_0's mesh (Block_0, 164 tris) + its 2 materials
  (Rooftop_Kit_Wall_Mat sides, Rooftop_Kit_Floor_Mat top), x0.62 = 4.92 x 2.48 x 4.92 m, 17.74-22.66 m along (back edge on
  the fall edge), top at -0.01 m (the lane's last 1.9 m of boards run onto it, 1 cm higher so they never flicker). No
  collider (the rooftop prefab's Box Collider on layer 31 is not copied), like the kit deck.
- **New ball vine:** `SlimeBowl_Kit_Vine.prefab` (the 8 sprouts on the island) now shows
  `Assets/Models/Gates/SlimeBowl/SlimeBowl_Kit_Vine_v2.fbx` (1,212 tris, was 248): thick ribbed S-curved stem from 3 root
  flares, a cup of 5 leaves holding the ball at the same 0.8 m, 4 big lobed pumpkin leaves to the sides/back (none in
  front of the player), 2 coiled tendrils, a golden flower with a glowing orange throat. Same SlimeBowl_Palette UVs,
  pivot and frame. Menu `New Ball Vine (lively, v2)` / undo `Back To Old Ball Vine (undo the new vine)`
  (`BowlingVineMenu.cs`). Its own FBX, so a later re-export of SlimeBowl_Kit.fbx doesn't touch it. Made by
  `K:/WORK_2026/08_04/_claude/gate2_kit_2026-12-02/vine2.py` (uses the kit generator's helpers + palette); the model is in
  `vine2/vine2.blend` there (append it into the kit .blend if wanted). The ground tendrils (Bowling_Vines, built by Set Up
  Bowling Look) are unchanged.
- Play check (`_claude_test`, deleted): `DECK_CLOUDS_before_after.jpg`, `VINE_before_after.jpg`, `VINE_v2_unity.png` here.

## 12. Low vine, balls on the dirt, tree-style growth (2026-12-02, second PC; user: "make the vine to go near to floor
## instead of growing high like a flower", picked "On the dirt"; then "check Pumpkin_Tree, see how normal pumpkin grow,
## reuse it")

- **Vine v3:** `Assets/Models/Gates/SlimeBowl/SlimeBowl_Kit_Vine_v3.fbx` (own FBX, mesh SlimeBowl_Kit_Vine, 1,234 tris, tops
  under 0.2 m), made by `tools/vine3_low.py` (headless; its model + preview stand-ins: `SlimeBowl_Kit_Vine_v3.blend`). A
  5-sided vine comes out of a dirt mound 0.57 m towards the island's middle, creeps along the dirt in an S and coils round
  the ball's foot (r 0.14 m); 3 big low pumpkin leaves (one behind the ball), 2 young ones, a gold flower with a glowing
  throat, a coiled tendril. Nothing spreads sideways near the ball: each approach stone is 0.48 m beside it (script
  checks: 0 vertices over either stone, 0 inside the ball).
- **Balls on the dirt:** the 8 cradles sit at the holder (0.00 m, was 0.83), the spots at 0.036 m: a ball lies in its coil,
  its middle 0.20 m up (was 1.03).
- **Grows like the Pumpkin_Tree's pumpkins:** the tree drops `pumpkin_growing` at a branch slot, Tween Scale 0.1 -> 1 over
  15 s, then a ripe Pumpkin_On_Tree takes its place. `BowlingBallSupply` now has **Growing Pumpkin** (= that prefab; only
  its mesh + material are used) and Growing From 0.1: the green pumpkin grows straight at the spot over Grow Seconds (3 s
  kept for the pace; the tree's 15 s would slow bowling), the hidden ball grows with it (solid, pushes things aside), then
  a puff and the orange ball is there. Empty field = the old growth.
- Menu `Tools > 429 Game > Bowling > Hand Set Up > Low Ball Vine On The Dirt (v3)` (`BowlingVineMenu.cs`) does all three;
  `New Ball Vine (lively, v2)` / `Back To Old Ball Vine` put the cradles back at hand height and clear Growing Pumpkin.
  Backups of both prefabs each run (`backups/*_before_vine.prefab`). Run once 2026-12-02.
- **Play test** (`_claude_test`, deleted; "Clean for Path 2", seeds by `GrowMore`, player kept alive): 8 balls grown under
  8 test crates (0.3 m, 3 kg): crates pushed aside at 0.37 m/s at most, every ball ripe on its spot (0.00 m off, ball pivot
  0.178 m) and still (0.00 m/s); grab, collider, renderer on; regrowth seen green -> puff -> ball; 0 game errors; editor
  frame 5.6 ms. Pictures: `VINE_v3_low_before_after.jpg` (+ `Documents/429R_claude_backups/2026-12-02/gate2_vine3/`).
- Seen, not changed: the round-1 divers' blasts at the island's middle throw balls off their cradles (they did at hand
  height too); an idle test player gets killed by them and the run resets to "Move to Fairy".
- Not done: the headset (picking a ball up from the dirt; the vines from 1.6 m).

## Headset checklist (draft)

- The card and the HUD line (STRIKES n/3, n/4) readable; chests land on the dirt in front of you.
- Balls lying in the low vines' coils on the dirt (v3): easy enough to pick up, don't roll off by themselves.
- The night look: bright enough? the violet fog, the flames, the rune rings, the pumpkin arches.
- Bowling feel at 18 m; balls rolling into the lane from beside its mouth; round 3's pops feel quick.
- Fighting what hatches while bowling (too many flyers in round 3?).
- The boss on the lanes: dodge the charge, punch it dizzy at the dirt's edge, bowl at it (10 a dizzy hit).
- Its candies land round you on the dirt; the seed in front; the rooftop after.
