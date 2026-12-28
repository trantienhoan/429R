> Reference copy • [Open current project source](../../docs/429-All-Gates-and-Runner.md). If the files differ, use the current source.

# 429 | Three gates and the Back Road

Claude Code implementation plan · 24 December 2026

**Outcome.** A player can glance at three decorated trees, understand the games behind each, and get into a favorite activity in a few seconds. The south road is available from the start. A short visit earns lasting progress toward future Knight gear. Home always takes the player back safely.

## 1. Start here

Read CLAUDE.md and [the story reference](../../docs/429-Story.md). Gates are optional diversions. Keep the Knight, Green Fairy, seasonal enemies and saved story state intact. This plan authorizes the Gate 3 and runner work previously left at design review. It takes precedence on menu, currency and exit rules. Use the detailed briefs below for implementation specifics. Read the current working diff and progress notes first, coordinate Unity access, and reuse any completed changes.

| Existing brief | Carry forward | Revision |
|---|---|---|
| [Gate 1](../../docs/429-Gate1-Winter-Range.md) and [progress](../../docs/429-gate1-range-progress.md) | Two weapons, field layout, XR grip rules, trees | Both range games earn Clover Coins. Keep the real unlock prices and RocketAway behavior in mind. |
| [Gate 2 and wallet](../../docs/429-Gate2-and-Clover-Coins.md) | Six fighters, match rules, wallet and tests | Extend the same service to Gate 3 and the runner. No second wallet. |
| [The Back Road](../../docs/429-Endless-Runner.md) | Distance curve, access, recovery and tests | Use the south rooftop entry. Remove the duplicate Gate 3 menu card. Make the normal catch a local result with instant retry. |
| [Adventure and gates](../../docs/429-Adventure-and-Gates.md) | Preserve main Adventure transitions only | Do not require seed planting or extra rounds after the new activities. |

Inspection was static. Verify all scene overrides, theme replacements, setup menus and live availability before changing them. Do not edit serialized PlayMaker arrays by hand. Keep unrelated modifications, previous save slots and the current PC build intact.

## 2. One simple entrance per activity

| Entrance | What the player sees | First action |
|---|---|---|
| Gate 1 • Christmas Slime Range | Archery / Infinity Hammer | Pick a weapon, hit a warm-up target |
| Gate 2 • Boxing Club | Boxing Arena / Fight Club | Pick difficulty, optional face, ring the bell |
| Gate 3 • Winter Sports Club | Ball Valley / Snow Bowling | Select a rack or roll a warm-up ball |
| South roof • Back Road | A trail of candy and an open road | Cross the marked start line |

- Use Adventure/GatePicker, GateLobby, AdventureSettings, FreeGame, FreePlay and FreePlayBests. Paths in this document start under Assets/Scripts unless stated otherwise. Build a single list of visible activities per gate, shared by floor circles, StoryFairyBoard, replay pan, medal shelf, last selection, results and manual browsing. Two game cards plus Back. No Challenge versus Free Play page or hidden activity accessible via stale replay. Keep the demo's restrictions. A missing asset should show a clear unavailable state, never start a different game.
- All three locked paths use giant pines. Bow and hammer for 1, gloves and belt for 2, a cue, numbered ball and bowling pins for 3. Replace the earlier running boot idea. Keep ornaments readable from the centre. A hit shakes snow loose and opens a Knight-style plaque with the games, actual cost, owned count and how to earn the missing item. Current Gate 1 progress notes report one Boss Seed per seal. Read each SeedLock price at runtime. Only offer choices where alternatives exist. Confirm payment separately. Repeated hits never purchase. Break the seal and clear the entire tree silhouette from the circle on successful payment. Preserve Cube_1/2/3, Gate_1/2/3, PathGate and paid slots. Test the existing RocketAway animation with the larger canopy. Avoid a tree flying through the headset. Keep Halloween versions readable. Never block the south road.
- New sessions are independent of the campaign. No seed piece drops, tree handoff, forced healing, menu spam or loss of campaign HP, items, Wraps or lives. Only Clover Coins, eligible records, medals and cosmetics persist from the new activities. Reuse any intentional existing runner records and earned achievements. Exit gives Rematch, Other Game or Home, with Retry and Home for the road. Keep the player outside the auto-entry zone on return. No automatic restart.
- **Owner decision, 25 December 2026. Retire all six legacy challenge routes.** Remove Defend the Pot, old Shooting Slimes, old Pumpkin Boxing, Snowman Bridge, old Run and Snooker and its Bowling extra from player access. No archive board, extra entrances, Adventure relocations, bonus offers or gate-to-tree handoffs. Keep the six redesigned activities and south runner above. This overrides previous preservation instructions. Preserve shared components, unrelated story encounters, existing purchases, achievements and records.
- Check GatePicker.Asks and First, PathGate, StoryFairyBoard, lobby pan, last-played IDs, replay, extras, setup tools and GAMESTAGES fallbacks. A missing game or old selection should safely return to the current picker or Home, never launch a retired route. Handle obsolete in-progress saves without wiping progress or granting a free win. Preserve normal Adventure and its legitimate early victory. Audit GATE_CAULDRON, GATE_BOXING, GATE_VALLEY, ALL_GATES, GATES_WON, SLIMES_HARD, KNOCKOUT and cooking unlocks. Report blocked achievements and propose replacement criteria. Do not silently award or reset them.

