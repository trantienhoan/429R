# 429 | Make the hunt worth choosing
Claude Code implementation brief • 28 December 2026 • proposed tuning for headset tests

Read 429-Playtest-2026-12-28-for-GPT.md and 429-Story.md first. Open [eight top-down plans](429-Hunt-Layouts.html). Preserve existing work. No production changes have been made by this brief. Put each new system behind a separately reversible setting. Start with one playable Bedroom before authoring all eight layouts.

## What to fix first

On Defence I, four offers produced zero plain hunts. Three alternatives paid more. At 26:38 the 12 Wrap, one-candy Bedroom competed with 23 Wraps and three candies for an eight-second Imposter. At 29:54 the alternative paid 29 and four. The Giant still included a hunt. Both Bedroom fights forced revives, so raising all damage would hit an existing difficulty spike. The first rooftop gained 108 health but the final boss still won. Leave boss balance and unlimited health alone for this pass.

Record before/after per room using a stable seed and slot. Log offered and picked hats, actual rewards, layout, target visible on entry, first find, escapes, rescue, final hit, walls down, wave counts, damage taken, healing sources, tree damage and time. Separate search from combat, headset pauses and shopping. Verify settings on prefabs and live overrides.

## 1 • A hunt with a punchline

- Keep all four rooms. Give Storage a decorated hunt on the first visit of a slot and one guaranteed full hunt per subsequent run using Storage or a compatible Playroom if needed. Do not overwrite tutorial, forced story or resumed stages. Bedroom and Living Room each offer a normal hunt and a distinct challenge. Chaos is an optional alternate on a later visit, never the sole search choice. Exclude the previous challenge per room per slot when possible.
- Compare both hats after modifiers. Start with the same guaranteed Wraps and candy count for equivalent choices, using the higher existing offer as the hunt floor. Put the difference into a single existing reward calculation shared by UI and actual grant. Never pay both old and new rewards. Track inflation before adding extras. Split one existing candy into an optional discovery only if the guaranteed offer stays accurate. Otherwise use toys and funny props for discoveries.
- Stage the joke. A laugh behind a shelf, a face peeking through books, then an escape around the bed. Choose an initial spot hidden from the actual tracked eye position, with at least two reachable approaches where possible. Check multiple rays to the face and body after props settle. Reject a visible spawn in front of the player. No fixed waits, forced crawling, mandatory destruction, or doors that unlock on time.
- For full hunts, use one decoy shell before the real catch on the first run and two on Defence I+. Each valid find is a deliberate hit or grab on the revealed head. Proximity alone turns the face toward the Knight. A successful shell hit cracks it, plays the existing puff and sends the laughing head toward a new valid cluster. Show a visible opening in the shell or a changed expression each time. The last head uses normal health, stamina and damage. A great final swing can finish instantly. Test one escape first. If it feels like a stolen hit, let a clean grab finish early.
- Implement the shell as a hunt-only phase before the Health FSM reaches death. Consume one event per shell, debounce overlapping colliders and projectiles, never steal a held object or respawn a destroyed objective. Disable shell handling during flight. Never emit loot, death, room completion or seed signals on escape. On the last catch deliver the original completion once. Preserve the unfound state across rescue. If all cover is gone, skip remaining escapes and expose the real head.
- Use Assets/Scripts/PlayGround/RunAwayPumpkin.cs for movement, faces and stamina. Inspect the actual Health and Damage FSMs and the stage owner before changing them. Scope to Adventure objective instances. StagePumpkinRescue must restore the same health and phase without granting progress. Keep the owner's corner markers untouched. Exclude bonus games, tutorial, throwable snowballs and special encounters.
- After 8 seconds without progress give an existing directional laugh, after 16 show a longer peek, after 25 move to an accessible nearer spot. Reset on a valid find. Provide a visual clue for muted play. No failure timer. If a player chooses to explore after the catch, trial keeping the decorated room for the seed pickup only where its actual order permits. Never hold progression hostage to a lost pickup.
- Wrong spots should have personality. Let a pillow reveal a wrapped sweet, a loose book reveal a tiny skull or a barrel expose a stunned spider. One surprise per room from existing pools. No extra mandatory kill, extra seed or passive health farm.

## 2 • Layout authoring

The HTML diagrams propose two new layouts per room alongside the current normal and separate Chaos layouts. Measurements are design guides. Confirm centre, floor, entry orientation, ceiling, existing prop footprints and Playroom extent in Assets/Scenes/2 Game Scene.unity. Do not paste world coordinates blindly.

