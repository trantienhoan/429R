# 429 • Dreamland
## Claude Code implementation brief

Build the full optional VR playground in 429R. All phases below are in scope. First make a small playable version, then keep going through the remaining phases. Work in the current Unity project. Read its local instructions and protect unrelated changes. Keep a short checklist in docs/Dreamland-progress.md with phase, files, actual tests, remaining headset checks and next action. Resume from that file after context resets. No publishing or pushing.

> **Changed by the owner, 29 December 2026:** the way in is a surprise now. It opens once a save has finished one real round at each of the three gates, won or lost. This replaces "available during the first session" and "no compulsory unlock" below, for the entrance only: inside Dreamland nothing is locked or scored. See [the unlock brief](../plan/game/429-Dreamland-Unlock.md).

**The promise** — A player can spend 30 seconds feeding a tiny pumpkin or 30 minutes fishing under the stars. Both are complete visits. No countdown, forced objective, enemy attack, death, score, currency, daily chore or compulsory unlock. The best moment might be watching a giant sleeping cloud whale drift over the campfire.

**First minute** — A curled-up pumpkin snores beside a short wooden bridge. Touch its glowing moon charm. Fade in facing a warm campfire, a tiny hungry pumpkin and a bowl of candy. Feed it and watch it grow, hiccup and shrink. Beyond it, a luminous bobber dips into the clouds. The player decides where to go. The return arch stays easy to find.

## Project map and integration decisions

Reference checked on trantienhoan/429R main at 74c6b17f. Confirm local changes before editing. Paths below are relative to Assets/Scripts. Names for new code and numeric settings are suggestions.

| Inspect | Decision |
|---|---|
| Story/StoryStart.cs and Story/StoryFairyBoard.cs | Support First Meeting, Fairy Gone and Fairy Free. Add an independent rooftop entrance available during the first session once the intro releases control and before committing to a run. Add a Dreamland picture card when the free Fairy's board exists. Keep existing gate purchase checks, arrows, dots and The Path intact. |
| Gates/GateRun.cs, Gates/GateExit.cs and BallValley/BallValleyGate.cs | Use a separate destination. Never set Gate_N, Cube_N or seed flags, spawn round chests, invoke a finale, or route through tree defence. |
| Save/SaveManager.cs and Menus/PauseMenu.cs | Saves can occur on changes, pause and quit. Keep all island props, scores, catches and food outside campaign inventory and progression throughout. Never overwrite a save to undo Dreamland changes. |
| PlayGround/CauldronDefence.cs, Bonus/PaintBeesRound.cs and Bonus/SparringRound.cs | Reuse presentation, props and useful input patterns. Leave round control, attack logic, timers, points and rewards behind. |
| Audio/MusicPlaylist.cs, Audio/PlaylistPlayer.cs, VFX/FireworkShow.cs and VFX/FireworkSounds.cs | Reuse owned clips, playlists, particle assets and sounds. Trigger individual effects independently of win events. |
| Testing/Editor/PlayThroughBot.cs | Follow its isolated test-save pattern. Keep existing main and gate runs intact. Never exercise destructive tests on real slots. |

## Phase 0 • Trace the route

- [ ] Check Unity version, URP, XR rig, active build scene, GAMESTAGES startup states, pause, Re-Dream, checkpoint restore, story triggers, teleport surfaces and stage cleanup. Find a safe idle rooftop point for each story state. If a checkpoint bypasses the roof, preserve the resume flow.
- [ ] Inventory available prefabs, clips, materials and license-safe music. Check for the earlier CloudSea429 prototype locally. It was delivered separately and may be absent. Use simple project-style stand-ins for missing art and list the replacements. Never block a playable feature on artwork.
- [ ] Record a baseline in a test profile. Capture rooftop frame timing, active listeners, rig count, inventory, health, checkpoint, unlocks, gate flags and active scene. Record a normal route through each gate for comparison where possible.

## Phase 1 • A safe round trip and one delightful interaction

- [ ] Prefer a self-contained Dreamland root prefab in the existing gameplay scene at an isolated location verified against other stages. Reuse the current XR Origin, hands, camera and listener. If global scripts make this unsafe, isolate the island additively with explicit ownership. Document the choice.
- [ ] Implement one session owner with Outside → Entering → Visiting → Leaving → Outside. Reject double activation. Enter only from idle rooftop, never mid-fight, intro, checkpoint transition or gate countdown. Use existing fades and rig relocation with head offset and floor height preserved. No forced head motion.
- [ ] Keep campaign equipment safe. Resolve held items before travel using existing release/stow rules. Suspend only relevant rooftop triggers, hazards, stage timers, audio and story actions. Preserve their prior enabled states. Do not pause the whole simulation. Prevent global pickups, damage, EXP, achievements, loot and enemy detection from reacting to island props. Review tags, layers, child FSMs and global listeners.
- [ ] Build the sleeping pumpkin entrance, return arch and pause-menu Return to Rooftop. On exit release island grabs, cancel callbacks, remove island objects, restore lighting, audio, locomotion, input and suspended state, then return to a clear marker outside the entrance. Support failed entry, pause, Re-Dream, scene unload and quit without duplicate state. Reload at the normal campaign checkpoint.
- [ ] Add the first candy bowl and tiny pumpkin. A hand-fed candy causes one happy reaction, brief growth and a soft hiccup. Refill the bowl locally.