## 3. Gate 1 • Two ways through the same field

Use the new range from the current working tree if present. Otherwise implement the linked Gate 1 plan from ShootingSlimesStage and the existing range helpers. One minute after the warm-up hit, unlimited shots. Missing a target is harmless. No face splats, health loss or full survival-stage difficulty chooser.

- **Archery.** One bow. Reward deliberate shots through parcel gaps and bells on giant hats. Keep existing bow assistance and use one visible impact cue. A golden bell adds points once per valid hit.
- **Infinity Hammer.** Each empty hand independently equips one hammer on a fresh Grip press. Ordinary reachable grabs and UI take priority. Release throws. Immediately offer the next hammer on the next squeeze while earlier throws are airborne. No automatic throws, forced returning hammer or inventory interaction. Pool thrown hammers and reserve both hand slots. Allow one smash-through before a slime hit.
- Offset low parcel piles, snow forts, candy canes, small pines, bells, sleds and crates. Every play prop breaks or reacts. Keep a clear near zone and centre lane. Slimes cross gaps, leap walls, weave around trees and peek from presents. A box helmet pops off and exposes a surprised slime. Never require shooting through solid cover. Keep one target visible, suitable for seated height, and supply at least 15 scoring opportunities. Restore cover between attempts. Retain invisible safety boundaries.
- Check both hands, rapid alternating throws, bow pickup, ignored held Grip, no leaked equipment after pause, exit or tracking loss, and the field with every prop broken.

## 4. Gate 2 • A tournament or a personal rivalry

Reuse Bonus/PumpkinBoxer, SparringRound, Adventure/FreeGamesBoxing and Gates/BoxingGate. Keep existing difficulty progression, glove wear and stamina. Verify current serialized durability before changing HP. Never apply a previous health buff twice.

**Boxing Arena.** One knockdown for each challenger, then three against the Champion. The Clown taunts, the Wall guards high, the Rabbit darts and tires, the Brawler overcommits and the Trickster feints. Champion phases borrow those lessons in sequence. Body hits lower a high guard. A missed heavy punch gives a real counter window. After a repeated player pattern, bias one defense for one exchange. No perfect reads or attacks from behind. Give each a recognizable entrance under two seconds. Use local match health. A loss ends only the tournament.

**Fight Club.** One opponent, one 180-second clock and unlimited arcade KOs. Use a one-round custom bout with koKnockdowns = 0. Count real down transitions, not KnockedOut. Rebuild the same fighter in about two seconds, including selected face and style. Count recovery inside the clock. Occasionally the gloves catch and replace the head. A knockdown accepted before the bell counts once even if the rebuild finishes later. Freeze score at the bell. Track KO count, fastest KO and measurable defense stats. Opponent hits affect match stats only. Freeze on pause or tracking loss. No early knockout cap.

Keep the painting booth available as customization inside both modes. Preserve old scores and bonus rounds outside these cards. Put personal records and a grabbable replica belt on the lobby shelf after the gameplay and rewards pass. Replacing a broken trophy must never pay coins.

## 5. Gate 3 • Winter Sports Club

### A. Ball Valley

