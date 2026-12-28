> Reference copy • [Open current project source](../../../../../Exports/Sparring/Levels_Plan_2026-12-07/2_design_systems_first.md). If the files differ, use the current source.

# design:systems (workflow agent result, 2026-12-07, K: PC, read-only agent)

## summary

READ-ONLY design: nothing in the project was edited. It is based on a full read of K:/Repository/429R/Assets/Scripts/Bonus/PumpkinBoxer.cs, Gates/BoxingGate.cs, Bonus/SparringRound.cs and Bonus/Editor/SparringSetupMenu.cs.

Approach: keep every existing rule and add four small mechanics, each controlled by Style fields, on top of what PumpkinBoxer.cs already has (Open, LowGuard, Slip, Block, Tire, Turn, rangeWant, Feint, Mode.Taunt). The rules that stay:
- Every punch goes through Punch() with its glowing wind-up, never shorter than ShortestWindUp (0.2 s).
- Act() never starts a punch out of the player's view (past 65 deg) or out of reach.
- Tire()/stamina works the same way.

The four mechanics:
1) MISTAKES, rolled per attack, so the more he attacks the more he blunders (strongest on Easy):
   - a dodged punch opens him for longer (missOpenTimes), and a dodged swing spins him round with stars (missSpin);
   - a punch the player's guard shield stops bounces him open (blockedOpen);
   - after his combination he may drop his guard (dropChance -> DropGuard() = Mode.LowGuard; he is not winded, so hits count as counters);
   - after a combination that landed he may taunt out of cockiness (tauntOnHit).
2) GUARD HP on each glove (Hard). Every scoring punch on a guarding glove takes HP by punch speed. At 0 that glove drops to his belly and cannot block for 3 s while it visibly swells back, then pops back up. For Hard this replaces the 7 m/s guard-break rule.
3) IN-AND-OUT footwork plus a PULL-BACK dodge (Expert). He waits a little out of reach (stayOut 0.25), steps in 0.2 m to punch and backs out after (faster range changes: rangeSpeed). A new third dodge jumps him about 0.32 m back from a punch, then he counters.
4) READS and TAUNT TRAPS (Expert):
   - he punishes the player's dropped hands;
   - he baits with his no-glow feints;
   - he taunts from outside the player's reach;
   - 35-55% of his taunts are traps. The tell: gloves staying at his chest = trap; gloves out wide and beckoning = a free shot.

Simulation of his attack loop (scratch scripts boxer_sim*.py; the old numbers match the 12-06 measurements). Against a still player:
- Easy: 19.5 / 20.3 / 20.6 punches a minute (was 13.8 / 15.0 / 17.9), open 33-35% of the time (was 20%). Against a bot that dodges and guards, open 52-53% (was 32-37%).
- Hard: 40 / 42 / 45 a minute (was 32 / 37.5 / 41).
- Expert: 53 / 59 / 65 a minute (was 48.5 / 53 / 59), about 6 side attacks a minute.

SHIPPING GOTCHA: the easy/hard/devil Style blocks are not in Pumpkin_Man.prefab yet, so the C# defaults run today. The glove re-skin will re-save the prefab and freeze whatever values exist at that moment. Ship the numbers through a re-runnable 'Pumpkin Man Level Styles' menu (sharedChanges G).

## easy

GOAL: about twice as busy and half as careful, so the player always has an opening to punish.

