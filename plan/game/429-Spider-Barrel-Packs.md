# 429 | The barrels in the corner
Claude Code implementation plan • 28 December 2026

The Knight hears two knocks. One barrel sprouts legs. The barrel beside it answers. The first hits a chair, explodes into staves and tips out a dizzy spider. Its partner charges through the opening. Sometimes the Knight smashes the entire suspicious pile and finds only ordinary loot.

**Approved direction** — Spider barrels always start as a pack. Most eligible corners contain spiders. Some are ordinary, fully interactive scenery. The values below are tuning proposals. This brief supersedes the single-barrel frequency and placement rules in [the original brief](429-Spider-Barrels.md). Retain its interaction, collision, wave isolation and cleanup protections.

## 1. Audit and defaults

The current Assets/Resources/Adventure Settings.asset enables bedroom.stuffs and living.stuffs only. It rolls 0.30, permits two reveals per run, and SpiderBarrelDirector.NotHere skips the first room and adjacent reveals. With those two variants adjacent, both cannot currently fire. InRoom waits for the main bug fight. A single extra Bedroom barrel is added only on a successful roll. Existing selection rejects moved, grabbed or damaged barrels. This explains why players can miss the feature.

Build one plausible cluster in every compatible room with a valid location. Use 3 ordinary-looking Wood_Barrel props by default, 2 in tight spaces. Keep existing larger stacks. Roll once for the whole cluster with RoomPlan.Roll and a dedicated run seed + room + variant + layout key. Never roll separately per barrel.

| Outcome | Default weight | What happens |
|---|---:|---|
| Ordinary stash | 20% | All barrels behave normally. No fake wake cues. |
| Pair | 60% | Two floor barrels contain spiders. Extras are regular props. |
| Trio | 20% | Three floor barrels contain spiders. Extras are regular props. |

If only two safe positions exist, fold the trio weight into the pair. If fewer than two are valid, try another cluster then leave only regular props. Never spawn an isolated hostile barrel as fallback. Limit to one pack per room. Remove the adjacent-room veto and two-per-run limit for pack mode. Leave the legacy mode available behind a switch. Preserve the introductory Storage visit as scenery only. Later Storage visits qualify. On a slot without a win, use pairs for all hostile rolls. Keep the 80% chance at every tier. No damage escalation in this pass.

The 80% applies to eligible clusters, not to guaranteed attacks. If a player neutralizes a barrel or never approaches, do not conjure a replacement. Log armed and actually revealed separately.

## 2. Where they go

Read Assets/Scenes/2 Game Scene.unity again before editing. Coordinates below are local (X, Z) in metres under the corresponding furniture holder, +Z ahead. Match the active RoomSets holder with TransformPoint. Sample the floor, validate actual rotated colliders and check both standing and seated sightlines. These are scene marker readings and candidate positions, not Play Mode clearance results. Never move the owner's existing hiding spots.

| Priority and room | Placement | Local centres or action |
|---|---|---|
| 1 • living.stuffs, --Livingroom-- | Reuse the existing far-left five-barrel stash. No extra props. | Floor markers (-2.92, 2.96), (-3.83, 2.96), (-2.98, 3.75), (-3.78, 3.69). Keep the elevated barrel at (-3.39, 3.72), Y 1.35 ordinary. Try the inner front barrel first. Inspect support under the top barrel. |
| 2 • bedroom.stuffs, --Bedroom-- | Extend the current extra barrel beneath the hanging shelves. Keep the broom, bed and baskets free. | Start at (-2.75, 2.95). Test (-1.90, 2.95) and (-2.75, 2.10). Check the mat at (-1.50, 3.10) and broom at (-3.30, 1.75). Use a pair if either conflicts. |
| 3 • storage.classic, --MiniBedroom-- | Far-left recess between the wall shelf and back chairs. Avoid the stack of boxes at (+3.1, -3.2) and the jigsaw wall. | Trial (-3.00, 3.00), (-2.15, 3.00), (-3.00, 2.15). Reject if access to a shelf, secret door or target is cut. |
| 4 • bedroom.midnight | Test the same left recess after Hunt And War applies its furniture moves. | Test the Bedroom pair first. The relocated shelf near (-1.55, 0.95) can block a charge. Require a second approach and verify the hunt without barrels before enabling. |
| 5 • playroom.jenga, --Livingroom_Jenga-- | Trial the rear-left perimeter, away from the centre tower, far-left sofa and far-right weapon boxes. | Probe (-3.80, -3.30), (-2.95, -3.30), (-3.80, -2.45). Recheck room bounds. Only enable after a tower stability and objective test. Never auto-charge through the tower. |