Inspection points include BallValley/BallValleyGate, BallValleyPlayer, BallValleyStage, ValleyShrink and Adventure/FreeGamesGates.BallValleyGame. Ball_Valley currently has 15 balls, a 300-second shrink, six seconds of player credit and a black ball with triple weight and 150 health. The menu says about four minutes. Read effective settings when generating labels.

Inside the single Ball Valley card, offer **Peaceful** first and **Battle** beside it. Remember preference only after a deliberate selection. Keep separate record keys. Use the same six mountain caves, cue, rolling physics and Christmas scenery for both.

1. **Peaceful.** Start with six stationary colored balls in a loose reachable rack. Provide a replacement cue if dropped out of bounds. Allow punches and cue shots with either hand. No hunters, shrink, damage, boss, urgency or clock. All six pockets are valid. A softly lit suggested cave teaches the first shot and never rejects another legal pocket. After the sixth, compact results offer Rack Again or Home. Use a few tested layouts and keep bank-shot lanes clear.
2. **Battle.** Keep the 15-ball hunt and black boss. Introduce groups visually with staggered drops, avoiding a player collision on spawn. Start with a clear lane and a brief readable preview of the six mouths. Preserve the configured five-minute limit for the first test. Display “15 balls, then the black ball” plus a live remaining count. Show the shrinking rim and late warning with floor marks. Finish locally on timeout. 
3. **Credit players can see.** A gold clover outline appears on a ball the Knight strikes and fades with the existing credit window. Carry the same attribution through valid bank and chain shots. A cave flashes gold for a credited pocket. A ball pocketed by rivals without credit visibly spits back into the field from a safe position. No mystery reappearing balls. In Peaceful, fix accidental drops by repositioning the ball without a score.
4. **Living caves.** One mouth opens as a ball approaches, cheeks bounce when it swallows, then it gives a puff of snow. Use simple mesh poses and existing effects. Keep the scoring volume stable and never move the camera. An occasional wrapped present can tumble out as a breakable visual toy with no rewards. Pool it. Never obscure the next shot.
5. **Final ball.** Spotlight the last cave and show a crown shadow before the black ball lands safely. Signal that either breaking or pocketing it wins. Test a new casual-only minimum of 30 seconds left on boss arrival if players often clear ball 15 near timeout. Keep this trial independently switchable and tag assisted records separately. Never award twice if the boss breaks and enters a hole together.
6. **Critical completion change.** Peaceful already reaches EndFree(true), but BallValleyGame.Scored currently excludes it and the rack control can call Play.Again. Award from one confirmed rack completion, before reset, not from opening Results, choosing Rack Again or exiting an endless activity. Require all six unique legal pockets arising from actual play. Keep peaceful records as fewest strokes if stroke tracking is reliable. Never make calm play a time trial.

### B. Snow Bowling

Trace Adventure/FreeGamesGates.BowlingGame through BallValleyGate's bowling coroutine, Bowling/BowlingStage, BowlingRollAssist and GateRun. Free Play borrows the bowling arena from an inactive Valley prefab. Preserve that isolation. Ignore stale comments calling bowling Gate 2. The current Valley prefab sets 120 seconds per round. Special Stage Trials.asset has times = 0 (Original), with a 45/55/60-second Short preset available. Do not change the global trial or campaign bonus to alter casual bowling.

1. One lane by default, three rounds. Offer two or three lanes as an optional harder setting. Put all active casual lanes ahead of the Knight so seated players need no rapid 180-degree turns. Use existing lane selection, supplies, roll help and a clear active-lane glow. Never require bending to the ground or a forceful overhead throw.
2. Prototype the **45/55/60 s** round limits locally with matching shorter rack requirements as a baseline. End a successful round early. Aim for a 2.5–3 minute set with transitions. Pause between rounds only on request. Keep the round objective visible and one fair final roll if already released before the bell. Resolve once with a bounded settle timeout.
3. Keep the six-pin footprint and existing pin detection. Skin pins as stacked snowmen. Hats and carrot noses fly off on impact. A last standing pin wobbles and grins. Remove damaging divers and mandatory combat from casual lanes. Decorations beyond the pins break, keeping scoring colliders clear. No reward for hitting scenery alone.
4. Round one teaches a normal roll. Round two offers a heavy gold ball for a direct hit or a bouncy rubber ball for a bank shot. Round three offers a split ball or snowburst ball. Keep a normal ball available. Split into three pooled children only after crossing a safe line, limited to the original lane. A snowburst affects nearby pins in that rack only. Never launch pieces back toward the headset.
5. For casual rounds provide two throws per rack. A first-roll clear is a strike, second-roll clear a spare. A miss resets only after both rolls. Use logical pin IDs so fragments and simultaneous effects cannot duplicate credit. Trial round goals of 1, 2 and 2 cleared racks total across active lanes. Reuse working scoring when equivalent. Never multiply goals and rewards blindly by lane count. Show rounds won, strikes, spares and best score. No fake strike if an unthrown ball or decorative physics clears a rack.

