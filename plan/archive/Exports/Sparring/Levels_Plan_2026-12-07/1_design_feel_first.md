> Reference copy • [Open current project source](../../../../../Exports/Sparring/Levels_Plan_2026-12-07/1_design_feel_first.md). If the files differ, use the current source.

# design:feel (workflow agent result, 2026-12-07, K: PC, read-only agent)

## summary

Feel-first design for the three Pumpkin Men. It is grounded in K:/Repository/429R/Assets/Scripts/Bonus/PumpkinBoxer.cs, Gates/BoxingGate.cs, Bonus/SparringRound.cs, Bonus/Editor/SparringSetupMenu.cs and Prefabs/Bonus/Sparring/Pumpkin_Man.prefab.

ONE SHARED RULE for the user's "the more aggressive, the more mistakes":
- Every level gets shorter gaps, forward steps and longer combos. Its tells never get shorter.
- Each attack rolls an OVER-COMMIT chance per round. A 'heat' value pushes that chance up. Heat rises when his punches land or when he gets hit, and drops to 0 when he's winded or knocked down.
- An over-committed punch has a bigger tell: crazy face, a laugh, a 25% bigger pull-back, a glow 0.25 s longer, and a step in first.
- If that punch doesn't land (dodged, blocked, parried or caught), he stumbles (Open 0.8-1.4 s). A missed swing spins him round.

PERSONALITIES:
- EASY, the reckless rookie brawler. 35-55% of his attacks are over-committed, more as heat rises. He also:
  - showboats after landing (1.1 s with his hands down);
  - sags after doubles;
  - blocks less when hot;
  - is winded after 5 breaths, for 3.5 s.
  Result: about 6-10 openings per 28 s round.
- HARD, the shell / pressure fighter. Gaps are shorter and combos go to 5. He blocks MORE (0.40/0.48/0.55), but:
  - each glove has GUARD HP of 90/100/110, drained by the player's punches at 6-34 per hit by speed;
  - a broken glove droops, can't block AND can't punch for 3.0/2.7/2.4 s, then comes back at 50%;
  - both broken = Open 1.6 s;
  - the guard HP replaces his one-punch guard break.
- EXPERT (Devil), the menace:
  - in-and-out footwork: he waits 0.30 m past the player's reach, steps 0.45 m in at 2.4 m/s to strike, then goes back out and round;
  - he slips, ducks under hooks and pulls back out of reach;
  - he counters whiffs, punishes a dropped guard (0.8 s) and turtling (2 s), baits with feint-and-go and breaks the rhythm;
  - he taunts (cocky, missed-me, come-on), and 25-40% of those are TRAP taunts, shown by a different face;
  - he stays beatable: caught coming in = a counter, real taunts, tail drops, smothered flurries, missed haymakers, winded 2 s.

KEPT: every punch is told (wind-up >= 0.2 s), no punch from out of view, the stamina rules, no haptics, no new physics, procedural moves only.

TWO FINDINGS THAT SHAPE THE BUILD:
1. Pumpkin_Man.prefab still holds the OLD flat PumpkinBoxer layout (comboChance, hooksFrom, glowColour; no easy/hard/devil). The level Styles run from their C# initializers today. Ship the numbers through a re-runnable 'Pumpkin Man Levels' menu that writes them into the prefab.
2. Gate 2's Red Gloves give +3 Fist Size, which unlocks flying jab/swing/uppercut. A whiffed punch's flying fist can tag him after a dodge and break his guard from range. Needed: a graze rule, half guard damage, and never the instant guard break.

BUILD ORDER:
1. Style fields + the menu.
2. Easy mistakes + heat.
3. Hard guard HP.
4. Devil footwork, dodges, taunts, reads.
5. Gate knobs (GuardTimes, EXPERT title, crowd laughs) + the flying-fist rule.

## easy

EASY = the eager rookie brawler. He walks in, swings big, telegraphs everything, over-commits and admires his own work. The aggression is real (more punches, forward steps, shorter waits), but nearly every aggressive act carries a visible mistake.

AGGRESSION (easy Style defaults):
- gap R1/R2/R3: 1.1-1.8 / 0.95-1.6 / 0.85-1.4 s (was 1.7-2.7 / 1.5-2.4 / 1.3-2.1), times (1 - 0.3 x heat).
- windUp 0.9 / 0.8 / 0.72 (was 0.95 / 0.85 / 0.75). These are still the longest tells.
- recover 0.25 (was 0.3); moveSpeed 1.5 (was 1.3).
- combos { J, J, J, S, S, H, LJ LJ, LJ RS, RY }; longestCombo 1 / 2 / 2.
- haymakerFrom 3 (was 99); haymakerWindUp 1.5.
- stamina 5 (kept); breathSeconds 3.5 (was 3).

HEAT (shared; Easy heatGain 1):
- Goes up: +0.3 when his punch lands, +0.15 when he takes a scoring head hit (he gets mad), +0.1 when the shield blocks him.
- Goes down: -0.06/s; reset to 0 when winded or knocked down.
- Effects: shorter gaps, higher over-commit and showboat chances, fewer blocks.
- At heat >= 0.6 his fighting face is Crazy, so the player SEES he's lost it.

MISTAKES (what / tell / opening / how often R1-R2-R3 / code hooks)

