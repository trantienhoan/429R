# Gate bonus stages (2026-12-10, K: PC side session)

The user's ask: each gate ends in a special stage that gives **extra pieces of the Seed**, so the Tree defence on the
rooftop gets easier or harder by the player's own choice. All paths still lead to the Tree and the Final Boss Fight.

User answers on the way: gate 1 mini bosses keep their pieces; the Fairy Ring last stand is removed; a slime slam
hurts (a death is a normal death); gates 2 + 3: a win gives pieces, a loss gives +0.

Pictures: `gate_bonus_sheet_2026-12-10.png` (12 shots) and `gate_bonus_pics/`. All test pictures (32) are on the K: PC
in `K:/WORK_2026/08_04/_claude/gates_bonus_2026-12-10/shots/`.

Status: **built and Editor-tested** (Play on `_claude_test`, deleted afterwards; 0 game errors). **NOT in the
headset. Nothing committed. 2 Game Scene not changed, GAMESTAGES not changed** (all hooks are in prefabs + C#).

---

## Gate 1: Shooting Slimes (replaces Paint Bees + the Fairy Ring last stand)

1. Cook the 3 dishes, beat the mini bosses (their seed pieces stay). The cauldron breaks (Cauldron Defence Win).
2. 1.9 s later a big green smoke; 1.3 s after that, a fade, and the player is moved to the stage, far off at (0, 0, 400):
   a snow disc 20 m wide, its own sky, fog 18-60 m, a flat light (0.5, 0.52, 0.62).
3. Two Magic Bows float in front: **left = EASY, right = HARD**. Taking one starts the count, then GO.
4. The round is **90 s**. One big slime drops from 30 m up (1.4 s fall). At **30 s** a 2nd drops, at **60 s** a 3rd
   (split puff + sound).
5. Each big slime runs round you (7-11 m away) and spits a flying slime every 3.2-4.6 s (at most 3 out each). A flying
   slime flies round you for 2.5-4.5 s (3-5.5 m out, 1.4-3.2 m up), then slams into your face. A slam hurts; dying is
   a normal death.
6. **HARD = 2x the flying slimes.**
7. Survive the 90 s: pieces fly out of each big slime into you. **EASY 1 each = 3, HARD 2 each = 6.** Then back to the
   yard where the pot was, then the gate exit to the rooftop as before.

Measured (Editor, the test player standing still):
| | slams to the face | health | pieces | seal on the rooftop |
|---|---|---|---|---|
| EASY | 10 | 120 -> 93 | 3 | **8** |
| HARD | 16 | 120 -> 61 | 6 | **11** |

**Note on the count:** the seal counts 5 before the bonus. That is the 4 gear seeds + The Seed, the same count as
before this change. So EASY shows 8 and HARD shows 11, not the 4 and 7 from the user's message (1 + 3, 1 + 6). The
tree has 69 health per piece (4 = 276, 5 = 345, 6 = 414, 9 = 621).

Menus: Tools > 429 Game > Gates > **Set Up Shooting Slimes**, and **Shooting Slimes Off**, which puts the Fairy Ring
last stand back. The stage prefab is `Assets/Prefabs/Bonus/Shooting_Slimes.prefab`. Its numbers are on Shooting Slimes
Stage: Round Seconds 90, More Giants At 30/60, Easy Pieces 1, Hard Pieces 2, Hard Times 2, Spit Every 3.2-4.6,
Most Out Each 3. A re-run of the menu fills only empty links, so numbers changed by hand stay.

## Gate 2: Snowman Bridge (the Daruma bridge, after the Boxing Gate)

1. Boxing Gate as before: the 5 men + the Super Man, then the pick's pieces (4 / 6 / 9) fly in.
2. Then a fade, and the player is on the **Snowman Bridge**, far off at (0, 0, 400). It is a copy of Special Stage 3;
   the old Special Stage 3 is not changed.
   - The host is a snowman built from the snowman boss's own parts, with a Santa hat, a scarf and lights (no vines).
   - It has a flat light (0.5, 0.52, 0.62), because the snowman was nearly black at night without one.
3. **60 s.** Walk while he sings; freeze when he turns and looks.
4. **Caught = rocket punch:** his right fist flies off at you with a flame trail, smoke, a flash and a blast. It
   pushes you off the 1.4 m bridge, which is a normal fall (55 hp in the test). Then you are back at the start.
   - Caught on the start platform (it has low walls), there is no push-off and the catch ends after about 3 s.
     Before this fix the stage stayed "caught" until the time ran out. The old Special Stage 3 has the same trap and
     is not changed.
5. **Touch the snowman in time:** first the old candy prize (42 candies, 15 s to grab), then **+3 pieces** fly out of
   him. Then you go back to the boxing ring and out through the gate exit. **Time out = +0**, and you go back the same
   way.

Measured:
- In a full gate 2 run: caught -> 1 rocket punch -> fell 2 s later (hp 305 -> 250) -> touched the snowman -> won, +3.
- At the gate exit: gate pieces 4 + bonus 3.
- The run stopped at Whack 6, so the seal itself was not reached. It uses the same code as gate 1, which showed
  11 = 5 + 6, so here it should show 4 + 3 = 7.

Menus:
- Tools > 429 Game > Gates > **Set Up Snowman Bridge**
- **Remake Snowman Host** builds the snowman again.
- **Snowman Bridge Off** empties the gate's link, so the gate ends as before.

Prefabs: `Assets/Prefabs/Bonus/Snowman_Bridge.prefab` and `Snowman_Rocket_Fist.prefab`.

## Gate 3: Bowling after the black ball

1. Ball Valley as before, up to the black ball going into a hole. Then the song fades, 2.5 s, a fade, and the player
   is in the **Bowling Arena**, far off at (0, 0, 400). The valley's clock is stopped meanwhile.
2. **3 rounds, 120 s each. +1 piece for each round won** (a round counts as won if it ends before its time runs out).
   The arena's own title card, start chest, round chests and gear seeds are off here, because the valley's ending
   gives those.
3. After round 3 a board says "BOWLING n/3, +n pieces of the Seed" and the pieces fly in. Then you go back to the spot
   in the valley you left, and the valley's ending (seed chest) follows as before.

Measured:
- 2 rounds won, round 3 lost on time = **+2 pieces**.
- Back at (-5.5, 1.4, 0.2) in the valley, with its fog 18-60 back.
- Then The Seed, the rooftop and Whack 6.

Menus: Tools > 429 Game > Gates > **Set Up Gate 3 Bowling**, and **Gate 3 Bowling Off** (the gate ends as before).

---

## Bugs the tests found (fixed)

1. **The PlayGround's endless yard** (Junkyard Yard wraps you round its edges) pulled the player back from the Shooting
   Slimes stage to (0, 1, -20) within 2.5 s. The yard now sleeps while Shooting Slimes runs.
2. **The sky's 75 m kill sphere** (FIREKILL on the Skydome) killed the player the moment the Snowman Bridge moved them
   400 m away. Now all 3 stages hold the world's edge open (World Edge Hold, the same as the back road runner) and let
   go on the way back.
3. **Caught on the bridge's start platform** waited for a fall that could never come (see gate 2, point 4).
4. **The bridge's sign:** the rules text ran off the sign, and the 2-line title sat on the clock. Now the rules are
   shorter and auto-size, and the title is one line.
5. **The snowman was nearly black** at night: the bridge now has a flat light (see gate 2, point 2).

## Files

- **New:**
  - Scripts: `Scripts/Bonus/ShootingSlimesStage.cs`, `Scripts/Bonus/BonusPieces.cs`
  - Menus: `Scripts/Bonus/Editor/ShootingSlimesSetupMenu.cs`, `Scripts/Bonus/Editor/SnowmanBridgeSetupMenu.cs`,
    `Scripts/BallValley/Editor/ValleyBowlingMenu.cs`
  - Prefabs: `Prefabs/Bonus/Shooting_Slimes`, `Snowman_Bridge`, `Snowman_Rocket_Fist` (commit them WITH their .meta
    files)
- **Changed code:**
  - `SeedsIntoSoil.cs`: Bonus Pieces are added to the seal count.
  - `SlimeBomber.cs`: a Roam step before the slam.
  - `GiantSlime.cs`: Unbreakable, Drop At.
  - `CookingRewards.cs`, `CauldronDefence.cs`: gate 1 hands over to Shooting Slimes.
  - `DarumaStage.cs`: rocket punch, gate mode, the start-platform fix, the light, the edge hold.
  - `BoxingGate.cs`: the bridge step.
  - `BallValleyGate.cs`: the bowling.
  - `JunkyardYard.cs`: sleeps during Shooting Slimes.
- **Changed prefabs (by the menus):** `Fire_Woods_n_Cauldron` (Shooting Slimes linked, Fairy Ring emptied),
  `Boxing_Gate` (Snowman Bridge linked), `Ball_Valley` (Bowling linked).
- **Paint Bees is no longer used by gate 1.** Its prefab and code are still there.

## Not done / not checked

- Not checked in the headset: bow pick-up by hand, how the slime slams feel, the rocket punch look in VR, real
  bowling throws.
- Gate 2 and 3 seal counts were not read on the rooftop (only the gate exit numbers).
- Gate 3: the "won a round" rule is "ended with time left". Real play was not checked: only the test buttons (Win Now,
  time up).

## Later the same day: snowman arms, Boxing Snowman punches, view flinch, block buzz

User: "there are still animation of the snowman the have not filled all the arm chain snowball. I want the Boxing
Snowman sometime do faster punch like jab or strong punch like a swing or hook, make the hard and expert move more and
do fake more, right now there punches look so obvious." Then: "make getting punch by snowman flinch Player's view a
bit." Then: "if Player successfully block punches with glove, send buzz to that glove." All Editor-tested on
`_claude_test` (deleted), 0 game errors. NOT in the headset. Nothing committed.

1. **Bridge snowman arms filled.** The Set Up Snowman Bridge menu now puts a Snow Arm Chain on the host's `Snowman`
   model (always filled, 1 m spacing in the rig's own size). In Play: 7 arm balls (each arm: shoulder, 2 balls, elbow,
   1 ball, fist). Picture: `gate_bonus_pics/sb_arms_front.png`.
2. **Boxing Snowman (Pumpkin Man) punches** (`PumpkinBoxer.cs`, styles written into `Pumpkin_Man.prefab` by Tools >
   429 Game > Bonus > Pumpkin Man Level Styles; the prefab's old styles matched the code, nothing hand-tuned was lost):
   - SNAP JABS: a short pull-back (30%), a quick wind-up, a shorter reach. Tell: Easy 0.35 s, Hard 0.16 s, Expert
     0.13 s. Chance per round: Easy 15-25%, Hard 30-40%, Expert 40-50% of jabs.
   - POWER HOOKS / SWINGS: a bigger pull-back, the glove grows 1.15x, a wider arc, a body twist, a louder whoosh. In
     the gate they do 1.5x damage (`BoxingGate.powerHits`), on the guard shield 1.5x cost, in sparring +1 candy, and
     a Med view shake. Chance: Easy 25-35%, Hard 35-45%, Expert 40-50% of hooks and swings.
   - FAKES: the other glove starts a pull-back (0.22-0.25 s), then the real punch comes from the other side. Hard
     15-25%, Expert 25-35% of punches; feints are fakes 40% (Hard) / 50% (Expert) of the time. Easy has none.
   - RHYTHM: wind-ups vary +-30% (Hard) / +-40% (Expert), so the beat can't be read.
   - MORE MOVEMENT: Hard weaves, circles and steps in about 2x more; Expert about 1.3x more.
   - Measured, standing test player:
     | | punches | snaps | power | fakes | moved | jab tell |
     |---|---|---|---|---|---|---|
     | Hard before | 30 in 45 s | 0 | 0 | 0 | 5.3 m | 0.41 s |
     | Hard now | 33 in 45 s | 6 | 7 | 9 | 11.7 m | 0.36 s (snap 0.16) |
     | Expert before | 40 in 45 s | 0 | 0 | 0 | 15.1 m | 0.30 s |
     | Expert now | 39 in 45 s | 15 | 4 | 22 | 19.9 m | 0.21 s (snap 0.13) |
3. **View flinch** (new `Scripts/Common/ViewFlinch.cs`): a landed punch tips the view a few degrees away from the
   punch, turns it a bit for a hook, and knocks it a few cm back, in 0.06 s, then eases back in 0.3 s. It's added on
   top of the old view shake. Sizes: jab 2.5 deg, hook/swing 3 deg + 4-5 deg turn, uppercut 4 deg, haymaker 6 deg;
   power punch 1.5x. The bridge rocket punch: 7 deg, 6 cm. Measured: rocket 7.0 deg / 6.0 cm over 27 drawn frames;
   12 landed boxer punches, the biggest 6.8 deg / 3.7 cm; the camera ends back where it was (0 cm). It's only laid on
   the camera for drawing; aiming, hits and the rig never see it. Knob: Pumpkin Man's `Player Flinch` (0 = off,
   default 1).
4. **Block buzz**: a punch blocked by the guard, parried, or caught (or punched away in the air) buzzes the hand whose
   fist is nearest where the glove stopped. Strength: jab 0.5, hook/swing/uppercut 0.65, parry 0.8, haymaker 1
   (0.15 s); a power punch +0.2. It's the only buzz besides damage (`HitBuzz.Blocked`, it works with Only Damage on).
   Measured: Hard fight with the guard held up, 3 guard blocks = 3 buzzes; every strength checked on both hands.
   Knob: Pumpkin Man's `Block Buzz` (0 = off, default 1).
- **Files:** `PumpkinBoxer.cs`, `BoxingGate.cs` (power hits), `DarumaStage.cs` (rocket flinch), `HitBuzz.cs`
  (Blocked), `Fist.cs` (BlockBuzz), new `Common/ViewFlinch.cs`, `SnowmanBridgeSetupMenu.cs` (arm chain);
  prefabs `Pumpkin_Man`, `Snowman_Bridge`.
- **Not checked in the headset:** how the flinch feels in VR (it's small, but it moves the view without the head:
  turn `Player Flinch` down if it's too much), the buzz strengths on real controllers.

## Later the same day: Snowman Bridge 4 m, snowy path, slime racers

User: "make the path in Daruma game bigger. Add some slime bot to go with Player. Some are smart, some are careful,
some are hasty, some even jump on other to make them go with them when they are about to get punched." Then: "make the
road path snowy also." Picked: 4 m wide, 6 racers, the clinger can jump on the player too. Only the Snowman Bridge
(gate 2) changed; Special Stage 3 is not in the game and was not touched. Editor-tested on `_claude_test` (deleted),
0 game errors. NOT in the headset. Nothing committed. Pictures: `snowman_bridge_racers_2026-12-10.png`.

1. **Bigger path:** the bridge 1.4 -> 4 m wide (still 24 m long), the start platform 3.2 -> 5.2 m, the glow edges, the
   fall edges and the start walls moved out with them; the rules sign moved 1.2 m further left (it stood over the new
   edge).
2. **Snowy path:** `Themes/Christmas/Materials/Snowman_Bridge_Snow_Mat_Xmas` (a copy of the rooftop gates' snow-on-top
   stone with the concrete's own texture) on the bridge, both platforms, the back wall and the start walls: snow on
   every top, concrete on the sides. The concrete's bumps are off (stretched along 24 m they showed as streaks).
3. **6 slime racers** (new `Scripts/Bonus/DarumaRacers.cs`, the Giant Slime model 0.55 m tall in its white paint +
   a colour per kind):
   - SMART (blue, 2): 1.35 m/s, stops just before he turns; caught 8% of looks.
   - CAREFUL (green, 1): 0.8 m/s, starts late, stops 0.5-1.2 s early; caught 3%.
   - HASTY (orange, 2): 1.9 m/s, stops at the last moment; caught 45%.
   - CLINGER (purple, 1): 1.2 m/s, walks next to the nearest racer or the player; caught 25%. Caught, it jumps on the
     nearest racer within 1.5 m, or on the PLAYER's head: then the player is caught as if they moved (the rocket punch).
   - A caught racer shivers; the snowman's LEFT fist flies at it (the right one stays the player's rocket), knocks it
     off the bridge into the fog (with whoever rides on it), then the next caught one, then flies home. It's back at the
     start 3 s later. One that reaches the snowman waits by him and cheers. Racers never change the prize, have no
     colliders (never push the player) and steer round the player.
   - Sign: a new line "PURPLE slimes grab: keep away!".
4. **Measured:** 2 full runs, the player standing still at the start: the player caught 0 times; racers caught 18
   (hasty 11, smart 4, clinger 3 = its jumps), punched off 15, 3 reached the snowman (smart 2, clinger 1; the careful
   one never made it in 60 s); the nearest a moving racer came to the player 0.83 m; Editor frame 13.2 ms avg. Clinger
   on the player (forced test): it jumped on the head, the player was caught -> rocket punch -> fell, it let go.
5. **Found in testing, fixed:** a punched racer near the player first shook the view, and the snowman counted that
   shake as the player moving: no shake from racer punches now. Test-only gotcha: a new game's tutorial dark walk
   (`StoryDarkWalk`) holds the ambient near black, so bridge pictures taken from the tutorial start are dark; in the
   real gate 2 it's long over.
- **Menus:** Tools > 429 Game > Gates > Set Up Snowman Bridge (does all of this; safe to run again) / Snowman Bridge
  Racers Off (the player crosses alone).
- **Knobs** on Snowman_Bridge's Daruma Racers: racer kinds and order, colours, speeds, caught chances, Leap Reach 1.5 m,
  Respawn Seconds 3, Height 0.55, fist speed 7-24 m/s, sounds.
- **Files:** new `Scripts/Bonus/DarumaRacers.cs`, `Themes/Christmas/Materials/Snowman_Bridge_Snow_Mat_Xmas.mat`;
  changed `DarumaStage.cs` (hooks: Song Ends At, Look Delay, Catch Player), `SnowmanBridgeSetupMenu.cs`,
  `Prefabs/Bonus/Snowman_Bridge.prefab`.
- **Not checked in the headset:** the racers' size and speed in VR, the clinger on the head (it sits 16 cm above the
  eyes), the sounds.

## Snowman Bridge round 2: slime look, paint, real punches, Christmas roadside (2026-12-10, last)

User: "make the slime racers look more like slimes, not pumpkins. make them drop some paint on the snow as they move",
then "improve the path/road's look, use the old slime model, make the snowman punch with its real punch animation, left
right left right if many things need to be hit with rocket punch, I mean do real rocket punch". Picked: **old model,
jelly colour** and **Christmas roadside**.

1. **Racers' look:** the Giant Slime model (as before: face and stem as they are) in `Flying_Slime_Mat` (429/Slime Lit,
   glossy jelly, the PlayGround slimes' paint and glow), the racer's colour on it (blue / green / orange / purple).
   A new jelly-drop model was built first (`Exports/Special_Stages/Slime_Racer/build_slime_racer.py`, pictures there);
   the user chose the old model, so it was deleted from Assets (the Exports folder keeps it).
2. **Paint on the snow:** each hop leaves a splat of the racer's colour (85% of hops, 0.2-0.34 m, sometimes a small
   drop beside it), lying flat on the path for 14 s, then fading. A punched racer leaves a big splash + 4 drops.
   One particle system for all (max 900 splats), `Paint_Floor_Splat_Mat`. A run made 220-330 splats.
