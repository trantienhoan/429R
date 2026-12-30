# 429 | The Last Tower • Skills and hordes
28 December 2026 • Claude Code handoff • design and prototype targets only

Read [The Last Tower](429-Gate1-Last-Tower.md) first. This update replaces its ordinary monster density targets and adds the weapon progression loop. Preserve the weapon choices and unlocks, three destructible supports, dangerous fight on foot, per-weapon records and isolation from Adventure. No new permanent combat stats. No changes to other gate games. No separate auto-attack character. The Knight aims, draws, throws, slashes and blocks.

## The first five waves

Give the player one starting element at rank 1 after they choose a weapon. Preview three of the four elements, with a free swap to see the fourth. The ring starts combat. A bow with Lightning I already jumps from the struck Hopper to a second. By wave three, the player can see bolts cross a lane. After the first Slime King dies, touching the charged clover on a temporary stand facing the player between waves can fuse two skills into an Ultimate. If the tower has fallen, place the same reward at comfortable reach on the results stand between waves.

- Two active element slots. Each has five ranks. Four elements make six unordered pairs. A rank 5 element plus a DIFFERENT rank 3 or higher element qualifies. Either can be the rank 5. Show the resulting Ultimate and both progress tracks when previewing a second element. No hidden third ingredient.
- Each fifth wave awards one bankable gold clover on clear. Never waste it if the recipe is incomplete. When a pair qualifies present the evolution immediately at the next safe choice, including the break where the last rank was earned. No random chance for a qualified recipe. A player can defer. One clover buys one Ultimate.
- Evolving replaces the two effects with one combined effect retaining both original functions at least at their acquired strength. Store it in a separate Ultimate slot. Clear both basic slots and offer a fresh starting element from the two unused types. At most two distinct, disjoint Ultimates per run. Unlock the second only after the next clover. No duplicated basic effects after fusion.
- After the second fusion, offer small diminishing weapon damage improvements, quicker special recovery within a hard floor and a repair or on-foot guard. No more independent projectiles or effect emitters. Skip tower-only offers on foot. No extra lives or returning to the tower.
- Keep all combat power and XP local to this attempt. Clear on retry, cash-out, quit and slot switch. Previous bests and discovered recipe icons may persist per slot. A recipe earns no extra Clover Coins. Use a shape distinct from currency for the gold clover, or call it a Bloom and use a flower bud.

### XP and choice economy

1. Hopper or Gift Hopper 1 XP, Flyer 1, Ram 3, Slime King 8. No physical XP drops. A single pooled green pulse to the weapon for a batch of kills. No XP for cleanup, a merge, a missed projectile or an escaped unit. Keep original identity weights through merges.
2. Starting level 1 has one selected rank. Trial XP costs to reach levels 2–8 are 6, 8, 10, 12, 14, 16 and 18. Total 84 XP buys seven picks. A focused player needs four more ranks on the starting skill and three on its partner. Target the first possible fusion at the wave 5 clear. Widen the time between picks after that. Track carry-over. Never lose XP because of a pause, merge or transition.
3. Show three cards at a safe wave break. Up to two pick screens per break. Bank additional levels visibly. Freeze enemy admissions and hostile damage during that break only. Require a deliberate touch, trigger or pointer confirmation with release debounce. No swinging through two cards. Resume on ready. Use existing Knight-style cards. Show current and next size, effect and recipe icons instead of paragraphs.
4. With two skills equipped, offer each legal rank-up and a weapon perk. With one equipped, guarantee its next rank where possible plus two available partners. Allow a free cycle to the omitted partner. At a max rank, fill spare choices with weapon perks. Guarantee an available recipe path. One optional reroll per five waves. Cards and spawn randomness use separate deterministic streams.
5. Example path with the trial roster below. Wave 1 clear grants one pick, wave 2 two picks, wave 3 one pick, wave 4 two picks, wave 5 one pick plus the Bloom. That gives seven rank-ups with 9 XP left over. If two choices at one break feel slow, test a single panel with two spendable levels before reducing the rewards.

## Make the power visible

The following are initial tuning values in rank order I / II / III / IV / V. Damage D means the reference damage of one regular full shot, initially 20. Base direct damage is paid once. Test identical enemy packs with all three loadouts. Grow projectile trails at distance, impact footprints and number of affected enemies. Keep grips, hand meshes, arrow nocks, collision near the face and shield visibility stable.