AGGRESSION (Style easy):
- gap 1.0-1.6 / 0.9-1.5 / 0.8-1.3 s (was 1.7-2.7 / 1.5-2.4 / 1.3-2.1).
- longestCombo 2 / 2 / 3 (was 1 / 1 / 2).
- combos { 'J', 'J', 'J', 'LJ LJ', 'RS', 'LH', 'LJ RS', 'RS LS', 'LJ RJ', 'RY' }; counters { 'J', 'LJ RJ' }.
- stepIn 0.12: he lunges in to punch, using Attack()'s existing step-in.
- haymakerFrom 3 (was 99) with haymakerWindUp 1.5, the longest tell in the game.
- tauntEvery 7-11 s (was 8-12); recover 0.3 -> 0.35.
- KEPT: windUp 0.95 / 0.85 / 0.75 and followWindUp 0.7 (his tells stay slow), travelTimes 1.15, high guard, no circling, knockdownAt 5 / 6 / 6.
- Defence goes down: blockChance 0.12 / 0.15 / 0.18 (was 0.15 / 0.20 / 0.25). slipChance 0 / 0.03 / 0.05 and counterChance 0.10 / 0.15 / 0.20 kept. He still never defends while winding up (Defend's Easy rule kept).

HIS MISTAKES (what he does / tell / opening / how often / code hook):

M1 OVER-COMMITTED MISS
- What: he has lunged in, and a punch the player dodges (a step back of about 0.4 m, or a slip late in the tell) carries him on. The glove flies on further (going x 0.9 instead of x 0.6) and the stack falls forward +8 deg for 0.4 s.
- Tell: the stumble, plus the Scared face.
- Opening: Open(openSeconds.x 1.1 x missOpenTimes 1.5 = 1.65 s). Head hits are counters: 2 candies, 2x daze.
- How often: every dodged punch (about 6 a minute against a bot that dodges 35%).
- Hook: Punch() case Outcome.Dodged; Bob() Mode.Open uses lean + 8 while Time.time < stumbleUntil.

M2 WILD SWING SPIN
- What: a dodged swing spins the stack about 35 deg away on a damped yaw spring, with stars (ShowStars) and Cartoon_fall.
- Tell: his swings ('RS', 'LJ RS', 'RS LS', in about 30% of his attacks) wind up 0.2 s longer from wide out; new: the Crazy face while a swing winds up and flies.
- Opening: Open 1.65 s with stars.
- How often: about 1.5 a minute against the dodging bot.
- Hook: Dodged case with style.missSpin; new spinTurn spring in LateUpdate(); yaw in ApplyBody(); WantedFace().

M3 HAYMAKER RUSH (round 3 only)
- What: 'RY', at most every 9 s (haymakerEvery).
- Tell: laugh at the start, the glove swells 1.45x and shakes, Crazy face, leans back, 1.5 s.
- Opening: it still cannot be parried or caught. Dodged = Open(2.2 x 1.5 = 3.3 s) with stars. Thrown into a raised guard it smashes the shield, but no health is lost.
- How often: about 1.4 a minute in round 3.
- Gate fact: if it lands it costs 20-25 HP; the Easy Super Man's costs 40-50 plus the push. To keep EASY haymaker-free, set haymakerFrom back to 99.

M4 BOUNCES OFF THE GUARD
- What: his punch is stopped by the guard shield and the shield holds.
- Tell: gloves flung wide; the rest of the combo is dropped.
- Opening: Open(blockedOpen 0.5 s).
- How often: every blocked punch until the shield breaks (10 points + Toughness, so 3-4 of his punches); about 4.8 a minute against a guard-up bot.
- Hook: Punch() case Outcome.Blocked, only while GuardShield.Up is still true. If his punch broke the shield, pressOn stays as today.

M5 GUARD DROP AFTER HIS COMBINATION
- What: at the end of an attack (not a counter, not straight after breaking the shield), dropChance 0.40 / 0.35 / 0.30 calls DropGuard(): Mode.LowGuard for dropSeconds 1.1 s.
- Tell: gloves sink to his belly; Tired face, or the Taunt face while he is still laughing at a punch that landed.
- Opening: head hits are counters because he is not winded; his next attack comes at least 0.3 s after the drop ends.
- How often: about 3.6 / 3.2 / 3.0 a minute against a still player.
- Hook: end of Attack().

M6 COCKY TAUNT
- What: after an attack that landed at least 1 punch, tauntOnHit 0.2 calls StartTaunt(0.9 s).
- Tell: Mode.Taunt, gloves wide.
- Opening: a free shot that scores as a counter.
- How often: with the periodic taunts, about 4.8 taunts a minute (was 4.2).
- Hook: end of Attack(); Act() also uses StartTaunt().

M7 GASSES OUT
- What: stamina 5 kept, breathSeconds 3.0 -> 3.5.
- Opening: winded 2.9 / 3.4 / 3.5 times a minute (was 2.1 / 2.1 / 2.3); about 4 a minute against the dodging bot (a dodged punch still costs 2).
- Hook: Style values only.

RESULT: about 20 punches a minute, while he is open 33-35% of the time against a still player and 52-53% against a dodging/guarding bot (was 20% / 32-37%). The more he attacks, the more he blunders, because every mistake is rolled per attack.

## hard

GOAL: a pressure fighter who still covers up, and whose guard can be worn down and broken.

AGGRESSION (Style hard):
- longestCombo 4 / 4 / 5 (was 3 / 4 / 4), so jab-jab-swing-hook comes from round 1.
- New combos: 'LH RH', 'RJ LH RU', 'LJ RJ LH RU', 'LJ RJ LH RJ LH'.
- gap 0.9-1.4 / 0.8-1.25 / 0.65-1.05 s (was 1.3-2.1 / 1.1-1.9 / 0.9-1.6).
- stepIn 0.08 (he walks in to punch); rangeSpeed 1.2.
- feintEvery 2-4 s (was 2.5-5).
- stamina 10 (was 8); breathSeconds 2.5 kept.
- KEPT: windUp 0.75 / 0.65 / 0.55, followWindUp 0.38, haymakerFrom 2.
- Simulation: 40 / 42 / 45 punches a minute (was 32 / 37.5 / 41).

STILL BLOCKS:
- blockChance 0.45 / 0.52 / 0.60 (was 0.35 / 0.42 / 0.50); slipChance 0.08 / 0.12 / 0.15 kept.
- counterChance 0.40 / 0.50 / 0.60 (was 0.35 / 0.45 / 0.55).
- He keeps blocking with his free glove while winding up (Defend's existing WindUp rule).
- defenceRest 0.45 kept, so the second punch of a quick 1-2 still gets in.
- Few mistakes: dropChance 0.10 / 0.08 / 0.06 for 0.5 s; a dodged punch opens him 1.1 s (missOpenTimes 1.0); a dodged haymaker 2.2 s with stars.

GUARD HP (one per glove; Style.guardHp; Easy and Expert = 0 = off)

Max HP per glove:
- 90 / 100 / 115 by round, times GuardTimes (Super Man 1.3 -> 117 / 130 / 150).

Damage per scoring punch:
- Lerp(guardDamage.x 10, guardDamage.y 40, s), where s = InverseLerp(1, 9, punch speed) (the same s OnLanded already uses).
- 3 m/s = 17.5; 5 m/s = 25; 7 m/s = 32.5; 9 m/s = 40.
- Punches to break one glove at 3 / 5 / 7 m/s: round 1 = 6 / 4 / 3; round 2 = 6 / 4 / 4; round 3 = 7 / 5 / 4.
- Flying punches hit at stroke x 1.8, about 33-40 each, so 3 per glove.

What drains it (by part):
- A fist's or flying fist's punch on a glove that is guarding: mode Guard, Recover, WindUp or Throw, with the glove not punching (not free).
- A glove snapped into the way to block (blockUntil active). So blocking costs him guard HP and his good defence wears itself down.
- A player punch that knocks his punching glove away (the punchStopped catch) also drains that glove.
- Never drained by: head hits, body shots, shoulders, held weapons (they don't score), glove hits while he is Open / Taunt / LowGuard (the gloves are already down), anything between the bells.

Break (HP reaches 0): BreakGuard(g)
- brokenUntil = now + guardBrokenSeconds 3.0; blockUntil = 0.
- The glove is knocked away (+3 m/s, 600 deg/s spin, Jiggle.Hit 1.5).
- While broken, GuardPoint() puts THAT glove at lowGuard (his belly), so his face is open on that side.
- Block() refuses a broken glove and does not cross over with the other one. A block roll then becomes a flinch and the punch lands.
- The broken glove can still punch (from low).
- Broken during Guard/Recover: Open(guardBreakOpen 0.5 s), both gloves fly apart as in today's guard break (a counter window). After that, plain hits on that side for the rest of the 3 s.
- Broken during his WindUp: no Open; the broken glove drops and his punch with the other glove goes on.
- Both gloves broken: no blocks at all, Scared face.
- Counters: GuardBreaks++ (existing) and the new GloveBreaks++.

Regen:
- An unbroken glove regains 20 HP/s once guardRegenDelay (1.5 s) has passed without a hit on it (90 from empty in 4.5 s).
- A broken glove refills from 0 to max over its 3 s (visibly), then pops back to the guard at full (Jiggle.Hit 1.3, gloveSounds at 0.5).
- Full again at every bell (Round setter), after a knockdown rebuild (Down), and when Difficulty is set (UseStyle).

Visuals (base colour, size and position only; emission stays the punch tell):
- Tint(): skin x Lerp(guardDim 0.45, 1, HP share). The glove darkens towards dark brown as it weakens.
- Show(): scale x Lerp(guardShrink 0.85, 1, HP share). The glove deflates.
- Below 25%: a 4 mm tremble, applied in Show() only (the spring is untouched).
- Broken: rest glow off (as when winded), hangs at his belly, Puff(g.pos, 0.5 x scale) with Smoke_Flash_Small_Puff. It brightens and swells back as it refills.
- No crack texture (no new art). The re-skinned glove material only needs _BaseColor plus emission.

Sounds (existing clips only):
- Every glove hit already plays gloveSounds (glove_fwump / fist_bump_punch), louder for faster punches.
- Break: gloveSounds at full volume + hurtSounds (ouch_pumpkin_1-4) + thumpSounds (chest_drop) at 0.6.
- Re-armed: gloveSounds at 0.5.
- Optional: a guardBreakSounds slot, filled by the menu only if empty.

How the player reads it:
- Mainly the glove itself: darker and smaller with each hit, trembling near the end, dropped, grey and small when broken, swelling back up.
- Optional board line under the stamina bars: 'GUARD' with 5 bars per glove, dim while broken. His right glove is listed first because it is on the player's left.

Interaction with guardBreakSpeed / Open():
- For a style with guardHp > 0, OnLanded's branch 'Speed >= guardBreakSpeed (7) -> Open(guardBreakSeconds 0.8)' is skipped; the HP break replaces it (a 7 m/s punch = 32.5 HP).
- Easy and Expert keep that rule unchanged.

## expert

GOAL: an out-boxer who comes in to hurt you and is gone before you answer. Smart, but with habits the player can read and punish. (This is Level.Devil, shown as EXPERT.)

AGGRESSION:
- gap 0.7-1.15 / 0.6-1.0 / 0.5-0.9 s (was 0.9-1.5 / 0.8-1.35 / 0.7-1.2).
- combos + 'LJ RJ LH RU LH', 'LH RH LH', 'RJ LU RH LJ'; counters + 'LJ RJ LH'.
- KEPT: longestCombo 4 / 5 / 6; windUp 0.55 / 0.5 / 0.45; followWindUp 0.38 (never under 0.2 s).
- Side attacks every 5-8 s (was 6-10), L-R jabs 4 / 5 / 6, near glove first (kept).
- stamina 13 (was 10); breathSeconds 2.0 kept.
- Simulation: 53 / 59 / 65 punches a minute (was 48.5 / 53 / 59), about 6 side attacks a minute.

MOVES BACK AND MOVES IN:
- stayOut 0.25 (was 0.12). Between attacks his head's middle is about 1.1 m from the eyes, so a hand punch needs a lean or a step. Place keeps that distance from the eyes, so he backs off as the player walks in.
- stepIn 0.20 (was 0.08): he comes in to about 0.65 m for his combination.
- EndAttack() backs him out again; the pivot Turn(true) steps him round to the other side; circling +-40 deg at 75 deg/s (kept).
- New rangeSpeed 2.2 m/s (Place() currently moves range at a fixed 0.9 m/s), so the in/out takes about 0.25 s.
- His counters also step in when he is out (range > 0.1, 0.1 s wait).
- Optional: inOut 0.06 m Perlin drift while in Guard (a boxer's in-out bounce).

DODGES EVEN WHEN AGGRESSIVE (of punches he sees coming at his head):
- block 18 / 20 / 22%, slip 30 / 35 / 40%, NEW pull-back 12 / 15 / 18%. Total defended: 60 / 70 / 80% (was 50 / 63 / 75%). He still defends while winding up.
- PullBack(): he leans back (slip target 0, -15.6 deg) and his feet are shoved back at pullSpeed 1.9 m/s x SizeTimes (about 0.32 m), out of reach. The counter at the end of the slip brings him back in.
- counterChance 60 / 70 / 80% (was 50 / 60 / 70) after a clean slip, pull or block.
- Defend's notice reach grows by his range, so a flying jab thrown at him while he stands out is still seen.

COMBOS AND HITTING:
- As above.
- Optional vsGuard { 'LH RU LH', 'RU LH RU', 'LH RH LU RH' }, used while GuardShield.Up. Hooks and uppercuts cost the shield 4 against a jab's 3, so a 10-point shield breaks in 3 punches; then the existing pressOn brings his next attack in 0.35 s.

TAUNTS (all motion procedural):
- When: (a) every 8-12 s instead of an attack (was 9-14); (b) tauntOnHit 0.15 after an attack that landed (he backs out and rubs it in).
- tauntOutside: while taunting he keeps his out-range and stands planted (his feet don't back off), so the free shot costs the player a step in.
- How: Taunt face (tongue out), Pumpkin_leuleu1 (plus the laugh on a landed punch), shoulder shrugs 'come on', chin-up head wiggle and the Ali shuffle (all existing in Bob()/ApplyShoulder()). New: a beckon, gloves wide at his hips curling in towards him twice a second.
- Traps, 35 / 45 / 55% by round (StartTaunt() rolls tauntTrap): same face and shuffle, but his gloves STAY at his chest (lowAt). That is the tell. Defend() runs during a trap taunt: the first punch is slipped or pulled for sure, the taunt ends, and he counters (forced).
- Free taunts (65 / 55 / 45%) work as now: the player's hit scores as a counter (2 candies, 2x daze) and turns the taunt into Open 0.6 s.

SMART READS:
1) Dropped guard: both of the player's hands more than 0.32 m below the eyes for 0.5 s -> quickNext within readGap 0.2 s. He uses his counter list: first wind-up x 0.5 = 0.23-0.28 s, still glowing, still in view. Once per drop: re-armed only when a hand comes up.
2) Feint bait: his no-glow feint (every 1.5-3.5 s, kept) opens a 0.45 s window. A punch thrown in it is slipped or pulled for sure, then a forced counter.
3) Counters whiffs: after every clean slip, pull or block, 60-80% (existing MaybeCounter); 100% after a bait or a trap.

MISTAKES HE STILL MAKES (what keeps him beatable):
- defenceRest 0.35 s: the second punch of a fast 1-2 always gets in.
- Defend never sees body shots: 3 in 4 s = LowGuard 1.5 s, and each costs him 1 stamina.
- Every dodged punch costs him 2 stamina. Stepping back from a 5-6 jab side flurry winds him: 2.0 s of plain hits.
- missOpenTimes 0.7: a dodged punch opens him 0.77 s; a dodged haymaker ('LJ RY', 'RY', 1.05 s tell) opens him 1.54 s with stars.
- He cannot defend while his own punch is flying (Throw), so cross-counters score as counters.
- A punch of 3.4 m/s or more on his winding-up glove stops it and opens him 0.7 s.
- Free taunts 65 / 55 / 45% of the time.
- Winded about 3-4 times a minute.
- Every attack (about 16 a minute) brings his head in to about 0.65 m.

## sharedChanges

All changes are in K:/Repository/429R/Assets/Scripts/Bonus/PumpkinBoxer.cs unless another file is named.

A) NEW Style FIELDS
The class defaults keep the OLD behaviour; the per-level values (E = Easy, H = Hard, D = Devil/Expert) go in the easy/hard/devil initializers.
- missOpenTimes (float, default 1): E 1.5, H 1.0, D 0.7.
- missSpin (bool, default false): E true.
- blockedOpen (float s, default 0): E 0.5.
- dropChance (float[] per round, default {0}): E {0.40, 0.35, 0.30}; H {0.10, 0.08, 0.06}.
- dropSeconds (float, default 0.8): E 1.1; H 0.5.
- tauntOnHit (float, default 0): E 0.2; D 0.15.
- guardHp (float[] per round, default {0}): H {90, 100, 115}.
- pullChance (float[] per round, default {0}): D {0.12, 0.15, 0.18}.
- rangeSpeed (float m/s, default 0.9): E 0.9, H 1.2, D 2.2.
- tauntOutside (bool, default false): D true.
- tauntTrap (float[] per round, default {0}): D {0.35, 0.45, 0.55}.
- baitSeconds (float, default 0): D 0.45.
- readDrop (float s, default 0 = off): D 0.5.
- Optional: vsGuard (string[], default empty; D has 3 combos) and inOut (float, default 0; D 0.06).
- Changed existing values: listed per level in the easy / hard / expert sections.

B) NEW TOP-LEVEL SERIALIZED FIELDS
- Under 'Its defence': pullSpeed 1.9.
- New header 'Guard health (its level's Guard Hp; 0 = none)': guardDamage (10, 40), guardRegenDelay 1.5, guardRegen 20, guardBrokenSeconds 3, guardBreakOpen 0.5, guardDim 0.45, guardShrink 0.85.
- New header 'Reading the player': readGap 0.2, readHandsLow 0.32.

