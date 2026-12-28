# 429 | Rooftop Gamekit • The Moonlit Seed

Claude Code handoff • Visual upgrade only • PC VR • Halloween and Christmas

## Start here

Finish your current safe unit of work first. Read local instructions and inspect the active branch, git status, recent edits, Unity version and scene references. Coordinate a single writer for shared Unity assets. Preserve local work and .meta files. Implement the passes below in order, keeping each independently reversible. No publishing or pushing. Keep a short record in docs/429-rooftop-visuals.md with files, comparison shots, actual tests, unresolved conflicts and headset checks. Continue independent work when hardware is unavailable.

**Art direction.** From the south road, the player sees a warm little seed resting in a purple stone ring. Three unmistakable silhouettes rise beyond it. A pale sea of clouds makes the roof feel impossibly high. When the seed wakes, the clouds turn charcoal and amber light travels from the roots toward the threatened gates. At victory the sky clears. Use the same architecture for both visits. What changes is where the player looks.

**First playable milestone.** Make one excellent view from the south approach in the existing scene. Adjust the visible plaza, emphasize the seal and prototype one gate crest. Compare against an unchanged capture before expanding. Preserve the current low-poly proportions, pumpkin humor, chunky bevels and readability. No new objective or extra interaction.

## What the repository shows

Reviewed trantienhoan/429R default branch, Unity 6000.3.10f1. This is a source and serialized prefab review. Local changes, actual rendering, visibility and device cost need confirmation. Older plans sometimes describe earlier builds. Prefer current scene references and runtime observation.

| Kit or system | Take forward | Keep separate |
|---|---|---|
| Bedroom kit, Mini and Big | Bold shapes, readable corners, moving architecture reveals the next space | Keep RoomKit animation, exits and floor unchanged |
| Living room and Playroom | Use the same playful oversized props and story details at the perimeter | Let the open sky be the reward after the busy indoor lairs |
| Gate 1, witch and junkyard | Cauldron silhouette with a single curled handle and warm ember | Leave darkness and damage mechanics in the activity |
| Gate 2, Boxing | Paired oversized gloves tied over a short rope, red-orange | BoxingGateMenu borrows the plaza surface and pole kit. Never globally repaint them |
| Gate 3, valley and snowy bowling | Snowball rolling into a curved valley with two peaks, ice blue | SnowyBowlingMenu and BallValleyKitMenu inform the silhouette. Older SlimeBowl tooling says Gate 2. Confirm live mapping |
| Runner and the south arm | Long unobstructed approach and a recognizable return view | No fourth activity crest, new kiosk, barrier or arch across the road |
| Story and holiday overlays | Green for the actual route, purple for the magical seal, warm gold for the seed | ThemeGateSnowMenu handles intact and broken gate surfaces. Preserve Christmas decor, gifts and snow |

### Rooftop inventory

All 15 pieces listed in Assets/Scripts/Rooms/Editor/RooftopKitMenu.cs were found as prefabs under Assets/Prefabs/Rooftop/Kit/ with prefix Rooftop_Kit_. These are source pieces. Their presence in the library does not mean they are all visible in the scene.

| Pieces | Visual treatment |
|---|---|
| Block_0 | Keep 8 m footprint. Reuse shifted UV variants on arms. Soften small cracks if they compete with dropped items |
| Battlement_block_0, Battlement_block_1, Battlement_Corner_Long, Battlement_Corner_Short, Battlement_Gap | Keep wall heights and openings. Pick out top bevels against dark clouds. Keep the bases darker |
| Gate, Light_Pole | Frame the destination with a crest. Use emissive faces on existing fittings before considering light changes |
| Center | Preserve the ring, seal hole and planting interaction. Use one broad warm rim on the inner step |
| Cube_1, Cube_2, Cube_3 | Reuse as occasional corner clusters only where the current design already allows them |
| Glowing_Rock_1, Glowing_Rock_2, Glowing_Rock_3 | Check active instances first. Keep existing teleport overrides. Avoid scattering new glowing loot lookalikes |

Inspect Assets/Scenes/2 Game Scene.unity → Room_Bases/Rooftop_Base_Pos and Assets/Prefabs/Bases/Rooftop_Base_Kit.prefab. Read RooftopKitBaseMenu.cs and RooftopKitFitMenu.cs alongside the prefab. The base builder can recreate the kit from Rooftop_Base_Z. **Do not run Build Kit Rooftop on the working prefab as a first step.** Preserve hand edits, scene overrides and old fallback.

The kit has a 16 × 16 m plaza, short west, north and east arms and a three-block south approach reaching approximately z = −32 m in local space. Check actual transformed positions. The south gate is at the far end in the base builder. The tutorial's three stone locks and the four defensive pumpkin gates have different owners. Resolve gate IDs from actual paths and destinations before placing crests.