1. Duplicate the marker pattern under a new layout root for each variant. Start with --Bedroom-- Pillow fort. Next use --MiniBedroom-- for Storage, --Livingroom-- for Living Room and --Livingroom_Jenga-- for Playroom. Leave originals intact. Reuse existing prefabs, sizes, colliders, grab points, breakables and materials. The gold rectangles are groups, never instructions to scale meshes.
2. Choose one compatible root before spawning anything. Use a shuffled bag per room and save slot, persist selected ID for retry/load, avoid immediate repeats. Maintain an explicit compatibility list. Force original layouts for scripted crates, painting, Jenga, tower and puzzle tasks until validated. Keep secret doors, paths, pictures, tutorial points, trigger zones and exit sockets free.
3. Validate each numbered hide, nearby navigation, target clearance, sightlines from standing and seated views, and an alternate route if a prop moves. Aim for 1.2 m clear walkways and 1.5 m turning space. Keep enough floor for the existing rig. Reject unreachable candidates and fall back to the base layout if necessary. No placement on the far side of walls. Re-evaluate on an escape or broken cover, never every frame.
4. In the Editor show spawn bounds, rejected candidates and reasons. Test at least 20 seeds per layout in both themes including all props smashed. Check reset, death, resume, stuck target and lost objective. Only one furniture set active. Compare frame time with the same room on PC VR at 90 Hz and profile on Quest before claiming performance.

## 3 • Return To Sender

In Assets/Scripts/Adventure/EncountersGreenMore.cs the current goal is two seals placed at ±31 degrees. Defence adds cover. The recorded player chased a loose marked ball for roughly 36 seconds. A wider view alone will not explain the rule.

- Keep the name. Make the throwing snowman the visible target. First throw from centre, clear wind-up, then hold position until the ball resolves. The hat card reads “Hit his snowball back at him.” Use a visible reaction on a successful return. Direct weapons can make him duck but cannot score. Replace the old side signs and their loose-ball markers.
- An actual strike toward him within a forgiving cone redirects the live ball to his chest. Allow either hand and normal melee tools. One throw ID, one score maximum. No automatic return on a miss. A grounded or expired ball loses its marker immediately and clears before the next throw. Protect against overlap, room reset and a second hit from the same projectile.
- After a confirmed hit he ducks and reappears at a visible, unblocked position within 25 degrees of centre. Verify line of sight from tracked eyes and a clear ball path. Lock position during the throw, never aim continuously after release. One incoming ball at a time. After two misses slow the next throw by 20 percent and centre him. No health penalty in the tutorial. A miss costs the opportunity, never erases progress.
- Replace OpenSeal, AnySeal and HasCover consumers in tests and bot logic before retiring the old path. Keep GreenEncounter completion, rescue and seed flow. Verify left/right, seated, offset player, loose ball, interrupted throw and no valid side position.

## 4 • Starting numbers for playtesting

All times below are targets for active play, never minimum durations. Keep the first clear forgiving. Read the existing Defence level once. Avoid multiplying already scaled stats twice.

| Measure | First run | Defence I | Defence II | Defence III |
|---|---:|---:|---:|---:|
| Full hunt seconds | 30–45 | 45–65 | 50–70 | 55–75 |
| Finds including final catch | 2 | 3 | 3 | 3 |
| Sender hits / first flight seconds | 2 / 1.65 | 3 / 1.45 | 4 / 1.30 | 5 / 1.20 |
| Sender target seconds | 15–25 | 20–35 | 25–40 | 30–45 |
| Imposter correct picks / candidates per set | 1 / 4 | 2 / 4 | 2 / 5 | 3 / 5 |
| Take Cover blocks | 3 | 4 | 5 | 6 |
| Under the Crates reveals | 2 | 2 | 3 | 3 |
| Barrel Surprise / Pillow Fight heads | 6 | 7 | 8 | 9 |
| Paint Panic slimes | 8 | 10 | 11 | 12 |
| Build It Back / Toy Fortress blocks | 2 / 4 | 3 / 4 | 3 / 5 | 4 / 5 |
| Additional post-challenge bugs in Storage / Bedroom / Living / Playroom | 0/0/0/0 | 1/0/1/1 | 1/0/2/1 | 1/1/2/2 |
| Rooftop tree attackers per 10 regular spawns | baseline | 3 | 4 | 5 |
| Simultaneous committed tree attackers | baseline | 2 | 2 | 3 |

