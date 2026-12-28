> Reference copy • [Open current project source](../../../../../Exports/Sparring/Levels_Plan_2026-12-07/0_README_HANDOFF.md). If the files differ, use the current source.

# Pumpkin Man Easy / Hard / Expert + orange gloves + Red Gloves in gate 2: PLAN ONLY

Written 2026-12-07 on the K: PC as the handoff for tonight's session on the other PC.

**Status: nothing is built.** Nothing in Assets was changed for this task. The two designs below come from a design
workflow whose judge step never ran (it was stopped for the PC switch), so "Recommended plan" is the boxing-gate
session's own merge of them. Nothing here is play-tested or headset-tested.

## The user's request (their words)

> check Pumpkin Man Easy Hard and Expert. Improve them, make them more aggressive, the more aggressive they be, the more
> they can make mistake, especially the easy one, which will make an easy target for Player. The hard one even with
> aggressive trait will still know how to block, add health block for each gloves, break they health block can make
> they can't block for few seconds until the health block regen. The expert one even when aggressive will still know to
> dodge, to move back and move inside and hit our Player and do combo and taunt Player, expert Pumpkin Man I want him to
> be a real menace, a dangerous foe. Check their look also, swap their boxing pumpkin hand to real boxing gloves like the
> one of PLayer has, but orange and does not have anti pumpkin symbol on the gloves. In gate 2, Player will always
> recieve the Red Gloves to fight. Check and go. Do your best.

## What is in this folder

