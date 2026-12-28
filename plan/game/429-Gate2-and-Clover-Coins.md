> Reference copy • [Open current project source](../../docs/429-Gate2-and-Clover-Coins.md). If the files differ, use the current source.

# 429 | Boxing Arena, Fight Club and Clover Coins

Claude Code handoff · 24 December 2026 · Implement Gates 1 and 2. Gate 3 is a design review only.

Read CLAUDE.md, docs/429-Story.md, docs/429-Gate1-Winter-Range.md, docs/429-gate1-range-progress.md and docs/429-UI-Slots-Boxing.md. Reconcile the working diff before editing. Gate 1 work is underway. This supersedes its score-only reward proposal for the two new range games. Preserve its existing work, save data and independent Back Road entrance. Verify actual installed ranges and activity IDs before wiring payouts. Retire all legacy challenges per the 25 December master plan.

## 1. The player's experience

Gate 1 offers Archery and Infinity Hammer. Gate 2 offers **Boxing Arena** and **Fight Club**. Both gates use Clover Coins, permanent per save slot, for future Knight armor, skins and powers. Losing an Adventure run never removes them. Preserve Candy Wraps, seed inventory, revival coins and existing armor ownership separately. Never award or spend seeds, Wraps or campaign EXP in these four new activities. Gate entry still uses the existing unlock. No post-fight tree, planting, bridge detour or Adventure death. Keep voluntary pause and exit.

At the ring, show two large cards and Back. Show the goal, duration or roster and coin range before selection. Difficulty comes after selection. Put the existing custom face selector beside the gloves as a small optional action, returning to the chosen mode and difficulty. Do not turn it into a third activity. After a round offer Rematch, Change Mode and Home. Use the latest Knight UI and both seasonal skins. Refresh the tree plaque, Fairy board, lobby shelf, replay pan, tips, last game and results from the same visible list. Filter stale saved selections. Hide old cards without deleting assets, records or setup data.

## 2. Economy v1

All numbers below are playtest targets. Aim for roughly **5 coins per active minute** on a typical successful attempt. Strong performance can reach 6. Count normal in-round recovery and fighter transitions in timing. Exclude menus, loading, tracking interruptions and pauses. Never pay directly for time spent, raw swings or scenery destroyed.

| Mode | Valid finish | Repeat award | Expected pace |
|---|---|---|---|
| Archery | Complete 60 s and earn a medal | Bronze 4, Silver 5, Gold 6 | 4–6/min |
| Infinity Hammer | Same, independent medals | Bronze 4, Silver 5, Gold 6 | 4–6/min |
| Boxing Arena | Beat all five fighters and the Champion | Easy 10, Hard 15, Expert 20 | 5/min if clears take 2, 3, 4 min |
| Fight Club | Finish 180 s and score at least one KO | 10 plus KO bonus below, max 18 | Around 5/min with five Easy KOs |

**Range medals.** Start Bronze at 3 distinct valid target scores, Silver at 7 and Gold at 11. A pop or giant interrupt counts. A bell or smash-through modifier adds score only. Count one event per valid target life or distinct giant attack window. One throw hitting two actual slimes may earn two. Ignore practice, props, repeated contacts, respawns without a new target life and hands-only hits. Provide at least 15 reachable opportunities per round, distributed throughout the minute. If the shared stage spawns fewer, tune the new range's supply or lower thresholds before shipping. Use separate medal thresholds for bow and hammer after testing. Keep raw score for records and aim for similar coin rates at matched skill.

**Fight Club.** Count every completed opponent collapse as one arcade KO. Bonus = min(8, floor(KOs × weight)), with Easy 1, Hard 1.5, Expert 2. Five Easy, four Hard and three Expert KOs pay 15, 16 and 16 respectively. Earn the base only on a valid full match with at least one KO. An active player reaching the bell without a KO gets a score and coaching, no coins. Revisit the entry requirement if beginners regularly miss it. Require real engagement in at least two of the three minutes, through landed strikes, blocks, parries or dodges of committed attacks. Never reward waiting out a single early KO. Show progress toward qualification on the score panel. Do not incentivize violent swings.

**First victory.** +3 once per mode per slot, four bonuses total, maximum 12. First clear requires a qualifying win. Difficulty, rematch, theme, face, personal record and content updates never reset it. No repeat record bonuses, daily obligations, loss penalties or spending cap. Practice before the opening bell, voluntary quit, invalid result, defeat, interrupted run and duplicate callbacks pay zero. A win settled before a later quit stays paid. Confirm escape from a live match with “Leave match? No coins this round.”