- For Imposter reshuffle positions between picks with an honest visual tell. Increase variety before counts. Keep Under the Crates near its recorded 54 seconds. Change Paint Panic colour grouping or approach directions on later runs. Keep The Giant as one threatening bug. Exempt it, intentional solo encounters and full hunts from extra bugs. Cap post-challenge totals at the plain equivalent for that room. Add replacements as delayed reinforcements within the existing active enemy budget. Evaluate the Bedroom separately before any extra spawn.
- Rooftop ratios redirect existing regular enemies. Measure current ratios first and do not reduce existing pressure. Use staggered, clearly telegraphed attacks through actual gates. At Defence II+ alternate lanes. If a cap is reached, route the rest normally. Leave SeedTreeHealth and the benefit of extra seed pieces intact. Aim for the first meaningful threat within 8–12 seconds and roughly 15–30 percent tree damage for an attentive Defence I player. Perfect defence can take zero. Track tree and player HP separately. Preserve the current stage length, rewards and final boss.
- Keep unlimited HP. Measure damage, candy granted and actual healing separately, especially after boxing. If three comparable Defence I rooftop runs still gain health while the tree remains untouched, correct enemy priorities first. Only then trial reducing rooftop healing drops by 15 percent on repeat clears. Never silently scale damage with current health.
- Keep the typical run within about two extra active minutes. If longer, shorten repeated easy cleanups or remove a required escape on later rooms. Never add a mandatory search to every completed special challenge.

## 5 • Living Room bonus boxing

The two recorded Expert bouts ended around 24 seconds. Inspect Assets/Scripts/Bonus/SparringRound.cs, PumpkinBoxer.cs and the active bonus prefab under Assets/Prefabs/Bonus/Sparring/. Log actual bout overrides, pickShare, counter classification, head and body contacts, daze and payout. Gate 2 and the drawn boxer keep their own settings.

| Selected level | Bonus-only multiplier on current effective daze threshold | Desired active time | Opponent |
|---|---:|---:|---|
| Easy | 1.00 | 25–45 s | Clear single punches and long openings |
| Hard | 1.15 | 40–60 s | Guard repeated head shots and answer with a jab |
| Expert | 1.30 | 55–75 s | Alternate guards, punish repeated swings and feint before a counter |

Keep this table identical across first clear and Defence I–III. The selected boxing difficulty is the player's explicit choice. Retain three 28-second rounds and three downs in one round for a KO. A great player can still win early. Adjust existing behaviour parameters first. On Expert, after two same-line head hits guard that line briefly and leave the body open. After the first down introduce a jab after guarding, after the second mix in a readable feint. Preserve genuine parry counters at double value. Log whether taunt and wind-up windows grant double too often. Limit repeated scoring from one overlapping glove before increasing thresholds again. No forced waits or new invulnerability.

Measure active bout length, time to first down and fraction reaching round two. Do not confuse a 60-second bout with 60 seconds of damage toward a single-round KO. Check decision wins, bell, nonlethal player damage, rewards and payouts on quit. Prevent longer fights inflating healing by comparing total candies per fight to baseline before changing the reward formula.

## 6 • Two independent art fixes

**Hat skulls first.** Use ../art/Skulls/README.md step 3 and Skull-Family.png. Swap Skull_Blue to the Stuffs look with square sockets and a flush blue diamond. Give Chaos uneven sockets and one jagged purple inlay. Broad bone dome, heart nose, three teeth, no old horn. Keep the hats, clover, Skull_Pumpkin seasonal variants, spin, hand trigger, prefab paths, growth, physics, colliders and drops. Test all outcomes near the hand and at 3 m. Then follow the existing shelf and candle passes.

**Christmas intact picture.** ThemeHolidayJigsawMenu.cs explicitly keeps Picture_Hang_4 on the pumpkin portrait. Add a Christmas-only canvas binding to the intact prefab using the existing holiday material workflow. Audit LairPortraitMenu, theme rebuild order, runtime overrides and pooled resets. Leave Picture_Hang_4_Broken on Tangled and the big puzzle on Sled Ride. Leave Halloween original. Do not replace a shared atlas or the entire frame.

Art direction • A crowned snowman holds a tiny green-lit Fairy jar just outside his grin. The jar illuminates his mitten. Behind him, his shadow on the castle wall forms the jagged pumpkin crown. One bright green focal point, dark indigo surround, gold rim, no text. For immediate testing reuse an approved winter wall painting with correct aspect until the story art exists. Give Lair_Specimen_Board a separate winter card showing a spider acquiring snowy armour in three silhouettes. Verify intact, broken, completed, reset, disabled puzzle, restart and Christmas → Halloween → Christmas. Check the artwork in a build.

## Delivery order

1. Baseline logs and screenshots, then isolated frame and skull work. Keep independent changes reversible.
2. Bedroom Pillow fort plus reward parity, one escape and rescue tests. Headset checkpoint before replicating layouts.
3. Sender duel and isolated Expert boxing test. Check five bouts per setting and retain surprising skill wins.
4. Remaining layouts and challenge counts. Run three comparable Defence I runs, then smoke-test first run and Defence II–III. Tune rooftop last.
5. Report measured versus proposed times, bugs, pick rates, candy totals, revives, performance and unresolved headset checks. Preserve save progression, seasonal switching, existing story, no snow on tables, no new rest prompts and no additional haptics. Keep Back Road out of public tips, store content and trailer.