| Element | Size and reach | Additional power |
|---|---|---|
| Fire | Burning patch radius 0.6 / 0.85 / 1.1 / 1.4 / 1.8 m | Total burn 0.4 / 0.6 / 0.9 / 1.2 / 1.6 D over two seconds. Refresh duration, no stacked emitters. |
| Lightning | Jump reach 1.4 / 1.7 / 2 / 2.3 / 2.6 m | Jump to 1 / 2 / 3 / 4 / 5 distinct neighbours for 0.4 / 0.5 / 0.6 / 0.75 / 0.9 D each. |
| Frost | Pulse radius 0.8 / 1.1 / 1.4 / 1.7 / 2.1 m | Slow 20 / 30 / 40 / 50 / 60 percent. At III briefly freeze on repeated hits. At V freeze small slimes for 1 s on first pulse. Give them recovery immunity. |
| Blast | Burst radius 0.7 / 1 / 1.3 / 1.65 / 2 m | Splash 0.35 / 0.5 / 0.7 / 0.95 / 1.25 D. Push light enemies away from the support. |

### Six ultimate recipes

| Pair | Ultimate | The change players should immediately notice |
|---|---|---|
| Lightning + Frost | Winter Crown | Freeze a 3 m patch. Fork bolts through up to 10 distinct targets. A frozen kill shatters nearby ice in one shared burst. |
| Fire + Blast | Dragon's Breath | A 3.2 m opening explosion sends a burning wave 6 m back along the incoming lane. A kill can start one secondary blast. |
| Fire + Lightning | Sunstorm | Electricity ignites up to 10 enemies. The furthest burning target calls a second bolt down into its cluster. |
| Frost + Blast | Avalanche | A wide ice wave rolls down a lane, pushing attackers off a support, then shatters once. |
| Fire + Frost | Steam Hammer | A freezing ring holds the crowd for a beat, then a hot pressure wave cracks armour and burns survivors. Keep steam low and brief. |
| Lightning + Blast | Thunder Bell | A struck enemy becomes a beacon. Two delayed thunder rings hit the crowd even as the player turns to another support. |

Keep the fused base effects on every valid attack. Add the spectacular effect on the first hit after evolution and then every third committed hit, with one shared minimum interval per Ultimate of 0.8 s. One draw, throw, slash or shield release is one attack ID. No procs from other procs, splash, repeated colliders or a returning weapon. Make the next powered strike obvious with three glowing clover leaves on the weapon. Show a tiny ready cue for each Ultimate. Keep floor-based effects usable after collapse by projecting from impact toward incoming enemies.

Make evolution a genuine jump. Benchmark against the same maxed primary and its rank 3 partner BEFORE fusion in a fixed dense lane. Aim for roughly 2–3 times the crowd damage or equivalent prevented support damage over a six-hit test, with a visible change of behaviour. Adjust damage and area before adding more effects. Bosses resist hard freezes and repeated pushback. Never remove the need to aim.

### Weapon identity

- Bow: direct arrow impact chooses the centre. A charged precision hit extends forward through the lane.
- Hammer: landing or direct impact triggers once. Alternate hands for fast throws. Share the Ultimate interval between hands.
- Sword and shield: the first valid slash contact seeds the effect. A charged bash can pulse from the base of the tower toward the selected lane. An empty bash deals no free damage and earns no charge. Respect existing arsenal unlock and grip rules.
- Do not ask players to swing harder or faster to earn more XP. Test equivalent comfortable input rates.

## Slime-only siege

Use the same art family in both seasons. Make each threat readable by shape and movement even without colour.

| Role | Visual and behaviour | Counterplay |
|---|---|---|
| Hopper | Round lime jelly, tiny hops, then a big headbutt | One clean shot. Align several for area damage. |
| Ram | Wide purple wedge, squashes flat before launching | Hit the glaring face during compression. |
| Flyer | Winged blue jelly inflates a bright snow bomb | Pop it or intercept its bomb. |
| Gift Hopper | Present wobbling over two peeking eyes | Shoot underneath or knock off the box to stun it. |
| Jelly Stack | Wounded Hoppers squash together. Several blinking faces remain visible. | Blast the group during the wobble or interrupt the heavy attack after merging. |
| Slime King | Crowned giant puffs up for a belly flop every fifth wave | Hit the glowing crown to cancel its slam. Only clearing the wave grants a Bloom. |

RangeSlime construction is a reference only. The field strips EnemyHitDamage and PlayMakerFSM but still runs per-target Update and may use several renderers. Start with a baked opaque Hopper body, face atlas, shared materials and per-instance squash, tint and phase. Batch by mesh. Avoid transparent layers, individual lights and per-kill physics. Reuse existing wing and present shapes for specials. Match hit spheres to the moving body. Compare both render paths at equal visible counts on device, including overdraw, draw calls and CPU time during a mass pop. No assumption of savings until measured.

## A crowd the player can actually hit

The earlier 8/12 full-enemy budgets are too small for the intended visual payoff. Keep them as initial ceilings on complex attackers, never a promise of device performance. Represent the ordinary crowd as cheap attackable units rather than full Adventure enemies. No decorative monsters that shots pass through.

