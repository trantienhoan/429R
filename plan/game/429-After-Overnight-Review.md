# 429 | After the overnight pass • 28 December 2026

> **Status, 28 December 2026:** built and tested in the Editor, headset test left. [Hard boxing](../../docs/429-hard-boxing-progress.md), [the new skull](../../Tools/Art/Spider_Skull/README.md), [everything else](../../docs/429-review-rest-progress.md). The seven other hide-and-seek rooms are built but switched off until the owner has played Midnight Reading.

Review and proposed experiments for Claude Code. Preserve the current playable baseline. No change to Snowball War or Midnight Reading tuning before the first headset session. See [overnight evidence](429-Overnight-2026-12-28-for-GPT.md) and [morning report](429-Morning-Report.md). The owner makes builds.

## First ten minutes in the headset

In Editor Play Mode, start a run and use Tools > 429 Game > Adventure > Hunt And War > Next (Play Mode). The selected encounter appears at the next matching room.

1. Living Room, Snowball War, Defence I. Ignore the sign. What do you instinctively do with the first book? Break cover. Does it feel obvious what to do after the last thrower goes down?
2. Bedroom, Midnight Reading. Try seated and standing. Can you spot him immediately? Does the second escape make you laugh or feel robbed? Confirm one final reward and transition.
3. Living Room bonus, Hard then Expert. Note active time, downs per round, fatigue and HP before the bout, at the bell and after collecting candy. Do not use Gate 2 for this comparison.
4. Snowball War on Defence III with cover destroyed. Check lateral tracking and whether incoming throws remain readable. Inspect the two hat skulls and the intact winter portrait along the way.

Keep one uninterrupted recording of the laughing face, dash to cover, second find and final pickup for the trailer. Turn off FPS and music. Keep effects on.

## Boxing experiments in isolation

Use the existing Living Room Terms switch and a disposable test slot. Leave Gate 2, Free Play, drawn opponents, player stats and the final boss alone. In PumpkinBoxer.LivingRoom.cs, CounterNow still sends Hard through the broad legacy rule. In SparringRound.cs the KO counter resets by round. Verify this boundary in the logs before tuning.

- Easy. Keep current timing for now. A 13-second bot result alone does not justify a longer workout for a beginner.
- Hard. Keep x1.15. Test double credit for wind-up, throw, a successful parry opening and only the first clean head hit in the first 0.20 seconds of recovery. Consume that recovery bonus once per opposing punch. Exclude taunt, passive openings, low guard and stepping alone. Preserve normal damage on every legitimate hit. Compare against the unchanged version.
- Expert. Keep x1.30 and the existing precision counter rule. Preserve the three-down single-round KO. First test a second route to a stoppage on five total knockdowns across the match. Show cumulative progress if retained. Prevent duplicate KO payout when both conditions fire. This targets the five full-distance bouts with five or six downs. It leaves the four skilled early wins intact. If quick wins still look accidental, inspect repeated contacts and counter timing before changing health.
- Run 20 paired seeds per setting at two simulated punch rates, plus real headset bouts. Report median, fastest and slowest quartiles, first-round KO share, full-distance share, counters, active seconds, candy and HP change. Keep the 55–75 s Expert goal as a guide. No forced minimum time.

## Rewards

The current 309 Expert candies versus 152 previously may feed later health inflation. First measure actual healing and net health after damage. Simulate an alternate payout in logs before enabling it. Keep the existing KO bonus and consolation logic. For the Living Room only, pay the first 120 earned hit candies fully, then one for each complete group of four more. Apply this to man.Candies after existing difficulty scaling, then add the KO bonus once. For 300 hit candies the result is 165 before the bonus. Preserve zero payout where bout overrides it. Verify the live tally, final board and actual fountain agree. Reject the change if ordinary Hard players lose too much or skilled early KOs pay worse than stalling. Keep player HP uncapped.

## Tree defence and layouts

Keep Defence I unchanged. Test preliminary damage bands of 20–35% on II and 30–45% on III for active, comparable play. One 46% result on III is insufficient to tune. Run at least five paired seeds per tier with the same seed-piece count and loadout. Record absolute damage, starting tree HP, first threat, player HP delta and successful defence. A perfect defence can take zero. Preserve bonuses from extra seed pieces.

Once Midnight Reading is approved, use [measured layouts](429-Room-Layouts-Measured.md) in this order. Book Lanes, Reading Nook and Twin Forts give three different rooms with strong cover at both measured heights. Then Moving Day, Pillow Fort, Dinner Party and Crooked Castle. Recheck Dinner Party at standing height and move the nearest Crooked Castle obstacle away from the spawn before enabling it. Test active room-scale offsets and both themes.

## Skull finish

The six groups have new geometry. The painted spider emblem is an independent texture task. Proposed art direction for review — a broad warm-bone dome with one chipped side, two oversized round sockets, a small clover-shaped nose cutout and three short square teeth. Keep the bottom wider than the teeth and the expression mischievous. Test at thumbnail size and 3 m against pumpkin and snowy bodies. Inspect the winter specimen card for the same mark. Preserve the existing enemy mounts and face animation. Leave the retired playground giant's brown fragments for a cleanup pass before reactivating it.