C) STATE
- The Glove class gets: hp, hpHitAt = -99, brokenUntil, wasBroken.
- The man gets: trapTaunt, baitUntil, forceCounter, handsLowSince = -1, readArmed, stumbleUntil, spinTurn and spinTurnVel (Vector3, only y used), guardTimes = 1, vsGuardCombos (Step[][]).

D) PUBLIC (for tests and boards)
- GuardTimes {get; set;}: a gate knob like DazeTimes, minimum 0.2.
- GuardOn, GuardLeft(int i) (0-1), GloveBroken(int i).
- Counters: ItsPulls, Drops, Stumbles, Bounces, Taunts, TrapTaunts, TrapsSprung, Baited, Reads, GloveBreaks.

E) NEW METHODS
- StartTaunt(float seconds): Act()'s taunt block moved here; also rolls tauntTrap, clears blockUntil, counts Taunts/TrapTaunts.
- DropGuard(): mode = LowGuard, modeUntil = now + dropSeconds, nextActionAt >= modeUntil + 0.3, blockUntil cleared, Drops++.
- PullBack(Vector3 knuckles): slipTarget (0, -slipBack x 1.3), slipUntil, slipping = true, slipHit = false, shoveVel = away-from-eyes x pullSpeed x sizeTimes, ItsPulls++.
- ReadGuard(Transform e): uses an INDEX loop over Fist.All, never foreach.
- GuardMax (property) = Pick(style.guardHp, round - 1, 0) x guardTimes.
- Broken(Glove), GuardShare(Glove).
- HitGuard(Glove g, float s, Vector3 dir) -> bool (true if it broke the glove).
- BreakGuard(Glove g, Vector3 dir), RegenGuard(float dt), ResetGuard().

