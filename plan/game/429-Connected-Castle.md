# 429 • The Connected Castle
## Adventure implementation brief for Claude Code • 31 December 2026

**First playable milestone** — Walk from Storage into Bedroom holding two objects. Watch the door seal behind you. Choose a hat with both hands occupied. Spot the hopping head hiding in the Bedroom. Finish the encounter, collect its Seed Piece and see the next door unlock. Prove this before expanding to the courtyard.

Place this brief in plan/game/ in the active 429R checkout. This is a design specification based on the owner's decisions and prior project reports. The live Unity scene was unavailable for this review. Verify actual FSM names, IDs, counts, variants and call order before editing. Numerical tuning below is a starting proposal.

**Changed by the owner later the same day** (newer than the text below, so it wins):
- **A dark hallway between two rooms**, with a few lights hanging on the wall that lead to the next room. It replaces "No long empty corridors" and the dark next room seen straight through the open door.
- **The hallway is the loading place and a rest.** The room behind shuts as the player enters the hallway. Near the next room, the old room is cleared and the new one is brought out and starts. In the next room, its door shuts.
- **The light turns red** when enemies come and the battle song starts.
- **Every door is one single door in a door frame.** Not two side by side.
- **The Bedroom is empty when the player comes in.** First the runner snowball head (`Pumpkin_5` here, 3 and 7 in other rooms), then the hat table, and the furniture with the hat. It replaces the furnished dark room and "hats first".

## 1. Locked design decisions

- One connected castle floor around a courtyard, with every main room's architecture already in place on arrival. No ordinary room-to-room teleport, fade to black or moving floor. The Green Path takes the Knight from the rooftop to the castle. The completed Seed enables the journey back for planting, tree defense and the existing finale.
- Every main room has exactly one correct forward exit. Its lock depends on that room's actual Piece of Seed pickup. A revealed or spawned piece alone is insufficient. Use the existing non-grabbable, non-throwable collection logic. Never require the Knight to hold, throw or insert the piece.
- The next room looks dark through the open door. The player can peer inside, hesitate or step back. Once fully inside and clear of the door, the entrance closes, locks permanently and the previous room is retired. This supersedes the earlier free-backtracking idea.
- The Knight keeps what is in both hands. Only the active room can spawn enemies. All ordinary furniture should break. The progression door cannot be destroyed. Repeated deliberate hammering on a locked forward door secretly calls giants. No hint, tip, tutorial, warning text, meter, achievement description or loading-screen spoiler.
- Keep existing run power, permanent armor, consumables, choices, eligible bonus activities and seasonal variants. Preserve the three independent gates and unrelated modes. Do not restore old challenges or mandatory rest prompts.

## 2. The place and its story

The Knight is recovering the Green stolen from the Fairy. Make the courtyard visible from every wing. Use a dead clover-shaped fountain with four channels as a common landmark. Each main pickup permanently lights the corresponding wing and sends a pulse into its channel. At four pieces a column of green light reaches the rooftop. A player can look across the courtyard and see how far they have come.

Use a fixed loop-shaped building with a one-way playable route. The fourth wing faces the first across a sealed wall. No shortcut through the courtyard. Courtyard windows are recessed architectural arches with a grille or high sill, no walkable or teleportable courtyard surfaces. Show cheap silhouettes behind windows across the garden. Never show a previous room emptying. A lit window and an occasional shadow can sell a whole wing.

| Wing | Room and purpose | First reveal | Example variations |
|---|---|---|---|
| West | Storage teaches searching and breaking | A lid rattles, the head hops between several believable stacks | Box Mountain, barrel ambush, displaced packages |
| North | Bedroom rewards attention | A hat choice lights the bedside lamps. A pillow slides and a head ducks away | Decoys, hiding among pillows, wardrobe escape |
| East | Living Room rewards using the surroundings | A moving curtain or chandelier reveals troops behind the sofa | Dining ambush, spider barrels, break cover to expose a guard |
| South | Playroom tests skills learned so far | A toy tower wobbles and the final thief peeks out | Toy fortress, short chase, compatible existing finale |

