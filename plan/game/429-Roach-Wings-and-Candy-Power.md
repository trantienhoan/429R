# 429 | Breakaway cockroach shells and candy-coloured palm power

Claude Code brief • 30 December 2026 • PC VR and Quest

Inspected MLP checkout at 26c69bc1. Use the current checkout root, check local changes and project instructions, and keep both features independently reversible. Test with disposable slots. This is a design and implementation plan. All new numbers below are tuning proposals.

## 1. The player experience

Hit a roach on the back. Both outer covers crack and scatter, exposing two unexpectedly large, frantic wings. The roach springs sideways, lands, crouches and launches at the Knight. It never goes back to walking in that life. The Knight can swat it out of the air or hit it during a clear landing pause. Unlike a bee it stays low, flies in bursts and never hovers by the face.

Start every fresh Adventure with white palm energy. A first teal sweet turns both palms and the beam teal. Two red sweets later the energy becomes red. The strongest candy colour is a visual record of what the Knight ate this run. It does not alter damage or grant an element.

## 2. What to inspect before editing

- Assets/Scripts/Enemies/SpiderBrain.cs owns OnAnyHit, Leap, ShowLeap, cling, knockback and the existing bee wing-loss path. SpiderBrain.Roach.cs handles Adventure roles, Panic Run and Play Dead. AdventureRoaches.cs and Assets/Resources/Adventure Roaches.asset configure roles. Inspect EnemyHitDamage hit-part/contact reporting and how the live model is swapped at runtime. Check Enemies/Editor/AdventureRoachesSetupMenu.cs for regeneration.
- Tools/Art/Reskin/Scripts/cockroach_snow/model.py assigns the two cover halves to wing_lid.L and wing_lid.R, and the inner membranes to wing.L and wing.R. The generated geometry uses skinned parts. Confirm Unity's imported names, bone parenting, local axes and actual clip curves in Assets/Themes/Christmas/Models/Bugs/Cockroach_Snow.fbx and the Everyday rig. Do not assume four separate renderers or hide the whole skin.
- Trace Assets/Prefabs/Enemies/Enemies_Smarter/Cockroach_* and the role references. Small and Normal have base HP ranges 10–14 and 16–20, Fat 24–32 and Giant 45–55 before size or merge rules. Panic and Play Dead currently start below 30% HP where eligible. Preserve base HP, existing loot, fang alignment, attack damage, size, identity and animation names.
- Assets/Scripts/Combat/FairyHand.cs creates the palm light and fingertip from a shared prefab. FairyBeam.cs drives the two-hand attack. FairyBeamGlow.cs and SeedFlash.cs have green, white and gold channels. SeedPower.cs drives power pickup feedback. Inspect Assets/Prefabs/Player/Fairy_Beam_Glow.prefab, Fairy_Light, Fairy_Seed_Flash, FairyHandsSetupMenu and any current active overrides. In Assets/Resources/Fairy Hands Settings.asset beam is 1 and palmCharge is 0. Preserve these settings. Verify which active visuals carry the palm power in Play.

## 3. Shell break and wing transformation

### Eligibility and trigger

1. Implement as roach-only opt-in logic, preferably a SpiderBrain partial with a small per-instance state. First test Normal and Small in Adventure. Then enable Fat with its existing merge HP and a lower arc. Supply an independent opt-in switch for Giant, bosses and special variants. Leave them off for the first trial. Keep bees, other bugs, eggs, props, Gate modes and scripted actors unchanged. Test both seasons with their own lid colours.
2. First positive direct player hit to either visible upper-back lid breaks both halves. No separate armor HP, damage absorption or extra hit. Use existing hit contact and damage confirmation from the same attack. If granular cover hits are unavailable, use a local upper-back test volume fitted in model space and an Editor gizmo. Keep it out of navigation and pickup layers. Never infer a lid strike from camera direction alone.
3. Accessibility fallback for roaches facing the player — two distinct direct player hits anywhere also break the shell. A single strong direct hit for at least 25% of spawn HP does it immediately. Use actual initial HP after size and merge. Count a punch, throw or weapon stroke once, and a continuous beam once per firing sequence. Ignore idle overlap, ambient damage, secondary zap, burn and fragment hits. If a damage type cannot be distinguished, add source metadata at the existing hit path rather than guessing.
4. Apply normal hit damage first. Death always wins. If lethal, allow cosmetic fragments only. No second life, healed body, extra XP, loot, kill or wave-count change. Latch shellBroken before spawning effects. Resolve after existing knockback, cling release or stun. Do not interrupt protected animations or bypass Freeze. Cancel pending takeoff on death. Keep one brain in charge.