3. **Real punches, stretchy arms** (new `Scripts/Bonus/SnowmanArms.cs`): the snowman boss's own punch_L / punch_R
   clips play on a hidden copy of the boss's rig per arm; his elbow and fist balls follow the bones the way the boss's
   skin does (speed 1.6 like the boss). The fist pulls back and swells (2.8x), then thrusts straight out at chest
   height. Then, as the user asked next ("do you know Luffy in OnePiece, when I say rocket punch, I kind of mean like
   him"), **the fist stays on the arm**: at full stretch (58% of the clip, 0.59 s in) it keeps going to the target at
   12 -> 32 m/s while the arm stretches behind it like rubber (the arm's snowball chain: a long gap's 16 balls stretch
   along the arm to stay joined, new opt-in `Stretch Balls` on Snow Arm Chain; the elbow rides along the arm with a
   quick wobble). Back to 1.6x a fist on the way. It hits (flash + blast; on the player: view shake + flinch + thrown
   off), holds 0.08 s, **snaps back** in 0.22 s (faster and faster, a little past the arm, a wobble), and the arm
   finishes its punch. A whoosh (`Audio/SFX/whoosh.wav`) going out and coming back. The old fly-off rocket is only the
   fallback when there are no Snowman Arms.
   - **Left, right, left, right:** one queue for everything caught (the player and the racers), each from the next
     arm in turn (the other one if that's still out), 0.3 s apart. The player's shot goes first in the queue.
   - Racer shots: no view shake (a shake counts as the player moving), hit effects at 0.6x.
   - Found while testing: measured against the boss's chest, the fist went up and out (the boss leans and turns into
     the punch). Measured from the rig's root it goes where the real boss's fist goes (2.86 m forward, 1.49 m up).
4. **Christmas roadside** (all on the bridge; both sides are open fog): 8 candy canes along the edges every 3 m,
   taking turns left and right; a string of coloured bulbs down both edges (the back road's bulbs); pines at the
   snowman's front corners and the start's back corners; the small Christmas tree and a gift pile behind him. The
   user's decor models, colliders off (looks only), rebuilt on every Set Up (`Xmas Roadside` object).
5. **Measured** (Editor, no headset), the stretch punch: player put mid-bridge and caught -> 2 arms out (R, L), the
   fists reached 13.2 and 15.5 m from him, the player was hit and fell 4.2 s after the catch; then all racer kinds
   forced to get caught: 5 more punches R L R L R, reaching 5.6-19.2 m; each arm busy 1.7-2.2 s per punch; 7 arm
   punches = 7 shots, 6 racers knocked off, 0 errors. (Before the Luffy change, the fly-off rocket version: 14 punches,
   order R L R L..., 0 errors.) A player caught on the START platform isn't thrown off (its walls keep them on; by
   design since the first round).
- **Menu:** Tools > 429 Game > Gates > Set Up Snowman Bridge (does all of it; safe to run again).
- **Knobs:** Snowman Host's Snowman Arms (Speed 1.6, Peak 0.58, Blend 0.15 s, Anchor Bone empty = rig root, Reach
  Fist Size 1.6, Reach Elbow 0.35); its Snow Arm Chain (Max Balls 16, Stretch Balls on); Snowman_Bridge's Daruma
  Stage (Stretch Punch on, Stretch Speed 12-32 m/s, Snap Back 0.22 s, Stretch Sound, Punch Gap 0.3 s; Rocket Wind
  Up / Fly Size only for the fly-off fallback); Daruma Racers (Hit Scale 0.6, Paint Size / Chance / Seconds / Shade).