Keep the first build fixed. Randomize an authored furniture layout, hiding routes, props and encounter per wing after the prototype passes. Avoid the previous run's exact combination when possible. Later vary the courtyard by rotating or mirroring validated wing arrangements. Keep doorway alignment and room purpose intact. Do not add extra mandatory fights to extend travel.

### Spatial kit

Measure current room footprints, tallest giant, XR rig, widest two-handed weapon and NavMesh agents. Author entry, forward exit, optional secret wall sockets, courtyard view, table, piece recovery point, head hiding spots, enemy entry points and no-spawn entrance zones in room-local coordinates. Start with a 2.2 m clear door and a 2–3 m deep entry bay, then fit to real assets. Keep floor heights flush. Use a shallow bend or short wall return so players see darkness and a silhouette through the frame. No long empty corridors.

## 3. Build the shell once, wake one room at a time

Build the floor plan while the rooftop and Green Path are active. Preplace lightweight floors, walls, ceilings, simple trims, doorway frames, lock colliders, structural collision, window views, lighting anchors, marker transforms and a simple courtyard. Include closed sockets for unused secrets. Keep floors and safety walls collidable from the start. Only the active route is reachable. Resolve all candidate layouts using a saved run seed. Architectural placement never depends on a hat choice.

| State | What exists | What runs |
|---|---|---|
| Dormant | Architecture, sealed exits, safe colliders | No AI, spawns, particles, item scripts or room music |
| Dark preview | Visible shell, dim floor edges, window light, stable furniture silhouettes and prepared pool references | Safe entry and navigation only |
| Arrival | Door sealed, safe standing area, table or first clue | Choice and arrival logic, no hostile attacks |
| Active | Selected props, interactions and encounter | One room's encounter, audio, enemy AI and optional noise response |
| Piece available | Reward and pickup, local exploration | No forward unlock until pickup |
| Cleared | Lit forward lock, remaining loot and secrets | Local exploration and exit preparation |
| Retired | Shell, closed door and cheap courtyard facade | No old gameplay or simulation |

Reserve active and preview content pools. Prepare visible props out of sight before unlocking. Choose hats that share the same large furniture footprint. Alter small props, enemy mix, clues and rewards after selection. Prewarm behind real cover. If a visible object needs to appear, use a deliberate magical reveal. Never instantiate furniture around the player's body or hands. Don't rely on darkness to conceal objects popping into existence.

Keep large surfaces dimly legible and the threshold lit. Never darken the headset, override head motion, auto-turn the player or change camera height. Use existing locomotion and short-range XR teleport for accessible movement. Do not permit teleporting past the safe entry trigger.

## 4. Exact handoff rules

