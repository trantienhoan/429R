> Reference copy • [Open current project source](../../docs/429-special-stages-progress.md). If the files differ, use the current source.

# 429 special stages: progress

Plan: `docs/429-Special-Stages.md`. Built 2026-12-22 on the K: PC, project on Christmas. P0, P1 and P2 are built and
Editor-tested by a bot in hidden Unity runs on a throwaway save. **Nothing here has been in the headset.** P3 (the Arcade)
stays a future plan: nothing of it is built. Bot results say what the code does, not how hard it is for a person.

## Where to go on

1. Headset, one stage at a time: compare **All Off (Original Rules)** with **Recommended** (table below, "Headset").
2. Then decide each experiment (all off now): Short bowling, Reduced / No help, gold finale, coal without the candy loss,
   half-way restart, runner pick-ups, sparring consolation.
3. P3 only after that: practice works in the Editor only and uses Editor asset loading; a player build needs a runtime version.

## Play it

- **Settings:** Tools > 429 Game > Bonus > Stage Trials > Open Settings (`Assets/Resources/Special Stage Trials.asset`): every new
  rule and number, stage by stage, with a tooltip. The stages' own prefabs were not changed.
- **Presets** (same menu): All Off (Original Rules) = the stages as before = **the rollback**; Recommended (now); Everything On.
- **Practice:** Tools > 429 Game > Bonus > Practice > Use The Practice Save, press Play, start a run, stand on the start rooftop, then
  pick a stage (also Again and Leave). A stage's own pick (EASY / NORMAL / HARD) works as in the game. Results:
  `Stage Log.txt` in the game's data folder (AppData/LocalLow/MeLikePie/Four Twenty Knight - 429). Never on a real save slot.
- Real routes work as before; they use the same settings.

## Checklist

Built = in the code; Bot = run in hidden Unity; Headset = still to do for every line.

| Item | State |
|---|---|
| 0 Routes, eligibility, timers, stats | Read from the scene and prefabs (below) |
| 0 Baseline per stage | Bot, "plan off" lines in the test log. Development log: Editor and development builds |
| 1 Tower: soft spot 2x, 3x for 0.7 s after a landing | Built, on. Bot: -41% strokes, -27% time (the plan asked 25-40% fewer) |
| 2 Slimes: open mouth 1.0 / 0.7 s, an arrow stops the shot, +2 s calm | Built, on. Bot: every arrow counted; idle about as before |
| 3 Bowling: 45 / 55 / 60 s, fewer racks; reduced / no help | Built, OFF. Bot: every round can be won. **Lane bug fixed (always on)** |
| 4 Sparring: parry cue, slow first jab, glove touch, head set straight | Built, on. Consolation 5: built, OFF |
| 5 Whack: pairs, coal rim, post light | Built, on. Gold finale, coal without candy loss: built, OFF |
| 6 Bridge: why you were caught, tracking guard, STOP!, show-off slime | Built, on. Half-way restart: built, OFF. **Free win fixed (always on)** |
| 7 Runner: scenery by distance, stumble gag | Built, on. Magnet and shield (own best list): built, OFF |
| P2 Practice for all seven | Built, Editor only. Bot: ten rounds clean |
| "Later polish" lines, P3 | Not built, on purpose |

## What it was like before (read from the live scene and prefabs)

- GAMESTAGES: after rooms 1-3 `Watch Bonus Round` waits, the Green Path, then `Bonus Round BR / LR / PR` plays Totem Tower / Sparring /
  Whack (BR and PR set a checkpoint). Earned only when the Yellow Seed is taken with 0 enemies alive; card "BONUS ROUND!" kept.
- Gates: the pot (gate 1) makes Shooting Slimes, the Boxing Gate (2) the Snowman Bridge, Ball Valley (3) the bowling bonus. The runner is
  the start rooftop's south arm. Old Paint Bees and old Daruma routes: not touched, not brought back.
- Level-0 stats (Special Stage Stats): the three house rounds, slimes and bridge; not bowling, not the runner. They go back when the stage
  ends, is destroyed or the player dies.