The first two sites are the vertical slice. Do not enable untested sites via a global room-name wildcard. Future layouts in [measured layouts](429-Room-Layouts-Measured.md) need their own registrations. Moving Day already proposes a row of three barrels near (-2.70, -0.40). Reuse it. In Book Lanes try the opposite end of an aisle from the target. In Reading Nook try the free far-left corner. Test multiple valid sites per layout and rotate choices when possible. Do not mirror into occupied corners.

Keep barrel minigames, Barrel Surprise, Barrel Ambush, Snowball War, forced encounters, Chaos, secret rooms, tree defence, bosses, opening tutorial, gates and bonus games out of the automatic system. Existing secret-room barrel rules and future rooftop event packs have separate owners.

## 3. Placement and safety

- Use Assets/Prefabs/BedRoom/Wood_Barrel.prefab only, GUID df1a9cc03fd21ae43ad98386bf369db0. Its inspected box footprint is about 0.62 m wide at current root scale. Keep the existing 0.85 m step as the starting pitch for new groups. Use real bounds and the existing 0.42 m clearance probe. Never convert Wood_Barrel_1 through 9 or any scripted spawner, reward container or objective.
- Resolve after layout overrides and furniture creation, before revealing the room. Reuse authored props first. Reserve the whole footprint before placing new barrels so a failed slot does not leave a partial spawn or overlapping objects. Parent extras to CurrentlySpawnedStuffs and register all owned objects. Leave 1.2 m routes open. Check tracked player position plus initial table, walls, interactable boards, doors, puzzle reach, hide candidates and original protected corner positions.
- For stacked props never cause an unsupported object to fall onto the player. If the living-room stack depends on every base, author a stable alternate floor grouping using the same five props for this layout or exclude that stack. No floating replacement and no invisible support. Do not count overlapping upper barrels as floor candidates.
- Validate a staged exit for each member with earlier members vacated. A rear barrel can follow the front through a cleared lane. Never disable real world collision to force a launch. Reject unsafe NavMesh, wall-side landings and isolated spaces. Draw editor gizmos for footprint, projected lane, valid landing and rejection reason.

## 4. How the ambush plays

1. All props start ordinary, grabbable and breakable. Stay quiet for at least 3 seconds after the room settles and until the hat UI is gone. No attacks during a forced animation, mandatory reading, pause, player death or room cleanup.
2. Wake on investigation while the furniture still stands. A player looking toward the cluster within 3–5 m, or striking a pack barrel, can alert the group. Do not require an active bug wave. Do not require the hunt to finish first. If ignored, permit one fallback opportunity when the normal wave starts using the same group and ticket. Never reroll. Do not extend the room.
3. Give the group away with two existing knocks from different members, then show legs on the leader and a brief leg peek on its partner. No permanent motion, new text, screen shake or extra vibration. On a trio, the third can pretend to be innocent until the first crash.
4. Charge in sequence. Retain the existing 0.95 s tell, final 0.30 s aim lock, 4.5 m/s speed, 5.5 m distance and 1.3 s maximum rush. Permit one rushing barrel at once. Start the next full tell about 0.35 s after the last crash or cancellation. Limit live released spiders to two. Queue the third until a slot opens. If a safe attack never becomes possible, quietly disarm it.
5. Recheck each charge independently from the tracked headset. Retain 3–6 m range, 50 degree view limit, line of sight, clear first 1.5 m, path and floor checks, and the existing nearby striking-bug guard. Lock heading before impact. Never launch into the player's face from point-blank range. If they approach too closely, let them smash it or back away. No attack through a wall or from behind.
6. Use the existing collision and break path. A chair, another barrel, shield, thrown book, enemy or wall can stop the rush. A crash releases exactly one spider at the validated safe spot, dizzy for 1.8 s, followed by the current 1.25 s approach grace. Never chain damage from several barrels in a single physics tick. Keep normal drops once.
7. Reward discovery. Breaking an armed barrel before its rush releases its dizzy spider if safe. Grabbing a dormant barrel suppresses self-propelled movement immediately. Never force a release or spawn inside a hand. Let the player throw it at a bug. On a real break use the same safe release path. Respect existing grab cancellation during telegraph. If its member is held at room shutdown, restore ordinary interaction and discard its spider ticket.
8. Keep a cluster optional. If one member was already smashed or grabbed, the remaining member can still respond. Never force a new pair to appear. Do not use spiders to block the hunt exit, unlock the next room, trigger a boss or award a seed.