1. LUNGE (an over-committed jab)
- What: each attack rolls overCommit 0.35 / 0.45 / 0.55 x (1 + heat), capped at 0.85. The attack's biggest punch is the over-committed one. He steps 0.2 m in first, then winds up.
- Tell: crazy face and a laugh as the glove pulls back. The glove pulls back 25% farther and glows 0.25 s longer, and his body leans back -10 deg (the haymaker's lean).
- Opening: if it doesn't land (dodged, shield-blocked, parried, or caught even by a still hand), he stumbles. Mode.Open lasts 1.4 s, or 1.1 s when blocked/parried/caught. His body pitches +10 deg towards the player, gloves go out wide, scared face, a small stagger forward (head room still holds). A head hit there is a counter: 2x daze, 2 candies.
- How often: about 3-4 a round in R1 and 5-6 in R3, against a player who defends.
- Hooks: Act() rolls overNow. Attack() does the lunge (rangeWant = -lungeStep, stepping = true, waits for arrival up to 0.3 s). Punch() gives the longer tell, WindUpPoint x1.25 and the laugh. Punch()'s outcome switch calls the new Stumble(). Bob() adds the lean. WantedFace() shows Crazy while an over-commit winds up.

2. WILD SWING SPIN-OUT (the over-committed punch is a swing or hook: S, H, or LJ RS, about half his picks)
- Tell: the glove swings out wide (0.82 m out, 0.16 back), crazy face, laugh.
- Opening if dodged: he spins 110 deg round the way he swung, then back over about 1 s (a yaw spring on the root's facing in Place()). Dizzy face + Stun_Stars, Mode.Open 1.4 s.
- Opening if stopped any other way: the plain stumble.
- How often: about 1 a round in R1, about 2 in R3.
- Hooks: Stumble(kind = Spin); Place() facing x spinYaw; a spin spring in LateUpdate.

3. SHOWBOAT (drops his hands to laugh after landing)
- When: after an attack in which any punch landed. Chance 0.5 / 0.6 / 0.7, + 0.2 x heat.
- Look and opening: Mode.Taunt for 1.1 s, with the existing taunt look (gloves wide and waving, tongue-out face, wiggle, laugh).
- It starts 0.25 s after the land, so the 1.4 s goo splat on the view doesn't hide it.
- Mode.Taunt already counts as a counter in OnLanded.
- Hook: end of Attack() calls Showboat().

4. TAIL DROP (tired arms after a combination)
- When: after any 2-punch combo, chance 0.8 (R2/R3; R1 has no doubles).
- Opening: Mode.LowGuard for 0.9 s, gloves at the belly, tired face. He isn't winded, so head hits are counters.
- Hook: end of Attack() calls TailDrop() (tailFrom 2).

5. BULL RUSH (R3 only: the E3 man and the Easy Super Man)
- What: RY with a 1.5 s tell (the longest in the game) plus a 0.2 m lunge. It can't be parried or caught, as now.
- Opening: dodged = stars for 2.2 s (openSeconds.w). Shield-blocked (it smashes the shield) = a 1.4 s stumble instead of pressing on (pressOn cleared).
- If it lands: DamageHeavy x0.5 in the gate.

6. FRUSTRATION
- 2 attacks in a row fully stopped by the player's defence: the next one is surely over-committed. At least 8 s apart.

7. OUT OF BREATH SOONER
- Stamina stays 5, but a missed over-commit costs 3 (dodged punch 2, punch 1, body shot 1, as now).
- Result: winded about 1.5 times a round, for 3.5 s, gloves down, rest glow out.

DEFENCE STAYS SLOPPY
- blockChance 0.15 / 0.2 / 0.25 x (1 - 0.5 x heat); slip 0 / 0.03 / 0.05; counter 0.1 / 0.15 / 0.2.
- He keeps the one-punch guard break (guardHp 0): a >= 7 m/s hit on his glove (a gloved 3.9 m/s jab) opens him for 0.8 s.

RESULT
- Against a player who dodges and blocks: 8-10 attacks, 6-10 openings and >= 10 s open per 28 s round, about twice today. An easy target that still swings hard.
- Against a still player: his over-commits land, heat climbs, and he showboats even more (still openings).

## hard

HARD = the shell. A disciplined pressure fighter behind a closed guard who walks the player down and still blocks well. His weakness is a guard that wears out, plus the gaps his own combos leave.

AGGRESSION (hard Style defaults):
- gap 0.95-1.6 / 0.85-1.4 / 0.75-1.2 s (was 1.3-2.1 / 1.1-1.9 / 0.9-1.6), x (1 - 0.15 x heat). heatGain is 0.5.
- longestCombo 3 / 4 / 5, adding 'LJ RJ LH RJ LU' and 'LJ LJ RJ LH RJ'.
- windUp 0.75 / 0.65 / 0.55 and followWindUp 0.38 kept (floor 0.2 s).
- stepIn 0.06: a small step into each attack, and a head hit during it is a counter.
- Walks the player down: if the player backs off >= 0.3 m during his gap, his next attack comes 0.35 s later.
- Reads: punishGuardDown 1.5 s; breakTurtle 3.0 s (he throws 'LJ LJ RS LH' into a held shield).
- stamina 8 and breath 2.5 s kept.

STILL BLOCKS:
- blockChance 0.40 / 0.48 / 0.55 (was 0.35 / 0.42 / 0.50); slip 0.08 / 0.12 / 0.15; counter after blocks 0.35 / 0.45 / 0.55.
- Heat never lowers his blocks.
- He defends while winding up with the other glove, as now.

HIS MISTAKES (fewer than Easy):
- Over-commit 0.08 / 0.12 / 0.16 x (1 + 0.5 x heat): 0.15 m lunge, 1.0 s stumble, 50 deg spin.
- Tail drop after 3+ punch combos 0.30 / 0.40 / 0.50: LowGuard 0.6 s.
- Showboat 0.10 / 0.15 / 0.20, 0.7 s.
- Frustration: 2 attacks in a row fully stopped makes the next one reckless (at least 8 s apart). It's the haymaker RY if allowed (from round 2, >= 9 s apart: 1.3 s tell, dodged = 2.2 s of stars), otherwise an over-committed 'LJ RS'.

GUARD HP (per glove; new Style fields; 0 = off)

Max:
- guardHp 90 / 100 / 110 per glove (R1/R2/R3).
- The Super Man multiplies by GuardTimes 1.5 (165 at R3).

Damage per player punch on a GUARDING glove (Mode Guard, Recover, or the non-punching glove during WindUp; an active block counts the same):
- Lerp(6, 34, s), with s = InverseLerp(1, 9, Speed), the same s the head knock uses.
- Gloved jabs land at hand speed x1.8, swings and uppercuts x1.6. So: a 2 m/s tap = 15, a 3 m/s jab = 21, a 4 m/s jab = 28, a 5 m/s jab = 34.
- That is 4 solid jabs to break a 90-110 glove, or 3 full-power ones.
- Flying fists do x0.5.
- Body shots drain 6 from each glove and restart their regen delay ('kill the body, the guard follows'; 3 body shots in 4 s also drop him to LowGuard, as now).
- No guard damage from: head or shoulder hits, a glove that isn't guarding (Open, Taunt, LowGuard, winded), or a glove that is punching (that is the existing punch-it-away catch).

Break:
- At 0 hp that glove is BROKEN for guardBrokenSeconds 3.0 / 2.7 / 2.4.
- It droops to its own low spot (lowGuard, on its side).
- It can't block: Block() never crosses the other glove over, so a punch at that side gets through and he only flinches.
- It doesn't punch: its steps are skipped in Attack() and the side flurry. If nothing is left, he throws one jab from the good glove.
- Both gloves broken (the second breaks while the first is still out) = SHATTERED: Open(1.6 s), counters 2x daze, and no slips while both are out. After that he fights on with no blocks until each glove is back.

Regen:
- Starts 1.2 s after that glove's last hurt, at 22 hp/s (0 to full in 4.1-5 s). The player has to keep a hit on it about every 1.2 s.
- A broken glove gets nothing while broken, then comes back at 50% (guardBackAt) and regens.
- Full again at each bell (Round setter), after a knockdown's rebuild (end of Down()) and on UseStyle().

Visuals (on the glove's own material copy g.mat that MakeGlove makes; Tint() already writes _BaseColor and _EmissionColor every frame):
- 4 visible steps: skin brightness x1.0 / 0.8 / 0.62 / 0.45. Base colour only: the EMISSION stays the punch tell.
- Each step down: Jiggle.Hit(1.4) on that glove + a small puff (Smoke_Flash_Small_Puff via Puff, 0.35 x scale).
- Below 25%: it trembles (+-6 mm x scale, 30 Hz) and its guard pump stops.
- The weaker the glove, the farther a punch knocks it and the slower it springs back: knock x (1 + 0.6 x (1 - hp)), spring x0.6 at 0 hp. So gaps open in his guard by themselves.
- Broken: skin x0.3, rest glow off (as when winded), shrinks to 0.82 and hangs low, puff 0.8 x scale, Scared face for 0.6 s.
- Back: pops up (Jiggle.Hit(1.5), size 1.12 to 1.0), puff 0.4.
- 'Cracks' = the stepped darkening + puffs + trembling. No new texture: the user's texture stays.

Sounds (existing clips only):
- Every guard hit: gloveSounds (glove_fwump / fist_bump_punch), louder the harder, as now.
- A step down: + thumpSounds (chest_drop) x0.35.
- Break: gloveSounds x1 + hurtSounds (ouch_pumpkin, through its Hurt Every gate) + thumpSounds x0.6.
- Back up: gloveSounds x0.5 (like the gloves flying in at Build).

How the player reads it:
- On the glove itself: darker, puffing, trembling, drooping, dim.
- His face: Scared on a break.
- His offence: the broken glove stops punching.
- In the gate, the crowd laughs.
- No HUD needed. An optional GUARD line on the board is not recommended (keep the board simple).

guardBreakSpeed / Open():
- For any level whose guardHp > 0, the old rule (a >= 7 m/s hit on a guarding glove = Open(guardBreakSeconds 0.8)) is OFF. A gloved 3.9 m/s jab already reaches 7 m/s, so keeping it would make the HP pointless.
- A >= 7 m/s hit still knocks both gloves apart (the existing other.vel shove), with no opening.
- Open() is called only on a shatter.
- Easy keeps the old instant rule (guardHp 0).
- GuardBreaks counts glove breaks; a new Shatters counter is added.

EXPECTED (puncher bot, 4 m/s jabs 2 a second at his face):
- A glove breaks in about 2 s of focused punching.
- 1-2 breaks and 0.3-0.5 shatters per 28 s round.
- Each break gives a 2.4-3 s one-sided window. His counters after blocks make breaking it a real trade.

## expert

EXPERT (the Devil; Level.Devil) = the menace. An out-boxer who comes in to hurt the player and is gone before they answer. He reads them, taunts them, and still leaves a skilled player clear but short windows.

AGGRESSION:
- gap 0.75-1.25 / 0.65-1.1 / 0.55-0.95 s (was 0.9-1.5 / 0.8-1.35 / 0.7-1.2), x (1 - 0.18 x heat); heatGain 0.6. The gap includes his step-out.
- windUp 0.55 / 0.5 / 0.45 and followWindUp 0.38 kept (floor 0.2 s).
- Combos kept (4 / 5 / 6 long), plus rhythm breaks 'LJ . RJ LH' and 'LJ RJ . LH RJ'. A '.' means the next glove holds its glow 0.3 s longer: it beats a timed parry and is still told.
- Counters kept, plus 'LH RU LH' (R3).
- Side attacks kept: every 6-10 s, from 55 deg, L-R-L-R, near glove first.
- stamina 10 and breath 2 s kept.

IN-AND-OUT FOOTWORK (move back, move in, hit)
- stayOut 0.30: head centre about 1.15 m from the eyes, skin about 0.8 m at the usual scale. Out of a standing player's jab; a step is needed.
- stepIn 0.15: head centre about 0.70 m, skin >= 0.36 m, so head room holds.
- Range moves at style.rangeSpeed 2.4 m/s. Place() uses a fixed 0.9 today, which would take 0.5 s.
- While stepping, his feet get a quick boost like the dash's (x1.7 speed, x0.6 smooth) but without the crazy face.
- Attack() sequence: step in, WAIT until he arrives (<= 0.3 s, because the punch plants his feet as the wind-up starts), wind up, combo. Then EndAttack sends him straight back out (rangeWant = stayOut) and Turn(true) pivots him round: hit and move.
- After slipping or ducking, his counters step INSIDE: hook/uppercut counters.
- A retreating player gets a stepping 'LJ RJ' that follows them. A player stepping in makes him pull back.
- The step in is a second tell, 0.25-0.3 s before the glow, and a risk for him (see mistakes).

DODGES, EVEN WHEN AGGRESSIVE
Defend() runs in Guard, WindUp (other glove), Recover, while stepping, and in a trap taunt.
- block 0.20 / 0.25 / 0.30.
- slip 0.30 / 0.38 / 0.45 (kept).
- NEW pull-back 0.12 / 0.16 / 0.20 (+0.15 when the player's head is coming in). He snaps about 0.23 m straight back (shoveVel 1.4 m/s back, lean -16 deg) so the punch falls short, then counters while stepping back in.
- NEW duck: a punch coming ACROSS (hand velocity sideways > 0.55 of its speed: a hook or swing) is ducked instead of slipped. duckNow goes -0.16 m (the stack squashes), lean +6 deg, for 0.42 s, and he comes up with 'RU LH' or 'LH RJ'.
- defenceRest 0.35 kept, so a quick 1-2 still gets in.
- A punch he dodged can't still score through its own flying fist: it only grazes him (see risks).

COMBOS: 4-6 punch combos at 0.45-0.55 s tells, 0.2 s follow-ups, side flurries of 4 / 5 / 6, counters of 2-3, rhythm breaks.

TAUNTS (procedural, transform-only; tauntSound Pumpkin_leuleu1 + laughSounds)
- a) COCKY, after a landed run: showboat 0.45 / 0.55 / 0.65 (+0.2 x heat), 0.8 s. Existing taunt look + his Ali shuffle (style.shuffle). Always REAL.
- b) MISSED ME, after he dodges 2 punches within 3 s: 0.4 / 0.5 / 0.5, 0.7 s. His head shakes (headPose.y +-18 deg at 14 rad/s), gloves at the hips. REAL.
- c) COME ON (beckon), when the player stays out of his reach > 1.5 s or turtles > 2.5 s: 1.2 s. The lead glove curls towards him (local z +-0.07 m at 7 rad/s), the other stays at the hip, head tilted 10 deg.
- d) The timed taunt: tauntEvery 9-14 s, kept.
- c and d are TRAPS with chance 0.25 / 0.35 / 0.40. A trap shows the crazy face (not the tongue), gloves at the hips (not out wide), still bouncing, no shuffle. A punch thrown into it is slipped or pulled 85% of the time and countered at once (wind-up >= 0.25 s).
- A real taunt has no defence at all.
- About 2-3 taunts a round, at most 1 of them a trap.