F) EDITS BY METHOD
- UseStyle(): read vsGuard into vsGuardCombos (only when non-empty); ResetGuard().
- Round setter: ResetGuard().
- Fighting setter, on and off: clear trapTaunt, baitUntil, forceCounter, readArmed, stumbleUntil.
- Update():
  - RegenGuard(dt) right after the breath line.
  - At the end of a slip: if not hit and forceCounter is set (and mode == Guard, routine == null) -> quickNext = true, nextActionAt <= now + 0.05; otherwise MaybeCounter(). Then forceCounter = false.
  - After Defend(e): if style.readDrop > 0, ReadGuard(e).
- LateUpdate(): spring spinTurn inside the !down step loop with Spring(..., new Vector2(1.1f, 0.5f)).
- Place():
  - range moves at dt x style.rangeSpeed.
  - While mode == Taunt and style.tauntOutside: the target stays rangeWant and he counts as planted.
  - Optional inOut drift in Guard.
- ApplyBody(): Euler(leanNow + slip.y, spinTurn.y, bobRoll + slip.x).
- Bob(): in the Mode.Open case, want = lean + 8 while Time.time < stumbleUntil.
- Defend():
  - Also allowed in Mode.Taunt when trapTaunt.
  - Notice reach += Max(0, range).
  - Trap or bait: a forced Slip/PullBack, plus forceCounter. A trap also sets mode = Guard, modeUntil = 0 and counts TrapsSprung; a bait counts Baited.
  - Otherwise the roll is block / slip / pull. If Block() returns false (broken glove) -> flinch and continue.
