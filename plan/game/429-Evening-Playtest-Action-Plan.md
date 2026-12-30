# 429 | Evening playtest action plan

28 December 2026 · Claude Code handoff · Proposal based on the [evening report](429-Playtest-2026-12-28-Evening-for-GPT.md). No fixes or owner approvals implied. Preserve concurrent changes. Check the actual branch, scene and assets before editing. Use separate changes per pass. Record Editor tests separately from headset results.

## First playable pass

1. **Arrive in a clean room.** In GreenPathRun.Teleport keep the journey and green flash. While occluded, stop emission, clear existing particles and hide path, hallway, travelling tube, transit clouds and their local lights before FadeIn. Retain cleanup callbacks and restore swapped objects and lighting even on cancellation. Do not hide the destination's own clouds. Avoid lengthening the blackout. Check first visible frame and next three seconds across all destinations, skipped travel, missing fader and rapid retry.
2. **One summon per room.** In SpiderBrain.UpdateCall acquire one shared Adventure room allowance after eligibility and before starting the call. Consume once when the call commits, before the cry, rally and spawn queue. The original caller may finish its existing queue while alive. A replacement or second mini boss cannot start another. Do not mark a denied caller as the active caller. Keep ordinary spawns, boss arena and gate modes independent. Reset at genuine new-room creation, preserve through revive and same-room reload. Test simultaneous eligibility, death during queue and a full enemy cap.
3. **Make the laugh worth following.** In EncountersHouse.BoxMountain place four plausible clusters and a fifth if clearance allows. Start with 3-5 objects each, mix barrels and cartons, keep comparable silhouettes and avoid a unique prize marking. Sample a reachable non-nearest site out of the entry sightline. Preserve authored hides, 1.2 m routes, 0.95 m spawn clearance, doors and usable teleport surfaces. If crowded, shrink the cluster count. Let empty space form paths. Never block the only route.
   - Replace the global destruction percentage with target-cluster exposure or direct discovery. Clearing all decoys cannot reveal, kill or complete the target. Keep existing runner rescue, actual hit and seed pickup. Test chain explosions, destroyed hiding cover and early loss of the head. A stray physics event cannot win the room.
   - First pass keeps the head in one place. Let it laugh directionally. After 12 seconds without progress shake one nearby box. Decoys can yield existing small loot within the room budget. Avoid spawning a bug at every wrong guess. Measure time to first search action and first find across at least 20 seeds. Keep fast lucky finds.
   - The seven layouts already exist behind a switch. Test Midnight Reading first, then expose the seven via Trial or a temporary Editor session. Preserve the current release switch until the owner accepts them. Test each layout for stuck targets, blocked exits and performance. Do not add a second decoration pass to authored rooms.

## Use the room with a purpose

Use walking, teleport and throwable interactions available in the mode. No required physical sprint or real-world reach across a room. Keep near targets for seated players.

| Encounter | Start here | Pass condition |
|---|---|---|
| Barrel Surprise | Seven barrels at 1.5-3 m. Start in view. | A single swing cannot clear a cluster. |
| Barrel Ambush | Nine barrels in staggered arcs at 1.5-3.5 m, centres at least 1.6 m apart. Two active heads, 3 s first-run exposure. | Telegraph off-axis pops. Give a valid throw or movement route before timeout. |
| Build It Back | 5 m bridge, four missing sections, two supply piles, laughing head at far end. | Build from either side, replace lost pieces, enforce one credit per socket. No extra compulsory trips. |
| Toy Fortress | Two forts with different weak points. | Each presents a different throw. |
| Paint Panic | Start distant slimes beyond arm reach with paint nearby. | A seated player can throw before they close in. |
| Take Cover | Two sequential positions. | Warn before moving the threat. |
| Under The Crates | Mix near and corner groups. | Two credible choices from entry. |

Check Adventure Settings, Protect The Green and Hunt And War alongside the encounter code. Tune local positions and generated counts together. Keep unrelated modes unchanged.

## Permanent armor is a separate save change

Use [the maintained armor brief](../../docs/429-Permanent-Armor.md). KnightArmor.NewRun currently clears ownership. Separate slot-owned pieces from remaining run armor. Keep equipped visuals and stats at zero armor. Never drop owned pieces. Refill only on a genuine new adventure. No refill on revive, reload or slot switch. Apply bonuses once. Migrate from known ownership only. Never infer missing history. Use disposable copies to test migration, save during boss, loss, victory, switching slots, reset and deletion. Proposed pool is 10/20/10/10, 50 total. Confirm tuning independently of ownership persistence.

## Art and lighting

![Workbench style reference](../art/429-Snowman-Workbench.png)

Use Concept A. The render is a style guide. It shows 12 openings. **Keep the actual 13-hole fan**, all Hole_00 through Hole_12 transforms, mallet posts, stool, hit zones, dynamic scoreboard texts, timers and score keys. Do not rerun the legacy 20-hole setup. Gold flush rims, deep green wells, oak tread, jade fascia and two solid slate posts. No snow on top. Palette slate #233345, jade #087358, oak #D58A43, gold #FFD060.

In ThemeWhackChristmasMenu.BoardBulbs take the panel face alone, excluding posts. Inset bulbs about 7 cm and clamp halo bounds to the frame. Rebuild only the intended decoration and check the serialized result. Verify both eyes from the stool and oblique views during rise and sink. Preserve Halloween art and all numeric fields. Defer the chimney variant.

Update Paper_Box_0 through _5, Candy_Box, Empty_Bottle_1 through _5 and their corresponding broken pieces. Use clean folded cardboard, tape, sparse clover marks, faceted amber, emerald and blue bottles. Keep pivots, colliders, break rules and stack dimensions. Avoid Wood in new material names because of weapon drop logic. Leave intact candies unchanged. Give Candy_Drop two wrapper fragments and coloured crumbs derived from the source candy. Reset pooled colours and test all six consecutively. Check mass break cost and unintended weapon drops.

## Weapon comparisons

- **Bow already changed.** Follow [the bow handoff](429-Bow-Grip-Handoff.md) for validation only. The owner withdrew the through-the-gem shot. Skip the old grip and arrow edits from point 11.
- **Infinity Hammer.** Baseline 37/64 hits, 540 points. First trial retains manual release, immediately shows the next ready hammer, dissolves confirmed impacts into a brief flash and local fragments, and retains seven-second misses. One impact and score per throw. Separate pending throws by ID. Test 16 versus 19 m/s. Keep Tower behavior independent.
- Later compare an optional hold-grip throw with deliberate forward swing, direction check, minimum speed, per-hand rearm after slowdown and protection against backswing releases. Never reward shaking. Try a line of five moving targets. First test a giant lane smash at eight confirmed consecutive hits. Grow the effect away from the face and consume it once. Defer new competitive records until rules settle. Keep old scores intact.

## Review

Provide short before/after clips of a landing, two wrong piles then the right one, a returning mini boss and a seated barrel throw. Include an armor slot matrix, all 13 holes firing, intact/broken prop pairs and bow side views. Use existing sounds and damage haptics. Preserve both themes, first-timer assistance, boss balance and the owner's build workflow.