| Prototype load | Quest | PC VR |
|---|---:|---:|
| First test of visible, damageable enemies including specials | 24 | 40 |
| Stress test after profiling | 48 | 80 |
| Simultaneous melee attackers per standing support | 2 | 2 |
| Simultaneous heavy attack tells | 2 | 2 |

1. Use one tower crowd controller with pooled compact data for ID, type, lane, offset, progress, remaining HP, status expiry, attack time and reward weight. Six baked snow-dune approaches paired around three radial supports with a few lateral offsets. Evaluate movement at 15–20 Hz, interpolate visuals at render rate. No individual Update, PlayMaker, NavMeshAgent, dynamic Rigidbody or Animator per ordinary slime. Use shared low-poly meshes and materials with instancing where supported, palette tints and simple squash and hop animation. Keep shadows conservative. Reuse existing models or bake simplified poses from our meshes.
2. Reserve real attack sockets for the front. Followers bounce, spread and queue behind them. Avoid a solid wall of overlapping bodies. Never deal melee damage from the rear. Use stronger hit reactions close to the player. On collapse use ground approach slots relative to the Knight with a clear landing zone and readable tell, retaining every ID, wound and status.
3. Gate 1 already has lightweight field targets in RangeSlime.cs and thrown visual hammers in RangeHammers.cs. Adapt the hit logic with swept segment versus sphere tests and lane bins for area queries. Keep arrows, throws, slash arcs and bashes authoritative. Account for a fast projectile crossing several simulation ticks. Process each contacted ID once. Aggregate status ticks, use a compact nearest-neighbour query, no allocations per attack.
4. Use one slime controller for all types. Cap admissions before merging. With a full field and queued enemies, combine 4-6 nearby ordinary Hoppers in the same rear lane into a Jelly Stack. Keep every remaining HP point and reward identity. Exclude special variants and front attackers. Do not touch campaign merge rules.
5. Resolve active burns before committing a merge. Transfer only the remaining owed burn amounts with original end times and no extra spread. Preserve the controlling slow or freeze for its remaining duration. Never recalculate a percentage burn against the whole merged HP bar. Reserve participants once. Cancel when invalid. Keep reservations inside the cap. One merged kill pays each surviving constituent once. No XP at merge time.
6. Use a bounded shared VFX pool. Batch lightning segments, use one low ground ring per area, tint or briefly freeze enemy poses instead of spawning particle systems per victim. Secondary effects stop after one generation. If the pool fills, drop the least noticeable visual first. Never drop damage, collision, telegraphs or XP. On slower devices reduce visual cost and redraw distance before changing scored enemy opportunities. Compare spawn queues and score fairness across builds. Keep the same gameplay seed and scoring where possible.

### Trial roster and XP audit

| Wave | Budget | XP on full clear | Cumulative |
|---|---|---:|---:|
| 1 | 8 Hoppers | 8 | 8 |
| 2 | 12 Hoppers, 2 Rams | 18 | 26 |
| 3 | 14 Hoppers, 4 Flyers | 18 | 44 |
| 4 | 20 Hoppers, 2 Rams | 26 | 70 |
| 5 | 15 Hoppers, 1 Slime King | 23 | 93 |

Admit in pulses. Keep at least two groups visibly approaching within the same warned sector during later waves. Follow the turn warnings in the tower brief. Treat these as spawned totals rather than simultaneous caps. After wave 5 grow enemy count and lane variety first. Keep ordinary slimes fragile enough for the first evolved strike to clear a dense group. Keep heavy targets scarce. Use Rams and a few strong threats instead of giving every small enemy a huge health bar. Rebalance original tower DPS by measuring occupied attack sockets and support survival. Do not scale damage linearly with visible numbers.

## First build and tests

- Prototype the bow, Fire, Blast and Dragon's Breath with a single test lane. Offer only real working choices. Provide deterministic Editor commands to set ranks, grant a Bloom, stress a lane and simulate collapse. Keep these out of scored runs.
- Compare Fire I, Fire V plus Blast III and the evolved version from the same camera with the same enemies. Check visual footprint, damage, distinct IDs hit and time to clear. Ensure the Ultimate is unmistakable without reading text.
- Verify both ingredient orders, 5+2 refusal, 5+3 acceptance, saved Bloom before recipe, two simultaneous eligible rewards, double tap, reroll, restart, cash-out and no reward duplication. Verify rank cost totals with ordinary kills and all-merged kills. A first Ultimate should be available by wave 5 on the focused route.
- Stress simultaneous explosions, merges and collapse. Record CPU, GPU, frame time spikes, GC, active renders, enemy count, damage and XP totals at both test loads. PC VR target 90 Hz. Measure the actual Quest target on device before raising budgets. Never call a bot run a headset result.
- After the first evolution feels good, add the other four pairings involving Lightning or Frost plus Winter Crown, then hammer and Arsenal support. Keep the original three Gate 1 activities unchanged.