## 5. Code handoff

- Extend AdventureSettings.SpiderBarrels and SpiderBarrelMenu with pack mode, weights, compatible variants, layout-local group definitions, first-visit guard and editor force options. Preserve serialized legacy settings. Update Assets/Resources/Adventure Settings.asset alongside the defaults. Existing ForceNext in RoomSets changes the selected variant. Keep production rolls independent of hats, room choices and layout RNG.
- Refactor Assets/Scripts/Adventure/SpiderBarrelDirector.cs. Enter currently exits on a failed roll before PutOwn, so create the scenery independently. Split the room ticket and group state from per-member Prop, charge, release, landing, cleanup and callbacks. Replace single own, chosen, Charge and Spider ownership. Keep public test accessors compatible or update all callers. Use one scheduler and the existing bounded physics checks. Keep work off per-frame scene searches.
- In room phase, the existing WaveOver predicate is true outside the fight. Use explicit room validity until combat begins. After combat starts retain the real wave-end guard and RoomSets.Leave cleanup. Keep charge and landing callbacks tied to the same room ticket and member ID. A single member finishing must never cancel the rest.
- Reuse SpiderBarrelCharge, SpiderBarrelPuppet, SpiderBrain.BarrelCrash and MakeBarrelSpider. Adapt Watch so unarmed moved props remain ignored while armed player interactions retain the safe break path. Route ordinary break and charge break through one idempotent release. If debris blocks a landing, use existing safe recovery or skip. No duplicate spiders, loot, extra wave count, candy bonus, save progression or respawn farming. Ensure new decorative props cannot create unlimited extra drops on reload.
- On Leave, death, retry, scene change, reload or disable, invalidate all delayed actions, detach subscriptions, cancel charges, remove extra spiders and stars without kill rewards and clean owned extras. Do not destroy authored props. The same seed and layout must restore the same planned cluster.

## 6. Acceptance before enabling

- Add menu actions for Force Pair, Force Trio, Decoration Only and Show Corner Candidates. Force only the choice. Keep every safety check. Log seed, room, layout, intended and accepted counts, awake members, skipped reasons, peak live spiders, progression and cleanup.
- Run 1,000 deterministic selection seeds per eligible tier. Expect approximately 80% hostile rolls and 20% ordinary. Report actual placement and reveal rates separately. Investigate any location that regularly fails to field two safe members. Never loosen a safety check to hit the target.
- In both themes test normal and offset player positions, seated and standing, a close grab, early smash, throwing one at its partner, two simultaneous breaks, an occluded lane, upper barrel support, a lost spider, last original enemy killed during a rush, final head broken mid-tell, reload, death and room change.
- Verify no challenge or secret rooms change, no objective gets hidden permanently and no mandatory kills are added. Compare PC VR frame time with the same crowded scene and profile Quest if available. Record which checks really ran. The owner makes builds.
- Morning handoff: one short clip each of the Living Room pair, Bedroom trio and a harmless stash. Include verified final coordinates, activation statistics and any headset checks pending.