## 6. Back Road • An independent fourth destination

BackRoadRunner.Available checks active GAMESTAGES states, spawn readiness and death. The opening is on the south arm. Gate 3 currently also links to BackRoadGame, which uses StartPractice. Normal and practice catch paths differ. Remove only the duplicate card. Keep its code, saved scores and return behavior usable. Verify the actual rooftop and setup generator, including early tutorial states.

1. **First visit.** Show a moving trail of candy and a running Knight sign on the south arm. No key, tree, gate purchase, boss victory, tutorial completion or Fairy rescue required. A preview opens before entry. Crossing the line commits. Backing out before it restores the untouched rooftop. Preserve all three StoryStart states and the first meeting's flags. Never trigger the start attack while away.
2. **Comfort.** Preserve stick and optional arm movement. Avoid demanding a sprint or physical jump. Support seated steering. Keep gentle carry and respect comfort effects. Show a readable lane preview and a clear path through each obstacle group. Visual stumble stays on the obstacle or hands. Never add headset shake, hard sideways snaps or forced head turns. Restore locomotion, teleport, vignette, held items and movement modifiers exactly on exit.
3. **Distance progression.** Reuse Runner/RunnerPacing and Assets/Resources/Back Road Pacing.asset. New pacing is already enabled. Keep the 250 m safe stretch, 50 m blend, 3 s warning, 15 m clear stretch per 100 m, and blast start no earlier than 500 m. Never restart rewards or reduce difficulty by walking backward.

| Distance | Play experience |
|---|---|
| 0–100 m | Wide candy trail, gentle first obstacle, giant trips comically behind. No catch or blast. |
| 100–250 m | Snowy village. Two safe openings, optional candy arc. No catches even after a mistake. |
| 250–500 m | A warning, clearly closing footsteps and the real chase. Introduce occasional single openings after the blend. |
| 500–1,000 m | Clouds and an occasional telegraphed bug. Give a clear lane to avoid it without punching. |
| 1,000–1,600 m | Alternate short intense sequences with playful candy trails. Add a best-distance marker. |
| 1,600 m onward | Cap speed and density at the tested final curve. Vary patterns, retain recovery stretches and avoid impossible combinations. |

4. **Finish.** Replace the default caught-to-death transition for this independent activity with a playful giant catch, distance, candies, record and earned coins. Keep Adventure death untouched. Reuse practice cleanup where appropriate without losing legitimate RunnerScores, EXP or existing milestones. One-action Retry resets the road, chase, temporary speed and score. Home restores the original rooftop story state. Distinguish intentional Finish from abandoning a run. Never reset the tutorial or grant a story clear.
5. Test multiple roads under RunnerRows, RunnerRoad, RunnerChase, RunnerExtras, RunnerGiant and RunnerShow. Check obstacle reachability at maximum candy speed, late lane changes and overlap of blast warnings with obstacles. Always leave a safe lane. Reuse the runner's existing visuals before adding new assets.

## 7. One Clover Coin economy

Use **one** profile-and-slot wallet, one reward calculator and one results receipt across all activities. Implement the persistence, snapshot isolation, validation and duplicate protection in section 3 of the Gate 2 brief first. Do not relax Practice globally. Clover Coins are permanent, distinct from revive coins, seeds and Wraps. No cash purchases. Display balance in inventory and on results for the future Armory. No paid item is required to play.

Start near **5 coins per successful active minute**. These are provisional, not measurements. Use one highest qualifying tier, never stack tiers. First qualifying finish adds 3 once per top-level game per save, including the runner. Seven bonuses maximum, 21 coins total. Both Valley variants share that first bonus. No reset for theme, difficulty, rerack, retry or personal record.