| File | What it is |
|---|---|
| `1_design_feel_first.md` | Design A (feel first): a heat value, over-commit tells, Hard guard HP numbers, Expert footwork, taunts and reads, test targets (`## testMetrics`). |
| `2_design_systems_first.md` | Design B (systems first): 4 small mechanics as Style fields, an exact field and method list (`## sharedChanges`), simulated punches per minute. |
| `3_scout_glove_look.md` | How to swap the men's pumpkin hands for orange boxing gloves: meshes, scale, collider, the Show() rotation change, the menu. |
| `4_scout_red_gloves.md` | How gate 2 lends the Red (Boxing) gloves and gives the player's own pair back. Exact code in `## code`, save-safety in `## risks`. |
| `glove_texture/make_glove_texture.py` | Makes the orange texture from the player's `Glove_Boxing.png` (symbol removed). `python -I make_glove_texture.py <Glove_Boxing.png> <out.png> [hue]`. It never writes over its source. |
| `glove_texture/Glove_Pumpkin_Man_draft_T27.png` | The draft pick (hue 27). Orange body, no anti-pumpkin symbol; laces, stitches and the gold palm fist kept. |
| `glove_texture/side_by_side_player_vs_orange.png` | Preview: the player's red glove next to the orange draft. |
| `glove_texture/variants/` | Other tones to show the user: T24, T30 (tangerine), T17 (deep), A_plain, B_dark_trims. T* = the script with that hue; A/B came from `older_make_orange.py`. |
| `red_gloves/make_edits.py` | Applies the Red Gloves code (Gloves.cs, Checkpoints.cs, BoxingGate.cs) by anchor text to COPIES in a folder you give it. Each anchor must match exactly once, or it stops. |
| `sims/` | Rough attack-loop simulations behind the punches-per-minute numbers. Run from inside `sims/` (they import each other). Not game code. |
| `tests/pm_levels.cs.txt` | Level test bot (C# method body for the Unity MCP runner), described below. |
| `tests/boxing_drive.cs.txt` | Whole gate 2 flow driver from the gate build. Line 21 saves pictures to the K: PC's folder: change `dir` on the other PC. |
| `tools/csc_swap.py` | Offline compile check with Unity's Roslyn that can swap a project file for a patched copy: `csc_swap.py Assembly-CSharp.csproj "Assets/Scripts/Gates/BoxingGate.cs=>C:/temp/BoxingGate.cs"`. Set `UNITY_EDITOR_DATA` if Unity is not found. |

## Recommended plan (merge of A and B)

Kept everywhere: every punch has a glowing wind-up of at least 0.2 s (`ShortestWindUp`), no punch from out of the
player's view (past 65 deg) or out of reach, the stamina rules, no haptics, procedural motion only (no animation clips).

**EASY: busy and sloppy.** Mistakes are rolled per attack, so more attacks mean more mistakes (B's M1):
- a dodged punch opens him longer (`missOpenTimes` 1.5, about 1.65 s); a dodged swing spins him round with stars (`missSpin`);
- a punch stopped by the player's guard bounces him open (`blockedOpen` 0.5 s);
- after a combination he may drop his guard (`dropChance` 0.40 / 0.35 / 0.30 by round);
- after a combination that landed he may taunt from cockiness (`tauntOnHit` 0.2).
- Add A's visible over-commit tell so the player can read it coming: crazy face and a laugh, a 25% bigger pull-back,
  the glow 0.25 s longer.
- A's "heat" value can come later, as a second pass.
- B's sims: 19.5 / 20.3 / 20.6 punches a minute (now 13.8 / 15 / 17.9), open 33-35% of the time (now 20%).

**HARD: blocks, but each glove has a guard health bar.** These are A's numbers; B says the same in fewer words.
- Guard HP 90 / 100 / 110 per glove (rounds 1 / 2 / 3). Each player punch on a guarding glove takes 6-34 HP, more for a
  faster punch. A flying fist does half.
- At 0 the glove droops: it can't block or punch for 3.0 / 2.7 / 2.4 s, then comes back at 50%.
- It refills 1.2 s after its last hit, at 22 HP/s.
- Both gloves broken = Open 1.6 s.
- Block chance goes up to 0.40 / 0.48 / 0.55. The guard HP replaces the old one-punch 7 m/s guard break on Hard.
- Show guard HP by the glove's base colour only. Its emission stays the punch tell.

**EXPERT: the menace.**
- Footwork, in and out (A): he waits 0.30 m past the player's reach, steps 0.45 m in at 2.4 m/s to strike, then goes
  back out and round. `Place()` uses a fixed 0.9 m/s today.
- Dodges: slips, ducks under hooks, and a pull-back dodge (B: about 0.32 m back), then counters.
- Reads:
  - punishes a dropped guard (0.8 s) and turtling (2 s);
  - counters whiffs;
  - feint-and-go;
  - rhythm breaks.
- Taunts: cocky, missed-me and come-on. 25-40% of them are traps.
  - The tell both designs agree on: gloves out wide = a free shot; gloves kept in = a trap (A: crazy face, gloves at
    the hips).
- Light guard HP 60 / 60 / 70, so punching his low hands is not a free opening.
- Stays beatable (A's list): caught coming in = a counter, real taunts, tail drops, smothered flurries, missed
  haymakers, winded 2 s.

**LOOK: orange gloves** (`3_scout_glove_look.md`).
- Texture: `Assets/M_Textures/Gloves/Glove_Pumpkin_Man.png`, made by the script with the user's picked hue.
- Material: `Assets/Materials/Sparring/Pumpkin_Man_Boxing_Glove_Mat.mat`, a copy of Glove_Boxing.mat with the new
  texture, emission on.
- Meshes: Gloves.fbx Glove_L / Glove_R (his left hand gets Glove_L), scale about 1.3115, SphereCollider radius 0.09425.
- Menu: "Tools/429 Game/Bonus/Pumpkin Man Boxing Gloves". The same helper is also called from SparringSetupMenu
  MakeMan's glove loop, because that menu rebuilds the gloves on every run.
- Show() guard rotation change: the back of the hand faces the player in guard. Check L/R in Play.

**GATE 2: Red Gloves** (`4_scout_red_gloves.md`).
- A LOAN, not `Gloves.PickUp`.
  - The Boxing kind goes on once, as the BOXING GATE card closes.
  - The player's own pair comes back when the pieces are taken.
  - `Checkpoints.ToSaveData` saves `Gloves.OwnId`, so a mid-gate save or quit never keeps the loan.
- Gate knobs:
  - `BoxingGate.Title()` shows DEVIL for level 2: rename it to EXPERT;
  - a flying fist that grazes him after a dodge scores 0 and never breaks a guard.

## Build order

1. Back up `PumpkinBoxer.cs`, `BoxingGate.cs`, `Gloves.cs`, `Checkpoints.cs`. BoxingGate.cs is untracked in git: no
   history to restore from.
2. PumpkinBoxer behaviour, in this order: Easy, then Hard, then Expert. Compile-check offline first (`tools/csc_swap.py`).
   Save .cs only outside Play, with the shared Editor lock.
3. A re-runnable menu **"Pumpkin Man Level Styles"** that writes the easy / hard / devil Style values into
   `Assets/Prefabs/Bonus/Sparring/Pumpkin_Man.prefab` through SerializedObject.
   - GOTCHA: the prefab still holds the OLD flat PumpkinBoxer fields (comboChance, hooksFrom, glowColour) and no
     easy / hard / devil blocks, so the C# initializers run today.
   - The first re-save of that prefab (the glove menu, Set Up Pumpkin Sparring, any Inspector edit) freezes whatever
     values exist at that moment.
   - So run the Styles menu after every compile that changes numbers, and after the glove menu.
4. Orange gloves:
   - make the texture into Assets (the user's tone);
   - make the material copy;
   - run the glove menu;
   - run the Styles menu again.
5. Red Gloves loan:
   - copy the 3 files to a temp folder;
   - run `red_gloves/make_edits.py <that folder>`;
   - compile-check with swaps;
   - copy them in.
6. Gate knobs: the EXPERT title and the flying-fist graze rule (half guard damage, no instant guard break).
7. Tests (below). Then the NOTES and memory.

Do not touch:
- `Pumpkin_Man_Glove_Mat` (the ring ropes use it);
- `Glove_Boxing.png` / `.mat`;
- the player's glove prefabs;
- `Gloves.fbx`.

PumpkinBoxer runs both gate 2 AND the Living room's sparring bonus round ("Bonus Round LR"): every change shows in
both. See `## sparringRound` in both designs.

## Tests (Editor only, `_claude_test` profile, delete it afterwards)

**`tests/pm_levels.cs.txt`.** Run it in Play after `Checkpoints.HasResumed`.
- It spawns each man 1.6 m ahead and rings the bell.
- It aims the view at his head and punches with `PcControls.Simulated`, so his real Defend() reacts: jab 60%, hook 25%,
  uppercut 15%, every 0.5-1.1 s.
- It logs every 10 s: the counters, time in each mode and combos.
- Settings through `UnityEditor.SessionState`:
  - `PM_PLAN` (default "E2 H2 D2" = level + round);
  - `PM_SECS` (default 45);
  - `PM_COUNTERS` (space-separated public int properties; add the new counters such as GloveBreaks, Stumbles, Taunts,
    TrapTaunts).
- Read the log with `return (string)System.AppDomain.CurrentDomain.GetData("PM_LOG");`.

**Targets:** `## testMetrics` in both designs. They include per-man KO times for a full gate run with the Red Gloves:
- E1 15-30 s, H3 45-70 s, D3 60-90 s;
- the Super Man: Easy 60-90 s, Hard 90-140 s, Expert 150-240 s.

**Checks:**
- no wind-up under 0.2 s;
- no punch from out of view;
- the head room stays at least 0.3 m;
- 0 console errors.

**Before numbers (B's sims match the 12-06 measurements):** Easy 13.8 / 15 / 17.9, Hard 32 / 37.5 / 41,
Expert 48.5 / 53 / 59 punches a minute.

## Open decisions for the user (ask before building the parts they touch)

1. After gate 2, the player's own gloves come back (it is a loan). A player who had NO gloves: keep the Red pair as a
   gift, or go back to none? This is a one-line choice.
2. Orange tone: the T27 draft, or one of `glove_texture/variants/`.
3. Design B raises stamina (Hard 8 -> 10, Expert 10 -> 13), which means longer attack runs before he stops for breath.
   This touches the "let the player breathe" rule: keep 8 / 10, or raise them?
4. Both designs give EASY a haymaker from round 3 (`haymakerFrom` 3, 1.5 s tell). A landed one costs 20-25 HP, and
   40-50 HP plus a push from the Easy Super Man. Keep it, or keep Easy haymaker-free (`haymakerFrom` 99)?
