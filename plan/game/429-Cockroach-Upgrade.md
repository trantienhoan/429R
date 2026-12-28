> Reference copy • [Open current project source](../../docs/429-Cockroach-Upgrade.md). If the files differ, use the current source.

# 429 | Adventure cockroach upgrade

Claude Code, implement and test this pass in the current Unity project. The later cockroach waves should remain threatening after players collect candy stats. Give ordinary roaches enough time to react, a short sideways escape and an occasional fake death that a player can spot and punish. Keep VR fights readable and short.

Read project instructions and inspect the working tree first. Preserve concurrent changes, especially in Adventure/RoomSets.cs. Work locally. Do not publish, modify player saves or change the active Adventure feature switches.

## 1. First-pass balance

Use the table as base values before the existing size roll. The original values were read from resolved Unity prefabs under Assets/Prefabs/Enemies/Enemies_Smarter. Verify them against the current checkout. Provide one editable Adventure tuning profile and independent switches for the stat changes, Panic Run and Play Dead. Turning all three off should reproduce the prior behavior.

| Eligible Adventure spawn | Current HP | Target HP inclusive | Speed before → after | New behavior |
| --- | ---: | ---: | ---: | --- |
| Cockroach_Small | 6–10 | 12–16 | 1.10 → 1.25 | Panic or Play Dead |
| Cockroach_Normal | 10–16 | 18–24 | 1.15 → 1.30 | Panic or Play Dead |
| Cockroach_Fat, directly spawned | 10–16 | 24–32 | 0.70 → 0.80 | Panic only |
| Cockroach_Fat, merged | Sum of available HP with existing merge multiplier | Preserve merge formula | 0.70 → 0.80 | Panic only |
| Cockroach_Giant in an Adventure secret room | 33 | 45–55 | 1.235 unchanged | Existing behavior |
| Cockroach_Boss | 252–282 | Unchanged | Unchanged | Existing behavior |
| Cockroach_Boss_PumpkinButt | 297–330 | Unchanged | Unchanged | Existing behavior |

- Keep spiders, bees and other bugs unchanged. No increase to wave counts, attack frequency, attack reach, damage, penetration, dodge, toughness, stun resistance or stun duration. Ordinary roaches already have 1.5× damage and 50% Toughness penetration. Preserve the one-second Small/Normal attack wind-up and 1.2-second Fat wind-up.
- Preserve existing candy, equipment and magic-power effects. No hidden scaling in response to player upgrades. Exclude Revenge Rush and Hard Shell from this pass. Keep XP, loot, kill counts, room bonuses, secret rewards and achievements unchanged.
- Intended feel at standard size: a 6-damage hit takes 2–3 hits to finish Small and 3–4 for Normal, assuming no other modifiers. Check actual live hit damage. Well-built Knights should still be able to kill weak roaches immediately.

## 2. Limit tuning to the right spawns

1. Trace the active PC path in Assets/Scripts/Adventure/AdventureFlow.cs and verify the actual GAMESTAGES FSM, enemy managers and prefab references. Expected ordinary wave owners are -EnemyManager 2 in the Living Room and -EnemyManager 3 in the Playroom. Confirm both seasonal skins resolve to the same gameplay actors. Trace Assets/PlayMaker Custom Actions/Enemies/EnemyWaveActions.cs, Enemies/EnemyWave.cs and Enemies/WaveRush.cs. Check whether the same waves also run in the legacy story path. Apply only to genuine main Adventure encounters.
2. Pass an explicit spawn role to the instance from the eligible spawner before SpiderBrain initializes its stats. Prefer a small component or typed configuration on the spawned object and serialized prefab identity over clone-name checks. Verify timing in Unity. AddEnemyToWave may be called after initialization. If so, hook the actual creation path. Do not wait for a hit to change maximum HP. Avoid global prefab buffs and per-frame scene searches.
3. Exclude practice, Free Play, Gate challenges, Dreamland, bonus rounds, cooking defense, picture puzzles, playground rounds, minions summoned by bosses, generic random bugs and scripted encounter props. A shared brain, room name or active Adventure toggle alone does not establish eligibility. Confirm excluded modes preserve their current numbers even when using the same prefab.
4. Assets/Scripts/Rooms/SecretRoom.cs can instantiate the living-room Cockroach_Giant through a field named giantSpider. Identify this precise prefab and source. Its brain is boss-size. Give only that spawn the Giant HP override. Keep the separate living.giant room variant in RoomSets.OnStarted unchanged. It calls MakeGiant on a boss with an existing 1.8× health multiplier. Never stack the secret-room profile with that multiplier.
5. In Enemies/BugMerge.MakeFat, carry the Adventure role forward only for a valid eligible roach merge. Preserve MadeByMerge(startHealth, sizeAt), member rewards, original wave membership and kill bookkeeping. Never add the new 24–32 HP on top or reroll merged health. Avoid repeatedly triggering low-health tricks via merge or rebirth. Keep rare/chaos transformations and scripted escapes on their existing paths in this first pass.

## 3. Integrate with SpiderBrain

Use the existing partial class structure in Assets/Scripts/Enemies/SpiderBrain.cs and SpiderBrain.Rare.cs. Keep the roach-specific decisions in a focused partial file where helpful. Avoid changing shared SizeSettings objects at runtime.