- **Files:** new `Scripts/Bonus/SnowmanArms.cs`, `Themes/Christmas/Snowman_Bridge_Bulbs.asset`; changed
  `Themes/SnowArmChain.cs` (Stretch Balls, off unless set: the boss and Boxing Snowman are unchanged),
  `DarumaStage.cs` (punch queue `RocketAt`, both fists, the stretch), `DarumaRacers.cs` (paint, the stage's punches; its own left
  fist code removed), `SnowmanBridgeSetupMenu.cs`, `Prefabs/Bonus/Snowman_Bridge.prefab`.
6. **Rubber wobble** (user: "make the stretched arm wobble more like rubber"): a wave now runs along the whole arm,
   shoulder to fist (pinned at both ends), swinging up-down and a little side-side out of step (a twist). It shakes as
   the arm shoots out, hardest at the hit, again as it snaps back and when it twangs home, and dies away in about half a
   second. The elbow rides the wave and the snowball chain lays its balls on it, each turned along the curve. A long arm
   sags a little (2 cm per metre) and gets thinner (down to 0.65x at 15 m), then fattens again as it comes back.
   Measured: long arms (13-20 m) bend up to 1.0-1.4 m off their straight line (before: a straight line with a 0.35 m
   kink at the elbow); 8 punches R L | R L R L R L, the player hit and fell 4.2 s after the catch, 7 racers knocked off,
   0 errors. Then "make the wobble a bit stronger": Rubber Wobble 1 -> 1.5 (the menu sets it): long arms (15-24 m)
   now bend 1.6-2.05 m at the hit; 8 punches, the player fell 4.2 s after the catch, 0 errors (picture
   `bridge_punch_rw_2_hit_wave_x1.5.png`). Knobs: Daruma Stage Rubber Wobble (1.5 now, 0 = stiff); Snowman Arms Wave Speed 3.5/s, Wave Count 1.25,
   Wave Damping 4.5, Wave Length 8 m, Sag Per Metre 0.02, Thinning 0.35, Thin Length 15 m. The wave is new in
   SnowArmChain (`Wave`, zero unless Snowman Arms sets it: the boss and the Boxing Snowman are unchanged).