1. **Resolve the objective.** The existing encounter emits its normal success signal once. Reveal one accessible piece. If the reward container is destroyed or the pickup falls outside the room, restore the existing uncollected pickup at its recovery point. No additional credit.
2. **Collect the piece.** Accept the existing pickup callback only for the expected run, room and piece. Store it once. A clover on the door fills, the bolt turns and the courtyard lights. Do not spend the piece on the door. Let the Knight finish looting or visit secrets before leaving.
3. **Prepare the next wing.** As soon as the shell and safe entry are ready, let the unlocked door crack open and respond to a push or normal approach. If the player's hands are full, approach alone must work. Never unlock via damage, even from a legendary weapon. If preparation fails, use a validated simple layout before allowing passage.
4. **Observe the crossing.** A hand, weapon, flying box, head lean or remote grab cannot trigger a transfer. Track the locomotion body's room membership and the tracked headset's horizontal position using the game's XR rig. After both clear the door sweep by a small tested margin for about 0.25 s, attempt closure. For room-scale offsets reconcile the body proxy with the tracked head using existing locomotion logic. Test seated play and a player walking physically away from the rig origin. Accept valid XR teleport into the arrival bay through the open door.
5. **Protect hands and close.** Mark held objects as protected before any cleanup. Use a split sliding or retracting door for the prototype. Pause closure if the player is in the sweep. A long held prop can temporarily ignore only the moving leaf while crossing. Restore collision when clear. Never force release, push the camera or destroy the item. Gently clear abandoned debris after a short delay. Retreat before full closure cancels the transfer and restores the previous interactive state.
6. **Commit at full seal.** Close the previous navigation link, lock the rear door silently, finalize item ownership, transfer the active room ID once, invalidate old callbacks and record the new arrival state. The old room can now be cleaned up. If the animation jams, verify clearance and snap to a safe sealed pose or reopen and retry. Never trap the player in a dark inactive room.
7. **Reveal the next room.** Let a warm light trace from the door to the table or a nearby clue. Start this while the previous room returns objects to pools in small batches. Do not wait for every broken splinter. Aim for a readable reaction in under 0.5 s, subject to profiling.
8. **Start gameplay once.** On a choice room, wait for the existing selection to resolve. On other rooms begin the appropriate opening. Only then arm hostiles, the chase and the noise listener. Use the current room's safe encounter start signal. Do not ambush someone using a menu or watching a reward.

### Carried objects

Use XR selection ownership, including two hands on one item, sockets and held child assemblies. Keep the same object instance where practical. Preserve durability, charges, ammo, enchantments and hand attachments. A dropped or thrown object in the new bay before closure stays there. Reconcile ownership again at the instant of sealing. Free objects left behind can retire. Do not despawn an old room root while selected children still belong to it. Handle a release on the exact closing frame and restore temporary collision filtering on interruption. Prevent remote grabs after sealing, projectile damage through the lock and stale pool callbacks reclaiming carried items. Carry is guaranteed through interior doors. Preserve the existing rooftop transfer rules unless explicitly changed.

## 5. Hats, heads and the room rhythm

Use the existing hat schedule and reward counts. The default sequence for a choice room is door closes, table lights up, hat selected, room reveals, hopping thief starts. A visual tease can precede the table. Let a shadow dash under the bed or the hat wobble. Do not spawn a damageable target or run its reward timer before the choice is committed. If the room has no choice, the real head may appear first. Keep the opening varied.

- Confirm actual prefab mappings for pumpkin_3, pumpkin_5 and pumpkin_7 and both themes. Preserve existing all-damage reactions, instant-kill outcomes, candy drops and once-only progress. Avoid spawning a second head when the room is already running its chase.
- Keep a usable path between at least two hiding spots. Revalidate hiding positions after furniture breaks. If all cover goes, let the head make a desperate dash. A head that falls out of bounds is recovered, never credited as a kill.
- Allow selection while both hands hold items, using the project's existing pointer or a deliberate tap with a held prop. Ignore incidental debris and resting overlaps. Select once. The hat table is breakable too. If smashed before selection, leave the choices hovering over the debris at the same safe location. If both hats become unusable, restore the same offers. Breaking the table gives no duplicate roll or payout.
- Preserve magic candy, shop, healing and bonus choices at their normal milestones. Use compact alcoves and pedestals off the walking line. Avoid stacking multiple boards at entry. No forced rest. Let the last collected piece reveal the portal while optional interactions remain available.

## 6. Secret and danger doors

One correct forward exit per main room. The rear door remains sealed and never counts as an alternative forward exit. Optional cracked doors lead to pockets attached only to their parent room. A skull-marked door may lead to a tougher optional encounter. Start with 1–3 secrets per run, allowing two in one room. Guarantee at least one on the normal full route. This distribution is tuneable.

