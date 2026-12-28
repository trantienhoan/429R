> Reference copy • [Open current project source](../../docs/429-Gate1-Winter-Range.md). If the files differ, use the current source.

# 429 | Gate 1 — Christmas Slime Range

Design proposal for Claude Code. Read CLAUDE.md and docs/429-Story.md. Keep the three gates optional. No campaign or save reset. Recheck live assets and preserve concurrent edits.

## What changes

Gate 1 gets exactly two playable choices, **Archery** and **Infinity Hammer**, plus Back. Both use one decorated slime field. Keep a few breakable ring targets for warm-up. The two choices differ in how the Knight plays, not which menus come next.

Assets/Resources/Adventure Settings.asset currently lists Cooking, Shooting Slimes, Whack-a-Pumpkin, Paint Bees, Barrels, More Barrels, Archery, Shooting Gallery, Kitchen Toss and Smash Yard for Gate 1. Availability is filtered by FreeGame.Can. The separate challenge is Defend the Pot with an optional Shooting Slimes extra. ArcheryGame currently fires at rings. ShootingSlimesStage already has hopping giants, flying slimes, 90 s survival, splits and difficulty bows. Its Free Play score counts face hits. Reuse the actors and field, with separate rules for the new games.

1. Add a reversible Gate 1 selector in Adventure/GatePicker at both circle and Fairy entry. Skip the Challenge / Free Play page, difficulty bow selection, paging and unrelated options. Respect demo, FreePlay.WhyNot, cancel and walk-off. Show two medals only. GateLobby's pan, last selection, replay and saved favorites must filter out hidden IDs. Rematch in one action. Offer Switch Weapon and Home at round end.
2. Keep old activities, stages, records, completion listeners and assets intact behind rollback. Add new stable IDs for the two new score rules. Never reinterpret low face hits or ring scores as high slime scores. Keep the existing Archery and barrel games elsewhere untouched. Update setup generation so it cannot repopulate the visible list.
3. **Owner decision, 25 December 2026.** Retire Defend the Pot and the old Shooting Slimes challenge. No alternate entrance. Apply the current master plan for Clover Coins, achievement review and save compatibility.

## One range, two styles

- Spawn facing a clear centre lane. First practice target starts play on a successful shot or throw. Permit retry and exit at all times. Start with 60 seconds per score round and unlimited ammunition. A miss costs only a lost scoring opportunity. Skip face splats and health loss in this version. Keep challenge behaviors isolated.
- Archery gives one familiar magic bow with replenishing arrows. Reward precision with a gold bell on the giant's hat. An arrow can hit the bell through an opening without destroying the cover.
- Infinity Hammer uses two independent hands. Show a ghost outline over each empty palm. On a fresh Grip press, let a valid normal grab win. If the hand is free and no UI or item owns the input, equip one pooled hammer immediately through the existing XR selection path. Release to throw using normal throw velocity. Show the outline again immediately. Next squeeze gives the next hammer, even while previous throws are flying. Never auto-throw on a held button or force a catch. Either hand alone can play. No controller collision, inventory pickup, wear costs, permanent upgrades or duplicate held items.
- Start from Hammer_Tool or Hammer_Pillow after checking their scripts. Make a range-only lightweight variant. Trial a gentle forward assist for short throws. One hammer can smash a cover piece and continue to hit one slime, then disappear in snow. Stop on solid boundaries. No repeated scoring from bouncing, no return arc through the headset. Start with 12 pooled projectiles, recycle spent and out-of-bounds ones first, reserve two for held weapons. Clear selection and return everything on disconnect, pause cancellation, exit, rematch and scene unload. Restore original hands and loadout.
- Trial scoring per mode. Basic pop 10, flying pop 15, interrupt a giant's windup 25, bell or smash-through bonus 5 once per attack. No points for scenery alone. Separate best scores. No mandatory combo. Let a missed slime toss a snowball at a distant target and bounce back into view.

## Field layout

Start with a single layout measured from the tracked play position. Fit distances to the real field. Preserve sightlines for seated play.

| Zone | Christmas pieces | Behavior |
|---|---|---|
| First 2 m | Clear snow, subtle aim line | No spawned scenery or passing slime near the face |
| 3–5 m left | Two staggered parcel piles, 0.6–1 m tall | A runner cuts across the gap. One hit opens a pile with a ribbon puff |
| 3–5 m right | Low snow fort, candy-cane posts | A slime vaults the wall. Each section crumbles independently |
| 5–8 m centre | Open lane, offset bell arch | Flyers pass through. The bell spins on hit and the arch breaks in sections |
| Rear corners | Short decorated pines, toy sled, stacked wooden crates | Giants bound between them. Trees collapse into snow and ornaments, away from the player |

Start with two visible targets and no more than three major cover clusters. Keep at least one hittable slime visible whenever targets are active. Ground slimes cross cover for about one second, then emerge with a leap or a laugh. Flyers weave around treetops and lift into a clean shot. Never park behind a wall. Use authored lane points and clear-path checks. Verify moving actors cannot clip or launch attacks through intact cover. If the only visible target disappears, route it into the centre. Preserve a stationary target for accessible practice.

Every field prop should react and break. Use one or two hits per piece. A shattered wall stays open for the round. Introduce one fresh parcel cluster via a clearly visible drop between waves only if most cover is gone. Never rebuild across an active shot, target or player. Use a few pooled chunks, shared materials, simple colliders and short-lived effects. Keep floor and safety boundaries intact. No new real-time lights or per-frame navigation rebuilds.

## All three rooftop blockers

Keep the original Stone_Cube_Dice roots, SeedLock, Health FSM, Cube_1/2/3 unlock keys, Gate_1/2/3 flags, PathGate circles and per-slot purchase state. Swap the visual child and hit silhouette. Try the existing Assets/BallValley/Resources/BALLS/Map/Pine_Tall.fbx as a shared mesh, without changing Ball Valley. Keep the canopy above the path. Remove stone debris on purchase.

- Gate 1 has a crossed bow and hammer, a giggling slime ornament and red ribbons. Gate 2 has boxing gloves and a tiny hanging bell. Gate 3 has a running boot and snooker ball. Use actual available destinations for subtitles. Check the independent Back Road start so a tree cannot relock the runner.
- First hit shakes snow loose and unfolds a green-and-gold Knight plaque at eye level, facing the player. Show the two activities, owned versus required seeds for each valid payment, and where to obtain missing currency. Read actual SeedLock.prices. Display “Choose ONE seed type.” Never spend on hit. Repeat hits retrigger feedback without stacking boards. Offer Back and explicit payment.
- After payment, break the magical seal once. The tree folds into green sparks and snow, revealing the circle and leaving no obstructing collider. Rattle ornaments before payment without damaging the unlock state. On a previously unlocked slot start clear. Use a themed evergreen in Halloween without Christmas ornaments. Keep the three magic gate trees visually distinct from the story's planted tree.

## Prototype and checks

First greybox one parcel wall and one moving slime with both weapons. Prove the two-hand loop before decorating. Test 30 alternating throws and 15 single-hand throws per side, simultaneous releases, floor drops, nearby normal grabs and exit while holding. Confirm one hammer per hand, zero stuck grabs and no leaked items. Test room-scale offsets and seated height. Force all scenery broken and check the last target stays reachable. Profile the busiest simultaneous break in headset against the empty field. Verify old/new saves, insufficient seed, repeated hits, single payment, reload, Fairy entry, rematch, both other gates and both themes. Report frame time, hand failures, time with no visible target, and any lost progression before shipping.