- Block(): returns bool; refuses free or broken gloves; no cross-over to the other glove.
- Feint(): baitUntil = now + style.baitSeconds after the glove jump.
- Act(): calls StartTaunt(tauntSeconds); optionally uses vsGuardCombos while GuardShield.Up.
- Attack():
  - landedBefore = Landed at the start.
  - Counters also step in when range > 0.1 (wait 0.1 s).
  - At the end (mode == Guard, not pressOn, not a counter): if at least 1 punch landed and Random < tauntOnHit -> StartTaunt(tauntSeconds x 0.7); else if Random < dropChance[r] -> DropGuard().
- Punch():
  - Blocked: if GuardShield.Up is still true and blockedOpen > 0 -> Open(blockedOpen) and Bounces++.
  - Dodged: Open(base x missOpenTimes, spun), where spun = haymaker, or (missSpin && Swing). When missOpenTimes > 1, set stumbleUntil and the glove carries on at going x 0.9. A spun swing adds spinTurnVel.y += -g.side x 260 and plays fallSounds.
- OnLanded(), Glove case:
  - In the punchStopped branch, also HitGuard() that glove.
  - After GloveHits++: if GuardMax > 0, HitGuard() when the glove is guarding (not free, not broken); call MaybeCounter() only if it did not break; then return, skipping the guardBreakSpeed branch. Otherwise the old code runs.