- Locate doors behind paintings, movable cabinets and breakable shelving. Use a hollow knock, a strip of light or an escaping bug. Keep important doors readable from seated height.
- A player may discover and break the cover early. For the first version let a temporary inner latch clear when the parent objective is safe and its Piece has been collected. This prevents two live encounters at once. Do not call giants for hitting a secret door.
- Entering a pocket temporarily suspends the parent. Keep its remaining loot and broken state. Seal its entrance during an active optional fight if required, with an authored exit on success or recoverable failure. Return through the same opening. Never retire the main room on a secret crossing. Retire both only on the main forward seal.
- Examples include a barrel maze with one prize barrel, a hidden armory, silk nursery or candy pantry. Save one payout per secret. Audit legacy secret Seed Piece rewards. Keep any bonus seed value separate from mandatory progression, or convert it to an approved comparable bonus. Never let a secret unlock a later main door.
- Keep truly lethal legacy doors out of the mandatory route and visually distinct. Do not introduce random instant death for guessing which door leads forward.

## 7. The secret giant response

The joke is that the castle heard you. Build this entirely through physical reactions. No instructional text, arrow, tip or separate UI.

- Listen only on the still-locked forward progression door of the active main room after arrival. Count intentional player attacks on the lock or leaf. Ignore rear doors, incidental touches, door physics, enemy attacks, chain effects, companion damage, splash, resting held weapons and persistent contact. Deduplicate by swing, projectile or deliberate throw. Use grounded weapon impact thresholds and an initial 0.35 s debounce. Require a new attack after separation. One giant sword swing is one strike.
- Proposed first tuning is four valid impacts in six seconds. Strike one rings the metal. Strike two shakes dust off the lintel. Strike three draws a muffled thump from the other side. Strike four makes the room briefly still, then several enormous footsteps approach from inside the wing. Cap sound overlap and leave the headset steady.
- Trigger once per main room. Mark the event spent immediately. Send a group of three existing giant enemies in two waves, initially at most two live at once. The third arrives as an active slot opens. At higher difficulty add one reserve or use a stronger existing variant. Never silently exceed the normal enemy budget. If big agents cannot fit, use the largest validated variant with the same heavy silhouette and attacks.
- Use authored interior spawn points at least a tested dodge distance from the player. Prefer a wardrobe bursting open, snow drifting off a giant or a shadow looming behind a pile. Show the first wind-up before damage. Do not spawn inside the XR rig, beside the head, in another wing or behind the sealed door. Recheck clearances after furniture moves. Stagger heavy swings to leave an escape lane.
- Budget room for giants and defer ordinary reinforcements as needed. If no safe spawn exists, retry briefly and cancel rather than forcing a spawn. Never pause a critical target indefinitely. Tag these enemies separately. No seed credit, room-clear credit, special loot, extra XP farming or repeated challenge rewards.
- Never add a second lock to the door. If the Knight collects the piece amid the chaos, unlock immediately. Let the player fight or escape. Cancel pending giants on pickup and keep existing ones in their room until defeated or the player leaves. If a horde is active, keep enemies away from the closing sweep. Clean up on retirement, death or reset. Do not queue a surprise for the next room.

## 8. Breakable furniture audit

Treat any ordinary non-breakable furniture as a defect. Enumerate prefabs, variants, nested furniture and runtime spawns from both themes. Include beds, desks, chairs, cabinets, bookcases, couches, benches, chests and the hat table. Record asset path, room, damage receiver, impact threshold, break state, collision removal, child release, effects and test result. Structural walls, safe floors, essential locks and objective anchors are separate gameplay infrastructure. Keep them independent of destructible visuals.

Reuse existing breakable prefabs and damage logic. Split large furniture into a small number of chunky pieces. Release loose books, reachable loot and hidden enemies exactly once. Disable the intact collider as fragments appear. Use inexpensive collision, brief debris lifetime, pooled effects and no permanent piles blocking circulation. Clear or rebuild obstacle information. A broken bed must not leave a floating head or invisible barrier. A destroyed table must not destroy the Seed Piece or a required interactable. Add an editor validation report for future kit changes.