SMART READS
1. Dropped guard: both fists > 0.35 m under the eyes for 0.8 s while he's within reach. He steps in with a quick 'LJ RJ' or 'LJ RH' (normal tells). Cooldown 4 s.
2. Turtle: the guard shield up for 2.0 s. He throws a shield breaker: 'LJ LJ LJ RY' if a haymaker is allowed, else 'LJ LJ LJ LJ'. That's 3 per jab against a 10-strength shield, then pressOn as now. Cooldown 6 s.
3. Feint-and-go: feints stay as now (no glow, every 1.5-3.5 s). After one, baitChance 0.4 / 0.5 / 0.6 sends the OTHER glove 0.12 s later with its own >= 0.25 s glow. If the player reacted to the feint (raised the guard, or a fist moved >= 2.5 m/s at him within 0.35 s), his slips go to 0.85 for 0.6 s: he baited their counter.
4. Whiffs: after his slip, duck or pull, counterChance 0.5 / 0.6 / 0.7 (+0.15 for a >= 4 m/s whiff). A punch thrown just out of his reach (pointed at him, >= 3 m/s, within reach + 0.45 m) that hits nothing makes him step in and counter within 0.25 s.

STILL BEATABLE (his mistakes, per 28 s round)
- Winded 2-3 times, 2 s each, gloves down.
- Real taunts 1-2, 0.7-0.8 s, every hit a counter.
- CAUGHT COMING IN: a head hit while he steps in counts as a counter (about 8-10 step-ins a round).
- Tail drop after 4+ punch combos 0.15 / 0.20 / 0.25, 0.45 s.
- Smothered flurry: 2+ of a side flurry's punches blocked or caught opens him 0.7 s.
- Over-commit 0.04 / 0.06 / 0.08: stumble 0.8 s, spin 40 deg.
- His haymakers ('LJ RY', 'RY', >= 9 s apart): dodged = 2.2 s of stars.
- Cornered at Stay Within or the ropes, he can't pull back or step out.
- Light guard HP, so punching his low hands isn't a free opening (it replaces the one-punch break): 60 / 60 / 70 per glove, damage as Hard, regen after 0.8 s at 35/s, broken 1.8 / 1.6 / 1.4 s, back at 60%, shatter 1.2 s.