- Down(): ResetGuard() next to breath = StaminaMax; reset spinTurn, spinTurnVel and stumbleUntil with the pose.
- GuardPoint():
  - A broken glove in Guard / Recover / WindUp / Throw -> lowGuard.
  - Taunt -> trapTaunt ? lowAt : openGuard, plus the beckon (z += Max(0, sin(t x 8 + side x 1.5)) x 0.09) when tauntOutside and not a trap.
- Show(): scale x Lerp(guardShrink, 1, share); tremble below 25%.
- Tint(): skin x Lerp(guardDim, 1, share); rest glow 0 when the glove is broken.
- WantedFace(): Crazy also while a missSpin swing winds up or flies; Scared also when both gloves are broken.

UNCHANGED ON PURPOSE:
- ShortestWindUp 0.2, and every punch goes through Punch().
- Act()'s view (65 deg) and reach checks; Update()'s 75 deg / 100 deg call-off.
- Tire() and the stamina rules.
- Resolve()'s parry / catch / dodge / shield.

G) SHIPPING (re-runnable menu, no YAML hand edits)
- Move the three initializers into static EasyStyle() / HardStyle() / DevilStyle() factories.
- Add an editor-only WriteLevelStylesFromCode() that sets easy/hard/devil from those factories.
- Add Tools > 429 Game > Bonus > Pumpkin Man Level Styles to K:/Repository/429R/Assets/Scripts/Bonus/Editor/SparringSetupMenu.cs: LoadPrefabContents(Pumpkin_Man.prefab), call it, SaveAsPrefabAsset, log one line per level.
- Run it after the code compiles AND after any re-save of the prefab (Set Up Pumpkin Sparring, the glove re-skin).

H) GATE AND ROUND FILES
- BoxingGate.cs: a new serialized superGuard 1.3 -> man.GuardTimes in the super block of Fight(); Title() should say 'EXPERT' instead of 'DEVIL'; optional GUARD line in Bar(), cached.
- SparringRound.cs (optional): LevelNames 'DEVIL' -> 'EXPERT'; GUARD line in its cached Bar().

## superManAndGate

menByPick: no change needed.
- EASY 'E1 E1 E2 E2 E3', HARD 'E2 E3 H1 H2 H3', EXPERT 'E3 H2 H3 D2 D3'.
- The ladder now teaches one skill per level:
  - EASY: punish his blunders. The E3 man brings the first haymakers.
  - HARD: from man 3 on, break his guard (H1 90 HP per glove up to H3 115).
  - EXPERT: E3, then the H2/H3 guards, then D2/D3 (pull-backs, traps, reads), then the Expert Super Man.
- Optional, if EXPERT proves too much in the headset: 'E3 H2 H3 D1 D3'.

SUPER MAN
- He stays the pick's level at round 3 with the existing knobs: SizeTimes 1.15, KnockShare 0.5, DazeTimes 1.5, 3 knockdowns, purple glow, x2 damage plus push.
- Add BoxingGate superGuard 1.3 -> man.GuardTimes. For the Hard Super Man that is 150 HP per glove: 6 punches at 5 m/s, 5 at 7 m/s, about 4 flying punches.
- His pull-back scales with SizeTimes (about 0.37 m).
- KnockShare does not touch guard HP or the pull. Pull-back sets shoveVel directly, so he still jumps back.
- Easy Super Man: Easy round 3, so 30% guard drops, guard bounces, 1.65 s stumbles, and haymakers with a 1.5 s tell. Fact: a landed haymaker of his costs 40-50 HP (DamageHeavy 40-50 x 0.5 x 2) plus a 1.8 m push. Easy haymakerFrom 99 removes them if EASY must stay gentler.
- Expert Super Man: D3 with 80% defence and 55% traps. His windows: 1.54 s haymaker misses with stars, dodged flurries that wind him, body shots.

DAMAGE FACTS (unchanged per punch)
- Jab: Damage 6-9. Hook / uppercut / swing: x1.5. Haymaker: 20-25. Super Man: x2.
- More punches a minute means more HP at risk (still player: Easy +12-41%, Hard +10-24%, Expert +9-11%). Every one of them can still be guarded, parried or dodged.
- The board's stamina line grows to 10 bars (Hard) and 13 (Expert).