- Resolve the base HP range once after choosing the kind and before setting health.Value, startHealth and firing Started. Use the existing inclusive integer roll and existing size scaling exactly once. The source prefab has a 0.75–1.33 size range, so final HP may fall outside the base table. Preserve the explicit startWithHealth override. Keep speed changes in the existing Pace calculation before sizeRollPace and existing status modifiers. Avoid stacking on enable, reuse, scene change or restarts.
- The existing LowEnoughToFlee, FleeOnce, StartFlee and DoFlee already react to low health. Reuse the once-per-life flag and valid post-hit recovery path. Respect existing hide, flee, knockback and scripted overrides. Leave unrelated retreat triggers alone. Do not queue a second escape after the new one.
- Only eligible, grounded, living roaches with positive HP at or below 30% of their own starting HP may attempt one trick. Lethal hits resolve normally. Never intercept death, restore HP, clamp a killing hit, cancel a stun or add an invulnerable phase. Exclude merging, hiding, clinging, airborne, swallowing, flung, frozen, boss, rare and forced-cleanup states. Defer until normal recovery if safe. Check current eligibility again before acting.
- The following behavior timings are initial tuning suggestions. Keep them adjustable. On the first valid trigger, give an eligible Small or Normal a 20% Play Dead chance. Otherwise use Panic Run. Fat always attempts Panic Run. Use at most one trick per life. Limit Play Dead to one active roach per encounter. If unavailable, use Panic Run. Do not reserve an attack turn while retreating or on the floor.

## 4. Panic Run

1. Telegraph with a brief body twitch. Use the existing movement animation and sounds. No camera motion, forced player rotation or new audio dependency.
2. Escape sideways about 1.2–1.8 m over roughly 0.6–0.9 seconds, using normal navigation and a short sprint capped near 1.2× current run speed. Favor a visible lateral arc relative to the tracked player. Use the existing player-floor targeting helper and avoid going behind the player or through their feet.
3. Test both sides for a reachable point on the same NavMesh floor. Reject wall crossings, drops, blocked routes, other occupied escape spots and points outside the encounter. Use a small bounded number of samples. If neither direction works, resume normal chase. Stop on arrival or timeout. Never teleport or path into an adjacent room.
4. Keep damage, freeze, stun and knockback working. On return, reacquire the current player position and respect normal attack scheduling and the full warning animation. No instant bite at the end of the sprint.

## 5. Play Dead

1. Use a reversible animation on the visual child only. Tip the roach onto its back in about 0.2 seconds, wiggle the legs for about 1.2 seconds, then roll upright in about 0.3 seconds. A small antenna twitch or visible leg motion should give the trick away. Reuse the current rig and theme attachments. Do not rotate the navigation root or detach the hit target.
2. Keep the actor alive, targetable, damageable and counted in EnemyWave.Alive. Stop pathing and attacking. Release any attack reservation. No death event, loot, EXP, score, death sound, replacement spawn, achievement, kill credit or early room completion. Do not call the real death FSM for the gag.
3. A real hit interrupts it. Lethal damage runs the original death path exactly once. Nonlethal damage follows the normal hit reaction without a second trick. Freeze or stun must never be shortened. If this is the last active opponent, shorten the idle portion to about 0.5 seconds to keep the room moving.
4. Restore the visual pose, animation, movement and encounter reservation on every exit including disable, pooling, merge, interrupted hit, scene cleanup, player death and despawn. Use gameplay time so pausing freezes the gag. Clear or release any encounter-wide token even when the owner is destroyed. Avoid per-frame allocations.

## 6. Verification and tuning

- Compile runtime and Editor assemblies. Verify the setup and theme tools do not erase or duplicate these changes. Report the active flow and actual prefab sources. If a Fat or Giant path never occurs, report it rather than adding enemies.
- Force minimum and maximum rolls at size 1 and verify each table row. Then check small and large size rolls, a damaged merge, a standard boss, a Pumpkin Butt boss, a secret Giant and living.giant. Compare with all switches off. Validate ordinary spider and minigame controls.
- Force 0% and 100% Play Dead in development tests. Check one-shot kills, 31% versus 30% HP, multiple simultaneous low-health enemies, a corner, a blocked NavMesh, a moving headset, a final enemy, frozen and stunned bugs, pause, save/reload and mid-gag cleanup. Verify one kill, one payout and no stalled wave. Test both Halloween and Christmas models.
- Compare at least ten identical-seed Living Room and Playroom waves before and after, using a fresh Knight, a moderate candy build and a strong build. Include fists, flying jabs, thrown books, hammer, Chain Zap and Deep Freeze. Record hits per kill, first attack opportunities, damage taken, room clear time, bonus eligibility, player swing count and frame time. Keep player upgrades meaningful.
- If average late-room time grows more than about 20% or bonus windows become hard to earn, test Small 10–14 and Normal 16–20 before changing any player stats, timers or spawn rates. If side movement is tiring, reduce distance or frequency first. Keep boss health and attack warnings intact. Record the final values and reasoning.
- Deliver changed files, tuning location, before/after results and brief clips or captures of each behavior. Document the rollback switches. Clearly distinguish automated checks, Editor play, PC build and headset testing. Flag anything untested.