Net: about 8-12 openings a minute, most only 0.45-0.8 s. A sharp player wins; a careless one gets hurt.

## sharedChanges

All changes are in PumpkinBoxer.cs unless noted.
Kept untouched: the tells (ShortestWindUp 0.2, the glow), the view rules (Act's 65 deg; Update's 75/100 deg call-off) and stamina (Tire, breath, winded, counterUntil). Heat never shortens a wind-up.

1) STYLE (class Style, after breathSeconds). Defaults listed EASY / HARD / DEVIL; arrays are per round 1/2/3.

Aggression and mistakes:
- float[] overCommit {.35,.45,.55} / {.08,.12,.16} / {.04,.06,.08}
- float lungeStep 0.2 / 0.15 / 0.12
- float overWindUp 0.25 (all levels)
- float stumbleSeconds 1.4 / 1.0 / 0.8
- float spinDegrees 110 / 50 / 40
- float[] showboat {.5,.6,.7} / {.1,.15,.2} / {.45,.55,.65}
- float showboatSeconds 1.1 / 0.7 / 0.8
- float[] tailDrop {.8} / {.3,.4,.5} / {.15,.2,.25}
- int tailFrom 2 / 3 / 4
- float tailSeconds 0.9 / 0.6 / 0.45
- int frustration 2 / 2 / 0
- float heatGain 1 / 0.5 / 0.6