7. **Cartoon hit sound** (user: "make the fist hit sound more cartoony"): new `Audio/SFX/Snowman_Punch_Cartoon.wav`
   (0.85 s: the project's fist_bump_punch thud + bone_bonk_2 bonk + a made spring "boing" that wobbles 150 -> 260 Hz)
   for hits on the player, and `Snowman_Punch_Cartoon_Small.wav` (0.5 s, higher and quicker) for hits on racers; they
   replace the explosion in the stretch punch (the racer's own splat still plays too). Made by
   `Exports/Special_Stages/Cartoon_Punch/make_punch.py` (numpy + ffmpeg; spectrogram.png there); peak -1 dB.
   Test: 1 big + 7 small cartoon hits played, 0 errors. Knobs: Daruma Stage Punch Hit Sound / Punch Hit Sound Small.
8. **Cartoon racer splat** (user: "make the racers' splat sound more cartoony too"): new
   `Audio/SFX/Slime_Splat_Cartoon.wav` (0.6 s: a short wet slap from pumpkin_face_splat, a squish from
   Cartoon_bug_squash_2, a made "bloop" falling 620 -> 140 Hz, a wobbly jelly tone at 125 Hz wobbling 13 times a second,
   and two little bubble pops) replaces pumpkin_face_splat as Daruma Racers Hit Sound (still played at pitch 1.15-1.35).
   Made by `Exports/Special_Stages/Cartoon_Punch/make_splat.py` (spectrogram_splat.png there). Test: 7 of 7 racer hits
   played it, the old splat 0 times, 0 errors.
9. **Cartoon racer fall** (user: "make the racers' fall sound more cartoony too"): new
   `Audio/SFX/Slime_Fall_Cartoon.wav` (2.8 s: a slide whistle "fwip" up 520 -> 1450 Hz, then a long wobbly
   "wheeeooooo" down to 260 Hz that gets quieter and duller as the racer falls away, then a tiny far-off thud + "poink"
   at 2.3 s) replaces Cartoon_fall_1 as Daruma Racers Fall Sound. Played at pitch 1.1-1.4, so in game it lasts
   2.0-2.5 s and the far landing comes at 1.6-2.1 s (the racer vanishes at 2.2 s). Made by
   `Exports/Special_Stages/Cartoon_Punch/make_fall.py` (spectrogram_fall.png there). Test: 5 of 5 knock-offs played it,
   the old fall 0 times, 0 errors. Both new splat and fall: the user approved the splat ("Sounds good").
10. **Cover-face and guard poses** (user: "make the Idle pose of the snowman Daruma with him using both hands blocking
   his face. When he turns back, both hand pose before his chest for ready to throw punches"): Snowman Arms now has
   Poses: **Cover Face** while he sings with his back turned (both fists over his eyes, elbows down and out), **Guard**
   from the moment he starts turning to look (fists up before his chest, elbows out: the FIRST FRAME of the boss's own
   punch_L / punch_R clips, so every punch starts from it and comes back to it), **Rest** (arms down, as before) once the
   game is won or lost. Changes take 0.3 s (Pose Blend). No boss clip has hands on the face (checked all 20 clips), so
   the cover starts from the clap clip at 0.83 s (fists together before his chin) and moves the fists onto his eyes
   (Cover Fist -0.14, 2.06, 0.43 in the model, mirrored for the right; Cover Elbow -0.44, 1.55, 0.22). Daruma Stage
   switches them (Sing: cover; Look: guard; after a catch: cover; game over: rest). Test: cover and guard measured exactly
   where set, 9 punches L/R from the guard, the player hit and fell 4.4 s after the catch, back to cover after, 0 errors.
   Pictures `gate_bonus_pics/bridge_pose_*.png` (1_cover_front/close/side/back, 2_guard_front/side).
   Then "make the guard pose bounce a little like a boxer": in the guard his upper body (every part but the base snowball,
   the Head Pivot too) hops 2.2 times a second (|sin|: quick landings, round tops) and shifts side to side one way each
   hop; the fists bob a little after the body and the fist on the side he sways to pokes forward. The bounce fades in and
   out with the pose (0.3 s) and keeps going under punches (the punching arm follows the clip, plus the body's hop).
   Measured: 2.15 hops/s, head up-down 5 cm in the model (7 cm on the 1.47x bridge snowman), sway +-2.5 cm, left fist
   height range 10 cm, forward poke 6 cm; the waist overlaps the base by 13 cm so no gap opens; 10 punches, 0 errors.
   Knobs (Snowman Arms): Bounce Rate 2.2 (0 = off), Body Bounce 0.05, Body Sway 0.025, Fist Bob 0.03, Fist Pump 0.06.
   Then "make the cover face pose shake a little while singing": in the cover pose the hands tremble on his face (side to
   side and up and down at different speeds, left and right out of step) and his upper body with them; fades in/out with
   the pose. Measured: ~7.3 shakes/s, left fist side range 5.5 cm and up-down 3 cm in the model (about 8 and 4.5 cm on
   the bridge snowman), head +-0.8 cm; the guard bounce unchanged; 12 punches, 0 errors. Knobs (Snowman Arms): Shake
   Rate 7 (0 = off), Shake Side 0.02, Shake Up 0.015, Shake Body 0.008.
11. **Laughs when the player falls off** (user: "make the snowman laugh when the player falls off"): at the end of a catch,
   once the player has fallen (they're already back at the start, the view fading in for 0.6 s), he turns to them for
   2.2 s (Fall Laugh Seconds): head thrown back (the mouth hinge, 12 deg), a new **Laugh** pose (both fists on his belly,
   the guard frame moved there: Laugh Fist -0.24, 1.32, 0.31 / Laugh Elbow -0.52, 1.45, 0.05), his upper body hopping on
   each "ho" (4.5/s, 0.04) with his hands bouncing on his belly, a squash every 0.45 s, and the Pumpkin Boss's own deep
   laughs (pumpkin_boss_laugh_loud / _2_loud in turn, Fall Laughs) through the stage's singing voice (half 3D, 8-80 m),
   so it carries to the start; then he turns away and covers his eyes to sing as before. Racers falling: no laugh.
   Test: laugh started the moment the player fell (2.2 s after the catch), pose Laugh, fists measured on the belly,
   voice playing at 1.0, player 29 m away; back to cover after; 9 punches, 0 errors. Pictures
   `gate_bonus_pics/bridge_laugh_1_player_view.png`, `_2_front.png`, `_3_side.png`.
   Then (user: "Yes, same laugh") time's up laughs the same way (DarumaStage.Laugh(atFall: false): plays through even
   though the game is over), 2.5 s in all as before, then arms down (Rest) and the stage ends as before; Laugh Sound
   (cute_laugh) is now only the fallback when Fall Laughs is empty. Test (clock forced to run out): laugh pose, boss laugh
   playing at 1.0, head back 12 deg, arms down 2.7 s after, stage closed, 0 errors. Picture `bridge_laugh_4_times_up.png`.
12. **Start line + cozy start platform** (user: "add a start crossing line. Improve the look of the waiting platform,
   make it cozier", then "try different style and make the candy cone go under the snow"). Set Up Snowman Bridge >
   StartArea, all under `Start Area` in the prefab (looks only, no colliders), from the user's Christmas decor and the
   Xmas palette texture (no new materials):
   - the line: slanted red-and-white candy stripes with thin green edges, 4.8 x 0.5 m, on the platform's front (z 0.95-1.45;
     the first checkered try stuck out 0.2 m past the bridge sides over the void), mesh `Snowman_Bridge_Start_Line.asset`;
   - an arch over it: two 2.8 m candy canes on the line's ends (placed by their straight part: the model's centre is
     shifted 0.27 m by the hook, which first put them half inside the side walls), a garland between their tops (lowest
     point 2.0 m), gold START (Socake) over it, readable from the start (mirrored from the bridge side);
   - a rug under the player and racers (green border, cream stripe, red middle; `Snowman_Bridge_Start_Rug.asset`);
   - a wreath and two garlands on the back wall, light strings along the side walls' tops, gifts either side, one warm
     point light (range 6, 2.2, no shadows) over the platform.
   - Canes under the snow: the cane model's flared foot is its bottom 13%; every cane now sinks that much (the 8
     roadside canes 0.17 m). The arch canes sink 0.28 m (the platform is 0.3 m thick) and stand in a low snow drift (a
     flat egg in the floor's snow material, 8 cm up, gentle sides; a steeper one read as a dark stone ring).
   - Palette gotcha: Xmas_Palette.png is 32 colour columns of 16 px (red 8 d01818, dark green 24, cream 26), not 16.
   Pictures `gate_bonus_pics/bridge_start_1_from_bridge.png` .. `_6_roadside_cane.png`. Editor test: 0 errors.
- **Pictures:** `gate_bonus_pics/bridge_punch_*.png` (rp_*: roadside; rs_*: the stretched arms, at the player and
  at the racers; rw_*: the rubber wobble, shooting out / just after the hit / snapping back).
- **Not checked in the headset:** the stretch punch's size and speed in VR (the fist fills the view at the hit), the
  paint in VR, the roadside at eye height.

## Gate 3 bowling round 2: snowball bowling, lane pick, the Daruma road, N / NE / NW (2026-12-10, last)

User asked, in turn:
- "remove the vines that grown pumpkin, it's snowball bowling now, make snowball bowling keep coming from the sky, only 1
  bowl road now, keep the slimes pin coming. Player can pick easy normal or hard for 1 or 2 or 3 bowl road. More road =
  more slimes bosses = more pieces of the seed."
- "use the Daruma run road for bowling road, make it snowy, make it cozy. Make 3 roads point N, NW and NE instead of W N E."
- "remove these rock and cloud" (the floating rocks over the NE / NW roads), "remove that carpet, make it snow, make the
  Bowling Snowball grow from small to big."

All of it from **Tools > 429 Game > Gates > Set Up Gate 3 Bowling** (re-runnable; prefabs only, no scene save).

1. **Snowballs from the sky.** `Snowball_Bowling_Ball.prefab` = Bowling_Ball with the faceless snowball bowling enemy's
   mesh and the Xmas palette (same size). BowlingBallSupply `fromSky`: no vines, no cups. Each ball falls 10 m in 1.1 s
   at 30% size (tumbling), lands with a snow puff and a splat, squashes, then **grows to full size in 1.2 s on the snow**,
   rolling a little (as if gathering snow); then it can be picked up (about 2.6 s from the start of the fall). Fields:
   Sky Start Size 0.3, Sky Grow Seconds 1.2, Sky Grow Roll 300.
2. **Lane pick before round 1** (BoxerPick, as the Boxing Gate's): three snowballs EASY / NORMAL / HARD; punch one.
   - EASY = 1 lane (N), NORMAL = 2 (N + NE), HARD = 3 (N + NE + NW); the new lanes rise from under the island.
   - Slimes a round = 1/2/4 x lanes: EASY 1/2/4, NORMAL 2/4/8, HARD 3/6/12.
   - Pieces = rounds won x lanes: at most 3 / 6 / 9. The valley's board shows the level ("BOWLING 2/3  NORMAL").
   - Balls on the pad: 2 + lanes (most alive 6 + 2 x lanes).
3. **The roads point N, NE, NW** (lane 0 / 3 / 1 at 0 / +45 / -45 degrees from ahead; lane 2 behind is off).
   - Each road is the Snowman Bridge's: 4 m of snow (Snowman_Bridge_Snow_Mat_Xmas), the pink edge glow, bulbs down both
     edges, candy canes every 3 m (left and right in turn), a candy-cane arch with a garland 7.5 m out, one warm lamp.
   - The kit's planks are off; its candy rails start at 6.5 m.
4. **Snow plaza** 5.5 m round where the roads meet (covers the dirt; snow under the player, no rug).
   - A small Christmas tree, gifts and two pines behind the player.
   - The lantern posts and small pumpkins moved round to the sides and back.
   - Snow on top of the island, rocks, gates and braziers (two snow copies of their materials, own textures kept).
   - The floating rocks and the clouds under them are off.
   - While the stage runs: winter blue fog and a flat ambient light (0.5, 0.52, 0.62; the Snowman Bridge's). Without it
     the snow read tan and the snowballs grey.
5. **Fall edges made again** round the new floor: 39 boxes, nothing over 0.3 m from the floor left uncovered within 34 m
   (quarter-metre check). Any ball more than 4 m below the arena breaks too (Break Below), as a safety net.

**Bug found and fixed: the floors' layer.** The dirt and lane floors are on layer Teleport (31), which Default ignores.
- Sky balls fell through the dirt, and **pins fell through the lanes on landing**; the second one is older than this work.
- Grown pumpkins had only stayed up because of the vine cups.
- Fix: balls (supply) and pins (SlimePin.Awake) add BowlingLayout.FloorMask to their Rigidbody includeLayers.

Measured (Editor, HARD):
- Rolls at 7 m/s down each road stay on the snow (y 0.14-0.19) to the pin decks at 22 m.
- No pin starts over a fall edge.
- 2-3 strikes in 13 rolls.
- Round 3 (12 slimes): frames avg 18-22 ms, max 69-75 ms (Editor).

Full gate 3 run (NORMAL): valley, black ball, the pick, rounds won 2/3, back in the valley, BonusPieces 4, The Seed,
Whack 6, 0 errors.

Files:
- `Assets/Scripts/Bowling/Editor/SnowyBowlingMenu.cs`: the roads, the plaza, snow tops, fog/ambient, fall edges; called
  by ValleyBowlingMenu.
- Changed: BowlingStage (pick, lanes, ambient), BowlingBallSupply (sky fall + grow, Break Below), BowlingLayout
  (FloorMask), SlimePin, BoxerPick, GateRun (beforeRounds), BallValleyGate (bowlingLanePick, pieces x lanes).
- SnowmanBridgeSetupMenu helpers are now `internal` so the bowling menu can reuse them.
- New assets: `Assets/Themes/Christmas/Snowball_Bowling_Plaza.asset`, `Snowball_Bowling_Road_Bulbs.asset`, and
  `Materials/SlimeBowl_Palette_Snow_Mat_Xmas.mat` and `Rooftop_Kit_Wall_Snow_Mat_Xmas.mat`.
- Backups of the arena before the change: `K:/WORK_2026/08_04/_claude/snowball_bowling_2026-12-10/backup/`.
- Pictures: `gate_bonus_pics/snowbowl_*.png`.

Not checked in the headset:
- the pick's snowballs at arm's length;
- the 2.6 s fall-and-grow wait between balls;
- the bulbs and edge glow at eye height;
- whether Hard round 3 (12 slimes, 1 strike each, 120 s) is fair.

"Gate 3 Bowling: Grown Pumpkins (old)" puts the pumpkins and vines back, but not the old roads.