RED GLOVES
- They are given in gate 2 (Boxing: +3 Fist Size, easy flying punches, flying hits at stroke x jabPower 1.8). Their effect on the numbers:
  - Flying punches break a Hard glove in about 3 hits (tune guardDamage and guardHp with them on).
  - Defend's notice reach + range keeps flying jabs visible to the Expert at his out-range.
  - Bigger fists hit his gloves more often, which is fine (it drains guard HP faster).

BOARD TEXT
- Title() shows 'DEVIL' while the pick showed 'EXPERT'; use 'EXPERT'.
- BoxingGate.Bar() and Title() rebuild their string every frame. Cache them like SparringRound.Bar() before adding a GUARD line.

## sparringRound

Same prefab and the same Styles, so the Living room sparring round gets all of this from one tuning.

EFFECTS THERE
- No health is lost; only candies. His landed punch costs hitCost 2 (haymaker 3); the player's counters pay 2 x CandyTimes.
- An active player earns more from Easy's blunders (open 33-53% of the time); a passive player loses more (more punches).
- Easy throws haymakers in round 3.
- Guard HP is full again at each of the 3 bells (Round setter) and after every knockdown rebuild (Down).
- The Expert's traps, baits and reads work there too, and Act still refuses to punch out of view.

DIFFERENCES TO KEEP IN MIND (nothing must change)
- The player fights on level-0 stats there: no Red Gloves Fist Size and probably no flying punches. Hard's gloves therefore take 4-6 hand punches each instead of about 3 flying ones.
- If that feels too tanky in the headset, one line in SparringRound after man.Difficulty: man.GuardTimes = 0.85.
- The rounds stay 3 x 28 s with 3 s rests; his stamina and guard reset each round, and knockdowns rebuild him (KnockdownsToBeat 0).

OPTIONAL
- Rename the pick label 'DEVIL' to 'EXPERT' (SparringRound.LevelNames) to match the gate.
- Add the GUARD line to its already-cached Bar(): rebuild only when a bar count changes.

## risks

- HIGHEST: prefab serialization. Pumpkin_Man.prefab's PumpkinBoxer block is stale: it still has comboChance/hooksFrom and NO easy/hard/devil Style blocks, so today the C# initializers run (12-06 gotcha: Reimport the prefab after changing a default). The first re-save (Set Up Pumpkin Sparring, the glove re-skin, any Inspector edit) freezes the Style values in the YAML; after that, code-default changes are ignored, and new fields may get the Style class defaults rather than the per-level ones. Mitigation: class defaults = old behaviour; ship the per-level values with the 'Pumpkin Man Level Styles' menu (static factories), run after compiling AND after the re-skin menu.
- The glove re-skin changes geometry and material plumbing. gloveRadius comes from the glove Renderer's bounds (Radius(leftGlove)) and drives closedAt, Block()'s blockLocal and the shoulder gaps. MakeGlove() tints only the FIRST Renderer's material (_BaseColor + _EmissionColor). The orange glove must be one renderer with one derived material, _EMISSION on and RealtimeEmissive (the user's Glove_Boxing.mat untouched). Show()'s Euler(45,0,0) stem tilt was for a pumpkin; a glove needs its knuckles facing the player. Re-check Hard's closed-guard coverage (68-70%) after the swap.
- Emission is the punch tell: guard HP must never change emission (only base colour, size and position), or a damaged glove will read as a wind-up.
- Place() keeps him Distance + range from the player's EYES, so his out-range follows a player who steps in. stayOut above ~0.25 makes the Expert untouchable by hand between attacks. Free taunts must be planted (tauntOutside) or they are not free. Verify with a 0.65 m arm: hand reach to his head skin at stayOut.
- Gate 2's Red Gloves: flying punches hit at stroke x 1.8 and from up to 0.75 m beyond the hand, so a Hard glove breaks in about 3 of them, and they land unseen unless Defend's reach adds range. Tune guardDamage/guardHp with the Red Gloves on, separately from the sparring (level-0 stats, hand punches).
- Expert difficulty: 60-80% of single head punches defended, plus bait, traps and reads; D2/D3 back to back, then a D3 Super Man with 1.5x daze and 3 knockdowns. Per the hard-on-purpose rule, report the facts. Levers: pullChance, tauntTrap, baitSeconds, readDrop = 0 (off), menByPick 'E3 H2 H3 D1 D3'.
- More punches a minute means more health lost in the gate. Easy now throws haymakers from round 3 (the E3 man, and the Easy Super Man at 40-50 HP plus push if one lands); haymakerFrom 99 undoes it.
- The taunt-trap tell is a single cue (gloves stay at his chest, against wide and beckoning). If it doesn't read in the headset, set tauntTrap to 0.
- readDrop may feel unfair to players who fight with their hands low. Mitigations: 0.5 s threshold, armed only after a hand comes up, once per drop (Editor PC controls with resting hands never arm it).
- Forced counters (bait, trap, read) skip MaybeCounter's roll. They must still require mode == Guard and routine == null (else quickNext sticks), and must go through Act/Attack/Punch so the view and reach checks, the told wind-up and stamina all apply.
- PullBack sets shoveVel directly: it ignores KnockShare and only respects stayWithin (3.5 m from home). PumpkinBoxer doesn't know the ring, so near the ropes he can drift past them (already true today for shoves and following). Optional: a ring clamp passed in from BoxingGate.
- Quest performance: Fist.All is an IReadOnlyList, so 'foreach' boxes an enumerator. That already happens about twice a frame in Posed() and Defend(); new loops must index. BoxingGate rebuilds its board string every frame (already the case). ShowStars instantiates on each spun miss (Easy adds ~1.5 a minute); pool it if a hitch shows.
- Stamina raised (Hard 8 -> 10, Expert 10 -> 13; breath seconds kept): the breathers still come but later, which touches the user's 'let the Player breathe' rule. First knob if Hard feels too busy: 10 -> 9.
- Easy's stumble (+8 deg) with stepIn 0.12, and the Expert's 0.2 step-in, bring heads nearer: re-check head room (skin >= 0.3 m from the eyes in 100% of frames).