## Pass 0 • Establish what the player sees

- [ ] Inventory all local kits, including any added since the remote snapshot. Search Assets and Exports for Kit, Bases, Gates, Rooftop, theme packs and active stage spawners. Report each active prefab, owner, material users, theme overrides and rebuild tools. Flag inactive legacy alternatives separately.
- [ ] Capture matched views in both themes from spawn looking inward, the seal looking outward, each locked and open exit, the south road facing home, tree defence and the boss transition. Include a close view of a dropped candy and a teleport arc. Record headset height, exposure, quality, render scale and build.
- [ ] Check rendered surfaces in Frame Debugger. The builder places Plaza Cover 4 mm above the cubes with a 2.2 m radius opening for the ring. Trace Rooftop_Kit_Plaza_Mat, Rooftop_Kit_Floor_Mat, Kit Joints and the actual Christmas variants. Editing only the underlying blocks may do almost nothing.
- [ ] Measure the unmodified scene. The serialized base contains nine point-light components, eight at range 6.6 and one at 21. Verify active parents, shadows and per-eye costs in play. Component count alone cannot establish the bottleneck.

## Pass 1 • Make the floor and center readable

| Element | Starting swatch | Use |
|---|---|---|
| Broad paving | #666887 | Dusty blue-violet midtone, matte, broad planes |
| Seams and lower walls | #383955 | Soft shadows, narrow seams, no large black patches |
| Outer lip | #9996AE | Continuous edge visible against charcoal clouds |
| Seal | #B38AFF | Existing purple running light, kept local |
| Seed | #FFBD58 | Small, warm focal point, brightest during preparation |
| Calm clouds / storm clouds | #F0EDF9 / #252539 | Warm pearl and near-black violet with readable folds |

These are concept swatches for a headset comparison. Do not multiply an already dark albedo by the swatch. Inspect final lit values. Leave global exposure and other stages alone.

- [ ] Make a rooftop-only material variant using existing UVs and shader. Preserve the current radial paving and thresholds. Lift the darkest broad stone faces first, reduce competing crack contrast, retain subtle hand-painted bevel shading. Match visible joints and arm transitions. Avoid glossy highlights or fine repeated noise.
- [ ] Keep the existing center opening clear. Place a simple four-leaf seed motif in the paving using existing UVs or vertex colors on a local visual copy. Let each leaf point toward an arm. No extra coplanar disc, floating decal or physical lip. Leave the actual lid, running light and tree socket intact.
- [ ] Check the opening from the far south road and beside the ring. In preparation the eye should find the seed first. In tutorial the current fairy, weapon or story prompt should win. If the seed does not exist yet, keep the motif subdued. No fake collectible.
- [ ] Compare one gate crest with the original. Keep only changes that improve recognition without hiding the price board, portal countdown, fairy card or path.

## Pass 2 • Give each gate a recognizable landmark

- [ ] Use one small shared trim atlas or existing palette. Start with one chunky 0.7–1 m wide crest per destination, sized in world space after parent scaling. Mount on existing side masonry or a stable trim anchor outside the opening. Check near and far views. Avoid thin floating outlines, text-only labels and reliance on color.
- [ ] Locked shows a subdued emblem with the real price and lock unobstructed. Available adds a warm edge. Selected gives one short highlight and yields to the existing green path. Match the actual game state. Never imply a locked gate is open. Keep silhouettes identifiable in grayscale.
- [ ] During defence hide leisure signage. If an existing event identifies the attacking gate, briefly brighten only that gate's existing trim. Otherwise omit the cue. Never infer an attack from distance or invent a warning timer. Hide attached visuals before gate fragments detach.
- [ ] Leave the south exit and Runner clear, including sinking bars, teleport access and return sightline. Check RooftopStartExits, GreenPathRun, BackRoadRunner and tutorial furniture. Do not attach static decoration to moving exit segments.

## Pass 3 • Sky and changing mood

First inspect installed cloud code. The earlier CloudSea429 prototype targeted Bedroom and Livingroom Floor Edge Fade only. Its installer does not target this rooftop. Its opaque sheet can conceal falling objects. Do not run that installer on the roof or assume it is installed.