## 9. GAMESTAGES integration and persistence

### Inspect before editing

Trace the actual enabled build scene. Prior notes point to Assets/Scenes/2 Game Scene.unity, GAMESTAGES, GreenPath.cs, RoomKit, PumpkinRoomFill, SecretRoom, StagePumpkinRescue, StoryBossEscape and RunAwayPumpkin.cs. These are leads. Check current names, event subscribers, scene overrides, managers, room factories, rooftop Lid Info FSMs, seed pickup, hat tables, magic candy, saves and cleanup routines. Inspect both seasonal catalogs. Use supported Unity and PlayMaker APIs. Avoid hand-editing serialized FSM arrays.

Write plan/game/Connected-Castle-Audit.md with a before/after table of every Adventure state, entry action, completion event, cleanup, save write, new owner and test. Identify hidden assumptions about one room at world origin, global Find calls, singleton spawn lists, shared object names, old Green Path events, room root destruction, player repositioning, audio transitions, auto-award on zero remaining enemies, and global object cleanup. Record current seed total, secret contributions and any planting or tree bonuses before altering economy.

### Ownership

- Keep GAMESTAGES as the outer Adventure authority. Route old interior transitions through one connected-floor coordinator. Keep initialization, rooftop choices, departure, planting, defense, boss and victory on their existing paths. One transition owner at a time. Disable old room teleport and cleanup actions only on the new route.
- Keep a run ID, layout seed, ordered room IDs, individual pickup flags, active room ID, entry generation number, selected encounter, collected rewards, completed secrets and spent giant events. Every asynchronous spawn, reward, pooled callback, timer and audio request checks the current run, active room and generation. Never rely on an object name or proximity alone.
- Bind each room to its own root and local sockets. All enemies, including minions, dormant mimics, barrel spiders, effects that deal damage and bonus spawns, must use the active room's spawn permission. Keep one combat music owner. Suspend or retire room-specific listeners, navigation links, projectiles and audio when ownership changes. Test failure transitions and returning pooled objects.
- Award one required flag per main room. Use four flags for the proposed route, preserving any separate numerical tree bonus economy. If current rules require a different number, map explicitly. Objective success reveals the pickup. The pickup unlocks one exit. A confirmed crossing advances one stage. These must be three distinct events. Duplicate events do nothing.
- On the final pickup, verify all required flags before enabling the rooftop return. Do not teleport immediately. The player can still explore or take a secret. On deliberate portal entry transfer the complete Seed once, preserve the power build, retire the castle and restore the normal rooftop planting choice. Do not start the boss or defense until the existing planting flow requires it.
- Preserve current tree survival rewards, barrier and grounded transition on successful defense, failure path, final boss tuning and post-clear scaling. Keep Easy, Hard, Expert and current seasonal support wherever applicable.

### Saves and failures

Use the existing save-slot and checkpoint policy. Do not create a death checkpoint. On death return to the first tutorial area with tutorial prompts skipped, clear the castle, run-only pieces and transient buffs, and apply existing wrap-loss rules once. Keep permanent armor and account progression. Preserve the existing Fairy rescue before treating a hit as final death.

If a normal save can occur while a door is moving, restore the last consistent side. Before commit restore the cleared room, unlocked door and earned choices. After commit restore the new arrival with rear lock and stable choices. Never save the retiring room as the current room. Respect supported held-item serialization. Restore only valid items once. If existing saves cannot represent hand state, document this separately from live carry. Keep legacy saves on the legacy route or migrate via explicit mapping, never reset a slot silently. Quitting during a secret must not duplicate its reward or strand the player outside the floor.

## 10. Performance and implementation order