## testMetrics

- SETUP: Editor play through the unity-429r-playtest skill on the throwaway profile; sparring at each level x rounds 1-3, plus gate runs for EASY / HARD / EXPERT.
- BOTS: STILL (no defence); DODGER (steps back 0.4 m at 60% of each tell, 35% of punches); GUARD (shield always up); HAMMER (left glove at 5 m/s every 0.4 s); BAITER (punches 0.2 s after each feint); DROPPER (hands at the waist 0.6 s every 3 s); TAUNT-HITTER (steps in and punches at each taunt start).
- READ: the existing counters (Punches, Landed, Blocks, Dodges, ItsBlocks, ItsSlips, TimesWinded, SideAttacks, GuardBreaks) plus the new ones (ItsPulls, Drops, Stumbles, Bounces, Taunts, TrapTaunts, TrapsSprung, Baited, Reads, GloveBreaks, GuardLeft(i)).
- Easy, STILL bot, per minute for R1/R2/R3: punches 19.5 / 20.3 / 20.6 (was 13.8 / 15.0 / 17.9); Drops ~3.6 / 3.2 / 3.0; TimesWinded 2.9 / 3.4 / 3.5; Taunts ~4.8 (about half of them cocky); time open (Open + Taunt + LowGuard) 33-35% (was 20%).
- Easy, DODGER/GUARD bots: open 52-53% of the time (was 32-37%). Each Stumble = exactly 1.65 s Open (a haymaker 3.3 s with stars); a dodged swing gives stars and >= 30 deg of yaw; Bounces on every shield block while the shield holds, Open 0.5 s; ItsBlocks <= 3 a minute; haymakers ~1.4 a minute in round 3 only.
- Hard, STILL bot: punches 40 / 42 / 45 a minute (was 32 / 37.5 / 41); ItsBlocks / punches noticed at his head = 45 / 52 / 60% (+-5); counters after a block 40 / 50 / 60%; Drops ~1.2 / 1.1 / 0.8 a minute.
- Hard, HAMMER bot: the glove breaks after exactly 4 hits at 5 m/s in R1 (90 HP) and 5 in R3 (115), 3 hits at 7 m/s in R1. Broken for 3.0 s +-1 frame, at lowGuard. 0 blocks by the broken glove. Open 0.5 s only when broken in Guard/Recover. Regen 20 HP/s starting 1.5 s after the last hit. GuardLeft back to 1 at each bell and after a knockdown. Hard Super Man (x1.3): 150 HP.
- Expert, STILL bot: punches 53 / 59 / 65 a minute (was 48.5 / 53 / 59); SideAttacks ~6 a minute; >= 50% of attacks have 4+ punches; head-to-eyes ~1.1 m between attacks vs ~0.65 m while punching; at least 1 in/out cycle per attack.
- Expert vs single head punches: 60 / 70 / 80% defended (+-5), split block 18-22 / slip 30-40 / pull 12-18%; each pull moves him 0.28-0.36 m back; counters after clean defence 60 / 70 / 80%.
- Expert taunts: ~5-6 a minute including on-hit ones; TrapTaunts / Taunts = 35 / 45 / 55%. TAUNT-HITTER bot: 100% of trap taunts end in his slip/pull and a counter wind-up within 0.6 s; free taunts let a step-in hit land as a counter.
- Expert, BAITER bot: Baited -> 100% dodged and countered. DROPPER bot: Reads = 1 per drop (none while the hands stay low); his counter wind-up starts 0.2-0.3 s after 0.5 s of low hands.
- Expert, DODGER bot: open ~36-39% of the time (was 42-44%); a haymaker miss gives Open 1.54 s with stars; a fully dodged 5-6 jab flurry winds him (TimesWinded +1).
- INVARIANTS, every level and bot: 0 wind-ups under 0.2 s; 0 punches started with |bearing| > 65 deg (side attacks 100 deg); head skin >= 0.3 m from the eyes in 100% of frames; 0 errors.
- GATE RUNS with a scripted fair bot: time to knock out each man, HitsTaken and HP lost per pick; how many haymakers the Easy Super Man throws; 3 of 3 knockdowns on each Super Man.
- PERF: 0 B/frame GC Alloc from the new PumpkinBoxer code in the Profiler; PumpkinBoxer Update + LateUpdate under ~0.15 ms; no hitch on the first guard break (puff pooled, clips preloaded).