- [ ] Start with a stationary low-poly annulus or distant cloud banks below and beyond the walkable roof, with an open center and a softly shaded horizon. Fit the opening to the entire cross including the long south arm. Check below-edge sightlines, the back road extension, death falls and the roof break. Prefer an existing sky treatment if it achieves the same depth.
- [ ] Use one baked cloud shading texture, a simple unlit tint and no physics, shadow casting or receiving. Avoid stacked transparent quads, volumetric raymarching, camera-following geometry and scrolling horizons. Test stereo depth and far clipping. If gaps expose the void, reshape the bank before adding more layers.
- [ ] Add at most one distant landmark for the first comparison, such as a crooked turret with a tiny warm window under a pale moon. Keep it off the central boss silhouette and away from aiming lanes. Remove it if it looks reachable or distracts from a gate.
- [ ] Blend over roughly 2 seconds using the existing encounter state. Calm is white, fighting is near-black, with lighter folds so edges stay visible. Apply current state immediately on interrupted loads. Ignore idle enemy props, unrelated gate sessions and corpses. No automatic darkness simply because the rooftop loaded.

| Actual state | Visual response |
|---|---|
| Tutorial or idle hub | Pearl clouds, bright stone, readable gate crests. Follow existing story focus |
| Quiet return or checkpoint before planting | White clouds, warm seed, gentle rim. Allow unlimited rest |
| Planting | One short pulse from the seal, then stop. Wait for combat to darken clouds |
| Defence | Charcoal clouds, preserved floor brightness, readable attackers and drops |
| Boss handoff | Let existing roof break and boss reveal lead. Hide visuals with the original roof. Avoid a white flash between linked combat phases |
| Victory, exit, reset or pooled reuse | Restore calm where visible. Clear tint, signs, effects and event subscriptions |

If the shorter Adventure route is installed, verify both gate and campaign returns. The older gate fitter references Whack 6. Confirm the physical defence gates still rise when that stage is skipped. Report a missing gameplay signal separately. Do not restore mandatory barrels or change GAMESTAGES to drive art.

## Pass 4 • Integration and seasonal polish

- [ ] Keep visual assets isolated under a new rooftop-specific folder following local conventions. Prefer a small prefab child and a controller that reads existing signals. Apply changes to the rooftop instance only. No global shader parameters, per-frame scene scans, repeated material instantiation, extra cameras or per-frame allocations.
- [ ] Provide editor Preview, Apply or Refresh, and Remove actions if rebuilding is part of the existing workflow. Resolve anchors and theme bindings before writing. Abort cleanly if ambiguous. Use Undo where supported. Refresh twice must produce one set of visuals. Restore original material slots and references on removal. Test a rebuild on a disposable duplicate.
- [ ] Preserve Christmas material swaps and snow on gate pieces. Use warm gold window light, a frosted crest edge and a cooler floor for Christmas. Retain violet stone and amber pumpkin accents for Halloween. Keep the center legible against white snow. Check Halloween → Christmas → Halloween without restarting. No duplicated lights or stale snow.
- [ ] Confirm the roof's existing renderer shutdown also hides new banks, signs and accents during Info / End. Keep all added art out of collider, teleport, fall, NavMesh and damage systems. Preserve original mesh readability. Leave saves, story timings, purchase flags, rewards, difficulty, enemy spawns and XR tracking unchanged.

## Pass 5 • Acceptance and rollback

- [ ] Compare matched headset captures and three repeated runs per heavy case on the same PC, headset, refresh rate and quality. Measure CPU main/render threads, GPU frame time, p95, dropped or reprojected frames, draw calls, overdraw and GC allocations. Include peak defence, holiday snow and the boss transition. Separate load spikes from steady play.
- [ ] Proposed starting limits are zero additional realtime lights, zero new shadow casters, zero steady GC from this feature and at most 0.3 ms additional p95 GPU time with no new missed frames. At 90 Hz a whole frame is 11.11 ms. Use the actual headset rate and preserve existing headroom. These are targets, not measured results.
- [ ] If performance misses, remove distant props, simplify the cloud shader or area, then disable animated accents. Retain the local floor improvement and static silhouettes. Test effects independently. Keep a cheap fallback with the original sky.
- [ ] Ask a fresh player to point to boxing, find the seed when prompted, identify the safe floor edge and locate the next threat. Repeat from seated and standing heights in both themes. Record hesitation and wrong turns. If the player follows a decorative light instead of the story path, dim that light.
- [ ] Test all three locked and unlocked approaches, Runner out and back, Adventure return, gate return, resume before planting, defence, gate break, death/retry, boss reveal, victory and scene reload. Verify Boxing flooring and bowling arches match baseline. Check both eyes for shimmer, clipping, doubled edges and glare.
- [ ] Deliver a before/after contact sheet, the kit inventory, changed paths, measured results, remaining headset checks and exact rollback steps. Never report an unrun test as passed. If an asset is being edited elsewhere, finish independent work and identify the specific integration still pending.

**Definition of done** — A player returning tired can tell where to rest, where to plant and which activity is which. During combat the roof stays readable even when the clouds go black. Nothing new demands another swing.