A complete castle shell is a hypothesis to profile. It still costs memory, collision and rendering. Split rendering by wing and line of sight. Use shared materials, simple colliders, authored bounds, existing lighting and pooled props. Avoid one giant mesh spanning every wing. Do not mark destructible props as permanent occluders. Keep other rooms' dynamic lights, audio, rigid bodies, animators, particles and update loops off. Use local navigation surfaces or existing baked data for each supported shell. No synchronous full-castle NavMesh rebuild at a doorway.

Measure current route first. Compare identical room layouts and equipment on the same device. Record CPU and GPU frame times, 95th and 99th percentile frame times, worst doorway frame, allocations, peak memory, active enemies, draw calls and active rigid bodies. Measure the courtyard view, double-held crossing, destruction burst, secret return, giant response and final portal. At 72 Hz the total frame budget is approximately 13.9 ms and at 90 Hz it is 11.1 ms. Use the actual headset refresh rate and leave headroom. Report PC VR, Quest standalone and Editor separately. If the shell exceeds budget, keep the layout, collision and visible facades fixed and stream hidden decorative geometry first.

| Phase | Work | Exit evidence |
|---|---|---|
| 0 | Audit, baseline, developer switch and fallback | State map, seed economy, save compatibility and frame measurements |
| 1 | Fixed Storage to Bedroom with a real threshold | Both hands carry, rear lock, cleanup and choice work repeatedly |
| 2 | Integrate one real hunt and one secret | No duplicate rewards, no wrong-room spawns, safe return |
| 3 | Complete courtyard, four purposes, existing choices and rooftop return | Full playable Adventure in both themes, planting and finale unchanged |
| 4 | Breakable furniture pass, giant response, additional layouts | Audit closed and repeated stress tests pass |
| 5 | Profile and tune on hardware | Comparison report, playable PC build and outstanding Quest findings |

Keep a developer-only switch. Pin the route for the entire run. Fall back to the existing route before departure if generation fails. Never silently change routes in a live run. Use a single writer for shared FSMs and Unity scenes. Do not delete old content, publish, or merge this redesign as part of prototyping.

## 11. Acceptance checklist

- Generate at least 100 layouts per seasonal theme with deterministic seeds. Validate no overlapping rooms, one forward exit per main room, reachable recovery points, legal doorway clearances, no bypasses, reachable secrets and matching courtyard views. Run actual playthroughs separately.
- Try walking, stick movement, XR teleport, seated reach, leaning, retreating and turning during closure. Try both hands occupied, two hands on one weapon, dropping a prop on the threshold, leaving an object between the leaves, throwing forward and punching through the seam.
- Confirm the gate stays locked after objective completion and opens exactly once after actual pickup. Test a lost pickup, two simultaneous collection signals, a late old-room kill, a one-shot head kill and a head escaping the bounds.
- Break every furniture family including the hat table before selection. Repeated selection, menu pauses, failure and recovery must preserve the same available choices and one payout.
- Attack the locked door deliberately and accidentally. Test a beam, repeated physics contacts and one explosive swing. Verify exactly one giant encounter, zero wrong-room spawns, no tip and no progression dependency. Collect the piece mid-attack.
- Visit and leave a secret, skip a secret, retry an already paid secret and try to return after the forward seal. Test death, Fairy rescue, pause, quit, slot switch and supported restore at each boundary.
- Finish once with no secrets and once with all. Check all mandatory pieces, portals, boss entry, victory and subsequent harder run. Test both tree outcomes and smoke-test independent gates.
- Capture an uncut headset clip from the first piece through the second room's first real encounter. Record whether the player understood the door, noticed the courtyard change, retained equipment and felt a continuous journey. If waiting for the table feels like a loading screen, fix that timing before adding content.

### Delivery

Save the audit, test results, screenshots and playtest notes beneath plan/game/Connected-Castle/. Include a changed-file list, exact feature switch, fallback, known limitations, timings and separate Editor versus headset status. Prioritize a playable two-room build for the owner's first review. Do not call a bot pass proof of comfort or fun.