- Numbers: Tower 20 s + 6 s a floor, 6 floors, 510 hp, 6 candies a floor + 15. Slimes 90 s, giants at 30 and 60 s, seeds 1 / 2 each. Bowling
  3 x 120 s, 3 / 2 / 1 racks a lane, 1 piece a win x lanes. Sparring 3 x 28 s, K.O. at 3 knockdowns, +5. Whack 60 s, 13 holes, gold 4%,
  coal 10% = -3. Bridge 60 s, look 1.5-3 s, grace 0.35 s, 3 pieces. Runner 1.2 to 2.2 m/s + 0.1 a candy (max 2), score = metres + 5 a candy.

## Bugs found and fixed on the way

1. **Bowling:** new racks came to a random lane, also to a done one: with few lanes left a round could not be won in time.
2. **Bridge:** caught on the start platform = a win with 3 seed pieces: the stretched arm counted as his body (`DarumaStage.HostBody`).
3. Practice only: the back road opened again by itself after a run; the giant's rumble kept playing.

## Files

- New: `Assets/Scripts/Bonus/Trials/` (Stage Trials, Stage Log, Tower Weak Spot, Spit Tell, Trial Card, Tracking Watch, Practice, Stage
  Practice, two menus), `Scripts/Runner/RunnerExtras.cs`, `Resources/Special Stage Trials.asset`, `M_Textures/Special_Stages`,
  `Materials/Special_Stages`, `Data/Effects/Back Road Scenery.asset` (Set Up Assets bakes it again).
- Changed: BonusRound, GiantSlime, LightArrow, ShootingSlimesStage, BallValleyGate, BowlingStage, BowlingRollAssist, PumpkinBoxer,
  SparringRound, WhackRound / Head / Hammer, DarumaStage, DarumaRacers, SnowmanArms, SnowArmChain, BackRoadRunner, RunnerRoad, RunnerScores,
  EnemyHitDamage, Fist. One-line practice guards: PlayerInventory, PlayerLevel, Achievements, BonusScores, WhackScores, Unlocks,
  PlayerBoosts, ShowOnce, SeedsIntoSoil, WristInventoryUI, LevelUpMenu, Shop, SaveManager.
- No scene, no FSM and no stage prefab changed. Set Up Whack-a-Pumpkin was not run.

## Headset (all open)

| Stage | Look at | Knobs in the settings |
|---|---|---|
| Tower | Do you find the spot, seated too? Do you save effort? Weapon in the hand | Times, Height, Aimed Within |
| Slimes | Is the open mouth clear without sound? Can you hit it in 1.0 / 0.7 s? | Tell Seconds, Mouth Radius |
| Bowling | Original against Short; help Current / Reduced / None: which feels like your own throw? | Times, Short Racks, Help |
| Sparring | Do you see when he is open? Is the offered glove easy to touch, seated too? | Slow Times, Glove Touch Seconds |
| Whack | Is coal clear in a dark hole? Do pairs happen by themselves? (rare for the bot) | Pair Seconds, Rim Colour |
| Bridge | Do you agree with each catch? Real shaking hands, recentre, controller asleep | Tracking Rest, Tracking Jump |
| Runner | Comfort at the scenery changes, the shadow gag, pick-up icons | Scenery Metres, Stumble Every |

All: both eyes, left and right hand, frame time on Quest (NOT measured; Editor numbers only), sound levels. Halloween was only faked for
the tower and runner: play once with the theme really switched.