**Pass** — Enter, feed, pause, leave and enter again. No duplicated rig, lost gear, altered campaign progression, repeated intro or automatic gate start. Exit remains usable if a toy is held. Keep this working after every phase.

## Phase 2 • Make the island worth staying on

- [ ] Start with a 28 m diameter floating island. South holds the entrance, return arch and gramophone. Center holds the giant magical tree, cushions and campfire. North opens onto a moonlit fishing pier. West holds the cooking hearth and creature garden. East holds the physics range. Put a firework launch stand on the outer east edge, facing away from the tree and pier.
- [ ] Keep warm lanterns, mushrooms, flowers, fireflies, distant island silhouettes and a large moon visible around the tree. Preserve a clear moon view from the seating area. Use a bright, cozy, low-poly Halloween look with readable paths. Give the pier solid edges and visible boundaries. Offer teleport and existing movement options. Recover out-of-bounds players gently at the last safe spot.
- [ ] Build a stationary white cloud sea with lavender shadows, one cheap opaque unlit surface and a few static puff meshes near the rim. If adapting CloudSea429, decouple it from FloorEdgeFade, enemy scans and combat tint. Keep it visible and peaceful in all weather. Give fishing its own analytic cloud-height plane. Clouds are never walkable.
- [ ] Gramophone accepts physical records for cozy Halloween, Christmas evening, piano, lo-fi fantasy, fireplace with rain, and silence. Crossfade on swap. A separate tactile dial selects sunset, moonlight, gentle snow or starry night. Use local particles and shared lighting presets. Preserve user volume settings. Provide an ambient mute and a quieter effects option.
- [ ] Animate a huge sleeping cloud whale with a slow tail, soft breathing and an occasional tiny puff. Use a simple low-poly model and distant path. First pass after about 60–90 seconds, then irregularly. No camera takeover, reward or popup. Add an editor preview button.

**Pass** — All records and sky settings work independently. Sit through a whale pass. Leave during snow and verify the original rooftop environment and soundtrack return.

## Phase 3 • Physics playground

- [ ] Provide a baseball launcher with a bat, bottle targets and a toy shooter, stackable blocks, a trampoline for loose props, a giant elastic slingshot and endlessly replenishable breakable furniture. Include a clearly marked restore button.
- [ ] Start the launcher only on request. Offer slow pitches, manual single shots and an obvious stop. Preview slingshot direction and cap launch speed. Never propel the player, held props or pets. Recycle debris and out-of-bounds balls. Restore only this station and defer resetting held props until released.
- [ ] Inspect Weapons/Grenade.cs, Enemies/BoxBomb.cs, Combat/EnemyHitDamage.cs and prefab FSMs. Build harmless variants before activation. Exclude real grenade, ambush, loot and player damage behavior. Preserve XR grabs, impact sounds and haptics.

**Pass** — Catch a pitch, bat it into bottles, bounce a block into a stack and restore the range 20 times. No damage, item farming, unbounded debris or reset that pulls something out of a hand.

## Phase 4 • Campfire cooking and creature garden

- [ ] Roast a marshmallow on a stick through raw, golden and burnt states. Overcook it and a tiny soot creature pops out. Candy tossed into the campfire produces matching smoke. Let players retrieve fresh supplies without cost.
- [ ] Make freeform cauldron cooking data-driven. Start with pumpkin + candy → giggling pudding, berries + marshmallow → pink puff cake, mixed candies → rainbow soup. Other mixtures make a funny edible mystery stew. Show a preview through bubbles and colour. Scoop, serve and feed friends. No failed recipe or mandatory tutorial.
- [ ] Give each friend one distinctive interaction using shared idle, approach, react and return behaviors. Spider retrieves a tossed stick and offers it back. Cockroaches race along a short marked track on a bell tap. Paint Slime adopts the last dipped hand colour. Pumpkin Boxer offers harmless glove taps and starts gentle sparring only after a fist bump. Ghost Balloon follows until waved off. Baby Pumpkin Boss accepts candies, grows briefly and shrinks.
- [ ] Allow petting and feeding. Keep friends outside head space and teleport destinations. Give them a rest spot and a recall bell. Stop a race or sparring when the player walks away. Keep toy sparring free of damage, pushback and forced movement.

**Pass** — Try every friend, interrupt each interaction, switch stations and return. A lost stick respawns. A creature never blocks the exit or enters campaign enemy counts.

## Phase 5 • Firework workshop