Guard HP (0 = the old one-punch break):
- float[] guardHp {0} / {90,100,110} / {60,60,70}
- Vector2 guardDamage (6, 34)
- float guardRegenDelay 1.2 (H) / 0.8 (D)
- float guardRegen 22 / 35 hp per second
- float[] guardBrokenSeconds {3,2.7,2.4} / {1.8,1.6,1.4}
- float guardBackAt 0.5 / 0.6
- float shatterSeconds 1.6 / 1.2
- float bodyGuardDrain 6 / 4

Footwork:
- float rangeSpeed 1.4 / 1.2 / 2.4 (replaces Place's fixed 0.9)
- stepIn 0 / 0.06 / 0.15 (Devil was 0.08)
- stayOut 0 / 0 / 0.30 (Devil was 0.12)
- moveSpeed 1.5 / 1.6 / 2.6

Defence and reads:
- float[] pullChance {0} / {0} / {.12,.16,.2}
- bool duckHooks: Devil only
- float duckDeep 0.16
- float punishGuardDown 0 / 1.5 / 0.8 (seconds)
- float breakTurtle 0 / 3 / 2 (seconds)
- bool punishWhiffs: Devil only
- float[] baitChance {0} / {0} / {.4,.5,.6}
- float[] missedMe {0} / {0} / {.4,.5,.5}
- float[] trapTaunt {0} / {0} / {.25,.35,.4}
- bool beckon: Devil only

Existing fields re-tuned per level, as listed in each level section: gap, windUp, recover, combos, longestCombo, counters, haymakerFrom, haymakerWindUp, blockChance, breathSeconds.

2) COMPONENT FIELDS (one value for every level):
- float flyingGuardShare 0.5
- float grazeWindow 0.6

3) class Glove gets: hp, hpMax, hurtAt, brokenUntil, broken, sizeWant (1), step (0-3).

4) NEW STATE FIELDS:
- Heat and over-commit: heat, overNow, stoppedRun, nextFrustrationAt.
- Stepping: stepping.
- Openings: enum OpenKind {Plain, Stumble, Spin, Shatter} openKind; spinYaw, spinVel, spinWant, spinUntil.
- Reads: guardDownSince, turtleSince, nextReadAt.
- Feints and taunts: feintAt, feintGlove, baitNext, baitUntil, trapTaunt, an enum TauntKind for the taunt now.
- Dodges and whiffs: dodgesRun, dodgesSince, dodgedBy (Fist), dodgedUntil, whiffBy, whiffAt.
- Ducks and flurries: duckUntil, flurryStopped.
- Optional local hit pause: pauseUntil.

5) METHODS (where each change goes):

Resets:
- UseStyle(), the Round setter and the end of Down(): heat = 0; ResetGuards() fills every glove.
- Tire(): heat = 0 when winded.

Update():
- Heat decay.
- The reads: TrackPose() also tracks guardDownSince (both knuckles > 0.35 m under the eyes) and turtleSince (GuardShield.Up).
- The whiff check.

