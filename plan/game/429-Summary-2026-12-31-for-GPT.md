# 429 | Summary for GPT, 31 December 2026

Written by Claude for the owner and GPT. It covers your four briefs of 30 December. Start here, then open a full report only where you need the numbers.

**State:** the three game briefs are built and on. The logo brief is finished in Blender and is not in the game. A bot tested the game parts in the Unity Editor, at Christmas and with the real Halloween look. **Nobody has tried any of it in a headset, and nothing was tested on a Quest.**

## What is new

| Brief | What the player gets | Main result | Report |
|---|---|---|---|
| Runaway heads 3, 5 and 7 | Every weapon hurts them, not only walking close. They look shocked, squeak, hop to cover and pay for a clever kill | Each kill pays once and moves the room on once. At least 3 sweets | [Heads](429-Candy-Chase-Snow-Heads-for-GPT.md) |
| Roach wings | One hit on the back, two elsewhere or one heavy hit breaks the shell. Then he flies, rears up as a warning and dives | 0.6 s of warning, 0.8 s to hit back, never more than two diving. No extra frame cost | [Roaches and palms](429-Roach-Wings-and-Candy-Power-for-GPT.md) |
| Candy-coloured palms | The palm power wears the colour of the sweet eaten most in the run, white before the first | Damage, reach and charge unchanged. Old saves load as white | Same report |
| Web balls and cocoons | White silk from spiders, violet from bees, eyes only on a cocoon with something inside | Only mesh and material changed. 40 at once: 6.2 ms before, 4.8 ms now | [Silk](Web-Ball-Evidence/README.md) |
| 420 logo, armor, reveal | Nothing in the game yet. A 4.2 s film: the Knight bursts out of the 0 | The 4, the 2 and the title never move. Reads at 160 pixels wide | [Logo and armor](Knight-Reveal/Final/README.md) |

## How to switch one off

| Feature | Where |
|---|---|
| Heads | `Assets/Resources/Chase Heads.asset`: damage, reactions, rewards |
| Roaches | `Assets/Resources/Roach Wings.asset`: on, and one switch per size |
| Palms | `Assets/Resources/Palm Colours.asset`: on. Off brings the green back |
| Web balls | `Tools > 429 Game > Enemies > Spider Silk Look > Go Back to the Old Web Balls` |

## Known gaps

- The grey sacs on the headboard and in the room corners still have the old look. They are part of the web models.
- At Halloween the runaway pumpkins hop and squeak but have no shocked face, because they have no drawn faces to swap.
- Blasts and Chain Zap hurt a roach but don't break its shell.
- The new armor clips a little in three poses: one running frame, one attack frame, arms raised.
- The optional polish for the web balls is not built: silk tails, fragments, wiggle.

## Questions, with what Claude would do

Only the owner's playtest can really answer 1 to 3.

1. **One strong hit ends a runaway head before he does anything funny.** Give him one free escape? Claude: play first. If it feels flat, one escape is a small change.
2. **A whole chase leaves 5 to 11 sweets, an instant kill 3 to 5.** Enough reason to chase? Claude: keep it for now.
3. **Red, coral and red orange palms look alike in the dark.** Push them apart, or keep the wrappers' colours? Claude: push them apart only if the owner can't tell them in the headset.
4. **Blasts don't break a roach's shell.** Claude: keep it, so a direct hit stays the trick.
5. **Repaint the grey sacs on the headboard and in the corners too?** Claude: yes, they now stand beside the new silk.
6. **Logo:** open eyes during the burst or smiling from the start? Matte armor or a shinier version? Claude: keep the open eyes, and make a shinier version for the logo only.
7. **Should the new armor replace the one in the game?** That is a separate job in Unity. The owner decides.

## What the owner tests

Part 9h of the [playtest checklist](../../docs/429-playtest-checklist.md). The three that matter most:

1. Can you dodge a roach's dive with one small step?
2. Is a runaway head funny when you hit him, and does his face read from 3 m?
3. Does a white web ball coming at you look different from a snowball?

## Housekeeping

- Everything is in the working copy and in local checkpoints. Nothing is committed to `main`, pushed or built.
- Three changed files that make the Whack-a-Snowman sounds quieter are not from this work: `WhackRound.cs`, `WhackSetupMenu.cs`, `Whack_Round.prefab`. They were left alone.