**Reality check.** Three Silver range rounds and a five-KO Easy Club match both pay 15. A 15-coin Hard Arena win in three minutes also pays 15. Old proposed 15 per Gold minute would pay 45 in the same time. At 5/min, sample prices of 30, 50, 150, 200 and 500 represent 6, 10, 30, 40 and 100 successful minutes, before losses or bonuses. Treat these as price research. No shop or paid content in this task. Keep eventual powers as choices with tradeoffs. Do not sell items the player already permanently owns.

**Calibration.** Log mode, tier, active seconds, wall-clock seconds, valid opportunities, hits, KOs, success and actual paid coins excluding first awards. Run at least 10 matched attempts per mode/tier, including beginners, seated players and both hands. Compare total coins / total minutes including failed attempts and rematch overhead as well as successful pace. If Hard or Expert is worse for capable players or one mode earns over 20% more at equal skill, adjust the payout table or thresholds first. For Arena start from round(5 × median clear minutes), then check losses and keep rewards increasing by difficulty. Do not stretch fights to justify a price. Report actual observations separately from simulations.

## 3. Persist coins without damaging saves

Paths below are relative to Assets/Scripts. FreePlay.cs snapshots the campaign and holds saves under Practice. A changed snapshot can block later saving. FreePlayBests.cs writes its own per-slot FreePlay.json. Do not put permanent money in a temporary round inventory, mutate the snapshot, disable Practice or bypass the campaign integrity comparison.

1. Implement one shared reward calculator and one profile/slot wallet service with a narrow API. Put tuning in one asset with independent mode switches. Prefer a versioned companion save in SaveManager.SaveFolder following project file conventions, isolated by profile and persistent slot identity. Check Save/SaveManager.cs for delete, recreation, Reset, save recovery, backup and cloud behavior. A fresh or old slot without data starts at zero. A recreated slot must not inherit a deleted slot's wallet. Do not erase valid coins on a checkpoint reload, death or ordinary new run. Include the companion in intentional permanent slot deletion and backups. If storage is corrupt, recover a valid backup or surface a recoverable error. Never silently overwrite with zero.
2. Bind slot identity and a unique attempt ID at match start. Accept only trusted finished results from the four eligible activities. Consume once at the authoritative finish, before teardown, with retries using the same ID. Store balance, first-win flags and settlement receipt atomically together. Serialize writes, use integers with overflow checks, reject invalid negative values, keep bounded receipts plus a durable per-slot sequence to reject old events. An older run cannot credit the newly selected slot. Prevent pending retries from recreating a deleted wallet.
3. Inspect Adventure/FreePlay.cs Results, Again, End and Leave. A player leaving an endless game can also reach Results. Results display and FreePlayBests.Note are never proof of a win. Do not grant on panel opening, medal animation, Home or pickup. Keep normal Practice restrictions on unrelated games. A failed save should display “Reward pending” and retry safely, never show a false paid total.
4. Show a chunky gold coin with an emerald four-leaf clover in inventory and on the results card. Separate from revive, seed and Wrap icons. Example for Hard Club with four KOs, first clear and 31 previously owned coins — “Match 10 · KOs 6 · First win 3” then “+19 Clover Coins · Balance 50”. Play a short pooled coin flourish only after confirmation, with existing assets. No physical coin pickup required. Explain future use without promising a release date. Keep purchase operations unavailable until the Armory exists.
5. Leave extension points for future Gate 3 and Adventure bonus wins. Do not start paying those in this pass or convert existing progress retroactively.

## 4. Boxing Arena

Reuse the ring and boxer from Gates/BoxingGate.cs and Bonus/PumpkinBoxer.cs. Extract reusable bout logic or build on Adventure/FreeGamesBoxing.cs.Club, which strips the campaign BoxingGate. Do not instantiate the full campaign controller and merely hide its seed board. Present five sequential challengers, one knockdown each, then a Champion with three knockdowns. Keep Easy, Hard and Expert. Use a match-local Knight health pool, no permanent HP loss, coin toss or campaign game over. Use existing boxer tuning and existing difficulty durability as baseline. Do not stack another global HP increase. Keep brief automatic transitions with no rest prompts.

| Fighter | Readable tell and defining behavior | Winning response |
|---|---|---|
| Clown | Sticks out tongue, drops gloves and laughs after a missed jab | Time a straight counter |
| Wall | Tucks chin behind both gloves and shuffles forward | Hit the body, then the head |
| Rabbit | Bounces twice, slips sideways and throws two jabs | Wait for his landing or low stamina |
| Brawler | Rolls one shoulder back before a wide heavy hook | Block or lean, punish the stumble |
| Trickster | Brief glove twitch, then a real shoulder windup | Wait for the second cue and parry |
| Champion | Crown and belt. First uses guard and jabs, then slips and counters, finally heavy combinations with longer recovery | Use lessons from the previous five |