LateUpdate():
- New UpdateGuards(dt): regen, unbreak, tremble.
- Glove size springs to sizeWant while not free.
- The spin spring.
- Optional: skip the spring steps while pauseUntil holds, for a 0.05 s LOCAL hit pause on counters and glove breaks (the enemies' HitFreeze idea, never the view).

Place():
- range moves at style.rangeSpeed.
- Facing gets Quaternion.Euler(0, spinYaw, 0).
- While stepping: speed x1.7, smooth x0.6.

Bob() and Weave():
- New poses: stumble (lean +10), shatter (-4 + wobble), over-commit wind-up lean -10, trap / beckon / missed-me taunts.
- Extra duck depth while duckUntil holds.

Defend():
- Wider gate: Recover, stepping, and a trap taunt for duckHooks levels.
- Easy's block chance x (1 - 0.5 x heat).
- Broken-glove rule.
- A hook stroke calls Duck(); the pull share calls Pull().
- Sets dodgedBy and dodgedUntil; counts the missed-me run; the bait boost; the whiff record.

Block(): no cross-over when that side's glove is broken.

New Duck() and Pull(), next to Slip().

MaybeCounter():
- +0.15 against a >= 4 m/s whiff.
- duckHooks levels step inside.

Feint(): records feintAt and feintGlove; rolls the bait (baitNext, nextActionAt = now + 0.12).

Act(): order of decisions is
1. bait follow-up,
2. reads,
3. frustration,
4. taunt kinds (beckon / trap),
5. the overNow roll.

Attack():
- Lunge / step-in with a wait for arrival (<= 0.3 s).
- Skips a broken glove's steps.
- Counts stopped flurry punches; heat-scaled gap.
- After the loop: smothered-flurry Open; TailDrop(); Showboat() (0.25 s after the land); stoppedRun bookkeeping.

Read() and Words(): a '.' word adds 0.3 s to the next step's wind-up (Step.hold).

PickCombo(): forced picks for frustration, turtle and the guard-down read.

Punch():
- Over-commit tell: + overWindUp, WindUpPoint x1.25, glow x1.3, laugh.
- Outcome switch: an over-committed punch that didn't land calls Stumble() and clears pressOn.
- Heat +0.3 on a Hit, +0.1 on a Blocked.
- A missed over-commit calls Tire(3).

New Stumble(move, outcome, dir), Showboat() and TailDrop(). Open() gains a kind argument (default Plain).

OnLanded():
- Flying flag (see 7).
- Part.Glove: guard levels call HurtGuard(g, s, flying) INSTEAD of the guardBreakSpeed block.
- Part.Head: stepping counts as a counter; the dodged punch's own flyer calls Graze() (a small knock, no score); heat +0.15.
- Part.Body: DrainGuards(bodyGuardDrain).

New HurtGuard(), BreakGlove(), MendGlove(), DrainGuards() and Shatter().

GuardPoint(): a broken glove goes to its low spot; the tremble offset; the spots for each taunt kind.

KnockGlove(): a weaker glove is knocked farther.

Tint():
- skin x the step's brightness; broken x0.3; rest glow 0 when broken (like winded).
- Emission untouched otherwise.

WantedFace():
- Over-commit wind-up = Crazy; trap taunt = Crazy; Easy at heat >= 0.6 = Crazy.
- Broken glove = Scared for 0.6 s; spin = Dizzy.

6) PUBLIC API (for tests and the gate):
- Heat; GuardHp(i) (0-1); GloveBroken(i).
- Counters: OverCommits, Stumbles, Spins, Showboats, TailDrops, GloveBreaks, Shatters, Ducks, Pulls, Baits, Reads, Taunts, TrapTaunts, StepIns, Grazes, and Mistakes (openings he made himself).
- event Action<MistakeKind> MadeMistake (an enum, so no strings).
- GuardTimes {get;set;} (x hpMax, like DazeTimes).

7) Fist.cs, optional and cleaner: add 'public bool Flying' to PunchLanded and set 'Flying = flying' in OnPunch (2 lines). Without it, the fallback is: knuckles > 0.3 m from the hit point = a flying fist.

8) SHIPPING:
- A new re-runnable menu, Tools > 429 Game > Bonus > Pumpkin Man Levels, in SparringSetupMenu.cs or a new PumpkinManLevelsMenu.cs.
- It writes every easy/hard/devil Style number into Pumpkin_Man.prefab via SerializedObject. Prefab only, no scene change.
- Run it after any menu that re-saves the prefab (the glove look).
- BoxingGate gets a new [SerializeField] float superGuard = 1.5. The prefab picks up the code default, so no menu is needed for it.

## superManAndGate

LADDER (menByPick): NO CHANGE NEEDED
- EASY 'E1 E1 E2 E2 E3', HARD 'E2 E3 H1 H2 H3', EXPERT 'E3 H2 H3 D2 D3'.
- Why it still fits:
  - Each man is one knockdown at one round's numbers (the gate never changes Round mid-fight), so heat is what escalates inside each fight.
  - E1-E3 teach the loop: tell, dodge, punish the stumble.
  - E3 is where Easy's 1.5 s bull rush first appears (haymakerFrom 3), right before the Easy Super Man.
  - H1-H3 teach guard HP; D2-D3 teach the in-and-out.
  - The EXPERT run's E3 is now a short, satisfying warm-up with the Red Gloves.
- If the EXPERT run feels long in the headset, the one-word change is 'H2 H3 D1 D2 D3', in the Boxing_Gate prefab through Set Up Boxing Gate.

SUPER MAN
- Unchanged: the pick's level at round 3, x1.15 size, KnockShare 0.5, DazeTimes 1.5, 3 knockdowns, purple glow, x2 damage, 1.2 / 1.8 m push.
- New: BoxingGate.Fight sets man.GuardTimes = superGuard (1.5). That gives the Hard Super Man 165 hp per glove (6 jabs at 4 m/s) and the Devil Super Man 105 hp (4). Broken seconds stay the same (fair).
- His lungeStep, stepIn and stayOut scale with SizeTimes (Distance already does), so his bigger head keeps its head room.
- His stumbles and spins are his own movement, NOT scaled by KnockShare: he's heavy only in how he takes punches.
- Heat resets at each of his knockdowns. quick (x0.92 per knockdown, at most 20%) still shortens his gaps and tells, down to the 0.2 s floor.
- Per pick:
  - Easy Super Man: a big clumsy brute. R3 over-commits 0.55+, showboats 0.7, bull rushes.
  - Hard Super Man: a tank to grind down.
  - Devil Super Man: the final menace.

DAMAGE FACTS (hits take health: jab Damage x1, hook/swing/uppercut x1.5, haymaker DamageHeavy x0.5, Super Man x2; measured before: men 6-14 a hit, Super Man 11-25)
- Easy men throw about 25-35% more punches.
- The E3 man's bull rush lands for 20-25 hp. The Easy Super Man's lands for 40-50 hp plus a 1.8 m push (with a 1.5 s tell).
- Hard R3 men throw about 45-49 punches/min before guard breaks.
- The Devil Super Man throws 60-66 punches/min in 4-6 punch combos at x2: a full combo landing is roughly 50-120 hp against 120 base health.
- These are facts, per the user's 'hard on purpose' rule.

BOARD
- Title() shows 'DEVIL' for level 2 while the pick says EXPERT: show 'EXPERT' in the gate.
- Stamina bars and the KO line stay unchanged.