| Activity | Repeat payout | Example |
|---|---|---|
| Archery / Infinity Hammer | Each 60 s. At 3 / 7 / 11 valid target scores pay 4 / 5 / 6 | Three Silver rounds pay 15 |
| Boxing Arena | Victory Easy 10, Hard 15, Expert 20 | Hard in 3 min pays 15 |
| Fight Club | Valid full bout with 1+ KO and engagement in two minutes. Pay 10 + min(8, floor(KOs × weight)). Weights are Easy 1, Hard 1.5, Expert 2 | Five Easy KOs pay 15 |
| Peaceful Valley | Six legal pockets complete one rack for 5. No timed bonus | Three one-minute racks pay 15 |
| Battle Valley | Defeat or pocket the boss for 20. No extra per ball | Four-minute win pays 20 |
| Snow Bowling | Finish all three rounds. 0 / 1 / 2 / 3 rounds won pay 0 / 6 / 11 / 15. Add 1 for at least one strike and 1 for a spare only on paid sets | Three wins plus both bonuses pay 17 |
| Back Road | Highest genuine distance reached at 100 / 250 / 500 / 1,000 / 1,600 m pays 2 / 5 / 10 / 18 / 25. Then +5 per full 500 m beyond 1,600 m. Require meaningful steering or collection through the course | 500 m pays 10 total, not 17 |

Runner tuning assumes about two minutes to 500 m. Measure before locking prices. Only a catch or deliberate Finish settles earned milestones. A catch is a valid runner finish. Unconfirmed exits, passive auto-carry, forced cleanup, invalid runs and warm-ups pay zero. Use actual traversal plus at least one deliberate steering, successful dodge or intentional pickup action per earned distance segment. Validate input access on seated/stick play. Never reward repeated crossings or a respawn at the same marker. Display the next threshold and amount already earned. Avoid a time-based idle reward.

Use a distinct attempt ID for each actual round, set, rack, bout or road run as appropriate. Settle a bowling **set** once, not once per lane. If a match already settled, Home and Retry never revoke or repeat it. Keep records, campaign achievements and coin eligibility independent. Verify slot changes, crash recovery, stale callbacks, deletion and recreation. Use cosmetic pooled reward effects only after durable success.

## 8. Delivery order and acceptance

1. Record baseline routes, current WIP, editor version, old save fixture and active settings. Verify both themes. Add independent feature switches for each gate, runner and settlement. A disabled feature must never restore retired challenge access or erase coins or unlocks.
2. Build the shared two-card selector, tree plaques and wallet with simulated results. Test eligibility, threshold boundaries, rounding, all first wins, duplicate finish, slot switch and failure recovery before connecting gameplay.
3. Finish Gate 1 and run a scored minute with each weapon. Then Gate 2 with a full Arena and a 180-second Club run. Continue to both Valley variants, a full bowling set and the independent runner. Do not edit one shared scene from simultaneous sessions.
4. Run new and established slots through locked, paid, first meeting, missing Fairy and post-victory states. Test both floor and Fairy entries, repeated Home and Retry, disconnect, pause, focus loss and exit mid-game. During Free Play no new mode may alter the saved campaign snapshot, spawn a campaign seed, fire a legacy gate clear or change the selected slot. Verify no retired route can launch and the main Adventure still reaches its ending.
5. Validate seated and standing play, left and right hands and room-scale offsets. Stress simultaneous breakables, both throwing hands, all bowling effects and max runner speed. Profile CPU/GPU p95, allocations, object counts and dropped frames versus baseline. Reuse materials, pooled props and existing sounds. No new real-time lights per prop, repeated scene scans or per-frame allocation in action loops. Check 20 retries for leaks.
6. Run at least 10 matched attempts per tier before final balancing. Compare typical and advanced players. Log both successful and all-attempt coins per minute including failures and rematch overhead. Flag >20% discrepancies, especially short peaceful racks, runner auto-carry and speed-assisted throws. Adjust rewards or qualifying thresholds before adding grind. Do not interrupt a relaxing game to force a target duration.
7. Return one progress note with changed files, toggles, route and achievement checks, wallet before/after, actual economy table, headset evidence and remaining unknowns. Mark simulated and untested cases. Keep changes reviewable by phase. No publishing, commits or overwriting the existing PC build without owner direction.