- [ ] Pick a rocket body, dip its tip in up to two paint buckets and snap on a star, ring or pumpkin burst cap. Show the selected colours on the rocket. Carry an ember from the campfire or use a seated-accessible lantern at the stand.
- [ ] Light the fuse only when docked. A short sparkling trail leads to an upward flight and a matching burst. Support a small three-rocket sequence. No blast force, camera shake, damage, victory music or reward. Keep effects away from faces, limit flash intensity and add a reduced-effects setting.
- [ ] Share the paint palette with the slime and candy smoke. Let the player launch the same colours they just painted onto a friend.

**Pass** — Alternate colours and shapes, launch a sequence, leave mid-flight and return. No delayed explosions on the rooftop or accumulating particle systems.

## Phase 6 • Cloud fishing, the signature activity

- [ ] Place a rod and a seated-height rod rest by the pier. A wrist flick casts, with a simple trigger alternative. Show line and bobber against the clouds. Use a short rendered curve and a controlled arc instead of a chain of physics joints.
- [ ] Idle → cast → float → nibble → reel → reveal → keep or release. Try a 4–10 second wait with ripple, bobber movement, a chime and optional haptic tap. The catch waits patiently. Reel with the other hand or hold a button one-handed. Dropping the rod cancels safely. Never pull the player.
- [ ] Implement all seven catches with adjustable weights. Suggested starting weights sum to 100.

| Catch | Weight | Moment |
|---|---:|---|
| Pumpkin fish | 30 | Flaps in the hand, then swims in a little cloud pond |
| Sleeping slime | 20 | Snores until gently petted |
| Old boot | 16 | Squeaks when squeezed, doubles as a fetch toy |
| Treasure chest | 12 | Opens to reveal a temporary island toy |
| Oversized cockroach | 10 | Waves its legs and joins the race |
| Miniature Pumpkin Boss | 7 | Begs for candy and makes a tiny roar |
| Firework bomb | 5 | Turns into a harmless sky burst when released or docked |

- [ ] Offer petting for live catches, throw-back release with a cloud splash, and three display nests for keeping favourites during this visit. When full, let the player choose a swap or release. Never silently discard a favourite. The firework bomb remains inert while held or displayed. Add a forced-catch test for each outcome.
- [ ] Session-only keepsakes are the initial scope. Label them clearly. Permanent collections would require a separate save-design decision. Never give campaign currency, chest seeds or boss credit.

**Pass** — Test all catches, both control styles, dropping the rod during every state, switching hands, a full display, throwing a catch back and leaving mid-reel. Verify one catch per cast and no orphan line or bobber.

## Phase 7 • Integration, comfort and performance

- [ ] Build one memorable chain across activities. Catch a sleeping slime, wake it by petting, feed it rainbow soup, then use its colours for a firework. All parts still work independently. Leave a quiet view from the cushions for players who ignore every toy.
- [ ] Make interactions reachable seated and standing, left- or right-handed. Offer near grab or an accessible alternative to bending. Keep a physical and menu exit. Never require lying down. Use icons plus sound or motion for cues. Verify both eyes and tracking recenter.
- [ ] Start with adjustable caps of 24 awake loose props, six active friends plus one transient catch, three concurrent rockets and one fishing line. Refill from pools or bounded sources. Never reclaim held items. Use dormant display poses for kept catches. Sleep distant AI and launchers without losing player creations. Prefer baked lighting, emissive lanterns, shared materials and pooled effects. Avoid volumetric clouds, scene-wide scans each frame and continuous dynamic shadows.
- [ ] Profile on target PC VR hardware at the same refresh rate and render scale as baseline. Compare idle rooftop, idle island, busy playground, fireworks in snow with active friends, and rooftop after ten visits. Record CPU and GPU frame times, missed frames, allocations, object count and memory. At 90 Hz the entire frame budget is 11.1 ms, at 72 Hz it is 13.9 ms. Use the actual headset target. Aim for zero recurring managed allocations from idle island scripts and no growth after warm-up. Lower distant effects first if over budget.
- [ ] In an isolated profile exercise all three rooftop story states, locked and purchased gates, the Fairy card, pause/resume, quit/reload, Re-Dream, repeated entry, held objects and rapid exit. Compare campaign fields before and after, allowing normal timestamps. Run main story and all three gate regressions. Check both themes. Report any tests that need a headset or Unity separately.
- [ ] Add repeatable editor tools under Tools > 429 Game > Dreamland for build or refresh, validate references, preview whale, force catches, reset toys and remove integration. Keep preview actions transient. Rebuild twice without duplicate roots or listeners. Preserve hand-placed adjustments and unrelated scene edits. Use prefab and serialized APIs rather than hand-editing PlayMaker YAML.

## Delivery

For each phase, record changed assets, play instructions, tests run, results and remaining issues. If Unity is unavailable, perform static checks, prepare editor validation and continue independent work. Never claim a headset pass from source inspection. Keep incomplete features out of normal player flow behind a development switch until the round trip works. Include a concise final handoff with setup, tuning locations, missing art or audio, rollback steps and measured performance. Finish all seven phases after the initial trace. The first playable build is a checkpoint, not the end of the assignment.