Use existing facial states, springs, glove wear, stamina, openings, feints and aggression. Add a small style preset per fighter. Current difficulty determines pressure independently of personality. Reuse scarves, hats or glove colors, keep player drawings visible. Teach through motion. After three similar recent attacks, bias the next guard toward that area for one exchange, exposing the other. No reading future controller inputs or perfect counters. No behind-the-head attacks, forced turning, artificial camera movement or hits through recovery. Keep the champion's actual damage and knockback under review for VR.

## 5. Fight Club

Use a new stable Free Play ID. Reuse BoxingGame.Fight and Bonus/SparringRound.Bout with rounds = 1, seconds = 180 and koKnockdowns = 0. The old Quick Fight uses 28 s and ends on three downs. Verify the boxer itself also remains non-terminal. Track individual knockdowns via the existing down transition or DownsThisRound. Do not rely on KnockedOut, which represents early match termination. No changes to ordinary Sparring, its achievements or other games.

- One opponent for all three minutes. Keep face, style and difficulty on every rebuild. Show a large 3:00 clock and KO count where players can glance without turning. Start on the bell. Pause on menu or tracking loss. End exactly at 0:00. Count knockdowns accepted before expiry once, including when the rebuild outlasts the bell. Freeze score at expiry.
- After each down, stars and one playful rebuild of about two seconds within the match clock. Reset opponent daze and guard appropriately, no attacking during rebuild, cap repeated speed increases and preserve the same identity. Occasionally the head rolls into its own gloves and gets put back on. Use visual children and pooled effects. No debris near the headset.
- Minute one shows the fighter's signature. Minute two adds a counter. Final minute mixes patterns with readable openings, without raising health mid-match. Clean enemy hits affect defense stats, never end the bout or harm the save. Easy remains playable at a comfortable pace.
- Save best KO count separately by difficulty and fighter style. Show fastest KO, clean hits and blocks only when measurable. Define accuracy only if there is a reliable count of attempted punches. Rematch should retain settings.

## 6. Compatibility and acceptance

Keep new sessions separate from old GateEnd, GateExit, SeedsIntoSoil, seed drops, campaign candies and game-over logic. Preserve historic records and unlocks. Audit GATE_BOXING, GATE_CAULDRON, ALL_GATES, GATES_WON, SLIMES_HARD and KNOCKOUT. The current gate win detection can depend on BoxingGate.Running. Remove legacy challenge access and extras. Never accidentally grant campaign achievements for practice. Report any unreachable unlock before release. Keep existing paid gate unlocks.

Test cold load, two profiles, same slot number, slot switch, death, reset, slot deletion/recreation, old saves, write failure and retry, a duplicate finish, simultaneous final contacts, replay, abort, quit at results and reload after a win. Check exact wallet deltas, no lost balance and identical campaign snapshots. Test 0/1/3/10+ KOs and the final bell. Check no premature KO cap, no HP leaks and no overlapping opponents. Check all four modes from both entry points, medals, stale last-game IDs, seated reach, left/right lead and both themes. Report frame time, untested cases and rollback switches. Do not overwrite the existing PC build.

## 7. Gate 3 preview — design only

Current Adventure Settings offers Run and Snooker as the challenge, Bowling as the extra, plus Ball Valley, Peaceful Snooker, Bowling and Back Road as Free Play. See BallValley/BallValleyGate.cs, Adventure/FreeGamesGates.cs, Bowling/BowlingStage.cs and Runner/RunnerPacing.cs. The Ball_Valley prefab sets 300 seconds, six-second credit, a triple-weight final ball and 150 black-ball health. Check runtime overrides. The card advertises about four minutes and omits the boss. The Back Road already has a separate south entrance, with new pacing on and 250 safe metres.

Recommendation for the next discussion — make Gate 3 a cue-and-bowling playground with **Ball Valley** and **Snow Bowling** as its two cards. Keep the endless runner free at the rooftop from the beginning. Keep navigation to it via a sign. Retire the old challenge route.

- Ball Valley starts with a calm six-ball rack, a cue and a visible target cave. Give players the choice to keep playing quietly or try the existing shrinking 15-ball challenge with the black boss ball. Show progress to the boss before starting. Give recently touched balls a clover trail while the player's credit lasts. Highlight which cave swallowed each scoring ball. Preserve bank shots and chain credit. Avoid arbitrary failures in casual play.
- Snow Bowling keeps three rounds. Start with one lane. Use optional trick shots, breakable safe scenery beyond the pins and a celebratory last pin. Show one clear score per round. Allow a same-lane rematch. Keep physical throwing comfortable.
- For a later reward pass, pay completed racks or sets, never idle time, endless re-racks or every metre. Measure actual times first. Target the same five coins per successful active minute. Keep gates 1 and 2 deployable without any Gate 3 changes.