## Test log
- Tower, Editor bot, same punches (152 strokes, 33.2 s with the plan off): aimed at the soft spot 89 strokes, 24.1 s (-41% strokes), 82 of 89 on the spot.
- Slimes, Editor bot, 90 s, EASY: plan off 10 shots / 34 health lost; with the mouth telling and nobody shooting 9 shots / 31 lost; an arrow into every open mouth 9 of 9 stopped, 0 lost. HARD: two mouths open at once, half shot at: 7 of 7 arrows stopped theirs, the other giant's 9 shots came; pausing froze the shot; none after the win.
- Bowling, Editor bot. Lane bug (EASY, one lane): with a strike 5 s after every rack rounds 1 and 2 were still lost at 120 s (7 racks came in 299 s); after the fix all 3 rounds won in 38 / 39 / 38 s. Same play NORMAL 39 / 41 / 40 s, HARD 48 / 44 / 41 s, so the plan's 45 s round 1 can't be won on HARD with the old number of racks: the Short preset asks 0.67 of them.
- Bowling help, real rolls 3 degrees off (spread), one ball a fresh rack: with the help every ball reaches the head pin within 1 cm, 10 strikes of 24; with none 0 of 11. Half the homing was the same as all of it, so Reduced is now "straightened at the let-go only".
- Sparring, Editor bot, EASY: plan off, bell after 2.7 s, first attack two punches, wind-up 1.10 s; plan on, a glove touch rang the bell in 1.6 s, first attack one jab, wind-up 1.91 s. Open after a parry (guarding only) 0.98 s with, 0.95 s without: the same opening. Guarding only, 3 rounds: 0 candies, with the consolation preset 5.
- Whack, Editor bot (two hands, 0.33 s to react, 0.5 s a swing): plan off 148 whacked / 151 candies / 66.8 s; recommended 160 / 175 / 68.5 s (time heads differ by luck, no pairs came by chance); everything on 157 / 187 / 60.7 s, the gold finale gave 20 candies on 20 heads. A bot that waits for two heads made 1 pair and 4 doubles inside a gold frenzy (those don't count): pairs are rare unless looked for.
- Bridge, Editor bot. FOUND AND FIXED: caught while still on the start platform, the snowman's stretched arm counted as his body, so the player had "touched" him and WON (3 pieces) about 1 s later. After the fix 4 catches there were 4 catches.
- Bridge, plan on: still = not caught; a hand jumping 0.5 m in one frame and back (tracking) = not caught (plan off: caught); hand / head / feet moved = caught with that reason and picture; past the middle with the half-way preset back at 50% (off: at the start); one slime showed off in 10 s; won at his body.
- Runner, Editor bot at 4.4 m/s. Plan off: 95 m, 2 bumps, caught, no save written. Plan on with pick-ups: a magnet for 6 s gave 15 candies (16 left the road, 15 counted: none twice); the shield took one barrel with no stumble, the next barrel stumbled; both gone once caught; the giant's stumble left the gap alone (31.7 m). About 4.4-4.6 ms a frame both ways (Editor). FOUND AND FIXED: a practice run ending on the road opened the back road again at once; it now waits until the player was back on the rooftop.
- Runner scenery, both themes (Halloween faked in the test: its word and the plain roadside): forest at 100 m, candy village 250, clouds 500, giant pumpkins 1,000, mixed 1,500. 4.1-4.3 ms a frame to 1,080 m, 6.7 ms at 1,600 m with bugs on the road (Editor). Look check: at Halloween the ground beside the road is almost black.
- Short bowling with 0.67 racks, a strike 5 s after each rack: EASY 26 / 20 / 37 s, NORMAL 27 / 20 / 39 s, HARD 37 / 23 / 41 s of 45 / 55 / 60 s: every round can be won.
- Sparring: the offered glove now hangs 1.1 m ahead and 0.64 m under the eyes; one move of the hand reached it, bell 1.6 s.
- Practice, ten times (all 7 stages, each entered, restarted, then left early or ended): every one came back with the campaign the same, 1 listener, 1 rig, 2 fists, the same rig parts on, the same hit listeners, no enemies. The save file only got a new time stamp. Leaving with a mallet in the hand: hand empty, mallet gone. Leaving while paused: waits for Resume, then out. Scene reloaded in the middle: practice off, save the same. A real save slot: refused. FOUND AND FIXED: the runner's rumble kept playing after a practice run.
- Whole game after all of this, play-through bot, 2026-12-22 17:16 (`Exports/Tests/PlayThroughBot_2026-12-22_1716.md`): played to the end and back to the start rooftop. 33.2 min (earlier full runs: 33.7 to 39.3), 72 stage changes, 7 rooms, 2326 punches, 10 shortcuts, 9 teleports. Bonus rounds: bedroom 23.8 s, living room 97.7 s. The bot never dodges, so its 90 "downs" say nothing about difficulty.
- The three gates, play-through bot, 2026-12-22 19:43 (`Exports/Tests/PlayThroughBot_2026-12-22_1943.md`): all three reached the rooftop, 19.6 min. Gate 1 6.8 min (3 shortcuts: the right recipe put in), gate 2 3.6 min, gate 3 8.9 min (22 shortcuts: balls pocketed by the test button). At gate 2 the bot boxes 65 s by itself, then knocks the men down with their test button every 4 s (new, in `PlayThroughBot`): it proves the way through, not the fight.
- The main game once more with the Face Workshop in, 2026-12-22 20:30: to the ending, 32.8 min.
- Steam: with Steam open these runs unlock real achievements on the account signed in (ten on 2026-12-22). Close Steam before a bot run.
