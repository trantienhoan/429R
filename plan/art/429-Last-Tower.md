# 429 | Round tower and snow dune
28 December 2026 | Updated after the first Trial screenshots | Claude modeling brief

**Owner correction. One uninterrupted round tower. Remove all three legs.** No ramps, connecting stones, braces, stairs, ground spokes, doors, rails or way up. Spawn the Knight directly on top as today. Older images with projecting feet are obsolete. Use the two sheets here. The measurements and game clover take precedence over illustration details.

## Tower | silhouette and build

![Single-storey watchtower, elevation, deck and arched window](429-One-Storey-Tower.png)

1. Latest owner reference takes precedence. Medium-height medieval watchtower with exactly ONE row of windows. Remove the entire lower window storey, keeping the crown and deck unchanged. Prototype 2.90 m from stone footing to deck, shaft diameter 2.35 m, base diameter 2.65 m, deck diameter 3.60 m. The side view is for style. Use these dimensions in the greybox. Ground pivot at footing centre, Y up, +Z first sector. The old 2.20 m refers to the Trial deck above the combat field.
2. Start with a 24-sided shaft, bottom 0.25 m plinth, six staggered courses of blue-grey stone ending at 2.35 m, then a 0.55 m crown. Use a single bevel highlight. Repeat narrow amber arch windows on a single tier with pale stone surrounds, recessed dark reveals and warm painted or emissive panes. No point lights. Space jade pennants between windows. Use downward-facing corbels under the overhanging studded oak fascia to capture the castle silhouette. No battlements or flagpole above the deck. Keep the oak tread, gold edge, indicators and existing four-leaf clover flush even where the image depicts relief. Only sprinkle snow around the base in Christmas.
3. Keep all three independently tracked health sectors at 120 degrees. Keep deck inlays at radius 1.36 m and size 0.44 m. Each faces the player at centre and lines up with its pair of dunes. Preserve the live leaf count, warning sweep and impact flash. Below half show a clear split across the inlay. At zero dull the gold, darken the shield and crack the aligned wall panel. No missing floor, loose masonry underfoot or camera shake. Only the last sector loss triggers the existing fade and ground fight.
4. Palette in sRGB. Stone shadow #303858, face #56638A, bevel #8594BA, oak #C17A39, gold #F0AE37, highlight #FFE18B, jade #076443, clover #57D956. Use existing compatible shared materials. Start below 3000 triangles for the whole fixed tower. Batch static masonry, keep only dynamic feedback separate.

## Height and sightlines | greybox before final art

- Start with a level courtyard and a 2.90 m tower. Remove the earlier recessed foundation proposal. No pit, artificial slopes or access ramps. Compare to the Trial deck at 2.20 m.
- For a seated eye 0.95 m above deck centre, a 1.80 m rim and a target centre 0.50 m above ground, the sightline just clears the rim at about 6.35 m horizontal range. Trial a 6.8 m wind-up distance at this height. Check smaller targets, real hand positions and actual projectile arcs. Keep the dunes at 11.50 m. If reach or reaction time suffers, lower the deck before changing weapons.
- Test at 0.95 and 1.60 m eye heights, all three sectors, bow, throw and slash. Check actual target hit rates, turn comfort, edge clearance and no hidden attacks. Keep Trial settings unchanged until verified.

## Claude | remove geometry without breaking the game

- In Assets/Scripts/Tower/TowerPlace.cs change the Around path only. Preserve the deck, rig, circular play limit, inlays, warning and bomb interception positions. Skip constructing TowerShapes.Arm, Braces and the remote foot plates. Keep the common clover initialization. Do not leave invisible colliders, shadows, broken stumps, isolated badges or rubble trails at the old feet.
- Audit post setup, hit, half-health, break, update, reset and collapse. The current code accesses p.wood, p.arm and p.braces even after break. Branch those operations for Around. Move the crack to the inlay. Keep the three health records even though there are no legs. Keep earlier non-Around compatibility isolated.
- Separate where slimes prepare an attack from where the tower takes the hit. Use the invisible wind-up position tested above. The 5.6 m baseline was measured with the shorter Trial deck. Never show a slime biting empty snow. Suggested visual for a Hopper is a squash, a leap toward the matching drum panel, a contact flash, then a bounce back. A Ram charges on the ground. A King lands a visible traveling snow ridge. Flyers keep their bomb path. Align arrival to the existing damage tick, interrupt on death or stagger, keep the hit sphere with the visible target and avoid an extended hidden recovery at the wall. No additional damage events. Check both camera heights before moving gameplay anchors.
- Retain the existing procedural mesh path in TowerShapes.cs or use the same parent transforms for authored art. Avoid replacing the whole game prefab. Keep old saves, wave budgets, weapon rules and scores untouched.