CROWD (BoxingCrowd.Watch, optional, about 5 lines)
- Poll man.Mistakes the same way Knockdowns is polled.
- A small laugh ripple (Cheer with 1 hop, about 0.08 m, laughFaces, 2 voices) on stumbles, spins, showboats and glove breaks; a bigger one on a shatter.
- The existing gasp when the player is hit stays.
- The pumpkin crowd laughing at the Pumpkin Man's blunders is a cheap, big feel win in the gate only.

RED GLOVES ALWAYS (another job, but it shapes these numbers)
- Every gate player gets +3 Fist Size: gloved punch speeds (jab x1.8) and flying jab/swing/uppercut.
- The guard HP numbers above assume gloved speeds.
- Flying fists need: the graze rule (a dodged punch's own flyer scores nothing), x0.5 guard damage, and never the instant break.

## sparringRound

SAME MAN, SAME STYLES
- The Living room bonus picks EASY / HARD / DEVIL and runs 3 x 28 s rounds (Round 1/2/3).
- So the per-round arrays (over-commit, showboat, tail drop, guard HP, broken seconds, pull, bait, trap) climb every bell exactly as designed.
- Heat, guard HP and breath are all reset at each bell (Round setter) and after each knockdown's rebuild, so every round starts calm and escalates.

PAYOUT
- No health, candies only.
- More openings mean more counters (2 x CandyTimes) and knockdowns (3 x).
- More of his punches landing on a passive player mean more -2 / -3.
- Expect, for a player who defends: Easy payout up about 30-60%, Hard about even, Devil about even or slightly up (counters on real taunts). Measure it; hitCost stays as is, so a passive player can't farm.

KEEP DIFFERENT THERE
1. No crowd: nothing listens to MadeMistake.
2. Level-0 stats, and gloves give no points in special stages, so there are no flying fists. The graze rule never fires there; slips are clean.
3. KnockdownsToBeat 0: he rebuilds, and quick speeds him up to 20% after knockdowns. Keep that.
4. The pick label stays DEVIL there unless the user wants EXPERT everywhere (one string array, SparringRound.LevelNames). Worth asking.
5. Round timer stays 28 s with 3 s rests. Hard's 2.4-3 s broken glove and the Devil's 2 s winded fit inside a round.

NO CHANGE NEEDED in SparringRound.cs: the board's stamina bar keeps working through StaminaMax, Stamina and Winded.

## risks

- PREFAB LAYOUT: Pumpkin_Man.prefab still has the OLD flat PumpkinBoxer data (comboChance, hooksFrom, glowColour, moveSpeed, bounce; no easy/hard/devil), so the level Styles run from their C# initializers today (the 12-06 GOTCHA). The first re-save, e.g. the glove-look change re-running Set Up Pumpkin Sparring, freezes every Style into the prefab. After that, code-default changes no longer reach it, and a Style field added later may load with the Style class default instead of the level's. Ship the numbers through a re-runnable Pumpkin Man Levels menu that writes them with SerializedObject; reimport the prefab before Editor tests.
- FLYING FISTS (gate only): the Red Gloves' +3 Fist Size unlocks flying jab/swing/uppercut. A whiffed stroke flies on 0.15-0.75 m at strokePeak x1.8. Defend() only watches Fist.All hands, so a slipped or pulled punch's own flying fist can still tag him: the slip moves his head about 0.3 m, but his head (about 0.3 m radius at the usual scale) plus the flying fist (about 0.1 m) still overlap the line. At >= 7 m/s a flying fist would also instantly break Easy's guard from range. Needs PunchLanded.Flying (2 lines in Fist.cs) or the knuckle-distance check, the graze rule, x0.5 guard damage, and never the instant break. Special stages drop glove points, so the sparring round is not affected.
- THE GLOW IS THE TELL: the guard HP, broken and regen looks must use the base colour (skin), size, tremble and puffs, never the emission, or a damaged glove would read as a punch coming. A broken glove's rest glow goes off, as when winded.
- ORANGE BOXING-GLOVE LOOK (another job): MakeGlove copies renderer.material and Tint() writes _BaseColor and _EmissionColor every frame, so the new orange material must keep _EMISSION on and RealtimeEmissive (as GloveMaterial() does) or the tells disappear. gloveRadius is measured from the renderer bounds (max x/z extent) and drives closedAt, Block()'s spot, the punch stop distance (short1) and catches; a long mitt mesh changes them, so keep the measured radius near the old ~0.12 m at scale 1 or set it explicitly. Show()'s stem-half-up rotation must become knuckles-forward.
- HEAD ROOM: Easy's 0.2 m lunge with a +10 deg stumble lean and the Devil's 0.15 m step-in (plus the existing +10 deg throw lean) bring his head towards the eyes. The head-room code backs his feet off at up to 2.5 m/s, which can look like a slide. Re-measure: skin >= 0.36 m, 0% of frames under 0.3 m. The Super Man's steps must scale with SizeTimes.
- RANGE SPEED AND REACH: Place() moves range at a fixed 0.9 m/s, and a punch plants his feet as its wind-up starts. Without style.rangeSpeed and a wait-for-arrival in Attack(), the Devil's in-step stalls halfway and the in-and-out won't read.
- DOUBLE OPENING RULE: for guard-HP levels the guardBreakSpeed -> Open(0.8) path in OnLanded must be skipped, because a gloved 3.9 m/s jab is already 7 m/s; otherwise the HP is pointless. Keep that path for Easy only.
- BROKEN-GLOVE COMBOS: skipping a broken hand's steps must never leave an empty attack running (routine stays null, nextActionAt is set). The side flurry and the counters must skip it too.
- TRAP TAUNTS have to be readable in the headset (crazy face vs tongue-out at 0.8-1.2 m; gloves at the hips vs out wide). If testers can't tell them apart, lower trapTaunt or drop it: fairness over menace.
- GOO SPLAT: his first landed punch of a run splats the view for 1.4 s (PaintOnView), so an Easy showboat right after it can be hidden. It is planned to start 0.25 s after the land; check it in the headset.
- MORE AGGRESSION MEANS MORE DAMAGE IN THE GATE (hits take health). Report punches/min and HP lost per man as facts; the Devil Super Man at x2 can deal about 50-120 hp per full combo.
- COMPLEXITY: about 30 new Style fields. Group them with short tooltips, and give every mechanic a 0/off value so the user can tune any of it back without code.
- NO HAPTICS: add no new DamageBuzz/HitBuzz calls (guard hits and breaks don't buzz). The existing head/body buzz stays as it is.
- QUEST COST: no per-frame allocations (no strings or lists in Update/LateUpdate; the mistake event uses an enum). Stun_Stars on a spin is an Instantiate like the haymaker's, at most ~2 a round. PickCombo's per-attack List already allocates and could be cached.
- NAMING: the gate's board says DEVIL (BoxingGate.Title) while its pick says EXPERT, and the sparring pick says DEVIL.

## testMetrics

- PUNCHES per 28 s round, still player, 3 rounds as in the 12-06 test. Targets: Easy R1 8-10 / R3 10-12 (was 6-8); Hard R1 16-18 / R3 21-23 (was 13 / 20); Devil R1 25-28 / R3 28-31 (was 22-28). 0 wind-ups while winded. Winded per round: Easy 1-2, Hard 1-2, Devil 2-3.
- MISTAKES PER MINUTE vs a DEFENDER bot (steps back 0.4 m at every tell start and returns; jabs 4 m/s at his head whenever IsOpen). Targets: Easy R1 >= 12, R3 >= 20 (stumbles + spins + showboats + tail drops + winded); Hard 6-10, plus glove breaks; Devil 8-12, most of them 0.45-0.8 s long. Log each kind: Stumbles, Spins, Showboats, TailDrops, TimesWinded, smothered flurries, missed haymakers, frustration attacks.
- SECONDS OPEN per 28 s round (Open + Taunt + LowGuard) vs the defender bot. Targets: Easy >= 10 s; Hard 6-9 s plus broken-glove windows; Devil 5-8 s, about half of it winded.
- OVER-COMMIT TELLS: wind-up = normal + 0.25 s (+-0.02); crazy face and laugh on 100% of them; >= 90% of those the bot steps away from end in a stumble or spin. HEAT: Easy's over-commit rate at heat >= 0.6 is >= 1.6x the rate at heat <= 0.2; log mean and max heat per round.
- HIS DEFENCE per 100 noticed punches (PUNCHER bot: 4 m/s jabs at his face, 2 a second). Targets: Easy blocks 15-25 at heat 0 and 8-12 at heat 1; Hard blocks 40-55 while both gloves are up and 0 with a broken glove; Devil slips 30-45, pulls 12-20, and ducks >= 70% of the hook strokes he dodges. Never two defences within defenceRest.
- GUARD HP, Hard (puncher bot on one glove): jabs to break at 2/3/4/5 m/s hand speed = 6/5/4/3 at R1 (90 hp); 4 at 4 m/s at R3 (110 hp); 6 for the Super Man (165 hp). Regen starts 1.2 s (+-0.05) after the last hit at 22 hp/s. Broken 3.0 / 2.7 / 2.4 s (+-0.05), back at 50%. Both broken = Open 1.6 s. 0 punches thrown with a broken glove; 0 one-punch guard-break Opens for Hard and Devil. Flying fist = half damage; body shot = -6 on each glove. Devil: 60 / 70 hp, 3 jabs to break, broken 1.8 / 1.4 s.
- EXPERT FOOTWORK: head-centre distance from the eyes out 1.10-1.20 m and in 0.66-0.74 m (Distance + range, x SizeTimes for the Super Man). Out-to-in <= 0.3 s; step-ins = attacks. All levels: head skin >= 0.36 m from the eyes in 99% of frames and never under 0.3 m (Easy lunges included).
- EXPERT READS. HANDS-DOWN bot (fists at the chest): first wind-up within 0.25 s after 0.8 s down in >= 90% of reads, 4 s cooldown held. TURTLE bot (shield always up): a shield breaker within 0.3 s after 2.0 s; log ShieldsBroken per minute. Feints per minute (~24) and feint-and-go share 40-60%. WHIFF bot (swings at air 0.3 m short): a counter within 0.25 s in >= 50%.
- TAUNTS per 28 s round. Targets: Easy 2-3 (showboats); Hard 0-1; Devil 2-3, of which 25-40% traps. Trap taunts: >= 80% of punches thrown into them slipped or pulled, then countered. Real taunts: 0 defences, and every bot punch lands as a counter.
- COUNTERS: Devil after his dodges 50 / 60 / 70% (+15 points vs >= 4 m/s whiffs); Hard after blocks 35 / 45 / 55%. Every counter wind-up >= 0.2 s.
- FAIRNESS, all levels: shortest wind-up 0.2 s (0 under); 0 wind-ups started more than 65 deg off the player's front (side attacks <= 100 deg); every punch glowed before it flew; no taunt right after being winded.
- GATE RUN (Red Gloves on, defender bot): seconds to KO and player HP lost per man. Targets: E1 15-30 s, E3 25-40, H1 35-55, H3 45-70, D2 45-75, D3 60-90; Super Man Easy 60-90 s, Hard 90-140 s, Devil 150-240 s. Log deaths per pick. Grazes (a dodged punch's flying fist) score 0.
- SPARRING PAYOUT, 3 rounds per level, defender bot and still bot, before vs after the change.
- QUEST COST: PumpkinBoxer Update + LateUpdate 0 B GC per frame (deep Profiler), < 0.15 ms on the K: PC; no new rigidbodies or colliders.