### Model and feedback

- Use an existing independent renderer switch if available. Otherwise bake a compatible alternate skinned mesh without only lid triangles, retaining bone weights, bind poses, bounds, submeshes, UVs, original materials and animation hierarchy. Prebuild in Editor. Swap shared mesh per instance. If scaling lid bones instead, prove they have no membrane or body descendants. Do not scale parent bones that collapse the wings.
- Split each lid into two or three chunky, pre-authored fragments, matching the winter shell or Everyday paint. Launch outwards and slightly up from the current posed cover positions. Pool them, animate simple arcs for 0.45–0.7 s, then shrink away. No damaging colliders, pickup, expensive fracture simulation or real-time lights. Use a crisp crack followed by a short wing flutter. Protect the existing face, mouth and fang rig.
- Over 0.25 s open both inner wings to roughly 1.4× resting span and 1.1× chord, preserving hinge position. Use local axes verified on both sides. Drive from original pose or the current animation sample each frame, never multiply last frame's scale. Test Animator culling and re-entry. Add a brief twitch and lift anticipation. Keep wing silhouette readable from 3 m. No transparent overdraw required.

### Movement and counterplay

| Step | First tuning pass |
|---|---|
| Break | 0.25–0.35 s recoil, fully vulnerable |
| Escape | Short diagonal flutter 0.8–1.4 m away from the hit, no damage |
| Settle | 0.45–0.70 s on the floor with wings open, no walking or sliding |
| Attack tell | Crouch and flare for at least 0.45 s. Lock tracked floor position at the tell |
| Leap | Travel 1.2–2.4 m over 0.5–0.8 s. Apex 0.45–0.85 m above takeoff floor, lower for Fat |
| Recovery | 0.65–0.95 s vulnerable after a missed bite. Then hop or flutter to reposition |

- Use short non-damaging hops to close larger gaps. Alternate flanking hops with attack passes. Retain normal bite damage and at least the original attack recovery. No damage from the reveal, decorative wings or ordinary repositioning. Use a single bite window per attack. Limit simultaneous committed aerial bites to two nearby roaches initially. Waiting roaches crouch or reposition without walking.
- Reuse the roach jump and landing solver if compatible. Never toggle the bee flies flag or call LoseWings. Keep one movement authority. Suspend NavMesh walking during airborne motion, validate clear arc and landing against room bounds, walls, furniture, ceiling, holes and reachable floor. Match hurtbox and visible body in flight. Keep the shell effect separate from body collision.
- If blocked, try shorter side hops, then a vertical hop and retry. In cramped spaces allow a stationary warned bite. For unreachable geometry use existing recovery to a verified floor point. Do not deadlock waves, teleport into the headset, clip through walls, force camera movement or demand physical ducking. Skip new cling attempts in winged mode. A solid swat or stun interrupts the dive and returns it to a valid landing with a punish window. No invulnerability.
- Replace Panic Run with a single lateral panic hop for broken roaches. Play Dead can finish if already active, then take off. Never simultaneously run trick and flight logic. Preserve existing single-use guards. If merged, consume source bugs normally and start a new Fat with its own intact shell. Use existing release, despawn and spawn lifecycle to reset lid visibility, both wings, navigation, stored hits, flight token, particles and audio. Temporary hiding is not a new life.

## 4. Most-eaten candy drives palm power

### Authoritative consumption and palette

- Inspect Assets/PlayMaker Custom Actions/Player/EatCandyBuff.cs, Inventory/CandyKinds.cs, Inventory/CandyColours.cs, Level/PlayerLevel.cs and the actual Mouth FSM in each active candy. EatCandyBuff.OnEnter currently calls PlayerLevel.AddCandyPoints. PlayerLevel.CandyEaten fires only if stat points increase. It misses capped candies. Candy points are weighted by player stats and diminishing returns. Neither points, Wrap balance nor the existing HUD event is a reliable count.
- Record exactly one confirmed consumption per eligible physical stat sweet, including at max HP or a capped stat. If every path uses EatCandyBuff exactly once, hook that accepted path with a separate event. Otherwise centralize at the actual consume success. Guard duplicate mouth contacts and pooled reuse with the item's consumption cycle. Keep current HUD/stat events unchanged. Verify shop, enemy, box and room sweet sources. Do not count grabs, spawning, crushing without eating, selling, Wrap payments, armor, glove stats, magic skill boards, Seed pickups or mere inventory changes. Exclude Practice and independent minigames. Count other modes only if they really feed the active Adventure's eaten stat candies.
- Use the six CandyKinds.Numbers and CandyKinds.StatOf mappings. Resolve palette by prefab identity in Assets/Data/Inventory/Candy_Colours.asset. Verify against current wrapper materials and the GUIDs before wiring. The older source comments list different colours. Do not reorder rows, guess from texture sampling, or change the global slime palette. Bind an explicit serialized reference or bake a lookup through the existing Editor setup. This asset is outside Resources.