## Snow dune | model and motion

![Closed, cracking, peeking, opening, release, settling](429-Snow-Dune-Sequence.png)

The current opening reads like a rigid lid over a black patch. Build a soft overhang with a continuous connection to the snow at both ends. Keep the mischievous eyes as the warning. The slime should appear to push its way out.

- Start at roughly 3.0 m wide, 1.3 m high, 2.0 m deep. Fit to the existing exit and sync to its spawn direction. Local -Z faces the tower. Use a low asymmetrical crest, an overlapping bank on either side and a recessed curved shell inside. Extend the skirt 5 cm below ground. Keep side banks fixed and overlap the moving cap through its entire arc. Check from above and both sides. No flat black ground polygon.
- Reuse the six placements at radius 11.5 m, +/-25 degrees per sector, including existing width variation. Keep the playable opening clear. Use shared meshes across all six. Target under 500 triangles each, shared opaque materials, pooled powder and no terrain deformation or physics fragments.
- Palette in sRGB. Snow #F4F8FF, midtone #CCDDF9, underside #8AA9DF, ice edge #75ACE6, hollow #213968, deep shadow #14234A, eyes #FFE850. Halloween uses earth, moss and a violet recess with the same motion. Avoid grey smoke against snow.
- In TowerShapes.cs revise DriftBank, DriftCap, DriftCracks, DriftDark and Eyes. Keep the rear cap pivot convention in TowerDunes.cs. Preserve existing 17 degree peek and 44 degree open as initial angles. Pin the sides visually by overlapping the banks. Keep a solid interior behind both pairs of eyes. Reuse existing blink, sound, arrow and deck sweep. Animate from game events, never add a second spawn clock.

| Panel | Motion and trigger |
|---|---|
| 1 Rest | Seal the lip. Hide eyes and cracks. A single smooth asymmetric snow pile. |
| 2 Stir | First 30% of warning. Small wobble and short frost line. A couple of crumbs roll away. |
| 3 Peek | Remaining warning. Narrow slit, two pairs of blinking golden eyes, cap strains upward. Existing warnings last 4 s after a turn or 1.5 s on repeat. |
| 4 Pop | Open event. Eyes disappear, cap lifts back, white powder shoots sideways. First slime squashes visibly at the exit. Keep its face clear. |
| 5 Spill | Hold while spawning. Restore the first slime's shape on its first hop. Use actual live slimes only. Never emit dummy enemies. |
| 6 Settle | On shut, settle over about 0.35 s with a small rebound. Cancel closing if reopened. Restore idle cover with no stranded eyes. |

## Review before sign-off

Capture full top view showing only a circle, low side view, seated and standing deck shots, first attack seen from both tower and outside, half damage, one sector lost, last collapse and all six dune states. Test arrow, hammer, slash and shield. Verify a warning from behind with audio muted, no stale collision after collapse, a clean second run and both themes. Profile actual device frame times separately from Editor measurements.

## Whack Snowball step | separate runtime change

The Whack round prefab now supplies a shared vertex-colour finish. WhackMachine creates a single 192-triangle mesh with an oak tread, jade sides and gold bands. The default 0.86 x 0.25 x 0.68 m solid box uses the same size as the mesh. WhackRound caps height against the rig step offset. The standing ring stays 12 mm above the top. Keep the step outside the cabinet body's Rigidbody. Disable teleport selection while rising or sinking and reject side hits.

Headset checks still needed on both themes. Walk on and off from the back and sides. Try teleporting onto the centre, vertical face and moving step. Confirm only the settled top accepts selection. Watch for the cabinet rising under a player, mallets catching the edges, unreachable far heads, and sinking while occupied. Check a second round for duplicate colliders. Do not run the legacy cabinet setup menu.