| Candy | Stat used for identity | Palette row to check against wrapper |
|---|---|---|
| Candy_1 | MaxHealth | Orange |
| Candy_2 | WeaponEfficiency | Teal |
| Candy_4 | MoveSpeed | RedOrange |
| Candy_5 | Toughness | Coral |
| Candy_7 | ThrowPower | Olive |
| Candy_8 | FistSize | Red |

### Dominance and persistence

1. Store six integer counts in current run data, keyed by stable kind ID. Skip retired 3 and 6. Both hands share one winner. Each eligible candy has weight one. White at zero. Keep the current leader on a tie to avoid flicker. Switch only when another count strictly exceeds it. If restoring a tie with no valid previous winner, choose the lowest tied active ID. Record the leader alongside counts.
2. Example — fresh white, eat 2 then 2 for teal, eat 8 then 8 and keep teal at 2:2, eat another 8 for red, then a 1 and stay red. Spending Wraps or leveling stats never changes this. No blending all six into brown.
3. Serialize with existing per-slot run state and same save boundary as eating. Restore before first VFX render. Retain through rooms, resume, successful Clover or Fairy rescue and powers being spent. Reset at actual new Adventure or final run loss. No cross-slot or practice bleed. Old saves without counts start white until the next real consumption. Never reconstruct totals from boosted stats. If colour source is missing, fall back to white and log once in development.

### Apply to player-owned effects

- Recolour both palm power glows, stored-charge sparks when enabled, charge orb between hands, firing beam halo, spirals, impact burst and the player's palm Seed Power rings/flash. Trace any additional active palm power emitter first. Keep white-hot core and readable outer colour, with a faint neutral grey edge against snow when white. At zero use neutral whites across all visible layers. Avoid residual green/gold flashes from old gradients. Keep existing opacity, peak brightness and power-based width.
- Use one colour-change notification plus an initial read on enable. Crossfade hue over 0.18–0.25 s when the winner changes, including mid-beam. Reuse FairyBeamGlow and SeedFlash property blocks and line colours. Inspect particle start colour, colour-over-lifetime and emissive tints. Neutralize only the intended instance if an old green material multiplies the new hue. Reapply on pooled reuse, unsubscribe on disable. No shared material mutation or per-frame material allocation.
- Leave the Fairy character, Green barrier, clover, skill markers, finger drawing, weapon elements and unrelated world effects alone. Preserve beam charge, range, aim, tick rate, damage, shield behavior and gloves. Do not enable the disabled single-palm ability merely to show the colour. Test it temporarily on a disposable variant.

## 5. Acceptance and evidence

1. First playable slice — one Normal winter roach with a direct lid hit and a clear diagonal escape, plus white and two candy colours on a live beam. Verify the silhouette, attached wings, visible collision and readable charge before expanding.
2. Roaches — test both lid sides, torso twice, single heavy hit, lethal opening, air swat, beam, chain zap, freeze, cling, trick, merge, low ceiling and room corners. Repeat pool reuse 20 times. Verify zero walking after break, no repeated transformation, normal deaths, one loot payout and clean room progression. Check bee wing loss and excluded bosses unchanged.
3. Candy — test all six singly, tie sequence, at-cap consumption, interrupted eating, repeated triggers, simultaneous hands, reload in a tie, change slots, revive, death, new run, old save, mid-fire swap and empty run. Capture on dark walls and snow. Compare damage, charge and beam reach before and after.
4. Performance — compare identical dense bug waves, simultaneous shell breaks and beam impacts. Cap concurrent fragment count, reuse pooled effects, no sustained per-frame allocations. Report Editor, PC VR and standalone Quest verification separately. Never report compilation as a device test.
5. Save plan/game/429-Roach-Wings-and-Candy-Power-for-GPT.md and an evidence ZIP. Include revision, changed paths, actual enabled variants, palette mapping, missing coverage, rollback switches, a short before/break/flight sequence from player height, six colour frames plus white, tie and save results. Keep two separate changesets. No publishing.
